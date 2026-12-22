using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Versehrungen sichtbar machen (VS-1): die lesenden Abfragen für Porträt, Figur und Medicus-Hinweis – Versehrungsbild, Seite,
/// Bruchverband und persönliche Chance. Sie würfeln nicht und ändern nichts.
/// </summary>
static class VersehrungAbfragenTests
{
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusJson(Testdaten.WirtschaftJson));

    static Stadtwirtschaft NeueWirtschaft(int startwert = 1400) =>
        new Simulation(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = startwert },
            wirtschaftsdaten: Daten.Value).Wirtschaft!;

    static void Nahe(double soll, double ist, double toleranz)
    {
        if (Math.Abs(soll - ist) > toleranz) throw new Exception($"Fehlgeschlagen: erwartet {soll}, war {ist}");
    }

    static (Konto Konto, Person Person) Haus(Stadtwirtschaft w, string name, params string[] zuege)
    {
        var konto = w.KontoEroeffnen(name, startvermoegen: 50_000);
        var f = w.Familien.Gruenden(konto, Volk.Mensch, Geschlecht.Mann, alter: 30);
        f.Oberhaupt.ZuegeLeeren();
        foreach (var k in zuege) f.Oberhaupt.ZugHinzufuegen(w.Familien.Zug(k)!);
        return (konto, f.Oberhaupt);
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Versehrungsabfragen: Bild zeigt genau die Züge der Person, Kennungen in Zugreihenfolge", () =>
        {
            var w = NeueWirtschaft();
            var (_, ohne) = Haus(w, "Haus Heil");
            Pruefe.Wahr(w.Familien.Versehrungsbild(ohne).IstLeer, "ohne Versehrung leer");
            Pruefe.Gleich(0, w.Familien.VersehrungsKennungen(ohne).Count);

            var (_, p) = Haus(w, "Haus Versehrt", "Mutig", "Lahm", "Einaeugig");
            var bild = w.Familien.Versehrungsbild(p);
            Pruefe.Wahr(bild.Hinken && bild.Augenklappe, "Lahm und Einäugig sichtbar");
            Pruefe.Wahr(!bild.Narbe && !bild.Brandmal && !bild.Hand && bild.Bruch is null, "sonst nichts");
            Pruefe.Gleich("hinken,augenklappe", string.Join(",", w.Familien.VersehrungsKennungen(p)));
            Pruefe.Wahr(w.Familien.HatVersehrung(p, "hinken") && !w.Familien.HatVersehrung(p, "narbe"), "HatVersehrung");
        }),

        ("Versehrungsabfragen: Seite fest je Person und Startwert, beide Seiten kommen vor, Bruch am Bein des Hinkens", () =>
        {
            var w1 = NeueWirtschaft(77);
            var w2 = NeueWirtschaft(77);
            var links = 0;
            for (var i = 0; i < 40; i++)
            {
                var (_, a) = Haus(w1, $"Haus {i}");
                var (_, b) = Haus(w2, $"Haus {i}");
                Pruefe.Gleich(a.Nummer, b.Nummer);
                foreach (var teil in new[] { Versehrungsteil.Auge, Versehrungsteil.Hand, Versehrungsteil.Bein })
                {
                    Pruefe.Gleich(w1.Familien.VersehrungsSeite(a, teil), w2.Familien.VersehrungsSeite(b, teil));
                    Pruefe.Gleich(w1.Familien.VersehrungsSeite(a, teil), w1.Familien.VersehrungsSeite(a, teil));
                }
                if (w1.Familien.VersehrungsSeite(a, Versehrungsteil.Bein) == Koerperseite.Links) links++;
            }
            Pruefe.Wahr(links is > 8 and < 32, $"{links} von 40 links");
        }),

        ("Versehrungsabfragen: Bruchverband vom Bruch bis zur Heilung – Medicus nimmt ihn weg, Jahresende auch", () =>
        {
            var w = NeueWirtschaft();
            var jahr = w.Familien.Jahr;
            var (k, p) = Haus(w, "Haus Bruch");
            Pruefe.Wahr(w.Familien.Bruch(p) is null, "gesund: kein Verband");
            Pruefe.Wahr(w.Gesundheit.Erkranken(k, p, Familienbuch.BruchKrankheit, stress: false, melden: false), "Bruch");
            var b = w.Familien.Bruch(p)!;
            Pruefe.Gleich(jahr, b.SeitJahr);
            Pruefe.Gleich(jahr, b.BisJahr);
            Pruefe.Gleich(Versehrungsteil.Bein, b.Glied);
            Pruefe.Gleich(w.Familien.VersehrungsSeite(p, Versehrungsteil.Bein), b.Seite);
            Pruefe.Gleich(b, w.Familien.Versehrungsbild(p).Bruch);
            Pruefe.Wahr(w.Gesundheit.MedicusRufen(k, p.Nummer).Erfolg, "Medicus");
            Pruefe.Wahr(w.Familien.Bruch(p) is null, "nach dem Medicus kein Verband");

            var (k2, q) = Haus(w, "Haus Husten");
            Pruefe.Wahr(w.Gesundheit.Erkranken(k2, q, "Husten", stress: false, melden: false), "Husten");
            Pruefe.Wahr(w.Familien.Bruch(q) is null, "andere Krankheit: kein Verband");

            var (k3, r) = Haus(w, "Haus Abwarten");
            w.Gesundheit.Erkranken(k3, r, Familienbuch.BruchKrankheit, stress: false, melden: false);
            w.Gesundheit.Jahresende();
            Pruefe.Wahr(w.Familien.Bruch(r) is null, "verheilt: kein Verband");
        }),

        ("Versehrungsabfragen: persönliche Chance – Lahm nach Bruch 25 %, Stark 12,5 %, schon lahm 0; Mutig, Jähzornig, Feige", () =>
        {
            var w = NeueWirtschaft();
            var buch = w.Familien;
            double Lahm(Person p) => buch.ZugChance(p, buch.Zug("Lahm")!, Familienbuch.AnlassBruchVerheilt).Chance;
            Nahe(0.25, Lahm(Haus(w, "A").Person), 1e-12);
            Nahe(0.125, Lahm(Haus(w, "B", "Stark").Person), 1e-12);
            var lahm = buch.ZugChance(Haus(w, "C", "Lahm").Person, buch.Zug("Lahm")!, Familienbuch.AnlassBruchVerheilt);
            Pruefe.Wahr(lahm.Vorhanden && lahm.Chance == 0 && lahm.Grundchance == 0.25, "schon lahm: keine Gefahr, Grundchance bleibt");
            Nahe(0.25, Lahm(Haus(w, "D", "Mutig").Person), 1e-12); // Mutig wirkt nicht auf Lahm

            double Narbe(Person p) => buch.ZugChance(p, buch.Zug("Narbe")!, "einbruch").Chance;
            Nahe(0.3, Narbe(Haus(w, "E").Person), 1e-12);
            Nahe(0.6, Narbe(Haus(w, "F", "Mutig").Person), 1e-12);
            Nahe(1, Narbe(Haus(w, "G", "Mutig", "Jaehzornig").Person), 1e-12); // 120 % → sicher
            Nahe(0.15, Narbe(Haus(w, "H", "Feige").Person), 1e-12);
            Nahe(0, buch.ZugChance(Haus(w, "I").Person, buch.Zug("Narbe")!, "gibtsnicht").Chance, 1e-12);

            var risiken = buch.AnlassRisiken(Haus(w, "J", "Stark").Person, Familienbuch.AnlassBruchVerheilt);
            Pruefe.Gleich("Lahm", string.Join(",", risiken.Select(r => r.Zug.Kennung)));
            Nahe(0.5, risiken[0].Faktor, 1e-12);
        }),

        ("Versehrungsabfragen: alle Risiken je Versehrung und Anlass, sortiert und vollständig", () =>
        {
            var w = NeueWirtschaft();
            var p = Haus(w, "Haus Risiko", "Jaehzornig").Person;
            var liste = w.Familien.Versehrungsrisiken(p);
            var erwartet = w.Familien.Zugkatalog.Where(z => z.IstVersehrung).Sum(z => z.Daten.Anlaesse.Count);
            Pruefe.Gleich(erwartet, liste.Count);
            Pruefe.Wahr(liste.All(r => r.Zug.IstVersehrung && r.Chance is >= 0 and <= 1), "nur Versehrungen, Chance 0 bis 1");
            foreach (var g in liste.GroupBy(r => r.Zug.Kennung))
            {
                var anlaesse = g.Select(r => r.Anlass).ToList();
                Pruefe.Gleich(string.Join(",", anlaesse.OrderBy(a => a, StringComparer.Ordinal)), string.Join(",", anlaesse));
            }
            var hand = liste.Single(r => r.Zug.Kennung == "Verkrueppelt" && r.Anlass == "entfuehrung");
            Nahe(0.2, hand.Chance, 1e-12); // 10 % × 2 (Jähzornig)
        }),

        ("Versehrungsabfragen: wie der echte Wurf – Tote haben keine Risiken, Kinder keine Jahresanlässe (Narbe „jahr“), aber Einbruch und Bruch", () =>
        {
            var w = NeueWirtschaft();
            var buch = w.Familien;
            var narbe = buch.Zug("Narbe")!;
            var (konto, o) = Haus(w, "Haus Kind");
            Nahe(0.002, buch.ZugChance(o, narbe, "jahr").Chance, 1e-12);
            Pruefe.Wahr(buch.Versehrungsrisiken(o).Any(r => r.Anlass == "jahr"), "Erwachsene: Jahreswurf dabei");

            var kind = buch.KindAufnehmen(konto, 3);
            kind.ZuegeLeeren();
            Pruefe.Wahr(!buch.IstVolljaehrig(kind), "Kind");
            Nahe(0, buch.ZugChance(kind, narbe, "jahr").Chance, 1e-12);
            var liste = buch.Versehrungsrisiken(kind);
            Pruefe.Wahr(liste.All(r => r.Anlass is not ("jahr" or "trauer" or "schaenke")), "Kind: keine Jahresanlässe");
            Nahe(0.3, liste.Single(r => r.Zug == narbe && r.Anlass == "einbruch").Chance, 1e-12);
            Nahe(0.25, buch.AnlassRisiken(kind, Familienbuch.AnlassBruchVerheilt).Single().Chance, 1e-12);
            Pruefe.Gleich(0, buch.AnlassRisiken(kind, "jahr").Count);

            buch.AnKrankheitSterben(kind, "am Fieber");
            Pruefe.Wahr(!kind.Lebt, "tot");
            Pruefe.Gleich(0, buch.Versehrungsrisiken(kind).Count);
            Pruefe.Gleich(0, buch.AnlassRisiken(kind, "einbruch").Count);
            Nahe(0, buch.ZugChance(kind, narbe, "einbruch").Chance, 1e-12);
        }),

        ("Versehrungsabfragen: Abfragen würfeln nicht – Spielstand gleich mit und ohne Abfragen", () =>
        {
            string Lauf(bool abfragen)
            {
                var (sim, spieler) = Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = 33 },
                    Daten.Value, new NeuePartie());
                var w = sim.Wirtschaft!;
                for (var t = 0; t < 1500; t++)
                {
                    if (abfragen && t % 50 == 0)
                        foreach (var konto in w.Konten.Where(k => k.IstAktiv))
                            if (w.Familien.Von(konto) is { } f)
                                foreach (var p in f.Lebende)
                                {
                                    w.Familien.Versehrungsbild(p);
                                    w.Familien.Versehrungsrisiken(p);
                                    w.Familien.AnlassRisiken(p, Familienbuch.AnlassBruchVerheilt);
                                }
                    sim.Tick();
                }
                return Speicherung.Speichern(sim, spieler, new DateTime(2026, 12, 22, 12, 0, 0));
            }
            Pruefe.Gleich(Lauf(false), Lauf(true));
        }),
    };
}
