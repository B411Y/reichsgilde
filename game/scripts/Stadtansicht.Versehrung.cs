using System.Runtime.CompilerServices;
using Godot;
using Reichsgilde.Core.Dynastie;

namespace Reichsgilde;

// ═════════════════════════════════════════════════════════════════════════════
//  Versehrungen an der Figur (VS-1, kleine Abnahme): Beinverband aus Leinen und Augenklappe
//
//  Das Rezept trägt das Versehrungsbild des Kerns (FigurRezept.Versehrung); Versehrungsanbau.cs sagt, was angebaut wird. Die Teile
//  (game/assets/modelle/figuren/versehrung/*.glb, mit Sculta geformt, tools/modelle/versehrung/) liegen im Modellraum des Körpers in der
//  Ruhelage und hängen wie die Kleidung an der Haut des Körpers: dieselbe Skin, jeder Punkt ganz am Unterschenkel bzw. am Kopf.
//  Gebaut für den Menschenmann: Stadtkörper m_m1 (Verband und Klappe) und Arbeitsmodell passant_probe (Verband). Die gebackenen
//  Fernstufen (VAT) zeigen noch nichts. Bildprobe für Entwickler: --entwickler=1 --versehrungsbild=… --versehrungsseite=… .
// ═════════════════════════════════════════════════════════════════════════════

public partial class Stadtansicht
{
    /// <summary>Die gestellte Bildprobe (nur mit <c>--entwickler=1</c>, nicht gespeichert); null = das Bild des Kerns.</summary>
    internal static readonly Versehrungsbild? VersehrungsProbe = Wasserarten.Startoption("entwickler") == "1"
        ? Versehrungsdarstellung.Bildprobe(Wasserarten.Startoption("versehrungsbild"), Wasserarten.Startoption("versehrungsseite")) : null;

    private readonly ConditionalWeakTable<Figur, Versehrungsanbau> _versehrte = new();
    private static StandardMaterial3D? _leinen, _leinenKante, _leder;

    /// <summary>Das Rezept einer Familienperson mit ihrem Versehrungsbild (beim Öffnen des Raums gelesen; Bildprobe geht vor).</summary>
    private static FigurRezept MitVersehrung(FigurRezept r, Familienbuch buch, Person p) =>
        r with { Versehrung = Versehrungsdarstellung.Lesen(buch, p, VersehrungsProbe) };

    /// <summary>Baut Verband und Klappe an alle Skelette der Figur, die es schon gibt; der Stadtkörper folgt beim Anlegen (<see cref="KoerperAnlegen"/>).</summary>
    private void VersehrungAnlegen(Figur f, Versehrungsbild? bild)
    {
        var an = Versehrungsdarstellung.Anbau(bild);
        if (an.IstLeer) return;
        _versehrte.AddOrUpdate(f, an);
        foreach (var sk in f.Modell.FindChildren("*", nameof(Skeleton3D), true, false).OfType<Skeleton3D>())
            VersehrungAnSkelett(f, sk, null);
        GD.Print($"[versehrung] Figur {f.Nummer}: Verband {an.Verband?.ToString() ?? "-"}, Klappe {an.Klappe?.ToString() ?? "-"}, Hinken {an.Hinken?.ToString() ?? "-"}");
    }

    /// <summary>Anbau an ein Skelett: Stadtkörper (calf_l, Head) oder Arbeitsmodell (LeftLowerLeg). Nur Menschenmann (Art 0).</summary>
    private void VersehrungAnSkelett(Figur f, Skeleton3D sk, MeshInstance3D? traeger)
    {
        if (!_versehrte.TryGetValue(f, out var an) || f.ProbeArt != 0) return;
        if (sk.GetMeta("versehrung", false).AsBool()) return;
        var stadt = sk.FindBone("calf_l") >= 0;
        if (!stadt && sk.FindBone("LeftLowerLeg") < 0) return;
        traeger ??= f.Modell.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>()
            .OrderByDescending(m => m.Visible).FirstOrDefault(m => m.Skin is not null && m.GetNodeOrNull(m.Skeleton) == sk
                                 && (stadt ? m.Name.ToString().EndsWith("Koerper", StringComparison.Ordinal) : m.Name.ToString().StartsWith("Nah_", StringComparison.Ordinal)));
        if (traeger?.Skin is null) return;
        sk.SetMeta("versehrung", true);
        if (an.Verband is { } bein)
        {
            var s = bein == Koerperseite.Links ? "_l" : "_r";
            var knochen = stadt ? "calf" + s : bein == Koerperseite.Links ? "LeftLowerLeg" : "RightLowerLeg";
            AnbauBinden(f, sk, traeger, stadt ? "figuren/versehrung/verband_stadt" : "figuren/versehrung/verband_probe", knochen,
                ("leinen" + s, LeinenMaterial(false)), ("kante" + s, LeinenMaterial(true)));
        }
        if (an.Klappe is { } auge && stadt)
        {
            var s = auge == Koerperseite.Links ? "_l" : "_r";
            _leder ??= new StandardMaterial3D { AlbedoColor = new Color(0.20f, 0.13f, 0.08f), Roughness = 0.78f };
            AnbauBinden(f, sk, traeger, "figuren/versehrung/klappe_stadt", "Head", ("schale" + s, _leder), ("riemen" + s, _leder));
        }
    }

    /// <summary>Leinen mit Webstruktur (lokal dreiplanar, wandert nicht über die Figur); die Umschlagkante dunkler.</summary>
    private static StandardMaterial3D LeinenMaterial(bool kante)
    {
        StandardMaterial3D Neu(float ton) => new()
        {
            AlbedoTexture = GD.Load<Texture2D>("res://assets/texturen/versehrung/leinen.png"), AlbedoColor = new Color(ton, ton, ton),
            Uv1Triplanar = true, Uv1WorldTriplanar = false, Uv1Scale = Vector3.One * 25f, Roughness = 0.95f,
        };
        return kante ? _leinenKante ??= Neu(0.70f) : _leinen ??= Neu(1f);
    }

    /// <summary>
    /// Ein Teil aus der Versehrungsdatei als Hautteil des Trägers: dieselbe Skin, alle Punkte zu 100 % am Knochen. Die Punkte liegen schon
    /// im Modellraum des Trägers (Ruhelage), wie die Kleidung (<see cref="KleiderNetz.Beine"/>).
    /// </summary>
    private void AnbauBinden(Figur f, Skeleton3D sk, MeshInstance3D traeger, string datei, string knochen, params (string Teil, Material Stoff)[] teile)
    {
        var bind = -1;
        var bone = sk.FindBone(knochen);
        for (var i = 0; i < traeger.Skin.GetBindCount() && bind < 0; i++)
            if (traeger.Skin.GetBindName(i) == knochen || traeger.Skin.GetBindBone(i) == bone) bind = i;
        if (bind < 0 || Modell(datei) is not { } szene) { GD.Print($"[versehrung] {datei}: Knochen {knochen} fehlt"); return; }
        var wurzel = szene.Instantiate<Node3D>();
        foreach (var (name, stoff) in teile)
        {
            if (wurzel.FindChild(name, true, false) is not MeshInstance3D quelle) continue;
            var netz = new ArrayMesh();
            for (var s = 0; s < quelle.Mesh.GetSurfaceCount(); s++)
            {
                var a = quelle.Mesh.SurfaceGetArrays(s);
                var n = a[(int)Mesh.ArrayType.Vertex].AsVector3Array().Length;
                var knochenFeld = new int[n * 4];
                var gewichte = new float[n * 4];
                for (var j = 0; j < n; j++) { knochenFeld[j * 4] = bind; gewichte[j * 4] = 1; }
                a[(int)Mesh.ArrayType.Bones] = knochenFeld;
                a[(int)Mesh.ArrayType.Weights] = gewichte;
                netz.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a);
                netz.SurfaceSetMaterial(s, stoff);
            }
            var teil = new MeshInstance3D { Name = "Versehrung_" + name, Mesh = netz, Skin = traeger.Skin, Skeleton = "..",
                CastShadow = traeger.CastShadow, MaterialOverlay = traeger.MaterialOverlay };
            sk.AddChild(teil);
            f.Teile.Add(teil);
        }
        wurzel.Free();
        GD.Print($"[versehrung] Figur {f.Nummer}: {datei.GetFile()} an {knochen} über {traeger.Name}");
    }
}
