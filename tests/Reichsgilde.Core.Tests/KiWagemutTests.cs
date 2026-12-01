using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Glaube;
using Reichsgilde.Core.Justiz;
using Reichsgilde.Core.Ki;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Wagemut mit Augenmaß (Nutzer, 01.12.2026: „Die wagemutige KI kannst du auch gerne etwas dämpfen.“, KiRivale.Wagemut.cs):
/// Die Wagemutige rechnet bei Banden die drohende Buße zur Hälfte ein, unter Beobachtung dazu die Spitzelchance; Hetzschriften nur
/// gegen das Haus direkt vor ihr. Ausgewogen und vorsichtig bleiben unverändert. Jeweils mit Gegenprobe.
/// </summary>
static class KiWagemutTests
{
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft()));

    static Stadtwirtschaft NeueWirtschaft() =>
        new Simulation(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = 1400 }, wirtschaftsdaten: Daten.Value).Wirtschaft!;

    static KiRivale Ki(Stadtwirtschaft w, string name, KiCharakter c, double vermoegen = 5_000) =>
        w.KiAnmelden(w.KontoEroeffnen(name, startvermoegen: vermoegen), Partieaufbau.ProfilFuer(c));

    /// <summary>Ein anderes Haus setzt einen Spitzel auf die KI an; nach dem Gerichtstag gilt sie als beobachtet.</summary>
    static void Bespitzeln(Stadtwirtschaft w, KiRivale ki)
    {
        var spaeher = w.KontoEroeffnen("Haus Späher", startvermoegen: 10_000);
        Pruefe.Wahr(w.Justiz.SpitzelAnsetzen(spaeher, ki.Konto).Erfolg, "Spitzel angesetzt");
        w.Justiz.Gerichtstag();
        Pruefe.Wahr(w.Justiz.WurdeBeobachtet(ki.Konto), "beobachtet");
    }

    /// <summary>Die anderen aktiven Häuser in der Rangfolge (wie in <c>Kirchenpolitik</c>).</summary>
    static List<Konto> Andere(Stadtwirtschaft w, KiRivale ki) => w.Rangliste.Where(k => k != ki.Konto && k.IstAktiv).ToList();

    /// <summary>Ohne Räume (das Hinterzimmer fehlt sonst) – wie in den Hausgauner-Tests.</summary>
    static readonly Lazy<Wirtschaftsdaten> OhneRaeume = new(() => Wirtschaftsdaten.AusJson(Datenpfad.OhneRaeume()));

    /// <summary>
    /// Ein reiches Haus ohne Betriebe im Fachwerkhaus (keine Bande lohnt, also greift die Wagemutige zum Dolch), auf Wunsch ein zweites
    /// davor, und die Wagemutige. Ein Spieljahr läuft; gezählt werden ihre Giftanschläge und Hetzschriften (aus den Meldungen).
    /// </summary>
    static (int Gift, int Hetze) Jahr(bool dritte, bool beobachtet)
    {
        var sim = new Simulation(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = 1400 },
            wirtschaftsdaten: OhneRaeume.Value);
        var w = sim.Wirtschaft!;
        foreach (var (name, geld) in dritte ? new[] { ("Haus Erster", 30_000.0), ("Haus Zweiter", 20_000.0) } : new[] { ("Haus Erster", 30_000.0) })
        {
            var k = w.KontoEroeffnen(name, startvermoegen: geld);
            k.Stand = 2;          // vor der KI, auch wenn sie im Jahr aufsteigt
            k.WohnhausStufe = 0;  // Fachwerkhaus mit Hauswächter: kein Einbruch lohnt
            k.Hauswaechter = true;
            w.Familien.Gruenden(k, Volk.Mensch, Geschlecht.Mann, alter: 30, glaube: Konfession.Katholisch); // ein gesundes Oberhaupt
        }
        var ki = Ki(w, "Haus Kühn", KiCharakter.Wagemutig, vermoegen: 8_000);
        w.Familien.Gruenden(ki.Konto, Volk.Mensch, Geschlecht.Mann, alter: 30, glaube: Konfession.Katholisch);
        if (beobachtet) Bespitzeln(w, ki);
        var meldungen = new List<string>();
        w.Meldung += m => { if (m.StartsWith("Haus Kühn:", StringComparison.Ordinal)) meldungen.Add(m); };
        var jahr = sim.Zeit.Jahr;
        while (sim.Zeit.Jahr == jahr) sim.Tick();
        return (meldungen.Count(m => m.Contains("vergiften", StringComparison.Ordinal)),
                meldungen.Count(m => m.Contains("Hetzschrift gegen", StringComparison.Ordinal)));
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("KI-Wagemut: Nur die Wagemutige zieht die drohende Buße ab – Zeugenchance × Bußfaktor × Wert der Tat, zur Hälfte", () =>
        {
            var w = NeueWirtschaft();
            var d = w.Justiz.Daten;
            var wagemutig = Ki(w, "Haus Kühn", KiCharakter.Wagemutig);
            Pruefe.Ungefaehr(0.25 * d.BusseFaktor * 1000 * KiRivale.WagemutGefahrGewicht, wagemutig.WagemutBusse(0.25, 1000), 1e-9);
            Pruefe.Gleich(0.0, wagemutig.WagemutBusse(0.25, 0));
            // Gegenprobe: Ausgewogen und vorsichtig rechnen wie bisher.
            Pruefe.Gleich(0.0, Ki(w, "Haus Mitte", KiCharakter.Ausgewogen).WagemutBusse(0.25, 1000));
            Pruefe.Gleich(0.0, Ki(w, "Haus Bang", KiCharakter.Vorsichtig).WagemutBusse(0.25, 1000));
        }),

        ("KI-Wagemut: Unter Beobachtung zählt die Spitzelchance mit – dann lohnt der Diebstahl (Hehleranteil ½) nicht mehr", () =>
        {
            var w = NeueWirtschaft();
            var d = w.Justiz.Daten;
            var ki = Ki(w, "Haus Kühn", KiCharakter.Wagemutig);
            var frei = ki.WagemutBusse(0.25, 1000);
            Bespitzeln(w, ki);
            var beobachtet = ki.WagemutBusse(0.25, 1000);
            Pruefe.Ungefaehr((0.25 + d.SpitzelChance) * d.BusseFaktor * 1000 * KiRivale.WagemutGefahrGewicht, beobachtet, 1e-9);
            Pruefe.Wahr(beobachtet > frei, $"beobachtet {beobachtet:0} > frei {frei:0}");
            // Diebstahl: Beute 1.000, beim Hehler die Hälfte – unbeobachtet bleibt ein Vorteil, beobachtet nicht.
            var hehler = w.Gauner.Daten.HehlerAnteil * 1000;
            Pruefe.Wahr(hehler - frei > 0, $"unbeobachtet {hehler - frei:0}");
            Pruefe.Wahr(hehler - beobachtet < 0, $"beobachtet {hehler - beobachtet:0}");
        }),

        ("KI-Wagemut: Hat ein anderes Haus schon einen Beweis gegen sie (ein Zeuge), gilt sie als beobachtet – vorher nicht", () =>
        {
            var w = NeueWirtschaft();
            var ki = Ki(w, "Haus Kühn", KiCharakter.Wagemutig);
            var opfer = w.KontoEroeffnen("Haus Opfer", startvermoegen: 10_000);
            var spur = w.Justiz.TatMelden(ki.Konto, Vergehen.Diebstahl, opfer.Inhaber, 300)!;
            Pruefe.Wahr(!ki.UnterBeobachtung, "eine Spur ohne Beweis bleibt unbemerkt");
            w.Justiz.BeweisGeben(opfer, spur);
            Pruefe.Wahr(ki.UnterBeobachtung, "mit Zeugen beobachtet");
            Pruefe.Ungefaehr((0.25 + w.Justiz.Daten.SpitzelChance) * w.Justiz.Daten.BusseFaktor * 1000 * KiRivale.WagemutGefahrGewicht,
                ki.WagemutBusse(0.25, 1000), 1e-9);
        }),

        ("KI-Wagemut: Hetzschrift und Giftanschlag nur gegen das Haus direkt vor ihr und nicht unter Beobachtung", () =>
        {
            // Auf Rang drei: Der Erste ist zu weit vorn.
            var w = NeueWirtschaft();
            w.KontoEroeffnen("Haus Erster", startvermoegen: 90_000);
            w.KontoEroeffnen("Haus Zweiter", startvermoegen: 50_000);
            var ki = Ki(w, "Haus Kühn", KiCharakter.Wagemutig, vermoegen: 20_000);
            Pruefe.Wahr(!ki.GegenDenErstenLohnt(Andere(w, ki)[0]), "Dritte: keine Hetzschrift");

            // Auf Rang zwei: Hetzschrift gegen den Ersten – bis ein Spitzel sie beobachtet hat.
            w = NeueWirtschaft();
            w.KontoEroeffnen("Haus Erster", startvermoegen: 90_000);
            ki = Ki(w, "Haus Kühn", KiCharakter.Wagemutig, vermoegen: 20_000);
            Pruefe.Wahr(ki.GegenDenErstenLohnt(Andere(w, ki)[0]), "Zweite: Hetzschrift gegen den Ersten");
            Bespitzeln(w, ki);
            Pruefe.Wahr(!ki.GegenDenErstenLohnt(Andere(w, ki)[0]), "unter Beobachtung keine Hetzschrift");
        }),

        ("KI-Wagemut: Im Spiel – Giftanschlag und Hetzschrift nur als Zweite gegen den Ersten, nicht als Dritte und nicht unter Beobachtung", () =>
        {
            var zweite = Jahr(dritte: false, beobachtet: false);
            Pruefe.Wahr(zweite.Gift >= 1 && zweite.Hetze >= 1, $"Zweite: Gift {zweite.Gift}, Hetzschrift {zweite.Hetze}");
            Pruefe.Gleich((0, 0), Jahr(dritte: true, beobachtet: false), "als Dritte");
            Pruefe.Gleich((0, 0), Jahr(dritte: false, beobachtet: true), "unter Beobachtung");
        }),
    };
}
