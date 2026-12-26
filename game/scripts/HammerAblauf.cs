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

    private readonly Func<string, double> _laenge;
    private readonly Func<double> _zufall;
    private double _zeit, _still, _wartezeit;
    private bool _schlag, _wackeln;

    public HammerAblauf(Func<string, double> laenge, Func<double> zufall) => (_laenge, _zufall) = (laenge, zufall);

    /// <summary>Der laufende Hammer-Clip; null = die Hand ist leer.</summary>
    public string? Clip { get; private set; }

    public bool Aktiv => Clip is not null;

    private Action? _ton; // wartet auf den Aufschlag

    /// <summary>
    /// Der Bau ist bestätigt (ohne Hammer in der Hand ohne Wirkung). <paramref name="ton"/> erklingt beim Aufschlag
    /// (<see cref="Aufschlag"/>); kommt kein Schlag (leere Hand, Wegstecken, Clip fehlt), sofort.
    /// </summary>
    public void Schlagen(Action? ton = null)
    {
        _schlag = Aktiv;
        if (Aktiv && Clip != Wegstecken && _laenge(Schlag) > 0) _ton = ton;
        else ton?.Invoke();
    }

    /// <summary>
    /// Vor jedem <see cref="Schritt"/>: steht der Schlag-Clip bei <paramref name="zeit"/> am Aufschlag (<paramref name="aufschlag"/>, dort beginnt der Staub)?
    /// Ein neu angeforderter Schlag, dessen Clip noch nicht begonnen hat, wartet.
    /// </summary>
    public void Aufschlag(double zeit, double aufschlag)
    {
        if (Clip != Schlag || _schlag || zeit < aufschlag) return;
        var ton = _ton;
        _ton = null;
        ton?.Invoke();
    }

    /// <summary>Der Schlag ist nicht zu sehen (Zeiger weg): kein verspäteter Ton.</summary>
    public void TonVerwerfen() => _ton = null;

    /// <summary>Der Platz passt nicht, oder ein Klick auf Gesperrtes.</summary>
    public void Ablehnen() => _wackeln = Aktiv;

    /// <summary>Sofort leere Hand (Laden, Klinke, 3D-Handschuh aus).</summary>
    public void Abbrechen()
    {
        Clip = null;
        _schlag = _wackeln = false;
        _ton = null;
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

    /// <summary>Am offenen Baumenü ausgerichtet, nicht am Baumodus (der Reiter „Wege“ schaltet ihn aus); drinnen gibt es kein Baumenü.</summary>
    public static bool InDerHand(bool menueOffen, bool drinnen) => menueOffen && !drinnen;

    /// <summary>Zeigt dieser Clip den Hammer (und Staub)? Die alten Clips haben dafür keine Spur; wie groß er ist, sagt der Hammer-Clip selbst.</summary>
    public static bool ZeigtHammer(string clip) => clip.StartsWith("Hammer_", StringComparison.Ordinal);
}
