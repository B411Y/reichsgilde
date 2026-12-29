using Reichsgilde.Core;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

/// <summary>
/// Tests für Markt, Betriebe und Fronstatut.
/// Die Sollwerte stammen aus dem freigegebenen Wirtschaftsmodell (Dokument 03, Abschnitt 7).
/// </summary>
static class Datenpfad
{
    // Nur die unveränderten Standardvarianten merken. Mitgegebenes JSON wird immer eigens verarbeitet.
    static readonly Lazy<string> OhneJahreszeitenText = new(() => OhneTextabschnitt(Testdaten.WirtschaftJson, "jahreszeiten"));
    static readonly Lazy<string> OhneAktionspunkteText = new(() => OhneAktionspunkte(OhneJahreszeiten()));
    static readonly Lazy<string> OhneStadtText = new(() => AbschnittEntfernen(OhneJahreszeiten(), "stadt"));

    static string Ausgangstext(string? json) => json is null ? Testdaten.WirtschaftJson : TestJson.MitLf(json);

    /// <summary>Sucht game/daten/wirtschaft.json, egal von wo aus die Tests gestartet werden.</summary>
    public static string Wirtschaft()
    {
        var ordner = new DirectoryInfo(AppContext.BaseDirectory);
        while (ordner is not null)
        {
            var pfad = Path.Combine(ordner.FullName, "game", "daten", "wirtschaft.json");
            if (File.Exists(pfad)) return pfad;
            ordner = ordner.Parent;
        }
        throw new FileNotFoundException("game/daten/wirtschaft.json wurde nicht gefunden.");
    }

    /// <summary>
    /// Die Daten mit einem Versuch je Nacht um 20 Uhr und voller Chance (wie bis Datenversion 56) – für Tests einer einzelnen Tat.
    /// Die Gaunerei je Nachtstunde (gauner.nachtVersuche) prüft GaunerNachtTests.
    /// </summary>
    public static string EinVersuchJeNacht(string json) => json.Replace("\"nachtVersuche\": 4", "\"nachtVersuche\": 1").Replace("\"versuchFaktor\": 0.3333", "\"versuchFaktor\": 1");

    /// <summary>
    /// Die echten Daten ohne Abschnitt „jahreszeiten“ (Datenversion 69), als Text mit derselben Formatierung (Tests ersetzen darin Zeilen) – für
    /// Tests einer Mechanik, die im Frühling 1400 laufen und ohne Schlamm, Frühjahrsmarkt und Winter rechnen. Die Jahreszeiten prüft JahreszeitenTests.
    /// </summary>
    public static string OhneJahreszeiten(string? json = null) =>
        json is null ? OhneJahreszeitenText.Value : OhneTextabschnitt(TestJson.MitLf(json), "jahreszeiten");

    /// <summary>
    /// Die echten Daten ohne die Abschnitte „ernte“ (Datenversion 91, Erntejahr und Teuerung) und „lagen“ (Datenversion 92, braucht „ernte“), als
    /// Text mit derselben Formatierung – für Tests, die bitgleich mit dem Kern davor rechnen. Ernte und Lagen prüfen ErnteTests und LagenTests.
    /// </summary>
    public static string OhneErnte(string? json = null) => OhneTextabschnitt(OhneLagen(json), "ernte");

    /// <summary>
    /// Die echten Daten ohne „blitz.feuersteuer“ (Datenversion 96), als Text mit derselben Formatierung – für Tests, die bitgleich mit dem Kern
    /// davor rechnen (der Aufschlag ändert jeden Erlös ein wenig). Die Feuersteuer prüfen die FeuersteuerTests.
    /// </summary>
    public static string OhneFeuersteuer(string? json = null)
    {
        json = Ausgangstext(json);
        const string zeile = ",\n    \"feuersteuer\": ";
        var a = json.IndexOf(zeile, StringComparison.Ordinal);
        if (a < 0) throw new InvalidDataException("„blitz.feuersteuer“ steht nicht wie erwartet in den Daten – Datenpfad.OhneFeuersteuer anpassen.");
        var e = json.IndexOf('\n', a + 2);
        return json[..a] + json[e..];
    }

    /// <summary>
    /// Die echten Daten ohne das Ahtnentum (Datenversion 97): Gewichte und Stadtanteile wie in Datenversion 96, keine „glaube.bekenntnisse“, die drei
    /// ahtnischen Ratsherren wieder katholisch bzw. evangelisch. (Die gelosten Startglauben kennen das Ahtnentum weiter – nur wer mit Vorgabe spielt,
    /// rechnet damit wie vorher.)
    /// </summary>
    public static string OhneAhtnentum(string? json = null)
    {
        json = Ausgangstext(json);
        var ersetzen = new (string Neu, string Alt)[]
        {
            ("\"Elb\": { \"Katholisch\": 0.35, \"Evangelisch\": 0.15, \"Altahtnisch\": 0.25, \"Neuahtnisch\": 0.25 }", "\"Elb\": { \"Katholisch\": 0.7, \"Evangelisch\": 0.3 }"),
            ("\"Zwerg\": { \"Katholisch\": 0.15, \"Evangelisch\": 0.35, \"Altahtnisch\": 0.3, \"Neuahtnisch\": 0.2 }", "\"Zwerg\": { \"Katholisch\": 0.3, \"Evangelisch\": 0.7 }"),
            ("\"Halbling\": { \"Katholisch\": 0.22, \"Evangelisch\": 0.28, \"Altahtnisch\": 0.23, \"Neuahtnisch\": 0.27 }", "\"Halbling\": { \"Katholisch\": 0.45, \"Evangelisch\": 0.55 }"),
            ("\"stadt\": { \"Katholisch\": 0.41, \"Evangelisch\": 0.34, \"Altahtnisch\": 0.13, \"Neuahtnisch\": 0.12 }", "\"stadt\": { \"Katholisch\": 0.55, \"Evangelisch\": 0.45 }"),
        };
        foreach (var (neu, alt) in ersetzen)
        {
            if (!json.Contains(neu, StringComparison.Ordinal)) throw new InvalidDataException($"„{neu}“ steht nicht wie erwartet in den Daten – Datenpfad.OhneAhtnentum anpassen.");
            json = json.Replace(neu, alt, StringComparison.Ordinal);
        }
        // Nur Text ersetzen (wie die anderen Datenpfade), damit sich die Ausschnitte danach weiter finden lassen.
        const string bekenntnisse = ",\n    \"bekenntnisse\": {";
        var anfang = json.IndexOf(bekenntnisse, StringComparison.Ordinal);
        if (anfang < 0) throw new InvalidDataException("„glaube.bekenntnisse“ steht nicht wie erwartet in den Daten – Datenpfad.OhneAhtnentum anpassen.");
        var ende = json.IndexOf("\n    }", anfang + bekenntnisse.Length, StringComparison.Ordinal) + "\n    }".Length;
        json = json[..anfang] + json[ende..];
        foreach (var (name, neu, alt) in new[] { ("Thorgrim Erzhammer", "Altahtnisch", "Evangelisch"), ("Bertram Kesselflick", "Neuahtnisch", "Katholisch"), ("Ilvaris Mondtau", "Neuahtnisch", "Katholisch") })
        {
            var n = json.IndexOf($"\"name\": \"{name}\"", StringComparison.Ordinal);
            var g = n < 0 ? -1 : json.IndexOf($"\"glaube\": \"{neu}\"", n, StringComparison.Ordinal);
            if (g < 0 || g - n > 200) throw new InvalidDataException($"Ratsherr {name} steht nicht wie erwartet in den Daten – Datenpfad.OhneAhtnentum anpassen.");
            json = json[..g] + $"\"glaube\": \"{alt}\"" + json[(g + $"\"glaube\": \"{neu}\"".Length)..];
        }
        return json;
    }

    /// <summary>
    /// Die echten Daten ohne „logistik.verweilenMinuten“ (Datenversion 98): Automatisch fahrende Karren kehren am Markt sofort um wie bis Datenversion 97.
    /// Für Tests, die einen Ablauf von davor festhalten.
    /// </summary>
    public static string OhneVerweilen(string? json = null)
    {
        json = Ausgangstext(json);
        const string zeile = "\n    \"verweilenMinuten\": 20,";
        if (!json.Contains(zeile, StringComparison.Ordinal))
            throw new InvalidDataException("„logistik.verweilenMinuten“ steht nicht wie erwartet in den Daten – Datenpfad.OhneVerweilen anpassen.");
        return json.Replace(zeile, "", StringComparison.Ordinal);
    }

    /// <summary>
    /// Die echten Daten mit dem Karrentempo bis Datenversion 116 (1,0 / 0,8 / 1,3 statt 1,1 / 0,88 / 1,43). Für Tests, die einen Ablauf von davor
    /// festhalten oder einen Aufbau brauchen, in dem die Karren nicht hinterherkommen.
    /// </summary>
    public static string OhneKarrentempo(string? json = null)
    {
        json = Ausgangstext(json);
        foreach (var (neu, alt) in new[] { ("1.1", "1.0"), ("0.88", "0.8"), ("1.43", "1.3") })
        {
            var zeile = $"\n        \"tempo\": {neu}\n";
            if (json.Split(zeile).Length != 2) throw new InvalidDataException($"Das Karrentempo {neu} steht nicht wie erwartet in den Daten – Datenpfad.OhneKarrentempo anpassen.");
            json = json.Replace(zeile, $"\n        \"tempo\": {alt}\n", StringComparison.Ordinal);
        }
        return json;
    }

    /// <summary>
    /// Die echten Daten wie vor „Dieb und Geldleiher gebremst, Gardist gestärkt“ (Datenversion 101): Taschendiebe 0,009 je Stunde gefasst (Stufen 1; 0,8; 0,6),
    /// Ausfall der Stadtkunden 0,2 × 0,1, Wechselgebühr 0,0095, ohne Kundschaft, Sold der Wache 0,9 je Minute. Für Tests, die einen Ablauf von davor festhalten.
    /// </summary>
    public static string OhneBremseDiebGeldleiher(string? json = null)
    {
        json = Ausgangstext(json);
        foreach (var (neu, alt) in new[]
                 {
                     ("\"fangJeStunde\": 0.03, \"fangJeStufe\": [ 1, 0.33, 0.2 ]", "\"fangJeStunde\": 0.009, \"fangJeStufe\": [ 1, 0.8, 0.6 ]"),
                     ("\"ausfall\": { \"chance\": 0.3, \"anteil\": 0.2 },", "\"ausfall\": { \"chance\": 0.2, \"anteil\": 0.1 },"),
                     ("\"gebuehr\": 0.0082, \"bedarfSchreiber\"", "\"gebuehr\": 0.0095, \"bedarfSchreiber\""),
                     ("\"sold\": { \"jeMinute\": 0.92, ", "\"sold\": { \"jeMinute\": 0.9, "),
                     ("\n    \"kundschaft\": { \"start\": 0.5, \"jeJahr\": 0.1 },", ""),
                 })
        {
            if (!json.Contains(neu, StringComparison.Ordinal))
                throw new InvalidDataException($"„{neu}“ steht nicht wie erwartet in den Daten – Datenpfad.OhneBremseDiebGeldleiher anpassen.");
            json = json.Replace(neu, alt, StringComparison.Ordinal);
        }
        return json;
    }

    /// <summary>Die echten Daten ohne Abschnitt „lagen“ (Datenversion 92): nur die Ernte, wie in Datenversion 91 (mit deren Werten aus „ernte“).</summary>
    public static string OhneLagen(string? json = null) => OhneTextabschnitt(Ausgangstext(json), "lagen");

    private static string OhneTextabschnitt(string json, string name)
    {
        var anfang = $"\n  \"{name}\": {{";
        var a = json.IndexOf(anfang, StringComparison.Ordinal);
        if (a < 0)
            return System.Text.Json.Nodes.JsonNode.Parse(json)![name] is null ? json
                : throw new InvalidDataException($"Abschnitt „{name}“ steht nicht wie erwartet in den Daten – Datenpfad anpassen.");
        var e = json.IndexOf("\n  },", a, StringComparison.Ordinal);
        if (e < 0) throw new InvalidDataException($"Ende des Abschnitts „{name}“ nicht gefunden.");
        var ohne = json[..a] + json[(e + "\n  },".Length)..];
        if (System.Text.Json.Nodes.JsonNode.Parse(ohne)![name] is not null) throw new InvalidDataException($"„{name}“ nicht entfernt.");
        return ohne;
    }

    /// <summary>
    /// Die Daten mit laufendem Schiffshandel (<c>schiffshandel.aktiv: true</c> statt false, Datenversion 70 „Hafen ruht“) – für die Tests der
    /// Schiffe, die so weiter wie vor dem Schalter rechnen. Den ruhenden Hafen prüft HafenRuhtTests.
    /// </summary>
    public static string MitSchiffshandel(string? json = null)
    {
        json = Ausgangstext(json);
        const string aus = "\"schiffshandel\": {\n    \"aktiv\": false,", an = "\"schiffshandel\": {\n    \"aktiv\": true,";
        if (json.Contains(an, StringComparison.Ordinal)) return json;
        return json.Contains(aus, StringComparison.Ordinal) ? json.Replace(aus, an)
            : throw new InvalidDataException("Schalter „schiffshandel.aktiv“ steht nicht wie erwartet in den Daten – Datenpfad.MitSchiffshandel anpassen.");
    }

    /// <summary>
    /// Die Daten ohne Karren zum Hafen (<c>schiffshandel.karrenZumHafen</c> false, Datenversion 73): Die Karren fahren nur zu den Marktplätzen,
    /// wie bis Datenversion 72 – für Tests, die bitgleich mit dem Stand davor rechnen, und für den Vergleich in <c>messen hafen --ohne-hafenziel</c>.
    /// </summary>
    public static string OhneHafenziel(string? json = null)
    {
        // (als Text, damit die Form der Datei bleibt und MitSchiffshandel danach noch greift)
        json = Ausgangstext(json);
        const string an = "\"karrenZumHafen\": true", aus = "\"karrenZumHafen\": false";
        if (json.Contains(an, StringComparison.Ordinal)) return json.Replace(an, aus);
        return System.Text.Json.Nodes.JsonNode.Parse(json)!["schiffshandel"]?["karrenZumHafen"] is null || json.Contains(aus, StringComparison.Ordinal) ? json
            : throw new InvalidDataException("Schalter „schiffshandel.karrenZumHafen“ steht nicht wie erwartet in den Daten – Datenpfad.OhneHafenziel anpassen.");
    }

    /// <summary>
    /// Die Daten ohne Räume im Wohnhaus (<c>wohnen.raeume</c>, Datenversion 87): Jedes Haus hat jeden Raum, wie bis Datenversion 86 – für Tests
    /// der Gaunerei, Erpressung und Aktivitäten, deren Häuser im Fachwerkhaus wohnen. Die Räume selbst prüft <c>WohnhausRaeumeTests</c>.
    /// (Als Text, damit die Form der Datei bleibt und spätere Ersetzungen noch greifen.)
    /// </summary>
    public static string OhneRaeume(string? json = null)
    {
        json = Ausgangstext(json);
        var start = json.IndexOf("\"raeume\": {", StringComparison.Ordinal);
        if (start < 0) return json;
        var komma = json.LastIndexOf(',', start);
        var tiefe = 0;
        for (var i = json.IndexOf('{', start); i < json.Length; i++)
        {
            if (json[i] == '{') tiefe++;
            else if (json[i] == '}' && --tiefe == 0) return json[..komma] + json[(i + 1)..];
        }
        throw new InvalidDataException("Abschnitt „wohnen.raeume“ ist nicht geschlossen – Datenpfad.OhneRaeume anpassen.");
    }

    /// <summary>Die Daten mit diesem Handgeld (<c>personal.handgeld</c>, Datenversion 73; 0 = keins, wie bis Datenversion 72).</summary>
    public static string MitHandgeld(string? json, double handgeld)
    {
        // (als Text, damit die Form der Datei bleibt): den Wert ersetzen oder nach „startJeBetrieb“ einfügen
        json = Ausgangstext(json);
        var wert = handgeld.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var treffer = System.Text.RegularExpressions.Regex.Match(json, "\"handgeld\": [0-9.]+");
        if (treffer.Success) return json.Remove(treffer.Index, treffer.Length).Insert(treffer.Index, $"\"handgeld\": {wert}");
        const string anker = "\"startJeBetrieb\": 1,";
        return json.Contains(anker, StringComparison.Ordinal) ? json.Replace(anker, $"{anker} \"handgeld\": {wert},")
            : throw new InvalidDataException("„personal.startJeBetrieb“ steht nicht wie erwartet in den Daten – Datenpfad.MitHandgeld anpassen.");
    }

    /// <summary>Die Daten wie bis Datenversion 72: ohne Karren zum Hafen und ohne Handgeld.</summary>
    public static string WieVorHafenziel(string? json = null) => MitHandgeld(OhneHafenziel(json), 0);

    /// <summary>
    /// Die Werte wie bis Datenversion 75, vor den Völkerboni ±3 % (Datenversion 76, Entscheidung des Nutzers 9.11.2026): Die Völkerboni der
    /// Berufe mit Ware sind ±5 % (jetzt ±3 %), das Vermächtnis ist 0,35 (jetzt 0,2) – für die Vergleiche mit Sollwerten älterer Kerne.
    /// </summary>
    public static string WieVorVoelkerbonusDrei(string? json = null)
    {
        json = Ausgangstext(json);
        string Ersetzen(string text, string alt, string neu) => text.Contains(alt, StringComparison.Ordinal) ? text.Replace(alt, neu)
            : throw new InvalidDataException($"„{alt}“ steht nicht wie erwartet in den Daten – Datenpfad.WieVorVoelkerbonusDrei anpassen.");
        foreach (var (alt, neu) in VoelkerbonusDrei) json = Ersetzen(json, neu, alt);
        return Ersetzen(json, "\"vermaechtnis\": 0.2,", "\"vermaechtnis\": 0.35,");
    }

    /// <summary>Die Völkerboni der Berufe mit Ware bis Datenversion 75 und ab 76 (Text in wirtschaft.json).</summary>
    public static readonly (string Alt, string Neu)[] VoelkerbonusDrei =
    {
        ("\"Schmied\":  { \"werkstatt\": \"Giesserei\",  \"umland\": \"Mine\",          \"voelker\": { \"Zwerg\": 0.05, \"Halbling\": -0.05 }",
         "\"Schmied\":  { \"werkstatt\": \"Giesserei\",  \"umland\": \"Mine\",          \"voelker\": { \"Zwerg\": 0.03, \"Halbling\": -0.03 }"),
        ("\"Tischler\": { \"werkstatt\": \"Tischlerei\", \"umland\": \"Holzfaellerei\", \"voelker\": { \"Mensch\": 0.05 }",
         "\"Tischler\": { \"werkstatt\": \"Tischlerei\", \"umland\": \"Holzfaellerei\", \"voelker\": { \"Mensch\": 0.03 }"),
        ("\"Steinmetz\": { \"werkstatt\": \"Maurerei\", \"umland\": \"Steinbruch\", \"voelker\": { \"Zwerg\": 0.05, \"Elb\": -0.05 }",
         "\"Steinmetz\": { \"werkstatt\": \"Maurerei\", \"umland\": \"Steinbruch\", \"voelker\": { \"Zwerg\": 0.03, \"Elb\": -0.03 }"),
        ("\"Alchimist\": { \"werkstatt\": \"Tinkturei\", \"umland\": \"Kraeutergarten\", \"voelker\": { \"Elb\": 0.05 }",
         "\"Alchimist\": { \"werkstatt\": \"Tinkturei\", \"umland\": \"Kraeutergarten\", \"voelker\": { \"Elb\": 0.03 }"),
        ("\"Wirt\": { \"werkstatt\": \"Schaenke\", \"umland\": \"Bauernhof\", \"voelker\": { \"Halbling\": 0.05 }",
         "\"Wirt\": { \"werkstatt\": \"Schaenke\", \"umland\": \"Bauernhof\", \"voelker\": { \"Halbling\": 0.03 }"),
        ("\"Prediger\": { \"werkstatt\": \"Kirche\", \"umland\": \"Klosterhof\", \"voelker\": { \"Elb\": 0.05 }",
         "\"Prediger\": { \"werkstatt\": \"Kirche\", \"umland\": \"Klosterhof\", \"voelker\": { \"Elb\": 0.03 }"),
        ("\"Parfumeur\": { \"werkstatt\": \"Siederei\", \"umland\": \"Duftgarten\", \"voelker\": { \"Elb\": 0.05, \"Zwerg\": -0.05 }",
         "\"Parfumeur\": { \"werkstatt\": \"Siederei\", \"umland\": \"Duftgarten\", \"voelker\": { \"Elb\": 0.03, \"Zwerg\": -0.03 }"),
    };

    /// <summary>
    /// Die Werte wie in Datenversion 112, vor dem Balancing 5 (Datenversion 113): Waren des Predigers 2 statt 5 % teurer als bis 111, Ablass 120 Gulden +
    /// ein Viertel vom Wert der Tat, Taschendiebe 1,16 Gulden je Minute.
    /// </summary>
    public static string WieVorBalancing5(string? json = null)
    {
        json = Ausgangstext(json);
        string Ersetzen(string alt, string neu) => json!.Split(alt).Length == 2 ? json.Replace(alt, neu)
            : throw new InvalidDataException($"„{alt}“ steht nicht genau einmal in den Daten – Datenpfad.WieVorBalancing5 anpassen.");
        foreach (var (ware, neu, alt) in new[]
                 { ("Papier", 38, 36), ("Kerze", 82, 79), ("Lehrschrift", 176, 171), ("Hetzschrift", 194, 188), ("Psalter", 314, 304), ("Stundenbuch", 519, 503), ("Reliquiar", 303, 294) })
        {
            var r = new System.Text.RegularExpressions.Regex($"(\"{ware}\": \\{{\\s*\"typ\": \"[^\"]*\",\\s*\"grundpreis\": ){neu},");
            json = r.Count(json) == 1 ? r.Replace(json, "${1}" + alt + ",") : throw new InvalidDataException($"Der Preis von {ware} steht nicht wie erwartet in den Daten – Datenpfad.WieVorBalancing5 anpassen.");
        }
        json = Ersetzen("\"ablass\": { \"grundpreis\": 80, \"anteilTat\": 0.15 }", "\"ablass\": { \"grundpreis\": 120, \"anteilTat\": 0.25 }");
        return Ersetzen("\"beuteJeMinute\": 1.12,", "\"beuteJeMinute\": 1.16,");
    }

    /// <summary>
    /// Die Werte wie bis Datenversion 111, vor dem Balancing 4 (Datenversion 112): Waren des Tischlers 3 % und des Predigers 2 % billiger, Ablass 250
    /// Gulden + halber Wert der Tat, volle Amtsgehälter – für die Vergleiche mit Sollwerten älterer Kerne. Nimmt Balancing 5 zuerst zurück.
    /// </summary>
    public static string WieVorBalancing4(string? json = null)
    {
        json = WieVorBalancing5(json); // Text statt JSON-Baum: Die Vergleiche ersetzen danach weitere Zeilen und brauchen die Formatierung
        string Ersetzen(string muster, string neu, int anzahl = 1)
        {
            var r = new System.Text.RegularExpressions.Regex(muster);
            return r.Count(json!) == anzahl ? r.Replace(json!, neu)
                : throw new InvalidDataException($"„{muster}“ steht nicht wie erwartet in den Daten – Datenpfad.WieVorBalancing4 anpassen.");
        }
        foreach (var (ware, preis) in new[]
                 {
                     ("Holzzapfen", 40), ("Schemel", 122), ("Truhe", 179), ("Gehstock", 81), ("Armbrust", 211), ("Schrank", 335), ("Prunktruhe", 417),
                     ("Kerze", 78), ("Lehrschrift", 168), ("Hetzschrift", 185), ("Psalter", 299), ("Stundenbuch", 494), ("Reliquiar", 289),
                 })
            json = Ersetzen($"(\"{ware}\": \\{{\\s*\"typ\": \"[^\"]*\",\\s*\"grundpreis\": )[0-9.]+", "${1}" + preis);
        json = Ersetzen("\"ablass\": \\{ \"grundpreis\": [0-9.]+, \"anteilTat\": [0-9.]+ \\}", "\"ablass\": { \"grundpreis\": 250, \"anteilTat\": 0.5 }");
        foreach (var (stufe, einkommen, aemter) in new[] { (4, 800, 1), (3, 500, 2), (2, 300, 2), (1, 150, 2) })
            json = Ersetzen($"(\"stufe\": {stufe},\\s*\"vorgesetzt\": [^,]*,\\s*\"einkommen\": )[0-9.]+", "${1}" + einkommen, aemter);
        return json;
    }

    /// <summary>
    /// Die Werte wie bis Datenversion 74, vor dem Balancing nach dem Handgeld (Datenversion 75): Taschendiebe werden mit 0,012 je Stunde gefasst
    /// (0,009 bis Datenversion 100, seit 101 0,03 mit den Stufen 1; 0,33; 0,2), Moschusduft kostet 226 und Fechterduft 215 (jetzt 220 und 210), das Vermächtnis ist 0,2 und die Völkerboni der Berufe mit
    /// Ware ±5 % (beides wie bis Datenversion 75, <see cref="WieVorVoelkerbonusDrei"/>) – für die Vergleiche mit Sollwerten älterer Kerne.
    /// </summary>
    public static string WieVorBalancingHandgeld(string? json = null)
    {
        json = WieVorVoelkerbonusDrei(json);
        string Ersetzen(string text, string alt, string neu) => text.Contains(alt, StringComparison.Ordinal) ? text.Replace(alt, neu)
            : throw new InvalidDataException($"„{alt}“ steht nicht wie erwartet in den Daten – Datenpfad.WieVorBalancingHandgeld anpassen.");
        json = json.Replace("\"fangJeStunde\": 0.009, \"fangJeStufe\": [ 1, 0.8, 0.6 ]", "\"fangJeStunde\": 0.03, \"fangJeStufe\": [ 1, 0.33, 0.2 ]"); // auch nach OhneBremseDiebGeldleiher
        json = Ersetzen(json, "\"fangJeStunde\": 0.03, \"fangJeStufe\": [ 1, 0.33, 0.2 ]", "\"fangJeStunde\": 0.012, \"fangJeStufe\": [ 1, 0.8, 0.6 ]");
        json = Ersetzen(json, "\"vermaechtnis\": 0.35,", "\"vermaechtnis\": 0.2,");
        json = Ersetzen(json, "\"Moschusduft\": {\n      \"typ\": \"Fertigprodukt\",\n      \"grundpreis\": 220,", "\"Moschusduft\": {\n      \"typ\": \"Fertigprodukt\",\n      \"grundpreis\": 226,");
        return Ersetzen(json, "\"Fechterduft\": {\n      \"typ\": \"Fertigprodukt\",\n      \"grundpreis\": 210,", "\"Fechterduft\": {\n      \"typ\": \"Fertigprodukt\",\n      \"grundpreis\": 215,");
    }

    /// <summary>Die Karte game/karten/&lt;kennung&gt;.json (neben game/daten/).</summary>
    public static string Karte(string kennung) =>
        Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(Wirtschaft()))!, "karten", kennung + ".json");

    /// <summary>
    /// Die echten Daten ohne Aktionspunkte – für Tests, die eine Mechanik (Rat, Gericht …) mit vielen Zügen
    /// im selben Jahr prüfen. Die AP-Regeln selbst prüfen die AktionspunkteTests.
    /// </summary>
    public static string OhneAktionspunkte(string? json = null) =>
        json is null ? OhneAktionspunkteText.Value : AbschnittEntfernen(json, "aktionspunkte");

    static string AbschnittEntfernen(string json, string name)
    {
        var knoten = System.Text.Json.Nodes.JsonNode.Parse(json,
            documentOptions: new System.Text.Json.JsonDocumentOptions { CommentHandling = System.Text.Json.JsonCommentHandling.Skip, AllowTrailingCommas = true })!;
        knoten.AsObject().Remove(name);
        return knoten.ToJsonString();
    }

    /// <summary>
    /// Die echten Daten ohne Abschnitt „stadt“: Die Nachfrage ist fest wie in „waren“ (Einwohnerfaktor 1, die Bezugsstadt mit vier Häusern) –
    /// für Proben mit nur einem oder zwei Häusern, die die Referenzwerte des Wirtschaftsmodells nachrechnen. Ohne Jahreszeiten (die Referenzwerte
    /// gelten für ein Jahr ohne Winter, Ernte und Festmarkt).
    /// </summary>
    public static string OhneStadt() => OhneStadtText.Value;
}

static class WirtschaftTests
{
    // Die Referenzwerte (Abschnitt 7 und 9 des Wirtschaftsmodells) gelten in der Bezugsstadt: Nachfrage wie in den Daten.
    // Die Proben hier haben nur ein oder zwei Häuser – mit dem Abschnitt „stadt“ wäre ihre Stadt kleiner (PR #177).
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusJson(Datenpfad.OhneStadt()));

    static Simulation NeueSimulation(Fronstatut statut = Fronstatut.Bestienfron, int startwert = 1400) =>
        new(Partieeinstellungen.Standard with { StartStatut = statut, Zufallsstartwert = startwert, Siegbedingung = Siegbedingung.Endlos },
            wirtschaftsdaten: Daten.Value);

    static void JahreSimulieren(Simulation sim, int jahre)
    {
        for (var i = 0; i < jahre * Spielzeit.MinutenProTag; i++)
            sim.Tick();
    }

    /// <summary>
    /// Durchschnittlicher Jahresgewinn der Jahre 2 bis 21.
    /// • Das erste Jahr wird übersprungen, weil der Markt erst „einschwingt" (das Verkaufsfenster ist leer).
    /// • Über 20 Jahre wird gemittelt, weil Waren in Fuhren verkauft werden und Fuhren über den
    ///   Jahreswechsel laufen. Einzelne Jahre schwanken deshalb stark, der Durchschnitt nicht.
    /// </summary>
    static (double Gewinn, double Schaden) MittlererGewinn(Simulation sim, Konto konto)
    {
        const int jahre = 20;
        JahreSimulieren(sim, 1);
        double gewinn = 0, schaden = 0;
        for (var j = 0; j < jahre; j++)
        {
            JahreSimulieren(sim, 1);
            gewinn += konto.Vorjahr!.Gewinn;
            schaden += konto.Vorjahr!.Schaden;
        }
        return (gewinn / jahre, schaden / jahre);
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        // ── Daten ───────────────────────────────────────────────────────────
        ("Wirtschaftsdaten: game/daten/wirtschaft.json wird geladen und ist gültig", () =>
        {
            var d = Daten.Value;
            Pruefe.Gleich(63, d.Waren.Count); // 9 Schmied, 8 Tischler, 9 Steinmetz, 9 Alchimist (mit Kräuterschnaps), 9 Wirt, 9 Prediger, 9 Parfumeur, Gold (nur Handel)
            Pruefe.Gleich(14, d.Arbeitskraefte.Count); // ab PR #224 drei Stufen je Laufbahn (Werkstatt, Umland, Diebe, Wache), dazu Ork und Leibeigener
            Pruefe.Gleich(112.0, d.Waren["Silberring"].Grundpreis); // 90 × 1,28 seit PR #177, −2,5 % seit Balancing 3
            Pruefe.Gleich(42.0, d.ZutatenZumGrundpreis("Silberring"));
            Pruefe.Gleich(true, d.Arbeitskraefte["Ork"].IstErlaubt(Fronstatut.Bestienfron, Arbeitsort.Umland));
            Pruefe.Gleich(false, d.Arbeitskraefte["Ork"].IstErlaubt(Fronstatut.Bestienfron, Arbeitsort.Werkstatt));
        }),

        ("Wirtschaftsdaten: Fehler werden gesammelt und verständlich gemeldet", () =>
        {
            const string json = """
                { "waren": { "Ring": { "grundpreis": 10, "zeit": 5, "nachfrage": 10, "npcAnteil": 1.2, "zutaten": { "Gold": 1 } } } }
                """;
            try
            {
                Wirtschaftsdaten.AusJson(json);
                throw new Exception("Es wurde ein Fehler erwartet.");
            }
            catch (WirtschaftsdatenFehler f)
            {
                Pruefe.Gleich(true, f.Fehler.Count >= 2, $"{f.Fehler.Count} Fehler"); // dazu fehlt der Abschnitt "logistik"
                Pruefe.Gleich(true, f.Message.Contains("Gold"));
                Pruefe.Gleich(true, f.Message.Contains("npcAnteil"));
            }
        }),

        ("Wirtschaftsdaten: kaputtes JSON nennt die Zeile", () =>
        {
            try
            {
                Wirtschaftsdaten.AusJson("{\n  \"waren\": {\n    \"Eisen\": { \"grundpreis\": 12,, }\n  }\n}");
                throw new Exception("Es wurde ein Fehler erwartet.");
            }
            catch (WirtschaftsdatenFehler f)
            {
                Pruefe.Gleich(true, f.Message.Contains("Zeile 3"), "Meldung: " + f.Message);
            }
        }),

        // ── Markt ───────────────────────────────────────────────────────────
        ("Markt: ausgeglichenes Angebot ergibt den Grundpreis, doppeltes etwa 71 %", () =>
        {
            var markt = new Markt(Daten.Value);
            var ring = markt["Silberring"];
            var gp = ring.Grundpreis;
            Pruefe.Ungefaehr(gp * Math.Sqrt(150.0 / 105), ring.Preis, 0.01); // nur NPC-Angebot: knapp
            ring.Verkaufen(45);                                               // 105 + 45 = 150 = Nachfrage
            Pruefe.Ungefaehr(gp, ring.Preis, 0.01);
            ring.Verkaufen(150);                                              // Angebot 300 = doppelt
            Pruefe.Ungefaehr(gp * Math.Sqrt(0.5), ring.Preis, 0.01);
        }),

        ("Markt: Preis bleibt in den Grenzen (50 % bis 200 %)", () =>
        {
            var markt = new Markt(Daten.Value);
            markt["Dolch"].Verkaufen(5000);
            Pruefe.Ungefaehr(markt["Dolch"].Grundpreis * 0.5, markt["Dolch"].Preis, 0.01);
        }),

        ("Markt: Verkäufe zählen genau 19 Spielstunden lang (04–23 Uhr = ein Jahr)", () =>
        {
            var markt = new Markt(Daten.Value);
            markt["Eisen"].Verkaufen(60);
            for (var h = 0; h < Spielzeit.StundenProTag; h++) markt.NeueStunde(); // genau 19 Stunden später
            Pruefe.Gleich(60.0, markt["Eisen"].SpielerAngebotImJahr);
            for (var m = 0; m < 30; m++) markt.NeueMinute();        // eine halbe Stunde darüber hinaus
            Pruefe.Ungefaehr(30.0, markt["Eisen"].SpielerAngebotImJahr, 0.001);
            markt.NeueStunde();                                     // 20 Stunden später
            Pruefe.Gleich(0.0, markt["Eisen"].SpielerAngebotImJahr);
        }),

        ("Arbeitszeit: 08:00 bis 20:00 Uhr = 720 Minuten pro Spieljahr", () =>
        {
            var w = NeueSimulation().Wirtschaft!;
            var minuten = 0;
            for (var m = 0; m < Spielzeit.MinutenProTag; m++)
                if (w.IstArbeitszeit(new Spielzeit(m))) minuten++;
            Pruefe.Gleich(720, minuten);
            static Spielzeit Um(int h, int m = 0) => new(h * 60 + m - Spielzeit.TagesbeginnMinute);
            Pruefe.Gleich(false, w.IstArbeitszeit(Um(7, 59)));
            Pruefe.Gleich(true, w.IstArbeitszeit(Um(8)));
            Pruefe.Gleich(true, w.IstArbeitszeit(Um(19, 59)));
            Pruefe.Gleich(false, w.IstArbeitszeit(Um(20)));
        }),

        ("Markt: Ohne Spieler-Mine ist Eisen knapp (NPC deckt 90 %), eine Mine senkt den Preis", () =>
        {
            var markt = new Markt(Daten.Value);
            Pruefe.Ungefaehr(12 * Math.Sqrt(600.0 / 540), markt["Eisen"].Preis, 0.001); // ≈ 12,65
            markt["Eisen"].Verkaufen(60);                                               // eine Jahresförderung
            Pruefe.Ungefaehr(12, markt["Eisen"].Preis, 0.001);
        }),

        // ── Betriebe: Referenzwerte ─────────────────────────────────────────
        // Herkunft der Zahlen (siehe Dokument „Wirtschaftsmodell"):
        //   • Rechner (Grundpreis-Zutaten, stückweiser Verkauf):    Gießerei 878, Rivale 627, Mine A 1.139
        //   • Simulation Phase 2a (Marktpreis-Zutaten, Sofortverkauf): 812 / 570 / 1.139
        //   • Simulation mit Lager & Karren (diese Tests):           848 / 611 / 947 (inkl. Banditen)
        // Fuhrenverkauf erzielt etwas bessere Preise (das 24-h-Fenster zählt vor einer Fuhre weniger
        // Angebot); die Mine verliert Ware an Banditen. Die Tests sichern diese Werte gegen ungewollte
        // Änderungen ab (±5 %).
        //   • Balancing 1 (PR #177): Fertigwaren des Schmieds × 1,28 (Silberring 90 → 115), damit ein Betrieb in etwa
        //     10 Jahren Bürger wird (Z2) – Gießerei 848 → 1.551, Lehrling 289 → 543, Konkurrenz 649 → 1.317; Z1 ist dafür
        //     auf 1.300–1.700 angehoben (Entscheidung des Nutzers vom 22.10.2026). Die Grube bleibt bei 947 / 1.365.
        //   • Balancing 3: Schmied-Waren −2,5 % (Silberring 115 → 112), der Schmied lag 16 % über dem Mittel – Gießerei 1.551 → 1.455,
        //     mit zwei Lehrlingen 1.094 → 1.029, Konkurrenz 1.317 → 1.207 (alle Ziele Z1 weiter erfüllt).
        ("Gießerei allein, 2 Gesellen, Silberring: Gewinn ≈ 1.455 Gulden/Jahr", () =>
        {
            var sim = NeueSimulation();
            var w = sim.Wirtschaft!;
            var konto = w.KontoEroeffnen("Spieler");
            var g = w.BetriebEroeffnen("Gießerei", Betriebsart.Giesserei, konto);
            w.Einstellen(g, "Geselle", 2);
            Pruefe.Ungefaehr(1455, MittlererGewinn(sim, konto).Gewinn, 0.05);
        }),

        // Personal wie in Gilde 1 (PR #224): Die Partie beginnt mit zwei Lehrlingen – das ist das neue Z1 (Entscheidung des Nutzers vom
        // 28.10.2026: das Ziel fürs erste Jahr senken statt mehr Startgeld).
        ("Z1 (PR #224): Gießerei allein, 2 Lehrlinge wie zum Partiestart, Silberring: Gewinn ≈ 1.029 Gulden/Jahr (Ziel 900–1.300)", () =>
        {
            var sim = NeueSimulation();
            var w = sim.Wirtschaft!;
            var konto = w.KontoEroeffnen("Spieler");
            w.Einstellen(w.BetriebEroeffnen("Gießerei", Betriebsart.Giesserei, konto), "Lehrling", 2);
            Pruefe.Ungefaehr(1029, MittlererGewinn(sim, konto).Gewinn, 0.05);
        }),

        // Seit PR #232 kauft der Karren Zutaten nur für wenige Arbeitsstunden (vorher bis zur Lagergrenze von 40). Der Gewinn zählt Zutaten
        // beim Kauf: Ein Lehrling braucht nur ≈ 10 Stück Eisen und Silber im Jahr, bisher füllte er in den ersten Jahren 40 + 40 auf Vorrat
        // (≈ 1.450 Gulden, die im Lager lagen) – 543 → 584. Mit zwei Gesellen bleibt es bei ≈ 1.551 (Vorrat verbraucht sich schnell).
        // Balancing 3 (Silberring 112): 584 → 553.
        ("Gießerei, 1 Lehrling, Silberring: Gewinn ≈ 553 Gulden/Jahr", () =>
        {
            var sim = NeueSimulation();
            var w = sim.Wirtschaft!;
            var konto = w.KontoEroeffnen("Spieler");
            w.Einstellen(w.BetriebEroeffnen("Gießerei", Betriebsart.Giesserei, konto), "Lehrling", 1);
            Pruefe.Ungefaehr(553, MittlererGewinn(sim, konto).Gewinn, 0.05);
        }),

        // Seit dem Warenkorb der Einwohner (PR #91) fragen sie günstige Schmiedewaren wie den Silberring rund 7 % mehr nach: 611 → 649.
        // Seit Balancing 1 (PR #177, Silberring 90 → 115): 649 → 1.317; seit Balancing 3 (Silberring 112): 1.207.
        ("Konkurrenz: Zwei Gießereien teilen sich den Silberring-Markt, je ≈ 1.207 Gulden", () =>
        {
            var sim = NeueSimulation();
            var w = sim.Wirtschaft!;
            var spieler = w.KontoEroeffnen("Spieler");
            var rivale = w.KontoEroeffnen("Rivale");
            w.Einstellen(w.BetriebEroeffnen("Gießerei Spieler", Betriebsart.Giesserei, spieler), "Geselle", 2);
            w.Einstellen(w.BetriebEroeffnen("Gießerei Rivale", Betriebsart.Giesserei, rivale), "Geselle", 2);
            Pruefe.Ungefaehr(1207, MittlererGewinn(sim, spieler).Gewinn, 0.05);
            Pruefe.Ungefaehr(spieler.Vermoegen, rivale.Vermoegen, 0.08); // ±8 %: Seit PR #152 trifft ein Unfall die beiden zufällig verschieden oft
        }),

        // Seit den Lagen aller Rohstoffquellen (Datenversion 92: Lage der Grube auf Eisen- und Silberpreis und halb auf die Förderung): 947 → 996.
        ("Mine, 3 Bergleute (Statut A), Pferdekarren ohne Eskorte: Gewinn ≈ 924 Gulden/Jahr (bis Datenversion 97 ohne Verweilen am Markt: 996)", () =>
        {
            var sim = NeueSimulation(Fronstatut.FreieStadt);
            var w = sim.Wirtschaft!;
            var konto = w.KontoEroeffnen("Spieler");
            w.Einstellen(w.BetriebEroeffnen("Mine", Betriebsart.Mine, konto), "Altknecht", 3);
            Pruefe.Ungefaehr(924, MittlererGewinn(sim, konto).Gewinn, 0.05);
        }),

        ("Mine, 3 Orks (Statut B), Pferdekarren: Gewinn ≈ 1.293 Gulden/Jahr – deutlich mehr als mit Bergleuten (bis Datenversion 97: 1.365)", () =>
        {
            var sim = NeueSimulation(Fronstatut.Bestienfron);
            var w = sim.Wirtschaft!;
            var konto = w.KontoEroeffnen("Spieler");
            w.Einstellen(w.BetriebEroeffnen("Mine", Betriebsart.Mine, konto), "Ork", 3);
            Pruefe.Ungefaehr(1293, MittlererGewinn(sim, konto).Gewinn, 0.05);
        }),

        // ── Fronstatut ──────────────────────────────────────────────────────
        ("Statut B: Orks nur im Umland, Leibeigene gar nicht", () =>
        {
            var w = NeueSimulation(Fronstatut.Bestienfron).Wirtschaft!;
            var konto = w.KontoEroeffnen("Spieler");
            var giesserei = w.BetriebEroeffnen("Gießerei", Betriebsart.Giesserei, konto);
            var mine = w.BetriebEroeffnen("Mine", Betriebsart.Mine, konto);
            Pruefe.WirftMitMeldung(() => w.Einstellen(giesserei, "Ork", 1), "Bestienfron");
            Pruefe.WirftMitMeldung(() => w.Einstellen(mine, "Leibeigener", 1), "Bestienfron");
            w.Einstellen(mine, "Ork", 2); // erlaubt
            Pruefe.Gleich(2, mine.Belegt);
        }),

        ("Arbeitsplätze: Mehr Arbeiter als Plätze werden abgelehnt", () =>
        {
            var w = NeueSimulation().Wirtschaft!;
            var g = w.BetriebEroeffnen("Gießerei", Betriebsart.Giesserei, w.KontoEroeffnen("Spieler"));
            w.Einstellen(g, "Geselle", 1);
            w.Einstellen(g, "Lehrling", 1);
            Pruefe.WirftMitMeldung(() => w.Einstellen(g, "Geselle", 2), "nur 2 Arbeitsplätze");
        }),

        ("Statutwechsel zu A: Fron-Orks werden entlassen und gemeldet", () =>
        {
            var w = NeueSimulation(Fronstatut.Bestienfron).Wirtschaft!;
            var meldungen = new List<string>();
            w.Meldung += meldungen.Add;
            var mine = w.BetriebEroeffnen("Mine", Betriebsart.Mine, w.KontoEroeffnen("Spieler"));
            w.Einstellen(mine, "Ork", 2);
            w.Einstellen(mine, "Altknecht", 1);
            w.StatutAendern(Fronstatut.FreieStadt);
            Pruefe.Gleich(1, mine.Belegt);
            Pruefe.Gleich(true, meldungen.Any(m => m.Contains("2× Ork")), string.Join(" | ", meldungen));
        }),

        // ── Zufall und Determinismus ────────────────────────────────────────
        ("Ausbrüche treten etwa so oft auf wie geplant (3 Orks, 4 %, 100 Jahre)", () =>
        {
            var sim = NeueSimulation(Fronstatut.Bestienfron);
            var w = sim.Wirtschaft!;
            var ausbrueche = 0;
            w.Meldung += m => { if (m.StartsWith("Ausbruch")) ausbrueche++; };
            w.Einstellen(w.BetriebEroeffnen("Mine", Betriebsart.Mine, w.KontoEroeffnen("Spieler")), "Ork", 3);
            JahreSimulieren(sim, 100);
            // Erwartet: 3 × 0,04 × 100 = 12
            Pruefe.Gleich(true, ausbrueche is >= 4 and <= 22, $"{ausbrueche} Ausbrüche");
        }),

        ("Determinismus: gleicher Startwert = exakt gleicher Verlauf", () =>
        {
            double Lauf(int startwert)
            {
                var sim = NeueSimulation(Fronstatut.Bestienfron, startwert);
                var w = sim.Wirtschaft!;
                var konto = w.KontoEroeffnen("Spieler");
                w.Einstellen(w.BetriebEroeffnen("Mine", Betriebsart.Mine, konto), "Ork", 3);
                JahreSimulieren(sim, 30);
                return konto.Vermoegen;
            }
            Pruefe.Gleich(Lauf(7), Lauf(7));
            Pruefe.Gleich(true, Lauf(7) != Lauf(8), "verschiedene Startwerte sollten sich unterscheiden");
        }),

        // ── Zusammenspiel mit der Partie ────────────────────────────────────
        ("Siegbedingung Zielvermögen beendet die Partie, sobald das Vermögen erreicht ist", () =>
        {
            var sim = new Simulation(
                Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Zielvermoegen, Zielvermoegen = 5_000 },
                wirtschaftsdaten: Daten.Value);
            var w = sim.Wirtschaft!;
            var konto = w.KontoEroeffnen("Spieler");
            w.Einstellen(w.BetriebEroeffnen("Gießerei", Betriebsart.Giesserei, konto), "Geselle", 2);
            JahreSimulieren(sim, 5);
            Pruefe.Gleich(true, sim.IstBeendet);
            Pruefe.Gleich(true, konto.Vermoegen >= 5_000, $"Vermögen {konto.Vermoegen:N0}");
            Pruefe.Gleich(true, sim.Zeit.Jahr <= 1403, $"beendet im Jahr {sim.Zeit.Jahr}");
        }),
    };
}
