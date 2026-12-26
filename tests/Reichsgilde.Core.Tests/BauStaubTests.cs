using System.Numerics;

namespace Reichsgilde.Core.Tests;

static class BauStaubTests
{
    // Ein Haus von 6 × 8 m mit Satteldach (Traufe 5 m, First 8 m) in einem Gerüst von 7 × 9 m.
    static BauStaub.Hoehenfeld Haus(float b = 7, float t = 9, bool turm = false)
    {
        var feld = new BauStaub.Hoehenfeld(b, t);
        void Flaeche(float x0, float z0, float y0, float x1, float z1, float y1)
        {
            feld.Dreieck((x0, y0, z0), (x1, y1, z0), (x0, y0, z1));
            feld.Dreieck((x1, y1, z0), (x1, y1, z1), (x0, y0, z1));
        }
        float hx = b / 2 - 0.5f, hz = t / 2 - 0.5f;
        Flaeche(-hx, -hz, 5, 0, hz, 8);
        Flaeche(0, -hz, 8, hx, hz, 5);
        if (turm) Flaeche(hx - 3, -hz, 16, hx, -hz + 3, 16);
        return feld;
    }

    static readonly uint[] Schluessel = { BauStaub.Schluessel(1, true), BauStaub.Schluessel(7, true), BauStaub.Schluessel(23, true) };

    // ── Umbau: lockere Wolken an den Arbeitsstellen (BauStaub) ──
    static Staubwolken Neu(BauRohbauTests.Bau b, Arbeitsstelle[] stellen, uint schluessel) => new(stellen, schluessel, 2 * (b.Breite + b.Tiefe));

    static List<Staubwolken.Wolke> Leben(BauRohbauTests.Bau b, Arbeitsstelle[] stellen, uint schluessel, double sekunden, int stufe)
    {
        var w = Neu(b, stellen, schluessel);
        w.Setzen(b.Hoehe, sekunden, stufe);
        return w.Lebende;
    }

    static readonly Lazy<(BauRohbauTests.Bau Bau, Arbeitsstelle[] Stellen)[]> Umbauten = new(() =>
        BauRohbauTests.Bauten.Value.Select(b => (b, BauRohbauTests.StellenLesen(b, false))).ToArray());

    // ── Neubau: Staubhülle (BauHuelle) ──
    sealed record Huelle(float Breite, float Tiefe, float Hoehe, BauStaub.Hoehenfeld Feld, GeruestFeld[][] Seiten);

    // Gerüstfelder wie im Spiel (Stadtansicht.S2.cs, GeruestBauen).
    static Huelle Aus(BauStaub.Hoehenfeld feld, float breite, float tiefe, float hoehe, float[] lagen) => new(breite, tiefe, hoehe, feld,
        Enumerable.Range(0, 4).Select(i => BauGeruest.Seite(lagen, i, (f, stelle) =>
        {
            float lang = (i % 2 == 0 ? breite : tiefe) / 8 * (-3 + 2 * f + stelle);
            var ort = BauStellen.Nach[i] * ((i % 2 == 0 ? tiefe : breite) / 2) + Vector3.Cross(Vector3.UnitY, BauStellen.Nach[i]) * lang;
            return BauStaub.RandHoehe(feld, ort.X, ort.Z);
        })).ToArray());

    static readonly Lazy<Huelle[]> Huellen = new(() => BauRohbauTests.Bauten.Value.Select(b => Aus(b.Feld, b.Breite, b.Tiefe, b.Hoehe, b.Lagen)).ToArray());

    // Ein Winkelhaus in einem Gerüst von 10 × 10 m: Vorn rechts (x über −1, z über 0) ist Hof.
    static Huelle Winkelhaus()
    {
        var feld = new BauStaub.Hoehenfeld(10, 10);
        void Dach(float x0, float z0, float x1, float z1)
        {
            feld.Dreieck((x0, 6, z0), (x1, 6, z0), (x0, 6, z1));
            feld.Dreieck((x1, 6, z0), (x1, 6, z1), (x0, 6, z1));
        }
        Dach(-4.5f, -4.5f, 4.5f, 0);
        Dach(-4.5f, 0, -1, 4.5f);
        return Aus(feld, 10, 10, 6, new[] { 2.3f, 4.6f, 6.9f });
    }

    static List<Staubwolken.Wolke> Wolken(Huelle h, BauHuelle.Quelle[] quellen, uint schluessel, float anteil, double sekunden)
    {
        var liste = new List<Staubwolken.Wolke>();
        BauHuelle.Lebende(liste, quellen, h.Seiten, schluessel, BauHoehe.Schnitt(anteil, h.Hoehe), anteil, h.Breite, h.Tiefe, h.Hoehe, sekunden);
        return liste;
    }

    static BauHuelle.Quelle[] Quellen(Huelle h, int stufe, uint schluessel) => BauHuelle.Quellen(h.Feld, h.Breite, h.Tiefe, h.Hoehe, stufe, schluessel);

    // Jede Wolke über alle Bauten, Stufen, Baustände und eine Minute.
    static void Jede(IEnumerable<Huelle> huellen, Action<Huelle, Staubwolken.Wolke> pruefe)
    {
        foreach (var h in huellen)
            for (int stufe = 0; stufe < 4; stufe++)
                foreach (uint k in Schluessel)
                {
                    var quellen = Quellen(h, stufe, k);
                    foreach (float anteil in new[] { 0.02f, 0.1f, 0.3f, 0.55f, 0.8f, 0.87f })
                        for (double s = 0; s < 60; s += 1.1)
                            foreach (var w in Wolken(h, quellen, k, anteil, s)) pruefe(h, w);
                }
    }

    static bool Schwade(in Staubwolken.Wolke w) => w.Mass.X == 1.25f * w.Flug.Radius;

    // Gemessene Höchstzahlen über alle Bauten (Plätze der Hülle samt Schwaden).
    const int HoechstNiedrig = 380, HoechstMittel = 490, HoechstHoch = 600;
    // So weit vor der nächsten Hauswand liegt höchstens eine Wolkenmitte; der Hof dahinter (bis 5 m tief) bleibt frei.
    const float HofTiefe = 1.6f;

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Baustaub: Höhenfeld kennt Traufe, First und Turm", () =>
        {
            var feld = Haus(turm: true);
            Pruefe.Gleich(true, feld.Mittel(0, 2, 0.4f) > 7.4f);
            Pruefe.Gleich(true, Math.Abs(feld.Spitze(1.5f, -2.5f, 0.6f).Hoehe - 16) < 0.01f);
            Pruefe.Gleich(true, BauStaub.RandHoehe(feld, -3.5f, 2) < 8.1f);
            Pruefe.Gleich(0f, new BauStaub.Hoehenfeld(4, 4).Spitze(0, 0, 1).Hoehe);
        });
        yield return ("Staubhülle S2-21: während des Baus immer Staub, je Stufe höchstens so viele Wolken, wie Plätze bereitstehen; Niedrig am wenigsten", () =>
        {
            var meiste = new int[4];
            foreach (var h in Huellen.Value)
                for (int stufe = 0; stufe < 4; stufe++)
                    foreach (uint k in Schluessel)
                    {
                        var quellen = Quellen(h, stufe, k);
                        int plaetze = quellen.Length * BauHuelle.Glieder + BauHuelle.Schwadenplaetze(h.Breite, h.Tiefe);
                        foreach (float anteil in new[] { 0f, 0.3f, 0.55f, 0.85f })
                            for (double s = 0; s < 60; s += 1.1)
                            {
                                int n = Wolken(h, quellen, k, anteil, s).Count;
                                Pruefe.Wahr(n >= 5 && n <= plaetze, $"Stufe {stufe} bei {anteil}, {s:0.0} s: {n} von {plaetze} Wolken");
                                meiste[stufe] = Math.Max(meiste[stufe], n);
                            }
                    }
            Pruefe.Wahr(meiste[0] <= HoechstNiedrig && meiste[1] <= HoechstMittel && meiste[2] <= HoechstHoch && meiste[3] == meiste[2], $"meiste Wolken {string.Join(", ", meiste)}");
            Pruefe.Wahr(meiste[0] < meiste[1] && meiste[1] < meiste[2], $"meiste Wolken {string.Join(", ", meiste)}");
        });
        yield return ("Baustaub S2-16: Wolken entstehen am Werkstück, steigen, treiben und wachsen, werden stetig dünner und vergehen; keine gleicht der anderen", () =>
        {
            var dauern = new List<double>();
            var radien = new List<float>();
            foreach (uint k in Schluessel)
                for (long n = -5; n < 60; n++)
                {
                    BauStaub.Flug? erste = null, vorher = null;
                    double dauer = 0, beginn = BauStaub.Beginn(k, 1, n, 2);
                    for (double s = beginn - 1; s < beginn + 8.5; s += 0.02)
                    {
                        if (BauStaub.Wolke(k, 1, n, s, 2) is not { } f) continue;
                        dauer += 0.02;
                        // Das Spiel sucht nur so weit zurück.
                        Pruefe.Gleich(true, BauStaub.Nummer(k, 1, s, 2) - n is >= 0 and < BauStaub.MaxJePlatz);
                        if (vorher is { } v)
                        {
                            Pruefe.Gleich(true, f.Hoch >= v.Hoch && f.Radius >= v.Radius && Math.Abs(f.Deckung - v.Deckung) < 0.09f && Math.Abs(f.Laengs - v.Laengs) < 0.03f);
                            Pruefe.Gleich(true, f.Spitze == v.Spitze && f.Saat == v.Saat && f.Hell == v.Hell);
                        }
                        Pruefe.Gleich(true, f.Deckung is >= 0 and <= 1 && f.Spitze is >= BauStaub.Zart and <= BauStaub.Kraeftig);
                        erste ??= f;
                        vorher = f;
                    }
                    var (a, e) = (erste!.Value, vorher!.Value);
                    Pruefe.Gleich(true, a.Deckung < 0.02f && e.Deckung < 0.02f && e.Hoch > a.Hoch + 0.3f);
                    Pruefe.Gleich(true, Math.Abs(a.Laengs) < 1.15f && Math.Abs(a.Hoch) < 0.3f && a.Aussen < 1.45f);
                    dauern.Add(dauer);
                    radien.Add(e.Radius);
                }
            Pruefe.Gleich(true, dauern.Min() is > 3.5 and < 4.1 && dauern.Max() is > 6.5 and < 7.1);
            Pruefe.Gleich(true, radien.Min() is > 1.85f and < 2.2f && radien.Max() is > 3.9f and < 4.25f);
        });
        yield return ("Baustaub S2-21: beim Umbau staubt es an ein oder zwei Stellen auf dem Gerüst mit Abstand, die zweite gegenüber der ersten", () =>
        {
            Pruefe.Gleich(1, BauStaub.Plaetze(0));
            foreach (int stufe in new[] { 1, 2, 3 }) Pruefe.Gleich(BauStaub.MaxPlaetze, BauStaub.Plaetze(stufe));
            foreach (var (b, stellen) in Umbauten.Value)
                foreach (uint k in Schluessel)
                {
                    var gesehen = new HashSet<int>();
                    for (double s = 0; s < 90; s += 0.5)
                    {
                        var wahl = BauStaub.Belegung(k, stellen, b.Hoehe, s, 2);
                        gesehen.Add(wahl[0]);
                        Pruefe.Wahr(wahl.All(i => i >= 0 && stellen[i].Offen(b.Hoehe)), $"{b.Datei} {s:0.0} s: Stellen {string.Join(",", wahl)}");
                        var erste = stellen[wahl[0]];
                        if (stellen.Any(x => x.Seite == (erste.Seite + 2) % 4 && Vector3.Distance(x.Ort, erste.Ort) >= 3)) Pruefe.Gleich((erste.Seite + 2) % 4, stellen[wahl[1]].Seite);
                        Pruefe.Gleich(true, Vector3.Distance(erste.Ort, stellen[wahl[1]].Ort) >= 1.4f);
                    }
                    Pruefe.Wahr(gesehen.Count >= 3, $"{b.Datei}: nur {gesehen.Count} Stellen in 90 s"); // sie wechseln
                }
        });
        yield return ("Staubhülle S2-21: endet an der Gerüstlinie, höchstens 0,5 m darüber; Schwaden nur vor stehenden Feldern", () =>
        {
            float quer = 0, laengs = 0, schwadeLaengs = 0;
            int schwaden = 0, ohneGeruest = 0, waende = 0, seitlich = 0;
            Jede(Huellen.Value, (h, w) =>
            {
                float c = MathF.Cos(w.Winkel), si = MathF.Sin(w.Winkel);
                bool rund = !Schwade(w) && w.Mass.Z != 0.55f;
                // Halbe Ausdehnung quer zur Gerüstlinie ganz, längs einer Wand nur der sichtbare Teil (rund acht Zehntel).
                float mx = rund ? w.Mass.X : 0.8f * w.Mass.X, mz = w.Mass.Z;
                bool vorZ = MathF.Abs(c) > 0.7f; // Wolke liegt vor der Vorder- oder Rückwand
                float ux = MathF.Abs(w.Ort.X) + (vorZ ? mx : mz) - h.Breite / 2, uz = MathF.Abs(w.Ort.Z) + (vorZ ? mz : mx) - h.Tiefe / 2;
                if (rund) quer = MathF.Max(quer, MathF.Max(ux, uz));
                else
                {
                    quer = MathF.Max(quer, vorZ ? uz : ux);
                    if (Schwade(w)) schwadeLaengs = MathF.Max(schwadeLaengs, vorZ ? ux : uz);
                    else laengs = MathF.Max(laengs, vorZ ? ux : uz);
                }
                if (!rund && !Schwade(w))
                {
                    waende++;
                    if ((vorZ ? ux : uz) > BauHuelle.Ueberstand + 0.01f) seitlich++;
                }
                if (!Schwade(w)) return;
                schwaden++;
                int seite = ((int)MathF.Round(w.Winkel / (MathF.PI / 2)) + 4) % 4;
                var felder = h.Seiten[seite];
                float lang = seite % 2 == 0 ? h.Breite : h.Tiefe, stelle = Vector3.Dot(w.Ort, Vector3.Cross(Vector3.UnitY, BauStellen.Nach[seite]));
                if (felder[Math.Clamp((int)MathF.Floor((stelle / lang + 0.5f) * felder.Length), 0, felder.Length - 1)].Traegt <= 0) ohneGeruest++;
            });
            Pruefe.Wahr(quer <= BauHuelle.Ueberstand + 0.01f && schwadeLaengs <= BauHuelle.Ueberstand + 0.01f, $"über dem Gerüst: nach vorn {quer:0.00} m, Schwaden seitlich {schwadeLaengs:0.00} m");
            // Bekannter Rest der abgenommenen Fassung: An sehr schmalen Wandstücken (Erker, Türmchen) ragt eine Wandwolke seitlich weiter.
            Pruefe.Wahr(laengs <= 2 && seitlich <= waende / 500, $"Wandwolken seitlich bis {laengs:0.00} m, {seitlich} von {waende} weiter als 0,5 m");
            Pruefe.Wahr(schwaden > 1000 && ohneGeruest == 0, $"{ohneGeruest} von {schwaden} Schwaden ohne Gerüst");
        });
        yield return ("Staubhülle S2-21: nichts über dem Hof", () =>
        {
            var hof = Winkelhaus();
            float tief = 0;
            int n = 0, weit = 0;
            Jede(new[] { hof }, (_, w) =>
            {
                n++;
                // Wie weit die Mitte der Wolke in den Hof hineinragt (Abstand zur nächsten Hauswand).
                float hinein = MathF.Min(w.Ort.X + 1, w.Ort.Z);
                tief = MathF.Max(tief, hinein);
                if (hinein > 0.5f) weit++;
            });
            Pruefe.Wahr(n > 1000 && tief <= HofTiefe && weit <= n / 33, $"Wolkenmitte bis {tief:0.00} m im Hof, {weit} von {n} tiefer als 0,5 m");
        });
        yield return ("Staubhülle S2-21: gleicher Schlüssel, gleicher Verlauf, auch nach einem Sprung und nach dem Laden; andere Nummern stauben anders", () =>
        {
            var h = Huellen.Value[0];
            foreach (uint k in Schluessel)
            {
                var quellen = Quellen(h, 2, k);
                var laufend = new List<Staubwolken.Wolke>();
                void Laufen(float anteil, double s) => BauHuelle.Lebende(laufend, quellen, h.Seiten, k, BauHoehe.Schnitt(anteil, h.Hoehe), anteil, h.Breite, h.Tiefe, h.Hoehe, s);
                // Vorlauf, Sprung im Baufortschritt und zurück; die Uhr beginnt nach dem Laden bei null.
                foreach (var (anteil, s) in new[] { (0.1f, 0.0), (0.5f, 3.25), (0.85f, 41.0), (0.3f, 7.5), (0.3f, 0.0) })
                {
                    Laufen(anteil, s);
                    Pruefe.Gleich(true, laufend.SequenceEqual(Wolken(h, Quellen(h, 2, k), k, anteil, s)));
                }
            }
            Pruefe.Gleich(false, BauStaub.Schluessel(4, true) == BauStaub.Schluessel(4, false));
            Pruefe.Gleich(true, Enumerable.Range(0, 200).Select(n => BauStaub.Schluessel(n, true)).Distinct().Count() == 200);
            Pruefe.Gleich(false, Wolken(h, Quellen(h, 2, Schluessel[0]), Schluessel[0], 0.5f, 5).SequenceEqual(Wolken(h, Quellen(h, 2, Schluessel[1]), Schluessel[1], 0.5f, 5)));
        });
        yield return ("Baustaub S2-21: in der Pause steht der Staub, ein Hänger lässt keine Zeit ausfallen", () =>
        {
            Pruefe.Gleich(12.5, BauStaub.Uhr(12.5, 0.016, true));
            Pruefe.Gleich(true, Math.Abs(BauStaub.Uhr(12.5, 0.016, false) - 12.516) < 1e-9);
            Pruefe.Gleich(true, Math.Abs(BauStaub.Uhr(12.5, 8, false) - 12.6) < 1e-9);
            var h = Huellen.Value[0];
            var quellen = Quellen(h, 2, Schluessel[0]);
            Pruefe.Gleich(true, Wolken(h, quellen, Schluessel[0], 0.5f, 12.5).SequenceEqual(Wolken(h, quellen, Schluessel[0], 0.5f, BauStaub.Uhr(12.5, 0.5, true))));
        });
        yield return ("Baustaub: beim Umbau bleibt der Staub zwischen Wand und Gerüstlinie und seitlich am Haus, nichts zieht auf die Straße", () =>
        {
            foreach (var datei in new[] { "gebaeude/schmied", "gebaeude/prediger", "gebaeude/neubau/wohnhaus_halbling_s1_g1" })
            {
                var b = BauRohbauTests.Lesen(datei);
                var plan = BauGeruestPlanTests.Lesen(datei).Plan;
                var stellen = BauRohbauTests.StellenLesen(b, false, plan.Belaege);
                Pruefe.Wahr(plan.Belaege.All(q => stellen.Any(s => s.Seite == q.Seite && s.Ort.Y == q.Oben)), datei);
                Pruefe.Wahr(stellen.Select(s => s.Seite).Distinct().Count() >= 3, datei); // auch ohne Gerüst staubt es an den übrigen Wänden
                int wolken = 0;
                foreach (uint k in Schluessel)
                    for (double s = 0; s < 240; s += 0.7)
                        foreach (var w in Leben(b, stellen, k, s, 2))
                        {
                            wolken++;
                            int seite = Enumerable.Range(0, 4).First(i => MathF.Abs(MathF.Atan2(BauStellen.Nach[i].X, BauStellen.Nach[i].Z) - w.Winkel) < 0.01f);
                            // Der sichtbare Teil einer Wolke reicht rund acht Zehntel weit; der Wind trägt sie höchstens 15 cm.
                            float vor = Vector3.Dot(w.Ort, BauStellen.Nach[seite]) + 0.8f * w.Mass.Z, laengs = MathF.Abs(Vector3.Dot(w.Ort, Vector3.Cross(Vector3.UnitY, BauStellen.Nach[seite]))) + 0.8f * w.Mass.X;
                            Pruefe.Wahr(vor < (seite % 2 == 0 ? b.Tiefe : b.Breite) / 2, $"{datei}: Wolke reicht {vor:0.00} m weit vor die Seite {seite}");
                            Pruefe.Wahr(laengs < (seite % 2 == 0 ? b.Breite : b.Tiefe) / 2 + 0.35f, $"{datei}: Wolke reicht {laengs:0.00} m weit zur Seite {seite}");
                        }
                Pruefe.Wahr(wolken > 1000, $"{datei}: {wolken} Wolken");
            }
        });
        yield return ("Baustaub S2-21: beim Umbau gleicher Schlüssel, gleicher Verlauf; ein Wechsel der Stufe lässt den ersten Platz stehen", () =>
        {
            var (b, stellen) = Umbauten.Value[0];
            foreach (uint k in Schluessel)
            {
                var laufend = Neu(b, stellen, k);
                for (double s = 0; s < 60; s += 0.25)
                {
                    laufend.Setzen(b.Hoehe, s, 2);
                    Pruefe.Gleich(true, laufend.Lebende.SequenceEqual(Leben(b, stellen, k, s, 2)));
                    Pruefe.Gleich(BauStaub.Belegung(k, stellen, b.Hoehe, s, 1)[0], BauStaub.Belegung(k, stellen, b.Hoehe, s, 2)[0]);
                }
            }
        });
        yield return ("Staubhülle S2-21: nach oben endet jede Wolke bald über der Bauhöhe", () =>
        {
            foreach (var h in Huellen.Value)
                foreach (uint k in Schluessel)
                {
                    var quellen = Quellen(h, 2, k);
                    foreach (float anteil in new[] { 0.1f, 0.25f, 0.5f, 0.8f })
                    {
                        float schnitt = BauHoehe.Schnitt(anteil, h.Hoehe);
                        for (double s = 0; s < 60; s += 2.3)
                            foreach (var w in Wolken(h, quellen, k, anteil, s))
                                if (!Schwade(w)) Pruefe.Wahr(w.Ort.Y + w.Mass.Y <= Math.Max(schnitt + 2.3f, w.Ort.Y + 0.8f) + 0.001f, $"bei {anteil} reicht eine Wolke bis {w.Ort.Y + w.Mass.Y:0.0} m, gebaut sind {schnitt:0.0} m");
                    }
                }
        });
        yield return ("Staubhülle S2-21: am fertigen Dach verfliegt der Staub stetig, bis 90 % ist er weg", () =>
        {
            foreach (var h in Huellen.Value)
            {
                foreach (float y in new[] { 0.5f, 0.6f * h.Hoehe, h.Hoehe, h.Hoehe + 0.5f })
                {
                    Pruefe.Gleich(1f, BauHuelle.Verfliegen(y, BauHoehe.DachFertig, h.Hoehe, h.Hoehe));
                    Pruefe.Gleich(0f, BauHuelle.Verfliegen(y, 0.90f, h.Hoehe, h.Hoehe));
                    for (float a = BauHoehe.DachFertig; a < 0.9f; a += 0.0002f)
                        Pruefe.Wahr(BauHuelle.Verfliegen(y, a, h.Hoehe, h.Hoehe) - BauHuelle.Verfliegen(y, a + 0.0002f, h.Hoehe, h.Hoehe) is >= -0.001f and < 0.1f, $"Sprung bei {a:0.000}, {y:0.0} m");
                }
                var quellen = Quellen(h, 2, Schluessel[0]);
                for (double s = 0; s < 30; s += 1.7)
                {
                    Pruefe.Gleich(0, Wolken(h, quellen, Schluessel[0], 0.90f, s).Count);
                    Pruefe.Gleich(true, Wolken(h, quellen, Schluessel[0], 0.89f, s).Count < Wolken(h, quellen, Schluessel[0], 0.85f, s).Count);
                }
            }
        });
        yield return ("Arbeitsstellen S2-16: jeder Bau hat vom ersten Tag bis zum Dach mehrere Stellen, fest am Werkstück und auf stehenden Bohlen", () =>
        {
            foreach (var (b, stellen) in BauRohbauTests.Stellen.Value)
            {
                for (float anteil = 0; anteil < 0.86f; anteil += 0.02f)
                {
                    int offen = stellen.Count(s => s.Offen(BauHoehe.Schnitt(anteil, b.Hoehe)));
                    if (offen < (anteil < 0.8f ? 2 : 1)) throw new InvalidOperationException($"{b.Datei} bei {anteil:0.00}: {offen} Stellen");
                }
                foreach (var art in new[] { Stellenart.Material, Stellenart.Wand, Stellenart.Bohle, Stellenart.Dach })
                    Pruefe.Gleich(true, stellen.Any(s => s.Art == art));
                foreach (var s in stellen)
                {
                    Pruefe.Gleich(true, Math.Abs(s.Laengs.Length() - 1) < 0.001f && Math.Abs(s.Aussen.Length() - 1) < 0.001f && Math.Abs(Vector3.Dot(s.Laengs, s.Aussen)) < 0.001f);
                    Pruefe.Gleich(true, Math.Abs(s.Ort.X) <= b.Breite / 2 + 0.61f && Math.Abs(s.Ort.Z) <= b.Tiefe / 2 + 0.61f && s.Ort.Y > 0.1f && s.Ort.Y < b.Hoehe && s.Bis > s.Ab);
                    if (s.Art == Stellenart.Wand) // liegt auf einer Wand
                        Pruefe.Gleich(true, BauRohbau.Wandstellen(b.Dreiecke, s.Seite % 2 == 1, s.Seite % 2 == 1 ? s.Ort.Z : s.Ort.X, s.Ort.Y, true).Any(w => Math.Abs(w - (s.Seite % 2 == 1 ? s.Ort.X : s.Ort.Z)) < 0.01f));
                    if (s.Art is Stellenart.Wand or Stellenart.Dach) Pruefe.Gleich(true, s.Ab > s.Ort.Y); // erst wenn dort gebaut ist
                    if (s.Art == Stellenart.Bohle) Pruefe.Gleich(true, b.Lagen.Any(l => l > s.Ort.Y && l - s.Ort.Y < 2.4f));
                }
            }
        });
        yield return ("Arbeitsstellen S2-16: ein Umbau hat nur Stellen auf dem Gerüst, dort staubt es an höchstens zweien", () =>
        {
            foreach (var (b, _) in BauRohbauTests.Stellen.Value)
            {
                var stellen = BauRohbauTests.StellenLesen(b, false);
                Pruefe.Gleich(true, stellen.Length > 3 && stellen.All(s => s.Art == Stellenart.Bohle && s.Offen(b.Hoehe)));
                for (double s = 0; s < 60; s += 0.5)
                    Pruefe.Gleich(true, Leben(b, stellen, BauStaub.Schluessel(3, false), s, 3).Count is >= 2 and <= 12);
            }
        });
    }
}
