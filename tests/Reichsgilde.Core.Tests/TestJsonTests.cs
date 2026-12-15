static class TestJsonTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("JSON-Vergleich: CRLF, LF und CR sind gleich, Werte, Einrückung und letzte Zeile zählen", () =>
        {
            const string json = "{\n  \"Text\": \"a\\r\\nb\"\n}";
            TestJson.Gleich(json, json.Replace("\n", "\r\n"));
            TestJson.Gleich(json.Replace("\n", "\r"), json);
            Pruefe.WirftMitMeldung(() => TestJson.Gleich(json, json.Replace("\\r\\n", "\\n")), "Zeile 2");
            Pruefe.WirftMitMeldung(() => TestJson.Gleich(json, json.Replace("  ", " ")), "Zeile 2");
            Pruefe.WirftMitMeldung(() => TestJson.Gleich(json, json + "\r\n"), "Zeile 4");
            Pruefe.Gleich("a\u2028b", TestJson.MitLf("a\u2028b"));
        }),

        ("JSON-Testdaten: Mit Windows-Umbrüchen entstehen dieselben historischen Wirtschaftsdaten", () =>
        {
            var windows = Testdaten.WirtschaftJson.Replace("\n", "\r\n");
            Pruefe.Gleich(Datenpfad.OhneJahreszeiten(), Datenpfad.OhneJahreszeiten(windows));
            Pruefe.Gleich(Datenpfad.OhneFeuersteuer(), Datenpfad.OhneFeuersteuer(windows));
            Pruefe.Gleich(Datenpfad.OhneErnte(), Datenpfad.OhneErnte(windows));
            Pruefe.Gleich(Datenpfad.MitSchiffshandel(), Datenpfad.MitSchiffshandel(windows));
            Pruefe.Gleich(KiVorratTests.OhneVorrat(Testdaten.WirtschaftJson), KiVorratTests.OhneVorrat(windows));
        }),
    };
}
