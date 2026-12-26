using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;
using static StartreihenfolgeTests;

/// <summary>
/// Beim Würfeln um die Startplätze setzen die Rivalen je nach Stärke näher zur Stadtmitte (Nutzer 23.12.2026, <see cref="Startreihenfolge"/>): Leicht wie
/// bisher jede Stelle gleich wahrscheinlich, Normal und Schwer nach dem Weg zum Markt. Es bleibt ein Los, es zählt die Stärke des einzelnen Hauses, und
/// ein Mensch, dessen Platz verfallen ist, wird nie bevorzugt. Speichern und Laden nach jedem Schritt: <see cref="StartreihenfolgeTests.Ablauf"/>.
/// </summary>
static class RivalenStadtmitteTests
{
    static int Minuten(Stadtwirtschaft w, Hausflaeche f) => w.MinutenZurStadtmitte(f)!.Value;

    /// <summary>Die Greybox mit einer Änderung an der Kartendatei.</summary>
    static Stadtkarte Greybox(Action<JsonNode> aendern)
    {
        var karte = JsonNode.Parse(File.ReadAllText(Datenpfad.Karte("greybox")))!;
        aendern(karte);
        return Stadtkarte.AusJson(karte.ToJsonString(), Gebaeudekatalog.AusJson(File.ReadAllText(Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, "katalog.json"))));
    }

    static void MarktNach(JsonNode karte, double x, double z) =>
        karte["gebaeude"]!.AsArray().Single(g => (string?)g!["katalog"] == Stadtkarte.MarktKatalog)!["punkt"] = new JsonArray(x, z);

    /// <summary>Eine Partie auf einer geänderten Karte, beim Setzen: gewürfelt ist schon.</summary>
    static (Stadtwirtschaft W, Konto Spieler) Setzphase(Stadtkarte karte, int startwert, int rivalen, KiStaerke staerke)
    {
        var (sim, spieler) = Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = startwert },
            Daten.Value, new NeuePartie(Rivalen: rivalen, KiStaerke: staerke, Wuerfeln: true), karte: karte);
        Auswuerfeln(sim.Wirtschaft!);
        return (sim.Wirtschaft!, spieler);
    }

    /// <summary>
    /// Das Los dieses Hauses, nachgerechnet: seine eigene Zufallsquelle über den Stellen im Stadtinneren, gleich wahrscheinlich oder nach dem Weg zum Markt.
    /// Ist die gezogene Stelle einem anderen Haus freigehalten, zieht es weiter (bei einem verfallenen Menschen nicht zu prüfen, er darf selbst nicht setzen).
    /// </summary>
    static (Rechteck Ort, int Abgelehnt) Gelost(Stadtwirtschaft w, int startwert, Konto haus, double zug)
    {
        var wahl = w.Bauen.StartwahlVon(haus)!;
        var los = new Zufallsquelle(Zugwuerfel.Mischen(startwert, 0x506C61 + (wahl.WohnhausOffen ? 0 : 1), w.Konten.ToList().IndexOf(haus)));
        var orte = w.Bauen.Startvorrat(wahl.Vorlage, nurInnen: true).ToList();
        var gewichte = Startreihenfolge.Gewichte(orte.Select(o => Minuten(w, w.Bauen.Flaeche(o))).ToList(), zug);
        for (var abgelehnt = 0; ; abgelehnt++)
        {
            var i = zug == 1 ? los.Next(orte.Count) : Startreihenfolge.Ziehen(los, gewichte);
            if (w.Startreihenfolge!.IstVerfallen(haus) || w.Bauen.BauVerboten(haus, orte[i]) is null) return (w.Bauen.RechteckVon(orte[i]), abgelehnt);
            orte.RemoveAt(i);
            gewichte.RemoveAt(i);
        }
    }

    /// <summary>Würfelt und setzt eine ganze Partie mit Rivalen dieser Stärke; der Spieler nimmt die mittlere erlaubte Stelle. Alle müssen Platz finden.</summary>
    static Stadtwirtschaft Gesetzt(string karte, int startwert, int rivalen, KiStaerke staerke)
    {
        var w = Partie(karte, startwert, rivalen, staerke: staerke).Sim.Wirtschaft!;
        Auswuerfeln(w);
        Aussetzen(w, o => o[o.Count / 2]);
        AlleStehen(w, $"{karte}, {staerke}, Startwert {startwert}");
        return w;
    }

    /// <summary>
    /// Der Weg einer Haustür in Köln, nachgerechnet nach der Vorgabe zum neuen Heumarkt (26.12.2026): über die Straße bis zur Platzkante und dazu, was die Bahn
    /// zum Stellplatz länger ist als die Straße (Norden 3,31 m, Süden 1,38 m, Westen 1,41 m, aus den Seitenstraßen weniger) – oder zu einem anderen Markt wie bisher, was billiger ist.
    /// </summary>
    static IReadOnlyList<Fahrtstueck> ZumRingplatz(Stadtwirtschaft w, Marktring ring, Kartenort tuer)
    {
        var netz = w.Karrennetz!;
        var best = Stadtwirtschaft.StreckeWieImBild((tuer, tuer), w.Karte!, netz, w.Karte!.Marktplaetze.Where(m => m.Katalog != Stadtkarte.MarktringKatalog).ToList()).Hin;
        for (var i = 0; i < ring.Anschluesse.Count; i++)
        {
            var strasse = Karrenweg.MitZubringer(netz.FahrtMitVerlauf(tuer, ring.Kantenpunkt(i)), tuer, tuer, w.Karte!.Gelaendeform).Stuecke;
            if (strasse.Count == 0) continue;
            // Die beiden Seitenstraßen an den engen Straßen haben eine eigene Bahn (Kontrolltabelle: Bayenstraße 31,88 statt 30,00 m, Kartäuserwall 20,01 statt 18,00 m).
            var davor = strasse.Where(s => s.Weg >= 0 && s.Weg != strasse[^1].Weg).Select(s => w.Karte.Wege[s.Weg].Name).LastOrDefault();
            var mehr = (davor, ring.Anschluesse[i].Weg) switch { ("Bayenstraße", "Rheingasse") => 1.88, ("Kartäuserwall", "Rheingasse Süd") => 2.01, _ => ring.Anschluesse[i].Weg switch { "Rheingasse" => 3.31, "Rheingasse Süd" => 1.38, "Malzbüchel" => 1.41, var x => throw new InvalidOperationException(x) } };
            var weg = strasse.Append(strasse[^1] with { Laenge = mehr }).ToList();
            if (best.Count == 0 || Karrennetz.Kosten(weg) < Karrennetz.Kosten(best)) best = weg;
        }
        return best;
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Rivalen zur Stadtmitte: Eine Stelle mit halb so langem Weg wiegt so viel mal mehr, jede wiegt etwas; das Los trifft nach Gewicht", () =>
        {
            string Wiegt(double zug, params int[] minuten) => string.Join(",", Startreihenfolge.Gewichte(minuten, zug));
            Pruefe.Gleich("10000,5000,2500,1250", Wiegt(2, 10, 20, 40, 80));
            Pruefe.Gleich("1111,10000,3333", Wiegt(3, 120, 30, 60));
            Pruefe.Gleich("10000,10000,10000", Wiegt(1, 10, 100, 360), "ohne Zug alle gleich");
            Pruefe.Gleich("10000,1", Wiegt(16, 10, 360), "auch die fernste behält eine Chance");
            var gewichte = new List<int> { 10_000, 5_000, 3, 2_500 };
            var (zahl, los) = (new int[4], new Zufallsquelle(5));
            const int n = 100_000;
            for (var i = 0; i < n; i++) zahl[Startreihenfolge.Ziehen(los, gewichte)]++;
            Pruefe.Gleich((long)n, los.Wuerfe, "ein Wurf je Los");
            foreach (var i in new[] { 0, 1, 3 }) Pruefe.Ungefaehr((double)gewichte[i] / gewichte.Sum(), (double)zahl[i] / n, 0.02);
            Pruefe.Wahr(zahl[2] > 0, "auch die kleinste Chance kommt vor");
        }),

        ("Rivalen zur Stadtmitte: Der Weg einer Stelle ist auf die Minute der, den ein Karren von dieser Tür zum nächsten Marktplatz fährt", () =>
        {
            foreach (var (karte, jede) in new[] { ("greybox", 1), ("probestadt", 5), ("koeln", 20) })
            {
                var w = Partie(karte, rivalen: 0).Sim.Wirtschaft!;
                var handkarren = w.Daten.Logistik.Karren["Handkarren"].MeterJeMinute;
                var grenzen = w.Daten.Logistik.Weglaenge!;
                var stellen = new BauBefehl[] { new WohnhausBauen(0, 0, 0, 0), new WerkstattBauen(Betriebsart.Giesserei, 0, 0, 0) }
                    .SelectMany(v => w.Bauen.Startvorrat(v, nurInnen: false)).Where((_, i) => i % jede == 0).Select(w.Bauen.Flaeche).ToList();
                foreach (var f in stellen)
                {
                    var tuer = new Kartenort(f.Eingang.X, f.Eingang.Z);
                    var hin = Marktring.Fuer(w.Karte!) is { } ring ? ZumRingplatz(w, ring, tuer)
                        : Stadtwirtschaft.StreckeWieImBild((tuer, tuer), w.Karte!, w.Karrennetz!).Hin; // wie die Karren gesucht, je Tür einzeln
                    var soll = Math.Clamp((int)Math.Round(w.Fahrminuten(hin, handkarren), MidpointRounding.AwayFromZero), grenzen.MindestMinuten, grenzen.HoechstMinuten);
                    Pruefe.Gleich(soll, Minuten(w, f), $"{karte} {tuer}");
                }
                Pruefe.Wahr(stellen.Count >= 25 && stellen.Select(f => Minuten(w, f)).Distinct().Count() > 10, $"{karte}: zu wenig geprüft ({stellen.Count})");
            }
        }),

        ("Rivalen zur Stadtmitte: Steht der Marktplatz woanders, liegt auch die Stadtmitte dort", () =>
        {
            Kartenort Naechste(Kartenort markt)
            {
                var w = Setzphase(Greybox(k => MarktNach(k, markt.X, markt.Z)), 1, 0, KiStaerke.Normal).W;
                return w.Bauen.Startvorrat(new WohnhausBauen(0, 0, 0, 0), nurInnen: true).Select(w.Bauen.Flaeche).OrderBy(f => Minuten(w, f))
                    .Select(f => new Kartenort(f.X, f.Z)).First();
            }
            var (mitte, ecke) = (new Kartenort(0, 0), new Kartenort(38, 38)); // wo er steht, und die Südostecke der Ringgasse
            var (vorher, nachher) = (Naechste(mitte), Naechste(ecke));
            Pruefe.Wahr(vorher.Abstand(mitte) < 30 && nachher.Abstand(ecke) < 30 && nachher.Abstand(mitte) > 30, $"nächste Stelle vorher {vorher}, nachher {nachher}");
        }),

        ("Rivalen zur Stadtmitte: Ohne Weg zum Markt zählt die Höchstdauer, solche Stellen sind die unwahrscheinlichsten; ist der Markt von überall abgeschnitten, setzen trotzdem alle", () =>
        {
            // ein Weg weit draußen, der an keinem anderen hängt
            static void Insel(JsonNode karte) => karte["wege"]!.AsArray().Add(new JsonObject
                { ["name"] = "Inselweg", ["klasse"] = "haupt", ["linie"] = new JsonArray(new JsonArray(160.0, -160.0), new JsonArray(184.0, -184.0)) });
            static List<int> Alle(Stadtwirtschaft w) => w.Bauen.Startvorrat(new WohnhausBauen(0, 0, 0, 0), nurInnen: true).Select(o => Minuten(w, w.Bauen.Flaeche(o))).ToList();
            var hoechst = Daten.Value.Logistik.Weglaenge!.HoechstMinuten;
            var stadt = Setzphase(Greybox(Insel), 1, 0, KiStaerke.Schwer).W;
            Pruefe.Gleich(hoechst, Minuten(stadt, new Hausflaeche(166, -174, 8, 10, 0)), "am abgeschnittenen Weg");
            Pruefe.Wahr(Alle(stadt).All(m => m < hoechst), "die Stellen der Stadt finden zum Markt");
            var w = Setzphase(Greybox(k => { Insel(k); MarktNach(k, 172, -172); }), 1, 3, KiStaerke.Schwer).W;
            Pruefe.Wahr(Alle(w).All(m => m == hoechst), "Markt abseits: von keiner Stelle führt ein Weg hin");
            Aussetzen(w, o => o[0]);
            AlleStehen(w, "Markt abseits");
        }),

        ("Rivalen zur Stadtmitte: Nähme die gezogene Stelle einem anderen Haus den letzten Platz, zieht das Haus nach denselben Gewichten weiter (Greybox ohne Vorstadt)", () =>
        {
            var eng = Greybox(k =>
            {
                var zonen = k["bauzonen"]!.AsArray();
                foreach (var z in zonen.Where(z => (string?)z!["art"] == "vorstadt").ToList()) zonen.Remove(z);
            });
            var abgelehnt = 0;
            for (var startwert = 1; startwert <= 12; startwert++)
            {
                var (w, spieler) = Setzphase(eng, startwert, 3, KiStaerke.Schwer);
                var s = w.Startreihenfolge!;
                while (s.AmZug is { } haus)
                {
                    if (haus == spieler) { Gelingt(w.Ausfuehren(spieler, w.Bauen.Startorte(spieler)[0])); continue; }
                    var (soll, neu) = Gelost(w, startwert, haus, w.Daten.KiStaerke!.StadtmitteSchwer);
                    Gelingt(w.Ausfuehren(spieler, new RivalSetzen()));
                    Pruefe.Gleich(soll, Bauwesen.RechteckVon(s.LetzteSetzung!.Grundstueck), $"Startwert {startwert}, {haus.Inhaber}, {neu} Stellen abgelehnt");
                    abgelehnt += neu;
                }
                AlleStehen(w, $"eng, Startwert {startwert}");
            }
            Console.WriteLine($"      {abgelehnt} gezogene Stellen waren einem anderen Haus freigehalten");
            Pruefe.Wahr(abgelehnt > 0, "Keine Stelle wurde abgelehnt – der Test prüft den Fall nicht mehr.");
        }),

        ("Rivalen zur Stadtmitte: Jedes Haus lost nach seiner eigenen Stärke – Leicht und ein verfallener Mensch wie bisher jede Stelle gleich, Normal und Schwer nach dem Weg", () =>
        {
            var d = Daten.Value.KiStaerke!;
            Pruefe.Wahr(d.StadtmitteNormal > 1 && d.StadtmitteSchwer > d.StadtmitteNormal, "je schwerer, desto näher");
            for (var startwert = 1; startwert <= 4; startwert++)
            {
                var w = MehrereMenschen("messstadt", 2, 3, startwert, KiStaerke.Leicht, KiStaerke.Normal, KiStaerke.Schwer).Wirtschaft!;
                var s = w.Startreihenfolge!;
                var (mensch, verfallen) = (w.Konten[0], w.Konten[1]);
                Gelingt(w.Ausfuehren(mensch, new StartplatzVerfallen(verfallen.Inhaber)));
                Auswuerfeln(w);
                var anders = 0;
                while (s.AmZug is { } haus)
                {
                    if (haus == mensch) { Gelingt(w.Ausfuehren(mensch, w.Bauen.Startorte(mensch)[^1])); continue; }
                    var zug = haus == verfallen ? 1 : d.Stadtmitte((KiStaerke)(w.Konten.ToList().IndexOf(haus) - 2));
                    var (soll, gleich) = (Gelost(w, startwert, haus, zug).Ort, Gelost(w, startwert, haus, 1).Ort);
                    Gelingt(w.Ausfuehren(mensch, new RivalSetzen()));
                    Pruefe.Gleich(soll, Bauwesen.RechteckVon(s.LetzteSetzung!.Grundstueck), $"Startwert {startwert}, {haus.Inhaber}");
                    if (soll != gleich) anders++;
                }
                Pruefe.Wahr(anders is > 0 and <= 4, $"Startwert {startwert}: {anders} Gebäude von Normal und Schwer stehen anders als bisher");
            }
        }),

        ("Rivalen zur Stadtmitte: Es zieht jeden Beruf zur Mitte, auch Gardist und Geldleiher ohne Karren; ein Haus nach dem anderen nachgerechnet", () =>
        {
            var gesehen = new HashSet<string>();
            for (var startwert = 1; startwert <= 3; startwert++)
            {
                var (sim, spieler) = Partie("messstadt", startwert, 7, staerke: KiStaerke.Schwer);
                var w = sim.Wirtschaft!;
                var s = w.Startreihenfolge!;
                Auswuerfeln(w);
                while (s.AmZug is { } haus)
                {
                    if (haus == spieler) { Gelingt(w.Ausfuehren(spieler, w.Bauen.Startorte(spieler)[^1])); continue; }
                    gesehen.Add(w.Daten.Art(w.Bauen.StartwahlVon(haus)!.Werkstatt).Beruf);
                    var soll = Gelost(w, startwert, haus, w.Daten.KiStaerke!.StadtmitteSchwer).Ort;
                    Gelingt(w.Ausfuehren(spieler, new RivalSetzen()));
                    Pruefe.Gleich(soll, Bauwesen.RechteckVon(s.LetzteSetzung!.Grundstueck), $"Startwert {startwert}, {haus.Inhaber}");
                }
            }
            Pruefe.Wahr(gesehen.Count == 9 && gesehen.Contains("Gardist") && gesehen.Contains("Geldleiher"), "alle Berufe außer dem des Spielers: " + string.Join(", ", gesehen));
        }),

        ("Rivalen zur Stadtmitte: Je schwerer, desto näher – der mittlere Weg des ersten Loses auf jeder Karte, und in Köln der Weg aller gesetzten Rivalen", () =>
        {
            foreach (var karte in new[] { "greybox", "probestadt", "koeln" })
            {
                var w = Partie(karte, rivalen: 0).Sim.Wirtschaft!;
                foreach (var vorlage in new BauBefehl[] { new WohnhausBauen(0, 0, 0, 0), new WerkstattBauen(Betriebsart.Giesserei, 0, 0, 0) })
                {
                    var minuten = w.Bauen.Startvorrat(vorlage, nurInnen: true).Select(o => Minuten(w, w.Bauen.Flaeche(o))).ToList();
                    var weg = Enum.GetValues<KiStaerke>().Select(s => Startreihenfolge.Gewichte(minuten, w.Daten.KiStaerke!.Stadtmitte(s)))
                        .Select(g => g.Zip(minuten, (a, m) => (double)a * m).Sum() / g.Sum()).ToList(); // genau gerechnet, ohne Zufall
                    Console.WriteLine($"      {karte}, {(vorlage is WerkstattBauen ? "Werkstatt" : "Wohnhaus")}: {string.Join(" / ", weg.Select(x => x.ToString("0")))} Minuten (Leicht / Normal / Schwer)");
                    Pruefe.Wahr(weg[1] < 0.98 * weg[0] && weg[2] < 0.75 * weg[1], $"{karte}: je schwerer, desto näher");
                }
            }
            double Koeln(KiStaerke staerke) => Enumerable.Range(1, 3).SelectMany(startwert =>
            {
                var w = Gesetzt("koeln", startwert, 7, staerke);
                return w.Startreihenfolge!.Setzungen.Where(x => x.Haus != w.Konten[0]).Select(x => Minuten(w, w.Bauen.Flaeche(x.Grundstueck)));
            }).Average();
            var (normal, schwer) = (Koeln(KiStaerke.Normal), Koeln(KiStaerke.Schwer));
            Console.WriteLine($"      Köln, sieben Rivalen gesetzt: Normal {normal:0}, Schwer {schwer:0} Minuten");
            Pruefe.Wahr(schwer < 0.75 * normal, "Schwer steht deutlich näher");
        }),

        ("Rivalen zur Stadtmitte: Mit schweren Rivalen findet auf jeder Karte jedes Haus Platz; gleiche Startzahl, gleiche Partie; andere Stärke, andere Plätze", () =>
        {
            foreach (var (karte, rivalen, startwerte) in new[] { ("greybox", 3, 8), ("probestadt", 7, 3), ("messstadt", 7, 1) }) // Köln: der Test davor
                for (var startwert = 1; startwert <= startwerte; startwert++)
                {
                    var schwer = Text(Gesetzt(karte, startwert, rivalen, KiStaerke.Schwer));
                    if (startwert > 1) continue;
                    Pruefe.Gleich(schwer, Text(Gesetzt(karte, startwert, rivalen, KiStaerke.Schwer)), karte);
                    Pruefe.Wahr(schwer != Text(Gesetzt(karte, startwert, rivalen, KiStaerke.Leicht)), karte + ": Leicht setzt anders");
                }
        }),

        ("Rivalen zur Stadtmitte: Ohne Werte in den Daten setzt jede Stärke wie Leicht; falsche Werte werden abgelehnt", () =>
        {
            var json = File.ReadAllText(Datenpfad.Wirtschaft());
            string Mit(string normal, string schwer) => Regex.Replace(Regex.Replace(json, "\"stadtmitteNormal\": [0-9.]+,", normal), "\"stadtmitteSchwer\": [0-9.]+,", schwer);
            var ohne = Wirtschaftsdaten.AusJson(Mit("", "")).KiStaerke!;
            Pruefe.Gleich("1 1 1", string.Join(" ", Enum.GetValues<KiStaerke>().Select(s => ohne.Stadtmitte(s))));
            Pruefe.Gleich(1.0, Daten.Value.KiStaerke!.Stadtmitte(KiStaerke.Leicht));
            Pruefe.Gleich(1.0, Daten.Value.KiStaerke!.Stadtmitte(null));
            foreach (var (normal, schwer) in new[] { ("3", "2"), ("0.5", "2"), ("1.2", "20") })
                Pruefe.Wirft(() => Wirtschaftsdaten.AusJson(Mit($"\"stadtmitteNormal\": {normal},", $"\"stadtmitteSchwer\": {schwer},")));
        }),
    };
}
