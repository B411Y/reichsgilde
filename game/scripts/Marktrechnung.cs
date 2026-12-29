using Reichsgilde.Core;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Die Rechnungen des Marktfensters ohne Godot (MarktrechnungTests.cs): Reihenfolge der Waren, Marktlage, Platz auf dem Karren,
/// kurze Warnungen. Ob ein Handel erlaubt ist, entscheidet immer der Kern.
/// </summary>
public static class Marktrechnung
{
    /// <summary>Ab dieser Abweichung vom Grundpreis wird die Marktlage eingefärbt.</summary>
    public const double Spanne = 0.03;

    public static readonly string[] Gruppen = { "Rohstoffe", "Zwischenwaren", "Fertigwaren", "Sonstiges" };

    public static string Gruppe(WareDaten d) => d.Typ switch
    {
        "Rohstoff" => "Rohstoffe",
        "Zwischenprodukt" => "Zwischenwaren",
        "Fertigprodukt" or "Heilmittel" => "Fertigwaren",
        _ => "Sonstiges",
    };

    /// <summary>Wer stellt die Ware her? Beruf und niedrigste Stufe (Rohstoffe: der Umlandbetrieb) – auch zum Sortieren.</summary>
    public static (int Beruf, int Stufe, string Text) Herkunft(Wirtschaftsdaten d, string ware)
    {
        var berufe = d.Berufe.Keys.ToList();
        var art = d.Betriebsarten.Values
            .Where(a => a.Produkte.Contains(ware) || a.Rohstoffe.Contains(ware))
            .OrderBy(a => a.Stufe)
            .FirstOrDefault();
        if (art is null) return (berufe.Count, 0, "nur über Händler zu haben");
        var index = berufe.IndexOf(art.Beruf);
        return (index < 0 ? berufe.Count : index, art.Stufe,
            art.IstWerkstatt ? $"{art.Beruf}, ab Stufe {art.Stufe} ({art.Name})" : $"{art.Beruf}: {art.Name}");
    }

    /// <summary>Die Liste: nach Warengruppen, darin nach Beruf, Stufe und Grundpreis. Leere Gruppen fehlen.</summary>
    public static List<(string Gruppe, List<string> Waren)> Liste(Wirtschaftsdaten d) =>
        d.Waren.GroupBy(x => Gruppe(x.Value))
            .OrderBy(g => Array.IndexOf(Gruppen, g.Key))
            .Select(g => (g.Key, g.OrderBy(x => Herkunft(d, x.Key).Beruf).ThenBy(x => Herkunft(d, x.Key).Stufe).ThenBy(x => x.Value.Grundpreis).Select(x => x.Key).ToList()))
            .ToList();

    /// <summary>1 über, −1 unter, 0 nahe am Grundpreis (für die Farbe).</summary>
    public static int Richtung(double preis, double grundpreis)
    {
        var abweichung = preis / grundpreis - 1;
        return abweichung > Spanne ? 1 : abweichung < -Spanne ? -1 : 0;
    }

    /// <summary>„▲ +20 %“, „▼ −5 %“, „±0 %“.</summary>
    public static string Lage(double preis, double grundpreis)
    {
        var prozent = Math.Round((preis / grundpreis - 1) * 100, MidpointRounding.AwayFromZero);
        return prozent > 0 ? $"▲ +{Zahlenformat.Ganz(prozent)} %" : prozent < 0 ? $"▼ −{Zahlenformat.Ganz(-prozent)} %" : "±0 %";
    }

    /// <summary>Wie viele Stück dieser Ware noch auf den Karren passen (angebrochene und freie Ladeflächen).</summary>
    public static int Platz(Karren karren, string ware)
    {
        var uebrige = karren.Flaechen(karren.Ladung.Where(x => x.Key != ware));
        var frei = (long)(karren.Daten.Sorten - uebrige) * karren.Daten.KapazitaetJeSorte - karren.Ladung.GetValueOrDefault(ware);
        return (int)Math.Clamp(frei, 0, int.MaxValue);
    }

    /// <summary>Verkauft wird höchstens, was geladen ist.</summary>
    public static int Verkaufsmenge(Karren karren, string ware, int menge) => Math.Min(menge, karren.Ladung.GetValueOrDefault(ware));

    /// <summary>Größe des Fensters in Einheiten der Oberfläche.</summary>
    /// <param name="UeberLeisten">Es passt nicht zwischen Zeitleiste und untere Leiste und darf sie überdecken.</param>
    /// <param name="Eng">Kleine Bilder und schmale Spalten.</param>
    public readonly record struct Fassung(float Breite, float Hoehe, bool UeberLeisten, bool Eng, bool UeberKopf = false);

    /// <summary>
    /// Wie groß das Marktfenster wird. Zwischen den Leisten hat es höchstens die volle Größe; reicht der Platz dort nicht für die Mindesthöhe,
    /// bekommt es sie trotzdem (bis fast an die Bildränder) und liegt über den Leisten. Was dann noch nicht passt, rollt im Fenster.
    /// </summary>
    public static Fassung Groesse(float bildBreite, float bildHoehe, float leisten, float kopf, float maxBreite, float maxHoehe, float minHoehe,
        float rand, float randEng, float engUnterHoehe, float engUnterBreite)
    {
        var platz = bildHoehe - leisten;
        var ueber = platz < minHoehe;
        // Reicht es unter der Zeitleiste, bleibt diese frei und nur die untere Leiste wird überdeckt
        var unterKopf = bildHoehe - kopf - randEng;
        var ueberKopf = ueber && unterKopf < minHoehe;
        var hoehe = !ueber ? Math.Min(platz, maxHoehe) : ueberKopf ? Math.Min(minHoehe, bildHoehe - randEng) : Math.Min(unterKopf, maxHoehe);
        var eng = hoehe < engUnterHoehe || bildBreite < engUnterBreite;
        return new Fassung(Math.Min(maxBreite, bildBreite - (bildBreite < engUnterBreite ? randEng : rand)), hoehe, ueber, eng, ueberKopf);
    }

    /// <summary>Sind alle Ladeflächen bis oben beladen? Nur dann heißt es „Karren voll“.</summary>
    public static bool Voll(Karren karren) => karren.Ladung.Values.Sum() >= (long)karren.Daten.Sorten * karren.Daten.KapazitaetJeSorte;

    /// <summary>
    /// Der Hinweis zum gesperrten „Kaufen“, wenn der Knopf einen Platzgrund nennt: dieselben Worte, ausführlich. Null: der Grund des Kerns gilt
    /// (Markt zu, Geld).
    /// </summary>
    public static string? Platzgrund(string? warnung, Karren karren, string ware)
    {
        var flaechen = $"je Ladefläche eine Ware, {Zahlenformat.Ganz(karren.Daten.Sorten)} × {Zahlenformat.Ganz(karren.Daten.KapazitaetJeSorte)} Stück";
        return warnung switch
        {
            "Karren voll" => $"Karren voll: {karren.Name} ist bis oben beladen ({flaechen}).",
            "Andere Ware geladen" => $"Andere Ware geladen: Für „{ware}“ ist keine Ladefläche frei ({flaechen}).",
            _ when warnung?.StartsWith("Nur Platz für", StringComparison.Ordinal) == true => $"{warnung}: Mehr „{ware}“ fasst {karren.Name} nicht ({flaechen}).",
            _ => null,
        };
    }

    /// <summary>
    /// Was „Karren schicken“ bei voller Ware vorschlägt: eine volle hergestellte Ware (die gewählte, sonst die vollste) und ein Karren dieses Betriebs,
    /// der dort steht und noch Platz hat (ein leerer zuerst). Hat keiner mehr Platz, ein schon mit der Ware beladener, so wie er ist (Menge 0).
    /// Null mit <paramref name="grund"/>, wenn es nichts vorzuschlagen gibt.
    /// </summary>
    public static (int Nr, string Ware, int Menge)? Fracht(Stadtwirtschaft w, Konto konto, Betrieb b, string? gewaehlt, out string grund)
    {
        grund = "";
        var volle = b.Artdaten.Produkte.Where(x => b.ImLager(x) >= b.LagerKapazitaetJeWare).ToList();
        if (volle.Count == 0) { grund = "Keine hergestellte Ware ist voll."; return null; }
        var ware = gewaehlt is not null && volle.Contains(gewaehlt) ? gewaehlt : volle.OrderByDescending(b.ImLager).First();
        if (b.Karren.Count == 0) { grund = KeinKarren; return null; }
        var hier = KarrenHier(w, konto, b);
        if (hier.Count == 0) { grund = KeinFreierKarren; return null; }
        var passend = hier.Where(i => Platz(b.Karren[i], ware) > 0).OrderBy(i => b.Karren[i].Ladung.Count).ThenByDescending(i => Platz(b.Karren[i], ware)).ToList();
        if (passend.Count == 0)
        {
            var beladen = hier.Where(i => b.Karren[i].Ladung.GetValueOrDefault(ware) > 0).OrderByDescending(i => b.Karren[i].Ladung.GetValueOrDefault(ware)).ToList();
            if (beladen.Count > 0) return (beladen[0], ware, 0);
            grund = $"Auf die Karren hier passt keine Ware „{ware}“ mehr.";
            return null;
        }
        return (passend[0], ware, Math.Min(b.ImLager(ware), Platz(b.Karren[passend[0]], ware)));
    }

    /// <summary>
    /// „Karren schicken“ bei fehlender Zutat: ein Karren dieses Betriebs, der hier steht und noch Platz für die Zutat hat, möglichst leer (er fährt
    /// auch leer zum Markt und kauft dort ein). Null mit <paramref name="grund"/>, wenn keiner bereitsteht; <paramref name="ohnePlatz"/>: Karren
    /// stehen hier, aber auf keinen passt die Zutat – der Markt gäbe nichts her.
    /// </summary>
    public static int? FreierKarren(Stadtwirtschaft w, Konto konto, Betrieb b, string zutat, out string grund, out bool ohnePlatz)
    {
        (grund, ohnePlatz) = ("", false);
        if (b.Karren.Count == 0) { grund = KeinKarren; return null; }
        var hier = KarrenHier(w, konto, b);
        if (hier.Count == 0)
        {
            grund = b.Karren.Any(k => k.Zustand == KarrenZustand.AmMarkt) ? "Ein Karren steht schon am Markt." : KeinFreierKarren;
            return null;
        }
        var passend = hier.Where(i => Platz(b.Karren[i], zutat) > 0).ToList();
        if (passend.Count == 0)
        {
            (grund, ohnePlatz) = ($"Auf den Karren hier ist kein Platz für {zutat}.", true);
            return null;
        }
        return passend.OrderBy(i => b.Karren[i].Ladung.Count).ThenByDescending(i => Platz(b.Karren[i], zutat)).First();
    }

    /// <summary>
    /// Ein Karren des Hauses, der hier an <paramref name="b"/> steht, abladen darf und <paramref name="ware"/> geladen hat – zusammen mit dem Lager
    /// genug für ein Stück (<paramref name="noetig"/>). Auch ein Karren eines anderen eigenen Betriebs, der gerade hier hält; der mit der größten
    /// Ladung zuerst. Null: keiner.
    /// </summary>
    public static (Betrieb Heimat, int Nr)? KarrenMit(Stadtwirtschaft w, Konto konto, Betrieb b, string ware, int noetig)
    {
        (Betrieb Heimat, int Nr)? bester = null;
        var meiste = 0;
        foreach (var heimat in w.Betriebe.Where(x => x.Konto == konto))
            for (var i = 0; i < heimat.Karren.Count; i++)
            {
                var karren = heimat.Karren[i];
                var geladen = karren.Ladung.GetValueOrDefault(ware);
                if (geladen <= meiste || b.ImLager(ware) + geladen < noetig || karren.StandortVon(w) != b) continue;
                if (w.KarrenAbladenVerboten(konto, heimat, i) is not null) continue;
                (bester, meiste) = ((heimat, i), geladen);
            }
        return bester;
    }

    /// <summary>
    /// Die Zutaten, um die es beim „Abladen“ geht: was die Waren mit Arbeitern brauchen, selbst Hergestelltes nur, wenn die Warnung es nennt
    /// (<paramref name="genannt"/>) – sonst ginge eine für den Markt geladene Ladung ins Lager zurück.
    /// </summary>
    public static IReadOnlyList<KeyValuePair<string, int>> Abladezutaten(IReadOnlyList<string> arbeiterWaren,
        Func<string, IEnumerable<KeyValuePair<string, int>>> rezept, string genannt) =>
        arbeiterWaren.Distinct().SelectMany(rezept).Where(z => z.Key == genannt || !arbeiterWaren.Contains(z.Key)).ToList();

    /// <summary>Was „Abladen“ holt: alle Zutaten aus <paramref name="zutaten"/>, die <paramref name="b"/> fehlen und auf diesem Karren liegen.</summary>
    public static Dictionary<string, int> Abladeliste(Betrieb b, Karren karren, IEnumerable<KeyValuePair<string, int>> zutaten) =>
        zutaten.Where(z => b.ImLager(z.Key) < z.Value && karren.Ladung.GetValueOrDefault(z.Key) > 0)
            .Select(z => z.Key).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToDictionary(x => x, x => karren.Ladung[x]);

    /// <summary>
    /// Das Stück „Regale“, solange es zu kaufen ist (Knopf im Werkstatt- und im Lagerfenster, auch bei leerem Lager); Geldleihe und Wache zeigen
    /// ihre Stücke dort nur als Text.
    /// </summary>
    public static BaumStueck? RegaleZuKaufen(Stadtwirtschaft w, Betrieb b) =>
        w.Bank.IstBankbetrieb(b) || w.Wache.IstWachbetrieb(b) ? null
            : w.Werkstaetten.Baum(b).Stuecke.FirstOrDefault(e => e.Kennung == "Regale" && e.Zustand != Baumzustand.Gekauft);

    private const string KeinKarren = "Dieser Betrieb hat keinen Karren.";
    private const string KeinFreierKarren = "Kein freier Karren: Keiner dieses Betriebs steht hier bereit.";

    // Wer auf seine gebuchte Abfahrt wartet, hat schon eine Fahrt
    private static List<int> KarrenHier(Stadtwirtschaft w, Konto konto, Betrieb b) =>
        Enumerable.Range(0, b.Karren.Count)
            .Where(i => b.Karren[i].Zustand == KarrenZustand.AmBetrieb && b.Karren[i].StandortVon(w) == b && w.BuchungVon(b.Karren[i]) is null && w.KarrenBefehlVerboten(konto, b, i) is null)
            .ToList();

    /// <summary>Die Ladeflächen des Karrens nacheinander (Ware null: frei).</summary>
    public static List<(string? Ware, int Stueck)> Ladeflaechen(Karren karren)
    {
        var liste = new List<(string?, int)>();
        foreach (var (ware, stueck) in karren.Ladung.OrderBy(x => x.Key, StringComparer.Ordinal))
            for (var rest = stueck; rest > 0; rest -= karren.Daten.KapazitaetJeSorte)
                liste.Add((ware, Math.Min(rest, karren.Daten.KapazitaetJeSorte)));
        while (liste.Count < karren.Daten.Sorten) liste.Add((null, 0));
        return liste;
    }

    /// <summary>Die Steuer, die im Erlös nach Steuer schon abgezogen ist.</summary>
    public static double Steuer(double nachSteuer, double satz) => satz < 1 ? nachSteuer / (1 - satz) * satz : 0;

    /// <summary>
    /// Kurze Warnung am Knopf, null wenn keine passt. „Es fehlen …“ rechnet wie der Kern mit dem Geld in der Kasse.
    /// </summary>
    public static string? Warnung(bool marktZu, int marktVon, bool kaufen, int menge, int platz, double kosten, double geld, bool wirklichVoll = true)
    {
        if (marktZu) return $"Markt zu bis {marktVon} Uhr";
        if (!kaufen || menge <= 0) return null;
        // Je Ladefläche eine Ware: ohne Platz für diese Ware kann auf den angebrochenen Flächen der anderen noch Luft sein
        if (platz == 0) return wirklichVoll ? "Karren voll" : "Andere Ware geladen";
        if (menge > platz) return $"Nur Platz für {Zahlenformat.Ganz(platz)}";
        return kosten > geld ? $"Es fehlen {Zahlenformat.Ganz(Math.Ceiling(kosten - geld))}" : null;
    }
}
