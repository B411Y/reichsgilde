using Reichsgilde.Core.Bauen;

namespace Reichsgilde.Core.Buerger;

/// <summary>
/// Häuserzeilen PR 3 (Plan 3 vom 21.11.2026): Die Häuser der Einwohner stehen auf den Plätzen der Zeilen (<see cref="Bauwesen.Zeilenplaetze"/>).
///
///   • Hausplätze aus der Frontlänge: Die Zahl sagt die Belegung der Karte (<see cref="Bauwesen.Wohnplaetze"/>: bebaute Plätze ab 4 m ohne Füllhäuser und
///     ohne die der Spieler und KI-Häuser), nicht das Los der Partie – so bleibt die Einwohnerzahl gleich (BS-4, Nutzer 29.12.2026).
///   • Beim Einzug (<see cref="PlaetzeZuteilen"/>), zuerst auf die Plätze ohne gelostes Füllhaus, nehmen die großen Häuser (Ratsherren, Bürger) die Plätze am nächsten zum Markt, bevorzugt
///     keine Schmalhäuser (ab 6 m); die einfachen Wohnhäuser danach im Mauerring, dann in der Vorstadt, zuletzt im Kern – je nächst zum Markt.
///     Jeder belegte Platz wird ein Einwohnerhaus (<see cref="Bauwesen.EinwohnerhausSetzen"/>).
///   • Umzug (<see cref="Bauwesen.EinwohnerhausWeicht"/>): Weicht ein Einwohnerhaus einem Neubau, zieht der Haushalt in das nächste Füllhaus (BS-3)
///     ab 4 m, sonst auf die nächste Lücke, sonst auf das nächste Bauland (je ab 4 m, nächst zum alten Haus), vor der Mauer nicht näher als 4 m
///     an einem Haus eines Spielers oder KI-Hauses (<see cref="Bauwesen.FreiNebenNeubau"/>). Gibt es keinen Platz, wohnt er
///     ohne Haus in der Zeile weiter und zieht ein, sobald eine Kulisse oder Lücke frei wird.
///
/// Kein Würfel: Alles folgt fest aus der Karte und der Reihenfolge der Plätze. Ohne Zeilen (Abschnitt „zeilen“ fehlt, keine Fronten) wie bisher.
/// </summary>
public sealed partial class Einwohnerschaft
{
    /// <summary>Häuser, die gerade weichen mussten, mit der Mitte ihres alten Platzes – sie ziehen um, sobald der Neubau seine Stücke genommen hat.</summary>
    private readonly List<(int Haus, double X, double Z)> _umzuege = new();

    private bool _ziehtUm;

    /// <summary>So viele Plätze der Zeilen bekommen bei der Gründung ein Einwohnerhaus (<see cref="Bauwesen.Wohnplaetze"/>); 0 ohne Zeilen.</summary>
    public int Zeilenhausplaetze => _w.Bauen.ZeilenAktiv ? _w.Bauen.Wohnplaetze() : 0;

    /// <summary>Das Haus auf diesem Platz der Zeilen – oder null (Kulisse, frei, kein Haus der Einwohner).</summary>
    public Stadthaus? HausAufPlatz(int platz) => platz <= 0 ? null : _haeuser.FirstOrDefault(h => h.Platz == platz);

    /// <summary>Kann hier ein Einwohnerhaus stehen? Ab der Mindestbreite – ein Füllhaus weicht dem Haushalt (BS-3, Nutzer 29.12.2026).</summary>
    private bool Bewohnbar(Zeilenplatz p) => p.Breite >= _w.Bauen.Zeilendaten!.MindestEinwohnerhaus - 1e-6;

    /// <summary>Nach der Gründung: jedes Haus auf einen Platz der Zeilen (große nahe am Markt, einfache im Mauerring).</summary>
    private void PlaetzeZuteilen()
    {
        if (!_w.Bauen.ZeilenAktiv) return;
        var frei = _w.Bauen.Zeilenplaetze.Where(p => p.Zustand == Zeilenzustand.Kulisse && Bewohnbar(p)).ToList();
        // Nur so viele Plätze, wie die Karte Hausplätze hat; die gelosten Füllhäuser bleiben stehen, solange es andere gibt
        var gelost = _w.Bauen.Fuellhaeuser;
        frei = frei.OrderBy(p => gelost.Ist(p.Parzelle.Kennung) ? 1 : 0).Take(Zeilenhausplaetze).ToList();
        if (frei.Count == 0) return;
        var karte = _w.Karte!;
        double Markt(Zeilenplatz p) => karte.MarktAbstandQuadrat(p.Flaeche.X, p.Flaeche.Z);

        for (var i = 0; i < _haeuser.Count && frei.Count > 0; i++)
        {
            if (_haeuser[i].Art == Hausart.Wohnhaus) continue;
            var platz = frei.Where(p => p.Breite >= 6 - 1e-6).OrderBy(Markt).ThenBy(p => p.Nummer).FirstOrDefault()
                        ?? frei.OrderBy(Markt).ThenBy(p => p.Nummer).First();
            Einziehen(i, platz);
            frei.Remove(platz);
        }
        static int Rang(Lage lage) => lage switch { Lage.Mauerring => 0, Lage.Vorstadt => 1, Lage.Kern => 2, _ => 3 };
        var reihe = frei.OrderBy(p => Rang(p.Parzelle.Lage)).ThenBy(Markt).ThenBy(p => p.Nummer).ToList();
        var naechster = 0;
        for (var i = 0; i < _haeuser.Count && naechster < reihe.Count; i++)
            if (_haeuser[i].Art == Hausart.Wohnhaus) Einziehen(i, reihe[naechster++]);
    }

    private void Einziehen(int index, Zeilenplatz platz)
    {
        var ok = _w.Bauen.EinwohnerhausSetzen(platz.Nummer, true);
        _haeuser[index] = _haeuser[index] with { Platz = ok ? platz.Nummer : 0, SuchtPlatz = !ok && _haeuser[index].SuchtPlatz };
    }

    /// <summary>Ein Einwohnerhaus weicht einem Neubau: Das Haus merkt sich den alten Ort; umgezogen wird, wenn der Neubau fertig belegt hat.</summary>
    internal void Weicht(Zeilenplatz platz)
    {
        if (!_gegruendet) return;
        for (var i = 0; i < _haeuser.Count; i++)
        {
            if (_haeuser[i].Platz != platz.Nummer) continue;
            _haeuser[i] = _haeuser[i] with { Platz = 0, SuchtPlatz = true };
            _umzuege.Add((_haeuser[i].Nummer, platz.Flaeche.X, platz.Flaeche.Z));
            return;
        }
    }

    /// <summary>
    /// Die Zeilen haben sich geändert: Wer weichen musste oder noch einen Platz sucht, zieht um – in die nächste Kulisse, sonst Lücke, sonst
    /// Bauland (je ab 4 m; nächst zum alten Haus, ohne bekannten Ort nächst zum Markt).
    /// </summary>
    internal void Umziehen()
    {
        if (_ziehtUm || !_gegruendet || !_w.Bauen.ZeilenAktiv) return;
        if (_umzuege.Count == 0 && !_haeuser.Any(h => h.SuchtPlatz)) return;
        _ziehtUm = true;
        try
        {
            var karte = _w.Karte!;
            for (var i = 0; i < _haeuser.Count; i++)
            {
                if (!_haeuser[i].SuchtPlatz) continue;
                var nummer = _haeuser[i].Nummer;
                var von = _umzuege.FirstOrDefault(u => u.Haus == nummer);
                var bekannt = von.Haus == nummer;
                double Abstand(Zeilenplatz p) => bekannt
                    ? (p.Flaeche.X - von.X) * (p.Flaeche.X - von.X) + (p.Flaeche.Z - von.Z) * (p.Flaeche.Z - von.Z)
                    : karte.MarktAbstandQuadrat(p.Flaeche.X, p.Flaeche.Z);
                static int Rang(Zeilenplatz p) => p.Zustand == Zeilenzustand.Kulisse ? 0 : p.FreiBis is not null ? 1 : 2;
                var ziel = _w.Bauen.Zeilenplaetze
                    .Where(p => p.Zustand != Zeilenzustand.Einwohnerhaus && Bewohnbar(p) && !_w.Bauen.FreiNebenNeubau(p) && !_w.Blitz.BrenntPlatz(p)) // BS-6: in kein brennendes Haus – sonst warten
                    .OrderBy(Rang).ThenBy(Abstand).ThenBy(p => p.Nummer)
                    .FirstOrDefault();
                if (ziel is not null && _w.Bauen.EinwohnerhausSetzen(ziel.Nummer, true))
                    _haeuser[i] = _haeuser[i] with { Platz = ziel.Nummer, SuchtPlatz = false };
            }
        }
        finally
        {
            _umzuege.Clear();
            _ziehtUm = false;
        }
    }
}
