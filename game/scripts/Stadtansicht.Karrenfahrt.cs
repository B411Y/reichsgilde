using Godot;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Karren selbst fahren, Sonderfahrten (Darstellung, Paket K3; Teil der <c>partial class Stadtansicht</c>). Die gewohnte Fahrt Heimatbetrieb ↔ Markt fährt
/// <see cref="Karrenzug"/> (Stadtansicht.Karren.cs). Fährt der Spieler seine Karren selbst, gibt es drei Fälle, die der Zug nicht kennt:
/// <list type="bullet">
/// <item>der Karren <b>steht an einem anderen eigenen Betrieb</b> (<see cref="Karren.StandortBetrieb"/>): dort ist er wie am eigenen Hof verborgen (KW-16c);</item>
/// <item>er fährt <b>von einem anderen Betrieb zum Markt</b>, <b>vom Markt zu einem anderen Betrieb</b> oder <b>von Betrieb zu Betrieb</b>;</item>
/// <item>Betrieb → Betrieb fährt die Strecke des Kerns (<see cref="Stadtwirtschaft.KarrenverlaufZwischen"/>, dieselben Punkte wie die Fahrzeit); ohne sie (alte Daten,
/// ohne Karte) über den Markt: Weg des ersten bis zum Halt, Weg des zweiten rückwärts.</item>
/// </list>
/// Am Start blendet der Wagen ein, am Ziel aus (<see cref="Karrenblende.SonderFahren"/>), jeweils mit dem Heck bzw. dem Kopf am Anker.
/// Diese Fahrten laufen <b>nach der Zeit des Kerns</b>: Der Anteil der Strecke ist die vergangene Fahrzeit durch die Fahrzeit
/// (<see cref="Karren.Ankunft"/>). Der Karren ist so immer dort, wo ihn der Kern hat; nur Wartezeiten an der Klappbrücke strecken die Fahrt gleichmäßig.
/// Am Markt (<see cref="KarrenZustand.AmMarkt"/>) und bei der Rückfahrt Markt → Heimatbetrieb zeigt weiter der Zug.
/// </summary>
public partial class Stadtansicht
{
    /// <summary>Gehört dieser Karren gerade nicht auf den gewohnten Weg Heimatbetrieb ↔ Markt?</summary>
    private static bool KarrenIstSonder(Karren karren, Stadtwirtschaft w) => karren.Zustand switch
    {
        KarrenZustand.AmBetrieb => karren.StandortBetrieb is not null,
        KarrenZustand.ZumMarkt => karren.Herkunft(w) != karren.Heimat,
        KarrenZustand.ZumBetrieb => !(karren.Herkunft(w) is null && karren.Ziel(w) == karren.Heimat),
        _ => false,
    };

    /// <summary>Gebaute Sonderwege (Herkunft, Ziel, Heimat; Betriebsnamen, leer = Markt). Fällt weg, wenn sich die Betriebe ändern.</summary>
    private readonly Dictionary<(string Von, string Nach, string Heimat, bool Hafen, string Markt), Vector3[]?> _karrenSonderwege = new();
    private int _karrenSonderwegeBetriebe = -1;

    /// <summary>Wo der Karren eines Betriebs am Markt hält (Ende seines Weges); null ohne Weg.</summary>
    private Vector3? KarrenMarktHalt(Betrieb betrieb) => KarrenHandelsortHalt(betrieb, false);

    /// <summary>Wo der Karren eines Betriebs am Marktplatz (<paramref name="hafen"/> false) oder am Hafen (true) hält (Ende seines Weges dorthin); null ohne Weg.</summary>
    private Vector3? KarrenHandelsortHalt(Betrieb betrieb, bool hafen) =>
        _betriebe.TryGetValue(betrieb, out var a) && KarrenWeg(a, hafen) is { Length: >= 2 } weg ? weg[^1] : null;

    /// <summary>Wie oben, an dem Marktplatz, an dem dieser Karren gerade handelt (<see cref="MarktansichtVon"/>).</summary>
    private Vector3? KarrenHandelsortHalt(Karren karren, bool hafen) =>
        _betriebe.TryGetValue(karren.Heimat, out var a) && KarrenWeg(hafen ? a : MarktansichtVon(karren, a), hafen) is { Length: >= 2 } weg ? weg[^1] : null;

    /// <summary>
    /// Der Weg einer Sonderfahrt von <paramref name="von"/> nach <paramref name="nach"/> (null: der Markt): Betrieb → Markt der Weg des Betriebs bis zum Halt und weiter auf dem Weg des Kerns, um den Brunnen herum,
    /// zum Halt des Heimatbetriebs (dort steht der Karren dann); Markt → Betrieb vom Halt des Heimatbetriebs den Weg des Betriebs rückwärts; Betrieb → Betrieb die Strecke des Kerns.
    /// Null, wenn ein Betrieb im Bild fehlt.
    /// </summary>
    private Vector3[]? KarrenSonderWeg(Karren karren, Betrieb? von, Betrieb? nach, bool hafen = false)
    {
        if (_wirtschaft is not { } w) return null;
        if (_karrenSonderwegeBetriebe != _betriebe.Count) { _karrenSonderwege.Clear(); _karrenSonderwegeBetriebe = _betriebe.Count; }
        var schluessel = (von?.Name ?? "", nach?.Name ?? "", karren.Heimat.Name, hafen, karren.MarktKennung ?? "");
        if (_karrenSonderwege.TryGetValue(schluessel, out var bekannt)) return bekannt;
        Vector3[]? weg = null;
        var fehlte = _wegFehlt;
        var heimatHalt = KarrenHandelsortHalt(karren, hafen);
        if (von is null && nach is null)
        {
            // K4: von einem Handelsort zum anderen (Markt ↔ Hafen): vom Halt des einen über die Strecke des Kerns zum Halt des anderen (Ziel ist der Hafen, wenn hafen)
            var anfang = KarrenHandelsortHalt(karren, !hafen);
            var liste = new List<Vector3>();
            if (anfang is { } a0) liste.Add(a0);
            foreach (var p in w.StreckeZwischenHandelsorten(karren.Heimat, hafen)?.Punkte ?? [])
            {
                var punkt = new Vector3((float)p.X, 0, (float)p.Z);
                if (liste.Count == 0 || liste[^1].DistanceTo(punkt) > 0.5f) liste.Add(punkt);
            }
            if (heimatHalt is { } e0 && (liste.Count == 0 || liste[^1].DistanceTo(e0) > 0.5f)) liste.Add(e0);
            weg = liste.ToArray();
        }
        else if (von is not null && nach is not null)
        {
            var auftrag = new Wegauftrag(von, nach, false);
            if (_karrenPaarwege.TryGetValue(auftrag, out var fertig)) weg = fertig;
            else if (KarrenWegZwischenRoh(von, nach) is { } roh) { weg = roh; WegFehlt(auftrag); }
            else if (_betriebe.TryGetValue(von, out var a) && _betriebe.TryGetValue(nach, out var b))
                weg = KarrenWeg(a).Concat(KarrenWeg(b).Reverse()).ToArray();
        }
        else if (von is not null && _betriebe.TryGetValue(von, out var vonAnsicht))
        {
            var liste = KarrenWeg(vonAnsicht, hafen).ToList();
            if (heimatHalt is { } h) Weiter(liste, h);
            weg = liste.ToArray();
        }
        else if (nach is not null && _betriebe.TryGetValue(nach, out var nachAnsicht))
        {
            var dort = KarrenWeg(nachAnsicht, hafen);
            var liste = new List<Vector3>();
            if (heimatHalt is { } h && h.DistanceTo(dort[^1]) > 0.5f) { liste.Add(h); Weiter(liste, dort[^1]); liste.RemoveAt(liste.Count - 1); }
            weg = liste.Concat(dort.Reverse()).ToArray();
        }
        if (weg is { Length: < 2 }) weg = null;
        if (_wegFehlt != fehlte) return weg; // noch nicht ausgeholt: nicht merken
        return _karrenSonderwege[schluessel] = weg;

        // Von einem Halt am Platz zu einem anderen: der Weg des Kerns (Marktumfahrt), nicht gerade durch den Brunnen
        void Weiter(List<Vector3> liste, Vector3 ziel)
        {
            if (liste[^1].DistanceTo(ziel) <= 0.5f) return;
            var a = liste[^1];
            foreach (var p in w.Karrennetz?.FahrtMitVerlauf(new(a.X, a.Z), new(ziel.X, ziel.Z)).Punkte ?? [])
            {
                var punkt = new Vector3((float)p.X, 0, (float)p.Z);
                if (liste[^1].DistanceTo(punkt) > 0.5f && punkt.DistanceTo(ziel) > 0.5f) liste.Add(punkt);
            }
            liste.Add(ziel);
        }
    }

    // Von Betrieb zu Betrieb die Strecke des Kerns; null ohne Strecke
    private Vector3[]? KarrenWegZwischenRoh(Betrieb von, Betrieb nach) =>
        _wirtschaft?.KarrenverlaufZwischen(von, nach) is { Count: >= 2 } punkte ? punkte.Select(p => new Vector3((float)p.X, 0, (float)p.Z)).ToArray() : null;

    // Dieselbe Strecke, enge Ecken ausgeholt und die Ecken an beiden Höfen ausgerundet wie auf dem gewohnten Weg (in Schritten, KarrenWegAusholen)
    private IEnumerable<Vector3[]?> KarrenWegZwischen(Betrieb von, Betrieb nach)
    {
        if (KarrenWegZwischenRoh(von, nach) is not { } weg) yield break;
        yield return null;
        Vector3[]? neu = null;
        foreach (var s in KarrenWegAusholen(weg, KarrenSpur, von)) if ((neu = s) is null) yield return null;
        weg = neu!.Reverse().ToArray();
        foreach (var s in KarrenWegAusholen(weg, KarrenSpur, nach, ankunft: true)) if ((neu = s) is null) yield return null;
        yield return neu!.Reverse().ToArray();
    }

    /// <summary>
    /// Zeigt den Karren, wenn er auf einer Sonderfahrt ist oder an einem anderen Betrieb steht (siehe oben): true, dann ist er gesetzt und der Aufrufer ist fertig; false:
    /// die gewohnte Fahrt (<see cref="Karrenzug"/>). Eine Sonderfahrt, die noch im Bild ist, fährt zu Ende, auch wenn der Kern schon weiter ist.
    /// </summary>
    private bool KarrenSonderBewegen(Karren karren, BetriebsAnsicht ansicht, int nummer, KarrenAnsicht gezeigt, double jetztGenau, double delta, bool neu, bool imBild)
    {
        if (_wirtschaft is not { } w || _simulation is not { } sim) return false;
        var sonder = KarrenIstSonder(karren, w);
        var unfertig = gezeigt.Sonder && gezeigt.SonderWeg is not null && gezeigt.Fahrt.Phase == Karrenphase.Hin && imBild; // im Bild noch unterwegs oder wartet am Start
        if (!sonder && !unfertig) return false;
        var (von, nach) = sonder ? (karren.Herkunft(w), karren.Ziel(w)) : (null, null);
        var steht = karren.Zustand == KarrenZustand.AmBetrieb;
        var schluessel = (karren.Zustand, karren.Ankunft, von?.Name ?? "", nach?.Name ?? "");
        if (sonder && !steht && !unfertig && gezeigt.SonderSchluessel != schluessel)
        {
            // Eine neue Fahrt: Weg und Fahrzeit des Kerns einmal holen
            if (KarrenSonderWeg(karren, von, nach, karren.ZielHafen) is not { Length: >= 2 } neuerWeg) return false; // kein Weg im Bild: die gewohnte Fahrt zeigt ihn (am Heimatbetrieb)
            gezeigt.SonderSchluessel = schluessel;
            gezeigt.SonderDauer = Math.Max(1, w.KarrenFahrt(karren, von, nach).Minuten);
            gezeigt.SonderWeg = neuerWeg;
            gezeigt.SonderNummer++;
            (gezeigt.SonderMeter, gezeigt.LeuteGewartet) = (0f, 0f);
        }
        if (gezeigt.SonderWeg is null && steht && von is not null && _betriebe.TryGetValue(von, out var standort)) gezeigt.SonderWeg = KarrenWeg(standort); // geladen: steht verborgen dort
        if (gezeigt.SonderWeg is not { Length: >= 2 } weg) return false;
        var laenge = WegLaenge(weg);
        var faehrt = sonder && !steht && gezeigt.SonderSchluessel == schluessel;
        if (faehrt) gezeigt.SonderMeter = (float)(1 - Math.Clamp((karren.Ankunft - jetztGenau) / gezeigt.SonderDauer, 0, 1)) * laenge;
        // Ist der Kern schon am Ziel, fährt das Bild mit dem letzten Tempo zu Ende, aber nach der jetzigen Spielgeschwindigkeit
        if (!faehrt && !sim.Takt.IstPausiert) (gezeigt.Tempo, gezeigt.TempoTakt) = (Karrenblende.TempoNach(gezeigt.Tempo, gezeigt.TempoTakt, sim.Takt.TicksProSekunde), sim.Takt.TicksProSekunde);
        if (faehrt && !sim.Takt.IstPausiert) (gezeigt.Tempo, gezeigt.TempoTakt) = ((float)(laenge / gezeigt.SonderDauer * sim.Takt.TicksProSekunde), sim.Takt.TicksProSekunde);

        var beginnt = !gezeigt.Sonder;
        gezeigt.Sonder = true;
        gezeigt.Parken = null;
        gezeigt.SonderAb = false;
        if (beginnt || !imBild) (gezeigt.Schlange.Kehrt, gezeigt.Schlange.Seit, gezeigt.Schlange.Aus) = (false, null, false);
        gezeigt.AufWeg = false; // die Folgeregel der Karren am Heimatbetrieb kennt ihn nicht
        gezeigt.WegRef = null;
        gezeigt.Spur = KarrenSpur;
        var deichsel = gezeigt.Lauf is { } lauf ? (float)lauf.Deichsel : 0f;
        var halt = Karrenblende.Halt(karren.Typ, laenge);
        var bereich = KarrenBereich(weg, laenge, karren.Typ, true, halt, deichsel);
        if (bereich.Bis <= bereich.Von + 0.01f) bereich = (Math.Min(Karrenblende.HofHin(karren.Typ), halt), halt); // eine lange Fahrt nie wegen einer Ecke ganz verbergen
        if (von is null && nach is null) bereich = Karrenblende.Gestreckt(KarrenWeg2D(weg), laenge, karren.Typ, bereich, deichsel);
        var ganz = bereich;
        bereich = Marktparkplaetze.Quer(KarrenWeg2D(weg), karren.Typ, laenge, deichsel, bereich); // nicht durch den Raum, in dem am Marktrand geparkt wird
        var tempo = Math.Max(gezeigt.Tempo, 1f);
        // Er kommt an den Stellplätzen am Marktrand an (Stadtansicht.Marktparken.cs): in die Schlange wie alle, dann auf einen Platz; oder er fährt von dort los
        var anfahrt = gezeigt.Lauf is null ? null : MarktanfahrtVon(weg, karren.Typ, KarrenSpur);
        var abfahrt = gezeigt.Lauf is null ? null : MarktabfahrtVon(weg, karren.Typ);
        var verborgen = gezeigt.Deckkraft <= 0f || gezeigt.Fahrt.Fahrt != gezeigt.SonderNummer;
        var keinPlatz = false;
        if (abfahrt is not null && !Marktparkplaetze.HatPlatz(karren.Typ))
        {
            // Ein Pferdekarren erscheint auf der Gegenspur, das Heck vor dem Abzweig
            var ort = verborgen ? MarktsteuerungVon(abfahrt.Zufahrt).HeimPlatz(karren, karren.Typ, abfahrt.Ausholen) : 0f;
            keinPlatz = !float.IsFinite(ort);
            if (verborgen && !keinPlatz) gezeigt.SonderVon = ort - deichsel;
            bereich.Von = Math.Min(Math.Max(bereich.Von, gezeigt.SonderVon), bereich.Bis);
        }
        // Andere Wagen des Betriebs: am Start keiner im Weg, auf demselben Weg hinter dem Vordermann
        var (startFrei, grenze) = (true, float.MaxValue);
        var vorherMeter = gezeigt.Fahrt.Fahrt == gezeigt.SonderNummer ? gezeigt.Fahrt.Meter : 0f;
        void Beachten(string typ, KarrenAnsicht a)
        {
            if (a.Deckkraft <= 0f) return;
            var ort = KarrenOrt(a);
            startFrei &= Marktparkplaetze.SonderStartFrei(karren.Typ, tempo, KarrenWeg2D(weg), laenge, bereich.Von, bereich.Von > ganz.Von, typ, a.Parken is null ? a.Tempo : a.Geschwindigkeit,
                new(ort.X, ort.Y), a.Parken is { } p ? p.Phase == Parkphase.Stand ? Marktparkplaetze.Marktlage.Steht : Marktparkplaetze.Marktlage.Rangiert
                    : MarktortVon(a) is null ? Marktparkplaetze.Marktlage.Fern : Marktparkplaetze.Marktlage.Strasse);
            if (a.Sonder && ReferenceEquals(a.SonderWeg, weg) && a.Meter > vorherMeter) grenze = Karrenabstand.KarrenFolgen(grenze, true, karren.Typ, typ, a.Meter);
        }
        foreach (var k in ansicht.Betrieb.Karren)
            if (k != karren && _karren.TryGetValue(k, out var a)) Beachten(k.Typ, a);
        foreach (var (verkauft, a) in _karrenAbschied) Beachten(verkauft.Typ, a); // verkaufte, die noch zu Ende fahren
        if (abfahrt is not null && !Marktparkplaetze.HatPlatz(karren.Typ) && verborgen) startFrei &= !keinPlatz && MarktsteuerungVon(abfahrt.Zufahrt).KehreFrei(karren, bereich.Von + deichsel, karren.Typ);
        var schrittM = sim.Takt.IstPausiert ? 0f : (float)delta * tempo;
        // Wagen anderer Betriebe auf derselben Straße (auch gleich nach dem Laden) und Gegenverkehr auf dem Marktplatz. In der Schlange vor den Stellplätzen gilt deren eigene Regel.
        var setzen = neu || !imBild && !KarrenImBild(ToGlobal(AufFuss(PunktAufWeg(weg, Math.Clamp(gezeigt.SonderMeter / Math.Max(laenge, 0.01f), 0f, 1f)))));
        if (KolonnenGrenze(karren, gezeigt, weg, laenge, KarrenSpur, true, vorherMeter, Math.Min(faehrt ? gezeigt.SonderMeter : halt, halt), bereich, schrittM, true, setzen,
                anfahrt is null || laenge - Math.Max(vorherMeter, gezeigt.SonderMeter) > 100f, sim.Takt.IstPausiert ? 0f : (float)delta) is { } dahinter)
        {
            grenze = Math.Min(grenze, dahinter);
            startFrei &= dahinter > bereich.Von;
        }
        if (bereich.Von >= bereich.Bis) startFrei = true; // ein so kurzer Querweg wird gar nicht gezeigt
        if (anfahrt is not null)
            grenze = Math.Min(grenze, imBild ? MarktGrenze(karren, anfahrt, weg, vorherMeter, gezeigt.Fahrt.Fahrt == gezeigt.SonderNummer && gezeigt.Deckkraft > 0f, laenge, deichsel)
                : laenge - deichsel - MarktsteuerungVon(anfahrt.Zufahrt).Einreihen(karren, laenge - deichsel - gezeigt.SonderMeter, KarrenWeg2D(weg), karren.Typ));
        var bild = new Fahrbild(KarrenWeg2D(weg), laenge, KarrenSpur, deichsel, bereich, bereich, schrittM, tempo, (float)delta, sim.Takt.IstPausiert);
        var vorher = beginnt ? new Bildfahrt(Karrenphase.Hof, -1, 0f, 0f) : gezeigt.Fahrt;
        gezeigt.SonderGesperrt = !faehrt && !startFrei && !beginnt && gezeigt.Deckkraft <= 0f ? gezeigt.SonderGesperrt + (sim.Takt.IstPausiert ? 0f : (float)delta) : 0f;
        var bahn = KarrenBahn(weg, laenge, karren.Typ, true, deichsel, KarrenSpur, anfahrt, abfahrt);
        // Steht oder geht jemand, wo er gleich erscheint, wartet er darauf (höchstens SonderGeduld; das zählt nicht als versperrt): Stehende treten davor beiseite (StehenVorWagen)
        if (startFrei && imBild && gezeigt.Deckkraft <= 0f && vorherMeter <= bereich.Von + 0.05f && bereich.Bis > bereich.Von && (!faehrt || gezeigt.SonderMeter > bereich.Von)
            && gezeigt.LeuteGewartet < Karrenblende.SonderGeduld && LeuteImUmrissGemessen(karren.Typ, bahn(bereich.Von), gezeigt.Vorlauf))
        {
            startFrei = false;
            if (!sim.Takt.IstPausiert) gezeigt.LeuteGewartet += (float)delta;
        }
        // In der Schlange vor den Stellplätzen, und der Kern hat ihn schon weitergeschickt: Er wartet dort nicht für immer (Marktschlange)
        var ende = anfahrt is null || !imBild || beginnt || gezeigt.Fahrt.Fahrt != gezeigt.SonderNummer || sim.Takt.IstPausiert && !gezeigt.Schlange.Kehrt ? Marktschlange.Sonderende.Weiter
            : Marktschlange.Sonder(MarktsteuerungVon(anfahrt.Zufahrt), karren, gezeigt.Schlange, vorher, karren.Typ, laenge - deichsel - vorher.Meter, laenge - deichsel - grenze, anfahrt.Ecke, faehrt,
                sonder || karren.ZielHafen, jetztGenau, w.Daten.Logistik.VerweilenMinuten);
        var schritt = ende == Marktschlange.Sonderende.Ausblenden ? Marktschlange.SonderAusblenden(gezeigt.Schlange, vorher, karren.Typ, bild) : Karrenblende.SonderFahren(vorher, gezeigt.SonderNummer, gezeigt.SonderMeter, faehrt, karren.Typ, bild, neu, imBild,
            m => KarrenImBild(ToGlobal(AufFuss(PunktAufWeg(weg, Math.Clamp(m / Math.Max(laenge, 0.01f), 0f, 1f))))), startFrei, grenze, gezeigt.SonderGesperrt > Karrenblende.SonderGeduld);
        gezeigt.Fahrt = schritt.Fahrt;
        gezeigt.Bereich = bereich;
        KarrenDeckkraftSetzen(gezeigt);
        var zeigen = Math.Clamp(gezeigt.Meter, bereich.Von, bereich.Bis);
        gezeigt.Geschwindigkeit = gezeigt.Deckkraft > 0f && schritt.Soll && delta > 0 && !sim.Takt.IstPausiert && !schritt.Anfang
            ? Math.Min(Math.Abs(zeigen - Math.Clamp(vorher.Meter, bereich.Von, bereich.Bis)) / (float)delta, KarrenMaxTempo) : 0f;
        KarrenPoseSetzen(gezeigt, bahn, Math.Clamp(vorher.Meter, bereich.Von, bereich.Bis), zeigen, schritt.Anfang, imBild, delta);
        if (schritt.Anfang || !imBild) KarrenHinstellen(gezeigt, anfahrt, zeigen);
        if (faehrt || gezeigt.Deckkraft <= 0f) KarrenLadungZeigen(karren, gezeigt); // ist der Kern schon da (und lädt um), bleibt die Ladung der Fahrt bis zum Ausblenden
        KarrenAnimieren(karren, gezeigt, gezeigt.Geschwindigkeit, delta);
        if (anfahrt is not null && imBild && !sim.Takt.IstPausiert)
        {
            MarktbildMelden(karren, gezeigt);
            if (KarrenEinparken(karren, gezeigt, anfahrt.Zufahrt, laenge, deichsel, !faehrt && karren.Zustand != KarrenZustand.AmMarkt)) MarktSonderAngekommen(karren, ansicht, gezeigt);
            else if (ende == Marktschlange.Sonderende.Uebergeben && !MarktSonderAmAbzweig(karren, ansicht, gezeigt, weg, laenge - gezeigt.Meter - deichsel, deichsel)) gezeigt.Schlange.Kehrt = true;
        }
        return true;
    }
}
