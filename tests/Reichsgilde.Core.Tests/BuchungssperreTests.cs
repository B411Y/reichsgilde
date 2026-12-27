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
    /// Was in einem Lauf gemessen wurde: der kleinste Abstand (unendlich, wenn nie beide zu sehen waren), derselbe nur beim Rangieren, und in wie vielen Bildern beide zu sehen waren, davon
    /// beim Rangieren und davon höchstens <see cref="NahMeter"/> auseinander.
    /// </summary>
    readonly record struct Ergebnis(float Abstand, float Rangierend, int Bilder, int BilderRangierend, int BilderNah, bool Fort, double? Aufgegeben, double Verborgen);

    const float NahMeter = 40f;

    /// <summary>Zählt über viele Läufe mit; ein Abstand ohne Messung gilt nicht als bestanden.</summary>
    sealed class Messung
    {
        public float Abstand = float.PositiveInfinity, Rangierend = float.PositiveInfinity;
        public int Laeufe, Gemessen, BeimRangieren, Nah, Fort, Auf;
        public double Verborgen;

        public Ergebnis Dazu(Ergebnis e)
        {
            (Abstand, Rangierend, Verborgen) = (Math.Min(Abstand, e.Abstand), Math.Min(Rangierend, e.Rangierend), Math.Max(Verborgen, e.Verborgen));
            Laeufe++;
            if (e.Bilder > 0) Gemessen++;
            if (e.BilderRangierend > 0) BeimRangieren++;
            if (e.BilderNah > 0) Nah++;
            if (e.Fort) Fort++;
            if (e.Aufgegeben is not null) Auf++;
            return e;
        }

        public void Pruefen(string wo)
        {
            Pruefe.Wahr(Nah > 0, $"{wo}: In keinem von {Laeufe} Läufen waren beide zu sehen und nah, der Abstand ist nicht geprüft");
            Pruefe.Wahr(Abstand > 1f, $"{wo}: {Abstand:0.00} m");
        }

        public override string ToString() => $"{Laeufe} Läufe, beide zu sehen in {Gemessen} (beim Rangieren {BeimRangieren}, unter {NahMeter:0} m {Nah}), mindestens {Abstand:0.00} m, beim Rangieren {Rangierend:0.00} m, {Fort} fahren los, {Auf} blenden aus";
    }

    /// <summary>
    /// Einer steht auf diesem Platz und will ab Minute <paramref name="heimAb"/> heim; die Fahrt des anderen wird erst in Minute <paramref name="gebucht"/> gebucht. Der kleinste Abstand
    /// der beiden, solange der gebuchte zu sehen ist und der andere noch parkt oder ausparkt; ob er am Ende losgefahren ist oder aufgegeben hat, und wie lange der gebuchte verborgen war.
    /// <paramref name="jahr"/>: Minuten je Jahr. <paramref name="sichtbarAb"/>: Von da an wird gerechnet, der gebuchte ist schon zu sehen. <paramref name="festerVorlauf"/>: wie bis
    /// 27.12.2026 mit 40 Minuten bei jeder Jahresdauer. <paramref name="weicht"/> aus: Wer schon ausparkt, blendet vor einem spät gebuchten Wagen nicht aus (Gegenprobe zu <c>Eingeholt</c>).
    /// </summary>
    static Ergebnis Fahren(string typ, Marktparkplatz platz, Karren gebuchter, Marktbuchung b, IReadOnlyList<Bahnpunkt> bahn, Buchungsfahrt f, double gebucht,
        double heimAb, double ende, Meldung meldung, double jahr = 15, double? sichtbarAb = null, bool festerVorlauf = false, bool weicht = true)
    {
        var (steuerung, ich) = (new Marktsteuerung<object>(Nord), new object());
        var (lauf, wagen) = (Wegbogen.Gespann("Handkarren"), Wegbogen.Gespann(typ));
        var parken = Parkfahrt.Stehend(Nord, platz, lauf, 0);
        var jeSekunde = 1140 / (jahr * 60);
        var sekunden = Math.Min(BildSekunden * MinutenJeSekunde / jeSekunde, 1); // gleich viele Spielminuten je Bild, wenn es geht
        var (zuSehen, verborgen, deck) = (sichtbarAb is not null, 0.0, 1f);
        var (eng, engRangierend, bilder, rangierend, nah) = (float.PositiveInfinity, float.PositiveInfinity, 0, 0, 0);
        Ergebnis Ende(bool fort, double? aufgegeben) => new(eng, engRangierend, bilder, rangierend, nah, fort, aufgegeben, verborgen);
        steuerung.Bild(ich, new(Parkphase.Stand, platz.Nummer, false, 0f, null));
        for (var jetzt = sichtbarAb ?? Math.Min(gebucht, heimAb) - 1; jetzt < ende; jetzt += sekunden * jeSekunde)
        {
            // Stadtansicht.MarktplaetzeVergeben, vor allen Bewegungen
            if (festerVorlauf) steuerung.KernBeginnt(); else steuerung.KernBeginnt(jeSekunde);
            var heim = jetzt >= heimAb;
            steuerung.KernMelden(ich, heim ? Marktkern.Heim : Marktkern.Steht, 0, "Haus", "Karren", 0, jetzt);
            if (meldung == Meldung.Buchung ? jetzt >= gebucht : zuSehen) steuerung.GebuchtMelden(gebuchter, bahn, jetzt, zuSehen);
            steuerung.KernFertig(jetzt, 20);
            // Stadtansicht.KarrenParken
            var auf = !festerVorlauf && meldung == Meldung.Buchung && (parken.Phase == Parkphase.Stand && steuerung.GibtAuf(ich, heim, jetzt) || weicht && steuerung.Eingeholt(parken, jetzt));
            deck = Karrenblende.Schritt(deck, !auf, (float)sekunden, false);
            if (auf && deck <= 0f) return Ende(false, jetzt);
            var fertig = parken.Weiter(lauf, sekunden, jetzt, heim, parken.Phase != Parkphase.Stand || deck >= 1f && !auf && steuerung.DarfAusfahren(ich), 20);
            steuerung.Bild(ich, new(parken.Phase, platz.Nummer, false, 0f, null));
            // Stadtansicht.KarrenGebuchtBewegen
            var faehrt = jetzt >= gebucht && jetzt >= b.Abfahrt && f.Sichtbar(jetzt);
            zuSehen = faehrt && (zuSehen || meldung == Meldung.ErstImBild || steuerung.GebuchterErscheint(gebuchter, jetzt)) || sichtbarAb is not null && jetzt < gebucht;
            if (faehrt && !zuSehen) verborgen += sekunden * jeSekunde;
            if (zuSehen && jetzt >= gebucht)
            {
                f.Stellen(wagen, f.Gezeigt(jetzt));
                var hier = Marktparkraum.Abstand(Marktparkraum.Huellen(wagen, typ), Marktparkraum.Huellen(lauf, "Handkarren") is var h ? [("", h.Kasten), ("", h.Zug)] : [], 1000f).Abstand;
                (eng, bilder, nah) = (Math.Min(eng, hier), bilder + 1, nah + (hier <= NahMeter ? 1 : 0));
                if (parken.Phase == Parkphase.Ausfahrt) (engRangierend, rangierend) = (Math.Min(engRangierend, hier), rangierend + 1);
            }
            if (fertig) return Ende(true, null);
        }
        return Ende(false, null);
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
                var (neu, alt) = (new Messung(), new Messung());
                foreach (var platz in Nord.Plaetze)
                {
                    // Der Parkende will kurz vor oder nach dem Buchen heim (er rangiert schon, wenn die Buchung kommt), vor der Abfahrt, während der Durchfahrt
                    for (var ab = jetzt - 38.0; ab <= zeiten[0].Bis; ab += 2)
                    {
                        var lauf = neu.Dazu(Fahren(typ, platz, karren, b, bahn, f, jetzt, ab, zeiten[0].Bis + 45, Meldung.Buchung));
                        Pruefe.Wahr(lauf.Abstand > 1f, $"{typ}, {platz.Name}, heim ab {ab - jetzt:0}: {lauf.Abstand:0.00} m neben dem gebuchten Wagen");
                        Pruefe.Wahr(lauf.Fort, $"{typ}, {platz.Name}, heim ab {ab - jetzt:0}: Er kommt nach der Durchfahrt nicht los");
                        alt.Dazu(Fahren(typ, platz, karren, b, bahn, f, jetzt, ab, zeiten[0].Bis + 45, Meldung.ErstImBild));
                    }
                    // Heimwärts, lange nach dem Buchen
                    for (var ab = zeiten[1].Von - 45; ab <= zeiten[1].Bis; ab += 6)
                    {
                        var lauf = neu.Dazu(Fahren(typ, platz, karren, b, bahn, f, jetzt, ab, zeiten[1].Bis, Meldung.Buchung));
                        Pruefe.Wahr(lauf.Abstand > 1f, $"{typ}, {platz.Name}, heimwärts, heim ab {ab - zeiten[1].Von:0}: {lauf.Abstand:0.00} m neben dem gebuchten Wagen");
                    }
                }
                Console.WriteLine($"SPERRE {typ}: {neu}; Meldung erst im Bild {alt.Abstand:0.00} m; ein gebuchter Wagen bleibt höchstens {neu.Verborgen:0} Minuten verborgen");
                neu.Pruefen(typ);
                Pruefe.Wahr(alt.Abstand < 0.2f, $"{typ}: Gegenprobe {alt.Abstand:0.00} m"); // der Handkarren streift nur, die Pferde fahren hindurch
                Pruefe.Wahr(neu.Verborgen <= new Marktsteuerung<object>(Nord).Vorlauf(null), $"{typ}: {neu.Verborgen:0} Minuten verborgen");
            }
        }),

        ("Buchungssperre: Der Vorlauf ist für jeden Platz die Dauer seiner Ausfahrt, bei 1, 4, 15 und 120 Minuten je Jahr und in Bildern bis Tempo 32", () =>
        {
            foreach (var jahr in new[] { 1.0, 4, 15, 120 })
            {
                var (s, jeSekunde) = (new Marktsteuerung<object>(Nord), 1140 / (jahr * 60));
                s.KernBeginnt(jeSekunde);
                foreach (var p in Nord.Plaetze)
                    foreach (var bild in new[] { 1 / 60.0, 0.2, 32 / 60.0 })
                    {
                        var (l, bilder) = (Wegbogen.Gespann("Handkarren"), 1);
                        var fahrt = Parkfahrt.Stehend(Nord, p, l, 0);
                        while (!fahrt.Weiter(l, bild, 100, true, true, 20)) bilder++;
                        var dauer = bilder * bild * jeSekunde;
                        Pruefe.Wahr(dauer <= s.Vorlauf(p.Nummer) && dauer > s.Vorlauf(p.Nummer) * 0.8, $"{p.Name}, {jahr} Minuten je Jahr: {dauer:0.0} Minuten, Vorlauf {s.Vorlauf(p.Nummer):0.0}");
                    }
                Console.WriteLine($"SPERRE {jahr} Minuten je Jahr: Vorlauf {string.Join(", ", Nord.Plaetze.Select(p => $"{p.Name} {s.Vorlauf(p.Nummer):0.0}"))} Spielminuten");
            }
        }),

        ("Buchungssperre: Mit der schon sichtbaren Rückfahrt stößt bei 1, 4, 15 und 120 Minuten je Jahr keiner zusammen – Gegenprobe fester Vorlauf bei kurzen Jahren", () =>
        {
            foreach (var typ in Karrenblende.Typen)
            {
                var (karren, b, bahn, f, jetzt) = Nah(typ);
                var (von, bis) = Marktsteuerung<object>.Durchfahrten(bahn, Nord.Ende)[1];
                foreach (var jahr in new[] { 1.0, 4, 15, 120 })
                {
                    var s = new Marktsteuerung<object>(Nord);
                    s.KernBeginnt(1140 / (jahr * 60));
                    var (neu, alt) = (new Messung(), new Messung());
                    foreach (var platz in Nord.Plaetze)
                    {
                        var frueh = von - s.Vorlauf(platz.Nummer) * 1.2 - 10;
                        for (var i = 0; i < 24; i++)
                        {
                            var ab = frueh + (bis - frueh) * i / 24;
                            var ende = Math.Max(bis, ab + Marktsteuerung<object>.GebuchtHoechstens) + s.Vorlauf(platz.Nummer) + 40;
                            var lauf = neu.Dazu(Fahren(typ, platz, karren, b, bahn, f, jetzt, ab, ende, Meldung.Buchung, jahr, ab - 1));
                            Pruefe.Wahr(lauf.Abstand > 1f, $"{typ}, {platz.Name}, {jahr} Minuten je Jahr, heim {von - ab:0} vor der Durchfahrt: {lauf.Abstand:0.00} m");
                            Pruefe.Wahr(lauf.Fort || lauf.Aufgegeben is not null, $"{typ}, {platz.Name}, {jahr} Minuten je Jahr, heim {von - ab:0} vor der Durchfahrt: steht am Ende noch da");
                            // Aufgegeben wird nach der Obergrenze und einer Sekunde Blende, nicht früher
                            if (lauf.Aufgegeben is { } wann) Pruefe.Wahr(wann - ab >= Marktsteuerung<object>.GebuchtHoechstens && wann - ab <= Marktsteuerung<object>.GebuchtHoechstens + 1140 / (jahr * 60) * 1.1 + s.Vorlauf(platz.Nummer) * 0.2 + 12, $"{typ}, {platz.Name}, {jahr} Minuten je Jahr: gibt nach {wann - ab:0} Minuten auf");
                            if (jahr < 15) alt.Dazu(Fahren(typ, platz, karren, b, bahn, f, jetzt, ab, ende, Meldung.Buchung, jahr, ab - 1, true));
                        }
                    }
                    Console.WriteLine($"SPERRE Rückfahrt {typ}, {jahr} Minuten je Jahr: {neu}" + (jahr < 15 ? $"; fester Vorlauf {alt.Abstand:0.00} m" : ""));
                    neu.Pruefen($"{typ}, {jahr} Minuten je Jahr");
                    if (jahr < 15) Pruefe.Wahr(alt.Abstand < 0.2f, $"{typ}, {jahr} Minuten je Jahr: Gegenprobe {alt.Abstand:0.00} m");
                    if (jahr >= 15) Pruefe.Gleich(0, neu.Auf, $"{typ}, {jahr} Minuten je Jahr: aufgegeben");
                }
            }
        }),

        ("Buchungssperre: Wird die Rückfahrt eines sichtbaren Wagens erst gebucht, während einer ausparkt, blendet der rechtzeitig aus (1 Minute je Jahr) – Gegenprobe ohne das Ausblenden", () =>
        {
            foreach (var typ in Karrenblende.Typen)
            {
                var (karren, b, bahn, f, _) = Nah(typ);
                var (von, bis) = Marktsteuerung<object>.Durchfahrten(bahn, Nord.Ende)[1];
                double halt = b.HaltBis!.Value;
                // Gebucht wird bei der Abfahrt vom Heumarkt. Dazu zur Probe der Regel, wenn er schon näher ist: 100, 50 und 25 Minuten vor der Zufahrt (die Blende dauert 19)
                foreach (var (wann, gebucht) in new[] { ("bei der Abfahrt", halt), ("100 Minuten vorher", von - 100), ("50 Minuten vorher", von - 50), ("25 Minuten vorher", von - 25) })
                {
                    var (neu, alt) = (new Messung(), new Messung());
                    foreach (var platz in Nord.Plaetze)
                        // vom Losfahren lange vor dem Buchen bis zum Heimwunsch danach (dann steht er noch, wenn der gebuchte vorbeikommt)
                        for (var vor = 560; vor > gebucht - bis; vor -= 20)
                        {
                            var lauf = neu.Dazu(Fahren(typ, platz, karren, b, bahn, f, gebucht, gebucht - vor, bis, Meldung.Buchung, 1, Math.Min(gebucht, gebucht - vor) - 1));
                            Pruefe.Wahr(lauf.Abstand > 1f, $"{typ}, {platz.Name}, gebucht {wann}, los {vor} Minuten vor dem Buchen: {lauf.Abstand:0.00} m");
                            alt.Dazu(Fahren(typ, platz, karren, b, bahn, f, gebucht, gebucht - vor, bis, Meldung.Buchung, 1, Math.Min(gebucht, gebucht - vor) - 1, weicht: false));
                        }
                    Console.WriteLine($"SPERRE spät gebuchte Rückfahrt {typ}, {wann}: {neu}; ohne Ausblenden {alt.Rangierend:0.00} m");
                    neu.Pruefen($"{typ}, {wann}");
                    Pruefe.Wahr(neu.BeimRangieren > 0, $"{typ}, {wann}: Beim Rangieren waren nie beide zu sehen");
                    Pruefe.Wahr(neu.Auf > 0 && neu.Fort > 0, $"{typ}, {wann}: beide Fälle kommen vor");
                    Pruefe.Wahr(alt.Rangierend <= 0f, $"{typ}, {wann}: Gegenprobe {alt.Rangierend:0.00} m");
                }
            }
        }),

        ("Buchungssperre: Wer aufgegeben hat, erscheint verborgen beginnend dort, wo der Kern ihn hat, und rollt von da heim; sein Platz ist frei", () =>
        {
            var s = new Marktsteuerung<object>(Nord);
            var (ich, naechster) = (new object(), new object());
            s.Bild(ich, new(Parkphase.Stand, 0, false, 0f, null));
            s.Bild(ich, null); // ausgeblendet (Stadtansicht.MarktortVon meldet nichts mehr)
            s.KernBeginnt(19);
            s.KernMelden(ich, Marktkern.Heim, 0, "Haus", "Karren", 0, 1000);
            s.KernMelden(naechster, Marktkern.Steht, 990, "Haus", "Karren", 1, 1000);
            s.KernFertig(1000, 20);
            Pruefe.Wahr(s.FreierPlatz(naechster, false) is not null, "der Nächste bekommt einen Platz");

            // Stadtansicht.KarrenBewegen im Bild danach (VomKern): abgleichen, dann Karrenblende.Fahren; danach gewohnt weiter
            const string typ = "Handkarren";
            Vector2[] weg = [new(37, -260), Nord.Ende];
            var laenge = MarktparkTests.Lang(weg);
            var profil = new Fahrprofil(Karrentempo.Stuecke(null, _ => 1, 0, 0), laenge, 0.87);
            var (zug, deichsel) = (new Karrenzug(), (float)Wegbogen.Gespann(typ).Deichsel);
            zug.Abgleichen(KarrenZustand.ZumBetrieb, 0.6, profil, profil);
            (float, float) Bereich(bool hin) => Karrenblende.Bereich(weg, laenge, typ, hin, Karrenblende.Halt(typ, laenge), deichsel);
            var stand = new Bildfahrt(Karrenphase.Halt, zug.Fahrt - 1, Karrenblende.Halt(typ, laenge), 0f);
            float? vorher = null;
            for (var i = 0; i < 90; i++)
            {
                if (i > 0) zug.Weiter(19 / 60.0, KarrenZustand.ZumBetrieb, profil, profil);
                var meter = (float)zug.Weg(profil, profil) * laenge;
                var bild = new Fahrbild(weg, laenge, 0.9f, deichsel, Bereich(true), Bereich(false), 0.87f * 19 / 60, 0.87f * 19, 1 / 60f, false);
                stand = Karrenblende.Fahren(stand, zug, meter, typ, 0, [null], bild, false, i == 0, true, _ => true).Fahrt;
                Pruefe.Gleich(Karrenphase.Heim, stand.Phase, $"Bild {i}");
                if (i == 0) Pruefe.Wahr(stand.Deckkraft < 0.1f && Math.Abs(stand.Meter - meter) < 0.5f, $"beginnt mit Deckkraft {stand.Deckkraft:0.00} bei {stand.Meter:0.0} statt {meter:0.0} m");
                if (vorher is { } v) Pruefe.Wahr(stand.Meter <= v && v - stand.Meter < 0.6f, $"Bild {i}: {v:0.00} -> {stand.Meter:0.00} m");
                vorher = stand.Meter;
            }
            Pruefe.Wahr(stand.Deckkraft >= 1f, "nach einer Sekunde ganz zu sehen");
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
                    Pruefe.Wahr(bis - von + new Marktsteuerung<object>(Nord).Vorlauf(null) < Marktsteuerung<object>.GebuchtHoechstens, $"{typ}: {bis - von:0} Minuten und der Vorlauf");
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
                    if (s.GibtAuf(ich, true, erste.Von + t)) return (t, null);
                    if (s.DarfAusfahren(ich)) return (null, t);
                }
                return (null, null);
            }
            Pruefe.Gleich(((double?)Marktsteuerung<object>.GebuchtHoechstens, (double?)null), Warten(60), "lückenlos");
            var mitLuecke = Warten(erste.Bis - erste.Von + Marktsteuerung<object>.GebuchtVorher + 10);
            // Nur die Sperre zählt: Ein anderer rangiert, das zählt nicht; eine Lücke stellt die Uhr zurück
            var (uhr, parkt) = (new Marktsteuerung<object>(Nord), new object());
            void Bild(double t, bool gesperrt)
            {
                uhr.KernBeginnt();
                if (gesperrt) uhr.GebuchtMelden(uhr, bahn, erste.Von);
                uhr.KernFertig(t, 20);
                uhr.Bild(parkt, new(Parkphase.Stand, 0, false, 0f, null));
            }
            foreach (var (t, gesperrt, erwartet) in new[] { (0.0, false, false), (300, false, false), (301, true, false), (540, true, false), (541, true, true), (542, false, false), (543, true, false), (782, true, false), (783, true, true) })
            {
                Bild(t, gesperrt);
                Pruefe.Gleich(erwartet, uhr.GibtAuf(parkt, true, t), $"Minute {t}");
            }
            Pruefe.Wahr(mitLuecke.Auf is null && mitLuecke.Los <= erste.Bis - erste.Von + 2, $"mit Lücke: los nach {mitLuecke.Los:0} Minuten");
        }),
    };
}
