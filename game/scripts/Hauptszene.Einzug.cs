using System;
using System.Threading.Tasks;
using Godot;

namespace Reichsgilde;

/// <summary>
/// <b>Der Einzug der Bürger</b> – ein Teil der <c>partial class Hauptszene</c> („Ladezeit“, Entscheidung 21.11.2026). Die Einwohnerhäuser der Karte
/// kann die Stadt erst bauen, wenn der Kern die Einwohner vergeben hat; das geschieht im ersten Takt der Partie (<c>Einwohnerschaft.Gruenden</c>),
/// bei der Platzwahl erst nach ihr (die Einwohnerhäuser nehmen die Bauzonen, die der Spieler nicht gewählt hat). Früher baute die Stadt dann
/// 80 und mehr Häuser in einem Bild, das Spiel stockte einige Sekunden, und die Häuser standen plötzlich da.
/// Jetzt sperrt die Hauptszene den Bau der Einwohnerhäuser (<see cref="Stadtansicht.WohnhaeuserSperre"/>), solange der Kern sie nicht vergeben hat,
/// und baut sie unter dem Ladebildschirm:
///
///   • Ohne Platzwahl (Spielstand, Mehrspieler, Startoption) am Ende des ersten Ladens: Der Ladebildschirm bleibt („Die Bürger ziehen ein …“),
///     bis der Kern die Häuser vergeben hat und die Stadt sie gebaut hat.
///   • Mit Platzwahl: Sobald die Werkstatt steht, kommt der Ladebildschirm noch einmal, bis die Häuser stehen.
///
/// Die Stadt baut die Häuser über viele Bilder verteilt (<see cref="Wohnbauregel"/>): Das Fenster bleibt bedienbar und lässt sich dabei schließen.
/// Die Zeit läuft dabei nur bis zum ersten Takt, der die Einwohner vergibt; danach hält sie (Haltegrund <see cref="HaltegrundEinzug"/>, nur im
/// Einzelspiel, abgeglichen in <c>ZeitHalteAbgleichen</c>) und läuft erst weiter, wenn alles steht. Die Hauptszene verändert den Kern nicht,
/// sie wartet nur auf seine Antwort (<c>Einwohnerschaft.Wohnhaeuser</c>).
/// </summary>
public partial class Hauptszene
{
    /// <summary>Der Haltegrund des Takts, solange die Stadt ihre Einwohnerhäuser baut (nur Einzelspiel).</summary>
    private const string HaltegrundEinzug = "der Einzug der Bürger";

    /// <summary>Längste Wartezeit (Sekunden) auf den Kern bzw. den Beginn des Baus; danach geht das Spiel auch ohne die Häuser weiter. Ein begonnener Bau wird immer abgewartet, außer beim Beenden.</summary>
    private const double EinzugHoechstSekunden = 25;

    private bool _einzugHaelt;
    private bool _einzugLaeuft;
    private ulong _koerperGewartet; // Millisekunden, beide Aufrufstellen von KoerperAbwarten teilen sich die Grenze

    /// <summary>Hält der Einzug gerade die Zeit an?</summary>
    private bool EinzugHaelt => _einzugHaelt && DarfAnhalten && !_simulation.IstBeendet;

    /// <summary>Hat der Kern die Einwohnerhäuser schon vergeben?</summary>
    private bool EinwohnerHaeuserVergeben => _simulation.Wirtschaft?.Einwohnerschaft is not { IstAktiv: true } e || e.Wohnhaeuser.Count > 0;

    /// <summary>Nach dem Aufstellen der Partie: Hat der Kern noch keine Häuser vergeben, baut die Stadt sie erst nach dem Einzug (Sperre).</summary>
    private void EinzugVorbereiten()
    {
        _stadt.WohnhaeuserSperre = !EinwohnerHaeuserVergeben;
    }

    /// <summary>Ist der Einzug noch offen (Sperre gesetzt, Häuser fehlen)?</summary>
    private bool EinzugOffen => _stadt.WohnhaeuserSperre && !_stadt.WohnhaeuserStehen;

    /// <summary>Wartet der Aufbau unter dem Ladebildschirm gerade auf den ersten Takt des Kerns?</summary>
    private bool EinzugWartetAufKern => AufbauLaeuft && EinzugOffen && !EinwohnerHaeuserVergeben;

    /// <summary>Am Ende der Platzwahl: der Ladebildschirm noch einmal, bis die Häuser stehen.</summary>
    private async void EinzugNachPlatzwahl()
    {
        if (_einzugLaeuft || !EinzugOffen) return;
        _einzugLaeuft = true;
        _aufbauten++;
        try { await EinzugMitLadebild(); }
        catch (Exception fehler) { await LadenGescheitert(fehler); }
        finally { _aufbauten--; }
    }

    /// <summary>
    /// Will der Spieler beenden, solange noch Wohnhäuser fehlen, endet der Aufbau hier: Die Stadt baut nicht weiter (<c>WohnhaeuserWeiter</c>), das Ladebild
    /// bleibt nur noch als Bild stehen, und nach dem Aufrufer ist auch <see cref="AufbauLaeuft"/> vorbei. Der Bau läuft ganz auf dem Hauptfaden; auf Arbeit im
    /// Hintergrund und angefangenes Nachbacken wartet Fenster.Beenden.cs weiter. Nach <c>true</c> darf niemand so weitermachen, als stünden die Häuser.
    /// </summary>
    private bool HausbauAufgegeben(Ladebildschirm lade)
    {
        if (!Wohnbauregel.Aufgeben(Fenster.WirdBeendet, _stadt.WohnhaeuserOffen)) return false;
        lade.Stehenlassen();
        return true;
    }

    private async Task EinzugMitLadebild()
    {
        SetProcessUnhandledInput(false);
        var lade = Ladebildschirm.Zeigen(GetTree(), Stadtkarten.StartKennung);
        lade.Fortschritt(0.05f, "Die Bürger ziehen ein …");
        _stadt.Welt3DSperren(true);
        _stadt.Ruhen(true); // keine Tasten für die Kamera hinter dem Schirm …
        _stadt.SetProcess(true); // … aber rechnen
        GetViewport().GuiReleaseFocus(); // und keine für einen Knopf dahinter
        await Ladebildschirm.Bild(GetTree());
        if (Verlassen) return;
        await EinzugAbwarten(lade, 0.05f);
        if (Verlassen || HausbauAufgegeben(lade)) return;
        Ladezeit.Marke("Einzug nach der Platzwahl");
        _stadt.Welt3DSperren(false);
        for (var i = 0; i < 2; i++) // die neuen Häuser einmal zeichnen, ehe der Schirm geht (Shader)
        {
            await Ladebildschirm.Bild(GetTree());
            if (Verlassen) return;
        }
        _einzugHaelt = false;
        SetProcessUnhandledInput(true);
        _stadt.Ruhen(false);
        lade.Schliessen();
        _einzugLaeuft = false;
    }

    /// <summary>
    /// Wartet unter dem Ladebildschirm, bis die gebackenen Körper aller Völker unter den Einwohnern und danach ihre Stadtkleidung fertig sind (Zwerge, Elben,
    /// Halblinge; sonst stockte das Spiel beim ersten Auftritt), beides zusammen höchstens <see cref="Koerperwarteregel.Hoechstens"/> ms je Partie. Was dann noch fehlt, bäckt die Stadt wie im
    /// laufenden Spiel in kleinen Schritten je Bild weiter (auch eine halb fertige Art), bis dahin bleibt das Skelett sichtbar.
    /// Vor der Platzwahl gibt es noch keine Einwohner; eine schon angeforderte Art (etwa der Zwerg aus <c>ErsteBilderAbwarten</c>) kann trotzdem in Arbeit
    /// sein, dann wird auch auf sie gewartet, und das zehrt an der gemeinsamen Grenze.
    /// </summary>
    private async Task KoerperAbwarten()
    {
        var anfang = Time.GetTicksMsec(); // vor dem Anfordern, damit alles hier zur Grenze zählt
        var vorher = _koerperGewartet;
        _stadt.KoerperAnfordern();
        _koerperGewartet = vorher + (Time.GetTicksMsec() - anfang);
        if (!_stadt.KoerperOffen) return;
        var bild = 0;
        while (Koerperwarteregel.Weiter(_stadt.KoerperOffen, _koerperGewartet))
        {
            try { _stadt.KoerperBacken(_koerperGewartet); }
            catch (Exception fehler) // wie im laufenden Spiel nur melden, nicht ins Hauptmenü (LadenGescheitert)
            {
                _stadt.StoerungMelden("Körper der Passanten", fehler);
                _koerperGewartet = Koerperwarteregel.Hoechstens; // auch die zweite Aufrufstelle wartet nicht mehr
                return;
            }
            await Ladebildschirm.Bild(GetTree());
            if (Verlassen) return;
            _koerperGewartet = vorher + (Time.GetTicksMsec() - anfang);
            bild++;
        }
        if (Ladezeit.An)
            GD.Print($"Ladezeit: Körper der Passanten: {Time.GetTicksMsec() - anfang} ms, {bild} Bilder, "
                     + (_stadt.KoerperOffen ? $"Grenze {Koerperwarteregel.Hoechstens} ms erreicht, Rest im laufenden Spiel" : "Grenze nicht erreicht"));
    }

    /// <summary>
    /// Wartet unter dem Ladebildschirm, bis die Gärten zu den fertigen Häusern passen, höchstens <see cref="Wohnbauregel.GaertenHoechstens"/> ms. Abgeglichen werden sie
    /// im ersten Bild nach dem Bau; bis das neue Netz gebacken ist, steht aber das alte da, mit Gärten unter den Häusern (Stadtansicht.Fuellbacken.cs).
    /// </summary>
    private async Task GaertenAbwarten()
    {
        var anfang = Time.GetTicksMsec();
        var bild = 0;
        _stadt.FuellungEilt = true;
        while (Wohnbauregel.GaertenWarten(_stadt.GaertenOffen, Fenster.WirdBeendet, Time.GetTicksMsec() - anfang))
        {
            await Ladebildschirm.Bild(GetTree());
            if (Verlassen) return;
            bild++;
        }
        _stadt.FuellungEilt = false;
        if (Ladezeit.An) GD.Print($"Ladezeit: Gärten zu den Häusern: {Time.GetTicksMsec() - anfang} ms, {bild} Bilder{(_stadt.GaertenOffen ? ", noch nicht fertig" : "")}");
    }

    /// <summary>
    /// Wartet unter dem Ladebildschirm, bis der Kern die Häuser vergeben und die Stadt sie gebaut hat. Die Zeit läuft bis zum ersten Takt mit
    /// Häusern, danach hält sie. Gebaut wird in jedem Bild ein Stück (<c>Stadtansicht.WohnhaeuserWeiter</c>); solange ruht das übrige Rechnen der Stadt je Bild
    /// (Gras, Füllung, Kamera), und die 3D-Welt wird nicht gezeichnet, sonst bliebe auf langsamen Rechnern kaum Zeit für den Bau.
    /// Eine Pause des Spielers ruht bis zum ersten Takt mit Häusern und gilt dann wieder. <paramref name="von"/> ist der Stand des Balkens am Anfang.
    /// </summary>
    private async Task EinzugAbwarten(Ladebildschirm lade, float von)
    {
        var anfang = Time.GetTicksMsec();
        bool Zeit() => (Time.GetTicksMsec() - anfang) / 1000.0 < EinzugHoechstSekunden;
        var pause = DarfAnhalten && Wuerfeltafel.PauseRuhenLassen(_simulation.Takt); // Spielmenü offen oder vor dem ersten Takt gespeichert
        while (!EinwohnerHaeuserVergeben && Zeit())
        {
            await Ladebildschirm.Bild(GetTree());
            if (Verlassen) return;
        }
        _einzugHaelt = true; // ab jetzt steht die Zeit (ZeitHalteAbgleichen hält den Grund)
        if (DarfAnhalten) _simulation.Takt.Anhalten(HaltegrundEinzug);
        if (pause) _simulation.Takt.IstPausiert = true; // die Pause des Spielers gilt wieder, ehe der Haltegrund geht
        _stadt.WohnhaeuserSperre = false;
        lade.Fortschritt(von + (1f - von) * 0.5f, "Die Bürger ziehen ein …"); // der Balken geht nie zurück
        var bild = 0;
        var frei = Time.GetTicksMsec();
        var gesperrt = _stadt.Welt3DGesperrt;
        _stadt.Welt3DSperren(true);
        _stadt.SetProcess(false);
        while (Wohnbauregel.Warten(_stadt.WohnhaeuserStehen, _stadt.WohnhaeuserImBau, EinwohnerHaeuserVergeben, (Time.GetTicksMsec() - frei) / 1000.0, EinzugHoechstSekunden))
        {
            if (HausbauAufgegeben(lade)) return;
            await Ladebildschirm.Bild(GetTree());
            if (Verlassen) return;
            bild++;
        }
        _stadt.SetProcess(true);
        _stadt.Welt3DSperren(gesperrt);
        // Dazu im selben Bild gebaute Grundstücke und die ersten Passanten brauchen noch ein paar Bilder
        for (var i = 0; i < 3; i++)
        {
            await Ladebildschirm.Bild(GetTree());
            if (Verlassen) return;
        }
        await KoerperAbwarten(); // jetzt stehen die Einwohner fest
        if (Verlassen) return;
        await GaertenAbwarten(); // nebenher schon begonnen, darum zuletzt
        if (Verlassen) return;
        lade.Fortschritt(1f, "Die Bürger ziehen ein …");
        if (Ladezeit.An) GD.Print($"Ladezeit: Einzug der Bürger: {Time.GetTicksMsec() - anfang} ms, {bild} Bilder bis zum Bau");
    }
}
