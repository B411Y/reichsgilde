namespace Reichsgilde.Core.Dynastie;

// ─────────────────────────────────────────────────────────────────────────────
//  Bart und Haar aus dem Charaktereditor (Etappe H2 „Haar und Bärte ins Spiel“, 12.12.2026). Wie die Kopfform: nur Aussehen, die
//  Simulation liest es nie. Der Bart steht als feste Kennung im Spielstand („bartzopf“), nicht über das Gen „bartform“ – dessen
//  Wert × Anzahl ÷ 256 verschöbe sich mit jedem neuen Bart. Das Gen bleibt für KI-Häuser und Passanten.
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>Ein Bart des Katalogs.</summary>
/// <param name="Kennung">Feste Kennung im Spielstand und in den Bartdaten der Darstellung; ändert sich nie.</param>
/// <param name="Name">Anzeigename im Editor – darf sich ändern.</param>
/// <param name="Geschlecht">Für welches Geschlecht er gebaut wurde (Startauswahl im Editor); die Auswahl prüft BaerteFuer.</param>
/// <param name="Volk">Für welches Volk er gebaut wurde (Startauswahl im Editor); die Auswahl prüft BaerteFuer.</param>
public sealed record Bartform(string Kennung, string Name, Geschlecht Geschlecht, Volk Volk)
{
    public bool NurZwergin { get; init; }
}

/// <summary>Bartfarbe als eigener Wert, auf derselben Skala wie die Haargene: Helligkeit 0 schwarz bis 255 weißblond, Rot 0 aschig bis 255 kupferrot.</summary>
public readonly record struct Bartfarbe(int Helligkeit, int Rot);

/// <summary>Die eine Stelle für die Bärte und die Regel, wer welchen Bart tragen darf.</summary>
public static class Bartkatalog
{
    /// <summary>Ausdrücklich ohne Bart. Für alle erlaubt.</summary>
    public const string KeinBart = "kein";

    /// <summary>Die Haargene, aus deren Volksrahmen die Bartfarbe kommt.</summary>
    public const string HaarHelligkeit = "haar_helligkeit", HaarRot = "haar_rot";

    /// <summary>
    /// Alle Bärte in fester Reihenfolge (die der Werkstatt). Nur abgenommene Bärte; die Quelle in der Werkstatt steht in
    /// <c>docs/architektur/dynastie.md</c>. Neue Bärte kommen ans Ende, Kennungen werden nie umbenannt.
    /// </summary>
    public static IReadOnlyList<Bartform> Baerte { get; } = new Bartform[]
    {
        new("zwerg_vollbart_41d", "Vollbart mit Goldzöpfen", Geschlecht.Mann, Volk.Zwerg),
        new("kurzbart9", "Kurzbart", Geschlecht.Mann, Volk.Zwerg),
        new("bartzopf", "Bartzopf", Geschlecht.Mann, Volk.Zwerg),
        new("gabelbart", "Gabelbart", Geschlecht.Mann, Volk.Zwerg),
        new("mensch_vollbart", "Menschen-Vollbart", Geschlecht.Mann, Volk.Mensch),
        new("zwergin_kurz", "Zwerginnen-Kurzbart", Geschlecht.Frau, Volk.Zwerg),
        new("schnurrbart", "Schnurrbart", Geschlecht.Mann, Volk.Mensch),
        new("mensch_kurzbart", "Menschen-Kurzbart", Geschlecht.Mann, Volk.Mensch),
        new("kinnbart", "Kinnbart", Geschlecht.Mann, Volk.Mensch),
        new("halbling_kurzbart", "Halbling-Kurzbart", Geschlecht.Mann, Volk.Halbling),
        new("halbling_koteletten", "Halbling-Koteletten", Geschlecht.Mann, Volk.Halbling),
        new("zwergin_flaum", "Kinnflaum", Geschlecht.Frau, Volk.Zwerg) { NurZwergin = true },
        new("zwergin_paar", "Zwei Kinnzöpfe", Geschlecht.Frau, Volk.Zwerg) { NurZwergin = true },
        new("zwergin_lang", "Langer Flechtbart", Geschlecht.Frau, Volk.Zwerg) { NurZwergin = true },
    };

    /// <summary>Der Bart zur Kennung, null bei „kein“ und bei unbekannten Kennungen.</summary>
    public static Bartform? Bart(string? kennung) => Baerte.FirstOrDefault(b => b.Kennung == kennung);

    /// <summary>
    /// Darf jemand dieses Volkes und Geschlechts überhaupt Bart tragen? Männer der Menschen, Zwerge und Halblinge; von den Frauen nur
    /// Zwerginnen; Elben nie (Nutzer 12.12.2026). Wer darf, wählt die elf bisherigen Formen, auch Zwerginnen Männerbärte und Männer den
    /// Zwerginnen-Kurzbart (Nutzer 13.12.2026, „Z1 Empfehlung“). Orks und Oger sind nicht spielbar – für sie gibt es (noch) keine wählbaren Bärte.
    /// </summary>
    public static bool DarfBart(Volk volk, Geschlecht geschlecht) => (volk, geschlecht) switch
    {
        (Volk.Mensch or Volk.Zwerg or Volk.Halbling, Geschlecht.Mann) => true,
        (Volk.Zwerg, Geschlecht.Frau) => true,
        _ => false,
    };

    /// <summary>Die Bärte, die ein Volk und Geschlecht wählen darf, in Katalogreihenfolge (ohne „kein“). Leer, wenn es keinen Bart tragen darf.</summary>
    public static IReadOnlyList<Bartform> BaerteFuer(Volk volk, Geschlecht geschlecht) =>
        !DarfBart(volk, geschlecht) ? Array.Empty<Bartform>() :
        geschlecht == Geschlecht.Frau ? Baerte : Baerte.Where(b => !b.NurZwergin).ToArray();

    /// <summary>Kleinster und größter Wert der Bartfarbe: der Rahmen der Haargene des Volkes.</summary>
    public static ((int Min, int Max) Helligkeit, (int Min, int Max) Rot) Farbspanne(Erbgutvorlage vorlage, Volk volk)
    {
        var h = vorlage.Gen(HaarHelligkeit)!.Grenzen(volk);
        var r = vorlage.Gen(HaarRot)!.Grenzen(volk);
        return ((h.Min, h.Max), (r.Min, r.Max));
    }

    /// <summary>Warum diese Bartwahl nicht geht (deutscher Satz) – null, wenn alles passt. Null-Felder sind immer erlaubt.</summary>
    public static string? Verboten(Erbgutvorlage vorlage, Volk volk, Geschlecht geschlecht, string? bart, Bartfarbe? farbe)
    {
        if (bart is not null && bart != KeinBart)
        {
            if (Bart(bart) is not { } form) return $"Den Bart „{bart}“ gibt es nicht.";
            if (!DarfBart(volk, geschlecht)) return BartlosGrund(volk, geschlecht);
            if (form.NurZwergin && (volk != Volk.Zwerg || geschlecht != Geschlecht.Frau))
                return "Diese Bartform ist nur für Zwerginnen verfügbar.";
        }
        if (farbe is { } f)
        {
            if (!DarfBart(volk, geschlecht)) return BartlosGrund(volk, geschlecht);
            var (hell, rot) = Farbspanne(vorlage, volk);
            if (f.Helligkeit < hell.Min || f.Helligkeit > hell.Max) return $"Die Helligkeit der Bartfarbe muss zwischen {hell.Min} und {hell.Max} liegen.";
            if (f.Rot < rot.Min || f.Rot > rot.Max) return $"Das Rot der Bartfarbe muss zwischen {rot.Min} und {rot.Max} liegen.";
        }
        return null;
    }

    private static string BartlosGrund(Volk volk, Geschlecht geschlecht) => volk switch
    {
        Volk.Elb => "Elben tragen keinen Bart.",
        Volk.Ork or Volk.Oger => "Für Orks und Oger gibt es keine wählbaren Bärte.",
        _ when geschlecht == Geschlecht.Frau => "Von den Frauen tragen nur Zwerginnen Bart.",
        _ => "Dieses Volk trägt keinen Bart.",
    };
}
