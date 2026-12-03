using System.Text.Json;
using Godot;

namespace Reichsgilde;

/// <summary>Ein Kopf des Editors: Name der Kopfform im Kern, Modell, Hautmaske und Hautbezug (OKLab) für den Hautfarben-Shader, optional eigener Bezug der Ohren (leer = wie Kopf).</summary>
public sealed record KopfZeile(string Kopf, string Modell, string Hautmaske, float[] Hautbezug, float[] HautbezugOhr);

/// <summary>Ein Regler am Kopf: die Formschlüssel, die das Gen bewegt, und der größte Ausschlag (0 bis 1).</summary>
public sealed record FormZeile(string[] Formschluessel, float Grenze);

/// <summary>
/// Die Datendateien des Editors: <c>game/daten/editor_koepfe.json</c> (welche Dateien zu welchem Kopf gehören) und <c>game/daten/editor_formschluessel.json</c>
/// (welches Gen welchen Formschlüssel bewegt). Neue Köpfe kommen nur als Dateien und Zeilen dazu, kein Code ändert sich.
/// </summary>
public static class EditorKoepfe
{
    private static Dictionary<string, KopfZeile>? _koepfe;
    private static Dictionary<string, FormZeile>? _formen;
    private static string _shader = "";
    private static float _lippen;
    private static readonly HashSet<string> Gemeldet = new(StringComparer.Ordinal);

    public static string HautShader { get { Laden(); return _shader; } }

    /// <summary>Wie stark die Lippen der Haut folgen (<c>lippen_anteil</c> des Hautfarben-Shaders, 0 bis 1; Nutzer 03.12.2026: 0,6, damit sie bei dunkler Haut nicht rosa bleiben). Steht in <c>editor_koepfe.json</c>.</summary>
    public static float LippenAnteil { get { Laden(); return _lippen; } }

    public static KopfZeile? Zeile(string kopf)
    {
        Laden();
        return _koepfe!.GetValueOrDefault(kopf);
    }

    /// <summary>Der Regler dieses Gens – null, wenn es keinen Formschlüssel hat (dann zeigt der Editor keinen Regler).</summary>
    public static FormZeile? Form(string gen)
    {
        Laden();
        return _formen!.GetValueOrDefault(gen);
    }

    public static IEnumerable<string> AlleFormschluessel() { Laden(); return _formen!.Values.SelectMany(f => f.Formschluessel); }

    /// <summary>Ob zu diesem Kopf eine Datenzeile und ein Modell da sind.</summary>
    public static bool Vorhanden(string kopf) => Fehlt(kopf) is null;

    /// <summary>Warum der Kopf fehlt (deutscher Satz) – null, wenn er da ist. Jeder Grund wird einmal ins Protokoll geschrieben.</summary>
    public static string? Fehlt(string kopf)
    {
        var grund = Zeile(kopf) is not { } z ? $"Für den Kopf „{kopf}“ gibt es keine Zeile in editor_koepfe.json."
            : !ResourceLoader.Exists(z.Modell) ? $"Das Modell des Kopfes „{kopf}“ fehlt: {z.Modell}"
            : null;
        if (grund is not null && Gemeldet.Add(grund)) GD.PushWarning($"[editor] {grund}");
        return grund;
    }

    private static void Laden()
    {
        if (_koepfe is not null) return;
        _koepfe = new(StringComparer.Ordinal);
        _formen = new(StringComparer.Ordinal);
        try
        {
            using var k = JsonDocument.Parse(Godot.FileAccess.GetFileAsString("res://daten/editor_koepfe.json"));
            _shader = k.RootElement.TryGetProperty("hautshader", out var s) ? s.GetString() ?? "" : "";
            _lippen = k.RootElement.TryGetProperty("lippen_anteil", out var la) ? Math.Clamp(la.GetSingle(), 0f, 1f) : 0f;
            foreach (var z in k.RootElement.GetProperty("koepfe").EnumerateArray())
            {
                var bezug = z.TryGetProperty("hautbezug", out var b) ? b.EnumerateArray().Select(x => x.GetSingle()).ToArray() : Array.Empty<float>();
                var ohrBezug = z.TryGetProperty("hautbezug_ohr", out var ob) ? ob.EnumerateArray().Select(x => x.GetSingle()).ToArray() : Array.Empty<float>();
                var name = z.GetProperty("kopf").GetString() ?? "";
                _koepfe[name] = new KopfZeile(name, z.GetProperty("modell").GetString() ?? "", z.TryGetProperty("hautmaske", out var m) ? m.GetString() ?? "" : "", bezug, ohrBezug);
            }
            using var f = JsonDocument.Parse(Godot.FileAccess.GetFileAsString("res://daten/editor_formschluessel.json"));
            foreach (var g in f.RootElement.GetProperty("gene").EnumerateObject())
            {
                var namen = g.Value.GetProperty("formschluessel").EnumerateArray().Select(x => x.GetString() ?? "").ToArray();
                var grenze = g.Value.TryGetProperty("grenze", out var gr) ? gr.GetSingle() : 1f;
                _formen[g.Name] = new FormZeile(namen, Math.Clamp(grenze, 0f, 1f));
            }
        }
        catch (Exception fehler) when (fehler is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            GD.PushWarning($"[editor] Datendateien des Editors nicht lesbar: {fehler.Message}");
        }
    }

    /// <summary>Nach dem Laden eines Kopfes ins Protokoll: Formschlüssel ohne Gen und Gene ohne Formschlüssel (nicht angezeigt).</summary>
    public static void Abgleich(string kopf, IReadOnlyCollection<string> kopfFormen, IEnumerable<string> geneOhneForm)
    {
        var ohneGen = kopfFormen.Where(n => n.StartsWith("GR_", StringComparison.Ordinal) && !AlleFormschluessel().Contains(n)).Order().ToList();
        var meldung = $"[editor] Kopf {kopf}: Formschlüssel ohne Gen (nicht angeboten): {(ohneGen.Count == 0 ? "–" : string.Join(", ", ohneGen))}; Gene ohne Formschlüssel am Kopf (kein Regler): {string.Join(", ", geneOhneForm)}";
        if (Gemeldet.Add(meldung)) GD.Print(meldung);
    }
}
