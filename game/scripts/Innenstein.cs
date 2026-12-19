using Godot;

namespace Reichsgilde;

/// <summary>Stein im gerade gezeigten Modellraum. Das Original mit seinen Kantendaten bleibt unangetastet.
/// Die herausgelösten Rechtecke teilen sich einen Zeichenaufruf. Nur ihr Nahbereich bekommt ein Raster.</summary>
internal sealed class Innenstein
{
    private readonly MeshInstance3D _raum, _stein;
    private readonly ArrayMesh _original;
    private readonly List<Feld> _felder = new();
    private readonly Innenrelief _relief;
    private readonly List<Auflage> _auflagen = new();
    private readonly List<(MeshInstance3D Teil, Mesh Original)> _kinder = new();
    private (byte[] Alpha, Vector2I Mass, float Kachel, float Tiefe) _boden;
    private readonly bool _protokoll = OS.GetCmdlineUserArgs().Contains("--innenlog=1");
    private Transform3D _blick;
    private Vector2 _bild;
    private const int MaxZellen = 12000; // höchstens 24.000 Rasterdreiecke im ganzen Raum

    // U × V zeigt zum Betrachter. Die UV-Projektion bleibt durchgehend in Modellkoordinaten.
    private readonly record struct Feld(Vector3 Start, Vector3 U, Vector3 V, Vector3 N, Vector2 Mass, Color Farbe, int Schicht)
    {
        public Vector3 Ort(Vector2 p) => Start + U * p.X + V * p.Y;
        public float Abstand(Vector3 auge)
        {
            var richtung = auge - Start;
            var punkt = new Vector2(richtung.Dot(U), richtung.Dot(V)).Clamp(Vector2.Zero, Mass);
            return Ort(punkt).DistanceTo(auge);
        }
    }

    private Innenstein(MeshInstance3D raum, ArrayMesh original, ShaderMaterial stoff, Innenrelief relief)
    {
        _relief = relief;
        _raum = raum;
        _original = original;
        _stein = new MeshInstance3D { Name = "Innenstein", Layers = raum.Layers, MaterialOverride = stoff,
            CastShadow = raum.CastShadow, ExtraCullMargin = 0.02f };
    }

    public static Innenstein? Anlegen(MeshInstance3D raum, Oberflaechendetails details, Innenrelief relief)
    {
        if (raum.Mesh is not ArrayMesh original || raum.MaterialOverride != null || raum.Skin != null
            || original.GetBlendShapeCount() != 0 || details.InnensteinStoff(out int boden, out int wand) is not { } stoff) return null;
        var stein = new Innenstein(raum, original, stoff, relief);
        var geaendert = new Dictionary<int, Godot.Collections.Array>();
        for (int i = 0; i < original.GetSurfaceCount(); i++)
        {
            if (original.SurfaceGetMaterial(i)?.ResourceName != "Farben"
                || original.SurfaceGetPrimitiveType(i) != Mesh.PrimitiveType.Triangles) continue;
            var farben = original.SurfaceGetArrays(i);
            int vorher = stein._felder.Count;
            stein.Aufteilen(farben, boden, wand);
            if (stein._felder.Count > vorher) geaendert[i] = farben;
        }
        if (stein._felder.Count == 0)
        {
            stein._stein.Free();
            return null;
        }
        // Erst nach einem Treffer die übrigen Materialplätze samt CUSTOM-Kanälen übernehmen.
        var rest = new ArrayMesh();
        for (int i = 0; i < original.GetSurfaceCount(); i++)
        {
            var a = geaendert.TryGetValue(i, out var farben) ? farben : original.SurfaceGetArrays(i);
            rest.AddSurfaceFromArrays(original.SurfaceGetPrimitiveType(i), a, flags: original.SurfaceGetFormat(i));
            rest.SurfaceSetMaterial(i, original.SurfaceGetMaterial(i));
        }
        raum.Mesh = rest;
        details.Umstellen(raum, kantenVorhanden: true);
        if (relief.Verschieben && stein._felder.FirstOrDefault(f => f.N == Vector3.Up) is { N.Y: 1 } platte)
        {
            stein.AuflagenSuchen(raum, rest, details, platte.Start.Y);
            foreach (var kind in raum.GetChildren().OfType<MeshInstance3D>())
                if (kind.Name.ToString() is ("Einrichtung_Hunde" or "Stufe3") && kind.Mesh is ArrayMesh netz)
                    stein.AuflagenSuchen(kind, netz, details, platte.Start.Y);
            if (stein._auflagen.Count > 0) stein._boden = details.Plattenhoehen(boden);
        }
        raum.AddChild(stein._stein);
        return stein;
    }

    public void Zuruecksetzen(Oberflaechendetails details)
    {
        if (!GodotObject.IsInstanceValid(_raum)) return;
        _stein.Visible = false;
        _stein.QueueFree();
        _raum.Mesh = _original;
        details.Umstellen(_raum);
        foreach (var (teil, original) in _kinder)
        {
            teil.Mesh = original;
            details.Umstellen(teil);
        }
    }

    // Die alten GLB tragen noch keine Bibliotheksnummer. Erkennungsmerkmale aus prediger_innen.steinplatten
    // und schmied_innen.wand: Art, Palette, Ausrichtung, Mindestmaß und zwei passende Dreiecke pro Rechteck.
    private void Aufteilen(Godot.Collections.Array a, int boden, int wand)
    {
        if (a[(int)Mesh.ArrayType.TexUV].VariantType == Variant.Type.Nil ||
            a[(int)Mesh.ArrayType.Color].VariantType == Variant.Type.Nil) return;
        var ort = a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var normal = a[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var farben = a[(int)Mesh.ArrayType.Color].AsColorArray();
        var uv = a[(int)Mesh.ArrayType.TexUV].AsVector2Array();
        var ind = a[(int)Mesh.ArrayType.Index];
        var alt = ind.VariantType == Variant.Type.Nil ? Enumerable.Range(0, ort.Length).ToArray() : ind.AsInt32Array();
        var offen = new Dictionary<Feld, (int Stelle, Vector3 Ecke)>();
        var ersetzt = new bool[alt.Length / 3];
        int vorher = _felder.Count;
        for (int i = 0; i < alt.Length; i += 3)
        {
            int k = alt[i], l = alt[i + 1], m = alt[i + 2];
            var farbe = farben[k];
            bool Passt(float r, float g, float b) => Math.Abs(farbe.R - r) < 0.009f
                && Math.Abs(farbe.G - g) < 0.009f && Math.Abs(farbe.B - b) < 0.009f;
            var art = Mathf.RoundToInt(uv[k].Y);
            var n = normal[k].Round();
            bool platte = n == Vector3.Up && art == 0 && (Passt(.60f,.57f,.51f) || Passt(.66f,.63f,.56f)
                || Passt(.52f,.49f,.44f) || Passt(.63f,.56f,.46f));
            if (!platte && !(n.Y == 0 && art == 3 && (Passt(.47f,.45f,.41f) || Passt(.35f,.34f,.32f)))) continue;
            if (normal[k].DistanceSquaredTo(n) > 0.0001f || farbe != farben[l] || farbe != farben[m]) continue;
            var u = platte ? Vector3.Right : Vector3.Up.Cross(n);
            var v = n.Cross(u);
            var p = ort[k];
            var q = ort[l];
            var r = ort[m];
            var min = p.Min(q).Min(r);
            var max = p.Max(q).Max(r);
            var mass = new Vector2(Math.Abs(u.Dot(max - min)), Math.Abs(v.Dot(max - min)));
            if (Math.Abs(n.Dot(max - min)) > 0.001f || mass.X < 0.15f || mass.Y < (platte ? 0.18f : 1.25f)) continue;
            var start = (min + max - u * mass.X - v * mass.Y) * 0.5f;
            var feld = new Feld(start, u, v, n, mass, farbe, platte ? boden : wand);
            // Die Enden der Diagonale bestimmen das Rechteck, die gegenüberliegenden Ecken ergänzen sich.
            var ecke = p.DistanceSquaredTo(q) > p.DistanceSquaredTo(r)
                ? (p.DistanceSquaredTo(q) > q.DistanceSquaredTo(r) ? r : p)
                : (p.DistanceSquaredTo(r) > q.DistanceSquaredTo(r) ? q : p);
            if (Math.Abs((q - p).Cross(r - p).Length() - mass.X * mass.Y) > 0.0001f) continue;
            if (!offen.Remove(feld, out var partner)) { offen[feld] = (i, ecke); continue; }
            if ((ecke + partner.Ecke).DistanceSquaredTo(min + max) > 0.000001f) continue;
            ersetzt[i / 3] = ersetzt[partner.Stelle / 3] = true;
            _felder.Add(feld);
        }
        if (vorher == _felder.Count) return;
        var rest = alt.Where((_, j) => !ersetzt[j / 3]).ToArray();
        if (rest.Length == 0) _felder.RemoveRange(vorher, _felder.Count - vorher);
        else a[(int)Mesh.ArrayType.Index] = rest;
    }

    // Sichtbaren Ausschnitt in Schritten von höchstens 45 cm suchen. Die Kugel um jedes
    // Teilstück schließt auch die Ecken ein. Rückseiten und Ferne behalten zwei Dreiecke.
    private static Rect2 Ausschnitt(Feld f, Vector3 auge, Plane[] ebenen)
    {
        if (f.N.Dot(auge - f.Start) <= 0) return default;
        var spalten = Mathf.CeilToInt(f.Mass.X / 0.45f);
        var zeilen = Mathf.CeilToInt(f.Mass.Y / 0.45f);
        var schritt = f.Mass / new Vector2(spalten, zeilen);
        float radius = schritt.Length() * 0.5f + 0.04f;
        var min = f.Mass;
        var max = Vector2.Zero;
        for (int y = 0; y < zeilen; y++)
            for (int x = 0; x < spalten; x++)
            {
                var links = schritt * new Vector2(x, y);
                var mitte = f.Ort(links + schritt * 0.5f);
                if (mitte.DistanceTo(auge) > Innenrelief.Fern + radius) continue;
                bool sichtbar = true;
                foreach (var ebene in ebenen)
                    if (ebene.DistanceTo(mitte) > radius) { sichtbar = false; break; }
                if (!sichtbar) continue;
                min = min.Min(links);
                max = max.Max(links + schritt);
            }
        return new Rect2(min, max - min);
    }

    public void Aktualisieren(Camera3D kamera)
    {
        var blick = kamera.GlobalTransform;
        var bild = kamera.GetViewport().GetVisibleRect().Size;
        if (_stein.Mesh != null && (!_relief.Verschieben || (bild == _bild && blick.Origin.DistanceSquaredTo(_blick.Origin) < 0.09f
            && blick.Basis.Z.Dot(_blick.Basis.Z) > 0.995f))) return;
        _blick = blick;
        _bild = bild;
        var lokal = _raum.GlobalTransform.AffineInverse();
        var auge = lokal * blick.Origin;
        var ebenen = kamera.GetFrustum().Select(e => lokal * e).ToArray();
        var netz = new Raster();
        int frei = MaxZellen;
        int platten = 0, waende = 0;
        foreach (var f in _felder.OrderBy(f => f.Abstand(auge)))
        {
            var nah = _relief.Verschieben ? Ausschnitt(f, auge, ebenen) : default;
            if (!nah.HasArea() || frei < 4)
            {
                netz.Rechteck(f, Vector2.Zero, f.Mass);
                continue;
            }
            float abstand = f.Abstand(auge);
            float weite = abstand < Innenrelief.Nah ? 0.024f : 0.04f;
            int nx = Math.Max(2, Mathf.CeilToInt(nah.Size.X / weite));
            int ny = Math.Max(2, Mathf.CeilToInt(nah.Size.Y / weite));
            // Bei einer ausgedehnten Wand auch Platz für den Boden lassen.
            int anteil = Math.Min(6500, frei);
            if (nx * ny > anteil)
            {
                float faktor = Mathf.Sqrt((float)anteil / (nx * ny));
                nx = Math.Max(2, (int)(nx * faktor));
                ny = Math.Max(2, (int)(ny * faktor));
            }
            if (nx * ny > frei)
            {
                netz.Rechteck(f, Vector2.Zero, f.Mass);
                continue;
            }
            frei -= nx * ny;
            if (f.N == Vector3.Up) platten++; else waende++;
            var a = nah.Position;
            var b = nah.End;
            netz.Rechteck(f, a, b, nx, ny);
            if (f.N == Vector3.Up)
                foreach (var auflage in _auflagen) auflage.Absetzen(f, a, b, nx, ny, auge, this);
            netz.Rechteck(f, Vector2.Zero, new(f.Mass.X, a.Y));
            netz.Rechteck(f, new(0, b.Y), f.Mass);
            netz.Rechteck(f, new(0, a.Y), new(a.X, b.Y));
            netz.Rechteck(f, new(b.X, a.Y), new(f.Mass.X, b.Y));
        }
        foreach (var auflage in _auflagen) auflage.Uebertragen();
        _stein.Mesh = netz.Bauen();
        if (_protokoll)
            GD.Print($"[innenstein] {_raum.Name} POM={_relief.NurPom}, {_felder.Count} Flächen, Raster: {platten} Platten, {waende} Wände, {(MaxZellen - frei) * 2} Dreiecke, {_auflagen.Count} Auflagen");
    }

    // Lose Halme gehören zum Raum oder zum Hundelager. Läufer und Grabplatten haben
    // eine 8 mm starke Basis. Den unteren Saum am Boden lassen, das Muster mitnehmen.
    private void AuflagenSuchen(MeshInstance3D teil, ArrayMesh netz, Oberflaechendetails details, float y)
    {
        for (int i = 0; i < netz.GetSurfaceCount(); i++)
        {
            if (netz.SurfaceGetMaterial(i)?.ResourceName != "Farben"
                || netz.SurfaceGetFormat(i).HasFlag(Mesh.ArrayFormat.FlagCompressAttributes)) continue;
            var a = netz.SurfaceGetArrays(i);
            var p = a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var farbe = a[(int)Mesh.ArrayType.Color].AsColorArray();
            var normal = a[(int)Mesh.ArrayType.Normal].AsVector3Array();
            var ind = a[(int)Mesh.ArrayType.Index];
            var index = ind.VariantType == Variant.Type.Nil ? Enumerable.Range(0, p.Length).ToArray() : ind.AsInt32Array();
            var gruppen = new List<Auflage>();
            bool Farbe(int k, float r, float g, float b) => Math.Abs(farbe[k].R - r) < .009f
                && Math.Abs(farbe[k].G - g) < .009f && Math.Abs(farbe[k].B - b) < .009f;
            Vector2 Ort(int k) => new(p[k].X, -p[k].Z);
            for (int j = 0; j < index.Length; j += 3)
            {
                int k = index[j], l = index[j + 1], m = index[j + 2];
                if (normal[k].Y < .999f) continue;
                float h = p[k].Y - y;
                if (h is > .001f and < .004f && Farbe(k, .72f, .63f, .40f))
                {
                    // Die Dreiecke eines Halms teilen die Diagonale, auch im entindizierten Netz.
                    var halm = gruppen.LastOrDefault(g => g.Ecken.Any(e => p[e] == p[k] || p[e] == p[l] || p[e] == p[m]));
                    if (halm == null) gruppen.Add(halm = new Auflage(new Rect2(Ort(k), Vector2.Zero)));
                    halm.Feld = halm.Feld.Expand(Ort(k)).Expand(Ort(l)).Expand(Ort(m));
                    halm.Ecken.UnionWith(new[] { k, l, m });
                }
                else if (Math.Abs(h - .008f) < .0005f && (Farbe(k, .55f, .13f, .14f) || Farbe(k, .74f, .64f, .48f)))
                {
                    var feld = new Rect2(Ort(k), Vector2.Zero).Expand(Ort(l)).Expand(Ort(m)).Grow(.0005f);
                    if (gruppen.Any(g => g.Feld.IsEqualApprox(feld))) continue;
                    var platte = new Auflage(feld);
                    for (int e = 0; e < p.Length; e++)
                        if (p[e].Y - y is > .007f and < .012f && feld.HasPoint(Ort(e))
                            && (farbe[e] == farbe[k] || Farbe(e, .32f, .29f, .25f) || Farbe(e, .15f, .20f, .38f)))
                            platte.Ecken.Add(e);
                    gruppen.Add(platte);
                }
            }
            if (gruppen.Count == 0) continue;
            if (teil != _raum)
            {
                _kinder.Add((teil, netz));
                netz = (ArrayMesh)netz.Duplicate();
                teil.Mesh = netz;
                details.Umstellen(teil, kantenVorhanden: true);
            }
            foreach (var g in gruppen)
            {
                g.Ziel = (netz, i, p);
                _auflagen.Add(g);
            }
        }
    }

    // Wie textureLod(..., 0) im Shader, mit Wiederholung und bilinearer Filterung.
    private float Hub(Vector3 ort, Vector3 auge)
    {
        var (alpha, mass, kachel, tiefe) = _boden;
        if (alpha.Length == 0) return 0;
        var uv = new Vector2(ort.X, ort.Z) / kachel * mass - Vector2.One * .5f;
        var f = uv - uv.Floor();
        var a = (Vector2I)uv.Floor().PosMod(mass);
        var b = (a + Vector2I.One) % mass;
        float Zeile(int y) => Mathf.Lerp(alpha[y * mass.X + a.X], alpha[y * mass.X + b.X], f.X);
        return _relief.Auflagehub(Mathf.Lerp(Zeile(a.Y), Zeile(b.Y), f.Y) / 255f, tiefe, auge.DistanceTo(ort));
    }

    private sealed class Auflage(Rect2 feld)
    {
        public Rect2 Feld = feld;
        public readonly HashSet<int> Ecken = new();
        public (ArrayMesh Netz, int Flaeche, Vector3[] Orte) Ziel;
        private float _hub, _vorher;

        // Nur innere Rasterpunkte können sich heben. Die höchste berührte Zelle trägt das ganze Stück.
        public void Absetzen(Feld f, Vector2 a, Vector2 b, int nx, int ny, Vector3 auge, Innenstein stein)
        {
            var start = new Vector2(f.Start.X, -f.Start.Z);
            var schnitt = Feld.Intersection(new Rect2(start + a, b - a));
            if (!schnitt.HasArea()) return;
            var schritt = (b - a) / new Vector2(nx, ny);
            var von = ((schnitt.Position - start - a) / schritt).Floor().Max(Vector2.One);
            var bis = ((schnitt.End - start - a) / schritt).Ceil().Min(new Vector2(nx - 1, ny - 1));
            for (int y = (int)von.Y; y <= bis.Y; y++)
                for (int x = (int)von.X; x <= bis.X; x++)
                    _hub = Math.Max(_hub, stein.Hub(f.Ort(a + schritt * new Vector2(x, y)), auge));
        }

        public void Uebertragen()
        {
            // Positionspuffer ohne Kompression: nur Y im jeweiligen XYZ-Tripel ändern.
            if (_hub != _vorher)
                foreach (int i in Ecken)
                    Ziel.Netz.SurfaceUpdateVertexRegion(Ziel.Flaeche, (3 * i + 1) * sizeof(float), BitConverter.GetBytes(Ziel.Orte[i].Y + _hub));
            _vorher = _hub;
            _hub = 0;
        }
    }

    private sealed class Raster
    {
        private readonly List<Vector3> _orte = new(), _normalen = new();
        private readonly List<Vector2> _uv = new(), _gewicht = new();
        private readonly List<Color> _farben = new();
        private readonly List<int> _index = new();

        public void Rechteck(Feld f, Vector2 a, Vector2 b, int nx = 1, int ny = 1)
        {
            if (b.X - a.X < 0.00001f || b.Y - a.Y < 0.00001f) return;
            for (int y = 0; y <= ny; y++)
                for (int x = 0; x <= nx; x++)
                {
                    var p = a + (b - a) * new Vector2((float)x / nx, (float)y / ny);
                    int i = _orte.Count;
                    _orte.Add(f.Ort(p));
                    _normalen.Add(f.N);
                    _farben.Add(f.Farbe);
                    _uv.Add(new(0, 3 + 16 * (f.Schicht + 1)));
                    _gewicht.Add(new(x == 0 || x == nx || y == 0 || y == ny ? 0 : 1, 0));
                    if (x == 0 || y == 0) continue;
                    int oben = i - nx - 1;
                    _index.Add(oben - 1); _index.Add(i - 1); _index.Add(i);
                    _index.Add(oben - 1); _index.Add(i); _index.Add(oben);
                }
        }

        public ArrayMesh Bauen()
        {
            var a = new Godot.Collections.Array();
            a.Resize((int)Mesh.ArrayType.Max);
            a[(int)Mesh.ArrayType.Vertex] = _orte.ToArray();
            a[(int)Mesh.ArrayType.Normal] = _normalen.ToArray();
            a[(int)Mesh.ArrayType.Color] = _farben.ToArray();
            a[(int)Mesh.ArrayType.TexUV] = _uv.ToArray();
            a[(int)Mesh.ArrayType.TexUV2] = _gewicht.ToArray();
            a[(int)Mesh.ArrayType.Index] = _index.ToArray();
            var netz = new ArrayMesh();
            netz.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a);
            return netz;
        }
    }
}
