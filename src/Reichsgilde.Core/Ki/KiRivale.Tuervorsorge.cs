using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde.Core.Ki;

/// <summary>
/// Vorsorge gegen Diebe (Nutzer 25.12.2026, TP-3; Abschnitt <c>ki.tuervorsorge</c>, <see cref="KiTuervorsorgeDaten"/>): Bis dahin kaufte die KI eine
/// Verstärkte Eichentür nur, wenn im Vorjahr gestohlen wurde (<see cref="EinrichtungKaufen"/>). Jetzt würfelt jedes KI-Haus einmal im Jahr, ob es
/// vorsorgt und ab welchem Lagerwert:
///   • Chance nach der Stärke der KI-Gegner (<see cref="Partie.KiStaerke"/>): Leicht selten, Normal manchmal, Schwer meistens.
///   • Schwelle <see cref="KiTuervorsorgeDaten.AbLagerwert"/> ± <see cref="KiTuervorsorgeDaten.Streuung"/>. Es zählt die teuerste Ware, die Diebe auf
///     einmal forttragen können (<see cref="Gauner.Unterwelt.MoeglicheBeute(Betrieb)"/>) – ein Lager voll billiger Ware lockt niemanden.
///   • Gekauft wird zuletzt, nach allem, was sich bezahlt macht, und mit derselben Reserve wie jede Einrichtung; nicht in Not und nicht, solange die
///     Vorsichtige auf den Stand spart. Wächter bleiben, wie sie sind (<see cref="Unterweltschutz"/>: erst nach einem Angriff).
/// Der Wurf kommt aus einer eigenen <see cref="Zufallsquelle"/> aus dem Startwert der Partie, der Nummer des Hauses und dem Jahr (wie der Vorrat auf
/// Verdacht): Er verschiebt keinen anderen Wurf, ist nach dem Laden derselbe und steht nicht im Spielstand.
/// </summary>
public sealed partial class KiRivale
{
    private static readonly int TuerSalz = Rohstofflage.SalzAus("ki-tuervorsorge");

    /// <summary>Chance je Jahr, dass dieses Haus vorsorgt (0: nie, auch ohne Abschnitt <c>ki.tuervorsorge</c>).</summary>
    public double TuervorsorgeChance => _w.Daten.Ki?.Tuervorsorge is { } d ? Profil.Tuervorsorge ?? d.ChanceNormal : 0;

    /// <summary>Der Wurf dieses Hauses für ein Jahr: Sorgt es vor, und ab welchem Lagerwert?</summary>
    internal (bool Treffer, double AbLagerwert) Tuerwurf(KiTuervorsorgeDaten d, int jahr)
    {
        var nummer = _w.Rivalen.ToList().IndexOf(this);
        var z = new Zufallsquelle(Jahreszeitenwesen.Mischen(_w.Zufall.Startwert ^ TuerSalz ^ (nummer * 7919), jahr));
        var treffer = z.NextDouble() < TuervorsorgeChance;
        return (treffer, d.AbLagerwert * (1 + (2 * z.NextDouble() - 1) * d.Streuung));
    }

    /// <summary>Zum Jahresende: Trifft der Wurf, bekommt jede Werkstatt mit genug Wert im Lager eine Verstärkte Eichentür, die wertvollste zuerst.</summary>
    private void TuerVorsorgen()
    {
        if (_w.Daten.Ki is not { Tuervorsorge: { } d, Einrichtung: { } einrichtung } || !_w.Gauner.IstAktiv || _w.Werkstaetten.Daten is not { } werkstatt) return;
        if (InNot || (Spart && Profil.Gaunerei <= 0)) return;
        var (treffer, ab) = Tuerwurf(d, _w.Uhr.Jahr);
        if (!treffer) return;
        var reserve = einrichtung.ReserveFaktor * Profil.Reserve;
        var waehrung = _w.Daten.Allgemein.Waehrung;
        foreach (var (b, wert) in Betriebe.Select(b => (Betrieb: b, Wert: _w.Gauner.MoeglicheBeute(b).Sum(x => x.Wert)))
                     .Where(x => x.Wert >= ab).OrderByDescending(x => x.Wert).ThenBy(x => x.Betrieb.Name, StringComparer.Ordinal).ToList())
        {
            var tuer = werkstatt.EinrichtungFuer(b.Artdaten.Beruf)
                .Where(e => e.Wirkung.EinbruchFaktor < 1 && _w.Werkstaetten.EinrichtungVerboten(b, e.Kennung) is null)
                .OrderBy(e => e.Preis).ThenBy(e => e.Kennung, StringComparer.Ordinal).FirstOrDefault();
            if (tuer is null) continue; // schon da, Umbau oder ein Betrieb ohne Einrichtung (Umland)
            var preis = _w.Baupreis(Konto, tuer.Preis);
            if (Konto.Vermoegen - preis < reserve) continue;
            Befehlen(new Wirtschaft.EinrichtungKaufen(b.Name, tuer.Kennung),
                $"kauft Einrichtung für {b.Name}: {tuer.Name} ({Zahlenformat.Ganz(preis)} {waehrung}) – vorsorglich, " +
                $"Diebe könnten auf einmal Ware für ≈ {Zahlenformat.Ganz(wert)} {waehrung} forttragen.");
        }
    }
}
