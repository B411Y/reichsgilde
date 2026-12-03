using System.IO.Compression;
using Reichsgilde.Core.Speichern;

// ─────────────────────────────────────────────────────────────────────────────
//  Häuserzeilen PR 2 (Nutzer 21.11.2026): Spielstände vor Format 5 lassen sich nicht mehr laden – statt eines Absturzes kommt die Meldung
//  „Spielstand zu alt“, auch im Kopf für den Ladedialog. Format 5 lädt; ein zu neues Format meldet sich wie bisher.
// ─────────────────────────────────────────────────────────────────────────────

static class SpielstandZuAltTests
{
    static string Datei(string name)
    {
        var datei = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(Datenpfad.Wirtschaft())))!,
            "tests", "Reichsgilde.Core.Tests", "Spielstaende", name);
        using var gz = new GZipStream(File.OpenRead(datei), CompressionMode.Decompress);
        return new StreamReader(gz).ReadToEnd();
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Spielstand zu alt: Format 2 und 3 (die alten Greybox- und Köln-Stände) und 4 melden „Spielstand zu alt“ statt abzustürzen – beim Laden und im Kopf", () =>
        {
            Pruefe.Gleich(5, Speicherstand.AktuellesFormat);
            foreach (var name in new[] { "format2-greybox-herbst1406.json.gz", "hofstellen-greybox-1401.json.gz", "hofstellen-koeln-1401.json.gz" })
            {
                var text = Datei(name);
                Pruefe.WirftMitMeldung(() => Speicherung.Laden(text), Speicherung.ZuAlt);
                Pruefe.WirftMitMeldung(() => Speicherung.Kopf(text), Speicherung.ZuAlt);
                try { Speicherung.Laden(text); }
                catch (SpielstandFehler f) { Pruefe.Wahr(f.Message.StartsWith(Speicherung.ZuAlt, StringComparison.Ordinal), $"{name}: {f.Message}"); }
            }
            // ein knapper Stand ohne alles: nur das Format zählt
            Pruefe.WirftMitMeldung(() => Speicherung.Laden("""{ "Format": 3 }"""), Speicherung.ZuAlt);
            Pruefe.WirftMitMeldung(() => Speicherung.Laden("""{ "Format": 4 }"""), Speicherung.ZuAlt); // Karrenarten (Datenversion 99 bis 101), noch ohne Zeilen
            Pruefe.WirftMitMeldung(() => Speicherung.Laden("""{ "Format": 6 }"""), "neueren Version");
        }),
    };
}
