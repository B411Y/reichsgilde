using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;
using System.Text.Json;

static class FrisurwahlTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Fremde Haarwurzeln an beiden Elben-Ohrnähten", () =>
        {
            var spiel = Path.GetDirectoryName(Datenpfad.Wirtschaft())!;
            using var k = JsonDocument.Parse(File.ReadAllText(Path.Combine(spiel, "haar_frisuren.json")));
            var daten = k.RootElement;
            byte[] Lesen(string pfad) => HaarAnpassung.Entpacken(File.ReadAllBytes(Path.Combine(spiel, "..", pfad[6..] + ".gz")));
            foreach (string ziel in new[] { "elb_m1", "elb_w1" })
            {
                var kopf = daten.GetProperty("koepfe").GetProperty(ziel);
                var netz = Lesen(kopf.GetProperty("ordner").GetString() + kopf.GetProperty("skalp").GetString());
                foreach (string id in new[] { "f01", "hw07", "zm06" })
                {
                    var tfx = Lesen(Frisurwahl.Ordner(daten, id) + id + ".tfx");
                    var anker = HaarAnpassung.Einpassen(tfx, netz, true);
                    Pruefe.Gleich(BitConverter.ToInt32(tfx, 4) * 32, anker.Length);
                }
            }
        });
        yield return ("Freie Frisurwahl und Bartregel für alle Völker und Geschlechter", () =>
        {
            var spiel = Path.GetDirectoryName(Datenpfad.Wirtschaft())!;
            using var k = JsonDocument.Parse(File.ReadAllText(Path.Combine(spiel, "haar_frisuren.json")));
            var daten = k.RootElement;
            foreach (var volk in new[] { Volk.Mensch, Volk.Zwerg, Volk.Halbling, Volk.Elb, Volk.Ork, Volk.Oger })
            foreach (var geschlecht in new[] { Geschlecht.Mann, Geschlecht.Frau })
            {
                bool kahl = volk is Volk.Ork or Volk.Oger;
                bool mann = geschlecht == Geschlecht.Mann;
                string ziel = (volk == Volk.Mensch ? "" : volk.ToString().ToLowerInvariant() + "_") + (mann ? "m" : "w");
                var liste = Frisurwahl.Alle(daten, ziel).ToArray();
                Pruefe.Gleich(kahl ? 0 : 79, liste.Select(f => f.Id).Distinct().Count());
                Pruefe.Gleich(kahl || volk == Volk.Elb ? 0 : mann ? 11 : volk == Volk.Zwerg ? 14 : 0,
                    Bartkatalog.BaerteFuer(volk, geschlecht).Count);
                foreach (var (id, _) in liste)
                {
                    int wert = Frisurwahl.Gen(ziel, id)!.Value;
                    Pruefe.Wahr(wert is >= 0 and <= 255, id);
                    Pruefe.Gleich(id, Frisurwahl.Form(daten, ziel, wert, true));
                    string pfad = Path.Combine(spiel, "..", Frisurwahl.Ordner(daten, id)[6..], id);
                    Pruefe.Wahr(File.Exists(pfad + ".tfx.gz") && File.Exists(pfad + ".png"), id);
                }
                for (int i = 0; i < 256; i++)
                    Pruefe.Wahr(kahl ? Frisurwahl.Form(daten, ziel, i, true) == "" :
                        liste.Any(f => f.Id == Frisurwahl.Form(daten, ziel, i, true)), ziel);
            }
        });
    }
}
