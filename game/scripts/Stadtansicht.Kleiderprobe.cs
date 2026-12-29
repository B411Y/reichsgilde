using Godot;

namespace Reichsgilde;

public partial class Stadtansicht
{
    /// <summary>Ein Körper mit der Laufzeitkleidung, ohne Stadt und ohne Arbeitsmodell. Für Messung und Bildvergleich (Kleiderprobe.cs) und den Charaktereditor (Figurbueste.cs).</summary>
    internal sealed record Kleidprobe(Node3D Modell, Skeleton3D Skelett, MeshInstance3D Rumpf, Mesh Haut, Skin Hautbindung,
        MeshInstance3D[] Koerper, AnimationPlayer Spieler, double Dauer, Achselsteuerung Achseln, KleiderTraeger Kleid, Kleidmass Mass, Transform3D[] Stand, ArrayMesh Kopfnetz, Handansatz? Hand);

    /// <summary>Baut denselben Träger wie <see cref="KoerperAnlegen"/>, auch für noch nicht freigegebene Körper.</summary>
    /// <param name="koerper">Ordner mit anderen Körperdateien (GLB), leer für die des Spiels.</param>
    /// <param name="masse">Ordner mit anderen Maßsätzen, leer für die des Spiels.</param>
    /// <param name="nurNah">Ohne Fernfassung (Editor): <see cref="Kleidprobe.Kleid"/> hat dann kein Vat, nur <see cref="KleiderTraeger.Stehen"/> ist erlaubt.</param>
    /// <param name="farben">Farbwahl der fünf Kleidungsteile wie <see cref="KleiderKatalog.Wahl"/>.</param>
    internal static Kleidprobe KleidprobeBauen(Node eltern, int art, int gang, string koerper = "", string masse = "", bool nurNah = false, Vector4 farben = default)
    {
        var daten = Koerperarten[art]!;
        Node3D modell;
        if (koerper.Length == 0) modell = Modell($"figuren/koerper/{daten.Datei}")!.Instantiate<Node3D>(); // derselbe Vorrat wie die Stadt
        else
        {
            var (leser, stand0) = (new GltfDocument(), new GltfState());
            string datei = System.IO.Path.Combine(koerper, daten.Datei + ".glb");
            if (leser.AppendFromFile(datei, stand0) != Error.Ok) throw new System.IO.IOException(datei);
            modell = (Node3D)leser.GenerateScene(stand0);
        }
        var mass = masse.Length == 0 ? KleidmassFuer(daten.Datei)
            : Kleidmass.Lesen(System.IO.File.ReadAllText(System.IO.Path.Combine(masse, $"kleidmass_{daten.Datei}.json")));
        var sk = modell.FindChildren("*", nameof(Skeleton3D), true, false).OfType<Skeleton3D>().Single();
        var spieler = modell.FindChildren("*", nameof(AnimationPlayer), true, false).OfType<AnimationPlayer>().Single();
        var teile = modell.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>().ToArray();
        var rumpf = teile.Single(t => t.FindBlendShapeByName("Achsel_l") >= 0);
        var hand = Handansatz.Da ? Handansatz.Setzen(sk, daten.Datei, rumpf) : null; // ohne hand.glb endet der Arm am Handgelenk, das Protokoll nennt die Datei
        var achseln = new Achselsteuerung { Skelett = sk, Koerper = rumpf };
        modell.AddChild(achseln);
        eltern.AddChild(modell);
        spieler.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
        spieler.GetAnimation(daten.Gang).LoopMode = Animation.LoopModeEnum.Linear;
        spieler.Play(daten.Gang);
        var stand = Standpose(sk, spieler, spieler.GetAnimation(daten.Gang).Length, mass);
        var name = new PassantenGangBau().Einrichten(sk, spieler, art, gang);
        spieler.Play(name);
        var dauer = spieler.GetAnimation(name).Length;
        var (haut, bindung, kopfnetz) = (rumpf.Mesh, rumpf.Skin, (ArrayMesh)KleiderKragen.Kopf(rumpf).Mesh);
        var satz = new FigurenLod.Gewandsatz(art % 2 == 1, art % 2 == 1 ? 5 : 0);
        var kleid = new KleiderTraeger(modell, sk, rumpf, spieler, dauer, stand, satz, null, mass, farben, nurNah: nurNah);
        return new(modell, sk, rumpf, haut, bindung, teile, spieler, dauer, achseln, kleid, mass, stand, kopfnetz, hand);
    }
}
