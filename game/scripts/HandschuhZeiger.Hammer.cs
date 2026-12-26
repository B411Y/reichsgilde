using Godot;

namespace Reichsgilde;

// Der Bauhammer im Baumodus (Clips Hammer_* in handschuh_zeiger.glb, Folge in HammerAblauf.cs). Solange er in der Hand ist, ruht die übrige
// Haltungslogik (kein Zeigen, Tippen, Greifen, Winken, keine Neigung): die Schlagfläche trifft beim Schlag den Mauspunkt.
public partial class HandschuhZeiger
{
    private HammerAblauf? _hammerAblauf;
    private bool _baumenue;
    private Node3D? _ankerHammer, _staub;

    private readonly List<(Node3D Knoten, Transform3D Grund, Transform3D Fest)> _markeFest = new();

    private double _aufschlag; // Sekunden in Hammer_schlag, ab denen der Staub fliegt

    /// <summary>Der Bau ist bestätigt; <paramref name="ton"/> erklingt beim sichtbaren Aufschlag, ohne sichtbaren Hammer sofort.</summary>
    public void HammerSchlag(Action ton)
    {
        if (_hammerAblauf is { } hammer && _flaeche.Visible) hammer.Schlagen(ton);
        else
        {
            _hammerAblauf?.Schlagen();
            ton();
        }
    }

    /// <summary>Wann im Clip der Staub beginnt: die erste Stütze, an der ein Staubkorn zu sehen ist (keine zweite feste Zahl).</summary>
    private double StaubBeginn()
    {
        var beginn = double.MaxValue;
        if (_spieler?.HasAnimation(HammerAblauf.Schlag) == true)
        {
            var clip = _spieler.GetAnimation(HammerAblauf.Schlag);
            for (var spur = 0; spur < clip.GetTrackCount(); spur++)
            {
                if (clip.TrackGetType(spur) != Animation.TrackType.Scale3D || !clip.TrackGetPath(spur).ToString().Contains("Staub")) continue;
                for (var i = 0; i < clip.TrackGetKeyCount(spur); i++)
                    if (clip.TrackGetKeyValue(spur, i).AsVector3().X > 0.001f) { beginn = Math.Min(beginn, clip.TrackGetKeyTime(spur, i)); break; }
            }
        }
        return beginn < double.MaxValue ? beginn : 0; // ohne Staub klingt es mit dem Beginn des Schlags
    }

    /// <summary>Der gewählte Platz passt nicht.</summary>
    public void HammerAblehnen() => _hammerAblauf?.Ablehnen();

    private void HammerLaden(Node wurzel)
    {
        _ankerHammer = wurzel.FindChild("Anker_Hammer", true, false) as Node3D;
        _staub = wurzel.FindChild("Staub", true, false) as Node3D;
        if (_ankerHammer is null)
        {
            GD.PushWarning("[handschuh] Kein Bauhammer in der Datei: im Baumodus bleibt die Hand leer");
            return;
        }
        _hammerAblauf = new HammerAblauf(Laenge, () => GD.Randf());
        _aufschlag = StaubBeginn();
    }

    /// <summary>
    /// Das „?“ hängt am Wurzelknochen und läge in der Hammerhaltung quer hinter der Faust. Mit dem Hammer steht es darum aufrecht an der Stelle
    /// wie bei der Zeigehand und vor der Hand (die Kamera ist orthogonal: näher ändert nichts an Lage und Größe im Bild).
    /// </summary>
    private void HammerMarke()
    {
        var hammer = _hammerAblauf is { Aktiv: true };
        foreach (var (knoten, grund, fest) in _markeFest)
        {
            if (!hammer)
            {
                if (knoten.TopLevel) { knoten.TopLevel = false; knoten.Transform = grund; }
                continue;
            }
            knoten.TopLevel = true; // unabhängig vom Knochen, der erst später im Bild nachgezogen wird
            var lage = _skelett!.GlobalTransform * fest;
            lage.Origin += _kamera.GlobalTransform.Basis.Z * RoseVor;
            knoten.GlobalTransform = lage;
        }
    }

    /// <summary>Beim Laden, in der Haltung Zeigen: wo das „?“ im Raum des Skeletts steht.</summary>
    private void HammerMarkeMerken()
    {
        foreach (var marke in new[] { _marke, _markeUmriss })
            if (marke?.GetParent() is BoneAttachment3D halter && _skelett!.FindBone(halter.BoneName) is >= 0 and var knochen)
                _markeFest.Add((marke, marke.Transform, _skelett.GetBoneGlobalPose(knochen) * marke.Transform));
    }

    /// <summary>Jedes Bild statt der Haltung: true, solange der Hammer die Hand führt.</summary>
    private bool HammerHaltung()
    {
        if (_hammerAblauf is not { } hammer) return false;
        if (_klinke.Laeuft || Ladebildschirm.Aktuell is not null)
        {
            if (hammer.Aktiv) HandLeeren();
            return false;
        }
        var vorher = hammer.Aktiv;
        if (hammer.Clip == HammerAblauf.Schlag && _spieler!.AssignedAnimation == HammerAblauf.Schlag) // der Abspieler ist schon weitergerückt, der Staub also zu sehen
            hammer.Aufschlag(_spieler.IsPlaying() ? _spieler.CurrentAnimationPosition : Laenge(HammerAblauf.Schlag), _aufschlag);
        var start = hammer.Schritt(_letztesDt, _baumenue, _eingabeBild);
        if (!hammer.Aktiv)
        {
            if (vorher) HandLeeren();
            return false;
        }
        _eingabeBild = false;
        _winkenAktiv = false;
        _faustZiel = false;
        _winken.Schritt(_letztesDt, true, true); // wer mit dem Hammer wartet, dem wird nicht gewinkt
        if (start is { } s && _spieler!.HasAnimation(s.Clip))
        {
            _spieler.Play(s.Clip, s.Blende);
            _spieler.Seek(s.Ab, true);
            _spielt = s.Clip;
            if (LebenLog) GD.Print($"[hammer] {s.Clip} ab {s.Ab:0.00} s");
        }
        return true;
    }

    /// <summary>Hammer weg (auch bei Abbruch): die Haltungen beginnen wieder bei der Ruhe-Hand.</summary>
    private void HandLeeren()
    {
        _hammerAblauf?.Abbrechen();
        _ablauf.PoseSetzen(HandPose.Ruhe);
        _spielt = "";
    }

    /// <summary>Jedes Bild nach der Haltung: Hammer (samt Umriss, darunter) und Staub nur in Hammer-Clips; das Erscheinen und Verschwinden steckt im Clip.</summary>
    private void HammerSicht()
    {
        var da = HammerAblauf.ZeigtHammer(_spielt);
        if (_ankerHammer is not null) _ankerHammer.Visible = da;
        if (_staub is not null) _staub.Visible = da;
    }
}
