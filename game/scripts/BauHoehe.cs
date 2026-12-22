namespace Reichsgilde;

internal static class BauHoehe
{
    public static float Anteil(long jetzt, long fertig, double dauer) =>
        (float)Math.Clamp(1 - (fertig - jetzt) / Math.Max(1, dauer), 0, 1);

    // Nach dem Dach bleibt ein kurzer Blick auf das ganze Gerüst, dann beginnt der Abbau.
    public const float DachFertig = 0.86f;
    private const float AbbauBeginn = 0.90f;

    // S2-8: Schnitt, Rohbauteile und Staubrampe hängen an diesem Zustand.
    // Ein Umbau wächst nie (das Haus steht ganz), ein Neubau bis das Dach fertig ist.
    public static bool Waechst(bool neubau, float anteil) => neubau && anteil < DachFertig;

    // Wie offen der Rohbau ist: 1 bis 80 %, dann stetig bis 0 am fertigen Dach. Der Innenraum hellt auf, das Fundament versinkt,
    // die waagrechten Flächen kommen zurück; ohne Staub springt bei 86 % nichts.
    public static float Offen(bool neubau, float anteil)
    {
        if (!Waechst(neubau, anteil)) return 0;
        float t = Math.Clamp((anteil - 0.80f) / (DachFertig - 0.80f), 0, 1);
        return 1 - t * t * (3 - 2 * t);
    }

    // Dunkler Boden im Rohbau: Streifen (Mitte, Maße) nur unter dem Haus, mit Abstand zur Wand; nie unter Hof, Zaun oder flachem Anbau.
    // geschoss: Fußboden des ersten Geschosses; niedriger ist es kein Haus. Das Dach steht über die Wand hinaus, darum der Rand.
    public static List<(float X, float Z, float Breite, float Tiefe)> Fundament(BauStaub.Hoehenfeld feld, float breite, float tiefe, float geschoss)
    {
        const float schritt = BauStaub.Hoehenfeld.Zelle, rand = 0.9f;
        var streifen = new List<(float, float, float, float)>();
        int nx = (int)MathF.Ceiling(breite / schritt), nz = (int)MathF.Ceiling(tiefe / schritt);
        for (int k = 0; k < nz; k++)
        {
            float z = -tiefe / 2 + schritt * (k + 0.5f);
            int von = -1;
            for (int i = 0; i <= nx; i++)
            {
                bool haus = i < nx && feld.Tiefste(-breite / 2 + schritt * (i + 0.5f), z, rand) > geschoss + 0.2f;
                if (haus && von < 0) von = i;
                if (haus || von < 0) continue;
                streifen.Add((-breite / 2 + schritt * (von + i) / 2f, z, schritt * (i - von), schritt));
                von = -1;
            }
        }
        return streifen;
    }

    public static float GeruestRest(float anteil) =>
        Math.Clamp((1f - anteil) / (1f - AbbauBeginn), 0f, 1f);

    // Die GLB fassen die Geschosse in einem Netz zusammen. Fußböden aus den
    // Modellmaßen unter tools/modelle (Z_OG, Z_TRAUFE bzw. z_og1 und traufe).
    private static float[] Geschosse(string datei)
    {
        var name = Path.GetFileNameWithoutExtension(datei);
        if (name.Split('_') is ["wohnhaus", var volk, var stufe, _])
            return (volk, stufe) switch
            {
                (_, "s1") => [2.55f],
                (_, "s2" or "s3") => [2.75f, 5.35f],
                ("halbling", "s4" or "s5") => [2.50f, 4.70f],
                ("mensch", "s4") => [3.15f, 5.70f],
                ("elb", "s4") => [3.00f, 5.55f],
                (_, "s4" or "s5") => [2.75f, 5.30f],
                _ => []
            };
        return name switch
        {
            "fachwerkhaus" => [2.80f],
            "buergerhaus" => [3.25f, 5.85f],
            "steinhaus" => [3.60f, 6.40f],
            "schmied" => [3.60f, 6.00f],
            "steinmetz" => [3.50f, 6.10f],
            "tischler" => [3.40f, 5.80f],
            "alchimist" or "parfumeur" => [3.40f, 6.00f],
            "wirt" => [3.30f, 5.90f],
            "dieb" => [3.10f, 5.50f],
            "gardist" => [3.30f, 6.10f],
            "prediger" => [3.30f, 6.60f], // Kapelle, Kirche, Stadtkirche: ein hohes Schiff bis zur Traufe
            "geldleiher" => [3.40f, 6.40f],
            _ => []
        };
    }

    // Hat das Modell eine eigene Geschosstabelle (sonst gelten feste 2,75-m-Lagen)?
    public static bool Bekannt(string datei) => Geschosse(datei).Length > 0;

    // Oberkanten in Metern. Die letzte Arbeitslage reicht wie bisher bis unter den First.
    public static float[] Geruestlagen(string datei, float giebel)
    {
        float oben = giebel * 0.84f;
        var lagen = Geschosse(datei).Where(h => h < oben).ToList();
        if (lagen.Count == 0)
            for (float h = 2.75f; h < oben; h += 2.75f)
                lagen.Add(h);
        lagen.Add(oben);
        return lagen.ToArray();
    }

    public static float GeruestHoehe(float anteil, float giebel, float[] lagen)
    {
        if (anteil >= AbbauBeginn) return lagen[^1] * GeruestRest(anteil);
        // Beim Überschreiten des Fußbodens wachsen zuerst die Pfosten.
        // Maximal vier Prozentpunkte, bei kurzen Lagen höchstens eine halbe Etage.
        float schnitt = Schnitt(anteil, giebel);
        for (int i = 1; i < lagen.Length; i++)
        {
            float unten = lagen[i - 1];
            if (schnitt < unten) return unten;
            float weg = Math.Min(0.04f * (giebel - 0.3f) / DachFertig, (lagen[i] - unten) / 2);
            if (schnitt < unten + weg)
                return unten + (lagen[i] - unten) * ((schnitt - unten) / weg);
        }
        return lagen[^1];
    }

    // Ein Sockel bleibt am ersten Tag stehen. Beim Abbau bleibt das Haus vollständig.
    public static float Schnitt(float anteil, float giebel) =>
        0.3f + Math.Clamp(anteil / DachFertig, 0, 1) * (giebel - 0.3f);
}
