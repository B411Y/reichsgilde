using System.Runtime.CompilerServices;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde.Core.Partie;

// ═════════════════════════════════════════════════════════════════════════════
//  Startortlos (Entscheidung des Nutzers vom 15.11.2026: „nur noch Bauzonen“)
//
//  Es gibt keine Hofstellen und Startplätze mehr (die Kartenfelder dazu sind seit dem 16.11.2026 entfernt). Jedes Haus beginnt mit einem Wohnhaus und der Werkstatt seines Berufs auf zwei
//  Grundstücken in den Bauzonen – sofort fertig, kostenlos:
//
//    • KI-Häuser landen ganz zufällig im Stadtinneren (Bauzonen der Lage Kern und Mauerring, also innerhalb der Mauern) – ohne Bedingung
//      zum Markt oder zum Abstand voneinander. Wohnhaus und Werkstatt eines Hauses werden unabhängig voneinander gelost.
//    • Der Spieler ohne Startwahl (Messungen, Tests) wird genauso gelost; mit Startwahl (NeuePartie.Startwahl) setzt er beides selbst
//      (Bauwesen.Start.cs). Gelost wird für ihn trotzdem – so stehen die KI-Häuser mit und ohne Wahl gleich, und für ihn bleibt Platz.
//    • Wie viele Häuser beginnen können, ergibt sich daraus, wie viele Paare (Wohnhaus + Werkstatt) in die Zonen im Stadtinneren passen
//      (Haeuser), höchstens Partiebesetzung.HoechstensHoefe (8 Häuser zusammen: der Spieler und 7 KI-Häuser).
//      Passen weniger, spielen weniger mit – in die Vorstadt weicht kein Haus aus.
//
//  Das Los hat eine eigene Zufallsquelle aus dem Startwert der Partie (Zugwuerfel.Mischen mit LosSchluessel): Die übrigen Würfe der Partie
//  bleiben, wie sie ohne das Los wären, und jeder Rechner einer Mehrspielerpartie lost dasselbe.
//
//  Die Stellen sind die des Bauwesens für ein Wohnhaus der Stufe 0 und eine Werkstatt. Mit Häuserzeilen (Abschnitt „zeilen“, 08.12.2026)
//  sind es die Frontstellen im Stadtinneren (Bauwesen.Startfrontorte: an der Straßenfront eingerastet wie ein Neubau der KI, die Werkstatt an
//  einer Karrenstraße; die Kulissen darunter weichen am Start kostenlos, Füllhaus-Parzellen dürfen genommen werden). Ohne Zeilen die Stellen
//  auf dem freien Raster (Bauwesen.FreieOrte: Raster, Zone, Lage, Straße vor der Tür, kein fester Bau). Zwei Stellen schließen sich aus, wenn
//  sich ihre Flächen samt Vorplatz überdecken (vor der Mauer: näher als der Abstand der Einzelhäuser). Sie hängen nur an der Karte und den
//  Bau-Daten und werden je Karte einmal gerechnet und gemerkt.
// ═════════════════════════════════════════════════════════════════════════════

/// <summary>
/// Wo ein Haus beginnt: die Fläche seines Wohnhauses und die seiner Werkstatt (Grundrisse in den Bauzonen). Mit Häuserzeilen stehen beide an
/// einer Front: <paramref name="WohnhausOrt"/> und <paramref name="WerkstattOrt"/> sind dann die eingerasteten Baubefehle (<see cref="BauBefehl.Front"/>),
/// die Grundrisse nur ihr umschließendes Rechteck (Name, Auskunft). Ohne Ort (feste Startorte der Tests, Karten ohne Zeilen) gilt der Grundriss.
/// </summary>
public sealed record Startort(Grundriss Wohnhaus, Grundriss Werkstatt, BauBefehl? WohnhausOrt = null, BauBefehl? WerkstattOrt = null);

/// <summary>Die Flächen, die ein Haus am Start belegt: sein Wohnhaus und seine Werkstatt (<see cref="Startortlos.DichteFlaechen"/>).</summary>
public readonly record struct Startflaechen(Rechteck Wohnhaus, Rechteck Werkstatt);

/// <summary>Lost die Startorte der Häuser in den Bauzonen im Stadtinneren (siehe Kopf).</summary>
public static class Startortlos
{
    /// <summary>Schlüssel der Zufallsquelle des Loses.</summary>
    public const int LosSchluessel = 0x4F7274; // „Ort“

    /// <summary>So oft wird neu gelost, wenn ein Haus keinen Platz mehr findet (die ersten haben die Zonen ungünstig zerschnitten); danach gilt die dichte Aufstellung.</summary>
    private const int Versuche = 20;

    internal static Zufallsquelle Losquelle(int zufallsstartwert, int versuch) => new(Zugwuerfel.Mischen(zufallsstartwert, LosSchluessel, versuch));

    /// <summary>Eine Stelle des Loses: ihr Grundriss, an der Front der eingerastete Befehl, die belegte Fläche und die mit Abstand (vor der Mauer).</summary>
    private sealed record Stelle(Grundriss Flaeche, BauBefehl? Ort, Rechteck Rechteck, Rechteck Weit)
    {
        /// <summary>Schließen sich die beiden Stellen aus? Auf dem Raster wie bisher über die Grundrisse.</summary>
        public bool Stoert(Stelle o) => Ort is null && o.Ort is null ? Flaeche.Ueberlappt(o.Flaeche) : Weit.Ueberlappt(o.Rechteck) || o.Weit.Ueberlappt(Rechteck);
    }

    /// <summary>Stellen für Wohnhäuser und für Werkstätten, in der festen Reihenfolge des Bauwesens.</summary>
    private sealed record Stellen(IReadOnlyList<Stelle> Wohnhaeuser, IReadOnlyList<Stelle> Werkstaetten);

    /// <summary>Was je Karte gemerkt wird: die Stellen im Stadtinneren und die dichte Aufstellung (eine Stelle nach der anderen, je die erste freie).</summary>
    /// <param name="Zeilen">Die Vorgaben der Straßenfronten, mit denen gerechnet wurde (null: ohne Zeilen, auf dem Raster).</param>
    /// <param name="DichtFlaechen">Die Flächen, die die Häuser der dichten Aufstellung belegen (gleiche Reihenfolge wie <paramref name="Dicht"/>).</param>
    private sealed record Vorrat(string Schluessel, Frontvorgaben? Zeilen, Stellen Innen, IReadOnlyList<Startort> Dicht, IReadOnlyList<Startflaechen> DichtFlaechen);

    private static readonly ConditionalWeakTable<Stadtkarte, Vorrat> Gemerkt = new();
    private static readonly object Sperre = new();

    /// <summary>Woran die Stellen außer der Karte hängen: Raster, Abstand zur Straße und die Maße von Wohnhaus (Stufe 0) und Werkstatt.</summary>
    private static string Schluessel(BauDaten d)
    {
        string M(Gebaeudemass m) => $"{Zahlenformat.Knapp(m.Breite)}x{Zahlenformat.Knapp(m.Tiefe)}:{string.Join(",", m.Lagen)}";
        return $"{Zahlenformat.Knapp(d.Raster)}|{Zahlenformat.Knapp(d.StrassenAbstand)}|{M(d.Wohnhaus[0])}|{M(d.Werkstatt)}";
    }

    /// <summary>
    /// Rechnen beide Vorgaben dieselben Fronten (beide ohne Zeilen oder dieselben Werte)? Dieselbe Karte kann mit und ohne Abschnitt „zeilen“
    /// oder mit anderen Werten gelost werden (Befund der Prüfung, 08.12.2026); dann gilt der gemerkte Vorrat nicht.
    /// </summary>
    private static bool GleicheZeilen(Frontvorgaben? a, Frontvorgaben? b) =>
        ReferenceEquals(a, b) || a is not null && b is not null
        && a.Abstand == b.Abstand && a.ZonenVorlauf == b.ZonenVorlauf && a.Tiefe == b.Tiefe && a.Schritt == b.Schritt && a.AnteilFrei == b.AnteilFrei
        && a.MindestLuecke == b.MindestLuecke && a.EinzelAbstand == b.EinzelAbstand && a.KnickKosinus == b.KnickKosinus && a.EckeKosinus == b.EckeKosinus
        && a.Breiten.SequenceEqual(b.Breiten);

    /// <summary>Null, wenn auf dieser Karte mit diesen Daten nicht gebaut wird (kein Abschnitt „bauen“, keine Wohnhäuser).</summary>
    private static Vorrat? VorratFuer(Stadtkarte karte, Wirtschaftsdaten daten)
    {
        if (!Baut(daten)) return null;
        var schluessel = Schluessel(daten.Bauen!);
        var zeilen = daten.Zeilen?.Vorgaben();
        lock (Sperre)
        {
            if (Gemerkt.TryGetValue(karte, out var bekannt) && bekannt.Schluessel == schluessel && GleicheZeilen(bekannt.Zeilen, zeilen)) return bekannt;
            // Eine leere Stadt auf dieser Karte, nur zum Rechnen der Stellen (kein Haus, kein Grundstück).
            var w = new Simulation(Partieeinstellungen.Standard, null, daten).Wirtschaft;
            if (w is null) return null;
            w.KarteSetzen(karte);
            if (!w.Bauen.IstAktiv) return null;
            var art = daten.Berufe[Startaufstellung.Berufe(daten)[0]].Werkstatt; // alle Werkstätten sind gleich groß (bauen.werkstatt)
            var (wohnhaus, werkstatt) = ((BauBefehl)new WohnhausBauen(0, 0, 0, 0), (BauBefehl)new WerkstattBauen(art, 0, 0, 0));
            List<Stelle> Rechnen(BauBefehl vorlage) => w.Bauen.ZeilenAktiv
                ? w.Bauen.Startfrontorte(vorlage).Select(o => new Stelle(w.Bauen.Grundriss(o.Ort), o.Ort, o.Flaeche, o.Weit)).ToList()
                : w.Bauen.Startstellen(vorlage).Select(g => new Stelle(g, null, Rechteck.Von(g), Rechteck.Von(g))).ToList();
            var innen = new Stellen(Rechnen(wohnhaus), Rechnen(werkstatt));
            var dicht = Aufstellen(innen, Partiebesetzung.HoechstensHoefe, null);
            var vorrat = new Vorrat(schluessel, zeilen, innen, Orte(dicht), dicht.Select(p => new Startflaechen(p.Haus.Rechteck, p.Werkstatt.Rechteck)).ToList());
            Gemerkt.AddOrUpdate(karte, vorrat);
            return vorrat;
        }
    }

    /// <summary>
    /// Stellt bis zu <paramref name="anzahl"/> Häuser auf: je Haus erst das Wohnhaus, dann die Werkstatt, jede auf einer Stelle im Stadtinneren,
    /// die noch nichts überdeckt. Mit <paramref name="los"/> jede freie Stelle gleich wahrscheinlich, ohne die erste (dichte Aufstellung). Hört
    /// auf, wenn ein Haus nicht mehr passt.
    /// </summary>
    private static List<(Stelle Haus, Stelle Werkstatt)> Aufstellen(Stellen innen, int anzahl, Zufallsquelle? los)
    {
        var (frei, freiW) = (innen.Wohnhaeuser.ToList(), innen.Werkstaetten.ToList());
        Stelle? Nehmen(List<Stelle> topf)
        {
            if (topf.Count == 0) return null;
            var g = topf[los?.Next(topf.Count) ?? 0];
            foreach (var liste in new[] { frei, freiW }) liste.RemoveAll(x => x.Stoert(g)); // vergeben: was sie überdeckt, fällt weg
            return g;
        }
        var orte = new List<(Stelle, Stelle)>(anzahl);
        while (orte.Count < anzahl)
        {
            if (Nehmen(frei) is not { } haus || Nehmen(freiW) is not { } werkstatt) break;
            orte.Add((haus, werkstatt));
        }
        return orte;
    }

    /// <summary>Die aufgestellten Stellen als Startorte (Grundrisse und, an der Front, die eingerasteten Befehle).</summary>
    private static List<Startort> Orte(List<(Stelle Haus, Stelle Werkstatt)> paare) =>
        paare.Select(p => new Startort(p.Haus.Flaeche, p.Werkstatt.Flaeche, p.Haus.Ort, p.Werkstatt.Ort)).ToList();

    /// <summary>Gibt es mit diesen Daten das Bauwesen (wie <see cref="Bauwesen.IstAktiv"/>: Abschnitt „bauen“ und Wohnhäuser) und Berufe mit Werkstatt?</summary>
    private static bool Baut(Wirtschaftsdaten daten) => daten.Bauen is { Wohnhaus.Count: > 0 } && daten.Wohnen is not null && daten.Berufe.Count > 0;

    /// <summary>Wird auf dieser Karte in den Bauzonen begonnen (eine Karte, dazu Abschnitt „bauen“ und Wohnhäuser in den Daten)? Rechnet nichts.</summary>
    public static bool IstAktiv(Stadtkarte? karte, Wirtschaftsdaten daten) => karte is not null && Baut(daten);

    /// <summary>
    /// Wie viele Häuser (Spieler und KI zusammen) auf dieser Karte beginnen können: so viele Paare aus Wohnhaus und Werkstatt, wie in die
    /// Bauzonen im Stadtinneren passen (Kern und Mauerring, dicht gestellt), höchstens <see cref="Partiebesetzung.HoechstensHoefe"/>. 0 ohne
    /// Bauwesen. Dieselbe Zahl nimmt die Kartenprüfung („Zonen reichen für N Häuser“).
    /// </summary>
    public static int Haeuser(Stadtkarte? karte, Wirtschaftsdaten daten) => karte is not null && VorratFuer(karte, daten) is { } v ? v.Dicht.Count : 0;

    /// <summary>
    /// Die dichte Aufstellung, die <see cref="Haeuser"/> zählt (ein Haus nach dem anderen, je die erste freie Stelle im Stadtinneren): je Haus die
    /// Fläche, die sein Wohnhaus und seine Werkstatt belegen – mit Häuserzeilen die an der Front eingerasteten Rechtecke, sonst die Grundrisse auf
    /// dem Raster. So viele Einträge wie <see cref="Haeuser"/>; leer ohne Bauwesen. Die Kapazitätsprüfung setzt damit die Startgebäude (seit dem
    /// 11.12.2026 wie die Partie an den Fronten statt auf dem freien Raster).
    /// </summary>
    public static IReadOnlyList<Startflaechen> DichteFlaechen(Stadtkarte? karte, Wirtschaftsdaten daten) =>
        karte is not null && VorratFuer(karte, daten) is { } v ? v.DichtFlaechen : Array.Empty<Startflaechen>();

    /// <summary>Die Orte der dichten Aufstellung für diese Zahl von Häusern – die erste Reserve beim Setzen reihum (<see cref="Startreihenfolge"/>).</summary>
    internal static IReadOnlyList<Startort> DichteOrte(Stadtkarte karte, Wirtschaftsdaten daten, int anzahl) =>
        VorratFuer(karte, daten) is { } v && v.Dicht.Count >= anzahl ? v.Dicht.Take(anzahl).ToList()
            : throw new ArgumentException($"In den Bauzonen der Stadt ist zu wenig Platz für {anzahl} Häuser.");

    /// <summary>
    /// Die geeigneten Startorte des Loses: alle Stellen im Stadtinneren, an denen ein Wohnhaus (Stufe 0) bzw. eine Werkstatt stehen kann, in der
    /// festen Reihenfolge des Bauwesens (mit Häuserzeilen die umschließenden Rechtecke der Frontstellen). Leer ohne Bauwesen.
    /// </summary>
    public static IReadOnlyList<Grundriss> Startstellen(Stadtkarte? karte, Wirtschaftsdaten daten, bool werkstatt) =>
        karte is not null && VorratFuer(karte, daten) is { } v ? (werkstatt ? v.Innen.Werkstaetten : v.Innen.Wohnhaeuser).Select(s => s.Flaeche).ToList() : Array.Empty<Grundriss>();

    /// <summary>
    /// Lost die Startorte für <paramref name="anzahl"/> Häuser (das erste ist der Spieler, dann die KI-Häuser in ihrer Reihenfolge): je Haus
    /// zuerst das Wohnhaus, dann die Werkstatt, jede Stelle im Stadtinneren gleich wahrscheinlich unter denen, die noch frei sind. Gleicher
    /// Startwert, gleiche Karte = gleiche Orte. Null ohne Bauwesen. Wirft, wenn mehr Häuser beginnen sollen, als passen (<see cref="Haeuser"/>).
    /// </summary>
    public static IReadOnlyList<Startort>? Losen(Stadtkarte karte, Wirtschaftsdaten daten, int zufallsstartwert, int anzahl)
    {
        if (VorratFuer(karte, daten) is not { } vorrat) return null;
        if (anzahl > vorrat.Dicht.Count)
        {
            var haeuser = $"{vorrat.Dicht.Count} {(vorrat.Dicht.Count == 1 ? "Haus" : "Häuser")}";
            // Mit Häuserzeilen gibt es keinen Rückfall auf das Raster (Designfrage beim Teamleiter): Die Meldung sagt, woran es liegt.
            throw new ArgumentException(vorrat.Zeilen is null
                ? $"In den Bauzonen der Stadt ist Platz für {haeuser} (je ein Wohnhaus und eine Werkstatt) – für {anzahl} zu wenig."
                : $"An den Häuserzeilen im Stadtinneren ist Platz für {haeuser} (je ein Wohnhaus und eine Werkstatt an der Straße, die Werkstatt an " +
                  $"einer Haupt-, Ring- oder Wallstraße) – für {anzahl} zu wenig. Häuser beginnen nur an Straßenfronten der Bauzonen in Kern und Mauerring.");
        }
        for (var versuch = 0; versuch < Versuche; versuch++)
        {
            var orte = Aufstellen(vorrat.Innen, anzahl, Losquelle(zufallsstartwert, versuch));
            if (orte.Count == anzahl) return Orte(orte);
        }
        // Kein Los ging auf (sehr enge Zonen): die dichte Aufstellung, gemischt – wer wo steht, bleibt Zufall.
        var mischer = Losquelle(zufallsstartwert, Versuche);
        var dicht = vorrat.Dicht.ToList();
        var gemischt = new List<Startort>(anzahl);
        while (gemischt.Count < anzahl)
        {
            var i = mischer.Next(dicht.Count);
            gemischt.Add(dicht[i]);
            dicht.RemoveAt(i);
        }
        return gemischt;
    }
}
