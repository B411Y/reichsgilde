using Godot;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Zeit;

namespace Reichsgilde;

/// <summary>
/// Die Natur vor der Stadt – ein Teil der <c>partial class Stadtansicht</c>.
///
/// Wald und Streu kommen aus den Natur-Flächen der Karte (<see cref="NaturAusKarte"/>, verteilt vom Kern); jede Art ist ein Baustein des Katalogs, ein Knoten in einem
/// der Baukästen <c>natur_baeume</c>, <c>natur_buesche</c>, <c>natur_boden</c>, <c>natur_steine</c> und <c>natur_holz</c> (je Art und Variante ein
/// Knoten, der Fuß im Nullpunkt; Konventionen in <c>docs/bereiche/darstellung.md</c>). Alles steht fest aus dem Startwert der Fläche (gleich bei
/// jedem Start), jede Art ist ein <see cref="MultiMeshInstance3D"/>: Hunderte Teile kosten nur ein paar Zeichenaufrufe.
/// Dazu stellt <see cref="JahreszeitSetzen"/> die Jahreszeit ein: Das Laub aller Modelle färbt sich um (Material „Laub“, „Laub hell“, „Laub dunkel“),
/// im Winter zeigen Bäume und Büsche ihre kahlen „…_Winter“-Fassungen bzw. „Winteraeste_…“ statt der Laubkrone.
/// </summary>
public partial class Stadtansicht
{
    // ═════════════════════════════════════════════════════════════════════════
    //  Sammeln und aufbauen
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Die Netze der Baukästen, je Datei und Knoten einmal geholt.</summary>
    private readonly Dictionary<(string Datei, string Knoten), Mesh?> _naturNetze = new();

    /// <summary>Wo welche Art steht: Lage (Ort, Drehung, Größe) aller Kopien, bis <see cref="NaturAufbauen"/> sie in je ein MultiMesh packt.</summary>
    private readonly Dictionary<(string Datei, string Knoten), List<Transform3D>> _naturLagen = new();

    /// <summary>Die MultiMeshes der Arten mit kahler Fassung: das Netz im Sommer und das im Winter (<see cref="JahreszeitSetzen"/> tauscht).</summary>
    private readonly List<(MultiMesh Vielfach, Mesh Sommer, Mesh Winter)> _naturWinter = new();

    /// <summary>Baukästen mit Bäumen (Halbierung der Natur-Dichte, kahle Winterfassung „<Name>_Winter“): die eigenen und die aus dem Kit (Asset-Kits).</summary>
    internal static bool IstBaumDatei(string datei) => datei is "natur/natur_baeume" or "natur/natur_kit_baeume" || IstOriginalBaum(datei);

    /// <summary>Baukästen mit Bodenpflanzen: werfen keinen Schatten.</summary>
    internal static bool IstBodenDatei(string datei) => datei is "natur/natur_boden" or "natur/natur_kit_boden";

    private Mesh? NaturNetz(string datei, string knoten, bool pflicht = true)
    {
        if (_naturNetze.TryGetValue((datei, knoten), out var netz)) return netz;
        if (Modell(datei)?.Instantiate<Node3D>() is { } kasten)
        {
            netz = (kasten.FindChild(knoten, true, false) as MeshInstance3D)?.Mesh;
            kasten.Free();
            if (netz is null) { if (pflicht) GD.PushError($"Modell unvollständig: res://assets/modelle/{datei}.glb hat keinen Knoten „{knoten}“."); }
            else
            {
                LaubMelden(netz);
                if (datei == "natur/natur_buesche" || (IstBodenDatei(datei) && knoten.StartsWith("Gras", StringComparison.Ordinal)))
                    _oberflaeche?.PflanzenNetzVormerken(netz);
                else if (IstBodenDatei(datei) && knoten.StartsWith("KitGras", StringComparison.Ordinal))
                    _oberflaeche?.PflanzenNetzVormerken(netz, kopie => BaumWindStoffe(kopie, halme: true));
                else if (IstOriginalBaum(datei)) BaumNetzFassen(netz, knoten); // Originalbäume: Wind und Jahreszeit im Shader (Stadtansicht.Baeume.cs)
                else if (IstBaumDatei(datei) && datei.Contains("kit")) BaumWindStoffe(netz); // die Kit-Bäume wiegen sich im Wind (baum_wind.gdshader)
            }
        }
        return _naturNetze[(datei, knoten)] = netz;
    }

    /// <summary>Merkt eine Kopie der Art vor: Drehung um die Hochachse und Größe (ein Faktor für alle Richtungen).</summary>
    private void NaturSetzen(string datei, string knoten, Vector3 ort, float drehung, float groesse)
    {
        if (!_naturLagen.TryGetValue((datei, knoten), out var lagen)) _naturLagen[(datei, knoten)] = lagen = new();
        lagen.Add(new Transform3D(new Basis(Vector3.Up, drehung).Scaled(Vector3.One * groesse), ort));
    }

    /// <summary>
    /// Packt alles Vorgemerkte in je ein MultiMesh je Art. Bodenpflanzen werfen keinen Schatten (zu klein, die Karte der Sonne wäre vergeudet).
    /// </summary>
    /// <summary>Kantenlänge der Zellen (Meter), in die die Natur je Art geteilt wird (siehe <see cref="NaturAufbauen"/>).</summary>
    private const float NaturZelle = 48f;

    private void NaturAufbauen()
    {
        var natur = new Node3D { Name = "Natur" };
        AddChild(natur);
        _egoNaturTeile.Clear();
        foreach (var ((datei, knoten), lagen) in _naturLagen)
        {
            if (NaturNetz(datei, knoten) is not { } netz) continue;
            // Gemischt (immer gleich): Die Einstellung „Natur-Dichte“ zeigt nur die ersten Kopien (Stadtansicht.Grafik.cs), und die sollen
            // über alle Flächen verteilt sein, nicht die erste Fläche ganz und die letzte gar nicht.
            var mischer = new Random(lagen.Count * 7919 + knoten.Length);
            for (var i = lagen.Count - 1; i > 0; i--)
            {
                var j = mischer.Next(i + 1);
                (lagen[i], lagen[j]) = (lagen[j], lagen[i]);
            }
            // Bäume: je Art und Zelle von NaturZelle Metern ein MultiMesh: Godot lässt ein MultiMesh als Ganzes weg, wenn seine Zelle nicht im Bild (oder im Schattenbereich)
            // liegt. Ein einziges für die ganze Karte zeichnete mit jedem Bild alle Bäume – bei den Kit-Bäumen (500–1000 Dreiecke) viele tausend.
            var zellGroesse = IstBaumDatei(datei) ? NaturZelle : 1e6f; // nur Bäume (teure Netze); kleine Teile bleiben ein MultiMesh
            var zellen = new Dictionary<(int, int), List<Transform3D>>();
            foreach (var lage in lagen)
            {
                var zelle = (Mathf.FloorToInt(lage.Origin.X / zellGroesse), Mathf.FloorToInt(lage.Origin.Z / zellGroesse));
                if (!zellen.TryGetValue(zelle, out var liste)) zellen[zelle] = liste = new();
                liste.Add(lage);
            }
            // Auch Karten ohne Felspinsel (z. B. Köln) streuen Felsbrocken und Findlinge.
            var streufels = datei == "natur/natur_kit_steine" && knoten.StartsWith("KitFels", StringComparison.Ordinal)
                ? StreufelsStoff(netz) : null;
            foreach (var ((zx, zz), liste) in zellen.OrderBy(z => z.Key.Item1).ThenBy(z => z.Key.Item2))
            {
                if (IstOriginalBaum(datei)) // nah und fern, nach Zoom umgeschaltet (Stadtansicht.Baeume.cs)
                {
                    var nahTeil = BaumStufenBauen(natur, datei, knoten, $"{knoten}_{zx}_{zz}", liste, false);
                    if (nahTeil is not null && EgoNaturArt(datei) != EgoFormArt.Keine) _egoNaturTeile.Add((nahTeil, datei));
                    continue;
                }
                var vielfach = new MultiMesh
                {
                    TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = netz,
                    UseCustomData = streufels is not null, InstanceCount = liste.Count,
                };
                for (var i = 0; i < liste.Count; i++)
                {
                    vielfach.SetInstanceTransform(i, liste[i]);
                    if (streufels is null) continue;
                    var ort = liste[i].Origin;
                    var n = BodenNormale(ort.X, ort.Z);
                    var schicht = BodenRaster?.Textur(ort.X, ort.Z) ?? Bodentextur.Wiese;
                    vielfach.SetInstanceCustomData(i, new Color(n.X, n.Y, n.Z, (int)schicht));
                }
                // Bäume und Büsche haben eine kahle Fassung „<Name>_Winter“ (Tanne, Ginster und Wacholder nicht): im Winter tauscht JahreszeitSetzen das Netz
                if ((IstBaumDatei(datei) || datei is "natur/natur_buesche") && NaturNetz(datei, knoten + "_Winter", pflicht: false) is { } winter)
                {
                    _naturWinter.Add((vielfach, netz, winter));
                    if (_jahreszeit == Jahreszeit.Winter) vielfach.Mesh = winter;
                }
                var teil = new MultiMeshInstance3D
                {
                    Name = $"{knoten}_{zx}_{zz}", MaterialOverride = StreufelsShaderAn ? streufels : null,
                    Multimesh = vielfach,
                    CastShadow = IstBodenDatei(datei) ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On,
                };
                if (streufels is not null) _streufelsen.Add((teil, streufels));
                natur.AddChild(teil);
                if (EgoNaturArt(datei) != EgoFormArt.Keine) _egoNaturTeile.Add((teil, datei)); // für die Kollision der Ego-Perspektive (Stadtansicht.EgoHindernisse.cs)
                NaturDetailMelden(teil, datei); // Natur-Dichte und Sichtweite der Feinheiten (Stadtansicht.Grafik.cs)
            }
        }
        _naturLagen.Clear();
        foreach (var haus in _neubauHaeuser.Values.ToList()) NeubauFlaecheRaeumen(haus); // Häuser, die schon vor der Natur standen (Stadtansicht.Neubau.cs)
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Bäume aus Markern der Modelle
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Die Bäume, die Modelle über Marker bekommen haben (Holzschlag, Wald der Einwohner, Klosterhof): Knoten, Netz im Sommer und kahles Netz im Winter.</summary>
    private readonly List<(MultiMeshInstance3D Knoten, Mesh Sommer, Mesh? Winter)> _markerBaeume = new();

    /// <summary>
    /// Setzt die Kit-Bäume (<c>natur_kit_baeume</c>) an die Marker eines Modells. Ein Marker ist ein leerer Knoten „&lt;Präfix&gt;&lt;Knoten&gt;_&lt;Nr&gt;“, z. B.
    /// „Baum_Kiefer3_02“: Ort, Drehung und Größe stehen im Knoten, Art und Variante im Namen (Konvention in <c>tools/modelle/landbau.py</c>, <c>baum_marker</c>).
    /// Je Art ein MultiMesh als Kind von <paramref name="ziel"/> (es geht mit dem Modell und folgt dessen Sichtbarkeit); Laubbäume wechseln im Winter zur kahlen Fassung.
    /// Die Marker liegen im Koordinatensystem von <paramref name="quelle"/>, <paramref name="ziel"/> ist dort der Ursprung.
    /// </summary>
    private void BaumMarkerEinsetzen(Node3D quelle, Node3D ziel, string praefix = "Baum_")
    {
        var arten = new SortedDictionary<string, List<Transform3D>>(StringComparer.Ordinal);
        foreach (var marker in quelle.FindChildren(praefix + "*", nameof(Node3D), true, false).OfType<Node3D>())
        {
            if (marker is MeshInstance3D) continue;
            var art = marker.Name.ToString()[praefix.Length..].Split('_')[0];
            if (!arten.TryGetValue(art, out var lagen)) arten[art] = lagen = new();
            lagen.Add(LageUnter(quelle, marker));
        }
        foreach (var (art, lagen) in arten)
        {
            if (OriginalKnoten(art) is { } neu) // Kiefer und Laubbaum des Kits sind jetzt die Originalbäume (Stadtansicht.Baeume.cs)
            {
                BaumStufenBauen(ziel, Baumjahr.Modell, neu, "Baeume_" + art, lagen, true);
                continue;
            }
            if (NaturNetz("natur/natur_kit_baeume", art) is not { } netz) continue;
            var winterNetz = NaturNetz("natur/natur_kit_baeume", art + "_Winter", pflicht: false);
            var vielfach = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = netz, InstanceCount = lagen.Count };
            for (var i = 0; i < lagen.Count; i++) vielfach.SetInstanceTransform(i, lagen[i]);
            if (winterNetz is not null && _jahreszeit == Jahreszeit.Winter) vielfach.Mesh = winterNetz;
            var teil = new MultiMeshInstance3D { Name = "Baeume_" + art, Multimesh = vielfach };
            ziel.AddChild(teil);
            if (_markerBaeume.Count > 64) _markerBaeume.RemoveAll(b => !IsInstanceValid(b.Knoten)); // abgerissene Modelle nehmen ihre Bäume mit
            _markerBaeume.Add((teil, netz, winterNetz));
        }
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Natur aus der Karte
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Die Natur der Karte (<c>natur</c>): Wo welche Pflanze steht, rechnet der Kern (<see cref="NaturVerteilung.Alle"/>) – dieselbe Rechnung
    /// zeigt die Kartenwerkstatt. Jede Fläche bekommt so viele Streupunkte, wie ihre Dichte sagt, gleich verteilt aus ihrem Startwert; an jedem
    /// Punkt eine Gruppe nach Gewicht, ihre Teile in einer Scheibe mit dem Radius der Gruppe. Auf Wegen, Gebäuden, Bauzonen, in Aussparungen und
    /// in der Stadt wächst nichts (<see cref="Naturfreiraum"/>); dazu die einzeln gesetzten Pflanzen. Hier wird nur noch gezeichnet.
    /// </summary>
    private void NaturAusKarte(Stadtkarte karte)
    {
        foreach (var lage in NaturVerteilung.Alle(karte, Modellmass)) NaturSetzen(lage);
        BodendekoAusKarte(karte); // die Deko der Bodentexturen (Stadtansicht.Boden.cs)
        NaturAufbauen();
    }

    /// <summary>Merkt eine Pflanze des Kerns vor: Modell und Knoten der Art mit der Variante („Tanne2“), Drehung in Grad, Größe.</summary>
    private void NaturSetzen(Pflanzenlage lage)
    {
        if (lage.Art is not { Modell: { } datei, Knoten: { } knoten }) return;
        var name = knoten + lage.Variante;
        var ort = new Vector3((float)lage.X, PflanzenHoehe((float)lage.X, (float)lage.Z), (float)lage.Z);
        if (BaumAlt && IstOriginalBaum(datei)) (datei, name) = AltBaum(name); // nur Vergleiche (Stadtansicht.Baeume.cs)
        NaturSetzen(datei, name, ort, Mathf.DegToRad((float)lage.Drehung), (float)lage.Massstab);
    }

    /// <summary>
    /// Die halben Maße eines Modells um seinen Ursprung (ohne Maßstab) – für den Kern, der die Modelle nicht kennt: Umlandbetriebe und
    /// -stellen sind größer als ihre Fläche im Katalog (Gelände, Zaun, Beete), und um das ganze Modell bleibt die Natur frei.
    /// </summary>
    private (double X, double Z)? Modellmass(Baustein b)
    {
        if (b.Modell is not { } datei) return null;
        var masse = UmlandAnkerImModell(datei).Masse;
        var (hx, hz) = (Mathf.Max(-masse.Position.X, masse.End.X), Mathf.Max(-masse.Position.Z, masse.End.Z));
        // die Modelle haben keine Bodenplatte mehr: Der gestempelte Hof gehört trotzdem dazu (Stadtansicht.Bodenstempel.cs)
        var (sx, sz) = StempelAusdehnung(b);
        return (Mathf.Max(hx, sx), Mathf.Max(hz, sz));
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Jahreszeit
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Das Laub aller geladenen Modelle: das Material und seine Sommerfarbe (so wie das Modell es mitbringt).</summary>
    private readonly Dictionary<BaseMaterial3D, Color> _laubStoffe = new();
    private Jahreszeit _jahreszeit = Jahreszeit.Sommer;

    /// <summary>Herbstfarben des Laubs (sRGB): „Laub hell“ gelb, „Laub“ orange, „Laub dunkel“ braun.</summary>
    private static readonly Dictionary<string, Color> Herbstlaub = new()
    {
        ["Laub hell"] = new Color(0.86f, 0.70f, 0.22f),
        ["Laub"] = new Color(0.78f, 0.40f, 0.12f),
        ["Laub dunkel"] = new Color(0.50f, 0.28f, 0.13f),
    };

    /// <summary>
    /// Winterfarben (sRGB) für das Laub, das im Winter noch dran ist, wenn die Kronen kahl sind – Buchshecken, Beete, Weide, Grasbüschel und Marktware:
    /// verdorrt und matt (Stroh, Lehm, Moor) statt herbstlich bunt.
    /// </summary>
    private static readonly Dictionary<string, Color> Winterlaub = new()
    {
        ["Laub hell"] = new Color(0.60f, 0.54f, 0.36f),
        ["Laub"] = new Color(0.40f, 0.34f, 0.23f),
        ["Laub dunkel"] = new Color(0.29f, 0.25f, 0.19f),
    };

    /// <summary>Frisches Grün des Frühlings (sRGB): Das Laub des Sommers geht ein gutes Drittel dorthin – heller und gelblicher (PR #195).</summary>
    private static readonly Color FruehlingsGruen = new(0.5f, 0.68f, 0.26f);

    /// <summary>Merkt ein Laubmaterial vor und färbt es sofort nach der gerade geltenden Jahreszeit. Andere Materialien bleiben unberührt.</summary>
    private void LaubMelden(BaseMaterial3D stoff)
    {
        if (!Herbstlaub.ContainsKey(stoff.ResourceName) || _laubStoffe.ContainsKey(stoff)) return;
        // Die Materialien kommen aus zwischengespeicherten Modellen und überleben den Szenenwechsel: die Farbe kann noch die einer
        // früheren Partie sein. Darum steht die Sommerfarbe am Material selbst.
        var sommer = stoff.HasMeta(MetaSommerfarbe) ? stoff.GetMeta(MetaSommerfarbe).AsColor() : stoff.AlbedoColor;
        stoff.SetMeta(MetaSommerfarbe, sommer);
        _laubStoffe[stoff] = sommer;
        LaubFaerben(stoff, sommer);
    }

    private const string MetaSommerfarbe = "laub_sommerfarbe";
    private const string MetaWindQuelle = "wind_quelle";

    /// <summary>
    /// Wie <see cref="LaubMelden(BaseMaterial3D)"/> für alle Flächen eines Netzes. Trägt das (zwischengespeicherte) Netz schon Wind- oder
    /// Baumfassungen aus einer früheren Partie, werden diese wieder angemeldet, sonst blieben sie in deren Jahreszeit.
    /// </summary>
    private void LaubMelden(Mesh netz)
    {
        for (var i = 0; i < netz.GetSurfaceCount(); i++)
            switch (netz.SurfaceGetMaterial(i))
            {
                case BaseMaterial3D stoff: LaubMelden(stoff); break;
                case ShaderMaterial fassung when fassung.HasMeta(MetaWindQuelle):
                    if (fassung.GetMeta(MetaWindQuelle).As<BaseMaterial3D>() is not { } quelle) break;
                    LaubMelden(quelle);
                    WindFassungMerken(quelle, fassung);
                    break;
                case ShaderMaterial baum: BaumFassungMelden(netz, i, baum); break;
            }
    }

    private void WindFassungMerken(BaseMaterial3D quelle, ShaderMaterial fassung)
    {
        if (!_baumWindStoffe.TryGetValue(quelle, out var liste)) _baumWindStoffe[quelle] = liste = new();
        if (liste.Contains(fassung)) return;
        liste.Add(fassung);
        fassung.SetShaderParameter("farbe", quelle.AlbedoColor);
    }

    private void LaubFaerben(BaseMaterial3D stoff, Color sommer)
    {
        stoff.AlbedoColor = _jahreszeit switch
        {
            Jahreszeit.Fruehling => sommer.Lerp(FruehlingsGruen, 0.35f),
            Jahreszeit.Herbst => Herbstlaub[stoff.ResourceName],
            Jahreszeit.Winter => Winterlaub[stoff.ResourceName],
            _ => sommer,
        };
        // die Windfassungen dieses Laubs (Kit-Bäume) mitfärben
        if (_baumWindStoffe.TryGetValue(stoff, out var fassungen))
            foreach (var f in fassungen) f.SetShaderParameter("farbe", stoff.AlbedoColor);
    }

    /// <summary>Die Windfassungen (<c>baum_wind.gdshader</c>) je Ausgangsmaterial des Kit-Laubs: <see cref="LaubFaerben"/> färbt sie mit der Jahreszeit um.</summary>
    private readonly Dictionary<BaseMaterial3D, List<ShaderMaterial>> _baumWindStoffe = new();

    /// <summary>
    /// Tauscht die Materialien eines Kit-Baum-Netzes gegen Windfassungen (<c>baum_wind.gdshader</c>): dieselbe Textur, Farbe und Rauheit, dazu Stamm steif,
    /// Krone schwankt, Blätter und Nadeln flattern (Stärke aus <c>wetter_wind</c>, je Baum eigene Phase aus dem Ort). Nur je Netz einmal (das Netz ist zwischengespeichert).
    /// Die Höhe des Baums im Modell steuert, wie viel von der Krone schwankt.
    /// </summary>
    private void BaumWindStoffe(Mesh netz, bool halme = false)
    {
        var shader = GD.Load<Shader>("res://assets/shader/baum_wind.gdshader");
        var hoehe = Mathf.Max(netz.GetAabb().End.Y, halme ? 0.1f : 1f);
        for (var i = 0; i < netz.GetSurfaceCount(); i++)
        {
            if (netz.SurfaceGetMaterial(i) is not BaseMaterial3D quelle) continue;
            var m = new ShaderMaterial { Shader = shader, ResourceName = quelle.ResourceName };
            m.SetShaderParameter("farbe", quelle.AlbedoColor);
            if (quelle.AlbedoTexture is { } tex) m.SetShaderParameter("albedo_tex", tex);
            m.SetShaderParameter("normale", quelle.NormalEnabled && quelle.NormalTexture is not null);
            if (quelle.NormalTexture is { } nt) m.SetShaderParameter("normal_tex", nt);
            m.SetShaderParameter("normal_staerke", quelle.NormalScale);
            m.SetShaderParameter("rauheit", quelle.Roughness);
            m.SetShaderParameter("maske", quelle.Transparency == BaseMaterial3D.TransparencyEnum.AlphaScissor);
            m.SetShaderParameter("schwelle", quelle.AlphaScissorThreshold);
            m.SetShaderParameter("eckenfarbe", quelle.VertexColorUseAsAlbedo);
            m.SetShaderParameter("eckenfarbe_srgb", quelle.VertexColorIsSrgb);
            m.SetShaderParameter("hoehe", hoehe);
            if (halme) m.SetShaderParameter("halme", true);
            m.SetShaderParameter("flattern", quelle.Transparency == BaseMaterial3D.TransparencyEnum.AlphaScissor ? 1f : 0f); // Blätter und Nadeln
            netz.SurfaceSetMaterial(i, m);
            m.SetMeta(MetaWindQuelle, quelle);
            WindFassungMerken(quelle, m);
        }
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Kronen im Winter
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Die Laubkronen („Laubkrone_*“) und kahlen Äste („Winteraeste_*“) der eingesetzten Modelle: Beide sind Kinder des Knotens, in dem der Baum steht
    /// (Stufe, Haus, Wald), und folgen so dessen Sichtbarkeit. Im Winter zeigt das Spiel die Äste statt der Krone.
    /// </summary>
    private readonly List<(MeshInstance3D Knoten, bool Aeste)> _kronen = new();
    private int _kronenSchwelle = 64;

    /// <summary>
    /// Meldet alle Kronen und Winteräste unterhalb von <paramref name="wurzel"/> an und stellt sie auf die gerade geltende Jahreszeit ein – auch Modelle,
    /// die erst später gebaut werden, haben so sofort den richtigen Stand. Die Laubmaterialien der Kronen melden sich dabei mit.
    /// </summary>
    private void KronenMelden(Node wurzel)
    {
        var winter = _jahreszeit == Jahreszeit.Winter;
        foreach (var teil in wurzel.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
        {
            var name = teil.Name.ToString();
            var aeste = name.StartsWith("Winteraeste_");
            if (!aeste && !name.StartsWith("Laubkrone_")) continue;
            if (_kronen.Count >= _kronenSchwelle) // abgerissene und ersetzte Häuser nehmen ihre Kronen mit
            {
                _kronen.RemoveAll(k => !IsInstanceValid(k.Knoten));
                _kronenSchwelle = Math.Max(64, _kronen.Count * 2);
            }
            _kronen.Add((teil, aeste));
            teil.Visible = aeste == winter;
            if (teil.Mesh is { } netz) LaubMelden(netz);
        }
    }

    /// <summary>
    /// Stellt die Jahreszeit ein (jedes Bild gefragt, angefasst wird nur beim Wechsel). Der Sommer zeigt das Laub, wie die Modelle es
    /// mitbringen, der Frühling heller und frischer, der Herbst gelb, orange und braun. Im Winter zeigen Bäume und Büsche der Natur ihre kahlen Fassungen („…_Winter“), in den Modellen
    /// wechseln „Laubkrone_*“ zu „Winteraeste_*“, und das übrige Laub (Hecken, Beete, Weide) verdorrt zu Stroh und Braun.
    /// </summary>
    private void JahreszeitSetzen(Jahreszeit jahreszeit)
    {
        if (jahreszeit == _jahreszeit) return;
        _jahreszeit = jahreszeit;
        foreach (var (stoff, sommer) in _laubStoffe) LaubFaerben(stoff, sommer);
        BaumJahrSetzen(jahreszeit); // Originalbäume (Stadtansicht.Baeume.cs)

        var winter = jahreszeit == Jahreszeit.Winter;
        foreach (var (vielfach, sommerNetz, winterNetz) in _naturWinter) vielfach.Mesh = OberflaecheNetz(winter ? winterNetz : sommerNetz); // mit Struktur (Oberflächendetails)
        EckPflasterJahreszeit(winter); // Pflaster-Decal der L-Eckhäuser (Stadtansicht.Fuellhaeuser.cs)
        FuellungJahreszeit(); // Restflächen (Stadtansicht.Restflaechen.cs)
        _ziehbrunnenStoff?.SetShaderParameter("winter", _jahreszeit == Jahreszeit.Winter);
        _kronen.RemoveAll(k => !IsInstanceValid(k.Knoten));
        foreach (var (knoten, aeste) in _kronen) knoten.Visible = aeste == winter;
        _markerBaeume.RemoveAll(b => !IsInstanceValid(b.Knoten));
        foreach (var (knoten, sommerNetz, winterNetz) in _markerBaeume)
            knoten.Multimesh.Mesh = OberflaecheNetz(winter && winterNetz is not null ? winterNetz : sommerNetz);
    }
}
