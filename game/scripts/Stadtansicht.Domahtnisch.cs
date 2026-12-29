using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;

namespace Reichsgilde;

/// <summary>
/// Die ahtnische Einrichtung eines Doms (Entwurf C „Von der Nacht in den Morgen“) – Teil der <c>partial class Stadtansicht</c>.
/// Orte und Kerzen stehen in <c>game/daten/dom_ahtnisch.json</c> (Godot-Meter im Raum des Doms); zunächst nur der Kölner Dom.
/// Sie entsteht erst, wenn man einen ahtnischen Dom betritt, und wird danach nur ein- und ausgeblendet.
/// </summary>
public partial class Stadtansicht
{
    private const string DomAhtnischPlan = "res://daten/dom_ahtnisch.json";
    private const string DomAhtnischOrdner = "gebaeude/neubau/ahtnisch/";

    /// <param name="Wurzel">Knoten <c>Einrichtung_Ahtnisch</c> unter dem Raum.</param>
    /// <param name="Aus">Stücke der festen Einrichtung, die im ahtnischen Dom weggehen.</param>
    /// <param name="Geistlicher">Festes Netz ohne Skelett (null: keiner), <paramref name="Atem"/> seine Netze mit dem Formschlüssel „Atem“.</param>
    /// <param name="Arme">Unterarme und Hände aus dem Baukasten (<see cref="DomBetendeArme"/>).</param>
    /// <param name="Hand">Hautstoffe von Unterarmen und Händen, sie bekommen den Hautton des Kopfs.</param>
    private sealed record DomAhtnisch(Node3D Wurzel, List<Node3D> Aus, Node3D? Geistlicher, List<(MeshInstance3D Netz, int Form)> Atem, Node3D? Arme, ShaderMaterial[] Hand)
    {
        /// <summary>Kopf mit Haar und Bart unter <c>Kopf_Sitz</c>, folgt dem Atem (Stadtansicht.Domgeistlicher.cs).</summary>
        public Node3D? Kopf { get; set; }
        public Domgeistlicher? Person { get; set; }
        /// <summary>Wovon die Person abhängt; solange es gleich bleibt, wird nichts gerechnet.</summary>
        public (Reichsgilde.Core.Dynastie.Person? Amt, Reichsgilde.Core.Glaube.Konfession? Glaube, bool Alt)? Stand { get; set; }
        /// <summary>Haar und Bart, die noch fehlen: Im Schwarzen der Blende kommen sie ein Bild nach dem Kopf.</summary>
        public Action? HaarOffen { get; set; }
        /// <summary>Zuletzt gesetzter Atemwert; in der Pause bleibt er gleich und nichts wird neu gesetzt.</summary>
        public float Wert { get; set; } = -1f;
    }

    private const float DomAhtnischAtemSekunden = 4.5f;

    /// <summary>Atmen, nur solange die Spielzeit läuft (<c>_animationszeit</c> steht in der Pause).</summary>
    private void DomAhtnischAtmen(DomAhtnisch d)
    {
        if (d.Geistlicher is not { } mann || !mann.IsVisibleInTree()) return;
        var wert = 0.5f + 0.5f * Mathf.Sin(Mathf.Tau * (float)(_animationszeit / DomAhtnischAtemSekunden));
        if (wert == d.Wert) return;
        d.Wert = wert;
        foreach (var (netz, form) in d.Atem) netz.SetBlendShapeValue(form, wert);
        if (d.Arme is { } arme) arme.Position = new Vector3(0f, 0.003f * wert, 0f);
        if (d.Kopf is { } kopf) kopf.Position = new Vector3(0f, 0.003f * wert / kopf.GetParent<Node3D>().Scale.Y, 0f);
    }

    /// <summary>
    /// Der Geistliche: Netz aus <c>geistlicher.glb</c> (nur das Gewand). Unterarme und Hände kommen aus dem
    /// Stadtkörper <c>e_m1</c> und der gemeinsamen Handdatei. Der Kopf kommt danach auf den Knoten <c>Kopf_Sitz</c> (Stadtansicht.Domgeistlicher.cs).
    /// </summary>
    private (Node3D Figur, List<(MeshInstance3D, int)> Atem, Node3D Arme, ShaderMaterial[] Hand) DomAhtnischGeistlicher(Node3D wurzel, JsonElement plan, StandardMaterial3D atlas)
    {
        var datei = DomAhtnischOrdner + plan.GetProperty("datei").GetString();
        var szene = Modell(datei) ?? throw new InvalidOperationException($"{datei} lädt nicht");
        var figur = szene.Instantiate<Node3D>();
        figur.Position = DomAhtnischOrt(plan.GetProperty("ort"));
        figur.RotationDegrees = new Vector3(0, plan.GetProperty("drehung").GetSingle(), 0);
        wurzel.AddChild(figur);

        StandardMaterial3D Stoff(string bild, float rau) => new()
        {
            AlbedoTexture = Vorladen.Laden<Texture2D>($"res://assets/modelle/{DomAhtnischOrdner}{bild}.png"),
            Metallic = 0f, Roughness = rau, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
        var kleid = Stoff("kleid", 0.78f);
        var aermel = Stoff("aermel", 0.78f);

        var atem = new List<(MeshInstance3D, int)>();
        foreach (var teil in figur.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
        {
            if (teil.Mesh is not ArrayMesh netz || teil.Name == "Halsansatz") continue;
            for (var i = 0; i < netz.GetSurfaceCount(); i++)
            {
                var name = netz.SurfaceGetMaterial(i)?.ResourceName ?? "";
                Material? stoff = name.StartsWith("Gewand_kleid", StringComparison.Ordinal) || name.StartsWith("Kleid", StringComparison.Ordinal) ? kleid
                    : name.StartsWith("Gewand_aermel", StringComparison.Ordinal) || name.StartsWith("Aermel", StringComparison.Ordinal) ? aermel
                    : name is "Gold" or "Ahtnisch" ? atlas
                    : null;
                if (stoff is null && name is not ("Guertel" or "Futter")) // diese beiden tragen ihre Farbe in der Datei
                {
                    GD.PushWarning($"Dom ahtnisch: Stoff {name} des Geistlichen fehlt.");
                    stoff = new StandardMaterial3D { Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = Colors.Transparent };
                }
                if (stoff is not null) teil.SetSurfaceOverrideMaterial(i, stoff); // sonst bleibt die einfarbige Fläche der Datei (Futter, Leinen)
            }
            var form = teil.FindBlendShapeByName("Atem");
            if (form >= 0) atem.Add((teil, form));
        }

        var (arme, haut) = DomBetendeArme();
        figur.AddChild(arme);
        return (figur, atem, arme, haut);
    }

    // Betende Haltung der linken Seite in Metern im Raum der Figur, rechts gespiegelt. Handgelenk und Fingerrichtung gehören zur Haltung „Beten“ und
    // kommen mit ihr aus tools/modelle/haende/beten.py: Ballen und alle vier Finger liegen an der Ebene x = 0, ohne ineinander zu stecken.
    // Der Unterarm verschwindet im weiten Ärmel des Gewands.
    private static readonly Vector3 DomSchulter = new(0.2f, 1.55f, -0.05f), DomEllbogen = new(0.215f, 1.235f, 0.046f), DomHandgelenk = new(0.04991f, 1.385f, 0.140f), DomFinger = new(-0.2419f, 0.8997f, 0.3635f);

    /// <summary>
    /// Unterarme und Hände des Geistlichen aus denselben Dateien wie in der Stadt: das Skelett und die Unterarme von <c>e_m1</c>, die Hände aus
    /// <see cref="Handansatz"/>. Vom Körper bleiben nur die Dreiecke an Unterarm und Hand, alles andere trägt das Gewand.
    /// </summary>
    private (Node3D Arme, ShaderMaterial[] Haut) DomBetendeArme()
    {
        const string koerper = "figuren/koerper/e_m1";
        var modell = (Modell(koerper) ?? throw new InvalidOperationException("Körper e_m1 lädt nicht")).Instantiate<Node3D>();
        var teile = modell.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>().ToArray();
        var sk = modell.FindChildren("*", nameof(Skeleton3D), true, false).OfType<Skeleton3D>().Single();
        var rumpf = teile.Single(t => t.FindBlendShapeByName("Achsel_l") >= 0);
        var hand = Handansatz.Setzen(sk, System.IO.Path.GetFileName(koerper), rumpf) ?? throw new InvalidOperationException("Hand für e_m1 fehlt");
        hand.Stellen("Beten");
        foreach (var teil in teile.Where(t => t != rumpf)) teil.Free();

        var a = rumpf.Mesh.SurfaceGetArrays(0);
        // Der Arm läuft im Ärmel bis in den Oberarm weiter, damit nirgends ein Ende zu sehen ist. Dort ist der Ärmel eng: Ab der Mitte des
        // Unterarms wird der verdeckte Teil schlanker, sonst käme der Ellbogen durch den Stoff (Ruhelage, Arme waagerecht, Meter von der Mitte).
        var (orte, ecken) = (a[(int)Mesh.ArrayType.Vertex].AsVector3Array(), a[(int)Mesh.ArrayType.Index].AsInt32Array());
        Vector3 Ruheort(string knochen) => sk.GetBoneGlobalRest(sk.FindBone(knochen)).Origin;
        bool Arm(int ecke) => Mathf.Abs(orte[ecke].X) > .38f;
        var schlank = Array.ConvertAll(orte, v =>
        {
            float x = Mathf.Abs(v.X);
            if (x is < .37f or > .6f) return v;
            var seite = v.X > 0 ? "_l" : "_r";
            var (schulter, ellbogen, gelenk) = (Ruheort("upperarm" + seite), Ruheort("lowerarm" + seite), Ruheort("hand" + seite));
            var (von, bis) = x < Mathf.Abs(ellbogen.X) ? (schulter, ellbogen) : (ellbogen, gelenk);
            var achse = von.Lerp(bis, (v.X - von.X) / (bis.X - von.X));
            return achse + (v - achse) * Mathf.Lerp(.4f, 1f, Mathf.SmoothStep(.5f, .6f, x));
        });
        a[(int)Mesh.ArrayType.Vertex] = schlank;
        // Tief im Ärmel trifft der Arm auf das Futter. Dort liegt er im selben Schatten wie der Stoff, die Kante bleibt unsichtbar.
        a[(int)Mesh.ArrayType.Color] = Array.ConvertAll(orte, v => new Color(.1f, .07f, .04f).Lerp(Colors.White, Mathf.SmoothStep(.53f, .68f, Mathf.Abs(v.X))));
        a[(int)Mesh.ArrayType.Index] = ecken.Chunk(3).Where(d => d.All(Arm)).SelectMany(d => d).ToArray();
        var haut = DomHandstoff((BaseMaterial3D)rumpf.Mesh.SurfaceGetMaterial(0));
        haut.SetShaderParameter("ecken_toenung", true);
        var netz = new ArrayMesh();
        netz.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a);
        netz.SurfaceSetMaterial(0, haut);
        rumpf.Mesh = netz;

        // Erst im Szenenbaum: Davor merkt sich das Skelett neue Haltungen, rechnet schon abgefragte Lagen aber nicht neu, die Arme stünden waagerecht ab.
        modell.Ready += () =>
        {
            hand.FingerStellen();
            foreach (var (seite, x) in new[] { ("l", 1f), ("r", -1f) })
            {
                Vector3 S(Vector3 v) => new(v.X * x, v.Y, v.Z);
                Basis Achsen(Vector3 laengs) // Achsen der Armknochen: y zu den Fingern, z zum Daumen
                {
                    var y = S(laengs).Normalized();
                    var quer = (Vector3.Left - y * y.Dot(Vector3.Left)).Normalized();
                    return new Basis(quer, y, quer.Cross(y));
                }
                int ober = sk.FindBone("upperarm_" + seite), unter = sk.FindBone("lowerarm_" + seite);
                var (oben, unten) = (sk.GetBoneGlobalRest(ober), sk.GetBoneGlobalRest(unter));
                var arm = Achsen(DomHandgelenk - DomEllbogen);
                var hinauf = S(DomEllbogen - DomSchulter).Normalized();
                var oberarm = arm * unten.Basis.Inverse() * oben.Basis; // am Ellbogen nur geknickt, nicht verdreht
                oberarm = new Basis(new Quaternion(oberarm.Y.Normalized(), hinauf)) * oberarm;
                sk.SetBoneGlobalPose(ober, new Transform3D(oberarm, S(DomEllbogen) - hinauf * oben.Origin.DistanceTo(unten.Origin)));
                sk.SetBoneGlobalPose(unter, new Transform3D(arm, S(DomEllbogen)));
                sk.SetBoneGlobalPose(sk.FindBone("hand_" + seite), new Transform3D(Achsen(DomFinger), S(DomHandgelenk)));
            }
        };
        return (modell, [haut, .. hand.Umfaerbbar(DomHandbezug)]);
    }

    private static Vector3 DomAhtnischOrt(JsonElement o) => new(o[0].GetSingle(), o[1].GetSingle(), o[2].GetSingle());

    /// <summary>Nahes Bild (72 Linien) mit dem fernen (24 Linien) als Mip-Stufe 4: so flimmert das Tuch in der Ferne nicht.</summary>
    private static ImageTexture DomAhtnischTuchbild()
    {
        static Image Lesen(string name)
        {
            var bild = Vorladen.Laden<Texture2D>($"res://assets/modelle/{DomAhtnischOrdner}{name}.png")!.GetImage();
            bild.Convert(Image.Format.Rgba8);
            bild.GenerateMipmaps();
            return bild;
        }
        var nah = Lesen("tuch_nah");
        var fern = Lesen("tuch_fern");
        var daten = nah.GetData();
        fern.GetData().CopyTo(daten, (int)nah.GetMipmapOffset(4));
        return ImageTexture.CreateFromImage(Image.CreateFromData(nah.GetWidth(), nah.GetHeight(), true, Image.Format.Rgba8, daten));
    }

    /// <summary>
    /// Wandhalter an den Säulen im Mittelschiff: ein Netz als <see cref="MultiMeshInstance3D"/> (ein Zeichenaufruf, ohne Schattenwurf). An jedem
    /// Docht entsteht ein Anker <c>Feuer_Saeule_n</c> für Flamme und Licht aus den Kerzen des Plans.
    /// </summary>
    private void DomAhtnischHalter(Node3D wurzel, JsonElement plan)
    {
        var datei = DomAhtnischOrdner + plan.GetProperty("datei").GetString();
        var szene = Modell(datei) ?? throw new InvalidOperationException($"{datei} lädt nicht");
        var vorlage = szene.Instantiate<Node3D>();
        var netz = vorlage.FindChildren("*", nameof(MeshInstance3D), true, false).Prepend(vorlage).OfType<MeshInstance3D>().FirstOrDefault()?.Mesh;
        vorlage.Free();
        if (netz is null) throw new InvalidOperationException($"{datei} hat kein Netz");
        var orte = plan.GetProperty("orte").EnumerateArray().ToList();
        var docht = DomAhtnischOrt(plan.GetProperty("docht"));
        var viele = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = netz, InstanceCount = orte.Count };
        for (var i = 0; i < orte.Count; i++)
        {
            var o = orte[i];
            var lage = new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(o[3].GetSingle())), DomAhtnischOrt(o));
            viele.SetInstanceTransform(i, lage);
            wurzel.AddChild(new Node3D { Name = $"Feuer_Saeule_{i + 1}", Position = lage * docht });
        }
        wurzel.AddChild(new MultiMeshInstance3D
        {
            Name = "Wandhalter", Multimesh = viele, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride = new StandardMaterial3D { VertexColorUseAsAlbedo = true, Metallic = 0f, Roughness = 0.6f },
        });
    }

    private static void DomAhtnischStoff(Node wurzel, Material stoff)
    {
        foreach (var teil in wurzel.FindChildren("*", nameof(MeshInstance3D), true, false).Prepend(wurzel).OfType<MeshInstance3D>())
            for (var i = 0; i < (teil.Mesh?.GetSurfaceCount() ?? 0); i++) teil.SetSurfaceOverrideMaterial(i, stoff);
    }

    /// <summary>
    /// Baut die Einrichtung unter <paramref name="raum"/>. Erst wird der ganze Plan geprüft; gezeigt und zurückgegeben wird sie nur, wenn jedes
    /// Teil gebaut ist. null: für diesen Dom gibt es keine oder etwas fehlt; dann bleibt der Dom ganz, wie er ist.
    /// </summary>
    private DomAhtnisch? DomAhtnischBauen(Node3D raum, string dom, DomKoelnLicht? domlicht, Reichsgilde.Core.Wirtschaft.Stadtwirtschaft w)
    {
        Node3D? wurzel = null;
        try
        {
            using var dok = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(DomAhtnischPlan));
            if (!dok.RootElement.GetProperty("dome").TryGetProperty(dom, out var plan)) return null;
            if (Domeinrichtung.AhtnischPlanfehler(plan, d => ResourceLoader.Exists($"res://assets/modelle/{DomAhtnischOrdner}{d}")) is { } fehler)
                throw new InvalidOperationException(fehler);
            var anfang = Time.GetTicksUsec();
            wurzel = new Node3D { Name = "Einrichtung_Ahtnisch" };
            var atlas = new StandardMaterial3D
            {
                ResourceName = "Ahtnisch", AlbedoTexture = Vorladen.Laden<Texture2D>($"res://assets/modelle/{DomAhtnischOrdner}ahtnisch_albedo.png"),
                Metallic = 0f, Roughness = 0.42f,
            };
            Node3D Teil(string datei) => (Modell(DomAhtnischOrdner + datei) ?? throw new InvalidOperationException($"{datei} lädt nicht"))
                .Instantiate<Node3D>();
            Node3D Gestellt(JsonElement eintrag)
            {
                var modell = Teil(eintrag.GetProperty("datei").GetString()!);
                modell.Position = DomAhtnischOrt(eintrag.GetProperty("ort"));
                wurzel.AddChild(modell);
                return modell;
            }

            var tuch = Gestellt(plan.GetProperty("tuch"));
            var stange = tuch.FindChild("Stange", true, false) ?? throw new InvalidOperationException("Tuch ohne Stange");
            var bahn = tuch.FindChild("Tuch", true, false) ?? throw new InvalidOperationException("Tuch ohne Bahn");
            DomAhtnischStoff(stange, atlas);
            DomAhtnischStoff(bahn, new StandardMaterial3D
            {
                ResourceName = "Tuch", AlbedoTexture = DomAhtnischTuchbild(), Metallic = 0f, Roughness = 0.55f,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled, TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmaps,
            });

            // Leuchter: eine Datei mit den drei Größen; je Stück bleibt nur die genannte, ihr Docht bekommt den Namen aus den Kerzen
            var dochte = plan.GetProperty("kerzen").EnumerateArray().Select(k => k.GetProperty("docht").GetString()!).ToList();
            var nummer = 0;
            foreach (var leuchter in plan.GetProperty("leuchter").EnumerateArray())
            {
                var modell = Teil("leuchter");
                var groesse = leuchter[0].GetString()!;
                wurzel.AddChild(modell);
                foreach (var kind in modell.GetChildren().OfType<Node3D>().Where(k => k.Name != groesse).ToList()) kind.Free();
                modell.Position = new Vector3(leuchter[1].GetSingle(), leuchter[2].GetSingle(), leuchter[3].GetSingle());
                DomAhtnischStoff(modell, atlas);
                if (nummer < dochte.Count && modell.FindChild("Anker_Kerze*", true, false) is { } anker) anker.Name = dochte[nummer];
                nummer++;
            }
            DomAhtnischHalter(wurzel, plan.GetProperty("halter"));
            DomAhtnischStoff(Gestellt(plan.GetProperty("altar")), new StandardMaterial3D
            {
                ResourceName = "Altar", AlbedoTexture = Vorladen.Laden<Texture2D>($"res://assets/modelle/{DomAhtnischOrdner}altar_albedo.png"),
                Metallic = 0f, Roughness = 0.34f,
            });
            var geistlicher = DomAhtnischGeistlicher(wurzel, plan.GetProperty("geistlicher"), atlas);
            foreach (var docht in dochte)
                if (wurzel.FindChild(docht, true, false) is null) throw new InvalidOperationException($"Kerzenanker {docht} fehlt");

            var aus = new List<Node3D>();
            foreach (var name in plan.GetProperty("aus").EnumerateArray())
                if (raum.FindChild(name.GetString()!, true, false) is Node3D stueck) aus.Add(stueck);
                else throw new InvalidOperationException($"{name.GetString()} fehlt in der festen Einrichtung");
            wurzel.Visible = false;
            raum.AddChild(wurzel); // Lichter mit eigenem Ort brauchen den Raum
            var fertig = new DomAhtnisch(wurzel, aus, geistlicher.Figur, geistlicher.Atem, geistlicher.Arme, geistlicher.Hand);
            DomGeistlicherNachfuehren(fertig, w);
            GD.Print($"[domahtnisch] {dom}: {nummer} Leuchter, {aus.Count} Stücke aus, {(Time.GetTicksUsec() - anfang) / 1000} ms");
            domlicht?.KerzenAnlegen(wurzel, plan); // letzter Schritt, der scheitern kann; meldet alle Kerzen an oder keine
            wurzel.Visible = true;
            return fertig;
        }
        catch (Exception e)
        {
            GD.PushError($"Dom ahtnisch: keine Einrichtung für {dom}: {e.Message}");
            wurzel?.GetParent()?.RemoveChild(wurzel);
            wurzel?.Free();
            return null;
        }
    }
}
