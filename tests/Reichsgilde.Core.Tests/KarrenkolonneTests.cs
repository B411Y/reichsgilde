using System.Numerics;
using Reichsgilde;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Tests;
using Reichsgilde.Core.Wirtschaft;
using Rechteck = Reichsgilde.Marktflaeche.Rechteck;

/// <summary>
/// Fahrten über die Kölner Marktplätze: Wegmitte statt Spur, wo es eng ist (<see cref="Platzspur"/>), und Gegenverkehr dabei (<see cref="Platzvorfahrt{T}"/>).
/// </summary>
static class PlatzspurTests
{
    const string Hand = "Handkarren", Pferd = "Pferdekarren", Gross = "Großer Pferdekarren";
    static Vector2 V(Kartenort o) => new((float)o.X, (float)o.Z);

    static (Vector2 Mitte, IReadOnlyList<Rechteck> Sperren) Markt(Kartengebaeude m)
    {
        var (staende, markisen) = KarrenFahrtTests.Staende(m);
        return (new((float)m.Punkt[0], (float)m.Punkt[1]), staende.Concat(markisen).Concat(KarrenFahrtTests.Moebel(m)).ToList());
    }

    static (float Abstand, float Sprung, float Drift) Fahren(Platzspur s, bool hin, bool mitSpur, IReadOnlyList<Rechteck> sperren)
    {
        var l = Wegbogen.Gespann(s.Typ);
        var deichsel = (float)l.Deichsel;
        var liste = sperren.Select(r => ("", r)).ToList();
        var messung = new Parkmessung();
        var (eng, sprung) = (float.MaxValue, 0f);
        Vector2? vorher = null;
        for (var m = 0f; m <= s.Laenge - deichsel; m += 0.05f)
        {
            var meter = hin ? m : s.Laenge - m;
            var (zug, kurs) = mitSpur ? s.Zugpunkt(meter, hin, deichsel) : Karrenblende.Zugpunkt(s.Weg, s.Laenge, meter, hin, deichsel, 0.9f);
            if (vorher is { } v) sprung = Math.Max(sprung, Vector2.Distance(v, zug));
            vorher = zug;
            if (!l.Bereit) { l.Setzen(zug.X, zug.Y, kurs.X, kurs.Y); continue; }
            var lage = Marktparkraum.Von(l);
            var (kx, kz) = Karrenblende.KursAnDeichsel(kurs.X, kurs.Y, l);
            l.Weiter(zug.X, zug.Y, kx, kz, Gespannlauf.Schnapp);
            Marktparkraum.Messen(messung, lage, l);
            eng = Math.Min(eng, Marktparkraum.Abstand(Marktparkraum.Huellen(l, s.Typ), liste, eng).Abstand);
        }
        return (eng, sprung, (float)messung.QuerdriftMm);
    }

    /// <summary>So weit (Meter) sind die Straßenenden, zwischen denen gefahren wird, von der Mitte des Platzes entfernt.</summary>
    internal static IEnumerable<(string Name, Vector2[] Weg, (Vector2 Mitte, IReadOnlyList<Rechteck> Sperren) Markt)> Querungen()
    {
        var karte = Stadtkarte.AusDatei(Datenpfad.Karte("koeln"));
        var netz = Karrennetz.Von(karte, alleWege: true);
        foreach (var m in Testdaten.AltePlaetze(karte))
        {
            var markt = Markt(m);
            var enden = new[] { new Vector2(0, -34), new(0, 34), new(-34, 0), new(34, 0) }.Select(e => markt.Mitte + e).Select(e => new Kartenort(e.X, e.Y)).Where(e => netz.AbstandZumWeg(e) < 8).ToList();
            foreach (var a in enden)
                foreach (var b in enden.Where(b => b != a))
                {
                    var weg = netz.FahrtMitVerlauf(a, b).Punkte.Select(V).ToArray();
                    if (weg.Min(p => Vector2.Distance(p, markt.Mitte)) <= 15) yield return ($"{m.Name} {a} -> {b}", weg, markt);
                }
        }
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Platzspur: In Köln fährt jeder Karren über die Marktplätze in der Wegmitte, wo er rechts Stände, Bänke oder das Kreuz streift, sonst auf seiner Spur", () =>
        {
            var (mitte, rechts, eng) = (0, 0, new List<string>());
            foreach (var (name, weg, markt) in Querungen())
                foreach (var typ in new[] { Hand, Pferd, Gross })
                {
                    var s = new Platzspur(typ, weg, MarktparkTests.Lang(weg), 0.9f, [markt]);
                    var (alt, neu) = (Fahren(s, true, false, markt.Sperren), Fahren(s, true, true, markt.Sperren));
                    var gewechselt = s.Plaetze(true).Any(p => p.Mitte);
                    Console.WriteLine($"PLATZSPUR {name} {typ}: {(gewechselt ? "Mitte" : "Spur ")} rechts {alt.Abstand:0.00} m, jetzt {neu.Abstand:0.00} m, Schritt {neu.Sprung:0.000} (vorher {alt.Sprung:0.000}), Drift {neu.Drift:0.00} (vorher {alt.Drift:0.00})");
                    if (gewechselt) mitte++; else rechts++;
                    Pruefe.Wahr(gewechselt == alt.Abstand < Platzspur.Frei + 0.005f || Math.Abs(alt.Abstand - Platzspur.Frei) < 0.02f, $"{name} {typ}: rechts {alt.Abstand:0.00} m, Wechsel {gewechselt}");
                    Pruefe.Wahr(neu.Sprung <= Math.Max(alt.Sprung, 0.08f) + 0.002f, $"{name} {typ}: Sprung {neu.Sprung:0.000} m je 0,05 m Fahrt");
                    Pruefe.Wahr(neu.Drift <= alt.Drift + 0.1f, $"{name} {typ}: Querdrift {neu.Drift:0.00} mm");
                    if (neu.Abstand < 0.05f) eng.Add($"{name} {typ}");
                }
            Console.WriteLine($"PLATZSPUR {mitte} in der Mitte, {rechts} auf der Spur; streift noch: {string.Join("; ", eng)}");
            Pruefe.Wahr(mitte > 20 && rechts > 5, $"{mitte} und {rechts}");
            // Nur der Große kommt zwischen Süd- und Nordstraße auch in der Mitte nicht ganz vorbei
            Pruefe.Wahr(eng.All(e => e.EndsWith(Gross)) && eng.Count <= 3, string.Join("; ", eng));
        }),
    };
}

/// <summary>
/// Wagen verschiedener Betriebe auf derselben Straße (<see cref="Karrenkolonne"/>) und Gegenverkehr auf dem Marktplatz (<see cref="Platzvorfahrt{T}"/>), gerechnet wie im Spiel
/// (<c>Stadtansicht.KolonnenGrenze</c>, <c>KarrenSonderBewegen</c>) mit derselben Blende und Schleppkurve.
/// </summary>
static class KarrenkolonneTests
{
    const string Hand = "Handkarren", Pferd = "Pferdekarren", Gross = "Großer Pferdekarren";

    /// <summary>Eine Querfahrt: Der Kern schickt den Wagen bei Sekunde <paramref name="ab"/> (Tempo 1) los.</summary>
    sealed class Wagen(string name, string typ, Vector2[] weg, double ab)
    {
        public readonly string Name = name, Typ = typ;
        public readonly Vector2[] Weg = weg;
        public readonly double Ab = ab;
        public readonly float Lang = MarktparkTests.Lang(weg), Tempo = Karrenspiel.Meterjesekunde(typ);
        public readonly Gespannlauf Lauf = Wegbogen.Gespann(typ);
        public Platzspur Spur = null!;
        public Bildfahrt Stand = new(Karrenphase.Hof, -1, 0, 0);
        public (float Von, float Bis) Bereich;
        public double ZuSehen, Gewartet;
        public bool Da, Geladen;
        public bool Sichtbar => Stand.Deckkraft > 0;
    }

    sealed class Querfahrt
    {
        readonly Wagen[] _wagen;
        readonly Karrenkolonne _kolonne = new();
        readonly Platzvorfahrt<Wagen> _vorfahrt = new();
        public bool OhneKolonne, OhneVorfahrt, Gegenverkehr;
        static bool Drauf(Wagen w) => w.Spur.Plaetze(true).Any(p => w.Stand.Meter > p.Von && w.Stand.Meter < p.Bis);
        public float Enger = float.MaxValue;
        public string Wo = "";
        /// <summary>Sekunden bei Tempo 1.</summary>
        public double Jetzt;

        public Querfahrt(IReadOnlyList<(Vector2, IReadOnlyList<Rechteck>)> maerkte, params Wagen[] wagen)
        {
            _wagen = wagen;
            foreach (var w in wagen)
            {
                w.Spur = new(w.Typ, w.Weg, w.Lang, 0.9f, maerkte);
                var (halt, deichsel) = (Karrenblende.Halt(w.Typ, w.Lang), (float)w.Lauf.Deichsel);
                w.Bereich = Marktparkplaetze.Quer(w.Weg, w.Typ, w.Lang, deichsel, Karrenblende.Bereich(w.Weg, w.Lang, w.Typ, true, halt, deichsel));
            }
        }

        public void Schritt(float dt, float tempo, bool laden = false)
        {
            Jetzt += dt * tempo;
            _vorfahrt.Beginnt();
            foreach (var w in _wagen)
            {
                if (Jetzt < w.Ab) continue;
                var (halt, v, deichsel) = (Karrenblende.Halt(w.Typ, w.Lang), w.Tempo * tempo, (float)w.Lauf.Deichsel);
                var kern = (float)Math.Min((Jetzt - w.Ab) * w.Tempo, halt);
                var naechste = w.Sichtbar ? w.Stand.Meter + v * dt : w.Stand.Meter <= w.Bereich.Von + 0.1f ? w.Bereich.Von + v * dt : kern;
                var stellen = laden || !w.Sichtbar;
                var ich = new Mitfahrer(w.Typ, w.Weg, w.Lang, true, laden ? kern : stellen ? naechste : w.Stand.Meter, w.Name);
                var andere = _wagen.Where(a => a != w && a.Sichtbar && a.Stand.Phase == Karrenphase.Hin).Select(a => new Mitfahrer(a.Typ, a.Weg, a.Lang, true, a.Stand.Meter, a.Name)).ToList();
                var (grenze, frei) = (float.MaxValue, true);
                if (!OhneKolonne) grenze = !stellen ? _kolonne.Grenze(ich, andere) : _kolonne.Aufstellen(ich, andere) is var ort && ort < ich.Gefahren ? ort : float.MaxValue;
                if (!laden && !OhneVorfahrt && w.Stand.Phase != Karrenphase.Halt)
                    grenze = Math.Min(grenze, _vorfahrt.Grenze(w, w.Spur, true, w.Stand.Meter, naechste, w.Sichtbar, dt));
                frei = grenze > w.Bereich.Von;
                var bild = new Fahrbild(w.Weg, w.Lang, 0.9f, deichsel, w.Bereich, w.Bereich, v * dt, v, dt, false);
                var e = Karrenblende.SonderFahren(w.Stand, 1, kern, kern < halt, w.Typ, bild, laden, true, _ => true, frei, grenze);
                var vorher = w.Stand;
                w.Stand = e.Fahrt;
                w.Geladen |= laden && w.Sichtbar;
                if (w.Sichtbar) { w.Da = true; w.ZuSehen += dt * tempo; if (w.Stand.Meter - vorher.Meter < 1e-4f && w.Stand.Deckkraft >= 1) w.Gewartet += dt; }
                var meter = Math.Clamp(w.Stand.Meter, w.Bereich.Von, w.Bereich.Bis);
                for (var m = e.Anfang ? meter : Math.Min(vorher.Meter + 0.05f, meter); ; m = Math.Min(m + 0.05f, meter))
                {
                    var (zug, kurs) = w.Spur.Zugpunkt(m, true, deichsel);
                    if (e.Anfang || !w.Lauf.Bereit) { w.Lauf.Setzen(zug.X, zug.Y, kurs.X, kurs.Y); break; }
                    var (kx, kz) = Karrenblende.KursAnDeichsel(kurs.X, kurs.Y, w.Lauf);
                    w.Lauf.Weiter(zug.X, zug.Y, kx, kz, Gespannlauf.Schnapp);
                    if (m >= meter) break;
                }
            }
            for (var i = 0; i < _wagen.Length; i++)
                for (var j = 0; j < i; j++)
                    if (_wagen[i].Sichtbar && _wagen[j].Sichtbar)
                    {
                        var (a, b) = (_wagen[i], _wagen[j]);
                        // Auf den Straßen vor und hinter dem Platz kommen sich breite Karren auf den beiden 0,9-m-Spuren wie bisher zu nahe; geprüft wird der Platz
                        if (Gegenverkehr && a.Weg != b.Weg && (a.Typ != Hand || b.Typ != Hand) && !(Drauf(a) && Drauf(b))) continue;
                        var abstand = Marktparkraum.Abstand(Marktparkraum.Huellen(a.Lauf, a.Typ), Marktparkraum.Huellen(b.Lauf, b.Typ));
                        if (abstand < Enger) (Enger, Wo) = (abstand, $"{a.Name} bei {a.Stand.Meter:0.0}/{a.Lang:0} und {b.Name} bei {b.Stand.Meter:0.0}/{b.Lang:0}, Sekunde {Jetzt:0}");
                    }
        }

        public bool Fertig => _wagen.All(w => w.Stand.Phase == Karrenphase.Halt);
        public void Bis(double sekunde, float dt, float tempo) { while (Jetzt < sekunde && !Fertig) Schritt(dt, tempo); }
    }

    static Vector2 V(Kartenort o) => new((float)o.X, (float)o.Z);
    static readonly Lazy<(Vector2[] Nord, Vector2[] West, List<(Vector2, IReadOnlyList<Rechteck>)> Maerkte)> Koeln = new(() =>
    {
        var karte = Stadtkarte.AusDatei(Datenpfad.Karte("koeln"));
        var netz = Karrennetz.Von(karte, alleWege: true);
        Vector2[] Weg(double x, double z) => netz.FahrtMitVerlauf(new(x, z), new(51, -54)).Punkte.Select(V).ToArray();
        return (Weg(37, -125.5), Weg(21.5, -110), PlatzspurTests.Querungen().Select(q => q.Markt).DistinctBy(m => m.Mitte).ToList());
    });

    static readonly (float Dt, float Tempo)[] Takte = [(1 / 60f, 1), (1 / 30f, 4), (1 / 60f, 16)];

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Karrenkolonne: Wagen dreier Betriebe fahren kurz nacheinander vom Alten Markt zum Hafen, keiner berührt einen anderen, alle kommen an (Tempo 1, 4 und 16)", () =>
        {
            var (nord, west, maerkte) = Koeln.Value;
            foreach (var (dt, tempo) in Takte)
                foreach (var zweiter in new[] { nord, west })
                {
                    // Der langsame Pferdekarren fährt zuerst, die anderen holen auf
                    Wagen[] wagen = [new("Hof", Pferd, nord, 0), new("Schmiede", Hand, zweiter, 1), new("Weberei", Gross, zweiter, 3)];
                    var q = new Querfahrt(maerkte, wagen);
                    q.Bis(1500, dt, tempo);
                    Console.WriteLine($"KOLONNE Hafen {(zweiter == nord ? "gleicher Halt" : "anderer Halt")}, Tempo {tempo}: Abstand {q.Enger:0.00} m ({q.Wo}), zu sehen {string.Join(" / ", wagen.Select(w => $"{w.ZuSehen:0} s"))}");
                    Pruefe.Wahr(q.Fertig && wagen.All(w => w.Da), $"alle kommen an: {string.Join(", ", wagen.Select(w => $"{w.Name} {w.Stand}"))}");
                    Pruefe.Wahr(q.Enger >= 0.15f, $"Tempo {tempo}: Abstand {q.Enger:0.00} m: {q.Wo}");
                    var ohne = new Querfahrt(maerkte, [new("Hof", Pferd, nord, 0), new("Schmiede", Hand, zweiter, 1), new("Weberei", Gross, zweiter, 3)]) { OhneKolonne = true };
                    ohne.Bis(1500, dt, tempo);
                    Pruefe.Wahr(ohne.Enger <= 0.02f, $"Gegenprobe: Die Prüfung sieht es nicht ({ohne.Enger:0.00} m)");
                }
        }),

        ("Karrenkolonne: Nach dem Laden stehen Querfahrer verschiedener Betriebe hintereinander; wer keinen Platz hat, wartet verborgen und fährt dann los", () =>
        {
            var (nord, west, maerkte) = Koeln.Value;
            foreach (var (dt, tempo) in Takte)
                foreach (var sekunde in new[] { 20.0, 60.0 })
                {
                    Wagen[] wagen = [new("Hof", Hand, nord, 0), new("Schmiede", Hand, nord, 0), new("Weberei", Pferd, nord, 0), new("Mühle", Hand, west, 0), new("Gerberei", Gross, nord, 0)];
                    var q = new Querfahrt(maerkte, wagen) { Jetzt = sekunde };
                    q.Schritt(dt, tempo, laden: true);
                    var gleich = wagen.Count(w => w.Geladen);
                    q.Bis(3000, dt, tempo);
                    Console.WriteLine($"KOLONNE Laden bei {sekunde:0} s, Tempo {tempo}: gleich zu sehen {gleich} von 5, Abstand {q.Enger:0.00} m ({q.Wo})");
                    Pruefe.Wahr(gleich is >= 1 and < 5, $"{gleich} gleich da");
                    Pruefe.Wahr(q.Fertig && wagen.All(w => w.Da || sekunde * w.Tempo >= Karrenblende.Halt(w.Typ, w.Lang)), $"alle kommen an: {string.Join(", ", wagen.Select(w => $"{w.Name} {w.Da} {w.Stand}"))}");
                    Pruefe.Wahr(q.Enger >= 0.15f, $"Tempo {tempo}: Abstand {q.Enger:0.00} m: {q.Wo}");
                    var ohne = new Querfahrt(maerkte, [new("Hof", Hand, nord, 0), new("Schmiede", Hand, nord, 0)]) { Jetzt = sekunde, OhneKolonne = true };
                    ohne.Schritt(dt, tempo, laden: true);
                    Pruefe.Wahr(ohne.Enger <= 0.02f, "Gegenprobe: ohne die Regel lägen sie übereinander");
                }
        }),

        ("Platzvorfahrt: Gegenverkehr auf dem Alten Markt wartet davor, bis der Platz frei ist; keiner berührt einen anderen, keiner wartet für immer (Tempo 1, 4 und 16)", () =>
        {
            var maerkte = Koeln.Value.Maerkte;
            var wege = PlatzspurTests.Querungen().Where(q => q.Name.StartsWith("Alter Markt")).ToDictionary(q => q.Name["Alter Markt ".Length..], q => q.Weg);
            var (nordSued, suedNord) = (Laenger(wege["(37 | -144) -> (37 | -76)"]), Laenger(wege["(37 | -76) -> (37 | -144)"]));
            Wagen[] Alle() => [new("Hof", Pferd, nordSued, 0), new("Schmiede", Pferd, suedNord, 2), new("Weberei", Hand, suedNord, 14), new("Mühle", Hand, nordSued, 16), new("Gerberei", Pferd, nordSued, 40), new("Färberei", Hand, suedNord, 60)];
            foreach (var (dt, tempo) in Takte)
            {
                var wagen = Alle();
                var q = new Querfahrt(maerkte, wagen) { Gegenverkehr = true };
                q.Bis(3000, dt, tempo);
                Console.WriteLine($"VORFAHRT Tempo {tempo}: Abstand {q.Enger:0.00} m ({q.Wo}), fertig nach {q.Jetzt:0} s, gewartet {string.Join(" / ", wagen.Select(w => $"{w.Gewartet:0}"))} s");
                Pruefe.Wahr(q.Fertig, $"alle kommen an: {string.Join(", ", wagen.Select(w => $"{w.Name} {w.Stand}"))}");
                Pruefe.Wahr(q.Enger >= 0.15f, $"Tempo {tempo}: Abstand {q.Enger:0.00} m: {q.Wo}");
                var ohne = new Querfahrt(maerkte, Alle()) { OhneVorfahrt = true, Gegenverkehr = true };
                ohne.Bis(3000, dt, tempo);
                Pruefe.Wahr(ohne.Enger <= 0.02f, $"Gegenprobe: Die Prüfung sieht es nicht ({ohne.Enger:0.00} m)");
            }
        }),

        ("Platzvorfahrt: Bleibt einer auf dem Platz stehen, fährt der Wartende nach der Geduldzeit trotzdem; verschwindet er, sofort", () =>
        {
            var weg = PlatzspurTests.Querungen().First(q => q.Name == "Alter Markt (37 | -144) -> (37 | -76)");
            var s = new Platzspur(Pferd, Laenger(weg.Weg), MarktparkTests.Lang(Laenger(weg.Weg)), 0.9f, [weg.Markt]);
            foreach (var verschwindet in new[] { false, true })
            {
                var v = new Platzvorfahrt<string>();
                float Bild(bool erster, float sekunden)
                {
                    v.Beginnt();
                    if (erster) v.Grenze("steht", s, true, s.Plaetze(true)[0].Von + 10, s.Plaetze(true)[0].Von + 10, true, sekunden);
                    var vor = s.Laenge - s.Plaetze(false)[0].Bis - Karrenblende.HofHeim(Pferd) - 1;
                    return v.Grenze("wartet", s, false, vor, vor + 0.1f, true, sekunden);
                }
                for (var i = 0; i < 100; i++) Pruefe.Wahr(Bild(true, 0.1f) < s.Laenge, $"Bild {i}: er wartet");
                if (verschwindet) { Bild(false, 0.1f); Pruefe.Wahr(Bild(false, 0.1f) == float.MaxValue, "der Platz ist frei"); continue; }
                for (var i = 0; i < 110; i++) Bild(true, 0.1f);
                Pruefe.Wahr(Bild(true, 0.1f) == float.MaxValue, "nach 20 Sekunden fährt er");
            }
        }),

        ("Karrenkolonne: Heimkehrer verschiedener Betriebe fahren hintereinander, auch wenn die Kamera erst auf den Rückweg schwenkt", () =>
        {
            // Zwei Höfe an derselben Landstraße: Die letzten Meter vor dem Markt sind gemeinsam
            Vector2[] a = [new(-120, -175), .. MarktparkTests.Weg], b = [new(-20, -260), .. MarktparkTests.Weg];
            foreach (var (dt, tempo) in Takte)
                foreach (var mit in new[] { true, false })
                    foreach (var schwenk in new[] { 0.0, 25.0 })
                    {
                        var haeuser = new[] { (Name: "Hof", Typ: Hand, Weg: a), (Name: "Mühle", Typ: Pferd, Weg: b), (Name: "Schmiede", Typ: Hand, Weg: b) };
                        var zug = haeuser.Select(_ => new Karrenzug()).ToArray();
                        var stand = new Bildfahrt[3];
                        var bereich = new (float Von, float Bis)[3];
                        var kolonne = new Karrenkolonne();
                        var (enger, da) = (float.MaxValue, new bool[3]);
                        var zurueck = new int[3];
                        for (var t = 0.0; t < 400 && !stand.All(s => s.Phase == Karrenphase.Hof && t > 5); t += dt * tempo)
                        {
                            for (var i = 0; i < 3; i++)
                            {
                                var (name, typ, weg) = haeuser[i];
                                var (laenge, deichsel, v) = (MarktparkTests.Lang(weg), (float)Wegbogen.Gespann(typ).Deichsel, Karrenspiel.Meterjesekunde(typ) * tempo);
                                var halt = Karrenblende.Halt(typ, laenge);
                                var profil = new Fahrprofil(Karrentempo.Stuecke(null, _ => 1, 0, 0), laenge, Karrenspiel.Meterjesekunde(typ));
                                bereich[i] = Karrenblende.Bereich(weg, laenge, typ, false, halt, deichsel);
                                var (neu, sieht) = (t == 0, t >= schwenk);
                                var minute = t; // eine Minute je Sekunde bei Tempo 1
                                if (neu || !sieht) zug[i].Abgleichen(KarrenZustand.ZumBetrieb, 1 - profil.WegBei(minute), profil, profil);
                                else zug[i].Weiter(dt * tempo, KarrenZustand.ZumBetrieb, profil, profil);
                                var zugMeter = zug[i].Etappe == Etappe.Hof ? 0f : (float)zug[i].Weg(profil, profil) * laenge;
                                var setzen = neu || !sieht;
                                var ich = new Mitfahrer(typ, weg, laenge, false, setzen ? Math.Min(zugMeter, halt) : stand[i].Phase == Karrenphase.Heim ? stand[i].Meter : halt, name);
                                var andere = Enumerable.Range(0, 3).Where(j => j != i && stand[j].Deckkraft > 0 && stand[j].Phase == Karrenphase.Heim)
                                    .Select(j => new Mitfahrer(haeuser[j].Typ, haeuser[j].Weg, MarktparkTests.Lang(haeuser[j].Weg), false, stand[j].Meter, haeuser[j].Name)).ToList();
                                var gefahren = setzen ? kolonne.Aufstellen(ich, andere) : kolonne.Grenze(ich, andere);
                                float? grenze = mit && gefahren < float.MaxValue ? laenge - gefahren : null;
                                var bild = new Fahrbild(weg, laenge, 0f, deichsel, (0, halt), bereich[i], v * dt, v, dt, false, null, grenze);
                                var alt = stand[i];
                                stand[i] = Karrenblende.Fahren(alt, zug[i], zugMeter, typ, 0, [null], bild, neu, !neu && !sieht, sieht, _ => sieht).Fahrt;
                                if (sieht && alt.Deckkraft > 0 && stand[i].Meter > alt.Meter + 0.001f) zurueck[i]++;
                                da[i] |= stand[i].Deckkraft >= 1;
                            }
                            if (t < schwenk) continue;
                            // Alle fahren in dieselbe Richtung: Der Abstand auf der gemeinsamen Straße, von Heck zu Kopf
                            for (var i = 0; i < 3; i++)
                                for (var j = 0; j < 3; j++)
                                {
                                    if (i == j || stand[i].Deckkraft <= 0 || stand[j].Deckkraft <= 0) continue;
                                    var (gi, gj) = (MarktparkTests.Lang(haeuser[i].Weg) - stand[i].Meter, MarktparkTests.Lang(haeuser[j].Weg) - stand[j].Meter);
                                    if (gi > gj || i > j && gi == gj || gj > MarktparkTests.Lang(MarktparkTests.Weg)) continue;
                                    enger = Math.Min(enger, gj - gi - Karrenblende.HofHeim(haeuser[i].Typ) - Karrenblende.HofHin(haeuser[j].Typ));
                                }
                        }
                        if (!mit) { Pruefe.Wahr(enger < 0, $"Gegenprobe: Die Prüfung sieht es nicht ({enger:0.00} m)"); continue; }
                        Console.WriteLine($"KOLONNE heim, Tempo {tempo}, Kamera ab {schwenk:0} s: Abstand {enger:0.00} m");
                        Pruefe.Wahr(enger >= 1f, $"Tempo {tempo}, Kamera ab {schwenk:0} s: {enger:0.00} m");
                        Pruefe.Wahr(da.All(d => d) && zurueck.All(z => z == 0) && stand.All(s => s.Phase == Karrenphase.Hof), $"alle fahren sichtbar heim, keiner zurück: {string.Join(", ", stand)}");
                    }
        }),

        ("Karrensonderweg: Zwischen zwei Halten an einem Marktplatz führt der Weg des Kerns um den Brunnen; die Gerade ginge hindurch", () =>
        {
            var karte = Stadtkarte.AusDatei(Datenpfad.Karte("koeln"));
            var netz = Karrennetz.Von(karte, alleWege: true);
            foreach (var m in Testdaten.AltePlaetze(karte))
            {
                var mitte = new Vector2((float)m.Punkt[0], (float)m.Punkt[1]);
                var brunnen = KarrenFahrtTests.Moebel(m)[0];
                var halte = new[] { new Vector2(0, -15.5f), new(0, 15.5f), new(-15.5f, 0), new(15.5f, 0) }.Select(h => mitte + h).Where(h => netz.AbstandZumWeg(new(h.X, h.Y)) < 3).ToList();
                foreach (var a in halte)
                    foreach (var b in halte.Where(b => b != a))
                    {
                        Vector2[] weg = [a, .. netz.FahrtMitVerlauf(new(a.X, a.Y), new(b.X, b.Y)).Punkte.Select(V), b];
                        var nah = Enumerable.Range(0, weg.Length - 1).Min(i => Enumerable.Range(0, 21).Min(t => { var p = Vector2.Lerp(weg[i], weg[i + 1], t / 20f); return brunnen.Abstand(p.X, p.Y); }));
                        Pruefe.Wahr(nah >= 2f, $"{m.Name} {a} -> {b}: {nah:0.00} m am Brunnen");
                        if (Vector2.Distance(a, b) > 30) Pruefe.Wahr(brunnen.Abstand((a.X + b.X) / 2, (a.Y + b.Y) / 2) <= 0, "Gegenprobe: gerade durch den Brunnen");
                    }
            }
            BuchungsfahrtTests.FreiAmRing(); // am Heumarkt die gebuchten Fahrten
        }),

        ("Karrensonderweg: Ein kurzer Querweg am Markt wird leer statt verkehrt herum gekürzt, und seine Fahrt geht verborgen zu Ende", () =>
        {
            foreach (var typ in new[] { Hand, Pferd, Gross })
                for (var lang = 2f; lang < 40f; lang += 1f)
                    foreach (var hin in new[] { true, false })
                    {
                        Vector2[] weg = [new(37, -125.5f), new(37 + lang, -125.5f)];
                        if (!hin) Array.Reverse(weg);
                        var (halt, deichsel) = (Karrenblende.Halt(typ, lang), (float)Wegbogen.Gespann(typ).Deichsel);
                        var bereich = Marktparkplaetze.Quer(weg, typ, lang, deichsel, (Math.Min(Karrenblende.HofHin(typ), halt), halt));
                        Pruefe.Wahr(bereich.Von <= bereich.Bis && bereich.Von >= 0 && bereich.Bis <= lang, $"{typ} {lang} m: {bereich}");
                        if (bereich.Von < bereich.Bis) continue;
                        var stand = new Bildfahrt(Karrenphase.Hof, -1, 0, 0);
                        for (var i = 0; i < 3000 && stand.Phase != Karrenphase.Halt; i++)
                        {
                            stand = Karrenblende.SonderFahren(stand, 1, Math.Min(i * 0.05f, halt), i * 0.05f < halt, typ, new(weg, lang, 0.9f, deichsel, bereich, bereich, 0.05f, 1, 0.05f, false), i == 0, true, _ => true, true).Fahrt;
                            Pruefe.Wahr(stand.Deckkraft <= 0, $"{typ} {lang} m: bleibt verborgen");
                        }
                        Pruefe.Gleich(Karrenphase.Halt, stand.Phase, $"{typ} {lang} m");
                    }
        }),
    };

    /// <summary>Beide Enden 40 m gerade verlängert: Platz zum Warten vor dem Markt.</summary>
    static Vector2[] Laenger(Vector2[] weg) => [weg[0] + Vector2.Normalize(weg[0] - weg[1]) * 40, .. weg, weg[^1] + Vector2.Normalize(weg[^1] - weg[^2]) * 40];
}
