using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;

/// <summary>Was das Porträt von einer Person zeigt (Personenbild.cs) und dass der Ausschnitt der Büste stehen bleibt.</summary>
static class PersonenbildTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Personenbild: Jeder erlaubte Bart erscheint, auch ohne eigene Haarsimulation für den Kopf", () =>
        {
            foreach (var volk in new[] { Volk.Mensch, Volk.Zwerg, Volk.Halbling })
                foreach (var bart in Bartkatalog.BaerteFuer(volk, Geschlecht.Mann))
                    Pruefe.Gleich(bart.Kennung, Personenbild.Bart(volk, Geschlecht.Mann, bart.Kennung), $"{volk} {bart.Name}");
            Pruefe.Gleich("mensch_vollbart", Personenbild.Bart(Volk.Mensch, Geschlecht.Mann, "mensch_vollbart"), "Mensch mit Vollbart");
        }),
        ("Personenbild: Kein Bart ohne Wahl, bei „kein“, bei unbekannter Kennung und bei wem keiner wächst", () =>
        {
            foreach (var bart in new[] { null, "", Bartkatalog.KeinBart, "gibtsnicht" })
                Pruefe.Gleich("", Personenbild.Bart(Volk.Mensch, Geschlecht.Mann, bart), $"Mensch „{bart}“");
            Pruefe.Gleich("", Personenbild.Bart(Volk.Mensch, Geschlecht.Frau, "mensch_vollbart"), "Menschenfrau");
            Pruefe.Gleich("", Personenbild.Bart(Volk.Elb, Geschlecht.Mann, "mensch_vollbart"), "Elb");
            Pruefe.Gleich("", Personenbild.Bart(Volk.Mensch, Geschlecht.Mann, "zwergin_lang"), "nur für Zwerginnen");
        }),
        ("Büste im Porträt: Der feste Ausschnitt gilt unabhängig von Zoomwunsch, Bartlänge und Zugabe nach unten", () =>
        {
            var bild = new KopfAusschnitt(26, 34, 14, 60);
            var figur = (Oben: 14f, Unten: -190f);
            var fest = (Hoehe: 33.7f, Mitte: -8f);
            foreach (var wunsch in new[] { 0f, 34f, 1000f })
                foreach (var bart in new[] { 0f, 9f })
                    foreach (var haar in new[] { 0f, 6f })
                        Pruefe.Wahr(bild.BildCm(fest, wunsch, bart, figur, haar) == fest, $"Zoom {wunsch}, Bart {bart}, Haar {haar}");
            Pruefe.Wahr(bild.BildCm(null, 43, 9, figur) == bild.ZoomCm(43, 9, figur), "ohne festen Ausschnitt gilt der Zoom");
        }),
    };
}
