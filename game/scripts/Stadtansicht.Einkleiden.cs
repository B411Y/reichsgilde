using System.Diagnostics;
using Godot;
using Reichsgilde.Core.Dynastie;

namespace Reichsgilde;

// Neue Passanten einkleiden, ohne dass das Bild stockt (23.12.2026). Drei Teile, zum Vergleichen einzeln mit --einkleiden=<Liste> (0 = alle aus):
//   laden      die gesunden Gänge der Menschen backen hinter dem Ladebild statt bei der ersten Figur im Spiel
//   fern       ferne Figuren sind nur eine Instanz der gebackenen Fassung, ohne Skelett und eigene Kleider
//   schlange   höchstens ein Nahkörper je Bild, der nächste zuerst; bis dahin steht die gebackene Fassung
public partial class Stadtansicht
{
    private static readonly string[]? EinkleidenOption = Wasserarten.Startoption("einkleiden")?.Split(',');
    private static bool EinkleidenAn(string teil) => EinkleidenOption is null || EinkleidenOption.Contains(teil) || EinkleidenOption.Contains("pruefen");
    private static readonly bool EinkleidenLaden = EinkleidenAn("laden"), EinkleidenFern = EinkleidenAn("fern"), EinkleidenSchlange = EinkleidenAn("schlange");
    private static readonly bool EinkleidenMessen = EinkleidenOption is not null || Wasserarten.Startoption("messung") is not null;

    private readonly Dictionary<(string Datei, int Gang, bool Barett), (KleiderVat Vat, double Dauer)> _kleiderVat = new();

    // Zähler für die Messzeile. Statisch wie FigurBewegen, es gibt nur eine Stadt.
    private static int _nahGebaut, _nahImBild, _nahHoechstens, _fernGebaut, _gebacken, _gebackenBild = -1;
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
            Figur? naechste = null;
            foreach (var f in _nahWuensche)
                if (f.Koerper is null && f.KoerperBauen is not null && IsInstanceValid(f.Modell) && f.Modell.IsInsideTree()
                    && (naechste is null || (f.NahBald, f.Achsabstand, f.Nummer).CompareTo((naechste.NahBald, naechste.Achsabstand, naechste.Nummer)) < 0)) naechste = f;
            _nahWuensche.Clear();
            if (naechste is not null) NahkoerperBauen(naechste);
        }
        EinkleidenMelden();
    }

    // ── Gebackene Fassung ──

    private static bool KopfFrei(string frisur, HaarRuhe.Schnitt schnitt) => schnitt == HaarRuhe.Schnitt.Frei && frisur.Length > 0;

    /// <summary>
    /// Der Fernkörper einer Figur. Fehlt die gebackene Kleidung ihres Gangs noch, backt sie hier, mit <paramref name="einerJeBild"/> höchstens
    /// ein Satz je Bild (dann null).
    /// </summary>
    private Fernkoerper? FernkoerperAnlegen(Figur f, Koerperdaten art, string frisur, HaarRuhe.Schnitt schnitt, string? bartnetz, Color bartton, bool einerJeBild)
    {
        // Das Barett hat eine eigene Topologie und deshalb eine eigene VAT.
        bool barett = _probeTrachten.TryGetValue(f, out var tracht) && tracht.Stadtbarett;
        if (KleidungBacken(art, f.ProbeArt, f.Gang, f.Hinkt, barett, einerJeBild) is not { } satz) return null;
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
            Vat = satz.Vat, Fern = fern, Bart = bart, Dauer = satz.Dauer, Phase = f.Phase / f.Dauer * satz.Dauer,
            Arbeit = f.Modell.GetChildren().Where(n => n != f.Koerper?.Modell).SelectMany(n => n is Skeleton3D s ? [s] : n.FindChildren("*", nameof(Skeleton3D), true, false).OfType<Skeleton3D>()).First(),
        };
    }

    /// <summary>Spielt den Gang dieser Figur am Stadtkörper ein und gibt Dauer und Standhaltung zurück. Danach steht der Spieler auf diesem Gang.</summary>
    private (double Dauer, Transform3D[] Stand) GangEinrichten(Skeleton3D skelett, AnimationPlayer spieler, Koerperdaten art, int probeArt, int gang, Koerperseite? hinkt)
    {
        spieler.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
        var gesund = spieler.GetAnimation(art.Gang);
        gesund.LoopMode = Animation.LoopModeEnum.Linear;
        spieler.Play(art.Gang);
        if (!_standposen.TryGetValue(art.Datei, out var stand))
            _standposen[art.Datei] = stand = Standpose(skelett, spieler, gesund.Length);
        var name = hinkt is { } bein
            ? _gangbau.HinkenEinrichten(skelett, spieler, probeArt, gang, bein == Koerperseite.Links)
            : _gangbau.Einrichten(skelett, spieler, probeArt, gang);
        if (hinkt is { } lahm && VersehrungsProbe is not null)
            GD.Print($"[hinkgang] Stadtkörper {art.Datei}: " + PassantenGangBau.HinkenMessen(skelett, spieler.GetAnimation(name), probeArt, gang, lahm == Koerperseite.Links, 1));
        spieler.Play(name);
        return (spieler.GetAnimation(name).Length, stand);
    }

    /// <summary>Die gebackene Kleidung zu Körper, Gang, Hinkseite und Barett, je Satz einmal. Backt an einer eigenen verborgenen Figur.</summary>
    private (KleiderVat Vat, double Dauer)? KleidungBacken(Koerperdaten art, int probeArt, int gang, Koerperseite? hinkt, bool barett, bool einerJeBild = false)
    {
        // Eigene Kleiderbahn je Hinkseite (3–5 links, 6–8 rechts).
        var schluessel = (art.Datei, gang + (hinkt switch { Koerperseite.Links => 3, Koerperseite.Rechts => 6, _ => 0 }), barett);
        if (_kleiderVat.TryGetValue(schluessel, out var fertig)) return fertig;
        if (einerJeBild && EinkleidenSchlange && _gebackenBild == _figurenBild) return null;
        _gebackenBild = _figurenBild;
        var uhr = Stopwatch.StartNew();
        var modell = Modell($"figuren/koerper/{art.Datei}")!.Instantiate<Node3D>();
        modell.Visible = false;
        var skelett = modell.FindChildren("*", nameof(Skeleton3D), true, false).OfType<Skeleton3D>().Single();
        var spieler = modell.FindChildren("*", nameof(AnimationPlayer), true, false).OfType<AnimationPlayer>().Single();
        var rumpf = modell.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>().Single(t => t.FindBlendShapeByName("Achsel_l") >= 0);
        modell.AddChild(new Achselsteuerung { Skelett = skelett, Koerper = rumpf });
        AddChild(modell);
        var (dauer, stand) = GangEinrichten(skelett, spieler, art, probeArt, gang, hinkt);
        var traeger = new KleiderTraeger(modell, skelett, rumpf, spieler, dauer, stand, FigurenLod.Gewand(probeArt)!, null, KleidmassFuer(art.Datei), barett: barett);
        fertig = _kleiderVat[schluessel] = (traeger.Vat, dauer);
        RemoveChild(modell);
        modell.QueueFree();
        double ms = uhr.Elapsed.TotalMilliseconds;
        _gebacken++;
        _backMs += ms;
        GD.Print($"[einkleiden] gebacken {schluessel.Datei} Gang {schluessel.Item2}{(barett ? " mit Barett" : "")}: {ms:F0} ms, {(_ruht ? "hinter dem Ladebild" : "IM SPIEL")}");
        return fertig;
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
    /// Halblinginnen backen weiter bei der ersten Figur.
    /// </summary>
    public IEnumerable<float> KleidungVorbacken()
    {
        if (!EinkleidenLaden || !ProbeAktiv) yield break;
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
                KleidungBacken(Koerperarten[saetze[i].art]!, saetze[i].art, saetze[i].gang, null, saetze[i].barett);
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
                 $"Fernkörper {_fernGebaut}; gebacken {_gebacken} Sätze in {_backMs:F0} ms; es warten {_nahWuensche.Count}");
    }
}
