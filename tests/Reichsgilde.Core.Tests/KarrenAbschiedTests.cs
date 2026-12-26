using System.Numerics;
using Reichsgilde;
using Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Verkaufte Wagen, die im Bild noch unterwegs sind (<see cref="Karrenblende.Abschied"/>): Sie fahren zu Ende, aber nie durch einen anderen Wagen und nie über die offene
/// Klappbrücke (Prüfer 22.12.2026, Runde 2). Dazu die Hofausfahrt mit fremden Wagen beim ersten Setzen.
/// </summary>
static class KarrenAbschiedTests
{
    static readonly Vector2[] Weg = [new(0, 0), new(100, 0)];
    const float Laenge = 100f;
    static float Deichsel(string typ) => typ switch { "Handkarren" => 2.635f, "Großer Pferdekarren" => 4.265f, _ => 3.94f };

    // Mittellinie eines gerade ausgerichteten Gespanns, dessen vorderer Drehpunkt bei meter steht
    static Vector2[] Linie(string typ, float meter, bool hin)
    {
        var vor = new Vector2(hin ? 1 : -1, 0);
        var vorne = new Vector2(meter, 0);
        return Karrenblende.Linie(typ, vorne - vor * Karrenblende.Radstand(typ), vor, vorne, vorne + vor * Deichsel(typ), vor, Deichsel(typ));
    }

    static (float Von, float Bis) Bereich(string typ, bool hin) => Karrenblende.Bereich(Weg, Laenge, typ, hin, Karrenblende.Halt(typ, Laenge), Deichsel(typ));

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Karrenabschied: Mit freiem Weg fährt der verkaufte Wagen bis ans Ende, hin wie heim", () =>
        {
            foreach (var typ in Karrenblende.Typen)
                foreach (var hin in new[] { true, false })
                {
                    var b = Bereich(typ, hin);
                    var m = hin ? b.Von + 5 : b.Bis - 5;
                    for (var i = 0; i < 2000; i++)
                    {
                        var (dann, weiter) = Karrenblende.Abschied(m, typ, hin, b, Weg, Laenge, Deichsel(typ), 0f, 0.1f, [], null);
                        Pruefe.Wahr(weiter, "der Weg ist frei");
                        Pruefe.Wahr(hin ? dann >= m : dann <= m, "nur vorwärts");
                        m = dann;
                    }
                    Pruefe.Ungefaehr(hin ? b.Bis : b.Von, m, 0.01);
                }
        });

        yield return ("Karrenabschied: Hinter jedem langsameren Wagen bleibt er mit Abstand stehen, bei jedem Tempo", () =>
        {
            foreach (var typ in Karrenblende.Typen)
                foreach (var vordermann in Karrenblende.Typen)
                    foreach (var hin in new[] { true, false })
                        foreach (var raffer in new[] { 1f, 8f, 32f })
                        {
                            var b = Bereich(typ, hin);
                            var (m, er) = hin ? (b.Von + 1, 45f) : (b.Bis - 1, 55f);
                            var luecke = Karrenabstand.KarrenGespann(typ).Vorn + Karrenabstand.KarrenGespann(vordermann).Hinten + Karrenabstand.KarrenLuft;
                            var weiter = true;
                            for (var i = 0; i < 4000 && weiter; i++)
                            {
                                Nachbar n = new(vordermann, hin ? Karrenphase.Hin : Karrenphase.Heim, er, 1f, Bereich(vordermann, hin), Linie(vordermann, er, hin), false, false, 0f, true);
                                (m, weiter) = Karrenblende.Abschied(m, typ, hin, b, Weg, Laenge, Deichsel(typ), 0f, 1.3f * raffer / 60f, [n], null);
                                Pruefe.Wahr((hin ? er - m : m - er) >= luecke - 0.02f, $"{typ} hinter {vordermann}, Tempo {raffer}: {(hin ? er - m : m - er):F2} m statt {luecke:F2} m");
                            }
                            Pruefe.Wahr(!weiter, $"{typ} hinter {vordermann} hält an und blendet aus");
                        }
        });

        yield return ("Karrenabschied: Wer hinter ihm oder in Gegenrichtung fährt, hält ihn nicht auf", () =>
        {
            foreach (var hin in new[] { true, false })
            {
                var b = Bereich("Pferdekarren", hin);
                Nachbar hinten = new("Handkarren", hin ? Karrenphase.Hin : Karrenphase.Heim, hin ? 30f : 70f, 1f, Bereich("Handkarren", hin), Linie("Handkarren", hin ? 30f : 70f, hin), false, false, 0f, true);
                Nachbar entgegen = hinten with { Phase = hin ? Karrenphase.Heim : Karrenphase.Hin, Meter = 52f };
                Pruefe.Wahr(Karrenblende.Abschied(50f, "Pferdekarren", hin, b, Weg, Laenge, 3.94f, 0.9f, 0.1f, [hinten, entgegen], null).Weiter, "frei");
            }
        });

        yield return ("Karrenabschied: Vor der offenen Klappbrücke bleibt er stehen, wer schon darüber ist, fährt weiter", () =>
        {
            foreach (var hin in new[] { true, false })
            {
                var b = Bereich("Großer Pferdekarren", hin);
                // Schrittweiten von 1 m/s bei 144 Bildern bis Tempo 32 bei 60 Bildern je Sekunde, viele Startlagen: Kein Schritt darf knapp dahinter landen
                foreach (var schritt in new[] { 0.007f, 0.009f, 0.0167f, 0.022f, 0.043f, 0.7f })
                    for (var lage = 0; lage < 200; lage++)
                    {
                        var (m, weiter) = (hin ? 48f + lage * 0.00037f : 52f - lage * 0.00037f, true);
                        for (var i = 0; i < 2000 && weiter; i++) (m, weiter) = Karrenblende.Abschied(m, "Großer Pferdekarren", hin, b, Weg, Laenge, 4.265f, 0f, schritt, [], 50f);
                        Pruefe.Wahr(!weiter && (hin ? m <= 50f : m >= 50f), $"Schritt {schritt}: hält an der Schranke: {m:F4}");
                    }
                Pruefe.Wahr(Karrenblende.Abschied(hin ? 51f : 49f, "Großer Pferdekarren", hin, b, Weg, Laenge, 4.265f, 0f, 0.7f, [], 50f).Weiter, "schon darüber");
            }
        });

        yield return ("Karrenabschied: Wechselt die Spielgeschwindigkeit, wechselt sein Tempo mit", () =>
        {
            Pruefe.Ungefaehr(1.3, Karrenblende.TempoNach(41.6f, 32, 1), 0.001);
            Pruefe.Ungefaehr(41.6, Karrenblende.TempoNach(1.3f, 1, 32), 0.001);
            Pruefe.Ungefaehr(1.3, Karrenblende.TempoNach(1.3f, 0, 32), 0.001); // noch nie gefahren: unverändert
        });

        yield return ("Karrenabschied: Ein fremder Wagen am Hof (anderer Weg) verschiebt beim ersten Setzen keinen auf diesem Weg", () =>
        {
            var profil = new Fahrprofil(Karrentempo.Stuecke(null, _ => 1, 0, 0), Laenge, 1);
            var zug = new Karrenzug();
            zug.Abgleichen(KarrenZustand.ZumMarkt, 0.3, profil, profil);
            var bereich = Bereich("Pferdekarren", true);
            var bild = new Fahrbild(Weg, Laenge, 0.9f, 3.94f, bereich, Bereich("Pferdekarren", false), 0.02f, 1f, 1f / 60f, false);
            Nachbar fremd = new("Großer Pferdekarren", Karrenphase.Hin, 32f, 1f, bereich, null, false, false, 0f, true, 1f, true);
            float Stelle(params Nachbar?[] andere) => Karrenblende.Fahren(new(Karrenphase.Hof, 0, 0f, 0f), zug, 30f, "Pferdekarren", 0, [null, .. andere], bild, true, false, true, _ => true).Fahrt.Meter;
            Pruefe.Ungefaehr(30, Stelle(), 0.01);
            Pruefe.Ungefaehr(30, Stelle(fremd), 0.01);
            Pruefe.Wahr(Stelle(fremd with { Fremd = false }) < 25f, "auf demselben Weg rückt er dahinter");
        });
    }
}
