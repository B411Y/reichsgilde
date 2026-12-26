using System.Text.Json;
using Reichsgilde;
using Reichsgilde.Core.Wirtschaft;

/// <summary>Die Kisten der Warenstapel im Lager (Warenbehaelter.cs, Stadtansicht.Warenkisten.cs): Zuordnung, Stapelmaße und die Modelldateien.</summary>
static class WarenbehaelterTests
{
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusJson(Testdaten.WirtschaftJson));

    static string Datei(string res) => Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(Datenpfad.Wirtschaft()))!, res["res://".Length..]);

    static Warenbehaelter ImSpiel(string ware) => Warenbehaelter.Fuer(Daten.Value, ware, res => File.Exists(Datei(res)));

    /// <summary>Kopfdaten einer GLB: je Netz Name, Unter- und Oberkante, Eckenzahl und ob es eine zweite UV-Lage hat.</summary>
    static List<(string Name, float Unten, float Oben, int Ecken, bool Uv2)> Netze(string pfad)
    {
        var bytes = File.ReadAllBytes(pfad);
        using var dok = JsonDocument.Parse(new ReadOnlyMemory<byte>(bytes, 20, BitConverter.ToInt32(bytes, 12)));
        var j = dok.RootElement;
        return j.GetProperty("meshes").EnumerateArray().Select(m =>
        {
            var felder = m.GetProperty("primitives")[0].GetProperty("attributes");
            var ort = j.GetProperty("accessors")[felder.GetProperty("POSITION").GetInt32()];
            return (m.GetProperty("name").GetString()!, ort.GetProperty("min")[1].GetSingle(), ort.GetProperty("max")[1].GetSingle(), ort.GetProperty("count").GetInt32(), felder.TryGetProperty("TEXCOORD_1", out _));
        }).ToList();
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Warenkisten: Silber in der Reisekiste, Beschlag, Dolch und Silberring in der Nagelkiste, alles andere bleibt Quader", () =>
        {
            Pruefe.Gleich(Warenbehaelter.Reisekiste, ImSpiel("Silber"));
            foreach (var ware in new[] { "Beschlag", "Dolch", "Silberring" }) Pruefe.Gleich(Warenbehaelter.Nagelkiste, ImSpiel(ware), ware);
            Pruefe.Gleich("Beschlag, Dolch, Silber, Silberring", string.Join(", ", Daten.Value.Waren.Keys.Where(w => ImSpiel(w).HatModell).Order(StringComparer.Ordinal)));
        }),
        ("Warenkisten: Eisen und die Stufen 2 und 3 bleiben Quader, auch wenn es ein Zeichenbild gäbe", () =>
        {
            Pruefe.Gleich(Warenbehaelter.Quader, Warenbehaelter.Fuer(Daten.Value, "Eisen", _ => true));
            foreach (var ware in Daten.Value.Waren.Keys.Where(w => w != "Eisen"))
                Pruefe.Gleich(Warenwertigkeit.Stufe(Daten.Value, ware) switch { 0 => Warenbehaelter.Reisekiste, 1 => Warenbehaelter.Nagelkiste, _ => Warenbehaelter.Quader },
                    Warenbehaelter.Fuer(Daten.Value, ware, _ => true), ware);
        }),
        ("Warenkisten: fehlt ein Bild oder ein Modell, bleibt der Quader", () =>
        {
            foreach (var ware in new[] { "Silber", "Dolch" })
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
        ("Warenkisten: Modelle stehen lückenlos aufeinander, beide Farbfassungen haben ein Netz, jede Stufe das Zeichenfeld", () =>
        {
            foreach (var kiste in new[] { Warenbehaelter.Reisekiste, Warenbehaelter.Nagelkiste })
            {
                var teile = new[] { "a", "b", "fern" }.ToDictionary(t => t, t => Netze(Datei($"res://assets/modelle/{kiste.Modell(t)}.glb")));
                Pruefe.Gleich(teile["a"].Single(), teile["b"].Single(), kiste.Name);
                Pruefe.Gleich(2, teile["fern"].Count, kiste.Name);
                Pruefe.Wahr(teile["fern"][0].Name.EndsWith("_Fern1") && teile["fern"][1].Name.EndsWith("_Fern2"), kiste.Name + ": Reihenfolge der Fernstufen");
                foreach (var netz in teile.Values.SelectMany(n => n))
                {
                    Pruefe.Ungefaehr(-kiste.Sockel, netz.Unten, 0.001);
                    Pruefe.Ungefaehr(kiste.Lage, netz.Oben - netz.Unten, 0.001);
                    Pruefe.Wahr(netz.Uv2, netz.Name + ": zweite UV-Lage fehlt");
                }
            }
        }),
    };
}
