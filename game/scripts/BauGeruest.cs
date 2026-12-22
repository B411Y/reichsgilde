namespace Reichsgilde;

internal enum Holzart { Pfosten, Querbalken, Bohle, Handlauf, Strebe }

// Ein Holz des Baugerüsts ohne Godot-Lage: Oberkante bei voller Länge, Art, Arbeitslage (Stock, 0 = unterste), oberste Lage seines Feldes
// und Höhe des Hauses dahinter (so hoch reicht dort die Staubhülle).
// Traegt: oberste Lage, die im Feld auch ohne Staub steht; beim Pfosten die höhere seiner beiden Felder (0: keine).
// Versatz: wann das Feld beim Auf- und Abbau einer Lage an der Reihe ist (0 zuerst hoch und zuletzt ab, 1 umgekehrt).
internal readonly record struct GeruestHolz(float Oberkante, Holzart Art, int Stock, float Feld, float Haus, float Traegt, float Versatz, float Streuung);

// Ein Feld zwischen zwei Pfosten: oberste Lage nach der Hausmitte, niedrigste Haushöhe dahinter, oberste ohne Staub stehende Lage, Versatz.
internal readonly record struct GeruestFeld(float Ende, float Haus, float Traegt, float Versatz);

// Welche Hölzer des Gerüsts zu sehen sind. Eine reine Funktion des Bauzustands, damit ein Test sie ohne Szene prüfen kann.
internal static class BauGeruest
{
    // Eine Lage steht nur, wo das Haus dahinter hoch genug ist.
    public static bool LageSteht(float lage, float haus) => lage <= haus - 0.2f;

    // Die vier Felder einer Gerüstseite (0 bis 3). hausHoehe: Höhe des Hauses hinter einer Stelle der Seite; je Feld drei Stellen (−1 links, 0 Mitte, 1 rechts).
    // Das Gerüst richtet sich nach der Mitte, die Deckung durch Staub nach der niedrigsten Stelle.
    public static GeruestFeld[] Seite(float[] lagen, int seite, Func<int, int, float> hausHoehe)
    {
        var felder = new GeruestFeld[4];
        for (int f = 0; f < 4; f++)
        {
            float mitte = hausHoehe(f, 0), haus = Math.Min(mitte, Math.Min(hausHoehe(f, -1), hausHoehe(f, 1)));
            float ende = lagen.FirstOrDefault(l => l >= mitte - 0.8f, lagen[^1]);
            felder[f] = new(ende, haus, Oberste(lagen, ende, haus), (seite * 4 + f) * 7 % 16 / 15f);
        }
        return felder;
    }

    // Pfosten p (0 bis 4) steht zwischen den Feldern p − 1 und p und trägt beide.
    public static GeruestHolz Pfosten(GeruestFeld[] felder, int p, float oberkante, float streuung)
    {
        GeruestFeld a = felder[Math.Max(p - 1, 0)], b = felder[Math.Min(p, 3)];
        return new(oberkante, Holzart.Pfosten, 0, Math.Max(a.Ende, b.Ende), Math.Min(a.Haus, b.Haus), Math.Max(a.Traegt, b.Traegt), Math.Min(a.Versatz, b.Versatz), streuung);
    }

    public static GeruestHolz Teil(in GeruestFeld feld, float oberkante, Holzart art, int stock) =>
        new(oberkante, art, stock, feld.Ende, feld.Haus, feld.Traegt, feld.Versatz, 0);

    // Auf- und Abbau einer Lage laufen Feld für Feld: So hoch ist das Gerüst in einem Feld, wenn es insgesamt bis hoehe reicht.
    // An jeder Lage stimmen beide überein.
    public static float FeldHoehe(float[] lagen, float hoehe, float versatz)
    {
        float unten = 0;
        foreach (float oben in lagen)
        {
            if (hoehe <= oben) return unten + (oben - unten) * Math.Clamp((hoehe - unten) / (oben - unten) * 2.5f - 1.5f * versatz, 0, 1);
            unten = oben;
        }
        return hoehe;
    }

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
    public static float Laenge(in GeruestHolz holz, float[] lagen, float hoehe, float deckung, bool neubau)
    {
        if (hoehe <= 0) return 0;
        bool staub = !float.IsPositiveInfinity(deckung);
        if (!staub && neubau)
        {
            hoehe = FeldHoehe(lagen, hoehe, holz.Versatz);
            if (holz.Art != Holzart.Pfosten) return lagen[holz.Stock] <= holz.Traegt && holz.Oberkante <= hoehe + 0.001f ? holz.Oberkante : 0;
            float steht = Math.Min(hoehe, holz.Traegt + 0.1f);
            return holz.Traegt > 0 && steht >= 0.25f ? steht : 0;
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
