using System.Text.Json;
using System.Text.Json.Serialization;
using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde.Core.Bauen;

// ═════════════════════════════════════════════════════════════════════════════
//  Die Kartendatei einer Stadt (game/karten/<kennung>.json, Format 2)
//
//  Geschrieben von der Kartenwerkstatt oder dem Kartenskript (tools/Kartenbau), beschrieben in docs/leveldesign/kartendatei.md, „Kartenformat 2“.
//  Die Karte ist die einzige Quelle dafür, WO etwas steht: Gebäude (mit Verweis auf den Gebäudekatalog), Mauern mit Toren,
//  Wege, Bauzonen, Natur, Wasser und die Belegung am Start. WAS ein Gebäude ist (Modell, Grundfläche), steht im Katalog.
//  Der Kern rechnet mit Wegen, Bauzonen, Gebäudeflächen, Wohnhausplätzen und dem Start; alles Übrige liest er nur
//  für die Darstellung mit, damit Spielstand und Bild dieselbe Karte haben.
//
//  Koordinaten: Meter auf dem Boden, x = Osten, z = Süden – wie in der Stadtansicht.
//  Wie bei wirtschaft.json bekommt der Kern den Text, nicht den Pfad: Godot liest die Datei (res://),
//  die Tests lesen sie von der Platte.
// ═════════════════════════════════════════════════════════════════════════════

/// <summary>Lage einer Bauzone (LEVELDESIGN §2). In der Datei kleingeschrieben („kern“, „mauerring“ …).</summary>
public enum Lage
{
    Kern,
    Mauerring,
    Vorstadt,
    Umland,
}

/// <summary>
/// Klasse eines Weges (LEVELDESIGN §5). Land-, Haupt-, Ring- und Wallstraße und Feldweg tragen Karren, Gassen, Leinpfade und Fußwege nur
/// Fußgänger. In der Datei kleingeschrieben („land“, „fussweg“).
/// </summary>
public enum Wegklasse
{
    Land,
    Haupt,
    Ring,
    Wall,
    Gasse,
    Leinpfad,

    /// <summary>Unbefestigter Weg im Umland, zu Hof, Grube oder Feld (Karren fahren hier; seit der Kartenwerkstatt, Schritt 2).</summary>
    Feldweg,

    /// <summary>Pfad nur für Fußgänger, etwa zu Weide und Wald (seit der Kartenwerkstatt, Schritt 2).</summary>
    Fussweg,
}

/// <summary>
/// Ein Weg der Karte: Name, Klasse und Stützpunkte der Mittellinie. Ohne <see cref="Kurve"/> verbinden gerade Strecken die Punkte, mit
/// <c>"glatt"</c> eine weiche Kurve (<see cref="Wegkurve"/>); gerechnet wird immer mit dem <see cref="Verlauf"/>.
/// </summary>
public sealed class Kartenweg
{
    public string Name { get; init; } = "";
    public Wegklasse Klasse { get; init; }

    /// <summary>Die Stützpunkte der Mittellinie, je Punkt [x, z].</summary>
    public List<double[]> Linie { get; init; } = new();

    /// <summary>Gefahrenfaktor um 1,0 (Vorschlag Leveldesign, noch ohne Wirkung).</summary>
    public double Gefahr { get; init; } = 1;

    /// <summary>Gezeichnete Breite in Metern (0 = nach der Klasse, <see cref="Standardbreite"/>).</summary>
    public double Breite { get; init; }

    /// <summary>„glatt“: weiche Kurve durch die Stützpunkte; null: gerade Strecken (wie bis zur Kartenwerkstatt, Schritt 2).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Kurve { get; init; }

    /// <summary>
    /// Wo der Weg einen anderen Belag hat als die Vorgabe seiner Klasse (<see cref="Wegbelag.Vorgabe"/>: Karrenstraßen Fahrweg, sonst
    /// Trampelpfad) – Abschnitte in Metern entlang des <see cref="Verlauf"/>, spätere vor früheren (seit der Kartenwerkstatt, Schritt 5d).
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<Belagstelle>? Belag { get; init; }

    /// <summary>Läuft der Weg als weiche Kurve?</summary>
    [JsonIgnore]
    public bool IstGlatt => Kurve == Wegkurve.Glatt;

    private Wegverlauf? _verlauf;

    /// <summary>
    /// Die Mittellinie, wie Spiel, Prüfung und Bauwesen sie sehen: gerade = die Stützpunkte, glatt = die Kurve, etwa alle Meter ein Punkt
    /// (<see cref="Wegkurve.Verlauf"/>).
    /// </summary>
    [JsonIgnore]
    public IReadOnlyList<double[]> Verlauf => (_verlauf ??= Wegkurve.Verlauf(Linie, IstGlatt)).Punkte;

    /// <summary>Die Länge des Verlaufs in Metern.</summary>
    [JsonIgnore]
    public double Laenge => Wegkurve.Laenge(Verlauf);

    /// <summary>Die gezeichnete Breite: aus der Karte, sonst nach der Klasse.</summary>
    [JsonIgnore]
    public double BreiteWirksam => Breite > 0 ? Breite : Standardbreite(Klasse);

    /// <summary>Fahren hier Karren? (Werkstätten brauchen ihren Eingang an einer Karrenstraße.)</summary>
    [JsonIgnore]
    public bool IstKarrenstrasse => TraegtKarren(Klasse);

    /// <summary>Fahren auf Wegen dieser Klasse Karren?</summary>
    public static bool TraegtKarren(Wegklasse k) => k is Wegklasse.Land or Wegklasse.Haupt or Wegklasse.Ring or Wegklasse.Wall or Wegklasse.Feldweg;

    /// <summary>Breite eines Weges ohne Angabe in der Karte (Meter) – wie die Stadtansicht sie zeichnet.</summary>
    public static double Standardbreite(Wegklasse k) => k switch
    {
        Wegklasse.Haupt => 5,
        Wegklasse.Land or Wegklasse.Wall => 4,
        Wegklasse.Ring or Wegklasse.Gasse or Wegklasse.Feldweg => 3,
        _ => 2, // Leinpfad, Fußweg
    };

    /// <summary>
    /// So schmal darf ein Weg dieser Klasse höchstens werden (Meter; LEVELDESIGN „Wege und Wegfindung“): Karrenstraßen 4 m (Ring 3 m), Feldweg
    /// 3 m, Gasse 2 m, Leinpfad und Fußweg 1,5 m. Die Greybox hält das ein (Landstraßen 4 m, Fußwege als Gasse 2 m).
    /// </summary>
    public static double Mindestbreite(Wegklasse k) => k switch
    {
        Wegklasse.Land or Wegklasse.Haupt or Wegklasse.Wall => 4,
        Wegklasse.Ring or Wegklasse.Feldweg => 3,
        Wegklasse.Gasse => 2,
        _ => 1.5, // Leinpfad, Fußweg
    };

    /// <summary>Anzeigename der Klasse („Landstraße“, „Fußweg“ …).</summary>
    public static string Anzeigename(Wegklasse k) => k switch
    {
        Wegklasse.Land => "Landstraße",
        Wegklasse.Haupt => "Hauptstraße",
        Wegklasse.Ring => "Ringstraße",
        Wegklasse.Wall => "Wallstraße",
        Wegklasse.Gasse => "Gasse",
        Wegklasse.Leinpfad => "Leinpfad",
        Wegklasse.Feldweg => "Feldweg",
        _ => "Fußweg",
    };

    /// <summary>Kürzester Abstand eines Punktes zur Mittellinie (Meter, auf dem <see cref="Verlauf"/>).</summary>
    public double Abstand(double x, double z)
    {
        var linie = Verlauf;
        var best = double.MaxValue;
        for (var i = 0; i + 1 < linie.Count; i++)
            best = Math.Min(best, Geometrie.AbstandZurStrecke(x, z, linie[i][0], linie[i][1], linie[i + 1][0], linie[i + 1][1]));
        if (linie.Count != 1) return best;
        var (ex, ez) = (x - linie[0][0], z - linie[0][1]);
        return Math.Sqrt(ex * ex + ez * ez);
    }
}

/// <summary>Eine Bauzone: eine Fläche zwischen den Straßen, in der frei auf dem Raster gebaut wird (LEVELDESIGN §3).</summary>
public sealed class Bauzone
{
    public string Kennung { get; init; } = "";
    public Lage Art { get; init; }

    /// <summary>Umriss als Vieleck, je Punkt [x, z] (auf dem 2-m-Raster).</summary>
    public List<double[]> Flaeche { get; init; } = new();

    /// <summary>
    /// Was hier nur gebaut werden darf: <see cref="NurWerkstatt"/> („werkstatt“) für einen Werkstatt-Bauplatz nahe einem Markt (seit 1.11.2026,
    /// Köln) – dort lehnt das Bauwesen Wohnhäuser ab. Null (Vorgabe, alte Karten): alles, was die Lage erlaubt.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Nur { get; init; }

    /// <summary>Der Wert von <see cref="Nur"/> für Werkstatt-Bauplätze.</summary>
    public const string NurWerkstatt = "werkstatt";

    /// <summary>
    /// Aus dem 2-m-Raster berechnet (<c>"berechnet": true</c>, seit 4.11.2026; Kartenwerkstatt/Rasterbauzonen.cs) – eine neue Rechnung ersetzt
    /// sie. Ohne Angabe (alte Karten, Werkstatt-Bauplätze) ist die Zone von Hand gezeichnet und bleibt. Für das Spiel ohne Bedeutung.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Berechnet { get; init; }

    /// <summary>Darf hier nur eine Werkstatt stehen?</summary>
    [JsonIgnore]
    public bool NurWerkstaetten => Nur == NurWerkstatt;

    /// <summary>Liegt der Punkt in der Zone?</summary>
    public bool Enthaelt(double x, double z) => Geometrie.ImVieleck(x, z, Flaeche);

    /// <summary>Abstand eines Punktes zum Rand der Zone (0, wenn er drin liegt).</summary>
    public double Abstand(double x, double z)
    {
        if (Enthaelt(x, z)) return 0;
        var best = double.MaxValue;
        for (var i = 0; i < Flaeche.Count; i++)
        {
            var (a, b) = (Flaeche[i], Flaeche[(i + 1) % Flaeche.Count]);
            best = Math.Min(best, Geometrie.AbstandZurStrecke(x, z, a[0], a[1], b[0], b[1]));
        }
        return best;
    }
}

/// <summary>
/// Eine Restfläche (seit 4.11.2026, Kartenwerkstatt/Rasterbauzonen.cs): freie Rasterfelder in der Stadt, die keine Bauzone wurden – zu klein für
/// ein Gebäude (<see cref="Klein"/>) oder ohne Karrenstraße in der Nähe (<see cref="Abseits"/>, z. B. ein Hof hinter einer Häuserreihe). Die
/// Darstellung kann sie mit Gärten, Höfen und Kleinkram füllen; das Bauwesen kennt sie nicht (gebaut wird dort nicht).
/// </summary>
public sealed class Restflaeche
{
    public const string Klein = "klein";
    public const string Abseits = "abseits";

    /// <summary>„R1“, „R2“ … in der Reihenfolge der Rechnung.</summary>
    public string Kennung { get; init; } = "";

    /// <summary>Die Lage, in der sie liegt (Kern, Mauerring, Vorstadt).</summary>
    public Lage Art { get; init; }

    /// <summary>Warum sie keine Bauzone ist: <see cref="Klein"/> oder <see cref="Abseits"/>.</summary>
    public string Grund { get; init; } = Klein;

    /// <summary>Anzahl der 2-m-Rasterfelder (Fläche = Felder · 4 m²).</summary>
    public int Felder { get; init; }

    /// <summary>Umriss als Vieleck auf dem 2-m-Raster, je Punkt [x, z].</summary>
    public List<double[]> Flaeche { get; init; } = new();

    /// <summary>
    /// Festes Thema der Füllung (Feld <c>thema</c>, eine Kennung aus <c>restflaechen.json</c>, z. B. „pferch“) – die Karte bestimmt, was hier
    /// steht. Null (die Regel): Die Darstellung wählt nach Nachbarschaft und festem Würfel (<see cref="Restflaechenfuellung.ThemaWaehlen"/>).
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Thema { get; init; }
}

/// <summary>
/// Ein Gebäude der Karte: welcher Baustein des Katalogs (<see cref="Katalog"/>) wo steht. Plätze (Werkstatt-, Wohnhaus-, Einwohnerplatz)
/// haben kein festes Modell – das Spiel wählt es nach Beruf, Stufe oder Hausart.
/// </summary>
public sealed class Kartengebaeude
{
    /// <summary>Eindeutig in der Karte (z. B. „Wohnhaus1“, „Grube_Eisenbart“). Spielstände merken sich Wohnhausplätze unter ihr.</summary>
    public string Kennung { get; init; } = "";

    /// <summary>Kennung des Bausteins im Gebäudekatalog (z. B. „werkstattplatz“, „grube“, „dom“).</summary>
    public string Katalog { get; init; } = "";

    /// <summary>Anzeigename (z. B. „Rathaus“, „Weinmarkt“; Umlandstellen: „Weide“, „Feld“, „Wald“ wie im Kern).</summary>
    public string Name { get; init; } = "";

    /// <summary>Mitte der Grundfläche [x, z] (inklusive Vorplatz).</summary>
    public double[] Punkt { get; init; } = { 0, 0 };

    /// <summary>Grad um die Hochachse wie Godot <c>Rotation.Y</c>: Die Vorderseite zeigt bei 0 nach Süden (+z), bei 90 nach Osten (+x) … – beliebige Winkel.</summary>
    public double Drehung { get; init; }

    /// <summary>Größenfaktor des Modells und der Grundfläche (1 = wie im Katalog), z. B. ein kleinerer Felsberg.</summary>
    public double Massstab { get; init; } = 1;

    /// <summary>
    /// Umlandbetrieb: der Name des Betriebs, der hier steht (genau wie im Spiel bzw. in „liegenschaften“). In der Karte eines alten Spielstands
    /// trägt ihn auch der Werkstattplatz eines KI-Hauses.
    /// </summary>
    public string? Betrieb { get => _betrieb; init => _betrieb = value; }
    private string? _betrieb;

    /// <summary>Eine Kopie mit einem anderen <see cref="Betrieb"/> (für die Partiekarte; alles Übrige, auch der Baustein, bleibt).</summary>
    internal Kartengebaeude MitBetrieb(string? betrieb)
    {
        var k = (Kartengebaeude)MemberwiseClone();
        k._betrieb = betrieb;
        return k;
    }

    /// <summary>Wohnhausplatz: in welcher Lage er liegt (für den Bauplatz nach einem Abriss). Fehlt sie, gilt die nächste Bauzone.</summary>
    public Lage? Lage { get; init; }

    /// <summary>Konfession einer Kirche (nur gelesen).</summary>
    public string? Konfession { get; init; }

    /// <summary>Marktplatz mit Ringfahrbahn: Fassung der Vorlage (<see cref="Marktring"/>).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Vorlage { get; init; }

    /// <summary>Marktplatz mit Ringfahrbahn: die Straßen, die an ihm enden.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<Marktanschluss>? Anschluesse { get; init; }

    /// <summary>Der Baustein aus dem Katalog (nach <see cref="Stadtkarte.Pruefen"/> gesetzt; null, wenn die Kennung unbekannt ist).</summary>
    [JsonIgnore]
    public Baustein? Baustein { get; internal set; }

    /// <summary>Die Art des Bausteins (<see cref="Bausteinart"/>) oder "", solange er nicht aufgelöst ist.</summary>
    [JsonIgnore]
    public string Art => Baustein?.Art ?? "";

    // Teilfläche im Modell, +Z nach vorn. Wie ModellLage in der Stadtansicht.
    internal Hausflaeche Teilflaeche(double x, double z, double breite, double tiefe)
    {
        if (Baustein?.Versatz is [var dx, var dz]) { x += dx; z += dz; }
        var d = Kartengeometrie.Dreh(x * Massstab, z * Massstab, Drehung);
        return new(Punkt[0] + d.X, Punkt[1] + d.Z, breite * Massstab, tiefe * Massstab, Drehung);
    }

    /// <summary>Die Hüttenwände innerhalb des Gartens (tools/modelle/kraeutergarten.py und duftgarten.py).</summary>
    [JsonIgnore]
    public Hausflaeche? Gartenhuette => Baustein?.Modell switch
    {
        "umland/kraeutergarten" => Teilflaeche(-7.3, 3.5, 4.2, 4.2),
        "umland/duftgarten" => Teilflaeche(-7.4, 4.0, 4.0, 4.0),
        _ => null
    };

    /// <summary>Steht die Vorderseite in einer der vier Himmelsrichtungen?</summary>
    [JsonIgnore]
    public bool IstRechtwinklig => Math.Abs(Drehung / 90 - Math.Round(Drehung / 90)) < 1e-6;

    /// <summary>
    /// Die Fläche, die das Gebäude für den Kern belegt (Größe des Bausteins mal <see cref="Massstab"/>). Bei schrägen Gebäuden
    /// das umschließende Rechteck mit Drehung 0. Null ohne Baustein oder ohne Größe.
    /// </summary>
    [JsonIgnore]
    public Grundriss? Grundriss
    {
        get
        {
            if (Baustein?.Groesse is not { Length: 2 } g) return null;
            var (b, t) = (g[0] * Massstab, g[1] * Massstab);
            if (IstRechtwinklig)
                return new Grundriss(Punkt[0], Punkt[1], b, t, (int)(((Math.Round(Drehung / 90) % 4) + 4) % 4));
            var w = Drehung * Math.PI / 180;
            var (c, s) = (Math.Abs(DetMathe.Cos(w)), Math.Abs(DetMathe.Sin(w)));
            return new Grundriss(Punkt[0], Punkt[1], b * c + t * s, b * s + t * c, 0);
        }
    }
}

/// <summary>Ein Tor in einer Mauer.</summary>
public sealed class Kartentor
{
    public string Name { get; init; } = "";
    public double[] Punkt { get; init; } = { 0, 0 };
    public bool SchliesstNachts { get; init; } = true;
}

/// <summary>Eine Mauer: Linie aus Punkten (offen oder geschlossen), gebaut aus einem Mauer-Baukasten des Katalogs, mit ihren Toren.</summary>
public sealed class Kartenmauer
{
    public string Name { get; init; } = "";

    /// <summary>Die Punkte der Mauerlinie [x, z]; jeder Punkt ist ein Knick oder ein Ende.</summary>
    public List<double[]> Linie { get; init; } = new();

    /// <summary>Läuft die letzte Strecke zurück zum ersten Punkt (Ring)?</summary>
    public bool Geschlossen { get; init; }

    /// <summary>Kennung des Mauer-Baukastens im Katalog (Art „mauer“).</summary>
    public string Katalog { get; init; } = "stadtmauer";

    /// <summary>Die Tore dieser Mauer; ein Tor sitzt auf der Strecke, der es am nächsten liegt.</summary>
    public List<Kartentor> Tore { get; init; } = new();
}

/// <summary>Ein Teil einer Naturgruppe: aus welchen Arten (Katalog-Kennung → Gewicht) und wie viele Kopien [von, bis].</summary>
public sealed class Naturteil
{
    public Dictionary<string, double> Arten { get; init; } = new();
    public int[] Anzahl { get; init; } = { 1, 1 };
}

/// <summary>Eine Gruppenvorlage: An jedem Streupunkt wird eine Vorlage nach Gewicht gewählt, ihre Teile in einer Scheibe mit dem Radius verteilt.</summary>
public sealed class Naturgruppe
{
    public double Gewicht { get; init; } = 1;

    /// <summary>Radius der Scheibe in Metern (0 = alles genau auf dem Streupunkt, z. B. einzelne Bäume).</summary>
    public double Radius { get; init; }

    public List<Naturteil> Teile { get; init; } = new();
}

/// <summary>Eine Wald- oder Streufläche: ein Vieleck, in dem die Darstellung aus dem Startwert Pflanzen verteilt.</summary>
public sealed class Naturflaeche
{
    public string Name { get; init; } = "";

    /// <summary>„wald“ oder „streu“ – nur zur Beschreibung, die Wirkung kommt aus den Gruppen.</summary>
    public string Art { get; init; } = "";

    public List<double[]> Flaeche { get; init; } = new();

    /// <summary>Löcher im Vieleck, in denen nichts wächst.</summary>
    public List<List<double[]>> Aussparungen { get; init; } = new();

    /// <summary>Streupunkte je 1.000 m² (vor dem Aussortieren: Auf Wegen, Gebäuden, Bauzonen und in der Stadt wächst nichts).</summary>
    public double Dichte { get; init; }

    /// <summary>Startwert des Zufalls – gleiche Karte, gleiches Bild.</summary>
    public int Startwert { get; init; }

    public List<Naturgruppe> Gruppen { get; init; } = new();
}

/// <summary>Eine einzeln gesetzte Pflanze (oder ein Stein …).</summary>
public sealed class Pflanze
{
    /// <summary>Kennung des Bausteins im Katalog (Art „natur“).</summary>
    public string Katalog { get; init; } = "";
    public double[] Punkt { get; init; } = { 0, 0 };
    public double Drehung { get; init; }
    public double Massstab { get; init; } = 1;

    /// <summary>Welche Variante (1 … Varianten des Bausteins); 0 = vom Zufall.</summary>
    public int Variante { get; init; }
}

/// <summary>
/// Eine Feldfläche (seit der Kartenwerkstatt, Schritt 5a; vor allem für den Randstreifen): ein Vieleck, das die Darstellung in Ackerstreifen
/// teilt (<see cref="FeldVerteilung"/>) – Streifen von <see cref="Streifen"/> Metern Breite in Richtung <see cref="Richtung"/>, in Stücke von
/// etwa <see cref="Laenge"/> Metern geschnitten, jedes Stück mit einer Frucht nach Gewicht. Nur Bild, keine Wirkung auf die Partie.
/// </summary>
public sealed class Feldflaeche
{
    public string Name { get; init; } = "";
    public List<double[]> Flaeche { get; init; } = new();

    /// <summary>Löcher im Vieleck (dort kein Acker).</summary>
    public List<List<double[]>> Aussparungen { get; init; } = new();

    /// <summary>Richtung der Streifen in Grad wie Godot <c>Rotation.Y</c>: 0 = die Streifen laufen Nord–Süd (entlang z), 90 = Ost–West.</summary>
    public double Richtung { get; init; }

    /// <summary>Breite eines Ackerstreifens in Metern.</summary>
    public double Streifen { get; init; } = FeldVerteilung.StreifenVorgabe;

    /// <summary>Mittlere Länge eines Stücks in Metern (jedes Stück zwischen 60 und 140 % davon).</summary>
    public double Laenge { get; init; } = FeldVerteilung.LaengeVorgabe;

    /// <summary>Startwert des Zufalls – gleiche Fläche, gleiche Äcker.</summary>
    public int Startwert { get; init; }

    /// <summary>Frucht → Gewicht (<see cref="FeldVerteilung.Fruechte"/>: weizen, roggen, gerste, hafer, flachs, brache).</summary>
    public Dictionary<string, double> Fruechte { get; init; } = new();
}

/// <summary>Die Natur der Karte: Flächen mit Dichte und Mischung, einzelne Pflanzen und Felder.</summary>
public sealed class Kartennatur
{
    public List<Naturflaeche> Flaechen { get; init; } = new();
    public List<Pflanze> Pflanzen { get; init; } = new();

    /// <summary>Feldflächen (seit Schritt 5a; fehlt in älteren Karten).</summary>
    public List<Feldflaeche> Felder { get; init; } = new();
}

/// <summary>
/// Fluss, Bach (Linie) oder See, Teich (Fläche) – seit der Kartenwerkstatt, Schritt 5c (<see cref="Wasserform"/>, docs/LEVELDESIGN.md, „Wasser“).
/// Ein Fluss fließt in Zeichenrichtung; jeder Stützpunkt ist [x, z], [x, z, breite] oder [x, z, breite, tiefe] (fehlt die Breite, gilt
/// <see cref="Breite"/>, sonst die Vorgabe der Art; fehlt die Tiefe, gilt <see cref="Tiefe"/>, sonst eine aus der Breite). Ein See hat einen
/// Umriss und einen Wasserstand (Höhe des Spiegels in Metern; fehlt er, liegt der Spiegel 0,4 m unter dem tiefsten Punkt des Ufers).
/// </summary>
public sealed class Gewaesser
{
    /// <summary>„fluss“, „bach“ (Linie) oder „see“, „teich“ (Fläche).</summary>
    public string Art { get; init; } = "";
    public string Name { get; init; } = "";

    /// <summary>Fluss, Bach: die Stützpunkte der Mittellinie in Fließrichtung, je Punkt [x, z] mit optional Breite und Tiefe.</summary>
    public List<double[]>? Linie { get; init; }

    /// <summary>Fluss, Bach: Breite für Punkte ohne eigene (0 = nach der Art, <see cref="Wasserform.Vorgabebreite"/>).</summary>
    public double Breite { get; init; }

    /// <summary>Tiefe in Metern für Punkte ohne eigene (Fluss) bzw. die größte Tiefe (See); null = aus der Breite bzw. 2 m.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Tiefe { get; init; }

    /// <summary>Fluss, Bach: Strömung in der Mitte in m/s; null = nach der Art (Bach 0,5, Fluss 1).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Stroemung { get; init; }

    /// <summary>See, Teich: der Umriss.</summary>
    public List<double[]>? Flaeche { get; init; }

    /// <summary>See, Teich: die Höhe des Wasserspiegels in Metern; null = 0,4 m unter dem tiefsten Punkt des Ufers.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Wasserstand { get; init; }

    /// <summary>Ist es ein Fluss oder Bach (Linie)? Sonst ein See oder Teich (Fläche).</summary>
    [JsonIgnore]
    public bool IstLinie => Wasserform.IstFliessend(Art);
}

/// <summary>Gelände der Art „feld“, „wald“, „huegel“, „wildnis“ (Köln).</summary>
public sealed class Gelaende
{
    public string Art { get; init; } = "";
    public string Name { get; init; } = "";
    public List<double[]> Flaeche { get; init; } = new();
}

/// <summary>Ein Hafen: Kaimauer, Anleger, Kran.</summary>
public sealed class Hafen
{
    public string Name { get; init; } = "";
    public List<double[]> Kante { get; init; } = new();
    public List<double[]> Anleger { get; init; } = new();
    public double[]? Kran { get; init; }
}

/// <summary>
/// Eine Fährstelle (<c>art</c> „faehre“, seit Schritt 5c): zwei Anleger <see cref="Von"/> und <see cref="Bis"/> an beiden Ufern, verbunden mit je
/// einem Weg. Einträge mit „bruecke“ stammen aus Format 1 (Köln) – Brücken entstehen seit Schritt 5c von selbst, wo ein Weg einen Fluss quert.
/// </summary>
public sealed class Uebergang
{
    public const string Faehre = "faehre", Bruecke = "bruecke";

    public string Art { get; init; } = "";
    public string Name { get; init; } = "";
    public double[] Von { get; init; } = { 0, 0 };
    public double[] Bis { get; init; } = { 0, 0 };
}

/// <summary>
/// Ein Fundort eines Rohstoffbetriebs (<c>vorkommen</c> der Datei). Der Kern liest ihn nur für die Größe einer Karte ohne <c>groesse</c>
/// (<see cref="Stadtkarte.Kartengrenzen"/>) – damit Spielstand und Kartenwerkstatt dieselbe ableiten.
/// </summary>
public sealed class Vorkommenstelle
{
    public string Kennung { get; init; } = "";
    public string Betrieb { get; init; } = "";
    public double[] Punkt { get; init; } = { 0, 0 };
}

/// <summary>Der Blick beim Start der Partie.</summary>
public sealed class Kartenkamera
{
    public double[] Punkt { get; init; } = { 0, 0 };
    public double Zoom { get; init; }

    /// <summary>Blickrichtung in Grad (0 = wie heute).</summary>
    public double Drehung { get; init; }
}

/// <summary>Die Kartendatei ist nicht lesbar oder widerspricht sich. Enthält alle gefundenen Fehler.</summary>
public sealed class KartenFehler : Exception
{
    public IReadOnlyList<string> Fehler { get; }

    public KartenFehler(IReadOnlyList<string> fehler)
        : base("Die Kartendatei ist fehlerhaft:\n  • " + string.Join("\n  • ", fehler))
    {
        Fehler = fehler;
    }
}

/// <summary>
/// Die Karte einer Stadt mit ihrem Gebäudekatalog. Liegt im Spielstand mit (wie die Wirtschaftsdaten), damit eine Partie mit genau
/// ihrer Karte weiterläuft – die Darstellung zeichnet deshalb die Karte der Partie (<see cref="Stadtwirtschaft.Karte"/>).
/// </summary>
public sealed class Stadtkarte
{
    /// <summary>Das Format, das dieser Leser kennt. Format 1 (bis 21.10.2026) liest er nicht mehr – alte Spielstände bekommen die neue Karte.</summary>
    public const int BekanntesFormat = 2;

    public int Format { get; init; } = BekanntesFormat;
    public string Kennung { get; init; } = "";
    public string Stadt { get; init; } = "";

    /// <summary>Erscheint die Karte in der Kartenwahl des Hauptmenüs? (Feld <c>spielbar</c>; ohne Angabe nicht – dann nur im Entwickler-Modus.)</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Spielbar { get; init; }

    /// <summary>Ein, zwei Sätze für die Kachel der Kartenwahl (Feld <c>beschreibung</c>); fehlt er, nennt die Kartenwahl nur die Kennzahlen.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Beschreibung { get; init; }

    /// <summary>Rastergröße der Bauzonen in Metern (2).</summary>
    public double Raster { get; init; } = 2;

    public List<Kartengebaeude> Gebaeude { get => _gebaeude; init => _gebaeude = value; }
    private List<Kartengebaeude> _gebaeude = new(); // eigenes Feld: die Partiekarte (MitBelegung) bekommt eine eigene Liste
    public List<Kartenmauer> Mauern { get; init; } = new();
    public List<Kartenweg> Wege { get; init; } = new();
    public List<Bauzone> Bauzonen { get; init; } = new();

    /// <summary>
    /// Freie Rasterstücke der Stadt, die keine Bauzone wurden (<see cref="Restflaeche"/>, seit 4.11.2026) – null: keine (alte Karten). Nur für
    /// die Darstellung (Gärten, Höfe); steht so im Spielstand, ohne Restflächen fehlt das Feld.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<Restflaeche>? Restflaechen { get; init; }

    /// <summary>Die Restflächen, nie null: Karten ohne Liste (probestadt, alte Spielstände) liefern eine leere. Die Darstellung liest immer diese.</summary>
    public IReadOnlyList<Restflaeche> RestflaechenOderLeer() => Restflaechen ?? (IReadOnlyList<Restflaeche>)Array.Empty<Restflaeche>();
    public Kartennatur Natur { get; init; } = new();
    public List<Gewaesser> Wasser { get; init; } = new();
    public List<Gelaende> Gelaende { get; init; } = new();
    public List<Hafen> Haefen { get; init; } = new();
    public List<Uebergang> Uebergaenge { get; init; } = new();

    /// <summary>Fundorte der Rohstoffbetriebe (nur für <see cref="Kartengrenzen"/> gelesen).</summary>
    public List<Vorkommenstelle> Vorkommen { get; init; } = new();

    /// <summary>Wer am Start wo wohnt und arbeitet – null: <see cref="Partie.Startbelegung.Ersatz"/>.</summary>
    public Startbelegung? Start { get => _start; init => _start = value; }
    private Startbelegung? _start; // eigenes Feld: die Partiekarte (MitBelegung) bekommt die geloste Belegung

    public Kartenkamera? Kamera { get; init; }

    /// <summary>
    /// [Breite in x, Tiefe in z] des Spielfelds in Metern (seit der Kartenwerkstatt, Schritt 5a: 400 × 300 bis 2.000 × 2.000 in 50-m-Schritten).
    /// Fehlt sie (ältere Karten und Spielstände), leitet <see cref="Kartengrenzen"/> sie aus dem Inhalt ab.
    /// </summary>
    public double[]? Groesse { get; init; }

    /// <summary>Mitte des Spielfelds [x, z]; fehlt sie, liegt das Spielfeld um den Ursprung (den Marktplatz).</summary>
    public double[]? Mitte { get; init; }

    /// <summary>Breite des Randstreifens um das Spielfeld in Metern; fehlt sie, <see cref="Bauen.Kartengrenzen.RandVorgabe"/> (300).</summary>
    public double? Rand { get; init; }

    /// <summary>
    /// Das gespeicherte Höhenraster, die Grundhöhe (seit der Kartenwerkstatt, Schritt 5b; <see cref="Hoehenraster"/>) – null oder leer: flach. Steht
    /// im Spielstand (Feld „Hoehen“) in derselben gepackten Form wie in der Kartendatei („hoehen“). Den Hang der Felsstücke mit „hang“ (P4a) enthält
    /// es nicht: Gelesen wird <see cref="Hoehen"/>.
    /// </summary>
    [JsonPropertyName("Hoehen")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Hoehenraster? Grundhoehen { get => _hoehen; init => _hoehen = value; }

    /// <summary>
    /// Das Gelände, wie es gilt: die Grundhöhe, gehoben durch den Hang der Felsstücke mit „hang“ (Felspinsel P4a, <see cref="Felsschicht"/>) – ohne
    /// solche Stücke dasselbe Raster wie <see cref="Grundhoehen"/>. Null oder leer: flach.
    /// </summary>
    [JsonIgnore]
    public Hoehenraster? Hoehen
    {
        get
        {
            if (!_wirksamGerechnet) (_wirksam, _wirksamGerechnet) = (Felsschicht.Wirksam(_hoehen, Felsen, Kartengrenzen.Aussen), true);
            return _wirksam;
        }
        init => _hoehen = value;
    }

    private Hoehenraster? _hoehen, _wirksam;
    private bool _wirksamGerechnet;

    /// <summary>
    /// Setzt das Höhenraster (die Grundhöhe) nachträglich – nur für die Kartenprüfung, die ihre Karte für die Startwege ohne das Feld <c>hoehen</c> liest und das Raster
    /// in einem eigenen Häppchen (Kartenentwurf.StartwegSchritte); vor dem ersten Lesen von Gelände und Wasserplan.
    /// </summary>
    internal void HoehenSetzen(Hoehenraster? hoehen) =>
        (_hoehen, _wirksam, _wirksamGerechnet, _gelaendeform, _wasserplan, _formen) = (hoehen, null, false, null, null, new Kartenformen());

    /// <summary>
    /// Die gerechneten Formen (Bett der Wege, Wasserplan, Karrennetz), die diese Karte mit ihren Partiekarten teilt (<see cref="MitBelegung"/> gibt dasselbe
    /// Fach weiter): Jede Partie auf derselben Karte bekommt sie, ohne neu zu rechnen (<see cref="Kartenformen"/>).
    /// </summary>
    private Kartenformen _formen = new();

    /// <summary>Die Geometrie, als <see cref="Gelaendeform"/> angelegt wurde.</summary>
    private Formenstand? _formenstand;

    /// <summary>Das Karrennetz dieser Karte (wie <see cref="Bauen.Karrennetz.Von"/>), je Geometrie einmal gerechnet und gemerkt.</summary>
    internal Karrennetz KarrennetzGemerkt(bool marktlinien, bool alleWege)
    {
        _ = Gelaendeform; // legt den Stand fest
        return _formen.Netz(this, _formenstand!, marktlinien, alleWege);
    }

    /// <summary>
    /// Die Bodentexturen und die Dichte ihrer Deko (seit der Kartenwerkstatt, Schritt 5e; <see cref="Bodenraster"/>, Deko: <see cref="Bodendeko"/>)
    /// – null oder leer: überall Wiese ohne Deko. Steht im Spielstand in derselben gepackten Form wie in der Kartendatei.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Bodenraster? Boden { get; init; }

    /// <summary>
    /// Die Felsstücke und das Grundgestein (Felspinsel F3, <see cref="Kartenfelsen"/>) – null: keine Felsen, Grundgestein nach der Vorgabe. Steht so
    /// im Spielstand; ohne Felsen fehlt das Feld, ältere Spielstände bleiben gleich. Felsstücke sperren nichts.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Kartenfelsen? Felsen { get; init; }

    private Gelaendeform? _gelaendeform;

    /// <summary>
    /// Das Gelände, wie die Darstellung es zeichnet (<see cref="Bauen.Gelaendeform"/>): Höhe des Bodens mit dem Bett der Wege, Mauern und
    /// Gewässer, Profile, Fundamente, das Wasser (<see cref="Gelaendeform.Wasser"/>). Ohne <see cref="Hoehen"/> und Wasser überall 0.
    /// </summary>
    [JsonIgnore]
    public Gelaendeform Gelaendeform => _gelaendeform ??= GelaendeformNeu();

    private Gelaendeform GelaendeformNeu()
    {
        var stand = _formenstand = Formenstand.Von(this);
        return new Gelaendeform(Hoehen ?? new Hoehenraster(),
        () => Wege.Where(w => w.Linie.Count >= 2).Select(w => new Bettlinie(w.Verlauf.Select(Kartenort.Aus).ToList(), w.BreiteWirksam))
            .Concat(Mauern.Where(m => m.Linie.Count >= 2).Select(m => new Bettlinie(m.Linie.Select(Kartenort.Aus).ToList(), Gelaendeform.Mauerbett, m.Geschlossen)))
            .ToList(),
        () => Wasser,
        () => Gebaeude.Where(g => g.Baustein is { AmUfer: true, Groesse: { Length: 2 } }).Select(g => Kaimauer.Von(g.Name, g.Punkt[0], g.Punkt[1], g.Drehung,
            g.Baustein!.Groesse![0] * g.Massstab, g.Baustein.Groesse[1] * g.Massstab)).ToList(),
        () => Gebaeude.Where(g => Bauen.Gelaendeform.WirdEingeebnet(g.Baustein))
            .Select(g => Bauen.Kartengrenzen.GebaeudeEcken(g.Baustein, g.Punkt[0], g.Punkt[1], g.Drehung, g.Massstab))
            .Concat(_bauflaechen?.Invoke() ?? Enumerable.Empty<IReadOnlyList<Kartenort>>()).ToList())
        {
            WegbettHolen = () => _formen.Wegbett(this, stand),
            WegbettAblegen = bett => _formen.WegbettAblegen(this, stand, bett),
        };
    }

    private Func<IEnumerable<IReadOnlyList<Kartenort>>>? _bauflaechen;

    /// <summary>
    /// Die Grundflächen der Häuser, die im Spiel gebaut werden (Grundstücke des Bauwesens; setzt die Stadtwirtschaft mit der Karte): Auch unter
    /// ihnen wird das Gelände eingeebnet (<see cref="Bauen.Gelaendeform.EinebnenBis"/>).
    /// </summary>
    public void BauflaechenSetzen(Func<IEnumerable<IReadOnlyList<Kartenort>>> quelle)
    {
        _bauflaechen = quelle;
        BauflaechenGeaendert();
    }

    /// <summary>Ein Grundstück kam dazu oder fiel weg (Bauen, Abriss, Laden): die Einebnung beim nächsten Lesen nachführen.</summary>
    public void BauflaechenGeaendert() => _gelaendeform?.FlaechenVeraltet();

    private Wasserplan? _wasserplan;

    /// <summary>Brücken und Furten (wo Wege Flüsse queren), Fähren und Wege im See (<see cref="Bauen.Wasserplan"/>, Schritt 5c).</summary>
    [JsonIgnore]
    public Wasserplan Wasserplan => _wasserplan ??= WasserplanNeu();

    private Wasserplan WasserplanNeu()
    {
        _ = Gelaendeform; // legt den Stand fest
        var (stand, klapp) = (_formenstand!, Klappbruecke);
        return Bauen.Wasserplan.Von(this, () => _formen.Plan(this, stand, klapp), plan => _formen.PlanAblegen(this, stand, klapp, plan));
    }

    /// <summary>
    /// Das Gewässer der Klappbrücke (<c>logistik.klappbruecke.gewaesser</c>; null: keine) – setzt die Stadtwirtschaft mit der Karte
    /// (<see cref="Wirtschaft.Stadtwirtschaft.KarteSetzen"/>); der Wasserplan rechnet dort das Mittelteil statt der mittleren Pfeiler.
    /// </summary>
    [JsonIgnore]
    public string? Klappbruecke { get; private set; }

    /// <summary>Setzt das Gewässer der Klappbrücke; ändert es sich, rechnet der Wasserplan neu.</summary>
    public void KlappbrueckeSetzen(string? gewaesser)
    {
        if (gewaesser == Klappbruecke) return;
        (Klappbruecke, _wasserplan) = (gewaesser, null);
    }

    /// <summary>Das Fundament eines Gebäudes der Karte (ganze Grundfläche mit Vorplatz): Höhe des Bodens im Haus und Tiefe des Sockels; ein Marktplatz hat nie einen Sockel.</summary>
    public Fundament Fundament(Kartengebaeude g) => IstMarkt(g.Katalog) ? Gelaendeform.Platzboden(Ecken(g)) : Gelaendeform.Fundament(Ecken(g));

    /// <summary>
    /// Folgt dieser Marktplatz dem Gelände? Ja, sobald der Boden unter ihm nach dem Einebnen noch um mehr als 5 cm schwankt (Heumarkt; am Alten Markt der
    /// Rand, wo die Straßen ihre eigene Höhe behalten). Dann hat er keine einheitliche Höhe.
    /// </summary>
    public bool FolgtDemBoden(Kartengebaeude g) => IstMarkt(g.Katalog) && Gelaendeform.Unebenheit(Ecken(g)) > 0.05;

    private static IReadOnlyList<Kartenort> Ecken(Kartengebaeude g) => Bauen.Kartengrenzen.GebaeudeEcken(g.Baustein, g.Punkt[0], g.Punkt[1], g.Drehung, g.Massstab);

    private Kartengrenzen? _grenzen;

    /// <summary>
    /// Spielfeld, Randstreifen und Kamera-Grenzen der Karte (<see cref="Bauen.Kartengrenzen"/>): aus <see cref="Groesse"/>, <see cref="Mitte"/> und
    /// <see cref="Rand"/>, ohne Größe aus dem Inhalt abgeleitet (wie die Kartenwerkstatt).
    /// </summary>
    [JsonIgnore]
    public Kartengrenzen Kartengrenzen => _grenzen ??= GrenzenRechnen();

    private Kartengrenzen GrenzenRechnen()
    {
        var rand = Rand is > 0 ? Rand.Value : Bauen.Kartengrenzen.RandVorgabe;
        if (Groesse is { Length: 2 } g && g[0] > 0 && g[1] > 0)
            return new Kartengrenzen(g[0], g[1], Mitte is { Length: 2 } m ? new Kartenort(m[0], m[1]) : default, rand);
        // [x, z] – ein Stützpunkt eines Flusses kann Breite und Tiefe dahinter haben
        static IEnumerable<Kartenort> Orte(IEnumerable<double[]>? p) => (p ?? Enumerable.Empty<double[]>()).Where(x => x is { Length: >= 2 }).Select(Kartenort.Aus);
        var spiel = Gebaeude.SelectMany(x => Bauen.Kartengrenzen.GebaeudeEcken(x.Baustein, x.Punkt[0], x.Punkt[1], x.Drehung, x.Massstab) is { Count: > 0 } e
                ? e : Orte(new[] { x.Punkt }))
            .Concat(Mauern.SelectMany(m => Orte(m.Linie).Concat(Orte(m.Tore.Select(t => t.Punkt)))))
            .Concat(Bauzonen.SelectMany(z => Orte(z.Flaeche))).Concat(Orte(Vorkommen.Select(v => v.Punkt)))
            .Concat(Haefen.SelectMany(h => Orte(h.Kante).Concat(Orte(h.Anleger)).Concat(Orte(h.Kran is null ? null : new[] { h.Kran }))))
            .Concat(Uebergaenge.SelectMany(u => Orte(new[] { u.Von, u.Bis }))).Concat(Orte(Kamera is null ? null : new[] { Kamera.Punkt }));
        var rest = Wege.SelectMany(w => Orte(w.Verlauf))
            .Concat(Natur.Flaechen.SelectMany(n => Orte(n.Flaeche))).Concat(Natur.Felder.SelectMany(n => Orte(n.Flaeche)))
            .Concat(Orte(Natur.Pflanzen.Select(p => p.Punkt))).Concat(Orte(Felsen?.Stuecke?.Where(f => f is not null).Select(f => f.Punkt)))
            .Concat(Wasser.SelectMany(w => Orte(w.Linie).Concat(Orte(w.Flaeche)))).Concat(Gelaende.SelectMany(x => Orte(x.Flaeche)));
        return Bauen.Kartengrenzen.Ableiten(spiel, rest, rand);
    }

    /// <summary>Der Gebäudekatalog, mit dem die Karte gelesen wurde (steht nicht in der Kartendatei, aber im Spielstand).</summary>
    [JsonInclude]
    public Gebaeudekatalog? Katalog { get; internal set; }

    /// <summary>Die Belegung am Start: die aus der Karte, sonst der eingebaute Ersatz.</summary>
    [JsonIgnore]
    public Startbelegung Startbelegung => Start ?? Startbelegung.Ersatz;

    /// <summary>Das Gebäude mit dieser Kennung – oder null.</summary>
    public Kartengebaeude? GebaeudeMit(string? kennung) => kennung is null ? null : Gebaeude.FirstOrDefault(g => g.Kennung == kennung);

    /// <summary>
    /// Die Partiekarte: dieselbe Karte mit einer anderen Startbelegung und anderen Betriebsnamen an Werkstattplätzen (Kennung → Name, null:
    /// keiner). Alles Übrige teilt sie mit dieser Karte (Wege, Natur, auch die schon gerechneten Formen – die Geometrie ist dieselbe), nur das
    /// Gelände rechnet sie selbst: Es ebnet die Bauflächen ihrer eigenen Häuser ein. Diese Karte bleibt unverändert.
    /// </summary>
    internal Stadtkarte MitBelegung(Startbelegung start, IReadOnlyDictionary<string, string?> betriebe)
    {
        var k = (Stadtkarte)MemberwiseClone();
        k._start = start;
        (k._gelaendeform, k._wasserplan, k._bauflaechen) = (null, null, null); // die Form fragt sonst weiter die Bauflächen dieser Karte ab
        k._gebaeude =Gebaeude.Select(g => betriebe.TryGetValue(g.Kennung, out var name) && name != g.Betrieb ? g.MitBetrieb(name) : g).ToList();
        return k;
    }

    /// <summary>
    /// Die Partiekarte seit „nur noch Bauzonen“ (15.11.2026): dieselbe Karte, aber kein Werkstattplatz trägt mehr einen Betrieb, und die
    /// Startbelegung setzt niemanden mehr auf einen Platz (<see cref="Startbelegung.OhnePlaetze"/>) – Wohnhäuser und
    /// Werkstätten stehen als Grundstücke in den Bauzonen (<see cref="Bauwesen"/>). Die Umlandbetriebe behalten Platz und Namen.
    /// </summary>
    internal Stadtkarte OhneStadtplaetze()
    {
        var alt = Startbelegung;
        var start = new Startbelegung { Spieler = new Spielerstart { Farbe = alt.Spieler.Farbe }, Haeuser = alt.Haeuser, Menschen = alt.Menschen, OhnePlaetze = true };
        var ohne = new Dictionary<string, string?>(StringComparer.Ordinal); // nur nachgeschlagen
        foreach (var g in Gebaeude)
            if (g.Art == Bausteinart.Werkstattplatz) ohne[g.Kennung] = null;
        return MitBelegung(start, ohne);
    }

    /// <summary>
    /// Eine Kartendatei von vor „nur noch Bauzonen“ (bis 16.11.2026): Ihre Werkstatt- und Wohnhausplätze und alles, was im Abschnitt „start“
    /// auf sie zeigt (Wohnhaus, Platz der Werkstatt in der Stadt, Startplatz des Spielers; die Hofstellen liest schon niemand mehr), werden
    /// still vergessen – die Häuser stehen in den Bauzonen (<see cref="Partie.Startortlos"/>). Umlandbetriebe behalten ihren Platz. Nur für
    /// Kartendateien (<see cref="AusJson"/>); die Karte in einem alten Spielstand bleibt, wie sie war (<see cref="Bauwesen.AltePlaetzeUmwandeln"/>).
    /// </summary>
    private void AlteStadtplaetzeVergessen()
    {
        // (der Baustein eines Gebäudes wird erst in Pruefen aufgelöst – hier steht nur seine Kennung im Katalog)
        bool Alt(Kartengebaeude g) => (g.Baustein ?? Katalog?.Finde(g.Katalog))?.Art is Bausteinart.Werkstattplatz or Bausteinart.Wohnhausplatz;
        var alte = new List<string>();
        foreach (var g in Gebaeude)
            if (Alt(g)) alte.Add(g.Kennung);
        if (_start is { } s)
        {
            Startbetrieb OhnePlatz(Startbetrieb b) => b.Platz == "" || !alte.Contains(b.Platz) ? b
                : new Startbetrieb { Art = b.Art, Produkt = b.Produkt, ErsatzName = b.ErsatzName };
            _start = new Startbelegung
            {
                Spieler = new Spielerstart { Farbe = s.Spieler.Farbe },
                Haeuser = s.Haeuser.Select(h => new Starthaus
                {
                    Name = h.Name, Volk = h.Volk, Glaube = h.Glaube, Geschlecht = h.Geschlecht, Wappen = h.Wappen, Farbe = h.Farbe,
                    Betriebe = h.Betriebe.Select(OhnePlatz).ToList(), Gewuerfelt = h.Gewuerfelt,
                }).ToList(),
                Umland = s.Umland, Hausnamen = s.Hausnamen,
            };
        }
        if (alte.Count > 0) _gebaeude = Gebaeude.Where(g => !Alt(g)).ToList();
    }

    /// <summary>Alle Gebäude einer Art (<see cref="Bausteinart"/>), in der Reihenfolge der Datei.</summary>
    public IEnumerable<Kartengebaeude> GebaeudeDerArt(string art) => Gebaeude.Where(g => g.Art == art);

    /// <summary>Kennung des Bausteins „Marktplatz“ im Gebäudekatalog.</summary>
    public const string MarktKatalog = "markt";

    /// <summary>Kennung des Bausteins „Marktplatz mit Ringfahrbahn“ (<see cref="Marktring"/>).</summary>
    public const string MarktringKatalog = "markt_ring";

    /// <summary>Ist das der Baustein eines Marktplatzes (mit oder ohne Ringfahrbahn)?</summary>
    public static bool IstMarkt(string? katalog) => katalog is MarktKatalog or MarktringKatalog;

    /// <summary>
    /// Die Marktplätze der Stadt (Gebäude mit dem Baustein <see cref="MarktKatalog"/>) in der Reihenfolge der Datei. Eine Stadt darf mehrere haben
    /// (Entscheidung des Nutzers vom 31.10.2026, Köln: Heumarkt, Alter Markt, Neumarkt). Sie sind EIN Stadtmarkt mit gemeinsamen Preisen und
    /// gemeinsamem Bestand; ein Karren fährt zum nächsten (<see cref="Wirtschaft.Stadtwirtschaft.MarktplatzVon"/>), und jeder Platz verbindet die
    /// Karrenstraßen, die ihn berühren (<see cref="Karrennetz.Marktlinien"/>).
    /// </summary>
    [JsonIgnore]
    public IReadOnlyList<Kartengebaeude> Marktplaetze => Gebaeude.Where(g => IstMarkt(g.Katalog)).ToList();

    /// <summary>
    /// Das Quadrat der Luftlinie vom Punkt zur Mitte des nächsten Marktplatzes – ohne Marktplatz zum Ursprung (früher lag der Markt immer dort).
    /// Mit einem Markt im Ursprung genau <c>x² + z²</c> wie bis Oktober 2026 (Standortwahl der KI).
    /// </summary>
    public double MarktAbstandQuadrat(double x, double z)
    {
        var best = double.MaxValue;
        foreach (var m in Gebaeude)
        {
            if (!IstMarkt(m.Katalog)) continue;
            var (dx, dz) = (x - m.Punkt[0], z - m.Punkt[1]);
            best = Math.Min(best, dx * dx + dz * dz);
        }
        return best < double.MaxValue ? best : x * x + z * z;
    }

    /// <summary>
    /// Die Wohnhausplätze in Konto-Reihenfolge: der des Spielers, dann die der KI-Häuser aus <see cref="Start"/> (auch wenn ein Haus nicht
    /// mitspielt), danach die übrigen Wohnhausplätze in der Reihenfolge der Datei (für weitere Häuser).
    /// </summary>
    [JsonIgnore]
    public IReadOnlyList<Kartengebaeude> Wohnhausplaetze
    {
        get
        {
            var alle = GebaeudeDerArt(Bausteinart.Wohnhausplatz).ToList();
            if (Start is not { } s) return alle;
            var vorn = new[] { s.Spieler.Wohnhaus }.Concat(s.Haeuser.Select(h => h.Wohnhaus))
                .Select(k => alle.FirstOrDefault(g => g.Kennung == k)).OfType<Kartengebaeude>().Distinct().ToList();
            return vorn.Concat(alle.Except(vorn)).ToList();
        }
    }

    /// <summary>
    /// Der feste Platz eines Betriebs (oder einer freien Liegenschaft) in der Karte: das Gebäude mit diesem <see cref="Kartengebaeude.Betrieb"/>,
    /// sonst der Startplatz des Spielers, wenn der Name zu ihm passt („Gießerei am Weinmarkt“). Null: kein fester Platz – neu gebaute
    /// Werkstätten stehen auf Grundstücken (<see cref="Bauwesen.PlatzVon"/>).
    /// </summary>
    public Kartengebaeude? PlatzVon(string betrieb)
    {
        if (Gebaeude.FirstOrDefault(g => g.Betrieb == betrieb) is { } fest) return fest;
        if (Startbelegung.OhnePlaetze) return null; // nur noch Bauzonen: Der Spieler hat keinen Platz in der Karte
        var s = Startbelegung.Spieler;
        foreach (var w in s.JeBeruf.Values.Prepend(s.Werkstatt))
            if (PasstZumMuster(betrieb, w.Name) && GebaeudeMit(w.Platz) is { } platz) return platz;
        return null;
    }

    /// <summary>„Gießerei am Weinmarkt“ passt zu „{art} am Weinmarkt“: Anfang und Ende stimmen, dazwischen steht etwas.</summary>
    private static bool PasstZumMuster(string name, string muster)
    {
        var i = muster.IndexOf("{art}", StringComparison.Ordinal);
        if (i < 0) return name == muster;
        var (vorn, hinten) = (muster[..i], muster[(i + 5)..]);
        return name.Length > vorn.Length + hinten.Length && name.StartsWith(vorn, StringComparison.Ordinal) && name.EndsWith(hinten, StringComparison.Ordinal);
    }

    internal static readonly JsonSerializerOptions Optionen = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter() }, // "klasse": "haupt" → Wegklasse.Haupt (ohne Rücksicht auf Groß/klein)
    };

    /// <summary>Liest die Karte aus dem JSON-Text der Kartendatei, löst ihre Gebäude im Katalog auf und prüft sie.</summary>
    /// <param name="alteStadtplaetze">Nur für Tests alter Spielstände: Werkstatt- und Wohnhausplätze und die Startbelegung darauf bleiben, wie sie
    /// in der Karte eines Spielstands von vor dem 16.11.2026 stehen. Sonst (jede Kartendatei) werden sie still vergessen
    /// (<see cref="AlteStadtplaetzeVergessen"/>).</param>
    /// <exception cref="KartenFehler">Wenn der Text kein gültiges JSON ist oder die Karte Fehler enthält (z. B. ein unbekannter Baustein).</exception>
    public static Stadtkarte AusJson(string json, Gebaeudekatalog katalog, bool alteStadtplaetze = false)
    {
        Stadtkarte? karte;
        try
        {
            karte = JsonSerializer.Deserialize<Stadtkarte>(json, Optionen);
        }
        catch (JsonException ex)
        {
            throw new KartenFehler(new[] { $"Kein gültiges JSON (Zeile {ex.LineNumber + 1}): {ex.Message}" });
        }
        if (karte is null)
            throw new KartenFehler(new[] { "Die Datei ist leer." });
        karte.Katalog = katalog;
        if (!alteStadtplaetze) karte.AlteStadtplaetzeVergessen();
        var fehler = karte.Pruefen();
        if (fehler.Count > 0)
            throw new KartenFehler(fehler);
        return karte;
    }

    /// <summary>Liest Karte und Katalog aus Dateien (für Tests und Werkzeuge).</summary>
    public static Stadtkarte AusDatei(string pfad, string katalogPfad) => AusJson(File.ReadAllText(pfad), Gebaeudekatalog.AusDatei(katalogPfad));

    /// <summary>Liest die Karte aus einer Datei, mit dem Katalog an seinem Platz: <c>karten/greybox.json</c> → <c>daten/katalog.json</c> daneben.</summary>
    public static Stadtkarte AusDatei(string pfad) => AusDatei(pfad, KatalogZu(pfad));

    /// <summary>Wo der Katalog zu einer Kartendatei liegt: <c>game/karten/x.json</c> → <c>game/daten/katalog.json</c>.</summary>
    public static string KatalogZu(string kartenpfad) =>
        Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(Path.GetFullPath(kartenpfad)))!, "daten", "katalog.json");

    /// <summary>
    /// Löst die Gebäude im Katalog auf und prüft, was Kern und Darstellung brauchen. Die Kartenregeln selbst (Straßenabstand, Tore,
    /// Kapazität) prüft schon das Werkzeug beim Schreiben. Leer = alles in Ordnung.
    /// </summary>
    public List<string> Pruefen()
    {
        var f = new List<string>();
        if (Format < BekanntesFormat)
            f.Add($"Format {Format} wird nicht mehr gelesen – die Karte mit dem Kartenwerkzeug neu schreiben (Format {BekanntesFormat}).");
        if (Format > BekanntesFormat) f.Add($"Format {Format} ist neuer als dieser Leser (kennt bis {BekanntesFormat}).");
        if (Raster <= 0) f.Add("raster muss größer als 0 sein.");
        if (Katalog is null) f.Add("Der Gebäudekatalog fehlt.");
        else f.AddRange(Katalog.Pruefen());

        static bool Punkt(double[]? p) => p is { Length: 2 };
        static bool Linie(IEnumerable<double[]> l) => l.All(Punkt);

        foreach (var w in Wege)
        {
            if (w.Linie.Count < 2) f.Add($"Weg „{w.Name}“: Die Linie braucht mindestens zwei Punkte.");
            if (!Linie(w.Linie)) f.Add($"Weg „{w.Name}“: Jeder Punkt hat genau zwei Zahlen [x, z].");
            if (w.Kurve is not null && !w.IstGlatt) f.Add($"Weg „{w.Name}“: kurve ist „{Wegkurve.Glatt}“ oder fehlt (nicht „{w.Kurve}“).");
            foreach (var b in w.Belag ?? new List<Belagstelle>())
                if (b.Von < 0 || b.Bis is { } bis && bis <= b.Von || b.Zustand is < 0 or > 1 || !Enum.IsDefined(b.Stufe))
                    f.Add($"Weg „{w.Name}“: Ein Belag braucht 0 ≤ von < bis, eine Stufe (trampelpfad, fahrweg, kies, pflaster) und zustand zwischen 0 und 1.");
        }
        foreach (var z in Bauzonen)
        {
            if (z.Flaeche.Count < 3) f.Add($"Bauzone {z.Kennung}: Die Fläche braucht mindestens drei Punkte.");
            if (!Linie(z.Flaeche)) f.Add($"Bauzone {z.Kennung}: Jeder Punkt hat genau zwei Zahlen [x, z].");
            if (z.Nur is { } nur && nur != Bauzone.NurWerkstatt) f.Add($"Bauzone {z.Kennung}: nur ist „{Bauzone.NurWerkstatt}“ oder fehlt (nicht „{nur}“).");
        }

        foreach (var g in Gebaeude)
        {
            var wer = $"Gebäude „{g.Kennung}“";
            if (string.IsNullOrWhiteSpace(g.Kennung)) f.Add($"Ein Gebäude ({g.Katalog}) hat keine Kennung.");
            g.Baustein = Katalog?.Finde(g.Katalog);
            if (g.Baustein is null)
                f.Add($"{wer}: Den Baustein „{g.Katalog}“ gibt es im Katalog nicht.");
            else if (!Bausteinart.ImGebaeude.Contains(g.Baustein.Art))
                f.Add($"{wer}: Ein Baustein der Art „{g.Baustein.Art}“ ({g.Katalog}) steht nicht unter gebaeude.");
            if (!Punkt(g.Punkt)) f.Add($"{wer}: punkt hat genau zwei Zahlen [x, z].");
            if (g.Massstab <= 0) f.Add($"{wer}: massstab muss größer als 0 sein.");
            if (g.Katalog == MarktringKatalog && g.Anschluesse is { } anschluesse) f.AddRange(Marktring.Unvollstaendig(anschluesse).Select(a => $"{wer}: {a.Text}"));
            if (g.Art == Bausteinart.Umlandbetrieb && string.IsNullOrWhiteSpace(g.Betrieb))
                f.Add($"{wer}: Ein Umlandbetrieb braucht den Namen seines Betriebs als betrieb.");
        }
        foreach (var doppelt in Gebaeude.GroupBy(g => g.Kennung).Where(x => x.Count() > 1))
            f.Add($"Gebäude: Die Kennung „{doppelt.Key}“ ist doppelt.");
        foreach (var doppelt in Gebaeude.Where(g => g.Betrieb is not null).GroupBy(g => g.Betrieb).Where(x => x.Count() > 1))
            f.Add($"Gebäude: Der Betrieb „{doppelt.Key}“ steht an mehreren Plätzen.");

        foreach (var m in Mauern)
        {
            if (m.Linie.Count < 2 || !Linie(m.Linie)) f.Add($"Mauer „{m.Name}“: Die Linie braucht mindestens zwei Punkte [x, z].");
            if (Katalog is not null && Katalog.Finde(m.Katalog) is not { Art: Bausteinart.Mauer })
                f.Add($"Mauer „{m.Name}“: Den Mauer-Baukasten „{m.Katalog}“ gibt es im Katalog nicht.");
            foreach (var t in m.Tore.Where(t => !Punkt(t.Punkt)))
                f.Add($"Tor „{t.Name}“: punkt hat genau zwei Zahlen [x, z].");
        }

        bool IstNatur(string kennung) => Katalog?.Finde(kennung) is { Art: Bausteinart.Natur };
        foreach (var n in Natur.Flaechen)
        {
            var wer = $"Naturfläche „{n.Name}“";
            if (n.Flaeche.Count < 3 || !Linie(n.Flaeche)) f.Add($"{wer}: Die Fläche braucht mindestens drei Punkte [x, z].");
            if (n.Dichte < 0) f.Add($"{wer}: dichte darf nicht negativ sein.");
            foreach (var teil in n.Gruppen.SelectMany(g => g.Teile))
            {
                if (teil.Anzahl is not { Length: 2 } a || a[0] < 0 || a[1] < a[0]) f.Add($"{wer}: anzahl ist [von, bis] mit 0 ≤ von ≤ bis.");
                if (Katalog is not null)
                    foreach (var art in teil.Arten.Keys.Where(k => !IstNatur(k)))
                        f.Add($"{wer}: Den Natur-Baustein „{art}“ gibt es im Katalog nicht.");
            }
        }
        // Felsstücke sperren nichts, aber ein kaputter Eintrag lässt sich nicht zeichnen (die Werkstatt lehnt ihn ebenso ab)
        if (Felsen?.Stuecke is { } stuecke && stuecke.Any(s => s is null || !Punkt(s.Punkt)))
            f.Add("felsen.stuecke: Jedes Felsstück ist ein Objekt mit punkt [x, z].");
        if (Katalog is not null)
            foreach (var p in Natur.Pflanzen.Where(p => !IstNatur(p.Katalog)))
                f.Add($"Pflanze bei [{string.Join(", ", p.Punkt)}]: Den Natur-Baustein „{p.Katalog}“ gibt es im Katalog nicht.");

        foreach (var n in Natur.Felder)
        {
            var wer = $"Feld „{n.Name}“";
            if (n.Flaeche.Count < 3 || !Linie(n.Flaeche)) f.Add($"{wer}: Die Fläche braucht mindestens drei Punkte [x, z].");
            if (n.Streifen <= 0 || n.Laenge <= 0) f.Add($"{wer}: streifen und laenge müssen größer als 0 sein.");
        }
        foreach (var w in Wasser)
        {
            var wer = $"Gewässer „{w.Name}“";
            if (!Wasserform.Arten.Contains(w.Art)) f.Add($"{wer}: Die Art „{w.Art}“ gibt es nicht (erlaubt: {string.Join(", ", Wasserform.Arten)}).");
            else if (w.IstLinie && (w.Linie is not { Count: >= 2 } l || l.Any(p => p is not { Length: >= 2 and <= 4 })))
                f.Add($"{wer}: linie braucht mindestens zwei Punkte [x, z] (mit Breite und Tiefe [x, z, breite, tiefe]).");
            else if (!w.IstLinie && (w.Flaeche is not { Count: >= 3 } fl || !Linie(fl)))
                f.Add($"{wer}: flaeche braucht mindestens drei Punkte [x, z].");
            if (w.Breite < 0 || w.Tiefe is <= 0 || w.Stroemung is < 0) f.Add($"{wer}: breite, tiefe und stroemung dürfen nicht negativ sein (tiefe größer als 0).");
        }
        foreach (var u in Uebergaenge)
        {
            if (u.Art is not (Uebergang.Faehre or Uebergang.Bruecke)) f.Add($"Übergang „{u.Name}“: Die Art „{u.Art}“ gibt es nicht (faehre; bruecke aus Format 1).");
            if (!Punkt(u.Von) || !Punkt(u.Bis)) f.Add($"Übergang „{u.Name}“: von und bis haben genau zwei Zahlen [x, z].");
        }
        if (Groesse is not null && (Groesse.Length != 2 || Groesse.Any(x => x <= 0))) f.Add("groesse ist [Breite, Tiefe] mit zwei Zahlen größer als 0.");
        if (Mitte is not null && !Punkt(Mitte)) f.Add("mitte hat genau zwei Zahlen [x, z].");
        if (Rand is <= 0) f.Add("rand muss größer als 0 sein.");
        _grenzen = null; // die Gebäude haben jetzt ihren Baustein (für die abgeleitete Größe)

        if (Start is { } s) StartPruefen(s, f);
        return f;
    }

    private void StartPruefen(Startbelegung s, List<string> f)
    {
        if (s.OhnePlaetze)
        {
            // Partiekarte seit „nur noch Bauzonen“: Die Plätze gelten nicht – geprüft wird nur, wer mitspielt.
            foreach (var doppelt in s.Haeuser.GroupBy(h => h.Name).Where(x => x.Count() > 1))
                f.Add($"Start: Das Haus „{doppelt.Key}“ steht doppelt.");
            return;
        }
        foreach (var h in s.Haeuser)
        {
            if (string.IsNullOrWhiteSpace(h.Name)) f.Add("Start: Ein Haus hat keinen Namen.");
            if (h.Wappen.Fehler() is { } wf) f.Add($"Start, {h.Name}: {wf}");
            if (h.Betriebe.Count == 0) f.Add($"Start, {h.Name}: Ein Haus braucht mindestens einen Betrieb.");
            foreach (var b in h.Betriebe)
            {
                // Eine Werkstatt in der Stadt hat keinen Platz (sie steht in einer Bauzone, Startortlos); ein Platz ist immer ein Umlandbetrieb.
                if (b.Platz == "") continue;
                var platz = GebaeudeMit(b.Platz);
                // (die Karte in einem alten Spielstand nennt hier noch den Werkstattplatz – eine Kartendatei nicht mehr, AlteStadtplaetzeVergessen)
                if (platz is not { Art: Bausteinart.Umlandbetrieb or Bausteinart.Werkstattplatz })
                    f.Add($"Start, {h.Name}: „{b.Platz}“ ist kein Umlandbetrieb der Karte.");
                else if (string.IsNullOrWhiteSpace(platz.Betrieb))
                    f.Add($"Start, {h.Name}: Am Platz „{b.Platz}“ fehlt der Name des Betriebs (betrieb).");
                else if (platz.Art == Bausteinart.Umlandbetrieb && platz.Baustein!.BetriebsartWert != b.Art)
                    f.Add($"Start, {h.Name}: Auf „{b.Platz}“ steht {platz.Baustein.Anzeigename}, nicht {b.Art}.");
            }
        }
        foreach (var doppelt in s.Haeuser.GroupBy(h => h.Name).Where(x => x.Count() > 1))
            f.Add($"Start: Das Haus „{doppelt.Key}“ steht doppelt.");
        foreach (var doppelt in s.Haeuser.GroupBy(h => h.Wappen).Where(x => x.Count() > 1))
            f.Add($"Start: Zwei Häuser führen dasselbe Wappen ({string.Join(", ", doppelt.Select(h => h.Name))}).");
        // Umland-Startplätze ohne Haus (17.11.2026): Umlandbetriebe der Karte mit Namen und passender Art
        foreach (var b in s.Umland ?? new List<Startbetrieb>())
        {
            var platz = GebaeudeMit(b.Platz);
            if (platz is not { Art: Bausteinart.Umlandbetrieb })
                f.Add($"Start, Umland: „{b.Platz}“ ist kein Umlandbetrieb der Karte.");
            else if (string.IsNullOrWhiteSpace(platz.Betrieb))
                f.Add($"Start, Umland: Am Platz „{b.Platz}“ fehlt der Name des Betriebs (betrieb).");
            else if (platz.Baustein!.BetriebsartWert != b.Art)
                f.Add($"Start, Umland: Auf „{b.Platz}“ steht {platz.Baustein.Anzeigename}, nicht {b.Art}.");
        }
        foreach (var n in s.Hausnamen ?? new List<string>())
            if (string.IsNullOrWhiteSpace(n)) f.Add("Start: Ein Hausname ist leer.");
        foreach (var doppelt in (s.Hausnamen ?? new List<string>()).GroupBy(Partieaufbau.Hausname).Where(x => x.Count() > 1))
            f.Add($"Start: Der Hausname „{doppelt.First()}“ steht doppelt.");
        foreach (var doppelt in s.Haeuser.SelectMany(h => h.Betriebe.Select(b => b.Platz)).Concat((s.Umland ?? new List<Startbetrieb>()).Select(b => b.Platz))
                     .Where(p => p != "").GroupBy(p => p).Where(x => x.Count() > 1))
            f.Add($"Start: Der Platz „{doppelt.Key}“ ist mehrfach vergeben.");
    }

    private Stadtfronten? _fronten;

    /// <summary>
    /// Die Straßenfronten der Bauzonen mit ihren Parzellen und der Belegung am Partiebeginn (<see cref="Stadtfronten"/>, Häuserzeilen seit
    /// 21.11.2026) – beim ersten Abruf gerechnet und gemerkt; die Karte ändert sich in der Partie nicht.
    /// </summary>
    [JsonIgnore]
    public Stadtfronten Fronten => _fronten ??= Stadtfronten.Rechnen(this);

    private (Frontvorgaben Vorgaben, Stadtfronten Fronten)? _frontenMit;

    /// <summary>
    /// Die Straßenfronten mit diesen Vorgaben (aus den Daten, Abschnitt „zeilen“) – gemerkt für dieselben Vorgaben; die Standardvorgaben geben
    /// <see cref="Fronten"/>. Gleiche Werte ergeben dieselben Parzellen.
    /// </summary>
    public Stadtfronten FrontenMit(Frontvorgaben v)
    {
        if (ReferenceEquals(v, Frontvorgaben.Standard)) return Fronten;
        lock (_frontenSperre)
        {
            if (_frontenMit is { } m && ReferenceEquals(m.Vorgaben, v)) return m.Fronten;
            var f = Stadtfronten.Rechnen(this, v);
            _frontenMit = (v, f);
            return f;
        }
    }

    private readonly object _frontenSperre = new();

    /// <summary>Die Bauzone, in der der Punkt liegt – sonst die nächste (null ohne Bauzonen).</summary>
    public Bauzone? ZoneBei(double x, double z) =>
        Bauzonen.FirstOrDefault(b => b.Enthaelt(x, z))
        ?? Bauzonen.OrderBy(b => b.Abstand(x, z)).ThenBy(b => b.Kennung, StringComparer.Ordinal).FirstOrDefault();
}

/// <summary>Kleine Rechenhilfen für Punkte und Flächen auf dem Boden.</summary>
internal static class Geometrie
{
    /// <summary>Kürzester Abstand vom Punkt p zur Strecke a–b.</summary>
    public static double AbstandZurStrecke(double px, double pz, double ax, double az, double bx, double bz)
    {
        var (dx, dz) = (bx - ax, bz - az);
        var l2 = dx * dx + dz * dz;
        var t = l2 == 0 ? 0 : Math.Clamp(((px - ax) * dx + (pz - az) * dz) / l2, 0, 1);
        var (qx, qz) = (ax + t * dx - px, az + t * dz - pz);
        return Math.Sqrt(qx * qx + qz * qz);
    }

    /// <summary>Liegt der Punkt im Vieleck? (Strahlverfahren, wie im Kartenwerkzeug.)</summary>
    public static bool ImVieleck(double x, double z, IReadOnlyList<double[]> vieleck)
    {
        var drin = false;
        for (int i = 0, j = vieleck.Count - 1; i < vieleck.Count; j = i++)
        {
            var (x1, z1, x2, z2) = (vieleck[i][0], vieleck[i][1], vieleck[j][0], vieleck[j][1]);
            if ((z1 > z) != (z2 > z) && x < (x2 - x1) * (z - z1) / (z2 - z1) + x1)
                drin = !drin;
        }
        return drin;
    }
}
