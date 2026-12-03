using System.Text.Json.Nodes;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Die sechs Gesichtsgene vom 03.12.2026 (Formregler, die noch kein Gen hatten): Sie verschieben kein altes Erbgut, alte Spielstände
/// bekommen sie beim Laden, und der Charaktereditor bietet sie an. Dazu die Grenze der Hauer.
/// </summary>
static class GesichtsgeneTests
{
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft()));
    static readonly DateTime Zeitpunkt = new(2026, 12, 3, 12, 0, 0);

    /// <summary>Kennung des Gens → Formschlüssel am Kopf.</summary>
    internal static readonly Dictionary<string, string> Neue = new()
    {
        ["ohren_abstehen"] = "GR_ohr_abstehen", ["ohren_hoehe"] = "GR_ohr_hoehe", ["augen_hoehe"] = "GR_auge_hoehe",
        ["nase_spitze"] = "GR_nase_spitze", ["mund_hoehe"] = "GR_mund_hoehe", ["kinn_laenge"] = "GR_kinn_laenge",
    };

    static string Datei(string name) => Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, name);

    /// <summary>Die Vorlage ohne die sechs Gene – so, wie sie vorher war.</summary>
    static Erbgutvorlage Vorher()
    {
        var knoten = JsonNode.Parse(File.ReadAllText(Datei("erbgut.json")))!;
        var gene = knoten["gene"]!.AsArray();
        foreach (var gen in gene.Where(g => Neue.ContainsKey((string)g!["kennung"]!)).ToList()) gene.Remove(gen);
        return Erbgutvorlage.AusJson(knoten.ToJsonString());
    }

    /// <summary>Alle Allele der alten Gene gleich?</summary>
    static void AlteGeneGleich(Erbgutvorlage vorher, Erbgut alt, Erbgut neu, string wer)
    {
        foreach (var gen in vorher.Gene)
        {
            Pruefe.Gleich(alt.SichtbarerWert(gen.Kennung), neu.SichtbarerWert(gen.Kennung), $"{wer}: {gen.Kennung}");
            Pruefe.Gleich(alt.VerdeckterWert(gen.Kennung), neu.VerdeckterWert(gen.Kennung), $"{wer}: {gen.Kennung} verdeckt");
        }
    }

    static (Simulation Sim, Konto Spieler) Partie(NeuePartie neu) =>
        Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = 77 }, Daten.Value, neu);

    static List<Person> Personen(Stadtwirtschaft w) =>
        w.Konten.Select(w.Familien.Von).Where(f => f is not null).SelectMany(f => f!.Mitglieder)
            .Concat(w.Familien.Kandidaten.Select(k => k.Person)).OrderBy(p => p.Nummer).ToList();

    /// <summary>Der Spielstand, wie ihn die Fassung ohne die sechs Gene geschrieben hätte.</summary>
    static string OhneNeueGene(string json)
    {
        var stand = JsonNode.Parse(json)!;
        var familien = stand["Wirtschaft"]!["Familien"]!;
        var gene = familien["ErbgutGene"]!.AsArray().Select(g => (string)g!).ToList();
        var bleibt = Enumerable.Range(0, gene.Count).Where(i => !Neue.ContainsKey(gene[i])).ToList();
        Pruefe.Gleich(gene.Count - Neue.Count, bleibt.Count, "Gene im Spielstand");
        familien["ErbgutVersion"] = 1;
        familien["ErbgutGene"] = new JsonArray(bleibt.Select(i => (JsonNode)JsonValue.Create(gene[i])!).ToArray());
        foreach (var p in familien["Personen"]!.AsArray())
        {
            var text = (string)p!["Erbgut"]!;
            p["Erbgut"] = string.Concat(bleibt.Select(i => text.Substring(4 * i, 4)));
        }
        return stand.ToJsonString(Speicherung.Optionen);
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Gesichtsgene: Die sechs neuen Gene stehen in der Vorlage, im Editor und in der Zuordnung zu den Formschlüsseln", () =>
        {
            var v = Erbgutvorlage.Standard;
            Pruefe.Gleich(46, v.Gene.Count);
            var editor = Kopfkatalog.Editorgene(v).Select(g => g.Kennung).ToList();
            var formen = JsonNode.Parse(File.ReadAllText(Datei("editor_formschluessel.json")))!["gene"]!.AsObject();
            foreach (var (kennung, form) in Neue)
            {
                var gen = v.Gen(kennung)!;
                Pruefe.Gleich(Genart.Merkmal, gen.Art, kennung);
                Pruefe.Wahr(editor.Contains(kennung), $"{kennung} fehlt im Editor");
                Pruefe.Gleich(form, (string)formen[kennung]!["formschluessel"]!.AsArray().Single()!, kennung);
                foreach (var volk in Enum.GetValues<Volk>())
                {
                    var g = gen.Grenzen(volk);
                    Pruefe.Wahr(g.Streuung > 0 && g.Min <= g.Mittel - 2 * g.Streuung && g.Max >= g.Mittel + 2 * g.Streuung, $"{kennung}: Kurve {volk}");
                    Pruefe.Gleich((0, 255), Kopfkatalog.Spanne(gen, volk), kennung);
                }
            }
            foreach (var (kennung, _) in formen) Pruefe.Wahr(editor.Contains(kennung), $"{kennung} hat einen Formschlüssel, aber kein Editorgen");
        }),

        ("Gesichtsgene: Die neuen Gene verschieben kein Erbgut – gewürfelt und vererbt sind alle alten Gene wie ohne sie", () =>
        {
            var vorher = Vorher();
            var jetzt = Erbgutvorlage.Standard;
            Pruefe.Gleich(40, vorher.Gene.Count);
            Pruefe.Gleich(string.Join(",", vorher.Gene.Select(g => g.Kennung)), string.Join(",", jetzt.Gene.Take(40).Select(g => g.Kennung)));
            foreach (var volk in Enum.GetValues<Volk>())
                for (var start = 1; start <= 100; start++)
                {
                    Erbgut Person(Erbgutvorlage v, int s) => Erbgut.Wuerfeln(v, s, volk);
                    AlteGeneGleich(vorher, Person(vorher, start), Person(jetzt, start), $"{volk} {start}");
                    AlteGeneGleich(vorher, Erbgut.Vererben(vorher, start, volk, Person(vorher, start + 1000), Person(vorher, start + 2000)),
                        Erbgut.Vererben(jetzt, start, volk, Person(jetzt, start + 1000), Person(jetzt, start + 2000)), $"Kind {volk} {start}");
                }
        }),

        ("Gesichtsgene: Ein Spielstand ohne die sechs Gene lädt – die alten Gene bleiben, die neuen entstehen fest, alle Würfe laufen gleich weiter", () =>
        {
            var (sim, spieler) = Partie(new NeuePartie(Kopf: 1101, Gene: new Genwert[] { new("nase_laenge", 255) }));
            var ende = sim.Zeit.Jahr + 12;
            while (sim.Zeit.Jahr < ende) sim.Tick();
            var json = Speicherung.Speichern(sim, spieler, Zeitpunkt);
            var alt = OhneNeueGene(json);
            var (geladen, geladenSpieler) = Speicherung.Laden(alt);
            var vorher = Personen(sim.Wirtschaft!);
            var nachher = Personen(geladen.Wirtschaft!);
            Pruefe.Gleich(vorher.Count, nachher.Count);
            Pruefe.Wahr(nachher.Any(p => p.Vater is not null && p.Mutter is not null), "Kein Kind im Spielstand");
            // Die neuen Gene entstehen wie bei der Geburt: Es kommt genau das Erbgut heraus, das die Person mit ihnen von Anfang an hätte
            for (var i = 0; i < vorher.Count; i++) Pruefe.Gleich(vorher[i].Erbgut.AlsText(), nachher[i].Erbgut.AlsText(), vorher[i].Name);
            // Der ganze Spielstand ist damit zeichengleich (auch alle Würfelzähler) und bleibt es beim Weiterspielen
            Pruefe.Gleich(json, Speicherung.Speichern(geladen, geladenSpieler, Zeitpunkt));
            while (sim.Zeit.Jahr < ende + 2) { sim.Tick(); geladen.Tick(); }
            Pruefe.Gleich(Speicherung.Speichern(sim, spieler, Zeitpunkt), Speicherung.Speichern(geladen, geladenSpieler, Zeitpunkt));
        }),

        ("Gesichtsgene: Hauer bleiben bei Menschen, Zwergen, Elben und Halblingen im Volksrahmen, im Editor und beim Laden; Orks und Oger sind frei", () =>
        {
            var v = Erbgutvorlage.Standard;
            var hauer = v.Gen(Kopfkatalog.Hauer)!;
            string? Verboten(Volk volk, int wert) =>
                Kopfkatalog.Verboten(v, volk, Geschlecht.Mann, null, new Genwert[] { new(Kopfkatalog.Hauer, wert) }, null);
            foreach (var volk in new[] { Volk.Mensch, Volk.Zwerg, Volk.Elb, Volk.Halbling })
            {
                var g = hauer.Grenzen(volk);
                Pruefe.Gleich((g.Min, g.Max), Kopfkatalog.Spanne(hauer, volk), volk.ToString());
                Pruefe.Gleich(null, Verboten(volk, g.Mittel), volk.ToString());
                Pruefe.Wahr(Verboten(volk, g.Max + 1)?.Contains("Hauer") == true, $"{volk}: Hauer über dem Rahmen erlaubt");
                Pruefe.Wahr(Verboten(volk, 255) is not null, $"{volk}: Hauer 255 erlaubt");
            }
            foreach (var volk in new[] { Volk.Ork, Volk.Oger })
            {
                Pruefe.Gleich((0, 255), Kopfkatalog.Spanne(hauer, volk), volk.ToString());
                Pruefe.Gleich(null, Verboten(volk, 0), volk.ToString());
                Pruefe.Gleich(null, Verboten(volk, 255), volk.ToString());
            }
            try { Partie(new NeuePartie(Gene: new Genwert[] { new(Kopfkatalog.Hauer, 200) })); Pruefe.Wahr(false, "Mensch mit Hauern gestartet"); }
            catch (ArgumentException e) { Pruefe.Wahr(e.Message.Contains("Hauer"), e.Message); }

            // Ein Spielstand, in dem ein Mensch aus dem Editor schon Hauer hat: beim Laden zurück in den Rahmen, das übrige Gesicht bleibt frei
            string Text(Volk volk) => Erbgut.Wuerfeln(v, 5, volk).MitSichtbaren(new Genwert[] { new(Kopfkatalog.Hauer, 250), new("kinn", 255) }).AlsText();
            var gene = v.Gene.Select(g => g.Kennung).ToList();
            var mensch = Erbgut.AusSpielstand(v, 5, Volk.Mensch, gene, Text(Volk.Mensch), null, null, freiesGesicht: true);
            Pruefe.Gleich(0, mensch.SichtbarerWert(Kopfkatalog.Hauer));
            Pruefe.Gleich(255, mensch.SichtbarerWert("kinn"));
            var ork = Erbgut.AusSpielstand(v, 5, Volk.Ork, gene, Text(Volk.Ork), null, null, freiesGesicht: true);
            Pruefe.Gleich(250, ork.SichtbarerWert(Kopfkatalog.Hauer));
        }),
    };
}
