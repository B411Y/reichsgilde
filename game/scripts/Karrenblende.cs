using System.Numerics;

namespace Reichsgilde;

/// <summary>Wo das Bild eines Karrens gerade ist: am Hof verborgen, auf der Hinfahrt, am Halt verborgen, auf der Heimfahrt.</summary>
internal enum Karrenphase { Hof, Hin, Halt, Heim }

/// <summary>Die Fahrt eines Karrens im Bild: Zustand, Nummer der gezeigten Fahrt (<see cref="Karrenzug.Fahrt"/>), Stelle auf dem Weg (Meter) und Deckkraft.</summary>
internal readonly record struct Bildfahrt(Karrenphase Phase, int Fahrt, float Meter, float Deckkraft)
{
    /// <summary>Blickt der Wagen zum Markt? Nur auf der Heimfahrt nicht.</summary>
    public bool ZumMarkt => Phase != Karrenphase.Heim;
}

/// <summary>
/// Ein anderer Wagen desselben Betriebs auf demselben Weg für <see cref="Karrenblende.Fahren"/>: seine Fahrt im Bild (<paramref name="Bereich"/>, <paramref name="Linie"/> wie
/// gezeigt), ob der Kern ihn hin- bzw. heimschickt und wo er ihn hat. <paramref name="Da"/> ist falsch, solange er noch nie gezeigt wurde. <paramref name="Tempo"/>:
/// Meter je echter Sekunde. <paramref name="Fremd"/>: Er fährt auf einem anderen Weg (Hafen statt Markt, Sonderfahrt) und zählt nur für die Startsperre am Hof, sein
/// <paramref name="Meter"/> ist dann der Abstand vom Hofanker.
/// </summary>
internal readonly record struct Nachbar(string Typ, Karrenphase Phase, float Meter, float Deckkraft, (float Von, float Bis) Bereich, Vector2[]? Linie,
    bool KernHin, bool KernHeim, float KernMeter, bool Da, float Tempo = 1f, bool Fremd = false);

/// <summary>Weg und Bild für <see cref="Karrenblende.Fahren"/>: gezeigte Bereiche hin und heim, Meter je Bild (<paramref name="Schritt"/>), Meter und Dauer je echter Sekunde.
/// <paramref name="Schranke"/>: Die Klappbrücke ist offen, weiter als bis zu dieser Stelle darf keiner, der noch davor ist.
/// <paramref name="Kolonne"/>: Weiter kommt er in seiner Richtung nicht, weil dort ein Wagen eines anderen Betriebs fährt (<see cref="Karrenkolonne"/>); gilt auch, wenn keiner zusieht.</summary>
internal readonly record struct Fahrbild(Vector2[] Weg, float Laenge, float Spur, float Deichsel, (float Von, float Bis) BereichHin, (float Von, float Bis) BereichHeim,
    float Schritt, float Tempo, float Sekunden, bool Pause, float? Schranke = null, float? Kolonne = null);

/// <summary>Neuer Stand, sein gezeigter Bereich, ob der Wagen zu sehen sein soll und ob das Gespann neu aufzustellen ist (er war verborgen).</summary>
internal readonly record struct Bildschrittergebnis(Bildfahrt Fahrt, (float Von, float Bis) Bereich, bool Soll, bool Anfang);

/// <summary>
/// Karren blenden am Ziel aus und am Start ein (Nutzer, 22.12.2026: „Die Wagen fahren bis zum Gebäude, dann Ausblendung. Wenn sie wieder losfahren,
/// Einblendung, eine Art Spawning, dann fahren sie los zum Ziel.“). Der Wagen fährt nur vorwärts den Weg entlang: hin bis zum Halt bzw. Hafen, zurück bis vor
/// das eigene Gebäude. Kein Wenden, kein Rangieren, kein Rückwärtsfahren. Reine Darstellung, ohne Godot, damit die Tests dieselben Regeln prüfen wie das Spiel
/// (<c>Stadtansicht.Karren.cs</c>); der Kern merkt davon nichts.
/// <para>
/// „Meter“ ist die Stelle des vorderen Drehpunkts (Achse bzw. Reibnagel des Drehschemels) auf dem Weg, vom Hof aus gezählt. Am Hof beginnt die Hinfahrt mit dem
/// Heck am Anker des Hauses (<see cref="HofHin"/>), die Heimfahrt endet mit dem Kopf des Zugtiers dort (<see cref="HofHeim"/>); am Markt hält
/// jeder Wagen so, dass der Kopf seines Gespanns am Ende des Weges steht (<see cref="Halt"/>).
/// </para>
/// </summary>
internal static class Karrenblende
{
    /// <summary>So lange (echte Sekunden) dauert das Aus- bzw. Einblenden.</summary>
    internal const float Dauer = 1f;

    /// <summary>So lange (Sekunden) wartet eine Sonderfahrt, deren Ziel der Kern schon erreicht hat, verborgen auf einen freien Start; danach gilt der Kern.</summary>
    internal const float SonderGeduld = 20f;

    /// <summary>Auf so vielen Metern ab dem Hof schwenkt der Zugpunkt von der Wegmitte auf die rechte Spur.</summary>
    internal const float Einschwenken = 6f;

    const float Rand = 0.01f;

    /// <summary>Schneller als so viele Meter je Sekunde bewegt sich bei Tempo 1 kein Wagen; mehr ist ein Sprung.</summary>
    internal const float MaxTempo = 12f;

    /// <summary>Ist diese Ortsänderung eines Rades (Meter in einem Bild) ein Sprung (Abgleich mit dem Kern) und kein Rollen? Bei schnellem Spieltempo rollt es entsprechend weiter.</summary>
    internal static bool RadSprung(float meter, float delta, float tempo) => Math.Abs(meter) > MaxTempo * Math.Max(tempo, 1f) * Math.Max(delta, 1f / 60f);

    /// <summary>Die Karrenarten.</summary>
    internal static readonly string[] Typen = ["Handkarren", "Pferdekarren", "Großer Pferdekarren"];

    /// <summary>Radstand der Karrenart (Meter, Reibnagel bis Hinterachse; Einachser 0), wie <c>karren.py</c>.</summary>
    internal static float Radstand(string typ) => typ == "Großer Pferdekarren" ? 2.2f : 0f;

    /// <summary>Meter, ab dem der Wagen auf der Hinfahrt zu sehen ist: das Heck steht am Hof (Anker vor dem Haus), nicht im Haus.</summary>
    internal static float HofHin(string typ) => Karrenabstand.KarrenGespann(typ).Hinten + Radstand(typ);

    /// <summary>Meter, an dem die Heimfahrt endet: der Kopf des Zugtiers (bzw. der Zieher) erreicht den Hof.</summary>
    internal static float HofHeim(string typ) => Karrenabstand.KarrenGespann(typ).Vorn - Radstand(typ);

    /// <summary>
    /// Die Halte am Ende des Weges (Markt oder Hafen), je Wagen: jeder mit dem Kopf am Ende des Weges (KW-16, Nutzer 22.12.2026: „die sollen nicht schon vorher
    /// verschwinden, die sollen bis zum Haus fahren und dort dann verschwinden“). Sie kommen nacheinander dran: Der nächste rückt vor, sobald der Vordermann
    /// ausgeblendet ist (<see cref="Karrenphase.Halt"/>). Nie vor dem Hof.
    /// </summary>
    internal static float Halt(string typ, float laenge) => Math.Max(0f, laenge - HofHeim(typ));

    /// <summary>Breite des Gespanns (Meter, Kasten bzw. Pferde), wie die Umrisse der Fahrprobe.</summary>
    internal static float Breite(string typ) => typ switch { "Handkarren" => 1.6f, "Großer Pferdekarren" => 2.4f, _ => 2.2f };

    /// <summary>Kopf des Zugtiers bzw. Zieher vor dem Zugpunkt (Meter).</summary>
    internal static float Kopf(string typ, float deichsel) => Math.Max(0f, HofHeim(typ) - deichsel);

    /// <summary>Mittellinie eines Gespanns: Heck, Hinterachse, vorderer Drehpunkt, Kopf (für <see cref="Nachbar.Linie"/>).</summary>
    internal static Vector2[] Linie(string typ, Vector2 hinten, Vector2 wagen, Vector2 vorne, Vector2 zug, Vector2 kurs, float deichsel) =>
        [hinten - wagen * Karrenabstand.KarrenGespann(typ).Hinten, hinten, vorne, zug + kurs * Kopf(typ, deichsel)];

    /// <summary>
    /// Folgeregel nach der Lage, zusätzlich zu der nach dem Weg (<see cref="Karrenabstand.KarrenFolgen"/>): In Kurven schneidet der Vordermann die Ecke (Schleppkurve),
    /// und an der Hofausfahrt schwenkt er noch, wenn der nächste einblendet. Dann bleibt der Folgende weiter zurück, bis seine Mittellinie (gerade hinter dem
    /// Zugpunkt angenommen) die des Vordermanns um beide halben Breiten und Luft verfehlt. Nur vorwärts: der Wagen hält dann an, er setzt nicht zurück.
    /// </summary>
    static float FolgenNachLage(Vector2[] weg, float laenge, float stelle, bool zumMarkt, string typ, float deichsel, float spur, string andererTyp, Vector2[] linie)
    {
        var lang = deichsel + Radstand(typ) + Karrenabstand.KarrenGespann(typ).Hinten;
        var luft = Breite(andererTyp) / 2 + Breite(typ) / 2 + 0.3f;
        for (var n = 0; n < 200; n++)
        {
            var (z, k) = Zugpunkt(weg, laenge, stelle, zumMarkt, deichsel, spur);
            if (Abstand(z + k * Kopf(typ, deichsel), z - k * lang, Breite(typ) / 2, linie, Breite(andererTyp) / 2) >= luft) break;
            stelle -= (zumMarkt ? 1f : -1f) * 0.1f;
        }
        return stelle;
    }

    // Kleinster Abstand zweier Mittellinien, deren Enden um die halbe Breite eingezogen sind (so liegen sie wie Kapseln im Umriss): Punkte alle 0,25 m gegen die Strecken
    static float Abstand(Vector2 kopf, Vector2 heck, float rand, Vector2[] linie, float randLinie)
    {
        var (a, b) = Einziehen(heck, kopf, rand);
        var (anfang, _) = Einziehen(linie[0], linie[1], randLinie);
        var (_, ende) = Einziehen(linie[^2], linie[^1], randLinie);
        var best = float.MaxValue;
        var l = Vector2.Distance(a, b);
        var n = (int)MathF.Ceiling(l / 0.25f);
        for (var k = 0; k <= n; k++)
        {
            var p = l > 0 ? Vector2.Lerp(a, b, Math.Min(1f, k * 0.25f / l)) : a;
            for (var i = 0; i + 1 < linie.Length; i++)
                best = Math.Min(best, Strecke(p, i == 0 ? anfang : linie[i], i + 2 == linie.Length ? ende : linie[i + 1]));
        }
        return best;
    }

    static (Vector2, Vector2) Einziehen(Vector2 a, Vector2 b, float rand)
    {
        var l = Vector2.Distance(a, b);
        if (l <= 2 * rand) { var m = (a + b) / 2; return (m, m); }
        var r = (b - a) / l * rand;
        return (a + r, b - r);
    }

    static float Strecke(Vector2 p, Vector2 a, Vector2 b)
    {
        var d = b - a;
        var t = d.LengthSquared() < 1e-8f ? 0f : Math.Clamp(Vector2.Dot(p - a, d) / d.LengthSquared(), 0f, 1f);
        return Vector2.Distance(p, a + d * t);
    }

    /// <summary>
    /// Der gezeigte Bereich (Meter) einer Fahrt: vom Hof bis zum Halt. Die engen Ecken am Hof sind im Weg schon durch einen Bogen bis an den Anker ersetzt
    /// (<see cref="Wegbogen.Hofbogen"/>, KW-16c), darum beginnt die Hinfahrt mit dem Heck und endet die Heimfahrt mit dem Kopf am Anker. Nur wo für den Bogen kein Platz ist
    /// und die scharfe Ecke stehen blieb, beginnt bzw. endet die Fahrt im Bild hinter ihr: Dort schwenkte das Gespann sonst aus dem Stand, und die Deichsel zöge die Achse
    /// quer. Auf sehr kurzen Wegen enger, damit der Wagen wenigstens 2 m zu sehen ist; ist auch dort kein gerades Stück, bleibt diese Fahrt ganz verborgen (Bereich leer).
    /// </summary>
    internal static (float Von, float Bis) Bereich(Vector2[] weg, float laenge, string typ, bool zumMarkt, float halt, float deichsel)
    {
        var von = zumMarkt ? HofHin(typ) : HofHeim(typ);
        var fenster = deichsel + Radstand(typ) + 4f;
        // Geprüft wird der Weg, den das Zugtier im Bild noch läuft: Es geht eine Deichsel vor dem Drehpunkt (hin weiter zum Markt, heim näher am Hof), eine Ecke
        // dahinter durchfährt es nicht mehr. Schlägt das Tier dort ein, schlüge der Knick an und die Deichsel zöge die Achse quer; dann beginnt bzw. endet die Fahrt
        // im Bild erst hinter der Ecke. Das Fenster endet, wo das Tier zuletzt im Bild läuft (eine Ecke am Halt verbirgt nichts).
        float Anfang(float m) => m + (zumMarkt ? deichsel : -deichsel) - 1f;
        var ende = zumMarkt ? halt + deichsel : halt - deichsel;
        bool Krumm(float m) => Knick(weg, laenge, Anfang(m), Math.Min(fenster + 1f, ende - Anfang(m))) > 25f;
        while (von < halt - 2f && Krumm(von)) von += 0.5f;
        // Kurzer Weg ohne gerades Stück (Versatz oder Ecke gleich am Hof bis kurz vor den Halt): diese Fahrt bleibt ganz verborgen, statt quer zu schieben
        var anfang = Math.Max(0f, Math.Min(von, halt - 2f));
        if (Krumm(anfang)) return (halt, halt);
        return (anfang, halt);
    }

    /// <summary>
    /// Beginn einer Fahrt von einem Handelsort zum anderen (Markt und Hafen): Der Wagen erscheint gerade gestreckt. Liegt hinter ihm eine scharfe Ecke, stünde das Heck
    /// daneben, in Deutz im Nachbarhaus (24.12.2026); dann beginnt er erst, wo er ganz auf dem geraden Stück steht. Findet sich keins, bleibt der Beginn.
    /// </summary>
    internal static (float Von, float Bis) Gestreckt(Vector2[] weg, float laenge, string typ, (float Von, float Bis) bereich, float deichsel)
    {
        for (var von = bereich.Von; von < bereich.Bis - 2f; von += 0.5f)
            if (Knick(weg, laenge, von - HofHin(typ), HofHin(typ) + deichsel) <= 25f) return (von, bereich.Bis);
        return bereich;
    }

    // Schärfste Stelle des Weges zwischen meter und meter + fenster: größte Richtungsänderung (Grad) auf 2 m Weg. Ausgeholte Bögen (9 m, rund 13 Grad) zählen nicht,
    // scharfe Ecken und Versätze schon (über 25 Grad, Halbmesser unter etwa 4,6 m)
    static float Knick(Vector2[] weg, float laenge, float meter, float fenster)
    {
        Vector2 Richtung(float m) => Verlaengert(weg, m + 0.3f, laenge) - Verlaengert(weg, m - 0.3f, laenge);
        var best = 0f;
        for (var m = meter; m <= meter + Math.Max(0f, fenster - 2f); m += 0.5f) // auch ein kurzes Fenster wird einmal gemessen
        {
            var (a, b) = (Richtung(m), Richtung(m + 2f));
            if (a.LengthSquared() < 1e-8f || b.LengthSquared() < 1e-8f) continue;
            var cos = Math.Clamp(Vector2.Dot(Vector2.Normalize(a), Vector2.Normalize(b)), -1f, 1f);
            best = Math.Max(best, MathF.Acos(cos) * 180f / MathF.PI);
        }
        return best;
    }

    /// <summary>Soll der Wagen zu sehen sein? Nur unterwegs, nicht am Start (noch im Hof bzw. am Halt) und nicht am Ziel.</summary>
    internal static bool Soll(float meter, (float Von, float Bis) bereich) => meter > bereich.Von + Rand && meter < bereich.Bis - Rand;

    /// <summary>Tempo (m/s) nach einem Wechsel der Spielgeschwindigkeit: Der Kern rechnet einen verkauften Wagen nicht mehr, sein letztes Tempo gilt sonst weiter.</summary>
    internal static float TempoNach(float tempo, double taktVorher, double taktJetzt) =>
        taktVorher > 0 && taktJetzt > 0 ? (float)(tempo * taktJetzt / taktVorher) : tempo;

    /// <summary>
    /// Ein verkaufter Wagen (im Kern schon fort, im Bild noch unterwegs) fährt seine Fahrt zu Ende, solange der Weg frei ist. Liefe er mit diesem Bild auf einen sichtbaren
    /// Vordermann auf oder käme er über die Schranke der offenen Klappbrücke, bleibt er stehen und blendet dort aus (<c>Weiter</c> falsch), statt hindurchzufahren.
    /// </summary>
    /// <param name="reihe">Die Wagen auf demselben Weg, verkaufte wie eigene.</param>
    internal static (float Meter, bool Weiter) Abschied(float meter, string typ, bool hin, (float Von, float Bis) bereich, Vector2[] weg, float laenge, float deichsel, float spur,
        float schritt, IReadOnlyList<Nachbar> reihe, float? schranke)
    {
        var dann = Vorwaerts(meter, hin ? bereich.Bis : bereich.Von, schritt, hin);
        bool Zuweit(float grenze) => hin ? dann > grenze + Rand : dann < grenze - Rand;
        if (schranke is { } s && (hin ? meter <= s && dann > s : meter >= s && dann < s)) return (meter, false); // ohne Rand: wer 1 cm darüber steht, gälte im nächsten Bild als schon hinüber
        foreach (var n in reihe)
        {
            if (n.Fremd || n.Deckkraft <= 0f || n.Phase != (hin ? Karrenphase.Hin : Karrenphase.Heim)) continue;
            if (!Vorne(0, meter - (hin ? 0f : Halt(typ, laenge)), 0, n.Meter - (hin ? 0f : Halt(n.Typ, laenge)), hin)) continue;
            if (Zuweit(Karrenabstand.KarrenFolgen(hin ? float.MaxValue : float.MinValue, hin, typ, n.Typ, n.Meter))) return (meter, false);
            if (n.Linie is { Length: >= 2 } linie && Zuweit(FolgenNachLage(weg, laenge, dann, hin, typ, deichsel, spur, n.Typ, linie))) return (meter, false);
        }
        return (dann, true);
    }

    /// <summary>Deckkraft nach einem Bild von <paramref name="sekunden"/>: gleichmäßig in <see cref="Dauer"/> zum Soll; <paramref name="sofort"/> (außerhalb des Bildes) gleich dorthin.</summary>
    internal static float Schritt(float deckkraft, bool soll, float sekunden, bool sofort) =>
        sofort ? (soll ? 1f : 0f) : Math.Clamp(deckkraft + (soll ? 1f : -1f) * sekunden / Dauer, 0f, 1f);

    /// <summary>
    /// Stelle eines Wagens im Bild nach einem Bild der Fahrt: höchstens <paramref name="schritt"/> Meter auf das <paramref name="ziel"/> zu und nur vorwärts. Er springt nie, auch
    /// wenn der Kern weit voraus ist (er wartete auf den Vordermann); liegt das Ziel hinter ihm, bleibt er stehen.
    /// </summary>
    internal static float Vorwaerts(float vorher, float ziel, float schritt, bool zumMarkt) =>
        zumMarkt ? Math.Max(vorher, Math.Min(ziel, vorher + schritt)) : Math.Min(vorher, Math.Max(ziel, vorher - schritt));

    /// <summary>
    /// Ein Bild der Blende: Gleich ganz da (oder weg) ist ein Wagen nur beim ersten Setzen (<paramref name="neu"/>) und solange er weder vorher noch jetzt im Bild ist.
    /// Springt er von außerhalb ins Bild (<paramref name="sprung"/> Meter weiter, als er in diesem Bild fahren konnte: Er wartete unbeobachtet, und der Kern war weiter),
    /// blendet er dort von 0 an ein, statt mit einem Schlag dazustehen. Rollt er herein, bleibt er, wie er ist.
    /// </summary>
    internal static float Bildschritt(float deckkraft, bool soll, float sekunden, bool neu, bool vorherImBild, bool jetztImBild, float sprung) =>
        neu || !vorherImBild && !jetztImBild ? Schritt(deckkraft, soll, sekunden, true)
        : Schritt(!vorherImBild && sprung > SprungAb ? 0f : deckkraft, soll, sekunden, false);

    /// <summary>Ab so vielen Metern über die Fahrt eines Bildes hinaus gilt ein Ortswechsel als Sprung (<see cref="Bildschritt"/>).</summary>
    internal const float SprungAb = 1f;

    /// <summary>
    /// Fährt Wagen <paramref name="er"/> (bei <paramref name="seinMeter"/>) vor Wagen <paramref name="ich"/>? Hin der weiter vorn, zurück der näher am Hof. Bei
    /// gleicher Stelle (beide noch am Start) zählt die Nummer: hin fährt die höchste zuerst, zurück die niedrigste. Zurück zählt der Weg ab dem eigenen Halt
    /// (Meter minus Halt), denn die Halte verschiedener Karrenarten liegen um die Gespannlänge auseinander.
    /// So blenden sie am selben Startpunkt nacheinander ein, nie zwei übereinander.
    /// </summary>
    internal static bool Vorne(int ich, float meinMeter, int er, float seinMeter, bool zumMarkt)
    {
        if (Math.Abs(seinMeter - meinMeter) <= 0.001f) return zumMarkt ? er > ich : er < ich;
        return zumMarkt ? seinMeter > meinMeter : seinMeter < meinMeter;
    }

    /// <summary>Wo der Kern den Wagen in diesem Augenblick hat, als Zustand des Bildes (beim ersten Setzen und wenn keiner hinsieht).</summary>
    internal static Karrenphase PhaseVon(Etappe etappe) => etappe switch
    {
        Etappe.Hin => Karrenphase.Hin,
        Etappe.Markt => Karrenphase.Halt,
        Etappe.Zurueck => Karrenphase.Heim,
        _ => Karrenphase.Hof,
    };

    /// <summary>
    /// Ein Bild der Fahrt eines Wagens (KW-14, KW-16): die ganze Entscheidung, die Spiel und Tests gemeinsam nutzen. Das Bild läuft dem Zug (<see cref="Karrenzug"/>)
    /// hinterher und zeigt jede Fahrt ganz: am Hof verborgen, hin (einblenden, fahren, am Halt ausblenden), am Halt verborgen, heim, am Hof verborgen. Ob eine neue Fahrt
    /// beginnt, sagt allein die Nummer der Fahrt (<see cref="Karrenzug.Fahrt"/>), nie der Ort: So fährt keiner, der schon angekommen ist, ein zweites Mal los, weil die
    /// Folgeregel ihn zurückhält, und keine Heimfahrt fällt aus, weil der Zug schon daheim ist. Der Wagen springt im Bild nie und setzt nie zurück.
    /// <para>
    /// Wer losfährt, wartet verborgen: heim, bis der Vordermann ganz eingeblendet ist und kein Ankommender mehr am Halt steht oder gleich dort ist; hin, bis kein
    /// Heimkehrer mehr am Hof steht. Fahrende warten nur auf Fahrende vor ihnen, darum wartet nie einer im Kreis.
    /// </para>
    /// </summary>
    /// <param name="alt">Stand nach dem letzten Bild.</param>
    /// <param name="zug">Der Zug des Wagens, schon um dieses Bild weitergefahren.</param>
    /// <param name="zugMeter">Stelle des Zuges auf dem Weg (Meter vom Hof).</param>
    /// <param name="ich">Nummer des Wagens in <paramref name="reihe"/>.</param>
    /// <param name="reihe">Die Wagen des Betriebs auf demselben Weg; null, wer nicht dazugehört (Sonderfahrt, anderes Ziel). Der eigene Eintrag zählt nicht.</param>
    /// <param name="neu">Zum ersten Mal gezeigt: gleich an Ort und Stelle.</param>
    /// <param name="abgeglichen">Der Zug wurde in diesem Bild auf den Kern gesetzt (keiner sieht hin); das Bild folgt ihm.</param>
    /// <param name="imBildJetzt">Liegt der Wagen, wie er steht, im sichtbaren Ausschnitt?</param>
    /// <param name="imBild">Liegt diese Stelle des Weges im sichtbaren Ausschnitt?</param>
    internal static Bildschrittergebnis Fahren(Bildfahrt alt, Karrenzug zug, float zugMeter, string typ, int ich, IReadOnlyList<Nachbar?> reihe, in Fahrbild bild,
        bool neu, bool abgeglichen, bool imBildJetzt, Func<float, bool> imBild)
    {
        var laenge = bild.Laenge;
        var halt = Halt(typ, laenge);
        var setzen = neu || abgeglichen;
        var (phase, fahrt, vorher) = (alt.Phase, alt.Fahrt, alt.Meter);
        var begonnen = false;
        if (setzen)
        {
            begonnen = PhaseVon(zug.Etappe) != phase;
            (phase, fahrt) = (PhaseVon(zug.Etappe), zug.Fahrt);
        }
        else if (phase == Karrenphase.Hof && zug.Fahrt > fahrt) (phase, fahrt, vorher, begonnen) = (Karrenphase.Hin, zug.Fahrt, 0f, true);
        else if (phase == Karrenphase.Halt && (zug.Fahrt > fahrt || zug.Etappe is Etappe.Zurueck or Etappe.Hof)) (phase, vorher, begonnen) = (Karrenphase.Heim, halt, true);
        if (phase is Karrenphase.Hof or Karrenphase.Halt)
            return new(new(phase, fahrt, phase == Karrenphase.Hof ? 0f : halt, 0f), bild.BereichHin, false, true);

        var hin = phase == Karrenphase.Hin;
        var bereich = hin ? bild.BereichHin : bild.BereichHeim;
        // Ist der Zug schon weiter als diese Fahrt, fährt das Bild sie zu Ende
        var dieselbe = zug.Fahrt == fahrt && zug.Etappe == (hin ? Etappe.Hin : Etappe.Zurueck);
        var wunsch = Math.Min(dieselbe ? zugMeter : hin ? halt : 0f, halt);
        if (setzen && begonnen) vorher = wunsch; // die alte Stelle gehört zu einer anderen Fahrt
        var amStart = !setzen && alt.Deckkraft <= 0f && (hin ? vorher <= bereich.Von + Rand : vorher >= bereich.Bis - 2 * Rand);
        var wartet = false;
        var stelle = neu ? Aufstellen(ich, wunsch, typ, hin, reihe, bild.Laenge) : wunsch;
        var gefolgt = false;
        for (var i = 0; i < reihe.Count; i++)
        {
            if (i == ich || reihe[i] is not { Da: true } n) continue;
            // Platz am Start: zwei Köpfe voreinander, Luft und das Stück, das beide während des Einblendens noch fahren
            var platz = HofHeim(typ) + HofHeim(n.Typ) + Karrenabstand.KarrenLuft + (bild.Tempo + n.Tempo) * Dauer;
            if (n.Fremd)
            {
                wartet |= amStart && hin && n.Deckkraft > 0f && n.Meter - bereich.Von < platz; // anderes Ziel, aber derselbe Hofanker
                continue;
            }
            if (IstVordermann(n, i, out var meter))
            {
                if (!neu) stelle = Karrenabstand.KarrenFolgen(stelle, hin, typ, n.Typ, meter);
                gefolgt |= n.Deckkraft > 0f && n.Linie is { Length: >= 2 };
                if (!hin && n.Deckkraft < 1f) wartet = true; // nacheinander vom Halt
            }
            if (!amStart) continue;
            wartet |= hin
                ? n.Phase == Karrenphase.Heim && n.Deckkraft > 0f && n.Meter - bereich.Von < platz
                : n.Phase == Karrenphase.Hin && n.Deckkraft > 0f && (n.KernHeim || halt - n.Meter < platz) // er kommt erst noch an; die Reihenfolge heim bleibt 0, 1, 2
                  || n.Phase == Karrenphase.Halt && n.KernHeim && i < ich;
        }
        if (gefolgt && !setzen) // nach der Lage nur, wenn einer hinsieht
            for (var i = 0; i < reihe.Count; i++)
                if (i != ich && reihe[i] is { Da: true, Fremd: false, Deckkraft: > 0f, Linie: { Length: >= 2 } linie } n && IstVordermann(n, i, out _))
                    stelle = FolgenNachLage(bild.Weg, bild.Laenge, stelle, hin, typ, bild.Deichsel, bild.Spur, n.Typ, linie);

        bool IstVordermann(in Nachbar n, int i, out float meter)
        {
            meter = n.Phase == phase ? n.Meter : 0f;
            // Hin zählt auch, wen der Kern schon losgeschickt hat und das Bild erst nach diesem Wagen rechnet: So fährt die höchste Nummer zuerst (2, 1, 0)
            if (n.Phase != phase && !(hin && n.Phase == Karrenphase.Hof && n.KernHin)) return false;
            if (n.Phase == phase && Leer(n.Bereich)) return false; // seine Fahrt ist nicht zu sehen: Er hält keinen auf
            return Vorne(ich, vorher - (hin ? 0f : halt), i, meter - (hin ? 0f : Halt(n.Typ, laenge)), hin);
        }
        // Die Klappbrücke ist offen: Wer noch vor der Schranke ist, bleibt dort, auch wenn der Kern (dem das Bild nachhängt) längst drüben ist
        if (bild.Schranke is { } schranke && !setzen && (hin ? vorher <= schranke : vorher >= schranke)) stelle = hin ? Math.Min(stelle, schranke) : Math.Max(stelle, schranke);
        // Ein Wagen eines anderen Betriebs fährt vor ihm: dahinter bleiben, aber nie zurücksetzen
        if (bild.Kolonne is { } kolonne)
            stelle = hin ? Math.Min(stelle, setzen ? kolonne : Math.Max(kolonne, vorher)) : Math.Max(stelle, setzen ? kolonne : Math.Min(kolonne, vorher));
        stelle = Math.Clamp(stelle, 0f, hin ? bild.Laenge : halt); // heim warten alle am Halt, nicht dahinter
        if (amStart && wartet) stelle = hin ? Math.Min(stelle, bereich.Von) : halt;
        if (bild.Pause && alt.Deckkraft <= 0f && !setzen) stelle = vorher; // in der Pause fährt keiner los; wer gerade blendet, blendet zu Ende
        // Umland (beide Richtungen auf derselben Spur): Wer unterwegs erst sichtbar wird (Spiel geladen), bleibt verborgen, solange ein Entgegenkommender an seiner Stelle steht
        var verdeckt = false;
        if (alt.Deckkraft <= 0f && !amStart && bild.Spur < GetrennteSpur)
            for (var i = 0; i < reihe.Count && !verdeckt; i++)
                if (i != ich && reihe[i] is { Da: true, Fremd: false, Deckkraft: > 0f } n && n.Phase == (hin ? Karrenphase.Heim : Karrenphase.Hin))
                {
                    var voraus = hin ? n.Meter - stelle : stelle - n.Meter; // kleiner 0: schon aneinander vorbei
                    verdeckt = voraus < HofHeim(typ) + HofHeim(n.Typ) + Karrenabstand.KarrenLuft + (bild.Tempo + n.Tempo) * Dauer
                               && voraus > -(HofHin(typ) + HofHin(n.Typ) + Karrenabstand.KarrenLuft);
                }
        // Unbeobachtet (weder er noch sein Ziel im Bild): gleich dort. Am Start: nur an den Anfang seines Stücks, auch wenn der Zug weit voraus ist. Sonst im Tempo der Fahrt.
        // Am Start höchstens bis zur Mitte des Stücks: So ist auch bei großen Schritten (hohes Tempo, langes Bild) jede Fahrt mindestens ein Bild lang da
        var los = Losfahren(bild.Schritt, bereich);
        var jetzt = setzen || !imBildJetzt && !imBild(stelle) ? stelle
            : amStart ? (hin ? Math.Min(stelle, bereich.Von + los) : Math.Max(stelle, bereich.Bis - los))
            : alt.Deckkraft <= 0f ? stelle : Vorwaerts(vorher, stelle, bild.Schritt, hin);
        var soll = bild.Laenge > 0.01f && bild.Weg.Length > 1 && !verdeckt && Soll(jetzt, bereich);
        // Wartete er außerhalb des Bildes und steht jetzt mit einem Sprung darin, blendet er dort ein (Bildschritt)
        var imBildDann = imBildJetzt || soll && imBild(jetzt);
        var sprung = begonnen ? float.MaxValue : Math.Abs(jetzt - vorher) - bild.Schritt;
        var anfang = neu || begonnen || alt.Deckkraft <= 0f || !imBildJetzt && imBildDann && sprung > SprungAb;
        var deckkraft = Bildschritt(alt.Deckkraft, soll, bild.Sekunden, neu, imBildJetzt, imBildDann, sprung);
        if (deckkraft <= 0f && (hin ? jetzt >= halt - 2 * Rand : Leer(bereich) || jetzt <= bereich.Von + Rand)) // angekommen und ausgeblendet
            return new(new(hin ? Karrenphase.Halt : Karrenphase.Hof, fahrt, hin ? halt : 0f, 0f), bereich, false, true);
        return new(new(phase, fahrt, jetzt, deckkraft), bereich, soll, anfang);
    }

    static float Losfahren(float schritt, (float Von, float Bis) bereich) => Math.Max(2 * Rand, Math.Min(schritt, (bereich.Bis - bereich.Von) / 2));

    /// <summary>Ab diesem Abstand der Spur von der Wegmitte (Meter) fahren beide Richtungen nebeneinander (Stadt 0,9; Umland 0).</summary>
    const float GetrennteSpur = 0.5f;

    /// <summary>Schickt der Kern den Wagen heim? Nicht, solange er nachts am geschlossenen Tor wartet (<paramref name="torWartet"/>): Dann hält er am Halt keinen auf, der fahren darf.</summary>
    internal static bool KernHeim(Reichsgilde.Core.Wirtschaft.KarrenZustand kern, bool torWartet) => kern == Reichsgilde.Core.Wirtschaft.KarrenZustand.ZumBetrieb && !torWartet;

    /// <summary>
    /// Behält der Wagen seinen bisherigen Weg, obwohl der Kern schon einen neuen für ihn hat (Hafen statt Markt, Straße umgebaut)? Ja, bis er am Hof ausgeblendet ist: Sonst
    /// spränge er mitten in der Fahrt auf den neuen Weg. Nur wenn keiner hinsieht (weder auf ihn noch auf den Ort, an dem ihn der Kern hat), wechselt er gleich.
    /// </summary>
    internal static bool AlterWegBleibt(Karrenphase phase, bool imBild, bool kernortImBild) => phase != Karrenphase.Hof && (imBild || kernortImBild);

    /// <summary>
    /// Ein Bild einer Sonderfahrt (selbst gefahren: von, zu oder zwischen anderen Betrieben, <c>Stadtansicht.Karrenfahrt.cs</c>) mit derselben Blende: am Start mit dem Heck am
    /// Anker einblenden, nur vorwärts nach der Zeit des Kerns fahren, mit dem Kopf am Ziel ausblenden; dort steht er verborgen (<see cref="Karrenphase.Halt"/>). Ist der Kern
    /// schon da, fährt das Bild zu Ende. Eine neue Fahrt beginnt mit einer neuen <paramref name="nummer"/>.
    /// </summary>
    /// <param name="kernMeter">Wo der Kern den Wagen auf diesem Weg hat.</param>
    /// <param name="faehrt">Ist der Kern noch auf dieser Fahrt?</param>
    /// <param name="startFrei">Steht kein anderer Wagen am Start?</param>
    /// <param name="grenze">Weiter darf er nicht (Vordermann auf demselben Weg).</param>
    /// <param name="aufgeben">Der Start ist schon lange versperrt (<see cref="SonderGeduld"/>): Ist der Kern am Ziel und der Wagen noch gar nicht zu sehen, fällt die Fahrt im Bild aus.</param>
    internal static Bildschrittergebnis SonderFahren(Bildfahrt alt, int nummer, float kernMeter, bool faehrt, string typ, in Fahrbild bild, bool neu, bool imBildJetzt,
        Func<float, bool> imBild, bool startFrei, float grenze = float.MaxValue, bool aufgeben = false)
    {
        var halt = Halt(typ, bild.Laenge);
        var bereich = bild.BereichHin;
        var begonnen = neu || alt.Fahrt != nummer;
        if (begonnen ? !faehrt : alt.Phase == Karrenphase.Halt) return new(new(Karrenphase.Halt, nummer, halt, 0f), bereich, false, true);
        var vorher = begonnen ? 0f : alt.Meter;
        var deck = begonnen ? 0f : alt.Deckkraft;
        if (aufgeben && !faehrt && !startFrei && deck <= 0f && vorher <= bereich.Von + Rand) return new(new(Karrenphase.Halt, nummer, halt, 0f), bereich, false, true);
        var wunsch = faehrt ? Math.Min(kernMeter, halt) : halt;
        var unbeobachtet = neu || !imBildJetzt && !imBild(wunsch);
        var amStart = !unbeobachtet && deck <= 0f && vorher <= bereich.Von + Rand;
        var stelle = Math.Max(0f, Math.Min(wunsch, grenze));
        if (amStart && !startFrei) stelle = Math.Min(stelle, bereich.Von);
        if (bild.Pause && deck <= 0f && !unbeobachtet) stelle = vorher;
        var jetzt = unbeobachtet ? stelle : amStart ? Math.Min(stelle, bereich.Von + Losfahren(bild.Schritt, bereich)) : deck <= 0f ? stelle : Vorwaerts(vorher, stelle, bild.Schritt, true);
        var soll = Soll(jetzt, bereich);
        var imBildDann = imBildJetzt || soll && imBild(jetzt);
        var sprung = begonnen ? float.MaxValue : Math.Abs(jetzt - vorher) - bild.Schritt;
        var anfang = begonnen || deck <= 0f || !imBildJetzt && imBildDann && sprung > SprungAb;
        var deckkraft = Bildschritt(deck, soll, bild.Sekunden, neu, imBildJetzt, imBildDann, sprung);
        if (deckkraft <= 0f && jetzt >= halt - 2 * Rand) return new(new(Karrenphase.Halt, nummer, halt, 0f), bereich, false, true);
        return new(new(Karrenphase.Hin, nummer, jetzt, deckkraft), bereich, soll, anfang);
    }

    static bool Leer((float Von, float Bis) bereich) => bereich.Bis <= bereich.Von + Rand;

    /// <summary>
    /// Beim ersten Setzen (Spiel geladen) stehen mehrere Wagen, die der Kern zugleich losgeschickt hat, an derselben Stelle. Sie werden gleich in ihrer Reihenfolge
    /// auf Abstand gestellt; wer dabei vor den Hof bzw. hinter den Halt käme, wartet dort verborgen. Wer schon gezeigt wird, bleibt, wo er ist.
    /// </summary>
    static float Aufstellen(int ich, float wunsch, string typ, bool hin, IReadOnlyList<Nachbar?> reihe, float laenge)
    {
        var phase = hin ? Karrenphase.Hin : Karrenphase.Heim;
        var wagen = new List<(int Nummer, string Typ, float Meter, bool Da)> { (ich, typ, wunsch, false) };
        for (var i = 0; i < reihe.Count; i++)
        {
            if (i == ich || reihe[i] is not { Fremd: false } n) continue; // Fremde stehen auf einem anderen Weg, ihr Meter ist der Abstand vom Hof
            if (n.Da ? n.Phase == phase : hin ? n.KernHin : n.KernHeim) wagen.Add((i, n.Typ, n.Da ? n.Meter : Math.Min(n.KernMeter, Halt(n.Typ, laenge)), n.Da));
        }
        float Ab((int Nummer, string Typ, float Meter, bool Da) w) => w.Meter - (hin ? 0f : Halt(w.Typ, laenge));
        wagen.Sort((a, b) => a.Nummer == b.Nummer ? 0 : Vorne(a.Nummer, Ab(a), b.Nummer, Ab(b), hin) ? 1 : -1);
        var gestellt = new List<(string Typ, float Meter)>();
        foreach (var w in wagen)
        {
            var stelle = w.Da ? w.Meter : Math.Clamp(Karrenabstand.KarrenFolgen(w.Meter, hin, w.Typ, gestellt), 0f, Halt(w.Typ, laenge));
            // Steht dort schon einer, der vor ihm gestellt wurde, dann hinter diesen (jede Runde weiter zurück, höchstens einmal je Wagen)
            for (var runde = 0; w.Nummer == ich && runde < wagen.Count; runde++)
                foreach (var v in wagen)
                    if (v.Da && Karrenabstand.KarrenFolgen(stelle, hin, typ, [(v.Typ, v.Meter)]) is var dahinter && dahinter != stelle
                        && Karrenabstand.KarrenFolgen(v.Meter, hin, v.Typ, [(typ, stelle)]) != v.Meter)
                        stelle = Math.Clamp(dahinter, 0f, Halt(typ, laenge));
            if (w.Nummer == ich) return stelle;
            gestellt.Add((w.Typ, stelle));
        }
        return wunsch;
    }

    /// <summary>
    /// Wie viele Sorten zeigt der Wagen? Solange der Kern auf derselben Fahrt ist, die des Kerns. Hängt das Bild nach (der Kern hat schon abgeladen, verkauft oder lädt
    /// schon wieder), bleibt die Ladung, mit der er fährt (<paramref name="gezeigt"/>); blendet er erst jetzt ein, die Ladung, die der Kern zuletzt auf dieser Fahrt
    /// hatte (<paramref name="hin"/>, <paramref name="heim"/>). Sonst verschwänden Kisten mitten im Bild, oder er führe leer zum Markt.
    /// </summary>
    internal static int Ladung(Karrenphase phase, bool kernHin, bool kernHeim, int kern, float deckkraftVorher, int gezeigt, int hin, int heim) =>
        phase switch
        {
            Karrenphase.Hin when !kernHin => deckkraftVorher > 0f ? Math.Max(gezeigt, 0) : hin,
            Karrenphase.Heim when !kernHeim => deckkraftVorher > 0f ? Math.Max(gezeigt, 0) : heim,
            _ => kern,
        };

    /// <summary>
    /// Zugpunkt (Tier bzw. Zieher) und Kurs, wenn der vordere Drehpunkt bei <paramref name="meter"/> steht: die Deichsel voraus in Fahrtrichtung, über die Enden
    /// des Weges gerade verlängert; rechts der Wegmitte um <paramref name="spur"/> (Rechtsverkehr), am Hof auf <see cref="Einschwenken"/> Metern eingeschwenkt.
    /// Ohne <paramref name="ruhig"/> der Kurs ohne <see cref="Wegknicke"/>: So sucht <see cref="Wegbogen"/> den Weg am Hof aus, damit jeder Hof seinen bisherigen Weg behält.
    /// </summary>
    internal static (Vector2 Zug, Vector2 Kurs) Zugpunkt(Vector2[] weg, float laenge, float meter, bool zumMarkt, float deichsel, float spur, bool ruhig = true)
    {
        var vor = zumMarkt ? 1f : -1f;
        var stelle = meter + vor * deichsel;
        var zug = Verlaengert(weg, stelle, laenge);
        // Kurs: die Richtung des Weges an dieser Stelle (nicht weit voraus, sonst schlägt das Tier vor der Ecke ein und die Deichsel zieht die Achse quer)
        // An scharfen Knicken dreht er auf einem längeren Stück (Wegknicke), sonst liefe der Zugpunkt innen zurück und das Tier spränge bei hohem Tempo herum
        var kurs = Verlaengert(weg, stelle + vor * 0.3f, laenge) - Verlaengert(weg, stelle - vor * 0.3f, laenge);
        if (ruhig && Wegknicke.Fuer(weg).Kurs(stelle, vor * spur, kurs * vor) is { } gedreht) kurs = gedreht * vor;
        kurs = kurs.LengthSquared() > 1e-8f ? Vector2.Normalize(kurs) : Vector2.Normalize((weg[^1] - weg[0]) * vor + new Vector2(1e-6f, 0));
        // Heim zählt die Stelle des Zugtiers: Am Ziel steht sein Kopf auf dem Anker, nicht daneben (sonst drückte die Rechtsspur ihn an die Hauswand)
        var rechts = new Vector2(-kurs.Y, kurs.X) * spur * Math.Clamp((zumMarkt ? meter : stelle) / Einschwenken, 0f, 1f);
        return (zug + rechts, kurs);
    }

    /// <summary>
    /// Kurs, den das Tier im nächsten Bild ansteuert: die Richtung des Weges, aber höchstens <see cref="Gespannlauf.KnickMax"/> weniger 0,5 Grad neben der Deichsel.
    /// Sonst schlüge in engen Bögen (Innenspur, Doppelecke, Versatz am Hof) der Knick an, und die Deichsel zöge die Achse quer (Querdrift). So läuft der Wagen
    /// immer auf der Schleppkurve; das Tier blickt in solchen Bögen etwas weniger eingeschlagen, als der Weg dreht.
    /// </summary>
    internal static (double X, double Z) KursAnDeichsel(double kursX, double kursZ, Gespannlauf lauf)
    {
        var grenze = Math.Max(0.0, lauf.KnickMax - 0.5 * Math.PI / 180);
        var (dx, dz) = (lauf.DeichselX, lauf.DeichselZ);
        var w = Math.Atan2(dx * kursZ - dz * kursX, dx * kursX + dz * kursZ);       // Winkel Deichsel -> Kurs
        if (Math.Abs(w) <= grenze) return (kursX, kursZ);
        w = Math.Sign(w) * grenze;
        var (c, s) = (Math.Cos(w), Math.Sin(w));
        return (dx * c - dz * s, dx * s + dz * c);
    }

    /// <summary>Bis zu diesem Weg (Meter) in einem Bild folgt das Gespann in einem Schritt; darüber zieht <see cref="Ziehen"/> es in Teilschritten nach.</summary>
    const float EinSchritt = 0.24f;
    /// <summary>So weit (Bogenmaß) dreht sich das Tier in einem Bild höchstens (9,5 Grad), auf sehr weiten Schritten um so viel je Meter; den Rest holt es in den nächsten Bildern nach.</summary>
    const double DrehungBild = 9.5 * Math.PI / 180, DrehungMeter = 0.18;

    /// <summary>
    /// Bewegt das Gespann um ein Bild von <paramref name="von"/> nach <paramref name="bis"/> (Meter auf seinem Weg, <paramref name="bahn"/>: Zugpunkt und Kurs dort). Ein weiter Schritt wird in
    /// kleinen Stücken auf dem Weg gefahren: In einem Stück läge das Ziel weiter weg als <see cref="Gespannlauf.Schnapp"/>, das Tier liefe ihm im eigenen Bogen nach, verfehlte es in der
    /// Ecke und drehte einen ganzen Kreis (24.12.2026, bei Tempo 4 auf jeder fünften Fahrt). <paramref name="aufholMeter"/> gilt, wenn es den Weg gerade erst aufholt.
    /// </summary>
    internal static void Ziehen(Gespannlauf l, Func<float, (Vector2 Zug, Vector2 Kurs)> bahn, float von, float bis, double aufholMeter)
    {
        var weit = Math.Abs(bis - von);
        var (altX, altZ, hoechstens) = (l.KursX, l.KursZ, l.Bereit ? Math.Max(DrehungBild, weit * DrehungMeter) : Math.PI);
        if (l.Bereit && weit is > EinSchritt and <= 12f && Vector2.Distance(bahn(von).Zug, new((float)l.ZugX, (float)l.ZugZ)) <= Gespannlauf.Schnapp)
        {
            var n = (int)MathF.Ceiling(weit / (float)Gespannlauf.Schritt);
            for (var i = 1; i < n; i++) Hin(von + (bis - von) * i / n, Gespannlauf.Schnapp);
        }
        Hin(bis, aufholMeter);

        void Hin(float meter, double aufholen)
        {
            var (zug, kurs) = bahn(meter);
            var w = Math.Atan2(altX * kurs.Y - altZ * kurs.X, altX * kurs.X + altZ * kurs.Y);
            var (x, z) = ((double)kurs.X, (double)kurs.Y);
            if (Math.Abs(w) > hoechstens)
            {
                var (c, s) = (Math.Cos(hoechstens), Math.Sin(hoechstens) * Math.Sign(w));
                (x, z) = (altX * c - altZ * s, altX * s + altZ * c);
            }
            (x, z) = KursAnDeichsel(x, z, l); // kein Anschlag am Knick, keine Querdrift
            l.Weiter(zug.X, zug.Y, x, z, aufholen);
        }
    }

    /// <summary>Punkt <paramref name="meter"/> Meter vom Anfang des Weges, über beide Enden hinaus gerade verlängert.</summary>
    internal static Vector2 Verlaengert(Vector2[] weg, float meter, float laenge)
    {
        if (weg.Length < 2) return weg.Length == 1 ? weg[0] : Vector2.Zero;
        if (meter < 0f) return Gerade(weg[0], weg[1], meter);
        if (meter > laenge) return Gerade(weg[^1], weg[^2], meter - laenge);
        for (var i = 0; i + 1 < weg.Length; i++)
        {
            var l = Vector2.Distance(weg[i], weg[i + 1]);
            if (meter <= l) return l > 0 ? Vector2.Lerp(weg[i], weg[i + 1], meter / l) : weg[i];
            meter -= l;
        }
        return weg[^1];
    }

    // Vom Endpunkt weg vom Nachbarpunkt (mehr > 0) bzw. auf ihn zu (mehr < 0 am Anfang: dort zeigt weg[1] - weg[0] nach innen)
    static Vector2 Gerade(Vector2 ende, Vector2 nachbar, float mehr)
    {
        var r = ende - nachbar;
        if (r.LengthSquared() < 1e-8f) return ende;
        return ende + Vector2.Normalize(r) * Math.Abs(mehr);
    }
}

/// <summary>
/// Die Ladung (Zahl der Sorten) je Fahrt für das Bild (KW-16c): Der Kern kann schon auf der nächsten Fahrt sein, während das Bild noch diese zeigt. Verglichen wird darum
/// die Nummer der Fahrt (<see cref="Karrenzug.Fahrt"/>), nicht nur die Richtung; gemerkt werden die letzten vier Fahrten.
/// </summary>
internal sealed class Karrenladung
{
    private readonly (int Fahrt, int Hin, int Heim)[] _fahrten = [(-1, 0, 0), (-1, 0, 0), (-1, 0, 0), (-1, 0, 0)];

    /// <summary>Nummer der Fahrt, auf der der Kern ist (oder die er zuletzt fuhr): die des Zuges, oder die nächste, wenn der Zug sie noch vor sich hat.</summary>
    internal static int KernFahrt(Karrenzug zug) => zug.Fahrt + (zug.FahrtOffen ? 1 : 0);

    /// <summary>
    /// Ist der Kern mit der Ladung noch auf dem Weg zum Markt? Wer dort verweilt, hat schon verkauft, auch wenn sein Zustand noch „zum Markt“ heißt. Es zählt, ob das Verweilen
    /// eingetragen ist, nicht die Uhr: In der letzten Minute ist seine Zeit um, der Wagen aber noch nicht losgefahren.
    /// </summary>
    internal static bool KernHin(Reichsgilde.Core.Wirtschaft.KarrenZustand zustand, long? verweiltBis) => zustand == Reichsgilde.Core.Wirtschaft.KarrenZustand.ZumMarkt && verweiltBis is null;

    /// <summary>
    /// Wie viele Sorten zeigt der Wagen? <paramref name="kernHin"/>, <paramref name="kernHeim"/>: Der Kern ist wirklich unterwegs (wer am Markt verweilt, hat schon verkauft).
    /// </summary>
    internal int Zeigen(Bildfahrt bild, int kernFahrt, bool kernHin, bool kernHeim, int kern, float deckkraftVorher, int gezeigt, bool neu)
    {
        ref var k = ref _fahrten[kernFahrt & 3];
        if (k.Fahrt != kernFahrt || neu) k = (kernFahrt, kern, kern);
        if (kernHin) k.Hin = kern;
        if (kernHeim) k.Heim = kern;
        var b = _fahrten[bild.Fahrt & 3];
        var (hin, heim) = b.Fahrt == bild.Fahrt ? (b.Hin, b.Heim) : (kern, kern);
        var dieselbe = bild.Fahrt == kernFahrt;
        return Karrenblende.Ladung(bild.Phase, dieselbe && kernHin, dieselbe && kernHeim, kern, deckkraftVorher, gezeigt, hin, heim);
    }
}

/// <summary>
/// Die scharfen Knicke eines Weges (Zucken am Brunnen, 24.12.2026): Neben der Wegmitte wandert der seitliche Versatz innen am Knick zurück; dreht sich der Kurs dort schneller, als der Weg
/// vorankommt, läuft der Zugpunkt rückwärts. Und dreht er sich überhaupt zu schnell, springt das Tier bei Tempo 4 in einem Bild herum. Darum dreht der Kurs an solchen Knicken gleichmäßig
/// auf einem Stück, das für den Winkel (innen auch für die Spur) lang genug ist. Flache Knicke fährt er wie gewohnt. Einmal je Weg gerechnet.
/// </summary>
internal sealed class Wegknicke
{
    /// <summary>So weit (Meter) vor und hinter der Stelle wird der Kurs sonst abgelesen.</summary>
    const float Gewohnt = 0.3f;
    /// <summary>Weiter (Meter) vor und hinter einem Knick dreht der Kurs nie.</summary>
    const float Weitestens = 4f;
    /// <summary>Spur (Meter), für die innen gerechnet wird; schmalere Spuren liegen dazwischen.</summary>
    const float Spur = 0.9f;
    /// <summary>Größte Drehung (Bogenmaß je Meter Weg): auf 0,24 m, einem Bild bei Tempo 4, 8,5 Grad.</summary>
    const float Ruhig = 0.62f;
    /// <summary>Kleinster Halbmesser (Meter), auf dem der Zugpunkt innen am Knick dreht; enger käme das Tier dem Kurs nicht nach und holte ihn ruckend auf (<see cref="Gespannlauf"/>).</summary>
    const float Innenbogen = 0.7f;
    /// <summary>So viele Meter je Meter Weg läuft der Zugpunkt außen am Knick höchstens: bei Tempo 4 in einem Bild nie weiter als <see cref="Gespannlauf.Schnapp"/>, sonst liefe ihm das Tier im Bogen nach.</summary>
    const float Aussen = 1.25f;
    /// <summary>Abstand (Meter) der gerechneten Stellen.</summary>
    const float Raster = 0.05f;

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Vector2[], Wegknicke> Bekannt = new();
    private readonly List<(float Stelle, float Winkel)> _knicke = new();
    private readonly List<float> _bis = new(); // Richtung (Bogenmaß) hinter jedem Knick
    private readonly float _anfang; // und am Anfang des Weges
    // Kurs an den gerechneten Stellen für die Wegmitte und für die Spur links und rechts
    private readonly Lazy<List<(float Von, float[] Kurs)>> _mitte, _links, _rechts;

    internal static Wegknicke Fuer(Vector2[] weg) => Bekannt.GetValue(weg, w => new Wegknicke(w));

    private Wegknicke(Vector2[] weg)
    {
        var (stelle, scharf) = (0f, false);
        Vector2? vorher = null;
        for (var i = 1; i < weg.Length; i++)
        {
            var d = weg[i] - weg[i - 1];
            var l = d.Length();
            if (l < 1e-4f) continue;
            if (vorher is not { } v) _anfang = MathF.Atan2(d.Y, d.X);
            else if (MathF.Atan2(v.X * d.Y - v.Y * d.X, Vector2.Dot(v, d)) is var w && Math.Abs(w) > 1e-4f)
            {
                _knicke.Add((stelle, w));
                _bis.Add((_bis.Count > 0 ? _bis[^1] : _anfang) + w);
                scharf |= Math.Abs(w) > 0.1f;
            }
            vorher = d;
            stelle += l;
        }
        // Ecken gleich am Hof, hinter denen die Fahrt im Bild erst beginnt, fährt niemand: Dort steht das Gespann gerade in der Straße
        var ab = scharf ? ErsteStelle(weg, stelle) : 0f;
        Lazy<List<(float, float[])>> Seite(int seite) => new(() => scharf ? Rechnen(seite, ab) : new());
        (_mitte, _links, _rechts) = (Seite(0), Seite(-1), Seite(1));
    }

    // Die erste Stelle des Weges, an der im Bild je ein Zugtier läuft
    private static float ErsteStelle(Vector2[] weg, float laenge)
    {
        var ab = float.MaxValue;
        foreach (var typ in Karrenblende.Typen)
            foreach (var hin in new[] { true, false })
            {
                var deichsel = (float)Wegbogen.Gespann(typ).Deichsel;
                var (von, bis) = Karrenblende.Bereich(weg, laenge, typ, hin, Karrenblende.Halt(typ, laenge), deichsel);
                if (bis > von) ab = Math.Min(ab, von + (hin ? deichsel : -deichsel));
            }
        return ab == float.MaxValue ? 0f : ab;
    }

    /// <summary>Dreht jeden Knick auf so vielen Metern, dass der Kurs nirgends zu schnell dreht. <paramref name="seite"/>: 0 Wegmitte, 1 Spur rechts, -1 links der Richtung des Weges.</summary>
    private List<(float Von, float[] Kurs)> Rechnen(int seite, float ab)
    {
        var weit = new float[_knicke.Count];
        Array.Fill(weit, Gewohnt);
        // Wo auf dem gewohnten Stück zusammen nur wenig gedreht wird, ist nichts zu tun
        var offen = new Queue<int>(Enumerable.Range(0, weit.Length).Where(k => _knicke[k].Stelle >= ab && Drehung(k) > 2 * Gewohnt * Math.Min(Ruhig, 0.5f / (Spur + Innenbogen))));
        while (offen.TryDequeue(out var k))
        {
            if (weit[k] >= Weitestens || !ZuSchnell(k)) continue;
            weit[k] = Math.Min(weit[k] * 1.08f, Weitestens);
            offen.Enqueue(k);
            // Reicht er nun weiter an die Nachbarn heran, drehen auch sie vielleicht zu schnell
            for (var n = k - 1; n >= 0 && _knicke[k].Stelle - _knicke[n].Stelle < Weitestens; n--) if (Beruehrt(k, n) && !offen.Contains(n) && _knicke[n].Stelle >= ab) offen.Enqueue(n);
            for (var n = k + 1; n < weit.Length && _knicke[n].Stelle - _knicke[k].Stelle < Weitestens; n++) if (Beruehrt(k, n) && !offen.Contains(n)) offen.Enqueue(n);
        }
        // Zusammenhängende Stücke, auf denen anders gedreht wird als gewohnt
        var stuecke = new List<(float Von, float Bis)>();
        for (var k = 0; k < weit.Length; k++)
        {
            if (weit[k] <= Gewohnt) continue;
            var (von, bis) = (_knicke[k].Stelle - weit[k], _knicke[k].Stelle + weit[k]);
            while (stuecke.Count > 0 && stuecke[^1].Bis >= von - Raster) { (von, bis) = (Math.Min(von, stuecke[^1].Von), Math.Max(bis, stuecke[^1].Bis)); stuecke.RemoveAt(stuecke.Count - 1); }
            stuecke.Add((von, bis));
        }
        return stuecke.Select(s => (s.Von, Enumerable.Range(0, (int)MathF.Ceiling((s.Bis - s.Von) / Raster) + 1).Select(i => Kurs(s.Von + i * Raster)).ToArray())).ToList();

        float Drehung(int k)
        {
            var summe = 0f;
            for (var n = Erster(_knicke[k].Stelle - 2 * Gewohnt); n < weit.Length && _knicke[n].Stelle <= _knicke[k].Stelle + 2 * Gewohnt; n++) summe += Math.Abs(_knicke[n].Winkel);
            return summe;
        }
        bool Beruehrt(int a, int b) => Math.Abs(_knicke[a].Stelle - _knicke[b].Stelle) < weit[a] + weit[b];
        bool ZuSchnell(int k)
        {
            var (mitte, winkel) = _knicke[k];
            for (var s = mitte - weit[k] + Raster / 2; s < mitte + weit[k]; s += Raster)
            {
                var (dreht, neben) = (0f, 0f); // neben: um so viel steht der Kurs neben der Richtung des Weges
                for (var n = Erster(s - Weitestens); n < weit.Length && _knicke[n].Stelle < s + Weitestens; n++)
                {
                    var (dort, w) = _knicke[n];
                    var teil = Math.Clamp((s - dort + weit[n]) / (2 * weit[n]), 0f, 1f);
                    neben += w * (teil - (dort < s ? 1f : 0f));
                    if (teil is > 0 and < 1) dreht += w / (2 * weit[n]);
                }
                if (dreht * winkel <= 0) continue;
                var erlaubt = Ruhig;
                if (dreht * seite > 0) erlaubt = Math.Min(erlaubt, Math.Max(MathF.Cos(neben), 0.5f) / (Spur + Innenbogen));
                else if (dreht * seite < 0) erlaubt = Math.Min(erlaubt, (Aussen - MathF.Cos(neben)) / Spur);
                if (Math.Abs(dreht) > erlaubt) return true;
            }
            return false;
        }
        float Kurs(float s)
        {
            var n = Erster(s - Weitestens);
            var kurs = n > 0 ? _bis[n - 1] : _anfang;
            for (; n < weit.Length && _knicke[n].Stelle < s + Weitestens; n++) kurs += _knicke[n].Winkel * Math.Clamp((s - _knicke[n].Stelle + weit[n]) / (2 * weit[n]), 0f, 1f);
            return kurs;
        }
    }

    // Der erste Knick ab dieser Stelle; alle davor sind fertig gedreht
    private int Erster(float ab)
    {
        var (von, bis) = (0, _knicke.Count);
        while (von < bis)
        {
            var mitte = (von + bis) / 2;
            if (_knicke[mitte].Stelle < ab) von = mitte + 1; else bis = mitte;
        }
        return von;
    }

    /// <summary>
    /// Der ruhige Kurs an dieser Stelle in Richtung des Weges, oder nichts, wenn dort der gewohnte gilt. <paramref name="seite"/>: Abstand der Spur von der Wegmitte, positiv rechts der
    /// Richtung, in der der Weg gespeichert ist. <paramref name="gewohnt"/>: die Richtung des Weges an dieser Stelle.
    /// </summary>
    internal Vector2? Kurs(float stelle, float seite, Vector2 gewohnt)
    {
        var (mitte, spur) = (An(_mitte.Value), An((seite < 0 ? _links : _rechts).Value));
        if (mitte is null && spur is null) return null;
        var g = gewohnt.LengthSquared() > 1e-8f ? Vector2.Normalize(gewohnt) : Vector2.Zero;
        return Vector2.Lerp(mitte ?? g, spur ?? g, Math.Min(Math.Abs(seite) / Spur, 1f));

        Vector2? An(List<(float Von, float[] Kurs)> stuecke)
        {
            foreach (var (von, kurs) in stuecke)
            {
                var i = (stelle - von) / Raster;
                if (i < 0 || i > kurs.Length - 1) continue;
                var k = Math.Min((int)i, kurs.Length - 2);
                var w = kurs[k] + (kurs[k + 1] - kurs[k]) * (i - k);
                return new(MathF.Cos(w), MathF.Sin(w));
            }
            return null;
        }
    }
}
