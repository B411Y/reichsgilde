using System;
using System.Collections.Generic;

namespace Reichsgilde;

/// <summary>
/// Regeln für den Rußstand eines Hauses ohne Godot (Tests: <c>RussstandTests</c>): Er wächst nur, übersteht einen Neubau des Abschnitts, und zwei Brände im selben
/// Haus laufen als einer (Füllhäuser haben teils zwei oder drei Ziele des Kerns; <c>Stadtansicht.Brandhuelle.cs</c>).
/// </summary>
public static class Russstand
{
    /// <summary>Ruß verschwindet nicht durch ein weiteres Feuer: Der höhere Wert gilt (0 sauber bis 1 ganz schwarz).</summary>
    public static float Weiter(float bisher, float neu) => Math.Max(bisher, neu);

    /// <summary>
    /// Womit der Ruß an einem neu gesetzten Haus beginnt. Brennt es gerade: mit dem Stand, den es schon trug (<paramref name="vorher"/>; Neubau des Modells oder des
    /// Abschnitts, zweites Feuer), sonst bei null; den Rest holt der laufende Brand im nächsten Bild auf, auch nach dem Laden. Ist das Feuer aus: ganz schwarz.
    /// </summary>
    public static (float Dach, float Holz) Anfang((float Dach, float Holz)? vorher, bool brennt) =>
        brennt ? vorher ?? (0f, 0f) : (1f, 1f);

    /// <summary>
    /// Fängt ein zweites Ziel desselben Hauses Feuer, solange dort noch Flammen schlagen, brennt das vorhandene Feuer weiter, bis das letzte aus ist: dieses Ende
    /// (Spielminute). Null, wenn die Flammen schon aus sind: Dann beginnt ein neues Feuer.
    /// </summary>
    public static long? GemeinsamesEnde(long endeDesLaufenden, long beginn, long ende) =>
        beginn < endeDesLaufenden ? Math.Max(endeDesLaufenden, ende) : null;

    /// <summary>
    /// Der erste andere Einschlag, der dasselbe Haus trifft (<paramref name="haus"/> nennt es, null = keines). Ein neuer Einschlag übernimmt von ihm Ruß und Träger,
    /// damit nie zwei Hüllen übereinander liegen; zum Jahreswechsel bleibt der Ruß, solange es einen gibt.
    /// </summary>
    public static T? Anderer<T>(IEnumerable<T> alle, T eigener, Func<T, object?> haus) where T : class
    {
        if (haus(eigener) is not { } gesucht) return null;
        foreach (var t in alle)
            if (!ReferenceEquals(t, eigener) && gesucht.Equals(haus(t))) return t;
        return null;
    }
}
