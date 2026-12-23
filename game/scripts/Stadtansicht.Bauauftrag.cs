using System;
using System.Collections.Generic;
using Godot;

namespace Reichsgilde;

/// <summary>
/// Baustellen im laufenden Spiel über mehrere Bilder aufbauen (ein Neubau kostete rund 1,5 s in einem Bild): je Bild ein Schritt, sichtbar erst,
/// wenn alles steht. Die Aufträge gehören zu ihrem Knoten: Wird er freigegeben (Abriss, neuer Stand, Szene verlassen), verfällt der Auftrag.
/// </summary>
public partial class Stadtansicht
{
    /// <summary>So lange nach dem Auftrag kommt noch kein Schritt: Der Hammerschlag am Zeiger (etwa 0,35 s) läuft ohne Stocken.</summary>
    private const ulong BauWartenMs = 400;

    private readonly List<(Node3D Ort, IEnumerator<int> Schritte, ulong Ab)> _bauauftraege = new();
    private readonly HashSet<string> _bauAngefordert = new();

    /// <summary>Verteilt wird nur im laufenden Spiel; beim Laden und in der Kartenwerkstatt steht alles sofort.</summary>
    private bool BauVerteilt => _simulation is not null && _entwurf is null && !Hauptszene.AufbauLaeuft && Ladebildschirm.Aktuell is null;

    private void BauArbeit(Node3D ort, IEnumerable<int> schritte, bool verteilt)
    {
        if (!verteilt) { foreach (var _ in schritte) { } return; }
        _bauauftraege.Add((ort, schritte.GetEnumerator(), Time.GetTicksMsec() + BauWartenMs));
    }

    /// <summary>Jedes Bild: ein Schritt des ältesten Auftrags.</summary>
    private void BauauftraegeWeiter()
    {
        _bauauftraege.RemoveAll(a => !IsInstanceValid(a.Ort) || a.Ort.IsQueuedForDeletion());
        if (_bauauftraege.Count == 0 || Time.GetTicksMsec() < _bauauftraege[0].Ab) return;
        var auftrag = _bauauftraege[0];
        _bauauftraege.RemoveAt(0); // wirft ein Schritt, ist der Auftrag weg statt in jedem Bild wieder zu werfen
        if (auftrag.Schritte.MoveNext()) _bauauftraege.Insert(0, auftrag);
    }

    /// <summary>Modelle im Hintergrund laden, damit der erste Zugriff nicht ein Bild lang dauert.</summary>
    private IEnumerable<int> ModelleLadenSchritte(params string[] dateien)
    {
        foreach (var datei in dateien)
        {
            var pfad = $"res://assets/modelle/{datei}.glb";
            if (_modellSzenen.ContainsKey(datei) || !ResourceLoader.Exists(pfad)) continue;
            if (ResourceLoader.LoadThreadedRequest(pfad) != Error.Ok) continue; // dann lädt Modell() wie bisher
            _bauAngefordert.Add(datei);
            while (ResourceLoader.LoadThreadedGetStatus(pfad) == ResourceLoader.ThreadLoadStatus.InProgress) yield return 0;
            BauModellAbholen(datei);
        }
    }

    private void BauModellAbholen(string datei)
    {
        if (!_bauAngefordert.Remove(datei)) return;
        var szene = ResourceLoader.LoadThreadedGet($"res://assets/modelle/{datei}.glb") as PackedScene;
        if (szene is not null) _modellSzenen[datei] = szene;
    }

    private (Node3D Ort, Rohbau? Bau)? _bauProbe;

    /// <summary>
    /// Hinter dem Ladebild: eine Baustelle am Blickpunkt ein paar Bilder lang zeigen, damit ihre Modelle, Netze und Pipelines schon da sind, wenn im
    /// Spiel zum ersten Mal gebaut wird. <c>false</c> räumt sie wieder weg.
    /// </summary>
    public void BaustelleVorwaermen(bool an)
    {
        if (_bauProbe is { } alt)
        {
            if (alt.Bau is { } b) RohbauFreigeben(b);
            KnotenEntfernen(alt.Ort);
            _bauProbe = null;
        }
        if (!an || !S2Aktiv || Katalog?.Wohnhaus(1)?.Modell is not { } haus) return;
        var stelle = AufFundament(_kameraDrehung.Position with { Y = 0 }, 0, new Vector2(8, 10));
        var ort = new Node3D { Name = "BaustelleVorwaermen", Position = stelle };
        AddChild(ort);
        var bau = RohbauErstellen(ort, NeubauModell(haus, stelle), Transform3D.Identity, 0);
        bau?.Setzen(0.5f, StaubDaemmerung, true, true, _staubZeit, StaubWind);
        _bauProbe = (ort, bau);
    }

    /// <summary>Beim Verlassen: offene Ladeaufträge abholen (sonst bleiben sie als Leck stehen).</summary>
    private void BauauftraegeAufgeben()
    {
        _bauauftraege.Clear();
        foreach (var datei in new List<string>(_bauAngefordert)) BauModellAbholen(datei);
    }
}
