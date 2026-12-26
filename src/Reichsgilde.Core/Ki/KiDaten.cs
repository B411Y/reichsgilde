namespace Reichsgilde.Core.Ki;

/// <summary>
/// Werte der KI-Häuser aus dem Abschnitt „ki" in <c>wirtschaft.json</c>. Der Charakter (vorsichtig, ausgewogen, wagemutig)
/// steht weiter im <see cref="KiProfil"/>; hier steht, was man ohne Code nachstellen möchte.
/// </summary>
public sealed class KiDaten
{
    /// <summary>Wann die KI Einrichtung kauft. Fehlt der Teil, kauft sie keine.</summary>
    public KiEinrichtungDaten? Einrichtung { get; init; }

    /// <summary>Wann die KI Wege ausbauen lässt (Kartenwerkstatt, Schritt 5d). Fehlt der Teil, baut sie keine.</summary>
    public KiWegebauDaten? Wegebau { get; init; }

    /// <summary>Wann die KI Schiffe kauft und losschickt (Schiffshandel, PR #199). Fehlt der Teil, treibt sie keinen Schiffshandel.</summary>
    public KiSchiffDaten? Schiffe { get; init; }

    /// <summary>Wie die KI sich auf die Jahreszeit einstellt (Vorrat vor dem Winter; Datenversion 69). Fehlt der Teil, legt sie keinen Vorrat an.</summary>
    public KiJahreszeitenDaten? Jahreszeiten { get; init; }

    /// <summary>
    /// Wie die KI die Ware einer Schänke wählt (<see cref="KiSchaenkeDaten"/>). Fehlt der Teil, wählt sie wie jede Werkstatt nach dem Marktpreis
    /// (so rechnete sie bis Datenversion 69; alte Spielstände bringen ihre Daten mit).
    /// </summary>
    public KiSchaenkeDaten? Schaenke { get; init; }

    /// <summary>Vorrat auf Verdacht (Nutzer 16.11.2026: die KI sieht nicht in die Zukunft). Fehlt der Teil, legt sie keinen Jahresvorrat an.</summary>
    public KiVorratDaten? Vorrat { get; init; }

    /// <summary>Vorsorge gegen Diebe (Nutzer 25.12.2026; Datenversion 115). Fehlt der Teil, kauft die KI eine Eichentür nur nach einem Raub.</summary>
    public KiTuervorsorgeDaten? Tuervorsorge { get; init; }

    public void Pruefen(List<string> f)
    {
        Einrichtung?.Pruefen(f);
        Wegebau?.Pruefen(f);
        Schiffe?.Pruefen(f);
        Jahreszeiten?.Pruefen(f);
        Schaenke?.Pruefen(f);
        Vorrat?.Pruefen(f);
        Tuervorsorge?.Pruefen(f);
    }
}

/// <summary>
/// Vorsorge gegen Diebe (Nutzer 25.12.2026 auf die Frage, ob Rivalen ab etwa 1.000 Gulden Lagerwert vorsorglich eine bessere Tür kaufen sollen: „Nach
/// einem bestimmten Zufallswert und Schwierigkeitsstufe, ja.“; <c>KiRivale.Tuervorsorge.cs</c>): Zum Jahresende würfelt jedes KI-Haus einmal, ob es
/// vorsorgt – die Chance hängt an der Stärke der KI-Gegner (<see cref="Partie.KiStaerke"/>) – und ab welchem Lagerwert. Trifft der Wurf, kauft es für
/// jede Werkstatt, in der mindestens so viel Wert liegt, eine Verstärkte Eichentür, wenn danach die Reserve der Einrichtung bleibt.
/// </summary>
public sealed class KiTuervorsorgeDaten
{
    /// <summary>Mittlere Schwelle in Gulden. Es zählt, was Diebe auf einmal forttragen können (<see cref="Gauner.Unterwelt.MoeglicheBeute(Wirtschaft.Betrieb)"/>).</summary>
    public double AbLagerwert { get; init; } = 1000;

    /// <summary>So weit streut die Schwelle je Haus und Jahr (0,3 = gleichverteilt 30 % unter bis 30 % über <see cref="AbLagerwert"/>).</summary>
    public double Streuung { get; init; } = 0.3;

    /// <summary>Chance je Haus und Jahr bei der Stärke Leicht.</summary>
    public double ChanceLeicht { get; init; }

    /// <summary>Chance je Haus und Jahr bei der Stärke Normal (auch für KI-Häuser ohne Stärke).</summary>
    public double ChanceNormal { get; init; }

    /// <summary>Chance je Haus und Jahr bei der Stärke Schwer.</summary>
    public double ChanceSchwer { get; init; }

    public double Chance(Partie.KiStaerke staerke) => staerke switch
    {
        Partie.KiStaerke.Leicht => ChanceLeicht,
        Partie.KiStaerke.Schwer => ChanceSchwer,
        _ => ChanceNormal,
    };

    public void Pruefen(List<string> f)
    {
        const string p = "ki.tuervorsorge";
        if (!(AbLagerwert > 0)) f.Add($"{p}.abLagerwert muss über 0 liegen.");
        if (Streuung is < 0 or >= 1) f.Add($"{p}.streuung muss zwischen 0 und unter 1 liegen.");
        if (ChanceLeicht < 0 || ChanceSchwer > 1 || ChanceLeicht > ChanceNormal || ChanceNormal > ChanceSchwer)
            f.Add($"{p}: Die Chancen müssen zwischen 0 und 1 liegen und mit der Stärke steigen (chanceLeicht ≤ chanceNormal ≤ chanceSchwer).");
    }
}

/// <summary>
/// Vorrat auf Verdacht (Nutzer 16.11.2026: die KI sieht nicht in die Zukunft, <c>KiRivale.Vorrat.cs</c>): Zu Jahresbeginn würfelt jedes KI-Haus
/// einmal, ob es glaubt, dass es schlecht wird – mit <see cref="Chance"/>, mit <see cref="ChanceMitAnzeichen"/>, wenn es Anzeichen gibt, die
/// auch der Spieler sieht (eine geltende schlechte oder schwere Lage einer Quelle samt Ernte, ein strenger Winter). Dann legt es von der
/// <see cref="Grundnahrung"/> und den Zutaten seiner Werkstätten je Ware <see cref="Anteil"/> ± <see cref="Streuung"/> des Lagers zurück.
/// </summary>
public sealed class KiVorratDaten
{
    /// <summary>Chance je Jahr ohne Anzeichen.</summary>
    public double Chance { get; init; } = 0.1;

    /// <summary>Chance je Jahr, wenn es im laufenden Jahr Anzeichen gibt.</summary>
    public double ChanceMitAnzeichen { get; init; } = 0.3;

    /// <summary>Mittlerer Anteil des Lagers je Ware (gewürfelt gleichverteilt in Anteil ± Streuung).</summary>
    public double Anteil { get; init; } = 0.25;

    public double Streuung { get; init; } = 0.10;

    /// <summary>Die Grundnahrung, die jede Werkstatt zurücklegt (Waren, die es nicht gibt, zählen nicht).</summary>
    public List<string> Grundnahrung { get; init; } = new();

    public void Pruefen(List<string> f)
    {
        if (Chance is < 0 or > 1 || ChanceMitAnzeichen is < 0 or > 1) f.Add("ki.vorrat.chance und chanceMitAnzeichen müssen zwischen 0 und 1 liegen.");
        if (Streuung < 0 || Anteil - Streuung < 0 || Anteil + Streuung > 1) f.Add("ki.vorrat: anteil ± streuung muss zwischen 0 und 1 liegen.");
    }
}

/// <summary>
/// Die Ware einer Schänke nach dem Ausschank (<see cref="KiRivale.SchankwertJeArbeitsminute"/>): Was die Gäste trinken und essen, bringt den
/// festen Ausschankpreis, nicht den Marktpreis. Die KI rechnet darum je Ausschankware mit dem Anteil, den die erwarteten Gäste eines Jahres
/// abnehmen würden, zum Ausschankpreis und nur den Rest zum Marktpreis.
/// </summary>
public sealed class KiSchaenkeDaten
{
    /// <summary>
    /// Mit diesem Anteil der erwarteten Gäste (<see cref="Wirtschaft.Gastwirtschaft.ErwarteteGaeste"/>) rechnet die KI (1 = alle). Kleiner, wenn
    /// ein Teil der Gäste erfahrungsgemäß eine andere Ware aus dem Vorrat bestellt.
    /// </summary>
    public double Gaesteanteil { get; init; } = 1;

    public void Pruefen(List<string> f)
    {
        if (Gaesteanteil is < 0 or > 1) f.Add("ki.schaenke.gaesteanteil muss zwischen 0 und 1 liegen.");
    }
}

/// <summary>
/// Vorrat vor dem Winter (Datenversion 69): Im Herbst ab <see cref="VorratAbStunde"/> Uhr füllt der Verwalter eines KI-Hauses die Zutaten, die im
/// Winter teurer werden (Nachfrage des Winters über 1) oder jetzt mit der Ernte billig sind (Angebot des Herbstes über 1), bis zur Lagergrenze auf –
/// zum Marktpreis wie jeder Einkauf des Verwalters, im Rahmen seines Geldes (<c>logistik.zutatenAnteilKasse</c>).
/// </summary>
public sealed class KiJahreszeitenDaten
{
    /// <summary>Ab dieser vollen Stunde im Herbst (Uhrzeit) legt die KI Vorrat an.</summary>
    public int VorratAbStunde { get; init; } = 17;

    public void Pruefen(List<string> f)
    {
        if (VorratAbStunde < Zeit.Spielzeit.TagesbeginnMinute / 60 || VorratAbStunde >= Zeit.Spielzeit.TagesendeMinute / 60)
            f.Add($"ki.jahreszeiten.vorratAbStunde muss zwischen {Zeit.Spielzeit.TagesbeginnMinute / 60} und {Zeit.Spielzeit.TagesendeMinute / 60 - 1} Uhr liegen.");
    }
}

/// <summary>
/// Die KI treibt Schiffshandel nach derselben Gewinnrechnung wie der Spieler (<see cref="Wirtschaft.Kalkulation.BesteSchiffsfahrt"/>;
/// Entscheidung des Nutzers, PR #199 – auf Normal und Schwer gleich): Sie kauft ein Schiff, wenn es sich bezahlt macht, und schickt es los,
/// wenn eine Fahrt genug bringt.
/// </summary>
public sealed class KiSchiffDaten
{
    /// <summary>So viele Schiffe hat ein KI-Haus höchstens.</summary>
    public int Hoechstens { get; init; } = 1;

    /// <summary>Eine Fahrt muss mindestens so viel Gewinn erwarten lassen (nach Zoll, Geleit und Risiko), sonst bleibt das Schiff am Kai.</summary>
    public double MindestGewinnJeFahrt { get; init; } = 100;

    /// <summary>
    /// Für den Kauf rechnet die KI mit diesem Anteil des Gewinns, den Fahrten zu heutigen Preisen ohne Pause brächten
    /// (die fernen Märkte sättigen sich, und nicht jede Stunde lohnt eine Fahrt).
    /// </summary>
    public double Auslastung { get; init; } = 0.5;

    /// <summary>So viele Jahre darf es höchstens dauern, bis das Schiff seinen Preis eingebracht hat (ausgewogener Charakter).</summary>
    public double HoechstensJahre { get; init; } = 4;

    /// <summary>So viele Jahre weniger wartet die Vorsichtige, so viele mehr die Wagemutige.</summary>
    public double CharakterJahre { get; init; } = 1;

    /// <summary>Nach dem Kauf bleibt so ein Vielfaches der <see cref="KiProfil.Reserve"/> als Bargeld.</summary>
    public double ReserveFaktor { get; init; } = 2;

    public void Pruefen(List<string> f)
    {
        const string p = "ki.schiffe";
        if (Hoechstens < 0) f.Add($"{p}.hoechstens darf nicht negativ sein.");
        if (MindestGewinnJeFahrt < 0) f.Add($"{p}.mindestGewinnJeFahrt darf nicht negativ sein.");
        if (Auslastung is <= 0 or > 1) f.Add($"{p}.auslastung muss über 0 und höchstens 1 sein.");
        if (HoechstensJahre <= 0) f.Add($"{p}.hoechstensJahre muss über 0 liegen.");
        if (CharakterJahre < 0 || CharakterJahre >= HoechstensJahre)
            f.Add($"{p}.charakterJahre darf nicht negativ sein und muss unter hoechstensJahre liegen.");
        if (ReserveFaktor < 0) f.Add($"{p}.reserveFaktor darf nicht negativ sein.");
    }
}

/// <summary>
/// Die KI lässt einen Weg ausbauen, wenn sich die schnellere Fahrt ihrer Karren in absehbarer Zeit bezahlt macht (Entscheidung des Nutzers,
/// Kartenwerkstatt, Schritt 5d): zum Jahresende höchstens ein Abschnitt, der mit der kürzesten Amortisation.
/// </summary>
public sealed class KiWegebauDaten
{
    /// <summary>So viele Jahre darf es höchstens dauern, bis die gesparten Karrenminuten den Preis bezahlt haben (ausgewogener Charakter).</summary>
    public double HoechstensJahre { get; init; } = 5;

    /// <summary>So viele Jahre weniger wartet die Vorsichtige, so viele mehr die Wagemutige.</summary>
    public double CharakterJahre { get; init; } = 1;

    /// <summary>Was eine gesparte Spielminute Karrenfahrt dem Haus wert ist (Gulden).</summary>
    public double WertJeKarrenminute { get; init; } = 1.5;

    /// <summary>Nach dem Bau bleibt so ein Vielfaches der <see cref="KiProfil.Reserve"/> als Bargeld.</summary>
    public double ReserveFaktor { get; init; } = 2;

    /// <summary>So lang ist ein Abschnitt, den die KI auf einmal ausbauen lässt, höchstens (Meter).</summary>
    public double HoechstensMeter { get; init; } = 100;

    public void Pruefen(List<string> f)
    {
        const string p = "ki.wegebau";
        if (HoechstensJahre <= 0) f.Add($"{p}.hoechstensJahre muss über 0 liegen.");
        if (CharakterJahre < 0 || CharakterJahre >= HoechstensJahre)
            f.Add($"{p}.charakterJahre darf nicht negativ sein und muss unter hoechstensJahre liegen.");
        if (WertJeKarrenminute < 0 || ReserveFaktor < 0) f.Add($"{p}.wertJeKarrenminute und reserveFaktor dürfen nicht negativ sein.");
        if (HoechstensMeter <= 0) f.Add($"{p}.hoechstensMeter muss über 0 liegen.");
    }
}

/// <summary>
/// Die KI kauft Einrichtung, wenn sich ein Stück schnell bezahlt macht (Entscheidung des Nutzers, Balancing 1, PR #177):
/// zum Jahresende je Betrieb höchstens ein Stück, das mit der kürzesten Amortisation.
/// </summary>
public sealed class KiEinrichtungDaten
{
    /// <summary>So viele Jahre darf es höchstens dauern, bis der Mehrgewinn den Preis bezahlt hat (ausgewogener Charakter).</summary>
    public double HoechstensJahre { get; init; } = 4;

    /// <summary>
    /// So viele Jahre weniger wartet die Vorsichtige, so viele mehr die Wagemutige
    /// (erkannt an <see cref="KiProfil.MaxAmortisationJahre"/> gegenüber dem Standard).
    /// </summary>
    public double CharakterJahre { get; init; } = 0.5;

    /// <summary>Nach dem Kauf bleibt so ein Vielfaches der <see cref="KiProfil.Reserve"/> als Bargeld (für Löhne und Expansion).</summary>
    public double ReserveFaktor { get; init; } = 2;

    public void Pruefen(List<string> f)
    {
        const string p = "ki.einrichtung";
        if (HoechstensJahre <= 0) f.Add($"{p}.hoechstensJahre muss über 0 liegen.");
        if (CharakterJahre < 0 || CharakterJahre >= HoechstensJahre)
            f.Add($"{p}.charakterJahre darf nicht negativ sein und muss unter hoechstensJahre liegen.");
        if (ReserveFaktor < 0) f.Add($"{p}.reserveFaktor darf nicht negativ sein.");
    }
}
