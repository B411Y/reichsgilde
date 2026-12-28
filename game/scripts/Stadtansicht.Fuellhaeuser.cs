using System.Collections.Generic;
using System.Linq;
using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Zeit;

namespace Reichsgilde;

/// <summary>
/// Füllhäuser (Nutzer, 05.12.2026) – ein Teil der <c>partial class Stadtansicht</c>: eingeschossige Kulissenhäuser in den Zeilen
/// (<see cref="Fuellhaeuser"/> wählt, <see cref="Zeilenbelegung"/> plant). Sie sind EIGENE Objekte (nicht im Netz des Abschnitts): je Haus ein Knoten mit
/// drei Stufen aus eigenen Dateien (<c>gebaeude/fuellhaus/f_&lt;modul&gt;_lod0|1|2.glb</c>, Tripo, Modelle für Menschen), alle Stufen mit demselben Eingang zur Straße
/// und mit Dach in den Platz eingepasst (Hauslage). Die Stufen sind eigene Dateien, darum zeigen sie Skript und Sichtweite (nicht Godots Netz-Stufen, die
/// beim Import abgeschaltet sind): mit der Spielkamera (orthogonal) nach dem Zoom (Bildhöhe unter <see cref="FuellStufe1Zoom"/> die feine Stufe 0, darüber
/// Stufe 1, beim Klotznetz der Zeilen Stufe 2), mit Ego- und freier Kamera nach dem Abstand (<see cref="FuellNah"/>, <see cref="ZeilenFernAbstand"/>).
///
/// Fenster: Stufe 0 und 1 tragen das Material „Fenster“ der Wohnhäuser (Nachtlicht, <see cref="FensterStoff"/>). Brand und Ruß wie bei jedem Modell
/// (<see cref="ModellEinsetzen"/>: Dachmaterial „Stroh“ bzw. „Dachziegel“ im Ruß, Fenster und Dach für die Flammen); Schornsteine rauchen über „Anker_Schornstein“.
/// Der Boden-AO (zweite UV-Ebene) liegt im gemeinsamen Atlas feld_ao.png. Türen: Paare aus Schwelle und Vorplatz (<see cref="Fuellhaus.Tueren"/>); die Häuser sind nicht
/// betretbar (keine Klickfläche, kein Platz im Kern, kein Weg zur Tür). Schnee im Winter: alle Flächen außer „Fenster“ tragen <c>fuellhaus.gdshader</c> (<see cref="FuellStoffBauen"/>: Albedo, AO auf UV2, Wetter der Zeilenhäuser).
/// Startoptionen: <c>--fuelltest=1</c> (jede Kulisse ein Füllhaus, zum Messen), <c>--fuellhaeuser=0</c> (keine Füllhäuser), <c>--brand=fuellhaus</c> (das erste brennt).
/// </summary>
public partial class Stadtansicht
{
    private const string FuellOrdner = "gebaeude/fuellhaus/";

    /// <summary>Spielkamera: ab dieser Bildhöhe (m) die gröbere Stufe 1 statt der feinen Stufe 0 (mit Spiel gegen Flackern).</summary>
    private const float FuellStufe1Zoom = 60f, FuellSpiel = 6f;

    /// <summary>Ego- und freie Kamera: bis so viele Meter Abstand die Stufe 0, danach bis <see cref="ZeilenFernAbstand"/> die Stufe 1, dann Stufe 2.</summary>
    private const float FuellNah = 60f;

    private sealed record FuellEingang(Node3D Schwelle, Node3D Vorplatz, Vector3 AussenLokal);
    private sealed record Fuellhaus(Node3D Wurzel, Node3D Stufe0, Node3D? Stufe1, Node3D? Stufe2, IReadOnlyList<FuellEingang> Tueren);

    // Beide Knoten liegen im selben Modellrahmen. Die 2 cm Höhe des Vorplatzes
    // bleiben bei der Bestimmung der Straßenrichtung außer Betracht.
    private static List<FuellEingang> FuellEingaenge(Node3D wurzel, string modul)
    {
        const string prefix = "Anker_Tuer";
        var liste = new List<FuellEingang>();
        foreach (var a in wurzel.FindChildren(prefix + "*", nameof(Node3D), true, false).OfType<Node3D>())
        {
            var suffix = a.Name.ToString()[prefix.Length..];
            var name = "Tuer_" + modul[2..] + suffix;
            var schwelle = a.GetParent().GetNodeOrNull<Node3D>(name);
            if (schwelle is null)
            {
                GD.PushWarning($"[fuellhaus] {name} fehlt zu {a.Name}");
                continue;
            }
            var richtung = a.Position - schwelle.Position;
            richtung.Y = 0;
            if (richtung.IsZeroApprox())
            {
                GD.PushWarning($"[fuellhaus] {name} ohne Außenrichtung");
                continue;
            }
            liste.Add(new FuellEingang(schwelle, a, richtung.Normalized()));
        }
        if (liste.Count == 0) GD.PushWarning($"[fuellhaus] {modul} ohne gültigen Hauseingang");
        return liste;
    }

    // Eine Variante pro tatsächlich benutzter Kombination. Keine Veränderung
    // der geteilten GLB und keine zusätzlichen Materialgruppen.
    private readonly Dictionary<(Mesh, Traufprofil), ArrayMesh> _fuellTraufen = new();

    private void FuellTraufe(Node3D wurzel, Traufprofil profil, bool fern = false, bool ziegelNah = false)
    {
        if (profil.Seiten == default && !fern && !ziegelNah) return;
        foreach (var teil in wurzel.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
        {
            if (teil.Mesh is not ArrayMesh quelle) continue;
            if (!_fuellTraufen.TryGetValue((quelle, profil), out var ziel))
            {
                ziel = new ArrayMesh { ResourceName = quelle.ResourceName };
                for (int i = 0; i < quelle.GetSurfaceCount(); i++)
                {
                    var daten = quelle.SurfaceGetArrays(i);
                    var stoff = quelle.SurfaceGetMaterial(i);
                    var ziegelFern = ziegelNah && stoff?.ResourceName == "Dachziegel" ? Dachreihen.Ziegelmodul(daten) : null;
                    if (stoff?.ResourceName is "Stroh" or "Dachziegel")
                    {
                        var ecken = daten[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                        for (int j = 0; j < ecken.Length; j++) ecken[j] = profil.Punkt(ecken[j]);
                        daten[(int)Mesh.ArrayType.Vertex] = ecken;
                        if (fern && stoff.ResourceName == "Stroh") Fernreet(daten);
                    }
                    ziel.AddSurfaceFromArrays(quelle.SurfaceGetPrimitiveType(i), daten, null,
                        ziegelFern is null ? null : new Godot.Collections.Dictionary { [Dachreihen.ZiegelFehler] = ziegelFern });
                    ziel.SurfaceSetMaterial(i, stoff);
                    ziel.SurfaceSetName(i, quelle.SurfaceGetName(i));
                }
                _fuellTraufen[(quelle, profil)] = ziel;
            }
            // ModellEinsetzen kann das Nachtlicht der Fenster schon gebunden haben.
            var stoffe = new Material?[quelle.GetSurfaceCount()];
            for (int i = 0; i < stoffe.Length; i++) stoffe[i] = teil.GetSurfaceOverrideMaterial(i);
            teil.Mesh = ziel;
            for (int i = 0; i < stoffe.Length; i++)
                if (stoffe[i] is { } stoff) teil.SetSurfaceOverrideMaterial(i, stoff);
        }
    }

    private readonly Dictionary<string, List<Fuellhaus>> _fuellhaeuser = new();
    private readonly Dictionary<(string, string), ShaderMaterial> _fuellStoffe = new();
    private int _fuellStufe = -1;

    /// <summary>Startoption <c>--fuelltest=1</c>: Füllhaus statt Zeilenmodul an jeder Kulisse ohne Einwohner (voll bebaute Zeilen zur Leistungsmessung).</summary>
    private static readonly bool FuellTest = NeubauOption("--fuelltest") == "1";

    /// <summary>Startoption <c>--fuellhaeuser=0</c>: keine Füllhäuser (die Zeilen wie vorher).</summary>
    private static readonly bool FuellAus = NeubauOption("--fuellhaeuser") == "0";

    /// <summary>
    /// Die Füllhäuser für die Planung der Zeilen (nach Startoptionen): der Plan des Kerns (<paramref name="plan"/>, <see cref="Bauwesen.FuellhaeuserJetzt"/>),
    /// null mit <c>--fuellhaeuser=0</c> (gesperrt bleiben die Parzellen im Kern trotzdem); <c>--fuelltest=1</c> macht jede Kulisse zum Füllhaus.
    /// </summary>
    private static Fuellhausplan? FuellMitplanen(Fuellhausplan plan)
    {
        Fuellhaeuser.Voll = FuellTest;
        return FuellAus ? null : plan;
    }

    /// <summary>
    /// Setzt das Füllhaus <paramref name="h"/> (Modul „f_…“) als Kind von <paramref name="knoten"/>: auf den Platz gestreckt, Stufe 0 mit allen Einrichtungen
    /// des Modells, Stufe 1 und 2 leichter; meldet Sperrfläche, Körper (Brand) und Rahmen (Gras) wie ein Zeilenhaus.
    /// </summary>
    private void FuellhausSetzen(Node3D knoten, string abschnitt, Zeilenbelegung.Haus h, int index, float y,
        List<(Vector2, float, Vector2)> sperren, List<(Transform3D, Vector2, ZeilenMass?)> koerperListe)
    {
        if (Fuellhaeuser.Von(h.Modul) is not { } art) return;
        var breite = (float)h.Breite;
        var gerade = ZeilenLage(new Zeilenplan.Lage(h.Satz, h.Modul, (float)h.Ox, (float)h.Oz, (float)h.Ex, (float)h.Ez, (float)h.Tx, (float)h.Tz, breite, false, index), y);
        var eckL = Fuellhaeuser.IstEckL(h.Modul);
        var tiefe = (float)h.TiefeWirksam;
        var lage = Hauslage.Fuellhaus(art, breite, tiefe);
        var (sx, sz) = ((float)lage.Xx, (float)lage.Zz); // nur für die beiden Flügel des L
        var wurzel = new Node3D { Name = $"Fuellhaus_{index}", Transform = gerade * ModellImPlatz(lage) };
        knoten.AddChild(wurzel);
        var kennung = $"fuellhaus:{abschnitt}:{index}";
        var datei = FuellOrdner + art.Datei;
        var stufe0 = ModellEinsetzen(datei + "_lod0", wurzel, Vector3.Zero, new ModellZustand(), kennung);
        if (stufe0 is null) { GD.PushWarning($"[fuellhaus] {datei}_lod0 fehlt"); return; }
        var profil = new Traufprofil(art.Breite, eckL ? art.Breite : Zeilenplan.Tiefe, Traufen(h));
        FuellTraufe(stufe0.Wurzel, profil, ziegelNah: !art.Stroh);
        FuellStoffeSetzen(stufe0.Wurzel, datei + "_lod0", false);
        Node3D? Leicht(int stufe, bool fenster)
        {
            if (Modell($"{datei}_lod{stufe}")?.Instantiate<Node3D>() is not { } n) return null;
            n.Name = "Stufe" + stufe;
            wurzel.AddChild(n);
            FuellTraufe(n, profil, fern: stufe == 2);
            FuellStoffeSetzen(n, $"{datei}_lod{stufe}", fenster);
            return n;
        }
        var stufe1 = Leicht(1, true);
        var stufe2 = Leicht(2, false);
        var tueren = FuellEingaenge(stufe0.Wurzel, art.Modul);
        if (!_fuellhaeuser.TryGetValue(abschnitt, out var liste)) _fuellhaeuser[abschnitt] = liste = new List<Fuellhaus>();
        liste.Add(new Fuellhaus(wurzel, stufe0.Wurzel, stufe1, stufe2, tueren));
        _fuellStufe = -1; // im nächsten Bild für das neue Haus setzen
        if (_brandVorgabe.Remove("fuellhaus") && _simulation is not null)
        {
            // Startoption --brand=fuellhaus: das erste Füllhaus brennt (nur Darstellung): Flammen aus Fenstern und Dach, Ruß auf dem Dach (Stroh oder Dachziegel)
            var start = _simulation.Zeit.VergangeneMinuten;
            BrandAnbringen("fuellhaus-brand:" + kennung, stufe0, start);
            BrandschadenSetzen(stufe0, true);
        }

        // Sperrfläche, Körper für die Flammen und Rahmen für das Gras: wie ein Zeilenhaus, nur ohne die halbe Traufgasse (das Modell füllt die ganze Breite);
        // das L-Eckhaus als zwei Rechtecke (Flügel A und B ohne den Platz an der Ecke), u entlang der Vorderseite, v in die Tiefe
        var rechtecke = new List<(float U0, float U1, float V0, float V1)>();
        if (eckL)
        {
            var (platzU, platzV) = ((float)Fuellhaeuser.EckPlatzU, (float)Fuellhaeuser.EckPlatzV);
            rechtecke.Add(((float)lage.X + platzU * sx, breite, 0f, tiefe));
            rechtecke.Add((0f, (float)lage.X + platzU * sx, platzV * sz - (float)lage.Z, tiefe));
        }
        else rechtecke.Add((0f, breite, 0f, lage.Xz != 0 ? -(float)lage.Z : tiefe));
        foreach (var (u0, u1, v0, v1) in rechtecke)
        {
            var (uc, vc) = ((u0 + u1) / 2f, (v0 + v1) / 2f);
            var halb = new Vector3((u1 - u0) / 2f, 2f, (v1 - v0) / 2f);
            EgoMauerTeil(new Aabb(-halb, halb * 2f), gerade * new Transform3D(Basis.Identity, new Vector3(uc, 2f, -vc)), $"Zeile {abschnitt} Haus {index}");
            koerperListe.Add((gerade * new Transform3D(Basis.Identity, new Vector3(uc, 0, -vc)), new Vector2(halb.X, halb.Z), null));
            var welt = gerade * new Vector3(uc, 0, -vc);
            sperren.Add((new Vector2(welt.X, welt.Z), Mathf.Atan2(-(float)h.Tx, -(float)h.Tz), new Vector2(halb.X, halb.Z)));
        }
        if (eckL) EckPlatzSetzen(wurzel, h, sx, sz);
    }

    private readonly List<Decal> _eckPflaster = new();
    private static ImageTexture? _pflasterDecalBild;

    /// <summary>Im Winter liegt der Schnee der Karte auf dem Hof: das Pflaster-Decal der Eckhäuser ist dann aus (Aufruf aus <c>JahreszeitSetzen</c>).</summary>
    private void EckPflasterJahreszeit(bool winter)
    {
        _eckPflaster.RemoveAll(d => !IsInstanceValid(d));
        foreach (var d in _eckPflaster) d.Visible = !winter;
    }

    /// <summary>Pflasterbild des Decals: Steine in versetztem Raster (etwa 15 cm), dunkle Fugen, ein Rand, der innerhalb von etwa 0,6 m weich in die Karte ausläuft (einmal gebaut).</summary>
    private static ImageTexture PflasterDecalBild()
    {
        if (_pflasterDecalBild is not null) return _pflasterDecalBild;
        const int n = 256;
        var bild = Image.CreateEmpty(n, n, false, Image.Format.Rgba8);
        const int stein = 8;
        for (var y = 0; y < n; y++)
        {
            var reihe = y / stein;
            for (var x = 0; x < n; x++)
            {
                var xv = (x + (reihe % 2) * stein / 2);
                var spalte = xv / stein;
                var wurf = (uint)(reihe * 73856093 ^ spalte * 19349663);
                var hell = 0.80f + (wurf % 100) / 100f * 0.35f;
                var fuge = (xv % stein == 0 || y % stein == 0) ? 0.62f : 1f;
                var g = 0.40f * hell * fuge;
                // Rand: Abstand zur nächsten Kante in Bildteilen; die Außenränder (0,6 m von rund 7,5 m) laufen aus
                var d = Mathf.Min(Mathf.Min(x, n - 1 - x), Mathf.Min(y, n - 1 - y)) / (float)n;
                var a = Mathf.Clamp(d / 0.08f, 0f, 1f);
                a = a * a * (3f - 2f * a);
                bild.SetPixel(x, y, new Color(g * 1.00f, g * 0.93f, g * 0.82f, a));
            }
        }
        return _pflasterDecalBild = ImageTexture.CreateFromImage(bild);
    }

    /// <summary>Der Platz an der Kreuzungsecke des L-Eckhauses: Pflaster (Decal) oder Grün (nichts über dem Kartenboden) per Wurf, dazu ein bis drei Requisiten aus dem Bestand (Bank, Fässer, Ziehbrunnen, Baum).</summary>
    private void EckPlatzSetzen(Node3D wurzel, Zeilenbelegung.Haus h, float sx, float sz)
    {
        var schluessel = h.Parzelle + "|eckplatz";
        var gruen = Zeilenplan.Streuwert(schluessel + "|art") % 2 == 0;
        var (breite, tiefe) = ((float)Fuellhaeuser.EckPlatzU * sx, (float)Fuellhaeuser.EckPlatzV * sz);
        // Der Knoten gleicht die Streckung des Hauses aus: darin gelten Meter (u entlang der Vorderseite, −z in die Tiefe)
        var platz = new Node3D { Name = "Platz", Transform = new Transform3D(Basis.FromScale(new Vector3(1f / sx, 1f, 1f / sz)), Vector3.Zero) };
        wurzel.AddChild(platz);
        // Keine Bodenplatte (Nutzer 09.12.2026): Der Boden der Karte samt Schnee bleibt sichtbar. Grün: nichts darüber; Pflaster: ein Decal mit weich auslaufendem Rand,
        // das im Winter ausgeblendet wird (dort liegt der Schnee der Karte).
        if (!gruen)
        {
            var decal = new Decal
            {
                Name = "Pflaster", Size = new Vector3(breite + 1.2f, 0.6f, tiefe + 1.2f), Position = new Vector3(breite / 2f, 0f, -tiefe / 2f),
                TextureAlbedo = PflasterDecalBild(), UpperFade = 0.3f, LowerFade = 0.3f, Visible = _jahreszeit != Jahreszeit.Winter,
            };
            platz.AddChild(decal);
            _eckPflaster.RemoveAll(d => !IsInstanceValid(d));
            _eckPflaster.Add(decal);
        }
        var teile = gruen
            ? new[] { ("natur/natur_original_baeume", "Apfel1"), ("natur/natur_original_baeume", "Kirsche1"), ("props/props_gegenstaende", "Bank1"), ("natur/natur_original_baeume", "Holunder1") }
            : new[] { ("props/fuellung_wasserstelle", "Ziehbrunnen"), ("props/props_gegenstaende", "Bank1"), ("props/props_gegenstaende", "Fass1"), ("props/props_gegenstaende", "Fass2") };
        var anzahl = 1 + (int)(Zeilenplan.Streuwert(schluessel + "|anzahl") % 3);
        var zellen = new[] { (0.5f, 0.5f), (0.25f, 0.75f), (0.75f, 0.25f), (0.25f, 0.25f), (0.75f, 0.75f) };   // Mitte zuerst, nie nah an den Hauswänden
        var belegt = 0;
        for (var i = 0; i < 12 && belegt < anzahl; i++)
        {
            var wurf = Zeilenplan.Streuwert($"{schluessel}|teil{i}");
            var (datei, knoten) = teile[(int)(wurf % (uint)teile.Length)];
            var (fu, fv) = zellen[belegt];
            var drehung = (wurf >> 8) % 360 * Mathf.Pi / 180f;
            var lage = new Transform3D(new Basis(Vector3.Up, drehung), new Vector3(fu * breite, 0f, -fv * tiefe));
            if (IstOriginalBaum(datei))
            {
                // dieselben Spielbäume wie auf der Karte: Windstoff mit Jahreszeit, Winterfassung, Nah- und Fernstufe (Stadtansicht.Baeume.cs)
                if (BaumStufenBauen(platz, datei, knoten, knoten + (belegt + 1), new List<Transform3D> { lage }, true) is null) continue;
            }
            else
            {
                if (NaturNetz(datei, knoten, false) is not { } netz) continue;
                platz.AddChild(new MeshInstance3D { Name = knoten + (belegt + 1), Mesh = netz, Transform = lage });
            }
            belegt++;
        }
    }

    /// <summary>
    /// Bindet die gemeinsamen Farbtexturen und den AO-Atlas auf UV2 in Stufe 0 und 1. Das Material „Fenster“ bekommt
    /// auf Wunsch (<paramref name="fenster"/>, Stufe 1) das Nachtlicht der Wohnhäuser (Stufe 0 macht <see cref="ModellEinsetzen"/> selbst).
    /// </summary>
    private void FuellStoffeSetzen(Node3D wurzel, string datei, bool fenster)
    {
        foreach (var teil in wurzel.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
        {
            if (teil.Mesh is not { } netz) continue;
            for (var i = 0; i < netz.GetSurfaceCount(); i++)
            {
                if (netz.SurfaceGetMaterial(i) is not StandardMaterial3D stoff) continue;
                if (stoff.ResourceName == "Fenster")
                {
                    if (fenster) teil.SetSurfaceOverrideMaterial(i, FensterStoff(Fenstergruppe.Wohnen, stoff));
                    continue;
                }
                // LOD2 hat keinen AO-Atlas und keine Saumfalte. Die vier bzw. acht
                // Dreiecke tragen dieselbe Reettextur und S7-Maske wie die Zeile.
                if (stoff.ResourceName == "Stroh" && datei.EndsWith("_lod2", System.StringComparison.Ordinal))
                {
                    teil.SetSurfaceOverrideMaterial(i, ZeilenStrohStoff());
                    continue;
                }
                if (!_fuellStoffe.TryGetValue((datei, stoff.ResourceName), out var mit))
                {
                    var ao = datei.EndsWith("_lod2", System.StringComparison.Ordinal)
                        ? null : GD.Load<Texture2D>("res://assets/modelle/gebaeude/fuellhaus/feld_ao.png");
                    mit = FuellStoffBauen(stoff, ao);
                    if (stoff.ResourceName is "Stroh" or "Dachziegel")
                        mit.SetShaderParameter("s7_traufe", S7Traufhoehe(netz.SurfaceGetArrays(i)));
                    _fuellStoffe[(datei, stoff.ResourceName)] = mit;
                }
                if (teil.GetSurfaceOverrideMaterial(i) is null) teil.SetSurfaceOverrideMaterial(i, mit);
            }
        }
    }

    private static Shader? _fuellShader;

    /// <summary>Ist das Material eines der Füllhaus-Shader-Materialien (<c>fuellhaus.gdshader</c>)?</summary>
    private static bool FuellIstStoff(ShaderMaterial stoff) => _fuellShader is not null && stoff.Shader == _fuellShader;

    /// <summary>
    /// Material eines Füllhauses (Wand oder Dach) aus dem Standardmaterial des Modells: Albedo-Textur oder -Farbe, Rauheit und Boden-AO (UV2) bleiben,
    /// dazu trägt es das Wetter der Zeilenhäuser (<c>fuellhaus.gdshader</c>: Schnee, Nässe). „Stroh“ ist das steile Strohdach (Schnee wie im Trim-Shader).
    /// </summary>
    private static ShaderMaterial FuellStoffBauen(StandardMaterial3D vorlage, Texture2D? ao)
    {
        _fuellShader ??= GD.Load<Shader>("res://assets/shader/fuellhaus.gdshader");
        var stoff = new ShaderMaterial { ResourceName = vorlage.ResourceName, Shader = _fuellShader };
        if (ao is not null)
        {
            var pfad = vorlage.ResourceName == "Stroh"
                ? "res://assets/texturen/neubau/strohdach_cc0_albedo.png"
                : "res://assets/texturen/neubau/trim_s2_albedo.png";
            stoff.SetShaderParameter("albedo_tex", GD.Load<Texture2D>(pfad));
            if (vorlage.ResourceName != "Stroh")
                stoff.SetShaderParameter("relief_tex", GD.Load<Texture2D>("res://assets/texturen/neubau/trim_s2_normal.png"));
        }
        stoff.SetShaderParameter("albedo_farbe", ao is null ? vorlage.AlbedoColor : Colors.White);
        stoff.SetShaderParameter("rauheit", vorlage.Roughness);
        // Nur das Reet der beiden texturierten Stufen trägt den Halmrand und die Bündeltönung.
        stoff.SetShaderParameter("halmsaum", vorlage.ResourceName == "Stroh" && ao is not null);
        stoff.SetShaderParameter("stroh_dach", vorlage.ResourceName == "Stroh" ? 1f : 0f);
        stoff.SetShaderParameter("ziegel_dach", vorlage.ResourceName == "Dachziegel");
        // Reet wie im Zeilendach: auch bei voller S7-Decke das ganze Fleckenprofil nutzen, auf großen und kleinen Dächern gleich.
        if (vorlage.ResourceName == "Stroh") stoff.SetShaderParameter("s7_dach_flecken", 1f);
        if (ao is not null)
        {
            stoff.SetShaderParameter("ao_tex", ao);
            stoff.SetShaderParameter("ao_vorhanden", 1f);
            stoff.SetShaderParameter("ao_licht", 0.5f);
        }
        return stoff;
    }

    /// <summary>Brandschaden am Dach eines Füllhauses: Kopie des Füllhaus-Materials mit <c>russ_tint</c> und der Rußschicht, je Haus und Vorlage einmal; Farbe und Schicht wachsen mit dem Brandgrad (wie <see cref="NeubauRussStoff"/>). Ohne <paramref name="mitSchicht"/> nur die Farbe (Stroh der Zeilen: dort liegt die Schicht auf einer eigenen Fläche ohne Fransen).</summary>
    private ShaderMaterial FuellRussStoff(ShaderMaterial vorlage, string name, Brandgrad grad, bool mitSchicht = true)
    {
        var stroh = Strohstoffe.Contains(name);
        var schluessel = (vorlage.GetInstanceId(), 8 + (stroh ? 2 : 0) + (mitSchicht ? 0 : 4));
        if (grad.Kopien.TryGetValue(schluessel, out var fertig)) return (ShaderMaterial)fertig;
        var kopie = (ShaderMaterial)vorlage.Duplicate();
        var anteil = NeubauBrand.RussAnteil(false, stroh);
        // Das Stroh der Zeilen setzt seine Rauheit nicht, dann gilt der Wert aus strohdach.gdshader
        var gesetzt = vorlage.GetShaderParameter("rauheit");
        var rauheit = gesetzt.VariantType == Variant.Type.Nil ? 0.95f : gesetzt.AsSingle();
        var rauheitRuss = NeubauBrand.Rauheit(rauheit);
        void Farbe(float g)
        {
            kopie.SetShaderParameter("russ_tint", Colors.White.Lerp(Russ, anteil * g));
            kopie.SetShaderParameter("rauheit", Mathf.Lerp(rauheit, rauheitRuss, g));
        }
        Farbe(grad.DachWert);
        grad.Dach.Add(Farbe);
        if (mitSchicht) kopie.NextPass = RussSchichtHaus(stroh, grad);
        return (ShaderMaterial)(grad.Kopien[schluessel] = kopie);
    }

    /// <summary>Die Stufen der Füllhäuser nachführen (jedes Bild, nach <see cref="ZeilenFernstufePruefen"/>): Zoom der Spielkamera, Abstand bei Ego- und freier Kamera.</summary>
    private void FuellhausStufePruefen()
    {
        if (_fuellhaeuser.Count == 0 || GetViewport().GetCamera3D() is not { } kamera) return;
        var stufe = kamera.Projection == Camera3D.ProjectionType.Orthogonal
            ? (_zeilenFernModus == 1 ? 3 : kamera.Size >= FuellStufe1Zoom + (_fuellStufe == 1 ? -FuellSpiel : 0) ? 1 : 0)
            : 2;
        if (stufe == _fuellStufe) return;
        _fuellStufe = stufe;
        foreach (var liste in _fuellhaeuser.Values)
            foreach (var f in liste)
            {
                if (!IsInstanceValid(f.Wurzel)) continue;
                if (stufe == 2)
                {
                    FuellReichweite(f.Stufe0, 0f, FuellNah);
                    if (f.Stufe1 is not null) FuellReichweite(f.Stufe1, FuellNah, ZeilenFernAbstand);
                    if (f.Stufe2 is not null) FuellReichweite(f.Stufe2, ZeilenFernAbstand, 0f);
                    f.Stufe0.Visible = true;
                    if (f.Stufe1 is not null) f.Stufe1.Visible = true;
                    if (f.Stufe2 is not null) f.Stufe2.Visible = true;
                    continue;
                }
                FuellReichweite(f.Stufe0, 0f, 0f);
                if (f.Stufe1 is not null) FuellReichweite(f.Stufe1, 0f, 0f);
                if (f.Stufe2 is not null) FuellReichweite(f.Stufe2, 0f, 0f);
                // fehlt eine gröbere Stufe, bleibt die feinere stehen
                var zeige = stufe == 1 && f.Stufe1 is null ? 0 : stufe == 3 && f.Stufe2 is null ? (f.Stufe1 is null ? 0 : 1) : stufe;
                f.Stufe0.Visible = zeige == 0;
                if (f.Stufe1 is not null) f.Stufe1.Visible = zeige == 1;
                if (f.Stufe2 is not null) f.Stufe2.Visible = zeige == 3;
            }
    }

    /// <summary>Sichtweite aller Netze unter dem Knoten: ab <paramref name="von"/> bis <paramref name="bis"/> Meter (0 = unbegrenzt), mit Spiel gegen Flackern.</summary>
    private static void FuellReichweite(Node3D wurzel, float von, float bis)
    {
        foreach (var teil in wurzel.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
        {
            (teil.VisibilityRangeBegin, teil.VisibilityRangeBeginMargin) = (von, von > 0f ? ZeilenFernSpiel : 0f);
            (teil.VisibilityRangeEnd, teil.VisibilityRangeEndMargin) = (bis, bis > 0f ? ZeilenFernSpiel : 0f);
        }
    }
}
