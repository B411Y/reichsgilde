using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde.Core.Dynastie;

/// <summary>Links oder rechts am Körper (aus Sicht der Person).</summary>
public enum Koerperseite { Links, Rechts }

/// <summary>Der Körperteil, an dem die Darstellung eine Versehrung oder den Verband zeigt.</summary>
public enum Versehrungsteil { Bein, Auge, Hand }

/// <summary>
/// Ein Knochenbruch, der gerade heilt – für den Leinenverband.
/// </summary>
/// <param name="SeitJahr">Jahr, in dem der Bruch kam (aus Ende und Dauer in den Daten; der Tick wird nicht gespeichert).</param>
/// <param name="BisJahr">Letztes Jahr: Am Ende dieses Jahres heilt der Bruch von selbst (danach der Wurf auf „Lahm“), außer der Medicus heilt ihn vorher.</param>
/// <param name="Glied">Immer das Bein (Unterschenkel) – aus dem Bruch kann „Lahm“ werden.</param>
/// <param name="Seite">Dieselbe Seite wie ein späteres Hinken (<see cref="Familienbuch.VersehrungsSeite"/>).</param>
public sealed record Bruchverband(int SeitJahr, int BisJahr, Versehrungsteil Glied, Koerperseite Seite);

/// <summary>
/// Alles, was Porträt und Figur von den Versehrungen einer Person zeigen. Die fünf Schalter entsprechen den Bildkennungen
/// (<c>narbe</c>, <c>brandmal</c>, <c>augenklappe</c>, <c>hinken</c>, <c>hand</c>); die Seiten gelten auch, wenn der Zug fehlt.
/// </summary>
public sealed record Versehrungsbild(bool Narbe, bool Brandmal, bool Augenklappe, bool Hinken, bool Hand,
    Koerperseite AugeSeite, Koerperseite HandSeite, Koerperseite BeinSeite, Bruchverband? Bruch)
{
    /// <summary>Ohne Versehrung und ohne Bruch.</summary>
    public bool IstLeer => !Narbe && !Brandmal && !Augenklappe && !Hinken && !Hand && Bruch is null;
}

/// <summary>
/// Die persönliche Chance auf einen erworbenen Zug bei einem Anlass – dieselbe Rechnung wie der Wurf.
/// </summary>
/// <param name="Grundchance">Der Wert aus den Daten (<c>anlaesse</c>).</param>
/// <param name="Faktor">Produkt der <c>zugFaktor</c>-Werte der Züge, die die Person hat (Stark ½ bei Lahm; Mutig, Jähzornig × 2, Feige ½ sonst).</param>
/// <param name="Chance">Grundchance × Faktor, höchstens 1; 0, wenn die Person den Zug schon hat.</param>
/// <param name="Vorhanden">Die Person hat den Zug schon – es wird nicht gewürfelt.</param>
public sealed record Zugrisiko(Charakterzug Zug, string Anlass, double Grundchance, double Faktor, double Chance, bool Vorhanden);

/// <summary>
/// Versehrungen sichtbar machen (VS-1): lesende Abfragen für Darstellung und Oberfläche. Nichts hier würfelt oder ändert den Zustand –
/// die Seiten kommen aus einem eigenen Würfel je Person (Startwert, Nummer, Körperteil), der keine Reihe des Spiels berührt.
/// </summary>
public sealed partial class Familienbuch
{
    /// <summary>Die Krankheit, die als Bruch verbunden wird, und der Anlass für „Lahm“, wenn sie ohne Medicus verheilt.</summary>
    public const string BruchKrankheit = "Knochenbruch";
    public const string AnlassBruchVerheilt = "ueberstanden:" + BruchKrankheit;

    private const int ZweckSeite = 20; // + Versehrungsteil (Zwecke 1 und 2: angeboren, Persönlichkeit)

    /// <summary>Die Bildkennungen der Versehrungen der Person in der Reihenfolge ihrer Züge (z. B. „narbe“, „hinken“).</summary>
    public IReadOnlyList<string> VersehrungsKennungen(Person p) => Versehrungen(p).Select(z => z.Versehrung!).ToList();

    /// <summary>Hat die Person die Versehrung mit dieser Bildkennung („narbe“, „brandmal“, „augenklappe“, „hinken“, „hand“)?</summary>
    public bool HatVersehrung(Person p, string kennung) => p.Zuege.Any(z => z.Versehrung == kennung);

    /// <summary>
    /// Auf welcher Seite die Person versehrt ist (Auge, Hand, Bein). Fest je Person und Partie, ohne Wurf aus einer Reihe des Spiels;
    /// Bruch und Hinken liegen am selben Bein.
    /// </summary>
    public Koerperseite VersehrungsSeite(Person p, Versehrungsteil teil) =>
        (Zugwuerfel.Mischen(_zugZufall.Startwert, p.Nummer, ZweckSeite + (int)teil) & 1) == 0 ? Koerperseite.Links : Koerperseite.Rechts;

    /// <summary>Der Knochenbruch, der gerade heilt – oder null (keiner, gestorben, schon geheilt).</summary>
    public Bruchverband? Bruch(Person p)
    {
        if (!p.Lebt || p.Krankheit is not { Name: BruchKrankheit } k) return null;
        var dauer = _w.Gesundheit.IstAktiv && _w.Gesundheit.Daten.Krankheiten.TryGetValue(BruchKrankheit, out var d) ? d.Dauer : 1;
        return new Bruchverband(k.Bis - dauer + 1, k.Bis, Versehrungsteil.Bein, VersehrungsSeite(p, Versehrungsteil.Bein));
    }

    /// <summary>Alles für Porträt und Figur in einer Abfrage.</summary>
    public Versehrungsbild Versehrungsbild(Person p) => new(
        HatVersehrung(p, "narbe"), HatVersehrung(p, "brandmal"), HatVersehrung(p, "augenklappe"), HatVersehrung(p, "hinken"), HatVersehrung(p, "hand"),
        VersehrungsSeite(p, Versehrungsteil.Auge), VersehrungsSeite(p, Versehrungsteil.Hand), VersehrungsSeite(p, Versehrungsteil.Bein), Bruch(p));

    /// <summary>
    /// Die persönliche Chance auf diesen Zug bei diesem Anlass (0 ohne den Anlass, wenn die Person den Zug schon hat, tot ist
    /// oder als Kind einen Jahresanlass hätte).
    /// Dieselbe Rechnung wie <see cref="ZugAnlass(Konto?, Person, string)"/> – nur ohne Wurf.
    /// </summary>
    public Zugrisiko ZugChance(Person p, Charakterzug zug, string anlass)
    {
        var grund = zug.Daten.Anlaesse.GetValueOrDefault(anlass);
        var faktor = Zugfaktor(zug, p);
        var vorhanden = p.Zuege.Contains(zug);
        var trifft = !vorhanden && GiltAnlass(p, anlass);
        return new Zugrisiko(zug, anlass, grund, faktor, trifft ? Math.Min(1, grund * faktor) : 0, vorhanden);
    }

    /// <summary>Die Jahresanlässe, die nur Erwachsene würfeln (<see cref="ZuegeImJahreswechsel"/>).</summary>
    private static bool IstJahresanlass(string anlass) => anlass is "jahr" or "trauer" or "schaenke";

    /// <summary>
    /// Kann der Anlass die Person treffen? Tote nie (wie <see cref="ZugAnlass(Konto?, Person, string)"/>), die Jahresanlässe nur Volljährige;
    /// alle anderen Anlässe (Einbruch, Bruch, Lösegeld …) treffen auch Kinder.
    /// </summary>
    private bool GiltAnlass(Person p, string anlass) => p.Lebt && (!IstJahresanlass(anlass) || IstVolljaehrig(p));

    /// <summary>
    /// Alle Versehrungsrisiken der Person: je Versehrung (Reihenfolge der Daten) und Anlass (nach Kennung sortiert).
    /// Der Anlass „jahr“ ist der Wurf jedes Jahres (Narbe bei Erwachsenen). Nur Anlässe, die die Person treffen können: Tote haben keine,
    /// Kinder keine Jahresanlässe.
    /// </summary>
    public IReadOnlyList<Zugrisiko> Versehrungsrisiken(Person p) =>
        Zugkatalog.Where(z => z.IstVersehrung)
            .SelectMany(z => z.Daten.Anlaesse.Keys.Where(a => GiltAnlass(p, a)).OrderBy(a => a, StringComparer.Ordinal).Select(a => ZugChance(p, z, a)))
            .ToList();

    /// <summary>
    /// Die Züge, die die Person bei diesem Anlass bekommen kann, mit ihrer persönlichen Chance (Reihenfolge der Daten) –
    /// z. B. <see cref="AnlassBruchVerheilt"/> für den Medicus-Hinweis beim Bruch.
    /// </summary>
    public IReadOnlyList<Zugrisiko> AnlassRisiken(Person p, string anlass) =>
        !GiltAnlass(p, anlass) ? Array.Empty<Zugrisiko>()
            : Zugkatalog.Where(z => z.Art == Zugart.Erworben && z.Daten.Anlaesse.ContainsKey(anlass)).Select(z => ZugChance(p, z, anlass)).ToList();
}
