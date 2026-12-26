using System.Numerics;
using Reichsgilde;

/// <summary>
/// Figuren prüfen ihre Entscheidung an der wirklichen Fahrt der Wagen (<see cref="Karrenvorschau"/>, 25.12.2026): Wagen fahren am Kunibertswall um die Ecke zum Alten Markt, parken dort ein und
/// aus und fahren heim; auf denselben Straßen gehen Leute. Fester Durchgang ohne Zufall mit den echten Bahnen, Gespannen, Häusern und Schritten.
/// </summary>
static class KarrenvorschauTests
{
    // Die Häuser an der Ecke und der Einfahrt (Mitte, Richtung, halbe Länge und Breite)
    static readonly Begehbarkeit Stadt = Haeuser();

    static Begehbarkeit Haeuser()
    {
        var b = new Begehbarkeit();
        foreach (var (x, z, ux, uz, u, v) in new[]
        {
            (44.13f, -143f, 0f, 1f, 2.59f, 3.03f), (44.18f, -136f, 0f, 1f, 3.75f, 3.52f), (44f, -130f, 0f, 1f, 2f, 4f), (44.18f, -126f, 0f, 1f, 1.75f, 3.52f),
            (30f, -144f, 0f, -1f, 2f, 4f), (29.82f, -130f, 0f, -1f, 3.75f, 3.52f), (22.18f, -131.37f, -0.999f, 0.0438f, 3f, 4f), (14.23f, -130.81f, -0.9987f, 0.0518f, 2.75f, 3.52f),
        }) b.Hinzu(x, z, ux, uz, -uz, ux, u, v);
        return b;
    }

    // Drei Gehwege über die Ecke bei 37/−138: aus der Rheingasse in den Wall, vom Wall in die Rheingasse und vom Wall nach Norden; dazu, bei welchem Meter die Ecke liegt
    static readonly (Passantenspur.Polylinie Weg, float Ecke)[] Gehwege = [Gehweg(false, new(37, -95)), Gehweg(true, new(37, -95)), Gehweg(true, new(37, -165))];

    static (Passantenspur.Polylinie, float) Gehweg(bool vomWall, Vector2 gasse)
    {
        var wall = Vorlauffahrt.Weg[..^1]; // ohne das letzte Stück zum Markt endet er an der Ecke
        var orte = vomWall ? wall.Append(gasse).ToArray() : wall.Append(gasse).Reverse().ToArray();
        var linie = new Passantenspur.Polylinie(orte.Select(o => (o.X, o.Y)).ToArray(), orte.Skip(1).Select((o, i) => o.X == 37 && orte[i].X == 37 ? 2.5f : 2f).ToArray());
        var bis = Array.IndexOf(orte, new Vector2(37, -138));
        return (linie, Enumerable.Range(0, bis).Sum(i => Vector2.Distance(orte[i], orte[i + 1])));
    }

    /// <summary>
    /// Ein Wagen fährt, viele Figuren gehen (jede für sich): wie viele er tiefer als 10 cm trifft, wie tief höchstens (unter 0: so viel Luft blieb) und wie viele unruhig werden
    /// (mehr als zweimal in 5 s zwischen Gehen und Stehen); dazu, wie oft welche im Stehen nur ein paar Zentimeter gerückt sind.
    /// </summary>
    static (int Figuren, int Tief, float Tiefste, string Wo, int Unruhig, int Zuckeln) Durchgang(Vorlauffahrt f, float spiel, int bilder, bool vorschau)
    {
        var (dt, steht) = (1f / bilder, f.Parken is not null);
        var zug = new Vector2((float)f.Lauf.ZugX, (float)f.Lauf.ZugZ);
        var leute = new List<(Strassengaenger Figur, float[] Tief)>();
        foreach (var (weg, ecke) in Gehwege)
            foreach (var geht in new[] { 0.71f, 1f, 1.3f, 1.9f })
                for (var (start, i) = (Math.Max(1f, ecke - 75f), 1); start < ecke + 25f; start += 4f, i++)
                    // Am Anfang noch weit genug weg, sonst hätte sie ihn schon vorher gesehen
                    if (weg.Bei(start) is var o && Vector2.Distance(new(o.X, o.Z), zug) > (steht ? 7f : 20f)) leute.Add((new(weg, Stadt, 7 * (1 + i % 3), start, geht, spiel, vorschau), [-99f]));
        var streifen = new Karrenausweichen.Streifen();
        for (var danach = 0f; danach < 4f;)
        {
            f.Zeigen(streifen, dt); // die Figuren gehen vor den Wagen
            foreach (var (figur, _) in leute) if (!figur.AmEnde) figur.Weiter([streifen], dt);
            f.Weiter(dt);
            if (f.AmZiel) danach += dt * spiel;
            foreach (var (figur, tief) in leute) if (!figur.AmEnde) tief[0] = Math.Max(tief[0], figur.Tiefe(f.Lauf, f.Typ));
        }
        var (schlimm, wer) = leute.Select(l => (l.Tief[0], l.Figur)).MaxBy(l => l.Item1);
        return (leute.Count, leute.Count(l => l.Tief[0] > 0.1f), schlimm, $"{f.Name}, {wer}", leute.Count(l => l.Figur.Unruhig), leute.Sum(l => l.Figur.Zuckeln));
    }

    /// <summary>
    /// Leute gehen auf dieser Straße und bekommen einen neuen Weg, sobald der Wagen nur noch so viele Meter von ihnen weg ist (je Stelle eine Entfernung, reihum): Er beginnt, wo sie gerade sind,
    /// auch neben der Mitte, und führt <paramref name="lang"/> Meter weiter oder zurück. Wie viele der Wagen danach tiefer als 10 cm trifft.
    /// </summary>
    static (int Figuren, int Tief, string Wo) Umkehrende(Vorlauffahrt f, Passantenspur.Polylinie strasse, IEnumerable<float> stellen, float[] weit, float lang, float spiel, bool vorschau)
    {
        var offen = stellen.Select((s, i) => (Stelle: s, Weit: weit[i % weit.Length])).Where(o => Entfernt(o.Stelle) > o.Weit).ToList(); // sonst war er schon vorher so nah
        var (leute, streifen) = (new List<(Strassengaenger Figur, string Wo, float[] Tief)>(), new Karrenausweichen.Streifen());
        for (; !f.AmZiel; f.Weiter(1f / 15))
        {
            foreach (var (figur, _, tief) in leute) if (!figur.AmEnde) tief[0] = Math.Max(tief[0], figur.Tiefe(f.Lauf, f.Typ));
            foreach (var o in offen.Where(o => Entfernt(o.Stelle) <= o.Weit).ToArray())
            {
                offen.Remove(o);
                foreach (var vor in new[] { 0.5f, -0.5f })
                {
                    var weg = new Passantenspur.Polylinie(Enumerable.Range(0, (int)(2 * lang) + 1).Select(i => strasse.Bei(o.Stelle + vor * i)).ToArray(), Enumerable.Repeat(2f, (int)(2 * lang)).ToArray());
                    var ((x, z), rechts) = (weg.Bei(0f), Passantenspur.Gehen(weg, 0, weg.Laenge, 0f, (0f, 0f), false).Rechts);
                    foreach (var neben in new[] { -1.2f, -0.6f, 0f, 0.6f, 1.2f })
                    {
                        var geht = new[] { 0.71f, 1f, 1.3f, 1.9f }[leute.Count % 4];
                        leute.Add((new(weg, Stadt, 7 * (1 + leute.Count % 3), 0f, geht, spiel, vorschau, kehrtUm: (rechts.X * neben, rechts.Z * neben)),
                            $"{f.Name}, noch {o.Weit} m weg: {geht} m/s, {neben} m neben ihrem Weg bei {x:0.0}/{z:0.0}, {weg.Laenge:0} m lang", [-99f]));
                    }
                }
            }
            f.Zeigen(streifen, 1f / 15);
            foreach (var (figur, _, _) in leute) if (!figur.AmEnde) figur.Weiter([streifen], 1f / 15);
        }
        var schlimm = leute.MaxBy(l => l.Tief[0]);
        return (leute.Count, leute.Count(l => l.Tief[0] > 0.1f), $"{schlimm.Wo}: {schlimm.Tief[0] * 100:0} cm");

        float Entfernt(float stelle)
        {
            var ((x, z), (kasten, zug)) = (strasse.Bei(stelle), Marktparkraum.Huellen(f.Lauf, f.Typ));
            return Math.Min(kasten.Abstand(x, z), zug.Abstand(x, z));
        }
    }

    // Wie tief (unter 0: wie viel Luft) der Wagen in ihr höchstens steckt, während er eine Zeit lang fährt
    static float Tiefste(Strassengaenger g, Vorlauffahrt f, float sekunden)
    {
        var (streifen, tief) = (new Karrenausweichen.Streifen(), -99f);
        for (var t = 0f; t < sekunden; t += 1f / 15)
        {
            f.Zeigen(streifen, 1f / 15);
            g.Weiter([streifen], 1f / 15);
            f.Weiter(1f / 15);
            tief = Math.Max(tief, g.Tiefe(f.Lauf, f.Typ));
        }
        return tief;
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Karrenvorschau: An der Ecke und an den Stellplätzen fährt kein Wagen tiefer als 10 cm in eine Figur", () =>
        {
            var (figuren, ohne, tiefste, unruhig, unruhigOhne, zuckeln) = (0, 0, -1f, 0, 0, 0);
            foreach (var spiel in new[] { 1f, 4f })
                foreach (var (typ, hin, platz) in new[] { ("Handkarren", true, 0), ("Pferdekarren", true, -1), ("Handkarren", false, 0), ("Pferdekarren", false, -1) })
                {
                    var neu = Durchgang(new(typ, hin, platz, spiel, bekannt: false), spiel, 30, vorschau: true);
                    Pruefe.Wahr(neu.Tief == 0, $"{neu.Wo}: {neu.Tiefste * 100:0} cm tief im Wagen ({neu.Tief} von {neu.Figuren})");
                    (figuren, tiefste, unruhig, zuckeln) = (figuren + neu.Figuren, Math.Max(tiefste, neu.Tiefste), unruhig + neu.Unruhig, zuckeln + neu.Zuckeln);
                    var alt = Durchgang(new(typ, hin, platz, spiel, bekannt: false), spiel, 30, vorschau: false);
                    (ohne, unruhigOhne) = (ohne + alt.Tief, unruhigOhne + alt.Unruhig);
                }
            Console.WriteLine($"KARRENVORSCHAU {figuren} Figuren, keine näher als {-tiefste * 100:0} cm; ohne Vorschau {ohne} tiefer als 10 cm im Wagen");
            Console.WriteLine($"KARRENVORSCHAU unruhig (mehr als zweimal in 5 s zwischen Gehen und Stehen): {unruhig}, ohne Vorschau {unruhigOhne}; im Stehen gezuckt: {zuckeln}");
            Pruefe.Wahr(ohne > 50, $"Gegenprobe: ohne Vorschau nur {ohne} Figuren im Wagen");
            Pruefe.Wahr(unruhig <= 4 && unruhigOhne > 100, $"{unruhig} Figuren unruhig, ohne Vorschau {unruhigOhne}");
            // Wer wartet, rückt nicht in kleinen Schritten nach (ohne die Schwelle über 200)
            Pruefe.Wahr(zuckeln <= 30, $"{zuckeln} mal im Stehen nur ein paar Zentimeter gerückt");
        });

        yield return ("Karrenvorschau: Wer eben erst dicht vor einem Wagen erscheint, ist erst zu sehen, wenn er sie nicht mehr trifft", () =>
        {
            // Der Handkarren biegt am Alten Markt in seinen Stellplatz, und überall in der Einfahrt erscheinen Leute mitten auf ihrem Weg (er war eben erst fertig gesucht): auf der breiten
            // Straße und auf dem schmalen Weg zu einer Haustür, auf dem sie nicht ausweichen können
            var haustuer = new Passantenspur.Polylinie([(37.3f, -105f), (37f, -126f), (36.8f, -126.8f), (36.5f, -126.95f), (33f, -127.5f)], [1f, 0.95f, 0.8f, 0.7f]);
            var (tief, ohne, wo) = (0, 0, "");
            foreach (var vorschau in new[] { true, false })
                foreach (var spiel in new[] { 1f, 4f })
                {
                    var (f, streifen) = (new Vorlauffahrt("Handkarren", true, 0, spiel, bekannt: false), new Karrenausweichen.Streifen());
                    var leute = new List<(Strassengaenger Figur, float[] Tief)>();
                    for (var naechster = 60f; !f.AmZiel; f.Weiter(1f / 15))
                    {
                        if (f.Gefahren >= naechster)
                        {
                            naechster += 1f;
                            foreach (var (weg, ab, nummer) in new[] { (Gehwege[0].Weg, Gehwege[0].Ecke - 18f, 14), (Gehwege[1].Weg, Gehwege[1].Ecke + 8f, 14), (haustuer, 14f, 7), (haustuer, 14.5f, 14) })
                                for (var start = ab; start < ab + 10f; start++) leute.Add((new(weg, Stadt, nummer, start, 1f, spiel, vorschau), [-99f]));
                        }
                        f.Zeigen(streifen, 1f / 15);
                        foreach (var (figur, tiefste) in leute)
                        {
                            if (figur.AmEnde) continue;
                            if (figur.Sichtbar) tiefste[0] = Math.Max(tiefste[0], figur.Tiefe(f.Lauf, f.Typ));
                            figur.Weiter([streifen], 1f / 15);
                        }
                    }
                    var (zahl, schlimm) = (leute.Count(l => l.Tief[0] > 0.1f), leute.MaxBy(l => l.Tief[0]));
                    if (vorschau) (tief, wo) = (tief + zahl, $"{wo} Tempo {spiel}: {schlimm.Figur} {schlimm.Tief[0] * 100:0} cm"); else ohne += zahl;
                }
            Pruefe.Wahr(tief == 0 && ohne > 50, $"{tief} mit und {ohne} ohne Vorschau tiefer als 10 cm im Wagen;{wo}");
        });

        yield return ("Karrenvorschau: Kehrt sie mitten auf der Straße um, geht sie dem Wagen noch aus dem Weg", () =>
        {
            // Am Anfang ihres neuen Weges kann sie erst zur Seite, wenn sie ein paar Schritte weitergeht, an dessen Ende nicht mehr. Wo der Wagen näher sein könnte, als hier steht, reicht
            // manchen die Zeit nicht: vor dem breitesten und an der Ecke, wenn er heimfährt und weit ausschwenkt
            var (figuren, tief, ohne, wo) = (0, 0, 0, "");
            foreach (var (spiel, lang) in new[] { (1f, 40f), (4f, 40f), (4f, 9f) })
            {
                // Auf gerader Straße: Er fährt in deren Mitte oder auf einer Seite
                foreach (var (typ, faehrt, weit) in new[] { ("Handkarren", 0.83f, new[] { 5f, 8f, 12f }), ("Pferdekarren", 0.667f, [5f, 8f, 12f]), ("Großer Pferdekarren", 1.083f, [8f, 12f]) })
                    foreach (var mitte in new[] { 0f, 0.9f, -0.9f })
                        Dazu(Umkehrende(new(typ, [new(0, 0), new(0, 70)], 25f, faehrt, spiel), new([(mitte, 0f), (mitte, 100f)], [2f]), weit.Select(_ => 50f), weit, lang, spiel, vorschau: true));
                // Vor und hinter der Ecke
                foreach (var (typ, hin, platz, weit) in new[]
                {
                    ("Handkarren", true, 0, new[] { 5f, 8f, 12f }), ("Pferdekarren", true, -1, [5f, 8f, 12f]), ("Handkarren", false, 0, [8f, 12f]), ("Pferdekarren", false, -1, [8f, 12f]),
                    ("Großer Pferdekarren", false, -1, [12f]),
                })
                {
                    if (lang < 40f && typ[0] == 'G') continue; // vor dem breitesten Wagen fehlt auf dem kurzen Weg der Platz
                    var (weg, ecke) = Gehwege[1];
                    var stellen = Enumerable.Range(0, 8).Select(i => ecke - 20f + 5f * i).ToArray();
                    Dazu(Umkehrende(new(typ, hin, platz, spiel), weg, stellen, weit, lang, spiel, vorschau: true));
                    if (spiel > 1f) ohne += Umkehrende(new(typ, hin, platz, spiel), weg, stellen, weit, lang, spiel, vorschau: false).Tief;
                }
            }
            Console.WriteLine($"KARRENVORSCHAU {figuren} Umkehrende, {tief} tiefer als 10 cm im Wagen, ohne Vorschau {ohne}");
            Pruefe.Wahr(tief == 0 && ohne > 50, $"{tief} von {figuren} tiefer als 10 cm im Wagen, ohne Vorschau {ohne};{wo}");

            void Dazu((int Figuren, int Tief, string Wo) u) => (figuren, tief, wo) = (figuren + u.Figuren, tief + u.Tief, u.Tief > 0 ? $"{wo} {u.Wo};" : wo);
        });

        yield return ("Karrenvorschau: Vor einem Wagen weicht sie nicht in einen anderen aus, ob er fährt oder steht, und nicht in eine Hauswand", () =>
        {
            // Auf einer 6 m breiten Straße kommt ihr in ihrer Spur ein Handkarren entgegen, und sie wollte geradeaus weiter. Auf einer Seite ist kein Platz: Dort kommt noch einer, dort
            // steht einer, oder ein Haus ragt bis nahe an die Mitte vor
            var frei = Math.Sign(Ziel(null, null, false));
            Pruefe.Wahr(frei != 0, "ohne Hindernis geht sie zur Seite");
            foreach (var seite in new[] { frei, -frei })
            {
                foreach (var zuerst in new[] { true, false })
                {
                    Pruefe.Gleich(-seite, Math.Sign(Ziel(Wagen(2f * seite, 30f, faehrt: true), null, zuerst)), $"Seite, ein zweiter kommt auf Seite {seite} (zuerst in der Liste: {zuerst})");
                    Pruefe.Gleich(-seite, Math.Sign(Ziel(Wagen(2f * seite, 40f, faehrt: false), null, zuerst)), $"Seite, ein zweiter steht auf Seite {seite} (zuerst in der Liste: {zuerst})");
                }
                var haus = new Begehbarkeit();
                haus.Hinzu(3f * seite, 40f, 0f, 1f, 1f, 0f, 8f, 2f); // seine Wand steht 1 m neben der Wegmitte
                Pruefe.Gleich(-seite, Math.Sign(Ziel(null, haus, false)), $"Seite, ein Haus ragt auf Seite {seite} vor");
            }

            static Karrenausweichen.Streifen Wagen(float x, float meter, bool faehrt)
            {
                var (f, s) = (new Vorlauffahrt("Handkarren", [new(x, 0f), new(x, 80f)], meter, 0.83f, 1f), new Karrenausweichen.Streifen());
                for (var i = 0; i < 10; i++) { f.Zeigen(s, 1f / 30); if (faehrt) f.Weiter(1f / 30); }
                f.Zeigen(s, 1f / 30);
                return s;
            }

            // Wohin sie geht (Meter rechts der Wegmitte), 0: Sie bleibt bei ihrer Entscheidung oder in ihrer Spur
            static float Ziel(Karrenausweichen.Streifen? anderer, Begehbarkeit? stadt, bool zuerst)
            {
                var weg = new Passantenspur.Polylinie([(0f, 60f), (0f, 0f)], [3f]);
                const int nummer = 6; // ihre Spur liegt nahe an der Wegmitte
                const float strecke = 20f;
                var spur = Passantenspur.Gehen(weg, nummer, weg.Laenge, strecke, (0f, 0f), false).Versatz.X;
                var proben = Enumerable.Range(-1, Karrenausweichen.Sicht + 2).Select(k => new Karrenausweichen.Probe(0f, 60f - strecke - k, 1f, 0f)).ToArray();
                var wagen = new List<Karrenausweichen.Streifen> { Wagen(spur, 30f, faehrt: true) };
                if (anderer is not null) wagen.Insert(zuerst ? 0 : 1, anderer);
                var e = Karrenvorschau.Pruefen(new(), new(weg, weg.Laenge, strecke, nummer, (0f, 0f), 0.24f, spur, 1f, 1f, 0f, false), new(spur, 0, false, false, float.MinValue, float.MaxValue), wagen, proben, stadt);
                return e.Aktiv && Math.Abs(e.Ziel) > 0.9f ? e.Ziel : 0f;
            }
        });

        yield return ("Karrenvorschau: Auf dem Markt rechnet sie mit dem Raum bis zu den Ständen, nicht mit der Breite ihres Weges", () =>
        {
            // Eine Sonderfahrt beginnt auf dem Markt: Dicht vor ihr erscheint ein Handkarren und fährt geradeaus; sie kommt schräg und biegt ab. Ihr Weg ist nur 2 m breit, der Platz lässt ihr
            // 2,5 m nach jeder Seite
            var (tief, ohne, wo) = (0, 0, "");
            foreach (var vorschau in new[] { true, false })
                foreach (var spiel in new[] { 1f, 4f })
                    foreach (var (grad, dreh, knick) in new[] { (0, 45, 3), (0, -45, 3), (30, 45, 1), (30, -45, 1), (90, -45, 1), (60, -45, 3) })
                        foreach (var vor in new[] { 4f, 5f, 6f, 7f })
                            for (var neben = -1f; neben <= 3f; neben += 0.5f)
                            {
                                var (hin, danach) = (Richtung(grad), Richtung(grad + dreh));
                                var ort = new Vector2(neben, 30f);
                                var weg = new Passantenspur.Polylinie(new[] { ort - 6 * hin, ort + knick * hin, ort + knick * hin + 20 * danach }.Select(o => (o.X, o.Y)).ToArray(), [1f, 1f]);
                                var g = new Strassengaenger(weg, new Begehbarkeit(), 7, 6f, 1.15f, spiel, vorschau, 0.17f, markt: (_, _, _, _, _) => (-2.5f, 2.5f, true));
                                g.Weiter([], 1f / 15);
                                var f = new Vorlauffahrt("Handkarren", [new(0f, 0f), new(0f, 80f)], 27.4f - vor, 0.9f, spiel);
                                var (streifen, tiefste) = (new Karrenausweichen.Streifen(), -1f);
                                while (!g.AmEnde && f.Gefahren < 20f)
                                {
                                    f.Zeigen(streifen, 1f / 15);
                                    g.Weiter([streifen], 1f / 15);
                                    f.Weiter(1f / 15);
                                    tiefste = Math.Max(tiefste, g.Tiefe(f.Lauf, f.Typ));
                                }
                                if (tiefste <= 0.1f) continue;
                                if (vorschau) (tief, wo) = (tief + 1, $"Tempo {spiel}, {grad} Grad, dann {dreh}, {vor} m vor ihm, {neben} m daneben: {tiefste * 100:0} cm"); else ohne++;
                            }
            Pruefe.Wahr(tief == 0 && ohne > 10, $"{tief} mit und {ohne} ohne Vorschau tiefer als 10 cm im Wagen; {wo}");

            static Vector2 Richtung(float grad) => new(-MathF.Sin(grad * MathF.PI / 180), -MathF.Cos(grad * MathF.PI / 180));
        });

        yield return ("Karrenvorschau: Wer wartet, tritt nur für den Wagen zur Seite, nicht wegen des Schritts vor anderen Figuren", () =>
        {
            // Sie soll bleiben (Ziel = wo sie mit dem Schritt vor anderen schon steht): kein Restweg, sonst wanderte sie weiter
            var bleibt = Karrenausweichen.TrittRest(0.9f, 0.5f, 0.4f, -1f, 1f);
            // Sie ist am Ziel, andere schieben sie 30 cm weg: Sie hält nicht dagegen
            var geschoben = Karrenausweichen.TrittRest(0.6f, 0.6f, 0.3f, -1.2f, 1.2f);
            var tritt = Karrenausweichen.TrittRest(0.6f, 0.1f, 0f, -1f, 1f);
            Pruefe.Wahr(bleibt == 0f && geschoben == 0f && Math.Abs(tritt - 0.5f) < 1e-4f && Karrenausweichen.TrittWeiter(false, tritt)
                && !Karrenausweichen.TrittWeiter(false, 0.09f) && Karrenausweichen.TrittWeiter(true, 0.09f) && !Karrenausweichen.TrittWeiter(true, 0.01f),
                $"bleibt {bleibt}, geschoben {geschoben}, Schritt {tritt}");
        });

        yield return ("Karrenvorschau: Schieben andere eine Wartende, macht sie erst ab 10 cm Schritte, nicht bei jedem Zentimeter", () =>
        {
            var (geht, von, quer, zucken, schritte) = (false, 0f, 0f, 0, 0);
            for (var bild = 0; bild < 60; bild++)
            {
                // anfangs alle vier Bilder ein Zentimeter (zusammen 9 cm), ab Bild 40 zehn Bilder lang je 3 cm
                var ruck = bild >= 40 && bild < 50 ? 0.03f : bild < 36 && bild % 4 == 0 ? 0.01f : 0f;
                quer += ruck;
                geht = Karrenausweichen.SchubSchritte(geht, ref von, quer, ruck > 0, false);
                if (geht) (zucken, schritte) = bild < 40 ? (zucken + 1, schritte) : (zucken, schritte + 1);
            }
            var tritt = 0.5f;
            var selbst = Karrenausweichen.SchubSchritte(true, ref tritt, 0.8f, true, true); // tritt sie ohnehin zur Seite, zählt es von dort
            Pruefe.Wahr(zucken == 0 && schritte == 10 && !geht && !selbst && tritt == 0.8f, $"{zucken} Bilder Zucken, {schritte} Bilder Schritte, {selbst} {tritt}");
        });

        yield return ("Karrenvorschau: Hinter einem langsamen Wagen und zwischen zwei geht sie in ihrem Tempo mit, statt immer wieder anzuhalten und anzufahren", () =>
        {
            // Die Wagen fahren in ihrer Richtung, sie ist schneller; auf der schmalen Straße kommt sie nicht vorbei. Zwei fahren hintereinander, etwas neben der Mitte versetzt
            var (unruhig, ohne, tief, wechsel) = (0, 0, 0, 0);
            foreach (var vorschau in new[] { true, false })
                foreach (var (typ, faehrt, versatz, abstand, halb) in new[] { ("Pferdekarren", 0.667f, 0f, 0f, 1f), ("Handkarren", 0.83f, 0f, 0f, 2f),
                    ("Pferdekarren", 0.667f, 0.5f, 9f, 1.5f), ("Pferdekarren", 0.667f, 0.5f, 13f, 1.5f), ("Pferdekarren", 0.667f, -0.5f, 13f, 1.5f) })
                {
                    var wagen = (abstand > 0f ? new[] { (versatz, 15f), (-versatz, 15f + abstand) } : [(0f, 15f)])
                        .Select(w => (Fahrt: new Vorlauffahrt(typ, [new(w.Item1, 0f), new(w.Item1, 300f)], w.Item2, faehrt, 1f), Streifen: new Karrenausweichen.Streifen())).ToList();
                    var weg = new Passantenspur.Polylinie([(0f, 0f), (0f, 300f)], [halb]);
                    var leute = (from geht in new[] { 1f, 1.3f, 1.9f } from i in Enumerable.Range(0, 6) select new Strassengaenger(weg, new Begehbarkeit(), 1 + i, 2f + 2f * i, geht, 1f, vorschau)).ToList();
                    var streifen = wagen.Select(w => w.Streifen).ToList();
                    var tiefer = new HashSet<Strassengaenger>();
                    for (var t = 0f; t < 30f; t += 1f / 15)
                    {
                        foreach (var w in wagen) w.Fahrt.Zeigen(w.Streifen, 1f / 15);
                        foreach (var figur in leute) figur.Weiter(streifen, 1f / 15);
                        foreach (var w in wagen) w.Fahrt.Weiter(1f / 15);
                        foreach (var figur in leute) if (wagen.Any(w => figur.Tiefe(w.Fahrt.Lauf, w.Fahrt.Typ) > 0.1f)) tiefer.Add(figur);
                    }
                    if (vorschau) (unruhig, tief, wechsel) = (unruhig + leute.Count(l => l.Unruhig), tief + tiefer.Count, Math.Max(wechsel, leute.Max(l => l.Wechsel)));
                    else ohne += leute.Count(l => l.Unruhig);
                }
            Console.WriteLine($"KARRENVORSCHAU hinter und zwischen langsamen Wagen: in 30 s höchstens {wechsel} Wechsel zwischen Gehen und Stehen, unruhig {unruhig}, tiefer als 10 cm {tief}, ohne Vorschau unruhig {ohne}");
            Pruefe.Wahr(unruhig == 0 && tief == 0 && wechsel <= 2 && ohne > 10, $"{unruhig} unruhig, {tief} tiefer als 10 cm im Wagen, höchstens {wechsel} Wechsel, ohne Vorschau {ohne} unruhig");
        });

        yield return ("Karrenvorschau: Steht hinter einem wegfahrenden Wagen einer quer im Weg, hält sie auch vor dem", () =>
        {
            // Vor ihr fährt ein Handkarren langsam davon, 19 m weiter steht einer quer über die ganze Gasse. Sie darf den fahrenden überholen lassen, muss aber vor dem stehenden halten
            foreach (var quer in new[] { 0.5f, 0.9f })
            {
                var steht = new Vorlauffahrt("Handkarren", [new(-10f, 20f), new(10f, 20f)], 10f, 0f, 1f);
                var faehrt = new Vorlauffahrt("Handkarren", [new(quer, -5f), new(quer, 60f)], 14f, 0.9f, 1f);
                var g = new Strassengaenger(new([(0f, 0f), (0f, 40f)], [1.2f]), new Begehbarkeit(), 7, 1f, 1.3f, 1f, true);
                var (s1, s2, naechste) = (new Karrenausweichen.Streifen(), new Karrenausweichen.Streifen(), -99f);
                for (var t = 0f; t < 20f; t += 1f / 15)
                {
                    steht.Zeigen(s1, 1f / 15);
                    faehrt.Zeigen(s2, 1f / 15);
                    g.Weiter([s1, s2], 1f / 15);
                    faehrt.Weiter(1f / 15);
                    naechste = Math.Max(naechste, g.Tiefe(steht.Lauf, steht.Typ));
                }
                Pruefe.Wahr(naechste < -0.5f && g.Steht, $"Wagen {quer} m neben der Mitte: {-naechste * 100:0} cm Luft zum stehenden Wagen, steht {g.Steht}");
            }
        });

        yield return ("Karrenvorschau: Wer von anderen aufgehalten wird, rechnet nicht damit, gleich loszugehen, und tritt früher zur Seite", () =>
        {
            // Sie steht mitten in der Gasse, die ein Handkarren schräg quert; andere halten sie auf. Vor dem Wagen kommt sie so nicht mehr ganz weg, aber viel weiter als ohne die Regel (85 cm)
            var (dx, dz) = (MathF.Sin(MathF.PI / 3), MathF.Cos(MathF.PI / 3));
            var weg = new Passantenspur.Polylinie([(-10f * dx, 10f - 10f * dz), (10f * dx, 10f + 10f * dz)], [2f]);
            var g = new Strassengaenger(weg, new Begehbarkeit(), 7, 10.8f, 1.3f, 1f, true) { Gehalten = true };
            var tief = Tiefste(g, new("Handkarren", [new(0f, -30f), new(0f, 60f)], 24f, 0.83f, 1f), 24f);
            Pruefe.Wahr(tief < 0.5f, $"{tief * 100:0} cm tief im Wagen");
        });

        yield return ("Karrenvorschau: Wer im Freien ankommt, bleibt stehen, und sie rechnet damit, wenn der Wagen dort vorbeikommt", () =>
        {
            // Ihr Weg endet dicht an der Fahrlinie; ohne die Regel ginge sie hin und bliebe dort stehen (54 cm tief)
            var weg = new Passantenspur.Polylinie([(-12f, 10f), (-0.5f, 10f)], [2f]);
            var g = new Strassengaenger(weg, new Begehbarkeit(), 7, 4f, 1.3f, 1f, true, draussen: true);
            var tief = Tiefste(g, new("Handkarren", [new(0f, -30f), new(0f, 60f)], 27f, 0.83f, 1f), 24f);
            Pruefe.Wahr(tief <= 0.1f, $"{tief * 100:0} cm tief im Wagen");
        });
    }
}
