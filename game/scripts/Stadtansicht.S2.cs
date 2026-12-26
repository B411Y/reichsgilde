using Godot;
using Reichsgilde.Core.Bauen;
using KernRechteck = Reichsgilde.Core.Bauen.Rechteck;

namespace Reichsgilde;

// Zeilenweise 3×4, wie MultiMesh.Buffer es erwartet.
internal static class MultiMeshPuffer
{
    public static void InPuffer(this Transform3D t, float[] p, int o)
    {
        (p[o], p[o + 1], p[o + 2], p[o + 3]) = (t.Basis.X.X, t.Basis.Y.X, t.Basis.Z.X, t.Origin.X);
        (p[o + 4], p[o + 5], p[o + 6], p[o + 7]) = (t.Basis.X.Y, t.Basis.Y.Y, t.Basis.Z.Y, t.Origin.Y);
        (p[o + 8], p[o + 9], p[o + 10], p[o + 11]) = (t.Basis.X.Z, t.Basis.Y.Z, t.Basis.Z.Z, t.Origin.Z);
    }
}

public partial class Stadtansicht
{
    private static readonly string? S2Option = Wasserarten.Startoption("s2");
    // S2-13 (Nutzer 22.12.2026): Gerüst mit Staub auf jeder Grafikstufe; --s2=aus bleibt der Rückfall.
    private static bool S2Aktiv => S2Option != "aus";

    // Stufe für Zahl und Größe der Wolken (BauHuelle.Groesse, BauStaub.Plaetze und Dichte): 0 Niedrig, 1 Mittel, 2 Hoch (auch Eigene), 3 Ultra.
    // Gemerkt, weil jede Baustelle sie in jedem Bild liest; GrafikNachfuehren vergisst sie bei jeder Änderung.
    private static int? _s2Stufe;
    private static int S2Stufe => _s2Stufe ??= Fenster.AktuelleVoreinstellung switch
    {
        Voreinstellung.Niedrig => 0, Voreinstellung.Mittel => 1, Voreinstellung.Ultra => 3, _ => 2
    };

    // Das Baugerüst: je Vorlage ein MultiMesh für die Nähe, zwei für die Ferne. Was zu sehen ist, entscheidet BauGeruestPlan.Laenge.
    private sealed class Geruest(Node3D wurzel, BauGeruestPlan plan, List<Geruestgruppe> gruppen)
    {
        public BauGeruestPlan Plan => plan;

        // hoehe: so hoch ist das Gerüst gewachsen, schnitt: so hoch steht das Haus.
        public void Setzen(float hoehe, float schnitt)
        {
            wurzel.Visible = hoehe > 0;
            if (hoehe <= 0) return;
            foreach (var (knoten, _, _, teile, puffer) in gruppen)
            {
                int n = 0;
                foreach (var (ort, nummer, laengs) in teile)
                {
                    var teil = plan.Teile[nummer];
                    float laenge = plan.Laenge(teil, hoehe, schnitt);
                    if (laenge <= 0) continue;
                    (teil.Art != Geruestart.Pfosten ? ort : ort.ScaledLocal(laengs * laenge + (Vector3.One - laengs))).InPuffer(puffer, n++ * 12);
                }
                knoten.Multimesh.Buffer = puffer;
                knoten.Multimesh.VisibleInstanceCount = n;
            }
        }

        // Ab der Zoomstufe der halben Figurenrate fallen die Stricke weg, ab der nächsten und auf Niedrig genügen Kanthölzer.
        public void Sicht(float zoom, int stufe)
        {
            bool fern = stufe <= 0 || zoom >= FigurenDrittelRateAb;
            foreach (var g in gruppen)
            {
                bool an = g.Fern == fern && !(g.Bund && zoom >= FigurenHalbeRateAb);
                if (g.Knoten.Visible != an) g.Knoten.Visible = an;
            }
        }
    }

    // Laengs: Achse der Vorlage, die mit dem Pfosten wächst.
    private sealed record Geruestgruppe(MultiMeshInstance3D Knoten, bool Fern, bool Bund, (Transform3D Lage, int Nummer, Vector3 Laengs)[] Teile, float[] Puffer);

    private static readonly string[] Geruestnetze = { "baum", "laengs", "quer", "bohle", "stab", "bund_kreuz", "bund_schraeg", "bund_leiter", "bund_quer", "wandhalt" };
    private static ShaderMaterial? _geruestStoff;

    private Geruest GeruestBauen(Node3D geruest, float x, float z, BauGeruestPlan plan)
    {
        var vorlage = Modell("requisiten/baugeruest")!.Instantiate<Node3D>();
        var netze = vorlage.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>().ToDictionary(t => t.Name.ToString(), t => t.Mesh);
        vorlage.Free();
        _geruestStoff ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/shader/baugeruest.gdshader") };
        var gruppen = new List<Geruestgruppe>();
        static Vector3 G(System.Numerics.Vector3 v) => new(v.X, v.Y, v.Z);
        void Gruppe(string name, bool fern, bool bund, float frisch, IEnumerable<(Transform3D, int, Vector3)> quelle)
        {
            var teile = quelle.ToArray();
            if (teile.Length == 0) return;
            var netz = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = netze[name], InstanceCount = teile.Length, VisibleInstanceCount = 0 };
            netz.CustomAabb = new Aabb(new Vector3(-x / 2 - 0.5f, -0.3f, -z / 2 - 0.5f), new Vector3(x + 1, plan.Lagen[^1] + 1.3f, z + 1));
            var knoten = new MultiMeshInstance3D
            {
                Name = "Geruest_" + name, Multimesh = netz, MaterialOverride = _geruestStoff, Visible = false,
                CastShadow = bund ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On
            };
            geruest.AddChild(knoten);
            knoten.SetInstanceShaderParameter("frisch", frisch);
            gruppen.Add(new(knoten, fern, bund, teile, new float[teile.Length * 12]));
        }
        var alle = plan.Teile.Select((t, i) => (Teil: t, Nummer: i)).ToList();
        for (int f = 0; f < Geruestnetze.Length; f++)
        {
            var form = (Geruestform)f;
            Gruppe(Geruestnetze[f], false, form >= Geruestform.BundKreuz, form == Geruestform.Bohle ? 1 : 0,
                alle.Where(q => q.Teil.Form == form).Select(q => (new Transform3D(new Basis(G(q.Teil.X), G(q.Teil.Y), G(q.Teil.Z)), G(q.Teil.Ort)), q.Nummer, Vector3.Up)));
        }
        // Ferne: Kantholz von 10 cm (längs x) für alle Stämme und Stangen, ein flaches Brett für die Bohlen; Schwellen und Stricke sieht dort niemand.
        Transform3D Kantholz(Geruestteil t)
        {
            var (laengs, quer, mitte) = t.Form switch
            {
                Geruestform.Baum => (G(t.Y), G(t.X) * 1.1f, Vector3.Zero),
                Geruestform.Quer => (G(t.X), G(t.Y) * 0.9f, G(t.Y) * 0.045f),
                Geruestform.Stab => (G(t.X), G(t.Y) * 0.73f, Vector3.Zero),
                _ => (G(t.X), G(t.Y), Vector3.Zero)
            };
            return new(new Basis(laengs, quer, laengs.Normalized().Cross(quer)), G(t.Ort) + mitte);
        }
        Gruppe("stab_fern", true, false, 0, alle.Where(q => q.Teil.Form is Geruestform.Baum or Geruestform.Laengs or Geruestform.Quer or Geruestform.Stab)
            .Select(q => (Kantholz(q.Teil), q.Nummer, Vector3.Right)));
        Gruppe("bohle_fern", true, false, 1, alle.Where(q => q.Teil.Art == Geruestart.Bohle)
            .Select(q => (new Transform3D(new Basis(G(q.Teil.X), G(q.Teil.Y), G(q.Teil.Z) * 0.205f), G(q.Teil.Ort)), q.Nummer, Vector3.Right)));
        return new Geruest(geruest, plan, gruppen);
    }

    // Was der Gerüstplan außer den Wänden vom Haus wissen muss: was vor der Wand hängt, Fenster und Türen (Raum der Baustelle).
    private static (List<BauRohbau.Dreieck> Schilder, List<Hausoeffnung> Oeffnungen) Geruestumfeld(Node3D modell, Transform3D nachBau)
    {
        static System.Numerics.Vector3 V(Vector3 p) => new(p.X, p.Y, p.Z);
        var schilder = new List<(MeshInstance3D, Transform3D)>();
        var oeffnungen = new List<Hausoeffnung>();
        foreach (var knoten in modell.FindChildren("*", nameof(Node3D), true, false).OfType<Node3D>())
        {
            var name = knoten.Name.ToString();
            var lage = nachBau * knoten.GlobalTransform;
            if (BauGeruestPlan.IstTuermarke(name)) oeffnungen.Add(new(V(lage.Origin), V(lage.Origin + Vector3.Up * 2), true));
            if (knoten is not MeshInstance3D { Mesh: { } netz } teil) continue;
            if (BauGeruestPlan.IstSchild(name)) schilder.Add((teil, lage));
            if (BauGeruestPlan.IstTuer(name)) { var kasten = lage * teil.GetAabb(); oeffnungen.Add(new(V(kasten.Position), V(kasten.End), true)); }
            if (!teil.Visible) continue;
            for (int f = 0; f < netz.GetSurfaceCount(); f++)
            {
                if (!BauGeruestPlan.IstFenster(netz.SurfaceGetMaterial(f)?.ResourceName)) continue;
                var felder = netz.SurfaceGetArrays(f);
                var punkte = felder[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                var folge = felder[(int)Mesh.ArrayType.Index].AsInt32Array();
                for (int i = 0; i + 2 < (folge.Length > 0 ? folge.Length : punkte.Length); i += 3)
                {
                    Vector3 P(int k) => lage * punkte[folge.Length > 0 ? folge[k] : k];
                    Vector3 a = P(i), b = P(i + 1), c = P(i + 2);
                    oeffnungen.Add(new(V(a.Min(b).Min(c)), V(a.Max(b).Max(c)), false));
                }
            }
        }
        return (DreieckeAus(schilder), oeffnungen);
    }

    // Pläne je Modell: Das nächste Haus derselben Art rechnet nicht noch einmal. Zahl: Dreiecke, denn eine andere Ausbaustufe zeigt andere Teile.
    private static readonly Dictionary<(string Datei, int Zahl, int Breite, int Tiefe, bool Vorn, bool Links), BauGeruestPlan> _geruestplaene = new();

    // Schon vor dem ersten Fensterlicht wird das unbeleuchtete Material bei tiefem Sonnenstand dunkler.
    private float StaubDaemmerung => Mathf.Max(_daemmerung,
        0.55f * (1 - Mathf.SmoothStep(5f, 7.5f, _bezugStunde) * (1 - Mathf.SmoothStep(18f, 20.5f, _bezugStunde))));

    private readonly HashSet<Rohbau> _rohbauFlaechen = new();

    private void RohbauFreigeben(Rohbau bau)
    {
        _rohbauFlaechen.Remove(bau);
        BueschelBereich(bau.Umfeld);
    }

    // Wolkenmuster für den Staub: einmal erzeugt, für alle Baustellen gleich.
    private static NoiseTexture2D? _staubMuster;
    private static NoiseTexture2D StaubMuster => _staubMuster ??= new NoiseTexture2D
    {
        Width = 128, Height = 128, Seamless = true, GenerateMipmaps = true,
        Noise = new FastNoiseLite { Seed = 11, Frequency = 0.025f, FractalOctaves = 4 }
    };

    // Uhr des Baustaubs: läuft nur, wenn das Spiel läuft, und beginnt bei jedem Laden bei null.
    private double _staubZeit;

    // Arbeitsstaub einer Baustelle: die Wolken aus BauStaub in einem MultiMesh, nach Blickrichtung sortiert.
    // Neubau: Staubhülle um den ganzen Bau (BauHuelle). Umbau: einzelne Wolken an den Arbeitsstellen (BauStaub).
    private sealed class Arbeitsstaub(MultiMeshInstance3D knoten, ShaderMaterial stoff, Arbeitsstelle[] stellen, uint schluessel, bool neubau, float umfang,
        BauStaub.Hoehenfeld feld, GeruestFeld[][] zellen, Vector3 mass)
    {
        private BauHuelle.Quelle[] _quellen = Array.Empty<BauHuelle.Quelle>();
        private int _stufe = -1;
        private readonly List<Staubwolken.Wolke> _huelle = new();
        private readonly Staubwolken _wolken = new(stellen, schluessel, umfang);
        private float[] _puffer = new float[BauStaub.MaxWolken * 16], _tiefe = new float[BauStaub.MaxWolken]; // wachsen mit der Hülle
        private int[] _folge = new int[BauStaub.MaxWolken];

        // Die Arbeitsstellen der Baustelle, auch für alles Weitere, was dort arbeiten soll.
        public Arbeitsstelle[] Stellen => stellen;

        public void NeuBeginnen() => _wolken.NeuBeginnen();

        public void Setzen(float schnitt, float anteil, float staerke, double sekunden, int stufe, Vector3 blick, Vector3 wind)
        {
            knoten.Visible = staerke > 0.01f;
            if (!knoten.Visible) return;
            if (neubau) HuelleSetzen(schnitt, anteil, sekunden, stufe);
            else _wolken.Setzen(schnitt, sekunden, stufe);
            var liste = neubau ? _huelle : _wolken.Lebende;
            int n = liste.Count;
            knoten.Multimesh.VisibleInstanceCount = n;
            if (n == 0) return;
            // Von hinten nach vorn zeichnen. Der Wind trägt jede Wolke mit dem Alter davon.
            for (int i = 0; i < n; i++) (_folge[i], _tiefe[i]) = (i, Getrieben(liste[i], wind).Dot(blick));
            Array.Sort(_tiefe, _folge, 0, n);
            for (int i = 0; i < n; i++)
            {
                var (_, mass, winkel, f) = liste[_folge[i]];
                var ort = Getrieben(liste[_folge[i]], wind);
                float c = MathF.Cos(winkel), si = MathF.Sin(winkel);
                var p = _puffer.AsSpan(i * 16, 16);
                p[0] = c * mass.X; p[1] = 0; p[2] = si * mass.Z; p[3] = ort.X;
                p[4] = 0; p[5] = mass.Y; p[6] = 0; p[7] = ort.Y;
                p[8] = -si * mass.X; p[9] = 0; p[10] = c * mass.Z; p[11] = ort.Z;
                p[12] = f.Deckung; p[13] = f.Hell; p[14] = f.Saat; p[15] = f.Spitze * staerke;
            }
            knoten.Multimesh.Buffer = _puffer;
            stoff.SetShaderParameter("uhr", (float)(sekunden % 10000));
        }

        private void HuelleSetzen(float schnitt, float anteil, double sekunden, int stufe)
        {
            if (_stufe != stufe)
            {
                _stufe = stufe;
                _quellen = BauHuelle.Quellen(feld, mass.X, mass.Z, mass.Y, stufe, schluessel);
                int platz = _quellen.Length * BauHuelle.Glieder + BauHuelle.Schwadenplaetze(mass.X, mass.Z);
                (_puffer, _tiefe, _folge) = (new float[platz * 16], new float[platz], new int[platz]);
                knoten.Multimesh.InstanceCount = platz;
            }
            BauHuelle.Lebende(_huelle, _quellen, zellen, schluessel, schnitt, anteil, mass.X, mass.Z, mass.Y, sekunden);
        }

        // Bei vollem Wind 15 cm bis zum Ende des Lebens: Der Staub bleibt am Haus und am Gerüst.
        private static Vector3 Getrieben(in Staubwolken.Wolke w, Vector3 wind) => new Vector3(w.Ort.X, w.Ort.Y, w.Ort.Z) + wind * (0.15f * w.Flug.Alter);
    }

    private static Arbeitsstaub ArbeitsstaubBauen(PackedScene szene, Node3D ort, Vector3 mitte, ShaderMaterial stoff, float x, float z, float hoehe, Arbeitsstelle[] stellen, int nummer, bool neubau, BauStaub.Hoehenfeld feld, GeruestFeld[][] zellen)
    {
        var vorlage = szene.Instantiate<Node3D>();
        var netz = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true,
            Mesh = vorlage.GetChildren().OfType<MeshInstance3D>().Single().Mesh, InstanceCount = BauStaub.MaxWolken, VisibleInstanceCount = 0
        };
        vorlage.Free();
        netz.CustomAabb = new Aabb(new Vector3(-x / 2 - 9, -4, -z / 2 - 9), new Vector3(x + 18, hoehe + 13, z + 18));
        var knoten = new MultiMeshInstance3D
        {
            Name = "Arbeitsstaub", Position = mitte, Multimesh = netz, MaterialOverride = stoff,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
        ort.AddChild(knoten);
        return new Arbeitsstaub(knoten, stoff, stellen, BauStaub.Schluessel(nummer, neubau), neubau, 2 * (x + z), feld, zellen, new Vector3(x, hoehe, z));
    }

    // Dreiecke des Modells im Raum der Baustelle (Ursprung in der Mitte des Gerüsts), je Netz in der Reihenfolge seiner Flächen.
    private static List<BauRohbau.Dreieck> DreieckeAus(IEnumerable<(MeshInstance3D Teil, Transform3D Lage)> teile, List<int>? anzahl = null)
    {
        var liste = new List<BauRohbau.Dreieck>();
        static System.Numerics.Vector3 V(Vector3 p) => new(p.X, p.Y, p.Z);
        foreach (var (teil, lage) in teile)
        {
            var ecken = teil.Mesh.GetFaces();
            anzahl?.Add(ecken.Length / 3);
            for (int i = 0; i + 2 < ecken.Length; i += 3) liste.Add(new(V(lage * ecken[i]), V(lage * ecken[i + 1]), V(lage * ecken[i + 2])));
        }
        return liste;
    }

    // Höhen des Modells von oben.
    private static BauStaub.Hoehenfeld HoehenfeldAus(List<BauRohbau.Dreieck> dreiecke, float x, float z)
    {
        var feld = new BauStaub.Hoehenfeld(x, z);
        foreach (var (a, b, c) in dreiecke) feld.Dreieck((a.X, a.Y, a.Z), (b.X, b.Y, b.Z), (c.X, c.Y, c.Z));
        return feld;
    }

    // Netze ohne große innere Böden, Decken und frei Hängendes (S2-16): Der offene Rohbau zeigt sie nie, erst unter dem fertigen Dach steht wieder das ganze Netz.
    // Einmal je Modell und Teil; Zahl und Reihenfolge der Flächen bleiben, damit die Materialien passen.
    private static readonly Dictionary<(string Datei, string Teil), (Mesh Ganz, Mesh Offen, Mesh? Krone, float KroneUnten, Mesh? Efeu)> _offeneNetze = new();
    private static readonly Dictionary<string, bool[]> _spaeter = new(); // BauRohbau.Spaeter je Modelldatei

    private List<(MeshInstance3D Teil, Mesh Ganz, Mesh Offen)> OffeneNetze(string datei, List<(MeshInstance3D Teil, Transform3D Lage)> koerper, Dictionary<MeshInstance3D, Mesh> vorlagen, bool[] innen,
        List<(MeshInstance3D Teil, float Ab)> blattwerk, Vector3 platz)
    {
        var liste = new List<(MeshInstance3D, Mesh, Mesh)>();
        int start = 0;
        foreach (var (teil, lage) in koerper)
        {
            var vorlage = vorlagen[teil]; // das Netz des Modells ohne Kantendaten: beim verteilten Aufbau trägt der Knoten inzwischen die Kopie mit ihnen
            int zahl = vorlage.GetFaces().Length / 3, von = start;
            start += zahl;
            bool Blatt(int f) => BauRohbau.IstBlatt(vorlage.SurfaceGetMaterial(f)?.ResourceName);
            bool blaetter = Enumerable.Range(0, vorlage.GetSurfaceCount()).Any(Blatt);
            if (!blaetter && Array.IndexOf(innen, true, von, zahl) < 0) continue;
            var schluessel = (datei, teil.Name.ToString());
            if (!_offeneNetze.TryGetValue(schluessel, out var offen))
            {
                ArrayMesh netz = new(), ganz = new();
                Mesh? krone = null, efeu = null;
                float kroneUnten = 0;
                int d = von;
                for (int f = 0; f < vorlage.GetSurfaceCount(); f++)
                {
                    var felder = vorlage.SurfaceGetArrays(f);
                    // Zusatzdaten je Ecke (Custom0 bis 3) behalten ihr Format, sonst weist die Engine die Fläche ab
                    var format = vorlage is ArrayMesh quelle ? quelle.SurfaceGetFormat(f) & EigeneFormate : 0;
                    var punkte = felder[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                    var folge = felder[(int)Mesh.ArrayType.Index].AsInt32Array();
                    if (folge.Length == 0) folge = Enumerable.Range(0, punkte.Length).ToArray();
                    List<int> bleibt = new(folge.Length), spaeter = new();
                    for (int i = 0; i + 2 < folge.Length; i += 3, d++)
                        (innen[d] ? spaeter : bleibt).AddRange(new[] { folge[i], folge[i + 1], folge[i + 2] });
                    void Flaeche(ArrayMesh ziel, int[] ecken)
                    {
                        felder[(int)Mesh.ArrayType.Index] = ecken.Length > 0 ? ecken : new[] { 0, 0, 0 }; // leere Fläche behält ihren Platz
                        ziel.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, felder, null, null, format);
                        ziel.SurfaceSetMaterial(ziel.GetSurfaceCount() - 1, vorlage.SurfaceGetMaterial(f));
                    }
                    if (Blatt(f))
                    {
                        // Blattkarten stehen in eigenen Knoten mit dem Stoff des fertigen Hauses: Der Rohbaustoff kennt keinen durchsichtigen Rand.
                        if (!BauRohbau.IstKrone(spaeter.Count / 3)) { bleibt.AddRange(spaeter); spaeter.Clear(); }
                        if (spaeter.Count > 0) { var k = new ArrayMesh(); Flaeche(k, spaeter.ToArray()); krone = k; kroneUnten = spaeter.Min(i => punkte[i].Y); }
                        if (bleibt.Count > 0) { var e = new ArrayMesh(); Flaeche(e, bleibt.ToArray()); efeu = e; }
                        Flaeche(netz, Array.Empty<int>());
                        Flaeche(ganz, Array.Empty<int>());
                        continue;
                    }
                    Flaeche(netz, bleibt.ToArray());
                    if (blaetter) Flaeche(ganz, folge);
                }
                if (d != von + zahl) GD.PushWarning($"S2: {datei} {teil.Name}: {d - von} statt {zahl} Dreiecke");
                // Fehlt eine Fläche, bleibt das Teil ganz und kommt nicht in den Zwischenspeicher (sonst fehlte sie auch beim nächsten Haus)
                var flaechen = vorlage.GetSurfaceCount();
                if (netz.GetSurfaceCount() != flaechen || blaetter && ganz.GetSurfaceCount() != flaechen)
                {
                    GD.PushError($"S2: {datei} {teil.Name}: offenes Netz unvollständig ({netz.GetSurfaceCount()} von {flaechen} Flächen)");
                    continue;
                }
                _offeneNetze[schluessel] = offen = (blaetter ? ganz : vorlage, netz, krone, kroneUnten, efeu);
            }
            // Beide Netze gleich mit Kantendaten (Oberflaechendetails), sonst wechselte die Zeichnung der Kanten beim Tausch.
            liste.Add((teil, _oberflaeche?.MitKanten(offen.Ganz) ?? offen.Ganz, _oberflaeche?.MitKanten(offen.Offen) ?? offen.Offen));
            if (offen.Krone is { } baum) blattwerk.Add((Blattknoten(teil, baum, "Baumkrone", datei, platz), (lage * new Vector3(0, offen.KroneUnten, 0)).Y + KroneAb));
            if (offen.Efeu is { } ranken) blattwerk.Add((Blattknoten(teil, ranken, "Efeu", datei, platz), float.PositiveInfinity));
        }
        return liste;
    }

    private const Mesh.ArrayFormat EigeneFormate = (Mesh.ArrayFormat)((7UL << (int)Mesh.ArrayFormat.FormatCustom0Shift) | (7UL << (int)Mesh.ArrayFormat.FormatCustom1Shift)
        | (7UL << (int)Mesh.ArrayFormat.FormatCustom2Shift) | (7UL << (int)Mesh.ArrayFormat.FormatCustom3Shift));

    private const float KroneAb = 0.5f; // so weit muss der Stamm in die Krone reichen, bevor sie erscheint

    // Blattkarten mit Stoff und Zufall wie am fertigen Haus (NeubauEinkleiden): platz ist die Mitte des Grundstücks, nicht die des Modells darin.
    private MeshInstance3D Blattknoten(MeshInstance3D teil, Mesh netz, string name, string datei, Vector3 platz)
    {
        var knoten = new MeshInstance3D { Name = name, Mesh = netz, MaterialOverride = NeubauStoff(datei, kante: true, efeu: true) };
        teil.AddChild(knoten);
        var ebenen = Steinebenen.AusDatei(datei) ?? (0, 0);
        knoten.SetInstanceShaderParameter("ebene", ebenen.Item1);
        knoten.SetInstanceShaderParameter("ao_ebene", ebenen.Item2);
        var (versatz, dichte, farbton) = EfeuZufall.Ableiten(NeubauPlatzSaat(platz));
        knoten.SetInstanceShaderParameter("efeu_zufall", new Vector3(versatz, dichte, farbton));
        return knoten;
    }

    // Boden, Geschossbalken und Bauholz des wachsenden Neubaus: Sie stehen fest, nichts wandert mit dem Schnitt.
    // Ab: Schnitthöhe, ab der ein Holz steht, aufsteigend sortiert.
    private sealed record Rohbauteile(Node3D Wurzel, Node3D Boden, MultiMesh Hoelzer, float[] Ab, List<(MeshInstance3D Teil, Mesh Ganz, Mesh Offen)> Netze,
        List<(MeshInstance3D Teil, float Ab)> Blattwerk);

    private sealed class Rohbau(Node3D haus, Geruest geruest, Arbeitsstaub staub,
        float hoehe, List<ShaderMaterial> stoffe, ShaderMaterial wolke,
        Vector2 mass, Vector3 mitteLokal, Rohbauteile? teile)
    {
        // Mittelpunkt aus Bauort und lokalem Boxzentrum.
        public Vector2 Mitte { get; } = new(haus.ToGlobal(mitteLokal).X, haus.ToGlobal(mitteLokal).Z);
        public float Drehung { get; } = haus.GlobalRotation.Y;
        public Vector2 Halb { get; } = mass / 2;
        public Rect2 Umfeld => new Rect2(Mitte, Vector2.Zero).Grow(Halb.Length() + 3);
        // Ein wachsender Neubau hat Schnitt und Rohbauteile; ein Umbau steht ganz.
        private bool Neubau => teile != null;

        private float _zuletzt = -1, _letzteDaemmerung = -1;
        // Schichtwechsel: Der Staub zieht in etwa drei Sekunden auf bzw. ab.
        private float _schicht = -1;
        private double _schichtZeit;
        public List<ShaderMaterial> Stoffe => stoffe;
        // Bäume im Hof und die Schnitthöhe, ab der sie stehen. Über die Ebene geschaltet: Visible gehört der Jahreszeit.
        public List<(MeshInstance3D Teil, float Ab)> Kronen { get; } = teile?.Blattwerk ?? new();
        // Kugel um die Baustelle samt Schatten, für die Frage, ob sie im Bild ist.
        public Vector3 Kugelmitte { get; } = haus.ToGlobal(mitteLokal + Vector3.Up * hoehe / 2);
        public float Kugelradius { get; } = new Vector3(mass.X, hoehe, mass.Y).Length() / 2 + 12;

        // stauben: Es wird gearbeitet, und die Schicht dauert noch lange genug, dass der Staub bis zum Feierabend verfliegt.
        // sekunden: Uhr des Baustaubs, steht in der Pause.
        public void Setzen(float anteil, float daemmerung, bool arbeitszeit, bool stauben, double sekunden, Vector3 wind, float zoom)
        {
            // Springt der Fortschritt (Aufnahme, Laden), suchen sich die laufenden Schläge neue Stellen.
            if (anteil < _zuletzt || Math.Abs(anteil - _zuletzt) > 0.04f) staub.NeuBeginnen();
            float ziel = stauben && anteil < 1 ? 1 : 0;
            // Zum ersten Mal oder wieder im Bild (dort ruht die Baustelle, siehe BaustelleSetzen): gleich im richtigen Zustand.
            _schicht = _schicht < 0 || sekunden - _schichtZeit > 1 ? ziel : Mathf.MoveToward(_schicht, ziel, (float)Math.Min((sekunden - _schichtZeit) / 3, 0.1));
            if (!arbeitszeit) _schicht = 0;
            _schichtZeit = sekunden;
            BauSetzen(anteil, daemmerung);
            geruest.Sicht(zoom, S2Stufe);
            staub.Setzen(BauHoehe.Schnitt(anteil, hoehe), anteil, _schicht, sekunden, S2Stufe, Blick(), haus.GlobalBasis.Orthonormalized().Inverse() * wind);
        }

        // Richtung zur Kamera im Raum der Baustelle (zum Sortieren der Wolken).
        private Vector3 Blick() => haus.GetViewport()?.GetCamera3D() is { } k ? haus.GlobalBasis.Inverse() * k.GlobalBasis.Z : Vector3.Up;

        private void BauSetzen(float anteil, float daemmerung)
        {
            bool waechst = BauHoehe.Waechst(Neubau, anteil);
            float offen = BauHoehe.Offen(Neubau, anteil);
            float innen = (0.55f + 0.35f * daemmerung) * offen;
            if (_letzteDaemmerung != daemmerung)
            {
                wolke.SetShaderParameter("nacht", daemmerung);
                _letzteDaemmerung = daemmerung;
                // Nachts sind Innenseiten und Zwischendecken des Rohbaus dunkler (keine flächige helle Decke).
                foreach (var stoff in stoffe)
                    stoff.SetShaderParameter("innen", innen);
            }
            if (_zuletzt == anteil) return;
            _zuletzt = anteil;
            var h = BauHoehe.Schnitt(anteil, hoehe);
            geruest.Setzen(BauHoehe.GeruestHoehe(anteil, hoehe, geruest.Plan.Lagen), h);
            if (teile != null)
            {
                teile.Wurzel.Visible = waechst;
                teile.Boden.Position = Vector3.Down * 0.16f * (1 - offen);
                teile.Hoelzer.VisibleInstanceCount = teile.Ab.Count(ab => ab < h);
                foreach (var (teil, ganz, offenesNetz) in teile.Netze)
                {
                    var netz = waechst ? offenesNetz : ganz;
                    if (teil.Mesh != netz) teil.Mesh = netz;
                }
            }
            foreach (var (teil, ab) in Kronen) teil.Layers = !waechst || h >= ab ? 1u : 0u;
            wolke.SetShaderParameter("grund", haus.GlobalPosition.Y);
            foreach (var stoff in stoffe)
            {
                stoff.SetShaderParameter("bauhoehe", haus.GlobalPosition.Y + (waechst ? h : hoehe + 1));
                stoff.SetShaderParameter("grundhoehe", haus.GlobalPosition.Y);
                stoff.SetShaderParameter("innen", innen);
            }
        }
    }

    /// <summary>Der ganze Rohbau in einem Zug (Laden, Prüfhilfe, Vorwärmen); im laufenden Spiel verteilt über <see cref="RohbauSchritte"/>.</summary>
    private Rohbau? RohbauErstellen(Node3D ort, string datei, Transform3D lage, int nummer)
    {
        Rohbau? bau = null;
        foreach (var _ in RohbauSchritte(ort, datei, lage, nummer, false, b => bau = b)) { }
        return bau;
    }

    /// <summary>Baut den Rohbau in Schritten; <paramref name="fertig"/> bekommt ihn zum Schluss (null: kein Rohbau möglich).</summary>
    private IEnumerable<int> RohbauSchritte(Node3D ort, string datei, Transform3D lage, int nummer, bool verteilt, Action<Rohbau?> fertig)
    {
        var beginn = Time.GetTicksMsec();
        if (verteilt)
            foreach (var schritt in ModelleLadenSchritte(datei, "requisiten/baugeruest", "requisiten/s2_staub")) yield return schritt;
        var geladen = Time.GetTicksMsec();
        var uhr = Ladezeit.Uhr();
        if (Modell(datei) is not { } szene) { fertig(null); yield break; }
        Ladezeit.Dazu("Neubau: 1 Modell laden", uhr);
        uhr = Ladezeit.Uhr();
        var haus = szene.Instantiate<Node3D>();
        if (Wetterbild.Gebaeude(datei)) WetterbildMerken(haus); // Schmieden verschneien schon im Rohbau
        ort.AddChild(haus);
        haus.Transform = lage;
        Ladezeit.Dazu("Neubau: 2 Modell einsetzen", uhr);
        yield return 0;
        uhr = Ladezeit.Uhr();
        var shader = GD.Load<Shader>("res://assets/shader/fremd/bau.gdshader");
        var ebenen = Steinebenen.AusDatei(datei);
        var stoffe = new List<ShaderMaterial>();
        var haupt = new ShaderMaterial { Shader = shader };
        stoffe.Add(haupt);
        if (ebenen is { } e)
        {
            var trim = NeubauStoff(datei);
            foreach (var name in new[] { "albedo_tex", "normal_tex", "orm_tex", "ao_uv2_tex" })
                haupt.SetShaderParameter(name, trim.GetShaderParameter(name));
            haupt.SetShaderParameter("blatt", e.Ebene);
            haupt.SetShaderParameter("verdeckung", e.AoEbene);
        }
        var glas = (ShaderMaterial)haupt.Duplicate();
        glas.SetShaderParameter("glas", true);
        stoffe.Add(glas);
        Aabb? rahmen = null;
        var koerper = new List<(MeshInstance3D, Transform3D)>();
        var kronen = new List<(MeshInstance3D Teil, float Ab)>();
        foreach (var teil in haus.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
        {
            var name = teil.Name.ToString();
            teil.Visible = BauRohbau.StehtIn(datei, name);
            if (!teil.Visible) continue;
            if (ebenen == null && !Schmiedmodell.IstNeubau(datei)) teil.Mesh = Dachnetz(teil.Mesh, datei); // Dachreihen wie am fertigen Haus
            var lageTeil = ort.GlobalTransform.AffineInverse() * teil.GlobalTransform;
            if (BauRohbau.Gewaechs(name))
            {
                // Ein Baum wird nicht aufgeschnitten: Die ganze Krone kommt, sobald der Stamm hineinreicht.
                kronen.Add((teil, (lageTeil * teil.GetAabb()).Position.Y + KroneAb));
                continue;
            }
            koerper.Add((teil, lageTeil));
            var mass = lageTeil * teil.GetAabb();
            rahmen = rahmen?.Merge(mass) ?? mass;
            if (ebenen != null) teil.MaterialOverride = name == "Scheiben" ? glas : haupt;
            else
                for (int i = 0; i < teil.Mesh.GetSurfaceCount(); i++)
                {
                    var quelle = teil.Mesh.SurfaceGetMaterial(i) as BaseMaterial3D;
                    // Dieselben Texturen wie am fertigen Haus (Mauerwerk, Ziegel, Bretter); ohne eigene Struktur die Farbe des Modells.
                    if (_oberflaeche?.RohbauStoff(quelle) is { } gleich)
                    {
                        teil.SetSurfaceOverrideMaterial(i, gleich);
                        stoffe.Add(gleich);
                        continue;
                    }
                    var m = new ShaderMaterial { Shader = shader };
                    m.SetShaderParameter("einfach", true);
                    m.SetShaderParameter("grund", quelle?.AlbedoColor ?? new Color(0.61f, 0.45f, 0.31f));
                    if (quelle?.AlbedoTexture != null) m.SetShaderParameter("wand", quelle.AlbedoTexture);
                    teil.SetSurfaceOverrideMaterial(i, m);
                    stoffe.Add(m);
                }
        }
        Ladezeit.Dazu("Neubau: 3 Stoffe", uhr);
        if (rahmen is not { } box) { KnotenEntfernen(haus); fertig(null); yield break; }
        var vorlagen = koerper.ToDictionary(k => k.Item1, k => k.Item1.Mesh); // vor dem ersten Bild: noch ohne Kantendaten
        yield return 0;
        Rohbau? bau = null;
        foreach (var schritt in AufstellenSchritte(ort, haus, datei, box, nummer, stoffe, koerper, vorlagen, true, verteilt, b => bau = b)) yield return schritt;
        bau!.Kronen.AddRange(kronen);
        uhr = Ladezeit.Uhr();
        fertig(bau); // erst hier wird er sichtbar und gemeldet: nie ein halbes Haus
        KronenMelden(haus); // Laub oder kahle Äste wie am fertigen Haus (Stadtansicht.Natur.cs)
        _rohbauFlaechen.Add(bau);
        BueschelBereich(bau.Umfeld);
        Ladezeit.Dazu("Neubau: 8 Kronen und Büschel", uhr);
        if (verteilt) // zum Nachmessen, warum eine Baustelle erst spät dasteht
            GD.Print($"[bau] {datei}: sichtbar nach {Time.GetTicksMsec() - beginn} ms, davon Modelle laden {geladen - beginn} ms, Höhenfeld {_bauWarten.Feld} ms, Rechnung {_bauWarten.Rechnung} ms");
    }

    // Gerüst und Staub um ein Maß (im Raum von ort): für jeden Bau gleich, ob der Neubau wächst oder ein stehendes Haus umgebaut wird.
    // Der Neubau bekommt dazu Boden, Balken und Bauholz.
    // Godot-Objekte fasst nur der Hauptfaden an; die reine Rechnung (BauRohbau, BauStellen, BauStaub) läuft verteilt im Nebenfaden.
    private IEnumerable<int> AufstellenSchritte(Node3D ort, Node3D modell, string datei, Aabb box, int nummer, List<ShaderMaterial> stoffe,
        List<(MeshInstance3D Teil, Transform3D Lage)> koerper, Dictionary<MeshInstance3D, Mesh>? vorlagen, bool neubau, bool verteilt, Action<Rohbau> fertig)
    {
        var beginn = Time.GetTicksMsec();
        var mitte = box.GetCenter() with { Y = 0 };
        var h = box.End.Y;
        var x = box.Size.X + 0.45f;
        var z = box.Size.Z + 0.45f;
        var geruest = new Node3D { Position = mitte };
        ort.AddChild(geruest);
        var lagen = BauHoehe.Geruestlagen(datei, h);
        var uhr = Ladezeit.Uhr();
        if (koerper.Any(k => !IsInstanceValid(k.Teil))) yield break; // das Haus wurde inzwischen getauscht (verteilter Aufbau)
        var anzahl = new List<int>();
        var dreiecke = DreieckeAus(koerper.Select(k => (k.Teil, new Transform3D(Basis.Identity, -mitte) * k.Lage)), anzahl);
        Ladezeit.Dazu("Neubau: 4 Dreiecke", uhr);
        yield return 0;
        if (!IsInstanceValid(modell)) yield break;
        uhr = Ladezeit.Uhr();
        var (vornWeiter, linksWeiter) = GeruestWeiter(datei, geruest.GlobalTransform, x, z);
        Ladezeit.Dazu("Neubau: 4 Platz fürs Gerüst", uhr);
        yield return 0;
        if (!IsInstanceValid(modell)) yield break;
        uhr = Ladezeit.Uhr();
        var schluessel = (datei, dreiecke.Count, (int)MathF.Round(x * 100), (int)MathF.Round(z * 100), vornWeiter, linksWeiter);
        var geruestplan = _geruestplaene.GetValueOrDefault(schluessel);
        var umfeld = geruestplan is null ? Geruestumfeld(modell, new Transform3D(Basis.Identity, -mitte) * ort.GlobalTransform.AffineInverse()) : default;
        // Schilder, Ausleger und Aufzug zählen nicht als Wand, auch wenn sie zum Rohbau gehören.
        var schild = koerper.Select((k, i) => (Zahl: anzahl[i], Weg: BauGeruestPlan.IstSchild(k.Teil.Name.ToString()))).ToArray();
        Ladezeit.Dazu("Neubau: 4 Fenster und Türen fürs Gerüst", uhr);
        yield return 0;
        uhr = Ladezeit.Uhr();
        // Der Gerüstplan rechnet neben allem anderen her; beim Neubau braucht ihn erst der letzte Schritt.
        var rechnenPlan = Rechnen(verteilt, () =>
        {
            if (geruestplan is not null) return geruestplan;
            var wand = new List<BauRohbau.Dreieck>(dreiecke.Count);
            int von = 0;
            foreach (var (zahl, weg) in schild) { if (!weg) wand.AddRange(dreiecke.GetRange(von, zahl)); von += zahl; }
            return BauGeruestPlan.Planen(wand, umfeld.Schilder, umfeld.Oeffnungen, x, z, lagen, vornWeiter, linksWeiter);
        });
        var rechnenFeld = Rechnen(verteilt, () => HoehenfeldAus(dreiecke, x, z));
        var warten = Time.GetTicksMsec();
        while (!rechnenFeld.IsCompleted || !neubau && !rechnenPlan.IsCompleted) yield return 1;
        _bauWarten.Feld = Time.GetTicksMsec() - warten;
        var feld = rechnenFeld.GetAwaiter().GetResult();
        Ladezeit.Dazu("Neubau: 4 Höhenfeld", uhr);
        yield return 0;
        // Wo das Haus hinter der Gerüstlinie wie hoch steht: Grundlage der Arbeitsstellen.
        var seiten = Enumerable.Range(0, 4).Select(i => BauGeruest.Seite(lagen, i, (f, stelle) =>
        {
            var platz = BauStellen.Nach[i] * ((i % 2 == 0 ? z : x) / 2) + System.Numerics.Vector3.Cross(System.Numerics.Vector3.UnitY, BauStellen.Nach[i]) * ((-3 + 2 * f + stelle) * (i % 2 == 0 ? x : z) / 8);
            return BauStaub.RandHoehe(feld, platz.X, platz.Z);
        })).ToArray();
        var bekannt = _spaeter.GetValueOrDefault(datei); // einmal je Modell: Die Dreiecke eines Modells sind auf jedem Grundstück dieselben
        var rechnung = Rechnen(verteilt, () =>
        {
            if (!neubau)
                return (Boden: new(), Holz: new List<BauRohbau.Holz>(), Schaechte: new(), Maske: Array.Empty<bool>(),
                    Stellen: BauStellen.Lesen(dreiecke, feld, x, z, h, lagen, seiten, new List<BauRohbau.Holz>(), neubau, rechnenPlan.GetAwaiter().GetResult().Belaege));
            // Voneinander unabhängige Teile gleichzeitig (alles liest nur die Dreiecke und das Höhenfeld): die Baustelle steht früher da
            List<(float X, float Z, float Breite, float Tiefe)> boden = new();
            List<BauRohbau.Holz> schaechte = new(), balken = new(), bauholz = new();
            var maske = Array.Empty<bool>();
            float unten = 0;
            Arbeitsstelle[] stellen = Array.Empty<Arbeitsstelle>();
            Parallel.Invoke(
                () => boden = BauRohbau.Boden(dreiecke, feld, x, z, lagen[0]),
                () => { unten = BauRohbau.Bodenhoehe(dreiecke, feld, lagen[0]); schaechte = BauRohbau.Schaechte(dreiecke, feld, unten); });
            Parallel.Invoke(
                () => maske = bekannt is not null && bekannt.Length == dreiecke.Count ? bekannt : BauRohbau.Spaeter(dreiecke, feld, schaechte),
                () => balken = BauRohbau.Balken(dreiecke, feld, x, z, h, lagen),
                () =>
                {
                    bauholz = BauRohbau.Bauholz(dreiecke, boden, nummer, unten, schaechte);
                    stellen = BauStellen.Lesen(dreiecke, feld, x, z, h, lagen, seiten, bauholz, neubau);
                });
            return (Boden: boden, Holz: bauholz.Concat(balken).OrderBy(q => q.Ab).ToList(), Schaechte: schaechte, Maske: maske, Stellen: stellen);
        });
        warten = Time.GetTicksMsec();
        while (!rechnung.IsCompleted || !rechnenPlan.IsCompleted) yield return 1;
        _bauWarten.Rechnung = Time.GetTicksMsec() - warten;
        var r = rechnung.GetAwaiter().GetResult();
        uhr = Ladezeit.Uhr();
        if (neubau) _spaeter[datei] = r.Maske;
        var teile = neubau ? RohbauteileBauen(ort, datei, mitte, r.Boden, r.Holz, r.Schaechte, r.Maske, stoffe, koerper, vorlagen!) : null;
        Ladezeit.Dazu("Neubau: 6 Boden, Holz, Rohbauteile", uhr);
        yield return 0;
        uhr = Ladezeit.Uhr();
        var plan = _geruestplaene[schluessel] = rechnenPlan.GetAwaiter().GetResult();
        var holz = GeruestBauen(geruest, x, z, plan);
        Ladezeit.Dazu("Neubau: 5 Gerüst", uhr);
        yield return 0;
        uhr = Ladezeit.Uhr();
        // Nach Gras und anderem Durchsichtigen zeichnen: Sonst malt das Gras seine Halme über den Staub (Runde 10).
        var wolke = new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/shader/baustaub.gdshader"), RenderPriority = 20 };
        wolke.SetShaderParameter("muster", StaubMuster);
        var staub = ArbeitsstaubBauen(Modell("requisiten/s2_staub")!, ort, mitte, wolke, x, z, h, r.Stellen, nummer, neubau, feld, Enumerable.Range(0, 4).Select(i => plan.Zellen(i, i % 2 == 0 ? x : z)).ToArray());
        Ladezeit.Dazu("Neubau: 7 Baustellen und Staub", uhr);
        while (verteilt && Time.GetTicksMsec() - beginn < BauWartenMs) yield return 1; // der Hammerschlag ist noch im Bild
        fertig(new Rohbau(ort, holz, staub, h, stoffe, wolke, new Vector2(x, z), mitte, teile));
    }

    // S2-24: Wo rückt die Gerüstlinie hinaus? Vorn und links für sich, nur wenn der ganze Streifen davor am Platz frei ist (BauFreiraum.cs).
    private (bool Vorn, bool Links) GeruestWeiter(string datei, Transform3D lage, float x, float z)
    {
        const float nah = 40;
        var mitte = new Vector2(lage.Origin.X, lage.Origin.Z);
        var hindernisse = BauHindernisse(mitte, nah);
        // Gärten und Höfe der Restflächen. Auf Bauland weichen sie dem Haus (Stadtansicht.Bauland.cs), auch wenn das gleich erst geschieht.
        // Weicht einer nur, solange nebenan gebaut wird, zählt er mit: Danach kommt er wieder, und nach dem Laden steht er noch da.
        var belegt = BaulandSperren(false);
        belegt.Add(new(mitte.X, mitte.Y, lage.Basis.GetEuler().Y, x / 2, z / 2));
        var geraeumt = new List<Rect2>();
        foreach (var (kennung, kaesten) in _fuellFlaechen)
            foreach (var (kasten, teile) in kaesten)
            {
                var (kx, kz) = ((float)kasten.Mitte.X, (float)kasten.Mitte.Z);
                if (teile.Count == 0 || new Vector2(kx, kz).DistanceTo(mitte) > nah) continue;
                var halb = new Vector2(kasten.Breite, kasten.Tiefe) * (float)Restflaechenfuellung.Raster / 2;
                if (kennung.StartsWith("BL_", StringComparison.Ordinal) && Baulandbelegung.Belegt(kasten, belegt)) geraeumt.Add(new Rect2(new Vector2(kx, kz) - halb, halb * 2));
                else if (_fuellFrei is not { } frei || !Restflaechenfuellung.Bebaut(kasten, frei)) hindernisse.Add(("Garten", BauFreiraum.Um(kx, kz, 1, 0, 0, 1, halb.X, halb.Y)));
            }
        // Bäume, Zäune, Stände: dieselben kleinen Hindernisse wie für die Passanten
        if (_egoKleineZahl == 0) EgoKleineLesen();
        foreach (var h in _egoGitter.Values.SelectMany(l => l).Concat(_egoGross))
            if (!geraeumt.Any(g => g.HasPoint(h.Mitte))) HindernisDazu(hindernisse, "Hindernis", h, mitte, nah);

        string? ImWeg(int seite)
        {
            var streifen = BauFreiraum.Streifen(seite, (mitte.X, mitte.Y), (lage.Basis.X.X, lage.Basis.X.Z), (lage.Basis.Z.X, lage.Basis.Z.Z), x, z, BauGeruestPlan.Weiter);
            return BauFreiraum.ImWeg(streifen, (mitte.X, mitte.Y), hindernisse.Where(h => seite == 3 || h.Art != "Nachbargerüst"))
                ?? (BauFreiraum.AmHang(streifen, lage.Origin.Y, (px, pz) => FussHoehe((float)px, (float)pz, false)) ? "Hang" : null);
        }
        var (vorn, links) = (ImWeg(0), ImWeg(3));
        GD.Print($"[bau] {datei}: Gerüst vorn {vorn ?? "weiter"}, links {links ?? "weiter"}");
        return (vorn is null, links is null);
    }

    // Was um eine Stelle im Weg stehen kann – Nachbarn, Nachbargerüste, Kartenbauten, Wege und Fluss, Mauern –, für das Gerüst (GeruestWeiter)
    // und das Tor im Hofzaun (Stadtansicht.Hoefe.cs); nah: so weit um mitte wird gesucht.
    private List<(string Art, KernRechteck Flaeche)> BauHindernisse(Vector2 mitte, float nah)
    {
        var hindernisse = new List<(string Art, KernRechteck Flaeche)>();
        void Haus(Vector2 ort, float drehung, Vector2 halb, string art = "Nachbar")
        {
            if (ort.DistanceTo(mitte) > nah + halb.Length()) return;
            var (c, s) = (Mathf.Cos(drehung), Mathf.Sin(drehung));
            hindernisse.Add((art, BauFreiraum.Um(ort.X, ort.Y, c, -s, s, c, halb.X, halb.Y)));
        }
        foreach (var (ort, drehung, halb) in GrasSperrflaechen(false)) Haus(ort, drehung, halb);
        // Vor einem Haus nebenan kann ebenso ein Gerüst weiter draußen stehen. Sein Platz bleibt links immer frei, auch wenn dort gerade nicht gebaut wird:
        // So hängt zwischen bebauten Grundstücken nichts davon ab, welche von zwei Baustellen zuerst kam (und nach dem Laden zuerst entsteht).
        // Vorn zählt er nicht: Dort bleibt jedes Gerüst mindestens 0,5 m im eigenen Grundstück.
        if (_simulation?.Wirtschaft is { } w && w.Bauen.IstAktiv)
            foreach (var f in w.Bauen.Grundstuecke.Where(g => g.Zustand != Reichsgilde.Core.Bauen.Bauzustand.Bauplatz).Select(w.Bauen.Flaeche))
                Haus(new((float)f.X, (float)f.Z), DrehungY(f), new Vector2((float)f.Breite, (float)f.Tiefe) / 2 + Vector2.One * BauGeruestPlan.Weiter, "Nachbargerüst");
        if (_karte is { } karte)
        {
            foreach (var g in GrasHindernisse(karte.Gebaeude.Where(g => g.Art is not (Bausteinart.Werkstattplatz or Bausteinart.Wohnhausplatz or Bausteinart.Einwohnerplatz))))
                Haus(new((float)g.X, (float)g.Z), Mathf.DegToRad((float)g.Drehung), new((float)g.HalbX, (float)g.HalbZ));
            foreach (var (linie, breite) in karte.Wege.Where(w => w.Linie.Count >= 2).Select(w => (w.Verlauf, w.BreiteWirksam)).Concat(Naturfreiraum.Flussstuecke(karte.Gelaendeform.Wasser)))
                for (var i = 0; i + 1 < linie.Count; i++)
                {
                    var (a, b) = (new Vector2((float)linie[i][0], (float)linie[i][1]), new Vector2((float)linie[i + 1][0], (float)linie[i + 1][1]));
                    if (Geometry2D.GetClosestPointToSegment(mitte, a, b).DistanceTo(mitte) < nah) hindernisse.Add(("Weg", BauFreiraum.Strecke(a.X, a.Y, b.X, b.Y, breite / 2)));
                }
        }
        foreach (var m in _egoMauern) HindernisDazu(hindernisse, "Mauer", m, mitte, nah);
        return hindernisse;
    }

    private static void HindernisDazu(List<(string Art, KernRechteck Flaeche)> liste, string art, EgoHindernis h, Vector2 mitte, float nah)
    {
        if (h.Mitte.DistanceTo(mitte) < nah + Mathf.Max(h.Hx, h.Hz)) liste.Add((art, BauFreiraum.Um(h.Mitte.X, h.Mitte.Y, h.AchseX.X, h.AchseX.Y, h.AchseZ.X, h.AchseZ.Y, h.Hx, h.Hz)));
    }

    private (ulong Feld, ulong Rechnung) _bauWarten; // wie lange der letzte Aufbau auf den Nebenfaden gewartet hat

    private static Task<T> Rechnen<T>(bool verteilt, Func<T> arbeit) => verteilt ? Task.Run(arbeit) : Task.FromResult(arbeit());

    // Bodenfester dunkler Boden unter dem Haus (nicht unter dem Hof), Bauholz darauf und einzelne Balken, die auf den Wänden liegen.
    // So ist der offene Rohbau kein leerer Kasten und zeigt keine Platte. Zwei MultiMeshes mit demselben Quader.
    private Rohbauteile RohbauteileBauen(Node3D ort, string datei, Vector3 mitte, List<(float X, float Z, float Breite, float Tiefe)> boden, List<BauRohbau.Holz> holz,
        List<BauRohbau.Holz> schaechte, bool[] maske, List<ShaderMaterial> stoffe, List<(MeshInstance3D Teil, Transform3D Lage)> koerper,
        Dictionary<MeshInstance3D, Mesh> vorlagen)
    {
        var wurzel = new Node3D { Name = "Rohbauteile", Position = mitte };
        ort.AddChild(wurzel);
        (MultiMeshInstance3D Knoten, MultiMesh Netz) Quaderfeld(string name, List<BauRohbau.Holz> teile, Material stoff)
        {
            var netz = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = new BoxMesh(), InstanceCount = teile.Count };
            for (int i = 0; i < teile.Count; i++)
            {
                var (m, g, _) = teile[i];
                netz.SetInstanceTransform(i, new Transform3D(Basis.FromScale(new Vector3(g.X, g.Y, g.Z)), new Vector3(m.X, m.Y, m.Z)));
            }
            var knoten = new MultiMeshInstance3D { Name = name, Multimesh = netz, MaterialOverride = stoff };
            wurzel.AddChild(knoten);
            return (knoten, netz);
        }
        var platte = Quaderfeld("Boden", boden.Select(s => new BauRohbau.Holz(new(s.X, 0.07f, s.Z), new(s.Breite, 0.14f, s.Tiefe), 0)).ToList(), Stoff(new Color(0.19f, 0.16f, 0.13f)));
        var hoelzer = Quaderfeld("Bauholz", holz, Stoff(new Color(0.40f, 0.27f, 0.15f)));
        if (schaechte.Count > 0)
        {
            // Der gemauerte Schacht unter dem Schornstein wächst mit dem Haus: gleicher Schnitt, darum bei den Stoffen des Rohbaus.
            var stein = new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/shader/fremd/bau.gdshader") };
            stein.SetShaderParameter("einfach", true);
            stein.SetShaderParameter("grund", new Color(0.42f, 0.40f, 0.37f));
            stoffe.Add(stein);
            Quaderfeld("Schornsteinschacht", schaechte, stein);
        }
        var blattwerk = new List<(MeshInstance3D Teil, float Ab)>();
        var netze = OffeneNetze(datei, koerper, vorlagen, maske, blattwerk, ort.GlobalPosition);
        return new Rohbauteile(wurzel, platte.Knoten, hoelzer.Netz, holz.Select(q => q.Ab).ToArray(), netze, blattwerk);
    }

    // ── Umbau eines stehenden Hauses ───────────────────────────────────────
    // Ausbau zur nächsten Stufe, Sanierung, Instandsetzung nach einem Brand und der Umbau einer Werkstatt: Das Haus bleibt ganz,
    // darum steht dasselbe Gerüst bis zum Dach und derselbe Staub oben an der Dachkante (Rohbau bei Anteil DachFertig).
    private readonly Dictionary<Node3D, (Node3D Ort, Rohbau? Bau)> _umbauten = new(); // Bau null: das Gerüst entsteht noch
    private static readonly string[] KeinUmbauMass = { "Geruest", "Leerstand", "Fahne", "Wappen", "Arbeit" };

    private void UmbauSetzen(Node3D modell, string datei, bool an, int nummer, bool verteilt = false)
    {
        if (!S2Aktiv) return;
        if (_umbauten.TryGetValue(modell, out var vorhanden))
        {
            if (an && IsInstanceValid(vorhanden.Ort)) return;
            if (IsInstanceValid(vorhanden.Ort)) vorhanden.Ort.QueueFree();
            _umbauten.Remove(modell);
        }
        if (!an || modell.GetParent() is not Node3D eltern) return;
        var ort = new Node3D { Name = "Umbau", Transform = modell.Transform };
        eltern.AddChild(ort);
        Aabb? rahmen = null;
        var koerper = new List<(MeshInstance3D, Transform3D)>();
        foreach (var teil in modell.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
        {
            if (!teil.IsVisibleInTree() || KeinUmbauMass.Contains(teil.Name.ToString()) || teil.Name.ToString().StartsWith("Verdraenger")) continue;
            var lageTeil = ort.GlobalTransform.AffineInverse() * teil.GlobalTransform;
            koerper.Add((teil, lageTeil));
            var mass = lageTeil * teil.GetAabb();
            rahmen = rahmen?.Merge(mass) ?? mass;
        }
        if (rahmen is not { } box) { ort.QueueFree(); return; }
        _umbauten[modell] = (ort, null);
        if (verteilt) ort.Visible = false;
        var schritte = AufstellenSchritte(ort, modell, datei, box, nummer, new List<ShaderMaterial>(), koerper, null, false, verteilt, bau =>
        {
            _umbauten[modell] = (ort, bau);
            ort.Visible = true;
        });
        BauArbeit(ort, schritte, verteilt);
    }

    // Jedes Bild: Staub und Arbeitszeit der Umbauten (die Gerüste selbst stehen fest).
    private void UmbautenAktualisieren()
    {
        if (_umbauten.Count == 0 || _simulation?.Wirtschaft is not { } w) return;
        var schicht = Bauschicht(w);
        foreach (var modell in _umbauten.Keys.ToList())
        {
            var (ort, bau) = _umbauten[modell];
            if (!IsInstanceValid(modell) || !IsInstanceValid(ort))
            {
                if (bau is null && IsInstanceValid(ort)) ort.QueueFree(); // das Gerüst war noch im Aufbau
                _umbauten.Remove(modell);
                continue;
            }
            if (bau is not null && ort.IsVisibleInTree()) BaustelleSetzen(bau, BauHoehe.DachFertig, schicht);
        }
    }

    // Wind in der Welt, Länge = Stärke (0 bis 1): treibt den Baustaub.
    private Vector3 StaubWind => new Vector3(_windRichtung.X, 0, _windRichtung.Y) * _wetter.Wind;

    // Außerhalb des Bildes und in der Raumansicht ruht eine Baustelle; sie hängt nur am Baufortschritt und stimmt beim nächsten Blick sofort wieder.
    private void BaustelleSetzen(Rohbau bau, float anteil, (bool Arbeit, bool Stauben) schicht)
    {
        if (ImBild(ToLocal(bau.Kugelmitte), bau.Kugelradius)) bau.Setzen(anteil, StaubDaemmerung, schicht.Arbeit, schicht.Stauben, _staubZeit, StaubWind, _kamera.Size);
    }

    // Wird gerade gebaut, und wird auch in zehn Spielminuten noch gebaut (dann darf neuer Staub entstehen)? Bei hohem Tempo reicht der Blick
    // so weit voraus, dass der Staub auch dann vor Feierabend ausblendet (3 s, siehe Rohbau.Setzen).
    private (bool Arbeit, bool Stauben) Bauschicht(Reichsgilde.Core.Wirtschaft.Stadtwirtschaft w)
    {
        var zeit = _simulation!.Zeit;
        bool arbeit = w.IstArbeitszeit(zeit);
        return (arbeit, arbeit && w.IstArbeitszeit(new Reichsgilde.Core.Zeit.Spielzeit(zeit.VergangeneMinuten + Math.Max(10, (int)Math.Ceiling(_simulation.Takt.TicksProSekunde * 3.5)))));
    }

    // Prüfhilfe für Klicktests, nur aus einem Aufnahmeskript aufzurufen (docs/STARTOPTIONEN.md, bei --s2): ein Gebäude am Blickpunkt in einem
    // festen Bauzustand, ohne Eingriff in die Simulation. umbau: das Haus steht ganz und wird umgebaut. nummer: Baustellennummer (Saat des Staubs).
    // stunde: Tageszeit des Lichts; gearbeitet wird von 8 bis 20 Uhr.
    // S2ProbeStufe: Ausbaustufe einer Werkstatt beim Umbau.
    public int S2ProbeStufe { get; set; } = 1;
    private (string Datei, bool Umbau, int Nummer, int Stufe, Node3D Ort, Rohbau? Bau)? _s2Probe;
    private float _s2Anteil;
    public void S2Probe(string datei, float anteil, bool umbau, int nummer, float stunde)
    {
        if (LichtUhrErzwungen != stunde) LichtUhrVorgeben(stunde);
        if (datei == "") datei = NeubauWohnhausForm(1, 2);
        int stufe = umbau ? S2ProbeStufe : 1;
        datei = Schmiedmodell.Aussen(datei, stufe, _schmiedAlt); // wie im Spiel: die Gießerei bzw. Schmiede mit ihren eigenen Regeln
        _s2Anteil = umbau ? BauHoehe.DachFertig : anteil;
        if (_s2Probe is not { } alt || alt.Datei != datei || alt.Umbau != umbau || alt.Nummer != nummer || alt.Stufe != stufe)
        {
            var stelle = _s2Probe?.Ort.Position ?? AufFundament(_kameraDrehung.Position with { Y = 0 }, 0, new Vector2(8, 10));
            if (_s2Probe is { } weg)
            {
                if (weg.Bau is { } b && !weg.Umbau) RohbauFreigeben(b);
                weg.Ort.QueueFree();
            }
            var ort = new Node3D { Position = stelle };
            AddChild(ort);
            Rohbau? bau = null;
            if (!umbau) bau = RohbauErstellen(ort, datei, Transform3D.Identity, nummer);
            else if (ModellEinsetzen(datei, ort, Vector3.Zero, new ModellZustand(Stufe: stufe, Besitzer: new Color(0.2f, 0.35f, 0.6f))) is { } instanz)
            {
                UmbauSetzen(instanz.Wurzel, datei, true, nummer);
                if (_umbauten.Remove(instanz.Wurzel, out var neu)) bau = neu.Bau; // die Probe setzt ihn selbst
            }
            _s2Probe = (datei, umbau, nummer, stufe, ort, bau);
        }
        S2ProbeSetzen();
    }

    private void S2ProbeSetzen()
    {
        bool arbeit = LichtUhrErzwungen is >= 8 and < 20;
        if (_s2Probe?.Bau is { } bau) BaustelleSetzen(bau, _s2Anteil, (arbeit, arbeit));
    }
}
