using System.Numerics;
using Reichsgilde;

/// <summary>
/// Gehende neben fahrenden Wagen (25.12.2026): Sie bleiben in ihrer Spur, wenn die reicht, stehen ruhig, springen nicht am Rand des Marktpflasters, und ein Sonderwagen erscheint nicht vor
/// jemandem, dessen Weg gleich in seine Bahn abbiegt. Reine Rechnung ohne Godot, fester Durchgang ohne Zufall.
/// </summary>
static class KarrenbegegnungTests
{
    const float Bild = 1f / 15;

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
    }
}
