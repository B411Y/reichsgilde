using Godot;

namespace Reichsgilde;

// „Nein“ beim Klick auf Gesperrtes: der Zeigefinger wackelt zweimal kurz (NeinWackeln, ZeigerRegel.cs). Ohne eigenen Clip:
// die Hand steht dafür in Zeigen, und nach dem Abspieler wird das Grundgelenk des Zeigefingers um die Blickachse gedreht.
public partial class HandschuhZeiger
{
    private readonly NeinWackeln _nein = new();
    private bool _gesperrt, _faustZiel;
    private double _faustGewicht;
    private Transform3D _faustLokal;
    private int _zeigefinger = -1;

    private void NeinLaden()
    {
        _zeigefinger = _skelett!.FindBone("finger2-1.R");
        if (_zeigefinger < 0) _zeigefinger = _skelett.FindBone("finger2-1_R");
        if (_zeigefinger < 0) GD.PushWarning("[handschuh] Zeigefinger-Knochen fehlt: kein „Nein“-Wackeln");
    }

    private void Nein()
    {
        if (_hammerAblauf is { Aktiv: true } hammer) { hammer.Ablehnen(); return; } // mit dem Hammer wackelt er, die Hand bleibt zu
        if (_zeigefinger < 0 || _spieler?.HasAnimation("Zeigen") != true) return;
        _nein.Start();
        _ablauf.PoseSetzen(HandPose.Zeigen); // ohne Übergang, sonst wäre das Wackeln schon vorbei
        _spieler.Play("Zeigen", HandschuhModell.BlendSchleife);
        _spielt = "Zeigen";
        if (LebenLog) GD.Print("[nein] Klick auf Gesperrtes");
    }

    private void NeinAktualisieren(double dt)
    {
        if (!_nein.Laeuft) return;
        _nein.Schritt(dt);
        var achse = ((_skelett!.GlobalTransform.Basis.Inverse() * _kamera.GlobalTransform.Basis.Z).Normalized());
        var eltern = _skelett.GetBoneParent(_zeigefinger);
        var grund = eltern < 0 ? Quaternion.Identity : _skelett.GetBoneGlobalPose(eltern).Basis.GetRotationQuaternion();
        var drehung = grund.Inverse() * new Quaternion(achse, Mathf.DegToRad((float)_nein.Winkel)) * grund;
        _skelett.SetBonePoseRotation(_zeigefinger, drehung * _skelett.GetBonePoseRotation(_zeigefinger));
    }
}
