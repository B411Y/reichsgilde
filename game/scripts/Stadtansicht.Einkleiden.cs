using System.Diagnostics;
using Godot;
using Reichsgilde.Core.Dynastie;

namespace Reichsgilde;

// Neue Passanten einkleiden, ohne dass das Bild stockt (23.12.2026). Drei Teile, zum Vergleichen einzeln mit --einkleiden=<Liste> (0 = alle aus):
//   laden      die gesunden Gänge der Menschen backen hinter dem Ladebild statt bei der ersten Figur im Spiel
//   fern       ferne Figuren sind nur eine Instanz der gebackenen Fassung, ohne Skelett und eigene Kleider
//   schlange   höchstens ein Nahkörper je Bild, der nächste zuerst; bis dahin steht die gebackene Fassung. Dazu backt ein Kleidersatz im laufenden Spiel
//              nur in kleinen Schritten (KleidungSchritt); bis er fertig ist, bleibt das Arbeitsmodell
// Fertige Sätze liegen auf der Platte (Stadtansicht.Kleiderablage.cs) und werden beim nächsten Start nur gelesen.
public partial class Stadtansicht
{
    private static readonly string[]? EinkleidenOption = Wasserarten.Startoption("einkleiden")?.Split(',');
    private static bool EinkleidenAn(string teil) => EinkleidenOption is null || EinkleidenOption.Contains(teil) || EinkleidenOption.Contains("pruefen") || EinkleidenOption.Contains("pruefen-alle");
    private static readonly bool EinkleidenLaden = EinkleidenAn("laden"), EinkleidenFern = EinkleidenAn("fern"), EinkleidenSchlange = EinkleidenAn("schlange");
    private static readonly bool EinkleidenMessen = EinkleidenOption is not null || Wasserarten.Startoption("messung") is not null;

    /// <summary>Wovon eine gebackene Kleidung abhängt. Je Hinkseite eine eigene Kleiderbahn (Nummer 3–5 links, 6–8 rechts).</summary>
    private readonly record struct Satzwahl(int Art, int Gang, Koerperseite? Hinkt, bool Barett)
    {
        public Koerperdaten Koerper => Koerperarten[Art]!;
        public int Nummer => Gang + (Hinkt switch { Koerperseite.Links => 3, Koerperseite.Rechts => 6, _ => 0 });
        public override string ToString() => $"{Koerper.Datei} Gang {Nummer}{(Barett ? " mit Barett" : "")}";
    }

    /// <summary>Eine fertige gebackene Kleidung. Entsteht erst, wenn beide Texturen hochgeladen sind und auch Gangclip und Oberteil für den Nahkörper bereitliegen.</summary>
    private sealed class Kleidersatz
    {
        public required KleiderVat Vat { get; init; }
        public required double Dauer { get; init; }
        /// <summary>Wo die rechte Hand in Gang und Stand ist, für die Laterne an der gebackenen Fassung.</summary>
        public Handbahn Hand { get; set; } = null!;
    }

    /// <summary>Eine Arbeit in Schritten samt ihrer Zeiten fürs Protokoll.</summary>
    private sealed class Kleiderauftrag
    {
        public required string Name { get; set; }
        public Satzwahl? Satz { get; init; }
        public IEnumerator<string> Lauf { get; set; } = null!;
        public string Herkunft { get; set; } = "gerechnet";
        public int Schritte { get; set; }
        /// <summary>Rechenzeit und längster Schritt, hinter dem Ladebild und im Spiel getrennt.</summary>
        public (double Ms, double Laengster, string Schritt) Ladebild, Spiel;
        /// <summary>Einzelschritte über 15 ms, nur fürs Protokoll.</summary>
        public List<string> Grosse { get; } = new();
    }

    private readonly Dictionary<Satzwahl, Kleidersatz> _kleider = new();
    private readonly Fehlversuche<Satzwahl> _fehlversuche = new();
    private readonly Kleidungsreihe<Satzwahl> _kleidungsreihe = new();
    private Kleiderauftrag? _kleidungLaeuft;

    // Zähler für die Messzeile. Statisch wie FigurBewegen, es gibt nur eine Stadt.
    private static int _nahGebaut, _nahImBild, _nahHoechstens, _fernGebaut, _gebacken, _gelesen;
    private static double _nahMs, _nahMsHoechstens, _backMs;
    private double _einkleidenUhr;

    // ── Nahkörper ──

    private static readonly HashSet<Figur> _nahWuensche = new();

    private static void NahkoerperWuenschen(Figur f) => _nahWuensche.Add(f);

    private static void NahkoerperBauen(Figur f)
    {
        var uhr = Stopwatch.StartNew();
        f.Koerper = f.KoerperBauen!();
        f.Koerper.Modell.Visible = false; // KoerperStellen zeigt ihn mit seiner ersten Pose
        double ms = uhr.Elapsed.TotalMilliseconds;
        _nahGebaut++;
        _nahHoechstens = Math.Max(_nahHoechstens, ++_nahImBild);
        _nahMs += ms;
        _nahMsHoechstens = Math.Max(_nahMsHoechstens, ms);
    }

    /// <summary>
    /// Einmal am Anfang jedes Bilds: von den Figuren, die im letzten Bild einen Nahkörper wollten, bekommt ihn die nächste. Wer ihn schon
    /// braucht, geht vor denen, die sich der Grenze erst nähern. Wer noch wartet, meldet sich im selben Bild wieder.
    /// </summary>
    private void NahkoerperZuteilen()
    {
        _nahImBild = 0;
        if (_nahWuensche.Count > 0)
        {
            Figur? naechste = null, wartet = null;
            static bool Naeher(Figur f, Figur? als) => als is null || (f.NahBald, f.Achsabstand, f.Nummer).CompareTo((als.NahBald, als.Achsabstand, als.Nummer)) < 0;
            foreach (var f in _nahWuensche)
            {
                if (f.Koerper is not null || f.KoerperBauen is null || !IsInstanceValid(f.Modell) || !f.Modell.IsInsideTree()) continue;
                if (KleidungBereit(f)) { if (Naeher(f, naechste)) naechste = f; }
                else if (Stadtgewand(f) && Naeher(f, wartet)) wartet = f;
            }
            if (wartet is not null) _kleidungsreihe.Vorziehen(SatzVon(wartet)); // die nächste Figur bekommt ihre Kleidung zuerst
            _nahWuensche.Clear();
            if (naechste is not null) NahkoerperBauen(naechste);
        }
        EinkleidenMelden();
    }

    /// <summary>Ein Wunsch gilt nur, solange die Figur ihre Stadtkleidung auch trägt: Wechselt sie inzwischen zur Arbeit, verfällt er (Kleidungsregel.DarfNah).</summary>
    private static bool KleidungBereit(Figur f)
    {
        bool traegt = Stadtgewand(f);
        return Kleidungsregel.DarfNah(FigurenLod.Gewand(f.ProbeArt) is not null, traegt, traegt && (f.Fernleib ??= f.FernBauen!(true)) is not null);
    }

    /// <summary>Welchen Kleidersatz diese Figur trägt. Das Barett hat eine eigene Topologie und deshalb eine eigene VAT.</summary>
    private Satzwahl SatzVon(Figur f) => new(f.ProbeArt, f.Gang, f.Hinkt, _probeTrachten.TryGetValue(f, out var tracht) && tracht.Stadtbarett);

    // ── Gebackene Fassung ──

    private static bool KopfFrei(string frisur, HaarRuhe.Schnitt schnitt) => schnitt == HaarRuhe.Schnitt.Frei && frisur.Length > 0;

    /// <summary>
    /// Der Fernkörper einer Figur. Fehlt die gebackene Kleidung ihres Gangs noch, entsteht sie mit <paramref name="inSchritten"/> in den nächsten
    /// Bildern (bis dahin null), sonst hier in einem Zug.
    /// </summary>
    private Fernkoerper? FernkoerperAnlegen(Figur f, Koerperdaten art, string frisur, HaarRuhe.Schnitt schnitt, string? bartnetz, Color bartton, bool inSchritten)
    {
        if (KleidungHolen(SatzVon(f), inSchritten) is not { } satz) return null;
        var fern = satz.Vat.Instanz(f.Modell.GetParent<Node3D>(), KleiderKatalog.Wahl(f.Nummer, Streuung));
        fern.CastShadow = f.Teile[0].CastShadow;
        fern.MaterialOverlay = f.Teile[0].MaterialOverlay;
        fern.SetInstanceShaderParameter("kopf_frei", KopfFrei(frisur, schnitt));
        f.Teile.Add(fern);
        Node3D? bart = null;
        if (FigurenBaukasten.Nahbart(f.ProbeArt, bartnetz) is { } form)
        {
            fern.AddChild(bart = new Node3D { Name = "Barthalter" });
            var lage = HaarSitze[f.ProbeArt].Lage(true);
            if (f.ProbeArt == 4) ZwergenbartAnlegen(f, bart, lage, form, bartton);
            else ZwerginnenbartAnlegen(f, bart, lage, form, bartton);
        }
        _fernGebaut++;
        return new Fernkoerper
        {
            Satz = satz, Fern = fern, Bart = bart, Dauer = satz.Dauer, Phase = f.Phase / f.Dauer * satz.Dauer,
            Arbeit = f.Modell.GetChildren().Where(n => n != f.Koerper?.Modell).SelectMany(n => n is Skeleton3D s ? [s] : n.FindChildren("*", nameof(Skeleton3D), true, false).OfType<Skeleton3D>()).First(),
        };
    }

    /// <summary>Spielt den Gang dieser Figur am Stadtkörper ein und gibt Dauer und Standhaltung zurück. Danach steht der Spieler auf diesem Gang.</summary>
    private (double Dauer, Transform3D[] Stand) GangEinrichten(Skeleton3D skelett, AnimationPlayer spieler, Koerperdaten art, int probeArt, int gang, Koerperseite? hinkt)
    {
        var aus = new Ergebnis<(double, Transform3D[])>();
        GangSchritte(skelett, spieler, art, probeArt, gang, hinkt, _gangbau, aus).Durchlaufen();
        return aus.Wert;
    }

    // Geht in die Ablage der Kleidung ein: bei Änderung KleiderAblage.Fassung erhöhen.
    private IEnumerable<string> GangSchritte(Skeleton3D skelett, AnimationPlayer spieler, Koerperdaten art, int probeArt, int gang, Koerperseite? hinkt, PassantenGangBau gangbau,
        Ergebnis<(double Dauer, Transform3D[] Stand)> aus)
    {
        spieler.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
        var gesund = spieler.GetAnimation(art.Gang);
        gesund.LoopMode = Animation.LoopModeEnum.Linear;
        spieler.Play(art.Gang);
        var stand = _standposen.GetValueOrDefault(art.Datei) ?? Standpose(skelett, spieler, gesund.Length, KleidmassFuer(art.Datei));
        yield return "Standhaltung";
        var name = new Ergebnis<string>();
        foreach (var schritt in hinkt is { } bein
            ? gangbau.HinkenSchritte(skelett, spieler, probeArt, gang, bein == Koerperseite.Links, name)
            : gangbau.EinrichtenSchritte(skelett, spieler, probeArt, gang, name)) yield return schritt;
        if (hinkt is { } lahm && VersehrungsProbe is not null)
        {
            var messung = new Ergebnis<string>();
            foreach (var schritt in PassantenGangBau.HinkenMessenSchritte(skelett, spieler.GetAnimation(name.Wert), probeArt, gang, lahm == Koerperseite.Links, 1, messung)) yield return schritt;
            GD.Print($"[hinkgang] Stadtkörper {art.Datei}: {messung.Wert}");
        }
        spieler.Play(name.Wert);
        _standposen.TryAdd(art.Datei, stand); // erst nach dem ganzen Gang, ein Abbruch hinterlässt nichts
        aus.Wert = (spieler.GetAnimation(name.Wert).Length, stand);
    }

    /// <summary>Eine verborgene Figur nur zum Backen. Sie teilt mit den sichtbaren nichts, was sich ändert, und zählt nirgends mit.</summary>
    private (Node3D Modell, Skeleton3D Skelett, AnimationPlayer Spieler, MeshInstance3D Rumpf, Texture2D[] Hautbilder) Backfigur(Koerperdaten art)
    {
        var modell = Modell($"figuren/koerper/{art.Datei}")!.Instantiate<Node3D>();
        try
        {
            modell.Visible = false;
            var teile = modell.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>().ToArray();
            var skelett = modell.FindChildren("*", nameof(Skeleton3D), true, false).OfType<Skeleton3D>().Single();
            var rumpf = teile.Single(t => t.FindBlendShapeByName("Achsel_l") >= 0);
            teile = [.. teile, .. Handansatz.Setzen(skelett, art.Datei, rumpf)?.Teile ?? []];
            // Noch ohne Kleider: Die Reihenfolge der Bilder hängt nur an der Modelldatei, die Ablage nennt sie nach ihrer Nummer
            var bilder = teile.SelectMany(t => Enumerable.Range(0, t.Mesh.GetSurfaceCount()).Select(i => (t.GetActiveMaterial(i) as BaseMaterial3D)?.AlbedoTexture
                ?? (t.GetActiveMaterial(i) as ShaderMaterial)?.GetShaderParameter("haut").As<Texture2D>())).OfType<Texture2D>().ToArray();
            modell.AddChild(new Achselsteuerung { Skelett = skelett, Koerper = rumpf, Mitlaufen = false });
            var spieler = modell.FindChildren("*", nameof(AnimationPlayer), true, false).OfType<AnimationPlayer>().Single();
            spieler.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual; // zwischen den Schritten steht sie still
            AddChild(modell);
            return (modell, skelett, spieler, rumpf, bilder);
        }
        catch
        {
            modell.Free(); // sonst bliebe sie verwaist, wenn dem Modell etwas fehlt
            throw;
        }
    }

    /// <summary>
    /// Die gebackene Kleidung zu Körper, Gang, Hinkseite und Barett, je Satz einmal. Fehlt sie, kommt sie mit <paramref name="inSchritten"/> in die
    /// Warteschlange (null), sonst entsteht sie jetzt in einem Zug.
    /// </summary>
    private Kleidersatz? KleidungHolen(Satzwahl wahl, bool inSchritten)
    {
        if (_kleider.TryGetValue(wahl, out var fertig)) return fertig;
        if (!inSchritten || !EinkleidenSchlange) return KleidungSofort(wahl);
        if (!_fehlversuche.Aufgegeben(wahl) && _kleidungLaeuft?.Satz != wahl) _kleidungsreihe.Anfordern(wahl, dringend: true);
        return null;
    }

    private Kleiderauftrag KleidungBeginnen(Satzwahl wahl)
    {
        var auftrag = new Kleiderauftrag { Name = wahl.ToString(), Satz = wahl };
        auftrag.Lauf = KleidungBauen(wahl, auftrag).GetEnumerator();
        return auftrag;
    }

    /// <summary>In einem Zug. Entsteht derselbe Satz gerade in Schritten, wird er zu Ende gebracht statt ein zweites Mal gerechnet.</summary>
    private Kleidersatz KleidungSofort(Satzwahl wahl)
    {
        var laeuft = _kleidungLaeuft?.Satz == wahl;
        var auftrag = laeuft ? _kleidungLaeuft! : KleidungBeginnen(wahl);
        _kleidungsreihe.Entfernen(wahl);
        try { while (AuftragSchritt(auftrag)) { } }
        finally { if (laeuft) _kleidungLaeuft = null; }
        return _kleider[wahl];
    }

    /// <summary>Wartet noch ein Satz oder eine Kleiderdatei, oder entsteht gerade ein Satz?</summary>
    private bool KleidungOffen => _kleiderdateien.Count > 0 || _kleidungLaeuft is not null || _kleidungsreihe.Anzahl > 0;

    /// <summary>Ein Schritt weiter an der Kleidung (aus dem gemeinsamen Zeitbudget in ProbeNachbacken).</summary>
    private void KleidungSchritt()
    {
        if (_kleidungLaeuft is null)
        {
            if (!_kleidungsreihe.Naechster(out var wahl) || _kleider.ContainsKey(wahl) || _fehlversuche.Aufgegeben(wahl)) return;
            _kleidungLaeuft = KleidungBeginnen(wahl);
        }
        var auftrag = _kleidungLaeuft;
        try { if (!AuftragSchritt(auftrag)) _kleidungLaeuft = null; }
        catch (Exception fehler)
        {
            _kleidungLaeuft = null;
            KleidungGescheitert(auftrag.Satz!.Value, fehler);
        }
    }

    /// <summary>Einmal versucht es der Satz noch, ganz hinten und ohne die Datei. Scheitert er wieder, bleiben seine Figuren am Arbeitsmodell.</summary>
    private void KleidungGescheitert(Satzwahl wahl, Exception fehler)
    {
        if (_fehlversuche.Nochmal(wahl))
        {
            GD.PushWarning($"[einkleiden] {wahl} gescheitert, ein zweiter Versuch folgt: {fehler}");
            _kleidungsreihe.Anfordern(wahl, dringend: false);
        }
        else StoerungMelden("Stadtkleidung", fehler);
    }

    /// <summary>Ein Schritt mit Zeitmessung; false nach dem letzten, dann steht die Zeile im Protokoll.</summary>
    private bool AuftragSchritt(Kleiderauftrag a)
    {
        var uhr = Stopwatch.GetTimestamp();
        bool weiter = false;
        try { weiter = a.Lauf.MoveNext(); }
        finally { if (!weiter) a.Lauf.Dispose(); }
        double ms = Stopwatch.GetElapsedTime(uhr).TotalMilliseconds;
        ref var zeit = ref _ruht ? ref a.Ladebild : ref a.Spiel;
        zeit = ms > zeit.Laengster ? (zeit.Ms + ms, ms, weiter ? a.Lauf.Current : "Abschluss") : (zeit.Ms + ms, zeit.Laengster, zeit.Schritt);
        a.Schritte++;
        if (ms > 15) a.Grosse.Add($"{(weiter ? a.Lauf.Current : "Abschluss")} {ms:F0}");
        if (weiter) return true;
        if (a.Satz is not null) _backMs += a.Ladebild.Ms + a.Spiel.Ms;
        static string Zeit(string wo, (double Ms, double Laengster, string Schritt) z) => z.Ms > 0 ? $", {wo} {z.Ms:F0} ms, längster Schritt {z.Laengster:F1} ms ({z.Schritt})" : "";
        GD.Print($"[einkleiden] {a.Herkunft} {a.Name}: {a.Ladebild.Ms + a.Spiel.Ms:F0} ms in {a.Schritte} Schritten{Zeit("hinter dem Ladebild", a.Ladebild)}{Zeit("IM SPIEL", a.Spiel)}{(a.Grosse.Count > 0 ? $", über 15 ms: {string.Join(", ", a.Grosse)}" : "")}");
        return false;
    }

    // Körper (und Barett), deren Oberteil, Kopfschnitt und Stoffe schon einmal entstanden sind
    private readonly HashSet<(int Art, bool Barett)> _angezogen = new();

    /// <summary>
    /// Ein Kleidersatz in Schritten: von der Platte lesen oder an einer verborgenen Figur rechnen. Sichtbar wird er erst fertig (<c>_kleider</c>), auf die
    /// Platte kommt nur ein ganz gerechneter. Wird abgebrochen (Partie zu Ende), gibt der Block „finally“ die Figur frei, sonst bleibt nichts zurück.
    /// Auch nach dem Lesen entstehen Gangclip und Oberteil hier, erst danach gilt er: Sonst baute sie der erste Nahkörper in einem Zug.
    /// </summary>
    private IEnumerable<string> KleidungBauen(Satzwahl wahl, Kleiderauftrag auftrag)
    {
        var art = wahl.Koerper;
        var mass = KleidmassFuer(art.Datei);
        var gewand = FigurenLod.Gewand(wahl.Art)!;
        if (!KoerperDa(art)) // das Protokoll nennt die fehlende Datei schon
        {
            _fehlversuche.Aufgeben(wahl);
            yield break;
        }
        var gelesen = new Ergebnis<byte[][]?>();
        if (!_fehlversuche.Schon(wahl))
            foreach (var schritt in KleidungLesen(wahl, gelesen)) yield return schritt;
        var figur = Backfigur(art);
        try
        {
            yield return "Backfigur";
            Kleidersatz? satz = null;
            var abzug = new Ergebnis<byte[][]?>();
            if (gelesen.Wert is { } bloecke && KleiderAblage.MasseLesen(bloecke) is { } masse && KleiderVat.SchichtenPassen(bloecke, figur.Hautbilder.Length))
            {
                var vat = new KleiderVat(new Vector3[masse.Bilder][]);
                foreach (var schritt in vat.Uebernehmen(bloecke, figur.Hautbilder, gewand, mass)) yield return schritt;
                foreach (var schritt in vat.Hochladen()) yield return schritt;
                auftrag.Herkunft = "gelesen";
                satz = new Kleidersatz { Vat = vat, Dauer = masse.Dauer };
            }
            bool rechnen = satz is null, pruefen = !rechnen && EinkleidenPruefen;
            var gang = new Ergebnis<(double Dauer, Transform3D[] Stand)>();
            foreach (var schritt in GangSchritte(figur.Skelett, figur.Spieler, art, wahl.Art, wahl.Gang, wahl.Hinkt, _gangbau, gang)) yield return schritt;
            if (rechnen || pruefen || !_angezogen.Contains((wahl.Art, wahl.Barett)))
            {
                var traeger = new KleiderTraeger(figur.Modell, figur.Skelett, gewand, mass, default);
                foreach (var schritt in traeger.Anziehen(figur.Rumpf, gewand, wahl.Barett, false)) yield return schritt;
                _angezogen.Add((wahl.Art, wahl.Barett));
                if (rechnen || pruefen)
                {
                    foreach (var schritt in traeger.Backen(figur.Spieler, gang.Wert.Dauer, gang.Wert.Stand, gewand)) yield return schritt;
                    if (ProbeCacheAn)
                        foreach (var schritt in traeger.Vat.AbzugSchritte(figur.Hautbilder, gang.Wert.Dauer, abzug)) yield return schritt;
                }
                if (pruefen)
                    GD.Print($"[einkleiden] Prüfung {wahl}, gelesen gegen gerechnet: {(BloeckeGleich(gelesen.Wert!, abzug.Wert) ? "gleich" : "UNGLEICH")}, {traeger.Vat.Summen()}");
                if (rechnen)
                {
                    foreach (var schritt in traeger.Vat.Hochladen()) yield return schritt;
                    satz = new Kleidersatz { Vat = traeger.Vat, Dauer = gang.Wert.Dauer };
                }
            }
            satz!.Hand = new Handbahn(figur.Skelett, figur.Spieler.GetAnimation(figur.Spieler.AssignedAnimation), HandAbstand(ProbeVolkVon(wahl.Art)), gang.Wert.Stand, mass.Armwinkel);
            _kleider[wahl] = satz;
            if (rechnen) _gebacken++;
            else _gelesen++;
            if (rechnen && abzug.Wert is { } fertig) KleidungVormerken(wahl, fertig);
        }
        finally { if (IsInstanceValid(figur.Modell)) figur.Modell.QueueFree(); }
    }

    // Prüflauf --einkleiden=pruefen: Der erste Nahkörper je Satz backt noch einmal auf dem alten Weg, an der Figur selbst mit Haar und Bart.
    // Beide Texturen müssen Byte für Byte gleich sein.
    private static readonly bool EinkleidenPruefen = EinkleidenOption?.Contains("pruefen") == true;
    private readonly HashSet<KleiderVat> _kleidungGeprueft = new();

    private bool KleidungPruefen(KleiderVat vat) => EinkleidenPruefen && _kleidungGeprueft.Add(vat);

    private void KleidungVergleichen(KleiderVat neu, KleiderVat alt, string name)
    {
        if (ReferenceEquals(neu, alt)) return;
        string Summe(KleiderVat vat)
        {
            var probe = vat.Instanz(this);
            var stoff = (ShaderMaterial)probe.Mesh.SurfaceGetMaterial(0);
            var summen = new[] { "lage", "richtung" }.Select(n =>
            {
                var daten = ((Texture2D)stoff.GetShaderParameter(n).AsGodotObject()).GetImage().GetData();
                return $"{n} {daten.Length} Bytes {Convert.ToHexString(System.Security.Cryptography.MD5.HashData(daten))[..12]}";
            }).ToArray();
            RemoveChild(probe);
            probe.QueueFree();
            return string.Join(", ", summen);
        }
        var (hier, dort) = (Summe(neu), Summe(alt));
        GD.Print($"[einkleiden] Prüfung {name}: {(hier == dort ? "gleich" : "UNGLEICH, alter Weg " + dort)}, {hier}");
    }

    private bool _ruht;

    /// <summary>
    /// Hinter dem Ladebild: die gesunden Gänge der Menschen, ein Satz je Schritt. Mit Barett nur, wenn die Stadt eines trägt. Hinkende, Elben und
    /// Halblinginnen entstehen in Schritten (KoerperAnfordern, KleidungSchritt).
    /// </summary>
    public IEnumerable<float> KleidungVorbacken()
    {
        if (!ProbeAktiv) yield break;
        AblageAufraeumenVormerken();
        foreach (var anteil in KleidungAllesPruefen()) yield return anteil; // nur mit --einkleiden=pruefen-alle
        if (!EinkleidenLaden) yield break;
        var saetze = (from art in new[] { 0, 1 }
                      where FigurenLod.Gewand(art) != null && Koerperarten[art] is { } koerper && KoerperDa(koerper)
                      from barett in art == 0 && FigurenBaukasten.BarettFertig ? new[] { false, true } : new[] { false }
                      from gang in Enumerable.Range(0, PassantenGang.Zahl)
                      select (art, gang, barett)).ToList();
        _ruht = true;
        try
        {
            for (int i = 0; i < saetze.Count; i++)
            {
                var wahl = new Satzwahl(saetze[i].art, saetze[i].gang, null, saetze[i].barett);
                try { KleidungHolen(wahl, inSchritten: false); }
                catch (Exception fehler) { KleidungGescheitert(wahl, fehler); }
                yield return (i + 1f) / saetze.Count;
            }
        }
        finally { _ruht = false; }
    }

    private void EinkleidenMelden()
    {
        if (!EinkleidenMessen) return;
        _einkleidenUhr += GetProcessDeltaTime();
        if (_einkleidenUhr < 10) return;
        _einkleidenUhr = 0;
        GD.Print($"[einkleiden] Zoom {_kamera.Size:0}: Nahkörper {_nahGebaut} gebaut, höchstens {_nahHoechstens} je Bild, im Mittel {(_nahGebaut > 0 ? _nahMs / _nahGebaut : 0):F1} ms, höchstens {_nahMsHoechstens:F1} ms; " +
                 $"Fernkörper {_fernGebaut}; Kleidung {_gebacken} Sätze gerechnet, {_gelesen} gelesen, zusammen {_backMs:F0} ms; es warten {_nahWuensche.Count}");
    }
}
