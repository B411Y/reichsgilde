using System.IO.Compression;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;

/// <summary>Unveränderliche Texte je Testlauf. Geänderte Fassungen und laufende Partien bleiben beim einzelnen Test.</summary>
static class Testdaten
{
    static readonly Lazy<string> Wirtschaftstext = new(() => TestJson.MitLf(File.ReadAllText(Datenpfad.Wirtschaft())));
    public static string WirtschaftJson => Wirtschaftstext.Value;

    /// <summary>
    /// Die Marktplätze mit dem alten Platzmodell (Baustein „markt“: Brunnen, Kreuz, feste Stände, Halt vor dem Pflaster). Der Platz mit Ringfahrbahn hat
    /// eigene Bahnen und Halte, sie prüfen MarktringTests, MarktfensterTests und MarktbuchungTests.
    /// </summary>
    public static List<Kartengebaeude> AltePlaetze(Stadtkarte karte) => karte.Marktplaetze.Where(m => m.Katalog == Stadtkarte.MarktKatalog).ToList();

    /// <summary>
    /// Jedes einzelne Stück einer Fahrt hat genau seine Länge (1e-6), damit sich zwei gegenläufige Fehler nie aufheben. Der Sollwert hängt fest am Abschnitt der Fahrt
    /// (<paramref name="ring"/>: dieselbe Fahrt am Platz mit Ringfahrbahn), nicht an dem, was gerade passt:
    /// • außerhalb der fertigen Bahnen der Abstand der beiden Punkte;
    /// • im Ring die Meter der <see cref="Ringbewegung"/> zwischen den beiden Punkten (der Zugpunkt schwenkt aus, die Sehne ist hier kein Maß);
    /// • auf der Zufahrt (ein <see cref="Strassenteil"/> mit genau diesen Stücken) der Abstand auf der Straße, für alle Stücke im selben Verhältnis auf die Meter der Bahn gestreckt.
    /// Gibt zurück, wie viele Stücke im Ring und auf Zufahrten lagen.
    /// </summary>
    public static (int Ring, int Zufahrt) LaengenPassen(IReadOnlyList<Fahrtstueck> stuecke, IReadOnlyList<Kartenort> punkte, Platzfahrt? ring, string wer, Marktring? platz = null)
    {
        Pruefe.Gleich(stuecke.Count + 1, punkte.Count, wer);
        void Genau(int i, double soll, string wo)
        {
            var fehler = Math.Abs(stuecke[i].Laenge - soll);
            Pruefe.Wahr(fehler <= 1e-6 && fehler <= 1e-6 * Math.Max(soll, 1e-9) + 1e-12, $"{wer}, Stück {i} ({wo}): {stuecke[i].Laenge:0.0000000} m statt {soll:0.0000000} m");
        }
        var bahnen = ring?.Bahnen ?? Array.Empty<Bahnteil>();
        for (var i = 0; i < stuecke.Count; i++)
        {
            var zahl = bahnen.Count(b => b.VonStueck <= i && i < b.BisStueck);
            Pruefe.Wahr(zahl <= 1, $"{wer}, Stück {i} liegt auf {zahl} Bahnen");
            if (zahl == 0) Genau(i, punkte[i].Abstand(punkte[i + 1]), "Weg");
        }
        if (bahnen.Count == 0) return (0, 0);
        Pruefe.Wahr(platz is not null, $"{wer}: ohne Platz lassen sich die Bahnen nicht prüfen");
        var kanten = Enumerable.Range(0, platz!.Anschluesse.Count).Select(platz.Kantenpunkt).ToList();
        var (imRing, zufahrt, ringteile) = (0, 0, 0);
        foreach (var b in bahnen)
        {
            var meter = Math.Abs(b.BisMeter - b.VonMeter);
            if (ring!.Teile.SingleOrDefault(t => t.VonStueck == b.VonStueck && t.BisStueck == b.BisStueck) is { } teil)
            {
                Pruefe.Wahr(Math.Abs(teil.Meter - meter) < 1e-6, $"{wer}, Zufahrt {teil.Anschluss}: {meter:0.000000} m auf der Bahn, {teil.Meter:0.000000} m in der Straße");
                // Die Straße führt bis zur Mitte der Platzkante. Am inneren Ende der Zufahrt steht an ihrer Stelle beim Handkarren der Stellplatz und beim Pferdewagen,
                // der aus dem Ring kommt, das Ende seiner Bahn im Ring; nur dieser eine Punkt wird ersetzt, und nur wenn er genau einer davon ist
                var (innen, kante) = (teil.Hinein ? b.BisStueck : b.VonStueck, kanten[teil.Anschluss]);
                var erlaubt = ring.Ring is null ? platz.Stellplatz(teil.Anschluss).Punkt : teil.Hinein ? kante : new Kartenort(ring.Ring.Punkte[^1].X, ring.Ring.Punkte[^1].Z);
                Pruefe.Wahr(punkte[innen].Abstand(erlaubt) < 1e-6, $"{wer}, Zufahrt {teil.Anschluss}: inneres Ende {punkte[innen]} statt {erlaubt}");
                Kartenort Strasse(int i) => i == innen ? kante : punkte[i];
                var abstaende = Enumerable.Range(b.VonStueck, b.BisStueck - b.VonStueck).Select(i => Strasse(i).Abstand(Strasse(i + 1))).ToList();
                for (var i = 0; i < abstaende.Count; i++) Genau(b.VonStueck + i, abstaende[i] * meter / abstaende.Sum(), $"Zufahrt {teil.Anschluss}");
                zufahrt += abstaende.Count;
                continue;
            }
            Pruefe.Wahr(ring.Ring is not null && ++ringteile == 1, $"{wer}, Bahn ab Stück {b.VonStueck}: weder Zufahrt noch der eine Weg im Ring");
            var soll = ring.Ring!.Punkte;
            Pruefe.Wahr(Math.Abs(soll[^1].Meter - meter) < 1e-6, $"{wer}, Ring: {meter:0.000000} m statt {soll[^1].Meter:0.000000} m");
            Pruefe.Wahr(kanten.Any(k => k.Abstand(punkte[b.VonStueck]) < 1e-6) || punkte[b.VonStueck].Abstand(new Kartenort(soll[0].X, soll[0].Z)) < 1e-6, $"{wer}, Ring: beginnt bei {punkte[b.VonStueck]}");
            var bei = 0;
            for (var i = b.VonStueck; i < b.BisStueck; i++)
            {
                var vorher = bei++;
                while (bei < soll.Count && punkte[i + 1].Abstand(new Kartenort(soll[bei].X, soll[bei].Z)) >= 1e-6) bei++;
                Pruefe.Wahr(bei < soll.Count, $"{wer}, Ring: Punkt {i + 1} liegt nicht auf der Bahn");
                Genau(i, soll[bei].Meter - soll[vorher].Meter, "Ring");
                imRing++;
            }
            Pruefe.Gleich(soll.Count - 1, bei, $"{wer}, Ring: letzter Punkt");
        }
        return (imRing, zufahrt);
    }

    /// <summary>Nur den entpackten, auf das aktuelle Format gehobenen Text teilen. Jeder Test lädt seine eigene Partie.</summary>
    public static readonly Lazy<string> Greybox1406 = new(() =>
    {
        var datei = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(Datenpfad.Wirtschaft())))!,
            "tests", "Reichsgilde.Core.Tests", "Spielstaende", "format2-greybox-herbst1406.json.gz");
        using var gz = new GZipStream(File.OpenRead(datei), CompressionMode.Decompress);
        using var leser = new StreamReader(gz);
        return Speicherung.AltesFormatHeben(leser.ReadToEnd());
    });

    /// <summary>Für den Partieaufbau je Testklasse eine eigene Vorlage. Nie direkt an KarteSetzen geben,
    /// denn das bindet die Bauflächen der jeweiligen Stadt an die Karte.</summary>
    public static Lazy<Stadtkarte> Startkarte(string kennung) => new(() => Stadtkarte.AusDatei(Datenpfad.Karte(kennung)));

    /// <summary>
    /// Eine eigene Partiekarte zum Verbrauchen – für <c>Partieaufbau.Erstellen</c> oder <c>KarteSetzen</c>: dieselbe Kopie, wie sie das Spiel für jede
    /// Partie macht (<see cref="Stadtkarte.MitBelegung"/>), mit eigener Gebäudeliste, eigenem Gelände und eigenen Bauflächen. Die Kartendatei wird je Faden
    /// einmal gelesen; die Vorlage selbst bekommt niemand. Geteilt sind nur die unveränderlichen Kartendaten (Wege, Mauern, Gewässer, Zonen) und die daraus
    /// gerechneten Formen (<see cref="Kartenformen"/>). Wer an diesen Listen etwas ändert oder die Geometrie selbst prüft, lädt die Karte aus der Datei;
    /// eine veränderte Vorlage fällt beim nächsten Abruf auf.
    /// </summary>
    public static Stadtkarte Partiekarte(string kennung)
    {
        var vorlagen = _partievorlagen ??= new(StringComparer.Ordinal);
        if (!vorlagen.TryGetValue(kennung, out var v))
        {
            var karte = Stadtkarte.AusDatei(Datenpfad.Karte(kennung));
            vorlagen[kennung] = v = (karte, Listen(karte));
        }
        Pruefe.Wahr(Listen(v.Karte).SequenceEqual(v.Listen, ReferenceEqualityComparer.Instance), $"Die gemeinsame Vorlage der Karte {kennung} wurde verändert");
        return v.Karte.MitBelegung(v.Karte.Start!, new Dictionary<string, string?>());
    }

    // je Faden: Der parallele Lauf teilt so keine Karte zwischen zwei Klassen, die gleichzeitig laufen
    [ThreadStatic] static Dictionary<string, (Stadtkarte Karte, object?[] Listen)>? _partievorlagen;

    /// <summary>Alles, was die Partiekarten einer Vorlage gemeinsam haben, Eintrag für Eintrag.</summary>
    static object?[] Listen(Stadtkarte k) => new IEnumerable<object?>[]
    {
        k.Wege, k.Mauern, k.Bauzonen, k.RestflaechenOderLeer(), k.Wasser, k.Gelaende, k.Haefen, k.Uebergaenge, k.Vorkommen,
        k.Natur.Flaechen, k.Natur.Felder, k.Natur.Pflanzen, k.Felsen?.Stuecke ?? new(), k.Gebaeude,
    }.SelectMany(l => l.Prepend(null)).ToArray();

    /// <summary>Jede gesuchte Stelle muss genau einmal vorkommen, auch bei den Gegenproben mit ungültigen Werten.</summary>
    static string Ersetzen(params (string Alt, string Neu)[] ersetzen)
    {
        var json = WirtschaftJson;
        foreach (var (alt, neu) in ersetzen)
        {
            var stelle = json.IndexOf(alt, StringComparison.Ordinal);
            Pruefe.Wahr(stelle >= 0 && json.IndexOf(alt, stelle + alt.Length, StringComparison.Ordinal) < 0, $"„{alt}“ genau einmal in wirtschaft.json");
            json = json.Replace(alt, neu);
        }
        return json;
    }

    public static Wirtschaftsdaten Mit(params (string Alt, string Neu)[] ersetzen) => Wirtschaftsdaten.AusJson(Ersetzen(ersetzen));

    public static readonly (string Alt, string Neu) OhneGewitter = ("\"chance\": 0.25,\n    \"dauerMinuten\"", "\"chance\": 0,\n    \"dauerMinuten\"");
    public static readonly (string Alt, string Neu) SpringtNie = ("\"chanceJeStunde\": 0.15", "\"chanceJeStunde\": 0");
    public static readonly Lazy<string> OhneGewitterUndSprungJson = new(() => Ersetzen(OhneGewitter, SpringtNie));

    // Wirtschaftsdaten kann alte Betriebsarten nachtragen. Jede Klasse hält ihren eigenen Bestand.
    public static Lazy<Wirtschaftsdaten> OhneGewitterUndSprung() => new(() => Wirtschaftsdaten.AusJson(OhneGewitterUndSprungJson.Value));
}
