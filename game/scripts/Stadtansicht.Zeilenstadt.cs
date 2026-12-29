using System.Collections.Generic;
using System.Linq;
using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using KernRechteck = Reichsgilde.Core.Bauen.Rechteck;
using Reichsgilde.Core.Buerger;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Häuserzeilen im Spiel (Plan 3, PR 5) – ein Teil der <c>partial class Stadtansicht</c>. Die Kulissen und Einwohnerhäuser an den
/// Straßenfronten stehen als Module der Zeilen (<see cref="Zeilenbelegung"/> plant, <c>Stadtansicht.Zeilen.cs</c> liefert Module und Material):
///   • Quelle: in der Partie die Fronten und Plätze des Kerns (<c>Bauwesen.ZeilenFronten</c>, <c>Zeilenplaetze</c>, Einwohner auf den Plätzen,
///     Grundstücke als Nachbarn); im Hauptmenü die Fronten der Karte mit der Startbelegung (alle bebauten Parzellen als Kulissen).
///   • Je Abschnitt der Front EIN Netz (Trim, Strohkanten, Fenster) und dazu die Fernstufe: ein Klotznetz (Körper und Satteldach je Haus,
///     Eckenfarben und eine gemeinsame Fläche für Reet) statt des Netzes: mit der Spielkamera (orthogonal) ab dem Zoom <see cref="ZeilenFernZoom"/> für alle Zeilen,
///     mit Ego- und freier Kamera (Perspektive) je Abschnitt ab <see cref="ZeilenFernAbstand"/> Metern (Sichtweite des Knotens, ohne Überblendung).
///   • Meldet der Kern <c>ZeilenGeaendert</c> (Neubau, Abriss, Lücke wieder Kulisse, Einzug), wird im nächsten Bild neu geplant und nur der
///     Abschnitt neu gebaut, dessen Häuser sich geändert haben (Vergleich der Pläne).
///   • Einwohnerhäuser bekommen ihre Haustür (Anker „einwohner:&lt;Nummer&gt;“, Knoten im Gassennetz) – die Passanten gehen dort hinein.
/// Spieler- und KI-Häuser bleiben eigene Neubau-Modelle (Stadtansicht.Bauen.cs); in der Zeile sind sie Nachbarn (Brandwand statt Seitenfenster).
/// </summary>
public partial class Stadtansicht
{
    /// <summary>
    /// Ab diesem Zoom der Spielkamera (Bildhöhe in Metern) stehen alle Zeilen als Klotznetz (<c>--zeilenfern=&lt;zoom&gt;</c>, 0 = nie). Standard 0 (02.12.2026):
    /// am Startblick (Zoom 130) zeigte das Klotznetz nur braune Klötze ohne Fenster und sparte nur rund 10 % Zeichenaufrufe; mit Ego- und freier Kamera gilt weiter der Abstand.
    /// </summary>
    private static readonly float ZeilenFernZoom =
        float.TryParse(NeubauOption("--zeilenfern"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var m) && m >= 0 ? m : 0f;

    /// <summary>Mit perspektivischer Kamera (Ego, freie Kamera): ab so viel Metern Abstand das Klotznetz eines Abschnitts.</summary>
    private const float ZeilenFernAbstand = 140f;

    /// <summary>Spielraum beim Wechsel der Fernstufe (m), damit eine Zeile an der Grenze nicht hin und her springt.</summary>
    private const float ZeilenFernSpiel = 6f;

    /// <summary>Zustand der Fernstufe: −1 unbekannt, 0 nah (orthogonal), 1 fern (orthogonal), 2 nach Abstand (Perspektive).</summary>
    private int _zeilenFernModus = -1;

    private readonly Dictionary<string, string> _zeilenDach = new();
    private readonly Dictionary<string, List<(Vector2 Mitte, float Drehung, Vector2 Halb)>> _zeilenSperren = new();

    /// <summary>Die Körper der Häuser je Abschnitt genau (Lage der Mitte am Boden samt Drehung, halbe Breite und Tiefe): Träger der Flammen eines Blitzbrandes (<c>Stadtansicht.Blitzbrand.cs</c>).</summary>
    private readonly Dictionary<string, List<(Transform3D Lage, Vector2 Halb, ZeilenMass? Mass)>> _zeilenKoerper = new();

    /// <summary>
    /// Die Maße eines Hauses der Zeilen für Brandspuren (Flammenzunge, Rußhülle): Traufhöhe und Firsthöhe über dem Boden, Überstand des Dachs über die Wand
    /// (Giebelhaus: die halbe Traufgasse), ob der First in die Tiefe läuft (Giebel zur Gasse) oder entlang der Breite (Traufhaus)
    /// und wie hoch das dicke Strohdach über dieser Dachebene liegt (gemessen 0,3 bis 0,9 m, am First 0,4 m).
    /// </summary>
    private readonly record struct ZeilenMass(float Traufe, float First, float Ueberstand, bool Giebel, float Stroh = 0f)
    {
        /// <summary>Wo das Haus in den Netzen seines Abschnitts steckt; null bei Füllhäusern und geschätzten Maßen.</summary>
        public Hausschnitt? Schnitt { get; init; }

        /// <summary>So weit kragt das Giebelhaus zur Straße (+Z) vor und ab welcher Höhe; 0 = gerade Wand (<see cref="Zeilenplan.KragAb"/>).</summary>
        public float Krag { get; init; }
        public float KragAb { get; init; }
    }

    /// <summary>
    /// Ein Haus in den Netzen seines Abschnitts (für den Ruß, <c>Stadtansicht.Brandhuelle.cs</c>): sein Stroh in „Dach“ und „DachFern“ (Zahl 0 = kein dickes Stroh)
    /// und sein Klotz der Fernstufe (Mitte am Boden, halbe Breite und Tiefe, Firsthöhe; er füllt den ganzen Platz und ist darum größer als das Haus).
    /// </summary>
    private sealed record Hausschnitt(Brandausschnitt.Band StrohNah, Brandausschnitt.Band StrohFern, Transform3D Klotz, Vector2 KlotzHalb, float KlotzFirst);
    private readonly Dictionary<string, (Node3D Knoten, string Zeichen)> _zeilenAbschnitte = new();
    private readonly HashSet<int> _zeilenEinwohner = new();
    private Zeilenbelegung.Mischung? _zeilenMischung;
    private bool _zeilenStadt, _zeilenNeu;
    private StandardMaterial3D? _zeilenKlotzStoff;
    private Node3D? _zeilenWurzel;

    /// <summary>Helligkeit des Klotznetzes (Faktor auf die Eckenfarben; im Klicktest bei Zoom 140 zwischen 0,3 und 1 abgeglichen).</summary>
    private const float ZeilenKlotzHell = 0.7f;

    /// <summary>Wird die Stadt mit Häuserzeilen gezeigt (dann keine Einwohnerplätze der Karte)?</summary>
    public bool ZeilenStadtAktiv => _zeilenStadt;

    private sealed record ZeilenQuelle(Stadtfronten Fronten, List<Zeilenbelegung.Stueck> Stuecke, List<KernRechteck> Grundstuecke,
        List<(string Volk, double Gewicht)> Gewichte, Frontvorgaben Vorgaben, Fuellhausplan Fuell);

    /// <summary>
    /// Aus Wohnhäuser bauen: Gibt es Häuserzeilen, stehen die Häuser in ihnen (true, dann folgt <see cref="ZeilenStadtSchritte"/>), sonst bleibt es bei den
    /// Plätzen der Karte. Ab hier merkt sich die Stadt jede Meldung des Kerns, auch solange die Zeilen noch entstehen.
    /// </summary>
    private bool ZeilenStadtBeginnen()
    {
        if (_karte is null || ZeilenQuelleLesen() is null) return false;
        _zeilenStadt = true;
        if (_simulation?.Wirtschaft is { } w) w.Bauen.ZeilenGeaendert += () => _zeilenNeu = true;
        return true;
    }

    /// <summary>Jedes Bild (Stadtansicht.cs): nach einer Meldung des Kerns die geänderten Abschnitte neu bauen, die Fernstufe nachführen.</summary>
    private void ZeilenStadtPruefen()
    {
        if (!_zeilenStadt) return;
        if (_zeilenNeu && !WohnhaeuserImBau) // der erste Bau folgt noch dem Plan von seinem Anfang
        {
            _zeilenNeu = false;
            ZeilenStadtAktualisieren();
        }
        ZeilenFernstufePruefen();
        FuellhausStufePruefen();
        ZeilenBauProbe();
    }

    /// <summary>
    /// Nur für den Klicktest (Bild vorher/nachher): <c>--zeilenbau=&lt;x&gt;,&lt;z&gt;[,&lt;sekunden&gt;]</c> – nach so vielen Sekunden (Standard 20) baut der Spieler
    /// mit dem gewöhnlichen Befehl ein Fachwerkhaus an der nächsten Front bei x, z (<c>Bauwesen.AnDieFront</c>; braucht Geld, z. B. <c>--vermoegen=30000</c>).
    /// Der Kern meldet <c>ZeilenGeaendert</c>, die Zeile wird neu gebaut. Ergebnis als „[zeilen] Prüfhilfe …“ im Log.
    /// </summary>
    private void ZeilenBauProbe()
    {
        if (ZeilenBauOption is not { } text || _zeilenBauFertig || _simulation?.Wirtschaft is not { } w || _spielerKonto is null) return;
        var teile = text.Split(',');
        static double Zahl(string s) => double.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var z) ? z : 0;
        var sekunden = teile.Length >= 3 ? Zahl(teile[2]) : 20;
        if ((Time.GetTicksMsec() - _zeilenBauStart) / 1000.0 < sekunden) return;
        _zeilenBauFertig = true;
        var befehl = w.Bauen.AnDieFront(new WohnhausBauen(0, Zahl(teile[0]), teile.Length >= 2 ? Zahl(teile[1]) : 0, 0));
        if (befehl is null) { GD.Print("[zeilen] Prüfhilfe zeilenbau: keine Front in der Nähe"); return; }
        var e = _simulation.Bote.SofortAusfuehren(_spielerKonto, befehl);
        GD.Print($"[zeilen] Prüfhilfe zeilenbau bei {befehl.X:0.0}, {befehl.Z:0.0}: {(e.Erfolg ? "gebaut" : "abgelehnt")} – {e.Meldung}");
    }

    private static readonly string? ZeilenBauOption = NeubauOption("--zeilenbau");
    private bool _zeilenBauFertig;
    private readonly ulong _zeilenBauStart = Time.GetTicksMsec();

    /// <summary>
    /// Fernstufe: Die Spielkamera ist orthogonal (ihr Abstand sagt nichts) – dort entscheidet der Zoom für alle Zeilen zugleich. Mit Ego- oder freier
    /// Kamera (Perspektive) entscheidet die Sichtweite je Abschnitt (Abstand zur Mitte seines Rahmens).
    /// </summary>
    private void ZeilenFernstufePruefen()
    {
        if (GetViewport().GetCamera3D() is not { } kamera) return;
        var modus = kamera.Projection == Camera3D.ProjectionType.Orthogonal
            ? (ZeilenFernZoom > 0 && kamera.Size >= ZeilenFernZoom + (_zeilenFernModus == 1 ? -ZeilenFernSpiel : 0) ? 1 : 0)
            : 2;
        if (modus == _zeilenFernModus) return;
        _zeilenFernModus = modus;
        foreach (var (knoten, _) in _zeilenAbschnitte.Values)
        {
            if (knoten.GetNodeOrNull<MeshInstance3D>("Netz") is not { } nah || knoten.GetNodeOrNull<MeshInstance3D>("Klotz") is not { } fern) continue;
            nah.Visible = modus != 1;
            fern.Visible = modus != 0;
            (nah.VisibilityRangeEnd, nah.VisibilityRangeEndMargin) = modus == 2 ? (ZeilenFernAbstand, ZeilenFernSpiel) : (0f, 0f);
            (fern.VisibilityRangeBegin, fern.VisibilityRangeBeginMargin) = modus == 2 ? (ZeilenFernAbstand, ZeilenFernSpiel) : (0f, 0f);
            // Strohdächer folgen dem Netz: im Klotzmodus aus, sonst nach der Zoomstufe der Dächer und mit derselben Sichtweite wie das Netz
            foreach (var (name, istNah) in new[] { ("Dach", true), ("DachFern", false) })
                if (knoten.GetNodeOrNull<MeshInstance3D>(name) is { } dach)
                {
                    dach.Visible = modus != 1 && (istNah ? _zeilenDachNah : !_zeilenDachNah);
                    dach.VisibilityRangeEnd = modus == 2 ? ZeilenFernAbstand : 0f;
                    dach.VisibilityRangeEndMargin = modus == 2 ? ZeilenFernSpiel : 0f;
                }
        }
        BrandhuellenStufeSetzen(); // Stadtansicht.Brandhuelle.cs
    }

    private ZeilenQuelle? ZeilenQuelleLesen()
    {
        if (_karte is null) return null;
        if (_simulation?.Wirtschaft is { } w)
        {
            if (!w.Bauen.ZeilenAktiv || w.Bauen.ZeilenFronten is not { } fronten) return null;
            var stuecke = new List<Zeilenbelegung.Stueck>();
            var einwohner = w.Einwohnerschaft;
            foreach (var p in w.Bauen.Zeilenplaetze)
            {
                if (p.Zustand == Zeilenzustand.Frei) continue;
                if (p.Zustand == Zeilenzustand.Einwohnerhaus && einwohner.IstAktiv && einwohner.HausAufPlatz(p.Nummer) is { } haus)
                {
                    var stufe = haus.Art switch { Hausart.Ratsherrenhaus => 3, Hausart.Buergerhaus => 2, _ => 1 };
                    stuecke.Add(new(p.Parzelle.Kennung, p.Von, p.Bis, Zeilenbelegung.Art.Einwohnerhaus, VolkDerBewohner(einwohner.Bewohner(haus.Nummer)), stufe, haus.Nummer));
                }
                else stuecke.Add(new(p.Parzelle.Kennung, p.Von, p.Bis, Zeilenbelegung.Art.Kulisse));
            }
            var grund = new List<KernRechteck>();
            foreach (var g in w.Bauen.Grundstuecke)
            {
                if (g.Zustand == Bauzustand.Bauplatz) continue;
                grund.Add(g.Front ?? RechteckVon(w.Bauen.Flaeche(g)));
            }
            return new ZeilenQuelle(fronten, stuecke, grund, ZeilenGewichte(w.Daten.Buerger), w.Bauen.Zeilendaten!.Vorgaben(), w.Bauen.FuellhaeuserJetzt());
        }
        // Hauptmenü: die Fronten der Karte mit der Startbelegung
        if (_simulation is not null || _entwurf is not null || Datenvorrat.Lesekopie() is not { Zeilen: { } zd } daten) return null;
        var v = zd.Vorgaben();
        var f = _karte.FrontenMit(v);
        var start = f.Parzellen.Where(p => !p.StartFrei).Select(p => new Zeilenbelegung.Stueck(p.Kennung, 0, p.Breite, Zeilenbelegung.Art.Kulisse)).ToList();
        return new ZeilenQuelle(f, start, new List<KernRechteck>(), ZeilenGewichte(daten.Buerger), v, Fuellhausplan.Planen(f, _karte, v));
    }

    /// <summary>Gewichte der Völker der gewöhnlichen Einwohner (Daten „buerger.voelker“); ohne Daten nur Menschen.</summary>
    private static List<(string Volk, double Gewicht)> ZeilenGewichte(BuergerDaten? daten)
    {
        var liste = new List<(string, double)>();
        foreach (var volk in new[] { Volk.Mensch, Volk.Zwerg, Volk.Elb, Volk.Halbling })
            if (daten?.Voelker.TryGetValue(volk, out var g) == true && g > 0) liste.Add((volk.ToString().ToLowerInvariant(), g));
        if (liste.Count == 0) liste.Add(("mensch", 1));
        return liste;
    }

    /// <summary>Das Volk der meisten Bewohner (gleich viele: das erste in der Reihenfolge der Völker), null ohne Bewohner mit Haus der Zeilen.</summary>
    private static string? VolkDerBewohner(IEnumerable<Einwohner> bewohner)
    {
        var zahl = new int[4];
        foreach (var e in bewohner)
            switch (e.Volk) { case Volk.Mensch: zahl[0]++; break; case Volk.Zwerg: zahl[1]++; break; case Volk.Elb: zahl[2]++; break; case Volk.Halbling: zahl[3]++; break; }
        var beste = -1;
        for (var i = 0; i < 4; i++) if (zahl[i] > 0 && (beste < 0 || zahl[i] > zahl[beste])) beste = i;
        return beste < 0 ? null : Zeilenbelegung.Voelker[beste];
    }

    private static KernRechteck RechteckVon(Hausflaeche f)
    {
        var d = Mathf.DegToRad((float)f.DrehungGrad);
        var (tx, tz) = (-(double)Mathf.Sin(d), -(double)Mathf.Cos(d)); // in die Tiefe = gegen die Vorderseite
        var (rx, rz) = (-tz, tx);
        return new KernRechteck(f.X - rx * f.Breite / 2 - tx * f.Tiefe / 2, f.Z - rz * f.Breite / 2 - tz * f.Tiefe / 2, rx, rz, tx, tz, f.Breite, f.Tiefe);
    }

    /// <summary>Plant alle Zeilen neu und baut die Abschnitte, deren Häuser sich geändert haben, in einem Zug.</summary>
    private void ZeilenStadtAktualisieren()
    {
        foreach (var _ in ZeilenStadtSchritte(verteilt: false)) { }
    }

    /// <summary>
    /// <see cref="ZeilenStadtAktualisieren"/> in Teilen, beim ersten Mal entstehen alle Abschnitte. Geplant wird nach dem Stand des Kerns am Anfang. Hinter dem
    /// Ladebild gilt die Reihenfolge des Plans; ohne Ladebild entstehen die Abschnitte nächst der Kamera zuerst.
    /// </summary>
    private IEnumerable<int> ZeilenStadtSchritte(bool verteilt)
    {
        if (ZeilenQuelleLesen() is not { } q) yield break;
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        var wege = _karte!.Wege;
        // Die Völkermischung einmal je Partie (sonst wechselten Kulissen ihr Volk, wenn anderswo gebaut wird)
        _zeilenMischung ??= Zeilenbelegung.MischungFuer(q.Gewichte,
            Zeilenbelegung.Planen(q.Fronten, q.Stuecke, q.Grundstuecke, wege, new Zeilenbelegung.Mischung(q.Gewichte, 0), q.Vorgaben, FuellMitplanen(q.Fuell)));
        var plan = Zeilenbelegung.Planen(q.Fronten, q.Stuecke, q.Grundstuecke, wege, _zeilenMischung, q.Vorgaben, FuellMitplanen(q.Fuell));
        var planMs = uhr.Elapsed.TotalMilliseconds;
        yield return Wohnbauregel.Getan;
        // Die Bilder der Häuser entpackt der Hintergrund seit dem Programmstart (Vorladen.cs): warten, ohne das Fenster anzuhalten
        if (verteilt)
            foreach (var bild in ZeilenBilder)
                while (!Vorladen.Fertig(NeubauTexturen + bild)) yield return Wohnbauregel.Wartet;

        var neu = new List<(string Abschnitt, List<Zeilenbelegung.Haus> Haeuser)>();
        foreach (var h in plan)
        {
            if (neu.Count == 0 || neu[^1].Abschnitt != h.Abschnitt) neu.Add((h.Abschnitt, new List<Zeilenbelegung.Haus>()));
            neu[^1].Haeuser.Add(h);
        }
        if (verteilt && Ladebildschirm.Aktuell is null)
        {
            var blick = _kameraDrehung.Position;
            neu = neu.OrderBy(a => a.Haeuser.Min(h => blick.DistanceSquaredTo(new Vector3((float)h.Mitte.X, blick.Y, (float)h.Mitte.Z)))).ToList();
        }
        var gebaut = 0;
        var bleiben = new HashSet<string>();
        foreach (var (abschnitt, haeuser) in neu)
        {
            bleiben.Add(abschnitt);
            var zeichen = string.Join(";", haeuser);
            if (_zeilenAbschnitte.TryGetValue(abschnitt, out var alt) && alt.Zeichen == zeichen) continue;
            ZeilenAbschnittEntfernen(abschnitt);
            foreach (var teil in ZeilenAbschnittBauen(abschnitt, haeuser, zeichen)) yield return teil;
            gebaut++;
        }
        foreach (var abschnitt in _zeilenAbschnitte.Keys.Where(k => !bleiben.Contains(k)).ToList())
        {
            ZeilenAbschnittEntfernen(abschnitt);
            _zeilenAbschnitte.Remove(abschnitt);
            gebaut++;
        }
        // Einwohnerhäuser ohne Platz in den Zeilen: keine Tür mehr
        var jetzt = plan.Where(h => h.Einwohnerhaus > 0).Select(h => h.Einwohnerhaus).ToHashSet();
        foreach (var n in _zeilenEinwohner.Where(n => !jetzt.Contains(n)).ToList())
        {
            _zeilenEinwohner.Remove(n);
            _haustueren.Remove(n);
            _hausplaetze.Remove(n);
            _modellAnker.Remove("einwohner:" + n);
        }
        GD.Print($"[zeilen] Stadt: {plan.Count} Häuser in {neu.Count} Abschnitten ({plan.Count(h => h.Zeile)} in Zeilen, {plan.Count(h => h.Satz.StartsWith("halbling"))} Halblinge, "
                 + $"Halblinge am Zeilenende {_zeilenMischung.HalblingAmEnde:0.00}), {gebaut} Abschnitte gebaut, {uhr.Elapsed.TotalMilliseconds:0} ms (Planung {planMs:0} ms)");
    }

    /// <summary>Die Bilder der Stoffe aus <see cref="ZeilenStoff"/>.</summary>
    private static readonly string[] ZeilenBilder = { "haeuser_ebenen_albedo.png", "haeuser_ebenen_normal.png", "haeuser_ebenen_orm.png", "zeilen_ao_ebenen.png" };

    private void ZeilenAbschnittEntfernen(string abschnitt)
    {
        if (!_zeilenAbschnitte.TryGetValue(abschnitt, out var alt)) return;
        KnotenEntfernen(alt.Knoten);
        EgoMauerTeileEntfernen($"Zeile {abschnitt} ");
        _zeilenKoerper.Remove(abschnitt);
        if (_fuellhaeuser.Remove(abschnitt, out var fuell)) foreach (var f in fuell) FuellbrandVergessen(f); // die Modelle leben noch bis zum Ende des Bildes
        if (_zeilenSperren.Remove(abschnitt, out var sperren)) GrasBereichNeu(SperrRahmen(sperren));
    }

    private static Rect2 SperrRahmen(List<(Vector2 Mitte, float Drehung, Vector2 Halb)> sperren)
    {
        var r = new Rect2(sperren[0].Mitte, Vector2.Zero);
        foreach (var s in sperren) r = r.Expand(s.Mitte);
        return r.Grow(8);
    }

    /// <summary>
    /// Baut einen Abschnitt: ein Netz aller Module, das Klotznetz der Fernstufe, Türen der Einwohnerhäuser, Sperrflächen. In Teilen (ein Modell laden, ein Haus,
    /// ein Netz); in <see cref="_zeilenAbschnitte"/> steht er erst, wenn er fertig ist.
    /// </summary>
    private IEnumerable<int> ZeilenAbschnittBauen(string abschnitt, List<Zeilenbelegung.Haus> haeuser, string zeichen)
    {
        // Was die Häuser zum ersten Mal brauchen, jedes Modell für sich laden (auf dem Hauptfaden, Vorladeregel.cs)
        foreach (var satz in haeuser.Select(h => h.Satz).Distinct())
        {
            if (_zeilenSaetze.ContainsKey(satz)) continue;
            ZeilenModule(satz);
            yield return Wohnbauregel.Getan;
        }
        foreach (var art in haeuser.Select(h => Fuellhaeuser.Ist(h.Modul) ? Fuellhaeuser.Von(h.Modul) : null).Distinct())
            for (var stufe = 0; art is not null && stufe <= 2; stufe++)
            {
                var datei = $"{FuellOrdner}{art.Datei}_lod{stufe}";
                if (_modellSzenen.ContainsKey(datei)) continue;
                Modell(datei);
                yield return Wohnbauregel.Getan;
            }
        var knoten = new Node3D { Name = ("Zeile_" + abschnitt).ValidateNodeName() };
        if (_zeilenWurzel is null) AddChild(_zeilenWurzel = new Node3D { Name = "Haeuserzeilen" }); // alle Zeilen unter einem Knoten (Zeichenanalyse: eine Gruppe)
        _zeilenWurzel.AddChild(knoten);
        var sammler = new Dictionary<string, ZeilenSammler> { ["trim"] = new(), ["kante"] = new(), ["fenster"] = new() };
        var dachNah = new ZeilenSammler();
        var dachFern = new ZeilenSammler();
        int Varianten(string satz, string name)
        {
            if (ZeilenModule(satz) is not { } m) return 0;
            var n = 0;
            while (m.ContainsKey(Zeilenplan.VariantenName(name, n))) n++;
            return n;
        }
        // Fester Schlüssel je Haus (Parzelle und Stelle), damit Farbe und Lochbild bleiben, wenn nebenan neu gebaut wird
        static int Schluessel(Zeilenbelegung.Haus h) => (int)(Zeilenplan.Streuwert(h.Parzelle + "|" + Mathf.RoundToInt((float)h.Von * 10)) & 0x7fffffff);
        var wahl = Zeilenplan.VariantenWahl("", haeuser.Select(h => (h.Satz, h.Modul, Schluessel(h))).ToList(), Varianten);
        var sperren = new List<(Vector2, float, Vector2)>();
        var koerperListe = new List<(Transform3D, Vector2, ZeilenMass?)>();
        var klotz = new SurfaceTool();
        klotz.Begin(Mesh.PrimitiveType.Triangles);
        SurfaceTool? reet = null;
        for (var i = 0; i < haeuser.Count; i++)
        {
            var h = haeuser[i];
            if (Fuellhaeuser.Ist(h.Modul))
            {
                // Füllhaus: eigenes Objekt mit eigenem Modell, nicht im Netz des Abschnitts und ohne Klotz (Stadtansicht.Fuellhaeuser.cs)
                var (fx, fz) = h.Mitte;
                FuellhausSetzen(knoten, abschnitt, h, i, BodenHoehe((float)fx, (float)fz), sperren, koerperListe);
                yield return Wohnbauregel.Getan;
                continue;
            }
            if (ZeilenModule(h.Satz) is not { } module) continue;
            var schluessel = Schluessel(h);
            var (putz, akzent) = ZeilenFarben(h.Parzelle, schluessel, h.Satz);
            var (volk, stufe) = ZeilenVolk(h.Satz);
            var ebene = Steinebenen.Ebene(volk, stufe);
            var aoEbene = Zeilenplan.AoEbene(h.Satz);
            var (mx, mz) = h.Mitte;
            var y = BodenHoehe((float)mx, (float)mz);
            var (ersterKoerper, strohNah, strohFern) = (koerperListe.Count, dachNah.Laenge, dachFern.Laenge);
            foreach (var l in Zeilenplan.Glied(h.Satz, h.Modul, (float)h.Ox, (float)h.Oz, (float)h.Ex, (float)h.Ez, (float)h.Tx, (float)h.Tz, i, h.NachbarLinks, h.NachbarRechts))
            {
                var koerper = Zeilenplan.Breite(l.Modul) > 0;
                var anzahl = Varianten(l.Satz, l.Modul);
                var name = anzahl == 0 ? l.Modul
                    : Zeilenplan.VariantenName(l.Modul, koerper ? wahl[i] : Zeilenplan.Variante("", schluessel, l.Modul + (l.Gespiegelt ? "|r" : "|l"), anzahl));
                if (!module.TryGetValue(name, out var modul)) continue;
                var lage = ZeilenModellLage(l, y);
                var buendig = modul.Dach is not null && l.Modul == "k_g8" && h.EckGiebel != 0;
                var profil = Traufprofil.Modul(l, Traufen(h));
                modul.Anhaengen(sammler, dachNah, dachFern, lage, buendig,
                    buendig ? profil with { Seiten = profil.Seiten with { Hinten = false } } : profil,
                    new Color(putz.R, putz.G, putz.B, ebene), new Color(akzent.R, akzent.G, akzent.B, aoEbene));
                if (!koerper) continue;
                var gerade = ZeilenLage(l with { Gespiegelt = false }, y);
                if (h.Einwohnerhaus > 0 && modul.Tuer is { } tuer) ZeilenTuerSetzen(knoten, h, gerade.Basis, lage * tuer);
                var ein = Zeilenplan.StellungVon(l.Modul) == Zeilenplan.Stellung.Giebel ? Zeilenplan.Ein : 0f;
                var mitte = lage * new Vector3(l.Breite / 2f, 0, -Zeilenplan.Tiefe / 2f);
                var halb = new Vector3((l.Breite / 2f - ein) * lage.Basis.X.Length(), 2f, Zeilenplan.Tiefe / 2f * lage.Basis.Z.Length());
                EgoMauerTeil(new Aabb(-halb, halb * 2f), new Transform3D(gerade.Basis, mitte + 2f * Vector3.Up), $"Zeile {abschnitt} Haus {i}");
                ZeilenMass? mass = null;
                if (Zeilenplan.SatzVon(l.Satz) is { } masse)
                {
                    var giebel = Zeilenplan.StellungVon(l.Modul) == Zeilenplan.Stellung.Giebel;
                    mass = new ZeilenMass(masse.Traufhoehe, giebel ? masse.Traufhoehe + l.Breite / 2f * masse.NeigungGiebel : Zeilenplan.Firsthoehe(masse), giebel ? Zeilenplan.Ein : 0.3f, giebel, modul.Dach is null ? 0f : 0.6f)
                        { Krag = giebel ? masse.Krag * lage.Basis.Z.Length() : 0f, KragAb = Zeilenplan.KragAb(masse) };
                }
                koerperListe.Add((new Transform3D(gerade.Basis, mitte), new Vector2(halb.X, halb.Z), mass));
                if (h.Einwohnerhaus > 0)
                {
                    // Klickfläche wie bei einem Einzelhaus: derselbe Klick (Auswahl, Tafel) über die Kennung des Einwohners; die Mauer fürs Ego steht schon (EgoMauerTeil)
                    var mitteKlick = mitte + 4f * Vector3.Up;
                    Klickflaeche("einwohner:" + h.Einwohnerhaus, mitteKlick, new Vector3(halb.X * 2f, 8f, halb.Z * 2f), knoten, gerade.Basis.GetEuler().Y).GetParent().SetMeta("ego_frei", true);
                }
                sperren.Add((new Vector2((float)mx, (float)mz), Mathf.Atan2(-(float)h.Tx, -(float)h.Tz), new Vector2(l.Breite / 2f, Zeilenplan.Tiefe / 2f)));
            }
            // Dem Körper mitgeben, wo sein Stroh und sein Klotz liegen: Brennt das Haus, schneidet die Rußhülle es dort aus
            if (Zeilenplan.SatzVon(h.Satz) is { } klotzSatz)
            {
                var klotzHalb = new Vector2((float)h.Breite / 2f, Zeilenplan.Tiefe / 2f);
                var platz = ZeilenLage(new Zeilenplan.Lage(h.Satz, h.Modul, (float)h.Ox, (float)h.Oz, (float)h.Ex, (float)h.Ez, (float)h.Tx, (float)h.Tz, (float)h.Breite, false, i), y);
                var schnitt = new Hausschnitt(new Brandausschnitt.Band(strohNah, dachNah.Laenge - strohNah), new Brandausschnitt.Band(strohFern, dachFern.Laenge - strohFern),
                    platz * new Transform3D(Basis.Identity, new Vector3(klotzHalb.X, 0, -klotzHalb.Y)), klotzHalb, klotzSatz.Traufhoehe + klotzHalb.X * klotzSatz.NeigungGiebel);
                for (var k = ersterKoerper; k < koerperListe.Count; k++)
                    if (koerperListe[k] is var (koerperLage, koerperHalb, koerperMass) && koerperMass is { } gemessen)
                        koerperListe[k] = (koerperLage, koerperHalb, gemessen with { Schnitt = schnitt });
            }
            ZeilenKlotz(klotz, ref reet, h, y, putz);
            yield return Wohnbauregel.Getan;
        }
        var netz = new ArrayMesh { ResourceName = "Zeile_" + abschnitt };
        foreach (var (art, s) in sammler)
        {
            if (s.Leer) continue;
            var flaeche = netz.GetSurfaceCount();
            s.Anhaengen(netz, art == "fenster");
            netz.SurfaceSetMaterial(flaeche, art switch { "kante" => ZeilenStoff(true), "fenster" => FensterStoff(Fenstergruppe.Wohnen), _ => ZeilenStoff(false) });
            yield return Wohnbauregel.Getan;
        }
        var nah = new MeshInstance3D { Name = "Netz", Mesh = netz };
        knoten.AddChild(nah);
        ZeilenDachKnoten(knoten, abschnitt, dachNah, dachFern);
        yield return Wohnbauregel.Getan;
        {
            klotz.SetMaterial(ZeilenKlotzStoff());
            var fernnetz = klotz.Commit();
            if (reet is not null)
            {
                var daten = reet.CommitToArrays();
                Fernreet(daten);
                fernnetz.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, daten);
                fernnetz.SurfaceSetMaterial(fernnetz.GetSurfaceCount() - 1, ZeilenStrohStoff());
            }
            var fern = new MeshInstance3D { Name = "Klotz", Mesh = fernnetz, Visible = false };
            knoten.AddChild(fern);
            _zeilenFernModus = -1; // im nächsten Bild für den neuen Abschnitt setzen
        }
        if (sperren.Count > 0)
        {
            _zeilenSperren[abschnitt] = sperren;
            _zeilenKoerper[abschnitt] = koerperListe;
            GrasBereichNeu(SperrRahmen(sperren));
        }
        _zeilenAbschnitte[abschnitt] = (knoten, zeichen);
        yield return Wohnbauregel.Getan;
    }

    /// <summary>Die Haustür eines Einwohnerhauses: Anker (für Passanten und Diebe) und Knoten im Gassennetz vor der Tür.</summary>
    private void ZeilenTuerSetzen(Node3D knoten, Zeilenbelegung.Haus h, Basis basis, Vector3 tuer)
    {
        var n = h.Einwohnerhaus;
        var anker = new Node3D { Name = $"Tuer_einwohner_{n}", Transform = new Transform3D(basis, tuer) };
        knoten.AddChild(anker);
        var kennung = "einwohner:" + n;
        _modellAnker[kennung] = (anker, null);
        var drehung = Mathf.Atan2(-(float)h.Tx, -(float)h.Tz);
        var (mx, mz) = h.Mitte;
        var platz = new Hausplatz(new Vector3((float)mx, 0, (float)mz), drehung, new Vector2((float)h.Breite, Zeilenplan.Tiefe));
        _hausplaetze[n] = platz;
        _platzKennung[platz] = kennung;
        _haustueren[n] = AnWegAnschliessen(new Vector3(tuer.X, 0, tuer.Z) + platz.Vorne * VorplatzBreite);
        _zeilenEinwohner.Add(n);
    }

    /// <summary>Fernstufe: Körper (Traufhöhe des Satzes) und Satteldach mit dem First in die Tiefe (Giebel zur Straße), Wand in der Putzfarbe.</summary>
    private void ZeilenKlotz(SurfaceTool st, ref SurfaceTool? reet, Zeilenbelegung.Haus h, float y, Color putz)
    {
        if (Zeilenplan.SatzVon(h.Satz) is not { } satz) return;
        var e = new Vector3((float)h.Ex, 0, (float)h.Ez);
        var t = new Vector3((float)h.Tx, 0, (float)h.Tz);
        var o = new Vector3((float)h.Ox, y, (float)h.Oz);
        var b = (float)h.Breite;
        var tief = Zeilenplan.Tiefe;
        var hoch = satz.Traufhoehe;
        var first = hoch + b / 2f * satz.NeigungGiebel;
        // Farben wie die Häuser aus der Nähe im Mittel: Putz halb mit dem Braun des Fachwerks, Dächer gedeckt (abgeglichen am Bild bei Zoom 140)
        var wand = putz.Lerp(new Color(0.40f, 0.30f, 0.20f), 0.6f).Darkened(0.1f);
        var dach = (_zeilenDach.TryGetValue(h.Satz, out var art) ? art : "") switch
        {
            "Strohkante" => new Color(0.36f, 0.26f, 0.15f),
            "Schieferkante" => new Color(0.17f, 0.18f, 0.21f),
            _ => new Color(0.38f, 0.20f, 0.14f),
        };
        var up = Vector3.Up;
        var stroh = false;
        void Viereck(Vector3 a, Vector3 b2, Vector3 c, Vector3 d, Vector3 normale, Color farbe)
        {
            Dreieck(a, b2, c, normale, farbe);
            Dreieck(a, c, d, normale, farbe);
        }
        void Dreieck(Vector3 a, Vector3 b2, Vector3 c, Vector3 normale, Color farbe)
        {
            st.SetColor(farbe); st.SetNormal(normale);
            // Godot zeichnet Dreiecke im Uhrzeigersinn (von außen gesehen) als Vorderseite: die Reihenfolge nach der Normalen richten
            var reihe = (b2 - a).Cross(c - a).Dot(normale) > 0 ? new[] { a, c, b2 } : new[] { a, b2, c };
            foreach (var p in reihe)
            {
                if (stroh) st.SetColor(new Color(.5f, .5f, .5f, Mathf.Clamp((p.Y - y - hoch) / 12f, 0f, 1f)));
                st.AddVertex(p);
            }
        }
        var v0 = o; var v1 = o + e * b; var v2 = v1 + t * tief; var v3 = o + t * tief;
        var h0 = up * hoch;
        Viereck(v0, v1, v1 + h0, v0 + h0, -t, wand);          // vorn
        Viereck(v2, v3, v3 + h0, v2 + h0, t, wand);           // hinten
        Viereck(v3, v0, v0 + h0, v3 + h0, -e, wand);          // links
        Viereck(v1, v2, v2 + h0, v1 + h0, e, wand);           // rechts
        var mitteVorn = o + e * (b / 2f) + up * first;
        var mitteHinten = mitteVorn + t * tief;
        Dreieck(v0 + h0, v1 + h0, mitteVorn, -t, wand);       // Giebel zur Straße
        Dreieck(v2 + h0, v3 + h0, mitteHinten, t, wand);
        var nl = (-e * satz.NeigungGiebel + up).Normalized();
        var nr = (e * satz.NeigungGiebel + up).Normalized();
        // Nur echte Reetmodule. Auch Schindeln und Ziegel heißen im Trim teils „Stroh“.
        if (_reet.ContainsKey(h.Satz + "_" + h.Modul))
        {
            if (reet is null)
            {
                reet = new SurfaceTool();
                reet.Begin(Mesh.PrimitiveType.Triangles);
            }
            st = reet;
            stroh = true;
        }
        Viereck(v0 + h0, mitteVorn, mitteHinten, v3 + h0, nl, dach);
        Viereck(mitteVorn, v1 + h0, v2 + h0, mitteHinten, nr, dach);
    }

    private StandardMaterial3D ZeilenKlotzStoff() => _zeilenKlotzStoff ??= new StandardMaterial3D
    {
        ResourceName = "Zeile Fernstufe",
        VertexColorUseAsAlbedo = true,
        VertexColorIsSrgb = true,
        // Die Trim-Shader der Häuser dunkeln im Licht der Sonne stärker ab als ein Standardmaterial: angeglichen am Bild bei Zoom 140
        AlbedoColor = new Color(ZeilenKlotzHell, ZeilenKlotzHell, ZeilenKlotzHell),
        Roughness = 1f,
    };
}
