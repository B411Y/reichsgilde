using System;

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
    /// Womit der Ruß an einem Haus beginnt: nach einem Neubau des Abschnitts mit dem Stand davor (<paramref name="vorher"/>), sonst bei null, wenn es
    /// gerade brennt, und ganz schwarz, wenn das Feuer schon aus ist (nach dem Laden).
    /// </summary>
    public static (float Dach, float Holz) Anfang((float Dach, float Holz)? vorher, bool brennt) =>
        vorher ?? (brennt ? (0f, 0f) : (1f, 1f));

    /// <summary>
    /// Fängt ein zweites Ziel desselben Hauses Feuer, solange dort noch Flammen schlagen, brennt das vorhandene Feuer weiter, bis das letzte aus ist: dieses Ende
    /// (Spielminute). Null, wenn die Flammen schon aus sind: Dann beginnt ein neues Feuer.
    /// </summary>
    public static long? GemeinsamesEnde(long endeDesLaufenden, long beginn, long ende) =>
        beginn < endeDesLaufenden ? Math.Max(endeDesLaufenden, ende) : null;
}
