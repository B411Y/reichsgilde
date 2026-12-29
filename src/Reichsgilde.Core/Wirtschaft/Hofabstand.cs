using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;

namespace Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Abstand zwischen gebuchten Karren desselben Hofs auf dem Weg zwischen Hof und Platz (Regel 6 der <see cref="Marktbuchungen"/>). Auf dem Platz und in seinen Zufahrten gelten die
/// Fenster der Buchung; davor fuhren zwei Wagen vom selben Hof ineinander. Geprüft wird an den Punkten, die beide Fahrten gemeinsam haben:
/// • gleiche Richtung: Der hintere erreicht jeden gemeinsamen Punkt erst, wenn der vordere ihn ganz verlassen hat.
/// • Gegenrichtung: Auf der geraden Straße hat jeder seine Spur; an Straßenecken und am Hof, wo die Wagen ausschwenken, ist nur einer von beiden.
/// Zu einem gleichen oder größeren Karren hält ein Karren den Abstand immer. Ist der andere kleiner und schon gebucht, hält er ihn höchstens <see cref="Hoechstens"/> Minuten auf
/// (<see cref="Marktbuchungen.Suchen"/>). Sonst wartete der Große, bis der langsame Pferdekarren vor ihm am Ziel ist, und ein Pferdewagen, bis der Handkarren wieder daheim ist.
/// Findet er in dieser Zeit keine freie Abfahrt, fährt er trotzdem, und beide überdecken sich unterwegs, auch über viele Minuten.
/// Alles folgt aus den Buchungen selbst, gespeichert wird nichts dazu.
/// </summary>
internal static class Hofabstand
{
    /// <summary>So viele Minuten hält der Abstand zu einem kleineren Karren höchstens auf: bei der Abfahrt am Hof und am Halt, der Ankunft und der Heimkehr.</summary>
    internal const int Hoechstens = 15;

    /// <summary>Hält ein Karren (<paramref name="meiner"/>) zu diesem schon gebuchten den Abstand immer, gleich wie lange er dafür wartet? Zu gleichen und größeren.</summary>
    internal static bool Immer(Karrenklasse meiner, Karrenklasse gebucht) => gebucht >= meiner;

    /// <summary>
    /// Luft in Metern: vor der Nase zum vorderen Wagen auf dem Weg hinaus und heim, dazu vor und hinter einer Ecke im Gegenverkehr. Pferdewagen brauchen mehr, weil ihr Bogen die Ecke
    /// abkürzt (rund 4 m); der große Wagen heim am meisten: Dort rollt der vordere langsam auf den Hof, während der hintere noch durch die letzte Ecke zieht.
    /// </summary>
    private static (double Hinaus, double Heim, double Ecke) Luft(Karrenklasse k) => k switch
    {
        Karrenklasse.Handkarren => (0.5, 0.5, 2.5),
        Karrenklasse.Pferdekarren => (2.5, 2.5, 2),
        _ => (4, 6.5, 2),
    };

    /// <summary>So weit (Meter) reicht der Hof: Dort liegen beide Spuren noch zusammen.</summary>
    private const double Hofraum = 8;

    /// <summary>Ab dieser Drehung ist ein Punkt eine Ecke (Kosinus von 15 Grad).</summary>
    private const double Gerade = 0.9659258;

    /// <summary>Ein Punkt der Fahrt: von wann bis wann der Wagen ihn belegt, an einer Ecke auch mit dem Raum zum Ausschwenken.</summary>
    private readonly record struct Stelle(Kartenort Ort, double Von, double Bis, bool IstEcke, double EckeVon, double EckeBis);

    /// <summary>Eine Fahrt vom Hof weg oder zum Hof hin mit ihren Zeiten außerhalb des Platzes. Die Stellen werden erst gerechnet, wenn sich zwei Fahrten zeitlich überschneiden.</summary>
    internal sealed class Hoffahrt
    {
        private readonly Platzfahrt _f;
        private readonly IReadOnlyList<double> _bis;
        private readonly Func<double, bool, double> _minute;
        private List<Stelle>? _stellen;
        private (double Von, double Bis) _amHof;

        /// <param name="minute">Gerechnete Minuten seit der Abfahrt → Spielminute (kommt an, fährt weiter).</param>
        internal Hoffahrt(Platzfahrt f, bool hinaus, IReadOnlyList<double> bis, Func<double, bool, double> minute, Karrenklasse klasse)
        {
            (_f, Hinaus, _bis, _minute, Klasse) = (f, hinaus, bis, minute, klasse);
            (Von, Bis) = (minute(0, false), minute(bis[^1], true));
        }

        internal bool Hinaus { get; }
        internal Karrenklasse Klasse { get; }
        /// <summary>Abfahrt und Ankunft: Alle Zeiten der Fahrt liegen dazwischen.</summary>
        internal double Von { get; }
        internal double Bis { get; }
        internal Kartenort Hof => Hinaus ? _f.Punkte[0] : _f.Punkte[^1];
        private List<Stelle> StellenRechnen()
        {
            var m = Karrenmasse.Von(Klasse);
            var (raus, heim, ecke) = Luft(Klasse);
            var luft = Hinaus ? raus : heim;
            var punkte = _f.Punkte;
            var meter = new double[punkte.Count];
            for (var i = 0; i < _f.Stuecke.Count; i++) meter[i + 1] = meter[i] + _f.Stuecke[i].Laenge;
            // ab: Stück, bei dem die Suche beginnt (die Stellen einer Reihe kommen in Fahrtrichtung)
            double Wann(double wo, bool weiter, ref int ab)
            {
                if (wo <= 0) return Von;
                if (wo >= meter[^1]) return Bis;
                while (meter[ab + 1] < wo) ab++;
                var weit = meter[ab + 1] - meter[ab];
                return _minute(weit > 1e-9 ? _bis[ab] + (_bis[ab + 1] - _bis[ab]) * (wo - meter[ab]) / weit : _bis[ab + 1], weiter);
            }

            var dahinter = m.Laenge - m.Vorn;
            var hof = 0;
            _amHof = Hinaus ? (Von, Wann(Hofraum + dahinter, true, ref hof)) : (Wann(meter[^1] - Hofraum - m.Vorn, false, ref hof), Bis);
            // auf den Bahnen des Platzes gelten die Fenster der Buchung
            var (von, letzter) = (int.MaxValue, int.MinValue);
            foreach (var b in _f.Bahnen) (von, letzter) = (Math.Min(von, b.VonStueck), Math.Max(letzter, b.BisStueck));
            var stellen = new List<Stelle>();
            var (nase, heck, davor, danach) = (0, 0, 0, 0);
            for (var i = 0; i < punkte.Count; i++)
            {
                if (i > von && i < letzter) continue;
                var (vor, nach) = (meter[i] - m.Vorn, meter[i] + dahinter);
                stellen.Add(new Stelle(punkte[i], Wann(vor - luft, false, ref nase), Wann(nach, true, ref heck), IstEcke(punkte, i),
                    Wann(vor - ecke, false, ref davor), Wann(nach + ecke, true, ref danach)));
            }
            return stellen;
        }

        /// <summary>Kommen sich die beiden nicht in die Quere?</summary>
        internal bool Frei(Hoffahrt b)
        {
            // zeitlich getrennte Fahrten zuerst: Alle Zeiten beider Fahrten liegen zwischen Abfahrt und Ankunft
            if (Getrennt((Von, Bis), (b.Von, b.Bis)) || Hof.Abstand(b.Hof) > 0.05) return true;
            _stellen ??= StellenRechnen();
            b._stellen ??= b.StellenRechnen();
            var entgegen = Hinaus != b.Hinaus;
            if (entgegen && !Getrennt(_amHof, b._amHof)) return false;
            foreach (var x in _stellen)
            {
                var meine = entgegen ? (x.EckeVon, x.EckeBis) : (x.Von, x.Bis);
                if (Getrennt(meine, (b.Von, b.Bis))) continue;
                foreach (var y in b._stellen)
                    if ((!entgegen || x.IstEcke || y.IstEcke) && !Getrennt(meine, entgegen ? (y.EckeVon, y.EckeBis) : (y.Von, y.Bis)) && x.Ort.Abstand(y.Ort) <= 0.05) return false;
            }
            return true;
        }
    }

    private static bool IstEcke(IReadOnlyList<Kartenort> punkte, int i)
    {
        var (a, b) = (i - 1, i + 1);
        while (a >= 0 && punkte[a].Abstand(punkte[i]) < 1e-6) a--;
        while (b < punkte.Count && punkte[b].Abstand(punkte[i]) < 1e-6) b++;
        if (a < 0 || b >= punkte.Count) return false;
        var (ax, az, bx, bz) = (punkte[i].X - punkte[a].X, punkte[i].Z - punkte[a].Z, punkte[b].X - punkte[i].X, punkte[b].Z - punkte[i].Z);
        return ax * bx + az * bz < Gerade * Math.Sqrt((ax * ax + az * az) * (bx * bx + bz * bz));
    }

    private static bool Getrennt((double Von, double Bis) a, (double Von, double Bis) b) => a.Bis <= b.Von + 1e-9 || b.Bis <= a.Von + 1e-9;
}
