namespace Reichsgilde.Core.Dynastie;

// ─────────────────────────────────────────────────────────────────────────────
//  Was der Spieler im Charaktereditor am 3D-Kopf seines Oberhaupts wählt. Die Gesichtszüge selbst sind Gene (<see cref="Erbgut"/>);
//  hier stehen nur die Kopfform, die freie Hautfarbe und was der Editor überhaupt einstellen darf. Nichts davon wirkt in der Simulation.
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>Ein im Editor eingestelltes Gen: Kennung aus <c>erbgut.json</c> („nase_laenge“) und sichtbarer Wert 0–255.</summary>
public readonly record struct Genwert(string Gen, int Wert);

/// <summary>Freie Hautfarbe (Schalter „Alle Farben erlauben“): Rot, Grün und Blau je 0–255.</summary>
public readonly record struct Hautfarbe(int Rot, int Gruen, int Blau)
{
    public bool Gueltig => Rot is >= 0 and <= 255 && Gruen is >= 0 and <= 255 && Blau is >= 0 and <= 255;
}

/// <summary>Eine Kopfform: eines der Gesichter eines Volkes und Geschlechts.</summary>
/// <param name="Kennung">Feste Zahl im Spielstand: Volk (1–6) × 1000 + Geschlecht (1 Mann, 2 Frau) × 100 + <paramref name="Nummer"/>.</param>
/// <param name="Name">Name im Kopfpaket („mensch_m1“) – darf sich ändern, ohne dass ein Spielstand es merkt.</param>
public sealed record Kopfform(int Kennung, string Name, Volk Volk, Geschlecht Geschlecht, int Nummer);

/// <summary>Die eine Stelle für die Kopfformen und für das, was der Charaktereditor einstellen darf.</summary>
public static class Kopfkatalog
{
    /// <summary>Gesichter je Volk und Geschlecht.</summary>
    public const int KoepfeJeGeschlecht = 4;

    /// <summary>Die zwei Hautgene: ohne den Schalter „Alle Farben erlauben“ im Rahmen des Volkes wählbar.</summary>
    public const string HautHelligkeit = "haut_helligkeit", HautTon = "haut_ton";

    /// <summary>Das Gen der Hauer: Menschen, Zwerge, Elben und Halblinge dürfen es nicht außerhalb ihres Volksrahmens setzen (Nutzer 03.12.2026).</summary>
    public const string Hauer = "hauer";

    /// <summary>Alle Kopfformen, sortiert nach Kennung. Namen vorläufig, abzugleichen mit dem Kopfpaket.</summary>
    public static IReadOnlyList<Kopfform> Koepfe { get; } = KoepfeBauen();

    /// <summary>Die Köpfe, die ein Volk und Geschlecht wählen darf; der erste ist der Standard.</summary>
    public static IReadOnlyList<Kopfform> KoepfeFuer(Volk volk, Geschlecht geschlecht) =>
        Koepfe.Where(k => k.Volk == volk && k.Geschlecht == geschlecht).ToList();

    /// <summary>
    /// Die Kopfform zum Anzeigen: die gewählte – oder die erste ihres Volkes und Geschlechts, wenn die Person keine hat oder der Katalog die
    /// gespeicherte nicht (mehr) kennt. <see cref="Person.Kopf"/> bleibt dabei, wie es im Spielstand steht.
    /// </summary>
    public static Kopfform KopfformVon(Person p)
    {
        var koepfe = KoepfeFuer(p.Volk, p.Geschlecht);
        return koepfe.FirstOrDefault(k => k.Kennung == p.Kopf) ?? koepfe[0];
    }

    /// <summary>Ein Gesichtsgen: volle Spanne für den Spieler (Nutzer: weite Grenzen, hässliche Figuren erlaubt).</summary>
    public static bool IstGesichtsgen(GenVorlage gen) => gen.Art == Genart.Merkmal;

    /// <summary>Die Gene, die der Editor einstellen darf: alle Gesichtsgene und die zwei Hautgene, in der Reihenfolge der Vorlage.</summary>
    public static IReadOnlyList<GenVorlage> Editorgene(Erbgutvorlage vorlage) =>
        vorlage.Gene.Where(g => IstGesichtsgen(g) || g.Kennung is HautHelligkeit or HautTon).ToList();

    /// <summary>
    /// Haar und Bartwuchs (Etappe H2): im Rahmen des Volkes einstellbar wie die Hautgene. Nicht in <see cref="Editorgene"/>, damit Regler und
    /// Vorschau sie erst mit dem Reiter Bart (H4) bekommen; <see cref="Verboten"/> nimmt sie schon an. Die Bartform ist kein Gen, sondern
    /// <see cref="Bartkatalog"/>.
    /// </summary>
    public static IReadOnlyList<string> Haargene { get; } = new[] { Bartkatalog.HaarHelligkeit, Bartkatalog.HaarRot, "bartwuchs", "bartwuchs_frau", "frisur" };

    /// <summary>Alle Gene, die <c>NeuePartie.Gene</c> setzen darf: <see cref="Editorgene"/> und <see cref="Haargene"/>, in der Reihenfolge der Vorlage.</summary>
    public static IReadOnlyList<GenVorlage> Einstellbar(Erbgutvorlage vorlage) =>
        vorlage.Gene.Where(g => IstGesichtsgen(g) || g.Kennung is HautHelligkeit or HautTon || Haargene.Contains(g.Kennung)).ToList();

    /// <summary>
    /// Kleinster und größter Wert im Editor: Gesichtsgene 0–255, Hautgene im Rahmen des Volkes. Die Hauer sind nur bei Orks und Ogern frei,
    /// sonst gilt auch für sie der Rahmen des Volkes. Dieselbe Spanne gilt beim Laden für Personen aus dem Editor.
    /// </summary>
    public static (int Min, int Max) Spanne(GenVorlage gen, Volk volk) =>
        IstGesichtsgen(gen) && (gen.Kennung != Hauer || volk is Volk.Ork or Volk.Oger) ? (0, 255) : (gen.Grenzen(volk).Min, gen.Grenzen(volk).Max);

    /// <summary>Warum diese Wahl nicht geht (deutscher Satz) – null, wenn alles passt. Null-Felder sind immer erlaubt.</summary>
    public static string? Verboten(Erbgutvorlage vorlage, Volk volk, Geschlecht geschlecht, int? kopf, IReadOnlyList<Genwert>? gene, Hautfarbe? haut)
    {
        if (kopf is { } kennung && KoepfeFuer(volk, geschlecht).All(k => k.Kennung != kennung))
            return $"Den Kopf {kennung} gibt es für dieses Volk und Geschlecht nicht.";
        if (haut is { Gueltig: false }) return "Die Hautfarbe braucht für Rot, Grün und Blau Werte von 0 bis 255.";
        var erlaubt = Einstellbar(vorlage);
        var gesehen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var g in gene ?? Array.Empty<Genwert>())
        {
            if (erlaubt.FirstOrDefault(e => e.Kennung == g.Gen) is not { } gen) return $"Das Gen „{g.Gen}“ lässt sich im Charaktereditor nicht einstellen.";
            if (!gesehen.Add(g.Gen)) return $"Das Gen „{g.Gen}“ ist doppelt eingestellt.";
            var (min, max) = Spanne(gen, volk);
            if (g.Wert < min || g.Wert > max) return min == max ? $"{gen.Name}: Für dieses Volk geht nur der Wert {min}." : $"{gen.Name} muss zwischen {min} und {max} liegen.";
        }
        return null;
    }

    private static List<Kopfform> KoepfeBauen()
    {
        // Ausgeschrieben statt aus der Enum-Reihenfolge: Die Zahlen stehen im Spielstand.
        var voelker = new[]
        {
            (Volk.Mensch, 1, "mensch"), (Volk.Zwerg, 2, "zwerg"), (Volk.Elb, 3, "elb"),
            (Volk.Halbling, 4, "halbling"), (Volk.Ork, 5, "ork"), (Volk.Oger, 6, "oger"),
        };
        var koepfe = new List<Kopfform>();
        foreach (var (volk, zahl, name) in voelker)
            foreach (var (geschlecht, g, kurz) in new[] { (Geschlecht.Mann, 1, "m"), (Geschlecht.Frau, 2, "w") })
                for (var n = 1; n <= KoepfeJeGeschlecht; n++)
                    koepfe.Add(new Kopfform(zahl * 1000 + g * 100 + n, $"{name}_{kurz}{n}", volk, geschlecht, n));
        return koepfe;
    }
}
