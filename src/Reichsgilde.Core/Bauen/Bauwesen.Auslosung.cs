using Reichsgilde.Core.Speichern;

namespace Reichsgilde.Core.Bauen;

/// <summary>
/// Bausystem „nur Bauplätze“ (Nutzer 29.12.2026, BS-1 bis BS-4): „Es gibt an sich eigentlich keine festen Häuser, sondern es gibt nur Bauplätze.“
///
///   • Je Partie gelost (<see cref="Zeilenlos"/>): Von den Bauplätzen, auf denen niemand wohnt, tragen am Beginn etwa drei von vier ein Füllhaus
///     (<see cref="ZeilenDaten.AnteilFuellhaus"/>, BS-2), die übrigen sind leer.
///   • Ein Füllhaus ist jede Kulisse der Zeilen. Es weicht jedem Neubau (Abriss-Geld einer Kulisse) und jedem umziehenden Haushalt (BS-3); in einer Lücke
///     wächst nach 1 bis 2 Spieljahren eins nach (BS-1, <see cref="LueckenSchliessen"/>).
///   • Die Zahl der Einwohner hängt nicht am Los (BS-4): Wie viele Haushalte es gibt, sagt weiter die Karte (<see cref="Wohnplaetze"/>).
/// </summary>
public sealed partial class Bauwesen
{
    private (Stadtkarte Karte, Fuellhausplan Plan)? _kartenplan;
    private (Stadtfronten Fronten, Fuellhausplan Plan)? _fuell;
    private HashSet<string>? _startfrei; // aus dem Spielstand; null: gelost – nur nachgeschlagen

    /// <summary>
    /// Die Füllhäuser vom Partiebeginn, wie sie für diese Partie gelost sind (samt denen, die ein Startort nahm) – dort zieht bei der Gründung zuletzt ein
    /// Haushalt ein. Was jetzt steht: <see cref="FuellhaeuserJetzt"/>. Leer ohne Zeilen.
    /// </summary>
    public Fuellhausplan Fuellhaeuser
    {
        get
        {
            if (FrontIndex() is not { } fi) return Fuellhausplan.Leer;
            if (_fuell is { } f && ReferenceEquals(f.Fronten, fi.Fronten)) return f.Plan;
            var plan = Fuellhausplan.Planen(fi.Fronten, fi.Karte, Zeilendaten!.Vorgaben(), new Zeilenlos(_w.Zufall.Startwert, fi.Fronten), KartenWohnplaetze(fi.Karte).Count);
            _fuell = (fi.Fronten, plan);
            return plan;
        }
    }

    /// <summary>Steht auf diesem Platz ein Füllhaus? Jede Kulisse ist eins: Niemand wohnt dort, und jeder darf den Platz nehmen.</summary>
    public bool IstFuellhaus(Zeilenplatz platz) => platz.Zustand == Zeilenzustand.Kulisse;

    /// <summary>
    /// Die Füllhäuser jetzt (für die Darstellung und Tests): jede Parzelle mit einer Kulisse ab der Mindestbreite eines Hauses, auch eine nachgewachsene –
    /// nicht in einer Zone für Werkstätten. L-Eckhäuser und breite Füllhäuser nur, solange ihre Parzellen seit dem Partiebeginn unberührt sind;
    /// ein L-Eckhaus außerdem nur, wenn in seiner Fläche weder ein Grundstück noch ein später eingezogener Haushalt steht.
    /// </summary>
    public Fuellhausplan FuellhaeuserJetzt()
    {
        if (Plaetze() is not { } plaetze) return Fuellhausplan.Leer;
        var zonen = Karte!.Bauzonen.Where(z => z.NurWerkstaetten && z.Flaeche.Count >= 3).ToList();
        var parzellen = new List<string>();
        foreach (var p in plaetze) // geordnet wie die Fronten
            if (IstFuellhaus(p) && Fuellhausplan.Koerperbreite(p.Breite) > 0 && (parzellen.Count == 0 || parzellen[^1] != p.Parzelle.Kennung)
                && !Fuellhausplan.InWerkstattzone(p.Parzelle, zonen))
                parzellen.Add(p.Parzelle.Kennung);
        return Fuellhaeuser.Mit(parzellen, k => !_geaendert.Contains(k), e =>
            !_grundstuecke.Any(g => g.Art != Grundstuecksart.Bauplatz && RechteckVon(g).Ueberlappt(e.Rechteck))
            && !plaetze.Any(p => p.Parzelle.StartFrei && p.Zustand != Zeilenzustand.Frei && p.Rechteck.Ueberlappt(e.Rechteck)));
    }

    /// <summary>
    /// So viele Hausplätze der Einwohner ergibt die Karte mit den Grundstücken, die jetzt stehen: die bebauten Plätze der Belegung der Karte ohne deren
    /// Füllhäuser. Danach richtet sich die Zahl der Haushalte bei der Gründung – unabhängig vom Los, sie bleibt also wie vor dem 29.12.2026 (BS-4). 0 ohne Zeilen.
    /// </summary>
    public int Wohnplaetze()
    {
        if (Zeilendaten is not { } d || Karte is not { } karte) return 0;
        var plan = Kartenplan(karte, d);
        var plaetze = new List<Zeilenplatz>();
        foreach (var p in karte.FrontenMit(d.Vorgaben()).Parzellen)
            plaetze.Add(new Zeilenplatz(plaetze.Count + 1, p, 0, p.Breite, p.StartFrei ? Zeilenzustand.Frei : Zeilenzustand.Kulisse, null));
        var beruehrt = new HashSet<string>(StringComparer.Ordinal); // nur nachgeschlagen
        foreach (var g in _grundstuecke)
            foreach (var u in Ueberdeckt(RechteckVon(g), plaetze))
            {
                var p = u.Platz;
                beruehrt.Add(p.Parzelle.Kennung);
                plaetze.Remove(p);
                if (u.Von - p.Von > 1e-6) plaetze.Add(new Zeilenplatz(p.Nummer, p.Parzelle, p.Von, u.Von, p.Zustand, null));
                if (p.Bis - u.Bis > 1e-6) plaetze.Add(new Zeilenplatz(p.Nummer, p.Parzelle, u.Bis, p.Bis, p.Zustand, null));
            }
        return plaetze.Count(p => p.Zustand == Zeilenzustand.Kulisse && p.Breite >= d.MindestEinwohnerhaus - 1e-6
                                  && (beruehrt.Contains(p.Parzelle.Kennung) || !plan.Ist(p.Parzelle.Kennung)));
    }

    private Fuellhausplan Kartenplan(Stadtkarte karte, ZeilenDaten d)
    {
        if (_kartenplan is { } k && ReferenceEquals(k.Karte, karte)) return k.Plan;
        var plan = Fuellhausplan.Planen(karte.FrontenMit(d.Vorgaben()), karte, d.Vorgaben());
        _kartenplan = (karte, plan);
        return plan;
    }

    /// <summary>Die Parzellen der Karte, auf denen ohne Grundstücke ein Haushalt wohnte (bebaut, kein Füllhaus, breit genug).</summary>
    private List<Parzelle> KartenWohnplaetze(Stadtkarte karte)
    {
        var d = Zeilendaten!;
        var plan = Kartenplan(karte, d);
        return karte.FrontenMit(d.Vorgaben()).Parzellen.Where(p => !p.StartFrei && p.Breite >= d.MindestEinwohnerhaus - 1e-6 && !plan.Ist(p.Kennung)).ToList();
    }

    /// <summary>
    /// Die Fronten mit der Belegung dieser Partie: Ohne die Wohnplätze bleiben Bauplätze übrig; der Anteil <see cref="ZeilenDaten.AnteilFuellhaus"/> davon trägt
    /// ein Füllhaus, der Rest ist leer (gelost, aus einem Spielstand: gelesen).
    /// </summary>
    private Stadtfronten Startbelegung(Stadtkarte karte, ZeilenDaten d)
    {
        var fronten = karte.FrontenMit(d.Vorgaben());
        if (_startfrei is not null) return fronten.MitFreien(_startfrei);
        var uebrig = fronten.Parzellen.Count - KartenWohnplaetze(karte).Count;
        return fronten.Ausgelost(d.Vorgaben(), new Zeilenlos(_w.Zufall.Startwert, fronten), (int)Math.Round(uebrig * (1 - d.AnteilFuellhaus)));
    }

    /// <summary>Beim Laden, vor den Plätzen: die leeren Parzellen vom Partiebeginn. Ein Stand von vor dem Los behält die Belegung der Karte.</summary>
    private void StartbelegungLaden(ZeilenStand? s)
    {
        _zeilenFronten = null;
        _fuell = null;
        _startfrei = null;
        if (s is null || Zeilendaten is not { } d || Karte is not { } karte) return;
        _startfrei = new HashSet<string>(s.Startfrei ?? karte.FrontenMit(d.Vorgaben()).Parzellen.Where(p => p.StartFrei).Select(p => p.Kennung), StringComparer.Ordinal);
    }
}
