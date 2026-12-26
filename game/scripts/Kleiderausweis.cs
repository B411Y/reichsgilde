using System.Text.Json;
using System.Text.Json.Serialization;

namespace Reichsgilde;

/// <summary>
/// Angaben einer Kleiderdatei (Extras des Knotens <c>Oberteil</c>, Schnittstelle „kd-1“) und die Regeln, nach denen sie zum Körper passt. Ohne Godot,
/// damit die Tests dieselben Regeln prüfen, nach denen <see cref="KleiderDatei"/> im Spiel lädt.
/// </summary>
internal sealed record Kleiderausweis(
    [property: JsonPropertyName("fassung")] string Fassung,
    [property: JsonPropertyName("koerper")] string Koerper,
    [property: JsonPropertyName("koerper_pruefsumme")] string Pruefsumme,
    [property: JsonPropertyName("koerper_punkte")] double Punkte)
{
    internal const string Bauart = "kd-1", Oberteil = "Oberteil", Hals = "Hals", Flaeche = "Koerperflaeche_";

    /// <summary>Zahlen je Ecke in CUSTOM0: Weg am Kragen, Zone und zwei für das Stoffmuster.</summary>
    internal const int Kanalbreite = 4;

    private const float Riemenhoehe = .029f;

    internal static Kleiderausweis? Lesen(string json)
    {
        try { return JsonSerializer.Deserialize<Kleiderausweis>(json); }
        catch (JsonException) { return null; }
    }

    /// <summary>Warum die Datei nicht zu diesem Körper gehört, null wenn sie passt.</summary>
    internal static string? Grund(Kleiderausweis? ausweis, IReadOnlyCollection<string> knoten, string koerper, string pruefsumme, int punkte)
    {
        if (ausweis == null) return "Angaben am Knoten Oberteil fehlen";
        if (ausweis.Fassung != Bauart) return $"Fassung {ausweis.Fassung} statt {Bauart}";
        if (ausweis.Koerper != koerper) return $"gehört zu {ausweis.Koerper}";
        if (ausweis.Pruefsumme != pruefsumme || ausweis.Punkte != punkte)
            return $"Prüfsumme {ausweis.Pruefsumme} ({ausweis.Punkte} Punkte), der Körper hat {pruefsumme} ({punkte} Punkte)";
        foreach (string name in new[] { Oberteil, Hals })
            if (!knoten.Contains(name)) return $"Knoten {name} fehlt";
        return null;
    }

    /// <summary>
    /// Warum die Gewichte eines Netzes unbrauchbar sind, null wenn sie passen. Eine kaputte Datei soll hier auffallen und nicht erst als Zugriff
    /// hinter das Ende eines Felds.
    /// </summary>
    internal static string? Gewichtsfehler(int ecken, ReadOnlySpan<int> knochen, ReadOnlySpan<float> gewichte, int bindungen)
    {
        if (ecken <= 0) return "keine Ecken";
        if (gewichte.Length != ecken * 4 && gewichte.Length != ecken * 8) return $"{gewichte.Length} Gewichte für {ecken} Ecken";
        if (knochen.Length != gewichte.Length) return $"{knochen.Length} Knochennummern für {gewichte.Length} Gewichte";
        for (int i = 0; i < knochen.Length; i++)
            if (gewichte[i] != 0 && (knochen[i] < 0 || knochen[i] >= bindungen)) return $"Knochennummer {knochen[i]} bei {bindungen} Bindungen";
        return null;
    }

    /// <summary>Je Name aus <paramref name="ziel"/> sein Platz in <paramref name="quelle"/>. Fehlt einer, steht er in <paramref name="fehlt"/>.</summary>
    internal static int[] Plaetze(IReadOnlyList<string> ziel, IReadOnlyList<string> quelle, out string? fehlt)
    {
        fehlt = null;
        var platz = new int[ziel.Count];
        for (int i = 0; i < platz.Length; i++)
        {
            platz[i] = -1;
            for (int j = 0; j < quelle.Count && platz[i] < 0; j++) if (quelle[j] == ziel[i]) platz[i] = j;
            if (platz[i] < 0) fehlt ??= ziel[i];
        }
        return platz;
    }

    /// <summary>
    /// Plätze der Achselformen in der Datei, in der Folge des Körpers. <see cref="Achselsteuerung"/> merkt sich die Nummern am Körpernetz, darum darf
    /// die Datei nur Formen am Ende weglassen, und die beiden Achselformen nie.
    /// </summary>
    internal static int[] Formen(IReadOnlyList<string> koerper, IReadOnlyList<string> datei, out string? fehlt)
    {
        var platz = Plaetze(koerper, datei, out _);
        int zahl = Array.FindLastIndex(platz, p => p >= 0) + 1, luecke = Array.IndexOf(platz, -1, 0, zahl);
        fehlt = luecke >= 0 ? koerper[luecke] : null;
        foreach (string achsel in new[] { "Achsel_l", "Achsel_r" }) if (!datei.Contains(achsel)) fehlt = achsel;
        return platz[..zahl];
    }

    /// <summary>
    /// Wie weit das Hemd am Bund reicht, als Anteil der Ellipse von Rock und Gürtel (heutiger Bau: 0,974). Über 1 sticht es durch den Gürtel.
    /// Es zählen Ecken, die mindestens zur Hälfte an <c>Stoff_0_0</c> hängen, vom Oberrand des Rocks bis zum unteren Rand des Riemens. Null ohne solche Ecken.
    /// </summary>
    /// <param name="mitte">Mitte der Ellipse am Oberrand des Rocks.</param>
    internal static float Bundweite(IReadOnlyList<System.Numerics.Vector3> orte, Func<int, float> bundgewicht, System.Numerics.Vector3 mitte, float breite, float tiefe)
    {
        float weit = 0;
        for (int i = 0; i < orte.Count; i++)
        {
            var p = orte[i] - mitte;
            if (p.Y > 0 || p.Y < -Riemenhoehe || bundgewicht(i) < .5f) continue;
            weit = Math.Max(weit, new System.Numerics.Vector2(p.X / breite, p.Z / tiefe).Length());
        }
        return weit;
    }

    /// <summary>Nummer der Hautfläche aus dem Materialnamen <c>Koerperflaeche_&lt;n&gt;</c>, sonst −1.</summary>
    internal static int Hautflaeche(string material) =>
        material.StartsWith(Flaeche, StringComparison.Ordinal) && int.TryParse(material.AsSpan(Flaeche.Length), System.Globalization.NumberStyles.None,
            System.Globalization.CultureInfo.InvariantCulture, out int n) ? n : -1;

    /// <summary>CUSTOM0 für Körper ohne Datei: Das Stoffmuster liegt wie bisher auf dem Schnittmaß (UV2).</summary>
    internal static float[] Kanal<T>(ReadOnlySpan<float> weg, ReadOnlySpan<T> schnitt, float zone) where T : unmanaged
    {
        var masse = System.Runtime.InteropServices.MemoryMarshal.Cast<T, float>(schnitt);
        if (masse.Length != weg.Length * 2) throw new ArgumentException("Weg und Schnittmaß haben verschieden viele Ecken");
        var kanal = new float[weg.Length * Kanalbreite];
        for (int i = 0; i < weg.Length; i++)
            (kanal[4 * i], kanal[4 * i + 1], kanal[4 * i + 2], kanal[4 * i + 3]) = (weg[i], zone, masse[2 * i], masse[2 * i + 1]);
        return kanal;
    }
}
