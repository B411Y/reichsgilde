namespace Reichsgilde.Core.Bauen;

// ═════════════════════════════════════════════════════════════════════════════
//  Daten (Abschnitt „zeilen" in wirtschaft.json, ab Datenversion 102 – Häuserzeilen PR 2)
// ═════════════════════════════════════════════════════════════════════════════

/// <summary>
/// Was das Abreißen von Kulissen und Einwohnerhäusern kostet, wenn ein Neubau sie überdeckt (Nutzer 21.11.2026): je angefangene
/// <see cref="Je"/> Meter überdeckter Breite der Grundwert, mal dem Lagefaktor der Zone. Spieler- und KI-Häuser weichen nie.
/// </summary>
public sealed class ZeilenAbrissDaten
{
    /// <summary>Grundwert einer Kulisse je angefangene <see cref="Je"/> Meter (Gulden).</summary>
    public double Kulisse { get; init; } = 100;

    /// <summary>Grundwert eines Einwohnerhauses je angefangene <see cref="Je"/> Meter (Gulden).</summary>
    public double Einwohnerhaus { get; init; } = 200;

    /// <summary>Breite (m), nach der abgerechnet wird: je angefangene 4 m.</summary>
    public double Je { get; init; } = 4;

    /// <summary>Lagefaktor im Kern (am Markt).</summary>
    public double Kern { get; init; } = 2.0;

    /// <summary>Lagefaktor im Mauerring.</summary>
    public double Mauerring { get; init; } = 1.5;

    /// <summary>Lagefaktor in der Vorstadt (und vor der Mauer).</summary>
    public double Vorstadt { get; init; } = 1.0;

    /// <summary>So viele Spielminuten verlängert der Abriss die Bauzeit (wie der Abriss eines Leerstands).</summary>
    public int Minuten { get; init; } = 240;

    /// <summary>Der Lagefaktor einer Zone (Umland wie Vorstadt – dort wird nicht gebaut).</summary>
    public double Faktor(Lage lage) => lage switch { Lage.Kern => Kern, Lage.Mauerring => Mauerring, _ => Vorstadt };

    internal void Pruefen(List<string> f)
    {
        if (Kulisse < 0 || Einwohnerhaus < 0) f.Add("zeilen.abriss: kulisse und einwohnerhaus dürfen nicht negativ sein.");
        if (Je <= 0) f.Add("zeilen.abriss.je muss größer als 0 sein.");
        if (Kern < 0 || Mauerring < 0 || Vorstadt < 0) f.Add("zeilen.abriss: Lagefaktoren dürfen nicht negativ sein.");
        if (Minuten < 0) f.Add("zeilen.abriss.minuten darf nicht negativ sein.");
    }
}

/// <summary>Eine Parzellenbreite mit Gewicht (wie oft sie gewählt wird).</summary>
public sealed class ZeilenBreite
{
    public double Breite { get; init; }
    public int Gewicht { get; init; } = 1;
}

/// <summary>
/// Häuserzeilen auf den Bauzonen (Plan 3 vom 21.11.2026, PR 2): die Stellschrauben der Straßenfronten (<see cref="Frontvorgaben"/>), das
/// Abriss-Geld und die Frist, nach der in einer Lücke wieder ein Füllhaus steht. Fehlt der Abschnitt, kennt das Bauwesen keine Häuserzeilen (gebaut wird
/// wie vor PR 2); die Karte rechnet ihre Fronten dann mit <see cref="Frontvorgaben.Standard"/> nur zur Auskunft.
/// </summary>
public sealed class ZeilenDaten
{
    public double Abstand { get; init; } = 0.5;
    public double ZonenVorlauf { get; init; } = 3.5;
    public double Tiefe { get; init; } = 8;
    public double Schritt { get; init; } = 2;
    public List<ZeilenBreite> Breiten { get; init; } = new() { new() { Breite = 4, Gewicht = 1 }, new() { Breite = 6, Gewicht = 2 }, new() { Breite = 8, Gewicht = 2 } };
    /// <summary>
    /// Anteil der leeren Frontbreite in der Belegung der Karte (<see cref="Stadtkarte.Fronten"/>). Seit dem 29.12.2026 rechnen danach nur noch die Zahl der
    /// Hausplätze der Einwohner (<see cref="Bauwesen.Wohnplaetze"/>), der Fußverkehr der Wege und das Hauptmenü; in der Partie gilt <see cref="AnteilFuellhaus"/>.
    /// </summary>
    public double AnteilFrei { get; init; } = 0.3;

    /// <summary>So viele der Bauplätze, auf denen niemand wohnt, tragen am Partiebeginn ein Füllhaus; die übrigen sind leer (BS-2, Nutzer 29.12.2026: etwa drei von vier).</summary>
    public double AnteilFuellhaus { get; init; } = 0.75;

    public double MindestLuecke { get; init; } = 8;
    public double EinzelAbstand { get; init; } = 4;
    public double KnickKosinus { get; init; } = 0.866;
    public double EckeKosinus { get; init; } = 0.423;

    /// <summary>Schmaler als so (m) bleibt vom Rest einer angeschnittenen Kulisse nichts stehen – er fällt dem Neubau zu.</summary>
    public double MindestKulisse { get; init; } = 3;

    /// <summary>Ein Einwohnerhaus ist mindestens so breit (m); ein schmalerer Rest wird Kulisse.</summary>
    public double MindestEinwohnerhaus { get; init; } = 4;

    /// <summary>Eine Lücke (in der Partie frei geworden) wird frühestens nach so vielen Spieljahren wieder Kulisse …</summary>
    public double LueckeMindestJahre { get; init; } = 1;

    /// <summary>… und spätestens nach so vielen (Wurf aus der Zufallsquelle, gleich verteilt).</summary>
    public double LueckeHoechstJahre { get; init; } = 2;

    public ZeilenAbrissDaten Abriss { get; init; } = new();

    private Frontvorgaben? _vorgaben;

    /// <summary>Die Vorgaben der Frontrechnung aus diesen Daten (einmal gebaut; gleiche Werte wie <see cref="Frontvorgaben.Standard"/> ergeben dieselben Fronten).</summary>
    public Frontvorgaben Vorgaben() => _vorgaben ??= GleichDemStandard() ? Frontvorgaben.Standard : new Frontvorgaben
    {
        Abstand = Abstand, ZonenVorlauf = ZonenVorlauf, Tiefe = Tiefe, Schritt = Schritt,
        Breiten = Breiten.Select(b => (b.Breite, b.Gewicht)).ToList(),
        AnteilFrei = AnteilFrei, MindestLuecke = MindestLuecke, EinzelAbstand = EinzelAbstand, KnickKosinus = KnickKosinus, EckeKosinus = EckeKosinus,
    };

    /// <summary>Stehen hier genau die Standardvorgaben? Dann teilt sich das Bauwesen die gemerkten <see cref="Stadtkarte.Fronten"/> der Karte.</summary>
    private bool GleichDemStandard()
    {
        var s = Frontvorgaben.Standard;
        return Abstand == s.Abstand && ZonenVorlauf == s.ZonenVorlauf && Tiefe == s.Tiefe && Schritt == s.Schritt && AnteilFrei == s.AnteilFrei
               && MindestLuecke == s.MindestLuecke && EinzelAbstand == s.EinzelAbstand && KnickKosinus == s.KnickKosinus && EckeKosinus == s.EckeKosinus
               && Breiten.Select(b => (b.Breite, b.Gewicht)).SequenceEqual(s.Breiten);
    }

    internal void Pruefen(List<string> f)
    {
        if (Abstand < 0 || ZonenVorlauf < 0) f.Add("zeilen: abstand und zonenVorlauf dürfen nicht negativ sein.");
        if (Tiefe <= 0 || Schritt <= 0) f.Add("zeilen: tiefe und schritt müssen größer als 0 sein.");
        if (Breiten.Count == 0 || Breiten.Any(b => b.Breite <= 0 || b.Gewicht <= 0)) f.Add("zeilen.breiten: mindestens eine Breite, jede mit Breite und Gewicht größer als 0.");
        if (AnteilFrei is < 0 or > 1) f.Add("zeilen.anteilFrei liegt zwischen 0 und 1.");
        if (AnteilFuellhaus is < 0 or > 1) f.Add("zeilen.anteilFuellhaus liegt zwischen 0 und 1.");
        if (MindestLuecke < 0 || EinzelAbstand < 0 || MindestKulisse < 0 || MindestEinwohnerhaus < 0) f.Add("zeilen: Mindestbreiten und Abstände dürfen nicht negativ sein.");
        if (KnickKosinus is < 0 or > 1 || EckeKosinus is < 0 or > 1) f.Add("zeilen: knickKosinus und eckeKosinus liegen zwischen 0 und 1.");
        if (LueckeMindestJahre < 0 || LueckeHoechstJahre < LueckeMindestJahre) f.Add("zeilen: 0 ≤ lueckeMindestJahre ≤ lueckeHoechstJahre.");
        Abriss.Pruefen(f);
    }
}
