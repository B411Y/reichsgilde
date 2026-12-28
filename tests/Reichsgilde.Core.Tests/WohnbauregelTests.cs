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

        yield return ("Wohnbau: Der Einzug prüft nach jedem Bild, ob die Szene geht, und gibt danach alles wieder frei", () =>
        {
            var abwarten = UmzugKameraTests.Methode(UmzugKameraTests.Skript("Hauptszene.Einzug.cs"), "private async Task EinzugAbwarten(");
            var stellen = new[] { "_stadt.SetProcess(false);", "EinzugBaut = true;", "while (Wohnbauregel.Warten(", "if (Verlassen) return;\n                bild++;",
                "finally { EinzugBaut = false; }", "_stadt.SetProcess(true);", "_stadt.Welt3DSperren(gesperrt);", "await KoerperAbwarten();" }
                .Select(s => abwarten.IndexOf(s, StringComparison.Ordinal)).ToArray();
            Pruefe.Wahr(stellen[0] >= 0 && stellen.Zip(stellen.Skip(1)).All(x => x.First < x.Second), "Reihenfolge im Einzug:\n" + abwarten);
        });
    }
}
