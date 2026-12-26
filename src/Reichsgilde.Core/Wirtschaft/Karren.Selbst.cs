using Reichsgilde.Core.Zeit;

namespace Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Karren selbst fahren (Nutzer 23.11.2026, wie in der „Gilde 1“): die Handgriffe, die der Spieler über Befehle auslöst. Geprüft hat vorher die
/// Stadtwirtschaft (<c>Stadtwirtschaft.Karrenfahrt.cs</c>: Besitzer, Zustand, Lager, Ladeflächen, Geld, Marktzeit); hier wird nur ausgeführt.
/// </summary>
public sealed partial class Karren
{
    /// <summary>Wie viele Ladeflächen diese Mengen brauchen (je Fläche eine Ware, höchstens <see cref="KarrenDaten.KapazitaetJeSorte"/> Stück).</summary>
    public int Flaechen(IEnumerable<KeyValuePair<string, int>> mengen) =>
        (int)Math.Min(int.MaxValue, mengen.Where(x => x.Value > 0).Sum(x => (x.Value - 1L) / Daten.KapazitaetJeSorte + 1)); // long: kein Überlauf bei riesigen Mengen

    /// <summary>Was von der Ladung nicht mehr in dieses Lager passt (leer: alles passt).</summary>
    public IReadOnlyDictionary<string, int> OhneLagerplatz(Betrieb lager) =>
        _ladung.Where(x => x.Value > lager.FreierLagerplatz(x.Key)).ToDictionary(x => x.Key, x => x.Value - lager.FreierLagerplatz(x.Key), StringComparer.Ordinal);

    /// <summary>Wie viele Ladeflächen die jetzige Ladung belegt.</summary>
    public int BelegteFlaechen => Flaechen(_ladung);

    /// <summary>
    /// Losfahren vom Standort nach <paramref name="nach"/> (null: zu einem Handelsort – mit <paramref name="hafen"/> zum Hafen, sonst zum Marktplatz);
    /// ins Umland erst, wenn das Tor offen ist.
    /// </summary>
    internal void Losschicken(Betrieb? nach, bool hafen, Spielzeit zeit, Stadtwirtschaft w)
    {
        var von = Zustand == KarrenZustand.AmMarkt ? null : StandortVon(w) ?? Heimat;
        _wareWartetSeit = null;
        Abfahren(nach is null ? KarrenZustand.ZumMarkt : KarrenZustand.ZumBetrieb, von, nach, zeit, w, nach is null ? hafen : null);
    }

    /// <summary>Waren aus dem Lager von <paramref name="lager"/> auf den Karren laden.</summary>
    internal void Laden(Betrieb lager, IReadOnlyDictionary<string, int> waren)
    {
        foreach (var (ware, stueck) in waren.Where(x => x.Value > 0).OrderBy(x => x.Key, StringComparer.Ordinal))
            _ladung[ware] = _ladung.GetValueOrDefault(ware) + lager.Auslagern(ware, stueck);
        LadungAufraeumen();
    }

    /// <summary>
    /// Ladung ins Lager von <paramref name="lager"/> abladen: <paramref name="waren"/> null = alles – je Ware nur, was hineinpasst, der Rest bleibt auf dem Karren
    /// (KF-10). Zurück: was abgeladen wurde.
    /// </summary>
    internal Dictionary<string, int> AbladenIn(Betrieb lager, IReadOnlyDictionary<string, int>? waren)
    {
        var abgeladen = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var ware in _ladung.Keys.OrderBy(x => x, StringComparer.Ordinal).ToList())
        {
            var stueck = Math.Min(_ladung[ware], waren is null ? int.MaxValue : waren.GetValueOrDefault(ware));
            stueck = Math.Min(stueck, lager.FreierLagerplatz(ware));
            if (stueck <= 0) continue;
            lager.Einlagern(ware, stueck);
            _ladung[ware] -= stueck;
            abgeladen[ware] = stueck;
        }
        LadungAufraeumen();
        return abgeladen;
    }

    /// <summary>
    /// Am Markt: Ladung verkaufen (wie der Verwalter: Verhandeln, Aufschlag am Hafen, Steuer; Sätze aus <see cref="Stadtwirtschaft.KarrenHandelSaetze"/>,
    /// wie die Prüfung). Zurück: der Erlös vor Steuer.
    /// </summary>
    internal double Verkaufen(IReadOnlyDictionary<string, int> verkauf, Stadtwirtschaft w)
    {
        var vorher = Heimat.Konto.Laufend.Umsatz;
        foreach (var (ware, wunsch) in verkauf.Where(x => x.Value > 0).OrderBy(x => x.Key, StringComparer.Ordinal))
        {
            var stueck = Math.Min(wunsch, _ladung.GetValueOrDefault(ware));
            if (stueck <= 0) continue;
            var (faktor, steuersatz) = w.KarrenHandelSaetze(this, ware);
            Heimat.Verkaufen(ware, stueck, w.Markt, faktor, steuersatz);
            _ladung[ware] -= stueck;
        }
        LadungAufraeumen();
        return Heimat.Konto.Laufend.Umsatz - vorher;
    }

    /// <summary>
    /// Am Markt oder Hafen: Waren auf den Karren kaufen, als Zutaten gebucht – zum reinen Marktpreis wie der Verwalter, ohne Händlerspanne
    /// (<see cref="Stadtwirtschaft.KarrenKaufpreis"/>, Nutzer 24.11.2026) – nach dem Verkauf und je Ware nur so viel, wie das Geld dann reicht.
    /// Zurück: die Kosten und was gekauft wurde.
    /// </summary>
    internal (double Kosten, Dictionary<string, int> Gekauft) Kaufen(IReadOnlyDictionary<string, int> kauf, Stadtwirtschaft w)
    {
        double summe = 0;
        var gekauft = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var (ware, wunsch) in kauf.Where(x => x.Value > 0).OrderBy(x => x.Key, StringComparer.Ordinal))
        {
            // Eins mehr als geteilt: Die Division kann knapp unter der ganzen Zahl landen, obwohl das Geld genau reicht. Es entscheidet der Preis der ganzen Menge.
            var stueck = (int)Math.Min(wunsch, Math.Floor(Math.Max(0, Heimat.Konto.Vermoegen) / Math.Max(w.KarrenKaufpreis(ware, 1), 1e-9)) + 1);
            while (stueck > 0 && w.KarrenKaufpreis(ware, stueck) > Heimat.Konto.Vermoegen) stueck--;
            if (stueck <= 0) continue;
            var kosten = w.KarrenKaufpreis(ware, stueck);
            Heimat.ZutatenBuchen(kosten);
            _ladung[ware] = _ladung.GetValueOrDefault(ware) + stueck;
            gekauft[ware] = stueck;
            summe += kosten;
        }
        return (summe, gekauft);
    }

    /// <summary>Leere Einträge entfernen (eine Ware mit 0 Stück belegt keine Ladefläche und steht nicht im Spielstand).</summary>
    private void LadungAufraeumen()
    {
        foreach (var ware in _ladung.Where(x => x.Value <= 0).Select(x => x.Key).ToList()) _ladung.Remove(ware);
    }
}
