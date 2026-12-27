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
    /// Jedes Stück einer Fahrt ist so lang wie der Abstand seiner Punkte. Nur auf den fertigen Bahnen am Platz mit Ringfahrbahn (<paramref name="ring"/>: die
    /// Fahrt dorthin, ihre <see cref="Platzfahrt.Bahnen"/>) zählen die Meter der gerechneten Bahn: Dort ist jede Bahn zusammen so lang wie ihre Meter, und
    /// ihre Punkte (der Zugpunkt, er schwenkt weiter aus als die Radachse) liegen zusammen höchstens 6 m weiter auseinander (gemessen in Köln −0,9 bis +5,4 m).
    /// </summary>
    public static void LaengenPassen(IReadOnlyList<Fahrtstueck> stuecke, IReadOnlyList<Kartenort> punkte, Platzfahrt? ring, string wer)
    {
        Pruefe.Gleich(stuecke.Count + 1, punkte.Count, wer);
        var bahnen = ring?.Bahnen ?? Array.Empty<Bahnteil>();
        for (var i = 0; i < stuecke.Count; i++)
            if (!bahnen.Any(b => b.VonStueck <= i && i < b.BisStueck)) Pruefe.Ungefaehr(punkte[i].Abstand(punkte[i + 1]), stuecke[i].Laenge, 1e-6);
        foreach (var b in bahnen)
        {
            var meter = stuecke.Skip(b.VonStueck).Take(b.BisStueck - b.VonStueck).Sum(s => s.Laenge);
            Pruefe.Wahr(Math.Abs(Math.Abs(b.BisMeter - b.VonMeter) - meter) < 1e-6, $"{wer}, Bahn ab Stück {b.VonStueck}: {meter:0.000} m statt {Math.Abs(b.BisMeter - b.VonMeter):0.000} m");
            var punktweg = Enumerable.Range(b.VonStueck, b.BisStueck - b.VonStueck).Sum(i => punkte[i].Abstand(punkte[i + 1]));
            Pruefe.Wahr(punktweg - meter is > -1 and < 6, $"{wer}, Bahn ab Stück {b.VonStueck}: {meter:0.0} m, im Bild {punktweg:0.0} m");
        }
    }

    /// <summary>
    /// Jedes einzelne Stück einer fertigen Bahn für sich, damit sich zwei gegenläufige Fehler nicht aufheben. Auf dem Pflaster liegen beide Enden genau dort, wo die
    /// Bahn nach so vielen Metern ist (an der Kante auf der Straßenmitte). Auf der Zufahrt behält die Fahrt die Punkte der Straße, und ihre Stücke sind alle im selben
    /// Verhältnis auf die Meter der Bahn gestreckt; der Stellplatz eines Handkarrens steht dabei an Stelle des Kantenpunkts. Gibt die Zahl der Stücke zurück.
    /// </summary>
    public static int BahnstueckeGenau(IReadOnlyList<Fahrtstueck> stuecke, IReadOnlyList<Kartenort> punkte, Bahnteil b, Marktring ring, string wer)
    {
        var kanten = Enumerable.Range(0, ring.Anschluesse.Count).Select(ring.Kantenpunkt).ToList();
        var (meter, neben) = (b.VonMeter, 0.0);
        for (var i = b.VonStueck; i <= b.BisStueck; i++)
        {
            var soll = b.Bahn.Bei(meter);
            if (!kanten.Any(k => k.Abstand(punkte[i]) < 1e-6)) neben = Math.Max(neben, punkte[i].Abstand(new Kartenort(soll.X, soll.Z)));
            if (i < b.BisStueck) meter += Math.Sign(b.BisMeter - b.VonMeter) * stuecke[i].Laenge;
        }
        if (neben < 1e-3) return b.BisStueck - b.VonStueck;

        Kartenort Strasse(Kartenort p)
        {
            for (var a = 0; a < kanten.Count; a++)
                if (ring.Stellplatz(a).Punkt.Abstand(p) < 1e-6) return kanten[a];
            return p;
        }
        var abstaende = Enumerable.Range(b.VonStueck, b.BisStueck - b.VonStueck).Select(i => Strasse(punkte[i]).Abstand(Strasse(punkte[i + 1]))).ToList();
        var streckung = Math.Abs(b.BisMeter - b.VonMeter) / abstaende.Sum();
        for (var i = 0; i < abstaende.Count; i++)
            Pruefe.Wahr(Math.Abs(stuecke[b.VonStueck + i].Laenge - abstaende[i] * streckung) < 1e-6,
                $"{wer}, Stück {b.VonStueck + i}: {stuecke[b.VonStueck + i].Laenge:0.0000} m statt {abstaende[i] * streckung:0.0000} m (Punkte bis {neben:0.000} m neben der Bahn)");
        return abstaende.Count;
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
