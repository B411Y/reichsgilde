using System;
using System.Collections.Generic;
using System.Linq;

namespace Reichsgilde;

/// <summary>
/// Füllhäuser (Nutzer, 05.12.2026): eingeschossige Häuser (ein Vollgeschoss plus Dachgeschoss) in den Häuserzeilen, die nur zur Kulisse gehören – man
/// kann sie weder betreten noch kaufen oder bewohnen. Dieses Stück kennt kein Godot: welche Häuser Füllhäuser sind, welches Modell wohin kommt (die
/// Breiten der Modelle sind eigene, 5 bis 12 m), ob zwei Nachbarn zu einem breiten Haus werden. Eingebaut in <see cref="Zeilenbelegung"/>, gezeichnet in
/// <c>Stadtansicht.Fuellhaeuser.cs</c>, Tests: <c>FuellhaeuserTests.cs</c>.
///
///   • Etwa jedes dritte Haus einer Zeile ist ein Füllhaus, nie mehr als <see cref="MaxReihe"/> nebeneinander; fest aus Parzelle und Stelle (Streuwert),
///     unabhängig davon, was nebenan gerade steht (zieht ein Einwohner ein, wechselt kein Nachbar).
///   • Die Modelle haben ihre eigene Breite; die Kulisse eines Platzes ist 4, 6 oder 8 m breit. Das Modell wird in der Breite auf den Platz gestaucht oder
///     gestreckt, höchstens um ein Fünftel (<see cref="StreckMin"/>, <see cref="StreckMax"/>); zwei Plätze nebeneinander (zusammen 10 bis 14 m) können ein
///     breites Haus bekommen, damit auch die 10 bis 12 m breiten Modelle vorkommen.
/// </summary>
public static class Fuellhaeuser
{
    /// <summary>Ein Füllhaus-Modell: Name der Datei (ohne Stufe), natürliche Breite (m), Tiefe 8 m wie alle Häuser.</summary>
    public sealed record Art(string Modul, float Breite, bool Stroh, string? DateiName = null)
    {
        /// <summary>Name der Modelldatei ohne Stufe (<c>gebaeude/fuellhaus/&lt;Datei&gt;_lod0.glb</c>).</summary>
        public string Datei => DateiName ?? Modul;
    }

    /// <summary>Die acht Modelle für Menschen (Dateien <c>gebaeude/fuellhaus/f_&lt;modul&gt;_lod0|1|2.glb</c>), mit ihren Breiten aus den Dateien.</summary>
    public static readonly Art[] Alle =
    {
        new("f_g4_stroh", 5f, true), new("f_g4_ziegel", 6f, false), new("f_g6_stroh", 7.5f, true), new("f_g8_ziegel", 8.5f, false),
        new("f_t6_stroh", 10f, true), new("f_t6_ziegel", 8.5f, false), new("f_t8_stroh", 10.5f, true), new("f_t8_ziegel", 12f, false),
    };

    /// <summary>
    /// Das L-Eckhaus (Nutzer, 05.12.2026) für rechtwinklige Kreuzungsecken: 14 × 14 m, Ursprung an der Kreuzungsecke, Giebel zu beiden Straßen, an der Ecke ein
    /// offener Platz von 6 × 6 m (<see cref="EckPlatz"/>). Es ersetzt auf Wurf das Giebelhaus der Ecke, wenn die Nachbarn der Zeilen Platz machen.
    /// </summary>
    public static readonly Art[] EckL = { new("f_eckl_ziegel", 14f, false, "eckhaus_mensch_l_ziegel"), new("f_eckl_stroh", 14f, true, "eckhaus_mensch_l_stroh") };

    /// <summary>Seitenlänge des Eckhauses im Modell (m) und Kantenlänge des Platzes an der Kreuzungsecke (m).</summary>
    public const double EckMass = 14, EckPlatz = 6;

    /// <summary>Ist das Modul ein L-Eckhaus?</summary>
    public static bool IstEckL(string modul) => Array.Exists(EckL, a => a.Modul == modul);

    /// <summary>Jedes dritte Haus.</summary>
    public const uint Nenner = 3;

    /// <summary>Nie mehr als so viele Füllhäuser nebeneinander.</summary>
    public const int MaxReihe = 3;

    /// <summary>Um wie viel das Modell in der Breite höchstens gestaucht (Faktor) bzw. gestreckt wird.</summary>
    public const float StreckMin = 0.8f, StreckMax = 1.2f;

    /// <summary>Zwei Nachbarn werden zu einem breiten Haus, wenn ihre Summe in diesem Bereich liegt (m) und ein Wurf es will.</summary>
    public const double PaarMin = 10, PaarMax = 14;

    /// <summary>Nur zum Messen (Startoption <c>--fuelltest=1</c>): jedes Haus ist ein Füllhaus, ohne Obergrenze.</summary>
    public static bool Voll { get; set; }

    // Hinweis: Das niedrigste Bit des FNV-Streuwerts hängt nur von der Zahl der ungeraden Zeichen ab (Zeilenplan.Streuwert); für Ja/Nein-Würfe darum höhere Bits (>> 8).

    /// <summary>Ist das Modul ein Füllhaus (Name beginnt mit „f_“; die Zeilenmodule heißen „k_…“, „seite_…“)?</summary>
    public static bool Ist(string modul) => modul.StartsWith("f_", StringComparison.Ordinal);

    public static Art? Von(string modul) => Array.Find(Alle, a => a.Modul == modul) ?? Array.Find(EckL, a => a.Modul == modul);

    /// <summary>
    /// Welche Häuser einer Zeile (in der Reihenfolge entlang der Front) Füllhäuser sind, nach dem Streuwert ihres Schlüssels (Parzelle und Stelle) und
    /// mit der Obergrenze <see cref="MaxReihe"/> – ein Haus, das das Maß sprengte, bleibt ein gewöhnliches.
    /// </summary>
    public static bool[] Bestimmen(IReadOnlyList<string> schluessel)
    {
        var aus = new bool[schluessel.Count];
        if (Voll) { Array.Fill(aus, true); return aus; }
        var reihe = 0;
        for (var i = 0; i < aus.Length; i++)
        {
            var wunsch = Zeilenplan.Streuwert(schluessel[i] + "|fuellhaus") % Nenner == 0;
            aus[i] = wunsch && reihe < MaxReihe;
            reihe = aus[i] ? reihe + 1 : 0;
        }
        return aus;
    }

    /// <summary>
    /// Das Modell für einen Platz der Breite <paramref name="breite"/> (m): unter den Modellen, deren Breite sich um höchstens ein Fünftel ändern muss,
    /// eines nach dem Streuwert des Schlüssels; passt keines, das mit dem kleinsten Streckfaktor (null nur bei Breite 0 oder weniger).
    /// </summary>
    public static Art? Waehlen(double breite, string schluessel)
    {
        if (breite <= 0) return null;
        var passend = Alle.Where(a => breite / a.Breite is >= StreckMin - 1e-6 and <= StreckMax + 1e-6).ToList();
        if (passend.Count == 0) return Alle.OrderBy(a => Math.Abs(Math.Log(breite / a.Breite))).First();
        return passend[(int)(Zeilenplan.Streuwert(schluessel + "|fuellmodell") % (uint)passend.Count)];
    }

    /// <summary>Wollen zwei benachbarte Füllhäuser der Breiten <paramref name="a"/> und <paramref name="b"/> ein Haus werden (Summe im Bereich, Wurf des Schlüssels)?</summary>
    public static bool Paar(double a, double b, string schluessel) =>
        a + b >= PaarMin - 1e-6 && a + b <= PaarMax + 1e-6 && (Zeilenplan.Streuwert(schluessel + "|fuellpaar") >> 8) % 2 == 0;
}
