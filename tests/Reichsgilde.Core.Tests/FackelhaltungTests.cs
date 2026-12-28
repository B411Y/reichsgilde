using System.Numerics;
using Reichsgilde;

/// <summary>HA-12: Wer eine Fackel trägt, hat den Unterarm oben und die Faust um den Stiel, an allen acht Körpern und in jeder Entfernung gleich (Fackelhaltung.cs).</summary>
static class FackelhaltungTests
{
    private static readonly string[] Koerper = ["m_m1", "m_w1", "z_m1", "z_w1", "e_m1", "e_w1", "h_m1", "h_w1"];

    private sealed record Lage(Vector3 Schulter, Vector3 Ellbogen, Vector3 Gelenk, Vector3 Knoechel, Vector3 Kopf, Quaternion Hand, Vector3 Griff)
    {
        public Vector3 Stiel => Vector3.Normalize(Vector3.Transform(Fackelhaltung.Griffachse, Hand));
        public Vector3 Fackel(float hoehe) => Griff + Stiel * (Fackelhaltung.Tiefer + hoehe);
    }

    private static Lage Gehoben(string id)
    {
        var k = FingerknochenTests.Lesen(Path.Combine(FingerknochenTests.Ordner, id + ".glb"));
        int Nr(string name) => Array.IndexOf(k.Knochen, name);
        Quaternion Dreh(string name) => Matrix4x4.Decompose(k.Lagen[Nr(name)], out _, out var q, out _) ? q : throw new Exception(name);
        Vector3 Ort(string name) => k.Orte[Nr(name)];
        var (ober, unter, hand) = (Dreh("upperarm_r"), Dreh("lowerarm_r"), Dreh("hand_r"));
        var l = Dreh("hand_l");
        var rechtslage = Quaternion.Inverse(hand) * new Quaternion(l.X, -l.Y, -l.Z, l.W); // wie Handgriff.Rechtslage
        var arm = Fackelhaltung.Rechnen(ober, unter, hand, rechtslage, Ort("upperarm_r"), Ort("lowerarm_r"), Ort("hand_r"));
        // Jeder Knochen bringt seine Kinder starr mit, wie im Skelett
        Vector3 Mit(Quaternion neu, Quaternion alt, string von, string nach) => Vector3.Transform(Ort(nach) - Ort(von), neu * Quaternion.Inverse(alt));
        var ellbogen = Ort("upperarm_r") + Mit(arm.Ober, ober, "upperarm_r", "lowerarm_r");
        var gelenk = ellbogen + Mit(arm.Unter, unter, "lowerarm_r", "hand_r");
        var knoechel = gelenk + Mit(arm.Hand, hand, "hand_r", "middle_01_r");
        var faust = arm.Hand * rechtslage;
        float laenge = Vector3.Transform(knoechel - gelenk, Quaternion.Inverse(faust)).Y;
        return new(Ort("upperarm_r"), ellbogen, gelenk, knoechel, Ort("Head"), faust, gelenk + Vector3.Transform(Fackelhaltung.Stabmitte * laenge, faust));
    }

    private static float Winkel(Vector3 a, Vector3 b) => MathF.Acos(Math.Clamp(Vector3.Dot(Vector3.Normalize(a), Vector3.Normalize(b)), -1, 1)) * 180 / MathF.PI;

    private static float Abstand(Vector3 p, Vector3 a, Vector3 b) => Vector3.Distance(p, a + Math.Clamp(Vector3.Dot(p - a, b - a) / (b - a).LengthSquared(), 0, 1) * (b - a));

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Fackel: Unterarm oben, Handgelenk nicht verdreht, Stiel aufrecht in der Faust, an allen acht Körpern", () =>
        {
            foreach (var id in Koerper)
            {
                var l = Gehoben(id);
                var (ober, unter, hand) = (l.Ellbogen - l.Schulter, l.Gelenk - l.Ellbogen, l.Knoechel - l.Gelenk);
                Pruefe.Wahr(Vector3.Normalize(unter).Y > .2f && l.Knoechel.Z > l.Schulter.Z + .15f, $"{id}: Unterarm nicht angewinkelt, Ellbogen {l.Ellbogen}, Handgelenk {l.Gelenk}");
                Pruefe.Wahr(Winkel(ober, unter) is > 70 and < 130, $"{id}: Ellbogen {Winkel(ober, unter):F0} Grad gebeugt");
                Pruefe.Wahr(Winkel(unter, hand) < 35, $"{id}: Handgelenk {Winkel(unter, hand):F0} Grad geknickt");
                Pruefe.Wahr(Winkel(l.Stiel, Vector3.UnitY) < 25, $"{id}: Stiel {Winkel(l.Stiel, Vector3.UnitY):F0} Grad schief");
            }
        });

        yield return ("Fackel: Stiel und Flamme bleiben von Kopf, Hut und Arm frei", () =>
        {
            foreach (var id in Koerper)
            {
                var l = Gehoben(id);
                for (float h = -.3f; h < .81f; h += .05f)
                {
                    var p = l.Fackel(h);
                    float kopf = Abstand(p, l.Kopf - new Vector3(0, .1f, 0), l.Kopf + new Vector3(0, .35f, 0)), oberarm = Abstand(p, l.Schulter, l.Ellbogen);
                    Pruefe.Wahr(kopf > .2f && oberarm > .12f, $"{id}: Stelle {h:F2} der Fackel ist {kopf:F2} m vom Kopf und {oberarm:F2} m vom Oberarm");
                    if (h > .4f) Pruefe.Wahr(Abstand(p, l.Ellbogen, l.Knoechel) > .4f, $"{id}: Flamme zu nah am Ärmel");
                }
            }
        });

        yield return ("Fackel: nah und fern dieselbe Armhaltung und derselbe Griff", () =>
        {
            string Code(string datei) => UmzugKameraTests.Skript(datei);
            var (nah, fern, backen, bahn, licht) = (Code("Stadtansicht.Koerper.cs"), Code("Stadtansicht.Passantenprobe.cs"), Code("KleiderTraeger.cs"), Code("Handbahn.cs"), Code("Stadtansicht.Nachtlichter.cs"));
            const string anteil = "Mathf.SmoothStep(0, 1, f.Fackelarm)";
            Pruefe.Wahr(nah.Contains($"k.Fackelarm?.Stellen(k.Skelett, {anteil})"), "der Nahkörper stellt den Arm nicht über Fackelarm");
            Pruefe.Wahr(fern.Contains(anteil) && licht.Contains(anteil), "Fernfassung oder Fackel nehmen nicht denselben Anteil wie der Nahkörper");
            Pruefe.Wahr(backen.Contains("fackel.Stellen(sk, 1)") && backen.Contains("Vat.ArmSchritte("), "die Fernfassung wird nicht mit demselben Arm gebacken");
            Pruefe.Wahr(bahn.Contains("fackelarm.Griff("), "die Lage der Fackel an der Fernfassung kommt nicht aus demselben Arm");
            Pruefe.Wahr(Code("Fackelarm.cs").Contains("Fackelhaltung.Rechnen("), "Fackelarm rechnet nicht mit Fackelhaltung");
            foreach (var pfad in Directory.GetFiles(Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, "..", "scripts"), "*.cs"))
                Pruefe.Wahr(Path.GetFileName(pfad) == "Fackelarm.cs" || !File.ReadAllText(pfad).Contains("Fackelhaltung.Rechnen("), $"{Path.GetFileName(pfad)} rechnet die Haltung ein zweites Mal");
        });
    }
}
