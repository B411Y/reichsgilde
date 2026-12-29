using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Glaube;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde.Core.Partie;

/// <summary>Wie die KI-Häuser einer neuen Partie ihren Beruf, ihr Volk und ihren Glauben bekommen (<see cref="NeuePartie.Aufstellung"/>).</summary>
public enum Aufstellungsart
{
    /// <summary>Wie im Spiel: Beruf, Volk und Glaube jedes KI-Hauses gelost, jeder Beruf höchstens einmal je Partie (<see cref="Startaufstellung"/>).</summary>
    Gelost,

    /// <summary>
    /// Jedes KI-Haus genau so, wie die Startbelegung der Karte (ohne Karte: <see cref="Startbelegung.Ersatz"/>) es setzt – ohne Los und ohne die
    /// Regeln der Aufstellung (zwei Schmiede sind dann möglich). Nur für Tests und Vergleiche; das Hauptmenü bietet es nicht an.
    /// </summary>
    Vorgabe,
}

/// <summary>
/// Die Startaufstellung einer neuen Partie (Nutzerentscheidung 11.11.2026):
///
///   • <b>Jeder Beruf höchstens einmal je Partie</b> – der Spieler und alle KI-Häuser zusammen. Der Beruf des Spielers steht zuerst fest.
///   • Jedes mitspielende KI-Haus bekommt der Reihe nach <b>Volk, Glaube und Beruf gelost</b>, in dieser Reihenfolge, mit einer
///     eigenen Zufallsquelle aus dem Startwert der Partie (<see cref="Losquelle"/>, wie das Los der Startorte): Alle übrigen Würfe bleiben, wie sie
///     ohne dieses Los wären, und jeder Rechner einer Mehrspielerpartie lost dasselbe. Je Haus genau drei Würfe (auch wenn eine Liste nur einen
///     Eintrag hat – die Reihe der Würfe bleibt fest).
///   • Volk: eines der Völker mit Bürgerrecht (<see cref="KiVoelker"/>; Orks und Oger sind nicht spielbar).
///   • Glaube: einer aus <see cref="Startglauben"/> des gelosten Volkes, gleich verteilt, unabhängig vom Volk sonst.
///   • Beruf: einer der noch freien Berufe (<see cref="FreieBerufe"/>), gleich verteilt – ohne die, die für diesen Glauben die Kirchengrenze
///     überschreiten würden (kirche.kirchenJeGlaube; mit „jeder Beruf einmal“ gibt es ohnehin höchstens einen Prediger). Das ersetzt die Startregel
///     aus PR 1a (KI-Haus nimmt statt einer zweiten Kirche einen anderen Beruf).
///   • Plätze: Die Werkstatt des neuen Berufs steht auf dem Werkstattplatz des Hauses (jeder Werkstattplatz taugt für jede Werkstatt). Der
///     Umlandbetrieb kommt auf einen Umland-Startplatz der Karte dieser Art (<see cref="Startbelegung.Umland"/>: mit N gewürfelten Häusern
///     die ersten N der Liste; bei älteren Karten der Startbetrieb eines mitspielenden Hauses): den ersten, den noch
///     niemand hat, in der Reihenfolge der Häuser. Ein Haus, das seinen Beruf behält, behält auch seinen Platz – jede Umlandart gehört zu genau
///     einem Beruf, und jeder Beruf kommt nur einmal vor. Gibt es keinen (die Karten haben heute keine Start-Duftgärten, Klosterhöfe, Wachtürme), beginnt das
///     Haus nur mit der Werkstatt – bei „Normal“ ändert das nichts, dort steht der Umlandbetrieb ohnehin frei zur Pacht. Die freien Liegenschaften
///     der Daten bleiben für alle. Umland-Startplätze, die niemand bekommt, stehen frei zur Pacht (<see cref="Ergebnis.Frei"/>).
///   • Behält ein Haus den Beruf der Karte, bleiben seine Startbetriebe genau wie dort (Plätze, Namen, Startprodukt).
///   • Notausweg: Reichen die Berufe nicht (mehr Häuser als freie Berufe, oder ein Haus ohne Werkstattplatz, dessen Beruf schon vergeben ist),
///     spielen weniger KI-Häuser mit, und die Partie meldet es. Zwei Häuser mit demselben Beruf gibt es nie.
/// </summary>
public static class Startaufstellung
{
    /// <summary>Schlüssel der eigenen Zufallsquelle (<see cref="Losquelle"/>), gemischt mit dem Startwert der Partie.</summary>
    public const int LosSchluessel = 0x417566; // „Auf“

    internal static Zufallsquelle Losquelle(int zufallsstartwert) => new(Zugwuerfel.Mischen(zufallsstartwert, LosSchluessel, 97));

    /// <summary>Die Völker, die ein KI-Haus haben kann (Orks und Oger haben kein Bürgerrecht), in fester Reihenfolge.</summary>
    public static readonly IReadOnlyList<Volk> KiVoelker = new[] { Volk.Mensch, Volk.Zwerg, Volk.Elb, Volk.Halbling };

    // ── Glaubensliste je Volk ───────────────────────────────────────────────
    // Ahtnentum (Prediger-PR 5, Nutzer 11.11.2026): Menschen können nur neuahtnisch sein (nie altahtnisch), Zwerge, Elben und Halblinge beides.
    // Der Naturglaube bleibt allein bei Orks und Ogern. Die Liste passt zu glaube.bekenntnisse.*.offenFuer (Test AhtnentumTests).

    private static readonly Konfession[] GlaubenMenschen = { Konfession.Katholisch, Konfession.Evangelisch, Konfession.Neuahtnisch };
    private static readonly Konfession[] GlaubenAndere = { Konfession.Katholisch, Konfession.Evangelisch, Konfession.Altahtnisch, Konfession.Neuahtnisch };
    private static readonly Konfession[] GlaubenNatur = { Konfession.Naturglaube };

    /// <summary>Mit welchen Glauben ein Haus dieses Volkes beginnen kann (gelost wird gleich verteilt) – in fester Reihenfolge.</summary>
    public static IReadOnlyList<Konfession> Startglauben(Volk volk) => volk switch
    {
        Volk.Ork or Volk.Oger => GlaubenNatur,
        Volk.Mensch => GlaubenMenschen,
        _ => GlaubenAndere,
    };

    // ── Berufe ──────────────────────────────────────────────────────────────

    /// <summary>Alle Berufe, mit denen ein Haus beginnen kann (Werkstatt in der Stadt, die die Daten kennen), nach Namen geordnet (ordinal).</summary>
    public static IReadOnlyList<string> Berufe(Wirtschaftsdaten daten) =>
        daten.Berufe.Where(p => daten.KenntArt(p.Value.Werkstatt) && daten.Art(p.Value.Werkstatt).InDerStadt)
            .Select(p => p.Key).OrderBy(k => k, StringComparer.Ordinal).ToList();

    /// <summary>
    /// Die Berufe, die noch frei sind, wenn die <paramref name="vergeben"/>en schon jemand hat (nach Namen geordnet). Mehrspieler: Wer zuerst wählt,
    /// bekommt den Beruf; im Startbildschirm sind die übrigen gesperrt (<see cref="BerufVergeben"/>).
    /// </summary>
    public static IReadOnlyList<string> FreieBerufe(Wirtschaftsdaten daten, IEnumerable<string> vergeben)
    {
        var weg = vergeben.ToList();
        return Berufe(daten).Where(b => !weg.Contains(b, StringComparer.Ordinal)).ToList();
    }

    /// <summary>
    /// Vergibt einen Beruf an den, der ihn zuerst wählt (Mehrspieler-Startbildschirm): Ist er frei, steht er danach in <paramref name="vergeben"/>,
    /// und das Ergebnis ist null; sonst bleibt alles, und das Ergebnis ist der Grund.
    /// </summary>
    public static string? BerufVergeben(Wirtschaftsdaten daten, ICollection<string> vergeben, string beruf)
    {
        if (!Berufe(daten).Contains(beruf, StringComparer.Ordinal)) return $"Den Beruf „{beruf}“ gibt es nicht.";
        if (vergeben.Contains(beruf)) return $"Den Beruf „{beruf}“ hat schon ein anderes Haus gewählt.";
        vergeben.Add(beruf);
        return null;
    }

    // ── Los ─────────────────────────────────────────────────────────────────

    /// <summary>Was die Aufstellung ergibt.</summary>
    /// <param name="Belegung">Die Startbelegung mit den gelosten Häusern (nur die, die mitspielen).</param>
    /// <param name="Karte">Die Karte mit den Namen der Betriebe an den Plätzen, die die Häuser jetzt haben (null ohne Karte).</param>
    /// <param name="Frei">Umland-Startplätze (Name, Art), die niemand bekommt: Sie stehen frei zur Pacht.</param>
    /// <param name="Meldung">Null, oder warum weniger KI-Häuser mitspielen.</param>
    public sealed record Ergebnis(Startbelegung Belegung, Stadtkarte? Karte, IReadOnlyList<(string Name, Betriebsart Art)> Frei, string? Meldung);

    /// <summary>Lost die mitspielenden KI-Häuser aus (siehe Kopf). <paramref name="spielerglaube"/>: zählt für die Kirchengrenze, wenn der Spieler Prediger ist.</summary>
    /// <param name="vorgaben">„Erweitert“ (11.11.2026): je KI-Haus (gleiche Reihenfolge) was festgelegt ist – Volk, Glaube, Beruf, Name, Wappen. Die
    /// drei Würfe geschehen trotzdem (die Reihe bleibt fest); die festgelegten Berufe sind von Anfang an vergeben. Prüfen:
    /// <see cref="Partiebesetzung.VorgabenPruefen"/>.</param>
    /// <param name="spielerhaus">Name des Spielerhauses – den bekommt kein gewürfeltes Haus (<see cref="Starthaus.Gewuerfelt"/>).</param>
    public static Ergebnis Losen(Stadtkarte? karte, Startbelegung start, Wirtschaftsdaten daten, string spielerberuf, Konfession spielerglaube,
        IReadOnlyList<Starthaus> mitspielend, int zufallsstartwert, IReadOnlyList<Hausvorgabe?>? vorgaben = null, string? spielerhaus = null) =>
        Losen(karte, start, daten, new[] { (spielerhaus, spielerberuf, spielerglaube) }, mitspielend, zufallsstartwert, vorgaben);

    /// <summary>Dasselbe mit mehreren Menschen: Name, Beruf und Glaube je Haus – alle Berufe und Namen sind vor dem Los vergeben.</summary>
    internal static Ergebnis Losen(Stadtkarte? karte, Startbelegung start, Wirtschaftsdaten daten, IReadOnlyList<(string? Haus, string Beruf, Konfession Glaube)> menschen,
        IReadOnlyList<Starthaus> mitspielend, int zufallsstartwert, IReadOnlyList<Hausvorgabe?>? vorgaben = null)
    {
        var los = Losquelle(zufallsstartwert);
        Hausvorgabe? V(int i) => vorgaben is not null && i < vorgaben.Count ? vorgaben[i] : null;
        var vergeben = menschen.Select(m => m.Beruf).ToList();
        vergeben.AddRange(Enumerable.Range(0, mitspielend.Count).Select(i => V(i)?.Beruf).OfType<string>());
        // Namen gewürfelter Häuser: eigene Zufallsquelle, keiner doppelt (Spieler, Häuser der Karte, Vorgaben)
        var namensquelle = Partiebesetzung.Namensquelle(zufallsstartwert);
        var hausnamen = mitspielend.Select((h, i) => V(i)?.Name is { } n ? Partieaufbau.Hausname(n) : h.Name).Where(n => n != "").ToList();
        hausnamen.AddRange(menschen.Select(m => m.Haus).OfType<string>());
        var kirchen = new List<Konfession>(); // je Kirche ihr Glaube
        var grenze = daten.Kirche?.KirchenJeGlaube ?? 0;
        bool IstKirche(string beruf) => daten.Kirche is { } k && beruf == k.Beruf;
        kirchen.AddRange(menschen.Where(m => IstKirche(m.Beruf)).Select(m => m.Glaube));

        // Die Werkstatt in der Stadt: an der Betriebsart erkannt, nicht mehr am Werkstattplatz der Karte (15.11.2026, „nur noch Bauzonen“ –
        // ein gewürfeltes Haus hat keinen Platz mehr; wo es steht, lost das Startortlos).
        bool AufUmlandplatz(Startbetrieb b) => karte is not null && karte.GebaeudeMit(b.Platz) is { Art: Bausteinart.Umlandbetrieb };
        bool AufWerkstattplatz(Startbetrieb b) => daten.Art(b.Art).InDerStadt && !AufUmlandplatz(b);

        // Die Umland-Startplätze der mitspielenden Häuser (in ihrer Reihenfolge) – wer welchen bekommt, steht unten
        // – dazu die Umland-Startplätze der Karte (17.11.2026): je gewürfeltem Haus einer, in der Reihenfolge der Karte (bei einer älteren
        // Karte mit festen Häusern zuerst deren Umlandbetriebe – die Häuser selbst spielen nicht mehr mit)
        var ohneHaus = new List<Startbetrieb>();
        var stadtnamen = new List<string>(start.Hausnamen ?? new List<string>());
        if (karte is not null)
        {
            ohneHaus.AddRange(start.Haeuser.Where(h => !mitspielend.Contains(h)).SelectMany(h => h.Betriebe).Concat(start.Umland ?? new List<Startbetrieb>())
                .Where(AufUmlandplatz).Take(mitspielend.Count(h => h.Gewuerfelt)));
            stadtnamen.AddRange(start.Haeuser.Where(h => !mitspielend.Contains(h)).Select(h => h.Name));
        }
        var umland = mitspielend.SelectMany(h => h.Betriebe.Where(AufUmlandplatz)).Concat(ohneHaus).ToList();
        var belegt = new List<Startbetrieb>();

        var namen = new List<(string Platz, string Name)>(); // neue Namen an Plätzen der Karte
        var haeuser = new List<Starthaus>();
        var ohne = new List<string>();
        for (var i = 0; i < mitspielend.Count; i++)
        {
            var h = mitspielend[i];
            var v = V(i);
            // Je Haus genau drei Würfe: Volk, Glaube, Beruf (auch wenn etwas vorgegeben ist)
            var volk = Partiebesetzung.VolkWuerfeln(los, v);
            var glauben = Startglauben(volk);
            var glaube = glauben[los.Next(glauben.Count)];
            if (v?.Glaube is { } vg) glaube = vg;
            var werkstatt = h.Betriebe.FirstOrDefault(AufWerkstattplatz);
            var alterBeruf = h.Gewuerfelt ? null
                : werkstatt is null ? h.Betriebe.Select(b => daten.Art(b.Art).Beruf).FirstOrDefault(b => b != "") : daten.Art(werkstatt.Art).Beruf;
            var kandidaten = werkstatt is null
                ? (alterBeruf is not null && !vergeben.Contains(alterBeruf) ? new List<string> { alterBeruf } : new List<string>())
                : FreieBerufe(daten, vergeben).Where(b => !IstKirche(b) || grenze <= 0 || kirchen.Count(k => k == glaube) < grenze).ToList();
            var wurf = los.Next(Math.Max(1, kandidaten.Count));
            string name;
            if (v?.Name is { } vn) name = Partieaufbau.Hausname(vn);
            else if (h.Gewuerfelt)
            {
                name = Partieaufbau.Hausname(Partiebesetzung.NameWuerfeln(daten, namensquelle, volk, hausnamen, stadtnamen));
                hausnamen.Add(name);
            }
            else name = h.Name;
            string beruf;
            if (v?.Beruf is { } vb)
            {
                if (werkstatt is null && vb != alterBeruf)
                    throw new ArgumentException($"{name} hat keinen Werkstattplatz – sein Beruf lässt sich nicht vorgeben.");
                beruf = vb; // schon vergeben (oben)
            }
            else if (kandidaten.Count == 0)
            {
                ohne.Add(name);
                continue;
            }
            else
            {
                beruf = kandidaten[wurf];
                vergeben.Add(beruf);
            }
            if (IstKirche(beruf)) kirchen.Add(glaube);

            List<Startbetrieb> betriebe;
            if (beruf == alterBeruf && name == h.Name)
            {
                betriebe = h.Betriebe; // wie die Karte: Plätze, Namen, Startprodukt
                belegt.AddRange(h.Betriebe.Where(AufUmlandplatz));
            }
            else
            {
                var b = daten.Berufe[beruf];
                var nachname = Familie.NachnameAus(name);
                betriebe = new List<Startbetrieb> { new() { Platz = werkstatt!.Platz, Art = b.Werkstatt, ErsatzName = "{art} " + nachname } };
                if (karte is not null && werkstatt.Platz != "") namen.Add((werkstatt.Platz, $"{daten.Art(b.Werkstatt).Name} {nachname}"));
                if (b.Umland is { } u && daten.KenntArt(u))
                {
                    if (karte is null)
                        betriebe.Add(new Startbetrieb { Art = u, ErsatzName = "{art} " + nachname });
                    else if (umland.FirstOrDefault(x => x.Art == u && !belegt.Contains(x)) is { } platz)
                    {
                        belegt.Add(platz);
                        betriebe.Add(new Startbetrieb { Platz = platz.Platz, Art = u });
                        namen.Add((platz.Platz, $"{daten.Art(u).Name} {nachname}"));
                    }
                }
            }
            haeuser.Add(new Starthaus
            {
                Name = name, Volk = volk, Glaube = glaube, Geschlecht = h.Geschlecht, Wappen = v?.Wappen ?? h.Wappen, Farbe = h.Farbe, Wohnhaus = h.Wohnhaus,
                Betriebe = betriebe,
            });
        }

        var neueNamen = namen.ToDictionary(n => n.Platz, n => (string?)n.Name, StringComparer.Ordinal);
        if (karte is not null) PlatznamenTauschen(karte, neueNamen);
        var frei = umland.Where(x => !belegt.Contains(x))
            .Select(x => (neueNamen.GetValueOrDefault(x.Platz) ?? karte!.GebaeudeMit(x.Platz)?.Betrieb ?? $"{daten.Art(x.Art).Name} {x.Platz}", x.Art)).ToList();
        var belegung = new Startbelegung { Spieler = start.Spieler, Haeuser = haeuser };
        var neueKarte = karte?.MitBelegung(belegung, neueNamen);
        string? meldung = ohne.Count == 0 ? null
            : $"Für {string.Join(", ", ohne)} war kein Beruf mehr frei (jeder Beruf nur einmal je Partie) – {(ohne.Count == 1 ? "dieses Haus spielt" : "diese Häuser spielen")} nicht mit.";
        return new Ergebnis(belegung, neueKarte, frei, meldung);
    }

    /// <summary>
    /// Ein Betriebsname steht nur an einem Platz der Karte (sonst weist das Laden den Spielstand ab, <see cref="Stadtkarte.Pruefen"/>): Trägt ein
    /// Platz, den kein Haus bekam, schon den Namen, den ein Haus an einem anderen Platz mitbringt („Grube Scherfgin“ für das Haus Scherfgin an
    /// der Grube Overstolz), bekommt er den dort frei gewordenen Namen. Alle Namen der Karte bleiben so erhalten.
    /// </summary>
    private static void PlatznamenTauschen(Stadtkarte karte, Dictionary<string, string?> neueNamen)
    {
        var vergeben = karte.Gebaeude.Where(g => neueNamen.ContainsKey(g.Kennung)).ToList(); // Plätze der Häuser, mit ihrem alten Namen
        foreach (var g in karte.Gebaeude.Where(g => g.Betrieb is not null && !neueNamen.ContainsKey(g.Kennung)).ToList())
        {
            var name = g.Betrieb;
            while (name is not null && vergeben.FirstOrDefault(x => neueNamen[x.Kennung] == name) is { } anderer) name = anderer.Betrieb; // (endet: jeder Name steht nur einmal)
            if (name != g.Betrieb) neueNamen[g.Kennung] = name;
        }
    }
}
