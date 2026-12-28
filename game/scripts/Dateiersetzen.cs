using System;
using System.IO;
using System.Text;

namespace Reichsgilde;

/// <summary>
/// Schreibt eine Datei so, dass bei jedem Fehler die bisherige erhalten bleibt: erst eine Nebendatei im selben Ordner
/// (<c>&lt;name&gt;.neu</c>), auf die Platte bringen, ihre Länge prüfen (bei voller Platte kann ein Teil fehlen), zuletzt in einem
/// Schritt über das Ziel schieben. Eine schreibgeschützte Datei bleibt geschützt, unter Linux behält sie ihre Rechte, bei einer Verknüpfung wird
/// die Datei dahinter ersetzt. Bricht das Programm ab, kann die Nebendatei liegen bleiben; sie wird nie geladen, und das nächste Speichern überschreibt sie (es bleibt höchstens eine je Datei).
/// Ohne Godot, damit die Tests es prüfen. Für Spielstände, Karten und den Felsgruppen-Katalog.
/// </summary>
public static class Dateiersetzen
{
    /// <param name="pfad">Echter Pfad auf der Platte (nicht „user://“).</param>
    /// <param name="inhalt">Liefert den Text; darf werfen (Fehler beim Zusammenstellen).</param>
    /// <param name="schreiben">Nur für Tests: ersetzt das Schreiben der Nebendatei.</param>
    /// <returns>null, wenn alles geschrieben ist, sonst der Fehler.</returns>
    public static Exception? Schreiben(string pfad, Func<string> inhalt, Action<string, string>? schreiben = null)
    {
        string? neu = null; // erst gesetzt, wenn die Nebendatei offen ist
        try
        {
            var text = inhalt();
            var bytes = Encoding.UTF8.GetBytes(text); // UTF-8 ohne Vorspann
            // Verschieben ersetzte sonst die Verknüpfung selbst durch eine gewöhnliche Datei.
            var ziel = new FileInfo(pfad).LinkTarget is null ? pfad : File.ResolveLinkTarget(pfad, returnFinalTarget: true)!.FullName;
            var vorhanden = File.Exists(ziel);
            if (vorhanden) SchreibschutzPruefen(ziel);
            var name = ziel + ".neu"; // fester Name: der Rest eines Absturzes wird überschrieben, Reste sammeln sich nicht an
            using (var datei = new FileStream(name, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                neu = name;
                if (schreiben is null)
                {
                    datei.Write(bytes);
                    datei.Flush(flushToDisk: true); // vor dem Tausch auf der Platte, sonst wäre nach Stromausfall die neue Datei leer
                }
            }
            schreiben?.Invoke(neu, text);
            var ist = new FileInfo(neu).Length;
            if (ist != bytes.Length) throw new IOException($"Datei unvollständig: {ist} von {bytes.Length} Bytes", PlatteVoll);
            if (vorhanden && !OperatingSystem.IsWindows()) File.SetUnixFileMode(neu, File.GetUnixFileMode(ziel));
            File.Move(neu, ziel, overwrite: true); // auch unter Windows ohne vorheriges Löschen des Ziels
            return null;
        }
        catch (Exception fehler)
        {
            try { if (neu is not null) File.Delete(neu); }
            catch (Exception) { /* die halbe Nebendatei bleibt liegen; die Liste zeigt sie nicht, gemeldet wird der erste Fehler */ }
            return fehler;
        }
    }

    /// <summary>Verschieben umgeht unter Linux den Schreibschutz der Zieldatei (es zählt nur der Ordner), deshalb vorher selbst prüfen.</summary>
    private static void SchreibschutzPruefen(string ziel)
    {
        if (new FileInfo(ziel).IsReadOnly) throw new UnauthorizedAccessException($"Schreibgeschützt: {ziel}");
        // Öffnen ohne zu kürzen: fängt fehlende Rechte, die das Merkmal nicht zeigt (etwa Zugriffslisten unter Windows).
        using var probe = new FileStream(ziel, FileMode.Open, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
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
