using System.Text.Json;
using Godot;

namespace Reichsgilde;

/// <summary>
/// C#-Hülle um den Bart-Baustein <c>HaarBart.gd</c> (Etappe H3 „Haar und Bärte ins Spiel“; Entscheidung H-4: erst GDScript mit C#-Hülle). Die Daten stehen in
/// <c>game/daten/haar_baerte.json</c>: je Kopf (Schlüssel = Kopfname im Kern wie in editor_koepfe.json, z. B. „zwerg_m1“; die Dateien heißen nach der Werkstatt z_m1) die Bärte mit fester Kennung aus <c>Bartkatalog.Baerte</c> (Kern).
/// Die Hülle ist ein <see cref="Node3D"/> im Kopfraum der Werkstatt (Meter, Modell dort mit Maßstab 0,1); <see cref="KopfVorschau"/> setzt ihre Lage.
/// Ohne TressFX (<c>game/addons/tressfx</c>, <c>tools/tressfx_holen.sh</c>) oder ohne Daten zu diesem Kopf und Bart zeigt sie nichts und meldet es einmal im Protokoll.
/// </summary>
public sealed partial class HaarBartKopf : Node3D
{
    /// <summary>Maßstab zwischen Godot-Modell (Meter, root_scale 1,0) und Kopfraum der Werkstatt (Modell dort mit 0,1): 10.</summary>
    public const float KopfraumFaktor = 10f;

    private static JsonDocument? _daten;
    private static readonly HashSet<string> Gemeldet = new(StringComparer.Ordinal);

    private Node3D? _baustein;

    /// <summary>Haarfarben der Werkstatt (Tasten 1 bis 4) bzw. <c>#rrggbb</c>; unbekannt = Dunkelbraun. Für Prüfbilder und Startoptionen.</summary>
    public static Color Farbe(string name) => name.ToLowerInvariant() switch
    {
        "rot" => new Color(0.62f, 0.20f, 0.07f),
        "blond" => new Color(0.80f, 0.62f, 0.32f),
        "grau" => new Color(0.60f, 0.60f, 0.60f),
        { } h when h.StartsWith('#') && Color.FromString(h, new Color(-1f, 0f, 0f)).R >= 0f => Color.FromString(h, Colors.Black),
        _ => new Color(0.459f, 0.240f, 0.109f),
    };

    private double _messZeit, _messGpu, _messCpu;
    private int _messAnzahl;
    private bool _messGeschrieben;

    /// <summary>Startoption <c>--haarmessung=1</c>: mittlere Renderzeit (GPU und CPU) des Viewports nach 4 s Anlauf über 6 s, einmal ins Protokoll („[haar] MESSUNG …“). Nur für Messläufe.</summary>
    private static bool Messen => OS.GetCmdlineUserArgs().Any(a => a == "--haarmessung=1");

    public override void _Process(double delta)
    {
        if (!Messen || _messGeschrieben) return;
        var rid = GetViewport().GetViewportRid();
        if (_messZeit == 0) RenderingServer.ViewportSetMeasureRenderTime(rid, true);
        _messZeit += delta;
        if (_messZeit < 4) return;
        _messGpu += RenderingServer.ViewportGetMeasuredRenderTimeGpu(rid);
        _messCpu += RenderingServer.ViewportGetMeasuredRenderTimeCpu(rid);
        _messAnzahl++;
        if (_messZeit < 10) return;
        _messGeschrieben = true;
        GD.Print($"[haar] MESSUNG Bart={(Kennung.Length == 0 ? "keiner" : Kennung)} Bilder={_messAnzahl} GPU={_messGpu / _messAnzahl:F2} ms CPU={_messCpu / _messAnzahl:F2} ms");
    }

    /// <summary>Kennung des gebauten Barts (leer = keiner).</summary>
    public string Kennung { get; private set; } = "";

    /// <summary>Ob TressFX in diesem Spiel geladen ist.</summary>
    public static bool TressfxDa => ClassDB.ClassExists("TressFXHair");

    /// <summary>Ob für diesen Kopf und diesen Bart Daten da sind (<c>haar_baerte.json</c>).</summary>
    public static bool Hat(string kopf, string kennung) => Eintrag(kopf, kennung) is not null;

    /// <summary>Kennungen aller Bärte, für die dieser Kopf Daten hat, in der Reihenfolge der Datei.</summary>
    public static IReadOnlyList<string> Baerte(string kopf)
    {
        var d = Daten();
        if (d is null || !d.RootElement.GetProperty("koepfe").TryGetProperty(kopf, out var k)) return Array.Empty<string>();
        return k.GetProperty("baerte").EnumerateObject().Select(b => b.Name).ToList();
    }

    private static JsonDocument? Daten()
    {
        if (_daten is not null) return _daten;
        try { _daten = JsonDocument.Parse(Godot.FileAccess.GetFileAsString("res://daten/haar_baerte.json")); }
        catch (JsonException fehler) { Melden($"[haar] haar_baerte.json nicht lesbar: {fehler.Message}"); }
        return _daten;
    }

    private static void Melden(string text)
    {
        if (Gemeldet.Add(text)) GD.PushWarning(text);
    }

    private static JsonElement? Eintrag(string kopf, string kennung)
    {
        var d = Daten();
        if (d is null || !d.RootElement.GetProperty("koepfe").TryGetProperty(kopf, out var k)) return null;
        return k.GetProperty("baerte").TryGetProperty(kennung, out var b) ? b : null;
    }

    /// <summary>
    /// Baut den Bart (ersetzt einen früheren). <paramref name="kopfModell"/> ist das geladene Kopfmodell (für das Haut-Netz „…_Kopf“, auf dem das Decal liegt);
    /// <paramref name="farbe"/> ist die Haarfarbe (sRGB). Gibt zurück, ob ein Bart steht; bei „kein Bart“ (leere Kennung) false ohne Meldung.
    /// </summary>
    public bool Bauen(Node3D kopfModell, string kopf, string kennung, Color farbe)
    {
        Entfernen();
        if (string.IsNullOrEmpty(kennung)) return false;
        if (!TressfxDa) { Melden("[haar] TressFX fehlt (game/addons/tressfx, tools/tressfx_holen.sh): Bärte werden nicht gezeigt"); return false; }
        var d = Daten();
        if (d is null || Eintrag(kopf, kennung) is null)
        {
            Melden($"[haar] Für Kopf „{kopf}“ gibt es keinen Bart „{kennung}“ in haar_baerte.json");
            return false;
        }
        var kopfDaten = d.RootElement.GetProperty("koepfe").GetProperty(kopf);
        var haut = kopfModell.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>()
            .FirstOrDefault(m => m.Name.ToString().EndsWith("_Kopf", StringComparison.Ordinal));
        if (GD.Load<GDScript>("res://scripts/HaarBart.gd").New().AsGodotObject() is not Node3D baustein) return false;
        baustein.Name = "HaarBart";
        AddChild(baustein);
        var stand = d.RootElement.TryGetProperty("datenstand", out var s) ? s.GetInt32() : 1;
        var ok = baustein.Call("bauen", Json(kopfDaten), Json(kopfDaten.GetProperty("baerte").GetProperty(kennung)), stand, haut is null ? new Variant() : haut, farbe).AsBool();
        if (!ok) { baustein.QueueFree(); return false; }
        _baustein = baustein;
        Kennung = kennung;
        // Startoption --haarwert=name:zahl,… (Abstimmung der Strähnen-Materialien ohne Neubau, wie in der Testszene --haartest)
        var w = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--haarwert=", StringComparison.Ordinal));
        if (w is not null)
            foreach (var paar in w["--haarwert=".Length..].Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                var t = paar.Split(':');
                if (t.Length == 2 && float.TryParse(t[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var z)) WertSetzen(t[0], z);
            }
        return true;
    }

    /// <summary>Nimmt den Bart weg (Haut-Decal und Haar-Knoten).</summary>
    public void Entfernen()
    {
        if (_baustein is not null)
        {
            if (IsInstanceValid(_baustein)) { RemoveChild(_baustein); _baustein.Free(); }
            _baustein = null;
        }
        Kennung = "";
    }

    /// <summary>Haarfarbe (sRGB) für Bart, Zöpfe und Decal dieser einen Figur (Instanzparameter, kein globaler).</summary>
    public void FarbeSetzen(Color farbe) => _baustein?.Call("farbe_setzen", farbe);

    /// <summary>Shader-Wert aller Strähnen-Materialien (Abstimmung der Farbe, Startoption <c>--haarwert</c>).</summary>
    public void WertSetzen(string name, float wert) => _baustein?.Call("wert_setzen", name, wert);

    /// <summary>Anzahl der TressFX-Knoten (Teile des Barts), 0 ohne Bart.</summary>
    public int HaarKnoten => _baustein is null ? 0 : _baustein.Call("haar_anzahl").AsInt32();

    private static Godot.Collections.Dictionary Json(JsonElement e) =>
        Godot.Json.ParseString(e.GetRawText()).AsGodotDictionary();
}
