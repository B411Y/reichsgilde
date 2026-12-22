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

    // Stufe für die Wolkenzahl (BauStaub.Plaetze): 0 Niedrig, 1 Mittel, 2 Hoch (auch Eigene), 3 Ultra.
    private static int S2Stufe => Fenster.AktuelleVoreinstellung switch
    {
        Voreinstellung.Niedrig => 0, Voreinstellung.Mittel => 1, Voreinstellung.Ultra => 3, _ => 2
    };

    private enum Holzart { Pfosten, Querbalken, Bohle, Handlauf, Strebe }

    // Ein Holz des Gerüsts: Lage im Gerüst bei voller Länge, Oberkante, Art, Arbeitslage (0 = unterste), oberste Lage
    // seines Feldes und Höhe des Hauses dahinter (so hoch reicht dort die Staubhülle).
    // HausHoch: beim Pfosten das höhere der beiden Felder, deren Lagen er trägt.
    private sealed record GeruestHolz(Transform3D Lage, float Oberkante, Holzart Art, int Stock, float Feld, float Haus, float HausHoch, float Streuung);

    // Alle Hölzer einer Baustelle in einem MultiMesh: Die Teile des Sculta-Seitenteils sind derselbe Balken in verschiedener Lage.
    private sealed class Geruest(Node3D wurzel, MultiMesh netz, GeruestHolz[] hoelzer, float[] lagen)
    {
        public Node3D Wurzel => wurzel;
        private float[] _puffer = Array.Empty<float>();

        // deckung: Höhe, bis zu der dichter Staub steht (unendlich ohne Staub). Darunter bleiben Pfostenenden und Geländer verborgen:
        // keine freien Spitzen und keine Handlaufraute über dem Staub.
        // nurGedeckt (ab dem fertigen Dach): nur Hölzer, die in der Hülle standen. Sie kommen zum Vorschein, wenn der Staub verfliegt;
        // über niedrigen Hausteilen und am Hof erscheint nichts aus dem Nichts.
        public void Setzen(float hoehe, float deckung, bool nurGedeckt)
        {
            wurzel.Visible = hoehe > 0;
            if (hoehe <= 0) return;
            bool staub = !float.IsPositiveInfinity(deckung);
            if (_puffer.Length == 0) _puffer = new float[netz.InstanceCount * 12];
            int n = 0;
            foreach (var holz in hoelzer)
            {
                var lage = holz.Lage;
                float grenze = Math.Min(hoehe, holz.Feld), dicht = staub || nurGedeckt ? Math.Min(deckung, holz.Haus + 0.2f) : deckung;
                if (holz.Art == Holzart.Pfosten)
                {
                    float ende = Math.Min(grenze, dicht + 0.1f - 0.5f * holz.Streuung);
                    // Ab dem fertigen Dach steht ein Pfosten genau so hoch wie die oberste Lage, die er trägt (sonst gar nicht).
                    if (nurGedeckt) ende = Math.Min(hoehe, BauHoehe.PfostenEnde(lagen, holz.HausHoch));
                    if (ende < 0.25f) continue;
                    lage = lage.ScaledLocal(new Vector3(1, ende / holz.Oberkante, 1));
                }
                else if ((nurGedeckt && !BauHoehe.LageSteht(lagen[holz.Stock], holz.Haus)) || holz.Oberkante > grenze + 0.001f || holz.Oberkante > dicht - 0.4f
                    || (staub && holz.Stock == 0 && holz.Art is Holzart.Handlauf or Holzart.Bohle)) continue;
                lage.InPuffer(_puffer, n++ * 12);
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
        var hoelzer = new List<GeruestHolz>();
        var vorlage = Modell("requisiten/s2_geruest")!.Instantiate<Node3D>();
        var teile = vorlage.GetChildren().OfType<MeshInstance3D>().ToDictionary(t => t.Name.ToString());
        float Oberkante(MeshInstance3D teil) => (teil.Transform * teil.GetAabb()).End.Y;
        float handlauf = Oberkante(teile["b8"]);
        float Stockwerk(float haus) => lagen.FirstOrDefault(l => l >= haus - 0.8f, lagen[^1]);
        for (int i = 0; i < 4; i++)
        {
            var drehung = new Basis(Vector3.Up, i * Mathf.Pi / 2);
            var seite = new Transform3D(drehung, drehung.Z * (i % 2 == 0 ? z : x) * 0.5f) * new Transform3D(Basis.FromScale(new Vector3((i % 2 == 0 ? x : z) / 8, 1, 1)), Vector3.Zero);
            float[] felder = new float[4], haus = new float[4];
            for (int f = 0; f < 4; f++)
            {
                // Drei Stellen je Feld: das Gerüst richtet sich nach der höchsten, die Deckung durch Staub nach der niedrigsten.
                var stellen = new[] { -4f, -3f, -2f }.Select(s => seite * new Vector3(s + 2 * f, 0, 0)).Select(s => feldhoehe(s.X, s.Z)).ToArray();
                felder[f] = Stockwerk(stellen[1]);
                haus[f] = stellen.Min();
            }

            for (int p = 0; p < 5; p++)
            {
                var teil = teile[$"b{p}"];
                float feld = Math.Max(felder[Math.Max(p - 1, 0)], felder[Math.Min(p, 3)]);
                float dahinter = Math.Min(haus[Math.Max(p - 1, 0)], haus[Math.Min(p, 3)]);
                float hoch = Math.Max(haus[Math.Max(p - 1, 0)], haus[Math.Min(p, 3)]);
                hoelzer.Add(new(seite * teil.Transform, Oberkante(teil), Holzart.Pfosten, 0, feld, dahinter, hoch, ((i * 5 + p) * 7 % 11) / 10f));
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
                        hoelzer.Add(new(seite * lage * viertel * teile[name].Transform, unten + Oberkante(teile[name]) * faktor, art, stock, felder[f], haus[f], haus[f], 0));
                    }
                foreach (var name in new[] { "b21", "b25" })
                {
                    var teil = teile[name];
                    int f = Math.Clamp((int)MathF.Floor(((teil.Transform * teil.GetAabb()).GetCenter().X + 4) / 2), 0, 3);
                    hoelzer.Add(new(seite * lage * teil.Transform, unten + Oberkante(teil) * faktor, Holzart.Strebe, stock, felder[f], haus[f], haus[f], 0));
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

    // Nur für Aufnahmen: Zeitraffer des Staubs, wenn der Bau im Film in Sekunden statt Tagen wächst.
    private static float _staubZeit = 1;
    public void S2Zeitraffer(float faktor) => _staubZeit = Math.Max(faktor, 0.1f);

    // Nur für Aufnahmen und Messungen (S2-8), keine Spieleroption: alter Stand mit Deck bzw. flachgepresstem Dach,
    // Staub aus, feste Staubuhr und Messfarbe an der echten Geometrie: 0 aus, 1/2 Rohbau weiß/schwarz (Gerüst aus),
    // 3 Rohbau mit Höhe und Wandseite als Farbe (Gerüst aus), 4/5 Gerüst weiß/schwarz vor schwarzem Rohbau.
    private static bool _s2PruefDeck, _s2PruefAbflachen, _s2StaubAus;
    private static double? _s2StaubUhr;
    private static int _s2Messfarbe;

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
        private readonly (int Runde, Vector3 Ort)[] _stoesse = Enumerable.Repeat((int.MinValue, Vector3.Zero), BauStaub.Stoesse(mass.X, mass.Y, stufe)).ToArray();
        private readonly int _platz = quellen.Length * BauStaub.Glieder + BauStaub.Stoesse(mass.X, mass.Y, stufe);
        private float[] _puffer = Array.Empty<float>(), _roh = Array.Empty<float>(), _tiefe = Array.Empty<float>();
        private int[] _folge = Array.Empty<int>();
        public int Anzahl { get; private set; }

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
            Anzahl = 0;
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
            Anzahl = n;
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
    private sealed record Rohbauteile(Node3D Wurzel, (Node3D Balken, float Hoehe)[] Balken);

    private sealed class Rohbau(Node3D haus, Geruest geruest, Node3D? deck, Staubhuelle huelle,
        float hoehe, float[] lagen, List<ShaderMaterial> stoffe, ShaderMaterial wolke,
        Vector2 mass, Vector3 mitteLokal, Rohbauteile? teile)
    {
        // Mittelpunkt aus Bauort und lokalem Boxzentrum (nicht mehr aus dem Deck).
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
        public int Wolken => huelle.Anzahl;

        public void Setzen(float anteil, float daemmerung, bool arbeitszeit)
        {
            // Springt der Fortschritt (Aufnahme, Laden), beginnen die Stöße neu auf der neuen Höhe. Die Hülle hängt nur am Fortschritt.
            if (anteil < _zuletzt || Math.Abs(anteil - _zuletzt) > 0.04f) huelle.NeuBeginnen();
            ulong jetzt = Time.GetTicksMsec();
            float ziel = arbeitszeit && anteil < 1 && !_s2StaubAus ? 1 : 0;
            _schicht = _schicht < 0 || _s2StaubAus || _s2StaubUhr != null ? ziel : Mathf.MoveToward(_schicht, ziel, Math.Min((jetzt - _schichtZeit) / 3000f, 0.1f));
            _schichtZeit = jetzt;
            // Geländer und Pfostenenden bleiben verborgen, solange dichter Staub steht: morgens erst danach weg, abends sofort wieder da.
            // Im Messlauf ohne Staub (S2Messhilfe) steht das Gerüst wie unter Staub.
            bool unterStaub = BauHoehe.Waechst(Neubau, anteil) && ((ziel > 0 && _schicht >= 1) || (_s2StaubAus && arbeitszeit));
            BauSetzen(anteil, daemmerung, unterStaub);
            MessfarbeSetzen();
            // Am fertigen Dach (86 bis 90 %) verfliegt der Staub von oben nach unten (BauStaub.Verfliegen). Ein Umbau bleibt bei 86 % stehen.
            float schnitt = BauHoehe.Schnitt(anteil, hoehe);
            huelle.Setzen(schnitt, anteil, hoehe, anteil >= 0.90f ? 0 : _schicht, _s2StaubUhr ?? jetzt / 1000.0 * _staubZeit, Blick());
        }

        // Richtung zur Kamera im Raum der Baustelle (zum Sortieren der Wolken).
        private Vector3 Blick() => haus.GetViewport()?.GetCamera3D() is { } k ? haus.GlobalBasis.Inverse() * k.GlobalBasis.Z : Vector3.Up;

        // Nur für die Messung der Durchsicht: die echte Geometrie weiß oder schwarz, sonst unverändert.
        private int _messfarbe;
        private static readonly StandardMaterial3D MessWeiss = new() { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(0.735f, 0.735f, 0.735f), DisableFog = true };
        private static readonly StandardMaterial3D MessSchwarz = new() { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = Colors.Black, DisableFog = true };
        private static readonly StandardMaterial3D MessBoden = new() { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(0, 0, 0.735f), DisableFog = true };
        private readonly Dictionary<GeometryInstance3D, Material> _messAlt = new();
        private void MessfarbeSetzen()
        {
            if (_messfarbe == _s2Messfarbe) return;
            _messfarbe = _s2Messfarbe;
            foreach (var stoff in stoffe) stoff.SetShaderParameter("mess", _messfarbe switch { 1 => 1, 3 => 3, 0 => 0, _ => 2 });
            void Farbe(Node wurzel, Material? m)
            {
                foreach (var teil in wurzel.GetChildren().OfType<GeometryInstance3D>())
                {
                    if (!_messAlt.ContainsKey(teil)) _messAlt[teil] = teil.MaterialOverride;
                    teil.MaterialOverride = m ?? _messAlt[teil];
                }
            }
            if (teile != null) Farbe(teile.Wurzel, _messfarbe switch { 0 => null, 1 => MessWeiss, 3 => MessBoden, _ => MessSchwarz });
            Farbe(geruest.Wurzel, _messfarbe switch { 0 => null, 4 => MessWeiss, _ => MessSchwarz });
            foreach (var teil in geruest.Wurzel.GetChildren().OfType<GeometryInstance3D>()) teil.Visible = _messfarbe is not (1 or 2 or 3);
        }

        private void BauSetzen(float anteil, float daemmerung, bool unterStaub)
        {
            bool waechst = BauHoehe.Waechst(Neubau, anteil);
            if (_letzteDaemmerung != daemmerung)
            {
                wolke.SetShaderParameter("nacht", daemmerung);
                _letzteDaemmerung = daemmerung;
                // Nachts sind Innenseiten und Zwischendecken des Rohbaus dunkler (keine flächige helle Decke).
                foreach (var stoff in stoffe)
                    stoff.SetShaderParameter("innen", waechst ? 0.55f + 0.35f * daemmerung : 0f);
            }
            if (_zuletzt == anteil && _unterStaub == unterStaub) return;
            _zuletzt = anteil;
            _unterStaub = unterStaub;
            var h = BauHoehe.Schnitt(anteil, hoehe);
            geruest.Setzen(BauHoehe.GeruestHoehe(anteil, hoehe, lagen), unterStaub ? h + 0.3f : float.PositiveInfinity,
                Neubau && anteil >= BauHoehe.DachFertig);
            if (deck != null)
            {
                // Nur Ursachenaufnahme: das alte Deck.
                deck.Visible = waechst;
                deck.Position = deck.Position with { Y = Math.Min(h, hoehe * 0.56f) + 0.015f };
            }
            if (teile != null)
            {
                teile.Wurzel.Visible = waechst;
                // Ein Geschossbalken erscheint erst, wenn die Wände über seinen Fußboden gewachsen sind.
                foreach (var (balken, lage) in teile.Balken)
                    balken.Visible = h > lage + 0.3f;
            }
            wolke.SetShaderParameter("grund", haus.GlobalPosition.Y);
            foreach (var stoff in stoffe)
            {
                stoff.SetShaderParameter("bauhoehe", haus.GlobalPosition.Y + (waechst ? h : hoehe + 1));
                stoff.SetShaderParameter("grundhoehe", haus.GlobalPosition.Y);
                stoff.SetShaderParameter("innen", waechst ? 0.55f + 0.35f * daemmerung : 0f);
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
        haupt.SetShaderParameter("abflachen", _s2PruefAbflachen);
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
                    m.SetShaderParameter("abflachen", _s2PruefAbflachen);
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
    // Der Neubau bekommt dazu Fundament und Geschossbalken; die frühere Arbeitsplatte (Deck) gibt es nur noch für die Ursachenaufnahme.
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
        Node3D? deck = null;
        if (neubau && _s2PruefDeck)
        {
            deck = Modell("requisiten/s2_deck")!.Instantiate<Node3D>();
            ort.AddChild(deck);
            deck.Position = mitte;
            deck.Scale = new Vector3(x - 0.5f, 1, z - 0.5f);
            foreach (var boden in deck.GetChildren().OfType<MeshInstance3D>())
                boden.MaterialOverride = Stoff(new Color(0.56f, 0.4f, 0.24f));
        }
        var teile = neubau ? RohbauteileBauen(ort, mitte, box.Size, lagen, feld) : null;
        // Nach Gras und anderem Durchsichtigen zeichnen: Sonst malt das Gras seine Halme über den Staub (Runde 10).
        var wolke = new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/shader/baustaub.gdshader"), RenderPriority = 20 };
        wolke.SetShaderParameter("muster", StaubMuster);
        var huelle = StaubhuelleBauen(ort, mitte, feld, wolke, x, z, h, nummer, neubau);
        return new Rohbau(ort, holz, deck, huelle, h, lagen, stoffe, wolke, new Vector2(x, z), mitte, teile);
    }

    // Bodenfestes dunkles Fundament und einzelne, von den Wänden zurückgesetzte Balken auf den Geschosshöhen.
    // So ist der offene Rohbau (vor allem nachts ohne Staub) kein leerer Kasten und keine wandernde Platte.
    private Rohbauteile RohbauteileBauen(Node3D ort, Vector3 mitte, Vector3 groesse, float[] lagen, BauStaub.Hoehenfeld feld)
    {
        var wurzel = new Node3D { Name = "Rohbauteile", Position = mitte };
        ort.AddChild(wurzel);
        float bx = Math.Max(groesse.X - 0.7f, 0.5f), bz = Math.Max(groesse.Z - 0.7f, 0.5f);
        wurzel.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(bx, 0.14f, bz) },
            Position = Vector3.Up * 0.07f,
            MaterialOverride = Stoff(new Color(0.19f, 0.16f, 0.13f))
        });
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
        return new Rohbauteile(wurzel, balken.ToArray());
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
            if (modell == _s2UmbauModell) continue; // die Aufnahme setzt ihn selbst (S2ProbeBild)
            if (ort.IsVisibleInTree()) bau.Setzen(BauHoehe.DachFertig, StaubDaemmerung, arbeitszeit);
        }
    }

    // Vergleich am Blickpunkt ohne Eingriff in die Simulation.
    private Node3D? _s2Alt, _s2Neu;
    private Rohbau? _s2Probe;
    public void S2Blick(float x, float z, float zoom, float stunde)
    {
        KameraSetzen(x, z, zoom);
        LichtUhrVorgeben(stunde);
    }

    public void S2Vergleich(bool an, float anteil)
    {
        if (_s2Alt == null)
        {
            var ort = AufFundament(_kameraDrehung.Position with { Y = 0 }, 0, new Vector2(8, 10));
            _s2Alt = new Node3D { Position = ort };
            _s2Neu = new Node3D { Position = ort };
            AddChild(_s2Alt);
            AddChild(_s2Neu);
            AlterRohbau(_s2Alt, 8, 10, 7, 7, 7, Putz, -0.5f, 3, false, 2);
            S2ProbeAufbauen();
        }
        _s2Alt.Visible = !(an && S2Aktiv);
        _s2Neu!.Visible = !_s2Alt.Visible;
        _s2Anteil = anteil;
        S2ProbeBild();
    }

    // Nur für Aufnahmen: ein anderes Gebäude als das Wohnhaus der Stufe 2 auf der Probefläche. umbau: das Haus steht ganz und wird umgebaut.
    private string _s2Datei = "";
    private bool _s2Umbau;
    private Node3D? _s2UmbauModell;
    // nummer: Baustellennummer (Saat des Staubs), für Messreihen mit mehreren Saaten.
    private int _s2Nummer = 1;
    public void S2Modell(string datei, bool umbau = false, int nummer = 1)
    {
        _s2Datei = datei;
        _s2Umbau = umbau;
        _s2Nummer = nummer;
        if (_s2Neu != null) S2ProbeAufbauen();
    }

    private void S2ProbeAufbauen()
    {
        if (_s2UmbauModell != null && _umbauten.TryGetValue(_s2UmbauModell, out var alt) && IsInstanceValid(alt.Ort)) alt.Ort.QueueFree();
        if (_s2UmbauModell != null) _umbauten.Remove(_s2UmbauModell);
        // Die alte Neubauprobe freigeben, sonst sperren ihre Maße weiter Gras und Büschel.
        if (_s2Probe != null && _s2UmbauModell == null) RohbauFreigeben(_s2Probe);
        _s2UmbauModell = null;
        _s2Probe = null;
        foreach (var bau in _s2Zusatz) RohbauFreigeben(bau);
        _s2Zusatz.Clear();
        foreach (var kind in _s2Neu!.GetChildren()) kind.QueueFree();
        var datei = _s2Datei == "" ? NeubauWohnhausForm(1, 2) : _s2Datei;
        if (!_s2Umbau)
        {
            _s2Probe = RohbauErstellen(_s2Neu, datei, Transform3D.Identity, _s2Nummer);
            return;
        }
        if (ModellEinsetzen(datei, _s2Neu, Vector3.Zero, new ModellZustand(Stufe: 1, Besitzer: new Color(0.2f, 0.35f, 0.6f))) is not { } instanz) return;
        _s2UmbauModell = instanz.Wurzel;
        UmbauSetzen(instanz.Wurzel, datei, true, _s2Nummer);
        _s2Probe = _umbauten.TryGetValue(instanz.Wurzel, out var neu) ? neu.Bau : null;
    }

    // Nur für die Ursachenaufnahme S2-8: altes Deck und flachgepresstes Dach einzeln zuschalten (baut die Probe neu).
    public void S2Ursache(bool deck, bool abflachen)
    {
        _s2PruefDeck = deck;
        _s2PruefAbflachen = abflachen;
        if (_s2Neu != null) S2ProbeAufbauen();
    }

    // Nur für Messungen S2-8: Staub aus, feste Staubuhr in Sekunden (negativ: laufende Uhr), Messfarbe (siehe _s2Messfarbe).
    public void S2Messhilfe(bool staubAus, double staubUhr, int messfarbe)
    {
        _s2StaubAus = staubAus;
        _s2StaubUhr = staubUhr >= 0 ? staubUhr : null;
        _s2Messfarbe = messfarbe;
        S2ProbeBild();
    }

    // Nur für die GPU-Messung S2-8: weitere gleich große Neubauten neben der Probe (drei große Bauten gleichzeitig).
    private readonly List<Rohbau> _s2Zusatz = new();
    public void S2Zusatz(int anzahl)
    {
        foreach (var bau in _s2Zusatz) RohbauFreigeben(bau);
        _s2Zusatz.Clear();
        if (_s2Neu == null) return;
        foreach (var kind in _s2Neu.GetChildren().OfType<Node3D>().Where(k => k.Name.ToString().StartsWith("S2Zusatz")))
            kind.QueueFree();
        foreach (var kind in _s2Alt!.GetChildren().OfType<Node3D>().Where(k => k.Name.ToString().StartsWith("S2Zusatz")))
            kind.QueueFree();
        var datei = _s2Datei == "" ? NeubauWohnhausForm(1, 2) : _s2Datei;
        for (int i = 0; i < anzahl; i++)
        {
            // Gleich viele alte Rohbauten für den Vergleich.
            var alt = new Node3D { Name = $"S2Zusatz{i}", Position = new Vector3(i % 2 == 0 ? -18 : 18, 0, 0) };
            _s2Alt.AddChild(alt);
            AlterRohbau(alt, 8, 10, 7, 7, 7, Putz, -0.5f, 3, false, 2);
            var ort = new Node3D { Name = $"S2Zusatz{i}" };
            _s2Neu.AddChild(ort);
            if (RohbauErstellen(ort, datei, new Transform3D(Basis.Identity, new Vector3(i % 2 == 0 ? -18 : 18, 0, 0)), _s2Nummer + 1 + i) is { } bau)
                _s2Zusatz.Add(bau);
        }
        S2ProbeBild();
    }

    public int S2Wolken() => _s2Probe?.Wolken ?? 0;

    private float _s2Anteil;
    private void S2ProbeBild()
    {
        // Nur die Aufnahme folgt der vorgegebenen Bildstunde.
        if (_s2Probe is null || !_s2Neu!.Visible) return;
        float anteil = _s2Umbau ? BauHoehe.DachFertig : _s2Anteil;
        _s2Probe.Setzen(anteil, StaubDaemmerung, LichtUhrErzwungen is >= 8 and < 20);
        foreach (var bau in _s2Zusatz) bau.Setzen(anteil, StaubDaemmerung, LichtUhrErzwungen is >= 8 and < 20);
    }
}
