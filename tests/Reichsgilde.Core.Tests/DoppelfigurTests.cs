using Reichsgilde;

/// <summary>
/// Schwarze zweite Figur (26.12.2026): Zwerge, Elben und Halblinge backen erst im Spiel nach. Bis die Art fertig ist, zeichnet allein das
/// Skelett, danach allein die gebackene Stufe. Die Stadtansicht fragt dafür <see cref="Passantendeckel.ZeichnetGebacken"/>.
/// </summary>
static class DoppelfigurTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Doppelfigur: gebacken gezeichnet wird nur in der gebackenen Stufe und nur eine fertige Art", () =>
        {
            Pruefe.Gleich(false, Passantendeckel.ZeichnetGebacken(true, false), "Art noch nicht fertig: Skelett");
            Pruefe.Gleich(true, Passantendeckel.ZeichnetGebacken(true, true), "Art fertig: gebacken");
            Pruefe.Gleich(false, Passantendeckel.ZeichnetGebacken(false, true), "nah: Skelett");
            Pruefe.Gleich(false, Passantendeckel.ZeichnetGebacken(false, false), "nah, Art nicht fertig: Skelett");
        }),
        ("Doppelfigur: auch ab Zoom 43 und bei mehr als 60 Figuren zeichnet bis zur fertigen Art das Skelett", () =>
        {
            foreach (var (weit, imBild) in new[] { (true, 5), (false, 61), (true, 400) })
            {
                var stufe = Passantendeckel.Gebacken(weit, false, imBild);
                Pruefe.Wahr(stufe, $"weit {weit}, {imBild} im Bild: gebackene Stufe");
                Pruefe.Wahr(!Passantendeckel.ZeichnetGebacken(stufe, false), $"weit {weit}, {imBild} im Bild: Art nicht fertig");
                Pruefe.Wahr(Passantendeckel.ZeichnetGebacken(stufe, true), $"weit {weit}, {imBild} im Bild: Art fertig");
            }
        }),
    };
}
