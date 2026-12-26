using Reichsgilde.Core.Zeit;

namespace Reichsgilde;

/// <summary>
/// Das Licht der Büste in der unteren Leiste (Nutzer, 26.12.2026): warmes Kerzenlicht seitlich von vorn, dessen Quelle man nicht sieht, gegenüber kühles Fensterlicht, beide mit Schatten,
/// dazu schwaches Umgebungslicht. Mittags und morgens führt das Fenster, abends und nachts die Kerze. Tageskurven und zentrale Parameter stehen hier; ohne Godot prüfbar. Die Stadtansicht stellt die Uhr, <see cref="KopfVorschau"/> liest sie.
/// </summary>
public static class Portraetlicht
{
    /// <summary>Ein Farbton (sRGB, 0–1).</summary>
    public readonly record struct Ton(float R, float G, float B);

    /// <summary>
    /// Das Licht zu einer Tageszeit: Energie von Kerze, Fenster und Umgebung, Richtung des Fensters (Grad nach rechts von vorn), Lichtpunkt in den Augen,
    /// Schein der Kerze an der Wand, Farbton von Fenster und Umgebung und wie die gemalte Wand dahinter getönt wird.
    /// </summary>
    public readonly record struct Stimmung(float Kerze, float Fenster, float Umgebung, float FensterSeite, float Augen, float Schein, Ton FensterTon, Ton UmgebungTon, Ton Wand);

    public static readonly Stimmung Nacht = new(1.30f, 0.08f, 0.42f, 100, 0.05f, 0.30f, new(0.66f, 0.75f, 0.95f), new(0.52f, 0.50f, 0.55f), new(0.38f, 0.35f, 0.36f));
    public static readonly Stimmung Morgen = new(0.45f, 0.95f, 0.65f, 50, 0.05f, 0.10f, new(0.80f, 0.85f, 0.97f), new(0.63f, 0.61f, 0.60f), new(0.62f, 0.66f, 0.74f));
    public static readonly Stimmung Mittag = new(0.30f, 1.15f, 0.90f, 35, 0.03f, 0.06f, new(0.90f, 0.92f, 0.97f), new(0.62f, 0.62f, 0.63f), new(1f, 1f, 1f));
    public static readonly Stimmung Abend = new(1.05f, 0.62f, 0.50f, 68, 0.045f, 0.22f, new(0.70f, 0.77f, 0.96f), new(0.58f, 0.55f, 0.56f), new(0.70f, 0.58f, 0.50f));

    // Der Lichtpunkt: fast nur Glanz (fast kein Streulicht, sonst leuchtet das Weiß im Auge) auf einer dafür glatteren Hornhaut.
    public const float AugenGlanz = 4, HornhautRauheit = 0.08f, Augapfel = 0.72f;
    public static readonly Ton KerzeTon = new(1f, 0.89f, 0.78f), ScheinTon = new(1f, 0.62f, 0.28f);

    // Die Kerze ist nur Licht, im Bild steht keine (Nutzer, 26.12.2026). Ort in Anteilen der Bildhöhe von der Bildmitte (nach rechts, nach oben), Tiefe vor der Person in Metern.
    public const float KerzeX = -0.39f, KerzeY = 0.02f, KerzeTiefe = 0.22f, KerzeKegel = 55, KerzeReichweite = 2.5f;
    /// <summary>Ohne sichtbare Flamme wäre starkes Flackern ein Fehler: nur dieser Anteil der Helligkeit am Würfeltisch, und das Licht wandert nicht.</summary>
    public const float KerzeFlackern = 0.3f;
    /// <summary>Wohin die Kerze zielt: so weit über der Bildmitte (Anteil der Bildhöhe), etwa auf die Nase.</summary>
    public const float KerzeZiel = 0.02f;
    // Weiche Schattenkanten kommen aus der Unschärfe. Mit einer Größe der Lichtquelle (Meter) blieben sie hier hart und zackig, und im Auge stand ein großer weißer Fleck.
    public const float SchattenWeichheit = 5f, KerzeGroesse = 0f, FensterGroesse = 0.015f;
    public const int SchattenKante = 2048; // Atlas der Büste; Kerze und Fenster nutzen je ein Viertel (1024)

    // Das Fenster rechts: nachts leicht hinter der Person, mittags schräg vorn (Grad von oben; die Seite steht je Tageszeit oben). Ein ferner Strahler, der eng auf den Kopf zielt: So bleibt seine Schattenkarte fein.
    public const float FensterHoch = 18, FensterFern = 1.6f, FensterKegel = 14;

    /// <summary>Aus der Helligkeit der Flamme am Würfeltisch (um 1) die der unsichtbaren Kerze: sehr sanft.</summary>
    public static float Helle(float flamme) => 1 + (flamme - 1) * KerzeFlackern;

    /// <summary>Wie schnell die Büste einem Sprung der Uhr folgt (1 je Sekunde): 23 → 04 Uhr, Laden, Spulen.</summary>
    public const float Nachziehen = 3f;
    /// <summary>So lange nach dem Aufgang bzw. vor dem Untergang ist das Fensterlicht noch nicht bzw. nicht mehr voll (Minuten).</summary>
    public const int Uebergang = 60;

    /// <summary>Die Spieluhr in Minuten nach Mitternacht und die Jahreszeit (Stadtansicht, je Bild). Ohne Partie: Mittag.</summary>
    public static float Minute { get; private set; } = 12 * 60;
    public static Jahreszeit Jahreszeit { get; private set; }

    /// <summary>Das Licht dieser Uhrzeit; nur neu gerechnet, wenn die Uhr sich bewegt hat.</summary>
    public static Stimmung Jetzt { get; private set; } = Mittag;

    public static void UhrStellen(float minute, Jahreszeit jahreszeit)
    {
        if (minute == Minute && jahreszeit == Jahreszeit) return;
        (Minute, Jahreszeit) = (minute, jahreszeit);
        Jetzt = Fuer(minute, jahreszeit);
    }

    /// <summary>So nah, dass ein Übergang als beendet gilt: danach wird nichts mehr geschrieben.</summary>
    public static bool Nahe(Stimmung a, Stimmung b) =>
        Math.Abs(a.Kerze - b.Kerze) + Math.Abs(a.Fenster - b.Fenster) + Math.Abs(a.Umgebung - b.Umgebung) + Math.Abs(a.FensterSeite - b.FensterSeite) / 100 + Math.Abs(a.Wand.R - b.Wand.R) + Math.Abs(a.Wand.B - b.Wand.B) < 0.005f;

    /// <summary>0 = Nacht, 1 = heller Tag: steigt von der Dämmerung bis eine Stunde nach Aufgang, fällt von einer Stunde vor Untergang bis zur Dunkelheit.</summary>
    public static float Tagesanteil(float minute, Jahreszeit jahreszeit)
    {
        var lauf = Sonnenzeiten.Fuer(jahreszeit);
        return Math.Min(Weich(lauf.Daemmerung, lauf.Aufgang + Uebergang, minute), 1 - Weich(lauf.Untergang - Uebergang, lauf.Dunkel, minute));
    }

    /// <summary>Vormittags geht es von der Nacht über den Morgen zum Mittag, nachmittags über den Abend zurück.</summary>
    public static Stimmung Fuer(float minute, Jahreszeit jahreszeit)
    {
        var tag = Tagesanteil(minute, jahreszeit);
        var halb = minute < 12 * 60 ? Morgen : Abend;
        return tag < 0.5f ? Mischen(Nacht, halb, tag * 2) : Mischen(halb, Mittag, tag * 2 - 1);
    }

    public static Stimmung Mischen(Stimmung a, Stimmung b, float t)
    {
        float M(float x, float y) => x + (y - x) * t;
        Ton T(Ton x, Ton y) => new(M(x.R, y.R), M(x.G, y.G), M(x.B, y.B));
        return new(M(a.Kerze, b.Kerze), M(a.Fenster, b.Fenster), M(a.Umgebung, b.Umgebung), M(a.FensterSeite, b.FensterSeite), M(a.Augen, b.Augen), M(a.Schein, b.Schein),
            T(a.FensterTon, b.FensterTon), T(a.UmgebungTon, b.UmgebungTon), T(a.Wand, b.Wand));
    }

    private static float Weich(float von, float bis, float wert)
    {
        var t = Math.Clamp((wert - von) / (bis - von), 0, 1);
        return t * t * (3 - 2 * t);
    }
}
