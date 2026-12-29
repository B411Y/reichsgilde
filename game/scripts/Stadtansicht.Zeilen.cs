using System.Collections.Generic;
using System.Linq;
using Godot;
using Reichsgilde.Core;

namespace Reichsgilde;

/// <summary>
/// Modulares Wohnhaussystem (Variante A, Nutzer 20.11.2026): Häuserzeilen aus Modulen – ein Teil der <c>partial class Stadtansicht</c>.
/// Die Module eines Satzes (Volk × Stufe) liegen in <c>gebaeude/zeilen/zeile_&lt;satz&gt;.glb</c> (<c>tools/modelle/neubau/zeile_module.py</c>),
/// welches Modul wo steht, plant <see cref="Zeilenplan"/> (Nachbarregel, Haus im Winkel an der Ecke, Keilstück). Jede Zeile wird zu EINEM Netz
/// verschmolzen (Flächen: Trim, Strohkanten, Fenster): Ebene, AO-Ebene, Putz- und Akzentfarbe trägt jede Ecke (CUSTOM0/1,
/// <c>building_trim_zeile.gdshader</c>), so stehen Häuser verschiedener Völker und Stufen in einer Zeile mit einem Material.
/// Die Türen liegen als Knoten „Tuer_&lt;Parzelle&gt;“ an der Zeile, die Sperrfläche ist der Grundriss des Erdgeschosses je Haus.
/// Startoption <c>--zeilenprobe=&lt;1|2|3|4|5|6&gt;[@x,z]</c>: feste Probezeilen (ohne Kern, ohne Kartenänderung).
/// </summary>
public partial class Stadtansicht
{
    private const string ZeilenOrdner = "gebaeude/zeilen/zeile_";
    private static readonly string? ZeilenProbe = NeubauOption("--zeilenprobe");

    /// <summary>Netzdaten eines Moduls: je Fläche die Arrays und die Art (trim, kante, fenster).</summary>
    private sealed record ZeilenModul(List<(Godot.Collections.Array Felder, string Art, int Grundzahl)> Flaechen, Vector3? Tuer,
        Godot.Collections.Array? Dach = null, Godot.Collections.Array? DachFern = null,
        (Godot.Collections.Array Nah, Godot.Collections.Array Fern)? Knick = null)
    {
        public void Anhaengen(Dictionary<string, ZeilenSammler> sammler, ZeilenSammler nah, ZeilenSammler fern,
            Transform3D lage, bool buendig, Traufprofil profil, Color putz, Color akzent)
        {
            foreach (var (felder, art, grundzahl) in Flaechen)
                sammler[art].Hinzu(felder, lage, putz, akzent, profil, buendig && art == "trim" ? Abschluss.Bohlen : Abschluss.Frei, grundzahl);
            if (Dach is null || DachFern is null) return;
            var hinten = buendig ? Abschluss.Reet : Abschluss.Frei;
            // Das Eckpaar endet an der Querzeile ohne hinteren Fransenstreifen.
            var (nahNetz, fernNetz) = buendig && Knick is { } ecke ? ecke : (Dach, DachFern);
            nah.Hinzu(nahNetz, lage, Colors.White, Colors.White, profil, hinten);
            fern.Hinzu(fernNetz, lage, Colors.White, Colors.White, profil, hinten);
        }
    }

    private enum Abschluss { Frei, Bohlen, Reet }

    private readonly Dictionary<string, Dictionary<string, ZeilenModul>> _zeilenSaetze = new();
    private readonly List<ShaderMaterial> _zeilenStoffe = new();
    private ShaderMaterial? _zeilenTrim, _zeilenKante, _zeilenStroh;
    /// <summary>Strohdächer aus <c>strohdach_fix10.py</c> und dem G6-Pilot: je Zeile ein Knoten „Dach“ (nah) und „DachFern“ (vereinfachtes Netz, ab mittlerem Zoom).</summary>
    private readonly List<(MeshInstance3D Nah, MeshInstance3D Fern)> _zeilenDaecher = new();
    private bool _zeilenDachNah = true;
    /// <summary>Startoption <c>--strohdach=0</c>: die alte Deckung aus dem Trim-Sheet statt des Strohdachs (zum Vergleichen).</summary>
    private static readonly bool StrohdachAus = NeubauOption("--strohdach") == "0";
    private readonly Dictionary<string, (Godot.Collections.Array Nah, Godot.Collections.Array Fern)> _reet = new();
    private bool _reetGeladen;

    // Nur geschlossene Seiten. Die Zeile wird später gespiegelt und ins Gelände
    // gesetzt, daher lokale Meter vor dem Zusammenfassen in Grün und Blau ablegen.
    // U + 32 kennzeichnet Putz und Stein, ohne ihre Textur oder die AO zu verschieben.
    private static void ZeilenBlindwand(string modul, Godot.Collections.Array felder)
    {
        bool seite = modul == "seite_blind";
        bool kappe = modul == "kappe_brand";
        if (!seite && !kappe && modul != "eck" && !modul.StartsWith("eck_", System.StringComparison.Ordinal)) return;
        var ort = felder[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var n = felder[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var uv = felder[(int)Mesh.ArrayType.TexUV].AsVector2Array();
        int kanal = (int)Mesh.ArrayType.Color;
        var farben = felder[kanal].VariantType == Variant.Type.Nil ? new Color[ort.Length] : felder[kanal].AsColorArray();
        for (int i = 0; i < ort.Length; i++)
        {
            bool links = n[i].X < -0.999f && Mathf.Abs(ort[i].X - (seite ? 0.25f : 0f)) < 0.005f;
            bool hinten = !seite && !kappe && n[i].Z < -0.999f && Mathf.Abs(ort[i].Z + 8f) < 0.005f;
            if (!links && !hinten) continue;
            uv[i].X += 32f;
            farben[i].G = (links ? ort[i].Z + 8f : 8.4f - ort[i].X) / 8.4f;
            farben[i].B = ort[i].Y / 8.5f;
        }
        felder[(int)Mesh.ArrayType.TexUV] = uv;
        felder[kanal] = farben;
    }

    /// <summary>Die Module eines Satzes aus der GLB (einmal gelesen).</summary>
    private Dictionary<string, ZeilenModul>? ZeilenModule(string satz)
    {
        if (_zeilenSaetze.TryGetValue(satz, out var fertig)) return fertig;
        var szene = Modell(ZeilenOrdner + satz);
        if (szene is null) return null;
        var wurzel = szene.Instantiate<Node3D>();
        var module = new Dictionary<string, ZeilenModul>();
        var masse = Zeilenplan.SatzVon(satz);
        var (volk, stufe) = ZeilenVolk(satz);
        bool ton = Steinebenen.Ebene(volk, stufe) is 1 or 5;
        if (satz is "mensch_s1" or "halbling_s1") StrohdaecherLesen();
        foreach (var kind in wurzel.GetChildren())
        {
            if (kind is not MeshInstance3D { Mesh: ArrayMesh netz } teil) continue;
            var flaechen = new List<(Godot.Collections.Array, string, int)>();
            // Nur den Variantenbuchstaben abtrennen. eck_a nutzt eck, kappe_offen behält den ganzen Namen.
            var modul = teil.Name.ToString();
            if (modul.EndsWith("_a") || modul.EndsWith("_b") || modul.EndsWith("_c")) modul = modul[..^2];
            var hatDach = _reet.TryGetValue(satz + "_" + modul, out var dach);

            if (hatDach) _zeilenDach[satz] = "Strohkante";
            for (var i = 0; i < netz.GetSurfaceCount(); i++)
            {
                var name = netz.SurfaceGetMaterial(i)?.ResourceName ?? "";
                if (hatDach && name is "Stroh" or "Strohkante") continue;
                var felder = netz.SurfaceGetArrays(i);
                if (name is "Lehmputz" or "Bruchstein") ZeilenBlindwand(teil.Name.ToString(), felder);
                if (hatDach && masse is not null && modul.StartsWith("k_g"))
                {
                    if (name == "Fachwerk")
                        felder = OhneDachbretter(felder, v => v.Y <= masse.Traufhoehe - .6f ? 0
                            : Mathf.Abs(v.Z - masse.Krag - .3f) < .05f ? 1
                            : Mathf.Abs(v.Z + Zeilenplan.Tiefe + .3f) < .05f ? 2 : 0);
                    if (name is "Fachwerk" or "Lehmputz")
                        felder = MitBohlenRueckseite(felder, masse.Traufhoehe - .6f);
                }
                // Die zwei alten Bohlen-Dreiecke des Pults ragen seitlich je 30 cm heraus.
                if (hatDach && modul == "hinterhaus" && name == "Fachwerk")
                    felder = OhneDachbretter(felder, v => v.X < -.25f || v.X > 4.25f ? 1 : 0);
                var art = name switch { "Fenster" => "fenster", "Strohkante" or "Schieferkante" => "kante", _ => "trim" };
                if (art == "kante") _zeilenDach[satz] = name; // Dachart des Satzes für die Fernstufe (Stadtansicht.Zeilenstadt.cs)
                int grundzahl = 0;
                if (name is "Stroh" or "Dachziegel" or "Schiefer")
                {
                    // Auch das Ziegelband liegt auf dem Modulmaterial „Stroh“.
                    if (ton) grundzahl = Dachreihen.Ziegelmodul(felder)?.Length ?? 0;
                    S7Zeilendach(felder, S7Traufhoehe(felder));
                }
                flaechen.Add((felder, art, grundzahl));
            }
            var tuerKnoten = wurzel.GetNodeOrNull<Node3D>("Tuer_" + teil.Name);
            module[teil.Name] = new ZeilenModul(flaechen, tuerKnoten?.Position, hatDach ? dach.Nah : null, hatDach ? dach.Fern : null,
                hatDach && modul == "k_g8" && _reet.TryGetValue(satz + "_k_g8_knick", out var knick) ? knick : null);
        }
        wurzel.QueueFree();
        return _zeilenSaetze[satz] = module;
    }

    /// <summary>
    /// Alles über der Traufe (Bohlen der Dachunterseite, Giebelspitzen aus Fachwerk und Putz) bekommt eine Rückseite: Kopien der Dreiecke mit umgedrehter Folge und
    /// umgedrehter Normale. Ohne sie sähe man zwischen den Halmen des Tripo-Dachs durch die nicht gezeichnete Rückseite ins Haus (Nutzer 07.12.2026).
    /// </summary>
    private static Godot.Collections.Array MitBohlenRueckseite(Godot.Collections.Array felder, float ab)
    {
        var ecken = felder[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var normalen = felder[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var index = felder[(int)Mesh.ArrayType.Index].AsInt32Array();
        var gewaehlt = new List<int>();
        for (var i = 0; i + 2 < index.Length; i += 3)
        {
            if (ecken[index[i]].Y < ab || ecken[index[i + 1]].Y < ab || ecken[index[i + 2]].Y < ab) continue;
            gewaehlt.Add(i);
        }
        if (gewaehlt.Count == 0) return felder;
        var kopie = (Godot.Collections.Array)felder.Duplicate();
        var vorher = ecken.Length;
        var neu = gewaehlt.Count * 3;
        var uv = felder[(int)Mesh.ArrayType.TexUV].AsVector2Array();
        var uv2Feld = felder[(int)Mesh.ArrayType.TexUV2];
        var uv2 = uv2Feld.VariantType == Variant.Type.Nil ? null : uv2Feld.AsVector2Array();
        var farbFeld = felder[(int)Mesh.ArrayType.Color];
        var farben = farbFeld.VariantType == Variant.Type.Nil ? null : farbFeld.AsColorArray();
        var tanFeld = felder[(int)Mesh.ArrayType.Tangent];
        var tan = tanFeld.VariantType == Variant.Type.Nil ? null : tanFeld.AsFloat32Array();
        var E = new Vector3[vorher + neu]; ecken.CopyTo(E, 0);
        var N = new Vector3[vorher + neu]; normalen.CopyTo(N, 0);
        var U = new Vector2[vorher + neu]; uv.CopyTo(U, 0);
        var U2 = uv2 is null ? null : new Vector2[vorher + neu]; uv2?.CopyTo(U2!, 0);
        var C = farben is null ? null : new Color[vorher + neu]; farben?.CopyTo(C!, 0);
        var Tn = tan is null ? null : new float[(vorher + neu) * 4]; tan?.CopyTo(Tn!, 0);
        var neuIndex = new List<int>(index);
        var k = vorher;
        foreach (var i in gewaehlt)
            foreach (var alt in new[] { index[i], index[i + 2], index[i + 1] })      // umgedrehte Folge, umgedrehte Normale
            {
                E[k] = ecken[alt]; N[k] = -normalen[alt]; U[k] = uv[alt];
                if (U2 is not null) U2[k] = uv2![alt];
                if (C is not null) C[k] = farben![alt];
                if (Tn is not null) { for (var j = 0; j < 3; j++) Tn[k * 4 + j] = tan![alt * 4 + j]; Tn[k * 4 + 3] = -tan![alt * 4 + 3]; }
                neuIndex.Add(k++);
            }
        kopie[(int)Mesh.ArrayType.Vertex] = E; kopie[(int)Mesh.ArrayType.Normal] = N; kopie[(int)Mesh.ArrayType.TexUV] = U;
        if (U2 is not null) kopie[(int)Mesh.ArrayType.TexUV2] = U2;
        if (C is not null) kopie[(int)Mesh.ArrayType.Color] = C;
        if (Tn is not null) kopie[(int)Mesh.ArrayType.Tangent] = Tn;
        kopie[(int)Mesh.ArrayType.Index] = neuIndex.ToArray();
        return kopie;
    }

    // Nur Dreiecke ganz in derselben Bretterebene überspringen, nie verbindende Bohlen oder Fachwerk.
    private static Godot.Collections.Array OhneDachbretter(Godot.Collections.Array felder, System.Func<Vector3, int> ebene)
    {
        var ecken = felder[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var index = felder[(int)Mesh.ArrayType.Index].AsInt32Array();
        var neu = new List<int>(index.Length);
        for (var i = 0; i + 2 < index.Length; i += 3)
        {
            var a = ebene(ecken[index[i]]);
            if (a != 0 && ebene(ecken[index[i + 1]]) == a && ebene(ecken[index[i + 2]]) == a) continue;
            neu.Add(index[i]); neu.Add(index[i + 1]); neu.Add(index[i + 2]);
        }
        var kopie = (Godot.Collections.Array)felder.Duplicate();
        kopie[(int)Mesh.ArrayType.Index] = neu.ToArray();
        return kopie;
    }

    // Vor dem Verschmelzen je Modul einmal den Höhenabstand im freien Farb-Alpha ablegen.
    // 12 m mit rund 5 cm Auflösung. Der Alpha-Schnitt der Fransen kommt aus der Textur.
    private static void S7Zeilendach(Godot.Collections.Array felder, float traufe)
    {
        var ecken = felder[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var kanal = (int)Mesh.ArrayType.Color;
        var farben = felder[kanal].VariantType == Variant.Type.Nil ? new Color[ecken.Length] : felder[kanal].AsColorArray();
        for (var i = 0; i < ecken.Length; i++)
            farben[i].A = Mathf.Clamp((ecken[i].Y - traufe) / 12f, 0f, 1f);
        felder[kanal] = farben;
    }

    /// <summary>Einmal je Stadt. Die G6-Vorlage bleibt separat, alle Ergänzungen teilen eine Datei und dasselbe Material.</summary>
    private void StrohdaecherLesen()
    {
        if (_reetGeladen || StrohdachAus) return;
        _reetGeladen = true;
        foreach (var datei in new[] { "strohdach_mensch_s1_v3i", "strohdach_fix10" })
        {
            if (Modell("gebaeude/zeilen/" + datei) is not { } szene) continue;
            var wurzel = szene.Instantiate<Node3D>();
            foreach (var kind in wurzel.GetChildren())
            {
                var name = kind.Name.ToString();
                if (!name.EndsWith("_dach") || kind is not MeshInstance3D { Mesh: ArrayMesh netz }
                    || wurzel.GetNodeOrNull<MeshInstance3D>(name + "_fern")?.Mesh is not ArrayMesh fern) continue;
                var nahDaten = netz.SurfaceGetArrays(0);
                var fernDaten = fern.SurfaceGetArrays(0);
                var schluessel = name[..^5];
                if (schluessel == "k_g6")
                {
                    schluessel = "mensch_s1_k_g6";
                    // Nur die überhängende Wulst hinter der Bohlenkante einziehen.
                    // Die alten Fransen standen bis 17,6 cm auf dem Nachbarplatz.
                    foreach (var daten in new[] { nahDaten, fernDaten })
                    {
                        var ecken = daten[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                        for (var i = 0; i < ecken.Length; i++)
                        {
                            var x = ecken[i].X;
                            if (x < .08f) ecken[i].X = .08f + (x - .08f) * .29f;
                            if (x > 5.92f) ecken[i].X = 5.92f + (x - 5.92f) * .29f;
                        }
                        daten[(int)Mesh.ArrayType.Vertex] = ecken;
                    }
                }
                var traufe = S7Traufhoehe(nahDaten);
                S7Zeilendach(nahDaten, traufe);
                S7Zeilendach(fernDaten, traufe);
                _reet[schluessel] = (nahDaten, fernDaten);
            }
            wurzel.QueueFree();
        }
    }

    /// <summary>
    /// Strohdächer eines Abschnitts: ein Netz nah, eins fern (vereinfachtes Netz), je ein Zeichenaufruf; der Zoom wählt (<see cref="ZeilenDaecherAktualisieren"/>).
    /// Wird von <c>ZeileBauen</c> (Probezeilen) und <c>ZeilenAbschnittBauen</c> (Stadt) gerufen.
    /// </summary>
    private void ZeilenDachKnoten(Node3D knoten, string kennung, ZeilenSammler dachNah, ZeilenSammler dachFern)
    {
        if (dachNah.Leer) return;
        MeshInstance3D Knoten(string name, ZeilenSammler sam, bool sichtbar)
        {
            var m = new ArrayMesh { ResourceName = name + "_" + kennung };
            sam.Anhaengen(m, false);
            m.SurfaceSetMaterial(0, ZeilenStrohStoff());
            var k = new MeshInstance3D { Name = name, Mesh = m, Visible = sichtbar && _zeilenFernModus != 1 };
            knoten.AddChild(k);
            return k;
        }
        _zeilenDaecher.Add((Knoten("Dach", dachNah, _zeilenDachNah), Knoten("DachFern", dachFern, !_zeilenDachNah)));
    }

    /// <summary>Das Material der Strohdächer: <c>strohdach.gdshader</c> mit CC0-Reet für v3i, Schnee, Nässe und Ruß-Tönung.</summary>
    private ShaderMaterial ZeilenStrohStoff()
    {
        if (_zeilenStroh is not null) return _zeilenStroh;
        var stoff = new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/shader/strohdach.gdshader"), ResourceName = "Strohdach" };
        stoff.SetShaderParameter("albedo_tex", NeubauTextur<Texture2D>("strohdach_cc0_albedo.png"));
        stoff.SetShaderParameter("normal_tex", NeubauTextur<Texture2D>("strohdach_cc0_normal.png"));
        stoff.SetShaderParameter("normal_staerke", 1.0f);
        // Auch bei voller S7-Decke das ganze Fleckenprofil nutzen. Sonst bleibt
        // zwischen den Flecken auf glattem Reet 58 % des Schneeauftrags stehen.
        stoff.SetShaderParameter("s7_dach_flecken", 1f);
        stoff.SetShaderParameter("halmsaum", true);
        stoff.SetShaderParameter("vertex_tint", 0f);
        return _zeilenStroh = stoff;
    }

    // Die äußerste Fernstufe hat nur ebene Dachflächen. Ein Meter pro Kachel wie
    // beim Pilot, Halme im Gefälle, neutraler Bündelton und kein Alpha-Saum.
    // Bei zusammengefassten Zeilen ist der Traufabstand je Haus schon in Alpha.
    private static void Fernreet(Godot.Collections.Array daten)
    {
        var ecken = daten[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var normalen = daten[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var uv = new Vector2[ecken.Length];
        var tangenten = new float[4 * ecken.Length];
        if (daten[(int)Mesh.ArrayType.Color].VariantType == Variant.Type.Nil)
            S7Zeilendach(daten, S7Traufhoehe(daten));
        var ton = daten[(int)Mesh.ArrayType.Color].AsColorArray();
        for (var i = 0; i < ecken.Length; i++)
        {
            var n = normalen[i];
            var quer = new Vector3(n.Z, 0, -n.X);
            var sinus = quer.Length();
            quer = sinus > 0.001f ? quer / sinus : Vector3.Right;
            uv[i] = new Vector2(quer.Dot(ecken[i]), n.Cross(quer).Dot(ecken[i]));
            tangenten[4 * i] = quer.X;
            tangenten[4 * i + 2] = quer.Z;
            tangenten[4 * i + 3] = 1f;
            ton[i] = new Color(.5f, .5f, .5f, ton[i].A);
        }
        daten[(int)Mesh.ArrayType.TexUV] = uv;
        daten[(int)Mesh.ArrayType.Tangent] = tangenten;
        daten[(int)Mesh.ArrayType.Color] = ton;
    }

    // 25 m zeigt die Nahform, bei 50 m gilt bereits das Fernnetz. Die zwei
    // Grenzen verhindern einen Wechsel bei jedem kleinen Zoomschritt.
    private const float DachNahBis = 42f, DachSpielraum = 4f;

    /// <summary>Die Perspektivkamera bleibt auch über den Zeilen auf dem Nahnetz.</summary>
    private void ZeilenDaecherAktualisieren()
    {
        if (_zeilenDaecher.Count == 0 && _einzelDaecher.Count == 0 && _schmiedDetails.Count == 0) return;
        var nah = _kamera.Projection == Camera3D.ProjectionType.Perspective || _kamera.Size <= (_zeilenDachNah ? DachNahBis + DachSpielraum : DachNahBis - DachSpielraum);
        if (nah == _zeilenDachNah) return;
        _zeilenDachNah = nah;
        _schmiedDetails.RemoveAll(d => !IsInstanceValid(d.Teil));
        foreach (var detail in _schmiedDetails) detail.Teil.Visible = nah == detail.Nah;
        _zeilenDaecher.RemoveAll(d => !IsInstanceValid(d.Nah));
        foreach (var (n, f) in _zeilenDaecher) { n.Visible = nah && _zeilenFernModus != 1; f.Visible = !nah && _zeilenFernModus != 1; }
        BrandhuellenStufeSetzen(); // der Ruß auf dem Stroh wechselt mit
        _einzelDaecher.RemoveAll(d => !IsInstanceValid(d.Teil));
        foreach (var (teil, n, f) in _einzelDaecher)
        {
            var stoff = teil.GetSurfaceOverrideMaterial(0); // auch die individuelle Rußkopie behalten
            teil.Mesh = nah ? n : f;
            teil.SetSurfaceOverrideMaterial(0, stoff);
        }
    }

    /// <summary>Das Material der Zeilen (eins für alle Zeilen, bzw. die Kantenvariante): Arrays der Häuser, AO-Array der Zeilen.</summary>
    private ShaderMaterial ZeilenStoff(bool kante)
    {
        var vorhanden = kante ? _zeilenKante : _zeilenTrim;
        if (vorhanden is not null) return vorhanden;
        var stoff = new ShaderMaterial
        {
            Shader = GD.Load<Shader>(kante ? "res://assets/shader/building_trim_zeile_kante.gdshader" : "res://assets/shader/building_trim_zeile.gdshader"),
            ResourceName = kante ? "Zeile Kante" : "Zeile",
        };
        stoff.SetShaderParameter("albedo_tex", NeubauTextur<TextureLayered>("haeuser_ebenen_albedo.png"));
        stoff.SetShaderParameter("normal_tex", NeubauTextur<TextureLayered>("haeuser_ebenen_normal.png"));
        stoff.SetShaderParameter("orm_tex", NeubauTextur<TextureLayered>("haeuser_ebenen_orm.png"));
        stoff.SetShaderParameter("ao_uv2_tex", NeubauTextur<TextureLayered>("zeilen_ao_ebenen.png"));
        stoff.SetShaderParameter("pixel_look", Fenster.PixelLookAn ? 1f : 0f);
        if (kante) stoff.SetShaderParameter("kante_schwelle", NeubauBrand.KantenSchwelle(Fenster.PixelLookAn));
        _zeilenStoffe.Add(stoff);
        if (kante) _zeilenKante = stoff; else _zeilenTrim = stoff;
        return stoff;
    }

    /// <summary>Pixel-Look an oder aus (aus <see cref="NeubauPixelSetzen"/>): wie die Trim-Materialien der Neubauten.</summary>
    private void ZeilenPixelSetzen(bool an)
    {
        foreach (var stoff in _zeilenStoffe)
        {
            stoff.SetShaderParameter("pixel_look", an ? 1f : 0f);
            if (stoff == _zeilenKante) stoff.SetShaderParameter("kante_schwelle", NeubauBrand.KantenSchwelle(an));
        }
    }

    /// <summary>Farben und Ebenen eines Hauses der Zeile (fest aus Zeile und Parzelle, wie bei den Neubauten aus dem Standort).</summary>
    private static (Color Putz, Color Akzent) ZeilenFarben(string zeile, int parzelle, string satz)
    {
        var saat = (uint)(Zeilenplan.Streuwert(zeile) * 31 + (uint)parzelle * 7919);
        var hell = satz.StartsWith("zwerg") || satz.StartsWith("elb") || satz.StartsWith("halbling");
        return ((hell ? NeubauStein : NeubauPutz)[saat % (uint)NeubauPutz.Length], NeubauAkzent[(saat / 7) % (uint)NeubauAkzent.Length]);
    }

    private static (Volk Volk, int Stufe) ZeilenVolk(string satz)
    {
        var s = Zeilenplan.SatzVon(satz);
        var volk = s?.Volk switch { "zwerg" => Volk.Zwerg, "elb" => Volk.Elb, "halbling" => Volk.Halbling, _ => Volk.Mensch };
        return (volk, s?.Stufe ?? 1);
    }

    /// <summary>
    /// Baut eine Zeile: plant die Module (<see cref="Zeilenplan.Planen"/>), verschmilzt sie zu einem Netz, hängt Türknoten an und merkt
    /// die Sperrflächen (Grundriss des Erdgeschosses je Haus). Gibt den Knoten der Zeile zurück (null, wenn ein Satz fehlt).
    /// </summary>
    private Node3D? ZeileBauen(string kennung, IReadOnlyList<(float X, float Z)> linie, bool links, IReadOnlyList<Zeilenplan.Haus> haeuser)
    {
        var lagen = Zeilenplan.Planen(linie, links, haeuser, out var gestellt);
        if (gestellt < haeuser.Count) GD.PushWarning($"[zeilen] {kennung}: nur {gestellt} von {haeuser.Count} Häusern haben Platz auf der Vorderlinie");
        var knoten = new Node3D { Name = "Zeile_" + kennung };
        AddChild(knoten);
        var sammler = new Dictionary<string, ZeilenSammler> { ["trim"] = new(), ["kante"] = new(), ["fenster"] = new() };
        var dachNah = new ZeilenSammler();
        var dachFern = new ZeilenSammler();
        var tueren = 0;
        // Fenster-Varianten (Lochbilder): je Körper fest aus Kennung und Parzelle, nie zweimal dieselbe nebeneinander; Seitenstücke
        // für sich. Gibt es in der GLB keine Varianten (Objekte „<modul>_a“ …), bleibt es beim Modul ohne Zusatz.
        int Varianten(string satz, string name)
        {
            if (ZeilenModule(satz) is not { } m) return 0;
            var n = 0;
            while (m.ContainsKey(Zeilenplan.VariantenName(name, n))) n++;
            return n;
        }
        var koerperLagen = lagen.Where(l => Zeilenplan.Breite(l.Modul) > 0 && l.Parzelle >= 0).OrderBy(l => l.Parzelle).ToList();
        var wahl = Zeilenplan.VariantenWahl(kennung, koerperLagen.Select(l => (l.Satz, l.Modul, l.Parzelle)).ToList(), Varianten);
        var koerperVariante = new Dictionary<int, int>();
        for (var i = 0; i < koerperLagen.Count; i++) koerperVariante[koerperLagen[i].Parzelle] = wahl[i];
        var variantenGenutzt = 0;
        var gewaehlt = new SortedDictionary<int, string>();   // Körpervariante je Parzelle, fürs Log
        // Probezeilen ohne Zeilenbelegung. Blinde Seiten und Brandkappen
        // kennzeichnen hier die Anschlüsse am selben Haus.
        var anschluss = lagen.Where(l => l.Modul is "seite_blind" or "kappe_brand")
            .Select(l => (l.Parzelle, l.Gespiegelt)).ToHashSet();
        foreach (var l in lagen)
        {
            var profil = Traufprofil.Modul(l, new(anschluss.Contains((l.Parzelle, false)),
                anschluss.Contains((l.Parzelle, true)), Hinten: false));
            if (ZeilenModule(l.Satz) is not { } module) continue;
            var anzahl = Varianten(l.Satz, l.Modul);
            var name = l.Modul;
            if (anzahl > 0)
            {
                var istKoerper = Zeilenplan.Breite(l.Modul) > 0 && l.Parzelle >= 0;
                var index = istKoerper && koerperVariante.TryGetValue(l.Parzelle, out var k) ? k : Zeilenplan.Variante(kennung, l.Parzelle, l.Modul + (l.Gespiegelt ? "|r" : "|l"), anzahl);
                name = Zeilenplan.VariantenName(l.Modul, index);
                variantenGenutzt++;
                if (istKoerper) gewaehlt[l.Parzelle] = name;
            }
            if (!module.TryGetValue(name, out var modul)) continue;
            var (volk, stufe) = ZeilenVolk(l.Satz);
            var (putz, akzent) = ZeilenFarben(kennung, l.Parzelle, l.Satz);
            var ebene = Steinebenen.Ebene(volk, stufe);
            var aoEbene = Zeilenplan.AoEbene(l.Satz);
            // Bodenhöhe: Häuser je Parzelle in der Mitte des Grundrisses, Seitenstücke mit ihrem Haus
            var mitteX = l.Ox + l.Ex * l.Breite / 2f + l.Tx * Zeilenplan.Tiefe / 2f;
            var mitteZ = l.Oz + l.Ez * l.Breite / 2f + l.Tz * Zeilenplan.Tiefe / 2f;
            var y = BodenHoehe(mitteX, mitteZ);
            var lage = ZeilenModellLage(l, y);
            var buendig = modul.Dach is not null && l.Modul == "k_g8" && haeuser[l.Parzelle].Ecke;
            modul.Anhaengen(sammler, dachNah, dachFern, lage, buendig, buendig ? profil with { Seiten = profil.Seiten with { Hinten = false } } : profil,
                new Color(putz.R, putz.G, putz.B, ebene), new Color(akzent.R, akzent.G, akzent.B, aoEbene));
            // Körper (Haus) oder Seitenstück?
            var koerper = Zeilenplan.Breite(l.Modul) > 0 && l.Parzelle >= 0;
            var gerade = ZeilenLage(l with { Gespiegelt = false }, y);   // ohne Spiegelung: für Türknoten und Sperrfläche
            if (modul.Tuer is { } tuer && koerper)
            {
                knoten.AddChild(new Node3D { Name = $"Tuer_{l.Parzelle}", Transform = new Transform3D(gerade.Basis, lage * tuer) });
                tueren++;
            }
            if (koerper)
            {
                // Sperrfläche: Erdgeschoss (ohne Auskragung, ohne Dach); Giebelhäuser ohne die halbe Traufgasse
                var ein = Zeilenplan.StellungVon(l.Modul) == Zeilenplan.Stellung.Giebel ? Zeilenplan.Ein : 0f;
                var halb = new Vector3(l.Breite / 2f - ein, 2f, Zeilenplan.Tiefe / 2f);
                EgoMauerTeil(new Aabb(-halb, halb * 2f), gerade * new Transform3D(Basis.Identity, new Vector3(l.Breite / 2f, 2f, -Zeilenplan.Tiefe / 2f)), $"Zeile {kennung} Haus {l.Parzelle}");
            }
        }
        var netz = new ArrayMesh { ResourceName = "Zeile_" + kennung };
        foreach (var (art, s) in sammler)
        {
            if (s.Leer) continue;
            var flaeche = netz.GetSurfaceCount();
            s.Anhaengen(netz, art == "fenster");
            netz.SurfaceSetMaterial(flaeche, art switch { "kante" => ZeilenStoff(true), "fenster" => FensterStoff(Fenstergruppe.Wohnen), _ => ZeilenStoff(false) });
        }
        knoten.AddChild(new MeshInstance3D { Name = "Netz", Mesh = netz });
        ZeilenDachKnoten(knoten, kennung, dachNah, dachFern);
        GD.Print($"[zeilen] {kennung}: {lagen.Count} Module, {lagen.Count(l => Zeilenplan.Breite(l.Modul) > 0 && l.Parzelle >= 0)} Häuser, "
                 + $"{netz.GetSurfaceCount()} Flächen, {sammler.Values.Sum(s => s.Dreiecke)} Dreiecke, {dachNah.Dreiecke} Dreiecke Strohdach (Fern {dachFern.Dreiecke}), {tueren} Türen, {variantenGenutzt} Module mit Variante"
                 + (gewaehlt.Count > 0 ? ": " + string.Join(" ", gewaehlt.Values) : ""));
        return knoten;
    }

    private static Transform3D ModellImPlatz(Hauslage h) => new(
        new Basis(new Vector3((float)h.Xx, 0, (float)h.Xz), Vector3.Up, new Vector3((float)h.Zx, 0, (float)h.Zz)),
        new Vector3((float)h.X, 0, (float)h.Z));

    private static Transform3D ZeilenModellLage(Zeilenplan.Lage l, float y)
    {
        var lage = ZeilenLage(l, y);
        return l.Parzelle < 0 ? lage : lage * ModellImPlatz(Hauslage.Zeile(l.Satz, l.Breite));
    }

    /// <summary>Lage eines Moduls: Modul-x entlang der Gasse, Modul-z zur Gasse (die GLB hat die Tiefe bei −z), gespiegelt x → Breite − x.</summary>
    private static Transform3D ZeilenLage(Zeilenplan.Lage l, float y)
    {
        var ex = new Vector3(l.Ex, 0, l.Ez);
        var ez = -new Vector3(l.Tx, 0, l.Tz);
        var ursprung = new Vector3(l.Ox, y, l.Oz);
        if (l.Gespiegelt) { ursprung += ex * l.Breite; ex = -ex; }
        return new Transform3D(new Basis(ex, Vector3.Up, ez), ursprung);
    }

    // Alle Angaben im ungestreckten Parzellenrahmen. +Z schaut zur Straße.
    // Eine freie Seite lässt das Original unverändert. Die Rückseite bleibt
    // bis zur Lieferung des dritten Nachbarbits durch den Plan geschlossen.
    public readonly record struct Traufseiten(bool Links, bool Rechts, bool Hinten);
    private static Traufseiten Traufen(Zeilenbelegung.Haus h) =>
        new(h.NachbarLinks, h.NachbarRechts, Hinten: true);

    public readonly record struct Traufprofil(float Breite, float Tiefe, Traufseiten Seiten)
    {
        // Stetig mit Steigung 1 am Ansatz. Selbst bei langem Überstand bleiben
        // Saum, Brett und Untersicht getrennt und mindestens 1 cm im eigenen Feld.
        private static float Rand(float d) => 0.01f + 0.15f * 0.15f / (0.31f - d);

        public Vector3 Punkt(Vector3 p)
        {
            if (Seiten.Links && p.X < 0.16f) p.X = Rand(p.X);
            if (Seiten.Rechts && p.X > Breite - 0.16f) p.X = Breite - Rand(Breite - p.X);
            if (Seiten.Hinten && p.Z < 0.16f - Tiefe) p.Z = Rand(Tiefe + p.Z) - Tiefe;
            return p;
        }

        public static Traufprofil Modul(Zeilenplan.Lage l, Traufseiten s)
        {
            if (l.Parzelle < 0 || l.Breite <= 0f) return default;
            // Aneinanderstoßende Traufhäuser teilen bereits die gleiche Kante.
            // Das gilt auch für die zugehörigen Brandkappen. Keine Lücke öffnen.
            if (l.Modul.StartsWith("k_t", System.StringComparison.Ordinal) || l.Modul == "kappe_brand")
                s = new(false, false, s.Hinten);
            if (l.Gespiegelt) s = new(s.Rechts, s.Links, s.Hinten);
            return new(l.Breite, Zeilenplan.Tiefe, s);
        }
    }

    /// <summary>Sammelt die Flächen einer Art aus vielen Modulen in ein Netz (Ecken in die Lage gerechnet, gespiegelte mit umgedrehtem Umlauf).</summary>
    private sealed class ZeilenSammler
    {
        readonly List<Vector3> _ecken = new(), _normalen = new();
        readonly List<float> _tangenten = new(), _c0 = new(), _c1 = new();
        readonly List<Vector2> _uv = new(), _uv2 = new();
        readonly List<Color> _farben = new();
        readonly List<int> _index = new();
        List<int>? _fern;
        public bool Leer => _index.Count == 0;
        public int Dreiecke => _index.Count / 3;
        /// <summary>So viele Einträge hat die Eckenfolge bisher: Anfang und Ende eines Hauses für den Ruß (<see cref="Brandausschnitt"/>).</summary>
        public int Laenge => _index.Count;

        public void Hinzu(Godot.Collections.Array felder, Transform3D lage, Color c0, Color c1, Traufprofil profil, Abschluss hinten = Abschluss.Frei, int grundzahl = 0)
        {
            var ecken = felder[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var normalen = felder[(int)Mesh.ArrayType.Normal].AsVector3Array();
            var tangenten = felder[(int)Mesh.ArrayType.Tangent].VariantType == Variant.Type.Nil ? null : felder[(int)Mesh.ArrayType.Tangent].AsFloat32Array();
            var uv = felder[(int)Mesh.ArrayType.TexUV].AsVector2Array();
            var uv2 = felder[(int)Mesh.ArrayType.TexUV2].VariantType == Variant.Type.Nil ? null : felder[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
            var farben = felder[(int)Mesh.ArrayType.Color].VariantType == Variant.Type.Nil ? null : felder[(int)Mesh.ArrayType.Color].AsColorArray();
            var index = felder[(int)Mesh.ArrayType.Index].AsInt32Array();
            var spiegel = lage.Basis.Determinant() < 0;
            var normBasis = lage.Basis.Inverse().Transposed();
            var start = _ecken.Count;
            for (var i = 0; i < ecken.Length; i++)
            {
                var v = ecken[i];
                // Am G8-Knick liegt hinter dem Giebel die Querzeile. Auch bei gedrehtem
                // Haus nur die hintere Wulst und die Enden der Bohlen zurücknehmen.
                if (hinten == Abschluss.Bohlen && v.Z < -Zeilenplan.Tiefe - .25f)
                    v.Z = -Zeilenplan.Tiefe + .015f;
                if (hinten == Abschluss.Reet && v.Z < -Zeilenplan.Tiefe + .08f)
                    v.Z = -Zeilenplan.Tiefe + .08f + (v.Z + Zeilenplan.Tiefe - .08f) * .09f;
                _ecken.Add(lage * profil.Punkt(v));
                _normalen.Add((normBasis * normalen[i]).Normalized());
                if (tangenten is not null)
                {
                    var t = (lage.Basis * new Vector3(tangenten[i * 4], tangenten[i * 4 + 1], tangenten[i * 4 + 2])).Normalized();
                    _tangenten.AddRange(new[] { t.X, t.Y, t.Z, spiegel ? -tangenten[i * 4 + 3] : tangenten[i * 4 + 3] });
                }
                else _tangenten.AddRange(new[] { 1f, 0f, 0f, 1f });
                _uv.Add(uv[i]);
                _uv2.Add(uv2 is null ? Vector2.Zero : uv2[i]);
                _farben.Add(farben is null ? new Color(0, 0, 0) : farben[i]);
                _c0.AddRange(new[] { c0.R, c0.G, c0.B, c0.A });
                _c1.AddRange(new[] { c1.R, c1.G, c1.B, c1.A });
            }
            // Erst ab der ersten Tonfläche lohnt ein zweiter Index. Er enthält
            // auch alle vorherigen und nachfolgenden Teile der Häuserzeile.
            if (grundzahl > 0) _fern ??= new List<int>(_index);
            int beginn = _index.Count;
            for (var i = 0; i + 2 < index.Length; i += 3)
            {
                if (spiegel) { _index.Add(start + index[i]); _index.Add(start + index[i + 2]); _index.Add(start + index[i + 1]); }
                else { _index.Add(start + index[i]); _index.Add(start + index[i + 1]); _index.Add(start + index[i + 2]); }
            }
            if (_fern is not null)
                _fern.AddRange(_index.GetRange(beginn, grundzahl > 0 ? grundzahl : _index.Count - beginn));
        }

        public void Anhaengen(ArrayMesh netz, bool fenster)
        {
            var felder = new Godot.Collections.Array();
            felder.Resize((int)Mesh.ArrayType.Max);
            var ecken = _ecken.ToArray();
            var index = _index.ToArray();
            felder[(int)Mesh.ArrayType.Vertex] = ecken;
            felder[(int)Mesh.ArrayType.Normal] = _normalen.ToArray();
            felder[(int)Mesh.ArrayType.Tangent] = _tangenten.ToArray();
            felder[(int)Mesh.ArrayType.TexUV] = _uv.ToArray();
            if (fenster)
            {
                // jedes Fenster mit eigener Kennung (Fensterlicht, Silhouetten der Bewohner), wie FensterNetz
                var (farben, flaechenUv) = FensterKennungen(ecken, index);
                // Mehrere Völker teilen ein Zeilennetz. Die Ebene des Moduls steht im vierten Kanal.
                for (int i = 0; i < ecken.Length; i++)
                {
                    int ebene = (int)_c0[4 * i + 3];
                    if ((uint)ebene < Steinebenen.Haeuser.Length)
                        flaechenUv[i].X += 8 * Stubenwahl.StilAusModell(Steinebenen.Haeuser[ebene].Name);
                }
                felder[(int)Mesh.ArrayType.Color] = farben;
                felder[(int)Mesh.ArrayType.TexUV2] = flaechenUv;
            }
            else
            {
                felder[(int)Mesh.ArrayType.Color] = _farben.ToArray();
                felder[(int)Mesh.ArrayType.TexUV2] = _uv2.ToArray();
                felder[(int)Mesh.ArrayType.Custom0] = _c0.ToArray();
                felder[(int)Mesh.ArrayType.Custom1] = _c1.ToArray();
            }
            felder[(int)Mesh.ArrayType.Index] = index;
            var format = fenster ? 0 : ((long)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift)
                                     | ((long)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom1Shift);
            netz.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, felder, null,
                _fern is null ? null : new Godot.Collections.Dictionary { [Dachreihen.ZiegelFehler] = _fern.ToArray() },
                (Mesh.ArrayFormat)format);
        }
    }

    /// <summary>
    /// Startoption <c>--zeilenprobe=&lt;1|2|3|4|5|6&gt;[@x,z]</c> (aus <see cref="NeubauProbeStarten"/>; 4 und 5: <see cref="ZeilenProbeVoelker"/>): Probezeilen um die Stelle x,z
    /// (Standard −38, 22), ohne Kern und ohne Kartenänderung. <c>1</c>: Zeile mit rechtem Knick, die Häuser links der Laufrichtung –
    /// Schenkel A Bürgerhäuser mit dem Giebel zur Gasse (6, 4, 8 m; Traufgassen dazwischen) und das Giebelhaus an der Ecke, Schenkel B um die Ecke
    /// eine Kulissenzeile, seit dem 21.11.2026 ebenfalls mit dem Giebel zur Gasse (6, 8, 6 m). <c>2</c>: dieselbe Zeile mit schrägem Knick (45°) – statt des
    /// Hauses an der Ecke das Keilstück (Hofmauer mit Tor). <c>3</c>: Zeile 1 und ihr gegenüber eine zweite, deren Häuser rechts der
    /// Laufrichtung stehen (Gasse von 6 m dazwischen), alle Körper und Seitenstücke gemischt.
    /// </summary>
    private void ZeilenProbeStarten()
    {
        if (ZeilenProbe is not { Length: > 0 } probe || probe == "0") return;
        var ort = new Vector2(-38, 22);
        var teile = probe.Split('@');
        if (teile.Length == 2 && teile[1].Split(',') is { Length: 2 } xz
            && float.TryParse(xz[0], System.Globalization.CultureInfo.InvariantCulture, out var x)
            && float.TryParse(xz[1], System.Globalization.CultureInfo.InvariantCulture, out var z)) ort = new Vector2(x, z);
        if (teile[0] == "6")
        {
            if (_karte is null || _wirtschaft is null ||
                Hauslage.Probenfront(_karte, _wirtschaft.Bauen, (ort.X, ort.Y), _proben) is not { } front)
            {
                GD.PushWarning("[hausprobe] Keine freie Straßenfront für die vier Giebel gefunden.");
                return;
            }
            GD.Print($"[hausprobe] Wunsch {ort}, Mitte {new Vector2((float)front.X, (float)front.Z)}, zur Straße {new Vector2(-(float)front.Tx, -(float)front.Tz)}");
            var stroh = Zeilenplan.Strohprobe(front, ZeilenProbeSatz);
            ZeileBauen("Probe", stroh.Linie, true, stroh.Haeuser);
            return;
        }
        var platz = teile[0] switch
        {
            "5" => new Reichsgilde.Core.Bauen.Kartenrechteck(-30, -106, 8, 8),
            "4" => new Reichsgilde.Core.Bauen.Kartenrechteck(-26, -40, 8, 8),
            "3" => new Reichsgilde.Core.Bauen.Kartenrechteck(-18, -20, 8, 40),
            _ => new Reichsgilde.Core.Bauen.Kartenrechteck(-18, -20, 26, 8),
        };
        if (Probenort(ort, platz) is not { } frei) return;
        ort = frei;
        if (teile[0] is "4" or "5") { ZeilenProbeVoelker(teile[0] == "5", ort); return; }
        var s = ZeilenProbeSatz;
        string B(int breite) => Zeilenplan.Koerper(Zeilenplan.Zeilenart.Buerger, breite);
        string K(int breite) => Zeilenplan.Koerper(Zeilenplan.Zeilenart.Kulisse, breite);
        var anfang = (ort.X - 18, ort.Y + 8);
        var knick = (ort.X + 8, ort.Y + 8);
        if (teile[0] == "2")
        {
            // schräger Knick: 45° nach links, Innenwinkel 135° – je Schenkel bleiben 3,3 m frei, dort steht das Keilstück
            var schraeg = new List<(float, float)> { anfang, knick, (knick.Item1 + 17, knick.Item2 - 17) };
            ZeileBauen("Probe", schraeg, true, new List<Zeilenplan.Haus> { new(s, B(6)), new(s, B(4)), new(s, B(8)), new(s, K(6)), new(s, K(8)), new(s, K(6)) });
            return;
        }
        // Vorderlinie: 26 m nach Osten (18 m Häuser und das Haus an der Ecke), dann 28 m nach Norden; die Häuser stehen links (nördlich bzw. westlich)
        var linie = new List<(float, float)> { anfang, knick, (knick.Item1, knick.Item2 - 28) };
        ZeileBauen("Probe", linie, true, new List<Zeilenplan.Haus> { new(s, B(6)), new(s, B(4)), new(s, B(8)), new(s, "k_g8", 0f, true), new(s, K(6)), new(s, K(8)), new(s, K(6)) });
        if (teile[0] != "3") return;
        // Gegenüber (6 m Gasse): von Westen nach Osten, dann nach Süden; die Häuser stehen rechts (südlich bzw. westlich)
        var gegen = new List<(float, float)> { (anfang.Item1, anfang.Item2 + 6), (knick.Item1, knick.Item2 + 6), (knick.Item1, knick.Item2 + 32) };
        ZeileBauen("Probe_gegen", gegen, false, new List<Zeilenplan.Haus> { new(s, K(6)), new(s, B(6)), new(s, K(6)), new(s, "k_g8", 0f, true), new(s, B(4)), new(s, K(8)), new(s, B(6)) });
    }

    /// <summary>
    /// Probezeilen aller Völker. <c>4</c> (gemischt): eine Zeile mit rechtem Knick, in der Menschen, Zwerge und Elben aller Stufen
    /// nebeneinander wohnen, die Halblinge am Zeilenende (Nutzer 20.11.2026). <c>5</c> (Muster): je Volk eine eigene Zeile, 30 m
    /// hintereinander (Mensch bei x,z, dann Zwerg, Elb, Halbling nach Norden) – Stufe 1 bis 3 als Giebelhäuser verschiedener Breite, das
    /// Haus der Stufe 3 an der Ecke und um die Ecke je ein Haus der Stufen 3 und 2.
    /// </summary>
    private void ZeilenProbeVoelker(bool muster, Vector2 ort)
    {
        static Zeilenplan.Haus H(string satz, string modul) => new(satz, modul);
        if (!muster)
        {
            var linie = new List<(float, float)> { (ort.X - 26, ort.Y + 8), (ort.X + 8, ort.Y + 8), (ort.X + 8, ort.Y - 40) };
            ZeileBauen("Probe_gemischt", linie, true, new List<Zeilenplan.Haus>
            {
                H("mensch_s1", "k_g6"), H("mensch_s2", "k_g6"), H("mensch_s3", "k_g8"), H("zwerg_s2", "k_g6"), new("zwerg_s3", "k_g8", 0f, true),
                H("elb_s1", "k_g6"), H("elb_s2", "k_g8"), H("elb_s3", "k_g6"), H("zwerg_s1", "k_g6"),
                H("halbling_s2", "k_g6"), H("halbling_s3", "k_g4"), H("halbling_s1", "k_g4"),
            });
            return;
        }
        var voelker = new[] { "mensch", "zwerg", "elb", "halbling" };
        for (var i = 0; i < voelker.Length; i++)
        {
            var v = voelker[i];
            var z = ort.Y + 8 - i * 30;
            var linie = new List<(float, float)> { (ort.X - 30, z), (ort.X + 8, z), (ort.X + 8, z - 24) };
            ZeileBauen("Probe_" + v, linie, true, new List<Zeilenplan.Haus>
            {
                H(v + "_s1", "k_g6"), H(v + "_s1", "k_g4"), H(v + "_s2", "k_g6"), H(v + "_s2", "k_g8"), H(v + "_s3", "k_g6"), new(v + "_s3", "k_g8", 0f, true),
                H(v + "_s3", "k_g8"), H(v + "_s2", "k_g6"),
            });
        }
    }

    /// <summary>Satz der Probezeilen: <c>--zeilensatz=&lt;name&gt;</c> (Standard mensch_s1; unbekannte Namen fallen darauf zurück).</summary>
    private static string ZeilenProbeSatz => NeubauOption("--zeilensatz") is { Length: > 0 } name && Zeilenplan.SatzVon(name) is not null ? name : Zeilenplan.Saetze[0].Name;
}
