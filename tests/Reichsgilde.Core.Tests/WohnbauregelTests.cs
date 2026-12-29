using Reichsgilde;

namespace Reichsgilde.Core.Tests;

/// <summary>Die Wohnhäuser entstehen beim Einzug über viele Bilder (Wohnbauregel.cs). Der Bau selbst braucht Godot, seine Reihenfolge wird am Quelltext geprüft.</summary>
public static class WohnbauregelTests
{
    /// <summary>Baut bis zum Ende und gibt je Bild die gebauten Teile zurück. Die Uhr läuft nur durch die Teile selbst.</summary>
    private static List<List<int>> Bilder(IReadOnlyList<(double Dauer, int Meldung)> teile, double budget, int hoechstens = 10_000)
    {
        var uhr = 0.0;
        var bild = new List<int>();
        IEnumerable<int> Bau()
        {
            for (var i = 0; i < teile.Count; i++)
            {
                uhr += teile[i].Dauer;
                bild.Add(i);
                yield return teile[i].Meldung;
            }
        }
        var bilder = new List<List<int>>();
        using var bau = Bau().GetEnumerator();
        while (bilder.Count < hoechstens)
        {
            uhr = 0;
            bild = new List<int>();
            var offen = Wohnbauregel.Weiter(bau, budget, () => uhr);
            bilder.Add(bild);
            if (!offen) return bilder;
        }
        return bilder;
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Wohnbau: Die Arbeit verteilt sich nach dem Budget auf die Bilder, jeder Teil einmal und in der Reihenfolge", () =>
        {
            var teile = Enumerable.Range(0, 1000).Select(i => (Dauer: 1.0 + i % 7 * 5, Meldung: Wohnbauregel.Getan)).ToList();
            foreach (var budget in new[] { Wohnbauregel.Verdeckt, Wohnbauregel.Sichtbar })
            {
                var bilder = Bilder(teile, budget);
                Pruefe.Wahr(bilder.Count > 10, "viele Bilder statt eines");
                Pruefe.Wahr(bilder.SelectMany(b => b).SequenceEqual(Enumerable.Range(0, teile.Count)), "jeder Teil genau einmal, in der Reihenfolge");
                foreach (var bild in bilder.Where(b => b.Count > 0))
                    Pruefe.Wahr(bild.SkipLast(1).Sum(i => teile[i].Dauer) < budget, "nach dem Budget beginnt kein weiterer Teil");
                foreach (var bild in bilder.SkipLast(1))
                    Pruefe.Wahr(bild.Sum(i => teile[i].Dauer) >= budget, "vorher hört kein Bild auf");
            }
        });

        yield return ("Wohnbau: Ein langer Teil bekommt sein eigenes Bild, es geht immer weiter", () =>
        {
            var bilder = Bilder(new[] { (5000.0, Wohnbauregel.Getan), (5000.0, Wohnbauregel.Getan), (1.0, Wohnbauregel.Getan) }, Wohnbauregel.Verdeckt);
            Pruefe.Wahr(bilder.Select(b => b.Count).SequenceEqual(new[] { 1, 1, 1 }), "je Bild ein Teil: " + string.Join(", ", bilder.Select(b => b.Count)));
            Pruefe.Gleich(3, Bilder(new[] { (1.0, 0), (1.0, 0), (1.0, 0) }, 0).Count(b => b.Count > 0), "auch ohne Budget ein Teil je Bild");
        });

        yield return ("Wohnbau: Wer auf ein Bild aus dem Hintergrund wartet, gibt das Fenster frei", () =>
        {
            var bilder = Bilder(new[] { (1.0, Wohnbauregel.Wartet), (1.0, Wohnbauregel.Wartet), (1.0, Wohnbauregel.Getan), (1.0, Wohnbauregel.Getan) }, Wohnbauregel.Verdeckt);
            Pruefe.Wahr(bilder.Select(b => b.Count).SequenceEqual(new[] { 1, 1, 2 }), "je Warten ein Bild: " + string.Join(", ", bilder.Select(b => b.Count)));
        });

        yield return ("Wohnbau: Abbruch lässt den Rest liegen, ein leerer Bau ist sofort fertig", () =>
        {
            var teile = Enumerable.Repeat((60.0, Wohnbauregel.Getan), 50).ToList();
            Pruefe.Gleich(6, Bilder(teile, Wohnbauregel.Verdeckt, hoechstens: 3).Sum(b => b.Count), "drei Bilder zu je zwei Teilen, danach nichts mehr");
            Pruefe.Gleich(1, Bilder(Array.Empty<(double, int)>(), Wohnbauregel.Verdeckt).Count, "nichts zu bauen");
        });

        yield return ("Wohnbau: Der Ladebildschirm wartet auf einen begonnenen Bau beliebig lange, auf einen ausbleibenden nur bis zur Grenze", () =>
        {
            Pruefe.Wahr(Wohnbauregel.Warten(steht: false, imBau: true, vergeben: true, sekunden: 600, grenze: 25), "langsamer Rechner: nie mit halber Stadt weiter");
            Pruefe.Wahr(!Wohnbauregel.Warten(steht: true, imBau: false, vergeben: true, sekunden: 0, grenze: 25), "alles steht");
            Pruefe.Wahr(Wohnbauregel.Warten(steht: false, imBau: false, vergeben: true, sekunden: 1, grenze: 25), "der Bau beginnt im nächsten Bild");
            Pruefe.Wahr(!Wohnbauregel.Warten(steht: false, imBau: false, vergeben: true, sekunden: 25, grenze: 25), "er beginnt nicht: weiter ohne Häuser");
            Pruefe.Wahr(!Wohnbauregel.Warten(steht: false, imBau: false, vergeben: false, sekunden: 0, grenze: 25), "der Kern hat keine Häuser vergeben");
        });

        yield return ("Wohnbau: Die Häuser gelten erst am Ende als gebaut, Änderungen des Kerns warten so lange", () =>
        {
            var viertel = UmzugKameraTests.Skript("Stadtansicht.Wohnviertel.cs");
            var weiter = UmzugKameraTests.Methode(viertel, "private bool WohnhaeuserWeiter(");
            Pruefe.Wahr(weiter.Contains("finally") && weiter.Contains("if (!offen) (_wohnbau, _wohnhaeuserGebaut) = (null, true);"), "fertig oder gescheitert, nie dazwischen");
            var bauen = UmzugKameraTests.Methode(viertel, "private IEnumerable<int> WohnhaeuserBauen(");
            Pruefe.Wahr(!bauen.Contains("_wohnhaeuserGebaut"), "der Bau meldet sich nicht schon am Anfang fertig");
            var zeilen = UmzugKameraTests.Methode(UmzugKameraTests.Skript("Stadtansicht.Zeilenstadt.cs"), "private void ZeilenStadtPruefen(");
            Pruefe.Wahr(zeilen.Contains("if (_zeilenNeu && !WohnhaeuserImBau)"), "neu geplant wird erst nach dem ersten Bau");
            var aufgeben = UmzugKameraTests.Methode(UmzugKameraTests.Skript("Stadtansicht.Bauauftrag.cs"), "private void BauauftraegeAufgeben(");
            Pruefe.Wahr(aufgeben.Contains("_wohnbau = null;"), "wer die Stadt verlässt, bricht den Bau ab");
        });

        yield return ("Wohnbau: Wer beendet, wartet nur den laufenden Teil ab, auf Arbeit im Hintergrund aber weiter", () =>
        {
            Pruefe.Wahr(Wohnbauregel.Aufgeben(wirdBeendet: true, haeuserOffen: true), "mitten im Bau");
            Pruefe.Wahr(!Wohnbauregel.Aufgeben(wirdBeendet: true, haeuserOffen: false) && !Wohnbauregel.Aufgeben(wirdBeendet: false, haeuserOffen: true), "sonst nicht");
            // Wie Fenster.Beenden.cs: „laden“ ist Aufbau oder Ladebild (bis zum Aufgeben) oder Arbeit im Hintergrund
            (double Ende, int Teile) Beenden(double wunsch, double hintergrundBis, double nachbackenBis)
            {
                var (uhr, teile) = (0.0, 0);
                for (var aufbau = true; ; uhr += 0.1)
                {
                    var will = uhr >= wunsch;
                    if (aufbau && Wohnbauregel.Aufgeben(will, haeuserOffen: teile < 1000)) aufbau = false;
                    if (aufbau) teile++;
                    if (will && Beendenregel.Jetzt(uhr - wunsch, aufbau || uhr < hintergrundBis, uhr < nachbackenBis, beimLaden: true)) return (uhr - wunsch, teile);
                }
            }
            var sofort = Beenden(5, 0, 0);
            Pruefe.Wahr(sofort.Ende < 0.2 && sofort.Teile < 1000, $"gleich vorbei, nicht erst nach 15 s: {sofort}");
            Pruefe.Wahr(Beenden(5, 9, 0).Ende is > 3.8 and < 4.2, "Bilder, Klänge, Brandvolumen und Vorwärmen werden abgewartet");
            Pruefe.Wahr(Beenden(5, 0, 7).Ende is > 1.8 and < 2.2, "ein angefangenes Nachbacken auch");
            Pruefe.Wahr(Beenden(5, 1000, 0).Ende is > 14.8 and < 15.2, "höchstens 15 s");
        });

        yield return ("Wohnbau: Nach dem Aufgeben macht niemand weiter, als stünden die Häuser", () =>
        {
            var einzugDatei = UmzugKameraTests.Skript("Hauptszene.Einzug.cs");
            var spiel = UmzugKameraTests.Skript("Hauptszene.cs");
            const string raus = "if (Verlassen || HausbauAufgegeben(lade)) return;";
            void Folgt(string code, string auf, int mal)
            {
                var stellen = code.Split(auf).Skip(1).ToList();
                Pruefe.Gleich(mal, stellen.Count, auf);
                foreach (var danach in stellen) Pruefe.Wahr(danach.TrimStart().StartsWith(raus, StringComparison.Ordinal), $"nach „{auf}“ folgt der Ausstieg");
            }
            Folgt(einzugDatei, "await EinzugAbwarten(lade, 0.05f);", 1);
            Folgt(spiel, "await EinzugAbwarten(lade, 0.99f);", 1);
            Folgt(spiel, "0.106f, 0.725f, () => Verlassen);", 1);
            var aufgeben = UmzugKameraTests.Methode(einzugDatei, "private bool HausbauAufgegeben(");
            Pruefe.Wahr(aufgeben.Contains("Wohnbauregel.Aufgeben(Fenster.WirdBeendet, _stadt.WohnhaeuserOffen)") && aufgeben.Contains("lade.Stehenlassen();"), "das Ladebild hält das Beenden nicht mehr auf");
            var weiter = UmzugKameraTests.Methode(UmzugKameraTests.Skript("Stadtansicht.Wohnviertel.cs"), "private bool WohnhaeuserWeiter(");
            var stopp = weiter.IndexOf("if (Fenster.WirdBeendet) return WohnhaeuserOffen;", StringComparison.Ordinal);
            Pruefe.Wahr(stopp >= 0 && stopp < weiter.IndexOf("Wohnbauregel.Weiter(", StringComparison.Ordinal), "die Stadt baut nicht weiter und meldet nicht fertig");
            var stadt = UmzugKameraTests.Skript("Stadtansicht.cs");
            Pruefe.Wahr(stadt.Contains("if (Fenster.WirdBeendet) yield break;") && stadt.Contains("if (imBau && (verdeckt || Fenster.WirdBeendet)) return;"), "keine Grundstücke in die halbe Stadt");
        });

        yield return ("Wohnbau: Der Einzug prüft nach jedem Bild, ob die Szene geht, und gibt danach alles wieder frei", () =>
        {
            var abwarten = UmzugKameraTests.Methode(UmzugKameraTests.Skript("Hauptszene.Einzug.cs"), "private async Task EinzugAbwarten(");
            var stellen = new[] { "_stadt.SetProcess(false);", "while (Wohnbauregel.Warten(", "if (HausbauAufgegeben(lade)) return;", "if (Verlassen) return;\n            bild++;",
                "_stadt.SetProcess(true);", "_stadt.Welt3DSperren(gesperrt);", "await KoerperAbwarten();" }
                .Select(s => abwarten.IndexOf(s, StringComparison.Ordinal)).ToArray();
            Pruefe.Wahr(stellen[0] >= 0 && stellen.Zip(stellen.Skip(1)).All(x => x.First < x.Second), "Reihenfolge im Einzug:\n" + abwarten);
        });

        yield return ("Wohnbau: Der Ladebildschirm wartet kurz auf die Gärten, beim Beenden nie", () =>
        {
            Pruefe.Wahr(Wohnbauregel.GaertenWarten(true, false, 0) && Wohnbauregel.GaertenWarten(true, false, Wohnbauregel.GaertenHoechstens - 1), "solange sie nicht passen");
            Pruefe.Wahr(!Wohnbauregel.GaertenWarten(true, false, Wohnbauregel.GaertenHoechstens), "höchstens bis zur Grenze");
            Pruefe.Wahr(!Wohnbauregel.GaertenWarten(false, false, 0), "passen sie schon, kein Bild länger");
            Pruefe.Wahr(!Wohnbauregel.GaertenWarten(true, true, 0), "wer beendet, wartet nicht");
            // Ein Bild backt höchstens das Budget: so viele Bilder steht der Schirm noch, bis die Arbeit getan ist oder die Grenze greift
            static int Warten(double arbeit)
            {
                var (uhr, bilder) = (0.0, 0);
                while (Wohnbauregel.GaertenWarten(arbeit > 0, false, uhr)) (arbeit, uhr, bilder) = (arbeit - Wohnbauregel.Verdeckt, uhr + Wohnbauregel.Verdeckt, bilder + 1);
                return bilder;
            }
            Pruefe.Gleich(0, Warten(0), "nichts zu backen");
            Pruefe.Gleich(3, Warten(250), "250 ms Arbeit");
            Pruefe.Gleich(15, Warten(60_000), "ein sehr langsamer Rechner: 1,5 s, nicht länger");
        });

        yield return ("Wohnbau: Die Gärten werden nach dem letzten Haus abgeglichen und gebacken, ehe das Ladebild geht", () =>
        {
            var weiter = UmzugKameraTests.Methode(UmzugKameraTests.Skript("Stadtansicht.Wohnviertel.cs"), "private bool WohnhaeuserWeiter(");
            Pruefe.Wahr(weiter.Contains("if (!offen) GaertenGleichPruefen();"), "nach dem letzten Teil, mit und ohne Ladebild");
            var bauland = UmzugKameraTests.Skript("Stadtansicht.Bauland.cs");
            Pruefe.Wahr(bauland.Contains("GaertenGleichPruefen() => _baulandUhr = 1;") && bauland.Contains("if ((_baulandUhr += delta) < 1) return;"), "die Uhr ist damit abgelaufen, sonst bleibt es bei einmal je Sekunde");
            Pruefe.Wahr(bauland.Contains("GaertenOffen => _baulandUhr >= 1 || _fuellOffen;"), "offen, bis abgeglichen und gebacken ist");
            var abwarten = UmzugKameraTests.Methode(UmzugKameraTests.Skript("Hauptszene.Einzug.cs"), "private async Task EinzugAbwarten(");
            var (rechnen, koerper, gaerten) = (abwarten.IndexOf("_stadt.SetProcess(true);", StringComparison.Ordinal), abwarten.IndexOf("await KoerperAbwarten();", StringComparison.Ordinal),
                abwarten.IndexOf("await GaertenAbwarten();", StringComparison.Ordinal));
            Pruefe.Wahr(rechnen >= 0 && rechnen < koerper && koerper < gaerten, "erst rechnet die Stadt wieder, gewartet wird zuletzt");
            Pruefe.Wahr(UmzugKameraTests.Skript("Hauptszene.cs").Contains("if (_stadt.WohnhaeuserStehen || PlatzwahlLaeuft) await GaertenAbwarten();"), "auch beim Laden eines Spielstands und vor der Platzwahl");
        });
    }
}
