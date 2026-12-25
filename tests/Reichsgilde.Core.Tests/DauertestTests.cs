using Reichsgilde.Core;
using Reichsgilde.Core.Entwickler;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Die kurze feste Auswahl des Dauertests (<see cref="Dauertest"/>) im normalen Testlauf, dazu Gegenproben: Der Tester kennt jede Befehlsart, seine
/// Regeln schlagen an, und das Kürzen lässt nur übrig, was für den Fund nötig ist. Der lange Lauf: <c>-- messen dauertest</c> (docs/ENTWICKLUNG.md).
/// </summary>
static class DauertestTests
{
    /// <summary>Startzahl, Karte, Jahre, Menschen – ausgesucht: Startwahl und schnelle Welt, Verwalter und selbst gefahren, mit und ohne Karte, drei Häuser von Menschen, Würfeln um die Startplätze (Startzahl durch 5 teilbar); zusammen unter 30 s.</summary>
    static readonly (int Startzahl, string Karte, int Jahre, int Menschen)[] Auswahl = { (29, "greybox", 1, 1), (26, "greybox", 1, 1), (54, "", 1, 1), (47, "greybox", 1, 3), (35, "greybox", 1, 3) };

    const int BefehleImJahr = 250;

    public static IEnumerable<(string, Action)> Alle() => Auswahl.Select(a => (
        $"Dauertest: Startzahl {a.Startzahl} ({(a.Karte == "" ? "ohne Karte" : a.Karte)}, {a.Jahre} {(a.Jahre == 1 ? "Jahr" : "Jahre")}{(a.Menschen > 1 ? $", {a.Menschen} Menschen" : "")}) – zufällige Befehle ohne Absturz, Regeln gelten, geladen wie ungeladen, zweimal dasselbe",
        (Action)(() => Pruefen(a.Startzahl, a.Karte, a.Jahre, a.Menschen)))).Concat(new (string, Action)[]
    {
        ("Dauertest: Der Befehlswürfel baut jede Befehlsart, gültig und mit Unfug, und kennt alle Bestände aus wirtschaft.json", () =>
        {
            Pruefe.Gleich("", string.Join(", ", Befehlswuerfel.LeereBestaende), "leere Bestände");
            var (sim, spieler) = Partieaufbau.Erstellen(Partieeinstellungen.Standard, Wirtschaftsdaten.AusJson(Testdaten.WirtschaftJson), new NeuePartie());
            var wuerfel = new Befehlswuerfel(1, entwickler: true);
            var gebaut = new HashSet<Type>();
            var mitUnfug = 0;
            for (var i = 0; i < 6000; i++) // ein neues Feld, das der Würfel nicht kennt, wirft hier mit der Stelle zum Ergänzen
            {
                gebaut.Add(wuerfel.Neu(sim.Wirtschaft!, spieler, out var unfug).GetType());
                if (unfug.Count > 0) mitUnfug++;
            }
            Pruefe.Gleich("EntwicklerDiebeshaus", string.Join(", ", Befehlswuerfel.Arten.Where(a => !gebaut.Contains(a)).Select(a => a.Name)), "nie gebaut (bewusst nur diese)");
            Pruefe.Wahr(mitUnfug is > 1000 and < 4000, $"{mitUnfug} von 6000 mit Unfug");
        }),

        ("Dauertest: Die Regeln schlagen an – leeres Lager im Minus, überladener Karren, NaN, Person in zwei Häusern, Karren an gelöschtem Betrieb", () =>
        {
            var (sim, spieler) = Partieaufbau.Erstellen(Partieeinstellungen.Standard, Wirtschaftsdaten.AusJson(Testdaten.WirtschaftJson), new NeuePartie());
            var b = sim.Wirtschaft!.Betriebe.First(x => x.Konto == spieler);
            string Verstoesse(Action<Reichsgilde.Core.Speichern.Speicherstand> aendern)
            {
                var stand = Dauertestregeln.Stand(sim, false);
                aendern(stand);
                return string.Join(",", Dauertestregeln.Pruefen(sim, stand, Dauertestregeln.Bytes(stand)).Select(f => f.Regel).Distinct());
            }
            Pruefe.Gleich("", Verstoesse(_ => { }), "Gegenprobe: eine neue Partie"); // sonst sagt der Rest nichts
            Pruefe.Gleich("Lager negativ", Verstoesse(s => s.Wirtschaft!.Betriebe[0].Lager["Eisen"] = -1));
            Pruefe.Gleich("Karren überladen", Verstoesse(s => s.Wirtschaft!.Betriebe[0].Karren[0].Ladung["Eisen"] = 10_000));
            Pruefe.Gleich("Karren an fremdem oder gelöschtem Betrieb", Verstoesse(s => s.Wirtschaft!.Betriebe[0].Karren[0] = s.Wirtschaft.Betriebe[0].Karren[0] with { ZielBetrieb = "Weg" }));
            Pruefe.Gleich("keine Zahl", Verstoesse(s => s.Wirtschaft!.Konten[0] = s.Wirtschaft.Konten[0] with { Vermoegen = double.NaN }));
            Pruefe.Gleich("Person in zwei Häusern", Verstoesse(s => s.Wirtschaft!.Familien!.Familien[0].Mitglieder.Add(s.Wirtschaft.Familien.Familien[1].Mitglieder[0])));
            Pruefe.Gleich("Betrieb doppelt", Verstoesse(s => s.Wirtschaft!.Betriebe.Add(s.Wirtschaft.Betriebe[0])));
            Pruefe.Gleich(b.Name, sim.Wirtschaft.Betriebe.First(x => x.Konto == spieler).Name, "Die Partie selbst bleibt unverändert");
        }),

        ("Dauertest: Ein Fund wird auf die nötigen Schritte gekürzt (hier: ein Betrieb ohne Platz auf der Karte, den erst das Laden einordnet)", () =>
        {
            // EntwicklerDiebeshaus öffnet bewusst einen Betrieb ohne Platz; das Laden gibt ihm einen – die bekannte Abweichung, die der Würfel darum nicht würfelt.
            var folge = new List<Schritt> { new(5, 0, new EntwicklerDiebeshaus()) };
            for (var i = 0; i < 2; i++) folge.Add(new Schritt(6 + i, 0, i % 3 == 0 ? new HauswaechterSetzen(i % 2 == 0) : new StandErwerben()));
            folge.Add(new Schritt(30, 0, null));
            folge.Add(new Schritt(31, 0, new HauswaechterSetzen(false)));
            var karten = new[] { "greybox" };
            var startzahl = Enumerable.Range(1, 50).First(n => Dauertest.MitEntwicklerhilfe(n, karten));
            var lauf = Dauertest.Spielen(startzahl, 0, BefehleImJahr, folge, karten: karten, minuten: 40);
            var fund = lauf.Funde.FirstOrDefault(f => f.Schluessel.StartsWith("Laden: ", StringComparison.Ordinal)) ?? throw new Exception("Kein Fund – der Test prüft nichts");
            var (kurz, _, _) = Dauertest.Kuerzen(lauf, fund, BefehleImJahr, karten, hoechstens: 200);
            Pruefe.Gleich("EntwicklerDiebeshaus, laden", string.Join(", ", kurz.Select(s => s.Befehl?.GetType().Name ?? "laden")));
        }),
    });

    static void Pruefen(int startzahl, string karte, int jahre, int menschen)
    {
        var karten = new[] { karte };
        var lauf = Dauertest.Spielen(startzahl, jahre, BefehleImJahr, karten: karten, menschen: menschen);
        if (lauf.Funde.Count > 0)
        {
            var (folge, fund, versuche) = Dauertest.Kuerzen(lauf, lauf.Funde[0], BefehleImJahr, karten, hoechstens: 200, menschen: menschen);
            throw new Exception($"{lauf.Funde.Count} Funde ({string.Join("; ", lauf.Funde.Select(f => f.Schluessel))}). Der erste:\n{Dauertest.Bericht(fund, lauf.Aufstellung, folge, versuche)}");
        }
        Pruefe.Wahr(lauf.Laden > 0, "nie gespeichert und geladen – Startzahl anpassen");
        Pruefe.Wahr(lauf.Gewirkt.Count > 30, $"nur {lauf.Gewirkt.Count} Befehle ausgeführt – Startzahl anpassen");
        var noch = Dauertest.Spielen(startzahl, jahre, BefehleImJahr, lauf.Schritte, mitLaden: false, karten: karten, nurSpielen: true, menschen: menschen);
        Pruefe.Gleich(lauf.Pruefsumme, noch.Pruefsumme, "dieselbe Folge noch einmal");
        Console.WriteLine($"          Startzahl {startzahl}: {lauf.Schritte.Count} Schritte, {lauf.Gewirkt.Count} gewirkt, {lauf.Laden} × geladen ({lauf.Aufstellung})");
    }
}
