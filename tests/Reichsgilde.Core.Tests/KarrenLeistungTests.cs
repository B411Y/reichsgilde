using System.Diagnostics;
using System.Numerics;
using Reichsgilde;
using Reichsgilde.Core.Wirtschaft;

/// <summary>KW-16c, Leistung: Was eine Entscheidung (<see cref="Karrenblende.Fahren"/>) je Wagen und Bild kostet, im Bild und außerhalb. Die Zeit steht nur im Protokoll.</summary>
static class KarrenLeistungTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Karrenleistung: außerhalb des Bildes braucht die Entscheidung je Wagen keinen neuen Speicher (KW-16c)", () =>
        {
            Messen(true);
            Pruefe.Gleich(0L, Messen(false), "Byte je Wagen und Bild außerhalb des Bildes");
        });
    }

    // Fünf Wagen unterwegs auf einem Weg mit Ecken; gemessen wird nur Fahren
    static long Messen(bool imBild)
    {
        const string typ = "Großer Pferdekarren";
        var weg = new List<Vector2>();
        for (var i = 0; i <= 200; i++) weg.Add(i < 100 ? new(i, 0) : new(100, i - 100));
        var punkte = weg.ToArray();
        const float laenge = 200, deichsel = 4.265f;
        var halt = Karrenblende.Halt(typ, laenge);
        var profil = new Fahrprofil(Karrentempo.Stuecke(null, _ => 1, 0, 0), laenge, 1.3);
        var zug = new Karrenzug();
        zug.Abgleichen(KarrenZustand.ZumMarkt, 0.5, profil, profil);
        var bereich = Karrenblende.Bereich(punkte, laenge, typ, true, halt, deichsel);
        var bild = new Fahrbild(punkte, laenge, 0.9f, deichsel, bereich, bereich, 0.02f, 1.3f, 1f / 60, false);
        var reihe = new Nachbar?[5];
        for (var i = 1; i < 5; i++)
        {
            var m = 98f + i * 12;
            var (z, k) = Karrenblende.Zugpunkt(punkte, laenge, m, true, deichsel, 0.9f);
            var linie = Karrenblende.Linie(typ, z - k * (deichsel + 2.2f), k, z - k * deichsel, z, k, deichsel);
            reihe[i] = new Nachbar(typ, Karrenphase.Hin, m, 1f, bereich, imBild ? linie : null, true, false, m, true);
        }
        Func<float, bool> sicht = _ => imBild;
        var alt = new Bildfahrt(Karrenphase.Hin, zug.Fahrt, 97f, 1f);
        const int n = 100_000;
        var beste = double.MaxValue;
        long byteJe = 0;
        for (var runde = 0; runde < 6; runde++)
        {
            var speicher = GC.GetAllocatedBytesForCurrentThread();
            var uhr = Stopwatch.GetTimestamp();
            for (var i = 0; i < n; i++) Karrenblende.Fahren(alt, zug, 98f, typ, 0, reihe, bild, false, !imBild, imBild, sicht);
            beste = Math.Min(beste, Stopwatch.GetElapsedTime(uhr).TotalNanoseconds / n);
            byteJe = (GC.GetAllocatedBytesForCurrentThread() - speicher) / n;
        }
        Console.WriteLine($"MESS Karrenblende.Fahren, 5 Wagen, {(imBild ? "im Bild" : "außerhalb")}: {beste:F0} ns und {byteJe} Byte je Wagen und Bild");
        return byteJe;
    }
}
