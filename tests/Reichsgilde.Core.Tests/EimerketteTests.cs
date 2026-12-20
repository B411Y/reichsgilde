using System.Text.Json.Nodes;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Entwickler;
using Reichsgilde.Core.Gefahren;
using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Mehrspieler;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

static class EimerketteTests
{
    private static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusJson(File.ReadAllText(Datenpfad.Wirtschaft())));
    private static EimerketteDaten Werte => Daten.Value.Blitz!.Eimerkette!;
    private static readonly Hausflaeche Haus = new(0, 0, 4, 4, 0);

    private static Kartengebaeude Brunnen(string id, double x, double z, double grad = 0, double massstab = 1) => new()
    {
        Kennung = id, Katalog = "ziehbrunnen", Punkt = new[] { x, z }, Drehung = grad, Massstab = massstab,
        Baustein = new() { Kennung = "ziehbrunnen", Art = Bausteinart.Sonderbau, Groesse = new[] { 2.4, 2.1 } },
    };

    private static Loeschplan Gerade(double meter, double breite = 3, EimerketteDaten? daten = null)
    {
        var karte = new Stadtkarte { Wege = { new() { Breite = breite, Linie = { new double[] { 0, 0 }, new double[] { 0, meter } } } } };
        var q = new Wasserquelle(Wasserquellenart.Marktbrunnen, "Markt", 0, new(0, meter));
        return new Loeschweg(karte, daten ?? Werte).Aufstellen(q, new() { q.Ort, new(0, 0) });
    }

    internal static (Simulation, Konto) Partie(string karte = "greybox", bool sprungSicher = false, bool alteDaten = false)
    {
        var json = File.ReadAllText(Datenpfad.Wirtschaft());
        if (alteDaten)
        {
            var alt = JsonNode.Parse(Eimerkettenmessung.OhneKette(json))!;
            alt["version"] = 108;
            json = alt.ToJsonString();
        }
        if (sprungSicher) json = json.Replace("\"chanceJeStunde\": 0.15", "\"chanceJeStunde\": 1");
        var daten = Wirtschaftsdaten.AusJson(json);
        var (sim, spieler) = Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Zufallsstartwert = 1400, Siegbedingung = Siegbedingung.Endlos },
            daten, new NeuePartie(), karte: Stadtkarte.AusDatei(Datenpfad.Karte(karte)));
        sim.EntwicklerErlaubt = true;
        return (sim, spieler);
    }

    internal static void Blitz(Simulation sim, Konto spieler, string ziel)
    {
        var e = sim.Bote.SofortAusfuehren(spieler, new EntwicklerBlitz(ziel));
        Pruefe.Wahr(e.Erfolg, e.Meldung);
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Eimerkette: gleich lange Wege nach Kartenkennung, unabhängig von der Reihenfolge, Entnahme an gedrehtem Anker", () =>
        {
            var karte = new Stadtkarte { Gebaeude = { Brunnen("B", 15, 0, 270), Brunnen("A", -15, 0, 90) } };
            for (int i = 0; i < 2; i++)
            {
                var k = new Loeschweg(karte, Werte).Suchen(Haus)!;
                Pruefe.Gleich("A", k.Quelle.Kennung);
                Pruefe.Ungefaehr(-13.7, k.Quelle.Ort.X, 1e-8);
                Pruefe.Ungefaehr(-3.6, k.Weg[^1].X, 1e-8);
                Pruefe.Gleich(1, k.Traeger, "ein Läufer für Leergut");
                karte.Gebaeude.Reverse();
            }
        }),

        ("Eimerkette: am halbgroßen Ziehbrunnen bleibt der Schöpfplatz außerhalb der Grundfläche", () =>
        {
            var karte = new Stadtkarte { Gebaeude = { Brunnen("Klein", 0, -12, massstab: 0.5) } };
            var k = new Loeschweg(karte, Werte).Suchen(Haus)!;
            Pruefe.Gleich("Klein", k.Quelle.Kennung);
            Pruefe.Ungefaehr(-12 + 2.1 / 2 * 0.5 + 0.22 + 0.03, k.Quelle.Ort.Z, 1e-8);
        }),

        ("Eimerkette: nachts sperrt das geschlossene Tor den einzigen Weg zur Quelle", () =>
        {
            var karte = new Stadtkarte
            {
                Gebaeude = { Brunnen("Innen", 0, -32) },
                Mauern = { new() { Geschlossen = true, Linie = { new double[] { -22, -54 }, new double[] { 22, -54 },
                    new double[] { 22, -10 }, new double[] { -22, -10 } },
                    Tore = { new() { Name = "Südtor", Punkt = new double[] { 0, -10 }, SchliesstNachts = true } } } },
            };
            Pruefe.Wahr(new Loeschweg(karte, Werte, toreZu: false).Suchen(Haus) != null, "tagsüber durch das Tor");
            Pruefe.Wahr(new Loeschweg(karte, Werte, toreZu: true).Suchen(Haus) == null, "nachts kein Durchgang");
        }),

        ("Eimerkette: eine offene Klappbrücke unterbricht den Weg über den Rhein", () =>
        {
            var karte = new Stadtkarte
            {
                Wasser = { new() { Art = "fluss", Name = "Rhein", Breite = 40, Linie = new() { new double[] { 0, -70 }, new double[] { 0, 70 } } } },
                Wege = { new() { Klasse = Wegklasse.Haupt, Breite = 6, Linie = { new double[] { -60, 0 }, new double[] { 60, 0 } } } },
            };
            karte.KlappbrueckeSetzen("Rhein");
            var b = karte.Wasserplan.Bruecken.Single();
            Pruefe.Wahr(b.Durchfahrt > 0, "Klappbrücke");
            Pruefe.Wahr(new Loeschweg(karte, Werte, klappeOffen: false).Frei(b.Anfang, b.Ende), "Deck begehbar");
            Pruefe.Wahr(!new Loeschweg(karte, Werte, klappeOffen: true).Frei(b.Anfang, b.Ende), "Durchfahrt offen");
        }),

        ("Eimerkette: gedrehter Markt mit freiem Pflaster und genau einem Schöpfplatz vorn", () =>
        {
            var karte = new Stadtkarte { Gebaeude = { new() { Kennung = "Platz", Katalog = "markt", Punkt = new double[] { -18, 0 }, Drehung = 90 } } };
            var weg = new Loeschweg(karte, Werte);
            var quelle = weg.Quellen().Single();
            Pruefe.Gleich((Wasserquellenart.Marktbrunnen, "Platz", 0), (quelle.Art, quelle.Kennung, quelle.Kantenindex));
            Pruefe.Wahr(quelle.Ort.Abstand(new(-16.7, 0)) < 1e-8, "Wasser_Entnahme liegt 1,30 m östlich der Mitte");
            Pruefe.Gleich(quelle.Ort, weg.Suchen(Haus)!.Weg[0]);
            Pruefe.Wahr(!weg.Frei(new(-18, 1.15), new(-18, 1.15), 0), "halbe Breite 1,20 m sperrt");
            Pruefe.Wahr(weg.Frei(new(-16.9, -2), new(-16.9, 2), 0), "Pflaster vor der halben Tiefe 1,05 m ist frei");
        }),

        ("Eimerkette: um die Mauer herum, ein längerer Luftweg gewinnt gegen den Umweg", () =>
        {
            var karte = new Stadtkarte
            {
                Gebaeude = { Brunnen("Nah", 0, -12) },
                Mauern = { new() { Linie = { new double[] { -12, -6 }, new double[] { 12, -6 } } } },
            };
            var umweg = new Loeschweg(karte, Werte).Suchen(Haus)!;
            Pruefe.Wahr(umweg.Weg.Any(p => Math.Abs(p.X) > 12), "kein Durchgang durch die Mauer");
            karte.Gebaeude.Add(Brunnen("Frei", 0, 20, 180));
            Pruefe.Gleich("Frei", new Loeschweg(karte, Werte).Suchen(Haus)!.Quelle.Kennung);
        }),

        ("Eimerkette: ohne Quelle oder bei ringsum gesperrtem Wasser kein erfundener Ersatz", () =>
        {
            var karte = new Stadtkarte();
            Pruefe.Wahr(new Loeschweg(karte, Werte).Suchen(Haus) is null, "ohne Quelle");
            karte.Gebaeude.Add(Brunnen("Zu", 0, -20));
            karte.Mauern.Add(new() { Geschlossen = true, Linie = { new double[] { -6, -26 }, new double[] { 6, -26 },
                new double[] { 6, -14 }, new double[] { -6, -14 } } });
            Pruefe.Wahr(new Loeschweg(karte, Werte).Suchen(Haus) is null, "umschlossen");
        }),

        ("Eimerkette: Rhein, trockene nahe Uferseite statt Brückendeck", () =>
        {
            var karte = new Stadtkarte
            {
                Wasser = { new() { Art = "fluss", Name = "Rhein", Breite = 14, Linie = new() { new double[] { 22, -50 }, new double[] { 22, 50 } } } },
                Wege = { new() { Breite = 5, Linie = { new double[] { 0, 0 }, new double[] { 45, 0 } } } },
            };
            var k = new Loeschweg(karte, Werte).Suchen(Haus)!;
            Pruefe.Gleich((Wasserquellenart.Ufer, "Rhein"), (k.Quelle.Art, k.Quelle.Kennung));
            var p = k.Quelle.Ort;
            Pruefe.Wahr(p.X is > 14 and < 15 && Math.Abs(p.Z) > 2.5, "neben der Brücke am nahen Ufer");
            Pruefe.Wahr(!karte.Gelaendeform.Wasser.IstWasser(p.X, p.Z), "trockene Füße");
        }),

        ("Eimerkette: eine Reihe mit 19 Plätzen auf 25,2 m und freier Rückspur auch in der Engstelle", () =>
        {
            var k = Gerade(25.2, 2.1);
            Pruefe.Gleich((19, 1), (k.Plaetze.Count, k.Traeger));
            for (int i = 0; i < k.Plaetze.Count; i++)
            {
                var p = k.Plaetze[i];
                Pruefe.Ungefaehr(0.9, p.Voll.Abstand(p.Leer), 1e-9);
                if (i > 0) Pruefe.Ungefaehr(1.4, p.Voll.Abstand(k.Plaetze[i - 1].Voll), 1e-9);
            }
            var vorher = Gerade(25.2, daten: Werte with { Abstand = 1.05, AbstandMin = 0.8, AbstandMax = 1.2 });
            Pruefe.Gleich(25, vorher.Plaetze.Count);
            var geladen = Loeschplan.Laden(vorher.Sichern(), Werte);
            Pruefe.Wahr(vorher.Plaetze.SequenceEqual(geladen.Plaetze), "laufender Einsatz behält seine Standplätze");
            var eng = Gerade(25.2, 2.09);
            Pruefe.Gleich(19, eng.Plaetze.Count);
            Pruefe.Gleich(eng.Quelle.Ort, eng.Plaetze[0].Voll);
            Pruefe.Gleich(eng.Weg[^1], eng.Plaetze[^1].Voll);
            Pruefe.Ungefaehr(25.2, eng.Traegerweg, 1e-9);
        }),

        ("Eimerkette: ein bis vier Leergutläufer, Weg und Umlauf begrenzen die Löschwirkung", () =>
        {
            var nah = Gerade(12.6);
            var weit = Gerade(70.2);
            Pruefe.Gleich((1, 2, 3, 4), (nah.Traeger, Gerade(36).Traeger, weit.Traeger, Gerade(105).Traeger));
            Pruefe.Ungefaehr(2 * 12.6 / 2.6 + 4, nah.Lieferabstand, 1e-9);
            Pruefe.Ungefaehr((2 * 70.2 / 2.6 + 4) / 3, weit.Lieferabstand, 1e-9);
            Pruefe.Gleich(0, nah.Eimer(Werte.AufbauMinuten - 1));
            Pruefe.Gleich(1, nah.Eimer(Werte.AufbauMinuten));
            Pruefe.Wahr(nah.Loeschdauer(180, 60) < weit.Loeschdauer(180, 60) && weit.Loeschdauer(180, 60) < 180, "schneller gelöscht");
            Pruefe.Gleich(60, nah.Loeschdauer(60, 60));
        }),

        ("Eimerkette: früherer Teilweg wird vom gespeicherten Wasserort aus durchgehend besetzt", () =>
        {
            var alt = Gerade(38);
            var stand = (alt with { Plaetze = alt.Plaetze.Skip(12).ToArray() }).Sichern();
            var neu = Loeschplan.Laden(stand, Werte);
            Pruefe.Gleich(alt.Quelle.Ort, neu.Plaetze[0].Voll);
            Pruefe.Gleich(alt.Weg[^1], neu.Plaetze[^1].Voll);
            Pruefe.Gleich(alt.Plaetze.Count, neu.Plaetze.Count);
            Pruefe.Gleich(2, neu.Traeger);
            Pruefe.Wahr(alt.Weg.SequenceEqual(neu.Weg), "keine neue Wegsuche");
        }),

        ("Eimerkette: geänderte Daten steuern Aufstellung, Lieferung und Löschwirkung", () =>
        {
            var daten = Werte with { PlaetzeJeReihe = 5, Abstand = 1, AufbauMinuten = 30, TraegerMin = 3, TraegerMax = 3,
                SchwallSekunden = 3, TempoVoll = 1, TempoLeer = 2, UmlaufSekunden = 6, MinutenJeEimer = 2 };
            var plan = Gerade(14, daten: daten);
            Pruefe.Gleich((15, 3), (plan.Plaetze.Count, plan.Traeger));
            Pruefe.Ungefaehr((14 + 6) / 3.0, plan.Lieferabstand, 1e-10);
            Pruefe.Gleich((0, 1, 1, 2), (plan.Eimer(29), plan.Eimer(30), plan.Eimer(38), plan.Eimer(39)));
            var einfach = plan with { Daten = daten with { MinutenJeEimer = 1 } };
            Pruefe.Wahr(plan.Loeschdauer(180, 60) < einfach.Loeschdauer(180, 60), "mehr Wirkung je Eimer");
            var fehler = new List<string>();
            (daten with { TempoVoll = 0, TraegerMin = 4, AbstandMax = 0.5 }).Pruefen(fehler);
            Pruefe.Gleich(3, fehler.Count);
        }),

        ("Eimerkette: Version 108 ohne Abschnitt lässt den gewürfelten Brand und seine Schwere unverändert", () =>
        {
            var (sim, spieler) = Partie(alteDaten: true);
            var blitz = sim.Wirtschaft!.Blitz;
            Pruefe.Wahr(blitz.Daten!.Eimerkette == null, "kein Vorgabewert für Altdaten");
            Blitz(sim, spieler, "haus");
            var e = blitz.Einschlaege.Single();
            var wurf = new Zufallsquelle(Reichsgilde.Core.Dynastie.Zugwuerfel.Mischen(1400, 0, 0x426C69) ^ 0x5bd1e995);
            var dauer = 60 + wurf.Next(121);
            Pruefe.Gleich((long)dauer, e.BrandEnde - e.Minute);
            Pruefe.Ungefaehr(blitz.Schwere(dauer), e.Schwere, 1e-12);
            Pruefe.Wahr(e.Kette == null && !blitz.Eimerketten.Any(), "keine Kette am erreichbaren Haus");
            var (geladen, _) = Speicherung.Laden(Speicherung.Speichern(sim, spieler, DateTime.UnixEpoch));
            Pruefe.Wahr(geladen.Wirtschaft!.Blitz.Daten!.Eimerkette == null, "auch nach dem Laden keine neue Regel");
        }),

        ("Eimerkette: Blitz auf eine Werkstatt löst Löschkette und Reparatur aus", () =>
        {
            var (sim, spieler) = Partie();
            var w = sim.Wirtschaft!;
            var werkstatt = w.Betriebe.First(b => b.Konto == spieler && b.IstWerkstatt);
            double schaden = 0;
            w.Blitz.Brandschaden += (_, wert) => schaden += wert;
            Blitz(sim, spieler, "werkstatt");
            var e = w.Blitz.Einschlaege.Single();
            Pruefe.Wahr(e.Ziel.Betrieb == werkstatt && schaden > 0, "Schaden in der eigenen Werkstatt");
            Pruefe.Gleich(e.Ziel.Kennung, w.Blitz.Eimerketten.Single().BrandId);
        }),

        ("Eimerkette: der Wächter verkürzt die bereits gelöschte Dauer und mindert die Schwere um denselben Faktor", () =>
        {
            Blitzeinschlag Lauf(bool waechter)
            {
                var (sim, spieler) = Partie();
                var w = sim.Wirtschaft!;
                w.Betriebe.First(b => b.Konto == spieler && b.IstWerkstatt).Waechter = waechter;
                Blitz(sim, spieler, "werkstatt");
                return w.Blitz.Einschlaege.Single();
            }
            var ohne = Lauf(false);
            var mit = Lauf(true);
            Pruefe.Wahr(ohne.Kette != null && mit.Kette != null && ohne.Schwere > 0, "beide Ketten arbeiten");
            Pruefe.Gleich((long)Math.Round((ohne.BrandEnde - ohne.Minute) * 0.67), mit.BrandEnde - mit.Minute);
            Pruefe.Ungefaehr(ohne.Schwere * 0.67, mit.Schwere, 1e-12);
        }),

        ("Eimerkette: am Jahreswechsel bleibt das Vorjahresfeuer bis zur letzten Minute des Abbaus", () =>
        {
            var (sim, spieler) = Partie();
            var blitz = sim.Wirtschaft!.Blitz;
            while (sim.Zeit.VergangeneMinuten < Spielzeit.MinutenProTag - 5) sim.Tick();
            Blitz(sim, spieler, "haus");
            var k = blitz.Eimerketten.Single(x => x.Start == sim.Zeit.VergangeneMinuten);
            while (sim.Zeit.VergangeneMinuten < k.Ende + Werte.AbbauMinuten - 1) sim.Tick();
            Pruefe.Gleich(Loeschphase.Abbau, blitz.Eimerketten.Single(x => x.Start == k.Start).Phase);
            sim.Tick();
            Pruefe.Wahr(!blitz.Einschlaege.Any(e => e.Minute == k.Start), "Vorjahresbrand nach dem Abbau entfernt");
        }),

        ("Eimerkette: laufender Brand im Spielstand, Abbau ohne Nachschub, alter Stand ohne Kette", () =>
        {
            var (sim, spieler) = Partie(sprungSicher: true);
            var blitz = sim.Wirtschaft!.Blitz;
            Blitz(sim, spieler, "haus");
            var e = blitz.Einschlaege.Single();
            Pruefe.Wahr(e.Kette is not null, "Der Vorplatz vor dem Wohnhaus hält die Ringgasse frei");
            var wurf = new Zufallsquelle(Reichsgilde.Core.Dynastie.Zugwuerfel.Mischen(1400, 0, 0x426C69) ^ 0x5bd1e995);
            var dauer = 60 + wurf.Next(121);
            Pruefe.Wahr(e.BrandEnde - e.Minute < dauer, $"Wasser verkürzt den tatsächlich gewürfelten Brand ({dauer}, Aufbau {e.Kette!.Hilfe?.AufbauMinuten}, Plätze {e.Kette.Plaetze.Count})");
            Pruefe.Gleich((long)e.Kette!.Loeschdauer(dauer, 60), e.BrandEnde - e.Minute);
            Pruefe.Wahr(blitz.Anstehend.Count > 0 && blitz.Anstehend.All(j => j.Minute < e.BrandEnde), "Sprung während des Feuers");
            var k = blitz.Eimerketten.Single();
            Pruefe.Gleich((e.Ziel.Kennung, e.Minute, e.BrandEnde, Loeschphase.Aufbau), (k.BrandId, k.Start, k.Ende, k.Phase));
            while (sim.Zeit.VergangeneMinuten < k.Start + (k.Hilfe?.AufbauMinuten ?? Werte.AufbauMinuten) + 3) sim.Tick();
            var aktiv = blitz.Eimerketten.Single();
            Pruefe.Gleich(Loeschphase.Loeschen, aktiv.Phase);
            var json = Speicherung.Speichern(sim, spieler, DateTime.UnixEpoch);
            var (neu, _) = Speicherung.Laden(json);
            var geladen = neu.Wirtschaft!.Blitz.Eimerketten.Single();
            Pruefe.Wahr(aktiv.Weg.SequenceEqual(geladen.Weg) && aktiv.Plaetze.SequenceEqual(geladen.Plaetze), "derselbe Weg und dieselben Plätze");
            Pruefe.Gleich(aktiv.Geliefert, geladen.Geliefert);
            var alt = JsonNode.Parse(json)!;
            alt["Wirtschaft"]!["Blitz"]!["Einschlaege"]![0]!.AsObject().Remove("Kette");
            var vorher = Speicherung.Laden(alt.ToJsonString()).Item1.Wirtschaft!.Blitz;
            // Beim längeren Aufbau ist der garantierte Übersprung in Minute 60 bereits eingetreten.
            Pruefe.Gleich(blitz.Einschlaege.Count, vorher.Einschlaege.Count);
            Pruefe.Gleich(k.Ende, vorher.Einschlaege.Single(x => !x.IstUebersprung).BrandEnde);
            Pruefe.Wahr(vorher.Einschlaege.Where(x => x.IstUebersprung).All(x => x.Kette == null), "kein Nachschub am Sprungziel");
            Pruefe.Wahr(!vorher.Eimerketten.Any(), "kein rückwirkendes Löschen");
            while (sim.Zeit.VergangeneMinuten < k.Ende + Werte.AbbauMinuten)
            {
                sim.Tick();
                neu.Tick();
                if (sim.Zeit.VergangeneMinuten == k.Ende)
                {
                    Pruefe.Gleich(Loeschphase.Abbau, blitz.Eimerketten.Single().Phase);
                    Pruefe.Gleich(e.Kette!.Eimer(k.Ende - k.Start - 1), blitz.Eimerketten.Single().Geliefert);
                }
            }
            Pruefe.Wahr(!blitz.Eimerketten.Any(), "Kette aufgelöst");
            Pruefe.Wahr(blitz.Einschlaege.Any(j => j.IstUebersprung && j.Kette is null), "keine zweite Kette am Nachbarhaus");
            Pruefe.Gleich(Zustandspruefsumme.Berechnen(sim), Zustandspruefsumme.Berechnen(neu));
        }),

        ("Eimerkette: Brunnen sind selbst ohne Höhenwert kein Blitz- oder Sprungziel, Köln liefert einen echten Weg", () =>
        {
            var (sim, spieler) = Partie("koeln");
            var w = sim.Wirtschaft!;
            w.Karte!.Gebaeude.Add(Brunnen("Probe", 0, 0));
            Pruefe.Wahr(w.Blitz.Ziele().All(z => z.Kennung != "Probe" && w.Karte.GebaeudeMit(z.Kennung)?.Katalog != "markt"), "Brunnen ausgenommen");
            Pruefe.Wahr(!sim.Bote.SofortAusfuehren(spieler, new EntwicklerBlitz("Probe")).Erfolg, "Blitz abgelehnt");
            Blitz(sim, spieler, "Rathaus");
            var k = w.Blitz.Eimerketten.Single();
            Pruefe.Gleich("Rathaus", k.BrandId);
            Pruefe.Wahr(k.Weg.Count >= 2 && k.Weg[0] == k.Quelle.Ort, "Weg vom Wasser bis zur Fassade");
            Pruefe.Wahr(w.Blitz.Anstehend.All(j => j.Kette is null && j.Minute < k.Ende), "keine Kette am Nachbarhaus");
        }),
    };
}
