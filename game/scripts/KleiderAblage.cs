using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Reichsgilde;

/// <summary>
/// Dateiform der fertigen Stadtkleidung in <c>user://kleider_vat/</c> (Stadtansicht.Kleiderablage.cs), je Körper, Gang und Barett eine Datei:
/// Kennung, Fassung, Schlüssel, Längen aller Blöcke, die Blöcke, MD5 über alles davor, Endmarke. Ohne Godot, damit ein Test sie prüft (KleiderAblageTests.cs).
/// </summary>
public static class KleiderAblage
{
    /// <summary>
    /// Fassung von Rechnung und Dateiform. Erhöhen, sobald sich am Ergebnis etwas ändert, das nicht aus einer Datei des Schlüssels kommt (Schnitt, Gang,
    /// Standhaltung, 30 Bilder je Sekunde, Achselkorrektur, Schichten, Fernnetz). Ein Test meldet geänderten Rechencode (KleiderAblageTests.cs).
    /// </summary>
    public const int Fassung = 3;
    /// <summary>So viele Bytes liest, schreibt und prüft ein Schritt.</summary>
    public const int Stueck = 256 * 1024;
    /// <summary>Größer ist kein Satz (heute höchstens 4,5 MB). Schützt vor kaputten Längen, ehe Speicher angelegt wird.</summary>
    public const int Hoechstlaenge = 16 * 1024 * 1024;
    /// <summary>Neben- und Prüfdateien, die jünger sind, kann ein zweites laufendes Spiel gerade schreiben.</summary>
    private static readonly TimeSpan Liegezeit = TimeSpan.FromDays(1);
    /// <summary>Reihenfolge der Blöcke, wie KleiderVat sie füllt.</summary>
    public const int Masse = 0, Punkte = 1, Normalen = 2, Uv = 3, Schnitt = 4, Kennungen = 5, Wege = 6, Index = 7, Grund = 8, Kopfposen = 9, Schichten = 10, Lage = 11, Richtung = 12, Arm = 13, Armlage = 14, Armrichtung = 15, Zahl = 16;

    internal const uint Kennung = 0x4C4B4752; // „RGKL“
    private const int SchluesselLaenge = 32;
    internal const int KopfLaenge = 4 + 4 + SchluesselLaenge + 4 * Zahl;
    internal const int EndeLaenge = 16 + 4;
    private const int MasseLaenge = 24;
    /// <summary>Punkte der Rockketten je Gangbild (KleiderFeder.Anzahl).</summary>
    internal const int Rockpunkte = FigurenLod.StoffBahnen * (FigurenLod.StoffGlieder + 1);
    private static int _zaehler;

    /// <summary>Gehört nur diesem Spiel und nur diesem Aufruf, auch wenn zwei Spiele zugleich laufen.</summary>
    internal static string Eigenname() => $"{Environment.ProcessId}_{System.Threading.Interlocked.Increment(ref _zaehler)}";

    /// <summary>Schlüssel (32 Zeichen) aus allem, wovon ein Satz abhängt.</summary>
    public static string Schluessel(IEnumerable<string> teile) =>
        Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(Fassung + string.Concat(teile.Select(t => $"|{t.Length}:{t}")))));

    public static string Dateiname(string koerper, int gang, bool barett) => $"{koerper}_g{gang}{(barett ? "_barett" : "")}.bin";

    /// <summary>
    /// Darf diese Datei im eigenen Ordner weg? Nur, was genau so heißt wie eine unserer Dateien: seit über einem Tag liegen gebliebene Neben- und
    /// Prüfdateien und Sätze von Körpern, die es nicht mehr gibt. Sätze mit altem Schlüssel überschreibt das nächste Rechnen.
    /// </summary>
    public static bool Veraltet(string name, ICollection<string> koerper, TimeSpan alter) =>
        Regex.Match(name, @"\A(?:([a-z]_[mw][0-9]+)_g[0-8](?:_barett)?|pruefung_[0-9]+_[0-9]+)\.bin(\.[0-9]+_[0-9]+\.tmp)?\z") is { Success: true } m
        && (m.Groups[2].Success || !m.Groups[1].Success ? alter > Liegezeit : !koerper.Contains(m.Groups[1].Value));

    /// <summary>
    /// Prüfsumme einer Quelldatei in Stücken; <paramref name="lesen"/> liefert höchstens so viele Bytes wie verlangt. Null, wenn das Lesen vor dem Ende
    /// nichts mehr liefert: Dann gibt es keinen Schlüssel, und der Satz entsteht ohne Ablage.
    /// </summary>
    internal static IEnumerable<string> Quellsumme(long laenge, Func<int, byte[]> lesen, Ergebnis<string?> aus)
    {
        using var summe = IncrementalHash.CreateHash(HashAlgorithmName.MD5);
        for (var offen = laenge; offen > 0;)
        {
            var teil = lesen((int)Math.Min(Stueck, offen));
            if (teil.Length == 0) yield break;
            summe.AppendData(teil);
            offen -= teil.Length;
            yield return "Schlüssel";
        }
        aus.Wert = Convert.ToHexString(summe.GetHashAndReset());
    }

    internal static byte[] Kopf(string schluessel, byte[][] bloecke)
    {
        if (schluessel.Length != SchluesselLaenge || bloecke.Length != Zahl) throw new ArgumentException("Schlüssel oder Blockzahl passt nicht");
        var kopf = new byte[KopfLaenge];
        BitConverter.TryWriteBytes(kopf, Kennung);
        BitConverter.TryWriteBytes(kopf.AsSpan(4), Fassung);
        Encoding.ASCII.GetBytes(schluessel, kopf.AsSpan(8));
        for (var i = 0; i < Zahl; i++) BitConverter.TryWriteBytes(kopf.AsSpan(8 + SchluesselLaenge + 4 * i), bloecke[i].Length);
        return kopf;
    }

    /// <summary>Prüft den Kopf gegen Schlüssel und Dateilänge, ehe etwas angelegt wird. Nennt den Grund, wenn die Datei nicht gilt.</summary>
    internal static string? KopfPruefen(byte[] kopf, string schluessel, long dateilaenge, out int[] laengen)
    {
        laengen = [];
        if (kopf.Length != KopfLaenge || BitConverter.ToUInt32(kopf) != Kennung) return "fremde Datei";
        if (BitConverter.ToInt32(kopf, 4) != Fassung) return "andere Fassung";
        if (Encoding.ASCII.GetString(kopf, 8, SchluesselLaenge) != schluessel) return "anderer Schlüssel";
        var gelesen = Enumerable.Range(0, Zahl).Select(i => BitConverter.ToInt32(kopf, 8 + SchluesselLaenge + 4 * i)).ToArray();
        if (dateilaenge > Hoechstlaenge) return "zu groß";
        if (gelesen.Any(n => n < 0) || gelesen[Masse] != MasseLaenge || KopfLaenge + gelesen.Sum(n => (long)n) + EndeLaenge != dateilaenge) return "falsche Länge";
        laengen = gelesen;
        return null;
    }

    /// <summary>Block „Masse“: Ecken, Zahl der Indizes, Gangbilder, Texturschichten und Dauer des Gangs.</summary>
    public static byte[] MasseSchreiben(int ecken, int indizes, int bilder, int schichten, double dauer) =>
        [.. BitConverter.GetBytes(ecken), .. BitConverter.GetBytes(indizes), .. BitConverter.GetBytes(bilder), .. BitConverter.GetBytes(schichten), .. BitConverter.GetBytes(dauer)];

    /// <summary>Liest die Maße; null, wenn sie nicht zu den Längen der anderen Blöcke passen.</summary>
    public static (int Ecken, int Indizes, int Bilder, int Schichten, double Dauer)? MasseLesen(byte[][] b) =>
        b.Length == Zahl ? MassePruefen(b[Masse], b.Select(block => block.Length).ToArray()) : null;

    /// <summary>Dasselbe nur aus den Längen, ehe die großen Blöcke angelegt sind.</summary>
    internal static (int Ecken, int Indizes, int Bilder, int Schichten, double Dauer)? MassePruefen(byte[] masse, int[] laengen)
    {
        if (masse.Length != MasseLaenge) return null;
        var (ecken, indizes, bilder, schichten, dauer) = (BitConverter.ToInt32(masse), BitConverter.ToInt32(masse, 4), BitConverter.ToInt32(masse, 8), BitConverter.ToInt32(masse, 12), BitConverter.ToDouble(masse, 16));
        if (ecken <= 0 || indizes <= 0 || indizes % 3 != 0 || bilder <= 0 || schichten < 0 || !(dauer > 0) || double.IsInfinity(dauer)) return null;
        bool Passt(int block, long je, long zahl) => laengen[block] == je * zahl;
        return Passt(Punkte, 12, ecken) && Passt(Normalen, 12, ecken) && Passt(Uv, 8, ecken) && Passt(Schnitt, 8, ecken) && Passt(Kennungen, 16, ecken) && Passt(Wege, 16, ecken)
            && Passt(Index, 4, indizes) && Passt(Grund, 12L * Rockpunkte, bilder) && Passt(Kopfposen, 48, bilder + 1L) && Passt(Schichten, 20, schichten)
            && Passt(Lage, 8L * ecken, bilder + 1L) && Passt(Richtung, 4L * ecken, bilder + 1L)
            && laengen[Arm] % 4 == 0 && laengen[Arm] <= 4L * ecken && Passt(Armlage, 2L * laengen[Arm], bilder + 1L) && Passt(Armrichtung, laengen[Arm], bilder + 1L) ? (ecken, indizes, bilder, schichten, dauer) : null;
    }

    /// <summary>Ein Satz aus Füllbytes mit stimmigen Längen, nur zum Prüfen.</summary>
    internal static byte[][] Probesatz(int ecken, int indizes, int bilder, byte fuellung = 1)
    {
        var laengen = new[] { 0, 12 * ecken, 12 * ecken, 8 * ecken, 8 * ecken, 16 * ecken, 16 * ecken, 4 * indizes, 12 * Rockpunkte * bilder, 48 * (bilder + 1), 20, 8 * ecken * (bilder + 1), 4 * ecken * (bilder + 1), 4 * (ecken / 10), 8 * (ecken / 10) * (bilder + 1), 4 * (ecken / 10) * (bilder + 1) };
        var b = laengen.Select(n => Enumerable.Range(0, n).Select(k => (byte)(k * 7 + fuellung)).ToArray()).ToArray();
        b[Masse] = MasseSchreiben(ecken, indizes, bilder, 1, 1.0667);
        return b;
    }

    /// <summary>Treffer, Fehlschlag, geänderter Schlüssel, abgeschnittene, verfälschte und fremde Datei. Gibt die Fehler zurück; <paramref name="pfad"/> ist eine eigene Testdatei.</summary>
    public static List<string> Selbsttest(string pfad)
    {
        var fehler = new List<string>();
        var (eins, zwei) = (Schluessel(["a", "b"]), Schluessel(["ab", ""]));
        // Größer als ein Stück, damit Lesen und Schreiben über mehrere Schritte gehen
        var bloecke = Probesatz(4001, 300, 20);
        byte[][]? Lesen(string schluessel)
        {
            using var leser = new KleiderAblageLeser(pfad, schluessel);
            while (leser.Schritt()) { }
            return leser.Bloecke;
        }
        void Schreiben()
        {
            using var schreiber = new KleiderAblageSchreiber(pfad, eins, bloecke);
            while (schreiber.Schritt()) { }
            if (schreiber.Fehler is { } grund) fehler.Add("Schreiben: " + grund);
        }
        bool Gleich(byte[][]? b) => b is not null && b.Zip(bloecke).All(p => p.First.AsSpan().SequenceEqual(p.Second));
        File.Delete(pfad);
        if (eins == zwei) fehler.Add("verschiedene Teile, gleicher Schlüssel");
        if (Lesen(eins) is not null) fehler.Add("ohne Datei kein Fehlschlag");
        Schreiben();
        if (!Gleich(Lesen(eins))) fehler.Add("Treffer liefert andere Daten");
        if (Directory.GetFiles(Path.GetDirectoryName(pfad)!, Path.GetFileName(pfad) + ".*.tmp").Length > 0) fehler.Add("die Nebendatei blieb liegen");
        if (Lesen(zwei) is not null) fehler.Add("geänderter Schlüssel trifft");
        var roh = File.ReadAllBytes(pfad);
        void Kaputt(string was, byte[] inhalt)
        {
            File.WriteAllBytes(pfad, inhalt);
            if (Lesen(eins) is not null) fehler.Add(was + " trifft");
        }
        byte[] Mit(int stelle) { var b = (byte[])roh.Clone(); b[stelle] ^= 0x40; return b; }
        Kaputt("abgeschnittene Datei", roh[..(roh.Length / 2)]);
        Kaputt("fast vollständige Datei", roh[..^1]);
        Kaputt("leere Datei", []);
        Kaputt("falsche Kennung", Mit(0));
        Kaputt("andere Fassung", Mit(4));
        Kaputt("verfälschte Länge", Mit(8 + SchluesselLaenge + 7));
        Kaputt("ein verändertes Byte", Mit(roh.Length / 2));
        Kaputt("falsche Endmarke", Mit(roh.Length - 1));
        Kaputt("fremde Datei", Encoding.UTF8.GetBytes("keine Kleidung"));
        Schreiben();
        if (!Gleich(Lesen(eins))) fehler.Add("eine kaputte Datei wird nicht ersetzt");
        File.Delete(pfad);
        return fehler;
    }
}

/// <summary>Liest eine abgelegte Datei Stück für Stück. Nach dem letzten Schritt stehen die Blöcke bereit, oder <see cref="Grund"/> sagt, warum nicht.</summary>
public sealed class KleiderAblageLeser(string pfad, string schluessel) : IDisposable
{
    private FileStream? _datei;
    private readonly IncrementalHash _summe = IncrementalHash.CreateHash(HashAlgorithmName.MD5);
    private byte[][] _ziel = [];
    private int[] _laengen = [];
    private int _block, _stelle;

    public byte[][]? Bloecke { get; private set; }
    public string? Grund { get; private set; }

    /// <summary>Ein Stück weiter; false, wenn nichts mehr zu tun ist.</summary>
    public bool Schritt()
    {
        if (Bloecke is not null || Grund is not null) return false;
        try { Grund = Weiter(); }
        catch (Exception fehler) when (fehler is IOException or UnauthorizedAccessException) { Grund = $"{fehler.GetType().Name}: {fehler.Message}"; }
        if (Bloecke is null && Grund is null) return true;
        Dispose();
        return false;
    }

    private string? Weiter()
    {
        if (_datei is null)
        {
            if (!File.Exists(pfad)) return "keine Datei";
            _datei = new FileStream(pfad, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete, 1);
            var kopf = new byte[KleiderAblage.KopfLaenge];
            if (_datei.ReadAtLeast(kopf, kopf.Length, false) < kopf.Length) return "falsche Länge";
            if (KleiderAblage.KopfPruefen(kopf, schluessel, _datei.Length, out _laengen) is { } grund) return grund;
            _summe.AppendData(kopf);
            _ziel = new byte[_laengen.Length][];
            return null;
        }
        // Kleine Blöcke zusammen, große in Stücken
        for (var rest = KleiderAblage.Stueck; rest > 0 && _block < _ziel.Length;)
        {
            var ziel = _ziel[_block] ??= GC.AllocateUninitializedArray<byte>(_laengen[_block]);
            var teil = ziel.AsSpan(_stelle, Math.Min(rest, ziel.Length - _stelle));
            _datei.ReadExactly(teil);
            _summe.AppendData(teil);
            (_stelle, rest) = (_stelle + teil.Length, rest - teil.Length);
            if (_stelle < ziel.Length) continue;
            if (_block == KleiderAblage.Masse && KleiderAblage.MassePruefen(ziel, _laengen) is null) return "Maße passen nicht";
            (_block, _stelle) = (_block + 1, 0);
        }
        if (_block < _ziel.Length) return null;
        var ende = new byte[KleiderAblage.EndeLaenge];
        _datei.ReadExactly(ende);
        if (!_summe.GetHashAndReset().AsSpan().SequenceEqual(ende.AsSpan(0, 16)) || BitConverter.ToUInt32(ende, 16) != KleiderAblage.Kennung) return "falsche Prüfsumme";
        Bloecke = _ziel;
        return null;
    }

    public void Dispose()
    {
        _datei?.Dispose();
        _datei = null;
        _summe.Dispose();
    }
}

/// <summary>Schreibt eine Datei Stück für Stück in eine eigene Nebendatei (.tmp) und schiebt sie am Ende in einem Zug an ihren Platz. Schreiben zwei Spiele denselben Satz, gilt der letzte, beide sind ganz.</summary>
public sealed class KleiderAblageSchreiber(string pfad, string schluessel, byte[][] bloecke) : IDisposable
{
    private readonly string _neben = $"{pfad}.{KleiderAblage.Eigenname()}.tmp";
    private readonly IncrementalHash _summe = IncrementalHash.CreateHash(HashAlgorithmName.MD5);
    private FileStream? _datei;
    private int _block, _stelle;
    private bool _fertig, _angelegt;

    public string? Fehler { get; private set; }

    /// <summary>Ein Stück weiter; false, wenn nichts mehr zu tun ist. Ein Fehler (volle Platte, Schreibschutz) lässt die alte Datei stehen.</summary>
    public bool Schritt()
    {
        if (_fertig) return false;
        try { _fertig = Weiter(); }
        catch (Exception fehler) when (fehler is IOException or UnauthorizedAccessException)
        {
            Fehler = $"{fehler.GetType().Name}: {fehler.Message}";
            _fertig = true;
        }
        if (_fertig) Dispose();
        return !_fertig;
    }

    private bool Weiter()
    {
        if (_datei is null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(pfad)!);
            _datei = new FileStream(_neben, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1);
            _angelegt = true;
            Dazu(KleiderAblage.Kopf(schluessel, bloecke));
            return false;
        }
        for (var rest = KleiderAblage.Stueck; rest > 0 && _block < bloecke.Length;)
        {
            var teil = bloecke[_block].AsSpan(_stelle, Math.Min(rest, bloecke[_block].Length - _stelle));
            Dazu(teil);
            (_stelle, rest) = (_stelle + teil.Length, rest - teil.Length);
            if (_stelle == bloecke[_block].Length) (_block, _stelle) = (_block + 1, 0);
        }
        if (_block < bloecke.Length) return false;
        _datei.Write(_summe.GetHashAndReset());
        _datei.Write(BitConverter.GetBytes(KleiderAblage.Kennung));
        _datei.Dispose();
        _datei = null;
        File.Move(_neben, pfad, true);
        _angelegt = false;
        return true;
    }

    private void Dazu(ReadOnlySpan<byte> daten)
    {
        _summe.AppendData(daten);
        _datei!.Write(daten);
    }

    /// <summary>Bricht ab, falls noch nicht fertig. Die eigene Nebendatei verschwindet, die alte Datei bleibt.</summary>
    public void Dispose()
    {
        _summe.Dispose();
        _datei?.Dispose();
        _datei = null;
        if (!_angelegt) return;
        _angelegt = false;
        try { File.Delete(_neben); }
        catch (Exception fehler) when (fehler is IOException or UnauthorizedAccessException) { /* räumt ein späterer Start auf */ }
    }
}
