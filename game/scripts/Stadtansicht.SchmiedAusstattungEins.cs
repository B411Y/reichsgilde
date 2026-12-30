using Godot;

namespace Reichsgilde;

/// <summary>
/// Die Einrichtung der Gießerei (Schmiede Stufe 1) – ein Teil der <c>partial class Stadtansicht</c>. Nur im Raum: Aus
/// <c>innen/schmied_s1_ausstattung.glb</c> (gebaut von <c>tools/modelle/schmied_s1_ausstattung/</c>) bekommen Esse, Rauchfang und Glutbett neue Netze
/// in ihren alten Knoten, dazu kommen Amboss, Werkbank, Stabeisen, Kohlenkorb, Trog, Zangen und Blasebalg unter den Werkraum. Der erste Arbeitsplatz
/// steht dann am Amboss statt an der Esse. Das Hausmodell bleibt unverändert; fehlt die Datei, sieht der Raum aus wie ohne sie.
/// </summary>
public partial class Stadtansicht
{
    /// <summary>Angeforderte Bilder, die noch abzuholen sind, und die abgeholten, bis das Modell sie selbst hält.</summary>
    private static readonly List<string> _schmiedEinsOffen = new();
    private static readonly List<Texture2D?> _schmiedEinsBilder = new();
    private static string? _schmiedEinsHaus;

    private static bool SchmiedEinsDa => ResourceLoader.Exists($"res://assets/modelle/{Schmiedmodell.AusstattungEins}.glb");

    /// <summary>
    /// Jedes Bild, mit dem Haus unter der Maus: Steht sie neu auf einer Schmiede der Stufe 1, deren Raum noch nicht gebaut ist, laden die Bilder der
    /// Einrichtung im Hintergrund (<see cref="Vorladen"/>, nur Bilder). Das geschieht einmal, denn fertige Bilder holt diese Stelle gleich ab (eines je
    /// Bild) und hält sie bis zum Bau des Raums. So bleibt auch dann keine Anfrage offen, wenn niemand das Haus betritt.
    /// </summary>
    private void SchmiedEinsSchweben(string? kennung)
    {
        if (_schmiedEinsOffen.Count > 0 && Vorladen.Fertig(_schmiedEinsOffen[^1]))
        {
            _schmiedEinsBilder.Add(Vorladen.Laden<Texture2D>(_schmiedEinsOffen[^1]));
            _schmiedEinsOffen.RemoveAt(_schmiedEinsOffen.Count - 1);
        }
        if (kennung == _schmiedEinsHaus) return;
        _schmiedEinsHaus = kennung;
        if (kennung is null || _innen is not null || _schmiedEinsOffen.Count + _schmiedEinsBilder.Count > 0 || _modellSzenen.ContainsKey(Schmiedmodell.AusstattungEins)) return;
        if (AnsichtZu(kennung) is not BetriebsAnsicht { InnenBauer: not null } haus
            || InnenModellDatei(StilVon(haus.Betrieb.Artdaten.Beruf), haus.Betrieb.Stufe) != Schmiedmodell.Eins || !SchmiedEinsDa) return;
        var pfade = Schmiedmodell.AusstattungEinsBilder.Select(b => Schmiedmodell.AusstattungEinsOrdner + b).ToList();
        Vorladen.Anfordern(pfade);
        _schmiedEinsOffen.AddRange(pfade.Where(Vorladen.Angefordert)); // ohne Fenster und mit --vorladen=0 keine
    }

    /// <summary>Beim Bau des Raums: alle Bilder der Einrichtung, die schon geladenen und der Rest (gemeinsam im Hintergrund angefordert), damit das Modell nicht eines nach dem anderen lädt.</summary>
    private static List<Texture2D?> SchmiedEinsBilderHolen()
    {
        if (_modellSzenen.ContainsKey(Schmiedmodell.AusstattungEins)) return new(); // das Modell hält seine Bilder
        var pfade = Schmiedmodell.AusstattungEinsBilder.Select(b => Schmiedmodell.AusstattungEinsOrdner + b).ToList();
        Vorladen.Anfordern(pfade);
        var bilder = pfade.Select(Vorladen.Laden<Texture2D>).Concat(_schmiedEinsBilder).ToList();
        _schmiedEinsOffen.Clear();
        _schmiedEinsBilder.Clear();
        return bilder;
    }

    /// <summary>
    /// Vor Flammen und Stoffen, und bevor der Raum seine Anker liest: Netze tauschen, neue Teile einhängen, Arbeitsplatz versetzen. Gibt das neue
    /// Glutbett zurück (<see cref="SchmiedEinsGlutEinsetzen"/>), null ohne die Datei oder in einem anderen Raum.
    /// </summary>
    private Mesh? SchmiedEinsEinhaengen(Node3D wurzel, string datei)
    {
        if (datei != Schmiedmodell.Eins || wurzel.FindChild("Raum_Werk", true, false) is not Node3D werk || !SchmiedEinsDa) return null;
        var bilder = SchmiedEinsBilderHolen(); // bevor das Modell sie braucht: Es findet sie dann im Speicher und hält sie selbst
        if (Modell(Schmiedmodell.AusstattungEins) is not { } szene) return null;
        GC.KeepAlive(bilder);

        var neu = szene.Instantiate<Node3D>();
        Mesh? glut = null;
        foreach (var kind in neu.GetChildren().OfType<MeshInstance3D>().ToList())
        {
            var name = kind.Name.ToString();
            SchmiedEinsFernstufen(kind);
            if (name == Schmiedmodell.AusstattungEinsGlut) { glut = kind.Mesh; continue; }
            if (Schmiedmodell.AusstattungEinsTausch.Contains(name))
            {
                if (wurzel.FindChild(name, true, false) is not MeshInstance3D alt) { GD.PushError($"[schmied] {name} fehlt in {datei}"); continue; }
                (alt.Mesh, alt.VisibilityRangeEnd) = (kind.Mesh, kind.VisibilityRangeEnd);
                foreach (var fern in kind.GetChildren().OfType<MeshInstance3D>().ToList()) Umhaengen(fern, kind, alt);
            }
            else Umhaengen(kind, neu, werk);
        }
        neu.Free();
        foreach (var (name, ort, grad) in Schmiedmodell.AusstattungEinsAnker)
            if (wurzel.FindChild(name, true, false) is Node3D anker)
                anker.Transform = new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(grad)), new Vector3(ort.X, ort.Y, ort.Z)); // der Werkraum liegt im Ursprung des Modells
            else GD.PushError($"[schmied] {name} fehlt in {datei}");
        return glut;

        static void Umhaengen(Node3D teil, Node von, Node nach)
        {
            von.RemoveChild(teil);
            teil.Owner = null; // gehörte zur Szene der Datei
            foreach (var kind in teil.GetChildren()) kind.Owner = null;
            nach.AddChild(teil);
        }
    }

    /// <summary>
    /// Die Fernstufen eines Teils sind seine Kinder <c>…_40</c> und <c>…_15</c> (mittel und grob) mit demselben Stoff und denselben Bildern: Genau eine
    /// Stufe ist zu sehen, je nach Abstand der Kamera. So bewegen sie sich mit dem Teil.
    /// </summary>
    private static void SchmiedEinsFernstufen(MeshInstance3D teil)
    {
        foreach (var fern in teil.GetChildren().OfType<MeshInstance3D>())
        {
            var grob = fern.Name.ToString().EndsWith("_15", StringComparison.Ordinal);
            fern.VisibilityRangeBegin = grob ? Schmiedmodell.AusstattungEinsGrob : Schmiedmodell.AusstattungEinsMittel;
            if (!grob) fern.VisibilityRangeEnd = Schmiedmodell.AusstattungEinsGrob;
            fern.GIMode = GeometryInstance3D.GIModeEnum.Disabled; // das Nahnetz trägt schon zur globalen Beleuchtung bei
            teil.VisibilityRangeEnd = Schmiedmodell.AusstattungEinsMittel;
        }
    }

    /// <summary>
    /// Nach dem Aufbau der Flammen: das neue Glutbett an die Stelle des alten. Vorher ginge es nicht, der Raum hielte einzelne Kohlen für Kerzenflammen.
    /// Funken und Licht bleiben, wo sie sind; das Leuchten schaltet wie bisher mit der Arbeit.
    /// </summary>
    private static void SchmiedEinsGlutEinsetzen(ModellRaumDaten md, Node3D wurzel, Mesh netz)
    {
        if (wurzel.FindChild(Schmiedmodell.AusstattungEinsGlut, true, false) is not MeshInstance3D bett || netz.SurfaceGetMaterial(0) is not StandardMaterial3D vorlage) return;
        for (var i = 0; i < bett.GetSurfaceOverrideMaterialCount(); i++)
            if (bett.GetSurfaceOverrideMaterial(i) is StandardMaterial3D alt) md.Glut.Remove(alt);
        bett.Mesh = netz;
        var glut = (StandardMaterial3D)vorlage.Duplicate();
        md.GlutAn = vorlage.EmissionEnergyMultiplier;
        glut.EmissionEnergyMultiplier = md.Glueht ? md.GlutAn : 0f;
        bett.SetSurfaceOverrideMaterial(0, glut);
        md.Glut.Add(glut);
    }

    /// <summary>Nur der Werkraum der ersten Stufe. Ebene 24 trennt die Empfänger von Figuren und Möbeln auf derselben Raumebene.</summary>
    private static void SchmiedEinsSpuren(Node3D wurzel)
    {
        if (wurzel.FindChild("Raum_Werk", true, false) is not MeshInstance3D werk) return;
        const uint spuren = 1u << 23; // Ebene 23 bleibt den Schattenwerfern der Esse
        const string ordner = "res://assets/texturen/bodenflecke/";
        var ebene = RaumEbene("Werk");
        werk.Layers |= spuren;
        foreach (var name in new[] { "Ausbau_Raum_Werk", "Rauchfang" })
            if (werk.GetNodeOrNull<MeshInstance3D>(name) is { } teil && (teil.Layers & ebene) != 0)
                teil.Layers |= spuren;

        // Das Pflaster liegt auf 0,314 m. Die Projektion reicht bis in die vertieften Fugen.
        werk.AddChild(new Decal
        {
            Position = new Vector3(-4f, 0.304f, 1f), Size = new Vector3(6.1f, 0.04f, 3.2f),
            TextureAlbedo = GD.Load<Texture2D>(ordner + "schmied_s1_boden.png"), Layers = ebene, CullMask = spuren,
            NormalFade = 0.6f, UpperFade = 0.05f, LowerFade = 0.05f,
        });
        // Verstreute Asche vom Sockel aus (oben im Bild) und Kohlekrümel am Korb, beide mit Normalbild: Sie liegen erhaben auf dem Pflaster.
        werk.AddChild(new Decal
        {
            Position = new Vector3(-2.95f, 0.305f, 0.1f), Size = new Vector3(2.6f, 0.04f, 0.65f),
            TextureAlbedo = GD.Load<Texture2D>(ordner + "schmied_s1_asche.png"), TextureNormal = GD.Load<Texture2D>(ordner + "schmied_s1_asche_normal.png"),
            Layers = ebene, CullMask = spuren, NormalFade = 0.6f, UpperFade = 0.05f, LowerFade = 0.05f,
        });
        werk.AddChild(new Decal
        {
            Position = new Vector3(-5.5f, 0.305f, 1.5f), Size = new Vector3(1.3f, 0.04f, 1.3f),
            TextureAlbedo = GD.Load<Texture2D>(ordner + "schmied_s1_kruemel.png"), TextureNormal = GD.Load<Texture2D>(ordner + "schmied_s1_kruemel_normal.png"),
            Layers = ebene, CullMask = spuren, NormalFade = 0.6f, UpperFade = 0.05f, LowerFade = 0.05f,
        });
        // Ein Schwaden über Stirn und Mauer. Links reicht er über die Tür, weil die Haube den Streifen daneben verdeckt. Die Projektion endet bei z = -1,96, vor der Außenseite bei -2,10.
        werk.AddChild(new Decal
        {
            Transform = new Transform3D(new Basis(Vector3.Right, Vector3.Back, Vector3.Down), new Vector3(-3.36f, 2.81f, -0.99f)),
            Size = new Vector3(5f, 1.78f, 1.94f), TextureAlbedo = GD.Load<Texture2D>(ordner + "schmied_s1_russ.png"),
            Layers = ebene, CullMask = spuren, NormalFade = 0.3f, UpperFade = 0.03f, LowerFade = 0.03f,
        });
    }
}
