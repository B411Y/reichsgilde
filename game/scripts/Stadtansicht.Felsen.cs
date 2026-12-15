using Godot;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;

namespace Reichsgilde;

/// <summary>
/// Die Felsstücke der Karte in der 3D-Welt (Felspinsel F5) – ein Teil der <c>partial class Stadtansicht</c>, im Spiel und in der Kartenwerkstatt gleich.
/// Lage, Form, Gestein, Größe, Drehung, Neigung, Kippen und Einsinken kommen aus dem Kern (<see cref="Stadtkarte.Felsen"/> bzw. dem Entwurf); hier
/// wird nur gezeichnet:
/// <list type="bullet">
/// <item><b>Zellen</b> zu <see cref="FelsZelle"/> Metern: Je Zelle, Form und Gesteinsart ein <see cref="MultiMeshInstance3D"/> – 300 Stücke kosten so nur
/// ein paar Zeichenaufrufe, und was nicht im Bild liegt, schneidet Godot zellenweise weg. In der Werkstatt baut eine Änderung nur ihre Zelle neu.</item>
/// <item><b>Feinheit</b>: Die Netze <c>&lt;Form&gt;_0/1/2</c> aus <c>natur/natur_felsen.glb</c> (F1) wechseln mit dem Zoom der Spielkamera bzw. mit dem
/// Abstand der freien Kamera zur Zelle (<see cref="FelsStufe"/>, mit Spielraum gegen Flackern). <b>Schatten</b> wirft nur die feine Stufe
/// (F8), also nur nah; weit herausgezoomt sind die Felsen klein und ohne.</item>
/// <item><b>Material</b>: das Fels-Material aus F2 (<see cref="Gesteinsarten"/>) mit den gebackenen Atlanten und Vertexfarben der F1-Formen, alternativ mit gemalter GLB-Albedo auf UV0. Ein Stoff je Art und Atlas oder Bild.
/// Die Gesteinsstruktur ist nur auf Boden „Hoch“ dreiseitig, die Auflage aus Moos und Schnee ab Mittel.
/// Die Einsinktiefe und die Höhe des Stücks in Metern gehen als Instanzdaten (x, y) an den Shader: Er zeichnet dort, wo das Stück aus dem Boden kommt,
/// einen Moossaum und den Übergang zur Bodenfarbe (R1; die Höhe über dem Gelände liest er aus dem Höhenbild, Stadtansicht.Felsgelaende.cs).</item>
/// <item><b>Werkstatt</b>: einzelne Stücke wählen (Strahl gegen den Kasten des Netzes, sonst die Grundfläche unter der Maus), ziehen, mit dem Gizmo (Felsgizmo.cs) drehen und
/// mit Entf löschen – der Kern rechnet (<see cref="Kartenentwurf.FelsVerschieben"/>, <see cref="Kartenentwurf.FelsDrehen"/>); beim Ziehen wandert nur
/// die eine Instanz mit, bis Loslassen den Befehl gibt.</item>
/// </list>
/// </summary>
public partial class Stadtansicht
{
    private static readonly bool LithiFelsen = Wasserarten.Startoption("felsen") != "alt";

    /// <summary>Ein Felsstück, wie es gezeichnet wird (aus der Karte oder dem Entwurf), mit der Gesteinsart, die gilt.</summary>
    private readonly record struct Felsbild(string Form, string Gestein, double X, double Z, double Drehung, double Massstab, double Neigung,
        double Einsinken, double KippenX, double KippenZ, double AchseX = 1, double AchseY = 1, double AchseZ = 1, double Versatz = 0, int Stempelteil = 0);

    /// <summary>Das Modell einer Form: die F1-Formen aus <c>natur_felsen</c>, die des Felswand-Satzes aus <c>natur_felswand</c>.</summary>
    private static string FelsModellVon(string form) => Felsformen.Finde(form)?.Modell ?? Felsformen.ModellF1;

    /// <summary>Die Datei zum Modell: beim Felswand-Satz mit der Endung der Vergleichsfassung (<see cref="Gesteinsarten.WandFassung"/>, sonst leer).</summary>
    private static string FelsDatei(string modell) => modell == Felsformen.ModellWand ? modell + Gesteinsarten.WandFassung : modell;

    /// <summary>Kantenlänge der Zellen (Meter): klein genug zum Wegschneiden, groß genug für wenige Zeichenaufrufe.</summary>
    private const float FelsZelle = 64f;

    /// <summary>Feinheit nach Zoom (Meter, die das Bild hoch zeigt): bis hier fein (Stufe 0), bis hier mittel (1), darüber grob (2).</summary>
    private const float FelsFeinBis = 45f, FelsMittelBis = 100f;

    /// <summary>Spielraum gegen Flackern beim Wechsel der Feinheit (Anteil der Grenze).</summary>
    private const float FelsSpielraum = 0.08f;

    /// <summary>Schatten werfen nur die Stufen bis hier (0 fein, 1 mittel). F8: nur noch die feine – die Messung bestätigte nah auf Hoch +2,4 ms.</summary>
    private const int FelsSchattenBisStufe = 0;

    private sealed class Felszelle
    {
        public required Node3D Knoten { get; init; }

        /// <summary>Die Stücke der Zelle (Schlüssel: <see cref="EntwurfFels"/> in der Werkstatt, die Nummer in der Karte im Spiel).</summary>
        public List<object> Stuecke { get; } = new();

        /// <summary>Je Form und Gestein ein Teil; <c>Schutt</c>: die Schuttsteine vor den Stücken (F6, ohne Schatten, nur nah).</summary>
        public List<(MultiMeshInstance3D Teil, string Form, string Gestein, bool Schutt, int Stempelteil)> Teile { get; } = new();
        public Vector3 Mitte { get; set; }
        public int Stufe { get; set; } = -1;
        public bool Neu { get; set; } = true;
    }

    private Node3D? _felsenKnoten;
    private readonly Dictionary<(int I, int J), Felszelle> _felsZellen = new();
    private readonly Dictionary<object, Felsbild> _felsBilder = new();
    private readonly Dictionary<object, (int I, int J)> _felsZelleVon = new();
    private readonly Dictionary<object, (MultiMesh Vielfach, int Index)> _felsInstanz = new();
    private readonly Dictionary<object, Transform3D> _felsLagen = new();
    private readonly Dictionary<(string Gestein, bool Wand, Texture2D? Bild), ShaderMaterial> _felsStoffe = new();
    private readonly Dictionary<string, Aabb> _felsKaesten = new();
    private bool _felsZellenNeu;
    private bool _felsDreiseitig = FelsDreiseitigGewuenscht;

    /// <summary>Struktur dreiseitig nur auf Boden „Hoch“, sonst eine Richtung (F8: drei Abtastungen erst ab Hoch, Messung nah +2,4 ms).</summary>
    private static bool FelsDreiseitigGewuenscht => Fenster.AktuelleBodenqualitaet == Bodenqualitaet.Hoch;

    /// <summary>Alle Felsstücke (für Tests und Messung).</summary>
    private int FelsAnzahl => _felsBilder.Count;

    // ═════════════════════════════════════════════════════════════════════════
    //  Netze, Material, Lage
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Das Netz einer Form in einer Stufe (0 fein … 2 grob). Das Platzhalter-Material „Fels“ der glb wird einmal entfernt: Die Stücke bekommen ihr
    /// Fels-Material als Override, und ohne Flächenmaterial lässt die Material-Bibliothek (Oberflaechendetails) das Netz, wie es ist – mit den
    /// Schattennetzen des Imports.
    /// </summary>
    private Mesh? FelsNetz(string form, int stufe, int stempelteil = 0)
    {
        if (Felsformen.Finde(form) is not { } f) return null;
        var knoten = $"{f.Knoten}_{Math.Clamp(stufe, 0, 2)}";
        if (stempelteil != 0) knoten += $"_Teil{stempelteil}";
        if (NaturNetz(FelsDatei(f.Modell), knoten) is not { } netz) return null;
        if (netz is ArrayMesh a && a.GetSurfaceCount() > 0 && a.SurfaceGetMaterial(0) is BaseMaterial3D { AlbedoTexture: null }) a.SurfaceSetMaterial(0, null);
        return netz;
    }

    // Karten speichern Einzelstücke in Stempelreihenfolge, auch ohne Gruppennummer. Nur bei vollständiger
    // Formenfolge die abweichenden Seitenrippen bzw. den zweiten Schuttkegel nehmen. Keine neue Karteneigenschaft.
    private static int FelsStempelteil<T>(IReadOnlyList<T> liste, int i, Func<T, string?> form)
    {
        if (!LithiFelsen) return 0;
        bool Passt(string gruppe, int teil)
        {
            var start = i - teil + 1;
            var vorlage = Felsformen.Gruppe(gruppe)!.Stuecke;
            if (start < 0 || start + vorlage.Count > liste.Count) return false;
            for (var j = 0; j < vorlage.Count; j++)
                if (form(liste[start + j]) != vorlage[j].Form) return false;
            return true;
        }
        return form(liste[i]) switch
        {
            "rippe" when Passt("rippe", 2) => 2,
            "rippe" when Passt("rippe", 3) => 3,
            "schuttkegel" when Gesteinsarten.WandFassung == "" && Passt("wandgross", 8) => 8,
            _ => 0,
        };
    }

    /// <summary>Der Kasten des Netzes (mittlere Stufe) im Modell – für den Treffer der Maus.</summary>
    private Aabb? FelsKasten(string form)
    {
        if (_felsKaesten.TryGetValue(form, out var k)) return k;
        if (FelsNetz(form, 1) is not { } netz) return null;
        return _felsKaesten[form] = netz.GetAabb();
    }

    /// <summary>Die kleinen gestreuten Felsen haben eine eigene Farbtextur und stehen auf der Bodenhöhe (NaturAufbauen).</summary>
    private ShaderMaterial? StreufelsStoff(Mesh netz)
    {
        if (netz.GetSurfaceCount() != 1 || netz.SurfaceGetMaterial(0) is not BaseMaterial3D { AlbedoTexture: { } farbe } quelle
            || !BodenShaderLaden() || _bodenTexturen is null) return null;
        var stoff = new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/shader/streufels.gdshader") };
        stoff.SetShaderParameter("felsfarbe", farbe);
        stoff.SetShaderParameter("gemalt", LithiFelsen);
        stoff.SetShaderParameter("s7_auftrag", LithiFelsen ? new Vector2(0.15f, 0.62f) : new Vector2(0.28f, 0.9f));
        stoff.SetShaderParameter("felsrauheit", quelle.Roughness);
        if (LithiFelsen) stoff.SetShaderParameter("felsspiegelung", 0f);
        stoff.SetShaderParameter("steinhoehe", netz.GetAabb().Size.Y);
        stoff.SetShaderParameter("texturen", _bodenTexturen);
        return stoff;
    }

    /// <summary>Ein GLB-Farbbild bleibt am Netz. Mehrere Formen und Stufen mit demselben Bild teilen den Stoff.</summary>
    private ShaderMaterial FelsStoff(string gestein, string form, Mesh netz)
    {
        var wand = FelsModellVon(form) == Felsformen.ModellWand;
        var bild = netz.GetSurfaceCount() == 1 && netz is ArrayMesh a
            && (a.SurfaceGetFormat(0) & Mesh.ArrayFormat.FormatTexUV) != 0
            ? (netz.SurfaceGetMaterial(0) as BaseMaterial3D)?.AlbedoTexture : null;
        var schluessel = (gestein, wand, bild);
        if (!_felsStoffe.TryGetValue(schluessel, out var stoff))
        {
            _felsStoffe[schluessel] = stoff = Gesteinsarten.Material(Gesteinsarten.Nach(gestein), _felsDreiseitig, f1: true, wand: wand, grundbild: bild);
            if (BodenShaderLaden() && _bodenTexturen is not null)
            {
                stoff.SetShaderParameter("texturen", _bodenTexturen);
                stoff.SetShaderParameter("boden_da", true);
            }
        }
        return stoff;
    }

    /// <summary>Bei einer Änderung der Grafikeinstellungen: dreiseitig oder eine Richtung (aus <see cref="GrafikNachfuehren"/>).</summary>
    private void FelsenStufeNachfuehren()
    {
        var dreiseitig = FelsDreiseitigGewuenscht;
        if (dreiseitig == _felsDreiseitig) return;
        _felsDreiseitig = dreiseitig;
        foreach (var stoff in _felsStoffe.Values) Gesteinsarten.StufeSetzen(stoff, dreiseitig);
    }

    /// <summary>
    /// Die Lage eines Stücks in der Welt: Drehung um die Senkrechte, geneigt zur Hangnormalen (Anteil Neigung), gekippt und gerollt um die eigenen
    /// Achsen (volle Euler-Winkel Y · X · Z, R2), um Einsinken seiner Höhe unter den Boden unter der Mitte gesenkt und um den Versatz gehoben,
    /// skaliert mit Maßstab mal Achse (in den Achsen des Stücks). Die Hangnormale rechnet der Kern aus dem Höhenraster; dieselbe Lage beschreibt
    /// Felsraum.Rahmen im Kern.
    /// </summary>
    private Transform3D FelsLage(in Felsbild b)
    {
        var hoehe = (float)((Felsformen.Finde(b.Form)?.Hoehe ?? 1) * b.Massstab * b.AchseY);
        var oben = Vector3.Up;
        if (b.Neigung > 0 && (_entwurf?.Hoehen ?? _gelaende?.Roh) is { } raster)
        {
            var (gx, gz) = Felsstreuung.Hang(raster, b.X, b.Z);
            var normale = new Vector3(-(float)gx, 1, -(float)gz).Normalized();
            oben = oben.Slerp(normale, (float)b.Neigung).Normalized();
        }
        var basis = new Basis(Vector3.Up, Mathf.DegToRad((float)b.Drehung))
                    * new Basis(Vector3.Right, Mathf.DegToRad((float)b.KippenX)) * new Basis(Vector3.Back, Mathf.DegToRad((float)b.KippenZ));
        if (!oben.IsEqualApprox(Vector3.Up))
        {
            var achse = Vector3.Up.Cross(oben).Normalized();
            basis = new Basis(achse, Vector3.Up.AngleTo(oben)) * basis;
        }
        var boden = BodenHoehe((float)b.X, (float)b.Z);
        var groesse = new Vector3((float)b.AchseX, (float)b.AchseY, (float)b.AchseZ) * (float)b.Massstab;
        return new Transform3D(basis * Basis.FromScale(groesse), new Vector3((float)b.X, boden - (float)b.Einsinken * hoehe + (float)b.Versatz, (float)b.Z));
    }

    /// <summary>
    /// Wie tief das Stück im Boden steckt (Meter: der Boden liegt so weit über dem Ursprung) – für den Moossaum im Shader. Ein um mehr als die
    /// Einsinktiefe gehobenes Stück schwebt: dann negativ, der Saum beginnt am Boden darunter.
    /// </summary>
    private static float FelsTiefe(in Felsbild b) =>
        (float)((Felsformen.Finde(b.Form)?.Hoehe ?? 1) * b.Massstab * b.AchseY * b.Einsinken - b.Versatz);

    /// <summary>
    /// Die Instanzdaten für den Shader: x Einsinktiefe (Moossaum, Ersatz ohne Höhenbild), y Höhe des Stücks in Metern mit der Achse Höhe (Breite des Übergangs am
    /// Fuß, R1), z und w nur bei den Formen des Felswand-Satzes: Neigung der Bankfugen in Grad und eine 1 dazu (die Bänder im Shader folgen ihr).
    /// </summary>
    private static Color FelsDaten(in Felsbild b)
    {
        var form = Felsformen.Finde(b.Form);
        var wand = form?.Modell == Felsformen.ModellWand;
        var schicht = wand ? form!.Schichtneigung : 0;
        if (wand && Gesteinsarten.WandFassung == "_alt38" && form!.Kennung == "wand_mittel_1") schicht = -37.9; // Vergleichsfassung: die Bänder des Modells vor R7
        return new(FelsTiefe(b), (float)((form?.Hoehe ?? 1) * b.Massstab * b.AchseY), (float)schicht, wand ? 1 : 0);
    }

    private static (int I, int J) FelsZelleBei(double x, double z) => ((int)Math.Floor(x / FelsZelle), (int)Math.Floor(z / FelsZelle));

    // ═════════════════════════════════════════════════════════════════════════
    //  Stücke setzen und Zellen bauen
    // ═════════════════════════════════════════════════════════════════════════

    private void FelsenKnotenAnlegen()
    {
        if (_felsenKnoten is not null) return;
        _felsenKnoten = new Node3D { Name = "Felsen" };
        AddChild(_felsenKnoten);
    }

    /// <summary>Setzt ein Stück (neu oder geändert) und merkt seine alte und neue Zelle zum Neubau vor.</summary>
    private void FelsSetzen(object schluessel, in Felsbild bild)
    {
        FelsWeg(schluessel);
        FelsenKnotenAnlegen();
        var ort = FelsZelleBei(bild.X, bild.Z);
        if (!_felsZellen.TryGetValue(ort, out var zelle))
        {
            zelle = new Felszelle { Knoten = new Node3D { Name = $"Zelle_{ort.I}_{ort.J}" } };
            _felsenKnoten!.AddChild(zelle.Knoten);
            _felsZellen[ort] = zelle;
        }
        zelle.Stuecke.Add(schluessel);
        zelle.Neu = true;
        _felsBilder[schluessel] = bild;
        _felsZelleVon[schluessel] = ort;
        _felsZellenNeu = true;
        FelsGelaendeVormerken(); // reicht das Höhenbild noch (Stadtansicht.Felsgelaende.cs)?
    }

    /// <summary>Nimmt ein Stück weg (seine Zelle wird neu gebaut).</summary>
    private void FelsWeg(object schluessel)
    {
        if (!_felsZelleVon.Remove(schluessel, out var ort)) return;
        _felsBilder.Remove(schluessel);
        _felsInstanz.Remove(schluessel);
        _felsLagen.Remove(schluessel);
        if (!_felsZellen.TryGetValue(ort, out var zelle)) return;
        zelle.Stuecke.Remove(schluessel);
        zelle.Neu = true;
        _felsZellenNeu = true;
    }

    /// <summary>Baut die vorgemerkten Zellen neu (jedes Bild gefragt; in der Werkstatt auch am Ende von <see cref="Nachziehen"/>).</summary>
    private void FelsenNachziehen()
    {
        FelsGelaendeNachziehen(); // das Gelände unter den Felsen für den Fuß im Shader (Stadtansicht.Felsgelaende.cs)
        if (!_felsZellenNeu) return;
        _felsZellenNeu = false;
        // Auch beim Auflösen und Wiederherstellen eines Stempels über Zellgrenzen hinweg.
        if (LithiFelsen && _entwurf is not null)
        {
            var liste = _entwurf.Felsen;
            for (var i = 0; i < liste.Count; i++)
            {
                var f = liste[i];
                if (f.Form is not ("rippe" or "schuttkegel") || !_felsBilder.TryGetValue(f, out var bild)) continue;
                var teil = FelsStempelteil(liste, i, static s => s.Form);
                if (bild.Stempelteil == teil) continue;
                _felsBilder[f] = bild with { Stempelteil = teil };
                _felsZellen[_felsZelleVon[f]].Neu = true;
            }
        }
        foreach (var (ort, zelle) in _felsZellen.ToList())
        {
            if (!zelle.Neu) continue;
            FelsZelleBauen(zelle);
            if (zelle.Stuecke.Count > 0) continue;
            zelle.Knoten.QueueFree();
            _felsZellen.Remove(ort);
        }
    }

    /// <summary>Eine Zelle neu: je Form und Gesteinsart ein MultiMesh in der Stufe, die zuletzt galt (die nächste Prüfung stellt sie richtig).</summary>
    private void FelsZelleBauen(Felszelle zelle)
    {
        foreach (var (teil, _, _, _, _) in zelle.Teile) teil.QueueFree();
        zelle.Teile.Clear();
        zelle.Neu = false;
        if (zelle.Stuecke.Count == 0) return;
        var stufe = zelle.Stufe < 0 ? 1 : zelle.Stufe;
        var gruppen = new List<((string Form, string Gestein, int Stempelteil) Art, List<object> Stuecke)>();
        var summe = Vector3.Zero;
        foreach (var s in zelle.Stuecke)
        {
            var b = _felsBilder[s];
            var art = (b.Form, b.Gestein, b.Stempelteil);
            var gruppe = gruppen.FindIndex(g => g.Art == art);
            if (gruppe < 0) gruppen.Add((art, new List<object> { s }));
            else gruppen[gruppe].Stuecke.Add(s);
        }
        // die Schuttsteine (F6) je Gestein, nach den Stücken der Zelle
        var schutt = new List<(string Gestein, List<Felsbild> Steine)>();
        foreach (var s in zelle.Stuecke)
        {
            var steine = FelsSchutt(_felsBilder[s]);
            if (steine.Count == 0) continue;
            var k = schutt.FindIndex(x => x.Gestein == steine[0].Gestein);
            if (k < 0) schutt.Add((steine[0].Gestein, steine));
            else schutt[k].Steine.AddRange(steine);
        }
        foreach (var (gestein, steine) in schutt)
        {
            if (FelsNetz(Felsboden.Schuttform, stufe) is not { } netz) continue;
            var vielfach = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = netz, InstanceCount = steine.Count,
            };
            for (var i = 0; i < steine.Count; i++)
            {
                vielfach.SetInstanceTransform(i, FelsLage(steine[i]));
                vielfach.SetInstanceCustomData(i, FelsDaten(steine[i]));
            }
            var teil = new MultiMeshInstance3D
            {
                Name = "Schutt", Multimesh = vielfach, MaterialOverride = FelsStoff(gestein, Felsboden.Schuttform, netz), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Visible = stufe < 2,
            };
            zelle.Knoten.AddChild(teil);
            zelle.Teile.Add((teil, Felsboden.Schuttform, gestein, true, 0));
        }
        foreach (var ((form, gestein, stempelteil), stuecke) in gruppen)
        {
            if (FelsNetz(form, stufe, stempelteil) is not { } netz) continue;
            var vielfach = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = netz, InstanceCount = stuecke.Count,
            };
            for (var i = 0; i < stuecke.Count; i++)
            {
                var b = _felsBilder[stuecke[i]];
                var lage = FelsLage(b);
                vielfach.SetInstanceTransform(i, lage);
                vielfach.SetInstanceCustomData(i, FelsDaten(b));
                _felsLagen[stuecke[i]] = lage;
                _felsInstanz[stuecke[i]] = (vielfach, i);
                summe += lage.Origin;
            }
            var teil = new MultiMeshInstance3D
            {
                Name = form, Multimesh = vielfach, MaterialOverride = FelsStoff(gestein, form, netz),
                CastShadow = stufe <= FelsSchattenBisStufe ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off,
            };
            zelle.Knoten.AddChild(teil);
            zelle.Teile.Add((teil, form, gestein, false, stempelteil));
        }
        zelle.Mitte = summe / Math.Max(1, zelle.Stuecke.Count);
    }

    /// <summary>
    /// Die Stufe der Feinheit für einen Zoom (bei der freien Kamera: die Höhe des Bildes im Abstand der Zelle). <paramref name="alt"/>: die Stufe, die
    /// gerade gilt – um sie herum ist die Grenze um <see cref="FelsSpielraum"/> verschoben, damit es beim Zoomen an der Grenze nicht flackert.
    /// </summary>
    private static int FelsStufe(float zoom, int alt)
    {
        float Grenze(float g, int darunter) => alt == darunter ? g * (1 + FelsSpielraum) : alt == darunter + 1 ? g * (1 - FelsSpielraum) : g;
        if (zoom <= Grenze(FelsFeinBis, 0)) return 0;
        return zoom <= Grenze(FelsMittelBis, 1) ? 1 : 2;
    }

    /// <summary>Jedes Bild: vorgemerkte Zellen bauen, Feinheit und Schatten je Zelle nach Zoom bzw. Abstand.</summary>
    private void FelsenBild()
    {
        if (_felsenKnoten is null) return;
        FelsenNachziehen();
        var kamera = StadtKamera;
        var ortho = kamera.Projection == Camera3D.ProjectionType.Orthogonal;
        var bildhoehe = ortho ? 0f : 2f * Mathf.Tan(Mathf.DegToRad(kamera.Fov) / 2f);
        var auge = kamera.GlobalPosition;
        foreach (var zelle in _felsZellen.Values)
        {
            var zoom = ortho ? kamera.Size : bildhoehe * auge.DistanceTo(zelle.Mitte);
            var stufe = FelsStufe(zoom, zelle.Stufe);
            if (stufe == zelle.Stufe) continue;
            zelle.Stufe = stufe;
            var schatten = stufe <= FelsSchattenBisStufe ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off;
            foreach (var (teil, form, gestein, schutt, stempelteil) in zelle.Teile)
            {
                if (FelsNetz(form, stufe, stempelteil) is { } netz)
                {
                    teil.Multimesh.Mesh = netz;
                    teil.MaterialOverride = FelsStoff(gestein, form, netz);
                }
                teil.CastShadow = schutt ? GeometryInstance3D.ShadowCastingSetting.Off : schatten;
                if (schutt) teil.Visible = stufe < 2;
            }
        }
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Spiel: Felsen aus der Karte
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Die Felsstücke der Karte (im Spiel; die Werkstatt baut sie aus dem Entwurf, <see cref="FelsenAufbauen"/>).</summary>
    private void FelsenAusKarte(Stadtkarte karte)
    {
        if (_entwurf is not null) return;
        var grundKarte = Felsformen.IstGestein(karte.Felsen?.Grundgestein) ? karte.Felsen!.Grundgestein! : Felsformen.GrundgesteinVorgabe;
        // Stadtansicht.Felsboden.cs: ohne Felsen bleibt der Boden wie bisher – wie in der Werkstatt erst mit Stücken oder gesetztem Grundgestein
        FelsbodenFarbe(grundKarte, karte.Felsen is { } fk && (fk.Stuecke is { Count: > 0 } || fk.Grundgestein is not null));
        if (karte.Felsen?.Stuecke is not { Count: > 0 } stuecke) return;
        var grund = grundKarte;
        for (var i = 0; i < stuecke.Count; i++)
        {
            var s = stuecke[i];
            if (s?.Punkt is not { Length: 2 } p || Felsformen.Finde(s.Form) is null) continue;
            var gestein = Felsformen.IstGestein(s.Gestein) ? s.Gestein! : grund;
            FelsSetzen(i, new Felsbild(s.Form, gestein, p[0], p[1], s.Drehung, s.Massstab, s.Neigung, s.Einsinken,
                s.Kippen is { Length: 2 } k ? k[0] : 0, s.Kippen is { Length: 2 } k2 ? k2[1] : 0,
                s.Achsen is { Length: 3 } a ? a[0] : 1, s.Achsen is { Length: 3 } a2 ? a2[1] : 1, s.Achsen is { Length: 3 } a3 ? a3[2] : 1, s.Versatz,
                FelsStempelteil(stuecke, i, static x => x?.Form)));
        }
        FelsenNachziehen();
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Werkstatt: Stücke aus dem Entwurf, wählen, ziehen
    // ═════════════════════════════════════════════════════════════════════════

    private Felsbild FelsBildVon(EntwurfFels f, double? x = null, double? z = null) =>
        new(f.Form, _entwurf!.GesteinVon(f), x ?? f.X, z ?? f.Z, f.Drehung, f.Massstab, f.Neigung, f.Einsinken, f.KippenX, f.KippenZ,
            f.AchseX, f.AchseY, f.AchseZ, f.Versatz);

    /// <summary>Beim Aufbau der Werkstatt: alle Stücke des Entwurfs.</summary>
    private void FelsenAufbauen()
    {
        if (_entwurf is null) return;
        FelsenKnotenAnlegen();
        foreach (var f in _entwurf.Felsen) FelsSetzen(f, FelsBildVon(f));
        FelsenNachziehen();
        FelsbodenFarbeNachEntwurf();
    }

    /// <summary>Ein Stück neu, geändert oder weg (<paramref name="weg"/>) – aus der Meldung des Entwurfs.</summary>
    private void FelsBauen(EntwurfFels f, bool weg)
    {
        if (weg || _entwurf is null || Felsformen.Finde(f.Form) is null) FelsWeg(f);
        else FelsSetzen(f, FelsBildVon(f));
        FelsbodenFarbeNachEntwurf();
        FelsMarkieren(f);
    }

    /// <summary>Das Grundgestein hat sich geändert: alle Stücke ohne eigenes Gestein bekommen das neue Material.</summary>
    private void FelsenGesteinNeu()
    {
        if (_entwurf is null) return;
        foreach (var f in _entwurf.Felsen) FelsSetzen(f, FelsBildVon(f));
        FelsbodenFarbeNachEntwurf();
    }

    /// <summary>Das Gelände hat sich in diesem Rechteck geändert: Die Zellen darin folgen dem Boden (aus <see cref="GelaendeNachziehen"/>).</summary>
    private void FelsenImBereich(Rect2 rect)
    {
        var weit = rect.Grow(36f); // größter Radius eines Stücks samt Schuttkegel (Grundfläche + 0,8 · Felsboden.KegelMax; die großen Wände sind bis 20 m breit)
        foreach (var (ort, zelle) in _felsZellen)
        {
            if (!new Rect2(ort.I * FelsZelle, ort.J * FelsZelle, FelsZelle, FelsZelle).Intersects(weit)) continue;
            zelle.Neu = true;
            _felsZellenNeu = true;
        }
        if (WerkstattGewaehlt is EntwurfFels gewaehlt) FelsMarkieren(gewaehlt);
    }

    private MeshInstance3D? _felsMarke;

    /// <summary>Der goldene Ring unter dem gewählten Stück (nur eins ist gewählt); für andere Stücke nichts.</summary>
    private void FelsMarkieren(EntwurfFels f, Vector2? versatz = null)
    {
        if (!ReferenceEquals(WerkstattGewaehlt, f) || _entwurf?.Enthaelt(f) != true || Felsformen.Finde(f.Form) is not { } form)
        {
            if (WerkstattGewaehlt is not EntwurfFels && _felsMarke is not null) _felsMarke.Visible = false; // ein anderes gewähltes Stück behält seinen Ring
            return;
        }
        if (_felsMarke is null)
        {
            _felsMarke = new MeshInstance3D
            {
                Name = "FelsMarkierung", MaterialOverride = ImmerSichtbar(Transparent(Auswahlgold, 0.95f)),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            AddChild(_felsMarke);
        }
        var radius = Mathf.Max(0.8f, (float)(Math.Max(form.Breite * f.AchseX, form.Tiefe * f.AchseZ) / 2 * f.Massstab));
        if (_felsMarke.Mesh is not TorusMesh ring || !Mathf.IsEqualApprox(ring.InnerRadius, radius))
            _felsMarke.Mesh = new TorusMesh { InnerRadius = radius, OuterRadius = radius + 0.3f, Rings = 32 };
        var (x, z) = ((float)f.X + (versatz?.X ?? 0), (float)f.Z + (versatz?.Y ?? 0));
        _felsMarke.Position = new Vector3(x, BodenHoehe(x, z) + 0.2f, z);
        _felsMarke.Visible = WerkstattTeilSichtbar(f);
    }

    /// <summary>
    /// Das Felsstück unter der Maus: zuerst der nächste Treffer des Blickstrahls in den Kasten eines Stücks, sonst das nächste Stück, in dessen
    /// Grundfläche der Bodenpunkt liegt (mindestens <paramref name="toleranz"/>). Null: keins (oder die Ebene „Baum- und Naturzonen“ ist aus).
    /// </summary>
    private EntwurfFels? FelsBei(Vector2 maus, Vector2 boden, float toleranz)
    {
        if (_entwurf is null || !WerkstattEbeneSichtbar(Werkstattebene.Natur)) return null;
        var kamera = StadtKamera;
        var von = kamera.ProjectRayOrigin(maus);
        var richtung = kamera.ProjectRayNormal(maus);
        EntwurfFels? beste = null;
        var naechst = float.MaxValue;
        foreach (var f in _entwurf.Felsen)
        {
            if (!_felsLagen.TryGetValue(f, out var lage) || FelsKasten(f.Form) is not { } kasten) continue;
            var umgekehrt = lage.AffineInverse();
            // Im Modell trifft o + d·t denselben Punkt wie von + richtung·t in der Welt: t ist für alle Stücke vergleichbar
            if (StrahlInKasten(kasten, umgekehrt * von, umgekehrt.Basis * richtung) is { } t && t < naechst) (beste, naechst) = (f, t);
        }
        // Nur, was vor dem Boden unter der Maus liegt (1 m Spielraum): nicht ein Stück hinter einer Kuppe, an dessen Kasten der Blick vorbeistreift
        var bisBoden = von.DistanceTo(new Vector3(boden.X, BodenHoehe(boden.X, boden.Y), boden.Y)) + 1f;
        if (beste is not null && naechst <= bisBoden) return beste;
        beste = null;
        var abstand = float.MaxValue;
        foreach (var f in _entwurf.Felsen)
        {
            var d = boden.DistanceTo(new Vector2((float)f.X, (float)f.Z));
            if (d <= Mathf.Max((float)f.Radius * 0.8f, toleranz) && d < abstand) (beste, abstand) = (f, d);
        }
        return beste;
    }

    /// <summary>Wo der Strahl o + d·t den Kasten zuerst trifft (t ≥ 0, Verfahren der Platten je Achse) – null: gar nicht.</summary>
    private static float? StrahlInKasten(Aabb kasten, Vector3 o, Vector3 d)
    {
        var (t0, t1) = (0f, float.MaxValue);
        for (var a = 0; a < 3; a++)
        {
            var (lo, hi) = (kasten.Position[a], kasten.End[a]);
            if (Mathf.Abs(d[a]) < 1e-8f)
            {
                if (o[a] < lo || o[a] > hi) return null;
                continue;
            }
            var (ta, tb) = ((lo - o[a]) / d[a], (hi - o[a]) / d[a]);
            if (ta > tb) (ta, tb) = (tb, ta);
            (t0, t1) = (Mathf.Max(t0, ta), Mathf.Min(t1, tb));
            if (t0 > t1) return null;
        }
        return t0;
    }

    /// <summary>Beim Ziehen: Die Instanz des Stücks steht vorläufig dort (der Entwurf ändert sich erst beim Loslassen); null: zurück an ihren Platz.</summary>
    private void FelsZiehenZeigen(EntwurfFels f, Vector2? versatz)
    {
        if (_entwurf is null || !_felsInstanz.TryGetValue(f, out var instanz)) return;
        var b = FelsBildVon(f, f.X + (versatz?.X ?? 0), f.Z + (versatz?.Y ?? 0));
        instanz.Vielfach.SetInstanceTransform(instanz.Index, FelsLage(b));
        FelsMarkieren(f, versatz);
    }

    /// <summary>Werkstatt: Felsen folgen der Ebene „Baum- und Naturzonen“.</summary>
    private void FelsenEbeneAnwenden(bool sichtbar)
    {
        if (_felsenKnoten is not null && _felsenKnoten.Visible != sichtbar) _felsenKnoten.Visible = sichtbar;
        if (_felsMarke is not null && !sichtbar) _felsMarke.Visible = false;
    }
}
