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
        ("Dateiersetzen: Abbruch vor dem Tausch lässt den alten Stand heil, auch mit vollständiger Nebendatei", () => MitStand(pfad =>
        {
            var nebendatei = "";
            var fehler = Dateiersetzen.Schreiben(pfad, () => "neu", (neu, text) => { nebendatei = neu; File.WriteAllText(neu, text); throw new IOException("Abbruch"); });
            Bleibt(pfad, fehler);
            Pruefe(Path.GetDirectoryName(nebendatei) == Path.GetDirectoryName(pfad) && !nebendatei.EndsWith(".json"), "Nebendatei: falscher Ort oder Name");
            Pruefe(Directory.GetFiles(Path.GetDirectoryName(pfad)!).Length == 1, "Nebendatei blieb liegen");
        })),
        ("Dateiersetzen: alte Nebendateien stören nicht und bleiben unberührt", () => MitStand(pfad =>
        {
            File.WriteAllText(pfad + ".neu", "fremd");
            File.WriteAllText(pfad + ".abc.neu", "Rest eines Absturzes");
            Pruefe(Dateiersetzen.Schreiben(pfad, () => "neu") is null && File.ReadAllText(pfad) == "neu", "nicht ersetzt");
            Bleiben();
            Pruefe(Dateiersetzen.Schreiben(pfad, () => "x", (_, _) => throw new IOException("Abbruch")) is not null, "Fehler erwartet");
            Bleiben();
            void Bleiben() => Pruefe(File.ReadAllText(pfad + ".neu") == "fremd" && File.ReadAllText(pfad + ".abc.neu") == "Rest eines Absturzes"
                                     && Directory.GetFiles(Path.GetDirectoryName(pfad)!).Length == 3, "fremde Nebendatei angefasst");
        })),
        ("Dateiersetzen: legt eine neue Datei an", () => MitStand(pfad =>
        {
            var neu = Path.Combine(Path.GetDirectoryName(pfad)!, "karte.json");
            Pruefe(Dateiersetzen.Schreiben(neu, () => "neu") is null && File.ReadAllText(neu) == "neu", "nicht angelegt");
        })),
        ("Dateiersetzen: schreibgeschützte Datei bleibt unverändert", () => MitStand(pfad =>
        {
            new FileInfo(pfad).IsReadOnly = true;
            try
            {
                var fehler = Dateiersetzen.Schreiben(pfad, () => "neu");
                Bleibt(pfad, fehler);
                Pruefe(Dateiersetzen.Grund(fehler!).Contains("schreibgeschützt") && new FileInfo(pfad).IsReadOnly, "Schreibschutz nicht gemeldet oder weg");
            }
            finally { new FileInfo(pfad).IsReadOnly = false; }
        })),
        ("Dateiersetzen: nicht beschreibbarer Ordner lässt den alten Stand heil", () => MitStand(pfad =>
        {
            // Unter Windows und als root lässt sich ein Ordner so nicht sperren; dann gibt es hier nichts zu prüfen.
            if (OperatingSystem.IsWindows()) return;
            var ordner = Path.GetDirectoryName(pfad)!;
            var rechte = File.GetUnixFileMode(ordner);
            File.SetUnixFileMode(ordner, UnixFileMode.UserRead | UnixFileMode.UserExecute);
            try
            {
                try { File.WriteAllText(Path.Combine(ordner, "probe"), ""); return; }
                catch (UnauthorizedAccessException) { }
                Bleibt(pfad, Dateiersetzen.Schreiben(pfad, () => "neu"));
            }
            finally { File.SetUnixFileMode(ordner, rechte); }
        })),
        ("Dateiersetzen: Ziel, in dem sich nichts anlegen lässt, meldet den Fehler", () => MitStand(pfad =>
            Bleibt(pfad, Dateiersetzen.Schreiben(Path.Combine(pfad, "karte.json"), () => "neu")))), // der „Ordner“ ist eine Datei
        ("Dateiersetzen: scheitert erst der Tausch, bleibt keine Nebendatei", () => MitStand(pfad =>
        {
            var ziel = Path.Combine(Path.GetDirectoryName(pfad)!, "ordner.json");
            Directory.CreateDirectory(ziel);
            Pruefe(Dateiersetzen.Schreiben(ziel, () => "neu") is not null, "Fehler erwartet");
            Pruefe(Directory.GetFiles(Path.GetDirectoryName(pfad)!).Length == 1, "Nebendatei blieb liegen");
        })),
        ("Dateiersetzen: Rechte und Verknüpfung bleiben (Linux)", () => MitStand(pfad =>
        {
            if (OperatingSystem.IsWindows()) return; // Verknüpfungen brauchen dort besondere Rechte
            var rechte = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.GroupWrite;
            File.SetUnixFileMode(pfad, rechte);
            var verweis = Path.Combine(Path.GetDirectoryName(pfad)!, "verweis.json");
            File.CreateSymbolicLink(verweis, pfad);
            Pruefe(Dateiersetzen.Schreiben(verweis, () => "neu") is null, "kein Fehler erwartet");
            Pruefe(new FileInfo(verweis).LinkTarget == pfad && File.ReadAllText(pfad) == "neu", "Verknüpfung ersetzt");
            Pruefe(File.GetUnixFileMode(pfad) == rechte, "Rechte geändert");
        })),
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
