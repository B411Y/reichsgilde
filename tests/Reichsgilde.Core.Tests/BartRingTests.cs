using Reichsgilde;
using System.Numerics;
using System.Runtime.InteropServices;

static class BartRingTests
{
    static void Kiefer()
    {
        // Zwei Wurzeln, die erste gehört zum kurzen Haar außerhalb der Flechte.
        Vector4[] anker = [new(0, 1, 2, 0), Vector4.Zero, new(0, 1, 2, 0), new(.25f, .5f, 0, 0)];
        var netz = new Vector4[3 * 17];
        netz[3] = Vector4.UnitX;
        netz[4] = Vector4.UnitY;
        netz[5] = Vector4.UnitZ;
        netz[^1] = -Vector4.UnitY;
        var formen = HaarBartKette.Kinnformen(anker, netz, 1);
        Pruefe.Gleich(new Vector3(.25f, .25f, .5f), formen[0]);
        Pruefe.Gleich(-.5f * Vector3.UnitY, formen[15]);
        Pruefe.Gleich(new Vector3(.625f, .125f, .25f), HaarBartKette.Kinnformen(anker, netz, 0)[0]);

        var h = new HaarKapsel[3];
        HaarKapsel.KinnHalsBrust(h, Quaternion.Identity, Vector3.Zero);
        var alt = h.ToArray();
        var weg = new Vector3(0, -.02f, -.004f);
        HaarKapsel.KinnHalsBrust(h, Quaternion.Identity, Vector3.Zero, weg);
        Pruefe.Gleich(alt[0].A + weg, h[0].A);
        Pruefe.Gleich(alt[1], h[1]);
        Pruefe.Gleich(alt[2], h[2]);
    }

    static void Ring()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !Directory.Exists(Path.Combine(d.FullName, "game/assets"))) d = d.Parent;
        for (int i = 1; i <= 4; i++)
        {
            var datei = Path.Combine(d!.FullName, $"game/assets/modelle/figuren/baerte/z_w{i}/lang_haupt.tfx.gz");
            var roh = HaarAnpassung.Entpacken(File.ReadAllBytes(datei));
            var p = MemoryMarshal.Cast<byte, Vector4>(roh.AsSpan(160, BitConverter.ToInt32(roh, 4) * 512));
            var k = new HaarBartKette(p, 768, 0, .016f);
            foreach (var stufe in Enum.GetValues<HaarStreifen.Stufe>())
            {
                var plan = HaarStreifen.Auswahl("zwergin_lang", stufe);
                Pruefe.Wahr(plan.Silberring && !HaarStreifen.Auswahl("zwergin_paar", stufe).Silberring, "nur lange Flechte");
                var band = HaarStreifen.Bauen(p, plan, 768, false);
                for (int j = 0; j < band.Kennung.Length; j += 2 * plan.Punkte)
                {
                    if (band.Kennung[j].X <= 768) continue;
                    int maske = 0;
                    for (int a = j; a < j + 2 * plan.Punkte; a += 2)
                    {
                        int punkt = (int)Math.Abs(band.Kennung[a].Y) - 1;
                        if (punkt is >= 27 and <= 29) maske |= 1 << (punkt - 27);
                        if (punkt == 28 && Vector3.Distance(band.Ort[a], k.Ruhe(8)) >= .0052f)
                            throw new Exception($"Ring außerhalb der Einschnürung z_w{i}");
                    }
                    Pruefe.Gleich(7, maske);
                }
            }
        }
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Kinnbewegung folgt den Hautankern und lässt Hals und Brust stehen", Kiefer);
        yield return ("Silberring – Einschnürung auf allen vier Köpfen und in drei Stufen", Ring);
    }
}
