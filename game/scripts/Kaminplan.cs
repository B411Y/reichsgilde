namespace Reichsgilde;

/// <summary>
/// Welcher Kamin mit Eisenarm in welcher Wohnstube steht (27.12.2026), ohne Godot: Die Darstellung (<c>Stadtansicht.Kamin.cs</c>) und die Tests
/// lesen dieselben Angaben. Die Lage kommt aus der Stube selbst: Der Anker <c>Feuer_Herd</c> liegt in der Mitte unter dem Kessel auf Höhe des
/// Flammenfußes, <c>Licht_Herd</c> davon zum Raum hin (<c>tools/modelle/kamine/stuben.py</c>).
/// </summary>
public sealed record Kaminplan(string Volk, int Stufe, int Form)
{
    /// <summary>Boden der Stube über dem Haus-Nullpunkt (m); dort stehen Kamin und Arm.</summary>
    public const float Boden = 0.15f;

    /// <summary>So hoch über der Platte beginnt die Flamme, so weit liegen die zwei Flammen quer neben der Mitte, und so groß sind sie.</summary>
    public const float Flammenfuss = 0.03f, Flammenquer = 0.03f, Flammenfaktor = 1.25f;

    /// <summary>Die Zungen jeder der zwei Flammen: so viele, und so weit streuen sie höchstens um ihre Flamme (m; die Glut reicht 0,15 m weit).</summary>
    public const int Flammenzungen = 4;
    public const float Flammenstreuung = 0.09f;
    /// <summary>Der Radius der Feuerart in der Stube (<c>FeuerArt.Radius</c>): Feuer rechnet Radius mal Größe.</summary>
    public const float Flammenradius = Flammenstreuung / Flammenfaktor;

    /// <summary>Höhe einer Zunge der Stube (<c>FeuerArt.Hoehe</c>, mal <see cref="Flammenfaktor"/>).</summary>
    public const float Flammenhoehe = 0.22f;
    /// <summary>So viele Zungenhöhen reicht das Bild der Simulation über den Fuß hinaus (flamme_ruhig.json: (1 − fuss) / flamme_hoehe): höher zeichnet nichts.</summary>
    public const float Flammengipfel = 2.07f;
    /// <summary>Bis zu diesem Schwenkanteil hängt der Kessel noch über den Flammen; erst danach wachsen sie wieder.</summary>
    public const float Freigang = 0.66f;

    /// <summary>Unterkante des Kessels über dem Boden (m), aus <see cref="ArmDatei"/> gemessen.</summary>
    public float Kesselboden => Volk switch { "mensch" => 0.55f, "elb" => 0.54f, "zwerg" => 0.45f, _ => 0.306f };

    /// <summary>Platz zwischen Flammenfuß und Kesselboden (m).</summary>
    public float FreieHoehe => Kesselboden - Plattenhoehe - Flammenfuss;

    /// <summary>
    /// Höhenmaßstab der Flammen samt Funken beim Schwenkanteil <paramref name="anteil"/>: über dem Feuer so niedrig, dass auch die höchste Zunge
    /// 1 cm unter dem Kessel bleibt, ab <see cref="Freigang"/> weich zurück auf das volle Feuer.
    /// </summary>
    public float Flammenstauchung(float anteil)
    {
        var niedrig = (FreieHoehe - 0.01f) / (Flammenhoehe * Flammenfaktor * Flammengipfel);
        var t = Math.Clamp((anteil - Freigang) / (1f - Freigang), 0f, 1f);
        return niedrig + (1f - niedrig) * t * t * (3f - 2f * t);
    }

    /// <summary>Wo die Zunge <paramref name="i"/> von <paramref name="n"/> um die Mitte ihres Feuers steht (x und z; Feuer.ZungenLage rechnet damit, für jedes Feuer).</summary>
    public static (float X, float Z) Zungenlage(int i, int n, float radius)
    {
        if (i == 0 || radius <= 0f) return (0f, 0f);
        var winkel = i * 2.39996f;   // goldener Winkel: gleichmäßig verstreut
        var r = radius * MathF.Sqrt((i + 0.5f) / n);
        return (MathF.Cos(winkel) * r, MathF.Sin(winkel) * r);
    }

    /// <summary>Plan zur Raumdatei („gebaeude/neubau/wohnhaus_&lt;volk&gt;_s&lt;stufe&gt;_g&lt;form&gt;_innen“); null für alles andere (auch Hinterzimmer und Bibliothek).</summary>
    public static Kaminplan? Fuer(string datei)
    {
        var teile = datei[(datei.LastIndexOf('/') + 1)..].Split('_');
        if (teile is not ["wohnhaus", "mensch" or "elb" or "zwerg" or "halbling", ['s', var stufe], ['g', var form], "innen"]) return null;
        return new Kaminplan(teile[1], stufe - '0', form - '0');
    }

    /// <summary>Die acht gespiegelten Stuben (Stufe 1, Grundformen 2 und 3): Kamin und Arm mit x-Maßstab −1.</summary>
    public bool Gespiegelt => Stufe == 1 && Form is 2 or 3;

    /// <summary>Das Haus der Menschen, Stufe 1, Grundform 1: eigener Kamin (hinten bis zur zurückspringenden Wand), Flammen ohne Funken, halbes Herdlicht.</summary>
    public bool Sonderhaus => Volk == "mensch" && Stufe == 1 && Form == 1;

    public string KaminDatei => "innen/kamine/kamin_" + Volk + (Volk != "mensch" ? "" : Sonderhaus ? "_s1_g1" : Stufe == 1 ? "" : "_ab_stufe_2");

    public const string ArmDatei = "innen/kamine/kesselarm";

    public string GlutDatei => "innen/kamine/glut" + Volk switch { "elb" => "_elb", "halbling" => "_halbling", _ => "" };

    /// <summary>Die Knoten der Kamindatei, die in dieser Stube stehen; alle anderen (fremde Hauben und Halsstücke) fallen weg.</summary>
    public string[] KaminTeile
    {
        get
        {
            if (Volk == "mensch")
                return Stufe == 1 ? [Sonderhaus ? "Kamin_Mensch_S1_G1" : "Kamin_Mensch"] : ["Kamin_Mensch_ab_Stufe_2", "Hals_bis_" + Stufe switch { 4 => 285, 5 => 245, _ => 240 }];
            var kamin = "Kamin_" + char.ToUpperInvariant(Volk[0]) + Volk[1..];
            if (Stufe == 1) return [kamin, "Haube_Stufe_1"];
            var hals = Volk switch
            {
                "elb" => Stufe switch { 4 => 270, 5 => 245, _ => 240 },
                "zwerg" => Stufe >= 4 ? 245 : 240,
                _ => Stufe >= 4 ? 210 : 240,
            };
            return [kamin, "Haube_ab_Stufe_2", "Hals_bis_" + hals];
        }
    }

    private string Mehrzahl => Volk switch { "mensch" => "Menschen", "elb" => "Elben", "zwerg" => "Zwerge", _ => "Halblinge" };

    /// <summary>Knoten in <see cref="ArmDatei"/>: Halter und Drehteil dieses Volks.</summary>
    public string Arm => "Kesselarm_" + Mehrzahl;

    /// <summary>Nur dieser Knoten dreht sich (um die Hochachse): 0 = Kessel über dem Feuer.</summary>
    public string Drehteil => "Drehteil_" + Mehrzahl;

    /// <summary>So weit (Grad, um +Y) schwenkt der Arm den Kessel zum Umrühren an den Rand; gespiegelt dreht der Elternknoten die Richtung selbst um.</summary>
    public float Schwenkwinkel => Volk switch { "mensch" => 42.1f, "elb" => 45.5f, "zwerg" => 43.4f, _ => 43.9f };

    /// <summary>Oberkante der Herdplatte über dem Boden (m).</summary>
    public float Plattenhoehe => Volk switch { "zwerg" => 0.27f, "halbling" => 0.12f, _ => 0.35f };
}
