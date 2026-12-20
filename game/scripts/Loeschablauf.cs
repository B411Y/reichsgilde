using Reichsgilde.Core.Gefahren;
using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Zeit;

namespace Reichsgilde;

/// <summary>Eine Momentaufnahme, ohne eigene Uhr, Zufall oder Ereigniswarteschlange.
/// Auf die Geber vom Wasser zum Haus folgen die Leergutläufer.</summary>
internal sealed class Loeschablauf
{
    internal enum Arbeit { Warten, AmWasser, Fuellen, Reichen, Schuetten, Rueckweg, Hinweg }
    internal readonly record struct Pose(Arbeit Art, double Anteil, int Lieferung = -1)
    {
        // default(Pose) ist Warten mit allen Feldern null, auch Lieferung.
        public bool MitEimer => Art != Arbeit.Warten && Lieferung >= 0;
    }

    public Eimerkette Plan { get; }
    public EimerketteDaten Daten { get; }
    public int Reihe => Plan.Plaetze.Count;
    public int Schuetter => Reihe - 1;
    public int Fest => Reihe;
    public int Anzahl => Fest + Plan.Traeger;
    public double Aufbau => (Plan.Hilfe?.AufbauMinuten ?? Daten.AufbauMinuten) * Taktgeber.SekundenJeSpielminute;
    public double Abbau => Daten.AbbauMinuten * Taktgeber.SekundenJeSpielminute;
    public double Ende => (Plan.Ende - Plan.Start) * Taktgeber.SekundenJeSpielminute - Aufbau;
    public double Schritt => Daten.SchwallSekunden / 2;
    public Kartenort[] Laufweg { get; }
    public double Vorlauf => Eimerkette.Vorlauf(Reihe, Daten);
    public double Weitergabe => Eimerkette.Weitergabe(Reihe, Daten);
    public double Laufzeit { get; }
    public double Halt => (Plan.Traeger * Plan.LieferabstandSekunden - 2 * Laufzeit) / 2;
    public double Sekunden(double minute) => (minute - Plan.Start) * Taktgeber.SekundenJeSpielminute - Aufbau;
    public static bool Passt(Eimerkette k, Blitzeinschlag e) =>
        !e.IstUebersprung && k.BrandId == e.Ziel.Kennung && k.Start == e.Minute;

    public Loeschphase Phase(double t) => t >= Ende ? Loeschphase.Abbau :
        t < 0 ? Loeschphase.Aufbau : Loeschphase.Loeschen;

    // Der Schütter und die benachbarten Geber zuerst, jeder Platz genau einmal.
    public IEnumerable<int> Besetzung()
    {
        for (int i = Schuetter; i >= 0; i--) yield return i;
        for (int i = Reihe; i < Anzahl; i++) yield return i;
    }

    public Loeschablauf(Eimerkette plan, EimerketteDaten daten)
    {
        Plan = plan;
        Daten = daten;
        Laufweg = plan.Plaetze.Select(p => p.Leer).ToArray();
        for (int i = 1; i < Laufweg.Length; i++)
            Laufzeit += Laufweg[i - 1].Abstand(Laufweg[i]) / daten.TempoLeer;
    }

    public Kartenort Platz(int i) => i < Fest ? Plan.Plaetze[i].Voll : Laufweg[Schuetter - (i - Fest)];

    // Halboffene Intervalle mit demselben Rundungsschutz an beiden Händen.
    private const double Grenze = 1e-8;
    public double Schwall(int j) => j * Plan.LieferabstandSekunden;
    public int LetzterSchwall(double t) => (int)Math.Floor((t + Grenze) / Plan.LieferabstandSekunden);
    public double Abholzeit(int j) => Schwall(j) + 0.8 * Schritt;
    public double StartTraeger(int nummer) => Abholzeit(nummer) - Halt;

    // Nur für das Bild. Beide Hände lesen dieselbe Grenze. Die Entnahme,
    // der erste Griff, der Wurf und die Leergutzeiten bleiben beim Kern.
    public double Uebernahme(int i, int j)
    {
        if (i == 0) return Schwall(j) - Vorlauf;
        var zeit = Schwall(j) - (Schuetter - i) * Weitergabe - 1.2 * Schritt;
        if (i == 1 || i == Schuetter) return zeit;
        var x = unchecked((uint)(Plan.Start + j * 7919 + i * 131) * 2654435761u);
        x = unchecked((x ^ (x >> 16)) * 2246822519u);
        var zaudern = (x & 1023) / 1023.0;
        return zeit + Weitergabe * 0.60 * zaudern * zaudern;
    }

    public double Griffdauer(int i, int j) => i == 0 || i == Schuetter ? 2 * Schritt :
        Uebernahme(i + 1, j) - Uebernahme(i, j);

    // Nur für die Bewegung. Der Weg zum Geber endet vor dem gemeinsamen Griff.
    // Auf dem Rückweg bleibt am Ende Zeit zum Anbieten des Eimers.
    public (double Los, double Dort, double Wenden, double Zurueck) Abholen(int i, int j, double meter)
    {
        var an = Uebernahme(i, j);
        var dauer = Griffdauer(i, j);
        var luft = an - (Uebernahme(i, j - 1) + Griffdauer(i, j - 1));
        var vor = Math.Min(0.65 * luft, 0.42 + meter / 1.45);
        var hin = Math.Min(0.12, vor * 0.25);
        return (an - vor, an - hin, an + dauer * 0.12, an + dauer * 0.86);
    }

    public int LetzterGriff(int i, double t)
    {
        var j = LetzterSchwall(t + (i == 0 ? Vorlauf : (Schuetter - i) * Weitergabe + 1.2 * Schritt));
        return t + Grenze < Uebernahme(i, j) ? j - 1 : j;
    }

    public Pose AmPlatz(int i, double t)
    {
        if (i >= Fest) return Pendeln(i - Fest, Math.Min(t, Ende));
        if (t >= Ende && i != Schuetter) t = Ende;
        var j = LetzterGriff(i, t);
        if (j < 0 || Schwall(j) >= Ende) return default;
        var seit = Math.Max(0, t - Uebernahme(i, j));
        if (i == 0 && seit + Grenze < 2 * Schritt) return new(Arbeit.Fuellen, seit / (2 * Schritt), j);
        if (Reihe == 1) seit -= 2 * Schritt;
        else if (i == 0) return default;
        var dauer = Griffdauer(i, j);
        if (seit + Grenze >= dauer) return default;
        return new(i == Schuetter ? Arbeit.Schuetten : Arbeit.Reichen, Math.Max(0, seit / dauer), j);
    }

    // Ein Läufer nimmt den leeren Eimer beim Schütter, setzt ihn am Wasser
    // ab und kehrt mit freien Händen zurück. Keine zweite Kette, kein Volltransport.
    public int LaeuferLieferung(int nummer, double t)
    {
        var runde = Plan.Traeger * Plan.LieferabstandSekunden;
        return nummer + (int)Math.Floor((t - Abholzeit(nummer) + Grenze) / runde) * Plan.Traeger;
    }

    private Pose Pendeln(int nummer, double t)
    {
        var seit = t - Abholzeit(nummer);
        if (seit < -Grenze) return default;
        var j = LaeuferLieferung(nummer, t);
        if (Schwall(j) >= Ende) return default;
        var u = Math.Max(0, t - Abholzeit(j));
        if (u < Laufzeit) return new(Arbeit.Rueckweg, u / Laufzeit, j);
        u -= Laufzeit;
        if (u < Halt) return new(Arbeit.AmWasser, u / Halt);
        u -= Halt;
        if (u < Laufzeit) return new(Arbeit.Hinweg, u / Laufzeit);
        return default;
    }

    // Winkel in Radiant ab der Blickrichtung beim Annehmen. Bis zur
    // Sichtgrenze streicht der Blick mit festem Tempo über die Reihe.
    // Erst innerhalb des Blickfelds folgen Fixieren, Halt und Körperdrehung.
    internal readonly record struct Suchblick(double Blick, double Wende, double Kontakt)
    {
        public const double HalbesSichtfeld = 0.93;
        public static Suchblick Bei(double u, double winkel, uint zufall)
        {
            double S(double x)
            {
                x = Math.Clamp(x, 0, 1);
                return x * x * (3 - 2 * x);
            }
            var bogen = Math.Abs(winkel);
            var sichtbar = Math.Max(0, bogen - HalbesSichtfeld);
            var rast = 0.38 + (zufall & 255) / 510.0;
            var pause = 0.036 + ((zufall >> 8) & 255) / 4250.0;
            var halt = 0.085 + ((zufall >> 16) & 255) / 5100.0;
            var an = 0.025 + ((zufall >> 24) & 255) / 6375.0;
            const double tempo = 10;
            var suche = Math.Max(0, u - an);
            var weg = Math.Min(rast, sichtbar);
            var zeit = weg / tempo;
            var blick = weg * S(suche / Math.Max(0.001, zeit));
            if (sichtbar > rast)
            {
                zeit += pause;
                var rest = (sichtbar - rast) / tempo;
                blick += (sichtbar - rast) * S((suche - zeit) / rest);
                zeit += rest;
            }
            if (suche < zeit) return new(Math.CopySign(blick, winkel), 0, 0);
            var erkennen = S((u - an - zeit) / 0.10);
            var los = an + zeit + 0.10 + halt;
            var wende = Math.Clamp((u - los) / (0.95 - los), 0, 1);
            return new(Math.CopySign(sichtbar + (bogen - sichtbar) * erkennen, winkel),
                wende, erkennen * (1 - S(wende)));
        }
    }

    // Die Welle bewegt nur das lotrechte Seil. Nach dem Abhängen folgt
    // derselbe Eimer dem Henkel bis zur ersten Hand der Reihe.
    internal readonly record struct Brunnenhub(float Hoehe, float Wasser)
    {
        public const double Kurbelzeit = 6.15;
        public const double WechselEnde = 1.24;
        public const double Nehmen = 0.68;
        public const double Radius = 0.123;
        public float Winkel => (float)(-Hoehe / Radius);

        public static Brunnenhub Bei(double hub, bool folge)
        {
            static double Kurve(double x)
            {
                x = Math.Clamp(x, 0, 1);
                return x < 0.2 ? x * x / 0.32 : x > 0.8 ? 1 - (1 - x) * (1 - x) / 0.32 : (x - 0.1) / 0.8;
            }
            var unten = Kurve(hub / 0.44);
            var oben = Kurve((hub - 0.49) / 0.51);
            const double tiefe = 2.25 * Math.Tau * Radius;
            // Nach dem ersten Hub hängt das Leergut bereits über dem Kranz.
            return new((float)((folge ? 0.18 * (1 - unten) : 0) - tiefe * (unten - oben) + 0.18 * oben),
                (float)Kurve((hub - 0.36) / 0.08));
        }

        // Zeit relativ zur Übernahme. Der Knecht greift jeweils zuerst
        // am ruhenden Bügel und hebt ihn über die Öffnung des Hakens.
        public static float Ziehen(double u) => Glatt(0.19, 0.43, u);
        public static float Einhaengen(double u) => Glatt(Nehmen, 1.09, u);
        public static float Anheben(double u) => 0.045f * (Glatt(0.13, 0.19, u) - Glatt(0.22, 0.38, u)
            + Glatt(0.89, 1.04, u) - Glatt(1.09, 1.15, u));
        public static float Halten(double u) => Glatt(0, 0.13, u) - Glatt(0.48, 0.57, u)
            + Glatt(0.58, Nehmen, u) - Glatt(1.15, WechselEnde, u);
        public static float Annehmen(double u) => Glatt(0.35, 0.46, u);

        private static float Glatt(double a, double b, double u)
        {
            var x = Math.Clamp((u - a) / (b - a), 0, 1);
            return (float)(x * x * (3 - 2 * x));
        }
    }

    // Der Weg zur Bodenreihe beginnt erst nach der Übergabe des vollen
    // Eimers. Die Zusatzzeit verteilt sich auf Hinweg, Aufheben und Rückweg.
    // Auf kurzen Strecken bleibt Platz für den nächsten Hub.
    public double Bodenweg => Math.Clamp(Plan.LieferabstandSekunden - 6.6, 0.6, 1.6);
    public double Wechselzeit => 2 * Schritt * Brunnenhub.WechselEnde + Bodenweg;
    public double Wechselphase(double seit)
    {
        const double los = 0.57, hoch = Brunnenhub.Nehmen, amHaken = 1.04;
        var dauer = 2 * Schritt;
        var nehmen = hoch * dauer + Bodenweg / 2;
        var dort = amHaken * dauer + Bodenweg;
        if (seit <= los * dauer) return seit / dauer;
        if (seit < nehmen) return los + (hoch - los) * (seit - los * dauer) / (nehmen - los * dauer);
        if (seit < dort) return hoch + (amHaken - hoch) * (seit - nehmen) / (dort - nehmen);
        return (seit - Bodenweg) / dauer;
    }

    // Jede Lieferung räumt einen Platz und füllt genau diesen wieder auf.
    // Auf langen Wegen können mehr als drei Eimer zugleich unterwegs sein.
    // Aus dem Plan rekonstruierbar, auch nach Laden oder Vorspulen.
    public double Rueckgabe(int j) => Abholzeit(j) + Laufzeit;
    public double Entnahme(int j) => Uebernahme(0, j) + Brunnenhub.Nehmen * 2 * Schritt + Bodenweg / 2;
    public int Stellplaetze => Math.Max(3, (int)Math.Ceiling((Rueckgabe(0) + 0.6 - Entnahme(0)) / Plan.LieferabstandSekunden));
    public int Stellplatz(int j) => Plan.Traeger == 0 ? 0 : j % Stellplaetze;
    private int Entnommen(double t) => Math.Max(0, 1 + LetzterSchwall(t - Entnahme(0)));
    public int BelegterPlatz(double t, int index) => Plan.Traeger == 0 ? Stellplaetze - 1 - index : Stellplatz(Entnommen(t) + index);
    public int Vorrat(double t) => Stellplaetze + Math.Max(0, 1 + LetzterSchwall(t - Rueckgabe(0))) - Entnommen(t);

    public static bool Fern(float zoom, bool ego) => !ego && zoom >= 50;
}
