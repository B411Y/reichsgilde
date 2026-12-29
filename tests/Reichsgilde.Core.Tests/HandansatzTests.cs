using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.RegularExpressions;

/// <summary>
/// Eine Hand für alle: Jede Stelle, die einen Stadtkörper aufbaut, setzt dieselbe Handdatei an, und nirgends liegt noch eine alte Hand darunter
/// (docs/CHARAKTERBAUKASTEN.md).
/// </summary>
static class HandansatzTests
{
    private static readonly string[] Koerper = ["m_m1", "m_w1", "z_m1", "z_w1", "e_m1", "e_w1", "h_m1", "h_w1"];
    private static readonly Regex Finger = new("^(thumb|index|middle|ring|pinky)_0");

    /// <summary>Quelltexte des Spiels ohne Kommentarzeilen.</summary>
    private static IEnumerable<(string Datei, string Text)> Skripte() =>
        Directory.GetFiles(Path.Combine(Figurendateien.Spielordner(), "scripts"), "*.cs", SearchOption.AllDirectories).Order(StringComparer.Ordinal)
            .Select(d => (Path.GetFileName(d), string.Join('\n', File.ReadAllLines(d).Where(z => !z.TrimStart().StartsWith("//", StringComparison.Ordinal)))));

    private static int Zahl(string text, string gesucht) => text.Split(gesucht).Length - 1;

    /// <summary>Größtes Gewicht an einem Fingerknochen über alle Netze der Datei.</summary>
    private static float Fingergewicht(string pfad)
    {
        var glb = new FigurenGlb(File.ReadAllBytes(pfad));
        var knoten = glb.Json.GetProperty("nodes");
        float groesstes = 0;
        foreach (var n in knoten.EnumerateArray().Where(n => n.TryGetProperty("mesh", out _) && n.TryGetProperty("skin", out _)))
        {
            var finger = glb.Json.GetProperty("skins")[n.GetProperty("skin").GetInt32()].GetProperty("joints").EnumerateArray()
                .Select(j => Finger.IsMatch(knoten[j.GetInt32()].GetProperty("name").GetString()!)).ToArray();
            foreach (var teil in glb.Json.GetProperty("meshes")[n.GetProperty("mesh").GetInt32()].GetProperty("primitives").EnumerateArray())
            {
                var a = teil.GetProperty("attributes");
                int nr = a.GetProperty("JOINTS_0").GetInt32();
                var roh = glb.Werte(nr);
                var gelenk = glb.Json.GetProperty("accessors")[nr].GetProperty("componentType").GetInt32() == 5121
                    ? Array.ConvertAll(roh, b => (int)b) : MemoryMarshal.Cast<byte, ushort>(roh).ToArray().Select(x => (int)x).ToArray();
                var anteil = MemoryMarshal.Cast<byte, float>(glb.Werte(a.GetProperty("WEIGHTS_0").GetInt32()));
                for (int i = 0; i < gelenk.Length; i++) if (finger[gelenk[i]]) groesstes = Math.Max(groesstes, anteil[i]);
            }
        }
        return groesstes;
    }

    public static IEnumerable<(string, Action)> Alle() =>
    [
        ("Hand: Nur eine Stelle lädt sie, und jede Stelle mit einem Stadtkörper setzt sie an (am Quelltext)", () =>
        {
            foreach (var (datei, text) in Skripte())
            {
                if (datei != "Handansatz.cs") Pruefe.Wahr(!text.Contains("figuren/haende", StringComparison.Ordinal), $"{datei} lädt die Hand an Handansatz.cs vorbei");
                Pruefe.Gleich(Regex.Count(text, "\"figuren/koerper/[^;]*(;\\s*var modell = [^;]*)?Instantiate"), Zahl(text, "Handansatz.Setzen("), $"{datei}: Jeder Stadtkörper braucht seinen Handansatz.Setzen, sonst fehlen ihm die Hände");
            }
            foreach (var (datei, methode) in new[]
                     {
                         ("Stadtansicht.Koerper.cs", ") KoerperLaden(string datei)"), ("Stadtansicht.Einkleiden.cs", ") Backfigur(Koerperdaten art)"),
                         ("Stadtansicht.Kleiderprobe.cs", "internal static Kleidprobe KleidprobeBauen("), ("Stadtansicht.Domahtnisch.cs", ") DomBetendeArme()"),
                     })
                Pruefe.Wahr(UmzugKameraTests.Methode(UmzugKameraTests.Skript(datei), methode).Contains("Handansatz.Setzen(", StringComparison.Ordinal), $"{datei}, {methode}");
        }),
        ("Hand: Geänderte Handdatei oder Werte machen gespeicherte Kleidung ungültig (am Quelltext)", () =>
        {
            var schluessel = UmzugKameraTests.Methode(UmzugKameraTests.Skript("Stadtansicht.Kleiderablage.cs"), "private static IEnumerable<string> KleidungSchluessel(");
            foreach (string teil in new[] { "Handansatz.Netzdatei", "Handansatz.Werte" }) Pruefe.Wahr(schluessel.Contains(teil, StringComparison.Ordinal), teil);
        }),
        ("Hand: Kein Körper und keine Kleiderdatei trägt noch eigene Finger, jeder Körper hat seine Werte", () =>
        {
            using var werte = JsonDocument.Parse(File.ReadAllText(Path.Combine(Figurendateien.Spielordner(), "daten", "haende.json")));
            var liste = werte.RootElement.GetProperty("koerper").EnumerateObject().Select(k => k.Name).Order(StringComparer.Ordinal);
            Pruefe.Gleich(string.Join(",", Koerper.Order(StringComparer.Ordinal)), string.Join(",", liste));
            foreach (string id in Koerper)
                foreach (string datei in new[] { $"koerper/{id}.glb", $"kleidung/kleid_{id}.glb" })
                    Pruefe.Gleich(0f, Fingergewicht(Path.Combine(Figurendateien.Figurenordner(), datei)), datei + " trägt noch eine alte Hand");
            Pruefe.Wahr(Fingergewicht(Path.Combine(Figurendateien.Figurenordner(), "haende", "hand.glb")) > .9f, "Gegenprobe: An der Handdatei findet die Messung die Finger");
        }),
    ];
}
