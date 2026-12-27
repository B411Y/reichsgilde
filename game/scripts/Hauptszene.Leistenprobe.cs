using System.Globalization;
using Godot;

namespace Reichsgilde;

// Prüfläufe zur Büste der Leiste (--portraetprobe=): „mund“ (offener Mund, alle Köpfe), „leiste“ (Bilder im laufenden Spiel) und „leistemessen“ (was jede Maßnahme auf der Grafikkarte spart).
public partial class Hauptszene
{
    private KopfVorschau LeistenKopf() => _ladePortraet.FindChildren("*", "", true, false).OfType<KopfVorschau>().Last(k => !k.IsQueuedForDeletion());

    /// <summary>Alle Köpfe des Editors mit offenem Mund, dazu fünf Bärte mit neuer Oberkante.</summary>
    private async Task MundProbe(string ordner)
    {
        KopfVorschau.ProbeFlamme = 3.0;
        try
        {
            PortraetAnzeige.ProbeHaar = new Color(.41f, .27f, .157f);
            foreach (var (kopf, frisur, baerte) in new[] { ("zwerg_m1", "zm09", "bartzopf gabelbart"), ("zwerg_m3", "zm09", "kurzbart9 zwerg_vollbart_41d"), ("mensch_m4", "m01", "kurzbart9 mensch_kurzbart"), ("mensch_m2", "m01", "kurzbart9 zwerg_vollbart_41d bartzopf gabelbart mensch_kurzbart") })
            foreach (var bart in baerte.Split(' '))
            foreach (var (pose, form) in new[] { ("ruhe", new KopfPose()), ("laecheln", new KopfPose(Laecheln: .8f, Wange: .3f)) })
            {
                KopfVorschau.ProbePose = form;
                await BuesteZeigen(kopf, frisur, bart);
                var modell = LeistenKopf();
                modell.ProbeGross(1200);
                foreach (var (seite, gier, stunde) in new[] { ("vorn_tag", 0f, 12), ("schraeg_tag", 45f, 12), ("vorn_nacht", 0f, 23) })
                {
                    if (pose == "laecheln" && seite != "vorn_tag") continue;
                    _stadt.LichtUhrVorgeben(stunde);
                    modell.ProbeNah(gier, 0, 16f, -2.5f);
                    await Warten(1.5);
                    using var bild = modell.Bild.GetImage();
                    bild.SavePng($"{ordner}/{kopf}_{bart}_{pose}_{seite}.png");
                }
            }
            (KopfVorschau.ProbePose, PortraetAnzeige.ProbeHaar) = (new KopfPose(Kiefer: .15f, Lippen: .15f), null);
            _stadt.LichtUhrVorgeben(12);
            foreach (var volk in new[] { "mensch", "zwerg", "elb", "halbling" })
            foreach (var g in new[] { "m", "w" })
            for (var nr = 1; nr <= 4; nr++)
            {
                await BuesteZeigen($"{volk}_{g}{nr}", volk == "mensch" ? g == "m" ? "m01" : "f04" : $"{volk[0]}{g}01", "");
                var modell = LeistenKopf();
                modell.ProbeGross(500);
                modell.ProbeNah(0, 0, 14f, -2.5f);
                await Warten(1);
                using var bild = modell.Bild.GetImage();
                bild.SavePng($"{ordner}/{volk}_{g}{nr}_mund.png");
            }
        }
        finally { (KopfVorschau.ProbePose, PortraetAnzeige.ProbeHaar) = (null, null); }
    }

    private static readonly (string Kopf, string Frisur, string Bart)[] Leistenkoepfe =
        [("mensch_m1", "m04", "mensch_vollbart"), ("mensch_m2", "m01", "schnurrbart"), ("mensch_m3", "m02", "kurzbart9"), ("mensch_m4", "m05", "zwerg_vollbart_41d")];

    /// <summary>Der ganze Bildschirm im laufenden Spiel, mittags und nachts, je Kopf ein Bild.</summary>
    private async Task LeisteBilder(string ordner)
    {
        KopfVorschau.ProbeFlamme = 3.0;
        try
        {
            foreach (var (kopf, frisur, bart) in Leistenkoepfe)
            foreach (var voll in new[] { false, true }) // zum Vergleich mit allen Gliedern je Strähne
            {
                HaarBartKopf.ProbeVolleGlieder = voll;
                await BuesteZeigen(kopf, frisur, bart);
                foreach (var (zeit, stunde) in new[] { ("mittag", 12), ("nacht", 23) })
                {
                    _stadt.LichtUhrVorgeben(stunde);
                    await Warten(3);
                    var name = $"{ordner}/{kopf}_{bart}_{zeit}{(voll ? "_voll" : "")}";
                    using var bild = GetViewport().GetTexture().GetImage();
                    if (!voll) bild.SavePng($"{name}.png");
                    using var fach = Aufnahme(leiste: false);
                    fach.SavePng($"{name}_fach.png");
                }
            }
        }
        finally { (KopfVorschau.ProbeFlamme, HaarBartKopf.ProbeVolleGlieder) = (null, false); }
    }

    /// <summary>Grafikzeit des kleinen Fensters je gezeichnetem Bild, jede Maßnahme im Wechsel mit dem heutigen Stand; dazu die gezeichneten Dreiecke.</summary>
    private async Task LeisteMessen()
    {
        Engine.MaxFps = 0; // mit Bremse taktet die Grafikkarte herunter, dann schwanken die Zeiten um die Hälfte
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        _stadt.LichtUhrVorgeben(22);
        var gemessen = new HashSet<string> { "mensch_m1", "mensch_m2" };
        string Z(double wert, string form = "F3") => wert.ToString(form, CultureInfo.InvariantCulture);
        foreach (var (kopf, frisur, bart) in new[] { ("mensch_m1", "m01", ""), ("mensch_m1", "m04", ""), ("mensch_w1", "f04", ""), ("mensch_w1", "f03", ""), ("mensch_m2", "m01", "schnurrbart"), ("mensch_m1", "m01", "mensch_vollbart") })
        {
            await BuesteZeigen(kopf, frisur, bart);
            var modell = LeistenKopf();
            var fenster = modell.GetChildren().OfType<SubViewport>().First();
            var rid = fenster.GetViewportRid();
            var netze = fenster.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().Where(m => m.IsVisibleInTree() && m.Mesh != null).ToList();
            var haar = netze.Where(m => ((m.MaterialOverride ?? m.GetActiveMaterial(0)) as ShaderMaterial)?.Shader?.ResourcePath.Contains("haar_band") == true).ToList();
            var schatten = netze.Where(m => m.CastShadow != GeometryInstance3D.ShadowCastingSetting.Off).ToList();
            var lichter = fenster.FindChildren("*", "SpotLight3D", true, false).OfType<SpotLight3D>().ToList();
            var (msaa, groesse, stelle) = (fenster.Msaa3D, modell.Size, modell.Scale);
            RenderingServer.ViewportSetMeasureRenderTime(rid, true);
            KopfVorschau.ProbeJedesBild = true;
            long Dreiecke(IEnumerable<MeshInstance3D> m) => m.Sum(n => Enumerable.Range(0, n.Mesh.GetSurfaceCount()).Sum(i => n.Mesh.SurfaceGetArrays(i) is var a && a[(int)Mesh.ArrayType.Index].AsInt32Array() is { Length: > 0 } ecken ? ecken.LongLength / 3 : a[(int)Mesh.ArrayType.Vertex].AsVector3Array().LongLength / 3));
            GD.Print($"[portraetprobe] LEISTE {kopf} {frisur} {bart}: Fenster {fenster.Size}, Netze {netze.Count} mit {Dreiecke(netze)} Dreiecken, Haar {haar.Count} mit {Dreiecke(haar)}, werfen Schatten {schatten.Count} mit {Dreiecke(schatten)}");
            void Glieder(bool voll)
            {
                HaarBartKopf.ProbeVolleGlieder = voll;
                modell.BartSetzen("", HaarFarbe.Grau);
                modell.BartSetzen(bart, HaarFarbe.Grau);
            }
            void Groesse(float f) { modell.Size = (groesse * f).Ceil(); modell.Scale = stelle * groesse / modell.Size; }
            var faelle = new (string Name, Action An, Action Aus)[]
            {
                ("ohne Schatten", () => lichter.ForEach(l => l.ShadowEnabled = false), () => lichter.ForEach(l => l.ShadowEnabled = true)),
                ("Schattenkarte 1024", () => fenster.PositionalShadowAtlasSize = 1024, () => fenster.PositionalShadowAtlasSize = Portraetlicht.SchattenKante),
                ("Haar ohne Schattenwurf", () => haar.ForEach(m => m.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off), () => haar.Where(schatten.Contains).ToList().ForEach(m => m.CastShadow = GeometryInstance3D.ShadowCastingSetting.On)),
                ("MSAA 2x", () => fenster.Msaa3D = Viewport.Msaa.Msaa2X, () => fenster.Msaa3D = msaa),
                ("Fenster 1,5-fach statt 2-fach", () => Groesse(.75f), () => Groesse(1)),
                ("Fenster 1-fach", () => Groesse(.5f), () => Groesse(1)),
                ("ohne Haar", () => haar.ForEach(m => m.Visible = false), () => haar.ForEach(m => m.Visible = true)),
                ("ohne Raumlicht", () => modell.RaumlichtSetzen(false), () => modell.RaumlichtSetzen(true)),
            };
            async Task<double> Messen()
            {
                for (var i = 0; i < 8; i++) await Bild();
                var summe = 0.0;
                for (var i = 0; i < 40; i++) { await Bild(); summe += RenderingServer.ViewportGetMeasuredRenderTimeGpu(rid) / 40; }
                return summe;
            }
            var grund = new List<double>();
            for (var runde = 0; runde < 9; runde++) grund.Add(await Messen());
            GD.Print($"[portraetprobe] LEISTE   je gezeichnetem Bild: {Z(grund.Order().ElementAt(4))} ms ({Z(grund.Min())} bis {Z(grund.Max())})");
            if (!gemessen.Add(kopf)) faelle = []; // jede Maßnahme einmal je Kopf
            if (bart != "") // dasselbe mit allen Gliedern je Bartsträhne; der Bart ist danach ein anderer, darum zuletzt gemessen
                faelle = [.. faelle, ("alle Glieder am Bart", () => Glieder(true), () => Glieder(false))];
            foreach (var (name, an, aus) in faelle)
            {
                var (mit, ohne) = (new List<double>(), new List<double>());
                for (var runde = 0; runde < 3; runde++)
                {
                    ohne.Add(await Messen());
                    an();
                    mit.Add(await Messen());
                    aus();
                }
                GD.Print($"[portraetprobe] LEISTE   {name}: {Z(ohne.Order().ElementAt(1))} -> {Z(mit.Order().ElementAt(1))} ms");
            }
            HaarBartKopf.ProbeVolleGlieder = false;
            // Der Takt selbst: mit „--fixed-fps 60“ zählt jedes Bild als 1/60 s
            KopfVorschau.ProbeJedesBild = false;
            var vorher = modell.Gezeichnet;
            for (var i = 0; i < 120; i++) await Bild();
            GD.Print($"[portraetprobe] LEISTE   Takt: {modell.Gezeichnet - vorher} von 120 Bildern gezeichnet");
            RenderingServer.ViewportSetMeasureRenderTime(rid, false);
        }
    }
}
