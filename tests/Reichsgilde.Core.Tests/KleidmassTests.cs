using System.Text.Json;
using System.Text.Json.Nodes;
using Reichsgilde;

/// <summary>Zuschnitt der Stadtkleidung je Körper (game/daten/kleidmass_*.json).</summary>
static class KleidmassTests
{
    private static readonly string[] Koerper = ["m_m1", "m_w1", "e_m1", "e_w1", "h_m1", "h_w1", "z_m1", "z_w1"];

    private static string Text(string koerper) => Datei($"kleidmass_{koerper}.json");

    private static string Datei(string name)
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d is not null; d = d.Parent)
        {
            var datei = Path.Combine(d.FullName, "game", "daten", name);
            if (File.Exists(datei)) return File.ReadAllText(datei);
        }
        throw new FileNotFoundException(name);
    }

    private static void Wahr(bool ok, string was) { if (!ok) throw new Exception(was); }

    private static void Reihe(string was, float[] ist, params float[] soll) =>
        Wahr(ist.SequenceEqual(soll), $"{was}: {string.Join(" ", ist)} statt {string.Join(" ", soll)}");

    private static void Abgelehnt(string koerper, Action<JsonObject> aendern)
    {
        var baum = JsonNode.Parse(Text(koerper))!.AsObject();
        aendern(baum);
        try { Kleidmass.Lesen(baum.ToJsonString()); }
        catch (Exception e) when (e is JsonException or InvalidDataException) { return; }
        throw new Exception("Fehlerhaftes Kleidmaß wurde angenommen");
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Kleidmaß: Menschen behalten ihren abgenommenen Zuschnitt", () =>
        {
            var m = Kleidmass.Lesen(Text("m_m1"));
            var w = Kleidmass.Lesen(Text("m_w1"));
            Reihe("Rockbreite m", m.RockBreite, .151f, .194f, .218f, .238f);
            Reihe("Rocktiefe m", m.RockTiefe, .118f, .162f, .19f, .193f);
            Reihe("Rock vor m", m.RockVor, 0, .029f, .004f, .004f);
            Reihe("Rockbreite w", w.RockBreite, .124f, .199f, .236f, .304f);
            Reihe("Rocktiefe w", w.RockTiefe, .096f, .171f, .195f, .24f);
            Reihe("Rock vor w", w.RockVor, 0, -.006f, -.006f, .042f);
            Reihe("Bund und Saum m", [m.BundUeber, m.BundVor, m.SaumHoehe, m.SaumBecken, m.Schrittweite, m.Kniekeil], .182f, .072f, .545f, .928f, .97f, .024f);
            Reihe("Bund und Saum w", [w.BundUeber, w.BundVor, w.SaumHoehe, w.SaumBecken, w.Schrittweite, w.Kniekeil], .171f, .032f, .132f, .865f, 1.03f, .018f);
            Reihe("Oberteil m", [m.RumpfAb, m.HalsY, m.KragenLeinen, m.Buendchen], 1.095f, 1.55f, .098f, .682f);
            Reihe("Oberteil w", [w.RumpfAb, w.HalsY, w.KragenLeinen, w.Buendchen], 1.021f, 1.438f, .112f, .618f);
            foreach (var x in new[] { m, w })
            {
                // Ohne Zusatzform, sonst weicht das Netz vom abgenommenen Stand ab.
                Wahr(x.RingBreite.Concat(x.RingTiefe).Concat(x.RingVor).Concat(x.RockQuer).All(v => v == 0), x.Koerper + ": Zusatzform muss null sein");
                Reihe(x.Koerper + " Anteile", [x.Schwung, x.Falten, x.Riemen, x.SchuhNeigung, x.SchuhHub, x.Zugabe, x.ZugabeAb], 1, 1, 1, 0, 0, .009f, .067f);
                // Achselglättung seit dem 22.12.2026 gegen die schwarze Tasche am Ärmelansatz, der Kragen bleibt ausgenommen.
                Reihe(x.Koerper + " Hals und Achsel", [x.HalsForm, x.AchselGlatt, x.AchselUmkreis], x.Koerper == "m_w1" ? [.76f, 12, .14f] : [.76f, 20, .16f]);
                Wahr(x.AchselKragenFrei, x.Koerper + ": Kragen von der Glättung ausgenommen");
                Pruefe.Gleich(0f, x.StrumpfTief);
                Reihe(x.Koerper + " Schuhmuster", x.SchuhMuster, 1, 1, 1);
                Wahr(x.Schuh.Length == 9 && x.Schuh.All(r => r.Length == 4), x.Koerper + ": Schuh ohne Versatz");
            }
        }),
        ("Kleidmaß: Bahnen der übrigen Völker fallen vom Gesäß an gerade oder weiter", () =>
        {
            foreach (var id in Koerper.Skip(2))
            {
                var x = Kleidmass.Lesen(Text(id));
                for (int i = 1; i < 4; i++)
                    Wahr(x.RockBreite[i] >= x.RockBreite[i - 1] && x.RockTiefe[i] >= x.RockTiefe[i - 1], $"{id}: Reihe {i} läuft wieder ein");
            }
        }),
        ("Kleidmaß: jede Datei gehört zu ihrem Körper und hält die Höhenfolge ein", () =>
        {
            foreach (var id in Koerper)
            {
                var x = Kleidmass.Lesen(Text(id));
                Pruefe.Gleich(id, x.Koerper);
                Wahr(x.SaumHoehe < x.SaumBecken && x.BundUeber > 0 && x.RumpfAb < x.HalsY, id + ": Saum, Becken, Bund, Hals");
                Wahr(x.HalsInnen <= x.ZugabeAb && x.ZugabeAb < x.HalsWeit, id + ": Halsansatz");
                Wahr(x.KragenNaht < x.KragenLeinen && x.KragenLeinen < x.KragenBorte, id + ": Kragen");
                Wahr(x.AermelAb < x.Buendchen && x.BeinAb < x.Schuh[0][0] - x.SchuhHub, id + ": Ärmel und Strumpf im Schuh (Schuhhöhe ab Sohle, der Hub kommt in der Bindepose dazu)");
                for (int i = 1; i < x.Schuh.Length; i++) Wahr(x.Schuh[i][0] < x.Schuh[i - 1][0], id + ": Schuhringe von oben nach unten");
            }
        }),
        ("Kleidmaß: Schuhspitze rundet sich ohne Kerbe, die Sohle bricht nicht schräg ab", () =>
        {
            foreach (var id in Koerper)
            {
                var s = Kleidmass.Lesen(Text(id)).Schuh;
                for (int i = 4; i <= 6; i++)
                {
                    // Der Ring darf nicht hinter der Verbindung seiner beiden Nachbarn zurückliegen (1 mm Spiel).
                    float t = (s[i - 1][0] - s[i][0]) / (s[i - 1][0] - s[i + 1][0]);
                    float soll = s[i - 1][3] + (s[i + 1][3] - s[i - 1][3]) * t;
                    Wahr(s[i][3] >= soll - .001f, $"{id}: Kerbe an der Spitze in Ring {i}, {s[i][3]} statt mindestens {soll}");
                }
                Wahr(s[7][1] >= .95f * s[6][1], $"{id}: Sohle {s[7][1]} deutlich schmaler als der Rand {s[6][1]}");
            }
        }),
        ("Kleidmaß: unvollständige Angaben werden abgelehnt", () =>
        {
            Abgelehnt("m_m1", b => b.Remove("HalsY"));
            Abgelehnt("m_m1", b => b["RockTiefe"] = new JsonArray(.1, .2, .3));
            Abgelehnt("h_m1", b => b.Remove("KragenLinie"));
            Abgelehnt("h_m1", b => b["KragenLinie"] = new JsonArray(.1, .2, .3));
            Abgelehnt("h_w1", b => b["RingVor"] = new JsonArray(0));
            Abgelehnt("e_m1", b => b["Schuh"]![0] = new JsonArray(.1, .2, .3));
        }),
        ("Kleidmaß: Innenlinie des Kragens ist geschlossen, links und rechts etwa gleich und läuft um den Hals", () =>
        {
            foreach (var id in Koerper)
            {
                var x = Kleidmass.Lesen(Text(id));
                var p = x.KragenLinie.Chunk(3).ToArray();
                Pruefe.Gleich(64, p.Length);
                var schritte = Enumerable.Range(0, 64).Select(i => p[i].Zip(p[(i + 1) % 64], (a, b) => (a - b) * (a - b)).Sum()).Select(q => MathF.Sqrt(q)).ToArray();
                Wahr(schritte.Min() > .001f && schritte.Max() < 4 * schritte.Average(), $"{id}: Schrittweite {schritte.Min()} bis {schritte.Max()}");
                Wahr(p.All(q => MathF.Abs(q[1] - x.HalsY) < .12f), id + ": Höhe am Hals");
                Wahr(Enumerable.Range(1, 31).All(i => MathF.Abs(p[i][1] - p[64 - i][1]) < .01f), id + ": links und rechts gleich hoch (1 cm Spiel, die Körper selbst sind leicht schief)");
                Wahr(p.Max(q => q[0]) > .02f && p.Min(q => q[0]) < -.02f && p[0][2] > p[32][2], id + ": vorn beginnend rund um den Hals");
            }
        }),
        ("Kleidmaß: Haube und Gugel der Halblingin sind vollständig gebunden", () =>
        {
            Pruefe.Gleich("h_w1", Kleidmass.Lesen(Text("h_w1")).Kopfschnitt);
            foreach (var (name, vorbild) in new[] { ("h_w1", "m_w1"), ("h_w1_gugel", "m_m1") })
            {
                using var neu = JsonDocument.Parse(Datei($"schnitt_{name}.json"));
                using var alt = JsonDocument.Parse(Datei($"schnitt_{vorbild}.json"));
                JsonElement n = neu.RootElement, a = alt.RootElement;
                int punkte = n.GetProperty("Punkte").GetArrayLength(), knochen = n.GetProperty("Knochen").GetArrayLength();
                foreach (var feld in new[] { "Normalen", "Muster", "Bindung", "Gewicht" })
                    Pruefe.Gleich(punkte, n.GetProperty(feld).GetArrayLength());
                // Die Haube der Halblingin ist eigens geformt und darf bis zu einem Zehntel mehr Dreiecke haben als das Vorbild.
                int dreiecke = n.GetProperty("Dreiecke").GetArrayLength(), soll = a.GetProperty("Dreiecke").GetArrayLength();
                Wahr(dreiecke >= soll && dreiecke <= (name == "h_w1" ? soll + soll / 10 : soll), $"{name}: {dreiecke} Dreiecke, Vorbild {soll}");
                Pruefe.Gleich(a.GetProperty("Kette").GetArrayLength(), n.GetProperty("Kette").GetArrayLength());
                Wahr(n.GetProperty("Bindung").EnumerateArray().All(b => b.GetArrayLength() == 4 && b.EnumerateArray().All(k => k.GetInt32() >= 0 && k.GetInt32() < knochen)), name + ": Bindung");
                Wahr(n.GetProperty("Gewicht").EnumerateArray().All(g => Math.Abs(g.EnumerateArray().Sum(w => w.GetDouble()) - 1) < .001), name + ": Gewichte ergeben eins");
            }
        }),
        ("Kleidmaß: Stadttracht tragen die Menschen, der Elb und die Halblingin", () =>
        {
            for (int art = 0; art < 10; art++) Pruefe.Gleich(art is 0 or 1 or 6 or 9, FigurenLod.Gewand(art) != null);
        }),
    };
}
