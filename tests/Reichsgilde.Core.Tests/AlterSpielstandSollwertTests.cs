using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Reichsgilde.Core.Speichern;

/// <summary>
/// Alte Spielstände rechnen wie auf main (niedriger Befund der Prüfung von phase5/gehtempo, 1.11.2026): Ein Spielstand von vor Datenversion 65
/// (Greybox, Herbst 1406, Datenversion 55) bringt seine Daten mit und muss Jahr für Jahr genau so weiterlaufen wie mit dem Kern auf main – die
/// Fahrzeit nach Weglänge, die gemeinsame Strecke und die Marktplätze gelten nur mit <c>logistik.weglaenge</c>. Verglichen wird der Spielstand
/// ohne die Abschnitte „Daten“ und „Karte“ (die schreibt der neue Kern mit seinen neuen, leeren Feldern; die Simulation selbst steht in
/// „Wirtschaft“). Die Sollwerte sind auf main 880e3387 gerechnet (Probe mit demselben Ablauf, 1.11.2026). Ebenso ohne „Meldungen“ (Benachrichtigungen
/// Stufe 2, 6.11.2026): der Verlauf der Meldungen ist neu, die Simulation liest ihn nie – „Wirtschaft“ bleibt bitgleich. Seit dem 11.11.2026
/// (Bart der Zwerginnen) auch ohne das Erbgut der Personen (<c>Spielstandfelder.Erbgut</c>, die Simulation liest es nie): Die Sollwerte dafür
/// sind auf main 770c374a mit demselben Ablauf gerechnet, wo die Sollwerte von main 880e3387 mit Erbgut noch galten.
/// </summary>
static class AlterSpielstandSollwertTests
{
    static readonly string[] Sollwerte =
    {
        // Ohne die Grundstücksverwaltung (OhneGrundstuecksverwaltung, 15.11.2026, „nur noch Bauzonen“): gerechnet auf main f7890512 mit demselben
        // Ablauf – dort mit der Grundstücksverwaltung noch gleich den Sollwerten ohne Erbgut von main 770c374a (12b73856…, b08c5d4a…, 9c9ad7e3…),
        // die mit Erbgut den Sollwerten von main 880e3387 glichen (32479e9e…, 258c8b4f…, b579efb5…).
        // Neu seit dem 22.12.2026 (feste Reihenfolge im Spielstand): Karrenladung und Gedächtnis der KI stehen jetzt in Textordnung. Mit beiden alten
        // Reihenfolgen galten im selben Kern noch die Werte davor (39cf5c5a…, 63f84dae…, bc830024…). Sortiert und auf 9 Nachkommastellen gerundet
        // ist der Spielstand mit alter und neuer Reihenfolge in allen drei Jahren gleich; nur im zweiten Jahr weicht etwas hinter der 9. Stelle ab
        // (ein Karren verkauft mehrere Waren in anderer Reihenfolge, die Summe rundet anders).
        // Neu festgelegt am 23.12.2026 für den Sammelstand der API-Prüfung (main f59cd9c2 + vier Zweige). Genau vier gewollte Änderungen verschieben die
        // Werte; nimmt man im selben Kern alle vier zurück, gelten in allen drei Jahren die Werte davor (7200fc28…, 93da2a52…, 28493246…):
        // – Der Lohn zählt ab der Einstellung: alle drei Jahre, die KI-Häuser stellen mitten im Jahr ein (allein: cbdc3267…, d45971e2…, 838cb3cd…).
        // – Orks und Oger werden nie als Frauen gewürfelt: alle drei Jahre, Name und Geschlecht eines Arbeiters (allein: 6d4c1bcb…, 1c0f79f4…, a7fdee3a…).
        // – „erlernt den Beruf …“ statt „das Handwerk der …“ in den Entscheidungen der KI: nur Jahr 2 (allein: 862a0bf1…).
        // – Eine zweite Klage wegen schon verurteilter Taten wird eingestellt: nur Jahr 3, Gerichtstag 1408, zwei Häuser gegen Haus Eichwald
        //   (allein: 50591672…).
        // Noch einmal neu am 23.12.2026, allein weil die KI nach Feierabend und im Umbau niemanden mehr einstellt (Nutzer): Ohne diese Regel gelten im
        // selben Kern in allen drei Jahren die Werte davor (828c7f80…, a2cafa37…, b951276e…). Es sind fünf Einstellungen: 1406 zwei Steinbrüche um
        // 20 und 21 Uhr, 1407 und 1408 je der dritte Platz einer Werkstatt in der Stunde ihres Ausbaus.
        // Noch einmal neu am 23.12.2026, allein wegen „Geleit“ statt „Eskorte“ (UI-25): Der Satz der KI beim Wechsel der Stufe steht im Spielstand.
        // Gegenprobe: nur Ki/KiRivale.cs zurückgestellt, gelten die Werte davor (63ae6db5…, cd3cc613…, 434a7cd5…).
        // Noch einmal neu am 23.12.2026, allein wegen „ohne Geleit“ statt „Geleit „Keine““ im selben Satz der KI (Schlussprüfung, Punkt 4).
        // Gegenprobe: nur Ki/KiRivale.cs und Ki/KiRivale.Schiffe.cs zurückgestellt, gelten die Werte davor (12d9ddda…, 3d59e92d…, 2ed1760a…).
        "94d028a543d0742ef946e35df9e767547da1fd912de60d8edccfd5fbf81a0763",
        "c2fece8c7203aece19f88c5d12b6cad2d266f0a07cf82f6a3004f1d3ffbef261",
        "ad057e48c2436143ad1cac9c5500f64372c6c03b1e7638d6b8777875b3bca33a",
    };

    /// <summary>
    /// Seit „nur noch Bauzonen“ (15.11.2026) werden beim Laden die Werkstätten auf Werkstattplätzen der Karte zu Grundstücken (mit der Kennung des
    /// Platzes), und Bauplätze fallen weg. Damit der Vergleich mit dem Kern davor bleibt, zählen hier weder diese beiden Arten von Grundstücken
    /// noch die Nummern (die verschieben sich durch die neuen Grundstücke) – alles Übrige an den Grundstücken wird weiter verglichen: Wohnhäuser,
    /// Leerstand, Baustellen und neu gebaute Werkstätten in ihrer Reihenfolge.
    /// </summary>
    internal static void OhneGrundstuecksverwaltung(JsonObject n)
    {
        if (n["Wirtschaft"]?["Bauen"] is not JsonObject bauen || bauen["Grundstuecke"] is not JsonArray alt) return;
        bauen.Remove("NaechsteNummer");
        var neu = new JsonArray();
        foreach (var g in alt.ToList())
        {
            var o = g!.AsObject();
            var art = (string?)o["Art"];
            alt.Remove(g);
            if (art == "Bauplatz" || art == "Werkstatt" && o["Kennung"] is not null && o["Arbeit"] is null) continue;
            o.Remove("Nummer");
            neu.Add(o);
        }
        bauen["Grundstuecke"] = neu;
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Alter Spielstand (Greybox, Herbst 1406, Datenversion 55): drei Jahre weiter bitgleich wie festgehalten (SHA-256 ohne Daten, Karte, Meldungen, Erbgut und Grundstücksverwaltung; bis 22.12.2026 wie der Kern auf main 880e3387)", () =>
        {
            var (sim, _) = Speicherung.Laden(Testdaten.Greybox1406.Value);
            Pruefe.Gleich(55, sim.Wirtschaft!.Daten.Version);
            for (var jahr = 0; jahr < Sollwerte.Length; jahr++)
            {
                var j = sim.Zeit.Jahr;
                while (sim.Zeit.Jahr == j) sim.Tick();
                var n = JsonNode.Parse(Speicherung.Speichern(sim, null, new DateTime(2026, 1, 1)))!.AsObject();
                foreach (var schluessel in n.Select(p => p.Key).ToList())
                    if (schluessel.Equals("daten", StringComparison.OrdinalIgnoreCase) || schluessel.Equals("karte", StringComparison.OrdinalIgnoreCase)
                        || schluessel.Equals("meldungen", StringComparison.OrdinalIgnoreCase))
                        n.Remove(schluessel);
                Spielstandfelder.OhneLeere(n, Spielstandfelder.Hafenziel); // neue Felder (Datenversion 73), solange sie nichts tragen
                Spielstandfelder.Ohne(n, Spielstandfelder.NurLaden); // nur fürs Laden (Datenversion 75), durchgehend ohne Wirkung
                Spielstandfelder.Ohne(n, Spielstandfelder.Erbgut); // Allele für den 3D-Kopf: die Simulation liest sie nie (Bart der Zwerginnen, 11.11.2026)
                Spielstandfelder.OhneEditorkopf(n); // Kopfform und Hautfarbe aus dem Charaktereditor, nur an Personen
                Spielstandfelder.MitAlterGenvorlage(n); // sechs Gesichtsgene (03.12.2026): nur Nummer und Genliste der Vorlage
                Spielstandfelder.Ohne(n, Spielstandfelder.Hauschronik); // die Hauschronik (Datenversion 83): die Simulation liest sie nie
                n["Format"] = 3; // Format 5 (Häuserzeilen, 21.11.2026): nur die Nummer – die Sollwerte stammen aus Format 3
                OhneGrundstuecksverwaltung(n); // nur noch Bauzonen (15.11.2026): Werkstätten auf Werkstattplätzen sind jetzt auch Grundstücke
                Spielstandfelder.Ohne(n, Spielstandfelder.Kundschaft); // Eröffnungsjahre der Bankbetriebe (Datenversion 101): mit den alten Daten ohne Wirkung
                Spielstandfelder.Ohne(n, Spielstandfelder.Startkarren); // Merkmal am geschenkten Karren (22.12.2026): nur das Feld
                Spielstandfelder.Ohne(n, Spielstandfelder.Gerichtsempfaenger); // Empfänger der Zeilen des letzten Gerichtstags (29.12.2026): nur das Feld
                Spielstandfelder.OhneKarrenkennung(n); // feste Kennung der Karren (26.12.2026): nur das Feld und der Zähler
                Spielstandfelder.MitAltenKarrennamen(n); // Karrenarten ohne Ochsen (Datenversion 99): nur die Namen und das Format
                n = Spielstandfelder.MitLumpen(n); // „Stoff“ statt „Lumpen“ (Datenversion 111): nur der Name
                n = Spielstandfelder.MitAltenBetriebsnamen(n); // der Name wächst beim Ausbau mit (23.12.2026): nur die Namen
                var ist = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(n.ToJsonString()))).ToLowerInvariant();
                if (Environment.GetEnvironmentVariable("SOLLWERTE_ZEIGEN") is not null) Console.WriteLine($"Jahr {jahr + 1}: {ist}");
                else Pruefe.Gleich(Sollwerte[jahr], ist, $"Jahr {jahr + 1} nach dem Laden");
            }
        }),
    };
}
