using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;
using static MarktbuchungTests;

/// <summary>Kern und Bild: Die Fahrt zum Heumarkt dauert für jede Karrenart gleich lang, in der Ladetafel (Fahrzeit des Kerns), in der Buchung und im Bild.</summary>
static class KarrenFahrzeitBildTests
{
    static readonly string[] Typen = { "Handkarren", "Pferdekarren", "Großer Pferdekarren" };

    static double Laenge(IReadOnlyList<Fahrtstueck> fahrt) => fahrt.Sum(s => s.Laenge);

    /// <summary>Wie lange das Bild im festen Tempo der Art für diese Strecke braucht (wie Stadtansicht.ZugProfileVon), ohne Höchstdauer.</summary>
    static double Bild(Stadtwirtschaft w, string typ, IReadOnlyList<Fahrtstueck> fahrt)
    {
        var meter = Gehtempo.MeterJeSpielminute(w.Daten.Logistik.Karren[typ].Tempo, Taktgeber.StandardRundenDauerSekunden);
        return new Fahrprofil(Karrentempo.Stuecke(fahrt, w.Zeitfaktor, w.Wasserhalt?.FurtMinuten ?? 0, w.Wasserhalt?.FaehreMinuten ?? 0), Laenge(fahrt), meter).Dauer;
    }

    static (Stadtwirtschaft W, Betrieb B)[] Betriebe(int startwert)
    {
        var (sim, _) = Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Zufallsstartwert = startwert }, Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft()),
            new NeuePartie(Rivalen: 7), karte: Stadtkarte.AusDatei(Datenpfad.Karte("koeln")));
        return sim.Wirtschaft!.Betriebe.Where(b => sim.Wirtschaft!.Fahrten(b) is not null).Select(b => (sim.Wirtschaft!, b)).ToArray();
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Karrenfahrzeit in Köln: Kern und Bild rechnen für jede Karrenart mit ihrem eigenen Weg gleich lang; der Weg des Handkarrens gilt am Heumarkt nicht für Pferde", () =>
        {
            var (betriebe, falsch, andererMarkt, gekappt) = (0, 0, 0, 0);
            foreach (var (w, b) in new[] { 12, 101, 202 }.SelectMany(Betriebe))
            {
                betriebe++;
                foreach (var typ in Typen)
                {
                    var hin = w.Fahrten(b, typ)!.Value.Hin;
                    var (bild, kern) = (Bild(w, typ, hin), w.Fahrzeit(b, typ, zumMarkt: true));
                    var grenzen = w.Daten.Logistik.Weglaenge!;
                    if (bild > grenzen.HoechstMinuten) { gekappt++; Console.WriteLine($"          {b.Name}, {typ}: {Laenge(hin):0.0} m, {bild:0} min, Kern {kern}"); }
                    Pruefe.Wahr(Math.Abs(Math.Clamp(bild, grenzen.MindestMinuten, grenzen.HoechstMinuten) - kern) <= 0.51, $"{b.Name}, {typ}: Kern {kern}, Bild {bild:0.0} min");
                }
                if (Math.Abs(Bild(w, "Pferdekarren", w.Fahrten(b, "Handkarren")!.Value.Hin) - Bild(w, "Pferdekarren", w.Fahrten(b, "Pferdekarren")!.Value.Hin)) > 5)
                {
                    falsch++;
                    Pruefe.Wahr(new[] { "Handkarren", "Pferdekarren" }.Any(t => w.MarktplatzVon(b, t)!.Katalog == Stadtkarte.MarktringKatalog), $"{b.Name}: nur um den Heumarkt fahren die Arten verschiedene Wege");
                    if (w.MarktplatzVon(b, "Handkarren")!.Kennung != w.MarktplatzVon(b, "Pferdekarren")!.Kennung) andererMarkt++;
                }
            }
            Console.WriteLine($"          {betriebe} Betriebe, bei {falsch} fahren Pferde einen anderen Weg als Handkarren (davon {andererMarkt} zu einem anderen Markt), {gekappt} Fahrten über der Höchstdauer");
            Pruefe.Wahr(falsch > 0, "Gegenprobe: mit dem Weg des Handkarrens käme das Pferd zu früh an");
        }),

        ("Karrenfahrzeit in Köln: Die gebuchte Fahrt zum Heumarkt kommt im Bild zur selben Minute an wie im Kern, für Handkarren, Pferdekarren und Großen Pferdekarren", () =>
        {
            var (hohe, giesserei) = Betriebe(12).First(x => x.B.Name == "Gießerei an der Hohen Straße");
            var start = Karrenweg.Start(hohe.Bauen.PlatzVon(giesserei.Name)!, giesserei, hohe.Karte!.Katalog);
            foreach (var (name, ort) in BuchungsfahrtTests.Hoefe.Append(("Gießerei an der Hohen Straße", start)))
                foreach (var typ in Typen)
                {
                    var (sim, w, k) = Stadt(8);
                    var karren = Haus(w, k, ort, typ).Karren[0];
                    w.Marktbuchungen.Eintragen(karren, w.Marktbuchungen.Suchen(karren, Fahrziel.Betrieb(karren.Heimat), Fahrziel.Markt(Heumarkt), sim.Zeit.VergangeneMinuten + 10, 20).Buchung!);
                    var b = w.BuchungVon(karren)!;
                    var f = new Buchungsfahrt(w.Karrenbahn(karren)!, typ, Wegbogen.Gespann(typ), 0.9f, Fahrtende.Hof, Fahrtende.Hof);
                    var an = f.AnkunftAmHalt() ?? double.NaN;
                    var kern = w.HalteVon(karren.Heimat, typ).First(h => h.Halt == b.Halt).Hin.Stuecke;
                    Pruefe.Wahr(Math.Abs(b.Ankunft - b.Abfahrt - Bild(w, typ, kern)) <= 1, $"{name}, {typ}: gebucht {b.Ankunft - b.Abfahrt} min, im festen Tempo {Bild(w, typ, kern):0.0} min für {Laenge(kern):0.0} m");
                    Pruefe.Wahr(Math.Abs(an - b.Ankunft) <= 1, $"{name}, {typ}: im Bild {an - b.Abfahrt:0.0} min, gebucht {b.Ankunft - b.Abfahrt}");
                }
        }),
    };
}
