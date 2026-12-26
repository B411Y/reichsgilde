using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Reichsgilde.Core.Glaube;

namespace Reichsgilde;

/// <summary>
/// Die Innenhalle des Kölner Doms (R6, Astra/Codex) und die Kirchenmöbel – Teil der <c>partial class Stadtansicht</c>.
///
/// Die Halle <c>gebaeude/neubau/koelner_dom_innen.glb</c> ist ein eigener, vollständiger Innenraum (Turmhalle, Langhaus mit Arkaden, Vierung,
/// Querhaus, Chor mit Umgang, Gewölbe, Boden) im Maß der Kölner Hülle: Ursprung wie die Hülle (Mitte der Fläche 14 × 34 m), Portal bei +Z, Altar bei −Z.
/// Sie hängt wie die Neubau-Dome als „InteriorRoot“ im Haus (<see cref="DomNeuBauen"/> mit <c>koeln: true</c>); beim Betreten werden die fünf Knoten
/// der Außenhülle (<c>Dach</c>, <c>Turm</c>, <c>Wand_links</c>, <c>Wand_rechts</c>, <c>Wand_vorne</c>) ausgeblendet, beim Verlassen kommen sie zurück
/// (<see cref="DomKoelnAussenZeigen"/>). Hülle, Türanker, Klickflächen und Außenmaterialien bleiben unverändert.
///
/// Material: die glTF-Materialien der Halle (Albedo, Normalen, ORM auf einem Atlas, Raum-AO auf UV2) bleiben, wie Godot sie importiert – kein Trim-Shader.
/// Die Scheiben bekommen je ein durchsichtiges Standardmaterial (ohne Schattenwurf: die Sonne fällt durch), die Relieftafeln (Eichenfries mit
/// Trauben, Maßwerk) im Hoch- und Ultra-Boden zusätzlich Parallax aus der Höhenkarte <c>tafel_hoehe.png</c> (<see cref="DomKoelnReliefNachfuehren"/>;
/// im Pixel-Look und in niedrigen Stufen aus, wie die Relief-Texturen der Oberfläche).
///
/// Die Möbel stehen in <c>game/daten/dom_koeln_aufstellung.json</c> (Maße im Blender-Rahmen der Halle, das Spiel setzt (X, Z, −Y)): je Stück
/// ein Modell aus <c>gebaeude/neubau/kirchenmoebel/</c>, gesammelt unter den Gruppenknoten der Neubau-Dome (<c>Einrichtung_Katholisch</c>,
/// <c>Weihrauch</c>, <c>Einrichtung_Evangelisch</c>, <c>Kreuz_Evangelisch</c>, <c>Einrichtung_Simultan</c>; die feste Ausstattung unter
/// <c>Moebel_Fest</c>). Die Anker der Stücke tragen danach die Namen, die <see cref="DomNeuBauen"/> kennt: <c>Glaeubig_&lt;n&gt;</c> (30 Plätze,
/// vorn zuerst, <c>links</c> je Platz), <c>Predigt_1</c>, <c>Feuer_Kerze_&lt;n&gt;</c>, <c>Feuer_Altarkerze_&lt;n&gt;</c>,
/// <c>Anker_Abendmahlskerze_&lt;n&gt;</c>; dazu <c>Anker_Bischof</c> und <c>Anker_Pfarrer</c> aus den Standplätzen der Datei. Welche Einrichtung
/// sichtbar ist, entscheidet wie bei den anderen Domen der Stadtglaube (<see cref="DomZustandSetzen"/>).
/// </summary>
public partial class Stadtansicht
{
    /// <summary>Außenmodell des Kölner Doms, falls der Katalog keines nennt.</summary>
    private const string DomKoelnHuelle = "gebaeude/koelner_dom";

    private const string DomKoelnHalle = "gebaeude/neubau/koelner_dom_innen";
    private const string DomKoelnMoebel = "gebaeude/neubau/kirchenmoebel/";
    private const string DomKoelnPlan = "res://daten/dom_koeln_aufstellung.json";
    private const string DomKoelnHoehe = "res://assets/modelle/gebaeude/neubau/blatt/tafel_hoehe.png";

    private int _domKerzenschatten;

    /// <summary>Die Knoten der Außenhülle, die in der Halle weg sind.</summary>
    private static readonly string[] DomKoelnAussenNamen = { "Dach", "Turm", "Wand_links", "Wand_rechts", "Wand_vorne" };

    /// <summary>
    /// Startoption <c>--domglaube=katholisch|evangelisch|gemeinsam|altahtnisch|neuahtnisch|ahtnisch</c> (<c>ahtnisch</c> = neuahtnisch) (Prüfhilfe für Bilder und Klicktest, nur Darstellung): Der Dom zeigt die Einrichtung dieses
    /// Glaubens, gleich was der Stadtglaube ist (<c>gemeinsam</c> = Simultankirche mit beiden Tischen und der Schranke). Gilt für jeden Dom mit Einrichtungsknoten.
    /// </summary>
    private static (Konfession? Glaube, bool Gesetzt) DomGlaubeOption = DomGlaubeAus(NeubauOption("--domglaube"));

    /// <summary>Nur für Prüfläufe (GDScript): den Glauben von <c>--domglaube</c> zur Laufzeit wechseln.</summary>
    private void DomGlaubeSetzen(string wert) => DomGlaubeOption = DomGlaubeAus(wert);

    private static (Konfession? Glaube, bool Gesetzt) DomGlaubeAus(string? wert) => wert switch
    {
        "katholisch" => (Konfession.Katholisch, true),
        "evangelisch" => (Konfession.Evangelisch, true),
        "gemeinsam" => (null, true),
        "altahtnisch" => (Konfession.Altahtnisch, true),
        "neuahtnisch" or "ahtnisch" => (Konfession.Neuahtnisch, true),
        _ => (null, false),
    };

    /// <summary>
    /// Startoption <c>--domblick=x,y,z,zx,zy,zz</c> (Prüfhilfe für Bilder): Die Raumkamera im Dom steht an diesem Ort und sieht auf dieses Ziel
    /// (Meter im Raum des Doms, Godot-Achsen: x rechts, y oben, z zum Portal; Westportal = 0,1.7,15.1).
    /// </summary>
    private void DomBlickOption(Node3D wurzel)
    {
        if (NeubauOption("--domblick") is not { Length: > 0 } text)
        {
            // Köln: Blick aus der Turmhalle ein Stück tiefer als der Anker „Blick_Ziel“ (Konzept: Schwelle, Altar und obere Chorfenster zugleich im Bild)
            if (_domKoelnAussen.Count > 0 && wurzel.FindChild("Blick_Auge", true, false) is Node3D auge)
            {
                _raumKamera.LookAtFromPosition(auge.GlobalPosition, wurzel.ToGlobal(new Vector3(0, DomKoelnBlickHoehe, -8)), Vector3.Up);
                _neubauBlickGrund = _raumKamera.GlobalTransform;
            }
            return;
        }
        var w = text.Split(',').Select(t => float.TryParse(t, System.Globalization.CultureInfo.InvariantCulture, out var f) ? f : 0f).ToArray();
        if (w.Length != 6) return;
        _raumKamera.LookAtFromPosition(wurzel.ToGlobal(new Vector3(w[0], w[1], w[2])), wurzel.ToGlobal(new Vector3(w[3], w[4], w[5])), Vector3.Up);
        _neubauBlickGrund = _raumKamera.GlobalTransform;
    }

    /// <summary>Höhe des Blickziels im Chor (Meter) beim Eintritt im Westportal.</summary>
    private const float DomKoelnBlickHoehe = 2.4f;

    private readonly List<Node3D> _domKoelnAussen = new();
    private StandardMaterial3D? _domKoelnRelief;   // Material der Relieftafeln (eigene Kopie mit Höhenkarte)

    /// <summary>Gibt es die Halle? Sonst bleibt der Dom Kölns beim bisherigen Aufbau aus Grundkörpern (Stadtansicht.Sonderbauten.cs).</summary>
    private static bool DomKoelnHalleDa() => ResourceLoader.Exists($"res://assets/modelle/{DomKoelnHalle}.glb");

    /// <summary>Merkt sich die fünf Knoten der Außenhülle, die in der Halle weggehen (<see cref="DomKoelnAussenZeigen"/>).</summary>
    private void DomKoelnHuelleMerken(SonderbauAnsicht a, Node3D huelle, Vector3 p, Basis basis, float drehung)
    {
        _domKoelnAussen.Clear();
        foreach (var name in DomKoelnAussenNamen)
            if (huelle.FindChild(name, false, false) is Node3D knoten) _domKoelnAussen.Add(knoten);
        // Chor und Türme klickbar wie bisher (die Hülle bleibt in der Stadt unverändert)
        a.ZusatzKlicks.Add(Klickflaeche("Dom", p + basis * new Vector3(0, 17, -9.5f), new Vector3(14, 34, 13.5f), drehung: drehung));      // der Chor
        a.ZusatzKlicks.Add(Klickflaeche("Dom", p + basis * new Vector3(0, 30.3f, 13.7f), new Vector3(13.8f, 60.6f, 5.6f), drehung: drehung)); // die Türme
    }

    /// <summary>Außenhülle des Kölner Doms ein- oder ausblenden: in der Halle aus, danach wieder an. Ohne Halle im Bild tut es nichts.</summary>
    private void DomKoelnAussenZeigen(bool sichtbar)
    {
        foreach (var knoten in _domKoelnAussen)
            if (IsInstanceValid(knoten)) knoten.Visible = sichtbar;
    }

    private void DomKerzenschattenSetzen() =>
        _domKerzenschatten = Fenster.AktuelleSchattenqualitaet != Schattenqualitaet.Hoch ? 0
            : Fenster.AktuelleVoreinstellung == Voreinstellung.Ultra ? 6 : 2;

    /// <summary>Gibt die Parallax-Stufe der Relieftafeln vor: 0 aus, sonst Schritte (Hoch 4, Ultra 8) – nur im Boden „Hoch“ und ohne Pixel-Look.</summary>
    private void DomKoelnReliefNachfuehren()
    {
        DomKerzenschattenSetzen();
        if (_domKoelnRelief is not { } stoff) return;
        var schritte = Fenster.AktuelleBodenqualitaet == Bodenqualitaet.Hoch && !Fenster.PixelLookAn
            ? (Fenster.AktuelleVoreinstellung == Voreinstellung.Ultra ? 8 : 4) : 0;
        stoff.HeightmapEnabled = schritte > 0;
        if (schritte == 0) return;
        stoff.HeightmapMinLayers = schritte;
        stoff.HeightmapMaxLayers = schritte * 2;
    }

    /// <summary>
    /// Richtet die Halle ein (aus <see cref="DomNeuBauen"/>, nachdem sie unter <paramref name="raum"/> steht): Scheiben, Relief, Möbel und Standplätze.
    /// Gibt in die Ausgabe (<c>[domkoeln]</c>) die Zahl der Möbelstücke und Sitzplätze.
    /// </summary>
    private void DomKoelnEinrichten(Node3D raum, DomKoelnLicht licht)
    {
        DomKerzenschattenSetzen();
        DomKoelnGlasSetzen(raum, licht);
        DomKoelnReliefEinrichten(raum);
        var stuecke = 0;
        try
        {
            using var dok = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(DomKoelnPlan));
            stuecke = DomKoelnMoebelStellen(raum, dok.RootElement);
            licht.KerzenAnlegen(raum, dok.RootElement);
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            GD.PushError($"Kölner Dom: die Aufstellung {DomKoelnPlan} ist nicht lesbar: {e.Message}");
        }
        GD.Print($"[domkoeln] Halle: {stuecke} Möbelstücke, {raum.FindChildren("Glaeubig_*", nameof(Node3D), true, false).Count} Sitzplätze");
    }

    /// <summary>Die Scheiben der Halle: blass grünes Waldglas und einzelne honigfarbene Felder, durchsichtig, ohne Schattenwurf.</summary>
    private static void DomKoelnGlasSetzen(Node3D raum, DomKoelnLicht licht)
    {
        // Farbe und Leuchten wie in den glTF-Materialien (Glas_Dom, Glas_Honig); die UV der Scheiben sind nicht metrisch (konstante Farbe im Atlas),
        // darum nicht butzenglas.gdshader (Stadtansicht.Domneubau.cs), sondern ein einfaches durchscheinendes Material
        var sorten = new (string Teil, Color Farbe, Color Leuchten)[]
        {
            ("Glas_Dom", new Color(0.55f, 0.80f, 0.64f, 0.45f), new Color(0.25f, 0.44f, 0.28f)),
            ("Glas_Honig", new Color(0.95f, 0.70f, 0.30f, 0.50f), new Color(0.68f, 0.382f, 0.074f)),
        };
        foreach (var (teil, farbe, leuchten) in sorten)
        {
            if (raum.FindChild(teil, true, false) is not MeshInstance3D glas) continue;
            var stoff = new StandardMaterial3D
            {
                ResourceName = teil + "_Koeln",
                AlbedoColor = farbe,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                Roughness = 0.85f,
                EmissionEnabled = true,
                Emission = leuchten,
                EmissionEnergyMultiplier = 0.5f,
            };
            for (var i = 0; i < (glas.Mesh?.GetSurfaceCount() ?? 0); i++) glas.SetSurfaceOverrideMaterial(i, stoff);
            licht.Glas.Add((stoff, farbe, leuchten));
            glas.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; // die Sonne fällt durch die Fenster
        }
    }

    // Das Grundlicht kommt durch die Fenster von der Stadtsonne und dem Himmel.
    // Jede örtliche Lichtquelle sitzt als Kind der sichtbaren Flamme direkt am Docht.
    private sealed class DomKoelnLicht
    {
        public readonly List<(StandardMaterial3D Stoff, Color Tag, Color Leuchten)> Glas = new();
        private readonly List<(MeshInstance3D Flamme, OmniLight3D Licht, string Rolle, float Energie)> _kerzen = new();
        private Domlicht? _zuletzt;

        public void KerzenAnlegen(Node3D raum, JsonElement plan)
        {
            var stoff = new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/shader/domkerze.gdshader") };
            var streifen = new QuadMesh
            {
                Size = new Vector2(0.16f, 0.41f), CenterOffset = new Vector3(0, 0.165f, 0), Material = stoff,
            };
            var neu = new List<(MeshInstance3D, OmniLight3D, string, float)>(); // erst am Ende angemeldet: alle oder keine
            foreach (var quelle in plan.GetProperty("kerzen").EnumerateArray())
            {
                var name = quelle.GetProperty("docht").GetString()!;
                if (raum.FindChild(name, true, false) is not Node3D docht)
                {
                    GD.PushWarning($"Dom Köln: Kerzenanker {name} fehlt.");
                    continue;
                }
                var flamme = new MeshInstance3D
                {
                    Name = "Flamme", Mesh = streifen, Visible = false, ExtraCullMargin = 0.1f,
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                };
                docht.AddChild(flamme);
                var licht = new OmniLight3D
                {
                    Name = "Kerzenschein", Position = Vector3.Up * 0.041f,
                    LightColor = new Color(1f, 0.59f, 0.25f), LightEnergy = 0f, LightIndirectEnergy = GlutGi,
                    OmniRange = quelle.GetProperty("reichweite").GetSingle(),
                    OmniShadowMode = OmniLight3D.ShadowMode.DualParaboloid,
                    ShadowEnabled = false,
                };
                flamme.AddChild(licht);
                // „licht“ [x, y, z]: Das Licht steht nicht am Docht, sondern an diesem Ort im Raum (ahtnischer Dom: vor dem Tuch).
                // Es bleibt Kind der Flamme und geht mit ihr an und aus; top_level löst nur seine Lage (auch von der Flammengröße).
                if (quelle.TryGetProperty("licht", out var ort))
                {
                    if (quelle.TryGetProperty("farbe", out var f)) // weicher als die Kerze am Docht: warmes Gold auf dem Tuch
                        licht.LightColor = new Color(f[0].GetSingle(), f[1].GetSingle(), f[2].GetSingle());
                    licht.TopLevel = true;
                    licht.GlobalPosition = raum.ToGlobal(new Vector3(ort[0].GetSingle(), ort[1].GetSingle(), ort[2].GetSingle()));
                }
                var energie = quelle.GetProperty("energie").GetSingle();
                licht.Visible = energie > 0; // Energie 0: nur die Flamme
                neu.Add((flamme, licht, quelle.GetProperty("rolle").GetString()!, energie));
            }
            _kerzen.AddRange(neu);
            _zuletzt = null; // auch nachträglich angelegte Flammen beim nächsten Bild zeigen
        }

        public void Nachfuehren(Domlicht wert, bool katholisch, bool gemeinsam, int schatten)
        {
            if (_zuletzt != wert)
            {
                _zuletzt = wert;
                foreach (var (stoff, tag, leuchten) in Glas)
                {
                    stoff.AlbedoColor = tag.Lerp(new Color(0.14f, 0.24f, 0.46f, 0.62f), wert.Abend)
                        .Lerp(new Color(0.045f, 0.085f, 0.18f, 0.69f), wert.Nacht);
                    stoff.Emission = leuchten.Lerp(new Color(0.18f, 0.31f, 0.57f), wert.Abend)
                        .Lerp(new Color(0.10f, 0.18f, 0.35f), wert.Nacht);
                    stoff.EmissionEnergyMultiplier = 0.50f - 0.22f * wert.Nacht;
                }
                foreach (var (flamme, _, _, _) in _kerzen)
                {
                    flamme.Visible = wert.Flammengroesse > 0.001f;
                    if (flamme.Visible) flamme.Scale = Vector3.One * wert.Flammengroesse;
                }
            }

            // Der jeweilige Tisch blendet Flamme, Rauch und Licht zusammen aus.
            if (wert.Schein <= 0f) return;
            for (var i = 0; i < _kerzen.Count; i++)
            {
                var (flamme, licht, rolle, energie) = _kerzen[i];
                if (energie <= 0f || !flamme.IsVisibleInTree()) continue; // Energie 0: nur die Flamme, kein Licht zu rechnen
                var wirft = Domlicht.WirftSchatten(rolle, katholisch, schatten);
                if (licht.ShadowEnabled != wirft) licht.ShadowEnabled = wirft;
                var flackern = Feuer.Flackerwert((float)Feuer.Zeit, 137u + (uint)i * 37u);
                // Beide Tische zusammen behalten die Helligkeit eines einzelnen Paars.
                if (gemeinsam && rolle is "Altar" or "Abendmahl") energie *= 0.5f;
                licht.LightEnergy = wert.Kerzenstaerke(energie, flackern);
            }
        }
    }

    // Die beiden Bankmodelle teilen sich den Atlas mit allen anderen Möbeln.
    // Nur ihr Albedo-Faktor ändert sich, alle Bänke teilen sich je Vorlage eine Kopie.
    private static void DomKoelnBankholz(Node3D modell, Dictionary<StandardMaterial3D, StandardMaterial3D> holz)
    {
        foreach (var teil in modell.FindChildren("*", nameof(MeshInstance3D), true, false).Prepend(modell).OfType<MeshInstance3D>())
        {
            for (var i = 0; i < (teil.Mesh?.GetSurfaceCount() ?? 0); i++)
            {
                if (teil.GetActiveMaterial(i) is not StandardMaterial3D vorlage) continue;
                if (!holz.TryGetValue(vorlage, out var eiche))
                {
                    eiche = (StandardMaterial3D)vorlage.Duplicate();
                    eiche.AlbedoColor *= new Color(1.27f, 1.31f, 1.29f);
                    holz.Add(vorlage, eiche);
                }
                teil.SetSurfaceOverrideMaterial(i, eiche);
            }
        }
    }

    /// <summary>Die Relieftafeln bekommen eine eigene Kopie ihres Materials mit der Höhenkarte (Parallax nur auf Wunsch der Grafikstufe).</summary>
    private void DomKoelnReliefEinrichten(Node3D raum)
    {
        _domKoelnRelief = null;
        if (raum.FindChild("Relieftafeln", true, false) is not MeshInstance3D tafel || tafel.Mesh is not { } netz) return;
        if (!ResourceLoader.Exists(DomKoelnHoehe)) return;
        var hoehe = GD.Load<Texture2D>(DomKoelnHoehe);
        for (var i = 0; i < netz.GetSurfaceCount(); i++)
        {
            if (netz.SurfaceGetMaterial(i) is not StandardMaterial3D vorlage) continue;
            var kopie = (StandardMaterial3D)vorlage.Duplicate();
            kopie.HeightmapTexture = hoehe;
            kopie.HeightmapScale = 4.5f;          // Godot misst in cm: 45 mm Tiefe der Tafeln (Material-Zusatz heightScaleMeters 0,045)
            kopie.HeightmapDeepParallax = true;
            kopie.HeightmapEnabled = false;       // an macht DomKoelnReliefNachfuehren
            tafel.SetSurfaceOverrideMaterial(i, kopie);
            _domKoelnRelief = kopie;
        }
        DomKoelnReliefNachfuehren();
    }

    /// <summary>Blender (X, Y, Z) im Rahmen der Halle → Godot (X, Z, −Y).</summary>
    private static Vector3 DomKoelnOrt(JsonElement lage) => new((float)lage[0].GetDouble(), (float)lage[2].GetDouble(), -(float)lage[1].GetDouble());

    /// <summary>
    /// Stellt die Möbel nach der Aufstellung und benennt ihre Anker um. Gibt die Zahl der Stücke zurück.
    /// </summary>
    private int DomKoelnMoebelStellen(Node3D raum, JsonElement plan)
    {
        var holz = new Dictionary<StandardMaterial3D, StandardMaterial3D>();
        var links = plan.GetProperty("sitzplaetze");
        var gruppen = new Dictionary<string, Node3D>();
        Node3D Gruppe(string name)
        {
            if (gruppen.TryGetValue(name, out var vorhanden)) return vorhanden;
            var knoten = new Node3D { Name = name == "Fest" ? "Moebel_Fest" : name };
            raum.AddChild(knoten);
            return gruppen[name] = knoten;
        }

        var zahl = 0;
        foreach (var stueck in plan.GetProperty("instanzen").EnumerateArray())
        {
            var prop = stueck.GetProperty("prop").GetString()!;
            if (Modell(DomKoelnMoebel + prop) is not { } szene) continue;
            var modell = szene.Instantiate<Node3D>();
            modell.Name = stueck.GetProperty("id").GetString()!;
            var ort = DomKoelnOrt(stueck.GetProperty("lage"));
            modell.Rotation = new Vector3(0, Mathf.DegToRad((float)stueck.GetProperty("drehung").GetDouble()), 0);
            var gruppe = Gruppe(stueck.GetProperty("gruppe").GetString()!);
            // Die Ampel schwingt um ihren Aufhängepunkt: Der Gruppenknoten „Weihrauch“ liegt dort, das Modell (Ursprung am Haken) darin
            if (gruppe.Name == "Weihrauch") gruppe.Position = ort;
            else modell.Position = ort;
            gruppe.AddChild(modell);
            if (prop is "bank_1" or "bank_2") DomKoelnBankholz(modell, holz);
            foreach (var anker in stueck.GetProperty("anker").EnumerateObject())
            {
                if (modell.FindChild(anker.Name, true, false) is not Node3D knoten) continue;
                var neu = anker.Value.GetString()!;
                knoten.Name = neu;
                // die Seite des Platzes gilt je Einbau (Katholiken links, Evangelische rechts in der Simultankirche), nicht je Bank
                if (neu.StartsWith("Glaeubig_", StringComparison.Ordinal))
                    knoten.SetMeta("extras", new Godot.Collections.Dictionary { { "links", links.TryGetProperty(neu, out var l) ? l.GetInt32() : 0 } });
            }
            zahl++;
        }

        // Standplätze der Geistlichen: im Chor, dem Schiff zugewandt (Blick nach +Z, wie die Figuren der Neubau-Dome)
        foreach (var platz in plan.GetProperty("standplaetze").EnumerateObject())
            raum.AddChild(new Node3D { Name = platz.Name, Position = DomKoelnOrt(platz.Value), Rotation = new Vector3(0, Sued, 0) });
        return zahl;
    }
}
