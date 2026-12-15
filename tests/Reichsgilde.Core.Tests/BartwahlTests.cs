using System.Text.Json.Nodes;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;

// ─────────────────────────────────────────────────────────────────────────────
//  Bart und Haar aus dem Charaktereditor (H2): Bartkatalog mit fester Kennung, Regel „wer darf welchen Bart“, Bartfarbe, Spielstand.
// ─────────────────────────────────────────────────────────────────────────────

static class BartwahlTests
{
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft()));
    static readonly DateTime Zeitpunkt = new(2026, 12, 12, 12, 0, 0);

    static (Simulation Sim, Konto Spieler) Partie(NeuePartie neu) =>
        Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = 77 }, Daten.Value, neu);

    static Person Oberhaupt(Simulation sim, Konto spieler) => sim.Wirtschaft!.Familien.Von(spieler)!.Oberhaupt;

    static void Abgelehnt(NeuePartie neu, string stichwort) =>
        Pruefe.WirftMitMeldung(() => Partie(neu), stichwort);

    static readonly string[] Abgenommen =
    {
        "zwerg_vollbart_41d", "kurzbart9", "bartzopf", "gabelbart", "mensch_vollbart", "zwergin_kurz", "schnurrbart", "mensch_kurzbart",
        "kinnbart", "halbling_kurzbart", "halbling_koteletten",
        "zwergin_flaum", "zwergin_paar", "zwergin_lang",
    };

    static readonly NeuePartie Zwerg = new(Volk: Volk.Zwerg, Geschlecht: Geschlecht.Mann, Bart: "bartzopf", Bartfarbe: new Bartfarbe(60, 150),
        Gene: new Genwert[] { new("haar_helligkeit", 40), new("bartwuchs", 240) });

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Bartwahl: Katalog – die elf bisherigen und drei neuen Bärte mit fester Kennung in fester Reihenfolge, jede einmal, „kein“ ist keine Bartform", () =>
        {
            Pruefe.Gleich(string.Join(",", Abgenommen), string.Join(",", Bartkatalog.Baerte.Select(b => b.Kennung)));
            Pruefe.Gleich(Bartkatalog.Baerte.Count, Bartkatalog.Baerte.Select(b => b.Kennung).Distinct().Count());
            Pruefe.Gleich(null, Bartkatalog.Bart(Bartkatalog.KeinBart));
            Pruefe.Gleich("zwergin_kurz,zwergin_flaum,zwergin_paar,zwergin_lang", string.Join(",", Bartkatalog.Baerte.Where(b => b.Geschlecht == Geschlecht.Frau).Select(b => b.Kennung)));
        }),

        ("Bartwahl: Wer darf – Männer der Menschen, Zwerge und Halblinge und die Zwerginnen alle bisherigen Bärte (auch Zwerginnen-Kurzbart am Mann), Elben keinen", () =>
        {
            foreach (var (volk, g) in new[] { (Volk.Mensch, Geschlecht.Mann), (Volk.Zwerg, Geschlecht.Mann), (Volk.Halbling, Geschlecht.Mann), (Volk.Zwerg, Geschlecht.Frau) })
            {
                Pruefe.Gleich(g == Geschlecht.Frau ? 14 : 11, Bartkatalog.BaerteFuer(volk, g).Count);
                foreach (var b in Bartkatalog.Baerte)
                    Pruefe.Gleich(g == Geschlecht.Frau || !b.NurZwergin,
                        Bartkatalog.Verboten(Erbgutvorlage.Standard, volk, g, b.Kennung, null) is null);
            }
            foreach (var (volk, g) in new[] { (Volk.Elb, Geschlecht.Mann), (Volk.Elb, Geschlecht.Frau), (Volk.Mensch, Geschlecht.Frau),
                         (Volk.Halbling, Geschlecht.Frau), (Volk.Ork, Geschlecht.Mann), (Volk.Oger, Geschlecht.Mann) })
            {
                Pruefe.Gleich(0, Bartkatalog.BaerteFuer(volk, g).Count);
                Pruefe.Wahr(!Bartkatalog.DarfBart(volk, g), $"{volk} {g}");
                // „kein“ geht für alle
                Pruefe.Gleich(null, Bartkatalog.Verboten(Erbgutvorlage.Standard, volk, g, Bartkatalog.KeinBart, null));
            }
        }),

        ("Bartwahl: Abgelehnt – Elb-Mann, Elbin, Menschenfrau, Halblingfrau, unbekannter Bart, Farbe außerhalb; erlaubt Zwergin mit Bartzopf, Mann mit Zwerginnen-Kurzbart", () =>
        {
            Abgelehnt(new NeuePartie(Volk: Volk.Elb, Geschlecht: Geschlecht.Mann, Bart: "kurzbart9"), "Elben");
            Abgelehnt(new NeuePartie(Volk: Volk.Elb, Geschlecht: Geschlecht.Frau, Bart: "zwergin_kurz"), "Elben");
            Abgelehnt(new NeuePartie(Volk: Volk.Elb, Geschlecht: Geschlecht.Mann, Bartfarbe: new Bartfarbe(200, 10)), "Elben");
            Abgelehnt(new NeuePartie(Volk: Volk.Mensch, Geschlecht: Geschlecht.Frau, Bart: "zwergin_kurz"), "Zwerginnen");
            Abgelehnt(new NeuePartie(Volk: Volk.Halbling, Geschlecht: Geschlecht.Frau, Bart: "halbling_kurzbart"), "Zwerginnen");
            Abgelehnt(new NeuePartie(Bart: "rauschebart"), "rauschebart");
            var hell = Erbgutvorlage.Standard.Gen("haar_helligkeit")!.Grenzen(Volk.Mensch);
            Abgelehnt(new NeuePartie(Bartfarbe: new Bartfarbe(hell.Max + 1, 0)), "Helligkeit der Bartfarbe");
            Abgelehnt(new NeuePartie(Bartfarbe: new Bartfarbe(hell.Min, -1)), "Rot der Bartfarbe");
            // Haargene im Volksrahmen: bei der Menschenfrau geht für den Frauenbartwuchs nur 0.
            Abgelehnt(new NeuePartie(Geschlecht: Geschlecht.Frau, Gene: new Genwert[] { new("bartwuchs_frau", 1) }), "nur der Wert 0");
            Abgelehnt(new NeuePartie(Gene: new Genwert[] { new("bartform", 5) }), "bartform"); // die Form ist kein Gen
            // erlaubt: Zwergin mit Frauen- und Männerbart, Mann mit Zwerginnen-Kurzbart
            Partie(new NeuePartie(Volk: Volk.Zwerg, Geschlecht: Geschlecht.Frau, Bart: "zwergin_kurz"));
            Partie(new NeuePartie(Volk: Volk.Zwerg, Geschlecht: Geschlecht.Frau, Bart: "bartzopf"));
            Partie(new NeuePartie(Volk: Volk.Mensch, Geschlecht: Geschlecht.Mann, Bart: "zwergin_kurz"));
            Partie(new NeuePartie(Volk: Volk.Halbling, Bart: "zwerg_vollbart_41d"));
        }),

        ("Bartwahl: Ohne Eingabe kein Bart am Oberhaupt (null) und alles wie vorher; mit Eingabe nur Bart, Farbe und die gewählten Haargene", () =>
        {
            var (ohne, ohneSpieler) = Partie(new NeuePartie(Volk: Volk.Zwerg));
            var (mit, mitSpieler) = Partie(Zwerg);
            var a = Oberhaupt(ohne, ohneSpieler);
            var b = Oberhaupt(mit, mitSpieler);
            Pruefe.Gleich(null, a.Bart);
            Pruefe.Gleich(null, a.Bartfarbe);
            Pruefe.Gleich("bartzopf", b.Bart);
            Pruefe.Gleich(new Bartfarbe(60, 150), b.Bartfarbe);
            Pruefe.Gleich(40, b.Erbgut.SichtbarerWert("haar_helligkeit"));
            Pruefe.Gleich(240, b.Erbgut.SichtbarerWert("bartwuchs"));
            Pruefe.Gleich(a.Erbgut.SichtbarerWert("haar_rot"), b.Erbgut.SichtbarerWert("haar_rot"));
            Pruefe.Gleich(a.Erbgut.SichtbarerWert("bartform"), b.Erbgut.SichtbarerWert("bartform")); // das Gen bleibt gewürfelt
            var andere = mit.Wirtschaft!.Konten.Select(mit.Wirtschaft.Familien.Von).Where(x => x is not null).SelectMany(x => x!.Mitglieder)
                .Concat(mit.Wirtschaft.Familien.Kandidaten.Select(k => k.Person)).Where(p => p != b).ToList();
            Pruefe.Wahr(andere.Count > 0 && andere.All(p => p.Bart is null && p.Bartfarbe is null), "nur das Oberhaupt trägt Bart und Bartfarbe");
        }),

        ("Bartwahl: Speichern und Laden behält Bart und Bartfarbe; ein Spielstand ohne die Felder lädt mit null und speichert wie vorher", () =>
        {
            var (sim, spieler) = Partie(Zwerg);
            var json = Speicherung.Speichern(sim, spieler, Zeitpunkt);
            var (kopie, kopieSpieler) = Speicherung.Laden(json);
            var b = Oberhaupt(kopie, kopieSpieler);
            Pruefe.Gleich("bartzopf", b.Bart);
            Pruefe.Gleich(new Bartfarbe(60, 150), b.Bartfarbe);
            TestJson.Gleich(json, Speicherung.Speichern(kopie, kopieSpieler, Zeitpunkt));

            // Alter Stand: ohne die zwei Felder. Er lädt, die Person hat keinen Bart gewählt, und gespeichert kommt er zeichengleich zurück.
            var knoten = JsonNode.Parse(json)!;
            var entfernt = 0;
            void Entfernen(JsonNode? n)
            {
                if (n is JsonObject o)
                {
                    foreach (var name in new[] { "Bart", "Bartfarbe" })
                        if (o.ContainsKey("Geburtsjahr") && o.Remove(name)) entfernt++;
                    foreach (var (_, kind) in o) Entfernen(kind);
                }
                else if (n is JsonArray r)
                    foreach (var kind in r) Entfernen(kind);
            }
            Entfernen(knoten);
            Pruefe.Gleich(2, entfernt);
            var altJson = knoten.ToJsonString(Speicherung.Optionen);
            var (alt, altSpieler) = Speicherung.Laden(altJson);
            var c = Oberhaupt(alt, altSpieler);
            Pruefe.Gleich(null, c.Bart);
            Pruefe.Gleich(null, c.Bartfarbe);
            TestJson.Gleich(altJson, Speicherung.Speichern(alt, altSpieler, Zeitpunkt));

            // Eine kaputte Bartfarbe (ein Wert zu viel) wird beim Laden gemeldet. Über die Knoten statt über den Text,
            // denn eingerücktes JSON bricht mit Environment.NewLine um (unter Windows "\r\n").
            var kaputt = JsonNode.Parse(json)!;
            var verlaengert = 0;
            void Verlaengern(JsonNode? n)
            {
                if (n is JsonObject o)
                {
                    if (o["Bartfarbe"] is JsonArray farbe) { farbe.Insert(0, 1); verlaengert++; }
                    foreach (var (_, kind) in o) Verlaengern(kind);
                }
                else if (n is JsonArray r)
                    foreach (var kind in r) Verlaengern(kind);
            }
            Verlaengern(kaputt);
            Pruefe.Wahr(verlaengert > 0, "keine Bartfarbe im Spielstand gefunden");
            Pruefe.WirftMitMeldung(() => Speicherung.Laden(kaputt.ToJsonString(Speicherung.Optionen)), "Bartfarbe");
        }),
    };
}
