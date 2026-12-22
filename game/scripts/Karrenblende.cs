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
/// gezeigt), ob der Kern ihn hin- bzw. heimschickt und wo er ihn hat. <paramref name="Da"/> ist falsch, solange er noch nie gezeigt wurde.
/// </summary>
internal readonly record struct Nachbar(string Typ, Karrenphase Phase, float Meter, float Deckkraft, (float Von, float Bis) Bereich, Vector2[]? Linie,
    bool KernHin, bool KernHeim, float KernMeter, bool Da);

/// <summary>Weg und Bild für <see cref="Karrenblende.Fahren"/>: gezeigte Bereiche hin und heim, Meter je Bild (<paramref name="Schritt"/>), Meter und Dauer je echter Sekunde.</summary>
internal readonly record struct Fahrbild(Vector2[] Weg, float Laenge, float Spur, float Deichsel, (float Von, float Bis) BereichHin, (float Von, float Bis) BereichHeim,
    float Schritt, float Tempo, float Sekunden, bool Pause);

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

    /// <summary>Auf so vielen Metern ab dem Hof schwenkt der Zugpunkt von der Wegmitte auf die rechte Spur.</summary>
    internal const float Einschwenken = 6f;

    const float Rand = 0.01f;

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

    /// <summary>Ein Wagen vor dem folgenden: Art, Stelle auf dem Weg und, wenn er zu sehen ist, seine Mittellinie (Heck, vorderer Drehpunkt, Kopf des Zugtiers).</summary>
    internal readonly record struct Vordermann(string Typ, float Meter, Vector2[]? Linie = null);

    /// <summary>Breite des Gespanns (Meter, Kasten bzw. Pferde), wie die Umrisse der Fahrprobe.</summary>
    internal static float Breite(string typ) => typ switch { "Handkarren" => 1.6f, "Großer Pferdekarren" => 2.4f, _ => 2.2f };

    /// <summary>Kopf des Zugtiers bzw. Zieher vor dem Zugpunkt (Meter).</summary>
    internal static float Kopf(string typ, float deichsel) => Math.Max(0f, HofHeim(typ) - deichsel);

    /// <summary>Mittellinie eines Gespanns: Heck, Hinterachse, vorderer Drehpunkt, Kopf (für <see cref="Vordermann"/>).</summary>
    internal static Vector2[] Linie(string typ, Vector2 hinten, Vector2 wagen, Vector2 vorne, Vector2 zug, Vector2 kurs, float deichsel) =>
        [hinten - wagen * Karrenabstand.KarrenGespann(typ).Hinten, hinten, vorne, zug + kurs * Kopf(typ, deichsel)];

    /// <summary>
    /// Folgeregel unterwegs (<see cref="Karrenabstand.KarrenFolgen"/>, nach dem Weg), dazu nach der Lage: In Kurven schneidet der Vordermann die Ecke (Schleppkurve),
    /// und an der Hofausfahrt schwenkt er noch, wenn der nächste einblendet. Dann bleibt der Folgende weiter zurück, bis seine Mittellinie (gerade hinter dem
    /// Zugpunkt angenommen) die des Vordermanns um beide halben Breiten und Luft verfehlt. Nur vorwärts: der Wagen hält dann an, er setzt nicht zurück.
    /// </summary>
    internal static float Folgen(Vector2[] weg, float laenge, float ziel, bool zumMarkt, string typ, float deichsel, float spur, IReadOnlyList<Vordermann> vorleute)
    {
        var stelle = Karrenabstand.KarrenFolgen(ziel, zumMarkt, typ, vorleute.Select(v => (v.Typ, v.Meter)));
        var lang = deichsel + Radstand(typ) + Karrenabstand.KarrenGespann(typ).Hinten;
        foreach (var v in vorleute)
        {
            if (v.Linie is not { Length: >= 2 } linie) continue;
            var luft = Breite(v.Typ) / 2 + Breite(typ) / 2 + 0.3f;
            for (var n = 0; n < 200; n++)
            {
                var (z, k) = Zugpunkt(weg, laenge, stelle, zumMarkt, deichsel, spur);
                if (Abstand(z + k * Kopf(typ, deichsel), z - k * lang, Breite(typ) / 2, linie, Breite(v.Typ) / 2) >= luft) break;
                stelle -= (zumMarkt ? 1f : -1f) * 0.1f;
            }
        }
        return stelle;
    }

    // Kleinster Abstand zweier Mittellinien, deren Enden um die halbe Breite eingezogen sind (so liegen sie wie Kapseln im Umriss): Punkte alle 0,25 m gegen die Strecken
    static float Abstand(Vector2 kopf, Vector2 heck, float rand, Vector2[] linie, float randLinie)
    {
        var (a, b) = Einziehen(heck, kopf, rand);
        var punkte = new List<Vector2>();
        var l = Vector2.Distance(a, b);
        for (var t = 0f; t <= l; t += 0.25f) punkte.Add(l > 0 ? Vector2.Lerp(a, b, t / l) : a);
        punkte.Add(b);
        var eingezogen = (Vector2[])linie.Clone();
        (eingezogen[0], _) = Einziehen(linie[0], linie[1], randLinie);
        (_, eingezogen[^1]) = Einziehen(linie[^2], linie[^1], randLinie);
        var best = float.MaxValue;
        foreach (var p in punkte)
            for (var i = 0; i + 1 < eingezogen.Length; i++) best = Math.Min(best, Strecke(p, eingezogen[i], eingezogen[i + 1]));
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
    /// Der gezeigte Bereich (Meter) einer Fahrt: vom Hof bis zum Halt. Liegt am Hof eine enge Ecke (die Gasse knickt gleich hinter dem Anker ab), beginnt bzw. endet die
    /// Fahrt im Bild erst hinter ihr, wo der Weg auf einer Gespannlänge gerade ist: Dort schwenkte das Gespann sonst aus dem Stand, und die Deichsel zöge die Achse quer.
    /// Heimwärts zählt die Ecke schon, wenn das Zugtier sie erreicht (es läuft eine Deichsel voraus). Auf sehr kurzen Wegen enger, damit der Wagen wenigstens 2 m zu sehen
    /// ist; ist auch dort kein gerades Stück, bleibt diese Fahrt ganz verborgen (Bereich leer).
    /// </summary>
    internal static (float Von, float Bis) Bereich(Vector2[] weg, float laenge, string typ, bool zumMarkt, float halt, float deichsel)
    {
        var von = zumMarkt ? HofHin(typ) : HofHeim(typ);
        var fenster = deichsel + Radstand(typ) + 4f;
        // Geprüft wird der Weg, den das Zugtier im Bild noch läuft: Es geht eine Deichsel vor dem Drehpunkt (hin weiter zum Markt, heim näher am Hof), eine Ecke
        // dahinter durchfährt es nicht mehr. Schlägt das Tier dort ein, schlüge der Knick an und die Deichsel zöge die Achse quer; dann beginnt bzw. endet die Fahrt
        // im Bild erst hinter der Ecke (heim blendet der Wagen schon vor ihr aus). Das Fenster endet, wo das Tier zuletzt im Bild läuft (eine Ecke am Halt verbirgt nichts).
        float Anfang(float m) => m + (zumMarkt ? deichsel : -deichsel) - 1f;
        var ende = zumMarkt ? halt + deichsel : halt - deichsel;
        bool Krumm(float m) => Knick(weg, laenge, Anfang(m), Math.Min(fenster + 1f, ende - Anfang(m))) > 25f;
        while (von < halt - 2f && Krumm(von)) von += 0.5f;
        // Kurzer Weg ohne gerades Stück (Versatz oder Ecke gleich am Hof bis kurz vor den Halt): diese Fahrt bleibt ganz verborgen, statt quer zu schieben
        var anfang = Math.Max(0f, Math.Min(von, halt - 2f));
        if (Krumm(anfang)) return (halt, halt);
        return (anfang, halt);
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
        var halt = Halt(typ, bild.Laenge);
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
        var vorleute = new List<Vordermann>();
        for (var i = 0; i < reihe.Count; i++)
        {
            if (i == ich || reihe[i] is not { Da: true } n) continue;
            // Hin zählt auch, wen der Kern schon losgeschickt hat und das Bild erst nach diesem Wagen rechnet: So fährt die höchste Nummer zuerst (2, 1, 0)
            if (n.Phase == phase || hin && n.Phase == Karrenphase.Hof && n.KernHin)
            {
                var meter = n.Phase == phase ? n.Meter : 0f;
                var ganzVerborgen = n.Phase == phase && Leer(n.Bereich); // seine Fahrt ist nicht zu sehen: Er hält keinen auf
                if (!ganzVerborgen && Vorne(ich, vorher - (hin ? 0f : halt), i, meter - (hin ? 0f : Halt(n.Typ, bild.Laenge)), hin))
                {
                    vorleute.Add(new(n.Typ, meter, n.Deckkraft > 0f ? n.Linie : null));
                    if (!hin && n.Deckkraft < 1f) wartet = true; // nacheinander vom Halt
                }
            }
            if (!amStart) continue;
            // Platz am Start: zwei Köpfe voreinander, Luft und das Stück, das er während des Einblendens noch fährt
            var platz = HofHeim(typ) + HofHeim(n.Typ) + Karrenabstand.KarrenLuft + bild.Tempo * Dauer;
            wartet |= hin
                ? n.Phase == Karrenphase.Heim && n.Deckkraft > 0f && n.Meter - bereich.Von < platz
                : n.Phase == Karrenphase.Hin && n.Deckkraft > 0f && (n.KernHeim || halt - n.Meter < platz) // er kommt erst noch an; die Reihenfolge heim bleibt 0, 1, 2
                  || n.Phase == Karrenphase.Halt && n.KernHeim && i < ich;
        }
        var stelle = neu ? Aufstellen(ich, wunsch, typ, hin, reihe, bild.Laenge)
            : Folgen(bild.Weg, bild.Laenge, wunsch, hin, typ, bild.Deichsel, bild.Spur, vorleute);
        stelle = Math.Clamp(stelle, 0f, hin ? bild.Laenge : halt); // heim warten alle am Halt, nicht dahinter
        if (amStart && wartet) stelle = hin ? Math.Min(stelle, bereich.Von) : halt;
        if (bild.Pause && alt.Deckkraft <= 0f && !setzen) stelle = vorher; // in der Pause fährt keiner los; wer gerade blendet, blendet zu Ende
        // Unbeobachtet (weder er noch sein Ziel im Bild): gleich dort. Am Start: nur an den Anfang seines Stücks, auch wenn der Zug weit voraus ist. Sonst im Tempo der Fahrt.
        var los = Math.Max(bild.Schritt, 2 * Rand);
        var jetzt = setzen || !imBildJetzt && !imBild(stelle) ? stelle
            : amStart ? (hin ? Math.Min(stelle, bereich.Von + los) : Math.Max(stelle, bereich.Bis - los))
            : alt.Deckkraft <= 0f ? stelle : Vorwaerts(vorher, stelle, bild.Schritt, hin);
        var soll = bild.Laenge > 0.01f && bild.Weg.Length > 1 && Soll(jetzt, bereich);
        // Wartete er außerhalb des Bildes und steht jetzt mit einem Sprung darin, blendet er dort ein (Bildschritt)
        var imBildDann = imBildJetzt || soll && imBild(jetzt);
        var sprung = begonnen ? float.MaxValue : Math.Abs(jetzt - vorher) - bild.Schritt;
        var anfang = neu || begonnen || alt.Deckkraft <= 0f || !imBildJetzt && imBildDann && sprung > SprungAb;
        var deckkraft = Bildschritt(alt.Deckkraft, soll, bild.Sekunden, neu, imBildJetzt, imBildDann, sprung);
        if (deckkraft <= 0f && (hin ? jetzt >= halt - 2 * Rand : Leer(bereich) || jetzt <= bereich.Von + Rand)) // angekommen und ausgeblendet
            return new(new(hin ? Karrenphase.Halt : Karrenphase.Hof, fahrt, hin ? halt : 0f, 0f), bereich, false, true);
        return new(new(phase, fahrt, jetzt, deckkraft), bereich, soll, anfang);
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
            if (i == ich || reihe[i] is not { } n) continue;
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
    /// </summary>
    internal static (Vector2 Zug, Vector2 Kurs) Zugpunkt(Vector2[] weg, float laenge, float meter, bool zumMarkt, float deichsel, float spur)
    {
        var vor = zumMarkt ? 1f : -1f;
        var stelle = meter + vor * deichsel;
        var zug = Verlaengert(weg, stelle, laenge);
        // Kurs: die Richtung des Weges an dieser Stelle (nicht weit voraus, sonst schlägt das Tier vor der Ecke ein und die Deichsel zieht die Achse quer)
        var kurs = Verlaengert(weg, stelle + vor * 0.3f, laenge) - Verlaengert(weg, stelle - vor * 0.3f, laenge);
        kurs = kurs.LengthSquared() > 1e-8f ? Vector2.Normalize(kurs) : Vector2.Normalize((weg[^1] - weg[0]) * vor + new Vector2(1e-6f, 0));
        var rechts = new Vector2(-kurs.Y, kurs.X) * spur * Math.Clamp(meter / Einschwenken, 0f, 1f);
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
