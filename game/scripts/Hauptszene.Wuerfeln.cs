using Godot;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// <b>Würfeln um die Startplätze</b> – ein Teil der <c>partial class Hauptszene</c> (Nutzer 23.12.2026). Nach dem Ladebildschirm würfelt jedes Haus
/// um die Reihenfolge (<see cref="WuerfelAnzeige"/>, ein Tisch über das ganze Bild), ein Fenster zeigt alle Ergebnisse, „Weiter“, dann setzt eines nach
/// dem anderen Wohnhaus und Betrieb. Der Kern führt den Ablauf (<c>w.Startreihenfolge</c>); hier wird nur gezeigt, der Spieler über die Bautafel zum
/// Setzen gebracht und den Rivalen das Tempo gegeben (<see cref="RivalSetzen"/>). Die Zeit ruht wie bei der Platzwahl (Hauptszene.Startwahl.cs).
///
/// Solange der Tisch zu sehen ist, wird die Stadt nicht gezeichnet (<see cref="StadtAnhalten"/>). Er steht schon unter dem Ladebildschirm; nach „Weiter“ fährt die Kamera auf
/// den Stadtplan unter dem Brett, das Bild wird schwarz, und erst darunter beginnt die Stadt zu zeichnen (<see cref="Stadtblende"/>): Sie blitzt nie auf und ruckelt nie. Nach
/// dem Laden mitten darin steht alles wieder: Das Fenster mit den Ergebnissen kommt noch einmal, solange noch niemand gesetzt hat.
/// </summary>
public partial class Hauptszene
{
    private WuerfelAnzeige _wuerfeln = null!;
    private PlatzwahlLeisteAnzeige _leiste = null!;
    private HausschildAnzeige _hausschilder = null!;
    private Setztakt _setztakt = null!;

    /// <summary>Hat der Spieler die Ergebnisse mit „Weiter“ gelesen (ohne Rivalen: nichts zu lesen)?</summary>
    private bool _wuerfelGesehen;
    /// <summary>Nach „Weiter“: die Fahrt auf den Stadtplan, das Schwarz und das Aufhellen über der Stadt (sonst null).</summary>
    private Stadtblende? _blende;
    private bool _stadtSteht;
    /// <summary>So viele Setzungen sind schon angesagt.</summary>
    private int _setzungenGesehen;
    /// <summary>Sekunden, die die letzte Setzung noch zu sehen bleibt, bevor die Bürger einziehen.</summary>
    private double _setzNachlauf;
    private string _setzMeldung = "";
    private bool _hilfeNachWuerfeln;
    private double _selbstWartet; // Klicktest --wurfauto=1: So lange stehen die Ergebnisse schon da
    /// <summary>Messzeile je Setzung: Rechenzeit des Befehls (−1: der Spieler hat gesetzt), längstes Bild seitdem und bis wann noch gemessen wird.</summary>
    private (string Was, double Befehl, double Bild, ulong Bis)? _setzMessung;
    private double _setzDauer, _bildzeit;
    private ulong _letztesBild;

    private Startreihenfolge? Reihenfolge => _simulation.Wirtschaft?.Startreihenfolge;

    /// <summary>Läuft das Würfeln oder Setzen (samt Nachlauf nach dem letzten Gebäude)?</summary>
    private bool ReihenfolgeOffen => _simulation.Wirtschaft is { StartreihenfolgeOffen: true } || _setzNachlauf > 0;

    /// <summary>Ist der Würfeltisch zu sehen (Würfeln, Stechen, Ergebnisse)?</summary>
    private bool WuerfeltafelOffen => Reihenfolge is { Phase: not Startphase.Fertig } s && (s.Phase == Startphase.Wuerfeln || !_wuerfelGesehen);

    /// <summary>Darf der Spieler gerade setzen (ohne Würfeln: immer, solange seine Wahl offen ist)?</summary>
    private bool SpielerDarfSetzen => Reihenfolge is not { Phase: not Startphase.Fertig } s
        || (_wuerfelGesehen && s.AmZug == _spieler && _spieler is not null && !s.IstVerfallen(_spieler));

    private void WuerfelnBauen()
    {
        var ebene = GetNode<CanvasLayer>("Oberflaeche");
        _hausschilder = new HausschildAnzeige();
        ebene.AddChild(_hausschilder);
        ebene.MoveChild(_hausschilder, 0); // unter allen Tafeln
        _leiste = new PlatzwahlLeisteAnzeige();
        ebene.AddChild(_leiste);
        _wuerfeln = new WuerfelAnzeige();
        ebene.AddChild(_wuerfeln);
        ebene.MoveChild(_wuerfeln, _lade.GetIndex() + 1); // deckt Stadt, Zeitleiste und Lade ab; Fenster, Lexikon, Hilfe und Spielmenü liegen darüber
        _wuerfeln.Gemeldet += Protokollieren;
        _wuerfeln.Weiter += () =>
        {
            if (_blende is not null) return;
            _blende = new Stadtblende();
            var blick = _stadt.WerkstattKamera.Punkt;
            _wuerfeln.ZumPlan(blick.X, blick.Z);
        };
        _setztakt = new Setztakt(FensterStil.Mass("pause_ms", "WuerfelMasse") / 1000.0);
    }

    /// <summary>
    /// Hinter dem Ladebildschirm: Der Tisch steht schon darunter (mindestens drei Bilder, damit danach nie die Stadt zu sehen ist), und solange noch gewürfelt wird, werden
    /// die ersten Würfe vorgerechnet, damit der Becher gleich bereit ist (höchstens 10 s). Auch der Stadtplan soll dann schon auf dem Tisch liegen. Danach ruht die Stadt.
    /// </summary>
    private async Task WuerfeVorbereiten(Ladebildschirm lade)
    {
        if (!WuerfeltafelOffen) return;
        var wuerfelt = Reihenfolge is { Phase: Startphase.Wuerfeln }; // sonst liegen nur noch die Ergebnisse auf dem Tisch
        if (wuerfelt)
        {
            // Nur für den Klicktest: --wurfbahn=schraeg|stapel zeigt den ungültigen Wurf
            _wuerfeln.NurLage = _startOptionen?.GetValueOrDefault("wurfbahn") switch { "gueltig" => Wurflage.Gueltig, "schraeg" => Wurflage.Schraeg, "stapel" => Wurflage.Gestapelt, _ => null };
            _wuerfeln.Vorbereiten();
            lade.Fortschritt(0.99f, "Die Würfel werden gerichtet …");
        }
        var anfang = Time.GetTicksMsec();
        for (var bild = 0; bild < 3 || (!(wuerfelt ? _wuerfeln.Bereit : _wuerfeln.PlanFertig) && Time.GetTicksMsec() - anfang < 10000); bild++)
        {
            await Ladebildschirm.Bild(GetTree());
            if (Verlassen) return;
            _stadt.SetProcess(true); // zeichnen soll sie nicht, aber fertig rechnen (Füllung der Restflächen): Sonst holte sie es nach, wenn sie nach dem Schwarzen zu sehen ist
        }
    }

    /// <summary>Sobald die Stadt steht: Im Hintergrund wird ihr Plan für den Würfeltisch gezeichnet, während der Ladebildschirm noch die ersten Bilder abwartet.</summary>
    private void StadtplanVorzeichnen()
    {
        if (WuerfeltafelOffen && _simulation.Wirtschaft?.Karte is { } karte) _wuerfeln.PlanZeichnen(karte);
    }

    /// <summary>
    /// Während am Tisch gewürfelt wird, rechnet eine Kopie der Partie im Hintergrund das Setzen und den Beginn der KI einmal durch (<see cref="Startprobe"/>): .NET
    /// übersetzt diesen Code erst beim ersten Mal, sonst hielte das letzte Gebäude, mit dem die KI beginnt, das Bild an. <c>--vorwaermen=0</c> lässt es zum
    /// Vergleich weg. <paramref name="abbild"/>: der Spielstand der Partie, wie er jetzt ist.
    /// </summary>
    private void KiVorwaermen(string? abbild)
    {
        if (abbild is null || Reihenfolge is not { Phase: not Startphase.Fertig } || OS.GetCmdlineUserArgs().Contains("--vorwaermen=0")) return;
        new System.Threading.Thread(() =>
        {
            var uhr = System.Diagnostics.Stopwatch.StartNew();
            try { GD.Print($"[platzwahl] KI im Hintergrund vorgewärmt{(Startprobe.Durchspielen(abbild) ? "" : ", nicht bis zum Ende")}: {uhr.ElapsedMilliseconds} ms"); }
            catch (Exception fehler) { GD.PushWarning($"KI vorwärmen: {fehler.Message}"); } // die echte Partie betrifft das nicht
        }) { IsBackground = true, Priority = System.Threading.ThreadPriority.BelowNormal, Name = "KI vorwärmen" }.Start();
    }

    /// <summary>Beim Verbinden einer Partie (neu oder geladen).</summary>
    private void WuerfelnVerbinden(Core.Simulation simulation, Konto spieler)
    {
        _wuerfeln.Verbinden(simulation, spieler);
        _leiste.Zuruecksetzen();
        _hausschilder.Zuruecksetzen();
        _setzungenGesehen = simulation.Wirtschaft?.Startreihenfolge?.Setzungen.Count ?? 0;
        // Mitten im Setzen geladen: nicht noch einmal die Tafel. Ohne Rivalen gibt es keine Reihenfolge zu zeigen
        _wuerfelGesehen = _setzungenGesehen > 0 || simulation.Wirtschaft?.Startreihenfolge?.Haeuser.Count < 2;
        _setzNachlauf = 0;
        _setzMeldung = "";
        _setzMessung = null;
        _blende = null;
    }

    /// <summary>Solange der Tisch das Bild füllt, wird die Stadt darunter weder gezeichnet noch bedient (Kamera, Tasten, Mausrad).</summary>
    private void StadtAnhalten(bool an)
    {
        if (_stadtSteht == an) return;
        _stadtSteht = an;
        _stadt.Welt3DSperren(an);
        _stadt.Ruhen(an);
    }

    /// <summary>
    /// Nach „Weiter“, jedes Bild: Fahrt auf den Stadtplan, Schwarz, dann die Stadt. Der Tisch wird im Schwarzen abgebaut, die Stadt beginnt im Schwarzen zu zeichnen. Was ihre
    /// ersten Bilder kosten und wie lange es schwarz war, steht im Log („[platzwahl] Stadt nach dem Tisch“). Sie läuft auch hinter dem Spielmenü zu Ende, ob das Spiel dabei
    /// pausiert oder gespeichert wird (<paramref name="verdeckt"/>: ein Menü ist offen).
    /// </summary>
    private void TischVerlassen(double delta, bool verdeckt)
    {
        var b = _blende!;
        var vorher = b.Lage;
        b.Schritt(delta, _bildzeit);
        _wuerfeln.Schwaerzen(b.Schwaerze, stadt: b.Lage is Stadtblende.Stufe.Hell or Stadtblende.Stufe.Fertig, zeiger: verdeckt || Fensterrahmen.IrgendeinesOffen);
        if (b.Lage == Stadtblende.Stufe.Schwarz && b.StadtZeichnet && _stadtSteht)
        {
            _wuerfeln.TischAbbauen();
            StadtAnhalten(false);
        }
        if (b.Lage == Stadtblende.Stufe.Hell && vorher == Stadtblende.Stufe.Schwarz)
        {
            var (bilder, laengstes, schwarz) = b.Messung;
            GD.Print($"[platzwahl] Stadt nach dem Tisch: {schwarz:0} ms ganz schwarz, darin {bilder} Bilder der Stadt, längstes {laengstes:0} ms");
            _setzMessung = ("Schwarzblende weg", -1, 0, _letztesBild + 1_000_000);
        }
        if (b.Lage != Stadtblende.Stufe.Fertig) return;
        StadtAnhalten(false); // längst geschehen; zur Sicherheit, denn später gäbe sie bis zum Einzug niemand mehr frei
        (_wuerfelGesehen, _blende) = (true, null);
        _wuerfeln.Schliessen();
        if (!_hilfeNachWuerfeln) return;
        _hilfeNachWuerfeln = false;
        HilfeOeffnen();
    }

    /// <summary>Jedes Bild, vor der Platzwahl: Tisch, Leiste, Schilder und das Setzen der Rivalen.</summary>
    private void WuerfelnPflegen(double delta)
    {
        SetzungMessen();
        if (_setzNachlauf > 0) _setzNachlauf = Math.Max(0, _setzNachlauf - delta);
        if (Reihenfolge is { } reihe && _spieler is not null) SetzungenAnsagen(reihe); // vor der Prüfung: Auch das letzte Gebäude bleibt kurz zu sehen
        if (Reihenfolge is not { } s || _spieler is null || !ReihenfolgeOffen)
        {
            if (_wuerfeln.Visible) _wuerfeln.Schliessen();
            StadtAnhalten(false);
            if (_leiste.Visible) _leiste.Hide();
            if (_hausschilder.Visible) _hausschilder.Zuruecksetzen();
            return;
        }

        var verdeckt = _spielmenue.Visible || _einstellungen.Tafel.Visible || _hilfe.Visible || _simulation.IstBeendet;
        var tisch = WuerfeltafelOffen;
        if (tisch)
        {
            if (_blende is null) StadtAnhalten(true);
            _wuerfeln.Selbst = _startOptionen?.GetValueOrDefault("wurfauto") == "1";
            _wuerfeln.Gesperrt = verdeckt; // der Tisch bleibt hinter dem Menü stehen, der Becher ruht
            if (!_wuerfeln.Visible) _wuerfeln.Show();
            if (_blende is not null) TischVerlassen(delta, verdeckt);
            else
            {
                _wuerfeln.Aktualisieren(delta);
                if (_wuerfeln.Selbst && !verdeckt && s.Phase == Startphase.Setzen && !_wuerfeln.Liegen && (_selbstWartet += delta) > 2) _wuerfeln.WeiterGehen();
            }
        }

        _hausschilder.Aktualisieren(s, _stadt.InnenKennung is not null);

        var leisteZeigen = !tisch && !verdeckt;
        if (_leiste.Visible != leisteZeigen) _leiste.Visible = leisteZeigen;
        if (leisteZeigen)
        {
            var dran = s.AmZug;
            var meldung = dran == _spieler && !s.WirdGesetzt
                ? _simulation.Wirtschaft!.Bauen.StartwahlVon(_spieler) is { WohnhausOffen: true } ? "Setzt euer Wohnhaus." : "Setzt euren Betrieb."
                : _setzMeldung;
            _leiste.Aktualisieren(s, _spieler, meldung, _bau.Visible ? _bau.GetGlobalRect().Position.X : float.MaxValue);
        }

        // Rivalen setzen nacheinander mit kurzer Pause, erst nach „Weiter“ und nicht hinter dem Spielmenü
        if (_setztakt.Faellig(delta, !tisch && !verdeckt && s.WirdGesetzt))
        {
            var uhr = System.Diagnostics.Stopwatch.StartNew();
            UiHilfe.Befehlen(_simulation, _spieler, new RivalSetzen(), this, e =>
            {
                if (!e.Erfolg) Protokollieren(UiHilfe.MeldungText(e));
            });
            _setzDauer = uhr.Elapsed.TotalMilliseconds;
        }
    }

    /// <summary>
    /// Schreibt je Setzung eine Zeile „[platzwahl]“ ins Log: Rechenzeit des Befehls (samt dem Aufbau in der Stadt, den er auslöst) und das längste Bild, bis das nächste
    /// Haus setzt oder eine Sekunde vorbei ist. Steht am Anfang des Bildes, also vor <see cref="SetzungenAnsagen"/>: Eine neue Setzung wirkte im vorigen Bild.
    /// </summary>
    private void SetzungMessen()
    {
        var jetzt = Time.GetTicksUsec();
        _bildzeit = (jetzt - _letztesBild) / 1000.0;
        _letztesBild = jetzt;
        if (_setzMessung is not { } m) return;
        var naechste = Reihenfolge?.Setzungen.Count > _setzungenGesehen;
        if (!naechste) m.Bild = Math.Max(m.Bild, _bildzeit);
        _setzMessung = m;
        if (!naechste && jetzt < m.Bis) return;
        GD.Print($"[platzwahl] {m.Was}: Befehl {(m.Befehl < 0 ? "–" : $"{m.Befehl:0} ms")}, längstes Bild {m.Bild:0} ms");
        _setzMessung = null;
    }

    /// <summary>Neue Gebäude: kurze Zeile in der Leiste; steht es außerhalb des Bildes, schwenkt die Kamera hin.</summary>
    private void SetzungenAnsagen(Startreihenfolge s)
    {
        for (; _setzungenGesehen < s.Setzungen.Count; _setzungenGesehen++)
        {
            var setzung = s.Setzungen[_setzungenGesehen];
            var wer = setzung.Haus == _spieler ? "Ihr habt" : setzung.Haus.Inhaber + " hat";
            _setzMeldung = $"{wer} {(setzung.IstWerkstatt ? "den Betrieb" : "das Wohnhaus")} gesetzt.";
            _setzNachlauf = FensterStil.Mass("nachlauf_ms", "WuerfelMasse") / 1000.0;
            _setzMessung = ($"{setzung.Haus.Inhaber}, {(setzung.IstWerkstatt ? "Betrieb" : "Wohnhaus")}{(s.Phase == Startphase.Fertig ? " (letztes, die KI beginnt)" : "")}",
                setzung.Haus == _spieler ? -1 : _setzDauer, _bildzeit, _letztesBild + 1_000_000);
            // Nach dem Ort und nicht nach der Kennung: Fremde Wohnhäuser kennt Stadtansicht.Hinfahren nicht
            if (setzung.Haus != _spieler && HausschildAnzeige.Ort(setzung) is var ort && !ImBild(ort)) _stadt.HinfahrenZu(ort.X, ort.Z);
        }
    }

    /// <summary>Liegt der Ort gut sichtbar im Bild (nicht am Rand)?</summary>
    private bool ImBild(Vector3 ort)
    {
        if (GetViewport().GetCamera3D() is not { } kamera || kamera.IsPositionBehind(ort)) return false;
        var groesse = GetViewport().GetVisibleRect().Size;
        return new Rect2(groesse * 0.15f, groesse * 0.6f).HasPoint(kamera.UnprojectPosition(ort));
    }
}
