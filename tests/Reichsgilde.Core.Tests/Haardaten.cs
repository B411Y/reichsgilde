using System.Collections.Concurrent;
using Reichsgilde;

/// <summary>
/// Die gepackten Haardaten des Spiels (<c>*.gz</c>), je Testlauf einmal entpackt: Drei Testklassen lesen für 32 Köpfe dieselben 79 Formen, mehrfach
/// entpacken kostete den größten Teil ihrer Zeit. Jeder Abruf gibt eine eigene Kopie – die Tests passen die Haare darin ein und ändern sie.
/// </summary>
static class Haardaten
{
    static readonly ConcurrentDictionary<string, Lazy<byte[]>> Entpackt = new(StringComparer.Ordinal);

    public static byte[] Lesen(string pfad) =>
        (byte[])Entpackt.GetOrAdd(Path.GetFullPath(pfad), p => new(() => HaarAnpassung.Entpacken(File.ReadAllBytes(p)))).Value.Clone();
}
