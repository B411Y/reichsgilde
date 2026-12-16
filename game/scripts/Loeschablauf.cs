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

    public Pose AmPlatz(int i, double t)
    {
        if (i >= Fest) return Pendeln(i - Fest, Math.Min(t, Ende));
        if (t >= Ende && i != Schuetter) t = Ende;
        var lokal = t + (i == 0 ? Vorlauf : (Schuetter - i) * Weitergabe + 1.2 * Schritt);
        var j = LetzterSchwall(lokal);
        if (j < 0 || Schwall(j) >= Ende) return default;
        var seit = Math.Max(0, lokal - Schwall(j));
        if (i == 0 && seit + Grenze < 2 * Schritt) return new(Arbeit.Fuellen, seit / (2 * Schritt), j);
        if (Reihe == 1) seit -= 2 * Schritt;
        else if (i == 0) return default;
        var dauer = i == Schuetter ? 2 * Schritt : Weitergabe;
        if (seit + Grenze >= dauer) return default;
        return new(i == Schuetter ? Arbeit.Schuetten : Arbeit.Reichen, Math.Max(0, seit / dauer), j);
    }

    // Ein Läufer nimmt den leeren Eimer beim Schütter, setzt ihn am Wasser
    // ab und kehrt mit freien Händen zurück. Keine zweite Kette, kein Volltransport.
    private Pose Pendeln(int nummer, double t)
    {
        var runde = Plan.Traeger * Plan.LieferabstandSekunden;
        var seit = t - Abholzeit(nummer);
        if (seit < -Grenze) return default;
        var nr = (int)Math.Floor((seit + Grenze) / runde);
        var j = nummer + nr * Plan.Traeger;
        if (Schwall(j) >= Ende) return default;
        var u = Math.Max(0, seit - nr * runde);
        if (u < Laufzeit) return new(Arbeit.Rueckweg, u / Laufzeit, j);
        u -= Laufzeit;
        if (u < Halt) return new(Arbeit.AmWasser, u / Halt);
        u -= Halt;
        if (u < Laufzeit) return new(Arbeit.Hinweg, u / Laufzeit);
        return default;
    }

    public static bool Fern(float zoom, bool ego) => !ego && zoom >= 50;
}
