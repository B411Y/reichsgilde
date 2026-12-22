using System.Numerics;
using System.Text.Json;
using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;
using Rechteck = Reichsgilde.Marktflaeche.Rechteck;

static class KarrenWendeTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Karren wenden vor der Hausecke am Neumarkt", Hausecke);
        foreach (var karte in new[] { "greybox", "koeln", "messstadt", "probestadt" })
            yield return ($"Karren wenden frei vor den Marktständen in {karte}", () => Pruefen(karte));
    }

    // Sperrflächen aus BegehbarkeitPflegen, Köln, Startwert 42. Der bisherige
    // Standtest allein blieb hier trotz Kontakt an der Deutzer Freiheit grün.
    static void Hausecke()
    {
        var sperren = new List<Rechteck>
        {
            new(188.40054f, 9.288074f, -0.9787619f, 0.2050003f, 4, 4),
            new(188.66296f, -5.2419686f, 0.9786536f, -0.20551671f, 3.75f, 3.524229f),
            new(194.5349f, -6.475069f, 0.97865355f, -0.2055167f, 1.75f, 3.524229f),
            new(196.26675f, 7.8205404f, -0.97876185f, 0.20500028f, 3.75f, 3.524229f),
        };
        var markt = Stadtkarte.AusDatei(Datenpfad.Karte("koeln")).Marktplaetze.Single(m => m.Name == "Neumarkt");
        sperren.AddRange(Staende(markt));
        var kurs = Vector2.Normalize(new Vector2(-1, 0.209722f));
        var halt = new Vector2(185.5f, 2.7493055f);
        foreach (var gross in new[] { false, true })
        foreach (var hinten in new[] { false, true })
        {
            var lauf = new Gespannlauf(gross ? 4.265 : 3.94, gross ? 2.2 : 0, 30, 3, 40);
            var frei = new Karrenfreiraum(lauf);
            var d = Gespannlauf.Wendeabstand(gross ? "Großer Pferdekarren" : "Pferdekarren");
            var achse = halt - kurs * (d + (hinten ? gross ? 9.27f : 7.3f : 0));
            var anfang = achse + kurs * (float)lauf.Deichsel;
            lauf.Setzen(anfang.X, anfang.Y, kurs.X, kurs.Y);
            lauf.Marktwende(0, gross ? 1.22 : 1.75);
            var hof = halt - kurs * 76;
            frei.Planen(new[] { hof, halt }, 0, kurs, hof, d, hinten ? gross ? 9.27f : 7.3f : 0, gross ? 9.27f : 7.3f, sperren, []);
            bool vorher = false, gedreht = false;
            for (int i = 0; i <= 1300; i++)
            {
                var soll = frei.Soll(lauf);
                var alt = frei.Umrisse(soll);
                vorher |= sperren.Any(r => Schneidet(r, alt.Wagen) || Schneidet(r, alt.Zug));
                var pose = frei.Fahren(i == 0 ? 1 : 0, false, 0.05f, [], null);
                var (wagen, zug) = frei.Umrisse(pose);
                Pruefe.Wahr(!sperren.Any(r => Schneidet(r, wagen) || Schneidet(r, zug)), $"Deutzer Freiheit, Schritt {i}");
                gedreht |= Vector2.Dot(pose.Vor, kurs) < -0.95f;
                var ziel = achse - kurs * ((float)lauf.Deichsel + i * 0.02f);
                lauf.Weiter(ziel.X, ziel.Y, -kurs.X, -kurs.Y, 0.05);
            }
            Pruefe.Wahr(vorher, "Gegenprobe an der Hausecke");
            Pruefe.Wahr(gedreht, "Gespann muss tatsächlich wenden");
        }
    }

    // Rückwärts vom Halt entlang der tatsächlichen Zufahrt. Bei negativem Abstand
    // läuft der Zugpunkt wie im Spiel gerade über das Ende hinaus.
    static Vector2 Punkt(IReadOnlyList<Kartenort> weg, float abstand)
    {
        for (int i = weg.Count - 1; i > 0; i--)
        {
            var a = new Vector2((float)weg[i].X, (float)weg[i].Z);
            var b = new Vector2((float)weg[i - 1].X, (float)weg[i - 1].Z);
            var l = Vector2.Distance(a, b);
            if (l > 0 && (abstand <= l || i == 1)) return Vector2.Lerp(a, b, abstand / l);
            abstand -= l;
        }
        throw new InvalidOperationException("Zufahrt ohne Länge");
    }

    // Die Anker des Platzmodells in Metern der Stadt (Ort, Drehung im Modell) und die Abbildung Modell -> Stadt.
    static (Dictionary<string, (Vector2 Ort, float Winkel)> Anker, Func<Vector2, Vector2> Welt, Matrix3x2 Dreh, float M, Vector2 Mitte) Platzanker(Kartengebaeude markt)
    {
        var ordner = Path.GetDirectoryName(Path.GetDirectoryName(Datenpfad.Wirtschaft()))!;
        var glb = File.ReadAllBytes(Path.Combine(ordner, "assets", "modelle", markt.Baustein!.Modell + ".glb"));
        using var json = JsonDocument.Parse(glb.AsMemory(20, BitConverter.ToInt32(glb, 12)));
        var (mitte3, grad, _) = Karrenweg.Halt(markt);
        var dreh = Matrix3x2.CreateRotation((float)(-grad * Math.PI / 180));
        var m = (float)markt.Massstab;
        var mitte = new Vector2((float)mitte3.X, (float)mitte3.Z);
        Vector2 Welt(Vector2 lokal) => mitte + Vector2.Transform(lokal * m, dreh);
        var anker = new Dictionary<string, (Vector2, float)>();
        foreach (var k in json.RootElement.GetProperty("nodes").EnumerateArray())
        {
            var name = k.GetProperty("name").GetString()!;
            if (!name.StartsWith("Anker_", StringComparison.Ordinal) || !k.TryGetProperty("translation", out var t)) continue;
            anker[name] = (Welt(new Vector2(t[0].GetSingle(), t[2].GetSingle())), k.TryGetProperty("rotation", out var q) ? -2 * MathF.Atan2(q[1].GetSingle(), q[3].GetSingle()) : 0);
        }
        return (anker, Welt, dreh, m, mitte);
    }

    // Brunnen, Marktkreuz und Bänke wie im Spiel (Marktmoebel, dieselbe Quelle wie Stadtansicht.MarktHindernisseSammeln und MarktUmfeld, KW-8).
    static List<Rechteck> Moebel(Kartengebaeude markt)
    {
        var (anker, welt, _, m, mitte) = Platzanker(markt);
        return Marktmoebel.Hindernisse(mitte, m, welt, n => anker.TryGetValue($"Anker_Sitz{n}", out var a) ? a.Ort : null)
            .Select(h => Marktmoebel.Sperre(h.Mitte, h.Radius)).ToList();
    }

    // Die Gebäude der Karte als Sperrflächen wie die Klickflächen im Spiel (Grundfläche aus dem Baustein, Stadtansicht.GroesseVon und DrehungVon),
    // ohne die Marktplätze (begehbar) und bis Marktmoebel.Reichweite um den Halt (Stadtansicht.MarktUmfeld). Ohne die Gebäude am Hof (bis Hofbereich):
    // Die Grundfläche in der Karte schließt den Hof ein, die Klickfläche im Spiel nur das Haus, und den Hof legt die Fahrprobe einfacher als das Spiel
    // (ohne KarrenHofLage und KarrenHofHindernisse); dort prüft sie nur Stände und Markt.
    const float Hofbereich = 10;
    static List<Rechteck> Haeuser(Stadtkarte karte, Vector2 halt, Vector2 hof)
    {
        var liste = new List<Rechteck>();
        foreach (var g in karte.Gebaeude)
        {
            if (g.Katalog == Stadtkarte.MarktKatalog || g.Baustein?.Groesse is not { Length: 2 } gr) continue;
            var w = (float)(g.Drehung * Math.PI / 180);
            var r = new Rechteck((float)g.Punkt[0], (float)g.Punkt[1], MathF.Cos(w), -MathF.Sin(w), (float)(gr[0] * g.Massstab / 2), (float)(gr[1] * g.Massstab / 2));
            if (r.Abstand(halt.X, halt.Y) <= Marktmoebel.Reichweite && r.Abstand(hof.X, hof.Y) > Hofbereich) liste.Add(r);
        }
        return liste;
    }

    // Dieselben Standformen wie in MarktV3Aufbauen, mit den Ankern aus dem Platzmodell.
    static List<Rechteck> Staende(Kartengebaeude markt)
    {
        var (anker, _, dreh, m, _) = Platzanker(markt);
        var liste = new List<Rechteck>();
        var markisen = new List<Rechteck>();
        foreach (var (name, (ort, winkel)) in anker) // in der Reihenfolge des Modells
        {
            if (!name.StartsWith("Anker_Stand", StringComparison.Ordinal)) continue;
            var u = Vector2.Transform(Vector2.UnitX, Matrix3x2.CreateRotation(winkel) * dreh);
            void Teil(Vector2 p, float a, float b) => liste.Add(new(p.X, p.Y, u.X, u.Y, a * m, b * m));
            if (name == "Anker_Stand4") { Teil(ort, 1.35f, 0.92f); Teil(ort - u * (1.83f * m), 0.55f, 0.55f); }
            else Teil(ort + new Vector2(-u.Y, u.X) * (0.1f * m), 1.45f, 0.9f);
            // Die ganze Hülle der Stände mit Plane (Markise), wie Stadtansicht.Karren.MarktUmfeld (KW-5)
            if (Standmarkise.Markise(Standmarkise.Form(int.Parse(name["Anker_Stand".Length..]) - 1), ort, u, m, m) is { } huelle) markisen.Add(huelle);
        }
        Pruefe.Gleich(8, liste.Count, markt.Name);
        Pruefe.Wahr(markisen.Count > 0, $"{markt.Name}: Stände mit Plane");
        liste.AddRange(markisen);
        return liste;
    }

    // Trennachsen beider Rechtecke, auch wenn nur zwei Kanten einander schneiden.
    static bool Schneidet(Rechteck a, Rechteck b)
    {
        var c = Math.Abs(a.Ux * b.Ux + a.Uz * b.Uz);
        var s = Math.Abs(a.Ux * b.Uz - a.Uz * b.Ux);
        var x = b.X - a.X;
        var z = b.Z - a.Z;
        bool Ueberlappt(Rechteck p, Rechteck q) =>
            Math.Abs(x * p.Ux + z * p.Uz) <= p.HalbU + c * q.HalbU + s * q.HalbV &&
            Math.Abs(z * p.Ux - x * p.Uz) <= p.HalbV + s * q.HalbU + c * q.HalbV;
        return Ueberlappt(a, b) && Ueberlappt(b, a);
    }

    static Vector2[] Ecken(Rechteck r)
    {
        var u = new Vector2(r.Ux, r.Uz) * r.HalbU;
        var v = new Vector2(-r.Uz, r.Ux) * r.HalbV;
        var m = new Vector2(r.X, r.Z);
        return [m + u + v, m + u - v, m - u - v, m - u + v];
    }

    // Kleinster Abstand zweier Rechtecke im Grundriss (0 bei Berührung): bei getrennten konvexen Vielecken liegt er an einer Ecke des einen.
    static float Abstand(Rechteck a, Rechteck b)
    {
        if (Schneidet(a, b)) return 0;
        float best = float.MaxValue;
        foreach (var (p, q) in new[] { (Ecken(a), Ecken(b)), (Ecken(b), Ecken(a)) })
            foreach (var e in p)
                for (int i = 0; i < 4; i++)
                {
                    var (s, t) = (q[i], q[(i + 1) % 4]);
                    var d = t - s;
                    var f = Math.Clamp(Vector2.Dot(e - s, d) / d.LengthSquared(), 0, 1);
                    best = Math.Min(best, Vector2.Distance(e, s + d * f));
                }
        return best;
    }

    /// <summary>Kleinster Abstand (Meter) von Kasten bzw. Zug zur Markisen-Hülle je Stadt, Markt und Karrenart (Messung KW-5).</summary>
    static readonly Dictionary<string, (float Kasten, float Zug)> MarkisenAbstand = new();
    static List<Rechteck> _markisen = new();
    /// <summary>Kleinster Abstand (Meter) des Ziehers zum Kasten beim Drehen auf der Stelle (Zusatzauftrag KW-6).</summary>
    static float ZieherAbstand = float.MaxValue;
    /// <summary>Das Karrennetz der geprüften Stadt (für die Umfahrt, KW-6).</summary>
    static Karrennetz? _netz;
    /// <summary>Wie oft die erste Planung einer Reihe die Probefahrt nicht bestand und was dann gefahren wurde (Messung KW-6).</summary>
    static readonly Dictionary<string, int> Gruppengrund = new();
    static string _markisenFach = "";
    /// <summary>Kleinster Abstand (Meter) von Kasten bzw. Zug zu Brunnen, Marktkreuz und Bänken je Stadt, Markt und Karrenart (Messung KW-8).</summary>
    static readonly Dictionary<string, (float Kasten, float Zug)> MoebelAbstand = new();
    static List<Rechteck> _moebel = new();
    /// <summary>Nur die Stände des geprüften Marktes (für die Markise des Handkarrens).</summary>
    static List<Rechteck> _staende = new();

    // Maße aus KarrenGespann, KarrenBreite und den Modellankern. Der Drehschemel folgt der Deichsel.
    static bool Trifft(string typ, IReadOnlyList<Kartenort> weg, float spur, float wende, List<Rechteck> staende, float reihe = 0)
    {
        var hand = typ == "Handkarren";
        var gross = typ == "Großer Pferdekarren";
        var lauf = hand ? new Gespannlauf(2.635, 0, 80, 1) : new Gespannlauf(gross ? 4.265 : 3.94, gross ? 2.2 : 0, 30, 3, 40);
        var laenge = (float)weg.Zip(weg.Skip(1), (a, b) => a.Abstand(b)).Sum();
        (Vector2 Ort, Vector2 Kurs) Ziel(float gefahren, int richtung)
        {
            var anteil = Gespannlauf.Halteanteil(1 - gefahren / laenge, laenge, reihe, wende);
            var d = (1 - anteil) * laenge - richtung * (float)lauf.Deichsel;
            var ort = Punkt(weg, d);
            var kurs = Vector2.Normalize(Punkt(weg, d - richtung * 0.02f * laenge) - ort);
            return (ort + new Vector2(-kurs.Y, kurs.X) * spur, kurs);
        }
        var (start, kurs) = Ziel(0, 1);
        lauf.Setzen(start.X, start.Y, kurs.X, kurs.Y);
        if (wende > 0) lauf.Marktwende(spur, gross ? 1.22 : 1.75);
        bool Kontakt(double x, double z, double dx, double dz, double hinten, double vorn, double breite)
        {
            var d = (vorn - hinten) / 2;
            var (qx, qz) = lauf.Wendeversatz();
            var r = new Rechteck((float)(x + qx + dx * d), (float)(z + qz + dz * d), (float)dx, (float)dz, (float)((vorn + hinten) / 2), (float)breite / 2);
            foreach (var stand in staende)
                if (Schneidet(r, stand)) return true;
            return false;
        }
        for (int i = 0; i <= 420; i++)
        {
            if (Kontakt(lauf.HintenX, lauf.HintenZ, lauf.WagenX, lauf.WagenZ, hand ? 0.88 : gross ? 1.22 : 1.75,
                    hand ? 0.88 : gross ? 2.9 : 1.75, hand ? 1.6 : gross ? 2.4 : 2.2) ||
                Kontakt(lauf.VorneX, lauf.VorneZ, lauf.DeichselX, lauf.DeichselZ, 0, lauf.Deichsel + (hand ? 0.3 : 0.81), hand ? 0.8 : gross ? 2.4 : 1.2))
                return true;
            var (ziel, zurueck) = Ziel(i * 0.02f, -1);
            lauf.Weiter(ziel.X, ziel.Y, zurueck.X, zurueck.Y, 0.05);
        }
        return false;
    }

    // Ganze Fahrten in der Reihenfolge von Stadtansicht. Auch in Kurven müssen
    // sich Wagen und Zug auf mindestens einer Trennachse voneinander lösen.
    // Mit KARREN_ALLE=1 werden Fehler einer Rundfahrt gesammelt und am Ende gemeldet (zum Zählen der offenen Fälle).
    static readonly List<string> Sammel = new();
    /// <summary>KW-12: Hofreihe der Umlandbetriebe je Kernweg, wie Stadtansicht.Umland sie aus Drehung und Anker des Modells rechnet (Karrenfreiraum.UmlandReihe).</summary>
    static readonly Dictionary<IReadOnlyList<Kartenort>, Vector2> UmlandReihen = new(ReferenceEqualityComparer.Instance);
    /// <summary>So weit (Meter) ragt die Markise eines Stands etwa über den Tisch (Prüfung des Handkarrens, KW-4).</summary>
    const float Markise = 0.35f;
    static void Rundfahrt(string ort, IReadOnlyList<Kartenort> punkte, float spur, List<Rechteck> sperren, string typ, int anzahl)
    {
        if (Environment.GetEnvironmentVariable("KARREN_ALLE") != "1") { RundfahrtEcht(ort, punkte, spur, sperren, typ, anzahl); return; }
        try { RundfahrtEcht(ort, punkte, spur, sperren, typ, anzahl); }
        catch (Exception e) { var t = $"FEHLFALL {typ} x{anzahl} {ort}: {e.Message.Split((char)10)[0]}"; Console.WriteLine(t); Sammel.Add(t); }
    }
    static void RundfahrtEcht(string ort, IReadOnlyList<Kartenort> punkte, float spur, List<Rechteck> sperren, string typ, int anzahl)
    {
        var weg = punkte.Select(p => new Vector2((float)p.X, (float)p.Z)).ToArray();
        var laenge = weg.Zip(weg.Skip(1), Vector2.Distance).Sum();
        var achse = Vector2.Normalize(weg[1] - weg[0]);
        bool hand = typ == "Handkarren", gross = typ == "Großer Pferdekarren";
        var typen = Enumerable.Repeat(typ, anzahl).ToArray();
        Vector2? umland = UmlandReihen.TryGetValue(punkte, out var reiheUmland) ? reiheUmland : null;
        float wende = Gespannlauf.Wendeabstand(typ);
        var hinten = Karrenabstand.KarrenHaltRueckstand(typen, 0);
        // Die ganze Reihe auf einmal planen, mit Probefahrt; wer sie nicht besteht, fährt um (Karrenfreiraum.GruppePlanen, KW-6)
        var reihe = Karrenfreiraum.GruppePlanen(anzahl,
            _ => new Karrenfreiraum(hand ? new Gespannlauf(2.635, 0, 80, 1) : new Gespannlauf(gross ? 4.265 : 3.94, gross ? 2.2 : 0, 30, 3, 40)),
            (k, i, park, stufe, umweg, rollt) =>
            {
                float quer = (i - (anzahl - 1) / 2f) * (spur == 0 ? 4 : hand ? 2.1f : gross ? 2.9f : 2.7f);
                var hof = weg[0] + new Vector2(-achse.Y, achse.X) * quer;
                // Umland wie im Spiel (KW-12, Stadtansicht.KarrenHofPlaetze): Hofplätze entlang der Hofreihe des Modells, Andocken nach ihr.
                // Fahren die Wagen dort aus Buchten (Greybox), rechnet das Spiel die Hofplätze mit den Hindernissen am Hof; dann bleibt es bei der Reihe quer zum Weg.
                Vector2? nachbar = null;
                if (umland is { } r && !Karrenfreiraum.AusBuchten(r, achse)) (hof, nachbar) = (Karrenfreiraum.Reihenplatz(weg[0], r, i, anzahl), r);
                k.Planen(weg, spur, achse, hof, wende, Karrenabstand.KarrenHaltRueckstand(typen, i), hinten, sperren, park, nachbar, stufe, umweg, rollt);
            },
            Karrenfreiraum.UmwegAus(_netz, punkte), typen, laenge, wende);
        if (Karrenfreiraum.Pruefgrund is { } grund) Gruppengrund[grund] = Gruppengrund.GetValueOrDefault(grund) + 1;
        if (Environment.GetEnvironmentVariable("KARREN_DBG") is "1" or "2" && Karrenfreiraum.Pruefgrund is { } g2 && (!g2.StartsWith("Umfahrt") || Environment.GetEnvironmentVariable("KARREN_DBG") == "2"))
        {
            Console.WriteLine($"GRUPPEDBG {ort} {typ} x{anzahl}: {g2}; erste: {Karrenfreiraum.ErstesProbebild}; zuletzt: {Karrenfreiraum.Probebild}; Umfahrtfehler {string.Join(" | ", Karrenfreiraum.LetzteUmfahrt?.Select(k => k.Umfahrtfehler) ?? [])}");
            Console.WriteLine($"ZUFAHRT {string.Join(" ", weg.Select(q => $"{q.X:F1},{q.Y:F1}"))}");
            if (Karrenfreiraum.LetzteLinie is { } ll) Console.WriteLine($"LINIE {string.Join(" ", ll.Where((_, n) => n % 3 == 0).Select(q => $"{q.X:F1},{q.Y:F1}"))}");
            if (Environment.GetEnvironmentVariable("KARREN_DBG") == "2")
                Console.WriteLine($"UMFELD {string.Join(" ", sperren.Where(r => Vector2.Distance(new(r.X, r.Z), weg[^1]) < 40).Select(r => $"{r.X:F1},{r.Z:F1},{r.Ux:F2},{r.Uz:F2},{r.HalbU:F2},{r.HalbV:F2}"))}");
            if (Karrenfreiraum.UmwegAus(_netz, punkte) is { } uw)
                Console.WriteLine($"UMFWEG Meter {uw.Meter:F1} Punkte {string.Join(" ", uw.Punkte.Select(q => $"{q.X:F1},{q.Y:F1}"))}");
            if (Environment.GetEnvironmentVariable("KARREN_DBG") == "1" && Karrenfreiraum.LetzteErste is { } erste)
                foreach (var k in erste)
                    foreach (bool h in new[] { true, false })
                    {
                        var b = k.Bahn(h);
                        for (int m = 1; m < b.Count; m++)
                            if (k.Querdrift(b[m - 1].Ort, b[m].Ort) > 0.01f)
                                Console.WriteLine($"ERSTEDRIFT {Array.IndexOf(erste, k)} {(h ? "hin" : "heim")} Pose {m}/{b.Count} bei {b[m].Meter:F2} m: {k.Querdrift(b[m - 1].Ort, b[m].Ort) * 1000:F1} mm, Zug {k.Zug(b[m].Ort)}, W {b[m - 1].Ort.Winkel:F3}->{b[m].Ort.Winkel:F3} K {b[m - 1].Ort.Knick:F3}->{b[m].Ort.Knick:F3} Blick {b[m].Ort.Blick:F3}");
                    }
            foreach (var (name, plan) in new[] { ("ERSTE", Karrenfreiraum.LetzteErste), ("UMF", Karrenfreiraum.LetzteUmfahrt) })
                for (int i = 0; plan is not null && i < plan.Length; i++)
                    foreach (bool h in new[] { true, false })
                    {
                        var text = new System.Text.StringBuilder();
                        float naechst = 0;
                        foreach (var (m, p) in plan[i].Bahn(h))
                            if (m >= naechst) { var z = plan[i].Zug(p); text.Append($" {m:F0}:{z.X:F1},{z.Y:F1}"); naechst = m + 3; }
                        Console.WriteLine($"BAHN {name} {i} {(h ? "hin" : "heim")}:{text}");
                    }
        }
        foreach (var r in reihe) KarrenDriftTests.Stufe(typ, r.Stufe, r.Notbehelf);
        for (int i = 0; i < anzahl; i++)
            foreach (bool h in new[] { true, false })
            {
                var b = reihe[i].Bahn(h);
                for (int m = 1; m < b.Count; m++)
                {
                        KarrenDriftTests.Erfassen(KarrenDriftTests.Fach("Bahn " + typ), reihe[i], b[m - 1].Ort, b[m].Ort, gross ? 2.2f : 0, $"{ort} {typ} {i} {(h ? "hin" : "heim")} Pose {m}/{b.Count} bei {b[m].Meter:F1} m");
                    if (reihe[i].Rollend)
                    {
                        var vorherMax = KarrenDriftTests.Fach("Rollend " + typ).Groesste;
                        KarrenDriftTests.Erfassen(KarrenDriftTests.Fach("Rollend " + typ), reihe[i], b[m - 1].Ort, b[m].Ort, gross ? 2.2f : 0, $"{ort} {typ} {i} {(h ? "hin" : "heim")} Pose {m}/{b.Count} bei {b[m].Meter:F1} m");
                        if (Environment.GetEnvironmentVariable("KARREN_DBG") == "1" && KarrenDriftTests.Fach("Rollend " + typ).Groesste > Math.Max(vorherMax, 20))
                        { var (q, r) = (b[m - 1].Ort, b[m].Ort); Console.WriteLine($"DRIFTDBG {ort} {typ} x{anzahl} {i} Pose {m}/{b.Count}: Mitte {q.Mitte}->{r.Mitte} W {q.Winkel:F4}->{r.Winkel:F4} K {q.Knick:F4}->{r.Knick:F4} Zug {reihe[i].Zug(q)}->{reihe[i].Zug(r)} ds {b[m].Meter - b[m - 1].Meter:F4}"); }
                    }
                }
            }
        var nachbarn = reihe.Select(k => reihe.Where(a => a != k).ToArray()).ToArray();
        var vorher = new List<(string, float)>();
        var aufnahme = typ == "Pferdekarren" && anzahl == 2 ? KarrenDriftTests.Aufnahme(ort) : null;
        var zurueck = new float[anzahl];
        var bogen = new float[anzahl];
        var stand = new float[anzahl];
        const float ds = 0.1f;
        int n = (int)Math.Ceiling(laenge / ds);
        foreach (bool hin in new[] { true, false })
        {
            for (int j = 0; j <= n + 1300; j++)
            {
                var anteil = Math.Min(1, j * ds / laenge);
                if (!hin) anteil = 1 - anteil;
                bool amHof = !hin && j >= n;
                for (int i = 0; i < anzahl; i++)
                {
                    var k = reihe[i];
                    var alt = k.Bild;
                    float r = Karrenabstand.KarrenHaltRueckstand(typen, i);
                    float soll = Gespannlauf.Halteanteil(anteil, laenge, r, wende) * laenge;
                    vorher.Clear();
                    for (int a = 0; a < anzahl; a++)
                        if (hin ? a > i : a < i) vorher.Add((typ, reihe[a].Meter));
                    float ziel = k.Fahrstelle(anteil, soll, laenge, r, wende, hin, typ, vorher, ds, alt is null || amHof);
                    int v = hin ? i + 1 : i - 1;
                    stand[i] = k.Bild is null ? 0 : k.Fahrstand.Stand;
                    var p = k.Fahren(amHof ? 0 : ziel, hin || amHof, ds * 2.5f, nachbarn[i],
                        v >= 0 && v < anzahl ? reihe[v] : null);
                    KarrenEndlichTests.Pruefen(k, p, ds, ort, typ, i, j); // Lage von Wagen und Begleitern endlich (KW-9)
                    if (alt is { } q && (Vector2.Distance(p.Mitte, q.Mitte) > ds * 2.51f ||
                        Math.Abs(MathF.IEEERemainder(p.Winkel - q.Winkel, MathF.Tau)) > ds))
                        throw new Exception($"Sprung {ort} {typ} {i} bei {j}");
                    if (alt is { } vor)
                    {
                        var schritt = k.Zug(p) - k.Zug(vor);
                        var laengs = Vector2.Dot(schritt, (vor.Tier + p.Tier) / 2);
                        var wo = $"{ort} {typ} x{anzahl} {i} bei {j} {(hin ? "hin" : "zurück")}";
                        KarrenDriftTests.Erfassen(KarrenDriftTests.Fach(typ), k, vor, p, gross ? 2.2f : 0, wo);
                        // Je Fall getrennt (Auftrag KW-4): rückwärts (Rangieren), Kurve (Wende, Umfahrt, Ecken), gerade
                        var fall = laengs < -0.0001f ? "rückwärts" : Vector2.Distance(vor.Vor, p.Vor) > 0.0005f || Vector2.Distance(vor.Wagen, p.Wagen) > 0.0005f ? "Kurve" : "gerade";
                        KarrenDriftTests.Erfassen(KarrenDriftTests.Fach(typ + " " + fall), k, vor, p, gross ? 2.2f : 0, wo);
                        float drehung = Vector2.Distance(vor.Tier, p.Tier);
                        float lenkung = Vector2.Distance(vor.Vor, p.Vor);
                        float kasten = Vector2.Distance(vor.Wagen, p.Wagen);
                        // Sehne = Radius mal Länge der Differenz beider Einheitsvektoren.
                        // Auch ein einzelnes Bild darf weder Pferd noch Wagen um den Standpunkt schwenken.
                        // Der Zieher des Handkarrens geht beim Drehen einen Bogen knapp größer als seine Deichsel (2,6 m) um die Achse (KW-4), das Pferd mindestens 3 m.
                        // Ausnahme (KW-5, Nutzer): Der Handkarren dreht am Halt genau um die stehende Achsmitte, der Zieher geht um sie herum.
                        // Erkannt an den Lagen der Bahn in diesem Bild, in denen der Zieher quer zur Deichsel geht (auch das Bild, in dem die Fahrt in die Drehung übergeht).
                        var (von, bis) = (Math.Min(stand[i], k.Fahrstand.Stand) - 0.001f, Math.Max(stand[i], k.Fahrstand.Stand) + 0.13f); // bis zur nächsten Lage der Bahn (Drehschritt 0,12 Wegmeter)
                        bool amPlatz = hand && k.Bahn(!k.Fahrstand.Zurueck).Any(e => e.Meter >= von && e.Meter <= bis && Math.Abs(e.Ort.Lauf ?? 0) > 1.5f);
                        // Der Zieher steht beim Drehen auf der Stelle in jedem Bild sichtbar am Deichselende, vor dem Kasten (Zusatzauftrag KW-6):
                        // Abstand Zugpunkt-Achse gleich der Deichsel, Abstand Zieher-Kasten mindestens 1,5 m (Deichsel 2,64 m minus Kasten vorn 0,88 m).
                        if (amPlatz)
                        {
                            var (kasten0, _) = k.Umrisse(p);
                            var zieher = k.Zug(p);
                            float frei = Abstand(kasten0, new Rechteck(zieher.X, zieher.Y, 1, 0, 0.001f, 0.001f));
                            float arm = Vector2.Distance(zieher, k.Achse(p));
                            ZieherAbstand = Math.Min(ZieherAbstand, frei);
                            if (frei < 1.5f || Math.Abs(arm - (float)k.Deichsel) > 0.01f)
                                throw new Exception($"Zieher {ort} {typ} {i} bei {j}: Abstand zum Kasten {frei:F2} m, Deichsel {arm:F3} m");
                        }
                        if (!amPlatz && drehung * (hand ? 2.5f : 3) > schritt.Length() + 0.002f ||
                            (Math.Max(lenkung, kasten) > 0.002f && laengs <= 0.0001f))
                        {
                            if (Environment.GetEnvironmentVariable("KARREN_DBG") == "1")
                                foreach (var e in k.Bahn(!k.Fahrstand.Zurueck).Where(e => Math.Abs(e.Meter - k.Fahrstand.Stand) < 0.6f))
                                    Console.WriteLine($"BAHNDBG {e.Meter:F3} M {e.Ort.Mitte.X:F3},{e.Ort.Mitte.Y:F3} A {k.Achse(e.Ort).X:F3},{k.Achse(e.Ort).Y:F3} W {e.Ort.Winkel:F4} B {e.Ort.Blick:F4} L {e.Ort.Lauf:F4}");
                            throw new Exception($"Wendebogen {ort} {typ} {i} bei {j} {(hin ? "hin" : "zurück")} d={drehung:F4} Weg={laengs:F4} Achse={Vector2.Distance(k.Achse(vor), k.Achse(p)):F4} Blick {vor.Blick:F3}->{p.Blick:F3} W {vor.Winkel:F3}->{p.Winkel:F3}");
                        }
                        if (Math.Abs(p.Blick) > 30 * MathF.PI / 180 + 0.001f || Math.Abs(p.Knick) > 40 * MathF.PI / 180 + 0.001f)
                            throw new Exception($"Einschlag {ort} {typ} {i} bei {j}");
                        if (laengs < -0.0001f)
                        {
                            zurueck[i] -= laengs;
                            if (hin || zurueck[i] > 3 || drehung > 0.001f || -laengs > ds + 0.002f)
                                throw new Exception($"Rangierweg {ort} {typ} {i} bei {j} gesamt {zurueck[i]:F3}");
                        }
                        if (!hin) bogen[i] += drehung;
                    }
                    var (wagen, zug) = k.Umrisse(p);
                    aufnahme?.AppendLine($"{j};{i};{(hin ? 1 : 0)};{k.Zug(p).X:F3};{k.Zug(p).Y:F3};{k.Achse(p).X:F3};{k.Achse(p).Y:F3};{p.Winkel:F4};{p.Winkel + p.Knick:F4};{p.Winkel + p.Blick:F4};{k.Stufe}");
                    foreach (var b in sperren)
                        if (Schneidet(wagen, b) || Schneidet(zug, b)) throw new Exception($"Hindernis {ort} {typ} {i} bei {j}: ({b.X:F1}|{b.Z:F1}) {b.HalbU:F2}x{b.HalbV:F2}, Wagen ({wagen.X:F1}|{wagen.Z:F1})");
                    // Weder Kasten (samt Plane und Ladung) noch Pferd bzw. Zieher unter oder in eine Markise (ganze Hülle, KW-5)
                    if (_markisen.Count > 0)
                    {
                        var alt2 = MarkisenAbstand.GetValueOrDefault(_markisenFach, (float.MaxValue, float.MaxValue));
                        foreach (var mk in _markisen)
                            alt2 = (Math.Min(alt2.Item1, Abstand(wagen, mk)), Math.Min(alt2.Item2, Abstand(zug, mk)));
                        MarkisenAbstand[_markisenFach] = alt2;
                        if (alt2.Item1 <= 0 || alt2.Item2 <= 0) throw new Exception($"Markisenhülle {ort} {typ} {i} bei {j}");
                    }
                    if (_moebel.Count > 0)
                    {
                        var m0 = MoebelAbstand.GetValueOrDefault(_markisenFach, (float.MaxValue, float.MaxValue));
                        foreach (var mb in _moebel) m0 = (Math.Min(m0.Item1, Abstand(wagen, mb)), Math.Min(m0.Item2, Abstand(zug, mb)));
                        MoebelAbstand[_markisenFach] = m0;
                    }
                    // Der Handkarren bleibt auch unter der Markise heraus, die über den Tisch ragt (KW-4)
                    if (hand)
                        foreach (var b in _staende.Where(r => r.HalbU < 2.2f && r.HalbV < 2.2f)) // nur Stände, nicht Häuser, Brunnen und Bänke
                            if (Schneidet(wagen, b with { HalbU = b.HalbU + Markise, HalbV = b.HalbV + Markise })) throw new Exception($"Markise {ort} {typ} {i} bei {j}");
                    for (int a = 0; a < i; a++)
                    {
                        var (w, z) = reihe[a].Umrisse(reihe[a].Bild!.Value);
                        if (Schneidet(wagen, w) || Schneidet(wagen, z) || Schneidet(zug, w) || Schneidet(zug, z))
                            throw new Exception($"Wagenkontakt {ort} {typ} {a}/{i} bei {j} {(hin ? "hin" : "zurück")} {reihe[a].Bild!.Value.Mitte} {p.Mitte} Stufen {reihe[a].Stufe},{k.Stufe}");
                    }
                }
            }
            if (!hin) Pruefe.Wahr(bogen.All(b => b > 2.8f), $"Kein Bogen {ort} {typ} {string.Join(",", bogen.Select(b => b.ToString("F2")))} Stufen {string.Join(",", reihe.Select(r => r.Stufe))} Stand {string.Join(" | ", reihe.Select(r => $"{r.Fahrstand.Stand:F0}/{r.Fahrstand.Heimlaenge:F0} {r.Sperrgrund}"))}");
            foreach (var k in reihe)
                Pruefe.Gleich(hin ? k.Halt : k.Hof, k.Bild!.Value, $"Endlage {ort} {typ} {anzahl} Hin={hin} Stände {string.Join(" | ", reihe.Select(r => { var f = r.Fahrstand; return $"{f.Stand:F1}/{f.HinLaenge:F1}/{f.Heimlaenge:F1} {(f.Zurueck ? "z" : "h")} Stufe {r.Stufe} {r.Sperrgrund} @{r.Bild!.Value.Mitte.X:F1},{r.Bild!.Value.Mitte.Y:F1} hof {r.Hof.Mitte.X:F1},{r.Hof.Mitte.Y:F1} halt {r.Halt.Mitte.X:F1},{r.Halt.Mitte.Y:F1}"; }))}");
        }
        KarrenDriftTests.Schreiben(aufnahme, sperren);
    }

    static void Pruefen(string kennung)
    {
        Karrenfreiraum.NurAlteFahrt = Environment.GetEnvironmentVariable("KARREN_ALT") == "1";
        Karrenfreiraum.NurUmfahrt = Environment.GetEnvironmentVariable("KARREN_UMF") == "1";
        KarrenDriftTests.Kennung = kennung;
        var karte = Stadtkarte.AusDatei(Datenpfad.Karte(kennung));
        var (sim, _) = Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos },
            Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft()), new NeuePartie(Rivalen: 1), karte: karte);
        var w = sim.Wirtschaft!;
        _netz = w.Karrennetz;
        var haus = w.KontoEroeffnen("Haus Probe", startvermoegen: 1000000);
        haus.Stand = 1;
        haus.WohnhausStufe = 1;
        haus.BerufLernen("Schmied");
        w.Wohnen.HauswertAktualisieren(haus);
        var halte = karte.Marktplaetze.ToDictionary(m => m, _ => new Dictionary<(Vector2 Ort, Vector2 Kurs, float Spur), IReadOnlyList<Kartenort>>());
        var kurzeWege = new List<(Kartengebaeude Markt, IReadOnlyList<Kartenort> Weg, float Spur)>();
        void Erfassen(Kartengebaeude markt, IReadOnlyList<Kartenort> weg, float spur)
        {
            var ende = weg[^1];
            var davor = weg[^2];
            var delta = new Vector2((float)(ende.X - davor.X), (float)(ende.Z - davor.Z));
            if (delta.LengthSquared() < 1e-8f) return;
            if (!halte[markt].TryAdd((new Vector2((float)ende.X, (float)ende.Z), Vector2.Normalize(delta), spur), weg)
                && weg.Zip(weg.Skip(1), (a, b) => a.Abstand(b)).Sum() < 40)
                kurzeWege.Add((markt, weg, spur));
        }
        foreach (var ort in w.Bauen.Bauorte(haus, new WerkstattBauen(Betriebsart.Giesserei, 0, 0, 0)).Cast<WerkstattBauen>())
            foreach (var f in w.FahrwegeAmBauort(ort)) Erfassen(f.Markt, f.Punkte, 0.9f);
        foreach (var l in w.FreieLiegenschaften.ToList()) w.BetriebEroeffnen(l.Name, l.Art, haus, "");
        foreach (var b in w.Betriebe)
            if (w.MarktplatzVon(b) is { } m && w.Karrenverlauf(b) is { Count: >= 2 } p)
            {
                Erfassen(m, p, b.InDerStadt ? 0.9f : 0);
                if (!b.InDerStadt && karte.Gebaeude.FirstOrDefault(g => g.Betrieb == b.Name) is { Baustein.KarrenAnker: { Length: 2 } anker } g)
                {
                    var x = Kartengeometrie.Dreh(1, 0, g.Drehung);
                    UmlandReihen[p] = Karrenfreiraum.UmlandReihe(new((float)x.X, (float)x.Z), (float)anker[0]);
                }
            }
        foreach (var (markt, orte) in halte)
        {
            Pruefe.Wahr(orte.Count > 0, $"{kennung} {markt.Name} ohne Halte");
            var staende = Staende(markt);
            _staende = staende;
            // Das Umfeld wie im Spiel (KW-8): Stände samt Markisen, Brunnen, Marktkreuz, Bänke und die Häuser um den Halt
            var moebel = _moebel = Moebel(markt);
            List<Rechteck> Umfeld(IReadOnlyList<Kartenort> weg) =>
                [.. staende, .. moebel, .. Haeuser(karte, new((float)weg[^1].X, (float)weg[^1].Z), new((float)weg[0].X, (float)weg[0].Z))];
            ZieherAbstand = float.MaxValue;
            _markisen = staende.Where(r => Math.Abs(r.HalbU - 1.65f * (float)markt.Massstab) < 0.001f).ToList();
            foreach (var typ in new[] { "Handkarren", "Pferdekarren", "Großer Pferdekarren" })
            {
                _markisenFach = $"{kennung} {markt.Name} {typ}";
                foreach (var kurz in kurzeWege.Where(k => k.Markt == markt))
                    foreach (var anzahl in new[] { 1, 2, 3 })
                        Rundfahrt($"{kennung} {markt.Name} Hof {kurz.Weg[0]}", kurz.Weg, kurz.Spur, Umfeld(kurz.Weg), typ, anzahl);
                int alt = 0, neu = 0, hinten = 0;
                var wende = Gespannlauf.Wendeabstand(typ);
                var abstand = typ == "Handkarren" ? 4.61f : typ == "Pferdekarren" ? 7.3f : 9.27f;
                foreach (var (halt, weg) in orte)
                {
                    var umfeld = Umfeld(weg);
                    if (markt.Name == "Alter Markt" && Math.Abs(halt.Ort.Y + 125.5f) < 0.01f)
                    {
                        // Engstelle Rheingasse, Zufahrten 11 und 12, Startwert 42.
                        umfeld.Add(new(30, -144, 0, -1, 2, 4));
                        umfeld.Add(new(29.82379f, -130, 0, -1, 3.75f, 3.524229f));
                        umfeld.Add(new(44.17621f, -136, 0, 1, 3.75f, 3.524229f));
                        umfeld.Add(new(44, -130, 0, 1, 2, 4));
                    }
                    foreach (var anzahl in new[] { 1, 2, 3 })
                        Rundfahrt($"{kennung} {markt.Name} {halt.Ort}", weg, halt.Spur, umfeld, typ, anzahl);
                    if (Trifft(typ, weg, halt.Spur, 0, staende)) alt++;
                    if (Trifft(typ, weg, halt.Spur, wende, staende)) neu++;
                    if (Trifft(typ, weg, halt.Spur, wende, staende, abstand)) hinten++;
                }
                Console.WriteLine($"DRIFT {kennung} {typ}: {KarrenDriftTests.Fach(typ)}");
                foreach (var fall in new[] { "gerade", "Kurve", "rückwärts" })
                    Console.WriteLine($"DRIFTFALL {kennung} {typ} {fall}: {KarrenDriftTests.Fach(typ + " " + fall)}");
                Console.WriteLine($"STUFEN {kennung} {typ}: {KarrenDriftTests.StufenText(typ)}; Umfahrten {Karrenfreiraum.Umfahrten}; rollend eingelenkt {Karrenfreiraum.Eingelenkt}, gedreht {Karrenfreiraum.Gedreht}; Handkarren auf der Stelle {string.Join(", ", Karrenfreiraum.AmPlatz.Select(e => $"{e.Key}°: {e.Value}"))}, Schleife {Karrenfreiraum.Schleife} ({string.Join(", ", Karrenfreiraum.Grund.Select(e => $"{e.Key} {e.Value}"))})");
                Console.WriteLine($"GRUPPE {kennung} {typ}: {string.Join(", ", Gruppengrund.Select(e => $"{e.Key} {e.Value}"))}");
                Gruppengrund.Clear();
                Console.WriteLine($"EINLENKEN {kennung} {markt.Name} {typ}: {string.Join(", ", Karrenfreiraum.Einlenkgrund.Select(e => $"{e.Key} {e.Value}"))}");
                Karrenfreiraum.Einlenkgrund.Clear();
                Console.WriteLine($"DRIFTROLLEND {kennung} {typ}: {KarrenDriftTests.Fach("Rollend " + typ)}");
                Pruefe.Wahr(KarrenDriftTests.Fach("Rollend " + typ).Groesste < 20 && KarrenDriftTests.Fach("Rollend " + typ).UeberZweiMm < 0.02 * KarrenDriftTests.Fach("Rollend " + typ).Schritte + 1, $"Querdrift der rollenden Bahnen {kennung} {typ}: {KarrenDriftTests.Fach("Rollend " + typ)}");
                Console.WriteLine($"DRIFTBAHN {kennung} {typ}: {KarrenDriftTests.Fach("Bahn " + typ)}");
                if (typ == "Handkarren") Console.WriteLine($"ZIEHER {kennung} {markt.Name}: kleinster Abstand Zieher-Kasten beim Drehen {ZieherAbstand:F2} m");
                if (MarkisenAbstand.TryGetValue(_markisenFach, out var ma))
                    Console.WriteLine($"MARKISE {_markisenFach}: kleinster Abstand Kasten {ma.Kasten:F2} m, Zug {ma.Zug:F2} m");
                if (MoebelAbstand.TryGetValue(_markisenFach, out var mo))
                    Console.WriteLine($"MOEBEL {_markisenFach}: kleinster Abstand zu Brunnen, Kreuz und Bänken Kasten {mo.Kasten:F2} m, Zug {mo.Zug:F2} m");
                Console.WriteLine($"WENDE {kennung} {markt.Name} {typ} {orte.Count} vorher {alt} nachher {neu} dahinter {hinten}");
                Pruefe.Gleich(0, neu + hinten, $"{kennung} {markt.Name} {typ}");
                if (typ != "Handkarren" && markt.Name is "Neumarkt" or "Marktplatz" && kennung is "greybox" or "koeln")
                    Pruefe.Wahr(alt > 0, "Die Gegenprobe muss den alten Fehler erkennen");
            }
        }
    }
}
