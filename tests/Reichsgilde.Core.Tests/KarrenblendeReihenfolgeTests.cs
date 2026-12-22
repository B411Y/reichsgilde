using System.Numerics;
using Reichsgilde;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde.Core.Tests;

/// <summary>
/// Ein Betrieb mit mehreren Karren wie im Spiel (<c>Stadtansicht.KarrenBewegen</c>), ohne Godot: je Wagen ein <see cref="Karrenzug"/>, die Wagen werden nacheinander gerechnet,
/// und jede Entscheidung trifft <see cref="Karrenblende.Fahren"/> – dieselbe Funktion wie im Spiel. Bei jedem Bild wird geprüft, was der Nutzer nie sehen soll:
/// ein Wagen, der springt oder zurücksetzt, zwei Wagen derselben Richtung ineinander, ein Wagen, der in einem anderen einblendet.
/// </summary>
internal sealed class Karrenspiel
{
    public readonly string[] Typen;
    public readonly Vector2[] Weg;
    public readonly float Laenge, Spur, Tempo;
    public readonly float[] Deichsel;
    public readonly Karrenzug[] Zug;
    public readonly Bildfahrt[] Stand;
    public readonly (float Von, float Bis)[] Bereich;
    public readonly KarrenZustand[] Kern;
    public readonly double[] KernMinute; // Minuten seit Beginn des Zustands im Kern
    public readonly Bildschrittergebnis[] Letztes;
    public readonly (Fahrprofil Hin, Fahrprofil Zurueck)[] Profil;
    /// <summary>Mittellinie eines Wagens im Bild (Fahrprobe); null: gerader Weg, die Meter genügen.</summary>
    public Func<int, Vector2[]?>? Linie;
    /// <summary>Liegt diese Stelle im sichtbaren Ausschnitt?</summary>
    public Func<float, bool> ImBild = _ => true;
    /// <summary>Jedes Ein- und Ausblenden: Wagen, Richtung, ein oder aus, Stelle und Bild.</summary>
    public readonly List<(int Wagen, bool Hin, bool Ein, float Meter, int Bild)> Ereignisse = new();
    public int Bild;
    public float KleinsteLuft = float.MaxValue;
    bool[] _da;

    public Karrenspiel(string[] typen, float laenge, float tempo = 1f, Vector2[]? weg = null, float spur = 0.9f)
    {
        (Typen, Laenge, Tempo, Spur) = (typen, laenge, tempo, spur);
        Weg = weg ?? new Vector2[] { new(0, 0), new(laenge, 0) };
        var n = typen.Length;
        Deichsel = typen.Select(t => t switch { "Handkarren" => 2.635f, "Großer Pferdekarren" => 4.265f, _ => 3.94f }).ToArray();
        Zug = typen.Select(_ => new Karrenzug()).ToArray();
        Stand = new Bildfahrt[n];
        Bereich = new (float, float)[n];
        Kern = new KarrenZustand[n];
        KernMinute = new double[n];
        Letztes = new Bildschrittergebnis[n];
        Profil = typen.Select(t => (Fahrt(t), Fahrt(t))).ToArray();
        _da = new bool[n];
        Fahrprofil Fahrt(string t) => new(Karrentempo.Stuecke(null, _ => 1, 0, 0), laenge, Meterjesekunde(t) * tempo);
    }

    public static float Meterjesekunde(string typ) => typ switch { "Handkarren" => 1.0f, "Großer Pferdekarren" => 1.3f, _ => 0.8f };
    public float Halt(int i) => Karrenblende.Halt(Typen[i], Laenge);
    public (float Von, float Bis) BereichVon(int i, bool hin) => _bereiche.TryGetValue((i, hin), out var b) ? b
        : _bereiche[(i, hin)] = Karrenblende.Bereich(Weg, Laenge, Typen[i], hin, Halt(i), Deichsel[i]);
    readonly Dictionary<(int, bool), (float, float)> _bereiche = new();

    public void KernSetzen(int i, KarrenZustand zustand, double minute = 0) => (Kern[i], KernMinute[i]) = (zustand, minute);

    double KernMeter(int i) => Kern[i] switch
    {
        KarrenZustand.ZumMarkt => Profil[i].Hin.WegBei(KernMinute[i]) * Laenge,
        KarrenZustand.ZumBetrieb => (1 - Profil[i].Zurueck.WegBei(KernMinute[i])) * Laenge,
        KarrenZustand.AmMarkt => Laenge,
        _ => 0,
    };

    /// <summary>Rechnet Wagen <paramref name="i"/> in diesem Bild, wie das Spiel (eine Spielminute je Sekunde).</summary>
    public Bildschrittergebnis Schritt(int i, float dt, bool pause = false)
    {
        var (hin, zurueck) = Profil[i];
        var neu = !_da[i];
        var alt = Stand[i];
        var imBild = ImBild(alt.Meter);
        var abgeglichen = neu;
        if (neu) Zug[i].Abgleichen(Kern[i], KernMeter(i) / Laenge, hin, zurueck);
        else
        {
            Zug[i].Weiter(pause ? 0 : dt, Kern[i], hin, zurueck);
            if (!imBild && !ImBild((float)Math.Min(KernMeter(i), Halt(i)))) { Zug[i].Abgleichen(Kern[i], KernMeter(i) / Laenge, hin, zurueck); abgeglichen = true; }
        }
        var reihe = new Nachbar?[Typen.Length];
        for (var j = 0; j < Typen.Length; j++)
            if (j != i)
                reihe[j] = new Nachbar(Typen[j], Stand[j].Phase, Stand[j].Meter, Stand[j].Deckkraft, Bereich[j], _da[j] ? Linie?.Invoke(j) : null,
                    Kern[j] == KarrenZustand.ZumMarkt, Kern[j] == KarrenZustand.ZumBetrieb, (float)KernMeter(j), _da[j]);
        var v = Math.Max(Meterjesekunde(Typen[i]) * Tempo, 1f);
        var bild = new Fahrbild(Weg, Laenge, Spur, Deichsel[i], BereichVon(i, true), BereichVon(i, false), pause ? 0f : v * dt, v, dt, pause);
        var zugMeter = Zug[i].Etappe == Etappe.Hof ? 0f : (float)Zug[i].Weg(hin, zurueck) * Laenge;
        var e = Karrenblende.Fahren(alt, Zug[i], zugMeter, Typen[i], i, reihe, bild, neu, abgeglichen, imBild, ImBild);
        (Stand[i], Bereich[i], _da[i], Letztes[i]) = (e.Fahrt, e.Bereich, true, e);
        Pruefen(i, alt, e, neu, v * dt);
        return e;
    }

    void Pruefen(int i, Bildfahrt alt, Bildschrittergebnis e, bool neu, float schritt)
    {
        var wer = $"{string.Join("+", Typen)} auf {Laenge:F0} m, Tempo {Tempo}, Bild {Bild}, Wagen {i} {e.Fahrt.Phase} bei {e.Fahrt.Meter:F2} m";
        var (vorher, jetzt) = (alt.Deckkraft, e.Fahrt.Deckkraft);
        if (vorher > 0 && jetzt > 0 && ImBild(alt.Meter))
        {
            Pruefe.Wahr(alt.Phase == e.Fahrt.Phase, $"{wer}: wechselt im Bild die Richtung ({alt.Phase})");
            var weiter = (e.Fahrt.Meter - alt.Meter) * (e.Fahrt.ZumMarkt ? 1 : -1);
            Pruefe.Wahr(weiter >= -0.0001f, $"{wer}: setzt zurück ({weiter:F3} m)");
            Pruefe.Wahr(weiter <= schritt + 0.001f, $"{wer}: springt ({weiter:F2} m)");
        }
        if (vorher <= 0 && jetzt > 0) Ereignisse.Add((i, e.Fahrt.ZumMarkt, true, e.Fahrt.Meter, Bild));
        if (vorher > 0 && jetzt <= 0) Ereignisse.Add((i, alt.ZumMarkt, false, alt.Meter, Bild));
        if (jetzt <= 0) return;
        var ich = Karrenabstand.KarrenGespann(Typen[i]);
        for (var j = 0; j < Typen.Length; j++)
        {
            if (j == i || !_da[j] || Stand[j].Deckkraft <= 0) continue;
            var er = Karrenabstand.KarrenGespann(Typen[j]);
            var d = Stand[j].Meter - e.Fahrt.Meter;
            if (Stand[j].ZumMarkt == e.Fahrt.ZumMarkt)
            {
                var ichVorn = e.Fahrt.ZumMarkt ? d < 0 : d > 0;
                var luft = Math.Abs(d) - (ichVorn ? ich.Hinten + er.Vorn : ich.Vorn + er.Hinten);
                KleinsteLuft = Math.Min(KleinsteLuft, luft);
                Pruefe.Wahr(luft > 0, $"{wer}: steckt in Wagen {j} bei {Stand[j].Meter:F2} m");
            }
            else if (vorher <= 0 && !neu && ImBild(alt.Meter)) // er blendet ein: kein Entgegenkommender steht an dieser Stelle
            {
                var frei = e.Fahrt.ZumMarkt ? d - Karrenblende.HofHeim(Typen[j]) - Karrenblende.HofHeim(Typen[i]) : -d - Karrenblende.HofHeim(Typen[j]) - Karrenblende.HofHeim(Typen[i]);
                Pruefe.Wahr(frei > 0, $"{wer}: blendet in Wagen {j} ein, der bei {Stand[j].Meter:F2} m entgegenkommt");
            }
        }
    }

    /// <summary>
    /// Der Kern fährt jeden Wagen <paramref name="fahrten"/>-mal hin und heim, ohne auf das Bild zu warten: Abfahrt nach <paramref name="start"/>, am Markt
    /// <paramref name="markt"/>, am Hof <paramref name="hof"/> Sekunden. Läuft, bis das Bild alle Wagen am Hof hat.
    /// </summary>
    public void Laufen(double[] start, double markt, double hof, int fahrten, float dt = 1f / 30)
    {
        var offen = Typen.Select(_ => fahrten).ToArray();
        var warten = (double[])start.Clone();
        for (Bild = 0; Bild < 30 * 60 * 90; Bild++)
        {
            for (var i = 0; i < Typen.Length; i++)
            {
                KernMinute[i] += dt;
                if (Kern[i] == KarrenZustand.AmBetrieb && offen[i] > 0 && KernMinute[i] >= warten[i]) { KernSetzen(i, KarrenZustand.ZumMarkt); offen[i]--; warten[i] = hof; }
                else if (Kern[i] == KarrenZustand.ZumMarkt && KernMinute[i] >= Profil[i].Hin.Dauer) KernSetzen(i, markt > 0 ? KarrenZustand.AmMarkt : KarrenZustand.ZumBetrieb);
                else if (Kern[i] == KarrenZustand.AmMarkt && KernMinute[i] >= markt) KernSetzen(i, KarrenZustand.ZumBetrieb);
                else if (Kern[i] == KarrenZustand.ZumBetrieb && KernMinute[i] >= Profil[i].Zurueck.Dauer) KernSetzen(i, KarrenZustand.AmBetrieb);
            }
            for (var i = 0; i < Typen.Length; i++) Schritt(i, dt);
            if (offen.All(o => o == 0) && Kern.All(k => k == KarrenZustand.AmBetrieb) && Zug.All(z => z.Etappe == Etappe.Hof && !z.FahrtOffen)
                && Enumerable.Range(0, Typen.Length).All(i => Stand[i].Phase == Karrenphase.Hof && Stand[i].Fahrt == Zug[i].Fahrt)) return;
        }
        throw new InvalidOperationException($"{string.Join("+", Typen)} auf {Laenge:F0} m, Tempo {Tempo}: nicht alle kommen heim ({string.Join(", ", Stand)})");
    }

    /// <summary>
    /// Jeder Wagen zeigt genau <paramref name="fahrten"/>-mal: am Hof ein, am Halt aus, am Halt ein, am Hof aus – in dieser Folge. Eine Fahrt ohne gezeigtes Stück fehlt ganz.
    /// Nie mehr, als der Kern fährt (keine Geisterfahrt), und keine Heimfahrt weniger.
    /// </summary>
    public void FolgePruefen(int fahrten)
    {
        for (var i = 0; i < Typen.Length; i++)
        {
            var folge = Ereignisse.Where(e => e.Wagen == i).ToList();
            var wer = $"{string.Join("+", Typen)} auf {Laenge:F0} m, Tempo {Tempo}, Wagen {i}: {string.Join(" ", folge.Select(e => $"{(e.Hin ? "hin" : "heim")}-{(e.Ein ? "ein" : "aus")}@{e.Meter:F1}"))}";
            var soll = new List<(bool Hin, bool Ein, float Meter)>();
            for (var f = 0; f < fahrten; f++)
                foreach (var hin in new[] { true, false })
                {
                    var (von, bis) = BereichVon(i, hin);
                    if (bis - von < 0.05f) continue;
                    soll.Add((hin, true, hin ? von : bis));
                    soll.Add((hin, false, hin ? bis : von));
                }
            Pruefe.Gleich(soll.Count, folge.Count, wer);
            var genau = 0.1f + Math.Max(1f, Meterjesekunde(Typen[i]) * Tempo) / 30 * 1.5f; // ein Bild Weg
            for (var k = 0; k < soll.Count; k++)
                Pruefe.Wahr(folge[k].Hin == soll[k].Hin && folge[k].Ein == soll[k].Ein && Math.Abs(folge[k].Meter - soll[k].Meter) <= genau || !folge[k].Ein && folge[k].Hin == soll[k].Hin && !soll[k].Ein && !soll[k].Hin && folge[k].Meter <= soll[k].Meter,
                    $"{wer}; Nummer {k} soll {(soll[k].Hin ? "hin" : "heim")}-{(soll[k].Ein ? "ein" : "aus")} bei {soll[k].Meter:F1} m");
        }
    }
}

/// <summary>
/// KW-14 und KW-16: Mehrere Wagen eines Betriebs, gleiche und gemischte Karrenarten, zugleich und versetzt losgeschickt, auf kurzen und langen Wegen, langsam und schnell
/// (<see cref="Karrenspiel"/>): Jede Fahrt des Kerns ist im Bild genau einmal zu sehen, jeder blendet nur am Hof und am Halt aus und ein, keiner im anderen.
/// </summary>
public static class KarrenblendeReihenfolgeTests
{
    const string H = "Handkarren", P = "Pferdekarren", G = "Großer Pferdekarren";

    public static IEnumerable<(string, Action)> Alle()
    {
        foreach (var typ in new[] { H, P, G })
            yield return ($"Karrenreihe: drei Mal {typ}, zugleich losgeschickt: hin blenden 2, 1, 0 ein, heim 0, 1, 2 (KW-14)", () =>
            {
                var spiel = new Karrenspiel([typ, typ, typ], 76.3f);
                spiel.Laufen([0, 0, 0], 30, 0, 1);
                spiel.FolgePruefen(1);
                string Folge(bool hin) => string.Join(",", spiel.Ereignisse.Where(e => e.Hin == hin && e.Ein).Select(e => e.Wagen));
                Pruefe.Gleich("2,1,0", Folge(true), "hin");
                Pruefe.Gleich("0,1,2", Folge(false), "heim");
            });
        foreach (var typen in new[] { new[] { H, P }, new[] { P, H }, new[] { P, G }, new[] { G, P }, new[] { H, G, P }, new[] { G, H, H }, new[] { G, G, G }, new[] { P, P, P } })
            foreach (var tempo in new[] { 1f, 8f })
                yield return ($"Karrenreihe: {string.Join(" + ", typen)}, Tempo {tempo}, zugleich und versetzt, 15 bis 120 m: jede Fahrt genau einmal zu sehen, keiner im anderen (KW-16)",
                    () => Mischen(typen, tempo));
        yield return ("Karrenreihe: kommt die niedrigere Nummer zuerst am Halt an, blendet sie nicht am Hof noch einmal ein (Geisterfahrt, KW-16)", () =>
        {
            var spiel = new Karrenspiel([P, G], 60);
            spiel.Laufen([0, 25], 200, 0, 1); // Wagen 0 steht längst am Halt, wenn Wagen 1 ankommt
            spiel.FolgePruefen(1);
        });
        yield return ("Karrenreihe: ist der Kern schon wieder daheim, bevor das Bild am Halt drankam, fährt der Wagen im Bild trotzdem heim (KW-16)", () =>
        {
            var spiel = new Karrenspiel([G, G, G], 20, 8);
            spiel.Laufen([0, 0, 0], 0, 5, 1);
            spiel.FolgePruefen(1);
            Pruefe.Gleich(3, spiel.Ereignisse.Count(e => !e.Hin && e.Ein), "Heimfahrten");
        });
        yield return ("Karrenreihe: hinkt das Bild dem Kern um ganze Fahrten nach, zeigt es ganze Fahrten, nie eine halbe, und holt wieder auf", () =>
        {
            var spiel = new Karrenspiel([G, G, G], 40, 8);
            spiel.Laufen([0, 0, 0], 0, 0.5, 6);
            for (var i = 0; i < 3; i++)
            {
                var folge = spiel.Ereignisse.Where(e => e.Wagen == i).ToList();
                Pruefe.Wahr(folge.Count % 4 == 0 && folge.Count is > 0 and <= 24, $"Wagen {i}: {folge.Count} Blenden");
                for (var k = 0; k < folge.Count; k++) Pruefe.Wahr(folge[k].Hin == k % 4 < 2 && folge[k].Ein == (k % 2 == 0), $"Wagen {i}, Blende {k}");
            }
        });
        yield return ("Karrenreihe: beim Laden eines Spiels stehen Wagen, die der Kern an derselben Stelle hat, gleich auf Abstand (KW-16)", Laden);
        yield return ("Karrenreihe: in der Pause fährt keiner los, und keiner bewegt sich", () =>
        {
            var spiel = new Karrenspiel([P, P], 60);
            spiel.Schritt(0, 0.03f); spiel.Schritt(1, 0.03f);
            spiel.KernSetzen(0, KarrenZustand.ZumMarkt); spiel.KernSetzen(1, KarrenZustand.ZumMarkt);
            for (var b = 0; b < 200; b++) for (var i = 0; i < 2; i++) spiel.Schritt(i, 0.03f); // der erste fährt, der andere wartet am Hof
            var vorher = spiel.Stand.Select(s => s.Meter).ToArray();
            for (var b = 0; b < 200; b++) for (var i = 0; i < 2; i++) spiel.Schritt(i, 0.03f, pause: true);
            Pruefe.Gleich(1f, spiel.Stand[1].Deckkraft, "der erste blendet zu Ende ein");
            Pruefe.Gleich(0f, spiel.Stand[0].Deckkraft, "der andere wartet verborgen");
            Pruefe.Gleich(vorher[1], spiel.Stand[1].Meter, "steht");
        });
        yield return ("Karrenreihe: sieht keiner hin, folgt das Bild dem Kern; kommt der Wagen ins Bild, ist er da und fährt zu Ende", () =>
        {
            var spiel = new Karrenspiel([P, P], 100) { ImBild = m => m > 50 };
            spiel.Laufen([0, 0], 20, 0, 2);
            foreach (var e in spiel.Ereignisse.Where(e => e.Meter > 51)) Pruefe.Wahr(e.Meter >= spiel.Halt(e.Wagen) - 0.2f, $"Blende im Bild nur am Halt, nicht bei {e.Meter:F1} m");
            Pruefe.Gleich(8, spiel.Ereignisse.Count(e => e.Meter > 51), "je Wagen und Fahrt einmal aus und einmal ein am Halt");
        });
        yield return ("Karrenblende: ein Wagen, der außerhalb des Bildes wartete und ins Bild springt, blendet ein (KW-14)", VonAussen);
        yield return ("Karrenblende: die Ladung bleibt die der gezeigten Fahrt, auch wenn der Kern schon weiter ist (KW-14)", () =>
        {
            int L(Karrenphase p, bool hin, bool heim, float deck, int gezeigt) => Karrenblende.Ladung(p, hin, heim, 0, deck, gezeigt, 3, 2);
            Pruefe.Gleich(4, L(Karrenphase.Hin, false, false, 1f, 4), "hin im Bild, Kern lädt am Ziel ab");
            Pruefe.Gleich(4, L(Karrenphase.Hin, false, true, 0.3f, 4), "hin blendet aus, Kern schon auf der Heimfahrt");
            Pruefe.Gleich(4, L(Karrenphase.Heim, false, false, 1f, 4), "heim im Bild, Kern schon am Betrieb");
            Pruefe.Gleich(4, L(Karrenphase.Heim, true, false, 1f, 4), "heim im Bild, Kern schon wieder unterwegs zum Markt");
            Pruefe.Gleich(0, L(Karrenphase.Hin, true, false, 1f, 4), "gleiche Fahrt: Überfall unterwegs zeigt sofort");
            Pruefe.Gleich(0, L(Karrenphase.Heim, false, true, 1f, 4), "gleiche Heimfahrt");
            Pruefe.Gleich(3, L(Karrenphase.Hin, false, false, 0f, 0), "blendet erst ein, wenn der Kern schon verkauft hat: Ware der Hinfahrt");
            Pruefe.Gleich(2, L(Karrenphase.Heim, false, false, 0f, 0), "blendet erst heim ein, wenn der Kern schon abgeladen hat: Ware der Heimfahrt");
            Pruefe.Gleich(0, L(Karrenphase.Halt, false, false, 0f, 4), "ausgeblendet gilt der Kern");
        });
        yield return ("Karrenblende: ein Wagen im Bild springt nie, auch wenn der Kern weit voraus ist, und setzt nie zurück (KW-14)", () =>
        {
            Pruefe.Gleich(21f, Karrenblende.Vorwaerts(21.5f, 0f, 0.5f, false), "heim, Kern schon am Hof (vorher ab 12 m Abstand gesprungen)");
            Pruefe.Gleich(4.5f, Karrenblende.Vorwaerts(4f, 80f, 0.5f, true), "hin, Kern schon am Halt");
            Pruefe.Gleich(4.2f, Karrenblende.Vorwaerts(4f, 4.2f, 0.5f, true), "nicht über das Ziel hinaus");
            Pruefe.Gleich(4f, Karrenblende.Vorwaerts(4f, 2f, 0.5f, true), "hin nie zurück");
            Pruefe.Gleich(20f, Karrenblende.Vorwaerts(20f, 35f, 0.5f, false), "heim nie zurück");
        });
    }

    static void Mischen(string[] typen, float tempo)
    {
        foreach (var laenge in new[] { 15f, 40f, 120f })
            foreach (var versatz in new[] { 0.0, 3, 12, 40 })
                foreach (var niedrigeZuerst in new[] { true, false })
                    foreach (var markt in new[] { 0.0, 8, 60 })
                    {
                        var spiel = new Karrenspiel(typen, laenge, tempo);
                        // Am Hof steht jeder so lange, dass das Bild jede Fahrt zu Ende zeigen kann, bevor der Kern die nächste beginnt (sonst lässt es ganze Fahrten aus)
                        spiel.Laufen(typen.Select((_, i) => versatz * (niedrigeZuerst ? i : typen.Length - 1 - i)).ToArray(), markt, 400, 2);
                        spiel.FolgePruefen(2);
                    }
    }

    static void Laden()
    {
        foreach (var typen in new[] { new[] { P, P, P }, new[] { G, P, H }, new[] { G, G, G } })
            foreach (var heim in new[] { false, true })
                foreach (var minute in new[] { 1.0, 12, 30, 60 })
                {
                    var spiel = new Karrenspiel(typen, 76.3f);
                    for (var i = 0; i < 3; i++) spiel.KernSetzen(i, heim ? KarrenZustand.ZumBetrieb : KarrenZustand.ZumMarkt, minute);
                    var erster = Enumerable.Range(0, 3).Select(i => spiel.Schritt(i, 1f / 30).Fahrt).ToArray(); // prüft schon, dass keiner im anderen steckt
                    for (var b = 0; b < 30 * 5; b++) for (var i = 0; i < 3; i++) spiel.Schritt(i, 1f / 30);
                    for (var i = 0; i < 3; i++)
                        if (erster[i].Deckkraft > 0 && spiel.Stand[i].Deckkraft > 0 && spiel.Stand[i].Phase == erster[i].Phase)
                            Pruefe.Wahr(Math.Abs(spiel.Stand[i].Meter - erster[i].Meter) > 2f, $"{string.Join("+", typen)} Minute {minute}, heim {heim}: Wagen {i} steht nach dem Laden");
                }
    }

    // Der Wagen wartet unbeobachtet, der Kern ist weiter: Im Bild steht er mit einem Sprung an der neuen Stelle. Dort muss er einblenden (KW-14, blende4).
    static void VonAussen()
    {
        const float dt = 1f / 60;
        foreach (var vorher in new[] { 0f, 1f }) // verborgen am Halt bzw. unterwegs außerhalb des Bildes schon ganz da
        {
            var deck = Karrenblende.Bildschritt(vorher, true, dt, false, false, true, 25f);
            Pruefe.Wahr(deck is > 0f and < 0.05f, $"nach dem Sprung ins Bild fast verborgen statt {deck:F2} (vorher {vorher})");
            var bilder = 1;
            while (deck < 1f) { deck = Karrenblende.Bildschritt(deck, true, dt, false, true, true, 0f); bilder++; }
            Pruefe.Wahr(bilder is >= 59 and <= 61, $"Einblenden {bilder} Bilder");
        }
        Pruefe.Gleich(1f, Karrenblende.Bildschritt(0f, true, dt, false, false, false, 25f), "unbeobachtet sofort");
        Pruefe.Gleich(0f, Karrenblende.Bildschritt(1f, false, dt, false, false, false, 25f), "unbeobachtet sofort weg");
        Pruefe.Gleich(1f, Karrenblende.Bildschritt(0f, true, dt, true, false, true, 0f), "beim ersten Setzen gleich da");
        Pruefe.Gleich(1f, Karrenblende.Bildschritt(1f, true, dt, false, false, true, 0f), "rollt er herein, bleibt er ganz da");
        Pruefe.Gleich(0f, Karrenblende.Bildschritt(1f, false, dt, false, false, true, 25f), "springt er an sein Ziel, erscheint er dort nicht mehr");
    }
}
