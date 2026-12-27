using Godot;
using System;

namespace Reichsgilde;

/// <summary>Pro Figur an einen eigenen Knoten unter der Figur haengen.
/// Das originale GLB-Rig hat die lokale Laengsachse +Y, im Skelett ist +Y oben.
/// Die Korrektur geht in die Ablage der Kleidung ein: bei Änderung KleiderAblage.Fassung erhöhen.</summary>
public partial class Achselsteuerung : Node
{
    [Export] public Skeleton3D Skelett { get; set; } = null!;
    [Export] public MeshInstance3D Koerper { get; set; } = null!;

    /// <summary>
    /// Rechnet nach jeder Änderung des Skeletts von selbst. Aus an der Figur zum Backen: Sie steht zwischen den Schritten in halb gestellten Haltungen
    /// (beim Hinken mit Armdrehungen roh aus der Spur, nicht auf Länge 1), und <see cref="KleiderTraeger.Backen"/> ruft <see cref="Aktualisieren"/> je Bild selbst.
    /// </summary>
    public bool Mitlaufen { get; init; } = true;

    public float GewichtLinks { get; private set; }
    public float GewichtRechts { get; private set; }

    private readonly record struct Seite(int Arm, int Form, Quaternion ElternRuhe, Vector3 Ruhe,
        int Vorgriff, int Vorhalt, int Kreuzgriff, Vector3 Kreuzrichtung);
    private Seite _links, _rechts;
    private Skeleton3D? _quelle;

    public override void _Ready()
    {
        if (!GodotObject.IsInstanceValid(Skelett) || !GodotObject.IsInstanceValid(Koerper)
            || Koerper.Mesh is null || !Suche("l", out _links) || !Suche("r", out _rechts))
        {
            GD.PushError("Achselsteuerung braucht das Stufe-20-Skelett und das Koerpernetz mit beiden Achselformen.");
            return;
        }

        _quelle = Skelett;
        if (Mitlaufen) _quelle.SkeletonUpdated += Aktualisieren;
        Aktualisieren();
    }

    private bool Suche(string seite, out Seite ziel)
    {
        ziel = default;
        int arm = Skelett.FindBone("upperarm_" + seite);
        int form = Koerper.FindBlendShapeByName("Achsel_" + seite);
        if (arm < 0 || form < 0) return false;
        int eltern = Skelett.GetBoneParent(arm);
        if (eltern < 0) return false;

        Quaternion basis = Skelett.GetBoneGlobalRest(eltern).Basis.Orthonormalized().GetRotationQuaternion();
        Vector3 ruhe = Skelett.GetBoneGlobalRest(arm).Basis.Y.Normalized();
        // Zusatzformen sind nur bei Bedarf vorhanden. Unveraenderte Stufe 20 bleibt kompatibel.
        int Index(string name) => Koerper.FindBlendShapeByName(name + "_" + seite);
        ziel = new Seite(arm, form, basis, ruhe,
            Index("Vorgriff"), Index("Vorhalt"), Index("Kreuzgriff"),
            new Vector3(seite == "l" ? -0.65f : 0.65f, 0f, 1f).Normalized());
        return true;
    }

    // Glatter Uebergang wie smoothstep in den Blender-Treibern.
    private static float Rampe(float von, float bis, float wert)
    {
        float t = Math.Clamp((wert - von) / (bis - von), 0f, 1f);
        return t * t * (3f - 2f * t);
    }

    public static float Formgewicht(Vector3 ruhe, Vector3 richtung)
    {
        float c = Math.Clamp(ruhe.Dot(richtung), -1f, 1f);
        float aussen = Math.Max(0f, c);
        float senkung = Rampe(0.028f, 0.273f, (1f - c) * 0.5f);
        float freigabe = Rampe(0.72f, 0.85f, -richtung.Y + 0.68f * aussen * aussen);
        return senkung * freigabe;
    }

    private float Setze(Seite seite)
    {
        Quaternion pose = Skelett.GetBonePoseRotation(seite.Arm);
        Vector3 richtung = (seite.ElternRuhe * pose * Vector3.Up).Normalized();
        float wert = Formgewicht(seite.Ruhe, richtung);
        Koerper.SetBlendShapeValue(seite.Form, wert);
        // Blender (x,y,z) wird im GLB zu (x,z,-y).
        void Zusatz(int index, Vector3 ziel)
        {
            // Das Oberteil aus einer Kleiderdatei tauscht das Körpernetz aus und hat nur die beiden Achselformen
            if (index >= 0 && index < Koerper.GetBlendShapeCount())
                Koerper.SetBlendShapeValue(index, Rampe(0.925f, 0.996f, richtung.Dot(ziel)));
        }
        Zusatz(seite.Vorgriff, new Vector3(0f, -1f, 1f).Normalized());
        Zusatz(seite.Vorhalt, Vector3.Back);
        Zusatz(seite.Kreuzgriff, seite.Kreuzrichtung);
        return wert;
    }

    public void Aktualisieren()
    {
        if (_quelle is null || !GodotObject.IsInstanceValid(Koerper)) return;
        GewichtLinks = Setze(_links);
        GewichtRechts = Setze(_rechts);
    }

    public override void _ExitTree()
    {
        if (Mitlaufen && _quelle is not null && GodotObject.IsInstanceValid(_quelle))
            _quelle.SkeletonUpdated -= Aktualisieren;
        _quelle = null;
        RequestReady();
    }
}
