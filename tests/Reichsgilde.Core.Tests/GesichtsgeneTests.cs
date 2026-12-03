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

    /// <summary>
    /// Feste Sollwerte, gerechnet mit dem Kern und der Gen-Vorlage von 66b022fa (40 Gene): Volk, Startwert s, gewürfeltes Erbgut, dazu das Kind
    /// mit Startwert s aus den Eltern s + 1 (Vater) und s + 2 (Mutter).
    /// </summary>
    static readonly (Volk Volk, int Start, string Gewuerfelt, string Kind)[] Sollwerte =
    {
            (Volk.Mensch, 77, "856F7050727D6E6773989B777B6C87787B70707882628F6E86A77D767673AA97836B4263818B98685D7A6C787A696C52978800009E6E0B0CA8B27F655354005E6C79B09F26E1CE6C54CB0000A9987775",
                "8980926B8B7E806799766F7C9B7E7C638B79827D7B7195627383607A6C948B6C65604D737E7D8E768C946D857C5A4376746000008A711515C498576E80C3404C76525E54A58EDA7D635B00006F3D8BAE"),
            (Volk.Mensch, 4711, "6675997692827EA7748D84646D5980687A864673414E8C589A72868F74637DA890624984597791A070689489938A58655D6600006F8B0E18DFC9745F83A77083619D92902AA8090696AB00006A614C4C",
                "6D7A916472AC70AF75808F6A91618D90736D6B8B6B6B6EA3809376747A79627B8776936D6A607DA46E66798FA17E927E6F920000967005158FB05D71999A022960AAB574FB685E66B6820000944EB66F"),
            (Volk.Zwerg, 77, "3626947AAAB3A7A29ABA5B3F6A5DAFA46A617A81C4A984696E89726CA9A6C8B8B4A0708C8F989B76657D6069B2A5715ABAAE0000966A1011969F735B3D3E107A4D589C8D26E1CE6CCBF750518476716F",
                "3A33AE90BDB3B6A2BB9D3945846CA79377698985BEB689605F6C5A70A2C0AE959A97799A8D8C93808C936072B3994C7A9E8F0000846D1A1AAE874F64629658665538544AA58EDA7DCECB2485572F819F"),
            (Volk.Zwerg, 4711, "202BB499C4B7B5D79BB149315E4EAA966973577C8E9982587E5E7A80A699A2C7BF9976A96E8795A1756F7E76C4BE606B899000006B85131DC6B3695664818EA3457582802AA80906E4EB9E00524C4C4C",
                "252EAE8AABD9AADC9BA552357B55B3B8635E7691B1B0699569786C6BAAAA8BA1B8A9B6957C7385A5736C697AD0B4948199B800008F6C0A1A809E55667476123E447FA167FB685E66EFDD877F723DA76A"),
            (Volk.Elb, 77, "B09D45335B6255516B82BA9EA296645BA299565C4B38927AB4CFB7B25D5BA89B594B445CBCC25A3C5D6F6B73534A62507F750000C7A4DCDDD4D98775CFCF0534ADB5DED026E1CE6C031500001512E3E2",
                "B4AC574269616051836E98A3B8A35B4DADA0636047419771A5B2A2B65873947F46454C67BAB953447A816B7B5440456A685D0000B8A5E9E8E2CB6C7CE3FC2529B59A9E96A58EDA7D030200000F04E9F4"),
            (Volk.Elb, 4711, "95A35A486F655F7A6C7BA78F97895E4EA0AA3B59252C906AC4A4BEC45E528AA760454974A1B5535D6964867F625D555E575E0000A5B9E0ECEEE47F71E5F53D46A4C8C7C52AA809060D1000000C0BD4D4",
                "9BA6563E5C7F577D6C72B193B08F65699B9654693E3D7AA1AFBEB3B1615D778A5C507F62ABA54A61676172826B557E6E657E0000C1A6D4E8C7D9717EECEE0418A2CEE2B0FB685E66120B00001009FBE2"),
            (Volk.Halbling, 77, "20149E815159635E96B26E525C50A59A7970666C6850987DAAC5817B6360887A917F3D52676FCFAE748C838C8073675372670000BB945759A7AF735B5E5E1D7C5D68A19226E1CE6C123E00004B448583",
                "241EBC9962586F5EB3994D59725D9D8986787370635B9D749BA8697F5C7A715A7977445C6565CBB99BA2839581674670584A0000AB966B69BD994F647AA25E6A6745594FA58EDA7D15120000321995B3"),
            (Volk.Halbling, 4711, "0F17C2A3685C6F8D97AA5E465143A18D788246683741966CBA9A898F615467879A784269495FCED9847EA199928C5862464D000094AC5D6ED2C169567D928EA1528287852AA809062B3200002F2B6060",
                "121ABB92517B659198A0654A6A49ABAD726D637B57567DA9A5B47B7A6563516694867258554EBADD827B8C9D9E82867555700000B5954B6892AE5566858A2047508AA66CFB685E66362400004023BB7E"),
            (Volk.Ork, 77, "A38D8A73B4BDA29D77978B6C8376AA9F483FACB3DBC37A5F5A759A94B8B56F61CDBB293EA3AB876292AA555FCBC0C6AFCCC1A7B6B4889B9E525AE8D41212001B3A423F3526E1CE6C2D870000C9B96765",
                "A79EA286C7BDB19D987A64709D85A18D5346BBB7D6CE7F564B588098B1CF5841B5B33048A1A17E6CB9C0556ACCB5A1CFB3A6D0CAA28BB5B16844C9DC223613144526120BA58EDA7D3832000095687795"),
            (Volk.Ork, 4711, "8493A78ECEC1B0D2788E765A7767A490465089AEAAB4784E6A4AA3AAB6A94E6ED6B42E55859B808CA29C776EDBD6B5C0A0A7C68089A3A3B97D6CE0CF2631212631552E2D2AA809065F6F000090884242",
                "8B98A281B5E3A5D77882815F946EAEB3413CA8C3CAC95F8B55649492BAB8384DD0C25E44918A728FA0995F72E6CDE9D6AECA8AAAAD8A8BB03D59CEDE222A00092D58421FFB685E6677500000B5779D60"),
            (Volk.Oger, 77, "EADAB79DCED6C2BD54748864887AC8BD3930BBC1E3CD80624B66726CBDBB9181D2C0375199A2B189A6BE7882DAD1B79DD6CB8493C3973C3F6972BEA62424032E3137534926E1CE6C19730000F1E15D5B",
                "EEE7D1B3DFD5CEBD75575C6CA48AC0AC4437C8C5DFD786583C495A70B7D2775EBAB8405D9796A893CDD4788DDBC78EC1BEB1ADA7B19A5652815A9AAF3A5721243922261FA58EDA7D241E0000BD906D8B"),
            (Volk.Oger, 4711, "D4DFD7BCE5D9CEEC556B73537B68C3AF37419BBDB7C07E4F5B3B7A80BBAF6B90DBB93D6B7891AAB7B6B09A91E9E4A3B0A9B0A35D98B2445A9986B4A13E4E363E2C4A42412AA809064B5B0000B8B03838",
                "D9E2D1ADCEF8C4F0555F7C599B70CCD1322DB8D0D4D3629346556C6BBFBE546AD5C77758867D9ABBB4AD8295F2DCDDC9B8D46787BC992C515371A0B13F4503142B4E5633FB685E66633C0000DD9F9356"),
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

        ("Gesichtsgene: Die ersten 40 Gene gleichen den festen Sollwerten von 66b022fa, gewürfelt und vererbt", () =>
        {
            var v = Erbgutvorlage.Standard;
            foreach (var (volk, s, gewuerfelt, kind) in Sollwerte)
            {
                Pruefe.Gleich(gewuerfelt, Erbgut.Wuerfeln(v, s, volk).AlsText()[..160], $"{volk} {s}");
                Pruefe.Gleich(kind, Erbgut.Vererben(v, s, volk, Erbgut.Wuerfeln(v, s + 1, volk), Erbgut.Wuerfeln(v, s + 2, volk)).AlsText()[..160], $"Kind {volk} {s}");
            }
        }),

        ("Gesichtsgene: Ein Spielstand ohne die sechs Gene lädt – die alten Gene bleiben, die neuen entstehen fest, alle Würfe laufen gleich weiter", () =>
        {
            // Alle Editorgene, wie das Menü sie schickt: die alten verstellt, die sechs neuen auf der Mitte des Volkes (dort stand der Kopf vorher)
            var wahl = Kopfkatalog.Editorgene(Erbgutvorlage.Standard).Select(g =>
            {
                var (min, max) = Kopfkatalog.Spanne(g, Volk.Mensch);
                return new Genwert(g.Kennung, Neue.ContainsKey(g.Kennung) ? g.Grenzen(Volk.Mensch).Mittel : g.Index % 2 == 0 ? min : max);
            }).ToArray();
            var (sim, spieler) = Partie(new NeuePartie(Kopf: 1101, Gene: wahl));
            var ende = sim.Zeit.Jahr + 12;
            while (sim.Zeit.Jahr < ende) sim.Tick();
            var json = Speicherung.Speichern(sim, spieler, Zeitpunkt);
            var alt = OhneNeueGene(json);
            var (geladen, geladenSpieler) = Speicherung.Laden(alt);
            var vorher = Personen(sim.Wirtschaft!);
            var nachher = Personen(geladen.Wirtschaft!);
            Pruefe.Gleich(vorher.Count, nachher.Count);
            Pruefe.Wahr(nachher.Any(p => p.Vater is not null && p.Mutter is not null), "Kein Kind im Spielstand");
            var oberhaupt = nachher.Single(p => p.Kopf == 1101);
            foreach (var w in wahl) Pruefe.Gleich(w.Wert, oberhaupt.Erbgut.SichtbarerWert(w.Gen), w.Gen);
            // Das gestaltete Gesicht bleibt, alle anderen bekommen die neuen Gene wie bei der Geburt: genau das Erbgut, das sie damit von Anfang an hätten
            for (var i = 0; i < vorher.Count; i++) Pruefe.Gleich(vorher[i].Erbgut.AlsText(), nachher[i].Erbgut.AlsText(), vorher[i].Name);
            // Der ganze Spielstand ist damit zeichengleich (auch alle Würfelzähler) und bleibt es beim Weiterspielen
            Pruefe.Gleich(json, Speicherung.Speichern(geladen, geladenSpieler, Zeitpunkt));
            while (sim.Zeit.Jahr < ende + 2) { sim.Tick(); geladen.Tick(); }
            Pruefe.Gleich(Speicherung.Speichern(sim, spieler, Zeitpunkt), Speicherung.Speichern(geladen, geladenSpieler, Zeitpunkt));
        }),

        ("Gesichtsgene: Fehlende Gene beim Laden – mit gewähltem Kopf das Volksmittel sichtbar und das verdeckte Allel wie gewürfelt, ohne Kopf beide gewürfelt", () =>
        {
            var v = Erbgutvorlage.Standard;
            var vorher = Vorher();
            var gene = vorher.Gene.Select(g => g.Kennung).ToList();
            foreach (var volk in Enum.GetValues<Volk>())
                for (var start = 1; start <= 20; start++)
                {
                    var text = Erbgut.Wuerfeln(vorher, start, volk).AlsText();
                    var voll = Erbgut.Wuerfeln(v, start, volk);
                    var ohneKopf = Erbgut.AusSpielstand(v, start, volk, gene, text, null, null);
                    var mitKopf = Erbgut.AusSpielstand(v, start, volk, gene, text, null, null, freiesGesicht: true);
                    Pruefe.Gleich(voll.AlsText(), ohneKopf.AlsText(), $"{volk} {start}");
                    AlteGeneGleich(vorher, voll, mitKopf, $"{volk} {start}");
                    foreach (var kennung in Neue.Keys)
                    {
                        Pruefe.Gleich(v.Gen(kennung)!.Grenzen(volk).Mittel, mitKopf.SichtbarerWert(kennung), $"{volk} {start}: {kennung}");
                        Pruefe.Gleich(voll.VerdeckterWert(kennung), mitKopf.VerdeckterWert(kennung), $"{volk} {start}: {kennung} verdeckt");
                    }
                }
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
