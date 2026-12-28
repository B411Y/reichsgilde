using System.Runtime.InteropServices;
using Godot;
using A = Godot.Mesh.ArrayType;

namespace Reichsgilde;

// Ein gemeinsamer Satz je Probekörper, nur für die Lebensdauer der Szene.
// Alle Flächen einschließlich Wäsche, Augen und Achselkorrekturen berücksichtigen.
internal sealed class KleiderVat
{
    internal readonly Vector3[][] Grund;
    // Bewegung aus dem Binderaum für die separaten Haarkarten, einschließlich Stand (Frisuren FR-5).
    private readonly Transform3D[] _kopfPosen;
    private Transform3D _kopfInvers;
    private int _kopf;
    private readonly ArrayMesh _netz = new();
    private readonly List<Flaeche> _flaechen = new();
    private ShaderMaterial _stoff = null!;
    private int _breite, _hoehe, _schritt;
    private int _armSchritt, _armStart; // Reihe mit dem gehobenen Arm (Fackelhaltung), nur für die Ecken, die er bewegt (Netzdaten.Arm)
    private byte[] _lage = [], _richtung = [];

    // Bis zum Hochladen: das Ruhenetz und die Bilder der Haut, so wie die Ablage sie braucht.
    private sealed record Netzdaten(Vector3[] Punkte, Vector3[] Normalen, Vector2[] Uv, Vector2[] Schnitt, Color[] Kennung, float[] Wege, int[] Index, (Texture2D? Bild, Color Ton)[] Schichten, int[] Arm);
    private Netzdaten? _roh;
    private readonly record struct Schichtablage(int Nummer, Color Ton);

    private sealed class Flaeche
    {
        internal readonly MeshInstance3D Teil;
        internal readonly Vector3[] Punkte, Normalen;
        internal readonly Vector3[][] Formen, Formnormalen;
        internal readonly int[] Knochen, Bindung;
        internal readonly float[] Gewicht;
        internal readonly Transform3D[] Invers;
        private readonly int[] _ecken;
        private readonly int _anfang;
        private int[] _arm = [];
        private int _armAnfang;
        internal readonly bool Relativ;

        internal Flaeche(MeshInstance3D teil, int i, Skeleton3D sk, Godot.Collections.Array a,
            int anfang, int[] ecken)
        {
            _anfang = anfang;
            _ecken = ecken;
            Teil = teil;
            Punkte=a[(int)A.Vertex].AsVector3Array();
            Normalen=a[(int)A.Normal].AsVector3Array();
            Knochen=a[(int)A.Bones].AsInt32Array();
            Gewicht=a[(int)A.Weights].AsFloat32Array();
            var skin=teil.Skin;
            var slots=Enumerable.Range(0,skin.GetBindCount());
            Bindung=slots.Select(b=>skin.GetBindBone(b)>=0?skin.GetBindBone(b):sk.FindBone(skin.GetBindName(b))).ToArray();
            Invers=slots.Select(skin.GetBindPose).ToArray();
            if (Bindung.Any(b=>b<0)) throw new InvalidOperationException("Bindung fehlt: "+teil.Name);
            var formen=teil.Mesh.SurfaceGetBlendShapeArrays(i);
            Formen=formen.Select(f=>f[(int)A.Vertex].AsVector3Array()).ToArray();
            Formnormalen=formen.Select(f=>f[(int)A.Normal].AsVector3Array()).ToArray();
            Relativ=((ArrayMesh)teil.Mesh).BlendShapeMode==Mesh.BlendShapeMode.Relative;

            // Die Hände liegen in ihrem eigenen Raum am Ursprung (Handansatz). Erst in die Ruhelage am Körper bringen: Backen speichert
            // Abstände dazu, und 16 Bit lösen einen Meter nur auf 1 mm auf. Der Rand der Hand träfe den Arm nicht.
            var lage=sk.GetBoneGlobalRest(Bindung[0])*Invers[0];
            if (lage.IsEqualApprox(Transform3D.Identity) || !teil.Name.ToString().StartsWith("Hand_", StringComparison.Ordinal)) return;
            var gerade=lage.Basis.Orthonormalized();
            var versatz=Relativ ? new Transform3D(lage.Basis, Vector3.Zero) : lage;
            Punkte=Array.ConvertAll(Punkte, p => lage*p);
            Normalen=Array.ConvertAll(Normalen, n => gerade*n);
            Formen=Array.ConvertAll(Formen, f => Array.ConvertAll(f, p => versatz*p));
            Formnormalen=Array.ConvertAll(Formnormalen, f => Array.ConvertAll(f, n => gerade*n));
            Invers=Array.ConvertAll(Invers, t => t*lage.AffineInverse());
        }

        private Transform3D[] _haut = [];
        private float[] _werte = [];
        internal int Zahl => _ecken.Length;
        internal int Armzahl => _arm.Length;

        /// <summary>Sucht die Ecken, die ein gehobener rechter Arm bewegt: alles an seinen Knochen und was die Achselformen dieser Seite verschieben. Gibt ihre Nummern im Fernnetz zurück.</summary>
        internal IEnumerable<int> Armecken(Func<int, bool> armknochen, int anfang)
        {
            int je = Knochen.Length / Punkte.Length;
            var dabei = Enumerable.Range(0, _ecken.Length).Where(e => _ecken[e] is var i
                && (Enumerable.Range(i * je, je).Any(j => Gewicht[j] > 0 && armknochen(Bindung[Knochen[j]]))
                    || Punkte[i].X < 0 && Formen.Any(f => (Relativ ? f[i] : f[i] - Punkte[i]).LengthSquared() > 1e-10f))).ToArray();
            (_arm, _armAnfang) = (Array.ConvertAll(dabei, e => _ecken[e]), anfang);
            return dabei.Select(e => _anfang + e);
        }

        internal void ArmBacken(int start, int von, int bis, byte[] lage, byte[] richtung) => Backen(_arm, start + _armAnfang, von, bis, lage, richtung);

        /// <summary>Merkt sich Knochen und Formen dieses Bilds. Danach rechnet <see cref="Backen"/> ohne das Skelett.</summary>
        internal void Posieren(Skeleton3D sk)
        {
            _haut=Bindung.Select((b,i)=>sk.GetBoneGlobalPose(b)*Invers[i]).ToArray();
            _werte=Enumerable.Range(0,Formen.Length).Select(Teil.GetBlendShapeValue).ToArray();
        }

        internal void Backen(int start, int von, int bis, byte[] lage, byte[] richtung) => Backen(_ecken, start + _anfang, von, bis, lage, richtung);

        private void Backen(int[] ecken, int start, int von, int bis, byte[] lage, byte[] richtung)
        {
            var (haut, werte) = (_haut, _werte);
            int einfluesse=Knochen.Length/Punkte.Length;
            for (int e = von; e < bis; e++)
            {
                int i = ecken[e];
                var p=Punkte[i]; var n=Normalen[i];
                for (int j=0;j<werte.Length;j++)
                {
                    if (werte[j]==0) continue;
                    p+=werte[j]*(Relativ?Formen[j][i]:Formen[j][i]-Punkte[i]);
                    if (Formnormalen[j].Length>i)
                        n+=werte[j]*(Relativ?Formnormalen[j][i]:Formnormalen[j][i]-Normalen[i]);
                }
                var ziel=Vector3.Zero; var normal=Vector3.Zero;
                for (int j=i*einfluesse;j<(i+1)*einfluesse;j++)
                {
                    if (Gewicht[j]==0) continue;
                    var t=haut[Knochen[j]];
                    ziel+=Gewicht[j]*(t*p);
                    normal+=Gewicht[j]*(t.Basis*n);
                }
                normal=normal.Normalized();
                // Abstand zur Ruhelage: 16 Bit lösen in Kopfhöhe sonst nur 1 mm auf, der Kragen flimmerte in der Breite.
                ziel -= Punkte[i];
                int q = (start + e) * 4;
                for (int c=0;c<3;c++)
                {
                    BitConverter.TryWriteBytes(lage.AsSpan((q+c)*2,2),(Half)ziel[c]);
                    richtung[q+c]=(byte)Math.Clamp(Mathf.RoundToInt((normal[c]+1)*127.5f),0,255);
                }
                richtung[q+3]=255;
            }
        }
    }

    // Nur vollständige Ringe auslassen. Am Bund bleibt der schmale Lederumschlag,
    // am Saum bleiben alle 48 Faltenpunkte und an der Längsnaht beide UV-Werte.
    private static int[] Fernindex(int zone, int[] index, Vector2[] schnitt, Kleidmass mass)
    {
        if (zone is 2 or 5)
        {
            const int breite = KleiderNetz.SaumUmfang + 1;
            var neu = new List<int>();
            int letzte = schnitt.Length / breite - 1;
            for (int j = 0; j < letzte;)
            {
                int weiter = zone == 2 && j == 0 ? 1 : Math.Min(j + KleiderNetz.FernSchritt, letzte);
                for (int k = 0; k < breite - 1; k++)
                {
                    int a = j * breite + k, b = weiter * breite + k;
                    neu.AddRange([a, a+1, b, a+1, b+1, b]);
                }
                j = weiter;
            }
            return neu.ToArray();
        }
        // Dieselben Schnittgrenzen wie im Fragmentshader. Dreiecke quer
        // zur Grenze bleiben ganz erhalten, damit kein Spalt entsteht.
        if (zone is not (1 or 7)) return index;
        float unten = zone == 7 ? mass.BeinAb : mass.RumpfAb;
        float oben = zone == 7 ? mass.BeinBis : float.PositiveInfinity;
        return index.Chunk(3).Where(d => d.Any(i => schnitt[i].Y >= unten)
            && d.Any(i => schnitt[i].Y <= oben)).SelectMany(d => d).ToArray();
    }

    // Kurze innere Kanten zusammenziehen. Weder UV-Nähte noch offene
    // Schnittkanten dürfen wandern. Ein Ziel bleibt an seiner Originalecke
    // und übernimmt damit in jedem Gangbild exakt deren Knochengewichte.
    private static IEnumerable<string> Innenkanten(int[] index, Vector3[] ort, Vector3[] normalen, Func<int, bool> fest, Ergebnis<int[]> aus)
    {
        var ring = new List<(int A, int B)>[ort.Length];
        for (int j = 0; j < index.Length; j += 3)
        {
            int a = index[j], b = index[j+1], c = index[j+2];
            (ring[a] ??= new()).Add((b,c));
            (ring[b] ??= new()).Add((c,a));
            (ring[c] ??= new()).Add((a,b));
        }
        yield return "Innenkanten";
        var ziel = Enumerable.Range(0, ort.Length).ToArray();
        var belegt = new bool[ort.Length];
        for (int i = 0; i < ring.Length; i++)
        {
            if (i % EckenJeSchritt == EckenJeSchritt - 1) yield return "Innenkanten";
            if (belegt[i] || fest(i) || ring[i] is not { Count: >= 4 } um) continue;
            // Geschlossener Fächer und genau zwei gemeinsame Nachbarn.
            if (um.Any(e => !um.Any(r => r.B == e.A))) continue;
            float beste = .018f * .018f;
            foreach (var (k, _) in um)
            {
                float laenge = ort[k].DistanceSquaredTo(ort[i]);
                if (laenge >= beste || normalen[k].Dot(normalen[i]) < .85f) continue;
                if (um.Count(e => ring[k].Any(r => r.A == e.A || r.B == e.A)) != 2) continue;
                // Die verbleibenden Dreiecke dürfen weder kippen noch zusammenfallen.
                bool kippt = false;
                foreach (var (a,b) in um)
                {
                    if (a == k || b == k) continue;
                    var seite = ort[b]-ort[a];
                    if (seite.Cross(ort[i]-ort[a]).Dot(seite.Cross(ort[k]-ort[a])) <= 0)
                    {
                        kippt = true;
                        break;
                    }
                }
                if (!kippt) { ziel[i] = k; beste = laenge; }
            }
            if (ziel[i] != i)
                foreach (var (a,b) in um) belegt[a] = belegt[b] = true;
        }
        var neu = new List<int>(index.Length);
        for (int j = 0; j < index.Length; j += 3)
        {
            int a = ziel[index[j]], b = ziel[index[j+1]], c = ziel[index[j+2]];
            if (a != b && b != c && a != c) neu.AddRange([a,b,c]);
        }
        aus.Wert = neu.ToArray();
    }

    // Ecken, die ganz an der oberen Brust hängen (KleiderKragenbindung)
    private static bool[] Starr(Skin skin, Skeleton3D sk, Godot.Collections.Array a)
    {
        int brust = sk.FindBone("spine_03"), ecken = a[(int)A.Vertex].AsVector3Array().Length;
        var (knochen, gewicht) = (a[(int)A.Bones].AsInt32Array(), a[(int)A.Weights].AsFloat32Array());
        var amBrustbein = Enumerable.Range(0, skin.GetBindCount()).Select(b => (skin.GetBindBone(b) >= 0 ? skin.GetBindBone(b) : sk.FindBone(skin.GetBindName(b))) == brust).ToArray();
        int je = ecken == 0 ? 0 : knochen.Length / ecken;
        return Enumerable.Range(0, ecken).Select(e => Enumerable.Range(e * je, je).Any(k => gewicht[k] > .999f && amBrustbein[knochen[k]])).ToArray();
    }

    /// <summary>So viele Ecken rechnet ein Schritt.</summary>
    private const int EckenJeSchritt = 512;

    internal KleiderVat(MeshInstance3D[] teile, Skeleton3D sk, FigurenLod.Gewandsatz satz, Kleidmass mass, Vector3[][] grund) : this(grund) =>
        Aufbauen(teile, sk, satz, mass).Durchlaufen();

    /// <summary>Noch leer. Danach die Schritte von <see cref="Aufbauen"/> und <see cref="BackenSchritte"/> oder <see cref="Uebernehmen"/>, zuletzt <see cref="Hochladen"/>.</summary>
    internal KleiderVat(Vector3[][] grund)
    {
        Grund = grund;
        _kopfPosen = new Transform3D[grund.Length + 1];
    }

    internal IEnumerable<string> Aufbauen(MeshInstance3D[] teile, Skeleton3D sk, FigurenLod.Gewandsatz satz, Kleidmass mass)
    {
        _kopf = sk.FindBone("Head");
        _kopfInvers = sk.GetBoneGlobalRest(_kopf).AffineInverse();
        var punkte = new List<Vector3>();
        var normalen = new List<Vector3>();
        var uv = new List<Vector2>();
        var schnitt = new List<Vector2>();
        var kennung = new List<Color>();
        var wege = new List<float>();
        var index = new List<int>();
        var schichten = new List<(Texture2D? Bild, Color Ton)>();
        int vorher = 0;
        foreach (var teil in teile)
        for (int i = 0; i < teil.Mesh.GetSurfaceCount(); i++)
        {
            var mat = teil.GetActiveMaterial(i);
            if (mat?.ResourceName.Contains("Hornhaut") == true) continue;
            var nah = mat as ShaderMaterial;
            var original = mat as BaseMaterial3D;
            int zone = nah?.GetShaderParameter("nahzone").AsInt32() ?? 0;
            var a = teil.Mesh.SurfaceGetArrays(i);
            var muster = a[(int)A.TexUV2].AsVector2Array();
            var textur = a[(int)A.TexUV].AsVector2Array();
            var weg = a[(int)A.Custom0].VariantType == Variant.Type.Nil ? [] : a[(int)A.Custom0].AsFloat32Array(); // vier Zahlen je Ecke
            var alt = a[(int)A.Index].AsInt32Array();
            if (alt.Length == 0) alt = Enumerable.Range(0, a[(int)A.Vertex].AsVector3Array().Length).ToArray();
            vorher += alt.Length;
            var starr = Starr(teil.Skin, sk, a);
            var dreiecke = Fernindex(zone, alt, muster, mass);
            if (dreiecke.Length == 0) continue;
            yield return "Fläche lesen";
            if (dreiecke.Length >= 1500 && zone is 0 or 1 or 7 &&
                original?.Transparency is null or BaseMaterial3D.TransparencyEnum.Disabled)
            {
                var innen = new Ergebnis<int[]>();
                foreach (var schritt in Innenkanten(dreiecke, a[(int)A.Vertex].AsVector3Array(), a[(int)A.Normal].AsVector3Array(),
                    // Kragenkanten bleiben, sonst wandern Hautgrenze, Leinen und Borte.
                    // Dazu alle starr gebundenen Ecken im Umkreis, auch die der Haut darunter.
                    e => starr[e] && (weg.Length == 0 || weg[4 * e] < .1f) ||
                        weg.Length > 0 && weg[4 * e] > -.01f && weg[4 * e] < mass.KragenLeinen - mass.HalsInnen + .012f, innen)) yield return schritt;
                dreiecke = innen.Wert;
            }

            // Die fünf Stoffe beziehen Muster und Farben wie nah aus dem
            // Katalog. Freie Haut, Augen und gebundene Karten behalten ihr Bild.
            int schicht = 0;
            if (zone is 0 or 1 or 6)
            {
                var bild = original?.AlbedoTexture ?? nah?.GetShaderParameter("haut").As<Texture2D>();
                var ton = original?.AlbedoColor ?? nah?.GetShaderParameter("ton").AsColor() ?? Colors.White;
                if (!schichten.Contains((bild, ton))) schichten.Add((bild, ton));
                schicht = 1 + schichten.IndexOf((bild, ton));
            }
            float maske = original?.Transparency == BaseMaterial3D.TransparencyEnum.AlphaScissor
                ? original.AlphaScissorThreshold : 0f;
            var code = new Color(zone / 255f, schicht / 255f, maske);
            int start = punkte.Count;
            var ecken = dreiecke.Distinct().ToArray();
            var f = new Flaeche(teil, i, sk, a, start, ecken);
            _flaechen.Add(f);
            yield return "Fläche binden";
            var ziel = new int[f.Punkte.Length];
            foreach (int e in ecken)
            {
                ziel[e] = punkte.Count;
                punkte.Add(f.Punkte[e]);
                normalen.Add(f.Normalen[e]);
                uv.Add(textur.Length > 0 ? textur[e] : Vector2.Zero);
                schnitt.Add(muster.Length > 0 ? muster[e] : Vector2.Zero);
                kennung.Add(code);
                if (weg.Length > 0) wege.AddRange(weg.AsSpan(4 * e, 4));
                else wege.AddRange([0, 0, 0, 0]);
            }
            index.AddRange(dreiecke.Select(e => ziel[e]));
        }

        var arme = new List<int>();
        if (Fackelarm.Fuer(sk) is not null)
        {
            int oberarm = sk.FindBone("upperarm_r");
            bool AmArm(int k) => k >= 0 && (k == oberarm || AmArm(sk.GetBoneParent(k)));
            var armknochen = Enumerable.Range(0, sk.GetBoneCount()).Select(AmArm).ToArray();
            foreach (var f in _flaechen) arme.AddRange(f.Armecken(k => armknochen[k], arme.Count));
        }
        _roh = new(punkte.ToArray(), normalen.ToArray(), uv.ToArray(), schnitt.ToArray(), kennung.ToArray(), wege.ToArray(), index.ToArray(), schichten.ToArray(), arme.ToArray());
        yield return "Ecken packen";
        foreach (var schritt in NetzAnlegen(satz, mass)) yield return schritt;
        GD.Print($"[Stadtgewand] VAT {_flaechen.Count} Flächen in einer, {vorher/3} → {index.Count/3} Dreiecke, {punkte.Count} Ecken, davon {arme.Count} am Fackelarm");
    }

    private IEnumerable<string> NetzAnlegen(FigurenLod.Gewandsatz satz, Kleidmass mass)
    {
        var roh = _roh!;
        int ecken = roh.Punkte.Length;
        // VERTEX_ID adressiert die dicht gepackten Spalten. Große Modelle
        // belegen mehrere Zeilen je Bild, auch mit zusätzlichen Haarkarten.
        _breite = Math.Min(4096, ecken);
        int zeilen = (ecken + _breite - 1) / _breite;
        _hoehe = (Grund.Length + 1) * zeilen;
        _schritt = zeilen * _breite;
        int armzeilen = (roh.Arm.Length + _breite - 1) / _breite;
        (_armStart, _armSchritt) = (_hoehe * _breite, armzeilen * _breite);
        int armzeile = _hoehe;
        _hoehe += (Grund.Length + 1) * armzeilen;
        _lage = new byte[_breite * _hoehe * 8];
        _richtung = new byte[_breite * _hoehe * 4];
        yield return "Fernbilder anlegen";
        var stoff = new Ergebnis<ShaderMaterial>();
        foreach (var schritt in KleiderNetz.StoffSchritte(satz, mass, 0, stoff, schichten: roh.Schichten.Length)) yield return schritt;
        _stoff = stoff.Wert;
        _stoff.SetShaderParameter("bildhoehe", zeilen);
        _stoff.SetShaderParameter("stand", Grund.Length);
        _stoff.SetShaderParameter("armzeile", armzeile);
        _stoff.SetShaderParameter("armhoehe", armzeilen);
        for (int i = 0; i < roh.Schichten.Length; i++)
        {
            _stoff.SetShaderParameter($"ton{i+1}", roh.Schichten[i].Ton);
            if (roh.Schichten[i].Bild is { } bild) _stoff.SetShaderParameter($"haut{i+1}", bild);
        }
        yield return "Fernstoff";
        var daten = new Godot.Collections.Array();
        daten.Resize((int)A.Max);
        daten[(int)A.Vertex] = roh.Punkte;
        daten[(int)A.Normal] = roh.Normalen;
        daten[(int)A.TexUV] = roh.Uv;
        daten[(int)A.TexUV2] = roh.Schnitt;
        daten[(int)A.Color] = roh.Kennung;
        daten[(int)A.Custom0] = roh.Wege;
        var platz = new float[ecken];
        Array.Fill(platz, -1f);
        for (int i = 0; i < roh.Arm.Length; i++) platz[roh.Arm[i]] = i;
        daten[(int)A.Custom1] = platz;
        daten[(int)A.Index] = roh.Index;
        _netz.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, daten, flags: KleiderNetz.WegFormat
            | (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RFloat << (int)Mesh.ArrayFormat.FormatCustom1Shift));
        _netz.SurfaceSetMaterial(0, _stoff);
        _netz.CustomAabb = new Aabb(-1, -.2f, -1, 2, 2.4f, 2);
        yield return "Fernnetz";
    }

    internal void Backen(int bild, Skeleton3D sk) => BackenSchritte(bild, sk).Durchlaufen();

    /// <summary>Liest zuerst die Pose, danach nur noch Ecken: Ab dem ersten Schritt darf sich das Skelett wieder ändern.</summary>
    internal IEnumerable<string> BackenSchritte(int bild, Skeleton3D sk)
    {
        _kopfPosen[bild] = sk.GetBoneGlobalPose(_kopf) * _kopfInvers;
        return Backen(sk, f => f.Zahl, (f, von, bis) => f.Backen(bild * _schritt, von, bis, _lage, _richtung));
    }

    /// <summary>Dasselbe Gangbild mit gehobenem Fackelarm, nur dessen Ecken.</summary>
    internal IEnumerable<string> ArmSchritte(int bild, Skeleton3D sk) =>
        Backen(sk, f => f.Armzahl, (f, von, bis) => f.ArmBacken(_armStart + bild * _armSchritt, von, bis, _lage, _richtung));

    private IEnumerable<string> Backen(Skeleton3D sk, Func<Flaeche, int> zahl, Action<Flaeche, int, int> backen)
    {
        foreach (var f in _flaechen) f.Posieren(sk);
        yield return "Pose";
        int offen = EckenJeSchritt;
        foreach (var f in _flaechen)
            for (int von = 0; von < zahl(f);)
            {
                int bis = Math.Min(zahl(f), von + offen);
                backen(f, von, bis);
                offen -= bis - von;
                von = bis;
                if (offen > 0) continue;
                offen = EckenJeSchritt;
                yield return "Backen";
            }
    }

    internal void Fertig() => Hochladen().Durchlaufen();

    internal IEnumerable<string> Hochladen()
    {
        foreach (var (name, format) in new[] { ("lage", Image.Format.Rgbah), ("richtung", Image.Format.Rgba8) })
        {
            using var bild = Image.CreateFromData(_breite, _hoehe, false, format, name == "lage" ? _lage : _richtung);
            _stoff.SetShaderParameter(name, ImageTexture.CreateFromImage(bild));
            yield return "Hochladen";
        }
        _lage = _richtung = [];
        _roh = null;
        _flaechen.Clear();
    }

    /// <summary>
    /// Alles, was die Ablage braucht (KleiderAblage), vor dem Hochladen. Die Bilder der Haut stehen als Nummer in <paramref name="hautbilder"/>;
    /// null, wenn eines dort fehlt. Die leeren Spalten am Ende jeder Bildzeile bleiben weg.
    /// </summary>
    internal byte[][]? Abzug(IReadOnlyList<Texture2D> hautbilder, double dauer)
    {
        var aus = new Ergebnis<byte[][]?>();
        AbzugSchritte(hautbilder, dauer, aus).Durchlaufen();
        return aus.Wert;
    }

    internal IEnumerable<string> AbzugSchritte(IReadOnlyList<Texture2D> hautbilder, double dauer, Ergebnis<byte[][]?> aus)
    {
        var roh = _roh!;
        int ecken = roh.Punkte.Length;
        var nummern = roh.Schichten.Select(s => s.Bild is { } bild ? hautbilder.ToList().IndexOf(bild) : -1).ToArray();
        if (roh.Schichten.Where((s, i) => s.Bild is not null && nummern[i] < 0).Any()) yield break;
        byte[] Bytes<T>(T[] werte) where T : struct => MemoryMarshal.AsBytes(werte.AsSpan()).ToArray();
        byte[] Dicht(byte[] voll, int je, int start, int schritt, int zahl)
        {
            var dicht = new byte[zahl * je * (Grund.Length + 1)];
            for (int j = 0; j <= Grund.Length; j++) Buffer.BlockCopy(voll, (start + j * schritt) * je, dicht, j * zahl * je, zahl * je);
            return dicht;
        }
        var b = new byte[KleiderAblage.Zahl][];
        b[KleiderAblage.Masse] = KleiderAblage.MasseSchreiben(ecken, roh.Index.Length, Grund.Length, roh.Schichten.Length, dauer);
        b[KleiderAblage.Punkte] = Bytes(roh.Punkte);
        b[KleiderAblage.Normalen] = Bytes(roh.Normalen);
        b[KleiderAblage.Uv] = Bytes(roh.Uv);
        b[KleiderAblage.Schnitt] = Bytes(roh.Schnitt);
        b[KleiderAblage.Kennungen] = Bytes(roh.Kennung);
        b[KleiderAblage.Wege] = Bytes(roh.Wege);
        b[KleiderAblage.Index] = Bytes(roh.Index);
        b[KleiderAblage.Grund] = Bytes(Grund.SelectMany(g => g).ToArray());
        b[KleiderAblage.Kopfposen] = Bytes(_kopfPosen);
        b[KleiderAblage.Schichten] = Bytes(roh.Schichten.Select((s, i) => new Schichtablage(nummern[i], s.Ton)).ToArray());
        yield return "Abzug";
        b[KleiderAblage.Lage] = Dicht(_lage, 8, 0, _schritt, ecken);
        yield return "Abzug";
        b[KleiderAblage.Richtung] = Dicht(_richtung, 4, 0, _schritt, ecken);
        b[KleiderAblage.Arm] = Bytes(roh.Arm);
        b[KleiderAblage.Armlage] = Dicht(_lage, 8, _armStart, _armSchritt, roh.Arm.Length);
        b[KleiderAblage.Armrichtung] = Dicht(_richtung, 4, _armStart, _armSchritt, roh.Arm.Length);
        aus.Wert = b;
        yield return "Abzug";
    }

    /// <summary>Das Gegenstück zu <see cref="Abzug"/> an einer leeren Fassung mit so vielen Gangbildern wie im Block „Masse“. Die Längen hat KleiderAblage.MasseLesen geprüft.</summary>
    internal IEnumerable<string> Uebernehmen(byte[][] b, IReadOnlyList<Texture2D> hautbilder, FigurenLod.Gewandsatz satz, Kleidmass mass)
    {
        T[] Werte<T>(int block) where T : struct => MemoryMarshal.Cast<byte, T>(b[block]).ToArray();
        var schichten = Werte<Schichtablage>(KleiderAblage.Schichten);
        _roh = new(Werte<Vector3>(KleiderAblage.Punkte), Werte<Vector3>(KleiderAblage.Normalen), Werte<Vector2>(KleiderAblage.Uv), Werte<Vector2>(KleiderAblage.Schnitt),
            Werte<Color>(KleiderAblage.Kennungen), Werte<float>(KleiderAblage.Wege), Werte<int>(KleiderAblage.Index),
            schichten.Select(s => (s.Nummer < 0 ? null : hautbilder[s.Nummer], s.Ton)).ToArray(), Werte<int>(KleiderAblage.Arm));
        Werte<Transform3D>(KleiderAblage.Kopfposen).CopyTo(_kopfPosen, 0);
        var grund = Werte<Vector3>(KleiderAblage.Grund);
        int je = grund.Length / Grund.Length, ecken = _roh.Punkte.Length;
        for (int j = 0; j < Grund.Length; j++) Grund[j] = grund[(j * je)..((j + 1) * je)];
        yield return "Netz übernehmen";
        foreach (var schritt in NetzAnlegen(satz, mass)) yield return schritt;
        int arme = _roh.Arm.Length;
        foreach (var (dicht, voll, groesse, start, schritt, zahl) in new[] { (b[KleiderAblage.Lage], _lage, 8, 0, _schritt, ecken), (b[KleiderAblage.Richtung], _richtung, 4, 0, _schritt, ecken),
            (b[KleiderAblage.Armlage], _lage, 8, _armStart, _armSchritt, arme), (b[KleiderAblage.Armrichtung], _richtung, 4, _armStart, _armSchritt, arme) })
        {
            for (int j = 0; j <= Grund.Length; j++) Buffer.BlockCopy(dicht, j * zahl * groesse, voll, (start + j * schritt) * groesse, zahl * groesse);
            yield return "Bilder übernehmen";
        }
    }

    /// <summary>Gehören die Bildnummern des Blocks zu diesem Körper?</summary>
    internal static bool SchichtenPassen(byte[][] b, int hautbilder) =>
        MemoryMarshal.Cast<byte, Schichtablage>(b[KleiderAblage.Schichten]).ToArray().All(s => s.Nummer >= -1 && s.Nummer < hautbilder);

    /// <summary>Prüfsummen beider Texturen vor dem Hochladen, geschrieben wie in <c>--einkleiden=pruefen</c>.</summary>
    internal string Summen() => string.Join(", ", new[] { ("lage", _lage), ("richtung", _richtung) }.Select(t =>
        $"{t.Item1} {t.Item2.Length} Bytes {Convert.ToHexString(System.Security.Cryptography.MD5.HashData(t.Item2))[..12]}"));

    /// <summary>Nur für den Prüflauf alt gegen neu: Prüfsummen von allem, was neben Lage und Richtung zum Satz gehört, so wie es in der Fassung steht.</summary>
    internal string Zusatz(double dauer)
    {
        static string Summe(byte[] b) => Convert.ToHexString(System.Security.Cryptography.MD5.HashData(b))[..12];
        var schichten = Enumerable.Range(1, 16).Select(i => $"{_stoff.GetShaderParameter($"ton{i}")}|{(_stoff.GetShaderParameter($"haut{i}").AsGodotObject() as Texture2D)?.ResourcePath}");
        return $"netz {Summe(GD.VarToBytes(_netz.SurfaceGetArrays(0)))}, kopf {Summe(System.Runtime.InteropServices.MemoryMarshal.AsBytes(_kopfPosen.AsSpan()).ToArray())}, "
            + $"grund {Summe(System.Runtime.InteropServices.MemoryMarshal.AsBytes(Grund.SelectMany(g => g).ToArray().AsSpan()).ToArray())}, schichten {Summe(System.Text.Encoding.UTF8.GetBytes(string.Join(";", schichten)))}, "
            + $"bilder {Grund.Length}, dauer {dauer.ToString("R", System.Globalization.CultureInfo.InvariantCulture)}";
    }

    internal MeshInstance3D Instanz(Node3D eltern, Vector4 auswahl=default)
    {
        var fern=new MeshInstance3D { Name="Stufe20VAT", Mesh=_netz, Visible=false };
        eltern.AddChild(fern);
        fern.SetInstanceShaderParameter("wahl",auswahl);
        return fern;
    }
    /// <summary>Zeigt die Fassung in diesem Bild und gibt die Kopfpose (Binderaum) dazu zurück, damit die Haarkarten mitgehen.</summary>
    internal Transform3D Zeigen(MeshInstance3D fern, double phase, float ganganteil)
    {
        float bild=(float)(phase*Grund.Length)%Grund.Length;
        var zeile = new Vector4((int)bild, ((int)bild+1)%Grund.Length, bild-(int)bild, ganganteil);
        fern.SetInstanceShaderParameter("zeile",zeile);
        fern.Visible=true;
        var gehen = _kopfPosen[(int)zeile.X].InterpolateWith(_kopfPosen[(int)zeile.Y], zeile.Z);
        return _kopfPosen[Grund.Length].InterpolateWith(gehen, Math.Clamp(ganganteil, 0f, 1f));
    }
}
