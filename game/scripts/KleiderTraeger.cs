using Godot;

namespace Reichsgilde;

internal sealed class KleiderTraeger
{
    internal readonly KleiderFeder Feder = new();
    internal readonly MeshInstance3D Saum;
    internal readonly MeshInstance3D[] Teile;
    internal readonly Vector4 Auswahl;
    private readonly int _zipfel;
    internal readonly Skeleton3D Sk;
    internal readonly bool Lang;
    internal readonly int Erster;
    internal readonly Vector3[] Ruhe;
    private readonly int _becken;
    private readonly int[] _arme;
    private readonly Vector3[] _ziel = new Vector3[KleiderFeder.Anzahl];
    private readonly Vector3[][] _grund;
    private readonly Vector3[] _stand;
    private readonly Node3D _modell;
    internal readonly KleiderVat Vat;

    internal KleiderTraeger(Node3D modell, Skeleton3D sk, MeshInstance3D rumpf,
        AnimationPlayer spieler, double dauer, Transform3D[] stand, FigurenLod.Gewandsatz satz, KleiderVat? vorrat, Vector4 auswahl=default)
    {
        _modell = modell;
        Sk = sk;
        bool lang = Lang = satz.Lang;
        _becken = sk.FindBone("pelvis");
        _arme = new[] { sk.FindBone("upperarm_l"), sk.FindBone("upperarm_r") };
        Erster = sk.GetBoneCount();
        Ruhe = KleiderFeder.Form(sk, lang, true);
        var beine=KleiderNetz.Beine(sk,rumpf,satz);
        for (int i=0; i<Ruhe.Length; i++)
        {
            sk.AddBone(FigurenLod.StoffKnochen(i/4,i%4));
            int eltern=i%4==0 ? _becken : Erster+i-1;
            sk.SetBoneParent(Erster+i,eltern);
            sk.SetBoneRest(Erster+i,sk.GetBoneGlobalRest(eltern).AffineInverse()*new Transform3D(Basis.Identity,Ruhe[i]));
            sk.ResetBonePose(Erster+i);
        }
        rumpf.Mesh = KleiderNetz.Oberteil(rumpf,satz,Ruhe,Erster);
        Saum = KleiderNetz.Saum(sk,satz,Ruhe,Erster);
        Auswahl=auswahl;
        _zipfel=lang ? -1 : GugelBinden();
        Teile=[new KleiderZubehoer(sk,satz).Schuhe(),beine,KleiderNetz.Saum(sk,satz,Ruhe,Erster,true),
            Saum,new KleiderZubehoer(sk,satz).Kopf(_zipfel)];
        foreach (var teil in Teile.Append(rumpf)) teil.SetInstanceShaderParameter("wahl",Auswahl);
        _stand = Ruhe;
        int n=(int)Math.Round(dauer*30);
        if (vorrat == null)
        {
            _grund = new Vector3[n][];
            var steuerung = modell.GetChildren().OfType<Achselsteuerung>().Single();
            // Auch gebundene Frisurenkarten unter dem Modell laufen durch
            // dieselbe Hautbindung. Pro Kartenvariante einen eigenen Vorrat teilen.
            var teile = modell.FindChildren("*",nameof(MeshInstance3D),true,false).OfType<MeshInstance3D>()
                .Where(m=>m.Skin!=null && !m.Name.ToString().Contains("Lidschatten")
                    && !m.Name.ToString().Contains("Traenenrand") && !m.Name.ToString().Contains("Wimpern")
                    && !m.Name.ToString().Contains("Zaehne") && !m.Name.ToString().Contains("Zunge")).ToArray();
            Vat = new KleiderVat(teile,sk,satz,_grund);
            for (int j=0; j<=n; j++)
            {
                if (j==n)
                    for (int i=0;i<stand.Length;i++) sk.SetBonePose(i,stand[i]);
                else spieler.Seek(j*dauer/n,true);
                var grund = j==n ? _stand : (_grund[j]=KleiderFeder.Form(sk,lang));
                Binden(grund);
                Zipfel(j==n ? 0 : j/(float)n,j==n ? 0 : 1,0);
                Armfreiheit();
                steuerung.Aktualisieren();
                Vat.Backen(j,sk);
            }
            Vat.Fertig();
            GD.Print($"[KS9] {modell.Name} {spieler.CurrentAnimation} {dauer:F4}s, {n} Gangbilder + Stand, {sk.GetBoneCount()} Knochen, Maß {sk.GlobalBasis.Scale}, Kette {sk.GetBoneGlobalRest(Erster).Basis.Scale}");
        }
        else
        {
            Vat = vorrat;
            _grund = vorrat.Grund;
        }
    }

    private int GugelBinden()
    {
        int start=Sk.GetBoneCount(), eltern=Sk.FindBone("Head");
        Vector3[] bahn=[new(0,1.81f,-.049f),new(0,1.774f,-.128f),new(0,1.666f,-.206f)];
        for(int i=0;i<bahn.Length;i++)
        {
            Sk.AddBone($"Gugel_{i}");
            Sk.SetBoneParent(start+i,eltern);
            Sk.SetBoneRest(start+i,Sk.GetBoneGlobalRest(eltern).AffineInverse()*new Transform3D(Basis.Identity,bahn[i]));
            Sk.ResetBonePose(start+i);
            eltern=start+i;
        }
        return start;
    }

    // Gebackene Grundbewegung und nah der gedämpfte Nachlauf der hinteren Bahn.
    private void Zipfel(float phase, float gehen, float nachlauf)
    {
        if (_zipfel<0) return;
        for(int i=0;i<2;i++)
        {
            float winkel=.062f*gehen*Mathf.Sin(Mathf.Tau*phase-.65f*i)+Mathf.Clamp(nachlauf*4,-.085f,.085f);
            var ruhe=Sk.GetBoneRest(_zipfel+i).Basis;
            Sk.SetBonePoseRotation(_zipfel+i,(ruhe*new Basis(Vector3.Up,winkel)).Orthonormalized().GetRotationQuaternion());
        }
    }

    // Nach Seek, vor den Achselformen. Beide Handrücken bleiben neben den
    // Keilen. Der Kanal für die Schrittlänge und beide Füße bleiben unberührt.
    private void Armfreiheit()
    {
        foreach (int i in _arme)
        {
            var global = Sk.GetBoneGlobalPose(i);
            var eltern = Sk.GetBoneGlobalPose(Sk.GetBoneParent(i));
            float winkel = Mathf.DegToRad(Lang ? 5f : 2f) * Math.Sign(global.Origin.X);
            var basis = eltern.Basis.Inverse() * new Basis(Vector3.Back,winkel) * global.Basis;
            Sk.SetBonePoseRotation(i,basis.Orthonormalized().GetRotationQuaternion());
        }
    }

    private void Binden(Vector3[] p)
    {
        var inv = Sk.GetBoneGlobalPose(_becken).AffineInverse();
        for (int i=0;i<p.Length;i++)
            Sk.SetBonePose(Erster+i,i%4==0 ? inv*new Transform3D(Basis.Identity,p[i])
                : new Transform3D(Basis.Identity,p[i]-p[i-1]));
    }

    internal void Stellen(double phase, float gehen, float dt)
    {
        Armfreiheit();
        var bild = (float)(phase*_grund.Length) % _grund.Length;
        int a=(int)bild, b=(a+1)%_grund.Length;
        for (int i=0;i<_ziel.Length;i++)
            _ziel[i]=_stand[i].Lerp(_grund[a][i].Lerp(_grund[b][i],bild-a),gehen);
        Feder.Stellen(_ziel,_modell.GlobalTransform,dt,Lang);
        for (int i=0;i<_ziel.Length;i++) _ziel[i]+=Feder.Versatz[i];
        Binden(_ziel);
        Zipfel((float)phase,gehen,Feder.Versatz[4*KleiderFeder.Reihen+3].X);
    }
}
