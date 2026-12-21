using Godot;
using V = System.Numerics.Vector3;

namespace Reichsgilde;

// Die Hilfsknochen sind unbelebt deckungsgleich mit der geprüften
// VAT-Bindung. Nur der Versatz aus der Feder kommt im Nahnetz dazu.
internal sealed class GugelKette
{
    private readonly Skeleton3D _sk;
    private readonly int[] _knochen = new int[GugelFeder.Anzahl];
    private readonly int[] _eltern = new int[GugelFeder.Anzahl];
    private readonly Transform3D[] _invers = new Transform3D[GugelFeder.Anzahl];
    private readonly Vector3[] _bahn;
    private readonly float _beweglichkeit;
    private readonly GugelFeder _feder = new();

    internal GugelKette(Skeleton3D sk, Vector3[]? stadt = null)
    {
        _sk = sk;
        // Auf dem kurzen, steil ansteigenden Arbeitskragen rutscht der
        // breite Stoff weniger weit als auf dem flacheren Stadtkragen.
        _beweglichkeit = stadt == null ? .45f : 1f;
        // Ringmitten der Arbeitsgugel aus kp1_gugel.py. Der zweite und
        // dritte Griff sind weich an Hals und Brust gewichtet.
        _bahn = stadt ?? [new(.006f,1.601f,-.059f), new(.004f,1.529f,-.065f), new(-.002f,1.420f,-.098f)];
        string[] namen = stadt == null ? ["Head", "Neck", "UpperChest"] : ["Head", "neck_01", "spine_03"];
        for (int i = 0; i < _knochen.Length; i++)
        {
            int eltern = _eltern[i] = sk.FindBone(namen[i]);
            _invers[i] = sk.GetBoneGlobalRest(eltern).AffineInverse();
            if (stadt == null)
            {
                _knochen[i] = sk.FindBone($"Gugel_{i}_{namen[i]}");
                continue;
            }
            int k = _knochen[i] = sk.GetBoneCount();
            sk.AddBone($"Gugel_{i}");
            sk.SetBoneParent(k, eltern);
            sk.SetBoneRest(k, _invers[i] * new Transform3D(Basis.Identity, stadt[i]));
            sk.ResetBonePose(k);
        }
    }

    internal void Reset() => _feder.Reset();

    private static V Punkt(Vector3 p) => new(p.X,p.Y,p.Z);

    internal void Stellen(float zeit, bool neu = false)
    {
        Span<V> kontur = stackalloc V[4];
        Span<V> aussen = stackalloc V[3];
        Span<Transform3D> bezug = stackalloc Transform3D[3];
        var welt = _sk.GlobalTransform;
        for (int i = 0; i < 3; i++)
        {
            bezug[i] = welt * _sk.GetBoneGlobalPose(_eltern[i]);
            var lage = bezug[i] * _invers[i];
            if (i == 0) kontur[0] = Punkt(lage * (_bahn[0] + Vector3.Up * .078f));
            kontur[i+1] = Punkt(lage * _bahn[i]);
            aussen[i] = Punkt(-lage.Basis.Z.Normalized());
        }
        _feder.Schritt(zeit, kontur, aussen, welt.Basis.Scale.Y, neu);
        for (int i = 0; i < 3; i++)
        {
            var p = _feder[i] * _beweglichkeit;
            var delta = bezug[i].Basis.Inverse() * new Vector3(p.X,p.Y,p.Z);
            _sk.SetBonePosePosition(_knochen[i], _sk.GetBoneRest(_knochen[i]).Origin + delta);
        }
    }
}
