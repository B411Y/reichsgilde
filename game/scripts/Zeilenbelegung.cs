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
///     trägt ein ganz normales Giebelhaus (8 m), dessen Eingang zur näheren der beiden Straßen zeigt. Auf schmalen Kulissenresten
///     in Zeilen passt ab 3 m der kleine Ziegelgiebel aus dem Füllhausbaukasten.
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
    /// (für die Seite des Querwegs an der Ecke); <paramref name="vorgaben"/>: Abstand und Eckwinkel wie im Kern; <paramref name="fuellhaeuser"/>: die
    /// Füllhäuser des Kerns (<see cref="Fuellhausplan"/>, <see cref="Bauwesen.FuellhaeuserJetzt"/>; null: keine).
    /// </summary>
    public static List<Haus> Planen(Stadtfronten fronten, IReadOnlyList<Stueck> stuecke, IReadOnlyList<KernRechteck> grundstuecke,
        IReadOnlyList<Kartenweg> wege, Mischung mischung, Frontvorgaben? vorgaben = null, Fuellhausplan? fuellhaeuser = null, bool? alleKulissen = null)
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
        foreach (var a in fronten.Abschnitte)
            foreach (var p in a.Parzellen)
            {
                if (!jeParzelle.TryGetValue(p.Kennung, out var liste)) continue;
                foreach (var s in liste.OrderBy(x => x.Von))
                {
                    var breite = s.Bis - s.Von;
                    var ecke = p.Art == Parzellenart.Eckhaus && s.Von < 1e-6 && s.Bis > p.Breite - 1e-6 && breite >= Zeilenplan.Tiefe - 1e-6;
                    var schmal = fuellhaeuser is not null && a.Zeile && p.Art == Parzellenart.Zeilenhaus &&
                        s is { Art: Art.Kulisse, Volk: null, Haus: 0 } && breite >= Fuellhaeuser.Schmalhaus.Breite &&
                        breite < 4 && breite < p.Breite;
                    var modul = schmal ? Fuellhaeuser.Schmalhaus.Modul : ecke ? "k_g8" : Zeilenplan.KoerperFuer(breite);
                    if (modul.Length == 0) continue;
                    var mb = schmal ? Fuellhaeuser.Schmalhaus.Breite : (double)Zeilenplan.Breite(modul);
                    var links = Math.Abs(p.Tx - p.Rz) < 1e-3 && Math.Abs(p.Tz + p.Rx) < 1e-3; // Häuser links der Laufrichtung: rechts von der Straße = R
                    var (ox, oz, ex, ez) = links
                        ? (p.Ax + p.Rx * s.Von, p.Az + p.Rz * s.Von, p.Rx, p.Rz)
                        : (p.Ax + p.Rx * s.Bis, p.Az + p.Rz * s.Bis, -p.Rx, -p.Rz);
                    var (tx, tz) = (p.Tx, p.Tz);
                    var eckGiebel = 0;
                    if (ecke)
                    {
                        // Ecke: ein ganz normales Giebelhaus (8 × 8 m); sein Giebel zeigt zur näheren Straße
                        // (dann ist der Rahmen um 90° gedreht: Vorderseite am Querweg, Grundfläche bleibt dieselbe).
                        // Der Querweg liegt von der Straße aus rechts, wenn er am Ende der Parzelle liegt und die Häuser links stehen (sonst umgekehrt).
                        if (Querfront(p, ex, ez, wege, v) is { } querRechts)
                        {
                            eckGiebel = 2;
                            (ox, oz, ex, ez, tx, tz) = Zeilenplan.EckeGedreht(ox, oz, ex, ez, tx, tz, mb, querRechts);
                        }
                        else eckGiebel = 1;
                    }
                    roh.Add((new Haus(a.Kennung, "", modul, ox, oz, ex, ez, tx, tz, mb, false, false, eckGiebel,
                        s.Art == Art.Einwohnerhaus ? s.Haus : 0, p.Kennung, s.Von, a.Zeile, s.Volk is not null), s, p));
                }
            }

        // 1b. Füllhäuser (Nutzer, 05.12.2026, siehe Fuellhaeuser): welche Parzellen, sagt der Kern (Fuellhausplan); hier Modul „f_…“ mit der Breite des Platzes
        // (das Modell wird in der Darstellung auf sie gestreckt), zwei Nachbarn können ein breites Haus werden. Nur Kulissen ohne festes Volk, keine Ecke, kein Einwohnerhaus.
        if (fuellhaeuser is not null) roh = FuellhaeuserVerteilen(EckenLVerteilen(roh, fuellhaeuser), fuellhaeuser, alleKulissen ?? Fuellhaeuser.Voll);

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
            // Der Strohgiebel mit zwei gleichwertigen Außentüren bleibt für Einzelhäuser
            // und geschlossene Höfe. In der Zeile mit freiem Rücken nur eine Straßentür.
            if (h.Zeile && h.Modul == "f_g6_stroh" &&
                !Beruehrt(k, h.Ox + h.Ex * h.Breite / 2 + h.Tx * (h.TiefeWirksam + 1),
                             h.Oz + h.Ez * h.Breite / 2 + h.Tz * (h.TiefeWirksam + 1)))
                h = h with { Modul = h.Breite <= 6 ? "f_g4_stroh" : "f_t6_stroh" };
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

    // Vom Mittelpunkt der quadratischen Parzelle zu den Straßenrändern messen.
    // Eine Messung erst ab dem gedrehten Giebel würde die getroffene Wahl bevorzugen.
    static bool? Querfront(Parzelle p, double ex, double ez, IReadOnlyList<Kartenweg> wege, Frontvorgaben v)
    {
        double vorne = double.PositiveInfinity, quer = double.PositiveInfinity;
        bool rechts = false;
        foreach (var w in wege)
        {
            if (!Frontvorgaben.HatFront(w.Klasse) || w.Verlauf.Count < 2) continue;
            var (stelle, abstand) = Wegbelag.Projektion(w.Verlauf, p.X, p.Z);
            var ort = Wegbelag.Punkt(w.Verlauf, stelle);
            var (x, z) = (ort.X - p.X, ort.Z - p.Z);
            var rand = abstand - w.BreiteWirksam / 2;
            var tiefe = x * p.Tx + z * p.Tz;
            if (Math.Abs(tiefe) <= abstand * v.EckeKosinus)
            {
                if (rand >= quer) continue;
                quer = rand;
                rechts = x * ex + z * ez > 0;
            }
            else if (tiefe < 0) vorne = Math.Min(vorne, rand);
        }
        // Nur bei zwei gleich nahen Fronten entscheidet weiterhin die feste Parzellenwahl.
        if (quer < vorne - 1e-6 ||
            (Math.Abs(quer - vorne) <= 1e-6 && Zeilenplan.Streuwert(p.Kennung + "|eckgiebel") % 2 != 0)) return rechts;
        return null;
    }

    /// <summary>
    /// Setzt die Füllhäuser (<see cref="Fuellhaeuser"/>) auf die Parzellen, die der Kern dafür bestimmt (<see cref="Fuellhausplan.Ist"/>): Wer eine Kulisse
    /// ohne festes Volk ist und keine Ecke, bekommt ein Modul „f_…“ mit der Breite seines Platzes. Zwei Füllhaus-Nachbarn, die der Kern als Paar festlegt
    /// (<see cref="Fuellhausplan.Paare"/>, zusammen 10 bis 14 m) und die Kante an Kante in einer Geraden stehen, werden ein Haus (Rahmen des vorderen). Nur zum Messen (<see cref="Fuellhaeuser.Voll"/>): jede Kulisse.
    /// </summary>
    static List<(Haus H, Stueck S, Parzelle P)> FuellhaeuserVerteilen(List<(Haus H, Stueck S, Parzelle P)> roh, Fuellhausplan plan, bool alleKulissen)
    {
        var aus = new List<(Haus H, Stueck S, Parzelle P)>(roh.Count);
        bool Echt(int k) => (alleKulissen || plan.Ist(roh[k].H.Parzelle)) && !Fuellhaeuser.Ist(roh[k].H.Modul)
                            && roh[k].S.Art == Art.Kulisse && roh[k].S.Volk is null && roh[k].H.EckGiebel == 0 && roh[k].H.Einwohnerhaus == 0;
        for (var k = 0; k < roh.Count; k++)
        {
            if (!Echt(k)) { aus.Add(roh[k]); continue; }
            var (h, s, p) = roh[k];
            var key = h.Parzelle + "|" + Zahl(h.Von);
            if (k + 1 < roh.Count && roh[k + 1].H.Abschnitt == h.Abschnitt && Echt(k + 1) && Zusammen(h, roh[k + 1].H) is { } vorn
                && (alleKulissen ? Fuellhaeuser.Paar(h.Breite, roh[k + 1].H.Breite, key) : plan.IstPaar(h.Parzelle, roh[k + 1].H.Parzelle)))
            {
                var n = roh[k + 1].H;
                h = (vorn == 0 ? h : n) with { Breite = h.Breite + n.Breite };
                k++;
            }
            var art = Fuellhaeuser.Waehlen(h.Breite, key);
            aus.Add((h with { Modul = art!.Modul, VolkFest = true }, s, p));
        }
        return aus;
    }

    /// <summary>
    /// Die L-Eckhäuser des Kerns (<see cref="Fuellhausplan.Eckhaeuser"/>, Nutzer 05.12.2026): Wo Ecke und beide Nachbarn noch als Kulisse stehen, ersetzt das
    /// L-Eckhaus (14 × 14 m, Rahmen mit Ursprung an der Kreuzungsecke, auf die wirkliche Größe gestreckt) das Giebelhaus der Ecke und nimmt die Nachbarn auf;
    /// die Dachart (Ziegel oder Stroh) ist ein Wurf der Parzelle.
    /// </summary>
    static List<(Haus H, Stueck S, Parzelle P)> EckenLVerteilen(List<(Haus H, Stueck S, Parzelle P)> roh, Fuellhausplan plan)
    {
        if (plan.Eckhaeuser.Count == 0) return roh;
        var weg = new HashSet<int>(); // nur nachgeschlagen
        var neu = new Dictionary<int, Haus>(); // nur nachgeschlagen
        bool Kulisse(int i) => roh[i].S.Art == Art.Kulisse && roh[i].S.Volk is null && roh[i].H.Einwohnerhaus == 0;
        int Finde(string parzelle, bool ecke) => roh.FindIndex(r => r.H.Parzelle == parzelle && (r.H.EckGiebel != 0) == ecke);
        foreach (var e in plan.Eckhaeuser)
        {
            var (k, n1, n2) = (Finde(e.Ecke, true), Finde(e.Nachbar1, false), Finde(e.Nachbar2, false));
            if (k < 0 || n1 < 0 || n2 < 0 || !Kulisse(k) || !Kulisse(n1) || !Kulisse(n2) || weg.Contains(n1) || weg.Contains(n2)) continue;
            var art = Fuellhaeuser.EckL[(int)((Zeilenplan.Streuwert(roh[k].H.Parzelle + "|eckldach") >> 8) % (uint)Fuellhaeuser.EckL.Length)];
            weg.Add(n1); weg.Add(n2);
            neu[k] = roh[k].H with { Modul = art.Modul, Ox = e.Ox, Oz = e.Oz, Ex = e.Ex, Ez = e.Ez, Tx = e.Tx, Tz = e.Tz, Breite = e.Breite, Tiefe = e.Tiefe, VolkFest = true };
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
