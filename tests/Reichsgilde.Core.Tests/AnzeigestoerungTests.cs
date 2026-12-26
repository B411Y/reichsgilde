using Reichsgilde;

/// <summary>Speichern, das bei Fehlern den alten Stand behält (Dateiersetzen.cs), und das einmalige Melden je Gruppe (Fehlergruppen.cs).</summary>
static class AnzeigestoerungTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Dateiersetzen: ersetzt den alten Stand und lässt keine Nebendatei zurück", () => MitStand(pfad =>
        {
            Pruefe(Dateiersetzen.Schreiben(pfad, () => "neu äöü") is null, "kein Fehler erwartet");
            Pruefe(File.ReadAllText(pfad) == "neu äöü" && !File.Exists(pfad + ".neu"), "Inhalt nicht ersetzt");
        })),
        ("Dateiersetzen: Fehler mitten im Schreiben lässt den alten Stand heil", () => MitStand(pfad =>
        {
            var fehler = Dateiersetzen.Schreiben(pfad, () => "neu und lang", (neu, _) => { File.WriteAllText(neu, "ne"); throw new IOException("Platte voll"); });
            Bleibt(pfad, fehler);
        })),
        ("Dateiersetzen: zu kurze Datei wird verworfen", () => MitStand(pfad =>
            Bleibt(pfad, Dateiersetzen.Schreiben(pfad, () => "neu und lang", (neu, _) => File.WriteAllText(neu, "neu"))))),
        ("Dateiersetzen: Fehler beim Zusammenstellen (Kern) lässt den alten Stand heil", () => MitStand(pfad =>
            Bleibt(pfad, Dateiersetzen.Schreiben(pfad, () => throw new InvalidOperationException("Kern"))))),
        ("Fehlergruppen: jede Gruppe meldet nur einmal", () =>
        {
            var gruppen = new Fehlergruppen();
            Pruefe(gruppen.Erstmals("a") && !gruppen.Erstmals("a") && gruppen.Erstmals("b") && !gruppen.Erstmals("b"), "Gruppe meldet nicht genau einmal");
        }),
    };

    private static void MitStand(Action<string> tun)
    {
        var ordner = Directory.CreateTempSubdirectory("rg-stand-").FullName;
        try
        {
            var pfad = Path.Combine(ordner, "stand.json");
            File.WriteAllText(pfad, "alt");
            tun(pfad);
        }
        finally { Directory.Delete(ordner, true); }
    }

    private static void Bleibt(string pfad, Exception? fehler)
    {
        Pruefe(fehler is not null, "Fehler erwartet");
        Pruefe(File.ReadAllText(pfad) == "alt", "alter Stand beschädigt");
        Pruefe(!File.Exists(pfad + ".neu"), "Nebendatei blieb liegen");
    }

    private static void Pruefe(bool ok, string was)
    {
        if (!ok) throw new Exception(was);
    }
}
