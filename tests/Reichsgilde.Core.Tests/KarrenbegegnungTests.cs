using System.Numerics;
using Reichsgilde;

/// <summary>
/// Gehende neben fahrenden Wagen (25.12.2026): Sie bleiben in ihrer Spur, wenn die reicht, stehen ruhig, springen nicht am Rand des Marktpflasters, und ein Sonderwagen erscheint nicht vor
/// jemandem, dessen Weg gleich in seine Bahn abbiegt. Reine Rechnung ohne Godot, fester Durchgang ohne Zufall.
/// </summary>
static class KarrenbegegnungTests
{
    const float Bild = 1f / 15;

    /// <summary>Beide gehen und fahren so viele Sekunden (bei Tempo 1); <paramref name="jedes"/> bekommt jedes Bild ihren Ort davor. Zurück kommt, wie tief (Meter) sie höchstens im Wagen steckte.</summary>
    static float Gehen(Strassengaenger g, Vorlauffahrt f, float spiel, float sekunden, Action<(float X, float Z)>? jedes = null)
    {
        var (streifen, tief) = (new Karrenausweichen.Streifen(), -9f);
        for (var t = 0f; t < sekunden && !g.AmEnde; t += Bild * spiel)
        {
            var vorher = g.Ort;
            f.Zeigen(streifen, Bild);
            g.Weiter([streifen], Bild);
            f.Weiter(Bild);
            tief = Math.Max(tief, g.Tiefe(f.Lauf, f.Typ));
            jedes?.Invoke(vorher);
        }
        return tief;
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Karrenbegegnung: Schaltet der Raum neben ihr in einem Bild um, rückt sie hinüber, statt zu springen", () =>
        {
            foreach (var (spiel, hoechstens) in new[] { (1f, 0.11f), (4f, 0.41f) })
            {
                var (quer, weitest, bilder) = (2.4f, 0f, 0);
                for (; quer > 1f && bilder < 60; bilder++)
                {
                    var neu = Passantenspur.Gleiten(1f, quer, 1.3f * spiel, Bild);
                    (weitest, quer) = (Math.Max(weitest, quer - neu), neu);
                }
                Pruefe.Wahr(weitest <= hoechstens && bilder * Bild * spiel <= 1.1f, $"Tempo {spiel}: höchstens {weitest:0.00} m je Bild, nach {bilder} Bildern drüben");
            }
        });

        yield return ("Karrenbegegnung: Der Sonderwagen wartet auf eine Gehende, deren Weg gleich in seine Bahn abbiegt und dort endet", () =>
        {
            // Aufgezeichneter Fall 236 (32,1/−112,9): Sie geht neben seiner Bahn her und biegt erst vor dem Ziel hinein; geradeaus gerechnet fiele sie nicht auf
            var f = new Vorlauffahrt("Handkarren", [new(32f, -130f), new(32f, -80f)], 10.1f, 1f, 1f);
            for (var i = 0; i < 45; i++) { f.Weiter(Bild); f.Vorausrechnen(Bild); }
            var (kasten, zug) = Marktparkraum.Huellen(f.Lauf, f.Typ);
            var weg = new Passantenspur.Polylinie([(31.6f, -116f), (31.55f, -112.3f), (31.8f, -112.2f), (32.17f, -113.05f)], [2f, 2f, 2f]);
            var ort = new Vector2(31.57f, -112.48f);
            var biegt = Karrenbeiseite.Trifft(kasten, zug, f.Vorlauf, t => Karrenbeiseite.Voraus(weg, weg.Laenge, 3.52f, ort, 1.1f, t), 0.24f, 2f);
            var gerade = Karrenbeiseite.Trifft(kasten, zug, f.Vorlauf, t => ort + new Vector2(0.16f, 0.59f) * t, 0.24f, 2f);
            // Wer vor ihm weggeht, hält ihn nicht auf, wer weiter vorn steht, auch nicht (sie tritt beiseite); wer in seinem Umriss steht, schon
            var weggeht = Karrenbeiseite.Trifft(kasten, zug, f.Vorlauf, t => new(32f, -113.4f + 1.2f * t), 0.24f, 2f);
            var steht = Karrenbeiseite.Trifft(kasten, zug, f.Vorlauf, _ => new(32f, -112f), 0.24f, 0f);
            var darin = Karrenbeiseite.Trifft(kasten, zug, f.Vorlauf, _ => new(kasten.X, kasten.Z), 0.24f, 0f);
            Pruefe.Wahr(biegt && !gerade && !weggeht && !steht && darin, $"biegt ab {biegt}, geradeaus {gerade}, geht weg {weggeht}, steht vorn {steht}, steht darin {darin}");
        });

        yield return ("Karrenbegegnung: Bekommt sie mitten auf der Straße einen neuen Weg, hat sie sofort Platz zur Seite; aus einer Tür erst nach 1,5 m", () =>
        {
            var (unterwegs, tuer, ziel) = (Passantenspur.Platz(0f, 20f, 0f, -1f, 1f, unterwegs: true), Passantenspur.Platz(0f, 20f, 0f, -1f, 1f), Passantenspur.Platz(20f, 20f, 0f, -1f, 1f, unterwegs: true));
            Pruefe.Wahr(unterwegs == (-1f, 1f) && tuer == (0f, 0f) && ziel == (0f, 0f), $"unterwegs {unterwegs}, Tür {tuer}, Ziel {ziel}");
        });

        yield return ("Karrenbegegnung: Reicht ihre Spur vor dem Wagen, bleibt sie darin, statt am Rand zu gehen", () =>
        {
            // Der Wagen fährt 8 bis 12 m hinter ihr her und holt sie nicht ein. Ohne die Regel ginge sie die ganzen 22 s am Rand
            var weg = new Passantenspur.Polylinie([(0f, 0f), (0f, 80f)], [1.7f]);
            foreach (var (typ, versatz) in new[] { ("Handkarren", 0f), ("Pferdekarren", 0.3f) })
                foreach (var spiel in new[] { 1f, 4f })
                    foreach (var abstand in new[] { 8f, 10f, 12f })
                    {
                        var g = new Strassengaenger(weg, new Begehbarkeit(), 3, 25f, 1.15f, spiel, true);
                        var neben = 0f;
                        var tief = Gehen(g, new(typ, [new(versatz, 0f), new(versatz, 90f)], 25f - abstand, 0.9f, spiel), spiel, 22f, _ =>
                        {
                            var spur = Passantenspur.Gehen(weg, 3, weg.Laenge, g.Strecke, (0f, 0f), false).Ort;
                            if (MathF.Abs(g.Ort.X - spur.X) > 0.3f) neben += Bild * spiel;
                        });
                        Pruefe.Wahr(neben < 4f && tief < 0f, $"{typ} {abstand} m hinter ihr, Tempo {spiel}: {neben:0.0} s neben ihrer Spur, {tief * 100:0} cm im Wagen");
                    }
        });

        yield return ("Karrenbegegnung: Den Stand, der erst 1 bis 2 m voraus beginnt, rechnet sie schon mit", () =>
        {
            // Zwischen Wagen und Stand; im Bild gilt schon der engste Raum bis 2 m voraus. Ohne die Regel berührten 86 von 1008 den Wagen
            var (beruehrt, faelle, wo) = (0, 0, "");
            foreach (var typ in new[] { "Handkarren", "Pferdekarren" })
                foreach (var enge in new[] { 0.2f, 0.5f, 0.8f })
                    foreach (var bei in new[] { 28f, 30f, 32f, 34f })
                        for (var versatz = -1.5f; versatz <= 1.5f; versatz += 0.5f)
                            foreach (var abstand in new[] { 6f, 9f, 12f })
                                foreach (var rechts in new[] { false, true })
                                {
                                    Karrenvorschau.Marktraum markt = (_, z, _, _, _) => z > bei && z < bei + 3f ? (rechts ? (-2.5f, enge, true) : (-enge, 2.5f, true)) : (-2.5f, 2.5f, true);
                                    var g = new Strassengaenger(new([(0f, 0f), (0f, 80f)], [1f]), new Begehbarkeit(), 7, 25f, 1.15f, 1f, true, markt: markt);
                                    var tief = Gehen(g, new(typ, [new(versatz, 90f), new(versatz, 0f)], 65f - abstand, 0.9f, 1f), 1f, 20f);
                                    faelle++;
                                    if (tief > 0f) (beruehrt, wo) = (beruehrt + 1, $"{typ} {versatz} m neben der Mitte, Stand {enge} m: {tief * 100:0} cm");
                                }
            Pruefe.Wahr(beruehrt == 0, $"{beruehrt} von {faelle} berühren den Wagen; {wo}");
        });

        yield return ("Karrenbegegnung: Sie plant nur mit dem Platz, den sie im Bild an ihrer Stelle hat", () =>
        {
            // Am Rand des Marktpflasters kennt die gemerkte Linie (ganze Meter) mehr Platz, als an ihrer Stelle gilt. Ohne die Regel wich sie in Gedanken dorthin aus,
            // trat im Bild nur bis zur Grenze und stand im Wagen
            var (tief, faelle, wo) = (0, 0, "");
            foreach (var seite in new[] { -0.55f, -0.4f, -0.25f })
                foreach (var abstand in new[] { 6f, 6.5f, 7f })
                    foreach (var neben in new[] { -0.45f, -0.25f })
                        foreach (var nummer in new[] { 3, 7, 11 })
                        {
                            float Lauf(bool vorschau) => Gehen(new(new([(0f, 10f), (0f, -20f)], [1f]), new Begehbarkeit(), nummer, 6f, 1.15f, 1f, vorschau, neben: neben,
                                markt: (_, _, _, _, _) => (-2.5f, 2.5f, true), enge: (-0.75f, 0.75f)) { Gehalten = true },
                                new("Handkarren", [new(seite, -30f), new(seite, 40f)], 34f - abstand, 0.9f, 1f), 1f, 20f);
                            var t = Lauf(true);
                            faelle++;
                            if (t > 0.1f) (tief, wo) = (tief + 1, $"Wagen {seite} m neben der Mitte, {abstand} m vor ihr, sie {neben} m neben ihrer Spur, Figur {nummer}: {t * 100:0} cm");
                        }
            Pruefe.Wahr(tief == 0, $"{tief} von {faelle} tiefer als 10 cm im Wagen; {wo}");
        });

        yield return ("Karrenbegegnung: Wer vor dem Wagen wartet und frei steht, tritt nicht hin und her", () =>
        {
            // Der Wagen biegt vor ihr ab, der Rand seiner Sperre wandert. Ohne die Regel tritt sie ihm nach, zusammen 11 und 20 m
            foreach (var typ in new[] { "Handkarren", "Pferdekarren" })
            {
                var (schritte, steht, tief) = (0f, 0f, -9f);
                foreach (var grad in new[] { 30f, 50f, 70f, 90f, 110f, 130f, 150f })
                    foreach (var vor in new[] { 6f, 8f, 10f, 12f })
                        foreach (var nummer in new[] { 3, 7 })
                        {
                            var (dx, dz) = (MathF.Sin(grad * MathF.PI / 180), MathF.Cos(grad * MathF.PI / 180));
                            var g = new Strassengaenger(new([(-20f * dx, -20f * dz), (30f * dx, 30f * dz)], [2f]), new Begehbarkeit(), nummer, 14f, 1.15f, 1f, true);
                            var f = new Vorlauffahrt(typ, [new(0f, -40f), new(0f, -4f), new(1f, 0f), new(4f, 3f), new(30f, 6f)], 40f - vor, 0.9f, 1f);
                            tief = Math.Max(tief, Gehen(g, f, 1f, 24f, vorher =>
                            {
                                if (!g.Steht) return;
                                steht += Bild;
                                schritte += Vector2.Distance(new(vorher.X, vorher.Z), new(g.Ort.X, g.Ort.Z));
                            }));
                        }
                Console.WriteLine($"KARRENBEGEGNUNG {typ}: in {steht:0} s Warten {schritte:0.0} m zur Seite getreten");
                Pruefe.Wahr(steht > 60f && schritte < 5f && tief <= 0.1f, $"{typ}: {steht:0} s gewartet, dabei {schritte:0.0} m zur Seite, {tief * 100:0} cm im Wagen");
            }
        });
    }
}
