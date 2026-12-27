using System.Globalization;
using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Entwickler;

namespace Reichsgilde;

// Prüfläufe für das Porträt der Leiste, im Spiel ohne Wirkung:
//   --portraetbueste=0              der Kopf allein wie vor dem 26.12.2026, zum Vergleichen
//   --portraetprobe=<ordner>        Bilder der acht Menschenköpfe mit kurzem und langem Haar, mit und ohne Bart, dazu die Rechenzeit der Büste
//   --portraetprobe=frisuren:<ordner> die sechs höchsten und zwei niedrige Frisuren auf Mann und Frau, mit und ohne Platz für die Frisur, dazu die Maße aller Menschenköpfe
//   --portraetprobe=film:<ordner>   zehn Sekunden der lebendigen Büste, höchstens 25 Bilder je Sekunde
//   --portraetprobe=messen:<ordner>  Bildzeit mit und ohne Büste, zwölfmal im Wechsel bei stehender Zeit
//   --portraetprobe=zweite:<ordner>  dreimal hintereinander eine Partie im selben Lauf, immer über das Hauptmenü
//   --portraetprobe=licht:<ordner>   die Büste zu vier Tageszeiten ohne, mit, nur Kerze und nur Fenster; andere Völker und Hausfarben (mit --kopfidle=0)
//   --portraetprobe=lichtfilm:<ordner> je 250 Bilder vom Flackern und von einem Spieltag (mit --fixed-fps 25 in richtiger Zeit)
//   --portraetprobe=lichtmessen:<ordner> Grafikzeit des Büstenfensters mit und ohne Raumlicht
//   --portraetprobe=haar:<ordner>   Kopfhaar mit getrennten Schaltern (nur Haut, nur Ansatz, nur Bänder, beides, mit Schatten), helle und dunkle Haare, andere Völker
//   --portraetprobe=ungueltig:<ordner>  zählt an allen gerechneten Frisuren Strähnen mit ungültigen Punkten
//   --portraetprobe=wuchs:<ordner>  langes Haar auf eigenem und fremdem Kopf, in Ruheform und gerechnet, mit der Abweichung in Millimetern
//   --portraetprobe=haaralle:<ordner> alle 79 Frisuren mit Ansatz allein und fertig
//   --portraetlicht=0               die Büste im gleichmäßigen Licht wie im Editor, zum Vergleichen
//   --portraetprobe=erbfall:<ordner>  das Oberhaupt stirbt, die Witwe rückt nach (ist es ledig, heiratet es vorher)
public partial class Hauptszene
{
    private async void PortraetprobeStarten()
    {
        if (_startOptionen?.GetValueOrDefault("portraetprobe") is not { Length: > 0 } wahl) return;
        try
        {
            var teile = wahl.Split(':', 2);
            var (art, ordner) = teile.Length == 2 ? (teile[0], teile[1]) : ("koepfe", wahl);
            DirAccess.MakeDirRecursiveAbsolute(ordner);
            await Warten(3);
            await (art switch { "film" => FilmProbe(ordner), "erbfall" => ErbfallProbe(ordner), "messen" => MessProbe(), "zweite" => ZweiteProbe(ordner), "licht" => MitLichtprobe(() => LichtBilder(ordner)), "lichtfilm" => MitLichtprobe(() => LichtFilme(ordner)), "lichtmessen" => MitLichtprobe(LichtMessen), "frisuren" => FrisurenProbe(ordner), "bart" => MitLichtprobe(() => BartBilder(ordner)), "bartformen" => MitLichtprobe(() => BartFormen(ordner)), "wuensche" => MitLichtprobe(() => Wuensche(ordner)), "zopfring" => MitLichtprobe(() => Zopfring(ordner)), "oberkopf" => MitLichtprobe(() => Oberkopf(ordner)), "bartvergleich" => MitLichtprobe(() => BartVergleich(ordner)),
                "schnurrbart" => MitLichtprobe(() => SchnurrbartProbe(ordner)), "mund" => MitLichtprobe(() => MundProbe(ordner)), "leiste" => MitLichtprobe(() => LeisteBilder(ordner)), "leistemessen" => MitLichtprobe(LeisteMessen), "bartmimik" => MitLichtprobe(() => BartMimikProbe(ordner)), "ungueltig" => MitLichtprobe(UngueltigZaehlen), "wuchs" => MitLichtprobe(() => WuchsBilder(ordner)), "haar" => MitLichtprobe(() => HaarBilder(ordner)), "haaralle" => MitLichtprobe(() => HaarAlle(ordner)), "bartzeiten" => MitLichtprobe(() => BartZeiten(ordner)), _ => KopfProbe(ordner) });
            GD.Print("[portraetprobe] fertig");
        }
        catch (Exception fehler) { GD.PushError($"[portraetprobe] {fehler}"); }
    }

    private async Task Warten(double sekunden) => await ToSignal(GetTree().CreateTimer(sekunden), SceneTreeTimer.SignalName.Timeout);
    private async Task Bild() => await ToSignal(RenderingServer.Singleton, RenderingServerInstance.SignalName.FramePostDraw);

    private void Knipsen(string datei, bool leiste = false)
    {
        using var bild = Aufnahme(leiste);
        bild.SavePng(datei);
    }

    private Image Aufnahme(bool leiste)
    {
        using var bild = GetViewport().GetTexture().GetImage();
        var feld = (leiste ? _lade : _ladePortraetfach).GetGlobalTransformWithCanvas() * new Rect2(Vector2.Zero, (leiste ? _lade : _ladePortraetfach).Size);
        feld = new Rect2(feld.Position * GetWindow().ContentScaleFactor, feld.Size * GetWindow().ContentScaleFactor);
        return bild.GetRegion((Rect2I)feld.Intersection(new Rect2(Vector2.Zero, bild.GetSize())));
    }

    private async Task FrisurenProbe(string ordner)
    {
        async Task Zeigen(string kopf, string frisur)
        {
            PortraetAnzeige.Probe = (kopf, frisur, "");
            _ladePortraet.NeuBauen();
            var anfang = Time.GetTicksMsec();
            while (_ladePortraet.BuesteLaedt && Time.GetTicksMsec() - anfang < 60000) await Bild();
            await Warten(1);
            GD.Print($"[portraetprobe] MASSE {kopf} {frisur} {(KopfVorschau.ProbeOhneHaarplatz ? "ohne" : "mit")}: {_ladePortraet.AusschnittProbe}");
        }
        foreach (var kopf in new[] { "mensch_m3", "mensch_w3" })
            foreach (var frisur in new[] { "hm10", "hw05", "hm04", "f09", "hm07", "hw10", "zm08", "m07", "zm07", "m08" })
                foreach (var ohne in new[] { true, false })
                {
                    KopfVorschau.ProbeOhneHaarplatz = ohne;
                    await Zeigen(kopf, frisur);
                    Knipsen($"{ordner}/{kopf}_{frisur}_{(ohne ? "vorher" : "nachher")}.png");
                }
        foreach (var art in new[] { "mensch_m", "mensch_w" })
            for (var nummer = 1; nummer <= 4; nummer++)
                await Zeigen($"{art}{nummer}", "hm10");
        // Über eine Folge von Kopfbewegungen darf sich der Ausschnitt nicht rühren.
        for (var i = 0; i < 6; i++)
        {
            await Warten(2);
            GD.Print($"[portraetprobe] RUHE {_ladePortraet.AusschnittProbe}");
        }
        Knipsen($"{ordner}/leiste.png", leiste: true);
        PortraetAnzeige.Probe = null;
    }

    private async Task KopfProbe(string ordner)
    {
        Knipsen($"{ordner}/leiste.png", leiste: true);
        GetViewport().GetTexture().GetImage().SavePng($"{ordner}/ganz.png");
        await Messen("Stand der Partie");
        foreach (var (art, kurz, lang) in new[] { ("mensch_m", "m01", "m04"), ("mensch_w", "f04", "f03") })
            for (var nummer = 1; nummer <= 4; nummer++)
                foreach (var frisur in new[] { kurz, lang })
                    foreach (var bart in art == "mensch_m" ? new[] { "", "mensch_vollbart" } : [""])
                    {
                        PortraetAnzeige.Probe = ($"{art}{nummer}", frisur, bart);
                        _ladePortraet.NeuBauen();
                        var (anfang, bilder) = (Time.GetTicksMsec(), 0);
                        while (_ladePortraet.BuesteLaedt && Time.GetTicksMsec() - anfang < 20000) { await Bild(); bilder++; }
                        GD.Print($"[portraetprobe] {art}{nummer} {frisur} {bart}: {Time.GetTicksMsec() - anfang} ms, {bilder} Bilder");
                        await Warten(1.5);
                        Knipsen($"{ordner}/{art}{nummer}_{frisur}{(bart.Length > 0 ? "_bart" : "")}.png");
                        if (nummer == 1) await Messen($"{art}{nummer} {frisur} {bart}");
                    }
        PortraetAnzeige.Probe = null;
    }

    /// <summary>Vier Sekunden: Zeit des kleinen Fensters allein, Bildzeit des Spiels mit und ohne Porträt, Grafikspeicher.</summary>
    private async Task Messen(string was)
    {
        async Task<double> Bildzeit()
        {
            await Warten(.5);
            var (von, n) = (Time.GetTicksUsec(), 0);
            while (Time.GetTicksUsec() - von < 4_000_000) { await Bild(); n++; }
            return (Time.GetTicksUsec() - von) / 1000.0 / n;
        }
        string Z(double wert) => wert.ToString("F2", CultureInfo.InvariantCulture);
        var fenster = _ladePortraet.Bildfenster;
        double gpu = 0, cpu = 0, mit = 0;
        if (fenster is { } rid)
        {
            RenderingServer.ViewportSetMeasureRenderTime(rid, true);
            await Warten(.5);
            for (var i = 0; i < 100; i++)
            {
                await Bild();
                gpu += RenderingServer.ViewportGetMeasuredRenderTimeGpu(rid) / 100;
                cpu += RenderingServer.ViewportGetMeasuredRenderTimeCpu(rid) / 100;
            }
            RenderingServer.ViewportSetMeasureRenderTime(rid, false);
        }
        mit = await Bildzeit();
        var speicher = RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) / 1048576.0;
        _ladePortraet.ModellZeigen(false);
        var ohne = await Bildzeit();
        _ladePortraet.ModellZeigen(true);
        GD.Print($"[portraetprobe] MESSUNG {was}: Fenster GPU {Z(gpu)} ms, CPU {Z(cpu)} ms, Bildzeit mit {Z(mit)} ms, ohne {Z(ohne)} ms, Grafikspeicher {Z(speicher)} MB");
    }

    private async Task MessProbe()
    {
        Engine.MaxFps = 0;
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        _simulation.Takt.IstPausiert = true;
        async Task<double> Mittel(double sekunden)
        {
            for (var i = 0; i < 5; i++) await Bild();
            var (von, n) = (Time.GetTicksUsec(), 0);
            while (Time.GetTicksUsec() - von < sekunden * 1e6) { await Bild(); n++; }
            return (Time.GetTicksUsec() - von) / 1000.0 / n;
        }
        foreach (var (kopf, frisur, bart) in new[] { ("mensch_m1", "m01", ""), ("mensch_m1", "m01", "mensch_vollbart"), ("mensch_m1", "m04", ""), ("mensch_m1", "m04", "mensch_vollbart"), ("mensch_w1", "f04", ""), ("mensch_w1", "f03", "") })
        {
            PortraetAnzeige.Probe = (kopf, frisur, bart);
            _ladePortraet.NeuBauen();
            while (_ladePortraet.BuesteLaedt) await Bild();
            await Warten(1);
            var (mit, ohne) = (new List<double>(), new List<double>());
            for (var runde = 0; runde < 12; runde++)
                foreach (var an in runde % 2 == 0 ? new[] { true, false } : [false, true])
                {
                    _ladePortraet.ModellZeigen(an);
                    (an ? mit : ohne).Add(await Mittel(1.5));
                }
            _ladePortraet.ModellZeigen(true);
            var unterschiede = mit.Zip(ohne, (a, b) => a - b).Order().ToList();
            string Z(double wert) => wert.ToString("F2", CultureInfo.InvariantCulture);
            GD.Print($"[portraetprobe] WECHSEL {kopf} {frisur} {bart}: ohne {Z(ohne.Order().ElementAt(6))} ms, Büste kostet {Z((unterschiede[5] + unterschiede[6]) / 2)} ms je Bild (mittlere Hälfte {Z(unterschiede[3])} bis {Z(unterschiede[8])})");
        }
        PortraetAnzeige.Probe = null;
    }

    /// <summary>Lässt die Büste dieses Kopfs bauen; bricht ab, bevor ein falscher Kopf beschriftet würde.</summary>
    private async Task BuesteZeigen(string kopf, string frisur, string bart)
    {
        PortraetAnzeige.Probe = (kopf, frisur, bart);
        _ladePortraet.NeuBauen();
        var anfang = Time.GetTicksMsec();
        while (_ladePortraet.BuesteLaedt)
        {
            if (Time.GetTicksMsec() - anfang > 60000) throw new TimeoutException($"Büste {kopf} nach 60 s nicht fertig");
            await Bild();
        }
        await Warten(1);
    }

    /// <summary>Die Prüfläufe zum Raumlicht stellen Uhr, Bildrate, VSync und Probewerte am Ende wieder her.</summary>
    private async Task MitLichtprobe(Func<Task> lauf)
    {
        var (uhr, fps, vsync) = (_stadt.LichtUhrErzwungen, Engine.MaxFps, DisplayServer.WindowGetVsyncMode());
        try { await lauf(); }
        finally
        {
            _stadt.LichtUhrVorgeben(uhr);
            Engine.MaxFps = fps;
            DisplayServer.WindowSetVsyncMode(vsync);
            (PortraetAnzeige.Probe, PortraetAnzeige.ProbeWappen, KopfVorschau.ProbeFlamme, KopfVorschau.ProbeLichter) = (null, null, null, (true, true));
            (HaarBartKopf.ProbeOhneTressfx, HaarBartKopf.ProbeOhneStraehnen, HaarBartKopf.ProbeOhneHaut, KopfVorschau.ProbeOhneSchatten) = (false, false, false, false);
            (KopfVorschau.ProbeJedesBild, HaarBartKopf.ProbeVolleGlieder) = (false, false);
            HaarSchalter(true, true, true);
            PortraetAnzeige.ProbeHaar = null;
        }
    }

    private static void HaarSchalter(bool ansatz, bool baender, bool wurf) =>
        (KopfVorschau.ProbeOhneAnsatz, HaarBartPhysik.ProbeOhneBaender, HaarBartPhysik.ProbeOhneWurf) = (!ansatz, !baender, !wurf);

    /// <summary>Haar in gleicher Haltung (<c>--kopfidle=0</c>): erst jede Schicht einzeln, dann fertig zu allen Tageszeiten, hell und dunkel.</summary>
    private async Task WuchsBilder(string ordner)
    {
        KopfVorschau.ProbeFlamme = 3.0;
        _stadt.LichtUhrVorgeben(Probezeiten.First(z => z.Name == "mittag").Stunde);
        PortraetAnzeige.ProbeHaar = HaarFarbe.AusWerten(HaarFarbe.Dunkelbraun);
        foreach (var (kopf, frisur) in new[] { ("mensch_w1", "f03"), ("mensch_w3", "f03"), ("mensch_m1", "m04"), ("mensch_m2", "m04"), ("mensch_w1", "f10"), ("mensch_w3", "f10"),
            ("elb_w1", KopfVorschau.FormFuer("elb_w", 100)), ("elb_w3", KopfVorschau.FormFuer("elb_w", 100)),
            ("mensch_m1", "m02"), ("mensch_m1", "m06"), ("mensch_m1", "m07"), ("mensch_w1", "ew01"), ("halbling_m1", "hm01") })
            foreach (var ruhe in new[] { true, false })
            {
                KopfVorschau.ProbeRuheform = ruhe;
                await BuesteZeigen(kopf, frisur, "");
                await Warten(4);
                Knipsen($"{ordner}/{kopf}_{frisur}_{(ruhe ? "ruhe" : "gerechnet")}.png");
                foreach (var haar in _ladePortraet.FindChildren("*", "", true, false).OfType<HaarBartPhysik>()) GD.Print($"[portraetprobe] WUCHS {kopf} {haar.ProbeAbweichung()}");
            }
        KopfVorschau.ProbeRuheform = false;
        PortraetAnzeige.ProbeHaar = null;
    }

    private async Task HaarBilder(string ordner)
    {
        KopfVorschau.ProbeFlamme = 3.0;
        async Task Zeiten(string stamm, params string[] zeiten)
        {
            foreach (var (name, stunde) in Probezeiten.Where(z => zeiten.Contains(z.Name)))
            {
                _stadt.LichtUhrVorgeben(stunde);
                await Warten(2);
                Knipsen($"{ordner}/{stamm}_{name}.png");
            }
        }
        var toene = new[] { ("hell", HaarFarbe.AusWerten(HaarFarbe.Blond)), ("dunkel", HaarFarbe.AusWerten(HaarFarbe.Dunkelbraun)) };
        foreach (var (kopf, frisur) in new[] { ("mensch_m1", "m01"), ("mensch_w1", "f03") })
            foreach (var (name, ansatz, baender, wurf) in new[] { ("1haut", false, false, false), ("2ansatz", true, false, false), ("3baender", false, true, false), ("4beides", true, true, false), ("5schatten", true, true, true) })
            {
                HaarSchalter(ansatz, baender, wurf);
                await BuesteZeigen(kopf, frisur, "");
                await Zeiten($"schicht_{kopf}_{frisur}_{name}", "mittag", "nacht");
            }
        HaarSchalter(true, true, true);
        foreach (var (kopf, frisur, bart) in new[] { ("mensch_m1", "m01", ""), ("mensch_m2", "m04", "mensch_vollbart"), ("mensch_m3", "m06", ""), ("mensch_w1", "f03", ""), ("mensch_w2", "f04", ""), ("mensch_w3", "f10", "") })
            foreach (var (ton, farbe) in toene)
            {
                PortraetAnzeige.ProbeHaar = farbe;
                await BuesteZeigen(kopf, frisur, bart);
                await Zeiten($"{kopf}_{frisur}_{ton}", "morgen", "mittag", "abend", "nacht");
            }
        PortraetAnzeige.ProbeHaar = null;
        foreach (var (kopf, bart) in new[] { ("zwerg_m1", "zwerg_vollbart_41d"), ("elb_w1", ""), ("halbling_m1", "halbling_kurzbart") })
        {
            await BuesteZeigen(kopf, KopfVorschau.FormFuer(kopf[..^1], 100), bart);
            await Zeiten(kopf, "mittag", "abend", "nacht");
        }
        // Ohne Probe, wie im Spiel: Wer noch keinen Körper hat, steht als gemaltes Bild in der Leiste
        PortraetAnzeige.Probe = null;
        var ebene = new CanvasLayer { Layer = 90 };
        AddChild(ebene);
        foreach (var (nr, volk, geschlecht) in new[] { (0, Volk.Zwerg, Geschlecht.Mann), (1, Volk.Elb, Geschlecht.Frau), (2, Volk.Halbling, Geschlecht.Mann), (3, Volk.Mensch, Geschlecht.Frau) })
        {
            var bild = PortraetAnzeige.Neu(230, bueste: true);
            ebene.AddChild(bild);
            bild.Position = new Vector2(300 + nr * 250, 250);
            bild.Zeigen(volk, geschlecht, new Aussehen(0, Haarfarbe.Braun, Augenfarbe.Braun), Altersstufe.Mittel, Kleidung.Schlicht, Standgruppe.Buerger);
        }
        await Warten(8);
        GetViewport().GetTexture().GetImage().SavePng($"{ordner}/voelker_wie_im_spiel.png");
        ebene.QueueFree();
    }

    /// <summary>Zählt an allen Frisuren mit Rechnung die Strähnen mit ungültigen Punkten, nach dem Aufbau und nach einigen Sekunden Kopfbewegung.</summary>
    private async Task UngueltigZaehlen()
    {
        var (schlecht, alle, formen) = (0, 0, 0);
        foreach (var kopf in new[] { "mensch_m1", "mensch_w1", "zwerg_m1", "zwerg_w1", "elb_m1", "elb_w1", "halbling_m1", "halbling_w1" })
            foreach (var form in KopfVorschau.Frisuren()!.RootElement.GetProperty("koepfe").GetProperty(kopf).GetProperty("unterkante").EnumerateObject())
            {
                await BuesteZeigen(kopf, form.Name, kopf == "mensch_m1" ? "mensch_vollbart" : "");
                var haare = _ladePortraet.FindChildren("*", "", true, false).OfType<HaarBartPhysik>().ToList();
                var anfang = haare.Sum(h => h.ProbeUngueltig().Ungueltig);
                await Warten(4);
                foreach (var haar in haare)
                {
                    var (u, a, grund) = haar.ProbeUngueltig();
                    if (a == 0) continue;
                    (schlecht, alle, formen) = (schlecht + u, alle + a, formen + 1);
                    GD.Print($"[portraetprobe] UNGUELTIG {kopf} {form.Name}: {u} von {a} Strähnen (am Anfang {anfang}) {string.Join(" ", grund.Select(g => $"Grund{g.Key}:{g.Value}"))}");
                }
            }
        GD.Print($"[portraetprobe] UNGUELTIG zusammen: {schlecht} von {alle} Strähnen in {formen} Rechnungen");
    }

    private async Task HaarAlle(string ordner)
    {
        _stadt.LichtUhrVorgeben(12);
        foreach (var kopf in new[] { "mensch_m1", "mensch_w1", "zwerg_m1", "zwerg_w1", "elb_m1", "elb_w1", "halbling_m1", "halbling_w1" })
            foreach (var form in KopfVorschau.Frisuren()!.RootElement.GetProperty("koepfe").GetProperty(kopf).GetProperty("unterkante").EnumerateObject())
                foreach (var baender in new[] { false, true })
                {
                    HaarSchalter(true, baender, baender);
                    await BuesteZeigen(kopf, form.Name, "");
                    Knipsen($"{ordner}/{form.Name}_{(baender ? "fertig" : "ansatz")}.png");
                }
    }

    private static readonly (string Name, float Stunde)[] Probezeiten = [("morgen", 6f), ("mittag", 12f), ("abend", 18f), ("nacht", 22f)];

    /// <summary>Jede Tageszeit mit gleicher Haltung (<c>--kopfidle=0</c>) und gleicher Flamme: ohne, mit, nur Kerze, nur Fenster; dazu die anderen Völker und Hausfarben.</summary>
    private async Task LichtBilder(string ordner)
    {
        KopfVorschau.ProbeFlamme = 3.0;
        async Task Zeiten(string stamm, bool einzeln, bool ganz)
        {
            foreach (var (name, stunde) in Probezeiten)
            {
                _stadt.LichtUhrVorgeben(stunde);
                await Warten(2);
                Knipsen($"{ordner}/{stamm}_{name}_nachher.png");
                if (ganz)
                {
                    using var bild = GetViewport().GetTexture().GetImage();
                    bild.SavePng($"{ordner}/{stamm}_{name}_ganz.png");
                }
                if (!einzeln) continue;
                foreach (var (art, lichter) in new[] { ("kerze", (true, false)), ("fenster", (false, true)) })
                {
                    KopfVorschau.ProbeLichter = lichter;
                    _ladePortraet.RaumlichtSetzen(true);
                    await Warten(.3);
                    Knipsen($"{ordner}/{stamm}_{name}_{art}.png");
                }
                KopfVorschau.ProbeLichter = (true, true);
                _ladePortraet.RaumlichtSetzen(false);
                await Warten(.3);
                Knipsen($"{ordner}/{stamm}_{name}_vorher.png");
                _ladePortraet.RaumlichtSetzen(true);
            }
        }
        foreach (var (kopf, frisur, bart) in new[] { ("mensch_m1", "m01", ""), ("mensch_w1", "f03", ""), ("mensch_m2", "m04", "mensch_vollbart"), ("mensch_w2", "f04", "") })
        {
            await BuesteZeigen(kopf, frisur, bart);
            await Zeiten(kopf, einzeln: true, ganz: kopf == "mensch_m1");
        }
        foreach (var (kopf, bart) in new[] { ("zwerg_m1", "zwerg_vollbart_41d"), ("elb_w1", ""), ("halbling_m1", "halbling_kurzbart") })
        {
            await BuesteZeigen(kopf, KopfVorschau.FormFuer(kopf[..^1], 100), bart);
            await Zeiten(kopf, einzeln: false, ganz: false);
        }
        await BuesteZeigen("mensch_m1", "m01", "");
        foreach (var (farbe, vorlage) in new[] { ("blau", 3), ("gruen", 6) })
        {
            PortraetAnzeige.ProbeWappen = Reichsgilde.Core.Dynastie.Wappen.Vorlagen[vorlage];
            _ladePortraet.Hauswappen = PortraetAnzeige.ProbeWappen;
            await Zeiten($"farbe_{farbe}", einzeln: false, ganz: false);
        }
    }

    /// <summary>Zwei Filme zu je 250 Bildern: das Flackern bei Nacht und ein Spieltag im Zeitraffer. Mit <c>--fixed-fps 25</c> laufen sie in richtiger Zeit, gleich wie schnell gezeichnet wird.</summary>
    private async Task LichtFilme(string ordner)
    {
        await BuesteZeigen("mensch_m1", "m01", "");
        _stadt.LichtUhrVorgeben(22);
        await Warten(3);
        await Filmen($"{ordner}/flackern", leiste: false);
        await BuesteZeigen("mensch_w1", "f03", ""); // langes Haar: zeigt mit --kopfidle=1 auch das Mitschwingen
        _stadt.LichtUhrVorgeben(4);
        await Warten(3);
        await Filmen($"{ordner}/tageslauf", leiste: true, jeBild: anteil => _stadt.LichtUhrVorgeben(4 + 19 * anteil));
    }

    /// <summary>Grafikzeit des kleinen Fensters mit Raumlicht (samt Schattenkarte und Leuchter) und ohne, im Wechsel gemessen.</summary>
    private async Task LichtMessen()
    {
        Engine.MaxFps = 0;
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        _stadt.LichtUhrVorgeben(22);
        foreach (var (kopf, frisur) in new[] { ("mensch_m1", "m01"), ("mensch_m1", "m04"), ("mensch_w1", "f04"), ("mensch_w1", "f03") })
        {
            await BuesteZeigen(kopf, frisur, "");
            if (_ladePortraet.Bildfenster is not { } rid) continue;
            RenderingServer.ViewportSetMeasureRenderTime(rid, true);
            var (gpu, cpu) = (new List<double>[] { [], [] }, new List<double>[] { [], [] });
            for (var runde = 0; runde < 12; runde++)
                foreach (var an in runde % 2 == 0 ? new[] { true, false } : [false, true])
                {
                    _ladePortraet.RaumlichtSetzen(an);
                    for (var i = 0; i < 8; i++) await Bild();
                    var (g, c) = (0.0, 0.0);
                    for (var i = 0; i < 50; i++)
                    {
                        await Bild();
                        g += RenderingServer.ViewportGetMeasuredRenderTimeGpu(rid) / 50;
                        c += RenderingServer.ViewportGetMeasuredRenderTimeCpu(rid) / 50;
                    }
                    gpu[an ? 1 : 0].Add(g);
                    cpu[an ? 1 : 0].Add(c);
                }
            _ladePortraet.RaumlichtSetzen(true);
            RenderingServer.ViewportSetMeasureRenderTime(rid, false);
            string M(List<double> werte) => werte.Order().ElementAt(werte.Count / 2).ToString("F3", CultureInfo.InvariantCulture);
            GD.Print($"[portraetprobe] LICHT {kopf} {frisur}: GPU ohne {M(gpu[0])} ms, mit {M(gpu[1])} ms; CPU ohne {M(cpu[0])} ms, mit {M(cpu[1])} ms");
        }
    }

    private async Task Filmen(string stamm, bool leiste, Action<float>? jeBild = null)
    {
        DirAccess.MakeDirRecursiveAbsolute(stamm);
        var bilder = new List<Image>(); // erst am Ende speichern: das Packen kostet mehr als ein Bild
        try
        {
            for (var i = 0; i < 250; i++)
            {
                jeBild?.Invoke(i / 249f);
                await Bild();
                bilder.Add(Aufnahme(leiste));
            }
            for (var i = 0; i < bilder.Count; i++) bilder[i].SavePng($"{stamm}/film_{i:D3}.png");
            GD.Print($"[portraetprobe] Film {stamm}: {bilder.Count} Bilder");
        }
        finally { foreach (var bild in bilder) bild.Dispose(); }
    }

    private async Task FilmProbe(string ordner)
    {
        var anfang = Time.GetTicksUsec();
        var bilder = new List<Image>(); // erst am Ende speichern: das Packen kostet mehr als ein Bild
        while (Time.GetTicksUsec() - anfang < 10_000_000)
        {
            await Bild();
            if (Time.GetTicksUsec() - anfang >= (ulong)bilder.Count * 40_000) bilder.Add(Aufnahme(leiste: true));
        }
        var dauer = (Time.GetTicksUsec() - anfang) / 1e6;
        for (var i = 0; i < bilder.Count; i++) bilder[i].SavePng($"{ordner}/film_{i:D3}.png");
        GD.Print($"[portraetprobe] Film: {bilder.Count} Bilder in {dauer.ToString("F2", CultureInfo.InvariantCulture)} s");
    }

    private static int _probepartien;

    private async Task ZweiteProbe(string ordner)
    {
        await Warten(1);
        _probepartien++;
        Knipsen($"{ordner}/partie_{_probepartien}.png", leiste: true);
        var speicher = RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) / 1048576.0;
        GD.Print($"[portraetprobe] Partie {_probepartien}: Büste lädt {_ladePortraet.BuesteLaedt}, 3D-Bild {_ladePortraet.Bildfenster != null}, Grafikspeicher {speicher.ToString("F0", CultureInfo.InvariantCulture)} MB");
        if (_probepartien == 3)
        {
            foreach (var (kopf, bart) in new[] { ("zwerg_m1", "zwerg_vollbart_41d"), ("zwerg_w1", ""), ("elb_m1", ""), ("elb_w1", ""), ("halbling_m1", "halbling_kurzbart"), ("halbling_w1", "") }) // Völker ohne Körper
            {
                PortraetAnzeige.Probe = (kopf, KopfVorschau.FormFuer(kopf[..^1], 100), bart);
                _ladePortraet.NeuBauen();
                await Warten(1.5);
                Knipsen($"{ordner}/volk_{kopf}.png");
            }
            PortraetAnzeige.Probe = null;
            GD.Print("[portraetprobe] alle Partien fertig");
            return;
        }
        var baum = GetTree(); // diese Szene ist gleich weg
        baum.CreateTimer(8).Timeout += () => baum.ChangeSceneToFile("res://scenes/Hauptszene.tscn");
        baum.ChangeSceneToFile("res://scenes/Hauptmenue.tscn");
    }

    /// <summary>
    /// Die Hautschicht der Menschenbärte (mensch_m2, Mittag): jeder Bart mit und ohne TressFX und nur die Haut ohne Strähnen. Dazu die
    /// Versehrtenprobe beim Kopfwechsel.
    /// </summary>
    private async Task BartBilder(string ordner)
    {
        _stadt.LichtUhrVorgeben(12);
        foreach (var ohne in new[] { false, true })
        foreach (var bart in new[] { "mensch_vollbart", "mensch_kurzbart", "", "schnurrbart", "kinnbart" })
        foreach (var nurHaut in new[] { false, true })
        {
            if (nurHaut && (bart.Length == 0 || ohne)) continue;
            (HaarBartKopf.ProbeOhneTressfx, HaarBartKopf.ProbeOhneStraehnen) = (ohne, nurHaut);
            await BuesteZeigen("mensch_m2", "m04", bart);
            Knipsen($"{ordner}/bart_{(bart.Length == 0 ? "ohne" : bart)}{(ohne ? "_ohnetressfx" : "")}{(nurHaut ? "_haut" : "")}.png");
        }
        (HaarBartKopf.ProbeOhneTressfx, HaarBartKopf.ProbeOhneStraehnen) = (false, false);
        HaarBartKopf.ProbeOhneHaut = true; // der Stand ohne Hautschicht, zum Vergleich
        foreach (var bart in new[] { "mensch_vollbart", "mensch_kurzbart", "schnurrbart", "kinnbart" })
        {
            await BuesteZeigen("mensch_m2", "m04", bart);
            Knipsen($"{ordner}/bart_{bart}_vorher.png");
        }
        HaarBartKopf.ProbeOhneHaut = false;

        // Versehrtenprobe: alter Kopf mit Augenklappe, neuer mit Beinverband; der alte darf den Verband nie tragen
        _stadt.LichtUhrVorgeben(12);
        var vorher = Stadtansicht.VersehrungsProbe;
        try
        {
            Stadtansicht.VersehrungsProbe = Versehrungsdarstellung.Bildprobe("klappe", null);
            await BuesteZeigen("mensch_m1", "m01", "");
            Knipsen($"{ordner}/versehrt_0_alt.png");
            Stadtansicht.VersehrungsProbe = Versehrungsdarstellung.Bildprobe("bruch", null);
            PortraetAnzeige.Probe = ("mensch_w1", "f03", "");
            _ladePortraet.NeuBauen();
            for (var i = 1; i <= 3; i++)
            {
                await Bild();
                Knipsen($"{ordner}/versehrt_{i}_{(_ladePortraet.BuesteLaedt ? "baut" : "steht")}.png");
            }
            await BuesteZeigen("mensch_w1", "f03", "");
            Knipsen($"{ordner}/versehrt_9_neu.png");
        }
        finally { Stadtansicht.VersehrungsProbe = vorher; }
    }

    /// <summary>Wünsche des Nutzers vom 27.12.2026 in Nahaufnahme: die Bartformen mittags und nachts, die Tonsur rundum.</summary>
    private async Task Wuensche(string ordner)
    {
        KopfVorschau.ProbeFlamme = 3.0;
        KopfVorschau Modell() => _ladePortraet.FindChildren("*", "", true, false).OfType<KopfVorschau>().Last(k => !k.IsQueuedForDeletion());
        async Task Nah(string name, float gier, float neigung, float cm, float mitte)
        {
            Modell().ProbeNah(gier, neigung, cm, mitte);
            await Warten(1);
            Knipsen($"{ordner}/{name}.png");
        }
        _stadt.LichtUhrVorgeben(12);
        foreach (var kopf in new[] { "mensch_m1", "mensch_m3" })
        {
            await BuesteZeigen(kopf, "m08", "");
            Knipsen($"{ordner}/{kopf}_tonsur.png");
            await Nah($"{kopf}_tonsur_vorn", 0, 0, 24, 4);
            await Nah($"{kopf}_tonsur_seite", 80, 0, 24, 4);
            await Nah($"{kopf}_tonsur_oben", 25, 40, 24, 4);
            await Nah($"{kopf}_tonsur_hinten", 180, 0, 24, 4);
        }
        foreach (var (kopf, frisur, baerte) in new[] { ("mensch_m2", "m01", "schnurrbart kinnbart bartzopf gabelbart mensch_vollbart mensch_kurzbart kurzbart9"), ("halbling_m1", "hm05", "halbling_kurzbart"),
            ("zwerg_m1", "zm09", "bartzopf gabelbart"), ("zwerg_w1", "zw01", "zwergin_kurz") })
            foreach (var bart in baerte.Split(' '))
            {
                _stadt.LichtUhrVorgeben(12);
                await BuesteZeigen(kopf, frisur, bart);
                await Nah($"{kopf}_{bart}_nah", 0, 0, 15, -4);
                await Nah($"{kopf}_{bart}_seite", 50, 0, 15, -4);
                _stadt.LichtUhrVorgeben(23);
                await Warten(2);
                await Nah($"{kopf}_{bart}_nacht", 0, 0, 15, -4);
            }
    }

    /// <summary>Oberkopf von vorn, schräg oben und seitlich für die Frisuren mit ehemals breitem Scheitel und für die Locken der Halblinge.</summary>
    private async Task Oberkopf(string ordner)
    {
        KopfVorschau.ProbeFlamme = 3.0;
        foreach (var form in "em04 em07 em08 em10 ew03 ew08 ew09 zw06 zw08 hm01 hm03 hm05 hm08 hw10".Split(' '))
        {
            var kopf = (form[0] switch { 'e' => "elb_", 'z' => "zwerg_", _ => "halbling_" }) + form[1] + "1";
            _stadt.LichtUhrVorgeben(12);
            await BuesteZeigen(kopf, form, "");
            Knipsen($"{ordner}/{form}_leiste.png");
            var modell = _ladePortraet.FindChildren("*", "", true, false).OfType<KopfVorschau>().Last(k => !k.IsQueuedForDeletion());
            foreach (var (name, gier, neigung, stunde) in new[] { ("vorn", 0f, 0f, 12), ("oben", 25f, 40f, 12), ("seite", 80f, 0f, 12), ("nacht", 20f, 10f, 23) })
            {
                _stadt.LichtUhrVorgeben(stunde);
                await Warten(1);
                modell.ProbeNah(gier, neigung, 26, 3);
                await Warten(1);
                Knipsen($"{ordner}/{form}_{name}.png");
            }
        }
    }

    /// <summary>Goldring des bewegten 41d: Lage der Kette stehend und beim Kopfdrehen, dazu Bilder.</summary>
    private async Task Zopfring(string ordner)
    {
        KopfVorschau.ProbePose = new KopfPose();
        try
        {
            await BuesteZeigen("zwerg_m1", "zm09", "zwerg_vollbart_41d");
            var modell = _ladePortraet.FindChildren("*", "", true, false).OfType<KopfVorschau>().Last(k => !k.IsQueuedForDeletion());
            modell.ProbeGross(1200);
            _stadt.LichtUhrVorgeben(12);
            void Foto(string name)
            {
                GD.Print($"[portraetprobe] {name}: {modell.Bart?.ZopfMessen()}");
                using var bild = modell.Bild.GetImage();
                bild.SavePng($"{ordner}/{name}.png");
            }
            modell.ProbeNah(0, 0, 40, -11);
            await Warten(3);
            Foto("ruhe");
            for (int i = 1; i <= 100; i++)
            {
                modell.ProbeNah(40 * MathF.Sin(i * .1f), 6 * MathF.Sin(i * .17f), 40, -11);
                await Bild();
                if (i % 20 == 0) Foto($"dreh_{i:000}");
            }
            modell.ProbeNah(0, 0, 40, -11);
            for (int i = 0; i < 4; i++) { await Warten(1); Foto($"danach_{i}"); }
            modell.ProbeNah(0, 15, 40, -11);
            await Warten(3);
            Foto("genickt");
        }
        finally { KopfVorschau.ProbePose = null; }
    }

    /// <summary>Bärte in Bewegung: Lächeln, offener Kiefer und Gesichtsregler am Anschlag. Dazu die Kosten je Bild.</summary>
    private async Task BartMimikProbe(string ordner)
    {
        KopfVorschau.ProbeFlamme = 3.0;
        KopfVorschau Modell() => _ladePortraet.FindChildren("*", "", true, false).OfType<KopfVorschau>().Last(k => !k.IsQueuedForDeletion());
        async Task Nah(string name, float gier)
        {
            Modell().ProbeNah(gier, 0, 15, -4);
            await Warten(1);
            Knipsen($"{ordner}/{name}.png");
        }
        try
        {
            foreach (var (kopf, frisur, baerte) in new[] { ("mensch_m2", "m01", "kurzbart9 bartzopf gabelbart zwerg_vollbart_41d mensch_vollbart mensch_kurzbart schnurrbart kinnbart"),
                ("halbling_m1", "hm05", "halbling_kurzbart halbling_koteletten"), ("zwerg_m1", "zm09", "bartzopf"), ("zwerg_w1", "zw01", "zwergin_kurz zwergin_flaum zwergin_paar zwergin_lang") })
                foreach (var bart in baerte.Split(' '))
                {
                    var name = $"{kopf}_{bart}";
                    _stadt.LichtUhrVorgeben(12);
                    KopfVorschau.ProbePose = new KopfPose();
                    await BuesteZeigen(kopf, frisur, bart);
                    await Nah($"{name}_nah", 0);
                    await Nah($"{name}_seite", 50);
                    KopfVorschau.ProbePose = new KopfPose(Laecheln: .8f, Wange: .3f);
                    await Nah($"{name}_laecheln_seite", 50);
                    await Nah($"{name}_laecheln", 0);
                    KopfVorschau.ProbePose = new KopfPose(Kiefer: .15f, Lippen: .15f);
                    await Nah($"{name}_kiefer", 0);
                    KopfVorschau.ProbePose = new KopfPose();
                    Modell().FormSetzen(["GR_kinn_laenge", "GR_mund_breite"], 1);
                    Modell().FormSetzen(["GR_mund_hoehe"], -1);
                    await Nah($"{name}_regler", 0);
                    GD.Print($"[portraetprobe] {name}: {Modell().Bart?.MimikMessen()}");
                    _stadt.LichtUhrVorgeben(23);
                    Modell().FormSetzen(["GR_kinn_laenge", "GR_mund_breite", "GR_mund_hoehe"], 0);
                    await Warten(2);
                    await Nah($"{name}_nacht", 0);
                }
        }
        finally { KopfVorschau.ProbePose = null; }
    }

    /// <summary>Große Aufnahmen für den Vergleich mit den abgenommenen Werkstattbildern: gleicher Ausschnitt, gleiche Haarfarbe.</summary>
    private async Task BartVergleich(string ordner)
    {
        KopfVorschau.ProbeFlamme = 3.0;
        KopfVorschau.ProbePose = new KopfPose();
        try
        {
            foreach (var (kopf, frisur, bart, farbe, cm, mitte) in new[]
            {
                ("mensch_m1", "m01", "mensch_vollbart", new Color(.41f, .27f, .157f), 24f, -3f), ("mensch_m1", "m01", "mensch_kurzbart", new Color(.41f, .27f, .157f), 24f, -3f),
                ("zwerg_m1", "zm09", "bartzopf", new Color(.434f, .214f, .09f), 40f, -16f), ("zwerg_m1", "zm09", "gabelbart", new Color(.434f, .214f, .09f), 40f, -16f),
                ("zwerg_m1", "zm09", "zwerg_vollbart_41d", new Color(.434f, .214f, .09f), 40f, -11f), ("zwerg_m1", "zm09", "kurzbart9", new Color(.434f, .214f, .09f), 26f, -5f),
                ("mensch_m2", "m01", "zwerg_vollbart_41d", new Color(.434f, .214f, .09f), 40f, -11f),
                ("mensch_m2", "m01", "kurzbart9", new Color(.41f, .27f, .157f), 26f, -5f), ("mensch_m2", "m01", "schnurrbart", new Color(.41f, .27f, .157f), 24f, -3f), ("zwerg_w1", "zw01", "zwergin_flaum", new Color(.434f, .214f, .09f), 34f, -5f),
                ("zwerg_w1", "zw01", "zwergin_paar", new Color(.434f, .214f, .09f), 34f, -5f), ("zwerg_w1", "zw01", "zwergin_lang", new Color(.434f, .214f, .09f), 50f, -14f)
            })
            {
                PortraetAnzeige.ProbeHaar = farbe; // ergibt im Spiellicht denselben mittleren Ton wie das Werkstattbild
                await BuesteZeigen(kopf, frisur, bart);
                var modell = _ladePortraet.FindChildren("*", "", true, false).OfType<KopfVorschau>().Last(k => !k.IsQueuedForDeletion());
                modell.ProbeGross(1200);
                if (bart == "mensch_vollbart")
                {
                    modell.ProbeNah(0, 0, cm, mitte);
                    foreach (bool ohne in new[] { true, false, true, false })
                    {
                        HaarBartKopf.ProbeOhneBueschel = ohne;
                        await BuesteZeigen(kopf, frisur, bart);
                        modell = _ladePortraet.FindChildren("*", "", true, false).OfType<KopfVorschau>().Last(k => !k.IsQueuedForDeletion());
                        modell.ProbeGross(1200);
                        modell.ProbeNah(0, 0, cm, mitte);
                        RenderingServer.ViewportSetMeasureRenderTime(modell.Bildfenster, true);
                        await Warten(1);
                        double gpu = 0;
                        for (int i = 0; i < 100; i++) { await Bild(); gpu += RenderingServer.ViewportGetMeasuredRenderTimeGpu(modell.Bildfenster); }
                        GD.Print($"[portraetprobe] Vollbart {(ohne ? "ohne" : "mit")} Büschel: GPU {gpu / 100:0.00} ms");
                    }
                }
                foreach (var (zeit, stunde) in new[] { ("tag", 12), ("nacht", 23) })
                {
                    _stadt.LichtUhrVorgeben(stunde);
                    foreach (var (seite, gier) in new[] { ("vorn", 0f), ("schraeg", 45f) })
                    {
                        modell.ProbeNah(gier, 0, cm, mitte);
                        await Warten(2);
                        using var bild = modell.Bild.GetImage();
                        bild.SavePng($"{ordner}/{kopf}_{bart}_{seite}_{zeit}.png");
                    }
                }
            }
        }
        finally { (KopfVorschau.ProbePose, PortraetAnzeige.ProbeHaar, HaarBartKopf.ProbeOhneBueschel) = (null, null, false); }
    }

    /// <summary>Oberlippe groß: Schnurrbart in Ruhe, mit Lächeln und offenem Mund, bei Tag und Nacht; dazu jeder andere Bart mit Haar auf der Oberlippe.</summary>
    private async Task SchnurrbartProbe(string ordner)
    {
        KopfVorschau.ProbeFlamme = 3.0;
        var posen = new[] { ("ruhe", new KopfPose()), ("laecheln", new KopfPose(Laecheln: .8f, Wange: .3f)), ("offen", new KopfPose(Kiefer: .15f, Lippen: .15f)) };
        try
        {
            foreach (var (kopf, frisur, baerte) in new[]
            {
                ("mensch_m2", "m01", "schnurrbart mensch_vollbart mensch_kurzbart kurzbart9 bartzopf gabelbart zwerg_vollbart_41d"), ("mensch_m1", "m01", "schnurrbart"), ("mensch_m4", "m01", "schnurrbart"),
                ("halbling_m1", "hm01", "halbling_kurzbart"), ("zwerg_m1", "zm09", "kurzbart9 bartzopf"), ("zwerg_w1", "zw01", "zwergin_paar zwergin_lang")
            })
            foreach (var bart in baerte.Split(' '))
            {
                PortraetAnzeige.ProbeHaar = new Color(.41f, .27f, .157f);
                bool haupt = bart == "schnurrbart";
                foreach (var (pose, form) in posen)
                {
                    if (!haupt && pose != "ruhe") continue;
                    KopfVorschau.ProbePose = form;
                    await BuesteZeigen(kopf, frisur, bart);
                    var modell = _ladePortraet.FindChildren("*", "", true, false).OfType<KopfVorschau>().Last(k => !k.IsQueuedForDeletion());
                    modell.ProbeGross(1200);
                    foreach (var (zeit, stunde) in new[] { ("tag", 12), ("nacht", 23) })
                    {
                        if (!haupt && zeit == "nacht") continue;
                        _stadt.LichtUhrVorgeben(stunde);
                        foreach (var (seite, gier) in new[] { ("vorn", 0f), ("schraeg", 45f) })
                        {
                            modell.ProbeNah(gier, 0, haupt ? 14f : 16f, -2.5f);
                            await Warten(2);
                            using var bild = modell.Bild.GetImage();
                            bild.SavePng($"{ordner}/{kopf}_{bart}_{pose}_{seite}_{zeit}.png");
                        }
                    }
                }
            }
        }
        finally { (KopfVorschau.ProbePose, PortraetAnzeige.ProbeHaar) = (null, null); }
    }

    /// <summary>
    /// Alle Bartformen in Ruhe, die nicht für Menschen gebaut sind (mit, ohne Hautschicht und nur die Haut), dazu lange Frisuren anderer Völker und
    /// eine Büste, deren Körper sich nicht bauen lässt: Dann muss das gemalte Bild stehen.
    /// </summary>
    private async Task BartFormen(string ordner)
    {
        _stadt.LichtUhrVorgeben(12);
        async Task Zeigen(string kopf, string frisur, string bart, string name, bool nurHaut = false, bool ohneHaut = false)
        {
            (HaarBartKopf.ProbeOhneStraehnen, HaarBartKopf.ProbeOhneHaut) = (nurHaut, ohneHaut);
            await BuesteZeigen(kopf, frisur, bart);
            Knipsen($"{ordner}/{name}.png");
        }
        foreach (var bart in new[] { "kurzbart9", "zwerg_vollbart_41d", "bartzopf", "gabelbart", "zwergin_kurz", "halbling_kurzbart", "halbling_koteletten" })
        {
            await Zeigen("mensch_m2", "m01", bart, $"mensch_{bart}");
            await Zeigen("mensch_m2", "m01", bart, $"mensch_{bart}_haut", nurHaut: true);
            await Zeigen("mensch_m2", "m01", bart, $"mensch_{bart}_vorher", ohneHaut: true);
        }
        HaarBartKopf.ProbeOhneTressfx = true;
        foreach (var (kopf, frisur, bart) in new[] { ("halbling_m1", "hm05", "halbling_koteletten"), ("halbling_m1", "hm05", "halbling_kurzbart"), ("zwerg_m1", "zm09", "bartzopf"),
            ("zwerg_w1", "zw07", "zwergin_kurz"), ("zwerg_w1", "zw07", "zwergin_flaum"), ("zwerg_w1", "zw07", "zwergin_paar"), ("zwerg_w1", "zw07", "zwergin_lang") })
        {
            await Zeigen(kopf, frisur, bart, $"{kopf}_{bart}");
            await Zeigen(kopf, frisur, bart, $"{kopf}_{bart}_haut", nurHaut: true);
        }
        HaarBartKopf.ProbeOhneTressfx = false;
        foreach (var frisur in new[] { "f10", "zw07", "ew01", "ew02", "ew05", "ew10" }) await Zeigen("mensch_w1", frisur, "", $"frisur_{frisur}");
        foreach (var frisur in new[] { "zm05", "em02", "em03", "em05", "em06", "em09" }) await Zeigen("mensch_m1", frisur, "", $"frisur_{frisur}");
        KopfVorschau.ProbeKoerperFehlt = true;
        try { await Zeigen("mensch_m3", "m01", "", "ohne_koerper"); }
        finally { KopfVorschau.ProbeKoerperFehlt = false; }
        await Zeigen("mensch_m3", "m01", "", "mit_koerper");
    }

    /// <summary>Die vier Tageszeiten für Mann, Frau und Mann mit Bart, dazu der Zwergenbart nachts mit und ohne Kerzenschatten.</summary>
    private async Task BartZeiten(string ordner)
    {
        foreach (var (stamm, kopf, frisur, bart) in new[] { ("mann", "mensch_m1", "m01", ""), ("frau", "mensch_w1", "f03", ""), ("bart", "mensch_m2", "m04", "mensch_vollbart") })
        {
            await BuesteZeigen(kopf, frisur, bart);
            foreach (var (name, stunde) in Probezeiten)
            {
                _stadt.LichtUhrVorgeben(stunde);
                await Warten(1);
                Knipsen($"{ordner}/{stamm}_{name}.png");
            }
        }
        _stadt.LichtUhrVorgeben(22);
        KopfVorschau.ProbeFlamme = 1;
        foreach (var schatten in new[] { true, false })
        {
            KopfVorschau.ProbeOhneSchatten = !schatten;
            await BuesteZeigen("zwerg_m1", KopfVorschau.FormFuer("zwerg_m", 100), "zwerg_vollbart_41d");
            Knipsen($"{ordner}/zwerg_{(schatten ? "mit" : "ohne")}schatten.png");
        }
    }

    private async Task ErbfallProbe(string ordner)
    {
        var alt = _simulation.Wirtschaft!.Familien.Von(_spieler!)!.Oberhaupt;
        Knipsen($"{ordner}/erbfall_0_vorher.png", leiste: true);
        _simulation.EntwicklerErlaubt = true;
        if (_simulation.Wirtschaft.Familien.Von(_spieler!)!.Ehepartner is null)
            GD.Print($"[portraetprobe] Heirat: {_simulation.Bote.SofortAusfuehren(_spieler!, new EntwicklerHeirat(null, null)).Meldung}");
        GD.Print($"[portraetprobe] Tod: {_simulation.Bote.SofortAusfuehren(_spieler!, new EntwicklerTod(alt.Nummer)).Meldung}");
        var anfang = Time.GetTicksMsec();
        while (_simulation.Wirtschaft.Familien.Von(_spieler!)!.Oberhaupt == alt && Time.GetTicksMsec() - anfang < 20000) await Bild();
        for (var i = 1; i <= 25; i++)
        {
            await Bild();
            Knipsen($"{ordner}/erbfall_{i:D2}_{(_ladePortraet.BuesteLaedt ? "baut" : "steht")}.png");
        }
        await Warten(2);
        Knipsen($"{ordner}/erbfall_99_nachher.png", leiste: true);
        GD.Print($"[portraetprobe] Erbfall {alt.Vorname} -> {_simulation.Wirtschaft.Familien.Von(_spieler!)!.Oberhaupt.Vorname}, Büste lädt: {_ladePortraet.BuesteLaedt}");
    }
}
