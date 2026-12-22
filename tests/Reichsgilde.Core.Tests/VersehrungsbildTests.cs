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

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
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
