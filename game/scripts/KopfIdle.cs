namespace Reichsgilde;

/// <summary>Winkel in Grad. Positive Seitenwerte liegen im Bild rechts, an der linken Gesichtshälfte.</summary>
internal readonly record struct KopfPose(float Gier = 0, float Nicken = 0, float Schraeg = 0,
    float BlickX = 0, float BlickY = 0, float Kiefer = 0, float Lippen = 0, float Braue = 0,
    float Nase = 0, float Lid = 0, float Laecheln = 0, float Wange = 0, float Pressen = 0, float Enge = 0);

/// <summary>Lokale Vorschauzeit. 0 hält still, 1 bis 6 wiederholen je eine Folge, 7 spiegelt das Beobachten.</summary>
internal sealed class KopfIdle
{
    private readonly Random _zufall;
    private readonly int _probe;
    private int _art;
    private float _seite, _staerke;
    private double _zeit, _tempo, _blinkIn;

    public KopfIdle(int probe = -1, Random? zufall = null)
    {
        _zufall = zufall ?? new Random();
        _probe = probe is >= 0 and <= 7 ? probe : -1;
        Wechsel();
    }

    private void Wechsel()
    {
        if (_probe >= 0)
        {
            _art = _probe == 7 ? 1 : _probe;
            _seite = _probe == 7 ? -1 : 1;
            _tempo = _staerke = 1;
            return;
        }

        // Gleichverteilte Wahl ohne direkte Wiederholung. Auch die erste Geste beginnt in Ruhe.
        _zeit -= _art == 0 ? 1.2 : 3.5 + 4.5 * _zufall.NextDouble();
        _art = _art == 0 ? _zufall.Next(1, 7) : 1 + (_art - 1 + _zufall.Next(1, 6)) % 6;
        _seite = _zufall.Next(2) == 0 ? -1 : 1;
        _staerke = .80f + .2f * _zufall.NextSingle();
        _tempo = .88 + .16 * _zufall.NextDouble();
        _blinkIn = 1.5 + 2.4 * _zufall.NextDouble();
    }

    public KopfPose Schritt(double delta)
    {
        if (_probe == 0) return default;
        var dt = Math.Clamp(delta, 0, .1);
        _zeit += dt;
        var dauer = _probe >= 0 ? 6.4 : 5.6 / _tempo;
        if (_zeit >= dauer)
        {
            _zeit -= dauer;
            Wechsel();
        }
        // In langen Pausen bleibt der Blick ruhig. Freies Blinzeln endet vor dem nächsten Einsatz.
        if (_zeit < 0)
        {
            _blinkIn -= dt;
            if (_blinkIn < -.32) _blinkIn += 3.3 + 2 * _zufall.NextDouble();
            return new KopfPose(Lid: _zeit + _blinkIn < -.5 ? Blinzeln(-_blinkIn) : 0);
        }

        var t = _zeit * _tempo;
        var s = _seite * _staerke;
        float Puls(double start, double oben, double ende, double ruhe) =>
            Weich((t - start) / (oben - start)) * Weich((ruhe - t) / (ruhe - ende));

        var pose = _art switch
        {
            // Der Blick führt. Erst beim Verweilen hebt sich die Braue auf derselben Seite.
            1 => new KopfPose(
                BlickX: s * (.48f * Puls(.30, .71, 3.40, 4.28) - .19f * Puls(.74, 1.94, 3.32, 4.23)),
                Gier: s * 12 * Puls(.54, 2.06, 3.54, 5.34),
                Schraeg: -s * 5 * Puls(1.04, 2.45, 3.32, 4.98),
                Braue: s * .54f * Puls(1.39, 2.19, 2.98, 4.04), Lid: Blinzeln(t - 3.93)),
            // Erst die obere Ecke prüfen, zweimal blinzeln und mit den Augen zur Gegenseite wandern.
            2 => new KopfPose(
                BlickX: s * (.52f * Puls(.38, .98, 2.80, 3.66) - .44f * Puls(2.80, 3.66, 4.49, 5.26)),
                BlickY: _staerke * .24f * Puls(.53, 1.16, 2.75, 3.55),
                Lid: Blinzeln(t - 1.73) + Blinzeln(t - 2.33)),
            // Ein leises Silbenpaar mit kurzem Lippenschluss.
            3 => new KopfPose(
                Lippen: _staerke * (.22f * Puls(.65, 1.27, 1.45, 2.13) + .13f * Puls(2.26, 2.80, 2.97, 3.57)),
                Kiefer: _staerke * (.068f * Puls(.86, 1.43, 1.52, 2.02) + .046f * Puls(2.34, 2.78, 2.99, 3.45)),
                Pressen: _staerke * .20f * Puls(3.55, 4.04, 4.29, 4.94), Lid: Blinzeln(t - .34)),
            // Kleiner Bogen über die Mitte, mit schweren Lidern am Ende.
            4 => new KopfPose(
                BlickX: s * (.32f * Puls(.60, 1.18, 1.22, 2.28) - .26f * Puls(1.50, 2.60, 2.74, 3.60)),
                BlickY: _staerke * .69f * Puls(.94, 1.80, 2.19, 3.18),
                Enge: .22f * Puls(2.84, 3.57, 3.89, 4.64), Lid: Blinzeln(t - 3.30)),
            // Die Wangen folgen den Mundwinkeln leicht verzögert.
            5 => new KopfPose(Laecheln: s * .58f * Puls(.61, 1.88, 2.65, 4.36),
                Wange: _staerke * .27f * Puls(.94, 2.04, 2.62, 4.12), Lid: Blinzeln(t - 4.53)),
            // Anheben, einen Moment halten und langsamer ausatmen.
            6 => new KopfPose(Nicken: -_staerke * 5.8f * Puls(.48, 2.53, 2.90, 5.40),
                Nase: _staerke * .145f * Puls(.35, 2.04, 2.48, 4.20),
                Kiefer: _staerke * .055f * Puls(2.42, 3.32, 3.63, 5.06),
                Lippen: _staerke * .105f * Puls(2.32, 3.16, 3.52, 5.14), Lid: Blinzeln(t - 2.44)),
            _ => default
        };
        // Lidschluss und Blickformen verschieben teils dieselben Punkte.
        var offen = 1 - pose.Lid;
        return pose with { BlickX = pose.BlickX * offen, BlickY = pose.BlickY * offen, Enge = pose.Enge * offen };
    }

    private static float Blinzeln(double t) => Weich(t / .105) * Weich((.315 - t) / .16);

    private static float Weich(double t)
    {
        var x = Math.Clamp(t, 0, 1);
        return (float)(x * x * (3 - 2 * x));
    }
}
