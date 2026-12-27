using Godot;

namespace Reichsgilde;

internal sealed class KleiderTraeger
{
    internal readonly KleiderFeder Feder = new();
    internal MeshInstance3D Saum { get; private set; } = null!;
    internal MeshInstance3D[] Teile { get; private set; } = [];
    internal readonly Vector4 Auswahl;
    private GugelKette? _zipfel;
    private readonly Kleidmass _mass;
    internal readonly Skeleton3D Sk;
    internal readonly bool Lang;
    internal readonly int Erster;
    internal readonly Vector3[] Ruhe;
    private readonly int _becken;
    private readonly int[] _arme;
    private readonly Vector3[] _ziel = new Vector3[KleiderFeder.Anzahl];
    private Vector3[][] _grund = [];
    private readonly Vector3[] _stand;
    private readonly Node3D _modell;
    internal KleiderVat Vat { get; private set; } = null!;

    /// <summary>Zieht die Figur in einem Zug an (Nahfigur, Editor, Kleiderprobe). Ohne <paramref name="vorrat"/> backt sie auch die Fernfassung selbst.</summary>
    internal KleiderTraeger(Node3D modell, Skeleton3D sk, MeshInstance3D rumpf,
        AnimationPlayer spieler, double dauer, Transform3D[] stand, FigurenLod.Gewandsatz satz, KleiderVat? vorrat, Kleidmass mass, Vector4 auswahl=default, bool barett=false, bool nurNah=false)
        : this(modell, sk, satz, mass, auswahl)
    {
        Anziehen(rumpf, satz, barett, nurNah).Durchlaufen();
        // Der Charaktereditor zeigt die Figur nur aus der Nähe. Das Backen der Fernfassung wäre der teuerste Schritt.
        if (nurNah) return;
        if (vorrat == null)
        {
            Backen(spieler, dauer, stand, satz).Durchlaufen();
            Vat.Fertig();
        }
        else
        {
            Vat = vorrat;
            _grund = vorrat.Grund;
        }
    }

    /// <summary>Noch ohne Kleider. Danach die Schritte von <see cref="Anziehen"/>, für eine Fernfassung auch die von <see cref="Backen"/> (Stadtansicht.Einkleiden.cs).</summary>
    internal KleiderTraeger(Node3D modell, Skeleton3D sk, FigurenLod.Gewandsatz satz, Kleidmass mass, Vector4 auswahl)
    {
        _modell = modell;
        Sk = sk;
        Lang = satz.Lang;
        _mass = mass;
        Auswahl = auswahl;
        _becken = sk.FindBone("pelvis");
        _arme = new[] { sk.FindBone("upperarm_l"), sk.FindBone("upperarm_r") };
        Erster = sk.GetBoneCount();
        _stand = Ruhe = KleiderFeder.Form(sk, Lang, mass, true);
    }

    internal IEnumerable<string> Anziehen(MeshInstance3D rumpf, FigurenLod.Gewandsatz satz, bool barett, bool nurNah)
    {
        var (sk, mass) = (Sk, _mass);
        var beine = new Ergebnis<MeshInstance3D>();
        foreach (var schritt in KleiderNetz.Beine(sk,rumpf,satz,mass,beine)) yield return schritt;
        for (int i=0; i<Ruhe.Length; i++)
        {
            sk.AddBone(FigurenLod.StoffKnochen(i/4,i%4));
            int eltern=i%4==0 ? _becken : Erster+i-1;
            sk.SetBoneParent(Erster+i,eltern);
            sk.SetBoneRest(Erster+i,sk.GetBoneGlobalRest(eltern).AffineInverse()*new Transform3D(Basis.Identity,Ruhe[i]));
            sk.ResetBonePose(Erster+i);
        }
        var oberteil = new Ergebnis<ArrayMesh>();
        foreach (var schritt in KleiderNetz.OberteilSchritte(rumpf,satz,mass,Ruhe,Erster,oberteil)) yield return schritt;
        rumpf.Mesh = oberteil.Wert;
        Saum = KleiderNetz.Saum(sk,satz,mass,Ruhe,Erster);
        yield return "Rock";
        if (!nurNah && !barett && mass.Kopfschnitt != null && KleiderZubehoer.Zipfelbahn(mass.Kopfschnitt) is { Length: > 0 } bahn) _zipfel = new GugelKette(sk, bahn);
        yield return "Kopfschnitt lesen";
        var schuhe = new KleiderZubehoer(sk,satz,mass).Schuhe();
        yield return "Schuhe";
        Teile=[schuhe,beine.Wert,KleiderNetz.Saum(sk,satz,mass,Ruhe,Erster,true),
            Saum];
        yield return "Hemdrock";
        // Ohne eigenen Kopfschnitt bleibt der fünfte Platz leer, ebenso im Editor: Dort soll die Frisur sichtbar sein.
        if (!nurNah && mass.Kopfschnitt != null) Teile=[..Teile,new KleiderZubehoer(sk,satz,mass).Kopf(barett)];
        foreach (var teil in Teile.Append(rumpf)) teil.SetInstanceShaderParameter("wahl",Auswahl);
        yield return "Kopfbedeckung";
    }

    /// <summary>Backt die Fernfassung. Danach fehlt nur noch das Hochladen (<see cref="KleiderVat.Hochladen"/>).</summary>
    internal IEnumerable<string> Backen(AnimationPlayer spieler, double dauer, Transform3D[] stand, FigurenLod.Gewandsatz satz)
    {
        var sk = Sk;
        int n=(int)Math.Round(dauer*30); // auch diese Rate geht in die Ablage ein: bei Änderung KleiderAblage.Fassung erhöhen
        _grund = new Vector3[n][];
        var steuerung = _modell.GetChildren().OfType<Achselsteuerung>().Single();
        // Auch gebundene Frisurenkarten unter dem Modell laufen durch
        // dieselbe Hautbindung. Pro Kartenvariante einen eigenen Vorrat teilen.
        var teile = _modell.FindChildren("*",nameof(MeshInstance3D),true,false).OfType<MeshInstance3D>()
            .Where(m=>m.Skin!=null && !m.Name.ToString().Contains("Lidschatten")
                && !m.Name.ToString().Contains("Traenenrand") && !m.Name.ToString().Contains("Wimpern")
                && !m.Name.ToString().Contains("Zaehne") && !m.Name.ToString().Contains("Zunge")).ToArray();
        Vat = new KleiderVat(_grund);
        foreach (var schritt in Vat.Aufbauen(teile,sk,satz,_mass)) yield return schritt;
        for (int j=0; j<=n; j++)
        {
            if (j==n)
                for (int i=0;i<stand.Length;i++) sk.SetBonePose(i,stand[i]);
            else spieler.Seek(j*dauer/n,true);
            var grund = j==n ? _stand : (_grund[j]=KleiderFeder.Form(sk,Lang,_mass));
            Binden(grund);
            Armfreiheit();
            steuerung.Aktualisieren();
            foreach (var schritt in Vat.BackenSchritte(j,sk)) yield return schritt;
        }
        GD.Print($"[KS9] {_modell.Name} {spieler.CurrentAnimation} {dauer:F4}s, {n} Gangbilder + Stand, {sk.GetBoneCount()} Knochen, Maß {sk.GlobalBasis.Scale}, Kette {sk.GetBoneGlobalRest(Erster).Basis.Scale}");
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
