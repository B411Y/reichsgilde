using Godot;

namespace Reichsgilde;

/// <summary>Bildausschnitt einer <see cref="Figurbueste"/>.</summary>
internal enum Bildausschnitt { Kopf, Portraet, Figur }

// Schnittstelle für Editor und Porträt: Ausschnitt und Bewegungen. Welche Clips es gibt, entscheidet der Aufrufer.
internal sealed partial class Figurbueste
{
    /// <summary>Bildhöhe und Bildmitte in cm im Raum des Elternknotens, für eine orthografische Kamera.</summary>
    internal (float Hoehe, float Mitte) AusschnittCm(Bildausschnitt ausschnitt)
    {
        var (oben, unten) = GrenzenCm;
        float mass = Transform.Basis.Scale.Y * 100;
        return ausschnitt switch
        {
            Bildausschnitt.Portraet => (Daten.Portraet.Y * mass, unten + (Daten.Portraet.X + _figur.Mass.SchuhHub) * mass),
            Bildausschnitt.Figur => (KopfAusschnitt.FigurhoeheCm((oben, unten)), (oben + unten) / 2),
            _ => (EditorStil.Mass("zoom_start"), 0), // der Kopf steht mit seiner Mitte im Ursprung
        };
    }

    /// <summary>Richtet eine orthografische Kamera auf diesen Ausschnitt.</summary>
    internal void AusschnittSetzen(Camera3D kamera, Bildausschnitt ausschnitt)
    {
        var (hoehe, mitte) = AusschnittCm(ausschnitt);
        kamera.Size = hoehe / 100f;
        kamera.Position = kamera.Position with { Y = mitte / 100f };
    }

    private const string Bibliothek = "Editor";
    private readonly List<StringName> _clips = [];
    private readonly Random _wahl = new();
    private int _clip = -1, _letzter;
    private double _clipzeit;

    /// <summary>
    /// Spielt diese Clips: den ersten als Schleife, nach jedem Durchlauf zufällig einen der anderen, nie zweimal denselben hintereinander.
    /// Ohne Clips gilt wieder die Standhaltung. Erwartet werden die 66 Knochen des Stadtkörpers. <c>root</c> bleibt in der Ruhelage, Spuren
    /// für <c>Kiefer</c>, Stoffknochen und Maßstab fallen weg, verschoben wird nur <c>pelvis</c>.
    /// </summary>
    internal void BewegungenSetzen(AnimationLibrary? clips, params string[] namen)
    {
        var spieler = _figur.Spieler;
        // Nur mit Bibliothek anhalten: Der Spieler merkt sich seinen letzten Clip, und Stop() sucht ihn auch dann noch, wenn er schon entfernt ist
        if (spieler.HasAnimationLibrary(Bibliothek))
        {
            spieler.Stop();
            spieler.RemoveAnimationLibrary(Bibliothek);
        }
        _clips.Clear();
        (_clip, _letzter, _clipzeit) = (-1, 0, 0);
        _figur.Kleid.Feder.Reset();
        if (clips == null) return;
        var eigene = new AnimationLibrary();
        foreach (var name in namen)
        {
            if (!clips.HasAnimation(name))
            {
                GD.PushWarning($"[editorfigur] Bewegung {name} fehlt für {Daten.Datei}.");
                continue;
            }
            eigene.AddAnimation(name, Anpassen(clips.GetAnimation(name)));
            _clips.Add($"{Bibliothek}/{name}");
        }
        if (_clips.Count == 0) return;
        spieler.AddAnimationLibrary(Bibliothek, eigene);
        Beginnen(0);
    }

    // Eigene Fassung mit dem Weg zu diesem Skelett. Die Datei des Aufrufers bleibt unverändert.
    private Animation Anpassen(Animation quelle)
    {
        var neu = (Animation)quelle.Duplicate(true);
        neu.LoopMode = Animation.LoopModeEnum.None;
        var weg = _figur.Spieler.GetNode(_figur.Spieler.RootNode).GetPathTo(_sk).ToString();
        for (int i = neu.GetTrackCount() - 1; i >= 0; i--)
        {
            string knochen = neu.TrackGetPath(i).GetConcatenatedSubNames();
            bool gilt = neu.TrackGetType(i) switch
            {
                Animation.TrackType.Rotation3D => knochen is not ("root" or "Kiefer"),
                Animation.TrackType.Position3D => knochen == "pelvis",
                _ => false,
            };
            if (!gilt || knochen.StartsWith("Stoff_", StringComparison.Ordinal) || _sk.FindBone(knochen) < 0) neu.RemoveTrack(i);
            else neu.TrackSetPath(i, weg + ":" + knochen);
        }
        return neu;
    }

    private void Beginnen(int nummer)
    {
        _clip = nummer;
        _figur.Spieler.Play(_clips[nummer]);
    }

    /// <summary>Setzt alle Knochen auf den laufenden Clip. Falsch ohne Clip.</summary>
    private bool ClipStellen(float dt)
    {
        if (_clip < 0) return false;
        _clipzeit += dt;
        double dauer = _figur.Spieler.CurrentAnimationLength;
        if (_clipzeit >= dauer)
        {
            _clipzeit = Math.Min(_clipzeit - dauer, .1);
            int naechster = 0;
            if (_clip == 0 && _clips.Count > 1)
            {
                do naechster = _wahl.Next(1, _clips.Count); while (naechster == _letzter && _clips.Count > 2);
                _letzter = naechster;
            }
            Beginnen(naechster);
        }
        _sk.ResetBonePoses();
        _figur.Hand?.FingerStellen();
        _figur.Spieler.Seek(_clipzeit, true);
        return true;
    }

    /// <summary>
    /// Prüflauf mit einem erfundenen Clip nach der Vereinbarung mit dem PC (30 Schlüssel je Sekunde, <c>root</c> mit −90° um X, keine Kieferspur):
    /// Beide Arme heben sich, das Becken pendelt. Misst, ob Skelett und Rock wirklich dem Clip folgen, und lässt ihn weiterlaufen.
    /// </summary>
    internal string ClipProbe()
    {
        var bibliothek = new AnimationLibrary();
        int[] arme = [_sk.FindBone("upperarm_l"), _sk.FindBone("upperarm_r")];
        var stand = arme.Select(i => _figur.Stand[i].Basis.GetRotationQuaternion()).ToArray();
        Quaternion Arm(int s, float t) => stand[s] * new Quaternion(Vector3.Back, .5f * (s == 0 ? 1 : -1) * Mathf.Sin(Mathf.Pi * t / 2));
        foreach (var (name, dauer) in new[] { ("Probe_Ruhe", 2f), ("Probe_Arme", 2f) })
        {
            var clip = new Animation { Length = dauer };
            void Drehung(string knochen, Func<float, Quaternion> wert)
            {
                int spur = clip.AddTrack(Animation.TrackType.Rotation3D);
                clip.TrackSetPath(spur, "Fremd/Skeleton3D:" + knochen);
                for (int j = 0; j <= dauer * 30; j++) clip.RotationTrackInsertKey(spur, j / 30.0, wert(j / 30f));
            }
            Drehung("root", _ => new Quaternion(Vector3.Right, -Mathf.Pi / 2));
            for (int i = 0; i < _figur.Stand.Length; i++)
            {
                string knochen = _sk.GetBoneName(i);
                if (knochen is "root" or "Kiefer" || arme.Contains(i)) continue;
                var q = _figur.Stand[i].Basis.GetRotationQuaternion();
                Drehung(knochen, _ => q);
            }
            for (int s = 0; s < 2; s++)
            {
                int seite = s;
                Drehung(_sk.GetBoneName(arme[s]), t => name == "Probe_Arme" ? Arm(seite, t) : stand[seite]);
            }
            int weg = clip.AddTrack(Animation.TrackType.Position3D);
            clip.TrackSetPath(weg, "Fremd/Skeleton3D:pelvis");
            var becken = _figur.Stand[_sk.FindBone("pelvis")].Origin;
            for (int j = 0; j <= dauer * 30; j++) clip.PositionTrackInsertKey(weg, j / 30.0, becken + new Vector3(name == "Probe_Arme" ? .03f * Mathf.Sin(Mathf.Pi * j / 30f) : 0, 0, 0));
            bibliothek.AddAnimation(name, clip);
        }
        BewegungenSetzen(bibliothek, "Probe_Arme");
        float arm = 0, rock = 0, schwung = 0;
        var ruhe = _sk.GetBoneGlobalRest(_sk.FindBone("pelvis")).Origin.X;
        for (int j = 1; j < 60; j++)
        {
            Stellen(Vector3.Zero, 0, 1 / 30f);
            for (int s = 0; s < 2; s++) arm = Mathf.Max(arm, Mathf.RadToDeg(_sk.GetBonePoseRotation(arme[s]).AngleTo(Arm(s, j / 30f))));
            var soll = KleiderFeder.Form(_sk, _figur.Kleid.Lang, _figur.Mass);
            var ist = Enumerable.Range(0, soll.Length).Select(i => _sk.GetBoneGlobalPose(_figur.Kleid.Erster + i).Origin).ToArray();
            for (int i = 0; i < soll.Length; i++) rock = Mathf.Max(rock, ist[i].DistanceTo(soll[i] + _figur.Kleid.Feder.Versatz[i]) * 1000);
            schwung = Mathf.Max(schwung, Mathf.Abs(_sk.GetBoneGlobalPose(_sk.FindBone("pelvis")).Origin.X - ruhe) * 1000);
        }
        BewegungenSetzen(null);
        Stellen(Vector3.Zero, 0, 1 / 30f);
        float abstand = Mathf.RadToDeg(_sk.GetBonePoseRotation(arme[0]).AngleTo(stand[0]));
        BewegungenSetzen(bibliothek, "Probe_Ruhe", "Probe_Arme");
        return $"Arm weicht höchstens {arm:F3} Grad vom Clip ab, Rock höchstens {rock:F2} mm von der Lage zum Skelett, Becken pendelt {schwung:F0} mm, Standhaltung danach mit Armabstand {abstand:F1} Grad: "
            + (arm < .1f && rock < 1 && schwung > 15 && abstand > 1 ? "OK" : "FEHLER");
    }
}
