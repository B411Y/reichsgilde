using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Bauen;

namespace Reichsgilde;

/// <summary>
/// Neubau der Gebäude: Wohnhaus Mensch, Stufe 1, in vier Grundformen (Probe und Paket 1) – Teil der <c>partial class Stadtansicht</c>.
///
/// Die neuen Häuser (<c>assets/modelle/gebaeude/neubau/</c>, gebaut von <c>tools/modelle/neubau/</c>) folgen dem Style-Guide
/// „3D-Asset-Pipeline“: ein gemeinsames Trim-Sheet (<c>assets/texturen/neubau/trim_*.png</c>) mit dem Shader
/// <c>building_trim.gdshader</c>, gebackene Verdeckung auf UV2, Putz- und Akzentfarbe je Haus als Instanz-Uniform.
///
/// <b>Zusammenspiel mit dem Bestand.</b> Brandschaden, Fensterlicht, Traufen und Schattenproxys erkennen ihre Flächen am
/// Materialnamen eines <see cref="BaseMaterial3D"/> im Netz. Deshalb trägt das Netz benannte Standardmaterialien mit den
/// Trim-Texturen („Stroh“, „Strohkante“, „Fachwerk“, „Lehmputz“, „Bruchstein“, „Fenster“), und der Trim-Shader liegt als
/// Override der Fläche darüber: Der Brand tauscht das Override und stellt es nach der Reparatur wieder her. Die
/// Oberflächendetails (Relief, Pixel-Fassung, Nässe: <c>Oberflaechendetails.cs</c>) lassen Materialien mit eigener Textur
/// unangetastet – die neuen Häuser bekommen davon also nichts (offene Frage, <c>docs/bereiche/darstellung.md</c>).
///
/// <b>Innenansicht am Ort.</b> Der Innenraum (<c>…_innen.glb</c>) hat dieselben Maße wie die Hülle. Betritt der Spieler die
/// Wohnstube, hängt er als Knoten „InteriorRoot“ im Haus in der Stadt; die Raumkamera steht darin und sieht durch die
/// Fensteröffnungen die echte Stadt samt Passanten (die Scheiben mit dem Fensterlicht sind solange ausgeblendet). Beim
/// Verlassen wird „InteriorRoot“ unsichtbar und nimmt nicht mehr an der Verarbeitung teil.
///
/// Die Neubau-Wohnhäuser sind seit 02.12.2026 Standard; <c>--neubauprobe=0</c> schaltet auf die alten Modelle zurück. Mit Startoption (<c>docs/STARTOPTIONEN.md</c>): <c>--neubauform=…</c>, <c>--neubaureihe=…</c>,
/// <c>--neubaumessung=…</c>. Mit <c>--neubauprobe=0</c> steht überall das bisherige <c>fachwerkhaus.glb</c>.
/// </summary>
public partial class Stadtansicht
{
    private const string NeubauOrdner = "gebaeude/neubau/";
    private const string NeubauWohnhaus = NeubauOrdner + "wohnhaus_mensch_s1_g1";
    /// <summary>Grundformen des Wohnhauses der Stufe 1 (Nutzer, 14.11.2026): 1 schmal und hoch, 2 breit, 3 mit Schuppen, 4 mit Laube.</summary>
    private const int NeubauGrundformen = 4;
    private const string AltesWohnhaus = "gebaeude/fachwerkhaus";
    private const string NeubauTexturen = "res://assets/texturen/neubau/";

    private static string? NeubauOption(string name) =>
        OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..].Trim();

    /// <summary>Startoption <c>--neubauprobe=1</c>: das Wohnhaus der Stufe 0 kommt aus dem Neubau, die Wohnstube liegt im Haus.</summary>
    private static readonly bool NeubauProbeAn = NeubauSchalter.Wohnhaeuser; // der Schalter steht bei Vorladen.cs, dort hängt das Vorladen der Arrays an ihm

    // Putz- und Akzentfarben aus dem Style-Guide (5.3); fest je Standort
    private static readonly Color[] NeubauPutz = { new(1.0f, 0.98f, 0.94f), new(0.95f, 0.88f, 0.72f), new(0.88f, 0.86f, 0.82f), new(0.92f, 0.80f, 0.75f) };
    // Zwerge: im Putzband liegt dunkler Quader statt Putz – nur vier graue Töne, keine Putzfarben
    private static readonly Color[] NeubauStein = { new(1.0f, 1.0f, 1.0f), new(0.90f, 0.92f, 0.95f), new(0.95f, 0.91f, 0.86f), new(0.86f, 0.86f, 0.84f) };
    private const float NeubauDeckenlicht = 6.0f; // Stärke des Deckenlichts (Licht_Decke)
    private static readonly Color[] NeubauAkzent = { new(0.22f, 0.35f, 0.55f), new(0.25f, 0.42f, 0.28f), new(0.55f, 0.22f, 0.20f), new(0.45f, 0.36f, 0.28f) };
    private readonly Dictionary<string, ShaderMaterial> _neubauStoffe = new();   // außen eines für alle Häuser („haeuser“), innen eines je Gruppe
    private readonly Dictionary<string, StandardMaterial3D> _neubauGrund = new(); // benannte Grundmaterialien fürs Netz
    private readonly HashSet<Mesh> _neubauNetze = new();
    private readonly Dictionary<string, Node3D> _neubauHaeuser = new();          // Kennung (wohnhaus:…) → Wurzel des Modells
    private Shader? _neubauShader, _neubauKantenShader, _moebelTripoShader;
    private readonly List<ShaderMaterial> _neubauKopien = new();                  // Kopien der Trim-Materialien (Brandschaden am Dach): folgen dem Pixel-Look
    private Node3D? _neubauInnen;      // der sichtbare „InteriorRoot“ (null: niemand ist drinnen)
    private bool NeubauInnenAktiv => _neubauInnen is not null;

    /// <summary>Startoption <c>--neubauform=1…4</c>: alle neuen Wohnhäuser in dieser Grundform (ohne Angabe fest zufällig je Platz).</summary>
    private static readonly int NeubauFormFest = int.TryParse(NeubauOption("--neubauform"), out var form) && form is >= 1 and <= NeubauGrundformen ? form : 0;

    /// <summary>Die Datei des neuen Wohnhauses einer Grundform und Stufe (1 Fachwerkhaus, 2 Bürgerhaus, 3 Steinhaus).</summary>
    /// Zwerge wohnen in ihren eigenen Häusern (<c>wohnhaus_zwerg_s…</c>: Stein, Schindeln bzw. Schiefer), Elben ebenso (<c>wohnhaus_elb_s…</c>:
    /// helles Fachwerk, Schindeln bzw. Schiefer, Steinhaus mit Schildgiebel), Halblinge ebenso (<c>wohnhaus_halbling_s…</c>: Stufe 1 Fachwerk unter
    /// dickem Stroh, Stufen 2/3 roter Backstein und blaues Schieferdach nach den Vorlagen); fehlt eine Datei, wie die Menschen. Alle anderen
    /// Völker vorerst im Haus der Menschen.
    private static string NeubauWohnhausForm(int form, int stufe = 1, Volk? volk = null) =>
        NeubauOrdner + $"wohnhaus_{(volk switch { Volk.Zwerg => "zwerg", Volk.Elb => "elb", Volk.Halbling => "halbling", _ => "mensch" })}_s{stufe}_g{form}";

    /// <summary>Startoption <c>--neubauvolk=zwerg|elb|halbling|mensch</c> (mit <c>--neubauprobe=1</c>): alle neuen Wohnhäuser im Stil dieses Volks, gleich wem sie
    /// gehören – nur für Bilder und Klicktests (auch die Häuser von <c>--neubaureihe</c>, die keinen Besitzer haben).</summary>
    private static readonly Volk? NeubauVolkFest = NeubauOption("--neubauvolk")?.ToLowerInvariant() switch { "zwerg" => Volk.Zwerg, "elb" => Volk.Elb, "halbling" => Volk.Halbling, "mensch" => Volk.Mensch, _ => null };

    /// <summary>Das Volk, in dessen Stil ein Haus gebaut wird: das Volk des Oberhaupts seines Besitzers (null: ohne Familie, dann wie die Menschen).</summary>
    private static Volk? NeubauVolk(Stadtwirtschaft w, Konto? besitzer) => besitzer is null ? null : w.Familien.Von(besitzer)?.Oberhaupt.Volk;

    /// <summary>
    /// Startoption <c>--neubaustufe=1…5</c> (mit <c>--neubauprobe=1</c>): alle neuen Wohnhäuser zeigen das Modell dieser Stufe, gleich welche
    /// Stufe der Kern ihnen gibt – nur für Bilder und Klicktests (Einrichtung, Räume und Befehle richten sich weiter nach dem Kern).
    /// </summary>
    private static readonly int NeubauStufeFest = int.TryParse(NeubauOption("--neubaustufe"), out var nstufe) && nstufe is >= 1 and <= 5 ? nstufe : 0;

    /// <summary>Die Wohnhausmodelle des Katalogs und die Stufe ihres Neubaus (1 Fachwerkhaus … 3 Steinhaus, 4 Stadtpalais, 5 Stadthof; Kern-Stufe plus 1).
    /// Stadtpalais und Stadthof haben keine alten Modelle mehr (gelöscht 04.12.2026): Der Katalog nennt dort schon das Haus der Menschen
    /// (<c>wohnhaus_mensch_s4_g1</c>, <c>_s5_g1</c>), <see cref="NeubauModell"/> setzt das Haus des Volks ein.</summary>
    private static readonly Dictionary<string, int> NeubauStufen = new()
    {
        [AltesWohnhaus] = 1, ["gebaeude/buergerhaus"] = 2, ["gebaeude/steinhaus"] = 3, ["gebaeude/neubau/wohnhaus_mensch_s4_g1"] = 4, ["gebaeude/neubau/wohnhaus_mensch_s5_g1"] = 5,
    };

    /// <summary>
    /// Feste Zufallszahl eines Platzes (auf einen halben Meter gerundet): in jeder Partie und auf jedem Rechner dieselbe, anders
    /// als <c>HashCode.Combine</c>, das je Programmstart anders würfelt. Nur Darstellung – der Kern kennt die Grundform nicht.
    /// </summary>
    private static uint NeubauPlatzSaat(Vector3 ort) => Hauslage.PlatzSaat(ort.X, ort.Z);

    /// <summary>Die Grundform des Wohnhauses auf einem Platz: mit <c>--neubauform</c> die gewählte, sonst fest zufällig aus dem Platz.
    /// Stadtpalais und Stadthof (Stufe 4 und 5) gibt es nur in Grundform 1.</summary>
    private static int NeubauGrundform(Vector3 platz, int stufe) => stufe >= 4 ? 1 : NeubauFormFest > 0 ? NeubauFormFest : 1 + (int)(NeubauPlatzSaat(platz) % NeubauGrundformen);

    /// <summary>
    /// Welche Datei für das Wohnhaus eingesetzt wird: mit <c>--neubauprobe=1</c> das neue Haus in der Grundform des Platzes und der Stufe
    /// des Katalogmodells (Fachwerkhaus, Bürgerhaus, Steinhaus) statt des bisherigen Modells.
    /// </summary>
    /// Stufen 2 und 3: nur, wenn die Grundform schon gebaut ist (sonst bleibt das bisherige Modell).
    private static string NeubauModell(string datei, Vector3 platz, Volk? volk = null)
    {
        if (!NeubauStufen.TryGetValue(datei, out var stufe) || !NeubauProbeAn && stufe < 4) return datei; // Stadtpalais und Stadthof: nur Neubau, auch mit --neubauprobe=0
        volk = NeubauVolkFest ?? volk;
        if (NeubauStufeFest > 0) stufe = NeubauStufeFest;
        var neu = NeubauWohnhausForm(NeubauGrundform(platz, stufe), stufe, volk);
        if (volk is Volk.Zwerg or Volk.Elb or Volk.Halbling && !ResourceLoader.Exists($"res://assets/modelle/{neu}.glb")) neu = NeubauWohnhausForm(NeubauGrundform(platz, stufe), stufe); // Haus des Volks fehlt: Haus der Menschen
        return ResourceLoader.Exists($"res://assets/modelle/{neu}.glb") ? neu : datei; // Rückfall auf das alte Modell (Stufen 1–3), keine Lücke
    }

    private static T NeubauTextur<T>(string name) where T : Resource => Vorladen.Laden<T>(NeubauTexturen + name)!; // aus dem Hintergrundladen (Vorladen.cs), sonst wie GD.Load


    /// <summary>
    /// Die Gruppe eines Modells: der Dateiname ohne Stufe und Grundform („wohnhaus_mensch_s1_g1“ → „wohnhaus_mensch“), innen mit
    /// „_innen“. Alle Häuser einer Gruppe liegen im selben AO-Atlas (<c>tools/modelle/neubau/ao_atlas.json</c>) und teilen ein Material.
    /// </summary>
    /// <summary>Das Außenmodell des Kölner Rathauses (<c>gebaeude/koelner_rathaus</c>) trägt das Trim-Material wie die Neubauten, aber mit eigenem Blatt.</summary>
    private const string KoelnRathausName = "koelner_rathaus";
    private static bool IstKoelnRathaus(string datei) => datei.EndsWith("/" + KoelnRathausName);

    private static string NeubauGruppe(string datei)
    {
        var name = datei[(datei.LastIndexOf('/') + 1)..];
        if (name == KoelnRathausName) return KoelnRathausName; // Köln: eigenes Blatt und eigener AO-Atlas (koelner_rathaus_*)
        if (WohnraumGruppe(name) is { } raeume) return raeume; // Hinterzimmer, Bibliothek: eigene Gruppe (Stadtansicht.Wohnraeume.cs)
        var innen = name.EndsWith("_innen");
        if (name.StartsWith("rathaus")) return innen ? "rathaus_innen" : "rathaus"; // Rathaus: Hülle und sieben Räume (Stadtansicht.Rathausneubau.cs)
        if (name.StartsWith("dom_")) return innen ? "dom_innen" : "dom";            // Dome: Hülle und Innenraum je Dom (Stadtansicht.Domneubau.cs)
        if (innen) name = name[..^"_innen".Length];
        var stufe = System.Text.RegularExpressions.Regex.Match(name, "_s(\\d+)_g\\d+$") is { Success: true } m ? int.Parse(m.Groups[1].Value) : 1;
        name = System.Text.RegularExpressions.Regex.Replace(name, "_s\\d+_g\\d+$", "");
        // die Hüllen von Bürgerhaus und Steinhaus haben je einen eigenen AO-Atlas mit größeren Zellen (tools/modelle/neubau/ao_atlas.json),
        // Stadtpalais und Stadthof (Stufe 4 und 5) teilen sich je Volk einen („_s45“); ihre Wohnstuben liegen auf den Plätzen 12 und 13 der Innen-Gruppe
        return innen ? name + "_innen" : stufe >= 4 ? $"{name}_s45" : stufe >= 2 ? $"{name}_s{stufe}" : name;
    }

    /// <summary>
    /// Das Trim-Sheet eines Modells: Stufe 1 <c>trim</c> bzw. <c>innen_trim</c>, Stufen 2 und 3 <c>trim_s2</c>, <c>trim_s3</c> (Stufen 4 und 5 ebenfalls <c>trim_s3</c>) bzw.
    /// <c>innen_trim_s23</c> (gleiche Bänder, Ziegel bzw. Schiefer statt Stroh; tools/modelle/neubau/trimsheet_stufen.py), die Räume
    /// <c>raeume_innen_trim</c> (Stadtansicht.Wohnraeume.cs). Der AO-Atlas bleibt der der Gruppe.
    /// </summary>
    private static string NeubauBlatt(string datei)
    {
        var name = datei[(datei.LastIndexOf('/') + 1)..];
        // gleiche Bänder, anderer Inhalt: Zwerge (tools/modelle/neubau/trimsheet_zwerg*.py), Elben (trimsheet_elb.py, Räume raeume_trimsheet_elb.py),
        // Halblinge (trimsheet_halbling.py; Räume ab Stufe 2 raeume_innen_trim_halbling)
        var volk = name.StartsWith("wohnhaus_zwerg_") ? "_zwerg" : name.StartsWith("wohnhaus_elb_") ? "_elb" : name.StartsWith("wohnhaus_halbling_") ? "_halbling" : "";
        if (WohnraumGruppe(name) is not null) return "raeume_innen_trim" + volk;
        if (name == KoelnRathausName) return "koelner_rathaus_trim";   // Köln: Blatt koelner_rathaus_ebenen_* (Bänder: Schiefer, Basalt, Tuff, Trachyt, Holz, Kleinteile)
        if (name.StartsWith("rathaus")) return name.EndsWith("_innen") ? "rathaus_innen_trim" : "rathaus_trim"; // Rathaus: eigene Blätter (Schiefer, Quader, Steinplatten)
        // Dome: eigene Blätter (Werkstein, Sandstein, Schachbrett); die Hülle des Doms evangelisch: gleiche Bänder, Backstein statt Werkstein (dom_trimsheet.py)
        if (name.StartsWith("dom_")) return name.EndsWith("_innen") ? "dom_innen_trim" : name == "dom_evangelisch" ? "dom_evangelisch_trim" : "dom_trim";
        var innen = name.EndsWith("_innen");
        var stufe = System.Text.RegularExpressions.Regex.Match(name, @"_s(\d+)_g\d+") is { Success: true } m ? int.Parse(m.Groups[1].Value) : 1;
        return (stufe <= 1 ? (innen ? "innen_trim" : "trim") : innen ? "innen_trim_s23" : $"trim_s{System.Math.Min(stufe, 3)}") + volk;
    }

    /// <summary>
    /// Das Trim-Material: außen EINES für alle Häuser aller Völker (Steinebenen: Trim-Sheets und AO-Atlanten als Texture2DArray, die
    /// Ebene wählt jedes Haus über Instanz-Uniformen, siehe <see cref="Steinebenen"/>), innen eines je Gruppe (Array mit den Innenblättern, Ebene und AO-Ebene je Modell).
    /// </summary>
    private ShaderMaterial NeubauStoff(string datei, bool kante = false, bool efeu = false)
    {
        var gruppe = NeubauGruppe(datei);
        var innen = gruppe.EndsWith("_innen");
        if (gruppe.StartsWith("rathaus") || gruppe.StartsWith("dom") || gruppe == KoelnRathausName) return RathausStoff(datei, gruppe, innen, kante); // eigene Trim-Sheets (Arrays mit einer Ebene), derselbe Shader
        var schluessel = (innen ? gruppe : "haeuser") + (kante ? "|kante" : "") + (efeu ? "|efeu" : "");
        if (_neubauStoffe.TryGetValue(schluessel, out var stoff)) return stoff;
        var array = innen ? "innen" : "haeuser";
        _neubauShader ??= GD.Load<Shader>("res://assets/shader/building_trim.gdshader");
        _neubauKantenShader ??= GD.Load<Shader>("res://assets/shader/building_trim_kante.gdshader");
        // Strohkanten: derselbe Shader (Rumpf building_trim.gdshaderinc) beidseitig und mit Alpha Scissor, dieselben Arrays
        stoff = new ShaderMaterial { Shader = kante ? _neubauKantenShader : _neubauShader, ResourceName = "Trim " + schluessel };
        if (kante) stoff.SetShaderParameter("kante_schwelle", NeubauBrand.KantenSchwelle(Fenster.PixelLookAn));
        if (efeu)
        {
            stoff.SetShaderParameter("efeu_blatt", true);   // Schwelle fest 0,5 im Shader, auch im Pixel-Look
            stoff.SetShaderParameter("efeu_ebene", Steinebenen.EfeuEbene); // die Blattbilder liegen nur im Blatt der Halblinge Stufe 3
        }
        stoff.SetShaderParameter("albedo_tex", NeubauTextur<TextureLayered>(array + "_ebenen_albedo.png"));
        stoff.SetShaderParameter("normal_tex", NeubauTextur<TextureLayered>(array + "_ebenen_normal.png"));
        stoff.SetShaderParameter("orm_tex", NeubauTextur<TextureLayered>(array + "_ebenen_orm.png"));
        stoff.SetShaderParameter("ao_uv2_tex", NeubauTextur<TextureLayered>(array + "_ao_ebenen.png"));
        if (innen)
        {
            // Innenblätter (Stufe 1, Stufen 2/3, Räume): eigenes Layout (Bruchstein 0,70–0,80), keine Steinebenen
            stoff.SetShaderParameter("stein_je_ebene", false);
            stoff.SetShaderParameter("stein_baender", new Vector4(0.70f, 0.80f, -1f, -1f));
        }
        stoff.SetShaderParameter("wetter_an", innen ? 0f : 1f);      // im Haus regnet und schneit es nicht
        stoff.SetShaderParameter("pixel_look", Fenster.PixelLookAn ? 1f : 0f);
        return _neubauStoffe[schluessel] = stoff;
    }

    /// <summary>Pixel-Look an oder aus: die Trim-Materialien lesen eine gröbere Mip-Stufe (aus Stadtansicht.Oberflaechendetails.cs).</summary>
    private void NeubauPixelSetzen(bool an)
    {
        foreach (var stoff in _neubauStoffe.Values.Concat(_neubauKopien))
        {
            stoff.SetShaderParameter("pixel_look", an ? 1f : 0f);
            // Die ausgefransten Strohkanten (Alpha-Cards) zerfallen in groben Bildpunkten zu schwarzen Punkten: im Pixel-Look ganz aus
            if (stoff.Shader == _neubauKantenShader) stoff.SetShaderParameter("kante_schwelle", NeubauBrand.KantenSchwelle(an));
        }
        ZeilenPixelSetzen(an); // Häuserzeilen (Stadtansicht.Zeilen.cs)
    }

    /// <summary>Ist das ein Trim-Material der Neubauten (oder eine Kopie davon, etwa mit Brandschaden)?</summary>
    private bool NeubauIstTrim(ShaderMaterial stoff) => stoff.Shader is { } s && (s == _neubauShader || s == _neubauKantenShader);

    /// <summary>Kennung der Klickfläche auf der Haustür im Innenraum: ein Klick verlässt das Haus (mit Klinke und Blende).</summary>
    public const string NeubauAusgang = "neubau:haustuer";

    /// <summary>Vorsatz der Klickflächen auf den Gegenständen im Raum („neubau:gegenstand:Familienbuch“).</summary>
    public const string NeubauGegenstand = "neubau:gegenstand:";

    /// <summary>
    /// Welcher Gegenstand im Raum angeklickt wurde (null: keiner). Jeder öffnet genau eine Tafel (Hauptszene.RaumAngeklickt):
    /// Familienbuch → Familie, Truhe → Einrichtung kaufen, Bauplan → Haus (Ausbau, Hauswächter), Werkzeug → Handwerk, Geld → Geld und Kredit.
    /// </summary>
    public static string? NeubauGegenstandVon(string kennung) => kennung.StartsWith(NeubauGegenstand) ? kennung[NeubauGegenstand.Length..] : null;

    private static readonly Dictionary<string, string> NeubauGegenstandTitel = new()
    {
        ["Familienbuch"] = "Familienbuch", ["Truhe"] = "Truhe · Einrichtung", ["Bauplan"] = "Bauplan · Haus und Ausbau",
        ["Werkzeug"] = "Werkzeug · Handwerk", ["Geld"] = "Geldkassette · Geld und Kredit",
    };

    /// <summary>
    /// Räume je Stufe (Nutzer, 14.11.2026): Das Haus der Stufe 1 (im Kern <c>WohnhausStufe</c> 0) ist ein einziger Raum, ohne
    /// Hinterzimmer und ohne Kontor. Gilt in der Probe; für alle Häuser entscheidet es der Kern (offen, docs/bereiche/darstellung.md).
    /// </summary>
    public static bool NeubauOhneHinterzimmer(Konto? konto) => NeubauProbeAn && konto is { WohnhausStufe: 0 };

    /// <summary>Ist das die Haustür (oder eine Zimmertür, Stadtansicht.Wohnraeume.cs; oder eine Rathaustür) von innen? Dann zeigt der Mauszeiger das Schloss, und der Klick führt hinaus.</summary>
    public bool IstAusgangstuer(string? kennung) => (kennung == NeubauAusgang && NeubauInnenAktiv) || IstWohnraumTuer(kennung) || IstRathausTuer(kennung);

    private ShaderMaterial? _neubauBleinetz, _neubauButzenglas;

    /// <summary>Das Bleinetz der Butzenscheiben außen vor der Scheibe mit dem Fensterlicht (bleinetz.gdshader).</summary>
    private ShaderMaterial NeubauBleinetz() => _neubauBleinetz ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/shader/bleinetz.gdshader"), ResourceName = "Bleinetz" };

    /// <summary>Anfang des glTF-Materialnamens der Tripo-Möbel (<c>Moebel_Tripo_&lt;teil&gt;</c>, tools/modelle/moebel/moebel_s1.py).</summary>
    public const string MoebelTripoName = "Moebel_Tripo";

    /// <summary>Material eines Tripo-Möbels: Farbtextur aus dem glTF-Material, Verdeckung aus <c>innen_ao_ebenen.png</c> (UV2).</summary>
    private ShaderMaterial MoebelTripoStoff(BaseMaterial3D? quelle, string name)
    {
        _moebelTripoShader ??= GD.Load<Shader>("res://assets/shader/moebel_tripo.gdshader");
        var stoff = new ShaderMaterial { Shader = _moebelTripoShader, ResourceName = name };
        if (quelle?.AlbedoTexture is { } farbe) stoff.SetShaderParameter("albedo_tex", farbe);
        stoff.SetShaderParameter("ao_uv2_tex", NeubauTextur<TextureLayered>("innen_ao_ebenen.png"));
        return stoff;
    }

    /// <summary>
    /// Das benannte Standardmaterial im Netz, nur noch für alles, was nach dem Materialnamen sucht (Brandschaden: Dach, Holz, Wand).
    /// Ohne Texturen (Steinebenen): Gezeichnet wird immer das Trim-Material als Override; der Brand am Dach nimmt eine Kopie davon
    /// (<see cref="NeubauRussStoff"/>). Bis dahin trug es die Trim-Sheets als einzelne Texturen und hielt sie so im Grafikspeicher.
    /// </summary>
    private StandardMaterial3D NeubauGrundstoff(string name)
    {
        if (_neubauGrund.TryGetValue(name, out var stoff)) return stoff;
        stoff = new StandardMaterial3D { ResourceName = name, Roughness = 1 };
        return _neubauGrund[name] = stoff;
    }

    /// <summary>
    /// Kleidet ein eingesetztes Neubau-Modell ein (aus <see cref="ModellEinsetzen"/>, vor dem Brandschaden): Grundmaterialien ins
    /// Netz (einmal je Netz), den Trim-Shader als Override, Putz- und Akzentfarbe fest aus dem Standort. Andere Modelle: nichts.
    /// </summary>
    private void NeubauEinkleiden(string datei, Node3D modell)
    {
        var koelnRathaus = IstKoelnRathaus(datei);
        if (!datei.StartsWith(NeubauOrdner) && !koelnRathaus) return;
        var innen = datei.EndsWith("_innen");
        var blatt = NeubauBlatt(datei);
        var trim = NeubauStoff(datei);
        var ort = modell.GlobalPosition;
        var saat = NeubauPlatzSaat(ort);
        // Elben und Halblinge: der Putz (blass gelbgrün bzw. ockergelb) steht schon im Blatt (Kunstwerk) – wie bei den Zwergen nur helle,
        // fast neutrale Töne
        // Menschen Stufe 3 (Patrizierhaus, Nutzer 22.11.2026): im Putzband liegt heller Haustein (Werkstein, Mauer des Obergeschosses) – kein
        // Putzton darüber, der Stein wäre sonst ocker bzw. rosa
        var putz = (datei.Contains("wohnhaus_zwerg_") || datei.Contains("wohnhaus_elb_") || datei.Contains("wohnhaus_halbling_") || datei.Contains("wohnhaus_mensch_s3_") || datei.Contains("wohnhaus_mensch_s4_") || datei.Contains("wohnhaus_mensch_s5_") ? NeubauStein : NeubauPutz)[saat % (uint)NeubauPutz.Length];
        var akzent = NeubauAkzent[(saat / 7) % (uint)NeubauAkzent.Length]; // liegt auf dem hellen Teilband „gestrichenes Holz“
        var ebenen = innen ? Steinebenen.InnenAusBlatt(NeubauBlatt(datei), NeubauGruppe(datei)) : Steinebenen.AusDatei(datei) ?? (0, 0);
        foreach (var teil in modell.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
        {
            if (teil.Mesh is not { } netz) continue;
            if (teil.Name == "Fahne" || teil.GetParent()?.Name == "Fahne") continue; // Mast und wehendes Tuch: Stadtansicht.Fahnen.cs
            var neu = _neubauNetze.Add(netz);
            for (var i = 0; i < netz.GetSurfaceCount(); i++)
            {
                var name = netz.SurfaceGetMaterial(i)?.ResourceName ?? "";
                switch (name)
                {
                    case "Fenster":
                        break; // Fensterlicht: ModellEinsetzen hat das Material der Gruppe schon gesetzt
                    case "Hausfarbe" or "Holz" or "Eisen":
                        break; // Wappen und Fahne: die Farbe des Besitzers setzt ModellEinsetzen wie bei den bisherigen Häusern
                    case "Behang" or "Behangsaum":
                        break; // Wandbehang der Stube: eigener Stoff, Farbe aus der Hausfarbe (NeubauInnenBeleben, Behangfarbe.cs)
                    case var tripo when tripo.StartsWith(MoebelTripoName, StringComparison.Ordinal):
                        // Tripo-Möbel der Stube: eigene Farbtextur behalten statt Trim-Sheet, Verdeckung auf UV2 aus dem AO-Array (moebel_tripo.gdshader).
                        // Das Material liegt im Netz selbst (bei neu angelegtem Netz); ein zweites Haus liest es dort wieder
                        if (neu) netz.SurfaceSetMaterial(i, MoebelTripoStoff(netz.SurfaceGetMaterial(i) as BaseMaterial3D, tripo));
                        break;
                    case "Bleinetz":
                        if (neu) netz.SurfaceSetMaterial(i, NeubauBleinetz());
                        break;
                    case "Innenglas":
                        if (neu) netz.SurfaceSetMaterial(i, NeubauGlas());
                        break;
                    case "Efeublatt":
                        // Efeu der Halblinge (Stufe 3) und der Elben: Blattkarten mit Alpha-Schnitt, auch im Pixel-Look sichtbar (efeu_blatt im Kantenshader)
                        if (neu) netz.SurfaceSetMaterial(i, NeubauGrundstoff(name));
                        teil.SetSurfaceOverrideMaterial(i, NeubauStoff(datei, kante: true, efeu: true));
                        break;
                    case "Strohkante" or "Schieferkante":
                        // Alpha-Cards an Traufe, First und Giebel (Style-Guide 5.1): Trim-Shader als Kantenvariante (beidseitig, Alpha Scissor)
                        if (neu) netz.SurfaceSetMaterial(i, NeubauGrundstoff(name));
                        teil.SetSurfaceOverrideMaterial(i, NeubauStoff(datei, kante: true));
                        break;
                    default:
                        if (neu) netz.SurfaceSetMaterial(i, NeubauGrundstoff(name));
                        teil.SetSurfaceOverrideMaterial(i, trim);
                        break;
                }
            }
            teil.SetInstanceShaderParameter("ebene", ebenen.Ebene);       // Stein des Volkes (Steinebenen) bzw. Innenblatt
            teil.SetInstanceShaderParameter("ao_ebene", ebenen.AoEbene);
            if (innen || koelnRathaus) continue; // Köln: die Farben stehen im Blatt, kein Putz- und Akzentton darüber (Bänder liegen anders als bei den Häusern)
            if (datei.Contains("wohnhaus_elb_"))
            {
                // Efeu je Elbenhaus anders: Bereiche und Grünton fest aus dem Platz (EfeuZufall)
                var (versatz, dichte, farbton) = EfeuZufall.Ableiten(saat);
                teil.SetInstanceShaderParameter("efeu_zufall", new Vector3(versatz, dichte, farbton));
            }
            teil.SetInstanceShaderParameter("plaster_tint", putz);
            teil.SetInstanceShaderParameter("accent_tint", akzent);
        }
    }

    /// <summary>
    /// Das Glas der Innenansicht: Butzenscheiben in Blei (butzenglas.gdshader) – grünliches Waldglas mit Schleuderringen, durch das
    /// man die Gasse verzogen und getönt sieht (die Scheiben außen sind solange ausgeblendet).
    /// </summary>
    private ShaderMaterial NeubauGlas() => _neubauButzenglas ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/shader/butzenglas.gdshader"), ResourceName = "Innenglas" };

    private const string NeubauDateiMeta = "neubau_datei";

    /// <summary>Liegt der Punkt unter der Grundfläche eines Stadtpalais oder Stadthofs (aus <see cref="NeubauFlaeche"/>, mit der Drehung des Hauses)?</summary>
    private int _neubauBueschelUebersprungen;

    private bool NeubauFlaecheBelegt(float x, float z)
    {
        foreach (var haus in _neubauHaeuser.Values)
        {
            if (!IsInstanceValid(haus) || !haus.IsInsideTree() || !haus.HasMeta(NeubauDateiMeta)) continue;
            if (NeubauFlaeche.Groesse(haus.GetMeta(NeubauDateiMeta).AsString()) is { } g
                && NeubauFlaeche.Enthaelt(g, haus.GlobalPosition.X, haus.GlobalPosition.Z, haus.GlobalRotation.Y, x, z)) { _neubauBueschelUebersprungen++; return true; }
        }
        return false;
    }

    /// <summary>
    /// Stadtpalais und Stadthof stehen auf dem Platz, nachdem Natur und Büschel gestreut sind: Was unter ihrer Grundfläche steht (Gras, Wildblumen, Farn, Maulwurfshügel, Ginster ...),
    /// ragte am Standort der Raumkamera durch den Stubenboden (PC-Messung 04.12.2026, <c>--innenlog=1</c>). Die Instanzen dort werden auf Größe 0 gesetzt (die Anzahl bleibt, die Natur-Dichte rechnet mit ihr).
    /// </summary>
    private void NeubauFlaecheRaeumen(Node3D haus)
    {
        if (!IsInstanceValid(haus) || !haus.IsInsideTree() || !haus.HasMeta(NeubauDateiMeta) || NeubauFlaeche.Groesse(haus.GetMeta(NeubauDateiMeta).AsString()) is not { } g)
        {
            if (IsInstanceValid(haus) && haus.HasMeta(NeubauDateiMeta) && NeubauFlaeche.Groesse(haus.GetMeta(NeubauDateiMeta).AsString()) is not null)
                GD.Print($"[neubau] Bodenpflanzen unter {haus.GetMeta(NeubauDateiMeta).AsString()}: Haus noch nicht im Baum, später"); // sonst stumm
            return;
        }
        var zu = haus.GlobalTransform.AffineInverse();
        var wurzeln = new List<Node>();
        if (GetNodeOrNull("Natur") is { } natur) wurzeln.Add(natur);
        if (_bueschelWurzel is not null && IsInstanceValid(_bueschelWurzel)) wurzeln.Add(_bueschelWurzel);
        var weg = 0;
        foreach (var wurzel in wurzeln)
            foreach (var teil in wurzel.FindChildren("*", nameof(MultiMeshInstance3D), true, false).OfType<MultiMeshInstance3D>())
            {
                if (teil.Multimesh is not { } mm) continue;
                for (var i = 0; i < mm.InstanceCount; i++)
                {
                    var lage = mm.GetInstanceTransform(i);
                    var p = zu * (teil.GlobalTransform * lage.Origin);
                    if (Math.Abs(p.X) > g.Breite / 2 + 0.3 || Math.Abs(p.Z) > g.Tiefe / 2 + 0.3) continue;
                    mm.SetInstanceTransform(i, new Transform3D(Basis.FromScale(Vector3.One * 0.0001f), lage.Origin));
                    weg++;
                }
            }
        GD.Print($"[neubau] {weg} Bodenpflanzen unter {haus.GetMeta(NeubauDateiMeta).AsString()} entfernt (Natur und Büschel, {wurzeln.Count} Wurzeln; {_neubauBueschelUebersprungen} Büschel schon beim Bauen übersprungen)");
    }

    /// <summary>Merkt das Haus zu seiner Kennung (aus <see cref="SpielhausModell"/>), damit die Innenansicht es findet.</summary>
    private void NeubauMerken(string? kennung, string datei, ModellInstanz? instanz)
    {
        if (kennung is null || instanz is null) return;
        if (datei.StartsWith(NeubauOrdner))
        {
            _neubauHaeuser[kennung] = instanz.Wurzel;
            instanz.Wurzel.SetMeta(NeubauDateiMeta, datei); // welche Grundform hier steht: ihr Innenraum ist „<datei>_innen“
            if (NeubauFlaeche.Groesse(datei) is not null) Callable.From(() => NeubauFlaecheRaeumen(instanz.Wurzel)).CallDeferred(); // erst wenn das Modell im Baum steht
        }
        else _neubauHaeuser.Remove(kennung);
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Innenansicht am Ort
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Nach jedem Wechsel in der Raumansicht (<see cref="RaumZeigen"/>, <see cref="RaumansichtUmschalten"/>): Steht der Spieler in der
    /// Wohnstube seines Neubau-Hauses, zeigt die Kamera den Innenraum im Haus selbst (true); sonst wird er abgeschaltet (false).
    /// </summary>
    private bool NeubauInnenAbgleichen()
    {
        if (RathausNeuRaumKnoten() is { } rathausRaum) // neues Rathaus: Raum im Haus selbst (Stadtansicht.Rathausneubau.cs)
        {
            RathausNeuZeigen(rathausRaum);
            return true;
        }
        if (DomNeuRaumKnoten() is { } domRaum) // neuer Dom: das Schiff im Haus selbst (Stadtansicht.Domneubau.cs)
        {
            DomNeuZeigen(domRaum);
            return true;
        }
        Node3D? haus = null;
        var wohnraum = IstWohnraum(_raum?.Kennung); // Hinterzimmer oder Bibliothek (Stadtansicht.Wohnraeume.cs)
        var soll = _innen is not null && _innen == _wohnhausAnsicht && _raum is not null && (_raum == _innen.Raeume[0] || wohnraum)
                   && _neubauHaeuser.TryGetValue(_innen.Kennung, out haus) && IsInstanceValid(haus);
        if (soll && wohnraum) WohnraumAn(haus!, _raum!.Kennung);
        else if (soll) NeubauInnenAn(haus!);
        else NeubauInnenAus();
        return soll;
    }

    private void NeubauInnenAn(Node3D haus)
    {
        var wurzel = haus.GetNodeOrNull<Node3D>("InteriorRoot");
        if (wurzel is null)
        {
            var innenDatei = (haus.HasMeta(NeubauDateiMeta) ? haus.GetMeta(NeubauDateiMeta).AsString() : NeubauWohnhaus) + "_innen"; // der Raum der Grundform dieses Hauses
            if (Modell(innenDatei) is not { } szene) return;
            wurzel = szene.Instantiate<Node3D>();
            wurzel.Name = "InteriorRoot";
            haus.AddChild(wurzel);
            GD.Print($"[neubau] Wohnstube aus {innenDatei}");
            NeubauEinkleiden(innenDatei, wurzel);
            NeubauInnenBeleben(wurzel);
            // Herdfeuer und ein schwaches Grundlicht unter dem Dach (ohne Schatten): sonst ist der Raum hinter den kleinen Fenstern schwarz
            if (wurzel.FindChild("Licht_Herd", true, false) is Node3D herd)
                herd.AddChild(new OmniLight3D { LightColor = new Color(1.0f, 0.62f, 0.30f), LightEnergy = wurzel.FindChild("Kamin_Tripo", true, false) is null ? 3.4f : 1.7f, OmniRange = 6.5f, ShadowEnabled = true, OmniAttenuation = 1.1f });
            if (wurzel.FindChild("Licht_Raum", true, false) is Node3D raum)
                raum.AddChild(new OmniLight3D { LightColor = new Color(0.95f, 0.88f, 0.76f), LightEnergy = 1.3f, OmniRange = 8f, ShadowEnabled = false });
            // Deckenlicht (Anker „Licht_Decke“ und „Licht_Decke_Ziel“, Wohnstuben der Menschen und Zwerge Stufe 2/3, Nutzer 21.11.2026): ein
            // Strahler ohne Schatten von der Wand auf der Seite des Blickpunkts schräg hinauf zur Deckenmitte – Unterzug und Deckenbalken aus
            // dunklem Holz blieben mit dem Grundlicht allein fast schwarz. Ohne Zielanker leuchtet er senkrecht nach oben.
            if (wurzel.FindChild("Licht_Decke", true, false) is Node3D decke)
            {
                var strahler = new SpotLight3D { LightColor = new Color(0.95f, 0.88f, 0.76f), LightEnergy = NeubauDeckenlicht, SpotRange = 7f, SpotAngle = 75f, ShadowEnabled = false };
                decke.AddChild(strahler);
                if (wurzel.FindChild("Licht_Decke_Ziel", true, false) is Node3D ziel && ziel.GlobalPosition.DistanceTo(decke.GlobalPosition) > 0.1f)
                    strahler.LookAtFromPosition(decke.GlobalPosition, ziel.GlobalPosition, Vector3.Up);
                else
                    strahler.RotationDegrees = new Vector3(90, 0, 0);
            }
        }
        if (_neubauInnen is not null && _neubauInnen != wurzel) NeubauInnenAus();
        _neubauInnen = wurzel;
        wurzel.Visible = true;
        wurzel.ProcessMode = ProcessModeEnum.Inherit;
        if (haus.FindChild("Scheiben", true, false) is Node3D scheiben) scheiben.Visible = false;
        if (_wohnhausAnsicht?.Innen is { } unten) unten.Visible = false; // die alte Wohnstube 200 m unter der Stadt wird nicht gebraucht
        NeubauKameraSetzen(wurzel.FindChild("Blick_Auge", true, false) as Node3D, wurzel.FindChild("Blick_Ziel", true, false) as Node3D);
        NeubauEindringlingeAus(haus, wurzel);
    }

    /// <summary>Raumkamera im Haus: Licht und Himmel der Stadt, Öffnungswinkel 66°, Standpunkt und Blick aus den Ankern, Umschauen zurückgesetzt.</summary>
    // Klicktest 05.12.2026 (Probestadt, alle Wohnhäuser als Stadthof der Halblinge): Das Nachbarhaus stand mit Wänden, Tür und Glas mitten in der
    // Stube, die Kamera sah durch die Wand auf fremdes Glas und einen fremden Türbogen (Wappenbanner verdeckt, „Kamera im Fensterglas“). Wie im
    // Rathaus (Stadtansicht.Rathausneubau.cs): Was nicht zum Haus gehört und in den Innenraum ragt, ist aus, solange man im Raum ist.
    private List<GeometryInstance3D>? _neubauEindringlinge;

    /// <summary>Netze außerhalb des Hauses, deren Hüllkiste die Hüllkiste des gezeigten Raums (5 cm nach innen) mindestens 0,3 m hoch schneidet, im Raum aus.</summary>
    private void NeubauEindringlingeAus(Node3D haus, Node3D wurzel)
    {
        NeubauEindringlingeAn();
        if (wurzel.FindChild("Raum", true, false) is not MeshInstance3D huelle) return;
        var kiste = (huelle.GlobalTransform * huelle.GetAabb()).Grow(-0.05f);
        var gefunden = new List<GeometryInstance3D>();
        foreach (var netz in FindChildren("*", nameof(GeometryInstance3D), true, false).OfType<GeometryInstance3D>())
        {
            if (haus.IsAncestorOf(netz) || netz is Label3D or Sprite3D or GpuParticles3D or CpuParticles3D || !netz.IsVisibleInTree()) continue;
            var fremd = netz.GlobalTransform * netz.GetAabb();
            if (fremd.Size.X > 60 || fremd.Size.Z > 60) continue;   // Gelände, Äcker, Fernbild: liegen unter dem Boden und tragen den Blick aus dem Fenster
            if (kiste.Intersects(fremd) && kiste.Intersection(fremd).Size.Y >= 0.3f) gefunden.Add(netz);
        }
        foreach (var netz in gefunden) netz.Visible = false;
        _neubauEindringlinge = gefunden;
        if (gefunden.Count > 0) GD.Print($"[neubau] {gefunden.Count} Netze außerhalb des Hauses ragen in den Innenraum und sind darin aus: {string.Join(", ", gefunden.Take(6).Select(n => n.GetPath().ToString().Split('/').TakeLast(3).Aggregate((x, y) => x + "/" + y)))}");
    }

    /// <summary>Die im Innenraum ausgeblendeten Netze wieder an.</summary>
    private void NeubauEindringlingeAn()
    {
        if (_neubauEindringlinge is not { } liste) return;
        foreach (var netz in liste) if (IsInstanceValid(netz)) netz.Visible = true;
        _neubauEindringlinge = null;
    }

    private void NeubauKameraSetzen(Node3D? auge, Node3D? ziel)
    {
        _sonne.Visible = true;                // draußen ist Tag oder Nacht wie in der Stadt
        _raumKamera.Environment = null;       // Himmel, Nebel und Licht der Stadt statt des dunklen Raumhintergrunds
        _raumKamera.Fov = 66;
        if (auge is not null && ziel is not null)
            _raumKamera.LookAtFromPosition(auge.GlobalPosition, ziel.GlobalPosition, Vector3.Up);
        _neubauBlickGrund = _raumKamera.GlobalTransform;
        (_neubauGier, _neubauNick, _neubauGierZiel, _neubauNickZiel) = (0, 0, 0, 0);
        if (NeubauInnenLog) GetTree().CreateTimer(1.0).Timeout += NeubauInnenLogSchreiben;
    }

    /// <summary>Startoption <c>--innenlog=1</c> (Prüfhilfe): eine Sekunde nach dem Betreten eines Neubau-Innenraums schreibt das Spiel alle sichtbaren Vielfach-Netze
    /// (Gras, Büschel, Deko, Bäume), Partikel und Knoten mit „Gras“ im Namen im Umkreis von 15 m der Raumkamera ins Log (<c>[innenlog]</c>: Pfad, Anzahl, Abstand).</summary>
    private static readonly bool NeubauInnenLog = NeubauOption("--innenlog") is "1";

    private void NeubauInnenLogSchreiben()
    {
        if (!IsInstanceValid(_raumKamera) || _neubauInnen is null) return;
        var cam = _raumKamera.GlobalPosition;
        GD.Print($"[innenlog] Raumkamera {cam}, Innenraum {_neubauInnen.GetPath()}, Stadtkamera {_kamera.GlobalPosition}");
        if (NeubauOption("--innenfarbe") is "alle")   // Prüfhilfe: jedes Teil des Innenraums in eigener Farbe, ungeschattet (zeigt, welches Teil wo steht und was etwas verdeckt)
            foreach (var teil in _neubauInnen.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
            {
                var h = (uint)teil.Name.ToString().GetHashCode() * 2654435761u;
                teil.MaterialOverride = new StandardMaterial3D { AlbedoColor = Color.FromHsv((h >> 8 & 255) / 255f, 0.9f, 0.5f + (h & 127) / 255f), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
                GD.Print($"[innenlog] Farbe {teil.Name}: {(teil.MaterialOverride as StandardMaterial3D)?.AlbedoColor}");
            }
        if (NeubauOption("--innenfarbe") is "alle")   // Prüfhilfe: was außerhalb des Innenraums (Haus, Nachbarn) in 3 m Umkreis der Raumkamera steht
            foreach (var teil in FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
            {
                if (!teil.IsVisibleInTree() || _neubauInnen.IsAncestorOf(teil)) continue;
                var kasten = teil.GlobalTransform * teil.GetAabb();
                var nah = kasten.HasPoint(cam) ? 0f : (kasten.GetCenter() - cam).Length() - kasten.Size.Length() / 2;
                if (nah < 3f) GD.Print($"[innenlog] Aussen {teil.GetPath()}: Abstand {nah:F1} m, Mitte {kasten.GetCenter()}, Größe {kasten.Size}");
            }
        foreach (var name in new[] { "Schmuck_Wappenwand", "Zimmertuer_Gang", "Schmuck_Wandbehang", "Schmuck_Set", "Glas", "Fensterseiten", "Raum" })   // Lage und Sichtbarkeit wichtiger Teile des Innenraums (Prüfhilfe)
            if (_neubauInnen.FindChild(name, true, false) is MeshInstance3D m)
            {
                var kasten = m.GlobalTransform * m.GetAabb();
                if (NeubauOption("--innenfarbe") is { } faerben && faerben == name) m.MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(1, 0, 1), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };   // TEMP
                var stoffe = string.Join("; ", Enumerable.Range(0, m.Mesh?.GetSurfaceCount() ?? 0).Select(i => (m.GetActiveMaterial(i) is { } st ? st.GetType().Name + " " + st.ResourceName + (st is ShaderMaterial sm ? " " + sm.Shader?.ResourcePath : "") : "-")));
                GD.Print($"[innenlog] Teil {name}: sichtbar {m.IsVisibleInTree()}, Mitte {kasten.GetCenter()}, Größe {kasten.Size}, Ebenen {m.Layers}, Stoffe {stoffe}, Override {m.MaterialOverride is not null}");
            }
        GD.Print($"[innenlog] Blick_Auge {(_neubauInnen.FindChild("Blick_Auge", true, false) is Node3D a1 ? a1.GlobalPosition : default)}, Blick_Ziel {(_neubauInnen.FindChild("Blick_Ziel", true, false) is Node3D z1 ? z1.GlobalPosition : default)}, Fov {_raumKamera.Fov}, Blickrichtung {-_raumKamera.GlobalTransform.Basis.Z}");
        var zahl = 0;
        foreach (var n in FindChildren("*", "GeometryInstance3D", true, false).OfType<GeometryInstance3D>())
        {
            if (!n.IsVisibleInTree()) continue;
            var viel = n as MultiMeshInstance3D;
            var gras = n.Name.ToString().Contains("Gras", StringComparison.OrdinalIgnoreCase) || n.GetPath().ToString().Contains("Gras", StringComparison.OrdinalIgnoreCase);
            if (viel is null && !gras && n is not GpuParticles3D && n is not CpuParticles3D) continue;
            var box = n.GlobalTransform * n.GetAabb();
            var abstand = box.HasPoint(cam) ? 0f : (box.GetCenter() - cam).Length() - box.Size.Length() / 2;
            if (abstand > 15f) continue;
            var anzahl = viel is null ? -1 : viel.Multimesh.VisibleInstanceCount < 0 ? viel.Multimesh.InstanceCount : viel.Multimesh.VisibleInstanceCount;
            if (viel is not null && anzahl == 0) continue;
            GD.Print($"[innenlog] {n.GetPath()} ({n.GetType().Name}) Anzahl {anzahl}, Abstand {abstand:F1} m, Mitte {box.GetCenter()}, Größe {box.Size}");
            zahl++;
        }
        GD.Print($"[innenlog] {zahl} sichtbare Knoten im Umkreis von 15 m");
    }

    /// <summary>
    /// Was im Raum lebt, über dieselben Wege wie in der alten Wohnstube (Stadtansicht.Raeume.cs): die gekaufte Einrichtung
    /// (Knoten „Einrichtung_&lt;Kennung&gt;“, sichtbar, wenn das Haus das Stück hat), die Hausfarbe, die Familie an den Plätzen
    /// „Platz_…“, das Herdfeuer und die Klickfläche für die Familientafel. Einmal je Innenraum.
    /// </summary>
    private void NeubauInnenBeleben(Node3D wurzel)
    {
        if (_wohnhausAnsicht is not { } a) return;
        var stuecke = new Dictionary<string, MeshInstance3D>();
        var hausfarben = new List<StandardMaterial3D>();
        // Wandbehang der Steinhaus-Stube: gedämpfter Ton der Hausfarbe, Saum dunkler (Behangfarbe.cs, Nutzer 17.11.2026)
        var behaenge = new List<(StandardMaterial3D Stoff, bool Saum)>();
        foreach (var teil in wurzel.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
        {
            var name = teil.Name.ToString();
            if (name.StartsWith("Einrichtung_"))
            {
                stuecke[name["Einrichtung_".Length..]] = teil;
                teil.Visible = false;
            }
            for (var i = 0; i < (teil.Mesh?.GetSurfaceCount() ?? 0); i++)
                if (teil.Mesh!.SurfaceGetMaterial(i) is StandardMaterial3D { ResourceName: "Hausfarbe" or "Behang" or "Behangsaum" } stoff)
                {
                    var kopie = (StandardMaterial3D)stoff.Duplicate();
                    kopie.VertexColorUseAsAlbedo = false;
                    teil.SetSurfaceOverrideMaterial(i, kopie);
                    if (stoff.ResourceName == "Hausfarbe") hausfarben.Add(kopie);
                    else
                    {
                        BehangStoffGeben(kopie);
                        behaenge.Add((kopie, stoff.ResourceName == "Behangsaum"));
                    }
                }
        }
        Vector3? Ort(string name) => wurzel.FindChild(name, true, false) is Node3D n ? wurzel.ToLocal(n.GlobalPosition) : null;
        if (Ort("Feuer_Herd") is { } feuer)
        {
            // Der Herd steht je Grundform an einer anderen Wand: „Licht_Herd“ liegt vom Feuer aus zum Raum hin
            var zumRaum = Ort("Licht_Herd") is { } licht ? new Vector3(licht.X - feuer.X, 0, licht.Z - feuer.Z) : Vector3.Left;
            zumRaum = zumRaum.LengthSquared() > 1e-6f ? zumRaum.Normalized() : Vector3.Left;
            var quer = new Vector3(-zumRaum.Z, 0, zumRaum.X);
            foreach (var d in new[] { -0.2f, 0.2f }) // zwei Flammen links und rechts unter dem Kessel, zum Raum hin
            {
                var tripoKamin = wurzel.FindChild("Kamin_Tripo", true, false) is not null; // Tripo-Feuerstelle: größere Flammen, keine Funken (sie schwebten vor der Steinwand)
                FlammeAnlegen(a, feuer + zumRaum * 0.18f + quer * d - a.Mitte, FeuerVorgabe.Esse, tripoKamin ? 1.8f : 1.25f, () => NeubauInnenAktiv, wurzel, herd: !tripoKamin, art: tripoKamin ? HerdfeuerOhneFunken() : null);
            }
        }
        // Gegenstände statt Reiterfenster: jeder Knoten „Gegenstand_<Name>“ bekommt eine Klickfläche um sein Netz, ein Namensschild
        // und leuchtet auf, solange die Maus darüber steht; der Klick öffnet seine Tafel (NeubauGegenstandVon, Hauptszene.RaumAngeklickt)
        var gegenstaende = new List<(string Kennung, MeshInstance3D Teil, Label3D Schild)>();
        foreach (var teil in wurzel.FindChildren("Gegenstand_*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
        {
            var name = teil.Name.ToString()["Gegenstand_".Length..];
            var kasten = teil.GetAabb();
            var mitte = wurzel.ToLocal(teil.ToGlobal(kasten.GetCenter()));
            var groesse = new Vector3(Mathf.Max(kasten.Size.X + 0.06f, 0.14f), Mathf.Max(kasten.Size.Y + 0.06f, 0.14f), Mathf.Max(kasten.Size.Z + 0.06f, 0.14f));
            var flaeche = Klickflaeche(NeubauGegenstand + name, mitte, groesse, wurzel);
            flaeche.Disabled = false; // der Raum wird beim Betreten angelegt: gleich scharf; beim Verlassen schaltet RaumansichtUmschalten alle Raumklicks ab
            a.Raumklicks.Add(flaeche);
            var schild = new Label3D
            {
                Text = NeubauGegenstandTitel.GetValueOrDefault(name, name), Position = mitte + new Vector3(0, groesse.Y / 2 + 0.14f, 0),
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = true, PixelSize = 0.0017f, FontSize = 64, OutlineSize = 14,
                Modulate = new Color(1f, 0.93f, 0.72f), OutlineModulate = new Color(0.12f, 0.08f, 0.05f), Visible = false,
            };
            wurzel.AddChild(schild);
            gegenstaende.Add((NeubauGegenstand + name, teil, schild));
        }
        _neubauGlanz ??= new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            BlendMode = BaseMaterial3D.BlendModeEnum.Add, AlbedoColor = new Color(1f, 0.82f, 0.42f, 0.30f),
        };
        // Stufe 1 ist ein einziger Raum: das Kontor (bisher der zweite Raum des Wohnhauses) ist hier nicht zugänglich
        if (a.Raeume.Count > 1 && !_neubauKontorGeregelt)
        {
            _neubauKontorGeregelt = true;
            var vorher = a.Raeume[1].Zugaenglich;
            a.Raeume[1] = a.Raeume[1] with { Zugaenglich = () => !NeubauOhneHinterzimmer(_spielerKonto) && (vorher?.Invoke() ?? true) };
        }
        // Die Haustür von innen: Klick führt hinaus, mit Klinke und Schloss wie beim Betreten (Mauszeiger.cs, Hauptszene.cs)
        if (Ort("Tuer_Innen") is { } tuer)
        {
            var hinaus = Klickflaeche(NeubauAusgang, tuer + new Vector3(0, 0, -0.08f), new Vector3(1.0f, 2.0f, 0.3f), wurzel);
            hinaus.Disabled = false;
            a.Raumklicks.Add(hinaus);
        }
        WohnraumTuerenAnlegen(a, wurzel); // Zimmertüren zu Hinterzimmer und Bibliothek, nur wenn gebaut (Stadtansicht.Wohnraeume.cs)

        // Plätze der Familie aus dem Modell: Lage und Blickrichtung des Ankers, Haltung aus seinen extras („sitzt“, „ruehrt“,
        // „spielt“). Der Figuren-Baukasten braucht nur diese Liste (Reihenfolge: Oberhaupt, Ehepartner, Kinder).
        var plaetze = new[] { "Platz_Oberhaupt", "Platz_Partner", "Platz_Kind_1", "Platz_Kind_2", "Platz_Kind_3", "Platz_Kind_4" }.Select(name =>
        {
            if (wurzel.FindChild(name, true, false) is not Node3D anker) return new Arbeitsplatz(Vector3.Zero, Nord, Bewegung.Beten, Werkzeug.Keins);
            var lage = wurzel.GlobalTransform.AffineInverse() * anker.GlobalTransform;
            return ExtraText(anker, "haltung") switch
            {
                "ruehrt" => new Arbeitsplatz(lage.Origin, lage.Basis.GetEuler().Y, Bewegung.Ruehren, Werkzeug.Kelle),
                "spielt" => new Arbeitsplatz(lage.Origin, lage.Basis.GetEuler().Y, Bewegung.Spielen, Werkzeug.Keins),
                _ => new Arbeitsplatz(lage.Origin, lage.Basis.GetEuler().Y, Bewegung.Beten, Werkzeug.Keins, true),
            };
        }).ToArray();
        var figuren = new List<(Arbeiterfigur Figur, bool NurAbends)>();
        var familienStand = "";
        var behangFeder = BehangFederBauen(wurzel); // Stadtansicht.Behang.cs
        a.Raumzustaende.Add((zeit, arbeitszeit) =>
        {
            if (!IsInstanceValid(wurzel) || _neubauInnen != wurzel) return;
            BehangFederLaufen(behangFeder, arbeitszeit);
            foreach (var (kennung, teil, schild) in gegenstaende)
            {
                var an = _unterDerMaus == kennung;
                if (schild.Visible == an) continue;
                schild.Visible = an;
                teil.MaterialOverlay = an ? _neubauGlanz : null;
            }
            var w = _simulation?.Wirtschaft;
            var konto = _spielerKonto;
            var farbe = konto is not null ? Besitzerfarbe(konto) : OhneHausfarbe;
            foreach (var (kennung, knoten) in stuecke)
                knoten.Visible = konto is not null && w?.Wohnen.Daten?.Stueck(kennung) is { } stueck && w.Wohnen.HatEinrichtung(konto, stueck);
            foreach (var stoff in hausfarben) stoff.AlbedoColor = farbe;
            if (behaenge.Count > 0)
            {
                var (br, bg, bb) = Behangfarbe.Behang(farbe.R, farbe.G, farbe.B);
                var (sr, sg, sb) = Behangfarbe.Saum(farbe.R, farbe.G, farbe.B);
                foreach (var (stoff, saum) in behaenge) stoff.AlbedoColor = saum ? new Color(sr, sg, sb) : new Color(br, bg, bb);
            }
            var familie = konto is not null ? w?.Familien.Von(konto) : null;
            var stand = familie is null ? "" : farbe + string.Join(",", familie.Lebende.Select(p => $"{p.Nummer}:{(w!.Familien.IstVolljaehrig(p) ? 1 : 0)}"));
            if (stand != familienStand)
            {
                foreach (var (f, _) in figuren) { a.Besucher.Remove(f); KnotenEntfernen(f.Koerper); }
                figuren.Clear();
                if (familie is not null) FamilieSetzen(a, Vector3.Zero, familie, w!.Familien, figuren, farbe, wurzel, plaetze);
                familienStand = stand;
            }
            foreach (var (f, nurAbends) in figuren) f.Koerper.Visible = !nurAbends || !arbeitszeit;
        });
    }

    private StandardMaterial3D? _neubauGlanz;
    private bool _neubauKontorGeregelt;

    // Umschauen wie in den Modellräumen, aber stufenlos: Steht die Maus am Bildrand, dreht sich die Raumkamera dorthin –
    // sanft, begrenzt (zur Seite je 55°, nach oben 35°, nach unten 25°), um den festen Standpunkt.
    private const float NeubauBlickTempo = 0.9f, NeubauGierMax = 0.96f, NeubauNickOben = 0.61f, NeubauNickUnten = -0.44f;
    private Transform3D _neubauBlickGrund;
    private float _neubauGier, _neubauNick, _neubauGierZiel, _neubauNickZiel;

    /// <summary>Je Bild in der Raumansicht (aus <see cref="RaumBildAktualisieren"/>): true, wenn der Raum im neuen Haus gezeigt wird.</summary>
    private bool NeubauUmschauen(double delta)
    {
        if (!NeubauInnenAktiv) return false;
        if (RatssitzungImBild && _neubauInnen == _rathausNeuInnen) return true; // Sitzung in der neuen Ratshalle: die Kamera führt die Sitzung (SaalKamera)
        var fenster = GetViewport();
        var maus = fenster.GetMousePosition();
        var bild = fenster.GetVisibleRect().Size;
        var frei = !UnterTafel && fenster.GuiGetHoveredControl() is null && maus.X >= 0 && maus.Y >= 0 && maus.X <= bild.X && maus.Y <= bild.Y;
        if (frei)
        {
            var seite = maus.X < RandZone ? 1f : maus.X > bild.X - RandZone ? -1f : 0f;
            var hoehe = maus.Y < RandZone ? 1f : maus.Y > bild.Y - RandZone ? -1f : 0f;
            _neubauGierZiel = Mathf.Clamp(_neubauGierZiel + seite * NeubauBlickTempo * (float)delta, -NeubauGierMax, NeubauGierMax);
            _neubauNickZiel = Mathf.Clamp(_neubauNickZiel + hoehe * NeubauBlickTempo * 0.7f * (float)delta, NeubauNickUnten, NeubauNickOben);
        }
        var t = 1f - Mathf.Exp(-6f * (float)delta);
        _neubauGier = Mathf.Lerp(_neubauGier, _neubauGierZiel, t);
        _neubauNick = Mathf.Lerp(_neubauNick, _neubauNickZiel, t);
        var basis = new Basis(Vector3.Up, _neubauGier) * _neubauBlickGrund.Basis * new Basis(Vector3.Right, _neubauNick);
        _raumKamera.GlobalTransform = new Transform3D(basis, _neubauBlickGrund.Origin);
        return true;
    }

    /// <summary>Innenraum aus: unsichtbar und ohne Verarbeitung; Scheiben, Raumkamera und Sonne wie vorher.</summary>
    private void NeubauInnenAus()
    {
        if (_neubauInnen is not { } wurzel) return;
        _neubauInnen = null;
        NeubauEindringlingeAn();
        RathausNeuEindringlingeZeigen(true);   // Rathaus: was in die Räume ragt, wieder einblenden (Stadtansicht.Rathausneubau.cs)
        DomKoelnAussenZeigen(true);            // Kölner Dom: die Außenhülle wieder an (Stadtansicht.Domkoeln.cs)
        if (IsInstanceValid(wurzel))
        {
            wurzel.Visible = false;
            wurzel.ProcessMode = ProcessModeEnum.Disabled;
            if (wurzel.GetParent()?.FindChild("Scheiben", true, false) is Node3D scheiben) scheiben.Visible = true;
        }
        _raumKamera.Environment = _raumUmgebung;
        _raumKamera.Fov = 50;
        _sonne.Visible = _raum is null;
        if (_raum is not null && _innen == _wohnhausAnsicht && _wohnhausAnsicht?.Innen is { } unten) unten.Visible = true; // weiter ins Kontor
        if (_raum is not null && _innen == _rathaus && _rathaus?.Innen is { } alt) alt.Visible = true;       // neues Rathaus: in einen Raum ohne Modell (alte Raumansicht)
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Probe: Häuserreihe und Messung (nur mit Startoption)
    // ═════════════════════════════════════════════════════════════════════════

    private readonly List<Kartenrechteck> _proben = new();

    // Fotoproben sind zusätzliche Häuser. Schon der Standard (0,0) liegt in der Greybox mitten auf dem Markt.
    // Den gewünschten Ort zuerst versuchen, dann im 4-m-Raster nach außen suchen. Keine belegte Stelle überbauen.
    private Vector2? Probenort(Vector2 wunsch, Kartenrechteck relativ)
    {
        if (_karte is null || _wirtschaft is null) return wunsch;
        var b = _wirtschaft.Bauen;
        var sperren = new List<Kartenrechteck>(_proben);
        void Sperren(Reichsgilde.Core.Bauen.Rechteck r, double rand = 0)
        {
            var (x0, z0, x1, z1) = r.Rahmen();
            sperren.Add(new Kartenrechteck(x0, z0, x1, z1).Vergroessert(rand));
        }
        foreach (var g in _karte.Gebaeude)
            if (g.Grundriss is { } r) Sperren(Reichsgilde.Core.Bauen.Rechteck.Von(r), 6); // Umland einschließlich Hof und Zaun
        foreach (var g in b.Grundstuecke) Sperren(g.Front ?? Reichsgilde.Core.Bauen.Rechteck.Von(g.Grundriss));
        foreach (var p in b.Zeilenplaetze) Sperren(p.Rechteck);
        foreach (var e in b.FuellhaeuserJetzt().Eckhaeuser) Sperren(e.Rechteck);
        var feld = _karte.Kartengrenzen.Spielfeld;
        var wasser = _karte.Gelaendeform.Wasser;
        bool Frei(Kartenrechteck a)
        {
            if (!feld.Enthaelt(a.X0, a.Z0) || !feld.Enthaelt(a.X1, a.Z1) || sperren.Any(s => s.Ueberdeckt(a))) return false;
            for (double x = a.X0; x <= a.X1; x += 4)
                for (double z = a.Z0; z <= a.Z1; z += 4)
                    if (wasser.IstWasser(x, z)) return false;
            return true;
        }
        for (int ring = 0; ring * 4 <= Math.Max(feld.Breite, feld.Tiefe); ring++)
            for (int i = -ring; i <= ring; i++)
                for (int j = -ring; j <= ring; j += Math.Abs(i) == ring ? 1 : 2 * ring)
                {
                    var ort = wunsch + new Vector2(4 * i, 4 * j);
                    var a = new Kartenrechteck(ort.X + relativ.X0, ort.Y + relativ.Z0, ort.X + relativ.X1, ort.Y + relativ.Z1);
                    if (!Frei(a)) continue;
                    _proben.Add(a);
                    GD.Print($"[hausprobe] Wunsch {wunsch}, freie Stelle {ort}");
                    return ort;
                }
        GD.PushWarning("[hausprobe] Keine freie Fläche für die Probe gefunden.");
        return null;
    }

    /// <summary>
    /// Startoptionen der Probe, einmal nach dem Aufbau der Stadt.
    /// <c>--neubaureihe=alt|neu|beide[@x,z]</c>: 16 Häuser im Raster 4 × 4 um die Stelle x,z (beide: links acht alte, rechts acht neue);
    /// <c>--neubaubrand=1</c>: je Viererreihe ein Haus mit Brandschaden, eins mit Brandschaden und Gerüst, eins im Leerstand. <c>--neubaumessung=&lt;Sekunden Vorlauf&gt;</c>: misst Zeichenaufrufe
    /// und GPU-Zeit vor dem Betreten, im Haus, nach dem Verlassen und zum Vergleich ohne den Knoten im Baum, schreibt sie ins Protokoll
    /// und beendet das Spiel.
    /// </summary>
    private void NeubauProbeStarten()
    {
        ZeilenProbeStarten(); // nur mit --zeilenprobe: Probezeile des modularen Wohnhaussystems (Stadtansicht.Zeilen.cs)
        if (NeubauOption("--neubaureihe") is { Length: > 0 } reihe)
        {
            var teile = reihe.Split('@');
            var ort = Vector3.Zero;
            if (teile.Length > 1 && teile[1].Split(',') is { Length: 2 } xz
                && float.TryParse(xz[0], System.Globalization.CultureInfo.InvariantCulture, out var x)
                && float.TryParse(xz[1], System.Globalization.CultureInfo.InvariantCulture, out var z)) ort = new Vector3(x, 0, z);
            var reihenstufe = NeubauStufeFest > 0 ? NeubauStufeFest : 1;
            var groesse = reihenstufe switch { 5 => new Vector2(16, 14), 4 => new Vector2(12, 10), _ => new Vector2(8, 10) };
            var schritt = groesse + Vector2.One;
            if (Probenort(new Vector2(ort.X, ort.Z), new(-2 * schritt.X, -2 * schritt.Y, 2 * schritt.X, 2 * schritt.Y)) is not { } frei) return;
            ort = new Vector3(frei.X, 0, frei.Y);
            var brand = NeubauOption("--neubaubrand") is "1";
            for (var i = 0; i < 16; i++)
            {
                var (spalte, zeile) = (i % 4, i / 4);
                var mitte = ort + new Vector3((spalte - 1.5f) * schritt.X, 0, (zeile - 1.5f) * schritt.Y);
                // Ohne --neubauform steht je Spalte eine Grundform (1 bis 4), bei „beide“ in den zwei neuen Spalten je Haus die nächste
                var neu = NeubauWohnhausForm(reihenstufe >= 4 ? 1 : NeubauFormFest > 0 ? NeubauFormFest : teile[0] == "beide" ? 1 + (i / 4 * 2 + spalte) % NeubauGrundformen : spalte + 1, reihenstufe, NeubauVolkFest);
                var datei = teile[0] switch { "neu" => neu, "beide" => spalte < 2 ? AltesWohnhaus : neu, _ => AltesWohnhaus };
                var g = new Node3D { Name = $"Neubaureihe_{i}", Position = AufFundament(mitte, 0, groesse) };
                AddChild(g);
                GruppenSockel(g, 0, groesse); // am Hang ein Bruchsteinsockel wie bei den Spielhäusern (Stadtansicht.Gelaende.cs)
                var haus = ModellEinsetzen(datei, g, Vector3.Zero, new ModellZustand(Brand: brand && i % 4 is 1 or 2, Geruest: brand && i % 4 == 2, Leerstand: brand && i % 4 == 3, Besitzer: i % 3 == 0 ? Spieler : Rivale));
                if (haus is not null) haus.Wurzel.Transform = ModellImPlatz(Hauslage.Wohnhaus(datei, groesse.X, groesse.Y, 0));
            }
        }
        if (NeubauOption("--neubaumessung") is { Length: > 0 } vorlauf)
            NeubauMessungStarten(float.TryParse(vorlauf, System.Globalization.CultureInfo.InvariantCulture, out var s) ? s : 15f);
    }

    // Messung der Probe: Abschnitte mit je 300 Bildern; Median und Mittel ins Protokoll. Die Stadt lebt (Passanten, Uhrzeit), deshalb
    // schwanken die Werte von Abschnitt zu Abschnitt etwas. Ob der ausgeschaltete Innenraum etwas kostet, zeigt der Vergleich der drei
    // letzten Abschnitte: ausgeschaltet im Baum – ganz aus dem Baum genommen – wieder ausgeschaltet im Baum.
    private const int NeubauMessBilder = 300;
    private static readonly string[] NeubauAbschnitte =
        { "vor dem Betreten", "im Haus", "nach dem Verlassen (InteriorRoot aus)", "InteriorRoot aus dem Baum genommen", "InteriorRoot wieder im Baum, aus" };
    private readonly List<(double Aufrufe, double Gpu, double Objekte, double Ecken)> _neubauWerte = new();
    private double _neubauMessZeit;
    private float _neubauVorlauf;
    private int _neubauAbschnitt;   // Index in NeubauAbschnitte
    private bool _neubauMisst;      // false: Wartezeit vor dem Abschnitt
    private Node3D? _neubauEntnommen;

    private void NeubauMessungStarten(float vorlauf)
    {
        _neubauVorlauf = vorlauf;
        RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true);
        GetTree().ProcessFrame += NeubauMessSchritt;
    }

    private void NeubauMessSchritt()
    {
        _neubauMessZeit += GetProcessDeltaTime();
        if (!_neubauMisst)
        {
            if (_neubauMessZeit < (_neubauAbschnitt == 0 ? _neubauVorlauf : 4)) return;
            _neubauMisst = true;
            _neubauWerte.Clear();
            return;
        }
        _neubauWerte.Add((RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame),
                          RenderingServer.ViewportGetMeasuredRenderTimeGpu(GetViewport().GetViewportRid()) + (Fenster.PixelGpuZeit?.Invoke() ?? 0),
                          RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalObjectsInFrame),
                          RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)));
        if (_neubauWerte.Count >= NeubauMessBilder) NeubauMessMelden();
    }

    private void NeubauMessMelden()
    {
        double Median(Func<(double Aufrufe, double Gpu, double Objekte, double Ecken), double> f) => _neubauWerte.Select(f).OrderBy(x => x).ElementAt(_neubauWerte.Count / 2);
        var haus = _wohnhausAnsicht is { } ansicht && _neubauHaeuser.TryGetValue(ansicht.Kennung, out var h) && IsInstanceValid(h) ? h : null;
        var innen = haus?.GetNodeOrNull<Node3D>("InteriorRoot");
        var zustand = innen is null ? "InteriorRoot: nicht im Baum"
            : $"InteriorRoot: sichtbar={innen.IsVisibleInTree()}, Verarbeitung={(innen.CanProcess() ? "an" : "aus")}";
        GD.Print($"[neubaumessung] {NeubauAbschnitte[_neubauAbschnitt]}: Zeichenaufrufe Median {Median(w => w.Aufrufe):0} (Mittel {_neubauWerte.Average(w => w.Aufrufe):0.0}), " +
                 $"GPU Median {Median(w => w.Gpu):0.00} ms (Mittel {_neubauWerte.Average(w => w.Gpu):0.00}), Objekte {Median(w => w.Objekte):0}, " +
                 $"Dreiecke {Median(w => w.Ecken):0}, Bilder {_neubauWerte.Count}; {zustand}");
        switch (_neubauAbschnitt)
        {
            case 0:
                var kennung = _wohnhausAnsicht?.Kennung;
                var drin = kennung is not null && InnenansichtBetreten(kennung);
                GD.Print($"[neubaumessung] betreten: {kennung} → {drin}, Innenraum am Ort: {NeubauInnenAktiv}");
                if (!drin) { GetTree().Quit(); return; }
                break;
            case 1:
                InnenansichtVerlassen();
                break;
            case 2 when innen is not null:
                _neubauEntnommen = innen;
                haus!.RemoveChild(innen);
                break;
            case 3 when _neubauEntnommen is not null && haus is not null:
                haus.AddChild(_neubauEntnommen);
                _neubauEntnommen = null;
                break;
            default:
                GetTree().Quit();
                return;
        }
        _neubauAbschnitt++;
        _neubauMessZeit = 0;
        _neubauMisst = false;
    }
}
