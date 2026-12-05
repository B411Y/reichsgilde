using System;
using System.Collections.Generic;
using System.Linq;
using Reichsgilde.Core.Bauen;
using KernRechteck = Reichsgilde.Core.Bauen.Rechteck;

namespace Reichsgilde;

/// <summary>
/// Häuserzeilen im Spiel (Plan 3, PR 5): Aus den Straßenfronten des Kerns (<see cref="Stadtfronten"/>) und der Belegung der Parzellen
/// (Kulissen, Einwohnerhäuser, Grundstücke der Spieler und KI-Häuser) wird je Haus geplant, welcher Satz (Volk × Stufe) und welches Modul wo
/// steht und ob links und rechts ein Nachbar Kante an Kante anschließt. Die Lage rechnet der Kern, hier wird nichts verschoben.
///
///   • Modul: das größte Giebelhaus, das auf das Stück passt (4, 6, 8 m), bündig am linken Rand von der Straße aus; eine ganze Eckparzelle
///     trägt ein ganz normales Giebelhaus (8 m), dessen Giebel zufällig (fest aus der Parzelle) zur eigenen Straße oder zum Querweg zeigt. Stücke unter 4 m bleiben leer.
///   • Nachbar: ein anderes Haus (Zeilenhaus oder Grundstück) berührt die Seite – geprüft in halber Tiefe 0,4 m neben der Wand. So schließen
///     auch das Haus an der Ecke und das erste Haus der Querstraße und die Neubauten der Spieler (eigene Modelle) als Glied der Zeile an.
///   • Volk: ein Einwohnerhaus nach seinen Bewohnern; eine Kulisse nach der Völkermischung der Einwohner (Gewichte), fest aus Parzelle und
///     Stelle. Halblinge stehen in Zeilen nur am Zeilenende (Haus ohne Nachbarn auf einer Seite, Nutzer 21.11.2026); ihr Anteil dort ist so
///     bemessen, dass sie insgesamt etwa auf ihr Gewicht kommen (<see cref="MischungFuer"/>). Einzelhäuser vor der Mauer: volle Mischung.
///   • Stufe: Kulisse nach der Lage (<see cref="Parzelle.Stufe"/> des Kerns), Einwohnerhaus nach der Hausart (vom Aufrufer).
///
/// Reine Rechnung ohne Godot, fest aus den Eingaben (Streuwert, keine Zufallsquelle); Tests: ZeilenbelegungTests.
/// </summary>
public static class Zeilenbelegung
{
    public enum Art { Kulisse, Einwohnerhaus, Grundstueck }

    /// <summary>
    /// Ein belegtes Stück einer Parzelle (Meter ab ihrer vorderen linken Ecke entlang der Straße). <paramref name="Volk"/>: Volk der Bewohner
    /// (klein geschrieben wie die Sätze, null = nach der Mischung), <paramref name="Stufe"/>: 0 = nach der Lage, <paramref name="Haus"/>: Nummer des
    /// Einwohnerhauses (0: keines).
    /// </summary>
    public sealed record Stueck(string Parzelle, double Von, double Bis, Art Art, string? Volk = null, int Stufe = 0, int Haus = 0);

    /// <summary>Völkermischung der Kulissen: Gewichte je Volk (klein geschrieben) und der Anteil Halblinge unter den Häusern am Zeilenende.</summary>
    public sealed record Mischung(IReadOnlyList<(string Volk, double Gewicht)> Gewichte, double HalblingAmEnde);

    /// <summary>
    /// Ein Haus der Zeile: Abschnitt der Front, Satz, Modul, Rahmen (Ursprung vorne links von der Straße aus, E nach rechts, T in die Tiefe), Breite
    /// des Moduls, Nachbarn links/rechts, Ecke (<see cref="EckGiebel"/>), Nummer des Einwohnerhauses (0: Kulisse), Parzelle und Stelle.
    /// <see cref="Zeile"/>: in einer Zeile (innerhalb der Mauern), <see cref="AmEnde"/>: ohne Nachbarn auf einer Seite.
    /// </summary>
    public sealed record Haus(string Abschnitt, string Satz, string Modul, double Ox, double Oz, double Ex, double Ez, double Tx, double Tz, double Breite,
        bool NachbarLinks, bool NachbarRechts, int EckGiebel, int Einwohnerhaus, string Parzelle, double Von, bool Zeile, bool VolkFest, double Tiefe = 0)
    {
        /// <summary>Tiefe des Rahmens (m): <see cref="Zeilenplan.Tiefe"/>, nur das L-Eckhaus ist tiefer (<see cref="Fuellhaeuser.EckL"/>).</summary>
        public double TiefeWirksam => Tiefe > 0 ? Tiefe : Zeilenplan.Tiefe;

        public bool AmEnde => !NachbarLinks || !NachbarRechts;

        /// <summary>Mitte der Grundfläche des Moduls.</summary>
        public (double X, double Z) Mitte => (Ox + Ex * Breite / 2 + Tx * TiefeWirksam / 2, Oz + Ez * Breite / 2 + Tz * TiefeWirksam / 2);
    }

    /// <summary>Die vier Völker mit Häusern (Reihenfolge fest).</summary>
    public static readonly string[] Voelker = { "mensch", "zwerg", "elb", "halbling" };

    /// <summary>
    /// Plant alle Häuser der Zeilen, Abschnitt für Abschnitt in der Reihenfolge der Fronten und entlang der Straße. <paramref name="grundstuecke"/>:
    /// Flächen der Häuser von Spielern und KI-Häusern (sie sind Nachbarn, werden aber nicht geplant); <paramref name="wege"/>: Wege der Karte
    /// (für die Seite des Querwegs an der Ecke); <paramref name="vorgaben"/>: Abstand und Eckwinkel wie im Kern.
    /// </summary>
    public static List<Haus> Planen(Stadtfronten fronten, IReadOnlyList<Stueck> stuecke, IReadOnlyList<KernRechteck> grundstuecke,
        IReadOnlyList<Kartenweg> wege, Mischung mischung, Frontvorgaben? vorgaben = null, bool fuellhaeuser = true)
    {
        var v = vorgaben ?? Frontvorgaben.Standard;
        var parzellen = new Dictionary<string, (Parzelle P, Frontabschnitt A)>(StringComparer.Ordinal);
        foreach (var a in fronten.Abschnitte)
            foreach (var p in a.Parzellen) parzellen[p.Kennung] = (p, a);
        var jeParzelle = new Dictionary<string, List<Stueck>>(StringComparer.Ordinal);
        foreach (var s in stuecke)
        {
            if (s.Art == Art.Grundstueck || !parzellen.ContainsKey(s.Parzelle)) continue;
            if (!jeParzelle.TryGetValue(s.Parzelle, out var l)) jeParzelle[s.Parzelle] = l = new List<Stueck>();
            l.Add(s);
        }

        // 1. Module und Rahmen (Reihenfolge: Abschnitte, Parzellen, Stelle)
        var roh = new List<(Haus H, Stueck S, Parzelle P)>();
        var eckRahmen = new Dictionary<int, (double Ox, double Oz, double Ex, double Ez, double Tx, double Tz)>();
        foreach (var a in fronten.Abschnitte)
            foreach (var p in a.Parzellen)
            {
                if (!jeParzelle.TryGetValue(p.Kennung, out var liste)) continue;
                foreach (var s in liste.OrderBy(x => x.Von))
                {
                    var breite = s.Bis - s.Von;
                    var ecke = p.Art == Parzellenart.Eckhaus && s.Von < 0.05 && s.Bis > p.Breite - 0.05 && p.Breite >= Zeilenplan.Tiefe - 0.05;
                    var modul = ecke ? "k_g8" : Zeilenplan.KoerperFuer(breite);
                    if (modul.Length == 0) continue;
                    var mb = (double)Zeilenplan.Breite(modul);
                    var links = Math.Abs(p.Tx - p.Rz) < 1e-3 && Math.Abs(p.Tz + p.Rx) < 1e-3; // Häuser links der Laufrichtung: rechts von der Straße = R
                    var (ox, oz, ex, ez) = links
                        ? (p.Ax + p.Rx * s.Von, p.Az + p.Rz * s.Von, p.Rx, p.Rz)
                        : (p.Ax + p.Rx * s.Bis, p.Az + p.Rz * s.Bis, -p.Rx, -p.Rz);
                    var (tx, tz) = (p.Tx, p.Tz);
                    var eckGiebel = 0;
                    if (ecke)
                    {
                        // Ecke: ein ganz normales Giebelhaus (8 × 8 m); sein Giebel zeigt je Parzelle fest, aber zufällig zur eigenen Straße oder zum Querweg
                        // (dann ist der Rahmen um 90° gedreht: Vorderseite am Querweg, Grundfläche bleibt dieselbe).
                        // Der Querweg liegt von der Straße aus rechts, wenn er am Ende der Parzelle liegt und die Häuser links stehen (sonst umgekehrt).
                        var querRechts = QuerwegAmEnde(p, a.Weg, wege, v) == links;
                        var urRahmen = (ox, oz, ex, ez, tx, tz);
                        eckRahmen[roh.Count] = querRechts ? Zeilenplan.EckeGedreht(ox, oz, ex, ez, tx, tz, mb, true) : urRahmen; // Rahmen des L-Eckhauses: Kreuzung links, Hauptstraße vorn
                        if (Zeilenplan.Streuwert(p.Kennung + "|eckgiebel") % 2 == 0) eckGiebel = 1;
                        else
                        {
                            eckGiebel = 2;
                            (ox, oz, ex, ez, tx, tz) = Zeilenplan.EckeGedreht(ox, oz, ex, ez, tx, tz, mb, querRechts);
                        }
                    }
                    roh.Add((new Haus(a.Kennung, "", modul, ox, oz, ex, ez, tx, tz, mb, false, false, eckGiebel,
                        s.Art == Art.Einwohnerhaus ? s.Haus : 0, p.Kennung, s.Von, a.Zeile, s.Volk is not null), s, p));
                }
            }

        // 1b. Füllhäuser (Nutzer, 05.12.2026, siehe Fuellhaeuser): etwa jedes dritte Haus einer Kulisse, Modul „f_…“ mit der Breite des Platzes (das Modell
        // wird in der Darstellung auf sie gestreckt); zwei Nachbarn können ein breites Haus werden. Nur Kulissen ohne festes Volk, keine Ecke, kein Einwohnerhaus.
        if (fuellhaeuser) roh = FuellhaeuserVerteilen(EckenLVerteilen(roh, eckRahmen, grundstuecke));

        // 2. Nachbarn: berührt ein anderes Haus oder Grundstück die Seite?
        var flaechen = roh.Select(r => new KernRechteck(r.H.Ox, r.H.Oz, r.H.Ex, r.H.Ez, r.H.Tx, r.H.Tz, r.H.Breite, r.H.TiefeWirksam)).ToList();
        var raster = new Dictionary<(int, int), List<int>>();
        void Eintragen(int index, KernRechteck r)
        {
            var (x0, z0, x1, z1) = Rahmen(r);
            for (var i = (int)Math.Floor(x0 / 16); i <= (int)Math.Floor(x1 / 16); i++)
                for (var j = (int)Math.Floor(z0 / 16); j <= (int)Math.Floor(z1 / 16); j++)
                {
                    if (!raster.TryGetValue((i, j), out var l)) raster[(i, j)] = l = new List<int>();
                    l.Add(index);
                }
        }
        var alle = flaechen.Concat(grundstuecke).ToList();
        for (var i = 0; i < alle.Count; i++) Eintragen(i, alle[i]);
        bool Beruehrt(int selbst, double x, double z)
        {
            if (!raster.TryGetValue(((int)Math.Floor(x / 16), (int)Math.Floor(z / 16)), out var l)) return false;
            foreach (var i in l)
                if (i != selbst && Innen(alle[i], x, z)) return true;
            return false;
        }
        for (var k = 0; k < roh.Count; k++)
        {
            var h = roh[k].H;
            var mitteT = Zeilenplan.Tiefe / 2;
            var links = Beruehrt(k, h.Ox - h.Ex * 0.4 + h.Tx * mitteT, h.Oz - h.Ez * 0.4 + h.Tz * mitteT);
            var rechts = Beruehrt(k, h.Ox + h.Ex * (h.Breite + 0.4) + h.Tx * mitteT, h.Oz + h.Ez * (h.Breite + 0.4) + h.Tz * mitteT);
            roh[k] = roh[k] with { H = h with { NachbarLinks = links, NachbarRechts = rechts } };
        }

        // 3. Volk und Stufe
        var aus = new List<Haus>(roh.Count);
        foreach (var (h, s, p) in roh)
        {
            var fuell = Fuellhaeuser.Ist(h.Modul);
            var volk = fuell ? "mensch" : s.Volk ?? VolkWahl(h, mischung);   // Füllhäuser: nur Menschen, eine Stufe
            var stufe = fuell ? 1 : s.Stufe > 0 ? s.Stufe : p.Stufe;
            var satz = $"{volk}_s{Math.Clamp(stufe, 1, 3)}";
            if (Zeilenplan.SatzVon(satz) is null) satz = Zeilenplan.Saetze[0].Name;
            aus.Add(h with { Satz = satz });
        }
        return aus;
    }

    /// <summary>
    /// Wählt die Füllhäuser (<see cref="Fuellhaeuser"/>): je Abschnitt der Front in der Reihenfolge der Häuser nach <see cref="Fuellhaeuser.Bestimmen"/>
    /// (fest aus Parzelle und Stelle, unabhängig von Einwohnerhäusern nebenan); wer eine Kulisse ohne festes Volk ist und keine Ecke, bekommt ein Modul „f_…“
    /// mit der Breite seines Platzes. Zwei Füllhaus-Nachbarn, die Kante an Kante in einer Geraden stehen und zusammen 10 bis 14 m breit sind, werden auf
    /// Wurf ein Haus (Rahmen des vorderen).
    /// </summary>
    static List<(Haus H, Stueck S, Parzelle P)> FuellhaeuserVerteilen(List<(Haus H, Stueck S, Parzelle P)> roh)
    {
        var aus = new List<(Haus H, Stueck S, Parzelle P)>(roh.Count);
        for (var anfang = 0; anfang < roh.Count;)
        {
            var ende = anfang;
            while (ende < roh.Count && roh[ende].H.Abschnitt == roh[anfang].H.Abschnitt) ende++;
            var schluessel = Enumerable.Range(anfang, ende - anfang).Select(i => roh[i].H.Parzelle + "|" + Zahl(roh[i].H.Von)).ToList();
            var gewollt = Fuellhaeuser.Bestimmen(schluessel);
            bool Echt(int k) => gewollt[k - anfang] && roh[k].S.Art == Art.Kulisse && roh[k].S.Volk is null && roh[k].H.EckGiebel == 0 && roh[k].H.Einwohnerhaus == 0;
            for (var k = anfang; k < ende; k++)
            {
                if (!Echt(k)) { aus.Add(roh[k]); continue; }
                var (h, s, p) = roh[k];
                var key = schluessel[k - anfang];
                if (k + 1 < ende && Echt(k + 1) && Zusammen(h, roh[k + 1].H) is { } vorn && Fuellhaeuser.Paar(h.Breite, roh[k + 1].H.Breite, key))
                {
                    var n = roh[k + 1].H;
                    h = (vorn == 0 ? h : n) with { Breite = h.Breite + n.Breite };
                    k++;
                }
                var art = Fuellhaeuser.Waehlen(h.Breite, key);
                aus.Add((h with { Modul = art!.Modul, VolkFest = true }, s, p));
            }
            anfang = ende;
        }
        return aus;
    }

    /// <summary>
    /// Das L-Eckhaus (<see cref="Fuellhaeuser.EckL"/>, Nutzer 05.12.2026): Auf Wurf (Streuwert der Parzelle) ersetzt es das Giebelhaus einer Kulissen-Ecke, wenn die Zeilen
    /// beider Straßen Platz machen: Das Haus ist 14 × 14 m, der Rahmen hat seinen Ursprung an der Kreuzungsecke (Hauptstraße vorn, Kreuzung links); es nimmt die
    /// Kulissen nebenan auf beiden Straßen (je 4 bis 8 m breit, hinter der 8-m-Parzelle der Ecke, bis 2,5 m Abstand und 3 m Versatz der Fronten) und den Raum dahinter. Das Modell wird auf die
    /// wirkliche Größe (bis zum fernen Ende der Nachbarn, 0,8- bis 1,25-fach) gestreckt. Fehlt ein Nachbar (Einwohnerhaus, Bauland, Grundstück, Ecke, andere Breite) oder steht
    /// dahinter etwas, bleibt das Giebelhaus.
    /// </summary>
    static List<(Haus H, Stueck S, Parzelle P)> EckenLVerteilen(List<(Haus H, Stueck S, Parzelle P)> roh,
        Dictionary<int, (double Ox, double Oz, double Ex, double Ez, double Tx, double Tz)> rahmen, IReadOnlyList<KernRechteck> grund)
    {
        if (rahmen.Count == 0) return roh;
        var weg = new HashSet<int>();
        var neu = new Dictionary<int, Haus>();
        bool Kulisse(int i) => roh[i].S.Art == Art.Kulisse && roh[i].S.Volk is null && roh[i].H.Einwohnerhaus == 0;
        const double platz = 8;   // die Ecke selbst (= Zeilenplan.Tiefe): Parzelle 8 × 8 m
        foreach (var (k, f) in rahmen.OrderBy(x => x.Key))
        {
            if (!Kulisse(k) || (Zeilenplan.Streuwert(roh[k].H.Parzelle + "|eckl") >> 8) % 2 != 0) continue;
            (double U, double V) Lok(double x, double z) => ((x - f.Ox) * f.Ex + (z - f.Oz) * f.Ez, (x - f.Ox) * f.Tx + (z - f.Oz) * f.Tz);
            int n1 = -1, n2 = -1;
            double w1 = 0, w2 = 0;   // Breite und Tiefe des Hauses: bis zum fernen Ende des Nachbarn
            for (var i = 0; i < roh.Count; i++)
            {
                if (i == k || weg.Contains(i) || !Kulisse(i) || roh[i].H.EckGiebel != 0) continue;
                var h = roh[i].H;
                var punkte = new[] { 0.0, h.Breite }.SelectMany(a => new[] { 0.0, h.TiefeWirksam }.Select(b => Lok(h.Ox + h.Ex * a + h.Tx * b, h.Oz + h.Ez * a + h.Tz * b))).ToList();
                var (u0, u1, v0, v1) = (punkte.Min(q => q.U), punkte.Max(q => q.U), punkte.Min(q => q.V), punkte.Max(q => q.V));
                // Die Fronten zweier Straßen liegen nicht ganz auf einer Linie (Straßenbreiten): bis 2,5 m Abstand zur Ecke und 3 m Versatz nach vorn gelten noch als Nachbar
                if (u0 is >= platz - 0.1 and <= platz + 2.5 && v0 is >= -3.0 and <= 0.6 && v1 is >= 4 and <= 9.5 && u1 - u0 is >= 3.9 and <= 8.1) { n1 = i; w1 = u1; }
                else if (v0 is >= platz - 0.1 and <= platz + 2.5 && u0 is >= -3.0 and <= 0.6 && u1 is >= 4 and <= 9.5 && v1 - v0 is >= 3.9 and <= 8.1) { n2 = i; w2 = v1; }
            }
            if (w1 / Fuellhaeuser.EckMass is < 0.8 or > 1.25 || w2 / Fuellhaeuser.EckMass is < 0.8 or > 1.25) continue;
            if (n1 < 0 || n2 < 0) continue;
            // der Raum dahinter (u von 8 bis 8 + w1, v von 8 bis 8 + w2) muss frei sein von anderen Häusern und Grundstücken
            var frei = true;
            var anderer = roh.Select((r, i) => (r.H, i)).Where(x => x.i != k && x.i != n1 && x.i != n2 && !weg.Contains(x.i)).Select(x => new KernRechteck(x.H.Ox, x.H.Oz, x.H.Ex, x.H.Ez, x.H.Tx, x.H.Tz, x.H.Breite, x.H.TiefeWirksam))
                .Concat(grund).ToList();
            // das ganze Haus (Flügel A: u ab 6, Flügel B: v ab 6) im Meterraster, bis 0,3 m vom Rand
            for (var u = 0.3; u < w1 && frei; u += 0.6)
                for (var v = 0.3; v < w2; v += 0.6)
                {
                    if (u < 6 && v < 6) continue;   // der Platz an der Ecke
                    var (x, z) = (f.Ox + f.Ex * u + f.Tx * v, f.Oz + f.Ez * u + f.Tz * v);
                    if (anderer.Any(r => Innen(r, x, z))) { frei = false; break; }
                }
            if (!frei) continue;
            var art = Fuellhaeuser.EckL[(int)((Zeilenplan.Streuwert(roh[k].H.Parzelle + "|eckldach") >> 8) % (uint)Fuellhaeuser.EckL.Length)];
            weg.Add(n1); weg.Add(n2);
            neu[k] = roh[k].H with { Modul = art.Modul, Ox = f.Ox, Oz = f.Oz, Ex = f.Ex, Ez = f.Ez, Tx = f.Tx, Tz = f.Tz, Breite = w1, Tiefe = w2, VolkFest = true };
        }
        var aus = new List<(Haus H, Stueck S, Parzelle P)>(roh.Count);
        for (var i = 0; i < roh.Count; i++)
        {
            if (weg.Contains(i)) continue;
            aus.Add(neu.TryGetValue(i, out var h) ? (h, roh[i].S, roh[i].P) : roh[i]);
        }
        return aus;
    }

    /// <summary>Stehen zwei Häuser in einer Geraden Kante an Kante (gleiche Richtung und Tiefe)? 0: <paramref name="a"/> liegt vorn (im Rahmen), 1: <paramref name="b"/>; sonst null.</summary>
    static int? Zusammen(Haus a, Haus b)
    {
        if (Math.Abs(a.Ex - b.Ex) > 1e-3 || Math.Abs(a.Ez - b.Ez) > 1e-3 || Math.Abs(a.Tx - b.Tx) > 1e-3 || Math.Abs(a.Tz - b.Tz) > 1e-3) return null;
        if (Math.Abs(a.Ox + a.Ex * a.Breite - b.Ox) < 0.05 && Math.Abs(a.Oz + a.Ez * a.Breite - b.Oz) < 0.05) return 0;
        if (Math.Abs(b.Ox + b.Ex * b.Breite - a.Ox) < 0.05 && Math.Abs(b.Oz + b.Ez * b.Breite - a.Oz) < 0.05) return 1;
        return null;
    }

    /// <summary>
    /// Die Mischung der Kulissen nach den Gewichten der Völker: Halblinge stehen in Zeilen nur am Zeilenende, darum bekommen die Häuser dort so
    /// viele Halblinge, dass es insgesamt etwa ihrem Gewicht entspricht (höchstens alle). Gerechnet an einem Plan (<see cref="Planen"/>, Mischung egal).
    /// </summary>
    public static Mischung MischungFuer(IReadOnlyList<(string Volk, double Gewicht)> gewichte, IReadOnlyList<Haus> plan)
    {
        var summe = gewichte.Sum(g => Math.Max(0, g.Gewicht));
        var halb = summe <= 0 ? 0 : gewichte.Where(g => g.Volk == "halbling").Sum(g => Math.Max(0, g.Gewicht)) / summe;
        var frei = plan.Where(h => h.Zeile && !h.VolkFest).ToList();
        var amEnde = frei.Count(h => h.AmEnde);
        return new Mischung(gewichte, amEnde == 0 ? 0 : Math.Min(1, halb * frei.Count / amEnde));
    }

    /// <summary>Volk einer Kulisse: fest aus Parzelle und Stelle.</summary>
    static string VolkWahl(Haus h, Mischung m)
    {
        var schluessel = h.Parzelle + "|" + Zahl(h.Von);
        var wurf = Zeilenplan.Streuwert(schluessel + "|volk") / 4294967296.0;
        if (h.Zeile)
        {
            if (h.AmEnde && Zeilenplan.Streuwert(schluessel + "|halbling") / 4294967296.0 < m.HalblingAmEnde) return "halbling";
            return Gewichtet(m.Gewichte.Where(g => g.Volk != "halbling"), wurf);
        }
        return Gewichtet(m.Gewichte, wurf);
    }

    static string Gewichtet(IEnumerable<(string Volk, double Gewicht)> gewichte, double wurf)
    {
        var liste = gewichte.Where(g => g.Gewicht > 0 && Array.IndexOf(Voelker, g.Volk) >= 0).ToList();
        var summe = liste.Sum(g => g.Gewicht);
        if (summe <= 0) return "mensch";
        var ziel = wurf * summe;
        foreach (var (volk, gewicht) in liste)
        {
            if (ziel < gewicht) return volk;
            ziel -= gewicht;
        }
        return liste[^1].Volk;
    }

    static string Zahl(double x) => ((long)Math.Round(x * 100)).ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>
    /// Liegt der Querweg der Ecke am Ende der Parzelle (in Laufrichtung des Weges, sonst an ihrem Anfang)? Wie die Rechnung des Kerns: 2 m
    /// hinter dem Ende bzw. vor dem Anfang in halber Tiefe liegt ein anderer Weg mit Front, ungefähr quer zur Front.
    /// </summary>
    static bool QuerwegAmEnde(Parzelle p, string eigener, IReadOnlyList<Kartenweg> wege, Frontvorgaben v)
    {
        bool Quer(double u)
        {
            var (x, z) = (p.Ax + p.Rx * u + p.Tx * p.Tiefe / 2, p.Az + p.Rz * u + p.Tz * p.Tiefe / 2);
            foreach (var w in wege)
            {
                if (w.Name == eigener || !Frontvorgaben.HatFront(w.Klasse) || w.Verlauf.Count < 2) continue;
                var halb = w.BreiteWirksam / 2;
                for (var i = 0; i + 1 < w.Verlauf.Count; i++)
                {
                    var (a, c) = (w.Verlauf[i], w.Verlauf[i + 1]);
                    if (AbstandZurStrecke(x, z, a[0], a[1], c[0], c[1]) > halb + v.Abstand + 2) continue;
                    var (dx, dz) = (c[0] - a[0], c[1] - a[1]);
                    var l = Math.Sqrt(dx * dx + dz * dz);
                    if (l > 1e-6 && Math.Abs((dx * p.Rx + dz * p.Rz) / l) <= v.EckeKosinus) return true;
                }
            }
            return false;
        }
        return Quer(p.Breite + 2) || !Quer(-2);
    }

    static double AbstandZurStrecke(double px, double pz, double ax, double az, double bx, double bz)
    {
        var (dx, dz) = (bx - ax, bz - az);
        var l2 = dx * dx + dz * dz;
        var t = l2 < 1e-12 ? 0 : Math.Clamp(((px - ax) * dx + (pz - az) * dz) / l2, 0, 1);
        var (qx, qz) = (ax + dx * t - px, az + dz * t - pz);
        return Math.Sqrt(qx * qx + qz * qz);
    }

    static bool Innen(KernRechteck r, double x, double z)
    {
        var (dx, dz) = (x - r.Ax, z - r.Az);
        var u = dx * r.Rx + dz * r.Rz;
        var w = dx * r.Tx + dz * r.Tz;
        return u > 0.01 && u < r.Breite - 0.01 && w > 0.01 && w < r.Tiefe - 0.01;
    }

    static (double X0, double Z0, double X1, double Z1) Rahmen(KernRechteck r)
    {
        var xs = new[] { r.Ax, r.Ax + r.Rx * r.Breite, r.Ax + r.Tx * r.Tiefe, r.Ax + r.Rx * r.Breite + r.Tx * r.Tiefe };
        var zs = new[] { r.Az, r.Az + r.Rz * r.Breite, r.Az + r.Tz * r.Tiefe, r.Az + r.Rz * r.Breite + r.Tz * r.Tiefe };
        return (xs.Min(), zs.Min(), xs.Max(), zs.Max());
    }
}
