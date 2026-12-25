using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde.Core.Bauen;

// ═════════════════════════════════════════════════════════════════════════════
//  Start in den Bauzonen (Entscheidung des Nutzers vom 15.11.2026: „nur noch Bauzonen“)
//
//  Es gibt keine Hofstellen, Startplätze und Bauplätze mehr. Wohnhaus und Werkstatt eines Hauses stehen von Anfang an auf Grundstücken in
//  den Bauzonen – genau wie spätere Neubauten:
//
//    • KI-Häuser (und der Spieler ohne Wahl) bekommen ihre Stellen aus dem Los (Partie/Startortlos.cs): StartwohnhausSetzen und
//      StartwerkstattSetzen legen die Grundstücke an – sofort fertig, kostenlos.
//    • Der Spieler mit Startwahl (NeuePartie.Startwahl) hat anfangs weder Wohnhaus noch Werkstatt. Solange die Wahl offen ist
//      (StartwahlVon), ist sein Baubefehl die Startform: erst WohnhausBauen (seine Stufe), dann WerkstattBauen (die Werkstatt seines
//      Berufs) – je einmal, sofort fertig, kostenlos, an jeder Stelle, an der auch ein Neubau stehen dürfte. Mit der Werkstatt entsteht
//      der Betrieb mit seinen Startleuten. Die Zeit hält die Oberfläche an; der Kern verlangt es nicht.
//    • Alte Spielstände: Werkstätten auf Werkstattplätzen der Karte werden beim Laden Grundstücke derselben Fläche (AltePlaetzeUmwandeln).
// ═════════════════════════════════════════════════════════════════════════════

/// <summary>Die offene Startwahl eines Hauses (<see cref="Bauwesen.StartwahlVon"/>).</summary>
/// <param name="WohnhausOffen">Wahr: Als Nächstes wählt das Haus den Platz seines Wohnhauses; falsch: den seiner Werkstatt.</param>
/// <param name="Werkstatt">Die Werkstatt, die das Haus danach setzt (die seines Startberufs).</param>
/// <param name="Vorlage">Der Baubefehl, der jetzt dran ist (ohne Ort): für <see cref="Bauwesen.Vorschau"/>, <see cref="Bauwesen.Einrasten"/>
/// und <see cref="Bauwesen.Bauorte"/>; mit Ort und Drehung ist er der Befehl der Startform.</param>
/// <param name="AmZug">Falsch: Die Häuser setzen reihum, und dieses ist noch nicht dran (<see cref="Partie.Startreihenfolge"/>) – bis dahin lehnt der
/// Baubefehl ab.</param>
public sealed record Startwahl(bool WohnhausOffen, Betriebsart Werkstatt, BauBefehl Vorlage, bool AmZug = true);

public sealed partial class Bauwesen
{
    /// <summary>Häuser, die den Platz von Wohnhaus und Werkstatt noch wählen, mit der Werkstatt ihres Startberufs (in der Reihenfolge des Eröffnens).</summary>
    private readonly List<(Konto Konto, Betriebsart Art)> _startwahl = new();

    /// <summary>Liegt diese Lage im Stadtinneren (innerhalb der Mauern)? Kern und Mauerring – dort lost das Startortlos die Häuser.</summary>
    public static bool ImStadtinneren(Lage lage) => lage is Lage.Kern or Lage.Mauerring;

    /// <summary>
    /// Die offene Startwahl dieses Hauses – oder null (KI-Häuser, Spieler ohne Wahl, oder beides ist gesetzt). Solange sie offen ist, baut das
    /// Haus nur die Startform (<see cref="Startwahl.Vorlage"/>): sofort fertig und kostenlos.
    /// </summary>
    public Startwahl? StartwahlVon(Konto konto)
    {
        foreach (var (k, art) in _startwahl)
        {
            if (k != konto) continue;
            var wohnhaus = Wohnhaus(konto) is null;
            return new Startwahl(wohnhaus, art, wohnhaus ? new WohnhausBauen(konto.WohnhausStufe, 0, 0, 0) : new WerkstattBauen(art, 0, 0, 0),
                _w.Startreihenfolge?.SetzenVerboten(konto) is null);
        }
        return null;
    }

    /// <summary>Fehlt diesem Haus noch Wohnhaus oder Werkstatt aus seiner Startwahl (auch wenn es noch nicht an der Reihe ist)?</summary>
    internal bool StartwahlOffen(Konto konto) => _startwahl.Any(s => s.Konto == konto);

    /// <summary>
    /// Die Stellen, an denen dieses Haus den Teil seiner Startwahl setzen darf, der jetzt dran ist (wie <see cref="Bauorte"/> für
    /// <see cref="Startwahl.Vorlage"/>) – leer ohne offene Startwahl.
    /// </summary>
    public IReadOnlyList<BauBefehl> Startorte(Konto konto) =>
        StartwahlVon(konto) is { } wahl ? Bauorte(konto, wahl.Vorlage) : Array.Empty<BauBefehl>();

    /// <summary>Beim Aufbau der Partie: Dieses Haus wählt Wohnhaus und Werkstatt selbst (ohne Bauwesen geschieht nichts).</summary>
    internal void StartwahlEroeffnen(Konto konto, Betriebsart werkstatt)
    {
        if (IstAktiv && _startwahl.All(s => s.Konto != konto)) _startwahl.Add((konto, werkstatt));
    }

    /// <summary>Warum dieser Befehl nicht die Startform ist, die jetzt dran ist – oder null.</summary>
    private string? StartformVerboten(Konto konto, Startwahl wahl, BauBefehl befehl)
    {
        if (_w.Startreihenfolge?.SetzenVerboten(konto) is { } warten) return warten;
        if (wahl.WohnhausOffen)
        {
            var stufen = _w.Wohnen.Daten!.Stufen;
            var name = stufen[Math.Clamp(konto.WohnhausStufe, 0, stufen.Count - 1)].Name;
            return befehl is WohnhausBauen w && w.Stufe == konto.WohnhausStufe ? null
                : $"{konto.Inhaber} wählt zuerst den Platz für das Wohnhaus ({name}), danach den der Werkstatt.";
        }
        return befehl is WerkstattBauen b && b.Art == wahl.Werkstatt ? null
            : $"{konto.Inhaber} wählt jetzt den Platz für die Werkstatt ({(_w.Daten.KenntArt(wahl.Werkstatt) ? _w.Daten.Art(wahl.Werkstatt).Name : wahl.Werkstatt.ToString())}).";
    }

    /// <summary>Die Startform (geprüft in <see cref="Bauen"/>): das Wohnhaus bzw. die Werkstatt steht sofort, nichts wird bezahlt.</summary>
    private Befehlsergebnis StartformBauen(Konto konto, Startwahl wahl, BauBefehl befehl)
    {
        var flaeche = Grundriss(befehl);
        var front = FrontRechteck(befehl); // an der Front eingerastet: schräg, in der Lage der Parzelle
        var lage = FrontLage(befehl);
        if (_startreserve is not null)
            lock (_platzsucheSperre) _startreserve = ReserveNach(konto, befehl); // geprüft in BauVerboten, also nie null
        if (wahl.WohnhausOffen)
        {
            var haus = StartwohnhausSetzen(konto, flaeche, front, lage);
            _w.Startreihenfolge?.Gesetzt(konto, haus);
            _w.Zuhoerer.Rufen(BauFertig, haus);
            return Befehlsergebnis.Ok($"{konto.Inhaber} bezieht das {_w.Wohnen.Stufe(konto)!.Name}. Jetzt den Platz der Werkstatt wählen.");
        }
        var name = _w.Startreihenfolge?.Werkstattname(konto) ?? NeuerName(wahl.Werkstatt, flaeche);
        var betrieb = _w.BetriebEroeffnen(name, wahl.Werkstatt, konto);
        var g = StartwerkstattSetzen(name, wahl.Werkstatt, flaeche, front, lage);
        _w.Einstellen(betrieb, _w.Personal.AnfaengerFuer(wahl.Werkstatt, "Geselle"), _w.Personal.StartAnzahl(wahl.Werkstatt, 2));
        _startwahl.RemoveAll(s => s.Konto == konto);
        _w.Startreihenfolge?.WerkstattAusstatten(betrieb);
        _w.Zuhoerer.Rufen(BauFertig, g);
        _w.ErworbenMelden(betrieb);
        _w.Startreihenfolge?.Gesetzt(konto, g); // zuletzt: Steht das letzte Haus, beginnt die KI der Rivalen
        return Befehlsergebnis.Ok($"{name} von {konto.Inhaber} steht.");
    }

    /// <summary>Das Wohnhaus eines Hauses am Start: ein Grundstück an dieser Stelle, sofort bewohnt (Stufe des Hauses).</summary>
    internal Grundstueck StartwohnhausSetzen(Konto konto, Grundriss flaeche, Rechteck? front = null, Lage? lage = null)
    {
        var g = Neu(flaeche, Grundstuecksart.Wohnhaus, null, lage, front);
        g.Besitzer = konto;
        HauswerteAktualisieren(konto);
        return g;
    }

    /// <summary>Die Werkstatt eines Betriebs am Start: ein Grundstück an dieser Stelle wie eine fertig gebaute Werkstatt.</summary>
    internal Grundstueck StartwerkstattSetzen(string betrieb, Betriebsart art, Grundriss flaeche, Rechteck? front = null, Lage? lage = null)
    {
        var g = Neu(flaeche, Grundstuecksart.Werkstatt, null, lage, front);
        g.Betrieb = betrieb;
        g.Betriebsart = art;
        return g;
    }

    /// <summary>
    /// Das Wohnhaus am Start an einer Stelle des Loses: mit <paramref name="ort"/> (eingerastet an der Front, Häuserzeilen) schräg in der Lage der
    /// Parzelle wie die Startform, sonst auf der <paramref name="flaeche"/> (Raster, feste Startorte der Tests).
    /// </summary>
    internal Grundstueck StartwohnhausSetzen(Konto konto, Grundriss flaeche, BauBefehl? ort) =>
        ort?.Front is not null ? StartwohnhausSetzen(konto, Grundriss(ort), FrontRechteck(ort), FrontLage(ort)) : StartwohnhausSetzen(konto, flaeche);

    /// <summary>Die Werkstatt am Start an einer Stelle des Loses (wie <see cref="StartwohnhausSetzen(Konto, Grundriss, BauBefehl?)"/>).</summary>
    internal Grundstueck StartwerkstattSetzen(string betrieb, Betriebsart art, Grundriss flaeche, BauBefehl? ort) =>
        ort?.Front is not null ? StartwerkstattSetzen(betrieb, art, Grundriss(ort), FrontRechteck(ort), FrontLage(ort)) : StartwerkstattSetzen(betrieb, art, flaeche);

    /// <summary>Wie eine Werkstatt dieser Art an dieser Stelle hieße (nach der nächsten Karrenstraße, eindeutig) – für die Werkstatt des Spielers am gelosten Ort.</summary>
    internal string Startwerkstattname(Betriebsart art, Grundriss flaeche) => NeuerName(art, flaeche);

    /// <summary>
    /// Häuserzeilen: die Stellen an den Fronten im Stadtinneren (Parzellen der Lage Kern oder Mauerring, <see cref="ImStadtinneren"/>), an denen
    /// am Start das Gebäude der Vorlage stehen kann – eingerastete Befehle wie <see cref="Frontorte"/>, in derselben festen Reihenfolge, aber ohne
    /// Bauherrn und ohne Abriss-Geld (die Kulissen weichen am Start kostenlos) und auch auf Füllhaus-Parzellen (wie <see cref="Startstellen"/>).
    /// Leer ohne Zeilen. Zu jeder Stelle die Fläche, die sie belegt, und dieselbe Fläche mit dem Abstand der Einzelhäuser zu beiden Seiten.
    /// </summary>
    /// <param name="nurInnen">Falsch: Stellen an allen Fronten (Kern bis Vorstadt) – für Werkstätten ohne Platz nach dem Laden (<see cref="OhnePlatzEinordnen"/>).</param>
    internal List<(BauBefehl Ort, Rechteck Flaeche, Rechteck Weit)> Startfrontorte(BauBefehl vorlage, bool nurInnen = true)
    {
        var orte = new List<(BauBefehl, Rechteck, Rechteck)>();
        if (!IstAktiv || FrontIndex() is not { } fi || Mass(vorlage) is not { } m) return orte;
        Startortrechnung(null, () =>
        {
            lock (_platzsucheSperre) // die gemerkte Platzsuche wie in FrontorteRechnen
            {
                if (_platzsuche is null || !_platzsuche.Fuer(Karte!)) _platzsuche = new Platzsuche(Karte!);
                foreach (var (stelle, r) in Frontstellen(fi.Fronten, m.Breite, vorlage).ToList())
                {
                    if (FrontParzelle(stelle.Parzelle) is not { } fp || (nurInnen && !ImStadtinneren(fp.Parzelle.Lage))) continue;
                    var b = vorlage with { Front = stelle, X = r.X, Z = r.Z, Drehung = r.Umschliessend().Drehung };
                    if (PlatzVerboten(b, _platzsuche) is not null) continue;
                    var a = fp.Abschnitt.Zeile ? 0 : Zeilendaten!.EinzelAbstand;
                    orte.Add((b, r, r with { Ax = r.Ax - r.Rx * a, Az = r.Az - r.Rz * a, Breite = r.Breite + 2 * a }));
                }
            }
            return 0;
        });
        return orte;
    }

    /// <summary>
    /// Die Stellen im Stadtinneren, an denen am Start das Gebäude der Vorlage stehen kann: <see cref="FreieOrte"/> in fester Reihenfolge,
    /// davon die, deren ganze Fläche im Stadtinneren liegt (<see cref="ImStadtinneren"/>).
    /// </summary>
    internal List<Grundriss> Startstellen(BauBefehl vorlage)
    {
        var innen = new List<Grundriss>();
        if (!IstAktiv) return innen;
        var raster = Daten!.Raster;
        var karte = Karte!;
        foreach (var ort in Startortrechnung(null, () => FreieOrte(vorlage))) // Startorte dürfen Füllhaus-Parzellen nehmen (Fuellhausplan)
        {
            var g = Grundriss(ort);
            // die erste Zone am Feld zählt – wie in PlatzVerboten
            if (g.Felder(raster).All(f => karte.Bauzonen.FirstOrDefault(z => z.Enthaelt(f.X, f.Z)) is { } zone && ImStadtinneren(zone.Art)))
                innen.Add(g);
        }
        return innen;
    }

    /// <summary>
    /// Nach dem Laden eines alten Spielstands (vor „nur noch Bauzonen“): Jede Werkstatt in der Stadt, die auf einem Werkstattplatz der Karte
    /// steht (ein Betrieb oder eine freie Werkstatt zum Kauf), wird ein Grundstück derselben Fläche mit der Kennung des Platzes – gleicher
    /// Betrieb, gleiche Stelle, gleiche Drehung (<see cref="PlatzVon"/> führt weiter zum Platz der Karte). Die Wohnhäuser sind schon
    /// Grundstücke. Steht dort schon ein Grundstück (neuer Spielstand, zweites Laden), geschieht nichts.
    /// </summary>
    internal void AltePlaetzeUmwandeln(IEnumerable<(string Name, Betriebsart Art)> werkstaetten)
    {
        if (!IstAktiv) return;
        foreach (var (name, art) in werkstaetten)
        {
            if (Werkstatt(name) is not null) continue;
            if (Karte!.PlatzVon(name) is not { Art: Bausteinart.Werkstattplatz, Grundriss: { } flaeche } platz) continue;
            if (_grundstuecke.Any(x => x.Kennung == platz.Kennung)) continue;
            var g = Neu(flaeche, Grundstuecksart.Werkstatt, platz.Kennung);
            g.Betrieb = name;
            g.Betriebsart = art;
        }
    }
}
