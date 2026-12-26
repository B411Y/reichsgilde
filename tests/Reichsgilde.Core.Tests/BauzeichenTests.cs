using System.Buffers.Binary;
using System.Text;

/// <summary>
/// Schriftzeichen der Bautafeln: Was im Text steht, muss die Textschrift des Spiels (Alegreya) auch haben, sonst zeigt Godot ein leeres Kästchen – so
/// ging es „✔“ und „✗“ vor den Hinweisen beim Bauen. Haken und Kreuz zeichnet jetzt <c>Kreuz.Zeile</c> (Fensterrahmen.cs).
/// </summary>
static class BauzeichenTests
{
    static readonly string Spiel = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, ".."));

    /// <summary>Bautafel, Rückfrage, Wegtafel und der Hinweis an der Maus im Wege-Modus.</summary>
    static readonly string[] Tafeln = { "BauAnzeige.cs", "BauRueckfrage.cs", "WegAnzeige.cs", "Hauptszene.Wege.cs" };

    /// <summary>Alle Zeichen der Schrift aus ihrer Tabelle „cmap“ (Fassungen 4 und 12, mehr kommt in unseren Schriften nicht vor).</summary>
    internal static HashSet<int> Zeichen(string datei)
    {
        var b = File.ReadAllBytes(Path.Combine(Spiel, "assets", "oberflaeche", "schriften", datei));
        int U16(int o) => BinaryPrimitives.ReadUInt16BigEndian(b.AsSpan(o));
        int U32(int o) => (int)BinaryPrimitives.ReadUInt32BigEndian(b.AsSpan(o));
        var cmap = Enumerable.Range(0, U16(4)).Select(i => 12 + 16 * i).Where(o => Encoding.ASCII.GetString(b, o, 4) == "cmap").Select(o => U32(o + 8)).Single();
        var alle = new HashSet<int>();
        foreach (var t in Enumerable.Range(0, U16(cmap + 2)).Select(i => cmap + U32(cmap + 8 + 8 * i)).Distinct())
            if (U16(t) == 4)
            {
                var n = U16(t + 6); // Bytes je Reihe: Enden, (2 Bytes Luft), Anfänge, Versätze, Zeiger
                for (var i = 0; i < n; i += 2)
                {
                    var (ende, anfang, versatz, zeiger) = (U16(t + 14 + i), U16(t + 16 + n + i), U16(t + 16 + 2 * n + i), U16(t + 16 + 3 * n + i));
                    for (var z = anfang; z <= ende && z < 0xFFFF; z++)
                        if ((zeiger == 0 ? (z + versatz) & 0xFFFF : U16(t + 16 + 3 * n + i + zeiger + 2 * (z - anfang))) != 0) alle.Add(z);
                }
            }
            else if (U16(t) == 12)
                for (var i = 0; i < U32(t + 12); i++)
                    for (var z = U32(t + 16 + 12 * i); z <= U32(t + 20 + 12 * i); z++) alle.Add(z);
        return alle;
    }

    /// <summary>Der Code einer Zeile ohne Kommentar („//“ innerhalb eines Texts zählt nicht als Kommentar).</summary>
    static string OhneKommentar(string zeile)
    {
        for (var i = zeile.IndexOf("//", StringComparison.Ordinal); i >= 0; i = zeile.IndexOf("//", i + 2, StringComparison.Ordinal))
            if (zeile[..i].Count(z => z == '"') % 2 == 0) return zeile[..i];
        return zeile;
    }

    /// <summary>Zeichen in den Texten dieser Datei, die der Schrift fehlen (Bezeichner sind ASCII, also stehen alle anderen in Texten).</summary>
    static string Fehlende(IEnumerable<string> zeilen, HashSet<int> schrift) =>
        string.Join(" ", zeilen.SelectMany(z => OhneKommentar(z).EnumerateRunes()).Where(z => z.Value > 127 && !schrift.Contains(z.Value)).Distinct());

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Bauzeichen: Die Tafeln zum Bauen und zum Wegebau nehmen nur Zeichen, die die Textschrift hat (Haken und Kreuz sind gezeichnet)", () =>
        {
            var schrift = Zeichen("Alegreya-Variabel.ttf");
            Pruefe.Wahr("Aäß„“·×–−≈▲▼".EnumerateRunes().All(z => schrift.Contains(z.Value)), "die Schrift kennt Umlaute und die üblichen Zeichen");
            Pruefe.Gleich("✔ ✗", Fehlende(new[] { "Text(\"✔ Klick baut hier.\"); // ⚠ im Kommentar zählt nicht", "Text(\"✗ Zu teuer · 8 × 10 m\");" }, schrift));
            foreach (var datei in Tafeln)
            {
                var zeilen = File.ReadAllLines(Path.Combine(Spiel, "scripts", datei));
                var fehlt = Fehlende(zeilen, schrift);
                Pruefe.Wahr(fehlt == "", $"{datei}: Diese Zeichen hat die Schrift nicht, im Spiel erscheint ein Kästchen: {fehlt}");
                // UiHilfe.MeldungText setzt „✗ “ vor eine Ablehnung: richtig für die Meldungsliste (Gemeldet), nicht für die Tafel selbst.
                Pruefe.Wahr(zeilen.All(z => !z.Contains("MeldungText(") || z.Contains("Gemeldet?.Invoke(")), $"{datei}: Die Tafel zeigt MeldungText, also „✗“");
            }
        }),
    };
}
