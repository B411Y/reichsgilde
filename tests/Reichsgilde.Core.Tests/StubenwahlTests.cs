namespace Reichsgilde.Core.Tests;

static class StubenwahlTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Stubenwahl: vier Räume je Volk, auch im Modell der Menschen", () =>
        {
            var stube = new HashSet<int>();
            foreach (var volk in Enum.GetValues<Volk>())
                for (uint i = 0; i < 4; i++)
                    stube.Add(4 * Stubenwahl.Stil(volk) + Stubenwahl.Raum((i << 16) + 35));
            Pruefe.Wahr(stube.SetEquals(Enumerable.Range(0, 24)), "24 Kombinationen");
        });
        yield return ("Stubenwahl: Volknamen aus der Häuserzeile und der Einzeldatei stimmen überein", () =>
        {
            foreach (var volk in Enum.GetValues<Volk>())
                Pruefe.Gleich(Stubenwahl.Stil(volk), Stubenwahl.StilAusModell("wohnhaus_" + volk.ToString().ToLowerInvariant() + "_s2_g1"));
            Pruefe.Gleich(0, Stubenwahl.Stil(null));
        });
    }
}
