using System.Numerics;

namespace Reichsgilde;

// Drei bewegliche Abschnitte des Zipfels in Weltmetern. Die vordere
// Begrenzung ist die mit Hals und Schulterkragen bewegte Ruhekontur.
// Sie enthält die halbe Stoffstärke und den Radius des jeweiligen Rings.
internal sealed class GugelFeder
{
    internal const int Anzahl = 3;
    private readonly Vector3[] _versatz = new Vector3[Anzahl];
    private readonly Vector3[] _tempo = new Vector3[Anzahl];
    private Vector3 _letzterAnsatz, _fahrt;
    private bool _bereit;
    internal Vector3 this[int i] => _versatz[i];

    internal void Reset()
    {
        Array.Clear(_versatz);
        Array.Clear(_tempo);
        _fahrt = Vector3.Zero;
        _bereit = false;
    }

    // Kontur[0] ist die Naht am Hinterkopf. Die bewegten Tangentialebenen
    // der drei weiteren Punkte stützen Nacken, Kragen und oberen Rücken.
    internal void Schritt(float zeit, ReadOnlySpan<Vector3> kontur, ReadOnlySpan<Vector3> aussen,
        float mass, bool neu)
    {
        if (neu || !_bereit || zeit > .15f ||
            Vector3.DistanceSquared(kontur[0], _letzterAnsatz) > .25f * mass * mass)
        {
            Reset();
            _bereit = true;
            _letzterAnsatz = kontur[0];
            return;
        }
        if (zeit <= 0) return;
        var fahrt = (kontur[0] - _letzterAnsatz) / zeit;
        _letzterAnsatz = kontur[0];
        var stoss = Begrenzen(_fahrt - fahrt, 1.4f * mass);
        _fahrt = fahrt;
        int n = (int)MathF.Ceiling(zeit * 120);
        float dt = zeit / n;
        for (int j = 0; j < n; j++)
        for (int i = 0; i < Anzahl; i++)
        {
            var vorher = i == 0 ? Vector3.Zero : _versatz[i-1];
            var ruhe = kontur[i+1] - kontur[i];
            var glied = ruhe + _versatz[i] - vorher;
            float laenge = Math.Max(.001f, glied.Length());
            var entlang = glied / laenge;
            var v = _tempo[i];
            if (j == 0) v += stoss * (.21f + .13f * i);
            // Dehnfeder, Biegung und Gewicht. An einem geneigten Rücken
            // nimmt die Kontaktfläche die nach innen gerichtete Last auf.
            var zug = entlang * (ruhe.Length() - laenge) * 1450f;
            v += (zug + (vorher - _versatz[i]) * 105f - 13f * v
                - Vector3.UnitY * (9.81f * mass)) * dt;
            var p = _versatz[i] + v * dt;
            var normal = aussen[i];
            float abstand = Vector3.Dot(p, normal);
            if (abstand < 0)
            {
                p -= abstand * normal;
                v -= Math.Min(0, Vector3.Dot(v, normal)) * normal;
            }
            // Unelastisches Tuch. Seitenhub nach unten zunehmend, kaum
            // Dehnung entlang der Bahn. Auch große Zeitschritte bleiben stabil.
            var achse = ruhe - normal * Vector3.Dot(ruhe, normal);
            if (achse.LengthSquared() > 1e-8f)
            {
                achse = Vector3.Normalize(achse);
                float hub = Vector3.Dot(p, achse);
                float grenze = .0015f * (i+1) * mass;
                if (Math.Abs(hub) > grenze)
                {
                    p += (Math.Clamp(hub, -grenze, grenze) - hub) * achse;
                    v -= Vector3.Dot(v, achse) * achse;
                }
            }
            _versatz[i] = Begrenzen(p, (.012f + .011f * i) * mass);
            _tempo[i] = Begrenzen(v, 1.5f * mass);
        }
    }

    private static Vector3 Begrenzen(Vector3 v, float grenze) =>
        v.LengthSquared() > grenze * grenze ? Vector3.Normalize(v) * grenze : v;
}
