using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Partie;

static class BartWieHaarTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Bart wie Haar: Nur die eigene Bartfarbe entfällt, der Bart folgt wieder beiden Haargenen", () =>
        {
            var partie = new NeuePartie(Volk: Volk.Zwerg, Geschlecht: Geschlecht.Frau);
            var wahl = new EditorWahl(partie.Volk, partie.Geschlecht)
            {
                Kopf = Kopfkatalog.KoepfeFuer(partie.Volk, partie.Geschlecht)[1].Kennung,
                FreieHaut = new Hautfarbe(173, 120, 90),
                Bart = "bartzopf",
                EigeneBartfarbe = new Bartfarbe(110, 180),
            };
            wahl.Werte["bartwuchs_frau"] = 150;
            wahl.Werte["nase_laenge"] = 183;
            wahl.Werte[Bartkatalog.HaarHelligkeit] = 45;
            wahl.Werte[Bartkatalog.HaarRot] = 30;
            var vorher = wahl.Uebernehmen(partie);
            Pruefe.Gleich(new Bartfarbe(110, 180), wahl.Bartton);
            Pruefe.Gleich(wahl.Bartton, vorher.Bartfarbe);

            wahl.BartWieHaar();

            var nachher = wahl.Uebernehmen(partie);
            Pruefe.Gleich(null, wahl.EigeneBartfarbe);
            Pruefe.Gleich(null, nachher.Bartfarbe);
            Pruefe.Gleich(new Bartfarbe(45, 30), wahl.Bartton);
            Pruefe.Gleich(vorher.Bart, nachher.Bart);
            Pruefe.Gleich(vorher.Kopf, nachher.Kopf);
            Pruefe.Gleich(vorher.Hautfarbe, nachher.Hautfarbe);
            Pruefe.Wahr(vorher.Gene!.SequenceEqual(nachher.Gene!), "Alle Gene einschließlich Bartwuchs bleiben erhalten");

            wahl.Werte[Bartkatalog.HaarHelligkeit] = 130;
            wahl.Werte[Bartkatalog.HaarRot] = 75;
            Pruefe.Gleich(new Bartfarbe(130, 75), wahl.Bartton);
            Pruefe.Gleich(null, wahl.Uebernehmen(partie).Bartfarbe);
        }),
    };
}
