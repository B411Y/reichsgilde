using System.Numerics;
using System.Text.Json;
using Reichsgilde;

static class InnenPropTests
{
    static string Daten => Path.GetDirectoryName(Datenpfad.Wirtschaft())!;
    static string Json => File.ReadAllText(Path.Combine(Daten, "innen_props.json"));

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Innen-Props: sechs Spalten je Beruf, eindeutige IDs, passende Anker, Waren und Kaufstufen", Katalog);
        yield return ("Innen-Props: Körper liegen in den Netzen, Ketten, Feuer, Wasser und Zubehör bleiben", Koerper);
        yield return ("Innen-Props: Wechsel je Platz, Regalformen und Rückfall ohne Datei mit einmaliger Meldung", Wechsel);
    }

    static void Katalog()
    {
        var props = new InnenPropKatalog<object>(Json, _ => null, _ => { }).Eintraege;
        using var daten = JsonDocument.Parse(File.ReadAllText(Datenpfad.Wirtschaft()), new() { CommentHandling = JsonCommentHandling.Skip });
        var wirtschaft = daten.RootElement;
        var einrichtung = wirtschaft.GetProperty("werkstatt").GetProperty("einrichtung");
        Pruefe.Gleich(60, props.Length);
        Pruefe.Gleich(60, props.Select(p => p.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Pruefe.Gleich(10, props.Select(p => p.Beruf).Distinct().Count());
        foreach (var gruppe in props.GroupBy(p => p.Beruf))
        {
            var beruf = gruppe.Key;
            Pruefe.Gleich("123456", string.Concat(gruppe.Select(p => p.Spalte).Order()), beruf);
            Pruefe.Wahr(gruppe.Single(p => p.Spalte == 6).Art == InnenPropArt.Fest, beruf);
            var art = wirtschaft.GetProperty("berufe").GetProperty(beruf).GetProperty("werkstatt").GetString()!;
            var betrieb = wirtschaft.GetProperty("betriebsarten").GetProperty(art);
            using var modell = Innenmodell(beruf).Modell;
            var knoten = modell.RootElement.GetProperty("nodes").EnumerateArray().Select(n => n.GetProperty("name").GetString()).ToHashSet();
            foreach (var p in gruppe)
            {
                Pruefe.Wahr(p.Id.Length > 0 && p.Id.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '_'), p.Id);
                Pruefe.Gleich($"res://assets/modelle/innen/props/{p.Id}.glb", p.Datei);
                Pruefe.Wahr(p.Massstab > 0 && p.AbStufe is >= 1 and <= 3 && p.Platz.Length > 0, p.Id);
                Pruefe.Wahr(p.Positionen.Length > 0 && p.Positionen.All(v => v.Length == 3 && v.All(float.IsFinite)), p.Id);
                Pruefe.Wahr(p.Anker.Length > 0 && p.Anker.All(knoten.Contains), p.Id);
                if (p.Id is "kerbhoelzer" or "garnknaeuel" or "botenrolle")
                    Pruefe.Gleich(-30f, p.Neigung, $"Schreibpult {p.Id}");
                if (p.Braucht != null)
                    Pruefe.Wahr(gruppe.Any(b => b.Id == p.Braucht && b.Braucht == null && b.AbStufe <= p.AbStufe && b.Art == InnenPropArt.Fest), p.Id);
                switch (p.Art)
                {
                    case InnenPropArt.Kaufstueck:
                        Pruefe.Wahr(p.Koerper != null && p.Spalte == 5, p.Id);
                        var kauf = einrichtung.GetProperty(beruf).EnumerateArray().Single(e => "Einrichtung_" + e.GetProperty("kennung").GetString() == p.Anker.Single());
                        Pruefe.Gleich(kauf.GetProperty("abStufe").GetInt32(), p.AbStufe, p.Id);
                        break;
                    case InnenPropArt.Werkstueck:
                        Pruefe.Wahr(betrieb.GetProperty("produkte").EnumerateArray().Any(w => w.GetString() == p.Ware), p.Id);
                        Pruefe.Wahr(p.Anker.SequenceEqual(Enumerable.Range(1, 4).Select(n => $"Werkstueck_{n}")), p.Id);
                        break;
                    case InnenPropArt.Regal:
                        Pruefe.Wahr(p.Paritaet is 0 or 1 && p.AbStufe == 2, p.Id);
                        Pruefe.Wahr(p.Anker.SequenceEqual(Enumerable.Range(1, 8).Select(n => $"Auslage_{n}")), p.Id);
                        break;
                    case InnenPropArt.Fest:
                        Pruefe.Wahr(p.Anker.Length == 1 && !p.Anker[0].StartsWith("Einrichtung_"), p.Id);
                        break;
                    default: throw new Exception(p.Id);
                }
            }
        }
    }

    static void Wechsel()
    {
        int versuche = 0, meldungen = 0;
        var katalog = new InnenPropKatalog<string>(Json, pfad => { versuche++; return pfad.EndsWith("/grabstein.glb") ? pfad : null; }, _ => meldungen++);
        string? Form(string ware)
        {
            var prop = katalog.Auswahl("Steinmetz", "Werkstueck_1", 1, InnenPropArt.Werkstueck, ware);
            return prop == null ? null : katalog.Modell(prop);
        }
        var grabstein = Form("Grabstein");
        Pruefe.Wahr(grabstein?.EndsWith("/grabstein.glb") == true, "Grabstein fehlt");
        Pruefe.Wahr(Form("Mühlstein") == null && Form("Mühlstein") == null && Form("Säule") == null && Form("") == null, "Platte erwartet");
        Pruefe.Gleich(grabstein, Form("Grabstein"));
        Pruefe.Gleich(2, versuche);
        Pruefe.Gleich(1, meldungen);
        foreach (var beruf in new[] { "Alchimist", "Parfumeur" })
        {
            InnenProp? Regal(int stufe, int i) => katalog.Auswahl(beruf, "Auslage_8", stufe, InnenPropArt.Regal, paritaet: i % 2);
            Pruefe.Wahr(Regal(1, 0) == null, beruf);
            Pruefe.Gleich("34343", string.Concat(Enumerable.Range(0, 5).Select(i => Regal(2, i)!.Spalte)));
            for (var i = 0; i < 5; i++) Pruefe.Wahr(katalog.Modell(Regal(3, i)!) == null, beruf);
        }
        Pruefe.Gleich(5, meldungen);
    }

    static (JsonDocument Modell, byte[] Bytes) Innenmodell(string beruf)
    {
        var bytes = File.ReadAllBytes(Path.Combine(Daten, "..", "assets", "modelle", "innen", beruf.ToLowerInvariant() + "_innen.glb"));
        return (JsonDocument.Parse(bytes.AsMemory(20, BitConverter.ToInt32(bytes, 12))), bytes);
    }

    // Die Raum-GLBs bündeln viele Gegenstände im selben Material. Die Dreieckzahlen
    // der Einzelteile sichern die Ausschnitte gegen Verschiebungen beim nächsten Export.
    static void Koerper()
    {
        var soll = new Dictionary<string, int>
        {
            ["faltenbalg"] = 26, ["handhobel"] = 30, ["sandtrichter"] = 10, ["ofenmantel"] = 28,
            ["grossfass"] = 170, ["kupferpfanne"] = 112, ["lumpenkorb"] = 228, ["farbmuschel"] = 16,
            ["muenzbeutel"] = 88, ["kostuemtruhe"] = 50, ["rosenrahmen"] = 840, ["gewichtskasten"] = 90,
            ["rechenbrett"] = 178, ["stundenglas"] = 44, ["steinzeugnapf"] = 48
        };
        var alle = new InnenPropKatalog<object>(Json, _ => null, _ => { }).Eintraege.Where(p => p.Koerper != null).ToArray();
        Pruefe.Gleich(soll.Count, alle.Length);
        foreach (var gruppe in alle.GroupBy(p => p.Beruf))
        {
            var (glb, bytes) = Innenmodell(gruppe.Key);
            using var modell = glb;
            var g = modell.RootElement;
            int Offset(JsonElement e) => e.TryGetProperty("byteOffset", out var o) ? o.GetInt32() : 0;
            int Anfang(JsonElement a) => 28 + BitConverter.ToInt32(bytes, 12) + Offset(a) + Offset(g.GetProperty("bufferViews")[a.GetProperty("bufferView").GetInt32()]);
            foreach (var p in gruppe)
            {
                var knoten = g.GetProperty("nodes").EnumerateArray().Single(n => n.GetProperty("name").GetString() == p.Anker.Single());
                var netz = g.GetProperty("meshes")[knoten.GetProperty("mesh").GetInt32()];
                int anzahl = 0;
                foreach (var teil in netz.GetProperty("primitives").EnumerateArray())
                {
                    var stoff = g.GetProperty("materials")[teil.GetProperty("material").GetInt32()].GetProperty("name").GetString()!;
                    if (p.Materialien != null && !p.Materialien.Contains(stoff)) continue;
                    var zugriffe = g.GetProperty("accessors");
                    var pos = Anfang(zugriffe[teil.GetProperty("attributes").GetProperty("POSITION").GetInt32()]);
                    var index = zugriffe[teil.GetProperty("indices").GetInt32()];
                    var start = Anfang(index);
                    var typ = index.GetProperty("componentType").GetInt32();
                    Vector3 Ecke(int i)
                    {
                        int nr = typ switch { 5121 => bytes[start + i], 5123 => BitConverter.ToUInt16(bytes, start + i * 2), 5125 => BitConverter.ToInt32(bytes, start + i * 4), _ => throw new Exception(p.Id) };
                        var ort = pos + nr * 12;
                        return new(BitConverter.ToSingle(bytes, ort), BitConverter.ToSingle(bytes, ort + 4), BitConverter.ToSingle(bytes, ort + 8));
                    }
                    var ende = index.GetProperty("count").GetInt32();
                    for (int i = 0; i < ende; i += 3)
                    {
                        if (!p.Ersetzt(Ecke(i), Ecke(i + 1), Ecke(i + 2))) continue;
                        Pruefe.Wahr(stoff is not ("Glut" or "Wasser" or "Glas" or "Fenster"), p.Id);
                        if (p.Id == "faltenbalg")
                            Pruefe.Wahr(stoff == "Farben" && Math.Max(Ecke(i).Y, Math.Max(Ecke(i + 1).Y, Ecke(i + 2).Y)) > 1.035f,
                                "Kette, Rohr und die beiden Konsolen müssen am Blasebalg bleiben");
                        anzahl++;
                    }
                }
                Pruefe.Gleich(soll[p.Id], anzahl, p.Id);
            }
        }
    }
}
