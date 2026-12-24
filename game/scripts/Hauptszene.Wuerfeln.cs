using Godot;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// <b>Würfeln um die Startplätze</b> – ein Teil der <c>partial class Hauptszene</c> (Nutzer 23.12.2026). Nach dem Ladebildschirm würfelt jedes Haus
/// um die Reihenfolge (<see cref="WuerfelAnzeige"/>), eine Tafel zeigt alle Ergebnisse, „Weiter“, dann setzt eines nach dem anderen Wohnhaus und
/// Betrieb. Der Kern führt den Ablauf (<c>w.Startreihenfolge</c>); hier wird nur gezeigt, der Spieler über die Bautafel zum Setzen gebracht und
/// den Rivalen das Tempo gegeben (<see cref="RivalSetzen"/>). Die Zeit ruht wie bei der Platzwahl (Hauptszene.Startwahl.cs).
///
/// Nach dem Laden mitten darin steht alles wieder: Die Ergebnistafel kommt noch einmal, solange noch niemand gesetzt hat.
/// </summary>
public partial class Hauptszene
{
    private WuerfelAnzeige _wuerfeln = null!;
    private PlatzwahlLeisteAnzeige _leiste = null!;
    private HausschildAnzeige _hausschilder = null!;
    private Setztakt _setztakt = null!;

    /// <summary>Hat der Spieler die Ergebnistafel mit „Weiter“ gelesen (ohne Rivalen: nichts zu lesen)?</summary>
    private bool _wuerfelGesehen;
    /// <summary>So viele Setzungen sind schon angesagt.</summary>
    private int _setzungenGesehen;
    /// <summary>Sekunden, die die letzte Setzung noch zu sehen bleibt, bevor die Bürger einziehen.</summary>
    private double _setzNachlauf;
    private string _setzMeldung = "";
    private bool _hilfeNachWuerfeln;
    /// <summary>Messzeile je Setzung: Rechenzeit des Befehls (−1: der Spieler hat gesetzt), längstes Bild seitdem und bis wann noch gemessen wird.</summary>
    private (string Was, double Befehl, double Bild, ulong Bis)? _setzMessung;
    private double _setzDauer, _bildzeit;
    private ulong _letztesBild;

    private Startreihenfolge? Reihenfolge => _simulation.Wirtschaft?.Startreihenfolge;

    /// <summary>Läuft das Würfeln oder Setzen (samt Nachlauf nach dem letzten Gebäude)?</summary>
    private bool ReihenfolgeOffen => _simulation.Wirtschaft is { StartreihenfolgeOffen: true } || _setzNachlauf > 0;

    /// <summary>Steht das Würfelfenster oder die Ergebnistafel an?</summary>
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
        var mitte = UeberLade.Neu();
        ebene.AddChild(mitte);
        mitte.AddChild(_wuerfeln); // Platz und Größe bestimmt das Fenster selbst (WuerfelAnzeige.Anpassen)
        _wuerfeln.Gemeldet += Protokollieren;
        _wuerfeln.Weiter += () =>
        {
            _wuerfelGesehen = true;
            _wuerfeln.Hide();
            if (_hilfeNachWuerfeln)
            {
                _hilfeNachWuerfeln = false;
                HilfeOeffnen();
            }
        };
        _setztakt = new Setztakt(FensterStil.Mass("pause_ms", "WuerfelMasse") / 1000.0);
    }

    /// <summary>Hinter dem Ladebildschirm: die ersten Würfe vorrechnen, damit der Becher gleich bereit ist (höchstens 10 s).</summary>
    private async Task WuerfeVorbereiten(Ladebildschirm lade)
    {
        if (Reihenfolge is not { Phase: Startphase.Wuerfeln }) return;
        // Nur für den Klicktest: --wurfbahn=schraeg|stapel zeigt den ungültigen Wurf
        _wuerfeln.NurLage = _startOptionen?.GetValueOrDefault("wurfbahn") switch { "gueltig" => Wurflage.Gueltig, "schraeg" => Wurflage.Schraeg, "stapel" => Wurflage.Gestapelt, _ => null };
        _wuerfeln.Vorbereiten();
        var anfang = Time.GetTicksMsec();
        lade.Fortschritt(0.99f, "Die Würfel werden gerichtet …");
        while (!_wuerfeln.Bereit && Time.GetTicksMsec() - anfang < 10000)
        {
            await Ladebildschirm.Bild(GetTree());
            if (Verlassen) return;
        }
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
    }

    /// <summary>Jedes Bild, vor der Platzwahl: Tafel, Leiste, Schilder und das Setzen der Rivalen.</summary>
    private void WuerfelnPflegen(double delta)
    {
        SetzungMessen();
        if (_setzNachlauf > 0) _setzNachlauf = Math.Max(0, _setzNachlauf - delta);
        if (Reihenfolge is { } reihe && _spieler is not null) SetzungenAnsagen(reihe); // vor der Prüfung: Auch das letzte Gebäude bleibt kurz zu sehen
        if (Reihenfolge is not { } s || _spieler is null || !ReihenfolgeOffen)
        {
            if (_wuerfeln.Visible) _wuerfeln.Hide();
            if (_leiste.Visible) _leiste.Hide();
            if (_hausschilder.Visible) _hausschilder.Zuruecksetzen();
            return;
        }

        var verdeckt = _spielmenue.Visible || _einstellungen.Tafel.Visible || _hilfe.Visible || _simulation.IstBeendet;
        var tafel = WuerfeltafelOffen;
        if (tafel)
        {
            _wuerfeln.Selbst = _startOptionen?.GetValueOrDefault("wurfauto") == "1";
            _wuerfeln.Aktualisieren(delta);
            if (_wuerfeln.Visible == verdeckt) _wuerfeln.Visible = !verdeckt;
            if (_wuerfeln.Selbst && !verdeckt && s.Phase == Startphase.Setzen && !_wuerfeln.Liegen) _wuerfeln.SelbstWeiter();
        }
        else if (_wuerfeln.Visible) _wuerfeln.Hide();

        _hausschilder.Aktualisieren(s, _stadt.InnenKennung is not null);

        var leisteZeigen = !tafel && !verdeckt;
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
        if (_setztakt.Faellig(delta, !tafel && !verdeckt && s.WirdGesetzt))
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
