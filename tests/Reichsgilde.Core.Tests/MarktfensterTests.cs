using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Regeln 2 bis 5 der Marktbuchungen auf der <see cref="Ringpruefkarte"/>, an einzelnen Fahrten nachgerechnet: Belegung der engen Straßen, Rangierbereich, Gegenverkehr, Hintereinander und
/// Ring. Trockener Fahrweg (Faktor 1), Tempo aus den Daten. Die Sollwerte stammen aus einer unabhängigen Rechnung (Marktmodul, Fassung 6).
/// </summary>
static class MarktfensterTests
{
    static readonly Lazy<Stadtkarte> Pruefkarte = new(() => Ringpruefkarte.Karte);
    static readonly Lazy<Marktring> Ring = new(() => Marktring.Fuer(Pruefkarte.Value)!);
    static readonly Lazy<Marktwege> Wege = new(() => Marktwege.Fuer(Pruefkarte.Value, Karrennetz.Von(Pruefkarte.Value, marktlinien: true, alleWege: true))!);
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft()));

    const int Nord = 0, Sued = 1, West = 2;

    static double Q(Karrenklasse art) => 1 / Daten.Value.Logistik.Karren[Karrenmasse.Typ(art)].MeterJeMinute;

    static Marktfenster Fenster(Strassenteil t, Karrenklasse art, double anker) =>
        Marktbuchungen.Fenster(t, Q(art), anker, Karrenmasse.Von(art), Ring.Value.Rangierbereich(t.Anschluss));

    /// <summary>Handkarren zum bzw. vom Stellplatz, auf einer dieser Bahnen.</summary>
    static Marktfenster Hand(int a, bool hinein, double minute, Stellplatzbahn? bahn = null, bool hof = false)
    {
        var platz = Ring.Value.Stellplatz(a);
        var b = bahn ?? (hinein ? platz.Hinein : platz.Hinaus);
        return Fenster(new Strassenteil(a, hinein, b.Tiefe, platz.Rangierbereich, bahn is null, 0, 0, b.Laenge, b.ImRangierbereich, 0, hof) { AmStellplatz = true }, Karrenklasse.Handkarren, minute);
    }

    static Hofbahnen Hof(int a, double x, double z) => Ring.Value.Stellplatz(a).Hoefe.Single(h => h.Hof.Abstand(new Kartenort(x, z)) < 0.1);

    /// <summary>Pferdewagen von außen bzw. nach außen, <paramref name="kante"/> Minute an der Platzkante.</summary>
    static Marktfenster Pferd(int a, bool hinein, Karrenklasse art, double kante)
    {
        var r = Ring.Value;
        var b = hinein ? r.Bewegung(art, a, 0, -1) : r.Bewegung(art, -1, 0, a);
        var k = hinein ? b.KanteHinein : b.KanteHinaus;
        double Bis(double tiefe) => Math.Abs(r.MeterInTiefe(b.Ganz, a, tiefe, hinein) - k);
        return Fenster(new Strassenteil(a, hinein, r.Tiefe(a), 0, true, 0, 0, Bis(r.Tiefe(a)), Bis(r.Rangierbereich(a)), 0, false) { AmRing = true }, art, kante);
    }

    /// <summary>Mehr als einen Meter innerhalb des Pflasters (Köln: nicht gedreht).</summary>
    static bool AufDemPlatz(Kartenort p) =>
        Math.Abs(p.X - Ring.Value.Platz.Punkt[0]) < Ring.Value.HalbQuer - 1 && Math.Abs(p.Z - Ring.Value.Platz.Punkt[1]) < Ring.Value.HalbLaengs - 1;

    static bool Geht(Marktfenster a, Marktfenster b) => Marktfenster.Vertragen(a, b, 0, Ring.Value.Rangierbereich);

    /// <summary>Alle Minuten von bis, zu denen <paramref name="fahrt"/> zu allen <paramref name="andere"/> passt, als Bereiche.</summary>
    static string Frei(int von, int bis, Func<int, Marktfenster> fahrt, params Marktfenster[] andere)
    {
        var teile = new List<string>();
        int? ab = null;
        for (var t = von; t <= bis + 1; t++)
        {
            var frei = t <= bis && andere.All(b => Geht(b, fahrt(t)));
            if (frei) ab ??= t;
            else if (ab is { } a)
            {
                teile.Add(a == t - 1 ? $"{a}" : $"{a}-{t - 1}");
                ab = null;
            }
        }
        return string.Join(", ", teile);
    }

    static void Nah(double soll, double ist, string was, double spielraum = 0.15) =>
        Pruefe.Wahr(Math.Abs(soll - ist) <= spielraum, $"{was}: soll {soll}, ist {ist:0.00}");

    static (double, double) Verboten(Karrenklasse a, int von, int halt, Karrenklasse b, int bvon, int bhalt, int nr)
    {
        var s = Ring.Value.Sperren(Ring.Value.Bewegung(a, von, halt, -1), 1 / Q(a), Ring.Value.Bewegung(b, bvon, bhalt, -1), 1 / Q(b))[nr];
        // ganze Minuten Abstand, die verboten sind: echt zwischen Von − 1 und Bis + 1
        return (Math.Floor(s.Von - 1) + 1, Math.Ceiling(s.Bis + 1) - 1);
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Marktfenster: Regel 4 gilt nur auf einem gemeinsamen Stück – wer weiter draußen abbiegt, hält einen Handkarren vom Hof nicht auf", () =>
        {
            var r = Ring.Value.Rangierbereich(Nord);
            // der Handkarren kommt erst einen Meter vor dem Rangierbereich dazu, der Pferdekarren fährt von außen nur bis 20 m vor die Kante
            var hand = Fenster(new Strassenteil(Nord, true, r + 1, r, false, 0, 0, 8, 7, 0, true) { AmStellplatz = true }, Karrenklasse.Handkarren, 100);
            Marktfenster Pferdekarren(double minute, double bis) =>
                Fenster(new Strassenteil(Nord, true, Ring.Value.Tiefe(Nord), bis, true, 0, 0, Ring.Value.Tiefe(Nord) - bis, 0, 0, false), Karrenklasse.Pferdekarren, minute);
            for (var t = 80; t <= 120; t++)
                Pruefe.Wahr(Geht(hand, Pferdekarren(t, 20)) && Geht(Pferdekarren(t, 20), hand), $"{t}: kein gemeinsames Stück");
            // mit einem gemeinsamen Stück gilt die Regel
            Pruefe.Wahr(Enumerable.Range(80, 41).Any(t => !Geht(hand, Pferdekarren(t, r))), "gemeinsames Stück");
        }),

        ("Marktfenster: so lange belegt ein Handkarren am Stellplatz enge Straße und Rangierbereich – von außen, aus der Seitenstraße und vom Hof", () =>
        {
            void Pruefen(string was, int a, Stellplatzbahn? hinein, Stellplatzbahn? hinaus, bool hof, double strasse, double rangier, double rangierAb, double strasseAb)
            {
                var (f, g) = (Hand(a, true, 0, hinein, hof), Hand(a, false, 0, hinaus, hof));
                Nah(strasse, -f.Von, was + ", Straße vor der Ankunft");
                Nah(rangier, -f.RangierVon!.Value, was + ", Rangierbereich vor der Ankunft");
                Nah(rangierAb, g.RangierBis!.Value, was + ", Rangierbereich ab der Abfahrt");
                Nah(strasseAb, g.Bis, was + ", Straße ab der Abfahrt");
                Pruefe.Gleich((0.0, 0.0), (f.Bis, g.Von));
            }
            Pruefen("Rheingasse Nord", Nord, null, null, false, 48.5, 15.4, 18.0, 51.4);
            Pruefen("Rheingasse Süd", Sued, null, null, false, 32.4, 16.6, 20.9, 37.0);
            Pruefen("Malzbüchel", West, null, null, false, 33.1, 16.4, 19.4, 36.0);
            var (n, s) = (Ring.Value.Stellplatz(Nord).Seitenstrasse!, Ring.Value.Stellplatz(Sued).Seitenstrasse!);
            Pruefen("Bayenstraße", Nord, n.Hinein, n.Hinaus, false, 37.1, 15.4, 18.0, 41.5);
            Pruefen("Kartäuserwall", Sued, s.Hinein, s.Hinaus, false, 23.4, 16.7, 20.9, 24.1);
            foreach (var (a, x, z, m1, m2, m3, m4) in new[]
                     {
                         (Nord, 35.5, 68.0, 28.7, 19.0, 20.1, 28.0), (Nord, 35.5, 70, 26.4, 19.0, 20.4, 26.0), (Nord, 35.5, 72, 24.1, 19.0, 21.0, 24.2), (Nord, 35.5, 74, 21.8, 19.0, 22.3, 22.7),
                         (West, 4.5, 111.5, 25.0, 17.6, 20.8, 25.8), (West, 6.5, 111.5, 22.7, 17.6, 20.8, 23.5), (West, 8.5, 111.5, 20.4, 17.6, 20.9, 21.3),
                     })
                Pruefen($"Hof {x}/{z}", a, Hof(a, x, z).Hinein, Hof(a, x, z).Hinaus, true, m1, m2, m3, m4);
        }),

        ("Marktfenster: Rheingasse Nord, ein Handkarren steht 600 bis 620 – der nächste von außen frühestens 721, bei Abfahrt 700 erst 801", () =>
        {
            Pruefe.Gleich("721-900", Frei(621, 900, t => Hand(Nord, true, t), Hand(Nord, true, 600), Hand(Nord, false, 620)));
            Pruefe.Gleich("801-900", Frei(701, 900, t => Hand(Nord, true, t), Hand(Nord, true, 600), Hand(Nord, false, 700)));
            var (hin, heim) = (Hand(Nord, true, 600, Hof(Nord, 35.5, 68).Hinein, true), Hand(Nord, false, 620, Hof(Nord, 35.5, 68).Hinaus, true));
            Pruefe.Gleich("678-900", Frei(621, 900, t => Hand(Nord, true, t, Hof(Nord, 35.5, 68).Hinein, true), hin, heim), "vom selben Hof");
            Pruefe.Gleich("698-900", Frei(621, 900, t => Hand(Nord, true, t), hin, heim), "von außen nach dem Karren vom Hof");
            var seite = Ring.Value.Stellplatz(Nord).Seitenstrasse!;
            Pruefe.Gleich("700-900", Frei(621, 900, t => Hand(Nord, true, t, seite.Hinein), Hand(Nord, true, 600, seite.Hinein), Hand(Nord, false, 620, seite.Hinaus)), "Bayenstraße");
        }),

        ("Marktfenster: Pferdewagen neben einem Handkarren (steht 600 bis 620) – hinein und hinaus nur, wenn der Rangierbereich frei ist", () =>
        {
            var hand = new[] { Hand(Nord, true, 600), Hand(Nord, false, 620) };
            Pruefe.Gleich("500-573, 731-800", Frei(500, 800, t => Pferd(Nord, true, Karrenklasse.Pferdekarren, t), hand), "Pferdekarren hinein");
            Pruefe.Gleich("642-800", Frei(520, 800, t => Pferd(Nord, false, Karrenklasse.Pferdekarren, t), hand), "Pferdekarren hinaus"); // gerechnet 643 (großer Wagen 642): beide liegen um Millimeter an der Grenze einer Minute
            Pruefe.Gleich("500-575, 611, 708-800", Frei(500, 800, t => Pferd(Nord, true, Karrenklasse.GrosserWagen, t), hand), "großer Wagen hinein");
            Pruefe.Gleich("500-509, 603, 641-800", Frei(500, 800, t => Pferd(Nord, false, Karrenklasse.GrosserWagen, t), hand), "großer Wagen hinaus");
        }),

        ("Marktfenster: Gegenverkehr und Hintereinander in der engen Straße", () =>
        {
            var hinaus = Pferd(Nord, false, Karrenklasse.Pferdekarren, 600);
            Nah(598.8, hinaus.Von, "belegt ab");
            Nah(665.3, hinaus.Bis, "belegt bis");
            Pruefe.Gleich("702-800", Frei(600, 800, t => Pferd(Nord, true, Karrenklasse.GrosserWagen, t), hinaus));
            Pruefe.Gleich("715-800", Frei(600, 800, t => Hand(Nord, true, t), hinaus));
            Pruefe.Gleich("613-700", Frei(600, 700, t => Pferd(Nord, true, Karrenklasse.GrosserWagen, t), Pferd(Nord, true, Karrenklasse.Pferdekarren, 600)), "dahinter");
        }),

        ("Marktfenster: Ring – verbotene Abstände zweier Pferdewagen", () =>
        {
            var (g, p) = (Karrenklasse.GrosserWagen, Karrenklasse.Pferdekarren);
            Pruefe.Gleich((-111.0, -90.0), Verboten(g, Nord, 0, g, Nord, 1, 0));
            Pruefe.Gleich((-15.0, 8.0), Verboten(g, Nord, 0, g, Nord, 1, 1));
            Pruefe.Gleich((84.0, 106.0), Verboten(g, Nord, 0, g, Nord, 1, 2));
            Pruefe.Gleich((-55.0, -30.0), Verboten(p, West, 0, g, Nord, 3, 0));
        }),

        ("Marktwege: Pferdekarren vom Hof 35,5/74 und auf der Durchfahrt vom Hof 35,5/68 nach Norden – Meter und Fenster wie gerechnet", () =>
        {
            var art = Karrenklasse.Pferdekarren;
            var hof = new Kartenort(35.5, 74);
            Strassenteil Teil(Platzfahrt f) => f.Teile.Single(t => t.Anschluss == Nord);
            var (hin, heim) = (Wege.Value.Fahrt(Fahrort.VomHof((hof, hof)), Fahrort.AmHalt(0), art)!, Wege.Value.Fahrt(Fahrort.AmHalt(2), Fahrort.VomHof((hof, hof)), art)!);
            var (f, g) = (Fenster(Teil(hin), art, 600), Fenster(Teil(heim), art, 600));
            foreach (var (soll, ist, was) in new[]
                     {
                         (574.9, f.Von, "hinein, Straße ab"), (608.2, f.Bis, "hinein, Straße bis"), (582.7, f.RangierVon!.Value, "hinein, Rangierbereich ab"), (610.8, f.RangierBis!.Value, "hinein, Rangierbereich bis"),
                         (598.8, g.Von, "hinaus, Straße ab"), (632.8, g.Bis, "hinaus, Straße bis"), (596.2, g.RangierVon!.Value, "hinaus, Rangierbereich ab"), (624.3, g.RangierBis!.Value, "hinaus, Rangierbereich bis"),
                     })
                Nah(soll, ist, was, 0.4);

            // Durchfahrt nach Norden: nur ein Stück der engen Straße
            var ab = new Kartenort(35.5, 68);
            var markt = Pruefkarte.Value.Marktplaetze.Single(m => m.Kennung == "MarktNord");
            var weg = Wege.Value.Fahrt(Fahrort.VomHof((ab, ab)), Fahrort.Handelsort(markt, null), art)!;
            Pruefe.Gleich((-1, -1, true), (weg.Von, weg.Nach, weg.Buchen), "nicht über den Platz, aber gebucht");
            var d = Fenster(Teil(weg), art, 600);
            Nah(596.1, d.Von, "Durchfahrt ab");
            Nah(639.9, d.Bis, "Durchfahrt bis");
            Pruefe.Gleich("520-589, 676-760", Frei(520, 760, t => Pferd(Nord, true, Karrenklasse.GrosserWagen, t), d));
        }),

        ("Marktwege: Höfe an der engen Straße – Meter der Pferdewagen bis zur Platzkante und zurück", () =>
        {
            foreach (var (a, x, z, p1, r1, p2, r2, g1, s1, g2, s2) in new[]
                     {
                         (Nord, 35.5, 68.0, 18.13, 10.93, 19.44, 10.77, 18.06, 10.93, 19.50, 10.77), (Nord, 35.5, 70, 16.13, 11.03, 17.44, 10.98, 16.06, 10.98, 17.50, 10.97),
                         (Nord, 35.5, 72, 14.75, 11.20, 16.27, 11.21, 14.63, 11.19, 16.37, 11.23), (Nord, 35.5, 74, 14.75, 11.20, 16.27, 11.21, 14.63, 11.19, 16.37, 11.23),
                         (West, 4.5, 111.5, 17.46, 13.37, 17.05, 12.51, 17.44, 13.34, 17.09, 12.54), (West, 6.5, 111.5, 15.46, 13.36, 15.05, 12.65, 15.44, 13.39, 15.09, 12.64),
                         (West, 8.5, 111.5, 13.46, 13.46, 13.05, 13.05, 13.44, 13.44, 13.09, 13.09),
                     })
                foreach (var (art, m1, q1, m2, q2) in new[] { (Karrenklasse.Pferdekarren, p1, r1, p2, r2), (Karrenklasse.GrosserWagen, g1, s1, g2, s2) })
                {
                    var hof = Fahrort.VomHof((new Kartenort(x, z), new Kartenort(x, z)));
                    // je Halt die Fahrt, die über diese Straße kommt
                    var hin = Enumerable.Range(0, 4).SelectMany(h => Wege.Value.Fahrt(hof, Fahrort.AmHalt(h), art)!.Teile.Where(t => t.Anschluss == a && t.AmRing)).First();
                    var heim = Enumerable.Range(0, 4).SelectMany(h => Wege.Value.Fahrt(Fahrort.AmHalt(h), hof, art)!.Teile.Where(t => t.Anschluss == a && t.AmRing)).First();
                    Nah(m1, hin.Meter, $"{x}/{z} {art} hinein", 0.3);
                    Nah(q1, hin.ImRangierbereich, $"{x}/{z} {art} hinein, Rangierbereich", 0.3);
                    Nah(m2, heim.Meter, $"{x}/{z} {art} hinaus", 0.3);
                    Nah(q2, heim.ImRangierbereich, $"{x}/{z} {art} hinaus, Rangierbereich", 0.3);
                }
        }),

        ("Marktwege: Handkarren fahren nie über den Platz und kommen zu keinem anderen Markt darüber; kein Weg zum Heumarkt wird auf die alten Halteplätze geführt", () =>
        {
            var karte = Pruefkarte.Value;
            var platz = karte.Marktplaetze.Single(m => m.Katalog == Stadtkarte.MarktringKatalog);
            var hoefe = new[] { new Kartenort(35.5, 68), new Kartenort(35.5, 74), new Kartenort(4.5, 111.5), new Kartenort(8.5, 111.5) };
            foreach (var hof in hoefe)
            {
                var von = Fahrort.VomHof((hof, hof));
                foreach (var markt in karte.Marktplaetze)
                {
                    if (markt == platz) continue;
                    var weg = Wege.Value.Fahrt(von, Fahrort.Handelsort(markt, null), Karrenklasse.Handkarren);
                    Pruefe.Wahr(weg is { Von: -1, Nach: -1 }, $"{hof.X}/{hof.Z} nach {markt.Name}");
                    Pruefe.Wahr(weg!.Punkte.All(p => !AufDemPlatz(p)), $"{hof.X}/{hof.Z} nach {markt.Name}: ein Punkt liegt auf dem neuen Platz");
                }
                foreach (var h in Wege.Value.Halte((hof, hof), Karrenklasse.Handkarren))
                {
                    Pruefe.Gleich(h.Hin.Von, h.Zurueck.Nach, "zurück auf derselben Straße");
                    Pruefe.Gleich(h.Halt - Marktring.LangeHalte, h.Hin.Von);
                    Pruefe.Wahr(h.Hin.Punkte[^1].Abstand(Ring.Value.Stellplatz(h.Hin.Von).Punkt) < 0.01, "endet am Stellplatz");
                }
            }
        }),
    };
}
