using Godot;

namespace Reichsgilde;

public partial class Stadtansicht
{
    // Reihenfolge wie ProbeArten. Ork, Oger und Zugtiere behalten ihre eigenen Modelle.
    // Gangmaße in PassantenGang, Körperhöhen aus N-7 R5.
    private sealed record Koerperdaten(string Datei, string Gang, float Hoehe);
    private static readonly Koerperdaten?[] Koerperarten =
    {
        new("m_m1", "Walk_M", 1.804f), new("m_w1", "Walk_W", 1.663f),
        null, null,
        new("z_m1", "Walk_M", 1.325f), new("z_w1", "Walk_W", 1.283f),
        new("e_m1", "Walk_M", 1.980f), new("e_w1", "Walk_W", 1.881f),
        new("h_m1", "Walk_M", 1.100f), new("h_w1", "Walk_W", 1.046f),
    };

    // Erst für tatsächlich sichtbare Skelette anlegen. Die VAT braucht weder das Netz noch die Achselsteuerung.
    private sealed class Nahkoerper
    {
        public required Node3D Modell { get; init; }
        public required Skeleton3D Skelett { get; init; }
        public required Skeleton3D Arbeit { get; init; }
        public required AnimationPlayer Spieler { get; init; }
        public required double Dauer { get; init; }
        public required Transform3D[] Stand { get; init; }
        public required int Brust { get; init; }
        public double Phase { get; set; }
        public bool Steht { get; set; }
        public KleiderTraeger? Kleid { get; init; }
        public MeshInstance3D? Fern { get; init; }
        public float Ganganteil { get; set; } = -1;
    }

    private readonly Dictionary<string, Transform3D[]> _standposen = new();
    private readonly PassantenGangBau _gangbau = new();
    private readonly Dictionary<(string Datei, int Gang, bool Barett), KleiderVat> _kleiderVat = new();

    // Stadtspiel und Messfiguren nutzen denselben Schnitt und dieselben Farbplätze.
    private static bool Stadtgewand(Figur f) => f.KoerperBauen != null && f.Finger?.AnKette != true
        && FigurenLod.Stadtgewand(f.ProbeArt, f.ProbeInnen, f.ProbeRuecklast, f.KiKlip);

    private static float Koerperfaktor(int art) =>
        Koerperarten[art] is { } k && ProbeArten[art].Hoehe > 0 ? ProbeArten[art].Hoehe / k.Hoehe : 1f;

    private static float GangMass(Figur f) => f.Modell.Scale.Y * Koerperfaktor(f.ProbeArt);

    private Nahkoerper KoerperAnlegen(Figur f, Koerperdaten art)
    {
        var arbeit = f.Modell.FindChildren("*", nameof(Skeleton3D), true, false).OfType<Skeleton3D>().Single();
        var modell = Modell($"figuren/koerper/{art.Datei}")!.Instantiate<Node3D>();
        var skelett = modell.FindChildren("*", nameof(Skeleton3D), true, false).OfType<Skeleton3D>().Single();
        var spieler = modell.FindChildren("*", nameof(AnimationPlayer), true, false).OfType<AnimationPlayer>().Single();
        var teile = modell.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>().ToArray();
        var rumpf = teile.Single(t => t.FindBlendShapeByName("Achsel_l") >= 0);
        // Der Elternknoten skaliert bereits das Arbeitsmodell auf die Größe dieses Einwohners.
        var faktor = Koerperfaktor(f.ProbeArt);
        modell.Scale = Vector3.One * faktor;
        modell.AddChild(new Achselsteuerung { Skelett = skelett, Koerper = rumpf });
        f.Modell.AddChild(modell);
        if (f.ProbeArt is 6 or 7 && f.Teile.FirstOrDefault(t => t.Name == "Zub_langhaar") is { } bahnen)
        {
            var kopf = f.Teile.First(t => t.Name.ToString().StartsWith("Nah_", StringComparison.Ordinal));
            var haar = PassantenGangHaar.Anlegen(skelett, kopf, bahnen, f.ProbeArt == 7);
            haar.CastShadow = bahnen.CastShadow;
            haar.MaterialOverlay = bahnen.MaterialOverlay;
            f.Teile.Add(haar);
        }
        foreach (var teil in teile)
        {
            // Details im Mund und am Lid sind erst in der Ego-Ansicht erkennbar.
            // Die orthogonale Stadtkamera steht 150 m vom Blickpunkt entfernt.
            var name = teil.Name.ToString();
            if (name.Contains("_Zaehne_") || name.EndsWith("_Zunge") || name.EndsWith("_Wimpern")
                || name.EndsWith("_Lidschatten") || name.EndsWith("_Traenenrand"))
                teil.VisibilityRangeEnd = ProbeEgoNahRadius;
            teil.CastShadow = f.Teile[0].CastShadow;
            teil.MaterialOverlay = f.Teile[0].MaterialOverlay;
            f.Teile.Add(teil);
        }
        spieler.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
        var gang = spieler.GetAnimation(art.Gang);
        gang.LoopMode = Animation.LoopModeEnum.Linear;
        spieler.Play(art.Gang);
        var dauer = gang.Length;
        if (!_standposen.TryGetValue(art.Datei, out var stand))
            _standposen[art.Datei] = stand = Standpose(skelett, spieler, dauer);
        var variante = f.Gang;
        var nameGang = _gangbau.Einrichten(skelett, spieler, f.ProbeArt, variante);
        spieler.Play(nameGang);
        dauer = spieler.GetAnimation(nameGang).Length;
        // Das Barett hat eine eigene Topologie und deshalb eine eigene VAT.
        bool barett = _probeTrachten.TryGetValue(f, out var tracht) && tracht.Stadtbarett;
        var schluessel = (art.Datei, variante, barett);
        KleiderTraeger? kleid = null;
        MeshInstance3D? fern = null;
        if (Stadtgewand(f))
        {
            kleid = new KleiderTraeger(modell, skelett, rumpf, spieler, dauer, stand,
                FigurenLod.Gewand(f.ProbeArt)!, _kleiderVat.GetValueOrDefault(schluessel),KleiderKatalog.Wahl(f.Nummer,Streuung), barett);
            _kleiderVat[schluessel] = kleid.Vat;
            foreach (var teil in kleid.Teile)
            {
                teil.CastShadow = f.Teile[0].CastShadow;
                teil.MaterialOverlay = f.Teile[0].MaterialOverlay;
                f.Teile.Add(teil);
            }
            fern = kleid.Vat.Instanz(f.Modell.GetParent<Node3D>(),kleid.Auswahl);
            fern.CastShadow = f.Teile[0].CastShadow;
            fern.MaterialOverlay = f.Teile[0].MaterialOverlay;
            f.Teile.Add(fern);
            if (f.Stoff == null)
            {
                f.Stoff = new StoffFederung { Skelett = skelett, NurKleid = true };
                _stoffFiguren.Add(f);
            }
        }
        return new Nahkoerper
        {
            Kleid = kleid, Fern = fern,
            Modell = modell, Arbeit = arbeit, Skelett = skelett, Spieler = spieler, Dauer = dauer,
            Phase = f.Phase / f.Dauer * dauer,
            Stand = stand, Brust = skelett.FindBone("spine_03"),
        };
    }

    // Geprüfte Standpose der Stufe 20. Gegenüberliegende Gangphasen mitteln, Arme etwas vom Becken lösen.
    private static Transform3D[] Standpose(Skeleton3D sk, AnimationPlayer spieler, double dauer)
    {
        var pose = new Transform3D[sk.GetBoneCount()];
        var viertel = Math.Floor(dauer * 30 / 4 + 0.001) / 30;
        spieler.Seek(viertel, true);
        for (var i = 0; i < pose.Length; i++) pose[i] = sk.GetBonePose(i);
        spieler.Seek(viertel + dauer / 2, true);
        for (var i = 0; i < pose.Length; i++)
        {
            var name = sk.GetBoneName(i).ToString().Split('_')[0];
            var ruhe = sk.GetBoneRest(i);
            pose[i] = name is "clavicle" or "upperarm" or "lowerarm" or "hand" or "thumb" or "middle" or "pinky" or "ring" or "index"
                ? pose[i].InterpolateWith(sk.GetBonePose(i), 0.5f) : ruhe;
            if (name == "upperarm") pose[i] = pose[i].InterpolateWith(ruhe, 0.038f);
        }
        return pose;
    }

    private static bool KoerperStellen(Figur f, double sekunden, bool gebacken)
    {
        if (f.KoerperBauen is null) return false;
        // Für Last und Werkzeug bleibt das Skelett mit den passenden Handgriffen zuständig.
        // Auch beim Warten benutzt die Kette das Arbeitsrig für Hände, Schritte
        // und Gesten. Sonst bleibt dessen letzte Pose unter dem Nahkörper stehen.
        var frei = FigurenLod.FreiePose(f.KiKlip, f.ProbeRuecklast) && f.Finger?.AnKette != true;
        if (!frei && f.Koerper is null) return false;
        var k = f.Koerper ??= f.KoerperBauen();
        if (f.GehtFrei) k.Phase = f.Phase / f.Dauer * k.Dauer;
        if (k.Kleid != null)
        {
            // Stand und Gang teilen sich die Uhr über beide Stufen hinweg (Phase aus dem Weg, Gangarten).
            if (frei)
            {
                float ziel = f.KiKlip == "Gehen" ? 1 : 0;
                k.Ganganteil = k.Ganganteil < 0 ? ziel : Mathf.MoveToward(k.Ganganteil, ziel, (float)sekunden / .23f);
                if (gebacken || f.GewandFern)
                {
                    if (k.Modell.Visible) { k.Kleid.Feder.Reset(); k.Kleid.ZipfelStart(); f.Zipfel?.Reset(); }
                    k.Modell.Visible = k.Arbeit.Visible = false;
                    return true;
                }
            }
            if (k.Modell.Visible != frei) { k.Kleid.Feder.Reset(); k.Kleid.ZipfelStart(); f.Zipfel?.Reset(); } // Gugelzipfel (Federkette) mit der Kleiderfeder neu
        }
        // Bei erster Anlage in der VAT können beide Kinder des verborgenen
        // Modells auf sichtbar stehen. Auch bei Rückkehr in einen Arbeitsclip
        // darf immer nur eines davon erscheinen.
        if (k.Arbeit.Visible == frei || k.Modell.Visible != frei)
        {
            k.Arbeit.Visible = !frei;
            k.Modell.Visible = frei;
        }
        if (!frei) { k.Ganganteil = -1; return false; }
        if (k.Kleid != null)
        {
            k.Spieler.Seek(k.Phase, true);
            if (k.Ganganteil < 1)
            {
                for (int i = 0; i < k.Stand.Length; i++)
                    k.Skelett.SetBonePose(i, k.Stand[i].InterpolateWith(k.Skelett.GetBonePose(i), k.Ganganteil));
                float winkel = Mathf.DegToRad(1.25f) * (float)Math.Sin(Math.Tau * f.Phase / f.Dauer) * (1-k.Ganganteil);
                k.Skelett.SetBonePoseRotation(k.Brust, k.Skelett.GetBonePoseRotation(k.Brust) * new Quaternion(Vector3.Right, winkel));
            }
            k.Kleid.Stellen(k.Phase / k.Dauer, k.Ganganteil, (float)sekunden);
            StoffNachPose(f);
            return true;
        }
        if (f.KiKlip == "Gehen")
        {
            k.Spieler.Seek(k.Phase, true);
            k.Steht = false;
        }
        else
        {
            if (!k.Steht)
                for (var i = 0; i < k.Stand.Length; i++) k.Skelett.SetBonePose(i, k.Stand[i]);
            k.Steht = true;
            var atem = Mathf.DegToRad(1.25f) * (float)Math.Sin(Math.Tau * f.Phase / f.Dauer);
            k.Skelett.SetBonePoseRotation(k.Brust, k.Stand[k.Brust].Basis.GetRotationQuaternion() * new Quaternion(Vector3.Right, atem));
        }
        return true;
    }
}
