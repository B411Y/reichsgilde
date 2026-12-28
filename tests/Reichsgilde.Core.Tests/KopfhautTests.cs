/// <summary>
/// Sperre zum Charakterbaukasten (docs/CHARAKTERBAUKASTEN.md, Schritt 1): Solange der Stadtkörper eine eigene Kopie des Kopfs trägt, muss deren Haut die aus
/// <c>figuren/koepfe</c> sein. Verglichen wird die feine Zeichnung (Poren, Falten, Lippen), weil Farbton und Halsrand absichtlich leicht abweichen.
/// </summary>
static class KopfhautTests
{
    // Gemessen am 27.12.2026 auf 009c94863: Ähnlichkeit der Zeichnung und Kraft (Körper geteilt durch Kopf).
    //   e_m1 0,9997 1,000 | e_w1 0,9999 1,000 | z_m1 0,9996 1,000 | z_w1 0,9989 1,000 | h_m1 0,9997 1,000 | h_w1 0,9991 1,000
    //   m_m1 0,9946 1,072 | m_w1 0,9956 1,001 (neue Haut, Stand f4ccfcb75; siehe Ausnahmen)
    // Ein falscher Kopf kommt höchstens auf 0,834 (h_w1 gegen h_m3, alle 8 Körper gegen alle 36 Köpfe).
    private const double Aehnlich = 0.997, Kraft = 1.02;

    /// <summary>Körper mit alter Haut und ihr heutiger Stand. Besser ist immer erlaubt, schlechter nicht. Keine neuen Einträge.</summary>
    private static readonly Dictionary<string, (double Aehnlich, double Kraft, string Warum)> Ausnahmen = new()
    {
        ["m_w1"] = (0.995, 1.02, "Haut aus figuren/koepfe, am Halsrand bleibt das Bild des Körpers"),
        ["m_m1"] = (0.994, 1.08, "Haut von vor dem 14.12.2026, der neuen fast gleich"),
    };

    /// <summary>Was an der Haut nicht stimmt, null, wenn sie passt. <paramref name="kraft"/> darf nach oben und unten gleich weit abweichen.</summary>
    internal static string? Fehler(string koerper, double aehnlich, double kraft)
    {
        var (a, k) = Ausnahmen.TryGetValue(koerper, out var alt) ? (alt.Aehnlich, alt.Kraft) : (Aehnlich, Kraft);
        return aehnlich >= a && kraft <= k && kraft >= 1 / k ? null
            : $"{koerper}: Ähnlichkeit {aehnlich:F4} (mindestens {a}), Kraft der Zeichnung {kraft:F3} ({1 / k:F2} bis {k})";
    }

    private static float[] Zeichnung(string glb) => Hautbild.Lesen(new FigurenGlb(File.ReadAllBytes(glb)).Farbbild(m => m.Split('.')[0].EndsWith("_Haut"))).FeineZeichnung();

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Charakterbaukasten: Die Haut des Kopfs am Stadtkörper ist die Haut aus figuren/koepfe", () =>
        {
            var figuren = Figurendateien.Figurenordner();
            var fehler = new List<string>();
            foreach (var datei in Directory.GetFiles(Path.Combine(figuren, "koerper"), "*.glb").Order(StringComparer.Ordinal))
            {
                // Nimmt der Körper den Kopf aus koepfe/ (Schritt 2), hat er kein eigenes Kopfnetz mehr und ist hier fertig.
                if (!FigurenGlb.Liste(FigurenGlb.Verzeichnis(datei), "meshes").Any(m => m.GetProperty("name").GetString()!.Contains("Kopf"))) continue;
                var k = Path.GetFileNameWithoutExtension(datei);
                var ordner = Path.Combine(figuren, "koepfe", k);
                Pruefe.Wahr(Directory.Exists(ordner), $"Zum Körper {k} gibt es keinen Kopf in figuren/koepfe.");
                var (aehnlich, kraft) = Hautbild.Vergleich(Zeichnung(datei), Zeichnung(Directory.GetFiles(ordner, "*.glb").Single()));
                if (Fehler(k, aehnlich, kraft) is { } f) fehler.Add(f);
            }
            Pruefe.Wahr(fehler.Count == 0, "Am Stadtkörper sitzt eine andere Kopfhaut als in figuren/koepfe:\n  " + string.Join("\n  ", fehler)
                + "\nWas tun: Wer die Haut eines Kopfs ändert, muss sie auch in figuren/koerper übertragen (docs/CHARAKTERBAUKASTEN.md). Die Grenze nicht senken, keine Ausnahme eintragen.");
        }),
        ("Charakterbaukasten: Gegenprobe – eine fremde, schwächere oder leere Haut fällt auf, ein anderer Farbton nicht", () =>
        {
            const int n = 256;
            static Hautbild Haut(int startwert, float ton = 0, float kraft = 1)
            {
                var r = new Random(startwert);
                return new(n, n, Enumerable.Range(0, n * n).Select(i => 150 + ton * (i / n) / n + kraft * (r.NextSingle() * 40 - 20)).ToArray());
            }
            static (double A, double K) Mass(Hautbild a, Hautbild b) => Hautbild.Vergleich(a.FeineZeichnung(), b.FeineZeichnung());
            static string? Urteil(string k, Hautbild a, Hautbild b) => Mass(a, b) is var m ? Fehler(k, m.A, m.K) : null;
            var kopf = Haut(1);
            Pruefe.Gleich(null, Urteil("e_w1", kopf, kopf), "dieselbe Haut");
            Pruefe.Gleich(null, Urteil("e_w1", Haut(1, ton: 25), kopf), "anderer Farbton mit Verlauf zum Hals");
            foreach (var k in new[] { "e_w1", "m_w1", "m_m1" })
            {
                Pruefe.Wahr(Urteil(k, Haut(2), kopf) is not null, k + ": fremde Haut nicht erkannt");
                Pruefe.Wahr(Urteil(k, Haut(1, kraft: 0.5f), kopf) is not null, k + ": schwächere Zeichnung nicht erkannt");
                Pruefe.Wahr(Urteil(k, new Hautbild(n, n, new float[n * n]), kopf) is not null, k + ": leere Haut nicht erkannt");
                Pruefe.Gleich(null, Fehler(k, 1, 1), k + ": Tausch gegen die richtige Haut muss erlaubt sein");
            }
            // Die Ausnahmen gelten nur bis zum heutigen Stand und nur für den genannten Körper.
            Pruefe.Wahr(Fehler("m_w1", 0.9956, 1.001) is null && Fehler("m_w1", 0.994, 1.001) is not null && Fehler("m_w1", 0.9956, 1.03) is not null
                && Fehler("m_w1", 0.7729, 0.6464) is not null, "Ausnahme m_w1: die alte Haut fällt jetzt auf");
            Pruefe.Wahr(Fehler("m_m1", 0.9946, 1.0721) is null && Fehler("m_m1", 0.99, 1.07) is not null && Fehler("z_m1", 0.9946, 1.0721) is not null, "Ausnahme m_m1");
        }),
        ("Charakterbaukasten: Gegenprobe – PNG und JPEG werden richtig gelesen", () =>
        {
            // Beide zeigen 16 x 16 Punkte, links dunkel (40), rechts hell (200), mit Pillow erzeugt.
            foreach (var (art, text) in new[] { ("PNG", PngProbe), ("JPEG", JpegProbe) })
            {
                var b = Hautbild.Lesen(Convert.FromBase64String(text));
                Pruefe.Wahr(b is { Breite: 16, Hoehe: 16 }, art + ": Größe");
                for (var i = 0; i < 256; i++) Pruefe.Wahr(Math.Abs(b.Hell[i] - (i % 16 < 8 ? 40 : 200)) < 3, $"{art}: Punkt {i % 16},{i / 16} hat {b.Hell[i]}");
            }
            Pruefe.WirftMitMeldung(() => Hautbild.Lesen("RIFF"u8.ToArray()), "weder PNG noch JPEG");
        }),
    };

    private const string PngProbe = "iVBORw0KGgoAAAANSUhEUgAAABAAAAAQCAIAAACQkWg2AAAAKUlEQVR4nGPU0NBgwAYWLFiAVZyJgUTANKqBCMBEjCJkMKqBGEByKAEAMEkCeOKekHcAAAAASUVORK5CYII=";
    private const string JpegProbe = "/9j/4AAQSkZJRgABAQAAAQABAAD/2wBDAAMCAgMCAgMDAwMEAwMEBQgFBQQEBQoHBwYIDAoMDAsKCwsNDhIQDQ4RDgsLEBYQERMUFRUVDA8XGBYUGBIUFRT/2wBDAQMEBAUEBQkFBQkUDQsNFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBQUFBT/wAARCAAQABADASIAAhEBAxEB/8QAHwAAAQUBAQEBAQEAAAAAAAAAAAECAwQFBgcICQoL/8QAtRAAAgEDAwIEAwUFBAQAAAF9AQIDAAQRBRIhMUEGE1FhByJxFDKBkaEII0KxwRVS0fAkM2JyggkKFhcYGRolJicoKSo0NTY3ODk6Q0RFRkdISUpTVFVWV1hZWmNkZWZnaGlqc3R1dnd4eXqDhIWGh4iJipKTlJWWl5iZmqKjpKWmp6ipqrKztLW2t7i5usLDxMXGx8jJytLT1NXW19jZ2uHi4+Tl5ufo6erx8vP09fb3+Pn6/8QAHwEAAwEBAQEBAQEBAQAAAAAAAAECAwQFBgcICQoL/8QAtREAAgECBAQDBAcFBAQAAQJ3AAECAxEEBSExBhJBUQdhcRMiMoEIFEKRobHBCSMzUvAVYnLRChYkNOEl8RcYGRomJygpKjU2Nzg5OkNERUZHSElKU1RVVldYWVpjZGVmZ2hpanN0dXZ3eHl6goOEhYaHiImKkpOUlZaXmJmaoqOkpaanqKmqsrO0tba3uLm6wsPExcbHyMnK0tPU1dbX2Nna4uPk5ebn6Onq8vP09fb3+Pn6/9oADAMBAAIRAxEAPwD4Ur9q6/FSv2roA//Z";
}
