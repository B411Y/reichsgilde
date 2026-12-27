using V = System.Numerics.Vector2;
using R = Reichsgilde.Marktflaeche.Rechteck;

namespace Reichsgilde;

// Dieselben Wegmeter für die Stadtansicht und die Fahrprobe ohne Godot.
internal static class Karrenabstand
{
    /// <summary>
    /// KW-12: Die Hofreihe eines Umlandbetriebs, von Wagen zu Wagen 4 m entlang der x-Achse des Modells (<paramref name="modellX"/>), vom Anker
    /// (<paramref name="ankerX"/>, lokal) zur Mitte des Modells hin (Stadtansicht.Umland; dort fahren die Karren ohne Rechtsspur).
    /// </summary>
    internal static V UmlandReihe(V modellX, float ankerX) => V.Normalize(modellX) * (ankerX <= 0 ? 4 : -4);

    /// <summary>Luft (Meter) zwischen zwei Gespannen in der Reihe und beim Folgen (KW-14: 1,5 statt 0,8, in Kurven schwenken die Kästen aus).</summary>
    internal const float KarrenLuft = 1.5f;

    /// <summary>
    /// Länge des Gespanns vor und hinter dem Ursprung des Karrens (Meter, Fahrtrichtung vorn), gemessen aus den Modellen (Karren und Zugtier an den Ankern,
    /// <c>tools/modelle/karren.py</c>, Messung <c>karren_neu_pruefen.py</c>): Großer Pferdekarren 7,25 + 1,22 (hinten bis zum Wimpel; die Ladung3 reicht bis 1,69 m, KW-6 offen; Zugpunkt 6,47 m vor der Hinterachse, Kopf des Pferds 0,78 m vor dem Ring), Pferdekarren 4,75 + 1,75 (Zugpunkt 3,94 m), Handkarren 2,93 (mit Zieher) + 0,88.
    /// </summary>
    internal static (float Vorn, float Hinten) KarrenGespann(string typ) => typ switch
    {
        "Großer Pferdekarren" => (7.25f, 1.22f),
        "Pferdekarren" => (4.75f, 1.75f),
        _ => (2.93f, 0.88f),
    };

    /// <summary>
    /// Folgeregel unterwegs: Wohin darf der Karren (Karrenart <paramref name="typ"/>) höchstens fahren, ohne einem Karren desselben Betriebs
    /// in gleicher Richtung auf demselben Weg näher zu kommen als Gespannlänge vorn + hinten des Vordermanns + Luft? Gibt die Stelle (Meter) zurück, die er
    /// nicht überschreitet (Hinfahrt: nach oben, Rückfahrt: nach unten); <paramref name="ziel"/> bleibt unverändert, wenn keiner im Weg ist.
    /// </summary>
    internal static float KarrenFolgen(float ziel, bool zumMarkt, string typ, IEnumerable<(string Typ, float Meter)> vorleute)
    {
        foreach (var (andereTyp, meter) in vorleute) ziel = KarrenFolgen(ziel, zumMarkt, typ, andereTyp, meter);
        return ziel;
    }

    /// <summary>Dasselbe für einen Vordermann.</summary>
    internal static float KarrenFolgen(float ziel, bool zumMarkt, string typ, string andereTyp, float meter)
    {
        var luecke = KarrenGespann(typ).Vorn + KarrenGespann(andereTyp).Hinten + KarrenLuft;
        return zumMarkt ? Math.Min(ziel, meter - luecke) : Math.Max(ziel, meter + luecke);
    }
}

// Die Markise eines Marktstands für die Karren (Stadtansicht und Fahrprobe ohne Godot).
internal static class Standmarkise
{
    /// <summary>Standform je Stellplatz (Anker_Stand1 = 0): meist Tisch mit Plane, dazwischen offener Bock und Handkarren.</summary>
    internal static readonly string[] Formen = { "Stand_Plane", "Stand_Bock", "Stand_Plane", "Stand_Karren", "Stand_Plane", "Stand_Plane", "Stand_Bock" };

    /// <summary>
    /// Die Form am Stellplatz. Auf dem Platz mit Ringfahrbahn (<paramref name="ring"/>, zwölf Stände) steht überall der Tisch mit Plane, wie auf dem freigegebenen
    /// Bild; der Handkarren passt dort nicht: Mit Deichsel ist er 3,6 m lang, je Stand sind 3,3 m frei.
    /// </summary>
    internal static string Form(int nummer, bool ring = false) => ring ? "Stand_Plane" : Formen[nummer % Formen.Length];

    /// <summary>
    /// Die ganze Hülle des Stands mit Plane, im Grundriss (Modell <c>marktstaende.glb</c>, Knoten <c>Stand_Plane</c>: 3,3 m breit, hinten 1,0 m, vorn 0,7 m,
    /// 2,35 m hoch; zusammen mit dem Tisch samt angelehntem Mühlstein vorn bis 1,0 m). Die Markise ist höher als Kasten, Plane und Pferd: kein Karren fährt
    /// darunter (KW-5). <paramref name="su"/>, <paramref name="sv"/> = Maßstab der Standlage längs und quer; null für Stände ohne Plane.
    /// </summary>
    internal static R? Markise(string form, V mitte, V u, float su, float sv) =>
        form == "Stand_Plane" ? new R(mitte.X, mitte.Y, u.X, u.Y, 1.65f * su, 1.0f * sv) : null;
}

// Brunnen, Marktkreuz und Bänke eines Marktplatzes (KW-8): eine Quelle für Stadtansicht (Passanten und Karren) und die Fahrprobe ohne Godot.
internal static class Marktmoebel
{
    /// <summary>Halbmesser (Meter bei Maßstab 1) des Steinkranzes um den Brunnen in der Platzmitte.</summary>
    internal const float Brunnenradius = 1.0f;
    /// <summary>Marktkreuz: Lage im Platzmodell (<c>tools/modelle/markt.py</c>, ein Anker fehlt) und Halbmesser.</summary>
    internal static readonly V KreuzLokal = new(-10.4f, 10.4f);
    internal const float Kreuzradius = 1.0f;
    /// <summary>Bänke: je zwei Sitzanker (Anker_Sitz1/2, 3/4, …), drei Kreise längs der Bank.</summary>
    internal const float Bankradius = 0.6f;

    /// <summary>
    /// Brunnen, Kreuz und Bänke in Metern der Stadt. <paramref name="welt"/> bildet einen Ort im Platzmodell (x, z) auf die Stadt ab,
    /// <paramref name="sitz"/>(n) ist der Anker <c>Anker_Sitz</c>n in der Stadt oder null.
    /// <paramref name="kreuz"/> = false beim Platz mit Ringfahrbahn: Dort läge das Marktkreuz in der Fahrbahn, er hat keines.
    /// </summary>
    internal static IEnumerable<(V Mitte, float Radius)> Hindernisse(V mitte, float massstab, Func<V, V> welt, Func<int, V?> sitz, bool kreuz = true)
    {
        yield return (mitte, Brunnenradius * massstab);
        if (kreuz) yield return (welt(KreuzLokal), Kreuzradius);
        for (var n = 1; sitz(2 * n - 1) is { } a && sitz(2 * n) is { } b; n++)
        {
            var m = (a + b) / 2;
            var achse = V.Normalize(b - a);
            foreach (var d in new[] { -0.9f, 0f, 0.9f }) yield return (m + achse * d, Bankradius);
        }
    }

    /// <summary>Ein Hindernis als Sperrfläche der Karren: Quadrat um den Kreis.</summary>
    internal static R Sperre(V mitte, float radius) => new(mitte.X, mitte.Y, 1, 0, radius, radius);
}
