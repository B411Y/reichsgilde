using System.Text.Json;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Das Fach der gerechneten Formen (<see cref="Kartenformen"/>): Partiekarten derselben Karte teilen Bett der Wege, Wasserplan und Karrennetz – Bit für
/// Bit wie neu gerechnet, nie über eine Änderung der Geometrie hinweg, und die Einebnung unter den Häusern bleibt bei ihrer Partie.
/// </summary>
static class KartenformenTests
{
    static readonly Dictionary<string, string?> Keine = new();

    static Stadtkarte Laden(string kennung) => Stadtkarte.AusDatei(Datenpfad.Karte(kennung));
    static Stadtkarte Kopie(Stadtkarte k) => k.MitBelegung(k.Startbelegung, Keine);

    static string Text(Wasserplan p) => JsonSerializer.Serialize(new { p.Querungen, p.Sperren, p.Faehren });

    static long Bits(double x) => BitConverter.DoubleToInt64Bits(x);

    /// <summary>Orte über die ganze Karte: ein Raster neben den Rasterpunkten und jeder Punkt jedes Weges.</summary>
    static List<Kartenort> Orte(Stadtkarte k)
    {
        var (orte, r) = (new List<Kartenort>(), k.Kartengrenzen.Aussen);
        for (var x = r.X0; x <= r.X1; x += 11.3)
            for (var z = r.Z0; z <= r.Z1; z += 11.3)
                orte.Add(new Kartenort(x, z));
        orte.AddRange(k.Wege.SelectMany(w => w.Linie).Select(Kartenort.Aus));
        return orte;
    }

    /// <summary>Vergleicht eine Karte, die aus dem Fach liest, mit einer frisch geladenen, die alles selbst rechnet (<c>Von</c> geht am Fach vorbei).</summary>
    static void WieFrisch(string was, Stadtkarte gemerkt, Stadtkarte frisch)
    {
        Pruefe.Gleich(Text(Wasserplan.Von(frisch)), Text(gemerkt.Wasserplan), was + ": Wasserplan");
        var orte = Orte(frisch);
        foreach (var o in orte)
            if (Bits(frisch.Gelaendeform.Weghoehe(o.X, o.Z)) != Bits(gemerkt.Gelaendeform.Weghoehe(o.X, o.Z)))
                throw new Exception($"{was}: Weghöhe bei {o} anders");
        var (netz, neu) = (gemerkt.KarrennetzGemerkt(true, true), Karrennetz.Von(frisch, true, true));
        Pruefe.Gleich(neu.Groesse, netz.Groesse, was + ": Größe des Netzes");
        for (var i = 0; i + 7 < orte.Count; i += orte.Count / 40 + 1)
        {
            var (a, b) = (netz.FahrtMitVerlauf(orte[i], orte[^(i + 1)]), neu.FahrtMitVerlauf(orte[i], orte[^(i + 1)]));
            Pruefe.Wahr(a.Stuecke.SequenceEqual(b.Stuecke) && a.Punkte.SequenceEqual(b.Punkte), was + ": Fahrt " + i);
        }
    }

    /// <summary>
    /// Rechnet Netz, Wasserplan und Bett von Köln ins Fach, ändert dann an der Karte und ihrer frisch geladenen Vergleichskarte dasselbe: Die nächste
    /// Partiekarte darf die alten Formen nicht bekommen (<c>Formenstand</c>).
    /// </summary>
    static void NieDieAlten(string was, Action<Stadtkarte> aendern)
    {
        var (karte, frisch) = (Laden("koeln"), Laden("koeln"));
        var erste = Kopie(karte);
        var netz = erste.KarrennetzGemerkt(true, true);
        _ = erste.Gelaendeform.Weghoehe(1, 1);
        _ = erste.Wasserplan;
        Pruefe.Wahr(ReferenceEquals(netz, Kopie(karte).KarrennetzGemerkt(true, true)), was + ": Gegenprobe, ohne Änderung dasselbe Netz");
        aendern(karte);
        aendern(frisch);
        var zweite = Kopie(karte);
        Pruefe.Wahr(!ReferenceEquals(netz, zweite.KarrennetzGemerkt(true, true)), was + ": neues Netz");
        WieFrisch(was, zweite, frisch);
    }

    static void EinGebaeudeWeg(Stadtkarte k, Func<Kartengebaeude, bool> welches)
    {
        var i = k.Gebaeude.FindIndex(g => welches(g));
        Pruefe.Wahr(i >= 0, "Gegenprobe: Die Karte hat so ein Gebäude");
        k.Gebaeude.RemoveAt(i);
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Kartenformen: Partiekarten teilen Netz, Wasserplan und Bett der Wege – Bit für Bit wie eine frisch geladene Karte (alle Karten)", () =>
        {
            foreach (var kennung in new[] { "koeln", "greybox", "probestadt", "messstadt" })
            {
                var karte = Laden(kennung);
                var (a, b) = (Kopie(karte), Kopie(karte));
                var netz = a.KarrennetzGemerkt(true, true);
                _ = a.Gelaendeform.Weghoehe(1, 1);
                Pruefe.Wahr(ReferenceEquals(netz, b.KarrennetzGemerkt(true, true)), kennung + ": dasselbe Netz, nicht neu gerechnet");
                Pruefe.Wahr(!ReferenceEquals(netz, b.KarrennetzGemerkt(false, true)) && !ReferenceEquals(netz, b.KarrennetzGemerkt(true, false)), kennung + ": je Art ein Netz");
                Pruefe.Wahr(!ReferenceEquals(a.Gelaendeform, b.Gelaendeform), kennung + ": eigenes Gelände");
                WieFrisch(kennung, b, Laden(kennung));
            }
        }),

        ("Kartenformen: Die Einebnung bleibt bei ihrer Partie – Boden wie ohne Fach, Weghöhe und andere Partie unberührt", () =>
        {
            var karte = Laden("greybox");
            var (a, b, frisch) = (Kopie(karte), Kopie(karte), Laden("greybox"));
            _ = a.Gelaendeform.Weghoehe(1, 1); // rechnet und legt ins Fach
            var orte = Orte(karte);
            // flache Bauplätze neben den Häusern der Karte: überall dort, wo das Raster kaum schwankt
            IReadOnlyList<Kartenort> Platz(Kartenort m) => new[] { new Kartenort(m.X - 5, m.Z - 5), new Kartenort(m.X + 5, m.Z - 5), new Kartenort(m.X + 5, m.Z + 5), new Kartenort(m.X - 5, m.Z + 5) };
            var plaetze = orte.Where((_, i) => i % 60 == 0).Select(Platz).ToList();
            var vorher = orte.Select(o => Bits(a.Gelaendeform.Hoehe(o.X, o.Z))).ToList();
            // rechnet die Partie, deren Bett im Fach liegt, ihr eigenes gerade in Häppchen neu (halb geleert), sieht das keine andere
            var halb = Kopie(karte);
            a.BauflaechenSetzen(() => plaetze);
            using (var schritte = a.Gelaendeform.AktualisierenSchritte().GetEnumerator())
            {
                var haeppchen = 0;
                for (; haeppchen < 60 && schritte.MoveNext(); haeppchen++)
                    foreach (var o in orte) Pruefe.Wahr(Bits(halb.Gelaendeform.Weghoehe(o.X, o.Z)) == Bits(frisch.Gelaendeform.Weghoehe(o.X, o.Z)), "Weghöhe, während die andere rechnet");
                Pruefe.Wahr(haeppchen > 1, "mitten im Neurechnen");
            }
            a.BauflaechenSetzen(Array.Empty<IReadOnlyList<Kartenort>>);
            b.BauflaechenSetzen(() => plaetze);
            frisch.BauflaechenSetzen(() => plaetze);
            var anders = 0;
            for (var i = 0; i < orte.Count; i++)
            {
                var (o, weg) = (orte[i], b.Gelaendeform.Weghoehe(orte[i].X, orte[i].Z));
                Pruefe.Wahr(Bits(weg) == Bits(frisch.Gelaendeform.Weghoehe(o.X, o.Z)), "Weghöhe vor dem Boden");
                var boden = b.Gelaendeform.Hoehe(o.X, o.Z);
                Pruefe.Wahr(Bits(boden) == Bits(frisch.Gelaendeform.Hoehe(o.X, o.Z)), "Boden mit Einebnung");
                Pruefe.Wahr(Bits(weg) == Bits(b.Gelaendeform.Weghoehe(o.X, o.Z)), "Weghöhe nach dem Boden");
                Pruefe.Wahr(vorher[i] == Bits(a.Gelaendeform.Hoehe(o.X, o.Z)), "Boden der anderen Partie");
                if (Bits(boden) != vorher[i]) anders++;
            }
            Pruefe.Wahr(anders > 5, $"Gegenprobe: Die Bauplätze ändern den Boden ({anders})");
            // ein Haus fällt weg: nur in dieser Partie
            plaetze.RemoveRange(0, plaetze.Count / 2);
            b.BauflaechenGeaendert();
            var neu = Laden("greybox");
            neu.BauflaechenSetzen(() => plaetze);
            foreach (var o in orte) Pruefe.Wahr(Bits(b.Gelaendeform.Hoehe(o.X, o.Z)) == Bits(neu.Gelaendeform.Hoehe(o.X, o.Z)), "Boden nach einem Abriss");
        }),

        ("Kartenformen: Ein anderer Weg, eine andere Mauer, ein anderes Raster oder eine Klappbrücke bekommt nie die alten Formen", () =>
        {
            var karte = Laden("koeln");
            var erste = Kopie(karte);
            var netz = erste.KarrennetzGemerkt(true, true);
            _ = erste.Gelaendeform.Weghoehe(1, 1);
            var plan = Text(erste.Wasserplan);

            // die Klappbrücke ändert den Plan, nicht die Geometrie
            var gewaesser = Wirtschaftsdaten.AusJson(Testdaten.WirtschaftJson).Logistik.Klappbruecke!.Gewaesser;
            var (klapp, klappFrisch) = (Kopie(karte), Laden("koeln"));
            klapp.KlappbrueckeSetzen(gewaesser);
            klappFrisch.KlappbrueckeSetzen(gewaesser);
            Pruefe.Wahr(Text(klapp.Wasserplan) != plan, "Gegenprobe: Die Klappbrücke ändert den Plan");
            WieFrisch("Klappbrücke", klapp, klappFrisch);

            // ein Weg fällt weg (die Listen teilen sich alle Kopien dieser Karte)
            var frisch = Laden("koeln");
            var weg = karte.Wege.FindIndex(w => w.IstKarrenstrasse);
            karte.Wege.RemoveAt(weg);
            frisch.Wege.RemoveAt(weg);
            var ohneWeg = Kopie(karte);
            Pruefe.Wahr(!ReferenceEquals(netz, ohneWeg.KarrennetzGemerkt(true, true)), "neues Netz ohne den Weg");
            Pruefe.Wahr(ohneWeg.KarrennetzGemerkt(true, true).Groesse != netz.Groesse, "Gegenprobe: ohne den Weg ist das Netz anders");
            WieFrisch("ohne Weg", ohneWeg, frisch);

            // eine Mauer fällt weg: anderes Bett
            var frischOhneMauer = Laden("koeln");
            frischOhneMauer.Wege.RemoveAt(weg);
            karte.Mauern.RemoveAt(0);
            frischOhneMauer.Mauern.RemoveAt(0);
            WieFrisch("ohne Mauer", Kopie(karte), frischOhneMauer);

            // ein anderer Punkt im Höhenraster
            var frischHoehe = Laden("koeln");
            frischHoehe.Wege.RemoveAt(weg);
            frischHoehe.Mauern.RemoveAt(0);
            foreach (var k in new[] { karte, frischHoehe })
                for (var i = -20; i < 20; i++)
                    for (var j = -20; j < 20; j++)
                        k.Hoehen!.WertSetzen(i, j, k.Hoehen.Wert(i, j) + 150);
            WieFrisch("andere Höhen", Kopie(karte), frischHoehe);
        }),

        ("Kartenformen: Urkarte zuerst gezeichnet – jede Partiekarte danach ebnet nur ihre eigenen Neubauten ein", () =>
        {
            var karte = Laden("greybox");
            var orte = Orte(karte);
            // das Gelände der Urkarte ist schon gelesen, bevor die Partien ihre Kopien bekommen
            var vorher = orte.Select(o => Bits(karte.Gelaendeform.Hoehe(o.X, o.Z))).ToList();
            IReadOnlyList<Kartenort> Platz(Kartenort m) => new[] { new Kartenort(m.X - 5, m.Z - 5), new Kartenort(m.X + 5, m.Z - 5), new Kartenort(m.X + 5, m.Z + 5), new Kartenort(m.X - 5, m.Z + 5) };
            var (plaetzeA, plaetzeB) = (orte.Where((_, i) => i % 120 == 0).Select(Platz).ToList(), orte.Where((_, i) => i % 120 == 60).Select(Platz).ToList());
            var (a, b) = (Kopie(karte), Kopie(karte));
            a.BauflaechenSetzen(() => plaetzeA);
            b.BauflaechenSetzen(() => plaetzeB);
            foreach (var (name, partie, plaetze) in new[] { ("erste", a, plaetzeA), ("zweite", b, plaetzeB) })
            {
                var frisch = Laden("greybox");
                frisch.BauflaechenSetzen(() => plaetze);
                var anders = 0;
                for (var i = 0; i < orte.Count; i++)
                {
                    var boden = Bits(partie.Gelaendeform.Hoehe(orte[i].X, orte[i].Z));
                    Pruefe.Wahr(boden == Bits(frisch.Gelaendeform.Hoehe(orte[i].X, orte[i].Z)), name + " Partie: nur die eigenen Neubauten eingeebnet");
                    if (boden != vorher[i]) anders++;
                }
                Pruefe.Wahr(anders > 5, $"Gegenprobe: Die Bauplätze der {name}n Partie ändern den Boden ({anders})");
            }
            for (var i = 0; i < orte.Count; i++) Pruefe.Wahr(vorher[i] == Bits(karte.Gelaendeform.Hoehe(orte[i].X, orte[i].Z)), "Boden der Urkarte");
        }),

        ("Kartenformen: Fällt ein Gewässer weg, bekommt die nächste Partie nie die alten Formen", () =>
            NieDieAlten("ohne Gewässer", k => k.Wasser.RemoveAt(0))),

        ("Kartenformen: Fällt ein Übergang weg, bekommt die nächste Partie nie die alten Formen", () =>
            NieDieAlten("ohne Übergang", k => k.Uebergaenge.RemoveAt(0))),

        ("Kartenformen: Fällt ein Hafen weg, bekommt die nächste Partie nie die alten Formen", () =>
            NieDieAlten("ohne Hafen", k => EinGebaeudeWeg(k, g => g.Baustein is { AmUfer: true }))),

        ("Kartenformen: Fällt ein Marktplatz weg, bekommt die nächste Partie nie die alten Formen", () =>
            NieDieAlten("ohne Marktplatz", k => EinGebaeudeWeg(k, g => g.Katalog == Stadtkarte.MarktKatalog))),

        ("Kartenformen: Testdaten.Partiekarte gibt jedes Mal eine eigene Karte – Gebäude, Bauflächen und Klappbrücke einer Partie kommen in keiner anderen an", () =>
        {
            var (a, b) = (Testdaten.Partiekarte("greybox"), Testdaten.Partiekarte("greybox"));
            Pruefe.Wahr(!ReferenceEquals(a, b) && !ReferenceEquals(a.Gebaeude, b.Gebaeude) && !ReferenceEquals(a.Gelaendeform, b.Gelaendeform), "eigene Kopien");
            a.Gebaeude.RemoveAt(0);
            a.KlappbrueckeSetzen("Rhein");
            foreach (var k in new[] { b, Testdaten.Partiekarte("greybox") })
                Pruefe.Gleich(JsonSerializer.Serialize(Laden("greybox")), JsonSerializer.Serialize(k), "wie aus der Datei");
            Pruefe.Wahr(b.Klappbruecke is null, "keine fremde Klappbrücke");
        }),
    };
}
