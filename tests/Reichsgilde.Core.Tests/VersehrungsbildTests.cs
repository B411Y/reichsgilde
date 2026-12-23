using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Versehrungen an Figur und Porträt (VS-1, Darstellung): was aus dem Versehrungsbild des Kerns angebaut wird (Versehrungsanbau.cs)
/// und die Entwickler-Bildprobe. Die Darstellung liest nur – kein Wurf, keine Zeitrechnung, nichts im Spielstand.
/// </summary>
static class VersehrungsbildTests
{
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusJson(Testdaten.WirtschaftJson));

    static Stadtwirtschaft NeueWirtschaft() =>
        new Simulation(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = 1400 },
            wirtschaftsdaten: Daten.Value).Wirtschaft!;

    static (Konto Konto, Person Person) Haus(Stadtwirtschaft w, string name, params string[] zuege)
    {
        var konto = w.KontoEroeffnen(name, startvermoegen: 50_000);
        var f = w.Familien.Gruenden(konto, Volk.Mensch, Geschlecht.Mann, alter: 30);
        f.Oberhaupt.ZuegeLeeren();
        foreach (var k in zuege) f.Oberhaupt.ZugHinzufuegen(w.Familien.Zug(k)!);
        return (konto, f.Oberhaupt);
    }

    static Versehrungsanbau Anbau(Stadtwirtschaft w, Person p) => Versehrungsdarstellung.Anbau(Versehrungsdarstellung.Lesen(w.Familien, p));

    static string Game => Path.GetDirectoryName(Path.GetDirectoryName(Datenpfad.Wirtschaft())!)!;

    /// <summary>Teile der Innenfigur (Wohnstube, Kontor und Rat bauen alle das Arbeitsmodell) als Text, z. B. „klappe_probe:Head:schale_l+riemen_l“.</summary>
    static string Innen(Stadtwirtschaft w, Person p, int art = 0, string gewand = "Nah_cotte") => Text(Versehrungsdarstellung.Teile(Anbau(w, p), art, stadt: false, gewand));
    static string Text(IEnumerable<Anbauteil> teile) => string.Join(" ", teile.Select(t => $"{t.Datei}:{t.Knochen}:{string.Join("+", t.Netze)}"));

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Versehrungsbild: Wohnstube, Kontor und Rat – Klappe am richtigen Auge der Innenfigur, bei jedem Gewand; andere Körper nichts", () =>
        {
            var w = NeueWirtschaft();
            var seiten = new HashSet<Koerperseite>();
            for (var i = 0; i < 40 && seiten.Count < 2; i++)
            {
                var (_, p) = Haus(w, "Haus Auge " + i, "Einaeugig");
                var seite = w.Familien.VersehrungsSeite(p, Versehrungsteil.Auge);
                seiten.Add(seite);
                var s = seite == Koerperseite.Links ? "_l" : "_r";
                foreach (var gewand in new[] { "Nah_cotte", "Nah_gugel", "Nah_rock", "Nah_kutte" })
                    Pruefe.Gleich($"klappe_probe:Head:schale{s}+riemen{s}", Innen(w, p, gewand: gewand));
                Pruefe.Gleich($"klappe_stadt:Head:schale{s}+riemen{s}", Text(Versehrungsdarstellung.Teile(Anbau(w, p), 0, stadt: true, "")));
                for (var art = 1; art < 10; art++) Pruefe.Gleich("", Innen(w, p, art)); // nur der Menschenmann ist eingepasst
            }
            Pruefe.Gleich(2, seiten.Count);
        }),

        ("Versehrungsbild: Verband innen am Bein des Bruchs, nicht unter Rock und Kutte; nach Medicus weg und der Raumstand (Wohnstube, Kontor, Rat) ändert sich", () =>
        {
            var w = NeueWirtschaft();
            var (k, p) = Haus(w, "Haus Ratsherr");
            var (_, q) = Haus(w, "Haus Einaug", "Einaeugig");
            var rat = new[] { p, q };
            string Stand() => Versehrungsdarstellung.Stand(w.Familien, rat);
            var gesund = Stand();
            Pruefe.Gleich("", Innen(w, p));
            Pruefe.Wahr(w.Gesundheit.Erkranken(k, p, Familienbuch.BruchKrankheit, stress: false, melden: false), "Bruch");
            var links = w.Familien.VersehrungsSeite(p, Versehrungsteil.Bein) == Koerperseite.Links;
            var soll = links ? "verband_probe:LeftLowerLeg:leinen_l" : "verband_probe:RightLowerLeg:leinen_r";
            Pruefe.Gleich(soll, Innen(w, p));
            Pruefe.Gleich(soll, Innen(w, p, gewand: "Nah_gugel"));
            Pruefe.Gleich("", Innen(w, p, gewand: "Nah_rock"));
            Pruefe.Gleich("", Innen(w, p, gewand: "Nah_kutte"));
            var bruch = Stand();
            Pruefe.Wahr(bruch != gesund, "neuer Bruch ändert den Stand, der Raum baut neu");
            Pruefe.Gleich(bruch, Stand());
            Pruefe.Wahr(w.Gesundheit.MedicusRufen(k, p.Nummer).Erfolg, "Medicus");
            Pruefe.Gleich("", Innen(w, p));
            Pruefe.Gleich(gesund, Stand());
            p.ZugHinzufuegen(w.Familien.Zug("Einaeugig")!);
            Pruefe.Wahr(Stand() != gesund, "neue Klappe ändert den Stand");
        }),

        ("Versehrungsbild: jedes Netz, das angebaut wird, steht in seiner Modelldatei", () =>
        {
            foreach (var seite in new[] { Koerperseite.Links, Koerperseite.Rechts })
            foreach (var stadt in new[] { true, false })
                foreach (var teil in Versehrungsdarstellung.Teile(new Versehrungsanbau(seite, seite, null), 0, stadt, "Nah_cotte"))
                {
                    var b = File.ReadAllBytes(Path.Combine(Game, "assets", "modelle", "figuren", "versehrung", teil.Datei + ".glb"));
                    using var kopf = System.Text.Json.JsonDocument.Parse(b.AsMemory(20, BitConverter.ToInt32(b, 12)));
                    var namen = kopf.RootElement.GetProperty("nodes").EnumerateArray().Select(n => n.GetProperty("name").GetString()).ToHashSet();
                    foreach (var netz in teil.Netze) Pruefe.Wahr(namen.Contains(netz), $"{teil.Datei}: {netz}");
                }
        }),

        ("Versehrungsbild: Anker der Klappe passen zu den gemalten Menschenbildern (jedes Bild genau ein Eintrag, Werte im Gesicht)", () =>
        {
            var anker = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, float[]>>(File.ReadAllText(Path.Combine(Game, "daten", "portraet_anker.json")))!;
            var bilder = Directory.GetFiles(Path.Combine(Game, "assets", "oberflaeche", "portraets", "mensch"), "*.webp").Select(f => Path.GetFileNameWithoutExtension(f)!)
                .Where(n => n.EndsWith("_schlicht", StringComparison.Ordinal) || n.EndsWith("_vornehm", StringComparison.Ordinal)).Select(n => "mensch/" + n).OrderBy(n => n, StringComparer.Ordinal);
            Pruefe.Gleich(string.Join("\n", bilder), string.Join("\n", anker.Keys.OrderBy(n => n, StringComparer.Ordinal)));
            foreach (var (bild, z) in anker)
            {
                Pruefe.Gleich(8, z.Length);
                Pruefe.Wahr(z[2] - z[0] is > 0.1f and < 0.3f && Math.Abs(z[3] - z[1]) < 0.06f, bild + ": Augenabstand und Höhe");
                Pruefe.Wahr(z[1] is > 0.25f and < 0.55f && z[0] > 0.15f && z[2] < 0.7f, bild + ": Augen im Gesicht");
                Pruefe.Wahr(z[4] is >= 0.12f and <= 1.2f && z[6] is >= 0.4f and <= 1.2f, bild + ": Riemen zur Schläfe");
                Pruefe.Wahr(z[5] is >= 0.6f and <= 1.1f && z[7] is >= 0.6f and <= 1.1f, bild + ": Riemen über die Stirn");
            }
        }),

        ("Versehrungsbild: gesund leer, Bruch → Verband am Bein des Bruchs, Medicus → wieder leer", () =>
        {
            var w = NeueWirtschaft();
            var (k, p) = Haus(w, "Haus Bruch");
            Pruefe.Wahr(Anbau(w, p).IstLeer, "gesund: nichts angebaut");
            Pruefe.Wahr(w.Gesundheit.Erkranken(k, p, Familienbuch.BruchKrankheit, stress: false, melden: false), "Bruch");
            var a = Anbau(w, p);
            Pruefe.Gleich(w.Familien.VersehrungsSeite(p, Versehrungsteil.Bein), a.Verband!.Value);
            Pruefe.Wahr(a.Klappe is null && a.Hinken is null, "nur der Verband");
            Pruefe.Wahr(w.Gesundheit.MedicusRufen(k, p.Nummer).Erfolg, "Medicus");
            Pruefe.Wahr(Anbau(w, p).IstLeer, "nach dem Medicus kein Verband");
        }),

        ("Versehrungsbild: Lahm hinkt am Bein des Bruchs, alter Zug bleibt bei neuem Bruch, Klappe an der Augenseite, Narbe baut nichts an", () =>
        {
            var w = NeueWirtschaft();
            var (k, p) = Haus(w, "Haus Lahm", "Lahm");
            var bein = w.Familien.VersehrungsSeite(p, Versehrungsteil.Bein);
            Pruefe.Gleich(bein, Anbau(w, p).Hinken!.Value);
            Pruefe.Wahr(Anbau(w, p).Verband is null, "ohne Bruch kein Verband");
            w.Gesundheit.Erkranken(k, p, Familienbuch.BruchKrankheit, stress: false, melden: false);
            var a = Anbau(w, p);
            Pruefe.Wahr(a.Hinken == bein && a.Verband == bein, "Hinken bleibt, Verband am selben Bein");

            var (_, q) = Haus(w, "Haus Auge", "Einaeugig", "Narbe");
            var b = Anbau(w, q);
            Pruefe.Gleich(w.Familien.VersehrungsSeite(q, Versehrungsteil.Auge), b.Klappe!.Value);
            Pruefe.Wahr(b.Verband is null && b.Hinken is null, "Narbe und Klappe: kein Bein");
            Pruefe.Wahr(Anbau(w, Haus(w, "Haus Fremd").Person).IstLeer, "fremde Person bleibt leer");
        }),

        ("Versehrungsbild: Bildprobe vorher/bruch/geheilt/lahm/klappe mit Seite, unbekannter Wert keine Probe, Probe geht vor dem Kern", () =>
        {
            Pruefe.Wahr(Versehrungsdarstellung.Anbau(Versehrungsdarstellung.Bildprobe("vorher", "rechts")).IstLeer, "vorher leer");
            Pruefe.Wahr(Versehrungsdarstellung.Anbau(Versehrungsdarstellung.Bildprobe("geheilt", null)).IstLeer, "geheilt leer");
            Pruefe.Gleich(Koerperseite.Links, Versehrungsdarstellung.Anbau(Versehrungsdarstellung.Bildprobe("bruch", null)).Verband!.Value);
            Pruefe.Gleich(Koerperseite.Rechts, Versehrungsdarstellung.Anbau(Versehrungsdarstellung.Bildprobe("bruch", "rechts")).Verband!.Value);
            Pruefe.Gleich(Koerperseite.Rechts, Versehrungsdarstellung.Anbau(Versehrungsdarstellung.Bildprobe("heilung", "rechts")).Verband!.Value);
            Pruefe.Gleich(Koerperseite.Rechts, Versehrungsdarstellung.Anbau(Versehrungsdarstellung.Bildprobe("lahm", "rechts")).Hinken!.Value);
            Pruefe.Gleich(Koerperseite.Links, Versehrungsdarstellung.Anbau(Versehrungsdarstellung.Bildprobe("klappe", "links")).Klappe!.Value);
            Pruefe.Wahr(Versehrungsdarstellung.Bildprobe("hand", "links") is null && Versehrungsdarstellung.Bildprobe(null, null) is null, "unbekannt: keine Probe");
            Pruefe.Wahr(Versehrungsdarstellung.Anbau(null).IstLeer, "ohne Bild leer");

            var w = NeueWirtschaft();
            var (_, p) = Haus(w, "Haus Probe", "Lahm");
            var probe = Versehrungsdarstellung.Bildprobe("vorher", null);
            Pruefe.Wahr(Versehrungsdarstellung.Anbau(Versehrungsdarstellung.Lesen(w.Familien, p, probe)).IstLeer, "Probe überdeckt den Kern");
            Pruefe.Wahr(p.Zuege.Any(z => z.Versehrung == "hinken"), "Kern unverändert");
        }),
    };
}
