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

    // Stufe für Zahl und Größe der Wolken (BauStaub.Groesse): 0 Niedrig, 1 Mittel, 2 Hoch (auch Eigene), 3 Ultra.
    // Gemerkt, weil jede Baustelle sie in jedem Bild liest; GrafikNachfuehren vergisst sie bei jeder Änderung.
    private static int? _s2Stufe;
    private static int S2Stufe => _s2Stufe ??= Fenster.AktuelleVoreinstellung switch
    {
        Voreinstellung.Niedrig => 0, Voreinstellung.Mittel => 1, Voreinstellung.Ultra => 3, _ => 2
    };

    // Alle Hölzer einer Baustelle in einem MultiMesh: Die Teile des Sculta-Seitenteils sind derselbe Balken in verschiedener Lage.
    // Was zu sehen ist, entscheidet BauGeruest.Laenge.
    private sealed class Geruest(Node3D wurzel, MultiMesh netz, (Transform3D Lage, GeruestHolz Holz)[] hoelzer, float[] lagen)
    {
        private float[] _puffer = Array.Empty<float>();

        public void Setzen(float hoehe, float deckung, bool neubau)
        {
            wurzel.Visible = hoehe > 0;
            if (hoehe <= 0) return;
            if (_puffer.Length == 0) _puffer = new float[netz.InstanceCount * 12];
            int n = 0;
            foreach (var (ort, holz) in hoelzer)
            {
                float laenge = BauGeruest.Laenge(holz, lagen[holz.Stock], hoehe, deckung, neubau);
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
        var vorlage = Modell("requisiten/s2_geruest")!.Instantiate<Node3D>();
        var teile = vorlage.GetChildren().OfType<MeshInstance3D>().ToDictionary(t => t.Name.ToString());
        float Oberkante(MeshInstance3D teil) => (teil.Transform * teil.GetAabb()).End.Y;
        float handlauf = Oberkante(teile["b8"]);
        float Stockwerk(float haus) => lagen.FirstOrDefault(l => l >= haus - 0.8f, lagen[^1]);
        for (int i = 0; i < 4; i++)
        {
            var drehung = new Basis(Vector3.Up, i * Mathf.Pi / 2);
            var seite = new Transform3D(drehung, drehung.Z * (i % 2 == 0 ? z : x) * 0.5f) * new Transform3D(Basis.FromScale(new Vector3((i % 2 == 0 ? x : z) / 8, 1, 1)), Vector3.Zero);
            float[] felder = new float[4], haus = new float[4], traegt = new float[4];
            for (int f = 0; f < 4; f++)
            {
                // Drei Stellen je Feld: das Gerüst richtet sich nach der höchsten, die Deckung durch Staub nach der niedrigsten.
                var stellen = new[] { -4f, -3f, -2f }.Select(s => seite * new Vector3(s + 2 * f, 0, 0)).Select(s => feldhoehe(s.X, s.Z)).ToArray();
                felder[f] = Stockwerk(stellen[1]);
                haus[f] = stellen.Min();
                traegt[f] = BauGeruest.Oberste(lagen, felder[f], haus[f]);
            }

            for (int p = 0; p < 5; p++)
            {
                var teil = teile[$"b{p}"];
                float feld = Math.Max(felder[Math.Max(p - 1, 0)], felder[Math.Min(p, 3)]);
                float dahinter = Math.Min(haus[Math.Max(p - 1, 0)], haus[Math.Min(p, 3)]);
                float oberste = Math.Max(traegt[Math.Max(p - 1, 0)], traegt[Math.Min(p, 3)]);
                hoelzer.Add((seite * teil.Transform, new(Oberkante(teil), Holzart.Pfosten, 0, feld, dahinter, oberste, ((i * 5 + p) * 7 % 11) / 10f)));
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
                        hoelzer.Add((seite * lage * viertel * teile[name].Transform, new(unten + Oberkante(teile[name]) * faktor, art, stock, felder[f], haus[f], traegt[f], 0)));
                    }
                foreach (var name in new[] { "b21", "b25" })
                {
                    var teil = teile[name];
                    int f = Math.Clamp((int)MathF.Floor(((teil.Transform * teil.GetAabb()).GetCenter().X + 4) / 2), 0, 3);
                    hoelzer.Add((seite * lage * teil.Transform, new(unten + Oberkante(teil) * faktor, Holzart.Strebe, stock, felder[f], haus[f], traegt[f], 0)));
                }
                unten = oben;
            }
        }
        var netz = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = teile["b0"].Mesh, InstanceCount = hoelzer.Count };
        netz.CustomAabb = new Aabb(new Vector3(-x / 2 - 1, 0, -z / 2 - 1), new Vector3(x + 2, lagen[^1] + 1, z + 2));
        geruest.AddChild(new MultiMeshInstance3D { Multimesh = netz, MaterialOverride = Stoff(new Color(0.46f, 0.30f, 0.16f)), Name = "Hoelzer" });
        vorlage.Free();
        return new Geruest(geruest, netz, hoelzer.ToArray(), lagen);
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

    // Der Staub einer Baustelle: ein MultiMesh mit allen Quellwolken und neuen Stößen, nach Blickrichtung sortiert, leere ausgelassen.
    private sealed class Staubhuelle(MultiMeshInstance3D knoten, ShaderMaterial stoff, BauStaub.Quelle[] quellen, BauStaub.Hoehenfeld feld,
        int nummer, Vector2 mass, int stufe, bool neubau)
    {
        public int Stufe => stufe;
        public void Entfernen() => knoten.QueueFree();

        private readonly (int Runde, Vector3 Ort)[] _stoesse = Enumerable.Repeat((int.MinValue, Vector3.Zero), BauStaub.Stoesse(mass.X, mass.Y, stufe)).ToArray();
        private readonly int _platz = quellen.Length * BauStaub.Glieder + BauStaub.Stoesse(mass.X, mass.Y, stufe);
        private float[] _puffer = Array.Empty<float>(), _roh = Array.Empty<float>(), _tiefe = Array.Empty<float>();
        private int[] _folge = Array.Empty<int>();

        public void NeuBeginnen() => Array.Fill(_stoesse, (int.MinValue, Vector3.Zero));

        // Geburtsort eines Stoßes: eine Stelle des Hauses, die der Schnitt gerade erreicht hat. Danach bleibt er dort.
        private Vector3 StossOrt(int platz, double sekunden, float schnitt)
        {
            var ort = Vector3.Zero;
            for (int v = 0; v < 10; v++)
            {
                var f = BauStaub.Stoss(nummer, platz, sekunden, stufe, v);
                float x = f.X * mass.X * 0.48f, z = f.Z * mass.Y * 0.48f;
                float haus = feld.Mittel(x, z, 0.8f);
                ort = new Vector3(x, Math.Min(schnitt, haus), z);
                if (haus > schnitt - 0.4f) break;
            }
            return ort;
        }

        public void Setzen(float schnitt, float anteil, float hoehe, float staerke, double sekunden, Vector3 blick)
        {
            knoten.Visible = staerke > 0.01f;
            if (!knoten.Visible) return;
            if (_puffer.Length == 0)
            {
                _puffer = new float[_platz * 16];
                _roh = new float[_platz * 16];
                _tiefe = new float[_platz];
                _folge = new int[_platz];
            }
            int n = 0;
            void Wolke(in BauStaub.Flug f, float x, float y, float z, float deckung)
            {
                if (deckung < 0.015f) return;
                float w = f.Drehung * Mathf.Tau, c = MathF.Cos(w), s = MathF.Sin(w);
                float rx = f.Radius * 1.15f, ry = f.Radius * (0.86f + 0.2f * f.Drehung), rz = f.Radius * 1.02f;
                var p = _roh.AsSpan(n * 16, 16);
                p[0] = c * rx; p[1] = 0; p[2] = s * rz; p[3] = x;
                p[4] = 0; p[5] = ry; p[6] = 0; p[7] = y;
                p[8] = -s * rx; p[9] = 0; p[10] = c * rz; p[11] = z;
                p[12] = deckung; p[13] = f.Hell; p[14] = f.Drehung; p[15] = 0;
                _folge[n] = n;
                _tiefe[n++] = x * blick.X + y * blick.Y + z * blick.Z;
            }
            for (int i = 0; i < quellen.Length; i++)
            {
                ref readonly var q = ref quellen[i];
                // Ein Umbau zeigt das ganze Haus: nur einzelne Staubgruppen am Gerüst, keine Hülle.
                if (!neubau && (q.Art == BauStaub.Art.Innen || i % 3 == 1)) continue;
                float wach = BauStaub.Staerke(q, schnitt) * BauStaub.Verfliegen(q.Y, anteil, hoehe) * staerke;
                if (wach < 0.015f) continue;
                for (int g = 0; g < BauStaub.Glieder; g++)
                {
                    if (!neubau && g > 0) break;
                    var f = BauStaub.Bahn(nummer, i, q, g, sekunden);
                    Wolke(f, f.X, f.Y, f.Z, f.Deckung * wach);
                }
            }
            for (int i = 0; i < _stoesse.Length; i++)
            {
                var f = BauStaub.Stoss(nummer, i, sekunden, stufe);
                if (_stoesse[i].Runde != f.Runde) _stoesse[i] = (f.Runde, StossOrt(i, sekunden, schnitt));
                var o = _stoesse[i].Ort;
                Wolke(f, o.X, o.Y + f.Y, o.Z, f.Deckung * staerke * BauStaub.Verfliegen(o.Y, anteil, hoehe));
            }
            // Von hinten nach vorn zeichnen.
            Array.Sort(_tiefe, _folge, 0, n);
            for (int i = 0; i < n; i++) Array.Copy(_roh, _folge[i] * 16, _puffer, i * 16, 16);
            knoten.Multimesh.Buffer = _puffer;
            knoten.Multimesh.VisibleInstanceCount = n;
            stoff.SetShaderParameter("uhr", (float)(sekunden % 10000));
        }
    }

    private Staubhuelle StaubhuelleBauen(Node3D ort, Vector3 mitte, BauStaub.Hoehenfeld feld, ShaderMaterial stoff, float x, float z, float hoehe, int nummer, bool neubau)
    {
        int stufe = S2Stufe;
        var quellen = BauStaub.Quellen(feld, x, z, hoehe, stufe, nummer);
        var vorlage = Modell("requisiten/s2_staub")!.Instantiate<Node3D>();
        var netz = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true,
            Mesh = vorlage.GetChildren().OfType<MeshInstance3D>().Single().Mesh,
            InstanceCount = quellen.Length * BauStaub.Glieder + BauStaub.Stoesse(x, z, stufe), VisibleInstanceCount = 0
        };
        vorlage.Free();
        netz.CustomAabb = new Aabb(new Vector3(-x / 2 - 3, -1, -z / 2 - 3), new Vector3(x + 6, hoehe + 5, z + 6));
        var knoten = new MultiMeshInstance3D
        {
            Name = "Arbeitsstaub", Position = mitte, Multimesh = netz, MaterialOverride = stoff,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
        ort.AddChild(knoten);
        return new Staubhuelle(knoten, stoff, quellen, feld, nummer, new Vector2(x, z), stufe, neubau);
    }

    // Höhen des Modells von oben (im Raum der Baustelle, Ursprung in der Mitte des Gerüsts).
    private static BauStaub.Hoehenfeld HoehenfeldAus(IEnumerable<(MeshInstance3D Teil, Transform3D Lage)> teile, float x, float z)
    {
        var feld = new BauStaub.Hoehenfeld(x, z);
        foreach (var (teil, lage) in teile)
        {
            var ecken = teil.Mesh.GetFaces();
            for (int i = 0; i + 2 < ecken.Length; i += 3)
            {
                Vector3 a = lage * ecken[i], b = lage * ecken[i + 1], c = lage * ecken[i + 2];
                feld.Dreieck((a.X, a.Y, a.Z), (b.X, b.Y, b.Z), (c.X, c.Y, c.Z));
            }
        }
        return feld;
    }

    // Fundament und Geschossbalken des wachsenden Neubaus: Sie stehen fest, nichts wandert mit dem Schnitt.
    private sealed record Rohbauteile(Node3D Wurzel, Node3D Fundament, (Node3D Balken, float Hoehe)[] Balken);

    private sealed class Rohbau(Node3D haus, Geruest geruest, Func<Staubhuelle> huelleBauen,
        float hoehe, float[] lagen, List<ShaderMaterial> stoffe, ShaderMaterial wolke,
        Vector2 mass, Vector3 mitteLokal, Rohbauteile? teile)
    {
        private Staubhuelle _huelle = huelleBauen();
        // Mittelpunkt aus Bauort und lokalem Boxzentrum.
        public Vector2 Mitte { get; } = new(haus.ToGlobal(mitteLokal).X, haus.ToGlobal(mitteLokal).Z);
        public float Drehung { get; } = haus.GlobalRotation.Y;
        public Vector2 Halb { get; } = mass / 2;
        public Rect2 Umfeld => new Rect2(Mitte, Vector2.Zero).Grow(Halb.Length() + 3);
        // Ein wachsender Neubau hat Schnitt und Rohbauteile; ein Umbau steht ganz.
        private bool Neubau => teile != null;

        private float _zuletzt = -1, _letzteDaemmerung = -1;
        private bool _unterStaub;
        // Schichtwechsel: Der Staub zieht in etwa drei Sekunden auf bzw. ab.
        private float _schicht = -1;
        private ulong _schichtZeit;
        // Kugel um die Baustelle samt Schatten, für die Frage, ob sie im Bild ist.
        public Vector3 Kugelmitte { get; } = haus.ToGlobal(mitteLokal + Vector3.Up * hoehe / 2);
        public float Kugelradius { get; } = new Vector3(mass.X, hoehe, mass.Y).Length() / 2 + 12;

        public void Setzen(float anteil, float daemmerung, bool arbeitszeit)
        {
            // Springt der Fortschritt (Aufnahme, Laden), beginnen die Stöße neu auf der neuen Höhe. Die Hülle hängt nur am Fortschritt.
            if (anteil < _zuletzt || Math.Abs(anteil - _zuletzt) > 0.04f) _huelle.NeuBeginnen();
            // Eine andere Grafikstufe hat andere Wolken: Die Hülle wird neu verteilt.
            if (_huelle.Stufe != S2Stufe)
            {
                _huelle.Entfernen();
                _huelle = huelleBauen();
            }
            ulong jetzt = Time.GetTicksMsec();
            float ziel = arbeitszeit && anteil < 1 ? 1 : 0;
            // Zum ersten Mal oder wieder im Bild (dort ruht die Baustelle, siehe BaustelleSetzen): gleich im richtigen Zustand.
            _schicht = _schicht < 0 || jetzt - _schichtZeit > 1000 ? ziel : Mathf.MoveToward(_schicht, ziel, Math.Min((jetzt - _schichtZeit) / 3000f, 0.1f));
            _schichtZeit = jetzt;
            // Geländer und Pfostenenden bleiben verborgen, solange dichter Staub steht: morgens erst danach weg, abends sofort wieder da.
            bool unterStaub = BauHoehe.Waechst(Neubau, anteil) && ziel > 0 && _schicht >= 1;
            BauSetzen(anteil, daemmerung, unterStaub);
            // Am fertigen Dach (86 bis 90 %) verfliegt der Staub von oben nach unten (BauStaub.Verfliegen). Ein Umbau bleibt bei 86 % stehen.
            float schnitt = BauHoehe.Schnitt(anteil, hoehe);
            _huelle.Setzen(schnitt, anteil, hoehe, anteil >= 0.90f ? 0 : _schicht, jetzt / 1000.0, Blick());
        }

        // Richtung zur Kamera im Raum der Baustelle (zum Sortieren der Wolken).
        private Vector3 Blick() => haus.GetViewport()?.GetCamera3D() is { } k ? haus.GlobalBasis.Inverse() * k.GlobalBasis.Z : Vector3.Up;

        private void BauSetzen(float anteil, float daemmerung, bool unterStaub)
        {
            bool waechst = BauHoehe.Waechst(Neubau, anteil);
            // Zum fertigen Dach hin (80 bis 86 %) hellt der Innenraum auf und das Fundament versinkt im Boden: Bei 86 % springt nichts.
            float offen = waechst ? 1 - Mathf.SmoothStep(0.80f, BauHoehe.DachFertig, anteil) : 0;
            float innen = (0.55f + 0.35f * daemmerung) * offen;
            if (_letzteDaemmerung != daemmerung)
            {
                wolke.SetShaderParameter("nacht", daemmerung);
                _letzteDaemmerung = daemmerung;
                // Nachts sind Innenseiten und Zwischendecken des Rohbaus dunkler (keine flächige helle Decke).
                foreach (var stoff in stoffe)
                    stoff.SetShaderParameter("innen", innen);
            }
            if (_zuletzt == anteil && _unterStaub == unterStaub) return;
            _zuletzt = anteil;
            _unterStaub = unterStaub;
            var h = BauHoehe.Schnitt(anteil, hoehe);
            geruest.Setzen(BauHoehe.GeruestHoehe(anteil, hoehe, lagen), unterStaub ? h + 0.3f : float.PositiveInfinity, Neubau);
            if (teile != null)
            {
                teile.Wurzel.Visible = waechst;
                teile.Fundament.Position = Vector3.Up * (0.07f - 0.16f * (1 - offen));
                // Ein Geschossbalken erscheint erst, wenn die Wände über seinen Fußboden gewachsen sind.
                foreach (var (balken, lage) in teile.Balken)
                    balken.Visible = h > lage + 0.3f;
            }
            wolke.SetShaderParameter("grund", haus.GlobalPosition.Y);
            foreach (var stoff in stoffe)
            {
                stoff.SetShaderParameter("bauhoehe", haus.GlobalPosition.Y + (waechst ? h : hoehe + 1));
                stoff.SetShaderParameter("grundhoehe", haus.GlobalPosition.Y);
                stoff.SetShaderParameter("innen", innen);
            }
        }
    }

    private Rohbau? RohbauErstellen(Node3D ort, string datei, Transform3D lage, int nummer)
    {
        if (Modell(datei) is not { } szene) return null;
        var haus = szene.Instantiate<Node3D>();
        ort.AddChild(haus);
        haus.Transform = lage;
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
        foreach (var teil in haus.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
        {
            var name = teil.Name.ToString();
            teil.Visible = ebenen != null ? name is "Haus" or "Dach" or "Scheiben" :
                name is not ("Geruest" or "Leerstand" or "Stufe2" or "Stufe3" or "Variante2" or "Variante3" or "Fahne" or "Wappen" or "Arbeit");
            if (!teil.Visible) continue;
            var lageTeil = ort.GlobalTransform.AffineInverse() * teil.GlobalTransform;
            koerper.Add((teil, lageTeil));
            var mass = lageTeil * teil.GetAabb();
            rahmen = rahmen?.Merge(mass) ?? mass;
            if (ebenen != null) teil.MaterialOverride = name == "Scheiben" ? glas : haupt;
            else
                for (int i = 0; i < teil.Mesh.GetSurfaceCount(); i++)
                {
                    var m = new ShaderMaterial { Shader = shader };
                    var quelle = teil.Mesh.SurfaceGetMaterial(i) as BaseMaterial3D;
                    m.SetShaderParameter("einfach", true);
                    m.SetShaderParameter("grund", quelle?.AlbedoColor ?? new Color(0.61f, 0.45f, 0.31f));
                    if (quelle?.AlbedoTexture != null) m.SetShaderParameter("wand", quelle.AlbedoTexture);
                    teil.SetSurfaceOverrideMaterial(i, m);
                    stoffe.Add(m);
                }
        }
        if (rahmen is not { } box) { KnotenEntfernen(haus); return null; }
        var bau = RohbauAufstellen(ort, datei, box, nummer, stoffe, koerper, neubau: true);
        _rohbauFlaechen.Add(bau);
        BueschelBereich(bau.Umfeld);
        return bau;
    }

    // Gerüst und Staub um ein Maß (im Raum von ort): für jeden Bau gleich, ob der Neubau wächst oder ein stehendes Haus umgebaut wird.
    // Der Neubau bekommt dazu Fundament und Geschossbalken.
    private Rohbau RohbauAufstellen(Node3D ort, string datei, Aabb box, int nummer, List<ShaderMaterial> stoffe,
        List<(MeshInstance3D Teil, Transform3D Lage)> koerper, bool neubau)
    {
        var mitte = box.GetCenter() with { Y = 0 };
        var h = box.End.Y;
        var x = box.Size.X + 0.45f;
        var z = box.Size.Z + 0.45f;
        var geruest = new Node3D { Position = mitte };
        ort.AddChild(geruest);
        var lagen = BauHoehe.Geruestlagen(datei, h);
        var feld = HoehenfeldAus(koerper.Select(k => (k.Teil, new Transform3D(Basis.Identity, -mitte) * k.Lage)), x, z);
        var holz = GeruestBauen(geruest, x, z, lagen, (px, pz) => BauStaub.RandHoehe(feld, px, pz));
        var teile = neubau ? RohbauteileBauen(ort, mitte, box.Size, lagen, feld) : null;
        // Nach Gras und anderem Durchsichtigen zeichnen: Sonst malt das Gras seine Halme über den Staub (Runde 10).
        var wolke = new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/shader/baustaub.gdshader"), RenderPriority = 20 };
        wolke.SetShaderParameter("muster", StaubMuster);
        return new Rohbau(ort, holz, () => StaubhuelleBauen(ort, mitte, feld, wolke, x, z, h, nummer, neubau), h, lagen, stoffe, wolke, new Vector2(x, z), mitte, teile);
    }

    // Bodenfestes dunkles Fundament und einzelne, von den Wänden zurückgesetzte Balken auf den Geschosshöhen.
    // So ist der offene Rohbau (vor allem nachts ohne Staub) kein leerer Kasten und keine wandernde Platte.
    private Rohbauteile RohbauteileBauen(Node3D ort, Vector3 mitte, Vector3 groesse, float[] lagen, BauStaub.Hoehenfeld feld)
    {
        var wurzel = new Node3D { Name = "Rohbauteile", Position = mitte };
        ort.AddChild(wurzel);
        float bx = Math.Max(groesse.X - 0.7f, 0.5f), bz = Math.Max(groesse.Z - 0.7f, 0.5f);
        var fundament = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(bx, 0.14f, bz) },
            Position = Vector3.Up * 0.07f,
            MaterialOverride = Stoff(new Color(0.19f, 0.16f, 0.13f))
        };
        wurzel.AddChild(fundament);
        var holz = Stoff(new Color(0.40f, 0.27f, 0.15f));
        var balken = new List<(Node3D, float)>();
        int anzahl = Math.Max(2, (int)MathF.Round(bz / 2.2f));
        // Die oberste Lage ist die Arbeitslage unter dem First, kein Geschoss.
        foreach (float lage in lagen[..^1])
            for (int i = 0; i < anzahl; i++)
            {
                // Nur so weit, wie das Haus an dieser Stelle über den Geschossboden reicht: kein Balken über Hof, Zaun oder Vordach.
                float z = -bz / 2 + bz * (i + 0.5f) / anzahl, von = float.PositiveInfinity, bis = float.NegativeInfinity;
                for (float px = -bx / 2 + 0.25f; px <= bx / 2 - 0.25f; px += 0.5f)
                    if (feld.Mittel(px, z, 0.5f) > lage + 0.2f) (von, bis) = (Math.Min(von, px), Math.Max(bis, px));
                if (bis - von < 1.5f) continue;
                var teil = new MeshInstance3D
                {
                    Mesh = new BoxMesh { Size = new Vector3(bis - von - 0.4f, 0.2f, 0.16f) },
                    Position = new Vector3((von + bis) / 2, lage - 0.12f, z),
                    MaterialOverride = holz
                };
                wurzel.AddChild(teil);
                balken.Add((teil, lage));
            }
        return new Rohbauteile(wurzel, fundament, balken.ToArray());
    }

    // ── Umbau eines stehenden Hauses ───────────────────────────────────────
    // Ausbau zur nächsten Stufe, Sanierung, Instandsetzung nach einem Brand und der Umbau einer Werkstatt: Das Haus bleibt ganz,
    // darum steht dasselbe Gerüst bis zum Dach und derselbe Staub oben an der Dachkante (Rohbau bei Anteil DachFertig).
    private readonly Dictionary<Node3D, (Node3D Ort, Rohbau Bau)> _umbauten = new();
    private static readonly string[] KeinUmbauMass = { "Geruest", "Leerstand", "Fahne", "Wappen", "Arbeit" };

    private void UmbauSetzen(Node3D modell, string datei, bool an, int nummer)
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
        _umbauten[modell] = (ort, RohbauAufstellen(ort, datei, box, nummer, new List<ShaderMaterial>(), koerper, neubau: false));
    }

    // Jedes Bild: Staub und Arbeitszeit der Umbauten (die Gerüste selbst stehen fest).
    private void UmbautenAktualisieren()
    {
        if (_umbauten.Count == 0 || _simulation?.Wirtschaft is not { } w) return;
        var arbeitszeit = w.IstArbeitszeit(_simulation.Zeit);
        foreach (var modell in _umbauten.Keys.ToList())
        {
            var (ort, bau) = _umbauten[modell];
            if (!IsInstanceValid(modell) || !IsInstanceValid(ort)) { _umbauten.Remove(modell); continue; }
            if (ort.IsVisibleInTree()) BaustelleSetzen(bau, BauHoehe.DachFertig, arbeitszeit);
        }
    }

    // Außerhalb des Bildes und in der Raumansicht ruht eine Baustelle; sie hängt nur am Baufortschritt und stimmt beim nächsten Blick sofort wieder.
    private void BaustelleSetzen(Rohbau bau, float anteil, bool arbeitszeit)
    {
        if (ImBild(ToLocal(bau.Kugelmitte), bau.Kugelradius)) bau.Setzen(anteil, StaubDaemmerung, arbeitszeit);
    }

    // Prüfhilfe für Klicktests, nur aus einem Aufnahmeskript aufzurufen (docs/STARTOPTIONEN.md, bei --s2): ein Gebäude am Blickpunkt in einem
    // festen Bauzustand, ohne Eingriff in die Simulation. umbau: das Haus steht ganz und wird umgebaut. nummer: Baustellennummer (Saat des Staubs).
    // Arbeitszeit ist nach der vorgegebenen Lichtuhr (--lichtuhr) von 8 bis 20 Uhr.
    private (string Datei, bool Umbau, int Nummer, Node3D Ort, Rohbau? Bau)? _s2Probe;
    private float _s2Anteil;
    public void S2Probe(string datei, float anteil, bool umbau, int nummer)
    {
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
        if (_s2Probe?.Bau is { } bau) BaustelleSetzen(bau, _s2Anteil, LichtUhrErzwungen is >= 8 and < 20);
    }
}
