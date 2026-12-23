namespace Reichsgilde;

// ═════════════════════════════════════════════════════════════════════════════
//  Hinkgang „Lahm“ (VS-1, reine Rechnung ohne Godot – HinkgangTests übersetzt die Datei mit)
//
//  Zeitplan eines Umlaufs ab dem Aufsatz des lahmen Fußes: Der lahme Fuß trägt kurz (0–54 %), der gesunde lang (46–109 %) und schwingt schnell
//  durch. Schrittpaar und Dauer sind beide 90 % des gesunden Gangs, das Tempo – und damit die Ankunft – bleibt gleich. Unter Last wandert der
//  Fuß im Modell genau so schnell zurück, wie der Körper vorrückt: Er steht auf dem Pflaster still. Gebaut wird der Clip in PassantenGangBau.Hinken.cs.
// ═════════════════════════════════════════════════════════════════════════════

/// <summary>Ein hinkendes Schrittpaar (Meter im Modell) und seine Dauer (Sekunden).</summary>
internal readonly record struct Hinkgang(float Schrittpaar, float Dauer)
{
    internal const float Kurz = 0.90f;          // Schrittpaar und Dauer gegen den gesunden Gang
    internal const float LastLahm = 0.54f;      // Anteil des Umlaufs, den der lahme Fuß trägt
    internal const float LastGesund = 0.63f;    // der gesunde trägt länger …
    internal const float AufsatzGesund = 0.46f; // … und setzt früher auf

    internal const float Vorsatz = 0.045f;      // der lahme Fuß greift weiter vor, der gesunde wird nur nachgesetzt (Anteil des Schrittpaars)

    internal float Tempo => Schrittpaar / Dauer;

    /// <summary>Der Hinkgang zum gesunden Gang dieser Art und Gangart.</summary>
    internal static Hinkgang Aus(PassantenGang gesund) => new(2 * gesund.Schritt * Kurz, gesund.Dauer * Kurz);

    /// <summary>Umläufe auf diesem Weg (wie <see cref="PassantenGang.Fortschritt"/>).</summary>
    internal double Fortschritt(double meter, float massstab) => meter / (Schrittpaar * massstab);

    internal static float Last(bool lahm) => lahm ? LastLahm : LastGesund;

    /// <summary>Zeit seit dem eigenen Aufsatz (0…1) zur Phase ab dem Aufsatz des lahmen Fußes.</summary>
    internal static float Eigenphase(float phase, bool lahm)
    {
        var u = (lahm ? phase : phase - AufsatzGesund) % 1;
        return u < 0 ? u + 1 : u;
    }

    /// <summary>Stelle im gesunden Clip für dieses Bein: Stützphase auf Stützphase, Schwung auf Schwung (<paramref name="abheben"/> = Ende der Stützphase dort).</summary>
    internal static float Quellphase(float eigen, bool lahm, float abheben)
    {
        var last = Last(lahm);
        return eigen <= last ? eigen / last * abheben : abheben + (eigen - last) / (1 - last) * (1 - abheben);
    }

    /// <summary>Stelle im gesunden Clip für Rumpf und Arme: Der gesunde Aufsatz (46 %) liegt dort bei 50 %.</summary>
    internal static float Rumpfphase(float phase) => phase + .02032f * (1 - System.MathF.Cos(2 * System.MathF.PI * phase));

    /// <summary>Lage des belasteten Fußes gegen den Körper in Gehrichtung: Mitte der Stützphase etwa unter dem Körper (<see cref="Vorsatz"/>), dann so weit zurück, wie der Körper vorrückt.</summary>
    internal float Standweg(float eigen, bool lahm) => Schrittpaar * (Last(lahm) / 2 + (lahm ? Vorsatz : -Vorsatz) - eigen);

    /// <summary>Schrittlänge beim Aufsatz dieses Fußes: wie weit er vor dem anderen aufsetzt (Meter im Modell).</summary>
    internal float Schritt(bool lahm) => Standweg(0, lahm) - Standweg(lahm ? 1 - AufsatzGesund : AufsatzGesund, !lahm);

    /// <summary>Wie viel Gewicht das Bein trägt (0…1, weich in den Doppelstützen). Beide zusammen ergeben immer 1.</summary>
    internal static float Gewicht(float phase, bool lahm)
    {
        phase = phase % 1; if (phase < 0) phase += 1;
        static float Weich(float x) { x = System.Math.Clamp(x, 0, 1); return x * x * (3 - 2 * x); }
        // Doppelstützen: 0–9 % (gesund → lahm) und 46–54 % (lahm → gesund)
        var l = phase < .3f ? Weich(phase / (LastGesund + AufsatzGesund - 1)) : 1 - Weich((phase - AufsatzGesund) / (LastLahm - AufsatzGesund));
        return lahm ? l : 1 - l;
    }
}
