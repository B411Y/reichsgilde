using Reichsgilde.Core;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

namespace Reichsgilde;

/// <summary>Eine Zeile im Fenster „Die Reihenfolge“.</summary>
/// <param name="Platz">Platz in der Reihenfolge ab 1.</param>
/// <param name="Wuerfe">Je Runde die Augen (null: in dieser Runde nicht dabei).</param>
public sealed record WuerfelZeile(Konto Haus, int Platz, IReadOnlyList<Augen?> Wuerfe);

/// <summary>Ein Eintrag der Leiste „wer ist dran“.</summary>
public sealed record LeistenEintrag(Konto Haus, bool Steht, bool Dran);

/// <summary>
/// Die Logik hinter der Anzeige des Würfelns um die Startplätze (<see cref="WuerfelAnzeige"/>) ohne Godot, damit sie getestet werden kann.
/// Sie liest nur die Abfragen der <see cref="Startreihenfolge"/>; die Würfe sind erst zu sehen, wenn die Reihenfolge feststeht.
/// </summary>
public static class Wuerfeltafel
{
    /// <summary>„Meier“, „Pasch“ oder die beiden Augen.</summary>
    public static string Benennung(Augen a) => a.IstMeier ? "Meier" : a.IstPasch ? "Pasch" : $"{a.Hoch} und {a.Tief}";

    /// <summary>Um wie viel das Fenster „Die Reihenfolge“ kleiner gezeichnet wird, damit es mit Abstand zum Bildrand ins Bild passt (1: gar nicht).</summary>
    /// <param name="seite">Abstand links und rechts (dort steht das „?“).</param>
    /// <param name="rand">Abstand oben und unten.</param>
    public static float Verkleinerung(float breite, float hoehe, float bildBreite, float bildHoehe, float seite, float rand) =>
        Math.Min(1f, Math.Min((bildBreite - 2 * seite) / breite, (bildHoehe - 2 * rand) / hoehe));

    /// <summary>
    /// Eine geladene Partie steht in der Pause des Spielers. Mitten in der Platzwahl geht die Pause hier gleich weg: Dort hält das Spiel die Zeit selbst an, und Leertaste und
    /// Pausenknopf wirken nicht. Bliebe sie, stünde die Zeit auch nach dem letzten Gebäude, und die Bürger, die mit dem ersten Takt einziehen, kämen nie.
    /// </summary>
    public static void PauseNachDemLaden(Simulation simulation, Konto spieler)
    {
        if (simulation.Wirtschaft is { } w && (w.StartreihenfolgeOffen || w.Bauen.StartwahlVon(spieler) is not null)) simulation.Takt.IstPausiert = false;
    }

    /// <summary>
    /// Die Bürger ziehen mit dem ersten Takt der Partie ein. Steht die Zeit in der Pause des Spielers, käme er nie: Das Spielmenü ging gleich nach dem letzten Gebäude auf, oder
    /// der geladene Stand ist dort gespeichert. Der Einzug lässt die Pause darum bis zu diesem Takt ruhen. Wahr: Danach muss sie wieder gelten.
    /// </summary>
    public static bool PauseRuhenLassen(Taktgeber takt)
    {
        var pause = takt.Spielerpause;
        takt.IstPausiert = false;
        return pause;
    }

    /// <summary>Alle Häuser in ihrer Reihenfolge mit allen Würfen; leer, solange gewürfelt wird.</summary>
    public static IReadOnlyList<WuerfelZeile> Zeilen(Startreihenfolge s) =>
        s.Reihenfolge.Select((haus, i) => new WuerfelZeile(haus, i + 1, Enumerable.Range(1, s.FertigeRunden).Select(r => s.EigenerWurf(haus, r)?.Augen).ToList())).ToList();

    /// <summary>Die Reihenfolge des Setzens; leer, solange gewürfelt wird. „Steht“: Wohnhaus und Betrieb sind gesetzt.</summary>
    public static IReadOnlyList<LeistenEintrag> Leiste(Startreihenfolge s)
    {
        var amZug = s.AmZug;
        var reihe = s.Reihenfolge;
        return reihe.Select(haus => new LeistenEintrag(haus, s.Setzungen.Count(x => x.Haus == haus) >= 2, haus == amZug)).ToList();
    }
}

/// <summary>
/// Das Tempo der Rivalen beim Setzen: nach dem letzten Ereignis eine kurze Pause, dann genau ein <see cref="RivalSetzen"/>. Zwei Gebäude je
/// Rivale ergeben mit der Vorgabe rund 2 Sekunden.
/// </summary>
public sealed class Setztakt
{
    private double _gewartet;

    public Setztakt(double pauseSekunden) => Pause = pauseSekunden;

    public double Pause { get; }

    /// <summary>Jedes Bild. True genau dann, wenn jetzt gesetzt werden soll; die Uhr beginnt dann von vorn.</summary>
    public bool Faellig(double delta, bool darf)
    {
        if (!darf)
        {
            _gewartet = 0;
            return false;
        }
        _gewartet += delta;
        if (_gewartet < Pause) return false;
        _gewartet = 0;
        return true;
    }
}

/// <summary>
/// Vom Würfeltisch in die Stadt (Nutzer, WU-25: „wie so eine Schwarzblende. Und dann geht die Schwarzblende wieder zurück und man ist dann in der richtigen Spielszene“):
/// Während die Kamera auf den Stadtplan fährt (<c>WuerfelBuehne.ZumPlan</c>), wird das Bild schwarz. Erst im Schwarzen beginnt die Stadt zu zeichnen, denn ihre ersten Bilder
/// sind lang; hell wird es, sobald sie rund läuft. So sieht man nie einen Ruckler, und das Schwarz dauert nur so lange wie nötig. Ohne Godot (<c>WuerfeltafelTests.cs</c>):
/// Der Aufrufer ruft jedes Bild <see cref="Schritt"/> und richtet sich nach <see cref="Schwaerze"/> und <see cref="StadtZeichnet"/>.
/// </summary>
public sealed class Stadtblende
{
    public enum Stufe { Fahrt, Schwarz, Hell, Fertig }

    /// <summary>Sekunden ab dem Aufbruch: ab hier wird es dunkel, hier ist es schwarz (kurz vor dem Ende der Kamerafahrt, damit man sie nie stehen sieht). So lange dauert das Aufhellen.</summary>
    public const double DunkelAb = 1.8, Dunkel = 2.7, Aufhellen = 0.8;

    /// <summary>So viele Bilder waren ganz schwarz zu sehen, bevor die Stadt zu zeichnen beginnt; so viele ruhige Bilder in Folge braucht sie; so viele Sekunden wird höchstens auf sie gewartet.</summary>
    public const int SchwarzeBilder = 2, RuhigeBilder = 3;
    public const double Hoechstens = 8;

    private double _zeit, _stadtMs, _kuerzestes = double.MaxValue; // _stadtMs: so lange zeichnet die Stadt schon im Schwarzen
    private int _schwarz, _ruhig;

    public Stufe Lage { get; private set; }

    /// <summary>Wie schwarz das Bild ist, 0 bis 1.</summary>
    public float Schwaerze { get; private set; }

    /// <summary>Soll die Stadt schon zeichnen?</summary>
    public bool StadtZeichnet { get; private set; }

    /// <summary>Für das Protokoll: wie viele Bilder die Stadt im Schwarzen gezeichnet hat, das längste davon (ms) und wie lange es ganz schwarz war (ms).</summary>
    public (int Bilder, double Laengstes, double Schwarz) Messung { get; private set; }

    /// <param name="delta">Sekunden seit dem vorigen Bild, wie Godot sie nennt.</param>
    /// <param name="bildMs">Wie lange das vorige Bild wirklich gedauert hat.</param>
    public void Schritt(double delta, double bildMs)
    {
        switch (Lage)
        {
            case Stufe.Fahrt:
                _zeit += Math.Min(delta, 0.05); // im Takt der Bühne: Ein langes Bild lässt weder Fahrt noch Blende springen
                Schwaerze = Weich((_zeit - DunkelAb) / (Dunkel - DunkelAb));
                if (_zeit >= Dunkel) (Lage, Schwaerze) = (Stufe.Schwarz, 1);
                return;
            case Stufe.Schwarz:
                var m = Messung;
                m.Schwarz += bildMs;
                if (StadtZeichnet)
                {
                    (m.Bilder, m.Laengstes) = (m.Bilder + 1, Math.Max(m.Laengstes, bildMs));
                    // Ruhig ist ein kurzes Bild oder, auf einem langsamen Rechner, eines, das nicht mehr aus der Reihe fällt
                    _ruhig = bildMs < 50 || (m.Bilder > 2 && bildMs < 1.35 * _kuerzestes) ? _ruhig + 1 : 0;
                    _kuerzestes = Math.Min(_kuerzestes, bildMs);
                    _stadtMs += bildMs;
                }
                Messung = m;
                StadtZeichnet = ++_schwarz >= SchwarzeBilder;
                // Gewartet wird erst ab dem ersten Bild der Stadt: Ein langes Bild davor (Ruhezustand) ließe es hell werden, bevor sie überhaupt frei ist
                if (_ruhig >= RuhigeBilder || _stadtMs > Hoechstens * 1000) (Lage, _zeit) = (Stufe.Hell, 0);
                return;
            case Stufe.Hell:
                _zeit += Math.Min(delta, 0.05);
                Schwaerze = 1 - Weich(_zeit / Aufhellen);
                if (_zeit >= Aufhellen) (Lage, Schwaerze) = (Stufe.Fertig, 0);
                return;
        }
    }

    private static float Weich(double t)
    {
        t = Math.Clamp(t, 0, 1);
        return (float)(t * t * (3 - 2 * t));
    }
}
