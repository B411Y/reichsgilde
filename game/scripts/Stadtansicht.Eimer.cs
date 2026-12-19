using Godot;

namespace Reichsgilde;

public partial class Stadtansicht
{
    // Die beiden Eisenreifen bleiben am Kübel. Der starre Bogen der GLB wird in
    // der Laufzeitkopie durch einen eigenen Bügel mit geradem Doppelgriff ersetzt.
    private static ArrayMesh OhneBogen(Mesh quelle)
    {
        var netz = new ArrayMesh();
        for (int i = 0; i < quelle.GetSurfaceCount(); i++)
        {
            var felder = quelle.SurfaceGetArrays(i);
            var ecken = felder[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            if (ecken.Any(v => v.Y > 0.35f))
            {
                var index = felder[(int)Mesh.ArrayType.Index].AsInt32Array();
                if (index.Length == 0) index = Enumerable.Range(0, ecken.Length).ToArray();
                var behalten = new List<int>();
                for (int j = 0; j < index.Length; j += 3)
                    if (ecken[index[j]].Y < 0.24f && ecken[index[j + 1]].Y < 0.24f && ecken[index[j + 2]].Y < 0.24f)
                        behalten.AddRange(index.AsSpan(j, 3));
                if (behalten.Count == 0) continue;
                felder[(int)Mesh.ArrayType.Index] = behalten.ToArray();
            }
            netz.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, felder);
            netz.SurfaceSetMaterial(netz.GetSurfaceCount() - 1, quelle.SurfaceGetMaterial(i));
        }
        return netz;
    }

    private static ArrayMesh Eimerbuegel(bool fern)
    {
        using var flaeche = new SurfaceTool();
        flaeche.Begin(Mesh.PrimitiveType.Triangles);
        void Eisen(Vector3 a, Vector3 b)
        {
            var achse = (b - a).Normalized();
            Vector3 Rand(int i) => Vector3.Back.Rotated(achse, i * Mathf.Tau / 6) * Eimergruppe.GriffRadius;
            void Ecke(Vector3 p, int i)
            {
                var r = Rand(i);
                flaeche.SetNormal(r.Normalized());
                flaeche.AddVertex(p + r);
            }
            for (int i = 0; i < 6; i++)
            {
                Ecke(a, i); Ecke(b, i); Ecke(b, i + 1);
                Ecke(a, i); Ecke(b, i + 1); Ecke(a, i + 1);
            }
        }
        var griff = Vector3.Right * 0.12f;
        Eisen(-griff, griff);
        foreach (var seite in new[] { -1, 1 })
            Eisen(griff * seite, new Vector3(seite * (fern ? 0.225f : 0.15f), -0.15f, 0));
        flaeche.SetMaterial(new StandardMaterial3D { AlbedoColor = new Color("594b3d"), Metallic = 0.55f, Roughness = 0.6f });
        return flaeche.Commit();
    }

    // Der Haken öffnet zum Rand. Der Henkel muss über die kurze Spitze.
    private static MeshInstance3D Eimerhaken()
    {
        using var flaeche = new SurfaceTool();
        flaeche.Begin(Mesh.PrimitiveType.Triangles);
        Vector3[] bahn = [new(0, 0.037f, 0), new(0, 0.018f, -0.026f), new(0, -0.012f, -0.026f),
            new(0, -0.021f, 0), new(0, -0.012f, 0.026f), new(0, 0.015f, 0.026f)];
        for (int j = 1; j < bahn.Length; j++)
        {
            var achse = (bahn[j] - bahn[j - 1]).Normalized();
            void Ecke(int n, int i)
            {
                var r = Vector3.Right.Rotated(achse, i * Mathf.Tau / 6);
                flaeche.SetNormal(r);
                flaeche.AddVertex(bahn[n] + r * 0.009f);
            }
            for (int i = 0; i < 6; i++)
            {
                Ecke(j - 1, i); Ecke(j, i); Ecke(j, i + 1);
                Ecke(j - 1, i); Ecke(j, i + 1); Ecke(j - 1, i + 1);
            }
        }
        flaeche.SetMaterial(new StandardMaterial3D { AlbedoColor = new Color("403832"), Metallic = 0.6f });
        return new MeshInstance3D { Name = "Seilhaken", Mesh = flaeche.Commit() };
    }

    private sealed class Eimergruppe
    {
        // Je zehn Segmente für Reihe und zwei Einzelwürfe.
        private const int Wasserbaender = 30;
        public const float GriffRadius = 0.012f;
        private readonly MultiMesh _rumpf, _griff, _wasser, _strahl;
        private readonly Mesh[] _holz, _eisen;
        private int _zahl, _voll, _band;
        private float _breite;
        private bool _fern;

        public Eimergruppe(Stadtansicht stadt, Node3D unter, int anzahl)
        {
            MultiMesh Gruppe(string name, Mesh netz, int menge)
            {
                var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                    Mesh = netz, InstanceCount = menge, VisibleInstanceCount = 0 };
                unter.AddChild(new MultiMeshInstance3D { Name = name, Multimesh = mm,
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
                return mm;
            }
            const string datei = "requisiten/eimer";
            _holz = [OhneBogen(stadt.NaturNetz(datei, "Eimer_0")!), OhneBogen(stadt.NaturNetz(datei, "Eimer_1")!)];
            _eisen = [Eimerbuegel(false), Eimerbuegel(true)];
            _rumpf = Gruppe("Dauben", _holz[0], anzahl);
            _griff = Gruppe("Buegel", _eisen[0], anzahl);
            _wasser = Gruppe("Spiegel", stadt.NaturNetz(datei, "Wasser")!, anzahl);
            _strahl = Gruppe("Wasserband", new CylinderMesh { TopRadius = 0.055f, BottomRadius = 0.055f,
                Height = 1, RadialSegments = 7, Rings = 0, Material = new StandardMaterial3D {
                    AlbedoColor = new Color("a8ddee"), Roughness = 0.15f } }, Wasserbaender);
        }

        public void Beginn(bool fern)
        {
            _zahl = _voll = _band = 0;
            _breite = fern ? 1.5f : 1;
            if (fern == _fern) return;
            _fern = fern;
            _rumpf.Mesh = _holz[fern ? 1 : 0];
            _griff.Mesh = _eisen[fern ? 1 : 0];
        }

        public void Zeigen(Vector3 griff, Basis blick, float kippen, float fuellung, bool amSockel = false)
        {
            var achse = griff - Vector3.Up * 0.15f;
            var neigung = blick * new Basis(Vector3.Right, kippen);
            var boden = achse - neigung.Y * 0.28f;
            // Auf dem engen Sockelbogen dürfen sich die Kübel auch bei Zoom 50 nicht überlappen.
            var breit = amSockel ? Vector3.One : new Vector3(_breite, 1, _breite);
            var buegel = amSockel && _fern ? blick.ScaledLocal(new(1 / _breite, 1, 1)) : blick;
            _griff.SetInstanceTransform(_zahl, new(buegel, griff));
            _rumpf.SetInstanceTransform(_zahl++, new(neigung.ScaledLocal(breit), boden));
            if (fuellung > 0.01f)
            {
                // Waagerechter Spiegel. Beim Kippen zieht er sich zur unteren Lippe zurück.
                var faktor = Mathf.Sqrt(fuellung);
                var mitte = boden + neigung.Y * (0.03f + 0.195f * fuellung);
                _wasser.SetInstanceTransform(_voll++, new(blick.ScaledLocal(breit * faktor), mitte - Vector3.Up * (0.225f * faktor)));
            }
        }

        public void Band(Vector3 von, Vector3 nach)
        {
            var v = nach - von;
            if (v.LengthSquared() < 1e-7f || _band >= Wasserbaender) return;
            var achse = new Basis(Gelenk(Griffgeometrie.Ausrichten(Meter(Vector3.Up), Meter(v))));
            _strahl.SetInstanceTransform(_band++, new(achse.ScaledLocal(new(1, v.Length() + 0.012f, 1)), (von + nach) / 2));
        }

        public void Ende()
        {
            _rumpf.VisibleInstanceCount = _griff.VisibleInstanceCount = _zahl;
            _wasser.VisibleInstanceCount = _voll;
            _strahl.VisibleInstanceCount = _band;
        }
    }
}
