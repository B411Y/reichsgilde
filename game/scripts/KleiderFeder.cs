using Godot;

namespace Reichsgilde;

// KS-8. Die Ketten rechnen in unskalierten Modellmetern. Ein Glied folgt dem
// vorigen, die acht Bahnen teilen einen geschlossenen, weich gewichteten Saum.
internal sealed class KleiderFeder
{
    internal const int Bahnen = 8, Reihen = 4;
    internal const int Anzahl = Bahnen * Reihen;
    internal readonly Vector3[] Versatz = new Vector3[Anzahl];
    private readonly Vector3[] _tempo = new Vector3[Anzahl], _zuletzt = new Vector3[Anzahl];
    private Transform3D _ort;
    private Vector3 _fahrt;
    private bool _bereit;
    private float _anteil;
    internal bool Aktiv { get; set; }
    internal bool Belegt => Aktiv || _anteil > 0;
    internal void Reset()
    {
        Array.Clear(_tempo);
        Array.Clear(Versatz);
        _bereit = false;
        _anteil = 0;
    }

    internal void Stellen(Vector3[] ziel, Transform3D ort, float zeit, bool lang)
    {
        if (zeit <= 0 && _bereit) return;
        if (!_bereit || zeit > .1f || FigurenLod.StoffNeuBeginnen(_ort.Origin.DistanceTo(ort.Origin)))
        {
            Reset();
            _ort = ort;
            _fahrt = Vector3.Zero;
            ziel.CopyTo(_zuletzt, 0);
            _bereit = true;
            return;
        }
        var basis = ort.Basis.Orthonormalized().Transposed();
        var drehung = basis * _ort.Basis.Orthonormalized();
        var fahrt = (ort.Origin - _ort.Origin) / zeit;
        var stoss = basis * (_fahrt - fahrt).LimitLength(1.6f);
        _fahrt = fahrt;
        _ort = ort;
        _anteil = Mathf.MoveToward(_anteil, Aktiv ? 1 : 0, zeit * 5);
        var schritte = Math.Max(1, Mathf.CeilToInt(zeit * 120));
        float dt = zeit / schritte;
        for (int i = 0; i < Anzahl; i++)
        {
            int g = i % Reihen;
            if (g == 0) continue;
            float frei = g * g / 9f * (lang ? 1f : .52f);
            var relativ = _zuletzt[i] - _zuletzt[i-g];
            var traegheit = drehung * relativ - (ziel[i] - ziel[i-g]);
            traegheit.Y = 0;
            var v = drehung * _tempo[i] + stoss * (.42f * frei);
            var x = drehung * Versatz[i] + traegheit * (.31f * frei * _anteil);
            for (int j = 0; j < schritte; j++)
            {
                v += ((Versatz[i-1] * .55f - x) * (lang ? 150 : 260) - v * (lang ? 12 : 17)) * dt;
                x += v * dt;
            }
            // Begrenzung nach innen schützt den vorab bestimmten Beinfreiraum.
            var aussen = Grundrichtung(i);
            x -= aussen * Math.Min(0, x.Dot(aussen) + .012f * frei);
            Versatz[i] = x.LimitLength(_anteil * frei * .063f);
            _tempo[i] = _anteil == 0 ? Vector3.Zero : v;
        }
        ziel.CopyTo(_zuletzt, 0);
    }

    private static Vector3 Grundrichtung(int i)
    {
        float a = Mathf.Tau * (i / Reihen) / Bahnen;
        return new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
    }

    // Eingesetzte Keile. Die Knie bestimmen den Vorlauf, die Knöchel den
    // hinteren Faltenzug. Bewegungen der Beine gehen nur in die Hülle ein.
    internal static Vector3[] Form(Skeleton3D sk, bool lang, bool ruhe = false)
    {
        Vector3 Ort(string name)
        {
            int b = sk.FindBone(name);
            if (b < 0) throw new InvalidOperationException("Stufe 20 ohne " + name);
            return (ruhe ? sk.GetBoneGlobalRest(b) : sk.GetBoneGlobalPose(b)).Origin;
        }
        var becken = Ort("pelvis");
        var l = Ort("thigh_l"); var r = Ort("thigh_r");
        var kl = Ort("calf_l"); var kr = Ort("calf_r");
        var fl = Ort("foot_l"); var fr = Ort("foot_r");
        var bund = becken + new Vector3(0, lang ? .171f : .182f, lang ? .032f : .072f);
        var lage = new Vector3[Anzahl];
        for (int g = 0; g < Reihen; g++)
        {
            float t = g / 3f;
            float y = Mathf.Lerp(bund.Y, (lang ? .132f : .545f) + .32f * (becken.Y - (lang ? .865f : .928f)), t);
            Vector3 Schnitt(Vector3 h, Vector3 k, Vector3 f)
            {
                var a = y >= k.Y ? h : k;
                var b = y >= k.Y ? k : f;
                return a.Lerp(b, Mathf.Clamp((a.Y-y) / Math.Max(.01f, a.Y-b.Y), 0, 1));
            }
            var links = Schnitt(l, kl, fl);
            var rechts = Schnitt(r, kr, fr);
            var mitte = (links + rechts) * .5f;
            float halb = Math.Abs(links.Z - rechts.Z) * .5f;
            float rx = lang ? g switch { 0 => .124f, 1 => .199f, 2 => .236f, _ => .304f }
                            : g switch { 0 => .151f, 1 => .194f, 2 => .218f, _ => .238f };
            float rz = lang ? g switch { 0 => .096f, 1 => .171f, 2 => .195f, _ => .24f }
                            : g switch { 0 => .118f, 1 => .162f, 2 => .19f, _ => .193f };
            if (g == 0) mitte = bund;
            else
            {
                mitte.X = Mathf.Lerp(bund.X, mitte.X, t * .6f);
                mitte.Z += lang ? (g == 3 ? .042f : -.006f) : (g == 1 ? .029f : .004f);
                rz += halb * (lang ? 1.03f : .97f);
            }
            for (int b = 0; b < Bahnen; b++)
            {
                int i = Reihen*b+g;
                var u = Grundrichtung(i);
                float hub = g == 0 ? 0 : Mathf.Clamp((links.Z - rechts.Z) * u.X * u.Z * .12f, -.024f, .024f);
                lage[i] = new Vector3(mitte.X + rx*u.X, y + hub, mitte.Z + rz*u.Z);
            }
        }
        return lage;
    }
}
