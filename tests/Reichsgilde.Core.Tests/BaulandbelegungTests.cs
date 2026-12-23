using Reichsgilde;
using Reichsgilde.Core.Bauen;

/// <summary>Gärten nach Bau und Abriss (Stadtansicht.Bauland.cs): Nur die Umgebung neu zu prüfen muss dasselbe ergeben wie alle Kästen neu zu prüfen.</summary>
static class BaulandbelegungTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Bauland: nach Bau und Abriss stimmen die belegten Gartenkästen, obwohl nur die Umgebung geprüft wird", () =>
        {
            var wuerfel = new Random(4711);
            var kaesten = new List<Fuellkasten>();
            for (var i = -40; i < 40; i += 4)
                for (var j = -40; j < 40; j += 4)
                    kaesten.Add(new Fuellkasten(i, j, 1 + wuerfel.Next(3), 1 + wuerfel.Next(3)));
            Baulandbelegung.Flaeche Haus() => new(wuerfel.NextSingle() * 160 - 80, wuerfel.NextSingle() * 160 - 80, wuerfel.NextSingle() * 6.3f, 1 + wuerfel.NextSingle() * 8, 1 + wuerfel.NextSingle() * 8);
            var haeuser = Enumerable.Range(0, 60).Select(_ => Haus()).ToList();
            haeuser.Add(haeuser[0]); // dieselbe Fläche kommt doppelt vor (Grundstück und Haus)
            var belegt = kaesten.Select(k => Baulandbelegung.Belegt(k, haeuser)).ToArray();
            var (geprueft, gewechselt) = (0, 0);
            for (var schritt = 0; schritt < 300; schritt++)
            {
                var neu = haeuser.ToList();
                if (wuerfel.Next(2) == 0) neu.RemoveAt(wuerfel.Next(neu.Count));
                else neu.Insert(wuerfel.Next(neu.Count), Haus());
                if (schritt % 10 == 0) neu.Reverse(); // andere Reihenfolge ist keine Änderung
                var unterschied = Baulandbelegung.Unterschied(haeuser, neu);
                Pruefe.Wahr(unterschied.Count <= 1, $"Schritt {schritt}: {unterschied.Count} Änderungen");
                for (var k = 0; k < kaesten.Count; k++)
                {
                    if (!Baulandbelegung.Belegt(kaesten[k], unterschied)) continue;
                    geprueft++;
                    var jetzt = Baulandbelegung.Belegt(kaesten[k], neu);
                    if (jetzt != belegt[k]) gewechselt++;
                    belegt[k] = jetzt;
                }
                haeuser = neu;
                Pruefe.Wahr(belegt.SequenceEqual(kaesten.Select(k => Baulandbelegung.Belegt(k, haeuser))), $"Schritt {schritt}: anders als bei der vollen Prüfung");
            }
            Pruefe.Wahr(gewechselt > 100 && geprueft < 300 * kaesten.Count / 10, $"{gewechselt} Wechsel, {geprueft} Prüfungen");
        }),

        ("Bauland: Abstand, Drehung und ein kleines Haus mitten im Kasten", () =>
        {
            var kasten = new Fuellkasten(0, 0, 2, 2); // 0 bis 4 m
            bool Nah(float x, float z, float dreh, float hx, float hz) => Baulandbelegung.Beruehrt(kasten, new(x, z, dreh, hx, hz));
            Pruefe.Wahr(Nah(10, 2, 0, 4.9f, 3) && !Nah(10, 2, 0, 4.7f, 3), "1,2 m Abstand");
            Pruefe.Wahr(!Nah(10, 2, 0, 3, 8) && Nah(10, 2, MathF.PI / 2, 3, 8), "gedreht reicht die lange Seite heran");
            Pruefe.Wahr(Nah(3, 1, 0, 0.1f, 0.1f), "Hausmitte im Kasten");
            Pruefe.Wahr(Baulandbelegung.Unterschied(Array.Empty<Baulandbelegung.Flaeche>(), Array.Empty<Baulandbelegung.Flaeche>()).Count == 0, "nichts geändert");
        }),
    };
}
