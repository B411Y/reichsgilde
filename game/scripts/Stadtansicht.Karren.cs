using Godot;
using Reichsgilde.Core;
using static Reichsgilde.Karrenabstand;
using Reichsgilde.Core.Gauner;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Karren (Teil der <c>partial class Stadtansicht</c>): Handkarren, Pferdekarren und Großer Pferdekarren als Modelle aus Blender
/// (<c>karren/karren_hand.glb</c>, <c>karren_pferd.glb</c>, <c>karren_pferd_gross.glb</c>, Fahrtrichtung +Z) – ohne Tier und ohne Figur, mit Rädern als
/// eigenen Knoten (<c>Rad_*</c>), die sich nach der gefahrenen Strecke drehen. Zieher und Zugtiere sind eigene Figuren an den Ankern
/// (<c>Stadtansicht.Zugtiere.cs</c>): ein Passant aus dem Fuhrmann des Karrens, Pferde mit Skelett (nah), gebacken (ab Zoom 50) und als Fernnetz (ab 100).
///
/// Die Darstellung rechnet nichts aus, sie liest nur den <see cref="Karren"/> des Kerns: Zustand (fährt, steht am Betrieb oder am Tor), Ladung (wie viele Sorten),
/// Besitzer (Farbe von Plane, Wimpel und Decke) und den Fuhrmann (<see cref="Karren.FuhrmannIn"/>). <see cref="KarrenBewegen"/> schiebt den Karren und stellt das
/// Tempo der Räder, Schritte und Hufe so ein, dass nichts rutscht. Karren außerhalb des Bildes werden nicht animiert.
/// </summary>
public partial class Stadtansicht
{
    /// <summary>Ein Karren in der Stadtansicht: der Knoten mit Ort und Drehung, das Modell darunter und alles, was wir davon schalten.</summary>
    private sealed class KarrenAnsicht
    {
        public required Node3D Wurzel { get; init; }
        public required KarrenArt Art { get; init; }
        /// <summary>Die Räder des Modells (Knoten, Ruhelage, Halbmesser, Drehwinkel): <see cref="KarrenRaederDrehen"/>.</summary>
        public Rad[] Raeder { get; init; } = Array.Empty<Rad>();
        /// <summary>Die Stützbeine des Handkarrens (nur im Stand gezeigt) und ob sie gerade sichtbar sind.</summary>
        public Node3D? Stuetze { get; init; }
        public bool StuetzeSichtbar { get; set; }
        /// <summary>Die Zugtiere (ein oder zwei Pferde) an den Ankern des Karrens.</summary>
        public Zugtier[] Tiere { get; set; } = Array.Empty<Zugtier>();
        /// <summary>Der Halter des Ziehers am Anker (null ohne Figur) und ob er gerade gezeigt wird (Nachtregel: nur ein fahrender Karren hat seinen Fuhrmann bei sich).</summary>
        public Node3D? FahrerHalter { get; set; }
        /// <summary>Lage und Ausrichtung des Ziehers zum Zugpunkt (Bild des Tiers; Stadtansicht.Zugtiere.cs). Der Kutscher auf dem Bock fährt mit dem Wagen (FahrerVersatz null).</summary>
        public Vector3? FahrerVersatz { get; set; }
        public Basis FahrerBasis { get; set; } = Basis.Identity;
        /// <summary>Z des Zugpunkts im Modell des Karrens (Anker am Deichselende bzw. beim Handkarren der Standpunkt des Ziehers) und Z des Drehpunkts (vorderste Radachse; Einachser 0).</summary>
        public float ZugZ { get; init; }
        public float DrehpunktZ { get; init; }
        /// <summary>Der Vorderwagen des Drehschemels (Knoten „Vorderwagen“, Ursprung = Reibnagel; null beim Einachser und bei starren Wagen): er dreht gegen den Kasten.</summary>
        public Node3D? Vorderwagen { get; init; }
        /// <summary>Die Schleppkurve (Gespannlauf.cs): Zugtier am Weg, Wagen hängt nach. Null ohne Modell.</summary>
        public Gespannlauf? Lauf { get; init; }
        /// <summary>KW-14: Deckkraft (0 verborgen, 1 ganz zu sehen) beim Aus- und Einblenden am Ziel bzw. Start (<see cref="Karrenblende"/>) und der zuletzt gesetzte Wert.</summary>
        public float Deckkraft { get => Fahrt.Deckkraft; set => Fahrt = Fahrt with { Deckkraft = value }; }
        public float DeckkraftGesetzt { get; set; } = -1f;
        /// <summary>Zeigen die Netze gerade die Kopien mit Raster (<see cref="KarrenDeckkraftSetzen"/>)?</summary>
        public bool Gerastert { get; set; }
        /// <summary>Netze, die in dieser Blende ihre Kopie schon tragen: Danach ändert sich je Bild nur noch ihre Deckkraft.</summary>
        public HashSet<Node> MitRaster { get; } = new();
        /// <summary>Bilder, bis der verborgene Wagen seine Kopien mit Raster vorab bekommt (<see cref="KarrenDeckkraftSetzen"/>; die Oberflächendetails stellen neue Netze erst am Ende des Bildes um).</summary>
        public int Vorwaermen { get; set; } = 5;
        public bool FahrerSichtbar { get; set; } = true;
        /// <summary>„Ladung1“ bis „LadungN“ des Modells (Kisten, Säcke, Fässer): so viele sichtbar, wie Sorten geladen sind.</summary>
        public required MeshInstance3D[] Ladung { get; init; }
        public MeshInstance3D? Plane { get; init; }
        public List<Begleiter> Geleit { get; } = new(2);
        public (Begleitschutzbild.Dienst, Volk, string, string) GeleitSchluessel { get; set; }
        /// <summary>Wie viele Ladungsknoten gerade sichtbar sind (-1 = noch nie gesetzt); geschaltet wird nur beim Wechsel.</summary>
        public int GezeigteLadung { get; set; } = -1;
        /// <summary>Wo das Gespann in diesem Bild steht (Zugpunkt) und wohin es geht – wie gesetzt; null vor dem ersten Setzen.</summary>
        public Vector3? GespannZug { get; set; }
        public Vector3 GespannRichtung { get; set; }
        /// <summary>Richtung der Deichsel vom Wagen zum Tier (beim Wenden weicht das Tier davon ab); die Begleiter gehen neben der Deichsel.</summary>
        public Vector3 GespannDeichsel { get; set; }
        /// <summary>Zugpunkt im vorigen Bild und wie lange (Sekunden) die Begleiter noch stehen bleiben, weil der Karren zurücksetzt (Stadtansicht.Begleitschutz.cs).</summary>
        public Vector3? GeleitZugVorher { get; set; }
        public float GeleitHalten { get; set; }
        /// <summary>Überfallbild (<see cref="Raubbild"/>): so viele Sorten hält das Bild nach dem Raub stadtauswärts noch bis hinter die Mauer (0 = keine, es gilt der Kern).</summary>
        public int RaubGehalten { get; set; }
        /// <summary>Versetzt die Bilder, in denen Karren animiert werden, damit nicht alle im selben Bild dran sind.</summary>
        public int Versatz { get; init; }
        /// <summary>Der Fuhrmann am Karren (Zieher, Kutscher), eine Passantenfigur mit Skelett; null, wenn das Figurenmodell oder der Kern fehlt.</summary>
        public Figur? Fahrer { get; set; }
        /// <summary>Die sichtbare Fahrt mit fester Geschwindigkeit (Stadtansicht.Karren.cs, <see cref="Karrenzug"/>) und die Profile, mit denen sie zuletzt gerechnet wurde.</summary>
        public Karrenzug Zug { get; } = new();
        /// <summary>Wo der Karren auf dem Weg gezeigt wird (Meter vom Hof), ob er auf dem Weg ist (nicht am Hof), ob er dem Markt zu fährt, auf welchem Weg und sein letztes Tempo (Meter je Sekunde): die Folgeregel (<see cref="KarrenFolgen"/>) liest das von den Karren desselben Betriebs.</summary>
        public Bildfahrt Fahrt { get; set; }
        /// <summary>Der Wagen parkt am Marktrand (Stadtansicht.Marktparken.cs); null auf der Straße.</summary>
        public Parkfahrt? Parken { get; set; }
        /// <summary>Er ist ausgeparkt und muss auf eine Sonderfahrt, die nicht über diese Straße führt: Er rollt noch ein Stück und blendet aus.</summary>
        public bool SonderAb { get; set; }
        /// <summary>Er hat das Ausparken aufgegeben und ist ausgeblendet (<see cref="Marktsteuerung{T}.GibtAuf"/>): Im nächsten Bild gilt der Kern.</summary>
        public bool VomKern { get; set; }
        /// <summary>So lange (Sekunden) ist der Start seiner Sonderfahrt schon versperrt, obwohl der Kern am Ziel ist (<see cref="Karrenblende.SonderGeduld"/>).</summary>
        public float SonderGesperrt { get; set; }
        /// <summary>So lange (Sekunden) wartet diese Sonderfahrt schon am Start, weil dort jemand steht oder geht (höchstens <see cref="Karrenblende.SonderGeduld"/>).</summary>
        public float LeuteGewartet { get; set; }
        /// <summary>Was er sich in der Schlange vor den Stellplätzen merkt (<see cref="Marktschlange"/>).</summary>
        public Schlangenstand Schlange { get; } = new();
        /// <summary>Wo seine Sonderfahrt vom Markt fort beginnt (Meter), wenn er am Markt keinen Stellplatz hat.</summary>
        public float SonderVon { get; set; }
        /// <summary>Fester Name für die Reihenfolge bei gleicher Stelle (<see cref="Karrenkolonne"/>).</summary>
        public string? Rang { get; set; }
        public float Meter => Fahrt.Meter;
        public bool ZumMarkt => Fahrt.ZumMarkt;
        /// <summary>Die Ladung (Sorten) der letzten Fahrten (<see cref="Karrenladung"/>).</summary>
        public Karrenladung Fuhre { get; } = new();
        /// <summary>Gezeigter Bereich der laufenden Fahrt (<see cref="Karrenblende.Bereich"/>); leer, wenn die Fahrt ganz verborgen bleibt.</summary>
        public (float Von, float Bis) Bereich { get; set; }
        public bool AufWeg { get; set; }
        public Vector3[]? WegRef { get; set; }
        /// <summary>Führt <see cref="WegRef"/> zum Hafen (sonst zum Markt)?</summary>
        public bool WegZumHafen { get; set; }
        public required string Typ { get; init; }
        public float Spur { get; set; }
        public float Tempo { get; set; } = 1f;
        /// <summary>Takt des Spiels (Ticks je Sekunde), zu dem <see cref="Tempo"/> gehört; ein verkaufter Wagen rechnet sein Tempo damit um.</summary>
        public double TempoTakt { get; set; }
        public (Fahrprofil Hin, Fahrprofil Zurueck)? ZugProfile { get; set; }
        /// <summary>Der Karren wird gerade auf einer Sonderfahrt gezeigt (selbst gefahren: am anderen Betrieb, von oder zu einem anderen Betrieb; Stadtansicht.Karrenfahrt.cs) und die Angaben dazu.</summary>
        public bool Sonder { get; set; }
        public (KarrenZustand Zustand, long Ankunft, string Von, string Nach)? SonderSchluessel { get; set; }
        public double SonderDauer { get; set; } = 1;
        /// <summary>Die Sonderfahrt im Bild: ihre Nummer, ihr Weg (bleibt, bis der Wagen ausgeblendet ist) und wo der Kern ihn darauf zuletzt hatte (Meter).</summary>
        public int SonderNummer { get; set; }
        public Vector3[]? SonderWeg { get; set; }
        public float SonderMeter { get; set; }
        /// <summary>Seine gebuchte Fahrt (Stadtansicht.Karrenbahn.cs), solange das Bild sie zeigt.</summary>
        public Buchungsbild? Gebucht { get; set; }
        /// <summary>Setzt der Handkarren gerade zurück? Dann drehen die Räder rückwärts, und der Zieher geht rückwärts.</summary>
        public bool Rueckwaerts { get; set; }
        /// <summary>Wie schnell der Karren im letzten Bild fuhr (Meter je echter Sekunde): treibt Räder und Schritte.</summary>
        public float Geschwindigkeit { get; set; }
        /// <summary>Die Bahn seiner Fahrt (Zugpunkt und Kurs je Meter) und wo er darauf zuletzt stand: Die Figuren sehen daran, wohin er fährt (<see cref="Karrenausweichen"/>).</summary>
        public Func<float, (System.Numerics.Vector2 Zug, System.Numerics.Vector2 Kurs)>? Bahn { get; set; }
        public float BahnMeter { get; set; }
        /// <summary>Seine Fahrt vorausgerechnet (Stadtansicht.Karrenausweichen.cs), solange er im Bild oder nah daran ist.</summary>
        public Karrenvorlauf? Vorlauf { get; set; }
        /// <summary>Hufklang (Stadtansicht.KarrenKlang.cs): der Untergrund unter dem Karren, wann er zuletzt gelesen wurde (echte Sekunden) und der Betrieb für das Protokoll.</summary>
        public KlangKarren.Untergrund KlangBoden { get; set; } = KlangKarren.Untergrund.Erde;
        public double KlangGelesen { get; set; } = double.NegativeInfinity;
        public string KlangName { get; set; } = "";
        public string KlangWo { get; set; } = "";
        public Vector3[]? KlangProbeWeg { get; set; }
        public string KlangProbeText { get; set; } = "";
        /// <summary>Messung der sichtbaren Hinfahrt: Spielminute des Starts (−1 keine läuft, −2 ungültig: der Karren war aus dem Bild oder wurde abgeglichen) und die gezeigte Strecke in Metern.</summary>
        public double HinStart { get; set; } = -1;
        public float HinStrecke { get; set; }
        public float HinLetzte { get; set; }
    }

    /// <summary>Ein Rad des Karrens: der Knoten und seine Ruhelage, der Halbmesser (Meter) und der gesamte Drehwinkel (Bogenmaß) um die lokale X-Achse.</summary>
    private sealed class Rad
    {
        public required Node3D Knoten { get; init; }
        public required Transform3D Ruhe { get; init; }
        public required float Radius { get; init; }
        public float Winkel { get; set; }
        /// <summary>Letzter Ort des Rades in der Welt (für den eigenen Weg des Rades, <see cref="KarrenRaederDrehen"/>).</summary>
        public Vector3 Letzte { get; set; }
        public bool LetzteGueltig { get; set; }
        /// <summary>Das Rad hängt am Vorderwagen (Drehschemel) und fährt in dessen Richtung, nicht in der des Kastens.</summary>
        public bool AmVorderwagen { get; init; }
    }

    /// <summary>
    /// Was an einer Karrenart verschieden ist: das Modell, die Räder (Knotennamen, Halbmesser nach <c>tools/modelle/karren.py</c>, falls das Modell ihn nicht als
    /// Extra <c>radius</c> mitbringt), der Anker und der Clip des Ziehers, die Zugtierart (<c>pferd</c>; null: keines) mit ihren Ankern.
    /// </summary>
    private sealed record KarrenArt(string Datei, (string Name, float Radius)[] Raeder, string ZieherAnker, string ZieherClip, string? Tier, string[] TierAnker, bool Pferd = false,
        string? Drehschemel = null, bool TierFolgtDeichsel = false);

    /// <summary>
    /// Die drei Karrenarten (Hand, Pferd, Großer Pferdekarren), nach <see cref="Karren.Typ"/>. Der Handkarren wird gezogen (Nutzer, 10.11.2026): der Zieher steht an der Zugstange vorn
    /// (<c>Anker_Ziehen</c>, Hände hinter dem Körper, Clip „Ziehen“); an den Pferdekarren sitzt er auf dem Bock („SitzenBock“, auch beim Halt).
    /// </summary>
    private static readonly Dictionary<string, KarrenArt> KarrenArten = new()
    {
        ["Handkarren"] = new("karren/karren_hand", new[] { ("Rad_L", 0.45f), ("Rad_R", 0.45f) }, "Anker_Ziehen", "Ziehen", null, Array.Empty<string>()),
        // Pferdekarren (1 Pferd, Zweirad, Gabeldeichsel) und Großer Pferdekarren (2 Pferde, Vierrad mit Drehschemel, Mittelbaum zwischen den Pferden): der Fuhrmann sitzt auf dem Bock;
        // die Tiere gehen in Richtung der Deichsel (die Schere bzw. der Mittelbaum führt sie, kein Knick Tier/Deichsel).
        ["Pferdekarren"] = new("karren/karren_pferd", new[] { ("Rad_L", 0.72f), ("Rad_R", 0.72f) }, "Anker_Bock", "SitzenBock", "pferd",
            new[] { "Anker_Deichsel" }, Pferd: true, TierFolgtDeichsel: true),
        ["Großer Pferdekarren"] = new("karren/karren_pferd_gross", new[] { ("Rad_HL", 0.66f), ("Rad_HR", 0.66f), ("Rad_VL", 0.42f), ("Rad_VR", 0.42f) }, "Anker_Bock", "SitzenBock", "pferd",
            new[] { "Anker_Pferd_L", "Anker_Pferd_R" }, Pferd: true, Drehschemel: "Vorderwagen", TierFolgtDeichsel: true),
    };

    /// <summary>So weit (in Metern) darf ein Karren außerhalb des Bildes stehen und wird noch animiert (seine Tiere sind rund 5 m lang).</summary>
    private const float KarrenRandMeter = 6f;

    internal static (float Vorn, float Hinten) KarrenGespann(string typ) => Karrenabstand.KarrenGespann(typ);

    /// <summary>So weit (Meter) neben der Mitte des Weges fahren die Karren: auf ihrer rechten Seite (Rechtsverkehr, Schritt 5d).</summary>
    private const float KarrenSpur = 0.9f;

    private KarrenAnsicht KarrenErzeugen(Karren karren, Color besitzer, int nummer)
    {
        var art = KarrenArten.GetValueOrDefault(karren.Typ) ?? KarrenArten["Handkarren"];
        var wurzel = new Node3D { Name = "Karren" };
        AddChild(wurzel);
        // Zustand: nur die Hausfarbe (Besitzer); „Ladung1–3“, „Plane“ und „Stuetze“ schaltet KarrenBewegen
        var modell = ModellEinsetzen(art.Datei, wurzel, Vector3.Zero, new ModellZustand(Besitzer: besitzer))?.Wurzel;
        var ladung = new List<MeshInstance3D>();
        MeshInstance3D? plane = null;
        var raeder = new List<Rad>();
        Node3D? stuetze = null;
        if (modell is not null)
        {
            for (var i = 1; modell.FindChild($"Ladung{i}", true, false) is MeshInstance3D teil; i++)
            {
                teil.Visible = false;
                ladung.Add(teil);
            }
            plane = modell.FindChild("Plane", true, false) as MeshInstance3D;
            if (plane is not null) plane.Visible = false;
            stuetze = modell.FindChild("Stuetze", true, false) as Node3D;
            if (stuetze is not null) stuetze.Visible = false;
            foreach (var (name, radius) in art.Raeder)
                if (modell.FindChild(name, true, false) is Node3D rad)
                    raeder.Add(new Rad { Knoten = rad, Ruhe = rad.Transform, Radius = RadHalbmesser(rad, radius), AmVorderwagen = art.Drehschemel is not null && rad.Name.ToString().StartsWith("Rad_V") });
        }
        // Zugpunkt und Drehpunkt des Gespanns aus den vorhandenen Ankern und Rädern (Anker_Deichsel bzw. Anker_Ziehen; vorderste Radachse)
        var zugZ = modell is null ? 0f : (art.TierAnker.Length > 0 ? art.TierAnker[0] : art.ZieherAnker) is { } zugName && modell.FindChild(zugName, true, false) is Node3D zugAnker ? zugAnker.Position.Z : 0f;
        // Drehschemel: der Ursprung des Knotens „Vorderwagen“ ist der Reibnagel (Drehpunkt, vordere Achse); sein Abstand zum Modellursprung (hintere Achse) ist der Radstand
        var vorderwagen = modell is not null && art.Drehschemel is { } vwName ? modell.FindChild(vwName, true, false) as Node3D : null;
        var drehZ = vorderwagen is not null ? vorderwagen.Position.Z : raeder.Count == 0 ? 0f : Math.Max(0f, raeder.Max(r => r.Ruhe.Origin.Z));
        var radstand = vorderwagen is not null ? drehZ : 0f;
        var lauf = modell is null || zugZ - drehZ < 0.3f ? null
            : art.Tier is null ? new Gespannlauf(zugZ - drehZ, 0, 80, 1.0)
            : art.TierFolgtDeichsel ? new Gespannlauf(zugZ - drehZ, radstand, 30, 3.0, 40) // Schere bzw. Mittelbaum führen das Tier: kleiner Knick; Drehschemel höchstens 40° gegen den Kasten (Unterlauf)
            : art.Pferd ? new Gespannlauf(zugZ - drehZ, 0, 45, 3.0) : new Gespannlauf(zugZ - drehZ, 0, 50, 2.5);
        var ansicht = new KarrenAnsicht
        {
            Typ = karren.Typ, ZugZ = zugZ, DrehpunktZ = drehZ, Lauf = lauf, Vorderwagen = vorderwagen,
            Wurzel = wurzel, Art = art, Raeder = raeder.ToArray(), Stuetze = stuetze, Ladung = ladung.ToArray(), Plane = plane, Versatz = nummer,
            KlangName = $"{karren.Heimat.Name} {karren.Typ} {nummer + 1}",
        };
        if (modell is not null && _wirtschaft is { } w)
        {
            var fuhrmann = karren.FuhrmannIn(w); // abgeleitet aus Haus und Karren: derselbe Karren hat immer denselben Fuhrmann und dieselben Fellfarben
            ansicht.Tiere = ZugtiereEinsetzen(modell, art, fuhrmann);
            ansicht.Fahrer = KarrenFuhrmannEinsetzen(ansicht, modell, art, fuhrmann);
        }
        return ansicht;
    }

    /// <summary>Der Halbmesser eines Rades: das Extra <c>radius</c> des Modells (aus <c>karren.py</c>), sonst der Wert der Karrenart.</summary>
    private static float RadHalbmesser(Node3D rad, float standard) =>
        rad.HasMeta("extras") && rad.GetMeta("extras").AsGodotDictionary() is { } extras && extras.ContainsKey("radius") ? (float)extras["radius"].AsDouble() : standard;

    /// <summary>
    /// Die Räder drehen sich nach der gefahrenen Strecke: Winkel = Weg ÷ Halbmesser um die lokale X-Achse (vorwärts ist +Z, die Oberseite läuft nach vorn). Nur wenn
    /// der Karren im Bild ist und fährt; das Rad bleibt sonst, wie es ist.
    /// </summary>
    private void KarrenRaederDrehen(KarrenAnsicht karren, float geschwindigkeit, double delta)
    {
        if (karren.Raeder.Length == 0) return;
        var sichtbar = KarrenImBild(karren.Wurzel);
        var vorwaerts = karren.Wurzel.GlobalBasis * Vector3.Back; // Fahrtrichtung des Modells (+Z)
        var vorwaertsVorn = karren.Vorderwagen is { } vw ? vw.GlobalBasis * Vector3.Back : vorwaerts; // Vorderräder des Drehschemels fahren in Richtung des Vorderwagens
        var pause = _simulation?.Takt.IstPausiert == true;
        var tempo = (float)(_simulation?.Takt.Tempo ?? 1);
        foreach (var rad in karren.Raeder)
        {
            // Jedes Rad dreht nach seinem eigenen Weg (Ortsänderung längs der Fahrtrichtung): innen langsamer als außen, bei der Wende gegenläufig
            var ort = rad.Knoten.GlobalPosition;
            var meter = rad.LetzteGueltig ? (ort - rad.Letzte).Dot(rad.AmVorderwagen ? vorwaertsVorn : vorwaerts) : 0f;
            (rad.Letzte, rad.LetzteGueltig) = (ort, true);
            if (pause || Karrenblende.RadSprung(meter, (float)delta, tempo)) continue; // Sprünge (Abgleich, Wende der Zeit) drehen nicht mit
            rad.Winkel = Mathf.PosMod(rad.Winkel + meter / rad.Radius, Mathf.Tau);
            if (sichtbar) rad.Knoten.Transform = rad.Ruhe.RotatedLocal(Vector3.Right, rad.Winkel);
        }
    }

    /// <summary>Schneller als so viele Meter je Sekunde gehen Tiere und Zieher im Bild nicht.</summary>
    private const float KarrenMaxTempo = Karrenblende.MaxTempo;

    /// <summary>Ein Hash, der bei jedem Programmstart gleich ist (<c>string.GetHashCode</c> ist es nicht).</summary>
    private static uint StabilerHash(string text)
    {
        var h = 2166136261u;
        foreach (var c in text) h = (h ^ c) * 16777619u;
        return h;
    }

    /// <summary>
    /// Wie weit (Chebyshev-Abstand von der Platzmitte, Meter) die Karren am Markt halten: Das Pflaster reicht bis 12 m, die Tiere stehen am Rand
    /// (<see cref="Reichsgilde.Core.Bauen.Karrenweg.HaltVorPflaster"/> davor, wie im Kern). Nur noch für den Weg aus dem Gassennetz (alte Daten).
    /// </summary>
    private static float KarrenHaltAmMarkt(MarktplatzAnsicht platz) => platz.Halb + (float)Reichsgilde.Core.Bauen.Karrenweg.HaltVorPflaster;

    /// <summary>Ein anderer Wagen des Betriebs für <see cref="Karrenblende.Fahren"/>; null, wenn er nicht auf diesem Weg fährt (Sonderfahrt, anderes Ziel).</summary>
    private Nachbar? KarrenNachbar(Karren k, BetriebsAnsicht ansicht, Vector3[] weg, float laenge, bool neu, double jetztGenau, bool mitLinie)
    {
        var gewohnt = _wirtschaft is not { } w || !KarrenIstSonder(k, w);
        var (kernHin, kernHeim) = (gewohnt && k.Zustand == KarrenZustand.ZumMarkt, gewohnt && Karrenblende.KernHeim(k.Zustand, k.WartetAmTor(_simulation!.Zeit)));
        if (!_karren.TryGetValue(k, out var a) || a.WegRef is null && !a.Sonder)
        {
            // Noch nie gezeigt: nur beim ersten Setzen wichtig (sie stehen im Kern oft an derselben Stelle, Karrenblende.Aufstellen)
            if (!neu || !gewohnt || !ReferenceEquals(KarrenWeg(ansicht, ZumHafen(k, ansicht)), weg)) return null;
            var (hin, zurueck) = ZugProfileVon(ansicht.Betrieb, k, ansicht, ZumHafen(k, ansicht));
            var fahrzeit = _wirtschaft?.Fahrzeit(k, zumMarkt: k.Zustand != KarrenZustand.ZumBetrieb) ?? 1; // seine eigene, nicht die des Wagens, der fragt
            return new(k.Typ, Karrenphase.Hof, 0f, 0f, default, null, kernHin, kernHeim, (float)KernAnteil(k, hin, zurueck, fahrzeit, jetztGenau) * laenge, false);
        }
        var tempo = Math.Max(a.Tempo, 1f);
        if (!ReferenceEquals(a.WegRef, weg)) // anderes Ziel oder Sonderfahrt: zählt nur an der Hofausfahrt mit, nach dem Abstand vom Anker
            return a.Deckkraft > 0f ? new(k.Typ, a.Fahrt.Phase, KarrenOrt(a).DistanceTo(new(weg[0].X, weg[0].Z)), a.Deckkraft, a.Bereich, null, false, false, 0f, true, tempo, true) : null;
        var linie = mitLinie ? KarrenLinie(k.Typ, a) : null;
        return new(k.Typ, a.Fahrt.Phase, a.Meter, a.Deckkraft, a.Bereich, linie, kernHin, kernHeim, 0f, true, tempo);
    }

    /// <summary>Die Mittellinie des Gespanns, wie es gerade steht (<see cref="Karrenblende.Linie"/>); null, solange es verborgen ist.</summary>
    private static System.Numerics.Vector2[]? KarrenLinie(string typ, KarrenAnsicht a) => a.Deckkraft > 0f && a.Lauf is { } l
        ? Karrenblende.Linie(typ, new((float)l.HintenX, (float)l.HintenZ), new((float)l.WagenX, (float)l.WagenZ), new((float)l.VorneX, (float)l.VorneZ),
            new((float)l.ZugX, (float)l.ZugZ), new((float)l.DeichselX, (float)l.DeichselZ), (float)l.Deichsel)
        : null;

    /// <summary>Der vordere Drehpunkt des Wagens im Grundriss.</summary>
    private static Vector2 KarrenOrt(KarrenAnsicht a) => a.Lauf is { } l ? new((float)l.VorneX, (float)l.VorneZ) : new(a.Wurzel.Position.X, a.Wurzel.Position.Z);

    // Die Nachbarn eines Wagens für Karrenblende.Fahren, je Wagen neu gefüllt (kein neues Feld je Bild)
    private Nachbar?[] _karrenReihe = Array.Empty<Nachbar?>();

    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<Vector3[], Vector3[]> _karrenWege = new();

    /// <summary>
    /// Der Weg des Karrens zum Markt seines Betriebs. Der Weg des Kerns (<see cref="BetriebsAnsicht.WegVomKern"/>) endet schon am Halt und bleibt, wie er ist.
    /// Der Weg aus dem Gassennetz (alte Daten) reicht bis zur Platzmitte (das Gassennetz kennt den Brunnen als Knoten) und wird auf den Halt am Rand des
    /// Pflasters gekürzt (<see cref="KarrenWegBisPlatzrand"/>); je Weg nur einmal gerechnet.
    /// </summary>
    private Vector3[] KarrenWeg(BetriebsAnsicht ansicht, bool zumHafen = false)
    {
        var roh = KarrenWegRoh(ansicht, zumHafen);
        if (_karrenAusgeholt.TryGetValue(roh, out var geholt)) return geholt;
        WegFehlt(new(ansicht.Betrieb, null, zumHafen && HafenWeg(ansicht) is not null,
            _karrenMarktansichten.Count > 0 && ansicht.Markt is { } platz && _karrenMarktansichten.TryGetValue((ansicht.Betrieb, platz.Gebaeude.Kennung), out var eigene) && eigene == ansicht ? platz.Gebaeude.Kennung : null));
        return roh;
    }

    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<Vector3[], Vector3[]> _karrenAusgeholt = new();

    private readonly List<(string Name, Marktflaeche.Rechteck Flaeche)> _wegUmrisse = new();
    private readonly List<Marktflaeche.Rechteck> _wegSperren = new();

    /// <summary>
    /// Enge Straßenecken (Zugpunktbogen unter etwa 8 m, <see cref="Wegbogen"/>): Das Pferd holt aus, wenn der Streifen frei ist (Mauern, Tore, Häuser aus
    /// <see cref="Begehbarkeit.Sperrflaechen"/>); sonst bleibt der Weg wie er war. Zusammen bis zu 0,5 s Rechnung, darum in kurzen Schritten (null), zuletzt der Weg.
    /// <paramref name="ankunft"/>: Der Weg wird nur zum Hof hin gefahren (Ankunft bei einem anderen Betrieb). Findet sich kein Bogen am Hof, der in beiden Richtungen frei ist, genügt diese.
    /// </summary>
    private IEnumerable<Vector3[]?> KarrenWegAusholen(Vector3[] roh, float spur, Betrieb amHof, bool ankunft = false)
    {
        if (roh.Length < 3 || _begehbar is null) { yield return roh; yield break; }
        var (kleinX, kleinZ, grossX, grossZ) = (roh.Min(p => p.X) - 12, roh.Min(p => p.Z) - 12, roh.Max(p => p.X) + 12, roh.Max(p => p.Z) + 12);
        // Dieselben zwei Listen für jeden Weg (es läuft immer nur eine Rechnung): Tausende Einträge je Weg neu angelegt hielten das Bild für die Speicherbereinigung an
        var (umrisse, sperren) = (_wegUmrisse, _wegSperren);
        umrisse.Clear();
        sperren.Clear();
        foreach (var k in _begehbar.SperrflaechenMitNamen())
            if (k.Flaeche is var r && r.X > kleinX && r.X < grossX && r.Z > kleinZ && r.Z < grossZ) { umrisse.Add(k); sperren.Add(r); }
        var punkte = Array.ConvertAll(roh, p => new System.Numerics.Vector2(p.X, p.Z));
        yield return null;
        System.Numerics.Vector2[]? neu = null;
        var nah = new Wegbogen.Umgebung(sperren);
        foreach (var s in Wegbogen.AusholenSchritte(punkte, KarrenAusholRadius, (q, rad) =>
        {
            foreach (var r in nah.Um(q.X, q.Y, rad)) if (r.Abstand(q.X, q.Y) < rad) return false;
            return true;
        }))
            if ((neu = s) is null) yield return null;
        // Die Ecken gleich am Hof (Anker, Vorplatz, Straße): ein Bogen bis an den Anker, wenn alle Karrenarten ihn frei fahren (KW-16c)
        // Die Klickfläche einer Werkstatt steht bis zu 1 m vor ihrer Wand (der Anker 0,2 bis 1,7 m): um 1 m verkleinert
        static Marktflaeche.Rechteck Innen((string Name, Marktflaeche.Rechteck Flaeche) k) =>
            k.Name.StartsWith("betrieb:", StringComparison.Ordinal) ? k.Flaeche with { HalbU = k.Flaeche.HalbU - WerkstattRand, HalbV = k.Flaeche.HalbV - WerkstattRand } : k.Flaeche;
        var vorHof = neu!;
        yield return null;
        // Enge Gassen: Was der Wagen auf dem bisherigen Weg schon streift (Traufen, Zäune an der Straße), hindert den Bogen nicht; nur Neues zählt
        var fahrt = Wegbogen.HofSperrenFahrt(vorHof, spur);
        yield return null;
        var amHaus = new List<Marktflaeche.Rechteck>();
        for (var i = 0; i < umrisse.Count; i += 600) // in Paketen, sonst dauert dieser Schritt bis 4,5 ms
        {
            amHaus.AddRange(Wegbogen.HofSperren(vorHof, fahrt, umrisse.Skip(i).Take(600).Select(Innen)));
            yield return null;
        }
        // Ein Hof gleich hinter dem Stadttor: Der Wagen steht mit ganzer Länge vor dem Tor, wenn er am Haus verschwindet oder erscheint
        var amTor = amHaus.Concat(umrisse.Where(k => k.Name.StartsWith("Torseite ", StringComparison.Ordinal)).Select(k => k.Flaeche))
            .Concat(umrisse.Where(k => k.Name.StartsWith("betrieb:", StringComparison.Ordinal)).Select(k => k.Flaeche with { HalbU = k.Flaeche.HalbU - WerkstattRand, HalbV = k.Flaeche.HalbV - WerkstattRand })).ToList();
        var tore = Wegbogen.Durchfahrten(umrisse);
        IEnumerable<System.Numerics.Vector2[]?> VorDemTor(System.Numerics.Vector2[] weg) =>
            Wegbogen.VorDemTorSchritte(weg, vorHof, spur, tore, (w, weit, grenze) => Wegbogen.Hoftiefe(w, spur, amTor, weit, ankunft, grenze), _torMerker, ankunft);
        foreach (var s in VorDemTor(vorHof)) if ((neu = s) is null) yield return null;
        // Ohne Tor (oder ohne Platz davor): der Bogen bis an den Anker. Am Tor entfällt er, seine Proben kosten so viel wie die ganze Suche
        if (ReferenceEquals(neu, vorHof))
        {
            yield return null;
            foreach (var s in Wegbogen.HofbogenSchritte(vorHof, w => Wegbogen.HofFrei(w, spur, amHaus))) if ((neu = s) is null) yield return null;
            // Sonst bliebe die scharfe Kehre vor der Werkstatt stehen, und die Pferde drückten den Wagen rückwärts in den Torturm (Neusser Straße, 24.12.2026)
            if (ankunft && ReferenceEquals(neu, vorHof))
                foreach (var s in Wegbogen.HofbogenSchritte(vorHof, w => Wegbogen.AnkunftFrei(w, vorHof, spur, amHaus))) if ((neu = s) is null) yield return null;
            if (!ReferenceEquals(neu, vorHof))
            {
                yield return null;
                foreach (var s in VorDemTor(neu!)) if ((neu = s) is null) yield return null;
            }
        }
        yield return null;
        if (KarrenMessung) KarrenHofMelden(amHof.Name, vorHof, neu!, spur, amHaus);
        if (neu!.Length == punkte.Length && neu.Zip(punkte).All(t => t.First == t.Second)) { yield return roh; yield break; }
        if (roh.All(p => p.Y == roh[0].Y)) { yield return Array.ConvertAll(neu, q => new Vector3(q.X, roh[0].Y, q.Y)); yield break; }
        yield return Array.ConvertAll(neu, q => new Vector3(q.X, roh.MinBy(o => (o.X - q.X) * (o.X - q.X) + (o.Z - q.Y) * (o.Z - q.Y)).Y, q.Y));
    }

    private const float WerkstattRand = 1f;

    private readonly Wegbogen.Tormerker _torMerker = new();

    /// <summary>Ein Weg, der ausgeholt werden soll: der eines Betriebs zum Markt oder Hafen, mit <paramref name="Nach"/> der von einem Betrieb zum anderen, mit <paramref name="Markt"/> der zu diesem Marktplatz statt zum eigenen.</summary>
    private readonly record struct Wegauftrag(Betrieb Von, Betrieb? Nach, bool Hafen, string? Markt = null);

    private readonly List<Wegauftrag> _wegOffen = new();
    private Wegauftrag _wegAuftrag;
    private IEnumerator<Vector3[]?>? _wegArbeit;
    private int _wegStand, _wegFehlt;
    private readonly Dictionary<Wegauftrag, Vector3[]> _karrenPaarwege = new();

    // Der Weg wird gebraucht, ehe er ausgeholt ist (ein eben eröffneter Betrieb): Er kommt als nächster dran
    private void WegFehlt(Wegauftrag auftrag)
    {
        _wegFehlt++;
        if (_begehbar is null || _wegArbeit is not null && _wegAuftrag == auftrag || _wegOffen.Count > 0 && _wegOffen[0] == auftrag) return;
        _wegOffen.Remove(auftrag);
        _wegOffen.Insert(0, auftrag);
    }

    /// <summary>
    /// Holt die Wege aller Betriebe und zwischen den Betrieben eines Hauses aus, ehe ein Wagen sie braucht (24.12.2026): Ein Hof, an dem kein Bogen passt, kostet rund 0,1 s, einer
    /// hinter dem Stadttor 0,5 s; mitten im Spiel wäre das ein Ruck. Beim Laden, sobald die Häuser stehen, in einem Zug; ändert sich später die Stadt, wenige
    /// Millisekunden je Bild. So lange gilt der bisherige Weg, bei einem neuen Betrieb der des Kerns.
    /// </summary>
    private void KarrenwegeVorrechnen()
    {
        if (_begehbar is null || _wirtschaft is null) return;
        var stand = _begehbarStand;
        foreach (var b in _betriebe.Keys) stand = HashCode.Combine(stand, b, b.Konto); // auch ein neuer Besitzer: andere Fahrten zwischen Betrieben
        if (stand != _wegStand)
        {
            _wegStand = stand;
            _wegArbeit = null;
            _torMerker.LeereVergessen();
            _wegOffen.Clear();
            foreach (var (b, markt) in _karrenMarktansichten.Keys.Where(k => !_betriebe.ContainsKey(k.Item1)).ToList()) _karrenMarktansichten.Remove((b, markt));
            foreach (var (b, markt) in _karrenMarktansichten.Keys) _wegOffen.Add(new(b, null, false, markt));
            foreach (var b in _betriebe.Keys)
            {
                _wegOffen.Add(new(b, null, false));
                _wegOffen.Add(new(b, null, true));
                foreach (var n in _betriebe.Keys) if (n != b && n.Konto == b.Konto) _wegOffen.Add(new(b, n, false));
            }
            // Zuerst, wofür es noch gar keinen gibt
            bool Bekannt(Wegauftrag o) => o.Nach is not null ? _karrenPaarwege.ContainsKey(o)
                : o.Hafen ? _betriebe[o.Von].WegZumHafen is { } h && _karrenAusgeholt.TryGetValue(h, out _) : _karrenAusgeholt.TryGetValue(KarrenWegRoh(AnsichtZu(o)!, false), out _);
            var neue = _wegOffen.Where(o => !Bekannt(o)).ToList();
            _wegOffen.RemoveAll(o => !Bekannt(o));
            _wegOffen.InsertRange(0, neue);
        }
        if (_wegArbeit is null && _wegOffen.Count == 0 && _torArbeit is null && _buchungstore?.Offen != true) return;
        var laden = WegeLaden;
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        while ((laden || uhr.Elapsed.TotalMilliseconds < WegMsJeBild) && WegSchritt()) { }
        if (KarrenMessung) GD.Print($"[karren] Wege vorrechnen{(laden ? " (beim Laden)" : "")}: {uhr.Elapsed.TotalMilliseconds:0.0} ms in diesem Bild, noch {_wegOffen.Count} offen, {_torMerker.Suchen} Suchen am Tor, {_wegFehlt} fehlten");
    }

    private BetriebsAnsicht? AnsichtZu(Wegauftrag o) => (o.Markt is { } markt ? _karrenMarktansichten.GetValueOrDefault((o.Von, markt)) : null) ?? _betriebe.GetValueOrDefault(o.Von);

    // Ein kurzer Schritt; falsch, wenn nichts mehr offen ist
    private bool WegSchritt()
    {
        if (TorSchritt()) return true; // zuerst die Torspur des Weges, der eben fertig wurde (Stadtansicht.Tordurchfahrt.cs)
        if (_wegArbeit is null)
        {
            if (_wegOffen.Count == 0) return false;
            _wegAuftrag = _wegOffen[0];
            _wegOffen.RemoveAt(0);
            if (AnsichtZu(_wegAuftrag) is not { } a) return true; // inzwischen verkauft
            if (_wegAuftrag.Hafen && HafenWeg(a) is null) return true;
            _wegArbeit = (_wegAuftrag.Nach is { } n ? KarrenWegZwischen(_wegAuftrag.Von, n) : KarrenWegAusholen(KarrenWegRoh(a, _wegAuftrag.Hafen), KarrenSpurVon(a), _wegAuftrag.Von)).GetEnumerator();
            return true;
        }
        if (!_wegArbeit.MoveNext()) { _wegArbeit = null; return true; }
        if (_wegArbeit.Current is not { } fertig) return true;
        _wegArbeit = null;
        // Derselbe Weg bleibt dasselbe Feld: Fahrten und Zufahrten hängen daran
        if (_wegAuftrag.Nach is not null)
        {
            if (_karrenPaarwege.TryGetValue(_wegAuftrag, out var alt) && alt.AsSpan().SequenceEqual(fertig)) return true;
            _karrenPaarwege[_wegAuftrag] = fertig;
            TorspurVorrechnen(fertig, KarrenSpur);
        }
        else if (AnsichtZu(_wegAuftrag) is { } a)
        {
            var roh = KarrenWegRoh(a, _wegAuftrag.Hafen);
            if (_karrenAusgeholt.TryGetValue(roh, out var alt) && alt.AsSpan().SequenceEqual(fertig)) return true;
            _karrenAusgeholt.AddOrUpdate(roh, fertig);
            TorspurVorrechnen(fertig, KarrenSpurVon(a));
        }
        _karrenSonderwege.Clear(); // was darauf aufbaut, wird neu zusammengesetzt (Fahrten im Bild behalten ihren Weg bis zum Ende)
        return true;
    }

    private static bool WegeLaden => Hauptszene.AufbauLaeuft || Ladebildschirm.Aktuell is not null;

    /// <summary>So viel Rechenzeit (Millisekunden) je Bild bekommen die Wege im laufenden Spiel.</summary>
    private const double WegMsJeBild = 1;

    /// <summary>Die Rechtsspur eines Betriebs: 0,9 m in der Stadt, im Umland keine (dort eine Spur für beide Richtungen).</summary>
    private static float KarrenSpurVon(BetriebsAnsicht ansicht) => ansicht.KarrenReihe is null ? KarrenSpur : 0f;

    /// <summary>Mit <c>--karrenmessung=1</c>: je Hof, wo die Fahrten vorher und nachher beginnen und enden und wie weit der Bogen vom alten Weg abweicht.</summary>
    private void KarrenHofMelden(string name, System.Numerics.Vector2[] alt, System.Numerics.Vector2[] neu, float spur, List<Marktflaeche.Rechteck> sperren)
    {
        static float Lang(System.Numerics.Vector2[] w) { var l = 0f; for (var i = 1; i < w.Length; i++) l += System.Numerics.Vector2.Distance(w[i - 1], w[i]); return l; }
        static string Stand(System.Numerics.Vector2[] w, string typ, bool hin)
        {
            var laenge = Lang(w);
            var hof = hin ? Karrenblende.HofHin(typ) : Karrenblende.HofHeim(typ);
            var (von, bis) = Karrenblende.Bereich(w, laenge, typ, hin, Karrenblende.Halt(typ, laenge), (float)Wegbogen.Gespann(typ).Deichsel);
            return bis <= von + 0.01f ? "verborgen" : (von - hof).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
        }
        var weit = 0f;
        foreach (var q in neu)
        {
            var nah = float.MaxValue;
            for (var i = 1; i < alt.Length; i++)
            {
                var d = alt[i] - alt[i - 1];
                var t = d.LengthSquared() < 1e-8f ? 0f : Math.Clamp(System.Numerics.Vector2.Dot(q - alt[i - 1], d) / d.LengthSquared(), 0f, 1f);
                nah = Math.Min(nah, System.Numerics.Vector2.Distance(q, alt[i - 1] + d * t));
            }
            weit = Math.Max(weit, nah);
        }
        if (ReferenceEquals(alt, neu) && Wegbogen.Hofbogen(alt, _ => true) is var bogen)
            foreach (var r in sperren)
                if (!Wegbogen.HofFrei(bogen, spur, [r]))
                    GD.Print($"[karren] Hof im Weg: {name}; {_begehbar!.Naechstes(r.X, r.Z).Name} bei {r.X:0.0}/{r.Z:0.0}, halbe Maße {r.HalbU:0.0} x {r.HalbV:0.0}");
        foreach (var typ in Karrenblende.Typen)
            GD.Print($"[karren] Hof: {name}; {typ}; hin {Stand(alt, typ, true)} -> {Stand(neu, typ, true)}; heim {Stand(alt, typ, false)} -> {Stand(neu, typ, false)}; " +
                     $"Weg {Lang(alt):0.0} -> {Lang(neu):0.0} m, Abweichung {weit:0.0} m, alter Weg frei {Wegbogen.HofFrei(alt, spur, sperren)}, neuer frei {Wegbogen.HofFrei(neu, spur, sperren)}, Hof {string.Join(" ", alt.Take(40).Select(q => $"{q.X:0.0}/{q.Y:0.0}"))}");
    }

    /// <summary>Zugpunkthalbmesser, ab dem Pferdekarren ohne Querdrift abbiegen (Deichsel 4,3 m bei 30 Grad Knick, Wegbogen.KleinsterHalbmesser).</summary>
    private const float KarrenAusholRadius = 9f;

    private Vector3[] KarrenWegRoh(BetriebsAnsicht ansicht, bool zumHafen)
    {
        // Datenversion 73: ein Karren auf dem Weg zum Hafen fährt den Weg des Kerns dorthin (endet am Halt vor dem Hafen)
        if (zumHafen && HafenWeg(ansicht) is { } hafen) return hafen;
        if (ansicht.WegVomKern || ansicht.Markt is not { } platz) return ansicht.WegZumMarkt;
        if (!_karrenWege.TryGetValue(ansicht.WegZumMarkt, out var weg))
            _karrenWege.Add(ansicht.WegZumMarkt, weg = KarrenWegBisPlatzrand(ansicht.WegZumMarkt, platz, KarrenHaltAmMarkt(platz)));
        return weg;
    }

    /// <summary>Der Weg des Kerns zum Hafen (<see cref="Stadtwirtschaft.KarrenverlaufZumHafen"/>), je Betrieb einmal geholt; null ohne Weg dorthin.</summary>
    private Vector3[]? HafenWeg(BetriebsAnsicht ansicht) =>
        ansicht.WegZumHafen ??= _wirtschaft?.KarrenverlaufZumHafen(ansicht.Betrieb) is { Count: >= 2 } punkte
            ? punkte.Select(p => new Vector3((float)p.X, 0, (float)p.Z)).ToArray() : null;

    /// <summary>Fährt (bzw. fuhr zuletzt) dieser Karren zum Hafen, und gibt es den Weg dorthin? (Datenversion 73, <see cref="Karren.ZielHafen"/>)</summary>
    private bool ZumHafen(Karren karren, BetriebsAnsicht ansicht) => karren.ZielHafen && HafenWeg(ansicht) is not null;

    /// <summary>
    /// Der Weg endet in der Platzmitte (im Brunnen): Karren halten und wenden dort, wo ihre Zufahrtsgasse auf den Platz trifft. Schneidet den Weg
    /// an dem Punkt ab, an dem er das Quadrat mit der halben Seite <paramref name="halb"/> um die Mitte des Platzes <paramref name="platz"/> betritt. Beginnt der
    /// Weg schon darin (ein Betrieb am Markt) oder berührt er den Platz nicht, bleibt er, wie er ist.
    /// </summary>
    private static Vector3[] KarrenWegBisPlatzrand(Vector3[] weg, MarktplatzAnsicht platz, float halb)
    {
        float Rand(Vector3 p) // in Koordinaten des Platzes (er darf gedreht sein)
        {
            var lokal = platz.Lokal(p);
            return Math.Max(Math.Abs(lokal.X), Math.Abs(lokal.Z));
        }
        if (weg.Length < 2 || Rand(weg[0]) < halb) return weg;
        var gekuerzt = new List<Vector3> { weg[0] };
        for (var i = 0; i + 1 < weg.Length; i++)
        {
            var (a, b) = (weg[i], weg[i + 1]);
            if (Rand(b) >= halb) { gekuerzt.Add(b); continue; }
            float klein = 0, gross = 1; // zwischen a (außen) und b (innen): wo wird der Rand erreicht?
            for (var n = 0; n < 24; n++)
            {
                var mitte = (klein + gross) / 2;
                if (Rand(a.Lerp(b, mitte)) >= halb) klein = mitte; else gross = mitte;
            }
            gekuerzt.Add(a.Lerp(b, klein));
            return gekuerzt.ToArray();
        }
        return weg;
    }

    /// <summary>Liegt der Karren (samt Tieren) im sichtbaren Ausschnitt der Kamera? Nur dann lohnt sich seine Animation.</summary>
    private bool KarrenImBild(Node3D wurzel) => KarrenImBild(wurzel.GlobalPosition);

    /// <summary>Liegt ein Punkt der Karrenstraße (Weltkoordinaten) im sichtbaren Ausschnitt, mit dem Rand der <see cref="KarrenRandMeter"/>?</summary>
    private bool KarrenImBild(Vector3 ort)
    {
        if (_raum is not null) return false; // Raumansicht: die Stadt ist verdeckt
        var flaeche = GetViewport().GetVisibleRect().Size;
        var rand = KarrenRandMeter * flaeche.Y / _kamera.Size;
        var mitte = ort + new Vector3(0, 1, 0);
        if (_kamera.IsPositionBehind(mitte)) return false;
        var punkt = _kamera.UnprojectPosition(mitte);
        return punkt.X > -rand && punkt.Y > -rand && punkt.X < flaeche.X + rand && punkt.Y < flaeche.Y + rand;
    }

    /// <summary>
    /// Einmal je Bild und Karren: Räder drehen, Stützbeine des Handkarrens im Stand zeigen, Zugtiere und Fuhrmann bewegen. Nachtregel nach dem
    /// <b>Zustand</b> des Karrens, nicht nach der Uhr: am Betrieb oder am geschlossenen Tor steht der Karren ohne Fuhrmann (<see cref="Karren.Faehrt"/>), das Zugtier
    /// steht angebunden (Clip „Stehen“); sobald er fährt, ist der Fuhrmann wieder da.
    /// </summary>
    private void KarrenAnimieren(Karren karren, KarrenAnsicht ansicht, float geschwindigkeit, double delta)
    {
        var faehrt = karren.Faehrt(_simulation!.Zeit);
        var rollt = geschwindigkeit > 0.05f; // KW-14: auch wenn der Kern schon angekommen ist, fährt das Bild zu Ende
        KarrenRaederDrehen(ansicht, rollt ? ansicht.Rueckwaerts ? -geschwindigkeit : geschwindigkeit : 0f, delta);
        if (ansicht.Stuetze is { } stuetze && ansicht.StuetzeSichtbar != !rollt)
        {
            ansicht.StuetzeSichtbar = !rollt; // der Handkarren steht auf seinen Stützbeinen, solange er nicht rollt
            stuetze.Visible = !rollt;
        }
        var beladen = ansicht.GezeigteLadung > 0; // wie im Bild: nach einem Raub (Raubbild) und bis zum Ende der Blende noch beladen
        var imBild = _raum is null && KarrenImBild(ansicht.Wurzel);
        ZugtiereBewegen(ansicht, rollt, beladen, geschwindigkeit, delta, imBild);
        KarrenFuhrmannBewegen(ansicht, faehrt || ansicht.Deckkraft > 0f, rollt, geschwindigkeit, delta);
        GeleitBewegen(karren, ansicht, imBild, beladen, faehrt, rollt, delta);
    }

    private void KarrenBewegen(Karren karren, int nummer, BetriebsAnsicht ansicht, double jetztGenau, double delta, bool spieler)
    {
        var neu = false;
        if (!_karren.TryGetValue(karren, out var gezeigt))
        {
            neu = true;
            gezeigt = KarrenErzeugen(karren, ansicht.Farbe, nummer);
            gezeigt.Wurzel.Position = ansicht.Hof;
            _karren[karren] = gezeigt;
        }
        // Gebuchte Fahrten am Platz mit Ringfahrbahn folgen genau der Bahn des Kerns (Stadtansicht.Karrenbahn.cs)
        if (KarrenGebuchtBewegen(karren, ansicht, gezeigt, jetztGenau, delta, neu)) return;
        // Die Fahrzeit des Kerns hängt an Weglänge und Karrenart, Hin- und Rückfahrt am Hang verschieden lang (Stadtwirtschaft.Fahrzeit)
        var tk = Ladezeit.Uhr();
        var fahrzeit = _wirtschaft!.Fahrzeit(karren, zumMarkt: karren.Zustand != KarrenZustand.ZumBetrieb);
        Ladezeit.Dazu("Karren: Fahrzeit (Kern)", tk);
        ansicht = MarktansichtVon(karren, ansicht);
        var knoten = gezeigt.Wurzel;
        // Selbst gefahren: am anderen Betrieb stehen oder von/zu einem anderen Betrieb fahren (Stadtansicht.Karrenfahrt.cs); sonst die gewohnte Fahrt Heimat <-> Markt.
        // Beide mit derselben Blende; jede Fahrt, die noch im Bild ist, fährt erst zu Ende.
        var wagenImBild = KarrenImBild(knoten.GlobalPosition);
        // Wer am Markt parkt und zu sehen ist, parkt erst aus (MarktSonderUebergeben)
        if ((gezeigt.Sonder || neu || gezeigt.Deckkraft <= 0f && gezeigt.Parken is null || !wagenImBild) && KarrenSonderBewegen(karren, ansicht, nummer, gezeigt, jetztGenau, delta, neu, wagenImBild))
        {
            gezeigt.VomKern = false;
            MarktbildMelden(karren, gezeigt);
            return;
        }
        if (gezeigt.Deckkraft <= 0f) gezeigt.SonderAb = false;
        var ausSonder = gezeigt.Sonder; // gerade aus der Sonderfahrt zurück auf den gewohnten Weg
        gezeigt.Sonder = false;

        // Zum Marktplatz oder – Datenversion 73 – zum Hafen: der Weg, den der Kern dieser Fahrt gibt; er endet am Halt vor dem Pflaster bzw. vor dem Hafen
        // Hat der Kern ein neues Ziel (oder die Straße ist umgebaut), während das Bild noch die alte Fahrt zeigt, behält sie ihren Weg, bis der Wagen am Hof ausgeblendet ist (KW-16c)
        var zumHafenKern = ZumHafen(karren, ansicht);
        var wegKern = KarrenWeg(ansicht, zumHafenKern);
        var (zumHafen, weg) = (zumHafenKern, wegKern);
        if (!neu && !ausSonder && gezeigt.WegRef is { } alterWeg && !ReferenceEquals(alterWeg, wegKern)
            // nur noch nicht ausgerundet: beim Laden oder verborgen wechselt er gleich, unterwegs spränge er
            && !((WegeLaden || gezeigt.Deckkraft <= 0f) && _karrenAusgeholt.TryGetValue(alterWeg, out var gerundet) && ReferenceEquals(gerundet, wegKern))
            && Karrenblende.AlterWegBleibt(gezeigt.Fahrt.Phase, wagenImBild, !wagenImBild && KarrenKernortImBild(karren, ansicht, wegKern, zumHafenKern, fahrzeit, jetztGenau)))
            (zumHafen, weg) = (gezeigt.WegZumHafen, alterWeg);
        var alteFahrt = !ReferenceEquals(weg, wegKern);
        if (KarrenMessung && !_karrenHoefeGemeldet && _begehbar is not null)
        {
            _karrenHoefeGemeldet = true;
            foreach (var a in _betriebe.Values.ToList()) KarrenWeg(a); // alle Höfe melden, auch die ohne Karren
        }
        if (KarrenKlangTest) gezeigt.KlangProbeWeg = weg; // nur mit --karrenklangtest=1 (Stadtansicht.KarrenKlang.cs)
        var laenge = WegLaenge(weg);
        // Mehrere Karren eines Betriebs fahren hintereinander (Folgeregel) und nacheinander bis an denselben Halt: jeder mit dem Kopf am Ende des Weges (KW-16)
        var haltM = Karrenblende.Halt(karren.Typ, laenge);
        // Der Karren fährt im Tempo seiner Art (Nutzer, 31.10.2026: Hand 1,0, Pferdekarren 0,8, Großer Pferdekarren 1,3 m/s bei Tempo 1) – nie gestreckt: Der Kern
        // rechnet seine Fahrzeit seit Datenversion 65 nach Weglänge mit demselben Tempo und auf demselben Weg. Wer früher da ist, wartet am Markt, bis der Kern
        // verkauft; wer später kommt, kehrt dort gleich um (Karrenzug). Wo keiner hinsieht, gilt der Kern (Abgleichen).
        var tp = Ladezeit.Uhr();
        var (hin, zurueck) = ZugProfileVon(ansicht.Betrieb, karren, ansicht, zumHafen);
        Ladezeit.Dazu("Karren: Fahrprofile", tp);
        var zug = gezeigt.Zug;
        if (gezeigt.ZugProfile is { } alt && !ReferenceEquals(alt.Hin, hin)) zug.Umstellen(alt.Hin, alt.Zurueck, hin, zurueck); // der Belag hat sich geändert
        gezeigt.ZugProfile = (hin, zurueck);
        if (ausSonder)
        {
            // Der Wagen steht verborgen dort, wo ihn die Sonderfahrt ließ; schickt der Kern ihn schon weiter, beginnt die Fahrt im Bild ganz gewöhnlich mit dem Einblenden
            var amMarkt = karren.Zustand is KarrenZustand.AmMarkt or KarrenZustand.ZumBetrieb;
            zug.Abgleichen(amMarkt ? KarrenZustand.AmMarkt : KarrenZustand.AmBetrieb, amMarkt ? 1 : 0, hin, zurueck);
            gezeigt.Fahrt = new(amMarkt ? Karrenphase.Halt : Karrenphase.Hof, zug.Fahrt, amMarkt ? haltM : 0f, 0f);
            gezeigt.WegRef = null;
        }
        var kernAnteil = KernAnteil(karren, hin, zurueck, fahrzeit, jetztGenau);
        var sim = _simulation!;
        var deichsel = gezeigt.Lauf is { } eigen ? (float)eigen.Deichsel : 0f;
        var spur = gezeigt.Spur = KarrenSpurVon(ansicht);
        // Am Marktrand gibt es Stellplätze (Stadtansicht.Marktparken.cs): Die Straße endet am Abzweig, dort biegt der Wagen in seinen Platz ab
        var anfahrt = gezeigt.Lauf is null ? null : MarktanfahrtVon(weg, karren.Typ, spur);
        var zufahrt = anfahrt?.Zufahrt;
        // Klappbrücke (Kern: Karren.WartetAnBruecke): Wartet der Karren an der offenen Brücke, hält er mit der Spitze an der Schranke; die Zeit seines Zuges steht, bis die Brücke zugeht –
        // so kommt er um die Wartezeit später an, wie es der Kern in Ankunft rechnet (Stadtansicht.Klappbruecke.cs)
        var halt = !neu && karren.WartetAnBruecke(sim.Zeit) ? KlappbrueckeHaltMeter(weg, zug.ZumMarkt, karren.Typ) : null;
        var steht = halt is { } h && zug.Etappe is Etappe.Hin or Etappe.Zurueck && (zug.ZumMarkt ? zug.Weg(hin, zurueck) * laenge >= h - 0.05f : zug.Weg(hin, zurueck) * laenge <= h + 0.05f);
        KlappbrueckeWartenMelden(karren, steht, halt);
        // Nachts aufgeschobene Fahrt ins Umland: Der Kern hält den Karren bis zur Toröffnung in der Stadt, das Bild auch (sonst liefe er ohne Fahrt voraus)
        var torWartet = karren.Zustand == KarrenZustand.ZumBetrieb && karren.WartetAmTor(sim.Zeit);
        var imBild = wagenImBild;
        var abgeglichen = neu;
        if (neu) zug.Abgleichen(karren.Zustand, kernAnteil, hin, zurueck, torWartet);
        else
        {
            zug.Weiter(sim.Takt.IstPausiert || steht ? 0 : delta * sim.Takt.TicksProSekunde, karren.Zustand, hin, zurueck, torWartet);
            // Sieht keiner hin (der Karren und der Ort, an dem der Kern ihn hätte, liegen außerhalb des Bildes), gilt der Kern
            if (gezeigt.VomKern || !imBild && !alteFahrt && !KarrenImBild(ToGlobal(AufFuss(PunktAufWeg(weg, Math.Min((float)kernAnteil, haltM / Math.Max(laenge, 0.01f))))))
                && !(anfahrt is not null && (1 - kernAnteil) * laenge < MarktNah && MarktrandImBild(anfahrt, laenge, deichsel)))
            {
                zug.Abgleichen(karren.Zustand, kernAnteil, hin, zurueck, torWartet);
                (abgeglichen, gezeigt.VomKern) = (true, false);
            }
        }
        var tempo = sim.Takt.IstPausiert || steht ? 0f : (float)(zug.MeterJeMinute(hin, zurueck) * sim.Takt.TicksProSekunde);
        if (tempo > 0.01f) (gezeigt.Tempo, gezeigt.TempoTakt) = (tempo, sim.Takt.TicksProSekunde);
        else if (!sim.Takt.IstPausiert) (gezeigt.Tempo, gezeigt.TempoTakt) = (Karrenblende.TempoNach(gezeigt.Tempo, gezeigt.TempoTakt, sim.Takt.TicksProSekunde), sim.Takt.TicksProSekunde);

        // KW-14, KW-16 (Nutzer, 22.12.2026): Der Wagen fährt nur vorwärts, blendet am Start ein und am Ziel (Halt bzw. Hof) aus, einer nach dem anderen. Wer wann
        // wohin fährt, entscheidet Karrenblende.Fahren – dieselbe Funktion prüfen die Tests (KarrenblendeReihenfolgeTests, KarrenFahrtTests).
        var zugMeter = zug.Etappe == Etappe.Hof ? 0f : (float)zug.Weg(hin, zurueck) * laenge;
        if (halt is { } schranke && zug.Etappe != Etappe.Hof) zugMeter = zug.ZumMarkt ? Math.Min(zugMeter, schranke) : Math.Max(zugMeter, schranke);
        var wagen = ansicht.Betrieb.Karren.Count;
        if (_karrenReihe.Length != wagen + _karrenAbschied.Count) _karrenReihe = new Nachbar?[wagen + _karrenAbschied.Count];
        var reihe = _karrenReihe;
        // Verkaufte Wagen, die noch zu Ende fahren, zählen dahinter mit: Durch sie fährt keiner hindurch; auf einem anderen Weg sperren sie nur den Start am Hof (Fremd)
        for (var i = 0; i < _karrenAbschied.Count; i++)
        {
            var (verkauft, a) = _karrenAbschied[i];
            reihe[wagen + i] = !a.Sonder && ReferenceEquals(a.WegRef, weg)
                ? new Nachbar(verkauft.Typ, a.Fahrt.Phase, a.Meter, a.Deckkraft, a.Bereich, abgeglichen ? null : KarrenLinie(verkauft.Typ, a),
                    a.Fahrt.Phase == Karrenphase.Hin, a.Fahrt.Phase == Karrenphase.Heim, 0f, true, Math.Max(a.Tempo, 1f))
                : a.Deckkraft > 0f && weg.Length > 0
                    ? new Nachbar(verkauft.Typ, a.Fahrt.Phase, KarrenOrt(a).DistanceTo(new(weg[0].X, weg[0].Z)), a.Deckkraft, a.Bereich, null, false, false, 0f, true, Math.Max(a.Tempo, 1f), true)
                    : null;
        }
        for (var i = 0; i < wagen; i++)
            reihe[i] = i == nummer ? null : KarrenNachbar(ansicht.Betrieb.Karren[i], ansicht, weg, laenge, neu, jetztGenau, !abgeglichen);
        var schrittM = sim.Takt.IstPausiert ? 0f : (float)delta * Math.Max(gezeigt.Tempo, 1f);
        var schrankeM = KlappbrueckeOffenheit > 0f && gezeigt.Deckkraft > 0f ? KlappbrueckeHaltGemerkt(weg, gezeigt.ZumMarkt, karren.Typ) : null;
        if (zufahrt is not null && gezeigt.Parken is null && !abgeglichen && gezeigt.Fahrt.Phase is Karrenphase.Hof or Karrenphase.Hin
            && MarktGrenze(karren, anfahrt!, weg, gezeigt.Meter, gezeigt.Fahrt.Phase == Karrenphase.Hin && gezeigt.Deckkraft > 0f, laenge, deichsel) is var grenzeM
            && !(schrankeM < grenzeM && gezeigt.Meter <= schrankeM)) schrankeM = grenzeM;
        var bereichHeim = KarrenBereich(weg, laenge, karren.Typ, false, haltM, deichsel);
        if (gezeigt.SonderAb && zufahrt is not null) bereichHeim.Von = Math.Max(bereichHeim.Von, laenge - zufahrt.HeimVor + deichsel - MarktAusrollen);
        var bereichHin = KarrenBereich(weg, laenge, karren.Typ, true, haltM, deichsel);
        // Wagen anderer Betriebe auf derselben Straße und Gegenverkehr auf dem Marktplatz (Stadtansicht.Karrenkolonne.cs)
        float? kolonne = null;
        var richtung = abgeglichen ? Karrenblende.PhaseVon(zug.Etappe) : gezeigt.Fahrt.Phase switch
        {
            Karrenphase.Hof when zug.Fahrt > gezeigt.Fahrt.Fahrt => Karrenphase.Hin,
            Karrenphase.Halt when zug.Fahrt > gezeigt.Fahrt.Fahrt || zug.Etappe is Etappe.Zurueck or Etappe.Hof => Karrenphase.Heim,
            var p => p,
        };
        if (gezeigt.Parken is null && richtung is Karrenphase.Hin or Karrenphase.Heim)
        {
            var hinwaerts = richtung == Karrenphase.Hin;
            var wo = gezeigt.Fahrt.Phase == richtung ? gezeigt.Meter : hinwaerts ? 0f : haltM;
            kolonne = KolonnenGrenze(karren, gezeigt, weg, laenge, spur, hinwaerts, wo, Math.Min(zugMeter, haltM), hinwaerts ? bereichHin : bereichHeim, schrittM,
                false, abgeglichen, !hinwaerts || zumHafen, sim.Takt.IstPausiert ? 0f : (float)delta);
        }
        var fahrbild = new Fahrbild(KarrenWeg2D(weg), laenge, spur, deichsel, bereichHin,
            bereichHeim, schrittM, Math.Max(gezeigt.Tempo, 1f), (float)delta, sim.Takt.IstPausiert,
            schrankeM, kolonne);
        var vorher = gezeigt.Fahrt;
        var geparkt = zufahrt is not null && Marktparkplaetze.HatPlatz(karren.Typ) && KarrenParken(karren, gezeigt, zug, zufahrt, gezeigt.Lauf!, laenge, haltM, abgeglichen, jetztGenau, delta);
        if (zufahrt is null) gezeigt.Parken = null;
        if (geparkt)
        {
            if (!gezeigt.Sonder) (gezeigt.AufWeg, gezeigt.WegRef, gezeigt.WegZumHafen) = (true, weg, zumHafen); // sonst ist er gerade auf eine Sonderfahrt gegangen
            KarrenDeckkraftSetzen(gezeigt);
        }
        else
        {
            // Ein anderer Weg: Der Wagen war am Hof verborgen (oder keiner sah hin), das Gespann wird neu aufgestellt
            var wegNeu = !ReferenceEquals(gezeigt.WegRef, weg);
            var schritt = KarrenUmkehren(karren, gezeigt, zug, anfahrt, fahrbild, deichsel, abgeglichen, jetztGenau) ?? Karrenblende.Fahren(vorher, zug, zugMeter, karren.Typ, nummer, reihe, fahrbild, neu, abgeglichen, imBild,
                m => KarrenImBild(ToGlobal(AufFuss(PunktAufWeg(weg, Math.Clamp(m / Math.Max(laenge, 0.01f), 0f, 1f))))));
            var bereich = schritt.Bereich;
            gezeigt.Fahrt = schritt.Fahrt;
            gezeigt.Bereich = bereich;
            if (zufahrt is not null) KarrenEinreihen(karren, gezeigt, zug, zufahrt, weg, laenge, deichsel, abgeglichen);
            gezeigt.AufWeg = zug.Etappe != Etappe.Hof || gezeigt.Deckkraft > 0f;
            gezeigt.WegRef = weg;
            gezeigt.WegZumHafen = zumHafen;
            KarrenDeckkraftSetzen(gezeigt);

            // Gezeigt wird die Stelle im Bereich zwischen Hof und Halt (am Hof das Heck am Anker, heim der Kopf am Anker); Zugpunkt und Kurs wie in der Fahrprobe (Karrenblende.Zugpunkt)
            var zeigen = Math.Clamp(gezeigt.Meter, bereich.Von, Math.Max(bereich.Von, bereich.Bis));
            var gefahren = zeigen - Math.Clamp(vorher.Meter, bereich.Von, Math.Max(bereich.Von, bereich.Bis));
            gezeigt.Geschwindigkeit = gezeigt.Deckkraft > 0f && schritt.Soll && delta > 0 && !sim.Takt.IstPausiert && !schritt.Anfang && !wegNeu
                ? Math.Min(Math.Abs(gefahren) / (float)delta, KarrenMaxTempo) : 0f;
            if (weg.Length > 1)
            {
                KarrenPoseSetzen(gezeigt, KarrenBahn(weg, laenge, karren.Typ, gezeigt.ZumMarkt, deichsel, spur, anfahrt, null), zeigen - gefahren, zeigen, schritt.Anfang || wegNeu, imBild, delta);
                if (gezeigt.ZumMarkt && (schritt.Anfang || wegNeu || !imBild)) KarrenHinstellen(gezeigt, anfahrt, zeigen);
            }
        }
        MarktbildMelden(karren, gezeigt);
        if (zufahrt is not null && !abgeglichen && !gezeigt.Sonder)
            KarrenEinparken(karren, gezeigt, zufahrt, laenge, deichsel, zug.Fahrt > gezeigt.Fahrt.Fahrt || zug.FahrtOffen || zug.Etappe is Etappe.Zurueck or Etappe.Hof);
        if (ParkMessung && zufahrt is not null) KarrenParkMelden(gezeigt, jetztGenau);
        var amHalt = zug.Etappe == Etappe.Hin && gezeigt.Meter >= haltM - 0.01f;
        KarrenMessen(gezeigt, karren, ansicht, zug.Etappe, amHalt, jetztGenau, gezeigt.Meter, knoten.Position, neu);
        // Überfallbild (Raubbild.cs): stadtauswärts geraubte Ladung bleibt bis zur Überfallstelle draußen im Umland zu sehen
        // Hängt das Bild dem Kern nach (er hat schon ab- oder umgeladen), zeigt der Wagen die Ladung seiner Fahrt (Karrenblende.Ladung)
        // Wer am Markt verweilt, hat schon verkauft und ist im Kern nicht mehr auf der Hinfahrt, auch wenn sein Zustand noch „zum Markt“ heißt
        var kernSorten = gezeigt.Fuhre.Zeigen(gezeigt.Fahrt, Karrenladung.KernFahrt(zug), Karrenladung.KernHin(karren.Zustand, karren.VerweiltBis),
            karren.Zustand == KarrenZustand.ZumBetrieb, Math.Min(karren.Ladung.Count(l => l.Value > 0), gezeigt.Ladung.Length), neu ? 0f : vorher.Deckkraft, gezeigt.GezeigteLadung, neu || ausSonder);
        // Ab Datenversion 110 würfelt der Kern selbst erst an der Überfallstelle (logistik.ueberfall.draussen): dann zeigt das Bild einfach den Kern.
        // Das Festhalten gilt nur noch für ältere Spielstände, in denen der Wurf bei der Abfahrt fällt.
        var stadtauswaerts = karren.Zustand == KarrenZustand.ZumBetrieb && !ansicht.Betrieb.InDerStadt && _wirtschaft?.Daten.Logistik.Ueberfall.Draussen != true;
        var vorDerStelle = stadtauswaerts && UeberfallStelle(weg) is { } stelle && gezeigt.Meter > stelle;
        var raub = gezeigt.RaubGehalten == 0 && gezeigt.GezeigteLadung > 0 && kernSorten == 0 && vorDerStelle && RaubGemeldet(karren);
        var (zeigenLadung, halten) = Raubbild.Schritt(gezeigt.RaubGehalten, gezeigt.GezeigteLadung, kernSorten, raub, stadtauswaerts, vorDerStelle, neu);
        gezeigt.RaubGehalten = halten;
        KarrenLadungZeigen(zeigenLadung, gezeigt);

        KarrenAnimieren(karren, gezeigt, gezeigt.Geschwindigkeit, delta);
    }

    /// <summary>Liegt die Stelle, an der der Kern diesen Karren auf seinem (neuen) Weg hat, im Bild?</summary>
    private bool KarrenKernortImBild(Karren karren, BetriebsAnsicht ansicht, Vector3[] weg, bool zumHafen, int fahrzeit, double jetztGenau)
    {
        var (hin, zurueck) = ZugProfileVon(ansicht.Betrieb, karren, ansicht, zumHafen);
        var laenge = WegLaenge(weg);
        var anteil = Math.Min((float)KernAnteil(karren, hin, zurueck, fahrzeit, jetztGenau), Karrenblende.Halt(karren.Typ, laenge) / Math.Max(laenge, 0.01f));
        return KarrenImBild(ToGlobal(AufFuss(PunktAufWeg(weg, anteil))));
    }

    private readonly Dictionary<(Vector3[] Weg, bool ZumMarkt, string Typ), float?> _klappbrueckeHalte = new();

    /// <summary><see cref="KlappbrueckeHaltMeter"/>, je Weg, Richtung und Karrenart nur einmal gerechnet.</summary>
    private float? KlappbrueckeHaltGemerkt(Vector3[] weg, bool zumMarkt, string typ)
    {
        if (_klappbrueckeHalte.TryGetValue((weg, zumMarkt, typ), out var halt)) return halt;
        if (_klappbrueckeHalte.Count > 1024) _klappbrueckeHalte.Clear();
        return _klappbrueckeHalte[(weg, zumMarkt, typ)] = KlappbrueckeHaltMeter(weg, zumMarkt, typ);
    }

    /// <summary>
    /// Verkaufte Wagen, die noch im Bild sind: Sie fahren ihre Fahrt zu Ende und blenden aus, dann werden sie entfernt. Versperrt ein langsamerer Wagen oder die offene
    /// Klappbrücke den Weg, bleiben sie stehen und blenden gleich dort aus (<see cref="Karrenblende.Abschied"/>). Wer einmal blendet, blendet zu Ende.
    /// </summary>
    private readonly List<(Karren Karren, KarrenAnsicht Bild)> _karrenAbschied = new();

    // Die Wagen auf dem Weg des gerade bewegten verkauften Wagens (kein neues Feld je Bild)
    private readonly List<Nachbar> _abschiedReihe = new();

    private void KarrenAbschiedBewegen(double delta)
    {
        // Wer weiter vorn ist, bewegt sich zuerst (die Schleife läuft rückwärts): Sonst sähe der Hintere die alte Lage des Vorderen und blendete unnötig aus
        if (_karrenAbschied.Count > 1) _karrenAbschied.Sort(static (a, b) => Vorsprung(a.Bild).CompareTo(Vorsprung(b.Bild)));
        static float Vorsprung(KarrenAnsicht a) => a.ZumMarkt ? a.Meter : -a.Meter;
        for (var i = _karrenAbschied.Count - 1; i >= 0; i--)
        {
            var (karren, k) = _karrenAbschied[i];
            var takt = _simulation!.Takt;
            var pause = takt.IstPausiert;
            if (!pause) (k.Tempo, k.TempoTakt) = (Karrenblende.TempoNach(k.Tempo, k.TempoTakt, takt.TicksProSekunde), takt.TicksProSekunde);
            var imBild = KarrenImBild(k.Wurzel.GlobalPosition);
            var soll = false;
            if (k.Gebucht is { } gebucht) // verkauft auf einer gebuchten Fahrt: Er rollt auf seiner Bahn weiter und blendet dabei aus
            {
                if (pause) k.Geschwindigkeit = 0f;
                gebucht.Meter = Math.Min(gebucht.Meter + k.Geschwindigkeit * (float)delta, gebucht.Fahrt.Bereich.Bis);
                BuchungsposeSetzen(k, gebucht.Fahrt, gebucht.Meter);
                KarrenAnimieren(karren, k, k.Geschwindigkeit, delta);
            }
            else
            if (k.Parken is null && (k.Sonder ? k.SonderWeg : k.WegRef) is { Length: > 1 } weg) // verkauft, während er am Markt parkt: Er blendet dort aus
            {
                var laenge = WegLaenge(weg);
                var deichsel = k.Lauf is { } l ? (float)l.Deichsel : 0f;
                _abschiedReihe.Clear();
                foreach (var (anderer, a) in _karren) Beachten(anderer.Typ, a);
                foreach (var (anderer, a) in _karrenAbschied) if (a != k) Beachten(anderer.Typ, a);
                void Beachten(string typ, KarrenAnsicht a)
                {
                    if (a.Deckkraft > 0f && ReferenceEquals(a.Sonder ? a.SonderWeg : a.WegRef, weg))
                        _abschiedReihe.Add(new(typ, a.Fahrt.Phase, a.Meter, a.Deckkraft, a.Bereich, KarrenLinie(typ, a), false, false, 0f, true));
                }
                // Vor den Stellplätzen fährt auch er auf der rechten Spur und wartet wie alle; wo er warten müsste, blendet er aus
                var (an, ab) = (MarktanfahrtVon(weg, karren.Typ, k.Spur), k.Sonder ? MarktabfahrtVon(weg, karren.Typ) : null);
                var bereich = k.Bereich;
                if (an is not null && k.ZumMarkt) bereich.Bis = Math.Min(bereich.Bis, MarktGrenze(karren, an, weg, k.Meter, true, laenge, deichsel));
                // Auch vor dem Stadttor: Kommt dort jemand entgegen, blendet er davor aus; ist er schon darin, warten die anderen auf ihn
                var gefahren = k.ZumMarkt ? k.Meter : laenge - k.Meter;
                if (TorGrenze(karren, weg, laenge, k.Spur, k.ZumMarkt, gefahren, gefahren, true, false, 0f) is var tor && tor < float.MaxValue)
                    bereich = k.ZumMarkt ? (bereich.Von, Math.Min(bereich.Bis, tor)) : (Math.Max(bereich.Von, laenge - tor), bereich.Bis);
                var (meter, weiter) = k.Deckkraft < 1f ? (k.Meter, false) : Karrenblende.Abschied(k.Meter, karren.Typ, k.ZumMarkt, bereich, KarrenWeg2D(weg), laenge, deichsel, k.Spur,
                    pause ? 0f : (float)delta * Math.Max(k.Tempo, 1f), _abschiedReihe, KlappbrueckeOffenheit > 0f ? KlappbrueckeHaltGemerkt(weg, k.ZumMarkt, karren.Typ) : null);
                soll = weiter && Karrenblende.Soll(meter, bereich);
                k.Geschwindigkeit = soll && !pause && delta > 0 ? Math.Min(Math.Abs(meter - k.Meter) / (float)delta, KarrenMaxTempo) : 0f;
                KarrenPoseSetzen(k, KarrenBahn(weg, laenge, karren.Typ, k.ZumMarkt, deichsel, k.Spur, an, ab), k.Meter, meter, false, imBild, delta);
                k.Fahrt = k.Fahrt with { Meter = meter };
                KarrenAnimieren(karren, k, k.Geschwindigkeit, delta); // Räder, Pferde, Fuhrmann und Begleiter bewegen sich bis zum Ende mit
            }
            k.Deckkraft = Karrenblende.Schritt(k.Deckkraft, soll, (float)delta, !imBild);
            if (k.Deckkraft > 0f && imBild) { KarrenDeckkraftSetzen(k); MarktbildMelden(karren, k); continue; }
            k.Deckkraft = 0f;
            k.Parken = null;
            MarktbildMelden(karren, k);
            k.Wurzel.QueueFree();
            _karrenAbschied.RemoveAt(i);
        }
    }

    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<Vector3[], System.Numerics.Vector2[]> _karrenWege2D = new();

    /// <summary>Der gezeigte Bereich einer Fahrt (<see cref="Karrenblende.Bereich"/>), je Weg, Art, Richtung, Halt und Deichsel nur einmal gerechnet (sonst je Wagen und Bild).</summary>
    private (float Von, float Bis) KarrenBereich(Vector3[] weg, float laenge, string typ, bool richtung, float halt, float deichsel)
    {
        var schluessel = (weg, typ, richtung, halt, deichsel);
        if (_karrenBereiche.TryGetValue(schluessel, out var bereich)) return bereich;
        if (_karrenBereiche.Count > 4096) _karrenBereiche.Clear();
        return _karrenBereiche[schluessel] = Karrenblende.Bereich(KarrenWeg2D(weg), laenge, typ, richtung, halt, deichsel);
    }

    private readonly Dictionary<(Vector3[] Weg, string Typ, bool Richtung, float Halt, float Deichsel), (float Von, float Bis)> _karrenBereiche = new();

    /// <summary>Der Weg im Grundriss (X, Z) für <see cref="Karrenblende"/>, je Weg einmal umgerechnet.</summary>
    private System.Numerics.Vector2[] KarrenWeg2D(Vector3[] weg)
    {
        if (!_karrenWege2D.TryGetValue(weg, out var punkte)) _karrenWege2D.Add(weg, punkte = Array.ConvertAll(weg, p => new System.Numerics.Vector2(p.X, p.Z)));
        return punkte;
    }

    /// <summary>
    /// Deckkraft des Wagens samt Pferden, Fahrer, Begleitern und Ladung (alles hängt an der Wurzel), gerastert statt durchsichtig (<see cref="Ditherblende"/>):
    /// Während der Blende zeigt jedes Netz die Kopie seines Materials mit Raster und seine Deckkraft als Instanz-Uniform; Schatten bleiben an und blenden mit.
    /// Die Kopie bekommt jedes Netz einmal je Blende, danach ändert sich je Bild nur die Deckkraft. Bei 1 bekommt jedes Netz seine Materialien zurück: Wagen,
    /// die nicht blenden, zeichnen wie immer. Bei 0 ist die Wurzel verborgen und behält die Kopien (als Nächstes blendet sie ein); ein neuer verborgener Wagen
    /// bekommt sie gleich nach dem Aufbau, damit Godot Shader und Pipelines vorab im Hintergrund bauen kann (Wirkung auf Ruckler nicht gemessen).
    /// </summary>
    private void KarrenDeckkraftSetzen(KarrenAnsicht k)
    {
        var d = k.Deckkraft;
        var blendet = d > 0f && d < 1f;
        var vorwaermen = d <= 0f && k.Vorwaermen > 0 && --k.Vorwaermen == 0;
        if (!blendet && !vorwaermen && Math.Abs(d - k.DeckkraftGesetzt) < 0.001f) return;
        if (blendet && k.DeckkraftGesetzt <= 0f) k.MitRaster.Clear(); // neue Blende: Werte der Materialien einmal nachziehen
        k.DeckkraftGesetzt = d;
        k.Wurzel.Visible = d > 0f;
        if (blendet || vorwaermen)
        {
            _ditherblende ??= new Ditherblende();
            KarrenRastern(k.Wurzel, d, k.MitRaster);
            k.Gerastert = true;
        }
        else if (k.Gerastert && d > 0f)
        {
            KarrenRasterZurueck(k.Wurzel);
            k.MitRaster.Clear();
            k.Gerastert = false;
        }
    }

    /// <summary>Gerastertes Blenden der Karren: Kopien der Materialien mit Raster (<see cref="Ditherblende"/>), angelegt beim ersten Blenden.</summary>
    private Ditherblende? _ditherblende;

    /// <summary>Material für Schattenproxys ohne eigenes (nur der Schatten zählt).</summary>
    private StandardMaterial3D? _karrenProxyStoff;

    private void KarrenRastern(Node knoten, float deckkraft, HashSet<Node> mitRaster)
    {
        if (mitRaster.Contains(knoten)) ((GeometryInstance3D)knoten).SetInstanceShaderParameter(Ditherblende.Parameter, deckkraft);
        else if (knoten is MeshInstance3D netz && netz.Mesh is { } m)
        {
            var instanz = netz.GetInstance();
            var gerastert = true;
            var alles = netz.MaterialOverride is not null;
            for (var i = 0; i < (alles ? 1 : m.GetSurfaceCount()) && gerastert; i++)
            {
                var stoff = KarrenStoff(netz, i);
                if (stoff is null || _ditherblende!.Variante(stoff) is not { } kopie) { gerastert = false; break; }
                if (alles) RenderingServer.InstanceGeometrySetMaterialOverride(instanz, kopie.GetRid());
                else RenderingServer.InstanceSetSurfaceOverrideMaterial(instanz, i, kopie.GetRid());
            }
            if (gerastert)
            {
                netz.SetInstanceShaderParameter(Ditherblende.Parameter, deckkraft);
                if (netz.Transparency != 0f) netz.Transparency = 0f;
                if (!_oberflaecheNeu.Contains(netz)) mitRaster.Add(netz); // eben erst dazugekommen: wird am Ende des Bildes noch umgestellt, im nächsten Bild also noch einmal
            }
            else
            {
                // Kein Raster für dieses Material (Warnung im Log): dieses Netz blendet wie früher über die Transparenz
                KarrenStoffeZurueck(netz);
                netz.Transparency = 1f - deckkraft;
            }
        }
        else if (knoten is MultiMeshInstance3D viele && viele.Multimesh?.Mesh is { } vm)
        {
            // Schattenproxy (nur Schatten, Stadtansicht.Schattenproxy.cs): Durchsichtig wirft er weiter vollen Schatten, darum auch er mit Raster
            var stoff = viele.MaterialOverride ?? (vm.GetSurfaceCount() > 0 ? vm.SurfaceGetMaterial(0) : null) ?? (_karrenProxyStoff ??= new StandardMaterial3D());
            if (_ditherblende!.Variante(stoff) is { } kopie)
            {
                RenderingServer.InstanceGeometrySetMaterialOverride(viele.GetInstance(), kopie.GetRid());
                viele.SetInstanceShaderParameter(Ditherblende.Parameter, deckkraft);
                if (!_oberflaecheNeu.Contains(viele)) mitRaster.Add(viele);
            }
            else viele.Transparency = 1f - deckkraft;
        }
        else if (knoten is GeometryInstance3D anderes) anderes.Transparency = 1f - deckkraft; // Namensschild, Sprite: durchsichtig ist dort richtig
        foreach (var kind in knoten.GetChildren()) KarrenRastern(kind, deckkraft, mitRaster);
    }

    // Das Material, das der Knoten gerade zeigt: mit Oberflächendetails deren Material, sonst das des Knotens bzw. Netzes
    private Material? KarrenStoff(MeshInstance3D netz, int flaeche) =>
        _oberflaeche is { } o ? o.Gezeigt(netz, flaeche).Stoff
            : netz.MaterialOverride ?? netz.GetSurfaceOverrideMaterial(flaeche) ?? netz.Mesh?.SurfaceGetMaterial(flaeche);

    private void KarrenStoffeZurueck(MeshInstance3D netz)
    {
        if (_oberflaeche is { } o) o.Umstellen(netz);
        else Oberflaechendetails.Zuruecksetzen(netz);
    }

    private void KarrenRasterZurueck(Node knoten)
    {
        if (knoten is MeshInstance3D netz) KarrenStoffeZurueck(netz);
        else if (knoten is MultiMeshInstance3D viele) RenderingServer.InstanceGeometrySetMaterialOverride(viele.GetInstance(), viele.MaterialOverride?.GetRid() ?? new Rid());
        if (knoten is GeometryInstance3D g && g.Transparency != 0f) g.Transparency = 0f;
        foreach (var kind in knoten.GetChildren()) KarrenRasterZurueck(kind);
    }

    /// <summary>
    /// Zugpunkt und Kurs je Meter dieser Fahrt: im Stadttor auf der Mitte der Durchfahrt (<see cref="Torspur"/>), auf einem Marktplatz mittig, wo beide Spuren nicht nebeneinander passen (<see cref="Platzspur"/>), vor bzw. nach den Stellplätzen auf deren
    /// Spur (<paramref name="an"/>, <paramref name="ab"/>), sonst auf der Rechtsspur wie in der Fahrprobe (<see cref="Karrenblende.Zugpunkt"/>).
    /// </summary>
    private Func<float, (System.Numerics.Vector2 Zug, System.Numerics.Vector2 Kurs)> KarrenBahn(Vector3[] weg, float laenge, string typ, bool hin, float deichsel, float spur, Marktanfahrt? an, Marktanfahrt? ab)
    {
        var platz = PlatzspurVon(weg, laenge, typ, spur);
        var linie = KarrenWeg2D(weg);
        (System.Numerics.Vector2 Zug, System.Numerics.Vector2 Kurs) OhneTor(float m) => platz?.Gilt(m, hin, deichsel) == true ? platz.Zugpunkt(m, hin, deichsel) : an?.Zugpunkt(m, hin, deichsel) ?? ab?.Zugpunkt(laenge - m, false, deichsel)
            ?? Karrenblende.Zugpunkt(linie, laenge, m, hin, deichsel, spur);
        return TorspurVon(weg, laenge, typ, spur) is { DurchTor: true } tor ? m => tor.Zugpunkt(m, hin, OhneTor) : OhneTor;
    }

    /// <summary>
    /// Fährt den Karren auf seiner <paramref name="bahn"/> von Meter <paramref name="von"/> bis <paramref name="meter"/>: Schleppkurve (Gespannlauf.cs: Zugtier am Weg, Wagen hängt nach),
    /// Boden, Nicken am Hang und das Gespann. <paramref name="setzen"/>: gleich dort (neu, am Hof, unbeobachtet), sonst folgt das Gespann der Kurve.
    /// </summary>
    private void KarrenPoseSetzen(KarrenAnsicht gezeigt, Func<float, (System.Numerics.Vector2 Zug, System.Numerics.Vector2 Kurs)> bahn, float von, float meter, bool setzen, bool imBild, double delta)
    {
        var sim = _simulation!;
        var knoten = gezeigt.Wurzel;
        var (zugpunkt, kurs) = bahn(meter);
        (gezeigt.Bahn, gezeigt.BahnMeter) = (bahn, meter);
        // Auf Gelände fährt der Karren auf dem Boden (Stadtansicht.Gelaende.cs)
        var ziel = AufFuss(new Vector3(zugpunkt.X, 0, zugpunkt.Y), waten: false); // Karren waten nicht (nur Figuren)
        if (setzen) GeleitNeuAufstellen(gezeigt);
        // Das Ziel wandert dank des Minuten-Bruchteils schon stetig. Das kurze Hinterhergleiten
        // fängt nur noch echte Sprünge ab (Abfahrt vom Hof, Ankunft, Tempowechsel).
        // Schleppkurve (Gespannlauf.cs): ziel ist jetzt der Zugpunkt. Das Tier läuft den Weg, der Wagen hängt an der Deichsel und folgt nach der Traktrix, ohne
        // Glättung nach Bildzeit: gleiches Bild bei 30 und 144 Bildern. Am Hof, unbeobachtet oder neu steht das Gespann gestreckt hinter dem Zugpunkt.
        var fahrtRichtung = new Vector3(kurs.X, 0, kurs.Y);
        if (gezeigt.Lauf is { } lauf && fahrtRichtung.LengthSquared() > 1e-6f)
        {
            var sekunden = sim.Takt.IstPausiert ? 0.0 : delta;
            if (!imBild || setzen || KarrenStarr) lauf.Setzen(ziel.X, ziel.Z, fahrtRichtung.X, fahrtRichtung.Z);
            else
            {
                var t0 = KarrenKurveStart();
                Karrenblende.Ziehen(lauf, bahn, von, meter, sekunden * Math.Max(gezeigt.Tempo, 1f) * 2.5); // Wenden und Aufholen: das Tier trabt
                KarrenKurveMessen(t0);
            }
            KarrenLaufZeigen(gezeigt, lauf);
            return;
        }
        else
        {
            knoten.Position = AufFuss(ziel, waten: false);
            if (fahrtRichtung.LengthSquared() > 1e-6f) knoten.Rotation = new Vector3(0, Mathf.Atan2(fahrtRichtung.X, fahrtRichtung.Z), 0);
        }
        KarrenAusbringen(gezeigt);
    }

    /// <summary>Stellt den Knoten des Wagens dorthin, wo sein Gespannlauf ihn hat (Achse, Drehschemel, Nicken, Tiere und Zieher).</summary>
    private void KarrenLaufZeigen(KarrenAnsicht gezeigt, Gespannlauf lauf)
    {
        var knoten = gezeigt.Wurzel;
        var dx = (float)lauf.DeichselX; var dz = (float)lauf.DeichselZ;
        var achse = new Vector3((float)lauf.VorneX - dx * gezeigt.DrehpunktZ, 0, (float)lauf.VorneZ - dz * gezeigt.DrehpunktZ); // Ursprung des Modells (hintere Achse)
        var gier = Mathf.Atan2(dx, dz);
        if (gezeigt.Vorderwagen is { } vorder) // Drehschemel: der Kasten steht auf der Hinterachse und folgt der Vorderachse im Radstand, der Vorderwagen dreht mit der Deichsel
        {
            achse = new Vector3((float)lauf.HintenX, 0, (float)lauf.HintenZ);
            var kasten = Mathf.Atan2((float)lauf.WagenX, (float)lauf.WagenZ);
            vorder.Rotation = new Vector3(0, Mathf.Wrap(gier - kasten, -Mathf.Pi, Mathf.Pi), 0);
            gier = kasten;
        }
        knoten.Position = AufFuss(achse, waten: false);
        knoten.Rotation = new Vector3(0, gier, 0); // das Nicken kommt gleich
        KarrenAusbringen(gezeigt);
    }

    private void KarrenAusbringen(KarrenAnsicht gezeigt)
    {
        var knoten = gezeigt.Wurzel;
        if (BodenBewegt) // am Hang nickt der Karren mit dem Gefälle (3 m vor und hinter der Achse)
        {
            var vorne = new Vector3(Mathf.Sin(knoten.Rotation.Y), 0, Mathf.Cos(knoten.Rotation.Y));
            var (vorn, hinten) = (FahrHoehe(knoten.Position.X + vorne.X * 1.5f, knoten.Position.Z + vorne.Z * 1.5f), FahrHoehe(knoten.Position.X - vorne.X * 1.5f, knoten.Position.Z - vorne.Z * 1.5f)); // Brücken und Fähren tragen
            var nick = -Mathf.Atan2(vorn - hinten, 3f);
            knoten.Rotation = new Vector3(nick, knoten.Rotation.Y, 0);
        }
        KarrenGespannSetzen(gezeigt);

    }

    /// <summary>Ladung nach der Zahl der geladenen Sorten, Plane darüber (nur beim Wechsel schalten).</summary>
    private static void KarrenLadungZeigen(Karren karren, KarrenAnsicht gezeigt)
    {
        gezeigt.RaubGehalten = 0; // Sonderfahrt: es gilt der Kern
        KarrenLadungZeigen(Math.Min(karren.Ladung.Count(l => l.Value > 0), gezeigt.Ladung.Length), gezeigt);
    }

    private readonly Dictionary<Vector3[], float?> _ueberfallStellen = new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// Die Überfallstelle auf einem Karrenweg (Meter vom Hof; <see cref="Raubbild.UeberfallMeter"/>): vom Markt aus der erste Meter außerhalb der Mauer
    /// ist das Tor; die Stelle liegt bei zwei Dritteln des Außenwegs und mindestens <see cref="Raubbild.MauerAbstand"/> Luftlinie von jeder Mauer.
    /// Null ohne Mauer auf dem Weg. Je Weg einmal gerechnet.
    /// </summary>
    private float? UeberfallStelle(Vector3[] weg)
    {
        if (_ueberfallStellen.TryGetValue(weg, out var bekannt)) return bekannt;
        var laenge = WegLaenge(weg);
        float? tor = null;
        if (laenge > 1f && InDerStadt(PunktAufWeg(weg, 1f)))
            for (var m = laenge; m >= 0f; m -= 1f)
                if (!InDerStadt(PunktAufWeg(weg, m / laenge))) { tor = m; break; }
        var stelle = Raubbild.UeberfallMeter(tor, m => MauerLuftlinie(PunktAufWeg(weg, m / laenge)));
        _ueberfallStellen[weg] = stelle;
        return stelle;
    }

    /// <summary>Kürzeste Luftlinie (Meter, waagerecht) von <paramref name="p"/> zu einer Mauerlinie der Karte; ohne Mauer unendlich.</summary>
    private float MauerLuftlinie(Vector3 p)
    {
        var punkt = new Vector2(p.X, p.Z);
        var best = float.PositiveInfinity;
        foreach (var flaeche in _mauerFlaechen)
            for (var i = 0; i < flaeche.Length; i++)
            {
                var (a, b) = (flaeche[i], flaeche[(i + 1) % flaeche.Length]);
                best = Math.Min(best, punkt.DistanceTo(Geometry2D.GetClosestPointToSegment(punkt, a, b)));
            }
        return best;
    }

    /// <summary>Hat der Kern in den letzten Minuten einen gelungenen Überfall auf diesen Karren eingetragen (Landstraße oder bestellter Hinterhalt)?</summary>
    private bool RaubGemeldet(Karren karren)
    {
        if (_wirtschaft is not { } w) return false;
        var jetzt = w.Uhr.VergangeneMinuten;
        return w.Gauner.Vorfaelle.Zwischen(jetzt - 2, jetzt + 1)
            .Any(v => v.Art == Vorfallart.Ueberfall && v.Erfolg && v.Karren == karren.Name && v.Betrieb is { } bn && w.BetriebMitName(bn) == karren.Heimat);
    }

    /// <summary>So viele Ladungsknoten zeigen, Plane darüber (nur beim Wechsel schalten).</summary>
    private static void KarrenLadungZeigen(int sorten, KarrenAnsicht gezeigt)
    {
        if (sorten != gezeigt.GezeigteLadung)
        {
            gezeigt.GezeigteLadung = sorten;
            for (var i = 0; i < gezeigt.Ladung.Length; i++) gezeigt.Ladung[i].Visible = i < sorten;
            if (gezeigt.Plane is not null) gezeigt.Plane.Visible = sorten > 0;
        }

    }

    /// <summary>
    /// Messzeile der sichtbaren Hinfahrt (<c>[karren] …</c> im Log): Der Karren wird vom Abfahren bis zum Halt am Pflasterrand begleitet – gefahrene Strecke auf dem Weg (die Stelle, an der der Karren gezeigt wird; ohne die Rechtsspur),
    /// Spielminuten und daraus das Tempo in Metern je echter Sekunde bei Tempo 1 (eine Spielminute = eingestellte Rundendauer ÷ 1.140 Sekunden, wie das
    /// Bild fährt), dazu die Kern-Fahrzeit. Nur mit der Startoption <c>--karrenmessung=1</c>. Nur Fahrten, die man von der Abfahrt an im Bild sah (nicht abgeglichen, nicht aus dem Bild).
    /// </summary>
    private void KarrenMessen(KarrenAnsicht k, Karren karren, BetriebsAnsicht a, Etappe etappe, bool amHalt, double jetzt, float meter, Vector3 ort, bool neu)
    {
        if (etappe != Etappe.Hin)
        {
            // Die Hinfahrt ist zu Ende (am Halt angekommen): messen, wenn sie von der Abfahrt an im Bild war
            var gueltig = k.HinStart >= 0 && etappe == Etappe.Markt;
            var (start, strecke) = (k.HinStart, k.HinStrecke);
            k.HinStart = -1;
            if (gueltig) KarrenfahrtGesehen(karren, a, strecke, jetzt - start);
            return;
        }
        if (k.HinStart == -2) return;
        if (!KarrenImBild(ToGlobal(ort)) && !amHalt) { k.HinStart = -2; return; }
        if (k.HinStart == -1)
        {
            if (neu || amHalt) { k.HinStart = -2; return; }
            (k.HinStart, k.HinStrecke, k.HinLetzte) = (jetzt, 0, meter);
            return;
        }
        k.HinStrecke += Math.Abs(meter - k.HinLetzte);
        k.HinLetzte = meter;
        if (!amHalt) return;
        var minuten = jetzt - k.HinStart;
        var gezeigt = k.HinStrecke;
        k.HinStart = -2;
        KarrenfahrtGesehen(karren, a, gezeigt, minuten);
    }

    /// <summary>Startoption <c>--karrenmessung=1</c>: die Messzeilen <c>[karren] Profil</c> und <c>[karren] Fahrt gesehen</c> ins Protokoll (zum Prüfen von Bild gegen Kern).</summary>
    private static readonly bool KarrenMessung = OS.GetCmdlineUserArgs().Contains("--karrenmessung=1");

    private void KarrenfahrtGesehen(Karren karren, BetriebsAnsicht a, float strecke, double minuten)
    {
        if (minuten <= 0 || !KarrenMessung) return;
        // Meter je echter Sekunde bei Tempo 1 mit der eingestellten Rundendauer (wie das Bild fährt, Gehtempo.MeterJeSpielminute)
        var tempo = strecke / (minuten * (_simulation!.Takt.RundenDauerSekunden / Reichsgilde.Core.Zeit.Spielzeit.MinutenProTag));
        var kern = _wirtschaft?.Fahrzeit(karren, true) ?? 0;
        var ziel = ZumHafen(karren, a) ? _wirtschaft?.HafenVon(a.Betrieb)?.Name ?? "Hafen" : a.Markt?.Name ?? "Ursprung";
        GD.Print($"[karren] Fahrt gesehen: {a.Betrieb.Name} {karren.Typ} {karren.Name} -> {ziel}: {strecke:0.0} m in {minuten:0.0} Spielminuten = {tempo:0.00} m/s bei Tempo 1 " +
                 $"(Tempo der Art {karren.Daten.Tempo:0.0} m/s), Kern-Fahrzeit {kern} min, Unterschied {minuten - kern:+0.0;-0.0;0.0} min");
    }

    private readonly HashSet<(Betrieb, string, bool)> _karrenfahrtenGemeldet = new();
    private bool _karrenHoefeGemeldet;

    /// <summary>
    /// Einmal je Betrieb und Karrenart eine Messzeile <c>[karren] Profil …</c>: der gezeigte Weg (vom Halteplatz bis zum Halt am Pflasterrand) und der Weg
    /// des Kerns, die Fahrzeit des Kerns und die, die der Karren im festen Tempo seiner Art (mit Steigung, Belag, Furt und Fähre) für den gezeigten Weg
    /// braucht – dazu, um wie viel er früher (−) oder später (+) am Halt ist als der Kern. Mit Datenversion 65 fährt das Bild den Weg des Kerns
    /// (<see cref="BetriebsAnsicht.WegVomKern"/>): Die Längen sind gleich, die Zeiten bis auf die Rundung des Kerns auf ganze Minuten; dazu, wie weit der
    /// „Anker_Karren“ des Modells vom Anfang des Kernwegs liegt (der Katalog muss ihn kennen, <c>karrenAnker</c>). Die Höchstdauer des Kerns
    /// (<c>logistik.weglaenge</c>) kappt lange Fahrten.
    /// </summary>
    private void KarrenfahrtMelden(Betrieb betrieb, Karren karren, BetriebsAnsicht ansicht, float laenge,
        (IReadOnlyList<Reichsgilde.Core.Bauen.Fahrtstueck> Hin, IReadOnlyList<Reichsgilde.Core.Bauen.Fahrtstueck> Zurueck)? fahrten, Stadtwirtschaft w, Fahrprofil hin,
        bool zumHafen)
    {
        if (!KarrenMessung || !_karrenfahrtenGemeldet.Add((betrieb, karren.Typ, zumHafen)) || fahrten is null) return;
        var kern = zumHafen ? w.FahrzeitZumHafen(betrieb, karren.Typ, true) ?? 0 : karren.MarktKennung is null ? w.Fahrzeit(betrieb, karren.Typ, true) : w.Fahrzeit(karren, true);
        var kernLaenge = fahrten.Value.Hin.Sum(s => s.Laenge);
        var woher = ansicht.WegVomKern ? "Weg des Kerns" : "Gassennetz, Kern bis zur Platzmitte";
        var anker = ansicht.WegVomKern && KarrenAnker(betrieb.Name) is { } a ? $", Anker im Modell {new Vector2(a.X - ansicht.WegZumMarkt[0].X, a.Z - ansicht.WegZumMarkt[0].Z).Length():0.00} m vom Start" : "";
        var ziel = zumHafen ? w.HafenVon(betrieb)?.Name ?? "Hafen" : ansicht.Markt?.Name ?? "Ursprung";
        GD.Print($"[karren] Profil: {betrieb.Name} {karren.Typ} -> {ziel}: Weg im Bild {laenge:0.0} m bis zum Halt (Kern {kernLaenge:0.0} m, {woher}{anker}), " +
                 $"im festen Tempo {hin.Dauer:0.0} min, Kern-Fahrzeit {kern} min, Ankunft {hin.Dauer - kern:+0.0;-0.0;0.0} min ({(hin.Dauer - kern) / Math.Max(kern, 1) * 100:+0;-0;0} %)");
    }

    /// <summary>
    /// Wo der Kern den Karren auf dem Weg hat (0 = Hof, 1 = Markt): aus der Zeit der Fahrt, über dieselben Profile wie der Zug (Steigung, Belag,
    /// Furten und Fähren). Nur der Abgleich braucht das (<see cref="Karrenzug.Abgleichen"/>); gezeigt wird der Karren an der Stelle seines Zuges.
    /// </summary>
    private static double KernAnteil(Karren karren, Fahrprofil hin, Fahrprofil zurueck, int fahrzeit, double jetztGenau)
    {
        if (karren.Zustand == KarrenZustand.AmBetrieb) return 0;
        if (karren.Zustand == KarrenZustand.AmMarkt) return 1; // selbst gefahren: steht am Markt
        var vorbei = 1 - Math.Clamp((karren.Ankunft - jetztGenau) / Math.Max(fahrzeit, 1), 0, 1); // Anteil der Fahrzeit, der vorbei ist
        return karren.Zustand == KarrenZustand.ZumMarkt ? hin.WegBei(vorbei * hin.Dauer) : 1 - zurueck.WegBei(vorbei * zurueck.Dauer);
    }

    /// <summary>
    /// Die Fahrten (Hin- und Rückweg) je Betrieb, Karrenart und Ziel (Marktplatz oder Hafen, Datenversion 73); mit dem Belag neu gerechnet
    /// (<c>BelagBild</c>), wie der Kern die Fahrzeiten.
    /// </summary>
    private readonly Dictionary<(Betrieb, string, bool, string? Markt), (Fahrprofil Hin, Fahrprofil Zurueck)> _zugprofile = new();

    /// <summary>
    /// Das Tempo des Karrens auf der Karrenstraße, alles aus dem Kern: das Tempo seiner Art (<see cref="KarrenDaten.Tempo"/>, Meter je echter Sekunde
    /// bei Tempo 1 mit der eingestellten Rundendauer wie die Figuren, <see cref="Gehtempo.MeterJeSpielminute"/>; bei 15 Minuten je Runde genau das
    /// Tempo des Kerns) auf ebenem Fahrweg, je Stück geteilt durch den Zeitfaktor des Kerns (<c>Stadtwirtschaft.Zeitfaktor</c>:
    /// bergauf und auf schlechtem Belag langsamer, Ausbau höchstens 15 % schneller). Furten bremsen, Fähren halten auf. Die Länge ist die des
    /// gezeigten Weges (vom Hof bis zum Halt am Rand des Pflasters); das Profil wird nicht auf die Fahrzeit des Kerns gestreckt (Tempo bleibt fest),
    /// die Abweichung zum Kern steht einmal je Betrieb im Log (<see cref="KarrenfahrtMelden"/>).
    /// </summary>
    private (Fahrprofil Hin, Fahrprofil Zurueck) ZugProfileVon(Betrieb betrieb, Karren karren, BetriebsAnsicht ansicht, bool zumHafen = false)
    {
        var schluessel = (betrieb, karren.Typ, zumHafen, ansicht.Markt?.Gebaeude.Kennung);
        if (_zugprofile.TryGetValue(schluessel, out var bekannt)) return bekannt;
        var laenge = WegLaenge(KarrenWeg(ansicht, zumHafen)); // bis zum Halt am Pflasterrand bzw. vor dem Hafen
        var meterJeMinute = Gehtempo.MeterJeSpielminute(karren.Daten.Tempo > 0 ? karren.Daten.Tempo : 1,
            _simulation?.Takt.RundenDauerSekunden ?? Reichsgilde.Core.Zeit.Taktgeber.StandardRundenDauerSekunden); // ohne Tempo: 1 m/s
        if (_wirtschaft is not { } w)
            return (new Fahrprofil(Karrentempo.Stuecke(null, _ => 1, 0, 0), laenge, meterJeMinute), new Fahrprofil(Karrentempo.Stuecke(null, _ => 1, 0, 0), laenge, meterJeMinute));
        var fahrten = zumHafen ? w.FahrtenZumHafen(betrieb) : ansicht.Markt?.Gebaeude.Kennung is { } markt && markt == karren.MarktKennung ? w.Fahrten(karren) : w.Fahrten(betrieb);
        var wasser = w.Wasserhalt; // wie der Kern: Furten (ab Datenversion 65 auf jedem Weg) und Fähren
        Fahrprofil Profil(IReadOnlyList<Reichsgilde.Core.Bauen.Fahrtstueck>? fahrt) =>
            new(Karrentempo.Stuecke(fahrt, w.Zeitfaktor, wasser?.FurtMinuten ?? 0, wasser?.FaehreMinuten ?? 0), laenge, meterJeMinute);
        var profile = (Profil(fahrten?.Hin), Profil(fahrten?.Zurueck));
        // Zum Platz mit Ringfahrbahn fährt jede Karrenart ihren eigenen Weg, und das Bild folgt der Buchung (Messzeile „Buchung“ in Stadtansicht.Karrenbahn.cs).
        // Der Weg hier ist der des ersten Karrens; gegen die Fahrzeit einer anderen Art gehalten, meldete die Zeile einen Unterschied, den es nicht gibt
        if (zumHafen || ansicht.Markt?.Gebaeude is not { } ziel || ziel.Katalog != Reichsgilde.Core.Bauen.Stadtkarte.MarktringKatalog && (karren.MarktKennung ?? w.MarktplatzVon(betrieb, karren.Typ)?.Kennung) == ziel.Kennung)
            KarrenfahrtMelden(betrieb, karren, ansicht, laenge, fahrten, w, profile.Item1, zumHafen);
        if (_begehbar is not null && (fahrten is not null || w.Karte is null)) _zugprofile[schluessel] = profile; // ohne Platz noch nicht merken: er kann kommen
        return profile;
    }

    private static float WegLaenge(Vector3[] weg)
    {
        var laenge = 0f;
        for (var i = 0; i + 1 < weg.Length; i++) laenge += weg[i].DistanceTo(weg[i + 1]);
        return laenge;
    }

    /// <summary>Wie <see cref="PunktAufWeg"/>, aber über die Enden hinaus gerade weiter (in Richtung des ersten bzw. letzten Wegstücks): das Tier läuft vor dem Wagen her, auch am Rand des Weges.</summary>
    private static Vector3 PunktAufWegVerlaengert(Vector3[] weg, float anteil, float laenge)
    {
        if (anteil >= 0f && anteil <= 1f) return PunktAufWeg(weg, anteil);
        var (ende, davor) = anteil > 1f ? (weg[^1], weg[^2]) : (weg[0], weg[1]);
        var r = ende - davor;
        r.Y = 0;
        var mehr = (anteil > 1f ? anteil - 1f : -anteil) * laenge;
        return r.LengthSquared() < 1e-8f ? ende : ende + r.Normalized() * mehr;
    }

    /// <summary>
    /// Setzt Zugtiere und Zieher an den Zugpunkt der Schleppkurve: Sie laufen den Weg (Kurs des Zugtiers), der Karren hängt an ihnen
    /// (der Anker am Deichselende liegt auf dem Zugpunkt). Der Kutscher auf dem Bock bleibt am Wagen.
    /// </summary>
    private void KarrenGespannSetzen(KarrenAnsicht k)
    {
        if (k.Lauf is not { } lauf) return;
        var kurs = GespannKurs(k, lauf); // Schere/Mittelbaum: das Gespann geht in Richtung der Deichsel
        var zug = new Vector3((float)lauf.ZugX, 0, (float)lauf.ZugZ);
        k.GespannDeichsel = kurs;
        zug = AufFuss(zug);
        (k.GespannZug, k.GespannRichtung) = (zug, kurs); // für die Begleiter (Stadtansicht.Begleitschutz.cs): dieselbe Bahn wie das Gespann, auch beim Wenden
        var basis = new Basis(Vector3.Up, Mathf.Atan2(kurs.X, kurs.Z));
        if (BodenBewegt) // am Hang nickt auch das Tier (1,2 m vor und hinter dem Zugpunkt)
        {
            var (vorn, hinten) = (FahrHoehe(zug.X + kurs.X * 1.2f, zug.Z + kurs.Z * 1.2f), FahrHoehe(zug.X - kurs.X * 1.2f, zug.Z - kurs.Z * 1.2f));
            basis = basis * new Basis(Vector3.Right, -Mathf.Atan2(vorn - hinten, 2.4f));
        }
        var welt = GlobalTransform;
        foreach (var tier in k.Tiere)
            tier.Halter.GlobalTransform = welt * new Transform3D(basis, zug + basis * tier.ZugVersatz);
        if (k.FahrerHalter is { } fahrer && k.FahrerVersatz is { } versatz)
            fahrer.GlobalTransform = welt * new Transform3D(basis * k.FahrerBasis, zug + basis * versatz);
    }

    // Schere und Mittelbaum richten das Gespann an der Deichsel aus.
    private static Vector3 GespannKurs(KarrenAnsicht k, Gespannlauf lauf) => k.Art.TierFolgtDeichsel
        ? new Vector3((float)lauf.DeichselX, 0, (float)lauf.DeichselZ)
        : new Vector3((float)lauf.KursX, 0, (float)lauf.KursZ);

    private static Vector3 PunktAufWeg(Vector3[] weg, float anteil)
    {
        var laengen = new float[weg.Length - 1];
        float gesamt = 0;
        for (var i = 0; i < laengen.Length; i++) { laengen[i] = weg[i].DistanceTo(weg[i + 1]); gesamt += laengen[i]; }
        var strecke = anteil * gesamt;
        for (var i = 0; i < laengen.Length; i++)
        {
            if (strecke <= laengen[i]) return weg[i].Lerp(weg[i + 1], laengen[i] > 0 ? strecke / laengen[i] : 0);
            strecke -= laengen[i];
        }
        return weg[^1];
    }
}
