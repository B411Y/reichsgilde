using Godot;

namespace Reichsgilde;

/// <summary>Stein im gerade gezeigten Modellraum. Das Original mit seinen Kantendaten bleibt unangetastet.
/// Die herausgelösten Rechtecke teilen sich einen Zeichenaufruf. Nur ihr Nahbereich bekommt ein Raster.</summary>
internal sealed class Innenstein
{
    private readonly MeshInstance3D _raum, _stein;
    private readonly ArrayMesh _original;
    private readonly List<Feld> _felder = new();
    private readonly bool _nurPom = OS.GetCmdlineUserArgs().Contains("--innenrelief=pom");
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

    private Innenstein(MeshInstance3D raum, ArrayMesh original, ShaderMaterial stoff)
    {
        _raum = raum;
        _original = original;
        _stein = new MeshInstance3D { Name = "Innenstein", Layers = raum.Layers, MaterialOverride = stoff,
            CastShadow = raum.CastShadow, ExtraCullMargin = 0.02f };
    }

    public static Innenstein? Anlegen(MeshInstance3D raum, Oberflaechendetails details)
    {
        if (raum.Mesh is not ArrayMesh original || raum.MaterialOverride != null || raum.Skin != null
            || original.GetBlendShapeCount() != 0 || details.InnensteinStoff(out int boden, out int wand) is not { } stoff) return null;
        var stein = new Innenstein(raum, original, stoff);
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
                if (mitte.DistanceTo(auge) > 4f + radius) continue;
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
        if (_stein.Mesh != null && (_nurPom || (bild == _bild && blick.Origin.DistanceSquaredTo(_blick.Origin) < 0.09f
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
            var nah = _nurPom ? default : Ausschnitt(f, auge, ebenen);
            if (!nah.HasArea() || frei < 4)
            {
                netz.Rechteck(f, Vector2.Zero, f.Mass);
                continue;
            }
            float abstand = f.Abstand(auge);
            float weite = abstand < 2.2f ? 0.024f : 0.04f;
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
            netz.Rechteck(f, Vector2.Zero, new(f.Mass.X, a.Y));
            netz.Rechteck(f, new(0, b.Y), f.Mass);
            netz.Rechteck(f, new(0, a.Y), new(a.X, b.Y));
            netz.Rechteck(f, new(b.X, a.Y), new(f.Mass.X, b.Y));
        }
        _stein.Mesh = netz.Bauen();
        if (_protokoll)
            GD.Print($"[innenstein] {_raum.Name} POM={_nurPom}, {_felder.Count} Flächen, Raster: {platten} Platten, {waende} Wände, {(MaxZellen - frei) * 2} Dreiecke");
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
