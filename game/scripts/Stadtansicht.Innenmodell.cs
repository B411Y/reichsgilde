using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

namespace Reichsgilde;

/// <summary>
/// Innenräume aus Blender-Modellen – elfter Teil der <c>partial class Stadtansicht</c> (PR #152).
///
/// Ein Beruf bekommt seinen Innenraum, indem <see cref="InnenModellDatei"/> eine Datei nennt (Schmied: <c>schmied_innen.glb</c>, Tischler:
/// <c>tischler_innen.glb</c>, Steinmetz: <c>steinmetz_innen.glb</c>, Alchimist: <c>alchimist_innen.glb</c>, Parfumeur: <c>parfumeur_innen.glb</c>, Wirt: <c>wirt_innen.glb</c>, Prediger: <c>prediger_innen.glb</c>, Dieb: <c>dieb_innen.glb</c>, Gardist: <c>gardist_innen.glb</c>, Geldleiher: <c>geldleiher_innen.glb</c>). Alles Weitere liest dieses Gerüst aus den Knotennamen des Modells (Verträge: <c>docs/bereiche/darstellung.md</c>):
/// <list type="bullet">
/// <item><c>Raum_Werk</c>, <c>Raum_Lager</c>, <c>Raum_Saege</c>, <c>Raum_Huette</c>, <c>Raum_Laden</c>, <c>Raum_Turm</c>, <c>Raum_Pavillon</c>, <c>Raum_Kueche</c>, <c>Raum_Saal</c>, <c>Raum_Kirche</c>, <c>Raum_Skriptorium</c>, <c>Raum_Schatzkammer</c>, <c>Raum_Schlafboden</c>, <c>Raum_Gildenhalle</c>, <c>Raum_Zelle</c>, <c>Raum_Uebung</c>, <c>Raum_Hauptmann</c>, <c>Raum_Pfand</c>, <c>Raum_Kontor</c>, <c>Raum_Empfang</c>, <c>Raum_Tresor</c> – die Räume (glTF-extras „stufe“ auf dem Raumknoten: erst ab dieser Betriebsstufe da,
/// so die Sägehalle des Tischlers, die Bauhütte des Steinmetzen und der Duftpavillon des Parfumeurs ab Stufe 3, siehe <see cref="ModellRaeume"/>); <c>Blick_&lt;Raum&gt;_&lt;0|L1|R1|O1|U1…&gt;</c> – feste Blickpunkte der Kamera (Stadtansicht.Innenkamera.cs)</item>
/// <item><b>Stufenregel:</b> jeder Knoten mit extras „stufe“ &gt; 1 ist erst ab dieser Betriebsstufe sichtbar (<see cref="ModellRaumDaten.StufenKnoten"/>); ausgenommen sind die Anker mit eigener Regel
/// (<c>Arbeit_</c>, <c>Werkstueck_</c>, <c>Licht_</c>, <c>Dampf_</c>, <c>Auslage_</c>, <c>Blick_</c>), die ihre Stufe selbst auswerten</item>
/// <item><c>Stufe1</c>–<c>Stufe3</c> – Ausstattung der Betriebsstufe (genau eine sichtbar); <c>Einrichtung_&lt;Kennung&gt;</c> – gekaufte Einrichtung (erst nach dem Kauf sichtbar)</item>
/// <item><c>Bedienung_&lt;Tafel&gt;_&lt;Name&gt;</c> und <c>Tuer_&lt;von&gt;_&lt;nach&gt;</c> – anklickbare Gegenstände (Klickfläche aus dem Umriss des Netzes; eine Tür mit „stufe“ ist darunter unsichtbar und nicht anklickbar, extras „schild“ ersetzt ihren Namen unter der Maus)</item>
/// <item><c>Arbeit_&lt;n&gt;_&lt;Bewegung&gt;</c> – Arbeitsplätze (extras „requisit“: ersetzt die Werkzeuge der Bewegung, „keins“ = keine); <c>Werkstueck_&lt;n&gt;</c> – Stück in Arbeit; <c>Lager_&lt;n&gt;</c> – Stellplätze der Warenstapel; <c>Licht_&lt;n&gt;</c> – Lichter (extras „art“: Glut, Fenster, Lampe)</item>
/// <item><c>Spaene1</c>–<c>Spaene3</c> – Hobelspäne, höchstens einer sichtbar, nach der Arbeit des Tages; die Animation „Arbeit“ des Modells läuft als Schleife, solange gearbeitet wird</item>
/// <item><c>Werkstueck_&lt;n&gt;</c> mit Netzen aus dem Material „Fluessigkeit“ (Mörser, Kessel, Kolben): die Flüssigkeit selbst ist das Stück in Arbeit und hat die Farbe der Ware;
/// <c>Dampf_&lt;n&gt;</c> – Dampf über dem Gefäß, solange an seinem Arbeitsplatz gearbeitet wird; <c>Auslage_&lt;n&gt;</c> – Regalplätze im Laden, je Fertigware eine Reihe Flaschen und Tiegel nach dem Lager</item>
/// <item><c>Gast_&lt;n&gt;</c>, <c>Gast_Wuerfel_&lt;n&gt;</c>, <c>Gast_Stamm_&lt;n&gt;</c>, <c>Barde_1</c> – Sitzplätze der Gäste und Standort des Barden in der Schänke; wer dort sitzt, bestimmt die Gastwirtschaft des Kerns
/// (Stadtansicht.Innengaeste.cs); <c>Krug_&lt;n&gt;</c> – wo der Krug auf dem Tisch steht (den hält die Figur selbst, der Anker bleibt leer)</item>
/// <item><c>Glaeubig_&lt;n&gt;</c> (Sitzplätze auf den Bänken, Füllreihenfolge vorn → hinten), <c>Predigt_1</c> (Kanzel) und <c>Beichte_1</c> (Kniebank) – Plätze der Gläubigen und des Predigers im Kirchenschiff;
/// wer dort sitzt, steht und kniet, sagt das Kirchenwesen des Kerns (Stadtansicht.Innenglaeubige.cs)</item>
/// <item><c>Dieb_&lt;n&gt;</c> (Plätze nach Tätigkeit: Ueben, Planen, Zaehlen, Schleifen, Schlafen) und <c>Meister_1</c> (Thron in der Gildenhalle) – Plätze der Diebe im Versteck; auf ihnen stehen die echten Arbeiter,
/// wer daheim ist und was er tut, sagt das Diebeswesen des Kerns (Stadtansicht.Innendiebe.cs)</item>
/// <item><c>Wache_&lt;n&gt;</c> (Plätze nach Tätigkeit: Wuerfeln, Putzen, Schaerfen, Wachbuch, Schlafen, Fechten), <c>Hauptmann_1</c> (Befehligen, Stufe 3) und <c>Gefangen_&lt;n&gt;</c> (Arrestzelle) – Plätze der Wache im Wachhaus; auf den ersten
/// beiden stehen die echten Arbeiter, auf den Gefangenen die Taschendiebe, die die Wache gefasst hat (Stadtansicht.Innenwache.cs)</item>
/// <item><c>Schreiber_&lt;n&gt;</c> (Plätze nach Tätigkeit: Bedienen, Wiegen, Rechnen, Zaehlen, Hauptbuch) und <c>Kunde_&lt;Art&gt;_&lt;n&gt;</c> (Kaufmann, Buerger, Vornehm) – Plätze der Geldleihe in der Wechselstube; auf den Schreiberplätzen
/// stehen die echten Arbeiter, auf den Kundenplätzen Figuren nach der Abfrage des Kerns (Stadtansicht.Innenbank.cs)</item>
/// </list>
/// Der Raum folgt dem Kern: Stufe, Einrichtung, Glut, Arbeiter, Werkstücke und Warenstapel werden nur angefasst, wenn sich etwas geändert hat.
/// </summary>
public partial class Stadtansicht
{
    /// <summary>Welche Datei den Innenraum eines Werkstils stellt (null: noch der alte Raum aus Grundkörpern). Pro neuem Beruf eine Zeile mehr.</summary>
    private static string? InnenModellDatei(Werkstil stil, int stufe) => stil switch
    {
        Werkstil.Giesserei => Schmiedmodell.Innen(Modellstufe(stufe), _schmiedAlt), // alle drei Stufen: dieselbe Szene wie draußen (Schmiedmodell.cs)
        Werkstil.Tischlerei => "innen/tischler_innen",
        Werkstil.Maurerei => "innen/steinmetz_innen",
        Werkstil.Tinkturei => "innen/alchimist_innen",
        Werkstil.Siederei => "innen/parfumeur_innen",
        Werkstil.Schaenke => "innen/wirt_innen",
        Werkstil.Kirche => "innen/prediger_innen",
        Werkstil.Diebesnest => "innen/dieb_innen",
        Werkstil.Wache => "innen/gardist_innen",
        Werkstil.Bank => "innen/geldleiher_innen",
        _ => null,
    };

    /// <summary>
    /// Die Räume, die ein Innenmodell haben kann, in der Reihenfolge der Raumleiste: Kennung, Schlüssel im Knotennamen (<c>Raum_&lt;Schlüssel&gt;</c>, <c>Blick_&lt;Schlüssel&gt;_…</c>,
    /// <c>Tuer_&lt;von&gt;_&lt;nach&gt;</c>), Name in der Leiste und ab welcher Betriebsstufe es den Raum gibt, wenn die extras „stufe“ am Raumknoten fehlen.
    /// Hat das Modell einen Raum nicht (keine Blickpunkte), fehlt er einfach. Ein weiterer Raum ist eine Zeile hier, eine Kennung in <c>Stadtansicht.Raeume.cs</c> und ein Satz in <see cref="InnenText"/>.
    /// </summary>
    private static (string Kennung, string Schluessel, string Name, int Vorgabe)[] ModellRaeume(Werkstil stil) => new[]
    {
        (RaumKirche, "Kirche", "Kirchenschiff", 1),
        (RaumWerk, "Werk", stil switch { Werkstil.Kirche => "Sakristei", Werkstil.Diebesnest => "Diebesstube", _ => WerkraumName(stil) }, 1),
        (RaumKueche, "Kueche", "Küche", 1),
        (RaumLager, "Lager", stil switch { Werkstil.Schaenke => "Fasskeller", Werkstil.Kirche => "Krypta", Werkstil.Diebesnest => "Beutekeller", Werkstil.Wache => "Waffenkammer", Werkstil.Bank => "Tresorgewölbe", _ => "Lager" }, 1),
        (RaumPfand, "Pfand", "Pfandkammer", 1),
        (RaumZelle, "Zelle", "Arrestzelle", 1),
        (RaumUebung, "Uebung", "Übungshalle", 2),
        (RaumHauptmann, "Hauptmann", "Hauptmannsstube", 3),
        (RaumBankkontor, "Kontor", "Kontor", 2),
        (RaumEmpfang, "Empfang", "Empfang", 3),
        (RaumTresor, "Tresor", "Tresorturm", 3),
        (RaumSaege, "Saege", "Sägehalle", 3),
        (RaumHuette, "Huette", "Bauhütte", 3),
        (RaumLaden, "Laden", "Laden", 2),
        (RaumTurm, "Turm", "Laborturm", 3),
        (RaumPavillon, "Pavillon", "Duftpavillon", 3),
        (RaumSaal, "Saal", "Saal", 3),
        (RaumSkriptorium, "Skriptorium", "Skriptorium", 2),
        (RaumSchatzkammer, "Schatzkammer", "Schatzkammer", 3),
        (RaumSchlafboden, "Schlafboden", "Schlafboden", 2),
        (RaumGildenhalle, "Gildenhalle", "Gildenhalle", 3),
    };

    /// <summary>
    /// Die Kennung des Raums zu einem Raumschlüssel des Modells: <c>"raum:" + Schlüssel</c> in Kleinbuchstaben. Ausnahme „Kontor“: Das Kontor des Hauses (Kassen, Familie, <see cref="RaumKontor"/>) gibt es in
    /// jeder Werkstatt schon; das Kontor der Geldleihe mit dem Hauptbuch heißt darum <see cref="RaumBankkontor"/>.
    /// </summary>
    private static string RaumKennungVon(string schluessel) => schluessel == "Kontor" ? RaumBankkontor : "raum:" + schluessel.ToLowerInvariant();

    /// <summary>
    /// Sekunden einer Schleife, in der die Figur eines Arbeitsplatzes mit den bewegten Teilen des Raums (Animation „Arbeit“) läuft – nur dort, wo ein Teil der Maschine
    /// der Hand oder dem Fuß der Figur folgt (Werkstil, Bewegung des Platzes). Alles andere (Hobeln, die Handsäge am Sägebock …) läuft mit eigener Startphase und Laune-Tempo.
    /// Der Wert ist die Dauer der Bewegung in Blender (<c>BEWEGUNGEN</c> in <c>figuren.py</c>), nach der das Modell seine Teile gebaut hat.
    /// </summary>
    private static readonly Dictionary<(Werkstil, string), double> RaumTakt = new()
    {
        [(Werkstil.Tischlerei, "Drechseln")] = 1.0,  // Fuß am Pedal der Wippdrehbank
        [(Werkstil.Tischlerei, "Gatter")] = 2.0,     // Stamm nachschieben, der Rahmen der Gattersäge geht mit
        [(Werkstil.Maurerei, "Saegen")] = 1.0,       // die rechte Hand führt den Rahmen der Steinsäge
        [(Werkstil.Maurerei, "Schleifen")] = 1.2,    // der Fuß tritt den Tritt, die Kurbel dreht den Schleifstein
        [(Werkstil.Siederei, "Pressen")] = 3.0,      // die Hände liegen am Querhebel, die Spindel der Presse dreht genau nach der Bewegung
        [(Werkstil.Schaenke, "Zapfen")] = 4.0,       // Hahn und Strahl in der Animation „Arbeit“ folgen der Linken des Zapfers
        [(Werkstil.Kirche, "Schoepfen")] = 4.0,      // die Tropfen aus dem Sieb fallen, wenn die Figur es zum Abtropfen hält
        [(Werkstil.Bank, "Wiegen")] = 4.0,           // die Waage am Wiegetisch (Platz Schreiber_5) schwingt genau einmal je Wiegen des Schreibers (Plätze Schreiber_<n>, Stadtansicht.Innenbank.cs)
        [(Werkstil.Wache, "Schleifen")] = 1.2,       // ebenso am Tretschleifbock der Wachstube (Plätze Wache_<n>, Stadtansicht.Innenwache.cs)
        [(Werkstil.Diebesnest, "Schleifen")] = 1.2,  // der Schleifstein im Raum dreht sich genau einmal je Schleife des Messerschleifers (Plätze Dieb_<n>, Stadtansicht.Innendiebe.cs)
    };

    /// <summary>Mit so vielen Kisten steht ein volles Lager einer Ware (Höhe der Warenstapel).</summary>
    private const int StapelHoehe = 5;

    /// <summary>Anklickbarer Gegenstand: seine Klickfläche ist nur aktiv, solange <see cref="Knoten"/> im Bild steht (selbst sichtbar, ebenso Stufe, Raum und Elternknoten).</summary>
    private sealed class ModellKlick
    {
        public required CollisionShape3D Form { get; init; }
        public required Node3D Knoten { get; init; }
    }

    /// <summary>Ein Arbeitsplatz des Modells (<c>Arbeit_&lt;n&gt;_&lt;Bewegung&gt;</c>) und sein Werkstück.</summary>
    private sealed class ModellPlatz
    {
        public required int Nr { get; init; }
        public required string Bewegung { get; init; }
        public required Node3D Anker { get; init; }
        public int AbStufe { get; init; } = 1;
        /// <summary>Schlüssel des Raums, in dem der Platz liegt („Werk“, „Saege“ …; leer: unter keinem Raumknoten).</summary>
        public string Raum { get; init; } = "";
        /// <summary>Werkzeuge der Figur an diesem Platz statt derer der Bewegung (extras „requisit“; leer: keine), null: die der Bewegung.</summary>
        public string[]? Werkzeug { get; init; }
        /// <summary>&gt; 0: Die Figur läuft im Takt des Raums, so viele Sekunden dauert ihre Schleife (<see cref="RaumTakt"/>); 0: eigene Phase.</summary>
        public double Takt { get; init; }
        public Node3D? WerkstueckAnker { get; set; }
        /// <summary>Das Stück in Arbeit: ein Modell oder ein grauer Quader als Kind des Ankers, oder – hat <c>Werkstueck_&lt;n&gt;</c> Netze mit dem Material „Fluessigkeit“ – der Anker selbst (samt Blasen, Tropfen).</summary>
        public Node3D? Werkstueck { get; set; }
        /// <summary>Das Material des Stücks (Quader oder Flüssigkeit; eigene Kopie je Platz), das die Farbe der Ware trägt.</summary>
        public StandardMaterial3D? WerkstueckStoff { get; set; }
        public MeshInstance3D? Platte { get; set; }
        public Dictionary<string, Node3D?> Formen { get; } = new();
    }

    /// <summary>Dampf über einem Gefäß (Knoten <c>Dampf_&lt;n&gt;</c>): steigt auf, solange am zugehörigen Arbeitsplatz gearbeitet wird.</summary>
    private sealed class DampfQuelle
    {
        public required CpuParticles3D Teilchen { get; init; }
        public required int AbStufe { get; init; }
        /// <summary>Der Arbeitsplatz, dessen Werkstück neben der Quelle liegt (der Dampf steht über dem Kessel, dem Kolben, dem Athanor); null: Dampf bei jeder Arbeit des Hauses.</summary>
        public ModellPlatz? Platz { get; init; }
    }

    /// <summary>Ein Platz im Regal des Ladens (<c>Auslage_&lt;n&gt;</c>): eine Reihe Tiegel und Flaschen einer Fertigware.</summary>
    private sealed class AuslagePlatz
    {
        public required Node3D Anker { get; init; }
        public required Node3D[] Gefaesse { get; init; }
        public required List<MeshInstance3D> Farbteile { get; init; }
        public required StandardMaterial3D Stoff { get; init; }
        public required CollisionShape3D Klick { get; init; }
        public required Label3D Schild { get; init; }
        public string Ware { get; set; } = "";
        public string Stand { get; set; } = "";
    }

    private sealed class ModellArbeiter
    {
        public required int Nummer { get; init; }
        public required Figur Figur { get; init; }
        public required Node3D Halter { get; init; }
        public required ModellPlatz Platz { get; init; }
        public required CollisionShape3D Klick { get; init; }
        /// <summary>Goldener Ring auf dem Boden: zeigt, wer ausgewählt ist (die helle Schicht der Figur allein fällt im dunklen Raum kaum auf).</summary>
        public required MeshInstance3D Ring { get; init; }
        /// <summary>Volk und Geschlecht der Figur: Daran hängt, wohin der Zuggriff am Blasebalg der Schmiede kommt.</summary>
        public required Volk Volk { get; init; }
        public required bool Frau { get; init; }
        public string Bewegung { get; set; } = "";
    }

    private sealed class LagerStapel
    {
        public required Node3D Wurzel { get; init; }
        public required MeshInstance3D[] Kisten { get; init; }
        public required Warenbehaelter Behaelter { get; init; }
        public required Label3D Schild { get; init; }
        public required CollisionShape3D Klick { get; init; }
        public required StaticBody3D Koerper { get; init; }
        public string Ware { get; set; } = "";
        public string Stand { get; set; } = "";
    }

    /// <summary>Wie ein Licht des Modells leuchtet (extras „art“): Glut flackert orange bei der Arbeit, Fenster werfen Tageslicht, Lampen leuchten warm und gleichmäßig, solange gearbeitet wird.</summary>
    private enum LichtArt { Fenster, Glut, Lampe }

    /// <summary>Was die Animation „Arbeit“ des Raums gerade tut: in Ruhelage (Zeit 0, nichts wird gearbeitet), Schleife oder bei Spielpause an der Stelle angehalten.</summary>
    private enum AnimationStand { Ruht, Laeuft, Haelt }

    /// <summary>Alles, was ein Modellraum an Knoten und Zustand braucht (je Betrieb).</summary>
    private sealed class ModellRaumDaten
    {
        public required Node3D Wurzel { get; init; }
        public List<StandardMaterial3D> Glut { get; } = new();
        /// <summary>Das Horn der Laternen im Raum (eigene Kopien, Stadtansicht.Feuer.cs): ein sanfter Schein, solange die Flamme brennt.</summary>
        public List<StandardMaterial3D> Laternenglas { get; } = new();
        /// <summary>Die Hornscheiben der Raumlaterne (<see cref="RaumlaterneBauen"/>): innen und außen je ein Stoff, für alle Laternen des Raums.</summary>
        public List<StandardMaterial3D> Laternenhorn { get; } = new();
        public float GlutAn { get; set; } = 2.5f;
        public List<StandardMaterial3D> Hausfarben { get; } = new();
        /// <summary>Flächen, die im Raum die Reliefbibliothek bekommen (<see cref="Innenflaeche.Stoff"/>, Schmiede Stufe 1).</summary>
        public List<(MeshInstance3D Teil, int Flaeche, Reliefstoff Regel)> Reliefflaechen { get; } = new();
        /// <summary>Ihr gemeinsames Netz, einmal je Raum gebaut (Stadtansicht.Oberflaechendetails.cs).</summary>
        public Innenmauer? Innenmauer { get; set; }
        public Node3D?[] Stufen { get; } = new Node3D?[4];
        public Dictionary<string, Node3D> Einrichtung { get; } = new();
        /// <summary>Feste Teile, die eine gekaufte Einrichtung ersetzt (Holztür, kleiner Blasebalg; <see cref="Schmiedmodell.ErsetztDurch"/>): Knoten und Kennung der Einrichtung.</summary>
        public List<(Node3D Knoten, string Kennung)> Ersetzt { get; } = new();
        public Dictionary<string, List<Blickpunkt>> Blicke { get; } = new();
        public List<ModellPlatz> Plaetze { get; } = new();
        public List<Node3D> Lagerplaetze { get; } = new();
        /// <summary>Die Anker der Regalplätze im Laden (<c>Auslage_&lt;n&gt;</c>, nach Nummer) und was darauf steht (je Platz eine Fertigware, gebaut beim ersten Stück im Lager).</summary>
        public List<Node3D> Auslageplaetze { get; } = new();
        public List<AuslagePlatz?> Auslagen { get; } = new();
        /// <summary>Dampf über Kessel, Kolben und Athanor; sein Material (ein weicher Fleck, im Raum nach der Tageshelligkeit getönt).</summary>
        public List<DampfQuelle> Dampf { get; } = new();
        public List<Node3D> DampfAnker { get; } = new();
        /// <summary>Die Sitzplätze der Gäste (<c>Gast_&lt;n&gt;</c>, <c>Gast_Wuerfel_&lt;n&gt;</c>, <c>Gast_Stamm_&lt;n&gt;</c>) und der Platz des Barden (<c>Barde_1</c>), nach Tisch und Nummer geordnet; siehe Stadtansicht.Innengaeste.cs.</summary>
        public List<GastPlatz> Gaeste { get; } = new();
        public GastenStand GaesteStand { get; set; } = new(-1, 0, 0, false);
        public double GaesteZeit { get; set; }
        /// <summary>Die Plätze der Gläubigen (<c>Glaeubig_&lt;n&gt;</c>), des Predigers (<c>Predigt_1</c>) und der Beichte (<c>Beichte_1</c>), nach Nummer geordnet; siehe Stadtansicht.Innenglaeubige.cs.</summary>
        public List<GastPlatz> Glaeubige { get; } = new();
        public GlaeubigenStand GlaeubigenStand { get; set; } = new(-1, false, false);
        public double GlaeubigenZeit { get; set; }
        /// <summary>Die Plätze der Diebe (<c>Dieb_&lt;n&gt;</c>, <c>Meister_1</c>) und die Diebe darauf (nach Nummer des Arbeiters); siehe Stadtansicht.Innendiebe.cs.</summary>
        public List<DiebPlatz> Diebesplaetze { get; } = new();
        public Dictionary<int, ModellDieb> Diebe { get; } = new();
        public string? DiebStand { get; set; }
        public double DiebZeit { get; set; }
        /// <summary>Ist gerade jemand wach im Haus (daheim, nicht schlafend)? Dann brennen Kerzen und Lampen auch außerhalb der Arbeitszeit.</summary>
        public bool DiebWach { get; set; }
        /// <summary>Steht jemand am Schleifbock oder am Zähltisch? Nur dann dreht sich der Schleifstein und pendelt die Waage.</summary>
        public bool DiebBewegtRaum { get; set; }
        /// <summary>Die Plätze der Wachleute (<c>Wache_&lt;n&gt;</c>, <c>Hauptmann_1</c>), die Wachleute darauf (nach Nummer des Arbeiters) und die Plätze der Gefangenen in der Zelle (<c>Gefangen_&lt;n&gt;</c>); siehe Stadtansicht.Innenwache.cs.</summary>
        public List<WachPlatz> Wachplaetze { get; } = new();
        public Dictionary<int, ModellWache> Wachen { get; } = new();
        public List<GefangenPlatz> Zellenplaetze { get; } = new();
        public string? WachStand { get; set; }
        public double WachZeit { get; set; }
        /// <summary>Ist gerade jemand wach im Haus (daheim, nicht schlafend)? Dann brennen die Lampen auch außerhalb der Arbeitszeit.</summary>
        public bool WachWach { get; set; }
        /// <summary>Steht jemand am Tretschleifbock? Nur dann dreht sich der Schleifstein (und flackern die Flammen der Animation).</summary>
        public bool WachBewegtRaum { get; set; }
        /// <summary>Die Plätze der Schreiber (<c>Schreiber_&lt;n&gt;</c>), die Schreiber darauf (nach Nummer des Arbeiters) und die Plätze der Kunden (<c>Kunde_&lt;Art&gt;_&lt;n&gt;</c>); siehe Stadtansicht.Innenbank.cs.</summary>
        public List<SchreiberPlatz> Schreiberplaetze { get; } = new();
        public Dictionary<int, ModellSchreiber> Schreiber { get; } = new();
        public List<KundenPlatz> Kundenplaetze { get; } = new();
        public string? BankStand { get; set; }
        public double BankZeit { get; set; }
        /// <summary>Wiegt jemand am Wiegetisch mit der bewegten Waage? Nur dann schwingt sie (Animation „Arbeit“).</summary>
        public bool BankBewegtRaum { get; set; }
        /// <summary>Die Flammen im Kamin des Empfangs (Animation „Feuer“ des Modells): ein zweiter Spieler, der immer läuft – auch ohne Schreiber (Raum Empfang).</summary>
        public AnimationPlayer? Feuer { get; set; }
        /// <summary>Die Lichter, die zum Kaminfeuer gehören: Sie leuchten auch ohne Arbeit voll.</summary>
        public HashSet<Light3D> FeuerLichter { get; } = new();
        public StandardMaterial3D? DampfStoff { get; set; }
        /// <summary>Die Bedienungsstücke des Raums (Tafel, Name) in der Reihenfolge der Tafeln – für den Hinweis beim Betreten.</summary>
        public List<(string Tafel, string Name, Node3D Knoten)> Bedienungen { get; } = new();
        public List<(Light3D Licht, LichtArt Art, int AbStufe)> Lichter { get; } = new();
        /// <summary>Die Lichter der Essen (nur Schmiede) mit der Kennung ihres Raums und der Flamme darunter: Sie werfen Schatten und flackern mit (<see cref="EssenlichtNachfuehren"/>). Am ersten steht der Blasebalg.</summary>
        public List<(Light3D Licht, string Raum, Feuer? Flamme)> Essenlichter { get; } = new();
        /// <summary>Die glühenden Kohlen der Essen aus <see cref="Glut"/>, ohne die Laternen: Nur sie flackern mit dem Licht.</summary>
        public List<StandardMaterial3D> Essenglut { get; } = new();
        /// <summary>Wie weit die Esse schon auf den Blasebalg anspricht (0 niemand pumpt … 1), damit die Glut weich heller und wieder dunkler wird.</summary>
        public float Pumpen { get; set; }
        /// <summary>Stand des letzten Zugs am Blasebalg (0–1); hört der Pumpende auf, klingt die Glut von dort aus ab.</summary>
        public double Balgzug { get; set; }
        /// <summary>Knoten, die erst ab einer Betriebsstufe da sind (Räume ab der zweiten oder dritten Stufe, Türen dorthin, Schlot2, Fischgrät …; extras „stufe“): darunter unsichtbar.</summary>
        public List<(Node3D Knoten, int AbStufe)> StufenKnoten { get; } = new();
        /// <summary>Hobelspäne in drei Mengen (Index 1–3); höchstens einer sichtbar.</summary>
        public Node3D?[] Spaene { get; } = new Node3D?[4];
        /// <summary>Die Animation „Arbeit“ des Modells (Gatter, Drechselbank …), sonst null.</summary>
        public AnimationPlayer? Animation { get; set; }
        public List<ModellKlick> Klicks { get; } = new();
        public Dictionary<int, ModellArbeiter> Arbeiter { get; } = new();
        public List<LagerStapel> Stapel { get; } = new();

        // gezeigter Zustand – so wird nur bei Änderung etwas angefasst
        public int Stufe { get; set; }
        public string EinrichtungStand { get; set; } = "";
        public string ArbeiterStand { get; set; } = "";
        public bool Glueht { get; set; }
        /// <summary>Echte Flammen im Raum (Kamin, Kerzen, Esse, Feuerlöcher; Stadtansicht.Feuer.cs): sie brennen, wenn die Glut glüht.</summary>
        public List<Feuer> Flammen { get; } = new();
        public Color Hausfarbe { get; set; }
        public float Hell { get; set; } = -1;
        public string WerkstueckStand { get; set; } = "";
        public int SpaeneStand { get; set; } = -1;
        public AnimationStand ArbeitStand { get; set; }
        /// <summary>Länge einer Schleife der Animation „Arbeit“ (Sekunden) und Stand in der Schleife: Figuren mit Bewegungen im Takt des Raums (Drechseln, Gatter) übernehmen die Phase.</summary>
        public double ArbeitDauer { get; set; } = 1;
        public double ArbeitPhase { get; set; }
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Aufbau
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Stellt das Modell in den Knoten „Innen" des Betriebs, liest Räume, Blickpunkte, Bedienung, Arbeitsplätze und Lichter aus den Knotennamen
    /// und legt die Räume an. Der Betrieb darf nur aufrufen, wenn <see cref="Modell"/> die Datei kennt.
    /// </summary>
    private void InnenModellBauen(BetriebsAnsicht a, Werkstil stil, string datei)
    {
        var innen = new Node3D { Name = "Innen", Visible = false, Position = new Vector3(0, RaumTiefe, 0) };
        AddChild(innen);
        a.Innen = innen;
        a.Stil = stil;
        var wurzel = Modell(datei)!.Instantiate<Node3D>();
        wurzel.Position = a.Mitte;
        innen.AddChild(wurzel);
        var schmiedNeu = Schmiedmodell.IstNeubau(datei);
        if (schmiedNeu)
        {
            // Im Innenraum unabhängig vom letzten Stadtzoom immer das vollständige Netz, ohne Schild, Fahne, Gerüst und Bretter.
            foreach (var teil in wurzel.GetChildren().OfType<Node3D>())
                if (Schmiedmodell.InnenAus(teil.Name.ToString())) teil.Visible = false;
        }
        EichentuerEinsetzen(wurzel, aussen: false); // die Verstärkte Eichentür an die Stelle der alten Eisentür (Stadtansicht.Eichentuer.cs); vor dem Durchlauf, damit auch Stufe 1 des Schmieds den Knoten hat
        var ausstattung = SchmiedAusstattungEinhaengen(wurzel, datei); // die feine Einrichtung der Stufe 2 (Stadtansicht.SchmiedAusstattung.cs), vor Flammen und Stoffen
        var glutbett = SchmiedEinsEinhaengen(wurzel, datei); // die Einrichtung der Stufe 1 (Stadtansicht.SchmiedAusstattungEins.cs), ebenso
        var md = new ModellRaumDaten { Wurzel = wurzel };
        a.Modellraum = md;

        var dauerfeuer = wurzel.FindChild("AnimationPlayer", true, false) is AnimationPlayer { } feuerspieler && feuerspieler.HasAnimation("Feuer"); // ein Kamin, der immer brennt (Empfang der Geldleihe)
        var altFlammen = KegelflammenErsetzen(wurzel, datei); // die alten Kegel der Kamine und Kerzen fallen weg, echtes Feuer kommt in InnenFlammenAnlegen (Stadtansicht.Feuer.cs)
        InnenModellStoffe(md, wurzel, dauerfeuer, datei);
        if (schmiedNeu) SchmiedHolzHell(wurzel); // wie außen (Stadtansicht.Modelle.cs)
        foreach (var knoten in wurzel.FindChildren("*", nameof(Node3D), true, false).OfType<Node3D>())
            InnenModellKnoten(a, md, knoten);
        if (wurzel.FindChild("AnimationPlayer", true, false) is AnimationPlayer spieler && spieler.HasAnimation("Arbeit"))
        {
            // Wie bei den Figuren rückt das Spiel die Pose selbst weiter (Seek in InnenAnimationSetzen): So laufen Raum und Figuren (Drechsler am Pedal,
            // Gatterarbeiter) im selben Takt und halten gemeinsam an. Die Schleife läuft ab dem zweiten Bild (SchleifenAnfang), wie bei den Figuren.
            spieler.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
            spieler.GetAnimation("Arbeit").LoopMode = Animation.LoopModeEnum.Linear;
            spieler.Play("Arbeit"); // wählt die Animation aus, weiter geht es nur mit Seek
            md.Animation = spieler;
            md.ArbeitDauer = Math.Max(0.1, spieler.GetAnimation("Arbeit").Length - SchleifenAnfang);
            if (spieler.HasAnimation("Feuer") && spieler.GetParent() is { } eltern) // Kaminfeuer: eigener Spieler mit denselben Animationen, läuft von allein und immer (der erste folgt dem Takt der Arbeit)
            {
                var feuer = new AnimationPlayer { Name = "FeuerSpieler", RootNode = spieler.RootNode };
                feuer.AddAnimationLibrary("", spieler.GetAnimationLibrary(""));
                feuer.GetAnimation("Feuer").LoopMode = Animation.LoopModeEnum.Linear;
                eltern.AddChild(feuer);
                feuer.Play("Feuer");
                md.Feuer = feuer;
                if (wurzel.FindChild("Flammen", true, false) is Node3D flammen) // das Licht des Kamins (art „Glut“ in der Nähe der Flammen) brennt mit
                {
                    var ort = LageImModell(wurzel, flammen).Origin;
                    foreach (var (licht, art, _) in md.Lichter)
                        if (art == LichtArt.Glut && licht.GetParent() is Node3D anker && (LageImModell(wurzel, anker).Origin - ort).Length() < 1.2f) md.FeuerLichter.Add(licht);
                }
            }
        }

        foreach (var plan in md.Plaetze) // Werkstück-Anker zum Platz gleicher Nummer
        {
            if (wurzel.FindChild($"Werkstueck_{plan.Nr}", true, false) is not Node3D anker) continue;
            plan.WerkstueckAnker = anker;
            if (FluessigkeitKopieren(anker) is { } fluessigkeit)
            {
                // Mörser, Kessel, Kolben, Athanor: Das Stück ist die Flüssigkeit im Gefäß (samt Blasen und Tropfen) und hat die Farbe der Ware
                plan.Werkstueck = anker;
                plan.WerkstueckStoff = fluessigkeit;
                anker.Visible = false;
                continue;
            }
            plan.WerkstueckStoff = Material(Colors.Gray);
            plan.Werkstueck = plan.Platte = new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(0.42f, 0.08f, 0.22f) },
                MaterialOverride = plan.WerkstueckStoff,
                Visible = false,
            };
            anker.AddChild(plan.Werkstueck);
        }
        md.Plaetze.Sort((x, y) => x.Nr.CompareTo(y.Nr));
        md.Gaeste.Sort((x, y) => x.Tisch != y.Tisch ? x.Tisch.CompareTo(y.Tisch) : x.Nr.CompareTo(y.Nr));
        md.Glaeubige.Sort((x, y) => x.Tisch != y.Tisch ? x.Tisch.CompareTo(y.Tisch) : x.Nr.CompareTo(y.Nr));
        md.Diebesplaetze.Sort((x, y) => x.Gruppe != y.Gruppe ? string.CompareOrdinal(x.Gruppe, y.Gruppe) : x.Reihe.CompareTo(y.Reihe));
        md.Wachplaetze.Sort((x, y) => x.Gruppe != y.Gruppe ? string.CompareOrdinal(x.Gruppe, y.Gruppe) : x.Reihe.CompareTo(y.Reihe));
        md.Zellenplaetze.Sort((x, y) => x.Reihe.CompareTo(y.Reihe));
        md.Schreiberplaetze.Sort((x, y) => x.Gruppe != y.Gruppe ? string.CompareOrdinal(x.Gruppe, y.Gruppe) : x.Reihe.CompareTo(y.Reihe));
        md.Kundenplaetze.Sort((x, y) => x.Art != y.Art ? x.Art.CompareTo(y.Art) : x.Reihe.CompareTo(y.Reihe));
        DampfAnlegen(wurzel, md);
        InnenFlammenAnlegen(md, wurzel, datei, dauerfeuer, altFlammen); // Kamin, Kerzen, Esse und Feuerlöcher mit echter Flamme (Stadtansicht.Feuer.cs)
        GiFensterGewichten(md.Lichter.Where(l => l.Art == LichtArt.Fenster).Select(l => l.Licht)); // viele Fenster in einem Raum: jedes trägt weniger zu SDFGI bei (Stadtansicht.GlobaleBeleuchtung.cs)
        if (md.Lagerplaetze.Count > 0) WarenkistenVorbereiten(); // jetzt laden, nicht erst, wenn die Ware ins Lager kommt (Stadtansicht.Warenkisten.cs)
        md.Auslageplaetze.Sort((x, y) => NummerImNamen(x).CompareTo(NummerImNamen(y)));
        if (glutbett is not null) SchmiedEinsGlutEinsetzen(md, wurzel, glutbett); // nach den Flammen: sie richten sich nach dem alten Glutbett
        if (!schmiedNeu) FestePropsAnlegen(md, a.Betrieb.Artdaten.Beruf);
        RaumEbeneUebernehmen(wurzel); // alles, was bis hier im Modell steht, auch Lichter, Werkstücke, Dampf und Flammen
        if (schmiedNeu && !_essenlichtAlt) EssenschattenAnlegen(md, wurzel);
        if (!schmiedNeu || ausstattung is not null) InnenBuecherAnlegen(a, md, wurzel, datei); // Lesepult mit Personalbuch, Schreibpult mit Kontorbuch (Stadtansicht.Innenbuecher.cs)
        if (ausstattung is not null) SchmiedAusstattungFertig(wurzel, ausstattung);
        if (glutbett is not null) SchmiedEinsSpuren(wurzel);

        // Räume in der Reihenfolge der Raumleiste (Mitte, Maße und Wände stehen im Modell). Ein Raum mit „stufe“ (Sägehalle, Bauhütte, Laden, Laborturm, Duftpavillon) steht erst ab dieser Stufe in der Leiste.
        foreach (var (kennung, schluessel, name, vorgabe) in ModellRaeume(stil)) // die Vorgabe gilt, wenn die „extras“ fehlen
            if (md.Blicke.TryGetValue(schluessel, out var blicke) && blicke.Count > 0)
            {
                blicke.Sort((x, y) => x.Rang.CompareTo(y.Rang));
                var raumKnoten = wurzel.FindChild("Raum_" + schluessel, true, false) as Node3D;
                var abStufe = raumKnoten is null ? vorgabe : ExtraZahl(raumKnoten, "stufe", vorgabe);
                if (raumKnoten is not null && abStufe > 1 && md.StufenKnoten.All(x => x.Knoten != raumKnoten)) md.StufenKnoten.Add((raumKnoten, abStufe)); // ohne extras: die Vorgabe der Tabelle
                a.Raeume.Add(new Raum(kennung, name, Vector3.Zero, Vector3.Zero, // Mitte und Maße braucht nur der alte Raum aus Grundkörpern: Wände und Lage stehen im Modell, die Kamera folgt den Blickpunkten
                    abStufe > 1 ? () => Modellstufe(a.Betrieb.Stufe) >= abStufe : null, blicke, raumKnoten as MeshInstance3D));
            }
        KontorUndWohnstubeAnlegen(a, WandVon(stil));
    }

    /// <summary>Materialien der Modellfläche: „Glut" (außer den Flammen eines immer brennenden Kamins, <paramref name="dauerfeuer"/>) und „Hausfarbe" als eigene Kopien, „Fenster" wie in den alten Räumen vom Himmel beleuchtet.</summary>
    private void InnenModellStoffe(ModellRaumDaten md, Node3D wurzel, bool dauerfeuer, string datei)
    {
        foreach (var teil in wurzel.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
        {
            if (teil.Mesh is not { } netz) continue;
            for (var i = 0; i < netz.GetSurfaceCount(); i++)
            {
                if (netz.SurfaceGetMaterial(i) is not BaseMaterial3D stoff) continue;
                if (Innenflaeche.Stoff(datei, teil.Name.ToString(), stoff.ResourceName) is { } relief) md.Reliefflaechen.Add((teil, i, relief));
                switch (stoff.ResourceName)
                {
                    case "Farben":
                        FarbenEinrichten(stoff);
                        break;
                    case "Fenster":
                        teil.SetSurfaceOverrideMaterial(i, _fensterglas);
                        break;
                    case "Schmied_Sand" when stoff is StandardMaterial3D sand:
                        teil.SetSurfaceOverrideMaterial(i, SchmiedQuader(sand));
                        break;
                    case "Glut" when dauerfeuer && teil.Name.ToString() == "Flammen":
                        break; // die Flammen im Kamin glühen immer, auch ohne Arbeit (sonst sind sie nachts dunkelrot)
                    case "Glut" when stoff is StandardMaterial3D vorlage:
                        var kopie = (StandardMaterial3D)vorlage.Duplicate();
                        md.GlutAn = vorlage.EmissionEnergyMultiplier;
                        kopie.EmissionEnergyMultiplier = 0; // aus, bis gearbeitet wird
                        teil.SetSurfaceOverrideMaterial(i, kopie);
                        md.Glut.Add(kopie);
                        break;
                    case "Laternenglas" when stoff is StandardMaterial3D horn:
                        var hornKopie = (StandardMaterial3D)horn.Duplicate();
                        teil.SetSurfaceOverrideMaterial(i, hornKopie);
                        md.Laternenglas.Add(hornKopie);
                        break;
                    case "Hausfarbe" when stoff is StandardMaterial3D haus:
                        var farbe = (StandardMaterial3D)haus.Duplicate();
                        teil.SetSurfaceOverrideMaterial(i, farbe);
                        md.Hausfarben.Add(farbe);
                        break;
                }
            }
        }
    }

    /// <summary>Sortiert einen Knoten des Modells nach seinem Namen ein.</summary>
    private void InnenModellKnoten(BetriebsAnsicht a, ModellRaumDaten md, Node3D knoten)
    {
        var name = knoten.Name.ToString();
        var teile = name.Split('_');
        // Allgemeine Stufenregel: Ab dieser Betriebsstufe ist der Knoten da, darunter unsichtbar (Raum, Tür, Schlot2, Fischgrät, Späne …).
        // Die Anker mit eigener Regel werten ihre Stufe selbst aus; ohne sie schaltete sich Arbeitsplatz, Werkstück und Licht doppelt.
        if (ExtraZahl(knoten, "stufe", 1) is > 1 and var abStufe && teile[0] is not ("Arbeit" or "Werkstueck" or "Licht" or "Dampf" or "Auslage" or "Blick"))
            md.StufenKnoten.Add((knoten, abStufe));
        switch (teile[0])
        {
            case "Stufe1" or "Stufe2" or "Stufe3":
                md.Stufen[name[^1] - '0'] = knoten;
                break;
            case "Holztuer" or "Grundausstattung":
                if (Schmiedmodell.ErsetztDurch(name) is { } ersatz) md.Ersetzt.Add((knoten, ersatz));
                break;
            case "Einrichtung" when teile.Length >= 2:
                md.Einrichtung[teile[1]] = knoten;
                knoten.Visible = false; // bis zum Kauf (steht im Modell auch als Zustand „sichtbar: false")
                InnenKlickAnlegen(a, md, knoten, "einrichtung:" + teile[1]);
                break;
            case "Bedienung" when teile.Length >= 3:
                md.Bedienungen.Add((teile[1], teile[2], knoten));
                InnenKlickAnlegen(a, md, knoten, $"bedienung:{teile[1]}:{teile[2]}");
                break;
            case "Tuer" when teile.Length >= 3:
                // extras „schild“: eigener Text fürs Schild, z. B. „Treppe zum Lager“, wenn die Tür eine Treppe oder Luke ist
                InnenKlickAnlegen(a, md, knoten, $"tuer:{teile[1]}:{teile[2]}" + (ExtraText(knoten, "schild") is { Length: > 0 } schild ? ":" + schild : ""));
                break;
            case "Spaene1" or "Spaene2" or "Spaene3" when teile.Length == 1:
                md.Spaene[name[^1] - '0'] = knoten;
                knoten.Visible = false; // bis zur Arbeit des Tages
                break;
            // (Teil einer Menge Späne, Spaene<n>_Drechselbank, liegt erst ab seiner Stufe da: Stufenregel oben)
            case "Blick" when teile.Length >= 3:
                if (!md.Blicke.TryGetValue(teile[1], out var liste)) md.Blicke[teile[1]] = liste = new List<Blickpunkt>();
                liste.Add(new Blickpunkt(teile[2], knoten));
                break;
            case "Arbeit" when teile.Length >= 3 && int.TryParse(teile[1], out var nr):
                md.Plaetze.Add(new ModellPlatz { Nr = nr, Bewegung = teile[2], Anker = knoten, Raum = RaumSchluesselVon(knoten),
                    AbStufe = ExtraZahl(knoten, "stufe", nr <= 2 ? 1 : nr - 1), Werkzeug = PlatzWerkzeug(knoten), Takt = RaumTakt.GetValueOrDefault((a.Stil, teile[2])) });
                break;
            case "Lager" when teile.Length == 2 && int.TryParse(teile[1], out _):
                md.Lagerplaetze.Add(knoten);
                break;
            case "Auslage" when teile.Length == 2 && int.TryParse(teile[1], out _):
                md.Auslageplaetze.Add(knoten);
                break;
            case "Dampf" when teile.Length == 2:
                md.DampfAnker.Add(knoten);
                break;
            case "Gast" or "Barde" when GastPlatzVon(knoten) is { } gastplatz:
                md.Gaeste.Add(gastplatz);
                break;
            case "Glaeubig" or "Predigt" or "Beichte" when GlaeubigPlatzVon(knoten) is { } glaeubigplatz:
                md.Glaeubige.Add(glaeubigplatz);
                break;
            case "Dieb" or "Meister" when DiebPlatzVon(knoten) is { } diebplatz:
                md.Diebesplaetze.Add(diebplatz);
                break;
            case "Wache" or "Hauptmann" when WachPlatzVon(knoten) is { } wachplatz:
                md.Wachplaetze.Add(wachplatz);
                break;
            case "Gefangen" when GefangenPlatzVon(knoten) is { } zellenplatz:
                md.Zellenplaetze.Add(zellenplatz);
                break;
            case "Schreiber" when SchreiberPlatzVon(knoten) is { } schreiberplatz:
                md.Schreiberplaetze.Add(schreiberplatz);
                break;
            case "Kunde" when KundenPlatzVon(knoten) is { } kundenplatz:
                md.Kundenplaetze.Add(kundenplatz);
                break;
            case "Licht" when teile.Length == 2:
                InnenLichtAnlegen(md, knoten);
                break;
        }
    }

    /// <summary>Die Nummer am Ende eines Knotennamens wie <c>Auslage_3</c> (sonst 0).</summary>
    private static int NummerImNamen(Node knoten) => int.TryParse(knoten.Name.ToString().Split('_')[^1], out var nr) ? nr : 0;

    /// <summary>
    /// Hat der Knoten – er selbst oder darunter (Blasen, Tropfen) – Netze mit dem Material „Fluessigkeit“, bekommen alle zusammen eine eigene Kopie dieses Materials
    /// (je Werkstück eine, damit jede Flüssigkeit ihre Farbe hat); die Kopie wird zurückgegeben. Sonst null: Dann ist das Werkstück ein Quader (Schmied, Tischler, Steinmetz).
    /// </summary>
    private static StandardMaterial3D? FluessigkeitKopieren(Node3D anker)
    {
        StandardMaterial3D? kopie = null;
        var teile = anker.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>().ToList();
        if (anker is MeshInstance3D selbst) teile.Add(selbst);
        foreach (var teil in teile)
            for (var i = 0; teil.Mesh is { } netz && i < netz.GetSurfaceCount(); i++)
                if (netz.SurfaceGetMaterial(i) is StandardMaterial3D { ResourceName: "Fluessigkeit" } vorlage)
                {
                    kopie ??= (StandardMaterial3D)vorlage.Duplicate();
                    teil.SetSurfaceOverrideMaterial(i, kopie);
                }
        return kopie;
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Dampf
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Wie weit (Meter, waagerecht) ein Werkstück von einem <c>Dampf_&lt;n&gt;</c> höchstens liegen darf, damit der Dampf zu seinem Arbeitsplatz gehört.</summary>
    private const float DampfReichweite = 0.6f;

    private static GradientTexture2D? _dampfFleck;

    /// <summary>Ein weicher heller Fleck (radialer Verlauf, außen durchsichtig) als Gestalt eines Dampfballens; alle Dampfquellen teilen ihn.</summary>
    private static GradientTexture2D DampfFleck() => _dampfFleck ??= new GradientTexture2D
    {
        Width = 64, Height = 64,
        Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(1f, 0.5f),
        Gradient = new Gradient
        {
            Offsets = new[] { 0f, 0.45f, 1f },
            Colors = new[] { new Color(1, 1, 1, 1), new Color(1, 1, 1, 0.45f), new Color(1, 1, 1, 0) },
        },
    };

    /// <summary>
    /// Legt an jedes <c>Dampf_&lt;n&gt;</c> (leerer Knoten, der Dampf steigt nach +Y) eine Quelle: wenige weiche Flecken, die sanft aufsteigen, wachsen und vergehen.
    /// Der Fleck ist unbeschattet und durchsichtig; die Oberflächendetails lassen ihn darum, wie er ist.
    /// Der Fleck ist unbeschattet und durchsichtig; der Holzschnitt lässt ihn darum, wie er ist (hell und schlicht).
    /// </summary>
    private static void DampfAnlegen(Node3D wurzel, ModellRaumDaten md)
    {
        if (md.DampfAnker.Count == 0) return;
        md.DampfStoff = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles,
            VertexColorUseAsAlbedo = true,
            AlbedoTexture = DampfFleck(),
            AlbedoColor = new Color(0.8f, 0.8f, 0.78f),
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
        var kurve = new Curve { MaxValue = 2f };
        kurve.AddPoint(new Vector2(0f, 0.5f));
        kurve.AddPoint(new Vector2(1f, 1.7f));
        var verlauf = new Gradient // durchsichtig → dünner Dampf → verweht
        {
            Offsets = new[] { 0f, 0.25f, 1f },
            Colors = new[] { new Color(1, 1, 1, 0), new Color(1, 1, 1, 0.28f), new Color(1, 1, 1, 0) },
        };
        foreach (var anker in md.DampfAnker)
        {
            var teilchen = new CpuParticles3D
            {
                Emitting = false,
                Amount = 9,
                Lifetime = 3.2,
                Randomness = 0.6f,
                LocalCoords = false,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Mesh = new QuadMesh { Size = new Vector2(0.45f, 0.45f), Material = md.DampfStoff },
                EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere,
                EmissionSphereRadius = 0.07f,
                Direction = Vector3.Up,
                Spread = 14f,
                Gravity = Vector3.Zero,
                InitialVelocityMin = 0.16f,
                InitialVelocityMax = 0.30f,
                AngleMin = 0f,
                AngleMax = 360f,
                ScaleAmountMin = 0.8f,
                ScaleAmountMax = 1.2f,
                ScaleAmountCurve = kurve,
                ColorRamp = verlauf,
            };
            anker.AddChild(teilchen);
            var lage = LageImModell(wurzel, anker).Origin;
            float Abstand(ModellPlatz p) // waagerecht
            {
                var stueck = LageImModell(wurzel, p.WerkstueckAnker!).Origin;
                return new Vector2(stueck.X - lage.X, stueck.Z - lage.Z).Length();
            }
            var platz = md.Plaetze.Where(p => p.WerkstueckAnker is not null).OrderBy(Abstand).FirstOrDefault(p => Abstand(p) < DampfReichweite);
            md.Dampf.Add(new DampfQuelle { Teilchen = teilchen, AbStufe = ExtraZahl(anker, "stufe", 1), Platz = platz });
        }
    }

    /// <summary>Lage eines Knotens im Koordinatensystem der Modellwurzel (ohne dass das Modell schon im Baum stehen muss).</summary>
    private static Transform3D LageImModell(Node3D wurzel, Node3D knoten)
    {
        var lage = Transform3D.Identity;
        for (Node3D? k = knoten; k is not null && k != wurzel; k = k.GetParent() as Node3D) lage = k.Transform * lage;
        return lage;
    }

    private void InnenLichtAnlegen(ModellRaumDaten md, Node3D anker)
    {
        var art = ExtraText(anker, "art") switch { "Glut" => LichtArt.Glut, "Lampe" => LichtArt.Lampe, _ => LichtArt.Fenster };
        Light3D licht = art switch
        {
            LichtArt.Glut => new OmniLight3D { LightColor = new Color(1f, 0.55f, 0.22f), OmniRange = 5f, LightEnergy = 0.3f },
            LichtArt.Lampe => new OmniLight3D { LightColor = new Color(1f, 0.82f, 0.55f), OmniRange = 6f, LightEnergy = 0.5f },
            _ => new SpotLight3D { LightColor = new Color(0.86f, 0.90f, 1f), SpotRange = 4.5f, SpotAngle = 50f, LightEnergy = 0f },
        };
        licht.LightIndirectEnergy = 0; // in SDFGI geht sein Zwilling ein (das Licht selbst sitzt in Wand, Glut oder Laterne; Stadtansicht.GlobaleBeleuchtung.cs)
        anker.AddChild(licht);
        GiZwillingAnlegen(licht, art);
        md.Lichter.Add((licht, art, ExtraZahl(anker, "stufe", 1)));
    }

    /// <summary>Startoption <c>--essenlicht=alt</c>: das Licht der Esse ohne Schatten und Flackern wie bis 28.12.2026, nur zum Vergleichen und Messen.</summary>
    private static readonly bool _essenlichtAlt = OS.GetCmdlineUserArgs().Contains("--essenlicht=alt");

    /// <summary>Stärke des Glutlichts bei der Arbeit und in Ruhe.</summary>
    private const float GlutlichtAn = 1.6f, GlutlichtAus = 0.25f;

    /// <summary>Render-Ebene 23: was im Licht der Esse Schatten wirft. Nur das zeichnet ihre Schattenkarte, nicht den ganzen Raum (Bildzeit).</summary>
    private const uint Essenwerfer = 1u << 22;

    /// <summary>
    /// Nach den Render-Ebenen: Das Licht der Esse bekommt nur Schatten der Esse selbst, der großen Stücke um sie herum (<see cref="Schmiedmodell.WirftEssenschatten"/>) und der
    /// Figuren (<see cref="EssenwerferSetzen"/>). Wände, Decke, Treppe und Kleinteile bleiben weg: Durch Wände scheint es trotzdem nicht, weil es nur die Ebene
    /// seines Raums beleuchtet. Was sich nie bewegt, wirft ihn über ein gemeinsames Netz (<see cref="EssenwerferNetz"/>).
    /// </summary>
    private static void EssenschattenAnlegen(ModellRaumDaten md, Node3D wurzel)
    {
        foreach (var (licht, art, _) in md.Lichter)
        {
            if (art != LichtArt.Glut) continue;
            licht.ShadowCasterMask = Essenwerfer;
            licht.LightSize = 0f; // Punktlicht: Die mit dem Abstand weichere Kante kostete bis 0,35 ms, so höchstens 0,14 ms
            licht.ShadowBlur = 1f;
            licht.ShadowBias *= Schmiedmodell.EssenlichtBias;
            if (licht is OmniLight3D rund) rund.OmniShadowMode = OmniLight3D.ShadowMode.Cube; // DualParaboloid biegt die großen Flächen der Essen: Streifen an der Wand, Fleck am Boden
            var ort = LageImModell(wurzel, licht).Origin;
            var v = Schmiedmodell.EssenlichtVersatz;
            licht.Position += new Vector3(v.X, v.Y, v.Z);
            var flamme = md.Flammen.Where(f => f.Art == SchmiedeEsse()).MinBy(f => LageImModell(wurzel, f).Origin.DistanceSquaredTo(ort));
            md.Essenlichter.Add((licht, RaumKennungVon(RaumSchluesselVon(licht)), flamme));
        }
        var fest = new List<MeshInstance3D>();
        foreach (var teil in wurzel.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
        {
            var name = teil.Name.ToString();
            if (Schmiedmodell.EssenwerferFest(name)) fest.Add(teil);
            else if (Schmiedmodell.EssenwerferEinzeln(name)) teil.Layers |= Essenwerfer;
            for (var i = 0; i < teil.GetSurfaceOverrideMaterialCount(); i++)
                if (name.StartsWith("Glutbett") && teil.GetSurfaceOverrideMaterial(i) is StandardMaterial3D stoff && md.Glut.Contains(stoff)) md.Essenglut.Add(stoff);
        }
        EssenwerferNetz(md, wurzel, fest);
    }

    /// <summary>
    /// Je Licht ein unsichtbares Netz aus allen unbewegten Schattenwerfern in seiner Reichweite: Der Würfelschatten zeichnet jede Fläche jedes Teils bis zu sechsmal,
    /// und Esse, Amboss und Einrichtung haben zusammen über ein Dutzend. Jedes Dreieck gehört zum nächsten Licht (die beiden Essen der Stufe 3 sind ein Netz).
    /// Ohne die Zangen am Essensockel: Sie hängen ganz im Schatten der Herdkante.
    /// </summary>
    private static void EssenwerferNetz(ModellRaumDaten md, Node3D wurzel, List<MeshInstance3D> teile)
    {
        var orte = md.Essenlichter.Select(l => LageImModell(wurzel, l.Licht).Origin).ToList();
        if (orte.Count == 0) return;
        var ecken = orte.Select(_ => new[] { new List<Vector3>(), new List<Vector3>() }).ToList(); // einseitige und beidseitige Stoffe getrennt, damit der Schatten der alte bleibt
        foreach (var teil in teile)
        {
            if (teil.Mesh is not { } netz) continue;
            var lage = LageImModell(wurzel, teil);
            var halle = teil.Name == "Ausstattung_Halle";
            for (var i = 0; i < netz.GetSurfaceCount(); i++)
            {
                var beidseitig = (teil.GetSurfaceOverrideMaterial(i) ?? netz.SurfaceGetMaterial(i)) is BaseMaterial3D { CullMode: BaseMaterial3D.CullModeEnum.Disabled } ? 1 : 0;
                var felder = netz.SurfaceGetArrays(i);
                var punkte = felder[(int)Mesh.ArrayType.Vertex].AsVector3Array().Select(p => lage * p).ToArray();
                var folge = felder[(int)Mesh.ArrayType.Index].AsInt32Array();
                if (folge.Length == 0) folge = Enumerable.Range(0, punkte.Length).ToArray();
                for (var k = 0; k + 2 < folge.Length; k += 3)
                {
                    Vector3 a = punkte[folge[k]], b = punkte[folge[k + 1]], c = punkte[folge[k + 2]];
                    if (halle && Zange(a) && Zange(b) && Zange(c)) continue;
                    var mitte = (a + b + c) / 3;
                    var nr = Enumerable.Range(0, orte.Count).MinBy(l => orte[l].DistanceSquaredTo(mitte));
                    var umkreis = Math.Max(mitte.DistanceTo(a), Math.Max(mitte.DistanceTo(b), mitte.DistanceTo(c)));
                    if (orte[nr].DistanceTo(mitte) - umkreis > ((OmniLight3D)md.Essenlichter[nr].Licht).OmniRange) continue;
                    ecken[nr][beidseitig].AddRange([a, b, c]);
                }
            }
        }
        foreach (var seiten in ecken)
            for (var beidseitig = 0; beidseitig < 2; beidseitig++)
                if (seiten[beidseitig].Count > 0)
                    wurzel.AddChild(new MeshInstance3D
                    {
                        Name = "Essenschatten", Mesh = Dreiecksnetz(seiten[beidseitig]), Layers = Essenwerfer, MaterialOverride = beidseitig == 1 ? _essenwerferBeidseitig : null,
                        CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly, GIMode = GeometryInstance3D.GIModeEnum.Disabled,
                    });

        static bool Zange(Vector3 p) => Schmiedmodell.AmEssensockel(new(p.X, p.Y, p.Z));
    }

    private static readonly StandardMaterial3D _essenwerferBeidseitig = new() { CullMode = BaseMaterial3D.CullModeEnum.Disabled };

    /// <summary>
    /// Jede Figur in einem Raum mit Esse wirft in deren Licht Schatten: Körper, Kopf, Haar, Kleidung und Werkzeug, auch was gerade ausgeblendet ist (das Werkzeug der
    /// nächsten Bewegung). Ausgenommen ist nur, was selbst keinen Schatten wirft (Auswahlring). Neue Körper brauchen nichts weiter, es zählt jedes Netz unter dem Halter.
    /// </summary>
    private static void EssenwerferSetzen(Node figur)
    {
        if (figur is GeometryInstance3D { CastShadow: not GeometryInstance3D.ShadowCastingSetting.Off } teil) teil.Layers |= Essenwerfer;
        foreach (var kind in figur.GetChildren()) EssenwerferSetzen(kind);
    }

    /// <summary>
    /// Jedes Bild im betretenen Haus: Schatten an oder aus, je nach Schattenqualität und gezeigtem Raum (<see cref="Schmiedmodell.EsseWirftSchatten"/>),
    /// und bei der Arbeit Licht und Glut im Takt der Flamme (<see cref="Feuer.Lichtfaktor"/>), heller mit jedem Zug am Blasebalg. Es ändert sich
    /// nur die Stärke, nicht der Ort: Die Schattenkarte muss dafür nicht neu gezeichnet werden. Der Zwilling für SDFGI bleibt ruhig.
    /// </summary>
    private void EssenlichtNachfuehren(ModellRaumDaten md, double delta)
    {
        if (_essenlichtAlt || md.Essenlichter.Count == 0) return;
        ModellArbeiter? pumper = null;
        foreach (var arbeiter in md.Arbeiter.Values)
            if (arbeiter.Halter.Visible && arbeiter.Bewegung == "Blasebalg") { pumper = arbeiter; break; }
        md.Pumpen = Mathf.MoveToward(md.Pumpen, pumper is null ? 0f : 1f, (float)delta / Schmiedmodell.BalgAnlauf);
        if (pumper is not null) md.Balgzug = pumper.Figur.Phase / pumper.Figur.Dauer;
        for (var i = 0; i < md.Essenlichter.Count; i++)
        {
            var (licht, raum, flamme) = md.Essenlichter[i];
            var an = Schmiedmodell.EsseWirftSchatten(Fenster.AktuelleSchattenqualitaet == Schattenqualitaet.Niedrig, raum, _raum?.Kennung);
            if (licht.ShadowEnabled != an) licht.ShadowEnabled = an;
            if (!md.Glueht || flamme is null) continue;
            var staerke = flamme.Lichtfaktor() * Schmiedmodell.Balgschub(i == 0 ? md.Pumpen : 0f, md.Balgzug);
            if (Mathf.Abs(licht.LightEnergy - GlutlichtAn * staerke) < GlutlichtAn * GlutSchritt) continue; // so wenig sieht niemand
            licht.LightEnergy = GlutlichtAn * staerke;
            if (i == 0) foreach (var glut in md.Essenglut) glut.EmissionEnergyMultiplier = md.GlutAn * staerke;
        }
    }

    /// <summary>Um so viel (Anteil) muss sich das Licht der Esse ändern, bevor Licht und Glut neu gesetzt werden.</summary>
    private const float GlutSchritt = 0.008f;

    /// <summary>Eine Klickfläche aus dem Umriss des Knotens (sein Netz oder die Netze darunter), mit dem Tag „art:…" für Maus und Klick.</summary>
    private void InnenKlickAnlegen(BetriebsAnsicht a, ModellRaumDaten md, Node3D knoten, string tag)
    {
        var umriss = LokalerUmriss(knoten);
        if (umriss is not { } box) return;
        var koerper = new StaticBody3D();
        koerper.SetMeta("innen", tag);
        var form = new CollisionShape3D
        {
            Shape = new BoxShape3D { Size = new Vector3(Mathf.Max(box.Size.X, 0.12f), Mathf.Max(box.Size.Y, 0.12f), Mathf.Max(box.Size.Z, 0.12f)) },
            Position = box.GetCenter(),
            Disabled = true,
        };
        koerper.AddChild(form);
        knoten.AddChild(koerper);
        a.Raumklicks.Add(form); // nur aktiv, solange man im Haus ist
        md.Klicks.Add(new ModellKlick { Form = form, Knoten = knoten });
    }

    /// <summary>
    /// Die Werkzeuge der Figur an einem Arbeitsplatz nach seinen extras „requisit“: ein oder mehrere Teilnamen, durch Komma getrennt (<c>Schlaegel,Meissel</c>),
    /// oder „keins“ (der Platz hat sein Werkzeug selbst, etwa die Steinsäge: die Figur trägt keines). Fehlt „requisit“: null, es gelten die Werkzeuge der Bewegung.
    /// </summary>
    private static string[]? PlatzWerkzeug(Node knoten) => ExtraText(knoten, "requisit") switch
    {
        "" => null,
        "keins" => Array.Empty<string>(),
        var liste => liste.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries),
    };

    /// <summary>Raumschlüssel in der Reihenfolge ihrer Render-Ebene (11 bis 22): Jeder Raum eines Modells hat seine eigene.</summary>
    private static readonly string[] RaumEbenen = { "Werk", "Lager", "Saege", "Huette", "Laden", "Turm", "Pavillon", "Kueche", "Saal", "Kirche", "Skriptorium", "Schatzkammer" };

    /// <summary>
    /// Legt alles unter <paramref name="knoten"/> auf die Render-Ebene seines Raums und lässt jedes Licht nur diese Ebene beleuchten. Die Räume liegen
    /// im Modell aneinander oder übereinander (das Lager über dem Werkraum), und die Raumlichter haben keine Schatten: ohne eigene Ebene schienen
    /// Esse und Laterne durch die Decke ins Lager und die Fenster des Lagers in den Werkraum. Die Raumkamera sieht alle Ebenen.
    /// </summary>
    private static void RaumEbeneUebernehmen(Node knoten)
    {
        if (knoten.Name.ToString() is not { } name || !name.StartsWith("Raum_"))
        {
            var schluessel = RaumSchluesselVon(knoten);
            if (schluessel.Length > 0) { EbeneSetzen(knoten, RaumEbene(schluessel)); return; }
        }
        foreach (var kind in knoten.GetChildren()) // die Wurzel des Modells: jeden Raum für sich
            if (kind.Name.ToString().StartsWith("Raum_")) EbeneSetzen(kind, RaumEbene(kind.Name.ToString()[5..]));
            else RaumEbeneUebernehmen(kind);
    }

    /// <summary>
    /// Räume, die sich die Render-Ebene eines anderen Raums teilen (22 von 32 Ebenen sind belegt, dazu 23 für <see cref="Essenwerfer"/> und 24 für <see cref="SchmiedEinsSpuren"/>): Sie stehen nie im selben Modell wie dieser Raum, ein Modell sieht also nie
    /// zwei Räume auf derselben Ebene. Schlafboden und Gildenhalle des Diebs teilen sich die Ebene von Laden (Parfumeur, ab Stufe 2) und Saal (Wirt, ab Stufe 3);
    /// Zelle, Übungshalle und Hauptmannsstube der Wache die von Sägehalle (Tischler), Bauhütte (Steinmetz) und Laborturm (Alchimist);
    /// Pfandkammer, Kontor, Empfang und Tresorturm der Geldleihe die von Duftpavillon (Parfumeur), Küche (Wirt), Kirchenschiff (Prediger) und Skriptorium (Prediger).
    /// </summary>
    private static readonly Dictionary<string, string> RaumEbeneGeteilt = new()
    {
        ["Schlafboden"] = "Laden", ["Gildenhalle"] = "Saal", ["Zelle"] = "Saege", ["Uebung"] = "Huette", ["Hauptmann"] = "Turm",
        ["Pfand"] = "Pavillon", ["Kontor"] = "Kueche", ["Empfang"] = "Kirche", ["Tresor"] = "Skriptorium",
    };

    private static uint RaumEbene(string schluessel) => 1u << (10 + Math.Max(0, Array.IndexOf(RaumEbenen, RaumEbeneGeteilt.GetValueOrDefault(schluessel, schluessel))));

    private static void EbeneSetzen(Node knoten, uint ebene)
    {
        if (knoten is Light3D licht) { if (!licht.HasMeta(NurGiMeta)) licht.LightCullMask = ebene; } // Lichter nur für SDFGI beleuchten keine Ebene (Stadtansicht.GlobaleBeleuchtung.cs)
        else if (knoten is VisualInstance3D sichtbar) sichtbar.Layers = ebene;
        foreach (var kind in knoten.GetChildren()) EbeneSetzen(kind, ebene);
    }

    /// <summary>Schlüssel des Raums, in dem der Knoten liegt: der Name des nächsten Vorfahren „Raum_&lt;Schlüssel&gt;“ („Werk“, „Lager“, „Saege“, „Huette“, „Laden“, „Turm“, „Pavillon“), sonst leer.</summary>
    private static string RaumSchluesselVon(Node knoten)
    {
        for (var k = knoten; k is not null; k = k.GetParent())
            if (k.Name.ToString() is var name && name.StartsWith("Raum_")) return name[5..];
        return "";
    }

    /// <summary>Der Umriss eines Knotens in seinen eigenen Koordinaten: sein Netz, sonst die Netze seiner Kinder.</summary>
    private static Aabb? LokalerUmriss(Node3D knoten)
    {
        Aabb? summe = null;
        void Sammeln(Node3D k, Transform3D lage)
        {
            if (k is MeshInstance3D { Mesh: not null } netz)
            {
                var box = lage * netz.GetAabb();
                summe = summe is { } s ? s.Merge(box) : box;
            }
            foreach (var kind in k.GetChildren().OfType<Node3D>())
                if (!kind.Name.ToString().StartsWith(Eichentuer.TorKnoten) && (kind is MeshInstance3D || kind.GetChildCount() > 0)) Sammeln(kind, lage * kind.Transform); // das Bogentor hängt an der Eisentür, gehört aber nicht in ihre Klickfläche
        }
        Sammeln(knoten, Transform3D.Identity);
        return summe;
    }

    /// <summary>Eine Zahl aus den „extras" eines Knotens (glTF-Zusatzdaten), sonst der Vorgabewert.</summary>
    private static int ExtraZahl(Node knoten, string schluessel, int vorgabe)
    {
        var extras = Extras(knoten);
        return extras is not null && extras.ContainsKey(schluessel) ? extras[schluessel].AsInt32() : vorgabe;
    }

    private static string ExtraText(Node knoten, string schluessel)
    {
        var extras = Extras(knoten);
        return extras is not null && extras.ContainsKey(schluessel) ? extras[schluessel].AsString() : "";
    }

    private static Godot.Collections.Dictionary? Extras(Node knoten) =>
        knoten.HasMeta("extras") && knoten.GetMeta("extras").VariantType == Variant.Type.Dictionary ? knoten.GetMeta("extras").AsGodotDictionary() : null;

    // ═════════════════════════════════════════════════════════════════════════
    //  Jedes Bild: der Raum folgt dem Kern
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Stufe, Einrichtung, Glut, Arbeiter, Werkstücke und Warenstapel nach dem Zustand des Betriebs – angefasst wird nur, was sich geändert hat.</summary>
    private void InnenModellAktualisieren(BetriebsAnsicht a, ModellRaumDaten md, Spielzeit zeit, bool arbeitszeit, bool arbeitet, double delta)
    {
        var b = a.Betrieb;
        var stufe = Modellstufe(b.Stufe);
        if (stufe != md.Stufe)
        {
            var erstes = md.Stufe == 0;
            md.Stufe = stufe;
            for (var i = 1; i <= 3; i++)
                if (md.Stufen[i] is { } teil) teil.Visible = i == stufe;
            foreach (var (knoten, abStufe) in md.StufenKnoten) knoten.Visible = stufe >= abStufe; // Sägehalle und ihre Tür
            md.ArbeiterStand = ""; // mehr Plätze: Arbeiter neu setzen
            md.Hell = -1;          // Lichter der Stufe
            if (!erstes && md.StufenKnoten.Count > 0) InnenRaeumeNeuPruefen(); // nach einem Ausbau steht der neue Raum sofort in der Leiste
        }

        if (a.Farbe != md.Hausfarbe)
        {
            md.Hausfarbe = a.Farbe;
            foreach (var stoff in md.Hausfarben) stoff.AlbedoColor = a.Farbe;
        }

        if (md.Wachplaetze.Count > 0) // die Wache: wer gerade im Haus ist und wer in der Zelle sitzt, bestimmt der Kern (Wachwesen.AnwesenheitJetzt, Gefangene); wach heißt: die Lampen brennen, der Schleifstein dreht
        {
            InnenWacheAktualisieren(a, md, b, stufe, delta);
            arbeitet |= md.WachWach;
        }

        if (md.Schreiberplaetze.Count > 0) // die Geldleihe: wer gerade am Pult sitzt und wer Kunde ist, bestimmt der Kern (Bankwesen.SchreiberJetzt, KundenJetzt); die Waage schwingt nur, wenn am Wiegetisch jemand wiegt
            InnenBankAktualisieren(a, md, b, stufe, delta);

        if (md.Diebesplaetze.Count > 0) // der Dieb: wer gerade im Haus ist, bestimmt der Kern (Diebeswesen.AnwesenheitJetzt); wach heißt: Kerzen brennen, der Schleifstein dreht
        {
            InnenDiebeAktualisieren(a, md, b, stufe, delta);
            arbeitet |= md.DiebWach;
        }

        var einrichtung = string.Join(",", b.Einrichtung.OrderBy(x => x));
        if (einrichtung != md.EinrichtungStand)
        {
            md.EinrichtungStand = einrichtung;
            foreach (var (kennung, knoten) in md.Einrichtung) knoten.Visible = b.HatEinrichtung(kennung);
            foreach (var (knoten, kennung) in md.Ersetzt) // Eisentür statt Holztür, Großer Blasebalg statt kleinem; ohne Ersatzteil im Modell (Gießerei) bleibt der Bestand stehen
                knoten.Visible = Eichentuer.Sicht(b.HatEinrichtung(kennung), md.Einrichtung.ContainsKey(kennung)).Holztuer; // genau eine Fassung: nach dem Kauf das Ersatzteil, nur wenn das Modell es hat
        }
        foreach (var klick in md.Klicks) // anklickbar nur, was zu sehen ist: Einrichtung nach dem Kauf, Tür und Raum ab ihrer Stufe
        {
            var sichtbar = klick.Knoten.IsVisibleInTree();
            if (klick.Form.Disabled == sichtbar) klick.Form.Disabled = !sichtbar;
        }

        if (arbeitet != md.Glueht)
        {
            md.Glueht = arbeitet;
            foreach (var stoff in md.Glut) stoff.EmissionEnergyMultiplier = arbeitet ? md.GlutAn : 0f;
            foreach (var horn in md.Laternenglas) horn.EmissionEnergyMultiplier = arbeitet ? 0.9f : 0f;
            foreach (var horn in md.Laternenhorn) horn.EmissionEnergyMultiplier = arbeitet ? LaternenhornSchein : 0f;
            foreach (var flamme in md.Flammen) flamme.Visible = arbeitet; // Kerzen und Esse brennen mit der Glut
            md.Hell = -1;
            if (md.Glut.Count > 0) GiRaumNeuAnlegen(); // SDFGI trägt die leuchtende Glut nur beim Anlegen ein (Stadtansicht.GlobaleBeleuchtung.cs)
        }
        if (Mathf.Abs(_raumHell - md.Hell) > 0.01f)
        {
            md.Hell = _raumHell;
            if (md.DampfStoff is { } dampf) dampf.AlbedoColor = new Color(0.5f, 0.5f, 0.5f).Lerp(new Color(0.9f, 0.9f, 0.87f), _raumHell); // unbeschattet: nachts dunkler, damit er nicht leuchtet
            foreach (var (licht, art, abStufe) in md.Lichter)
            {
                licht.Visible = stufe >= abStufe;
                licht.LightEnergy = art switch
                {
                    LichtArt.Glut => arbeitet || md.FeuerLichter.Contains(licht) ? GlutlichtAn : GlutlichtAus,
                    LichtArt.Lampe => arbeitet ? 0.55f + 0.5f * (1f - _raumHell) : 0.05f, // brennt wie die Laternenscheibe (Material „Glut“) nur bei der Arbeit, nachts heller
                    _ => 0.05f + 0.8f * _raumHell,
                };
                GiZwillingNachfuehren(licht); // der Zwilling für SDFGI leuchtet mit (Stadtansicht.GlobaleBeleuchtung.cs)
            }
        }

        InnenSpaeneAktualisieren(md, b, zeit);
        if (md.Animation is not null)
            InnenAnimationSetzen(md, !(md.Diebesplaetze.Count > 0 ? md.DiebBewegtRaum : md.Wachplaetze.Count > 0 ? md.WachBewegtRaum : md.Schreiberplaetze.Count > 0 ? md.BankBewegtRaum : arbeitet) ? AnimationStand.Ruht : _simulation!.Takt.IstPausiert ? AnimationStand.Haelt : AnimationStand.Laeuft, delta);
        if (md.Feuer is { } feuer && !Mathf.IsEqualApprox(feuer.SpeedScale, _simulation!.Takt.IstPausiert ? 0f : 1f)) feuer.SpeedScale = _simulation.Takt.IstPausiert ? 0f : 1f; // das Kaminfeuer brennt immer, steht aber bei Spielpause wie alles andere

        if (md.Diebesplaetze.Count == 0 && md.Wachplaetze.Count == 0 && md.Schreiberplaetze.Count == 0) InnenArbeiterAktualisieren(a, md, b, stufe, arbeitszeit, arbeitet, delta);
        EssenlichtNachfuehren(md, _simulation!.Takt.IstPausiert ? 0 : delta); // nach den Arbeitern: folgt dem Zug am Blasebalg
        InnenGaesteAktualisieren(a, md, b, delta);
        InnenGlaeubigeAktualisieren(a, md, b, delta);
        InnenDampfAktualisieren(md, stufe, arbeitet);
        InnenLagerAktualisieren(a, md, b);
        InnenAuslageAktualisieren(a, md, b);
    }

    /// <summary>
    /// Dampf steigt, solange das Werkstück seines Arbeitsplatzes im Gefäß steht (also an diesem Platz gearbeitet wird und die Stufe da ist); eine Quelle ohne Platz dampft bei jeder Arbeit.
    /// Ohne Arbeit hört die Quelle auf, was aufgestiegen ist, vergeht von allein. In der Spielpause stehen die Flecken still.
    /// </summary>
    private void InnenDampfAktualisieren(ModellRaumDaten md, int stufe, bool arbeitet)
    {
        var tempo = _simulation!.Takt.IstPausiert ? 0f : 1f;
        foreach (var quelle in md.Dampf)
        {
            var an = stufe >= quelle.AbStufe && (quelle.Platz is { Werkstueck: { } stueck } ? stueck.Visible : arbeitet);
            if (quelle.Teilchen.Emitting != an) quelle.Teilchen.Emitting = an;
            if (!Mathf.IsEqualApprox(quelle.Teilchen.SpeedScale, tempo)) quelle.Teilchen.SpeedScale = tempo;
        }
    }

    /// <summary>
    /// Führt die Animation „Arbeit“: Läuft die Arbeit, rückt die Phase um <paramref name="delta"/> weiter (Schleife); bei Spielpause bleibt sie stehen
    /// (danach geht es dort weiter); wird nicht gearbeitet (Feierabend, Ausfall, Stillstand), steht sie in der Ruhelage (Zeit 0, Phase 0).
    /// Die Pose wird selbst gesetzt (Seek), der Player läuft nicht von allein: So bleiben Raum und Figuren im Takt.
    /// </summary>
    private static void InnenAnimationSetzen(ModellRaumDaten md, AnimationStand stand, double delta)
    {
        if (md.Animation is not { } animation) return;
        if (stand != md.ArbeitStand)
        {
            md.ArbeitStand = stand;
            if (stand == AnimationStand.Ruht)
            {
                md.ArbeitPhase = 0;
                animation.Seek(0, true);
            }
        }
        if (stand != AnimationStand.Laeuft || delta <= 0) return;
        md.ArbeitPhase = (md.ArbeitPhase + delta) % md.ArbeitDauer;
        animation.Seek(SchleifenAnfang + md.ArbeitPhase, true);
    }

    /// <summary>Die Raumleiste hat sich geändert (z. B. kam die Sägehalle dazu); steht man in einem Raum, der nicht mehr zu betreten ist, geht es in den ersten.</summary>
    private void InnenRaeumeNeuPruefen()
    {
        if (_innen is null) return;
        var raeume = Zugaengliche(_innen).ToList();
        if (_raum is not null && raeume.Count > 0 && !raeume.Contains(_raum)) RaumZeigen(raeume[0]); // meldet RaumGewechselt: die Leiste baut sich neu
        else InnenRaeumeGeaendert?.Invoke();
    }

    /// <summary>Ab so vielen Minuten Arbeit am Tag (nach dem Arbeitsbeginn, ohne Stillstand) liegt die erste, zweite und dritte Menge Späne (Index 1–3): 10, 13 und 16 Uhr.</summary>
    private static readonly int[] SpaeneAbMinuten = { 0, 120, 300, 480 };

    /// <summary>
    /// Hobelspäne nach der Arbeit des Tages: keine, bis zwei Stunden gearbeitet wurde (10 Uhr), dann eine Menge, ab 13 Uhr mehr, ab 16 Uhr am meisten.
    /// Gezählt werden die Minuten seit Arbeitsbeginn ohne den Stillstand des Tages; ohne Arbeiter wird nicht gearbeitet. Zum Jahreswechsel
    /// (der Tag beginnt um 4 Uhr) ist alles weggefegt. Reine Darstellung, angefasst wird nur bei einer neuen Menge.
    /// </summary>
    private void InnenSpaeneAktualisieren(ModellRaumDaten md, Betrieb b, Spielzeit zeit)
    {
        if (md.Spaene.All(x => x is null)) return;
        var arbeitsminuten = b.Arbeitsminuten;
        var gearbeitet = b.Belegt > 0
            ? Math.Clamp(zeit.UhrzeitInMinuten - Stadtwirtschaft.Arbeitsbeginn, 0, arbeitsminuten) - b.StillstandMinuten
            : 0;
        var menge = 0;
        for (var i = 1; i < SpaeneAbMinuten.Length; i++)
            if (gearbeitet >= SpaeneAbMinuten[i]) menge = i;
        if (menge == md.SpaeneStand) return;
        md.SpaeneStand = menge;
        for (var i = 1; i < md.Spaene.Length; i++)
            if (md.Spaene[i] is { } spaene) spaene.Visible = i == menge;
    }

    /// <summary>
    /// Farbe des Werkstücks auf der Werkbank. Meist die Farbe der Ware; in der Tischlerei ist das Stück Holz: der Ton der Ware „Holz“, in der Maurerei Stein: der Ton
    /// der Ware „Granit“, jeweils nur zu einem Zehntel zur Warenfarbe getönt, damit man den Wechsel der Ware noch ahnt (ein hellblauer Klotz auf dem Stamm wirkte wie ein Fremdkörper).
    /// Ebenso beim Prediger an den beiden Plätzen der Sakristei: Wachs im Trog (Platz 1) und Papierbrei in der Bütte (Platz 2) – die Arbeiter wechseln die Ware, aber der Brei wäre sonst wachsgelb, sobald dort Kerzen gezogen werden.
    /// </summary>
    private static Color WerkstueckFarbe(Werkstil stil, int platz, string ware) => (stil, platz) switch
    {
        (Werkstil.Tischlerei, _) => Warenfarbe("Holz").Lerp(Warenfarbe(ware), 0.1f),
        (Werkstil.Maurerei, _) => Warenfarbe("Granit").Lerp(Warenfarbe(ware), 0.1f),
        (Werkstil.Kirche, 1) => Warenfarbe("Kerze").Lerp(Warenfarbe(ware), 0.1f),   // das Wachs im Trog bleibt Wachs, wer auch immer am Platz arbeitet
        (Werkstil.Kirche, 2) => Warenfarbe("Papier").Lerp(Warenfarbe(ware), 0.1f),  // der Brei in der Bütte bleibt Papierbrei; Buch (3) und Reliquiar (4) tragen die Farbe der Ware
        _ => Warenfarbe(ware),
    };

    /// <summary>
    /// Je Arbeiter eine Figur am nächsten freien Arbeitsplatz (Reihenfolge der Nummern), mit der Bewegung des Platzes – nur zur Arbeitszeit und
    /// nicht während eines Ausfalls. Gearbeitet wird, solange der Betrieb arbeitet und seine Ware nicht stillsteht; sonst stehen sie da.
    /// </summary>
    private void InnenArbeiterAktualisieren(BetriebsAnsicht a, ModellRaumDaten md, Betrieb b, int stufe, bool arbeitszeit, bool arbeitet, double delta)
    {
        var w = _simulation?.Wirtschaft;
        if (w is null) return;
        var zeilen = w.Werkstaetten.Arbeiterliste(b);
        var stand = $"{stufe}|" + string.Join(",", zeilen.Select(z => $"{z.Nummer}:{z.Arbeitskraft}"));
        if (stand != md.ArbeiterStand)
        {
            md.ArbeiterStand = stand;
            ArbeiterNeuStellen(a, md, zeilen, stufe);
        }

        var still = new HashSet<string>(w.Werkstaetten.WarenInArbeit(b).Where(x => x.Stillstand is not null).Select(x => x.Ware));
        var bewegt = !_simulation!.Takt.IstPausiert;
        var werkstueckStand = new List<string>();
        foreach (var zeile in zeilen)
        {
            if (!md.Arbeiter.TryGetValue(zeile.Nummer, out var arbeiter)) continue;
            var da = arbeitszeit && zeile.FaelltAusBis is null || FigurProbeOption is not null; // Prüfhilfe --figurprobe: immer bei der Arbeit
            if (arbeiter.Halter.Visible != da) arbeiter.Halter.Visible = da;
            if (arbeiter.Klick.Disabled == da) arbeiter.Klick.Disabled = !da; // Einsteigen setzt alle Klickflächen an: abgleichen
            var arbeitet1 = da && arbeitet && !still.Contains(zeile.Ware) || FigurProbeOption is not null;
            var bewegung = arbeitet1 ? FigurBewegungVon(arbeiter) : "Stehen";
            // Bewegungen, deren Hand oder Fuß ein bewegtes Teil des Raums führt (Animation „Arbeit“, siehe RaumTakt): Die Figur läuft in dessen Takt, nicht mit eigener Startphase und Tempo.
            var eigene = bewegung == arbeiter.Platz.Bewegung; // sonst steht sie oder hilft sich mit „Gebeugt“
            var takt = eigene && md.Animation is not null ? arbeiter.Platz.Takt : 0;
            if (bewegung != arbeiter.Bewegung)
            {
                arbeiter.Bewegung = bewegung;
                BewegungSetzen(arbeiter.Figur, bewegung, takt > 0 ? 1f : (float)Mathf.Clamp(zeile.TempoFaktor, 0.5, 1.5), eigene ? arbeiter.Platz.Werkzeug : null);
                // Schmiede: Der Zuggriff am Blasebalg kommt zur Hand, solange jemand zieht, sonst hängt er senkrecht (Stadtansicht.SchmiedAusstattung.cs).
                if (arbeiter.Platz.Bewegung == "Blasebalg")
                    SchmiedBalgGriffStellen(md.Wurzel, arbeiter.Figur.Probe ? Schmiedmodell.BalgGriffHand(arbeiter.Volk, arbeiter.Frau, bewegung) : null);
            }
            if (da && takt > 0)
            {
                // Phase des Raums in der Schleife des Platzes (Sekunden: Drechseln 1, Gatter 2, Sägen 1, Schleifen 1,2), umgerechnet auf die Schleife der Figur
                arbeiter.Figur.Phase = md.ArbeitPhase % takt / takt * arbeiter.Figur.Dauer;
                FigurBewegen(arbeiter.Figur, 0);
            }
            else if (da && (bewegt || arbeiter.Figur.Neu)) FigurBewegen(arbeiter.Figur, bewegt ? delta : 0); // in der Pause nur die erste Pose der neuen Bewegung setzen
            var gewaehlt = _gewaehlt.Contains(zeile.Nummer);
            FigurHervorheben(arbeiter.Figur, gewaehlt || _hoverArbeiter == zeile.Nummer);
            if (arbeiter.Ring.Visible != gewaehlt) arbeiter.Ring.Visible = gewaehlt;
            werkstueckStand.Add($"{arbeiter.Platz.Nr}:{(arbeitet1 ? zeile.Ware : "")}");
        }
        var stueck = $"{stufe}|" + string.Join(",", werkstueckStand);
        if (stueck == md.WerkstueckStand) return;
        md.WerkstueckStand = stueck;
        foreach (var platz in md.Plaetze)
        {
            if (platz.Werkstueck is null) continue;
            var ware = werkstueckStand.FirstOrDefault(s => s.StartsWith($"{platz.Nr}:"))?.Split(':', 2)[1] ?? "";
            if (ware != "" && platz.AbStufe <= stufe)
            {
                WerkstueckWechseln(platz, b.Artdaten.Beruf, ware, stufe);
                platz.WerkstueckStoff!.AlbedoColor = WerkstueckFarbe(a.Stil, platz.Nr, ware);
                platz.Werkstueck.Visible = true;
            }
            else platz.Werkstueck.Visible = false;
        }
    }

    /// <summary>
    /// Name der Bewegung in den Figurenmodellen: die Bewegung des Arbeitsplatzes. Kennt das Modell sie noch nicht, hilft sich die Figur mit
    /// „Gebeugt“ (arbeitet vorgebeugt), sonst bleibt sie stehen.
    /// </summary>
    private static string FigurBewegungVon(ModellArbeiter arbeiter)
    {
        var spieler = arbeiter.Figur.Spieler;
        if (spieler.HasAnimation(arbeiter.Platz.Bewegung)) return arbeiter.Platz.Bewegung;
        return spieler.HasAnimation("Gebeugt") ? "Gebeugt" : "Stehen";
    }

    private void ArbeiterNeuStellen(BetriebsAnsicht a, ModellRaumDaten md, IReadOnlyList<ArbeiterZeile> zeilen, int stufe)
    {
        foreach (var alt in md.Arbeiter.Values)
        {
            a.Raumklicks.Remove(alt.Klick);
            alt.Halter.GetParent()?.RemoveChild(alt.Halter);
            alt.Halter.QueueFree();
        }
        md.Arbeiter.Clear();
        var plaetze = FigurProbePlaetze(md.Plaetze.Where(p => p.AbStufe <= stufe).ToList(), a.Betrieb.Name); // Prüfhilfe --figurprobe: Platz mit dem Clip zuerst
        var erster = true;
        foreach (var (zeile, platz) in zeilen.OrderBy(z => z.Nummer).Zip(plaetze))
        {
            // Der Anker blickt mit −Z auf sein Werkstück, die Figur mit +Z: um 180° gedreht einsetzen.
            var halter = new Node3D { Rotation = new Vector3(0, Mathf.Pi, 0) };
            platz.Anker.AddChild(halter);
            // Aussehen aus dem Baukasten (Rezept des echten Arbeiters). Schmiede (Gießerei), Menschen: die Passanten-Figur mit Skelett und der
            // Arbeitsbewegung samt Werkzeug (tools/modelle/passanten_arbeit.py; ersetzt seit 14.11.2026 den KI-Schmied); alle übrigen Arbeiter
            // vorerst im alten Rig
            var rezept = FigurProbeRezept(FigurenBaukasten.Von(zeile, _wirtschaft?.UrsprungsName(a.Betrieb.Name) ?? a.Betrieb.Name), zeile.Nummer); // Prüfhilfe --figurprobe: Volk und Geschlecht der Option
            var aussehen = AussehenAusRezept(rezept);
            var passant = a.Stil == Werkstil.Giesserei && aussehen.Volk == Volk.Mensch || FigurProbeOption is not null;
            if ((passant ? BaukastenFigurEinsetzen(halter, rezept, platz.Bewegung, platz.Bewegung) : FigurEinsetzen(halter, aussehen, rezept.Nummer)) is not { } figur)
            {
                halter.QueueFree();
                continue;
            }
            // Wer sitzt (Feinarbeit), hat die Hüfte auf Sitzhöhe des Menschen: kleine Völker sitzen höher, Orks tiefer (wie die Sitzenden im Dom).
                        if (platz.Bewegung is "Feinarbeit" or "Schreiben") halter.Position = new Vector3(0, SitzKniehoehe - figur.Kniehoehe, 0);
            var tritt = figur.Probe ? TrittAnwenden(figur, aussehen.Volk, aussehen.Frau, platz.Bewegung) : "altes Rig"; // Hocker der kleinen Völker (ArbeitsTritt)
            if (erster) FigurProbeWerkraumMelden(a.Betrieb.Name, platz, tritt); // Prüfhilfe: Log
            erster = false;
            var koerper = new StaticBody3D();
            koerper.SetMeta("innen", "arbeiter:" + zeile.Nummer);
            var form = new CollisionShape3D { Shape = new CapsuleShape3D { Radius = 0.38f, Height = 1.75f }, Position = new Vector3(0, 0.88f, 0) };
            koerper.AddChild(form);
            halter.AddChild(koerper);
            a.Raumklicks.Add(form);
            var ring = new MeshInstance3D
            {
                Mesh = new TorusMesh { InnerRadius = 0.46f, OuterRadius = 0.58f, RingSegments = 6, Rings = 24 },
                MaterialOverride = AuswahlRing(), Position = new Vector3(0, 0.04f, 0), Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            halter.AddChild(ring);
            RaumEbeneUebernehmen(halter);
            if (md.Essenlichter.Count > 0) EssenwerferSetzen(halter);
            md.Arbeiter[zeile.Nummer] = new ModellArbeiter
            {
                Nummer = zeile.Nummer, Figur = figur, Halter = halter, Platz = platz, Klick = form, Ring = ring, Volk = aussehen.Volk, Frau = aussehen.Frau,
            };
        }
        SchmiedBalgGriffStellen(md.Wurzel, null); // senkrecht, bis jemand zieht (InnenArbeiterAktualisieren)
        BaukastenMelden($"Werkstatt {a.Betrieb.Name}", md.Arbeiter.Count);
        if (_gewaehlt.RemoveWhere(n => !md.Arbeiter.ContainsKey(n)) > 0) ArbeiterAuswahlGeaendert?.Invoke(); // Gegangene sind nicht mehr gewählt
    }

    /// <summary>Kniehöhe des Menschen (Meter): Der Hocker der Feinarbeit ist für ihn gebaut.</summary>
    private const float SitzKniehoehe = 0.50f;

    private static StandardMaterial3D? _auswahlRing;

    /// <summary>Das goldene Material der Auswahlringe (ohne Schattierung, damit es im dunklen Raum leuchtet).</summary>
    private static StandardMaterial3D AuswahlRing() => _auswahlRing ??= new StandardMaterial3D
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(0.98f, 0.82f, 0.35f),
    };

    // ═════════════════════════════════════════════════════════════════════════
    //  Warenstapel
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Je Ware im Betrieb ein Stapel Kisten an einem <c>Lager_&lt;n&gt;</c>: Holzkisten mit Brandzeichen, Eisenbündel
    /// (<see cref="Warenbehaelter"/>) oder Quader in der Farbe der Ware, die Höhe nach dem Anteil am vollen Lager.
    /// Erst Zutaten, dann das Produkt, dann was sonst im Lager liegt (wie bei den alten Räumen).
    /// </summary>
    private void InnenLagerAktualisieren(BetriebsAnsicht a, ModellRaumDaten md, Betrieb b)
    {
        var waren = Warenbehaelter.Stapelwaren(b.Zutaten.Keys, b.Produkt, b.Lager.Keys, md.Stapel.Select(s => s.Ware));
        foreach (var ware in waren)
        {
            var stapel = md.Stapel.FirstOrDefault(s => s.Ware == ware);
            if (stapel is null)
            {
                if (md.Stapel.Count >= md.Lagerplaetze.Count) continue;
                stapel = StapelBauen(a, md, md.Lagerplaetze[md.Stapel.Count], ware);
                md.Stapel.Add(stapel);
                EngeStapelGerade(md, stapel);
            }
            var menge = b.ImLager(ware);
            if (stapel.Klick.Disabled == (menge > 0)) stapel.Klick.Disabled = menge <= 0; // leere Stapel sind nicht anklickbar
            // Das Schild sieht durch Wände (kein Tiefentest): nur im Lager zeigen, und nur bei Ware
            var schildSichtbar = menge > 0 && _raum?.Kennung == RaumLager;
            if (stapel.Schild.Visible != schildSichtbar) stapel.Schild.Visible = schildSichtbar;
            var stand = $"{menge}/{b.LagerKapazitaetJeWare}";
            if (stand == stapel.Stand) continue;
            stapel.Stand = stand;
            var kisten = menge <= 0 ? 0 : Math.Clamp((int)Math.Ceiling(StapelHoehe * menge / (double)b.LagerKapazitaetJeWare), 1, StapelHoehe);
            for (var i = 0; i < stapel.Kisten.Length; i++) stapel.Kisten[i].Visible = i < kisten;
            stapel.Schild.Text = $"{ware} {menge}";
            stapel.Schild.Position = new Vector3(0, stapel.Behaelter.Schild(kisten), 0);
        }
    }

    private LagerStapel StapelBauen(BetriebsAnsicht a, ModellRaumDaten md, Node3D platz, string ware)
    {
        var behaelter = BehaelterVon(ware);
        var stoff = behaelter.HatModell ? null : Material(Warenfarbe(ware));
        var kisten = new MeshInstance3D[StapelHoehe];
        for (var i = 0; i < kisten.Length; i++)
        {
            kisten[i] = behaelter.HatModell
                ? WarenkisteBauen(behaelter, ware, Warenbehaelter.Fassung(NummerImNamen(platz), i))
                : new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.78f, 0.42f, 0.62f) }, MaterialOverride = stoff };
            kisten[i].Visible = false;
            platz.AddChild(kisten[i]);
        }
        StapelStellen(kisten, behaelter, gerade: false);
        var schild = Beschriftung(ware, Vector3.Zero, 18, platz);
        schild.Position = new Vector3(0, 0.7f, 0);
        var koerper = new StaticBody3D();
        koerper.SetMeta("innen", "ware:" + ware);
        var form = new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.85f, 2.3f, 0.7f) }, Position = new Vector3(0, 1.15f, 0), Disabled = true };
        koerper.AddChild(form);
        platz.AddChild(koerper);
        a.Raumklicks.Add(form);
        RaumEbeneUebernehmen(platz);
        return new LagerStapel { Wurzel = platz, Kisten = kisten, Behaelter = behaelter, Schild = schild, Klick = form, Koerper = koerper, Ware = ware };
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Auslage im Laden
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>So viele Gefäße hat eine volle Reihe (wie die Kisten eines vollen Stapels).</summary>
    private const int AuslageReihe = 5;

    /// <summary>Abstand der Gefäße in der Reihe (Meter); der Platz im Regal ist 0,85 m breit.</summary>
    private const float AuslageAbstand = 0.17f;

    /// <summary>In dieser Reihenfolge füllt sich die Reihe: erst die Mitte, dann abwechselnd links und rechts.</summary>
    private static readonly int[] AuslageFolge = { 2, 1, 3, 0, 4 };

    private static StandardMaterial3D? _auslageKork, _auslageMessing;
    private static readonly Dictionary<string, Mesh> _auslageNetze = new();

    /// <summary>Die Netze der Gefäße (Flaschenbauch, Hals, Kork, Tiegel, Deckel, beim Parfumeur Flakon und Phiole), alle Reihen teilen sie.</summary>
    private static Mesh AuslageNetz(string art) => _auslageNetze.TryGetValue(art, out var netz) ? netz : _auslageNetze[art] = art switch
    {
        "Bauch" => new CylinderMesh { TopRadius = 0.046f, BottomRadius = 0.062f, Height = 0.16f, RadialSegments = 12, Rings = 1 },
        "Hals" => new CylinderMesh { TopRadius = 0.020f, BottomRadius = 0.026f, Height = 0.09f, RadialSegments = 10, Rings = 1 },
        "Kork" => new CylinderMesh { TopRadius = 0.026f, BottomRadius = 0.022f, Height = 0.035f, RadialSegments = 10, Rings = 1 },
        "Tiegel" => new CylinderMesh { TopRadius = 0.062f, BottomRadius = 0.066f, Height = 0.105f, RadialSegments = 12, Rings = 1 },
        // Parfumeur: Flakon mit achteckigem Bauch, kurzem Hals und Kugelstöpsel; schlanke Phiole mit Korken
        "FlakonBauch" => new CylinderMesh { TopRadius = 0.052f, BottomRadius = 0.064f, Height = 0.12f, RadialSegments = 8, Rings = 1 },
        "FlakonHals" => new CylinderMesh { TopRadius = 0.018f, BottomRadius = 0.022f, Height = 0.05f, RadialSegments = 8, Rings = 1 },
        "Stoepsel" => new SphereMesh { Radius = 0.03f, Height = 0.06f, RadialSegments = 10, Rings = 5 },
        "PhioleBauch" => new CylinderMesh { TopRadius = 0.026f, BottomRadius = 0.04f, Height = 0.19f, RadialSegments = 10, Rings = 1 },
        "PhioleKork" => new CylinderMesh { TopRadius = 0.022f, BottomRadius = 0.018f, Height = 0.03f, RadialSegments = 8, Rings = 1 },
        _ => new CylinderMesh { TopRadius = 0.066f, BottomRadius = 0.07f, Height = 0.03f, RadialSegments = 12, Rings = 1 }, // Deckel
    };

    /// <summary>
    /// Im Laden steht je Fertigware des Hauses (<c>Betriebsart.Produkte</c>, der Reihe nach an <c>Auslage_1</c> …) eine Reihe Flaschen und Tiegel in der Farbe der Ware, so viele
    /// wie der Anteil am vollen Lager (höchstens fünf, mindestens eines, solange etwas im Lager liegt). Ein Platz bleibt einer Ware treu, auch wenn ihr Lager leer ist.
    /// Ein Klick auf die Reihe öffnet das Lager der Ware (wie bei den Stapeln im Dachboden).
    /// </summary>
    private void InnenAuslageAktualisieren(BetriebsAnsicht a, ModellRaumDaten md, Betrieb b)
    {
        if (md.Auslageplaetze.Count == 0) return;
        var produkte = b.Artdaten.Produkte;
        while (md.Auslagen.Count < md.Auslageplaetze.Count) md.Auslagen.Add(null);
        for (var i = 0; i < md.Auslageplaetze.Count; i++)
        {
            var ware = i < produkte.Count ? produkte[i] : "";
            var menge = ware == "" ? 0 : b.ImLager(ware);
            var platz = md.Auslagen[i];
            if (platz is null)
            {
                if (menge <= 0 || !IstDaAbStufe(md.Auslageplaetze[i], md, md.Stufe)) continue;
                md.Auslagen[i] = platz = AuslageBauen(a, md.Auslageplaetze[i], md.Stufe);
            }
            var kapazitaet = Math.Max(1, b.LagerKapazitaetJeWare);
            var stand = $"{ware}|{menge}/{kapazitaet}";
            if (stand != platz.Stand)
            {
                platz.Stand = stand;
                if (ware != platz.Ware)
                {
                    platz.Ware = ware;
                    platz.Stoff.AlbedoColor = Warenfarbe(ware);
                    foreach (var teil in platz.Farbteile) teil.SetInstanceShaderParameter("warenfarbe", platz.Stoff.AlbedoColor.SrgbToLinear());
                    platz.Klick.GetParent().SetMeta("innen", "ware:" + ware);
                }
                var anzahl = menge <= 0 ? 0 : Math.Clamp((int)Math.Ceiling(AuslageReihe * menge / (double)kapazitaet), 1, AuslageReihe);
                for (var k = 0; k < AuslageReihe; k++) platz.Gefaesse[AuslageFolge[k]].Visible = k < anzahl;
                platz.Schild.Text = $"{ware} {menge}";
            }
            var aktiv = menge > 0 && platz.Anker.IsVisibleInTree(); // ohne Ware oder ohne Laden (Stufe 1) nicht anklickbar
            if (platz.Klick.Disabled == aktiv) platz.Klick.Disabled = !aktiv;
            var schildSichtbar = aktiv && _raum?.Kennung == RaumLaden; // das Schild sieht durch Wände: nur im Laden
            if (platz.Schild.Visible != schildSichtbar) platz.Schild.Visible = schildSichtbar;
        }
    }

    /// <summary>
    /// Baut die fünf Gefäße einer Reihe am Anker (Mitte der Brettoberkante, −Z zeigt in den Laden): abwechselnd Flasche und Tiegel, beim Parfumeur (Siederei) abwechselnd
    /// Flakon mit Kugelstöpsel und schlanke Phiole, alle unsichtbar, bis Ware da ist.
    /// Die Farbe der Ware trägt ein Material je Reihe, Hals, Kork und Deckel sind aus dunklem Holz und Wachs, die Stöpsel der Flakons aus Messing.
    /// </summary>
    private AuslagePlatz AuslageBauen(BetriebsAnsicht a, Node3D anker, int stufe)
    {
        var stoff = Material(Colors.White);
        stoff.Roughness = 0.45f;
        _auslageKork ??= Material(new Color(0.34f, 0.23f, 0.14f));
        _auslageMessing ??= Material(new Color(0.72f, 0.56f, 0.24f));
        var duft = a.Stil == Werkstil.Siederei;
        var farbteile = new List<MeshInstance3D>();
        var gefaesse = new Node3D[AuslageReihe];
        for (var i = 0; i < AuslageReihe; i++)
        {
            var gefaess = new Node3D
            {
                Position = new Vector3((i - AuslageReihe / 2) * AuslageAbstand, 0, ((i * 7) % 3 - 1) * 0.03f),
                RotationDegrees = new Vector3(0, i * 53 % 360, 0),
                Visible = false,
            };
            anker.AddChild(gefaess);
            gefaesse[i] = gefaess;
            if (RegalPropAnlegen(a.Betrieb.Artdaten.Beruf, anker, stufe, i, gefaess, farbteile)) continue;
            MeshInstance3D Teil(string art, float hoehe, StandardMaterial3D material) => new() { Mesh = AuslageNetz(art), MaterialOverride = material, Position = new Vector3(0, hoehe, 0) };
            if (duft && i % 2 == 0) // Flakon: achteckiger Bauch, Hals, Kugelstöpsel aus Messing
            {
                gefaess.AddChild(Teil("FlakonBauch", 0.06f, stoff));
                gefaess.AddChild(Teil("FlakonHals", 0.145f, stoff));
                gefaess.AddChild(Teil("Stoepsel", 0.2f, _auslageMessing));
            }
            else if (duft) // Phiole: schlankes Fläschchen mit Kork
            {
                gefaess.AddChild(Teil("PhioleBauch", 0.095f, stoff));
                gefaess.AddChild(Teil("PhioleKork", 0.205f, _auslageKork));
            }
            else if (i % 2 == 0) // Flasche: Bauch, Hals, Kork
            {
                gefaess.AddChild(Teil("Bauch", 0.08f, stoff));
                gefaess.AddChild(Teil("Hals", 0.205f, stoff));
                gefaess.AddChild(Teil("Kork", 0.268f, _auslageKork));
            }
            else // Tiegel mit Deckel
            {
                gefaess.AddChild(Teil("Tiegel", 0.0525f, stoff));
                gefaess.AddChild(Teil("Deckel", 0.12f, _auslageKork));
            }
        }
        var schild = Beschriftung("", Vector3.Zero, 12, anker);
        schild.Position = new Vector3(0, 0.38f, 0);
        schild.Visible = false;
        var koerper = new StaticBody3D();
        koerper.SetMeta("innen", "ware:");
        var form = new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.85f, 0.39f, 0.32f) }, Position = new Vector3(0, 0.195f, 0), Disabled = true };
        koerper.AddChild(form);
        anker.AddChild(koerper);
        a.Raumklicks.Add(form);
        RaumEbeneUebernehmen(anker);
        return new AuslagePlatz { Anker = anker, Gefaesse = gefaesse, Farbteile = farbteile, Stoff = stoff, Klick = form, Schild = schild };
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Namen unter der Maus
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Der Name eines Bedienungsstücks auf seinem Schild: Das Personalbuch, das Hoftor und die Werkzeugwand heißen immer so, die anderen nach dem Knoten
    /// (Amboss, Werkbank, Hobelbank …); Umlaute stehen im Knotennamen umschrieben (<c>Kraeutertisch</c>), das Schild schreibt sie aus.
    /// </summary>
    private static string BedienungName(Werkstil stil, string tafel, string ding) => (tafel, ding) switch
    {
        ("Personal", _) => "Personalbuch",
        ("Kontor", _) => "Kontorbuch",
        ("Auftraege", _) => "Kartentisch – Aufträge",
        ("Wache", _) => "Wachplan",
        ("Bank", _) => "Hauptbuch",
        ("Lager", "Tresor") => "Tresor",
        ("Lager", "Waffen") => "Waffenkammer",
        ("Lager", "Beute") => "Diebesgut",
        ("Karren", _) => "Hoftor",
        ("Einrichten", "Waffenstaender") => "Waffenständer",
        ("Einrichten", _) => "Werkzeugwand",
        ("Lager", "Bretter") => "Bretterstapel",
        ("Lager", "Quader") => "Quaderstapel",
        ("Lager", "Kraeuter") => "Kräuterbündel",
        ("Lager", "Koerbe") => "Blütenkörbe",
        ("Lager", "Faesser") => "Fässer",
        ("Produktion", "Kerzen") when stil == Werkstil.Kirche => "Wachsherd",
        ("Produktion", "Buette") => "Bütte",
        ("Produktion", "Kessel") when stil == Werkstil.Siederei => "Brennkessel",
        (_, "Kraeutertisch") => "Kräutertisch",
        _ => ding,
    };

    /// <summary>
    /// Die Gegenstände des betretenen Raums, die man anklicken kann, nach den Tafeln geordnet (Buch, Werkbank, Lager, Hoftor, Werkzeugwand …) – für den Hinweis beim Betreten.
    /// Leer, wenn das Haus kein Modell hat.
    /// </summary>
    public string InnenBedienungen => _innen is BetriebsAnsicht { Modellraum: { } md } a
        ? string.Join(", ", md.Bedienungen.Where(x => IstDaAbStufe(x.Knoten, md, Modellstufe(a.Betrieb.Stufe)))
            .OrderBy(x => Array.IndexOf(BedienungTafeln, x.Tafel)).Select(x => BedienungName(a.Stil, x.Tafel, x.Name)).Distinct())
        : "";

    /// <summary>Gibt es den Knoten in dieser Betriebsstufe? Nicht, wenn er selbst oder einer seiner Vorfahren (der Laden, der Turm) erst später dazukommt (<see cref="ModellRaumDaten.StufenKnoten"/>).</summary>
    private static bool IstDaAbStufe(Node knoten, ModellRaumDaten md, int stufe) =>
        md.StufenKnoten.All(x => stufe >= x.AbStufe || !(x.Knoten == knoten || x.Knoten.IsAncestorOf(knoten)));

    private static readonly string[] BedienungTafeln = { "Personal", "Auftraege", "Wache", "Bank", "Produktion", "Lager", "Karren", "Einrichten" };

    /// <summary>Der Text zum Schild an der Maus: erste Zeile der Name, darunter in kleiner Schrift, was ein Klick tut. Leer: nichts anzeigen.</summary>
    private (string Name, string Hinweis) InnenText(BetriebsAnsicht a, string tag)
    {
        var teile = tag.Split(':');
        var w = _simulation?.Wirtschaft;
        switch (teile[0])
        {
            case "bedienung" when teile.Length >= 3:
                return (BedienungName(a.Stil, teile[1], teile[2]), teile[1] switch
                {
                    "Personal" => "Klick: Arbeiter einstellen, befördern, entlassen, Lohn und Prämie",
                    "Kontor" => "Klick: Jahresrechnung, Rivalen, Umsätze und Verlauf",
                    "Auftraege" => "Klick: Aufträge, Banden und Erpresserbriefe im Hinterzimmer",
                    "Wache" => "Klick: Wachplan – Streife, Geleit, Zelle, Sold und Razzien",
                    "Bank" => "Klick: Bankgeschäft – Kasse, Zins für Häuser und offene Kredite",
                    "Produktion" => "Klick: Waren herstellen und Arbeiter zuteilen",
                    "Lager" when teile[2] == "Waffen" => "Klick: Waffenkammer und ihre Wirkung auf den Sold",
                    "Lager" when teile[2] == "Tresor" => "Klick: Tresor – Kasse und was sie schützt",
                    "Lager" => a.Betrieb.IstWerkstatt ? "Klick: Lager der Werkstatt" : "Klick: Bestand und Zurückhalten",
                    "Karren" => "Klick: Karren des Hauses",
                    "Einrichten" => "Klick: Einrichtung kaufen",
                    _ => "",
                });
            case "tuer" when teile.Length >= 4:
                return (string.Join(':', teile[3..]), "Klick: Raum wechseln");
            case "tuer" when teile.Length >= 3:
                return (teile[2] switch
                {
                    "Lager" => "Tür zum Lager", "Saege" => "Tür zur Sägehalle", "Huette" => "Tür zur Bauhütte", "Laden" => "Tür zum Laden", "Turm" => "Tür zum Laborturm", "Pavillon" => "Tür zum Duftpavillon", "Kueche" => "Tür zur Küche", "Saal" => "Tür zum Saal", "Kirche" => "Tür ins Kirchenschiff", "Skriptorium" => "Tür zum Skriptorium", "Schatzkammer" => "Tür zur Schatzkammer", "Schlafboden" => "Leiter zum Schlafboden", "Gildenhalle" => "Tür zur Gildenhalle", "Zelle" => "Tür zur Arrestzelle", "Uebung" => "Tür zur Übungshalle", "Hauptmann" => "Tür zur Hauptmannsstube", "Pfand" => "Tür zur Pfandkammer", "Kontor" => "Tür zum Kontor", "Empfang" => "Tür zum Empfang", "Tresor" => "Tür zum Tresorturm",
                    _ => "Tür zum Werkraum",
                }, "Klick: Raum wechseln");
            case "einrichtung" when teile.Length >= 2:
                var stueck = w?.Werkstaetten.Einrichtungsliste(a.Betrieb).FirstOrDefault(e => e.Kennung == teile[1]);
                return (stueck?.Name ?? teile[1], stueck is null ? "" : "Eingerichtet: " + stueck.Wirkung);
            case "gefangener" when teile.Length >= 2 && int.TryParse(teile[1], out var zelle):
                return GefangenerText(a, zelle);
            case "kunde" when teile.Length >= 2 && int.TryParse(teile[1], out var kundenplatz):
                return KundeText(a, kundenplatz);
            case "gast":
                return ("Gast", SchaenkePlaetzeText(a));
            case "barde":
                return ("Barde", "spielt zur Laute");
            case "glaeubiger":
                return ("Gläubiger", "");
            case "prediger":
                return ("Prediger", "predigt von der Kanzel");
            case "ware" when teile.Length >= 2:
                var kapazitaet = a.Betrieb.LagerKapazitaetJeWare;
                return (teile[1], $"{a.Betrieb.ImLager(teile[1])} von {kapazitaet} im Lager");
            case "arbeiter" when teile.Length >= 2 && int.TryParse(teile[1], out var nr):
                var zeile = w?.Werkstaetten.Arbeiterliste(a.Betrieb).FirstOrDefault(z => z.Nummer == nr);
                if (zeile is null) return ("", "");
                if (a.Modellraum is { Diebesplaetze.Count: > 0 } diebraum) return DiebText(diebraum, zeile, _gewaehlt.Contains(nr));
                if (a.Modellraum is { Wachplaetze.Count: > 0 } wachraum) return WacheText(wachraum, zeile, _gewaehlt.Contains(nr));
                if (a.Modellraum is { Schreiberplaetze.Count: > 0 } bankraum) return SchreiberText(bankraum, zeile, _gewaehlt.Contains(nr));
                return ($"{zeile.Arbeitskraft} Nr. {zeile.Nummer}", $"arbeitet an: {zeile.Ware} · Laune {Zahlenformat.Ganz(zeile.Laune)}"
                                                                    + (_gewaehlt.Contains(nr) ? " · ausgewählt" : ""));
        }
        return ("", "");
    }

    /// <summary>
    /// Die Sitzplätze der Schänke in dieser Stunde aus dem Kern (<see cref="Gastwirtschaft.Platzbelegung"/>), dazu „heute kein Platz“, wenn Gäste dieses Jahr (= dieser Spieltag) keinen fanden
    /// (<see cref="Gaestebuch.Voll"/>). Leer, wenn das Haus keine Schänke ist.
    /// </summary>
    private string SchaenkePlaetzeText(BetriebsAnsicht a)
    {
        if (_simulation?.Wirtschaft?.Gastwirtschaft is not { IstAktiv: true } g || g.Platzbelegung(a.Betrieb) is not { } p) return "";
        var voll = g.DiesesJahr(a.Betrieb).Voll;
        return $"Plätze: {Zahlenformat.Ganz(p.Belegt)} belegt / {Zahlenformat.Ganz(p.Frei)} frei"
               + (voll > 0 ? $" · heute kein Platz für {Zahlenformat.Ganz(voll)} Gäste" : "");
    }
}
