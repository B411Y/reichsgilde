using System;
using System.IO;
using System.Text;

namespace Reichsgilde;

/// <summary>
/// Schreibt eine Datei so, dass bei jedem Fehler die bisherige erhalten bleibt: erst eine Nebendatei (<c>.neu</c>), dann ihre Länge prüfen
/// (bei voller Platte kann ein Teil fehlen), zuletzt in einem Schritt über das Ziel schieben. Ohne Godot, damit die Tests es prüfen.
/// </summary>
public static class Dateiersetzen
{
    /// <param name="pfad">Echter Pfad auf der Platte (nicht „user://“).</param>
    /// <param name="inhalt">Liefert den Text; darf werfen (Fehler beim Zusammenstellen).</param>
    /// <param name="schreiben">Nur für Tests: ersetzt das Schreiben der Nebendatei.</param>
    /// <returns>null, wenn alles geschrieben ist, sonst der Fehler.</returns>
    public static Exception? Schreiben(string pfad, Func<string> inhalt, Action<string, string>? schreiben = null)
    {
        var neu = pfad + ".neu";
        try
        {
            var text = inhalt();
            if (schreiben is null) File.WriteAllText(neu, text); // UTF-8 ohne Vorspann
            else schreiben(neu, text);
            var (ist, soll) = (new FileInfo(neu).Length, Encoding.UTF8.GetByteCount(text));
            if (ist != soll) throw new IOException($"Datei unvollständig: {ist} von {soll} Bytes", PlatteVoll);
            File.Move(neu, pfad, overwrite: true); // auch unter Windows ohne vorheriges Löschen des Ziels
            return null;
        }
        catch (Exception fehler)
        {
            try { File.Delete(neu); }
            catch (Exception) { /* die halbe Nebendatei bleibt liegen; die Liste zeigt sie nicht, gemeldet wird der erste Fehler */ }
            return fehler;
        }
    }

    private const int PlatteVoll = unchecked((int)0x80070070);

    /// <summary>Der Satz zur Ursache für die Meldung an den Spieler; leer, wenn sie nicht sicher feststeht.</summary>
    public static string Grund(Exception fehler) => fehler switch
    {
        UnauthorizedAccessException => " Die Datei oder der Ordner ist schreibgeschützt.",
        IOException io when io.HResult == PlatteVoll || (OperatingSystem.IsWindows() ? (io.HResult & 0xFFFF) == 39 : io.HResult == 28) => " Die Festplatte ist voll.",
        _ => "",
    };
}
