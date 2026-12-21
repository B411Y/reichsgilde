using System.Numerics;

namespace Reichsgilde;

/// <summary>Kopfraum in Metern, y nach oben. Dieselben Kapseln für TressFX und die Zöpfe.</summary>
internal readonly record struct HaarKapsel(Vector3 A, Vector3 B, float Radius)
{
    internal Vector3 Lot(Vector3 p)
    {
        var ab = B - A;
        return A + ab * Math.Clamp(Vector3.Dot(p - A, ab) / Math.Max(1e-12f, ab.LengthSquared()), 0f, 1f);
    }

    internal Vector3 Aussen(Vector3 p, float zugabe)
    {
        var lot = Lot(p);
        var d = p - lot;
        float r = Radius + zugabe, l = d.Length();
        if (l >= r) return p;
        return lot + (l < 1e-7f ? -Vector3.UnitZ : d / l) * r;
    }

    // Die Ansicht dreht den ganzen Körper. Nur das Kinn folgt zusätzlich der Kopfpose.
    internal static void KinnHalsBrust(Span<HaarKapsel> aus, Quaternion drehung, Vector3 ort,
        Vector3 kinn = default, Quaternion? koerper = null)
    {
        Vector3 Kinn(float x) => ort + Vector3.Transform(new Vector3(x, -.050f, .081f) + kinn, drehung);
        Vector3 Rumpf(float x, float y, float z) => ort + Vector3.Transform(new Vector3(x, y, z), koerper ?? Quaternion.Identity);
        aus[0] = new(Kinn(-.022f), Kinn(.022f), .019f);
        aus[1] = new(Rumpf(0, -.067f, .010f), Rumpf(0, -.156f, .010f), .052f);
        aus[2] = new(Rumpf(-.133f, -.221f, .012f), Rumpf(.133f, -.221f, .012f), .078f);
    }

    internal static void Koerper(Span<HaarKapsel> aus, Quaternion drehung, Vector3 ort)
    {
        Vector3 Kopf(float y) => ort + Vector3.Transform(new Vector3(0, y, .008f), drehung);
        aus[0] = new(Kopf(.003f), Kopf(.057f), .069f);
        aus[1] = new(ort + new Vector3(0, -.041f, 0), ort + new Vector3(0, -.175f, 0), .044f);
        aus[2] = new(ort + new Vector3(-.158f, -.191f, 0), ort + new Vector3(.158f, -.191f, 0), .047f);
    }
}

/// <summary>Eine Kette pro freier Flechte. Die Querschnitte bewegen sich gemeinsam.
/// Aus der bereits an den Zielkopf angepassten TFX-Datei, ohne eigene Knochen oder neue Assets.</summary>
internal sealed class HaarBartKette
{
    internal const int Punkte = 32, Beginn = 5, Anzahl = 10;
    private const float Schritt = 1f / 60;
    private readonly Vector3[] _ruhe = new Vector3[Anzahl], _alt = new Vector3[Anzahl];
    private readonly float[] _laenge = new float[Anzahl];
    private readonly float _radius;
    private readonly int _seite;
    private readonly bool _stab;
    private Quaternion _lage, _letztePose;
    private int _still;
    private Vector3 _tempo, _letzterHalt, _geschwindigkeit;
    internal Quaternion Lage => _lage;
    internal Vector3[] Ort { get; } = new Vector3[Anzahl];
    internal Vector3 Ruhe(int k) => _ruhe[k];
    internal float Laenge(int k) => _laenge[k];
    internal float Radius => _radius;

    internal HaarBartKette(ReadOnlySpan<Vector4> haare, int ab, int seite, float radius, bool stab = false, int reihe = 0)
    {
        _radius = radius;
        _stab = stab;
        _seite = seite;
        int n = 0;
        for (int i = ab * Punkte; i < haare.Length; i += Punkte)
        {
            if (seite != 0 && Math.Sign(haare[i].X) != seite) continue;
            if (reihe != 0 && (haare[i + Beginn].Z < -.04f ? -1 : 1) != reihe) continue;
            n++;
            for (int k = 0; k < Anzahl; k++)
            {
                float j = Beginn + (Punkte - 1 - Beginn) * k / (Anzahl - 1f);
                int a = (int)j;
                var p = Vector4.Lerp(haare[i + a], haare[i + Math.Min(a + 1, Punkte - 1)], j - a);
                _ruhe[k] += new Vector3(p.X, p.Y, p.Z);
            }
        }
        if (n == 0) throw new InvalidDataException("Leere Zopfkette");
        for (int k = 0; k < Anzahl; k++)
        {
            _ruhe[k] /= n;
            if (k > 0) _laenge[k] = Vector3.Distance(_ruhe[k - 1], _ruhe[k]);
        }
    }

    // Mittlere Bewegung der Aufhängung aus denselben Hautdreiecken wie im Bandshader.
    // Einmal bei der Auswahl ausrechnen, pro Bild bleiben nur die 16 Formgewichte.
    internal static Vector3[] Kinnformen(ReadOnlySpan<Vector4> anker, ReadOnlySpan<Vector4> netz, int ab)
    {
        int n = anker.Length / 2, nv = netz.Length / 17;
        if (ab < 0 || ab >= n || nv == 0 || netz.Length != nv * 17) return [];
        var summe = new float[nv];
        for (int j = ab; j < n; j++)
        {
            var a = anker[2 * j];
            var w = anker[2 * j + 1];
            if ((uint)a.X >= nv || (uint)a.Y >= nv || (uint)a.Z >= nv) return [];
            summe[(int)a.X] += 1 - w.X - w.Y;
            summe[(int)a.Y] += w.X;
            summe[(int)a.Z] += w.Y;
        }
        var formen = new Vector3[16];
        for (int v = 0; v < nv; v++)
        {
            if (summe[v] == 0) continue;
            for (int i = 0; i < formen.Length; i++)
            {
                var p = netz[(i + 1) * nv + v];
                formen[i] += new Vector3(p.X, p.Y, p.Z) * (summe[v] / (n - ab));
            }
        }
        return formen;
    }

    internal void Start(Quaternion q, Vector3 ort)
    {
        _lage = _letztePose = q;
        _still = 0;
        _tempo = _geschwindigkeit = Vector3.Zero;
        _letzterHalt = ort + Vector3.Transform(_ruhe[0], q);
        for (int i = 0; i < Anzahl; i++) _alt[i] = Ort[i] = ort + Vector3.Transform(_ruhe[i], q);
    }

    // Ein einziges Kugelgelenk. Alle Querschnitte drehen mit derselben Orientierung.
    // Kontakt korrigiert nur den Winkel, nie die Länge oder die Lage der Wurzel.
    private void Pendeln(Quaternion q, ReadOnlySpan<HaarKapsel> huelle, float g, float daempfung, float steif, int runden)
    {
        var v = (Ort[0] - _letzterHalt) / Schritt;
        // Eine feste Aufhängung übernimmt wieder die bereits unter Schwerkraft
        // gesetzte Ruheform. So können konkurrierende Kontakte nicht nachzittern.
        _still = v.LengthSquared() < 1e-8f && Math.Abs(Quaternion.Dot(_letztePose,q)) > .999999f
            ? Math.Min(_still + 1, 120) : 0;
        _letztePose = q;
        var stoss = (v - _geschwindigkeit) / Schritt;
        _letzterHalt = Ort[0];
        _geschwindigkeit = v;
        var arm = Vector3.Transform(_ruhe[^1] - _ruhe[0], _lage);
        var kraft = -g * Vector3.UnitY - stoss / Math.Max(1f, stoss.Length()/12f);
        _tempo = _tempo * (1 - daempfung) + Vector3.Cross(arm, kraft) * (Schritt / Math.Max(.01f, arm.LengthSquared()));
        float tempo = _tempo.Length();
        if (tempo > 1e-6f)
            _lage = Quaternion.Normalize(Quaternion.CreateFromAxisAngle(_tempo / tempo, Math.Min(tempo, 4) * Schritt) * _lage);
        _lage = Quaternion.Slerp(_lage, q, Math.Clamp(.13f * steif, .03f, .12f));
        for (int r = 0; r < runden; r++)
        {
            bool frei = true;
            for (int i = 1; i < Anzahl; i++)
            {
                var hebel = Vector3.Transform(_ruhe[i] - _ruhe[0], _lage);
                var p = Ort[0] + hebel;
                foreach (var k in huelle)
                {
                    var achse = Vector3.Cross(hebel, k.Aussen(p, _radius + .002f) - p);
                    float l = achse.Length();
                    if (l < 1e-9f) continue;
                    _lage = Quaternion.Normalize(Quaternion.CreateFromAxisAngle(achse/l,
                        Math.Min(.15f, l / Math.Max(1e-6f, hebel.LengthSquared()))) * _lage);
                    frei = false;
                    break;
                }
                if (!frei) break;
            }
            if (frei) break;
        }
        if (_still > 24)
        {
            float ruhe = (_still - 24) / 96f;
            _tempo *= 1 - ruhe;
            _lage = Quaternion.Slerp(_lage, q, ruhe * ruhe);
        }
        for (int i = 1; i < Anzahl; i++)
            Ort[i] = Ort[0] + Vector3.Transform(_ruhe[i] - _ruhe[0], _lage);
    }

    internal void Takt(Quaternion q, Vector3 ort, ReadOnlySpan<HaarKapsel> huelle,
        float g, float daempfung, float steif, int durchgaenge)
    {
        Ort[0] = ort + Vector3.Transform(_ruhe[0], q);
        if (_stab) { Pendeln(q, huelle, g, daempfung, steif, durchgaenge); return; }
        for (int i = 1; i < Anzahl; i++)
        {
            var p = Ort[i];
            var v = (p - _alt[i]) * (1 - daempfung);
            _alt[i] = p;
            // Die hintere Flechte fällt ab dem Ansatz frei. Das Paar liegt zunächst
            // über den Schultern. Nur das obere Stück behält die Führung nach vorn.
            float halt = _seite == 0 ? 0f : Math.Clamp((6f - i) / 4, 0, 1);
            var ziel = ort + Vector3.Transform(_ruhe[i], q);
            Ort[i] = p + v - Vector3.UnitY * (g * Schritt * Schritt) + (ziel - p) * (steif * halt);
        }
        for (int r = 0; r < durchgaenge; r++)
        {
            for (int i = Anzahl - 1; i > 0; i--)
            {
                var d = Ort[i] - Ort[i - 1];
                var korrektur = d * (1 - _laenge[i] / Math.Max(1e-7f, d.Length()));
                if (i > 1) Ort[i - 1] += korrektur * .5f;
                Ort[i] -= korrektur * (i == 1 ? 1f : .5f);
            }
            for (int i = 1; i < Anzahl; i++)
            {
                // In der letzten Runde von der festen Wurzel nach außen auf Länge bringen.
                if (r == durchgaenge - 1)
                {
                    var d = Ort[i] - Ort[i - 1];
                    Ort[i] = Ort[i - 1] + (d.LengthSquared() < 1e-12f ? -Vector3.UnitY : Vector3.Normalize(d)) * _laenge[i];
                }
                foreach (var k in huelle) Ort[i] = k.Aussen(Ort[i], _radius);
            }
        }
    }
}
