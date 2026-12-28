using Godot;

namespace Reichsgilde;

/// <summary>
/// Höfe hinter den Werkstätten – ein Teil der <c>partial class Stadtansicht</c> (Bauplan „Hof der Schmiede“, 25.12.2026). Was wo steht, sagt
/// <c>game/daten/hoefe.json</c> (<see cref="Hofplan"/>). Je Eintrag werden einmal ein Nahnetz, ein Fernnetz und je ein Schattennetz gebacken
/// (<see cref="Fuellnetz"/>); alle Betriebe des Berufs teilen sie. <see cref="HofSetzen"/> hängt nur Knoten an: „Hofbau“ <b>neben</b> das Haus, in dessen
/// Lage – nicht darunter (das Baugerüst misst alles unter dem Haus) und nicht „Hof“ (so heißt der Halteplatz der Karren). Zum Hof gehören das Bodenbild
/// (solange es liegt, ist der Bodenfleck des Hauses unsichtbar), die Glut des Ofens als eigene Kopie je Haus und sein Rauch. Verkauf, Abriss und ein
/// neues Haus nehmen den Hof mit der Gruppe des Betriebs mit; ein leeres Haus bekommt keinen.
/// Ab Stufe 2 gehört ein <b>Tor</b> im Zaun dazu (Knoten „Tor“ im Hofbau, <see cref="HofTorPruefen"/>): mit Stufen, wenn der Boden dahinter abfällt;
/// ohne Platz dahinter oder mit mehr als sechs Stufen steht der Zaun wie ohne Tor.
/// </summary>
public partial class Stadtansicht
{
    private const string HofDatei = "res://daten/hoefe.json";
    private Hofplan? _hofplan;
    private readonly Dictionary<Hofplan.Hof, HofNetze> _hofNetze = new();
    private readonly List<Decal> _hofBilder = new();

    /// <summary>Die gebackenen Netze eines Eintrags, dazu sein Bodenbild; die Zahlen sind die Flächen „Glut“ darin (−1: keine).</summary>
    private sealed record HofNetze(Mesh? Nah, Mesh? Fern, Mesh? SchattenNah, Mesh? SchattenFern, StandardMaterial3D? Glut, int GlutNah, int GlutFern, Texture2D? Bodenbild);

    /// <summary>Tor und Stufen einer Höhe, einmal gebacken.</summary>
    private sealed record TorNetze(Mesh? Nah, Mesh? Fern, Mesh? SchattenNah, Mesh? SchattenFern);

    /// <summary>Gebackene Tore je Modell, Lage, Stufenzahl und Stufenhöhe (cm); Ausbaustufen mit gleichem Tor teilen sich eines.</summary>
    private readonly Dictionary<(string? Datei, Hofplan.Torlage Tor, int Stufen, int HoeheCm), TorNetze> _torNetze = new();

    /// <summary>Gerade aufgestellte Höfe, deren Tor im nächsten Bild entsteht (eines je Bild): So bleibt <see cref="HofSetzen"/> beim Ausbau unter 2 ms.</summary>
    private readonly Queue<(BetriebsAnsicht Betrieb, ulong Bild)> _torBald = new();
    /// <summary>Das Tor der Schmiede, die gerade für eine neue Stufe abgerissen wird (Stadtansicht.cs, Modellwechsel): Der neue Hof stellt es gleich wieder auf.</summary>
    private (Hofplan.Torlage Tor, (int Stufen, int HoeheCm) Stand)? _torUebergabe;

    /// <summary>Der Hof eines gezeigten Betriebs.</summary>
    private sealed class BetriebsHof
    {
        public required Node3D Knoten { get; init; }
        public required Hofplan.Hof Eintrag { get; init; }
        /// <summary>Der Knoten des Tores und wofür er gebaut ist (Stufen, Stufenhöhe in cm); null: kein Tor.</summary>
        public Node3D? Tor { get; set; }
        public (int Stufen, int HoeheCm)? TorStand { get; set; }
        /// <summary>Die eigene Glut des Ofens und ihre volle Stärke; null ohne Ofen.</summary>
        public StandardMaterial3D? Glut { get; set; }
        public float GlutAn { get; set; }
        public Decal? Bild { get; set; }
        /// <summary>Der Rauch entsteht erst im nächsten Bild (<see cref="HofTorNachSetzen"/>): So bleibt <see cref="HofSetzen"/> beim Ausbau kurz.</summary>
        public string? RauchSpaeter { get; set; }
        /// <summary>Die Bodenflecke des Hauses, die das Hofbild ersetzt.</summary>
        public List<Decal> Verdeckt { get; } = new();
    }

    private Hofplan HoefePlan()
    {
        if (_hofplan is not null) return _hofplan;
        var text = Godot.FileAccess.FileExists(HofDatei) ? Godot.FileAccess.GetFileAsString(HofDatei) : null;
        _hofplan = Hofplan.Lesen(text);
        if (_hofplan.Fehler is { } fehler) GD.PushWarning($"Höfe: {HofDatei} {fehler}. Es steht kein Hof.");
        if (_hofplan.Unbekannt.Count > 0) GD.PushWarning($"Höfe: {HofDatei} hat unbekannte Felder (Tippfehler?): {string.Join("; ", _hofplan.Unbekannt)}");
        return _hofplan;
    }

    /// <summary>
    /// Die Höfe der Berufe dieser Partie backen (samt Bodenbild), damit beim Aufstellen nichts stockt: vor den Betrieben (<see cref="Aufbauen"/>) und
    /// noch einmal, wenn die Wohnhäuser stehen (<see cref="WohnhaeuserSchritte"/>, unter dem Ladebild). Bei der Platzwahl hat der Spieler noch keine
    /// Werkstatt; darum zählt der Beruf seiner Wahl mit – sein erster Hof würde sonst beim Setzen im Spiel gerechnet. Würfeln die Häuser um ihre
    /// Plätze, stehen auch die Werkstätten der Rivalen noch aus (<see cref="Startwerkstaetten"/>).
    /// </summary>
    private void HoefeLaden()
    {
        foreach (var _ in HoefeSchritte()) { }
    }

    /// <summary><see cref="HoefeLaden"/> in Teilen, ein Hof je Teil (<see cref="WohnhaeuserSchritte"/>).</summary>
    private IEnumerable<int> HoefeSchritte()
    {
        if (_wirtschaft is not { } w) yield break;
        var plan = HoefePlan();
        var berufe = w.Betriebe.Where(b => b.InDerStadt).Select(b => b.Artdaten.Beruf);
        if (_spielerKonto is { } konto && w.Bauen.StartwahlVon(konto) is { } wahl && w.Daten.KenntArt(wahl.Werkstatt))
            berufe = berufe.Append(w.Daten.Art(wahl.Werkstatt).Beruf);
        berufe = berufe.Concat(Startwerkstaetten(w).Select(art => w.Daten.Art(art).Beruf));
        foreach (var hof in berufe.Distinct().SelectMany(plan.FuerBeruf).ToList())
        {
            HofNetzeVon(hof);
            if (hof.Tor is { } tor) TorNetzeVon(hof, tor, 0, 0); // das Tor auf ebenem Boden, die häufigste Form
            yield return Wohnbauregel.Getan;
        }
    }

    /// <summary>
    /// Die Netze eines Eintrags, einmal gebacken: die Stücke an ihre Lage bringen und je Stoff zusammenbacken. Fehlt ein Stück im Modell, gibt es eine
    /// Fehlerzeile und der Rest steht.
    /// </summary>
    private HofNetze HofNetzeVon(Hofplan.Hof hof)
    {
        if (_hofNetze.TryGetValue(hof, out var fertig)) return fertig;
        var uhr = Ladezeit.Uhr();
        FuellNetzeVorladen(hof.Teile.Where(t => hof.DateiVon(t) is not null)
            .SelectMany(t => new[] { (hof.DateiVon(t)!, t.Stueck), (hof.DateiVon(t)!, t.Stueck + "_Fern") }));
        var backer = new Fuellnetz();
        var (nah, fern) = (new Fuellnetz.Sammler(), new Fuellnetz.Sammler());
        foreach (var teil in hof.Teile)
        {
            var lage = new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(teil.Dreh)), new Vector3(teil.X, 0, teil.Z));
            HofStueckHinzu(backer, nah, fern, hof, hof.DateiVon(teil), teil.Stueck, lage);
        }
        var nahNetz = backer.Backen(nah);
        var fernNetz = backer.Backen(fern);
        var nahMitKanten = nahNetz is null ? null : _oberflaeche?.MitKanten(nahNetz) ?? nahNetz;
        var glutNah = HofFlaeche(nahMitKanten, "Glut");
        var glutFern = HofFlaeche(fernNetz, "Glut");
        var netze = new HofNetze(nahMitKanten, fernNetz,
            backer.BackenSchatten(nah, _fuellSchattenStoff), backer.BackenSchatten(fern, _fuellSchattenStoff),
            glutNah >= 0 ? nahMitKanten!.SurfaceGetMaterial(glutNah) as StandardMaterial3D : null, glutNah, glutFern, HofBodenbild(hof));
        _hofNetze[hof] = netze;
        Ladezeit.Dazu("Höfe: backen", uhr);
        return netze;
    }

    /// <summary>Ein Stück (und, wenn es eine gibt, seine Fernfassung) in die Sammler eines Hofes oder Tores legen.</summary>
    private void HofStueckHinzu(Fuellnetz backer, Fuellnetz.Sammler nah, Fuellnetz.Sammler fern, Hofplan.Hof hof, string? datei, string stueck, Transform3D lage)
    {
        if (datei is not null && Modell(datei) is null) return; // die Datei fehlt: das hat Modell() schon gemeldet
        if (datei is null || NaturNetz(datei, stueck, pflicht: false) is not { } netz)
        {
            GD.PushError($"Höfe: {(datei is null ? "keine Datei" : $"{datei}.glb hat keinen Knoten")} für „{stueck}“ ({hof.Beruf} Stufe {hof.Stufe}, {HofDatei}).");
            return;
        }
        HofFarbenEinrichten(netz);
        backer.Hinzu(nah, netz, lage);
        if (NaturNetz(datei, stueck + "_Fern", pflicht: false) is not { } weit) return; // ein kleines Stück ohne Fernfassung fehlt in der Ferne
        HofFarbenEinrichten(weit);
        backer.Hinzu(fern, weit, lage);
    }

    /// <summary>Tor und Stufen als ein Netz: das Tor an seinem Platz im Zaun, dahinter ab der Sockelkante die Stufen, jede eine Stufenhöhe tiefer.</summary>
    private TorNetze TorNetzeVon(Hofplan.Hof hof, Hofplan.Torlage tor, int stufen, int hoeheCm)
    {
        if (_torNetze.TryGetValue((hof.Datei, tor, stufen, hoeheCm), out var fertig)) return fertig;
        var uhr = Ladezeit.Uhr();
        var backer = new Fuellnetz();
        var (nah, fern) = (new Fuellnetz.Sammler(), new Fuellnetz.Sammler());
        HofStueckHinzu(backer, nah, fern, hof, hof.Datei, tor.Stueck, new Transform3D(Basis.Identity, new Vector3(tor.X, 0, tor.Z)));
        for (var i = 1; i <= stufen && tor.Stufe is { } stufe; i++)
            HofStueckHinzu(backer, nah, fern, hof, hof.Datei, stufe, new Transform3D(Basis.Identity, new Vector3(tor.X, -i * hoeheCm / 100f, tor.Kante - (i - 0.5f) * Hofplan.Auftritt)));
        var nahNetz = backer.Backen(nah);
        var netze = new TorNetze(nahNetz is null ? null : _oberflaeche?.MitKanten(nahNetz) ?? nahNetz, backer.Backen(fern),
            backer.BackenSchatten(nah, _fuellSchattenStoff), backer.BackenSchatten(fern, _fuellSchattenStoff));
        _torNetze[(hof.Datei, tor, stufen, hoeheCm)] = netze;
        Ladezeit.Dazu("Höfe: Tor backen", uhr);
        return netze;
    }

    /// <summary>
    /// Steht hier ein Tor, und wie (Stufen, Höhe in cm)? Null, wenn mehr als sechs Stufen nötig wären oder der Streifen dahinter verstellt ist: ein Haus,
    /// ein Kartenbau oder eine Mauer, mit Stufen auch ein Weg oder Wasser. Gärten, kleine Dinge und Nachbargerüste zählen nie. <paramref name="knoten"/>:
    /// der Hofbau, in dessen Lage (und Streckung) die Meter des Hausmodells zählen.
    /// </summary>
    private (int Stufen, int HoeheCm)? TorStandVon(Node3D knoten, Hofplan.Torlage tor)
    {
        var lage = knoten.GlobalTransform;
        var hausboden = lage.Origin.Y; // so hoch steht das Haus
        if (Hofplan.Torstufen(tor, (x, z) => { var w = lage * new Vector3(x, 0, z); return hausboden - PflanzenHoehe(w.X, w.Z); }) is not { } stufen) return null;
        if (stufen.Stufen > 0 && tor.Stufe is null) return null;
        var (xVon, xBis, zVon, zBis) = Hofplan.Torstreifen(tor, stufen.Stufen);
        var mitteStreifen = lage * new Vector3((xVon + xBis) / 2, 0, (zVon + zBis) / 2);
        var (quer, tief) = (lage.Basis.X, lage.Basis.Z);
        var (lq, lt) = (new Vector2(quer.X, quer.Z).Length(), new Vector2(tief.X, tief.Z).Length());
        var streifen = BauFreiraum.Um(mitteStreifen.X, mitteStreifen.Z, quer.X / lq, quer.Z / lq, tief.X / lt, tief.Z / lt, (xBis - xVon) / 2 * lq, (zBis - zVon) / 2 * lt);
        var mitte = new Vector2(lage.Origin.X, lage.Origin.Z);
        var hindernisse = BauHindernisse(mitte, 40).Where(h => h.Art is "Nachbar" or "Mauer" || stufen.Stufen > 0 && h.Art == "Weg");
        if (BauFreiraum.ImWeg(streifen, (mitte.X, mitte.Y), hindernisse) is not null) return null;
        return (stufen.Stufen, Mathf.RoundToInt(stufen.Hoehe * 100));
    }

    /// <summary>Das Tor eines Hofes neu prüfen und, nur wenn sich etwas ändert, seinen Knoten tauschen; der Hof selbst bleibt stehen.</summary>
    private void HofTorPruefen(BetriebsAnsicht a)
    {
        if (a.HofBau is not { Eintrag.Tor: { } tor } bau || !IsInstanceValid(bau.Knoten)) return;
        var stand = TorStandVon(bau.Knoten, tor);
        if (stand == bau.TorStand) return;
        bau.TorStand = stand;
        if (bau.Tor is { } alt)
        {
            bau.Knoten.RemoveChild(alt);
            alt.QueueFree();
            bau.Tor = null;
        }
        if (stand is { } neu) HofTorAufstellen(bau, tor, neu);
    }

    /// <summary>Den Knoten „Tor“ eines Hofes in diesem Stand bauen (Stufen, Stufenhöhe in cm).</summary>
    private void HofTorAufstellen(BetriebsHof bau, Hofplan.Torlage tor, (int Stufen, int HoeheCm) stand)
    {
        var netze = TorNetzeVon(bau.Eintrag, tor, stand.Stufen, stand.HoeheCm);
        var knoten = new Node3D { Name = "Tor" };
        HofNetz(knoten, "Nah", netze.Nah, nahSicht: true, schatten: false);
        HofNetz(knoten, "SchattenNah", netze.SchattenNah, nahSicht: true, schatten: true);
        HofNetz(knoten, "Fern", netze.Fern, nahSicht: false, schatten: false);
        HofNetz(knoten, "SchattenFern", netze.SchattenFern, nahSicht: false, schatten: true);
        bau.Knoten.AddChild(knoten);
        bau.Tor = knoten;
        bau.TorStand = stand;
    }

    /// <summary>Ein vorgemerktes Tor aufstellen und den Rauch anbringen (jedes Bild, aus <see cref="BaulandNachfuehren"/>), frühestens im Bild nach dem Hof.</summary>
    private void HofTorNachSetzen()
    {
        if (!_torBald.TryPeek(out var vorgemerkt) || Engine.GetProcessFrames() <= vorgemerkt.Bild) return;
        var a = _torBald.Dequeue().Betrieb;
        if (a.HofBau is { RauchSpaeter: { } rauch } bau && IsInstanceValid(bau.Knoten))
        {
            bau.RauchSpaeter = null;
            // raucht nur zur Arbeitszeit, wie die Kamine des Hauses, aber nur als dünne Fahne (kleiner Ofen, verdeckt nichts);
            // Sorte Esse, weil hellerer Rauch vor dem dunklen Fachwerk im Pixel-Look als Licht gewertet wird und weiß glitzert
            KamineAnbringen(bau.Knoten, rauch, a.Betrieb.Name, HofRauchAnteil, RauchSorte.Esse);
        }
        HofTorPruefen(a);
    }

    /// <summary>Alle Tore neu prüfen: wenn die Wohnhäuser stehen (<see cref="WohnhaeuserSchritte"/>) und nach Bau oder Abriss nebenan.</summary>
    private void HofToreAlle()
    {
        foreach (var a in _betriebe.Values) HofTorPruefen(a);
    }

    /// <summary>Wonach die Tore zuletzt geprüft wurden (<see cref="BaulandKennzahl"/> der belegten Flächen).</summary>
    private long _torNachbarn = long.MinValue;

    /// <summary>Einmal je Sekunde (aus <see cref="BaulandNachfuehren"/>): Hat sich nebenan etwas geändert, jedes Tor neu prüfen.</summary>
    private void HofToreNachfuehren()
    {
        if (!_betriebe.Values.Any(a => a.HofBau?.Eintrag.Tor is not null)) return;
        var stand = BaulandKennzahl(BaulandSperren(false));
        if (stand == _torNachbarn) return;
        _torNachbarn = stand;
        HofToreAlle();
    }

    /// <summary>Das Bodenbild eines Eintrags, mit den Netzen geladen und gehalten: Beim Hauswechsel kommt nichts von der Platte.</summary>
    private static Texture2D? HofBodenbild(Hofplan.Hof hof)
    {
        if (hof.Boden is not { } boden || BodenfleckOption == "0") return null;
        var pfad = $"res://assets/texturen/bodenflecke/{boden.Bild}.png";
        if (ResourceLoader.Exists(pfad)) return GD.Load<Texture2D>(pfad);
        GD.PushError($"Höfe: Bodenbild fehlt: {pfad}");
        return null;
    }

    /// <summary>Die Eckenfarben sichtbar machen (Stoff „Farben“, sonst sind die Stücke weiß).</summary>
    private static void HofFarbenEinrichten(Mesh netz)
    {
        for (var i = 0; i < netz.GetSurfaceCount(); i++)
            if (netz.SurfaceGetMaterial(i) is BaseMaterial3D { ResourceName: "Farben" } stoff) FarbenEinrichten(stoff);
    }

    private static int HofFlaeche(Mesh? netz, string stoff)
    {
        for (var i = 0; netz is not null && i < netz.GetSurfaceCount(); i++)
            if (netz.SurfaceGetMaterial(i)?.ResourceName == stoff) return i;
        return -1;
    }

    /// <summary>
    /// Stellt den Hof eines Betriebs neben sein Haus: am Ende von <see cref="BetriebHinzufuegen"/> (nach dem Drehen) und bei neuer Stufe aus
    /// <see cref="StufeZeigen"/>. Ohne Eintrag oder mit anderem Haus bleibt alles, wie es ist.
    /// </summary>
    private void HofSetzen(BetriebsAnsicht a)
    {
        var vorher = TorVon(a.HofBau) ?? _torUebergabe; // die Schmiede wird beim Ausbau ganz neu gebaut: dann kommt der Stand vom alten Haus
        _torUebergabe = null;
        HofEntfernen(a);
        if (a.Modell is not { } modell || modell.Wurzel.GetParent() is not Node3D eltern) return;
        var beruf = a.Betrieb.Artdaten.Beruf;
        var stufe = Modellstufe(a.Betrieb.Stufe);
        var haus = Schmiedmodell.Aussen(WerkstattModellDatei(beruf), stufe, _schmiedAlt); // dieselbe Datei wie das gezeigte Haus
        if (HoefePlan().Fuer(beruf, stufe, haus) is not { } hof) return;
        var netze = HofNetzeVon(hof);
        if (netze.Nah is null) return; // kein einziges Stück geladen (Modelldatei fehlt): kein Hof, auch kein Bodenbild und kein Rauch
        var knoten = new Node3D { Name = "Hofbau", Transform = modell.Wurzel.Transform }; // in derselben Lage und Streckung wie das Haus
        var bau = new BetriebsHof { Knoten = knoten, Eintrag = hof };
        var nah = HofNetz(knoten, "Nah", netze.Nah, nahSicht: true, schatten: false);
        HofNetz(knoten, "SchattenNah", netze.SchattenNah, nahSicht: true, schatten: true);
        var fern = HofNetz(knoten, "Fern", netze.Fern, nahSicht: false, schatten: false);
        HofNetz(knoten, "SchattenFern", netze.SchattenFern, nahSicht: false, schatten: true);

        if (netze.Glut is { } vorlage)
        {
            var glut = (StandardMaterial3D)vorlage.Duplicate(); // jedes Haus schaltet seinen Ofen selbst (wie die Esse, Stadtansicht.Modelle.cs)
            bau.GlutAn = vorlage.EmissionEnergyMultiplier * GlutVerstaerkung;
            glut.Emission = GlutFarbe(vorlage.Emission);
            // so hell, wie die Esse dieses Hauses gerade ist (bei neuer Stufe im laufenden Betrieb); danach schaltet BetriebeZeigen beide zusammen
            glut.EmissionEnergyMultiplier = a.Glueht ? bau.GlutAn : 0f;
            nah?.SetSurfaceOverrideMaterial(netze.GlutNah, glut);
            if (netze.GlutFern >= 0) fern?.SetSurfaceOverrideMaterial(netze.GlutFern, glut);
            bau.Glut = glut;
        }

        if (hof.Boden is { } boden && netze.Bodenbild is { } bildTextur) HofBildAnlegen(bau, modell.Wurzel, boden, bildTextur);
        if (hof.Rauch is { } r) knoten.AddChild(new Node3D { Name = "Anker_SchornsteinHof", Position = new Vector3(r.X, r.Y, r.Z) });
        eltern.AddChild(knoten);
        if (hof.Rauch is not null) bau.RauchSpaeter = $"hof/{beruf}_{stufe}";
        a.HofBau = bau;
        if (hof.Tor is not { } tor)
        {
            if (bau.RauchSpaeter is not null) _torBald.Enqueue((a, Engine.GetProcessFrames()));
            return;
        }
        // Ein Tor, das beim Ausbau schon stand, gleich wieder aufstellen (sonst fehlte es ein Bild lang); geprüft wird es im nächsten Bild.
        if (vorher is { } v && v.Tor == tor) HofTorAufstellen(bau, tor, v.Stand);
        _torBald.Enqueue((a, Engine.GetProcessFrames())); // HofTorNachSetzen; was erst noch entsteht, prüfen Wohnhäuser und Bauland nach
    }

    /// <summary>Lage und Stand eines aufgestellten Tores, sonst null.</summary>
    private static (Hofplan.Torlage Tor, (int Stufen, int HoeheCm) Stand)? TorVon(BetriebsHof? bau) =>
        bau is { Tor: not null, Eintrag.Tor: { } tor, TorStand: { } stand } ? (tor, stand) : null;

    /// <summary>Ein Netz des Hofes; die Schattennetze werfen nur Schatten. Nah und fern schaltet <c>_schmiedDetails</c> (Stadtansicht.Zeilen.cs).</summary>
    private MeshInstance3D? HofNetz(Node3D knoten, string name, Mesh? netz, bool nahSicht, bool schatten)
    {
        if (netz is null) return null;
        var teil = new MeshInstance3D
        {
            Name = name, Mesh = netz, Visible = nahSicht == _zeilenDachNah,
            CastShadow = schatten ? GeometryInstance3D.ShadowCastingSetting.ShadowsOnly : GeometryInstance3D.ShadowCastingSetting.Off,
        };
        if (schatten) teil.GIMode = GeometryInstance3D.GIModeEnum.Disabled;
        if (schatten || !nahSicht) teil.SetMeta(Oberflaechendetails.OhneKanten, true); // Kanten nur, wo man sie sieht
        knoten.AddChild(teil);
        _schmiedDetails.Add((teil, nahSicht));
        return teil;
    }

    /// <summary>Das Bodenbild des Hofes (Werte wie der Bodenfleck) – und der Fleck des Hauses geht so lange aus.</summary>
    private void HofBildAnlegen(BetriebsHof bau, Node3D haus, Hofplan.Bodenbild boden, Texture2D textur)
    {
        var bild = new Decal
        {
            Name = "Hofboden", Position = new Vector3(boden.X, 0.02f, boden.Z), Size = new Vector3(boden.Breite, 0.36f, boden.Tiefe),
            TextureAlbedo = textur, AlbedoMix = HofBildDeckung(), NormalFade = 0.6f, UpperFade = 0.6f, LowerFade = 0.6f,
            DistanceFadeEnabled = true, DistanceFadeBegin = 160, DistanceFadeLength = 40,
        };
        bau.Knoten.AddChild(bild);
        bau.Bild = bild;
        _hofBilder.Add(bild);
        foreach (var fleck in haus.GetChildren().OfType<Decal>().Where(d => d.Visible && d.Name.ToString().StartsWith("Bodenfleck", StringComparison.Ordinal)))
        {
            fleck.Visible = false;
            bau.Verdeckt.Add(fleck);
        }
    }

    /// <summary>Nimmt den Hof eines Betriebs wieder weg (neue Stufe) und zeigt die Bodenflecke des Hauses wieder.</summary>
    private void HofEntfernen(BetriebsAnsicht a)
    {
        if (a.HofBau is not { } bau) return;
        a.HofBau = null;
        foreach (var fleck in bau.Verdeckt)
            if (IsInstanceValid(fleck)) fleck.Visible = true;
        if (bau.Bild is not null) _hofBilder.Remove(bau.Bild);
        if (!IsInstanceValid(bau.Knoten)) return;
        bau.Knoten.GetParent()?.RemoveChild(bau.Knoten);
        bau.Knoten.QueueFree();
    }

    /// <summary>Höchste Stärke des Rauchs aus dem kleinen Ofen im Hof (Hausschornstein = 1).</summary>
    private const float HofRauchAnteil = 0.3f;

    /// <summary>Das Bodenbild liegt über dem Schnee: 0,95 ohne Schnee, blasser mit der Decke, 0,35 ab der normalen Winterdecke 0,62.</summary>
    private float HofBildDeckung() => Mathf.Lerp(0.95f, 0.35f, Mathf.Clamp(_schneeDecke / 0.62f, 0f, 1f));

    /// <summary>Aus <see cref="WetterGlobaleSetzen"/>: die Bodenbilder der Höfe an die Schneedecke anpassen.</summary>
    private void HofSchneeNachfuehren()
    {
        if (_hofBilder.Count == 0) return;
        _hofBilder.RemoveAll(b => !IsInstanceValid(b)); // verkaufte und neu gebaute Höfe
        var deckung = HofBildDeckung();
        foreach (var bild in _hofBilder)
            if (!Mathf.IsEqualApprox(bild.AlbedoMix, deckung)) bild.AlbedoMix = deckung;
    }
}
