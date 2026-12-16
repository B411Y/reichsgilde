using Reichsgilde;
using System.Numerics;
using System.Runtime.InteropServices;

static class BartProfilTests
{
    static void Profil()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !Directory.Exists(Path.Combine(d.FullName, "game/assets"))) d = d.Parent;
        var h = new HaarKapsel[3];
        for (int i = 1; i <= 4; i++)
        {
            var pfad = Path.Combine(d!.FullName, $"game/assets/modelle/figuren/baerte/z_w{i}/lang_haupt.tfx.gz");
            var roh = HaarAnpassung.Entpacken(File.ReadAllBytes(pfad));
            var p = MemoryMarshal.Cast<byte, Vector4>(roh.AsSpan(160, BitConverter.ToInt32(roh, 4) * 512));
            var k = new HaarBartKette(p, 768, 0, .016f);
            var frontal = new Vector3[HaarBartKette.Anzahl];
            foreach (int grad in new[] { 0, 25, 45, 65, 90, 120, 180, 270 })
            {
                var q = Quaternion.CreateFromAxisAngle(Vector3.UnitY, grad * MathF.PI / 180);
                HaarKapsel.KinnHalsBrust(h, q, Vector3.Zero, koerper: q);
                k.Start(q, Vector3.Zero);
                // Ein langsames Bild setzt die Kette zurück und rechnet drei Teilschritte.
                for (int j = 0; j < 3; j++) k.Takt(q, Vector3.Zero, h, 9.81f, .13f, .33f, 12);
                if (grad == 0) k.Ort.CopyTo(frontal, 0);
                for (int j = 1; j < k.Ort.Length; j++)
                {
                    Pruefe.Wahr(k.Ort[j].Y < k.Ort[j - 1].Y, $"Flechte z_w{i} bei {grad} Grad, Glied {j}");
                    Pruefe.Wahr(Vector3.Distance(k.Ort[j], Vector3.Transform(frontal[j], q)) < .0001f,
                        $"Drehung verschiebt z_w{i} bei {grad} Grad, Glied {j}");
                }
            }
        }
    }

    static void Flaum()
    {
        var haar = new Vector4[32];
        for (int j = 0; j < haar.Length; j++) haar[j] = -j * Vector4.UnitY;
        foreach (var stufe in Enum.GetValues<HaarStreifen.Stufe>())
        {
            var plan = HaarStreifen.Auswahl("zwergin_flaum", stufe);
            var netz = HaarStreifen.Bauen(haar, plan, 1, false);
            int laenge = 2 * plan.Punkte;
            Pruefe.Gleich(2 * laenge, netz.Ort.Length);
            for (int j = 0; j < laenge; j++)
            {
                Pruefe.Gleich(netz.Ort[j], netz.Ort[j + laenge]);
                var uv = netz.Kennung[j];
                Pruefe.Gleich(new Vector2(-uv.X, uv.Y), netz.Kennung[j + laenge]);
            }
        }
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Flechte und Silberring bleiben bei gedrehtem Körper unter dem Kinn", Profil);
        yield return ("Kinnflaum teilt sich Hautanker und Simulationspunkte je Haarpaar", Flaum);
    }
}
