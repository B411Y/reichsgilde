using Reichsgilde.Core.Bauen;

namespace Reichsgilde.Core.Tests;

static class BueschelSperreTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("BueschelSperre: Haus bis zur Kante, Vorplatz frei", () =>
        {
            var haus = new BueschelSperre(10, 20, 5, 2, 0);
            Pruefe.Wahr(haus.Enthaelt(10, 20), "Stube");
            Pruefe.Wahr(haus.Enthaelt(15, 22), "Ecke");
            Pruefe.Wahr(!haus.Enthaelt(10, 22.01), "kein Zuschlag");
        });
        yield return ("BueschelSperre: schräges Haus über der Kachelgrenze", () =>
        {
            var haus = new BueschelSperre(125, 10, 6, 1, Math.PI / 4);
            Pruefe.Wahr(haus.Beruehrt(0, 0, 128) && haus.Beruehrt(1, 0, 128), "beide Kacheln");
            Pruefe.Wahr(!haus.Beruehrt(0, 1, 128), "ferne Kachel");
            Pruefe.Wahr(haus.Enthaelt(129, 6) && !haus.Enthaelt(129, 14), "Drehsinn und freie Ecke");
        });
        yield return ("BueschelSperre: Bauplatz, Baustelle, Werkstatt, Abriss und Neubau", () =>
        {
            var haus = new BueschelSperre(0, 0, 4, 3, 0);
            bool Sperrt(params Bauzustand[] stand) => BueschelSperre.Gesperrt(
                stand.Where(BueschelSperre.Bebaut).Select(_ => haus).ToArray(), 1, 1);
            Pruefe.Wahr(!Sperrt(Bauzustand.Bauplatz), "leerer Platz");
            Pruefe.Wahr(Sperrt(Bauzustand.Baustelle), "Bau");
            Pruefe.Wahr(Sperrt(Bauzustand.Werkstatt), "Werkstatt");
            Pruefe.Wahr(Sperrt(Bauzustand.Leerstand, Bauzustand.Bauplatz), "zweite Sperre bleibt");
            Pruefe.Wahr(!Sperrt(), "nach Abriss frei");
            Pruefe.Wahr(Sperrt(Bauzustand.Bewohnt), "Wohnhaus");
        });
    }
}
