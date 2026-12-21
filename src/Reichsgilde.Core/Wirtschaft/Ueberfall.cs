using Reichsgilde.Core.Zeit;

namespace Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Überfälle auf Karren im Umland.
///
///   1. Wird die Fahrt angegriffen?   Chance = ChanceTag (× FaktorNacht in der Dunklen Nacht)
///   2. Welche Bande?                 Zufällig nach Gewicht – Banditen aller Völker, oft gemischt,
///                                    dazu wilde Ork-Rotten und Oger
///   3. Gelingt der Überfall?         Chance = Stärke der Bande × (1 − Schutz der Eskorte), höchstens 100 %
///                                    (Geleit der Wache mit Kettenhemden: × 0,8)
///
/// Gelingt er, ist die Ladung verloren. Ihr Marktwert wird in der Jahresrechnung als „Raub" vermerkt.
/// </summary>
internal static class Ueberfall
{
    /// <param name="nachtBeiAbfahrt">Ab Datenversion 110 würfelt der Karren erst an der Überfallstelle; die Chance richtet sich trotzdem nach der Tageszeit
    /// der Abfahrt (UE-2, Nutzer 21.12.2026: so viele Überfälle wie vorher). Null: die Tageszeit jetzt.</param>
    internal static void Wuerfeln(Karren karren, EskorteDaten eskorte, Spielzeit zeit, Stadtwirtschaft w, bool? nachtBeiAbfahrt = null)
    {
        var daten = w.Daten.Logistik;
        // Wachtürme halten die Landstraße sicherer, in der Dunklen Nacht ist sie gefährlicher.
        var chance = Geleitrechnung.Angriffschance(daten.Ueberfall, w.Wache.Landstrassenfaktor, nachtBeiAbfahrt ?? zeit.Tagesphase == Tagesphase.DunkleNacht);

        if (w.Zufall.NextDouble() >= chance)
            return;

        var bande = BandeWaehlen(daten.Banden, w.Zufall);
        // Kampf des Oberhaupts: seine Leute verteidigen die Karren mit.
        var schutz = Geleitrechnung.Schutz(eskorte.Schutz, w.Familien.KarrenSchutz(karren.Heimat.Konto));
        var erfolgschance = Geleitrechnung.Erfolgschance(bande.Staerke, schutz, w.Wache.UeberfallFaktor(eskorte),
            w.Familien.Lebenswirkung(karren.Heimat.Konto).UeberfallFaktor, hoechstensEins: true); // Wegekundig (Lebensweise)
        var wer = $"{(bande.Wild ? "Eine wilde " : "Eine Bande „")}{bande.Name}{(bande.Wild ? "" : "“")} ({bande.ZusammensetzungText})";
        // Selbst gefahren auch von einem Betrieb zum anderen (VonBetrieb/ZielBetrieb; null = Heimat bzw. Markt).
        var wo = karren.Zustand == KarrenZustand.ZumMarkt ? $"auf dem Weg von {karren.VonBetrieb ?? karren.Heimat.Name} zum Markt"
            : karren.VonBetrieb is not null || karren.ZielBetrieb is not null
                ? $"auf dem Weg {(karren.VonBetrieb is { } von ? "von " + von : "vom Markt")} nach {karren.ZielBetrieb ?? karren.Heimat.Name}"
                : $"auf dem Rückweg nach {karren.Heimat.Name}";

        var erfolg = w.Zufall.NextDouble() < erfolgschance;
        double wert = 0;
        if (erfolg)
        {
            var verloren = karren.LadungVerlieren();
            wert = verloren.Sum(v => w.Markt[v.Key].Preis * v.Value);
            karren.Heimat.Konto.Raub(wert);
            var beute = string.Join(" und ", verloren.Select(v => $"{v.Value} {v.Key}"));
            w.Melden(Meldungsart.Ueberfall, $"Überfall {wo}: {wer} erbeutet {beute} (Wert {Zahlenformat.Ganz(wert)} {w.Daten.Allgemein.Waehrung}).", betrieb: karren.Heimat);
        }
        else
        {
            w.Melden(Meldungsart.Ueberfall, $"Überfall {wo}: Die Eskorte schlägt {wer.Replace("Eine ", "eine ")} in die Flucht.", betrieb: karren.Heimat,
                wichtigkeit: Meldungswichtigkeit.Normal);
        }
        // Für die Darstellung (liest nur): eine Bande der Landstraße, kein Haus dahinter.
        w.Gauner.Vorfaelle.Eintragen(new Gauner.Vorfall
        {
            Art = Gauner.Vorfallart.Ueberfall, Ort = Gauner.Vorfallort.Landstrasse, Ziel = karren.Name, Erfolg = erfolg, Wert = wert,
            Bande = bande.Name, Opfer = karren.Heimat.Konto, Betrieb = karren.Heimat.Name, Karren = karren.Name,
            Wache = eskorte.Wache ? w.Wache.Geleitgeber : null,
        }, stundenende: false);
    }

    private static BandeDaten BandeWaehlen(IReadOnlyList<BandeDaten> banden, Zufallsquelle zufall)
    {
        var summe = banden.Sum(b => b.Gewicht);
        var wurf = zufall.NextDouble() * summe;
        foreach (var bande in banden)
        {
            wurf -= bande.Gewicht;
            if (wurf < 0) return bande;
        }
        return banden[^1];
    }
}
