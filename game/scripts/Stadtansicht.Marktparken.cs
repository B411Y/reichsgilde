using Godot;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Karren parken sichtbar am Marktrand (Teil der <c>partial class Stadtansicht</c>; Nutzer, 23.12.2026). Pilot: Handkarren am Alten Markt, Zufahrt aus Norden.
/// Bis zum Wartepunkt vor dem Markt fährt <see cref="Karrenblende.Fahren"/> wie immer; dort übernimmt <see cref="Parkfahrt"/>: vorwärts in den Platz, sichtbar stehen,
/// vorwärts zurück auf die Straße. Es rangiert immer nur einer, die anderen warten sichtbar. Welcher Platz, sagt <see cref="Marktvergabe{T}"/> allein nach dem Kern.
/// </summary>
public partial class Stadtansicht
{
    private readonly Dictionary<Marktzufahrt, Marktsteuerung<Karren>> _marktsteuerung = new();
    private Anfahrtspeicher<Vector3[]>? _marktanfahrten;
    private Anfahrtspeicher<Vector3[]> Marktanfahrten => _marktanfahrten ??= new(weg => KarrenWeg2D(weg));

    /// <summary>Die letzten Meter dieses Weges vor den Stellplätzen, für diese Karrenart; null, wenn es an seinem Ende keine gibt.</summary>
    private Marktanfahrt? MarktanfahrtVon(Vector3[] weg, string typ, float spur) => Marktanfahrten.Von(weg, typ, spur);

    /// <summary>Beginnt dieser Weg (eine Sonderfahrt fort vom Markt) an einer Zufahrt mit Stellplätzen, diese Zufahrt; gerechnet mit dem umgedrehten Weg.</summary>
    private Marktanfahrt? MarktabfahrtVon(Vector3[] weg, string typ) => Marktanfahrten.Von(weg, typ, KarrenSpur, true);

    private Marktsteuerung<Karren> MarktsteuerungVon(Marktzufahrt z) => _marktsteuerung.TryGetValue(z, out var s) ? s : _marktsteuerung[z] = new(z);

    /// <summary>Einmal je Bild vor den Karren: meldet der Steuerung, wen der Kern an welcher Zufahrt hat (auch außerhalb des Bildes), vergibt die Plätze und gleicht das Bild ab.</summary>
    private void MarktplaetzeVergeben(Stadtwirtschaft w, double jetzt)
    {
        _platzvorfahrt.Beginnt();
        _torvorfahrt.Beginnt();
        if (_begehbar is null || _simulation is not { } sim) return;
        GebuchteAmTorMelden(w, jetzt);
        var minutenJeSekunde = sim.Takt.TicksProSekunde / sim.Takt.Tempo; // je nach eingestellter Jahresdauer
        foreach (var s in _marktsteuerung.Values) s.KernBeginnt(minutenJeSekunde);
        foreach (var (betrieb, ansicht) in _betriebe)
            for (var i = 0; i < betrieb.Karren.Count; i++)
            {
                var k = betrieb.Karren[i];
                if (w.BuchungVon(k) is not null || Marktstand(k, w) is not { } stand || MarktanfahrtVon(KarrenWeg(MarktansichtVon(k, ansicht)), k.Typ, KarrenSpurVon(ansicht))?.Zufahrt is not { } zufahrt) continue;
                MarktsteuerungVon(zufahrt).KernMelden(k, stand, k.Ankunft, betrieb.Name, k.Name, i, jetzt, Marktparkplaetze.HatPlatz(k.Typ));
            }
        // Gebuchte Fahrten gleich aus der Buchung, vor jeder Bewegung: Im Bild gibt es sie erst nach der Abfahrt, für einen Hof nahe der Zufahrt zu spät
        if (_marktsteuerung.Count > 0)
            foreach (var betrieb in _betriebe.Keys)
                foreach (var k in betrieb.Karren)
                    if (w.Karrenbahn(k) is { Count: >= 2 } bahn)
                        foreach (var s in _marktsteuerung.Values) s.GebuchtMelden(k, bahn, jetzt, _karren.TryGetValue(k, out var a) && a is { Gebucht: not null, Deckkraft: > 0f });
        foreach (var s in _marktsteuerung.Values)
        {
            s.KernFertig(jetzt, w.Daten.Logistik.VerweilenMinuten);
            s.BildAufraeumen(k => _karren.ContainsKey(k) || _karrenAbschied.Any(a => a.Karren == k));
        }
    }

    /// <summary>Was der Kern mit diesem Wagen am Marktplatz seines Heimatbetriebs vorhat; null: nichts (Hafen, Fahrt von Betrieb zu Betrieb, steht an einem anderen Betrieb).</summary>
    private static Marktkern? Marktstand(Karren k, Stadtwirtschaft w) => k.ZielHafen ? null : k.Zustand switch
    {
        KarrenZustand.ZumMarkt => Marktkern.Kommt,
        KarrenZustand.AmMarkt => Marktkern.Steht,
        KarrenZustand.ZumBetrieb => k.Herkunft(w) is null ? Marktkern.Heim : null,
        _ => k.StandortBetrieb is null ? Marktkern.Heim : null,
    };

    /// <summary>Hat der Kern den Wagen vom Markt fort auf eine Sonderfahrt geschickt (Hafen, anderer Betrieb)?</summary>
    private static bool MarktFort(Karren k, Stadtwirtschaft? w) => w is not null && KarrenIstSonder(k, w) && !(k.Zustand == KarrenZustand.ZumMarkt && !k.ZielHafen);

    /// <summary>Meldet der Steuerung nach jeder Bewegung, wo der Wagen im Bild ist.</summary>
    private void MarktbildMelden(Karren karren, KarrenAnsicht a)
    {
        if (_marktsteuerung.Count == 0) return;
        var ort = MarktortVon(a);
        foreach (var (z, s) in _marktsteuerung) s.Bild(karren, ort is { } o && o.Zufahrt == z ? o.Bild : null);
    }

    private (Marktzufahrt Zufahrt, Marktbild Bild)? MarktortVon(KarrenAnsicht a)
    {
        if (a.Gebucht is not null) return null; // gebuchte Fahrten kennen keine Schlange am Marktrand
        if (a.Parken is { } p) return (p.Zufahrt, new(p.Phase, p.Platz.Nummer, false, 0f, null, a.Typ, false, a.WegRef is { } w && MarktanfahrtVon(w, a.Typ, a.Spur)?.Ecke == true));
        if (a.Deckkraft <= 0f || (a.Sonder ? a.SonderWeg : a.WegRef) is not { } weg || a.Fahrt.Phase is not (Karrenphase.Hin or Karrenphase.Heim)) return null;
        var deichsel = (float)(a.Lauf?.Deichsel ?? 0);
        if (a.Sonder && MarktabfahrtVon(weg, a.Typ) is { } ab) return (ab.Zufahrt, new(null, 0, false, a.Meter + deichsel, null, a.Typ, ab.Ausholen));
        if (MarktanfahrtVon(weg, a.Typ, a.Spur) is not { } an) return null;
        var hin = a.Fahrt.Phase == Karrenphase.Hin;
        var vorEnde = WegLaenge(weg) - (a.Meter + (hin ? deichsel : -deichsel));
        return (an.Zufahrt, new(null, 0, hin, vorEnde, KarrenWeg2D(weg), a.Typ, an.Ganz(hin, vorEnde), an.Ecke));
    }

    /// <summary>Liegt ein Stellplatz oder der Wartepunkt vor der Ecke im Bild? Dann gilt für Ankommende das Bild, nicht der Kern: Sonst stünde ein Wagen mit einem Schlag dort.</summary>
    private bool MarktrandImBild(Marktanfahrt anfahrt, float laenge, float deichsel)
    {
        foreach (var platz in anfahrt.Zufahrt.Plaetze)
        {
            var bahn = Marktparkplaetze.Einfahrt(anfahrt.Zufahrt, platz);
            var (x, z, _, _) = bahn.Bei(bahn.Laenge);
            if (KarrenImBild(ToGlobal(AufFuss(new Vector3((float)x, 0, (float)z))))) return true;
        }
        var ecke = anfahrt.Zugpunkt(laenge - Marktparkplaetze.VorfeldVor - deichsel, true, deichsel).Zug;
        return KarrenImBild(ToGlobal(AufFuss(new Vector3(ecke.X, 0, ecke.Y))));
    }

    /// <summary>Ist der Kern höchstens so viele Meter vor dem Ende des Weges, zählt der Marktrand mit (<see cref="MarktrandImBild"/>).</summary>
    private const float MarktNah = 45f;

    /// <summary>Bis zu dieser Stelle (Meter) darf ein Ankommender jetzt fahren. Wer noch am Hof ist, fragt noch nicht nach dem Vorfeld.</summary>
    private float MarktGrenze(Karren karren, Marktanfahrt an, Vector3[] weg, float meter, bool unterwegs, float laenge, float deichsel) => Math.Max(meter,
        laenge - deichsel - (unterwegs ? MarktsteuerungVon(an.Zufahrt).Grenze(karren, laenge - meter - deichsel, KarrenWeg2D(weg), karren.Typ, an.Ecke) : Marktparkplaetze.VorfeldVon(karren.Typ)));

    /// <summary>
    /// Ein Bild eines Wagens, der am Markt parkt (oder dort hingehört). Wahr: Er ist gesetzt, die Straße ist nicht dran. Falsch: Er fährt (wieder) auf der Straße.
    /// </summary>
    private bool KarrenParken(Karren karren, KarrenAnsicht k, Karrenzug zug, Marktzufahrt z, Gespannlauf lauf, float laenge, float haltM, bool gesetzt, double jetzt, double delta)
    {
        var sim = _simulation!;
        var steuerung = MarktsteuerungVon(z);
        var fort = MarktFort(karren, _wirtschaft);
        var amMarkt = zug.Etappe == Etappe.Markt && !fort;
        if (gesetzt) // keiner sieht hin: Es gilt der Kern
        {
            if (!amMarkt) { k.Parken = null; return false; }
            if (k.Parken is not { Phase: Parkphase.Stand } steht || !steuerung.BleibtAuf(karren, steht.Platz.Nummer))
                k.Parken = steuerung.FreierPlatz(karren, false) is { } nummer ? Parkfahrt.Stehend(z, z.Plaetze[nummer], lauf, Math.Min(jetzt, karren.Ankunft)) : null;
            if (k.Parken is null) return false; // alle besetzt: Er steht in der Schlange (KarrenEinreihen)
            k.Fahrt = new(Karrenphase.Halt, zug.Fahrt, haltM, 1f);
            k.Geschwindigkeit = 0f;
            KarrenLaufZeigen(k, lauf);
            return true;
        }
        if (k.Parken is null && amMarkt && k.Fahrt.Phase == Karrenphase.Halt && k.Deckkraft <= 0f && !sim.Takt.IstPausiert && steuerung.FreierPlatz(karren, false) is { } frei)
        {
            // Er steht im Kern am Markt, im Bild aber nirgends (von einem anderen Betrieb quer über den Platz gekommen): Er blendet auf seinem Platz ein
            k.Parken = Parkfahrt.Stehend(z, z.Plaetze[frei], lauf, jetzt);
            k.Fahrt = new(Karrenphase.Halt, zug.Fahrt, haltM, 0f);
        }
        if (k.Parken is not { } p) return false;
        var sekunden = sim.Takt.IstPausiert ? 0 : delta * sim.Takt.Tempo;
        var heim = fort || zug.Fahrt > k.Fahrt.Fahrt || zug.Etappe is Etappe.Zurueck or Etappe.Hof;
        var verweilen = _wirtschaft?.Daten.Logistik.VerweilenMinuten ?? 0;
        // Zu lange von gebuchten Wagen aufgehalten: Er blendet auf dem Platz aus, dann gilt der Kern wie außerhalb des Bildes
        var auf = p.Phase == Parkphase.Stand && steuerung.GibtAuf(karren, heim, jetzt) || steuerung.Eingeholt(p, jetzt);
        var deck = Karrenblende.Schritt(k.Deckkraft, !auf, (float)delta, false);
        if (auf && deck <= 0f)
        {
            (k.Parken, k.VomKern, k.Geschwindigkeit) = (null, !fort, 0f);
            k.Fahrt = new(Karrenphase.Halt, k.Fahrt.Fahrt, haltM, 0f);
            return true;
        }
        var fertig = p.Weiter(lauf, sekunden, jetzt, heim, p.Phase != Parkphase.Stand || deck >= 1f && !auf && steuerung.DarfAusfahren(karren), verweilen);
        k.Geschwindigkeit = sekunden > 0 ? (float)Math.Min(p.Tempo * sim.Takt.Tempo, KarrenMaxTempo) : 0f;
        k.Fahrt = p.Phase switch
        {
            Parkphase.Einfahrt => new(Karrenphase.Hin, k.Fahrt.Fahrt, haltM, deck), // für die Folgeregel und die Ladung ist er noch auf der Hinfahrt
            Parkphase.Stand => new(Karrenphase.Halt, k.Fahrt.Fahrt, haltM, deck),
            // Beim Ausfahren zählt er für die Folgeregel am Halt, also hinter allen, die schon auf der Straße sind; erst auf der Straße hat er seine Stelle
            _ => new(Karrenphase.Heim, k.Fahrt.Fahrt, fertig ? Math.Min(haltM, laenge - z.HeimVor + (float)lauf.Deichsel) : haltM, deck),
        };
        if (fertig)
        {
            k.Parken = null; // ab dem nächsten Bild fährt er auf der Straße weiter, an derselben Stelle
            if (fort) MarktSonderUebergeben(karren, k, z, (float)lauf.Deichsel);
        }
        KarrenLaufZeigen(k, lauf);
        return true;
    }

    /// <summary>
    /// Der Wagen ist ausgeparkt, und der Kern schickt ihn nicht heim, sondern zum Hafen oder zu einem anderen Betrieb. Führt dessen Weg über dieselbe Straße, geht die Fahrt im Bild
    /// nahtlos weiter. Sonst (andere Seite des Platzes) rollt er die Straße hinauf und blendet dort aus; danach zeigt ihn die Sonderfahrt (<see cref="KarrenSonderBewegen"/>).
    /// </summary>
    private void MarktSonderUebergeben(Karren karren, KarrenAnsicht k, Marktzufahrt z, float deichsel)
    {
        var w = _wirtschaft!;
        var zumHafen = karren.Zustand == KarrenZustand.ZumMarkt;
        var direkt = karren.Zustand == KarrenZustand.ZumBetrieb && karren.Herkunft(w) is null;
        var nach = zumHafen ? null : karren.Zustand == KarrenZustand.ZumBetrieb && karren.Herkunft(w) is { } dort ? dort : karren.Ziel(w); // schon weiter: Er war erst dort
        if (KarrenSonderWeg(karren, null, nach, zumHafen) is not { Length: >= 2 } weg || MarktabfahrtVon(weg, karren.Typ)?.Zufahrt != z)
        {
            k.SonderAb = true;
            return;
        }
        k.Sonder = true;
        k.SonderWeg = weg;
        k.SonderNummer++;
        k.SonderMeter = 0f;
        k.SonderDauer = Math.Max(1, w.KarrenFahrt(karren, null, nach).Minuten);
        k.SonderSchluessel = direkt ? (karren.Zustand, karren.Ankunft, "", nach?.Name ?? "") : null;
        k.WegRef = null;
        k.AufWeg = false;
        k.Fahrt = new(Karrenphase.Hin, k.SonderNummer, z.HeimVor - deichsel, 1f);
    }

    /// <summary>So viele Meter rollt ein Wagen noch, bis er vor einer Sonderfahrt ausblendet.</summary>
    private const float MarktAusrollen = 6f;

    /// <summary>Nach der Straße: in die Schlange, wenn er dorthin gehört (<see cref="Marktschlange.Einreihen{T}"/>).</summary>
    private void KarrenEinreihen(Karren karren, KarrenAnsicht k, Karrenzug zug, Marktzufahrt z, Vector3[] weg, float laenge, float deichsel, bool gesetzt) =>
        k.Fahrt = Marktschlange.Einreihen(MarktsteuerungVon(z), karren, k.Schlange, k.Fahrt, karren.Typ, KarrenWeg2D(weg), k.Bereich.Von, laenge, deichsel,
            zug.Etappe == Etappe.Markt && !MarktFort(karren, _wirtschaft), gesetzt);

    /// <summary>Kommt er auf keinen Platz und muss Platz machen oder heim? (<see cref="Marktschlange.Umkehren{T}"/>); null: nichts zu tun.</summary>
    private Bildschrittergebnis? KarrenUmkehren(Karren karren, KarrenAnsicht k, Karrenzug zug, Marktanfahrt? anfahrt, in Fahrbild bild, float deichsel, bool gesetzt, double jetzt)
    {
        if (anfahrt is null || gesetzt) { (k.Schlange.Kehrt, k.Schlange.Seit, k.Schlange.Aus) = (false, null, false); return null; }
        return Marktschlange.Umkehren(MarktsteuerungVon(anfahrt.Zufahrt), karren, k.Schlange, k.Fahrt, karren.Typ, anfahrt,
            zug.Fahrt > k.Fahrt.Fahrt || zug.Etappe is Etappe.Zurueck or Etappe.Hof, bild, deichsel, jetzt, _wirtschaft?.Daten.Logistik.VerweilenMinuten ?? 0);
    }

    /// <summary>Steht der Wagen am Abzweig, hat er einen Platz und rangiert keiner, beginnt die Einfahrt.</summary>
    private bool KarrenEinparken(Karren karren, KarrenAnsicht k, Marktzufahrt z, float laenge, float deichsel, bool nachzuegler)
    {
        if (!Marktparkplaetze.HatPlatz(karren.Typ) || k.Parken is not null || k.Fahrt.Phase != Karrenphase.Hin || k.Deckkraft < 1f || laenge - k.Meter - deichsel > Marktparkplaetze.WartenVor + 0.02f) return false;
        if (MarktsteuerungVon(z).Einfahren(karren, nachzuegler) is not { } platz) return false;
        k.Parken = Parkfahrt.Einfahren(z, z.Plaetze[platz]);
        return true;
    }

    /// <summary>Eine Sonderfahrt (von einem anderen Betrieb oder vom Hafen) kommt an der Zufahrt an und biegt ein: Ab jetzt gehört der Wagen wieder auf den gewohnten Weg seines Betriebs.</summary>
    private void MarktSonderAngekommen(Karren karren, BetriebsAnsicht ansicht, KarrenAnsicht k)
    {
        var weg = KarrenWeg(ansicht);
        var (hin, zurueck) = ZugProfileVon(ansicht.Betrieb, karren, ansicht);
        k.ZugProfile = (hin, zurueck);
        k.Zug.Abgleichen(karren.Zustand == KarrenZustand.ZumMarkt ? KarrenZustand.ZumMarkt : KarrenZustand.AmMarkt, 1, hin, zurueck);
        k.Sonder = false;
        k.SonderWeg = null;
        k.SonderSchluessel = null;
        k.WegRef = weg;
        k.WegZumHafen = false;
        k.AufWeg = true;
        k.Spur = KarrenSpurVon(ansicht);
        k.Fahrt = new(Karrenphase.Hin, k.Zug.Fahrt, Karrenblende.Halt(karren.Typ, WegLaenge(weg)), 1f);
    }

    /// <summary>Ein Pferdekarren, der gerade in der Schlange vor dem Markt aufgestellt wurde (<see cref="Marktanfahrt.Hinstellen"/>).</summary>
    private void KarrenHinstellen(KarrenAnsicht k, Marktanfahrt? anfahrt, float meter)
    {
        if (anfahrt is not null && !Marktparkplaetze.HatPlatz(k.Typ) && k.Lauf is { } lauf && anfahrt.Hinstellen(lauf, meter)) KarrenLaufZeigen(k, lauf);
    }

    /// <summary>Dasselbe für einen Pferdekarren: Er hat keinen Stellplatz und bleibt am Abzweig stehen, wo er ist. Falsch: Der Weg seines Betriebs endet woanders.</summary>
    private bool MarktSonderAmAbzweig(Karren karren, BetriebsAnsicht ansicht, KarrenAnsicht k, Vector3[] weg, float vorEnde, float deichsel)
    {
        var eigener = KarrenWeg(ansicht);
        if (ReferenceEquals(eigener, weg) || MarktanfahrtVon(eigener, karren.Typ, KarrenSpurVon(ansicht))?.Zufahrt != MarktanfahrtVon(weg, karren.Typ, KarrenSpur)?.Zufahrt) return false;
        MarktSonderAngekommen(karren, ansicht, k);
        k.Fahrt = k.Fahrt with { Meter = WegLaenge(eigener) - vorEnde - deichsel };
        return true;
    }

    // ── Messung für den Film (--parkmessung=1) ──
    private static readonly bool ParkMessung = OS.GetCmdlineUserArgs().Contains("--parkmessung=1");
    private readonly Dictionary<KarrenAnsicht, string> _parkGemeldet = new();

    private void KarrenParkMelden(KarrenAnsicht k, double jetzt)
    {
        var stand = k.Parken is { } p ? $"{p.Phase} {p.Platz.Name}" : $"{k.Fahrt.Phase}";
        if (_parkGemeldet.GetValueOrDefault(k) == stand) return;
        _parkGemeldet[k] = stand;
        GD.Print(FormattableString.Invariant($"[parken] {k.KlangName}: {stand}, Minute {jetzt:0.0}, Zugpunkt {k.Lauf?.ZugX:0.00}/{k.Lauf?.ZugZ:0.00}, Deckkraft {k.Deckkraft:0.00}"));
    }
}
