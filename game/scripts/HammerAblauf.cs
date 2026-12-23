namespace Reichsgilde;

/// <summary>Ein Clip, der jetzt beginnen soll: ab <paramref name="Ab"/> Sekunden, mit <paramref name="Blende"/> Sekunden Überblendung.</summary>
public readonly record struct HammerStart(string Clip, double Ab, double Blende);

/// <summary>
/// Der Bauhammer in der Hand, ohne Godot (Tests: <c>HammerAblaufTests.cs</c>): Geht das Baumenü auf, nimmt die Hand den Hammer und behält ihn, solange
/// das Menü offen ist; beim Bestätigen des Baus schlägt er (auch wenn das Menü damit zugeht), beim unpassenden Platz wackelt er, zu steckt sie ihn weg.
/// Clipnamen stehen hier, die Längen kommen aus der Datei (0 = Clip fehlt: er wird ausgelassen).
/// </summary>
public sealed class HammerAblauf
{
    public const string Nehmen = "Hammer_nehmen", Ruhe = "Hammer_Ruhe", Schlag = "Hammer_schlag", Wackeln = "Hammer_wackeln", Wegstecken = "Hammer_wegstecken";

    /// <summary>Die möglichen Zwischenbewegungen; gespielt wird, was die Datei davon hat.</summary>
    public static readonly string[] Ruhebewegungen = { "Hammer_wiegen", "Hammer_drehen", "Hammer_lufttippen" };

    /// <summary>Dauer der Blende beim Nehmen (am Ende des Clips) und Wegstecken (am Anfang).</summary>
    public const double BlendSekunden = 0.133;

    private readonly Func<string, double> _laenge;
    private readonly Func<double> _zufall;
    private double _zeit, _still, _wartezeit;
    private bool _schlag, _wackeln;

    public HammerAblauf(Func<string, double> laenge, Func<double> zufall) => (_laenge, _zufall) = (laenge, zufall);

    /// <summary>Der laufende Hammer-Clip; null = die Hand ist leer.</summary>
    public string? Clip { get; private set; }

    public bool Aktiv => Clip is not null;

    /// <summary>Der Bau ist bestätigt (ohne Hammer in der Hand ohne Wirkung).</summary>
    public void Schlagen() => _schlag = Aktiv;

    /// <summary>Der Platz passt nicht, oder ein Klick auf Gesperrtes.</summary>
    public void Ablehnen() => _wackeln = Aktiv;

    /// <summary>Sofort leere Hand (Laden, Klinke, 3D-Handschuh aus).</summary>
    public void Abbrechen()
    {
        Clip = null;
        _schlag = _wackeln = false;
    }

    /// <summary>Ein Bild weiter; liefert den Clip, der jetzt beginnen soll, sonst null. <paramref name="offen"/> = das Baumenü ist offen.</summary>
    public HammerStart? Schritt(double dt, bool offen, bool eingabe)
    {
        if (Clip is null)
            return offen && _laenge(Nehmen) > 0 && _laenge(Ruhe) > 0 ? Starten(Nehmen, 0, 0.05) : null;
        _zeit += dt;
        var zuEnde = _zeit >= _laenge(Clip) - 1e-9;
        if (Clip == Nehmen)
        {
            // wer gleich beauftragt, sieht noch Nehmen und Schlag zu Ende
            if (!offen && !_schlag) return Zurueck(Wegstecken);
            if (!zuEnde) return null;
            if (Gewuenscht(ref _schlag, Schlag)) return Starten(Schlag, 0, 0.03);
            return Gewuenscht(ref _wackeln, Wackeln) && offen ? Starten(Wackeln, 0, 0.05) : NachDemClip(offen);
        }
        if (Clip == Schlag)
        {
            _wackeln = false;
            if (Gewuenscht(ref _schlag, Schlag)) return Starten(Schlag, 0, 0.03);
            return zuEnde ? NachDemClip(offen) : null;
        }
        if (Clip == Wegstecken)
        {
            _schlag = _wackeln = false;
            if (offen) return Zurueck(Nehmen);
            if (zuEnde) Abbrechen();
            return null;
        }
        // Ruhe, Zwischenbewegung, Wackeln
        var wackeln = Gewuenscht(ref _wackeln, Wackeln);
        if (Gewuenscht(ref _schlag, Schlag)) return Starten(Schlag, 0, 0.03);
        if (!offen) return Einstecken(0, 0.05);
        if (wackeln) return Starten(Wackeln, 0, 0.05);
        if (Clip == Wackeln) return zuEnde ? Starten(Ruhe, 0, 0.05) : null;
        if (Clip != Ruhe) return eingabe || zuEnde ? Starten(Ruhe, 0, 0.05) : null;
        _still = eingabe ? 0 : _still + dt;
        if (_still < _wartezeit) return null;
        var da = Ruhebewegungen.Where(n => _laenge(n) > 0).ToArray();
        _still = 0;
        return da.Length == 0 ? null : Starten(da[Math.Min(da.Length - 1, (int)(_zufall() * da.Length))], 0, 0.05);
    }

    private bool Gewuenscht(ref bool merker, string clip)
    {
        var ja = merker && _laenge(clip) > 0;
        merker = false;
        return ja;
    }

    private HammerStart? NachDemClip(bool offen) => offen ? Starten(Ruhe, 0, 0.05) : Einstecken(0, 0.05);

    private HammerStart? Einstecken(double ab, double blende)
    {
        if (_laenge(Wegstecken) > 0) return Starten(Wegstecken, ab, blende);
        Abbrechen();
        return null;
    }

    /// <summary>Nehmen und Wegstecken sind dieselbe Bewegung vor- und rückwärts: Umkehr an derselben Stelle, ohne Sprung.</summary>
    private HammerStart? Zurueck(string clip)
    {
        var ab = Math.Max(0, _laenge(clip) - _zeit);
        return clip == Wegstecken ? Einstecken(ab, 0) : Starten(clip, ab, 0);
    }

    private HammerStart Starten(string clip, double ab, double blende)
    {
        Clip = clip;
        _zeit = ab;
        _still = 0;
        if (clip == Ruhe) _wartezeit = 8 + 8 * _zufall();
        return new HammerStart(clip, ab, blende);
    }

    /// <summary>Deckkraft des Hammers, allein aus Clip und Zeit (damit stimmt sie nach jedem Abbruch von selbst).</summary>
    public static double Deckkraft(string clip, double t, double laenge)
    {
        static double Sanft(double u) { u = Math.Clamp(u, 0, 1); return u * u * (3 - 2 * u); }
        if (!clip.StartsWith("Hammer_", StringComparison.Ordinal)) return 0;
        if (clip == Nehmen) return Sanft((t - (laenge - BlendSekunden)) / BlendSekunden);
        return clip == Wegstecken ? 1 - Sanft(t / BlendSekunden) : 1;
    }

    /// <summary>Die Umriss-Hülle kommt erst, wenn der Hammer fast deckt (sonst schiene ihre Rückwand schwarz durch).</summary>
    public static double HuellenDeckkraft(double a) => Math.Clamp((a - 0.6) / 0.4, 0, 1);
}
