using System.Runtime.CompilerServices;
using Reichsgilde.Core.Kartenwerkstatt;

namespace Reichsgilde.Core.Bauen;

// ═════════════════════════════════════════════════════════════════════════════
//  Der Marktplatz mit Ringfahrbahn (Baustein „markt_ring“, höchstens einer je Karte; HM-1 vom 25.12.2026)
//
//  Pferdekarren und große Wagen fahren im Uhrzeigersinn eine Einbahnrunde um die Stände und halten in vier langen Halten. Handkarren kommen
//  nie auf den Platz: Je Straße gibt es für sie einen Stellplatz vor der Platzkante, vorwärts hinein, ein Stück zurück und vorwärts hinaus,
//  immer auf derselben Straße. Hier stehen nur die Bahnen (Punkte und Längen), gerechnet aus den Kartenfeldern (Marktanschluss) und nie
//  gespeichert. Wer wann fahren darf, entscheiden die Marktbuchungen.
//
//  Wörter: Zugpunkt = der Punkt, den die Bahn führt (beim Handkarren der Mann an der Deichsel); Radachse = 2,635 m dahinter; Platzkante = Rand
//  des Pflasters; enge Straße = die letzten T Meter der Zufahrt vor der Kante; Rangierbereich = die letzten R Meter davon.
//
//  Gerechnet wird je Straße in (Tiefe vor der Platzkante, Meter rechts der Platzmitte in Fahrtrichtung zum Platz). So gelten für alle vier Seiten und
//  alle vier Drehungen dieselben Formeln. Winkel nur über DetMathe (Gleichheit Linux/Windows).
// ═════════════════════════════════════════════════════════════════════════════

/// <summary>Was für ein Karren am Marktplatz mit Ringfahrbahn fährt.</summary>
public enum Karrenklasse { Handkarren, Pferdekarren, GrosserWagen }

/// <summary>Maße eines Karrens auf den Bahnen (Meter): ganze Länge, wie viel davon vor dem Zugpunkt liegt, Breite im Ring, Abstand der Spur zur Straßenmitte.</summary>
public readonly record struct Karrenmasse(double Laenge, double Vorn, double Breite, double Spur)
{
    /// <summary>Die Klasse eines Karrentyps der Wirtschaftsdaten.</summary>
    public static Karrenklasse Klasse(string karrenTyp) =>
        karrenTyp == "Handkarren" ? Karrenklasse.Handkarren : karrenTyp == "Pferdekarren" ? Karrenklasse.Pferdekarren : Karrenklasse.GrosserWagen;

    /// <summary>Der Karrentyp der Wirtschaftsdaten zu einer Klasse.</summary>
    internal static string Typ(Karrenklasse k) => k switch
    {
        Karrenklasse.Handkarren => "Handkarren",
        Karrenklasse.Pferdekarren => "Pferdekarren",
        _ => "Großer Pferdekarren",
    };

    public static Karrenmasse Von(Karrenklasse k) => k switch
    {
        Karrenklasse.Handkarren => new(3.815, 0.30, 1.60, 0.90),
        Karrenklasse.Pferdekarren => new(6.50, 0.81, 2.20, 1.20),
        _ => new(8.495, 0.81, 2.40, 1.30),
    };
}

/// <summary>Ein Punkt einer gerechneten Bahn: der Zugpunkt, sein Blick (0 Norden, 90 Osten), die Meter seit ihrem Anfang.</summary>
public readonly record struct Ringpunkt(double X, double Z, double Blick, double Meter, bool Rueckwaerts);

/// <summary>Eine gerechnete Bahn des Zugpunkts.</summary>
public sealed class Ringbahn
{
    public IReadOnlyList<Ringpunkt> Punkte { get; }
    public double Laenge => Punkte.Count == 0 ? 0 : Punkte[^1].Meter;

    internal Ringbahn(IReadOnlyList<Ringpunkt> punkte) => Punkte = punkte;

    /// <summary>Der Ort nach so vielen Metern (auf der Bahn gemessen, an den Enden begrenzt).</summary>
    public Ringpunkt Bei(double meter)
    {
        var p = Punkte;
        if (meter <= 0) return p[0];
        if (meter >= Laenge) return p[^1];
        int a = 0, b = p.Count - 1;
        while (b - a > 1)
        {
            var m = (a + b) / 2;
            if (p[m].Meter <= meter) a = m;
            else b = m;
        }
        var d = p[b].Meter - p[a].Meter;
        var t = d > 0 ? (meter - p[a].Meter) / d : 0;
        return new Ringpunkt(p[a].X + (p[b].X - p[a].X) * t, p[a].Z + (p[b].Z - p[a].Z) * t, p[a].Blick + Winkel(p[b].Blick - p[a].Blick) * t, meter, p[b].Rueckwaerts);
    }

    /// <summary>Ein Winkel zwischen −180 und 180 Grad.</summary>
    internal static double Winkel(double w)
    {
        w %= 360;
        return w > 180 ? w - 360 : w <= -180 ? w + 360 : w;
    }
}

/// <summary>
/// Eine Bewegung eines Pferdewagens auf dem Platz. <see cref="Punkte"/> alle 0,25 m, von der Platzkante bis zum Halt, vom Halt bis zur Kante oder von Kante zu
/// Kante; <see cref="Laenge"/> ist ihre Länge. <see cref="Ganz"/> ist dieselbe Bahn samt den engen Straßen davor und dahinter.
/// </summary>
/// <param name="Von">Anschluss, über den er kommt (−1: er steht am Halt).</param>
/// <param name="Halt">0 bis 3, −1 bei einer Durchfahrt.</param>
/// <param name="Nach">Anschluss, über den er fährt (−1: er hält).</param>
/// <param name="KanteHinein">Meter auf <see cref="Ganz"/>, bei denen er die Platzkante hinein erreicht (0 ab dem Halt).</param>
/// <param name="KanteHinaus">Dasselbe hinaus (am Ende, wenn er hält).</param>
public sealed record Ringbewegung(Karrenklasse Art, int Von, int Halt, int Nach, IReadOnlyList<Ringpunkt> Punkte, double Laenge, Ringbahn Ganz, double KanteHinein, double KanteHinaus);

/// <summary>Eine Bahn eines Handkarrens zum oder vom Stellplatz.</summary>
/// <param name="Bahn">Der Zugpunkt, Meter ab ihrem Anfang.</param>
/// <param name="Tiefe">Meter vor der Platzkante, an denen er in die enge Straße kommt oder sie verlässt („kommt dazu“).</param>
/// <param name="ImRangierbereich">Hinein die Meter ab dem Rangierbereich, hinaus die Meter bis dorthin.</param>
public sealed record Stellplatzbahn(Ringbahn Bahn, double Tiefe, double ImRangierbereich)
{
    public double Laenge => Bahn.Laenge;
}

/// <summary>Bahnen eines Hofs an der engen Straße zum Stellplatz und zurück (Handkarren).</summary>
public sealed record Hofbahnen(Kartenort Hof, Stellplatzbahn Hinein, Stellplatzbahn Hinaus);

/// <summary>Bahnen aus der Seitenstraße einer engen Straße. <paramref name="Achse"/> ist die Mitte der Seitenstraße am Rand der engen Straße.</summary>
public sealed record Seitenbahnen(string Weg, Kartenort Achse, Stellplatzbahn Hinein, Stellplatzbahn Hinaus);

/// <summary>Der Stellplatz der Handkarren an einem Anschluss mit fertigen Bahnen.</summary>
public sealed record Stellplatz(int Anschluss, Kartenort Punkt, double Blick, double Rangierbereich, IReadOnlyList<Kartenort> Bucht,
    Stellplatzbahn Hinein, Stellplatzbahn Hinaus, IReadOnlyList<Hofbahnen> Hoefe, Seitenbahnen? Seitenstrasse);

/// <summary>Der Marktplatz mit Ringfahrbahn einer Karte: Anschlüsse, Stellplätze und Bahnen (siehe Kopf der Datei).</summary>
public sealed partial class Marktring
{
    /// <summary>Halbe Ringfahrbahn quer (Ost, West) und längs (Nord, Süd) ab der Platzmitte, Vorlage 1.</summary>
    internal const double RingQuer = 15.75, RingLaengs = 16;

    /// <summary>Radius der Ringecken und der Bögen vom und zum Ring.</summary>
    internal const double Kurve = 9.25;

    /// <summary>So weit liegt die Radachse eines Handkarrens hinter dem Zugpunkt.</summary>
    public const double Deichsel = 2.635;

    /// <summary>Tiefe der engen Straße, wenn die Karte nichts sagt.</summary>
    public const double StandardTiefe = 16;

    /// <summary>So genau muss ein Hofpunkt zu seinem Eintrag passen.</summary>
    public const double Hofspielraum = 0.05;

    /// <summary>Zahl der langen Halte; ab dieser Nummer zählen die Stellplätze je Anschluss.</summary>
    public const int LangeHalte = 4;

    private const double Schritt = 0.05, Raster = 0.25;

    /// <summary>Die Halte 0 bis 3 quer zur Platzmitte (Vorlage 1): rechts südwärts, links nordwärts.</summary>
    internal static readonly double[] HaltQuer = { 8.65, 12.20, -8.65, -12.20 };

    private static readonly ConditionalWeakTable<Kartengebaeude, Marktring> Gemerkt = new();

    public Kartengebaeude Platz { get; }
    public IReadOnlyList<Marktanschluss> Anschluesse { get; }

    /// <summary>Halbe Größe des Pflasters der Vorlage (quer, längs).</summary>
    internal double HalbQuer { get; }
    internal double HalbLaengs { get; }

    private readonly Seite[] _seiten;
    private readonly Stellplatz[] _stellplaetze;
    private readonly Dictionary<(Karrenklasse, int, int, int), Ringbewegung> _bewegungen = new();
    private readonly object _sperre = new();

    /// <summary>Der Platz der Karte – oder null ohne <c>markt_ring</c>. Einmal je Kartengebäude gerechnet.</summary>
    public static Marktring? Fuer(Stadtkarte? karte)
    {
        if (karte is null) return null;
        foreach (var g in karte.Gebaeude)
            if (g.Katalog == Stadtkarte.MarktringKatalog && g.Anschluesse is { Count: > 0 })
                return Gemerkt.TryGetValue(g, out var bekannt) ? bekannt : Gemerkt.GetValue(g, _ => new Marktring(karte, g));
        return null;
    }

    private Marktring(Stadtkarte karte, Kartengebaeude platz)
    {
        Platz = platz;
        Anschluesse = platz.Anschluesse!;
        if (Unvollstaendig(Anschluesse) is { Count: > 0 } fehlt) throw new KartenFehler(fehlt.Select(f => $"Marktplatz {platz.Kennung}: {f.Text}").ToList());
        var groesse = platz.Baustein?.Groesse is { Length: 2 } g ? g : new double[] { 36, 38 };
        (HalbQuer, HalbLaengs) = (groesse[0] / 2, groesse[1] / 2);
        _seiten = Anschluesse.Select(a => new Seite(this, karte, a)).ToArray();
        _stellplaetze = _seiten.Select((s, i) => StellplatzRechnen(s, i)).ToArray();
    }

    /// <summary>Tiefe der engen Straße T eines Anschlusses.</summary>
    public double Tiefe(int anschluss) => _seiten[anschluss].Tiefe;

    /// <summary>Tiefe des Rangierbereichs R eines Anschlusses.</summary>
    public double Rangierbereich(int anschluss) => _stellplaetze[anschluss].Rangierbereich;

    /// <summary>Der Stellplatz eines Anschlusses (Nummer in der Reihenfolge der Karte).</summary>
    public Stellplatz Stellplatz(int anschluss) => _stellplaetze[anschluss];

    /// <summary>Meter vor der Platzkante und Meter rechts der Platzmitte (in Fahrtrichtung zum Platz) eines Punkts an diesem Anschluss.</summary>
    internal (double Tiefe, double Rechts) InStrasse(int anschluss, double x, double z) => _seiten[anschluss].Hinein(x, z);

    /// <summary>Die Achse der Straße weit draußen (Meter rechts der Platzmitte).</summary>
    internal double Strassenachse(int anschluss) => _seiten[anschluss].Grundachse;

    /// <summary>Wo die Straßenmitte die Platzkante trifft.</summary>
    internal Kartenort Kantenpunkt(int anschluss) => _seiten[anschluss].Welt(0, _seiten[anschluss].Grundachse);

    /// <summary>Der Punkt der Straßenmitte so viele Meter vor der Platzkante.</summary>
    internal Kartenort Strassenpunkt(int anschluss, double tiefe) => _seiten[anschluss].Welt(tiefe, _seiten[anschluss].Grundachse);

    /// <summary>
    /// Die Bewegung eines Pferdewagens: von einem Anschluss zu einem Halt (nach = −1), vom Halt zu einem Anschluss (von = −1) oder ohne Halt (halt = −1)
    /// von Anschluss zu Anschluss.
    /// </summary>
    public Ringbewegung Bewegung(Karrenklasse art, int von, int halt, int nach)
    {
        if (art == Karrenklasse.Handkarren) throw new ArgumentException("Handkarren fahren nie über den Platz.", nameof(art));
        lock (_sperre)
        {
            var schluessel = (art, von, halt, nach);
            if (!_bewegungen.TryGetValue(schluessel, out var b)) _bewegungen[schluessel] = b = Rechnen(art, von, halt, nach, null, null);
            return b;
        }
    }

    /// <summary>
    /// Wie <see cref="Bewegung"/>, aber hinein ab bzw. hinaus bis zu einem Hofpunkt an der engen Straße: ein Bogen mit Radius 9,25 vom Hof auf die gerade
    /// Spur vor dem Platz. <see cref="Ringbewegung.Ganz"/> beginnt bzw. endet dann am Bogen.
    /// </summary>
    public Ringbewegung Hofbewegung(Karrenklasse art, int von, int halt, int nach, Kartenort? hofVon, Kartenort? hofNach) =>
        Rechnen(art, von, halt, nach, hofVon, hofNach);

    private Ringbewegung Rechnen(Karrenklasse art, int von, int halt, int nach, Kartenort? hofVon, Kartenort? hofNach)
    {
        var m = Karrenmasse.Von(art);
        var vorn = m.Laenge / 2 - m.Vorn;
        Zug zug;
        if (von >= 0)
        {
            zug = _seiten[von].HineinFahren(m.Spur, hofVon);
        }
        else
        {
            var rechts = halt < 2;
            zug = new Zug(HaltQuer[halt], rechts ? vorn : -vorn, rechts ? 180 : 0);
            Ecke(zug, RingQuer);
        }
        if (nach < 0)
        {
            var blick = halt < 2 ? 180 : 0;
            EckenBis(zug, () => (zug.Kurs + 90) % 360 == blick, von, nach);
            var quer = HaltQuer[halt];
            Ecke(zug, Math.Abs(quer));
            zug.Bis(quer, blick == 180 ? vorn : -vorn);
        }
        else
        {
            var ziel = _seiten[nach];
            EckenBis(zug, () => ziel.Passt(zug), von, nach);
            ziel.HinausFahren(zug, m.Spur, hofNach);
        }
        var bahn = InWelt(zug);
        var hinein = von < 0 ? 0 : Kante(bahn, _seiten[von], erste: true);
        var hinaus = nach < 0 ? bahn.Laenge : Kante(bahn, _seiten[nach], erste: false);
        var punkte = new List<Ringpunkt>();
        var laenge = hinaus - hinein;
        for (var i = 0; i * Raster < laenge; i++) punkte.Add(bahn.Bei(hinein + i * Raster) with { Meter = i * Raster });
        punkte.Add(bahn.Bei(hinaus) with { Meter = laenge });
        return new Ringbewegung(art, von, halt, nach, punkte, laenge, bahn, hinein, hinaus);
    }

    /// <summary>
    /// Fährt um den Ring, bis er passt – höchstens eine ganze Runde und die Ecke, an der sie begann. Danach wiederholt sich jede Stelle: Was er bis dahin nicht
    /// erreicht hat, erreicht er nie (eine Ausfahrt neben der Geraden, siehe <see cref="Seite.Ringfehler"/>).
    /// </summary>
    /// <exception cref="KartenFehler">Wenn er dort nie vorbeikommt.</exception>
    private void EckenBis(Zug zug, Func<bool> passt, int von, int nach)
    {
        for (var ecken = 0; !passt(); ecken++)
        {
            if (ecken >= 5)
                throw new KartenFehler(new[] { $"Marktplatz {Platz.Kennung}: Die Ausfahrt zur Straße „{Anschluesse[nach >= 0 ? nach : von].Weg}“ liegt nicht auf dem Ring, die Wagen kommen dort nie vorbei." });
            Ecke(zug, RingQuer);
        }
    }

    /// <summary>Fährt gerade bis zur nächsten Ringecke und rechts herum; <paramref name="quer"/>: Abstand der senkrechten Geraden, auf die er kommt oder auf der er fährt.</summary>
    private static void Ecke(Zug zug, double quer)
    {
        switch (zug.Kurs)
        {
            case 180: zug.Bis(zug.X, RingLaengs - Kurve); break;
            case 270: zug.Bis(-quer + Kurve, zug.Z); break;
            case 0: zug.Bis(zug.X, -RingLaengs + Kurve); break;
            default: zug.Bis(quer - Kurve, zug.Z); break;
        }
        zug.Bogen(90, Kurve);
    }

    private Ringbahn InWelt(Zug zug)
    {
        var liste = new List<Ringpunkt>(zug.Punkte.Count);
        foreach (var p in zug.Punkte)
        {
            var w = Welt(p.X, p.Z);
            liste.Add(new Ringpunkt(w.X, w.Z, p.Blick - Platz.Drehung, p.Meter, p.Rueckwaerts));
        }
        return new Ringbahn(liste);
    }

    /// <summary>Vom ungedrehten Platz (Ursprung in der Mitte) in die Karte.</summary>
    internal Kartenort Welt(double x, double z)
    {
        var (s, c) = Viertel(Platz.Drehung);
        return new Kartenort(Platz.Punkt[0] + x * c + z * s, Platz.Punkt[1] - x * s + z * c);
    }

    /// <summary>Umkehrung von <see cref="Welt"/>.</summary>
    internal (double X, double Z) Lokal(double x, double z)
    {
        var (s, c) = Viertel(Platz.Drehung);
        var (dx, dz) = (x - Platz.Punkt[0], z - Platz.Punkt[1]);
        return (dx * c - dz * s, dx * s + dz * c);
    }

    /// <summary>Sinus und Kosinus einer Vierteldrehung, genau.</summary>
    internal static (int Sin, int Cos) Viertel(double grad) => ((int)Math.Round(grad / 90) % 4 + 4) switch
    {
        5 or 1 => (1, 0),
        6 or 2 => (0, -1),
        7 or 3 => (-1, 0),
        _ => (0, 1),
    };

    /// <summary>Meter auf der Bahn, bei denen sie die Tiefe <paramref name="tiefe"/> kreuzt (die erste bzw. letzte Stelle).</summary>
    private static double Kante(Ringbahn bahn, Seite seite, bool erste) => MeterBei(bahn, seite, 0, erste);

    private static double MeterBei(Ringbahn bahn, Seite seite, double tiefe, bool erste)
    {
        var p = bahn.Punkte;
        double Tief(int i) => seite.Hinein(p[i].X, p[i].Z).Tiefe - tiefe;
        double Genau(int i, double a, double b) => p[i].Meter + (a == b ? 0 : a / (a - b)) * (p[i + 1].Meter - p[i].Meter);
        if (erste)
        {
            var a = Tief(0);
            if (a <= 1e-6) return 0;
            for (var i = 0; i + 1 < p.Count; i++)
            {
                var b = Tief(i + 1);
                if (b <= 1e-9) return Genau(i, a, b);
                a = b;
            }
            return bahn.Laenge;
        }
        var e = Tief(p.Count - 1);
        if (e <= 1e-6) return bahn.Laenge;
        for (var i = p.Count - 2; i >= 0; i--)
        {
            var a = Tief(i);
            if (a <= 1e-9) return Genau(i, a, e);
            e = a;
        }
        return 0;
    }

    /// <summary>So viele Meter vor der Platzkante ist die Bahn eines Pferdewagens aus bzw. in die Seitenstraße dieses Anschlusses fest (null: ab der Seitenstraße).</summary>
    internal double? FestAusSeitenstrasse(int anschluss, bool hinein) =>
        Anschluesse[anschluss].Stellplatz?.Einmuendung?.PferdewagenFest is { Length: 2 } f ? f[hinein ? 0 : 1] : null;

    /// <summary>Meter auf <paramref name="bahn"/> hinein (vom Anfang) bzw. hinaus bis zur Tiefe vor der Platzkante des Anschlusses.</summary>
    internal double MeterInTiefe(Ringbahn bahn, int anschluss, double tiefe, bool hinein) => MeterBei(bahn, _seiten[anschluss], tiefe, hinein);
}
