using Godot;
using Reichsgilde.Core.Gefahren;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Blitzschlag (Teil der <c>partial class Stadtansicht</c>; Wunsch des Nutzers vom 2.11.2026). Der Kern entscheidet, wann und wo der Blitz einschlägt
/// und wie lange es brennt (<see cref="Blitzwesen"/>); die Darstellung liest nur <see cref="Blitzwesen.Einschlaege"/>:
/// <list type="bullet">
/// <item><b>Einschlag</b>: ein sichtbarer, gezackter Strahl aus den Wolken auf das Dach, ein heller Lichtblitz am Ort und der direkte Einschlag
/// (<see cref="BlitzEinschlag"/>: hellster Blitz, die laute Einschlag-Aufnahme fast ohne Verzögerung). Nur, wenn es gerade geschieht – nach dem Laden
/// brennt ein laufendes Feuer ohne neuen Blitz weiter.</item>
/// <item><b>Feuer</b>: Werkstätten und Wohnhäuser zünden über ihren Weg in Stadtansicht.Feuer.cs (der Kern meldet Reparatur bzw. Instandsetzung);
/// Kirchen, Rathaus, Einwohner- und Kulissenhäuser hier: das Modell an der Stelle des Einschlags brennt so lange wie im Kern, danach schwelt es, und
/// das Dach bleibt bis zum Jahresende rußig (der Kern vergisst die Einschläge zum Jahreswechsel).</item>
/// <item><b>Feuerglocke</b>: Ein paar Sekunden nach dem Einschlag läutet die nächste Kirche Sturm, bis das Feuer aus ist (<see cref="KlangSturmlaeuten"/>).</item>
/// <item><b>Löschkette</b>: Passanten laufen herbei und reichen Eimer (Stadtansicht.Loeschkette.cs).</item>
/// </list>
/// Welches Modell brennt, sucht <see cref="ModellBei"/> an der Stelle des Kerns unter allen eingesetzten Modellen (<see cref="ModellMerken"/>).
/// </summary>
public partial class Stadtansicht
{
    /// <summary>Alle eingesetzten Modelle der Stadt (auch die Blöcke der Bauten ohne Modell), um das Gebäude an einer Stelle zu finden.</summary>
    private readonly List<ModellInstanz> _alleModelle = new();
    private int _modelleAufraeumenAb = 1000;

    /// <summary>Was schon im ersten Bild der Partie im Kern stand (nach dem Laden), ist kein frischer Einschlag: kein Strahl, keine Glocke.</summary>
    private bool _blitzeGesehen;

    private void ModellMerken(ModellInstanz modell)
    {
        if (_alleModelle.Count >= _modelleAufraeumenAb)
        {
            _alleModelle.RemoveAll(m => !IsInstanceValid(m.Wurzel));
            _modelleAufraeumenAb = Math.Max(1000, _alleModelle.Count * 2); // erst wieder bei doppelt so vielen
        }
        _alleModelle.Add(modell);
    }

    /// <summary>Was die Darstellung zu einem Einschlag des Kerns weiß.</summary>
    private sealed class Blitzansicht
    {
        public required Blitzeinschlag Einschlag { get; init; }
        public ModellInstanz? Modell { get; set; }
        /// <summary>Brennt im Weg dieser Datei (nicht Werkstatt, nicht Wohnhaus eines Hauses)?</summary>
        public bool Hier { get; init; }
        public bool Russ { get; set; }
        public required long? Alarmminute { get; init; }
        public bool AufbauBegonnen { get; set; }
        public Loeschkette? Kette { get; set; }
        /// <summary>Haus der Zeilen: Träger des Feuers (leerer Knoten bei Null) samt den Ankern für Fenster und Dach, <see cref="ZeilenAnker"/>.</summary>
        public ModellInstanz? Zeile { get; set; }
        /// <summary>Haus der Zeilen, das ein Füllhaus (eigenes Modell) ist: sein Brandschaden (<see cref="ZeilenBrandschadenSetzen"/>), den der Jahreswechsel wieder abnimmt.</summary>
        public ModellInstanz? Fuell { get; set; }
        /// <summary>Haus der Zeilen: der Knoten des Abschnitts, an dem der Ruß zuletzt angebracht wurde; ist er weg, wurde neu gebaut (<see cref="ZeilenAbschnittWeg"/>).</summary>
        public Node3D? Abschnitt { get; set; }
        /// <summary>Haus der Zeilen ohne eigenes Modell: Mitte des berußten Körpers, damit nach einem Neubau kein Nachbar den Ruß bekommt.</summary>
        public Vector3? Mitte { get; set; }
        public (List<FensterAnker> Fenster, List<DachAnker> Dach)? Anker { get; set; }
    }

    private readonly HashSet<int> _brandnachbarn = new();

    private FigurRezept? HelferRezept(Eimerkette plan, int i)
    {
        if (plan.Hilfe?.Helfer[i] is not { } h || _simulation?.Wirtschaft is not { } w) return null;
        if (h.Art == Helferart.Nachbar && w.Einwohnerschaft.Nummer(h.Nummer) is { } e)
            return FigurenBaukasten.Von(e, _simulation.Zeit.Jahr);
        if (h.Art == Helferart.Arbeiter && w.BetriebMitName(h.Herkunft)?.ArbeiterNr(h.Nummer) is { } a)
            return FigurenBaukasten.Von(a, w.UrsprungsName(h.Herkunft), w.Personal, plan.Start);
        return null;
    }

    // Die Aufstellung kann den Endpunkt längs der Reihe versetzen oder am Ufer verteilen.
    private Vector3[] ZugangZumPlatz(Brandhelfer h, Vector3 platz)
    {
        var weg = h.Weg.Select(Stadtpunkt).ToArray();
        if (ZugangFrei(weg[^2], platz)) weg[^1] = platz;
        else return [.. weg, platz];
        return weg;
    }

    private readonly Dictionary<Blitzeinschlag, Blitzansicht> _blitze = new(ReferenceEqualityComparer.Instance);

    /// <summary>Der Einschlag des Kerns, der zu dieser Spielminute genau dieses Gebäude entzündete – oder null.</summary>
    private Blitzeinschlag? BlitzUm(string kennung, long start) =>
        _simulation?.Wirtschaft?.Blitz is { IstAktiv: true } b ? b.Einschlaege.LastOrDefault(e => e.Minute == start &&
            kennung == (e.Ziel.Betrieb?.Name ?? (e.Ziel.Bewohner is { } k ? WohnhausKennung(k) : "blitz:" + e.Ziel.Kennung))) : null;

    /// <summary>Der jüngste Einschlag dieses Jahres in diese Werkstatt – oder null.</summary>
    private Blitzeinschlag? BlitzBrandIn(Betrieb betrieb) =>
        _simulation?.Wirtschaft?.Blitz is { IstAktiv: true } b ? b.Einschlaege.LastOrDefault(e => e.Ziel.Betrieb == betrieb) : null;

    /// <summary>Jedes Bild (aus <see cref="Aktualisieren"/>, vor dem Feuer): neue Einschläge zeigen, Feuer, Ruß und Löschkette nachführen.</summary>
    private void BlitzbrandAktualisieren(Stadtwirtschaft w, long jetzt, double bruchteil, double delta)
    {
        StrahlNachfuehren(delta);
        BrunnenZurueckstellen();
        if (!w.Blitz.IstAktiv) { _blitzeGesehen = true; return; }
        var einschlaege = w.Blitz.Einschlaege;
        BrandspruengeAktualisieren(w, jetzt, bruchteil); // das Übergreifen aufs Nachbarhaus ankündigen (Stadtansicht.Brandsprung.cs)
        Blitzeinschlag? alarmbrand = null;
        var sprungBrennt = false;
        foreach (var e in einschlaege)
        {
            if (!_blitze.TryGetValue(e, out var a))
            {
                var hier = e.Ziel.Betrieb is null && e.Ziel.Bewohner is null;
                _blitze[e] = a = new Blitzansicht { Einschlag = e, Alarmminute = w.Blitz.Alarmminute(e), Hier = hier, Modell = ModellBei(e.Ziel) };
                var bildMinuten = _simulation is { } sim ? (long)Math.Ceiling(delta * sim.Takt.TicksProSekunde) : 0; // so viele Spielminuten kann ein Bild dauern (hohes Tempo, wenige Bilder je Sekunde, Bildfolge mit --fixed-fps)
                var frisch = _blitzeGesehen && jetzt - e.Minute <= 2 + bildMinuten;
                GD.Print($"[blitz] Einschlag {e.Ziel.Kennung} ({e.Ziel.Name}) bei {e.Ziel.X:0.#},{e.Ziel.Z:0.#} um Spielminute {e.Minute}, brennt bis {e.BrandEnde}, Modell {(a.Modell is null ? "nicht gefunden" : a.Modell.Wurzel.Name)}{(frisch ? "" : " (nach dem Laden)")}");
                if (frisch && !e.IstUebersprung) EinschlagZeigen(e, a.Modell); // ein übergesprungenes Feuer kommt ohne Blitz (die Glocke läutet schon)
            }
            if (e.BrenntUm(jetzt))
            {
                if (a.Alarmminute <= jetzt) alarmbrand ??= e;
                if (e.IstUebersprung) sprungBrennt = true;
            }
            if (!a.AufbauBegonnen && a.Alarmminute is { } alarm &&
                (jetzt >= alarm || w.Blitz.Daten?.Eimerkette?.Alarm == null))
            {
                a.AufbauBegonnen = true;
                if (w.Blitz.Daten?.Eimerkette is { } daten &&
                    w.Blitz.Eimerketten.FirstOrDefault(k => Loeschablauf.Passt(k, e)) is { } plan)
                {
                    a.Kette = LoeschketteBeginnen(e, plan, daten, _blitzeGesehen && jetzt <= alarm, jetzt, jetzt + bruchteil);
                    if (a.Kette != null && plan.Hilfe is { } hilfe)
                    {
                        foreach (var h in hilfe.Helfer)
                            if (h.Art == Helferart.Nachbar) _brandnachbarn.Add(h.Nummer);
                        GD.Print($"[blitz] {plan.BrandId} Alarm {alarm}, erster Schwall {plan.Start + hilfe.AufbauMinuten}, " +
                            $"{hilfe.Helfer.Count(h => h.Art == Helferart.Nachbar)} Nachbarn, " +
                            $"{hilfe.Helfer.Count(h => h.Art == Helferart.Arbeiter)} Arbeiter, Wache {hilfe.Wache?.Herkunft ?? "keine"}");
                    }
                }
            }
            if (a.Hier && a.Modell is null && e.Ziel.Kennung.StartsWith("zeile:", StringComparison.Ordinal) && a.Zeile is null && _zeilenSperren.Count > 0 && _wohnhaeuserGebaut)
            {
                // Erst wenn alle Zeilen stehen (beim Einzug entstehen sie nacheinander), sonst fände der Anker nur einen leeren Rahmen; bis dahin fragt jedes Bild neu.
                // Ein Haus der Zeilen ist Teil eines Abschnittsnetzes: Das Feuer sitzt an einem leeren Knoten, seine Fenster und Dachstellen kommen aus dem Netz der Zeile bzw. dem Füllhaus (ZeilenAnker)
                a.Fuell = FuellmodellBei(e.Ziel);
                a.Anker = ZeilenAnker(e.Ziel);
                if (!ZeilenrussUebernehmen(a)) // hat es dort in diesem Jahr schon gebrannt, hängt alles weiter am selben Träger
                {
                    a.Zeile = new ModellInstanz(new Node3D { Name = "Zeilenbrand_" + e.Ziel.Kennung.Replace(':', '_') }, Array.Empty<StandardMaterial3D>(), 0f, Array.Empty<(MeshInstance3D, int)>());
                    AddChild(a.Zeile.Wurzel);
                }
            }
            if (a.Hier && a.Zeile is { } zeilenhaus && IsInstanceValid(zeilenhaus.Wurzel))
            {
                var kennung = "blitz:" + e.Ziel.Kennung;
                if (!_braende.ContainsKey(kennung) && e.BrenntUm(jetzt) && !FuellbrandTeilen(a, kennung))
                    BrandAnbringen(kennung, zeilenhaus, e.Minute, a.Anker);
                if (a.Russ ? ZeilenAbschnittWeg(a) : jetzt >= e.Minute)
                {
                    var erneut = a.Russ;
                    a.Russ = true;
                    ZeilenBrandschadenSetzen(a, zeilenhaus, erneut); // Rußhülle bzw. Füllhaus-Schichten über dem Haus, nach einem Neubau des Abschnitts erneut (Stadtansicht.Brandhuelle.cs)
                }
            }
            if (a.Hier && a.Modell is { } modell && IsInstanceValid(modell.Wurzel))
            {
                var kennung = "blitz:" + e.Ziel.Kennung;
                if (!_braende.ContainsKey(kennung) && e.BrenntUm(jetzt))
                    BrandAnbringen(kennung, modell, e.Minute);
                if (!a.Russ && jetzt >= e.Minute)
                {
                    a.Russ = true;
                    BrandschadenSetzen(modell, true);
                }
            }
            if (a.Kette is { } kette)
            {
                if (kette.Minute != jetzt)
                {
                    kette.Minute = jetzt;
                    var stand = w.Blitz.Eimerketten.FirstOrDefault(k => Loeschablauf.Passt(k, e));
                    if (stand == null)
                    {
                        LoeschketteEntfernen(kette);
                        a.Kette = null;
                        continue;
                    }
                    if (stand.Phase != kette.Phase)
                        GD.Print($"[blitz] Kette {stand.BrandId}@{stand.Start} {stand.Phase}, geliefert {stand.Geliefert}");
                    kette.Phase = stand.Phase;
                }
                LoeschketteAktualisieren(kette, jetzt + bruchteil);
            }
        }
        // Eine gemeinsame Schleife. Beim Laden nur den laufenden Alarm aufnehmen, keinen Donner nachholen.
        if (alarmbrand != null && !KlangSturmlaeuten.Laeutet)
        {
            var ziel = alarmbrand.Ziel;
            var ort = new Vector3((float)ziel.X, 0, (float)ziel.Z);
            KlangSturmlaeuten.Laeuten(this, NaechsteKirche(ort), ziel.Name);
        }
        else if (alarmbrand == null && !sprungBrennt && KlangSturmlaeuten.Laeutet)
            KlangSturmlaeuten.Beenden();
        _blitzeGesehen = true;
        // Zum Jahreswechsel vergisst der Kern die alten Einschläge: Ruß ab, übrige Helfer weg
        if (_blitze.Count == 0) return;
        var noch = new HashSet<Blitzeinschlag>(einschlaege, ReferenceEqualityComparer.Instance);
        if (_blitze.Count == noch.Count && _blitze.Keys.All(noch.Contains)) return;
        // Der Ruß eines Hauses bleibt, solange der Kern dort noch ein anderes Feuer kennt (eines vom späten Abend brennt über den Jahreswechsel)
        var bleiben = _blitze.Where(x => noch.Contains(x.Key)).Select(x => x.Value).ToList();
        foreach (var (e, a) in _blitze.Where(x => !noch.Contains(x.Key)).ToList())
        {
            if (a.Russ && a.Modell is { } m && IsInstanceValid(m.Wurzel) && Russstand.Anderer(bleiben, a, x => x.Russ ? x.Modell?.Wurzel : null) is null) BrandschadenSetzen(m, false);
            if (a.Russ && a.Fuell is { } fuell && IsInstanceValid(fuell.Wurzel) && Russstand.Anderer(bleiben, a, x => x.Russ ? x.Fuell?.Wurzel : null) is null) BrandschadenSetzen(fuell, false);
            if (a.Kette is not null) LoeschketteEntfernen(a.Kette);
            if (a.Zeile is { } z && IsInstanceValid(z.Wurzel) && Russstand.Anderer(bleiben, a, x => x.Zeile?.Wurzel) is null)
            {
                _braende.Remove("blitz:" + e.Ziel.Kennung);
                _brandgrade.Remove(z.Wurzel.GetInstanceId());
                z.Wurzel.QueueFree();
            }
            _blitze.Remove(e);
        }
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Das Gebäude an einer Stelle
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Die Körper des Hauses der Zeilen, das zum Ziel gehört: der Körper, dessen Mitte der Mitte des Ziels am nächsten liegt, und weitere nur, wenn sie hinter oder vor ihm in
    /// derselben Breite stehen (Anbau), nicht das Nachbarhaus (der Rahmen des Ziels ist bei schrägen Zeilen größer als das Haus und reicht in den Nachbarn). Ohne Treffer ein Körper aus dem Rahmen.
    /// </summary>
    private List<(Transform3D Lage, Vector2 Halb, ZeilenMass? Mass)> ZeilenKoerperFuer(Blitzziel ziel)
    {
        var (hx, hz) = ((float)Math.Max(ziel.HalbX, 1.5), (float)Math.Max(ziel.HalbZ, 1.5));
        var alle = _zeilenKoerper.Values.SelectMany(l => l)
            .Where(k => Mathf.Abs(k.Lage.Origin.X - (float)ziel.X) <= hx + 0.5f && Mathf.Abs(k.Lage.Origin.Z - (float)ziel.Z) <= hz + 0.5f)
            .OrderBy(k => new Vector2(k.Lage.Origin.X - (float)ziel.X, k.Lage.Origin.Z - (float)ziel.Z).LengthSquared()).ToList();
        var koerper = new List<(Transform3D Lage, Vector2 Halb, ZeilenMass? Mass)>();
        if (alle.Count > 0)
        {
            koerper.Add(alle[0]);
            var (pu, pm) = (alle[0].Lage.Basis.X.Normalized(), alle[0].Lage.Origin);
            foreach (var k in alle.Skip(1))
                if (Mathf.Abs((k.Lage.Origin - pm).Dot(pu)) < 0.5f) koerper.Add(k);
        }
        else koerper.Add((new Transform3D(Basis.Identity, new Vector3((float)ziel.X, BodenHoehe((float)ziel.X, (float)ziel.Z), (float)ziel.Z)), new Vector2(hx, hz), null));
        return koerper;
    }

    /// <summary>
    /// Die Anker für Flammen an einem Haus der Zeilen (Stadt-Koordinaten): Die Häuser des Platzes sind die Körper der Zeilen (<see cref="_zeilenKoerper"/>, mit der echten Lage jedes Moduls), deren Mitte im Rahmen des
    /// Ziels liegt; ohne Treffer ein Körper aus dem Rahmen. Die Fenster stammen aus dem Netz des Abschnitts (<see cref="ZeilenFenster"/>), Dachpunkte liegen am First und auf beiden Hälften,
    /// Traufe und First wie bei der Rußhülle (<see cref="ZeilenMass"/>). Fehlen Netz oder Maße, wird geschätzt: zwei Stockwerke an allen vier Wänden, First entlang der längeren Seite, Traufe bei 62 % der
    /// Höhe des Kerns. Die Auswahl wird aus der Kennung gewürfelt (neun Fenster, zehn Dachstellen wie bei einem Blitzbrand). Ein Füllhaus hat ein eigenes Modell: <see cref="FuellhausAnker"/>.
    /// </summary>
    private (List<FensterAnker>, List<DachAnker>) ZeilenAnker(Blitzziel ziel)
    {
        var (hx, hz) = ((float)Math.Max(ziel.HalbX, 1.5), (float)Math.Max(ziel.HalbZ, 1.5));
        var saat = ziel.Kennung.Aggregate(17, (h, c) => h * 31 + c);
        if (FuellmodellBei(ziel) is { } fuell)
        {
            GD.Print($"[blitz] Zeilenanker {ziel.Kennung}: Füllhaus {fuell.Wurzel.Name}, Fenster und Dach aus dem Modell");
            return FuellhausAnker(fuell, saat);
        }
        var koerper = ZeilenKoerperFuer(ziel);
        var hoehe = (float)Math.Max(ziel.Hoehe, 4);
        var fenster = new List<FensterAnker>();
        var dach = new List<DachAnker>();
        GD.Print($"[blitz] Zeilenanker {ziel.Kennung}: {koerper.Count} Körper im Rahmen {hx:0.#} x {hz:0.#} um {ziel.X:0.#},{ziel.Z:0.#}, Höhe {hoehe:0.#}: " + string.Join("; ", koerper.Select(k => $"Mitte {k.Lage.Origin.X:0.#},{k.Lage.Origin.Y:0.#},{k.Lage.Origin.Z:0.#} Breite-Achse {k.Lage.Basis.X.X:0.##},{k.Lage.Basis.X.Z:0.##} halb {k.Halb.X:0.#} x {k.Halb.Y:0.#}")));
        if (OS.GetEnvironment("RG_ZEILENLISTE") == "1" && _simulation?.Wirtschaft is { } wl)
            foreach (var pl in wl.Bauen.Zeilenplaetze) GD.Print($"[zeilenliste] Platz {pl.Nummer}: {pl.Rechteck.X:0.#},{pl.Rechteck.Z:0.#}");
        if (OS.GetEnvironment("RG_ZEILENLISTE") == "1") // Prüfhilfe: alle Körper der Zeilen mit Lage und Achse, um Häuser mit verschiedener Drehung zu finden
            foreach (var (abschnitt, liste) in _zeilenKoerper.OrderBy(x => x.Key, StringComparer.Ordinal))
                foreach (var (l, h, _) in liste)
                    GD.Print($"[zeilenliste] {abschnitt}: {l.Origin.X:0.#},{l.Origin.Z:0.#} Achse {l.Basis.X.X:0.##},{l.Basis.X.Z:0.##} halb {h.X:0.#} x {h.Y:0.#}");
        foreach (var (lage, halb, mass) in koerper)
        {
            var (u, v) = (lage.Basis.X.Normalized(), lage.Basis.Z.Normalized()); // Breite und Tiefe des Hauses in der Stadt
            var boden = lage.Origin.Y;
            var traufe = boden + (mass?.Traufe ?? hoehe * 0.62f);
            var first = boden + (mass?.First ?? hoehe - 0.3f);
            var stroh = mass?.Stroh ?? 0f;
            var m = new Vector3(lage.Origin.X, 0, lage.Origin.Z);
            var echte = ZeilenFenster(lage, halb);
            fenster.AddRange(echte);
            GD.Print($"[blitz] Zeilenanker {ziel.Kennung}: {echte.Count} Fenster im Netz{(echte.Count > 0 ? "" : ", geschätzt")}, Traufe {traufe - boden:0.0}, First {first - boden:0.0}");
            foreach (var (normale, tangente, laenge, tiefe) in new[] { (v, u, halb.X, halb.Y), (-v, u, halb.X, halb.Y), (u, v, halb.Y, halb.X), (-u, v, halb.Y, halb.X) })
            {
                if (echte.Count > 0) break;
                var anzahl = Math.Max(1, (int)(laenge / 1.3f));
                for (var i = 0; i < anzahl; i++)
                    foreach (var stock in new[] { 0.32f, 0.72f })
                    {
                        var t = (i + 0.5f) / anzahl * 2f * laenge - laenge;
                        var p = m + normale * tiefe + tangente * t;
                        fenster.Add(new FensterAnker(new Vector3(p.X, boden + (traufe - boden) * stock + 0.4f, p.Z), normale, 0.9f, 1.3f));
                    }
            }
            var (lang, quer, laengeFirst, breite) = (mass?.Giebel ?? halb.X < halb.Y) ? (v, u, halb.Y, halb.X) : (u, v, halb.X, halb.Y);
            var punkte = Math.Max(1, (int)(laengeFirst * 2f / 2.8f));
            for (var i = 0; i < punkte; i++)
            {
                var p = m + lang * ((i + 0.5f) / punkte * 2f * laengeFirst - laengeFirst);
                dach.Add(new DachAnker(new Vector3(p.X, first + stroh, p.Z), Vector3.Up, 1.2f));
                foreach (var seite in new[] { 1f, -1f })
                {
                    var q = p + quer * seite * breite * 0.5f;
                    dach.Add(new DachAnker(new Vector3(q.X, (first + traufe) / 2f + stroh, q.Z), (Vector3.Up * breite + quer * seite * (first - traufe)).Normalized(), 1.0f));
                }
            }
        }
        return (fenster.OrderBy(f => Streu(saat, (int)(f.Mitte.X * 10), (int)(f.Mitte.Z * 10) + (int)(f.Mitte.Y * 3))).Take(9).ToList(),
                dach.OrderBy(d => Streu(saat + 1, (int)(d.Punkt.X * 10), (int)(d.Punkt.Z * 10))).Take(10).ToList());
    }

    /// <summary>Der Knoten des Abschnitts, zu dem der Körper mit dieser Lage gehört (<see cref="_zeilenKoerper"/>); sonst null.</summary>
    private Node3D? ZeilenAbschnittVon(Transform3D lage) =>
        _zeilenKoerper.FirstOrDefault(a => a.Value.Any(k => k.Lage == lage)).Key is { } abschnitt && _zeilenAbschnitte.TryGetValue(abschnitt, out var bau) ? bau.Knoten : null;

    /// <summary>
    /// Die Fenster eines Hauses der Zeilen (Stadt-Koordinaten): die Scheiben im Netz seines Abschnitts, die an seinem Körper sitzen und aus ihm hinausschauen. Vorn und hinten reicht der Rand weiter
    /// (das Obergeschoss kragt aus), an den Seiten nur knapp (dort steht der Nachbar).
    /// </summary>
    private List<FensterAnker> ZeilenFenster(Transform3D lage, Vector2 halb)
    {
        var fenster = new List<FensterAnker>();
        if (ZeilenAbschnittVon(lage)?.GetNodeOrNull<MeshInstance3D>("Netz")?.Mesh is not { } netz) return fenster;
        for (var i = 0; i < netz.GetSurfaceCount(); i++)
        {
            if (netz.SurfaceGetMaterial(i)?.ResourceName != "Fenster") continue;
            foreach (var f in Bauteile(netz, i, lage.AffineInverse()).Select(AlsFenster).OfType<FensterAnker>())
                if (Mathf.Abs(f.Mitte.X) < halb.X + 0.3f && Mathf.Abs(f.Mitte.Z) < halb.Y + 0.6f && f.Normale.Dot(f.Mitte) > 0)
                    fenster.Add(f with { Mitte = lage * f.Mitte, Normale = lage.Basis * f.Normale });
        }
        return fenster;
    }

    /// <summary>
    /// Fenster und Dachstellen eines Füllhauses aus seinem Nahmodell, gesucht wie bei einem Einzelhaus (Stadtansicht.Gebaeudebrand.cs) und in Stadt-Koordinaten umgerechnet:
    /// Das Feuer hängt am leeren Knoten der Zeile. Das Modell ist auf den Platz gestreckt, darum eigene Umrechnung für Normalen und Fenstermaße.
    /// </summary>
    private (List<FensterAnker>, List<DachAnker>) FuellhausAnker(ModellInstanz modell, int saat)
    {
        var lage = GlobalTransform.AffineInverse() * modell.Wurzel.GlobalTransform;
        var normalen = lage.Basis.Inverse().Transposed();
        return (FensterAnkerSuchen(modell, 9, saat).ConvertAll(f => new FensterAnker(lage * f.Mitte, (normalen * f.Normale).Normalized(),
                    f.Breite * (lage.Basis * Vector3.Up.Cross(f.Normale)).Length(), f.Hoehe * lage.Basis.Y.Length())),
                DachAnkerSuchen(modell, 10, saat, 1.35f, true).ConvertAll(d => new DachAnker(lage * d.Punkt, (normalen * d.Normale).Normalized(), d.Groesse)));
    }

    /// <summary>
    /// Das Modell, das an der Stelle des Ziels steht: unter den Modellen, deren Grundfläche (im eigenen, gedrehten Raum des Modells) den Punkt
    /// enthält und 20–2.500 m² groß ist (kein Baum, keine Kiste, keine Mauer, kein Berg), das kleinste – sonst das nächste in 12 m. Null, wenn dort nichts steht.
    /// Die lokalen Umrisse werden je Modell gemerkt (<see cref="_umrisse"/>).
    /// </summary>
    private ModellInstanz? ModellBei(Blitzziel ziel)
    {
        // Ein Haus der Häuserzeilen ist Teil eines Abschnittsnetzes und kein eigenes Modell: Dann nicht das nächste Einzelhaus in 12 m nehmen (es brennte statt seiner);
        // der Einschlag zeigt sich ohne Modell am Boden plus Höhe aus dem Kern (Dachspitze), der Brand sitzt am leeren Knoten der Zeile (ZeilenAnker).
        // Die Kennung geht vor: Am L-Eckhaus liegt ein Ziel im Hofwinkel, außerhalb aller Sperrflächen. Am Nahmodell hängend verschwände das Feuer beim Herauszoomen.
        if (_zeilenSperren.Count > 0 && ziel.Kennung.StartsWith("zeile:", StringComparison.Ordinal)) return null;
        float x = (float)ziel.X, z = (float)ziel.Z;
        foreach (var sperren in _zeilenSperren.Values)
            foreach (var (mitte, drehung, halb) in sperren)
            {
                var (dx, dz) = (x - mitte.X, z - mitte.Y);
                var (c, sn) = (Mathf.Cos(drehung), Mathf.Sin(drehung));
                if (Mathf.Abs(dx * c - dz * sn) <= halb.X + 1f && Mathf.Abs(dx * sn + dz * c) <= halb.Y + 1f) return null;
            }
        ModellInstanz? bestes = null;
        var besteFlaeche = float.MaxValue;
        ModellInstanz? naechstes = null;
        var naechsterAbstand = 12f * 12f;
        var stadt = GlobalTransform.AffineInverse();
        foreach (var m in _alleModelle)
        {
            if (!IsInstanceValid(m.Wurzel) || !m.Wurzel.IsInsideTree() || !m.Wurzel.IsVisibleInTree()) continue;
            var lage = stadt * m.Wurzel.GlobalTransform; // Modell → Stadt
            if ((lage.Origin.X - x) * (lage.Origin.X - x) + (lage.Origin.Z - z) * (lage.Origin.Z - z) > 60f * 60f) continue;
            var (min, max) = BlitzUmriss(m.Wurzel);
            if (min.X > max.X) continue;
            var groesse = (max - min) * lage.Basis.Scale;
            var flaeche = groesse.X * groesse.Z;
            if (flaeche is < 20f or > 2500f) continue;
            var p = lage.AffineInverse() * new Vector3(x, lage.Origin.Y, z); // der Punkt im Raum des Modells
            if (p.X >= min.X && p.X <= max.X && p.Z >= min.Z && p.Z <= max.Z)
            {
                if (flaeche < besteFlaeche) (bestes, besteFlaeche) = (m, flaeche);
                continue;
            }
            var mitte = lage * ((min + max) / 2);
            var d = (mitte.X - x) * (mitte.X - x) + (mitte.Z - z) * (mitte.Z - z);
            if (d < naechsterAbstand) (naechstes, naechsterAbstand) = (m, d);
        }
        return bestes ?? naechstes;
    }

    private readonly Dictionary<Node3D, (Vector3 Min, Vector3 Max)> _umrisse = new(ReferenceEqualityComparer.Instance);

    private (Vector3 Min, Vector3 Max) BlitzUmriss(Node3D wurzel)
    {
        if (_umrisse.TryGetValue(wurzel, out var u)) return u;
        if (_umrisse.Count > 4000) _umrisse.Clear();
        return _umrisse[wurzel] = ModellUmriss(wurzel);
    }

    /// <summary>Umriss eines Modells in Koordinaten der Stadt (achsparallel, aus den acht Ecken des lokalen Umrisses).</summary>
    private (Vector3 Min, Vector3 Max) WeltUmriss(Node3D wurzel, float? abHoehe = null)
    {
        var (min, max) = ModellUmriss(wurzel, abHoehe);
        if (min.X > max.X) return (min, max);
        var lage = GlobalTransform.AffineInverse() * wurzel.GlobalTransform;
        var wmin = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
        var wmax = -wmin;
        for (var i = 0; i < 8; i++)
        {
            var p = lage * new Vector3((i & 1) == 0 ? min.X : max.X, (i & 2) == 0 ? min.Y : max.Y, (i & 4) == 0 ? min.Z : max.Z);
            wmin = wmin.Min(p);
            wmax = wmax.Max(p);
        }
        return (wmin, wmax);
    }

    /// <summary>Die höchste Stelle des Dachs (Koordinaten der Stadt): Mitte des obersten Zehntels, ganz oben. Ohne Modell der Boden plus Höhe aus dem Kern.</summary>
    private Vector3 Dachspitze(Blitzeinschlag e, ModellInstanz? modell)
    {
        var (x, z) = ((float)e.Ziel.X, (float)e.Ziel.Z);
        if (modell is null || !IsInstanceValid(modell.Wurzel)) return new Vector3(x, BodenHoehe(x, z) + (float)e.Ziel.Hoehe, z);
        var (min, max) = WeltUmriss(modell.Wurzel);
        var (lokalMin, lokalMax) = ModellUmriss(modell.Wurzel);
        var (oMin, oMax) = WeltUmriss(modell.Wurzel, lokalMin.Y + (lokalMax.Y - lokalMin.Y) * 0.9f);
        if (oMin.X > oMax.X) (oMin, oMax) = (min, max);
        return new Vector3((oMin.X + oMax.X) / 2, max.Y, (oMin.Z + oMax.Z) / 2);
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Einschlag: Strahl, Lichtblitz, Donner, Glocke
    // ═════════════════════════════════════════════════════════════════════════

    private MeshInstance3D? _strahl;
    private OmniLight3D? _strahlLicht;
    private float _strahlZeit = -1;

    /// <summary>Kern des Strahls: über 1 (HDR), damit er grell weiß-bläulich leuchtet und im Glühen (Glow) strahlt, nicht grau wirkt.</summary>
    private static readonly Color StrahlFarbe = new(3.2f, 3.5f, 4.5f, 1f);
    private static readonly Color StrahlSchein = new(0.35f, 0.45f, 0.9f, 0.35f);

    /// <summary>So lange (echte Sekunden) ist der Strahl zu sehen: drei Pulse, dazwischen dunkel, dann ein Nachglühen.</summary>
    private const float StrahlDauer = 0.55f;

    private void EinschlagZeigen(Blitzeinschlag e, ModellInstanz? modell)
    {
        var spitze = Dachspitze(e, modell);
        StrahlBauen(spitze, (uint)(e.Minute * 2654435761L ^ e.Ziel.Kennung.Length * 40503));
        BlitzEinschlag(spitze); // hellster Blitz, direkter Donner (Stadtansicht.Entwickler.cs, KlangUmgebung)
        GD.Print($"[blitz] Strahl auf {spitze}");
    }

    /// <summary>Die Mitte der nächsten Kirche oder des Doms (sonst des Marktplatzes), in Höhe des Turms.</summary>
    private Vector3 NaechsteKirche(Vector3 ort)
    {
        var bestes = _markt;
        var abstand = float.MaxValue;
        foreach (var g in _karte?.Gebaeude ?? new List<Reichsgilde.Core.Bauen.Kartengebaeude>())
        {
            if (g.Katalog is not ("kirche" or "dom" or "dom_katholisch" or "dom_evangelisch" or "koelner_dom") && !g.Katalog.StartsWith("kirche_")) continue; // kirche_…: die Kirchen Kölns
            var p = new Vector3((float)g.Punkt[0], 0, (float)g.Punkt[1]);
            var d = (p - new Vector3(ort.X, 0, ort.Z)).LengthSquared();
            if (d < abstand) (bestes, abstand) = (p, d);
        }
        return new Vector3(bestes.X, BodenHoehe(bestes.X, bestes.Z) + 25f, bestes.Z);
    }

    /// <summary>
    /// Ein gezackter Strahl aus den Wolken (etwa 160 m über dem Dach, seitlich versetzt) bis auf die Spitze, mit einem oder zwei Ästen: je Stück zwei
    /// gekreuzte, senkrechte Bänder (von schräg oben gut zu sehen), weiß-bläulich, unbeleuchtet und additiv; dazu ein Licht am Dach.
    /// </summary>
    private void StrahlBauen(Vector3 spitze, uint saat)
    {
        _strahl?.QueueFree();
        _strahlLicht?.QueueFree();
        var zufall = new RandomNumberGenerator { Seed = saat };
        var oben = spitze + new Vector3(zufall.RandfRange(-40, 40), 160f, zufall.RandfRange(-40, 40));
        var netz = new ImmediateMesh();
        netz.SurfaceBegin(Mesh.PrimitiveType.Triangles);
        void Band(Vector3 a, Vector3 b, float breite)
        {
            var richtung = (b - a).Normalized();
            foreach (var quer in new[] { Vector3.Right, Vector3.Back })
            {
                var seite = richtung.Cross(quer).Normalized() * breite * 0.5f;
                if (seite.LengthSquared() < 1e-6f) seite = quer * breite * 0.5f;
                netz.SurfaceAddVertex(a - seite); netz.SurfaceAddVertex(a + seite); netz.SurfaceAddVertex(b + seite);
                netz.SurfaceAddVertex(a - seite); netz.SurfaceAddVertex(b + seite); netz.SurfaceAddVertex(b - seite);
            }
        }
        List<Vector3> Zacken(Vector3 von, Vector3 bis, int stuecke, float ausschlag)
        {
            var punkte = new List<Vector3> { von };
            for (var i = 1; i < stuecke; i++)
            {
                var t = (float)i / stuecke;
                punkte.Add(von.Lerp(bis, t) + new Vector3(zufall.RandfRange(-1, 1), zufall.RandfRange(-0.3f, 0.3f), zufall.RandfRange(-1, 1)) * ausschlag * (1 - t * 0.7f));
            }
            punkte.Add(bis);
            return punkte;
        }
        var haupt = Zacken(oben, spitze, 18, 9f);
        for (var i = 0; i + 1 < haupt.Count; i++) Band(haupt[i], haupt[i + 1], 1.4f);
        for (var ast = 0; ast < 2; ast++)
        {
            var ab = haupt[3 + zufall.RandiRange(0, 8)];
            var ende = ab + new Vector3(zufall.RandfRange(-30, 30), -zufall.RandfRange(25, 50), zufall.RandfRange(-30, 30));
            var zweig = Zacken(ab, ende, 7, 5f);
            for (var i = 0; i + 1 < zweig.Count; i++) Band(zweig[i], zweig[i + 1], 0.5f);
        }
        netz.SurfaceEnd();
        // Schein um den Kern: dieselbe Linie breit und schwach (zweite Fläche des Netzes, eigenes Material)
        netz.SurfaceBegin(Mesh.PrimitiveType.Triangles);
        for (var i = 0; i + 1 < haupt.Count; i++) Band(haupt[i], haupt[i + 1], 6f);
        netz.SurfaceEnd();
        _strahl = new MeshInstance3D
        {
            Name = "Blitzstrahl", Mesh = netz, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        _strahl.SetSurfaceOverrideMaterial(0, new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, BlendMode = BaseMaterial3D.BlendModeEnum.Add,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            AlbedoColor = StrahlFarbe, DisableFog = true,
        });
        _strahl.SetSurfaceOverrideMaterial(1, new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, BlendMode = BaseMaterial3D.BlendModeEnum.Add,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            AlbedoColor = StrahlSchein, DisableFog = true,
        });
        AddChild(_strahl);
        _strahlLicht = new OmniLight3D
        {
            Name = "Blitzlicht", Position = spitze + new Vector3(0, 6, 0), OmniRange = 90f, LightEnergy = 0f,
            LightColor = new Color(0.82f, 0.88f, 1f), ShadowEnabled = false,
        };
        AddChild(_strahlLicht);
        _strahlZeit = 0;
    }

    /// <summary>Jedes Bild: der Strahl flackert in drei Pulsen und erlischt, das Licht am Dach mit ihm.</summary>
    private void StrahlNachfuehren(double delta)
    {
        if (_strahlZeit < 0 || _strahl is null) return;
        _strahlZeit += (float)delta;
        var t = _strahlZeit;
        var hell = t < 0.07f ? 1f : t < 0.12f ? 0.1f : t < 0.2f ? 0.95f : t < 0.26f ? 0.15f : t < 0.33f ? 0.8f : Mathf.Max(0, 0.5f * (1 - (t - 0.33f) / (StrahlDauer - 0.33f)));
        if (_strahl.GetSurfaceOverrideMaterial(0) is StandardMaterial3D stoff) stoff.AlbedoColor = new Color(StrahlFarbe.R, StrahlFarbe.G, StrahlFarbe.B, hell);
        if (_strahl.GetSurfaceOverrideMaterial(1) is StandardMaterial3D schein) schein.AlbedoColor = new Color(StrahlSchein.R, StrahlSchein.G, StrahlSchein.B, StrahlSchein.A * hell);
        _strahl.Visible = hell > 0.01f;
        if (_strahlLicht is not null) _strahlLicht.LightEnergy = 24f * hell;
        if (t < StrahlDauer) return;
        _strahl.QueueFree();
        _strahlLicht?.QueueFree();
        (_strahl, _strahlLicht, _strahlZeit) = (null, null, -1);
    }
}
