using System.Text.Json.Nodes;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;

// ─────────────────────────────────────────────────────────────────────────────
//  Charaktereditor, Grundlage im Kern: Kopfform, Gesichtsgene und Hautfarbe des Oberhaupts über NeuePartie.
// ─────────────────────────────────────────────────────────────────────────────

static class CharaktereditorTests
{
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft()));
    static readonly DateTime Zeitpunkt = new(2026, 12, 2, 12, 0, 0);

    static (Simulation Sim, Konto Spieler) Partie(NeuePartie neu) =>
        Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = 77 }, Daten.Value, neu);

    static Person Oberhaupt(Simulation sim, Konto spieler) => sim.Wirtschaft!.Familien.Von(spieler)!.Oberhaupt;

    static void Abgelehnt(NeuePartie neu, string stichwort)
    {
        try { Partie(neu); }
        catch (ArgumentException ex)
        {
            Pruefe.Wahr(ex.Message.Contains(stichwort), $"„{ex.Message}“ ohne „{stichwort}“");
            return;
        }
        throw new Exception($"Nicht abgelehnt ({stichwort})");
    }

    static readonly NeuePartie Gewaehlt = new(Volk: Volk.Elb, Geschlecht: Geschlecht.Frau, Kopf: 3203,
        Gene: new Genwert[] { new("nase_laenge", 255), new("ohren_spitze", 0), new("kinn", 255) }, Hautfarbe: new Hautfarbe(10, 200, 255));

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Charaktereditor: Katalog – vier Köpfe je Volk und Geschlecht, jede Kennung einmal; Gesichtsgene 0–255, Hautgene im Volksrahmen, keine anderen Gene", () =>
        {
            foreach (var volk in Enum.GetValues<Volk>())
                foreach (var g in Enum.GetValues<Geschlecht>())
                    Pruefe.Gleich(4, Kopfkatalog.KoepfeFuer(volk, g).Count);
            Pruefe.Gleich(Kopfkatalog.Koepfe.Count, Kopfkatalog.Koepfe.Select(k => k.Kennung).Distinct().Count());
            Pruefe.Gleich("3203 elb_w3", string.Join(",", Kopfkatalog.Koepfe.Where(k => k.Kennung == 3203).Select(k => $"{k.Kennung} {k.Name}")));
            var v = Erbgutvorlage.Standard;
            var gene = Kopfkatalog.Editorgene(v);
            Pruefe.Gleich(v.GeneDerArt(Genart.Merkmal).Count() + 2, gene.Count);
            Pruefe.Gleich((0, 255), Kopfkatalog.Spanne(v.Gen("nase_laenge")!, Volk.Elb));
            var haut = v.Gen("haut_ton")!;
            Pruefe.Gleich((haut.Grenzen(Volk.Elb).Min, haut.Grenzen(Volk.Elb).Max), Kopfkatalog.Spanne(haut, Volk.Elb));
        }),

        ("Charaktereditor: Ohne Eingabe bleibt jedes Erbgut wie gewürfelt; mit Eingabe ändern sich nur die gewählten sichtbaren Allele des Oberhaupts", () =>
        {
            var (ohne, ohneSpieler) = Partie(new NeuePartie(Volk: Volk.Elb, Geschlecht: Geschlecht.Frau));
            var (mit, mitSpieler) = Partie(Gewaehlt);
            var a = Oberhaupt(ohne, ohneSpieler);
            var b = Oberhaupt(mit, mitSpieler);
            var f = ohne.Wirtschaft!.Familien;
            Pruefe.Gleich(Erbgut.Wuerfeln(f.Erbgutvorlage, f.ErbgutStartwert(a.Nummer), a.Volk).AlsText(), a.Erbgut.AlsText());
            Pruefe.Gleich(3201, a.Kopf);
            Pruefe.Gleich(null, a.Hautfarbe);
            Pruefe.Gleich(3203, b.Kopf);
            Pruefe.Gleich(new Hautfarbe(10, 200, 255), b.Hautfarbe);
            foreach (var gen in a.Erbgut.Vorlage.Gene)
            {
                var wahl = Gewaehlt.Gene!.Where(g => g.Gen == gen.Kennung).Select(g => (int?)g.Wert).FirstOrDefault();
                Pruefe.Gleich(wahl ?? a.Erbgut.SichtbarerWert(gen), b.Erbgut.SichtbarerWert(gen));
                Pruefe.Gleich(a.Erbgut.VerdeckterWert(gen.Kennung), b.Erbgut.VerdeckterWert(gen.Kennung));
            }
            Pruefe.Gleich(a.Aussehen, b.Aussehen); // das gemalte Porträt bleibt
            string Andere(Simulation s, Person o) => string.Join(";", s.Wirtschaft!.Konten.Select(s.Wirtschaft.Familien.Von).Where(x => x is not null)
                .SelectMany(x => x!.Mitglieder).Concat(s.Wirtschaft.Familien.Kandidaten.Select(k => k.Person)).Where(p => p != o)
                .Select(p => $"{p.Nummer}{p.Vorname}{p.Erbgut.AlsText()}{p.Kopf}{p.Hautfarbe}"));
            Pruefe.Gleich(Andere(ohne, a), Andere(mit, b));
        }),

        ("Charaktereditor: Falsche Eingaben werden abgelehnt – Kopf eines anderen Volkes oder Geschlechts, fremde, doppelte und zu große Gene, Haut außerhalb", () =>
        {
            Abgelehnt(new NeuePartie(Kopf: 3101), "Kopf 3101");
            Abgelehnt(new NeuePartie(Kopf: 1201), "Kopf 1201");
            Abgelehnt(new NeuePartie(Gene: new Genwert[] { new("gibtsnicht", 5) }), "gibtsnicht");
            Abgelehnt(new NeuePartie(Gene: new Genwert[] { new("groesse", 120) }), "groesse");
            Abgelehnt(new NeuePartie(Gene: new Genwert[] { new("kinn", 5), new("kinn", 6) }), "doppelt");
            Abgelehnt(new NeuePartie(Gene: new Genwert[] { new("kinn", 256) }), "0 und 255");
            Abgelehnt(new NeuePartie(Gene: new Genwert[] { new("kinn", -1) }), "0 und 255");
            var ton = Erbgutvorlage.Standard.Gen("haut_ton")!.Grenzen(Volk.Mensch);
            Abgelehnt(new NeuePartie(Gene: new Genwert[] { new("haut_ton", ton.Max + 1) }), "Hautton");
            Abgelehnt(new NeuePartie(Hautfarbe: new Hautfarbe(0, 256, 0)), "Hautfarbe");
        }),

        ("Charaktereditor: Speichern und Laden behält Kopf, Haut und Gene außerhalb des Volksrahmens, nur beim Oberhaupt des Spielers; ältere Spielstände laden", () =>
        {
            var (sim, spieler) = Partie(Gewaehlt);
            var json = Speicherung.Speichern(sim, spieler, Zeitpunkt);
            var (kopie, kopieSpieler) = Speicherung.Laden(json);
            var a = Oberhaupt(sim, spieler);
            var b = Oberhaupt(kopie, kopieSpieler);
            Pruefe.Gleich(a.Erbgut.AlsText(), b.Erbgut.AlsText());
            Pruefe.Gleich(a.Kopf, b.Kopf);
            Pruefe.Gleich(a.Hautfarbe, b.Hautfarbe);
            Pruefe.Gleich(json, Speicherung.Speichern(kopie, kopieSpieler, Zeitpunkt));

            // Ohne das Feld (Spielstand von vor dem Editor, oder jede andere Person) gilt der Volksrahmen wie bisher.
            var knoten = JsonNode.Parse(json)!;
            var entfernt = 0;
            void Entfernen(JsonNode? n)
            {
                if (n is JsonObject o)
                {
                    if (o.ContainsKey("Geburtsname") || o.ContainsKey("geburtsname"))
                        foreach (var name in new[] { "Kopf", "kopf", "Hautfarbe", "hautfarbe" })
                            if (o.Remove(name)) entfernt++;
                    foreach (var (_, kind) in o) Entfernen(kind);
                }
                else if (n is JsonArray r)
                    foreach (var kind in r) Entfernen(kind);
            }
            Entfernen(knoten);
            Pruefe.Gleich(2, entfernt); // genau eine Person trägt die zwei Felder
            var (alt, altSpieler) = Speicherung.Laden(knoten.ToJsonString());
            var c = Oberhaupt(alt, altSpieler);
            Pruefe.Gleich(null, c.Kopf);
            Pruefe.Gleich(null, c.Hautfarbe);
            var grenzen = c.Erbgut.Vorlage.Gen("ohren_spitze")!.Grenzen(Volk.Elb);
            Pruefe.Gleich(grenzen.Min, c.Erbgut.SichtbarerWert("ohren_spitze"));
        }),

        ("Charaktereditor: Kinder bleiben im Volksrahmen, auch wenn ein Elternteil weit darüber liegt", () =>
        {
            var (sim, spieler) = Partie(Gewaehlt);
            var mutter = Oberhaupt(sim, spieler).Erbgut;
            for (var i = 0; i < 300; i++)
            {
                var kind = Erbgut.Vererben(mutter.Vorlage, i, Volk.Elb, null, mutter);
                foreach (var gen in mutter.Vorlage.Gene)
                {
                    var g = gen.Grenzen(Volk.Elb);
                    Pruefe.Wahr(kind.SichtbarerWert(gen) >= g.Min && kind.SichtbarerWert(gen) <= g.Max, gen.Kennung);
                    Pruefe.Wahr(kind.VerdeckterWert(gen.Kennung) >= g.Min && kind.VerdeckterWert(gen.Kennung) <= g.Max, gen.Kennung);
                }
            }
        }),

        ("Charaktereditor: Ein Kind im Spiel hat weder Kopfform noch freie Hautfarbe, sein Erbgut bleibt auch nach Speichern und Laden im Volksrahmen", () =>
        {
            var (sim, spieler) = Partie(Gewaehlt);
            var kind = sim.Wirtschaft!.Familien.KindAufnehmen(spieler, 5);
            var (kopie, kopieSpieler) = Speicherung.Laden(Speicherung.Speichern(sim, spieler, Zeitpunkt));
            var geladen = kopie.Wirtschaft!.Familien.Von(kopieSpieler)!.Mitglieder.Single(p => p.Nummer == kind.Nummer);
            Pruefe.Gleich(kind.Erbgut.AlsText(), geladen.Erbgut.AlsText());
            foreach (var k in new[] { kind, geladen })
            {
                Pruefe.Gleich(null, k.Kopf);
                Pruefe.Gleich(null, k.Hautfarbe);
                foreach (var gen in k.Erbgut.Vorlage.Gene)
                {
                    var g = gen.Grenzen(k.Volk);
                    foreach (var wert in new[] { k.Erbgut.SichtbarerWert(gen), k.Erbgut.VerdeckterWert(gen.Kennung) })
                        Pruefe.Wahr(wert >= g.Min && wert <= g.Max, gen.Kennung);
                }
            }
        }),

        ("Charaktereditor: Kaputte Hautfarbe im Spielstand wird gemeldet; eine unbekannte Kopfform lädt, zeigt die erste und bleibt gespeichert", () =>
        {
            var (sim, spieler) = Partie(Gewaehlt);
            var json = Speicherung.Speichern(sim, spieler, Zeitpunkt);
            string Mit(string feld, JsonNode wert)
            {
                var wurzel = JsonNode.Parse(json)!;
                var treffer = 0;
                void Suchen(JsonNode? n)
                {
                    if (n is JsonObject o)
                    {
                        if (o.ContainsKey("Vorname") && o.ContainsKey(feld)) { o[feld] = wert.DeepClone(); treffer++; }
                        foreach (var kind in o.Select(x => x.Value).ToList()) Suchen(kind);
                    }
                    else if (n is JsonArray a)
                        foreach (var kind in a) Suchen(kind);
                }
                Suchen(wurzel);
                Pruefe.Gleich(1, treffer);
                return wurzel.ToJsonString();
            }
            foreach (var haut in new[] { new JsonArray(1, 2), new JsonArray(1, 2, 3, 4), new JsonArray(0, 256, 0), new JsonArray(-1, 0, 0) })
            {
                var gemeldet = false;
                try { Speicherung.Laden(Mit("Hautfarbe", haut)); }
                catch (SpielstandFehler) { gemeldet = true; }
                Pruefe.Wahr(gemeldet, $"Hautfarbe {haut.ToJsonString()} angenommen");
            }
            var (geladen, geladenerSpieler) = Speicherung.Laden(Mit("Kopf", JsonValue.Create(9999)));
            var p = Oberhaupt(geladen, geladenerSpieler);
            Pruefe.Gleich(9999, p.Kopf);
            Pruefe.Gleich(3201, Kopfkatalog.KopfformVon(p).Kennung);
            Pruefe.Gleich(3203, Kopfkatalog.KopfformVon(Oberhaupt(sim, spieler)).Kennung);
            var (wieder, wiederSpieler) = Speicherung.Laden(Speicherung.Speichern(geladen, geladenerSpieler, Zeitpunkt));
            Pruefe.Gleich(9999, Oberhaupt(wieder, wiederSpieler).Kopf);
        }),

        ("Charaktereditor: Ohne den Abschnitt „dynastie“ beginnt die Partie trotzdem, mit und ohne Wahl", () =>
        {
            var knoten = JsonNode.Parse(File.ReadAllText(Datenpfad.Wirtschaft()))!.AsObject();
            Pruefe.Wahr(knoten.Remove("dynastie"), "Abschnitt dynastie fehlt");
            knoten.Remove("charakterzuege"); // verweist auf die Ausbildungen der Dynastie
            var daten = Wirtschaftsdaten.AusJson(knoten.ToJsonString());
            foreach (var neu in new[] { new NeuePartie(), Gewaehlt })
            {
                var (sim, _) = Partieaufbau.Erstellen(Partieeinstellungen.Standard, daten, neu);
                Pruefe.Wahr(!sim.Wirtschaft!.Familien.IstAktiv, "Familien aktiv");
            }
        }),

        ("Charaktereditor: Gleichheit – nichts davon wirkt in der Simulation: Nach zwei Jahren steht alles außer dem Kopf genau gleich, mit und ohne Laden", () =>
        {
            string Lauf(NeuePartie neu, bool laden)
            {
                var (sim, spieler) = Partie(neu);
                for (var t = 0; t < 2 * Reichsgilde.Core.Zeit.Spielzeit.MinutenProTag; t++)
                {
                    if (laden && t == 1500) (sim, spieler) = Speicherung.Laden(Speicherung.Speichern(sim, spieler, Zeitpunkt));
                    sim.Tick();
                }
                return Speicherung.Speichern(sim, spieler, Zeitpunkt);
            }
            Pruefe.Gleich(Lauf(Gewaehlt, false), Lauf(Gewaehlt, true));
            string OhneGesicht(string json)
            {
                json = System.Text.RegularExpressions.Regex.Replace(json, "\"[Ee]rbgut\":\\s*\"[0-9A-F]*\"", "\"\"");
                json = System.Text.RegularExpressions.Regex.Replace(json, "\"[Hh]autfarbe\":\\s*\\[[^\\]]*\\],?\\s*", "");
                return System.Text.RegularExpressions.Regex.Replace(json, "\"[Kk]opf\":\\s*\\d+", "\"\"");
            }
            Pruefe.Gleich(OhneGesicht(Lauf(Gewaehlt with { Kopf = null, Gene = null, Hautfarbe = null }, false)), OhneGesicht(Lauf(Gewaehlt, false)));
        }),
    };
}
