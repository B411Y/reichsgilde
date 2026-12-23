using Reichsgilde;
using Reichsgilde.Core.Dynastie;

/// <summary>Prüfhilfe <c>--versehrungsbild=reihe</c>: die vier gestellten Zustände nebeneinander (nur Darstellung, Versehrungsanbau.cs).</summary>
static class VersehrungsReiheTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Reihe: gesund, Bruch, lahm, Klappe in dieser Folge", () =>
        {
            var reihe = Versehrungsdarstellung.Reihe(null);
            Pruefe.Gleich(4, reihe.Length, "vier Figuren");
            Pruefe.Wahr(Versehrungsdarstellung.Anbau(reihe[0].Bild).IstLeer, "gesund ohne Anbau");
            Pruefe.Gleich(Koerperseite.Links, Versehrungsdarstellung.Anbau(reihe[1].Bild).Verband, "Bruch: Verband links");
            Pruefe.Gleich(Koerperseite.Links, Versehrungsdarstellung.Anbau(reihe[2].Bild).Hinken, "lahm: Hinken links");
            Pruefe.Gleich(Koerperseite.Links, Versehrungsdarstellung.Anbau(reihe[3].Bild).Klappe, "Klappe links");
        });
        yield return ("Reihe: Seite rechts gilt für alle", () =>
        {
            foreach (var (name, bild) in Versehrungsdarstellung.Reihe("rechts"))
            {
                var an = Versehrungsdarstellung.Anbau(bild);
                Pruefe.Wahr(an.IstLeer || an.Verband == Koerperseite.Rechts || an.Hinken == Koerperseite.Rechts || an.Klappe == Koerperseite.Rechts, name + " rechts");
            }
        });
        yield return ("Reihe ist ein gültiger Wert von --versehrungsbild", () =>
            Pruefe.Wahr(Versehrungsdarstellung.Bildprobe("reihe", null) is not null, "reihe nicht null"));
    }
}
