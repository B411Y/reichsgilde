using Godot;

namespace Reichsgilde;

/// <summary>
/// Höfe hinter den Werkstätten – ein Teil der <c>partial class Stadtansicht</c> (Bauplan „Hof der Schmiede“, 25.12.2026). Was wo steht, sagt
/// <c>game/daten/hoefe.json</c> (<see cref="Hofplan"/>). Je Eintrag werden einmal ein Nahnetz, ein Fernnetz und je ein Schattennetz gebacken
/// (<see cref="Fuellnetz"/>); alle Betriebe des Berufs teilen sie. <see cref="HofSetzen"/> hängt nur Knoten an: „Hofbau“ <b>neben</b> das Haus, in dessen
/// Lage – nicht darunter (das Baugerüst misst alles unter dem Haus) und nicht „Hof“ (so heißt der Halteplatz der Karren). Zum Hof gehören das Bodenbild
/// (solange es liegt, ist der Bodenfleck des Hauses unsichtbar), die Glut des Ofens als eigene Kopie je Haus und sein Rauch. Verkauf, Abriss und ein
/// neues Haus nehmen den Hof mit der Gruppe des Betriebs mit; ein leeres Haus bekommt keinen.
/// </summary>
public partial class Stadtansicht
{
    private const string HofDatei = "res://daten/hoefe.json";
    private Hofplan? _hofplan;
    private readonly Dictionary<Hofplan.Hof, HofNetze> _hofNetze = new();
    private readonly List<Decal> _hofBilder = new();

    /// <summary>Die gebackenen Netze eines Eintrags; die Zahlen sind die Flächen „Glut“ darin (−1: keine).</summary>
    private sealed record HofNetze(Mesh? Nah, Mesh? Fern, Mesh? SchattenNah, Mesh? SchattenFern, StandardMaterial3D? Glut, int GlutNah, int GlutFern);

    /// <summary>Der Hof eines gezeigten Betriebs.</summary>
    private sealed class BetriebsHof
    {
        public required Node3D Knoten { get; init; }
        /// <summary>Die eigene Glut des Ofens und ihre volle Stärke; null ohne Ofen.</summary>
        public StandardMaterial3D? Glut { get; set; }
        public float GlutAn { get; set; }
        public Decal? Bild { get; set; }
        /// <summary>Die Bodenflecke des Hauses, die das Hofbild ersetzt.</summary>
        public List<Decal> Verdeckt { get; } = new();
    }

    private Hofplan HoefePlan()
    {
        if (_hofplan is not null) return _hofplan;
        var text = Godot.FileAccess.FileExists(HofDatei) ? Godot.FileAccess.GetFileAsString(HofDatei) : null;
        _hofplan = Hofplan.Lesen(text);
        if (_hofplan.Fehler is { } fehler) GD.PushWarning($"Höfe: {HofDatei} {fehler}. Es steht kein Hof.");
        return _hofplan;
    }

    /// <summary>Einmal vor den Betrieben (<see cref="Aufbauen"/>): die Höfe der Berufe dieser Partie backen, damit beim Aufstellen nichts stockt.</summary>
    private void HoefeLaden()
    {
        if (_wirtschaft is not { } w) return;
        var plan = HoefePlan();
        foreach (var hof in w.Betriebe.Where(b => b.InDerStadt).Select(b => b.Artdaten.Beruf).Distinct().SelectMany(plan.FuerBeruf).ToList())
            HofNetzeVon(hof);
    }

    /// <summary>
    /// Die Netze eines Eintrags, einmal gebacken: die Stücke an ihre Lage bringen und je Stoff zusammenbacken. Fehlt ein Stück im Modell, gibt es eine
    /// Fehlerzeile und der Rest steht.
    /// </summary>
    private HofNetze HofNetzeVon(Hofplan.Hof hof)
    {
        if (_hofNetze.TryGetValue(hof, out var fertig)) return fertig;
        var uhr = Ladezeit.Uhr();
        FuellNetzeVorladen(hof.Teile.Where(t => hof.DateiVon(t) is not null)
            .SelectMany(t => new[] { (hof.DateiVon(t)!, t.Stueck), (hof.DateiVon(t)!, t.Stueck + "_Fern") }));
        var backer = new Fuellnetz();
        var (nah, fern) = (new Fuellnetz.Sammler(), new Fuellnetz.Sammler());
        foreach (var teil in hof.Teile)
        {
            var datei = hof.DateiVon(teil);
            if (datei is not null && Modell(datei) is null) continue; // die Datei fehlt: das hat Modell() schon gemeldet
            if (datei is null || NaturNetz(datei, teil.Stueck, pflicht: false) is not { } netz)
            {
                GD.PushError($"Höfe: {(datei is null ? "keine Datei" : $"{datei}.glb hat keinen Knoten")} für „{teil.Stueck}“ ({hof.Beruf} Stufe {hof.Stufe}, {HofDatei}).");
                continue;
            }
            var lage = new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(teil.Dreh)), new Vector3(teil.X, 0, teil.Z));
            HofFarbenEinrichten(netz);
            backer.Hinzu(nah, netz, lage);
            if (NaturNetz(datei, teil.Stueck + "_Fern", pflicht: false) is not { } weit) continue; // ein kleines Stück ohne Fernfassung fehlt in der Ferne
            HofFarbenEinrichten(weit);
            backer.Hinzu(fern, weit, lage);
        }
        var nahNetz = backer.Backen(nah);
        var fernNetz = backer.Backen(fern);
        if (nahNetz is not null) PfuetzenTauschen(nahNetz); // Wasser in Tonne und Trog
        if (fernNetz is not null) PfuetzenTauschen(fernNetz);
        var nahMitKanten = nahNetz is null ? null : _oberflaeche?.MitKanten(nahNetz) ?? nahNetz;
        var glutNah = HofFlaeche(nahMitKanten, "Glut");
        var glutFern = HofFlaeche(fernNetz, "Glut");
        var netze = new HofNetze(nahMitKanten, fernNetz,
            backer.BackenSchatten(nah, _fuellSchattenStoff), backer.BackenSchatten(fern, _fuellSchattenStoff),
            glutNah >= 0 ? nahMitKanten!.SurfaceGetMaterial(glutNah) as StandardMaterial3D : null, glutNah, glutFern);
        _hofNetze[hof] = netze;
        Ladezeit.Dazu("Höfe: backen", uhr);
        return netze;
    }

    /// <summary>Die Eckenfarben sichtbar machen (Stoff „Farben“, sonst sind die Stücke weiß).</summary>
    private static void HofFarbenEinrichten(Mesh netz)
    {
        for (var i = 0; i < netz.GetSurfaceCount(); i++)
            if (netz.SurfaceGetMaterial(i) is BaseMaterial3D { ResourceName: "Farben" } stoff) FarbenEinrichten(stoff);
    }

    private static int HofFlaeche(Mesh? netz, string stoff)
    {
        for (var i = 0; netz is not null && i < netz.GetSurfaceCount(); i++)
            if (netz.SurfaceGetMaterial(i)?.ResourceName == stoff) return i;
        return -1;
    }

    /// <summary>
    /// Stellt den Hof eines Betriebs neben sein Haus: am Ende von <see cref="BetriebHinzufuegen"/> (nach dem Drehen) und bei neuer Stufe aus
    /// <see cref="StufeZeigen"/>. Ohne Eintrag oder mit anderem Haus bleibt alles, wie es ist.
    /// </summary>
    private void HofSetzen(BetriebsAnsicht a)
    {
        HofEntfernen(a);
        if (a.Modell is not { } modell || modell.Wurzel.GetParent() is not Node3D eltern) return;
        var beruf = a.Betrieb.Artdaten.Beruf;
        var stufe = Modellstufe(a.Betrieb.Stufe);
        var haus = Schmiedmodell.Aussen(WerkstattModellDatei(beruf), stufe, _schmiedAlt); // dieselbe Datei wie das gezeigte Haus
        if (HoefePlan().Fuer(beruf, stufe, haus) is not { } hof) return;
        var netze = HofNetzeVon(hof);
        if (netze.Nah is null) return; // kein einziges Stück geladen (Modelldatei fehlt): kein Hof, auch kein Bodenbild und kein Rauch
        var knoten = new Node3D { Name = "Hofbau", Transform = modell.Wurzel.Transform }; // in derselben Lage und Streckung wie das Haus
        var bau = new BetriebsHof { Knoten = knoten };
        var nah = HofNetz(knoten, "Nah", netze.Nah, nahSicht: true, schatten: false);
        HofNetz(knoten, "SchattenNah", netze.SchattenNah, nahSicht: true, schatten: true);
        var fern = HofNetz(knoten, "Fern", netze.Fern, nahSicht: false, schatten: false);
        HofNetz(knoten, "SchattenFern", netze.SchattenFern, nahSicht: false, schatten: true);

        if (netze.Glut is { } vorlage)
        {
            var glut = (StandardMaterial3D)vorlage.Duplicate(); // jedes Haus schaltet seinen Ofen selbst (wie die Esse, Stadtansicht.Modelle.cs)
            bau.GlutAn = vorlage.EmissionEnergyMultiplier * GlutVerstaerkung;
            glut.Emission = GlutFarbe(vorlage.Emission);
            // so hell, wie die Esse dieses Hauses gerade ist (bei neuer Stufe im laufenden Betrieb); danach schaltet BetriebeZeigen beide zusammen
            glut.EmissionEnergyMultiplier = a.Glueht ? bau.GlutAn : 0f;
            nah?.SetSurfaceOverrideMaterial(netze.GlutNah, glut);
            if (netze.GlutFern >= 0) fern?.SetSurfaceOverrideMaterial(netze.GlutFern, glut);
            bau.Glut = glut;
        }

        if (hof.Boden is { } boden && BodenfleckOption != "0") HofBildAnlegen(bau, modell.Wurzel, boden);
        if (hof.Rauch is { } r) knoten.AddChild(new Node3D { Name = "Anker_SchornsteinHof", Position = new Vector3(r.X, r.Y, r.Z) });
        eltern.AddChild(knoten);
        if (hof.Rauch is not null) KamineAnbringen(knoten, $"hof/{beruf}_{stufe}", a.Betrieb.Name); // raucht nur zur Arbeitszeit, wie die Kamine des Hauses
        a.HofBau = bau;
    }

    /// <summary>Ein Netz des Hofes; die Schattennetze werfen nur Schatten. Nah und fern schaltet <c>_schmiedDetails</c> (Stadtansicht.Zeilen.cs).</summary>
    private MeshInstance3D? HofNetz(Node3D knoten, string name, Mesh? netz, bool nahSicht, bool schatten)
    {
        if (netz is null) return null;
        var teil = new MeshInstance3D
        {
            Name = name, Mesh = netz, Visible = nahSicht == _zeilenDachNah,
            CastShadow = schatten ? GeometryInstance3D.ShadowCastingSetting.ShadowsOnly : GeometryInstance3D.ShadowCastingSetting.Off,
        };
        if (schatten) teil.GIMode = GeometryInstance3D.GIModeEnum.Disabled;
        if (schatten || !nahSicht) teil.SetMeta(Oberflaechendetails.OhneKanten, true); // Kanten nur, wo man sie sieht
        knoten.AddChild(teil);
        _schmiedDetails.Add((teil, nahSicht));
        return teil;
    }

    /// <summary>Das Bodenbild des Hofes (Werte wie der Bodenfleck) – und der Fleck des Hauses geht so lange aus.</summary>
    private void HofBildAnlegen(BetriebsHof bau, Node3D haus, Hofplan.Bodenbild boden)
    {
        var pfad = $"res://assets/texturen/bodenflecke/{boden.Bild}.png";
        if (!ResourceLoader.Exists(pfad))
        {
            GD.PushError($"Höfe: Bodenbild fehlt: {pfad}");
            return;
        }
        var bild = new Decal
        {
            Name = "Hofboden", Position = new Vector3(boden.X, 0.02f, boden.Z), Size = new Vector3(boden.Breite, 0.36f, boden.Tiefe),
            TextureAlbedo = GD.Load<Texture2D>(pfad), AlbedoMix = HofBildDeckung(), NormalFade = 0.6f, UpperFade = 0.6f, LowerFade = 0.6f,
            DistanceFadeEnabled = true, DistanceFadeBegin = 160, DistanceFadeLength = 40,
        };
        bau.Knoten.AddChild(bild);
        bau.Bild = bild;
        _hofBilder.Add(bild);
        foreach (var fleck in haus.GetChildren().OfType<Decal>().Where(d => d.Visible && d.Name.ToString().StartsWith("Bodenfleck", StringComparison.Ordinal)))
        {
            fleck.Visible = false;
            bau.Verdeckt.Add(fleck);
        }
    }

    /// <summary>Nimmt den Hof eines Betriebs wieder weg (neue Stufe) und zeigt die Bodenflecke des Hauses wieder.</summary>
    private void HofEntfernen(BetriebsAnsicht a)
    {
        if (a.HofBau is not { } bau) return;
        a.HofBau = null;
        foreach (var fleck in bau.Verdeckt)
            if (IsInstanceValid(fleck)) fleck.Visible = true;
        if (bau.Bild is not null) _hofBilder.Remove(bau.Bild);
        if (!IsInstanceValid(bau.Knoten)) return;
        bau.Knoten.GetParent()?.RemoveChild(bau.Knoten);
        bau.Knoten.QueueFree();
    }

    /// <summary>Das Bodenbild liegt über dem Schnee: 0,95 ohne Schnee, blasser mit der Decke, 0,35 ab der normalen Winterdecke 0,62.</summary>
    private float HofBildDeckung() => Mathf.Lerp(0.95f, 0.35f, Mathf.Clamp(_schneeDecke / 0.62f, 0f, 1f));

    /// <summary>Aus <see cref="WetterGlobaleSetzen"/>: die Bodenbilder der Höfe an die Schneedecke anpassen.</summary>
    private void HofSchneeNachfuehren()
    {
        if (_hofBilder.Count == 0) return;
        _hofBilder.RemoveAll(b => !IsInstanceValid(b)); // verkaufte und neu gebaute Höfe
        var deckung = HofBildDeckung();
        foreach (var bild in _hofBilder)
            if (!Mathf.IsEqualApprox(bild.AlbedoMix, deckung)) bild.AlbedoMix = deckung;
    }
}
