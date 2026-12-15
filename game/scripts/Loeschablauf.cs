using Reichsgilde.Core.Gefahren;
using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Zeit;

namespace Reichsgilde;

/// <summary>Eine Momentaufnahme, ohne eigene Uhr, Zufall oder Ereigniswarteschlange.
/// Die Nummern laufen erst zum Haus, dann zurück, zuletzt folgen die Träger.</summary>
internal sealed class Loeschablauf
{
    internal enum Arbeit { Warten, Fuellen, Tragen, Reichen, Schuetten, Rueckgabe, Rueckweg }
    internal readonly record struct Pose(Arbeit Art, double Anteil, int Lieferung = -1)
    {
        // default(Pose) ist Warten mit allen Feldern null, auch Lieferung.
        public bool MitEimer => Art != Arbeit.Warten && Lieferung >= 0;
    }

    public Eimerkette Plan { get; }
    public EimerketteDaten Daten { get; }
    public int Reihe => Plan.Plaetze.Count;
    public int Schuetter => Reihe - 1;
    public int Fest => Reihe == 1 ? 1 : 2 * Reihe;
    public int Anzahl => Fest + Plan.Traeger;
    public int Vorrat => Math.Max(1, Reihe / 2);
    public double Aufbau => (Plan.Hilfe?.AufbauMinuten ?? Daten.AufbauMinuten) * Taktgeber.SekundenJeSpielminute;
    public double Abbau => Daten.AbbauMinuten * Taktgeber.SekundenJeSpielminute;
    public double Ende => (Plan.Ende - Plan.Start) * Taktgeber.SekundenJeSpielminute - Aufbau;
    public double Schritt => Daten.SchwallSekunden / 2;
    public Kartenort[] Laufweg { get; }
    private readonly double _hin, _zurueck, _fuellen, _wechsel;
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
        // Der erste Platz liegt meist mitten auf einem Wegstück. Nur den Teil vor der
        // Doppelreihe ablaufen. Die Länge ergibt sich unabhängig von der Anzahl der Kurven.
        var weg = new List<Kartenort> { plan.Quelle.Ort };
        var rest = 0.0;
        if (plan.Traeger > 0)
        {
            var paar = plan.Plaetze[0];
            var kopf = new Kartenort((paar.Voll.X + paar.Leer.X) / 2, (paar.Voll.Z + paar.Leer.Z) / 2);
            for (var i = 1; i < plan.Weg.Count; i++)
            {
                var a = weg[^1];
                var b = plan.Weg[i];
                var getroffen = Math.Abs(a.Abstand(kopf) + kopf.Abstand(b) - a.Abstand(b)) < 1e-6;
                var ziel = getroffen ? kopf : b;
                rest += a.Abstand(ziel);
                weg.Add(ziel);
                if (getroffen) break;
            }
        }
        Laufweg = weg.ToArray();
        _hin = rest / daten.TempoVoll;
        _zurueck = rest / daten.TempoLeer;
        _fuellen = Math.Min(daten.UmlaufSekunden / 2, plan.LieferabstandSekunden);
        _wechsel = plan.Traeger * plan.LieferabstandSekunden - _hin - _zurueck - _fuellen;
    }

    public Kartenort Platz(int i) => i >= Fest ? Plan.Quelle.Ort :
        i < Reihe ? Plan.Plaetze[i].Voll : Plan.Plaetze[Fest - 1 - i].Leer;

    // Knapp ein Fünftel Schritt vor zum nächsten Geber. Die beiden Reihen
    // laufen gegensinnig und bleiben auf ihren geprüften Achsen. An den Enden
    // bleiben alle vier Anschlüsse stehen, auch bei einer sehr kurzen Kette.
    public Kartenort Reihenpunkt(int i)
    {
        var p = Platz(i);
        if (i >= Fest || i % Reihe == 0 || i % Reihe == Reihe - 1) return p;
        var nach = Platz(i + 1);
        var d = p.Abstand(nach);
        var luft = Math.Min(d - Daten.AbstandMin, Daten.AbstandMax - p.Abstand(Platz(i - 1)));
        if (luft <= 0 || d <= 0) return p;
        var u = Math.Min(0.20, luft / d);
        return new(p.X + (nach.X - p.X) * u, p.Z + (nach.Z - p.Z) * u);
    }

    // Auf beiden Seiten der Entnahme abwechselnd längs des Ufers suchen.
    public static int Uferplatz(int index) => index % 2 == 0 ? -index / 2 : (index + 1) / 2;

    // Die ersten Eimer kommen mit den Gebern. Danach begrenzt der Kern-Lieferabstand
    // den Nachschub. Schütter und Schöpfer haben je einen ganzen Takt, die Geber je einen halben.
    private double Vorlauf => (Reihe + (Plan.Traeger == 0 ? 1.2 : 0.2)) * Schritt;
    private double Nachschub => Math.Max(Vorrat * Daten.SchwallSekunden,
        (Reihe - 1) * Schritt + _hin + Daten.UmlaufSekunden / 2);
    public double StartTraeger(int nummer) =>
        Nachschub - Vorlauf - _hin - _fuellen + nummer * Plan.LieferabstandSekunden;
    public double Schwall(int j) => j < Vorrat ? j * Daten.SchwallSekunden :
        Nachschub + (j - Vorrat) * Plan.LieferabstandSekunden;

    // Beide Nachbarn treffen dieselbe Entscheidung am Rand eines halboffenen
    // Intervalls, auch wenn die verschiedenen Subtraktionen um wenige ULP abweichen.
    private const double Grenze = 1e-8;

    public int LetzterSchwall(double t) => t + Grenze < Nachschub
        ? Math.Min(Vorrat - 1, (int)Math.Floor((t + Grenze) / Daten.SchwallSekunden))
        : Vorrat + (int)Math.Floor((t + Grenze - Nachschub) / Plan.LieferabstandSekunden);

    // In der Aufbauzeit halten die Geber ihre mitgebrachten Eimer vor dem Körper.
    // In der Glut bleibt nur der letzte begonnene Schwung in Bewegung.
    public Pose AmPlatz(int i, double t)
    {
        if (i >= Fest) return Pendeln(i - Fest, Math.Min(t, Ende));
        var s = Schritt;
        var aus = t >= Ende;
        if (aus && i != Schuetter) t = Ende;
        var anfang = i == Schuetter ? -1.2 : i < Reihe ? i - Reihe - 0.2 : i - Reihe + 0.8;
        var fuellt = i == 0 && Plan.Traeger == 0 && Reihe > 1;
        if (fuellt) anfang -= 1;
        var dauer = (fuellt || i == Schuetter ? 2 : 1) * s;
        var lokal = (fuellt ? t : Math.Max(-0.7 * s, t)) - anfang * s;
        var j = LetzterSchwall(lokal);
        // Die mitgebrachten Eimer sind beim Anmarsch bereits in der Reihe.
        // Der Schöpfer beginnt erst mit der ersten echten Nachlieferung.
        if (j < 0 || fuellt && j < Vorrat || aus && Schwall(j) >= Ende && i == Schuetter) return default;
        var seit = lokal - Schwall(j);
        if (seit + Grenze >= dauer) return default;
        var u = Math.Max(0, seit / dauer);
        var art = i == Schuetter ? Arbeit.Schuetten : i >= Reihe ? Arbeit.Rueckgabe :
            fuellt ? Arbeit.Fuellen : Arbeit.Reichen;
        return new(art, u, j);
    }

    private double Ruecklauf => (Reihe == 1 ? 0.8 : Reihe + 0.8) * Schritt;
    private double Abholung => StartTraeger(0) + _fuellen + _hin + _wechsel;
    private int ErsteFahrt(double t) => Math.Max(0, (int)Math.Ceiling((t - Abholung - Grenze) / Plan.LieferabstandSekunden));
    private int ErsteAbholung => ErsteFahrt(Ruecklauf);
    private int ErsteFolge => Math.Max(ErsteAbholung + Vorrat, ErsteFahrt(Nachschub + Ruecklauf));

    // Ein leerer Eimer wartet am Kopf, bis ein Träger die Hände frei hat.
    // Ohne Träger nimmt ihn nach einem Umlauf der Schöpfer selbst wieder auf.
    public double Abholzeit(int j)
    {
        if (Plan.Traeger == 0) return Schwall(j + Reihe + 1) - Vorlauf;
        var fahrt = j < Vorrat ? ErsteAbholung + j : ErsteFolge + j - Vorrat;
        return Abholung + fahrt * Plan.LieferabstandSekunden;
    }

    public int Leergut(double t)
    {
        var anzahl = 0;
        for (var j = LetzterSchwall(t - Ruecklauf); j >= 0 && Abholzeit(j) > t + Grenze; j--) anzahl++;
        return anzahl;
    }

    private Pose Pendeln(int nummer, double t)
    {
        var abstand = Plan.LieferabstandSekunden;
        var seit = t - StartTraeger(nummer) + Grenze;
        if (seit < 0) return default;
        var runde = Plan.Traeger * abstand;
        var nr = (int)Math.Floor(seit / runde);
        var j = Vorrat + nummer + nr * Plan.Traeger;
        var zeit = seit - nr * runde;
        if (zeit < _fuellen) return new(Arbeit.Fuellen, zeit / _fuellen, j);
        zeit -= _fuellen;
        if (zeit < _hin) return new(Arbeit.Tragen, zeit / _hin, j);
        zeit -= _hin;
        if (zeit < _wechsel) return new(Arbeit.Warten, zeit / _wechsel);
        // Solange die erste Leerreihe noch nicht am Kopf ist, geht der Träger mit freien Händen.
        var fahrt = j - Vorrat;
        var leer = fahrt - ErsteAbholung;
        if (leer >= Vorrat) leer = fahrt < ErsteFolge ? -1 : Vorrat + fahrt - ErsteFolge;
        return new(Arbeit.Rueckweg, (zeit - _wechsel) / _zurueck, Math.Max(-1, leer));
    }

    public static bool Fern(float zoom, bool ego) => !ego && zoom >= 50;
}
