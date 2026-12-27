using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde.Kartenbau.Staedte;

// ═════════════════════════════════════════════════════════════════════════════
//  Köln – die erste Startstadt (PR #213, „Köln richtig bauen“)
//
//  Aufruf: dotnet run --project tools/Kartenbau -- bauen koeln --ueberschreiben   (schreibt game/karten/koeln.json und docs/karten/koeln*.svg)
//  Spielen: Godot mit -- --karte=koeln
//
//  Erkennbar und spielbar vereinfacht (Entscheidung des Nutzers, 26.10.2026): Die Wahrzeichen stehen an ungefähr richtiger Lage, die
//  Stadt ist auf etwa ein Zehntel verkleinert. Meter auf dem Boden, x = Osten, z = Süden, der Ursprung in der Altstadt (bis 31.10.2026 lag dort
//  der Heumarkt; heute kreuzen sich dort Severinstraße, Schildergasse und Brückenstraße).
//
//    • Rhein: fließt nach Norden, 60–100 m breit, läuft von Außenkante zu Außenkante; sein linkes Ufer liegt bei x = 60. Am linken Ufer
//      Rheingasse, Hafen mit Kran, Zollstelle und Stapelhaus, davor Leinpfade; Rheinbrücke (Fiktion) und Fähre Mülheim.
//    • Deutz am rechten Ufer mit kleiner Mauer (Nord-, Ost- und Südtor), Deutzer Freiheit, Vorstadt.
//    • Stadtmauer: Halbkreis (Mitte 24 | 0, Radius 150 m) zum Rhein hin offen, Tore Eigelstein, Ehren, Hahnen, Weyer, Severin und die
//      Ufertore Kunibert und Bayen; innen die Wallstraßen.
//    • Märkte (Entscheidung des Nutzers 31.10.2026, ein Stadtmarkt mit drei Plätzen): zwei innerhalb der Mauer an ihren Enden am Rhein – im
//      Norden hinter dem Kunibertstor, im Süden hinter dem Bayentor, seit 1.11.2026 mit einer Hausreihe zwischen Mauer und Platz (40 m vom Tor
//      an der Rheingasse, am Südplatz kommt der Malzbüchel von Westen an) –, der dritte in Deutz an der Kreuzung von Deutzer Freiheit und Kirchstraße.
//      Namen wie in Köln, nur in `Maerkte` gepflegt (Kommentare hier nennen die Plätze nach der Lage). Rathaus am Alten Markt, der fertige Dom
//      mitten in der Altstadt am gepflasterten Domplatz (seit 21.11.2026 die einzige Kirche). Hauptstraßen mit echten Namen, Nebengassen mit erfundenen kölschen.
//    • Spiel (seit den Häuserzeilen, 22.11.2026): keine festen Einwohner- und Kulissenplätze und keine Startgrundstücke. Zwischen den Straßen
//      gibt es nur Bauzonen aus dem Raster (Koeln.Zonen.cs); die Häuserzeilen rechnet der Kern aus Bauzonen und Straßen (Stadtkarte.Fronten).
//      Fest stehen nur die Märkte, Dom, Rathaus, Hafen, Zollstelle, Stapelhaus und Rheinkran. Umlandbetriebe an den Landstraßen (die der
//      KI-Häuser an den Straßen nahe den Märkten), Vorkommen.
//    • Gelände: Terrasse der Altstadt mit Hochufer zum Rhein, sanft ansteigend nach Westen (Ville), Bergisches Land im Osten.
//    • Rand (300 m): Kölner Bucht (Felder), Ville und Königsforst (Wald), im Dunst.
// ═════════════════════════════════════════════════════════════════════════════

public sealed partial class Koeln : Stadtskript
{
    public override string Kennung => "koeln";
    public override string Stadt => "Köln";
    public override string Beschreibung => "Köln: Rhein, Mauerhalbkreis mit Toren, drei Marktplätze, Dom, Hafen, Deutz, Gelände, Häuserzeilen aus Bauzonen";
    public override (double Breite, double Tiefe) Groesse => (700, 450);

    // ── Maße ─────────────────────────────────────────────────────────────────
    private const double Cx = 24;       // Mitte des Mauerhalbkreises (x); z = 0
    private const double R = 150;       // Radius der Stadtmauer
    private const double WallR = 138;   // Radius der Wallstraße innerhalb der Mauer
    private const double Ufer = 60;     // das linke Rheinufer (Wasserlinie) bei x = 60
    private const double RheinX = 37;   // Rheingasse
    // Dom-Mitte und Domplatz (der Block zwischen den vier Hauptstraßen, Straßenrand 2,5 m): kein Bauland, Pflaster
    private const double DomX = 2, DomZ = 28;
    private const double DomplatzX0 = -31.5, DomplatzX1 = 34.5, DomplatzZ0 = 10.5, DomplatzZ1 = 44.5;
    private const double HoheX = -34;   // Hohe Straße
    private const double MarktVonMauer = 40; // so weit liegt die Mitte der beiden Plätze an der Rheingasse innerhalb der Mauer (bis 1.11.2026 25 m: der Platz am Tor)

    /// <summary>Ein Marktplatz: Name (wie in Köln), wie man „an ihm“ sagt (für den Namen der Werkstatt), Kennung nach der Lage, Mitte.</summary>
    private sealed record Marktort(string Name, string Dativ, string Kennung, Kartenort Ort);

    // Die drei Marktplätze (Entscheidung des Nutzers 31.10.2026): zwei an den Enden des Mauerhalbkreises, wo er auf den Rhein trifft, der dritte
    // in Deutz an der Kreuzung von Deutzer Freiheit und Kirchstraße. Seit 1.11.2026 (Wunsch des Nutzers) liegen die beiden an der Rheingasse etwas
    // weiter zur Stadtmitte, so dass zwischen Mauer und Platz eine Hausreihe steht: hinter dem Tor die Wallstraße, dann Häuser zu beiden Seiten der
    // Rheingasse, dann der Platz (vorher berührte die Wallstraße den Platz). Die Rheingasse läuft über beide Plätze; am Heumarkt kommt von Westen
    // der Malzbüchel an (der Platz ist eine Kreuzung, wie der Neumarkt).
    // Die Namen stehen nur hier – sollen sie die Plätze tauschen, genügt es im Skript, Name und Dativ zu tauschen (die Kennung bleibt bei der
    // Lage; dazu die eine Zeile mit den Namen in MarktplaetzeTests und die Doku, die die Plätze beschreibt).
    // Reihenfolge = Reihenfolge in der Karte: Der erste ist der Platz des Spielers (im Bild „der Markt“, bei Gleichstand der Wege der erste).
    private static readonly Marktort MarktSued = new("Heumarkt", "am Heumarkt", "MarktSued", P(39, 103.5));
    private static readonly Marktort MarktNord = new("Alter Markt", "am Alten Markt", "MarktNord", P(RheinX, -(R - MarktVonMauer)));
    private static readonly Marktort MarktDeutz = new("Neumarkt", "am Neumarkt", "MarktDeutz", P(170, 6));
    private static readonly Marktort[] Maerkte = { MarktSued, MarktNord, MarktDeutz };

    /// <summary>Mitte des Kölner Rathauses (seit 9.11.2026 am Alter Markt): x 21 … 34 (2,8 m zur Rheingasse), z −91,8 … −69,8 (3,2 m zu Unter Fettenhennen; 0,4 m weiter südlich als nötig, damit die Restflächen-Füllung ihren Taubenschlag behält).</summary>
    private static readonly Kartenort RathausAmMarkt = P(27.5, -80.8);

    private readonly Dictionary<string, EntwurfWeg> _strassen = new();
    private EntwurfMauer _stadtmauer = null!, _deutzer = null!;

    private static Kartenort Bogen(double grad, double r)
    {
        var a = grad * Math.PI / 180;
        return P(Cx - r * Math.Sin(a), -r * Math.Cos(a));
    }

    protected override void Anlegen()
    {
        E.GroesseSetzen(700, 450, P(-50, 25));
        E.SpielbarSetzen(true);
        E.BeschreibungSetzen("Eine große Stadt am Rhein: ein Mauerhalbkreis mit Toren, der Dom im Herzen, drei Marktplätze und gegenüber, über die Brücke, das ummauerte Deutz.");
        E.VorlageSetzen("Köln um 1400 (Dom fertig gebaut, Alternativgeschichte), auf etwa ein Zehntel verkleinert; Lage der Wahrzeichen und Straßennamen nach der Stadt");
        E.FiktionHinzufuegen("Rheinbrücke nach Deutz: Die erste feste Brücke gab es erst 1859; hier gehört sie zum Spielfeld (Fiktion).");
        E.FiktionHinzufuegen("Der Maßstab ist etwa 1 : 10; Märkte, Kirchen und Gassen sind so gerückt, dass sie ins Spiel passen. Nebengassen und Hausnamen sind erfunden.");
        E.FiktionHinzufuegen("Die drei Märkte liegen nicht an ihrer echten Stelle (Heumarkt und Alter Markt nebeneinander am Rathaus, der Neumarkt am Westende der Schildergasse; Deutz hatte keinen): Zwei stehen an den Enden der Mauer am Rhein, einer in Deutz.");
        E.FiktionHinzufuegen("Das Stapelhaus steht hier schon um 1400 (das echte entstand 1558–61 und hatte Zinnen): eine lange Halle mit Treppengiebeln, Gemeinschaftswerk von Menschen und Zwergen, davor die Stadtwaage. Am Rathaus wird schon der Ratsturm gebaut (1407–1414).");
        E.FiktionHinzufuegen("Der Rhein ist 60–100 m breit (in Wirklichkeit 350–400 m); der Duffesbach läuft hier als Graben vor der Südmauer und mündet hinter dem Bayentor.");
        E.FiktionHinzufuegen("Der Dom steht hier mitten in der Altstadt an einem großen Domplatz (in Wirklichkeit am Rhein im Norden); die anderen Kirchen Kölns (Groß St. Martin, St. Gereon, St. Aposteln, St. Severin, St. Kunibert) fehlen: Köln hat im Spiel nur den Dom.");

        Wasser();
        Gelaende();
        Mauern();
        Strassen();
        Wahrzeichen();
        Umland();
        Arbeitsstellen();
        Weg(Wegklasse.Haupt, "Rheingasse Süd", P(RheinX, HeumarktSuedkante), P(RheinX, R)); // als letzter Weg: Die Nummern der anderen bleiben
        KreuzungenVerbinden();
        LagenVorbereiten();
        Bauzonen();
        TorstreckenAnlegen();
        Natur();
        Boden();
        Start();
        // Der Blick beim Start: auf den Heumarkt, den Platz des Spielers (seit den Häuserzeilen, 22.11.2026, gibt es keine festen Startgrundstücke mehr)
        E.KameraStartSetzen(P(Math.Round(MarktSued.Ort.X), Math.Round(MarktSued.Ort.Z)), 130);
        E.RandVorschlagen(1, ersetzen: false);
    }

    // ── Hilfen ───────────────────────────────────────────────────────────────

    private EntwurfWeg Weg(Wegklasse klasse, string name, params Kartenort[] punkte)
    {
        var w = E.WegAnlegen(klasse, punkte, glatt: false, name: name, einrasten: false);
        _strassen[name] = w;
        return w;
    }

    private EntwurfWeg WegGlatt(Wegklasse klasse, string name, params Kartenort[] punkte)
    {
        var w = E.WegAnlegen(klasse, punkte, glatt: true, name: name, einrasten: false);
        _strassen[name] = w;
        return w;
    }

    /// <summary>Ein Gebäude mit Namen und – wenn es ein Wahrzeichen ist – einer sprechenden Kennung (sonst die laufende des Entwurfs).</summary>
    private EntwurfGebaeude Haus(string katalog, string name, double x, double z, double drehung = 0, string? kennung = null)
    {
        var g = E.Setzen(katalog, x, z, drehung);
        E.Umbenennen(g.Kennung, name);
        if (kennung is not null) E.KennungSetzen(g.Kennung, kennung);
        return g;
    }

    // ── Wasser ───────────────────────────────────────────────────────────────

    private void Wasser()
    {
        // Rhein: fließt nach Norden (die Linie beginnt im Süden), das linke Ufer bleibt bei x = 60, das rechte wandert mit der Breite
        var rhein = new (double Z, double Breite)[]
        {
            (550, 100), (430, 98), (310, 92), (210, 84), (125, 76), (62, 68), (8, 60), (-62, 64), (-140, 72), (-230, 80), (-340, 86), (-500, 90),
        };
        var fluss = E.FlussAnlegen(rhein.Select(r => P(Ufer + r.Breite / 2, r.Z)).ToList(), "fluss", 0, "Rhein");
        for (var i = 0; i < rhein.Length; i++) E.FlussBreiteSetzen(fluss, i, rhein[i].Breite);
        E.FlussStroemungSetzen(fluss, 1.2);

        // Duffesbach: kommt von Westen und läuft als Graben 15 m vor der Südmauer (Radius 165 um die Mitte des Halbkreises) zum Rhein, hinter
        // dem Bayentor in den Strom (bis 31.10.2026 quer durch die Südstadt; dort liegt jetzt der Südplatz). An der Bonner Straße vor dem
        // Severinstor eine Holzbrücke, am Leinpfad eine Furt.
        var bach = E.FlussAnlegen(new[]
        {
            P(-215, 150), P(-150, 130), P(-100, 116), P(-82, 127), P(-60, 142), P(-36, 154), P(-20, 159), P(-4, 163), P(12, 165), P(37, 167),
            P(62, 168), P(90, 169),
        }, "bach", 3, "Duffesbach");
        E.FlussStroemungSetzen(bach, 0.6);
        E.FlussTiefeSetzen(bach, 6, 0.9);   // tief genug für eine Holzbrücke an der Bonner Straße, sonst Furten
    }

    // ── Gelände ──────────────────────────────────────────────────────────────

    private void Gelaende()
    {
        // Terrasse der Altstadt: ein Plateau 4 m über dem Rhein, von dort ein gleichmäßiges Gefälle (4,4 %) bis zum Rhein – das Hochufer.
        // Das Plateau ist ein großer Tupfer (Radius 200 m um −170 | 0), die Rampe legt von x = −60 bis x = 30 die schiefe Ebene darüber,
        // für die ganze Stadt von Norden bis Süden; ab x = 30 liegt alles auf Höhe des Flusses.
        E.GelaendePinseln(new Pinsel(Pinselart.Heben, 200, 4, Kante: 0.12), new[] { P(-170, 0) });
        E.Rampe(P(-60, 0), P(30, 0), 360, 40);
        // nach Westen sanft ansteigend: Kölner Bucht und Ville
        Huegel(P(-430, 90), 230, 7);
        // im Randstreifen: Ville im Westen, Bergisches Land im Osten, flache Rheinebene dazwischen
        Huegel(P(-640, -90), 180, 30);
        Huegel(P(-640, 210), 170, 26);
        Huegel(P(-560, 390), 150, 18);
        Huegel(P(-600, -330), 160, 16);
        Huegel(P(430, -330), 200, 42);
        Huegel(P(520, -110), 190, 38);
        Huegel(P(390, -430), 150, 30);
        Huegel(P(520, 160), 190, 30);
        Huegel(P(450, 360), 170, 26);
        Huegel(P(340, 470), 140, 20);
        Huegel(P(-330, 480), 140, 10);
        DuffesbachBett();
    }

    /// <summary>
    /// Bett des Duffesbachs bis zum Rhein (Nutzer 09.12.2026, „Wasser W1–W5 nach Empfehlung“): Der Bach lag bis zur Mündung auf dem Spiegel −0,45 m, der Rhein
    /// auf −1,00 m, die Fläche des Baches fiel in der Darstellung 0,55 m auf den Fluss hinab. Das Gelände unter den letzten rund 30 m des Baches sinkt
    /// darum gleichmäßig von 0 auf −0,6 m (kleine Ebnungen mit Zielhöhe, weich überlappt); der Kern legt den Spiegel dann von selbst auf −1,0 m,
    /// und der Bach mündet auf der Höhe des Flusses.
    /// </summary>
    private void DuffesbachBett()
    {
        var stufen = new (double X, double Z, double Hoehe)[]
        {
            (30, 166.8, -0.06), (36, 167.2, -0.2), (42, 167.4, -0.36), (48, 167.7, -0.5), (54, 168, -0.62),
        };
        foreach (var (x, z, hoehe) in stufen)
            E.GelaendePinseln(new Pinsel(Pinselart.Ebnen, 6, 1, Kante: 0.8, Zielhoehe: hoehe), new[] { P(x, z) });
    }

    // ── Mauern ───────────────────────────────────────────────────────────────

    private void Mauern()
    {
        var linie = new List<Kartenort> { P(50, -R) };
        for (var a = 0; a <= 180; a += 6) linie.Add(Bogen(a, R));
        linie.Add(P(50, R));
        // Kölner Mauerbaukasten (Paket 3 der Wahrzeichen): eigene Torburgen für Eigelstein-, Hahnen- und Severinstor, der Bayenturm am Südende
        // am Rhein; die Darstellung wählt das Teil nach dem Namen des Tors (Stadtansicht.Mauer.cs), die übrigen Tore bleiben die allgemeine Torburg
        // Die fünf Tore des Halbkreises stehen hier noch auf einer Ecke der Linie; TorstreckenAnlegen begradigt die Mauer dort nach den Bauzonen.
        _stadtmauer = E.MauerAnlegen(linie, geschlossen: false, name: "Stadtmauer", katalog: "stadtmauer_koeln");
        foreach (var (name, ort) in new[]
        {
            ("Kunibertstor", P(RheinX, -R)), ("Eigelsteintor", Bogen(18, R)), ("Ehrentor", Bogen(60, R)), ("Hahnentor", Bogen(90, R)),
            ("Weyertor", Bogen(120, R)), ("Severinstor", Bogen(162, R)), ("Bayentor", P(RheinX, R)),
        })
            E.TorSetzen(_stadtmauer, ort.X, ort.Z, name);

        // Deutz: kleine Mauer um den Brückenkopf, zum Rhein hin offen. Ihre Enden am Rhein seit 1.11.2026 bei x = 128,5 statt 130: Die Stadtansicht
        // zählt zur Stadt, was innerhalb der (zum Rhein hin geschlossen gedachten) Linie liegt (so auch der Kern für die Häuserzeilen von Deutz).
        _deutzer = E.MauerAnlegen(new[] { P(128.5, -48), P(212, -46), P(214, 40), P(128.5, 42) }, geschlossen: false, name: "Deutzer Mauer");
        E.TorSetzen(_deutzer, 172, -47, "Deutzer Nordtor");
        E.TorSetzen(_deutzer, 213, -3, "Deutzer Osttor");
        E.TorSetzen(_deutzer, 172, 41, "Deutzer Südtor");
    }

    /// <summary>So nah neben der Tormitte (Meter) steckt eine Mauerecke noch in der Torburg: im Torbau (am schmalsten am Severinstor, 8 m breit) oder im Rundturm der allgemeinen Torburg.</summary>
    private const double ImTorbau = 3.8;

    /// <summary>
    /// Gerade Mauer an den Toren des Halbkreises (25.12.2026): Eigelstein-, Ehren-, Hahnen-, Weyer- und Severinstor stehen auf einer Ecke der Linie.
    /// Dort kürzt der <see cref="Mauerplan"/> nur eine der beiden Strecken, das erste Mauerstück der anderen stand in der Durchfahrt. Darum kommen
    /// statt dieser Ecke zwei, links und rechts vom Tor (<see cref="EckeNeben"/>). Tore und Wege bleiben genau an ihrem Ort. Erst nach den Bauzonen:
    /// Neben den Toren rückt die Mauer bis 0,4 m nach außen (am Eigelsteintor 0,8 m), und der Raster nähme sonst einzelne Felder dazu.
    /// </summary>
    /// <remarks>
    /// Die Mauer im Tor steht quer zum Halbmesser. Nur das Eigelsteintor behält seine Richtung, die Flucht der Mauer zum Rhein hin: 3 Grad weiter
    /// gedreht, fährt der Große Pferdekarren vom Hof der Gießerei an der Neusser Straße 0,3 statt 0,1 m in die Ecke der Werkstatt (KarrenTorTests).
    /// </remarks>
    private void TorstreckenAnlegen()
    {
        foreach (var (name, tor) in _stadtmauer.Tore.Select(t => (t.Name, t.Punkt)).ToList())
        {
            var ecken = _stadtmauer.Ecken.ToList();
            var ecke = ecken.FindIndex(p => p.Abstand(tor) < 0.1);
            if (ecke < 0) continue;   // Kunibertstor und Bayentor stehen schon auf einer geraden Strecke
            var (x, z) = (-tor.Z / R, (tor.X - Cx) / R);   // Richtung der Mauer im Tor, zur vorigen Ecke hin
            if (name == "Eigelsteintor")
            {
                var (rhein, weit) = (ecken[ecke - 1], ecken[ecke - 1].Abstand(tor));
                (x, z) = ((rhein.X - tor.X) / weit, (rhein.Z - tor.Z) / weit);
            }
            var (davor, danach) = (EckeNeben(tor, x, z), EckeNeben(tor, -x, -z));
            E.MauerEckeEinfuegen(_stadtmauer, ecke + 1, danach.X, danach.Z);
            E.MauerEckeEinfuegen(_stadtmauer, ecke, davor.X, davor.Z);
            E.MauerEckeLoeschen(_stadtmauer, ecke + 1);   // die alte Ecke im Tor
        }
    }

    /// <summary>
    /// Die Mauerecke neben einem Tor in einer Richtung (Einheitsvektor): so weit weg, wie die Mauerstücke vor
    /// einem Tor enden (<see cref="Mauerplan.TorAbstand"/>). Am Hang steht die Torburg waagrecht, ihr Mauerstumpf hinge auf der Talseite über dem Boden
    /// (Eigelstein- und Severinstor 0,3 m). Dort läuft die Mauer weiter bis in den Torbau und schließt den Spalt.
    /// </summary>
    private Kartenort EckeNeben(Kartenort tor, double x, double z)
    {
        Kartenort Bei(double meter) => P(tor.X + x * meter, tor.Z + z * meter);
        double Boden(Kartenort p) => E.Gelaendeform.Hoehe(p.X, p.Z);
        var aussen = Bei(Mauerplan.TorAbstand);
        return Boden(tor) - Boden(aussen) > 0.1 ? Bei(ImTorbau) : aussen;
    }

    // ── Straßen ──────────────────────────────────────────────────────────────

    private void Strassen()
    {
        double ZWall(double x, bool nord) => (nord ? -1 : 1) * Math.Sqrt(WallR * WallR - (x - Cx) * (x - Cx));

        // Hauptstraßen in der Altstadt
        Weg(Wegklasse.Haupt, "Rheingasse", P(RheinX, -R), P(RheinX, HeumarktNordkante));   // endet am Heumarkt, südlich davon die Rheingasse Süd
        Weg(Wegklasse.Haupt, "Hohe Straße", P(HoheX, ZWall(HoheX, true)), P(HoheX, ZWall(HoheX, false)));
        Weg(Wegklasse.Haupt, "Eigelstein", Bogen(18, R), Bogen(18, WallR), P(-27, -118), P(HoheX, -110));
        Weg(Wegklasse.Haupt, "Ehrenstraße", Bogen(60, R), Bogen(60, WallR), P(-80, -45), P(-72, -20));
        Weg(Wegklasse.Haupt, "Hahnenstraße", Bogen(90, R), Bogen(90, WallR), P(-84, -8));
        Weg(Wegklasse.Haupt, "Schildergasse", P(-60, -8), P(HoheX, -8), P(0, -8));
        Weg(Wegklasse.Haupt, "Breite Straße", P(HoheX, -22), P(RheinX, -22));
        Weg(Wegklasse.Haupt, "Weyerstraße", Bogen(120, R), Bogen(120, WallR), P(-70, 64), P(HoheX, 57));
        Weg(Wegklasse.Haupt, "Bayenstraße", P(HoheX, 57), P(RheinX, 57));
        // Severinstraße bis zur Breiten Straße; Schildergasse und Brückenstraße münden in sie (bis 31.10.2026 endeten alle drei am Heumarkt im Ursprung)
        Weg(Wegklasse.Haupt, "Severinstraße", Bogen(162, R), Bogen(162, WallR), P(-15.5, R - MarktVonMauer), P(-14, 100), P(-7.7, 57));
        Weg(Wegklasse.Haupt, "Marzellenstraße", P(0, -22), P(0, -8), P(0, 8));
        // Malzbüchel: von der Severinstraße zum Heumarkt, bis zur Rheingasse in seiner Mitte (seit 1.11.2026; vorher berührte der Kartäuserwall
        // den Platz – dort fuhr das dritte Startgrundstück des Heumarkts zum Platz)
        Weg(Wegklasse.Haupt, "Malzbüchel", P(-15.5, R - MarktVonMauer), P(HeumarktWestkante, R - MarktVonMauer));
        // Die Brückenstraße reicht bis x = 56 (2 m vor dem Ufer), die Rheinbrücke ab dort 6,4 m breit statt 5 (Klappbrücke, 15.11.2026: lichte Fahrbahn
        // des Modells; zwei Pferdekarren brauchen 6,0 m). Früher beginnt sie nicht: Die Werkstatt der Hofstelle R2 lässt nur 5 m Straße zu; sie endet bei x = 124 (2 m hinter dem Ufer), damit die Start-Hofstelle S8 an der Deutzer Freiheit nicht rückt.
        Weg(Wegklasse.Haupt, "Brückenstraße", P(0, 8), P(56, 8));
        E.WegBreiteSetzen(Weg(Wegklasse.Haupt, "Rheinbrücke", P(56, 8), P(124, 8)), 6.4);
        // Trankgasse und Krähenpforte bis 1.11.2026 9 m weiter nördlich (z = −70): Dort liegt jetzt das Startgrundstück an der Stadtseite des Alter Markts
        Weg(Wegklasse.Gasse, "Trankgasse", P(HoheX, -61), P(RheinX, -61));
        Weg(Wegklasse.Gasse, "Hammergasse", P(-80, -45), P(HoheX, -45));
        // Unter Fettenhennen (Name einer Straße am echten Dom): eine Hauptstraße vom Alter Markt nach Westen in den Hof zwischen Dom und S4, an ihr
        // ein Werkstatt-Bauplatz (seit 1.11.2026, Koeln.Bauplaetze.cs). Sie beginnt auf der Rheingasse im Platz, damit sie im Netz hängt.
        Weg(Wegklasse.Haupt, "Unter Fettenhennen", P(RheinX, -101), P(24, -95), P(-3, -95));

        // Nebengassen mit erfundenen Namen (nur Fußgänger)
        Weg(Wegklasse.Haupt, "Engelspforte", P(HoheX, -112), P(24, -112), P(RheinX, -110));   // endet in der Mitte des Alten Markts (keine zweite Marktlinie)
        Weg(Wegklasse.Gasse, "Domgasse West", P(HoheX, DomZ), P(DomX - 17 - 0.5, DomZ));
        Weg(Wegklasse.Gasse, "Domgasse Nord", P(DomX, 8), P(DomX, DomZ - 7 - 0.5));
        Weg(Wegklasse.Gasse, "Domgasse Süd", P(11, 57), P(11, DomZ + 7 + 0.5));
        Weg(Wegklasse.Gasse, "Domgasse Ost", P(RheinX, DomZ), P(DomX + 17 + 0.5, DomZ));
        Weg(Wegklasse.Gasse, "Wollgasse", P(-62, 4), P(-56, 40), P(-50, 60.1));

        // Wallstraßen innerhalb der Mauer
        Weg(Wegklasse.Wall, "Kunibertswall", P(RheinX, -WallR), P(Cx, -WallR), Bogen(6, WallR), Bogen(12, WallR), Bogen(18, WallR), Bogen(24, WallR), Bogen(30, WallR),
            Bogen(36, WallR), Bogen(42, WallR), Bogen(48, WallR), Bogen(54, WallR), Bogen(60, WallR));
        Weg(Wegklasse.Wall, "Mauritiuswall", Bogen(60, WallR), Bogen(66, WallR), Bogen(72, WallR), Bogen(78, WallR), Bogen(84, WallR), Bogen(90, WallR),
            Bogen(96, WallR), Bogen(102, WallR), Bogen(108, WallR), Bogen(114, WallR), Bogen(120, WallR));
        Weg(Wegklasse.Wall, "Kartäuserwall", Bogen(120, WallR), Bogen(126, WallR), Bogen(132, WallR), Bogen(138, WallR), Bogen(144, WallR), Bogen(150, WallR),
            Bogen(156, WallR), Bogen(162, WallR), Bogen(168, WallR), Bogen(174, WallR), Bogen(180, WallR), P(RheinX, WallR));

        // Rheinufer: Leinpfade vor den Ufertoren
        WegGlatt(Wegklasse.Leinpfad, "Leinpfad Nord", P(RheinX, -R), P(45, -175), P(51, -200), P(52, -300), P(51, -499));
        WegGlatt(Wegklasse.Leinpfad, "Leinpfad Süd", P(RheinX, R), P(45, 175), P(50, 200), P(51, 300), P(51, 549));

        // Landstraßen
        WegGlatt(Wegklasse.Land, "Aachener Straße", Bogen(90, R), P(-190, 6), P(-260, 14), P(-340, 24), P(-430, 34), P(-520, 48), P(-699, 70));
        WegGlatt(Wegklasse.Land, "Venloer Straße", Bogen(60, R), P(-170, -85), P(-250, -100), P(-340, -118), P(-440, -140), P(-560, -165), P(-699, -195));
        WegGlatt(Wegklasse.Land, "Neusser Straße", Bogen(18, R), P(-28, -190), P(-40, -250), P(-58, -340), P(-75, -420), P(-90, -499));
        WegGlatt(Wegklasse.Land, "Luxemburger Straße", Bogen(120, R), P(-165, 115), P(-225, 165), P(-285, 230), P(-350, 310), P(-430, 420), P(-520, 549));
        WegGlatt(Wegklasse.Land, "Bonner Straße", Bogen(162, R), P(-14, 190), P(-4, 250), P(6, 330), P(14, 440), P(20, 549));

        // Deutz
        Weg(Wegklasse.Haupt, "Deutzer Freiheit", P(124, 8), P(126, 8), P(170, 6), P(213, -3));
        Weg(Wegklasse.Haupt, "Deutzer Kirchstraße", P(172, -47), P(170, 6), P(172, 41));
        WegGlatt(Wegklasse.Land, "Bensberger Straße", P(213, -3), P(270, -10), P(350, -25), P(450, -45), P(550, -70), P(599, -85));
        WegGlatt(Wegklasse.Land, "Mülheimer Weg", P(172, -47), P(160, -110), P(150, -160), P(146, -200), P(160, -300), P(175, -400), P(190, -499));
        WegGlatt(Wegklasse.Land, "Siegburger Straße", P(172, 41), P(180, 120), P(200, 200), P(260, 300), P(380, 420), P(500, 540));
        DeutzerGassen();   // Urbanusgasse und Abteigasse in der Südhälfte (seit 1.11.2026, Koeln.Deutz.cs)

        E.FaehreSetzen(P(51, -200), P(146, -200), "Fähre Mülheim");
    }

    // ── Wahrzeichen ──────────────────────────────────────────────────────────

    private void Wahrzeichen()
    {
        // Drei Marktplätze, ein Stadtmarkt (Entscheidung des Nutzers vom 31.10.2026): an den Enden der Mauer am Rhein (seit 1.11.2026 mit einer
        // Hausreihe vor dem Tor) und in Deutz
        foreach (var m in Maerkte) Haus(m == MarktSued ? Stadtkarte.MarktringKatalog : Stadtkarte.MarktKatalog, m.Name, m.Ort.X, m.Ort.Z, kennung: m.Kennung);
        HeumarktAnschliessen(); // Marktplatz mit Ringfahrbahn (Koeln.Heumarkt.cs)
        MarktPflastern();
        ZiehbrunnenSetzen();   // vier feste Brunnen in den Gassen (Koeln.Brunnen.cs)

        // Kölner Rathaus (Paket 3: Saalbau mit dem Hansasaal und der Ratsturm im Bau, 22 × 13 m) am Alter Markt wie in Köln (Entscheidung des
        // Nutzers, 9.11.2026; bis dahin bei −20 | −44 in der Altstadt): südlich des Platzes zwischen Unter Fettenhennen, Rheingasse und Trankgasse,
        // die Vorhalle zur Rheingasse (Drehung 90), der Ratsturm im Bau am Südende. Die Häuser um ihn bilden Zeilen (Bauzonen).
        Haus("koelner_rathaus", "Rathaus", RathausAmMarkt.X, RathausAmMarkt.Z, 90, "Rathaus");
        Haus("koelner_dom", "Dom", DomX, DomZ, 270, "Dom");
        // Nur der Dom (Entscheidung des Nutzers, 21.11.2026; löst „Dom und drei Kirchen“ vom 11.11.2026 ab): in der Mitte der Altstadt im Block zwischen
        // Hohe Straße, Rheingasse, Brückenstraße und Bayenstraße, Chor nach Osten, Türme und Westportal zur Domgasse West. Groß St. Martin, St. Gereon,
        // St. Aposteln, St. Severin und St. Kunibert stehen nicht mehr in Köln (ihre Modelle bleiben im Katalog für andere Städte); ihre Flächen und
        // der Hof am alten Domstandort (6 | −112) füllt das Bauzonen-Raster. Der Domplatz ist der ganze Block (kein Bauland, Pflaster).
        DomplatzPflastern();

        // Rheinufer: Hafen, Kran und Zollstelle mit dem Rücken zum Wasser (Kran und Zollstelle südlich des Hafens), das Stapelhaus am Ufer (seit Paket 3 der Wahrzeichen ein eigenes Modell, 26 × 16 m statt des Lagerschuppens;
        // die Stadtwaage zur Rheingasse, die Giebel zum Rhein) und südlich davon der Rheinkran, ein Schwimmkran wie in Köln belegt
        Haus("hafenplatz", "Rheinhafen", 51, -54, 270, "Rheinhafen");
        Haus("zollstelle", "Zollstelle", 54, -24, 270, "Zollstelle");
        Haus("stapelhaus", "Stapelhaus", 50, 30, 270, "Stapelhaus");
        Haus("rheinkran", "Rheinkran", 54, 56, 270, "Rheinkran");
    }

    /// <summary>Pflaster auf den Domplatz (Block x −31,5 … 34,5, z 10,5 … 44,5): derselbe Pinsel wie beim Marktpflaster (Umbauten/Marktpflaster.cs).</summary>
    private void DomplatzPflastern()
    {
        var strich = new List<Kartenort>();
        var hin = true;
        for (var z = DomplatzZ0; z <= DomplatzZ1 + 1e-9; z += 1.0)
        {
            strich.Add(P(hin ? DomplatzX0 : DomplatzX1, z));
            strich.Add(P(hin ? DomplatzX1 : DomplatzX0, z));
            hin = !hin;
        }
        E.BodenMalen(new Bodenpinsel(Bodentextur.Pflaster, 1.0, 1, 0.25, Deko: false), strich);
    }
}
