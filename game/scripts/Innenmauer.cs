using Godot;
using NVector2 = System.Numerics.Vector2;
using NVector3 = System.Numerics.Vector3;

namespace Reichsgilde;

/// <summary>
/// Wand und Boden der Schmiede Stufe 1 im Raum mit der Reliefbibliothek (Regeln: <see cref="Innenflaeche"/>). Die Flächen, die man im Raum sehen kann,
/// kommen aus den Netzen des Modells in ein gemeinsames Netz (je Schicht eine Fläche), der Rest behält seinen Stoff. Ab Hoch zeigt der Shader die Fugen
/// mit Parallax, in Ultra bekommen die Blöcke vor der Kamera wie bei <see cref="Innenstein"/> ein Raster, das er verschiebt
/// (höchstens 24.000 Dreiecke, <see cref="Reliefnetz"/>). Außenmodell, Fernstufe und Baustelle benutzen eigene Knoten und bleiben unberührt.
/// </summary>
internal sealed class Innenmauer
{
    private const int MaxZellen = 12000;
    private const float Spiel = 0.25f; // so weit darf sich die Kamera bewegen, ehe die Blöcke neu gewählt werden

    private readonly Reliefstufe _stufe;
    private readonly MeshInstance3D _raum, _mauer;
    private readonly Reliefnetz _netz = new();
    private readonly List<(MeshInstance3D Teil, Mesh Original)> _teile = new();
    private readonly List<(Reliefstoff Regel, ShaderMaterial Stoff)> _stoffe = new();
    private readonly bool _protokoll = OS.GetCmdlineUserArgs().Contains("--innenlog=1");
    private HashSet<Reliefnetz.Stueck>? _fein;
    private Transform3D _blick;
    private Vector2 _bild;

    private Innenmauer(MeshInstance3D raum, Reliefstufe stufe)
    {
        _raum = raum;
        _stufe = stufe;
        _mauer = new MeshInstance3D { Name = "Innenmauer", Layers = raum.Layers, CastShadow = raum.CastShadow, GIMode = raum.GIMode };
        _mauer.SetMeta(Oberflaechendetails.OhneKanten, true);
    }

    /// <param name="flaechen">Knoten, Fläche und Regel aus <see cref="Innenflaeche.Stoff"/>.</param>
    /// <param name="blicke">Alle Blickpunkte des Raums (Welt): Was von keinem aus zu sehen ist, bleibt im alten Netz.</param>
    public static Innenmauer? Anlegen(MeshInstance3D raum, IReadOnlyList<(MeshInstance3D Teil, int Flaeche, Reliefstoff Regel)> flaechen,
        IReadOnlyList<Vector3> blicke, Oberflaechendetails details, Reliefstufe stufe)
    {
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        var mauer = new Innenmauer(raum, stufe);
        var nachRaum = raum.GlobalTransform.AffineInverse();
        var augen = blicke.Select(p => Zahlen(nachRaum * p)).ToList();
        foreach (var gruppe in flaechen.GroupBy(f => f.Teil))
        {
            var teil = gruppe.Key;
            if (teil.Mesh is not ArrayMesh original || teil.Skin != null || original.GetBlendShapeCount() != 0) continue;
            var lage = nachRaum * teil.GlobalTransform;
            var neu = new Dictionary<int, Godot.Collections.Array>();
            foreach (var (_, flaeche, regel) in gruppe)
            {
                int schicht = mauer._stoffe.FindIndex(s => s.Regel == regel);
                if (schicht < 0)
                {
                    if (details.InnenreliefStoff(regel, stufe) is not { } stoff) continue;
                    schicht = mauer._stoffe.Count;
                    mauer._stoffe.Add((regel, stoff));
                }
                var a = original.SurfaceGetArrays(flaeche);
                if (a[(int)Mesh.ArrayType.TexUV].VariantType == Variant.Type.Nil) continue;
                var orte = a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                var ind = a[(int)Mesh.ArrayType.Index];
                var index = ind.VariantType == Variant.Type.Nil ? Enumerable.Range(0, orte.Length).ToArray() : ind.AsInt32Array();
                var genommen = mauer._netz.Dazu(orte.Select(p => Zahlen(lage * p)).ToArray(),
                    a[(int)Mesh.ArrayType.Normal].AsVector3Array().Select(n => Zahlen(lage.Basis * n)).ToArray(),
                    a[(int)Mesh.ArrayType.TexUV].AsVector2Array().Select(u => new NVector2(u.X, u.Y)).ToArray(), index, schicht, augen);
                var rest = index.Where((_, i) => !genommen[i / 3]).ToArray();
                if (rest.Length == index.Length) continue;
                // Leere Flächen gibt es nicht: Ein Dreieck ohne Ausdehnung hält den Platz, damit die übrigen Flächen ihre Nummer behalten.
                a[(int)Mesh.ArrayType.Index] = rest.Length > 0 ? rest : new[] { index[0], index[0], index[0] };
                neu[flaeche] = a;
            }
            if (neu.Count == 0) continue;
            var netz = new ArrayMesh();
            for (int i = 0; i < original.GetSurfaceCount(); i++)
            {
                netz.AddSurfaceFromArrays(original.SurfaceGetPrimitiveType(i), neu.TryGetValue(i, out var a) ? a : original.SurfaceGetArrays(i),
                    flags: original.SurfaceGetFormat(i));
                netz.SurfaceSetMaterial(i, original.SurfaceGetMaterial(i));
            }
            mauer._teile.Add((teil, original));
            Tauschen(teil, netz, details);
        }
        if (mauer._teile.Count == 0)
        {
            mauer._mauer.Free();
            return null;
        }
        mauer._netz.Fertig();
        for (int i = 0; i < mauer._stoffe.Count; i++)
            if (mauer._netz.Stuecke.Find(s => s.Schicht == i) is { } erstes) mauer._stoffe[i].Stoff.SetShaderParameter("innen_kachel", erstes.Kachel);
        raum.AddChild(mauer._mauer);
        if (mauer._protokoll)
            GD.Print($"[innenmauer] {raum.Name}: Stufe {stufe}, {mauer._teile.Count} Teile, {mauer._netz.Stuecke.Count} Blöcke, angelegt in {uhr.Elapsed.TotalMilliseconds:F1} ms");
        return mauer;
    }

    // Ein neues Netz fängt die Überschreibungen der Stoffe neu an (Eckquader, Fenster): vorher merken, nachher wieder setzen.
    private static void Tauschen(MeshInstance3D teil, Mesh netz, Oberflaechendetails details)
    {
        var stoffe = Enumerable.Range(0, teil.GetSurfaceOverrideMaterialCount()).Select(teil.GetSurfaceOverrideMaterial).ToArray();
        teil.Mesh = netz;
        for (int i = 0; i < stoffe.Length; i++) teil.SetSurfaceOverrideMaterial(i, stoffe[i]);
        details.Umstellen(teil, kantenVorhanden: true);
    }

    public void Zuruecksetzen(Oberflaechendetails details)
    {
        if (!GodotObject.IsInstanceValid(_raum)) return;
        _mauer.Visible = false;
        _mauer.QueueFree();
        foreach (var (teil, original) in _teile)
            if (GodotObject.IsInstanceValid(teil)) Tauschen(teil, original, details);
    }

    public void Aktualisieren(Camera3D kamera)
    {
        bool netz = _stufe == Reliefstufe.Netz;
        if (_mauer.Mesh != null && !netz) return;
        var blick = kamera.GlobalTransform;
        if (netz)
            foreach (var (_, stoff) in _stoffe) stoff.SetShaderParameter("innen_auge", blick.Origin);
        var bild = kamera.GetViewport().GetVisibleRect().Size;
        if (_mauer.Mesh != null && bild == _bild && blick.Origin.DistanceSquaredTo(_blick.Origin) < Spiel * Spiel
            && blick.Basis.Z.Dot(_blick.Basis.Z) > 0.998f) return;
        _blick = blick;
        _bild = bild;
        var fein = new HashSet<Reliefnetz.Stueck>();
        if (netz)
        {
            var lokal = _raum.GlobalTransform.AffineInverse();
            var ebenen = kamera.GetFrustum().Select(e => lokal * e).ToArray();
            fein = _netz.Waehlen(Zahlen(lokal * blick.Origin), Innenrelief.Fern, Spiel, MaxZellen,
                s => ebenen.All(e => e.DistanceTo(new Vector3(s.Mitte.X, s.Mitte.Y, s.Mitte.Z)) < s.Radius + 0.3f), out float fern);
            foreach (var (_, stoff) in _stoffe) stoff.SetShaderParameter("innen_abstand", new Vector2(fern * 0.6f, fern));
            if (_fein != null && _fein.SetEquals(fein)) return;
        }
        _fein = fein;
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        var neu = new ArrayMesh();
        int dreiecke = 0;
        for (int i = 0; i < _stoffe.Count; i++)
        {
            var teil = _netz.Bauen(i, fein);
            if (teil.Index.Count == 0) continue;
            neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, Felder(teil));
            neu.SurfaceSetMaterial(neu.GetSurfaceCount() - 1, _stoffe[i].Stoff);
            dreiecke += teil.Index.Count / 3;
        }
        _mauer.Mesh = neu;
        if (_protokoll)
            GD.Print($"[innenmauer] {_raum.Name}: {dreiecke} Dreiecke, davon {fein.Count} feine Blöcke, gebaut in {uhr.Elapsed.TotalMilliseconds:F1} ms");
    }

    private static Godot.Collections.Array Felder(Reliefnetz.Teil teil)
    {
        int n = teil.Ecken.Count;
        var (orte, normalen, tangenten, uv, gewicht) = (new Vector3[n], new Vector3[n], new float[4 * n], new Vector2[n], new Vector2[n]);
        for (int i = 0; i < n; i++)
        {
            var e = teil.Ecken[i];
            orte[i] = new(e.Ort.X, e.Ort.Y, e.Ort.Z);
            normalen[i] = new(e.Normale.X, e.Normale.Y, e.Normale.Z);
            (tangenten[4 * i], tangenten[4 * i + 1], tangenten[4 * i + 2], tangenten[4 * i + 3]) = (e.Tangente.X, e.Tangente.Y, e.Tangente.Z, e.Tangente.W);
            uv[i] = new(e.Uv.X, e.Uv.Y);
            gewicht[i] = new(e.Gewicht, 0);
        }
        var a = new Godot.Collections.Array();
        a.Resize((int)Mesh.ArrayType.Max);
        a[(int)Mesh.ArrayType.Vertex] = orte;
        a[(int)Mesh.ArrayType.Normal] = normalen;
        a[(int)Mesh.ArrayType.Tangent] = tangenten;
        a[(int)Mesh.ArrayType.TexUV] = uv;
        a[(int)Mesh.ArrayType.TexUV2] = gewicht;
        a[(int)Mesh.ArrayType.Index] = teil.Index.ToArray();
        return a;
    }

    private static NVector3 Zahlen(Vector3 p) => new(p.X, p.Y, p.Z);
}
