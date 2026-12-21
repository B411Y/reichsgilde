using Godot;

namespace Reichsgilde;

public partial class Stadtansicht
{
    private static readonly bool S5Erlaubt = Wasserarten.Startoption("s5") != "aus";
    private bool _s5VergleichAn = true;
    private float _s5Gesetzt = -1;

    private float Daemmerungsdunst() =>
        !S5Erlaubt || !_s5VergleichAn || _innen != null ||
        Fenster.AktuelleVoreinstellung is Voreinstellung.Niedrig or Voreinstellung.Mittel
            ? 0 : Dunstzeit.Anteil(_bezugStunde, NebelWetterRuhe(), MorgennebelVorgabe);

    public void S5Blick(float x, float z, float zoom, float stunde)
    {
        KameraSetzen(x, z, zoom);
        LichtUhrVorgeben(stunde);
    }

    public void S5Vergleich(bool an, float anteil) => _s5VergleichAn = an;
}
