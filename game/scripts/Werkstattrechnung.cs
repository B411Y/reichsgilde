using Reichsgilde.Core;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Rechnungen des Werkstattfensters (Produktion und Lager, <c>WerkstattTischAnzeige</c>) ohne Godot, damit die Tests sie nutzen
/// (WerkstattrechnungTests.cs): Raster und Maße der Kästen (im Code „Bank“), die Kacheln des Lagers und die eine Warnung der Kopfzeile.
/// </summary>
public static class Werkstattrechnung
{
    // ── Raster und Maße ─────────────────────────────────────────────────────

    /// <summary>Spalten der Kästen: bis drei Waren nebeneinander, bis sechs zu dritt, sonst zu viert.</summary>
    public static int Spalten(int waren) => waren <= 3 ? Math.Max(1, waren) : waren <= 6 ? 3 : 4;

    public static int Reihen(int waren) => Math.Max(1, (waren + Spalten(waren) - 1) / Spalten(waren));

    /// <summary>Platz für die Kästen: das Fenster ohne Steinrand, Kopfzeile, Lagerleiste und die zwei Lücken dazwischen.</summary>
    public static (float Breite, float Hoehe) Bankbereich(float fensterBreite, float fensterHoehe, float steinrand, float kopf, float leiste, float luecke) =>
        (fensterBreite - 2 * steinrand, fensterHoehe - 2 * steinrand - kopf - leiste - 2 * luecke);

    /// <summary>Höher wird kein Kasten samt Arbeiterreihe (bei nur einer Reihe steht er dann in der Mitte).</summary>
    public const float BankHoechstens = 300;

    /// <summary>Größe jeder Bank (Kasten samt Arbeiterreihe), wenn alle mit dem Abstand <paramref name="luecke"/> in den Bereich passen.</summary>
    public static (float Breite, float Hoehe) Bankgroesse(float breite, float hoehe, int waren, float luecke)
    {
        int spalten = Spalten(waren), reihen = Reihen(waren);
        return (MathF.Floor((breite - (spalten - 1) * luecke) / spalten), MathF.Floor((hoehe - (reihen - 1) * luecke) / reihen));
    }

    /// <summary>
    /// Maße eines Kastens in Einheiten der Oberfläche. <paramref name="Breit"/>: Zutaten als Spalte links neben dem Bild, Stern und Gewinn in der
    /// Kopfzeile (wie im gewählten Entwurf A); sonst steht der Name allein, Stern und Schloss neben dem Bild und die Zutaten darunter.
    /// </summary>
    public sealed record Bankmasse(bool Breit, int Rand, int Kopf, int Bild, int Zutat, int Balken, int Abstand, int Figur, bool MitName);

    /// <summary>Ab dieser Breite eines Kastens reicht es für die breite Aufteilung.</summary>
    public const float BreitAb = 250;

    /// <summary>Höhe der Zeile mit dem Namen unter dem Gesicht (Schrift 15; Zeilenhöhen der Alegreya: 15 → 22, 16 → 23, 18 → 26, 20 → 28).</summary>
    public const int NameHoehe = 22;

    /// <summary>Ein Arbeiter braucht mit Namen so viel Breite, ohne nur sein Gesicht samt Rahmen.</summary>
    public const int BreiteMitName = 92;

    /// <summary>Rahmen des Arbeiterknopfs um das Gesicht (Breite und Höhe).</summary>
    public const int FigurRand = 6;

    /// <summary>Abstand zwischen zwei Arbeitern.</summary>
    public const int FigurAbstand = 4;

    /// <summary>Spalt zwischen dem Kasten und den Arbeitern.</summary>
    public const int Spalt = 2;

    /// <summary>Höhe einer Zahlenzeile in der breiten bzw. schmalen Aufteilung (Schrift 20 bzw. 16).</summary>
    public const int ZahlHoehe = 28, ZahlHoeheEng = 23;

    private const int GesichtMin = 26, GesichtMitNameMin = 32, GesichtMax = 64;

    /// <summary>
    /// Die Maße für Kästen der Größe <paramref name="breite"/> × <paramref name="hoehe"/>; <paramref name="zutaten"/> ist die größte Zahl
    /// Zutaten einer Ware. <see cref="Bankmasse.Figur"/> und <see cref="Bankmasse.MitName"/> geben an, was die Höhe zulässt.
    /// </summary>
    public static Bankmasse Masse(float breite, float hoehe, int zutaten)
    {
        var breit = breite >= BreitAb;
        int rand, kopf, bild, zutat, balken, abstand;
        if (breit)
        {
            (rand, kopf, balken, abstand) = hoehe >= 200 ? (6, 32, 9, 3) : (5, 30, 6, 2);
            bild = hoehe >= 280 ? 120 : hoehe >= 250 ? 96 : hoehe >= 200 ? 72 : hoehe >= 170 ? 56 : 48;
            zutat = bild >= 120 ? 36 : bild >= 72 ? 30 : bild >= 56 ? 24 : 22;
        }
        else
        {
            var hoch = hoehe >= 200;
            (rand, kopf, balken, abstand) = hoch ? (6, 28, 8, 3) : (2, 23, 6, 1);
            bild = hoehe >= 280 ? 96 : hoch ? 72 : 46;
            zutat = hoch ? 26 : 20;
        }
        var rest = hoehe - Fest(breit, rand, kopf, bild, zutat, balken, abstand, zutaten) - Spalt;
        var mitName = rest - NameHoehe - FigurRand >= GesichtMitNameMin; // sonst nur das Gesicht, der Name steht im Tooltip
        var figur = (int)Math.Clamp(mitName ? rest - NameHoehe - FigurRand : rest - FigurRand, GesichtMin, GesichtMax);
        return new Bankmasse(breit, rand, kopf, bild, zutat, balken, abstand, figur, mitName);
    }

    /// <summary>
    /// Die Gesichter unter einem Kasten der Breite <paramref name="breite"/> mit <paramref name="anzahl"/> Arbeitern: mit Namen, wenn auch die
    /// Breite reicht, sonst nur das Gesicht, so groß es nebeneinander passt.
    /// </summary>
    public static (int Gesicht, bool MitName) Figuren(Bankmasse m, float breite, int anzahl)
    {
        var n = Math.Max(1, anzahl);
        var jeArbeiter = (breite - 2 * m.Rand - (n - 1) * FigurAbstand) / n;
        if (m.MitName && jeArbeiter >= BreiteMitName) return (m.Figur, true);
        var hoch = Reihenhoehe(m) - FigurRand;
        return ((int)Math.Clamp(Math.Min(hoch, jeArbeiter - FigurRand), GesichtMin, GesichtMax), false);
    }

    /// <summary>Höhe der Arbeiterreihe unter dem Kasten (überall gleich).</summary>
    public static int Reihenhoehe(Bankmasse m) => m.Figur + FigurRand + (m.MitName ? NameHoehe : 0);

    /// <summary>Spalten der Zutaten links neben dem Bild (breite Aufteilung): zwei, wenn eine Spalte höher als das Bild würde.</summary>
    public static int Zutatenspalten(int zutaten, int zutat, int bild) => zutaten * Math.Max(zutat, ZahlHoehe) > bild + 8 ? 2 : 1;

    /// <summary>Höhe aller Teile des Kastens samt Rand und Abständen.</summary>
    private static float Fest(bool breit, int rand, int kopf, int bild, int zutat, int balken, int abstand, int zutaten)
    {
        if (breit)
        {
            var zeilen = 0; // die höchste Zutatenspalte aller Waren
            for (var n = 1; n <= zutaten; n++)
            {
                var spalten = Zutatenspalten(n, zutat, bild);
                zeilen = Math.Max(zeilen, (n + spalten - 1) / spalten);
            }
            return 2 * rand + kopf + Math.Max(bild, zeilen * Math.Max(zutat, ZahlHoehe)) + balken + 3 * abstand;
        }
        var mitte = Math.Max(bild, 2 * ZahlHoeheEng); // Bestand über Gewinn neben dem Bild
        return 2 * rand + kopf + mitte + (zutaten > 0 ? Math.Max(zutat, ZahlHoeheEng) + abstand : 0) + balken + 3 * abstand;
    }

    /// <summary>
    /// So hoch muss die Bank sein, damit nichts aus dem Kasten ragt: wie gebaut (<see cref="Fest"/> zählt einen Abstand mehr als Reserve), der
    /// untere Rand darf dafür schrumpfen. Ist die Bank niedriger, etwa bei 1366×768 mit 200 %, wird die Lagerleiste flach (Bild neben der Zahl).
    /// </summary>
    public static float Bedarf(Bankmasse m, int zutaten) =>
        Fest(m.Breit, m.Rand, m.Kopf, m.Bild, m.Zutat, m.Balken, m.Abstand, zutaten) - (m.Breit || zutaten > 0 ? m.Abstand : 0) - m.Rand
        + Spalt + Reihenhoehe(m);

    // ── Lager ───────────────────────────────────────────────────────────────

    /// <summary>
    /// Die Kacheln des Lagers unter den Kästen: alle Zutaten dieser Werkstatt, die sie nicht selbst herstellt (die eigenen Waren stehen schon
    /// an ihrem Kasten), dann was sonst im Lager liegt (nach Namen).
    /// </summary>
    public static (List<string> Zutaten, List<string> Sonst) Lagerkacheln(IReadOnlyList<string> produkte, Func<string, IEnumerable<string>> rezept,
        IEnumerable<KeyValuePair<string, int>> lager)
    {
        var zutaten = produkte.SelectMany(rezept).Distinct().Where(z => !produkte.Contains(z)).ToList();
        var sonst = lager.Where(x => x.Value > 0 && !produkte.Contains(x.Key) && !zutaten.Contains(x.Key))
            .Select(x => x.Key).OrderBy(x => x, StringComparer.Ordinal).ToList();
        return (zutaten, sonst);
    }

    // ── Warnung ─────────────────────────────────────────────────────────────

    public enum Warnart
    {
        /// <summary>Es arbeitet niemand im Betrieb.</summary>
        Niemand,
        /// <summary>Umbau zur neuen Stufe: Die Arbeit ruht.</summary>
        Umbau,
        /// <summary>Reparatur nach einem Brand: Die Arbeit ruht.</summary>
        Reparatur,
        /// <summary>Die fehlende Zutat liegt auf einem Karren, der hier steht.</summary>
        AufKarren,
        /// <summary>Eine Zutat fehlt einer Ware, an der jemand arbeitet.</summary>
        Fehlt,
        /// <summary>Das Lager einer hergestellten Ware ist voll.</summary>
        Voll,
    }

    public sealed record Warnung(Warnart Art, string Ware = "", string Zutat = "", string Karren = "");

    /// <summary>
    /// Stand einer Ware für die Warnung: Arbeiter daran, fehlende Zutat (null: alle da) und der Karren hier, auf dem sie liegt (null: keiner),
    /// Lager voll, zurückgehalten.
    /// </summary>
    public sealed record Warenstand(string Ware, int Arbeiter, string? Fehlt, bool Voll, string? Karren = null, bool Zurueckgehalten = false);

    /// <summary>Warum die Werkstatt ganz ruht: Umbau vor Reparatur (wie im Kern), sonst null.</summary>
    public static Warnart? Ruht(int umbauMinuten, int reparaturMinuten) =>
        umbauMinuten > 0 ? Warnart.Umbau : reparaturMinuten > 0 ? Warnart.Reparatur : null;

    /// <summary>
    /// Die fehlende Zutat einer Ware für die Warnung: zuerst eine, die auf einem Karren hier liegt (<paramref name="karrenMit"/> nennt ihn), sonst
    /// die erste fehlende. Was jemand im Haus herstellt (<paramref name="imHaus"/>), fehlt erst, wenn die Arbeit daran wirklich steht
    /// (<paramref name="steht"/>) – sonst flackerte die Meldung zwischen zwei Stücken.
    /// </summary>
    public static (string? Zutat, string? Karren) Fehlend(IEnumerable<KeyValuePair<string, int>> zutaten, Func<string, int> lager,
        Func<string, bool> imHaus, bool steht, Func<string, int, string?> karrenMit)
    {
        var fehlen = zutaten.Where(z => lager(z.Key) < z.Value && (steht || !imHaus(z.Key))).ToList();
        foreach (var (zutat, menge) in fehlen)
            if (karrenMit(zutat, menge) is { } karren) return (zutat, karren);
        return (fehlen.Select(z => z.Key).FirstOrDefault(), null);
    }

    /// <summary>
    /// Die eine Warnung der Kopfzeile, die wichtigste zuerst: niemand da; Umbau oder Reparatur (<paramref name="ruht"/>); eine fehlende Zutat, die
    /// schon auf einem Karren hier liegt (sonst schickte „Karren schicken“ für eine andere Ware genau diesen Karren fort); dann Waren mit Arbeitern
    /// (Hauptware zuerst), erst volles Lager, dann fehlende Zutat; zuletzt eine volle Ware ohne Arbeiter. Fährt ein Verwalter die Karren, holt er volle Ware selbst – außer sie ist zurückgehalten; nur die meldet er als „Lager voll“.
    /// </summary>
    public static Warnung? Wichtigste(IReadOnlyList<Warenstand> waren, int arbeiter, string hauptware, bool faehrtSelbst, Warnart? ruht = null)
    {
        if (arbeiter == 0) return new Warnung(Warnart.Niemand);
        if (ruht is { } grund) return new Warnung(grund);
        var mitLeuten = waren.Where(x => x.Arbeiter > 0).OrderByDescending(x => x.Ware == hauptware).ToList();
        if (mitLeuten.FirstOrDefault(x => x is { Voll: false, Fehlt: not null, Karren: not null }) is { } nah)
            return new Warnung(Warnart.AufKarren, nah.Ware, nah.Fehlt!, nah.Karren!);
        foreach (var w in mitLeuten)
        {
            if (w.Voll && (faehrtSelbst || w.Zurueckgehalten)) return new Warnung(Warnart.Voll, w.Ware);
            if (w.Fehlt is { } zutat && !w.Voll) return new Warnung(Warnart.Fehlt, w.Ware, zutat);
        }
        return waren.FirstOrDefault(x => x.Voll && (faehrtSelbst || x.Zurueckgehalten)) is { } volle ? new Warnung(Warnart.Voll, volle.Ware) : null;
    }

    /// <summary>Der Karrenname nach „auf“ und „von“: „Großer Pferdekarren 1“ wird zu „Großem Pferdekarren 1“, die anderen bleiben.</summary>
    public static string KarrenNachAufUndVon(string karren) =>
        karren.StartsWith("Großer ", StringComparison.Ordinal) ? "Großem " + karren["Großer ".Length..] : karren;

    /// <summary>Stand des Fortschrittsbalkens: das angefangene Stück (der Kern behält es, auch wenn gerade niemand daran arbeitet), 0 bis 1.</summary>
    public static double Balkenstand(double fortschritt, double minutenJeStueck) =>
        minutenJeStueck > 0 ? Math.Clamp(fortschritt / minutenJeStueck, 0, 1) : 0;

    /// <summary>Der Hinweis am Gesicht eines Arbeiters; wird laufend nachgezogen (Laune und Tempo ändern sich).</summary>
    public static string FigurHinweis(ArbeiterZeile z) =>
        $"{(z.Name.Length > 0 ? z.Name : z.Arbeitskraft)}, {z.Arbeitskraft}\nArbeitet an: {z.Ware}\n"
        + $"Laune {Zahlenformat.Ganz(z.Laune)} · Tempo {Zahlenformat.Ganz(z.TempoFaktor * 100)} %" + (z.FaelltAusBis is null ? "" : "\nFällt aus");
}
