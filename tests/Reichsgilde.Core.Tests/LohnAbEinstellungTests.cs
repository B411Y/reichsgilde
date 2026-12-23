using System.Text.Json.Nodes;
using Reichsgilde.Core;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

/// <summary>
/// Der Lohn zählt ab der Einstellung (Entscheidung des Nutzers, 22.12.2026): beim Entlassen, beim Betriebsverkauf und am Jahresende. Über den
/// Jahreswechsel darf dabei niemand doppelt oder gar nicht bezahlt werden.
/// </summary>
static class LohnAbEinstellungTests
{
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusJson(Datenpfad.OhneAktionspunkte()));

    const double Jahresminuten = Spielzeit.MinutenProTag;

    static (Simulation Sim, Stadtwirtschaft W, Konto K, Betrieb B) Stadt(Betriebsart art = Betriebsart.Giesserei)
    {
        var sim = new Simulation(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos }, new Spielzeit(0), Daten.Value);
        var w = sim.Wirtschaft!;
        var k = w.KontoEroeffnen("Haus Lind", startvermoegen: 50_000);
        return (sim, w, k, w.BetriebEroeffnen("Werkstatt", art, k, startkarren: ""));
    }

    static void Bis(Simulation sim, int stunde, int minute = 0)
    {
        while (sim.Zeit.UhrzeitInMinuten != stunde * 60 + minute) sim.Tick();
    }

    static void Jahr(Simulation sim)
    {
        var jahr = sim.Zeit.Jahr;
        while (sim.Zeit.Jahr == jahr) sim.Tick();
    }

    static Befehlsergebnis Ok(Stadtwirtschaft w, Konto k, Befehl befehl)
    {
        var e = w.Ausfuehren(k, befehl);
        Pruefe.Wahr(e.Erfolg, $"{befehl.GetType().Name}: {e.Meldung}");
        return e;
    }

    static double Lohn(Betrieb b, string kraft, int minuten = Spielzeit.MinutenProTag) => Daten.Value.Lohn(kraft, b.Art) * minuten / Jahresminuten;

    /// <summary>Speichern und laden; <paramref name="ohne"/>: vorher diese Felder überall streichen (alter Spielstand).</summary>
    static (Simulation Sim, Stadtwirtschaft W, Konto K, Betrieb B) Geladen(Simulation sim, Konto k, params string[] ohne)
    {
        var knoten = JsonNode.Parse(Speicherung.Speichern(sim, k))!;
        void Streichen(JsonNode? n)
        {
            if (n is JsonArray liste) foreach (var x in liste) Streichen(x);
            if (n is not JsonObject o) return;
            foreach (var feld in ohne) o.Remove(feld);
            foreach (var x in o) Streichen(x.Value);
        }
        Streichen(knoten["Wirtschaft"]);
        var neu = Speicherung.Laden(knoten.ToJsonString()).Simulation;
        return (neu, neu.Wirtschaft!, neu.Wirtschaft!.Konten.Single(), neu.Wirtschaft!.Betriebe.First());
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Lohn ab Einstellung: Abends einstellen und gleich entlassen kostet keinen Lohn, eine Stunde später genau eine Stunde – über beide Befehle", () =>
        {
            var (sim, w, k, b) = Stadt();
            Bis(sim, 21);
            Ok(w, k, new ArbeiterEinstellen(b.Name, "Lehrling"));
            var e = Ok(w, k, new ArbeiterEntlassen(b.Name, b.Arbeiter[0].Nummer));
            Pruefe.Wahr(!e.Meldung.Contains("Lohn"), e.Meldung);
            Ok(w, k, new PersonalSetzen(b.Name, "Lehrling", 2));
            Ok(w, k, new PersonalSetzen(b.Name, "Lehrling", 0));
            Pruefe.Ungefaehr(0, b.Laufend.Personal, 1e-12);
            Ok(w, k, new PersonalSetzen(b.Name, "Lehrling", 2));
            Bis(sim, 22);
            Ok(w, k, new ArbeiterEntlassen(b.Name, b.Arbeiter[0].Nummer));
            Pruefe.Ungefaehr(Lohn(b, "Lehrling", 60), b.Laufend.Personal, 1e-9);
            Ok(w, k, new PersonalSetzen(b.Name, "Lehrling", 0));
            Pruefe.Ungefaehr(2 * Lohn(b, "Lehrling", 60), b.Laufend.Personal, 1e-9);
            Jahr(sim);
            Pruefe.Ungefaehr(2 * Lohn(b, "Lehrling", 60), b.Vorjahr!.Personal, 1e-9); // am Jahresende nichts mehr
        }),

        ("Lohn ab Einstellung: Entlassen und in derselben Minute neu einstellen kostet zusammen genau ein Jahr", () =>
        {
            var (sim, w, k, b) = Stadt();
            w.Einstellen(b, "Lehrling", 1);
            Bis(sim, 14);
            Ok(w, k, new PersonalSetzen(b.Name, "Lehrling", 0));
            Ok(w, k, new PersonalSetzen(b.Name, "Lehrling", 1));
            Jahr(sim);
            Pruefe.Ungefaehr(Lohn(b, "Lehrling"), b.Vorjahr!.Personal, 1e-9);
            Jahr(sim);
            Pruefe.Ungefaehr(Lohn(b, "Lehrling"), b.Vorjahr!.Personal, 1e-9);
        }),

        ("Lohn ab Einstellung: Am Jahresende zahlt jeder ab seiner Minute – erste Minute, Mittag, nach Feierabend, letzte Minute –, im nächsten Jahr alle voll", () =>
        {
            foreach (var (stunde, minute) in new[] { (4, 0), (4, 1), (12, 0), (20, 30), (22, 0), (22, 59) })
            {
                var (sim, w, k, b) = Stadt();
                w.Einstellen(b, "Geselle", 1); // seit Jahresbeginn da
                Bis(sim, stunde, minute);
                Ok(w, k, new ArbeiterEinstellen(b.Name, "Lehrling"));
                Jahr(sim);
                var rest = Spielzeit.TagesendeMinute - (stunde * 60 + minute);
                Pruefe.Ungefaehr(Lohn(b, "Geselle") + Lohn(b, "Lehrling", rest), b.Vorjahr!.Personal, 1e-9);
                Pruefe.Ungefaehr(0, b.Laufend.Personal, 1e-12);
                Jahr(sim);
                Pruefe.Ungefaehr(Lohn(b, "Geselle") + Lohn(b, "Lehrling"), b.Vorjahr!.Personal, 1e-9);
            }
        }),

        ("Lohn ab Einstellung: Wer aus dem Vorjahr da ist, bekommt beim Entlassen nur das laufende Jahr; zum Jahresbeginn nichts, auch nach dem Laden", () =>
        {
            var (sim, w, k, b) = Stadt();
            Bis(sim, 15);
            Ok(w, k, new PersonalSetzen(b.Name, "Lehrling", 2));
            Jahr(sim);
            Ok(w, k, new ArbeiterEntlassen(b.Name, b.Arbeiter[0].Nummer));
            Pruefe.Ungefaehr(0, b.Laufend.Personal, 1e-12);
            var g = Geladen(sim, k);
            Ok(g.W, g.K, new ArbeiterEntlassen(g.B.Name, g.B.Arbeiter[0].Nummer));
            Pruefe.Ungefaehr(0, g.B.Laufend.Personal, 1e-12);
            Bis(sim, 9);
            Ok(w, k, new ArbeiterEntlassen(b.Name, b.Arbeiter[0].Nummer));
            Pruefe.Ungefaehr(Lohn(b, "Lehrling", 300), b.Laufend.Personal, 1e-9);
        }),

        ("Lohn ab Einstellung: „Personal setzen“ entlässt die zuletzt Eingestellten und zahlt ihren Lohn, nicht den der Alten", () =>
        {
            var (sim, w, k, b) = Stadt();
            w.Einstellen(b, "Lehrling", 1);
            Bis(sim, 12);
            Ok(w, k, new PersonalSetzen(b.Name, "Lehrling", 2));
            Bis(sim, 13);
            Ok(w, k, new PersonalSetzen(b.Name, "Lehrling", 1));
            Pruefe.Ungefaehr(Lohn(b, "Lehrling", 60), b.Laufend.Personal, 1e-9);
            Ok(w, k, new PersonalSetzen(b.Name, "Lehrling", 0));
            Pruefe.Ungefaehr(Lohn(b, "Lehrling", 60 + 540), b.Laufend.Personal, 1e-9);
        }),

        ("Lohn ab Einstellung: Der Betriebsverkauf rechnet jeden ab seiner Einstellung, Vorschau und Buchung gleich; der Unterhalt bleibt ab Jahresbeginn", () =>
        {
            var (sim, w, k, b) = Stadt();
            w.BetriebEroeffnen("Zweite", Betriebsart.Giesserei, k, startkarren: "");
            w.Einstellen(b, "Geselle", 1);
            Bis(sim, 12);
            Ok(w, k, new ArbeiterEinstellen(b.Name, "Lehrling"));
            Bis(sim, 14);
            var lohn = Lohn(b, "Geselle", 600) + Lohn(b, "Lehrling", 120);
            Pruefe.Ungefaehr(lohn + b.Unterhalt * sim.Zeit.TagesFortschritt, w.VerkaufVorschau(b).Abrechnung, 1e-9);
            Ok(w, k, new BetriebVerkaufen(b.Name));
            Pruefe.Ungefaehr(lohn, b.Laufend.Personal, 1e-9);
        }),

        ("Lohn ab Einstellung: Eine Beförderung im Jahr ändert den Beginn nicht", () =>
        {
            var (sim, w, k, b) = Stadt();
            Bis(sim, 10);
            Ok(w, k, new ArbeiterEinstellen(b.Name, "Lehrling"));
            var a = b.Arbeiter[0];
            Bis(sim, 14);
            a.Erfahrung = 1e6;
            Ok(w, k, new ArbeiterBefoerdern(b.Name, a.Nummer));
            Pruefe.Gleich("Geselle", a.Arbeitskraft);
            Bis(sim, 16);
            var vorher = b.Laufend.Personal; // der Brief
            Ok(w, k, new ArbeiterEntlassen(b.Name, a.Nummer));
            Pruefe.Ungefaehr(Lohn(b, "Geselle", 360), b.Laufend.Personal - vorher, 1e-9);
        }),

        ("Lohn ab Einstellung: Mitten im Jahr gespeichert gilt der Beginn weiter; ohne Angabe (alter Spielstand) zählt das Jahr, auch wenn die Einstellung darin steht", () =>
        {
            var (sim, w, k, b) = Stadt();
            Bis(sim, 12);
            Ok(w, k, new ArbeiterEinstellen(b.Name, "Lehrling"));
            var eingestellt = b.Arbeiter[0].EingestelltUm;
            Bis(sim, 13);
            var neu = Geladen(sim, k);
            var alt = Geladen(sim, k, "LohnAb");
            Pruefe.Gleich(eingestellt, alt.B.Arbeiter[0].EingestelltUm); // Dienstzeit und Alter bleiben
            foreach (var (g, minuten) in new[] { (neu, 11 * 60), (alt, 19 * 60) })
            {
                Pruefe.Ungefaehr(Lohn(b, "Lehrling", minuten - 10 * 60), g.W.VerkaufVorschau(g.B).Abrechnung - g.B.Unterhalt * g.Sim.Zeit.TagesFortschritt, 1e-9);
                Jahr(g.Sim);
                Pruefe.Ungefaehr(Lohn(b, "Lehrling", minuten), g.B.Vorjahr!.Personal, 1e-9);
                Jahr(g.Sim);
                Pruefe.Ungefaehr(Lohn(b, "Lehrling"), g.B.Vorjahr!.Personal, 1e-9);
            }
        }),

        ("Lohn ab Einstellung: Der Beginn steht nur im Spielstand, solange er zählt – nicht bei Leuten seit Jahresbeginn und nicht nach dem Jahreswechsel", () =>
        {
            var (sim, w, k, b) = Stadt();
            w.Einstellen(b, "Geselle", 1);
            Pruefe.Wahr(!Speicherung.Speichern(sim, k).Contains("\"LohnAb\""), "seit Jahresbeginn");
            Bis(sim, 12);
            Ok(w, k, new ArbeiterEinstellen(b.Name, "Lehrling"));
            Pruefe.Wahr(Speicherung.Speichern(sim, k).Contains("\"LohnAb\""), "mittags eingestellt");
            Jahr(sim);
            Pruefe.Wahr(!Speicherung.Speichern(sim, k).Contains("\"LohnAb\""), "nach dem Jahreswechsel");
        }),

        ("Lohn ab Einstellung: Zum Jahreswechsel vor der Abrechnung – wer da eingestellt wird, kostet das alte Jahr nichts und das neue ganz; ein Verkauf zahlt das ganze alte Jahr", () =>
        {
            var (sim, w, k, b) = Stadt(Betriebsart.Wirtshaus);
            var zweite = w.BetriebEroeffnen("Zweite", Betriebsart.Giesserei, k, startkarren: "");
            w.Einstellen(zweite, "Geselle", 1);
            w.Einstellen(b, "Vorarbeiter", 1);
            b.EigenschaftSetzen(b.Arbeiter[0], "Fruehaufsteher"); // arbeitet bis 23 Uhr: die letzte Stunde rechnet erst der Jahreswechsel ab
            w.Einstellen(b, "Geselle", 1);
            Bis(sim, 22, 59);
            Verdriessen(b.Arbeiter[1]);
            var verkauf = -1.0;
            w.Meldung += m =>
            {
                if (!m.Contains("kündigt – die Laune")) return;
                verkauf = w.VerkaufVorschau(zweite).Abrechnung;
                w.Einstellen(b, "Lehrling", 1);
            };
            sim.Tick();
            Pruefe.Gleich(0, sim.Zeit.MinuteImTag);
            Pruefe.Ungefaehr(Lohn(zweite, "Geselle"), verkauf, 1e-9);
            Pruefe.Wahr(b.Belegung.ContainsKey("Lehrling") && !b.Belegung.ContainsKey("Geselle"), "getauscht");
            Pruefe.Ungefaehr(Lohn(b, "Vorarbeiter") + Lohn(b, "Geselle"), b.Vorjahr!.Personal, 1e-9);
            Pruefe.Ungefaehr(Lohn(b, "Vorarbeiter") + Lohn(b, "Lehrling") + b.Unterhalt, w.OffeneKosten(b), 1e-9);
        }),

        ("Lohn ab Einstellung: Wer selbst kündigt, bekommt den Lohn bis zu dieser Stunde ab seiner Einstellung", () =>
        {
            var (sim, w, k, b) = Stadt();
            w.Einstellen(b, "Geselle", 1);
            Bis(sim, 12);
            Ok(w, k, new ArbeiterEinstellen(b.Name, "Lehrling"));
            Bis(sim, 14, 30);
            foreach (var a in b.Arbeiter) Verdriessen(a);
            var minute = -1;
            var texte = new List<string>();
            w.Meldung += m =>
            {
                if (!m.Contains("kündigt – die Laune")) return;
                minute = sim.Zeit.MinuteImTag;
                texte.Add(m);
            };
            Bis(sim, 15, 30);
            Pruefe.Gleich(2, texte.Count);
            Pruefe.Wahr(texte.All(t => t.Contains("Lohn bis heute")), texte[0]);
            var lohn = Lohn(b, "Geselle", minute) + Lohn(b, "Lehrling", minute - 8 * 60);
            Pruefe.Ungefaehr(lohn, b.Laufend.Personal, 1e-9);
            Pruefe.Ungefaehr(lohn, k.Laufend.Personal, 1e-9);
            Jahr(sim);
            Pruefe.Ungefaehr(lohn, b.Vorjahr!.Personal, 1e-9);
        }),

        ("Lohn ab Einstellung: Neues Statut und Bankrott zahlen weiter keinen Lohn für das angefangene Jahr", () =>
        {
            var (sim, w, k, b) = Stadt();
            w.StatutAendern(Enum.GetValues<Fronstatut>().First(s => Daten.Value.Arbeitskraefte["Leibeigener"].IstErlaubt(s, b.Ort)));
            w.Einstellen(b, "Leibeigener", 1);
            w.Einstellen(b, "Lehrling", 1);
            Bis(sim, 14);
            w.StatutAendern(Enum.GetValues<Fronstatut>().First(s => !Daten.Value.Arbeitskraefte["Leibeigener"].IstErlaubt(s, b.Ort)));
            Pruefe.Gleich(1, b.Belegt);
            w.Stilllegen(k);
            Pruefe.Gleich(0, b.Belegt);
            Pruefe.Ungefaehr(0, b.Laufend.Personal, 1e-12);
        }),

        ("Lohn ab Einstellung: Wächter und Hauswächter – gleich entlassen kostet nichts, am Jahresende ab der Einstellung, im nächsten Jahr voll", () =>
        {
            var (sim, w, k, b) = Stadt();
            w.BetriebEroeffnen("Zweite", Betriebsart.Giesserei, k, startkarren: "");
            var kosten = w.Daten.Gauner!.WaechterKosten;
            Bis(sim, 21);
            Ok(w, k, new WaechterSetzen(b.Name, true));
            Ok(w, k, new HauswaechterSetzen(true));
            Ok(w, k, new WaechterSetzen(b.Name, false));
            Ok(w, k, new HauswaechterSetzen(false));
            Pruefe.Ungefaehr(0, k.Laufend.Personal, 1e-12);
            Jahr(sim);
            Bis(sim, 12);
            Ok(w, k, new WaechterSetzen(b.Name, true));
            Bis(sim, 14);
            Ok(w, k, new HauswaechterSetzen(true));
            Bis(sim, 15);
            Pruefe.Ungefaehr(kosten * 180 / Jahresminuten, w.VerkaufVorschau(b).Abrechnung - b.Unterhalt * sim.Zeit.TagesFortschritt, 1e-9);
            var neu = Geladen(sim, k);
            var alt = Geladen(sim, k, "WaechterLohnAb", "HauswaechterLohnAb"); // älterer Spielstand: beide zählen ab Jahresbeginn
            foreach (var (g, minuten) in new[] { ((Sim: sim, W: w, K: k, B: b), 660 + 540), (neu, 660 + 540), (alt, 2 * 1140) })
            {
                Jahr(g.Sim);
                Pruefe.Ungefaehr(kosten * minuten / Jahresminuten, g.K.Vorjahr!.Personal, 1e-9);
                Pruefe.Wahr(!Speicherung.Speichern(g.Sim, g.K).Contains("LohnAb"), "nach dem Jahreswechsel steht nichts mehr im Spielstand");
                Jahr(g.Sim);
                Pruefe.Ungefaehr(2 * kosten, g.K.Vorjahr!.Personal, 1e-9);
                Bis(g.Sim, 5);
                Ok(g.W, g.K, new HauswaechterSetzen(false));
                Pruefe.Ungefaehr(kosten * 60 / Jahresminuten, g.K.Laufend.Personal, 1e-9);
            }
        }),

        ("Lohn ab Einstellung: Die Rücklage nennt genau, was am Jahresabschluss fällig wird; die Lohnkosten im Jahr bleiben ein Jahresbetrag", () =>
        {
            var (sim, w, k, b) = Stadt();
            w.Einstellen(b, "Geselle", 1);
            Bis(sim, 12);
            Ok(w, k, new ArbeiterEinstellen(b.Name, "Lehrling"));
            Bis(sim, 16);
            Ok(w, k, new WaechterSetzen(b.Name, true));
            Bis(sim, 17);
            Ok(w, k, new HauswaechterSetzen(true));
            var offen = w.OffeneJahreskosten(k);
            Pruefe.Ungefaehr(offen - w.OffeneKosten(b), w.Daten.Gauner!.WaechterKosten * 360 / Jahresminuten, 1e-9);
            Pruefe.Ungefaehr(Lohn(b, "Geselle") + Lohn(b, "Lehrling"), b.Lohnkosten, 1e-9);
            Jahr(sim);
            Pruefe.Ungefaehr(offen, k.Vorjahr!.Personal + k.Vorjahr.Fixkosten, 1e-9);
        }),
    };

    /// <summary>So missmutig, dass er zur nächsten vollen Arbeitsstunde kündigt.</summary>
    static void Verdriessen(Arbeiter a)
    {
        a.Laune = 0;
        a.UnzufriedenStunden = 10_000;
    }
}
