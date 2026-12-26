namespace Reichsgilde;

/// <summary>Die Stellen am Würfeltisch, an denen etwas zu hören ist (Nutzer, WU-26).</summary>
public enum Tischklang { Schuetteln, AufschlagLeder, AufschlagHolz, BecherAbsetzen, KerzeAnzuenden, Knistern }

/// <summary>
/// Die Regeln der Klänge am Würfeltisch ohne Godot (<c>KlangWuerfelTests.cs</c>): wie die Dateien heißen, wie laut und wie hoch ein Klang zu seiner Stärke ist und wie dicht
/// zwei gleiche aufeinander folgen dürfen. Gespielt wird in <see cref="KlangWuerfel"/>.
///
/// <b>Aufnahmen einsetzen, ohne Code zu ändern:</b> Dateien nach <see cref="Ordner"/> legen, benannt nach der Stelle und einer Nummer von 1 bis <see cref="HoechsteNummer"/>, etwa
/// <c>aufschlag_leder_1.ogg</c>, <c>aufschlag_leder_2.ogg</c> (auch <c>.wav</c>). Alle vorhandenen wechseln sich ab; fehlt eine Stelle ganz, bleibt sie stumm.
/// </summary>
public static class KlangWuerfelModell
{
    public const string Ordner = "res://assets/audio/geraeusche/wuerfeltisch/";
    public const int HoechsteNummer = 12;

    /// <summary>Wie die Dateien einer Stelle heißen (ohne Nummer und Endung).</summary>
    public static string Name(Tischklang klang) => klang switch
    {
        Tischklang.Schuetteln => "schuetteln",
        Tischklang.AufschlagLeder => "aufschlag_leder",
        Tischklang.AufschlagHolz => "aufschlag_holz",
        Tischklang.BecherAbsetzen => "becher_absetzen",
        Tischklang.KerzeAnzuenden => "kerze_anzuenden",
        _ => "knistern",
    };

    /// <summary>Alle Dateien einer Stelle, die es gibt. Lücken in den Nummern schaden nicht.</summary>
    public static IEnumerable<string> Dateien(Tischklang klang, Func<string, bool> gibtEs)
    {
        for (var nummer = 1; nummer <= HoechsteNummer; nummer++)
            foreach (var endung in new[] { ".ogg", ".wav" })
                if (gibtEs($"{Ordner}{Name(klang)}_{nummer}{endung}")) { yield return $"{Ordner}{Name(klang)}_{nummer}{endung}"; break; }
    }

    /// <summary>Pegel in dB bei voller Stärke; Grundwerte, bis der Nutzer die Aufnahmen gehört hat.</summary>
    private static float Voll(Tischklang klang) => klang switch
    {
        Tischklang.Schuetteln => -7,
        Tischklang.AufschlagLeder => -4,
        Tischklang.AufschlagHolz => -3,
        Tischklang.BecherAbsetzen => -5,
        Tischklang.KerzeAnzuenden => -8,
        _ => -16, // leises Knistern
    };

    /// <summary>
    /// Lautstärke in dB und Tonhöhe zu einer Stärke von 0 bis 1. Der Schall wächst mit der Wucht des Stoßes (halbe Wucht: 6 dB leiser), und wer kräftig aufschlägt, klingt ein
    /// wenig heller.
    /// </summary>
    public static (float Db, float Hoehe) Pegel(Tischklang klang, float staerke)
    {
        staerke = Math.Clamp(staerke, 0.06f, 1);
        return (Voll(klang) + 20 * MathF.Log10(staerke), 0.97f + 0.06f * staerke);
    }

    /// <summary>
    /// Kürzester Abstand zwischen zwei gleichen Klängen in Sekunden: Das Klappern im Becher meldet sich in jedem Bild. Zwei Würfel dürfen fast zugleich aufschlagen, jeder ist zu
    /// hören.
    /// </summary>
    public static double Sperre(Tischklang klang) => klang == Tischklang.Schuetteln ? 0.07 : klang is Tischklang.AufschlagLeder or Tischklang.AufschlagHolz ? 0.008 : 0.3;

    /// <summary>Sekunden bis zum nächsten Knistern der Kerze, ungleich verteilt; <paramref name="zufall"/>: 0 bis 1.</summary>
    public static double Knisterpause(double zufall) => 1.5 + 6 * zufall * zufall;
}
