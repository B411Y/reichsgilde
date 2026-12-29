namespace Reichsgilde.Core.Tests;

/// <summary>Stadtkleidung auf der Platte und in Schritten (KleiderAblage.cs, Kleidungsregel.cs, Schrittfolge.cs). Die Rechnung selbst prüft das Spiel mit <c>--einkleiden=pruefen-alle</c>.</summary>
public static class KleiderAblageTests
{
    private static string Ordner() => Directory.CreateTempSubdirectory("kleider_ablage_").FullName;

    private static void ImOrdner(Action<string> lauf)
    {
        var ordner = Ordner();
        try { lauf(ordner); }
        finally { Directory.Delete(ordner, true); }
    }

    private static byte[][] Satz(int ecken, int indizes, int bilder, byte fuellung = 1) => KleiderAblage.Probesatz(ecken, indizes, bilder, fuellung);

    private static string[] Nebendateien(string ordner) => Directory.GetFiles(ordner, "*.tmp");

    private static byte[][]? Lesen(string pfad, string schluessel)
    {
        using var leser = new KleiderAblageLeser(pfad, schluessel);
        while (leser.Schritt()) { }
        return leser.Bloecke;
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Kleiderablage: Treffer, Fehlschlag, geänderter Schlüssel, kaputte und abgeschnittene Datei", () => ImOrdner(ordner =>
        {
            var fehler = KleiderAblage.Selbsttest(Path.Combine(ordner, "selbsttest.bin"));
            Pruefe.Wahr(fehler.Count == 0, string.Join("; ", fehler));
        }));

        yield return ("Kleiderablage: jeder Schritt bleibt klein, auch bei großen Sätzen", () => ImOrdner(ordner =>
        {
            var (pfad, schluessel, satz) = (Path.Combine(ordner, "m_m1_g0.bin"), KleiderAblage.Schluessel(["x"]), Satz(8000, 30000, 38));
            var mindestens = satz.Sum(b => (long)b.Length) / KleiderAblage.Stueck;
            int schreiben = 0, lesen = 0;
            using (var schreiber = new KleiderAblageSchreiber(pfad, schluessel, satz)) while (schreiber.Schritt()) schreiben++;
            using (var leser = new KleiderAblageLeser(pfad, schluessel)) while (leser.Schritt()) lesen++;
            Pruefe.Wahr(schreiben >= mindestens && lesen >= mindestens, $"{schreiben} und {lesen} Schritte, erwartet mindestens {mindestens}");
        }));

        yield return ("Kleiderablage: abgebrochenes Schreiben lässt die alte Datei stehen und nichts Halbes zurück", () => ImOrdner(ordner =>
        {
            var (pfad, schluessel) = (Path.Combine(ordner, "m_m1_g0.bin"), KleiderAblage.Schluessel(["x"]));
            using (var schreiber = new KleiderAblageSchreiber(pfad, schluessel, Satz(4000, 300, 30, 1))) while (schreiber.Schritt()) { }
            using (var abbruch = new KleiderAblageSchreiber(pfad, schluessel, Satz(4000, 300, 30, 2)))
                for (var i = 0; i < 3; i++) Pruefe.Wahr(abbruch.Schritt(), "noch nicht fertig");
            Pruefe.Gleich(0, Nebendateien(ordner).Length, "die Nebendatei ist weg");
            Pruefe.Gleich(1, (int)(Lesen(pfad, schluessel)?[KleiderAblage.Punkte][0] ?? 0), "die alte Datei gilt weiter");

            // Absturz mitten im Schreiben: Die Nebendatei bleibt liegen, gelesen wird sie nie
            var neu = Path.Combine(ordner, "m_m1_g1.bin");
            File.WriteAllBytes(neu + ".7_1.tmp", File.ReadAllBytes(pfad)[..5000]);
            Pruefe.Wahr(Lesen(neu, schluessel) is null, "eine Nebendatei zählt nicht als Satz");
        }));

        yield return ("Kleiderablage: zwei Spiele schreiben denselben Satz, jedes in seine eigene Nebendatei", () => ImOrdner(ordner =>
        {
            var (pfad, schluessel) = (Path.Combine(ordner, "m_m1_g0.bin"), KleiderAblage.Schluessel(["x"]));
            var (eins, zwei) = (Satz(4000, 300, 30, 1), Satz(4000, 300, 30, 2));
            var a = new KleiderAblageSchreiber(pfad, schluessel, eins);
            using var b = new KleiderAblageSchreiber(pfad, schluessel, zwei);
            for (var i = 0; i < 3; i++) Pruefe.Wahr(a.Schritt() && b.Schritt(), "beide mitten im Schreiben");
            Pruefe.Gleich(2, Nebendateien(ordner).Length, "zwei Nebendateien");
            a.Dispose();
            Pruefe.Gleich(1, Nebendateien(ordner).Length, "der Abbruch räumt nur die eigene weg");
            using var c = new KleiderAblageSchreiber(pfad, schluessel, eins);
            while (b.Schritt() | c.Schritt()) { }
            Pruefe.Wahr(b.Fehler is null && c.Fehler is null, "beide kommen durch");
            var gelesen = Lesen(pfad, schluessel);
            Pruefe.Wahr(gelesen is not null && new[] { eins, zwei }.Any(satz => satz.Zip(gelesen).All(p => p.First.SequenceEqual(p.Second))), "es gilt ein ganzer Satz, kein gemischter");
            Pruefe.Gleich(0, Nebendateien(ordner).Length, "nichts bleibt liegen");
        }));

        yield return ("Kleiderablage: scheitert das Umbenennen, wird der Satz verworfen und gemeldet", () => ImOrdner(ordner =>
        {
            var pfad = Path.Combine(ordner, "m_m1_g0.bin");
            Directory.CreateDirectory(pfad); // ein Ordner unter dem Namen lässt sich nicht ersetzen
            using var schreiber = new KleiderAblageSchreiber(pfad, KleiderAblage.Schluessel(["x"]), Satz(100, 30, 3));
            while (schreiber.Schritt()) { }
            Pruefe.Wahr(schreiber.Fehler is not null && Nebendateien(ordner).Length == 0, "Fehler gemeldet, Nebendatei weg");
        }));

        yield return ("Kleiderablage: Maße und Größe werden vor dem Anlegen der großen Blöcke geprüft", () => ImOrdner(ordner =>
        {
            var (pfad, schluessel) = (Path.Combine(ordner, "m_m1_g0.bin"), KleiderAblage.Schluessel(["x"]));
            var satz = Satz(400, 300, 5);
            satz[KleiderAblage.Masse] = KleiderAblage.MasseSchreiben(401, 300, 5, 1, 1);
            using (var schreiber = new KleiderAblageSchreiber(pfad, schluessel, satz)) while (schreiber.Schritt()) { }
            using var leser = new KleiderAblageLeser(pfad, schluessel);
            while (leser.Schritt()) { }
            Pruefe.Gleich("Maße passen nicht", leser.Grund ?? "", "stimmige Datei mit falschen Maßen");
            var riesig = KleiderAblage.Kopf(schluessel, satz);
            Pruefe.Gleich("zu groß", KleiderAblage.KopfPruefen(riesig, schluessel, KleiderAblage.Hoechstlaenge + 1L, out _) ?? "", "über der Grenze");
        }));

        yield return ("Kleiderablage: geänderte Quelle gibt einen anderen Schlüssel, eine nicht ganz lesbare gar keinen", () =>
        {
            string? Summe(byte[] quelle, int lesbar)
            {
                var (stelle, aus) = (0, new Ergebnis<string?>());
                KleiderAblage.Quellsumme(quelle.Length, n =>
                {
                    var teil = quelle[stelle..Math.Min(stelle + n, lesbar)];
                    stelle += teil.Length;
                    return teil;
                }, aus).Durchlaufen();
                return aus.Wert;
            }
            var alt = Enumerable.Range(0, 2 * KleiderAblage.Stueck + 5).Select(i => (byte)i).ToArray();
            var neu = (byte[])alt.Clone();
            neu[^1] ^= 1;
            Pruefe.Wahr(Summe(alt, alt.Length) is { } a && a == Summe(alt, alt.Length) && Summe(neu, neu.Length) is { } n2 && KleiderAblage.Schluessel([a]) != KleiderAblage.Schluessel([n2]), "gleich lang, ein Byte anders");
            Pruefe.Wahr(Summe(alt, KleiderAblage.Stueck + 1) is null && Summe(alt, 0) is null, "das Lesen endet vorzeitig: kein Schlüssel und keine Endlosschleife");
        });

        yield return ("Kleiderablage: Maße müssen zu den Blöcken passen", () =>
        {
            var masse = KleiderAblage.MasseLesen(Satz(10, 30, 3));
            Pruefe.Wahr(masse is (10, 30, 3, 1, 1.0667), "passender Satz");
            foreach (var block in Enumerable.Range(0, KleiderAblage.Zahl))
            {
                var kaputt = Satz(10, 30, 3);
                kaputt[block] = kaputt[block][..^1];
                Pruefe.Wahr(KleiderAblage.MasseLesen(kaputt) is null, $"Block {block} zu kurz");
            }
            var kurz = Satz(10, 30, 3);
            kurz[KleiderAblage.Grund] = new byte[12 * (KleiderAblage.Rockpunkte - 1) * 3];
            Pruefe.Wahr(KleiderAblage.MasseLesen(kurz) is null, "je Bild ein Rockpunkt zu wenig");
            Pruefe.Wahr(UmzugKameraTests.Skript("KleiderFeder.cs").Contains("Bahnen = 8, Reihen = 4;", StringComparison.Ordinal) && KleiderAblage.Rockpunkte == 32, "so viele Punkte wie KleiderFeder.Anzahl");
            var leer = Satz(10, 30, 3);
            leer[KleiderAblage.Masse] = KleiderAblage.MasseSchreiben(0, 30, 3, 1, 1);
            Pruefe.Wahr(KleiderAblage.MasseLesen(leer) is null, "keine Ecken");
        });

        yield return ("Kleiderablage: der Schlüssel unterscheidet jeden Teil, aufgeräumt wird nur Eigenes", () =>
        {
            Pruefe.Gleich(KleiderAblage.Schluessel(["a", "b"]), KleiderAblage.Schluessel(["a", "b"]), "gleich bleibt gleich");
            Pruefe.Wahr(new[] { new[] { "a", "b" }, ["b", "a"], ["ab"], ["a", "b", ""], ["a", "c"] }.Select(t => KleiderAblage.Schluessel(t)).Distinct().Count() == 5, "alle verschieden");

            string[] koerper = ["m_m1", "z_w1"];
            var (jung, alt) = (TimeSpan.FromHours(1), TimeSpan.FromDays(2));
            Pruefe.Wahr(KleiderAblage.Veraltet("x_m1_g0.bin", koerper, jung), "Körper gibt es nicht mehr");
            foreach (var neben in new[] { "z_w1_g8.bin.12_3.tmp", "m_m1_g0_barett.bin.12_3.tmp", "pruefung_12_3.bin", "pruefung_12_3.bin.12_4.tmp" })
                Pruefe.Wahr(KleiderAblage.Veraltet(neben, koerper, alt) && !KleiderAblage.Veraltet(neben, koerper, jung), neben + ": nur, wenn sie lange liegt");
            foreach (var bleibt in new[] { "m_m1_g0.bin", KleiderAblage.Dateiname("m_m1", 8, true), "m_m1_g9.bin.1_1.tmp", "x_m1_g0.bin.bak", "a x_m1_g0.bin", "notizen.txt", "x_m1_g0.bin\n" })
                Pruefe.Wahr(!KleiderAblage.Veraltet(bleibt, koerper, alt), bleibt);
        });

        yield return ("Stadtkleidung: Körper vor Kleidung vor Platte, hinter dem Ladebild wird nichts abgelegt", () =>
        {
            Pruefe.Gleich(Nachbackarbeit.Koerper, Kleidungsregel.Naechste(true, true, 3, false), "Körper zuerst");
            Pruefe.Gleich(Nachbackarbeit.Kleidung, Kleidungsregel.Naechste(false, true, 3, false), "dann Kleidung");
            Pruefe.Gleich(Nachbackarbeit.Ablegen, Kleidungsregel.Naechste(false, false, 1, false), "zuletzt die Platte");
            Pruefe.Gleich(Nachbackarbeit.Nichts, Kleidungsregel.Naechste(false, false, 1, true), "nicht hinter dem Ladebild");
            Pruefe.Gleich(Nachbackarbeit.Ablegen, Kleidungsregel.Naechste(true, true, Kleidungsregel.WartendHoechstens, false), "ab vier wartenden erst schreiben");
            Pruefe.Gleich(Nachbackarbeit.Koerper, Kleidungsregel.Naechste(true, true, 9, true), "hinter dem Ladebild auch dann nicht");
            Pruefe.Gleich(Nachbackarbeit.Nichts, Kleidungsregel.Naechste(false, false, 0, false), "nichts offen");
        });

        yield return ("Stadtkleidung: Nahkörper nur mit fertigem Satz und solange die Figur ihn trägt", () =>
        {
            Pruefe.Wahr(Kleidungsregel.DarfNah(true, true, true), "Kleidung fertig");
            Pruefe.Wahr(!Kleidungsregel.DarfNah(true, true, false), "Kleidung fehlt noch");
            Pruefe.Wahr(!Kleidungsregel.DarfNah(true, false, true) && !Kleidungsregel.DarfNah(true, false, false), "inzwischen bei der Arbeit: der Wunsch verfällt");
            Pruefe.Wahr(Kleidungsregel.DarfNah(false, false, false), "Art ohne Stadtkleidung");
            var zuteilen = UmzugKameraTests.Methode(UmzugKameraTests.Skript("Stadtansicht.Einkleiden.cs"), "private void NahkoerperZuteilen(");
            Pruefe.Wahr(zuteilen.IndexOf("KleidungBereit(f)", StringComparison.Ordinal) is > 0 and var regel && regel < zuteilen.IndexOf("NahkoerperBauen(", StringComparison.Ordinal), "die Regel gilt vor dem Bau");
        });

        yield return ("Stadtkleidung: ein gescheiterter Satz bekommt genau einen zweiten Versuch", () =>
        {
            var fehl = new Fehlversuche<string>();
            Pruefe.Wahr(!fehl.Schon("a") && !fehl.Aufgegeben("a"), "noch nichts gescheitert");
            Pruefe.Wahr(fehl.Nochmal("a") && fehl.Schon("a") && !fehl.Aufgegeben("a"), "erster Fehler: noch einmal");
            Pruefe.Wahr(!fehl.Nochmal("a") && fehl.Aufgegeben("a") && !fehl.Nochmal("a"), "zweiter Fehler: Schluss, für immer");
            fehl.Aufgeben("b");
            Pruefe.Wahr(fehl.Aufgegeben("b") && !fehl.Aufgegeben("c"), "jeder Satz für sich");
        });

        yield return ("Stadtkleidung: die Rechenzeit hinter dem Ladebild endet an der gemeinsamen Grenze", () =>
        {
            const ulong grenze = Koerperwarteregel.Hoechstens;
            Pruefe.Wahr(Koerperwarteregel.Scheibe(50, 0) == 50 && Koerperwarteregel.Scheibe(50, grenze - 20) == 20, "gekürzt auf den Rest");
            Pruefe.Wahr(Koerperwarteregel.Scheibe(50, grenze) == 0 && Koerperwarteregel.Scheibe(50, grenze + 300) == 0, "darüber nichts mehr");
        });

        yield return ("Stadtkleidung: Wer schon wartet, geht vor, und kein Satz steht doppelt an", () =>
        {
            var reihe = new Kleidungsreihe<string>();
            foreach (var s in new[] { "a", "b", "c", "a" }) reihe.Anfordern(s, false);
            reihe.Anfordern("c", true);
            reihe.Anfordern("d", true);
            reihe.Anfordern("c", false);
            Pruefe.Wahr(reihe.Entfernen("b") && !reihe.Entfernen("b"), "herausnehmen");
            reihe.Vorziehen("d"); // steht am nächsten
            reihe.Vorziehen("b"); // steht nicht an, etwa weil er gerade entsteht
            var folge = new List<string>();
            while (reihe.Naechster(out var s)) folge.Add(s);
            Pruefe.Gleich("d c a", string.Join(' ', folge), "Reihenfolge");
        });

        yield return ("Stadtkleidung: Sofortbedarf während einer Teilrechnung gibt dasselbe Stück, nie ein halbes", () =>
        {
            var vorrat = new Einmalvorrat<string, int[]>();
            IEnumerable<string> Bauen(Ergebnis<int[]> aus)
            {
                if (!vorrat.Da("m_m1", out var fertig))
                {
                    var neu = new int[4];
                    for (var i = 0; i < neu.Length; i++) { neu[i] = i * i; yield return "Teil"; }
                    fertig = vorrat.Ablegen("m_m1", neu);
                }
                aus.Wert = fertig;
            }
            var (langsam, sofort, spaeter) = (new Ergebnis<int[]>(), new Ergebnis<int[]>(), new Ergebnis<int[]>());
            using (var abgebrochen = Bauen(langsam).GetEnumerator()) { abgebrochen.MoveNext(); abgebrochen.MoveNext(); }
            Pruefe.Wahr(langsam.Wert is null && !vorrat.Da("m_m1", out _), "abgebrochen: nichts im Vorrat");
            using var lauf = Bauen(langsam).GetEnumerator();
            lauf.MoveNext();
            Bauen(sofort).Durchlaufen();
            Pruefe.Wahr(sofort.Wert.SequenceEqual([0, 1, 4, 9]), "der Sofortbedarf bekommt das ganze Stück");
            while (lauf.MoveNext()) { }
            Bauen(spaeter).Durchlaufen();
            Pruefe.Wahr(ReferenceEquals(langsam.Wert, sofort.Wert) && ReferenceEquals(spaeter.Wert, sofort.Wert), "alle tragen dasselbe Stück");
        });

        yield return ("Stadtkleidung: Hinkende hinken am Skelett, bis ihr Satz fertig ist, und alle Stellen fragen dieselbe Regel (am Quelltext)", () =>
        {
            foreach (var (datei, methode) in new[] { ("Stadtansicht.Figuren.cs", "private static void FigurBewegen("), ("Stadtansicht.Passantenprobe.cs", "private void ProbeVatEintragen(") })
                Pruefe.Wahr(UmzugKameraTests.Methode(UmzugKameraTests.Skript(datei), methode).Contains("HinktAmSkelett(", StringComparison.Ordinal), methode);
            Pruefe.Wahr(UmzugKameraTests.Skript("Stadtansicht.Passanten.cs").Contains("!HinktAmSkelett(modell)", StringComparison.Ordinal), "das Skelett bleibt sichtbar");
        });

        yield return ("Kleiderablage: geänderter Rechencode verlangt einen Blick auf die Fassung", () =>
        {
            // Alles, was am gebackenen Satz rechnet. Kommentare und Leerraum zählen nicht.
            string[] dateien = ["Achselsteuerung.cs", "Fackelarm.cs", "Fackelhaltung.cs", "GugelFeder.cs", "GugelKette.cs", "Handansatz.cs", "Handhaltung.cs", "Hinkgang.cs", "KleiderAchsel.cs", "KleiderDatei.cs", "KleiderFeder.cs", "KleiderGlaettung.cs", "KleiderKopfbindung.cs", "KleiderKragen.cs",
                "KleiderKragenbindung.cs", "KleiderKragenplan.cs", "KleiderNetz.cs", "KleiderStrumpf.cs", "KleiderTraeger.cs", "KleiderVat.cs", "KleiderZubehoer.cs", "PassantenGang.cs", "PassantenGangBau.cs", "PassantenGangBau.Hinken.cs", "Standfuss.cs"];
            var texte = dateien.Select(UmzugKameraTests.Skript).Append(UmzugKameraTests.Methode(UmzugKameraTests.Skript("Stadtansicht.Koerper.cs"), "private static Transform3D[] Standpose("))
                .Append(UmzugKameraTests.Methode(UmzugKameraTests.Skript("Stadtansicht.Einkleiden.cs"), "private IEnumerable<string> GangSchritte("));
            var code = string.Concat(texte.SelectMany(t => t.Split('\n')).Select(z => z.Trim()).Where(z => !z.StartsWith("//", StringComparison.Ordinal)).SelectMany(z => z.Where(c => !char.IsWhiteSpace(c))));
            var summe = Convert.ToHexString(System.Security.Cryptography.MD5.HashData(System.Text.Encoding.UTF8.GetBytes(code)))[..12];
            Pruefe.Gleich("3 575D8F849BEC", $"{KleiderAblage.Fassung} {summe}",
                "Rechencode der Stadtkleidung geändert. Ändert sich das Ergebnis, KleiderAblage.Fassung erhöhen (sonst zeigt das Spiel alte Dateien). Danach hier Fassung und Summe eintragen");
        });

        yield return ("Stadtkleidung: Der Weg in einem Zug läuft dieselben Schritte, Abbruch räumt auf (am Quelltext)", () =>
        {
            void Enthaelt(string datei, string methode, params string[] teile)
            {
                var text = UmzugKameraTests.Methode(UmzugKameraTests.Skript(datei), methode);
                foreach (var teil in teile) Pruefe.Wahr(text.Contains(teil, StringComparison.Ordinal), $"{datei}, {methode}: {teil}");
            }
            Enthaelt("PassantenGangBau.cs", "internal string Einrichten(", "EinrichtenSchritte(sk, spieler, art, gang, name, mass).Durchlaufen();");
            Enthaelt("PassantenGangBau.Hinken.cs", "internal string HinkenEinrichten(", "HinkenSchritte(sk, spieler, art, gang, links, name, mass).Durchlaufen();");
            Enthaelt("KleiderNetz.cs", "internal static ArrayMesh Oberteil(", "OberteilSchritte(rumpf, satz, mass, ruhe, erster, netz).Durchlaufen();");
            Enthaelt("Stadtansicht.Einkleiden.cs", "private IEnumerable<string> KleidungBauen(", "finally", "figur.Modell.QueueFree();");
            Enthaelt("PassantenGangBau.Hinken.cs", "internal static string HinkenMessen(", "HinkenMessenSchritte(sk, clip, art, gang, links, mass, aus).Durchlaufen();");
            Enthaelt("KleiderNetz.cs", "internal static ShaderMaterial Stoff(", "StoffSchritte(satz, mass, zone, stoff, original, schichten).Durchlaufen();");
            // Zwischen den Schritten steht die Figur halb gestellt: Die Achseln dürfen ihr nicht von selbst folgen, das Backen ruft sie je Bild
            Enthaelt("Stadtansicht.Einkleiden.cs", "Backfigur(Koerperdaten art)", "Mitlaufen = false");
            Enthaelt("KleiderTraeger.cs", "internal IEnumerable<string> Backen(", "steuerung.Aktualisieren();");
            Enthaelt("Stadtansicht.Kleiderablage.cs", "IEnumerable<string> KleidungAblegen(", "\"nicht abgelegt\"", "Nicht(fehler);");
            Enthaelt("Stadtansicht.Kleiderablage.cs", "private void KleidungAufgeben(", "_kleidungLaeuft?.Lauf.Dispose();", "auftrag.Lauf.Dispose();");
            Enthaelt("Stadtansicht.cs", "public override void _ExitTree(", "KleidungAufgeben();");
        });
    }
}
