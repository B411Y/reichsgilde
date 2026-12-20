using System.Text.Json;

internal static class KopfschnittTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Gugel folgt Kopf, Hals und Schultern", () => Schnitt("m_m1", 1814, 3));
        yield return ("Leinenkappe bleibt am Kopf", () => Schnitt("m_w1", 1671.5, 0));
    }

    private static void Schnitt(string id, double scheitel, int kette)
    {
        var ort = new DirectoryInfo(AppContext.BaseDirectory);
        while (ort != null && !File.Exists(Path.Combine(ort.FullName, "Reichsgilde.sln")))
            ort = ort.Parent;
        var pfad = Path.Combine(ort!.FullName, "game", "daten", $"schnitt_{id}.json");
        using var datei = JsonDocument.Parse(File.ReadAllBytes(pfad));
        var s = datei.RootElement;
        var p = s.GetProperty("Punkte");
        var knochen = s.GetProperty("Knochen");
        var namen = new HashSet<string>();
        Pruefe.Gleich(kette, s.GetProperty("Kette").GetArrayLength());
        Pruefe.Gleich(scheitel, p.EnumerateArray().Max(v => v[1].GetDouble()));
        foreach (var feld in new[] { "Gewicht", "Bindung", "Normalen", "Muster" })
            Pruefe.Gleich(p.GetArrayLength(), s.GetProperty(feld).GetArrayLength());
        for (int i = 0; i < p.GetArrayLength(); i++)
        {
            var w = s.GetProperty("Gewicht")[i];
            var b = s.GetProperty("Bindung")[i];
            double summe = 0;
            for (int j = 0; j < 4; j++)
            {
                double anteil = w[j].GetDouble();
                Pruefe.Wahr(anteil is >= 0 and <= 1, $"Gewicht an Ecke {i}");
                if (anteil == 0) continue;
                summe += anteil;
                var name = knochen[b[j].GetInt32()].GetString()!;
                namen.Add(name);
                if (kette == 0 || p[i][1].GetDouble() > 1625 && !name.StartsWith("Gugel_"))
                    Pruefe.Gleich("Head", name);
            }
            Pruefe.Wahr(Math.Abs(summe - 1) < 1e-5, $"Gewichtssumme an Ecke {i}");
        }
        foreach (var d in s.GetProperty("Dreiecke").EnumerateArray())
            foreach (var v in d.EnumerateArray())
                Pruefe.Wahr((uint)v.GetInt32() < p.GetArrayLength(), "Dreiecksindex im Schnitt");
        if (kette > 0)
            foreach (var name in new[] { "Head", "neck_01", "spine_03", "clavicle_l", "clavicle_r", "Gugel_0", "Gugel_1" })
                Pruefe.Wahr(namen.Contains(name), "Bindung fehlt für " + name);
    }
}
