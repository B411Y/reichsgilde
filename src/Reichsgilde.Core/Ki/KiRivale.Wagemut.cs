using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde.Core.Ki;

/// <summary>
/// Wagemut mit Augenmaß (Nutzer, 01.12.2026: „Die wagemutige KI kannst du auch gerne etwas dämpfen.“).
///
/// Vorher rechnete die wagemutige KI bei Banden nur mit Beute und Kosten. Jede Tat hinterlässt aber eine Spur; mit einem Zeugen
/// hat das Opfer sofort einen Beweis, und am Gerichtstag kostet jede bewiesene Tat das Dreifache ihres Werts (gericht.busseFaktor),
/// dazu Pranger und Amt. Wagemutig geführt verloren deshalb sieben Berufe 35–48 % gegen das Mittel (Gericht −285 statt −153 im Jahr).
///
/// Jetzt zieht sie die drohende Buße vom Vorteil ab – aber nur zur Hälfte (<see cref="WagemutGefahrGewicht"/>): Sie bleibt mutiger als
/// die Ausgewogene, die unter Spitzeln ganz stillhält. Wurde sie selbst bespitzelt oder steht sie am Pranger, zählt die Spitzelchance
/// mit; dann lohnt kaum noch eine Tat. Hetzschrift (Verleumdung) und Giftanschlag nur noch gegen das Haus direkt vor ihr und
/// nicht unter Beobachtung.
/// </summary>
public sealed partial class KiRivale
{
    /// <summary>So stark zählt die Wagemutige die drohende Buße (1 = voll; die Hälfte: sie unterschätzt die Gefahr).</summary>
    public const double WagemutGefahrGewicht = 0.5;

    /// <summary>
    /// Steht die KI unter den Augen der Stadt? Am letzten Gerichtstag bespitzelt, am Pranger, oder ein anderes Haus hat schon Beweise
    /// gegen sie (dann käme jede neue Tat in dieselbe Anklage – <see cref="Justiz.Stadtgericht.BekannteSpuren"/>, wie beim Wachdienst).
    /// </summary>
    internal bool UnterBeobachtung => _w.Justiz.IstAktiv
        && (_w.Justiz.WurdeBeobachtet(Konto) || _w.Justiz.Schande(Konto) > 0 || _w.Justiz.BekannteSpuren(Konto) > 0);

    /// <summary>
    /// Die drohende Buße einer Bandentat, wie die Wagemutige sie einrechnet: Chance auf einen Beweis (Zeuge, unter Beobachtung dazu
    /// der Spitzel) × Bußfaktor × Wert der Tat × <see cref="WagemutGefahrGewicht"/>. Für die übrigen Charaktere 0 (unverändert).
    /// </summary>
    internal double WagemutBusse(double zeugenchance, double tatwert)
    {
        var gericht = _w.Justiz;
        if (Profil.Gaunerei < 2 || !gericht.IstAktiv || tatwert <= 0) return 0;
        var entdeckt = Math.Min(1, zeugenchance + (UnterBeobachtung ? gericht.Daten.SpitzelChance : 0));
        return entdeckt * gericht.Daten.BusseFaktor * tatwert * WagemutGefahrGewicht;
    }

    /// <summary>
    /// Der Wert eines Diebstahls, wie das Gericht ihn ansetzt (<c>Unterwelt.Stehlen</c>: Ware zum vollen Wert plus Geld aus der Kasse),
    /// im Mittel über alle Versuche der Nacht – ohne Hehleranteil und ohne den Hehlerfaktor der Familie (die betreffen nur den Erlös).
    /// </summary>
    internal double ErwarteterDiebstahlswert(Betrieb b)
    {
        var u = _w.Gauner;
        var waren = u.Warenfolge(b, u.Daten.Diebstahl.HoechstensStueck, u.VersucheJeNacht);
        return u.ErwartetJeNacht(u.Erfolgschance(Gauner.Gaunerstueck.Diebstahl, b, Konto),
            k => waren[k - 1] + (_w.Bank.IstAktiv ? _w.Bank.Kassenbeute(b, k) : 0));
    }

    /// <summary>
    /// Hetzschrift und Giftanschlag treffen das führende Haus – das lohnt nur, wenn es direkt vor ihr liegt (sie ringt mit ihm um Rang
    /// und Ämter), und nicht unter Beobachtung. Vorher schrieb sie fast jedes Jahr eine Hetzschrift und griff nach dem Dolch, sobald
    /// keine Bande lohnte – das kostete ein Haus mit einem Betrieb rund 100 Gulden im Jahr und manchen Prozess.
    /// </summary>
    internal bool GegenDenErstenLohnt(Konto ziel)
    {
        var rangliste = _w.Rangliste.Where(k => k.IstAktiv).ToList();
        return rangliste.Count > 1 && rangliste[1] == Konto && rangliste[0] == ziel && !UnterBeobachtung;
    }
}
