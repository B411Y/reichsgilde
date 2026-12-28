using System.Globalization;
using Godot;

namespace Reichsgilde;

/// <summary>
/// Bilder der Hand am Körper im Tageslicht der Stadt, bekleidet und im Leinenhemd. Kein Teil des Spiels, läuft nur auf Aufruf:
/// <c>Godot --path game --script res://scripts/Handprobe.cs -- --handprobe=ZIEL --arten=1,11 [--koerper=ORDNER] [--masse=ORDNER] [--stab=x,y,z,dx,dy,dz] [--nur=nah] [--netz=1]</c>.
/// Mit <c>--koerper</c> kommen Körper ohne Hände aus dem Ordner (tools/modelle/haende/ansetzen.py), die Hand setzt <see cref="Handansatz"/>;
/// ohne zeigt die Probe den heutigen Stand. Mit <c>--netz=1</c> schreibt sie das bekleidete Netz für die Messung der Naht.
/// </summary>
[GlobalClass]
public partial class Handprobe : SceneTree
{
    private sealed record Bild(string Name, bool Kleid, bool Ganz, string Haltung, string Gelenk, string Blick);

    private readonly Queue<(int Art, Bild Bild)> _offen = [];
    private Stadtansicht.Kleidprobe? _figur;
    private Handansatz? _hand;
    private MeshInstance3D? _stab;
    private Mesh _rockNetz = null!, _kopfNetz = null!;
    private Skin _rockBindung = null!;
    private Camera3D _kamera = null!;
    private int _art = -1, _warten;
    private string _ziel = "", _koerper = "", _masse = "", _name = "";

    private static string Wert(string name, string vorgabe) =>
        OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith($"--{name}=", StringComparison.Ordinal))?[(name.Length + 3)..] ?? vorgabe;

    private void Anfang()
    {
        _ziel = Wert("handprobe", "");
        if (_ziel.Length == 0) throw new ArgumentException("--handprobe=ZIEL fehlt");
        System.IO.Directory.CreateDirectory(_ziel);
        (_koerper, _masse) = (Wert("koerper", ""), Wert("masse", ""));
        Root.Size = new Vector2I(900, 900);
        Root.Msaa3D = Viewport.Msaa.Msaa4X;
        // Tageslicht wie Stadtansicht.UmgebungUndLicht
        Root.AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(.47f, .60f, .72f),
                AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(.75f, .75f, .80f), AmbientLightEnergy = .5f,
                TonemapMode = Fenster.AktuellesTonemapping == Tonemapping.Agx ? Godot.Environment.ToneMapper.Agx : Godot.Environment.ToneMapper.Linear,
            },
        });
        Root.AddChild(new DirectionalLight3D
        {
            ShadowEnabled = true, LightEnergy = 1.1f, RotationDegrees = new Vector3(-50, 30, 0), DirectionalShadowMaxDistance = 12, ShadowBias = .02f, ShadowNormalBias = .6f,
        });
        _kamera = new Camera3D { Near = .05f, Far = 50 };
        Root.AddChild(_kamera);
        string nur = Wert("nur", "");
        bool neu = _koerper.Length > 0;
        foreach (int art in Wert("arten", "1,11").Split(',').Select(int.Parse))
            foreach (bool kleid in new[] { false, true })
            {
                void Dazu(Bild b) { if (b.Name.Contains(nur)) _offen.Enqueue((art, b)); }
                string k = kleid ? "kleid" : "leinen";
                foreach (string blick in new[] { "vorn", "seite" }) Dazu(new($"ganz_{k}_{blick}", kleid, true, "Ruhe", "gerade", blick));
                foreach (string gelenk in new[] { "gerade", "gebeugt", "gestreckt", "gedreht" })
                    foreach (string blick in new[] { "ruecken", "daumen", "innen" })
                        Dazu(new($"nah_{k}_{gelenk}_{blick}", kleid, false, "Ruhe", gelenk, blick));
                if (!neu || kleid) continue;
                foreach (string haltung in new[] { "Faust", "Stab 40 mm", "Zeigen" })
                    foreach (string blick in new[] { "ruecken", "daumen", "innen" })
                        Dazu(new($"haltung_{haltung.Split(' ')[0].ToLowerInvariant()}_{blick}", kleid, false, haltung, "gerade", blick));
            }
    }

    public override bool _Process(double delta)
    {
        try
        {
            if (_ziel.Length == 0) { Anfang(); return false; }
            if (_warten > 0)
            {
                if (--_warten == 0) Root.GetTexture().GetImage().SavePng(System.IO.Path.Combine(_ziel, _name + ".png"));
                return false;
            }
            if (_offen.Count == 0) { GD.Print("[handprobe] fertig"); return true; }
            var (art, bild) = _offen.Dequeue();
            if (art != _art) Figur(art);
            Stelle(bild);
            _name = $"{_figur!.Mass.Koerper}_{(_koerper.Length > 0 ? "neu" : "alt")}_{bild.Name}";
            _warten = 4;
            return false;
        }
        catch (Exception e) { GD.PrintErr("[handprobe] FEHLER " + e); Quit(1); return true; }
    }

    private void Figur(int art)
    {
        _figur?.Modell.QueueFree();
        (_art, _hand, _stab) = (art, null, null);
        var p = _figur = Stadtansicht.KleidprobeBauen(Root, art, 0, _koerper, _masse);
        p.Spieler.Stop();
        (_rockNetz, _rockBindung, _kopfNetz) = (p.Rumpf.Mesh, p.Rumpf.Skin, ((MeshInstance3D)KleiderKragen.Kopf(p.Rumpf)).Mesh);
        if (Wert("netz", "") == "1") NetzSchreiben(p.Mass.Koerper);
        if (_koerper.Length > 0) _hand = Handansatz.Setzen(p.Skelett, p.Mass.Koerper, (p.Haut.SurfaceGetMaterial(0) as BaseMaterial3D)?.Roughness ?? .9f);
        string stab = Wert("stab", "");
        if (_hand == null || stab.Length == 0) return;
        var z = stab.Split(',').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray();
        var (ort, achse) = (new Vector3(z[0], z[1], z[2]) / 1000, new Vector3(z[3], z[4], z[5]).Normalized());
        var hand = (MeshInstance3D)p.Skelett.FindChild("Hand_l", false, false);
        float mass = ((Transform3D)hand.Skin.GetBindPose(1)).Basis.Scale.X;
        var quer = achse.Cross(Vector3.Up).Normalized();
        _stab = new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = .02f, BottomRadius = .02f, Height = .7f },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(.42f, .30f, .20f), Roughness = .8f },
        };
        var halter = new BoneAttachment3D { BoneName = "hand_l" };
        p.Skelett.AddChild(halter);
        halter.AddChild(_stab);
        // Handachsen im Raum des Handknochens, siehe Handansatz.Links
        _stab.Transform = new Transform3D(new Basis(new Vector3(0, 0, 1), Vector3.Up, new Vector3(-1, 0, 0)) * Basis.FromScale(Vector3.One * mass), Vector3.Zero)
            * new Transform3D(new Basis(quer, achse, quer.Cross(achse)), ort);
    }

    /// <summary>Unterarme des bekleideten Netzes in der Bindelage für messen_ansatz.py: Punkte, Normalen, Gewichte an Unterarm und Hand, Dreiecke.</summary>
    private void NetzSchreiben(string name)
    {
        var (punkte, normalen, gewichte, dreiecke) = (new List<float[]>(), new List<float[]>(), new List<float[]>(), new List<int[]>());
        for (int f = 0; f < _rockNetz.GetSurfaceCount(); f++)
        {
            var a = _rockNetz.SurfaceGetArrays(f);
            var (v, n) = (a[(int)Mesh.ArrayType.Vertex].AsVector3Array(), a[(int)Mesh.ArrayType.Normal].AsVector3Array());
            var (knochen, w, index) = (a[(int)Mesh.ArrayType.Bones].AsInt32Array(), a[(int)Mesh.ArrayType.Weights].AsFloat32Array(), a[(int)Mesh.ArrayType.Index].AsInt32Array());
            int je = knochen.Length / v.Length, ab = punkte.Count;
            for (int i = 0; i < v.Length; i++)
            {
                float Anteil(string teil) => Enumerable.Range(i * je, je).Where(k => w[k] > 0 && Name(knochen[k]).StartsWith(teil, StringComparison.Ordinal)).Sum(k => w[k]);
                punkte.Add([v[i].X, v[i].Y, v[i].Z]);
                normalen.Add([n[i].X, n[i].Y, n[i].Z]);
                gewichte.Add([Anteil("lowerarm_"), Anteil("hand_")]);
            }
            for (int d = 0; d < index.Length; d += 3)
                if (Mathf.Abs(v[index[d]].X) > .2f) dreiecke.Add([ab + index[d], ab + index[d + 1], ab + index[d + 2]]);
        }
        System.IO.File.WriteAllText(System.IO.Path.Combine(_ziel, $"netz_{name}.json"), System.Text.Json.JsonSerializer.Serialize(new { punkte, normalen, gewichte, dreiecke }));

        string Name(int bindung) => _rockBindung.GetBindName(bindung) is var n && n.ToString().Length > 0 ? n.ToString() : _figur!.Skelett.GetBoneName(_rockBindung.GetBindBone(bindung));
    }

    private void Stelle(Bild bild)
    {
        var p = _figur!;
        var sk = p.Skelett;
        (p.Rumpf.Mesh, p.Rumpf.Skin) = bild.Kleid ? (_rockNetz, _rockBindung) : (p.Haut, p.Hautbindung);
        ((MeshInstance3D)KleiderKragen.Kopf(p.Rumpf)).Mesh = bild.Kleid ? _kopfNetz : p.Kopfnetz;
        foreach (var teil in p.Kleid.Teile) teil.Visible = bild.Kleid;
        for (int b = 0; b < p.Stand.Length; b++) sk.SetBonePose(b, p.Stand[b]);
        void Drehe(string knochen, Vector3 achse, float grad)
        {
            foreach (string seite in bild.Ganz ? new[] { "l", "r" } : ["l"]) // nah nur links, sonst steht die rechte Hand vor der Kamera
            {
                int b = sk.FindBone($"{knochen}_{seite}");
                var a = seite == "l" ? achse : new Vector3(achse.X, -achse.Y, -achse.Z);
                sk.SetBonePoseRotation(b, sk.GetBonePoseRotation(b) * new Quaternion(a, Mathf.DegToRad(grad)));
            }
        }
        // Innenseite zum Licht drehen, sonst liegt sie im Schatten
        p.Modell.RotationDegrees = new Vector3(0, !bild.Ganz && bild.Blick == "innen" ? 90 : 0, 0);
        if (!bild.Ganz)
        {
            // Unterarm nach vorn, damit die Hand frei vor dem Körper steht
            if (sk.GetBoneGlobalRest(sk.FindBone("Head")).Origin.Y < 1.3f)
            {
                // Kleine Völker: Oberarm abspreizen wie in der Bindelage, sonst steht der Rumpf zwischen Kamera und Hand
                int ober = sk.FindBone("upperarm_l");
                sk.SetBonePoseRotation(ober, sk.GetBoneRest(ober).Basis.Orthonormalized().GetRotationQuaternion());
            }
            int arm = sk.FindBone("lowerarm_l");
            sk.SetBonePoseRotation(arm, sk.GetBoneRest(arm).Basis.Orthonormalized().GetRotationQuaternion());
            int gelenk = sk.FindBone("hand_l");
            sk.SetBonePoseRotation(gelenk, sk.GetBoneRest(gelenk).Basis.Orthonormalized().GetRotationQuaternion());
            Drehe("lowerarm", Vector3.Right, 75);
            if (bild.Gelenk == "gebeugt") Drehe("hand", Vector3.Back, -50);
            if (bild.Gelenk == "gestreckt") Drehe("hand", Vector3.Back, 45);
            if (bild.Gelenk == "gedreht") Drehe("hand", Vector3.Up, 45);
        }
        _hand?.Stellen(bild.Haltung);
        if (_stab != null) _stab.Visible = bild.Haltung.StartsWith("Stab", StringComparison.Ordinal);
        p.Achseln.Aktualisieren();
        if (bild.Kleid) p.Kleid.Stellen(0, 0, 0);
        if (bild.Ganz)
        {
            float hoch = sk.GetBoneGlobalPose(sk.FindBone("Head")).Origin.Y + .2f;
            _kamera.Projection = Camera3D.ProjectionType.Orthogonal;
            _kamera.Size = hoch + .15f;
            var mitte = new Vector3(0, hoch / 2, 0);
            _kamera.LookAtFromPosition(mitte + (bild.Blick == "vorn" ? new Vector3(1.2f, 0, 5) : new Vector3(5, 0, 1.2f)), mitte);
            return;
        }
        var unter = sk.GlobalTransform * sk.GetBoneGlobalPose(sk.FindBone("lowerarm_l"));
        var hand = sk.GlobalTransform * sk.GetBoneGlobalPose(sk.FindBone("hand_l"));
        var (innen, laengs, daumen) = (unter.Basis.X.Normalized(), unter.Basis.Y.Normalized(), unter.Basis.Z.Normalized());
        var richtung = bild.Blick switch { "ruecken" => -innen * 1f + daumen * .25f, "daumen" => daumen - innen * .15f, _ => innen + daumen * .1f };
        _kamera.Projection = Camera3D.ProjectionType.Perspective;
        _kamera.Fov = 18;
        // Bildmitte knapp vor dem Handgelenk: Unterarm und ganze Hand
        var ziel = hand.Origin + laengs * .045f;
        _kamera.LookAtFromPosition(ziel + richtung.Normalized() * 1.05f, ziel, laengs);
    }
}
