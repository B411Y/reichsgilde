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
        public Karrenfreiraum? Freiraum { get; set; }
        public List<Marktflaeche.Rechteck>? Umfeld { get; set; }
        public string? Reihe { get; set; }
        /// <summary>
        /// KW-11: Solange die Planung rechnet, steht der Wagen am Hof genau in der Lage, an der sein Plan beginnt (<see cref="Karrenfreiraum.Hofstellung"/>):
        /// für welchen Weg, welche Reihe und welche Nummer sie gilt, die Maße dazu und die Lage (null auf kurzen Wegen). Platz = sie wird gerade gezeigt.
        /// </summary>
        public (Vector3[] Weg, string Arten, int Nummer, Karrenfreiraum Frei, Karrenfreiraum.Pose? Lage)? Hofwarten { get; set; }
        public (Karrenfreiraum Frei, Karrenfreiraum.Pose Lage)? Platz { get; set; }
        /// <summary>KW-11: Der Wagen hat zuletzt eine Lage gezeigt, an die sein neuer Plan anschließt (Hofplatz, Halt am Markt oder der alte Plan), statt der einfachen Fahrt.</summary>
        public bool Wartet { get; set; }
        /// <summary>KW-11: Weg oder Reihe haben sich geändert; bis der neue Plan da ist, fährt der Wagen den alten weiter.</summary>
        public bool Neuplanung { get; set; }
        /// <summary>KW-12: Der Wagen hatte schon einen Plan der Gruppenplanung. Vorher bleibt er nach dem Erzeugen (<see cref="Erzeugt"/>) unsichtbar, siehe <see cref="KarrenVerbergenMs"/>.</summary>
        public bool Geplant { get; set; }
        /// <summary>KW-12: Wann der Wagen erzeugt wurde (Echtzeit, ms seit dem Start).</summary>
        public ulong Erzeugt { get; init; } = Time.GetTicksMsec();
        /// <summary>KW-11: Übergang nach dem Umschalten auf einen Plan (<see cref="KarrenUebergangBeginnen"/>): Versatz der Mitte, Drehung (Bogenmaß) und wie viele Meter er noch bzw. insgesamt dauert.</summary>
        public (System.Numerics.Vector2 Versatz, float Dreh, float Bleibt, float Gesamt)? Uebergang { get; set; }
        /// <summary>Für die Gruppenplanung (KarrenGruppe) vorab angelegt: beim ersten eigenen Bild gilt der Karren noch als neu.</summary>
        public bool Vorab { get; set; }
        public bool FahrerSichtbar { get; set; } = true;
        /// <summary>„Ladung1“ bis „LadungN“ des Modells (Kisten, Säcke, Fässer): so viele sichtbar, wie Sorten geladen sind.</summary>
        public required MeshInstance3D[] Ladung { get; init; }
        public MeshInstance3D? Plane { get; init; }
        public List<Begleiter> Geleit { get; } = new(2);
        public (Begleitschutzbild.Dienst, Volk, string, string) GeleitSchluessel { get; set; }
        /// <summary>Wie viele Ladungsknoten gerade sichtbar sind (-1 = noch nie gesetzt); geschaltet wird nur beim Wechsel.</summary>
        public int GezeigteLadung { get; set; } = -1;
        /// <summary>Wo das Gespann in diesem Bild steht (Zugpunkt) und wohin es geht – wie gesetzt, samt Wendebahn (Karrenfreiraum); null vor dem ersten Setzen.</summary>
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
        public float Meter { get; set; }
        public bool AufWeg { get; set; }
        public bool ZumMarkt { get; set; }
        public Vector3[]? WegRef { get; set; }
        public float Tempo { get; set; } = 1f;
        public (Fahrprofil Hin, Fahrprofil Zurueck)? ZugProfile { get; set; }
        /// <summary>Der Karren wird gerade auf einer Sonderfahrt gezeigt (selbst gefahren: am anderen Betrieb, von oder zu einem anderen Betrieb; Stadtansicht.Karrenfahrt.cs) und die Angaben dazu.</summary>
        public bool Sonder { get; set; }
        public (KarrenZustand Zustand, long Ankunft, string Von, string Nach)? SonderSchluessel { get; set; }
        public double SonderDauer { get; set; } = 1;
        /// <summary>Wie schnell der Karren im letzten Bild fuhr (Meter je echter Sekunde): treibt Räder und Schritte.</summary>
        public float Geschwindigkeit { get; set; }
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

    /// <summary>Alter Abstand (Meter) der wartenden Karren am Hof nebeneinander (nur noch für die Messung „vorher“): jetzt gilt <see cref="KarrenHofQuer"/>.</summary>
    private const float KarrenHofBreite = 2.6f;

    /// <summary>Bis zu welcher Strecke (Meter) ab dem Hof ein Karren aus seinem Platz am Hof auf den Weg einschwenkt.</summary>
    private const float KarrenEinschwenken = 6f;

    internal static (float Vorn, float Hinten) KarrenGespann(string typ) => Karrenabstand.KarrenGespann(typ);

    /// <summary>So weit (Meter) neben der Mitte des Weges fahren die Karren: auf ihrer rechten Seite (Rechtsverkehr, Schritt 5d).</summary>
    private const float KarrenSpur = 0.9f;

    // Die Sperrflächen stehen erst nach dem Aufbau der Wohnhäuser fest.
    // BegehbarkeitPflegen verwirft den Ausschnitt bei jedem Umbau.
    private readonly Dictionary<Vector3, List<Marktflaeche.Rechteck>> _karrenUmfeld = new();

    private List<Marktflaeche.Rechteck> MarktUmfeld(Vector3 halt)
    {
        if (_karrenUmfeld.TryGetValue(halt, out var liste)) return liste;
        liste = _begehbar!.Sperrflaechen().Where(r => r.Abstand(halt.X, halt.Z) <= Marktmoebel.Reichweite).Distinct().ToList();
        foreach (var m in _maerkte) liste.AddRange((m.Flaeche ?? StandFlaeche(m)).Staende);
        // Die ganze Hülle der Stände mit Plane: die Markise ragt seitlich und hinten über den Tisch und ist höher als Kasten und Pferd (KW-5)
        foreach (var (_, lage, form) in _standUmrisse)
        {
            var ux = lage.Basis.X;
            var (su, sv) = (ux.Length(), lage.Basis.Z.Length());
            ux /= su;
            if (Standmarkise.Markise(form, new(lage.Origin.X, lage.Origin.Z), new(ux.X, ux.Z), su, sv) is { } huelle) liste.Add(huelle);
        }
        // Brunnen, Marktkreuz und Bänke. Für Stände gelten oben die genaueren Rechtecke.
        foreach (var (ort, radius) in _marktHindernisse)
            if (radius is not (0.95f or 0.5f)) liste.Add(Marktmoebel.Sperre(new(ort.X, ort.Z), radius));
        return _karrenUmfeld[halt] = liste;
    }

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
            ZugZ = zugZ, DrehpunktZ = drehZ, Lauf = lauf, Vorderwagen = vorderwagen,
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
        foreach (var rad in karren.Raeder)
        {
            // Jedes Rad dreht nach seinem eigenen Weg (Ortsänderung längs der Fahrtrichtung): innen langsamer als außen, bei der Wende gegenläufig
            var ort = rad.Knoten.GlobalPosition;
            var meter = rad.LetzteGueltig ? (ort - rad.Letzte).Dot(rad.AmVorderwagen ? vorwaertsVorn : vorwaerts) : 0f;
            (rad.Letzte, rad.LetzteGueltig) = (ort, true);
            if (pause || Math.Abs(meter) > KarrenMaxTempo * Math.Max((float)delta, 1f / 60f)) continue; // Sprünge (Abgleich, Wende der Zeit) drehen nicht mit
            rad.Winkel = Mathf.PosMod(rad.Winkel + meter / rad.Radius, Mathf.Tau);
            if (sichtbar) rad.Knoten.Transform = rad.Ruhe.RotatedLocal(Vector3.Right, rad.Winkel);
        }
    }

    /// <summary>Schneller als so viele Meter je Sekunde drehen sich die Räder nicht mehr mit (<see cref="KarrenRaederDrehen"/>).</summary>
    private const float KarrenMaxTempo = 12f;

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

    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<Vector3[], Vector3[]> _karrenWege = new();

    /// <summary>
    /// Der Weg des Karrens zum Markt seines Betriebs. Der Weg des Kerns (<see cref="BetriebsAnsicht.WegVomKern"/>) endet schon am Halt und bleibt, wie er ist.
    /// Der Weg aus dem Gassennetz (alte Daten) reicht bis zur Platzmitte (das Gassennetz kennt den Brunnen als Knoten) und wird auf den Halt am Rand des
    /// Pflasters gekürzt (<see cref="KarrenWegBisPlatzrand"/>); je Weg nur einmal gerechnet.
    /// </summary>
    private Vector3[] KarrenWeg(BetriebsAnsicht ansicht, bool zumHafen = false)
    {
        var roh = KarrenWegRoh(ansicht, zumHafen);
        if (!_karrenAusgeholt.TryGetValue(roh, out var geholt)) _karrenAusgeholt.Add(roh, geholt = KarrenWegAusholen(roh));
        return geholt;
    }

    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<Vector3[], Vector3[]> _karrenAusgeholt = new();

    /// <summary>
    /// Enge Straßenecken (Zugpunktbogen unter etwa 8 m, <see cref="Wegbogen"/>): Das Pferd holt aus, wenn der Streifen frei ist (Mauern, Tore, Häuser aus
    /// <see cref="Begehbarkeit.Sperrflaechen"/>); sonst bleibt der Weg wie er war. Je Weg einmal gerechnet.
    /// </summary>
    private Vector3[] KarrenWegAusholen(Vector3[] roh)
    {
        if (roh.Length < 3 || _begehbar is null) return roh;
        var (kleinX, kleinZ, grossX, grossZ) = (roh.Min(p => p.X) - 12, roh.Min(p => p.Z) - 12, roh.Max(p => p.X) + 12, roh.Max(p => p.Z) + 12);
        var sperren = _begehbar.Sperrflaechen().Where(r => r.X > kleinX && r.X < grossX && r.Z > kleinZ && r.Z < grossZ).ToList();
        var punkte = Array.ConvertAll(roh, p => new System.Numerics.Vector2(p.X, p.Z));
        var neu = Wegbogen.Ausholen(punkte, KarrenAusholRadius, (q, rad) =>
        {
            foreach (var r in sperren) if (r.Abstand(q.X, q.Y) < rad) return false;
            return true;
        });
        if (ReferenceEquals(neu, punkte) || neu.Length == punkte.Length && neu.Zip(punkte).All(t => t.First == t.Second)) return roh;
        return neu.Select(q =>
        {
            var y = roh.OrderBy(o => (o.X - q.X) * (o.X - q.X) + (o.Z - q.Y) * (o.Z - q.Y)).First().Y;
            return new Vector3(q.X, y, q.Y);
        }).ToArray();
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
        var rollt = (faehrt || ansicht.Freiraum is not null) && geschwindigkeit > 0.05f;
        KarrenRaederDrehen(ansicht, rollt ? geschwindigkeit : 0f, delta);
        if (ansicht.Stuetze is { } stuetze && ansicht.StuetzeSichtbar != !rollt)
        {
            ansicht.StuetzeSichtbar = !rollt; // der Handkarren steht auf seinen Stützbeinen, solange er nicht rollt
            stuetze.Visible = !rollt;
        }
        var beladen = ansicht.RaubGehalten > 0 || karren.Ladung.Values.Any(l => l > 0); // nach einem Raub stadtauswärts bis hinter die Mauer noch beladen (Raubbild)
        var imBild = _raum is null && KarrenImBild(ansicht.Wurzel);
        ZugtiereBewegen(ansicht, rollt, beladen, geschwindigkeit, delta, imBild);
        KarrenFuhrmannBewegen(ansicht, faehrt, rollt, geschwindigkeit, delta);
        GeleitBewegen(karren, ansicht, imBild, beladen, faehrt, rollt, geschwindigkeit, delta);
    }

    private void KarrenBewegen(Karren karren, int nummer, BetriebsAnsicht ansicht, int fahrzeit, double jetztGenau, double delta, bool spieler)
    {
        var neu = false;
        if (!_karren.TryGetValue(karren, out var gezeigt))
        {
            neu = true;
            gezeigt = KarrenErzeugen(karren, ansicht.Farbe, nummer);
            gezeigt.Wurzel.Position = ansicht.Hof;
            _karren[karren] = gezeigt;
        }
        else if (gezeigt.Vorab) neu = true;
        gezeigt.Vorab = false;
        var knoten = gezeigt.Wurzel;
        // Selbst gefahren: am anderen Betrieb stehen oder von/zu einem anderen Betrieb fahren (Stadtansicht.Karrenfahrt.cs); sonst die gewohnte Fahrt Heimat <-> Markt
        if (KarrenSonderBewegen(karren, nummer, gezeigt, jetztGenau, delta)) return;
        var ausSonder = gezeigt.Sonder; // gerade aus der Sonderfahrt zurück auf den gewohnten Weg: Zug und Gespann auf den Ort des Kerns setzen
        gezeigt.Sonder = false;
        neu |= ausSonder;

        // Mehrere Karren eines Betriebs fahren hintereinander statt ineinander (mit den Tieren sind sie bis zu 6 m lang): Karren Nr. n
        // liegt immer n · KarrenAbstand weiter Richtung Markt als der erste. Am Halteplatz warten sie so in einer Reihe auf dem Weg,
        // und auf der Rückfahrt kommt der erste zuerst an.
        // Der Weg führt zu dem Platz, zu dem der Betrieb gehört (wie im Kern), und endet am Halt am Rand seines Pflasters
        // Zum Marktplatz oder – Datenversion 73 – zum Hafen: der Weg, den der Kern dieser Fahrt gibt
        var zumHafen = ZumHafen(karren, ansicht);
        var weg = KarrenWeg(ansicht, zumHafen);
        if (KarrenKlangTest) gezeigt.KlangProbeWeg = weg; // nur mit --karrenklangtest=1 (Stadtansicht.KarrenKlang.cs)
        var laenge = WegLaenge(weg);
        // Am Hof warten die Karren nebeneinander (wie im Umland), unterwegs gilt die Folgeregel (KarrenFolgen), am Markt halten sie in der Reihe nach
        // Gespannlänge: der letzte Karren ganz vorn, die übrigen je einen Reihenabstand dahinter
        var typen = ansicht.Betrieb.Karren.Select(k => k.Typ).ToList();
        var rueckstand = KarrenHaltRueckstand(typen, nummer);
        // Die letzte Nummer steht vorn. Die ganze Reihe um deren Wendebedarf zurücknehmen,
        // damit auch bei ungleichen Gespannen die Abstände bleiben. Die Fahrprofile bleiben gleich.
        var wende = !zumHafen && ansicht.Markt is not null ? Gespannlauf.Wendeabstand(typen[^1]) : 0f;
        float Stelle(float anteil) => Gespannlauf.Halteanteil(anteil, laenge, rueckstand, wende);
        // Der Karren fährt im Tempo seiner Art (Nutzer, 31.10.2026: Hand 1,0, Pferdekarren 0,8, Großer Pferdekarren 1,3 m/s bei Tempo 1) – nie gestreckt: Der Kern
        // rechnet seine Fahrzeit seit Datenversion 65 nach Weglänge mit demselben Tempo und auf demselben Weg (Halteplatz, Hof, Zubringer, Wege,
        // Halt vor dem Pflaster), bei der Standard-Rundendauer kommen beide bis auf die Rundung auf ganze Minuten zugleich an. Wer früher da ist
        // (längere Runden), wartet am Markt, bis der Kern verkauft; wer später kommt (kürzere Runden, eine vom Kern gekappte Fahrt über der
        // Höchstdauer), kehrt dort sofort um (Karrenzug). Wo keiner hinsieht, gilt der Kern (Abgleichen).
        var tp = Ladezeit.Uhr();
        var (hin, zurueck) = ZugProfileVon(ansicht.Betrieb, karren, ansicht, zumHafen);
        Ladezeit.Dazu("Karren: Fahrprofile", tp);
        var zug = gezeigt.Zug;
        if (gezeigt.ZugProfile is { } alt && !ReferenceEquals(alt.Hin, hin)) zug.Umstellen(alt.Hin, alt.Zurueck, hin, zurueck); // der Belag hat sich geändert
        gezeigt.ZugProfile = (hin, zurueck);
        var kernAnteil = KernAnteil(karren, hin, zurueck, fahrzeit, jetztGenau);
        var sim = _simulation!;
        // Klappbrücke (Kern: Karren.WartetAnBruecke): Wartet der Karren an der offenen Brücke, hält er mit der Spitze an der Schranke; die Zeit seines Zuges steht, bis die Brücke zugeht –
        // so kommt er um die Wartezeit später an, wie es der Kern in Ankunft rechnet (Stadtansicht.Klappbruecke.cs)
        var halt = !neu && karren.WartetAnBruecke(sim.Zeit) ? KlappbrueckeHaltMeter(weg, zug.ZumMarkt, karren.Typ) : null;
        var steht = halt is { } h && zug.Etappe is Etappe.Hin or Etappe.Zurueck && (zug.ZumMarkt ? zug.Weg(hin, zurueck) * laenge >= h - 0.05f : zug.Weg(hin, zurueck) * laenge <= h + 0.05f);
        KlappbrueckeWartenMelden(karren, steht, halt);
        // Nachts aufgeschobene Fahrt ins Umland: Der Kern hält den Karren bis zur Toröffnung in der Stadt, das Bild auch (sonst liefe er ohne Fahrt voraus)
        var torWartet = karren.Zustand == KarrenZustand.ZumBetrieb && karren.WartetAmTor(sim.Zeit);
        if (neu || ausSonder) zug.Abgleichen(karren.Zustand, kernAnteil, hin, zurueck, torWartet);
        else
        {
            zug.Weiter(sim.Takt.IstPausiert || steht ? 0 : delta * sim.Takt.TicksProSekunde, karren.Zustand, hin, zurueck, torWartet);
            // Sieht keiner hin (der Karren und der Ort, an dem der Kern ihn hätte, liegen außerhalb des Bildes), gilt der Kern
            if (!KarrenImBild(knoten.GlobalPosition) && !KarrenImBild(ToGlobal(AufFuss(PunktAufWeg(weg, Stelle((float)kernAnteil))))))
                zug.Abgleichen(karren.Zustand, kernAnteil, hin, zurueck, torWartet);
        }
        gezeigt.Geschwindigkeit = sim.Takt.IstPausiert ? 0 : (float)(zug.MeterJeMinute(hin, zurueck) * sim.Takt.TicksProSekunde);
        if (steht) gezeigt.Geschwindigkeit = 0;                       // wartet vor der Schranke: die Räder stehen
        // Stelle auf dem Weg (Meter): wohin der Zug will (am Markt höchstens bis zum eigenen Halteplatz), dann die Folgeregel hinter dem Vordermann
        var wunsch = zug.Etappe == Etappe.Hof ? 0f : Stelle((float)zug.Weg(hin, zurueck)) * laenge;
        if (halt is { } schranke && zug.Etappe != Etappe.Hof) wunsch = zug.ZumMarkt ? Math.Min(wunsch, schranke) : Math.Max(wunsch, schranke);
        var amHalt = zug.Etappe is Etappe.Hin or Etappe.Zurueck && zug.Weg(hin, zurueck) * laenge >= laenge - rueckstand - 0.01f;
        // Solange die Gruppenplanung im Hintergrund rechnet (KW-9), fährt der Wagen unten die einfache Fahrt am Weg (am Hof: er steht auf seinem Platz)
        var marktplan = !zumHafen && ansicht.Markt is not null && _begehbar is not null && gezeigt.Lauf is not null &&
            weg.Length > 1 && laenge > 0.01f && !KarrenStarr;
        // KW-12: Ein neuer Wagen (Laden, neu gekauft) bleibt unsichtbar, bis sein erster Plan da ist. Die einfache Fahrt zeigte ihn sonst an einer anderen Stelle
        // als der Plan, und beim Umschalten sprang er (Greybox beim Laden: kurze Wege 12,6 bzw. 13,6 m, Reihe am Markt bis 37 m). Am Hof zeigt ihn
        // KarrenWarten auf seinem Platz, dort beginnt der Plan genau. Höchstens KarrenVerbergenMs lang (Warteschlange der Planungen), dann wie bisher.
        knoten.Visible = !(marktplan && !gezeigt.Geplant && Time.GetTicksMsec() - gezeigt.Erzeugt < KarrenVerbergenMs);
        if (marktplan && Marktfahrt(karren, nummer, ansicht, gezeigt, weg, typen, laenge, (float)zug.Weg(hin, zurueck),
                wunsch, rueckstand, wende, delta, neu))
        {
            KarrenMessen(gezeigt, karren, ansicht, zug.Etappe, zug.Etappe == Etappe.Hin && amHalt, jetztGenau, gezeigt.Meter, knoten.Position, neu);
            KarrenLadungZeigen(karren, gezeigt);
            KarrenAnimieren(karren, gezeigt, gezeigt.Geschwindigkeit, delta);
            return;
        }
        // KW-10: Rechnet der Plan noch, wenn der Wagen vom Hof abfahren soll, bleibt er auf seinem Platz am Hof stehen (dort deckt sich die einfache Lage mit
        // dem Plan). Ist der Plan da, fährt er von dort los und holt im Trab auf (Karrenfreiraum.Anschliessen); die einfache Fahrt schwenkte sonst sofort
        // auf die Wegmitte, und beim Umschalten sprang der Wagen bis 5 m. Nur in den ersten 60 m des Kerns; danach fährt er die einfache Fahrt wie bisher.
        var wartetAmHof = marktplan && zug.Etappe == Etappe.Hin && wunsch < 60f && gezeigt.Meter <= 0.001f;
        if (marktplan && KarrenWarten(nummer, ansicht, gezeigt, weg, typen, wende, zug.Etappe == Etappe.Hof || wartetAmHof,
                !neu && KarrenImBild(knoten.GlobalPosition) && (gezeigt.Wartet || zug.Etappe == Etappe.Markt || amHalt || zug.Etappe == Etappe.Zurueck && gezeigt.ZumMarkt)))
        {
            gezeigt.Geschwindigkeit = 0;
            KarrenMessen(gezeigt, karren, ansicht, zug.Etappe, zug.Etappe == Etappe.Hin && amHalt, jetztGenau, gezeigt.Meter, knoten.Position, neu);
            KarrenLadungZeigen(karren, gezeigt);
            KarrenAnimieren(karren, gezeigt, 0, delta);
            return;
        }
        // KW-11: Am Markt ohne Plan (neu oder unbeobachtet) steht der Wagen am Halt mit Blick zum Markt, nicht umgedreht: Dort beginnt sein Plan die Rückfahrt, und
        // gleich danach wartet er dort (KarrenWarten), bis der Plan da ist. Die einfache Fahrt zeigte ihn sonst gewendet, beim Umschalten drehte er um 177 Grad.
        var haltWarten = marktplan && !zug.ZumMarkt && (zug.Etappe == Etappe.Markt || zug.Etappe == Etappe.Zurueck && zug.Weg(hin, zurueck) * laenge > laenge - rueckstand - wende - 30f);
        var zumMarkt = zug.ZumMarkt || haltWarten;
        if (haltWarten) wunsch = Stelle(1f) * laenge;
        var zone = KarrenHofZone(typen, nummer, !zumMarkt);
        var vorleute = ansicht.Betrieb.Karren
            .Select((k, i) => (k, i))
            .Where(p => p.k != karren && _karren.TryGetValue(p.k, out var a) && a.AufWeg && ReferenceEquals(a.WegRef, weg) && a.ZumMarkt == zumMarkt
                        && (zumMarkt ? a.Meter >= gezeigt.Meter : a.Meter <= gezeigt.Meter)
                        && !(a.Meter < KarrenHofZone(typen, p.i, !zumMarkt) && gezeigt.Meter < zone)) // beide noch auf ihren Plätzen nebeneinander: sie behindern sich nicht
            .Select(p => (p.k.Typ, _karren[p.k].Meter)).ToList();
        var stelleM = zug.Etappe == Etappe.Hof || wartetAmHof ? 0f : haltWarten ? wunsch : KarrenFolgen(wunsch, zumMarkt, karren.Typ, vorleute);
        stelleM = Math.Clamp(stelleM, 0f, laenge);
        var vorherM = gezeigt.Meter;
        var imBild = KarrenImBild(knoten.GlobalPosition);
        if (neu || ausSonder || !imBild || zug.Etappe == Etappe.Hof || wartetAmHof || Math.Abs(stelleM - vorherM) > 12f) gezeigt.Meter = stelleM; // unbeobachtet oder weit weg: gleich dort
        else
        {
            // Aufholen nach dem Warten höchstens im Tempo der Fahrt, nie schneller als die Zeit
            var schritt = sim.Takt.IstPausiert ? 0f : (float)delta * Math.Max(gezeigt.Tempo, 1f);
            gezeigt.Meter = stelleM > vorherM ? Math.Min(stelleM, vorherM + schritt) : Math.Max(stelleM, vorherM - schritt);
        }
        var wendet = !zumHafen && ansicht.Markt is not null && gezeigt.AufWeg && gezeigt.ZumMarkt && !zumMarkt;
        if (wendet && gezeigt.Art.Pferd)
            gezeigt.Lauf?.Marktwende(ansicht.KarrenReihe is null ? KarrenSpur : 0, KarrenGespann(karren.Typ).Hinten);
        gezeigt.AufWeg = zug.Etappe != Etappe.Hof;
        gezeigt.ZumMarkt = zumMarkt;
        gezeigt.WegRef = weg;
        if (gezeigt.Geschwindigkeit > 0.01f) gezeigt.Tempo = gezeigt.Geschwindigkeit;
        // Am Halt (Ende der Fahrt, auch wenn der Karren hinter einem anderen wartet) rollt er nicht mehr; wer von der Folgeregel gebremst wird, rollt im Tempo seiner Verschiebung
        if (amHalt || haltWarten) gezeigt.Geschwindigkeit = 0;
        else if (zug.Etappe is Etappe.Hin or Etappe.Zurueck && Math.Abs(stelleM - wunsch) > 0.02f && delta > 0)
            gezeigt.Geschwindigkeit = Math.Min(gezeigt.Geschwindigkeit, Math.Abs(gezeigt.Meter - vorherM) / (float)delta);
        // Hofreihe (Stadtansicht.KarrenHof.cs): der Platz am Hof liegt um den Versatz weiter auf dem Weg, damit das Heck nicht im Sockel steht; der Rest des Weges wird entsprechend gestaucht
        var hofLage = ansicht.KarrenReihe is null && weg.Length > 1 ? KarrenHofLage(ansicht, weg, typen) : (Quer: Array.Empty<float>(), Versatz: 0f, Achse: Vector3.Zero);
        var bisHalt = laenge - wende;
        var versatz = bisHalt > hofLage.Versatz + 2f ? hofLage.Versatz : 0f;
        var meterAnteil = laenge > 0 ? (gezeigt.Meter + versatz * (1f - gezeigt.Meter / Math.Max(bisHalt, 1f))) / laenge : 0f;
        Vector3 ziel;
        Vector3 blick;
        var hofGewicht = 0f;
        if (zug.Etappe == Etappe.Hof && ansicht.KarrenReihe is { } reihe)
        {
            // Umland: am Halteplatz stehen die Karren nebeneinander (4 m, Reihe aus Stadtansicht.Umland.cs), mittig um den Anker verteilt; bei der Abfahrt rücken sie auf den Weg
            ziel = ansicht.Hof + reihe * (nummer - (ansicht.Betrieb.Karren.Count - 1) / 2f);
            blick = ziel + (weg[1] - ansicht.Hof); // alle mit derselben Blickrichtung, nicht zum selben Punkt
            var richtungHof = blick - ziel;
            richtungHof.Y = 0;
            if (gezeigt.Lauf is { } lauf1 && richtungHof.LengthSquared() > 1e-6f) { var vor = richtungHof.Normalized() * (float)lauf1.Deichsel; ziel += vor; blick += vor; } // Zugpunkt vor dem Wagen
        }
        else
        {
            // Hofgewicht: 1 auf dem Platz am Hof (bis zur Ausfahrt- bzw. Einfahrtzone), dann in KarrenEinschwenken Metern bis 0 auf der Mitte des Weges
            hofGewicht = wartetAmHof ? 1f : Math.Clamp(1f - (gezeigt.Meter - zone) / KarrenEinschwenken, 0f, 1f);
            // Der Zugpunkt (Tier bzw. Zieher) läuft den Weg: er liegt um die Deichsellänge voraus (Fahrtrichtung), über den Wegrand hinaus gerade verlängert; der Wagen hängt nach (Gespannlauf)
            var vorAnteil = zug.Etappe == Etappe.Hof || zumMarkt ? 1f : -1f;
            var deichsel = gezeigt.Lauf is { } lauf0 ? (float)lauf0.Deichsel : 0f;
            ziel = PunktAufWegVerlaengert(weg, meterAnteil + vorAnteil * deichsel / Math.Max(laenge, 1f), laenge);
            var dAnteil = zug.Etappe == Etappe.Hof || wartetAmHof ? 1f / Math.Max(laenge, 1f) : zumMarkt ? 0.02f : -0.02f;
            blick = PunktAufWegVerlaengert(weg, meterAnteil + vorAnteil * deichsel / Math.Max(laenge, 1f) + dAnteil, laenge);
            if (ansicht.KarrenReihe is null && weg.Length > 1 && ansicht.Betrieb.Karren.Count > 1 && nummer < hofLage.Quer.Length)
            {
                // Hof: nebeneinander quer zum Weg (Querlage nach Gespannbreite plus Luft, KarrenHofQuer), beim Losfahren in den ersten Metern auf die Mitte des Weges einschwenken
                var rechtsVomWeg = new Vector3(-hofLage.Achse.Z, 0, hofLage.Achse.X);
                var seite = rechtsVomWeg * hofLage.Quer[nummer] * hofGewicht;
                ziel += seite;
                blick += seite;
            }
        }

        // Rechtsverkehr (Schritt 5d): unterwegs und am Markt halten sich die Karren rechts, so begegnen sich Hin- und Rückfahrt auf ihren Seiten
        if (zug.Etappe != Etappe.Hof && !wartetAmHof && ansicht.KarrenReihe is null)
        {
            var fahrt = blick - ziel;
            fahrt.Y = 0;
            if (fahrt.LengthSquared() > 1e-6f)
            {
                var rechts = new Vector3(-fahrt.Z, 0, fahrt.X).Normalized() * KarrenSpur * (1f - hofGewicht); // auf dem Platz am Hof gilt die Reihe, nicht die Spur
                ziel += rechts;
                blick += rechts;
            }
        }

        if (wartetAmHof) gezeigt.Geschwindigkeit = 0;
        KarrenPoseSetzen(gezeigt, ziel, blick, neu || ausSonder || zug.Etappe == Etappe.Hof || wartetAmHof, imBild, delta);
        KarrenMessen(gezeigt, karren, ansicht, zug.Etappe, zug.Etappe == Etappe.Hin && amHalt, jetztGenau, gezeigt.Meter, knoten.Position, neu);
        // Überfallbild (Raubbild.cs): stadtauswärts geraubte Ladung bleibt bis zur Überfallstelle draußen im Umland zu sehen
        var kernSorten = Math.Min(karren.Ladung.Count(l => l.Value > 0), gezeigt.Ladung.Length);
        // Ab Datenversion 110 würfelt der Kern selbst erst an der Überfallstelle (logistik.ueberfall.draussen): dann zeigt das Bild einfach den Kern.
        // Das Festhalten gilt nur noch für ältere Spielstände, in denen der Wurf bei der Abfahrt fällt.
        var stadtauswaerts = karren.Zustand == KarrenZustand.ZumBetrieb && !ansicht.Betrieb.InDerStadt && _wirtschaft?.Daten.Logistik.Ueberfall.Draussen != true;
        var vorDerStelle = stadtauswaerts && UeberfallStelle(weg) is { } stelle && gezeigt.Meter > stelle;
        var raub = gezeigt.RaubGehalten == 0 && gezeigt.GezeigteLadung > 0 && kernSorten == 0 && vorDerStelle && RaubGemeldet(karren);
        var (zeigen, halten) = Raubbild.Schritt(gezeigt.RaubGehalten, gezeigt.GezeigteLadung, kernSorten, raub, stadtauswaerts, vorDerStelle, neu);
        gezeigt.RaubGehalten = halten;
        KarrenLadungZeigen(zeigen, gezeigt);

        KarrenAnimieren(karren, gezeigt, gezeigt.Geschwindigkeit, delta);
    }

    // Die Wende gehört zur Fahrt. Auch hinter der 32-m-Grenze und beim Erreichen
    // der Etappe Hof bleibt der gezeichnete Weg erhalten, bis er abgefahren ist.
    private bool Marktfahrt(Karren karren, int nummer, BetriebsAnsicht ansicht, KarrenAnsicht bild, Vector3[] weg,
        List<string> typen, float laenge, float anteil, float wunsch, float rueckstand, float wende, double delta, bool neu)
    {
        var zug = bild.Zug;
        var umfeld = MarktUmfeld(weg[^1]);
        var arten = string.Join('|', typen);
        bool altweiter = false, umgeschaltet = false;
        // die gezeigte Lage vor einem Umschalten (Hinterachse, Gier): an sie schließt der Übergang an
        var gezeigtVorher = (Ort: new System.Numerics.Vector2(bild.Wurzel.Position.X, bild.Wurzel.Position.Z), Gier: bild.Wurzel.Rotation.Y);
        if (bild.Freiraum is null || bild.Neuplanung || bild.WegRef != weg || bild.Reihe != arten ||
            (bild.Umfeld != umfeld && zug.Etappe == Etappe.Hof && bild.Freiraum.Bild == bild.Freiraum.Hof))
        {
            // Die ganze Reihe des Betriebs auf einmal planen, mit Probefahrt und Umfahrt (KW-7, Karrenfreiraum.GruppePlanen)
            var alterPlan = bild.Freiraum;
            var plan = KarrenGruppe(nummer, ansicht, bild, weg, typen, laenge, wende, umfeld, arten);
            if (plan is null)
            {
                // KW-11: Plan noch in Arbeit. Hatte der Wagen schon einen Plan (Weg oder Reihe haben sich geändert), fährt er den alten weiter, bis der neue da ist;
                // die einfache Fahrt zeigte ihn sonst sofort an einer anderen Stelle (am Markt umgedreht: Sprung 5 m, 177 Grad).
                if (alterPlan?.Bild is null || neu) { bild.Freiraum = null; return false; }
                bild.Neuplanung = true;
                altweiter = true;
            }
            else
            {
                // KW-12: Ein Wagen, der bis eben unsichtbar war (neu, Plan in Arbeit), erscheint gleich am Ort seines Plans: kein Anschluss, kein Übergang.
                // Wer am Hof auf seinem Platz gewartet hat (Platz), war zu sehen.
                var warSichtbar = bild.Wurzel.Visible || bild.Platz is not null;
                if (KarrenUmschaltLog && !warSichtbar && !bild.Geplant)
                    GD.Print(FormattableString.Invariant($"[karren] erscheint mit Plan {ansicht.Betrieb.Name} Wagen {nummer} nach {Time.GetTicksMsec() - bild.Erzeugt} ms ({zug.Etappe})"));
                bild.Geplant = true;
                bild.Wurzel.Visible = true;
                bild.Freiraum = plan;
                bild.Neuplanung = false;
                bild.Umfeld = umfeld;
                bild.Reihe = arten;
                // KW-10/11: Hat der Wagen bis eben eine Lage gezeigt, an die der Plan anschließt (Hofplatz, Halt am Markt, alter Plan), fährt er von dort los und holt im
                // Trab auf, statt zur Stelle des Kerns zu springen. Nach der einfachen Fahrt unterwegs nicht: dort ist die Lage beliebig, und ein Anschluss auf der
                // Hinfahrt ließ Reihen festfahren (KW-10).
                if (!neu && warSichtbar && (bild.Wartet || alterPlan?.Bild is not null) && bild.Lauf is not null && KarrenImBild(bild.Wurzel.GlobalPosition))
                {
                    var gier = bild.Wurzel.Rotation.Y;
                    var hinterachse = new System.Numerics.Vector2(bild.Wurzel.Position.X, bild.Wurzel.Position.Z);
                    var kasten = new System.Numerics.Vector2(Mathf.Sin(gier), Mathf.Cos(gier));
                    // Mit dem alten Plan zählt dessen eigene Lage (ohne einen noch laufenden Übergang), der Übergang unten nimmt den Rest auf
                    if (alterPlan?.Bild is { } altLage) (hinterachse, kasten) = (alterPlan.Achse(altLage) - altLage.Wagen * (float)bild.Lauf.Radstand, altLage.Wagen);
                    // Wer am Markt gewartet hat, beginnt seinen Plan in jedem Fall an der nächsten Lage (sonst stünde er gleich auf der Rückfahrt, umgedreht)
                    bild.Freiraum.Anschliessen(hinterachse, kasten, anteil, zug.ZumMarkt,
                        bild.Wartet && bild.Platz is null ? float.MaxValue : 1.5f, nurHalt: bild.Wartet && bild.Platz is null);
                    if (KarrenUmschaltLog) GD.Print(FormattableString.Invariant($"[karren] Anschluss {ansicht.Betrieb.Name} Wagen {nummer}: {bild.Freiraum.AnschlussAbstand:F3} ({(alterPlan?.Bild is not null ? "alter Plan" : "gewartet")}, {zug.Etappe})"));
                }
                umgeschaltet = !neu && warSichtbar && bild.Lauf is not null && KarrenImBild(bild.Wurzel.GlobalPosition);
                bild.Uebergang = null;
                neu = true;
            }
        }
        bild.Wartet = false;
        bild.Platz = null;

        // Auch beim Verlassen des Marktes fährt der vorderste Wagen zuerst. Die
        // Reihenfolge bleibt auch bei gleichzeitigem Start und gleichen Metern stabil.
        var fahrt = bild.Freiraum;
        var andere = new List<Karrenfreiraum>();
        var vorleute = new List<(string, float)>();
        Karrenfreiraum? voraus = null;
        // Im Kern kann der Zug schon am Hof sein, während der zweite Wagen
        // noch einbiegt. Bis er eingeparkt hat, bleibt er für den dritten sichtbar.
        bool hofhalt = zug.Etappe == Etappe.Hof;
        bool hinaus = zug.ZumMarkt && !hofhalt;
        for (int i = 0; i < typen.Count; i++)
        {
            if (i == nummer || !_karren.TryGetValue(ansicht.Betrieb.Karren[i], out var a) ||
                a.WegRef != weg || a.Freiraum is not { } nachbar) continue;
            andere.Add(nachbar);
            if (hinaus ? i < nummer : i > nummer) continue;
            if (a.AufWeg && a.ZumMarkt == hinaus)
                vorleute.Add((typen[i], nachbar.Meter));
            else if (!hofhalt) continue;
            if (!hinaus || voraus is null) voraus = nachbar;
        }
        var sekunden = _simulation!.Takt.IstPausiert ? 0f : (float)delta;
        if (bild.Geschwindigkeit > 0.01f) bild.Tempo = bild.Geschwindigkeit;
        float ds = sekunden * Math.Max(1f, bild.Tempo);
        float fort = fahrt.Fahrstelle(anteil, wunsch, laenge, rueckstand, wende, hinaus, karren.Typ, vorleute, ds, neu || hofhalt);
        var alt = fahrt.Bild;
        var pose = fahrt.Fahren(hofhalt ? 0 : fort, zug.ZumMarkt, ds * 2.5f, andere, voraus);
        bild.AufWeg = !hofhalt || pose != fahrt.Hof;
        bild.ZumMarkt = hinaus;
        if (!altweiter) bild.WegRef = weg;
        bild.Meter = hofhalt ? 0 : Math.Max(0, fahrt.Meter);
        if (alt is { } vorher && sekunden > 0)
            bild.Geschwindigkeit = System.Numerics.Vector2.Distance(fahrt.Zug(vorher), fahrt.Zug(pose)) / sekunden;


        if (umgeschaltet) KarrenUebergangBeginnen(bild, fahrt, pose, gezeigtVorher.Ort, gezeigtVorher.Gier, $"{ansicht.Betrieb.Name} Wagen {nummer} {zug.Etappe} bei {anteil:F3}");
        if (bild.Uebergang is { } ueber)
        {
            // KW-11: Rest des Umschaltens: Die gezeigte Lage geht über die nächsten Meter vom Ort vor dem Umschalten in den Plan über, statt zu springen
            var gefahren = alt is { } a0 ? System.Numerics.Vector2.Distance(fahrt.Zug(a0), fahrt.Zug(pose)) : 0f;
            var rest = ueber.Bleibt - gefahren;
            bild.Uebergang = rest > 0 ? ueber with { Bleibt = rest } : null;
            if (rest > 0)
            {
                var f = rest / ueber.Gesamt;
                pose = pose with { Mitte = pose.Mitte + ueber.Versatz * f, Winkel = pose.Winkel + ueber.Dreh * f };
                bild.Platz = (fahrt, pose);
            }
        }
        KarrenPlanlageZeigen(bild, fahrt, pose);
        return true;
    }

    /// <summary>Größter Versatz (Meter), den der Übergang nach dem Umschalten noch ausgleicht.</summary>
    private const float KarrenUebergangHoechstens = 6f;

    /// <summary>KW-12: So lange (Echtzeit, ms) bleibt ein neuer Wagen höchstens unsichtbar, bis sein erster Plan da ist (Greybox: eine Planung 6 s, mehrere Betriebe nacheinander).</summary>
    private const ulong KarrenVerbergenMs = 30000;

    private static System.Numerics.Vector2 Drehen(System.Numerics.Vector2 v, float w) => new(v.X * MathF.Cos(w) - v.Y * MathF.Sin(w), v.X * MathF.Sin(w) + v.Y * MathF.Cos(w));

    /// <summary>
    /// KW-11: Weicht die Lage, mit der der Plan beginnt, von der zuletzt gezeigten ab (z. B. am Markt nach dem Laden: der Plan ordnet die Reihe anders als die
    /// einfache Fahrt), wird der Unterschied nicht auf einmal gezeigt: Der Wagen wird um ihn versetzt und gedreht gezeigt, und das nimmt über die nächsten Meter
    /// der Fahrt gleichmäßig ab (Versatz und Drehung um die Mitte des Gespanns). Der Plan selbst bleibt unverändert.
    /// </summary>
    private static void KarrenUebergangBeginnen(KarrenAnsicht bild, Karrenfreiraum fahrt, Karrenfreiraum.Pose pose, System.Numerics.Vector2 hintenVorher, float gierVorher, string wer)
    {
        var radstand = (float)bild.Lauf!.Radstand;
        var hinten = fahrt.Achse(pose) - pose.Wagen * radstand;
        var gier = MathF.Atan2(pose.Wagen.X, pose.Wagen.Y);
        var dreh = Mathf.Wrap(gier - gierVorher, -Mathf.Pi, Mathf.Pi); // Gier = 90 Grad - Winkel der Lage
        var versatz = hintenVorher - (pose.Mitte + Drehen(hinten - pose.Mitte, dreh));
        if (versatz.Length() < 0.02f && Math.Abs(dreh) < 0.01f) return;
        // Weit weg (z. B. nach dem Laden eines Spielstands auf kurzen Wegen der Greybox: die einfache Lage am Markt liegt bis 37 m neben dem Halt des Plans):
        // ein Gleiten über so viele Meter sähe schlimmer aus als der eine Sprung; dort gilt der Plan sofort (wie bisher)
        if (versatz.Length() > KarrenUebergangHoechstens)
        {
            if (KarrenUmschaltLog) GD.Print(FormattableString.Invariant($"[karren] Sprung statt Übergang {wer}: {versatz.Length():F3} m, {Mathf.RadToDeg(dreh):F1} Grad"));
            return;
        }
        var gesamt = Math.Max(4f, 3f * versatz.Length() + 6f * Math.Abs(dreh));
        bild.Uebergang = (versatz, dreh, gesamt, gesamt);
        if (KarrenUmschaltLog) GD.Print(FormattableString.Invariant($"[karren] Übergang {wer}: {versatz.Length():F3} m, {Mathf.RadToDeg(dreh):F1} Grad über {gesamt:F1} m"));
    }

    /// <summary>Zeigt den Wagen in der Lage <paramref name="pose"/> seines Plans (bzw. am Hofplatz, auf dem er auf den Plan wartet): Zugpunkt, Achsen, Gespann.</summary>
    private void KarrenPlanlageZeigen(KarrenAnsicht bild, Karrenfreiraum fahrt, Karrenfreiraum.Pose pose)
    {
        var lauf = bild.Lauf!;
        var vorn = fahrt.Achse(pose);
        var hinten = vorn - pose.Wagen * (float)lauf.Radstand;
        var tier = vorn + pose.Vor * (float)lauf.Deichsel;
        lauf.Setzen(tier.X, tier.Y, pose.Tier.X, pose.Tier.Y);
        if (bild.Vorderwagen is { } schemel) schemel.Rotation = new Vector3(0, pose.Knick, 0);
        bild.Wurzel.Position = AufFuss(new Vector3(hinten.X, 0, hinten.Y), waten: false);
        bild.Wurzel.Rotation = new Vector3(0, Mathf.Atan2(pose.Wagen.X, pose.Wagen.Y), 0);
        KarrenAusbringen(bild, Vector3.Zero);
    }

    /// <summary>Für die Messung des Umschaltens (--karrenumschaltlog=1): Güte jedes Anschlusses im Log.</summary>
    private static readonly bool KarrenUmschaltLog = OS.GetCmdlineUserArgs().Contains("--karrenumschaltlog=1");

    /// <summary>
    /// KW-11 (Nutzer KW-4: „erst fertig bauen“): Solange die Gruppenplanung im Hintergrund rechnet, wartet der Wagen dort, wo ihn sein Plan abholt, statt die einfache
    /// Fahrt zu zeigen (beim Umschalten sprang er sonst: am Hof 4 m, am Markt 5 m und 177 Grad).
    /// <paramref name="amHof"/>: am Hof bzw. vor der Abfahrt; er steht auf seinem eigenen Hofplatz genau in der Lage, in der der Plan beginnt
    /// (<see cref="Karrenfreiraum.Hofstellung"/>, Plätze wie in <see cref="KarrenGruppe"/>). <paramref name="stehen"/>: am Markt (Halt, Verkauf, Beginn der
    /// Rückfahrt); er bleibt in der zuletzt gezeigten Lage stehen. Danach schließt der Plan an diese Lage an (<see cref="Karrenfreiraum.Anschliessen"/>).
    /// Sonst false: die einfache Fahrt wie bisher (neu, unbeobachtet, unterwegs, kurze Wege).
    /// </summary>
    private bool KarrenWarten(int nummer, BetriebsAnsicht ansicht, KarrenAnsicht bild, Vector3[] weg, List<string> typen, float wende, bool amHof, bool stehen)
    {
        if (amHof && bild.Lauf is { } lauf)
        {
            var arten = string.Join('|', typen);
            if (bild.Hofwarten is not { } w || w.Weg != weg || w.Arten != arten || w.Nummer != nummer)
            {
                var frei = new Karrenfreiraum(lauf);
                var (achse, hoefe) = KarrenHofPlaetze(ansicht, weg, typen, i => i == nummer ? lauf.Radstand : _karren.TryGetValue(ansicht.Betrieb.Karren[i], out var a) && a.Lauf is { } l ? l.Radstand : 0);
                var punkte = Array.ConvertAll(weg, p => new System.Numerics.Vector2(p.X, p.Z));
                var lage = frei.Hofstellung(punkte, new(achse.X, achse.Z), new(hoefe[nummer].X, hoefe[nummer].Z), wende, KarrenHaltRueckstand(typen, 0));
                bild.Hofwarten = w = (weg, arten, nummer, frei, lage);
            }
            if (w.Lage is { } pose)
            {
                bild.Freiraum = null;
                bild.Platz = (w.Frei, pose);
                bild.Wurzel.Visible = true; // KW-12: auf dem Hofplatz beginnt der Plan genau, der Wagen ist zu sehen
                KarrenPlanlageZeigen(bild, w.Frei, pose);
                bild.Wartet = true;
                bild.Meter = 0;
                bild.WegRef = weg;
                bild.AufWeg = false;
                bild.ZumMarkt = true;
                return true;
            }
        }
        if (!stehen) return false;
        // am Markt: stehen bleiben (Lage, Gespann und Begleiter wie im letzten Bild)
        bild.Wartet = true;
        return true;
    }

    /// <summary>Hofplätze der Reihe (Fahrtrichtung aus dem Hof und Ort jedes Wagens), wie sie die Gruppenplanung bekommt; <paramref name="radstand"/> je Wagen (Drehschemel stehen weiter vorn).</summary>
    private (Vector3 Achse, Vector3[] Hoefe) KarrenHofPlaetze(BetriebsAnsicht ansicht, Vector3[] weg, List<string> typen, Func<int, double> radstand)
    {
        int anzahl = typen.Count;
        var achse = (weg[1] - weg[0]).Normalized();
        var hoefe = new Vector3[anzahl];
        if (ansicht.KarrenReihe is { } reihe)
        {
            // In der Greybox ist das erste Stück nur wenige Zentimeter lang
            // und verläuft fast parallel zur Hofreihe. Zum Rangieren dort
            // rechtwinklig aus den Buchten fahren, vom Gebäude weg.
            var normal = new Vector3(-reihe.Z, 0, reihe.X).Normalized();
            if (Karrenfreiraum.AusBuchten(new(reihe.X, reihe.Z), new(achse.X, achse.Z)))
                achse = normal.Dot(ansicht.Hof - ansicht.Mitte) < 0 ? -normal : normal;
            // Das Heck zeigt auf das Modell (die Erzhalde der Greybox; KW-13 auch ohne Buchten: Die Großen standen an der Grube am Silberberg
            // bis 1,1 m in den Steinhaufen). Die Reihe rückt auf dem Weg vor, bis die Hecke frei sind; vom vorderen Drehpunkt bis zum Heck zählt
            // beim Drehschemel zusätzlich der Radstand. Je Weg und Karrenarten einmal gerechnet.
            var schluessel = (weg, string.Join('|', typen));
            if (!ansicht.KarrenReiheVersatz.TryGetValue(schluessel, out var versatz))
            {
                var rechts = new Vector3(-achse.Z, 0, achse.X);
                var quer = Enumerable.Range(0, anzahl).Select(i => (i - (anzahl - 1) / 2f) * reihe.Dot(rechts)).ToArray();
                ansicht.KarrenReiheVersatz[schluessel] = versatz = KarrenHofVersatz(typen, quer, KarrenHofHindernisse(ansicht, ansicht.Hof, achse, rechts));
                if (KarrenHofLog) GD.Print($"[karrenhof] {ansicht.Betrieb.Name}: Reihe {schluessel.Item2}, Versatz {versatz:0.00} m");
            }
            for (int i = 0; i < anzahl; i++)
                hoefe[i] = ansicht.Hof + (versatz > 0 ? achse * Math.Min(KarrenHofVersatzMax, versatz + (float)radstand(i)) : Vector3.Zero)
                    + reihe * (i - (anzahl - 1) / 2f);
        }
        else
        {
            var lage = KarrenHofLage(ansicht, weg, typen);
            achse = lage.Achse;
            for (int i = 0; i < anzahl; i++)
                hoefe[i] = weg[0] + lage.Achse * lage.Versatz + new Vector3(-lage.Achse.Z, 0, lage.Achse.X) * lage.Quer[i];
        }
        return (achse, hoefe);
    }

    /// <summary>Die gemeinsam geplante Reihe eines Betriebs (KW-7): Weg, Karrenarten und Umfeld, für die sie gilt, und welche Wagen ihren Plan schon haben.</summary>
    private sealed record KarrenGruppenplan(Vector3[] Weg, string Arten, List<Marktflaeche.Rechteck> Umfeld, Karrenfreiraum[] Plan, bool[] Vergeben);
    private readonly Dictionary<Betrieb, KarrenGruppenplan> _karrenGruppen = new();
    /// <summary>Eine Gruppenplanung, die im Hintergrund rechnet (KW-9): wofür sie gilt und ihr Ergebnis (Plan, Prüfgrund, Rechenzeit in ms).</summary>
    private sealed record KarrenPlanauftrag(Vector3[] Weg, string Arten, List<Marktflaeche.Rechteck> Umfeld,
        System.Threading.Tasks.Task<(Karrenfreiraum[] Plan, string Grund, double Ms)> Aufgabe);
    private readonly Dictionary<Betrieb, KarrenPlanauftrag> _karrenPlanung = new();

    /// <summary>
    /// Plan des Wagens <paramref name="nummer"/> aus der Gruppenplanung (KW-7, Nutzer: „erst fertig bauen“): Alle Wagen des Betriebs werden zusammen über
    /// <see cref="Karrenfreiraum.GruppePlanen"/> geplant (rollend mit Wende, sonst mit der Umfahrt aus dem Karrennetz, Drehschemel-Reihen zuletzt mit der alten Fahrt)
    /// und mit der Probefahrt geprüft. Die übrigen Wagen holen ihren Plan aus derselben Planung; Wagen, die noch kein Bild haben, werden dafür vorab angelegt.
    /// <para>
    /// Die Planung dauert bis zu einigen Sekunden und läuft deshalb in einem Hintergrundfaden (KW-9); bis sie fertig ist, liefert diese Abfrage null und der Wagen
    /// fährt die einfache Fahrt am Weg. Das ist zulässig, weil der Plan reine Darstellung ist: <see cref="Karrenfreiraum"/> liegt in <c>game/</c>, der Kern kennt ihn
    /// nicht, und die Karren-Darstellung schickt keine Befehle an den Kern (Ankunft, Ladung und Zeit rechnet der Kern selbst). Es rechnet immer nur eine
    /// Planung zugleich (die Messzähler in Karrenfreiraum sind statisch), und der Hintergrundfaden fasst keine Godot-Objekte an: Höfe, Läufe und Umweg
    /// werden vorher im Hauptfaden gelesen.
    /// </para>
    /// </summary>
    private Karrenfreiraum? KarrenGruppe(int nummer, BetriebsAnsicht ansicht, KarrenAnsicht bild, Vector3[] weg, List<string> typen, float laenge, float wende,
        List<Marktflaeche.Rechteck> umfeld, string arten)
    {
        var betrieb = ansicht.Betrieb;
        if (_karrenPlanung.TryGetValue(betrieb, out var auftrag))
        {
            if (!auftrag.Aufgabe.IsCompleted) return null;
            _karrenPlanung.Remove(betrieb);
            if (auftrag.Aufgabe.IsFaulted)
                GD.PushError($"[karren] Gruppenplanung {betrieb.Name} gescheitert: {auftrag.Aufgabe.Exception?.GetBaseException().Message}");
            else
            {
                var (fertig, grund, ms) = auftrag.Aufgabe.Result;
                GD.Print($"[karren] Gruppenplanung {betrieb.Name}: {fertig.Length} Wagen in {ms:0} ms (Hintergrund), {grund}");
                _karrenGruppen[betrieb] = new(auftrag.Weg, auftrag.Arten, auftrag.Umfeld, fertig, new bool[fertig.Length]);
            }
        }
        if (_karrenGruppen.TryGetValue(betrieb, out var gruppe) && gruppe.Weg == weg && gruppe.Arten == arten && gruppe.Umfeld == umfeld &&
            nummer < gruppe.Plan.Length && !gruppe.Vergeben[nummer])
        {
            gruppe.Vergeben[nummer] = true;
            return gruppe.Plan[nummer];
        }
        // Nur eine Planung zugleich: die übrigen Betriebe warten ein paar Bilder
        foreach (var laufend in _karrenPlanung.Values)
            if (!laufend.Aufgabe.IsCompleted) return null;
        int anzahl = typen.Count;
        var laeufe = new Gespannlauf[anzahl];
        for (int i = 0; i < anzahl; i++)
        {
            if (i == nummer) { laeufe[i] = bild.Lauf!; continue; }
            var k = betrieb.Karren[i];
            if (!_karren.TryGetValue(k, out var a))
            {
                a = KarrenErzeugen(k, ansicht.Farbe, i);
                a.Wurzel.Position = ansicht.Hof;
                a.Vorab = true;
                _karren[k] = a;
            }
            laeufe[i] = a.Lauf ?? bild.Lauf!; // ohne Modell fährt der Wagen nicht über den Freiraum; seine Maße zählen dann nicht
        }
        var punkte = Array.ConvertAll(weg, p => new System.Numerics.Vector2(p.X, p.Z));
        var (achse, hoefe) = KarrenHofPlaetze(ansicht, weg, typen, i => laeufe[i].Radstand);
        var spur = ansicht.KarrenReihe is null ? KarrenSpur : 0;
        System.Numerics.Vector2? nachbar = ansicht.KarrenReihe is { } achsabstand ? new(achsabstand.X, achsabstand.Z) : null;
        var hinten = KarrenHaltRueckstand(typen, 0);
        var umweg = _wirtschaft?.Karrenverlauf(betrieb) is { Count: >= 3 } kernweg ? Karrenfreiraum.UmwegAus(_wirtschaft.Karrennetz, kernweg, punkte) : null;
        var typenFest = typen.ToArray();
        var hofAchse = new System.Numerics.Vector2(achse.X, achse.Z);
        var hofPunkte = Array.ConvertAll(hoefe, h => new System.Numerics.Vector2(h.X, h.Z));
        var planUmfeld = Karrenfreiraum.OhneEigenenHof(umfeld, hofPunkte, new(ansicht.Mitte.X, ansicht.Mitte.Z)); // KW-12: ohne das eigene Gebäude (um Hof oder Mitte)
        var aufgabe = System.Threading.Tasks.Task.Run(() =>
        {
            var uhr = System.Diagnostics.Stopwatch.StartNew();
            var plan = Karrenfreiraum.GruppePlanen(anzahl, i => new Karrenfreiraum(laeufe[i]), (k, i, park, stufe, u, rollt) =>
                    k.Planen(punkte, spur, hofAchse, hofPunkte[i], wende, KarrenHaltRueckstand(typenFest, i), hinten, planUmfeld, park, nachbar, stufe, u, rollt),
                umweg, typenFest, laenge, wende);
            return (plan, Karrenfreiraum.Pruefgrund is { } g ? g + "; " + Karrenfreiraum.ErstesProbebild : "rollend", uhr.Elapsed.TotalMilliseconds);
        });
        _karrenPlanung[betrieb] = new(weg, arten, umfeld, aufgabe);
        return null;
    }

    /// <summary>
    /// Setzt den Karren an den Zugpunkt <paramref name="ziel"/> mit Blick auf <paramref name="blick"/>: Schleppkurve (Gespannlauf.cs: Zugtier am Weg, Wagen hängt nach),
    /// Boden, Nicken am Hang und das Gespann. <paramref name="setzen"/>: gleich dort (neu, am Hof, unbeobachtet), sonst folgt das Gespann der Kurve.
    /// </summary>
    private void KarrenPoseSetzen(KarrenAnsicht gezeigt, Vector3 ziel, Vector3 blick, bool setzen, bool imBild, double delta)
    {
        var sim = _simulation!;
        var knoten = gezeigt.Wurzel;
        // Auf Gelände fährt der Karren auf dem Boden (Stadtansicht.Gelaende.cs)
        ziel = AufFuss(ziel, waten: false); // Karren waten nicht (nur Figuren)
        // Das Ziel wandert dank des Minuten-Bruchteils schon stetig. Das kurze Hinterhergleiten
        // fängt nur noch echte Sprünge ab (Abfahrt vom Hof, Ankunft, Tempowechsel).
        // Schleppkurve (Gespannlauf.cs): ziel ist jetzt der Zugpunkt. Das Tier läuft den Weg, der Wagen hängt an der Deichsel und folgt nach der Traktrix, ohne
        // Glättung nach Bildzeit: gleiches Bild bei 30 und 144 Bildern. Am Hof, unbeobachtet oder neu steht das Gespann gestreckt hinter dem Zugpunkt.
        var quer = Vector3.Zero;
        gezeigt.Freiraum = null;
        gezeigt.Platz = null;
        gezeigt.Wartet = false;
        gezeigt.Neuplanung = false;
        gezeigt.Uebergang = null;
        var fahrtRichtung = blick - ziel;
        fahrtRichtung.Y = 0;
        if (gezeigt.Lauf is { } lauf && fahrtRichtung.LengthSquared() > 1e-6f)
        {
            var sekunden = sim.Takt.IstPausiert ? 0.0 : delta;
            if (!imBild || setzen || KarrenStarr) lauf.Setzen(ziel.X, ziel.Z, fahrtRichtung.X, fahrtRichtung.Z);
            else
            {
                var t0 = KarrenKurveStart();
                lauf.Weiter(ziel.X, ziel.Z, fahrtRichtung.X, fahrtRichtung.Z, sekunden * Math.Max(gezeigt.Tempo, 1f) * 2.5); // Wenden und Aufholen: das Tier trabt
                KarrenKurveMessen(t0);
            }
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
            var (qx, qz) = lauf.Wendeversatz();
            quer = new Vector3((float)qx, 0, (float)qz);
            knoten.Position = AufFuss(achse + quer, waten: false);
            knoten.Rotation = new Vector3(0, gier, 0); // das Nicken kommt gleich
        }
        else
        {
            knoten.Position = AufFuss(ziel, waten: false);
            if (fahrtRichtung.LengthSquared() > 1e-6f) knoten.Rotation = new Vector3(0, Mathf.Atan2(fahrtRichtung.X, fahrtRichtung.Z), 0);
        }
        KarrenAusbringen(gezeigt, quer);
    }

    private void KarrenAusbringen(KarrenAnsicht gezeigt, Vector3 quer)
    {
        var knoten = gezeigt.Wurzel;
        if (BodenBewegt) // am Hang nickt der Karren mit dem Gefälle (3 m vor und hinter der Achse)
        {
            var vorne = new Vector3(Mathf.Sin(knoten.Rotation.Y), 0, Mathf.Cos(knoten.Rotation.Y));
            var (vorn, hinten) = (FahrHoehe(knoten.Position.X + vorne.X * 1.5f, knoten.Position.Z + vorne.Z * 1.5f), FahrHoehe(knoten.Position.X - vorne.X * 1.5f, knoten.Position.Z - vorne.Z * 1.5f)); // Brücken und Fähren tragen
            var nick = -Mathf.Atan2(vorn - hinten, 3f);
            knoten.Rotation = new Vector3(nick, knoten.Rotation.Y, 0);
        }
        KarrenGespannSetzen(gezeigt, quer);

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
            .Any(v => v.Art == Vorfallart.Ueberfall && v.Erfolg && v.Karren == karren.Name && v.Betrieb == karren.Heimat.Name);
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
        var kern = zumHafen ? w.FahrzeitZumHafen(betrieb, karren.Typ, true) ?? 0 : w.Fahrzeit(betrieb, karren.Typ, true);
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
    private readonly Dictionary<(Betrieb, string, bool), (Fahrprofil Hin, Fahrprofil Zurueck)> _zugprofile = new();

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
        if (_zugprofile.TryGetValue((betrieb, karren.Typ, zumHafen), out var bekannt)) return bekannt;
        var laenge = WegLaenge(KarrenWeg(ansicht, zumHafen)); // bis zum Halt am Pflasterrand bzw. vor dem Hafen
        var meterJeMinute = Gehtempo.MeterJeSpielminute(karren.Daten.Tempo > 0 ? karren.Daten.Tempo : 1,
            _simulation?.Takt.RundenDauerSekunden ?? Reichsgilde.Core.Zeit.Taktgeber.StandardRundenDauerSekunden); // ohne Tempo: 1 m/s
        if (_wirtschaft is not { } w)
            return (new Fahrprofil(Karrentempo.Stuecke(null, _ => 1, 0, 0), laenge, meterJeMinute), new Fahrprofil(Karrentempo.Stuecke(null, _ => 1, 0, 0), laenge, meterJeMinute));
        var fahrten = zumHafen ? w.FahrtenZumHafen(betrieb) : w.Fahrten(betrieb);
        var wasser = w.Wasserhalt; // wie der Kern: Furten (ab Datenversion 65 auf jedem Weg) und Fähren
        Fahrprofil Profil(IReadOnlyList<Reichsgilde.Core.Bauen.Fahrtstueck>? fahrt) =>
            new(Karrentempo.Stuecke(fahrt, w.Zeitfaktor, wasser?.FurtMinuten ?? 0, wasser?.FaehreMinuten ?? 0), laenge, meterJeMinute);
        var profile = (Profil(fahrten?.Hin), Profil(fahrten?.Zurueck));
        KarrenfahrtMelden(betrieb, karren, ansicht, laenge, fahrten, w, profile.Item1, zumHafen);
        if (fahrten is not null || w.Karte is null) _zugprofile[(betrieb, karren.Typ, zumHafen)] = profile; // ohne Platz noch nicht merken: er kann kommen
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
    private void KarrenGespannSetzen(KarrenAnsicht k, Vector3 quer)
    {
        if (k.Lauf is not { } lauf) return;
        var kurs = GespannKurs(k, lauf); // Schere/Mittelbaum: das Gespann geht in Richtung der Deichsel
        var zug = new Vector3((float)lauf.ZugX, 0, (float)lauf.ZugZ) + quer;
        var planbild = k.Freiraum is { Bild: { } pose0 } frei0 ? (frei0, pose0) : k.Platz;
        if (planbild is { } pb)
        {
            var (frei, pose) = pb;
            var ort = frei.Achse(pose) + pose.Vor * (float)lauf.Deichsel;
            zug = new Vector3(ort.X, 0, ort.Y);
            kurs = new Vector3(pose.Tier.X, 0, pose.Tier.Y);
            k.GespannDeichsel = new Vector3(pose.Vor.X, 0, pose.Vor.Y);
        }
        else k.GespannDeichsel = kurs;
        zug = AufFuss(zug);
        (k.GespannZug, k.GespannRichtung) = (zug, kurs); // für die Begleiter (Stadtansicht.Begleitschutz.cs): dieselbe Bahn wie das Gespann, auch beim Wenden
        var basis = new Basis(Vector3.Up, Mathf.Atan2(kurs.X, kurs.Z));
        if (BodenBewegt) // am Hang nickt auch das Tier (1,2 m vor und hinter dem Zugpunkt)
        {
            var (vorn, hinten) = (FahrHoehe(zug.X + kurs.X * 1.2f, zug.Z + kurs.Z * 1.2f), FahrHoehe(zug.X - kurs.X * 1.2f, zug.Z - kurs.Z * 1.2f));
            basis = basis * new Basis(Vector3.Right, -Mathf.Atan2(vorn - hinten, 2.4f));
        }
        var welt = GlobalTransform;
        // Der Ring bleibt am Querholz, das Tier schaut in Laufrichtung.
        var geschirr = planbild is { } pg ? new Basis(Vector3.Up, Mathf.Atan2(pg.Item2.Vor.X, pg.Item2.Vor.Y)) : basis;
        foreach (var tier in k.Tiere)
            tier.Halter.GlobalTransform = welt * new Transform3D(basis, zug + geschirr * tier.ZugVersatz);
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
