using System.Numerics;
using Reichsgilde;
using Reichsgilde.Core.Bauen;
using Rechteck = Reichsgilde.Marktflaeche.Rechteck;

/// <summary>
/// Kein Teil eines Wagens steht im Tor oder in einem Haus, während er am Hof oder Halt verschwindet oder erscheint (Teamleiter, 24.12.2026).
/// Gemessen am Eigelsteintor (Gießerei an der Neusser Straße) und am Deutzer Markt.
/// </summary>
static class KarrenTorTests
{
    static readonly Rechteck Werkstatt = new(-31.143f, -153.731f, -0.10996f, -0.99394f, 6f, 5f);

    // Das Eigelsteintor aus der Karte, wie das Spiel es sperrt (Stadtansicht.Ego.cs, EgoMauerMerken): zwei Torseiten neben der 5 m breiten Gasse und die Mauerstücke daneben.
    // Maße aus stadtmauer_koeln.glb: Torburg 15,8 m breit, 3,76 m tief zur Stadt und 5,6 m zum Feld; Mauer 1 m zur Stadt und 1,16 m zum Feld.
    static readonly Mauerplan Stadtmauer = Mauerplan.Von(Stadtkarte.AusDatei(Datenpfad.Karte("koeln")).Mauern.Single(m => m.Name == "Stadtmauer"));
    static readonly Mauerlage Tor = Stadtmauer.Tore.Single(t => t.Name == "Eigelsteintor").Lage;
    internal static readonly (string, Rechteck)[] Torseiten = [.. new[] { -5.201, 5.201 }.Select(entlang => ("Torseite Eigelsteintor", Flaeche(Tor, entlang, 0.921, 2.701, 4.681)))];
    internal static readonly Rechteck[] Mauerstuecke = [.. Stadtmauer.Stuecke.Where(s => Math.Abs(s.X - Tor.X) < 15 && Math.Abs(s.Z - Tor.Z) < 15).Select(s => Flaeche(s, 0, 0.08, s.Laenge / 2, 1.08))];

    /// <summary>Eine Fläche so viele Meter entlang der Mauer und zum Feld hin neben einer Lage im Mauerplan, mit halben Maßen.</summary>
    static Rechteck Flaeche(Mauerlage l, double entlang, double feld, double halbU, double halbV) =>
        new((float)(l.X + entlang * l.EntlangX - feld * l.EntlangZ), (float)(l.Z + entlang * l.EntlangZ + feld * l.EntlangX), (float)l.EntlangX, (float)l.EntlangZ, (float)halbU, (float)halbV);

    /// <summary>Der Weg des Kerns ab dem Hof: im Haken zur Straße, durchs Tor in die Stadt.</summary>
    static Vector2[] Weg()
    {
        Vector2[] ecken = [new(-24.43f, -150.349f), new(-24.683f, -154.446f), new(-23.674f, -154.552f), new(-23.67f, -154.5f), new(-22.35f, -142.65f), new(-18.65f, -131.25f), new(-4.7f, -135), new(9.6f, -137.25f), new(24, -138)];
        return Wegbogen.Ausholen(ecken, 9f, (_, _) => true);
    }

    /// <summary>Alle Lagen der Fahrt (hin ab dem Hof, heim bis zum Hof) mit dem Weg (Meter), den der Wagen seit dem Erscheinen bzw. bis zum Verschwinden noch rollt.</summary>
    static IEnumerable<(float Meter, Rechteck Kasten, Rechteck Zug)> Fahrt(Vector2[] weg, string typ, bool hin, (float Von, float Bis)? bereich = null)
    {
        var laenge = MarktparkTests.Lang(weg);
        var l = Wegbogen.Gespann(typ);
        var deichsel = (float)l.Deichsel;
        var (von, bis) = bereich ?? Karrenblende.Bereich(weg, laenge, typ, hin, Karrenblende.Halt(typ, laenge), deichsel);
        for (var k = 0; von + k * 0.1f <= bis; k++)
        {
            var (zug, kurs) = Karrenblende.Zugpunkt(weg, laenge, hin ? von + k * 0.1f : bis - k * 0.1f, hin, deichsel, 0.9f);
            if (k == 0) l.Setzen(zug.X, zug.Y, kurs.X, kurs.Y);
            else
            {
                var (kx, kz) = Karrenblende.KursAnDeichsel(kurs.X, kurs.Y, l);
                l.Weiter(zug.X, zug.Y, kx, kz, 1);
            }
            var (kasten, tiere) = Wegbogen.Umrisse(l, typ);
            yield return (hin ? k * 0.1f : bis - k * 0.1f - von, kasten, tiere);
        }
    }

    static bool Frei((float, Rechteck Kasten, Rechteck Zug) lage, Rechteck r) => !Wegbogen.Schneidet(lage.Kasten, r) && !Wegbogen.Schneidet(lage.Zug, r);

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Karren am Tor: Am Hof hinter dem Eigelsteintor steht jeder Wagen mit ganzer Länge vor dem Tor, wenn er verschwindet oder erscheint, und noch vor dem Haus", () =>
        {
            var vorher = Weg();
            var tor = Wegbogen.Durchfahrten(Torseiten.Append(("Mauerstück", Werkstatt)));
            Pruefe.Gleich(1, tor.Count, "eine Durchfahrt aus zwei Torseiten");
            Rechteck[] sperren = [Werkstatt, .. Torseiten.Select(t => t.Item2)];
            foreach (var ankunft in new[] { true, false })
            {
                var alt = Wegbogen.Hofbogen(vorher, _ => true);
                Pruefe.Wahr(!ReferenceEquals(alt, vorher), "der bisherige Bogen zum Anker");
                var neu = Wegbogen.VorDemTor(alt, vorher, 0.9f, tor, (w, weit, grenze) => Wegbogen.Hoftiefe(w, 0.9f, sperren, weit, ankunft, grenze));
                Pruefe.Wahr(!ReferenceEquals(neu, alt), "ein Platz vor dem Tor");
                Pruefe.Wahr(Vector2.Distance(neu[0], new(Werkstatt.X, Werkstatt.Z)) < 10f, $"am Haus: {neu[0]}");
                foreach (var typ in Karrenblende.Typen)
                    foreach (var hin in ankunft ? new[] { false } : new[] { true, false })
                    {
                        var wer = $"{typ} {(hin ? "hin" : "heim")}{(ankunft ? " (nur Ankunft)" : "")}";
                        Pruefe.Wahr(Fahrt(neu, typ, hin).Where(f => f.Meter <= 1.5f).All(f => Frei(f, tor[0])), $"{wer}: steht im Tor");
                        Pruefe.Wahr(!Frei(Fahrt(alt, typ, hin).MinBy(f => f.Meter), tor[0]), $"Gegenprobe {wer}: bisher stand er im Tor");
                        var haus = Fahrt(neu, typ, hin).Max(f => Math.Max(Tief(f.Kasten, Werkstatt), Tief(f.Zug, Werkstatt)));
                        Pruefe.Wahr(haus <= 0.15f, $"{wer}: {haus:0.00} m in der Werkstatt");
                    }
            }
        });

        yield return ("Karren am Tor: Liegt der Hof nicht am Tor oder ist vor dem Tor kein Platz, bleibt der Weg, wie er ist", () =>
        {
            var vorher = Weg();
            var alt = Wegbogen.Hofbogen(vorher, _ => true);
            Pruefe.Wahr(ReferenceEquals(alt, Wegbogen.VorDemTor(alt, vorher, 0.9f, [new(200, 200, 1, 0, 5, 5)], (_, _, _) => 0f)), "Tor weit weg");
            Pruefe.Wahr(ReferenceEquals(alt, Wegbogen.VorDemTor(alt, vorher, 0.9f, Wegbogen.Durchfahrten(Torseiten), (_, _, _) => 2f)), "kein Platz");
        });

        yield return ("Karren am Tor: Die gefundene Lage wird gemerkt, die nächste Fahrt fährt ein paar Proben statt einer ganzen Suche; nach einem Abriss wird neu gesucht", () =>
        {
            var (proben, sperren) = (0, new List<Rechteck> { Werkstatt });
            sperren.AddRange(Torseiten.Select(t => t.Item2));
            var (vorher, tor) = (Weg(), Wegbogen.Durchfahrten(Torseiten));
            var alt = Wegbogen.Hofbogen(vorher, _ => true);
            var merker = new Wegbogen.Tormerker();
            float Tiefe(Vector2[] w, float weit, float grenze) { proben++; return Wegbogen.Hoftiefe(w, 0.9f, sperren, weit, false, grenze); }
            Vector2[] Rechne(Wegbogen.Tormerker? m, bool ankunft = false) => Wegbogen.VorDemTor(alt, vorher, 0.9f, tor, Tiefe, m, ankunft);
            var ohne = Rechne(null);
            var suche = proben;
            Pruefe.Wahr(Rechne(merker).SequenceEqual(ohne) && merker.Suchen == 1, "erste Fahrt sucht");
            proben = 0;
            Pruefe.Wahr(Rechne(merker).SequenceEqual(ohne), "gleicher Weg");
            Pruefe.Wahr(proben == 1 && merker.Suchen == 1, $"{proben} Proben statt {suche}, {merker.Suchen} Suchen");
            Rechne(merker, ankunft: true);
            Pruefe.Gleich(2, merker.Suchen, "die andere Richtung sucht selbst");
            // In Schritten: höchstens eine Probefahrt je Schritt, zuletzt derselbe Weg
            var (verteilt, schritte) = (new Wegbogen.Tormerker(), 0);
            proben = 0;
            foreach (var s in Wegbogen.VorDemTorSchritte(alt, vorher, 0.9f, tor, Tiefe, verteilt))
            {
                Pruefe.Wahr(proben <= 1, $"{proben} Probefahrten in einem Schritt");
                (proben, schritte) = (0, schritte + 1);
                if (s is not null) Pruefe.Wahr(s.SequenceEqual(ohne) && schritte > suche, $"derselbe Weg nach {schritte} Schritten");
            }
            // Steht inzwischen etwas in der Lage, wird neu gesucht
            sperren.Add(new(ohne[4].X, ohne[4].Y, 1, 0, 1, 1));
            Rechne(merker);
            Pruefe.Gleich(3, merker.Suchen, "die Lage ist verbaut");
            // „Nichts gefunden“ gilt, bis sich die Stadt ändert: Ist das Hindernis abgerissen, findet die Suche den Weg
            var nichts = new Wegbogen.Tormerker();
            sperren.Add(new(ohne[4].X, ohne[4].Y, 1, 0, 15, 15));
            Pruefe.Wahr(ReferenceEquals(alt, Rechne(nichts)), "alles verbaut");
            sperren.RemoveRange(sperren.Count - 2, 2);
            Pruefe.Wahr(ReferenceEquals(alt, Rechne(nichts)) && nichts.Suchen == 1, "gemerkt");
            nichts.LeereVergessen();
            Pruefe.Wahr(Rechne(nichts).SequenceEqual(ohne) && nichts.Suchen == 2, "nach dem Abriss neu gesucht");
        });

        yield return ("Karren am Tor: Wer vom Deutzer Markt zum Hafen fährt, erscheint ganz auf der Straße und nicht mit dem Heck im Nachbarhaus", () =>
        {
            Vector2[] weg = [new(185.5f, 2.7f), new(182.3f, -2), new(177.6f, -6.4f), new(167.4f, -6.8f), new(159.5f, -4.9f), new(120, -4.9f)];
            var laenge = MarktparkTests.Lang(weg);
            foreach (var typ in Karrenblende.Typen) // der Handkarren ist kurz genug, sein Heck steht schon vor der Ecke
            {
                var deichsel = (float)Wegbogen.Gespann(typ).Deichsel;
                var alt = Karrenblende.Bereich(weg, laenge, typ, true, Karrenblende.Halt(typ, laenge), deichsel);
                var neu = Karrenblende.Gestreckt(weg, laenge, typ, alt, deichsel);
                Pruefe.Wahr((typ == "Handkarren" ? neu.Von == alt.Von : neu.Von > alt.Von) && neu.Von < alt.Von + 12 && neu.Bis == alt.Bis, $"{typ}: beginnt bei {neu.Von:0.0} statt {alt.Von:0.0} m");
                var ecke = Heckfern(weg, typ, alt);
                Pruefe.Wahr(Heckfern(weg, typ, neu) < 1.6f, $"{typ}: Heck {Heckfern(weg, typ, neu):0.0} m neben dem Weg");
                if (typ == "Großer Pferdekarren") Pruefe.Wahr(ecke > 1.8f, $"Gegenprobe: bisher {ecke:0.0} m");
            }
            Vector2[] gerade = [new(0, 0), new(80, 0)];
            Pruefe.Gleich((5f, 70f), Karrenblende.Gestreckt(gerade, 80, "Pferdekarren", (5f, 70f), 3.94f), "ohne Ecke bleibt der Beginn");
        });
    }

    // Wie weit das Heck beim Erscheinen neben dem Weg steht
    static float Heckfern(Vector2[] weg, string typ, (float, float) bereich)
    {
        var k = Fahrt(weg, typ, true, bereich).First().Kasten;
        var heck = new Vector2(k.X - k.Ux * k.HalbU, k.Z - k.Uz * k.HalbU);
        var best = float.MaxValue;
        for (var i = 1; i < weg.Length; i++)
        {
            var d = weg[i] - weg[i - 1];
            best = Math.Min(best, Vector2.Distance(heck, weg[i - 1] + d * Math.Clamp(Vector2.Dot(heck - weg[i - 1], d) / d.LengthSquared(), 0, 1)));
        }
        return best;
    }

    static float Tief(Rechteck a, Rechteck b)
    {
        var best = float.MaxValue;
        foreach (var (x, z) in new[] { (a.Ux, a.Uz), (-a.Uz, a.Ux), (b.Ux, b.Uz), (-b.Uz, b.Ux) })
        {
            float Halb(Rechteck r) => r.HalbU * Math.Abs(r.Ux * x + r.Uz * z) + r.HalbV * Math.Abs(-r.Uz * x + r.Ux * z);
            best = Math.Min(best, Halb(a) + Halb(b) - Math.Abs((a.X - b.X) * x + (a.Z - b.Z) * z));
        }
        return Math.Max(0, best);
    }
}
