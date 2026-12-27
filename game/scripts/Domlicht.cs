using System;

namespace Reichsgilde;

/// <summary>Nur Darstellung. Die Stadt hat Sonnenzeiten und Zeitsprünge bereits in Hell und Fenster eingerechnet.</summary>
internal readonly record struct Domlicht(float Abend, float Nacht, float Schein, float Flammengroesse)
{
    public static Domlicht Bei(float hell, float fenster, bool messe)
    {
        // Das Glas wird zur blauen Stunde kühl, bevor das letzte Himmelslicht schwindet.
        var dunkel = 1f - Math.Clamp(hell, 0f, 1f);
        var abend = Weich(dunkel / 0.62f);
        var nacht = Math.Clamp(fenster, 0f, 1f);
        var schein = Weich((dunkel - 0.04f) / 0.59f);
        if (messe) schein = Math.Max(schein, 0.24f);
        var flamme = messe ? 1f : Weich((dunkel - 0.04f) / 0.19f);
        return new Domlicht(abend, nacht, schein, flamme);
    }

    private static float Weich(float wert)
    {
        var t = Math.Clamp(wert, 0f, 1f);
        return t * t * (3f - 2f * t);
    }

    // In der Simultankirche bleibt der Hauptaltar das schattenwerfende Paar.
    public static bool WirftSchatten(string rolle, bool katholisch, int budget) =>
        budget >= 2 && (rolle == "Ahtnisch" || rolle == (katholisch ? "Altar" : "Abendmahl"))
        || budget >= 6 && rolle is "Seite" or "Chor";

    // Die vorhandene Feueruhr liefert je Licht einen eigenen Wert zwischen 0 und 1.
    public float Kerzenstaerke(float energie, float flackern) => energie * Schein * (0.95f + 0.10f * flackern);
}
