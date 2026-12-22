using System.Runtime.CompilerServices;
using Godot;
using Reichsgilde.Core.Dynastie;

namespace Reichsgilde;

// ═════════════════════════════════════════════════════════════════════════════
//  Versehrungen an der Figur (VS-1, kleine Abnahme): Beinverband aus Leinen und Augenklappe
//
//  Das Rezept trägt das Versehrungsbild des Kerns (FigurRezept.Versehrung); Versehrungsanbau.cs sagt, was angebaut wird. Die Teile
//  (game/assets/modelle/figuren/versehrung/*.glb, mit Sculta geformt, tools/modelle/versehrung/) liegen im Modellraum des Körpers in der
//  Ruhelage und hängen wie die Kleidung an der Haut des Körpers: dieselbe Skin. Die Klappe hängt ganz am Kopf, die Leinenbahn übernimmt die
//  Gewichte der Haut darunter. Das grobe Bein des Arbeitsmodells wird dafür quer geteilt (WadeTeilen), sonst stieße es beim Beugen durch.
//  Gebaut für den Menschenmann: Stadtkörper m_m1 (Verband und Klappe) und Arbeitsmodell passant_probe (Verband). Die gebackenen
//  Fernstufen (VAT) zeigen noch nichts. Bildprobe für Entwickler: --entwickler=1 --versehrungsbild=… --versehrungsseite=… .
// ═════════════════════════════════════════════════════════════════════════════

public partial class Stadtansicht
{
    /// <summary>Die gestellte Bildprobe (nur mit <c>--entwickler=1</c>, nicht gespeichert); null = das Bild des Kerns.</summary>
    internal static readonly Versehrungsbild? VersehrungsProbe = Wasserarten.Startoption("entwickler") == "1"
        ? Versehrungsdarstellung.Bildprobe(Wasserarten.Startoption("versehrungsbild"), Wasserarten.Startoption("versehrungsseite")) : null;

    private readonly ConditionalWeakTable<Figur, Versehrungsanbau> _versehrte = new();
    private static StandardMaterial3D? _leinen;
    private static readonly Dictionary<(ulong Netz, string Teil), Mesh> _wadenNetze = new(), _bahnNetze = new();

    /// <summary>Das Rezept einer Familienperson mit ihrem Versehrungsbild (beim Öffnen des Raums gelesen; Bildprobe geht vor).</summary>
    private static FigurRezept MitVersehrung(FigurRezept r, Familienbuch buch, Person p) =>
        r with { Versehrung = Versehrungsdarstellung.Lesen(buch, p, VersehrungsProbe) };

    /// <summary>Baut Verband und Klappe an alle Skelette der Figur, die es schon gibt; der Stadtkörper folgt beim Anlegen (<see cref="KoerperAnlegen"/>).</summary>
    private void VersehrungAnlegen(Figur f, Versehrungsbild? bild)
    {
        var an = Versehrungsdarstellung.Anbau(bild);
        if (an.IstLeer) return;
        _versehrte.AddOrUpdate(f, an);
        if (an.Hinken is { } lahm && f.Probe && f.ProbeArt == 0) HinkenAnlegen(f, lahm);
        foreach (var sk in f.Modell.FindChildren("*", nameof(Skeleton3D), true, false).OfType<Skeleton3D>())
            VersehrungAnSkelett(f, sk, null);
        GD.Print($"[versehrung] Figur {f.Nummer}: Verband {an.Verband?.ToString() ?? "-"}, Klappe {an.Klappe?.ToString() ?? "-"}, Hinken {an.Hinken?.ToString() ?? "-"}{(f.KoerperBauen is null ? "" : ", Stadtkörper folgt")}");
    }

    /// <summary>
    /// Die Prüffigur der Bildprobe als Stadtfigur (Stadtkörper mit Gewand und Fernstufe) auf der Messstrecke der Messfiguren: geht 8 m hin und her
    /// bzw. steht. Falsch, wenn dort kein freier Platz ist.
    /// </summary>
    private bool VersehrungsProbefigur(Node3D knoten, FigurRezept r, Vector3 mitte, string clip)
    {
        if (!ProbeAktiv || ProbeMessPlatz(mitte, Vector3.Right, clip == "Gehen" ? 8f : 0f) is not { } platz) return false;
        _probeErbgut[(r.Volk, r.Nummer)] = r.Erbgut;
        if (ProbefigurEinsetzen(knoten, AussehenAusRezept(r), r.Nummer, r.Rolle) is not { } figur) return false;
        VersehrungAnlegen(figur, VersehrungsProbe);
        var tempo = PassantenGang.Profil(figur.ProbeArt, figur.Gang).Tempo * GangMass(figur); // auch lahm: gleiches Tempo, gleiche Ankunft
        _probeMessfiguren.Add(new ProbeMessfigur(knoten, figur, platz.Anfang, Vector3.Right, Math.Max(platz.Strecke, 0.01f), tempo, clip));
        GD.Print(FormattableString.Invariant($"[versehrung] Prüffigur auf der Messstrecke ab ({platz.Anfang.X:0.0}, {platz.Anfang.Z:0.0}), {platz.Strecke:0.0} m, Boden {FussHoehe(platz.Anfang.X, platz.Anfang.Z):0.00} m, {tempo:0.000} m/s"));
        return true;
    }

    /// <summary>
    /// Hinkgang: Das Arbeitsmodell bekommt gleich seinen Hinkclip, der Stadtkörper beim Anlegen (samt eigener gebackener Kleiderbahn).
    /// Sitzen, Stehen und Arbeiten bleiben, wie sie sind; keine Krücke (VS-3).
    /// </summary>
    private void HinkenAnlegen(Figur f, Koerperseite bein)
    {
        f.Hinkt = bein;
        var sk = f.Modell.FindChildren("*", nameof(Skeleton3D), true, false).OfType<Skeleton3D>().FirstOrDefault(s => s.FindBone("Hips") >= 0);
        if (sk is null) return;
        var links = bein == Koerperseite.Links;
        f.Gehclip = _gangbau.HinkenEinrichten(sk, f.Spieler, f.ProbeArt, f.Gang, links, Koerperfaktor(f.ProbeArt));
        if (VersehrungsProbe is not null) GD.Print("[hinkgang] Arbeitsmodell: " + PassantenGangBau.HinkenMessen(sk, f.Spieler.GetAnimation(f.Gehclip), f.ProbeArt, f.Gang, links, Koerperfaktor(f.ProbeArt)));
    }

    /// <summary>Anbau an ein Skelett: Stadtkörper (calf_l, Head) oder Arbeitsmodell (LeftLowerLeg). Nur Menschenmann (Art 0).</summary>
    private void VersehrungAnSkelett(Figur f, Skeleton3D sk, MeshInstance3D? traeger)
    {
        if (!_versehrte.TryGetValue(f, out var an) || f.ProbeArt != 0) return;
        if (sk.GetMeta("versehrung", false).AsBool()) return;
        var stadt = sk.FindBone("calf_l") >= 0;
        if (!stadt && sk.FindBone("LeftLowerLeg") < 0) return;
        traeger ??= f.Modell.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>()
            .Where(m => !m.IsQueuedForDeletion()) // die ungenutzten Gewänder verschwinden erst am Bildende
            .OrderByDescending(m => m.Visible).FirstOrDefault(m => m.Skin is not null && m.GetNodeOrNull(m.Skeleton) == sk
                                 && (stadt ? m.Name.ToString().EndsWith("Koerper", StringComparison.Ordinal) : m.Name.ToString().StartsWith("Nah_", StringComparison.Ordinal)));
        if (traeger?.Skin is null) return;
        sk.SetMeta("versehrung", true);
        if (an.Verband is { } bein)
        {
            var s = bein == Koerperseite.Links ? "_l" : "_r";
            var knochen = stadt ? "calf" + s : bein == Koerperseite.Links ? "LeftLowerLeg" : "RightLowerLeg";
            // Das Arbeitsmodell ist an den kurzen Gewändern eingepasst; unter Rock und Kutte ist die Wade verdeckt.
            if (!stadt && traeger.Name.ToString() is not ("Nah_cotte" or "Nah_gugel"))
                GD.Print($"[versehrung] Verband unter {traeger.Name} verdeckt, nicht angebaut");
            else
            {
                if (!stadt) WadeTeilen(traeger, knochen, bein == Koerperseite.Links ? "LeftFoot" : "RightFoot");
                AnbauBinden(f, sk, traeger, stadt ? "figuren/versehrung/verband_stadt" : "figuren/versehrung/verband_probe", knochen, true,
                    ("leinen" + s, LeinenMaterial()), ("fern" + s, LeinenMaterial()));
            }
        }
        if (an.Klappe is { } auge && stadt)
        {
            var s = auge == Koerperseite.Links ? "_l" : "_r";
            AnbauBinden(f, sk, traeger, "figuren/versehrung/klappe_stadt", "Head", false, ("schale" + s, KopfVorschau.KlappenLeder), ("riemen" + s, KopfVorschau.KlappenLeder));
        }
    }

    /// <summary>Die Leinenbahn: Textur läuft längs der Wicklung mit (Webstruktur, Webkante, Kontaktschatten vor der nächsten Windung).</summary>
    private static StandardMaterial3D LeinenMaterial() => _leinen ??= new StandardMaterial3D
    {
        AlbedoTexture = GD.Load<Texture2D>("res://assets/texturen/versehrung/leinen.png"), Roughness = 0.95f,
        TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic,
    };

    private static int BindungVon(Skin skin, Skeleton3D sk, string knochen)
    {
        var bone = sk.FindBone(knochen);
        for (var i = 0; i < skin.GetBindCount(); i++)
            if (skin.GetBindName(i) == knochen || skin.GetBindBone(i) == bone) return i;
        return -1;
    }

    /// <summary>
    /// Ein Teil aus der Versehrungsdatei als Hautteil des Trägers mit derselben Skin. Die Punkte liegen schon im Modellraum des Trägers
    /// (Ruhelage), wie die Kleidung (<see cref="KleiderNetz.Beine"/>). <paramref name="hautgewichte"/>: Gewichte vom nächsten Dreieck des Trägers,
    /// sonst alle Punkte ganz am Knochen. „fern_*“ ist die Fassung für die Stadtkamera (150 m), „leinen_*“ die für Nähe und Räume.
    /// </summary>
    private void AnbauBinden(Figur f, Skeleton3D sk, MeshInstance3D traeger, string datei, string knochen, bool hautgewichte, params (string Teil, Material Stoff)[] teile)
    {
        var bind = BindungVon(traeger.Skin, sk, knochen);
        if (bind < 0 || Modell(datei) is not { } szene) { GD.Print($"[versehrung] {datei}: Knochen {knochen} fehlt"); return; }
        var stadt = datei.EndsWith("_stadt", StringComparison.Ordinal);
        var wurzel = szene.Instantiate<Node3D>();
        foreach (var (name, stoff) in teile)
        {
            var fern = name.StartsWith("fern", StringComparison.Ordinal);
            if (fern && !stadt || wurzel.FindChild(name, true, false) is not MeshInstance3D quelle) continue;
            var schluessel = (traeger.Mesh.GetInstanceId(), datei + name);
            if (!_bahnNetze.TryGetValue(schluessel, out var netz))
            {
                var neu = new ArrayMesh();
                for (var s = 0; s < quelle.Mesh.GetSurfaceCount(); s++)
                {
                    var a = quelle.Mesh.SurfaceGetArrays(s);
                    var punkte = a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                    var (knochenFeld, gewichte) = hautgewichte ? Hautgewichte(punkte, traeger.Mesh, bind) : (new int[punkte.Length * 4], new float[punkte.Length * 4]);
                    if (!hautgewichte)
                        for (var j = 0; j < punkte.Length; j++) { knochenFeld[j * 4] = bind; gewichte[j * 4] = 1; }
                    a[(int)Mesh.ArrayType.Bones] = knochenFeld;
                    a[(int)Mesh.ArrayType.Weights] = gewichte;
                    neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a);
                    neu.SurfaceSetMaterial(s, stoff);
                }
                _bahnNetze[schluessel] = netz = neu;
            }
            var teil = new MeshInstance3D { Name = "Versehrung_" + name, Mesh = netz, Skin = traeger.Skin, Skeleton = "..",
                CastShadow = traeger.CastShadow, MaterialOverlay = traeger.MaterialOverlay };
            if (stadt && hautgewichte)
            {
                if (fern) teil.VisibilityRangeBegin = ProbeEgoNahRadius; else teil.VisibilityRangeEnd = ProbeEgoNahRadius;
            }
            sk.AddChild(teil);
            f.Teile.Add(teil);
        }
        wurzel.Free();
        GD.Print($"[versehrung] Figur {f.Nummer}: {datei.GetFile()} an {knochen} über {traeger.Name}");
    }

    /// <summary>Knochen und Gewichte je Punkt vom nächsten Dreieck des Trägers (nur Dreiecke, die am Knochen <paramref name="bind"/> hängen).</summary>
    private static (int[] Knochen, float[] Gewichte) Hautgewichte(Vector3[] punkte, Mesh traeger, int bind)
    {
        var ecken = new List<(Vector3 Ort, Dictionary<int, float> Gewicht)>();
        for (var s = 0; s < traeger.GetSurfaceCount(); s++)
        {
            var a = traeger.SurfaceGetArrays(s);
            var x = a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var idx = a[(int)Mesh.ArrayType.Index].AsInt32Array();
            var kn = a[(int)Mesh.ArrayType.Bones].AsInt32Array();
            var ge = a[(int)Mesh.ArrayType.Weights].AsFloat32Array();
            if (x.Length == 0 || kn.Length == 0) continue;
            var je = kn.Length / x.Length;
            float Anteil(int v) { float w = 0; for (var k = 0; k < je; k++) if (kn[v * je + k] == bind) w += ge[v * je + k]; return w; }
            for (var t = 0; t + 2 < idx.Length; t += 3)
            {
                if (Anteil(idx[t]) <= 0.2f || Anteil(idx[t + 1]) <= 0.2f || Anteil(idx[t + 2]) <= 0.2f) continue;
                for (var e = 0; e < 3; e++)
                {
                    var g = new Dictionary<int, float>();
                    for (var k = 0; k < je; k++)
                        if (ge[idx[t + e] * je + k] is > 0 and var w) g[kn[idx[t + e] * je + k]] = g.GetValueOrDefault(kn[idx[t + e] * je + k]) + w;
                    ecken.Add((x[idx[t + e]], g));
                }
            }
        }
        var knochen = new int[punkte.Length * 4];
        var gewichte = new float[punkte.Length * 4];
        for (var j = 0; j < punkte.Length; j++)
        {
            var best = float.MaxValue; var wo = -1; var bary = Vector3.Zero;
            for (var t = 0; t < ecken.Count; t += 3)
            {
                var b = NaechsteBaryzentrik(punkte[j], ecken[t].Ort, ecken[t + 1].Ort, ecken[t + 2].Ort);
                var d = (ecken[t].Ort * b.X + ecken[t + 1].Ort * b.Y + ecken[t + 2].Ort * b.Z).DistanceSquaredTo(punkte[j]);
                if (d < best) { best = d; wo = t; bary = b; }
            }
            if (wo < 0) { knochen[j * 4] = bind; gewichte[j * 4] = 1; continue; }
            var summe = new Dictionary<int, float>();
            for (var e = 0; e < 3; e++)
                foreach (var (k, w) in ecken[wo + e].Gewicht) summe[k] = summe.GetValueOrDefault(k) + w * bary[e];
            var beste = summe.OrderByDescending(p => p.Value).ThenBy(p => p.Key).Take(4).ToArray();
            var ganz = beste.Sum(p => p.Value);
            for (var e = 0; e < beste.Length; e++) { knochen[j * 4 + e] = beste[e].Key; gewichte[j * 4 + e] = beste[e].Value / ganz; }
        }
        return (knochen, gewichte);
    }

    /// <summary>Baryzentrische Lage des nächsten Punkts auf dem Dreieck (Fläche oder nächste Kante).</summary>
    private static Vector3 NaechsteBaryzentrik(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
    {
        var ab = b - a; var ac = c - a; var ap = p - a;
        float d00 = ab.Dot(ab), d01 = ab.Dot(ac), d11 = ac.Dot(ac), d20 = ap.Dot(ab), d21 = ap.Dot(ac);
        var den = d00 * d11 - d01 * d01;
        if (den > 1e-18f)
        {
            var v = (d11 * d20 - d01 * d21) / den; var w = (d00 * d21 - d01 * d20) / den;
            if (v >= 0 && w >= 0 && v + w <= 1) return new Vector3(1 - v - w, v, w);
        }
        var t1 = Mathf.Clamp(d20 / Mathf.Max(d00, 1e-12f), 0, 1); var t2 = Mathf.Clamp(d21 / Mathf.Max(d11, 1e-12f), 0, 1);
        var bc = c - b; var t3 = Mathf.Clamp((p - b).Dot(bc) / Mathf.Max(bc.LengthSquared(), 1e-12f), 0, 1);
        var e1 = p.DistanceSquaredTo(a + ab * t1); var e2 = p.DistanceSquaredTo(a + ac * t2); var e3 = p.DistanceSquaredTo(b + bc * t3);
        return e1 <= e2 && e1 <= e3 ? new Vector3(1 - t1, t1, 0) : e2 <= e3 ? new Vector3(1 - t2, 0, t2) : new Vector3(0, 1 - t3, t3);
    }

    /// <summary>
    /// Das Arbeitsmodell hat zwischen Knie und Knöchel keinen einzigen Punkt; beim Beugen zieht der Oberschenkel darum die ganze Wade mit. Für den
    /// Verband werden die langen Dreiecke quer geteilt, die neuen Ringe hängen ab einem Viertel der Wade fest am Unterschenkel (auch ohne Sitzform).
    /// Eigene Kopie des Netzes je Bein, das geteilte Netz der übrigen Figuren bleibt.
    /// </summary>
    private static void WadeTeilen(MeshInstance3D traeger, string knochen, string fussKnochen)
    {
        var schluessel = (traeger.Mesh.GetInstanceId(), knochen);
        if (_wadenNetze.TryGetValue(schluessel, out var fertig)) { traeger.Mesh = fertig; return; }
        if (traeger.Mesh is not ArrayMesh alt || traeger.GetNodeOrNull<Skeleton3D>(traeger.Skeleton) is not { } sk) return;
        int bind = BindungVon(traeger.Skin, sk, knochen), fuss = BindungVon(traeger.Skin, sk, fussKnochen);
        if (bind < 0 || fuss < 0) return;
        var lokal = traeger.Skin.GetBindPose(bind);
        var laenge = (lokal * traeger.Skin.GetBindPose(fuss).AffineInverse()).Origin.Y;
        float Hoehe(Vector3 p) => (lokal * p).Y / laenge;
        var neu = new ArrayMesh { BlendShapeMode = alt.BlendShapeMode };
        for (var i = 0; i < alt.GetBlendShapeCount(); i++) neu.AddBlendShape(alt.GetBlendShapeName(i));
        for (var s = 0; s < alt.GetSurfaceCount(); s++)
        {
            var a = alt.SurfaceGetArrays(s);
            var formen = alt.SurfaceGetBlendShapeArrays(s);
            var x = a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var idx = a[(int)Mesh.ArrayType.Index].AsInt32Array();
            var kn = a[(int)Mesh.ArrayType.Bones].AsInt32Array();
            var ge = a[(int)Mesh.ArrayType.Weights].AsFloat32Array();
            var je = kn.Length / x.Length;
            float Anteil(int v) { float w = 0; for (var k = 0; k < je; k++) if (kn[v * je + k] == bind) w += ge[v * je + k]; return w; }
            // Neue Punkte als Mischung alter Punkte (Nummer, Anteil)
            var misch = new List<Dictionary<int, float>>();
            var dreiecke = new List<int>();
            Vector3 Ort(int v) => v < x.Length ? x[v] : misch[v - x.Length].Aggregate(Vector3.Zero, (o, m) => o + x[m.Key] * m.Value);
            for (var t = 0; t + 2 < idx.Length; t += 3)
            {
                int[] ecken = { idx[t], idx[t + 1], idx[t + 2] };
                if (ecken.Any(v => Anteil(v) <= 0.2f) || ecken.Max(v => Hoehe(x[v])) <= 0.5f) { dreiecke.AddRange(ecken); continue; }
                var stuecke = new List<int[]> { ecken };
                foreach (var schnitt in new[] { .12f, .22f, .34f, .46f, .58f, .70f, .82f })
                    stuecke = stuecke.SelectMany(d => Teilen(d, schnitt)).ToList();
                foreach (var d in stuecke) dreiecke.AddRange(d);
            }
            IEnumerable<int[]> Teilen(int[] d, float schnitt)
            {
                var h = d.Select(v => Hoehe(Ort(v)) - schnitt).ToArray();
                if (h.All(v => v >= -1e-5f) || h.All(v => v <= 1e-5f)) { yield return d; yield break; }
                List<int> unten = new(), oben = new();
                for (var e = 0; e < 3; e++)
                {
                    int p = d[e], q = d[(e + 1) % 3]; float hp = h[e], hq = h[(e + 1) % 3];
                    (hp > 0 ? oben : unten).Add(p);
                    if (hp > 0 == hq > 0) continue;
                    var u = hp / (hp - hq); var m = new Dictionary<int, float>();
                    foreach (var (v, w) in new[] { (p, 1 - u), (q, u) })
                        foreach (var (k, g) in v < x.Length ? new Dictionary<int, float> { [v] = 1 } : misch[v - x.Length]) m[k] = m.GetValueOrDefault(k) + g * w;
                    misch.Add(m); oben.Add(x.Length + misch.Count - 1); unten.Add(x.Length + misch.Count - 1);
                }
                foreach (var v in new[] { unten, oben })
                    for (var e = 1; e + 1 < v.Count; e++) yield return new[] { v[0], v[e], v[e + 1] };
            }
            if (misch.Count > 0)
            {
                var fest = misch.Select((_, i) => { var t = Mathf.Clamp((Hoehe(Ort(x.Length + i)) - .05f) / .22f, 0, 1); return t * t * (3 - 2 * t); }).ToArray();
                float[] Zahlen(float[] w, int dim) => w.Concat(misch.SelectMany(m => Enumerable.Range(0, dim).Select(d => m.Sum(k => w[k.Key * dim + d] * k.Value)))).ToArray();
                Vector3[] Orte(Vector3[] w, bool richtung) => w.Concat(misch.Select(m => { var o = m.Aggregate(Vector3.Zero, (z, k) => z + w[k.Key] * k.Value); return richtung ? o.Normalized() : o; })).ToArray();
                Vector2[] Bilder(Vector2[] w) => w.Concat(misch.Select(m => m.Aggregate(Vector2.Zero, (z, k) => z + w[k.Key] * k.Value))).ToArray();
                var neuOrt = Orte(x, false);
                foreach (var form in formen)
                {
                    if (form[(int)Mesh.ArrayType.Vertex].AsVector3Array() is { Length: > 0 } fx)
                    {
                        var g = Orte(fx, false);
                        for (var i = 0; i < misch.Count; i++) // feste Ringe ohne Sitzform
                            g[x.Length + i] = g[x.Length + i].Lerp(alt.BlendShapeMode == Mesh.BlendShapeMode.Relative ? Vector3.Zero : neuOrt[x.Length + i], fest[i]);
                        form[(int)Mesh.ArrayType.Vertex] = g;
                    }
                    if (form[(int)Mesh.ArrayType.Normal].AsVector3Array() is { Length: > 0 } fn) form[(int)Mesh.ArrayType.Normal] = Orte(fn, false);
                    if (form[(int)Mesh.ArrayType.Tangent].AsFloat32Array() is { Length: > 0 } ft) form[(int)Mesh.ArrayType.Tangent] = Zahlen(ft, 4);
                }
                a[(int)Mesh.ArrayType.Vertex] = neuOrt;
                if (a[(int)Mesh.ArrayType.Normal].AsVector3Array() is { Length: > 0 } n) a[(int)Mesh.ArrayType.Normal] = Orte(n, true);
                if (a[(int)Mesh.ArrayType.Tangent].AsFloat32Array() is { Length: > 0 } ta) a[(int)Mesh.ArrayType.Tangent] = Zahlen(ta, 4);
                if (a[(int)Mesh.ArrayType.TexUV].AsVector2Array() is { Length: > 0 } u1) a[(int)Mesh.ArrayType.TexUV] = Bilder(u1);
                if (a[(int)Mesh.ArrayType.TexUV2].AsVector2Array() is { Length: > 0 } u2) a[(int)Mesh.ArrayType.TexUV2] = Bilder(u2);
                if (a[(int)Mesh.ArrayType.Color].AsColorArray() is { Length: > 0 } fa)
                    a[(int)Mesh.ArrayType.Color] = fa.Concat(misch.Select(m => m.Aggregate(new Color(0, 0, 0, 0), (z, k) => z + fa[k.Key] * k.Value))).ToArray();
                var knNeu = kn.ToList(); var geNeu = ge.ToList();
                for (var i = 0; i < misch.Count; i++)
                {
                    var g = new Dictionary<int, float>();
                    foreach (var (v, w) in misch[i])
                        for (var k = 0; k < je; k++) g[kn[v * je + k]] = g.GetValueOrDefault(kn[v * je + k]) + ge[v * je + k] * w;
                    var bisher = g.GetValueOrDefault(bind); var soll = Mathf.Max(bisher, fest[i]);
                    foreach (var k in g.Keys.ToArray()) g[k] = k == bind ? soll : g[k] * (1 - soll) / Mathf.Max(1 - bisher, 1e-6f);
                    g[bind] = soll;
                    var beste = g.OrderByDescending(p => p.Value).ThenBy(p => p.Key).Take(je).ToArray(); var ganz = beste.Sum(p => p.Value);
                    for (var k = 0; k < je; k++) { knNeu.Add(k < beste.Length ? beste[k].Key : 0); geNeu.Add(k < beste.Length ? beste[k].Value / ganz : 0); }
                }
                a[(int)Mesh.ArrayType.Bones] = knNeu.ToArray();
                a[(int)Mesh.ArrayType.Weights] = geNeu.ToArray();
                a[(int)Mesh.ArrayType.Index] = dreiecke.ToArray();
            }
            var flaggen = je == 8 ? Mesh.ArrayFormat.FlagUse8BoneWeights : 0;
            neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a, formen, null, flaggen);
            neu.SurfaceSetMaterial(s, alt.SurfaceGetMaterial(s));
            GD.Print($"[versehrung] {traeger.Name}: Wade geteilt, {idx.Length / 3} auf {dreiecke.Count / 3} Dreiecke");
        }
        var werte = Enumerable.Range(0, alt.GetBlendShapeCount()).Select(traeger.GetBlendShapeValue).ToArray();
        _wadenNetze[schluessel] = neu;
        traeger.Mesh = neu;
        for (var i = 0; i < werte.Length; i++) traeger.SetBlendShapeValue(i, werte[i]);
    }
}
