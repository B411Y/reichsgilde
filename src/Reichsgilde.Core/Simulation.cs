using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

namespace Reichsgilde.Core;

/// <summary>
/// Das Herz des Spiels: die gesamte Spielwelt und ihr Ablauf.
///
/// Heute: Zeit, Spielende und – wenn Wirtschaftsdaten übergeben werden – Markt und Betriebe.
/// Nach und nach kommen hier Bürger, Dynastien, Rat und Gericht dazu.
///
/// Godot (die Darstellung) ruft nur <see cref="Aktualisieren"/> auf und liest danach
/// den Zustand aus. Im Mehrspieler rechnet jeder Rechner diese Klasse selbst; übers Netz gehen nur die Befehle (Gleichschritt).
/// </summary>
public sealed class Simulation
{
    /// <summary>
    /// Platzhalter, solange es noch keine Dynastien gibt (kommt in Phase 2/5).
    /// Zwei „lebende" Dynastien verhindern, dass „Letzte Dynastie gewinnt" sofort auslöst.
    /// </summary>
    private const int PlatzhalterLebendeDynastien = 2;

    public Partieeinstellungen Einstellungen { get; }
    public Spielzeit Zeit { get; }
    public Taktgeber Takt { get; } = new();

    /// <summary>
    /// Der Weg der Befehle von Spielern (Mehrspieler M2): Warteschlange mit Ziel-Tick, Ergebnis als Rückruf, Aufzeichnung als Protokoll.
    /// Im Einzelspiel wirkt ein Befehl sofort (Verzögerung 0) – wie <see cref="Stadtwirtschaft.Ausfuehren"/>.
    /// </summary>
    public Mehrspieler.Befehlsbote Bote { get; }

    /// <summary>Markt, Betriebe und Konten. Null, wenn die Simulation ohne Wirtschaftsdaten läuft.</summary>
    public Stadtwirtschaft? Wirtschaft { get; }

    /// <summary>Ist die Partie vorbei (Siegbedingung oder <see cref="Beenden"/>)? Dann läuft keine Zeit mehr.</summary>
    public bool IstBeendet { get; private set; }

    /// <summary>Warum die Partie endete (null, solange sie läuft).</summary>
    public string? Endgrund { get; private set; }

    /// <summary>Wird ausgelöst, wenn eine neue Tagesphase beginnt (z. B. Vesper).</summary>
    public event Action<Tagesphase>? PhaseBegonnen;

    /// <summary>
    /// Wird am Ende jeder Runde ausgelöst – das ist die Jahresabrechnung.
    /// Übergeben wird das Jahr, das gerade zu Ende gegangen ist.
    /// Später: Steuern, Zinsen, Geburten, Alterung, Erbschaften ...
    /// </summary>
    public event Action<int>? JahrBeendet;

    /// <summary>Wird genau einmal ausgelöst, wenn die Siegbedingung erfüllt ist.</summary>
    public event Action? PartieBeendet;

    /// <summary>
    /// Die Ratssitzung, die gerade abgehalten wird (null = keine). Seit der Stimmrunde (Ratssitzung PR 8) hält der Kern die Sitzung am
    /// Jahresende immer in einem Zug ab – von außen ist sie darum zwischen zwei Ticks nie zu sehen, nur während der Jahresabrechnung
    /// (z. B. in Meldungen). Die Abfragen darauf bleiben als Schutz.
    /// </summary>
    public Politik.Ratssitzung? Ratssitzung => Wirtschaft?.Rat.LaufendeSitzung;

    /// <param name="einstellungen">Partie-Einstellungen; ohne Angabe die Standardwerte.</param>
    /// <param name="zeit">Startzeitpunkt; ohne Angabe Frühling 1400, 04:00.</param>
    /// <param name="wirtschaftsdaten">Daten aus game/daten/wirtschaft.json; ohne Angabe läuft nur die Zeit.</param>
    public Simulation(Partieeinstellungen? einstellungen = null, Spielzeit? zeit = null, Wirtschaftsdaten? wirtschaftsdaten = null)
    {
        Einstellungen = einstellungen ?? Partieeinstellungen.Standard;

        var fehler = Einstellungen.Pruefen();
        if (fehler.Count > 0)
            throw new ArgumentException("Ungültige Partie-Einstellungen: " + string.Join(" ", fehler), nameof(einstellungen));

        Zeit = zeit ?? new Spielzeit();
        Bote = new Mehrspieler.Befehlsbote(this);
        Takt.RundenDauerSekunden = Einstellungen.RundenDauerMinuten * 60;
        Zuhoerer = new Mehrspieler.Zuhoererfehler();

        if (wirtschaftsdaten is not null)
            Wirtschaft = new Stadtwirtschaft(wirtschaftsdaten, Einstellungen.StartStatut, Einstellungen.Zufallsstartwert)
            {
                AktionspunkteJeRunde = Einstellungen.AktionspunkteProRunde,
                HaerteDerZeit = Einstellungen.HaerteDerZeit,
                KarrenAutomatisch = !Einstellungen.KarrenSelbstFahren,
                Uhr = Zeit, // dieselbe Uhr – die Wirtschaft sieht immer die aktuelle Zeit (Marktzeiten)
            };
        if (Wirtschaft is null) return;
        Zuhoerer = Wirtschaft.Zuhoerer; // eine Ablage für beide
        Wirtschaft.Ausgeschieden = HausAusgeschieden;
    }

    /// <summary>Echtzeit verarbeiten: so viele Ticks ausführen, wie der Taktgeber erlaubt.</summary>
    /// <returns>Anzahl der ausgeführten Ticks.</returns>
    public int Aktualisieren(double echtzeitSekunden)
    {
        if (IstBeendet || Ratssitzung is not null) return 0;
        if (Wirtschaft is { StartreihenfolgeOffen: true })
        {
            Tick(); // keine Zeit, nur wartende Befehle
            return 0;
        }

        var ticks = Takt.Voranschreiten(echtzeitSekunden);
        // Hält ein Ereignis dieses Bildes die Zeit an (Pause, Haltegrund am Jahresende), rechnet es keinen weiteren Tick mehr.
        // Wirft die Oberfläche, laufen die übrigen Minuten trotzdem; ihre Fehler kommen danach zusammen.
        List<Exception>? fehler = null;
        for (var i = 0; i < ticks && !IstBeendet && Ratssitzung is null && !Takt.IstPausiert; i++)
            try { Tick(); }
            catch (Mehrspieler.ZuhoererAusnahme einer) { (fehler ??= new()).AddRange(einer.Fehler); }
        if (fehler is not null) throw new Mehrspieler.ZuhoererAusnahme(fehler);
        return ticks;
    }

    /// <summary>Fehler der Zuhörer unserer Ereignisse (Oberfläche): aufgefangen, bis zu Ende gerechnet ist. Mit Wirtschaft ist es deren Ablage.</summary>
    internal Mehrspieler.Zuhoererfehler Zuhoerer { get; }

    /// <summary>
    /// Genau eine Spielminute simulieren. Solange die Häuser um ihre Startplätze würfeln oder setzen, vergeht keine Zeit, es wirken nur wartende Befehle
    /// (<see cref="Mehrspieler.Befehlsbote.TickOhneZeit"/>). Wirft ein Zuhörer (eine Meldung, <see cref="JahrBeendet"/>, ein Rückruf des Boten …), rechnet die Minute
    /// trotzdem zu Ende – sonst liefe dieser Rechner im Mehrspieler auseinander –, und die Fehler kommen danach als
    /// <see cref="Mehrspieler.ZuhoererAusnahme"/> an den Aufrufer. Ausnahme: Wirft der Rückruf eines Befehls am Anfang des Ticks, kommt der Fehler, bevor
    /// die Minute beginnt; der nächste Aufruf rechnet sie. Jede andere Ausnahme ist ein Fehler im Kern: Die Minute ist dann nur halb gerechnet.
    /// </summary>
    public void Tick()
    {
        if (IstBeendet || Ratssitzung is not null) return;
        if (Wirtschaft is { StartreihenfolgeOffen: true })
        {
            Bote.TickOhneZeit();
            return;
        }

        var altesJahr = Zeit.Jahr;
        var altePhase = Zeit.Tagesphase;

        // Zuerst wirken die Befehle für diese Minute (in fester Reihenfolge), dann wird gearbeitet, dann rückt die Uhr weiter.
        // Bis zum Ende des Ticks (samt seinen Ereignissen) wirkt kein neuer Befehl sofort – er wartet auf den nächsten Tick.
        try
        {
            Bote.TickBeginnt(Zeit.VergangeneMinuten);
            Wirtschaft?.Tick(Zeit);
            // Später hier: Bürger-KI, Karren, Ereignisse ...

            Zeit.Weiter();

            if (Zeit.Jahr != altesJahr)
                Jahresabrechnung(altesJahr);

            // Die Uhr steht auf der neuen Minute: Marktfaktoren (Jahreszeit, Festmarkt, Einwohner) gleich setzen, wie das Laden es tut –
            // sonst rechneten Befehle vor dem nächsten Tick noch mit denen der alten Minute.
            Wirtschaft?.EinwohnerZaehlen();

            if (!IstBeendet && Zeit.Tagesphase != altePhase)
                Zuhoerer.Rufen(PhaseBegonnen, Zeit.Tagesphase);
        }
        finally
        {
            Bote.TickEndet();
        }
        Zuhoerer.Werfen();
    }

    /// <summary>Jahresende: Abrechnung samt Ratssitzung (in einem Zug), dann <see cref="JahrBeendet"/> und die Prüfung des Spielendes.</summary>
    private void Jahresabrechnung(int beendetesJahr)
    {
        Wirtschaft?.Jahresabrechnung(Zeit.Jahr, Zeit);
        JahrAbschliessen(beendetesJahr);
    }

    private void JahrAbschliessen(int beendetesJahr)
    {
        // Das Ende steht vor dem Ereignis fest: Die Oberfläche speichert darin selbsttätig, und dieser Stand muss es schon kennen (EndeSteht).
        var vermoegen = (long)Math.Floor(Wirtschaft?.HoechstesVermoegen ?? 0);
        var stand = new Spielstand(Zeit.Jahr, LebendeDynastien, vermoegen);
        EndeSteht = !IstBeendet && Spielende.IstErreicht(Einstellungen, stand) ? Einstellungen.SiegbedingungText : null;
        Zuhoerer.Rufen(JahrBeendet, beendetesJahr);
        if (EndeSteht is { } grund)
        {
            EndeSteht = null;
            Abschliessen(grund); // die Siegbedingung: das rechnet jede Partie selbst nach, keine Lücke im Protokoll
        }
    }

    /// <summary>
    /// Nur während <see cref="JahrBeendet"/>: der Grund, aus dem die Partie gleich danach endet (sonst null). Wer in dem Ereignis speichert, bekommt
    /// ihn in den Spielstand – sonst spielte die geladene Partie ein Jahr über die Siegbedingung hinaus.
    /// </summary>
    internal string? EndeSteht { get; private set; }

    /// <summary>
    /// Häuser, die noch im Spiel sind (weder bankrott noch erloschen). Solange es weniger als zwei Konten gibt (Tests, Sandbox),
    /// zählt der Platzhalter – sonst wäre „Letzte Dynastie gewinnt" sofort erfüllt.
    /// </summary>
    private int LebendeDynastien => Wirtschaft is { Konten.Count: >= 2 } w
        ? w.Konten.Count(k => k.IstAktiv)
        : PlatzhalterLebendeDynastien;

    /// <summary>
    /// Die Menschen dieser Partie mit ihren Häusern, in der Reihenfolge ihrer Konten (<see cref="Partieaufbau"/>); im Einzelspiel einer, leer in einer
    /// von Hand gebauten Stadt. Nur Angaben, keine Regel: Wer ausscheidet, bleibt in der Liste.
    /// </summary>
    public IReadOnlyList<Mitspieler> Menschen { get; internal set; } = Array.Empty<Mitspieler>();

    /// <summary>
    /// Endet die Partie, sobald kein Haus eines Menschen mehr im Spiel ist (bankrott oder erloschen)? Scheidet eines von mehreren aus, spielen die
    /// übrigen weiter. Im Spiel an (die Oberfläche schaltet es beim Verbinden ein), im Kern standardmäßig aus: Tests und Messungen rechnen auch ohne
    /// das Haus des Spielers weiter. Eine Regel der Partie: Sie steht im Spielstand, damit auch eine geladene oder abgespielte Partie von selbst
    /// endet. Umschalten ist kein Befehl: Während einer Aufzeichnung macht es das Befehlsprotokoll unvollständig.
    /// </summary>
    public bool EndetOhneMenschen
    {
        get => _endetOhneMenschen;
        set
        {
            if (_endetOhneMenschen == value) return;
            _endetOhneMenschen = value;
            Bote.LueckeMelden("Die Regel für das Ende ohne Menschen wurde umgeschaltet – das ist kein Befehl.");
        }
    }
    private bool _endetOhneMenschen;

    /// <summary>Ein Haus ist gerade bankrott gegangen oder erloschen (aus <see cref="Stadtwirtschaft"/>, mitten in der Rechnung, auf jedem Rechner gleich).</summary>
    private void HausAusgeschieden(Konto konto)
    {
        var w = Wirtschaft!;
        if (!EndetOhneMenschen || !w.IstMenschenhaus(konto) || w.Konten.Any(k => k.IstAktiv && w.IstMenschenhaus(k))) return;
        Abschliessen(konto.IstErloschen // das rechnet jede Partie selbst nach, keine Lücke im Protokoll
            ? $"Das Haus {w.Familien.Von(konto)?.Nachname ?? konto.Inhaber} ist ohne Erben erloschen."
            : $"{konto.Inhaber} konnte die Schulden nicht begleichen.");
    }

    // ── Entwicklerfenster ───────────────────────────────────────────────────

    /// <summary>
    /// Dürfen Entwicklerbefehle wirken und darf vorgespult werden? Standard: nein. Im Einzelspiel setzt die Oberfläche es nach dem Haken
    /// „Entwickler-Optionen“, im Mehrspieler bleibt es aus. Steht im Spielstand (<see cref="Entwickler.Entwicklerhilfe.Erlaubt"/>);
    /// ohne Wirtschaft immer aus. Umschalten ist kein Befehl: Während einer Aufzeichnung macht es das Befehlsprotokoll unvollständig.
    /// </summary>
    public bool EntwicklerErlaubt
    {
        get => Wirtschaft?.Entwicklerhilfe.Erlaubt ?? false;
        set
        {
            if (Wirtschaft is not { } w || w.Entwicklerhilfe.Erlaubt == value) return;
            w.Entwicklerhilfe.Erlaubt = value;
            Bote.LueckeMelden($"Entwicklerbefehle {(value ? "erlaubt" : "gesperrt")} – das Umschalten ist kein Befehl.");
        }
    }

    /// <summary>Hat in dieser Partie je ein Entwicklerbefehl gewirkt? Für Laden-Liste und Jahresbericht; bleibt für immer.</summary>
    public bool MitEntwicklerhilfe => Wirtschaft?.Entwicklerhilfe.Benutzt ?? false;

    /// <summary>Höchstens so viele Spielminuten auf einmal vorspulen (20 Spieljahre).</summary>
    public const long VorspulenHoechstens = 20L * Spielzeit.MinutenProTag;

    /// <summary>
    /// Vorspulen: <paramref name="minuten"/> Ticks sofort rechnen, wie sonst über viele Bilder – mit allen Ereignissen. Ein Befehl ist das
    /// nicht: Spulen ändert keine Regel, es rechnet nur schneller; ein <see cref="Mehrspieler.Befehlsprotokoll"/> kennt den Endtick und spielt
    /// es von selbst gleich ab. Im Mehrspieler wäre es Sache des Zugtakts des Gastgebers. Hält an, wenn die Partie
    /// endet. Setzt <see cref="MitEntwicklerhilfe"/> nicht, braucht aber <see cref="EntwicklerErlaubt"/>.
    /// </summary>
    public Befehlsergebnis Vorspulen(long minuten)
    {
        if (!EntwicklerErlaubt) return Befehlsergebnis.Abgelehnt("Vorspulen geht nur mit den Entwickler-Optionen.");
        if (minuten < 1 || minuten > VorspulenHoechstens)
            return Befehlsergebnis.Abgelehnt($"Vorspulen geht um 1 bis {VorspulenHoechstens} Spielminuten.");
        if (IstBeendet) return Befehlsergebnis.Abgelehnt("Die Partie ist vorbei.");
        if (Wirtschaft is { StartreihenfolgeOffen: true }) return Befehlsergebnis.Abgelehnt("Vorspulen geht erst, wenn alle Häuser stehen.");
        var gerechnet = 0L;
        while (gerechnet < minuten && !IstBeendet && Ratssitzung is null)
        {
            Tick();
            gerechnet++;
        }
        var wo = $"jetzt {Zeit.DatumText}, {Zeit.UhrzeitText}";
        var gespult = gerechnet < minuten ? $"{gerechnet} von {minuten} Minuten vorgespult" : $"{gerechnet} Minuten vorgespult";
        var halt = IstBeendet ? " – die Partie ist vorbei" : "";
        return Befehlsergebnis.Ok($"{gespult}{halt}, {wo}.");
    }

    /// <summary>Bis zu dieser Uhrzeit vorspulen (04:00 bis 22:59); ist sie heute vorbei, bis zu ihr im nächsten Jahr.</summary>
    public Befehlsergebnis VorspulenBisUhrzeit(int stunde, int minute = 0)
    {
        var ziel = stunde * 60 + minute;
        if (minute is < 0 or > 59 || ziel < Spielzeit.TagesbeginnMinute || ziel >= Spielzeit.TagesendeMinute)
            return Befehlsergebnis.Abgelehnt($"Der Spieltag geht von {Spielzeit.TagesbeginnMinute / 60:00}:00 bis {Spielzeit.TagesendeMinute / 60 - 1}:59.");
        var abstand = ((ziel - Zeit.UhrzeitInMinuten) % Spielzeit.MinutenProTag + Spielzeit.MinutenProTag) % Spielzeit.MinutenProTag;
        return abstand == 0 ? Befehlsergebnis.Abgelehnt($"Es ist schon {Zeit.UhrzeitText}.") : Vorspulen(abstand);
    }

    /// <summary>Bis zur letzten Minute des Jahres vorspulen (22:59) – der nächste Tick bringt die Jahresabrechnung.</summary>
    public Befehlsergebnis VorspulenBisJahresende()
    {
        var abstand = Spielzeit.MinutenProTag - 1 - Zeit.MinuteImTag;
        return abstand == 0 ? Befehlsergebnis.Abgelehnt("Es ist schon die letzte Minute des Jahres.") : Vorspulen(abstand);
    }

    /// <summary>
    /// Über den Jahreswechsel vorspulen: Jahresabrechnung, Gerichtstag und Ratssitzung mit Wahlen (danach in
    /// <see cref="Politik.Stadtrat.LetzteRatssitzung"/>). Ratssitzung und Wahl gibt es nur am Jahresende – „jetzt“ heißt darum: bis dorthin spulen.
    /// </summary>
    public Befehlsergebnis VorspulenBisRatssitzung() => Vorspulen(Spielzeit.MinutenProTag - Zeit.MinuteImTag);

    /// <summary>Für das Laden eines Spielstands: Ende der Partie übernehmen, ohne das Ereignis auszulösen.</summary>
    internal void EndeWiederherstellen(bool istBeendet, string? endgrund)
    {
        IstBeendet = istBeendet;
        Endgrund = endgrund;
    }

    /// <summary>
    /// Beendet die Partie sofort. Das Ende durch Bankrott oder Aussterben rechnet der Kern selbst (<see cref="EndetOhneMenschen"/>). Löst <see cref="PartieBeendet"/> einmal aus. Wartende Befehle wirken
    /// nicht mehr (ihre Rückrufe bekommen eine Ablehnung). Weil das von außen kommt und kein Befehl ist, gilt ein laufendes Befehlsprotokoll
    /// danach als unvollständig.
    /// </summary>
    public void Beenden(string grund)
    {
        if (IstBeendet) return;
        Bote.LueckeMelden($"Partie von außen beendet: {grund}");
        Abschliessen(grund);
    }

    private void Abschliessen(string grund)
    {
        if (IstBeendet) return;
        IstBeendet = true;
        Endgrund = grund;
        Zuhoerer.Rufen(PartieBeendet);
        Bote.Verwerfen("Die Partie ist vorbei – der Befehl wirkte nicht mehr.");
    }
}
