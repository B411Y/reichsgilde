using System.Collections.Generic;
using System.Linq;
using Godot;
using Reichsgilde.Core;

namespace Reichsgilde;

/// <summary>
/// Füllhäuser (Nutzer, 05.12.2026) – ein Teil der <c>partial class Stadtansicht</c>: eingeschossige Kulissenhäuser in den Zeilen
/// (<see cref="Fuellhaeuser"/> wählt, <see cref="Zeilenbelegung"/> plant). Sie sind EIGENE Objekte (nicht im Netz des Abschnitts): je Haus ein Knoten mit
/// drei Stufen aus eigenen Dateien (<c>gebaeude/fuellhaus/f_&lt;modul&gt;_lod0|1|2.glb</c>, Tripo, Modelle für Menschen), das Modell in der Breite auf den
/// Platz gestreckt (höchstens um ein Fünftel). Die Stufen sind eigene Dateien, darum zeigen sie Skript und Sichtweite (nicht Godots Netz-Stufen, die
/// beim Import abgeschaltet sind): mit der Spielkamera (orthogonal) nach dem Zoom (Bildhöhe unter <see cref="FuellStufe1Zoom"/> die feine Stufe 0, darüber
/// Stufe 1, beim Klotznetz der Zeilen Stufe 2), mit Ego- und freier Kamera nach dem Abstand (<see cref="FuellNah"/>, <see cref="ZeilenFernAbstand"/>).
///
/// Fenster: Stufe 0 und 1 tragen das Material „Fenster“ der Wohnhäuser (Nachtlicht, <see cref="FensterStoff"/>). Brand und Ruß wie bei jedem Modell
/// (<see cref="ModellEinsetzen"/>: Dachmaterial „Stroh“ bzw. „Dachziegel“ im Ruß, Fenster und Dach für die Flammen); Schornsteine rauchen über „Anker_Schornstein“.
/// Der Boden-AO (zweite UV-Ebene) steht in einer eigenen PNG je Haus. Türen: alle Knoten „Anker_Tuer…“ (<see cref="Fuellhaus.Tueren"/>); die Häuser sind nicht
/// betretbar (keine Klickfläche, kein Platz im Kern, kein Weg zur Tür). Schnee im Winter: nicht vorgesehen (Standardmaterial ohne Wetter-Shader).
/// Startoptionen: <c>--fuelltest=1</c> (jede Kulisse ein Füllhaus, zum Messen), <c>--fuellhaeuser=0</c> (keine Füllhäuser), <c>--brand=fuellhaus</c> (das erste brennt).
/// </summary>
public partial class Stadtansicht
{
    private const string FuellOrdner = "gebaeude/fuellhaus/";

    /// <summary>Spielkamera: ab dieser Bildhöhe (m) die gröbere Stufe 1 statt der feinen Stufe 0 (mit Spiel gegen Flackern).</summary>
    private const float FuellStufe1Zoom = 60f, FuellSpiel = 6f;

    /// <summary>Ego- und freie Kamera: bis so viele Meter Abstand die Stufe 0, danach bis <see cref="ZeilenFernAbstand"/> die Stufe 1, dann Stufe 2.</summary>
    private const float FuellNah = 60f;

    /// <summary>Ein Füllhaus: Knoten, die drei Stufen und die Türen (beliebig viele „Anker_Tuer…“, später Mietshaus-Reihen).</summary>
    private sealed record Fuellhaus(Node3D Wurzel, Node3D Stufe0, Node3D? Stufe1, Node3D? Stufe2, IReadOnlyList<Node3D> Tueren);

    private readonly Dictionary<string, List<Fuellhaus>> _fuellhaeuser = new();
    private readonly Dictionary<(string, string), StandardMaterial3D> _fuellStoffe = new();
    private int _fuellStufe = -1;

    /// <summary>Startoption <c>--fuelltest=1</c>: Füllhaus statt Zeilenmodul an jeder Kulisse ohne Einwohner (voll bebaute Zeilen zur Leistungsmessung).</summary>
    private static readonly bool FuellTest = NeubauOption("--fuelltest") == "1";

    /// <summary>Startoption <c>--fuellhaeuser=0</c>: keine Füllhäuser (die Zeilen wie vorher).</summary>
    private static readonly bool FuellAus = NeubauOption("--fuellhaeuser") == "0";

    /// <summary>Plant die Füllhäuser mit (nach Startoptionen); <c>--fuelltest=1</c> macht jede Kulisse zum Füllhaus.</summary>
    private static bool FuellMitplanen
    {
        get { Fuellhaeuser.Voll = FuellTest; return !FuellAus; }
    }

    /// <summary>
    /// Setzt das Füllhaus <paramref name="h"/> (Modul „f_…“) als Kind von <paramref name="knoten"/>: auf den Platz gestreckt, Stufe 0 mit allen Einrichtungen
    /// des Modells, Stufe 1 und 2 leichter; meldet Sperrfläche, Körper (Brand) und Rahmen (Gras) wie ein Zeilenhaus.
    /// </summary>
    private void FuellhausSetzen(Node3D knoten, string abschnitt, Zeilenbelegung.Haus h, int index, float y,
        List<(Vector2, float, Vector2)> sperren, List<(Transform3D, Vector2)> koerperListe)
    {
        if (Fuellhaeuser.Von(h.Modul) is not { } art) return;
        var breite = (float)h.Breite;
        var gerade = ZeilenLage(new Zeilenplan.Lage(h.Satz, h.Modul, (float)h.Ox, (float)h.Oz, (float)h.Ex, (float)h.Ez, (float)h.Tx, (float)h.Tz, breite, false, index), y);
        var wurzel = new Node3D { Name = $"Fuellhaus_{index}", Transform = new Transform3D(gerade.Basis * Basis.FromScale(new Vector3(breite / art.Breite, 1f, 1f)), gerade.Origin) };
        knoten.AddChild(wurzel);
        var kennung = $"fuellhaus:{abschnitt}:{index}";
        var datei = FuellOrdner + art.Modul;
        var stufe0 = ModellEinsetzen(datei + "_lod0", wurzel, Vector3.Zero, new ModellZustand(), kennung);
        if (stufe0 is null) { GD.PushWarning($"[fuellhaus] {datei}_lod0 fehlt"); return; }
        FuellStoffeSetzen(stufe0.Wurzel, datei + "_lod0", false);
        Node3D? Leicht(int stufe, bool fenster)
        {
            if (Modell($"{datei}_lod{stufe}")?.Instantiate<Node3D>() is not { } n) return null;
            n.Name = "Stufe" + stufe;
            wurzel.AddChild(n);
            FuellStoffeSetzen(n, $"{datei}_lod{stufe}", fenster);
            return n;
        }
        var stufe1 = Leicht(1, true);
        var stufe2 = Leicht(2, false);
        var tueren = stufe0.Wurzel.FindChildren("Anker_Tuer*", nameof(Node3D), true, false).OfType<Node3D>().ToList();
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

        // Sperrfläche, Körper für die Flammen und Rahmen für das Gras: wie ein Zeilenhaus, nur ohne die halbe Traufgasse (das Modell füllt die ganze Breite)
        var halb = new Vector3(breite / 2f, 2f, Zeilenplan.Tiefe / 2f);
        EgoMauerTeil(new Aabb(-halb, halb * 2f), gerade * new Transform3D(Basis.Identity, new Vector3(breite / 2f, 2f, -Zeilenplan.Tiefe / 2f)), $"Zeile {abschnitt} Haus {index}");
        koerperListe.Add((gerade * new Transform3D(Basis.Identity, new Vector3(breite / 2f, 0, -Zeilenplan.Tiefe / 2f)), new Vector2(breite / 2f, Zeilenplan.Tiefe / 2f)));
        var (mx, mz) = h.Mitte;
        sperren.Add((new Vector2((float)mx, (float)mz), Mathf.Atan2(-(float)h.Tx, -(float)h.Tz), new Vector2(breite / 2f, Zeilenplan.Tiefe / 2f)));
    }

    /// <summary>
    /// Gibt den Flächen mit Textur (Wand, Dach) den Boden-AO aus der PNG neben dem Modell (zweite UV-Ebene), je Datei einmal; das Material „Fenster“ bekommt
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
                if (stoff.AlbedoTexture is null) continue; // Stufe 2: nur Farbe
                if (!_fuellStoffe.TryGetValue((datei, stoff.ResourceName), out var mit))
                {
                    mit = (StandardMaterial3D)stoff.Duplicate();
                    var pfad = $"res://assets/modelle/{datei}_ao.png";
                    if (ResourceLoader.Exists(pfad) && GD.Load<Texture2D>(pfad) is { } ao)
                    {
                        mit.AOEnabled = true;
                        mit.AOTexture = ao;
                        mit.AOOnUV2 = true;
                        mit.AOLightAffect = 0.5f;
                    }
                    _fuellStoffe[(datei, stoff.ResourceName)] = mit;
                }
                if (teil.GetSurfaceOverrideMaterial(i) is null) teil.SetSurfaceOverrideMaterial(i, mit);
            }
        }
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
