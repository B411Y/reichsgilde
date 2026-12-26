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
    public readonly Vector2[] Weg, Weg2;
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
    /// <summary>Die Schranke der offenen Klappbrücke je Richtung (Meter); null: zu.</summary>
    public Func<bool, float?>? Schranke;
    /// <summary>Liegt diese Stelle im sichtbaren Ausschnitt?</summary>
    public Func<float, bool> ImBild = _ => true;
    /// <summary>Jedes Ein- und Ausblenden: Wagen, Richtung, ein oder aus, Stelle und Bild.</summary>
    public readonly List<(int Wagen, bool Hin, bool Ein, float Meter, int Bild)> Ereignisse = new();
    /// <summary>Wartet der Kern mit diesem Wagen nachts am Tor?</summary>
    public readonly bool[] Tor;
    /// <summary>Ziel der Fahrt (0 Markt, 1 Hafen: gleich langer Weg vom selben Hof in eine andere Richtung): im Kern und im Bild.</summary>
    public readonly int[] KernZiel, BildZiel;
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
        (Tor, KernZiel, BildZiel) = (new bool[n], new int[n], new int[n]);
        Weg2 = Weg.Select(p => Weg[0] + new Vector2(-(p - Weg[0]).Y, (p - Weg[0]).X)).ToArray();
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
        if (BildZiel[i] != KernZiel[i] && !Karrenblende.AlterWegBleibt(alt.Phase, imBild, ImBild((float)Math.Min(KernMeter(i), Halt(i)))))
        {
            Pruefe.Wahr(alt.Deckkraft <= 0 || !imBild, $"{string.Join("+", Typen)}, Bild {Bild}, Wagen {i}: springt bei {alt.Meter:F1} m auf einen anderen Weg");
            BildZiel[i] = KernZiel[i];
        }
        var abgeglichen = neu;
        if (neu) Zug[i].Abgleichen(Kern[i], KernMeter(i) / Laenge, hin, zurueck, Tor[i]);
        else
        {
            Zug[i].Weiter(pause ? 0 : dt, Kern[i], hin, zurueck, Tor[i]);
            if (!imBild && !ImBild((float)Math.Min(KernMeter(i), Halt(i)))) { Zug[i].Abgleichen(Kern[i], KernMeter(i) / Laenge, hin, zurueck, Tor[i]); abgeglichen = true; }
        }
        var reihe = new Nachbar?[Typen.Length];
        for (var j = 0; j < Typen.Length; j++)
            if (j != i)
                reihe[j] = new Nachbar(Typen[j], Stand[j].Phase, Stand[j].Meter, Stand[j].Deckkraft, Bereich[j], _da[j] ? Linie?.Invoke(j) : null,
                    Kern[j] == KarrenZustand.ZumMarkt, Karrenblende.KernHeim(Kern[j], Tor[j]), (float)KernMeter(j), _da[j],
                    Math.Max(Meterjesekunde(Typen[j]) * Tempo, 1f), BildZiel[j] != BildZiel[i]);
        var v = Math.Max(Meterjesekunde(Typen[i]) * Tempo, 1f);
        var bild = new Fahrbild(BildZiel[i] == 0 ? Weg : Weg2, Laenge, Spur, Deichsel[i], BereichVon(i, true), BereichVon(i, false), pause ? 0f : v * dt, v, dt, pause, Schranke?.Invoke(alt.ZumMarkt));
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
            if (BildZiel[j] != BildZiel[i])
            {
                // Anderes Ziel, derselbe Hof: Wer dort einblendet, hat den Platz für sich
                if (vorher <= 0 && !neu && e.Fahrt.ZumMarkt)
                    Pruefe.Wahr(d - Karrenblende.HofHeim(Typen[j]) - Karrenblende.HofHeim(Typen[i]) > 0, $"{wer}: blendet am Hof in Wagen {j} ein, der zu einem anderen Ziel gehört ({Stand[j].Meter:F2} m)");
                continue;
            }
            if (Stand[j].ZumMarkt == e.Fahrt.ZumMarkt)
            {
                var ichVorn = e.Fahrt.ZumMarkt ? d < 0 : d > 0;
                var luft = Math.Abs(d) - (ichVorn ? ich.Hinten + er.Vorn : ich.Vorn + er.Hinten);
                KleinsteLuft = Math.Min(KleinsteLuft, luft);
                Pruefe.Wahr(luft > 0, $"{wer}: steckt in Wagen {j} bei {Stand[j].Meter:F2} m");
            }
            else if (jetzt < 1 && jetzt > vorher && ImBild(alt.Meter) && (vorher <= 0 && !neu || Spur < 0.5f) || neu && Spur < 0.5f) // solange er einblendet, steht kein Entgegenkommender an dieser Stelle
            {
                var frei = e.Fahrt.ZumMarkt ? d - Karrenblende.HofHeim(Typen[j]) - Karrenblende.HofHeim(Typen[i]) : -d - Karrenblende.HofHeim(Typen[j]) - Karrenblende.HofHeim(Typen[i]);
                var vorbei = (e.Fahrt.ZumMarkt ? -d : d) - Karrenblende.HofHin(Typen[j]) - Karrenblende.HofHin(Typen[i]);
                Pruefe.Wahr(frei > 0 || vorbei > 0, $"{wer}: blendet in Wagen {j} ein, der bei {Stand[j].Meter:F2} m entgegenkommt");
            }
        }
    }

    /// <summary>So viele Sekunden weiter, ohne dass sich im Kern etwas ändert.</summary>
    public void Laeuft(float sekunden, float dt = 1f / 30)
    {
        for (var t = 0f; t < sekunden; t += dt, Bild++)
            for (var i = 0; i < Typen.Length; i++) { KernMinute[i] += dt; Schritt(i, dt); }
    }

    /// <summary>
    /// Der Kern fährt jeden Wagen <paramref name="fahrten"/>-mal hin und heim, ohne auf das Bild zu warten: Abfahrt nach <paramref name="start"/>, am Markt
    /// <paramref name="markt"/>, am Hof <paramref name="hof"/> Sekunden. Läuft, bis das Bild alle Wagen am Hof hat.
    /// </summary>
    public void Laufen(double[] start, double markt, double hof, int fahrten, float dt = 1f / 30, Func<int, float>? dauer = null)
    {
        var offen = Typen.Select(_ => fahrten).ToArray();
        var warten = (double[])start.Clone();
        for (Bild = 0; Bild < 30 * 60 * 90; Bild++)
        {
            if (dauer is not null) dt = dauer(Bild);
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
    public void FolgePruefen(int fahrten, float dt = 1f / 30)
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
            var genau = 0.1f + Math.Max(1f, Meterjesekunde(Typen[i]) * Tempo) * dt * 1.5f; // ein Bild Weg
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
        yield return ("Karrenreihe: wartet einer nachts am Tor, fährt der andere trotzdem heim (KW-16c)", () =>
        {
            var spiel = new Karrenspiel([P, P], 40);
            spiel.Laeuft(5);
            spiel.KernSetzen(0, KarrenZustand.ZumMarkt); spiel.KernSetzen(1, KarrenZustand.ZumMarkt);
            spiel.Laeuft(120);
            Pruefe.Wahr(spiel.Stand.All(s => s.Phase == Karrenphase.Halt), "beide am Halt");
            spiel.KernSetzen(0, KarrenZustand.ZumBetrieb); spiel.KernSetzen(1, KarrenZustand.ZumBetrieb);
            spiel.Tor[0] = true;
            spiel.Laeuft(60);
            Pruefe.Gleich(Karrenphase.Hof, spiel.Stand[1].Phase, "Wagen 1 ist heimgefahren");
            Pruefe.Gleich(Karrenphase.Halt, spiel.Stand[0].Phase, "Wagen 0 wartet verborgen am Halt");
            spiel.Tor[0] = false;
            spiel.Laeuft(60);
            spiel.FolgePruefen(1);
        });
        foreach (var (typen, tempo) in new[] { (new[] { P, P }, 1f), (new[] { H, G }, 1f), (new[] { G, P, H }, 8f) })
            yield return ($"Karrenreihe: {string.Join(" + ", typen)}, Tempo {tempo}: Wagen zum Markt und zum Hafen blenden am selben Hof nicht ineinander ein (KW-16c)", () =>
            {
                foreach (var versatz in new[] { 0.0, 2, 9, 40, 75, 110 })
                {
                    var spiel = new Karrenspiel(typen, 60, tempo);
                    spiel.KernZiel[0] = spiel.BildZiel[0] = 1;
                    spiel.Laufen(typen.Select((_, i) => i * versatz).ToArray(), 8, 400, 2);
                    spiel.FolgePruefen(2);
                }
            });
        yield return ("Karrenreihe: Umland, eine Spur für beide Richtungen, Tempo 8: Wer losfährt, trifft beim Einblenden keinen Entgegenkommenden (KW-16c)", () =>
        {
            foreach (var typen in new[] { new[] { P, P }, new[] { G, G }, new[] { H, G, P } })
                foreach (var laenge in new[] { 40f, 100f })
                    for (var versatz = 0.0; versatz < 40; versatz += 0.5)
                    {
                        var spiel = new Karrenspiel(typen, laenge, 8, spur: 0);
                        spiel.Laufen(typen.Select((_, i) => i * versatz).ToArray(), 0, 100, 1);
                        spiel.FolgePruefen(1);
                    }
        });
        yield return ("Karrenreihe: Umland, Spiel geladen: Entgegenkommende an derselben Stelle stehen nicht ineinander (KW-16c)", () =>
        {
            foreach (var typen in new[] { new[] { P, P }, new[] { G, H }, new[] { G, G } })
                for (var minute = 5.0; minute < 70; minute += 5)
                {
                    var spiel = new Karrenspiel(typen, 100, spur: 0);
                    spiel.KernSetzen(0, KarrenZustand.ZumMarkt, minute);
                    spiel.KernSetzen(1, KarrenZustand.ZumBetrieb, spiel.Profil[1].Zurueck.Dauer - minute * Karrenspiel.Meterjesekunde(typen[0]) / Karrenspiel.Meterjesekunde(typen[1]));
                    spiel.Laeuft(40); // prüft jedes Bild
                    Pruefe.Wahr(spiel.Stand.All(s => s.Deckkraft >= 1f || s.Phase is Karrenphase.Hof or Karrenphase.Halt || s.Deckkraft < 1f && s.Meter < 12 || s.Meter > 88), $"{typen[0]}+{typen[1]} Minute {minute}: beide wieder zu sehen ({spiel.Stand[0]}, {spiel.Stand[1]})");
                }
        });
        yield return ("Karrenreihe: schickt der Kern den Wagen schon zum Hafen, während das Bild noch vom Markt heimfährt, bleibt er auf seinem Weg (KW-16c)", () =>
        {
            var spiel = new Karrenspiel([P], 60);
            spiel.Laeuft(1);
            spiel.KernSetzen(0, KarrenZustand.ZumMarkt);
            spiel.Laeuft(90);
            spiel.KernSetzen(0, KarrenZustand.ZumBetrieb);
            spiel.Laeuft(30);
            Pruefe.Wahr(spiel.Stand[0] is { Phase: Karrenphase.Heim, Deckkraft: 1f }, "unterwegs heim");
            spiel.KernZiel[0] = 1;
            spiel.KernSetzen(0, KarrenZustand.AmBetrieb); spiel.Laeuft(0.1f);
            spiel.KernSetzen(0, KarrenZustand.ZumMarkt);
            spiel.Laeuft(20);
            Pruefe.Gleich(0, spiel.BildZiel[0], "noch auf dem alten Weg");
            spiel.Laeuft(60);
            Pruefe.Gleich(1, spiel.BildZiel[0], "auf dem neuen Weg");
            Pruefe.Wahr(spiel.Stand[0] is { Phase: Karrenphase.Hin, Fahrt: 2 }, $"zweite Fahrt: {spiel.Stand[0]}");
        });
        yield return ("Karrenreihe: große Zeitschritte (120 ms je Bild, Tempo 32) verschlucken keine Fahrt (KW-16c)", () =>
        {
            foreach (var typen in new[] { new[] { G }, new[] { P }, new[] { H }, new[] { G, G, G } })
                foreach (var laenge in new[] { 12f, 15f, 40f, 120f })
                {
                    var spiel = new Karrenspiel(typen, laenge, 32);
                    spiel.Laufen(typen.Select(_ => 0.0).ToArray(), 2, 60, 3, 0.12f);
                    spiel.FolgePruefen(3, 0.12f);
                }
        });
        yield return ("Karrenreihe: schwankende Bildzeiten (5 bis 120 ms): jede Fahrt genau einmal, kein Sprung, keiner im anderen (KW-16c)", () =>
        {
            foreach (var typen in new[] { new[] { G, G, G }, new[] { H, P, G } })
                foreach (var tempo in new[] { 1f, 8f, 32f })
                    foreach (var startwert in new[] { 1, 2, 3, 4 })
                    {
                        var zufall = new Random(startwert);
                        var spiel = new Karrenspiel(typen, 50, tempo);
                        spiel.Laufen([0, 4, 9], 6, 400, 2, dauer: _ => zufall.Next(5) == 0 ? 0.12f : 0.005f + 0.03f * zufall.NextSingle());
                        spiel.FolgePruefen(2, 0.12f);
                    }
        });
        yield return ("Karrenreihe: hängt das Bild nach, hält der Wagen an der offenen Klappbrücke, auch wenn der Kern schon drüben ist (KW-16c)", () =>
        {
            var spiel = new Karrenspiel([P], 100) { Schranke = hin => hin ? 40f : 60f };
            spiel.Laeuft(1);
            spiel.KernSetzen(0, KarrenZustand.ZumMarkt);
            spiel.Laeuft(80);
            Pruefe.Wahr(Math.Abs(spiel.Stand[0].Meter - 40) < 0.01f, "an der Schranke");
            spiel.KernSetzen(0, KarrenZustand.ZumBetrieb);
            spiel.Laeuft(20);
            Pruefe.Wahr(Math.Abs(spiel.Stand[0].Meter - 40) < 0.01f, "auch wenn der Kern schon heimfährt");
            spiel.Schranke = null;
            spiel.Laeuft(20);
            Pruefe.Wahr(spiel.Stand[0].Meter > 50, "Brücke zu: er fährt weiter");
        });
        yield return ("Karrensonderfahrt: zum anderen Betrieb blendet der Wagen am Start ein und am Ziel aus und steht dort verborgen (KW-16c)", Sonderfahrt);
        yield return ("Karrenladung: verglichen wird die Nummer der Fahrt, nicht nur die Richtung (KW-16c)", LadungJeFahrt);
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

    static void Sonderfahrt()
    {
        foreach (var typ in new[] { H, P, G })
            foreach (var (dt, tempo) in new[] { (1f / 60, 1f), (0.12f, 32f) })
            {
                const float laenge = 60;
                var weg = new Vector2[] { new(0, 0), new(laenge, 0) };
                var halt = Karrenblende.Halt(typ, laenge);
                var v = Karrenspiel.Meterjesekunde(typ) * tempo;
                var bereich = Karrenblende.Bereich(weg, laenge, typ, true, halt, 4f);
                var bild = new Fahrbild(weg, laenge, 0.9f, 4f, bereich, bereich, v * dt, v, dt, false);
                var stand = new Bildfahrt(Karrenphase.Hof, -1, 0, 0);
                for (var fahrt = 1; fahrt <= 2; fahrt++) // hin zum anderen Betrieb; die zweite beginnt, während der Start noch belegt ist
                {
                    var (ein, aus, sprung) = (-1f, -1f, 0f);
                    for (var b = 0; b < 20000 && !(stand.Fahrt == fahrt && stand.Phase == Karrenphase.Halt); b++)
                    {
                        var kern = b * dt * v;
                        var alt = stand;
                        stand = Karrenblende.SonderFahren(stand, fahrt, Math.Min(kern, laenge), kern < laenge, typ, bild, false, true, _ => true, fahrt == 1 || b * dt > 3).Fahrt;
                        if (alt.Deckkraft <= 0 && stand.Deckkraft > 0) ein = stand.Meter;
                        if (alt.Deckkraft > 0 && stand.Deckkraft <= 0) aus = alt.Meter;
                        if (alt.Deckkraft > 0 && stand.Deckkraft > 0) sprung = Math.Max(sprung, Math.Abs(stand.Meter - alt.Meter));
                        Pruefe.Wahr(Math.Abs(stand.Deckkraft - alt.Deckkraft) <= dt / Karrenblende.Dauer + 0.001f, $"{typ}: erscheint oder verschwindet schlagartig ({alt.Deckkraft:F2} -> {stand.Deckkraft:F2})");
                    }
                    Pruefe.Wahr(Math.Abs(ein - bereich.Von) <= 0.1f + v * dt, $"{typ}: blendet am Start ein, nicht bei {ein:F1} m");
                    Pruefe.Wahr(Math.Abs(aus - halt) <= 0.1f + v * dt, $"{typ}: blendet am Ziel aus, nicht bei {aus:F1} m");
                    Pruefe.Wahr(sprung <= v * dt + 0.001f, $"{typ}: springt {sprung:F2} m");
                    for (var b = 0; b < 100; b++) stand = Karrenblende.SonderFahren(stand, fahrt, 0, false, typ, bild, false, true, _ => true, true).Fahrt;
                    Pruefe.Gleich(0f, stand.Deckkraft, "steht dort verborgen");
                }
            }
    }

    static void LadungJeFahrt()
    {
        var profil = new Fahrprofil(Karrentempo.Stuecke(null, _ => 1, 0, 0), 100, 1);
        var zug = new Karrenzug();
        var fuhre = new Karrenladung();
        int Zeigen(Karrenphase phase, int fahrt, KarrenZustand kern, int sorten, float deckkraft, int gezeigt, bool verweilt = false)
        {
            zug.Weiter(0, kern, profil, profil);
            return fuhre.Zeigen(new(phase, fahrt, 50, deckkraft), Karrenladung.KernFahrt(zug), kern == KarrenZustand.ZumMarkt && !verweilt, kern == KarrenZustand.ZumBetrieb, sorten, deckkraft, gezeigt, false);
        }
        Pruefe.Gleich(3, Zeigen(Karrenphase.Hin, 1, KarrenZustand.ZumMarkt, 3, 1, 3), "Hinfahrt 1 mit drei Sorten");
        Pruefe.Gleich(3, Zeigen(Karrenphase.Hin, 1, KarrenZustand.ZumMarkt, 0, 1, 3, verweilt: true), "der Kern hat verkauft, kauft nichts nach und verweilt am Markt: Das Bild fährt noch voll hin");
        Pruefe.Gleich(2, Zeigen(Karrenphase.Heim, 1, KarrenZustand.ZumBetrieb, 2, 1, 2), "Rückfahrt 1 mit zwei Sorten");
        Zeigen(Karrenphase.Heim, 1, KarrenZustand.AmBetrieb, 0, 1, 2);
        Pruefe.Gleich(2, Zeigen(Karrenphase.Heim, 1, KarrenZustand.ZumMarkt, 4, 1, 2), "der Kern ist schon auf Hinfahrt 2");
        Pruefe.Gleich(2, Zeigen(Karrenphase.Heim, 1, KarrenZustand.ZumBetrieb, 0, 1, 2), "der Kern fährt schon Rückfahrt 2, leer: Die sichtbare Rückfahrt 1 behält ihre Kisten");
        Pruefe.Gleich(2, Zeigen(Karrenphase.Heim, 1, KarrenZustand.ZumBetrieb, 0, 0, 0), "ebenso, wenn Rückfahrt 1 erst jetzt einblendet");
        Pruefe.Gleich(4, Zeigen(Karrenphase.Hin, 2, KarrenZustand.ZumBetrieb, 0, 0, 0), "Hinfahrt 2 blendet mit ihrer Ware ein");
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
