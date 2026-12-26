using Godot;
using NVector2 = System.Numerics.Vector2;
using NVector3 = System.Numerics.Vector3;

namespace Reichsgilde;

/// <summary>
/// Wand und Boden der Schmiede Stufe 1 im Raum mit der Reliefbibliothek (Regeln: <see cref="Innenflaeche"/>). Ihre Flächen kommen aus den Netzen des Modells
/// in ein gemeinsames Netz (je Schicht eine Fläche, <see cref="Reliefnetz"/>), die Fugen zeigt der Shader. Das Netz entsteht einmal je Raum in kleinen
/// Schritten und bleibt danach fest: Kamera und Grafikstufe ändern nur Werte des Stoffs. Außenmodell, Fernstufe und Baustelle benutzen eigene Knoten.
/// </summary>
internal sealed class Innenmauer
{
    private readonly MeshInstance3D _raum;
    private readonly IReadOnlyList<(MeshInstance3D Teil, int Flaeche, Reliefstoff Regel)> _flaechen;
    private readonly List<NVector3> _augen;
    private readonly List<(MeshInstance3D Teil, Mesh Alt, Mesh Neu)> _teile = new();
    private readonly List<Reliefstoff> _regeln = new();
    private readonly IEnumerator<int> _aufbau;
    private readonly Oberflaechendetails _details;
    private MeshInstance3D? _mauer;
    private (Reliefstufe Stufe, int Schritte) _gezeigt;
    private int _bilder;
    private double _laengstes, _summe;

    public bool Fertig { get; private set; }

    /// <param name="flaechen">Knoten, Fläche und Regel aus <see cref="Innenflaeche.Stoff"/>.</param>
    /// <param name="blicke">Alle Blickpunkte des Raums (Welt): Was von keinem aus zu sehen ist, bekommt kein Relief.</param>
    public Innenmauer(MeshInstance3D raum, IReadOnlyList<(MeshInstance3D Teil, int Flaeche, Reliefstoff Regel)> flaechen, IEnumerable<Vector3> blicke, Oberflaechendetails details)
    {
        (_raum, _flaechen, _details) = (raum, flaechen, details);
        var nachRaum = raum.GlobalTransform.AffineInverse();
        _augen = blicke.Select(p => Zahlen(nachRaum * p)).ToList();
        _aufbau = Aufbauen().GetEnumerator();
    }

    /// <summary>Arbeitet am Aufbau weiter, höchstens <paramref name="ms"/> Millisekunden (ein angefangener Schritt läuft zu Ende). Wahr, wenn alles steht.</summary>
    public bool Weiter(double ms)
    {
        if (Fertig) return true;
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        do Fertig = !_aufbau.MoveNext(); while (!Fertig && uhr.Elapsed.TotalMilliseconds < ms);
        _bilder++;
        _summe += uhr.Elapsed.TotalMilliseconds;
        _laengstes = Math.Max(_laengstes, uhr.Elapsed.TotalMilliseconds);
        if (Fertig && OS.GetCmdlineUserArgs().Contains("--innenlog=1"))
            GD.Print($"[innenmauer] {_raum.Name}: {Dreiecke()} Dreiecke, Aufbau {_summe:F1} ms in {_bilder} Bildern, längstes {_laengstes:F1} ms");
        return Fertig;
    }

    private int Dreiecke()
    {
        int summe = 0;
        for (int i = 0; _mauer?.Mesh is ArrayMesh netz && i < netz.GetSurfaceCount(); i++) summe += netz.SurfaceGetArrayIndexLen(i) / 3;
        return summe;
    }

    private IEnumerable<int> Aufbauen()
    {
        var netz = new Reliefnetz();
        var nachRaum = _raum.GlobalTransform.AffineInverse();
        foreach (var gruppe in _flaechen.GroupBy(f => f.Teil))
        {
            var teil = gruppe.Key;
            if (teil.Mesh is not ArrayMesh original || teil.Skin != null || original.GetBlendShapeCount() != 0) continue;
            var lage = nachRaum * teil.GlobalTransform;
            var leer = new Dictionary<int, Godot.Collections.Array>();
            foreach (var (_, flaeche, regel) in gruppe)
            {
                if (_details.InnenreliefStoff(regel) is null) continue;
                var a = original.SurfaceGetArrays(flaeche);
                if (a[(int)Mesh.ArrayType.TexUV].VariantType == Variant.Type.Nil) continue;
                if (!_regeln.Contains(regel)) _regeln.Add(regel);
                var orte = a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                var ind = a[(int)Mesh.ArrayType.Index];
                var index = ind.VariantType == Variant.Type.Nil ? Enumerable.Range(0, orte.Length).ToArray() : ind.AsInt32Array();
                netz.Dazu(orte.Select(p => Zahlen(lage * p)).ToArray(),
                    a[(int)Mesh.ArrayType.Normal].AsVector3Array().Select(n => Zahlen(lage.Basis * n)).ToArray(),
                    a[(int)Mesh.ArrayType.TexUV].AsVector2Array().Select(u => new NVector2(u.X, u.Y)).ToArray(), index, _regeln.IndexOf(regel), _augen);
                // Ein Dreieck ohne Ausdehnung hält den Platz, damit die übrigen Flächen des Netzes ihre Nummer behalten.
                a[(int)Mesh.ArrayType.Index] = new[] { index[0], index[0], index[0] };
                leer[flaeche] = a;
                yield return 0;
            }
            if (leer.Count == 0) continue;
            var rest = new ArrayMesh();
            for (int i = 0; i < original.GetSurfaceCount(); i++)
            {
                rest.AddSurfaceFromArrays(original.SurfaceGetPrimitiveType(i), leer.TryGetValue(i, out var a) ? a : original.SurfaceGetArrays(i),
                    flags: original.SurfaceGetFormat(i));
                rest.SurfaceSetMaterial(i, original.SurfaceGetMaterial(i));
                yield return 0;
            }
            _teile.Add((teil, original, rest));
        }
        if (_teile.Count == 0) yield break;
        foreach (int schritt in netz.Bauen()) yield return schritt;
        var mauer = new ArrayMesh();
        for (int i = 0; i < _regeln.Count; i++)
        {
            if (netz.Fertig(i) is not { } teil || _details.InnenreliefStoff(_regeln[i]) is not { } stoff) continue;
            stoff.SetShaderParameter("innen_kachel", netz.Kachel(i));
            mauer.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, Felder(teil));
            mauer.SurfaceSetMaterial(mauer.GetSurfaceCount() - 1, stoff);
            yield return 0;
        }
        _mauer = new MeshInstance3D { Name = "Innenmauer", Mesh = mauer, Visible = false, Layers = _raum.Layers, CastShadow = _raum.CastShadow, GIMode = _raum.GIMode };
        _mauer.SetMeta(Oberflaechendetails.OhneKanten, true);
        _raum.AddChild(_mauer);
    }

    /// <summary>Schaltet zwischen dem alten Aussehen (Aus) und dem Relief um. Erst wirksam, wenn der Aufbau fertig ist.</summary>
    public void Zeigen(Reliefstufe stufe, int schritte)
    {
        if (!Fertig || _mauer is null || !GodotObject.IsInstanceValid(_mauer) || _gezeigt == (stufe, schritte)) return;
        bool an = stufe != Reliefstufe.Aus;
        if (an != _mauer.Visible)
            foreach (var (teil, alt, neu) in _teile)
                if (GodotObject.IsInstanceValid(teil)) Tauschen(teil, an ? neu : alt);
        _mauer.Visible = an;
        _gezeigt = (stufe, schritte);
        foreach (var regel in _regeln)
            if (_details.InnenreliefStoff(regel) is { } stoff)
            {
                stoff.SetShaderParameter("bib_pom", stufe == Reliefstufe.Parallax ? schritte : 0);
                stoff.SetShaderParameter("innen_normale", stufe == Reliefstufe.Parallax ? regel.NormaleNah : regel.NormaleMittel);
            }
    }

    // Ein neues Netz fängt die Überschreibungen der Stoffe neu an (Eckquader, Fenster): vorher merken, nachher wieder setzen.
    private void Tauschen(MeshInstance3D teil, Mesh netz)
    {
        var stoffe = Enumerable.Range(0, teil.GetSurfaceOverrideMaterialCount()).Select(teil.GetSurfaceOverrideMaterial).ToArray();
        teil.Mesh = netz;
        for (int i = 0; i < stoffe.Length; i++) teil.SetSurfaceOverrideMaterial(i, stoffe[i]);
        _details.Umstellen(teil, kantenVorhanden: true);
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
