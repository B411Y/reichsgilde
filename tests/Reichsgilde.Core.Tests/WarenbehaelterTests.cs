using System.Text.Json;
using Reichsgilde;
using Reichsgilde.Core.Wirtschaft;

/// <summary>Die Kisten und Eisenbündel der Warenstapel im Lager (Warenbehaelter.cs, Stadtansicht.Warenkisten.cs): Zuordnung, Stapelmaße und die Modelldateien.</summary>
static class WarenbehaelterTests
{
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusJson(Testdaten.WirtschaftJson));

    static string Datei(string res) => Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(Datenpfad.Wirtschaft()))!, res["res://".Length..]);

    static Warenbehaelter ImSpiel(string ware) => Warenbehaelter.Fuer(Daten.Value, ware, res => File.Exists(Datei(res)));

    /// <summary>Kopfdaten einer GLB: je Netz Name, Unter- und Oberkante, halbe Länge und Tiefe um den Ursprung, Eckenzahl und ob es eine zweite UV-Lage hat.</summary>
    static List<(string Name, float Unten, float Oben, float Laengs, float Quer, int Ecken, bool Uv2)> Netze(string pfad)
    {
        var bytes = File.ReadAllBytes(pfad);
        using var dok = JsonDocument.Parse(new ReadOnlyMemory<byte>(bytes, 20, BitConverter.ToInt32(bytes, 12)));
        var j = dok.RootElement;
        return j.GetProperty("meshes").EnumerateArray().Select(m =>
        {
            var felder = m.GetProperty("primitives")[0].GetProperty("attributes");
            var ort = j.GetProperty("accessors")[felder.GetProperty("POSITION").GetInt32()];
            float Rand(string seite, int achse) => ort.GetProperty(seite)[achse].GetSingle();
            float Halb(int achse) => Math.Max(-Rand("min", achse), Rand("max", achse));
            return (m.GetProperty("name").GetString()!, Rand("min", 1), Rand("max", 1), Halb(0), Halb(2), ort.GetProperty("count").GetInt32(), felder.TryGetProperty("TEXCOORD_1", out _));
        }).ToList();
    }

    /// <summary>Lage (Meter) der Knoten eines Raummodells, deren Name so beginnt. Die Räume selbst sind nicht verschoben.</summary>
    static List<(string Name, float X, float Y, float Z)> Knoten(string raum, string anfang)
    {
        var bytes = File.ReadAllBytes(Datei($"res://assets/modelle/innen/{raum}_innen.glb"));
        using var dok = JsonDocument.Parse(new ReadOnlyMemory<byte>(bytes, 20, BitConverter.ToInt32(bytes, 12)));
        return dok.RootElement.GetProperty("nodes").EnumerateArray().Where(k => k.TryGetProperty("name", out var n) && n.GetString()!.StartsWith(anfang, StringComparison.Ordinal) && k.TryGetProperty("translation", out _))
            .Select(k => (k.GetProperty("name").GetString()!, k.GetProperty("translation")[0].GetSingle(), k.GetProperty("translation")[1].GetSingle(), k.GetProperty("translation")[2].GetSingle())).ToList();
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Warenkisten: Silber in der Reisekiste, Beschlag, Dolch und Silberring in der Nagelkiste, Eisen als Stangenbündel, alles andere bleibt Quader", () =>
        {
            Pruefe.Gleich(Warenbehaelter.Reisekiste, ImSpiel("Silber"));
            foreach (var ware in new[] { "Beschlag", "Dolch", "Silberring" }) Pruefe.Gleich(Warenbehaelter.Nagelkiste, ImSpiel(ware), ware);
            Pruefe.Gleich(Warenbehaelter.Eisenbuendel, ImSpiel("Eisen"));
            Pruefe.Gleich("Beschlag, Dolch, Eisen, Silber, Silberring", string.Join(", ", Daten.Value.Waren.Keys.Where(w => ImSpiel(w).HatModell).Order(StringComparer.Ordinal)));
        }),
        ("Warenkisten: Eisen kommt nie in eine Kiste, die Stufen 2 und 3 bleiben Quader, auch wenn es ein Zeichenbild gäbe", () =>
        {
            Pruefe.Gleich(Warenbehaelter.Eisenbuendel, Warenbehaelter.Fuer(Daten.Value, "Eisen", _ => true));
            foreach (var ware in Daten.Value.Waren.Keys.Where(w => w != "Eisen"))
                Pruefe.Gleich(Warenwertigkeit.Stufe(Daten.Value, ware) switch { 0 => Warenbehaelter.Reisekiste, 1 => Warenbehaelter.Nagelkiste, _ => Warenbehaelter.Quader },
                    Warenbehaelter.Fuer(Daten.Value, ware, _ => true), ware);
        }),
        ("Warenkisten: fehlt ein Bild oder ein Modell, bleibt der Quader", () =>
        {
            foreach (var ware in new[] { "Silber", "Dolch", "Eisen" })
                foreach (var fehlt in ImSpiel(ware).Dateien(ware))
                    Pruefe.Gleich(Warenbehaelter.Quader, Warenbehaelter.Fuer(Daten.Value, ware, res => res != fehlt), fehlt);
        }),
        ("Warenkisten: Lagen und Schild, der Quader wie bisher", () =>
        {
            for (var i = 0; i < 5; i++)
            {
                Pruefe.Gleich(0.23f + i * 0.46f, Warenbehaelter.Quader.Mitte(i));
                Pruefe.Gleich(0.55f + (i + 1) * 0.46f, Warenbehaelter.Quader.Schild(i + 1));
            }
            foreach (var kiste in new[] { Warenbehaelter.Reisekiste, Warenbehaelter.Nagelkiste })
            {
                Pruefe.Ungefaehr(0.21, kiste.Mitte(0), 1e-6);
                Pruefe.Ungefaehr(1.89, kiste.Mitte(4), 1e-6);
                Pruefe.Ungefaehr(2.65, kiste.Schild(5), 1e-6);
            }
            Pruefe.Wahr(Warenbehaelter.Fassung(1, 0) != Warenbehaelter.Fassung(1, 1) && Warenbehaelter.Fassung(1, 0) != Warenbehaelter.Fassung(2, 0), "Farbfassung wechselt nach Platz und Lage");
        }),
        ("Warenkisten: Modelle stehen lückenlos aufeinander, beide Farbfassungen haben ein Netz mit Zeichenfeld", () =>
        {
            foreach (var kiste in new[] { Warenbehaelter.Reisekiste, Warenbehaelter.Nagelkiste })
            {
                var teile = new[] { "a", "b" }.ToDictionary(t => t, t => Netze(Datei($"res://assets/modelle/{kiste.Modell(t)}.glb")));
                Pruefe.Gleich(teile["a"].Single(), teile["b"].Single(), kiste.Name);
                foreach (var netz in teile.Values.SelectMany(n => n))
                {
                    Pruefe.Ungefaehr(-kiste.Sockel, netz.Unten, 0.001);
                    Pruefe.Ungefaehr(kiste.Lage, netz.Oben - netz.Unten, 0.001);
                    Pruefe.Wahr(netz.Uv2, netz.Name + ": zweite UV-Lage fehlt");
                }
            }
        }),
        ("Warenkisten: Eisenbündel liegt auf, die Bindung ragt weniger als ein Unterlegholz darüber hinaus, zwei Farbfassungen auf einem Netz ohne Zeichenfeld", () =>
        {
            var b = Warenbehaelter.Eisenbuendel;
            var (x, y) = (Netze(Datei($"res://assets/modelle/{b.Modell("a")}.glb")).Single(), Netze(Datei($"res://assets/modelle/{b.Modell("b")}.glb")).Single());
            Pruefe.Gleich(x, y);
            Pruefe.Ungefaehr(0, x.Unten, 0.001);
            Pruefe.Wahr(x.Oben >= b.Lage && x.Oben < b.Lage + 0.02f, "Bindung stößt an die nächste Lage");
            Pruefe.Ungefaehr(0.68, b.Mitte(4), 1e-6);
            Pruefe.Ungefaehr(1.40, b.Schild(5), 1e-6);
            Pruefe.Wahr(!b.MitZeichen && !x.Uv2 && b.Dateien("Eisen").All(d => !d.Contains("brand_")), "Eisen trägt kein Brandzeichen");
        }),
        ("Warenkisten: zwei Eisenbündel je Lage, das zweite gewendet, jede Lage bleibt in der Klickfläche", () =>
        {
            var b = Warenbehaelter.Eisenbuendel;
            var netz = Netze(Datei($"res://assets/modelle/{b.Modell("a")}.glb")).Single();
            Pruefe.Gleich(2, b.Stueck);
            Pruefe.Gleich((Warenbehaelter.BuendelAbstand, 0f), b.StueckStellung(0));
            Pruefe.Gleich((-Warenbehaelter.BuendelAbstand, 180f), b.StueckStellung(1));
            Pruefe.Wahr(netz.Quer < Warenbehaelter.BuendelAbstand + 0.001f + 0.01f, "Knoten ragt zu weit heraus");
            for (var lage = 0; lage < 5; lage++)
            {
                var (versatz, drehung) = b.Stellung(lage, gerade: false);
                Pruefe.Gleich(lage % 2 == 0 ? (0.008f, 1.5f) : (-0.008f, -1.5f), (versatz, drehung));
                var (s, c) = Math.SinCos(Math.Abs(drehung) * Math.PI / 180);
                var (l, q) = ((double)netz.Laengs, (double)Warenbehaelter.BuendelAbstand + netz.Quer);
                Pruefe.Wahr(l * c + q * s + Math.Abs(versatz) <= 0.425, $"Lage {lage} steht seitlich über die Klickfläche");
                Pruefe.Wahr(l * s + q * c <= 0.35, $"Lage {lage} steht vorn oder hinten über die Klickfläche");
            }
        }),
        ("Warenkisten: Kisten und Quader stehen verdreht wie bisher, neben Eisen auf engem Platz beide Stapel gerade", () =>
        {
            foreach (var kiste in new[] { Warenbehaelter.Quader, Warenbehaelter.Reisekiste, Warenbehaelter.Nagelkiste })
            {
                Pruefe.Gleich((0.02f, 2f), kiste.Stellung(0, gerade: false));
                Pruefe.Gleich((-0.02f, -3f), kiste.Stellung(1, gerade: false));
                Pruefe.Gleich((0f, 0f), kiste.Stellung(1, gerade: true));
                Pruefe.Wahr(!Warenbehaelter.ZuEng(kiste, Warenbehaelter.Quader, 0.8f, 0), "ohne Eisen bleibt alles, wie es war");
                Pruefe.Wahr(Warenbehaelter.ZuEng(kiste, Warenbehaelter.Eisenbuendel, -0.8f, 0) && Warenbehaelter.ZuEng(Warenbehaelter.Eisenbuendel, kiste, 0.8f, 0), "Keller des Predigers: 80 cm");
                Pruefe.Wahr(!Warenbehaelter.ZuEng(Warenbehaelter.Eisenbuendel, kiste, 1, 0) && !Warenbehaelter.ZuEng(Warenbehaelter.Eisenbuendel, kiste, 0, 0.8f), "sonst ist überall Platz");
            }
            Pruefe.Wahr(2 * Netze(Datei($"res://assets/modelle/{Warenbehaelter.Eisenbuendel.Modell("a")}.glb")).Single().Laengs < 0.8f, "gerade gestellt passen sie nebeneinander");
        }),
        ("Warenstapel: Die Kellerlaternen von Dieb, Wirt und Prediger hängen neben den Stapeln, der linke Blick des Wirts steht nicht in einer Kiste", () =>
        {
            // Halbe Breite und Tiefe eines Stapels samt Verdrehung: 0,43 und 0,33 m; Laterne 0,12 m (Lichtpunkt in ihrer Mitte)
            foreach (var (raum, namen) in new[] { ("dieb", new[] { "Licht_9", "Licht_10" }), ("wirt", new[] { "Licht_14", "Licht_15" }), ("prediger", new[] { "Licht_18", "Licht_19" }) })
            {
                var plaetze = Knoten(raum, "Lager_");
                var laternen = Knoten(raum, "Licht_").Where(l => namen.Contains(l.Name)).ToList();
                Pruefe.Gleich((2, 8), (laternen.Count, plaetze.Count), raum);
                foreach (var l in laternen)
                    foreach (var platz in plaetze)
                    {
                        Pruefe.Wahr(l.Y > platz.Y + 1.5f && l.Y < platz.Y + 2.3f, $"{raum}: {l.Name} ist keine Laterne über dem Lager");
                        Pruefe.Wahr(Math.Abs(l.X - platz.X) > 0.55f || Math.Abs(l.Z - platz.Z) > 0.45f, $"{raum}: {l.Name} hängt im Stapel {platz.Name}");
                    }
            }
            var blick = Knoten("wirt", "Blick_Lager_L1").Single();
            foreach (var platz in Knoten("wirt", "Lager_"))
                Pruefe.Wahr(Math.Abs(blick.X - platz.X) > 0.43f + 0.3f || Math.Abs(blick.Z - platz.Z) > 0.33f + 0.3f, $"Blick steht zu dicht an {platz.Name}");
        }),
        ("Warenstapel: Reihenfolge wie bisher, und eine ganz entnommene fremde Ware wird weiter geprüft, bis ihr Stapel weg ist", () =>
        {
            var zutaten = new[] { "Eisen", "Holz" };
            Pruefe.Gleich("Eisen, Holz, Beschlag, Silber", string.Join(", ", Warenbehaelter.Stapelwaren(zutaten, "Beschlag", new[] { "Silber", "Eisen" }, Array.Empty<string>())));
            Pruefe.Gleich("Eisen, Holz, Beschlag, Silber", string.Join(", ", Warenbehaelter.Stapelwaren(zutaten, "Beschlag", new[] { "Eisen" }, new[] { "Eisen", "Holz", "Beschlag", "Silber" })));
            Pruefe.Gleich("Silber", string.Join(", ", Warenbehaelter.Stapelwaren(Array.Empty<string>(), "", Array.Empty<string>(), new[] { "Silber" })), "Betrieb ohne Rezept");
        }),
    };
}
