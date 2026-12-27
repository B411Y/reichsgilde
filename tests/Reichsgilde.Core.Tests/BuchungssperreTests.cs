using System.Numerics;
using Reichsgilde;
using Reichsgilde.Core.Wirtschaft;
using static MarktbuchungTests;

/// <summary>
/// Gebuchte Wagen, die durch die Zufahrt des Alten Markts kommen, gegen Wagen, die dort vom Rand ausparken (<see cref="Marktsteuerung{T}"/>): in der Meldefolge des Spiels, Bild für Bild
/// (Stadtansicht.MarktplaetzeVergeben, dann die Bewegungen), und von einem Hof gleich neben der Zufahrt.
/// </summary>
static class BuchungssperreTests
{
    static readonly Marktzufahrt Nord = Marktparkplaetze.AlterMarktNord;
    const double MinutenJeSekunde = 1140.0 / 900, BildSekunden = 0.25;

    /// <summary>Ein Hof nördlich des Alten Markts, 25 m vor der Zufahrt: Die gebuchte Fahrt zum Heumarkt geht mitten hindurch.</summary>
    static (Karren Karren, Marktbuchung B, IReadOnlyList<Bahnpunkt> Bahn, Buchungsfahrt F, double Jetzt) Nah(string typ)
    {
        var (sim, w, k) = Stadt(8);
        var karren = Haus(w, k, Ort(35.5, -150), typ).Karren[0];
        var jetzt = sim.Zeit.VergangeneMinuten;
        w.Marktbuchungen.Eintragen(karren, w.Marktbuchungen.Suchen(karren, Fahrziel.Betrieb(karren.Heimat), Fahrziel.Markt(Heumarkt), jetzt, 20).Buchung!); // so bald wie möglich
        var bahn = w.Karrenbahn(karren)!;
        return (karren, w.BuchungVon(karren)!, bahn, new(bahn, typ, Wegbogen.Gespann(typ), 0.9f, Fahrtende.Hof, Fahrtende.Hof), jetzt);
    }

    /// <summary>Wie gemeldet wird: wie im Spiel; oder wie bis 27.12.2026 erst, wenn der Wagen losgefahren und im Bild ist, und er erscheint immer.</summary>
    enum Meldung { Buchung, ErstImBild }

    /// <summary>
    /// Einer steht auf diesem Platz und will ab Minute <paramref name="heimAb"/> heim; die Fahrt des anderen wird erst in Minute <paramref name="gebucht"/> gebucht. Der kleinste Abstand
    /// der beiden, solange der gebuchte zu sehen ist und der andere noch parkt oder ausparkt; und ob er am Ende losgefahren ist.
    /// </summary>
    static (float Abstand, bool Fort, double Verborgen) Fahren(string typ, Marktparkplatz platz, Karren gebuchter, Marktbuchung b, IReadOnlyList<Bahnpunkt> bahn, Buchungsfahrt f, double gebucht, double heimAb, double ende, Meldung meldung)
    {
        var (steuerung, ich) = (new Marktsteuerung<object>(Nord), new object());
        var (lauf, wagen) = (Wegbogen.Gespann("Handkarren"), Wegbogen.Gespann(typ));
        var parken = Parkfahrt.Stehend(Nord, platz, lauf, 0);
        var (eng, zuSehen, verborgen) = (99f, false, 0.0);
        steuerung.Bild(ich, new(Parkphase.Stand, platz.Nummer, false, 0f, null));
        for (var jetzt = Math.Min(gebucht, heimAb) - 1; jetzt < ende; jetzt += BildSekunden * MinutenJeSekunde)
        {
            // Stadtansicht.MarktplaetzeVergeben, vor allen Bewegungen
            steuerung.KernBeginnt();
            steuerung.KernMelden(ich, jetzt >= heimAb ? Marktkern.Heim : Marktkern.Steht, 0, "Haus", "Karren", 0, jetzt);
            if (meldung == Meldung.Buchung ? jetzt >= gebucht : zuSehen) steuerung.GebuchtMelden(gebuchter, bahn, jetzt);
            steuerung.KernFertig(jetzt, 20);
            // Stadtansicht.KarrenParken
            if (parken.Weiter(lauf, BildSekunden, jetzt, jetzt >= heimAb, parken.Phase != Parkphase.Stand || steuerung.DarfAusfahren(ich), 20)) return (eng, true, verborgen);
            steuerung.Bild(ich, new(parken.Phase, platz.Nummer, false, 0f, null));
            // Stadtansicht.KarrenGebuchtBewegen
            var faehrt = jetzt >= gebucht && jetzt >= b.Abfahrt && f.Sichtbar(jetzt);
            var vorher = zuSehen;
            zuSehen = faehrt && (zuSehen || meldung == Meldung.ErstImBild || steuerung.GebuchterErscheint(gebuchter, jetzt));
            if (faehrt && !zuSehen) verborgen += BildSekunden * MinutenJeSekunde;
            if (!zuSehen) continue;
            f.Stellen(wagen, f.Gezeigt(jetzt));
            if (Math.Abs(wagen.ZugX - Nord.Ende.X) + Math.Abs(wagen.ZugZ - Nord.Ende.Y) > 40) continue;
            eng = Math.Min(eng, Marktparkraum.Abstand(Marktparkraum.Huellen(wagen, typ), Marktparkraum.Huellen(lauf, "Handkarren") is var h ? [("", h.Kasten), ("", h.Zug)] : [], 99f).Abstand);
        }
        return (eng, false, verborgen);
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Buchungssperre: Bild für Bild wie im Spiel stößt kein Ausparkender mit einem gebuchten Wagen vom Hof nebenan zusammen, auch bei kurzfristiger Buchung – Gegenprobe Meldung erst im Bild", () =>
        {
            foreach (var typ in Karrenblende.Typen)
            {
                var (karren, b, bahn, f, jetzt) = Nah(typ);
                var zeiten = Marktsteuerung<object>.Durchfahrten(bahn, Nord.Ende);
                Pruefe.Gleich(2, zeiten.Count, $"{typ}: hin und heim");
                Pruefe.Wahr(b.Abfahrt - jetzt < 15, $"{typ}: Abfahrt schon {b.Abfahrt - jetzt} Minuten nach dem Buchen");
                var (neu, alt, laengste, faelle) = (99f, 99f, 0.0, 0);
                foreach (var platz in Nord.Plaetze)
                {
                    // Der Parkende will kurz vor oder nach dem Buchen heim (er rangiert schon, wenn die Buchung kommt), vor der Abfahrt, während der Durchfahrt
                    for (var ab = jetzt - 38.0; ab <= zeiten[0].Bis; ab += 2)
                    {
                        faelle++;
                        var (weit, fort, verborgen) = Fahren(typ, platz, karren, b, bahn, f, jetzt, ab, zeiten[0].Bis + 45, Meldung.Buchung);
                        (neu, laengste) = (Math.Min(neu, weit), Math.Max(laengste, verborgen));
                        Pruefe.Wahr(weit > 1f, $"{typ}, {platz.Name}, heim ab {ab - jetzt:0}: {weit:0.00} m neben dem gebuchten Wagen");
                        Pruefe.Wahr(fort, $"{typ}, {platz.Name}, heim ab {ab - jetzt:0}: Er kommt nach der Durchfahrt nicht los");
                        alt = Math.Min(alt, Fahren(typ, platz, karren, b, bahn, f, jetzt, ab, zeiten[0].Bis + 45, Meldung.ErstImBild).Abstand);
                    }
                    // Heimwärts, lange nach dem Buchen
                    for (var ab = zeiten[1].Von - 45; ab <= zeiten[1].Bis; ab += 6)
                    {
                        faelle++;
                        var (weit, _, verborgen) = Fahren(typ, platz, karren, b, bahn, f, jetzt, ab, zeiten[1].Bis, Meldung.Buchung);
                        (neu, laengste) = (Math.Min(neu, weit), Math.Max(laengste, verborgen));
                        Pruefe.Wahr(weit > 1f, $"{typ}, {platz.Name}, heimwärts, heim ab {ab - zeiten[1].Von:0}: {weit:0.00} m neben dem gebuchten Wagen");
                    }
                }
                Console.WriteLine($"SPERRE {typ}: {faelle} Fälle, mindestens {neu:0.00} m, Meldung erst im Bild {alt:0.00} m; ein gebuchter Wagen bleibt höchstens {laengste:0} Minuten verborgen");
                Pruefe.Wahr(alt < 0.2f, $"{typ}: Gegenprobe {alt:0.00} m"); // der Handkarren streift nur, die Pferde fahren hindurch
                Pruefe.Wahr(laengste <= Marktsteuerung<object>.GebuchtVorher, $"{typ}: {laengste:0} Minuten verborgen");
            }
        }),

        ("Buchungssperre: Das Ausparken dauert von keinem Platz länger als der Vorlauf der Sperre", () =>
        {
            foreach (var p in Nord.Plaetze)
            {
                var (l, bilder) = (Wegbogen.Gespann("Handkarren"), 0);
                var fahrt = Parkfahrt.Stehend(Nord, p, l, 0);
                while (!fahrt.Weiter(l, 0.2, 100, true, true, 20)) bilder++;
                Pruefe.Wahr(bilder * 0.2 * MinutenJeSekunde <= Marktsteuerung<object>.GebuchtVorher, $"{p.Name}: {bilder * 0.2 * MinutenJeSekunde:0} Minuten");
            }
        }),

        ("Buchungssperre: Während des Halts am Heumarkt und nach der Heimkehr ist die Zufahrt frei; eine Durchfahrt allein sperrt nie bis zur Obergrenze", () =>
        {
            foreach (var typ in Karrenblende.Typen)
            {
                var (karren, b, bahn, _, _) = Nah(typ);
                bool Kommt(double jetzt)
                {
                    var s = new Marktsteuerung<object>(Nord);
                    s.KernBeginnt();
                    s.GebuchtMelden(karren, bahn, jetzt);
                    Pruefe.Gleich(!s.GebuchterKommt, s.DarfAusfahren("P"), $"{typ}: ausparken");
                    Pruefe.Gleich(!s.GebuchterKommt, s.KehreFrei("P", 30f), $"{typ}: aus der Schlange umkehren");
                    return s.GebuchterKommt;
                }
                Pruefe.Wahr(!Kommt((b.Ankunft + b.HaltBis!.Value) / 2.0), $"{typ}: am Heumarkt");
                Pruefe.Wahr(!Kommt(b.Daheim!.Value + 5), $"{typ}: daheim");
                Pruefe.Wahr(Kommt(b.Abfahrt - 5), $"{typ}: schon vor der Abfahrt");
                foreach (var (von, bis) in Marktsteuerung<object>.Durchfahrten(bahn, Nord.Ende))
                    Pruefe.Wahr(bis - von + Marktsteuerung<object>.GebuchtVorher < Marktsteuerung<object>.GebuchtHoechstens, $"{typ}: {bis - von:0} Minuten und der Vorlauf");
            }
        }),

        ("Buchungssperre: Folgen gebuchte Wagen lückenlos, gibt der Parkende nach 240 Minuten auf; mit einer Lücke fährt er vorher los", () =>
        {
            var (_, _, bahn, _, _) = Nah("Handkarren");
            var erste = Marktsteuerung<object>.Durchfahrten(bahn, Nord.Ende)[0];
            // Wagen nach Wagen dieselbe Fahrt, je so viele Minuten später
            (double? Auf, double? Los) Warten(double takt)
            {
                var (s, ich) = (new Marktsteuerung<object>(Nord), new object());
                var wagen = Enumerable.Range(0, 20).Select(i => (Karren: new object(), Bahn: (IReadOnlyList<Bahnpunkt>)bahn.Where(p => p.Minute < erste.Bis + 30).Select(p => p with { Minute = p.Minute + i * takt }).ToList())).ToList();
                s.Bild(ich, new(Parkphase.Stand, 0, false, 0f, null));
                for (var t = 0.0; t < 1000; t++)
                {
                    s.KernBeginnt();
                    foreach (var (k, b) in wagen) s.GebuchtMelden(k, b, erste.Von + t);
                    s.KernFertig(erste.Von + t, 20);
                    s.Bild(ich, new(Parkphase.Stand, 0, false, 0f, null));
                    if (s.GibtAuf(ich, erste.Von + t)) return (t, null);
                    if (s.DarfAusfahren(ich)) return (null, t);
                }
                return (null, null);
            }
            Pruefe.Gleich(((double?)Marktsteuerung<object>.GebuchtHoechstens, (double?)null), Warten(60), "lückenlos");
            var mitLuecke = Warten(erste.Bis - erste.Von + Marktsteuerung<object>.GebuchtVorher + 10);
            Pruefe.Wahr(mitLuecke.Auf is null && mitLuecke.Los <= erste.Bis - erste.Von + 2, $"mit Lücke: los nach {mitLuecke.Los:0} Minuten");
        }),
    };
}
