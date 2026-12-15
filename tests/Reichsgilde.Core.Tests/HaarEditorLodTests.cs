using Reichsgilde;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text.Json;

static class HaarEditorLodTests
{
    static string Spiel()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
            if (File.Exists(Path.Combine(d.FullName, "game/daten/haar_physik.json")))
                return Path.Combine(d.FullName, "game");
        throw new FileNotFoundException();
    }

    static JsonDocument Daten(string name) =>
        JsonDocument.Parse(File.ReadAllBytes(Path.Combine(Spiel(), $"daten/haar_{name}.json")));
    static byte[] Roh(string name) => HaarAnpassung.Entpacken(File.ReadAllBytes(
        Path.Combine(Spiel(), "assets/modelle/figuren", name + ".gz")));

    static void M04()
    {
        using var physik = Daten("physik");
        var formen = physik.RootElement.GetProperty("formen");
        foreach (var form in formen.EnumerateObject())
            Pruefe.Gleich(form.Name == "m04", form.Value.TryGetProperty("editor_lod", out _));
        var auswahl = formen.GetProperty("m04").GetProperty("editor_lod").GetString()!;
        var plan = HaarStreifen.Auswahl("m04", HaarStreifen.Stufe.Editor);
        var t = Roh("frisuren/m/m04.tfx");
        int n = BitConverter.ToInt32(t, 4);
        var p = MemoryMarshal.Cast<byte, Vector4>(t.AsSpan(160, n * 512));
        var alt = HaarStreifen.Bauen(p, plan, n, false);
        var neu = HaarStreifen.EditorM04(alt, auswahl);
        Pruefe.Gleich(1568 * 90, neu.Index.Length);
        Pruefe.Wahr(ReferenceEquals(alt.Ort, neu.Ort) && ReferenceEquals(alt.Kennung, neu.Kennung) &&
            ReferenceEquals(alt.Tangente, neu.Tangente), "Originalpunkte");
        int letzte = -1;
        for (int i = 0; i < neu.Index.Length; i += 90)
        {
            int g = neu.Index[i] / 32;
            Pruefe.Wahr(g > letzte && g < n &&
                neu.Index.AsSpan(i, 90).SequenceEqual(alt.Index.AsSpan(g * 90, 90)), "Ganzes Originalband");
            letzte = g;
        }
    }

    static void Vollbart()
    {
        using var daten = Daten("baerte");
        int summe = 0;
        foreach (var kopf in daten.RootElement.GetProperty("koepfe").EnumerateObject())
        foreach (var bart in kopf.Value.GetProperty("baerte").EnumerateObject())
        {
            bool hat = bart.Value.TryGetProperty("editor_lod", out var lod);
            Pruefe.Gleich(kopf.Name == "zwerg_m1" && bart.Name == "zwerg_vollbart_41d", hat);
            if (!hat) continue;
            foreach (var teil in lod.EnumerateObject())
            {
                var t = Roh($"baerte/z_m1/vollbart_{teil.Name}.tfx");
                int n = BitConverter.ToInt32(t, 4);
                Pruefe.Gleich(16, BitConverter.ToInt32(t, 8));
                int gruppe = teil.Name switch { "haupt" or "uebergang" => 5, "schnauzer" => 3, _ => 4 };
                var bits = Convert.FromBase64String(teil.Value.GetString()!);
                Pruefe.Gleich((n / 64 + 1) * 64 * gruppe, bits.Length * 8);
                var jeNetz = new int[4];
                for (int i = 0; i < bits.Length * 8; i++)
                {
                    bool an = (bits[i >> 3] & (1 << (i & 7))) != 0;
                    if (i % gruppe == 0) Pruefe.Gleich(i < n * gruppe, an);
                    if (an && i >= n * gruppe)
                    {
                        Pruefe.Wahr(teil.Name is "kinn" or "kotelette", "Äußerer Folgestreifen");
                        var anker = Roh($"baerte/z_m1/vollbart_{teil.Name}.anker");
                        Pruefe.Gleich(n, BitConverter.ToInt32(anker, 0));
                        Pruefe.Gleich(16, BitConverter.ToInt32(anker, 4));
                        Pruefe.Gleich(8 + n * 16 * 192, anker.Length);
                        Pruefe.Wahr(i / gruppe < n + 64 - n % 64, "Zusatzzeile");
                    }
                    if (an) { jeNetz[i % 4]++; summe++; }
                }
                Pruefe.Wahr(jeNetz.All(netz => netz > 0), teil.Name);
            }
        }
        Pruefe.Gleich(5760, summe);
    }

    static void Flechtbart()
    {
        using var physik = Daten("physik");
        var eintrag = physik.RootElement.GetProperty("baerte").GetProperty("zwergin_lang");
        Pruefe.Gleich(1, eintrag.GetProperty("ketten").GetInt32());
        Pruefe.Gleich(768, eintrag.GetProperty("ab_leitstraehne").GetInt32());
        Pruefe.Gleich(10, HaarBartKette.Anzahl);
        for (int kopf = 1; kopf <= 4; kopf++)
        {
            var pfad = $"baerte/z_w{kopf}/";
            var daten = Roh(pfad + "kopfdaten.bin");
            int nv = BitConverter.ToInt32(daten, 0), nt = BitConverter.ToInt32(daten, 4);
            Pruefe.Gleich(16, BitConverter.ToInt32(daten, 8));
            int ring = BitConverter.ToInt32(daten, 16);
            Pruefe.Wahr(daten.Length >= 20 + ring * 4 + nt * 12 + nv * 12 * 17, "Formtextur");
            var t = Roh(pfad + "lang_haupt.tfx");
            int n = BitConverter.ToInt32(t, 4);
            Pruefe.Gleich(2048, n);
            Pruefe.Gleich(32, BitConverter.ToInt32(t, 8));
            var anker = MemoryMarshal.Cast<byte, Vector4>(Roh(pfad + "lang_haupt.anker").AsSpan());
            Pruefe.Gleich(2 * n, anker.Length);
            for (int i = 0; i < n; i++)
            for (int e = 0; e < 3; e++)
            {
                float v = anker[2 * i][e];
                if (!float.IsInteger(v) || v < 0 || v >= nv) throw new Exception($"Hautindex {i}");
            }
            var p = MemoryMarshal.Cast<byte, Vector4>(t.AsSpan(160, n * 512));
            foreach (var stufe in Enum.GetValues<HaarStreifen.Stufe>())
            {
                var netz = HaarStreifen.Bauen(p, HaarStreifen.Auswahl("zwergin_lang", stufe), 768, false);
                foreach (var uv in netz.Kennung)
                    if (uv.X < 1 || uv.X > n || Math.Abs(uv.Y) is < 1 or > 32)
                        throw new Exception("Strähnenadresse");
                Pruefe.Wahr(netz.Index.All(i => (uint)i < netz.Ort.Length), "Indexpuffer");
            }
        }
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("M04 – vollständige Bänder mit identischen Punkten", M04);
        yield return ("41d – alle Leitsträhnen und gültige Zusatzzeilen", Vollbart);
        yield return ("Flechtbart – alle Adressen für vier Köpfe und drei Stufen", Flechtbart);
    }
}
