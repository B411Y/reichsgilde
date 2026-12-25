using System;
using System.Collections.Generic;
using Godot;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Baustellen im laufenden Spiel über mehrere Bilder aufbauen (ein Neubau kostete rund 1,5 s in einem Bild): je Bild ein Schritt, sichtbar erst,
/// wenn alles steht. Die Aufträge gehören zu ihrem Knoten: Wird er freigegeben (Abriss, neuer Stand, Szene verlassen), verfällt der Auftrag.
/// </summary>
public partial class Stadtansicht
{
    /// <summary>Frühestens so lange nach dem Auftrag wird die Baustelle sichtbar (bzw. getauscht): der Hammerschlag am Zeiger (etwa 0,35 s) ist dann vorbei.</summary>
    private const ulong BauWartenMs = 400;

    /// <summary>Nach so vielen Millisekunden in einem Bild beginnt kein weiterer Schritt (ein Schritt kostet bis rund 16 ms).</summary>
    private const double BauBildZeit = 8;

    private readonly List<(Node3D Ort, IEnumerator<int> Schritte)> _bauauftraege = new();
    private readonly HashSet<string> _bauAngefordert = new();
    private readonly HashSet<string> _bauGescheitert = new(); // nicht wieder anfordern, sonst würde nie fertig geladen

    /// <summary>Verteilt wird nur im laufenden Spiel; beim Laden und in der Kartenwerkstatt steht alles sofort.</summary>
    private bool BauVerteilt => _simulation is not null && _entwurf is null && !Hauptszene.AufbauLaeuft && Ladebildschirm.Aktuell is null;

    /// <summary>Die Schritte melden 0 (getan, der nächste darf folgen) oder 1 (wartet: in diesem Bild nicht weiter).</summary>
    private void BauArbeit(Node3D ort, IEnumerable<int> schritte, bool verteilt)
    {
        if (!verteilt) { foreach (var _ in schritte) { } return; }
        _bauauftraege.Add((ort, schritte.GetEnumerator()));
    }

    /// <summary>Jedes Bild: Schritte des ältesten Auftrags, bis er wartet oder <see cref="BauBildZeit"/> erreicht ist.</summary>
    private void BauauftraegeWeiter()
    {
        if (_vorladen.Count > 0) _vorladen.RemoveWhere(ModellImHintergrund); // fertig Geladenes abholen
        _bauauftraege.RemoveAll(a => !IsInstanceValid(a.Ort) || a.Ort.IsQueuedForDeletion());
        if (_bauauftraege.Count == 0) return;
        var auftrag = _bauauftraege[0];
        _bauauftraege.RemoveAt(0); // wirft ein Schritt, ist der Auftrag weg statt in jedem Bild wieder zu werfen
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        do
            if (!auftrag.Schritte.MoveNext()) return;
        while (auftrag.Schritte.Current == 0 && uhr.Elapsed.TotalMilliseconds < BauBildZeit);
        _bauauftraege.Insert(0, auftrag);
    }

    /// <summary>Modelle im Hintergrund laden, damit der erste Zugriff nicht ein Bild lang dauert.</summary>
    private IEnumerable<int> ModelleLadenSchritte(params string[] dateien)
    {
        foreach (var datei in dateien)
            while (!ModellImHintergrund(datei)) yield return 1;
    }

    /// <summary>Stößt das Laden im Hintergrund an; <c>true</c>, sobald <see cref="Modell"/> nicht mehr warten muss.</summary>
    private bool ModellImHintergrund(string datei)
    {
        var pfad = $"res://assets/modelle/{datei}.glb";
        if (_modellSzenen.ContainsKey(datei) || _bauGescheitert.Contains(datei)) return true;
        if (!_bauAngefordert.Contains(datei))
        {
            if (!ResourceLoader.Exists(pfad) || ResourceLoader.LoadThreadedRequest(pfad) != Error.Ok) return true; // dann lädt Modell() wie bisher
            _bauAngefordert.Add(datei);
        }
        if (ResourceLoader.LoadThreadedGetStatus(pfad) == ResourceLoader.ThreadLoadStatus.InProgress) return false;
        BauModellAbholen(datei);
        return true;
    }

    // ── Modelltausch beim Ausbau (Gießerei) ───────────────────────────────

    private readonly Dictionary<Betrieb, ulong> _modelltausch = new(); // seit wann der Tausch ansteht
    private bool _innenSpaeter;

    /// <summary>
    /// Darf das Gebäude jetzt getauscht werden? Im laufenden Spiel erst nach dem Hammerschlag und wenn die Modelle für außen und innen im Hintergrund
    /// geladen sind; der Tausch selbst geschieht dann in einem Bild.
    /// </summary>
    private bool ModelltauschBereit(Betrieb betrieb)
    {
        if (!BauVerteilt) return true;
        if (!_modelltausch.TryGetValue(betrieb, out var seit)) _modelltausch[betrieb] = seit = Time.GetTicksMsec();
        var aussen = Schmiedmodell.Aussen(WerkstattModellDatei(betrieb.Artdaten.Beruf), Modellstufe(betrieb.Stufe), _schmiedAlt);
        var innen = InnenModellDatei(StilVon(betrieb.Artdaten.Beruf), betrieb.Stufe);
        var geladen = ModellImHintergrund(aussen) & (innen is null || ModellImHintergrund(innen)); // beide gleich anstoßen
        if (!geladen || Time.GetTicksMsec() - seit < BauWartenMs) return false;
        _modelltausch.Remove(betrieb);
        GD.Print($"[bau] {aussen}: Tausch nach {Time.GetTicksMsec() - seit} ms");
        return true;
    }

    /// <summary>Der Raum des eigenen Betriebs entsteht nach dem Tausch in einem eigenen Bild; wer vorher hineingeht, baut ihn beim Betreten.</summary>
    private void InnenNachholen(BetriebsAnsicht ansicht)
    {
        if (ansicht.Gruppe is { } gruppe) BauArbeit(gruppe, InnenSchritte(ansicht), true);
    }

    private IEnumerable<int> InnenSchritte(BetriebsAnsicht ansicht)
    {
        yield return 1; // nicht im Bild des Tauschs
        InnenSicherstellen(ansicht);
    }

    /// <summary>
    /// Die Rückfrage „Neubau“ ist offen: das Modell des Vorhabens schon im Hintergrund laden. Es bleibt auch nach „Zurück“ im Modellspeicher
    /// (wie jedes einmal gebrauchte Modell), ein offener Auftrag wird spätestens beim Verlassen der Szene abgeholt.
    /// </summary>
    public void NeubauVorladen(BauBefehl befehl)
    {
        if (_simulation?.Wirtschaft is not { } w) return;
        var datei = befehl switch
        {
            WerkstattBauen werkstatt => Schmiedmodell.Aussen(WerkstattModellDatei(w.Daten.Art(werkstatt.Art).Beruf), 1, _schmiedAlt),
            WohnhausBauen wohnhaus when Katalog?.Wohnhaus(wohnhaus.Stufe)?.Modell is { } haus =>
                NeubauModell(haus, new Vector3((float)befehl.X, 0, (float)befehl.Z), NeubauVolk(w, _spielerKonto)),
            _ => null,
        };
        if (datei is not null && !ModellImHintergrund(datei)) _vorladen.Add(datei);
    }

    private readonly HashSet<string> _vorladen = new(); // beim Öffnen einer Rückfrage angefordert, noch nicht abgeholt

    private void BauModellAbholen(string datei)
    {
        if (!_bauAngefordert.Remove(datei)) return;
        var szene = ResourceLoader.LoadThreadedGet($"res://assets/modelle/{datei}.glb") as PackedScene;
        if (szene is not null) _modellSzenen[datei] = szene;
        else _bauGescheitert.Add(datei); // Modell() versucht und meldet es wie bisher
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
        bau?.Setzen(0.5f, StaubDaemmerung, true, true, _staubZeit, StaubWind, _kamera.Size);
        _bauProbe = (ort, bau);
    }

    /// <summary>Beim Verlassen: offene Ladeaufträge abholen (sonst bleiben sie als Leck stehen).</summary>
    private void BauauftraegeAufgeben()
    {
        _bauauftraege.Clear();
        _vorladen.Clear();
        _modelltausch.Clear();
        foreach (var datei in new List<string>(_bauAngefordert)) BauModellAbholen(datei);
    }
}
