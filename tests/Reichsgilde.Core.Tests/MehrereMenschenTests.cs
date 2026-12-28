using Reichsgilde.Core;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Mehrere menschliche Spieler im Rechenkern (docs/entwuerfe/mehrspieler-plan-2712.md): eindeutige Hausnamen (0.7).
/// </summary>
static class MehrereMenschenTests
{
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft()));

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Mehrere Menschen: Einen Hausnamen gibt es nur einmal – ein zweites Konto mit demselben Namen lehnt der Kern ab, auch einen Rivalen", () =>
        {
            var w = new Simulation(Partieeinstellungen.Standard, null, Daten.Value).Wirtschaft!;
            var erstes = w.KontoEroeffnen("Haus Hammerschmid");
            Pruefe.WirftMitMeldung(() => w.KontoEroeffnen("Haus Hammerschmid"), "„Haus Hammerschmid“ heißt schon ein Haus");
            Pruefe.Gleich(1, w.Konten.Count); // das abgelehnte steht nirgends
            Pruefe.Gleich(erstes, w.Konten[0]);
            w.KontoEroeffnen("Haus Hammerschmied"); // Gegenprobe: ein ähnlicher Name geht
            Pruefe.Gleich(2, w.Konten.Count);
            // eine Partie mit Rivalen: Auch deren Namen sind vergeben
            var (sim, _) = Partieaufbau.Erstellen(Partieeinstellungen.Standard, Daten.Value, new NeuePartie(Rivalen: 3));
            foreach (var k in sim.Wirtschaft!.Konten.ToList()) Pruefe.WirftMitMeldung(() => sim.Wirtschaft.KontoEroeffnen(k.Inhaber), "heißt schon ein Haus");
        }),
    };
}
