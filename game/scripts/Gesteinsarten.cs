using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Reichsgilde;

/// <summary>Eine Gesteinsart aus <c>game/daten/gestein.json</c> (nur Optik). Die Farben bleiben sRGB; ins Lineare rechnet der Shader (<c>source_color</c>).</summary>
public sealed record Gestein(
    string Kennung, string Name, Color Hell, Color Dunkel, float BandWinkel, float BandRichtung, float BandDicke, float BandKontrast,
    float Fuge, float KluftAbstand, float Kantenrundung, float Rauheit, float Moos, float Flechten, Color FlechteFarbe, float Efeu,
    Color SchuttFarbe, string[] Formen, float Eisen = 0f, Color EisenFarbe = default, float Einsprenglinge = 0f, Color EinsprenglingeFarbe = default);

/// <summary>
/// Das Fels-Material (Felspinsel F2): liest die Gesteinsvorlagen aus <c>res://daten/gestein.json</c> und baut daraus <see cref="ShaderMaterial"/>
/// mit <c>fels.gdshader</c> (Struktur dreiseitig, ab Grafikstufe Mittel) oder <c>fels_niedrig.gdshader</c> (eine Abtastung aus der stärksten Richtung der Fläche). Die Struktur ist
/// <c>texturen/fels/fels_struktur.png</c> (<c>tools/oberflaeche/felstexturen.py</c>). Eine Gesteinsart je Karte für den Hang-Fels, einzelne
/// Felsstücke dürfen abweichen (Nutzer 01.11.2026). Für die echten Felsformen (F1, <c>natur_felsen.glb</c>) bindet <see cref="Material"/> mit
/// <c>f1</c> die gebackenen Atlanten ein (<c>texturen/felsen/felsen_normal.webp</c> als Normal Map, <c>felsen_hoehlung.webp</c>: R Verdeckung, G Kante,
/// B Rinne; beide ohne sRGB) – so zeichnet sie das Spiel (Stadtansicht.Felsen.cs, F5); die Testszene <see cref="Felstest"/> nutzt Platzhalter ohne.
/// </summary>
public static class Gesteinsarten
{
    public const string Pfad = "res://daten/gestein.json";
    private const string ShaderGemalt = "res://assets/shader/fels_gemalt.gdshader";
    public const string ShaderHoch = "res://assets/shader/fels.gdshader";
    public const string ShaderNiedrig = "res://assets/shader/fels_niedrig.gdshader";
    public const string StrukturEigen = "res://assets/texturen/fels/fels_struktur.png";

    /// <summary>Die Struktur: mit den privaten Texturen (<see cref="PrivateTexturen"/>, Rock 2) deren Fassung, sonst die eigene.</summary>
    public static string StrukturPfad => PrivateTexturen.Waehle("fels/fels_struktur.png", StrukturEigen);
    public const string AtlasNormalPfad = "res://assets/texturen/felsen/felsen_normal.webp";
    public const string AtlasHoehlungPfad = "res://assets/texturen/felsen/felsen_hoehlung.webp";

    /// <summary>Die Atlanten des Felswand-Satzes (R4, <c>natur_felswand.glb</c>, 4096 × 2048; gleiche Kanäle wie die der F1-Formen).</summary>
    public static string WandNormalPfad => $"res://assets/texturen/felswand/felswand_normal{WandFassung}.webp";
    public static string WandHoehlungPfad => $"res://assets/texturen/felswand/felswand_hoehlung{WandFassung}.webp";

    /// <summary>
    /// Nur für Vergleichsbilder (Startoption <c>--felswand-fassung=alt38</c>, Werkstatt): Endung „_alt38“ an den Dateien des Felswand-Satzes
    /// (Modell und Atlanten der Fassung vor R7, <c>wand_mittel_1</c> mit 38° statt 30° Fallen). Standard leer = die Dateien des Spiels.
    /// </summary>
    public static string WandFassung { get; set; } = "";

    private static List<Gestein>? _alle;
    private static Godot.Collections.Dictionary? _wurzel;

    /// <summary>Alle Gesteinsarten in der Reihenfolge der Datei.</summary>
    public static IReadOnlyList<Gestein> Alle => _alle ??= Laden();

    /// <summary>Die Gesteinsart mit dieser Kennung (z. B. „grauwacke“) oder die erste, wenn es sie nicht gibt.</summary>
    public static Gestein Nach(string kennung) => Alle.FirstOrDefault(g => g.Kennung == kennung) ?? Alle[0];   // Alle ist nie leer (Vorgabe)

    private static List<Gestein> Laden()
    {
        _wurzel = Json.ParseString(Godot.FileAccess.GetFileAsString(Pfad)).AsGodotDictionary();
        var vorgabe = new Gestein("grau", "Grau", new Color(0.6f, 0.6f, 0.6f), new Color(0.35f, 0.35f, 0.35f), 0, 0, 0.4f, 0.2f, 0.4f, 0, 0.4f, 0.9f,
            0.4f, 0.4f, new Color(0.8f, 0.6f, 0.3f), 0, new Color(0.5f, 0.5f, 0.5f), Array.Empty<string>());
        if (_wurzel is not { Count: > 0 } || !_wurzel.ContainsKey("gesteine"))
        {
            GD.PushError($"[fels] {Pfad} fehlt oder ist leer.");
            return new List<Gestein> { vorgabe };
        }
        var liste = new List<Gestein>();
        foreach (var eintrag in _wurzel["gesteine"].AsGodotArray())
        {
            var d = eintrag.AsGodotDictionary();
            float Zahl(string k) => d.ContainsKey(k) ? (float)d[k].AsDouble() : 0f;
            string Text(string k) => d.ContainsKey(k) ? d[k].AsString() : "?";
            Color Farbe(string k) => d.ContainsKey(k) ? Color.FromHtml(d[k].AsString()) : Colors.Gray;
            liste.Add(new Gestein(
                Text("kennung"), Text("name"), Farbe("farbe_hell"), Farbe("farbe_dunkel"), Zahl("band_winkel"), Zahl("band_richtung"),
                Math.Max(0.05f, Zahl("band_dicke")), Zahl("band_kontrast"), Zahl("fuge"), Zahl("kluft_abstand"), Zahl("kantenrundung"), Zahl("rauheit"),
                Zahl("moos"), Zahl("flechten"), Farbe("flechte_farbe"), Zahl("efeu"), Farbe("schutt_farbe"),
                d.ContainsKey("formen") ? d["formen"].AsGodotArray().Select(f => f.AsString()).ToArray() : Array.Empty<string>(),
                Zahl("eisen"), d.ContainsKey("eisen_farbe") ? Farbe("eisen_farbe") : new Color(0.62f, 0.36f, 0.2f),
                Zahl("einsprenglinge"), d.ContainsKey("einsprenglinge_farbe") ? Farbe("einsprenglinge_farbe") : new Color(0.85f, 0.82f, 0.78f)));
        }
        if (liste.Count == 0)
        {
            GD.PushError($"[fels] {Pfad} enthält keine Gesteinsart.");
            liste.Add(vorgabe);
        }
        return liste;
    }

    private static Color GemeinsameFarbe(string schluessel, Color vorgabe)
    {
        _ = Alle;
        return _wurzel is not null && _wurzel.ContainsKey(schluessel) ? Color.FromHtml(_wurzel[schluessel].AsString()) : vorgabe;
    }

    private static float FrischWert(string schluessel, float vorgabe)
    {
        _ = Alle;
        return _wurzel is not null && _wurzel.ContainsKey("frisch_gebrochen")
            && _wurzel["frisch_gebrochen"].AsGodotDictionary() is { } f && f.ContainsKey(schluessel) ? (float)f[schluessel].AsDouble() : vorgabe;
    }

    /// <summary>
    /// Richtung senkrecht auf den Schichten (Welt): <paramref name="winkel"/> Grad gegen die Waagerechte gekippt, abtauchend nach
    /// <paramref name="richtung"/> Grad (0 Norden = −z, 90 Osten = +x).
    /// </summary>
    public static Vector3 BandNormale(float winkel, float richtung)
    {
        var w = Mathf.DegToRad(winkel);
        var r = Mathf.DegToRad(richtung);
        var abtauchen = new Vector3(Mathf.Sin(r), 0, -Mathf.Cos(r));
        // Die Schicht fällt in Richtung „abtauchen“ ab: ihre Normale neigt sich dorthin
        return (Vector3.Up * Mathf.Cos(w) + abtauchen * Mathf.Sin(w)).Normalized();
    }

    /// <summary>
    /// Ein neues Fels-Material für <paramref name="gestein"/>. <paramref name="dreiseitig"/>: Struktur von drei Seiten (Mittel und höher) oder aus einer
    /// Richtung (Niedrig). <paramref name="f1"/>: für die echten Felsformen (Atlas über UV0 und Vertexfarben), nicht für Platzhalter ohne beides; <paramref name="wand"/>: mit den Atlanten des Felswand-Satzes statt denen der F1-Formen.
    /// Bei <paramref name="grundbild"/> belegt die gemalte Albedo UV0. Die Form braucht dann keine F1-Atlanten.
    /// </summary>
    public static ShaderMaterial Material(Gestein gestein, bool dreiseitig, bool frisch = false, float frischBis = 1000f, bool f1 = false, bool wand = false, Texture2D? grundbild = null)
    {
        var m = new ShaderMaterial { Shader = GD.Load<Shader>(grundbild is not null ? ShaderGemalt : dreiseitig ? ShaderHoch : ShaderNiedrig) };
        if (grundbild is not null) m.SetShaderParameter("grundbild", grundbild);
        else m.SetShaderParameter("struktur", GD.Load<Texture2D>(StrukturPfad));
        m.SetShaderParameter("f1_netz", f1); // auch die gemalten Formen tragen Instanzdaten für den Felsfuß
        if (f1 && grundbild is null)
        {
            m.SetShaderParameter("atlas_normal", GD.Load<Texture2D>(wand ? WandNormalPfad : AtlasNormalPfad));
            m.SetShaderParameter("atlas_hoehlung", GD.Load<Texture2D>(wand ? WandHoehlungPfad : AtlasHoehlungPfad));
        }
        Anwenden(m, gestein);
        FrischSetzen(m, frisch, frischBis);
        return m;
    }

    /// <summary>Setzt die Werte einer Gesteinsart in ein Fels-Material.</summary>
    public static void Anwenden(ShaderMaterial m, Gestein g)
    {
        m.SetShaderParameter("farbe_hell", g.Hell);
        m.SetShaderParameter("farbe_dunkel", g.Dunkel);
        m.SetShaderParameter("band_normale", BandNormale(g.BandWinkel, g.BandRichtung));
        m.SetShaderParameter("band_dicke", g.BandDicke);
        m.SetShaderParameter("band_kontrast", g.BandKontrast);
        m.SetShaderParameter("fuge", g.Fuge);
        m.SetShaderParameter("kluft_abstand", g.KluftAbstand);
        m.SetShaderParameter("kantenrundung", g.Kantenrundung);
        m.SetShaderParameter("rauheit", g.Rauheit);
        m.SetShaderParameter("moos", g.Moos);
        m.SetShaderParameter("s7_auftrag", m.Shader.ResourcePath == ShaderGemalt
            ? new Vector2(0.35f * g.Moos, 0.62f) : new Vector2(0.65f * g.Moos, 0.9f));
        m.SetShaderParameter("flechten", g.Flechten);
        m.SetShaderParameter("flechte_farbe", g.FlechteFarbe);
        m.SetShaderParameter("efeu", g.Efeu);
        m.SetShaderParameter("eisen", g.Eisen);
        m.SetShaderParameter("eisen_farbe", g.EisenFarbe);
        m.SetShaderParameter("einsprenglinge", g.Einsprenglinge);
        m.SetShaderParameter("einsprengling_farbe", g.EinsprenglingeFarbe);
        m.SetShaderParameter("moos_farbe", GemeinsameFarbe("moos_farbe", new Color(0.31f, 0.36f, 0.13f)));
        m.SetShaderParameter("moos_trocken", GemeinsameFarbe("moos_farbe_trocken", new Color(0.44f, 0.42f, 0.17f)));
        m.SetShaderParameter("flechte_hell", GemeinsameFarbe("flechte_hell", new Color(0.79f, 0.78f, 0.74f)));
        m.SetShaderParameter("efeu_farbe", GemeinsameFarbe("efeu_farbe", new Color(0.18f, 0.29f, 0.11f)));
    }

    /// <summary>Schalter „frisch gebrochen“ (Steinbruch): unter <paramref name="bis"/> (Welt-y) kein Bewuchs, heller, glatter, mit Spaltrillen.</summary>
    public static void FrischSetzen(ShaderMaterial m, bool frisch, float bis = 1000f)
    {
        m.SetShaderParameter("frisch", frisch);
        m.SetShaderParameter("frisch_bis", bis);
        m.SetShaderParameter("frisch_aufhellen", FrischWert("aufhellen", 0.22f));
        m.SetShaderParameter("frisch_rauheit", FrischWert("rauheit", 0.72f));
        m.SetShaderParameter("spaltrillen", FrischWert("spaltrillen", 0.5f));
        m.SetShaderParameter("rillen_abstand", Math.Max(0.05f, FrischWert("rillen_abstand", 0.35f)));
    }

    /// <summary>Wechselt ein Fels-Material zwischen dreiseitig (Mittel und höher) und einer Richtung (Niedrig); die Werte bleiben.</summary>
    public static void StufeSetzen(ShaderMaterial m, bool dreiseitig)
    {
        if (m.Shader.ResourcePath != ShaderGemalt) m.Shader = GD.Load<Shader>(dreiseitig ? ShaderHoch : ShaderNiedrig);
    }
}
