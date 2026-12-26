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
    /// <param name="Haar">Knoten des Haars mit seiner Ruhehöhe (folgt dem Atem).</param>
    private sealed record DomAhtnisch(Node3D Wurzel, List<Node3D> Aus, Node3D? Geistlicher, List<(MeshInstance3D Netz, int Form)> Atem, Node3D? Haar, float HaarHoehe)
    {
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
        if (d.Haar is { } haar) haar.Position = new Vector3(haar.Position.X, d.HaarHoehe + 0.003f * wert, haar.Position.Z);
    }

    /// <summary>
    /// Der Geistliche: Netz aus <c>geistlicher.glb</c> (nur Stoffnamen, keine Hautbilder). Haut, Augen und Mund bekommen die Stoffe des
    /// Stadtkörpers <c>e_m1</c> gleichen Namens, Gewand und Gold ihre eigenen; Haar wie beim Stadtelben unter dem Knoten <c>Kopf_Sitz</c>.
    /// </summary>
    private (Node3D Figur, List<(MeshInstance3D, int)> Atem, Node3D? Haar)? DomAhtnischGeistlicher(Node3D wurzel, JsonElement plan, StandardMaterial3D atlas)
    {
        var datei = DomAhtnischOrdner + plan.GetProperty("datei").GetString();
        if (!ResourceLoader.Exists($"res://assets/modelle/{datei}.glb") || Modell(datei) is not { } szene) return null;
        var figur = szene.Instantiate<Node3D>();
        figur.Position = DomAhtnischOrt(plan.GetProperty("ort"));
        figur.RotationDegrees = new Vector3(0, plan.GetProperty("drehung").GetSingle(), 0);
        wurzel.AddChild(figur);

        var koerper = new Dictionary<string, Material>();
        var vorlage = Modell("figuren/koerper/e_m1")!.Instantiate<Node3D>();
        foreach (var teil in vorlage.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
            for (var i = 0; i < (teil.Mesh?.GetSurfaceCount() ?? 0); i++)
                if (teil.GetActiveMaterial(i) is { } m && m.ResourceName.Length > 0) koerper.TryAdd(m.ResourceName, m);
        vorlage.Free();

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
            if (teil.Mesh is not ArrayMesh netz) continue;
            for (var i = 0; i < netz.GetSurfaceCount(); i++)
            {
                var name = netz.SurfaceGetMaterial(i)?.ResourceName ?? "";
                Material? stoff = name.StartsWith("Gewand_kleid", StringComparison.Ordinal) || name.StartsWith("Kleid", StringComparison.Ordinal) ? kleid
                    : name.StartsWith("Gewand_aermel", StringComparison.Ordinal) || name.StartsWith("Aermel", StringComparison.Ordinal) ? aermel
                    : name is "Gold" or "Ahtnisch" ? atlas
                    : koerper.GetValueOrDefault(name);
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

        Node3D? haar = null;
        if (figur.FindChild("Kopf_Sitz", true, false) is Node3D sitz)
        {
            const int elb = 6;
            var schwarz = new Color(0.075f, 0.062f, 0.055f);
            haar = new Node3D { Name = "Haar" };
            sitz.AddChild(haar);
            haar.AddChild(new MeshInstance3D
            {
                Name = "Haarkarten_em01", Mesh = Karte("em01", HaarRuhe.Schnitt.Frei, HaarRuhe.Stufe.Nah, stadt: true),
                Transform = HaarSitze[elb].Lage(true), MaterialOverride = Kartenfarbe(schwarz, HaarKleid("em01", HaarRuhe.Schnitt.Frei), elb),
            });
            var (ansatzNetz, ansatzStoff) = Haaransatz(HaarSitze[elb], "em01", schwarz);
            haar.AddChild(new MeshInstance3D
            {
                Name = "Haaransatz_em01", Mesh = ansatzNetz, MaterialOverride = ansatzStoff, Transform = AnsatzLage(elb),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
        }
        else GD.PushWarning("Dom ahtnisch: Kopf_Sitz fehlt, der Geistliche hat kein Haar.");
        return (figur, atem, haar);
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
        if (!ResourceLoader.Exists($"res://assets/modelle/{datei}.glb") || Modell(datei) is not { } szene) return;
        var vorlage = szene.Instantiate<Node3D>();
        var netz = vorlage.FindChildren("*", nameof(MeshInstance3D), true, false).Prepend(vorlage).OfType<MeshInstance3D>().FirstOrDefault()?.Mesh;
        vorlage.Free();
        if (netz is null) return;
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

    /// <summary>Baut die Einrichtung unter <paramref name="raum"/>. null: für diesen Dom gibt es keine oder die Daten fehlen; dann bleibt der Dom wie er ist.</summary>
    private DomAhtnisch? DomAhtnischBauen(Node3D raum, string dom, DomKoelnLicht? domlicht)
    {
        Node3D? wurzel = null;
        try
        {
            using var dok = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(DomAhtnischPlan));
            if (!dok.RootElement.GetProperty("dome").TryGetProperty(dom, out var plan)) return null;
            var anfang = Time.GetTicksUsec();
            wurzel = new Node3D { Name = "Einrichtung_Ahtnisch" }; // hängt erst unter dem Raum, wenn alles gebaut ist
            var atlas = new StandardMaterial3D
            {
                ResourceName = "Ahtnisch", AlbedoTexture = Vorladen.Laden<Texture2D>($"res://assets/modelle/{DomAhtnischOrdner}ahtnisch_albedo.png"),
                Metallic = 0f, Roughness = 0.42f,
            };

            var tuch = plan.GetProperty("tuch");
            if (Modell(DomAhtnischOrdner + tuch.GetProperty("datei").GetString()) is { } tuchSzene)
            {
                var modell = tuchSzene.Instantiate<Node3D>();
                modell.Position = DomAhtnischOrt(tuch.GetProperty("ort"));
                wurzel.AddChild(modell);
                if (modell.FindChild("Stange", true, false) is { } stange) DomAhtnischStoff(stange, atlas);
                if (modell.FindChild("Tuch", true, false) is { } bahn)
                    DomAhtnischStoff(bahn, new StandardMaterial3D
                    {
                        ResourceName = "Tuch", AlbedoTexture = DomAhtnischTuchbild(), Metallic = 0f, Roughness = 0.55f,
                        CullMode = BaseMaterial3D.CullModeEnum.Disabled, TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmaps,
                    });
            }

            // Leuchter: eine Datei mit den drei Größen; je Stück bleibt nur die genannte, ihr Docht bekommt den Namen aus den Kerzen
            var dochte = plan.GetProperty("kerzen").EnumerateArray().Select(k => k.GetProperty("docht").GetString()!).ToList();
            var nummer = 0;
            foreach (var leuchter in plan.GetProperty("leuchter").EnumerateArray())
            {
                if (Modell(DomAhtnischOrdner + "leuchter") is not { } szene) break;
                var modell = szene.Instantiate<Node3D>();
                var groesse = leuchter[0].GetString()!;
                foreach (var kind in modell.GetChildren().OfType<Node3D>().Where(k => k.Name != groesse).ToList()) kind.Free();
                modell.Position = new Vector3(leuchter[1].GetSingle(), leuchter[2].GetSingle(), leuchter[3].GetSingle());
                wurzel.AddChild(modell);
                DomAhtnischStoff(modell, atlas);
                if (nummer < dochte.Count && modell.FindChild("Anker_Kerze*", true, false) is { } anker) anker.Name = dochte[nummer];
                nummer++;
            }
            if (plan.TryGetProperty("halter", out var halter)) DomAhtnischHalter(wurzel, halter);

            // Altar und Geistlicher: nur, wenn ihre Dateien da sind
            if (plan.TryGetProperty("altar", out var altar)
                && ResourceLoader.Exists($"res://assets/modelle/{DomAhtnischOrdner}{altar.GetProperty("datei").GetString()}.glb")
                && Modell(DomAhtnischOrdner + altar.GetProperty("datei").GetString()) is { } altarSzene)
            {
                var modell = altarSzene.Instantiate<Node3D>();
                modell.Position = DomAhtnischOrt(altar.GetProperty("ort"));
                wurzel.AddChild(modell);
                DomAhtnischStoff(modell, new StandardMaterial3D
                {
                    ResourceName = "Altar", AlbedoTexture = Vorladen.Laden<Texture2D>($"res://assets/modelle/{DomAhtnischOrdner}altar_albedo.png"),
                    Metallic = 0f, Roughness = 0.34f,
                });
            }
            var geistlicher = plan.TryGetProperty("geistlicher", out var mann) ? DomAhtnischGeistlicher(wurzel, mann, atlas) : null;

            var aus = new List<Node3D>();
            foreach (var name in plan.GetProperty("aus").EnumerateArray())
                if (raum.FindChild(name.GetString()!, true, false) is Node3D stueck) aus.Add(stueck);
                else GD.PushWarning($"Dom ahtnisch: {name.GetString()} fehlt.");
            raum.AddChild(wurzel);
            domlicht?.KerzenAnlegen(wurzel, plan); // zuletzt: Lichter mit eigenem Ort brauchen den Raum
            GD.Print($"[domahtnisch] {dom}: {nummer} Leuchter, {aus.Count} Stücke aus, {(Time.GetTicksUsec() - anfang) / 1000} ms");
            return new DomAhtnisch(wurzel, aus, geistlicher?.Figur, geistlicher?.Atem ?? new(), geistlicher?.Haar, geistlicher?.Haar?.Position.Y ?? 0f);
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            GD.PushError($"Dom ahtnisch: {DomAhtnischPlan} ist nicht lesbar: {e.Message}");
            if (wurzel is not null)
                if (wurzel.IsInsideTree()) wurzel.Visible = false; // schon angemeldete Flammen bleiben gültig, aber unsichtbar
                else wurzel.Free();
            return null;
        }
    }
}
