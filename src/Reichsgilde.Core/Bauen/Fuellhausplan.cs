using System.Globalization;

namespace Reichsgilde.Core.Bauen;

/// <summary>
/// Ein L-Eckhaus der Kulisse (Nutzer 05.12.2026): Es ersetzt das Giebelhaus der Ecke <paramref name="Ecke"/> und nimmt die Nachbarn
/// <paramref name="Nachbar1"/> (an der Hauptstraße) und <paramref name="Nachbar2"/> (am Querweg) samt dem Raum dahinter auf. Rahmen: Ursprung an
/// der Kreuzungsecke, E entlang der Hauptstraße, T in die Tiefe (zum Querweg hin); <paramref name="Breite"/> und <paramref name="Tiefe"/> reichen bis
/// zum fernen Ende der Nachbarn.
/// </summary>
public sealed record FuellEckhaus(string Ecke, string Nachbar1, string Nachbar2, double Ox, double Oz, double Ex, double Ez, double Tx, double Tz,
    double Breite, double Tiefe)
{
    /// <summary>Die ganze Fläche des Hauses (mit dem offenen Platz an der Kreuzungsecke).</summary>
    public Rechteck Rechteck => new(Ox, Oz, Ex, Ez, Tx, Tz, Breite, Tiefe);
}

/// <summary>
/// Zwei benachbarte Füllhaus-Parzellen, die ein breites Füllhaus tragen (Nutzer 05.12.2026, F16): <paramref name="Erste"/> liegt in der Reihenfolge der
/// Front vor <paramref name="Zweite"/>; zusammen sind sie <see cref="Fuellhausplan.PaarMin"/> bis <see cref="Fuellhausplan.PaarMax"/> m breit.
/// </summary>
public sealed record FuellPaar(string Erste, string Zweite);

/// <summary>
/// Füllhäuser: eingeschossige Häuser der Kulisse in den Häuserzeilen. Seit dem 29.12.2026 (Bausystem „nur Bauplätze“) stehen sie auf den Bauplätzen, bis
/// jemand dort baut oder einzieht – gesperrt ist keins mehr. Welche Parzellen am Partiebeginn eins tragen, wird je Partie gelost
/// (<see cref="Planen(Stadtfronten, Stadtkarte, Frontvorgaben?, Zeilenlos?, int)"/> mit <see cref="Zeilenlos"/>). Ohne Los folgt der Plan fest aus der Karte:
/// So zeigt ihn das Hauptmenü, und nach ihm zählt der Kern die Hausplätze der Einwohner (<see cref="Bauwesen.Wohnplaetze"/>).
///
///   • Mit Los: so viele Füllhäuser, dass genau die Wohnplätze übrig bleiben; alle Regeln unten gelten weiter, Würfe statt Streuwerten.
///   • Ohne Los: etwa jedes vierte Haus einer Zeile (Streuwert von Parzelle und Stelle, <see cref="Nenner"/>; Nutzer 05.12.2026, vorher jedes dritte), nie
///     mehr als <see cref="MaxReihe"/> nebeneinander; keine Ecke (das Giebelhaus der Ecke bleibt), keine Stücke unter 4 m (dort steht kein Haus).
///   • Kein Füllhaus in einer Bauzone für Werkstätten (<see cref="Bauzone.NurWerkstaetten"/>; Nutzer 05.12.2026): Liegt ein Punkt der Parzelle
///     (Mitte, hintere Ecken) in einer solchen Zone, bleibt das Haus ein gewöhnliches – auch als Ecke oder Nachbar eines L-Eckhauses.
///   • Breites Füllhaus (Nutzer 05.12.2026, F16): Neben einem gewählten Füllhaus wird auf Wurf (<see cref="PaarNenner"/>, F17 B: jedes zweite
///     mögliche Paar) auch die nächste Kulisse der Zeile Füllhaus, wenn beide Kante an Kante stehen und zusammen <see cref="PaarMin"/> bis <see cref="PaarMax"/> m breit sind; die beiden tragen ein
///     Haus (<see cref="Paare"/>), damit auch die 10,5 und 12 m breiten Modelle vorkommen. Die Obergrenze <see cref="MaxReihe"/> zählt Parzellen.
///   • L-Eckhaus: auf Wurf ersetzt es das Giebelhaus einer rechtwinkligen Ecke, wenn die Nachbarn an beiden Straßen (4 bis 8 m breit) Platz machen
///     und der Raum dahinter frei ist; Ecke und beide Nachbarn sind dann Füllhaus-Parzellen.
///
/// Die Darstellung liest den Plan nur (<see cref="Bauwesen.FuellhaeuserJetzt"/>, <c>game/scripts/Zeilenbelegung.cs</c>) und wählt dort die Modelle. Reine
/// Rechnung: Die Würfe kommen fertig herein, kein Dictionary in der Reihenfolge.
/// </summary>
public sealed class Fuellhausplan
{
    /// <summary>Jedes vierte Haus (Nutzer 05.12.2026, vorher 3).</summary>
    public const uint Nenner = 4;

    /// <summary>Nie mehr als so viele Füllhäuser nebeneinander.</summary>
    public const int MaxReihe = 3;

    /// <summary>Zwei Nachbarn werden ein breites Füllhaus, wenn ihre Breiten zusammen in diesem Bereich liegen (m).</summary>
    public const double PaarMin = 10, PaarMax = 14;

    /// <summary>Nur jedes zweite mögliche Paar wird ein breites Füllhaus (Wurf <c>Streuwert &gt;&gt; 8</c>; Nutzer 05.12.2026, F17 B: gibt etwa die Hälfte der Hausplätze zurück).</summary>
    public const uint PaarNenner = 2;

    /// <summary>Seitenlänge des L-Eckhauses im Modell (m); gestreckt wird es auf 0,8- bis 1,25-fach.</summary>
    public const double EckMass = 14;

    /// <summary>
    /// Größte Streckung des L-Eckhauses (Faktor auf <see cref="EckMass"/>). Rückt der Rahmen bündig an die Front der Nachbarreihen vor, wächst er höchstens bis hierhin:
    /// ohne diese Grenze entstünde in Köln ein L-Eckhaus von 17,8 × 15 m (Test „L-Eckhaus Köln“) und die Zahl der bebauten Plätze änderte sich (165 → 167).
    /// </summary>
    public const double HoechsteStreckungLEcke = 1.25;

    /// <summary>Haustiefe aller Zeilenhäuser (m, wie <c>Zeilenplan.Tiefe</c> der Darstellung).</summary>
    public const double HausTiefe = 8;

    private readonly HashSet<string> _parzellen; // nur nachgeschlagen; die Reihenfolge steht in Parzellen

    private Fuellhausplan(IReadOnlyList<string> parzellen, IReadOnlyList<FuellEckhaus> eckhaeuser, IReadOnlyList<FuellPaar> paare, HashSet<string>? menge = null)
    {
        Parzellen = parzellen;
        Eckhaeuser = eckhaeuser;
        Paare = paare;
        _parzellen = menge ?? new HashSet<string>(parzellen, StringComparer.Ordinal);
    }

    /// <summary>Kein Füllhaus (ohne Zeilen).</summary>
    public static Fuellhausplan Leer { get; } = new(Array.Empty<string>(), Array.Empty<FuellEckhaus>(), Array.Empty<FuellPaar>());

    /// <summary>Die Parzellen mit Füllhäusern (auch Ecke und Nachbarn der L-Eckhäuser) in der Reihenfolge der Fronten.</summary>
    public IReadOnlyList<string> Parzellen { get; }

    /// <summary>Die L-Eckhäuser in der Reihenfolge der Fronten.</summary>
    public IReadOnlyList<FuellEckhaus> Eckhaeuser { get; }

    /// <summary>Die breiten Füllhäuser aus zwei Parzellen (beide stehen auch in <see cref="Parzellen"/>) in der Reihenfolge der Fronten.</summary>
    public IReadOnlyList<FuellPaar> Paare { get; }

    /// <summary>Tragen die beiden Parzellen zusammen ein breites Füllhaus (Reihenfolge egal)?</summary>
    public bool IstPaar(string a, string b)
    {
        foreach (var p in Paare)
            if ((p.Erste == a && p.Zweite == b) || (p.Erste == b && p.Zweite == a)) return true;
        return false;
    }

    /// <summary>Trägt diese Parzelle ein Füllhaus (oder gehört sie zu einem L-Eckhaus)?</summary>
    public bool Ist(string parzelle) => _parzellen.Contains(parzelle);

    /// <summary>
    /// Derselbe Plan nur mit den Parzellen, die <paramref name="parzelle"/> behält, und den L-Eckhäusern, die <paramref name="eckhaus"/> behält und
    /// deren drei Parzellen alle bleiben, und den Paaren, deren beide Parzellen bleiben (Reihenfolge wie im Plan).
    /// </summary>
    public Fuellhausplan Nur(Func<string, bool> parzelle, Func<FuellEckhaus, bool>? eckhaus = null)
    {
        var bleiben = Parzellen.Where(parzelle).ToList();
        if (bleiben.Count == Parzellen.Count && eckhaus is null) return this;
        var menge = new HashSet<string>(bleiben, StringComparer.Ordinal);
        var ecken = Eckhaeuser.Where(e => menge.Contains(e.Ecke) && menge.Contains(e.Nachbar1) && menge.Contains(e.Nachbar2) && (eckhaus?.Invoke(e) ?? true)).ToList();
        var paare = Paare.Where(p => menge.Contains(p.Erste) && menge.Contains(p.Zweite)).ToList();
        return new Fuellhausplan(bleiben, ecken, paare, menge);
    }

    /// <summary>
    /// Der Plan mit genau diesen Parzellen (Reihenfolge der Fronten); von den L-Eckhäusern und Paaren bleiben die, die <paramref name="unberuehrt"/> alle ihre
    /// Parzellen nennt, von den L-Eckhäusern dazu nur, was <paramref name="eckhaus"/> behält.
    /// </summary>
    internal Fuellhausplan Mit(IReadOnlyList<string> parzellen, Func<string, bool> unberuehrt, Func<FuellEckhaus, bool> eckhaus) =>
        new(parzellen, Eckhaeuser.Where(e => unberuehrt(e.Ecke) && unberuehrt(e.Nachbar1) && unberuehrt(e.Nachbar2) && eckhaus(e)).ToList(),
            Paare.Where(p => unberuehrt(p.Erste) && unberuehrt(p.Zweite)).ToList());

    /// <summary>FNV-1a (32 Bit) über die Zeichen – der Streuwert der Zeilen (<c>Zeilenplan.Streuwert</c> der Darstellung ruft ihn).</summary>
    public static uint Streuwert(string s)
    {
        uint h = 2166136261;
        foreach (var c in s) h = (h ^ c) * 16777619;
        return h;
    }

    /// <summary>Schlüssel eines Hauses für die Würfe: Parzelle und Stelle (Hundertstel Meter).</summary>
    public static string Schluessel(string parzelle, double von) => parzelle + "|" + ((long)Math.Round(von * 100)).ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Welche Häuser einer Zeile (in der Reihenfolge entlang der Front) Füllhäuser sein wollen, nach dem Streuwert ihres Schlüssels und mit der
    /// Obergrenze <see cref="MaxReihe"/> – ein Haus, das das Maß sprengte, bleibt ein gewöhnliches.
    /// </summary>
    public static bool[] Bestimmen(IReadOnlyList<string> schluessel)
    {
        var aus = new bool[schluessel.Count];
        var reihe = 0;
        for (var i = 0; i < aus.Length; i++)
        {
            var wunsch = Streuwert(schluessel[i] + "|fuellhaus") % Nenner == 0;
            aus[i] = wunsch && reihe < MaxReihe;
            reihe = aus[i] ? reihe + 1 : 0;
        }
        return aus;
    }

    /// <summary>Ein Haus der Startbelegung: Abschnitt, Parzelle, Rahmen (wie die Darstellung), Breite des Körpers, Ecke (0: keine, 1/2: Giebel).</summary>
    private sealed record Haus(int Abschnitt, Parzelle P, double Ox, double Oz, double Ex, double Ez, double Tx, double Tz, double Breite, int EckGiebel,
        bool Werkstattzone)
    {
        public Rechteck Rechteck => new(Ox, Oz, Ex, Ez, Tx, Tz, Breite, HausTiefe);
    }

    /// <summary>Breite des größten Giebelhauses, das auf das Stück passt (4, 6, 8 m), 0 unter 4 m – wie <c>Zeilenplan.KoerperFuer</c>.</summary>
    public static double Koerperbreite(double breite) => breite >= 8 - 1e-6 ? 8 : breite >= 6 - 1e-6 ? 6 : breite >= 4 - 1e-6 ? 4 : 0;

    /// <summary>Der Rahmen eines Giebelhauses an der Ecke, um 90° gedreht (Vorderseite am Querweg) – wie <c>Zeilenplan.EckeGedreht</c>.</summary>
    public static (double Ox, double Oz, double Ex, double Ez, double Tx, double Tz) EckeGedreht(double ox, double oz, double ex, double ez, double tx, double tz,
        double breite, bool querRechts) =>
        querRechts
            ? (ox + ex * breite, oz + ez * breite, tx, tz, -ex, -ez)
            : (ox + tx * breite, oz + tz * breite, -tx, -tz, ex, ez);

    /// <summary>
    /// Der Plan der Füllhäuser einer Karte (Fronten mit den Vorgaben der Daten; aus der Karte die Wege für die Seite des Querwegs an den Ecken und
    /// die Bauzonen für Werkstätten, in denen kein Füllhaus steht). Mit <paramref name="los"/> die Füllhäuser einer Partie: Die Lose bestimmen, wo sie stehen,
    /// und <paramref name="wohnplaetze"/> bebaute Plätze bleiben ohne (für die Einwohner).
    /// </summary>
    public static Fuellhausplan Planen(Stadtfronten fronten, Stadtkarte karte, Frontvorgaben? vorgaben = null, Zeilenlos? los = null, int wohnplaetze = 0)
    {
        var v = vorgaben ?? Frontvorgaben.Standard;
        var wege = karte.Wege;
        var werkstattzonen = karte.Bauzonen.Where(z => z.NurWerkstaetten && z.Flaeche.Count >= 3).ToList();

        // 1. Die Häuser am Partiebeginn: jede Parzelle außer dem Bauland eine Kulisse (Reihenfolge: Abschnitte, Parzellen)
        var haeuser = new List<Haus>();
        var eckRahmen = new List<(int Index, (double Ox, double Oz, double Ex, double Ez, double Tx, double Tz) F)>();
        for (var ai = 0; ai < fronten.Abschnitte.Count; ai++)
        {
            var a = fronten.Abschnitte[ai];
            foreach (var p in a.Parzellen)
            {
                if (p.StartFrei) continue;
                double von = 0, bis = p.Breite, breite = bis - von;
                var ecke = p.Art == Parzellenart.Eckhaus && p.Breite >= HausTiefe - 1e-6;
                var mb = ecke ? 8 : Koerperbreite(breite);
                if (mb <= 0) continue;
                var links = Math.Abs(p.Tx - p.Rz) < 1e-3 && Math.Abs(p.Tz + p.Rx) < 1e-3;
                var (ox, oz, ex, ez) = links
                    ? (p.Ax + p.Rx * von, p.Az + p.Rz * von, p.Rx, p.Rz)
                    : (p.Ax + p.Rx * bis, p.Az + p.Rz * bis, -p.Rx, -p.Rz);
                var (tx, tz) = (p.Tx, p.Tz);
                var eckGiebel = 0;
                if (ecke)
                {
                    var querRechts = QuerwegAmEnde(p, a.Weg, wege, v) == links;
                    eckRahmen.Add((haeuser.Count, querRechts ? EckeGedreht(ox, oz, ex, ez, tx, tz, mb, true) : (ox, oz, ex, ez, tx, tz)));
                    if (Streuwert(p.Kennung + "|eckgiebel") % 2 == 0) eckGiebel = 1;
                    else
                    {
                        eckGiebel = 2;
                        (ox, oz, ex, ez, tx, tz) = EckeGedreht(ox, oz, ex, ez, tx, tz, mb, querRechts);
                    }
                }
                haeuser.Add(new Haus(ai, p, ox, oz, ex, ez, tx, tz, mb, eckGiebel, InWerkstattzone(p, werkstattzonen)));
            }
        }

        // 2. L-Eckhäuser (sie nehmen die Nachbarn auf)
        var weg = new bool[haeuser.Count];
        var ecken = new List<(int Ecke, FuellEckhaus Haus)>();
        foreach (var (k, f) in eckRahmen)
        {
            var eckwurf = los?.Eckhaus(haeuser[k].P.Kennung) ?? (Streuwert(haeuser[k].P.Kennung + "|eckl") >> 8) % 2 == 0;
            if (!eckwurf || haeuser[k].Werkstattzone) continue;
            var fo = f;
            (double U, double V) Lok(double x, double z) => ((x - fo.Ox) * fo.Ex + (z - fo.Oz) * fo.Ez, (x - fo.Ox) * fo.Tx + (z - fo.Oz) * fo.Tz);
            int n1 = -1, n2 = -1;
            double w1 = 0, w2 = 0, vor1 = 0, vor2 = 0;
            const double platz = HausTiefe; // die Ecke selbst: Parzelle 8 × 8 m
            for (var i = 0; i < haeuser.Count; i++)
            {
                if (i == k || weg[i] || haeuser[i].EckGiebel != 0) continue;
                var h = haeuser[i];
                double u0 = double.MaxValue, u1 = double.MinValue, v0 = double.MaxValue, v1 = double.MinValue;
                foreach (var ua in new[] { 0.0, h.Breite })
                    foreach (var tb in new[] { 0.0, HausTiefe })
                    {
                        var (u, w) = Lok(h.Ox + h.Ex * ua + h.Tx * tb, h.Oz + h.Ez * ua + h.Tz * tb);
                        u0 = Math.Min(u0, u); u1 = Math.Max(u1, u); v0 = Math.Min(v0, w); v1 = Math.Max(v1, w);
                    }
                // Die Fronten zweier Straßen liegen nicht ganz auf einer Linie: bis 2,5 m Abstand zur Ecke und 3 m Versatz nach vorn gelten noch als Nachbar
                if (u0 is >= platz - 0.1 and <= platz + 2.5 && v0 is >= -3.0 and <= 0.6 && v1 is >= 4 and <= 9.5 && u1 - u0 is >= 3.9 and <= 8.1) { n1 = i; w1 = u1; vor1 = Math.Min(0, v0); }
                else if (v0 is >= platz - 0.1 and <= platz + 2.5 && u0 is >= -3.0 and <= 0.6 && u1 is >= 4 and <= 9.5 && v1 - v0 is >= 3.9 and <= 8.1) { n2 = i; w2 = v1; vor2 = Math.Min(0, u0); }
            }
            if (w1 / EckMass is < 0.8 or > HoechsteStreckungLEcke || w2 / EckMass is < 0.8 or > HoechsteStreckungLEcke) continue;
            if (n1 < 0 || n2 < 0 || haeuser[n1].Werkstattzone || haeuser[n2].Werkstattzone) continue;
            // Der Rahmen schließt bündig mit den Fronten der beiden Nachbarreihen ab (nicht 1 bis 3 m dahinter): die Tür liegt sonst weiter als ein Vorplatz von der Straße
            // höchstens bis zur größten Streckung des Modells (HoechsteStreckungLEcke)
            (vor1, vor2) = (Math.Max(vor1, w2 - HoechsteStreckungLEcke * EckMass), Math.Max(vor2, w1 - HoechsteStreckungLEcke * EckMass));
            fo = (fo.Ox + fo.Ex * vor2 + fo.Tx * vor1, fo.Oz + fo.Ez * vor2 + fo.Tz * vor1, fo.Ex, fo.Ez, fo.Tx, fo.Tz);
            (w1, w2) = (w1 - vor2, w2 - vor1);
            // Der reservierte Rahmen schließt den Hof ein. Auch schmale Schnitte zwischen
            // zwei Rasterproben und der hintere Flügel einer früheren Ecke müssen frei bleiben.
            var rahmen = new Rechteck(fo.Ox, fo.Oz, fo.Ex, fo.Ez, fo.Tx, fo.Tz, w1, w2);
            var frei = true;
            for (var i = 0; i < haeuser.Count && frei; i++)
            {
                if (i == k || i == n1 || i == n2 || weg[i]) continue;
                var nachbar = haeuser[i].Rechteck;
                if (!rahmen.Ueberlappt(nachbar)) continue;
                // Schräger Anschluss: Der nächste Giebel beginnt teils vor dem Ende der
                // Nachbarparzelle. Nur den überstehenden Flügel bis zur Dachkante kürzen.
                var eckpunkte = nachbar.Ecken().Select(p => Lok(p.X, p.Z)).ToArray();
                var u = eckpunkte.Min(p => p.U);
                var t = eckpunkte.Min(p => p.V);
                // Höchstens die halbe frühere Rasterweite nachgeben. Ein größerer Schnitt
                // würde aus bisher bewohnten Plätzen neue Kulissen machen.
                var passtU = u >= Math.Max(0.8 * EckMass, w1 - 0.3);
                var passtT = t >= Math.Max(0.8 * EckMass, w2 - 0.3);
                if (!passtU && !passtT) frei = false;
                else if (!passtT || (passtU && rahmen.Breite - u <= rahmen.Tiefe - t))
                    rahmen = rahmen with { Breite = u };
                else rahmen = rahmen with { Tiefe = t };
            }
            if (!frei || ecken.Any(e => rahmen.Ueberlappt(e.Haus.Rechteck))) continue;
            var eckhaus = new FuellEckhaus(haeuser[k].P.Kennung, haeuser[n1].P.Kennung, haeuser[n2].P.Kennung,
                fo.Ox, fo.Oz, fo.Ex, fo.Ez, fo.Tx, fo.Tz, rahmen.Breite, rahmen.Tiefe);
            weg[n1] = weg[n2] = true;
            ecken.Add((k, eckhaus));
        }

        // 3. Füllhäuser je Abschnitt nach dem Streuwert (ohne die Nachbarn der L-Eckhäuser); Ecken sind keine
        var fuell = new bool[haeuser.Count];
        var paarTeil = new bool[haeuser.Count];
        var paare = new List<FuellPaar>();
        foreach (var (k, _) in ecken) fuell[k] = true;
        for (var i = 0; i < haeuser.Count; i++)
            if (weg[i]) fuell[i] = true;
        if (los is not null) Auslosen(haeuser, weg, fuell, paarTeil, paare, los, haeuser.Count - wohnplaetze);
        else for (var anfang = 0; anfang < haeuser.Count;)
        {
            var ende = anfang;
            var liste = new List<int>();
            while (ende < haeuser.Count && haeuser[ende].Abschnitt == haeuser[anfang].Abschnitt)
            {
                if (!weg[ende]) liste.Add(ende);
                ende++;
            }
            var gewollt = Bestimmen(liste.Select(i => Schluessel(haeuser[i].P.Kennung, 0)).ToList());
            for (var j = 0; j < liste.Count; j++)
                if (gewollt[j] && haeuser[liste[j]].EckGiebel == 0 && !haeuser[liste[j]].Werkstattzone) fuell[liste[j]] = true;
            // breite Füllhäuser: der nächste Nachbar eines gewählten Füllhauses auf Wurf dazu (jedes zweite mögliche Paar, F17 B) (Kante an Kante, zusammen 10 bis 14 m, Reihe bleibt im Maß)
            for (var i = anfang; i + 1 < ende; i++)
            {
                var n = i + 1;
                if (!fuell[i] || weg[i] || haeuser[i].EckGiebel != 0 || paarTeil[i]) continue;
                if (fuell[n] || weg[n] || haeuser[n].EckGiebel != 0 || haeuser[n].Werkstattzone) continue;
                var summe = haeuser[i].Breite + haeuser[n].Breite;
                if (summe < PaarMin - 1e-6 || summe > PaarMax + 1e-6 || !KanteAnKante(haeuser[i], haeuser[n])) continue;
                int vor = 0, nach = 0;
                for (var j = i; j >= anfang && fuell[j]; j--) vor++;
                for (var j = n + 1; j < ende && fuell[j]; j++) nach++;
                if (vor + 1 + nach > MaxReihe) continue;
                if ((Streuwert(Schluessel(haeuser[i].P.Kennung, 0) + "|fuellpaar") >> 8) % PaarNenner != 0) continue;
                fuell[n] = paarTeil[i] = paarTeil[n] = true;
                paare.Add(new FuellPaar(haeuser[i].P.Kennung, haeuser[n].P.Kennung));
            }
            anfang = ende;
        }
        var parzellen = new List<string>();
        for (var i = 0; i < haeuser.Count; i++)
            if (fuell[i]) parzellen.Add(haeuser[i].P.Kennung);
        return new Fuellhausplan(parzellen, ecken.OrderBy(e => e.Ecke).Select(e => e.Haus).ToList(), paare);
    }

    /// <summary>
    /// Mit Los: Füllhäuser in der Reihenfolge der Lose, bis <paramref name="ziel"/> Häuser welche sind – keine Ecke, nicht in einer Zone für Werkstätten, nie mehr
    /// als <see cref="MaxReihe"/> nebeneinander. Zwei Nachbarn werden auf Wurf ein breites Haus (Kante an Kante, zusammen 10 bis 14 m).
    /// </summary>
    private static void Auslosen(List<Haus> haeuser, bool[] weg, bool[] fuell, bool[] paarTeil, List<FuellPaar> paare, Zeilenlos los, int ziel)
    {
        bool Moeglich(int i) => !weg[i] && haeuser[i].EckGiebel == 0 && !haeuser[i].Werkstattzone;
        bool Nachbarn(int i, int j) => j >= 0 && j < haeuser.Count && haeuser[i].Abschnitt == haeuser[j].Abschnitt;
        var zahl = fuell.Count(f => f);
        foreach (var i in Enumerable.Range(0, haeuser.Count).Where(Moeglich).OrderBy(i => los.Fuellhaus(haeuser[i].P.Kennung)).ThenBy(i => i))
        {
            if (zahl >= ziel) break;
            var reihe = 1;
            for (var j = i - 1; Nachbarn(i, j) && fuell[j]; j--) reihe++;
            for (var j = i + 1; Nachbarn(i, j) && fuell[j]; j++) reihe++;
            if (reihe > MaxReihe) continue;
            fuell[i] = true;
            zahl++;
        }
        for (var i = 0; i + 1 < haeuser.Count; i++)
        {
            var n = i + 1;
            if (!Nachbarn(i, n) || !fuell[i] || !fuell[n] || !Moeglich(i) || !Moeglich(n) || paarTeil[i]) continue;
            var summe = haeuser[i].Breite + haeuser[n].Breite;
            if (summe < PaarMin - 1e-6 || summe > PaarMax + 1e-6 || !KanteAnKante(haeuser[i], haeuser[n]) || !los.Paar(haeuser[i].P.Kennung)) continue;
            paarTeil[i] = paarTeil[n] = true;
            paare.Add(new FuellPaar(haeuser[i].P.Kennung, haeuser[n].P.Kennung));
        }
    }

    /// <summary>Stehen zwei Häuser in einer Geraden Kante an Kante (gleiche Richtung, das Ende des einen am Ursprung des anderen) – wie <c>Zeilenbelegung.Zusammen</c>?</summary>
    private static bool KanteAnKante(Haus a, Haus b)
    {
        if (Math.Abs(a.Ex - b.Ex) > 1e-3 || Math.Abs(a.Ez - b.Ez) > 1e-3 || Math.Abs(a.Tx - b.Tx) > 1e-3 || Math.Abs(a.Tz - b.Tz) > 1e-3) return false;
        return (Math.Abs(a.Ox + a.Ex * a.Breite - b.Ox) < 0.05 && Math.Abs(a.Oz + a.Ez * a.Breite - b.Oz) < 0.05)
               || (Math.Abs(b.Ox + b.Ex * b.Breite - a.Ox) < 0.05 && Math.Abs(b.Oz + b.Ez * b.Breite - a.Oz) < 0.05);
    }

    /// <summary>
    /// Liegt der Querweg der Ecke am Ende der Parzelle (in Laufrichtung des Weges, sonst an ihrem Anfang)? 2 m hinter dem Ende bzw. vor dem Anfang
    /// in halber Tiefe liegt ein anderer Weg mit Front, ungefähr quer zur Front.
    /// </summary>
    public static bool QuerwegAmEnde(Parzelle p, string eigener, IReadOnlyList<Kartenweg> wege, Frontvorgaben v)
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

    /// <summary>Liegt die Parzelle (Mitte oder eine hintere Ecke) in einer Bauzone für Werkstätten?</summary>
    internal static bool InWerkstattzone(Parzelle p, IReadOnlyList<Bauzone> zonen)
    {
        if (zonen.Count == 0) return false;
        var (hx, hz) = (p.Ax + p.Tx * p.Tiefe, p.Az + p.Tz * p.Tiefe);
        foreach (var z in zonen)
            if (z.Enthaelt(p.X, p.Z) || z.Enthaelt(hx, hz) || z.Enthaelt(hx + p.Rx * p.Breite, hz + p.Rz * p.Breite)) return true;
        return false;
    }

    private static double AbstandZurStrecke(double px, double pz, double ax, double az, double bx, double bz)
    {
        var (dx, dz) = (bx - ax, bz - az);
        var l2 = dx * dx + dz * dz;
        var t = l2 < 1e-12 ? 0 : Math.Clamp(((px - ax) * dx + (pz - az) * dz) / l2, 0, 1);
        var (qx, qz) = (ax + dx * t - px, az + dz * t - pz);
        return Math.Sqrt(qx * qx + qz * qz);
    }
}
