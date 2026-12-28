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
    private Vector3[] _stand; // Rockhülle in der Standhaltung, ohne sie (Raumfigur) in der Ruhelage
    private readonly Node3D _modell;
    internal KleiderVat Vat { get; private set; } = null!;
    private readonly Raumsitz? _sitz;
    private readonly Transform3D[] _saum = []; // im Sitzen: Lage je Saumpunkt im Modell
    private readonly int[] _beine = [];
    private Transform3D? _letztesBecken; // null: im Raum noch nie gestellt

    /// <summary>Zieht die Figur in einem Zug an (Nahfigur, Editor, Kleiderprobe). Ohne <paramref name="vorrat"/> backt sie auch die Fernfassung selbst.</summary>
    internal KleiderTraeger(Node3D modell, Skeleton3D sk, MeshInstance3D rumpf,
        AnimationPlayer spieler, double dauer, Transform3D[] stand, FigurenLod.Gewandsatz satz, KleiderVat? vorrat, Kleidmass mass, Vector4 auswahl=default, bool barett=false, bool nurNah=false,
        bool raum=false, Raumsitz? sitz=null, bool haube=false)
        : this(modell, sk, satz, mass, auswahl)
    {
        // raum: Figur im Haus ohne Gangbahn und ohne Fernfassung (RaumStellen), mit freiem Kopf oder Haube. sitz: Saumlage im Sitzen, sonst folgt er den Beinen.
        _sitz = sitz;
        if (stand.Length > 0) _stand = Standform(stand);
        Anziehen(rumpf, satz, barett, nurNah || raum, haube).Durchlaufen();
        if (raum)
        {
            _beine = KleiderFeder.Beinknochen(sk);
            // Auch gedreht: Falten und Licht auf dem Schoß zeigen nach oben statt nach vorn.
            if (sitz != null) _saum = sitz.Saum.Select((p,i) => new Transform3D(
                sitz.Drehung?[i] is { } q ? new Basis(new Quaternion(q[0],q[1],q[2],q[3]).Normalized()) : new Basis(Vector3.Right,sitz.Neigung[i%4]),
                new Vector3(p[0],p[1],p[2]))).ToArray();
            return;
        }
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

    // Im Stand liegt das Becken bei gestreckt gebundenen Füßen tiefer als in der Ruhelage (Standfuss.cs), der Rock geht mit.
    private Vector3[] Standform(Transform3D[] stand)
    {
        Transform3D Lage(int knochen) => Sk.GetBoneParent(knochen) is >= 0 and var eltern ? Lage(eltern) * stand[knochen] : stand[knochen];
        var o = System.Array.ConvertAll(KleiderFeder.Beinknochen(Sk), k => Lage(k).Origin);
        var form = new Vector3[KleiderFeder.Anzahl];
        KleiderFeder.Form(form, _mass, o[0], o[1], o[2], o[3], o[4], o[5], o[6]);
        return form;
    }

    internal IEnumerable<string> Anziehen(MeshInstance3D rumpf, FigurenLod.Gewandsatz satz, bool barett, bool nurNah, bool haube = false)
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
        // Auf den Schenkeln liegt der Stoff glatter als im Fall, sonst steht der Saum als Zackenrand vor den Knien.
        var saummass = _sitz == null ? mass : mass with { Falten = .35f, Kniekeil = 0 };
        Saum = KleiderNetz.Saum(sk,satz,saummass,Ruhe,Erster);
        yield return "Rock";
        if (!nurNah && !barett && mass.Kopfschnitt != null && KleiderZubehoer.Zipfelbahn(mass.Kopfschnitt) is { Length: > 0 } bahn) _zipfel = new GugelKette(sk, bahn);
        yield return "Kopfschnitt lesen";
        var schuhe = new KleiderZubehoer(sk,satz,mass).Schuhe();
        yield return "Schuhe";
        Teile=[schuhe,beine.Wert,KleiderNetz.Saum(sk,satz,saummass,Ruhe,Erster,true),
            Saum];
        yield return "Hemdrock";
        // Ohne eigenen Kopfschnitt bleibt der fünfte Platz leer, ebenso im Editor und im Raum ohne Haube: Dort soll die Frisur sichtbar sein.
        if ((haube || !nurNah) && mass.Kopfschnitt != null) Teile=[..Teile,new KleiderZubehoer(sk,satz,mass).Kopf(barett)];
        foreach (var teil in Teile.Append(rumpf)) teil.SetInstanceShaderParameter("wahl",Auswahl);
        yield return "Kopfbedeckung";
    }

    /// <summary>Backt die Fernfassung. Danach fehlt nur noch das Hochladen (<see cref="KleiderVat.Hochladen"/>).</summary>
    internal IEnumerable<string> Backen(AnimationPlayer spieler, double dauer, Transform3D[] stand, FigurenLod.Gewandsatz satz)
    {
        _stand = Standform(stand);
        var sk = Sk;
        int n=(int)Math.Round(dauer*30); // auch diese Rate geht in die Ablage ein: bei Änderung KleiderAblage.Fassung erhöhen
        _grund = new Vector3[n][];
        var steuerung = _modell.GetChildren().OfType<Achselsteuerung>().Single();
        // Jedes Gangbild entsteht ein zweites Mal mit gehobenem Fackelarm und geschlossener Faust (HA-12)
        var hand = Sk.GetNodeOrNull<Handansatz>("Handansatz");
        var fackel = hand is null ? null : Fackelarm.Fuer(Sk);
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
            if (fackel is null) continue;
            var haengt = fackel.Stellen(sk, 1);
            hand!.Stellen(Fackelarm.Griffhaltung, seiten: "r");
            steuerung.Aktualisieren();
            foreach (var schritt in Vat.ArmSchritte(j,sk)) yield return schritt;
            fackel.Setzen(sk, haengt);
            hand.Stellen("Ruhe");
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
