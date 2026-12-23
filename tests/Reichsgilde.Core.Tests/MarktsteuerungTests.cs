using System.Numerics;
using System.Text.Json.Nodes;
using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

/// <summary>
/// Die Steuerung am Marktrand (<see cref="Marktsteuerung{T}"/>): Schlange vor der Ecke, Vorfeld, Rangieren und Plätze über alle Häuser, mit denselben Bahnen und derselben Schleppkurve
/// wie im Spiel. Zu jeder Regel gehört eine Gegenprobe, die zeigt, dass die Prüfung den alten Fehler fände.
/// </summary>
static class MarktsteuerungTests
{
    const string Hand = "Handkarren";
    const double MinutenJeSekunde = 1140.0 / 900;
    static readonly Marktzufahrt Nord = Marktparkplaetze.AlterMarktNord;

    // Der Weg des Bauernhofs (Umland, ohne Spur) und der gerade Weg von Norden (Werkstatt, rechte Spur)
    static readonly Vector2[] WegA = [new(-26, -175), .. MarktparkTests.Weg];
    static readonly Vector2[] WegB = [new(37, -260), new(37, -125.5f)];

    enum Ort { Fern, Hin, Parken, Heim, Fort }

    /// <summary>Ein Wagen mit seinem Fahrplan im Kern. <see cref="Ab"/>: Der Spieler schickt ihn dann heim (null: Er fährt von selbst nach 20 Minuten).</summary>
    sealed class Wagen(string haus, string name, Vector2[] weg, long an, double? ab = null, bool selbst = false)
    {
        public readonly string Haus = haus, Name = name;
        public readonly Vector2[] Weg = weg;
        public readonly long An = an;
        public double? Ab = ab;
        public readonly bool Selbst = selbst;
        public readonly float Lang = MarktparkTests.Lang(weg);
        public readonly Marktanfahrt Anfahrt = new(Nord, weg, weg == WegB ? 0.9f : 0f);
        public readonly Gespannlauf Lauf = Wegbogen.Gespann(Hand);
        public Ort Ort;
        public float Vor = 90;
        public Parkfahrt? Fahrt;
        public string Platz = "";
        public double Stand;
        public bool Verkauft, Kehrt;
        /// <summary>Beim Umkehren in der Schlange: Sekunden, die er noch zu sehen ist.</summary>
        public double Blende;
        public Marktkern Kern(double t) => t < An ? Marktkern.Kommt : Selbst ? t < (Ab ?? double.MaxValue) ? Marktkern.Steht : Marktkern.Heim : t < An + 20 ? Marktkern.Kommt : Marktkern.Heim;
    }

    sealed class Lauf(params Wagen[] wagen)
    {
        public readonly Marktsteuerung<Wagen> Steuerung = new(Nord);
        public double Jetzt;
        public float Enger = float.MaxValue;
        public string Wo = "";
        /// <summary>Gegenprobe: die alte Regel, alle warten an demselben Punkt vor der Ecke.</summary>
        public bool AlteSchlange;
        /// <summary>Gegenprobe: Keiner kehrt um.</summary>
        public bool OhneUmkehr;
        public readonly List<string> Umkehrer = new();

        public void Laden(double jetzt)
        {
            Jetzt = jetzt;
            Kern();
            foreach (var w in wagen)
            {
                if (jetzt < w.An - 60) continue;
                if (w.Kern(jetzt) == Marktkern.Heim) { w.Ort = Ort.Fort; continue; }
                if (jetzt >= w.An && Steuerung.FreierPlatz(w, false) is { } nr)
                {
                    (w.Ort, w.Fahrt, w.Platz) = (Ort.Parken, Parkfahrt.Stehend(Nord, Nord.Plaetze[nr], w.Lauf, w.An), Nord.Plaetze[nr].Name);
                }
                else (w.Ort, w.Vor) = (Ort.Hin, Steuerung.Einreihen(w, (float)Math.Max(0, (w.An - jetzt) / MinutenJeSekunde), w.Weg));
                if (w.Ort == Ort.Hin) Stellen(w, true);
                Melden(w);
            }
            Messen();
        }

        void Kern()
        {
            Steuerung.KernBeginnt();
            for (var i = 0; i < wagen.Length; i++)
                if (!wagen[i].Verkauft && Jetzt < wagen[i].An + 600) Steuerung.KernMelden(wagen[i], wagen[i].Kern(Jetzt), wagen[i].An, wagen[i].Haus, wagen[i].Name, i, Jetzt);
            Steuerung.KernFertig(Jetzt, 20);
            Steuerung.BildAufraeumen(w => !w.Verkauft);
        }

        void Melden(Wagen w) => Steuerung.Bild(w, w.Ort switch
        {
            Ort.Parken => new(w.Fahrt!.Phase, w.Fahrt.Platz.Nummer, false, 0, null),
            Ort.Hin when w.Kehrt && w.Blende <= 0 => null,
            Ort.Hin or Ort.Heim => new(null, 0, w.Ort == Ort.Hin, w.Vor, w.Weg),
            _ => null,
        });

        static void Stellen(Wagen w, bool neu)
        {
            var hin = w.Ort == Ort.Hin;
            var deichsel = (float)w.Lauf.Deichsel;
            var (zug, kurs) = w.Anfahrt.Zugpunkt(w.Lang - w.Vor + (hin ? -deichsel : deichsel), hin, deichsel);
            if (neu) w.Lauf.Setzen(zug.X, zug.Y, kurs.X, kurs.Y);
            var (kx, kz) = Karrenblende.KursAnDeichsel(kurs.X, kurs.Y, w.Lauf);
            w.Lauf.Weiter(zug.X, zug.Y, kx, kz, Gespannlauf.Schnapp);
        }

        public void Schritt(double sekunden)
        {
            Jetzt += sekunden * MinutenJeSekunde;
            Kern();
            foreach (var w in wagen)
            {
                if (w.Verkauft) continue;
                if (w.Ort == Ort.Fern)
                {
                    if ((w.An - Jetzt) / MinutenJeSekunde > 90) continue;
                    w.Ort = Ort.Hin;
                    Stellen(w, true);
                }
                else if (w.Ort == Ort.Hin && w.Kehrt)
                {
                    // wie Stadtansicht.KarrenUmkehren: ausblenden, dann auf der Gegenspur einblenden
                    w.Blende -= sekunden;
                    if (w.Blende <= 0 && Steuerung.KehreFrei(w, Math.Max(Nord.HeimVor, w.Vor)))
                    {
                        (w.Ort, w.Vor, w.Kehrt) = (Ort.Heim, Math.Max(Nord.HeimVor, w.Vor), false);
                        Umkehrer.Add(w.Name);
                        Stellen(w, true);
                    }
                }
                else if (w.Ort == Ort.Hin)
                {
                    var grenze = Steuerung.Grenze(w, w.Vor, w.Weg);
                    if (AlteSchlange) grenze = Math.Min(grenze, Marktparkplaetze.VorfeldVor);
                    for (var rest = (float)sekunden; rest > 0; rest -= 0.05f)
                    {
                        w.Vor = Math.Min(w.Vor, Math.Max(grenze, w.Vor - Math.Min(rest, 0.05f)));
                        Stellen(w, false);
                    }
                    if (!OhneUmkehr && w.Vor <= grenze + 0.05f && Steuerung.KehrtUm(w)) (w.Kehrt, w.Blende) = (true, 1);
                }
                else if (w.Ort == Ort.Parken)
                {
                    var fertig = w.Fahrt!.Weiter(w.Lauf, sekunden, Jetzt, w.Kern(Jetzt) == Marktkern.Heim, w.Fahrt.Phase != Parkphase.Stand || Steuerung.DarfAusfahren(w), 20);
                    if (w.Fahrt.Phase == Parkphase.Stand) w.Stand += sekunden;
                    if (fertig) (w.Ort, w.Vor, w.Fahrt) = (Ort.Heim, Nord.HeimVor, null);
                }
                else if (w.Ort == Ort.Heim)
                {
                    for (var rest = (float)sekunden; rest > 0; rest -= 0.05f)
                    {
                        w.Vor += Math.Min(rest, 0.05f);
                        Stellen(w, false);
                    }
                    if (w.Vor > 90) w.Ort = Ort.Fort;
                }
                Melden(w);
                if (w.Ort == Ort.Hin && !w.Kehrt && w.Vor <= Marktparkplaetze.WartenVor + 0.02f && Steuerung.Einfahren(w, w.Kern(Jetzt) == Marktkern.Heim) is { } platz)
                    (w.Ort, w.Fahrt, w.Platz) = (Ort.Parken, Parkfahrt.Einfahren(Nord, Nord.Plaetze[platz]), Nord.Plaetze[platz].Name);
            }
            Messen();
        }

        // Alle Paare, die in der Nähe des Marktes sind (weiter draußen fahren Umlandkarren in der Wegmitte und einander entgegen, wie bisher)
        void Messen()
        {
            var da = wagen.Where(w => !w.Verkauft && (w.Ort == Ort.Parken || w.Ort is Ort.Hin or Ort.Heim && w.Vor < 48 && !(w.Kehrt && w.Blende <= 0))).ToArray();
            for (var i = 0; i < da.Length; i++)
                for (var j = 0; j < i; j++)
                {
                    var a = Marktparkraum.Abstand(Marktparkraum.Huellen(da[i].Lauf, Hand), Marktparkraum.Huellen(da[j].Lauf, Hand));
                    if (a < Enger) (Enger, Wo) = (a, $"{da[i].Haus} {da[i].Name} ({da[i].Ort} {da[i].Vor:0.0}) und {da[j].Haus} {da[j].Name} ({da[j].Ort} {da[j].Vor:0.0}), Minute {Jetzt:0}");
                }
        }

        public void Bis(double minute, double sekunden, Func<bool>? fertig = null) { while (Jetzt < minute && fertig?.Invoke() != true) Schritt(sekunden); }
        public bool AlleFort => wagen.All(w => w.Ort == Ort.Fort || w.Verkauft);
    }

    static Wagen[] ZweiHaeuser(bool selbst = false) => [new("Hof", "1", WegA, 300, null, selbst), new("Hof", "2", WegA, 300, null, selbst), new("Hof", "3", WegA, 303, null, selbst),
        new("Schmiede", "1", WegB, 300, null, selbst), new("Schmiede", "2", WegB, 301, null, selbst)];

    public static IEnumerable<(string, Action)> Alle()
    {
        foreach (var (bilder, tempo) in new[] { (60, 1), (15, 2), (60, 16), (30, 32) })
            yield return ($"Marktsteuerung: Fünf Wagen zweier Häuser kommen zugleich, keiner berührt einen anderen, jeder parkt und fährt heim ({bilder} Bilder je Sekunde, Tempo {tempo})", () =>
            {
                var l = new Lauf(ZweiHaeuser());
                l.Bis(1500, (double)tempo / bilder, () => l.AlleFort);
                Console.WriteLine($"MARKTSTEUERUNG {bilder}/{tempo}: Abstand {l.Enger:0.00} m ({l.Wo}), alle fort in Minute {l.Jetzt:0}");
                Pruefe.Wahr(l.AlleFort, "nicht alle sind wieder heimgefahren");
                Pruefe.Wahr(l.Enger >= 0.15f, $"Abstand {l.Enger:0.00} m: {l.Wo}");
            });

        yield return ("Marktsteuerung: Gegenprobe – warteten alle an demselben Punkt vor der Ecke, stünden Wagen verschiedener Häuser ineinander", () =>
        {
            var wagen = ZweiHaeuser().Select(w => new Wagen(w.Haus, w.Name, WegA, w.An)).ToArray();
            var l = new Lauf(wagen) { AlteSchlange = true };
            l.Bis(400, 1 / 15.0);
            Pruefe.Wahr(l.Enger <= 0.02f, $"die Prüfung sieht es nicht: {l.Enger:0.00} m");
        });

        yield return ("Marktsteuerung: Nach dem Laden bekommt jeder, den der Spieler am Markt stehen ließ, gleich einen eigenen Platz; der fünfte steht sichtbar in der Schlange", () =>
        {
            var wagen = Enumerable.Range(1, 6).Select(i => new Wagen(i % 2 == 0 ? "Hof" : "Schmiede", $"{i}", WegA, 100 + 150 * i, null, true)).ToArray();
            var l = new Lauf(wagen);
            l.Laden(5000);
            Pruefe.Gleich(4, wagen.Take(4).Select(w => w.Platz).Distinct().Count(), "vier Plätze: " + string.Join(",", wagen.Select(w => w.Platz)));
            Pruefe.Wahr(wagen.Take(4).All(w => w.Ort == Ort.Parken), "die zuerst kamen, parken");
            Pruefe.Wahr(wagen.Skip(4).All(w => w.Ort == Ort.Hin && w.Vor >= Marktparkplaetze.VorfeldVor), "die anderen stehen in der Schlange");
            Pruefe.Wahr(l.Enger >= 0.15f, $"Abstand {l.Enger:0.00} m: {l.Wo}");
            // Gegenprobe: Wer nur unterwegs angemeldet wird (die alte Regel), hat nach dem Laden keinen Platz
            var alt = new Marktvergabe<Wagen>(4);
            alt.Halten(wagen[0], true, 5000);
            alt.Vergeben(5000, 20);
            Pruefe.Wahr(alt.Platz(wagen[0]) is null, "ohne Anmeldung kein Platz");
        });

        yield return ("Marktsteuerung: Beim Laden stehen drei Ankommende hintereinander, nicht übereinander", () =>
        {
            Wagen[] wagen = [new("Hof", "1", WegA, 305), new("Hof", "2", WegA, 305), new("Schmiede", "1", WegB, 306), new("Hof", "3", WegA, 303)];
            var l = new Lauf(wagen);
            l.Laden(300);
            Pruefe.Wahr(wagen.All(w => w.Ort == Ort.Hin && w.Vor >= Marktparkplaetze.VorfeldVor), "keiner im Vorfeld");
            Pruefe.Wahr(l.Enger >= 0.15f, $"Abstand {l.Enger:0.00} m: {l.Wo}");
            l.Bis(1500, 1 / 10.0, () => l.AlleFort);
            Pruefe.Wahr(l.AlleFort && l.Enger >= 0.15f, $"danach fahren sie: Abstand {l.Enger:0.00} m: {l.Wo}");
            // Gegenprobe: alle auf den Punkt vor der Ecke gesetzt
            Pruefe.Wahr(Abstand(21, 21) == 0 && Abstand(21, 21 + Marktsteuerung<Wagen>.Abstand) > 1, "die Messung sieht zwei Wagen am selben Punkt");
        });

        yield return ("Marktsteuerung: Bei vier stehenden Wagen wartet der fünfte, bis einer fährt, und fährt dann auf dessen Platz; auch der sechste kommt dran, wenn der Kern ihn schon heimschickt", () =>
        {
            var wagen = Enumerable.Range(1, 6).Select(i => new Wagen(i % 2 == 0 ? "Hof" : "Schmiede", $"{i}", i % 2 == 0 ? WegA : WegB, 100 + 60 * i, null, true)).ToArray();
            var l = new Lauf(wagen);
            l.Bis(900, 0.1);
            Pruefe.Wahr(wagen.Take(4).All(w => w.Ort == Ort.Parken) && wagen[4].Ort == Ort.Hin && wagen[5].Ort == Ort.Hin, "vier parken, zwei warten: " + string.Join(",", wagen.Select(w => w.Ort)));
            wagen[1].Ab = 900;
            l.Bis(1100, 0.1);
            Pruefe.Wahr(wagen[4].Ort == Ort.Parken && wagen[4].Platz == wagen[1].Platz, $"der fünfte steht auf {wagen[4].Platz} statt {wagen[1].Platz}");
            Pruefe.Wahr(wagen[1].Ort == Ort.Fort, "der erste ist heim");
            // Der sechste wartet noch, da schickt der Kern ihn heim; ein Platz wird gerade frei
            wagen[0].Ab = 1100;
            wagen[5].Ab = 1101;
            l.Bis(1600, 0.1);
            Pruefe.Wahr(wagen[5].Stand > 15 && wagen[5].Ort == Ort.Fort, $"der sechste: {wagen[5].Ort}, stand {wagen[5].Stand:0} s");
            Pruefe.Wahr(l.Enger >= 0.15f, $"Abstand {l.Enger:0.00} m: {l.Wo}");
        });

        yield return ("Marktsteuerung: Bleiben alle vier Plätze besetzt, kehrt ein Wartender um, sobald der Kern ihn fortschickt, und die Schlange rückt nach; wer am Markt bleiben soll, wartet weiter", () =>
        {
            foreach (var ohne in new[] { false, true })
            {
                // 1 bis 4 stehen dauerhaft; 5, 6 und 8 schickt der Kern nach 20 Minuten heim, 7 lässt der Spieler dort warten
                var wagen = Enumerable.Range(1, 8).Select(i => new Wagen(i % 2 == 0 ? "Hof" : "Schmiede", $"{i}", i % 2 == 0 ? WegA : WegB, 100 + 60 * i, null, i <= 4 || i == 7)).ToArray();
                var l = new Lauf(wagen) { OhneUmkehr = ohne };
                l.Bis(1600, 0.1);
                Pruefe.Wahr(wagen.Take(4).All(w => w.Ort == Ort.Parken), "vier stehen noch");
                if (ohne)
                {
                    Pruefe.Wahr(wagen[4].Ort == Ort.Hin && wagen[7].Ort == Ort.Hin, "Gegenprobe: Ohne die Umkehr stünde der fünfte für immer in der Schlange");
                    continue;
                }
                Pruefe.Gleich("5,6,8", string.Join(",", l.Umkehrer.Order()));
                Pruefe.Wahr(wagen[4].Ort == Ort.Fort && wagen[5].Ort == Ort.Fort && wagen[7].Ort == Ort.Fort, "sie sind daheim");
                Pruefe.Wahr(wagen[6].Ort == Ort.Hin && wagen[6].Vor <= Marktparkplaetze.WartenVor + 0.02f, $"der siebte ist aufgerückt und wartet am Abzweig ({wagen[6].Vor:0.0})");
                Pruefe.Wahr(l.Enger >= 0.15f, $"Abstand {l.Enger:0.0000} m: {l.Wo}");
                // Wird ein Platz frei, fährt er hinein
                wagen[2].Ab = 1600;
                l.Bis(1800, 0.1);
                Pruefe.Wahr(wagen[6].Ort == Ort.Parken && wagen[6].Platz == wagen[2].Platz, "der siebte parkt");
            }
        });

        yield return ("Marktsteuerung: Verkauft der Spieler den Betrieb oder stirbt der Besitzer, wird der Platz frei und die Zufahrt auch", () =>
        {
            var wagen = Enumerable.Range(1, 6).Select(i => new Wagen(i == 3 ? "Schmiede" : "Hof", $"{i}", WegA, 100 + 60 * i, null, true)).ToArray();
            var l = new Lauf(wagen);
            l.Bis(900, 0.1);
            Pruefe.Wahr(wagen[4].Ort == Ort.Hin, "der fünfte wartet");
            wagen[2].Verkauft = true;
            l.Bis(1000, 0.1);
            Pruefe.Wahr(wagen[4].Ort == Ort.Parken && wagen[4].Platz == wagen[2].Platz, $"der fünfte steht auf dem Platz des verkauften: {wagen[4].Ort} {wagen[4].Platz}");
            // Ein Ankommender rollt gerade durchs Vorfeld, da wird er verkauft: Die Zufahrt bleibt nicht gesperrt
            var rollt = new Wagen("Hof", "7", WegA, 300);
            l = new Lauf(rollt);
            l.Bis(400, 0.1, () => rollt.Vor < 15);
            Pruefe.Wahr(rollt.Ort == Ort.Hin && !l.Steuerung.DarfAusfahren(wagen[1]), "er hat das Vorfeld");
            rollt.Verkauft = true;
            l.Schritt(0.1);
            Pruefe.Wahr(l.Steuerung.DarfAusfahren(wagen[1]), "danach ist es frei");
        });

        yield return ("Marktsteuerung: Steht vorn einer ohne Platz und der freie Platz gehört einem hinter ihm, tauschen sie", () =>
        {
            Wagen a = new("Hof", "vorn", WegA, 700, null, true), b = new("Hof", "hinten", WegA, 600, null, true);
            var stehen = Enumerable.Range(1, 4).Select(i => new Wagen("Schmiede", $"{i}", WegA, 100 + i, null, true)).ToArray();
            var s = new Marktsteuerung<Wagen>(Nord);
            void Kern(double jetzt, bool ersterDa)
            {
                s.KernBeginnt();
                foreach (var w in stehen.Skip(ersterDa ? 0 : 1).Append(a).Append(b)) s.KernMelden(w, Marktkern.Steht, w.An, w.Haus, w.Name, 0, jetzt);
                s.KernFertig(jetzt, 20);
            }
            Kern(800, true);
            foreach (var w in stehen) s.Bild(w, new(Parkphase.Stand, s.Zugeteilt(w)!.Value, false, 0, null));
            s.Bild(a, new(null, 0, true, 2.5f, WegA));
            s.Bild(b, new(null, 0, true, 21, WegA));
            Pruefe.Wahr(s.FreierPlatz(a, false) is null && s.FreierPlatz(b, false) is null, "alles besetzt");
            var frei = s.Zugeteilt(stehen[0])!.Value;
            s.Bild(stehen[0], null);
            Kern(810, false);
            Pruefe.Gleich(frei, s.Zugeteilt(b), "der Kern gibt ihn dem, der zuerst ankam");
            Pruefe.Gleich(frei, s.FreierPlatz(a, false), "vorn steht aber der andere");
            Pruefe.Wahr(s.Zugeteilt(a) == frei && s.Zugeteilt(b) is null, "getauscht");
            for (var i = 0; i < 5; i++) Kern(811 + i, false);
            Pruefe.Gleich(frei, s.Zugeteilt(a), "und das bleibt so");
        });

        yield return ("Marktsteuerung: Fährt ein geparkter Wagen zu einem anderen Betrieb an derselben Straße, geht seine Fahrt nahtlos weiter", () =>
        {
            foreach (var platz in Nord.Plaetze)
            {
                var l = Wegbogen.Gespann(Hand);
                Marktparkplaetze.Hinstellen(l, Nord, platz);
                var aus = Marktparkplaetze.Ausfahrt(Nord, platz);
                Marktparkraum.Ziehen(l, aus, 0, aus.Laenge);
                // Die Sonderfahrt zählt ihren Weg vom Markt aus; gerechnet wird mit dem umgedrehten Weg (Stadtansicht.MarktabfahrtVon)
                var (deichsel, laenge) = ((float)l.Deichsel, MarktparkTests.Lang(WegB));
                var meter = Nord.HeimVor - deichsel;
                var (zug, _) = new Marktanfahrt(Nord, WegB, 0.9f).Zugpunkt(laenge - meter, false, deichsel);
                Pruefe.Wahr(Vector2.Distance(zug, new((float)l.ZugX, (float)l.ZugZ)) < 0.02f, $"{platz.Name}: Sprung {Vector2.Distance(zug, new((float)l.ZugX, (float)l.ZugZ)):0.00} m");
                // Gegenprobe: Ohne die Anfahrt am Marktrand (Wegmitte mit Einschwenken) spränge er
                var (alt, _) = Karrenblende.Zugpunkt(WegB.Reverse().ToArray(), laenge, meter, true, deichsel, 0.9f);
                Pruefe.Wahr(Vector2.Distance(alt, new((float)l.ZugX, (float)l.ZugZ)) > 0.3f, "die alte Lage");
            }
        });

        yield return ("Marktsteuerung: Wer vom Markt zum Hafen fährt oder von dort kommt, taucht erst hinter dem Raum auf, in dem andere einparken, ausparken und warten", () =>
        {
            Vector2[] hafen = [new(37, -125.5f), new(37, -110), new(37, -40)];
            var hand = Wegbogen.Gespann(Hand);
            var (laenge, deichsel) = (MarktparkTests.Lang(hafen), (float)hand.Deichsel);
            var hin = Marktparkplaetze.Quer(hafen, Hand, laenge, deichsel, (1f, 80f));
            var her = Marktparkplaetze.Quer(hafen.Reverse().ToArray(), Hand, laenge, deichsel, (1f, 84f));
            Pruefe.Gleich((Marktparkplaetze.QuerVor, 80f), hin);
            Pruefe.Wahr(Math.Abs(her.Bis - (laenge - Marktparkplaetze.QuerVor - deichsel)) < 0.01f && her.Von == 1f, $"zurück {her}");
            Pruefe.Gleich((1f, 40f), Marktparkplaetze.Quer(WegB, Hand, MarktparkTests.Lang(WegB), deichsel, (1f, 40f)));
            Pruefe.Gleich((1f, 40f), Marktparkplaetze.Quer(WegB.Reverse().ToArray(), Hand, MarktparkTests.Lang(WegB), deichsel, (1f, 40f)));
            // Kein Wagen, der ein- oder ausparkt oder am Abzweig wartet, kommt der Fahrt nahe; Gegenprobe: am Ende der Zufahrt schon
            Pruefe.Wahr(Naechster(hin.Von, 70, true) >= 0.15f, $"zum Hafen {Naechster(hin.Von, 70, true):0.00} m");
            Pruefe.Wahr(Naechster(10, her.Bis, false) >= 0.15f, $"vom Hafen {Naechster(10, her.Bis, false):0.00} m");
            Pruefe.Gleich(0f, Naechster(1, 70, true), "Gegenprobe ohne die Regel");

            float Naechster(float von, float bis, bool ab)
            {
                var weg = ab ? hafen : hafen.Reverse().ToArray();
                var quer = new List<(Marktflaeche.Rechteck, Marktflaeche.Rechteck)>();
                for (var m = von; m <= bis; m += 0.5f)
                {
                    var (zug, kurs) = Karrenblende.Zugpunkt(weg, laenge, m, true, deichsel, 0.9f);
                    var l = Wegbogen.Gespann(Hand);
                    l.Setzen(zug.X, zug.Y, kurs.X, kurs.Y);
                    quer.Add(Marktparkraum.Huellen(l, Hand));
                }
                var naechster = float.MaxValue;
                foreach (var platz in Nord.Plaetze)
                    foreach (var aus in new[] { false, true })
                    {
                        var l = Wegbogen.Gespann(Hand);
                        var bahn = aus ? Marktparkplaetze.Ausfahrt(Nord, platz) : Marktparkplaetze.Einfahrt(Nord, platz);
                        if (aus) Marktparkplaetze.Hinstellen(l, Nord, platz);
                        else l.Setzen(bahn.Start.X, bahn.Start.Y, 0, 1);
                        Marktparkraum.Fahren(l, Hand, bahn, [], (_, h) => { foreach (var q in quer) naechster = Math.Min(naechster, Marktparkraum.Abstand(h, q)); });
                    }
                return naechster;
            }
        });

        yield return ("Marktsteuerung: Ein Wagen zum Hafen erscheint gleich, auch wenn auf allen vier Plätzen Wagen desselben Hauses stehen und einer in der Schlange wartet", () =>
        {
            Vector2[] hafen = [new(37, -125.5f), new(37, -110), new(37, -40)];
            var laenge = MarktparkTests.Lang(hafen);
            var deichsel = (float)Wegbogen.Gespann(Hand).Deichsel;
            var ganz = Karrenblende.Bereich(hafen, laenge, Hand, true, Karrenblende.Halt(Hand, laenge), deichsel);
            var bereich = Marktparkplaetze.Quer(hafen, Hand, laenge, deichsel, ganz);
            Pruefe.Wahr(bereich.Von > ganz.Von, "der Anfang bleibt verborgen");
            foreach (var spieltempo in new[] { 1, 2, 4, 8, 16 })
            {
                var tempo = Math.Max(1f, spieltempo); // etwa 1 m/s bei Tempo 1 (rand_k6: 4 m/s bei Tempo 4)
                var orte = new List<(Vector2 Ort, Marktparkplaetze.Marktlage Lage)>();
                foreach (var platz in Nord.Plaetze)
                {
                    var l = Wegbogen.Gespann(Hand);
                    Marktparkplaetze.Hinstellen(l, Nord, platz);
                    orte.Add((new((float)l.VorneX, (float)l.VorneZ), Marktparkplaetze.Marktlage.Steht));
                }
                orte.Add((new(36.1f, -128 - deichsel), Marktparkplaetze.Marktlage.Strasse)); // wartet am Abzweig
                var fahrt = new Bildfahrt(Karrenphase.Hof, -1, 0f, 0f);
                var (sichtbar, enger, hoechstens) = (-1, float.MaxValue, 0f);
                for (var b = 1; b <= 30; b++) // 2 s; der Kern ist schon 30 m weiter, denn das Ausparken hat gedauert
                {
                    var frei = orte.All(o => Marktparkplaetze.SonderStartFrei(Hand, tempo, hafen, laenge, bereich.Von, true, Hand, tempo, o.Ort, o.Lage));
                    var bild = new Fahrbild(hafen, laenge, 0.9f, deichsel, bereich, bereich, tempo / 15, tempo, 1 / 15f, false);
                    var vorher = fahrt.Deckkraft;
                    fahrt = Karrenblende.SonderFahren(fahrt, 1, Math.Min(30 + tempo * b / 15, laenge), true, Hand, bild, false, true, _ => true, frei).Fahrt;
                    hoechstens = Math.Max(hoechstens, fahrt.Deckkraft - vorher);
                    if (fahrt.Deckkraft >= 1f && sichtbar < 0) sichtbar = b;
                    if (fahrt.Deckkraft <= 0f) continue;
                    var ich = Wegbogen.Gespann(Hand);
                    var (zug, kurs) = Karrenblende.Zugpunkt(hafen, laenge, Math.Clamp(fahrt.Meter, bereich.Von, bereich.Bis), true, deichsel, 0.9f);
                    ich.Setzen(zug.X, zug.Y, kurs.X, kurs.Y);
                    foreach (var platz in Nord.Plaetze)
                    {
                        var l = Wegbogen.Gespann(Hand);
                        Marktparkplaetze.Hinstellen(l, Nord, platz);
                        enger = Math.Min(enger, Marktparkraum.Abstand(Marktparkraum.Huellen(ich, Hand), Marktparkraum.Huellen(l, Hand)));
                    }
                }
                Pruefe.Wahr(sichtbar is > 0 and <= 20, $"Tempo {spieltempo}: voll zu sehen in Bild {sichtbar}, Deckkraft {fahrt.Deckkraft:0.00}");
                Pruefe.Wahr(hoechstens < 0.1f, $"Tempo {spieltempo}: er blendet ein, statt aufzutauchen ({hoechstens:0.00} je Bild)");
                Pruefe.Wahr(enger > 5, $"Tempo {spieltempo}: Abstand zu Geparkten {enger:0.0} m");
                // Gegenprobe: Zählten die Geparkten mit (die alte Regel), bliebe er bei H1 verborgen, solange der dort steht
                var h1 = orte[0].Ort;
                var platzH1 = 2 * Karrenblende.HofHeim(Hand) + Karrenabstand.KarrenLuft + 2 * tempo;
                Pruefe.Wahr(Vector2.Distance(h1, hafen[0]) - bereich.Von < platzH1 + 0.5f, $"Tempo {spieltempo}: die alte Regel sperrte");
            }
            // Wer wirklich im Weg ist, sperrt weiter: ein anderer, der gerade dort losgefahren ist
            Pruefe.Wahr(!Marktparkplaetze.SonderStartFrei(Hand, 1, hafen, laenge, bereich.Von, true, Hand, 1, Karrenblende.Verlaengert(hafen, bereich.Von + 3, laenge), Marktparkplaetze.Marktlage.Fern), "Vordermann");
            // Rangierende sperren eine Querfahrt nicht, denn jede Ein- und Ausfahrt bleibt weit weg von der Stelle, an der sie erscheint; jede andere Fahrt beginnt mitten in ihrem Raum
            var start = Karrenblende.Verlaengert(hafen, bereich.Von, laenge);
            var nah = Nord.Plaetze.SelectMany(q => new[] { Marktparkplaetze.Einfahrt(Nord, q), Marktparkplaetze.Ausfahrt(Nord, q) }).SelectMany(bahn => Enumerable.Range(0, 101).Select(i => bahn.Bei(bahn.Laenge * i / 100)))
                .Min(o => Vector2.Distance(start, new((float)o.X, (float)o.Z)));
            Pruefe.Wahr(nah > 5, $"Rangierende bleiben {nah:0.0} m weg");
            Pruefe.Wahr(Marktparkplaetze.SonderStartFrei(Hand, 1, hafen, laenge, bereich.Von, true, Hand, 1, new(40, -119), Marktparkplaetze.Marktlage.Rangiert), "wer rangiert, sperrt keine Querfahrt");
            Pruefe.Wahr(!Marktparkplaetze.SonderStartFrei(Hand, 1, hafen, laenge, bereich.Von, false, Hand, 1, hafen[0], Marktparkplaetze.Marktlage.Rangiert), "wer rangiert, sperrt eine gewöhnliche Fahrt");
            Pruefe.Wahr(Marktparkplaetze.SonderStartFrei(Hand, 1, hafen, laenge, bereich.Von, true, Hand, 1, Karrenblende.Verlaengert(hafen, bereich.Von + 12, laenge), Marktparkplaetze.Marktlage.Fern), "ist er 12 m weiter, ist frei");
            // Absicherung: Bleibt der Start lange versperrt und ist der Kern am Ziel, endet die Fahrt verborgen, statt für immer zu warten; ist er schon zu sehen, fährt er zu Ende
            var kurz = new Fahrbild(hafen, laenge, 0.9f, deichsel, bereich, bereich, 1 / 15f, 1, 1 / 15f, false);
            var stand = Karrenblende.SonderFahren(new(Karrenphase.Hof, -1, 0f, 0f), 1, 40, true, Hand, kurz, false, true, _ => true, false).Fahrt;
            Pruefe.Gleich((Karrenphase.Hin, 0f), (stand.Phase, stand.Deckkraft));
            Pruefe.Gleich(Karrenphase.Halt, Karrenblende.SonderFahren(stand, 1, laenge, false, Hand, kurz, false, true, _ => true, false, aufgeben: true).Fahrt.Phase);
            Pruefe.Gleich(Karrenphase.Hin, Karrenblende.SonderFahren(stand, 1, laenge, false, Hand, kurz, false, true, _ => true, false).Fahrt.Phase);
            Pruefe.Gleich(Karrenphase.Hin, Karrenblende.SonderFahren(stand with { Meter = 20, Deckkraft = 1 }, 1, laenge, false, Hand, kurz, false, true, _ => true, false, aufgeben: true).Fahrt.Phase);
        });

        yield return ("Marktsteuerung: Um die Ecke am Kunibertswall fahren die Wagen ohne Ruck, auch wenn die Punkte des Weges die Ecke anschneiden", () =>
        {
            foreach (var abstand in new[] { 0f, 0.5f, 0.7f, 1f, 1.3f })
                for (var beginn = 0f; beginn <= abstand; beginn += 0.1f)
                {
                    // So tastet der Kern einen Fahrweg ab: alle paar Dezimeter ein Punkt, die Ecke selbst ist keiner
                    var genau = MarktparkTests.Weg;
                    var lang = MarktparkTests.Lang(genau);
                    var weg = genau;
                    if (abstand > 0)
                    {
                        var punkte = new List<Vector2>();
                        for (var m = beginn; m < lang; m += abstand) punkte.Add(Karrenblende.Verlaengert(genau, m, lang));
                        punkte.Add(genau[^1]);
                        weg = punkte.ToArray();
                    }
                    var (laenge, anfahrt) = (MarktparkTests.Lang(weg), new Marktanfahrt(Nord, weg, 0.9f));
                    foreach (var hin in new[] { true, false })
                    {
                        Vector2? vorher = null, kursVorher = null;
                        for (var vor = 35f; vor > 5; vor -= 0.1f)
                        {
                            var (zug, kurs) = anfahrt.Zugpunkt(laenge - vor + (hin ? -2.635f : 2.635f), hin, 2.635f);
                            if (vorher is { } v && kursVorher is { } k)
                            {
                                Pruefe.Wahr(Vector2.Distance(v, zug) < 0.17f, $"Abstand {abstand}, Beginn {beginn:0.0}, hin {hin}: Sprung {Vector2.Distance(v, zug):0.00} m, {vor:0.0} m vor dem Ende");
                                Pruefe.Wahr(Vector2.Dot(k, kurs) > 0.995f, $"Abstand {abstand}, Beginn {beginn:0.0}, hin {hin}: Kurs springt {vor:0.0} m vor dem Ende");
                            }
                            (vorher, kursVorher) = (zug, kurs);
                        }
                    }
                }
        });

        yield return ("Marktsteuerung: Ein verkaufter Wagen bleibt auf seiner Spur", () =>
        {
            var weg = MarktparkTests.Weg;
            var (laenge, deichsel) = (MarktparkTests.Lang(weg), 2.635f);
            var anfahrt = new Marktanfahrt(Nord, weg, 0);
            var ruck = 0f;
            for (var vor = 4f; vor < 45; vor += 0.5f)
                foreach (var hin in new[] { true, false })
                    ruck = Math.Max(ruck, Vector2.Distance(anfahrt.Zugpunkt(laenge - vor, hin, deichsel).Zug, Karrenblende.Zugpunkt(weg, laenge, laenge - vor, hin, deichsel, 0).Zug));
            Pruefe.Wahr(ruck > 0.85f, $"Gegenprobe: Zwischen Wegmitte und Spur liegen {ruck:0.00} m, so weit rückte er zur Seite");
            var karren = Quelltext("Stadtansicht.Karren.cs");
            var abschied = karren[karren.IndexOf("private void KarrenAbschiedBewegen", StringComparison.Ordinal)..];
            Pruefe.Wahr(abschied.IndexOf("an?.Zugpunkt(", StringComparison.Ordinal) is > 0 and < 6000, "der Abschied fährt mit derselben Anfahrt");
        });

        yield return ("Marktsteuerung: Plane und Ladung bleiben bis zur Abfahrt vom Markt – auch in der Minute, in der das Verweilen um ist", LadungBeimVerweilen);
        yield return ("Marktsteuerung: Die Kölner Karte passt zu den Stellplätzen (Zufahrt, Bauplätze, Ufer); eine geänderte Karte fällt auf", KarteKoeln);
        yield return ("Marktsteuerung: Gegenprobe – eine zu enge Bahn und ein zu naher Nachbar fallen in der Raumprüfung durch", () =>
        {
            var ein = new Parkbahn(37 - 0.9f, -128, 90, [new(10.4, -6.39), new(1.0, 0), new(1.9699, -3.55), new(1.2593, 0), new(7.7477, 3.55)]); // 4,6 m kürzer als H1
            var l = Wegbogen.Gespann(Hand);
            l.Setzen(ein.Start.X, ein.Start.Y, 0, 1);
            var m = Marktparkraum.Fahren(l, Hand, ein, MarktparkTests.Sperren);
            Pruefe.Wahr(m.Abstand < 0.15f, $"enge Bahn: {m.Abstand:0.00} m");
            var (a, b) = (Wegbogen.Gespann(Hand), Wegbogen.Gespann(Hand));
            Marktparkplaetze.Hinstellen(a, Nord, Nord.Plaetze[1]);
            Marktparkplaetze.Hinstellen(b, Nord, Nord.Plaetze[1]);
            Pruefe.Gleich(0f, Marktparkraum.Abstand(Marktparkraum.Huellen(a, Hand), Marktparkraum.Huellen(b, Hand)), "zwei auf einem Platz");
        });
    }

    static float Abstand(float a, float b)
    {
        (Marktflaeche.Rechteck, Marktflaeche.Rechteck) Bei(float vor)
        {
            var l = Wegbogen.Gespann(Hand);
            var (zug, kurs) = new Marktanfahrt(Nord, WegA, 0).Zugpunkt(MarktparkTests.Lang(WegA) - vor - 2.635f, true, 2.635f);
            l.Setzen(zug.X, zug.Y, kurs.X, kurs.Y);
            return Marktparkraum.Huellen(l, Hand);
        }
        return Marktparkraum.Abstand(Bei(a), Bei(b));
    }

    static string Quelltext(string datei) => File.ReadAllText(Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, "..", "scripts", datei));

    static void LadungBeimVerweilen()
    {
        var sim = new Simulation(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos }, new Spielzeit(10 * 60 - Spielzeit.TagesbeginnMinute),
            Wirtschaftsdaten.AusJson(Datenpfad.OhneJahreszeiten()));
        var w = sim.Wirtschaft!;
        var mine = w.BetriebEroeffnen("Grube", Betriebsart.Mine, w.KontoEroeffnen("Spieler"));
        mine.Einlagern("Eisen", 40);
        var (verweilt, alteRegel, falsch) = (0, 0, 0);
        for (var i = 0; i < 600 && !(verweilt > 0 && mine.Karren[0].VerweiltBis is null); i++)
        {
            sim.Tick();
            if (mine.Karren[0] is not { VerweiltBis: { } bis } karren) continue;
            verweilt++;
            if (Karrenladung.KernHin(karren.Zustand, bis)) falsch++;
            if (karren.Zustand == KarrenZustand.ZumMarkt && !karren.Verweilt(sim.Zeit)) alteRegel++;
        }
        Pruefe.Wahr(verweilt >= 20, $"der Karren verweilt ({verweilt} Minuten)");
        Pruefe.Gleich(0, falsch, "wer verweilt, ist nicht mehr auf der Hinfahrt");
        Pruefe.Wahr(Karrenladung.KernHin(KarrenZustand.ZumMarkt, null) && !Karrenladung.KernHin(KarrenZustand.ZumBetrieb, null), "unterwegs zum Markt schon");
        Pruefe.Wahr(alteRegel > 0, "Gegenprobe: Nach der Uhr gerechnet, gälte er in der letzten Minute wieder als unterwegs und zeigte die leere Ladung");
    }

    static void KarteKoeln()
    {
        var json = File.ReadAllText(Datenpfad.Karte("koeln"));
        var katalog = Gebaeudekatalog.AusDatei(Stadtkarte.KatalogZu(Datenpfad.Karte("koeln")));
        Pruefe.Gleich("", Pruefen(json), "die Karte im Spiel");
        // Gegenproben: Markt verschoben, Bauplatz näher am Ufer, Rhein breiter
        Pruefe.Wahr(Pruefen(Anders(j => j["gebaeude"]!.AsArray().First(g => (string?)g!["name"] == "Alter Markt")!["punkt"]![1] = -112)).Contains("Zufahrt"), "Markt 2 m weiter nördlich");
        Pruefe.Wahr(Pruefen(ohneWeg: true, text: Anders(j => { foreach (var p in Zone(j, "M17")["flaeche"]!.AsArray()) p![1] = (int)p[1]! - 2; })).Contains("M17"), "Bauplatz 2 m weiter nördlich");
        Pruefe.Wahr(Pruefen(ohneWeg: true, text: Anders(j => { foreach (var p in j["wasser"]![0]!["linie"]!.AsArray()) p![2] = (int)p[2]! + 8; })).Contains("Rhein"), "Rhein 4 m breiter je Seite");

        string Anders(Action<JsonNode> tu) { var j = JsonNode.Parse(json)!; tu(j); return j.ToJsonString(); }
        static JsonNode Zone(JsonNode j, string name) => j["bauzonen"]!.AsArray().First(z => (string?)z!["kennung"] == name)!;

        string Pruefen(string text, bool ohneWeg = false)
        {
            var karte = Stadtkarte.AusJson(text, katalog);
            var fehler = new List<string>();
            if (!ohneWeg)
            {
                var (sim, _) = Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos }, Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft()),
                    new NeuePartie(Rivalen: 1), karte: karte);
                var w = sim.Wirtschaft!;
                var hof = w.FreieLiegenschaften.First(l => l.Name == "Bauernhof an der Mühle");
                var b = w.BetriebEroeffnen(hof.Name, hof.Art, w.KontoEroeffnen("Haus Probe", startvermoegen: 100000), "");
                var weg = (w.Karrenverlauf(b) ?? []).Select(p => new Vector2((float)p.X, (float)p.Z)).ToArray();
                if (Marktparkplaetze.Zufahrt(weg, Hand) != Nord) fehler.Add($"Zufahrt: Der Weg endet bei {(weg.Length > 0 ? weg[^1] : null)}, die Tabelle erwartet {Nord.Ende}");
                // Dieselbe Straße wie in den Prüfungen der Bahnen: auf den letzten 40 m höchstens 0,6 m daneben
                else
                    for (var vor = 0f; vor <= 40; vor += 1)
                    {
                        var (hier, dort) = (Vor(weg, vor), Vor(MarktparkTests.Weg, vor));
                        if (Vector2.Distance(hier, dort) > 0.6f) { fehler.Add($"Zufahrt: {vor:0} m vor dem Ende {hier} statt {dort}"); break; }
                    }
            }
            // Bauplätze: Was die Karte um den Platz als Bauplatz hat, steht in den Prüfungen der Bahnen im Weg
            foreach (var z in karte.Bauzonen)
                for (var x = 24.5f; x < 58; x++)
                    for (var y = -141.5f; y < -86; y++)
                        if (Drin(z.Flaeche.Select(p => new Vector2((float)p[0], (float)p[1])).ToArray(), x, y)
                            && !MarktparkTests.Sperren.Any(s => s.Name == "Bauzone " + z.Kennung && s.Flaeche.Abstand(x, y) <= 0.01f))
                        {
                            fehler.Add($"Bauplatz {z.Kennung} bei {x}/{y} fehlt in den Prüfungen");
                            (x, y) = (99, 99);
                        }
            // Ufer: Die Prüfungen sperren ab x = 58
            foreach (var fluss in karte.Wasser.Where(f => f.Linie.Count > 1))
                for (var i = 1; i < fluss.Linie.Count; i++)
                    for (var t = 0f; t <= 1; t += 0.02f)
                    {
                        var (p, q) = (fluss.Linie[i - 1], fluss.Linie[i]);
                        var (x, y) = (p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t);
                        double Breite(IReadOnlyList<double> o) => o.Count > 2 ? o[2] : fluss.Breite;
                        if (y is > -130 and < -90 && x - (Breite(p) + (Breite(q) - Breite(p)) * t) / 2 < 58) { fehler.Add($"{fluss.Name} reicht bei {y:0} bis unter x = 58"); (i, t) = (999, 9); }
                    }
            return string.Join("; ", fehler);
        }
        static Vector2 Vor(Vector2[] w, float vor) { var l = MarktparkTests.Lang(w); return Karrenblende.Verlaengert(w, l - vor, l); }
        static bool Drin(Vector2[] f, float x, float y)
        {
            var drin = false;
            for (int i = 0, j = f.Length - 1; i < f.Length; j = i++)
                if (f[i].Y > y != f[j].Y > y && x < (f[j].X - f[i].X) * (y - f[i].Y) / (f[j].Y - f[i].Y) + f[i].X) drin = !drin;
            return drin;
        }
    }
}
