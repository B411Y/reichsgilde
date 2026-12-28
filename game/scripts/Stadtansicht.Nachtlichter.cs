using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Buerger;
using Reichsgilde.Core.Ordnung;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

namespace Reichsgilde;

/// <summary>
/// Nachtlichter (PR #207, Teil der <c>partial class Stadtansicht</c>): nur Stimmung, ohne Wirkung auf das Spiel. Die Teile stehen in
/// <c>gebaeude/lichter.glb</c> (Handlaterne, Fackel, Wandlaterne, Feuerkorb, Ewiges Licht).
/// <list type="bullet">
/// <item><b>Feste Lichter</b> hängen an Ankern der Gebäude: Feuerkörbe an <c>Anker_Feuer_&lt;n&gt;</c> (Torburgen, Wachturm, Schilderhäuschen),
/// Wandlaternen an <c>Anker_Laterne</c> (Wirtshaus, Rathaus), das Ewige Licht an <c>Anker_EwigesLicht</c> (Dom, rot). Die Torfeuer sind
/// ein <see cref="MultiMeshInstance3D"/> je Mauer, die übrigen Lichter Kinder ihres Ankers – so folgen sie dem Gebäude.</item>
/// <item><b>Nachtwächter</b>: Die Wachleute auf Streife (<see cref="Wachwesen.AnwesenheitJetzt"/>, nur gelesen) gehen eine feste Runde (Markt, Viertel oder Mauer, Stadtansicht.Streife.cs) durch das
/// Gassennetz – vom Wachhaus über den Markt, durch die Gassen des Viertels oder an der Mauer entlang und zurück – und tragen nachts eine Handlaterne.</item>
/// <item><b>Passanten</b> tragen im Dunkeln eine Handlaterne, jeder dritte eine Fackel (<see cref="PassantLichtStellen"/>).</item>
/// <item><b>Flammen</b> (Phase 2 „Feuer und Flammen“, Nutzer 30.10.2026): Fackeln und Feuerkörbe brennen mit der echten Flamme (<see cref="Feuer"/>,
/// Flipbook der Simulation; das modellierte Flammenstück der Datei entfällt), in Hand- und Wandlaternen brennt ein Flämmchen hinter einer
/// durchscheinenden Scheibe (<c>laternenglas.gdshader</c>). Die Flammen haben kein eigenes Licht.</item>
/// <item><b>Leuchten</b>: Glut und Laternenscheibe mit der Flacker-Technik des Fensterlichts (<c>licht_flackern.gdshaderinc</c>). Echte
/// <see cref="OmniLight3D"/> gibt es nur für die nächsten Lichter vor der Kamera (ohne Schatten; Zahl nach der Schattenqualität: Hoch 12,
/// Mittel 6, Niedrig keine), ihr Flackern folgt dem Bild der Flamme (<see cref="Feuer.Lichtwert"/>); alle übrigen leuchten über ihre Flamme, einen
/// Heiligenschein und einen Lichtfleck am Boden (Stadtansicht.Lichtflecken.cs).</item>
/// </list>
/// Wann Lichter brennen, sagt der gemeinsame Dämmerungswert der Lichtstimmung (<see cref="_daemmerung"/>, Stadtansicht.Licht.cs): Er folgt der Jahreszeit.
/// </summary>
public partial class Stadtansicht
{
    private enum Lichtart { Feuerkorb, Wandlaterne, EwigesLicht, Handlaterne, Fackel }

    private const string LichterDatei = "gebaeude/lichter";
    private const string NachtlichtShaderPfad = "res://assets/shader/nachtlicht.gdshader";

    /// <summary>Knoten in <c>lichter.glb</c> je Art.</summary>
    private static readonly (string Knoten, Lichtart Art)[] LichterTeile =
    {
        ("Feuerkorb", Lichtart.Feuerkorb), ("Wandlaterne", Lichtart.Wandlaterne), ("EwigesLicht", Lichtart.EwigesLicht),
        ("Handlaterne", Lichtart.Handlaterne), ("Fackel", Lichtart.Fackel),
    };

    /// <summary>Wo die Flamme sitzt, im Koordinatensystem des Teils (Meter): dort steht das echte Licht.</summary>
    private static Vector3 FlammenOrt(Lichtart art) => art switch
    {
        Lichtart.Feuerkorb => new Vector3(0, 2.35f, 0),
        Lichtart.Wandlaterne => new Vector3(0, -0.4f, -0.58f),
        Lichtart.EwigesLicht => new Vector3(0, -0.5f, 0),
        Lichtart.Handlaterne => new Vector3(0, -0.14f, 0),
        _ => new Vector3(0, 0.7f, 0),
    };

    /// <summary>
    /// Wo die echte Flamme steht (Fuß der Flamme, im Koordinatensystem des Teils) und welche Feuerart sie ist; null beim Ewigen Licht (rotes Glas, keine
    /// sichtbare Flamme). Fackel und Feuerkorb: auf dem Pech bzw. der Kohle (dort begann das modellierte Flammenstück), Laternen: mitten im Glas.
    /// </summary>
    private static (Vector3 Fuss, FeuerVorgabe Vorgabe, float Groesse)? FlammenFuss(Lichtart art) => art switch
    {
        Lichtart.Fackel => (new Vector3(0, 0.5f, 0), FeuerVorgabe.Fackel, 0.85f),
        Lichtart.Feuerkorb => (new Vector3(0, 2.04f, 0), FeuerVorgabe.Feuerkorb, 1f),
        // Das Horn der Handlaterne reicht von −0,30 bis −0,13 m (Blender: `lichter.py`), das der Wandlaterne von −0,62 bis −0,34 m: die Flamme füllt etwa zwei Drittel
        Lichtart.Handlaterne => (new Vector3(0, -0.285f, 0), FeuerVorgabe.Laterne, 1.0f),
        Lichtart.Wandlaterne => (new Vector3(0, -0.6f, -0.58f), FeuerVorgabe.Laterne, 1.5f),
        _ => null,
    };

    /// <summary>Wie stark das echte Licht einer Art mit der Flamme flackert (die Werte der Feuerarten, wie in der Testszene).</summary>
    private static float LichtFlackernVon(Lichtart art) => art switch
    {
        Lichtart.Fackel => FeuerArt.Neu(FeuerVorgabe.Fackel).LichtFlackern,
        Lichtart.Feuerkorb => FeuerArt.Neu(FeuerVorgabe.Feuerkorb).LichtFlackern,
        Lichtart.EwigesLicht => 0.08f,
        _ => FeuerArt.Neu(FeuerVorgabe.Laterne).LichtFlackern,
    };

    /// <summary>Die Fackel in der Hand: wie die Fackel der Feuerarten, aber ohne Rauchsäule (sie zöge sonst starr mit der Figur mit).</summary>
    private static FeuerArt? _handfackel;
    private static FeuerArt Handfackel()
    {
        if (_handfackel is not null) return _handfackel;
        _handfackel = (FeuerArt)FeuerArt.Neu(FeuerVorgabe.Fackel).Duplicate();
        _handfackel.RauchMenge = 0f;
        return _handfackel;
    }

    /// <summary>Echtes Licht je Art: Farbe, Stärke und Reichweite (Meter).</summary>
    private static (Color Farbe, float Staerke, float Reichweite) PunktLicht(Lichtart art) => art switch
    {
        Lichtart.Feuerkorb => (new Color(1f, 0.5f, 0.18f), 3.2f, 10f),
        Lichtart.Wandlaterne => (new Color(1f, 0.58f, 0.25f), 2.0f, 7f),
        Lichtart.EwigesLicht => (new Color(1f, 0.12f, 0.06f), 0.9f, 4f),
        Lichtart.Fackel => (new Color(1f, 0.48f, 0.16f), 2.2f, 7.5f),
        _ => (new Color(1f, 0.6f, 0.28f), 1.5f, 6f),
    };

    private readonly Dictionary<Lichtart, (Mesh Netz, Transform3D Lage)> _lichtNetze = new();
    private ShaderMaterial? _flammenStoff, _laternenStoff, _ewigesStoff;
    private static Shader? _nachtlichtShader, _laternenglasShader;
    /// <summary>Die Flammen der festen Lichter (Feuerkörbe, Wandlaternen, Torfeuer): sichtbar, solange die Lichter brennen.</summary>
    private readonly List<Feuer> _festeFlammen = new();
    private bool _festeFlammenAn; // aus, bis die Nachtlichter das erste Mal gestellt werden (Hauptmenü und Kartenwerkstatt: nie)

    /// <summary>So viele Varianten je Material mit festem Startwert des Flackerns für die Lichter in der Hand (<see cref="TaktStoff"/>).</summary>
    private const int TaktVarianten = 8;
    private readonly Dictionary<(ShaderMaterial Grund, int Nummer), ShaderMaterial> _taktStoffe = new();
    private bool _lichterGeladen;

    /// <summary>0 = Lichter aus (Tag), 1 = alle brennen; dazwischen die Dämmerung. Der gestellte Wert wird nur bei merklicher Änderung weitergegeben.</summary>
    private float _lampenAn, _lampenGestellt = -1;

    // ═════════════════════════════════════════════════════════════════════════
    //  Teile und Materialien
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Lädt <c>lichter.glb</c> einmal: je Teil eine Kopie des Netzes, deren Laternenscheiben das Nachtlicht-Material tragen (Hand- und Wandlaterne
    /// durchscheinend, damit man die Flamme dahinter sieht). Das modellierte Flammenstück („Flamme“) fällt weg: Dort brennt die echte Flamme.
    /// </summary>
    private void LichterLaden()
    {
        if (_lichterGeladen) return;
        _lichterGeladen = true;
        if (Modell(LichterDatei)?.Instantiate<Node3D>() is not { } kasten) return;
        foreach (var (name, art) in LichterTeile)
        {
            if (kasten.FindChild(name, true, false) is not MeshInstance3D teil || teil.Mesh is not ArrayMesh original) continue;
            var netz = new ArrayMesh();
            for (var i = 0; i < original.GetSurfaceCount(); i++)
            {
                var stoff = original.SurfaceGetMaterial(i) as BaseMaterial3D;
                if (stoff?.ResourceName == "Flamme") continue; // die echte Flamme brennt an seiner Stelle
                netz.AddSurfaceFromArrays(original.SurfaceGetPrimitiveType(i), original.SurfaceGetArrays(i));
                var neu = netz.GetSurfaceCount() - 1;
                netz.SurfaceSetMaterial(neu, stoff);
                switch (stoff?.ResourceName)
                {
                    case "Laternenlicht":
                        netz.SurfaceSetMaterial(neu, art == Lichtart.EwigesLicht ? _ewigesStoff ??= NachtlichtStoff("Ewig", stoff) : _laternenStoff ??= NachtlichtStoff("Laternenlicht", stoff));
                        break;
                    case "Farben": FarbenEinrichten(stoff); break;
                }
            }
            _lichtNetze[art] = (netz, teil.Transform);
        }
        kasten.Free();
    }

    /// <summary>
    /// Das Material einer Laternenscheibe für die ganze Stadt: die Farbe der Datei bei Tag, nachts Emission in der Farbe des Lichts (etwa
    /// 1.800–2.000 K); das Ewige Licht rot und ruhig. Offenes Feuer (Fackel, Feuerkorb) ist seit Phase 2 die echte Flamme (<see cref="Feuer"/>).
    /// </summary>
    private ShaderMaterial NachtlichtStoff(string art, BaseMaterial3D vorlage)
    {
        _nachtlichtShader ??= GD.Load<Shader>(NachtlichtShaderPfad);
        _laternenglasShader ??= GD.Load<Shader>("res://assets/shader/laternenglas.gdshader");
        // Hand- und Wandlaterne: durchscheinendes Horn, dahinter die echte Flamme; das Ewige Licht bleibt rotes, dichtes Glas
        var stoff = new ShaderMaterial { Shader = art == "Laternenlicht" ? _laternenglasShader : _nachtlichtShader, ResourceName = vorlage.ResourceName };
        stoff.SetShaderParameter("farbe", vorlage.AlbedoColor);
        stoff.SetShaderParameter("rauheit", vorlage.Roughness);
        var (farbe, staerke, flackern, tempo) = art switch
        {
            "Ewig" => (new Color(1f, 0.07f, 0.04f), 2.6f, 0.16f, 0.6f),
            _ => (new Color(1f, 0.52f, 0.16f), 3.0f, 0.32f, 1.0f),
        };
        stoff.SetShaderParameter("licht_farbe", farbe);
        stoff.SetShaderParameter("staerke", staerke);
        stoff.SetShaderParameter("flackern", flackern);
        stoff.SetShaderParameter("tempo", tempo);
        stoff.SetShaderParameter("kalt", 1f);
        return stoff;
    }

    /// <summary>Gibt den Materialien die Helligkeit der Tageszeit – nur bei merklicher Änderung. Das Ewige Licht brennt immer, bei Tag nur schwach.</summary>
    private void LichterStoffStellen()
    {
        if (Mathf.Abs(_lampenAn - _lampenGestellt) < 0.004f && (_lampenAn > 0) == (_lampenGestellt > 0)) return;
        _lampenGestellt = _lampenAn;
        _flammenStoff?.SetShaderParameter("helligkeit", _lampenAn);
        _laternenStoff?.SetShaderParameter("helligkeit", _lampenAn);
        _ewigesStoff?.SetShaderParameter("helligkeit", Mathf.Max(_lampenAn, 0.22f));
        foreach (var ((grund, _), variante) in _taktStoffe) variante.SetShaderParameter("helligkeit", grund.GetShaderParameter("helligkeit"));
    }

    /// <summary>
    /// Eine Variante des Nachtlicht-Materials <paramref name="grund"/> mit festem Startwert des Flackerns (Lichter in der Hand: Ihre Lage
    /// wandert mit, der Startwert aus der Lage würde springen). Acht Varianten je Material genügen, damit Nachbarn nicht im Gleichtakt flackern;
    /// früher stand der Startwert als Instanz-Uniform am Knoten, das belegte je Licht 16 Plätze im knappen Puffer der Grafikkarte.
    /// </summary>
    private ShaderMaterial TaktStoff(ShaderMaterial grund, int nummer)
    {
        var schluessel = (grund, (int)(Streuung(nummer, 207) % TaktVarianten));
        if (_taktStoffe.TryGetValue(schluessel, out var vorhanden)) return vorhanden;
        var variante = (ShaderMaterial)grund.Duplicate();
        variante.SetShaderParameter("phase", (schluessel.Item2 + 0.5f) / TaktVarianten);
        return _taktStoffe[schluessel] = variante;
    }

    /// <summary>
    /// Ein Licht aus dem Baukasten als eigener Knoten, mit seiner echten Flamme als Kind (<see cref="FlammeAnhaengen"/>, Startwert aus
    /// <paramref name="nummer"/>). Die Scheiben fester Lichter flackern im Takt aus ihrer Lage (der Shader rechnet ihn aus der Welt-Position);
    /// ein Licht, das sich bewegt (<paramref name="wandert"/>, in der Hand), bekommt nach <paramref name="nummer"/> eine Material-Variante mit
    /// festem Takt, und seine Fackel brennt ohne Rauchsäule.
    /// </summary>
    private MeshInstance3D? LichtKnoten(Lichtart art, int nummer, bool wandert = false, Vector3 wand = default)
    {
        LichterLaden();
        if (!_lichtNetze.TryGetValue(art, out var teil)) return null;
        var knoten = new MeshInstance3D { Name = art.ToString(), Mesh = teil.Netz, Transform = teil.Lage, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        if (wandert)
            for (var i = 0; i < teil.Netz.GetSurfaceCount(); i++)
                if (teil.Netz.SurfaceGetMaterial(i) is ShaderMaterial nachtlicht)
                    knoten.SetSurfaceOverrideMaterial(i, TaktStoff(nachtlicht, nummer));
        FlammeAnhaengen(knoten, art, nummer, wandert, wand);
        LichterStoffStellen();
        return knoten;
    }

    /// <summary>
    /// Hängt die echte Flamme einer Lichtart an den Knoten (im Raum des Teils aus <c>lichter.glb</c>); ohne eigenes Licht, das stellt der Pool.
    /// <paramref name="wand"/>: eine Wand daneben (<see cref="Feuer.Wand"/>, aus <see cref="WandFuerLicht"/>), an der der Rauch hochsteigt.
    /// </summary>
    private Feuer? FlammeAnhaengen(Node3D knoten, Lichtart art, int nummer, bool wandert = false, Vector3 wand = default)
    {
        if (FlammenFuss(art) is not { } f || OS.GetEnvironment("RG_OHNEFLAMMEN") != "") return null; // RG_OHNEFLAMMEN: nur für Messungen
        var flamme = Feuer.Neu(f.Vorgabe, false, (Streuung(nummer, 2071) & 0xFFFF) / 65535f, f.Groesse);
        flamme.Wand = wand;
        flamme.Aussen = true;
        if (wandert && art == Lichtart.Fackel) flamme.Art = Handfackel();
        flamme.Name = "Flamme";
        flamme.Position = f.Fuss;
        knoten.AddChild(flamme);
        return flamme;
    }

    /// <summary>Die Flamme, die <see cref="FlammeAnhaengen"/> an einen Lichtknoten gehängt hat (null beim Ewigen Licht).</summary>
    private static Feuer? FlammeVon(Node knoten) => knoten.GetNodeOrNull<Feuer>("Flamme");

    // ═════════════════════════════════════════════════════════════════════════
    //  Feste Lichter
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Eine Stelle, an der ein Licht brennt: der Knoten des Lichts, wo die Flamme sitzt (in seinem Raum) und welche Art es ist.</summary>
    private sealed class Lichtquelle
    {
        public required Node3D Knoten { get; init; }
        public required Vector3 Versatz { get; init; }
        public required Lichtart Art { get; init; }
        public float Phase { get; init; }
        /// <summary>Die echte Flamme dieses Lichts: Ihr Bild bestimmt, wie das echte Licht und der Lichtfleck flackern.</summary>
        public Feuer? Flamme { get; init; }
    }

    private readonly List<Lichtquelle> _lichtquellen = new();

    private void LichtquelleMerken(Node3D knoten, Lichtart art, Feuer? flamme = null) =>
        _lichtquellen.Add(new Lichtquelle { Knoten = knoten, Versatz = FlammenOrt(art), Art = art, Phase = _lichtquellen.Count * 1.7f, Flamme = flamme });

    /// <summary>
    /// Wie hell ein Licht gerade flackert (um 1): nach dem Bild seiner Flamme (<see cref="Feuer.Lichtwert"/>, dieselbe Rechnung wie das Licht in der
    /// Testszene), beim Ewigen Licht nach dem ruhigen Flackern der Lichter (<see cref="Feuer.Flackerwert"/>).
    /// </summary>
    private static float Flackern(Lichtquelle q)
    {
        var wert = q.Flamme is { } f && IsInstanceValid(f) ? f.Lichtwert() : Feuer.Flackerwert((float)Feuer.Zeit * 0.6f, (uint)(q.Phase * 997f) + 3u);
        return 1f + (wert - 0.5f) * 2.4f * LichtFlackernVon(q.Art);
    }

    /// <summary>Flammen der festen Lichter nur, solange die Lichter brennen (bei Tag steht der Feuerkorb kalt, die Laterne ist aus).</summary>
    private void FesteFlammenStellen()
    {
        var an = _lampenAn > Traglichtregel.TragenAb;
        if (an == _festeFlammenAn) return;
        _festeFlammenAn = an;
        _festeFlammen.RemoveAll(f => !IsInstanceValid(f));
        foreach (var f in _festeFlammen) f.Visible = an;
    }

    private void FesteFlammeMerken(Feuer? flamme)
    {
        if (flamme is null) return;
        flamme.Visible = _festeFlammenAn;
        _festeFlammen.Add(flamme);
    }

    /// <summary>
    /// Hängt die Lichter an die Anker eines eben eingesetzten Modells: <c>Anker_Feuer_&lt;n&gt;</c> einen Feuerkorb, <c>Anker_Laterne</c> eine
    /// Wandlaterne, <c>Anker_EwigesLicht</c> das Ewige Licht. Die Lichter sind Kinder der Anker und gehen mit dem Modell.
    /// </summary>
    private void NachtlichterAnbringen(Node3D modell)
    {
        List<(Mesh, Transform3D)>? netze = null;
        foreach (var anker in modell.FindChildren("Anker_*", nameof(Node3D), true, false).OfType<Node3D>())
        {
            var name = anker.Name.ToString();
            var art = name.StartsWith("Anker_Feuer_") ? Lichtart.Feuerkorb
                    : name == "Anker_Laterne" ? Lichtart.Wandlaterne
                    : name == "Anker_EwigesLicht" ? Lichtart.EwigesLicht
                    : (Lichtart?)null;
            if (art is not { } a) continue;
            // Rauch des Feuerkorbs: an einer Wand daneben hochsteigen lassen (nur beim Aufbau gerechnet)
            var wand = Vector3.Zero;
            if (a == Lichtart.Feuerkorb)
            {
                LichterLaden();
                if (_lichtNetze.TryGetValue(a, out var teil))
                    wand = WandFuerLicht(a, LageUnter(modell, anker) * teil.Lage, netze ??= WandNetze(modell));
            }
            if (LichtKnoten(a, _lichtquellen.Count, wand: wand) is not { } licht) continue; // flackert im Takt seiner Lage
            anker.AddChild(licht);
            var flamme = FlammeVon(licht);
            FesteFlammeMerken(flamme);
            LichtquelleMerken(licht, a, flamme);
        }
    }

    /// <summary>Viele Feuerkörbe in einem Zeichenaufruf je Material (die Torburgen einer Mauer); je Korb eine leere Marke für das echte Licht.</summary>
    /// <remarks><paramref name="waende"/>: je Korb die Wand daneben im Raum seiner Flamme (<see cref="WandFuerLicht"/>) oder Null.</remarks>
    private void FeuerkoerbeVielfach(IReadOnlyList<Transform3D> lagen, Node3D eltern, IReadOnlyList<Vector3>? waende = null)
    {
        LichterLaden();
        if (lagen.Count == 0 || !_lichtNetze.TryGetValue(Lichtart.Feuerkorb, out var teil)) return;
        var vielfach = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = teil.Netz, InstanceCount = lagen.Count };
        for (var i = 0; i < lagen.Count; i++) vielfach.SetInstanceTransform(i, lagen[i] * teil.Lage);
        eltern.AddChild(new MultiMeshInstance3D { Name = "Torfeuer", Multimesh = vielfach, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        for (var i = 0; i < lagen.Count; i++)
        {
            var marke = new Node3D { Name = "Feuerstelle", Transform = lagen[i] * teil.Lage };
            eltern.AddChild(marke);
            var flamme = FlammeAnhaengen(marke, Lichtart.Feuerkorb, _lichtquellen.Count, wand: waende is not null && i < waende.Count ? waende[i] : Vector3.Zero);
            FesteFlammeMerken(flamme);
            LichtquelleMerken(marke, Lichtart.Feuerkorb, flamme);
        }
        LichterStoffStellen();
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Licht in der Hand (Passanten und Nachtwächter)
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Eine Laterne oder Fackel in der rechten Hand einer Figur. Es gibt je Figur nur dieses eine Licht: <see cref="TraglichterStellen"/> hängt es in
    /// jedem Bild an die Hand der Fassung, die gerade zu sehen ist (Arbeitsmodell, Stadtkörper oder eine der gebackenen).
    /// </summary>
    private sealed class Traglicht
    {
        public required Node3D Halter { get; init; }
        public required Figur Figur { get; init; }
        /// <summary>Skelett des Arbeitsmodells und die Handmitte an seinem Unterarm.</summary>
        public required Skeleton3D Arbeit { get; init; }
        public required float HandAbstand { get; init; }
        public required bool Laterne { get; init; }
        public bool An { get; set; }
    }

    private readonly List<Traglicht> _traglichter = new();

    /// <summary>Handbahnen der gebackenen Arbeitsmodelle je Art und Zeile; sie entstehen mit den gebackenen Netzen (ProbeVatBackenArt).</summary>
    private readonly Dictionary<int, Handbahn[]> _arbeitsbahnen = new();

    /// <summary>Ungefähre Lage der rechten Hand im Raum des Modells (Meter, Mensch): Dort steht die Fackel neben einer gebackenen Arbeitsfigur.</summary>
    private static readonly Vector3 FernHand = new(-0.26f, 0.92f, 0.08f);

    /// <summary>
    /// Wo die Mitte der Hand im Knochenraum von <c>Unterarm_R</c> liegt (Meter vom Ellbogen, 0,72 · Unterarm + 0,06; siehe
    /// <c>docs/bereiche/darstellung.md</c>, „Nachtlichter: Modelle“). Orks und Oger nehmen das Maß des Menschen (Modell mit Größe).
    /// </summary>
    private static float HandAbstand(Volk volk) => volk switch
    {
        Volk.Zwerg => 0.276f, Volk.Elb => 0.3624f, Volk.Halbling => 0.2472f, _ => 0.3336f,
    };

    /// <summary>Gibt der Figur eine Laterne oder Fackel in die rechte Hand (zunächst aus). Null, wenn das Skelett fehlt.</summary>
    private Traglicht? TraglichtBauen(Figur figur, Volk volk, Lichtart art, int nummer)
    {
        var skelett = figur.Modell.FindChild("Skelett", true, false) as Skeleton3D
                      ?? figur.Modell.FindChildren("*", nameof(Skeleton3D), true, false).OfType<Skeleton3D>().FirstOrDefault(s => Handgriff.Knochen(s) is { Arm: >= 0, Finger: < 0 });
        if (skelett is null || Handgriff.Knochen(skelett).Arm < 0 || figur.Modell.GetParent() is not { } eltern || LichtKnoten(art, nummer, wandert: true) is not { } lampe) return null;
        var halter = new Node3D { Name = "Licht", Visible = false };
        eltern.AddChild(halter);
        halter.AddChild(lampe);
        _lichtquellen.Add(new Lichtquelle { Knoten = lampe, Versatz = FlammenOrt(art), Art = art, Phase = nummer * 0.37f, Flamme = FlammeVon(lampe) });
        var licht = new Traglicht { Halter = halter, Figur = figur, Arbeit = skelett, HandAbstand = HandAbstand(volk), Laterne = art == Lichtart.Handlaterne };
        _traglichter.Add(licht);
        return licht;
    }

    /// <summary>Löscht das Licht in der Hand oder zündet es an; an die Hand kommt es in <see cref="TraglichterStellen"/>.</summary>
    private static void TraglichtSchalten(Traglicht licht, bool an)
    {
        licht.An = an;
        licht.Figur.TraegtFackel = an && !licht.Laterne;
        if (!an) licht.Figur.Koerper?.Hand?.Stellen("Ruhe");
        if (!an && licht.Halter.Visible) licht.Halter.Visible = false;
    }

    /// <summary>
    /// Wer draußen im Dunkeln unterwegs ist, trägt ein Licht: etwa zwei von drei eine Handlaterne, jeder dritte eine Fackel (fest je Einwohner).
    /// Das Licht entsteht erst, wenn es gebraucht wird; bei Tag ist es aus.
    /// </summary>
    private void PassantLichtStellen(Passant p, Einwohner e)
    {
        // Hafenarbeit (Stadtansicht.Hafenarbeit.cs): Träger haben die Hände voll und tragen kein Licht, der Vorarbeiter immer eine Laterne
        var hafen = e.Ort == Stadtort.Hafen || p.Stand is { Ort.Ort: Stadtort.Hafen } ? HafenRolle(e) : 0;
        var soll = p.Figur is not null && Traglichtregel.Traegt(_lampenAn, p.Knoten.Visible, hafen);
        if (hafen == Traglichtregel.Vorarbeiter && p.Licht is { Laterne: false } fackel)
        {
            // Der Vorarbeiter bekommt statt seiner Fackel eine Laterne (er behält sie danach)
            fackel.Halter.QueueFree();
            _traglichter.Remove(fackel);
            p.Licht = null;
        }
        if (!soll && p.Licht is null) return;
        if (soll && p.Licht is null)
        {
            var art = Traglichtregel.Laterne(hafen, Streuung(e.Nummer, 313)) ? Lichtart.Handlaterne : Lichtart.Fackel;
            p.Licht = TraglichtBauen(p.Figur!, e.Volk, art, e.Nummer);
            if (p.Licht is null) return;
        }
        TraglichtSchalten(p.Licht!, soll);
    }

    /// <summary>
    /// Einmal je Bild, wenn alle Figuren stehen und feststeht, welche Fassung sie zeigen: jedes getragene Licht an die sichtbare Hand. Flamme,
    /// Lichtfleck und echtes Licht hängen am selben Knoten und wandern mit.
    /// </summary>
    private void TraglichterStellen()
    {
        _traglichter.RemoveAll(l => !IsInstanceValid(l.Halter) || !IsInstanceValid(l.Figur.Modell));
        foreach (var licht in _traglichter)
        {
            if (!licht.An) continue;
            var f = licht.Figur;
            var hand = LaternenhandVon(f);
            licht.Halter.GlobalTransform = TraglichtLage(licht, hand);
            if (!licht.Halter.Visible) licht.Halter.Visible = true;
        }
    }

    private static Laternenhand LaternenhandVon(Figur f) =>
        Traglichtregel.Hand(f.Modell.Visible, Stadtgewand(f), f.Koerper?.Modell.Visible == true, f.Fernleib?.Arbeit.Visible == false);

    private Transform3D TraglichtLage(Traglicht licht, Laternenhand hand)
    {
        var f = licht.Figur;
        var modell = f.Modell.GlobalTransform;
        if (!Traglichtregel.InDerHand(licht.Laterne, hand))
            return new Transform3D(modell.Basis.Orthonormalized(), modell * FernHand);
        if (hand == Laternenhand.Stadtkoerper) f.Koerper!.Hand?.Stellen(Fackelarm.Griffhaltung, seiten: "r"); // die Finger schließen sich um Bügel oder Stiel
        var (raum, griff) = hand switch
        {
            Laternenhand.Stadtkoerper => (f.Koerper!.Skelett.GlobalTransform, Handgriff.Jetzt(f.Koerper.Skelett, licht.HandAbstand)),
            Laternenhand.Fernfassung => (modell * new Transform3D(Basis.FromScale(Vector3.One * Koerperfaktor(f.ProbeArt)), Vector3.Zero), Ferngriff(f)),
            Laternenhand.ArbeitGebacken when _arbeitsbahnen.TryGetValue(f.ProbeArt, out var bahnen) => (licht.Arbeit.GlobalTransform, bahnen[GebackeneZeile(f)].Bei(f.Phase / f.Dauer)),
            _ => (licht.Arbeit.GlobalTransform, Handgriff.Jetzt(licht.Arbeit, licht.HandAbstand)),
        };
        if (Traglichtregel.InDerFaust(licht.Laterne, hand))
        {
            // Der Stiel folgt der Griffachse der Faust, auch während der Arm sich hebt (Fackelhaltung.cs)
            var stiel = modell.Basis.Orthonormalized().Inverse() * (raum.Basis * griff.Quer).Normalized();
            var haltung = modell.Basis * new Basis(new Quaternion(Vector3.Up, stiel));
            float dicke = Handmass(f.ProbeArt); // der Stiel füllt die Faust jedes Körpers
            return new Transform3D(haltung.ScaledLocal(new Vector3(dicke, 1, dicke)), raum * griff.Mitte + haltung.Y * Fackelhaltung.Tiefer);
        }
        // Die Laterne hängt in Richtung des Unterarms und schwingt mit ihm, in jeder Fassung gleich groß
        var arm = modell.Basis.Orthonormalized().Inverse() * (raum.Basis * griff.Arm).Normalized();
        var haengt = modell.Basis * new Basis(new Quaternion(Vector3.Up, -arm));
        if (griff.Quer != Vector3.Zero)
        {
            // Der Bügel liegt längs in der Faust: die Laterne um ihre Achse drehen, bis er der Griffachse folgt
            var quer = haengt.Orthonormalized().Inverse() * (raum.Basis * griff.Quer);
            haengt *= new Basis(Vector3.Up, Mathf.Atan2(-quer.Z, quer.X));
        }
        return new Transform3D(haengt, raum * griff.Ort);
    }

    private static Handgriff Ferngriff(Figur f)
    {
        var leib = f.Fernleib!;
        return leib.Satz.Hand.Bei(leib.Phase / leib.Dauer, leib.Ganganteil < 0 ? (f.KiKlip == "Gehen" ? 1 : 0) : leib.Ganganteil, Mathf.SmoothStep(0, 1, f.Fackelarm));
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Nachtwächter
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Ein Wachmann auf Streife: Figur und Laterne (die Runde wählt <see cref="StreifeWahl"/> je Schicht).</summary>
    private sealed class Wachgang
    {
        public required Node3D Knoten { get; init; }
        public required Figur? Figur { get; init; }
        public required Volk Volk { get; init; }
        public Traglicht? Licht { get; set; }
        public int Stempel { get; set; }
        public bool Sichtbar { get; set; }
        /// <summary>Die Runde, die er gerade geht, ihre Länge, sein Platz in der Reihe und der Wachwechsel (Stunde / 2): Daraus folgt sein Ort zu jeder Zeit (<see cref="StreifeOrtBei"/>, Stadtansicht.Ausweichen.cs).</summary>
        public Vector3[]? Runde { get; set; }
        public float Laenge { get; set; }
        public int Reihe { get; set; }
        public int Wechsel { get; set; }
    }

    private readonly Dictionary<(string Haus, int Nummer), Wachgang> _wachgaenge = new();
    private readonly List<(Betrieb Haus, Wachstand Stand, int Reihe)> _streifen = new();
    private Node3D? _wachEbene;
    private long _wachAbfrage = -1;
    private int _wachStempel;
    private long _wachLogMinute = -1;
    private int _wachLogTakt = -1;

    /// <summary>Gehtempo der Nachtwächter in Metern je echter Sekunde (bei Tempo 1): gemächlich, sie schauen sich um (<see cref="Gehtempo.Streife"/>).</summary>
    private const float WachTempo = Gehtempo.Streife;

    /// <summary>Abstand (Meter) zwischen zwei Wachleuten desselben Hauses, wenn eine Schicht aufbricht.</summary>
    private const float WachAbstand = 18f;

    /// <summary>Wie weit (Meter) ein Wachmann auf seiner Runde ist, <paramref name="vergangen"/> Spielminuten nach dem Wachwechsel (negativ: er ist noch nicht aufgebrochen).</summary>
    private static float StreifeMeter(double vergangen, int reihe, double sekundenJeMinute) =>
        (float)((vergangen + StreifenVersatz) * WachTempo * sekundenJeMinute) - reihe * WachAbstand;

    /// <summary>
    /// Jedes Bild: Die Wachleute auf Streife (Kern: <see cref="Wachwesen.AnwesenheitJetzt"/>, einmal je Spielminute abgefragt) gehen ihre Runde.
    /// Die Schicht wechselt alle zwei Stunden (gerade Stunde): Wer neu auf Streife ist, bricht am Wachhaus auf, der Platz in der Reihe
    /// verzögert ihn um <see cref="WachAbstand"/> Meter. Welche Runde er geht (Markt, Viertel, Mauer; bei verlegter Streife meist das Viertel des Hauptmanns),
    /// wählt <see cref="StreifeWahl"/> fest aus Wachwechsel und Nummer (Stadtansicht.Streife.cs). Wo er auf der Runde steht, folgt nur aus der Spielzeit – bei Pause, Sprung oder Laden
    /// stimmt es also immer. Die Wachleute, die der Kern daheim hat, sind nicht zu sehen (Innenansicht des Wachhauses).
    /// </summary>
    private void NachtwaechterAktualisieren(Stadtwirtschaft w, Spielzeit zeit, double bruchteil, double delta)
    {
        if (!w.Wache.IstAktiv || _simulation is null) return;
        if (zeit.VergangeneMinuten != _wachAbfrage)
        {
            _wachAbfrage = zeit.VergangeneMinuten;
            _wachStempel++;
            _streifen.Clear();
            foreach (var haus in w.Betriebe.Where(w.Wache.IstWachbetrieb))
            {
                var reihe = 0;
                var anwesend = w.Wache.AnwesenheitJetzt(haus);
                foreach (var stand in anwesend.Where(s => s.Ort == Wachort.Patrouille))
                    _streifen.Add((haus, stand, reihe++));
                // Nur Test (--streifentest, --streifenviertel): auch ohne Streife (z. B. nachts bei einem einzigen Wachmann) geht der erste Wachmann los, damit Bilder möglich sind
                StreifeProbeLesen();
                if (reihe == 0 && (_streifeProbeArt is not null || _streifeProbeViertel is not null) && anwesend.FirstOrDefault(s => s.Ort == Wachort.Daheim) is { } probe)
                    _streifen.Add((haus, probe, reihe++));
            }
        }
        if (StreifeLog && zeit.VergangeneMinuten / 20 != _wachLogMinute)
        {
            _wachLogMinute = zeit.VergangeneMinuten / 20;
            GD.Print($"[streife] {zeit.UhrzeitText}: {_streifen.Count} Wachleute auf Streife, Wachhäuser {w.Betriebe.Count(w.Wache.IstWachbetrieb)}");
        }
        var sekunden = _simulation.Takt.IstPausiert ? 0 : delta;
        var gezeigt = Fenster.PassantenMenge > 0 && _raum is null;
        var sekundenJeMinute = _simulation.Takt.RundenDauerSekunden / Spielzeit.MinutenProTag;
        var vergangen = zeit.UhrzeitInMinuten - zeit.UhrzeitInMinuten / 120 * 120 + bruchteil; // Minuten seit dem Wachwechsel
        var an = _lampenAn > Traglichtregel.TragenAb;

        if (gezeigt)
            foreach (var (haus, stand, reihe) in _streifen)
            {
                var schluessel = (haus.Name, stand.Arbeiter.Nummer);
                var wahl = StreifeWahl(w, haus, stand.Arbeiter.Nummer, zeit.UhrzeitInMinuten / 120);
                (Vector3[] Runde, float Laenge)? gefunden = null;
                var art = Streifenart.Markt;
                if (wahl is { } gewaehlt)
                {
                    art = gewaehlt.Art;
                    gefunden = StreifeRunde(w, haus, art, gewaehlt.Viertel, out var geplant);
                    if (gefunden is null && geplant && art != Streifenart.Markt) gefunden = StreifeRunde(w, haus, Streifenart.Markt, gewaehlt.Viertel, out _); // keine Runde dieser Art: dann über den Markt
                }
                if (gefunden is not { } runde)
                {
                    // noch nicht geplant (je Bild höchstens eine neue Runde) oder gar kein Weg: unsichtbar, aber nicht abgebaut
                    if (_wachgaenge.TryGetValue(schluessel, out var wartet)) { wartet.Stempel = _wachStempel; if (wartet.Sichtbar) wartet.Knoten.Visible = wartet.Sichtbar = false; }
                    continue;
                }
                if (!_wachgaenge.TryGetValue(schluessel, out var gang))
                    _wachgaenge[schluessel] = gang = WachgangBauen(haus, stand);
                gang.Stempel = _wachStempel;
                (gang.Runde, gang.Laenge, gang.Reihe, gang.Wechsel) = (runde.Runde, runde.Laenge, reihe, zeit.UhrzeitInMinuten / 120);
                var meter = StreifeMeter(vergangen, reihe, sekundenJeMinute);
                var steht = meter < 0 || runde.Laenge < 1;
                if (gang.Sichtbar == steht) gang.Knoten.Visible = gang.Sichtbar = !steht;
                if (steht) continue;
                var anteil = meter % runde.Laenge / runde.Laenge;
                var hier = Gassennetz.PunktAuf(runde.Runde, anteil);
                var weiter = Gassennetz.PunktAuf(runde.Runde, Mathf.Min(1, anteil + 0.5f / runde.Laenge));
                var richtung = weiter - hier;
                if (richtung.LengthSquared() > 1e-6f)
                {
                    richtung = richtung.Normalized();
                    gang.Knoten.Rotation = new Vector3(0, Mathf.Atan2(richtung.X, richtung.Z), 0);
                    hier += new Vector3(-richtung.Z, 0, richtung.X) * 0.7f; // Rechtsverkehr wie die Passanten
                }
                gang.Knoten.Position = anteil < 0.002f ? hier : AufFuss(hier);
                if (StreifeLog && (int)(Time.GetTicksMsec() / 4000) != _wachLogTakt) { _wachLogTakt = (int)(Time.GetTicksMsec() / 4000); GD.Print($"[streife] Wachmann {stand.Arbeiter.Nummer} ({art}) bei {hier.X:0}|{hier.Z:0}, Bild {StadtKamera.UnprojectPosition(gang.Knoten.Position + Vector3.Up).X:0}|{StadtKamera.UnprojectPosition(gang.Knoten.Position + Vector3.Up).Y:0}, {meter:0} von {runde.Laenge:0} m"); }
                if (gang.Figur is { } figur)
                {
                    BewegungSetzen(figur, "Gehen", WachTempo * (float)_simulation.Takt.Tempo / (GehenTempo * figur.Beinfaktor));
                    FigurImBildBewegen(figur, gang.Knoten.Position, sekunden);
                }
                if (an && gang.Licht is null && gang.Figur is { } f)
                    gang.Licht = TraglichtBauen(f, gang.Volk, Lichtart.Handlaterne, 5000 + stand.Arbeiter.Nummer);
                if (gang.Licht is { } licht) TraglichtSchalten(licht, an);
            }

        // Wachleute, die nicht mehr auf Streife sind (Schichtwechsel, Abriss, Stadt nicht gezeigt), werden freigegeben und bei Bedarf neu gebaut
        List<(string, int)>? frei = null;
        foreach (var (schluessel, gang) in _wachgaenge)
            if (gang.Stempel != _wachStempel || !gezeigt)
            {
                if (gang.Sichtbar) gang.Knoten.Visible = gang.Sichtbar = false;
                if (gang.Licht is { } licht) TraglichtSchalten(licht, false);
                (frei ??= new()).Add(schluessel);
            }
        if (frei is not null)
            foreach (var schluessel in frei)
            {
                if (_wachgaenge[schluessel].Figur is { } figur) _probeTrachten.Remove(figur);
                if (IsInstanceValid(_wachgaenge[schluessel].Knoten)) _wachgaenge[schluessel].Knoten.QueueFree();
                _wachgaenge.Remove(schluessel);
            }
    }

    private Wachgang WachgangBauen(Betrieb haus, Wachstand stand)
    {
        _wachEbene ??= new Node3D { Name = "Nachtwaechter" };
        if (_wachEbene.GetParent() is null) AddChild(_wachEbene);
        var nummer = 5000 + stand.Arbeiter.Nummer;
        var knoten = new Node3D { Name = $"Wache_{haus.Name}_{stand.Arbeiter.Nummer}", Visible = false };
        _wachEbene.AddChild(knoten);
        if (DiebLog && Wasserarten.Startoption("diebmarken") != "0") DiebMarke(knoten, new Color(0.9f, 0.2f, 1f), 0.24f); // nur mit --diebtest: großer violetter Punkt über dem Wachmann auf Streife (Bilder)
        var aussehen = WacheAussehen(nummer, Arbeiterbild.Von(stand.Arbeiter, _wirtschaft?.Personal), false);
        return new Wachgang
        {
            Knoten = knoten, Volk = aussehen.Volk, Figur = FigurEinsetzen(knoten, aussehen, nummer, aussen: true),
        };
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Echte Lichter nahe der Kamera
    // ═════════════════════════════════════════════════════════════════════════

    private sealed class PoolLicht
    {
        public required OmniLight3D Licht { get; init; }
        public Lichtquelle? Quelle { get; set; }
        public float Stand { get; set; }
        public float Ziel { get; set; }
    }

    private readonly List<PoolLicht> _lichtPool = new();
    private readonly List<(float Abstand, Lichtquelle Quelle)> _lichtKandidaten = new();
    private double _lichtUhr;
    private int _lichtBilder;

    /// <summary>Weiter herausgezoomt als so viel (Kamerahöhe in Metern) bringen echte Lichter nichts mehr – dann leuchten alle nur über die Emission.</summary>
    private const float LichtMaxZoom = 110f;

    /// <summary>Wie viele echte Lichter es gibt: nach der Schattenqualität Hoch 12, Mittel 6, Niedrig keines.</summary>
    private static int LichterMaximal() => Fenster.AktuelleSchattenqualitaet switch { Schattenqualitaet.Hoch => 12, Schattenqualitaet.Mittel => 6, _ => 0 };

    /// <summary>Der Punkt auf dem Boden, auf den die Kamera schaut.</summary>
    private Vector3 BlickpunktAmBoden()
    {
        var lage = _kamera.GlobalTransform;
        var strahl = -lage.Basis.Z;
        return strahl.Y > -0.01f ? lage.Origin : lage.Origin + strahl * (-lage.Origin.Y / strahl.Y);
    }

    /// <summary>
    /// Jedes Bild: Die nächsten brennenden Lichter vor der Kamera bekommen ein echtes Licht (ohne Schatten). Ein Licht blendet weich ein und aus,
    /// wenn es dazukommt oder wegfällt, und flackert leicht (±12 %); ein Licht, das noch ausblendet, behält seinen Platz, bis es erloschen ist.
    /// </summary>
    private void LichterPoolStellen(double delta)
    {
        var maximal = LichterMaximal();
        var aktiv = maximal > 0 && _lampenAn > 0.02f && _raum is null && _innen is null && _kamera.Size <= LichtMaxZoom;
        // Aufräumen immer, auch bei Tag und ohne Nachtlichter: Häuser melden ihre Lichter bei jedem Neubau an, die alten blieben sonst liegen
        if (++_lichtBilder % 120 == 0) _lichtquellen.RemoveAll(q => !IsInstanceValid(q.Knoten));
        if (!aktiv && _lichtPool.Count == 0) return;
        while (_lichtPool.Count < maximal && aktiv)
        {
            var licht = new OmniLight3D { Name = "Nachtlicht", Visible = false, ShadowEnabled = false, OmniAttenuation = 1.4f };
            AddChild(licht);
            _lichtPool.Add(new PoolLicht { Licht = licht });
        }

        _lichtKandidaten.Clear();
        if (aktiv)
        {
            var fokus = BlickpunktAmBoden();
            var reichweite = Mathf.Max(20f, _kamera.Size * 0.9f);
            foreach (var q in _lichtquellen)
            {
                if (!IsInstanceValid(q.Knoten) || !q.Knoten.IsVisibleInTree()) continue;
                var ort = q.Knoten.GlobalTransform * q.Versatz;
                var abstand = new Vector2(ort.X - fokus.X, ort.Z - fokus.Z).Length();
                if (abstand < reichweite) _lichtKandidaten.Add((abstand, q));
            }
            _lichtKandidaten.Sort((a, b) => a.Abstand.CompareTo(b.Abstand));
            if (_lichtKandidaten.Count > maximal) _lichtKandidaten.RemoveRange(maximal, _lichtKandidaten.Count - maximal);
        }

        foreach (var p in _lichtPool) p.Ziel = 0;
        foreach (var (_, q) in _lichtKandidaten)
            if (_lichtPool.FirstOrDefault(p => p.Quelle == q) is { } vorhanden) vorhanden.Ziel = 1;
        foreach (var (_, q) in _lichtKandidaten)
        {
            if (_lichtPool.Any(p => p.Quelle == q)) continue;
            if (_lichtPool.FirstOrDefault(p => p.Stand < 0.02f && p.Ziel == 0) is not { } frei) break;
            frei.Quelle = q;
            frei.Ziel = 1;
        }

        for (var i = 0; i < _lichtPool.Count; i++)
        {
            var p = _lichtPool[i];
            if (i >= maximal) p.Ziel = 0;
            p.Stand = Mathf.MoveToward(p.Stand, p.Ziel, (float)delta * 3f);
            if (p.Quelle is { } q && !IsInstanceValid(q.Knoten)) p.Quelle = null;
            if (p.Quelle is null || p.Stand < 0.01f)
            {
                if (p.Licht.Visible) p.Licht.Visible = false;
                if (p.Stand < 0.01f) p.Quelle = null;
                continue;
            }
            var (farbe, staerke, reichweite2) = PunktLicht(p.Quelle.Art);
            var tag = p.Quelle.Art == Lichtart.EwigesLicht ? Mathf.Max(_lampenAn, 0.22f) : _lampenAn;
            p.Licht.GlobalPosition = p.Quelle.Knoten.GlobalTransform * p.Quelle.Versatz;
            p.Licht.LightColor = farbe;
            p.Licht.LightEnergy = staerke * p.Stand * tag * Flackern(p.Quelle); // im Takt der Flamme (Bild des Flipbooks)
            p.Licht.OmniRange = reichweite2;
            if (!p.Licht.Visible) p.Licht.Visible = true;
        }
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Einstieg
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Jedes Bild aus <see cref="Aktualisieren"/>, nach dem Licht der Tageszeit: wie viele Lichter brennen, und die echten Lichter nahe der Kamera.</summary>
    private void NachtlichterAktualisieren(double delta)
    {
        _lampenAn = _daemmerung; // der gemeinsame Dämmerungswert aus Stadtansicht.Licht.cs: keine eigenen Zeiten
        Feuer.Umgebung = Mathf.Clamp(1f - _daemmerung, 0f, 1f); // der Rauch wird nachts dunkler (Feuer.cs)
        if (_lichterGeladen) LichterStoffStellen();
        FesteFlammenStellen();
        LichterPoolStellen(delta);
        if (_fleckBoden is null) FleckenEinrichten();
        LichtfleckenStellen(); // Stadtansicht.Lichtflecken.cs: jede Flamme leuchtet, auch ohne echtes Licht
    }
}
