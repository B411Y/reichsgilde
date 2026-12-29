using System.Numerics;
using Reichsgilde.Core;

namespace Reichsgilde;

/// <summary>
/// Welches Modell der Schmied je Betriebsstufe zeigt und welche Knoten der Neubau-Modelle in der Stadt zu sehen sind
/// (nur Darstellung, kennt Godot nicht – SchmiedmodellTests.cs). Stufe 1 (Gießerei) ist <c>schmied_s1_flach</c>, Stufe 2 (Schmiede)
/// <c>schmied_s2</c>, Stufe 3 (Goldschmiede) <c>schmied_s3</c>, alle je eine Szene für Stadt und Räume.
/// <c>--schmiedalt=1</c> zeigt nur auf Stufe 1 den Vorgänger (alte getrennte Modelle) zum Vergleich.
/// </summary>
public static class Schmiedmodell
{
    /// <summary>Das alte Außenmodell (Knoten „Stufe1“ bis „Stufe3“), zugleich der Schlüssel im Katalog.</summary>
    public const string AltAussen = "gebaeude/schmied";
    /// <summary>Der alte Innenraum (eigene Datei).</summary>
    public const string AltInnen = "innen/schmied_innen";
    /// <summary>Stufe 1, flacher Torbogen (vom Nutzer abgenommen, 21.12.2026).</summary>
    public const string Eins = "gebaeude/neubau/schmied_s1_flach";
    /// <summary>Stufe 2 mit Ostflügel, Quergiebel und Gaube (Nutzer, 22.12.2026).</summary>
    public const string Zwei = "gebaeude/neubau/schmied_s2";
    /// <summary>Stufe 3 mit zweiter Gaube, zweitem Schornstein und zweiter Esse (Nutzer N1-10 bis N1-12, 22.12.2026).</summary>
    public const string Drei = "gebaeude/neubau/schmied_s3";

    /// <summary>Die feine Einrichtung im Raum der Stufe 2 (Stadtansicht.SchmiedAusstattung.cs).</summary>
    public const string Ausstattung = "innen/schmied_s2_ausstattung";

    /// <summary>Welche Knoten des Raums das Netz welches Knotens der Ausstattung bekommen: der Blasebalg klein und groß und die Schürzen.</summary>
    public static readonly (string Raum, string Ersatz)[] AusstattungsTausch =
        [("Grundausstattung", "Blasebalg_Klein"), ("Einrichtung_Blasebalg", "Blasebalg_Gross"), ("Einrichtung_Schuerzen", "Schuerzen")];

    /// <summary>Die Einrichtung im Raum der Stufe 1 (Stadtansicht.SchmiedAusstattungEins.cs) und der Ordner ihrer Bilder.</summary>
    public const string AusstattungEins = "innen/schmied_s1_ausstattung", AusstattungEinsOrdner = "res://assets/modelle/innen/";

    /// <summary>Diese Knoten des Raums der Stufe 1 bekommen das Netz des gleichnamigen Knotens der Einrichtung; das Glutbett erst nach dem Aufbau der Flammen.</summary>
    public static readonly string[] AusstattungEinsTausch = ["Esse", "Rauchfang"];
    public const string AusstattungEinsGlut = "Glutbett";

    /// <summary>
    /// Der erste Arbeitsplatz der Stufe 1 steht mit der Einrichtung am Amboss (Ort im Raum, Drehung um die Hochachse in Grad; gemessen an 22
    /// aufgezeichneten Figuren, 26.12.2026). Das Werkstück liegt mit seiner Mitte 4 cm über der Bahn des Ambosses.
    /// </summary>
    public static readonly (string Anker, Vector3 Ort, float Grad)[] AusstattungEinsAnker =
        [("Arbeit_1_Haemmern", new(-3.515f, 0.314f, 1.454f), -30f), ("Werkstueck_1", new(-2.98f, 1.169f, 0.935f), 0f)];

    /// <summary>Ab diesem Abstand (Meter, Kamera zur Mitte des Teils) stehen die Fernstufen <c>_40</c> (mittel) und <c>_15</c> (grob). Von den Blickpunkten aus bleibt fast alles nah.</summary>
    public const float AusstattungEinsMittel = 7f, AusstattungEinsGrob = 14f;

    /// <summary>Alle Bilder der Einrichtung der Stufe 1 (die Datei verweist auf sie): Sie laden im Hintergrund, bevor das Modell sie braucht.</summary>
    public static readonly string[] AusstattungEinsBilder =
    [
        "schmied_s1_amboss_farbe.jpg", "schmied_s1_amboss_normal.png", "schmied_s1_amboss_orm.png", "schmied_s1_blasebalg_farbe.jpg",
        "schmied_s1_blasebalg_normal.png", "schmied_s1_blasebalg_orm.png", "schmied_s1_esse_farbe.jpg", "schmied_s1_esse_normal.png",
        "schmied_s1_glut_farbe.jpg", "schmied_s1_glut_leuchten.jpg", "schmied_s1_glut_normal.png", "schmied_s1_kohle_farbe.jpg",
        "schmied_s1_kohle_normal.png", "schmied_s1_kohle_orm.png", "schmied_s1_rauchfang_farbe.jpg", "schmied_s1_rauchfang_normal.png",
        "schmied_s1_stabeisen_farbe.jpg", "schmied_s1_stabeisen_normal.png", "schmied_s1_stabeisen_orm.png", "schmied_s1_trog_farbe.jpg",
        "schmied_s1_trog_normal.png", "schmied_s1_werkbank_farbe.jpg", "schmied_s1_werkbank_normal.png", "schmied_s1_zangen_farbe.jpg",
        "schmied_s1_zangen_normal.png", "schmied_s1_zangen_orm.png",
    ];

    /// <summary>
    /// Wohin die rechte Hand am Zuggriff des Blasebalgs greift (Raum der Stufe 2): nur wer zieht (Bewegung „Blasebalg“), sonst null – dann hängt
    /// der Griff senkrecht, wie er gebaut ist. X und Z sind der Versatz neben der Aufhängung des Riemens am Hebel, Y die Höhe im Raum (Meter), je
    /// Volk und Geschlecht am Netz der Figuren gemessen (25.12.2026). Orks greifen ohne Versatz.
    /// </summary>
    public static Vector3? BalgGriffHand(Volk volk, bool frau, string bewegung) => bewegung != "Blasebalg" ? null : (volk, frau) switch
    {
        (Volk.Mensch, false) => new(-0.04f, 1.68f, 0.03f), (Volk.Mensch, true) => new(-0.03f, 1.51f, 0.10f),
        (Volk.Elb, false) => new(-0.07f, 1.69f, 0.08f), (Volk.Elb, true) => new(-0.05f, 1.58f, 0.13f),
        (Volk.Halbling, false) => new(0.02f, 1.52f, 0.10f), (Volk.Halbling, true) => new(0.01f, 1.52f, 0.10f),
        (Volk.Zwerg, false) => new(0.04f, 1.70f, -0.06f), (Volk.Zwerg, true) => new(0.04f, 1.68f, -0.04f),
        _ => null,
    };

    /// <summary>
    /// Riemen und Griff als ein gerader Zug vom Aufhängepunkt am Hebel zur Hand: beide um dieselbe Drehung aus der Senkrechten geneigt, die Mitte des
    /// Griffs an der Hand, der Riemen füllt den Rest. Ohne Hand senkrecht wie gebaut. Die Maße kommen aus den Netzen: Oberkante und halbe Höhe des
    /// Griffs und Länge des Riemens (er reicht ein Stück in den Griff).
    /// </summary>
    /// <returns>Drehung, neue Länge des Riemens und neuer Ort der Oberkante des Griffs (auf seiner Achse).</returns>
    public static (Quaternion Drehung, float Riemen, Vector3 GriffOben) BalgZug(Vector3 aufhaengung, Vector3? hand, float griffOben, float griffHalb, float riemenLaenge)
    {
        if (hand is not { } h) return (Quaternion.Identity, riemenLaenge, new(aufhaengung.X, griffOben, aufhaengung.Z));
        var weg = new Vector3(h.X, h.Y - aufhaengung.Y, h.Z);
        var richtung = Vector3.Normalize(weg);
        var riemen = MathF.Max(weg.Length() - griffHalb, 0.04f);
        var ueberlappung = riemenLaenge - (aufhaengung.Y - griffOben);
        return (Griffgeometrie.Ausrichten(-Vector3.UnitY, richtung), riemen, aufhaengung + richtung * (riemen - ueberlappung));
    }

    /// <summary>Wie ein Knoten des Neubaus in der Stadt zu sehen ist.</summary>
    public enum Stadtsicht { NachZustand, NurNah, NurFern, Nie }

    /// <summary>Das Außenmodell zu <paramref name="datei"/> (Modellschlüssel des Katalogs) in der dargestellten Stufe; andere Dateien bleiben.</summary>
    public static string Aussen(string datei, int modellstufe, bool alt) =>
        datei != AltAussen ? datei : modellstufe switch
        {
            1 when !alt => Eins,
            2 => Zwei,
            3 => Drei,
            _ => AltAussen,
        };

    /// <summary>Die Datei des Innenraums der Gießerei in der dargestellten Stufe.</summary>
    public static string Innen(int modellstufe, bool alt) => modellstufe switch
    {
        1 when !alt => Eins,
        2 => Zwei,
        3 => Drei,
        _ => AltInnen,
    };

    /// <summary>Ein Neubau-Modell (eine Szene für Stadt und Räume, Nah- und Fernteile, Wappenschild)?</summary>
    public static bool IstNeubau(string datei) => datei is Eins or Zwei or Drei;

    /// <summary>
    /// Faktor des hellen Holzstoffs der Goldschmiede (linear). Muss zu <c>ZIER_F</c> in <c>tools/modelle/schmied_s3/zier_farbe.py</c> passen:
    /// Dort steht das bisherige Holz mit 1/Faktor in der Eckenfarbe, das Schnitzwerk höher.
    /// </summary>
    public const float HolzFaktor = 3.5f;

    /// <summary>
    /// Bekommt diese Fläche den hellen Holzstoff? Nur Honigholz mit Eckenfarbe (Goldschmiede). Stufe 1 und 2 haben keine Eckenfarbe und
    /// bleiben beim Stoff aus der Datei.
    /// </summary>
    public static bool HellesHolz(string material, bool eckenfarbe) => eckenfarbe && material == "Schmied_Honig";

    /// <summary>
    /// Muss das Haus beim Stufenwechsel neu gebaut werden? Nur wenn sich die Datei ändert: Der Vergleich der aufgelösten Pfade erkennt
    /// auch den Wechsel zwischen zwei Neubauten.
    /// </summary>
    public static bool Wechselt(int alteStufe, int neueStufe, bool alt) =>
        Aussen(AltAussen, alteStufe, alt) != Aussen(AltAussen, neueStufe, alt);

    /// <summary>Teile, die wie das Dach nur in der Nähe stehen (bei Zoom 50 steht dafür „FernDach“).</summary>
    public static bool Nahteil(string name) => name is "Nahdetails" or "Ausbau_Raum_Werk" or "Ausbau_Raum_Lager"
        or "Decke_Werk" or "Decke_Lager" or "Tuer_Werk_Lager" or "Tuer_Lager_Werk" or "Esse" or "Glutbett" or "Rauchfang" or "Schleifbock";

    /// <summary>
    /// Sichtbarkeit eines Knotens in der Stadt (Ausblendregel aus <c>tools/modelle/schmied_s2/LIESMICH.md</c>): Bedienziele, Grundausstattung und
    /// gekaufte Einrichtung gibt es nur im Raum; das Nebentor (<c>Bedienung_Karren_Hoftor</c>) ist Außenwand und bleibt. Der Schleifbock steht nur nah
    /// im offenen Tor. „Geruest“, „Leerstand“, „Stufe…“, „Wappen“ und „Fahne“ folgen dem Zustand.
    /// </summary>
    public static Stadtsicht Sicht(string name)
    {
        if (name == "FernDach") return Stadtsicht.NurFern;
        if (Nahteil(name)) return Stadtsicht.NurNah;
        if (name == "Bedienung_Karren_Hoftor") return Stadtsicht.NachZustand;
        if (name.StartsWith("Bedienung_") || name.StartsWith("Einrichtung_") || name == "Grundausstattung") return Stadtsicht.Nie;
        return Stadtsicht.NachZustand;
    }

    /// <summary>
    /// Welche Netze auf der Baustelle mitwachsen: das ganze Haus der Nahstufe, ohne Ferndach, Bedienziele und Einrichtung und ohne alles, was erst
    /// zum fertigen Betrieb gehört (Schild, Fahne, Gerüst des Umbaus, Bretter des Leerstands).
    /// </summary>
    public static bool ImRohbau(string name) =>
        Sicht(name) is Stadtsicht.NachZustand or Stadtsicht.NurNah && name is not ("Geruest" or "Leerstand" or "Wappen" or "Fahne");

    /// <summary>
    /// Welche gekaufte Einrichtung einen festen Knoten ersetzt (Kennung der Einrichtung), sonst null: die Eisentür die Holztür, der Große Blasebalg den kleinen
    /// Handblasebalg der Grundausstattung. Mit dem Kauf ist genau eine Fassung zu sehen (Raum: <c>md.Ersetzt</c>, Stadt: <c>SchmiedTuerSetzen</c>).
    /// </summary>
    public static string? ErsetztDurch(string name) => name switch
    {
        "Holztuer" => "Eisentuer",
        "Grundausstattung" => "Blasebalg",
        _ => null,
    };

    /// <summary>
    /// Wirft das Licht einer Esse Schatten? Nicht bei Schattenqualität „Niedrig“ (Voreinstellung Niedrig) und nur, solange ihr Raum gezeigt wird:
    /// Im Lager oder Kontor rechnet niemand die Schatten des Werkraums.
    /// </summary>
    public static bool EsseWirftSchatten(bool niedrig, string lichtraum, string? gezeigterRaum) => !niedrig && lichtraum == gezeigterRaum;

    /// <summary>So lange (Sekunden) braucht die Glut, bis sie ganz auf den Blasebalg anspricht oder wieder ruhig ist.</summary>
    public const float BalgAnlauf = 1.5f;

    /// <summary>
    /// Wie viel heller Glut und Licht der Esse durch den Blasebalg sind (1 = niemand pumpt): beim Pumpen immer 8 %, dazu bis 17 % mit jedem Zug.
    /// </summary>
    /// <param name="pumpen">Wie weit die Esse schon anspricht (0–1).</param>
    /// <param name="zug">Stand in der Schleife der Figur (0–1): bei 0 ist der Hebel oben, bei 0,5 ganz heruntergezogen und die Luft in der Glut.</param>
    public static float Balgschub(float pumpen, double zug) => 1f + pumpen * (0.08f + 0.085f * (1f - MathF.Cos((float)zug * MathF.Tau)));

    /// <summary>
    /// So weit rückt das Licht vom Anker des Modells (Mitte der Glut) nach oben und zur Öffnung hin (m). Die Esse schirmt es ab: Direkt über der Glut käme es
    /// erst 2,4 m vor dem Sockel auf den Boden, so ab etwa 1,2 m. Es steht für die ganze glühende Fläche samt der hellen Rückwand.
    /// </summary>
    public static readonly Vector3 EssenlichtVersatz = new(0, 0.14f, 0.15f);

    /// <summary>Durchmesser des Essenlichts für seine Schattenkante (m): nah am Werfer scharf, weiter weg weich. Ab 0,05 m wird im breiten Halbschatten das Muster der Weichzeichnung sichtbar.</summary>
    public const float EssenlichtGroesse = 0.03f;

    /// <summary>
    /// Schattenwerfer im Licht der Esse, die sich nie bewegen und immer zu sehen sind: Sie werfen ihn über ein gemeinsames Netz (<c>Stadtansicht.EssenwerferNetz</c>), sie selbst und
    /// ihre Fernstufen nicht. Der Blasebalg steht nicht dabei: Sein Balg bewegt sich, und die Fassung wechselt mit dem Kauf.
    /// </summary>
    public static bool EssenwerferFest(string name) => name is "Esse" or "Rauchfang" or "Ausstattung_Amboss" or "Ausstattung_Trog" or "Blasebalg_Gestell" or "Bedienung_Produktion_Amboss"
        or "Ausstattung_Halle"; // Nur Stufe 2: Der Trog steckt im gemeinsamen Netz der Halle

    /// <summary>
    /// Was im Licht einer Esse Schatten wirft (samt Fernstufen <c>_40</c>, <c>_15</c>, <c>_35</c> und <c>_08</c>): die Esse selbst mit Herdkante, Wangen und Sockel und
    /// ihr Rauchfang, dazu Amboss, Trog und Blasebalg. So fällt das Licht nur durch die Öffnung in den Raum. Das Glutbett nicht, dicht darüber sitzt das Licht.
    /// Alles andere zeichnet die Schattenkarte nicht: Werkbank und Stabeisen stehen außerhalb der Reichweite, Zangen und Riemen sind zu klein.
    /// </summary>
    public static bool WirftEssenschatten(string name) => OhneFernstufe(name) is
        "Esse" or "Rauchfang" or // alle Stufen, auch die Nebenesse der Goldschmiede
        "Ausstattung_Amboss" or "Ausstattung_Trog" or "Blasebalg_Gestell" or "Blasebalg_Koerper" or "Blasebalg_Oberbrett" // Stufe 1
        or "Bedienung_Produktion_Amboss" or "Blasebalg_Klein" or "Blasebalg_Gross" or "Grundausstattung" or "Einrichtung_Blasebalg"; // Stufe 2 und 3

    /// <summary>Wirft dieser Teil seinen Schatten selbst, also nicht über das gemeinsame Netz? Die Fernstufen fester Teile nicht: Sie würfen ihn ein zweites Mal.</summary>
    public static bool EssenwerferEinzeln(string name) => WirftEssenschatten(name) && !EssenwerferFest(OhneFernstufe(name));

    private static string OhneFernstufe(string name) => name.Length > 3 && name[^3..] is "_40" or "_15" or "_35" or "_08" ? name[..^3] : name;

    /// <summary>Hängt dieser Punkt (im Raum der Schmiede) an der Vorderseite des Essensockels, also bei den Zangen und Haken? Dort endet der Stein bei z −0,22.</summary>
    public static bool AmEssensockel(Vector3 ort) => ort.X is > -3.6f and < -2.0f && ort.Y is > 0.35f and < 1.1f && ort.Z is > -0.3f and < -0.1f;

    /// <summary>Im Raum immer aus: Fernfassung, Schild, Fahne und die Außenzustände (Gerüst, Bretter).</summary>
    public static bool InnenAus(string name) => name is "FernDach" or "Wappen" or "Fahne" or "Geruest" or "Leerstand";
}
