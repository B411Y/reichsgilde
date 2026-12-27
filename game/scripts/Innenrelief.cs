namespace Reichsgilde;

/// <summary>Nur Ultra hat acht POM-Schritte. Die Vergleichsansicht behält die Steinmaterialien ohne Nahnetz.</summary>
internal readonly record struct Innenrelief(int Parallax, bool Pixel, bool NurPom)
{
    public const float Nah = 2.2f, Fern = 4f;
    public bool Stein => Parallax == 8 && !Pixel;
    public bool Verschieben => Stein && !NurPom;

    // Eine starre Auflage überbrückt Vertiefungen. Nur Erhebungen können sie anheben.
    public float Auflagehub(float hoehe, float tiefe, float abstand)
    {
        if (!Verschieben || hoehe <= 0.5f || abstand >= Fern) return 0;
        float t = Math.Clamp((abstand - Nah) / (Fern - Nah), 0, 1);
        return (hoehe - 0.5f) * tiefe * (1 - t * t * (3 - 2 * t));
    }
}

/// <summary>
/// Ein Stoff der neuen Häuser, der innen die Reliefbibliothek bekommt. Seine Bilder im Modell sind verkleinerte Fassungen genau dieser Schicht
/// (deckungsgleich, gemessen 26.12.2026): Lage und Steine bleiben also, dazu kommen Schärfe, Höhe und Verdeckung.
/// </summary>
/// <param name="Schicht">Name der Schicht in <c>materialbibliothek.json</c>.</param>
/// <param name="Ton">Faktoren R, G, B (linear), mit denen die Schicht samt dunklerer Fugen im Mittel so aussieht wie das Bild im Modell.</param>
/// <param name="Oben">Höhe (0 bis 1), ab der ein Stein auf der heutigen Fläche liegt. Alles darunter geht in die Tiefe, nichts darüber hinaus.</param>
/// <param name="AoOben">Verdeckung auf den Steinen: dort dunkelt sie nichts ab.</param>
/// <param name="NormaleMittel">Stärke der Normalkarte ohne Parallax.</param>
/// <param name="NormaleNah">Stärke der Normalkarte, wenn Parallax die Tiefe zeigt.</param>
internal sealed record Reliefstoff(string Schicht, (float R, float G, float B) Ton, float Oben, float AoOben, float NormaleMittel, float NormaleNah)
{
    /// <summary>
    /// So viel tiefer als gemessen wirken die Fugen im Parallax. Nur ein Seheindruck im Shader: Das Netz bleibt, wo es ist, darum darf der Wert über die
    /// Stärke der Bodenplatte hinausgehen. <see cref="Innenflaeche.Hub"/> rechnet ohne ihn.
    /// </summary>
    public float Sehtiefe { get; init; } = 1f;
    /// <summary>So viel dunkler (0 bis 1) ist die Farbe am Grund der Fuge.</summary>
    public float Fuge { get; init; } = 0.35f;
}

internal enum Reliefstufe { Aus, Normal, Parallax }

/// <summary>
/// Was die Stoffe von Wand und Boden gerade zeigen. Alle Räume teilen sich je Regel einen Stoff, darum steht der Stand hier beim Stoff und nicht beim Raum:
/// Sonst behielte ein Raum die Werte, die ein anderer inzwischen gesetzt hat.
/// </summary>
internal sealed class Reliefwerte
{
    private readonly Dictionary<Reliefstoff, (int Schritte, float Normale)> _stand = new();

    /// <summary>Die Werte für diese Stufe; wahr, wenn der Stoff noch andere hat und sie gesetzt werden müssen.</summary>
    public bool Neu(Reliefstoff regel, Reliefstufe stufe, int parallax, out int schritte, out float normale)
    {
        bool tief = stufe == Reliefstufe.Parallax;
        (schritte, normale) = (tief ? parallax : 0, tief ? regel.NormaleNah : regel.NormaleMittel);
        if (_stand.TryGetValue(regel, out var alt) && alt == (schritte, normale)) return false;
        _stand[regel] = (schritte, normale);
        return true;
    }
}

/// <summary>Regeln für Wand und Boden der Schmiede Stufe 1 im Raum (kennt Godot nicht, InnenreliefTests.cs).</summary>
internal static class Innenflaeche
{
    public static readonly Reliefstoff Stein = new("bruchstein", (1.4843f, 1.4364f, 1.3663f), 0.75f, 0.95f, 1.9f, 1.7f) { Fuge = 0.5f };
    // Oben × Tiefe der Schicht (35 mm) = 13,3 mm: Die Fugen bleiben über der Unterseite der 14 mm starken Bodenplatte.
    public static readonly Reliefstoff Pflaster = new("pflaster", (1.6217f, 1.5149f, 1.3796f), 0.38f, 0.66f, 2.8f, 2.6f) { Sehtiefe = 2.4f, Fuge = 0.5f };

    /// <summary>
    /// Nur die Raumhülle, der Boden und die Esse im Raum. „Stufe1“ steht zwar auch im Raummodell, das sind aber die Sockel des Schuppens draußen.
    /// </summary>
    public static Reliefstoff? Stoff(string datei, string knoten, string stoff) => datei != Schmiedmodell.Eins ? null : (knoten, stoff) switch
    {
        ("Raum_Werk" or "Esse", "Schmied_Stein") => Stein,
        ("Ausbau_Raum_Werk", "Pflaster") => Pflaster,
        _ => null,
    };

    /// <param name="boden">Einstellung „Boden“: 0 Niedrig, 1 Mittel, 2 Hoch.</param>
    /// <param name="parallax">Parallax-Schritte: 0, 4 (Hoch) oder 8 (Ultra).</param>
    public static Reliefstufe Stufe(int boden, int parallax, bool pixel, bool alt) =>
        alt || pixel || boden <= 0 ? Reliefstufe.Aus : boden == 1 || parallax <= 0 ? Reliefstufe.Normal : Reliefstufe.Parallax;

    /// <summary>Lage der Oberfläche in Metern, nie über 0. Dieselbe Rechnung wie <c>innen_tiefe</c> in <c>oberflaeche.gdshader</c>.</summary>
    public static float Hub(float hoehe, float oben, float tiefe) => -tiefe * oben * Math.Clamp((oben - hoehe) / oben, 0f, 1f);
}
