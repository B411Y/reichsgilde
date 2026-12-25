using Godot;

namespace Reichsgilde;

/// <summary>
/// Lädt die großen Texturen schon beim Programmstart im Hintergrund (<see cref="ResourceLoader.LoadThreadedRequest"/>): Die vier Material-Arrays
/// (Modelle und Boden, Farbe und Normalen, zusammen gut 100 MB verlustfreies WebP) brauchten beim ersten Gebrauch auf dem Hauptfaden je ein bis zwei
/// Sekunden zum Entpacken. Jetzt entpacken sie sich in vier Fäden neben dem Start der Szene, der Aufrufer holt sie mit <see cref="Laden{T}"/> ab
/// (wartet nur, falls sie noch nicht fertig sind). Wer sie nie braucht (Test ohne Bild), schließt beim Beenden ab (<see cref="AllesAbholen"/>), damit
/// keine Anforderung als Leck stehen bleibt. Ohne Fenster (headless, CI) und mit <c>--vorladen=0</c> tut die Klasse nichts.
/// <b>Modelle gehören nicht hierher</b>, sie laden auf dem Hauptfaden: sonst kann das Spiel beim ersten Start für immer stehen (<see cref="Vorladeregel"/>).
/// </summary>
public static class Vorladen
{
    /// <summary>Die großen Dateien, die jede Partie braucht.</summary>
    private static string[] Dateien()
    {
        // der Boden-Atlas: mit den privaten Texturen deren Fassung (PrivateTexturen), sonst die eigene
        var boden = PrivateTexturen.BodenAtlas("res://assets/texturen/boden/boden_farbe_hoehe.webp", "res://assets/texturen/boden/boden_normal_rauheit.webp");
        return new[]
        {
            "res://assets/texturen/modelle/modelle_farbe_hoehe.webp",
            "res://assets/texturen/modelle/modelle_normal_rauheit.webp",
            "res://assets/texturen/modelle/relief_farbe_hoehe.webp",   // Relief-Texturen der Modelle (fehlen sie, wird nichts angefordert)
            "res://assets/texturen/modelle/relief_normal_rauheit_ao.webp",
            boden.Farbe,
            boden.Normale,
        }
        .Concat(RathausArrays)
        .Concat(NeubauSchalter.Wohnhaeuser ? NeubauArrays : Array.Empty<string>())
        .ToArray();
    }

    private const string Neubau = "res://assets/texturen/neubau/";

    /// <summary>Die Trim-Arrays und AO-Atlanten des Rathauses (außen und Innenräume): Das Rathaus steht in jeder Stadt, sie liefen sonst auf dem Hauptfaden (Ladezeit 21.11.2026).</summary>
    private static readonly string[] RathausArrays =
    {
        Neubau + "rathaus_ebenen_albedo.png", Neubau + "rathaus_ebenen_normal.png", Neubau + "rathaus_ebenen_orm.png", Neubau + "rathaus_ao_atlas.png",
        Neubau + "rathaus_innen_trim_albedo.png", Neubau + "rathaus_innen_trim_normal.png", Neubau + "rathaus_innen_trim_orm.png", Neubau + "rathaus_innen_ao_atlas.png",
    };

    /// <summary>
    /// Die Arrays der Neubau-Wohnhäuser außen (Außenwände, Häuserzeilen). Sie werden nur angefordert, wenn die Neubau-Wohnhäuser gebaut werden
    /// (<see cref="NeubauSchalter.Wohnhaeuser"/>, Standard, ohne mit <c>--neubauprobe=0</c>): zusammen rund 320 MB, die ein Menü ohne sie nicht laden soll.
    /// Die vier Arrays der Innenräume (<c>innen_ebenen_*</c>, <c>innen_ao_ebenen</c>, zusammen rund 245 MB im Grafikspeicher) fehlen hier mit Absicht:
    /// Sie braucht erst das Betreten eines Wohnhauses; <c>Stadtansicht.NeubauStoff</c> lädt sie dann über <see cref="Laden{T}"/> wie <c>GD.Load</c>.
    /// </summary>
    private static readonly string[] NeubauArrays =
    {
        Neubau + "haeuser_ebenen_albedo.png", Neubau + "haeuser_ebenen_normal.png", Neubau + "haeuser_ebenen_orm.png", Neubau + "haeuser_ao_ebenen.png",
        Neubau + "zeilen_ao_ebenen.png",
    };

    private static readonly HashSet<string> _offen = new();

    /// <summary>Stößt die Ladevorgänge an (einmal, ganz am Anfang des Programms).</summary>
    public static void Starten()
    {
        if (_offen.Count == 0) Anfordern(Dateien());
    }

    /// <summary>Weitere Bilder im Hintergrund anfordern, z. B. beim Partiestart. Anderes als Bilder und Klänge lehnt die <see cref="Vorladeregel"/> ab, es lädt dann erst bei Gebrauch.</summary>
    public static void Anfordern(IEnumerable<string> pfade)
    {
        if (DisplayServer.GetName() == "headless" || OS.GetCmdlineUserArgs().Contains("--vorladen=0")) return;
        foreach (var pfad in pfade)
        {
            if (!Vorladeregel.ImHintergrund(pfad)) { GD.PushError($"Vorladen: {pfad} darf nicht im Hintergrund laden (Vorladeregel.cs)."); continue; }
            if (!_offen.Contains(pfad) && ResourceLoader.Exists(pfad) && !ResourceLoader.HasCached(pfad) && ResourceLoader.LoadThreadedRequest(pfad) == Error.Ok)
                _offen.Add(pfad);
        }
    }

    /// <summary>Die Ressource: die vorgeladene (wartet, bis sie fertig ist) oder, wenn sie nicht angefordert wurde oder schon abgeholt ist, wie <c>GD.Load</c>.</summary>
    public static T? Laden<T>(string pfad) where T : Resource
    {
        if (_offen.Remove(pfad)) return ResourceLoader.LoadThreadedGet(pfad) as T;
        return GD.Load<T>(pfad);
    }

    /// <summary>So viele Bilder sind angefordert und noch nicht abgeholt.</summary>
    public static int Offen => _offen.Count;

    /// <summary>Lädt noch einer der Vorgänge?</summary>
    public static bool Laeuft => _offen.Any(p => ResourceLoader.LoadThreadedGetStatus(p) == ResourceLoader.ThreadLoadStatus.InProgress);

    /// <summary>Holt alles Angeforderte ab und gibt es frei (beim Beenden des Programms, aus <c>Fenster._ExitTree</c>).</summary>
    public static void AllesAbholen()
    {
        foreach (var pfad in _offen.ToList()) ResourceLoader.LoadThreadedGet(pfad)?.Dispose();
        _offen.Clear();
    }
}

/// <summary>
/// Der Schalter, ob die Neubau-Wohnhäuser im Spiel gebaut werden (<c>Stadtansicht.Neubau.cs</c>). Standard seit 02.12.2026 (<c>--neubauprobe=0</c> schaltet sie ab):
/// <see cref="Vorladen"/> lädt ihre Arrays beim Programmstart im Hintergrund und die Stadt baut sie.
/// Eigene Klasse, damit <see cref="Vorladen"/> beim Start nicht die ganze Stadtansicht anfassen muss.
/// </summary>
public static class NeubauSchalter
{
    /// <summary>Seit 02.12.2026 Standard; <c>--neubauprobe=0</c> (oder <c>aus</c>) schaltet auf die alten Wohnhausmodelle zurück, <c>--neubauprobe=1</c> bleibt gültig.</summary>
    public static bool Wohnhaeuser { get; } = !OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--neubauprobe=") && a[("--neubauprobe=".Length)..].Trim() is "0" or "aus");
}
