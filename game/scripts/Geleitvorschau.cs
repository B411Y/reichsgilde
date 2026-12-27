using Reichsgilde.Core;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

namespace Reichsgilde;

/// <summary>Eine Eskortenwahl gilt für alle markierten Karren desselben Hauses.
/// Lohn je beladenem Karren, Verlustrisiko nur auf den Umlandstrecken.</summary>
public readonly record struct Geleitladung(int Beladen, int ImUmland, double WertImUmland, bool Umland)
{
    /// <param name="ware">Fracht, die erst beim Losschicken geladen wird (Karrenfenster): sie zählt schon in der Vorschau.</param>
    public Geleitladung Dazu(Stadtwirtschaft w, Karren karren, bool umland, string? ware = null, int menge = 0)
    {
        var geplant = ware is not null && menge > 0;
        if (karren.Ladung.Count == 0 && !geplant) return this with { Umland = Umland || umland };
        var wert = umland ? karren.Ladung.Sum(x => w.Markt[x.Key].Preis * x.Value) + (geplant ? w.Markt[ware!].Preis * menge : 0) : 0;
        return new(Beladen + 1, ImUmland + (umland ? 1 : 0), WertImUmland + wert, Umland || umland);
    }

    // Betriebsverwaltung: laufende Strecke bzw. üblicher Weg zwischen Betrieb und Handelsort.
    public static Geleitladung Betriebsfahrt(Stadtwirtschaft w, Karren k) =>
        new Geleitladung().Dazu(w, k, k.Herkunft(w)?.Ort == Arbeitsort.Umland ||
            (k.Unterwegs ? k.Ziel(w) : k.Heimat)?.Ort == Arbeitsort.Umland);
}

/// <summary>Lesestand der Tafel. Kein Wurf, keine Abfrage der Unterwelt.</summary>
public readonly record struct Geleitvorschau(Geleitladung Ladung, bool Nacht, double Landstrasse,
    double Kampf, double Knechte, double Lebensfaktor, bool Stadtwache, double Wachfaktor,
    bool Kettenhemden, bool Geleitmann)
{
    public const string Stadt = "In der Stadt gibt es keine Überfälle.";
    public const string OhneWache = "Kein Haus stellt eine Geleitstube.";

    public static Geleitvorschau Lesen(Stadtwirtschaft w, Konto haus, Geleitladung ladung)
    {
        var leben = w.Familien.Lebenswirkung(haus);
        var stube = w.Wache.Geleitstube;
        var wache = w.Daten.Logistik.Eskorten.FirstOrDefault(e => e.Value.Wache);
        return new(ladung, w.Uhr.Tagesphase == Tagesphase.DunkleNacht, w.Wache.Landstrassenfaktor,
            w.Familien.KampfSchutz(haus), leben.KarrenSchutz, leben.UeberfallFaktor,
            wache.Key is null || w.Wache.EskorteVerfuegbar(wache.Key),
            wache.Value is null ? 1 : w.Wache.UeberfallFaktor(wache.Value),
            stube?.HatEinrichtung("Kettenhemd") == true,
            stube?.Arbeiter.Any(a => a.Eigenschaft == "Geleitmann") == true);
    }

    // Wie Ueberfall.Wuerfeln: erst den Erfolg jeder einzelnen Bande deckeln, dann gewichten.
    public (double Kosten, double Risiko, double Verlust) Rechnen(LogistikDaten daten, EskorteDaten eskorte)
    {
        var kosten = Ladung.Beladen * eskorte.KostenJeFahrt;
        if (Ladung.ImUmland == 0) return (kosten, 0, 0);
        var angriff = Geleitrechnung.Angriffschance(daten.Ueberfall, Landstrasse, Nacht);
        var schutz = Geleitrechnung.Schutz(eskorte.Schutz, Kampf + Knechte);
        double erfolg = 0, gewicht = 0;
        foreach (var bande in daten.Banden)
        {
            gewicht += bande.Gewicht;
            erfolg += bande.Gewicht * Geleitrechnung.Erfolgschance(bande.Staerke, schutz,
                eskorte.Wache ? Wachfaktor : 1, Lebensfaktor, hoechstensEins: true);
        }
        var risiko = gewicht > 0 ? angriff * (erfolg / gewicht) : 0;
        return (kosten, risiko, risiko * Ladung.WertImUmland);
    }

    public string Hinweis()
    {
        var weg = !Ladung.Umland ? Stadt : "Risiko durch Wegelagerer " + (Nacht ? "bei Nacht" : "am Tag") + " · Nachts doppeltes Risiko.";
        if (Ladung.ImUmland > 0 && Ladung.ImUmland < Ladung.Beladen)
            weg += "\nDas Risiko gilt je beladener Umlandfahrt.";
        return Stadtwache ? weg : weg + "\n" + OhneWache;
    }

    public string Gegenmittel(EskorteDaten eskorte)
    {
        if (Ladung.ImUmland == 0) return "";
        var teile = new List<string>();
        if (eskorte.Schutz > 0) teile.Add("Geleit");
        if (Landstrasse < 1) teile.Add("Wachturm");
        if (eskorte.Wache && Wachfaktor < 1)
        {
            if (Kettenhemden) teile.Add("Kettenhemden");
            if (Geleitmann) teile.Add("Geleitmann");
        }
        if (Kampf > 0 && eskorte.Schutz < Geleitrechnung.Schutzdeckel) teile.Add("Talent Kampf");
        if (Knechte > 0 && eskorte.Schutz + Kampf < Geleitrechnung.Schutzdeckel) teile.Add("Bewaffnete Knechte");
        if (Lebensfaktor < 1) teile.Add("Wegekundig");
        return string.Join(", ", teile);
    }

    /// <summary>Der Name in Auswahl und Zeilen hinter „Geleit:“; die Stufe „Keine“ der Daten heißt dort „keins“.</summary>
    public static string Anzeigename(string name) => name == "Keine" ? "keins" : name;

    /// <summary>Name und Lohn dieser Fahrt, für schmale Felder.</summary>
    public string Kurz(LogistikDaten daten, string name, string geld) =>
        $"{Anzeigename(name)} · {Zahlenformat.Ganz(Rechnen(daten, daten.Eskorten[name]).Kosten)} {geld}";

    public (string Text, string Tipp) Zeile(LogistikDaten daten, string name, string geld)
    {
        var eskorte = daten.Eskorten[name];
        if (eskorte.Wache && !Stadtwache) return (Anzeigename(name) + " · nicht verfügbar", OhneWache);
        var (kosten, risiko, verlust) = Rechnen(daten, eskorte);
        var bezug = Ladung.Beladen > 1 ? "gesamt" : "je Fahrt";
        var text = $"{Anzeigename(name)} · {Zahlenformat.Ganz(kosten)} {geld} {bezug} · {Zahlenformat.Knapp(risiko * 100)} % · Verlust ≈ {Zahlenformat.Knapp(verlust)} {geld}";
        var lohn = Zahlenformat.Ganz(eskorte.KostenJeFahrt);
        var tipp = $"Das Geleit kostet je beladenem Karren {lohn} {geld}.";
        if (Ladung.Beladen == 0)
            return ($"{Anzeigename(name)} · {lohn} {geld} beladen · leer 0 {geld} · 0 % · Verlust 0 {geld}", tipp + " Leer entfällt der Lohn.");
        if (!Ladung.Umland) return (text, tipp + " " + Stadt);
        tipp += $"\nRisiko durch Wegelagerer je beladener Umlandfahrt. Erwarteter Verlust bei der jetzigen Ladung und Lohn zusammen ≈ {Zahlenformat.Knapp(kosten + verlust)} {geld}.";
        var mittel = Gegenmittel(eskorte);
        if (mittel != "") tipp += "\nSchutz durch " + mittel + ".";
        return (text, tipp);
    }
}
