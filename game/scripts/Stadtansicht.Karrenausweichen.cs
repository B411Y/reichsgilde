using System.Diagnostics;
using Godot;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Figuren weichen Wagen aus (Teil der <c>partial class Stadtansicht</c>, Rechnung in Karrenausweichen.cs, Karrenvorlauf.cs und Karrenvorschau.cs): einmal je Bild die Streifen und die
/// vorausgerechnete Fahrt aller sichtbaren Wagen, je laufender Figur die Wagen in der Nähe und ihr Weg voraus. Liest nur; geändert wird allein der seitliche Versatz im Bild.
/// </summary>
public partial class Stadtansicht
{
    private readonly List<Karrenausweichen.Streifen> _wagenstreifen = new(), _wagenNah = new();
    private int _wagenstreifenAnzahl;
    private long _streifenTicks, _ausweichTicks; // Stoppuhr, nur mit --passantenprofil=1: die Streifen aller Wagen und das Ausweichen aller Figuren

    /// <summary>So weit (Meter) neben dem Bild weichen Figuren schon aus; weiter draußen sieht es niemand.</summary>
    private const float WagenRand = 40f;

    /// <summary>Was jeder sichtbare Wagen belegt: Umrisse und Bahn voraus. Die Figuren laufen vor den Wagen, darum gilt die Lage des vorigen Bildes und die Bahn einen Bildschritt weiter.</summary>
    private void WagenstreifenRechnen(float sekunden)
    {
        var uhr = ProfilMessen ? Stopwatch.GetTimestamp() : 0;
        _wagenstreifenAnzahl = 0;
        foreach (var (karren, a) in _karren) WagenstreifenDazu(karren, a, sekunden);
        foreach (var (verkauft, a) in _karrenAbschied) WagenstreifenDazu(verkauft, a, sekunden);
        if (ProfilMessen) _streifenTicks += Stopwatch.GetTimestamp() - uhr;
    }

    private void WagenstreifenDazu(Karren karren, KarrenAnsicht a, float sekunden)
    {
        var typ = karren.Typ;
        if (a.Deckkraft <= 0f || a.Lauf is not { Bereit: true } lauf || !a.Wurzel.Visible) return;
        if (_wagenstreifenAnzahl == _wagenstreifen.Count) _wagenstreifen.Add(new());
        var s = _wagenstreifen[_wagenstreifenAnzahl++];
        s.Leeren();
        // Außerhalb des Bildes (mit Rand) weicht niemand aus: kein Aufwand für die Bahn
        if (!ImBild(new Vector3((float)lauf.VorneX, 0, (float)lauf.VorneZ), WagenRand + 15f)) { _wagenstreifenAnzahl--; return; }
        var (kasten, zug) = Marktparkraum.Huellen(lauf, typ);
        s.Teile.Add(kasten);
        s.Teile.Add(zug);
        s.Tempo = a.Geschwindigkeit;
        if (a.Parken is null && a.Bahn is { } bahn)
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
        s.Vorlauf = WagenVorausrechnen(karren, a, lauf, sekunden);
    }

    /// <summary>
    /// Führt die Vorausrechnung eines Wagens nach (<see cref="Karrenvorlauf"/>): seine Straße und am Markt die Einfahrt auf seinen Platz (ist keiner zugeteilt, zählt der hinterste), beim
    /// Ausparken die Straße heim. Null: Er steht auf seinem Platz.
    /// </summary>
    private Karrenvorlauf? WagenVorausrechnen(Karren karren, KarrenAnsicht a, Gespannlauf lauf, float sekunden)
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
        else if (a.Geschwindigkeit < Karrenausweichen.Steht && vorlauf.Zahl == Karrenvorlauf.Lagen) return vorlauf; // er steht, da ändert sich nichts
        vorlauf.Nachfuehren(lauf, parken is null ? a.Meter : (float)parken.Meter, a.Geschwindigkeit, Math.Max(a.Tempo, 1f), (float)_simulation!.Takt.Tempo, sekunden,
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
        // Führt die Entscheidung auch an den Wagen vorbei, so wie sie wirklich fahren? Sonst ein besserer Plan
        return Karrenvorschau.Pruefen(p.KarrenPlan ??= new(), new(mitte, laenge, strecke, p.Nummer, (p.VersatzStart.X, p.VersatzStart.Z), p.Radius, jetzt, tempo, p.Bremse, p.Ausweichwinkel, !p.ImBildMerk),
            e, _wagenNah, _wegproben.AsSpan(0, anzahl), KollisionsFix ? _begehbar : null,
            _marktraum ??= (x, z, rx, rz, radius) => FlaechenRaum(radius, new(x, 0, z), new(rx, 0, rz)));
    }

    /// <summary>
    /// Wer in der Gasse steht, steht auf der Wegmitte: Vor einem Wagen tritt sie quer zur Fahrt an den freien Rand und danach zurück. Erscheint sie erst neben ihm, steht sie
    /// gleich dort, und passt sie nirgends hin, erst wenn er vorbei ist.
    /// </summary>
    private void GasseStehen(Passant p, float sekunden)
    {
        var ort = p.StandOrt;
        var nah = WagenSammeln(ort);
        if (!nah && p.StandQuer == 0f) { p.Knoten.Visible = true; return; }
        if (p.StandQuer == 0f)
        {
            // Quer zum nächsten Stück eines Wagens oder seiner Bahn
            var weit = float.MaxValue;
            foreach (var s in _wagenNah)
                foreach (var t in s.Teile)
                    if (new Vector2(t.X - ort.X, t.Z - ort.Z).Length() is var d && d < weit) (weit, p.StandRechts) = (d, new Vector3(-t.Uz, 0, t.Ux));
        }
        var rechts = p.StandRechts;
        for (var k = 0; k < 3; k++) _wegproben[k] = new(ort.X + rechts.Z * (k - 1), ort.Z - rechts.X * (k - 1), rechts.X, rechts.Z);
        float Rand(float seite) => _begehbar?.Anteil(ort.X, ort.Z, ort.X + rechts.X * seite, ort.Z + rechts.Z * seite) * seite ?? seite;
        var geht = 1.3f * (float)_simulation!.Takt.Tempo;
        var e = nah ? Karrenausweichen.Rechnen(_wegproben.AsSpan(0, 3), _wagenNah, p.Radius, 0f, p.StandQuer, Rand(-3f), Rand(3f), p.KarrenSeite)
            : new(0f, 0, false, false, 0f, 0f);
        p.KarrenSeite = e.Seite;
        var schritt = Karrenausweichen.NotAnteil * geht * sekunden;
        var neu = p.ImBildMerk ? Mathf.MoveToward(p.StandQuer, e.Ziel, schritt) : e.Ziel;
        var bewegt = sekunden > 0 && Mathf.Abs(neu - p.StandQuer) > 0.2f * schritt;
        if (p.Figur is { } figur && (bewegt || p.StandTritt))
        {
            if (bewegt) p.Knoten.Rotation = new Vector3(0, Mathf.LerpAngle(p.Knoten.Rotation.Y, Mathf.Atan2(rechts.X * (neu - p.StandQuer), rechts.Z * (neu - p.StandQuer)), Mathf.Min(1f, 8f * sekunden)), 0);
            if (bewegt) BewegungSetzen(figur, "Gehen", Karrenausweichen.NotAnteil * geht / (GehenTempo * figur.Beinfaktor)); else BewegungSetzen(figur, "Stehen");
            p.StandTritt = bewegt;
        }
        p.StandQuer = neu;
        var hier = ort + rechts * neu;
        p.Knoten.Position = AufFuss(hier);
        p.Knoten.Visible = p.ImBildMerk || !Karrenausweichen.ImWagen(_wagenNah, hier.X, hier.Z, p.Radius, 5);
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
