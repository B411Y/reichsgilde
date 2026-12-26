using System.Reflection;
using System.Runtime.InteropServices;
using Godot;
using A = Godot.Mesh.ArrayType;

namespace Reichsgilde;

/// <summary>
/// Schreibt die echten Laufzeitnetze der Stadtkleidung samt Bindung und Gangposen auf die Platte, für Kontaktmessung und
/// Bildvergleich (tools/modelle/g1_kontakt_laufzeit.py, g1_bilder_laufzeit.py). Kein Teil des Spiels, läuft nur auf Aufruf:
/// <c>Godot --headless --path game --script res://scripts/Kleiderprobe.cs -- --kleiderprobe=ZIEL --arten=1,9 [--gang=0] [--phasen=24] [--koerper=ORDNER] [--masse=ORDNER]</c>.
/// Die letzten beiden prüfen Körperdateien und Maßsätze, die nicht im Spiel liegen.
/// <c>--kragendatei=1</c> schreibt statt der Netze je Körper ZIEL/kragen_&lt;id&gt;.json, oberteil_&lt;id&gt;.res und hals_&lt;id&gt;.res, siehe tools/modelle/g1_kragendatei.py.
/// Je Körper entsteht ZIEL/&lt;id&gt;_g&lt;gang&gt;.json (Verzeichnis) und .bin (Zahlen, 32 Bit). Vorhandene Dateien bleiben stehen.
/// </summary>
[GlobalClass]
public partial class Kleiderprobe : SceneTree
{
    private readonly System.Collections.Generic.List<object> _felder = [];
    private Stream _bin = Stream.Null;

    private void Schreiben<T>(string name, T[] werte) where T : unmanaged
    {
        var roh = MemoryMarshal.AsBytes<T>(werte);
        _felder.Add(new { name, ab = _bin.Position, bytes = roh.Length, art = typeof(T) == typeof(int) ? "<i4" : typeof(T) == typeof(byte) ? "u1" : "<f4", breite = typeof(T) == typeof(byte) ? 1 : Marshal.SizeOf<T>() / 4 });
        _bin.Write(roh);
    }

    // Erst im laufenden Baum, sonst fehlen _Ready der Achselsteuerung und die Weltlage.
    public override bool _Process(double delta)
    {
        try { Alles(); }
        catch (Exception e) { GD.PrintErr("[kleiderprobe] FEHLER " + e); Quit(1); return true; }
        GD.Print("[kleiderprobe] fertig");
        return true;
    }

    private void Alles()
    {
        string Wert(string name, string vorgabe) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..] ?? vorgabe;
        string ziel = Wert("kleiderprobe", "");
        if (ziel.Length == 0) throw new ArgumentException("--kleiderprobe=ZIEL fehlt");
        System.IO.Directory.CreateDirectory(ziel);
        int gang = int.Parse(Wert("gang", "0")), phasen = int.Parse(Wert("phasen", "24"));
        foreach (int art in Wert("arten", "0,1").Split(',').Select(int.Parse)) Einer(ziel, art, gang, phasen, Wert("koerper", ""), Wert("masse", ""));
    }

    private void Netz(string name, Mesh mesh, Skin? skin, Skeleton3D sk)
    {
        for (int i = 0; i < mesh.GetSurfaceCount(); i++)
        {
            var a = mesh.SurfaceGetArrays(i);
            string p = $"{name}/{i}/";
            var v = a[(int)A.Vertex].AsVector3Array();
            Schreiben(p + "v", v);
            Schreiben(p + "n", a[(int)A.Normal].AsVector3Array());
            Schreiben(p + "uv", a[(int)A.TexUV].AsVector2Array());
            Schreiben(p + "uv2", a[(int)A.TexUV2].AsVector2Array());
            if (a[(int)A.Custom0].VariantType != Variant.Type.Nil) Schreiben(p + "weg", a[(int)A.Custom0].AsFloat32Array());
            var index = a[(int)A.Index].AsInt32Array();
            Schreiben(p + "f", index.Length > 0 ? index : Enumerable.Range(0, v.Length).ToArray());
            Schreiben(p + "b", a[(int)A.Bones].AsInt32Array());
            Schreiben(p + "w", a[(int)A.Weights].AsFloat32Array());
            var formen = mesh.SurfaceGetBlendShapeArrays(i);
            for (int j = 0; j < formen.Count; j++) { Schreiben($"{p}form{j}", formen[j][(int)A.Vertex].AsVector3Array()); Schreiben($"{p}formn{j}", formen[j][(int)A.Normal].AsVector3Array()); }
            Schreiben(p + "relativ", [mesh is ArrayMesh { BlendShapeMode: Mesh.BlendShapeMode.Relative } ? 1 : 0]);
            Schreiben(p + "zone", [(mesh.SurfaceGetMaterial(i) as ShaderMaterial)?.GetShaderParameter("nahzone").AsInt32() ?? 0]);
        }
        if (skin == null) return;
        var platz = Enumerable.Range(0, skin.GetBindCount()).ToArray();
        Schreiben(name + "/skinb", platz.Select(b => skin.GetBindBone(b) >= 0 ? skin.GetBindBone(b) : sk.FindBone(skin.GetBindName(b))).ToArray());
        Schreiben(name + "/skint", platz.Select(b => skin.GetBindPose(b)).ToArray());
    }

    private void Einer(string ziel, int art, int gang, int phasen, string koerper, string masse)
    {
        var p = Stadtansicht.KleidprobeBauen(Root, art, gang, koerper, masse);
        string id = p.Mass.Koerper;
        if (OS.GetCmdlineUserArgs().Contains("--kragendatei=1"))
        {
            var kopfteil = KleiderKragen.Kopf(p.Rumpf);
            // Nur die Gugel liegt auf der Schulter, die Haube nicht.
            if (art % 2 == 0 && p.Mass.Kopfschnitt is { } schnitt)
            {
                kopfteil.Mesh = p.Kopfnetz;
                var anteile = KleiderKopfbindung.Rechnen(KleiderZubehoer.Schnittpunkte(schnitt), KleiderKragen.Bauen((ArrayMesh)p.Haut, kopfteil, p.Hautbindung!, p.Skelett, p.Mass).Item1);
                using var kopfdatei = new FileStream(System.IO.Path.Combine(ziel, KleiderKopfbindung.Datei(schnitt)), FileMode.CreateNew);
                System.Text.Json.JsonSerializer.Serialize(kopfdatei, anteile);
            }
            (p.Rumpf.Mesh, p.Rumpf.Skin, kopfteil.Mesh) = (p.Haut, p.Hautbindung, p.Kopfnetz);
            var fertig = KleiderNetz.OberteilBauen(p.Rumpf, new FigurenLod.Gewandsatz(art % 2 == 1, art % 2 == 1 ? 5 : 0), p.Mass, p.Kleid.Ruhe, p.Kleid.Erster, rechnen: true);
            KleiderVorrat.Schreiben(ziel, (ArrayMesh)p.Haut, p.Kopfnetz, fertig, (ArrayMesh)kopfteil.Mesh, p.Mass, p.Kleid.Ruhe);
            string Hash(string datei) => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.IO.File.ReadAllBytes(System.IO.Path.Combine(ziel, datei))));
            var plan = KleiderKragen.Rechnen((ArrayMesh)p.Haut, p.Kopfnetz, p.Hautbindung!, p.Skelett, p.Mass);
            plan.Bauart = KleiderKragenplan.Fassung;
            foreach (string datei in new[] { $"oberteil_{id}.res", $"hals_{id}.res" }) plan.Netze[datei] = Hash(datei);
            // Die Gugel hängt an diesem Körper, ihre Anteile gehören darum zum selben Satz
            if (art % 2 == 0 && p.Mass.Kopfschnitt is { } gugel) plan.Netze[KleiderKopfbindung.Datei(gugel)] = Hash(KleiderKopfbindung.Datei(gugel));
            string massdatei = $"kleidmass_{id}.json";
            plan.Netze[massdatei] = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(Godot.FileAccess.GetFileAsString("res://daten/" + massdatei).Replace("\r", ""))));
            using var ausgabe = new FileStream(System.IO.Path.Combine(ziel, $"kragen_{id}.json"), FileMode.CreateNew);
            System.Text.Json.JsonSerializer.Serialize(ausgabe, plan);
            GD.Print($"[kleiderprobe] {id} Kragenplan: {plan.Punkte} Punkte, {plan.Kanten.Sum(k => k.Length / 3)} geteilte Kanten");
            p.Modell.QueueFree();
            return;
        }
        string stamm = System.IO.Path.Combine(ziel, $"{id}_g{gang}");
        _felder.Clear();
        using (_bin = new FileStream(stamm + ".bin", FileMode.CreateNew))
        {
            Netz("haut", p.Haut, p.Hautbindung, p.Skelett);
            foreach (var teil in p.Koerper.Where(t => t != p.Rumpf)) Netz("koerper:" + teil.Name, teil.Mesh, teil.Skin, p.Skelett);
            Netz("kleid:oberteil", p.Rumpf.Mesh, p.Rumpf.Skin, p.Skelett);
            foreach (var teil in p.Kleid.Teile) Netz("kleid:" + teil.Name, teil.Mesh, teil.Skin, p.Skelett);
            Schreiben("ruhe", Enumerable.Range(0, p.Skelett.GetBoneCount()).Select(p.Skelett.GetBoneGlobalRest).ToArray());
            // Erst Ruhelage, dann die Gangphasen ohne Feder, danach zwei Runden mit Feder aus Vorwärtsfahrt.
            void Pose(string name)
            {
                p.Achseln.Aktualisieren();
                Schreiben(name + "/pose", Enumerable.Range(0, p.Skelett.GetBoneCount()).Select(p.Skelett.GetBoneGlobalPose).ToArray());
                Schreiben(name + "/form", Enumerable.Range(0, p.Rumpf.GetBlendShapeCount()).Select(p.Rumpf.GetBlendShapeValue).ToArray());
            }
            p.Skelett.ResetBonePoses();
            Pose("ruhelage");
            for (int j = 0; j < phasen; j++)
            {
                p.Spieler.Seek(j * p.Dauer / phasen, true);
                p.Kleid.Stellen(j / (double)phasen, 1, 0);
                Pose($"gang{j}");
            }
            // Stand wie bei wartenden Bürgern, dazu das Nicken der Kopfregung (bis 6 Grad) und das weite der Kopfprobe (18 Grad), je vor und zurück.
            foreach (int grad in new[] { 0, 6, -6, 18, -18 })
            {
                for (int b = 0; b < p.Stand.Length; b++) p.Skelett.SetBonePose(b, p.Stand[b]);
                int kopfknochen = p.Skelett.FindBone("Head");
                var eltern = p.Skelett.GetBoneGlobalPose(p.Skelett.GetBoneParent(kopfknochen));
                var lage = p.Skelett.GetBoneGlobalPose(kopfknochen);
                lage.Basis = new Basis(Vector3.Right, Mathf.DegToRad(grad)) * lage.Basis;
                p.Skelett.SetBonePose(kopfknochen, eltern.AffineInverse() * lage);
                p.Kleid.Stellen(0, 0, 0);
                Pose(grad == 0 ? "stand" : $"nick{grad}");
            }
            p.Kleid.Feder.Reset();
            p.Kleid.ZipfelStart();
            p.Kleid.Feder.Aktiv = true;
            double dt = p.Dauer / phasen;
            // Die gebackene Fassung noch einmal von Hand, weil Fertig() die Rohdaten freigibt. Bild j gehört zu feder<j>.
            var teile = p.Kleid.Teile.Append(p.Rumpf).ToArray();
            var vat = new KleiderVat(teile, p.Skelett, new FigurenLod.Gewandsatz(art % 2 == 1, art % 2 == 1 ? 5 : 0), p.Mass, new Vector3[phasen][]);
            for (int j = 0; j < phasen * 3; j++)
            {
                p.Modell.Position = new Vector3(0, 0, (float)(j * dt * 1.2));
                p.Spieler.Seek(j % phasen * dt, true);
                p.Kleid.Stellen(j % phasen / (double)phasen, 1, (float)dt);
                if (j < phasen * 2) continue;
                Pose($"feder{j - phasen * 2}");
                vat.Backen(j - phasen * 2, p.Skelett);
            }
            object? Feld(string n) => typeof(KleiderVat).GetField(n, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(vat);
            Schreiben("vat/lage", (byte[])Feld("_lage")!);
            Schreiben("vat/richtung", (byte[])Feld("_richtung")!);
            Netz("vat", (ArrayMesh)Feld("_netz")!, null, p.Skelett);
            GD.Print($"[kleiderprobe] {id} Gang {gang}: {_bin.Position / 1024} KiB");
        }
        using var kopf = new FileStream(stamm + ".json", FileMode.CreateNew);
        System.Text.Json.JsonSerializer.Serialize(kopf, new { id, gang, phasen, knochen = Enumerable.Range(0, p.Skelett.GetBoneCount()).Select(b => p.Skelett.GetBoneName(b).ToString()), felder = _felder });
        // Eine Bildzeile der Fernfassung füllen (Median aus elf)
        double zeile;
        {
            var teile = p.Kleid.Teile.Append(p.Rumpf).ToArray();
            var vat = new KleiderVat(teile, p.Skelett, new FigurenLod.Gewandsatz(art % 2 == 1, art % 2 == 1 ? 5 : 0), p.Mass, new Vector3[1][]);
            zeile = Enumerable.Range(0, 11).Select(_ =>
            {
                var uhr = System.Diagnostics.Stopwatch.StartNew();
                vat.Backen(0, p.Skelett);
                return uhr.Elapsed.TotalMilliseconds;
            }).Order().ElementAt(5);
        }
        // Kosten des Oberteils: neu gebaut und aus dem Vorrat (Median aus elf Läufen, die ersten zwei wärmen auf).
        double Zeit(Action lauf)
        {
            var werte = new System.Collections.Generic.List<double>();
            for (int j = 0; j < 13; j++)
            {
                (p.Rumpf.Mesh, p.Rumpf.Skin, KleiderKragen.Kopf(p.Rumpf).Mesh) = (p.Haut, p.Hautbindung, p.Kopfnetz);
                var uhr = System.Diagnostics.Stopwatch.StartNew();
                lauf();
                if (j > 1) werte.Add(uhr.Elapsed.TotalMilliseconds);
            }
            return werte.Order().ElementAt(5);
        }
        var satz = new FigurenLod.Gewandsatz(art % 2 == 1, art % 2 == 1 ? 5 : 0);
        double neu = Zeit(() => KleiderNetz.OberteilBauen(p.Rumpf, satz, p.Mass, p.Kleid.Ruhe, p.Kleid.Erster));
        double vorrat = Zeit(() => KleiderNetz.Oberteil(p.Rumpf, satz, p.Mass, p.Kleid.Ruhe, p.Kleid.Erster));
        GD.Print($"[kleiderprobe] {id} Oberteil neu {neu:F2} ms, aus dem Vorrat {vorrat:F3} ms, eine Bildzeile der Fernfassung {zeile:F2} ms");
        p.Modell.QueueFree();
    }
}
