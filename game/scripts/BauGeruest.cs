namespace Reichsgilde;

internal enum Holzart { Pfosten, Querbalken, Bohle, Handlauf, Strebe }

// Ein Holz des Baugerüsts ohne Godot-Lage: Oberkante bei voller Länge, Art, Arbeitslage (Stock, 0 = unterste), oberste Lage seines Feldes
// und Höhe des Hauses dahinter (so hoch reicht dort die Staubhülle).
// Traegt: oberste Lage, die im Feld auch ohne Staub steht; beim Pfosten die höhere seiner beiden Felder (0: keine).
internal readonly record struct GeruestHolz(float Oberkante, Holzart Art, int Stock, float Feld, float Haus, float Traegt, float Streuung);

// Welche Hölzer des Gerüsts zu sehen sind. Eine reine Funktion des Bauzustands, damit ein Test sie ohne Szene prüfen kann.
internal static class BauGeruest
{
    // Eine Lage steht nur, wo das Haus dahinter hoch genug ist.
    public static bool LageSteht(float lage, float haus) => lage <= haus - 0.2f;

    // Oberste stehende Lage eines Feldes, höchstens die Lage, mit der das Feld endet.
    public static float Oberste(float[] lagen, float feld, float haus)
    {
        float oben = 0;
        foreach (float lage in lagen)
            if (lage <= feld && LageSteht(lage, haus)) oben = Math.Max(oben, lage);
        return oben;
    }

    // Sichtbare Länge eines Pfostens bzw. die Oberkante eines anderen Holzes; 0: nicht zu sehen.
    // hoehe: so hoch ist das Gerüst insgesamt gewachsen (BauHoehe.GeruestHoehe).
    // deckung: Höhe, bis zu der dichter Staub steht (unendlich ohne Staub). Darunter bleiben Pfostenenden und Geländer verborgen.
    // neubau: Ohne Staub steht jede Lage je Feld ganz oder gar nicht, bei jedem Baufortschritt nach derselben Regel. Darum ändert sich
    // am fertigen Dach (86 %) nichts, weder am Tag noch nachts. Ein Umbau zeigt das Gerüst rundum bis unter den First.
    public static float Laenge(in GeruestHolz holz, float lage, float hoehe, float deckung, bool neubau)
    {
        if (hoehe <= 0) return 0;
        bool staub = !float.IsPositiveInfinity(deckung);
        if (!staub && neubau)
        {
            if (holz.Art != Holzart.Pfosten) return lage <= holz.Traegt && holz.Oberkante <= hoehe + 0.001f ? holz.Oberkante : 0;
            return holz.Traegt > 0 ? Math.Min(hoehe, holz.Traegt + 0.1f) : 0;
        }
        float grenze = Math.Min(hoehe, holz.Feld), dicht = staub ? Math.Min(deckung, holz.Haus + 0.2f) : deckung;
        if (holz.Art == Holzart.Pfosten)
        {
            float ende = Math.Min(grenze, dicht + 0.1f - 0.5f * holz.Streuung);
            return ende < 0.25f ? 0 : ende;
        }
        if (holz.Oberkante > grenze + 0.001f || holz.Oberkante > dicht - 0.4f) return 0;
        return staub && holz.Stock == 0 && holz.Art is Holzart.Handlauf or Holzart.Bohle ? 0 : holz.Oberkante;
    }
}
