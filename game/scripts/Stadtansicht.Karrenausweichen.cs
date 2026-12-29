using System.Diagnostics;
using Godot;
using Reichsgilde.Core.Buerger;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Figuren weichen Wagen aus (Teil der <c>partial class Stadtansicht</c>, Rechnung in Karrenausweichen.cs, Karrenvorlauf.cs und Karrenvorschau.cs): einmal je Bild die Streifen und die
/// vorausgerechnete Fahrt aller sichtbaren Wagen, je laufender Figur die Wagen in der Nähe und ihr Weg voraus. Liest nur; geändert wird allein der seitliche Versatz im Bild.
/// </summary>
public partial class Stadtansicht
{
    private readonly List<Karrenausweichen.Streifen> _wagenstreifen = new(), _wagenNah = new(), _verborgeneStreifen = new(); // die letzten nur für Stehende: noch am Start
    private int _wagenstreifenAnzahl, _verborgeneAnzahl;
    private long _streifenTicks, _ausweichTicks; // Stoppuhr, nur mit --passantenprofil=1: die Streifen aller Wagen und das Ausweichen aller Figuren

    /// <summary>So weit (Meter) neben dem Bild weichen Figuren schon aus; weiter draußen sieht es niemand.</summary>
    private const float WagenRand = 40f;

    /// <summary>Was jeder sichtbare Wagen belegt: Umrisse und Bahn voraus. Die Figuren laufen vor den Wagen, darum gilt die Lage des vorigen Bildes und die Bahn einen Bildschritt weiter.</summary>
    private void WagenstreifenRechnen(float sekunden)
    {
        var uhr = ProfilMessen ? Stopwatch.GetTimestamp() : 0;
        (_wagenstreifenAnzahl, _verborgeneAnzahl) = (0, 0);
        foreach (var (karren, a) in _karren) WagenstreifenDazu(karren, a, sekunden);
        foreach (var (verkauft, a) in _karrenAbschied) WagenstreifenDazu(verkauft, a, sekunden);
        if (ProfilMessen) _streifenTicks += Stopwatch.GetTimestamp() - uhr;
    }

    private void WagenstreifenDazu(Karren karren, KarrenAnsicht a, float sekunden)
    {
        var typ = karren.Typ;
        // Ein Sonderwagen, der noch verborgen am Start wartet, zählt nur für Stehende
        var verborgen = a.Sonder && a.Deckkraft <= 0f && a.Fahrt.Phase == Karrenphase.Hin && a.SonderWeg is not null
            && a.Meter <= a.Bereich.Von + 0.05f && a.Bereich.Bis > a.Bereich.Von; // nicht, wer hinter seinem sichtbaren Stück verborgen fährt
        if (!verborgen && (a.Deckkraft <= 0f || !a.Wurzel.Visible) || a.Lauf is not { Bereit: true } lauf) return;
        // Außerhalb des Bildes (mit Rand) weicht niemand aus: kein Aufwand für die Bahn
        if (!ImBild(new Vector3((float)lauf.VorneX, 0, (float)lauf.VorneZ), WagenRand + 15f)) return;
        var liste = verborgen ? _verborgeneStreifen : _wagenstreifen;
        var nummer = verborgen ? _verborgeneAnzahl++ : _wagenstreifenAnzahl++;
        if (nummer == liste.Count) liste.Add(new());
        var s = liste[nummer];
        s.Leeren();
        var (kasten, zug) = Marktparkraum.Huellen(lauf, typ);
        s.Teile.Add(kasten);
        s.Teile.Add(zug);
        s.Tempo = a.Geschwindigkeit;
        if (verborgen) s.Ab = Math.Max(0f, a.Bereich.Von - a.Meter) / Math.Max(a.Tempo, 1f);
        else if (a.Parken is null && a.Bahn is { } bahn)
        {
            var kopf = Karrenblende.Kopf(typ, (float)lauf.Deichsel);
            var (hier, kurs) = bahn(a.BahnMeter);
            // Die Bahn zählt je nach Fahrt vom oder zum Hof aufwärts oder abwärts
            var vor = a.Gebucht is not null || System.Numerics.Vector2.Dot(bahn(a.BahnMeter + 0.2f).Zug - hier, kurs) >= 0 ? 1f : -1f;
            var halb = Karrenblende.Breite(typ) / 2;
            var ende = s.Tempo < 0.05f ? 1f : 14f;
            // Am Markt biegt er vom Wartepunkt auf einen Platz ab; welcher, steht erst dort fest, aber alle Einfahrten beginnen gleich: die zum hintersten zählt schon vorher
            Parkbahn? einfahrt = null;
            var abzweig = 0f;
            if (a.Gebucht is null && a.Fahrt.Phase == Karrenphase.Hin && Marktparkplaetze.HatPlatz(typ) && (a.Sonder ? a.SonderWeg : a.WegRef) is { } weg && MarktanfahrtVon(weg, typ, a.Spur) is { } anfahrt
                && WegLaenge(weg) - Marktparkplaetze.WartenVor - a.Meter - (float)lauf.Deichsel is var bisDort && bisDort < ende)
                (einfahrt, abzweig) = (Marktparkplaetze.Einfahrt(anfahrt.Zufahrt, anfahrt.Zufahrt.Plaetze[^1]), bisDort);
            for (var m = 0f; m < ende; m += Karrenausweichen.Stueck)
            {
                if (einfahrt is not null && kopf - (float)lauf.Deichsel + s.Tempo * sekunden + m + Karrenausweichen.Stueck / 2 - abzweig is var dahinter && dahinter > 0)
                {
                    var (x, z, kx, kz) = einfahrt.Bei(dahinter);
                    s.Teile.Add(new((float)x, (float)z, (float)kx, (float)kz, Karrenausweichen.Stueck / 2 + 0.1f, halb));
                    continue;
                }
                var (ort, richtung) = bahn(a.BahnMeter + vor * (kopf + s.Tempo * sekunden + m + Karrenausweichen.Stueck / 2));
                if (a.Gebucht?.Fahrt.Zurueck(a.BahnMeter + m) == true) ort -= richtung * (kopf + kopf + (float)lauf.Deichsel + Karrenabstand.KarrenGespann(typ).Hinten); // rückwärts ist das Heck vorn
                s.Teile.Add(new(ort.X, ort.Y, richtung.X, richtung.Y, Karrenausweichen.Stueck / 2 + 0.1f, halb));
            }
        }
        else if (a.Parken is { Rangiert: true } parken) // Ein- und Ausparken: seine Parkbahn, ab der Spitze des Gespanns
        {
            var halb = Karrenblende.Breite(typ) / 2;
            var spitze = Karrenblende.Kopf(typ, (float)lauf.Deichsel) - (float)lauf.Deichsel;
            for (var m = 0f; m < 14f; m += Karrenausweichen.Stueck)
            {
                var weiter = s.Tempo * sekunden + m + Karrenausweichen.Stueck / 2;
                var (x, z, kx, kz) = parken.Voraus(weiter);
                s.Teile.Add(new((float)(x + kx * spitze), (float)(z + kz * spitze), (float)kx, (float)kz, Karrenausweichen.Stueck / 2 + 0.1f, halb));
                if (parken.Voraus(weiter + 0.01) is var danach && danach.X == x && danach.Z == z) break; // Ende der Bahn
            }
        }
        s.Umfassen((float)lauf.VorneX, (float)lauf.VorneZ);
        s.Vorlauf = WagenVorausrechnen(karren, a, lauf, sekunden, verborgen ? s.Ab : null);
    }

    /// <summary>
    /// Führt die Vorausrechnung eines Wagens nach (<see cref="Karrenvorlauf"/>): seine Straße und am Markt die Einfahrt auf seinen Platz (ist keiner zugeteilt, zählt der hinterste), beim
    /// Ausparken die Straße heim. Null: Er steht auf seinem Platz.
    /// </summary>
    /// <param name="ab">Er wartet noch verborgen am Start: Dort erscheint er in so vielen Sekunden und fährt dann mit dem Tempo seiner Fahrt.</param>
    private Karrenvorlauf? WagenVorausrechnen(Karren karren, KarrenAnsicht a, Gespannlauf lauf, float sekunden, float? ab = null)
    {
        var (typ, parken) = (karren.Typ, a.Parken);
        if (a.Gebucht is { } gebucht) return GebuchtVorausrechnen(typ, a, gebucht, lauf, sekunden);
        if (parken is { Rangiert: false } || (a.Sonder ? a.SonderWeg : a.WegRef) is not { Length: > 1 } weg) return null;
        var hin = parken is null && a.ZumMarkt;
        var strasse = new Fahrkennung(weg, hin, a.Spur);
        var (jetzt, danach) = (strasse, (Fahrkennung?)null);
        if (parken is not null) (jetzt, danach) = (Fahrstueck.Parken(parken.Phase, parken.Platz), parken.Phase == Parkphase.Ausfahrt ? strasse : null);
        else if (hin && Marktparkplaetze.HatPlatz(typ) && MarktanfahrtVon(weg, typ, a.Spur) is { Zufahrt: var z }) danach = Fahrstueck.Parken(Parkphase.Einfahrt, z.Plaetze[MarktsteuerungVon(z).Zugeteilt(karren) ?? z.Plaetze.Length - 1]);
        var vorlauf = a.Vorlauf ??= new(typ);
        if (!vorlauf.Gilt(jetzt, danach)) vorlauf.Beginnen(Stueck(jetzt), danach is { } d ? Stueck(d) : null);
        else if (ab is null && a.Geschwindigkeit < Karrenausweichen.Steht && vorlauf.Zahl == Karrenvorlauf.Lagen) return vorlauf; // er steht, da ändert sich nichts
        var (meter, faehrt) = ab is null ? (parken is null ? a.Meter : (float)parken.Meter, a.Geschwindigkeit) : (Math.Max(a.Meter, a.Bereich.Von), Math.Max(a.Tempo, 1f));
        vorlauf.Nachfuehren(lauf, meter, faehrt, Math.Max(a.Tempo, 1f), (float)_simulation!.Takt.Tempo, sekunden - (ab ?? 0f),
            ImBild(new Vector3((float)lauf.HintenX, 0, (float)lauf.HintenZ), 3f)); // so nah am Bild fährt er schon auf seiner Schleppkurve (KarrenRandMeter)
        return vorlauf;

        Fahrstueck Stueck(in Fahrkennung k)
        {
            var anfahrt = MarktanfahrtVon(weg, typ, a.Spur);
            if (k.Phase is { } phase) return Fahrstueck.Parken(parken?.Zufahrt ?? anfahrt!.Zufahrt, phase, k.Platz!);
            var (laenge, deichsel) = (WegLaenge(weg), (float)lauf.Deichsel);
            var halt = Karrenblende.Halt(typ, laenge);
            // Hin bis zum Halt oder zum Wartepunkt am Markt; heim zählen die Meter abwärts, nach dem Ausparken ab der Stelle, an der er auf die Straße kommt
            var (von, bis) = hin ? (0f, anfahrt is null ? halt : laenge - deichsel - Marktparkplaetze.WartenVon(typ, anfahrt.Ecke))
                : (parken is null ? laenge : Math.Min(halt, laenge - parken.Zufahrt.HeimVor + deichsel), KarrenBereich(weg, laenge, typ, false, halt, deichsel).Von);
            return new(k, von, bis, KarrenBahn(weg, laenge, typ, hin, deichsel, a.Spur, anfahrt, a.Sonder ? MarktabfahrtVon(weg, typ) : null));
        }
    }

    // Eine gebuchte Fahrt voraus: ihre eigene Bahn bis zum Ende des Abschnitts. Null: Er steht am Halt oder setzt zurück (dann zählen seine Umrisse und der Streifen dahinter)
    private Karrenvorlauf? GebuchtVorausrechnen(string typ, KarrenAnsicht a, Buchungsbild bild, Gespannlauf lauf, float sekunden)
    {
        if (a.Rueckwaerts || a.Fahrt.Phase == Karrenphase.Halt || a.SonderWeg is not { } weg) return null;
        var jetzt = new Fahrkennung(weg, true, a.Spur);
        var vorlauf = a.Vorlauf ??= new(typ);
        if (!vorlauf.Gilt(jetzt, null)) vorlauf.Beginnen(new(jetzt, bild.Meter - a.Meter, bild.Meter - a.Meter + a.Bereich.Bis, bild.Fahrt.Bahn), null);
        else if (a.Geschwindigkeit < Karrenausweichen.Steht && vorlauf.Zahl == Karrenvorlauf.Lagen) return vorlauf;
        vorlauf.Nachfuehren(lauf, bild.Meter, a.Geschwindigkeit, Math.Max(a.Tempo, 1f), (float)_simulation!.Takt.Tempo, sekunden, ImBild(new Vector3((float)lauf.HintenX, 0, (float)lauf.HintenZ), 3f));
        return vorlauf;
    }

    private readonly (float X, float Z)[] _wegorte = new (float, float)[Karrenausweichen.Sicht + 3];

    // Kommt ein Stück des Streifens in die Reichweite der Figur?
    private static bool StreifenNah(Karrenausweichen.Streifen s, Vector3 hier)
    {
        foreach (var r in s.Teile)
        {
            var (dx, dz) = (r.X - hier.X, r.Z - hier.Z);
            var weit = r.HalbU + r.HalbV + Karrenausweichen.Sicht + 1f;
            if (dx * dx + dz * dz < weit * weit) return true;
        }
        return false;
    }

    private readonly Karrenausweichen.Probe[] _wegproben = new Karrenausweichen.Probe[Karrenausweichen.Sicht + 2];
    private readonly (float Links, float Rechts)[] _wegraum = new (float, float)[Karrenausweichen.Sicht + 2];
    private Karrenvorschau.Marktraum? _marktraum;

    // Die Wagen, deren Streifen in Reichweite ist, nach _wagenNah
    private bool WagenSammeln(Vector3 hier)
    {
        _wagenNah.Clear();
        for (var i = 0; i < _wagenstreifenAnzahl; i++)
        {
            var s = _wagenstreifen[i];
            var (dx, dz) = (s.X - hier.X, s.Z - hier.Z);
            var weit = s.Umkreis + Karrenausweichen.Sicht;
            if (dx * dx + dz * dz < weit * weit && StreifenNah(s, hier)) _wagenNah.Add(s);
        }
        return _wagenNah.Count > 0 && ImBild(hier, WagenRand);
    }

    /// <summary>Wohin die Figur vor den Wagen in der Nähe geht (seitliche Lage rechts der Wegmitte). <paramref name="links"/> und <paramref name="rechts"/>: Grenzen der seitlichen Lage hier.</summary>
    private Karrenausweichen.Ergebnis WagenAusweichen(Passant p, Passantenspur.IMittellinie mitte, float strecke, float laenge, Vector3 hier, Vector3 quer, float spur, float links, float rechts, float tempo)
    {
        if (!WagenSammeln(hier)) { p.KarrenPlan?.Vergessen(); return new(spur, 0, false, false, float.MinValue, float.MaxValue); }
        // Die Orte einmal holen, die Richtung nach rechts aus den Nachbarn
        var orte = _wegorte;
        var bis = 0;
        for (var k = 0; k <= Karrenausweichen.Sicht + 2 && strecke + k - 1 <= laenge; k++, bis++) orte[k] = mitte.Bei(Math.Max(0f, strecke + k - 1));
        var (linksHier, rechtsHier) = (links, rechts);
        var anzahl = 0;
        for (var k = -1; k <= Karrenausweichen.Sicht; k++)
        {
            var m = strecke + k;
            if (m > laenge) break;
            var (rx, rz) = (quer.X, quer.Z);
            var (x, z) = (hier.X + rz * k, hier.Z - rx * k); // vor dem Anfang gerade zurück
            if (k != 0 && m >= 0f)
            {
                (x, z) = orte[k + 1];
                var (vor, nach) = (orte[Math.Max(k, 0)], orte[Math.Min(k + 2, bis - 1)]);
                var (fx, fz) = (nach.X - vor.X, nach.Z - vor.Z);
                var l = MathF.Sqrt(fx * fx + fz * fz);
                if (l > 0.01f) (rx, rz) = (-fz / l, fx / l);
                var halb = Math.Max(mitte.Halbbreite(m) - Passantenspur.Wandabstand, 0f); // wird es voraus enger, zählt das schon hier
                if (k > 0) (links, rechts) = (Math.Max(links, -halb), Math.Min(rechts, halb));
            }
            _wegraum[anzahl] = (links, rechts);
            _wegproben[anzahl++] = new(x, z, rx, rz);
        }
        var jetzt = spur + p.Ausweichen + p.Seitlich;
        var e = Karrenausweichen.Rechnen(_wegproben.AsSpan(0, anzahl), _wagenNah, p.Radius, spur, jetzt, links, rechts, p.KarrenSeite, _wegraum.AsSpan(0, anzahl));
        // Eine Wand auf der gewählten Seite: Dorthin schöbe der Wandabstand sie zurück in den Wagen, also gilt der Rand vor der Wand
        if (e.Aktiv && KollisionsFix && _begehbar is { } begehbar && Mathf.Abs(e.Ziel) > 0.01f)
        {
            var anteil = begehbar.Anteil(hier.X, hier.Z, hier.X + quer.X * e.Ziel, hier.Z + quer.Z * e.Ziel);
            if (anteil < 1f)
            {
                var rand = e.Ziel * anteil;
                if (rand < 0) links = Math.Max(links, rand); else rechts = Math.Min(rechts, rand);
                for (var k = 0; k < anzahl; k++) _wegraum[k] = rand < 0 ? (Math.Max(_wegraum[k].Links, rand), _wegraum[k].Rechts) : (_wegraum[k].Links, Math.Min(_wegraum[k].Rechts, rand));
                e = Karrenausweichen.Rechnen(_wegproben.AsSpan(0, anzahl), _wagenNah, p.Radius, spur, jetzt, links, rechts, p.KarrenSeite, _wegraum.AsSpan(0, anzahl), nochmal: true);
            }
        }
        if (!ImBild(hier, KarrenWartenRand)) { p.KarrenPlan?.Vergessen(); return e; }
        // Dieselbe Schwelle wie beim Seitschritt im Stehen (Laufen): So rechnet die Vorschau, wie sie wirklich steht
        if (e.Aktiv && p.Bremse < 0.2f && !p.TrittLaeuft && Math.Abs(e.Ziel - jetzt) < Karrenausweichen.TrittAb) e = e with { Ziel = jetzt };
        var proben = _wegproben.AsSpan(0, anzahl);
        var stehHalt = Karrenvorschau.HaltVorStehenden(e, proben, _wagenNah, p.Radius, spur, jetzt, links, rechts, p.KarrenSeite, _wegraum.AsSpan(0, anzahl));
        // Sie steht schon eine Weile, weil andere sie aufhalten (nicht die Wagen); am Ende ihres Weges bleibt sie draußen stehen (beim Schlendern immer)
        var geher = new Karrenvorschau.Geher(mitte, laenge, strecke, p.Nummer, (p.VersatzStart.X, p.VersatzStart.Z), p.Radius, jetzt, tempo, p.Bremse, p.Ausweichwinkel, !p.ImBildMerk,
            (float)(_bildSekunden * _simulation!.Takt.Tempo), p.Bremse < 0.2f && p.KarrenBremse > 0.9f, p.ImBummel || p.FuerWeg is { } w && Draussen(w.Nach), (float)_simulation.Takt.Tempo, linksHier, rechtsHier);
        // Führt die Entscheidung auch an den Wagen vorbei, so wie sie wirklich fahren? Sonst ein besserer Plan
        return Karrenvorschau.Pruefen(p.KarrenPlan ??= new(), geher, e, _wagenNah, proben, KollisionsFix ? _begehbar : null,
            _marktraum ??= (x, z, rx, rz, radius) => FlaechenRaum(radius, new(x, 0, z), new(rx, 0, rz)), stehHalt);
    }

    private readonly List<Karrenbeiseite.Stueck> _stehStuecke = new();
    private readonly List<(Karrenbeiseite.Steher Wer, System.Numerics.Vector2 Platz, float Radius)> _stehGruppe = new(4);
    private readonly List<Passant> _stehLeute = new(4);
    private int _karrenOhnePlatz;

    /// <summary><see cref="StehenVorWagen"/>, mit <c>--passantenprofil=1</c> in der Stoppuhr „Ausweichen“ mitgezählt.</summary>
    private void StehenGemessen(Passant p, float sekunden)
    {
        var uhr = ProfilMessen ? Stopwatch.GetTimestamp() : 0;
        StehenVorWagen(p, sekunden);
        if (ProfilMessen) _ausweichTicks += Stopwatch.GetTimestamp() - uhr;
    }

    /// <summary>
    /// Wer am Markt oder in der Gasse steht und dem ein Wagen nach seiner Vorausrechnung zu nahe käme, tritt mit Schritten beiseite und danach an seinen Platz zurück
    /// (<see cref="Karrenbeiseite"/>); eine Gesprächsgruppe gemeinsam. Wer schöpft, lehnt oder sitzt, bleibt. Erscheint sie erst neben ihm, steht sie gleich dort, und passt
    /// sie nirgends hin, erst wenn er vorbei ist.
    /// </summary>
    private void StehenVorWagen(Passant p, float sekunden)
    {
        var (markt, stelle) = (p.Stand is { Item1.Ort: Stadtort.Markt }, p.AlteMarktstelle >= 0 ? p.AlteMarktstelle : p.Marktstelle);
        if (p.ImBummel || p.Figur is not { } figur || markt && stelle >= 0 && (_marktstellen[stelle].Bewegung == "Sitzen" || _marktstellen[stelle].Art is Marktbummel.Art.Brunnen or Marktbummel.Art.Rand)) return;
        var (s, platz) = (p.Beiseite, p.StandOrt);
        var takt = (float)_simulation!.Takt.Tempo;
        if (takt <= 0f && p.ImBildMerk || !s.Verschoben && !ImBild(platz, WagenRand)) return; // Pause: alles steht
        // Die Wagen, die ihr oder einem Ziel neben ihr nahe kommen
        _stehStuecke.Clear();
        _wagenNah.Clear();
        var (rand, voll) = (p.Radius + Karrenbeiseite.Weitest + Karrenbeiseite.Luft, true);
        void Dazu(Karrenausweichen.Streifen w, bool sichtbar)
        {
            if (w.Vorlauf?.Reicht(platz.X, platz.Z, rand) != true && w.Teile[0].Abstand(platz.X, platz.Z) > rand && w.Teile[1].Abstand(platz.X, platz.Z) > rand) return;
            if (sichtbar) _wagenNah.Add(w);
            Karrenbeiseite.Sammeln(_stehStuecke, w.Teile[0], w.Teile[1], w.Vorlauf, w.Ab);
            voll &= w.Vorlauf is null || w.Vorlauf.Zahl == Karrenvorlauf.Lagen;
        }
        for (var i = 0; i < _wagenstreifenAnzahl; i++) Dazu(_wagenstreifen[i], true);
        for (var i = 0; i < _verborgeneAnzahl; i++) Dazu(_verborgeneStreifen[i], false);
        if (_stehStuecke.Count == 0 && !s.Verschoben)
        {
            if (p.VorWagenVerborgen) (p.Knoten.Visible, p.VorWagenVerborgen) = (true, false);
            return;
        }
        // Im Gespräch machen alle denselben Schritt (in der Reihenfolge der Stellen)
        _stehGruppe.Clear();
        _stehLeute.Clear();
        if (markt && stelle >= 0 && _marktstellen[stelle].Gruppe is var gruppe and >= 0)
            foreach (var k in GruppenStellen(gruppe))
                if (_marktBelegt[k] is var wer and >= 0 && _passanten.TryGetValue(wer, out var q) && q.Stand is { Item1.Ort: Stadtort.Markt } && (q.Marktstelle == k || q.AlteMarktstelle == k) && !q.ImBummel)
                    _stehLeute.Add(q);
        if (!_stehLeute.Contains(p)) _stehLeute.Add(p);
        var ich = _stehLeute.IndexOf(p);
        foreach (var q in _stehLeute) _stehGruppe.Add((q.Beiseite, new(q.StandOrt.X, q.StandOrt.Z), q.Radius));
        // Der Merker ImBildMerk ist veraltet, solange ihr neuer Weg noch auf die Wegsuche wartet: hier neu hinsehen, sonst spränge oder verschwände sie im Bild
        var gesehen = p.ImBildMerk || p.Knoten.Visible && ImBild(p.Knoten.Position);
        var ohnePlatz = s.OhnePlatz;
        Karrenbeiseite.Entscheiden(_stehGruppe, ich, _stehStuecke, () => StehendeNeben(p), StehtFrei, takt, !gesehen, voll);
        if (s.OhnePlatz && !ohnePlatz)
        {
            _karrenOhnePlatz++;
            if (KarrenMessung) GD.Print($"[karren] Figur {p.Nummer} findet neben dem Wagen keinen Platz, bei {platz.X:0.0}/{platz.Z:0.0}, bisher {_karrenOhnePlatz}");
        }
        var (vorher, ging) = (s.Versatz, s.Tritt);
        // Gleich hingestellt wird sie nur, wenn man weder sie noch ihr Ziel sieht; sonst ginge sie am Bildrand mit einem Sprung ins Bild
        var blick = Karrenbeiseite.Gehen(s, p.Knoten.Rotation.Y, sekunden, takt, !gesehen && !ImBild(AufFuss(platz + new Vector3(s.Ziel.X, 0, s.Ziel.Y))));
        if (s.Versatz != vorher || s.Versatz != default) p.Knoten.Position = AufFuss(platz + new Vector3(s.Versatz.X, 0, s.Versatz.Y));
        if (s.Tritt)
        {
            p.Knoten.Rotation = new Vector3(0, blick, 0);
            BewegungSetzen(figur, "Gehen", Karrenbeiseite.Gehtempo * takt / (GehenTempo * figur.Beinfaktor));
        }
        else if (ging)
        {
            // Danach stehen, am Markt dreht sie sich zurück und tut wie vorher (AmMarktStellen; kommt das wegen eines neuen Wegs nicht mehr dran, steht sie wenigstens)
            BewegungSetzen(figur, "Stehen");
            if (markt) p.Drehen = true;
        }
        var hier = p.Knoten.Position;
        if (!gesehen && Karrenausweichen.ImWagen(_wagenNah, hier.X, hier.Z, p.Radius, 5)) (p.Knoten.Visible, p.VorWagenVerborgen) = (false, true);
        else if (p.VorWagenVerborgen) (p.Knoten.Visible, p.VorWagenVerborgen) = (true, false);
    }

    /// <summary><see cref="LeuteImUmriss"/>, mit <c>--passantenprofil=1</c> in der Stoppuhr „Ausweichen“ mitgezählt.</summary>
    private bool LeuteImUmrissGemessen(string typ, (System.Numerics.Vector2 Zug, System.Numerics.Vector2 Kurs) ort, Karrenvorlauf? fahrt)
    {
        var uhr = ProfilMessen ? Stopwatch.GetTimestamp() : 0;
        var ja = LeuteImUmriss(typ, ort, fahrt);
        if (ProfilMessen) _ausweichTicks += Stopwatch.GetTimestamp() - uhr;
        return ja;
    }

    // Steht oder geht jemand dort, wo ein Wagen an dieser Stelle seiner Bahn stünde, oder liefe sie hinein, wenn er jetzt losfährt?
    private bool LeuteImUmriss(string typ, (System.Numerics.Vector2 Zug, System.Numerics.Vector2 Kurs) ort, Karrenvorlauf? fahrt)
    {
        var gespann = Wegbogen.Gespann(typ);
        gespann.Setzen(ort.Zug.X, ort.Zug.Y, ort.Kurs.X, ort.Kurs.Y);
        var (kasten, zug) = Marktparkraum.Huellen(gespann, typ);
        var weit = Mathf.Max(1f, 2f / Mathf.Max(1f, (float)_simulation!.Takt.Tempo)); // echte Sekunden: 2 bei Tempo 1, sonst 1
        foreach (var p in _passanten.Values)
        {
            if (!p.Knoten.Visible && !p.VorWagenVerborgen) continue;
            var o = new System.Numerics.Vector2(p.Knoten.Position.X, p.Knoten.Position.Z);
            // Wer geht, zählt auch auf ihrem Weg voraus, sonst erschiene der Wagen dicht neben ihr, und sie liefe hinein. Wer steht, zählt nur, wo sie ist (vor dem Wagen tritt sie
            // beiseite, StehenVorWagen); tritt sie gerade, wartet er, bis sie aus dem Weg ist
            var (geht, tempo) = (p.Stand is null, new Vector2(p.Geschwindigkeit.X, p.Geschwindigkeit.Z).Length());
            if (Karrenbeiseite.Trifft(kasten, zug, fahrt, t => geht && p.Mitte is { } m ? Karrenbeiseite.Voraus(m, m.Laenge, p.Wegstelle, o, tempo, t) : o, p.Radius,
                geht || p.Beiseite.Versatz != p.Beiseite.Ziel ? weit : 0f)) return true;
        }
        return false;
    }

    // Die anderen Stehenden in Reichweite eines Schritts, mit ihrem Platz und, falls sie beiseite treten, ihrem Ziel (nur außerhalb ihrer Gesprächsgruppe)
    private IReadOnlyList<(System.Numerics.Vector2 Ort, float Radius)> StehendeNeben(Passant p)
    {
        var aus = new List<(System.Numerics.Vector2, float)>();
        var weit = 2 * Karrenbeiseite.Weitest;
        foreach (var q in _passanten.Values)
        {
            var o = q.StandOrt;
            if (q.Stand is not { Item1.Ort: Stadtort.Markt or Stadtort.Gasse } || MathF.Abs(o.X - p.StandOrt.X) > weit || MathF.Abs(o.Z - p.StandOrt.Z) > weit || _stehLeute.Contains(q)
                || !q.Knoten.Visible && !q.VorWagenVerborgen) continue;
            var platz = new System.Numerics.Vector2(o.X, o.Z);
            aus.Add((platz, q.Radius));
            if (q.Beiseite.Ziel != default) aus.Add((platz + q.Beiseite.Ziel, q.Radius));
        }
        return aus;
    }

    // Führt der Schritt an keinem Stand, keiner Bank, keinem Brunnen und keiner Wand vorbei hinein?
    private bool StehtFrei(System.Numerics.Vector2 a, System.Numerics.Vector2 b, float radius)
    {
        if (PlatzBei(new Vector3(a.X, 0, a.Y))?.Flaeche is { } flaeche && !flaeche.Sichtlinie((a.X, a.Y), (b.X, b.Y), radius)) return false;
        if (_begehbar is not { } waende) return true;
        var mindestens = MathF.Min(Begehbarkeit.Luft, waende.Abstand(a.X, a.Y)) - 0.001f;
        var schritte = Math.Max(1, (int)MathF.Ceiling(System.Numerics.Vector2.Distance(a, b) / 0.15f));
        for (var i = 1; i <= schritte; i++)
        {
            var o = System.Numerics.Vector2.Lerp(a, b, (float)i / schritte);
            if (waende.Abstand(o.X, o.Y) < mindestens) return false;
        }
        return true;
    }

    /// <summary>So weit (Meter) neben dem Bild warten Figuren noch vor Wagen und prüfen ihre Entscheidung an deren Fahrt; weiter draußen gehen sie durch.</summary>
    private const float KarrenWartenRand = 10f;

    /// <summary>Mehr Rückstand (Meter) sammelt niemand vor einem Wagen: Wartet sie länger, kommt sie später an.</summary>
    private const float RueckstandVorWagen = 15f;

    private int _karrenDurchgegangen;

    /// <summary>
    /// Wie schnell sie vor den Wagen weitergeht (Anteil ihres Tempos). Stehen sie länger als <see cref="Karrenausweichen.Geduld"/>, geht sie durch; der Fall wird gezählt.
    /// Wer noch unsichtbar im Haus wartet, bleibt drin, bis der Wagen vor der Tür weg ist. Außerhalb des Bildes wartet niemand.
    /// </summary>
    private float KarrenBremsen(Passant p, in Karrenausweichen.Ergebnis e, float tempo, Vector3 hier)
    {
        if (float.IsInfinity(e.Halt))
        {
            if (p.Bremse > 0.8f) (p.KarrenWarten, p.KarrenDurch) = (0f, false); // erst wenn sie wieder geht
            return 1f;
        }
        if (p.KarrenDurch || !ImBild(hier, KarrenWartenRand)) return 1f;
        var bremse = e.Bremse(tempo);
        if (!e.Steht) p.KarrenWarten = 0f;
        else if (bremse < 0.3f && !p.WartetDrinnen) p.KarrenWarten += (float)(_bildSekunden * _simulation!.Takt.Tempo);
        if (p.KarrenWarten < Karrenausweichen.Geduld) return bremse;
        p.KarrenDurch = true;
        _karrenDurchgegangen++;
        if (KarrenMessung) GD.Print($"[karren] Figur {p.Nummer} geht nach {p.KarrenWarten:0.0} s Warten durch, bei {hier.X:0.0}/{hier.Z:0.0}, bisher {_karrenDurchgegangen}");
        return 1f;
    }
}
