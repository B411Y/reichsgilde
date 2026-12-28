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
    /// <summary>
    /// Fordert die Bilder der Einrichtung im Hintergrund an (<see cref="Vorladen"/>, nur Bilder): sobald die Maus auf einer Schmiede der Stufe 1 steht,
    /// deren Raum noch nicht gebaut ist, sonst beim Bau des Raums. Beim zweiten Mal ist nichts mehr zu tun.
    /// </summary>
    private static void SchmiedEinsBilderAnfordern()
    {
        if (_modellSzenen.ContainsKey(Schmiedmodell.AusstattungEins)) return; // das Modell ist geladen und hält seine Bilder
        Vorladen.Anfordern(Schmiedmodell.AusstattungEinsBilder.Select(b => Schmiedmodell.AusstattungEinsOrdner + b));
    }

    /// <summary>
    /// Vor Flammen und Stoffen, und bevor der Raum seine Anker liest: Netze tauschen, neue Teile einhängen, Arbeitsplatz versetzen. Gibt das neue
    /// Glutbett zurück (<see cref="SchmiedEinsGlutEinsetzen"/>), null ohne die Datei oder in einem anderen Raum.
    /// </summary>
    private Mesh? SchmiedEinsEinhaengen(Node3D wurzel, string datei)
    {
        if (datei != Schmiedmodell.Eins || wurzel.FindChild("Raum_Werk", true, false) is not Node3D werk
            || !ResourceLoader.Exists($"res://assets/modelle/{Schmiedmodell.AusstattungEins}.glb")) return null;
        SchmiedEinsBilderAnfordern();
        // Die Bilder abholen, bevor das Modell sie braucht: Es findet sie dann im Speicher und hält sie selbst
        var bilder = _modellSzenen.ContainsKey(Schmiedmodell.AusstattungEins) ? new List<Texture2D?>()
            : Schmiedmodell.AusstattungEinsBilder.Select(b => Vorladen.Laden<Texture2D>(Schmiedmodell.AusstattungEinsOrdner + b)).ToList();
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
    /// Die Fernstufen eines Teils sind seine Kinder <c>…_40</c> und <c>…_15</c> (Dreiecke in Prozent) mit demselben Stoff und denselben Bildern: Genau eine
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
}
