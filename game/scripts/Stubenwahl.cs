namespace Reichsgilde;

internal static class Stubenwahl
{
    // Die Fensterkennung bleibt über Tageszeit und Kamerabewegungen unverändert.
    public static int Raum(uint kennung) => (int)((kennung >> 16) & 3);
    public static int Stil(Core.Volk? volk) => volk switch
    {
        Core.Volk.Zwerg => 1, Core.Volk.Elb => 2, Core.Volk.Halbling => 3,
        Core.Volk.Ork => 4, Core.Volk.Oger => 5, _ => 0
    };
    public static int StilAusModell(string name) =>
        name.Contains("zwerg_") ? 1 : name.Contains("elb_") ? 2 :
        name.Contains("halbling_") ? 3 : name.Contains("ork_") ? 4 : name.Contains("oger_") ? 5 : 0;
}
