using Reichsgilde.Core.Justiz;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

namespace Reichsgilde.Core.Gauner;

// ─────────────────────────────────────────────────────────────────────────────
//  Daten (Abschnitt „dieb" in wirtschaft.json, ab Datenversion 18)
// ─────────────────────────────────────────────────────────────────────────────

public sealed class TaschendiebDaten
{
    /// <summary>Gulden je Arbeitsminute eines Gesellen am Markt (ein Lehrling schafft weniger).</summary>
    public double BeuteJeMinute { get; init; } = 0.8;

    /// <summary>Faktor je Gebäudestufe (Schmugglerloch, Unterschlupf, Diebesgilde) – geübtere Leute, bessere Plätze.</summary>
    public List<double> BeuteJeStufe { get; init; } = new() { 1, 1.1, 1.3 };

    /// <summary>Chance je Diebesstunde (ein Geselle eine Stunde am Markt), dass einer erwischt wird.</summary>
    public double FangJeStunde { get; init; } = 0.012;

    /// <summary>Faktor auf die Fangchance je Gebäudestufe – in der Gilde lernt man, nicht erwischt zu werden.</summary>
    public List<double> FangJeStufe { get; init; } = new() { 1, 0.8, 0.6 };
}

public sealed class EinbruchDaten
{
    public int AbStufe { get; init; } = 1;

    /// <summary>So viel höher ist die Chance als bei einer angeheuerten Bande.</summary>
    public double ChanceBonus { get; init; } = 0.1;

    /// <summary>Je Stufe über 1 tragen die eigenen Leute so viele Stück mehr fort.</summary>
    public int StueckJeStufe { get; init; } = 6;

    /// <summary>Faktor auf die Zeugenchance – eigene Leute sind geschickter als angeheuerte.</summary>
    public double ZeugenFaktor { get; init; } = 0.75;
}

public sealed class AuskundschaftenDaten
{
    public int AbStufe { get; init; } = 1;

    /// <summary>Chance je unbekannter Tat des Hauses, dass die Diebe einen Beweis finden.</summary>
    public double Chance { get; init; } = 0.4;
}

public sealed class SchutzgeldDaten
{
    public int AbStufe { get; init; } = 2;

    /// <summary>Wer nicht zahlt, dem legen die Diebe Feuer: Chance wie bei einer Sabotage plus diesen Bonus.</summary>
    public double SabotageBonus { get; init; } = 0.1;
}

public sealed class EntfuehrungDaten
{
    public int AbStufe { get; init; } = 3;
    public double Chance { get; init; } = 0.55;
}

/// <summary>Der Dieb: Taschendiebe am Markt, Einbruch, Auskundschaften, Schutzgeld und Entführung.</summary>
public sealed class DiebDaten
{
    public string Beruf { get; init; } = "Dieb";

    /// <summary>So viel Ansehen verliert ein Haus, solange es einen Betrieb des Diebes führt (ehrbare Bürger meiden es).</summary>
    public double Ansehen { get; init; } = 3;

    /// <summary>So viele eigene Aufträge (Einbruch, Auskundschaften, Entführung) je Nacht – nach Stufe.</summary>
    public List<int> AuftraegeJeStufe { get; init; } = new() { 1, 2, 3 };

    public TaschendiebDaten Taschendiebstahl { get; init; } = new();
    public EinbruchDaten Einbruch { get; init; } = new();
    public AuskundschaftenDaten Auskundschaften { get; init; } = new();
    public SchutzgeldDaten Schutzgeld { get; init; } = new();
    public EntfuehrungDaten Entfuehrung { get; init; } = new();

    public void Pruefen(List<string> f, IReadOnlyDictionary<string, BerufDaten> berufe)
    {
        if (berufe.Count > 0 && !berufe.ContainsKey(Beruf)) f.Add($"dieb.beruf: Den Beruf „{Beruf}“ gibt es nicht.");
        var t = Taschendiebstahl;
        if (t.BeuteJeMinute < 0 || Ansehen < 0) f.Add("dieb: beuteJeMinute und ansehen dürfen nicht negativ sein.");
        if (t.BeuteJeStufe.Count < 3 || t.FangJeStufe.Count < 3 || AuftraegeJeStufe.Count < 3)
            f.Add("dieb: beuteJeStufe, fangJeStufe und auftraegeJeStufe brauchen je einen Wert für Stufe 1, 2 und 3.");
        if (t.BeuteJeStufe.Concat(t.FangJeStufe).Any(x => x < 0) || AuftraegeJeStufe.Any(x => x < 0))
            f.Add("dieb: Faktoren und Aufträge je Stufe dürfen nicht negativ sein.");
        foreach (var (name, wert) in new[] { ("taschendiebstahl.fangJeStunde", t.FangJeStunde), ("einbruch.chanceBonus", Einbruch.ChanceBonus),
                     ("einbruch.zeugenFaktor", Einbruch.ZeugenFaktor), ("auskundschaften.chance", Auskundschaften.Chance),
                     ("schutzgeld.sabotageBonus", Schutzgeld.SabotageBonus), ("entfuehrung.chance", Entfuehrung.Chance) })
            if (wert is < 0 or > 1) f.Add($"dieb.{name} muss zwischen 0 und 1 liegen.");
        foreach (var (name, stufe) in new[] { ("einbruch", Einbruch.AbStufe), ("auskundschaften", Auskundschaften.AbStufe),
                     ("schutzgeld", Schutzgeld.AbStufe), ("entfuehrung", Entfuehrung.AbStufe) })
            if (stufe is < 1 or > 3) f.Add($"dieb.{name}.abStufe muss zwischen 1 und 3 liegen.");
        if (Einbruch.StueckJeStufe < 0) f.Add("dieb.einbruch.stueckJeStufe darf nicht negativ sein.");
    }
}

/// <summary>Was die eigenen Diebe nachts tun.</summary>
public enum Diebesstueck
{
    /// <summary>In ein fremdes Lager einsteigen – die Beute kommt ins eigene Lager (der Rest zum Hehler).</summary>
    Einbruch,
    /// <summary>Ein Haus ausspähen: Beweise für seine Taten.</summary>
    Auskundschaften,
    /// <summary>Einen Angehörigen verschleppen und Lösegeld fordern.</summary>
    Entfuehrung,
    /// <summary>Strafe für verweigertes Schutzgeld: Feuer im wertvollsten Betrieb.</summary>
    Brandstiftung,
}

public enum Diebesbriefart
{
    Schutzgeld,
    Loesegeld,
}

public static class DiebesTexte
{
    public static string Name(this Diebesstueck s) => s switch
    {
        Diebesstueck.Entfuehrung => "Entführung",
        _ => s.ToString(),
    };

    public static string Name(this Diebesbriefart a) => a == Diebesbriefart.Loesegeld ? "Lösegeld" : "Schutzgeld";
}

/// <summary>Ein Auftrag an die eigenen Diebe für die nächste Nacht.</summary>
public sealed record Diebesauftrag(Konto Dieb, Konto Ziel, Diebesstueck Art, string? Betrieb, int? Person, double Betrag);

/// <summary>Eine Forderung der Diebe: Schutzgeld (sonst brennt es) oder Lösegeld für eine Geisel (sonst wird sie verkauft).</summary>
public sealed record Diebesbrief(Diebesbriefart Art, Konto Dieb, Konto Opfer, double Betrag, int Jahr, int? Geisel);

/// <summary>Was die Taschendiebe eines Hauses in einem Jahr gemacht haben.</summary>
public sealed record Diebesbuch(double Beute, int Faenge);

/// <summary>Wo ein Dieb gerade ist (für die Darstellung des Unterschlupfs).</summary>
public enum Diebesort
{
    /// <summary>Im eigenen Betrieb (Schmugglerloch, Unterschlupf, Diebesgilde).</summary>
    Daheim,
    /// <summary>Als Taschendieb auf dem Markt (in der Arbeitszeit).</summary>
    Markt,
    /// <summary>Nachts mit einem eigenen Auftrag unterwegs (Einbruch, Auskundschaften, Entführung, Brand).</summary>
    Auftrag,
}

/// <summary>Was ein Dieb gerade tut.</summary>
public enum Diebestaetigkeit
{
    /// <summary>Am Markt: Hände in fremden Taschen.</summary>
    Taschendiebstahl,
    /// <summary>Unterwegs mit einem Auftrag (welcher: <see cref="Diebesstand.Auftrag"/>).</summary>
    Auftrag,
    /// <summary>Daheim: Griffe üben (an der Übungspuppe).</summary>
    Ueben,
    /// <summary>Daheim: Dietriche und Messer schleifen.</summary>
    Schleifen,
    /// <summary>Daheim: die Beute zählen (abends).</summary>
    Zaehlen,
    /// <summary>Daheim: den nächsten Bruch planen (abends).</summary>
    Planen,
    /// <summary>Auf dem Schlafboden (ab Stufe 2).</summary>
    Schlafen,
    /// <summary>Der Meisterdieb sitzt in der Gildenhalle (Stufe 3).</summary>
    Vorsitzen,
}

/// <summary>Ein Arbeiter eines Diebesbetriebs: wo er gerade ist, was er tut und ob er der Meisterdieb ist.</summary>
/// <param name="Auftrag">Nur bei <see cref="Diebesort.Auftrag"/>: was er heute Nacht tut.</param>
public sealed record Diebesstand(Arbeiter Arbeiter, Diebesort Ort, Diebestaetigkeit Taetigkeit, bool Meisterdieb, Diebesstueck? Auftrag);

/// <summary>Ein Griff eines Taschendiebs – nur fürs Bild (<see cref="Diebeswesen.GriffeDieserStunde"/>).</summary>
/// <param name="Uhrzeit">Minute nach Mitternacht, zu der er zugreift.</param>
/// <param name="Wert">Richtwert der Beute in Gulden (nicht die Rechnung).</param>
public sealed record Taschengriff(Arbeiter Dieb, int Uhrzeit, double Wert);

// ─────────────────────────────────────────────────────────────────────────────
//  Teilsystem
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>
/// Die Diebe der Stadt – ein Beruf ohne Ware:
///   • Tagsüber (Arbeitszeit) ziehen die Leute im Schmugglerloch als Taschendiebe über den Markt. Jede volle Stunde
///     bringen sie Gulden (steuerfrei); mit etwas Pech (öfter, wenn die Streife der Wache unterwegs ist) wird einer erwischt: Er landet im Turm (der Platz wird frei),
///     und ein zufälliges anderes Haus erfährt, wem er diente (Spur mit einem Beweis für dieses Haus).
///   • Nachts (20 Uhr, nach den Banden aus dem Hinterzimmer) führen sie eigene Aufträge aus – je Stufe mehr:
///     Einbruch (besser als eine Bande, Beute ins eigene Lager), Auskundschaften (Beweise), ab Stufe 3 Entführung.
///   • Ab Stufe 2 verlangen sie Schutzgeld. Wer nicht zahlt, dem brennt nachts ein Betrieb.
///   • Lösegeld: Zahlt das Haus nicht bis zum Ende des Folgejahres, wird die Geisel in die Fremde verkauft.
///   • Ehrbare Bürger meiden ein Haus mit Dieben: weniger Ansehen.
/// Eigener Zufall (×47+29) – Wirtschaft, Gericht und Hinterzimmer bleiben unberührt.
/// </summary>
public sealed class Diebeswesen
{
    private readonly Stadtwirtschaft _w;
    private readonly DiebDaten? _d;
    private Zufallsquelle _zufall;
    private readonly List<Diebesauftrag> _auftraege = new();
    private readonly List<Diebesbrief> _briefe = new();
    private readonly Dictionary<Konto, Diebesbuch> _diesesJahr = new();
    private readonly Dictionary<Konto, Diebesbuch> _vorjahr = new();

    // Wie viele Aufträge die Leute eines Hauses heute Nacht schon erledigt haben (ohne Brände; nach dem letzten Versuch der Nacht wieder leer).
    private readonly Dictionary<Konto, int> _erledigt = new();

    // Nur für die Anwesenheit: welche Aufträge die Leute welches Verstecks in dieser Nacht ausgeführt haben (nicht gespeichert).
    private readonly Dictionary<string, List<Diebesauftrag>> _heuteNacht = new(StringComparer.Ordinal);
    private int _heuteNachtJahr = -1;

    /// <summary>Ein Betrieb heißt seit dem Ausbau anders: Die Einträge nach Namen ziehen mit.</summary>
    internal void BetriebUmbenannt(string alt, string neu)
    {
        Stadtwirtschaft.Umschluesseln(_heuteNacht, alt, neu);
        for (var i = 0; i < _auftraege.Count; i++)
            if (_auftraege[i].Betrieb == alt) _auftraege[i] = _auftraege[i] with { Betrieb = neu };
        foreach (var liste in _heuteNacht.Values)
            for (var i = 0; i < liste.Count; i++)
                if (liste[i].Betrieb == alt) liste[i] = liste[i] with { Betrieb = neu };
    }

    public Diebeswesen(Stadtwirtschaft w, DiebDaten? daten, int zufallsstartwert)
    {
        _w = w;
        _d = daten;
        _zufall = new Zufallsquelle(unchecked(zufallsstartwert * 47 + 29));
    }

    public bool IstAktiv => _d is not null;
    public DiebDaten Daten => _d ?? throw new InvalidOperationException("Es gibt keine Diebe (dieb fehlt in den Daten).");

    public IReadOnlyList<Diebesauftrag> Auftraege => _auftraege;
    public IReadOnlyList<Diebesbrief> Briefe => _briefe;

    public Diebesbuch DiesesJahr(Konto k) => _diesesJahr.GetValueOrDefault(k, new Diebesbuch(0, 0));
    public Diebesbuch? Vorjahr(Konto k) => _vorjahr.GetValueOrDefault(k);

    // ── Abfragen ────────────────────────────────────────────────────────────

    /// <summary>Ein Betrieb des Diebes (Schmugglerloch, Unterschlupf, Diebesgilde).</summary>
    public bool IstDiebesbetrieb(Betrieb b) => IstAktiv && b.OhneProduktion && b.Artdaten.Beruf == Daten.Beruf;

    /// <summary>Der beste eigene Diebesbetrieb mit Leuten (höchste Stufe) – oder null.</summary>
    public Betrieb? Versteck(Konto k) => _w.Betriebe
        .Where(b => b.Konto == k && IstDiebesbetrieb(b) && b.Belegt > 0)
        .OrderByDescending(b => b.Stufe).ThenBy(b => b.Name, StringComparer.Ordinal)
        .FirstOrDefault();

    /// <summary>Gulden je Arbeitsminute eines Gesellen am Markt (für Kalkulation, Personal und KI).</summary>
    public double WertJeMinute(int stufe) =>
        IstAktiv ? Daten.Taschendiebstahl.BeuteJeMinute * Faktor(Daten.Taschendiebstahl.BeuteJeStufe, stufe) : 0;

    private static double Faktor(List<double> jeStufe, int stufe) => jeStufe.Count == 0 ? 1 : jeStufe[Math.Clamp(stufe - 1, 0, jeStufe.Count - 1)];

    /// <summary>
    /// Chance je Diebesstunde, erwischt zu werden – „Bei Nacht und Nebel" des Oberhaupts hilft, die Streife der Wache am Markt
    /// macht sie größer (<see cref="Ordnung.Wachwesen.Taschendiebfaktor"/>).
    /// </summary>
    public double Fangchance(Konto k, int stufe) =>
        Daten.Taschendiebstahl.FangJeStunde * Faktor(Daten.Taschendiebstahl.FangJeStufe, stufe) * _w.Familien.ZeugenFaktor(k) * _w.Wache.Taschendiebfaktor;

    /// <summary>Fangchance je Diebesstunde in diesem Betrieb – mit der Verkleidungstruhe (Einrichtung) seltener.</summary>
    public double Fangchance(Betrieb b) => Fangchance(b.Konto, b.Stufe) * b.FangFaktor;

    /// <summary>Faktor auf die Spuren dieses Hauses (Lederhandschuhe im Versteck: 0,75; ohne Versteck 1).</summary>
    public double SpurenFaktor(Konto k) => Versteck(k)?.SpurenFaktor ?? 1;

    /// <summary>Ansehensverlust für ein Haus, das einen Betrieb des Diebes führt.</summary>
    public double AnsehenAbzug(Konto k) => IstAktiv && _w.Betriebe.Any(b => b.Konto == k && IstDiebesbetrieb(b)) ? Daten.Ansehen : 0;

    /// <summary>Sitzt diese Person als Geisel bei Dieben?</summary>
    public bool IstGeisel(Dynastie.Person p) => _briefe.Any(b => b.Art == Diebesbriefart.Loesegeld && b.Geisel == p.Nummer);

    /// <summary>Wer in diesem Haus entführt werden kann: alle lebenden Angehörigen außer dem Oberhaupt, die nicht schon Geisel sind.</summary>
    public IEnumerable<Dynastie.Person> Entfuehrbar(Konto ziel) =>
        _w.Familien.Von(ziel) is { } f ? f.Lebende.Where(p => p != f.Oberhaupt && !IstGeisel(p) && !_auftraege.Any(a => a.Person == p.Nummer)) : Enumerable.Empty<Dynastie.Person>();

    public Diebesbrief? BriefAn(Konto opfer, Konto dieb, Diebesbriefart art) =>
        _briefe.FirstOrDefault(b => b.Opfer == opfer && b.Dieb == dieb && b.Art == art);

    /// <summary>Wie viele eigene Aufträge dieses Haus heute Nacht noch vergeben kann – was die Leute heute Nacht schon erledigt haben, zählt mit.</summary>
    public int FreieAuftraege(Konto k) =>
        Versteck(k) is { } v ? Math.Max(0, Daten.AuftraegeJeStufe[Math.Clamp(v.Stufe - 1, 0, Daten.AuftraegeJeStufe.Count - 1)]
                                            - _auftraege.Count(a => a.Dieb == k && a.Art != Diebesstueck.Brandstiftung)
                                            - _erledigt.GetValueOrDefault(k)) : 0;

    /// <summary>Warum dieses Haus das jetzt nicht kann (null = es geht).</summary>
    public string? Verboten(Konto k, Diebesstueck art)
    {
        if (!IstAktiv) return "In dieser Stadt gibt es keine Diebe.";
        if (!_w.Gauner.IstAktiv || !_w.Justiz.IstAktiv) return "Ohne Unterwelt und Gericht gibt es nichts zu holen.";
        if (Versteck(k) is not { } v) return "Dafür braucht ihr ein Schmugglerloch mit eigenen Leuten.";
        var ab = art switch
        {
            Diebesstueck.Einbruch => Daten.Einbruch.AbStufe,
            Diebesstueck.Auskundschaften => Daten.Auskundschaften.AbStufe,
            _ => Daten.Entfuehrung.AbStufe,
        };
        if (v.Stufe < ab) return $"{art.Name()} geht erst ab Stufe {ab} ({StufenName(ab)}).";
        if (FreieAuftraege(k) <= 0) return $"Eure Leute haben heute Nacht schon genug zu tun ({v.Artdaten.Name}: {Daten.AuftraegeJeStufe[v.Stufe - 1]} je Nacht).";
        return null;
    }

    private string StufenName(int stufe) =>
        _w.Daten.Betriebsarten.Values.FirstOrDefault(a => a.Beruf == Daten.Beruf && a.Stufe == stufe)?.Name ?? $"Stufe {stufe}";

    /// <summary>Was die eigenen Leute bei einem Einbruch tragen können.</summary>
    public int EinbruchStueck(Konto k) =>
        _w.Gauner.Daten.Diebstahl.HoechstensStueck + Daten.Einbruch.StueckJeStufe * Math.Max(0, (Versteck(k)?.Stufe ?? 1) - 1);

    /// <summary>
    /// Erfolgschance eines eigenen Einbruchs – besser als eine Bande, Wächter halbieren sie trotzdem.
    /// Dietriche im Versteck zählen wie der Bonus der eigenen Leute (absolut, vor dem Wächter).
    /// </summary>
    public double Einbruchchance(Betrieb b, Konto dieb)
    {
        var g = _w.Gauner.Daten;
        var schutz = b.Waechter ? g.WaechterSchutz : 1;
        var bonus = Daten.Einbruch.ChanceBonus + (Versteck(dieb)?.EinbruchBonus ?? 0);
        return Math.Min(0.95, (g.Diebstahl.Chance + bonus) * schutz + _w.Familien.NachtBonus(dieb)) * _w.Wache.Patrouillefaktor(b) * b.EinbruchFaktor;
    }

    /// <summary>Die wertvollste Ware im Lager – so viel, wie die eigenen Leute tragen.</summary>
    public List<(string Ware, int Stueck, double Wert)> MoeglicheBeute(Betrieb b, Konto dieb)
    {
        var rest = EinbruchStueck(dieb);
        var beute = new List<(string, int, double)>();
        foreach (var (ware, stueck) in b.Lager.Where(l => l.Value > 0)
                     .OrderByDescending(l => _w.Markt[l.Key].Preis).ThenBy(l => l.Key, StringComparer.Ordinal))
        {
            if (rest <= 0) break;
            var n = Math.Min(rest, stueck);
            beute.Add((ware, n, n * _w.Markt[ware].Preis));
            rest -= n;
        }
        return beute;
    }

    /// <summary>
    /// Was ein eigener Einbruch in einer Nacht im Mittel bringt: über alle Versuche (je Erfolg Warenwert der übrigen Ware + Geld aus der
    /// Kasse eines Geldleihers; Ware am Markt verkauft, nicht beim Hehler).
    /// </summary>
    public double ErwarteterEinbruch(Betrieb b, Konto dieb)
    {
        var u = _w.Gauner;
        var waren = u.Warenfolge(b, EinbruchStueck(dieb), u.VersucheJeNacht);
        return u.ErwartetJeNacht(Einbruchchance(b, dieb), k => waren[k - 1] + (_w.Bank.IstAktiv ? _w.Bank.Kassenbeute(b, k) : 0));
    }

    /// <summary>Der Betrieb, in dem ein Feuer das Opfer am meisten kostet.</summary>
    public Betrieb? Brandziel(Konto opfer) => _w.Betriebe.Where(b => b.Konto == opfer)
        .OrderByDescending(b => _w.Gauner.Sabotageschaden(b)).ThenBy(b => b.Name, StringComparer.Ordinal).FirstOrDefault();

    public double Brandchance(Betrieb b, Konto dieb)
    {
        var g = _w.Gauner.Daten;
        var schutz = b.Waechter ? g.WaechterSchutz : 1;
        return Math.Min(0.95, (g.Sabotage.Chance + Daten.Schutzgeld.SabotageBonus) * schutz + _w.Familien.NachtBonus(dieb)) * _w.Wache.Patrouillefaktor(b) * b.BrandFaktor;
    }

    /// <summary>Was ein verweigertes Schutzgeld das Opfer im Mittel kostet (für die Abwägung der KI und die Anzeige).</summary>
    public double DrohenderBrand(Konto opfer, Konto dieb) =>
        Brandziel(opfer) is { } b ? Brandchance(b, dieb) * _w.Gauner.Sabotageschaden(b) : 0;

    /// <summary>Chance je unbekannter Tat des Ziels, dass Auskundschafter einen Beweis finden – Lederhandschuhe des Ziels senken sie.</summary>
    public double Auskundschaftchance(Konto dieb, Konto ziel) =>
        Math.Min(0.95, Daten.Auskundschaften.Chance + _w.Familien.NachtBonus(dieb)) * SpurenFaktor(ziel);

    /// <summary>
    /// Chance, dass ein Zeuge die eigenen Leute bei einem nächtlichen Auftrag erkennt: wie bei einer Bande, beim Einbruch
    /// × <c>dieb.einbruch.zeugenFaktor</c>, mit Lederhandschuhen im eigenen Versteck × deren Spurenfaktor.
    /// </summary>
    public double Zeugenchance(Diebesstueck art, Betrieb? b, bool erfolg, Konto dieb) =>
        _w.Gauner.Zeugenchance(b, erfolg, dieb) * (art == Diebesstueck.Einbruch ? Daten.Einbruch.ZeugenFaktor : 1) * SpurenFaktor(dieb);

    public double Entfuehrungschance(Konto dieb) => Math.Min(0.95, Daten.Entfuehrung.Chance + _w.Familien.NachtBonus(dieb)) * _w.Wache.Patrouillefaktor(null);

    // ── Anwesenheit (für die Darstellung, nur lesend) ───────────────────────

    /// <summary>
    /// Der Meisterdieb einer Diebesgilde (Stufe 3): der dienstälteste Arbeiter, der kein Lehrling ist – nur, wenn noch
    /// jemand anderes für ihn auf den Markt geht. Sonst null.
    /// </summary>
    public Arbeiter? Meisterdieb(Betrieb b) =>
        IstDiebesbetrieb(b) && b.Stufe >= 3 && b.Belegt >= 2
            ? b.Arbeiter.Where(a => !_w.Personal.IstAnfaenger(a)).OrderBy(a => a.EingestelltUm).ThenBy(a => a.Nummer).FirstOrDefault()
            : null;

    /// <summary>Sitzt der Meisterdieb gerade in der Gildenhalle (8–22 Uhr, wenn er nicht selbst mit einem Auftrag unterwegs ist)?</summary>
    public bool MeisterdiebInGildenhalle(Betrieb b) => AnwesenheitJetzt(b).Any(s => s.Taetigkeit == Diebestaetigkeit.Vorsitzen);

    /// <summary>
    /// Wo jeder Arbeiter dieses Diebesbetriebs gerade ist und was er tut – zur aktuellen Uhrzeit, ohne Zufall, ändert nichts
    /// (leer, wenn es kein Diebesbetrieb ist). Regeln (Stunde h der Uhr, Stufe s des Betriebs):
    ///   • Arbeitszeit (8–20 Uhr): Taschendiebe am Markt. Reihum bleiben 1 (ab 2 Leuten) oder 2 (ab 4 Leuten) daheim
    ///     und üben oder schleifen; wer, wechselt jede Stunde. Ruht die Arbeit (Umbau, Brand, Haus aufgelöst), sind alle daheim.
    ///   • Ab 20 Uhr: So viele, wie das Versteck heute Nacht Aufträge ausgeführt hat, sind mit einem Auftrag unterwegs
    ///     (Gesellen vor Lehrlingen, dann nach Nummer; der Meisterdieb zuletzt) – bis Tagesende. Die anderen sind daheim:
    ///     um 20 Uhr zählen sie Beute oder planen, ab 21 Uhr schlafen sie (ab Stufe 2 auf dem Schlafboden; im
    ///     Schmugglerloch zählen und planen sie weiter).
    ///   • Vor 8 Uhr: ab Stufe 2 schlafen bis 7 Uhr, danach (im Schmugglerloch von 4 Uhr an) üben oder schleifen.
    ///   • Stufe 3: Der <see cref="Meisterdieb"/> sitzt von 8 bis 22 Uhr in der Gildenhalle (Vorsitzen) und geht nicht auf den Markt.
    /// Daheim wechselt die Tätigkeit je Arbeiter und Stunde: gerade Summe aus Nummer und Stunde = Üben bzw. Zählen, sonst Schleifen bzw. Planen.
    /// Die Simulation zählt die Beute weiter für alle Arbeiter – die Abfrage verteilt sie nur fürs Bild.
    /// Die Aufträge der Nacht merkt sich der Kern nicht im Spielstand: Nach dem Laden zwischen 20 und 23 Uhr sind alle daheim.
    /// </summary>
    public IReadOnlyList<Diebesstand> AnwesenheitJetzt(Betrieb b)
    {
        if (!IstDiebesbetrieb(b) || b.Belegt == 0) return Array.Empty<Diebesstand>();
        var uhr = _w.Uhr.UhrzeitInMinuten;
        var h = uhr / 60;
        var meister = Meisterdieb(b);
        var leute = b.Arbeiter.OrderBy(a => a.Nummer).ToList();
        var uebrige = leute.Where(a => a != meister).ToList();

        // Nachts unterwegs: so viele, wie das Versteck heute Nacht Aufträge hatte.
        var unterwegs = new Dictionary<Arbeiter, Diebesstueck>();
        if (uhr >= Spielzeit.TagesbeginnMinute + Unterwelt.Nachtstunde && _heuteNachtJahr == _w.Uhr.Jahr
            && _heuteNacht.TryGetValue(b.Name, out var auftraege))
        {
            var reihe = Nachtreihe(b);
            for (var i = 0; i < Math.Min(auftraege.Count, reihe.Count); i++) unterwegs[reihe[i]] = auftraege[i].Art;
        }

        var amMarkt = b.IstArbeitszeit(uhr) && b.Konto.IstAktiv && b.UmbauMinuten == 0 && b.SabotageMinuten == 0;
        var n = uebrige.Count;
        var daheimTags = n >= 4 ? 2 : n >= 2 ? 1 : 0;
        var liste = new List<Diebesstand>(leute.Count);
        foreach (var a in leute)
        {
            var istMeister = a == meister;
            if (unterwegs.TryGetValue(a, out var art))
            {
                liste.Add(new Diebesstand(a, Diebesort.Auftrag, Diebestaetigkeit.Auftrag, istMeister, art));
                continue;
            }
            Diebestaetigkeit taetigkeit;
            var gerade = (a.Nummer + h) % 2 == 0;
            if (istMeister && uhr >= Stadtwirtschaft.Arbeitsbeginn)
                taetigkeit = Diebestaetigkeit.Vorsitzen;
            else if (b.IstArbeitszeit(uhr))
            {
                var platz = ((uebrige.IndexOf(a) - h) % n + n) % n; // reihum: jede Stunde rückt die Reihe eins weiter
                if (amMarkt && platz >= daheimTags)
                {
                    liste.Add(new Diebesstand(a, Diebesort.Markt, Diebestaetigkeit.Taschendiebstahl, istMeister, null));
                    continue;
                }
                taetigkeit = gerade ? Diebestaetigkeit.Ueben : Diebestaetigkeit.Schleifen;
            }
            else if (uhr >= b.Arbeitsende)
                taetigkeit = b.Stufe >= 2 && h >= 21 ? Diebestaetigkeit.Schlafen : gerade ? Diebestaetigkeit.Zaehlen : Diebestaetigkeit.Planen;
            else
                taetigkeit = b.Stufe >= 2 && h < 7 ? Diebestaetigkeit.Schlafen : gerade ? Diebestaetigkeit.Ueben : Diebestaetigkeit.Schleifen;
            liste.Add(new Diebesstand(a, Diebesort.Daheim, taetigkeit, istMeister, null));
        }
        return liste;
    }

    /// <summary>In dieser Reihe ziehen die Leute eines Verstecks nachts los: Gesellen vor Lehrlingen, dann nach Nummer, der Meisterdieb zuletzt.</summary>
    private List<Arbeiter> Nachtreihe(Betrieb b)
    {
        var meister = Meisterdieb(b);
        var reihe = b.Arbeiter.Where(a => a != meister).OrderBy(a => _w.Personal.IstAnfaenger(a) ? 1 : 0).ThenBy(a => a.Nummer).ToList();
        if (meister is not null) reihe.Add(meister);
        return reihe;
    }

    /// <summary>Wer diesen Auftrag heute Nacht ausführt – derselbe, den <see cref="AnwesenheitJetzt"/> unterwegs zeigt. Null, wenn der
    /// Auftrag erst nach 20 Uhr kam, nach dem Laden mitten in der Nacht oder wenn nicht genug Leute da sind.</summary>
    private (Betrieb? Versteck, Arbeiter? Arbeiter) Taeter(Diebesauftrag a)
    {
        if (Versteck(a.Dieb) is not { } v) return (null, null);
        if (!_heuteNacht.TryGetValue(v.Name, out var auftraege)) return (v, null);
        var i = auftraege.FindIndex(x => ReferenceEquals(x, a));
        var reihe = Nachtreihe(v);
        return (v, i >= 0 && i < reihe.Count ? reihe[i] : null);
    }

    // ── Taschendiebe: Griffe fürs Bild (ohne Zufall, ändert nichts) ─────────

    /// <summary>
    /// Die Griffe der Taschendiebe dieses Betriebs in der laufenden Stunde – nur fürs Bild. Die Rechnung kennt keine einzelnen Griffe:
    /// Die Beute kommt am Ende der Stunde als Summe. Jeder Dieb, den <see cref="AnwesenheitJetzt"/> am Markt zeigt, greift 2 bis 4 Mal,
    /// je Griff in einem eigenen Abschnitt der Stunde. Anzahl und Minute folgen einer festen Formel aus Arbeiter-Nummer, Stunde und Tag
    /// (ohne Zufall – jeder Rechner zeigt dasselbe). Der Wert ist ein Richtwert (Beute eines Gesellen in der Stunde ÷ Griffe).
    /// Wer gefasst wird, steht danach in den <see cref="Unterwelt.Vorfaelle"/>.
    /// </summary>
    public IReadOnlyList<Taschengriff> GriffeDieserStunde(Betrieb b)
    {
        var markt = AnwesenheitJetzt(b).Where(s => s.Ort == Diebesort.Markt).ToList();
        if (markt.Count == 0) return Array.Empty<Taschengriff>();
        var h = _w.Uhr.UhrzeitInMinuten / 60;
        var tag = _w.Uhr.Jahr - Spielzeit.StartJahr;
        var jeStunde = WertJeMinute(b.Stufe) * 60;
        var griffe = new List<Taschengriff>();
        foreach (var s in markt)
        {
            var nr = s.Arbeiter.Nummer;
            var n = Taschengriffe(nr, h, tag);
            var abschnitt = 60 / n;
            for (var k = 0; k < n; k++)
                griffe.Add(new Taschengriff(s.Arbeiter, h * 60 + k * abschnitt + (nr * 13 + h * 7 + k * 11 + tag * 5) % abschnitt, jeStunde / n));
        }
        return griffe.OrderBy(g => g.Uhrzeit).ThenBy(g => g.Dieb.Nummer).ToList();
    }

    /// <summary>Wie oft dieser Dieb in dieser Stunde greift: 2, 3 oder 4 (feste Formel aus Nummer, Stunde und Tag).</summary>
    public static int Taschengriffe(int nummer, int stunde, int tag) => 2 + (nummer * 7 + stunde * 3 + tag) % 3;

    // ── Taschendiebe (jede volle Stunde) ────────────────────────────────────

    internal void Stunde(Spielzeit zeit)
    {
        if (!IstAktiv) return;
        // Bürger-KI: Wie viele Einwohner diese Stunde draußen unterwegs waren, verschiebt die Beute (Faktor um 1).
        // Ohne Kopplung (Abschnitt „buerger" oder „kopplung.diebe" fehlt) ist der Faktor genau 1.
        var passanten = _w.Einwohnerschaft.Diebesfaktor(zeit.StundeDieEndete);
        foreach (var b in _w.Betriebe.Where(IstDiebesbetrieb).ToList())
        {
            var minuten = b.ArbeitsminutenAbholen();
            if (minuten <= 0 || !b.Konto.IstAktiv) continue;
            var k = b.Konto;
            var beute = minuten * WertJeMinute(b.Stufe) * _w.Familien.Lebenswirkung(k).BeuteFaktor; // Leise Sohlen (Lebensweise)
            if (passanten != 1) beute *= passanten;
            b.UmsatzBuchen(beute); // gestohlenes Geld zahlt keine Steuer
            var buch = DiesesJahr(k);
            _diesesJahr[k] = buch with { Beute = buch.Beute + beute };

            var fang = 1 - DetMathe.Pow(1 - Math.Min(1, Fangchance(b)), minuten / 60);
            if (_zufall.NextDouble() >= fang || b.Belegt == 0) continue; // in dieser Stunde alle entlassen: Da ist keiner mehr, den man fassen könnte

            // Einer wird erwischt: Er kommt in den Turm – und ein Bürger, der ihn erkannt hat, erzählt einem Haus, wem er dient.
            var kraft = b.Arbeiter.Where(_w.Personal.IstAnfaenger).Select(a => a.Arbeitskraft).FirstOrDefault() // ein Anfänger zuerst
                        ?? b.Belegung.OrderByDescending(x => x.Value).ThenBy(x => x.Key, StringComparer.Ordinal).First().Key;
            var gefasst = b.Arbeiter.LastOrDefault(a => a.Arbeitskraft == kraft); // diesen nimmt Einstellen heraus (der zuletzt eingestellte dieser Art)
            b.Einstellen(kraft, b.Belegung[kraft] - 1, _w.Statut);
            _diesesJahr[k] = DiesesJahr(k) with { Faenge = DiesesJahr(k).Faenge + 1 };
            // Gibt es eine Wache, hat sie ihn gefasst (Kopfgeld) – sonst erkennt ihn ein Bürger und erzählt es einem Haus.
            var wache = _w.Wache.TaschendiebGefasst(k);
            var zeugen = _w.Konten.Where(x => x != k && x.IstAktiv).ToList();
            var wisser = wache ?? (zeugen.Count > 0 ? zeugen[_zufall.Next(zeugen.Count)] : null);
            // Bürger-KI: Mit Kopplung ist der Bestohlene ein echter Einwohner (sonst ein namenloser „Bürger am Markt").
            var opfer = _w.Einwohnerschaft.Bestohlen();
            var opferName = opfer is null ? "Bürger am Markt" : $"{opfer.Name} ({_w.Einwohnerschaft.RollenName(opfer)})";
            Konto? beweis = null;
            if (_w.Justiz.IstAktiv && _w.Justiz.TatMelden(k, Vergehen.Taschendiebstahl, opferName, beute) is { } spur && wisser is not null)
            {
                _w.Justiz.BeweisGeben(wisser, spur);
                beweis = wisser;
            }
            _w.Gauner.Vorfaelle.Eintragen(new Vorfall
            {
                Art = Vorfallart.Taschendiebstahl, Ort = Vorfallort.Markt, Ziel = "Markt", Erfolg = false, Wert = beute,
                Taeterhaus = k, Taeterbetrieb = b.Name, TaeterArbeiter = gefasst?.Nummer, TaeterName = gefasst?.Name,
                OpferEinwohner = opfer?.Nummer, OpferName = opferName,
                Zeuge = wache is null && wisser is not null, Wache = wache, Beweis = beweis,
            }, stundenende: true);
            _w.Gauner.Melden(null, $"Am Markt wird ein Taschendieb erwischt – ein {kraft} aus {b.Name}" +
                                   (opfer is null ? "." : $", die Hand in der Tasche von {opferName}.") +
                                   (wache is not null ? $" Die Wache von {wache.Inhaber} hat ihn gefasst."
                                       : wisser is null ? "" : $" Ein Bürger hat ihn erkannt und erzählt es {wisser.Inhaber}."));
        }
    }

    // ── Befehle ─────────────────────────────────────────────────────────────

    internal Befehlsergebnis Einbrechen(Konto dieb, Konto ziel, string betriebName)
    {
        if (ziel == dieb || !ziel.IstAktiv) return Befehlsergebnis.Abgelehnt("In dieses Haus steigen eure Leute nicht ein.");
        if (Verboten(dieb, Diebesstueck.Einbruch) is { } grund) return Befehlsergebnis.Abgelehnt(grund);
        if (_w.Betriebe.FirstOrDefault(b => b.Name == betriebName) is not { } b || b.Konto != ziel)
            return Befehlsergebnis.Abgelehnt($"{ziel.Inhaber} hat keinen Betrieb „{betriebName}“.");
        if (_auftraege.Any(a => a.Dieb == dieb && a.Art == Diebesstueck.Einbruch && a.Betrieb == betriebName))
            return Befehlsergebnis.Abgelehnt($"In {betriebName} steigt heute Nacht schon jemand von euch ein.");
        _auftraege.Add(new Diebesauftrag(dieb, ziel, Diebesstueck.Einbruch, betriebName, null, 0));
        return Befehlsergebnis.Ok($"Heute Nacht ab 20 Uhr steigen eure Leute in {betriebName} ein (Chance {Prozent(Einbruchchance(b, dieb))}, " +
                                  $"bis zu {EinbruchStueck(dieb)} Stück – die Beute kommt in euer Lager).");
    }

    internal Befehlsergebnis Auskundschaften(Konto dieb, Konto ziel)
    {
        if (ziel == dieb || !ziel.IstAktiv) return Befehlsergebnis.Abgelehnt("Dieses Haus müsst ihr nicht ausspähen.");
        if (Verboten(dieb, Diebesstueck.Auskundschaften) is { } grund) return Befehlsergebnis.Abgelehnt(grund);
        if (_auftraege.Any(a => a.Dieb == dieb && a.Ziel == ziel && a.Art == Diebesstueck.Auskundschaften))
            return Befehlsergebnis.Abgelehnt($"Eure Leute spähen {ziel.Inhaber} heute Nacht schon aus.");
        _auftraege.Add(new Diebesauftrag(dieb, ziel, Diebesstueck.Auskundschaften, null, null, 0));
        return Befehlsergebnis.Ok($"Heute Nacht schleichen eure Leute um das Haus {ziel.Inhaber} – je Tat {Prozent(Daten.Auskundschaften.Chance)} Chance auf einen Beweis.");
    }

    internal Befehlsergebnis Entfuehren(Konto dieb, Konto ziel, int person, double betrag)
    {
        if (ziel == dieb || !ziel.IstAktiv) return Befehlsergebnis.Abgelehnt("Aus diesem Haus entführt ihr niemanden.");
        if (Verboten(dieb, Diebesstueck.Entfuehrung) is { } grund) return Befehlsergebnis.Abgelehnt(grund);
        if (betrag <= 0 || !double.IsFinite(betrag))return Befehlsergebnis.Abgelehnt("Wie viel Lösegeld soll es denn sein?");
        if (Entfuehrbar(ziel).FirstOrDefault(p => p.Nummer == person) is not { } p)
            return Befehlsergebnis.Abgelehnt($"Diese Person kann man {ziel.Inhaber} nicht entführen (das Oberhaupt nie, eine Geisel nicht zweimal).");
        _auftraege.Add(new Diebesauftrag(dieb, ziel, Diebesstueck.Entfuehrung, null, person, betrag));
        return Befehlsergebnis.Ok($"Heute Nacht lauern eure Leute {p.Vorname} auf (Chance {Prozent(Entfuehrungschance(dieb))}). " +
                                  $"Gelingt es, verlangt ihr {Zahlenformat.Ganz(betrag)} {_w.Daten.Allgemein.Waehrung} Lösegeld. Ein schweres Vergehen – vor Gericht droht der Kerker.");
    }

    internal Befehlsergebnis SchutzgeldFordern(Konto dieb, Konto opfer, double betrag)
    {
        if (!IstAktiv) return Befehlsergebnis.Abgelehnt("In dieser Stadt gibt es keine Diebe.");
        if (opfer == dieb || !opfer.IstAktiv) return Befehlsergebnis.Abgelehnt("Von diesem Haus verlangt ihr kein Schutzgeld.");
        if (!_w.Gauner.IstAktiv || !_w.Justiz.IstAktiv) return Befehlsergebnis.Abgelehnt("Ohne Unterwelt und Gericht schreckt keine Drohung.");
        if (Versteck(dieb) is not { } v || v.Stufe < Daten.Schutzgeld.AbStufe)
            return Befehlsergebnis.Abgelehnt($"Schutzgeld verlangt erst, wer einen {StufenName(Daten.Schutzgeld.AbStufe)} mit eigenen Leuten hat.");
        if (betrag <= 0 || !double.IsFinite(betrag))return Befehlsergebnis.Abgelehnt("Wie viel Schutzgeld soll es denn sein?");
        if (BriefAn(opfer, dieb, Diebesbriefart.Schutzgeld) is not null)
            return Befehlsergebnis.Abgelehnt($"{opfer.Inhaber} hat eure Forderung schon – wartet die Antwort ab.");
        if (Brandziel(opfer) is null) return Befehlsergebnis.Abgelehnt($"{opfer.Inhaber} hat nichts, was brennen könnte.");
        _briefe.Add(new Diebesbrief(Diebesbriefart.Schutzgeld, dieb, opfer, betrag, _w.Jahr, null));
        // Wer zahlen soll, muss wissen, an wen – der Brief ist ein Beweis.
        if (_w.Justiz.TatMelden(dieb, Vergehen.Schutzgeld, opfer.Inhaber, betrag) is { } spur)
            _w.Justiz.BeweisGeben(opfer, spur);
        _w.Melden($"{opfer.Inhaber} erhält Besuch von Leuten aus {v.Name}: {Zahlenformat.Ganz(betrag)} {_w.Daten.Allgemein.Waehrung} Schutzgeld – sonst brennt es.");
        return Befehlsergebnis.Ok($"Eure Leute überbringen die Forderung. Zahlt {opfer.Inhaber} nicht, legen sie Feuer " +
                                  $"(erwarteter Schaden ≈ {Zahlenformat.Ganz(DrohenderBrand(opfer, dieb))}). Aber: Die Forderung ist ein Beweis gegen euch.");
    }

    /// <summary>Entwicklerfenster: eine Forderung ohne Versteck, Spur und Würfel (Frist wie gewöhnlich bis Ende des Folgejahres).</summary>
    internal void EntwicklerBrief(Diebesbriefart art, Konto dieb, Konto opfer, double betrag, int? geisel) =>
        _briefe.Add(new Diebesbrief(art, dieb, opfer, betrag, _w.Jahr, geisel));

    internal Befehlsergebnis Beantworten(Konto opfer, Konto dieb, Diebesbriefart art, bool zahlen)
    {
        if (BriefAn(opfer, dieb, art) is not { } brief)
            return Befehlsergebnis.Abgelehnt($"Von {dieb.Inhaber} liegt keine Forderung über {art.Name()} vor.");
        var waehrung = _w.Daten.Allgemein.Waehrung;
        if (zahlen)
        {
            // Beim Tod der Geisel fällt der Brief weg (GeiselTot); nur in alten Spielständen kann noch einer für eine Tote da sein.
            if (brief.Geisel is not null && Geisel(brief) is null) return Befehlsergebnis.Abgelehnt("Die Geisel lebt nicht mehr – dafür zahlt niemand.");
            if (opfer.Vermoegen < brief.Betrag) return Befehlsergebnis.Abgelehnt($"So viel Geld hat {opfer.Inhaber} nicht.");
            opfer.Gaunerkosten(brief.Betrag);
            dieb.Gaunerkosten(-brief.Betrag);
            _briefe.Remove(brief);
            if (art == Diebesbriefart.Loesegeld)
            {
                var name = Geiselname(brief);
                if (Geisel(brief) is { } geisel) _w.Familien.ZugAnlass(opfer, geisel, "entfuehrung"); // die Entführer waren nicht zimperlich (Versehrungen)
                _w.Gauner.Melden(null, $"{opfer.Inhaber} zahlt Lösegeld – {name} ist wieder frei.");
                return Befehlsergebnis.Ok($"Ihr zahlt {Zahlenformat.Ganz(brief.Betrag)} {waehrung}. {name} kehrt nach Hause zurück.");
            }
            _w.Gauner.Melden(dieb, $"{opfer.Inhaber} zahlt euch {Zahlenformat.Ganz(brief.Betrag)} {waehrung} Schutzgeld.");
            return Befehlsergebnis.Ok($"Ihr zahlt {Zahlenformat.Ganz(brief.Betrag)} {waehrung} Schutzgeld – {dieb.Inhaber} lässt euch in Ruhe.");
        }
        _briefe.Remove(brief);
        return Ablehnen(brief);
    }

    private Befehlsergebnis Ablehnen(Diebesbrief brief)
    {
        if (brief.Art == Diebesbriefart.Loesegeld)
        {
            var name = Geiselname(brief);
            if (Geisel(brief) is { } p)
                _w.Familien.Verschwinden(brief.Opfer, p, $"Kein Lösegeld für {p.Vorname}: Die Entführer von {brief.Dieb.Inhaber} haben {p.Vorname} in die Fremde verkauft.");
            _w.Gauner.Melden(null, $"{brief.Opfer.Inhaber} zahlt kein Lösegeld – {name} ist für immer verschwunden.");
            return Befehlsergebnis.Ok($"Ihr zahlt nicht. {name} wird in die Fremde verkauft – ihr seht {name} nie wieder. Den Brief habt ihr als Beweis.");
        }
        // Schutzgeld verweigert: nächste Nacht brennt es – wenn die Diebe noch Leute haben.
        if (Versteck(brief.Dieb) is not null && Brandziel(brief.Opfer) is { } ziel)
            _auftraege.Add(new Diebesauftrag(brief.Dieb, brief.Opfer, Diebesstueck.Brandstiftung, ziel.Name, null, 0));
        _w.Gauner.Melden(null, $"{brief.Opfer.Inhaber} weist die Schutzgeldforderung von {brief.Dieb.Inhaber} zurück.");
        return Befehlsergebnis.Ok($"Ihr zahlt nicht. Stellt Wächter auf – {brief.Dieb.Inhaber} wird sich rächen. Die Forderung habt ihr als Beweis.");
    }

    /// <summary>Eine Geisel ist gestorben (Krankheit, Alter): Ihr Lösegeldbrief ist hinfällig.</summary>
    internal void GeiselTot(Dynastie.Person p)
    {
        foreach (var brief in _briefe.Where(b => b.Art == Diebesbriefart.Loesegeld && b.Geisel == p.Nummer).ToList())
        {
            _briefe.Remove(brief);
            _w.Gauner.Melden(null, $"{p.Vorname} ist als Geisel gestorben – die Lösegeldforderung von {brief.Dieb.Inhaber} an {brief.Opfer.Inhaber} ist hinfällig.");
        }
    }

    /// <summary>Ein Haus scheidet aus (bankrott, erloschen): Forderungen von ihm und an es sind hinfällig; seine Geiseln sind frei.</summary>
    internal void Ausscheiden(Konto konto) => _briefe.RemoveAll(b => b.Dieb == konto || b.Opfer == konto);

    private Dynastie.Person? Geisel(Diebesbrief brief) =>
        brief.Geisel is int nr ? _w.Familien.Von(brief.Opfer)?.Lebende.FirstOrDefault(p => p.Nummer == nr) : null;

    private string Geiselname(Diebesbrief brief) => Geisel(brief)?.Vorname ?? "die Geisel";

    // ── Nacht (20 Uhr, nach den Banden) ─────────────────────────────────────

    /// <param name="versuch">Der wievielte Versuch der Nacht (0 = 20 Uhr; Gaunerei je Nachtstunde, <see cref="GaunerDaten.NachtVersuche"/>).
    /// Nur der Einbruch versucht es in jeder Nachtstunde (mit dem Teil <see cref="GaunerDaten.VersuchFaktor"/> der Chance), alles andere geschieht um 20 Uhr.</param>
    internal void Nacht(int versuch = 0)
    {
        var versuche = _w.Gauner.IstAktiv ? _w.Gauner.Daten.NachtVersuche : 1;
        var letzter = versuch >= versuche - 1;
        _versuch = versuch;
        if (versuch == 0)
        {
            _heuteNacht.Clear();
            _heuteNachtJahr = _w.Uhr.Jahr;
        }
        if (!IstAktiv || !_w.Gauner.IstAktiv || !_w.Justiz.IstAktiv) { _auftraege.Clear(); _erfolgreich.Clear(); _erledigt.Clear(); return; }
        // Für die Anwesenheit: Wer zieht heute Nacht los? (Liest nur – kein Zufall, keine Wirkung.)
        if (versuch == 0)
            foreach (var a in _auftraege)
                if (a.Dieb.IstAktiv && a.Ziel.IstAktiv && Versteck(a.Dieb) is { } v)
                    (_heuteNacht.TryGetValue(v.Name, out var liste) ? liste : _heuteNacht[v.Name] = new()).Add(a);
        while (_erfolgreich.Count < _auftraege.Count) _erfolgreich.Add(false);
        for (var i = 0; i < _auftraege.Count; i++)
        {
            var a = _auftraege[i];
            var erledigt = true;
            if (a.Dieb.IstAktiv && a.Ziel.IstAktiv && Versteck(a.Dieb) is not null) // ohne Leute zieht niemand los
                switch (a.Art)
                {
                    case Diebesstueck.Einbruch:
                        (_chanceFaktor, _letzterVersuch, _bisherErfolg, _versuchErfolg) = (_w.Gauner.Daten.VersuchFaktor, letzter, _erfolgreich[i], false);
                        Einbruch(a);
                        _erfolgreich[i] |= _versuchErfolg;
                        // Zurück auf „kein Nachtversuch“: Zwischen zwei Versuchen gilt das immer, deshalb steht davon nichts im Spielstand. Auch
                        // _bisherErfolg, sonst sähe eine Tat außerhalb der Versuche (Überfall, Entführung, Brand) den Erfolg eines anderen Auftrags.
                        (_chanceFaktor, _letzterVersuch, _bisherErfolg) = (1, true, false);
                        erledigt = letzter;
                        break;
                    case Diebesstueck.Auskundschaften: Ausspaehen(a); break;
                    case Diebesstueck.Entfuehrung: Verschleppen(a); break;
                    default: Brand(a); break;
                }
            if (erledigt)
            {
                if (a.Art != Diebesstueck.Brandstiftung && a.Ziel.IstAktiv) _erledigt[a.Dieb] = _erledigt.GetValueOrDefault(a.Dieb) + 1;
                _auftraege.RemoveAt(i);
                _erfolgreich.RemoveAt(i);
                i--;
            }
        }
        if (letzter) { _auftraege.Clear(); _erfolgreich.Clear(); _erledigt.Clear(); }
    }

    // Der laufende Versuch einer Nacht (wie in der Unterwelt): Faktor auf die Chance, letzter Versuch?, schon Erfolg?
    // Gilt nur während eines Einbruchsversuchs; danach wieder 1, true, false (nicht im Spielstand). Über die Stunden bleibt nur _erfolgreich.
    private double _chanceFaktor = 1;
    private bool _letzterVersuch = true, _bisherErfolg, _versuchErfolg;
    private readonly List<bool> _erfolgreich = new();
    private int _versuch; // nur für die Liste der Vorfälle: der laufende Versuch der Nacht (nicht im Spielstand)

    private void Einbruch(Diebesauftrag a)
    {
        if (_w.Betriebe.FirstOrDefault(x => x.Name == a.Betrieb) is not { } b || b.Konto != a.Ziel) return;
        var versteck = Versteck(a.Dieb);
        var erfolg = versteck is not null && _zufall.NextDouble() < Einbruchchance(b, a.Dieb) * _chanceFaktor;
        double wert = 0;
        string oeffentlich;
        if (erfolg)
        {
            var beute = MoeglicheBeute(b, a.Dieb);
            double hehler = 0;
            foreach (var (ware, stueck, _) in beute)
            {
                b.Auslagern(ware, stueck);
                // Ins eigene Lager, so weit Platz ist – der Karren verkauft es am Markt. Der Rest geht zum Hehler.
                var platz = Math.Max(0, versteck!.LagerKapazitaetJeWare - versteck.ImLager(ware));
                var behalten = Math.Min(platz, stueck);
                if (behalten > 0) versteck.Einlagern(ware, behalten);
                hehler += (stueck - behalten) * _w.Markt[ware].Preis * _w.Gauner.Daten.HehlerAnteil * _w.Familien.Lebenswirkung(a.Dieb).HehlerFaktor; // Hehlerring
            }
            var waren = beute.Sum(x => x.Wert);
            // Beim Geldleiher liegt Geld in der Kasse – es geht ohne Hehler ins Bargeld der Diebe.
            var kasse = _w.Bank.IstAktiv ? _w.Bank.KasseBestehlen(b) : 0;
            wert = waren + kasse;
            if (hehler + kasse > 0) a.Dieb.Gaunerkosten(-(hehler + kasse));
            if (wert > 0)
            {
                b.RaubBuchen(wert);
                oeffentlich = $"Einbruch in {b.Name}: {_w.Gauner.Diebesgut(beute, kasse)} gestohlen.";
                var waehrung = _w.Daten.Allgemein.Waehrung;
                _w.Gauner.Melden(a.Dieb, waren <= 0
                    ? $"Eure Leute holen aus der Kasse von {b.Name} {Zahlenformat.Ganz(kasse)} {waehrung}."
                    : $"Eure Leute bringen aus {b.Name} Ware für {Zahlenformat.Ganz(waren)} in euer Versteck ({versteck!.Artdaten.Name})" +
                      (hehler > 0 ? $" – was nicht ins Lager passt, nimmt der Hehler für {Zahlenformat.Ganz(hehler)}" : "") +
                      (kasse > 0 ? $", dazu {Zahlenformat.Ganz(kasse)} {waehrung} aus der Kasse." : "."));
            }
            else
                oeffentlich = $"Einbruch in {b.Name} – doch das Lager war leer.";
        }
        else
            oeffentlich = $"Einbruchsversuch in {b.Name} – die Diebe wurden verscheucht{(b.Waechter ? " (der Wächter war wachsam)" : "")}.";
        Spur(a, Vergehen.Diebstahl, b.Name, wert, b, erfolg, oeffentlich);
    }

    private void Ausspaehen(Diebesauftrag a)
    {
        var chance = Auskundschaftchance(a.Dieb, a.Ziel); // Lederhandschuhe im Versteck des Ziels: weniger Spuren
        var gefunden = 0;
        foreach (var spur in _w.Justiz.SpurenVon(a.Ziel).OrderBy(s => s.Nummer).ToList())
        {
            if (_w.Justiz.KenntSpur(a.Dieb, spur)) continue;
            if (_zufall.NextDouble() < chance)
            {
                _w.Justiz.BeweisGeben(a.Dieb, spur);
                gefunden++;
            }
        }
        VorfallEintragen(a, null, gefunden > 0, 0, false, gefunden > 0 ? a.Dieb : null);
        _w.Gauner.Melden(a.Dieb, gefunden > 0
            ? $"Eure Leute haben {a.Ziel.Inhaber} ausgespäht: {gefunden} {(gefunden == 1 ? "neuer Beweis" : "neue Beweise")}."
            : $"Eure Leute haben {a.Ziel.Inhaber} ausgespäht – ohne Neues zu finden.");
    }

    private void Verschleppen(Diebesauftrag a)
    {
        var waehrung = _w.Daten.Allgemein.Waehrung;
        var p = Entfuehrbar(a.Ziel).FirstOrDefault(x => x.Nummer == a.Person)
                ?? _w.Familien.Von(a.Ziel)?.Lebende.FirstOrDefault(x => x.Nummer == a.Person && x != _w.Familien.Von(a.Ziel)!.Oberhaupt && !IstGeisel(x));
        if (p is null || Versteck(a.Dieb) is null) return;
        var erfolg = _zufall.NextDouble() < Entfuehrungschance(a.Dieb);
        if (erfolg)
        {
            _briefe.Add(new Diebesbrief(Diebesbriefart.Loesegeld, a.Dieb, a.Ziel, a.Betrag, _w.Jahr, p.Nummer));
            // Der Lösegeldbrief verrät, an wen zu zahlen ist – er ist ein Beweis.
            Konto? beweis = null;
            if (_w.Justiz.TatMelden(a.Dieb, Vergehen.Entfuehrung, a.Ziel.Inhaber, a.Betrag) is { } spur)
            {
                _w.Justiz.BeweisGeben(a.Ziel, spur);
                beweis = a.Ziel;
            }
            VorfallEintragen(a, null, true, a.Betrag, false, beweis, p.Vorname);
            _w.Gauner.Melden(null, $"Entführung! {p.Vorname} aus dem Haus {a.Ziel.Inhaber} ist verschwunden. Ein Brief von {a.Dieb.Inhaber} " +
                                   $"verlangt {Zahlenformat.Ganz(a.Betrag)} {waehrung} Lösegeld bis Ende nächsten Jahres.");
            return;
        }
        Spur(a, Vergehen.Entfuehrung, a.Ziel.Inhaber, a.Betrag, null, false,
            $"Im Haus {a.Ziel.Inhaber} wurde ein Entführungsversuch vereitelt – {p.Vorname} konnte fliehen.", p.Vorname);
    }

    private void Brand(Diebesauftrag a)
    {
        if (_w.Betriebe.FirstOrDefault(x => x.Name == a.Betrieb) is not { } b || b.Konto != a.Ziel) return;
        var g = _w.Gauner.Daten;
        var erfolg = _zufall.NextDouble() < Brandchance(b, a.Dieb);
        double schaden = 0;
        string oeffentlich;
        if (erfolg)
        {
            schaden = _w.Gauner.Sabotageschaden(b);
            b.BrandBuchen(schaden);
            b.Sabotieren(g.Sabotage.StillstandMinuten);
            b.SchadenBuchen(g.Sabotage.Reparatur);
            oeffentlich = $"Feuer in {b.Name}! Wer kein Schutzgeld zahlt … {g.Sabotage.StillstandMinuten / 60} Arbeitsstunden Stillstand, Reparatur {Zahlenformat.Ganz(g.Sabotage.Reparatur)}.";
        }
        else
            oeffentlich = $"Brandanschlag auf {b.Name} vereitelt{(b.Waechter ? " – der Wächter hat das Feuer bemerkt" : "")}.";
        Spur(a, Vergehen.Sabotage, b.Name, schaden, b, erfolg, oeffentlich);
    }

    /// <summary>Spur fürs Gericht, öffentliche Nachricht – und vielleicht ein Zeuge.</summary>
    private void Spur(Diebesauftrag a, Vergehen vergehen, string betroffener, double betrag, Betrieb? b, bool erfolg, string oeffentlich, string? opferName = null)
    {
        _versuchErfolg = erfolg;
        if (!erfolg && !(_letzterVersuch && !_bisherErfolg)) // ein misslungener Versuch fällt nur auf, wenn die ganze Nacht nichts gelang
        {
            VorfallEintragen(a, b, erfolg, betrag, false, null, opferName);
            return;
        }
        if (b is not null) _w.Gauner.AngriffMerken(b.Name);
        var spur = _w.Justiz.TatMelden(a.Dieb, vergehen, betroffener, betrag);
        var zeuge = _zufall.NextDouble() < Zeugenchance(a.Art, b, erfolg, a.Dieb);
        if (zeuge && spur is not null)
        {
            _w.Justiz.BeweisGeben(a.Ziel, spur);
            oeffentlich += $" Ein Zeuge hat Leute von {a.Dieb.Inhaber} erkannt!";
        }
        VorfallEintragen(a, b, erfolg, betrag, zeuge, zeuge && spur is not null ? a.Ziel : null, opferName);
        // Art und Wichtigkeit der öffentlichen Nachricht: ein gelungener Brand und ein Einbruch mit Beute hoch, sonst normal
        var art = a.Art switch
        {
            Diebesstueck.Einbruch => Meldungsart.Diebstahl,
            Diebesstueck.Brandstiftung => Meldungsart.Feuer,
            _ => Meldungsart.Sonstiges,
        };
        var wichtigkeit = art == Meldungsart.Sonstiges ? Meldungswichtigkeit.Gering
            : erfolg && (betrag > 0 || art == Meldungsart.Feuer) ? Meldung.Vorgabe(art) : Meldungswichtigkeit.Normal;
        _w.Gauner.Melden(null, oeffentlich, art, a.Ziel, b, wichtigkeit: wichtigkeit);
    }

    /// <summary>Eine Tat der eigenen Leute in die Liste der Vorfälle schreiben (liest nur, würfelt nichts).</summary>
    private void VorfallEintragen(Diebesauftrag a, Betrieb? b, bool erfolg, double wert, bool zeuge, Konto? beweis, string? opferName = null)
    {
        var (art, ort) = a.Art switch
        {
            Diebesstueck.Einbruch => (Vorfallart.Einbruch, Vorfallort.Betrieb),
            Diebesstueck.Brandstiftung => (Vorfallart.Brandanschlag, Vorfallort.Betrieb),
            Diebesstueck.Entfuehrung => (Vorfallart.Entfuehrung, Vorfallort.Wohnhaus),
            _ => (Vorfallart.Auskundschaften, Vorfallort.Wohnhaus),
        };
        var (versteck, taeter) = Taeter(a);
        _w.Gauner.Vorfaelle.Eintragen(new Vorfall
        {
            Art = art, Ort = ort, Erfolg = erfolg, Wert = erfolg ? wert : 0, Versuch = _versuch,
            Ziel = b?.Name ?? Unterwelt.WohnhausVon(a.Ziel),
            Taeterhaus = a.Dieb, Taeterbetrieb = versteck?.Name, TaeterArbeiter = taeter?.Nummer, TaeterName = taeter?.Name,
            Opfer = a.Ziel, Betrieb = b?.Name, OpferName = opferName,
            Zeuge = zeuge, Beweis = beweis, Waechter = b?.Waechter ?? a.Ziel.Hauswaechter,
        }, stundenende: true);
    }

    // ── Jahresende ──────────────────────────────────────────────────────────

    /// <summary>Forderungen gelten bis zum Ende des Folgejahres – danach heißt Schweigen Nein. Neues Diebesbuch.</summary>
    internal void Jahresende()
    {
        if (!IstAktiv) return;
        foreach (var brief in _briefe.Where(b => b.Jahr < _w.Jahr - 1).ToList())
        {
            _briefe.Remove(brief);
            _w.Gauner.Melden(null, $"{brief.Opfer.Inhaber} hat auf die {brief.Art.Name()}forderung von {brief.Dieb.Inhaber} nicht geantwortet – das gilt als Nein.");
            Ablehnen(brief);
        }
        _vorjahr.Clear();
        foreach (var (k, buch) in _diesesJahr) _vorjahr[k] = buch;
        _diesesJahr.Clear();
    }

    private static string Prozent(double x) => $"{Zahlenformat.Ganz(x * 100)} %";

    // ── Speichern ───────────────────────────────────────────────────────────

    internal DiebeStand Sichern(Func<Konto, int> nr) => new()
    {
        ZufallWuerfe = _zufall.Wuerfe,
        Auftraege = _auftraege.Select((a, i) => new DiebesauftragStand
        {
            Dieb = nr(a.Dieb), Ziel = nr(a.Ziel), Art = a.Art, Betrieb = a.Betrieb, Person = a.Person, Betrag = a.Betrag,
            Erfolgreich = i < _erfolgreich.Count && _erfolgreich[i],
        }).ToList(),
        Erledigt = _erledigt.Count == 0 ? null : _erledigt.OrderBy(x => nr(x.Key)).ToDictionary(x => nr(x.Key).ToString(), x => x.Value),
        Briefe = _briefe.Select(b => new DiebesbriefStand
        {
            Art = b.Art, Dieb = nr(b.Dieb), Opfer = nr(b.Opfer), Betrag = b.Betrag, Jahr = b.Jahr, Geisel = b.Geisel,
        }).ToList(),
        DiesesJahr = _diesesJahr.OrderBy(x => nr(x.Key)).ToDictionary(x => nr(x.Key).ToString(), x => x.Value),
        Vorjahr = _vorjahr.OrderBy(x => nr(x.Key)).ToDictionary(x => nr(x.Key).ToString(), x => x.Value),
    };

    internal void Wiederherstellen(DiebeStand s, IReadOnlyList<Konto> k)
    {
        _zufall = new Zufallsquelle(_zufall.Startwert, s.ZufallWuerfe);
        _auftraege.Clear();
        _auftraege.AddRange(s.Auftraege.Select(a => new Diebesauftrag(k[a.Dieb], k[a.Ziel], a.Art, a.Betrieb, a.Person, a.Betrag)));
        _erfolgreich.Clear();
        _erfolgreich.AddRange(s.Auftraege.Select(a => a.Erfolgreich));
        _erledigt.Clear();
        if (s.Erledigt is not null)
            foreach (var (nr, anzahl) in s.Erledigt) _erledigt[k[int.Parse(nr)]] = anzahl;
        _briefe.Clear();
        _briefe.AddRange(s.Briefe.Select(b => new Diebesbrief(b.Art, k[b.Dieb], k[b.Opfer], b.Betrag, b.Jahr, b.Geisel)));
        foreach (var (nr, buch) in s.DiesesJahr) _diesesJahr[k[int.Parse(nr)]] = buch;
        foreach (var (nr, buch) in s.Vorjahr) _vorjahr[k[int.Parse(nr)]] = buch;
    }
}
