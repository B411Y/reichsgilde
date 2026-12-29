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
        _vorladen.RemoveWhere(ModellBereit);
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

    /// <summary>Modelle eines nach dem anderen laden, damit nicht alle in ein Bild fallen.</summary>
    private IEnumerable<int> ModelleLadenSchritte(params string[] dateien)
    {
        foreach (var datei in dateien)
            while (!ModellBereit(datei)) yield return 1;
    }

    private ulong _modellBild; // in diesem Bild hat schon ein Modell geladen

    /// <summary>
    /// <c>true</c>, sobald <see cref="Modell"/> nichts mehr laden muss. Fehlt das Modell, lädt es hier: auf dem Hauptfaden (nie im Hintergrund,
    /// <see cref="Vorladeregel"/>), höchstens eines je Bild.
    /// </summary>
    private bool ModellBereit(string datei)
    {
        if (_modellSzenen.ContainsKey(datei)) return true;
        if (_modellBild == Engine.GetProcessFrames()) return false;
        _modellBild = Engine.GetProcessFrames();
        Modell(datei);
        return true;
    }

    // ── Modelltausch beim Ausbau (Gießerei) ───────────────────────────────

    private readonly Dictionary<Betrieb, ulong> _modelltausch = new(); // seit wann der Tausch ansteht
    private bool _innenSpaeter;

    /// <summary>
    /// Darf das Gebäude jetzt getauscht werden? Im laufenden Spiel erst nach dem Hammerschlag und wenn die Modelle für außen und innen geladen sind
    /// (jedes in einem eigenen Bild); der Tausch selbst geschieht dann in einem Bild.
    /// </summary>
    private bool ModelltauschBereit(Betrieb betrieb)
    {
        if (!BauVerteilt) return true;
        if (!_modelltausch.TryGetValue(betrieb, out var seit)) _modelltausch[betrieb] = seit = Time.GetTicksMsec();
        var aussen = Schmiedmodell.Aussen(WerkstattModellDatei(betrieb.Artdaten.Beruf), Modellstufe(betrieb.Stufe), _schmiedAlt);
        var innen = InnenModellDatei(StilVon(betrieb.Artdaten.Beruf), betrieb.Stufe);
        var geladen = ModellBereit(aussen) && (innen is null || ModellBereit(innen));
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
    /// Die Rückfrage „Neubau“ ist offen: das Modell des Vorhabens schon laden, im nächsten Bild. Es bleibt auch nach „Zurück“ im Modellspeicher
    /// (wie jedes einmal gebrauchte Modell).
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
        if (datei is not null) _vorladen.Add(datei);
    }

    private readonly HashSet<string> _vorladen = new(); // beim Öffnen einer Rückfrage vorgemerkt, noch nicht geladen

    private (Node3D Ort, Rohbau? Bau)? _bauProbe;

    /// <summary>
    /// Hinter dem Ladebild: eine Baustelle am Blickpunkt ein paar Bilder lang zeigen, damit ihre Modelle, Netze und Pipelines schon da sind, wenn im
    /// Spiel zum ersten Mal gebaut wird. Dazu der Stoff der Häuser mit eigenem Bild (<see cref="WetterbildVorwaermen"/>). <c>false</c> räumt alles wieder weg.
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
        WetterbildVorwaermen(ort);
        var bau = RohbauErstellen(ort, NeubauModell(haus, stelle), Transform3D.Identity, 0);
        bau?.Setzen(0.5f, StaubDaemmerung, true, true, _staubZeit, StaubWind, _kamera.Size);
        _bauProbe = (ort, bau);
    }

    private bool _schmiedeGezeigt; // steht schon eine Schmiede (ModellEinsetzen)?

    /// <summary>
    /// Kleine Würfel mit einem Stoff mit eigenem Bild (<see cref="Wetterbild"/>): Sonst übersetzte die Grafikkarte die Shader der Schmiede erst beim ersten
    /// Bau. Immer die Fassung der Baustelle, dazu die des fertigen Hauses, wenn noch keine Schmiede steht (der Kölner Dom hat andere Eckdaten und zählt
    /// nicht). Je Fassung zwei Netze: nah gepackte, fern (ein einfaches Dach) und im offenen Rohbau ungepackte Eckdaten; jede Art braucht eigene Pipelines.
    /// </summary>
    private void WetterbildVorwaermen(Node3D ort)
    {
        if (_oberflaeche is not { } details) return;
        var bild = ImageTexture.CreateFromImage(Image.CreateEmpty(4, 4, true, Image.Format.Rgb8));
        var stoff = new StandardMaterial3D
        {
            AlbedoTexture = bild, NormalEnabled = true, NormalTexture = bild, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
        stoff.SetMeta(Wetterbild.Merkmal, true);
        var felder = new BoxMesh().GetMeshArrays(); // Lage, Normale, Tangente, UV und Index wie die Schmiede
        foreach (var gepackt in new[] { true, false })
        {
            var netz = new ArrayMesh();
            netz.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, felder, flags: gepackt ? Mesh.ArrayFormat.FlagCompressAttributes : 0);
            var x = gepackt ? -1f : 1f;
            ort.AddChild(new MeshInstance3D { Mesh = netz, MaterialOverride = details.RohbauStoff(stoff), Position = new Vector3(x, 9f, 2f) });
            if (!_schmiedeGezeigt) ort.AddChild(new MeshInstance3D { Mesh = netz, MaterialOverride = stoff, Position = new Vector3(x, 9f, 0f) });
        }
    }

    /// <summary>Beim Verlassen: Angefangenes vergessen.</summary>
    private void BauauftraegeAufgeben()
    {
        _bauauftraege.Clear();
        _vorladen.Clear();
        _modelltausch.Clear();
        _wohnbau = null; // die Wohnhäuser, falls mitten im Einzug beendet wird (Stadtansicht.Wohnviertel.cs)
    }
}
