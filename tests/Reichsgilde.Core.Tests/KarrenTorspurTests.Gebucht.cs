using System.Numerics;
using Reichsgilde;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Gebuchte Heumarkt-Fahrten im Stadttor (<see cref="Buchungsfahrt"/>, 29.12.2026): Ihre Minuten stehen im Kern fest, sie können nicht warten. Sie fahren auf der Mitte der Durchfahrt wie alle anderen und melden
/// sich am Tor an, damit die übrigen warten. Gefahren wird in Köln durch jedes Tor, von einem Hof draußen zum Heumarkt und zurück.
/// </summary>
static partial class KarrenTorspurTests
{
    sealed record Gebuchte(Torburg Tor, string Typ, Marktbuchung Buchung, Buchungsfahrt Alt, Buchungsfahrt Neu);

    static readonly Lazy<Buchungstore> _buchungstore = new(() => new(() => Stadt("koeln").ConvertAll(t => t.Tor.Tor), (weg, laenge, spur) => [Spuren("koeln", new("Buchung", spur, weg, laenge, 0f), _gebuchtMerker)]));
    static readonly Torspur.Merker _gebuchtMerker = new();
    static readonly Lazy<List<Gebuchte>> _gebuchte = new(() => GebuchteRechnen().ToList());

    static IEnumerable<Gebuchte> GebuchteRechnen()
    {
        var karte = Stadtkarte.AusDatei(Datenpfad.Karte("koeln"));
        var spurBei = Buchungsfahrt.SpurAuf(karte.Wege, 0.9f);
        foreach (var (t, wege) in Stadt("koeln"))
        {
            // Der Hof: wo draußen ein Weg durch dieses Tor beginnt; der fernste, von dem aus der Kern es auch nimmt
            var hoefe = wege.SelectMany(w => new[] { w.Weg[0], w.Weg[^1] }).Where(p => Vector2.Dot(p - t.Mitte, t.Tor.Feld) > 0).Distinct().OrderByDescending(p => Vector2.Distance(p, t.Mitte)).ToList();
            var draussen = hoefe.Cast<Vector2?>().FirstOrDefault(p =>
            {
                var (sim, w, k) = MarktbuchungTests.Stadt(8, karte: Stadtkarte.AusDatei(Datenpfad.Karte("koeln")));
                var karren = MarktbuchungTests.Haus(w, k, MarktbuchungTests.Ort(p!.Value.X, p.Value.Y), "Handkarren").Karren[0];
                if (w.Marktbuchungen.Suchen(karren, Fahrziel.Betrieb(karren.Heimat), Fahrziel.Markt(w.Marktring!.Platz.Kennung), sim.Zeit.VergangeneMinuten + 10, 20).Buchung is not { } b) return false;
                w.Marktbuchungen.Eintragen(karren, b);
                return Durch(w.Karrenbahn(karren)!.Select(q => new Vector2((float)q.X, (float)q.Z)).ToArray(), t);
            }) ?? throw new Exception($"{t.Name}: kein Hof draußen, von dem man hier hindurch zum Heumarkt fährt");
            foreach (var typ in Karrenblende.Typen)
            {
                var (sim, w, k) = MarktbuchungTests.Stadt(8, karte: Stadtkarte.AusDatei(Datenpfad.Karte("koeln")));
                var karren = MarktbuchungTests.Haus(w, k, MarktbuchungTests.Ort(draussen.X, draussen.Y), typ).Karren[0];
                var suche = w.Marktbuchungen.Suchen(karren, Fahrziel.Betrieb(karren.Heimat), Fahrziel.Markt(w.Marktring!.Platz.Kennung), sim.Zeit.VergangeneMinuten + 10, 20);
                Pruefe.Wahr(suche.Buchung is not null, $"{t.Name} {typ}: keine Buchung ({suche.Ausgang})");
                w.Marktbuchungen.Eintragen(karren, suche.Buchung!);
                var bahn = w.Karrenbahn(karren)!;
                Buchungsfahrt Fahrt(bool tore) => new(bahn, typ, Wegbogen.Gespann(typ), 0.9f, Fahrtende.Hof, Fahrtende.Hof, null, BuchungsfahrtTests.Hofbogen(new(bahn[0].X, bahn[0].Z), true), spurBei,
                    tore ? linie => _buchungstore.Value.Fuer(linie, typ, 0.9f, true) is var (spur, versatz, _) ? (spur, versatz) : default : null);
                var neu = Fahrt(true);
                neu.Merken(_gebuchtMerker, Wegbogen.Gespann(typ)); // wie im Spiel
                yield return new(t, typ, suche.Buchung!, Fahrt(false), neu);
            }
        }
    }

    // Abstand zur Torburg und Ruhe der Fahrt um dieses Tor, hin und zurück; schritt in Spielminuten
    static (float Eng, float Sprung, float Dreh, double Drift, float Laengs, string Wo) Torfahrt(Gebuchte g, Buchungsfahrt f, double schritt = 0.02)
    {
        var (eng, sprung, dreh, laengs, park) = (9f, 0f, 0f, 0f, new Parkmessung());
        var (l, v) = (Wegbogen.Gespann(g.Typ), Wegbogen.Gespann(g.Typ));
        var (alt, wo) = ((Vector2?)null, "");
        for (var minute = f.MinuteBei(f.Bereich.Von); minute < f.MinuteBei(f.Bereich.Bis); minute += schritt)
        {
            var meter = f.MeterBei(minute);
            var (zug, kurs) = f.Bahn(meter);
            if (Vector2.Distance(zug, g.Tor.Mitte) > 45) { alt = null; continue; }
            f.Stellen(l, meter);
            if (alt is { } a)
            {
                sprung = Math.Max(sprung, Vector2.Distance(a, zug));
                dreh = Math.Max(dreh, Math.Max(Grad(v.KursX * l.KursX + v.KursZ * l.KursZ), Grad(v.WagenX * l.WagenX + v.WagenZ * l.WagenZ)));
                if (Vector2.Distance(a, zug) > 0.005f) Marktparkraum.Messen(park, Marktparkraum.Von(v), l);
            }
            var (z0, k0) = g.Alt.Bahn(g.Alt.MeterBei(minute));
            laengs = Math.Max(laengs, Math.Abs(Vector2.Dot(zug - z0, k0)));
            v.Uebernehmen(l);
            alt = zug;
            var bisher = eng;
            eng = Math.Min(eng, Torspur.Abstand(Marktparkraum.Huellen(l, g.Typ), g.Tor.Tor.Laibung, eng));
            if (eng < bisher) wo = $"Zugpunkt {Vector2.Dot(zug - g.Tor.Mitte, g.Tor.Entlang):0.0}/{Vector2.Dot(zug - g.Tor.Mitte, g.Tor.Tor.Feld):0.0} am Tor, {(minute < f.AnkunftAmHalt() ? "hin" : "heim")}, Hof {f.Bahn(0).Zug}";
        }
        return (eng, sprung, dreh, park.QuerdriftMm, laengs, wo);
    }

    static void GebuchtMitte()
    {
        var fehler = new List<string>();
        foreach (var g in _gebuchte.Value)
        {
            var (alt, neu) = (Torfahrt(g, g.Alt), Torfahrt(g, g.Neu));
            Console.WriteLine($"TORGEBUCHT {g.Tor.Name} | {g.Typ} | vorher {alt.Eng:0.00} m | jetzt {neu.Eng:0.00} m | Schritt {neu.Sprung:0.000} (vorher {alt.Sprung:0.000}), Drehung {neu.Dreh:0.00} ({alt.Dreh:0.00}), Drift {neu.Drift:0.0} mm ({alt.Drift:0.0}), längs {neu.Laengs:0.00} m neben der alten Stelle");
            var wer = $"{g.Tor.Name} {g.Typ}";
            if (neu.Eng <= 0f) fehler.Add($"{wer}: {neu.Eng:0.00} m an der Torburg ({neu.Wo})");
            if (neu.Sprung > alt.Sprung * 1.4f + 0.005f) fehler.Add($"{wer}: Schritt {neu.Sprung:0.000} m (vorher {alt.Sprung:0.000})");
            if (neu.Drift > Math.Max(15, alt.Drift + 2)) fehler.Add($"{wer}: Querdrift {neu.Drift:0.0} mm (vorher {alt.Drift:0.0})");
            // Der Kern gibt die Minuten vor: Abfahrt, Ankunft am Halt und Heimkehr
            foreach (var (name, a, b) in new[] { ("Beginn", g.Alt.MinuteBei(0), g.Neu.MinuteBei(0)), ("Ankunft", g.Alt.AnkunftAmHalt() ?? 0, g.Neu.AnkunftAmHalt() ?? 0), ("Ende", g.Alt.MinuteBei(g.Alt.Laenge), g.Neu.MinuteBei(g.Neu.Laenge)) })
                if (Math.Abs(a - b) > 0.01) fehler.Add($"{wer}: {name} {b:0.00} statt {a:0.00}");
        }
        Pruefe.Gleich("", string.Join("; ", fehler));
    }

    // Spielminuten je Sekunde bei Tempo 1, wie das Gehtempo der Karren rechnet
    static readonly double MinutenJeSekunde = new Reichsgilde.Core.Zeit.Taktgeber().TicksProSekunde;

    static double MeterJeMinute(string typ) => Reichsgilde.Core.Tests.Karrenspiel.Meterjesekunde(typ) / MinutenJeSekunde;

    /// <summary>Eine gebuchte Fahrt nach ihren Minuten, dazu ungebuchte Wagen auf dem Weg w: kleinster Abstand zur gebuchten, solange beide am Tor sind.</summary>
    static (float Eng, string Wo, bool Fertig, float Wartet) GebuchtBegegnen(Gebuchte g, bool heim, List<Wagen> wagen, float dt, float tempo, bool anmelden = true, bool laden = false, double vorher = 60)
    {
        var vorfahrt = new Torvorfahrt<object>(MeterJeMinute);
        var (buchung, l) = (new object(), Wegbogen.Gespann(g.Typ));
        var f = g.Neu;
        var halt = f.AnkunftAmHalt()!.Value + 1;
        var (von, bis) = heim ? (halt, f.MinuteBei(f.Bereich.Bis)) : (f.MinuteBei(f.Bereich.Von), halt);
        var mitte = von; // wann ist er im Tor?
        for (var (m, nah) = (von, 99f); m < bis; m += 0.02) if (Vector2.Distance(f.Bahn(f.MeterBei(m)).Zug, g.Tor.Mitte) is var d && d < nah) (nah, mitte) = (d, m);
        var minute = laden ? mitte : mitte - vorher * MinutenJeSekunde; // so viele Sekunden (Tempo 1) vorher beginnt es
        var (eng, wo, neu, t) = (9f, "", true, 0f);
        for (; t < 1500f / tempo && (minute < mitte + 60 * MinutenJeSekunde || wagen.Any(w => !Ziel(w))); t += dt, minute += dt * tempo * MinutenJeSekunde, neu = false)
        {
            vorfahrt.Beginnt();
            var sichtbar = f.Sichtbar(minute) && minute < bis && minute >= von;
            void Gebucht()
            {
                if (anmelden && minute < bis && f.AmTor(minute) is var (spur, gefahren, nah, platz, ein)) vorfahrt.Gebucht(buchung, spur, gefahren, platz, ein, nah && sichtbar);
                if (sichtbar) f.Stellen(l, f.MeterBei(minute));
            }
            Gebucht(); // wie im Spiel vor allen anderen
            foreach (var w in wagen)
            {
                if (Ziel(w) || t * tempo < w.Start) { w.Gesehen = false; continue; }
                var schritt = w.Tempo * tempo * dt;
                var setzen = neu && laden;
                var ziel = setzen ? w.Gefahren : w.Gefahren + schritt;
                var grenze = vorfahrt.Grenze(w, w.Spur, w.Hin, w.Gefahren, ziel, w.Da || setzen, setzen, dt);
                ziel = setzen ? Math.Min(ziel, grenze) : Math.Max(w.Gefahren, Math.Min(ziel, grenze));
                w.Steht = ziel - w.Gefahren < schritt * 0.1f;
                if (w.Steht) w.Gewartet += dt * tempo;
                w.Da |= ziel > w.Gefahren || setzen;
                w.Fahren(ziel, setzen);
                w.Gesehen = w.Da;
            }
            if (!sichtbar || neu) continue;
            foreach (var w in wagen)
            {
                if (!w.Gesehen || Vector2.Distance(w.Ort(w.Gefahren), g.Tor.Mitte) > 90) continue;
                // Hier zählt nur das Tor. Was Hof und Markt betrifft, gilt überall und ist Sache von Hofabstand und Platzspur: Der gebuchte biegt auf den Markt oder von dort ein, wo der Weg des
                // anderen gerade beginnt oder endet, oder er schwenkt an seinem Hof auf die Straße, und der andere ist nicht am Tor
                var (amEnde, hof) = (w.Gefahren < 10f || w.Gefahren > w.Weg.Laenge - 10f, Vector2.Distance(f.Bahn(f.MeterBei(minute)).Zug, f.Bahn(0).Zug));
                if (amEnde && (f.AmTor(minute) is not { Nah: true } || hof < 25f)) continue;
                if (hof < 16f && !w.Spur.Vorfahrt!.Plaetze(w.Hin).Any(p => w.Gefahren >= p.Von && w.Gefahren <= p.Bis)) continue;
                var h = Marktparkraum.Huellen(l, g.Typ);
                var (k, vor) = (w.Huelle, eng);
                eng = Math.Min(eng, Torspur.Abstand(h, [k.Kasten, k.Zug], eng));
                if (eng < vor) wo = $"{w}, gebuchter {Vector2.Distance(new((float)l.ZugX, (float)l.ZugZ), g.Tor.Mitte):0} m vom Tor{(f.AmTor(minute) is var (s, m, nah, n, ein) ? $" ({m - s.Durchfahrten(true)[0].Bei:0.0} m am Tor{(nah ? "" : ", fern")}, Stück {n} in {ein:0} min, versperrt {string.Join(", ", s.Vorfahrt!.Plaetze(true).Select(p => $"{p.Von - s.Durchfahrten(true)[0].Bei:0} bis {p.Bis - s.Durchfahrten(true)[0].Bei:0}"))})" : "")}, Sekunde {t * tempo:0}";
            }
        }
        return (eng, wo, wagen.All(Ziel), wagen.Max(w => w.Gewartet));
        bool Ziel(Wagen w) => w.Gefahren >= Math.Min(w.Tor + 85, w.Weg.Laenge - 2f);
    }

    static readonly System.Collections.Concurrent.ConcurrentDictionary<Torweg, Dictionary<string, Torspur>> _ungebucht = new();

    static IEnumerable<(Gebuchte G, bool Heim, Wagen Wagen, double Vorher, string Name)> Entgegen(bool alleArten)
    {
        foreach (var g in _gebuchte.Value)
        {
            _ = _gebuchte.Value; // die Wege der gebuchten kennt die Stadt schon
            var weg = Torwege("koeln").Single(x => x.Tor.Name == g.Tor.Name).Wege.Where(x => x.Weg.Spur > 0).OrderByDescending(x => Math.Min(x.Weg.Bei, x.Weg.Laenge - x.Weg.Bei)).Select(x => (x.Weg, Spuren: _ungebucht.GetOrAdd(x.Weg, w => Spuren("koeln", w, _gebuchtMerker)))).First();
            var feldHin = Vector2.Dot(weg.Weg.Weg[^1] - g.Tor.Mitte, g.Tor.Tor.Feld) > 0; // führt der Weg des Ungebuchten hinaus?
            foreach (var typ in alleArten ? Karrenblende.Typen : [Karrenblende.Typen[^1]])
                foreach (var heim in new[] { false, true })
                    foreach (var versatz in new[] { -40f, -10f, 20f, 60f })
                    {
                        // Er beginnt vor dem versperrten Stück und wäre so viele Sekunden (Tempo 1) vor dem gebuchten im Tor
                        var wagen = new Wagen("U", typ, weg.Spuren[typ], weg.Weg, heim != feldHin, Davor(weg.Spuren[typ], weg.Weg, heim != feldHin) + 20f);
                        yield return (g, heim, wagen, (wagen.Tor - wagen.Gefahren) / wagen.Tempo + versatz, $"{g.Tor.Name}, gebucht {g.Typ} {(heim ? "heim" : "hin")}, entgegen {typ}, frei {versatz} s früher im Tor");
                    }
        }
    }

    static void GebuchtEntgegen()
    {
        var (fehler, ohneRegel, gewartet, eng, n) = (new List<string>(), 0, 0, 9f, 0);
        foreach (var (i, (g, heim, wagen, vorher, name)) in Entgegen(false).Select((x, i) => (i, x)))
        {
            var (dt, tempo) = new[] { (1 / 15f, 1f), (1 / 30f, 4f), (1 / 30f, 16f), (1 / 30f, 32f) }[(i / 4 + i) % 4];
            var e = GebuchtBegegnen(g, heim, [wagen], dt, tempo, vorher: vorher);
            n++;
            eng = Math.Min(eng, e.Eng);
            if (e.Wartet > 1) gewartet++;
            if (e.Eng <= 0) fehler.Add($"{name}, Tempo {tempo}: {e.Eng:0.00} m ({e.Wo})");
            if (!e.Fertig) fehler.Add($"{name}, Tempo {tempo}: kommt nicht durch");
        }
        foreach (var (g, heim, wagen, vorher, _) in Entgegen(false)) if (GebuchtBegegnen(g, heim, [wagen], 1 / 15f, 4f, anmelden: false, vorher: vorher).Eng < -0.5f) ohneRegel++;
        Console.WriteLine($"TORGEBUCHT Gegenverkehr: {n} Begegnungen, kleinster Abstand {eng:0.00} m, {gewartet} gewartet; ohne Anmeldung {ohneRegel} mal ineinander");
        Pruefe.Wahr(ohneRegel > n / 10, $"Gegenprobe: ohne Anmeldung nur {ohneRegel} mal ineinander");
        Pruefe.Wahr(gewartet > n / 10, $"nur {gewartet} haben gewartet");
        Pruefe.Gleich("", string.Join("; ", fehler));
    }

    static void GebuchtGeladen()
    {
        var fehler = new List<string>();
        foreach (var (i, (g, heim, wagen, _, name)) in Entgegen(false).Select((x, i) => (i, x)))
        {
            if (wagen.Tor < new[] { 25f, 45f, 70f, 100f }[i % 4] + 12f) continue; // dort ist er noch verborgen am Anfang seines Wegs
            wagen.Gefahren = wagen.Kern = Math.Max(0f, wagen.Tor - new[] { 25f, 45f, 70f, 100f }[i % 4]);
            // Das Spiel wird geladen, wenn der gebuchte mitten im Tor ist; der andere steht so weit davor, wie der Kern ihn hat
            var e = GebuchtBegegnen(g, heim, [wagen], 1 / 15f, 1f, laden: true);
            if (e.Eng <= 0) fehler.Add($"{name}: {e.Eng:0.00} m ({e.Wo})");
            if (!e.Fertig) fehler.Add($"{name}: kommt nicht durch");
        }
        // Derselbe Stand nach dem Laden: Haltung und Anmeldung hängen nur an der Minute
        foreach (var g in _gebuchte.Value)
        {
            var neu = _gebuchte.Value.First(x => x.Tor == g.Tor && x.Typ == g.Typ).Neu;
            var (a, b) = (Wegbogen.Gespann(g.Typ), Wegbogen.Gespann(g.Typ));
            for (var m = neu.MinuteBei(neu.Bereich.Von); m < neu.MinuteBei(neu.Bereich.Bis); m += 0.25)
            {
                neu.Stellen(a, neu.MeterBei(m));
                b = Wegbogen.Gespann(g.Typ);
                neu.Stellen(b, neu.MeterBei(m));
                if (Math.Abs(a.HintenX - b.HintenX) + Math.Abs(a.HintenZ - b.HintenZ) > 0.001) fehler.Add($"{g.Tor.Name} {g.Typ}: andere Haltung nach dem Laden bei Minute {m:0.0}");
            }
        }
        Pruefe.Gleich("", string.Join("; ", fehler));
    }

    static void GebuchtNachUndNach()
    {
        var tore = Stadt("koeln").ConvertAll(t => t.Tor.Tor);
        var schritte = 0;
        IEnumerable<Dictionary<string, Torspur>?> Rechnen(Vector2[] weg, float laenge, float spur)
        {
            for (var i = 0; i < 3; i++) { schritte++; yield return null; }
            yield return Spuren("koeln", new("Buchung", spur, weg, laenge, 0f), _gebuchtMerker);
        }
        var speicher = new Buchungstore(() => tore, Rechnen);
        var w = Stadt("koeln").First(t => t.Wege.Any(x => x.Bei > 40)).Wege.First(x => x.Bei > 40);
        var typ = Karrenblende.Typen[0];
        Pruefe.Wahr(speicher.Fuer(w.Weg, typ, 0.9f, false) is (null, _, true), "erst offen");
        Pruefe.Wahr(speicher.Offen, "eine Straße in Arbeit");
        while (speicher.Schritt()) { }
        var (spur, versatz, offen) = speicher.Fuer(w.Weg, typ, 0.9f, false);
        Pruefe.Wahr(spur is { DurchTor: true } && !offen && !speicher.Offen, "fertig");
        Pruefe.Wahr(Vector2.Distance(spur!.Ort(w.Bei + versatz, true), Karrenblende.Verlaengert(w.Weg, w.Bei, w.Laenge)) < 0.3f, "dieselbe Stelle auf beiden Wegen");
        // Dieselbe Straße ab einer späteren Stelle: nur ein anderer Anfang, keine neue Rechnung am selben Ort
        var bisher = schritte;
        speicher.Fuer([.. w.Weg], typ, 0.9f, false);
        Pruefe.Gleich(bisher, schritte, "dieselbe Straße wird nur einmal gerechnet");
        // Am Halt wechselt er ohne Sprung auf die Fahrt mit Torspur, im Tor nicht
        foreach (var g in _gebuchte.Value)
        {
            var halt = g.Neu.AnkunftAmHalt()!.Value;
            var imTor = Enumerable.Range(0, (int)(halt - g.Neu.MinuteBei(0)) * 4).Select(i => g.Neu.MinuteBei(0) + i * 0.25).MinBy(m => Vector2.Distance(g.Neu.Bahn(g.Neu.MeterBei(m)).Zug, g.Tor.Mitte));
            Pruefe.Wahr(g.Neu.OhneSprung(g.Alt, halt), $"{g.Tor.Name} {g.Typ}: am Halt kein Sprung");
            Pruefe.Wahr(!g.Neu.OhneSprung(g.Alt, imTor), $"{g.Tor.Name} {g.Typ}: im Tor spränge er");
            Pruefe.Wahr(g.Neu.AmTor(halt) is null or { Platz: -1 } or { Ein: > 0 }, $"{g.Tor.Name} {g.Typ}: am Halt gehört ihm kein Tor");
        }
    }

    static IEnumerable<(string, Action)> GebuchtAlle() => new (string, Action)[]
    {
        ("Torspur gebucht: In Köln fährt jede gebuchte Heumarkt-Fahrt auf der Mitte durch jedes Stadttor, hin und heim, ohne Sprung und zu denselben Minuten", GebuchtMitte),
        ("Torspur gebucht: Ungebuchter Gegenverkehr wartet am Stadttor auf gebuchte Karren (Tempo 1, 4, 16 und 32)", GebuchtEntgegen),
        ("Torspur gebucht: Wird das Spiel mitten im Stadttor geladen, steht der gebuchte Karren gleich, und keiner fährt in ihn hinein", GebuchtGeladen),
        ("Torspur gebucht: Die Spur wird nach und nach gerechnet und nur ohne Sprung übernommen", GebuchtNachUndNach),
    };
}
