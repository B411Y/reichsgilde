using Godot;
using Armrotation = System.Numerics.Quaternion;
using Armpunkt = System.Numerics.Vector3;
using static Reichsgilde.Griffgeometrie;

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

    private static Armpunkt Meter(Vector3 v) => new(v.X, v.Y, v.Z);
    private static Vector3 Stadt(Armpunkt p) => new(p.X, p.Y, p.Z);
    private static Armrotation Kettendrehung(Basis b) => Griffgeometrie.Rahmen(Meter(b.X), Meter(b.Y));
    private static Quaternion Gelenk(Armrotation q) => new(q.X, q.Y, q.Z, q.W);

    // Die beiden Marken gehören demselben Bügel, auch während der Übergabe.
    // Zuerst Clips und Schultern auswerten, danach die erreichbare Bügelmitte
    // bestimmen. Zuletzt beide Arme und den Eimer mit genau dieser Mitte zeichnen.
    private readonly record struct Handziel(Eimerhaltung Haltung, Vector3 Versatz, float Gewicht = 1, float Stuetze = 0)
    {
        public Vector3 Ort => Haltung.Griff + Versatz;
    }

    private sealed class Eimerhaltung
    {
        public Vector3 Griff;
        public Basis Blick;
        public float Kippen, Wasser;
        public Vector3? Lippe;
        public Kettenarm? Erste, Zweite;

        public void Anlegen(Kettenarm arm)
        {
            if (Erste == null) Erste = arm;
            else Zweite = arm;
        }

        public void Anpassen(Loeschkette k)
        {
            if (Erste is { } a)
            {
                var ziel = Meter(Griff);
                if (Zweite is { } b)
                {
                    if (a.Gewicht < b.Gewicht || a.Stuetzt) (a, b) = (b, a);
                    var v = b.Raum.Mitte - a.Raum.Mitte;
                    var zuWeit = v.Length() - a.Raum.Radius - b.Raum.Radius;
                    if (zuWeit > 0 && a.Person != b.Person)
                    {
                        // Ein kleiner Schritt aus dem Stand bei besonders kurzen Armen.
                        // Der nächste Stand entsteht wieder vom Kernplatz aus.
                        var richtung = Flach(Stadt(v));
                        var weg = Mathf.Min(0.16f, (zuWeit + 0.002f) * v.Length() / Mathf.Max(0.01f, 2 * richtung.Length()));
                        var schritt = richtung.Normalized() * weg * b.Gewicht;
                        a.Nachtreten(schritt);
                        b.Nachtreten(-schritt);
                    }
                    ziel = Armpunkt.Lerp(a.Raum.Begrenzen(ziel), Griffgeometrie.Gemeinsam(ziel, a.Raum, b.Raum), b.Gewicht);
                    b.Stellen(ziel, k.Probe);
                }
                else ziel = a.Raum.Begrenzen(ziel);
                a.Stellen(ziel, k.Probe);
                Griff = Stadt(ziel);
            }
        }

        public void Zeichnen(Loeschkette k)
        {
            k.Eimer.Zeigen(Griff, Blick, Kippen, Wasser);
            if (Lippe is { } lippe) k.Eimer.Band(lippe, Griff - Vector3.Up * 0.20f);
        }
    }

    // Einmal je Rig die bereits an den Werkzeugen erprobte geschlossene Hand
    // des Schöpfclips lesen. Kein zweites Beugen auf eine animierte Fingerpose.
    private readonly Dictionary<int, Dictionary<string, Quaternion>> _kettenFinger = new();

    private Dictionary<string, Quaternion> Faustpose(Figur f)
    {
        if (_kettenFinger.TryGetValue(f.ProbeArt, out var pose)) return pose;
        pose = new();
        var clip = f.Spieler.GetAnimation("Schoepfen");
        for (int i = 0; i < clip.GetTrackCount(); i++)
        {
            if (clip.TrackGetType(i) != Animation.TrackType.Rotation3D) continue;
            var name = clip.TrackGetPath(i).GetConcatenatedSubNames().ToString();
            if (IstFinger(name)) pose[name] = clip.RotationTrackInterpolate(i, 0).Normalized();
        }
        return _kettenFinger[f.ProbeArt] = pose;
    }

    private sealed class Kettenarm
    {
        public readonly Helfer Person;
        private readonly Skeleton3D _sk;
        private readonly int _oben, _unten, _hand, _eltern;
        private readonly float _seite;
        private readonly List<(int Index, Quaternion Griff)> _finger = new();
        private readonly Armrotation _handImGriff;
        private readonly Vector3 _marke;
        private Transform3D _ort;
        private Transform3D _o, _u, _h;
        private Armrotation _faust;
        private Vector3 _versatz;
        public Bereich Raum;
        public bool Stuetzt;
        public float Gewicht;

        public Kettenarm(Helfer h, Skeleton3D sk, bool links, Dictionary<string, Quaternion> pose)
        {
            Person = h;
            _sk = sk;
            var name = links ? "Left" : "Right";
            _seite = links ? 1 : -1;
            _oben = sk.FindBone(name + "UpperArm");
            _unten = sk.FindBone(name + "LowerArm");
            _hand = sk.FindBone(name + "Hand");
            _eltern = sk.GetBoneParent(_oben);
            // Die Knöchel verlaufen schräg durch den lokalen Handraum. Ihre
            // Querachse muss am Bügel entlang zeigen, nicht zum Ellbogen.
            var hand = sk.GetBoneGlobalRest(_hand).AffineInverse();
            Vector3 Ansatz(string finger) => hand * sk.GetBoneGlobalRest(sk.FindBone(name + finger + "Proximal")).Origin;
            var zeige = Ansatz("Index");
            var klein = Ansatz("Little");
            var mitte = (zeige + Ansatz("Middle") + Ansatz("Ring") + klein) * 0.25f;
            var achse = Griffgeometrie.Rahmen(Meter((klein - zeige) * _seite), Meter(mitte));
            _handImGriff = Armrotation.Conjugate(achse);
            var mass = Mathf.Clamp(sk.GlobalTransform.Basis.X.Length(), 0.55f, 1.6f);
            var radius = Eimergruppe.GriffRadius / mass + 0.008f; // bis zur Mitte des Fingers
            _marke = mitte + Stadt(Armpunkt.Transform(new Armpunkt(0, -0.017f, radius), achse));
            foreach (var glied in new[] { "ThumbMetacarpal", "ThumbProximal" })
                if (pose.TryGetValue(name + glied, out var daumen))
                    _finger.Add((sk.FindBone(name + glied), daumen));
            foreach (var finger in new[] { "Index", "Middle", "Ring", "Little" })
            {
                var wurzel = name + finger + "Proximal";
                var zwischen = name + finger + "Intermediate";
                if (!pose.TryGetValue(wurzel, out var grund) || !pose.TryGetValue(zwischen, out var ende)) continue;
                var index = sk.FindBone(zwischen);
                var laenge = sk.GetBoneRest(index).Origin.Length();
                var von = Armpunkt.Transform(Meter(Ansatz(finger) - _marke), _handImGriff);
                var (eins, zwei) = Griffgeometrie.Beugen(von, laenge, radius);
                // Die Verdrehung um die Fingerachse aus dem Clip bewahren.
                // Erst Grundglied, dann das zweite Glied im neuen Elternraum.
                var quer = Gelenk(achse);
                var erstes = (Gelenk(Griffgeometrie.Ausrichten(Meter(grund * Vector3.Up), Meter(quer * Stadt(eins)))) * grund).Normalized();
                var zweites = (Gelenk(Griffgeometrie.Ausrichten(Meter(ende * Vector3.Up),
                    Meter(erstes.Inverse() * (quer * Stadt(zwei))))) * ende).Normalized();
                _finger.Add((sk.FindBone(wurzel), erstes));
                _finger.Add((index, zweites));
            }
        }

        public void Vorbereiten(Transform3D ort, Handziel ziel, float fingergewicht)
        {
            _ort = ort;
            _versatz = ziel.Versatz;
            Stuetzt = ziel.Stuetze > 0;
            Gewicht = ziel.Gewicht;
            fingergewicht *= Gewicht;
            _o = ort * _sk.GetBoneGlobalPose(_oben);
            _u = ort * _sk.GetBoneGlobalPose(_unten);
            _h = ort * _sk.GetBoneGlobalPose(_hand);
            var blick = ziel.Haltung.Blick;
            var x = blick.X;
            if (x.Dot(Person.Knoten.Basis.X) < 0) x = -x;
            var vor = x.Cross(Vector3.Up);
            var senken = Mathf.Clamp((_o.Origin.Y - ziel.Ort.Y) * 1.15f, -0.45f, 1.3f);
            var griff = Griffgeometrie.Rahmen(Meter(x), Meter(vor - Vector3.Up * senken));
            if (Stuetzt) griff = Armrotation.Normalize(griff * Armrotation.CreateFromAxisAngle(Armpunkt.UnitY, Mathf.Pi * ziel.Stuetze));
            _faust = Griffgeometrie.Einheit(griff * _handImGriff);
            var marke = Armpunkt.Transform(Meter(_marke) * ort.Basis.X.Length(), _faust);
            var radius = _o.Origin.DistanceTo(_u.Origin) + _u.Origin.DistanceTo(_h.Origin) - 0.002f;
            Raum = new(Meter(_o.Origin - _versatz) + marke, radius);
            ziel.Haltung.Anlegen(this);
            fingergewicht *= 1 - ziel.Stuetze;
            if (fingergewicht <= 0) return;
            foreach (var (index, rotation) in _finger)
                _sk.SetBonePoseRotation(index, fingergewicht >= 1 ? rotation :
                    _sk.GetBonePoseRotation(index).Normalized().Slerp(rotation, fingergewicht).Normalized());
        }

        public void Nachtreten(Vector3 schritt)
        {
            Person.Knoten.Position += schritt;
            _ort.Origin += schritt;
            _o.Origin += schritt;
            _u.Origin += schritt;
            _h.Origin += schritt;
            Raum = Raum with { Mitte = Raum.Mitte + Meter(schritt) };
        }

        public void Stellen(Armpunkt griff, Griffprobe? probe)
        {
            var s = Meter(_o.Origin);
            var ziel = s + (griff - Raum.Mitte);
            var pol = Person.Knoten.Basis * new Vector3(_seite, -1.3f, -0.5f);
            var pose = Griffgeometrie.Loesen(s, Meter(_u.Origin), Meter(_h.Origin), ziel, Meter(pol),
                Kettendrehung(_ort.Basis * _sk.GetBoneGlobalPose(_eltern).Basis), Kettendrehung(_o.Basis), Kettendrehung(_u.Basis), _faust);
            // Nur lokale Einheitsquaternionen schreiben. Die interpolierten
            // Skalen und Positionen des Clips bleiben an ihren Knochen.
            void Mischen(int knochen, Armrotation q) => _sk.SetBonePoseRotation(knochen,
                _sk.GetBonePoseRotation(knochen).Normalized().Slerp(Gelenk(q), Gewicht).Normalized());
            Mischen(_oben, pose.Oben);
            Mischen(_unten, pose.Unten);
            Mischen(_hand, pose.Hand);
            if (!Stuetzt && Gewicht >= 1 && probe != null)
            {
                var ist = _ort * (_sk.GetBoneGlobalPose(_hand) * _marke);
                probe.Messen(ist.DistanceTo(Stadt(griff) + _versatz), Person);
            }
        }
    }

    // Beim Aufnehmen und Eintauchen reicht die Vorbeuge allein nicht bis an
    // die Wasserlinie. Die Hüfte absenken, beide Füße am Ort des Clips halten.
    private sealed class Kettenknie(Skeleton3D sk)
    {
        private readonly int _huefte = sk.FindBone("Hips");
        private readonly int _links = sk.FindBone("LeftUpperLeg");
        private readonly int _rechts = sk.FindBone("RightUpperLeg");
        private readonly int _knieL = sk.FindBone("LeftLowerLeg");
        private readonly int _knieR = sk.FindBone("RightLowerLeg");
        private readonly int _fussL = sk.FindBone("LeftFoot");
        private readonly int _fussR = sk.FindBone("RightFoot");

        public void Senken(Transform3D ort, Basis blick, float tiefe)
        {
            var hub = Vector3.Up * tiefe;
            var r = ort.Basis * sk.GetBoneGlobalPose(sk.GetBoneParent(_huefte)).Basis;
            sk.SetBonePosePosition(_huefte, sk.GetBonePosePosition(_huefte) - r.Inverse() * hub);
            var eltern = Kettendrehung(ort.Basis * sk.GetBoneGlobalPose(_huefte).Basis);
            void Beugen(int bein, int knie, int fuss, float seite)
            {
                var o = ort * sk.GetBoneGlobalPose(bein);
                var u = ort * sk.GetBoneGlobalPose(knie);
                var f = ort * sk.GetBoneGlobalPose(fuss);
                var pose = Griffgeometrie.Loesen(Meter(o.Origin), Meter(u.Origin), Meter(f.Origin),
                    Meter(f.Origin + hub), Meter(blick.Z + blick.X * seite), eltern,
                    Kettendrehung(o.Basis), Kettendrehung(u.Basis), Kettendrehung(f.Basis));
                sk.SetBonePoseRotation(bein, Gelenk(pose.Oben));
                sk.SetBonePoseRotation(knie, Gelenk(pose.Unten));
                sk.SetBonePoseRotation(fuss, Gelenk(pose.Hand));
            }
            Beugen(_links, _knieL, _fussL, 0.18f);
            Beugen(_rechts, _knieR, _fussR, -0.18f);
        }
    }

    private void Kettengriff(Helfer h, Transform3D stadt)
    {
        if (h.Figur.Finger is not { } stufe || (h.Rechts ?? h.Links) is not { } ziel) return;
        var sk = stufe.Skelett;
        var ort = stadt * sk.GlobalTransform;
        if (h.AmOrt)
        {
            var index = h.Wirbel ??= sk.FindBone("Spine");
            if (index >= 0)
            {
                var griff = ziel.Haltung.Griff;
                var gewichtung = Mathf.Max(h.Links?.Gewicht ?? 0, h.Rechts?.Gewicht ?? 0);
                var ab = Mathf.Clamp(h.Hoehe - (griff.Y - h.Knoten.Position.Y), 0, 0.92f);
                var tiefe = Mathf.Min(0.35f * ort.Basis.X.Length(), Mathf.Max(0, ab - 0.28f) * 0.72f) * gewichtung;
                if (tiefe > 0.001f)
                    (h.Knie ??= new Kettenknie(sk)).Senken(ort, h.Knoten.Basis, tiefe);
                var zumGriff = Flach(griff - h.Knoten.Position);
                var reichweite = Mathf.Max(0, zumGriff.Length() - h.Hoehe * 0.38f);
                var rad = Mathf.Min(1.38f, 0.10f + ab * 1.35f + reichweite * 1.05f) * gewichtung;
                var seite = Vector3.Up.Cross(zumGriff).Normalized();
                if (seite.IsZeroApprox()) seite = h.Knoten.Basis.X;
                var eltern = Kettendrehung(ort.Basis * sk.GetBoneGlobalPose(sk.GetBoneParent(index)).Basis);
                var neigen = Armrotation.CreateFromAxisAngle(Meter(seite), rad);
                var wirbel = Kettendrehung(ort.Basis * sk.GetBoneGlobalPose(index).Basis);
                sk.SetBonePoseRotation(index, Gelenk(Griffgeometrie.Lokal(eltern, neigen * wirbel)));
            }
        }
        var gewicht = stufe.Faust ? 0 : stufe.Gewicht;
        if (h.Rechts is { } rechts)
            (h.ArmRechts ??= new Kettenarm(h, sk, false, Faustpose(h.Figur))).Vorbereiten(ort, rechts, gewicht);
        if (h.Links is { } links)
            (h.ArmLinks ??= new Kettenarm(h, sk, true, Faustpose(h.Figur))).Vorbereiten(ort, links, gewicht);
    }
}
