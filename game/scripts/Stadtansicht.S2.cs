using Godot;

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

    // Alle Hölzer einer Baustelle in einem MultiMesh: Die Teile des Sculta-Seitenteils sind derselbe Balken in verschiedener Lage.
    // Was zu sehen ist, entscheidet BauGeruest.Laenge.
    private sealed class Geruest(Node3D wurzel, MultiMesh netz, (Transform3D Lage, GeruestHolz Holz)[] hoelzer, float[] lagen, GeruestFeld[][] seiten)
    {
        public GeruestFeld[][] Seiten => seiten;
        private float[] _puffer = Array.Empty<float>();

        public void Setzen(float hoehe, bool neubau)
        {
            wurzel.Visible = hoehe > 0;
            if (hoehe <= 0) return;
            if (_puffer.Length == 0) _puffer = new float[netz.InstanceCount * 12];
            int n = 0;
            foreach (var (ort, holz) in hoelzer)
            {
                float laenge = BauGeruest.Laenge(holz, lagen, hoehe, neubau);
                if (laenge <= 0) continue;
                (holz.Art == Holzart.Pfosten ? ort.ScaledLocal(new Vector3(1, laenge / holz.Oberkante, 1)) : ort).InPuffer(_puffer, n++ * 12);
            }
            netz.Buffer = _puffer;
            netz.VisibleInstanceCount = n;
        }
    }

    // Eine Lage aus dem Sculta-Seitenteil wiederholen. Die fünf durchgehenden Pfosten bleiben je Seite einmal erhalten,
    // Balken, Bohlen und Handläufe werden je Feld zwischen zwei Pfosten geteilt. feldhoehe: Höhe des Hauses hinter einer Stelle des Umrisses;
    // über einem niedrigen Hausteil (Schiff neben dem Turm) endet das Gerüst mit der nächsten Lage.
    private Geruest GeruestBauen(Node3D geruest, float x, float z, float[] lagen, Func<float, float, float> feldhoehe)
    {
        var hoelzer = new List<(Transform3D, GeruestHolz)>();
        var seiten = new GeruestFeld[4][];
        var vorlage = Modell("requisiten/s2_geruest")!.Instantiate<Node3D>();
        var teile = vorlage.GetChildren().OfType<MeshInstance3D>().ToDictionary(t => t.Name.ToString());
        float Oberkante(MeshInstance3D teil) => (teil.Transform * teil.GetAabb()).End.Y;
        float handlauf = Oberkante(teile["b8"]);
        for (int i = 0; i < 4; i++)
        {
            var drehung = new Basis(Vector3.Up, i * Mathf.Pi / 2);
            var seite = new Transform3D(drehung, drehung.Z * (i % 2 == 0 ? z : x) * 0.5f) * new Transform3D(Basis.FromScale(new Vector3((i % 2 == 0 ? x : z) / 8, 1, 1)), Vector3.Zero);
            var felder = BauGeruest.Seite(lagen, i, (f, stelle) =>
            {
                var ort = seite * new Vector3(-3 + 2 * f + stelle, 0, 0);
                return feldhoehe(ort.X, ort.Z);
            });

            seiten[i] = felder;
            for (int p = 0; p < 5; p++)
            {
                var teil = teile[$"b{p}"];
                hoelzer.Add((seite * teil.Transform, BauGeruest.Pfosten(felder, p, Oberkante(teil))));
            }
            float unten = 0;
            for (int stock = 0; stock < lagen.Length; stock++)
            {
                float oben = lagen[stock], faktor = (oben - unten) / handlauf;
                var lage = new Transform3D(Basis.FromScale(new Vector3(1, faktor, 1)), Vector3.Up * unten);
                foreach (var (name, art) in new[] { ("b5", Holzart.Querbalken), ("b6", Holzart.Bohle), ("b7", Holzart.Bohle), ("b8", Holzart.Handlauf) })
                    for (int f = 0; f < 4; f++)
                    {
                        var viertel = new Transform3D(Basis.FromScale(new Vector3(0.25f, 1, 1)), new Vector3(-3 + 2 * f, 0, 0));
                        hoelzer.Add((seite * lage * viertel * teile[name].Transform, BauGeruest.Teil(felder[f], unten + Oberkante(teile[name]) * faktor, art, stock)));
                    }
                foreach (var name in new[] { "b21", "b25" })
                {
                    var teil = teile[name];
                    int f = Math.Clamp((int)MathF.Floor(((teil.Transform * teil.GetAabb()).GetCenter().X + 4) / 2), 0, 3);
                    hoelzer.Add((seite * lage * teil.Transform, BauGeruest.Teil(felder[f], unten + Oberkante(teil) * faktor, Holzart.Strebe, stock)));
                }
                unten = oben;
            }
        }
        var netz = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = teile["b0"].Mesh, InstanceCount = hoelzer.Count };
        netz.CustomAabb = new Aabb(new Vector3(-x / 2 - 1, 0, -z / 2 - 1), new Vector3(x + 2, lagen[^1] + 1, z + 2));
        geruest.AddChild(new MultiMeshInstance3D { Multimesh = netz, MaterialOverride = Stoff(new Color(0.46f, 0.30f, 0.16f)), Name = "Hoelzer" });
        vorlage.Free();
        return new Geruest(geruest, netz, hoelzer.ToArray(), lagen, seiten);
    }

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
        BauStaub.Hoehenfeld feld, GeruestFeld[][] seiten, Vector3 mass)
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
            BauHuelle.Lebende(_huelle, _quellen, seiten, schluessel, schnitt, anteil, mass.X, mass.Z, mass.Y, sekunden);
        }

        // Bei vollem Wind 1,2 m bis zum Ende des Lebens; die Hülle des Neubaus bleibt am Haus.
        private Vector3 Getrieben(in Staubwolken.Wolke w, Vector3 wind) => new Vector3(w.Ort.X, w.Ort.Y, w.Ort.Z) + wind * ((neubau ? 0.15f : 1.2f) * w.Flug.Alter);
    }

    private static Arbeitsstaub ArbeitsstaubBauen(PackedScene szene, Node3D ort, Vector3 mitte, ShaderMaterial stoff, float x, float z, float hoehe, Arbeitsstelle[] stellen, int nummer, bool neubau, BauStaub.Hoehenfeld feld, GeruestFeld[][] seiten)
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
        return new Arbeitsstaub(knoten, stoff, stellen, BauStaub.Schluessel(nummer, neubau), neubau, 2 * (x + z), feld, seiten, new Vector3(x, hoehe, z));
    }

    // Dreiecke des Modells im Raum der Baustelle (Ursprung in der Mitte des Gerüsts), je Netz in der Reihenfolge seiner Flächen.
    private static List<BauRohbau.Dreieck> DreieckeAus(IEnumerable<(MeshInstance3D Teil, Transform3D Lage)> teile)
    {
        var liste = new List<BauRohbau.Dreieck>();
        static System.Numerics.Vector3 V(Vector3 p) => new(p.X, p.Y, p.Z);
        foreach (var (teil, lage) in teile)
        {
            var ecken = teil.Mesh.GetFaces();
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
        float hoehe, float[] lagen, List<ShaderMaterial> stoffe, ShaderMaterial wolke,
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
        public void Setzen(float anteil, float daemmerung, bool arbeitszeit, bool stauben, double sekunden, Vector3 wind)
        {
            // Springt der Fortschritt (Aufnahme, Laden), suchen sich die laufenden Schläge neue Stellen.
            if (anteil < _zuletzt || Math.Abs(anteil - _zuletzt) > 0.04f) staub.NeuBeginnen();
            float ziel = stauben && anteil < 1 ? 1 : 0;
            // Zum ersten Mal oder wieder im Bild (dort ruht die Baustelle, siehe BaustelleSetzen): gleich im richtigen Zustand.
            _schicht = _schicht < 0 || sekunden - _schichtZeit > 1 ? ziel : Mathf.MoveToward(_schicht, ziel, (float)Math.Min((sekunden - _schichtZeit) / 3, 0.1));
            if (!arbeitszeit) _schicht = 0;
            _schichtZeit = sekunden;
            BauSetzen(anteil, daemmerung);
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
            geruest.Setzen(BauHoehe.GeruestHoehe(anteil, hoehe, lagen), Neubau);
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
            foreach (var schritt in ModelleLadenSchritte(datei, "requisiten/s2_geruest", "requisiten/s2_staub")) yield return schritt;
        var geladen = Time.GetTicksMsec();
        var uhr = Ladezeit.Uhr();
        if (Modell(datei) is not { } szene) { fertig(null); yield break; }
        Ladezeit.Dazu("Neubau: 1 Modell laden", uhr);
        uhr = Ladezeit.Uhr();
        var haus = szene.Instantiate<Node3D>();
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
        foreach (var schritt in AufstellenSchritte(ort, datei, box, nummer, stoffe, koerper, vorlagen, true, verteilt, b => bau = b)) yield return schritt;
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
    private IEnumerable<int> AufstellenSchritte(Node3D ort, string datei, Aabb box, int nummer, List<ShaderMaterial> stoffe,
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
        var dreiecke = DreieckeAus(koerper.Select(k => (k.Teil, new Transform3D(Basis.Identity, -mitte) * k.Lage))).ToList();
        yield return 0;
        var rechnenFeld = Rechnen(verteilt, () => HoehenfeldAus(dreiecke, x, z));
        var warten = Time.GetTicksMsec();
        while (!rechnenFeld.IsCompleted) yield return 1;
        _bauWarten.Feld = Time.GetTicksMsec() - warten;
        var feld = rechnenFeld.GetAwaiter().GetResult();
        Ladezeit.Dazu("Neubau: 4 Dreiecke und Höhenfeld", uhr);
        uhr = Ladezeit.Uhr();
        var holz = GeruestBauen(geruest, x, z, lagen, (px, pz) => BauStaub.RandHoehe(feld, px, pz));
        Ladezeit.Dazu("Neubau: 5 Gerüst", uhr);
        yield return 0;
        var seiten = holz.Seiten;
        var bekannt = _spaeter.GetValueOrDefault(datei); // einmal je Modell: Die Dreiecke eines Modells sind auf jedem Grundstück dieselben
        var rechnung = Rechnen(verteilt, () =>
        {
            if (!neubau)
                return (Boden: new(), Holz: new List<BauRohbau.Holz>(), Schaechte: new(), Maske: Array.Empty<bool>(),
                    Stellen: BauStellen.Lesen(dreiecke, feld, x, z, h, lagen, seiten, new List<BauRohbau.Holz>(), neubau));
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
        while (!rechnung.IsCompleted) yield return 1;
        _bauWarten.Rechnung = Time.GetTicksMsec() - warten;
        var r = rechnung.GetAwaiter().GetResult();
        uhr = Ladezeit.Uhr();
        if (neubau) _spaeter[datei] = r.Maske;
        var teile = neubau ? RohbauteileBauen(ort, datei, mitte, r.Boden, r.Holz, r.Schaechte, r.Maske, stoffe, koerper, vorlagen!) : null;
        Ladezeit.Dazu("Neubau: 6 Boden, Holz, Rohbauteile", uhr);
        yield return 0;
        uhr = Ladezeit.Uhr();
        // Nach Gras und anderem Durchsichtigen zeichnen: Sonst malt das Gras seine Halme über den Staub (Runde 10).
        var wolke = new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/shader/baustaub.gdshader"), RenderPriority = 20 };
        wolke.SetShaderParameter("muster", StaubMuster);
        var staub = ArbeitsstaubBauen(Modell("requisiten/s2_staub")!, ort, mitte, wolke, x, z, h, r.Stellen, nummer, neubau, feld, holz.Seiten);
        Ladezeit.Dazu("Neubau: 7 Baustellen und Staub", uhr);
        while (verteilt && Time.GetTicksMsec() - beginn < BauWartenMs) yield return 1; // der Hammerschlag ist noch im Bild
        fertig(new Rohbau(ort, holz, staub, h, lagen, stoffe, wolke, new Vector2(x, z), mitte, teile));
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
        var schritte = AufstellenSchritte(ort, datei, box, nummer, new List<ShaderMaterial>(), koerper, null, false, verteilt, bau =>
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
        if (ImBild(ToLocal(bau.Kugelmitte), bau.Kugelradius)) bau.Setzen(anteil, StaubDaemmerung, schicht.Arbeit, schicht.Stauben, _staubZeit, StaubWind);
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
    private (string Datei, bool Umbau, int Nummer, Node3D Ort, Rohbau? Bau)? _s2Probe;
    private float _s2Anteil;
    public void S2Probe(string datei, float anteil, bool umbau, int nummer, float stunde)
    {
        if (LichtUhrErzwungen != stunde) LichtUhrVorgeben(stunde);
        if (datei == "") datei = NeubauWohnhausForm(1, 2);
        _s2Anteil = umbau ? BauHoehe.DachFertig : anteil;
        if (_s2Probe is not { } alt || alt.Datei != datei || alt.Umbau != umbau || alt.Nummer != nummer)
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
            else if (ModellEinsetzen(datei, ort, Vector3.Zero, new ModellZustand(Stufe: 1, Besitzer: new Color(0.2f, 0.35f, 0.6f))) is { } instanz)
            {
                UmbauSetzen(instanz.Wurzel, datei, true, nummer);
                if (_umbauten.Remove(instanz.Wurzel, out var neu)) bau = neu.Bau; // die Probe setzt ihn selbst
            }
            _s2Probe = (datei, umbau, nummer, ort, bau);
        }
        S2ProbeSetzen();
    }

    private void S2ProbeSetzen()
    {
        bool arbeit = LichtUhrErzwungen is >= 8 and < 20;
        if (_s2Probe?.Bau is { } bau) BaustelleSetzen(bau, _s2Anteil, (arbeit, arbeit));
    }
}
