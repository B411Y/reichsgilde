using System.Collections.Generic;
using System.Linq;
using Godot;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Dreieckswimpel an Schnüren zum Festmarkt (Teil der <c>partial class Stadtansicht</c>; Nutzer, 26.12.2026): vorerst nur am Alten Markt in Köln.
/// Orte und Rechnung in <see cref="Festwimpel"/>. Die Wimpel werden einmal angelegt und nur sichtbar geschaltet; im Wind bewegt sie allein der Shader
/// <c>wimpel.gdshader</c> (steht still, wenn der Spieler die Fahnen abschaltet). Alles entsteht beim Laden der Stadt; neu gehängt wird nur, wenn sich eine Häuserzeile ändert
/// und dadurch ein Haken wandert oder wegfällt.
/// </summary>
public partial class Stadtansicht
{
    private static readonly Color[] WimpelFarben =
    {
        new(0.70f, 0.14f, 0.12f), new(0.86f, 0.66f, 0.18f), new(0.80f, 0.72f, 0.56f), new(0.18f, 0.30f, 0.58f), new(0.20f, 0.45f, 0.24f), new(0.56f, 0.38f, 0.22f),
    };

    private Node3D? _wimpel;
    private readonly List<MeshInstance3D> _wimpelNetze = new();
    private MarktplatzAnsicht? _wimpelPlatz;
    private ulong _wimpelHaeuser;
    private Vector3?[]? _wimpelHaken;
    private bool _wimpelGesucht;

    /// <summary>
    /// Am Ende des Aufbaus und jedes Bild (auch in der Pause): nach einer geänderten Häuserzeile sofort die Haken prüfen, sichtbar nur, solange der Kern den
    /// Festmarkt meldet.
    /// </summary>
    private void FestwimpelAktualisieren(Stadtwirtschaft w)
    {
        if (!_wimpelGesucht)
        {
            _wimpelGesucht = true;
            if (w.Karte?.Kennung == "koeln") _wimpelPlatz = _maerkte.FirstOrDefault(m => m.Gebaeude.Kennung == "MarktNord");
            if (_wimpelPlatz is not null) WimpelAnlegen(_wimpelPlatz);
        }
        if (_wimpel is null || !_wohnhaeuserGebaut) return; // erst hängen, wenn die Häuserzeilen stehen (nur einmal beim Laden)
        _wimpel.Visible = w.Jahreszeiten.FestmarktJetzt is not null;
        WimpelImWeg(_wimpel.Visible);
        var haeuser = 1UL;
        foreach (var (knoten, _) in _zeilenAbschnitte.Values)
            if (IsInstanceValid(knoten)) haeuser = haeuser * 31 + knoten.GetInstanceId();
        if (haeuser == _wimpelHaeuser) return;
        _wimpelHaeuser = haeuser;
        WimpelHaengen();
    }

    private Transform3D WimpelLage => new(_wimpelPlatz!.Lage.Basis.Orthonormalized(), _wimpelPlatz.Mitte + new Vector3(0, _wimpelPlatz.Hoehe, 0));

    /// <summary>Die Stangen (bleiben, wie sie sind); Schnüre und Wimpel hängt <see cref="WimpelHaengen"/> auf.</summary>
    private void WimpelAnlegen(MarktplatzAnsicht platz)
    {
        _wimpel = new Node3D { Name = "Festwimpel", Visible = false, Transform = WimpelLage };
        AddChild(_wimpel);
        var holz = Neues();
        foreach (var (x, z) in Festwimpel.Stangen)
            Rohr(holz, new Vector3(x, 0, z), new Vector3(x, Festwimpel.Stangenhoehe + 0.15f, z), Festwimpel.Stangenradius, 6);
        _wimpel.AddChild(new MeshInstance3D { Name = "Stangen", Mesh = holz.Commit(), MaterialOverride = Stoff(new Color(0.36f, 0.25f, 0.16f)) });
    }

    private bool _wimpelImWeg;

    /// <summary>Solange die Stangen stehen, sind sie Hindernisse der freien Fläche: Wege über den Platz gehen um sie herum (Stadtansicht.Marktbummel.cs).</summary>
    private void WimpelImWeg(bool stehen)
    {
        if (stehen == _wimpelImWeg || _wimpelPlatz?.Flaeche is not { } f) return;
        _wimpelImWeg = stehen;
        var lage = WimpelLage;
        foreach (var (x, z) in Festwimpel.Stangen)
        {
            var ort = lage * new Vector3(x, 0, z);
            if (stehen) f.Kreis(ort.X, ort.Z, Festwimpel.Stangenradius);
            else f.OhneKreis(ort.X, ort.Z, Festwimpel.Stangenradius);
        }
        if (!Marktflaeche.NetzAus) f.Vorbereiten(FlaecheFrei); // das Wegenetz gleich neu, nicht erst beim nächsten Weg
    }

    /// <summary>Sucht an jedem Haken die Wand. Nur wenn sich daran etwas ändert, entstehen die Netze neu; ohne Treffer bleibt die Schnur weg.</summary>
    private void WimpelHaengen()
    {
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        var haken = new Vector3?[Festwimpel.Hausschnuere.Length];
        for (var i = 0; i < haken.Length; i++)
        {
            var (von, x, y, z, _) = Festwimpel.Hausschnuere[i];
            haken[i] = WandTreffer(Stangenspitze(von) - new Vector3(0, 0.05f, 0), new Vector3(x, y, z));
        }
        if (_wimpelHaken is not null && haken.SequenceEqual(_wimpelHaken)) return;
        _wimpelHaken = haken;
        foreach (var netz in _wimpelNetze)
        {
            _wimpel!.RemoveChild(netz); // sonst bekämen die neuen Netze Ersatznamen
            netz.QueueFree();
        }
        _wimpelNetze.Clear();

        var lage = _wimpel!.Transform;
        float Boden(Vector3 a, Vector3 b, float t) => Mathf.Max(0, AufBoden(lage * a.Lerp(b, t), 0f).Y - lage.Origin.Y);
        var seil = Neues();
        var eisen = Neues();
        var ecken = new List<Vector3>();
        var normalen = new List<Vector3>();
        var uv = new List<Vector2>();
        var uv2 = new List<Vector2>();
        var farben = new List<Color>();
        var indizes = new List<int>();
        var schnuere = Festwimpel.Schnuere.Select(s => (A: Stangenspitze(s.Von), B: Stangenspitze(s.Nach), Wand: (Vector3?)null)).Select((s, i) => (s.A, s.B, s.Wand, Nummer: i, Frei: Festwimpel.Randfrei)).ToList();
        for (var i = 0; i < haken.Length; i++)
        {
            if (haken[i] is not { } wand) continue;
            var (von, _, _, _, frei) = Festwimpel.Hausschnuere[i];
            var a = Stangenspitze(von) - new Vector3(0, 0.05f, 0);
            // die Nummer bleibt, auch wenn eine andere Hausschnur fehlt: dieselbe Farbfolge
            schnuere.Add((a, wand - (wand - a).Normalized() * Festwimpel.Hakenlaenge, wand, Festwimpel.Schnuere.Length + i, frei));
        }
        foreach (var (a, b, wand, nummer, frei) in schnuere)
        {
            var laenge = new Vector2(b.X - a.X, b.Z - a.Z).Length();
            if (Festwimpel.Durchhang(a.Y, b.Y, laenge, t => Boden(a, b, t)) is not { } durch) continue;
            Vector3 Punkt(float t) => new(Mathf.Lerp(a.X, b.X, t), Festwimpel.Hoehe(a.Y, b.Y, durch, t), Mathf.Lerp(a.Z, b.Z, t));
            for (var i = 0; i < Festwimpel.Schnurstuecke; i++)
                Rohr(seil, Punkt(i / (float)Festwimpel.Schnurstuecke), Punkt((i + 1) / (float)Festwimpel.Schnurstuecke), Festwimpel.Schnurradius, 3);
            if (wand is { } w)
            {
                // Haken: ein Eisenstift in der Wand mit einem kurzen Quersteg, an dem die Schnur liegt
                var dir = (w - b).Normalized();
                Rohr(eisen, b - dir * 0.02f, w + dir * 0.03f, 0.025f, 5);
                Rohr(eisen, b - new Vector3(0, 0.07f, 0), b + new Vector3(0, 0.07f, 0), 0.022f, 5);
            }
            foreach (var wimpel in Festwimpel.Aufreihen(a.DistanceTo(b), nummer, WimpelFarben.Length, frei))
            {
                var mitte = wimpel.Mitte / a.DistanceTo(b);
                var halb = wimpel.Breite / 2 / a.DistanceTo(b);
                var (links, rechts, oben) = (Punkt(mitte - halb), Punkt(mitte + halb), Punkt(mitte));
                var laengs = new Vector3(rechts.X - links.X, 0, rechts.Z - links.Z).Normalized();
                var quer = laengs.Cross(Vector3.Up);
                var spitze = oben + new Vector3(0, -wimpel.Tiefe, 0) + laengs * wimpel.Spitze;
                var farbe = WimpelFarben[wimpel.Farbe];
                var basis = ecken.Count;
                for (var j = 0; j < 4; j++)
                    for (var i = 0; i < 3; i++)
                    {
                        float u = j / 3f, v = i / 2f;
                        ecken.Add(links.Lerp(rechts, v).Lerp(spitze, u));
                        normalen.Add(quer);
                        uv.Add(new Vector2(u, v));
                        uv2.Add(new Vector2(wimpel.Tiefe, wimpel.Breite));
                        farben.Add(new Color(farbe.R, farbe.G, farbe.B, wimpel.Phase));
                    }
                for (var j = 0; j < 3; j++)
                    for (var i = 0; i < 2; i++)
                    {
                        var k = basis + j * 3 + i;
                        indizes.AddRange(new[] { k, k + 1, k + 4 });
                        if (j < 2) indizes.AddRange(new[] { k, k + 4, k + 3 });
                    }
            }
        }

        var felder = new Godot.Collections.Array();
        felder.Resize((int)Mesh.ArrayType.Max);
        felder[(int)Mesh.ArrayType.Vertex] = ecken.ToArray();
        felder[(int)Mesh.ArrayType.Normal] = normalen.ToArray();
        felder[(int)Mesh.ArrayType.TexUV] = uv.ToArray();
        felder[(int)Mesh.ArrayType.TexUV2] = uv2.ToArray();
        felder[(int)Mesh.ArrayType.Color] = farben.ToArray();
        felder[(int)Mesh.ArrayType.Index] = indizes.ToArray();
        var tuch = new ArrayMesh();
        tuch.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, felder);
        tuch.CustomAabb = tuch.GetAabb().Grow(0.6f); // Ausschlag im Wind
        Dazu("Wimpel", tuch, new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/shader/wimpel.gdshader") }, true);
        Dazu("Schnuere", seil.Commit(), Stoff(new Color(0.30f, 0.23f, 0.15f)), false);
        if (haken.Any(h => h is not null)) Dazu("Haken", eisen.Commit(), Stoff(new Color(0.16f, 0.15f, 0.14f)), false);
        GD.Print($"[festwimpel] gehängt in {uhr.Elapsed.TotalMilliseconds:0} ms, Haken (Abstand zum Sollpunkt, m): " + string.Join(", ",
            haken.Select((h, i) => h is { } t ? t.DistanceTo(new Vector3(Festwimpel.Hausschnuere[i].X, Festwimpel.Hausschnuere[i].Y, Festwimpel.Hausschnuere[i].Z)).ToString("0.00") : "keine Wand")));

        void Dazu(string name, Mesh mesh, Material stoff, bool schatten)
        {
            var netz = new MeshInstance3D
            {
                Name = name, Mesh = mesh, MaterialOverride = stoff,
                CastShadow = schatten ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off,
            };
            _wimpel!.AddChild(netz);
            _wimpelNetze.Add(netz);
        }
    }

    private static Vector3 Stangenspitze(int i) => new(Festwimpel.Stangen[i].X, Festwimpel.Stangenhoehe, Festwimpel.Stangen[i].Z);

    /// <summary>
    /// Wo trifft die Schnur, von <paramref name="a"/> her auf den Sollpunkt <paramref name="haken"/> zu (Platzmeter), eine Wand? Der erste Treffer von
    /// <see cref="WimpelSuche"/> davor bis ebenso weit dahinter, sonst null.
    /// </summary>
    private Vector3? WandTreffer(Vector3 a, Vector3 haken)
    {
        var lage = _wimpel!.Transform;
        var ort = lage * haken;
        var dir = (ort - lage * a).Normalized();
        var (von, bis) = (ort - dir * WimpelSuche, ort + dir * WimpelSuche);
        Vector3? erster = null;
        var haeuser = _zeilenAbschnitte.Values.Where(z => IsInstanceValid(z.Knoten)).Select(z => z.Knoten.GetNodeOrNull<MeshInstance3D>("Netz"))
            .Append(GetNodeOrNull<MeshInstance3D>("koelner_rathaus/Haus"));
        foreach (var haus in haeuser)
        {
            if (haus?.Mesh is null) continue;
            var zurueck = haus.GlobalTransform.AffineInverse();
            var (p, q) = (zurueck * von, zurueck * bis);
            if (!haus.GetAabb().Grow(0.2f).IntersectsSegment(p, q)) continue;
            var f = haus.Mesh.GetFaces();
            for (var i = 0; i + 2 < f.Length; i += 3)
            {
                var t = Geometry3D.SegmentIntersectsTriangle(p, q, f[i], f[i + 1], f[i + 2]);
                if (t.VariantType == Variant.Type.Nil) continue;
                var welt = haus.GlobalTransform * t.AsVector3();
                if (erster is null || welt.DistanceSquaredTo(von) < erster.Value.DistanceSquaredTo(von)) erster = welt;
            }
        }
        return erster is { } e ? lage.AffineInverse() * e : null;
    }

    /// <summary>So weit (Meter) vor und hinter dem Sollpunkt wird die Wand gesucht.</summary>
    private const float WimpelSuche = 1.5f;

    private static SurfaceTool Neues()
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        return st;
    }

    private static void Rohr(SurfaceTool st, Vector3 a, Vector3 b, float radius, int seiten)
    {
        var d = (b - a).Normalized();
        var q = d.Cross(Mathf.Abs(d.Y) < 0.95f ? Vector3.Up : Vector3.Right).Normalized();
        var h = q.Cross(d);
        for (var i = 0; i < seiten; i++)
        {
            Vector3 Rund(int k) => q * Mathf.Cos(Mathf.Tau * k / seiten) + h * Mathf.Sin(Mathf.Tau * k / seiten);
            var (n0, n1) = (Rund(i), Rund(i + 1));
            foreach (var (ort, n) in new[] { (a, n0), (b, n1), (b, n0), (a, n0), (a, n1), (b, n1) })
            {
                st.SetNormal(n);
                st.AddVertex(ort + n * radius);
            }
        }
    }
}
