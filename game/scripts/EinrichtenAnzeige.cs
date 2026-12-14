using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Die Einrichtung (Werkzeugwand, PR #152; seit PR #224 als Talentbaum, siehe <see cref="TalentbaumAnsicht"/>): 3 Spalten × 3 Reihen (Gebäudestufen) mit den Stücken,
/// die eine Werkstatt dieses Berufs haben kann. Gekaufte Stücke stehen sofort im Raum; wo man nicht kaufen kann, nennt der Hinweis den Grund aus dem Kern
/// (<see cref="Werkstattwesen.EinrichtungVerboten"/>). Öffnet innen an der Werkzeugwand und außen über „Einrichtung“ der Kurzübersicht.
/// </summary>
public sealed class EinrichtenAnzeige : InnenTafel
{
    public EinrichtenAnzeige() : base(TalentbaumAnsicht.Fenster(nameof(EinrichtenAnzeige), "Einrichtung des Betriebs")) { }

    protected override string Stand(Stadtwirtschaft w, Betrieb b) =>
        TalentbaumAnsicht.Stand(w.Werkstaetten.Baum(b), b.Konto.Vermoegen);

    protected override void Aufbauen(Stadtwirtschaft w, Betrieb b) =>
        TalentbaumAnsicht.Einrichtung(Inhalt, w.Werkstaetten.Baum(b), $"{b.Name} · {b.Artdaten.Name}", b.Konto.Vermoegen,
            w.Daten.Allgemein.Waehrung, r => $"Stufe {r}", s => Befehlen(new EinrichtungKaufen(b.Name, s.Kennung)));
}
