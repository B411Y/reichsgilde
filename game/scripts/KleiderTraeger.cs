using Godot;

namespace Reichsgilde;

internal sealed class KleiderTraeger
{
    internal readonly KleiderFeder Feder = new();
    internal readonly MeshInstance3D Saum;
    internal readonly MeshInstance3D[] Teile;
    internal readonly Vector4 Auswahl;
    private readonly GugelKette? _zipfel;
    private readonly Kleidmass _mass;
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
    private readonly Raumsitz? _sitz;
    private readonly Transform3D[] _saum = []; // im Sitzen: Lage je Saumpunkt im Modell
    private readonly int[] _beine = [];
    private Transform3D? _letztesBecken; // null: im Raum noch nie gestellt

    internal KleiderTraeger(Node3D modell, Skeleton3D sk, MeshInstance3D rumpf,
        AnimationPlayer spieler, double dauer, Transform3D[] stand, FigurenLod.Gewandsatz satz, KleiderVat? vorrat, Kleidmass mass, Vector4 auswahl=default, bool barett=false, bool nurNah=false,
        bool raum=false, Raumsitz? sitz=null, bool haube=false)
    {
        // raum: Figur im Haus ohne Gangbahn und ohne Fernfassung (RaumStellen), mit freiem Kopf oder Haube. sitz: Saumlage im Sitzen, sonst folgt er den Beinen.
        _sitz = sitz;
        _modell = modell;
        Sk = sk;
        bool lang = Lang = satz.Lang;
        _mass = mass;
        _becken = sk.FindBone("pelvis");
        _arme = new[] { sk.FindBone("upperarm_l"), sk.FindBone("upperarm_r") };
        Erster = sk.GetBoneCount();
        Ruhe = KleiderFeder.Form(sk, lang, mass, true);
        var beine=KleiderNetz.Beine(sk,rumpf,satz,mass);
        for (int i=0; i<Ruhe.Length; i++)
        {
            sk.AddBone(FigurenLod.StoffKnochen(i/4,i%4));
            int eltern=i%4==0 ? _becken : Erster+i-1;
            sk.SetBoneParent(Erster+i,eltern);
            sk.SetBoneRest(Erster+i,sk.GetBoneGlobalRest(eltern).AffineInverse()*new Transform3D(Basis.Identity,Ruhe[i]));
            sk.ResetBonePose(Erster+i);
        }
        rumpf.Mesh = KleiderNetz.Oberteil(rumpf,satz,mass,Ruhe,Erster);
        // Auf den Schenkeln liegt der Stoff glatter als im Fall, sonst steht der Saum als Zackenrand vor den Knien.
        var saummass = sitz == null ? mass : mass with { Falten = .35f, Kniekeil = 0 };
        Saum = KleiderNetz.Saum(sk,satz,saummass,Ruhe,Erster);
        Auswahl=auswahl;
        if (!raum && !nurNah && !barett && mass.Kopfschnitt != null && KleiderZubehoer.Zipfelbahn(mass.Kopfschnitt) is { Length: > 0 } bahn) _zipfel = new GugelKette(sk, bahn);
        Teile=[new KleiderZubehoer(sk,satz,mass).Schuhe(),beine,KleiderNetz.Saum(sk,satz,saummass,Ruhe,Erster,true),
            Saum];
        // Ohne eigenen Kopfschnitt bleibt der fünfte Platz leer, ebenso im Editor und im Raum ohne Haube: Dort soll die Frisur sichtbar sein.
        if ((raum ? haube : !nurNah) && mass.Kopfschnitt != null) Teile=[..Teile,new KleiderZubehoer(sk,satz,mass).Kopf(barett)];
        foreach (var teil in Teile.Append(rumpf)) teil.SetInstanceShaderParameter("wahl",Auswahl);
        _stand = Ruhe;
        if (raum)
        {
            _grund = [];
            Vat = null!;
            _beine = KleiderFeder.Beinknochen(sk);
            // Auch gedreht: Falten und Licht auf dem Schoß zeigen nach oben statt nach vorn.
            if (sitz != null) _saum = sitz.Saum.Select((p,i) => new Transform3D(
                sitz.Drehung?[i] is { } q ? new Basis(new Quaternion(q[0],q[1],q[2],q[3]).Normalized()) : new Basis(Vector3.Right,sitz.Neigung[i%4]),
                new Vector3(p[0],p[1],p[2]))).ToArray();
            return;
        }
        int n=(int)Math.Round(dauer*30);
        if (nurNah)
        {
            // Der Charaktereditor zeigt die Figur nur aus der Nähe. Das Backen der Fernfassung wäre der teuerste Schritt.
            Vat = null!;
            _grund = [];
        }
        else if (vorrat == null)
        {
            _grund = new Vector3[n][];
            var steuerung = modell.GetChildren().OfType<Achselsteuerung>().Single();
            // Auch gebundene Frisurenkarten unter dem Modell laufen durch
            // dieselbe Hautbindung. Pro Kartenvariante einen eigenen Vorrat teilen.
            var teile = modell.FindChildren("*",nameof(MeshInstance3D),true,false).OfType<MeshInstance3D>()
                .Where(m=>m.Skin!=null && !m.Name.ToString().Contains("Lidschatten")
                    && !m.Name.ToString().Contains("Traenenrand") && !m.Name.ToString().Contains("Wimpern")
                    && !m.Name.ToString().Contains("Zaehne") && !m.Name.ToString().Contains("Zunge")).ToArray();
            Vat = new KleiderVat(teile,sk,satz,mass,_grund);
            for (int j=0; j<=n; j++)
            {
                if (j==n)
                    for (int i=0;i<stand.Length;i++) sk.SetBonePose(i,stand[i]);
                else spieler.Seek(j*dauer/n,true);
                var grund = j==n ? _stand : (_grund[j]=KleiderFeder.Form(sk,lang,mass));
                Binden(grund);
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

    internal void ZipfelStart() => _zipfel?.Reset();

    // Nach Seek, vor den Achselformen. Beide Handrücken bleiben neben den
    // Keilen. Der Kanal für die Schrittlänge und beide Füße bleiben unberührt.
    private void Armfreiheit()
    {
        foreach (int i in _arme)
        {
            var global = Sk.GetBoneGlobalPose(i);
            var eltern = Sk.GetBoneGlobalPose(Sk.GetBoneParent(i));
            float winkel = Mathf.DegToRad(_mass.Armwinkel) * Math.Sign(global.Origin.X);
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

    /// <summary>Im Raum nach der Pose: Der Saum liegt im Sitzen auf Schenkeln und Bank, im Stehen folgt er den Beinen. Die Arme bleiben, wie der Clip sie stellt.</summary>
    internal void RaumStellen()
    {
        var becken = Sk.GetBoneGlobalPose(_becken);
        bool erstes = _letztesBecken == null;
        if (_sitz != null)
        {
            // Der Saum liegt fest im Modell. Nur die obersten Glieder hängen am Becken, die übrigen ändern sich nach dem ersten Mal nie.
            if (_letztesBecken == becken) return;
            _letztesBecken = becken;
            var inv = becken.AffineInverse();
            for (int i=0;i<_saum.Length;i++)
                if (i%4==0) Sk.SetBonePose(Erster+i,inv*_saum[i]);
                else if (erstes) Sk.SetBonePose(Erster+i,_saum[i-1].AffineInverse()*_saum[i]);
            return;
        }
        _letztesBecken = becken;
        Vector3 Ort(int i) => Sk.GetBoneGlobalPose(_beine[i]).Origin;
        KleiderFeder.Form(_ziel,_mass,becken.Origin,Ort(1),Ort(2),Ort(3),Ort(4),Ort(5),Ort(6));
        if (erstes) { Binden(_ziel); return; }
        var zumBecken = becken.AffineInverse();
        for (int i=0;i<_ziel.Length;i++) // Drehung und Größe der unteren Glieder stehen seit dem ersten Mal
            if (i%4==0) Sk.SetBonePose(Erster+i,zumBecken*new Transform3D(Basis.Identity,_ziel[i]));
            else Sk.SetBonePosePosition(Erster+i,_ziel[i]-_ziel[i-1]);
    }

    /// <summary>Rock und Feder im Stand, ohne gebackene Gangbilder. Vorher die Knochen auf die Pose setzen.</summary>
    internal void Stehen(float dt)
    {
        Armfreiheit();
        Schwingen(_stand, dt);
    }

    /// <summary>
    /// Rock und Feder zu einer fertigen Bewegung. Der Rock folgt den Beinen des Skeletts. Die Arme bleiben, wie der Clip sie setzt, sonst
    /// verlöre eine Hand an Hüfte oder Kragen ihren Halt.
    /// </summary>
    internal void Bewegen(float dt) => Schwingen(KleiderFeder.Form(Sk, Lang, _mass), dt);

    private void Schwingen(Vector3[] lage, float dt)
    {
        lage.CopyTo(_ziel, 0);
        Feder.Stellen(_ziel,_modell.GlobalTransform,dt,Lang,_mass.Schwung);
        for (int i=0;i<_ziel.Length;i++) _ziel[i]+=Feder.Versatz[i];
        Binden(_ziel);
        _zipfel?.Stellen(dt);
    }

    internal void Stellen(double phase, float gehen, float dt)
    {
        Armfreiheit();
        var bild = (float)(phase*_grund.Length) % _grund.Length;
        int a=(int)bild, b=(a+1)%_grund.Length;
        for (int i=0;i<_ziel.Length;i++)
            _ziel[i]=_stand[i].Lerp(_grund[a][i].Lerp(_grund[b][i],bild-a),gehen);
        Feder.Stellen(_ziel,_modell.GlobalTransform,dt,Lang,_mass.Schwung);
        for (int i=0;i<_ziel.Length;i++) _ziel[i]+=Feder.Versatz[i];
        Binden(_ziel);
        _zipfel?.Stellen(dt);
    }
}
