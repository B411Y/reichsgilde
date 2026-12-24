namespace Reichsgilde;

/// <summary>Was an der Stelle unter der Maus zu tun ist (<see cref="ZeigerRegel"/>).</summary>
public enum ZeigerZiel
{
    /// <summary>Nichts anzuklicken, nichts nachzulesen.</summary>
    Nichts,
    /// <summary>Ein Klick tut etwas: Zeigefinger; mit Tooltip dazu das „?“.</summary>
    Klickbar,
    /// <summary>Anklickbar, aber gerade gesperrt: mit Tooltip Zeigefinger mit „?“; ein Klick wackelt „Nein“.</summary>
    Gesperrt,
    /// <summary>Nur zum Nachlesen (Tooltip): Zeigefinger mit „?“.</summary>
    NurLesen,
}

/// <summary>
/// Die eine Stelle, an der die Regel des Mauszeigers steht (ohne Godot, Tests: <c>ZeigerRegelTests.cs</c>): Der Zeigefinger ist draußen, wo es etwas
/// anzuklicken oder nachzulesen gibt; das Fragezeichen hängt allein am Tooltip („hier ist etwas hinterlegt“). Die lose Hand bleibt für den Rest. Woher die Merkmale kommen, sagt <c>Mauszeiger.Ziel.cs</c>.
/// </summary>
public static class ZeigerRegel
{
    public static ZeigerZiel Ziel(bool klickbar, bool gesperrt, bool tooltip) =>
        gesperrt ? ZeigerZiel.Gesperrt : klickbar ? ZeigerZiel.Klickbar : tooltip ? ZeigerZiel.NurLesen : ZeigerZiel.Nichts;

    /// <summary>Ein Knopf: <paramref name="nurLesen"/> = abgeschaltet, weil es dort nichts zu tun gibt (gekauftes Talent, Auskunftszeile) – weder bedienbar noch gesperrt.</summary>
    public static (bool Klickbar, bool Gesperrt) Knopf(bool abgeschaltet, bool nurLesen) => nurLesen ? (false, false) : (!abgeschaltet, abgeschaltet);

    /// <summary>Nimmt ein Klick dort den Tooltip weg? Nicht bei Gesperrtem und nur Nachlesbarem: dort will man gerade lesen (Tooltip und „?“ bleiben).</summary>
    public static bool KlickNimmtTooltip(ZeigerZiel ziel) => ziel is ZeigerZiel.Klickbar or ZeigerZiel.Nichts;

    /// <summary>Ist der Zeigefinger draußen? Auf Anklickbarem immer, sonst, wenn es dort einen Tooltip gibt.</summary>
    public static bool Finger(ZeigerZiel ziel, bool tooltip) => ziel == ZeigerZiel.Klickbar || tooltip && ziel != ZeigerZiel.Nichts;

    /// <summary>Gehört an diese Stelle ein „?“? Überall, wo wirklich ein Tooltip kommt, ob anklickbar oder nicht.</summary>
    public static bool Fragezeichen(ZeigerZiel ziel, bool tooltipKommt) => tooltipKommt && ziel != ZeigerZiel.Nichts;

    /// <summary>Auf einem Knopf ohne Tooltip (auch einem gesperrten) wird kein „?“ nachgehalten.</summary>
    public static bool FrageSofortAus(ZeigerZiel ziel, bool tooltip) => !tooltip && ziel is ZeigerZiel.Klickbar or ZeigerZiel.Gesperrt;

    /// <summary>Sagt der Hinweis eines Listeneintrags nur, was auf dem Eintrag steht? Dann entfällt er.</summary>
    public static bool Wiederholt(string hinweis, string eintrag) =>
        string.Equals(hinweis.Trim().TrimEnd('.'), eintrag.Trim().TrimEnd('.'), StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Hat die Quelle unter der Maus noch ihren Hinweis? Festheften unterdrückt nur den nächsten losen Tooltip, der offene (auch festgeheftete) zählt weiter;
    /// erst ein Klick oder das Schließen nimmt ihn.
    /// </summary>
    public static bool HinweisDa(bool unterdrueckt, bool offen) => offen || !unterdrueckt;

    /// <summary>Darf das „?“ gerade erscheinen? Beim Ziehen, Winken, an der Tür (Klinke, Schwarzblende) und im Textfeld nie.</summary>
    public static bool FrageErlaubt(bool ziehen, bool winken, bool tuer, bool textfeld) => !(ziehen || winken || tuer || textfeld);
}

/// <summary>Gegen das Blinken: Das „?“ erscheint sofort und geht erst aus, wenn <see cref="Sekunden"/> lang keines gewünscht war (Tafeln, die sich neu aufbauen).</summary>
public sealed class FragezeichenNachlauf
{
    public const double Sekunden = 0.1;

    private double _rest;

    /// <summary><paramref name="sofortAus"/>: die Maus liegt auf etwas Klickbarem, es wird nichts nachgehalten.</summary>
    public bool Schritt(double dt, bool gewuenscht, bool sofortAus)
    {
        _rest = gewuenscht ? Sekunden : sofortAus ? 0 : Math.Max(0, _rest - dt);
        return _rest > 0;
    }
}

/// <summary>Klick auf Gesperrtes: der Zeigefinger wackelt zweimal kurz hin und her.</summary>
public sealed class NeinWackeln
{
    public const double Dauer = 0.3;
    public const double AusschlagGrad = 20;

    private double _zeit = Dauer;

    public bool Laeuft => _zeit < Dauer;
    public void Start() => _zeit = 0;
    public void Schritt(double dt) => _zeit = Math.Min(Dauer, _zeit + Math.Max(dt, 0));

    /// <summary>Ausschlag in Grad; Anfang und Ende 0, dazwischen zwei volle Schwünge.</summary>
    public double Winkel => Laeuft ? AusschlagGrad * Math.Sin(Math.PI * 4 * _zeit / Dauer) : 0;
}

/// <summary>Bewegungen des Zeigers, die der Code selbst rechnet.</summary>
public static class ZeigerBewegung
{
    /// <summary>Wie tief der Stoß beim Tippen geht (Anteil der Größe).</summary>
    public const double StossTiefe = 0.14;

    /// <summary>Größe der Hand beim Tippen (Anteil <paramref name="anteil"/> 0..1 des Clips): sie drückt sich um die Fingerspitze ein und kommt zurück, die Spitze bleibt auf der Maus.</summary>
    public static double TippGroesse(double anteil) => 1 - StossTiefe * Math.Sin(Math.PI * Math.Clamp(anteil, 0, 1));

    /// <summary>Gewicht 0..1 läuft in <paramref name="dauer"/> Sekunden zum Ziel (Faust an den Mauspunkt und zurück).</summary>
    public static double Gewicht(double aktuell, bool an, double dt, double dauer) =>
        an ? Math.Min(1, aktuell + dt / dauer) : Math.Max(0, aktuell - dt / dauer);
}
