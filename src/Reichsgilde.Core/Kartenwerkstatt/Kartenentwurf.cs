using System.Text.Json;
using System.Text.Json.Nodes;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Partie;

namespace Reichsgilde.Core.Kartenwerkstatt;

// ═════════════════════════════════════════════════════════════════════════════
//  Die Karte, wie die Kartenwerkstatt (Level-Editor) sie bearbeitet
//
//  Die Stadtkarte (Bauen/Stadtkarte.cs) ist zum Spielen da: fest, geprüft, im Spielstand. Der Kartenentwurf ist zum Bearbeiten da:
//  veränderbar, darf Fehler enthalten (die Prüfung zeigt sie), und er hält ALLES aus der Datei – auch Felder, die weder Kern noch
//  Darstellung lesen (vorlage, fiktion, vorkommen, probeplan …). Gespeichert ergibt er dieselbe Datei wieder (Kartenschreiber).
//
//  Bearbeitbar sind die Gebäude (Schritt 1), die Wege, Bauzonen, Naturflächen und einzelnen Pflanzen (Schritt 2, EntwurfTeile.cs und
//  Kartenentwurf.Wege.cs, Kartenentwurf.Flaechen.cs), die Mauern mit Toren und die Startbelegung (Schritt 3, Kartenentwurf.Mauern.cs und
//  Kartenentwurf.Start.cs), Größe, Randstreifen, Kamera-Start und Felder (Schritt 5a, EntwurfKopf, EntwurfFeld und Kartenentwurf.Rand.cs) und das
//  Gelände (Schritt 5b, Höhenraster mit Pinseln, Kartenentwurf.Gelaende.cs) und das Wasser (Schritt 5c: Flüsse, Seen, Fährstellen,
//  Kartenentwurf.Wasser.cs) und die Felsstücke (Felspinsel F3: Streuen, Stempeln, Radieren, Grundgestein, Kartenentwurf.Felsen.cs).
//  Alles Übrige (die alte Liste gelaende, Häfen aus Format 1 …) liegt als JSON im Entwurf und wird für die Prüfung einmal in die Typen der
//  Stadtkarte gelesen.
//  Geändert wird nur über Befehle (Setzen, Verschieben, Drehen …), damit Rückgängig und Wiederholen immer stimmen.
// ═════════════════════════════════════════════════════════════════════════════

/// <summary>Ein Gebäude im Entwurf: dieselben Felder wie <see cref="Kartengebaeude"/>, aber veränderbar (nur über die Befehle des Entwurfs).</summary>
public sealed class EntwurfGebaeude : EntwurfTeil
{
    public override Kartenteil Teil => Kartenteil.Gebaeude;
    public override string Bezeichnung => Name;

    /// <summary>Eindeutig in der Karte. Spielstände und <c>start</c> verweisen darauf – die Werkstatt ändert sie nicht.</summary>
    public string Kennung { get; internal set; } = "";

    /// <summary>Kennung des Bausteins im Gebäudekatalog.</summary>
    public string Katalog { get; internal set; } = "";

    public string Name { get; internal set; } = "";

    /// <summary>Mitte der Grundfläche (inklusive Vorplatz), Meter.</summary>
    public double X { get; internal set; }

    public double Z { get; internal set; }

    /// <summary>Grad wie Godot <c>Rotation.Y</c>: 0 = Vorderseite nach Süden (+z), 90 = Osten.</summary>
    public double Drehung { get; internal set; }

    public double Massstab { get; internal set; } = 1;
    public string? Betrieb { get; internal set; }
    public Lage? Lage { get; internal set; }
    public string? Konfession { get; internal set; }

    /// <summary>Marktplatz mit Ringfahrbahn: Fassung der Vorlage (null bei allen anderen).</summary>
    public int? Vorlage { get; internal set; }

    /// <summary>Marktplatz mit Ringfahrbahn: seine Anschlüsse, in Weltkoordinaten (null bei allen anderen).</summary>
    public IReadOnlyList<Marktanschluss>? Anschluesse => _anschluesse;
    private List<Marktanschluss>? _anschluesse;

    internal void AnschluesseSetzen(IEnumerable<Marktanschluss>? anschluesse) => _anschluesse = anschluesse?.ToList();

    /// <summary>Setzt Mitte und Drehung; die Anschlüsse eines Marktplatzes mit Ringfahrbahn wandern und drehen mit (nur Vierteldrehungen).</summary>
    internal void Bewegen(double x, double z, double drehung)
    {
        if (Katalog == Stadtkarte.MarktringKatalog) drehung = Kartenraster.Drehung(Math.Round(drehung / 90) * 90);
        if (_anschluesse is { } a && (x != X || z != Z || drehung != Drehung))
        {
            var versatz = new Marktversatz(X, Z, Drehung, x, z, drehung);
            _anschluesse = a.Select(b => versatz.Versetzt(b, Drehung)).ToList();
        }
        (X, Z, Drehung) = (x, z, drehung);
    }

    /// <summary>Der Baustein aus dem Katalog (null, wenn die Kennung unbekannt ist).</summary>
    public Baustein? Baustein { get; internal set; }

    /// <summary>Die Art des Bausteins oder "".</summary>
    public string Art => Baustein?.Art ?? "";

    public Kartenort Punkt => new(X, Z);

    /// <summary>Felder der Datei, die dieser Leser nicht kennt – sie werden unverändert wieder geschrieben.</summary>
    internal List<KeyValuePair<string, JsonNode?>> Weitere { get; private set; } = new();

    /// <summary>[Breite, Tiefe] der Grundfläche (Baustein mal Maßstab) oder null ohne Baustein bzw. Größe.</summary>
    public (double Breite, double Tiefe)? Groesse =>
        Baustein?.Groesse is { Length: 2 } g ? (g[0] * Massstab, g[1] * Massstab) : null;

    /// <summary>Steht die Vorderseite in einer der vier Himmelsrichtungen?</summary>
    public bool IstRechtwinklig => Math.Abs(Drehung / 90 - Math.Round(Drehung / 90)) < 1e-6;

    /// <summary>Ein Punkt im Gebäude (lokal: x nach rechts, z zur Vorderseite) in Stadtkoordinaten.</summary>
    public Kartenort Lokal(double lx, double lz)
    {
        var d = Kartengeometrie.Dreh(lx, lz, Drehung);
        return new Kartenort(X + d.X, Z + d.Z);
    }

    /// <summary>
    /// Die vier Ecken der gedrehten Grundfläche ab hinten links (für den Umriss in der Darstellung und die Prüfung); leer ohne Größe.
    /// <paramref name="ohneVorplatz"/> lässt die 2 m an der Vorderseite weg (das Haus selbst).
    /// </summary>
    public IReadOnlyList<Kartenort> Ecken(bool ohneVorplatz = false)
    {
        if (Groesse is not var (w, t)) return Array.Empty<Kartenort>();
        var vorn = t / 2 - (ohneVorplatz ? Kartenpruefung.Vorplatz : 0);
        return new[] { Lokal(-w / 2, -t / 2), Lokal(w / 2, -t / 2), Lokal(w / 2, vorn), Lokal(-w / 2, vorn) };
    }

    /// <summary>Werkstattplatz: der Hof (im Vorplatz, 0,5 m hinter der Vorderkante) – dort beginnt der Weg; null ohne Größe.</summary>
    public Kartenort? Hof => Groesse is var (_, t) ? Lokal(0, t / 2 - Kartenpruefung.HofHinterKante) : null;

    /// <summary>Mitte der Vorderkante (Eingang eines Wohnhausplatzes).</summary>
    public Kartenort? Eingang => Groesse is var (_, t) ? Lokal(0, t / 2) : null;

    internal override EntwurfTeil KopieTeil() => Kopie();
    internal override void UebernimmTeil(EntwurfTeil werte) => Uebernimm((EntwurfGebaeude)werte);

    internal override bool GleicheWerte(EntwurfTeil anderer) => anderer is EntwurfGebaeude b && Kennung == b.Kennung && X == b.X && Z == b.Z && Drehung == b.Drehung
        && Name == b.Name && Massstab == b.Massstab && Betrieb == b.Betrieb && Lage == b.Lage && Konfession == b.Konfession && Katalog == b.Katalog
        && Vorlage == b.Vorlage && AnschlussText(_anschluesse) == AnschlussText(b._anschluesse);

    private static string AnschlussText(List<Marktanschluss>? a) => a is null ? "" : Marktversatz.ZuJson(a).ToJsonString();

    internal EntwurfGebaeude Kopie() => new()
    {
        Kennung = Kennung, Katalog = Katalog, Name = Name, X = X, Z = Z, Drehung = Drehung, Massstab = Massstab, Betrieb = Betrieb,
        Lage = Lage, Konfession = Konfession, Baustein = Baustein, Vorlage = Vorlage, _anschluesse = _anschluesse, Weitere = Weitere.Select(e => new KeyValuePair<string, JsonNode?>(e.Key, e.Value?.DeepClone())).ToList(),
    };

    /// <summary>Übernimmt alle Werte (das Objekt bleibt dasselbe, damit die Darstellung es behalten kann).</summary>
    internal void Uebernimm(EntwurfGebaeude o)
    {
        (Kennung, Katalog, Name, X, Z, Drehung, Massstab) = (o.Kennung, o.Katalog, o.Name, o.X, o.Z, o.Drehung, o.Massstab);
        (Betrieb, Lage, Konfession, Baustein) = (o.Betrieb, o.Lage, o.Konfession, o.Baustein);
        (Vorlage, _anschluesse) = (o.Vorlage, o._anschluesse);
        Weitere = o.Weitere.Select(e => new KeyValuePair<string, JsonNode?>(e.Key, e.Value?.DeepClone())).ToList();
    }

    /// <summary>Das Gebäude als Eintrag der Datei (Felder in der Reihenfolge des Werkzeugs, freiwillige nur, wenn gesetzt).</summary>
    internal override JsonObject AlsJson()
    {
        var o = new JsonObject
        {
            ["kennung"] = Kennung, ["katalog"] = Katalog, ["name"] = Name,
            ["punkt"] = new JsonArray(JsonValue.Create(X), JsonValue.Create(Z)), ["drehung"] = Drehung,
        };
        if (Massstab != 1) o["massstab"] = Massstab;
        if (Betrieb is not null) o["betrieb"] = Betrieb;
        if (Lage is { } l) o["lage"] = l.ToString().ToLowerInvariant();
        if (Konfession is not null) o["konfession"] = Konfession;
        if (Vorlage is { } vorlage) o["vorlage"] = vorlage;
        if (_anschluesse is { } anschluesse) o["anschluesse"] = Marktversatz.ZuJson(anschluesse);
        foreach (var (k, v) in Weitere) o[k] = v?.DeepClone();
        return o;
    }

    internal static EntwurfGebaeude AusJson(JsonObject o, int nummer)
    {
        var g = new EntwurfGebaeude();
        foreach (var (k, v) in o)
        {
            try
            {
                switch (k)
                {
                    case "kennung": g.Kennung = v!.GetValue<string>(); break;
                    case "katalog": g.Katalog = v!.GetValue<string>(); break;
                    case "name": g.Name = v!.GetValue<string>(); break;
                    case "punkt": (g.X, g.Z) = (v![0]!.GetValue<double>(), v[1]!.GetValue<double>()); break;
                    case "drehung": g.Drehung = v!.GetValue<double>(); break;
                    case "massstab": g.Massstab = v!.GetValue<double>(); break;
                    case "betrieb": g.Betrieb = v?.GetValue<string>(); break;
                    case "lage": g.Lage = v is null ? null : Enum.Parse<Lage>(v.GetValue<string>(), ignoreCase: true); break;
                    case "konfession": g.Konfession = v?.GetValue<string>(); break;
                    case "vorlage": g.Vorlage = v?.GetValue<int>(); break;
                    case "anschluesse": g._anschluesse = v is null ? null : Marktversatz.AusJson(v); break;
                    default: g.Weitere.Add(new(k, v?.DeepClone())); break;
                }
            }
            catch (Exception ex) when (ex is InvalidOperationException or FormatException or ArgumentException or NullReferenceException or System.Text.Json.JsonException)
            {
                throw new KartenFehler(new[] { $"Gebäude Nr. {nummer} ({g.Kennung}): Das Feld „{k}“ ist nicht lesbar." });
            }
        }
        return g;
    }
}

/// <summary>Was sich am Entwurf geändert hat (für die Darstellung: nur diesen Teil neu zeichnen).</summary>
public enum Aenderungsart
{
    /// <summary>Der Teil ist neu in der Karte (auch: ein Löschen wurde zurückgenommen).</summary>
    Gesetzt,

    /// <summary>Der Teil ist weg (auch: ein Setzen wurde zurückgenommen).</summary>
    Geloescht,

    /// <summary>Punkt, Drehung, Name, Stützpunkte, Ecken … des Teils haben sich geändert (das Objekt bleibt dasselbe).</summary>
    Geaendert,
}

/// <summary>
/// Eine Änderung am Entwurf: welche Art, welcher Teil (Gebäude, Weg, Bauzone, Naturfläche, Pflanze). Ein Befehl kann mehrere Teile ändern
/// (ein Weg rastet am Nachbarn ein, der Pinsel setzt viele Pflanzen) – dann kommt je Teil eine Änderung, alle erst, wenn die Geschichte
/// den Schritt kennt.
/// </summary>
/// <param name="Bereich">Beim Gelände: das Rechteck (Meter), in dem sich Höhen geändert haben – nur dort neu zeichnen. Sonst null.</param>
public readonly record struct Kartenaenderung(Aenderungsart Art, EntwurfTeil Objekt, Kartenrechteck? Bereich = null)
{
    public Kartenteil Teil => Objekt.Teil;

    /// <summary>Das Gebäude – oder null, wenn sich ein anderer Teil geändert hat.</summary>
    public EntwurfGebaeude? Gebaeude => Objekt as EntwurfGebaeude;

    public EntwurfWeg? Weg => Objekt as EntwurfWeg;
    public EntwurfBauzone? Bauzone => Objekt as EntwurfBauzone;
    public EntwurfNaturflaeche? Naturflaeche => Objekt as EntwurfNaturflaeche;
    public EntwurfPflanze? Pflanze => Objekt as EntwurfPflanze;
    public EntwurfMauer? Mauer => Objekt as EntwurfMauer;
    public EntwurfStart? Start => Objekt as EntwurfStart;
    public EntwurfFeld? Feld => Objekt as EntwurfFeld;
    public EntwurfKopf? Kopf => Objekt as EntwurfKopf;
    public EntwurfGelaende? Gelaende => Objekt as EntwurfGelaende;
    public EntwurfFluss? Fluss => Objekt as EntwurfFluss;
    public EntwurfSee? See => Objekt as EntwurfSee;
    public EntwurfFaehre? Faehre => Objekt as EntwurfFaehre;
}

/// <summary>Ein Fundort eines Rohstoffbetriebs (<c>vorkommen</c> der Datei; nur das Werkzeug und die Prüfung lesen ihn).</summary>
public sealed record Kartenvorkommen(string Kennung, string Betrieb, Kartenort Punkt);

/// <summary>Ein Platz des Probeplans (<c>probeplan</c> der Greybox): ein Gebäude, das zur Probe in eine Bauzone passen muss.</summary>
public sealed record Probeplatz(string Art, string Zone, Kartenort Punkt, double Breite, double Tiefe, double Drehung);

/// <summary>
/// Die bearbeitbare Karte der Kartenwerkstatt. Entsteht aus dem JSON-Text einer Kartendatei (<see cref="AusJson"/>) oder neu und leer
/// (<see cref="Neu"/>), wird nur über die Befehle geändert (<see cref="Setzen"/>, <see cref="Verschieben"/>, <see cref="Drehen"/>,
/// <see cref="Loeschen"/>, <see cref="Umbenennen"/> …, jeweils mit <see cref="Rueckgaengig"/> und <see cref="Wiederholen"/>) und
/// mit <see cref="ZuJson"/> wieder geschrieben. Kennt Godot nicht.
/// </summary>
public sealed partial class Kartenentwurf
{
    /// <summary>Alle Felder der Datei in ihrer Reihenfolge; unter „gebaeude“ stehen die Gebäude erst beim Schreiben (<see cref="ZuJson"/>).</summary>
    private readonly JsonObject _daten;

    private readonly List<EntwurfGebaeude> _gebaeude;
    private readonly List<EntwurfWeg> _wege;
    private readonly List<EntwurfBauzone> _bauzonen;
    private readonly List<EntwurfNaturflaeche> _naturflaechen;
    private readonly List<EntwurfPflanze> _pflanzen;
    private readonly List<EntwurfMauer> _mauern;
    private readonly EntwurfStart _start;
    private readonly List<EntwurfFeld> _felder;
    private readonly EntwurfKopf _kopf;

    /// <summary>Flüsse (<see cref="EntwurfFluss"/>) und Seen (<see cref="EntwurfSee"/>) in der Reihenfolge von <c>wasser</c>; Fährstellen (<c>uebergaenge</c>).</summary>
    private readonly List<EntwurfTeil> _gewaesser;
    private readonly List<EntwurfFaehre> _faehren;

    /// <summary>Die Felsstücke (<c>felsen.stuecke</c>) und das Grundgestein (<c>felsen.grundgestein</c>), Kartenentwurf.Felsen.cs.</summary>
    private readonly List<EntwurfFels> _felsen;
    private readonly EntwurfGrundgestein _grundgestein;

    /// <summary>Lage-Gebiete (<c>lagen</c>) und Restflächen (<c>restflaechen</c>) der Bauzonen aus dem Raster, Kartenentwurf.Raster.cs.</summary>
    private readonly EntwurfRasterzonen _rasterzonen;

    /// <summary>Das Höhenraster (Feld <c>hoehen</c>) und das Gelände mit dem Bett der Wege und Mauern (Kartenentwurf.Gelaende.cs).</summary>
    private readonly Hoehenraster _hoehen;
    private readonly Gelaendeform _gelaende;
    private readonly EntwurfGelaende _gelaendeTeil = new();

    /// <summary>Die Bodentexturen (Feld <c>boden</c>, Kartenentwurf.Boden.cs).</summary>
    private readonly Bodenraster _boden;
    private readonly EntwurfBoden _bodenTeil = new();

    /// <summary>Änderungen des laufenden Befehls – gemeldet erst, wenn die Geschichte den Schritt kennt (<see cref="MeldungenAusloesen"/>).</summary>
    private readonly List<Kartenaenderung> _ausstehend = new();

    /// <summary>Die übrigen Teile der Karte in den Typen der Stadtkarte (für Prüfung und Darstellung), gelesen beim Öffnen.</summary>
    private readonly Stadtkarte _teile;

    private List<Befund>? _befunde;

    public Gebaeudekatalog Katalog { get; }

    /// <summary>Rückgängig und Wiederholen (höchstens <see cref="Kartengeschichte.Grenze"/> Schritte).</summary>
    public Kartengeschichte Geschichte { get; }

    /// <summary>Welche Regeln die Prüfung anlegt – nach der Kennung der Karte (<see cref="Pruefregeln.Fuer"/>), änderbar.</summary>
    public Pruefregeln Regeln { get; set; }

    /// <summary>
    /// Nach jedem Befehl, jedem Rückgängig und jedem Wiederholen: welcher Teil sich wie geändert hat. Kommt erst, wenn die Geschichte den
    /// Schritt kennt – <see cref="Kartengeschichte.KannRueckgaengig"/> und <see cref="Kartengeschichte.IstGeaendert"/> sind schon neu.
    /// </summary>
    public event Action<Kartenaenderung>? Geaendert;

    private Kartenentwurf(JsonObject daten, List<EntwurfGebaeude> gebaeude, Stadtkarte teile, Gebaeudekatalog katalog,
        List<EntwurfWeg> wege, List<EntwurfBauzone> bauzonen, List<EntwurfNaturflaeche> naturflaechen, List<EntwurfPflanze> pflanzen,
        List<EntwurfMauer> mauern, EntwurfStart start, List<EntwurfFeld> felder, Hoehenraster hoehen, List<EntwurfTeil> gewaesser, List<EntwurfFaehre> faehren,
        Bodenraster boden, List<EntwurfFels> felsen, string? grundgestein, EntwurfRasterzonen? rasterzonen = null)
    {
        _rasterzonen = rasterzonen ?? new EntwurfRasterzonen();
        (_daten, _gebaeude, _teile, Katalog) = (daten, gebaeude, teile, katalog);
        (_felsen, _grundgestein) = (felsen, new EntwurfGrundgestein { Gestein = grundgestein });
        (_gewaesser, _faehren) = (gewaesser, faehren);
        (_hoehen, _boden) = (hoehen, boden);
        _gelaende = new Gelaendeform(hoehen, Bettlinien, () => Wasser, Kaimauern, Bauflaechen);
        (_wege, _bauzonen, _naturflaechen, _pflanzen, _mauern, _start, _felder) = (wege, bauzonen, naturflaechen, pflanzen, mauern, start, felder);
        foreach (var g in _gebaeude) g.Baustein = katalog.Finde(g.Katalog);
        foreach (var p in _pflanzen) p.Baustein = katalog.Finde(p.Katalog);
        Geschichte = new Kartengeschichte(this);
        Regeln = Pruefregeln.Fuer(Kennung);
        _kopf = KopfAus(teile);
        // P4a: Stücke mit eigenem Hang – die wirksame Höhe gleich beim Öffnen (Kartenentwurf.Felsschicht.cs)
        if (_felsen.Any(f => f.Hang))
        {
            SchichtVormerken();
            SchichtAuffrischen(melden: false);
        }
    }

    /// <summary>
    /// Der Kopf aus der Datei: Größe, Mitte und Rand, wie sie dort stehen; ohne Größe (Karten vor Schritt 5a) aus dem Inhalt abgeleitet
    /// (<see cref="Kartengrenzen.Ableiten"/>) – geschrieben wird sie dann erst, wenn sie jemand setzt.
    /// </summary>
    private EntwurfKopf KopfAus(Stadtkarte teile)
    {
        var kopf = new EntwurfKopf { Spielbar = teile.Spielbar, Kamera = teile.Kamera, Vorlage = _daten["kamera"]?.DeepClone() as JsonObject };
        if (teile.Rand is { } r && r > 0) (kopf.Randbreite, kopf.RandInDatei) = (r, true);
        if (teile.Mitte is { Length: 2 } m) (kopf.Mitte, kopf.MitteInDatei) = (new Kartenort(m[0], m[1]), true);
        if (teile.Groesse is { Length: 2 } g)
        {
            (kopf.Breite, kopf.Tiefe, kopf.GroesseInDatei) = (g[0], g[1], true);
            return kopf;
        }
        var (spiel, rest) = InhaltFuerGrenzen(kopf.Kamera);
        var abgeleitet = Kartengrenzen.Ableiten(spiel, rest, kopf.Randbreite);
        (kopf.Breite, kopf.Tiefe, kopf.Mitte) = (abgeleitet.Breite, abgeleitet.Tiefe, abgeleitet.Mitte);
        return kopf;
    }

    /// <summary>
    /// Was ins Spielfeld gehört (Gebäude, Mauern mit Toren, Bauzonen, Vorkommen, Häfen, Übergänge, der Kamera-Start) und was auch im Rand
    /// liegen darf (Wege, Natur, Felder, Pflanzen, Wasser, Gelände) – als Punkte, für <see cref="Kartengrenzen.Ableiten"/>.
    /// </summary>
    private (List<Kartenort> Spiel, List<Kartenort> Uebriges) InhaltFuerGrenzen(Kartenkamera? kamera)
    {
        static IEnumerable<Kartenort> Orte(IEnumerable<double[]>? p) => EntwurfTeil.Orte(p);
        var spiel = _gebaeude.SelectMany(g => g.Ecken() is { Count: > 0 } e ? e : new[] { g.Punkt })
            .Concat(_mauern.SelectMany(m => m.Ecken.Concat(m.Tore.Select(t => t.Punkt)))).Concat(_bauzonen.SelectMany(z => z.Ecken))
            .Concat(Vorkommen.Select(v => v.Punkt))
            .Concat(_teile.Haefen.SelectMany(h => Orte(h.Kante).Concat(Orte(h.Anleger)).Concat(Orte(h.Kran is null ? null : new[] { h.Kran }))))
            .Concat(_faehren.SelectMany(u => new[] { u.Von, u.Bis })).Concat(Orte(kamera is null ? null : new[] { kamera.Punkt }))
            .ToList();
        var rest = _wege.SelectMany(w => w.Verlauf).Concat(_naturflaechen.SelectMany(n => n.Ecken)).Concat(_felder.SelectMany(f => f.Ecken))
            .Concat(_pflanzen.Select(p => p.Punkt)).Concat(_felsen.Select(f => f.Punkt))
            .Concat(_gewaesser.SelectMany(g => g is EntwurfFluss f ? f.Punkte : ((EntwurfSee)g).Ecken)).Concat(_teile.Gelaende.SelectMany(x => Orte(x.Flaeche)))
            .ToList();
        return (spiel, rest);
    }

    // ── Kopf der Karte ───────────────────────────────────────────────────────

    public string Kennung => Text("kennung");

    /// <summary>Anzeigename der Stadt (Feld <c>stadt</c>).</summary>
    public string Stadt => Text("stadt");

    public double Raster => _teile.Raster;

    /// <summary>
    /// Größe des Spielfelds [Breite in x, Tiefe in z] um seine Mitte (Feld <c>groesse</c>). Seit Schritt 5a hat jede Karte eine: Fehlt sie in der
    /// Datei, ist sie aus dem Inhalt abgeleitet (<see cref="EntwurfKopf.GroesseInDatei"/> ist dann false). Nie null.
    /// </summary>
    public (double Breite, double Tiefe)? Groesse => (_kopf.Breite, _kopf.Tiefe);

    /// <summary>Größe, Mitte, Randbreite und Kamera-Start als Teil (für Rückgängig und die Meldung <see cref="Kartenteil.Kopf"/>).</summary>
    public EntwurfKopf Kopf => _kopf;

    /// <summary>Spielfeld, Randstreifen und Kamera-Grenzen (<see cref="Bauen.Kartengrenzen"/>) – nach jeder Änderung des Kopfes neu.</summary>
    public Kartengrenzen Kartengrenzen => _kopf.Grenzen;

    // ── Inhalt ───────────────────────────────────────────────────────────────

    /// <summary>Die Gebäude in der Reihenfolge der Datei (die Reihenfolge zählt bei Einwohnerplätzen).</summary>
    public IReadOnlyList<EntwurfGebaeude> Gebaeude => _gebaeude;

    /// <summary>Die Wege in der Reihenfolge der Datei.</summary>
    public IReadOnlyList<EntwurfWeg> Wege => _wege;

    public IReadOnlyList<EntwurfBauzone> Bauzonen => _bauzonen;

    /// <summary>Die Wald- und Streuflächen (<c>natur.flaechen</c>).</summary>
    public IReadOnlyList<EntwurfNaturflaeche> Naturflaechen => _naturflaechen;

    /// <summary>Die einzeln gesetzten Pflanzen (<c>natur.pflanzen</c>).</summary>
    public IReadOnlyList<EntwurfPflanze> Pflanzen => _pflanzen;

    /// <summary>Die Feldflächen (<c>natur.felder</c>, seit Schritt 5a).</summary>
    public IReadOnlyList<EntwurfFeld> Felder => _felder;

    public IReadOnlyList<Gelaende> Gelaende => _teile.Gelaende;

    /// <summary>Häfen im alten Format (Kaimauer, Anleger, Kran; nur Köln). Neue Häfen sind Gebäude aus dem Katalog („hafenplatz“).</summary>
    public IReadOnlyList<Hafen> Haefen => _teile.Haefen;
    /// <summary>Der Blick beim Start (Feld <c>kamera</c>) – oder null.</summary>
    public Kartenkamera? Kamera => _kopf.Kamera;
    public IReadOnlyList<Kartenvorkommen> Vorkommen => _vorkommen ??= LiesVorkommen();
    public IReadOnlyList<Probeplatz> Probeplan => _probeplan ??= LiesProbeplan();

    /// <summary>Der Text <c>vorlage</c> (wonach die Karte entstanden ist) oder "".</summary>
    public string Vorlage => Text("vorlage");

    /// <summary>Die Abweichungen von der Vorlage (<c>fiktion</c>).</summary>
    public IReadOnlyList<string> Fiktion => (_daten["fiktion"] as JsonArray ?? new JsonArray()).Select(f => (string?)f ?? "").ToList();

    private List<Kartenvorkommen>? _vorkommen;
    private List<Probeplatz>? _probeplan;

    /// <summary>Das Gebäude mit dieser Kennung – oder null.</summary>
    public EntwurfGebaeude? GebaeudeMit(string? kennung) => kennung is null ? null : _gebaeude.FirstOrDefault(g => g.Kennung == kennung);

    /// <summary>
    /// Die Befunde der vollen Prüfung (<see cref="Kartenpruefung.Pruefen"/>) – nach jeder Änderung neu, sonst aus dem Zwischenspeicher.
    /// Die Darstellung liest sie nach <see cref="Geaendert"/>.
    /// </summary>
    public IReadOnlyList<Befund> Befunde => _befunde ??= Kartenpruefung.Pruefen(this);

    /// <summary>Stehen die <see cref="Befunde"/> schon fertig (aus dem Zwischenspeicher, ohne Rechnen)?</summary>
    public bool BefundeBereit => _befunde is not null;

    private IEnumerator<bool>? _befundeLauf;
    private List<Befund>? _befundeTeil;

    /// <summary>
    /// Rechnet die <see cref="Befunde"/> ein Stück weiter (die Darstellung verteilt die Prüfung so auf mehrere Bilder, Köln: ein Aufruf einige ms statt
    /// bis 120 ms am Stück) und sagt, ob sie jetzt bereit sind. Ändert sich der Entwurf zwischen zwei Schritten, fängt sie von vorn an. Das Ergebnis ist
    /// dasselbe wie das von <see cref="Kartenpruefung.Pruefen"/> (Test <c>BefundeSchrittweiseTests</c>).
    /// </summary>
    public bool BefundeSchritt()
    {
        if (_befunde is not null) return true;
        if (_befundeLauf is null)
        {
            _befundeTeil = new List<Befund>();
            _befundeLauf = Kartenpruefung.PruefenInSchritten(this, _befundeTeil, teil => BefundeTeil = teil);
        }
        try
        {
            if (_befundeLauf.MoveNext() && _befundeLauf.Current)
            {
                (_befunde, _befundeLauf, _befundeTeil) = (_befundeTeil, null, null);
                return true;
            }
        }
        catch
        {
            (_befundeLauf, _befundeTeil) = (null, null); // ein Lauf nach einer Ausnahme ist tot: nicht für immer „noch nicht fertig“ melden
            throw;
        }
        return false;
    }

    /// <summary>An welchem Teil der Prüfung der letzte <see cref="BefundeSchritt"/> gerechnet hat (für Messungen, z. B. „Wasser“); null vor dem ersten.</summary>
    public string? BefundeTeil { get; private set; }

    /// <summary>Die Befunde gelten nicht mehr: auch ein halb gerechneter Lauf (<see cref="BefundeSchritt"/>) fängt neu an.</summary>
    private void BefundeVerwerfen() => (_befunde, _befundeLauf, _befundeTeil) = (null, null, null);

    /// <summary>
    /// Die Kapazitätsprüfung dieses Entwurfs (<see cref="Kapazitaetspruefung"/>) – aus dem Zwischenspeicher, bis sich ein Gebäude, ein Weg oder
    /// eine Bauzone ändert (davon und – über die Startgebäude an den Fronten, <see cref="Startfrontrechnung"/> – von den Mauern hängt sie ab; in Köln 5–10 ms,
    /// dazu nach jeder solchen Änderung die Fronten: 28–50 ms, in den ersten Läufen eines Prozesses 250–430 ms). Neu gerechnet wird mit dem Vorrat des letzten Laufs (<see cref="Abstandsvorrat"/>:
    /// die Abstände zur Straße nur in der Nähe geänderter Wege); die volle Prüfung rechnet sie in Häppchen (<see cref="KapazitaetSchritte"/>), wer sie
    /// hier fragt, bekommt den Rest in einem Zug.
    /// </summary>
    public Kapazitaet Kapazitaetsrechnung(Schwere schwere = Schwere.Fehler)
    {
        foreach (var _ in KapazitaetSchritte(schwere)) { }
        return _kapazitaet!.Value.Ergebnis;
    }

    /// <summary>
    /// Rechnet die <see cref="Kapazitaetsrechnung"/> in Häppchen (jedes Element ein Stück, sein Wert der Name des Teils); ist sie fertig oder steht sie im
    /// Zwischenspeicher, endet die Folge. Ein halber Lauf bleibt über Änderungen erhalten, die die Kapazität nicht betreffen (Boden, Gelände, Natur …);
    /// eine an Gebäuden, Wegen oder Bauzonen verwirft ihn (<see cref="Vormerken"/>).
    /// </summary>
    internal IEnumerable<string> KapazitaetSchritte(Schwere schwere)
    {
        while (_kapazitaet is not { } k || k.Schwere != schwere)
        {
            if (_kapazitaetLauf is null || _kapazitaetLaufSchwere != schwere)
            {
                var lauf = Kapazitaetspruefung.Schritte(this, schwere, _kapazitaetVorrat, (ergebnis, vorrat) =>
                {
                    _kapazitaet = (schwere, ergebnis);
                    _kapazitaetVorrat = vorrat;
                }).GetEnumerator();
                (_kapazitaetLauf, _kapazitaetLaufSchwere) = (lauf, schwere);
            }
            bool weiter;
            try
            {
                weiter = _kapazitaetLauf.MoveNext();
            }
            catch
            {
                _kapazitaetLauf = null; // nach einer Ausnahme ist der Lauf tot
                throw;
            }
            if (!weiter)
            {
                _kapazitaetLauf = null;
                yield break;
            }
            yield return _kapazitaetLauf.Current;
        }
    }

    private (Schwere Schwere, Kapazitaet Ergebnis)? _kapazitaet;

    /// <summary>Ein angefangener Lauf der Kapazitätsprüfung (<see cref="KapazitaetSchritte"/>) und mit welcher Schwere er rechnet.</summary>
    private IEnumerator<string>? _kapazitaetLauf;

    private Schwere _kapazitaetLaufSchwere;

    /// <summary>Raster und Abstände des letzten fertigen Laufs (<see cref="Abstandsvorrat"/>) – bleibt über Änderungen; der nächste Lauf vergleicht.</summary>
    private Abstandsvorrat? _kapazitaetVorrat;

    /// <summary>Für Tests: Raster und Abstände des letzten fertigen Laufs der Kapazitätsprüfung.</summary>
    internal Abstandsvorrat? KapazitaetVorrat => _kapazitaetVorrat;

    /// <summary>
    /// Die Karrenwege der Startbetriebe zum Markt (<see cref="Startwegpruefung"/>, für die Fairness der Startgrundstücke) – aus dem
    /// Zwischenspeicher, bis sich ein Platz der Startbelegung, ein Marktplatz oder die Startbelegung ändert (dann die Wege: in Köln etwa ein
    /// Zehntel bis ein Viertel der übrigen Prüfung) bzw. ein Weg, ein Gewässer oder eine Fähre (dann auch Karte und Karrennetz, in Köln etwa noch
    /// einmal so lange wie die übrige Prüfung). Andere Gebäude und Geländestriche rechnen nichts neu (die Länge hängt nicht an der Höhe, nur die
    /// Steigung, die hier nicht zählt). Ließ sich die Karte nicht laden, versucht es die nächste Änderung jeder Art wieder. Nach einer Änderung an
    /// Startbelegung oder Gebäuden prüft eine <see cref="LadeprobeSchritte">Ladeprobe</see>, ob die Karte noch lädt (sonst kein Netz, keine Wege).
    /// </summary>
    public IReadOnlyList<Startweg> Startwegrechnung()
    {
        foreach (var _ in StartwegSchritte()) { }
        return _startwege!;
    }

    /// <summary>
    /// Rechnet die <see cref="Startwegrechnung"/> in Häppchen (jedes Element ein Stück, sein Wert der Name des Teils): Karte schreiben und lesen, ihr
    /// Gelände, der Wasserplan, das Karrennetz (alles nur, wenn das Netz neu muss) und je Startbetrieb ein Weg. Steht sie im Zwischenspeicher, endet die
    /// Folge sofort. Ein halber Lauf bleibt über Änderungen erhalten, die Netz bzw. Wege nicht betreffen (<see cref="StartwegeVormerken"/>); dieselben
    /// Wege wie in einem Zug, denn jeder Teil rechnet wie vorher.
    /// </summary>
    internal IEnumerable<string> StartwegSchritte()
    {
        while (true)
        {
            foreach (var t in LadeprobeSchritte()) yield return t;
            if (_startwege is not null) yield break;
            _startwegLauf ??= StartwegLauf().GetEnumerator();
            bool weiter;
            try
            {
                weiter = _startwegLauf.MoveNext();
            }
            catch
            {
                _startwegLauf = null; // nach einer Ausnahme ist der Lauf tot
                throw;
            }
            if (!weiter)
            {
                _startwegLauf = null;
                continue; // der Lauf hat die Wege gesetzt – noch eine Ladeprobe, falls eine Änderung in ihn fiel
            }
            yield return _startwegLauf.Current;
        }
    }

    /// <summary>Ein Lauf der Startwege: die Plätze merken, das Netz (falls nötig) und je Startbetrieb den Weg.</summary>
    private IEnumerable<string> StartwegLauf()
    {
        var start = Start.AlsStartbelegung();
        var kennungen = start.Haeuser.SelectMany(h => h.Betriebe.Select(b => b.Platz)).Concat((start.Umland ?? new List<Startbetrieb>()).Select(b => b.Platz))
            .Where(p => p != "").ToHashSet(StringComparer.Ordinal);
        _startplaetze = (kennungen, kennungen.Select(GebaeudeMit).OfType<EntwurfGebaeude>().ToHashSet(ReferenceEqualityComparer.Instance));
        foreach (var t in StartnetzSchritte()) yield return t;
        var liste = new List<Startweg>();
        if (_startnetz is var (karte, netz))
            foreach (var _ in Startwegpruefung.Schritte(this, karte, netz, liste)) yield return "Startwege: Wege der Startbetriebe";
        _startwege = liste;
    }

    private IReadOnlyList<Startweg>? _startwege;

    /// <summary>Ein angefangener Lauf der Startwege bzw. ihres Netzes (<see cref="StartwegSchritte"/>).</summary>
    private IEnumerator<string>? _startwegLauf, _startnetzLauf;

    /// <summary>Die Plätze der letzten Startweg-Rechnung (Kennungen und Gebäude): Nur ihre Änderung (oder die eines Marktplatzes) rechnet die Wege neu.</summary>
    private (HashSet<string> Kennungen, HashSet<object> Gebaeude)? _startplaetze;

    /// <summary>Karte und Karrennetz für die Startwege (null, wenn die Karte sich nicht laden lässt oder keinen Marktplatz hat).</summary>
    internal (Stadtkarte Karte, Karrennetz Netz)? Startnetz()
    {
        do
        {
            foreach (var _ in StartnetzSchritte()) { }
            foreach (var _ in LadeprobeSchritte()) { }
        } while (!_startnetzGerechnet); // die Probe kann das Netz neu anstoßen
        return _startnetz;
    }

    /// <summary>
    /// Steht eine Ladeprobe an (<see cref="StartwegeVormerken"/>: Startbelegung oder ein Gebäude geändert, das Netz blieb), schreibt sie die Karte und
    /// liest sie wie der Leser des Kerns (zwei Häppchen, ohne Gelände und Netz). Lädt sie nicht mehr – etwa weil ein Haus auf einer gelöschten
    /// Hofstelle saß –, gibt es kein Netz und keine Startwege, genau wie beim ersten Laden (Befund 10.11.2026: vorher blieb das alte Netz stehen und
    /// die Werkstatt meldete Startwege, die die frisch geöffnete Karte nicht kennt). Eine Änderung mitten in der Probe fängt sie neu an.
    /// </summary>
    private IEnumerable<string> LadeprobeSchritte()
    {
        // Endete ein Netzlauf ohne Netz (er las eine kaputte Karte), während eine Änderung mitten in ihm die Karte vielleicht reparierte: das Netz
        // noch einmal rechnen statt proben (Befund der Prüfung; liest der neue Lauf wieder eine kaputte Karte, endet er schon beim Lesen)
        if (_ladeprobe && _startnetzGerechnet && _startnetz is null)
            (_ladeprobe, _ladeprobeLauf, _startnetzGerechnet, _startnetzLauf, _startwege, _startplaetze, _startwegLauf) = (false, null, false, null, null, null, null);
        while (_ladeprobe && _startnetzGerechnet && _startnetz is not null)
        {
            _ladeprobeLauf ??= LadeprobeLauf().GetEnumerator();
            if (_ladeprobeLauf.MoveNext()) yield return _ladeprobeLauf.Current;
            else _ladeprobeLauf = null;
        }
    }

    private IEnumerable<string> LadeprobeLauf()
    {
        var ok = true;
        void Fehler() => ok = false;
        string? text = null;
        foreach (var t in Geschuetzt(() => Einmal(() =>
                 {
                     var knoten = ZuJsonKnoten();
                     knoten.Remove("hoehen"); // die Höhen prüft der Leser nicht
                     text = knoten.ToJsonString();
                 }), "Startwege: Ladeprobe schreiben", Fehler))
            yield return t;
        if (ok)
            foreach (var t in Geschuetzt(() => Einmal(() => Stadtkarte.AusJson(text!, Katalog)), "Startwege: Ladeprobe lesen", Fehler))
                yield return t;
        _ladeprobe = false;
        if (!ok) (_startnetz, _startwege, _startplaetze, _startwegLauf) = (null, null, null, null); // gerechnet, aber ohne Netz: die nächste Änderung versucht es wieder
    }

    /// <summary>Steht eine <see cref="LadeprobeSchritte">Ladeprobe</see> an, bzw. ihr angefangener Lauf.</summary>
    private bool _ladeprobe;

    private IEnumerator<string>? _ladeprobeLauf;

    /// <summary>Rechnet das <see cref="Startnetz"/> in Häppchen weiter (oder fängt es an); ist es gerechnet, endet die Folge.</summary>
    private IEnumerable<string> StartnetzSchritte()
    {
        while (!_startnetzGerechnet)
        {
            _startnetzLauf ??= StartnetzLauf().GetEnumerator();
            bool weiter;
            try
            {
                weiter = _startnetzLauf.MoveNext();
            }
            catch (Exception)
            {
                // wie vorher: eine Ausnahme irgendwo beim Netz heißt kein Netz (Befund der Prüfung: sonst blieb ein toter Lauf stehen)
                (_startnetz, _startnetzGerechnet, _startnetzLauf) = (null, true, null);
                yield break;
            }
            if (!weiter)
            {
                _startnetzLauf = null;
                yield break;
            }
            yield return _startnetzLauf.Current;
        }
    }

    /// <summary>
    /// Ein Lauf des Netzes, wie vorher in einem Zug: die Karte, wie sie gespeichert würde (<see cref="ZuStadtkarte"/>, hier aus dem JSON-Baum ohne das
    /// Zeilenformat), ihr Gelände, Wasserplan und Karrennetz. Wirft ein Teil (die Karte lädt nicht), gibt es kein Netz – die Fehler der Karte melden die
    /// übrigen Regeln.
    /// </summary>
    private IEnumerable<string> StartnetzLauf()
    {
        var ok = true;
        void Fehler() => ok = false;
        // die Höhen (die Hälfte der Datei) liest ein eigenes Häppchen: genau so, wie der Leser der Karte sie läse (Text → JSON → Hoehenraster.AusJson)
        string? text = null, hoehen = null;
        foreach (var t in Geschuetzt(() => Einmal(() =>
                 {
                     var knoten = ZuJsonKnoten();
                     if (knoten["hoehen"] is { } h) (hoehen, _) = (h.ToJsonString(), knoten.Remove("hoehen"));
                     text = knoten.ToJsonString();
                 }), "Startwege: Karte schreiben", Fehler))
            yield return t;
        Stadtkarte? karte = null;
        var mitMarkt = false;
        if (ok)
            foreach (var t in Geschuetzt(() => Einmal(() =>
                     {
                         karte = Stadtkarte.AusJson(text!, Katalog);
                         mitMarkt = karte.Marktplaetze.Count > 0;
                     }), "Startwege: Karte lesen", Fehler))
                yield return t;
        if (ok && hoehen is not null)
            foreach (var t in Geschuetzt(() => Einmal(() => karte!.HoehenSetzen(Hoehenraster.AusJson(JsonNode.Parse(hoehen)))), "Startwege: Höhen", Fehler))
                yield return t;
        Karrennetz? netz = null;
        if (ok && mitMarkt)
        {
            // die Folgen erst im Schutz erzeugen: schon karte.Wasserplan rechnet die Verläufe aller Wege (Befund der Prüfung)
            foreach (var t in Geschuetzt(() => karte!.Gelaendeform.Wasser.Schritte(), "Startwege: Gewässer", Fehler)) yield return t;
            if (ok) foreach (var t in Geschuetzt(() => karte!.Gelaendeform.AktualisierenSchritte(), "Startwege: Gelände", Fehler)) yield return t;
            if (ok) foreach (var t in Geschuetzt(() => karte!.Wasserplan.Schritte(), "Startwege: Wasserplan", Fehler)) yield return t;
            if (ok)
                foreach (var t in Geschuetzt(() => Karrennetz.VonInSchritten(karte!, marktlinien: true, alleWege: true, n => netz = n), "Startwege: Karrennetz", Fehler))
                    yield return t;
        }
        (_startnetz, _startnetzGerechnet) = (ok && netz is not null ? (karte!, netz) : null, true);
    }

    /// <summary>Ein Häppchen, das <paramref name="tun"/> ausführt.</summary>
    private static IEnumerable<int> Einmal(Action tun)
    {
        tun();
        yield return 0;
    }

    /// <summary>
    /// Erzeugt die Schritte und läuft sie durch, nach jedem gibt sie <paramref name="teil"/> zurück; eine Ausnahme (auch schon beim Erzeugen) beendet sie
    /// und meldet <paramref name="fehler"/>.
    /// </summary>
    private static IEnumerable<string> Geschuetzt(Func<IEnumerable<int>> schritte, string teil, Action fehler)
    {
        IEnumerator<int>? lauf = null;
        try
        {
            while (true)
            {
                bool weiter;
                try
                {
                    lauf ??= schritte().GetEnumerator();
                    weiter = lauf.MoveNext();
                }
                catch (Exception)
                {
                    fehler();
                    yield break;
                }
                if (!weiter) yield break;
                yield return teil;
            }
        }
        finally
        {
            lauf?.Dispose();
        }
    }

    private (Stadtkarte Karte, Karrennetz Netz)? _startnetz;
    private bool _startnetzGerechnet;

    /// <summary>Verwirft Startwege und Netz, soweit die Änderung sie betrifft (siehe <see cref="Startwegrechnung"/>), samt einem halben Lauf.</summary>
    private void StartwegeVormerken(Kartenaenderung a)
    {
        // Ohne Netz (die Karte ließ sich nicht laden oder hat keinen Marktplatz) kann jede Änderung das beheben – dann neu versuchen (Befund der Prüfung)
        var netzWeg = _startnetzGerechnet && _startnetz is null
                      || a.Teil is Kartenteil.Weg or Kartenteil.Gewaesser or Kartenteil.Faehre
                      || a.Objekt is EntwurfGebaeude { Katalog: Stadtkarte.MarktKatalog or Stadtkarte.MarktringKatalog };
        if (netzWeg) (_startnetz, _startnetzGerechnet, _startnetzLauf, _ladeprobe, _ladeprobeLauf) = (null, false, null, false, null); // das Netz hängt an Wegen, Wasser und Marktplätzen (Marktlinien, Halt); der neue Lauf lädt selbst
        // ob die Karte noch lädt, hängt an Startbelegung und Gebäuden (Plätze, Kennungen, Bausteine, Betriebe) – auch, wenn das Netz gerade halb gerechnet ist
        else if (a.Teil is Kartenteil.Start or Kartenteil.Gebaeude) (_ladeprobe, _ladeprobeLauf) = (true, null);
        if (netzWeg || a.Teil == Kartenteil.Start || _startplaetze is not { } plaetze
            || a.Objekt is EntwurfGebaeude g && (plaetze.Kennungen.Contains(g.Kennung) || plaetze.Gebaeude.Contains(g)))
            (_startwege, _startplaetze, _startwegLauf) = (null, null, null);
    }

    /// <summary>Hat die Karte Fehler (Hinweise zählen nicht)?</summary>
    public bool HatFehler => Befunde.Any(b => b.Schwere == Schwere.Fehler);

    /// <summary>Die Kennungen aller Gebäude mit einem Fehler (rot zeichnen).</summary>
    public IReadOnlySet<string> FehlerhafteGebaeude =>
        Befunde.Where(b => b.Schwere == Schwere.Fehler).SelectMany(b => b.Gebaeude).ToHashSet();

    /// <summary>Das Spielfeld (x0, z0, x1, z1) – ohne den Randstreifen (die ganze Karte: <see cref="Kartengrenzen"/>.Aussen).</summary>
    public (double X0, double Z0, double X1, double Z1) Grenzen()
    {
        var s = Kartengrenzen.Spielfeld;
        return (s.X0, s.Z0, s.X1, s.Z1);
    }

    // ── Öffnen, Neu, Schreiben ───────────────────────────────────────────────

    /// <summary>
    /// Öffnet eine Kartendatei (JSON-Text) zum Bearbeiten. Anders als <see cref="Stadtkarte.AusJson"/> darf sie Regelfehler enthalten –
    /// die zeigt die Prüfung. Nur was sich gar nicht lesen lässt (kein JSON, falsche Typen), wirft.
    /// </summary>
    /// <exception cref="KartenFehler">Wenn der Text kein gültiges JSON ist oder ein Feld den falschen Typ hat.</exception>
    public static Kartenentwurf AusJson(string json, Gebaeudekatalog katalog)
    {
        JsonObject daten;
        try
        {
            daten = JsonNode.Parse(json, documentOptions: new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true })
                as JsonObject ?? throw new KartenFehler(new[] { "Die Datei ist kein JSON-Objekt." });
        }
        catch (JsonException ex)
        {
            throw new KartenFehler(new[] { $"Kein gültiges JSON (Zeile {ex.LineNumber + 1}): {ex.Message}" });
        }

        var gebaeude = new List<EntwurfGebaeude>();
        if (daten["gebaeude"] is JsonArray liste)
            for (var i = 0; i < liste.Count; i++)
                gebaeude.Add(EntwurfGebaeude.AusJson(liste[i] as JsonObject ?? throw new KartenFehler(new[] { $"Gebäude Nr. {i + 1} ist kein Objekt." }), i + 1));
        else if (daten.ContainsKey("gebaeude"))
            throw new KartenFehler(new[] { "gebaeude ist keine Liste." });

        // Wege, Bauzonen und Natur: je Eintrag in den Typen der Stadtkarte gelesen, der Eintrag selbst bleibt als Vorlage fürs Schreiben
        var wege = Teilleser.Liste<Kartenweg>(daten["wege"], "Weg").Select(x => EntwurfWeg.Aus(x.Wert, x.Vorlage)).ToList();
        var bauzonen = Teilleser.Liste<Bauzone>(daten["bauzonen"], "Bauzone").Select(x => EntwurfBauzone.Aus(x.Wert, x.Vorlage)).ToList();
        if (daten["natur"] is not (null or JsonObject)) throw new KartenFehler(new[] { "natur ist kein Objekt." });
        var flaechen = Teilleser.Liste<Naturflaeche>(daten["natur"]?["flaechen"], "Naturfläche").Select(x => EntwurfNaturflaeche.Aus(x.Wert, x.Vorlage)).ToList();
        var pflanzen = Teilleser.Liste<Pflanze>(daten["natur"]?["pflanzen"], "Pflanze").Select(x => EntwurfPflanze.Aus(x.Wert, x.Vorlage)).ToList();
        var mauern = Teilleser.Liste<Kartenmauer>(daten["mauern"], "Mauer").Select(x => EntwurfMauer.Aus(x.Wert, x.Vorlage)).ToList();
        var felder = Teilleser.Liste<Feldflaeche>(daten["natur"]?["felder"], "Feld").Select(x => EntwurfFeld.Aus(x.Wert, x.Vorlage)).ToList();
        if (daten["start"] is not (null or JsonObject)) throw new KartenFehler(new[] { "start ist kein Objekt." });
        var startbelegung = Teilleser.Einzeln<Startbelegung>(daten["start"], "start");
        // Eine Karte von vor „nur noch Bauzonen“ (bis 16.11.2026): Werkstatt- und Wohnhausplätze und was im Start auf sie zeigt, fallen still weg
        // (wie Stadtkarte.AusJson); gespeichert fehlen sie dann in der Datei.
        var stadtplaetze = gebaeude.Where(g => katalog.Finde(g.Katalog)?.Art is Bausteinart.Werkstattplatz or Bausteinart.Wohnhausplatz).Select(g => g.Kennung).ToHashSet(StringComparer.Ordinal);
        gebaeude.RemoveAll(g => stadtplaetze.Contains(g.Kennung));
        var start = EntwurfStart.Aus(daten["start"]?.DeepClone() as JsonObject, startbelegung, stadtplaetze);
        var hoehen = Hoehenraster.AusJson(daten["hoehen"]);
        var boden = Bodenraster.AusJson(daten["boden"]);
        var gewaesser = Teilleser.Liste<Gewaesser>(daten["wasser"], "Gewässer")
            .Select(x => x.Wert.IstLinie ? (EntwurfTeil)EntwurfFluss.Aus(x.Wert, x.Vorlage) : EntwurfSee.Aus(x.Wert, x.Vorlage)).ToList();
        var faehren = Teilleser.Liste<Uebergang>(daten["uebergaenge"], "Übergang").Select(x => EntwurfFaehre.Aus(x.Wert, x.Vorlage)).ToList();
        if (daten["felsen"] is not (null or JsonObject)) throw new KartenFehler(new[] { "felsen ist kein Objekt." });
        var felsen = Teilleser.Liste<Felsstueck>(daten["felsen"]?["stuecke"], "Felsstück").Select(x => EntwurfFels.Aus(x.Wert, x.Vorlage)).ToList();
        var grundgestein = Teilleser.Einzeln<string>(daten["felsen"]?["grundgestein"], "felsen.grundgestein");
        var rasterzonen = new EntwurfRasterzonen
        {
            Lagen = EntwurfRasterzonen.LagenAus(daten["lagen"]),
            Restflaechen = Teilleser.Liste<Restflaeche>(daten["restflaechen"], "Restfläche").Select(x => x.Wert).ToList(),
        };

        // Die übrigen Teile mit dem Leser der Stadtkarte (ohne Prüfung)
        var rest = daten.DeepClone().AsObject();
        foreach (var k in new[] { "gebaeude", "wege", "bauzonen", "lagen", "restflaechen", "natur", "felsen", "mauern", "start", "hoehen", "boden", "wasser", "uebergaenge" }) rest.Remove(k);
        Stadtkarte teile;
        try
        {
            teile = JsonSerializer.Deserialize<Stadtkarte>(rest.ToJsonString(), Stadtkarte.Optionen)
                    ?? throw new KartenFehler(new[] { "Die Datei ist leer." });
        }
        catch (JsonException ex)
        {
            throw new KartenFehler(new[] { $"Die Karte ist nicht lesbar ({ex.Path}): {ex.Message}" });
        }
        return new Kartenentwurf(MitAbschnitten(daten), gebaeude, teile, katalog, wege, bauzonen, flaechen, pflanzen, mauern, start, felder, hoehen, gewaesser, faehren, boden, felsen, grundgestein, rasterzonen);
    }

    /// <summary>
    /// Die Abschnitte in der Reihenfolge, in der das alte Werkzeug sie schrieb (karte.py), dahinter die Felder für Kartenskripte (kamera, vorkommen,
    /// fiktion, probeplan) und zuletzt Höhen- und Bodenraster (hoehen, Schritt 5b; boden, Schritt 5e – lange Zeilen, darum am Schluss).
    /// </summary>
    private static readonly string[] Reihenfolge =
    {
        "format", "kennung", "stadt", "vorlage", "beschreibung", "spielbar", "einheit", "achsen", "raster", "groesse", "mitte", "rand", "gebaeude", "mauern", "wege", "bauzonen", "lagen",
        "restflaechen", "natur", "felsen", "wasser", "gelaende", "haefen", "uebergaenge", "start", "kamera", "vorkommen", "fiktion", "probeplan", "hoehen", "boden",
    };

    /// <summary>
    /// Fehlen <c>gebaeude</c>, <c>mauern</c>, <c>wege</c>, <c>bauzonen</c>, <c>natur</c>, <c>wasser</c>, <c>uebergaenge</c>, <c>start</c>, <c>hoehen</c> oder die Felder des Kopfes (<c>groesse</c>,
    /// <c>mitte</c>, <c>rand</c>, <c>kamera</c>), bekommen sie einen leeren Platz an ihrer Stelle der Reihenfolge (null) – geschrieben werden sie
    /// nur, wenn sie etwas enthalten. So landet ein erster Weg in Köln-artigen Dateien an der richtigen Stelle.
    /// </summary>
    private static JsonObject MitAbschnitten(JsonObject daten)
    {
        var liste = daten.Select(e => (e.Key, Wert: e.Value?.DeepClone())).ToList();
        foreach (var fehlt in new[] { "spielbar", "groesse", "mitte", "rand", "gebaeude", "mauern", "wege", "bauzonen", "lagen", "restflaechen", "natur", "felsen", "wasser", "uebergaenge", "start", "kamera", "hoehen", "boden" }
                     .Where(k => !daten.ContainsKey(k)))
        {
            var davor = Reihenfolge.TakeWhile(k => k != fehlt).ToHashSet();
            var i = liste.FindLastIndex(e => davor.Contains(e.Key));
            liste.Insert(i < 0 ? liste.Count : i + 1, (fehlt, null));
        }
        return new JsonObject(liste.Select(e => new KeyValuePair<string, JsonNode?>(e.Key, e.Wert)));
    }

    /// <summary>
    /// Eine neue, leere Karte (Format 2) mit Kennung, Anzeigename und Größe des Spielfelds in Metern (um den Ursprung = Marktplatz; die
    /// Kartenwerkstatt beginnt mit 600 × 450 m, <see cref="Kartengrenzen.NeueBreite"/>). Der Randstreifen hat die Vorgabe (300 m). Die
    /// Randlandschaft schlägt <see cref="RandVorschlagen"/> vor.
    /// </summary>
    public static Kartenentwurf Neu(string kennung, string stadt, double breite, double tiefe, Gebaeudekatalog katalog)
    {
        var daten = new JsonObject
        {
            ["format"] = Stadtkarte.BekanntesFormat, ["kennung"] = kennung, ["stadt"] = stadt, ["einheit"] = "Meter",
            ["achsen"] = "x = Osten, z = Süden (−z = Norden), Ursprung am Marktplatz", ["raster"] = 2,
            ["groesse"] = new JsonArray(JsonValue.Create(breite), JsonValue.Create(tiefe)),
            ["gebaeude"] = new JsonArray(), ["mauern"] = new JsonArray(), ["wege"] = new JsonArray(), ["bauzonen"] = new JsonArray(),
        };
        return new Kartenentwurf(MitAbschnitten(daten), new List<EntwurfGebaeude>(), new Stadtkarte { Kennung = kennung, Stadt = stadt, Groesse = new[] { breite, tiefe } },
            katalog, new List<EntwurfWeg>(), new List<EntwurfBauzone>(), new List<EntwurfNaturflaeche>(), new List<EntwurfPflanze>(), new List<EntwurfMauer>(),
            new EntwurfStart(), new List<EntwurfFeld>(), new Hoehenraster(), new List<EntwurfTeil>(), new List<EntwurfFaehre>(), new Bodenraster(),
            new List<EntwurfFels>(), null);
    }

    /// <summary>
    /// Die Karte als Text der Kartendatei (Format 2), im Zeilenformat des Werkzeugs: Eine unverändert gespeicherte Karte ist Byte für Byte
    /// dieselbe Datei. Leere freiwillige Abschnitte (wasser, start …) fallen weg wie beim Werkzeug.
    /// </summary>
    public string ZuJson() => Kartenschreiber.Kompakt(ZuJsonKnoten());

    /// <summary>
    /// Die Kartendatei als JSON-Baum, bevor <see cref="ZuJson"/> ihn ins Zeilenformat schreibt: Daraus liest die Prüfung ihre Karte für die Startwege
    /// (<see cref="StartwegSchritte"/>), ohne die Zeilen zu formatieren – die Werte sind dieselben.
    /// </summary>
    internal JsonObject ZuJsonKnoten()
    {
        var aus = new JsonObject();
        static JsonArray Liste(IEnumerable<EntwurfTeil> teile) => new(teile.Select(t => (JsonNode)t.AlsJson()).ToArray());
        foreach (var (k, v) in _daten)
        {
            switch (k)
            {
                case "gebaeude":
                    if (v is not null || _gebaeude.Count > 0) aus[k] = Liste(_gebaeude); // leerer Platz: wie bei den Wegen
                    continue;
                case "wege" or "bauzonen" or "mauern":
                    // ein leerer Platz (die Datei hatte den Abschnitt nicht) bleibt leer, solange nichts darin steht
                    var teile = k switch
                    {
                        "wege" => _wege.Cast<EntwurfTeil>().ToList(),
                        "bauzonen" => _bauzonen.Cast<EntwurfTeil>().ToList(),
                        _ => _mauern.Cast<EntwurfTeil>().ToList(),
                    };
                    if (v is not null || teile.Count > 0) aus[k] = Liste(teile);
                    continue;
                case "wasser":
                    if (_gewaesser.Count > 0) aus[k] = Liste(_gewaesser); // leer fällt es weg wie beim Werkzeug
                    continue;
                case "lagen":
                    if (_rasterzonen.Lagen.Count > 0) aus[k] = EntwurfRasterzonen.LagenJson(_rasterzonen.Lagen); // leer fällt es weg
                    continue;
                case "restflaechen":
                    if (_rasterzonen.Restflaechen.Count > 0) aus[k] = EntwurfRasterzonen.RestJson(_rasterzonen.Restflaechen);
                    continue;
                case "uebergaenge":
                    if (_faehren.Count > 0) aus[k] = Liste(_faehren);
                    continue;
                case "start":
                    // ohne Inhalt fällt start weg (dann gilt im Spiel der Ersatz) – wie beim Werkzeug
                    if (!_start.IstLeer) aus[k] = _start.AlsJson();
                    continue;
                case "natur":
                    if (_naturflaechen.Count == 0 && _pflanzen.Count == 0 && _felder.Count == 0) continue; // wie das Werkzeug: leere Natur fällt weg
                    var natur = new JsonObject();
                    foreach (var (nk, nv) in v as JsonObject ?? new JsonObject())
                        natur[nk] = nk is "flaechen" or "pflanzen" or "felder" ? null : nv?.DeepClone();
                    natur["flaechen"] = Liste(_naturflaechen);
                    natur["pflanzen"] = Liste(_pflanzen);
                    if (_felder.Count > 0 || natur.ContainsKey("felder")) natur["felder"] = Liste(_felder); // ältere Karten haben keine
                    aus[k] = natur;
                    continue;
                case "felsen":
                    // wie natur: ohne Stücke und ohne Grundgestein fällt es weg, mit unbekannten Feldern darin (alte Karten bleiben Byte für Byte gleich)
                    if (_felsen.Count == 0 && _grundgestein.Gestein is null) continue;
                    var felsen = new JsonObject();
                    foreach (var (fk, fv) in v as JsonObject ?? new JsonObject())
                        felsen[fk] = fk is "grundgestein" or "stuecke" ? null : fv?.DeepClone();
                    if (_grundgestein.Gestein is { } gestein) felsen["grundgestein"] = gestein;
                    else felsen.Remove("grundgestein");
                    felsen["stuecke"] = Liste(_felsen);
                    aus[k] = felsen;
                    continue;
                // Kopf: nur, was in der Datei stand oder gesetzt wurde (eine abgeleitete Größe bleibt ungeschrieben, die Datei unverändert)
                case "spielbar":
                    if (_kopf.Spielbar) aus[k] = true; // „false“ steht nie in der Datei: ohne Angabe ist eine Karte nicht spielbar
                    continue;
                case "groesse":
                    if (_kopf.GroesseInDatei) aus[k] = new JsonArray(JsonValue.Create(_kopf.Breite), JsonValue.Create(_kopf.Tiefe));
                    continue;
                case "mitte":
                    if (_kopf.MitteInDatei) aus[k] = EntwurfTeil.JsonPunkt(_kopf.Mitte);
                    continue;
                case "rand":
                    if (_kopf.RandInDatei) aus[k] = _kopf.Randbreite;
                    continue;
                case "kamera":
                    if (_kopf.KameraAlsJson() is { } kamera) aus[k] = kamera;
                    continue;
                case "hoehen":
                    // nur Kacheln mit Punkten in der Karte (Spielfeld und Rand) und nicht ganz 0; ein flaches Gelände fällt weg
                    // gespeichert wird die Grundhöhe: den Hang der Stücke mit „hang“ rechnet der Leser aus den Stücken (P4a)
                    if (Grundraster.AlsJson(Kartengrenzen.Aussen) is { } hoehen) aus[k] = hoehen;
                    continue;
                case "boden":
                    // ebenso: nur Kacheln mit Punkten in der Karte; alles Wiese ohne Deko fällt weg
                    if (_boden.AlsJson(Kartengrenzen.Aussen) is { } boden) aus[k] = boden;
                    continue;
            }
            if (Freiwillig.Contains(k) && v is null or JsonArray { Count: 0 } or JsonObject { Count: 0 }) continue;
            aus[k] = v?.DeepClone();
        }
        return aus;
    }

    /// <summary>Abschnitte, die das Werkzeug weglässt, wenn sie leer sind.</summary>
    private static readonly HashSet<string> Freiwillig = new()
    {
        "wasser", "gelaende", "haefen", "uebergaenge", "start", "kamera", "vorkommen", "fiktion", "probeplan", "beschreibung",
    };

    /// <summary>
    /// Die Karte zum Spielen (geprüft wie beim Laden einer Partie). Für „Karte ausprobieren“ (Schritt 3).
    /// </summary>
    /// <exception cref="KartenFehler">Mit den Fehlern, die der Kern beim Lesen findet.</exception>
    public Stadtkarte ZuStadtkarte() => Stadtkarte.AusJson(ZuJson(), Katalog);

    // ── Befehle (je ein Schritt in der Geschichte) ───────────────────────────

    /// <summary>
    /// Setzt einen Baustein des Katalogs mit der Mitte seiner Grundfläche auf (x, z), gedreht um <paramref name="drehung"/> Grad.
    /// Bekommt eine eindeutige Kennung aus dem Namen des Bausteins („Werkstattplatz1“) und dessen Namen als Vorschlag.
    /// Punkt auf 5 cm, Drehung auf 0,1° (das Raster von 1 m bzw. 15° wählt die Darstellung, siehe <see cref="Kartenraster"/>).
    /// </summary>
    /// <exception cref="ArgumentException">Wenn es den Baustein nicht gibt oder er nicht unter <c>gebaeude</c> stehen darf.</exception>
    public EntwurfGebaeude Setzen(string katalog, double x, double z, double drehung = 0)
    {
        var b = Katalog.Finde(katalog) ?? throw new ArgumentException($"Den Baustein „{katalog}“ gibt es im Katalog nicht.", nameof(katalog));
        if (!Bausteinart.ImGebaeude.Contains(b.Art))
            throw new ArgumentException($"Ein Baustein der Art „{b.Art}“ steht nicht unter gebaeude.", nameof(katalog));
        var g = new EntwurfGebaeude
        {
            Kennung = NeueKennung(b), Katalog = katalog, Name = NamensVorschlag(b), Baustein = b,
            X = Kartenraster.Punkt(x), Z = Kartenraster.Punkt(z), Drehung = Kartenraster.Drehung(drehung), Vorlage = b.Vorlage,
        };
        if (katalog == Stadtkarte.MarktringKatalog) g.Bewegen(g.X, g.Z, g.Drehung); // nur Vierteldrehungen
        Geschichte.Ausfuehren(new TeilSetzen(g, _gebaeude.Count));
        return g;
    }

    /// <summary>Verschiebt ein Gebäude (Mitte der Grundfläche nach x, z).</summary>
    public void Verschieben(string kennung, double x, double z) =>
        Aendern(kennung, "verschoben", g => g.Bewegen(Kartenraster.Punkt(x), Kartenraster.Punkt(z), g.Drehung));

    /// <summary>Dreht ein Gebäude auf <paramref name="drehung"/> Grad (nicht: um).</summary>
    public void Drehen(string kennung, double drehung) => Aendern(kennung, "gedreht", g => g.Bewegen(g.X, g.Z, Kartenraster.Drehung(drehung)));

    /// <summary>Verschiebt und dreht in einem Schritt (Ziehen mit Q/E: ein Rückgängig nimmt beides zurück).</summary>
    public void Versetzen(string kennung, double x, double z, double drehung) =>
        Aendern(kennung, "versetzt", g => g.Bewegen(Kartenraster.Punkt(x), Kartenraster.Punkt(z), Kartenraster.Drehung(drehung)));

    public void Umbenennen(string kennung, string name) => Aendern(kennung, "umbenannt", g => g.Name = name);

    /// <summary>
    /// Gibt einem Gebäude eine andere Kennung (für Kartenskripte, deren Regeln bestimmte Kennungen verlangen, etwa „S1_Werkstatt“ in Köln). Gilt wie
    /// alle Kennungen: eindeutig, nur Buchstaben, Ziffern und „_“. Wer die Kennung schon an anderer Stelle benutzt hat (Startbelegung), muss sie dort
    /// nachziehen – darum vorher aufrufen.
    /// </summary>
    /// <exception cref="ArgumentException">Wenn es das Gebäude nicht gibt, die neue Kennung schon vergeben oder leer ist oder ungültige Zeichen hat.</exception>
    public void KennungSetzen(string kennung, string neu)
    {
        if (GebaeudeMit(kennung) is null) throw new ArgumentException($"Kein Gebäude „{kennung}“.", nameof(kennung));
        if (neu == kennung) return;
        if (neu.Length == 0 || neu.Any(c => !(char.IsAsciiLetterOrDigit(c) || c == '_'))) throw new ArgumentException($"„{neu}“ ist keine gültige Kennung.", nameof(neu));
        if (GebaeudeMit(neu) is not null) throw new ArgumentException($"Die Kennung „{neu}“ gibt es schon.", nameof(neu));
        var g = GebaeudeMit(kennung)!;
        Aendern(kennung, "Kennung geändert", x => x.Kennung = neu);
    }

    /// <summary>
    /// Tauscht den Baustein eines Gebäudes gegen einen anderen des Katalogs (für Umbau- und Stadtskripte: der Dom einer Karte wird der Neubau-Dom,
    /// Paket 3 der Dome). Kennung, Name, Lage, Drehung und die Stelle in der Reihenfolge der Gebäude bleiben – wer auf die Kennung verweist
    /// (Startbelegung, Spielstände), merkt nichts. Die belegte Fläche ist danach die des neuen Bausteins.
    /// </summary>
    /// <exception cref="ArgumentException">Wenn es das Gebäude oder den Baustein nicht gibt oder der Baustein nicht unter <c>gebaeude</c> stehen darf.</exception>
    public void BausteinSetzen(string kennung, string katalog)
    {
        var b = Katalog.Finde(katalog) ?? throw new ArgumentException($"Den Baustein „{katalog}“ gibt es im Katalog nicht.", nameof(katalog));
        if (!Bausteinart.ImGebaeude.Contains(b.Art))
            throw new ArgumentException($"Ein Baustein der Art „{b.Art}“ steht nicht unter gebaeude.", nameof(katalog));
        Aendern(kennung, "Baustein getauscht", g => g.Katalog = katalog); // den Baustein selbst schlägt Uebernehmen im Katalog nach
    }

    /// <summary>Name des Betriebs, der hier steht (Umlandbetrieb); null oder leer entfernt ihn.</summary>
    public void BetriebSetzen(string kennung, string? betrieb) =>
        Aendern(kennung, "Betrieb geändert", g => g.Betrieb = string.IsNullOrWhiteSpace(betrieb) ? null : betrieb);

    /// <summary>Lage eines Wohnhausplatzes (null: die nächste Bauzone gilt).</summary>
    public void LageSetzen(string kennung, Lage? lage) => Aendern(kennung, "Lage geändert", g => g.Lage = lage);

    public void MassstabSetzen(string kennung, double massstab) => Aendern(kennung, "Maßstab geändert", g => g.Massstab = Math.Round(massstab, 3));

    public void KonfessionSetzen(string kennung, string? konfession) =>
        Aendern(kennung, "Konfession geändert", g => g.Konfession = string.IsNullOrWhiteSpace(konfession) ? null : konfession);

    /// <summary>Schließt die Straßen an einen Marktplatz mit Ringfahrbahn an (alle Anschlüsse auf einmal, in Weltkoordinaten).</summary>
    public void MarktAnschliessen(string kennung, IReadOnlyList<Marktanschluss> anschluesse) =>
        Aendern(kennung, "angeschlossen", g =>
        {
            if (g.Katalog != Stadtkarte.MarktringKatalog) throw new ArgumentException($"„{kennung}“ ist kein Marktplatz mit Ringfahrbahn.", nameof(kennung));
            g.AnschluesseSetzen(anschluesse);
        });

    /// <summary>Löscht ein Gebäude (Rückgängig setzt es an dieselbe Stelle der Reihenfolge zurück).</summary>
    public void Loeschen(string kennung)
    {
        var g = GebaeudeMit(kennung) ?? throw new ArgumentException($"Kein Gebäude „{kennung}“.", nameof(kennung));
        Geschichte.Ausfuehren(new TeilLoeschen(g, _gebaeude.IndexOf(g)));
    }

    public bool Rueckgaengig()
    {
        FelsStrichBeenden();
        return Geschichte.Rueckgaengig();
    }

    public bool Wiederholen()
    {
        FelsStrichBeenden();
        return Geschichte.Wiederholen();
    }

    /// <summary>Ändert ein Gebäude über eine Kopie; ändert sich nichts, entsteht kein Schritt.</summary>
    private void Aendern(string kennung, string was, Action<EntwurfGebaeude> aenderung)
    {
        var g = GebaeudeMit(kennung) ?? throw new ArgumentException($"Kein Gebäude „{kennung}“.", nameof(kennung));
        Aendern(g, was, aenderung);
    }

    /// <summary>Ändert einen Teil über eine Kopie (ein Schritt „{Bezeichnung} {was}“); ändert sich nichts, entsteht kein Schritt.</summary>
    private void Aendern<T>(T teil, string was, Action<T> aenderung) where T : EntwurfTeil
    {
        if (Aenderung(teil, aenderung) is { } befehl) Geschichte.Ausfuehren(befehl.Benannt($"{teil.Bezeichnung} {was}"));
    }

    /// <summary>Der Befehl, der einen Teil wie angegeben ändert – null, wenn sich nichts ändert (zum Bündeln in einem Schritt).</summary>
    private TeilAendern? Aenderung<T>(T teil, Action<T> aenderung) where T : EntwurfTeil
    {
        if (!Enthaelt(teil)) throw new ArgumentException($"„{teil.Bezeichnung}“ gehört nicht (mehr) zu diesem Entwurf.", nameof(teil));
        var nachher = (T)teil.KopieTeil();
        aenderung(nachher);
        if (nachher.GleicheWerte(teil)) return null;
        // Eine von Hand geänderte Bauzone ist nicht mehr „berechnet“: Die nächste Rechnung (BauzonenAusRaster) lässt sie stehen. Alle
        // Änderungen einer Zone laufen hier durch; das Merkmal gehört zu den Werten vorher/nachher, Rückgängig stellt es wieder her.
        if (nachher is EntwurfBauzone zone) zone.Berechnet = false;
        return new TeilAendern("", teil, teil.KopieTeil(), nachher);
    }

    /// <summary>„Werkstattplatz1“, „Werkstattplatz2“ … – die kleinste freie Nummer hinter der Kennung aus dem Namen des Bausteins.</summary>
    private string NeueKennung(Baustein b)
    {
        var basis = KennungVon(b.Anzeigename);
        var belegt = _gebaeude.Select(g => g.Kennung).ToHashSet();
        var n = 1;
        while (belegt.Contains(basis + n)) n++;
        return basis + n;
    }

    /// <summary>Der Name des Bausteins, ab dem zweiten gleichen mit Nummer („Werkstattplatz 2“).</summary>
    private string NamensVorschlag(Baustein b)
    {
        var namen = _gebaeude.Select(g => g.Name).ToHashSet();
        if (!namen.Contains(b.Anzeigename)) return b.Anzeigename;
        var n = 2;
        while (namen.Contains($"{b.Anzeigename} {n}")) n++;
        return $"{b.Anzeigename} {n}";
    }

    /// <summary>
    /// Kennung aus einem Namen wie im Werkzeug (<c>kennung_von</c>): Umlaute umschrieben, sonst nur Buchstaben und Ziffern, alles andere „_“ –
    /// mehrere Zeichen hintereinander werden ein „_“ („Bürgerhaus (Kulisse)“ → „Buergerhaus_Kulisse“). Bestehende Kennungen ändert das nicht.
    /// </summary>
    public static string KennungVon(string name)
    {
        foreach (var (a, b) in new[] { ("ä", "ae"), ("ö", "oe"), ("ü", "ue"), ("ß", "ss"), ("Ä", "Ae"), ("Ö", "Oe"), ("Ü", "Ue") })
            name = name.Replace(a, b);
        var t = new System.Text.StringBuilder();
        foreach (var c in name)
            if (char.IsLetterOrDigit(c)) t.Append(c);
            else if (t.Length > 0 && t[^1] != '_') t.Append('_');
        return t.ToString().Trim('_');
    }

    // ── Für die Befehle ──────────────────────────────────────────────────────

    /// <summary>Die Liste, in der ein Teil dieser Art steht.</summary>
    private System.Collections.IList Liste(EntwurfTeil t) => t.Teil switch
    {
        Kartenteil.Gebaeude => _gebaeude,
        Kartenteil.Weg => _wege,
        Kartenteil.Bauzone => _bauzonen,
        Kartenteil.Naturflaeche => _naturflaechen,
        Kartenteil.Mauer => _mauern,
        Kartenteil.Pflanze => _pflanzen,
        Kartenteil.Feld => _felder,
        Kartenteil.Gewaesser => _gewaesser,
        Kartenteil.Faehre => _faehren,
        Kartenteil.Fels => _felsen,
        _ => throw new ArgumentException($"„{t.Bezeichnung}“ steht in keiner Liste.", nameof(t)),
    };

    /// <summary>Steht der Teil (dieses Objekt) im Entwurf?</summary>
    public bool Enthaelt(EntwurfTeil t) => IndexVon(t) >= 0;

    /// <summary>Die Stelle des Teils in seiner Liste (−1: nicht im Entwurf).</summary>
    internal int IndexVon(EntwurfTeil t)
    {
        if (t is EntwurfStart) return ReferenceEquals(t, _start) ? 0 : -1;
        if (t is EntwurfKopf) return ReferenceEquals(t, _kopf) ? 0 : -1;
        if (t is EntwurfGelaende) return ReferenceEquals(t, _gelaendeTeil) ? 0 : -1;
        if (t is EntwurfGrundgestein) return ReferenceEquals(t, _grundgestein) ? 0 : -1;
        if (t is EntwurfRasterzonen) return ReferenceEquals(t, _rasterzonen) ? 0 : -1;
        var l = Liste(t);
        for (var i = 0; i < l.Count; i++)
            if (ReferenceEquals(l[i], t)) return i;
        return -1;
    }

    internal void Einfuegen(EntwurfTeil t, int index)
    {
        var l = Liste(t);
        l.Insert(Math.Min(index, l.Count), t);
        if (t is EntwurfFels { Hang: true }) SchichtVormerken(); // P4a: der Hang des Stücks kommt dazu (Kartenentwurf.Felsschicht.cs)
        Vormerken(new Kartenaenderung(Aenderungsart.Gesetzt, t));
    }

    internal void Entfernen(EntwurfTeil t)
    {
        Liste(t).RemoveAt(IndexVon(t));
        if (t is EntwurfFels { Hang: true }) SchichtVormerken();
        Vormerken(new Kartenaenderung(Aenderungsart.Geloescht, t));
    }

    internal void Uebernehmen(EntwurfTeil t, EntwurfTeil werte)
    {
        var bettVorher = BettBereich(t); // wo ein Weg oder eine Mauer vorher das Gelände einebnete
        if (t is EntwurfFels { Hang: true } || werte is EntwurfFels { Hang: true }) SchichtVormerken();
        var amUferVorher = t is EntwurfGebaeude { Baustein.AmUfer: true }; // BausteinSetzen kann aus einem Hafen ein Gebäude ohne Ufer machen
        t.UebernimmTeil(werte);
        if (t is EntwurfGebaeude g) g.Baustein = Katalog.Finde(g.Katalog);
        if (t is EntwurfPflanze p) p.Baustein = Katalog.Finde(p.Katalog);
        Vormerken(new Kartenaenderung(Aenderungsart.Geaendert, t), bettVorher);
        // Vormerken sieht nur den neuen Baustein: War es vorher ein Gebäude am Ufer und ist es das nicht mehr, muss sein Hafenbecken trotzdem weg
        if (amUferVorher && t is not EntwurfGebaeude { Baustein.AmUfer: true }) _gelaende.WasserVeraltet();
    }

    /// <summary>
    /// Das Rechteck, in dem ein Weg oder eine Mauer das Gelände einebnet (ihr Rahmen samt halber Breite und Bankett, wie <see cref="Bettlinien"/> sie
    /// nimmt); null für andere Teile und für Linien ohne Bett (weniger als zwei Punkte).
    /// </summary>
    private static Kartenrechteck? BettBereich(EntwurfTeil t) => t switch
    {
        EntwurfWeg { Punkte.Count: >= 2 } w => Kartenrechteck.Um(w.Verlauf)?.Vergroessert(w.BreiteWirksam / 2 + Gelaendeform.Bankett),
        EntwurfMauer { Ecken.Count: >= 2 } m => Kartenrechteck.Um(m.Ecken)?.Vergroessert(Gelaendeform.Mauerbett / 2 + Gelaendeform.Bankett),
        _ => null,
    };

    /// <param name="bettVorher">Bei einem geänderten Weg oder einer Mauer: wo sie vorher das Gelände einebneten (<see cref="BettBereich"/>).</param>
    private void Vormerken(Kartenaenderung a, Kartenrechteck? bettVorher = null)
    {
        BefundeVerwerfen();
        // Mauern seit dem 11.12.2026: Die Startgebäude stehen an den Straßenfronten, und die hängen auch an den Mauern (Kartenentwurf.Startfront.cs)
        if (a.Teil is Kartenteil.Gebaeude or Kartenteil.Weg or Kartenteil.Bauzone or Kartenteil.Rasterzonen or Kartenteil.Start or Kartenteil.Mauer)
        {
            (_kapazitaet, _kapazitaetLauf) = (null, null);
            StartfrontVerwerfen();
        }
        StartwegeVormerken(a);
        if (a.Teil is Kartenteil.Weg or Kartenteil.Mauer)
        {
            // das Bett der Wege und Mauern: nur wo die Linie vorher und nachher lag (vorher das ganze Bett, Köln 35–50 ms je Weg)
            if (bettVorher is { } vorher) _gelaende.LinienVeraltet(vorher);
            if (BettBereich(a.Objekt) is { } jetzt) _gelaende.LinienVeraltet(jetzt);
        }
        if (a.Teil == Kartenteil.Gebaeude) _gelaende.FlaechenVeraltet(); // die Einebnung unter den Gebäuden
        if (a.Teil == Kartenteil.Gewaesser || a.Objekt is EntwurfGebaeude { Baustein.AmUfer: true }) _gelaende.WasserVeraltet(); // Spiegel und Bett, Hafenbecken
        if (a.Teil is Kartenteil.Weg or Kartenteil.Gewaesser or Kartenteil.Faehre or Kartenteil.Gelaende) _wasserplan = null; // Brücken, Furten, Fähren
        if (a.Objekt is EntwurfKopf && _grund is not null) (_schichtNeu, _schichtStand) = (true, null); // P4a: Größe und Rand begrenzen den Hang (ganz neu)
        _ausstehend.Add(a);
    }

    /// <summary>Meldet die Änderungen des letzten Befehls (aus der Geschichte, nachdem sie den Schritt eingetragen hat).</summary>
    internal void MeldungenAusloesen()
    {
        SchichtAuffrischen(); // P4a: die Hang-Schicht vor dem Melden nachführen (meldet das Gelände mit)
        var liste = _ausstehend.ToList();
        _ausstehend.Clear();
        foreach (var a in liste) Geaendert?.Invoke(a);
    }

    // ── Kopf der Karte für Kartenskripte ─────────────────────────────────────
    //  Vorlage, Fiktion und Vorkommen bearbeitet die Kartenwerkstatt (noch) nicht; ein Kartenskript (tools/Kartenbau) setzt sie beim
    //  Anlegen einer Stadt. Diese Aufrufe sind kein Schritt in der Geschichte (kein Rückgängig) und melden keine Änderung. (Größe, Rand und
    //  Kamera-Start sind seit Schritt 5a Befehle mit Rückgängig: Kartenentwurf.Rand.cs.)

    /// <summary>Wonach die Karte entstanden ist (Feld <c>vorlage</c>, z. B. „das spätmittelalterliche Köln am linken Rheinufer“).</summary>
    public void VorlageSetzen(string text) => FeldSetzen("vorlage", text);

    /// <summary>Der kurze Text für die Kachel der Kartenwahl (Feld <c>beschreibung</c>); leer entfernt ihn.</summary>
    public void BeschreibungSetzen(string text) => FeldSetzen("beschreibung", string.IsNullOrWhiteSpace(text) ? null : text);

    /// <summary>Hängt eine Abweichung von der Vorlage an (Feld <c>fiktion</c>).</summary>
    public void FiktionHinzufuegen(string text)
    {
        if (_daten["fiktion"] is not JsonArray liste) FeldSetzen("fiktion", liste = new JsonArray());
        liste.Add(text);
    }

    /// <summary>Ein fester Ort für einen Rohstoffbetrieb (Mine, Steinbruch, Holzschlag) – die Prüfung verlangt dort einen Weg (Feld <c>vorkommen</c>).</summary>
    public void VorkommenHinzufuegen(string kennung, string betrieb, Kartenort punkt)
    {
        if (_daten["vorkommen"] is not JsonArray liste) FeldSetzen("vorkommen", liste = new JsonArray());
        liste.Add(new JsonObject { ["kennung"] = kennung, ["betrieb"] = betrieb, ["punkt"] = EntwurfTeil.JsonPunkt(Gerundet(punkt)) });
        _vorkommen = null;
        BefundeVerwerfen();
    }

    /// <summary>Setzt ein Feld des Kopfes; ein neues kommt an seine Stelle der <see cref="Reihenfolge"/> (wie <see cref="MitAbschnitten"/>).</summary>
    private void FeldSetzen(string feld, JsonNode? wert)
    {
        if (_daten.ContainsKey(feld))
        {
            _daten[feld] = wert;
            return;
        }
        var liste = _daten.ToList();
        _daten.Clear();
        var davor = Reihenfolge.TakeWhile(k => k != feld).ToHashSet();
        var i = liste.FindLastIndex(e => davor.Contains(e.Key));
        liste.Insert(i < 0 ? liste.Count : i + 1, new(feld, wert));
        foreach (var (k, v) in liste) _daten[k] = v;
    }

    // ── Lesen der Felder, die die Stadtkarte nicht kennt ─────────────────────

    private string Text(string feld) => _daten[feld] is JsonValue v && v.TryGetValue<string>(out var s) ? s : "";

    private List<Kartenvorkommen> LiesVorkommen() =>
        (_daten["vorkommen"] as JsonArray ?? new JsonArray()).OfType<JsonObject>()
        .Select(v => new Kartenvorkommen((string?)v["kennung"] ?? "", (string?)v["betrieb"] ?? "", OrtVon(v["punkt"]))).ToList();

    private List<Probeplatz> LiesProbeplan() =>
        (_daten["probeplan"] as JsonArray ?? new JsonArray()).OfType<JsonObject>()
        .Select(p => new Probeplatz((string?)p["art"] ?? "", (string?)p["zone"] ?? "", OrtVon(p["punkt"]),
            (double?)p["groesse"]?[0] ?? 0, (double?)p["groesse"]?[1] ?? 0, (double?)p["drehung"] ?? 0)).ToList();

    private static Kartenort OrtVon(JsonNode? p) => p is JsonArray { Count: 2 } a ? new Kartenort((double)a[0]!, (double)a[1]!) : default;
}
