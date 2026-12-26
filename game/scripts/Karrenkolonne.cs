using System.Numerics;

namespace Reichsgilde;

/// <summary>
/// Ein sichtbarer Wagen auf der Straße für <see cref="Karrenkolonne"/>: sein Weg, ob er ihn vorwärts fährt (<paramref name="Vorwaerts"/>) oder vom Ende zum Anfang (die Heimfahrt),
/// und wo sein vorderer Drehpunkt ist (Meter vom Anfang des Weges).
/// </summary>
internal readonly record struct Mitfahrer(string Typ, Vector2[] Weg, float Laenge, bool Vorwaerts, float Meter, string Rang)
{
    /// <summary>Schon gefahrene Meter.</summary>
    public float Gefahren => Vorwaerts ? Meter : Laenge - Meter;
}

/// <summary>
/// Wagen verschiedener Betriebe hintereinander (Darstellung, ohne Godot): Jeder Betrieb hat seinen eigenen Weg, vor und hinter dem Markt laufen sie aber oft auf derselben Straße. Hier
/// wird die Stelle des anderen auf den eigenen Weg übertragen; wer hinten ist, hält Abstand nach den Maßen beider Gespanne. Es wartet immer nur der Hintere auf den
/// Vorderen (bei gleicher Stelle entscheidet der feste Name), darum wartet nie einer im Kreis.
/// </summary>
internal sealed class Karrenkolonne
{
    /// <summary>So nah (Meter) müssen zwei Wege beieinander liegen, um als dieselbe Straße zu gelten.</summary>
    const float Nah = 2f;
    /// <summary>So viele Meter hinter der Gabelung ragt das Heck noch auf die gemeinsame Straße.</summary>
    const float Auslauf = 4f;

    private readonly Dictionary<(Vector2[], bool, Vector2[], bool), (float Anfang, float Ende)> _gemeinsam = new();

    /// <summary>Abstand von Drehpunkt zu Drehpunkt (Meter), den ein Wagen hinter einem anderen hält.</summary>
    internal static float Luecke(string hinten, string vorn) => Karrenblende.HofHeim(hinten) + Karrenblende.HofHin(vorn) + Karrenabstand.KarrenLuft;

    /// <summary>Um eine Ecke fährt eine Querfahrt auf der rechten Spur kürzer als die Wegmitte lang ist: so viel mehr Abstand (Meter) zwischen zwei Stellen seines Weges.</summary>
    static float Kurve(in Mitfahrer ich, float vorn, float abstand)
    {
        if (!ich.Vorwaerts) return 0f;
        var (a, b) = (Kurs(ich, vorn - abstand), Kurs(ich, vorn));
        return 1.2f * MathF.Acos(Math.Clamp(Vector2.Dot(a, b), -1f, 1f));
        static Vector2 Kurs(in Mitfahrer m, float stelle)
        {
            var d = Karrenblende.Verlaengert(m.Weg, stelle + 0.5f, m.Laenge) - Karrenblende.Verlaengert(m.Weg, stelle - 0.5f, m.Laenge);
            return d.LengthSquared() < 1e-6f ? Vector2.UnitX : Vector2.Normalize(d);
        }
    }

    static float Dahinter(in Mitfahrer ich, float dort, string vorn) { var l = Luecke(ich.Typ, vorn); return dort - l - Kurve(ich, dort, l); }

    /// <summary>So viele Meter haben zwei Fahrten vom Start an und vor dem Ziel dieselbe Straße.</summary>
    (float Anfang, float Ende) Gemeinsam(in Mitfahrer a, in Mitfahrer b)
    {
        if (ReferenceEquals(a.Weg, b.Weg) && a.Vorwaerts == b.Vorwaerts) return (float.MaxValue, float.MaxValue);
        var schluessel = (a.Weg, a.Vorwaerts, b.Weg, b.Vorwaerts);
        if (_gemeinsam.TryGetValue(schluessel, out var g)) return g;
        if (_gemeinsam.Count > 1024) _gemeinsam.Clear();
        var kurz = Math.Min(a.Laenge, b.Laenge);
        float anfang = 0, ende = 0;
        while (anfang < kurz && Vector2.Distance(Ort(a, anfang), Ort(b, anfang)) < Nah) anfang += 0.5f;
        while (ende < kurz && Vector2.Distance(Ort(a, a.Laenge - ende), Ort(b, b.Laenge - ende)) < Nah) ende += 0.5f;
        return _gemeinsam[schluessel] = (anfang, ende);
        static Vector2 Ort(in Mitfahrer m, float gefahren) => Karrenblende.Verlaengert(m.Weg, m.Vorwaerts ? gefahren : m.Laenge - gefahren, m.Laenge);
    }

    /// <summary>Wo der andere auf meiner Fahrt ist (gefahrene Meter); null, wenn er nicht in meiner Richtung auf derselben Straße fährt.</summary>
    internal float? Stelle(in Mitfahrer ich, in Mitfahrer er)
    {
        var (anfang, ende) = Gemeinsam(ich, er);
        if (anfang > 1f && er.Gefahren <= anfang + Auslauf) return er.Gefahren;
        var rest = er.Laenge - er.Gefahren;
        return ende > 1f && rest <= ende ? ich.Laenge - rest : null;
    }

    static bool Vor(float er, string seinRang, float ich, string meinRang) => Math.Abs(er - ich) > 0.001f ? er > ich : string.CompareOrdinal(seinRang, meinRang) < 0;

    /// <summary>Weiter (gefahrene Meter) darf der Wagen nicht: hinter den nächsten, der auf derselben Straße vor ihm fährt.</summary>
    public float Grenze(in Mitfahrer ich, IReadOnlyList<Mitfahrer> andere)
    {
        var grenze = float.MaxValue;
        foreach (var er in andere)
            if (Stelle(ich, er) is { } dort && Vor(dort, er.Rang, ich.Gefahren, ich.Rang)) grenze = Math.Min(grenze, Dahinter(ich, dort, er.Typ));
        return grenze;
    }

    /// <summary>
    /// Stellt einen Wagen auf, der gerade nicht zu sehen ist (Spiel geladen, Kamera woanders, er will erst losfahren): an die gewünschte Stelle, wenn dort Platz ist, sonst hinter den, der dort schon steht.
    /// Kleiner als der Anfang der Fahrt heißt: Er wartet noch verborgen.
    /// </summary>
    public float Aufstellen(in Mitfahrer ich, IReadOnlyList<Mitfahrer> andere)
    {
        var stelle = ich.Gefahren;
        for (var weiter = true; weiter;)
        {
            weiter = false;
            foreach (var er in andere)
                if (Stelle(ich, er) is { } dort && Dahinter(ich, dort, er.Typ) is var platz && stelle > platz + 0.01f && Dahinter(ich, stelle, ich.Typ) + Luecke(ich.Typ, ich.Typ) - Luecke(er.Typ, ich.Typ) < dort - 0.01f)
                    (stelle, weiter) = (platz, true);
        }
        return stelle;
    }
}
