using System;
using System.Linq;

namespace Reichsgilde;

/// <summary>
/// Was im Hintergrund geladen werden darf: nur Bilder und Klänge. Modelle, Szenen, Stoffe und Shader lädt immer der Hauptfaden.
///
/// Warum: Lädt Godot ein Modell im Hintergrund, wartet der ladende Arbeitsfaden darauf, dass die Shader des Modells übersetzt sind. Übersetzen sollen sie
/// andere Arbeitsfäden. Laden viele Modelle zugleich, warten irgendwann alle Fäden und keiner übersetzt mehr: Das Spiel steht für immer. So geschehen beim
/// ersten Start nach der Installation, solange noch kein Shader gespeichert ist (25.12.2026). Lädt der Hauptfaden, belegt das Laden keinen Arbeitsfaden, und
/// nie wird zugleich geladen und gezeichnet. Eine verwandte Falle bleibt: Kommen TAA, FSR 2.2 oder globale Beleuchtung erst nach den Modellen dazu, kann auch
/// der Hauptfaden für immer warten; dagegen hilft <c>Fenster.ErweiterteShaderAnlegen</c>. Ohne Godot, damit ein Test es prüft (VorladeregelTests.cs).
/// </summary>
public static class Vorladeregel
{
    private static readonly string[] Endungen = { ".webp", ".png", ".jpg", ".ogg", ".wav", ".mp3" };

    /// <summary>Darf diese Datei (<c>res://…</c>) neben dem Zeichnen laden?</summary>
    public static bool ImHintergrund(string pfad) => Endungen.Any(e => pfad.EndsWith(e, StringComparison.OrdinalIgnoreCase));
}
