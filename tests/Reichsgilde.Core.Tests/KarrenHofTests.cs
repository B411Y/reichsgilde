using System.Numerics;
using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;

/// <summary>
/// KW-16c (Nutzer, 22.12.2026: „die sollen bis zum Haus fahren und dort dann verschwinden“): Auf allen Karten beginnt die Hinfahrt mit dem Heck am Hofanker, und die
/// Heimfahrt endet mit dem Kopf des Zugtiers dort. Gezählt wird je Hof (Bauorte der Werkstätten und alle Betriebe), Karrenart und Richtung.
/// </summary>
static class KarrenHofTests
{
    static readonly string[] Typen = ["Handkarren", "Pferdekarren", "Großer Pferdekarren"];

    public static IEnumerable<(string, Action)> Alle()
    {
        foreach (var karte in new[] { "greybox", "koeln", "messstadt", "probestadt" })
            yield return ($"Karrenhof: Die Wagen fahren in {karte} bis an den Hofanker und beginnen dort (KW-16c)", () => Pruefen(karte));

        yield return ("Karrenhof: Häuser neben dem alten Weg hindern den Bogen nicht, ein Haus auf dem Bogen führt zu einem anderen, freien Weg", () =>
        {
            // Hof 6 m neben einer geraden Straße: Anker, Vorplatz, Straße – zwei rechte Winkel wie im Spiel
            Vector2[] weg = [new(0, 0), new(0, 4), new(3, 4), new(3, 9), new(60, 9)];
            var frei = Wegbogen.Hofbogen(weg, _ => true);
            Pruefe.Wahr(!ReferenceEquals(frei, weg), "ohne Hindernis ein Bogen");
            // Eine Mauer, die der Wagen schon auf dem bisherigen Weg streift, und Häuser weitab zählen nicht
            var gestreift = new Marktflaeche.Rechteck(15, 9, 1, 0, 0.5f, 0.5f);
            var weitab = new Marktflaeche.Rechteck(200, 200, 1, 0, 5, 5);
            Pruefe.Gleich(0, Wegbogen.HofSperren(weg, 0, [gestreift, weitab]).Count, "gestreift oder weitab");
            // Eine Fläche, die nur der neue Weg berührt: Sie bleibt in der Liste, und der gewählte Weg berührt sie nicht
            var alt = Wegbogen.Hoffahrt(weg, 0, 2 * Wegbogen.HofPruefung);
            var neu = Wegbogen.Hoffahrt(frei, 0);
            Marktflaeche.Rechteck? nurNeu = null;
            for (var x = -12f; x <= 24f && nurNeu is null; x += 0.5f)
                for (var z = -12f; z <= 24f && nurNeu is null; z += 0.5f)
                    if (new Marktflaeche.Rechteck(x, z, 1, 0, 0.3f, 0.3f) is var r && Wegbogen.Streift(neu, r) && !Wegbogen.Streift(alt, r)) nurNeu = r;
            Pruefe.Wahr(nurNeu is not null, "eine Stelle, die nur der Bogen berührt");
            var sperren = Wegbogen.HofSperren(weg, 0, [gestreift, weitab, nurNeu!.Value]);
            Pruefe.Gleich(1, sperren.Count, "nur die neue Stelle zählt");
            var gewaehlt = Wegbogen.Hofbogen(weg, w => Wegbogen.HofFrei(w, 0, sperren));
            Pruefe.Wahr(ReferenceEquals(gewaehlt, weg) || Wegbogen.HofFrei(gewaehlt, 0, sperren), "der gewählte Weg ist frei");
            Pruefe.Wahr(!gewaehlt.SequenceEqual(frei), "nicht der versperrte Bogen");
        });

        yield return ("Karrenhof: Ist kein Bogen frei, bleibt der alte Weg unverändert stehen", () =>
        {
            Vector2[] weg = [new(0, 0), new(0, 4), new(3, 4), new(3, 9), new(60, 9)];
            var versuche = 0;
            var gewaehlt = Wegbogen.Hofbogen(weg, _ => { versuche++; return false; });
            var (alle, imSchritt) = (versuche, 0);
            foreach (var s in Wegbogen.HofbogenSchritte(weg, _ => { imSchritt++; return false; }))
            {
                Pruefe.Wahr(imSchritt <= 1, "höchstens eine Probefahrt je Schritt");
                (alle, imSchritt) = (alle - imSchritt, 0);
                if (s is not null) Pruefe.Wahr(alle == 0 && ReferenceEquals(s, weg), "alle Proben, derselbe Weg");
            }
            Pruefe.Wahr(versuche > 0, "Bögen wurden geprüft");
            Pruefe.Wahr(ReferenceEquals(gewaehlt, weg), "der alte Weg");
        });

        yield return ("Karrenhof: Der Vorfilter trifft bei 3000 Flächen dieselbe Wahl wie die Einzelprüfung", () =>
        {
            Vector2[] weg = [new(0, 0), new(0, 4), new(3, 4), new(3, 9), new(60, 9)];
            var zufall = new Random(7);
            var viele = Enumerable.Range(0, 3000).Select(_ =>
            {
                var w = zufall.NextSingle() * MathF.Tau;
                return new Marktflaeche.Rechteck(zufall.NextSingle() * 90 - 20, zufall.NextSingle() * 90 - 30, MathF.Cos(w), MathF.Sin(w), 0.3f + zufall.NextSingle() * 4, 0.3f + zufall.NextSingle() * 4);
            }).ToList();
            var uhr = System.Diagnostics.Stopwatch.StartNew();
            var schnell = Wegbogen.HofSperren(weg, 0.9f, viele);
            Console.WriteLine($"HOFSPERREN 3000 Flächen: {uhr.Elapsed.TotalMilliseconds:F1} ms, {schnell.Count} bleiben");
            const float Umkreis = Wegbogen.HofPruefung + 12f;
            foreach (var r in viele)
            {
                var nah = Math.Max(Math.Abs(r.X), Math.Abs(r.Z)) <= Umkreis + r.HalbU + r.HalbV;
                Pruefe.Gleich(nah && Wegbogen.HofFrei(weg, 0.9f, [r], 2 * Wegbogen.HofPruefung), schnell.Contains(r), $"Fläche bei {r.X:F1}/{r.Z:F1}");
            }
        });
    }

    /// <summary>Liegt der Halt näher als so viele Meter am Anker, passt keine ganze Fahrt dazwischen (zwei Gespannlängen).</summary>
    const float KeinPlatz = 12f;

    static float Abstand(Vector2[] weg, Vector2 p)
    {
        var best = float.MaxValue;
        for (var i = 1; i < weg.Length; i++)
        {
            var d = weg[i] - weg[i - 1];
            var t = d.LengthSquared() < 1e-8f ? 0f : Math.Clamp(Vector2.Dot(p - weg[i - 1], d) / d.LengthSquared(), 0f, 1f);
            best = Math.Min(best, Vector2.Distance(p, weg[i - 1] + d * t));
        }
        return best;
    }

    static float Deichsel(string typ) => typ switch { "Handkarren" => 2.635f, "Großer Pferdekarren" => 4.265f, _ => 3.94f };

    static void Pruefen(string kennung)
    {
        var karte = Stadtkarte.AusDatei(Datenpfad.Karte(kennung));
        var (sim, _) = Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos },
            Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft()), new NeuePartie(Rivalen: 1), karte: karte);
        var w = sim.Wirtschaft!;
        var haus = w.KontoEroeffnen("Haus Probe", startvermoegen: 1000000);
        haus.Stand = 1;
        haus.WohnhausStufe = 1;
        haus.BerufLernen("Schmied");
        w.Wohnen.HauswertAktualisieren(haus);
        var hoefe = new Dictionary<(Vector2 Hof, Vector2 Naechster), (string Name, Vector2[] Weg)>();
        void Erfassen(string name, IReadOnlyList<Kartenort> weg)
        {
            if (weg.Count < 2) return;
            var p = weg.Select(o => new Vector2((float)o.X, (float)o.Z)).ToArray();
            hoefe.TryAdd((p[0], p[^1]), (name, p));
        }
        foreach (var ort in w.Bauen.Bauorte(haus, new WerkstattBauen(Betriebsart.Giesserei, 0, 0, 0)).Cast<WerkstattBauen>())
            foreach (var f in w.FahrwegeAmBauort(ort)) Erfassen("Bauort", f.Punkte);
        foreach (var l in w.FreieLiegenschaften.ToList()) w.BetriebEroeffnen(l.Name, l.Art, haus, "");
        foreach (var b in w.Betriebe)
        {
            if (w.Karrenverlauf(b) is { Count: >= 2 } p) Erfassen(b.Name, p);
            if (w.KarrenverlaufZumHafen(b) is { Count: >= 2 } h) Erfassen(b.Name + " (Hafen)", h);
        }
        var fehler = new List<string>();
        foreach (var typ in Typen)
            foreach (var hin in new[] { true, false })
            {
                int kurz = 0, spaet = 0, verborgen = 0;
                float weitest = 0, abweichung = 0;
                var wo = "";
                foreach (var (name, roh) in hoefe.Values)
                {
                    var vorher = Wegbogen.Ausholen(roh, 9f, (_, _) => true);
                    var weg = Wegbogen.Hofbogen(vorher, _ => true);
                    foreach (var q in weg.Take(80)) abweichung = Math.Max(abweichung, Abstand(vorher, q));
                    var platz = Vector2.Distance(roh[0], roh[^1]); // Luftlinie vom Anker zum Halt
                    var laenge = weg.Zip(weg.Skip(1), Vector2.Distance).Sum();
                    var halt = Karrenblende.Halt(typ, laenge);
                    var hof = hin ? Karrenblende.HofHin(typ) : Karrenblende.HofHeim(typ);
                    if (halt - hof < 2f) { kurz++; if (platz >= KeinPlatz) fehler.Add($"{typ} {name} {roh[0]}: Weg zu kurz, {platz:F1} m"); continue; }
                    var (von, bis) = Karrenblende.Bereich(weg, laenge, typ, hin, halt, Deichsel(typ));
                    if (bis <= von) { verborgen++; wo = $"{name} {roh[0]}"; }
                    else if (von > hof + 0.01f) { spaet++; if (von - hof > weitest) { weitest = von - hof; if (verborgen == 0) wo = $"{name} {string.Join(" ", roh.Take(5).Select(q => $"{q.X:F1}/{q.Y:F1}"))}"; } }
                    // Kein Platz ist nur, wo der Anker selbst kaum eine Gespannlänge vor dem Halt liegt
                    if ((bis <= von || von > hof + 0.01f) && platz >= KeinPlatz) fehler.Add($"{typ} {(hin ? "hin" : "heim")} {name} {roh[0]}: {von - hof:F1} m vom Hof, Halt {platz:F1} m entfernt");
                }
                Console.WriteLine($"HOF {kennung} {typ} {(hin ? "hin" : "heim")}: {hoefe.Count} Höfe, nicht am Hof {spaet} (bis {weitest:F1} m davor), ganz verborgen {verborgen}, Weg zu kurz {kurz}, Bogen bis {abweichung:F1} m neben dem alten Weg; {wo}");
            }
        Pruefe.Wahr(fehler.Count == 0, $"{fehler.Count}: {string.Join("; ", fehler.Take(5))}");
    }
}
