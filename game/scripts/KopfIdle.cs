namespace Reichsgilde;

/// <summary>Kleine Bewegungen der Vorschau. Winkel in Grad, Blick zur linken Körperseite positiv (im Bild rechts).</summary>
internal readonly record struct KopfPose(float Gier = 0, float Nicken = 0, float Schraeg = 0,
    float BlickX = 0, float BlickY = 0, float Kiefer = 0, float Lippen = 0, float Braue = 0, float Nase = 0, float Lid = 0);

/// <summary>Eigene Uhr und eigener Zufall je Vorschau. Prüfung 0 = Ruhe, 1 bis 4 = feste Schleife.</summary>
internal sealed class KopfIdle
{
    private readonly Random _zufall;
    private readonly int _probe;
    private int _art;
    private double _zeit, _dauer, _blinzeln;

    public KopfIdle(int probe = -1, Random? zufall = null)
    {
        _zufall = zufall ?? new Random();
        _probe = probe is >= 0 and <= 4 ? probe : -1;
        Wechsel();
        _blinzeln = 1.6 + _zufall.NextDouble() * 2;
    }

    private void Wechsel()
    {
        if (_probe >= 0)
        {
            _art = _probe;
            _dauer = 3.2;
            return;
        }
        // Beim ersten Mal alle vier, danach gleichverteilt eine der drei anderen.
        _art = _art == 0 ? _zufall.Next(1, 5) : 1 + (_art - 1 + _zufall.Next(1, 4)) % 4;
        _dauer = 3.4 + _zufall.NextDouble() * 2.4;
    }

    public KopfPose Schritt(double delta)
    {
        if (_probe == 0) return default;
        // Nach Ladepausen keinen ganzen Lidschlag überspringen.
        var dt = Math.Clamp(delta, 0, 0.1);
        _zeit += dt;
        if (_zeit >= _dauer)
        {
            _zeit -= _dauer;
            Wechsel();
        }
        _blinzeln -= dt;
        if (_blinzeln < -0.25) _blinzeln += 2.7 + _zufall.NextDouble() * 3.2;
        var lid = Puls(_probe < 0 ? -_blinzeln : _zeit - 2.52, 0, 0.085, 0.12, 0.25);
        var t = _zeit;
        var pose = _art switch
        {
            1 => new KopfPose(Gier: 4.2f * Puls(t, .26, .86, 1.04, 1.78) - 3.2f * Puls(t, 1.26, 1.93, 2.12, 2.94),
                BlickX: .26f * Puls(t, .10, .31, 1.02, 1.39) - .22f * Puls(t, 1.20, 1.52, 2.07, 2.47)),
            2 => new KopfPose(Nicken: -2.7f * Puls(t, .25, .80, 1, 1.70) + 2.1f * Puls(t, 1.32, 1.88, 2.05, 2.84),
                BlickY: .23f * Puls(t, .11, .33, .90, 1.31) - .19f * Puls(t, 1.23, 1.56, 2, 2.41)),
            3 => new KopfPose(Kiefer: .085f * Puls(t, .48, 1.04, 1.23, 1.94),
                Lippen: .14f * Puls(t, .35, .89, 1.32, 2.19)),
            4 => new KopfPose(Schraeg: -3.4f * Puls(t, .24, 1.08, 1.53, 2.70),
                Braue: .32f * Puls(t, .51, .92, 1.40, 2.08), Nase: .12f * Puls(t, .70, 1.04, 1.16, 1.78)),
            _ => default
        };
        return pose with { Lid = lid, BlickX = pose.BlickX * (1 - lid), BlickY = pose.BlickY * (1 - lid) };
    }

    // An beiden Enden waagerechte Tangenten, auch bei der Rückkehr zur Ruhe.
    private static float Puls(double t, double start, double oben, double ende, double ruhe)
    {
        var x = Math.Clamp(Math.Min((t - start) / (oben - start), (ruhe - t) / (ruhe - ende)), 0, 1);
        return (float)(x * x * (3 - 2 * x));
    }
}
