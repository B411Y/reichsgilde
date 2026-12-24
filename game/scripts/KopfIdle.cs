namespace Reichsgilde;

/// <summary>Winkel in Grad. Positive Seitenwerte liegen im Bild rechts, an der linken Gesichtshälfte.</summary>
internal readonly record struct KopfPose(float Gier = 0, float Nicken = 0, float Schraeg = 0,
    float BlickX = 0, float BlickY = 0, float Kiefer = 0, float Lippen = 0, float Braue = 0,
    float Nase = 0, float Lid = 0, float Laecheln = 0, float Wange = 0, float Pressen = 0, float Enge = 0,
    float Stirn = 0, float BrauenHoch = 0, float BrauenTief = 0, float Weite = 0,
    float MundX = 0, float MundwinkelTief = 0, float Freude = 0, float EngeSeite = 0)
{
    public float EngeLinks => Enge + Math.Max(0, EngeSeite);
    public float EngeRechts => Enge + Math.Max(0, -EngeSeite);
    public float LaechelnLinks => Freude + Math.Max(Laecheln, -.5f * Laecheln);
    public float LaechelnRechts => Freude + Math.Max(-Laecheln, .5f * Laecheln);
    public float WangeLinks => Laecheln < 0 ? .5f * Wange : Wange;
    public float WangeRechts => Laecheln > 0 ? .5f * Wange : Wange;
}

/// <summary>Lokale Vorschauzeit. 0 hält still, 7 spiegelt das Beobachten, 11 zeigt eine Pause.</summary>
internal sealed class KopfIdle
{
    private readonly Random _zufall;
    private readonly int _probe;
    // 7 bleibt die gespiegelte Prüffassung von 1.
    private static readonly int[] Folgen = [1, 2, 3, 4, 5, 6, 8, 9, 10];
    private int _art, _index;
    private double _pause, _atemPhase;
    private readonly double _atemHz;
    private float _vorigerAtem;
    private float AtemFaktor => _art is 6 or 9 ? .3f : 1f;
    internal double Fenster => _art switch
    {
        3 => 3.6,
        8 => 3.8,
        9 => 3.0,
        10 => 4.1,
        11 => 6.4,
        _ => 5.6
    };

    private readonly (double Dauer, float Staerke)[] _silben = new (double, float)[6];
    // In höchstens 8 s passen vier Ziele und die abschließende Rückkehr zur Mitte.
    private readonly (double Zeit, float X, float Y, double Rueckweg)[] _blicke = new (double, float, float, double)[4];
    private int _anzahlBlicke;
    /// <summary>Atem von −1 bis 1, derselbe wie im Nicken. Hebt an der ganzen Figur die Brust.</summary>
    internal float Atem => (float)Math.Sin(_atemPhase);
    internal int AktuelleFolge => _zeit < 0 || _probe == 11 ? 0 : _art;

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
        8 => (3.15, 3.15),
        9 => (2.31, 2.31),
        10 => (1.85, 1.85),
        11 => (1.05, 4.93),
        _ => (0, 0)
    };

    public KopfIdle(int probe = -1, Random? zufall = null)
    {
        _zufall = zufall ?? new Random();
        _probe = probe is >= 0 and <= 11 ? probe : -1;
        Wechsel();
        _atemHz = _probe < 0 ? .22 + .06 * _zufall.NextDouble() : .25;
        // Nur die Startphase festlegen. Die Prüfschleife hat am Anfang und Ende denselben Atemwinkel.
        _atemPhase = _probe < 0 ? Math.Tau * _zufall.NextDouble() : Math.PI * (.5 - _atemHz * Fenster);
    }

    private void Wechsel()
    {
        if (_probe >= 0)
        {
            _art = _probe == 7 ? 1 : _probe;
            _seite = _probe == 7 ? -1 : 1;
            _tempo = _staerke = 1;
            if (_probe == 11) PausePlanen(Fenster);
            if (_art == 3 && _silben[0].Dauer == 0) SilbenPlanen();
            return;
        }

        // Gleichverteilte Wahl ohne direkte Wiederholung. Auch die erste Geste beginnt in Ruhe.
        var start = _art == 0;
        var seitLetztem = start ? 0 : (Fenster - Lidschlaege.Letzt) / _tempo;
        _vorigerAtem = AtemFaktor;
        var pause = start ? 1.2 : 3.5 + 4.5 * _zufall.NextDouble();
        _zeit -= pause;
        _index = start ? _zufall.Next(Folgen.Length) : (_index + _zufall.Next(1, Folgen.Length)) % Folgen.Length;
        _art = Folgen[_index];
        PausePlanen(pause);
        _seite = _zufall.Next(2) == 0 ? -1 : 1;
        _staerke = .80f + .2f * _zufall.NextSingle();
        _tempo = .88 + .16 * _zufall.NextDouble();
        if (_art == 3) SilbenPlanen();
        // Freie Lidschläge relativ zum Gestenbeginn planen. Auch bei der kurzen
        // Startpause öffnen sich die Augen vor dem ersten Blicksprung.
        var bisEinsatz = pause + Lidschlaege.Erst / _tempo;
        var spaetestens = Math.Min(Math.Min(pause - .25, 2.5), MaxAbstand - seitLetztem);
        _frei = start && bisEinsatz <= 2.5
            ? double.PositiveInfinity
            : .8 + (spaetestens - .8) * _zufall.NextDouble() - pause;
    }

    private void PausePlanen(double dauer)
    {
        _pause = dauer;
        if (_probe == 11)
        {
            _blicke[0] = (1.8, .088f, .024f, .6);
            _blicke[1] = (4.25, -.070f, .048f, 0);
            _anzahlBlicke = 2;
            return;
        }

        // Vorab planen, damit die Bildrate die Reihenfolge der Zufallszahlen nicht ändert.
        _anzahlBlicke = 0;
        var winkel = Math.Tau * _zufall.NextDouble();
        var zeit = 0d;
        while (dauer - .18 - zeit >= 3)
        {
            // Bis zur nächsten Fixation oder zum Ende mindestens 1,5 s reservieren.
            var maximum = Math.Min(4, dauer - .18 - zeit - 1.5);
            zeit += 1.5 + (maximum - 1.5) * _zufall.NextDouble();
            var radius = .06 + .04 * _zufall.NextDouble();
            var rueckweg = _zufall.Next(4) == 0 ? .4 + .4 * _zufall.NextDouble() : 0;
            _blicke[_anzahlBlicke++] = (zeit, (float)(radius * Math.Cos(winkel)), (float)(radius * Math.Sin(winkel)), rueckweg);
            winkel += Math.PI * (.4 + 1.2 * _zufall.NextDouble());
        }
    }

    private KopfPose Pause(double zeit, float lid, float atem)
    {
        // Zwischen den 80-ms-Sprüngen bleibt das Ziel fest. Kein seitliches Kopfschwingen.
        float x = 0, y = 0;
        for (var i = 0; i < _anzahlBlicke && _blicke[i].Zeit <= zeit; i++)
        {
            var ziel = _blicke[i];
            var u = Weich((zeit - ziel.Zeit) / .08);
            x += (ziel.X - x) * u;
            y += (ziel.Y - y) * u;
            if (ziel.Rueckweg > 0)
            {
                var halten = 1 - Weich((zeit - ziel.Zeit - .55) / ziel.Rueckweg);
                x *= halten;
                y *= halten;
            }
        }
        var rest = _pause - zeit;
        var offen = (1 - lid) * Weich((rest - .10) / .08);
        return new KopfPose(Nicken: atem, Lid: lid, BlickX: x * offen, BlickY: y * offen);
    }

    public KopfPose Schritt(double delta)
    {
        if (_probe == 0) return default;
        var dt = Math.Clamp(delta, 0, .1);
        _atemPhase += Math.Tau * _atemHz * dt;
        var atem = .4f * (float)Math.Sin(_atemPhase);
        _zeit += dt;
        var dauer = Fenster / _tempo;
        if (_zeit >= dauer)
        {
            _zeit -= dauer;
            Wechsel();
        }
        var (erst, letzt) = Lidschlaege;
        var t = _zeit * _tempo;
        var lid = _art == 10 ? Blinzeln((t - erst) / 1.85) : Math.Max(Blinzeln(t - erst), Blinzeln(t - letzt));
        if (_probe == 11) return Pause(t, lid, atem);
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
                    if (_frei <= -2.75) abstand = Math.Min(abstand, -_frei - .25);
                    _frei += abstand;
                }
            }
            lid = Math.Max(lid, Blinzeln(_zeit - _frei));
            if (_zeit < 0)
            {
                // In der Pause weich zwischen 30 und 100 Prozent wechseln. Der Atem setzt nie aus.
                var zeit = _pause + _zeit;
                var faktor = 1 - (1 - _vorigerAtem) * (1 - Weich(zeit / .3))
                    - (1 - AtemFaktor) * (1 - Weich(-_zeit / .3));
                return Pause(zeit, lid, atem * faktor);
            }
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
                Braue: s * .54f * Puls(1.39, 2.19, 2.98, 4.04),
                Enge: _staerke * .26f * Puls(.87, 1.28, 1.64, 2.33),
                Laecheln: s * .23f * Puls(1.93, 2.71, 3.13, 4.33),
                Wange: _staerke * .14f * Puls(2.07, 2.79, 3.23, 4.41)),
            // Ein Sprung in die Ecke, zwei Lidschläge, ein Sprung zur Gegenseite.
            2 => new KopfPose(
                BlickX: s * (.52f * Puls(.38, .53, 2.80, 2.99) - .44f * Puls(2.80, 2.99, 4.49, 4.64)),
                BlickY: _staerke * .24f * Puls(.38, .53, 2.80, 2.99),
                Braue: s * .34f * Puls(.61, 1.16, 1.67, 2.42),
                BrauenTief: _staerke * .26f * Puls(3.06, 3.46, 3.94, 4.90),
                Enge: _staerke * .16f * Puls(3.21, 3.67, 4.02, 4.66)),
            // Zwei kurze Schübe mit abwechselnd gerundeten und schließenden Lippen.
            3 => Murmeln(t) with
            {
                BrauenTief = _staerke * .32f * Puls(.43, .96, 1.46, 2.08),
                Braue = s * .28f * Puls(1.89, 2.34, 2.55, 3.30),
                Wange = _staerke * .13f * Puls(1.74, 2.12, 2.38, 2.92),
                BlickY = -_staerke * .13f * Puls(.43, .56, 2.61, 2.76)
            },
            // Kleiner Bogen über die Mitte, mit schweren Lidern am Ende.
            4 => new KopfPose(
                BlickX: s * (.32f * Puls(.60, 1.18, 1.22, 2.28) - .26f * Puls(1.50, 2.60, 2.74, 3.60)),
                BlickY: _staerke * .80f * Puls(.94, 1.80, 2.19, 3.18),
                Lippen: _staerke * .06f * Puls(3.28, 3.66, 3.93, 4.70),
                MundwinkelTief: _staerke * .26f * Puls(2.17, 2.98, 3.63, 4.83),
                Stirn: _staerke * .24f * Puls(.83, 1.48, 1.97, 2.95),
                Lid: _staerke * .30f * Puls(2.89, 3.43, 3.96, 4.74),
                Enge: _staerke * .24f * Puls(2.84, 3.57, 3.89, 4.64)),
            // Die Wangen folgen den Mundwinkeln leicht verzögert.
            5 => new KopfPose(Laecheln: s * .80f * Puls(.61, 1.88, 2.65, 4.36),
                Wange: _staerke * .30f * Puls(.94, 2.04, 2.62, 4.12),
                Braue: s * .29f * Puls(.32, .91, 1.23, 2.19),
                Enge: _staerke * .10f * Puls(1.17, 1.98, 2.53, 3.84),
                EngeSeite: s * .15f * Puls(1.17, 1.98, 2.53, 3.84)),
            // Anheben, einen Moment halten und langsamer ausatmen.
            6 => new KopfPose(Nicken: -_staerke * 5.8f * Puls(.48, 2.53, 2.90, 5.40),
                Nase: _staerke * .045f * Puls(.35, 2.04, 2.48, 4.20),
                Kiefer: _staerke * .055f * Puls(2.42, 3.32, 3.63, 5.06),
                Lippen: _staerke * .105f * Puls(2.32, 3.16, 3.52, 5.14),
                Stirn: _staerke * .28f * Puls(.71, 1.91, 2.39, 3.42),
                Lid: _staerke * .19f * Puls(1.63, 2.44, 2.92, 3.89),
                Freude: _staerke * .13f * Puls(3.71, 4.32, 4.50, 5.32)),
            // Nachdenken: Der Blick sucht, die Brauen ziehen sich zusammen, der Mund folgt.
            8 => new KopfPose(
                BlickX: s * .34f * Puls(.42, .56, 3.16, 3.30),
                BlickY: _staerke * .38f * Puls(.42, .56, 3.16, 3.30),
                BrauenTief: _staerke * .48f * Puls(.65, 1.19, 2.29, 3.38),
                Schraeg: -s * 2.5f * Puls(1, 1.8, 2.24, 3.4),
                MundX: -s * .55f * Puls(1.02, 1.62, 2.23, 3.50),
                Pressen: _staerke * .17f * Puls(1.26, 1.83, 2.14, 3.05)),
            // Kurzes Erstaunen. Die Augen öffnen sich vor dem Einatmen.
            9 => new KopfPose(
                BlickX: s * .20f * Puls(.12, .27, 1.50, 1.65),
                Weite: _staerke * .47f * Puls(.37, .61, .98, 1.71),
                Stirn: _staerke * .62f * Puls(.42, .73, 1.16, 2.13),
                BrauenHoch: _staerke * .48f * Puls(.46, .78, 1.07, 1.98),
                Nicken: -_staerke * 1.65f * Puls(.56, 1.14, 1.37, 2.70),
                Kiefer: _staerke * .09f * Puls(.63, 1.03, 1.32, 2.20),
                Lippen: _staerke * .15f * Puls(.71, 1.12, 1.42, 2.43)),
            // Zufriedenheit: geschlossenes, beidseitiges Lächeln mit langsamem Lidschluss.
            10 => new KopfPose(
                Freude: _staerke * .55f * Puls(.39, 1.39, 2.47, 3.80),
                Nicken: _staerke * Puls(1.0, 1.8, 1.90, 2.80),
                Wange: _staerke * .25f * Puls(.71, 1.58, 2.32, 3.69),
                Enge: _staerke * .19f * Puls(.87, 1.53, 2.62, 3.38),
                Pressen: _staerke * .12f * Puls(.30, .97, 1.97, 3.17)),
            _ => default
        };
        // Lidschluss und Blickformen verschieben teils dieselben Punkte.
        lid += pose.Lid * (1 - lid);
        var offen = 1 - lid;
        return pose with
        {
            Nicken = pose.Nicken + atem * AtemFaktor,
            Lid = lid, BlickX = pose.BlickX * offen, BlickY = pose.BlickY * offen,
            Enge = pose.Enge * offen, EngeSeite = pose.EngeSeite * offen
        };
    }

    private void SilbenPlanen()
    {
        // Beim Prüfen dieselben Akzente bei jeder Wiederholung und Bildrate.
        var zufall = _probe == 3 ? new Random(37) : _zufall;
        for (var i = 0; i < _silben.Length; i++)
            _silben[i] = (.17 + .10 * zufall.NextDouble(), .75f + .25f * zufall.NextSingle());
    }

    private KopfPose Murmeln(double t)
    {
        // Silbenlängen in Echtzeit. Der Kiefer bleibt auch zwischen den beiden Schüben leicht offen.
        var zeit = (t - 1) / _tempo;
        const float basis = .015f;
        if (zeit < 0) return new KopfPose(Kiefer: basis * Weich((zeit + .10) / .10));
        for (var i = 0; i < _silben.Length; i++)
        {
            if (i == 3)
            {
                zeit -= .12;
                if (zeit < 0) return new KopfPose(Kiefer: basis);
            }
            var (dauer, staerke) = _silben[i];
            if (zeit < dauer)
            {
                var phase = zeit / dauer;
                var puls = staerke * Weich(phase / .45) * Weich((1 - phase) / .55);
                var rund = i % 2 == 0;
                return new KopfPose(Kiefer: basis + puls * (rund ? .05f : .024f),
                    Lippen: rund ? .22f * puls : 0, Pressen: rund ? 0 : .20f * puls);
            }
            zeit -= dauer;
        }
        return new KopfPose(Kiefer: basis * Weich(1 - zeit / .10));
    }

    private static float Blinzeln(double t) => Weich(t / .105) * Weich((Blinkdauer - t) / .16);

    private static float Weich(double t)
    {
        var x = Math.Clamp(t, 0, 1);
        return (float)(x * x * (3 - 2 * x));
    }
}
