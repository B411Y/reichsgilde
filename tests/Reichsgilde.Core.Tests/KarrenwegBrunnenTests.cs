using System.Numerics;
using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;
using Rechteck = Reichsgilde.Marktflaeche.Rechteck;

/// <summary>
/// Karrenweg am Brunnen vorbei (KW-22, 23.12.2026): Fahrten über einen Marktplatz führten durch seine Mitte, also durch den Brunnen (<see cref="Marktumfahrt"/>).
/// Geprüft werden alle Fahrten des Kerns in Köln gegen Brunnen und Stellplätze und das Gespann im Bild gegen Brunnen, Kreuz, Bänke und Stände.
/// </summary>
static class KarrenwegBrunnenTests
{
    const string Hand = "Handkarren";

    /// <summary>Breite des breitesten Karrens (Großer Pferdekarren, <see cref="Wegbogen.Umrisse"/>).</summary>
    const double Karrenbreite = 2.4;

    static Vector2 V(Kartenort o) => new((float)o.X, (float)o.Z);

    /// <summary>Der Weg des Kerns vom Halt an der Nordstraße des Alten Markts zum Rheinhafen.</summary>
    internal static Vector2[] NordZumHafen()
    {
        var karte = Stadtkarte.AusDatei(Datenpfad.Karte("koeln"));
        return Karrennetz.Von(karte, alleWege: true).FahrtMitVerlauf(new(37, -125.5), new(51, -54)).Punkte.Select(V).ToArray();
    }

    /// <summary>Alle Fahrten in Köln: jeder Betrieb (auch jede freie Liegenschaft) zum Markt, zum Hafen, zwischen beiden und zu jedem anderen; dazu jeder Bauort zu jedem Markt.</summary>
    /// <remarks><c>Platz</c>: dieselbe Fahrt mit ihren fertigen Bahnen am Platz mit Ringfahrbahn (<see cref="Platzfahrt.Bahnen"/>), nur dort sind die Meter nicht die Abstände der Punkte.</remarks>
    internal static List<(string Name, IReadOnlyList<Kartenort> Punkte, IReadOnlyList<Fahrtstueck>? Stuecke, Platzfahrt? Platz)> Fahrten(Stadtkarte karte)
    {
        var (sim, _) = Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos },
            Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft()), new NeuePartie(Rivalen: 3), karte: karte);
        var w = sim.Wirtschaft!;
        var haus = w.KontoEroeffnen("Haus Probe", startvermoegen: 1000000);
        haus.Stand = 1;
        haus.WohnhausStufe = 1;
        haus.BerufLernen("Schmied");
        w.Wohnen.HauswertAktualisieren(haus);
        var liste = new List<(string, IReadOnlyList<Kartenort>, IReadOnlyList<Fahrtstueck>?, Platzfahrt?)>();
        const Karrenklasse hand = Karrenklasse.Handkarren;
        string Typ(Betrieb b) => b.Karren.Count > 0 ? b.Karren[0].Typ : Hand;
        (Kartenort Anker, Kartenort Hof) Start(Betrieb b) => Karrenweg.Start(w.Bauen.PlatzVon(b.Name)!, b, karte.Katalog);
        foreach (var ort in w.Bauen.Bauorte(haus, new WerkstattBauen(Betriebsart.Giesserei, 0, 0, 0)).Cast<WerkstattBauen>())
        {
            var start = Karrenweg.Start(w.Bauen.PlatzAmBauort(ort), ort.Art, w.Daten.Betriebsarten[ort.Art], karte.Katalog);
            foreach (var f in w.FahrwegeAmBauort(ort))
            {
                var wege = w.Marktwege is not { } m ? new List<Handelsweg>() : f.Markt == m.Ring.Platz ? m.Halte(start, hand).ToList()
                    : new[] { m.Zu(f.Markt, start, hand), m.AndererMarkt(start, hand) }.OfType<Handelsweg>().ToList();
                liste.Add(($"Bauort {f.Punkte[0]} -> {f.Markt.Name}", f.Punkte, f.Hin, wege.Select(h => h.Hin).FirstOrDefault(h => h.Punkte.SequenceEqual(f.Punkte))));
            }
        }
        foreach (var l in w.FreieLiegenschaften.ToList()) w.BetriebEroeffnen(l.Name, l.Art, haus, "");
        foreach (var b in w.Betriebe)
        {
            if (w.Karrenverlauf(b) is { Count: >= 2 } m) liste.Add(($"{b.Name} -> Markt", m, w.Fahrten(b)!.Value.Hin, w.MarktwegVon(b, Typ(b))?.Hin));
            if (w.KarrenverlaufZumHafen(b) is { Count: >= 2 } h) liste.Add(($"{b.Name} -> Hafen", h, w.FahrtenZumHafen(b)!.Value.Hin, w.HafenwegVon(b, Typ(b))?.Hin));
            foreach (var hin in new[] { true, false })
                if (w.StreckeZwischenHandelsorten(b, hin) is { } s) liste.Add(($"{b.Name}: {(hin ? "Markt -> Hafen" : "Hafen -> Markt")}", s.Punkte, s.Stuecke,
                    w.Marktwege is null ? null : w.Reiseweg(b.Karren[0], null, null, vonHafen: !hin, nachHafen: hin, b.Karren[0].MarktKennung)));
            foreach (var n in w.Betriebe)
                if (n != b && w.KarrenverlaufZwischen(b, n) is { Count: >= 2 } z) liste.Add(($"{b.Name} -> {n.Name}", z, w.StreckeZwischen(b, n), w.Marktwege?.Fahrt(Fahrort.VomHof(Start(b)), Fahrort.VomHof(Start(n)), hand)));
        }
        return liste;
    }

    /// <summary>Fährt das Gespann wie eine Sonderfahrt im Spiel (rechte Spur 0,9 m, Schleppkurve) und gibt jede Lage in dem Bereich <paramref name="von"/> bis <paramref name="bis"/> Meter.</summary>
    static IEnumerable<(Rechteck Kasten, Rechteck Zug, float Meter)> Lagen(Vector2[] weg, string typ, float von, float bis)
    {
        var laenge = MarktparkTests.Lang(weg);
        var l = Wegbogen.Gespann(typ);
        for (var m = von; m <= bis; m += 0.05f)
        {
            var (zug, kurs) = Karrenblende.Zugpunkt(weg, laenge, m, true, (float)l.Deichsel, 0.9f);
            if (!l.Bereit) l.Setzen(zug.X, zug.Y, kurs.X, kurs.Y);
            else
            {
                var (kx, kz) = Karrenblende.KursAnDeichsel(kurs.X, kurs.Y, l);
                l.Weiter(zug.X, zug.Y, kx, kz, Gespannlauf.Schnapp);
            }
            var (kasten, tiere) = Marktparkraum.Huellen(l, typ);
            yield return (kasten, tiere, m);
        }
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Karrenweg am Brunnen: Keine Fahrt in Köln führt näher als eine Karrenbreite an einen Marktbrunnen oder an die Stellplätze am Alten Markt", () =>
        {
            var karte = Stadtkarte.AusDatei(Datenpfad.Karte("koeln"));
            var geparkt = Marktparkplaetze.AlterMarktNord.Plaetze.SelectMany(p =>
            {
                var l = Wegbogen.Gespann(Hand);
                Marktparkplaetze.Hinstellen(l, Marktparkplaetze.AlterMarktNord, p);
                var (kasten, zug) = Marktparkraum.Huellen(l, Hand);
                return new[] { kasten, zug };
            }).ToList();
            var fahrten = Fahrten(karte);
            var ring = Marktring.Fuer(karte)!;
            var ueber = 0;
            var (brunnen, platz) = (double.MaxValue, double.MaxValue);
            var aufBahn = 0;
            foreach (var (name, punkte, stuecke, platzfahrt) in fahrten)
            {
                // jedes Stück ist genau so lang wie der Abstand seiner Punkte, nur auf den fertigen Bahnen am Platz mit Ringfahrbahn zählen die Meter der Bahn
                Pruefe.Wahr(platzfahrt is not null && platzfahrt.Punkte.SequenceEqual(punkte), $"{name}: dieselbe Fahrt mit ihren Bahnen");
                Testdaten.LaengenPassen(stuecke!, punkte, platzfahrt, name);
                foreach (var bahn in platzfahrt!.Bahnen) aufBahn += Testdaten.BahnstueckeGenau(stuecke!, punkte, bahn, ring, name);
                foreach (var m in karte.Marktplaetze)
                {
                    var d = Kartengeometrie.AbstandLinie(new(m.Punkt[0], m.Punkt[1]), punkte) - Marktmoebel.Brunnenradius;
                    if (d < 15) ueber++;
                    if (d < brunnen) brunnen = d;
                    Pruefe.Wahr(d >= Karrenbreite, $"{name}: {d:0.00} m am Brunnen {m.Name}");
                }
                for (var i = 1; i < punkte.Count; i++)
                {
                    var (a, b) = (V(punkte[i - 1]), V(punkte[i]));
                    if (Vector2.Distance(a, new(50, -112)) > 60) continue;
                    for (var t = 0f; t <= 1; t += 0.1f)
                        foreach (var r in geparkt)
                            platz = Math.Min(platz, r.Abstand(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t));
                }
            }
            Console.WriteLine($"BRUNNEN koeln: {fahrten.Count} Fahrten, {ueber} an einem Platz; kleinster Abstand Brunnen {brunnen:0.00} m, Stellplätze {platz:0.00} m");
            Console.WriteLine($"BRUNNEN koeln: {aufBahn} Stücke auf fertigen Bahnen einzeln geprüft");
            Pruefe.Wahr(aufBahn > 100, $"{aufBahn} Stücke auf den fertigen Bahnen");
            Pruefe.Wahr(ueber > 100, "Fahrten an den Plätzen gefunden");
            Pruefe.Wahr(platz >= Karrenbreite, $"Stellplätze {platz:0.00} m");
        }),

        ("Karrenweg am Brunnen: In Köln fährt der Handkarren auf jedem Platz zwischen Nord- und Südstraße in beide Richtungen frei; kein Gespann berührt einen Brunnen", () =>
        {
            var karte = Stadtkarte.AusDatei(Datenpfad.Karte("koeln"));
            var netz = Karrennetz.Von(karte, alleWege: true);
            foreach (var m in Testdaten.AltePlaetze(karte))
            {
                var (staende, markisen) = KarrenFahrtTests.Staende(m);
                var moebel = KarrenFahrtTests.Moebel(m);
                var alle = staende.Concat(markisen).Select(r => ("Stand", r)).Concat(moebel.Select(r => ("Brunnen, Kreuz oder Bank", r))).ToList();
                var brunnen = new List<(string, Rechteck)> { ("Brunnen", moebel[0]) };
                var mitte = new Vector2((float)m.Punkt[0], (float)m.Punkt[1]);
                // Von jeder Straße (30 m vor der Mitte, wo es sie gibt) zu jeder anderen
                var enden = new[] { new Vector2(0, -30), new(0, 30), new(-30, 0), new(30, 0) }.Select(e => mitte + e).Select(e => new Kartenort(e.X, e.Y)).Where(e => netz.AbstandZumWeg(e) < 8).ToList();
                Pruefe.Wahr(enden.Count >= 2, m.Name);
                foreach (var a in enden)
                    foreach (var b in enden.Where(b => b != a))
                    {
                        var weg = netz.FahrtMitVerlauf(a, b).Punkte.Select(V).ToArray();
                        if (weg.Min(p => Vector2.Distance(p, mitte)) > 15) continue; // führt nicht über den Platz
                        foreach (var typ in new[] { Hand, "Pferdekarren", "Großer Pferdekarren" })
                        {
                            var bis = MarktparkTests.Lang(weg) - (float)Wegbogen.Gespann(typ).Deichsel;
                            var (nah, eng, wo) = (float.MaxValue, float.MaxValue, "");
                            foreach (var (kasten, zug, _) in Lagen(weg, typ, 0, bis))
                            {
                                nah = Math.Min(nah, Marktparkraum.Abstand((kasten, zug), brunnen).Abstand);
                                if (Marktparkraum.Abstand((kasten, zug), alle, eng) is var (d, wer) && d < eng) (eng, wo) = (d, $"{wer} bei {kasten.X:0.0}/{kasten.Z:0.0}");
                            }
                            Console.WriteLine($"BRUNNEN {m.Name} {typ} {a} -> {b}, {MarktparkTests.Lang(weg):0.0} m: Brunnen {nah:0.00} m, alles {eng:0.00} m ({wo})");
                            Pruefe.Wahr(nah > 0.15f, $"{m.Name} {typ} {a} -> {b}: Brunnen {nah:0.00} m");
                            if (typ == Hand && a.X == b.X) Pruefe.Wahr(eng >= 0.1f, $"{m.Name} {a} -> {b}: {eng:0.00} m, {wo}");
                        }
                    }
            }
            Console.WriteLine($"BRUNNEN Heumarkt, gebuchte Fahrten: alles {BuchungsfahrtTests.FreiAmRing():0.00} m");
        }),

        ("Karrenweg am Brunnen: Wer am Platz hält oder ihm nicht nahe kommt, fährt wie bisher; hin und zurück derselbe Weg", () =>
        {
            var karte = Stadtkarte.AusDatei(Datenpfad.Karte("koeln"));
            var netz = Karrennetz.Von(karte, alleWege: true);
            var ohne = Karrennetz.Von(karte); // nur Karrenstraßen: keine Umfahrt
            Pruefe.Gleich(new Kartenort(37, -110), netz.FahrtMitVerlauf(new(37, -160), new(37, -110)).Punkte[^1]);
            foreach (var (a, b) in new[] { (new Kartenort(37, -145), new Kartenort(37, -110)), (new(37, -40), new(37, 40)) })
                Pruefe.Ungefaehr(ohne.FahrtMitVerlauf(a, b).Stuecke.Sum(s => s.Laenge), netz.FahrtMitVerlauf(a, b).Stuecke.Sum(s => s.Laenge), 1e-6);
            foreach (var (a, b) in new[] { (new Kartenort(37, -145), new Kartenort(37, -50)), (new(140, 7), new(200, 0)), (new(171, 38), new(140, 7)) })
            {
                var hin = netz.FahrtMitVerlauf(a, b).Punkte;
                var zurueck = netz.FahrtMitVerlauf(b, a).Punkte.Reverse().ToList();
                Pruefe.Gleich(hin.Count, zurueck.Count, $"{a} -> {b}");
                for (var i = 0; i < hin.Count; i++) Pruefe.Wahr(hin[i].Abstand(zurueck[i]) < 1e-6, $"{a} -> {b}, Punkt {i}");
            }
        }),

        ("Karrenweg am Brunnen: Ein Spielstand mit laufender Fahrt Markt -> Hafen lädt; auch eine nach der alten Rechnung gespeicherte Ankunft gilt weiter", () =>
        {
            var (sim, w, k) = HafenAufschlagTests.Koeln(HafenAufschlagTests.Daten(0.03), HafenAufschlagTests.Minute(1, 9));
            w.KarrenAutomatisch = false;
            Pruefe.Wahr(w.Ausfuehren(k, HafenAufschlagTests.NahAmHafen.Value).Erfolg, "gebaut");
            var b = w.Betriebe.Single(x => x.Konto == k);
            var karren = b.Karren[0];
            void Los(bool hafen) { var e = w.Ausfuehren(k, new KarrenLosschicken(b.Name, new[] { 0 }, null, Hafen: hafen)); Pruefe.Wahr(e.Erfolg, e.Meldung); }
            Los(false);
            while (karren.Zustand != KarrenZustand.AmMarkt) sim.Tick();
            Los(true);
            for (var i = 0; i < 5; i++) sim.Tick();
            var text = Speicherung.Speichern(sim, k, new DateTime(2026, 1, 1));
            var feld = $"\"Ankunft\": {karren.Ankunft}";
            var ab = text.IndexOf(feld, text.IndexOf($"\"Name\": \"{karren.Name}\"", StringComparison.Ordinal), StringComparison.Ordinal); // auch Bürger haben eine Ankunft
            Pruefe.Wahr(ab > 0, "Ankunft im Spielstand gefunden");
            var alt = text[..ab] + $"\"Ankunft\": {karren.Ankunft - 7}" + text[(ab + feld.Length)..];
            foreach (var (stand, ankunft) in new[] { (text, karren.Ankunft), (alt, karren.Ankunft - 7) })
            {
                var (geladen, spieler) = Speicherung.Laden(stand);
                var wieder = Speicherung.Speichern(geladen, spieler, new DateTime(2026, 1, 1));
                var anders = stand.Split((char)10).Zip(wieder.Split((char)10)).FirstOrDefault(z => z.First != z.Second);
                Pruefe.Wahr(stand == wieder, $"nach dem Laden anders: {anders.First} | {anders.Second}");
                var gb = geladen.Wirtschaft!.Betriebe.Single(x => x.Name == b.Name);
                Pruefe.Gleich(ankunft, gb.Karren[0].Ankunft);
                Pruefe.Gleich(string.Join(";", w.StreckeZwischenHandelsorten(b, true)!.Punkte), string.Join(";", geladen.Wirtschaft!.StreckeZwischenHandelsorten(gb, true)!.Punkte));
                while (geladen.Zeit.VergangeneMinuten <= ankunft) geladen.Tick();
                Pruefe.Wahr(gb.Karren[0].Zustand == KarrenZustand.AmMarkt && gb.Karren[0].ZielHafen, "am Hafen angekommen");
            }
        }),
    };
}
