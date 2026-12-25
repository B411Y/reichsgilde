using System.Numerics;
using Reichsgilde;
using Huelle = Reichsgilde.Marktflaeche.Rechteck;

/// <summary>
/// Figuren weichen Wagen aus (<see cref="Karrenausweichen"/>, Plan vom 24.12.2026, Schritt 1): gleiche Richtung und Gegenverkehr auf Straßen von 3 bis 5 m Breite, alle Karrenarten,
/// Tempo 1 und 4, bei 15, 30 und 60 Bildern je Sekunde. Gegenprobe: die frühere Regel (1 m nach rechts ab 4,5 m).
/// </summary>
static class KarrenausweichenTests
{
    const float Radius = 0.26f; // der größte Mensch

    readonly record struct Fall(string Typ, bool Gegen, float Halb, float Spur, float Geht, float Faehrt, int Bilder, bool Frueher = false, float Kurve = 0f);
    readonly record struct Verlauf(int Beruehrt, float Abstand, float Schritt, int Wechsel, float Ende);

    // Der Weg der Figur: gerade entlang +x oder (Kurve) ein Kreisbogen; Rechts = (−Fz, Fx)
    static (Vector2 Ort, Vector2 Vor) Weg(float m, float halbmesser)
    {
        if (halbmesser == 0f) return (new(m, 0), new(1, 0));
        var w = m / halbmesser;
        return (new(MathF.Sin(w) * halbmesser, (1 - MathF.Cos(w)) * halbmesser), new(MathF.Cos(w), MathF.Sin(w)));
    }

    static Huelle Bild(float m, float quer, float dreht, float hinten, float vorn, float halb, float kurve)
    {
        var (o, v) = Weg(m, kurve);
        var r = new Vector2(-v.Y, v.X);
        var mitte = o + r * quer + v * dreht * (vorn + hinten) / 2;
        return new(mitte.X, mitte.Y, v.X * dreht, v.Y * dreht, (vorn - hinten) / 2, halb);
    }

    static Verlauf Lauf(Fall f, int wagenZahl = 1)
    {
        var dt = 1f / f.Bilder;
        var (q, winkel, seite, weg) = (f.Spur, 0f, 0, 60f);
        var (hinten, vorn, halb) = f.Typ switch { "Handkarren" => (-0.88f, 2.94f, 0.8f), "Großer Pferdekarren" => (-1.69f, 7.27f, 1.2f), _ => (-1.75f, 4.75f, 1.1f) };
        // Wagen fahren 0,9 m rechts der Wegmitte in ihrer Richtung; sie starten außer Sicht
        var dreht = f.Gegen ? -1f : 1f;
        var quer = 0.9f * dreht;
        var start = f.Faehrt == 0f ? weg + 15f : f.Gegen ? weg + 45f : f.Faehrt > f.Geht ? weg - 25f : weg + 20f;
        var wo = Enumerable.Range(0, wagenZahl).Select(i => start + i * 14f).ToArray();
        var streifen = wo.Select(_ => new Karrenausweichen.Streifen { Tempo = f.Faehrt }).ToList();
        var proben = new Karrenausweichen.Probe[Karrenausweichen.Sicht + 2];
        var (beruehrt, abstand, schritt, wechsel, richtung, zuletzt) = (0, 99f, 0f, 0, 0, q);
        for (var i = 0; i * dt < (f.Geht > 2.5f ? 40f : 150f); i++)
        {
            for (var w = 0; w < wo.Length; w++)
            {
                var s = streifen[w];
                s.Leeren();
                s.Teile.Add(Bild(wo[w], quer, dreht, hinten, 1f, halb, f.Kurve));
                s.Teile.Add(Bild(wo[w], quer, dreht, 1f, vorn, halb, f.Kurve));
                if (f.Faehrt > 0) for (var m = 0; m < 14; m++) s.Teile.Add(Bild(wo[w] + dreht * (vorn + f.Faehrt * dt + m + 0.5f), quer, dreht, -0.6f, 0.6f, halb, f.Kurve));
            }
            var rand = f.Halb - Passantenspur.Wandabstand;
            for (var k = -1; k <= Karrenausweichen.Sicht; k++)
            {
                var (o, v) = Weg(weg + k, f.Kurve);
                proben[k + 1] = new(o.X, o.Y, -v.Y, v.X);
            }
            var spur = f.Spur + 0.12f * MathF.Sin(weg * 1.7f); // die Spur schwankt sanft
            var vorher = q;
            Karrenausweichen.Ergebnis e;
            if (f.Frueher)
            {
                var naht = wo.Any(x => MathF.Abs(x - weg) < 4.5f);
                e = default;
                q = Math.Min(rand, spur + Passantenspur.SeitSchritt(q - spur, naht ? 1f : 0f, f.Geht, winkel, dt, naht ? Passantenspur.KarrenSeitMindestens : Passantenspur.SeitKriechen));
            }
            else
            {
                e = Karrenausweichen.Rechnen(proben, streifen, Radius, spur, q, -rand, rand, seite);
                seite = e.Seite;
                q = Math.Clamp(spur + Karrenausweichen.Schritt(q - spur, e.Ziel - spur, e, f.Geht, winkel, dt), -rand, rand);
                Pruefe.Wahr(!e.Not || MathF.Abs(q - vorher) <= (Karrenausweichen.NotAnteil * f.Geht + 0.25f * f.Geht) * dt + 1e-4f, "Notschritt zu weit");
                if (!e.Not) schritt = Math.Max(schritt, (MathF.Abs(q - vorher) - 0.21f * f.Geht * dt) / (f.Geht * dt)); // 0,21: so schnell schwankt die Spur
            }
            var seitwaerts = q - vorher;
            winkel = Passantenspur.Drehen(winkel, Passantenspur.Ausweichwinkel(f.Geht, seitwaerts / dt), dt * Math.Max(1f, f.Geht / 1.3f));
            // Hin und Her von über einem halben Meter: hinaus und zurück sind zwei
            if (richtung == 0 ? MathF.Abs(q - zuletzt) > 0.5f : (zuletzt - q) * richtung > 0.5f) (richtung, zuletzt, wechsel) = (q > zuletzt ? 1 : -1, q, wechsel + 1);
            else if (richtung != 0 && (q - zuletzt) * richtung > 0) zuletzt = q;
            var (ort, vor) = Weg(weg, f.Kurve);
            var hier = ort + new Vector2(-vor.Y, vor.X) * q;
            foreach (var s in streifen)
                for (var t = 0; t < 2; t++) abstand = Math.Min(abstand, s.Teile[t].Abstand(hier.X, hier.Y) - Radius);
            if (streifen.Any(s => Math.Min(s.Teile[0].Abstand(hier.X, hier.Y), s.Teile[1].Abstand(hier.X, hier.Y)) <= Radius)) beruehrt++;
            weg += f.Geht * dt;
            for (var w = 0; w < wo.Length; w++) wo[w] += dreht * f.Faehrt * dt;
        }
        return new(beruehrt, abstand, schritt, wechsel, q - f.Spur);
    }

    static IEnumerable<Fall> Faelle(bool gegen)
    {
        foreach (var typ in Karrenblende.Typen)
            foreach (var halb in new[] { 1.5f, 2f, 2.5f })
                foreach (var spur in new[] { 0.35f, 0.6f, 0.9f, 1.2f, 1.4f })
                    foreach (var (geht, faehrt) in new[] { (0.7f, 1f), (1.3f, 1f), (1.3f, 2f), (1f, 0f) })
                        foreach (var tempo in new[] { 1f, 4f })
                            foreach (var bilder in new[] { 15, 30, 60 })
                                if (spur <= halb - 0.6f) yield return new(typ, gegen, halb, spur, geht * tempo, faehrt * tempo, bilder);
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        foreach (var gegen in new[] { false, true })
            yield return ($"Karrenausweichen: {(gegen ? "Im Gegenverkehr" : "In gleicher Richtung")} berührt keine Figur einen Wagen, mit ruhigem Schritt und ohne Pendeln", () =>
            {
                var (faelle, frueher, enger) = (0, 0, 99f);
                foreach (var f in Faelle(gegen))
                {
                    var v = Lauf(f);
                    faelle++;
                    enger = Math.Min(enger, v.Abstand);
                    Pruefe.Wahr(v.Beruehrt == 0, $"{f}: {v.Beruehrt} Bilder Berührung");
                    Pruefe.Wahr(v.Schritt <= 0.28f, $"{f}: seitlich {v.Schritt:0.00} m je Meter Weg");
                    Pruefe.Wahr(v.Wechsel <= 2, $"{f}: {v.Wechsel} Richtungswechsel");
                    Pruefe.Wahr(MathF.Abs(v.Ende) < 0.3f, $"{f}: am Ende {v.Ende:0.00} m neben der Spur");
                    if (Lauf(f with { Frueher = true }).Beruehrt > 0) frueher++;
                }
                Console.WriteLine($"KARRENAUSWEICHEN {(gegen ? "entgegen" : "gleich")}: {faelle} Fälle, kleinster Abstand {enger:0.00} m, frühere Regel berührt in {frueher}");
                Pruefe.Wahr(frueher > faelle / (gegen ? 20 : 2), $"Gegenprobe: die frühere Regel berührt in {frueher} Fällen");
            });

        yield return ("Karrenausweichen: Auch in der Kurve und vor einer Schlange aus drei Wagen berührt sie keinen", () =>
        {
            foreach (var typ in Karrenblende.Typen)
                foreach (var gegen in new[] { false, true })
                    foreach (var tempo in new[] { 1f, 4f })
                    {
                        foreach (var kurve in new[] { 25f, -25f })
                            if (Lauf(new(typ, gegen, 2f, 0.6f, 1.3f * tempo, 2f * tempo, 30, Kurve: kurve)) is { Beruehrt: > 0 } v) Pruefe.Wahr(false, $"{typ}, gegen {gegen}, Tempo {tempo}, Kurve {kurve}: {v}");
                        var s = Lauf(new(typ, gegen, 2f, 0.6f, 1.3f * tempo, 0f, 30), wagenZahl: 3);
                        Pruefe.Wahr(s.Beruehrt == 0 && s.Wechsel <= 2, $"{typ}, gegen {gegen}, Schlange: {s.Beruehrt} Berührungen, {s.Wechsel} Wechsel");
                    }
        });

        yield return ("Karrenausweichen: Wer quer zum Wagen geht oder weit weg ist, bleibt auf seiner Spur; vor zwei Wagen gilt nur eine Lücke ab 0,3 m", () =>
        {
            var proben = Enumerable.Range(-1, Karrenausweichen.Sicht + 2).Select(k => new Karrenausweichen.Probe(k, 0, 0, 1)).ToArray();
            Karrenausweichen.Streifen Wagen(params Huelle[] teile) { var s = new Karrenausweichen.Streifen(); s.Teile.AddRange(teile); return s; }
            Karrenausweichen.Ergebnis Rechne(float spur, params Karrenausweichen.Streifen[] w) => Karrenausweichen.Rechnen(proben, w, Radius, spur, spur, -3f, 3f, 0);
            var quer = Wagen(new Huelle(5, 0, 0, 1, 2, 1));
            quer.Tempo = 1f;
            Pruefe.Wahr(!Rechne(0.5f, quer).Aktiv, "quer");
            Pruefe.Wahr(!Rechne(0.5f, Wagen(new Huelle(25, 0, 1, 0, 2, 1))).Aktiv, "weit weg");
            var allein = Rechne(0.5f, Wagen(new Huelle(5, 1, 1, 0, 2, 1)));
            Pruefe.Ungefaehr(-0.66f, allein.Ziel, 0.01);
            // Neuer Weg neben dem Wagen (Kehre): Ohne gemerkte Seite bleibt sie auf der, auf der sie steht; mit der alten Seite ginge sie durch ihn hindurch
            var neben = Wagen(new Huelle(0, 1, 1, 0, 2, 1));
            Pruefe.Ungefaehr(2.66f, Karrenausweichen.Rechnen(proben, new[] { neben }, Radius, 0.5f, 2.5f, -3f, 3f, 0).Ziel, 0.01);
            Pruefe.Ungefaehr(-0.66f, Karrenausweichen.Rechnen(proben, new[] { neben }, Radius, 0.5f, 2.5f, -3f, 3f, -1).Ziel, 0.01);
            // Ein Wagen quer auf ihrer Spur, aber weit weg: zurück auf die Spur
            Pruefe.Ungefaehr(0.5f, Karrenausweichen.Rechnen(proben, new[] { Wagen(new Huelle(25, 1, 0, 1, 1.5f, 1.1f)) }, Radius, 0.5f, -1.5f, -3f, 3f, -1).Ziel, 0.01);
            // Ein zweiter Wagen links: Die Lücke dazwischen ist enger als 0,3 m, also rechts vorbei
            var zwei = Rechne(0.5f, Wagen(new Huelle(5, 1, 1, 0, 2, 1)), Wagen(new Huelle(6, -2.4f, 1, 0, 2, 1)));
            Pruefe.Ungefaehr(2.66f, zwei.Ziel, 0.01);
        });

        yield return ("Karrenausweichen: Vor einer Engstelle wartet sie, bis der Wagen vorbei ist, und geht dann weiter", () =>
        {
            // Die Straße ist 2,5 m halb breit, zwischen 20 und 26 m nur 1,3 m: Dort passt niemand neben den Wagen
            foreach (var typ in Karrenblende.Typen)
                foreach (var tempo in new[] { 1f, 4f })
                    foreach (var bilder in new[] { 15, 30, 60 })
                    {
                        var v = Gang(typ, tempo, bilder, m => m is > 20f and < 26f ? 1.3f : 2.5f, wagen: 47f);
                        Pruefe.Wahr(v.Beruehrt == 0, $"{typ}, Tempo {tempo}, {bilder} Bilder: {v.Beruehrt} Bilder Berührung");
                        Pruefe.Wahr(v.Stand > 0.5f && v.StandBei < 20f, $"{typ}, Tempo {tempo}: steht {v.Stand:0.0} s bei {v.StandBei:0.0} m");
                        Pruefe.Wahr(v.Ende > 40f && v.StandDanach < 0.5f, $"{typ}, Tempo {tempo}: kommt bis {v.Ende:0.0} m, steht danach noch {v.StandDanach:0.0} s");
                    }
        });

        yield return ("Karrenausweichen: Beim Queren hat der Wagen Vortritt; sie hält nie auf seinem Weg an", () =>
        {
            var gewartet = 0;
            foreach (var typ in Karrenblende.Typen)
                foreach (var tempo in new[] { 1f, 4f })
                    foreach (var bilder in new[] { 15, 30, 60 })
                        for (var wagen = 10f; wagen < 60f; wagen += 2.5f)
                        {
                            var v = Queren(typ, tempo, bilder, wagen);
                            if (v.Stand > 0.3f) gewartet++;
                            Pruefe.Wahr(v.Beruehrt == 0, $"{typ}, Tempo {tempo}, {bilder} Bilder, Wagen {wagen}: {v.Beruehrt} Bilder Berührung");
                            Pruefe.Wahr(v.Stand < 0.05f || v.StandBei < 25f - 1.4f, $"{typ}, Tempo {tempo}, Wagen {wagen}: steht bei {v.StandBei:0.0} m");
                            Pruefe.Wahr(v.Ende > 40f && v.StandDanach < 0.5f, $"{typ}, Tempo {tempo}, Wagen {wagen}: bis {v.Ende:0.0} m, danach {v.StandDanach:0.0} s");
                        }
            Pruefe.Wahr(gewartet > 20, $"nur {gewartet} mal gewartet");
        });

        yield return ("Karrenausweichen: Eine Parkbahn endet am Platz, und wer in einem Wagen erscheint, wird erkannt", () =>
        {
            var wagen = new Karrenausweichen.Streifen();
            wagen.Teile.AddRange([new Huelle(0, 0, 1, 0, 2, 1), new Huelle(3, 0, 1, 0, 1, 0.5f), new Huelle(6, 0, 1, 0, 0.6f, 1)]);
            Pruefe.Wahr(Karrenausweichen.ImWagen([wagen], 0, 1.2f, Radius) && !Karrenausweichen.ImWagen([wagen], 0, 1.3f, Radius), "neben dem Kasten");
            Pruefe.Wahr(!Karrenausweichen.ImWagen([wagen], 6, 0, Radius), "die Bahn voraus ist noch kein Wagen");
            var zufahrt = Marktparkplaetze.AlterMarktNord;
            var fahrt = Parkfahrt.Einfahren(zufahrt, zufahrt.Plaetze[0]);
            var ende = fahrt.Voraus(1000);
            var bahn = Marktparkplaetze.Einfahrt(zufahrt, zufahrt.Plaetze[0]);
            Pruefe.Wahr(ende == bahn.Bei(bahn.Laenge) && fahrt.Voraus(bahn.Laenge + 1) == ende && fahrt.Voraus(bahn.Laenge - 1) != ende, "die Bahn endet am Platz");
        });

        yield return ("Karrenausweichen: Hält eine andere Figur sie an, tritt sie trotzdem aus der Bahn des Wagens", () =>
        {
            // Sie steht (Bremse 0) in der Bahn eines Wagens, der auf sie zukommt; rechts ist frei
            (int Beruehrt, float Quer) Steht(bool wieBisher)
            {
                const float Dt = 1f / 15, Geht = 1.3f, Wand = 1.8f;
                var (q, winkel, seite, beruehrt) = (0f, 0f, 0, 0);
                for (var wagen = 14f; wagen > -4f; wagen -= 1.5f * Dt)
                {
                    var streifen = new Karrenausweichen.Streifen { Tempo = 1.5f };
                    streifen.Teile.AddRange([new Huelle(wagen + 1, -0.6f, -1, 0, 2, 1.1f), new Huelle(wagen - 2, -0.6f, -1, 0, 1.5f, 0.6f)]);
                    for (var m = 0; m < 14; m++) streifen.Teile.Add(new Huelle(wagen - 4 - m, -0.6f, -1, 0, 0.6f, 1.1f));
                    var proben = Enumerable.Range(-1, Karrenausweichen.Sicht + 2).Select(k => new Karrenausweichen.Probe(k, 0, 0, 1)).ToArray();
                    var e = Karrenausweichen.Rechnen(proben, [streifen], Radius, 0f, q, -Wand, Wand, seite);
                    seite = e.Seite;
                    var tempo = wieBisher ? float.IsInfinity(e.Halt) ? 0f : 0.4f * Geht : Karrenausweichen.Seittempo(e, 0f, Geht);
                    q = Math.Clamp(Karrenausweichen.Schritt(q, e.Ziel, e, tempo, winkel, Dt), -Wand, Wand);
                    if (streifen.Teile.Take(2).Min(t => t.Abstand(0, q)) <= Radius) beruehrt++;
                }
                return (beruehrt, q);
            }
            Pruefe.Gleich(0, Steht(false).Beruehrt, "Berührungen");
            Pruefe.Wahr(Steht(true).Beruehrt > 10, $"Gegenprobe: bisher {Steht(true).Beruehrt} Bilder im Wagen");
            Pruefe.Gleich(1.3f, Karrenausweichen.Seittempo(new(0, 0, false, false, 0, 0), 1.3f, 1.3f), "ohne Wagen ihr eigenes Tempo");
        });

        yield return ("Karrenausweichen: Fährt ein Wagen quer über ihre Spur davon, tritt sie von der Seite nicht in ihn zurück", () =>
        {
            var ohne = 0;
            foreach (var typ in Karrenblende.Typen)
                foreach (var faehrt in new[] { 0.1f, 0.5f, 2f })
                    foreach (var geht in new[] { 0.7f, 1.3f })
                        for (var vor = 0f; vor <= 4f; vor += 0.5f)
                        {
                            // Sie geht 2 m links ihrer Spur, die hintere Kante seines Kastens liegt etwa 1 m rechts von ihr und so viele Meter voraus
                            int Beruehrt(bool vorschau)
                            {
                                Vorlauffahrt Ab(float meter) => new(typ, [new(25, -20), new(25, 60)], meter, faehrt, 1f);
                                var kasten = Marktparkraum.Huellen(Ab(20f).Lauf, typ).Kasten;
                                return Begegnung(Ab(20f - 0.5f - (kasten.Z - kasten.HalbU)), new(Gerade, new(), 7, 25f - vor, geht, 1f, vorschau, Radius, neben: -2f), 1f / 30, 8f).Beruehrt;
                            }
                            Pruefe.Gleich(0, Beruehrt(true), $"{typ} mit {faehrt} m/s, Figur {geht} m/s, {vor:0.0} m davor: Bilder Berührung");
                            if (Beruehrt(false) > 0) ohne++;
                        }
            Pruefe.Wahr(ohne > 5, $"Gegenprobe: ohne Vorschau berührt in {ohne} Fällen");
        });

        yield return ("Karrenausweichen: An der Ecke am Kunibertswall tritt niemand vor den Pferdekarren, der auf ihre Seite einbiegt", () =>
        {
            // Zwei gemessene Figuren (Tempo 4: 2,85 und 5,7 m/s), je fünf Startstellen
            var (faelle, gegenprobe, wartet) = (0, 0, 0f);
            foreach (var (start, wagen, geht) in new[] { (-130.2f, 27.42f, 0.7125f), (-127.3f, 34.53f, 1.425f) })
                foreach (var tempo in new[] { 1f, 4f, 16f })
                    foreach (var bilder in new[] { 15, 30, 60 })
                        for (var versetzt = -1f; versetzt <= 1f; versetzt += 0.5f)
                        {
                            var v = Ecke(start + versetzt, wagen, geht, tempo, bilder, vorschau: true);
                            faelle++;
                            wartet = Math.Max(wartet, v.Steht * tempo);
                            var fall = $"Figur {geht} ab {start + versetzt:0.0}, Tempo {tempo}, {bilder} Bilder";
                            Pruefe.Wahr(v.Mitte == 0, $"{fall}: {v.Mitte} Bilder Mitte im Wagen");
                            if (tempo < 16f || bilder > 15) Pruefe.Wahr(v.Beruehrt == 0, $"{fall}: {v.Beruehrt} Bilder Berührung");
                            // Gegenprobe: Sie sieht nur seinen geraden Streifen, nicht seine Fahrt (bis 25.12.2026)
                            if (tempo == 4f && Ecke(start + versetzt, wagen, geht, tempo, bilder, vorschau: false).Beruehrt > 0) gegenprobe++;
                        }
            Console.WriteLine($"KARRENAUSWEICHEN Ecke: {faelle} Fälle, längstes Warten {wartet:0.0} s bei Tempo 1, ohne Vorschau berührt in {gegenprobe} von 30");
            Pruefe.Wahr(gegenprobe > 10, $"Gegenprobe: ohne Vorschau berührt in {gegenprobe} Fällen");
        });
    }

    static readonly Passantenspur.Polylinie Gerade = new([(0f, 0f), (200f, 0f)], [2.5f]);

    // Eine Figur und ein Wagen Bild für Bild wie im Spiel (sie geht vor ihm): Bilder mit Berührung und mit ihrer Mitte in ihm
    static (int Beruehrt, int Mitte) Begegnung(Vorlauffahrt fahrt, Strassengaenger figur, float dt, float sekunden, Action? jedesBild = null)
    {
        var (streifen, beruehrt, mitte) = (new Karrenausweichen.Streifen(), 0, 0);
        for (var i = 0; i * dt < sekunden; i++)
        {
            fahrt.Zeigen(streifen, dt);
            figur.Weiter([streifen], dt);
            fahrt.Weiter(dt);
            var tief = figur.Tiefe(fahrt.Lauf, fahrt.Typ);
            if (tief >= 0f) beruehrt++;
            if (tief >= figur.Radius) mitte++;
            jedesBild?.Invoke();
        }
        return (beruehrt, mitte);
    }

    // Der Pferdekarren kommt vom Kunibertswall um die Ecke; sie geht die Rheingasse (x = 37) nach −z auf ihn zu und an der Ecke bei z = −138 nach rechts. „wagen“: x des Zugtiers, wenn sie losgeht
    static (int Beruehrt, int Mitte, float Steht) Ecke(float start, float wagen, float geht, float tempo, int bilder, bool vorschau)
    {
        var (dt, steht) = (1f / bilder, 0f);
        var fahrt = new Vorlauffahrt("Pferdekarren", hin: true, platz: -1, tempo);
        while (fahrt.Lauf.ZugX < wagen) { fahrt.Vorausrechnen(dt); fahrt.Weiter(dt); }
        var figur = new Strassengaenger(new([(37f, start + 30f), (37f, -138f), (57f, -143f)], [2.5f, 2.5f]), new(), 7, 30f, geht, tempo, vorschau, 0.22f);
        var (beruehrt, mitte) = Begegnung(fahrt, figur, dt, 20f / 0.667f / tempo, () => steht += figur.Steht ? dt : 0f);
        return (beruehrt, mitte, steht);
    }

    // Eine Figur geht 60 m entlang +x; ein Wagen quert ihren Weg bei 25 m (von „wagen“ Metern her)
    static (int Beruehrt, float Stand, float StandBei, float StandDanach, float Ende) Queren(string typ, float tempo, int bilder, float wagen)
    {
        var (dt, stand, standBei, danach) = (1f / bilder, 0f, 0f, 0f);
        var fahrt = new Vorlauffahrt(typ, [new(25, 80), new(25, -150)], 80f - wagen, 1.5f, tempo);
        var figur = new Strassengaenger(Gerade, new(), 7, 5f, 1.3f, tempo, vorschau: true, Radius);
        var beruehrt = Begegnung(fahrt, figur, dt, 70f / tempo, () =>
        {
            if (!figur.Steht) return;
            stand += dt * tempo;
            standBei = Math.Max(standBei, figur.Strecke);
            if (Marktparkraum.Huellen(fahrt.Lauf, typ).Kasten is var k && k.Z + k.HalbU < -4f) danach += dt * tempo; // er ist vorbei
        }).Beruehrt;
        return (beruehrt, stand, standBei, danach, figur.Strecke);
    }

    // Eine Figur geht 60 m entlang +x, ein Wagen kommt ihr entgegen (ab „wagen“ Metern). Mit Bremse und Anfahren wie im Spiel
    static (int Beruehrt, float Stand, float StandBei, float StandDanach, float Ende) Gang(string typ, float tempo, int bilder, Func<float, float> halb, float wagen)
    {
        var (dt, geht, faehrt) = (1f / bilder, 1.3f * tempo, 1.5f * tempo);
        var (hinten, vorn, breit) = typ switch { "Handkarren" => (-0.88f, 2.94f, 0.8f), "Großer Pferdekarren" => (-1.69f, 7.27f, 1.2f), _ => (-1.75f, 4.75f, 1.1f) };
        Huelle Teil(float wo, float a, float b, float rand)
        {
            var m = (a + b) / 2;
            return new(wo - m, 0, -1, 0, (b - a) / 2, rand); // fährt nach −x
        }
        var (weg, q, winkel, seite, bremse, beruehrt, stand, standBei, danach) = (5f, 0.5f, 0f, 0, 1f, 0, 0f, 0f, 0f);
        var streifen = new Karrenausweichen.Streifen { Tempo = faehrt };
        var proben = new Karrenausweichen.Probe[Karrenausweichen.Sicht + 2];
        var raum = new (float Links, float Rechts)[proben.Length];
        for (var i = 0; i * dt * tempo < 70f; i++)
        {
            streifen.Leeren();
            streifen.Teile.Add(Teil(wagen, hinten, 1f, breit));
            streifen.Teile.Add(Teil(wagen, 1f, vorn, breit));
            for (var m = 0; m < 14; m++) streifen.Teile.Add(Teil(wagen, vorn + faehrt * dt + m - 0.1f, vorn + faehrt * dt + m + 1.1f, breit));
            var rand = halb(weg) - Passantenspur.Wandabstand;
            for (var k = -1; k <= Karrenausweichen.Sicht; k++)
            {
                if (k > 0) rand = Math.Min(rand, halb(weg + k) - Passantenspur.Wandabstand);
                (proben[k + 1], raum[k + 1]) = (new(weg + k, 0, 0, 1), (-rand, rand));
            }
            var e = Karrenausweichen.Rechnen(proben, [streifen], Radius, 0.5f, q, -rand, rand, seite, raum);
            seite = e.Seite;
            var hier = halb(weg) - Passantenspur.Wandabstand;
            var schritt = float.IsInfinity(e.Halt) ? bremse * geht : Math.Max(bremse * geht, 0.4f * geht);
            var neu = Math.Clamp(0.5f + Karrenausweichen.Schritt(q - 0.5f, e.Ziel - 0.5f, e, schritt, winkel, dt), -hier, hier);
            winkel = Passantenspur.Drehen(winkel, Passantenspur.Ausweichwinkel(schritt, (neu - q) / dt), dt * Math.Max(1f, geht / 1.3f));
            q = neu;
            bremse = e.Bremse(geht) is var b && b <= bremse ? b : Math.Min(b, bremse + 3f * dt);
            if (streifen.Teile.Take(2).Min(t => t.Abstand(weg, q)) <= Radius) beruehrt++;
            var vorbei = wagen - hinten < weg - 2f;
            if (bremse < 0.05f)
            {
                stand += dt * tempo;
                standBei = Math.Max(standBei, weg);
                if (vorbei) danach += dt * tempo;
            }
            weg += bremse * geht * dt;
            wagen -= faehrt * dt;
        }
        return (beruehrt, stand, standBei, danach, weg);
    }
}
