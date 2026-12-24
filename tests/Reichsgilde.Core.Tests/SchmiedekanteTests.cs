namespace Reichsgilde.Core.Tests;

public static class SchmiedekanteTests
{
    static readonly byte[] Flaeche = Enumerable.Range(0, 64 * 64 * 3).Select(i => (byte)(70 + i % 3 * 12 + i % 7)).ToArray();

    static byte[] Malen(Schmiedekante.Zustand zustand = Schmiedekante.Zustand.Normal, int saat = 1, bool haupt = false, int breite = 120, int hoehe = 40) =>
        Schmiedekante.Malen(breite, hoehe, 1f, zustand, haupt, saat, Flaeche, 64);

    static double Helligkeit(byte[] b) => Enumerable.Range(0, b.Length / 4).Where(i => b[i * 4 + 3] == 255).Average(i => (b[i * 4] + b[i * 4 + 1] + b[i * 4 + 2]) / 3.0);

    static double Buntheit(byte[] b) => Enumerable.Range(0, b.Length / 4).Where(i => b[i * 4 + 3] == 255)
        .Average(i => (double)(Math.Max(b[i * 4], Math.Max(b[i * 4 + 1], b[i * 4 + 2])) - Math.Min(b[i * 4], Math.Min(b[i * 4 + 1], b[i * 4 + 2]))));

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Schmiedekante: gleiche Saat, gleiches Bild; andere Saat, andere Hammerschläge", () =>
        {
            Pruefe.Wahr(Malen().SequenceEqual(Malen()), "gleich");
            Pruefe.Wahr(!Malen(saat: 1).SequenceEqual(Malen(saat: 2)) && !Malen(saat: 2).SequenceEqual(Malen(saat: 3)), "Varianten");
        });
        yield return ("Schmiedekante: gemalt in der gefragten Größe, der Umriss schnurgerade und deckend", () =>
        {
            var b = Malen(breite: 200, hoehe: 50);
            Pruefe.Gleich(200 * 50 * 4, b.Length);
            Pruefe.Wahr(Enumerable.Range(0, 200 * 50).All(i => b[i * 4 + 3] == 255), "überall deckend");
            Pruefe.Wahr(Enumerable.Range(0, 200).All(x => b[x * 4] == 12 && b[(49 * 200 + x) * 4] == 12), "gerade Außenlinie oben und unten");
        });
        yield return ("Schmiedekante: Goldrand glatt (bei jeder Variante gleich geformt), die blaue Fase gehämmert", () =>
        {
            var gleich = new byte[64 * 64 * 3];
            Array.Fill(gleich, (byte)90); // ohne Körnung der Fläche bleibt nur die Form
            byte[] M(int saat) => Schmiedekante.Malen(120, 40, 1f, Schmiedekante.Zustand.Normal, true, saat, gleich, 64);
            var (a, b) = (M(1), M(2));
            bool Zeile(int y) => Enumerable.Range(10 * 4, 100 * 4).All(i => a[y * 120 * 4 + i] == b[y * 120 * 4 + i]);
            Pruefe.Wahr(Enumerable.Range(0, 5).All(Zeile), "Messingrand ohne Hammerschläge");
            Pruefe.Wahr(!Enumerable.Range(6, 6).All(Zeile), "die Fase darunter ist gehämmert");
        });
        yield return ("Schmiedekante: darüber leuchtet, gedrückt ist dunkler, gesperrt matt", () =>
        {
            var normal = Malen();
            Pruefe.Wahr(Helligkeit(Malen(Schmiedekante.Zustand.Darueber)) > Helligkeit(normal) + 15, "darüber");
            Pruefe.Wahr(Helligkeit(Malen(Schmiedekante.Zustand.Gedrueckt)) < Helligkeit(normal) - 8, "gedrückt");
            Pruefe.Wahr(Buntheit(Malen(Schmiedekante.Zustand.Gesperrt)) < Buntheit(normal) / 2, "gesperrt");
        });
    }
}
