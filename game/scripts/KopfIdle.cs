namespace Reichsgilde;

/// <summary>Winkel in Grad. Positive Seitenwerte liegen im Bild rechts, an der linken Gesichtshälfte.</summary>
internal readonly record struct KopfPose(float Gier = 0, float Nicken = 0, float Schraeg = 0,
    float BlickX = 0, float BlickY = 0, float Kiefer = 0, float Lippen = 0, float Braue = 0,
    float Nase = 0, float Lid = 0, float Laecheln = 0, float Wange = 0, float Pressen = 0, float Enge = 0)
{
    public float LaechelnLinks => Math.Max(Laecheln, -.5f * Laecheln);
    public float LaechelnRechts => Math.Max(-Laecheln, .5f * Laecheln);
    public float WangeLinks => Laecheln < 0 ? .5f * Wange : Wange;
    public float WangeRechts => Laecheln > 0 ? .5f * Wange : Wange;
}

/// <summary>Lokale Vorschauzeit. 0 hält still, 1 bis 6 wiederholen je eine Folge, 7 spiegelt das Beobachten.</summary>
internal sealed class KopfIdle
{
    private readonly Random _zufall;
    private readonly int _probe;
    private int _art;
    private float _seite, _staerke;
    private double _zeit, _tempo, _frei;
    private const double Blinkdauer = .315;
    private const double MaxAbstand = 5.7;

    // Zeitpunkte im Ablauf der Geste. Zwei Lidschläge haben auch beim
    // schnellsten Tempo nach dem Öffnen noch mindestens 0,3 s Abstand.
    private (double Erst, double Letzt) Lidschlaege => _art switch
    {
        1 => (.52, 3.93),
        2 => (1.73, 2.39),
        3 => (2.65, 2.65),
        4 => (3.30, 3.30),
        5 => (4.53, 4.53),
        6 => (.52, 2.44),
        _ => (0, 0)
    };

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
        var start = _art == 0;
        var seitLetztem = start ? 0 : (5.6 - Lidschlaege.Letzt) / _tempo;
        var pause = start ? 1.2 : 3.5 + 4.5 * _zufall.NextDouble();
        _zeit -= pause;
        _art = _art == 0 ? _zufall.Next(1, 7) : 1 + (_art - 1 + _zufall.Next(1, 6)) % 6;
        _seite = _zufall.Next(2) == 0 ? -1 : 1;
        _staerke = .80f + .2f * _zufall.NextSingle();
        _tempo = .88 + .16 * _zufall.NextDouble();
        // Freie Lidschläge relativ zum Gestenbeginn planen. Auch bei der kurzen
        // Startpause öffnen sich die Augen vor dem ersten Blicksprung.
        var bisEinsatz = pause + Lidschlaege.Erst / _tempo;
        var spaetestens = Math.Min(Math.Min(pause, 2.5), MaxAbstand - seitLetztem);
        _frei = start && bisEinsatz <= 2.5
            ? double.PositiveInfinity
            : .8 + (spaetestens - .8) * _zufall.NextDouble() - pause;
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
        var (erst, letzt) = Lidschlaege;
        var t = _zeit * _tempo;
        var lid = Math.Max(Blinzeln(t - erst), Blinzeln(t - letzt));
        if (_probe < 0)
        {
            // Lange Lücken bis zum nächsten festen Lidschlag überbrücken.
            // Die 0,3 s Reserve deckt auch das Abtasten bei niedriger Bildrate ab.
            if (_zeit >= _frei + Blinkdauer)
            {
                if (erst / _tempo - _frei <= MaxAbstand)
                    _frei = double.PositiveInfinity;
                else
                {
                    var abstand = 2.5 + 2 * _zufall.NextDouble();
                    // Wenn möglich noch in der Pause blinzeln, vor dem ersten Blicksprung.
                    if (_frei <= -2.5) abstand = Math.Min(abstand, -_frei);
                    _frei += abstand;
                }
            }
            lid = Math.Max(lid, Blinzeln(_zeit - _frei));
            if (_zeit < 0) return new KopfPose(Lid: lid);
        }

        var s = _seite * _staerke;
        float Puls(double start, double oben, double ende, double ruhe) =>
            Weich((t - start) / (oben - start)) * Weich((ruhe - t) / (ruhe - ende));

        var pose = _art switch
        {
            // Die Augen springen voraus und gleichen die Kopfdrehung auf beiden Wegen aus.
            1 => new KopfPose(
                BlickX: s * (.48f * Puls(.30, .45, 3.35, 3.50) - .19f * Puls(.65, 1.74, 3.35, 3.50)
                    - .10f * Puls(3.35, 3.50, 3.54, 5.34)),
                Gier: s * 14 * Puls(.54, 1.74, 3.54, 5.34),
                Schraeg: -s * 5 * Puls(1.04, 2.45, 3.32, 4.98),
                Braue: s * .54f * Puls(1.39, 2.19, 2.98, 4.04)),
            // Ein Sprung in die Ecke, zwei Lidschläge, ein Sprung zur Gegenseite.
            2 => new KopfPose(
                BlickX: s * (.52f * Puls(.38, .53, 2.80, 2.99) - .44f * Puls(2.80, 2.99, 4.49, 4.64)),
                BlickY: _staerke * .24f * Puls(.38, .53, 2.80, 2.99)),
            // Zwei kurze Schübe mit abwechselnd gerundeten und schließenden Lippen.
            3 => Murmeln(t, _staerke),
            // Kleiner Bogen über die Mitte, mit schweren Lidern am Ende.
            4 => new KopfPose(
                BlickX: s * (.32f * Puls(.60, 1.18, 1.22, 2.28) - .26f * Puls(1.50, 2.60, 2.74, 3.60)),
                BlickY: _staerke * .80f * Puls(.94, 1.80, 2.19, 3.18),
                Lippen: _staerke * .06f * Puls(3.28, 3.66, 3.93, 4.70),
                Enge: .22f * Puls(2.84, 3.57, 3.89, 4.64)),
            // Die Wangen folgen den Mundwinkeln leicht verzögert.
            5 => new KopfPose(Laecheln: s * .70f * Puls(.61, 1.88, 2.65, 4.36),
                Wange: _staerke * .30f * Puls(.94, 2.04, 2.62, 4.12)),
            // Anheben, einen Moment halten und langsamer ausatmen.
            6 => new KopfPose(Nicken: -_staerke * 5.8f * Puls(.48, 2.53, 2.90, 5.40),
                Nase: _staerke * .045f * Puls(.35, 2.04, 2.48, 4.20),
                Kiefer: _staerke * .055f * Puls(2.42, 3.32, 3.63, 5.06),
                Lippen: _staerke * .105f * Puls(2.32, 3.16, 3.52, 5.14)),
            _ => default
        };
        // Lidschluss und Blickformen verschieben teils dieselben Punkte.
        var offen = 1 - lid;
        return pose with { Lid = lid, BlickX = pose.BlickX * offen, BlickY = pose.BlickY * offen, Enge = pose.Enge * offen };
    }

    private static KopfPose Murmeln(double t, float staerke)
    {
        if (t < 1 || t >= 2.44) return default;
        var zeit = t < 1.78 ? t - 1 : t - 1.78;
        var silbe = (int)(zeit / .22);
        if (silbe >= 3) return default;
        var phase = (zeit - silbe * .22) / .22;
        var puls = staerke * Weich(phase / .45) * Weich((1 - phase) / .55);
        var rund = t < 1.78 ? silbe != 1 : silbe == 1;
        return new KopfPose(Kiefer: puls * (rund ? .065f : .035f),
            Lippen: rund ? .22f * puls : 0, Pressen: rund ? 0 : .20f * puls);
    }

    private static float Blinzeln(double t) => Weich(t / .105) * Weich((Blinkdauer - t) / .16);

    private static float Weich(double t)
    {
        var x = Math.Clamp(t, 0, 1);
        return (float)(x * x * (3 - 2 * x));
    }
}
