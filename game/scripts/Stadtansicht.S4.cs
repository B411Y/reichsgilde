using Godot;

namespace Reichsgilde;

public partial class Stadtansicht
{
    private static readonly bool S4Erlaubt = Wasserarten.Startoption("s4") != "aus";
    private bool _s4VergleichAn = true;
    private Mesh? _s4Traeger;
    private Node3D? _s4Ufer, _s4Zimmer;
    private Vector2I? _s4Zelle;
    private ShaderMaterial? _s4Gold, _s4Staub;
    private readonly List<(MultiMeshInstance3D Netz, Vector3 Aussen)> _s4Scheiben = new();
    private int _s4Zahl;

    private ShaderMaterial SchwarmStoff(bool staub)
    {
        var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/shader/fremd/gluehwuermchen.gdshader") };
        m.SetShaderParameter("staub", staub);
        m.SetShaderParameter("ff_speed", staub ? 0.48f : 1f);
        m.SetShaderParameter("ff_duty", 0.54f);
        return m;
    }

    private MultiMeshInstance3D Staubgruppe(Node3D eltern, Vector3 ort, bool staub)
    {
        if (_s4Traeger == null)
        {
            using var szene = Modell("requisiten/s4_partikel")!.Instantiate<Node3D>();
            _s4Traeger = szene.GetChild<MeshInstance3D>(0).Mesh;
            szene.Free();
        }
        var mm = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh = _s4Traeger, InstanceCount = staub ? _s4Zahl : _s4Zahl * 2,
            CustomAabb = staub ? new Aabb(-Vector3.One * 3, Vector3.One * 6)
                : new Aabb(new Vector3(-7,-1,-6), new Vector3(14,4,12))
        };
        for (int i = 0; i < mm.InstanceCount; i++) mm.SetInstanceTransform(i, Transform3D.Identity);
        var gruppe = new MultiMeshInstance3D
        {
            Multimesh = mm, MaterialOverride = staub ? _s4Staub : _s4Gold,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
        eltern.AddChild(gruppe);
        gruppe.GlobalPosition = ort;
        return gruppe;
    }

    // Die Zellen liegen fest im Kartenraster. Die Kamera ändert nur den geladenen Ausschnitt.
    private void SchwarmBild()
    {
        if (!_karteGebaut) return;
        var an = _s4VergleichAn && S4Erlaubt;
        var zahl = !an ? 0 : Fenster.AktuelleVoreinstellung switch
        {
            Voreinstellung.Niedrig or Voreinstellung.Mittel => 0,
            Voreinstellung.Ultra => 64, _ => 32
        };
        if (zahl != 0 && zahl != _s4Zahl)
        {
            _s4Zahl = zahl;
            _s4Zelle = null;
            StaubAus();
        }
        var nacht = zahl > 0 && _raum == null && _innen == null ? Schwarmzeit.Nacht(_bezugStunde) : 0;
        if (_s4Ufer != null) _s4Ufer.Visible = nacht > 0;
        if (nacht > 0 && GewaesserForm is { IstLeer: false } wasser)
        {
            _s4Gold ??= SchwarmStoff(false);
            _s4Gold.SetShaderParameter("staerke", nacht);
            var ort = _kameraDrehung.Position;
            var zelle = new Vector2I(Mathf.RoundToInt(ort.X / 16), Mathf.RoundToInt(ort.Z / 16));
            if (zelle != _s4Zelle)
            {
                _s4Zelle = zelle;
                if (_s4Ufer != null) KnotenEntfernen(_s4Ufer);
                _s4Ufer = new Node3D { Name = "Uferlicht" };
                AddChild(_s4Ufer);
                for (int x = zelle.X - 4; x <= zelle.X + 4; x++)
                    for (int z = zelle.Y - 4; z <= zelle.Y + 4; z++)
                    {
                        var mitte = new Vector3(x * 16, 0, z * 16);
                        var abstand = (float)wasser.Uferabstand(mitte.X, mitte.Z, 22);
                        if (!Schwarmzeit.AmUfer(abstand, InDerStadt(mitte), wasser.Spiegel(mitte.X, mitte.Z) != null)) continue;
                        mitte.Y = BodenHoehe(mitte.X, mitte.Z);
                        Staubgruppe(_s4Ufer, mitte, false);
                    }
                if (Wasserarten.Startoption("s4") == "an")
                    GD.Print($"[s4] {zelle} Gruppen {_s4Ufer.GetChildCount()} mit je {2 * zahl} Punkten");
            }
        }
        if (_s4Zimmer != _neubauInnen) StaubAus();
        if (zahl > 0 && _neubauInnen != null && _s4Zimmer == null) Fensterstaub(_neubauInnen);
        if (_s4Scheiben.Count == 0) return;
        var licht = zahl > 0 ? Schwarmzeit.Sonne(_bezugStunde, _wetter.Regen) * (1 - _wetter.Wolken) : 0;
        var zurSonne = _sonne.GlobalBasis.Z.Normalized();
        _s4Staub!.SetShaderParameter("sonnenweg", -zurSonne);
        _s4Staub.SetShaderParameter("staerke", licht);
        foreach (var (netz, aussen) in _s4Scheiben)
            netz.Visible = licht > 0.06f && aussen.Dot(zurSonne) > 0.12f;
    }

    private void StaubAus()
    {
        foreach (var (netz, _) in _s4Scheiben)
            if (IsInstanceValid(netz)) KnotenEntfernen(netz);
        _s4Scheiben.Clear();
        _s4Zimmer = null;
    }

    private void Fensterstaub(Node3D zimmer)
    {
        _s4Zimmer = zimmer;
        _s4Staub ??= SchwarmStoff(true);
        if (zimmer.FindChild("Glas", true, false) is not MeshInstance3D glas) return;
        // Je zusammenhängender Glasscheibe das Zentrum bestimmen. Ein Teil enthält oft mehrere Fenster.
        var flaechen = glas.Mesh.GetFaces();
        var scheiben = new List<HashSet<Vector3>>();
        for (int i = 0; i + 2 < flaechen.Length; i += 3)
        {
            var gruppe = new HashSet<Vector3> { flaechen[i], flaechen[i+1], flaechen[i+2] };
            for (int j = scheiben.Count - 1; j >= 0; j--)
                if (scheiben[j].Overlaps(gruppe))
                {
                    gruppe.UnionWith(scheiben[j]);
                    scheiben.RemoveAt(j);
                }
            scheiben.Add(gruppe);
        }
        var innen = zimmer.FindChild("Blick_Auge", true, false) as Node3D;
        foreach (var scheibe in scheiben.Take(16))
        {
            var mitte = glas.ToGlobal(scheibe.Aggregate(Vector3.Zero, (summe, v) => summe + v) / scheibe.Count);
            var e = scheibe.Take(3).Select(glas.ToGlobal).ToArray();
            if (e.Length < 3) continue;
            var normal = (e[1] - e[0]).Cross(e[2] - e[0]).Normalized();
            if (Math.Abs(normal.Y) > 0.5f || normal.IsZeroApprox()) continue;
            if (normal.Dot(mitte - (innen?.GlobalPosition ?? zimmer.GlobalPosition)) < 0) normal = -normal;
            var netz = Staubgruppe(zimmer, mitte, true);
            netz.GlobalBasis = Basis.LookingAt(normal, Vector3.Up);
            _s4Scheiben.Add((netz, normal));
        }
        if (Wasserarten.Startoption("s4") == "an") GD.Print($"[s4] Scheiben {_s4Scheiben.Count}");
    }

    public void S4Blick(float x, float z, float zoom, float stunde)
    {
        KameraSetzen(x, z, zoom);
        LichtUhrVorgeben(stunde);
    }

    public void S4Vergleich(bool an, float anteil) => _s4VergleichAn = an;
}
