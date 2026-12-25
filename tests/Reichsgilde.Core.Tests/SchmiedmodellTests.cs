using System.Text.Json;
using Reichsgilde;

static class SchmiedmodellTests
{
    static string Spielordner() => Path.GetDirectoryName(Path.GetDirectoryName(Datenpfad.Wirtschaft()))!;

    /// <summary>Alle Knotennamen einer .glb (JSON-Block am Dateianfang).</summary>
    static HashSet<string> KnotenNamen(string pfad)
    {
        var daten = File.ReadAllBytes(pfad);
        var laenge = BitConverter.ToInt32(daten, 12);
        using var dok = JsonDocument.Parse(new ReadOnlyMemory<byte>(daten, 20, laenge));
        return dok.RootElement.GetProperty("nodes").EnumerateArray().Where(n => n.TryGetProperty("name", out _)).Select(n => n.GetProperty("name").GetString()!).ToHashSet();
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Schmiedmodell: Stufe 1 Neubau flach, Stufe 2 schmied_s2, Stufe 3 schmied_s3", () =>
        {
            Pruefe.Gleich(Schmiedmodell.Eins, Schmiedmodell.Aussen(Schmiedmodell.AltAussen, 1, alt: false), "Stufe 1");
            Pruefe.Gleich("gebaeude/neubau/schmied_s2", Schmiedmodell.Aussen(Schmiedmodell.AltAussen, 2, alt: false), "Stufe 2");
            Pruefe.Gleich("gebaeude/neubau/schmied_s3", Schmiedmodell.Aussen(Schmiedmodell.AltAussen, 3, alt: false), "Stufe 3");
            Pruefe.Gleich(Schmiedmodell.Eins, Schmiedmodell.Innen(1, alt: false), "innen Stufe 1");
            Pruefe.Gleich(Schmiedmodell.Zwei, Schmiedmodell.Innen(2, alt: false), "innen Stufe 2: dieselbe Szene, nicht der alte Raum");
            Pruefe.Gleich(Schmiedmodell.Drei, Schmiedmodell.Innen(3, alt: false), "innen Stufe 3: dieselbe Szene, nicht der alte Raum");
        }),
        ("Schmiedmodell: --schmiedalt=1 wirkt nur auf Stufe 1, andere Modelle bleiben", () =>
        {
            Pruefe.Gleich(Schmiedmodell.AltAussen, Schmiedmodell.Aussen(Schmiedmodell.AltAussen, 1, alt: true), "alt Stufe 1");
            Pruefe.Gleich(Schmiedmodell.AltInnen, Schmiedmodell.Innen(1, alt: true), "alt innen Stufe 1");
            Pruefe.Gleich(Schmiedmodell.Zwei, Schmiedmodell.Aussen(Schmiedmodell.AltAussen, 2, alt: true), "Stufe 2 immer Neubau");
            Pruefe.Gleich(Schmiedmodell.Zwei, Schmiedmodell.Innen(2, alt: true), "innen Stufe 2 immer Neubau");
            Pruefe.Gleich(Schmiedmodell.Drei, Schmiedmodell.Aussen(Schmiedmodell.AltAussen, 3, alt: true), "Stufe 3 immer Neubau");
            Pruefe.Gleich(Schmiedmodell.Drei, Schmiedmodell.Innen(3, alt: true), "innen Stufe 3 immer Neubau");
            Pruefe.Gleich("gebaeude/tischler", Schmiedmodell.Aussen("gebaeude/tischler", 2, alt: false), "fremdes Modell");
            Pruefe.Gleich(Schmiedmodell.AltAussen, Schmiedmodell.Aussen(Schmiedmodell.AltAussen, 0, alt: false), "ohne Stufe");
            Pruefe.Wahr(Schmiedmodell.IstNeubau(Schmiedmodell.Eins) && Schmiedmodell.IstNeubau(Schmiedmodell.Zwei) && Schmiedmodell.IstNeubau(Schmiedmodell.Drei), "Neubauten");
            Pruefe.Wahr(!Schmiedmodell.IstNeubau(Schmiedmodell.AltAussen) && !Schmiedmodell.IstNeubau(Schmiedmodell.AltInnen), "alte Modelle");
        }),
        ("Schmiedmodell: Ausbau 1 → 2 → 3 baut jedes Mal neu, gleiche Stufe nicht", () =>
        {
            // Der alte Vergleich (Neubau ja/nein) übersah 1 → 2, weil beide Stufen Neubauten sind.
            Pruefe.Wahr(Schmiedmodell.Wechselt(1, 2, alt: false), "1 → 2");
            Pruefe.Wahr(Schmiedmodell.Wechselt(2, 3, alt: false), "2 → 3");
            Pruefe.Wahr(Schmiedmodell.Wechselt(1, 3, alt: false), "1 → 3");
            Pruefe.Wahr(Schmiedmodell.Wechselt(3, 2, alt: false), "Neuladen mit kleinerer Stufe");
            Pruefe.Wahr(!Schmiedmodell.Wechselt(2, 2, alt: false), "2 bleibt 2");
            Pruefe.Wahr(!Schmiedmodell.Wechselt(1, 1, alt: false), "1 bleibt 1");
            Pruefe.Wahr(Schmiedmodell.Wechselt(1, 2, alt: true), "alt: 1 → 2 wird Neubau");
            Pruefe.Wahr(Schmiedmodell.Wechselt(2, 3, alt: true), "alt: 2 → 3");
            Pruefe.Wahr(Schmiedmodell.Wechselt(1, 3, alt: true), "alt: 1 → 3 wird Neubau");
            Pruefe.Wahr(!Schmiedmodell.Wechselt(3, 3, alt: false), "3 bleibt 3");
        }),
        ("Schmiedmodell: Neuladen wählt dieselbe Datei wie der Ausbau", () =>
        {
            // Ein geladener Spielstand baut das Haus frisch mit der Stufe des Kerns. Im laufenden Spiel baut das Haus nur neu, wenn Wechselt es sagt;
            // trotzdem muss danach dieselbe Datei stehen wie nach dem Neuladen – für jede Ausgangs- und Zielstufe.
            foreach (var alt in new[] { false, true })
                for (var von = 1; von <= 3; von++)
                    for (var nach = 1; nach <= 3; nach++)
                    {
                        var gezeigt = Schmiedmodell.Aussen(Schmiedmodell.AltAussen, von, alt);
                        if (Schmiedmodell.Wechselt(von, nach, alt)) gezeigt = Schmiedmodell.Aussen(Schmiedmodell.AltAussen, nach, alt);
                        Pruefe.Gleich(Schmiedmodell.Aussen(Schmiedmodell.AltAussen, nach, alt), gezeigt, $"Ausbau {von} → {nach} (alt {alt}) gleich Neuladen auf {nach}");
                    }
        }),
        ("Schmiedmodell: Außen- und Innendatei passen je Stufe zusammen und liegen im Spiel", () =>
        {
            foreach (var alt in new[] { false, true })
                for (var stufe = 1; stufe <= 3; stufe++)
                {
                    var aussen = Schmiedmodell.Aussen(Schmiedmodell.AltAussen, stufe, alt);
                    var innen = Schmiedmodell.Innen(stufe, alt);
                    if (Schmiedmodell.IstNeubau(aussen)) Pruefe.Gleich(aussen, innen, $"Neubau Stufe {stufe}: eine Szene für Stadt und Raum");
                    else Pruefe.Gleich(Schmiedmodell.AltInnen, innen, $"altes Modell Stufe {stufe}: eigener Raum");
                    Pruefe.Wahr(!Schmiedmodell.IstNeubau(aussen) || Schmiedmodell.IstNeubau(innen), $"Stufe {stufe}: außen Neubau heißt innen Neubau");
                    foreach (var datei in new[] { aussen, innen })
                        Pruefe.Wahr(File.Exists(Path.Combine(Spielordner(), "assets", "modelle", datei + ".glb")), $"{datei}.glb fehlt");
                }
        }),
        ("Schmiedmodell: Eisentür ersetzt die Holztür, Großer Blasebalg den kleinen – beide Knoten stehen im Modell", () =>
        {
            Pruefe.Gleich("Eisentuer", Schmiedmodell.ErsetztDurch("Holztuer"), "Holztür");
            Pruefe.Gleich("Blasebalg", Schmiedmodell.ErsetztDurch("Grundausstattung"), "kleiner Blasebalg");
            Pruefe.Wahr(Schmiedmodell.ErsetztDurch("Esse") is null && Schmiedmodell.ErsetztDurch("Einrichtung_Regale") is null, "sonst nichts");
            // Im Modell müssen der ersetzte Knoten und die Einrichtung stehen, sonst bliebe die Regel ohne Wirkung (Namen aus dem glTF-Kopf).
            foreach (var datei in new[] { Schmiedmodell.Zwei, Schmiedmodell.Drei })
            {
                var namen = KnotenNamen(Path.Combine(Spielordner(), "assets", "modelle", datei + ".glb"));
                foreach (var (knoten, kennung) in new[] { ("Holztuer", "Eisentuer"), ("Grundausstattung", "Blasebalg") })
                {
                    Pruefe.Gleich(kennung, Schmiedmodell.ErsetztDurch(knoten), knoten);
                    Pruefe.Wahr(namen.Contains(knoten), $"{datei}: {knoten} im Modell");
                    Pruefe.Wahr(namen.Contains("Einrichtung_" + kennung), $"{datei}: Einrichtung_{kennung} im Modell");
                }
            }
        }),
        ("Schmiedmodell: Goldschmiede mit vier Plätzen, zwei Schornsteinen, zwei Glutlichtern und allen zehn Käufen", () =>
        {
            var namen = KnotenNamen(Path.Combine(Spielordner(), "assets", "modelle", Schmiedmodell.Drei + ".glb"));
            Pruefe.Wahr(namen.Contains("Stufe3") && !namen.Contains("Stufe2"), "Flügel heißt Stufe3, sonst blendet die Stadt ihn aus");
            Pruefe.Gleich(4, namen.Count(n => n.StartsWith("Arbeit_")), "Arbeitsplätze");
            Pruefe.Gleich(4, namen.Count(n => n.StartsWith("Werkstueck_")), "Werkstücke");
            Pruefe.Gleich(2, namen.Count(n => n.StartsWith("Anker_Schornstein")), "Schornsteine");
            Pruefe.Gleich(1, KnotenNamen(Path.Combine(Spielordner(), "assets", "modelle", Schmiedmodell.Zwei + ".glb")).Count(n => n.StartsWith("Anker_Schornstein")), "Stufe 2 behält einen Schornstein");
            Pruefe.Wahr(namen.Contains("Licht_1") && namen.Contains("Licht_2"), "zwei Glutlichter");
            Pruefe.Wahr(namen.Contains("Blick_Werk_L3") && namen.Contains("Blick_Lager_L2"), "Blickpunkte auf Goldbereich und Lehrlingsstube");
            var kaeufe = new[] { "Werkzeug1", "Werkzeug2", "Regale", "Loeschfass", "Schuerzen", "Blasebalg", "Eisentuer", "Schleifstein", "Ladentheke", "Lehrlingsstube" };
            foreach (var kennung in kaeufe) Pruefe.Wahr(namen.Contains("Einrichtung_" + kennung), "Einrichtung_" + kennung);
            Pruefe.Gleich(kaeufe.Length, namen.Count(n => n.StartsWith("Einrichtung_")), "keine weitere Einrichtung");
        }),
        ("Schmiedmodell: Ausblendregel der Stadt (Bedienziele, Einrichtung, Schleifbock, Fernfassung)", () =>
        {
            foreach (var name in new[] { "Bedienung_Produktion_Amboss", "Bedienung_Produktion_Werkbank", "Bedienung_Einrichten_Werkzeugwand", "Bedienung_Personal_Buch",
                         "Bedienung_Lager_Regal", "Bedienung_Lager_Kisten", "Grundausstattung", "Einrichtung_Werkzeug1", "Einrichtung_Werkzeug2", "Einrichtung_Blasebalg",
                         "Einrichtung_Regale", "Einrichtung_Loeschfass", "Einrichtung_Eisentuer", "Einrichtung_Schuerzen",
                         "Einrichtung_Schleifstein", "Einrichtung_Ladentheke", "Einrichtung_Lehrlingsstube" })
                Pruefe.Gleich(Schmiedmodell.Stadtsicht.Nie, Schmiedmodell.Sicht(name), name);
            Pruefe.Gleich(Schmiedmodell.Stadtsicht.NachZustand, Schmiedmodell.Sicht("Bedienung_Karren_Hoftor"), "Nebentor bleibt");
            Pruefe.Gleich(Schmiedmodell.Stadtsicht.NurNah, Schmiedmodell.Sicht("Schleifbock"), "Schleifbock nur nah");
            Pruefe.Gleich(Schmiedmodell.Stadtsicht.NurNah, Schmiedmodell.Sicht("Nahdetails"), "Nahdetails");
            Pruefe.Gleich(Schmiedmodell.Stadtsicht.NurNah, Schmiedmodell.Sicht("Glutbett"), "Glutbett");
            Pruefe.Gleich(Schmiedmodell.Stadtsicht.NurFern, Schmiedmodell.Sicht("FernDach"), "FernDach");
            foreach (var name in new[] { "Geruest", "Leerstand", "Stufe2", "Stufe3", "Schlot", "Schlot2", "Wappen", "Fahne", "Haus", "Holztuer", "Raum_Werk" })
                Pruefe.Gleich(Schmiedmodell.Stadtsicht.NachZustand, Schmiedmodell.Sicht(name), name);
        }),
        ("Schmiedmodell: im Raum aus sind Fernfassung, Schild, Fahne, Gerüst und Bretter", () =>
        {
            foreach (var name in new[] { "FernDach", "Wappen", "Fahne", "Geruest", "Leerstand" })
                Pruefe.Wahr(Schmiedmodell.InnenAus(name), name);
            foreach (var name in new[] { "Schleifbock", "Grundausstattung", "Nahdetails", "Stufe2", "Raum_Werk", "Einrichtung_Blasebalg" })
                Pruefe.Wahr(!Schmiedmodell.InnenAus(name), name);
        }),
        ("Schmiedmodell: helles Holz nur für Honigholz mit Eckenfarbe", () =>
        {
            Pruefe.Wahr(Schmiedmodell.HellesHolz("Schmied_Honig", eckenfarbe: true), "Goldschmiede");
            Pruefe.Wahr(!Schmiedmodell.HellesHolz("Schmied_Honig", eckenfarbe: false), "ohne Eckenfarbe der Stoff aus der Datei (Stufe 1 und 2)");
            Pruefe.Wahr(!Schmiedmodell.HellesHolz("Schmied_Eiche", eckenfarbe: true) && !Schmiedmodell.HellesHolz("Schmied_Sand", eckenfarbe: true), "sonst nichts");
        }),
        ("Schmiedmodell: Eckenfarbe nur am Honigholz der Goldschmiede, bisheriges Holz steht mit 1/Faktor", () =>
        {
            foreach (var datei in new[] { Schmiedmodell.Eins, Schmiedmodell.Zwei })
                Pruefe.Wahr(Eckenfarben(datei).All(f => f.Grau is null), $"{datei}: keine Eckenfarbe, sonst ändert sich Stufe 1 oder 2");
            var drei = Eckenfarben(Schmiedmodell.Drei);
            Pruefe.Wahr(drei.All(f => (f.Grau is not null) == (f.Material == "Schmied_Honig")), "Eckenfarbe genau an den Honigholzflächen");
            var haeufigster = drei.SelectMany(f => f.Grau ?? Array.Empty<ushort>()).GroupBy(g => g).MaxBy(g => g.Count())!.Key;
            Pruefe.Wahr(Math.Abs(haeufigster / 65535f - 1 / Schmiedmodell.HolzFaktor) < .001f, "Faktor im Code passt zum Modell (ZIER_F in zier_farbe.py)");
        }),
    };

    /// <summary>Je Fläche der .glb: Material und Rotwerte der Eckenfarbe (null ohne COLOR_0; 16 Bit normiert, wie der Export sie schreibt).</summary>
    static List<(string Material, ushort[]? Grau)> Eckenfarben(string datei)
    {
        var daten = File.ReadAllBytes(Path.Combine(Spielordner(), "assets", "modelle", datei + ".glb"));
        var laenge = BitConverter.ToInt32(daten, 12);
        using var dok = JsonDocument.Parse(new ReadOnlyMemory<byte>(daten, 20, laenge));
        var w = dok.RootElement;
        var stoffe = w.GetProperty("materials").EnumerateArray().Select(m => m.GetProperty("name").GetString()!).ToArray();
        var ergebnis = new List<(string, ushort[]?)>();
        foreach (var netz in w.GetProperty("meshes").EnumerateArray())
            foreach (var flaeche in netz.GetProperty("primitives").EnumerateArray())
            {
                var stoff = stoffe[flaeche.GetProperty("material").GetInt32()];
                if (!flaeche.GetProperty("attributes").TryGetProperty("COLOR_0", out var nummer))
                {
                    ergebnis.Add((stoff, null));
                    continue;
                }
                var zugriff = w.GetProperty("accessors")[nummer.GetInt32()];
                var sicht = w.GetProperty("bufferViews")[zugriff.GetProperty("bufferView").GetInt32()];
                Pruefe.Gleich(5123, zugriff.GetProperty("componentType").GetInt32(), $"{datei}: Eckenfarbe in 16 Bit");
                var schritt = zugriff.GetProperty("type").GetString() == "VEC4" ? 8 : 6;
                var anfang = 20 + laenge + 8 + Versatz(sicht) + Versatz(zugriff);
                var grau = new ushort[zugriff.GetProperty("count").GetInt32()];
                for (var k = 0; k < grau.Length; k++) grau[k] = BitConverter.ToUInt16(daten, anfang + k * schritt);
                ergebnis.Add((stoff, grau));
            }
        return ergebnis;

        static int Versatz(JsonElement e) => e.TryGetProperty("byteOffset", out var v) ? v.GetInt32() : 0;
    }
}
