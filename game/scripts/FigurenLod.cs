namespace Reichsgilde;

// ═════════════════════════════════════════════════════════════════════════════
//  Detailstufen der Passanten-Figuren mit Fingerknochen (reine Logik, ohne Godot – FigurenLodTests übersetzt die Datei mit)
//
//  Nutzerentscheidung 14.11.2026 („Finger C mit 3 Stufen“):
//    Nah     volles Skelett, die Finger greifen (Innenräume; in der Stadt bei der nächsten Zoomstufe und in der Ego-Ansicht nahe Figuren)
//    Mittel  Skelett ohne Finger: die Fingerplätze der Haut zeigen auf den Handknochen, die Hand bleibt die halb geschlossene Ruhehand
//    Fern    VAT wie bisher (die Grenze bestimmt die vorhandene Passanten-Logik; hier nur übernommen)
//  Gegen Flattern an der Grenze Nah/Mittel eine Hysterese; der Wechsel wird über Ueberblendung Sekunden weich gemacht (Fingergewicht),
//  damit kein Griff springt. Vorbild: Unreal (Skeletal-Mesh-LOD mit Knochenreduktion, Update Rate Optimizations), Simplygon
//  (Bone Reduction: Gewichte entfernter Knochen auf den Elternknochen), O3DE (Skelett-LOD je Actor-LOD).
// ═════════════════════════════════════════════════════════════════════════════

/// <summary>Detailstufe einer Figur.</summary>
public enum FigurStufe { Nah, Mittel, Fern }

/// <summary>Wahl der Detailstufe nach Zoom, Innenraum und Abstand (Ego-Ansicht), mit Hysterese; Fingergewicht für den weichen Wechsel.</summary>
public static class FigurenLod
{
    /// <summary>Bis zu dieser Zoomstufe (Meter Bildhöhe, nächste der drei Pixel-Zoomstufen 100/50/25) zeigt die Stadt die Finger.</summary>
    public const float NahBisZoom = 25f;

    /// <summary>In der Ego-Ansicht (Zoom ohne Bedeutung) greifen Figuren bis zu so vielen Metern Abstand mit den Fingern.</summary>
    public const float EgoNahAbstand = 15f;

    /// <summary>Hysterese: Nah wird erst unterhalb Grenze × (1 − Hysterese) erreicht und erst oberhalb Grenze × (1 + Hysterese) verlassen.</summary>
    public const float Hysterese = 0.1f;

    /// <summary>Dauer der Überblendung zwischen Griff- und Ruhehand in Sekunden.</summary>
    public const float Ueberblendung = 0.3f;

    /// <summary>
    /// Bekommt eine Figur in diesem Bild eine neue Haltung? In der Stadt nur jedes <paramref name="teiler"/>-te Bild, nach Nummer gestaffelt.
    /// Eine Raumfigur (<paramref name="raumfigur"/>) steht groß im Bild, unabhängig vom Zoom der Stadt: jedes <paramref name="raumTeiler"/>-te Bild (<see cref="RaumTeiler"/>), solange Zeit vergeht (<paramref name="vergangen"/> &gt; 0), in der Pause nie.
    /// Sie kommt früher dran, wenn sie mit einem weiteren Bild länger als <see cref="RaumWarten"/> stünde (<paramref name="aufgespart"/>: Zeit seit ihrer letzten Haltung, dieses Bild eingeschlossen).
    /// <paramref name="sofort"/>: neue Bewegung oder eine Figur, die nie gestaffelt wird.
    /// </summary>
    public static bool HaltungJetzt(bool sofort, bool raumfigur, double vergangen, int bild, int nummer, int teiler, int raumTeiler = 1, double aufgespart = 0) =>
        sofort || (raumfigur ? vergangen > 0 && ((bild + nummer) % raumTeiler == 0 || aufgespart + vergangen > RaumWarten) : (bild + nummer) % teiler == 0);

    /// <summary>So lange (Sekunden) darf eine Raumfigur höchstens auf ihr Bild warten. Bricht die Bildrate plötzlich ein, käme sie sonst zu selten dran, bis <see cref="RaumTeiler"/> nachzieht.</summary>
    public const double RaumWarten = 0.0225;

    /// <summary>So viele Haltungen je Sekunde genügen einer Raumfigur. Mehr rechnet sie nur, wenn die Bildrate nicht glatt teilbar ist (dauerhaft höchstens 118; springt die Rate hoch, kurz mehr, bis <see cref="RaumTeiler"/> nachzieht).</summary>
    public const double RaumHaltungen = 60;

    /// <summary>
    /// Jedes wievielte Bild eine Raumfigur eine neue Haltung bekommt. Unter 119 Bildern je Sekunde jedes, darüber jedes zweite, dritte usw., so dass
    /// rund 60 je Sekunde bleiben. Immer ein ganzer Teiler, also bei ruhiger Bildrate gleiche Abstände: Eine feste Uhr mit 60 je Sekunde träfe bei 75 oder 144 Bildern mal nach einem, mal
    /// nach zwei oder drei Bildern, und dieser Wechsel ruckelt. <paramref name="bisher"/> bleibt bei kleinen Schwankungen (Hysterese 59,5 zu 58).
    /// </summary>
    public static int RaumTeiler(int bisher, double bildzeit)
    {
        if (bildzeit <= 0) return System.Math.Max(1, bisher);
        var rate = 1 / bildzeit;
        var teiler = System.Math.Max(1, (int)(rate / (RaumHaltungen - 0.5)));
        return teiler == bisher - 1 && rate >= (RaumHaltungen - 2) * bisher ? bisher : teiler;
    }

    /// <summary>Gleitendes Mittel der Bildzeit (rund eine halbe Sekunde) für <see cref="RaumTeiler"/>.</summary>
    public static double BildzeitMittel(double bisher, double bildzeit) =>
        bisher + (bildzeit - bisher) * System.Math.Clamp(bildzeit / 0.5, 0, 1);

    /// <summary>
    /// Neue Stufe aus der bisherigen. <paramref name="fernAbZoom"/>: Grenze der vorhandenen VAT-Logik (ab dort Fern, ohne Hysterese wie bisher).
    /// <paramref name="egoAbstand"/>: Abstand zur Kamera in der Ego-Ansicht, sonst null.
    /// </summary>
    public static FigurStufe Waehlen(FigurStufe bisher, bool innen, float zoom, float fernAbZoom, float? egoAbstand = null)
    {
        if (innen) return FigurStufe.Nah;
        if (egoAbstand is { } a)
            return NahMitHysterese(bisher, a, EgoNahAbstand) ? FigurStufe.Nah : FigurStufe.Mittel;
        if (zoom >= fernAbZoom) return FigurStufe.Fern;
        return NahMitHysterese(bisher, zoom, NahBisZoom) ? FigurStufe.Nah : FigurStufe.Mittel;
    }

    private static bool NahMitHysterese(FigurStufe bisher, float wert, float grenze) =>
        bisher == FigurStufe.Nah ? wert <= grenze * (1f + Hysterese) : wert <= grenze * (1f - Hysterese);

    /// <summary>Ob die Fingerknochen gerechnet werden (nur Nah oder solange noch überblendet wird).</summary>
    public static bool FingerRechnen(FigurStufe stufe, float fingerGewicht) => stufe == FigurStufe.Nah || fingerGewicht > 0f;

    /// <summary>Fingergewicht (0 = Ruhehand, 1 = Griff des Clips) nach <paramref name="dt"/> Sekunden: läuft linear zum Ziel der Stufe.</summary>
    public static float FingerGewicht(float bisher, FigurStufe stufe, float dt)
    {
        var ziel = stufe == FigurStufe.Nah ? 1f : 0f;
        var schritt = Ueberblendung <= 0f ? 1f : dt / Ueberblendung;
        return bisher < ziel ? System.Math.Min(ziel, bisher + schritt) : System.Math.Max(ziel, bisher - schritt);
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Stoff: Federketten an Rock, Kleid und Schürze (Auftrag 15.11.2026, tools/modelle/passanten_stoff.py)
    //    Nah     Godots SpringBoneSimulator3D über den gebackenen Kettenspuren, nur bei den nächsten StoffFederMax Figuren
    //    Mittel  nur die gebackenen Spuren des Clips
    //    Fern    die VAT backt die Spuren mit
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>Beim Arbeiten und bei Rückenlasten braucht die Figur die Handgriffe des Arbeitsmodells.</summary>
    public static bool FreiePose(string klip, bool ruecklast) =>
        !ruecklast && klip is "Gehen" or "Stehen" or "Reden";

    // Zeilen wie ProbeArten. Fehlende Schnitte behalten das Arbeitsmodell.
    // Ein weiteres Volk liefert zwei Einträge mit seinem kurzen bzw. langen Satz.
    public sealed record Gewandsatz(bool Lang, int ErsterSchnitt);
    private static readonly System.Collections.Generic.Dictionary<int, Gewandsatz> Schnitte = new()
    {
        [0] = new(false, 0),
        [1] = new(true, 5),
        // Die übrigen Völker nur in den Fällen aus FigurenBaukasten.StadtkoerperErlaubt
        [4] = new(false, 0), // z_m1
        [5] = new(true, 5),  // z_w1
        [6] = new(false, 0), // e_m1
        [7] = new(true, 5),  // e_w1
        [8] = new(false, 0), // h_m1
        [9] = new(true, 5),  // h_w1
    };

    public static Gewandsatz? Gewand(int art) => Schnitte.TryGetValue(art, out var satz) ? satz : null;

    public static bool Stadtgewand(int art, bool innen, bool ruecklast, string klip) =>
        !innen && FreiePose(klip, ruecklast) && Gewand(art) != null;

    /// <summary>
    /// Welche Zeile der gebackenen Stufe das Arbeitsmodell zeigt. Menschen gehen darin mit dem gemeinsamen „Gehen“, alle anderen mit ihrer
    /// eigenen Gangart: Deren drei Clips stehen hinter den gemeinsamen, in der Folge 1, 2, 0. Was nicht gebacken ist, zeigt die erste Zeile.
    /// </summary>
    public static int GebackeneZeile(string[] gemeinsam, int art, bool gehtFrei, int gang, string klip) =>
        !gehtFrei ? System.Math.Max(0, System.Array.IndexOf(gemeinsam, klip))
        : art < 2 ? System.Array.IndexOf(gemeinsam, "Gehen") : gemeinsam.Length + (gang + 2) % 3;

    /// <summary>Welche Fassung eine Figur mit Stufe-20-Körper zeigt. Immer genau eine.</summary>
    public enum Fassung { Arbeitsmodell, Nahkoerper, Fernfassung }

    public static Fassung Stadtfassung(bool freiePose, bool hatKleid, bool fern) =>
        !freiePose ? Fassung.Arbeitsmodell : hatKleid && fern ? Fassung.Fernfassung : Fassung.Nahkoerper;

    /// <summary>Körper mit Gewand, deren Haarkapseln von den Menschenwerten abweichen (KleiderHaarkapseln).</summary>
    public static bool EigeneHaarkapseln(int art) => art > 1 && Gewand(art) != null;

    // Im Zentrum von Zoom 25 bleibt die Stofffeder aktiv. Weiter außen und
    // ab Zoom 29 übernimmt die VAT. Unterschiedliche Grenzen verhindern Flattern.
    public static bool GewandFern(bool bisher, float zoom, float achsabstand) =>
        zoom + .5f * achsabstand >= (bisher ? 27f : 29f);

    /// <summary>Ferne Figur kurz vor der Grenze (3 m): Ihr Nahkörper entsteht schon, wenn niemand ihn dringender braucht.</summary>
    public static bool NahBald(float zoom, float achsabstand) => zoom + .5f * achsabstand < 28.5f;

    /// <summary>Bahnen je Rock und Glieder je Bahn; die Knochen heißen <c>Stoff_&lt;Bahn&gt;_&lt;Glied&gt;</c>, Glied 3 ist der Endknochen am Saum.</summary>
    public const int StoffBahnen = 8, StoffGlieder = 3;

    /// <summary>So viele Figuren rechnen ihren Stoff zugleich mit der Feder (die nächsten an der Kamera); alle übrigen zeigen die gebackene Bewegung.</summary>
    public const int StoffFederMax = 12;

    /// <summary>Halbmesser der Kollisionskörper im Modellraum (Meter), wie in passanten_stoff.py: Oberschenkel, Schienbein, Kettengelenk, Gesäß.</summary>
    public const float StoffSchenkel = 0.022f, StoffSchienbein = 0.055f, StoffGelenk = 0.008f, StoffGesaess = 0.10f;

    /// <summary>Feder: Zug zur gebackenen Haltung und Dämpfung (ohne Schwerkraft: die Ruhelage ist die gebackene Haltung, nichts sackt durch den Sitz).</summary>
    public const float StoffSteife = 2.5f, StoffDaempfung = 0.4f;

    /// <summary>Bewegt sich eine Figur in einem Bild weiter als so viele Meter (Platzwechsel, Raum betreten), beginnt ihre Feder neu aus der gebackenen Haltung.</summary>
    public const float StoffSprung = 1.0f;

    /// <summary>Wer schon federt, zählt mit diesem Anteil seines Abstands: Kein Hin und Her zwischen zwei gleich weiten Figuren.</summary>
    public const float StoffTreue = 0.8f;

    public static string StoffKnochen(int bahn, int glied) => $"Stoff_{bahn}_{glied}";

    /// <summary>
    /// Welche Figuren federn: die höchstens <paramref name="max"/> nächsten (Abstand in Metern; negativ = kommt nicht in Frage, etwa nicht Nah
    /// oder nicht im Bild). Wer schon federt (<paramref name="bisher"/>), behält bei fast gleichem Abstand den Platz; bei Gleichstand gewinnt die kleinere Stelle.
    /// </summary>
    public static bool[] StoffWaehlen(System.Collections.Generic.IReadOnlyList<float> abstand, System.Collections.Generic.IReadOnlyList<bool> bisher, int max)
    {
        var wahl = new bool[abstand.Count];
        if (max <= 0) return wahl;
        var folge = new System.Collections.Generic.List<(float Wert, int Stelle)>();
        for (var i = 0; i < abstand.Count; i++)
            if (abstand[i] >= 0f) folge.Add((bisher[i] ? abstand[i] * StoffTreue : abstand[i], i));
        folge.Sort((a, b) => a.Wert != b.Wert ? a.Wert.CompareTo(b.Wert) : a.Stelle.CompareTo(b.Stelle));
        for (var i = 0; i < folge.Count && i < max; i++) wahl[folge[i].Stelle] = true;
        return wahl;
    }

    /// <summary>Ob die Feder neu beginnen muss: Die Figur ist in einem Bild weiter gesprungen als <see cref="StoffSprung"/>.</summary>
    public static bool StoffNeuBeginnen(float wegMeter) => wegMeter > StoffSprung;
}
