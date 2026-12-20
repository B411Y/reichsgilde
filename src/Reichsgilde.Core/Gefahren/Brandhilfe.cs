using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Buerger;
using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

namespace Reichsgilde.Core.Gefahren;

public sealed record Alarmdaten
{
    public int TagMinuten { get; init; }
    public int NachtMinuten { get; init; }
    public int TagAb { get; init; }
    public int NachtAb { get; init; }
    public int NachtPlaetze { get; init; }
    public double Umkreis { get; init; }
    public double WacheUmkreis { get; init; }
    public double StaffelSekunden { get; init; }

    internal bool Nacht(long minute)
    {
        var uhr = new Spielzeit(minute).UhrzeitInMinuten;
        return uhr < TagAb * 60 || uhr >= NachtAb * 60;
    }

    internal int Verzug(long minute) => Nacht(minute) ? NachtMinuten : TagMinuten;

    internal void Pruefen(List<string> fehler)
    {
        if (TagMinuten <= 0 || NachtMinuten <= TagMinuten || TagAb < 0 || NachtAb > 24 || TagAb >= NachtAb ||
            NachtPlaetze < 2 || new[] { Umkreis, WacheUmkreis, StaffelSekunden }.Any(z => !double.IsFinite(z) || z <= 0))
            fehler.Add("blitz.eimerkette.alarm braucht gültige Tagesgrenzen, positiven Verzug (nachts länger), Radien, Staffel und mindestens zwei Nachtplätze.");
    }
}

public enum Helferart { Nachbar, Arbeiter, Gasse, Torwache }

/// <summary>Abmarsch und Ankunft in Sekunden der Kettenuhr seit Einschlag. Nummer 0 bezeichnet Statisten.</summary>
public sealed record Brandhelfer(Helferart Art, string Herkunft, int Nummer, IReadOnlyList<Kartenort> Weg,
    double Abmarsch, double Ankunft);

/// <summary>Reihenfolge der Plätze im Spielstand: vom Wasser zum Haus, danach die Leergutläufer.
/// Der Posten ordnet neben der Reihe. Niemand wartet mit dem Löschen auf ihn.</summary>
public sealed record Brandhilfe(long Alarmminute, int AufbauMinuten, IReadOnlyList<Brandhelfer> Helfer, Brandhelfer? Wache);

internal sealed partial class Loeschweg
{
    private sealed record Bewerber(Helferart Art, string Herkunft, int Nummer, Kartenort Ort);

    private IEnumerable<Bewerber> Nachbarschaft(Stadtwirtschaft w, long minute)
    {
        static Kartenort Ausgang(Hausflaeche h) =>
            new(h.Eingang.X + h.Vorne.X * 0.5, h.Eingang.Z + h.Vorne.Z * 0.5);

        var zeit = new Spielzeit(minute);
        foreach (var b in w.Betriebe)
        {
            if (!w.IstArbeitszeit(b, zeit) || b.SabotageMinuten > 0 || b.UmbauMinuten > 0) continue;
            var platz = w.Bauen.PlatzVon(b.Name);
            var haus = platz?.Grundstueck is { } g ? Haus(w.Bauen, g) : platz?.Gebaeude is { } fest ? Flaeche(fest) : null;
            if (haus == null) continue;
            foreach (var a in b.Arbeiter)
                if (!a.FaelltAus(minute)) yield return new(Helferart.Arbeiter, b.Name, a.Nummer, Ausgang(haus.Value));
        }
        var ew = w.Einwohnerschaft;
        var plaetze = w.Bauen.Zeilenplaetze.ToDictionary(p => p.Nummer);
        foreach (var h in ew.Wohnhaeuser)
        {
            if (!plaetze.TryGetValue(h.Platz, out var p)) continue;
            foreach (var e in ew.ImHaus(h.Nummer))
                if (e.Herkunft == Herkunft.Stadt && e.Alter(zeit.Jahr) >= 18)
                    yield return new(Helferart.Nachbar, "zeile:" + Zahlenformat.Ganz(h.Platz), e.Nummer, Ausgang(p.Rechteck.Flaeche));
        }
    }

    private Brandhilfe HelferRufen(Stadtwirtschaft w, long minute, Loeschplan plan, Alarmdaten alarm,
        IEnumerable<Blitzeinschlag> bisher)
    {
        // Einwohner und Torposten haben stadtweit eindeutige Nummern, auch nach einem Umzug.
        // Bei Arbeitern zählt die Nummer nur innerhalb des Betriebs.
        var belegt = new HashSet<(string? Betrieb, int Nummer)>();
        foreach (var e in bisher)
        {
            if (e.Kette?.Hilfe is not { } hilfe || minute >= e.BrandEnde + _daten.AbbauMinuten) continue;
            foreach (var h in hilfe.Helfer)
                if (h.Nummer != 0) belegt.Add((h.Art == Helferart.Arbeiter ? h.Herkunft : null, h.Nummer));
            if (hilfe.Wache is { } tw) belegt.Add((null, tw.Nummer));
        }
        var alarmminute = minute + alarm.Verzug(minute);
        var beginn = (alarmminute - minute) * Taktgeber.SekundenJeSpielminute;
        var leute = Nachbarschaft(w, minute).Where(b => !belegt.Contains((b.Art == Helferart.Arbeiter ? b.Herkunft : null, b.Nummer))).ToList();
        var reihe = plan.Plaetze.Count;
        var fest = reihe;
        var vorlauf = Eimerkette.Vorlauf(reihe, _daten);
        var schritt = Eimerkette.Weitergabe(reihe, _daten);
        var helfer = new Brandhelfer[fest + plan.Traeger];
        var bereit = 0.0;
        var gassen = _karte.Wege.SelectMany(w => w.Verlauf.Select(Kartenort.Aus)).Distinct().ToArray();
        for (var rang = 0; rang < helfer.Length; rang++)
        {
            // Alle kommen mit freien Händen. Läufer warten auf der Rückspur.
            var i = rang;
            var ziel = i < fest ? plan.Plaetze[i].Voll : plan.Plaetze[fest - 1 - (i - fest)].Leer;
            var tempo = _daten.TempoLeer;
            var radius = alarm.Umkreis;
            var person = leute.Where(b => b.Ort.Abstand(ziel) <= radius)
                .OrderBy(b => b.Ort.Abstand(ziel)).ThenBy(b => b.Herkunft, StringComparer.Ordinal).ThenBy(b => b.Nummer)
                .FirstOrDefault(b => Frei(b.Ort, ziel));
            if (person != null) leute.Remove(person);
            var von = person?.Ort ?? Gassenzugang(gassen, ziel, radius, i);
            var los = beginn + Math.Max(0, rang - 2) * alarm.StaffelSekunden;
            var an = los + von.Abstand(ziel) / tempo;
            helfer[i] = new(person?.Art ?? Helferart.Gasse, person?.Herkunft ?? "Gasse", person?.Nummer ?? 0,
                Array.AsReadOnly(new[] { von, ziel }), los, an);
            // Erst am Wasser beginnen. Weiter hinten darf die Besetzung noch
            // eintreffen, solange sie vor der ersten Annahme bereitsteht.
            var bisGriff = i == 0 ? 0 : i >= fest ? vorlauf : _daten.SchwallSekunden + (i - 1) * schritt;
            bereit = Math.Max(bereit, an - bisGriff);
        }
        // Auch die erste Schöpfbewegung und der Griff vor dem Schwall müssen nach der Ankunft liegen.
        var aufbau = Math.Max(_daten.AufbauMinuten,
            (int)Math.Ceiling((bereit + 0.6 + vorlauf) / Taktgeber.SekundenJeSpielminute));
        var wache = Ordner(w.Einwohnerschaft.Torwache, alarmminute, beginn, plan, alarm.WacheUmkreis, belegt);
        return new(alarmminute, aufbau, Array.AsReadOnly(helfer), wache);
    }

    private Kartenort Gassenzugang(Kartenort[] gassen, Kartenort ziel, double radius, int platz)
    {
        var nah = gassen.Where(p => p.Abstand(ziel) >= 3 && p.Abstand(ziel) <= radius)
            .OrderBy(p => p.Abstand(ziel)).ThenBy(p => p.X).ThenBy(p => p.Z)
            .Take(12).Where(p => Frei(p, ziel)).Take(4).ToArray();
        if (nah.Length > 0) return nah[platz % nah.Length];
        // Eigene Karten ohne Gassenpunkte: ein freier kurzer Zugang auf dem Platz.
        for (var j = 0; j < 24; j++)
        {
            var d = Kartengeometrie.Dreh(0, Math.Min(radius, 8) * (1 - j / 24.0), (platz + j) * 137);
            var p = new Kartenort(ziel.X + d.X, ziel.Z + d.Z);
            if (Frei(p, ziel)) return p;
        }
        return ziel;
    }

    private Brandhelfer? Ordner(Torwache wache, long alarmminute, double los, Loeschplan plan, double radius,
        HashSet<(string? Betrieb, int Nummer)> belegt)
    {
        if (!wache.IstAktiv) return null;
        var zeit = new Spielzeit(alarmminute);
        var brand = plan.Plaetze[^1].Voll;
        var tore = _karte.Mauern.SelectMany(m => Mauerplan.Von(m).Tore).ToArray();
        var posten = new List<(Torwaechter Person, Kartenort Ort)>();
        foreach (var t in wache.Waechter)
        {
            if (belegt.Contains((null, t.Person.Nummer)) ||
                wache.Dienst(t, zeit.UhrzeitInMinuten, zeit.Jahr).Dienst != Wachdienst.Posten) continue;
            var tor = tore.FirstOrDefault(x => x.Name == t.Tor);
            if (tor.Name == null) continue;
            var l = tor.Lage;
            var s = (t.Platz % 2 == 0 ? -1 : 1) * (3.3 + t.Platz / 2 * 1.3);
            var p = new Kartenort(l.X - l.FeldX * 4 - l.EntlangX * s, l.Z - l.FeldZ * 4 - l.EntlangZ * s);
            if (p.Abstand(brand) <= radius && Frei(p, p)) posten.Add((t, p));
        }
        if (posten.Count == 0) return null;
        var stand = Enumerable.Range(0, 12).Select(i => Kartengeometrie.Dreh(0, 1.8, i * 30))
            .Select(d => new Kartenort(brand.X + d.X, brand.Z + d.Z))
            .Where(p => Frei(p, brand) && plan.Plaetze.All(q => p.Abstand(q.Voll) > 0.8 && p.Abstand(q.Leer) > 0.8)).ToArray();
        if (stand.Length == 0) return null;
        var orte = posten.Select(t => t.Ort).ToArray();
        var ecken = _knoten.Distinct().Where(p => p.Abstand(brand) <= radius)
            .OrderBy(p => p.X).ThenBy(p => p.Z).ToArray();
        if (Sichtweg(stand, ecken, orte, radius, _ => true) is not { } weg) return null;
        var ordner = posten[weg.Index].Person;
        double meter = 0;
        for (int i = 1; i < weg.Pfad.Count; i++) meter += weg.Pfad[i - 1].Abstand(weg.Pfad[i]);
        return new(Helferart.Torwache, ordner.Tor, ordner.Person.Nummer, weg.Pfad.AsReadOnly(), los, los + meter / _daten.TempoLeer);
    }
}
