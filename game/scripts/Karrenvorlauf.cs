using System.Numerics;
using Huelle = Reichsgilde.Marktflaeche.Rechteck;

namespace Reichsgilde;

/// <summary>Woran ein Stück einer Karrenfahrt zu erkennen ist: auf der Straße Weg, Richtung und Spur, beim Parken Phase und Platz.</summary>
internal readonly record struct Fahrkennung(object? Weg, bool Hin, float Spur, Parkphase? Phase = null, Marktparkplatz? Platz = null);

/// <summary>
/// Ein Stück einer Karrenfahrt von <paramref name="Von"/> bis <paramref name="Bis"/>: auf der Straße Zugpunkt und Kurs je Meter des Weges (<paramref name="Strasse"/>, heim zählen die
/// Meter abwärts), beim Parken die Bahn in den Platz oder heraus (<paramref name="Park"/>).
/// </summary>
internal sealed record Fahrstueck(Fahrkennung Kennung, float Von, float Bis, Func<float, (Vector2 Zug, Vector2 Kurs)>? Strasse, Parkbahn? Park = null)
{
    internal float Laenge => Math.Abs(Bis - Von);

    /// <summary>Die Kennung einer Ein- oder Ausfahrt.</summary>
    internal static Fahrkennung Parken(Parkphase phase, Marktparkplatz platz) => new(null, phase == Parkphase.Einfahrt, 0f, phase, platz);

    /// <summary>Die Ein- oder Ausfahrt selbst.</summary>
    internal static Fahrstueck Parken(Marktzufahrt z, Parkphase phase, Marktparkplatz platz)
    {
        var bahn = phase == Parkphase.Einfahrt ? Marktparkplaetze.Einfahrt(z, platz) : Marktparkplaetze.Ausfahrt(z, platz);
        return new(Parken(phase, platz), 0f, (float)bahn.Laenge, null, bahn);
    }
}

/// <summary>
/// Rechnet die Fahrt eines Karrens voraus (Darstellung, 25.12.2026, ohne Godot, <c>KarrenvorlaufTests</c>): wo Kasten und Zug alle <see cref="Raster"/> Meter stehen werden und wann,
/// <see cref="Weite"/> Meter weit. An Ecken und Einfahrten schwenkt der Kasten bis 1,8 m neben die Bahn; daran prüfen die Figuren ihre Entscheidung (<see cref="Karrenvorschau"/>).
/// Eine Kopie seines Gespanns fährt auf derselben Bahn und mit derselben Schleppkurve voraus, je Bild nur so weit, wie er selbst gefahren ist. Neu beginnt sie, wenn sich die Fahrt ändert
/// oder er mehr als <see cref="Abweichung"/> daneben steht. Nicht vorher bekannt sind sein Platz am Markt, solange ihm keiner zugeteilt ist, und wann ein stehender Wagen losfährt.
/// </summary>
internal sealed class Karrenvorlauf(string typ)
{
    /// <summary>So weit (Meter) reicht die Rechnung, und so weit liegen zwei Lagen auseinander.</summary>
    internal const float Weite = 26f, Raster = 0.25f;

    /// <summary>So viele Lagen sind es höchstens: Die erste liegt bis zu einem Raster hinter dem Wagen.</summary>
    internal const int Lagen = (int)(Weite / Raster) + 2;

    /// <summary>So viele Lagen (5 m) kommen je Bild höchstens dazu; nach einem Neubeginn ist die Rechnung nach sechs Bildern vollständig.</summary>
    const int JeBild = 20;

    /// <summary>Steht der Wagen im Bild weiter (Meter) neben der vorausgerechneten Lage, beginnt sie neu.</summary>
    const float Abweichung = 0.15f;

    const int Ring = 128;
    private readonly Huelle[] _kasten = new Huelle[Ring], _zug = new Huelle[Ring];
    private readonly float[] _zeit = new float[Lagen];
    private readonly Gespannlauf _voraus = Wegbogen.Gespann(typ);
    private Fahrstueck? _jetzt, _danach;
    private int _anfang;
    private float _ab; // die erste Lage: so viele Meter nach dem Beginn des jetzigen Stücks
    private bool _ausgeparkt; // in diesem Bild zurück auf der Straße: Sein letztes Tempo war noch das vom Rangieren

    /// <summary>So viele Lagen sind gerechnet.</summary>
    internal int Zahl { get; private set; }

    private float _mitteX, _mitteZ, _weite;

    /// <summary>Kommt eine seiner Lagen näher als <paramref name="rand"/> Meter an den Punkt? Grob, nach einem Kreis um alle (<see cref="Karrenbeiseite"/>).</summary>
    internal bool Reicht(float x, float z, float rand) => Zahl > 0 && (x - _mitteX) * (x - _mitteX) + (z - _mitteZ) * (z - _mitteZ) <= (_weite + rand) * (_weite + rand);

    internal ref readonly Huelle Kasten(int lage) => ref _kasten[(_anfang + lage) % Ring];
    internal ref readonly Huelle Zug(int lage) => ref _zug[(_anfang + lage) % Ring];

    /// <summary>In so vielen Sekunden ist er dort, von dem Bild aus, das die Figuren gerade zeichnen.</summary>
    internal float Zeit(int lage) => _zeit[lage];

    /// <summary>
    /// Gilt die Rechnung für diese Fahrt (das jetzige Stück und das danach)? Ist er im vorhergesagten nächsten Stück angekommen, geht sie dort weiter. Falsch: Sie braucht die Stücke
    /// neu (<see cref="Beginnen"/>).
    /// </summary>
    internal bool Gilt(in Fahrkennung jetzt, in Fahrkennung? danach)
    {
        if (_jetzt is not { } j) return false;
        if (j.Kennung == jetzt && _danach?.Kennung == danach) return true;
        if (_danach is not { } d || d.Kennung != jetzt || danach is not null) return false;
        (_ab, _jetzt, _danach, _ausgeparkt) = (_ab - j.Laenge, d, null, d.Park is null);
        return true;
    }

    internal void Beginnen(Fahrstueck jetzt, Fahrstueck? danach) => (_jetzt, _danach, Zahl) = (jetzt, danach, 0);

    /// <summary>
    /// Ein Bild. Der Wagen ist bei <paramref name="meter"/> des jetzigen Stücks: Was hinter ihm liegt, fällt weg, vorn kommt dazu, was fehlt. <paramref name="tempo"/>: Meter je Sekunde im
    /// letzten Bild, <paramref name="reisetempo"/>: auf der Straße nach dem Ausparken; <paramref name="takt"/>: Spieltempo. Die Figuren laufen vor den Wagen, darum ist er bis zu ihrem Bild
    /// <paramref name="sekunden"/> weiter. Ohne <paramref name="imBild"/> steht er nur gestreckt auf der Straße, nicht auf seiner Schleppkurve: Dort zählt die Abweichung nicht.
    /// </summary>
    internal void Nachfuehren(Gespannlauf wagen, float meter, float tempo, float reisetempo, float takt, float sekunden, bool imBild)
    {
        var hier = Math.Abs(meter - _jetzt!.Von);
        for (; Zahl > 1 && _ab + Raster <= hier; _ab += Raster) (_anfang, Zahl) = ((_anfang + 1) % Ring, Zahl - 1);
        var (kasten, zug) = Marktparkraum.Huellen(wagen, typ);
        if (Zahl < 2 || hier < _ab - 0.01f || imBild && Daneben(kasten, (hier - _ab) / Raster) > Abweichung)
        {
            _voraus.Uebernehmen(wagen);
            (_ab, _anfang, Zahl, _kasten[0], _zug[0]) = (hier, 0, 1, kasten, zug);
        }
        var ende = _jetzt.Laenge;
        for (var n = 0; n < JeBild && Zahl < Lagen; n++, Zahl++)
        {
            var von = _ab + (Zahl - 1) * Raster;
            if (von < ende) Ziehen(_jetzt, von, Math.Min(von + Raster, ende));
            if (von + Raster > ende && _danach is { } d) Ziehen(d, Math.Max(von - ende, 0f), Math.Min(von + Raster - ende, d.Laenge));
            var platz = (_anfang + Zahl) % Ring;
            (_kasten[platz], _zug[platz]) = Marktparkraum.Huellen(_voraus, typ);
        }
        // Wann er dort ist: beim Parken nach dessen Tempo, auf der Straße gleichmäßig; am Ende der Fahrt bleibt er stehen
        var zeit = (_ab - hier) / Tempo(hier) - sekunden;
        var gleichmaessig = Raster / Tempo(hier);
        for (var i = 0; i < Zahl; i++)
        {
            _zeit[i] = zeit;
            var mitte = _ab + (i + 0.5f) * Raster;
            zeit += _jetzt.Park is null && mitte < ende ? gleichmaessig : Raster / Tempo(mitte);
        }
        _ausgeparkt = false;
        Umkreisen();

        float Tempo(float m)
        {
            var danach = _danach is not null && m >= ende;
            var f = danach ? _danach! : _jetzt;
            var v = f.Park is { } park ? (float)Parkfahrt.TempoBei(f.Kennung.Phase!.Value, Math.Max(danach ? m - ende : m, 0f), park.Laenge) * takt : danach || _ausgeparkt ? reisetempo : tempo;
            return Math.Max(v, 0.05f);
        }
    }

    // Der Kreis um alle Lagen
    void Umkreisen()
    {
        var (von, bis) = (new Vector2(float.MaxValue), new Vector2(float.MinValue));
        var halb = 0f;
        for (var i = 0; i < Zahl; i++)
            foreach (var h in (ReadOnlySpan<Huelle>)[Kasten(i), Zug(i)])
                (von, bis, halb) = (Vector2.Min(von, new(h.X, h.Z)), Vector2.Max(bis, new(h.X, h.Z)), Math.Max(halb, h.HalbU + h.HalbV));
        var mitte = (von + bis) / 2;
        (_mitteX, _mitteZ, _weite) = (mitte.X, mitte.Y, (bis - mitte).Length() + halb);
    }

    // So weit (Meter) steht sein Kasten neben der Stelle zwischen den ersten beiden Lagen
    float Daneben(in Huelle kasten, float anteil)
    {
        var (a, b) = (Kasten(0), Kasten(1));
        return Vector2.Distance(new(kasten.X, kasten.Z), Vector2.Lerp(new(a.X, a.Z), new(b.X, b.Z), anteil));
    }

    // Zieht das Vorausgespann auf diesem Stück weiter (Meter ab dessen Beginn), in denselben kleinen Schritten wie der Wagen selbst
    void Ziehen(Fahrstueck f, float von, float bis)
    {
        if (bis <= von) return;
        if (f.Park is { } park) { Marktparkraum.Ziehen(_voraus, park, f.Von + von, f.Von + bis); return; }
        var vor = f.Bis < f.Von ? -1f : 1f;
        var n = (int)MathF.Ceiling((bis - von) / (float)Gespannlauf.Schritt);
        for (var i = 0; i < n; i++)
            Karrenblende.Ziehen(_voraus, f.Strasse!, f.Von + vor * (von + (bis - von) * i / n), f.Von + vor * (von + (bis - von) * (i + 1) / n), Gespannlauf.Schnapp);
    }
}
