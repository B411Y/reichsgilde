using Reichsgilde.Core;
using Reichsgilde.Core.Gauner;
using Reichsgilde.Core.Wirtschaft;

/// <summary>Begleitschutz einer Eskorte-Stufe über eine Partie (W-3 Paket 3, nur Messung).</summary>
sealed class Geleitzaehler
{
    /// <summary>Beladene Abfahrten, die das Umland berühren (dort wird überfallen).</summary>
    public int Fahrten;
    /// <summary>Beladene Abfahrten nur in der Stadt (Eskorte ohne Wirkung, aber bezahlt).</summary>
    public int FahrtenStadt;
    /// <summary>Angriffe (Zufallsüberfall und bestellter Hinterhalt) und davon abgewehrte.</summary>
    public int Angriffe, Abgewehrt, Hinterhalte;
    /// <summary>Verlorener Warenwert und Kosten der Eskorte (alle beladenen Fahrten, Gulden).</summary>
    public double Verlust, Kosten, KostenStadt;
}

/// <summary>
/// W-3 Paket 3: misst, was der Begleitschutz bringt, und teilt den Raub nach Herkunft auf – nur lesen, keine gespeicherten Zähler.
///
/// Raub: Nach jeder Meldung wird verglichen, wie weit der Raub aller Häuser im laufenden Jahr gestiegen ist; der Zuwachs gehört zur Meldung,
/// die ihn begleitet (Überfall auf Karren, Hinterhalt, Flusspiraten, Beschlagnahme bei der Razzia, sonst Einbruch und Diebstahl).
/// Was ohne Meldung blieb, zeigt der Jahresabschluss als „ohne Meldung“.
///
/// Geleit: Eine Fahrt beginnt, wenn ein Karren nach dem Takt fährt und Ziel oder Ankunft neu sind (auch Markt → zurück im selben Takt),
/// ohne am Tor zu warten (die aufgeschobene Fahrt zählt, wenn das Tor aufgeht); sie zählt, wenn er dabei Ladung hat (oder sie im selben
/// Takt geraubt wurde). Angriffe kommen aus dem Vorfallbuch (Ort Landstraße, mit Karren). Stufe ist die Eskorte, die der Kern beim Losfahren
/// nimmt (die Stadtwache nur, solange ein Haus sie stellt).
/// </summary>
sealed class Geleitmessung
{
    public const string Karrenueberfall = "Karrenueberfall", Hinterhalt = "Hinterhalt", Schiff = "Flusspiraten",
        Beschlagnahme = "Beschlagnahme", Einbruch = "Einbruch und Diebstahl", OhneMeldung = "ohne Meldung";

    private readonly Stadtwirtschaft _w;
    private readonly Partieergebnis _e;
    private readonly Dictionary<Karren, (bool Unterwegs, KarrenZustand Zustand, long Ankunft)> _vorher = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<Karren> _geraubt = new(ReferenceEqualityComparer.Instance);
    private double _raubStand, _zugeordnet;

    public Geleitmessung(Stadtwirtschaft w, Partieergebnis e)
    {
        _w = w;
        _e = e;
        w.Gemeldet += RaubZuordnen;
        w.Gauner.Vorfaelle.Neu += Angriff;
    }

    private double RaubJetzt() => _w.Konten.Sum(k => k.Laufend.Raubwert);

    private string Stufe(Karren k) => _w.Wache.EskorteVerfuegbar(k.Eskorte) ? k.Eskorte : "Keine";

    private Geleitzaehler Zaehler(string stufe)
    {
        if (!_e.Geleit.TryGetValue(stufe, out var z)) _e.Geleit[stufe] = z = new Geleitzaehler();
        return z;
    }

    private void RaubZuordnen(Meldung m)
    {
        var jetzt = RaubJetzt();
        if (jetzt < _raubStand) _raubStand = 0; // neue Jahresbilanz
        var zuwachs = jetzt - _raubStand;
        if (zuwachs <= 0) return;
        var art = m.Text.StartsWith("Überfall ", StringComparison.Ordinal) ? Karrenueberfall
            : m.Text.StartsWith("Eure Wegelagerer", StringComparison.Ordinal) || m.Text.StartsWith("Hinterhalt auf", StringComparison.Ordinal) ? Hinterhalt
            : m.Text.StartsWith("Razzia der Wache", StringComparison.Ordinal) ? Beschlagnahme
            : m.Art == Meldungsart.Ueberfall ? Schiff
            : Einbruch;
        _e.Raubarten[art] = _e.Raubarten.GetValueOrDefault(art) + zuwachs;
        _zugeordnet += zuwachs;
        _raubStand = jetzt;
    }

    private void Angriff(Vorfall v)
    {
        if (v.Ort != Vorfallort.Landstrasse || v.Karren is null) return;
        // Karrennamen wiederholen sich zwischen den Häusern: über den Heimatbetrieb suchen.
        var karren = _w.Betriebe.FirstOrDefault(b => b.Name == v.Betrieb)?.Karren.FirstOrDefault(k => k.Name == v.Karren);
        if (karren is null) return;
        var z = Zaehler(Stufe(karren));
        z.Angriffe++;
        if (v.Taeterhaus is not null) z.Hinterhalte++;
        if (v.Erfolg) { z.Verlust += v.Wert; _geraubt.Add(karren); }
        else z.Abgewehrt++;
    }

    /// <summary>Vor jedem Takt: wer steht, wer fährt.</summary>
    public void VorDemTakt()
    {
        _geraubt.Clear();
        foreach (var b in _w.Betriebe)
            foreach (var k in b.Karren)
                _vorher[k] = (k.Unterwegs, k.Zustand, k.Ankunft);
    }

    /// <summary>Nach jedem Takt: neue Abfahrten zählen.</summary>
    public void NachDemTakt()
    {
        foreach (var b in _w.Betriebe)
            foreach (var k in b.Karren)
            {
                if (!k.Unterwegs || k.WartetAmTor(_w.Uhr)) continue;
                if (_vorher.TryGetValue(k, out var v) && v.Unterwegs && v.Zustand == k.Zustand && v.Ankunft == k.Ankunft) continue;
                if (k.Ladung.Count == 0 && !_geraubt.Contains(k)) continue;
                var stufe = Stufe(k);
                var z = Zaehler(stufe);
                var kosten = _w.Daten.Logistik.Eskorten.TryGetValue(stufe, out var d) ? d.KostenJeFahrt : 0;
                z.Kosten += kosten;
                if (BeruehrtUmland(k)) z.Fahrten++;
                else { z.FahrtenStadt++; z.KostenStadt += kosten; }
            }
    }

    private bool BeruehrtUmland(Karren k)
    {
        Betrieb? Name(string? n) => n is null ? null : _w.Betriebe.FirstOrDefault(b => b.Name == n);
        var (von, nach) = k.Zustand == KarrenZustand.ZumMarkt
            ? (k.VonHandelsort ? null : Name(k.VonBetrieb) ?? k.Heimat, (Betrieb?)null)
            : (Name(k.VonBetrieb), Name(k.ZielBetrieb) ?? k.Heimat);
        return von?.Ort == Arbeitsort.Umland || nach?.Ort == Arbeitsort.Umland;
    }

    /// <summary>Nach dem Jahresabschluss: was ohne Meldung geraubt wurde.</summary>
    public void Jahresende()
    {
        var rest = _w.Konten.Sum(k => k.Vorjahr?.Raubwert ?? 0) - _zugeordnet;
        if (rest > 0.005) _e.Raubarten[OhneMeldung] = _e.Raubarten.GetValueOrDefault(OhneMeldung) + rest;
        _zugeordnet = 0;
        _raubStand = 0;
    }
}
