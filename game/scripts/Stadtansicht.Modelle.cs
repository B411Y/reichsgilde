using Godot;
using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

namespace Reichsgilde;

/// <summary>
/// Die gemeinsame Einsetz-Hilfe für Modelle aus Blender (<c>game/assets/modelle/&lt;unterordner&gt;/*.glb</c>) – zehnter Teil der <c>partial class Stadtansicht</c>.
/// Wohnhäuser der Spielhäuser, Einwohnerhäuser und Werkstätten setzen ihre Modelle alle über <see cref="ModellEinsetzen"/> ein:
/// Laden (jede Datei nur einmal), Zustände nach Namen schalten, Hausfarbe, Ruß, Fahne, Fensterlicht und Ankerpunkte.
/// Konventionen der Modelle: <c>docs/bereiche/darstellung.md</c>.
/// </summary>
public partial class Stadtansicht
{
    // ═════════════════════════════════════════════════════════════════════════
    //  Laden
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Die geladenen Modelle. Statisch, damit sie einen Szenenwechsel überleben (die Kartenwerkstatt lädt ihre Szene bei Öffnen und Neu neu): Ginge
    /// der Verweis mit der alten Stadtansicht verloren, könnte der Müllsammler den C#-Mantel eines Modells einsammeln, das Godot noch im Zwischenspeicher
    /// hält – das nächste <c>ResourceLoader.Load</c> in der neuen Szene wirft dann „Handle is not initialized“ (kam nach „Neu“ gelegentlich vor).
    /// </summary>
    private static readonly Dictionary<string, PackedScene?> _modellSzenen = new();

    /// <summary>
    /// Das Modell <c>res://assets/modelle/&lt;datei&gt;.glb</c>, einmal geladen; <paramref name="datei"/> nennt den Unterordner mit
    /// (<c>gebaeude/schmied</c>, wie <c>modell</c> im Gebäudekatalog). Fehlt die Datei, meldet das Spiel einen Fehler
    /// (der Rauchtest schlägt an) und gibt null zurück – es gibt keinen Rückfall auf Grundkörper.
    /// </summary>
    private static PackedScene? Modell(string datei)
    {
        // Nur den Ladepfad umschalten. Katalog, Streuung, Kollision und Sichtweite behalten ihre Kennungen.
        if (LithiFelsen && datei is "natur/natur_felsen" or "natur/natur_felswand" or "natur/natur_kit_steine" or "natur/natur_steine" or "wasser/wasser_steine")
            datei = "felsen_lithi/" + datei.Split('/')[1];
        if (_modellSzenen.TryGetValue(datei, out var szene)) return szene;
        var pfad = $"res://assets/modelle/{datei}.glb";
        var anfang = Ladezeit.Uhr();
        szene = ResourceLoader.Exists(pfad) ? Ladezeit.Zaehlen("Modelle laden", () => Vorladen.Laden<PackedScene>(pfad)) : null;
        if (Ladezeit.An) GD.Print($"Ladezeit: Modell {datei}: {(Time.GetTicksUsec() - anfang) / 1000} ms");
        if (szene is null) GD.PushError($"Modell fehlt: {pfad}");
        return _modellSzenen[datei] = szene;
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Einsetzen
    // ═════════════════════════════════════════════════════════════════════════

    // Die beiden Detailstufen teilen sich den Hauskörper. Genau ein Dach bleibt am Haus,
    // damit Brand, Innenansicht und Wetter keine zweite Hülle finden.
    private readonly Dictionary<Mesh, (Mesh Koerper, Mesh Nah, Mesh Fern)> _reetNetze = new();
    private readonly List<(MeshInstance3D Teil, Mesh Nah, Mesh Fern)> _einzelDaecher = new();

    private MeshInstance3D? EinzelStrohdach(string datei, Node3D modell)
    {
        if (StrohdachAus || !(datei is AltesWohnhaus or "umland/kraeutergarten"
            || datei.StartsWith(NeubauOrdner + "wohnhaus_mensch_s1_g")
            || datei.StartsWith(NeubauOrdner + "wohnhaus_halbling_s1_g"))) return null;
        var knoten = datei.StartsWith(NeubauOrdner) ? "Dach" : "Haus";
        if (modell.GetNodeOrNull<MeshInstance3D>(knoten) is not { Mesh: ArrayMesh netz } teil) return null;
        if (!_reetNetze.TryGetValue(netz, out var fertig))
        {
            StrohdaecherLesen();
            if (!_reet.TryGetValue(datei.GetFile(), out var dach)) return null;
            // Wie FensterNetz: die unveränderten Flächen samt Import-LODs übernehmen.
            // Das alte Schattennetz enthält ebenfalls die alte Deckung und entfällt.
            var flaechen = netz.Get("_surfaces").AsGodotArray();
            if (flaechen.Count != netz.GetSurfaceCount()) return null;
            var vorher = flaechen.Count;
            for (var i = vorher - 1; i >= 0; i--)
            {
                var stoff = netz.SurfaceGetMaterial(i);
                if (stoff?.ResourceName is "Stroh" or "Strohkante" or "Firstsoden")
                    flaechen.RemoveAt(i);
                else if (datei == "umland/kraeutergarten" && stoff?.ResourceName == "Farben")
                {
                    // landbau.huette: Die gezahnten Holzenden des alten Dachprismas
                    // stecken im gemeinsamen Farbnetz der Hütte, nicht im Stroh.
                    var daten = OhneDachbretter(netz.SurfaceGetArrays(i), v => v.Y < 2.2f ? 0
                        : Mathf.Abs(v.X + 9.7f) < .02f ? 1 : Mathf.Abs(v.X + 4.9f) < .02f ? 2 : 0);
                    var holz = new ArrayMesh();
                    holz.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, daten);
                    holz.SurfaceSetMaterial(0, stoff);
                    flaechen[i] = holz.Get("_surfaces").AsGodotArray()[0];
                }
            }
            if (flaechen.Count == vorher || flaechen.Count == 0) return null;
            var rest = new ArrayMesh { ResourceName = netz.ResourceName };
            rest.Set("_surfaces", flaechen);
            if (rest.GetSurfaceCount() != flaechen.Count) return null;
            var grund = new StandardMaterial3D { ResourceName = "Stroh" };
            var tropfen = TraufPunkte(netz); // lange Originalkanten statt einzelner Fransen
            Mesh Deckung(Godot.Collections.Array felder)
            {
                var m = new ArrayMesh();
                m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, felder);
                m.SurfaceSetMaterial(0, grund);
                _traufPunkte[m] = tropfen;
                return m;
            }
            _reetNetze[netz] = fertig = (rest, Deckung(dach.Nah), Deckung(dach.Fern));
        }
        teil.Mesh = fertig.Koerper;
        var reet = new MeshInstance3D { Name = "Reet", Mesh = _zeilenDachNah ? fertig.Nah : fertig.Fern };
        teil.AddChild(reet);
        _einzelDaecher.Add((reet, fertig.Nah, fertig.Fern));
        return reet;
    }

    /// <summary>
    /// Welche Zustandsknoten eines Modells sichtbar sind. Ein Modell kennt „Stufe1“–„Stufe3“ (genau eine sichtbar), „Variante1“–„Variante3“
    /// (genau eine sichtbar), „Geruest“, „Leerstand“ sowie „Wappen“ und „Fahne“ (nur mit Besitzer, nie im Leerstand).
    /// Umlandbetriebe haben zusätzlich „Arbeit“ (nur im Betrieb, nie im Leerstand).
    /// </summary>
    /// <param name="Stufe">Betriebsstufe 1 bis 3; 0 blendet alle Stufenknoten aus (Modelle ohne Stufen haben keine).</param>
    /// <param name="Variante">1 bis 3 zeigt nur diese Variante; 0 lässt alle Varianten stehen.</param>
    /// <param name="Geruest">Gerüst vor dem Haus (Ausbau, Sanierung, Brand).</param>
    /// <param name="Leerstand">Bretter vor Tür und Fenstern, dunkles Glas statt Fensterlicht, ohne Wappen und Fahne.</param>
    /// <param name="Brand">Brandschaden: rußiges Dach, verkohltes Holz, Rußfahnen an den Wänden.</param>
    /// <param name="Besitzer">Farbe des Besitzers für „Hausfarbe“, Wappen und Fahne; ohne Besitzer verwittertes Holz.</param>
    private sealed record ModellZustand(int Stufe = 0, int Variante = 0, bool Geruest = false, bool Leerstand = false, bool Brand = false, Color? Besitzer = null, Wappen? Hauswappen = null,
        (float Dach, float Holz)? Russ = null); // Russ: Anfangsstand des Brandschadens, null = nach dem Feuer am Modell (BrandschadenSetzen)

    /// <summary>
    /// Ein eingesetztes Modell: der Wurzelknoten und die eigenen Kopien des Materials „Glut“ (leer, wenn das Modell keins hat) samt ihrer
    /// Stärke bei der Arbeit (<paramref name="GlutAn"/>), dazu die Flächen mit dem Material „Fenster“ (leer im Leerstand), deren Gruppe
    /// <see cref="FenstergruppeSetzen"/> wechselt.
    /// </summary>
    private sealed record ModellInstanz(Node3D Wurzel, StandardMaterial3D[] Glut, float GlutAn, (MeshInstance3D Teil, int Flaeche)[] Fenster)
    {
        /// <summary>Die Gruppe, deren Material die Fenster gerade tragen (<see cref="FenstergruppeSetzen"/> schaltet nur beim Wechsel).</summary>
        public Fenstergruppe Gruppe { get; set; } = Fenstergruppe.Wohnen;
        /// <summary>Holz- und Eisentür der Rückwand (Schmiede, <see cref="SchmiedTuerSetzen"/>): einmal gesucht, dann nur noch geschaltet.</summary>
        public bool TuerGesucht { get; set; }
        public Node3D? Holztuer { get; set; }
        public Node3D? Eisentuer { get; set; }
        public bool? EisentuerAn { get; set; }
    }

    /// <summary>
    /// Setzt das Modell <paramref name="datei"/> als Kind von <paramref name="eltern"/> an die Stelle <paramref name="lage"/> (lokal im Elternknoten):
    /// blendet die Zustandsknoten nach <paramref name="zustand"/> ein oder aus, tauscht das Material „Hausfarbe“ gegen die Besitzerfarbe,
    /// zeigt nach einem Brand den Brandschaden, belebt die Fahne, meldet die Fenster fürs Nachtlicht (<see cref="FensterlichtSetzen"/>) und
    /// merkt sich „Anker_Tuer“ und „Anker_Karren“ unter <paramref name="ankerKennung"/> (<see cref="TuerAnker"/>, <see cref="KarrenAnker"/>).
    /// Null, wenn die Datei fehlt.
    /// </summary>
    private ModellInstanz? ModellEinsetzen(string datei, Node3D eltern, Vector3 lage, ModellZustand zustand, string? ankerKennung = null)
    {
        datei = Schmiedmodell.Aussen(datei, zustand.Stufe, _schmiedAlt); // Gießerei, Schmiede und Goldschmiede: Neubau je Stufe (Schmiedmodell.cs)
        var schmiedNeu = Schmiedmodell.IstNeubau(datei);
        if (Modell(datei) is not { } szene) return null;
        var modell = szene.Instantiate<Node3D>();
        if (Wetterbild.Gebaeude(datei)) WetterbildMerken(modell); // vor allen Kopien der Stoffe: sie erben das Merkmal
        _schmiedeGezeigt |= schmiedNeu;
        modell.Position = lage;
        eltern.AddChild(modell);
        var glas = ModellGlas(datei, modell);
        var reet = EinzelStrohdach(datei, modell);
        var glut = new List<StandardMaterial3D>();
        var glutAn = 2.5f;
        var fenster = new List<(MeshInstance3D, int)>();
        foreach (var teil in modell.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
        {
            var name = teil.Name.ToString();
            if (name.StartsWith("Verdraenger"))
            {
                WasserVerdraengerEinrichten(teil); // Schiffe und Boote: Rumpfform, die die Wasserfläche im Boot ausspart (Stadtansicht.Schiffe.cs)
                continue;
            }
            teil.Visible = name switch
            {
                "Stufe1" => zustand.Stufe == 1,
                "Stufe2" => zustand.Stufe == 2,
                "Stufe3" => zustand.Stufe == 3,
                "Variante1" => zustand.Variante is 0 or 1,
                "Variante2" => zustand.Variante is 0 or 2,
                "Variante3" => zustand.Variante is 0 or 3,
                "Geruest" => zustand.Geruest,
                "Leerstand" => zustand.Leerstand,
                "Arbeit" => !zustand.Leerstand, // Umland: Ware, Werkzeug und Pflanzen gibt es nur im Betrieb
                "Wappen" or "Fahne" => !zustand.Leerstand && zustand.Besitzer is not null,
                _ => true,
            };
            if (schmiedNeu && name == "Wappen" && teil.Visible)
                _nasenschilder.Add(teil);
            if (schmiedNeu)
                switch (Schmiedmodell.Sicht(name))
                {
                    case Schmiedmodell.Stadtsicht.Nie: // Bedienziele, Grundausstattung und Einrichtung gibt es nur im Raum
                        teil.Visible = false;
                        break;
                    case Schmiedmodell.Stadtsicht.NurNah or Schmiedmodell.Stadtsicht.NurFern:
                        var nah = Schmiedmodell.Sicht(name) == Schmiedmodell.Stadtsicht.NurNah;
                        teil.Visible = nah == _zeilenDachNah;
                        _schmiedDetails.Add((teil, nah));
                        break;
                }
            if (name == "Fahne")
            {
                // das Tuch der Fahne flattert im Wind (eigenes Netz mit Shader); ohne Besitzer ist die Fahne ohnehin ausgeblendet
                if (teil.Visible && zustand.Besitzer is { } tuchfarbe) ModellFahneBelebt(teil, tuchfarbe);
                continue;
            }
            if (teil.Mesh is not { } mesh) continue;
            if (!zustand.Leerstand) teil.Mesh = mesh = FensterNetz(mesh); // jedes Fenster mit eigener Kennung (Fensterlicht unten)
            if (!schmiedNeu && !datei.StartsWith("gebaeude/fuellhaus/") && !datei.StartsWith("gebaeude/zeilen/"))
                teil.Mesh = mesh = Dachnetz(mesh, datei);
            for (var i = 0; i < mesh.GetSurfaceCount(); i++)
            {
                if (mesh.SurfaceGetMaterial(i) is not BaseMaterial3D stoff) continue;
                switch (stoff.ResourceName)
                {
                    case "Schmied_Sand" when stoff is StandardMaterial3D sand:
                        teil.SetSurfaceOverrideMaterial(i, SchmiedQuader(sand));
                        break;
                    case "Schild" when schmiedNeu && zustand.Hauswappen is { } wappen:
                        teil.SetSurfaceOverrideMaterial(i, SchildStoff(wappen));
                        break;
                    case "Hausfarbe":
                        teil.SetSurfaceOverrideMaterial(i, Umgefaerbt(stoff, zustand.Besitzer ?? OhneHausfarbe));
                        break;
                    case "Fenster" when zustand.Leerstand:
                        teil.SetSurfaceOverrideMaterial(i, glas); // leere Häuser: dunkle Scheiben, kein Licht dahinter
                        break;
                    case "Fenster":
                        teil.SetSurfaceOverrideMaterial(i, FensterStoff(Fenstergruppe.Wohnen, stoff));
                        teil.SetInstanceShaderParameter("s3_volk", Stubenwahl.StilAusModell(datei));
                        fenster.Add((teil, i));
                        break;
                    case "Laub" or "Laub hell" or "Laub dunkel":
                        LaubMelden(stoff); // färbt sich mit der Jahreszeit (Stadtansicht.Natur.cs)
                        break;
                    case "Farben":
                        FarbenEinrichten(stoff);
                        break;
                    case "Glut" when stoff is StandardMaterial3D glutVorlage:
                        // jede Werkstatt glüht für sich: eigene Kopie, nicht das Material, das alle teilen
                        var kopie = (StandardMaterial3D)glutVorlage.Duplicate();
                        glutAn = glutVorlage.EmissionEnergyMultiplier * GlutVerstaerkung;
                        kopie.Emission = GlutFarbe(glutVorlage.Emission);
                        kopie.EmissionEnergyMultiplier = 0; // aus, bis gearbeitet wird (GlutSetzen)
                        teil.SetSurfaceOverrideMaterial(i, kopie);
                        glut.Add(kopie);
                        break;
                    default:
                        break; // der Brandschaden (Dach, Holz, Wand) kommt unten (BrandschadenSetzen)
                }
            }
        }
        if (schmiedNeu)
        {
            EichentuerEinsetzen(modell, aussen: true); // Türblatt der Eisentür in der Zarge, Nah- und Fernfassung (Stadtansicht.Eichentuer.cs)
            SchmiedHolzHell(modell); // Goldschmiede: Schnitzwerk heller als das übrige Holz
        }
        if (!schmiedNeu) NeubauEinkleiden(datei, modell); // Neubau der Gebäude: Trim-Sheet-Shader und Farben je Haus (Stadtansicht.Neubau.cs); andere Modelle unberührt
        reet?.SetSurfaceOverrideMaterial(0, ZeilenStrohStoff());
        BodenfleckAnlegen(datei, modell); // Bodenübergang je Gebäudeart: Decal rund um die Grundfläche (Stadtansicht.Bodenfleck.cs)
        TraufenMelden(modell, fenster); // Tropfen an der Dachkante bei Regen, Schutz der Wände unter Traufe und Fensterbänken (Stadtansicht.Traufen.cs)
        BaumMarkerEinsetzen(modell, modell); // Kit-Bäume an den Markern „Baum_…“ (Stadtansicht.Natur.cs)
        KronenMelden(modell); // Laubkrone im Sommer, kahle Äste im Winter (Stadtansicht.Natur.cs)
        if (!zustand.Leerstand) NachtlichterAnbringen(modell); // Feuerkörbe, Wandlaternen, Ewiges Licht an den Ankern (Stadtansicht.Nachtlichter.cs)
        if (!zustand.Leerstand && ankerKennung is not null) KamineAnbringen(modell, datei, ankerKennung); // Rauch aus den Schornsteinen (Stadtansicht.Feuer.cs)
        if (modell.FindChild("Tretrad", true, false) is not null || modell.FindChild("Kahn1", true, false) is not null) HafenBelebt(modell); // das Tretrad (am Hafensteg) dreht sich, die Kähne des Hafens sitzen auf dem Wasser (Stadtansicht.Wasser.Uebergaenge.cs)
        if (ankerKennung is not null)
            _modellAnker[ankerKennung] = (modell.FindChild("Anker_Tuer", true, false) as Node3D, modell.FindChild("Anker_Karren", true, false) as Node3D);
        if (datei is "gebaeude/marktplatz" or "gebaeude/markt_ring") MarktbrunnenEinsetzen(modell);
        else if (datei == ZiehbrunnenDatei) ZiehbrunnenEinrichten(modell);
        var proxyUhr = Ladezeit.Uhr();
        SchattenProxysAnlegen(modell); // Schatten je Netz in einem Zeichenaufruf statt je Fläche (Stadtansicht.Schattenproxy.cs)
        Ladezeit.Dazu("Schattenproxys", proxyUhr);
        var instanz = new ModellInstanz(modell, glut.ToArray(), glutAn, fenster.ToArray());
        ModellMerken(instanz); // für den Blitzschlag: welches Modell steht wo (Stadtansicht.Blitzbrand.cs)
        if (zustand.Brand) BrandschadenSetzen(instanz, true, zustand.Russ); // Rußfahnen, verkohltes Holz, geschwärztes Dach (Stadtansicht.Brandschaden.cs)
        return instanz;
    }

    /// <summary>Kennzeichnet die Stoffe mit eigenem Bild eines Gebäudes: Sie bekommen Schnee und Nässe (<see cref="Wetterbild"/>, <see cref="Oberflaechendetails"/>).</summary>
    private static void WetterbildMerken(Node modell)
    {
        foreach (var teil in modell.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
            for (var i = 0; i < (teil.Mesh?.GetSurfaceCount() ?? 0); i++)
                if (teil.Mesh!.SurfaceGetMaterial(i) is BaseMaterial3D { AlbedoTexture: not null } stoff && stoff.ResourceName != Wetterbild.Quader && !stoff.HasMeta(Wetterbild.Merkmal))
                    stoff.SetMeta(Wetterbild.Merkmal, true);
    }

    /// <summary>
    /// Das Material „Farben“ (Umlandbetriebe, Felsberg): alle einfachen Farben des Modells stehen als Eckenfarbe im Netz. Godot setzt beim Import nicht
    /// in jeder Datei <c>vertex_color_use_as_albedo</c> (beim Felsberg fehlte es, er war weiß); hier ist es immer an. Die Werte der Datei sind sRGB
    /// (<c>vertex_color_is_srgb</c>): ohne das sind die Modelle in Forward+ viel zu hell (geprüft gegen die Grube vor der Zusammenlegung der Materialien).
    /// </summary>
    private static void FarbenEinrichten(BaseMaterial3D stoff)
    {
        stoff.VertexColorUseAsAlbedo = true;
        stoff.VertexColorIsSrgb = true;
    }

    /// <summary>Zeigt von „Stufe1“ bis „Stufe3“ nur die Betriebsstufe und blendet das Gerüst ein oder aus (Ausbau einer Werkstatt).</summary>
    private static void ModellStufeSetzen(ModellInstanz modell, int stufe, bool geruest)
    {
        foreach (var teil in modell.Wurzel.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
            switch (teil.Name.ToString())
            {
                case "Stufe1": teil.Visible = stufe == 1; break;
                case "Stufe2": teil.Visible = stufe == 2; break;
                case "Stufe3": teil.Visible = stufe == 3; break;
                case "Geruest": teil.Visible = geruest; break;
            }
    }

    /// <summary>
    /// Die Eisentür der Schmiede (gekaufte Einrichtung) sieht man auch von außen: Sie sitzt in der Rückwand an der Stelle der Holztür. Nach dem Kauf
    /// steht sie dort statt der Holztür, wie im Raum (<see cref="Schmiedmodell.ErsetztDurch"/>); Modelle ohne Eisentür bleiben unberührt.
    /// </summary>
    private static void SchmiedTuerSetzen(ModellInstanz modell, Betrieb betrieb)
    {
        if (!modell.TuerGesucht)
        {
            modell.TuerGesucht = true;
            modell.Eisentuer = modell.Wurzel.FindChild("Einrichtung_Eisentuer", true, false) as Node3D;
            modell.Holztuer = modell.Wurzel.FindChild("Holztuer", true, false) as Node3D;
        }
        if (modell.Eisentuer is not { } eisen || modell.Holztuer is not { } holz) return;
        var an = betrieb.HatEinrichtung("Eisentuer");
        if (modell.EisentuerAn == an) return;
        modell.EisentuerAn = an;
        eisen.Visible = an;
        holz.Visible = !an;
    }

    /// <summary>Schaltet das Material „Glut“ dieses Modells (Esse, Ofen): hell, solange gearbeitet wird, sonst aus. Jedes Modell hat eigene Kopien.</summary>
    private static void GlutSetzen(ModellInstanz modell, bool an)
    {
        foreach (var stoff in modell.Glut) stoff.EmissionEnergyMultiplier = an ? modell.GlutAn : 0f;
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Farben
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Hausfarbe eines Hauses ohne Besitzerfarbe (Leerstand, Sanierung): verwittertes Holz statt Spielerblau.</summary>
    private static readonly Color OhneHausfarbe = new(0.36f, 0.31f, 0.25f);

    private static readonly Color Russ = new(0.16f, 0.14f, 0.13f);

    /// <summary>Die Dachmaterialien der Modelle – nach einem Brand werden sie rußig.</summary>
    private static readonly HashSet<string> Dachstoffe = new()
    {
        "Schmied_Ton", "Schmied_Brand", "Dachziegel", "Ziegelkante", "Firstziegel", "Stroh", "Strohkante", "Firstsoden", "Schiefer", "Schieferkante", "Firstblech",
    };

    // Eine Materialkopie für alle Quader innen und außen, einschließlich der Fernstufe.
    private StandardMaterial3D? _schmiedQuader;
    private StandardMaterial3D SchmiedQuader(StandardMaterial3D vorlage)
    {
        if (_schmiedQuader is not null) return _schmiedQuader;
        var karte = GD.Load<Texture2D>("res://assets/modelle/gebaeude/neubau/schmied_s1_relief.png");
        var stoff = (StandardMaterial3D)vorlage.Duplicate();
        stoff.AOEnabled = true;
        stoff.AOTexture = karte;
        stoff.AOTextureChannel = BaseMaterial3D.TextureChannel.Green;
        stoff.AOLightAffect = 0.35f;
        stoff.HeightmapTexture = karte;
        stoff.HeightmapScale = 1.6f;
        stoff.HeightmapDeepParallax = true;
        _schmiedQuader = stoff;
        SchmiedReliefNachfuehren();
        return stoff;
    }

    private void SchmiedReliefNachfuehren()
    {
        if (_schmiedQuader is not { } stoff) return;
        // Dieselben Stufen wie bei den Relieftafeln des Kölner Doms.
        stoff.HeightmapEnabled = Fenster.AktuelleBodenqualitaet == Bodenqualitaet.Hoch && !Fenster.PixelLookAn;
        stoff.HeightmapMinLayers = Fenster.AktuelleVoreinstellung == Voreinstellung.Ultra ? 8 : 4;
        stoff.HeightmapMaxLayers = stoff.HeightmapMinLayers * 2;
    }

    // Goldschmiede: eine helle Kopie des Honigholzes je Stoff der Datei, für Stadt und Räume geteilt. Die Stoffe der Datei bleiben unberührt
    // (die Baustelle zeichnet damit ohne Eckenfarbe im gewohnten Ton).
    private readonly Dictionary<Material, StandardMaterial3D> _schmiedHonigHell = new();

    /// <summary>
    /// Flächen mit <see cref="Schmiedmodell.HellesHolz"/> rechnen den Stoff mit <see cref="Schmiedmodell.HolzFaktor"/> hoch: Das bisherige Holz
    /// kommt mit seiner Eckenfarbe (1/Faktor) wieder auf den alten Ton, das Schnitzwerk wird heller. Erst nach der Eichentür aufrufen, damit auch
    /// ihre Zarge und die umgehängten Teile den Stoff bekommen.
    /// </summary>
    private void SchmiedHolzHell(Node wurzel)
    {
        foreach (var teil in wurzel.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
        {
            if (teil.Mesh is not ArrayMesh netz) continue;
            for (var i = 0; i < netz.GetSurfaceCount(); i++)
            {
                if (netz.SurfaceGetMaterial(i) is not StandardMaterial3D stoff
                    || !Schmiedmodell.HellesHolz(stoff.ResourceName, netz.SurfaceGetFormat(i).HasFlag(Mesh.ArrayFormat.FormatColor))) continue;
                if (!_schmiedHonigHell.TryGetValue(stoff, out var hell))
                {
                    _schmiedHonigHell[stoff] = hell = (StandardMaterial3D)stoff.Duplicate();
                    hell.VertexColorUseAsAlbedo = true;
                    hell.VertexColorIsSrgb = false; // die Eckenfarben der glb sind linear
                    hell.AlbedoColor = new Color(Schmiedmodell.HolzFaktor, Schmiedmodell.HolzFaktor, Schmiedmodell.HolzFaktor).LinearToSrgb();
                }
                teil.SetSurfaceOverrideMaterial(i, hell);
            }
        }
    }

    // Drehachse im GLB durch beide Ringe. Ein schweres Schild pendelt in rund 1,7 s.
    private readonly List<MeshInstance3D> _nasenschilder = new();
    private double _schildZeit;

    private void NasenschilderBewegen(double delta)
    {
        if (_nasenschilder.Count == 0) return;
        _schildZeit = (_schildZeit + delta) % (20 * Math.PI);
        var wind = Mathf.Clamp(_wetter.Wind, 0f, 1f);
        for (int i = _nasenschilder.Count - 1; i >= 0; i--)
        {
            var schild = _nasenschilder[i];
            if (!IsInstanceValid(schild))
            {
                _nasenschilder.RemoveAt(i);
                continue;
            }
            if (!schild.IsVisibleInTree()) continue;
            var ort = schild.GlobalPosition;
            var phase = ort.X * .37f + ort.Z * .21f;
            var pendel = .78 * Math.Sin(3.7 * _schildZeit + phase)
                       + .22 * Math.Sin(4.4 * _schildZeit - phase);
            schild.Rotation = new Vector3(0, 0, Mathf.DegToRad(Schildpendel.Winkel(wind, (float)pendel))); // Winkelregel: Schildpendel.cs
        }
    }

    // Torbogen flach (vom Nutzer abgenommen, 21.12.2026); die Fassungen mit Korbbogen und geradem Sturz sind gelöscht (23.12.2026).
    // Stufe 2 (schmied_s2.glb, Nutzer 22.12.2026) wie Stufe 1 eine Szene für Stadt und Räume; Pfadwahl und Ausblendregel in Schmiedmodell.cs.
    private static readonly bool _schmiedAlt = OS.GetCmdlineUserArgs().Contains("--schmiedalt=1");
    private readonly List<(MeshInstance3D Teil, bool Nah)> _schmiedDetails = new();

    // Eine kleine Bemalung je Wappen aus denselben Umrissen wie im Menü. Der Umriss des
    // Schildes und der Messingrand sind bereits im Modell. Kein dauerhafter 2D-Viewport.
    private readonly Dictionary<Wappen, StandardMaterial3D> _schilder = new();
    private StandardMaterial3D SchildStoff(Wappen w)
    {
        if (_schilder.TryGetValue(w, out var fertig)) return fertig;
        const int breite = 128, hoehe = 144;
        var feld = new bool[breite * hoehe];
        var figur = new bool[feld.Length];
        // Gerade / ungerade Schnittzahl pro Bildzeile, auch für konkave Figuren.
        static void Malen(bool[] maske, Vector2[] polygon)
        {
            var schnitte = new List<float>();
            for (int y = 0; y < hoehe; y++)
            {
                float v = (y + .5f) / 64 - 1;
                schnitte.Clear();
                var a = polygon[^1];
                foreach (var b in polygon)
                {
                    if ((a.Y > v) != (b.Y > v))
                        schnitte.Add(a.X + (v - a.Y) * (b.X - a.X) / (b.Y - a.Y));
                    a = b;
                }
                schnitte.Sort();
                for (int i = 1; i < schnitte.Count; i += 2)
                {
                    int links = Math.Max(0, Mathf.RoundToInt((schnitte[i - 1] + 1) * 64));
                    int rechts = Math.Min(breite, Mathf.RoundToInt((schnitte[i] + 1) * 64));
                    for (int x = links; x < rechts; x++) maske[y * breite + x] = true;
                }
            }
        }
        if (w.Teilung == Teilung.Bord) Malen(feld, WappenFormen.SchildInnen);
        else foreach (var p in WappenFormen.Teilungsbereiche(w.Teilung)) Malen(feld, p);
        var (versatz, mass) = WappenFormen.Figurplatz(w.Teilung);
        foreach (var teil in WappenFormen.FigurTeile(w.Figur))
            Malen(figur, teil.Select(p => versatz + p * mass).ToArray());
        var eins = WappenBild.Farbe(w.Farbe1);
        var zwei = WappenBild.Farbe(w.Farbe2);
        using var bild = Image.CreateEmpty(breite, hoehe, false, Image.Format.Rgb8);
        for (int i = 0; i < feld.Length; i++)
            bild.SetPixel(i % breite, i / breite, (feld[i] ^ (w.Teilung == Teilung.Bord) ^ figur[i]) ? zwei : eins);
        bild.GenerateMipmaps();
        return _schilder[w] = new StandardMaterial3D
        {
            ResourceName = "Hauswappen_" + w.Figur, AlbedoTexture = ImageTexture.CreateFromImage(bild),
            TextureRepeat = false, Roughness = .82f,
        };
    }

    private readonly Dictionary<(Material Vorlage, Color Farbe), Material> _modellStoffe = new();

    /// <summary>Eine Kopie des Materials in anderer Farbe – je Vorlage und Farbe nur einmal.</summary>
    private Material Umgefaerbt(BaseMaterial3D vorlage, Color farbe)
    {
        if (_modellStoffe.TryGetValue((vorlage, farbe), out var stoff)) return stoff;
        var kopie = (BaseMaterial3D)vorlage.Duplicate();
        kopie.AlbedoColor = farbe;
        return _modellStoffe[(vorlage, farbe)] = kopie;
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Fensterlicht
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Wer hinter den Fenstern eines Hauses wach ist. Je Gruppe ein Material mit <c>fenster.gdshader</c>: Es bestimmt, wie viele Fenster
    /// über den Abend leuchten (<see cref="FensterWerte"/>); welche, entscheidet der Shader je Fenster und Nacht. Werkstätten in Betrieb,
    /// Wirtshäuser und Wachen bleiben länger hell, Kirchen haben nur einen schwachen Schein, zur Messe mehr.
    /// </summary>
    private enum Fenstergruppe { Wohnen, Werkstatt, Wirtshaus, Wache, Kirche, Messe }

    /// <summary>Kerzen- und Herdlicht hinter den Butzenscheiben (sRGB), etwa 1.900 K: tiefes, warmes Orange.</summary>
    private static readonly Color FensterLichtFarbe = new(1f, 0.5f, 0.16f);

    /// <summary>Emission eines voll leuchtenden Fensters bei Nacht (der Shader streut sie je Fenster 0,7- bis 1,2-fach und lässt sie flackern).</summary>
    private const float FensterLichtStaerke = 2.6f;

    /// <summary>
    /// So viele Scheiben eines Modells tragen das Material „Fenster“, die übrigen sind dunkles „Glas“ (tools/modelle/bausteine.py, <c>scheibe</c>).
    /// Die Anteile in <see cref="FensterWerte"/> gelten für alle Fenster eines Hauses, darum teilt der Shader-Anteil durch diesen Wert.
    /// </summary>
    private const float FensterMitLicht = 2f / 3f;



    /// <summary>Glut (Esse, Ofen, Feuerkorb): so viel stärker als in der Datei, dazu etwas rötlicher (<see cref="GlutFarbe"/>).</summary>
    private const float GlutVerstaerkung = 1.4f;

    private static Color GlutFarbe(Color datei) => new(datei.R, datei.G * 0.75f, datei.B * 0.6f, datei.A);

    private static Shader? _fensterShader;
    private readonly Dictionary<Fenstergruppe, ShaderMaterial> _fensterStoffe = new();
    private readonly Dictionary<Fenstergruppe, (float Helligkeit, float Anteil, float Nacht)> _fensterGestellt = new();
    private readonly Dictionary<Mesh, Mesh> _fensterNetze = new();
    private readonly Dictionary<Mesh, Mesh> _dachnetze = new();

    private Mesh Dachnetz(Mesh original, string datei)
    {
        if (_dachnetze.TryGetValue(original, out var fertig)) return fertig;
        bool rat = IstKoelnRathaus(datei);
        bool neubau = datei.StartsWith(NeubauOrdner);
        int? ebene = neubau ? Steinebenen.AusDatei(datei)?.Ebene : null;
        return _dachnetze[original] = Dachreihen.Decken(original, rat || neubau, rat, ebene);
    }
    private readonly Dictionary<string, Material> _modellGlas = new();
    private (Color Farbe, float Rauheit) _fensterGlas = (new Color(0.09f, 0.11f, 0.14f), 0.2f);
    private float _fensterLicht;      // 0 = aus (Tag), 1 = volle Nacht
    private float _fensterStunde = 12; // Uhrzeit für die Anteile
    private float _fensterNacht;      // Nummer der Nacht (wechselt mittags, wenn kein Fenster leuchtet)
    private bool _messeVorgegeben;    // Startoption --messe=1: Kirchen leuchten, als liefe gerade die Messe
    private readonly List<ModellInstanz> _kirchenFenster = new(); // die Hüllen von Dom und Kirchen mit Modell: dunkel, zur Messe hell (Stadtansicht.Sonderbauten.cs)

    /// <summary>Das Material der Fenster dieser Gruppe – je Gruppe eines für die ganze Stadt. Die erste Vorlage gibt Farbe und Rauheit des Glases.</summary>
    private ShaderMaterial FensterStoff(Fenstergruppe gruppe, BaseMaterial3D? vorlage = null)
    {
        if (_fensterStoffe.TryGetValue(gruppe, out var stoff)) return stoff;
        if (vorlage is not null && _fensterStoffe.Count == 0) _fensterGlas = (vorlage.AlbedoColor, vorlage.Roughness);
        _fensterShader ??= GD.Load<Shader>("res://assets/shader/fenster.gdshader");
        stoff = new ShaderMaterial { Shader = _fensterShader, ResourceName = "Fenster" };
        stoff.SetShaderParameter("farbe", _fensterGlas.Farbe);
        stoff.SetShaderParameter("rauheit", _fensterGlas.Rauheit);
        stoff.SetShaderParameter("licht_farbe", FensterLichtFarbe);
        stoff.SetShaderParameter("staerke", FensterLichtStaerke);
        _fensterStoffe[gruppe] = stoff;
        if (gruppe == Fenstergruppe.Wohnen) StubenStellen(stoff);
        FensterStoffStellen(gruppe, stoff);
        return stoff;
    }

    /// <summary>Gibt den Fenstern des Modells das Material dieser Gruppe – nur beim Wechsel (die Stadtansicht fragt jedes Bild).</summary>
    private void FenstergruppeSetzen(ModellInstanz modell, Fenstergruppe gruppe)
    {
        if (modell.Gruppe == gruppe || modell.Fenster.Length == 0) return;
        modell.Gruppe = gruppe;
        FensterMaterialSetzen(modell);
    }

    /// <summary>
    /// Die Gruppe eines Betriebs: Kirchen nach der Messe des Kerns, sonst nach der Art – aber nur, solange jemand dort arbeitet
    /// (belegt, ohne Stillstand); ein stilles Haus leuchtet wie ein Wohnhaus. Mit Absicht nicht nach der Arbeitszeit: Die Werkstätten
    /// blenden um 20 Uhr selbst über (<see cref="FensterWerte"/>), statt hart umzuschalten.
    /// </summary>
    private Fenstergruppe FenstergruppeVon(Betrieb b, Stadtwirtschaft w)
    {
        if (b.Art is Betriebsart.Kirche or Betriebsart.Dom or Betriebsart.Kathedrale)
            return _messeVorgegeben || w.Kirchenwesen.MesseLaeuft(b) ? Fenstergruppe.Messe : Fenstergruppe.Kirche;
        if (b.Belegt == 0 || b.Stillstand is not null) return Fenstergruppe.Wohnen;
        return b.Art switch
        {
            Betriebsart.Schaenke or Betriebsart.Wirtshaus or Betriebsart.Gasthaus => Fenstergruppe.Wirtshaus,
            Betriebsart.Wachhaus or Betriebsart.Stadtwache or Betriebsart.Garnison or Betriebsart.Wachturm => Fenstergruppe.Wache,
            _ => Fenstergruppe.Werkstatt,
        };
    }

    /// <summary>Startoption <c>--messe=1</c>: Kirchen und Dom leuchten, als liefe gerade die Messe (für Bildschirmfotos bei Nacht).</summary>
    public void MesseVorgeben() => _messeVorgegeben = true;

    /// <summary>Das dunkle Material „Glas“ eines Modells (für leere Häuser) – oder ein dunkles Ersatzglas, wenn das Modell keins hat.</summary>
    private Material ModellGlas(string datei, Node3D modell)
    {
        if (_modellGlas.TryGetValue(datei, out var glas)) return glas;
        foreach (var teil in modell.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
            for (var i = 0; i < (teil.Mesh?.GetSurfaceCount() ?? 0); i++)
                if (teil.Mesh!.SurfaceGetMaterial(i) is { ResourceName: "Glas" } g)
                    return _modellGlas[datei] = g;
        return _modellGlas[datei] = Stoff(new Color(0.20f, 0.22f, 0.26f));
    }

    /// <summary>
    /// Stellt das Licht hinter allen Fenstern der Stadt ein (<paramref name="staerke"/> 0 = Tag, 1 = Nacht; dazwischen die Dämmerung) –
    /// jedes Bild aus <see cref="LichtNachUhrzeit"/>. Die Materialien werden nur angefasst, wenn sich ein Wert merklich ändert.
    /// </summary>
    private void FensterlichtSetzen(float staerke, float stunde)
    {
        _fensterLicht = Mathf.Clamp(staerke, 0, 1);
        _fensterStunde = stunde;
        DomfensterLicht();
        foreach (var (gruppe, stoff) in _fensterStoffe) FensterStoffStellen(gruppe, stoff);
    }

    /// <summary>
    /// Die Nummer der Nacht aus der Spielzeit: Sie wechselt mittags, wenn kein Fenster leuchtet – um 23 Uhr springt die Uhr auf 04 Uhr,
    /// dort leuchten dieselben Fenster weiter.
    /// </summary>
    private void FensterNachtSetzen(long vergangeneMinuten)
    {
        const int mittag = 12 * 60 - Spielzeit.TagesbeginnMinute;
        _fensterNacht = (vergangeneMinuten + Spielzeit.MinutenProTag - mittag) / Spielzeit.MinutenProTag % 100000;
    }

    private void FensterStoffStellen(Fenstergruppe gruppe, ShaderMaterial stoff)
    {
        var messeUm = _simulation?.Wirtschaft?.Kirchenwesen.Daten.MesseUm ?? 10;
        var messe = _messeVorgegeben ? 1 : Mathf.SmoothStep(messeUm, messeUm + 0.1f, _fensterStunde) * (1 - Mathf.SmoothStep(messeUm + 0.9f, messeUm + 1, _fensterStunde));
        var (helligkeit, anteil) = FensterWerte(gruppe, _fensterLicht, _fensterStunde, messe);
        anteil = Mathf.Min(anteil / FensterMitLicht, 1.1f);
        var neu = (Helligkeit: helligkeit, Anteil: anteil, Nacht: _fensterNacht);
        if (_fensterGestellt.TryGetValue(gruppe, out var alt) && alt.Nacht == neu.Nacht
            && Mathf.Abs(alt.Helligkeit - neu.Helligkeit) < 0.004f && Mathf.Abs(alt.Anteil - neu.Anteil) < 0.002f
            && (neu.Helligkeit > 0 || alt.Helligkeit == 0))
            return;
        _fensterGestellt[gruppe] = neu;
        stoff.SetShaderParameter("helligkeit", neu.Helligkeit);
        stoff.SetShaderParameter("anteil", neu.Anteil);
        stoff.SetShaderParameter("nacht", neu.Nacht);
    }

    /// <summary>
    /// Helligkeit und Anteil leuchtender Fenster einer Gruppe zur Uhrzeit (<paramref name="stunde"/> mit Bruchteil). <paramref name="licht"/>
    /// ist das Fensterlicht der Tageszeit (0 Tag, 1 Nacht), <paramref name="messe"/> 0–1 während der Messe. Der Anteil zählt alle Fenster:
    /// <list type="bullet">
    /// <item>Wohnen: ab 18 Uhr gehen nach und nach 55 % an, ab 20 Uhr wieder aus bis auf 18 % um 23 Uhr – und um 04 Uhr (nach dem Sprung
    /// über den Jahreswechsel) ebenso viele; dann stehen die Frühaufsteher auf (35 %), bis das Tageslicht die Fenster löscht.</item>
    /// <item>Werkstatt in Betrieb: alle bis zum Arbeitsende um 20 Uhr, dann in einer halben Stunde wie ein Wohnhaus.</item>
    /// <item>Wirtshaus: alle bis 21:30, um 22 Uhr (Schankschluss) wie ein Wohnhaus. Wache: die ganze Nacht mindestens 55 %.</item>
    /// <item>Kirche: immer dunkel; Messe: nur im Dunkeln voll hell (bei Tag dunkel).</item>
    /// </list>
    /// </summary>
    private static (float Helligkeit, float Anteil) FensterWerte(Fenstergruppe gruppe, float licht, float stunde, float messe)
    {
        var abend = stunde >= 12;
        // Der Abend beginnt mit der Dämmerung (licht, 0 → 1, folgt der Jahreszeit); ab 20 Uhr gehen die Wohnfenster nach und nach aus
        var dunkel = abend ? Mathf.SmoothStep(0f, 0.3f, licht) : 1f; // die länger hellen Häuser zünden ihr Licht früh an
        var tagesende = Spielzeit.TagesendeMinute / 60f;
        var wohnen = abend
            ? licht * Mathf.Lerp(0.55f, 0.18f, Mathf.SmoothStep(20f, tagesende, stunde))
            : Mathf.Lerp(0.18f, 0.35f, Mathf.SmoothStep(Spielzeit.TagesbeginnMinute / 60f, Spielzeit.TagesbeginnMinute / 60f + 0.75f, stunde));
        return gruppe switch
        {
            Fenstergruppe.Werkstatt => (licht, abend ? Mathf.Max(wohnen, dunkel * (1 - Mathf.SmoothStep(20f, 20.5f, stunde))) : wohnen),
            Fenstergruppe.Wirtshaus => (licht, abend ? Mathf.Max(wohnen, dunkel * (1 - Mathf.SmoothStep(Gastwirtschaft.SchliesstUm - 0.5f, Gastwirtschaft.SchliesstUm, stunde))) : wohnen),
            Fenstergruppe.Wache => (licht, Mathf.Max(wohnen, 0.55f * dunkel)),
            Fenstergruppe.Kirche => (0f, 1f), // ohne Messe immer dunkel
            Fenstergruppe.Messe => (licht * messe, 1f), // zur Messe nur im Dunkeln hell, über 6 Minuten ein- und ausgeblendet
            _ => (licht, wohnen),
        };
    }

    /// <summary>
    /// Das Netz mit einer Kennung je Fenster: In den Flächen mit dem Material „Fenster“ bekommt jede zusammenhängende Scheibe eine eigene
    /// Eckenfarbe (<see cref="FensterKennungen"/>), die <c>fenster.gdshader</c> liest. Einmal je Netz beim Laden; alle übrigen Flächen
    /// bleiben samt ihren Detailstufen (LOD) unverändert. Netze ohne Fenster bleiben, wie sie sind.
    /// </summary>
    private Mesh FensterNetz(Mesh original)
    {
        if (_fensterNetze.TryGetValue(original, out var fertig)) return fertig;
        var fensterFlaechen = Enumerable.Range(0, original.GetSurfaceCount())
                                        .Where(i => original.SurfaceGetMaterial(i) is { ResourceName: "Fenster" }).ToArray();
        if (original is not ArrayMesh netz || fensterFlaechen.Length == 0 || netz.GetBlendShapeCount() > 0)
            return _fensterNetze[original] = original;
        // Die Flächen so, wie Godot sie speichert (mit Detailstufen); nur die Fensterflächen werden mit Eckenfarbe neu gebaut
        try
        {
        var flaechen = netz.Get("_surfaces").AsGodotArray();
        foreach (var i in fensterFlaechen)
        {
            var felder = netz.SurfaceGetArrays(i);
            // Benutzerdefinierte Kanäle (z. B. TEXCOORD_2 aus der GLB) brauchen beim Neubau eine Formatangabe; die Fensterfläche nutzt sie nicht
            for (var k = (int)Mesh.ArrayType.Custom0; k <= (int)Mesh.ArrayType.Custom3; k++) felder[k] = default;
            var ecken = felder[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var dreiecke = felder[(int)Mesh.ArrayType.Index].VariantType == Variant.Type.Nil ? [] : felder[(int)Mesh.ArrayType.Index].AsInt32Array();
            var (farben, flaechenUv) = FensterKennungen(ecken, dreiecke);
            felder[(int)Mesh.ArrayType.Color] = farben;
            felder[(int)Mesh.ArrayType.TexUV2] = flaechenUv; // Ort in der Scheibe (0–1) für die Silhouetten der Bewohner (Stadtansicht.Fenstersilhouetten.cs)
            var hilfe = new ArrayMesh();
            hilfe.AddSurfaceFromArrays(netz.SurfaceGetPrimitiveType(i), felder);
            var neu = hilfe.Get("_surfaces").AsGodotArray()[0].AsGodotDictionary();
            var alt = flaechen[i].AsGodotDictionary();
            foreach (var schluessel in new[] { "material", "name" })
                if (alt.ContainsKey(schluessel)) neu[schluessel] = alt[schluessel];
            flaechen[i] = neu;
        }
        var kopie = new ArrayMesh { ResourceName = netz.ResourceName, CustomAabb = netz.CustomAabb, ShadowMesh = netz.ShadowMesh };
        kopie.Set("_surfaces", flaechen);
        _fensterNetze[kopie] = kopie;
        return _fensterNetze[original] = kopie;
        }
        catch (Exception e)
        {
            // Ein Modell mit unerwartetem Aufbau darf nie den Stadtaufbau abbrechen: Original ohne Fensterkennungen behalten
            GD.PushWarning($"[fenster] Netz '{original.ResourceName}' bleibt ohne Fensterkennungen: {e.Message}");
            return _fensterNetze[original] = original;
        }
    }

    /// <summary>
    /// Eine Eckenfarbe je Scheibe: Ecken desselben Dreiecks und Ecken an derselben Stelle gehören zusammen (Union-Find). Rot und Grün sind
    /// zwei Zufallsbytes aus der Mitte der Scheibe – fest, bei jedem Laden gleich.
    /// </summary>
    private static (Color[] Farben, Vector2[] Uv2) FensterKennungen(Vector3[] ecken, int[] dreiecke)
    {
        var wurzel = Enumerable.Range(0, ecken.Length).ToArray();
        int Finden(int i)
        {
            while (wurzel[i] != i) i = wurzel[i] = wurzel[wurzel[i]];
            return i;
        }
        void Vereinen(int a, int b) => wurzel[Finden(a)] = Finden(b);

        if (dreiecke.Length == 0) dreiecke = Enumerable.Range(0, ecken.Length).ToArray();
        for (var i = 0; i + 2 < dreiecke.Length; i += 3)
        {
            Vereinen(dreiecke[i], dreiecke[i + 1]);
            Vereinen(dreiecke[i], dreiecke[i + 2]);
        }
        var stellen = new Dictionary<(int, int, int), int>();
        for (var i = 0; i < ecken.Length; i++)
        {
            var stelle = (Millimeter(ecken[i].X), Millimeter(ecken[i].Y), Millimeter(ecken[i].Z));
            if (stellen.TryGetValue(stelle, out var andere)) Vereinen(i, andere);
            else stellen[stelle] = i;
        }
        var mitten = new Dictionary<int, (Vector3 Summe, int Anzahl)>();
        for (var i = 0; i < ecken.Length; i++)
        {
            var w = Finden(i);
            var (summe, anzahl) = mitten.GetValueOrDefault(w);
            mitten[w] = (summe + ecken[i], anzahl + 1);
        }
        var masse = ScheibenMasse(ecken, Finden);
        // Gleichmäßige Auswahl (Schmied-Fensterlicht, 22.12.2026): Die Scheiben werden nach dem Winkel um die Mitte aller Fenster geordnet, und jede
        // bekommt als Kennung den Wert des goldenen Schnitts ihres Rangs. Der Shader addiert dazu einen Wert je Haus und Nacht, darum leuchten bei
        // jedem Anteil fast genau so viele Fenster, und zwar rundum verteilt; mit reinem Zufall blieb bei Häusern mit wenigen Fenstern manchmal
        // eine ganze Wand dunkel.
        var alle = mitten.Values.Aggregate(Vector3.Zero, (a, m) => a + m.Summe / m.Anzahl) / Mathf.Max(mitten.Count, 1);
        var rang = mitten.OrderBy(m => Mathf.Atan2((m.Value.Summe / m.Value.Anzahl).Z - alle.Z, (m.Value.Summe / m.Value.Anzahl).X - alle.X))
                         .ThenBy(m => m.Key).Select((m, i) => (m.Key, i)).ToDictionary(t => t.Key, t => t.i);
        var farben = new Color[ecken.Length];
        var uv2 = new Vector2[ecken.Length];
        for (var i = 0; i < ecken.Length; i++)
        {
            var w = Finden(i);
            var (summe, anzahl) = mitten[w];
            var mitte = summe / anzahl;
            var h = Streuung(Millimeter(mitte.X) / 10, Millimeter(mitte.Y) / 10, Millimeter(mitte.Z) / 10);
            // Blau und Alpha: Breite und Höhe der Scheibe in halben Metern (Byte 1–254; 255 = keine Maße, dann zeigt der Shader keine Silhouette)
            var m = masse[w];
            var breite = Mathf.Clamp(Mathf.Round(m.Breite / 2f * 255f), 1, 254) / 255f;
            var hoehe = Mathf.Clamp(Mathf.Round(m.Hoehe / 2f * 255f), 1, 254) / 255f;
            var gleichmaessig = (uint)(((rang[w] * 0.6180339887) % 1.0) * 65536.0) & 0xFFFF;
            farben[i] = new Color((gleichmaessig & 0xFF) / 255f, (gleichmaessig >> 8) / 255f, breite, hoehe);
            uv2[i] = new Vector2((new Vector2(ecken[i].X, ecken[i].Z).Dot(m.Richtung) - m.Links) / Mathf.Max(m.Breite, 1e-4f),
                                 (ecken[i].Y - m.Unten) / Mathf.Max(m.Hoehe, 1e-4f));
            // S3 kodiert die Stube in getrennten UV2-Intervallen. Der Shader stellt die Scheiben-UV wieder her.
            uv2[i].X += 2 * Stubenwahl.Raum(h);
        }
        return (farben, uv2);

        // Breite, Höhe und Lage einer senkrechten Scheibe: waagerechte Richtung aus der Hauptachse der Ecken im Grundriss
        static Dictionary<int, (Vector2 Richtung, float Links, float Breite, float Unten, float Hoehe)> ScheibenMasse(Vector3[] ecken, Func<int, int> finden)
        {
            var gruppen = new Dictionary<int, List<int>>();
            for (var i = 0; i < ecken.Length; i++)
            {
                var w = finden(i);
                if (!gruppen.TryGetValue(w, out var liste)) gruppen[w] = liste = new List<int>();
                liste.Add(i);
            }
            var ergebnis = new Dictionary<int, (Vector2, float, float, float, float)>();
            foreach (var (w, liste) in gruppen)
            {
                Vector2 mittelpunkt = Vector2.Zero;
                foreach (var i in liste) mittelpunkt += new Vector2(ecken[i].X, ecken[i].Z);
                mittelpunkt /= liste.Count;
                float sxx = 0, szz = 0, sxz = 0;
                foreach (var i in liste)
                {
                    var d = new Vector2(ecken[i].X, ecken[i].Z) - mittelpunkt;
                    sxx += d.X * d.X; szz += d.Y * d.Y; sxz += d.X * d.Y;
                }
                var winkel = 0.5f * Mathf.Atan2(2 * sxz, sxx - szz);
                var richtung = new Vector2(Mathf.Cos(winkel), Mathf.Sin(winkel));
                float lMin = float.MaxValue, lMax = float.MinValue, yMin = float.MaxValue, yMax = float.MinValue;
                foreach (var i in liste)
                {
                    var l = new Vector2(ecken[i].X, ecken[i].Z).Dot(richtung);
                    lMin = Mathf.Min(lMin, l); lMax = Mathf.Max(lMax, l);
                    yMin = Mathf.Min(yMin, ecken[i].Y); yMax = Mathf.Max(yMax, ecken[i].Y);
                }
                ergebnis[w] = (richtung, lMin, lMax - lMin, yMin, yMax - yMin);
            }
            return ergebnis;
        }

        static int Millimeter(float meter) => (int)Mathf.Round(meter * 1000);
        static uint Streuung(int x, int y, int z)
        {
            unchecked
            {
                var h = (uint)x * 73856093u ^ (uint)y * 19349663u ^ (uint)z * 83492791u;
                h ^= h >> 13;
                h *= 0x5bd1e995u;
                return h ^ (h >> 15);
            }
        }
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Ankerpunkte
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// „Anker_Tuer“ und „Anker_Karren“ der eingesetzten Modelle, je Kennung des Gebäudes: bei Werkstätten der Betriebsname, bei den
    /// Wohnhäusern der Spielhäuser <see cref="WohnhausKennung"/>. Gemerkt werden die Knoten selbst, nicht ihre Lage: So folgen die
    /// Anker einem Gebäude, das nachher gedreht oder in eine Gruppe verschoben wird. Setzt ein Neubau dieselbe Kennung neu, ersetzt er den Eintrag.
    /// </summary>
    private readonly Dictionary<string, (Node3D? Tuer, Node3D? Karren)> _modellAnker = new();

    /// <summary>Ort, an dem Personen das Gebäude betreten (in Koordinaten der Stadt, mit der Höhe der obersten Stufe) – null, wenn es keinen Anker gibt.</summary>
    private Vector3? TuerAnker(string kennung) =>
        _modellAnker.TryGetValue(kennung, out var anker) ? AnkerLage(anker.Tuer) : null;

    /// <summary>Ort, an dem Karren am Gebäude halten (in Koordinaten der Stadt) – null, wenn es keinen Anker gibt.</summary>
    private Vector3? KarrenAnker(string kennung) =>
        _modellAnker.TryGetValue(kennung, out var anker) ? AnkerLage(anker.Karren) : null;

    private Vector3? AnkerLage(Node3D? anker) =>
        anker is not null && IsInstanceValid(anker) && anker.IsInsideTree() && !anker.IsQueuedForDeletion() ? ToLocal(anker.GlobalPosition) : null;
}
