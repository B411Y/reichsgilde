using Godot;
using Reichsgilde.Core;

namespace Reichsgilde;

// ═════════════════════════════════════════════════════════════════════════════
//  Raumfiguren mit Stufe-20-Körper (N2-12, Weg 2)
//
//  Ein Körper, ein Kopf, ein Skelett. Anders als auf der Straße (Stadtansicht.Koerper.cs) hängt kein Arbeitsmodell darunter und es gibt
//  keine Fernfassung. Die Haltungen kommen aus figuren/bewegungen/<id>.glb (tools/modelle/raumbewegungen.py, raumhaltung_frau.py), der Saum im Sitzen aus
//  daten/raumsitz_<id>.json. Wer so gebaut wird, entscheidet RaumfigurWahl. Bisher: Menschenmann und Menschenfrau in der Wohnstube.
// ═════════════════════════════════════════════════════════════════════════════

public partial class Stadtansicht
{
    /// <summary>Was eine Raumfigur zusätzlich zum <see cref="Figur"/>-Satz braucht. <paramref name="Reihe"/> verteilt die Figuren auf verschiedene Bilder.</summary>
    private sealed record Raumkoerper(string Datei, Skeleton3D Skelett, KleiderTraeger Kleid, int Reihe);

    private int _raumReihe, _raumTeiler = 1;
    private double _raumBildzeit = 1 / FigurenLod.RaumHaltungen;

    /// <summary>Name der Bibliothek im AnimationPlayer. Die Gangclips der Körperdatei bleiben daneben unbenutzt.</summary>
    private const string Raumclips = "Raum";

    private readonly Dictionary<string, Raumsitz> _raumsitze = new();

    /// <summary>
    /// Setzt eine Person mit dem Körper <paramref name="koerper"/> ein. Fehlt ein Pflichtteil, meldet sie einen Fehler und bleibt weg, die alte Figur
    /// springt nicht ein.
    /// </summary>
    private Figur? RaumfigurEinsetzen(Node3D eltern, FigurRezept r, string koerper, string bewegung, float takt, float vorderkante)
    {
        var art = System.Array.FindIndex(Koerperarten, k => k?.Datei == koerper);
        var clips = GD.Load<AnimationLibrary>($"res://assets/modelle/figuren/bewegungen/{koerper}.glb");
        var sitzdatei = $"res://daten/raumsitz_{koerper}.json";
        if (art < 0 || FigurenLod.Gewand(art) is not { } satz || Koerperarten[art] is not { } daten || !KoerperDa(daten) || clips is null || !clips.HasAnimation(bewegung) || !Godot.FileAccess.FileExists(sitzdatei))
        {
            GD.PushError($"[raumfigur] {r.Kennung}: Körper {koerper}, Clip {bewegung} oder Sitzmaße fehlen");
            return null;
        }
        if (!_raumsitze.TryGetValue(koerper, out var sitz))
        {
            // Eine nicht lesbare Datei liefert leeren Text und scheitert hier ebenso.
            if (Raumsitz.LesenOderNull(Godot.FileAccess.GetFileAsString(sitzdatei), out var fehler) is not { } gelesen)
            {
                GD.PushError($"[raumfigur] {r.Kennung}: {sitzdatei} ist defekt oder nicht lesbar: {fehler}");
                return null;
            }
            _raumsitze[koerper] = sitz = gelesen;
        }
        var sitzt = bewegung == "Sitzen";

        var (modell, skelett, spieler, teile, rumpf, hand) = KoerperLaden(koerper);
        eltern.AddChild(modell);
        foreach (var name in clips.GetAnimationList()) clips.GetAnimation(name).LoopMode = Animation.LoopModeEnum.Linear;
        spieler.AddAnimationLibrary(Raumclips, clips);
        skelett.ResetBonePoses();
        hand?.FingerStellen();
        if (r.Frau)
        {
            // Gefaltete Hände: Die rechte liegt auf der linken. Die Arme stehen im Clip genau dafür (tools/modelle/haende/falten.py).
            hand?.Stellen("Gefaltet", seiten: "l");
            hand?.Stellen("Gefaltet oben", seiten: "r");
        }
        else if (sitzt) hand?.Stellen("Faust"); // die Hände liegen als Faust auf den Schenkeln, gestreckte Finger steckten 3 cm in der Tischplatte
        var haube = r.Frau && r.Tracht.Kopf == Kopfbedeckung.Haube; // wie draußen: langes Haar und Zöpfe hängen darunter heraus
        var kleid = new KleiderTraeger(modell, skelett, rumpf, spieler, 0, [], satz, null, KleidmassFuer(koerper), KleiderKatalog.Wahl(r.Nummer, Streuung),
            raum: true, sitz: sitzt ? sitz : null, haube: haube);
        var figur = new Figur
        {
            Modell = modell, Spieler = spieler, Nummer = r.Nummer, Probe = true, ProbeArt = art, ProbeInnen = true,
            Beinfaktor = 1, Kniehoehe = sitz.Gesaess + 0.02f, // SitzHoehe zieht die 2 cm wieder ab
            Raum = new Raumkoerper(koerper, skelett, kleid, _raumReihe++),
        };
        foreach (var teil in teile)
        {
            if (Gesichtsdetail(teil)) teil.VisibilityRangeEnd = ProbeEgoNahRadius;
            if (teil.Name.ToString() is var name && (name.Contains("_Zaehne_") || name.EndsWith("_Zunge"))) teil.Visible = false; // Sitzen und Stehen halten den Mund geschlossen
            figur.Teile.Add(teil);
        }
        figur.Teile.AddRange(kleid.Teile);
        if (r.Tracht.Gewand is { } farbe) GewandFaerben(Farbe(farbe), rumpf, kleid.Saum);
        // Ohne Haube ist der Kopf frei (das Barett bleibt draußen): das volle Haar der Person, mit TressFX, sonst als Karten.
        var frisur = KopfVorschau.FormFuer(HaarSitze[art].Gruppe, r.Erbgut.SichtbarerWert("frisur"));
        FrisurAnlegen(figur, skelett, frisur, HaarFarbe.Kopfhaar(r), innen: true, nah: true, haube ? HaarRuhe.Schnitt.Haube : HaarRuhe.Schnitt.Frei);
        VersehrungAnlegen(figur, r.Versehrung, rumpf);
        if (sitzt) modell.Position = new Vector3(-sitz.Huefte[0], 0, sitz.Vorruecken(vorderkante) - sitz.Huefte[1]); // Hüfte über den Sitzpunkt, Blick nach +Z
        BewegungSetzen(figur, bewegung, takt);
        GD.Print(FormattableString.Invariant($"[raumfigur] {r.Kennung} {r.Rolle}: {koerper} {bewegung} {figur.Dauer:0.00} s, Frisur {frisur}{(haube ? " unter der Haube" : "")}, {figur.Teile.Count} Teile, Gewand {(r.Tracht.Gewand is null ? "Katalog" : "Hausfarbe")}, Skelette {eltern.FindChildren("*", nameof(Skeleton3D), true, false).Count}"));
        return figur;
    }

    /// <summary>Wollstoff in einer festen Farbe (Hausfarbe des Oberhaupts) statt der fünf Katalogtöne. Webmuster, Borten und Hemd bleiben.</summary>
    private static void GewandFaerben(Color farbe, params MeshInstance3D[] teile)
    {
        var c = farbe.SrgbToLinear();
        var ton = Enumerable.Repeat(new Vector4(c.R, c.G, c.B, 1), 5).ToArray();
        foreach (var teil in teile)
            for (var i = 0; i < teil.Mesh.GetSurfaceCount(); i++)
            {
                if (teil.Mesh.SurfaceGetMaterial(i) is not ShaderMaterial stoff) continue;
                var eigen = (ShaderMaterial)stoff.Duplicate(); // das Oberteil gehört allen Figuren dieses Körpers
                eigen.SetShaderParameter("palette3", ton);
                teil.SetSurfaceOverrideMaterial(i, eigen);
            }
    }

    private static void RaumBewegungSetzen(Figur f, string bewegung)
    {
        if (f.Bewegung == bewegung) return;
        f.Bewegung = f.KiKlip = bewegung;
        f.Spieler.Play($"{Raumclips}/{bewegung}");
        f.Dauer = System.Math.Max(0.1, f.Spieler.GetAnimation($"{Raumclips}/{bewegung}").Length);
        f.Phase = (Streuung(f.Nummer, 131) & 0xFFFF) / 65536.0 * f.Dauer;
        f.Langsam = true;
        RaumPoseStellen(f, f.Raum!); // sofort, auch in der Pause
        f.Neu = false; // die Pose steht, das erste sichtbare Bild muss sie nicht noch einmal rechnen
    }

    private static void RaumPoseStellen(Figur f, Raumkoerper raum)
    {
        f.Spieler.Seek(f.Phase, true);
        raum.Kleid.RaumStellen();
    }
}
