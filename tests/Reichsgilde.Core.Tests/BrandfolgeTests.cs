using Reichsgilde;

static class BrandfolgeTests
{
    static byte[] Paket()
    {
        var ordner = Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, "..", "assets", "texturen", "feuer");
        return File.ReadAllBytes(Path.Combine(ordner, Brandfolge.Datei));
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Hausbrand – gemeinsames gzip, Maße und Schleifennaht", () =>
        {
            var paket = Paket();
            Pruefe.Wahr(paket.Length <= 30_000_000, "Paket zu groß");
            var roh = Brandfolge.Entpacken(paket);
            var folge = Brandfolge.Lesen(roh[..Brandfolge.Kopf], (ulong)roh.Length);
            Pruefe.Wahr(folge.Breite == 96 && folge.Tiefe == 96 && folge.Hoehe == 128, "Volumenmaße");
            Pruefe.Wahr(folge.Bilder == 36 && folge.Fps == 12, "Bildrate und Länge");
            var paar = folge.Bildpaar((folge.Bilder - 0.5) / folge.Fps, 0);
            Pruefe.Wahr(paar == (folge.Bilder - 1, 0, 0.5f), "weich vom letzten zum ersten Bild");
            Pruefe.Wahr(folge.Bildpaar(0, 0.5f).A == folge.Bilder / 2, "Phasenversatz je Herd");
            roh[^1] ^= 1;
            Pruefe.Wahr(!Brandfolge.Passt(roh), "defekter Cache gleicher Länge");
        });
        yield return ("Hausbrand – abgeschnittenes Paket abweisen", () =>
        {
            try { Brandfolge.Entpacken(Paket()[..128]); }
            catch (Exception e) when (e is IOException or InvalidDataException) { return; }
            throw new Exception("Abgeschnittenes Paket akzeptiert");
        });
        yield return ("Hausbrand – Mittel mittelt acht Voxel linear, getrennt je Kanal und Bild", () =>
        {
            var folge = new Brandfolge(4, 2, 4, 2, 12, 1, 1, 1, 1, 1);
            var roh = new byte[Brandfolge.Kopf + 8 * folge.Schicht];
            // Letzter Block des letzten Bilds, eine volle Dichteprobe und acht gleiche Flammenwerte.
            for (int z = 6; z < 8; z++)
                for (int y = 0; y < 2; y++)
                    for (int x = 2; x < 4; x++)
                        roh[Brandfolge.Kopf + z * folge.Schicht + y * 8 + x * 2 + 1] = 77;
            roh[^2] = 255;
            var klein = new byte[4];
            folge.SchichtLesen(roh, 1, 1, true, klein);
            Pruefe.Wahr(klein.SequenceEqual(new byte[] { 0, 0, 90, 77 }), "Wurzelkodierung");
            var voll = new byte[folge.Schicht];
            folge.SchichtLesen(roh, 1, 3, false, voll);
            Pruefe.Wahr(voll.SequenceEqual(roh[^folge.Schicht..]), "Hoch und Ultra unverändert");
        });
        yield return ("Hausbrand – fehlerhafte Dateien vor der Texturanlage abweisen", () =>
        {
            var kopf = Brandfolge.Entpacken(Paket())[..Brandfolge.Kopf];
            const ulong laenge = Brandfolge.Bytes;
            void Ungueltig(byte[] daten, ulong bytes)
            {
                try { Brandfolge.Lesen(daten, bytes); }
                catch (InvalidDataException) { return; }
                throw new Exception("Ungültige Folge akzeptiert");
            }
            Ungueltig(kopf[..63], laenge);
            Ungueltig(kopf, laenge - 1);
            foreach (var index in new[] { 0, 4, 8, 20, 24, 28, 32, 52, 56 })
            {
                var falsch = kopf.ToArray();
                falsch.AsSpan(index, 4).Fill(255);
                Ungueltig(falsch, laenge);
            }
        });
    }
}
