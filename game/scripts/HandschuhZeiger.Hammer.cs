using Godot;

namespace Reichsgilde;

// Der Bauhammer im Baumodus (Clips Hammer_* in handschuh_zeiger.glb, Folge in HammerAblauf.cs). Solange er in der Hand ist, ruht die übrige
// Haltungslogik (kein Zeigen, Tippen, Greifen, Winken, keine Neigung): die Schlagfläche trifft beim Schlag den Mauspunkt.
public partial class HandschuhZeiger
{
    private HammerAblauf? _hammerAblauf;
    private bool _baumenue;
    private Node3D? _ankerHammer, _staub;
    private readonly List<(MeshInstance3D Netz, StandardMaterial3D Stoff, bool Huelle)> _hammerStoffe = new();

    private readonly List<(Node3D Knoten, Transform3D Grund, Transform3D Fest)> _markeFest = new();

    /// <summary>Der Bau ist bestätigt.</summary>
    public void HammerSchlag() => _hammerAblauf?.Schlagen();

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
        // eigene Materialkopien: der Umriss teilt sein Material mit Hand und Fragezeichen, die nicht mitblenden dürfen
        foreach (var name in new[] { "Hammer", "Hammer_Umriss" })
        {
            if (wurzel.FindChild(name, true, false) is not MeshInstance3D netz || netz.Mesh is null) continue;
            for (var i = 0; i < netz.Mesh.GetSurfaceCount(); i++)
            {
                if (netz.Mesh.SurfaceGetMaterial(i) is not StandardMaterial3D vorlage) continue;
                var stoff = (StandardMaterial3D)vorlage.Duplicate();
                netz.SetSurfaceOverrideMaterial(i, stoff);
                _hammerStoffe.Add((netz, stoff, name == "Hammer_Umriss"));
            }
        }
        _hammerAblauf = new HammerAblauf(Laenge, () => GD.Randf());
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

    /// <summary>Jedes Bild nach der Haltung: die alten Clips haben keine Spur für Hammer und Staub, darum hier sichtbar oder nicht, mit Blende.</summary>
    private void HammerSicht()
    {
        var clip = _spielt.StartsWith("Hammer_", StringComparison.Ordinal) && _spieler!.AssignedAnimation == _spielt ? _spielt : "";
        var t = clip == "" ? 0 : _spieler!.IsPlaying() ? _spieler.CurrentAnimationPosition : Laenge(clip);
        var a = HammerAblauf.Deckkraft(clip, t, clip == "" ? 0 : Laenge(clip));
        if (_ankerHammer is not null) _ankerHammer.Visible = clip != "";
        if (_staub is not null) _staub.Visible = clip != "";
        foreach (var (netz, stoff, huelle) in _hammerStoffe)
        {
            var deckung = (float)(huelle ? HammerAblauf.HuellenDeckkraft(a) : a);
            netz.Visible = deckung > 0;
            stoff.Transparency = deckung >= 1 ? BaseMaterial3D.TransparencyEnum.Disabled : BaseMaterial3D.TransparencyEnum.AlphaHash;
            stoff.AlbedoColor = stoff.AlbedoColor with { A = deckung };
        }
    }
}
