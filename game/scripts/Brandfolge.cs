using System.IO.Compression;
using System.Security.Cryptography;
using System.Buffers.Binary;

namespace Reichsgilde;

/// <summary>Kopf der gebackenen RG8-Folge. Größen und Länge vor dem ersten Texturaufbau prüfen.</summary>
internal readonly record struct Brandfolge(int Breite, int Hoehe, int Tiefe, int Bilder, float Fps,
    float Dichte, float Flamme, float X, float Y, float Z)
{
    internal const string Datei = "hausbrand_F5.f3d.gz";
    internal const string Pruefsumme = "F557C88B730C190565D15D50759653F6BFF331129506A84A674A2D826020F1AD";
    internal const int Bytes = 84934720;

    internal static bool Passt(byte[] roh) =>
        roh.Length == Bytes && Convert.ToHexString(SHA256.HashData(roh)) == Pruefsumme;

    // Normales gzip wie bei den Bärten, kein Godot-spezifischer Container. Feste Obergrenze
    // auch bei fehlerhaftem Kopf. Der Hash schützt zugleich vor einem alten oder unterbrochenen Cache.
    internal static byte[] Entpacken(byte[] paket)
    {
        using var quelle = new MemoryStream(paket, writable: false);
        using var gzip = new GZipStream(quelle, CompressionMode.Decompress);
        var roh = new byte[Bytes];
        gzip.ReadExactly(roh);
        if (gzip.ReadByte() != -1 || !Passt(roh)) throw new InvalidDataException("Brandfolge beschädigt.");
        return roh;
    }

    // Mittel halbiert alle drei Achsen. RG8 speichert die Wurzel, daher im linearen Raum mitteln.
    internal void SchichtLesen(byte[] roh, int bild, int z, bool halb, byte[] ziel)
    {
        int start = Kopf + (bild * Tiefe + z * (halb ? 2 : 1)) * Schicht;
        if (!halb)
        {
            Buffer.BlockCopy(roh, start, ziel, 0, Schicht);
            return;
        }
        int zeile = Breite * 2, ebene = Schicht;
        static int Quadrat(int x) => x * x;
        int Vier(int i) => Quadrat(roh[i]) + Quadrat(roh[i + 2]) + Quadrat(roh[i + zeile]) + Quadrat(roh[i + zeile + 2]);
        int n = 0;
        for (int y = 0; y < Hoehe; y += 2)
            for (int x = 0; x < Breite; x += 2)
                for (int kanal = 0; kanal < 2; kanal++)
                {
                    int i = start + y * zeile + x * 2 + kanal;
                    ziel[n++] = (byte)(MathF.Sqrt((Vier(i) + Vier(i + ebene)) / 8f) + 0.5f);
                }
    }

    internal const int Kopf = 64;
    internal int Schicht => Breite * Hoehe * 2;

    internal static Brandfolge Lesen(byte[] kopf, ulong laenge)
    {
        int Zahl(int i) => BinaryPrimitives.ReadInt32LittleEndian(kopf.AsSpan(i * 4));
        float Wert(int i) => BitConverter.Int32BitsToSingle(Zahl(i));
        if (kopf.Length != Kopf || !kopf.AsSpan(0, 4).SequenceEqual("RGF3"u8) ||
            Zahl(1) != 1 || Zahl(6) != 2 || Zahl(13) != 1 || Zahl(14) != 1)
            throw new InvalidDataException("Erwartet wird eine RGF3-v1-Schleife in RG8 mit Wurzelkodierung.");
        for (int i = 2; i <= 5; i++)
            if (Zahl(i) is < 2 or > 256) throw new InvalidDataException("Ungültige Bildmaße oder Anzahl.");
        for (int i = 7; i <= 12; i++)
            if (!(Wert(i) is > 0 and <= 256)) throw new InvalidDataException("Ungültiger Maßstab oder Bildrate.");
        var folge = new Brandfolge(Zahl(2), Zahl(3), Zahl(4), Zahl(5), Wert(7), Wert(8), Wert(9), Wert(10), Wert(11), Wert(12));
        if (laenge > 100 * 1024 * 1024 || laenge != Kopf + (ulong)folge.Schicht * (ulong)folge.Tiefe * (ulong)folge.Bilder)
            throw new InvalidDataException("Dateigröße passt nicht zur Brandfolge.");
        return folge;
    }

    internal (int A, int B, float Mischung) Bildpaar(double sekunden, float phase)
    {
        double lauf = (sekunden * Fps + phase * Bilder) % Bilder;
        int a = (int)lauf;
        return (a, (a + 1) % Bilder, (float)(lauf - a));
    }
}