namespace Reichsgilde;

/// <summary>
/// Hautschicht je Bart in Ruheform. Jeder Bart braucht sie (Nutzer, 05.12.2026); <c>BartHautTests</c> prüft jede Form auf jedem Kopf, der sie tragen darf.
/// Alle Köpfe der Völker mit Bart teilen sich die Hautkoordinaten, deshalb passen die gemalten Ansätze des Zwergenkopfs <c>z_m1</c> überall.
/// </summary>
internal static class BartHaut
{
    /// <summary>Gemalte Texturen unter <c>assets/modelle/figuren/baerte/</c> und der Teil davon, den diese Form zeigt (UV links, oben, rechts, unten).</summary>
    internal sealed record Schicht(string Bild, string Lippen, float Links = 0, float Oben = 0, float Rechts = 1, float Unten = 1, float Staerke = 1);

    /// <summary>Feines Haar an der Oberkante der Oberlippe (tools/modelle/bart_oberkante.py), null ohne. Der 41d nimmt dieselbe Datei wie der Kurzbart 9: gleiche Oberlippe.</summary>
    internal static string? Oberkante(string bart) => bart switch
    {
        "kurzbart9" or "zwerg_vollbart_41d" => "kurzbart9_oberkante",
        "bartzopf" or "gabelbart" or "mensch_kurzbart" => bart + "_oberkante",
        _ => null
    };

    /// <summary>Der Kopf, auf dem diese Form gebaut wurde.</summary>
    internal static string Quelle(string kopf, string bart) => bart switch
    {
        "zwergin_kurz" => "zwerg_w1",
        "zwergin_flaum" or "zwergin_lang" or "zwergin_paar" => kopf,
        "halbling_kurzbart" or "halbling_koteletten" => "halbling_m1",
        "kurzbart9" or "zwerg_vollbart_41d" or "bartzopf" or "gabelbart" => "zwerg_m1",
        _ => "mensch_m1"
    };

    internal static Schicht? Fuer(string kopf, string bart)
    {
        const string voll = "z_m1/decal_textur.png", kurz = "z_m1/decal_textur_kurz9.png", lippen = "z_m1/lippenabstand.png";
        return bart switch
        {
            "zwerg_vollbart_41d" => new(voll, lippen),
            "mensch_kurzbart" or "zwergin_kurz" => new(kurz, lippen),
            "schnurrbart" => new($"vorschau/{bart}.png", lippen), // aus den eigenen Strähnen gemalt (tools/modelle/bart_ansatz.py)
            "kurzbart9" or "halbling_koteletten" or "halbling_kurzbart" or "kinnbart" or "mensch_vollbart" or "bartzopf" or "gabelbart" => new($"vorschau/{bart}.png", lippen),
            "zwergin_flaum" => new($"z_{kopf[^2..]}/flaum_haupt.png", $"z_{kopf[^2..]}/lippenabstand.png", Staerke: .76f),
            "zwergin_paar" => new($"z_{kopf[^2..]}/paar_haupt.png", $"z_{kopf[^2..]}/lippenabstand.png", Staerke: .82f),
            "zwergin_lang" => new($"z_{kopf[^2..]}/lang_haupt.png", $"z_{kopf[^2..]}/lippenabstand.png", Staerke: .82f),
            _ => null
        };
    }
}
