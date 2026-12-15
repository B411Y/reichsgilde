using Godot;

namespace Reichsgilde;

public partial class Stadtansicht
{
    // Nur im Klicktest. Misst am ausgewerteten Handknochen, unabhängig von
    // der Projektionsgröße des Eimers im Bild. Die offene Stützhand zählt nicht mit.
    private sealed class Griffprobe
    {
        private int _zahl, _daneben, _art;
        private double _bis = double.NaN;
        private float _maximum;
        private Loeschablauf.Arbeit _pose;

        public void Messen(float meter, Helfer h)
        {
            _zahl++;
            if (meter >= 0.001f) _daneben++;
            if (meter <= _maximum) return;
            (_maximum, _art, _pose) = (meter, h.Figur.ProbeArt, h.Pose.Art);
        }

        public void Melden(string id, double t)
        {
            if (double.IsNaN(_bis)) _bis = t + 2;
            if (t < _bis) return;
            if (_zahl > 0)
                GD.Print($"[kettengriff] {id} bei {t:0.00} s, {_daneben} von {_zahl} Handzielen ab 1 mm, " +
                    $"Maximum {_maximum * 1000:0.00} mm bei Rig {_art}, {_pose}");
            _bis = t + 2;
            _zahl = _daneben = 0;
            _maximum = 0;
        }
    }

    /// <summary>Nach der manuellen Clipauswertung im selben Bild. Gelenklängen,
    /// Handfläche (+Z) und Fingerachsen aus dem jeweiligen Spielrig.</summary>
    private sealed class Kettenarm
    {
        private readonly int _oben, _unten, _hand;
        private readonly float _seite;
        private readonly List<(int Index, Quaternion Ruhe, Quaternion Griff)> _finger = new();

        public Kettenarm(Skeleton3D sk, bool links, int art)
        {
            var name = links ? "Left" : "Right";
            _seite = links ? 1 : -1;
            _oben = sk.FindBone(name + "UpperArm");
            _unten = sk.FindBone(name + "LowerArm");
            _hand = sk.FindBone(name + "Hand");
            if (_hand < 0) return;
            var hand = sk.GetBoneGlobalRest(_hand);
            var anteil = art is 2 or 3 or 4 or 5 or 8 or 9 ? 0.55f : 1f;
            // Die halbe Faust wie in tools/modelle/passanten_arbeit.py.
            foreach (var finger in FingerNamen)
            {
                var daumen = finger == "Thumb";
                for (int j = 0; j < 2; j++)
                {
                    var glied = daumen ? j == 0 ? "Metacarpal" : "Proximal" : j == 0 ? "Proximal" : "Intermediate";
                    var index = sk.FindBone(name + finger + glied);
                    if (index < 0) continue;
                    var basis = sk.GetBoneGlobalRest(index).Basis.Orthonormalized();
                    var achse = basis.Inverse() * (daumen ? basis.Y : hand.Basis.Y).Cross(hand.Basis.Z).Normalized();
                    if (achse.IsZeroApprox()) continue;
                    var ruhe = sk.GetBoneRest(index).Basis.GetRotationQuaternion();
                    var winkel = (daumen ? 15 : 38) + j * 5;
                    _finger.Add((index, ruhe, ruhe * new Quaternion(achse.Normalized(), Mathf.DegToRad(winkel * anteil))));
                }
            }
        }

        public void Stellen(Skeleton3D sk, Transform3D lokal, Vector3? griff, bool stuetze, Helfer h, Griffprobe? probe)
        {
            if (_hand < 0 || _oben < 0 || _unten < 0) return;
            foreach (var glied in _finger)
                sk.SetBonePoseRotation(glied.Index, griff.HasValue && !stuetze ? glied.Griff : glied.Ruhe);
            if (griff is not { } punkt) return;
            var oben = sk.GetBoneGlobalPose(_oben);
            var unten = sk.GetBoneGlobalPose(_unten);
            var hand = sk.GetBoneGlobalPose(_hand);
            var a = oben.Origin.DistanceTo(unten.Origin);
            var b = unten.Origin.DistanceTo(hand.Origin);
            var ziel = lokal * punkt;
            var vor = (ziel - oben.Origin).Normalized();
            if (vor.IsZeroApprox() || a < 0.01f || b < 0.01f) return;
            var hoch = lokal.Basis.Y.Normalized();
            var rechts = vor.Cross(hoch).Normalized();
            if (rechts.IsZeroApprox()) rechts = Vector3.Right;
            var finger = new Basis(rechts, vor, rechts.Cross(vor)).Orthonormalized();
            if (!stuetze) finger *= new Basis(Vector3.Up, Mathf.Pi);
            // Die Hand reicht 8 cm über das Gelenk, der Henkel liegt in der Handfläche.
            var marke = new Vector3(0, 0.08f, 0.022f);
            var gelenk = ziel - finger * marke;
            var achse = (gelenk - oben.Origin).Normalized();
            var laenge = Mathf.Clamp(gelenk.DistanceTo(oben.Origin), Mathf.Abs(a - b) + 0.001f, a + b - 0.001f);
            var pol = new Vector3(_seite, -1.3f, -0.5f);
            var quer = (pol - achse * pol.Dot(achse)).Normalized();
            var x = (a * a + laenge * laenge - b * b) / (2 * laenge);
            var ellbogen = oben.Origin + achse * x + quer * Mathf.Sqrt(Mathf.Max(0, a * a - x * x));
            var ende = oben.Origin + achse * laenge;
            var dreh = new Quaternion((unten.Origin - oben.Origin).Normalized(), (ellbogen - oben.Origin).Normalized());
            var beuge = new Quaternion((hand.Origin - unten.Origin).Normalized(), (ende - ellbogen).Normalized());
            sk.SetBoneGlobalPose(_oben, new(new Basis(dreh) * oben.Basis, oben.Origin));
            sk.SetBoneGlobalPose(_unten, new(new Basis(beuge) * unten.Basis, ellbogen));
            sk.SetBoneGlobalPose(_hand, new(finger, ende));
            if (!stuetze && probe != null)
            {
                var ist = sk.GetBoneGlobalPose(_hand) * marke;
                probe.Messen((lokal.Basis.Inverse() * (ist - ziel)).Length(), h);
            }
        }
    }

    private void Kettengriff(Helfer h, Griffprobe? probe)
    {
        if (h.Figur.Finger is not { } stufe) return;
        var sk = stufe.Skelett;
        h.ArmLinks ??= new Kettenarm(sk, true, h.Figur.ProbeArt);
        h.ArmRechts ??= new Kettenarm(sk, false, h.Figur.ProbeArt);
        var lokal = sk.GlobalTransform.AffineInverse() * GlobalTransform;
        if (h.AmOrt && (h.Rechts ?? h.Links) is { } griff)
        {
            // Gegenlage zur Last. Zum Ufer tiefer aus der Hüfte nach vorn beugen.
            // Die Grundclips stellen Spine vor jeder Korrektur neu.
            var index = sk.FindBone("Spine");
            if (index >= 0)
            {
                var wirbel = sk.GetBoneGlobalPose(index);
                var ab = Mathf.Clamp(h.Hoehe - (griff.Y - h.Knoten.Position.Y), 0, 0.92f);
                var zumGriff = Flach(griff - h.Knoten.Position);
                var reichweite = Mathf.Max(0, zumGriff.Length() - h.Hoehe * 0.38f);
                var rad = Mathf.Min(1.18f, 0.10f + ab * 1.15f + reichweite * 0.85f);
                var seite = Vector3.Up.Cross(zumGriff).Normalized();
                if (seite.IsZeroApprox()) seite = h.Knoten.Basis.X;
                var neigen = new Basis((lokal.Basis * seite).Normalized(), rad);
                sk.SetBoneGlobalPose(index, new(neigen * wirbel.Basis, wirbel.Origin));
            }
        }
        var stuetze = h.Pose is { Art: Loeschablauf.Arbeit.Schuetten, Anteil: > 0.28 and < 0.83 } && h.AmOrt;
        h.ArmLinks.Stellen(sk, lokal, h.Links, stuetze, h, probe);
        h.ArmRechts.Stellen(sk, lokal, h.Rechts, false, h, probe);
    }
}
