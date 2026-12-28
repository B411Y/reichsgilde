using Godot;

namespace Reichsgilde;

// ═════════════════════════════════════════════════════════════════════════════
//  Kamin mit Eisenarm in den Wohnstuben (27.12.2026): Kamin, Arm mit Kessel und Kette und Glut sind eigene Dateien, je einmal für alle Stuben
//  (Kaminplan.cs). Gespiegelte Stuben spiegeln den gemeinsamen Elternknoten, kein zweites Modell. Der Kessel hängt über dem Feuer; zum Umrühren
//  schwenkt KesselSchwenken ihn an den Rand (die Rührbewegung selbst gibt es noch nicht).
// ═════════════════════════════════════════════════════════════════════════════

public partial class Stadtansicht
{
    /// <summary>Startoption <c>--kesselschwenk=&lt;0…1&gt;</c> (Prüfhilfe): wie weit der Kessel beim Betreten herangezogen ist.</summary>
    private static float KesselschwenkStart =>
        float.TryParse(NeubauOption("--kesselschwenk"), System.Globalization.CultureInfo.InvariantCulture, out var anteil) ? Mathf.Clamp(anteil, 0f, 1f) : 0f;

    /// <summary>
    /// Stufe 1: Der Hals über der Haube steckt in der Stube (er reicht je Stube bis unters Dach, tools/modelle/kamine/hals.py) und bekommt den
    /// Stoff der Haube (haubenhals.gdshader: an der Naht wie die Haube, nach oben in eine ruhige Stelle des Blatts übergeblendet).
    /// </summary>
    private static void HaubenhalsEinkleiden(Node3D wurzel, Node3D halter, Kaminplan plan)
    {
        if (wurzel.FindChild("Haubenhals", true, false) is not MeshInstance3D hals)
        {
            GD.PushError($"[kamin] {plan}: Haubenhals fehlt in der Stube {wurzel.SceneFilePath}");
            return;
        }
        // Menschen haben keinen eigenen Haubenknoten: dort ist es der ganze Kamin
        if ((halter.FindChild("Haube_Stufe_1", true, false) ?? halter.FindChild("Kamin_Mensch", true, false)
                ?? halter.FindChild("Kamin_Mensch_S1_G1", true, false)) is not MeshInstance3D haube)
        {
            GD.PushError($"[kamin] {plan.KaminDatei}: Haube fehlt, der Hals von {plan} bliebe ohne Stoff");
            return;
        }
        if (haube.GetActiveMaterial(0) is not BaseMaterial3D haubenstoff)
        {
            GD.PushError($"[kamin] {plan.KaminDatei}: die Haube hat keinen Stoff für den Hals von {plan}");
            return;
        }
        const string Datei = "res://assets/shader/haubenhals.gdshader";
        if (GD.Load<Shader>(Datei) is not { } shader)
        {
            GD.PushError($"[kamin] {Datei} fehlt, der Hals von {plan} bliebe ohne Stoff");
            return;
        }
        var stoff = new ShaderMaterial { Shader = shader };
        stoff.SetShaderParameter("farbton", haubenstoff.AlbedoColor);
        stoff.SetShaderParameter("farbe", haubenstoff.AlbedoTexture);
        stoff.SetShaderParameter("normalbild", haubenstoff.NormalEnabled ? haubenstoff.NormalTexture : null);
        stoff.SetShaderParameter("relief", haubenstoff.NormalScale);
        stoff.SetShaderParameter("verdeckung", haubenstoff.AOEnabled ? haubenstoff.AOTexture : null);
        stoff.SetShaderParameter("verdeckung_licht", haubenstoff.AOLightAffect);
        hals.MaterialOverride = stoff;
        hals.CastShadow = GeometryInstance3D.ShadowCastingSetting.DoubleSided;
    }

    /// <summary>Stellt Kamin, Arm und Glut in die Stube. Nach <see cref="NeubauEinkleiden"/> aufrufen: Die Modelle behalten ihre eigenen Stoffe.</summary>
    private void KaminEinsetzen(Node3D wurzel, Kaminplan plan)
    {
        if (wurzel.FindChild("Feuer_Herd", true, false) is not Node3D feuer || wurzel.FindChild("Licht_Herd", true, false) is not Node3D licht)
        {
            GD.PushError($"[kamin] {plan}: Feuer_Herd oder Licht_Herd fehlt");
            return;
        }
        var ort = wurzel.ToLocal(feuer.GlobalPosition);
        var zumRaum = wurzel.ToLocal(licht.GlobalPosition) - ort;
        var halter = new Node3D
        {
            Name = "Kamin",
            Position = new Vector3(ort.X, Kaminplan.Boden, ort.Z),
            Rotation = new Vector3(0, Mathf.Atan2(zumRaum.X, zumRaum.Z), 0),
            Scale = new Vector3(plan.Gespiegelt ? -1 : 1, 1, 1),
        };
        wurzel.AddChild(halter);
        var uhr = System.Diagnostics.Stopwatch.StartNew(); // nur für die Zeile mit --innenlog=1

        if (KaminTeil(plan.KaminDatei) is { } kamin)
        {
            foreach (var teil in kamin.GetChildren().OfType<Node3D>())
                if (!plan.KaminTeile.Contains(teil.Name.ToString())) KnotenEntfernen(teil);
            // Die Haube ist eine Schale mit den Flächen nach außen; das Herdlicht sitzt darin. Ohne beide Seiten im Schatten schien es durch die
            // Rückseiten: als heller Streifen an der Wand neben der Haube
            foreach (var netz in kamin.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
                netz.CastShadow = GeometryInstance3D.ShadowCastingSetting.DoubleSided;
            halter.AddChild(kamin);
        }
        if (plan.Stufe == 1) HaubenhalsEinkleiden(wurzel, halter, plan);
        // Die Armdatei trägt alle vier Völker und die Fernnetze: nur der Zweig dieses Volks bleibt
        if (KaminTeil(Kaminplan.ArmDatei) is { } arme)
        {
            if (arme.FindChild(plan.Arm, true, false) is Node3D arm)
            {
                arm.GetParent().RemoveChild(arm);
                arm.Owner = null;
                halter.AddChild(arm);
            }
            else GD.PushError($"[kamin] {Kaminplan.ArmDatei}: Knoten {plan.Arm} fehlt");
            arme.Free();
        }
        if (KaminTeil(plan.GlutDatei) is { } glut)
        {
            foreach (var teil in glut.GetChildren().OfType<Node3D>())
                if (teil.Name.ToString().EndsWith("_fern", StringComparison.Ordinal)) KnotenEntfernen(teil); // in der Stube ist alles nah
            glut.Position = new Vector3(0, plan.Plattenhoehe, 0);
            halter.AddChild(glut);
        }
        // Kessel und Arm werfen keinen Schatten: Unter dem Kessel lag sonst ein dunkler Kreis mitten im Feuer, vom Arm Streifen an der Wand
        foreach (var netz in halter.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
        {
            var name = netz.Name.ToString();
            if (name.StartsWith("Kessel") || name.StartsWith("Kette") || name.StartsWith("Haken") || name.StartsWith("Arm") || name.StartsWith("Halter"))
                netz.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        }
        if (NeubauOption("--innenlog") is "1") GD.Print(FormattableString.Invariant($"[kamin] {plan.Volk} Stufe {plan.Stufe}: Kamin, Arm und Glut geladen und aufgebaut in {uhr.Elapsed.TotalMilliseconds:0.0} ms"));
        KaminBlickPlanen(halter);
    }

    /// <summary>
    /// Startoption <c>--kaminblick=&lt;Sekunde&gt;</c> (Prüfhilfe, nur für Bilder): ab dieser Sekunde seit Programmstart steht die Raumkamera
    /// schräg vor der Öffnung des Kamins. Vorher ist der gewohnte Blick der Stube zu sehen, so geben zwei Fotos eines Laufs beide Ansichten.
    /// </summary>
    private void KaminBlickPlanen(Node3D halter)
    {
        if (!float.TryParse(NeubauOption("--kaminblick"), System.Globalization.CultureInfo.InvariantCulture, out var sekunde)) return;
        var warten = Mathf.Max(0.5f, sekunde - Time.GetTicksMsec() / 1000f);
        GetTree().CreateTimer(warten, processAlways: true, processInPhysics: false, ignoreTimeScale: true).Timeout += () =>
        {
            if (!IsInstanceValid(halter) || !halter.IsVisibleInTree()) return;
            GD.Print($"[kamin] Blick auf den Kamin in {halter.GetParent().Name} bei {halter.GlobalPosition}");
            _raumKamera.LookAtFromPosition(halter.ToGlobal(new Vector3(0.45f, 1.35f, 1.75f)), halter.ToGlobal(new Vector3(0.15f, 0.85f, 0f)), Vector3.Up);
            _neubauBlickGrund = _raumKamera.GlobalTransform;
        };
    }

    /// <summary>Kennzeichnet die Halter der zwei Flammen im Kamin (<see cref="KesselSchwenken"/> stellt ihre Höhe).</summary>
    private const string StubenflammeMeta = "stubenflamme";

    private static Node3D? KaminTeil(string datei) => Modell(datei)?.Instantiate<Node3D>();

    /// <summary>Schwenkt den Kessel: 0 = über dem Feuer, 1 = zum Umrühren am Rand des Kamins (Winkel je Volk, <see cref="Kaminplan.Schwenkwinkel"/>).</summary>
    private static void KesselSchwenken(Node3D wurzel, Kaminplan plan, float anteil)
    {
        if (wurzel.FindChild(plan.Drehteil, true, false) is Node3D drehteil)
            drehteil.Rotation = new Vector3(0, Mathf.DegToRad(plan.Schwenkwinkel) * anteil, 0);
        // Hängt der Kessel über dem Feuer, bleiben Flammen und Funken darunter (nur die Höhe: Breite und Ort der Zungen bleiben)
        var gestellt = 0;
        foreach (var flamme in wurzel.GetChildren().OfType<Node3D>().Where(f => f.HasMeta(StubenflammeMeta)))
        {
            flamme.Scale = new Vector3(1, plan.Flammenstauchung(anteil), 1);
            gestellt++;
        }
        if (gestellt == 0) GD.PushError($"[kamin] {plan}: keine Flammen gefunden, das Feuer stünde im Kessel");
    }
}
