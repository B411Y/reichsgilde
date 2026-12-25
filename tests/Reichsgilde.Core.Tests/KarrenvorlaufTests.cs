using System.Numerics;
using Reichsgilde;

/// <summary>
/// Die Fahrt eines Karrens vorausgerechnet (<see cref="Karrenvorlauf"/>, 25.12.2026) gegen die Fahrt, die er dann Bild für Bild fährt: alle Karrenarten, hin und heim, mit Ein- und
/// Ausparken, bei Tempo 1, 4 und 16.
/// </summary>
static class KarrenvorlaufTests
{
    /// <summary>Was in einem Bild vorausgerechnet war: ab welchem gefahrenen Meter, und wo sein Kasten wann steht.</summary>
    sealed record Blick(float Meter, (Vector2 Ort, float Zeit)[] Lagen);

    /// <summary>Größter Abstand (Meter) und größter Unterschied der Zeit (Sekunden) zur späteren Fahrt; Kurz: Bilder, in denen vorn noch etwas fehlt, also nach einem Neubeginn.</summary>
    static (float Ort, float Zeit, int Kurz) Vergleichen(Vorlauffahrt f, int bilder)
    {
        var (blicke, echt) = (new List<Blick>(), new List<(float Meter, float Zeit, Vector2 Ort)>());
        var (dt, zeit, naechster, kurz) = (1f / bilder, 0f, 0f, 0);
        while (!f.AmZiel)
        {
            if (f.Vorausrechnen(dt))
            {
                var v = f.Vorlauf;
                if (v.Zahl < Karrenvorlauf.Lagen) kurz++;
                else if (f.Gefahren >= naechster) // alle 2 m ein Blick voraus
                {
                    naechster += 2f;
                    blicke.Add(new(f.Gefahren, Enumerable.Range(0, v.Zahl).Select(i => (new Vector2(v.Kasten(i).X, v.Kasten(i).Z), zeit + dt + v.Zeit(i))).ToArray()));
                }
            }
            f.Weiter(dt);
            zeit += dt;
            var k = Marktparkraum.Huellen(f.Lauf, f.Typ).Kasten;
            echt.Add((f.Gefahren, zeit, new(k.X, k.Z)));
        }
        Pruefe.Wahr(blicke.Count > 10, $"{f.Name}: nur {blicke.Count} Blicke");
        var (daneben, verfehlt) = (0f, 0f);
        foreach (var (meter, lagen) in blicke)
            foreach (var e in echt.Where(e => e.Meter >= meter && e.Meter <= meter + Karrenvorlauf.Weite - 0.5f))
            {
                // Die nächste Stelle auf der vorausgerechneten Linie und wann er dort sein sollte
                var (nah, wann) = (99f, 0f);
                var mitte = (int)((e.Meter - meter) / Karrenvorlauf.Raster);
                for (var i = Math.Max(0, mitte - 6); i < Math.Min(lagen.Length - 1, mitte + 8); i++)
                {
                    var (a, b) = (lagen[i], lagen[i + 1]);
                    var lang = Vector2.DistanceSquared(a.Ort, b.Ort);
                    var t = lang > 1e-9f ? Math.Clamp(Vector2.Dot(e.Ort - a.Ort, b.Ort - a.Ort) / lang, 0f, 1f) : 0f;
                    if (Vector2.Distance(e.Ort, Vector2.Lerp(a.Ort, b.Ort, t)) is var d && d < nah) (nah, wann) = (d, a.Zeit + (b.Zeit - a.Zeit) * t);
                }
                (daneben, verfehlt) = (Math.Max(daneben, nah), Math.Max(verfehlt, Math.Abs(wann - e.Zeit)));
            }
        return (daneben, verfehlt, kurz);
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Karrenvorlauf: Er steht später auf 5 cm dort, wo es vorausgerechnet war, auf der Straße, um die Ecke und beim Ein- und Ausparken", () =>
        {
            var (ort, zeit) = (0f, 0f);
            foreach (var (typ, hin, platz) in new[]
            {
                ("Pferdekarren", true, -1), ("Pferdekarren", false, -1), ("Großer Pferdekarren", true, -1), ("Großer Pferdekarren", false, -1),
                ("Handkarren", true, 0), ("Handkarren", true, 3), ("Handkarren", false, 0), ("Handkarren", false, 3),
            })
                foreach (var spiel in new[] { 1f, 4f, 16f })
                    foreach (var bilder in new[] { 15, 60 })
                    {
                        var f = new Vorlauffahrt(typ, hin, platz, spiel);
                        var v = Vergleichen(f, bilder);
                        (ort, zeit) = (Math.Max(ort, v.Ort), Math.Max(zeit, v.Zeit));
                        Pruefe.Wahr(v.Ort <= 0.05f, $"{f.Name}, {bilder} Bilder: {v.Ort * 100:0.0} cm daneben");
                        Pruefe.Wahr(v.Zeit <= 0.3f, $"{f.Name}, {bilder} Bilder: {v.Zeit:0.00} s zu früh oder zu spät");
                        Pruefe.Wahr(v.Kurz <= 7, $"{f.Name}, {bilder} Bilder: {v.Kurz} Bilder unvollständig, sie begann also mehr als einmal"); // 26 m, je Bild 5 m
                    }
            Console.WriteLine($"KARRENVORLAUF höchstens {ort * 100:0.0} cm und {zeit:0.00} s daneben");
        });

        yield return ("Karrenvorlauf: Bekommt er am Abzweig einen anderen Platz, beginnt die Rechnung dort neu und stimmt wieder", () =>
        {
            // Bis zum Abzweig zählt der hinterste Platz, er fährt aber auf den vordersten
            var f = new Vorlauffahrt("Handkarren", hin: true, platz: 0, spiel: 1f, bekannt: false);
            var strasse = f.Vorausrechnen(1f / 30);
            while (f.Parken is null) { f.Vorausrechnen(1f / 30); f.Weiter(1f / 30); }
            Pruefe.Wahr(strasse && f.Vorlauf.Zahl == Karrenvorlauf.Lagen, "auf der Straße ist sie vollständig");
            f.Vorausrechnen(1f / 30);
            Pruefe.Gleich(21, f.Vorlauf.Zahl, "Lagen im ersten Bild danach");
            Pruefe.Wahr(Vergleichen(f, 30).Ort <= 0.05f, "danach stimmt sie wieder");
        });

        yield return ("Karrenvorlauf: Steht er im Bild mehr als 15 cm neben der vorausgerechneten Lage, beginnt sie dort neu, bei weniger nicht", () =>
        {
            foreach (var (daneben, neu) in new[] { (0.1f, false), (0.2f, true), (1.5f, true) })
            {
                var f = new Vorlauffahrt("Handkarren", [new(0, 0), new(0, 80)], 20f, 0.83f, 1f);
                for (var i = 0; i < 10; i++) { f.Vorausrechnen(1f / 30); f.Weiter(1f / 30); }
                f.Lauf.Setzen(f.Lauf.ZugX + daneben, f.Lauf.ZugZ, f.Lauf.KursX, f.Lauf.KursZ);
                f.Vorausrechnen(1f / 30);
                Pruefe.Gleich(neu ? 21 : Karrenvorlauf.Lagen, f.Vorlauf.Zahl, $"{daneben} m daneben: Lagen im nächsten Bild");
                if (neu) Pruefe.Wahr(Math.Abs(f.Vorlauf.Kasten(0).X - daneben) < 0.01f, $"{daneben} m daneben: Sie beginnt bei {f.Vorlauf.Kasten(0).X:0.00}");
            }
        });

        yield return ("Karrenvorlauf: Außerhalb des Bildes steht er gestreckt auf der Straße, und sie beginnt in der Ecke nicht jedes Bild neu", () =>
        {
            var f = new Vorlauffahrt("Großer Pferdekarren", hin: true, platz: -1, spiel: 4f);
            var kurz = 0;
            for (; !f.AmZiel; f.Weiter(1f / 30))
                if (f.Vorausrechnen(1f / 30, imBild: false) && f.Vorlauf.Zahl < Karrenvorlauf.Lagen - 1) kurz++;
            Pruefe.Wahr(kurz <= 6, $"{kurz} Bilder unvollständig");
        });
    }
}
