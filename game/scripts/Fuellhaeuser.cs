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
///   • Welche Parzellen Füllhäuser tragen (etwa jedes vierte Haus, nie mehr als <see cref="MaxReihe"/> nebeneinander, dazu die L-Eckhäuser), rechnet
///     der Kern fest aus der Karte (<see cref="Reichsgilde.Core.Bauen.Fuellhausplan"/>); er sperrt sie für Einwohner, Neubau und Abriss. Hier nur das Aussehen.
///   • Die Modelle haben ihre eigene Breite; die Kulisse eines Platzes ist 4, 6 oder 8 m breit. Die Auswahl vergleicht Platz und Nennbreite
///     mit einem Spiel von einem Fünftel (<see cref="StreckMin"/>, <see cref="StreckMax"/>); zwei Plätze nebeneinander (zusammen 10 bis 14 m), die der
///     Kern als Paar festlegt, bekommen ein breites Haus, damit auch die 10,5 und 12 m breiten Modelle vorkommen.
/// </summary>
public static class Fuellhaeuser
{
    /// <summary>Nur für schmale Kulissenreste in einer Zeile. Nimmt weder an der Modellwahl noch an der Paarbildung teil.</summary>
    public static readonly Art Schmalhaus = new("f_g3_ziegel", 3f, false);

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
    /// offener Platz von 6,24 × 6,30 m (<see cref="EckPlatzU"/>, <see cref="EckPlatzV"/>). Es ersetzt auf Wurf das Giebelhaus der Ecke, wenn die Nachbarn der Zeilen Platz machen.
    /// </summary>
    public static readonly Art[] EckL = { new("f_eck_l_ziegel", 14f, false), new("f_eck_l_stroh", 14f, true) };

    /// <summary>Seitenlänge des Eckhauses im Modell (m).</summary>
    public const double EckMass = Reichsgilde.Core.Bauen.Fuellhausplan.EckMass;

    /// <summary>Platz an der Kreuzungsecke (m): Breite entlang der Vorderseite (u) und Tiefe (v). Das Ziegel-Eckhaus (eigene Bauskripte, <c>tools/modelle/neubau/eck_l.py</c>) misst ihn an der Dachkante (Traufe) der beiden Hofseiten, 6,24 × 6,30; seine Wände stehen 0,35 m weiter innen, der Platz zwischen den Wänden ist also größer. Die Stroh-Fassung (altes Tripo-Modell) misst an den Wandflächen mit demselben Ergebnis.</summary>
    public const double EckPlatzU = 6.24, EckPlatzV = 6.30;

    /// <summary>Ist das Modul ein L-Eckhaus?</summary>
    public static bool IstEckL(string modul) => Array.Exists(EckL, a => a.Modul == modul);

    /// <summary>Jedes vierte Haus (<see cref="Reichsgilde.Core.Bauen.Fuellhausplan.Nenner"/>).</summary>
    public const uint Nenner = Reichsgilde.Core.Bauen.Fuellhausplan.Nenner;

    /// <summary>Nie mehr als so viele Füllhäuser nebeneinander (<see cref="Reichsgilde.Core.Bauen.Fuellhausplan.MaxReihe"/>).</summary>
    public const int MaxReihe = Reichsgilde.Core.Bauen.Fuellhausplan.MaxReihe;

    /// <summary>Verhältnis von Platz und Nennbreite bei der Auswahl vor der Türdrehung.</summary>
    public const float StreckMin = 0.8f, StreckMax = 1.2f;

    /// <summary>Breitester einzelner Platz (m, größtes Giebelhaus <see cref="Reichsgilde.Core.Bauen.Fuellhausplan.Koerperbreite"/>).</summary>
    public const double EinzelMax = 8;

    /// <summary>Zwei Nachbarn werden zu einem breiten Haus, wenn ihre Summe in diesem Bereich liegt (m) – der Kern legt die Paare fest (<see cref="Reichsgilde.Core.Bauen.Fuellhausplan.Paare"/>).</summary>
    public const double PaarMin = Reichsgilde.Core.Bauen.Fuellhausplan.PaarMin, PaarMax = Reichsgilde.Core.Bauen.Fuellhausplan.PaarMax;

    /// <summary>Nur zum Messen (Startoption <c>--fuelltest=1</c>): jedes Haus ist ein Füllhaus, ohne Obergrenze.</summary>
    public static bool Voll { get; set; }

    // Hinweis: Das niedrigste Bit des FNV-Streuwerts hängt nur von der Zahl der ungeraden Zeichen ab (Zeilenplan.Streuwert); für Ja/Nein-Würfe darum höhere Bits (>> 8).

    /// <summary>Ist das Modul ein Füllhaus (Name beginnt mit „f_“; die Zeilenmodule heißen „k_…“, „seite_…“)?</summary>
    public static bool Ist(string modul) => modul.StartsWith("f_", StringComparison.Ordinal);

    public static Art? Von(string modul) => modul == Schmalhaus.Modul ? Schmalhaus
        : Array.Find(Alle, a => a.Modul == modul) ?? Array.Find(EckL, a => a.Modul == modul);

    /// <summary>Welche Häuser einer Zeile Füllhäuser sein wollen – die Rechnung steht im Kern (<see cref="Reichsgilde.Core.Bauen.Fuellhausplan.Bestimmen"/>).</summary>
    public static bool[] Bestimmen(IReadOnlyList<string> schluessel)
    {
        if (!Voll) return Reichsgilde.Core.Bauen.Fuellhausplan.Bestimmen(schluessel);
        var aus = new bool[schluessel.Count];
        Array.Fill(aus, true);
        return aus;
    }

    /// <summary>
    /// Das Modell für einen Platz der Breite <paramref name="breite"/> (m): unter den Modellen, deren Breite sich um höchstens ein Fünftel ändern muss,
    /// eines nach dem Streuwert des Schlüssels (höhere Bits); auf einem breiten Paar nur die, die auf keinen einzelnen Platz passen, wenn eines davon passt;
    /// passt keines, das mit dem kleinsten Streckfaktor (null nur bei Breite 0 oder weniger).
    /// </summary>
    public static Art? Waehlen(double breite, string schluessel)
    {
        if (breite <= 0) return null;
        var passend = Alle.Where(a => breite / a.Breite is >= StreckMin - 1e-6 and <= StreckMax + 1e-6).ToList();
        if (passend.Count == 0) return Alle.OrderBy(a => Math.Abs(Math.Log(breite / a.Breite))).First();
        // breite Paare (F17 B, 05.12.2026: nur noch jedes zweite) tragen zuerst die Modelle, die auf keinen einzelnen Platz passen (f_t8_stroh, f_t8_ziegel)
        var nurBreit = passend.Where(a => a.Breite * StreckMin > EinzelMax + 1e-6).ToList();
        if (nurBreit.Count > 0) passend = nurBreit;
        return passend[(int)((Zeilenplan.Streuwert(schluessel + "|fuellmodell") >> 8) % (uint)passend.Count)];
    }

    /// <summary>Nur zum Messen (<see cref="Voll"/>, ohne Plan des Kerns): Wollen zwei benachbarte Füllhäuser der Breiten <paramref name="a"/> und <paramref name="b"/> ein Haus werden (Summe im Bereich, Wurf des Schlüssels)?</summary>
    public static bool Paar(double a, double b, string schluessel) =>
        a + b >= PaarMin - 1e-6 && a + b <= PaarMax + 1e-6 && (Zeilenplan.Streuwert(schluessel + "|fuellpaar") >> 8) % 2 == 0;
}
