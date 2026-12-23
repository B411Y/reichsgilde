using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde.Core.Bauen;

// ═════════════════════════════════════════════════════════════════════════════
//  Startreserve: Platz für alle beim Setzen reihum (Nutzer 23.12.2026: „Eine frühe Wahl darf dem Letzten nicht den Platz nehmen“)
//
//  Setzen die Häuser nacheinander (Partie/Startreihenfolge.cs), hält das Bauwesen jedem Gebäude, das noch fehlt, eine Stelle frei. Am Anfang ist
//  das die dichte Aufstellung der Karte – es beginnen nie mehr Häuser, als sie fasst. Wer eine freigehaltene Stelle eines anderen nimmt, darf
//  das, solange sich für den anderen eine neue findet: zuerst im Stadtinneren, sonst vor der Mauer. Findet sich keine, ist die Stelle verboten.
//
//  Damit geht es immer auf: Die eigene freigehaltene Stelle stört keine andere und ist darum immer erlaubt. Jedes Haus hat also in jedem
//  Zug mindestens eine Stelle. Die Reserve steht im Spielstand, sonst käme nach dem Laden vielleicht eine andere heraus.
// ═════════════════════════════════════════════════════════════════════════════

public sealed partial class Bauwesen
{
    private sealed record Reservestelle(Konto Konto, BauBefehl Ort, Rechteck Flaeche, Rechteck Weit)
    {
        /// <summary>Wie beim Startortlos: vor der Mauer zählt der Abstand der Einzelhäuser mit.</summary>
        public bool Stoert(Rechteck flaeche, Rechteck weit) => Weit.Ueberlappt(flaeche) || weit.Ueberlappt(Flaeche);
    }

    /// <summary>Warum ein Haus eine Stelle nicht nehmen darf, die ein anderes noch braucht.</summary>
    public const string ReserveText = "Hier bliebe für ein anderes Haus kein Platz mehr. Wählt eine andere Stelle.";

    /// <summary>Die freigehaltenen Stellen in Kontoreihenfolge, je Haus Wohnhaus und Werkstatt (null: niemand setzt reihum).</summary>
    private List<Reservestelle>? _startreserve;

    /// <summary>Die freien Startstellen beim Stand von <see cref="_naechsteNummer"/>, je Gebäude (Werkstatt?) und Umfang (nur innen?).</summary>
    private readonly Dictionary<(bool Werkstatt, bool NurInnen), List<Reservestelle>> _startvorrat = new();
    private int _startvorratStand = -1;

    private Reservestelle Stelle(Konto konto, BauBefehl ort)
    {
        if (FrontRechteck(ort) is not { } r) { var g = Rechteck.Von(Grundriss(ort)); return new Reservestelle(konto, ort, g, g); }
        var a = FrontParzelle(ort.Front!.Parzelle) is { Abschnitt.Zeile: false } ? Zeilendaten!.EinzelAbstand : 0;
        return new Reservestelle(konto, ort, r, r with { Ax = r.Ax - r.Rx * a, Az = r.Az - r.Rz * a, Breite = r.Breite + 2 * a });
    }

    /// <summary>
    /// Die Stellen, an denen am Start das Gebäude der Vorlage gerade stehen kann (ohne Blick auf die Reserve), in fester Reihenfolge: im
    /// Stadtinneren oder in allen Bauzonen.
    /// </summary>
    internal IReadOnlyList<BauBefehl> Startvorrat(BauBefehl vorlage, bool nurInnen) => Vorrat(vorlage, nurInnen).Select(s => s.Ort).ToList();

    private List<Reservestelle> Vorrat(BauBefehl vorlage, bool nurInnen)
    {
        lock (_platzsucheSperre)
        {
            if (_startvorratStand != _naechsteNummer) { _startvorrat.Clear(); _startvorratStand = _naechsteNummer; }
            var schluessel = (vorlage is WerkstattBauen, nurInnen);
            if (!_startvorrat.TryGetValue(schluessel, out var stellen))
            {
                IEnumerable<BauBefehl> orte = ZeilenAktiv ? Startfrontorte(vorlage, nurInnen).Select(o => o.Ort)
                    : nurInnen ? Startstellen(vorlage).Select(g => vorlage with { X = g.X, Z = g.Z, Drehung = g.Drehung })
                    : Startortrechnung(null, () => FreieOrte(vorlage));
                _startvorrat[schluessel] = stellen = orte.Select(o => Stelle(null!, o)).ToList(); // der Vorrat gehört noch niemandem
            }
            // alle Werkstätten sind gleich groß; die Art ist die der Vorlage
            return vorlage is WerkstattBauen w ? stellen.Select(s => s with { Ort = (WerkstattBauen)s.Ort with { Art = w.Art } }).ToList() : stellen;
        }
    }

    internal void StartreserveAnlegen(IReadOnlyList<(Konto Konto, Betriebsart Art)> haeuser, IReadOnlyList<Startort> plaetze)
    {
        BauBefehl Ort(BauBefehl? front, Grundriss g, BauBefehl vorlage) => front ?? vorlage with { X = g.X, Z = g.Z, Drehung = g.Drehung };
        var reserve = new List<Reservestelle>();
        for (var i = 0; i < haeuser.Count; i++)
        {
            var (konto, art) = haeuser[i];
            reserve.Add(Stelle(konto, Ort(plaetze[i].WohnhausOrt, plaetze[i].Wohnhaus, new WohnhausBauen(konto.WohnhausStufe, 0, 0, 0))));
            var werkstatt = Ort(plaetze[i].WerkstattOrt, plaetze[i].Werkstatt, new WerkstattBauen(art, 0, 0, 0));
            reserve.Add(Stelle(konto, (WerkstattBauen)werkstatt with { Art = art }));
        }
        // Steht dort schon etwas (eine zweite Stadtwerkstatt aus einer alten Karte), rückt die Reserve weiter.
        var belegt = reserve.Where(s => Startortrechnung(null, () => PlatzVerboten(s.Ort)) is not null).ToList();
        _startreserve = Ersetzen(reserve, belegt, null)
            ?? throw new ArgumentException("In den Bauzonen der Stadt ist nicht genug Platz für alle Häuser.");
    }

    internal void StartreserveAufheben()
    {
        _startreserve = null;
        _startvorrat.Clear();
    }

    /// <summary>Die Reserve, nachdem dieses Haus hier gesetzt hat – null, wenn dann für ein anderes Gebäude keine Stelle mehr bliebe.</summary>
    private List<Reservestelle>? ReserveNach(Konto konto, BauBefehl befehl)
    {
        var neu = Stelle(konto, befehl);
        var rest = _startreserve!.Where(s => !(s.Konto == konto && s.Ort is WerkstattBauen == befehl is WerkstattBauen)).ToList();
        return Ersetzen(rest, rest.Where(s => s.Stoert(neu.Flaeche, neu.Weit)).ToList(), neu);
    }

    /// <summary>Sucht für die verdrängten Stellen neue, die Werkstätten zuerst (sie brauchen mehr Platz und eine Karrenstraße) – oder null.</summary>
    private List<Reservestelle>? Ersetzen(List<Reservestelle> reserve, List<Reservestelle> verdraengt, Reservestelle? neu)
    {
        if (verdraengt.Count == 0) return reserve;
        var fest = reserve.Except(verdraengt).ToList();
        if (neu is not null) fest.Add(neu);
        var ersatz = new Dictionary<Reservestelle, Reservestelle>();
        foreach (var alt in verdraengt.OrderBy(s => s.Ort is WerkstattBauen ? 0 : 1)) // stabil: sonst in Kontoreihenfolge
        {
            var frei = Suchen(true) ?? Suchen(false);
            if (frei is null) return null;
            fest.Add(ersatz[alt] = frei with { Konto = alt.Konto });
            Reservestelle? Suchen(bool nurInnen) => Vorrat(alt.Ort, nurInnen).FirstOrDefault(s => fest.All(f => !f.Stoert(s.Flaeche, s.Weit)));
        }
        return reserve.Select(s => ersatz.GetValueOrDefault(s, s)).ToList();
    }

    /// <summary>Nähme diese Stelle einem anderen Haus den letzten Platz? Null: nein, oder es setzt niemand reihum.</summary>
    private string? ReserveVerboten(Konto konto, BauBefehl befehl)
    {
        if (_startreserve is null || !StartwahlOffen(konto)) return null;
        lock (_platzsucheSperre) return ReserveNach(konto, befehl) is null ? ReserveText : null;
    }

    internal List<StartreserveStand> StartreserveSichern(Func<Konto, int> nummer) =>
        (_startreserve ?? new()).Select(s => new StartreserveStand { Konto = nummer(s.Konto), Ort = s.Ort }).ToList();

    internal void StartreserveWiederherstellen(List<StartreserveStand> reserve, IReadOnlyList<Konto> konten) =>
        _startreserve = reserve.Select(s => Stelle(konten[s.Konto], (BauBefehl)s.Ort)).ToList();
}
