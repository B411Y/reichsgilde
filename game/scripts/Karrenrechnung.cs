using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Die Rechnungen des Karrenfensters ohne Godot (KarrenrechnungTests.cs): Gruppen nach Standort, Ladeflächen, Balkenwert und wie viel
/// beim Ziehen passt. Ob etwas erlaubt ist, entscheidet immer der Kern; Preise kommen nur aus dem Kern.
/// </summary>
public static class Karrenrechnung
{
    /// <summary>Ein Karren des Hauses mit Heimatbetrieb und Nummer dort – so adressieren ihn die Befehle.</summary>
    public sealed record Eintrag(Betrieb Heimat, int Nr, Karren Karren)
    {
        public string Schluessel => $"{Heimat.Name}#{Nr}";
    }

    public sealed record Gruppe(string Titel, IReadOnlyList<Eintrag> Karren);

    public const string Unterwegs = "Unterwegs";

    public static List<Eintrag> Meine(Stadtwirtschaft w, Konto konto) =>
        w.Betriebe.Where(b => b.Konto == konto).SelectMany(b => b.Karren.Select((k, i) => new Eintrag(b, i, k))).ToList();

    /// <summary>Überschrift der Gruppe, in der dieser Karren steht: der Betrieb, „Am Markt“ (bzw. „Am Hafen“) oder „Unterwegs“.</summary>
    public static string Ort(Stadtwirtschaft w, Eintrag e) =>
        e.Karren.Unterwegs ? Unterwegs
        : e.Karren.Zustand == KarrenZustand.AmMarkt ? $"Am {e.Karren.Handelsort}"
        : (e.Karren.StandortVon(w) ?? e.Heimat).Name;

    /// <summary>
    /// Alle Karren des Hauses nach Standort: erst die eigenen Betriebe (<paramref name="hier"/> zuerst, sonst nach Namen), dann Markt, Hafen und
    /// zuletzt die fahrenden. Jeder Karren steht in genau einer Gruppe; leere Gruppen fehlen.
    /// </summary>
    public static List<Gruppe> Gruppen(Stadtwirtschaft w, Konto konto, Betrieb? hier)
    {
        int Rang(Eintrag e) => e.Karren.Unterwegs ? 3 : e.Karren.Zustand == KarrenZustand.AmMarkt ? (e.Karren.ZielHafen ? 2 : 1) : 0;
        return Meine(w, konto)
            .GroupBy(e => (Rang: Rang(e), Titel: Ort(w, e)))
            .OrderBy(g => g.Key.Rang)
            .ThenBy(g => hier is not null && g.Key.Rang == 0 && g.Key.Titel == hier.Name ? 0 : 1)
            .ThenBy(g => g.Key.Titel, StringComparer.Ordinal)
            .Select(g => new Gruppe(g.Key.Titel, g.OrderBy(e => e.Heimat.Name, StringComparer.Ordinal).ThenBy(e => e.Nr).ToList()))
            .ToList();
    }

    /// <summary>
    /// Die Ladeflächen eines Karrens (je eine Ware, Ware nach Namen, eine große Ladung füllt mehrere); freie Flächen haben Ware null.
    /// </summary>
    public static List<(string? Ware, int Menge)> Flaechen(Karren karren)
    {
        var liste = new List<(string?, int)>();
        foreach (var (ware, stueck) in karren.Ladung.OrderBy(x => x.Key, StringComparer.Ordinal))
            for (var rest = stueck; rest > 0; rest -= karren.Daten.KapazitaetJeSorte)
                liste.Add((ware, Math.Min(rest, karren.Daten.KapazitaetJeSorte)));
        while (liste.Count < karren.Daten.Sorten) liste.Add((null, 0));
        return liste;
    }

    /// <summary>Der Balken neben einem Warenplatz: Anteil von unten (0 bis 1) und ob er rot ist (voll oder mehr).</summary>
    public static (float Anteil, bool Voll) Balken(int menge, int hoechst) =>
        hoechst <= 0 ? (1f, menge > 0) : (Math.Clamp(menge / (float)hoechst, 0f, 1f), menge >= hoechst);

    /// <summary>Vom Lager auf den Karren: so viel, wie im Lager liegt und auf den Karren passt.</summary>
    public static int Lademenge(Betrieb lager, Karren karren, string ware) =>
        Math.Max(0, Math.Min(lager.ImLager(ware), Marktrechnung.Platz(karren, ware)));

    /// <summary>Freier Platz für diese Ware im Lager (kein Stück mehr, wenn es voll oder übervoll ist).</summary>
    public static int Lagerplatz(Betrieb lager, string ware) => Math.Max(0, lager.LagerKapazitaetJeWare - lager.ImLager(ware));

    /// <summary>„Alles abladen“: je Ware so viel, wie ins Lager passt; der Rest bleibt auf dem Karren.</summary>
    public static Dictionary<string, int> Abladbar(Betrieb lager, Karren karren) =>
        karren.Ladung.OrderBy(x => x.Key, StringComparer.Ordinal).Select(x => (x.Key, Menge: Math.Min(x.Value, Lagerplatz(lager, x.Key))))
            .Where(x => x.Menge > 0).ToDictionary(x => x.Key, x => x.Menge);

    /// <summary>Was von der Ladung keinen Platz im Lager hat (leer: alles passt). Solange etwas übrig bliebe, ist der Verkauf des Karrens gesperrt.</summary>
    public static List<(string Ware, int Menge)> OhnePlatz(Betrieb lager, Karren karren) =>
        karren.Ladung.OrderBy(x => x.Key, StringComparer.Ordinal).Select(x => (x.Key, x.Value - Lagerplatz(lager, x.Key))).Where(x => x.Item2 > 0).ToList();

    /// <summary>
    /// Diese Karren mit ihren Nummern von JETZT: Auswahl, Häkchen und Fragen hängen am Karren selbst, die Nummer (sie verschiebt sich beim
    /// Verkauf) wird erst beim Senden bestimmt. Verkaufte fehlen.
    /// </summary>
    public static List<Eintrag> Von(Stadtwirtschaft w, Konto konto, IReadOnlyCollection<Karren> karren) =>
        Meine(w, konto).Where(e => karren.Contains(e.Karren)).ToList();

    /// <summary>
    /// Vom Karren ins Lager: höchstens <paramref name="gewaehlt"/> (die angefasste Ladefläche) und nicht mehr, als ins Lager passt
    /// (Entscheidung des Nutzers 26.12.: der Rest bleibt auf dem Karren).
    /// </summary>
    public static int Abladmenge(Betrieb lager, Karren karren, string ware, int gewaehlt) =>
        Math.Max(0, Math.Min(Math.Min(gewaehlt, karren.Ladung.GetValueOrDefault(ware)), Lagerplatz(lager, ware)));
}
