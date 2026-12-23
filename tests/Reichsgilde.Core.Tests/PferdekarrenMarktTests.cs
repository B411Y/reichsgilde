using System.Numerics;
using Reichsgilde;

/// <summary>
/// Pferdekarren in der Schlange vor den Stellplätzen (<see cref="Marktsteuerung{T}"/>), gemischt mit Handkarren und über mehrere Häuser. Sie haben keinen Stellplatz: Sie halten sichtbar am
/// Abzweig, blenden dort aus und auf der Gegenspur wieder ein. Was ein Wartender tut, entscheidet wie im Spiel <see cref="Marktschlange"/>;
/// alle Wagen eines Weges teilen sich wie dort einen <see cref="Anfahrtspeicher{T}"/>.
/// </summary>
static class PferdekarrenMarktTests
{
    const string Hand = "Handkarren", Pferd = "Pferdekarren", Gross = "Großer Pferdekarren";
    const double MinutenJeSekunde = 1140.0 / 900;
    static readonly Marktzufahrt Nord = Marktparkplaetze.AlterMarktNord;
    static readonly Vector2[] Ecke = [new(-46, -175), .. MarktparkTests.Weg], Gerade = [new(37, -270), new(37, -125.5f)];

    enum Ort { Fern, Hin, Parken, Weg, Heim, Fort }

    /// <param name="fremd">Er kommt von einem anderen Betrieb; der Kern schickt ihn danach (<paramref name="ab"/>) zu einem dritten Ziel weiter, nicht heim.</param>
    sealed class Wagen(string name, string typ, Vector2[] weg, double an, double? ab = null, bool fremd = false)
    {
        public bool Fremd = fremd;
        public readonly Schlangenstand Stand = new();
        public readonly string Name = name, Typ = typ;
        public readonly Vector2[] Weg = weg;
        public readonly double An = an;
        /// <summary>Wann der Kern ihn heimschickt; unendlich: Der Spieler lässt ihn am Markt stehen.</summary>
        public double Ab = ab ?? an + 20;
        public readonly float Lang = MarktparkTests.Lang(weg);
        public Marktanfahrt Anfahrt = null!;
        public readonly Gespannlauf Lauf = Wegbogen.Gespann(typ);
        public Ort Ort;
        public float Vor = 100;
        public Parkfahrt? Fahrt;
        public double Halt;
        public float Deck = 1;
        public int Verschwunden;
        public bool Geparkt;
        /// <summary>Lage nach dem letzten Bild, wenn er da schon zu sehen war.</summary>
        public Marktparkraum.Lage? Vorher;
        public bool Sichtbar => Ort is Ort.Parken || Ort is Ort.Hin or Ort.Heim && Deck > 0;
        public Marktkern Kern(double t) => t < An ? Marktkern.Kommt : t < Ab ? Marktkern.Steht : Marktkern.Heim;
    }

    sealed class Lauf(bool eigeneMasse, params Wagen[] wagen)
    {
        readonly Marktsteuerung<Wagen> _s = new(Nord);
        readonly Anfahrtspeicher<Vector2[]> _anfahrten = new(w => w);
        /// <summary>Größter Sprung (Meter über die erlaubte Fahrt eines Bildes hinaus) und größte Drehung (Grad) zwischen zwei Bildern.</summary>
        public double Sprung, Drehung;
        public string SprungWo = "";
        public void Anfahrten() { foreach (var w in wagen) w.Anfahrt = _anfahrten.Von(w.Weg, w.Typ, w.Weg == Gerade ? 0.9f : 0f)!; }
        public double Jetzt;
        public float Enger = float.MaxValue;
        public string Wo = "";

        string Mass(Wagen w) => eigeneMasse ? w.Typ : Hand;

        void Stellen(Wagen w, bool neu)
        {
            var (hin, deichsel) = (w.Ort == Ort.Hin, (float)w.Lauf.Deichsel);
            var (zug, kurs) = w.Anfahrt.Zugpunkt(w.Lang - w.Vor + (hin ? -deichsel : deichsel), hin, deichsel);
            if (neu) w.Lauf.Setzen(zug.X, zug.Y, kurs.X, kurs.Y);
            var (kx, kz) = Karrenblende.KursAnDeichsel(kurs.X, kurs.Y, w.Lauf);
            w.Lauf.Weiter(zug.X, zug.Y, kx, kz, Gespannlauf.Schnapp);
        }

        void Kern()
        {
            Anfahrten();
            _s.KernBeginnt();
            for (var i = 0; i < wagen.Length; i++) if (!(wagen[i].Fremd && Jetzt >= wagen[i].Ab)) _s.KernMelden(wagen[i], wagen[i].Kern(Jetzt), (long)wagen[i].An, "Haus", wagen[i].Name, i, Jetzt, Marktparkplaetze.HatPlatz(wagen[i].Typ));
            _s.KernFertig(Jetzt, 20);
        }

        void Melden(Wagen w) => _s.Bild(w, w.Ort switch
        {
            Ort.Parken => new(w.Fahrt!.Phase, w.Fahrt.Platz.Nummer, false, 0, null, w.Typ, false, w.Anfahrt.Ecke),
            Ort.Hin or Ort.Heim when w.Deck > 0 => new(null, 0, w.Ort == Ort.Hin, w.Vor, w.Weg, Mass(w), w.Anfahrt.Ganz(w.Ort == Ort.Hin, w.Vor), w.Anfahrt.Ecke),
            _ => null,
        });

        public void Laden(double jetzt)
        {
            Jetzt = jetzt;
            Kern();
            foreach (var w in wagen)
            {
                (w.Ort, w.Vor) = (Ort.Hin, _s.Einreihen(w, (float)Math.Max(0, (w.An - jetzt) / MinutenJeSekunde), w.Weg, Mass(w)));
                Stellen(w, true);
                if (w.Typ != Hand) w.Anfahrt.Hinstellen(w.Lauf, w.Lang - w.Vor - (float)w.Lauf.Deichsel); // Stadtansicht.KarrenHinstellen
                Melden(w);
            }
            Messen();
        }

        /// <summary>Ein Bild der Entscheidung in der Schlange, wie Stadtansicht.KarrenBewegen bzw. KarrenSonderBewegen.</summary>
        void Schlange(Wagen w, float grenze, double sekunden)
        {
            var (deichsel, hin) = ((float)w.Lauf.Deichsel, w.Ort == Ort.Hin);
            var fahrt = new Bildfahrt(hin ? Karrenphase.Hin : Karrenphase.Halt, 1, w.Lang - w.Vor - deichsel, hin ? w.Deck : 0);
            var bild = new Fahrbild(w.Weg, w.Lang, 0, deichsel, (0, w.Lang), (0, w.Lang), (float)sekunden, 1, (float)sekunden, false, w.Lang - deichsel - grenze);
            if (w.Fremd)
            {
                switch (Marktschlange.Sonder(_s, w, w.Stand, fahrt, w.Typ, w.Vor, grenze, Jetzt < w.An, Jetzt >= w.Ab, Jetzt, 20))
                {
                    case Marktschlange.Sonderende.Uebergeben: w.Fremd = false; break;
                    case Marktschlange.Sonderende.Ausblenden:
                        var f = Marktschlange.SonderAusblenden(w.Stand, fahrt, w.Typ, bild).Fahrt;
                        w.Deck = f.Deckkraft;
                        if (f.Phase == Karrenphase.Halt) w.Ort = Ort.Fort;
                        break;
                }
                return;
            }
            if (Marktschlange.Umkehren(_s, w, w.Stand, fahrt, w.Typ, w.Anfahrt, w.Kern(Jetzt) == Marktkern.Heim, bild, deichsel, Jetzt, 20) is not { } e) return;
            if (hin && e.Fahrt.Phase != Karrenphase.Hin) w.Verschwunden++;
            w.Ort = e.Fahrt.Phase switch { Karrenphase.Hin => Ort.Hin, Karrenphase.Heim => Ort.Heim, _ => Ort.Weg };
            w.Deck = e.Fahrt.Deckkraft;
            if (w.Ort == Ort.Weg) return;
            w.Vor = w.Lang - e.Fahrt.Meter + (w.Ort == Ort.Hin ? -deichsel : deichsel);
            if (!e.Anfang) return;
            w.Vorher = null;
            Stellen(w, true);
            if (w.Ort == Ort.Hin && w.Typ != Hand) w.Anfahrt.Hinstellen(w.Lauf, e.Fahrt.Meter);
        }

        public void Schritt(double sekunden)
        {
            Jetzt += sekunden * MinutenJeSekunde;
            Kern();
            foreach (var w in wagen)
            {
                switch (w.Ort)
                {
                    case Ort.Fern when (w.An - Jetzt) / MinutenJeSekunde <= 100 && !wagen.Any(a => a.Ort == Ort.Hin && a.Vor > 86): // wie die Folgeregel und Karrenkolonne
                        w.Ort = Ort.Hin;
                        Stellen(w, true);
                        break;
                    case Ort.Hin when w.Stand.Kehrt:
                    case Ort.Weg:
                        Schlange(w, w.Vor, sekunden);
                        break;
                    case Ort.Hin:
                        var grenze = _s.Grenze(w, w.Vor, w.Weg, Mass(w));
                        for (var rest = (float)sekunden; rest > 0; rest -= 0.05f)
                        {
                            w.Vor = Math.Min(w.Vor, Math.Max(grenze, w.Vor - Math.Min(rest, 0.05f)));
                            Stellen(w, false);
                        }
                        Melden(w);
                        w.Deck = Math.Min(1, w.Deck + (float)sekunden);
                        if (w.Deck >= 1 && !Marktparkplaetze.HatPlatz(w.Typ) && w.Vor <= Marktparkplaetze.WartenVon(w.Typ) + 0.1f) w.Halt += sekunden;
                        Schlange(w, grenze, sekunden);
                        break;
                    case Ort.Parken:
                        if (w.Fahrt!.Weiter(w.Lauf, sekunden, Jetzt, w.Kern(Jetzt) == Marktkern.Heim, w.Fahrt.Phase != Parkphase.Stand || _s.DarfAusfahren(w), 20))
                            (w.Ort, w.Vor, w.Fahrt) = (Ort.Heim, Nord.HeimVor, null);
                        break;
                    case Ort.Heim:
                        w.Deck = Math.Min(1, w.Deck + (float)sekunden);
                        for (var rest = (float)sekunden; rest > 0; rest -= 0.05f)
                        {
                            w.Vor += Math.Min(rest, 0.05f);
                            Stellen(w, false);
                        }
                        if (w.Vor > 110) w.Ort = Ort.Fort;
                        break;
                }
                Melden(w);
                if (w.Ort == Ort.Hin && !w.Stand.Kehrt && Marktparkplaetze.HatPlatz(w.Typ) && w.Vor <= Marktparkplaetze.WartenVor + 0.02f && _s.Einfahren(w, w.Kern(Jetzt) == Marktkern.Heim) is { } platz)
                    (w.Ort, w.Fahrt, w.Fremd, w.Geparkt) = (Ort.Parken, Parkfahrt.Einfahren(Nord, Nord.Plaetze[platz]), false, true);
            }
            Messen();
            Springt(sekunden);
        }

        // Jede Wagenlage gegen die im Bild davor: Rangiert wird mit höchstens 2 m/s, gefahren mit 1 m/s
        void Springt(double sekunden)
        {
            foreach (var w in wagen)
            {
                if (!w.Sichtbar) { w.Vorher = null; continue; }
                var l = Marktparkraum.Von(w.Lauf);
                if (w.Vorher is { } v && (w.Ort == Ort.Parken || w.Vor < 66)) // weiter draußen setzt der Test eine gerade Straße mit einem Knick an, den es im Spiel nicht gibt
                {
                    var weit = Math.Max(Math.Sqrt((l.ZugX - v.ZugX) * (l.ZugX - v.ZugX) + (l.ZugZ - v.ZugZ) * (l.ZugZ - v.ZugZ)), Math.Sqrt((l.VorneX - v.VorneX) * (l.VorneX - v.VorneX) + (l.VorneZ - v.VorneZ) * (l.VorneZ - v.VorneZ))) - 2 * sekunden;
                    static double Grad(double ax, double az, double bx, double bz) => Math.Acos(Math.Clamp(ax * bx + az * bz, -1, 1)) * 180 / Math.PI;
                    var dreh = Math.Max(Grad(v.KursX, v.KursZ, l.KursX, l.KursZ), Math.Max(Grad(v.DeichselX, v.DeichselZ, l.DeichselX, l.DeichselZ), Grad(v.WagenX, v.WagenZ, l.WagenX, l.WagenZ)));
                    if (weit > Sprung) (Sprung, SprungWo) = (weit, $"{w.Name} {w.Typ} {w.Ort} {w.Vor:0.0} m, Minute {Jetzt:0}");
                    Drehung = Math.Max(Drehung, dreh);
                }
                w.Vorher = l;
            }
        }

        // Alle Paare nahe am Markt; weiter draußen fahren Umlandkarren wie bisher in der Wegmitte und einander entgegen. Gleiche Richtung zählt überall.
        void Messen()
        {
            var da = wagen.Where(w => w.Sichtbar).ToArray();
            for (var i = 0; i < da.Length; i++)
                for (var j = 0; j < i; j++)
                {
                    if (da[i].Ort != da[j].Ort && da.Any(w => (w == da[i] || w == da[j]) && w.Ort != Ort.Parken && w.Vor > 48)) continue;
                    var a = Marktparkraum.Abstand(Marktparkraum.Huellen(da[i].Lauf, da[i].Typ), Marktparkraum.Huellen(da[j].Lauf, da[j].Typ));
                    if (a < Enger) (Enger, Wo) = (a, $"{da[i].Name} {da[i].Typ} ({da[i].Ort} {da[i].Vor:0.0}) und {da[j].Name} {da[j].Typ} ({da[j].Ort} {da[j].Vor:0.0}), Minute {Jetzt:0}");
                }
        }

        public void Bis(double minute, double sekunden) { while (Jetzt < minute && wagen.Any(w => w.Ort != Ort.Fort)) Schritt(sekunden); }
    }

    static Wagen[] Gemischt(Vector2[] weg, Vector2[] weg2) => [new("1", Hand, weg, 300), new("2", Pferd, weg2, 300), new("3", Hand, weg2, 302), new("4", Gross, weg, 303),
        new("5", Pferd, weg, 304), new("6", Hand, weg, 306), new("7", Hand, weg2, 330)];

    static readonly (string, Vector2[], Vector2[])[] Strassen = [("um die Ecke", Ecke, Ecke), ("gerade", Gerade, Gerade), ("aus beiden Straßen", Ecke, Gerade)];

    public static IEnumerable<(string, Action)> Alle()
    {
        foreach (var (name, weg, weg2) in Strassen)
            foreach (var (bilder, tempo) in new[] { (60, 1), (30, 4), (60, 16) })
                yield return ($"Pferdekarren am Markt: Drei Pferdekarren und vier Handkarren kommen zugleich {name}, keiner berührt einen anderen, jeder hält und fährt heim (Tempo {tempo})", () =>
                {
                    var wagen = Gemischt(weg, weg2);
                    var l = new Lauf(true, wagen);
                    l.Bis(2500, (double)tempo / bilder);
                    Console.WriteLine($"PFERDEKARREN {name} {tempo}: Abstand {l.Enger:0.00} m ({l.Wo}), alle fort in Minute {l.Jetzt:0}");
                    Pruefe.Wahr(wagen.All(w => w.Ort == Ort.Fort), "nicht alle daheim: " + string.Join(", ", wagen.Select(w => $"{w.Name} {w.Ort} {w.Vor:0.0}")));
                    Pruefe.Wahr(wagen.Where(w => w.Typ != Hand).All(w => w.Halt * MinutenJeSekunde >= 19), "jeder Pferdekarren hielt sichtbar am Abzweig");
                    Pruefe.Wahr(l.Enger >= 0.15f, $"Abstand {l.Enger:0.00} m: {l.Wo}");
                    Console.WriteLine($"PFERDEKARREN {name} {tempo}: größter Sprung {l.Sprung:0.00} m ({l.SprungWo}), größte Drehung {l.Drehung:0.0} Grad je Bild");
                    Pruefe.Wahr(l.Sprung <= 0.05 && l.Drehung < 30, $"Sprung {l.Sprung:0.00} m ({l.SprungWo}), Drehung {l.Drehung:0.0} Grad");
                });

        yield return ("Pferdekarren am Markt: Gegenprobe – mit den Maßen eines Handkarrens gerechnet, führen sie ineinander", () =>
        {
            var l = new Lauf(false, Gemischt(Gerade, Gerade));
            l.Bis(1000, 0.1);
            Pruefe.Wahr(l.Enger <= 0.02f, $"die Prüfung sieht es nicht: {l.Enger:0.00} m");
        });

        yield return ("Pferdekarren am Markt: Nach dem Laden steht jeder an seiner Stelle in der Schlange", () =>
        {
            foreach (var (name, weg, weg2) in Strassen)
            {
                var wagen = Gemischt(weg, weg2).Select(w => new Wagen(w.Name, w.Typ, w.Weg, 300)).ToArray();
                var l = new Lauf(true, wagen);
                l.Laden(299);
                Pruefe.Wahr(l.Enger >= 0.15f, $"{name}: Abstand {l.Enger:0.00} m: {l.Wo}");
                l.Bis(2500, 0.1);
                Pruefe.Wahr(wagen.All(w => w.Ort == Ort.Fort) && l.Enger >= 0.15f, $"{name}: danach {l.Enger:0.00} m: {l.Wo}");
            }
        });

        yield return ("Marktschlange: Hand- und Pferdekarren eines Betriebs fahren auf demselben Weg jeder auf seiner eigenen Bahn, gleich wer zuerst fragt", () =>
        {
            foreach (var weg in new[] { Ecke, Gerade })
                foreach (var folge in new[] { new[] { Pferd, Hand, Gross }, [Hand, Gross, Pferd] })
                {
                    var speicher = new Anfahrtspeicher<Vector2[]>(w => w);
                    foreach (var fort in new[] { false, true })
                        foreach (var typ in folge)
                        {
                            var (lang, d) = (MarktparkTests.Lang(weg), (float)Wegbogen.Gespann(typ).Deichsel);
                            var linie = fort ? weg.Reverse().ToArray() : weg;
                            var (ist, soll) = (speicher.Von(linie, typ, 0, fort)!, new Marktanfahrt(Nord, weg, 0, typ));
                            for (var vor = 0f; vor < 80; vor += 0.5f)
                                foreach (var hin in new[] { true, false })
                                    Pruefe.Gleich(soll.Zugpunkt(lang - vor, hin, d), ist.Zugpunkt(lang - vor, hin, d));
                        }
                    // Der Handkarren kommt genau dort an, wo seine Einfahrt beginnt
                    var ende = speicher.Von(weg, Hand, 0)!.Zugpunkt(MarktparkTests.Lang(weg) - Marktparkplaetze.WartenVor - 2.635f, true, 2.635f).Zug;
                    var (x, z, _, _) = Marktparkplaetze.Einfahrt(Nord, Nord.Plaetze[0]).Bei(0);
                    Pruefe.Wahr(Vector2.Distance(ende, new((float)x, (float)z)) < 0.01f, $"Übergang {ende} / {x:0.00} {z:0.00}");
                }
            // Gegenprobe: auf der Bahn eines Pferdekarrens käme er weit daneben an und spränge
            var falsch = new Marktanfahrt(Nord, Ecke, 0, Gross).Zugpunkt(MarktparkTests.Lang(Ecke) - Marktparkplaetze.WartenVor - 2.635f, true, 2.635f).Zug;
            var (fx, fz, _, _) = Marktparkplaetze.Einfahrt(Nord, Nord.Plaetze[0]).Bei(0);
            Pruefe.Wahr(Vector2.Distance(falsch, new((float)fx, (float)fz)) > 1, "die Prüfung sieht es nicht");
        });

        yield return ("Marktschlange: Schickt der Kern einen Wagen aus der Schlange weiter und es gibt keinen Platz, endet seine Fahrt dort; dahinter geht es weiter", () =>
        {
            foreach (var weg in new[] { Ecke, Gerade })
                foreach (var typ in new[] { Hand, Pferd, Gross })
                    foreach (var tempo in new[] { 1, 4, 16 })
                    {
                        Wagen[] dauer = Enumerable.Range(0, 4).Select(i => new Wagen($"D{i}", Hand, weg, 300 + i, double.PositiveInfinity)).ToArray();
                        // Der Fremde ist im Kern schon weiter, bevor das Bild ihn vorn hat; dahinter ein Pferdekarren und ein Handkarren, die heim sollen
                        Wagen fremd = new("F", typ, weg, 700, 705, true), pferd = new("P", Pferd, weg, 706), hand = new("H", Hand, weg, 707);
                        var l = new Lauf(true, [.. dauer, fremd, pferd, hand]);
                        l.Bis(2000, tempo / 30.0);
                        Pruefe.Wahr(new[] { fremd, pferd, hand }.All(w => w.Ort == Ort.Fort) && dauer.All(w => w.Ort == Ort.Parken), $"{typ} {tempo}: {fremd.Ort} {pferd.Ort} {hand.Ort}");
                        Pruefe.Wahr(typ == Hand || fremd.Halt * MinutenJeSekunde >= 19, $"{typ} hielt vorn sichtbar: {fremd.Halt:0}");
                        Pruefe.Wahr(l.Enger >= 0.15f && l.Sprung <= 0.05 && l.Drehung < (tempo > 4 ? 60 : 30), $"{typ} {tempo}: {l.Enger:0.00} m {l.Wo}, Sprung {l.Sprung:0.00} {l.SprungWo}, Drehung {l.Drehung:0}");
                    }
        });

        yield return ("Marktschlange: Ist ein Platz frei, parkt auch ein weitergeschickter Handkarren von einem anderen Betrieb erst ein", () =>
        {
            Wagen fremd = new("F", Hand, Ecke, 300, 305, true);
            var l = new Lauf(true, fremd);
            l.Bis(1000, 0.1);
            Pruefe.Wahr(fremd.Geparkt && fremd.Ort == Ort.Fort, $"{fremd.Geparkt} {fremd.Ort}");
        });

        yield return ("Marktschlange: Ein Pferdekarren, den der Spieler stehen lässt, kommt wieder zum Vorschein, sobald keiner mehr durch will, und bleibt dann stehen", () =>
        {
            foreach (var weg in new[] { Ecke, Gerade })
                foreach (var typ in new[] { Pferd, Gross })
                {
                    Wagen pferd = new("1", typ, weg, 300, double.PositiveInfinity), hand = new("2", Hand, weg, 600), zweiter = new("3", Pferd, weg, 640);
                    var l = new Lauf(true, pferd, hand, zweiter);
                    l.Bis(1200, 0.1);
                    Pruefe.Wahr(hand.Ort == Ort.Fort && zweiter.Ort == Ort.Fort, $"{hand.Ort} {zweiter.Ort}");
                    Pruefe.Wahr(pferd.Ort == Ort.Hin && pferd.Deck >= 1 && Math.Abs(pferd.Vor - Marktparkplaetze.WartenVon(typ)) < 0.05f, $"er steht wieder vorn: {pferd.Ort} {pferd.Vor:0.0} {pferd.Deck}");
                    Pruefe.Wahr(pferd.Verschwunden <= 2, $"er blinkt nicht: {pferd.Verschwunden}");
                    pferd.Ab = 1200;
                    l.Bis(1600, 0.1);
                    Pruefe.Wahr(pferd.Ort == Ort.Fort && l.Enger >= 0.15f, $"{pferd.Ort}, {l.Enger:0.00} m {l.Wo}");
                }
        });

        yield return ("Marktschlange: Um die Ecke erscheint ein heimfahrender Pferdekarren gleich neben der Schlange und fährt frei an ihr vorbei", () =>
        {
            static Gespannlauf Stehend(string typ, float vor)
            {
                var (l, lang) = (Wegbogen.Gespann(typ), MarktparkTests.Lang(Ecke));
                new Marktanfahrt(Nord, Ecke, 0, typ).Hinstellen(l, lang - vor - (float)l.Deichsel);
                return l;
            }
            foreach (var typ in new[] { Pferd, Gross })
                foreach (var wartend in new[] { Hand, Pferd, Gross })
                {
                    var enger = float.MaxValue;
                    for (var vor = Marktparkplaetze.VorfeldVon(wartend); vor <= Marktsteuerung<Wagen>.NebenBis(typ, wartend); vor += 1)
                    {
                        var (l, w, lang, an) = (Wegbogen.Gespann(typ), Stehend(wartend, vor), MarktparkTests.Lang(Ecke), new Marktanfahrt(Nord, Ecke, 0, typ));
                        for (var v = Marktsteuerung<Wagen>.NebenAb(typ); v < 64; v += 0.05f)
                        {
                            var (zug, kurs) = an.Zugpunkt(lang - v + (float)l.Deichsel, false, (float)l.Deichsel);
                            if (!l.Bereit) l.Setzen(zug.X, zug.Y, kurs.X, kurs.Y);
                            var (kx, kz) = Karrenblende.KursAnDeichsel(kurs.X, kurs.Y, l);
                            l.Weiter(zug.X, zug.Y, kx, kz, Gespannlauf.Schnapp);
                            enger = Math.Min(enger, Marktparkraum.Abstand(Marktparkraum.Huellen(l, typ), Marktparkraum.Huellen(w, wartend)));
                        }
                    }
                    if (enger < float.MaxValue) Console.WriteLine($"MARKTSCHLANGE {typ} heim neben {wartend}: {enger:0.00} m");
                    Pruefe.Wahr(enger >= 0.15f, $"{typ} neben {wartend}: {enger:0.00} m");
                }
            // Drei Handkarren warten: Er erscheint neben ihnen, nicht erst hinter dem letzten
            var s = new Marktsteuerung<Wagen>(Nord);
            for (var i = 0; i < 3; i++) s.Bild(new("H" + i, Hand, Ecke, 0), new(null, 0, true, 21 + 7.4f * i, Ecke));
            Pruefe.Gleich(44f, s.HeimPlatz(new("P", Pferd, Ecke, 0), Pferd, true));
            // Wo immer er erscheint, steht er frei: neben keinem Haus und keinem Wartenden
            foreach (var typ in new[] { Pferd, Gross })
                foreach (var wartend in new[] { Hand, Pferd, Gross })
                    foreach (var vor in new[] { Marktparkplaetze.WartenVon(wartend), Marktparkplaetze.VorfeldVon(wartend), 40f, 45f, 50f, 55f })
                    {
                        var st = new Marktsteuerung<Wagen>(Nord);
                        st.Bild(new("W", wartend, Ecke, 0), new(null, 0, true, vor, Ecke, wartend));
                        var (v, l) = (st.HeimPlatz(new("X", typ, Ecke, 0), typ, true), Wegbogen.Gespann(typ));
                        if (float.IsInfinity(v)) { Pruefe.Wahr(vor >= 37 && !st.KehreFrei(new("X", typ, Ecke, 0), v, typ), $"{typ} wartet, {wartend} bei {vor}"); continue; }
                        var (zug, kurs) = new Marktanfahrt(Nord, Ecke, 0, typ).Zugpunkt(MarktparkTests.Lang(Ecke) - v + (float)l.Deichsel, false, (float)l.Deichsel);
                        l.Setzen(zug.X, zug.Y, kurs.X, kurs.Y);
                        var frei = Marktparkraum.Abstand(Marktparkraum.Huellen(l, typ), MarktparkTests.Sperren, 9f);
                        var wagen = Marktparkraum.Abstand(Marktparkraum.Huellen(l, typ), Marktparkraum.Huellen(Stehend(wartend, vor), wartend));
                        Pruefe.Wahr(frei.Item1 >= 0.15f && wagen >= 0.15f, $"{typ} erscheint bei {v:0.0} m, {wartend} wartet bei {vor:0.0}: Haus {frei}, Wagen {wagen:0.00}");
                    }
        });

        yield return ("Marktanfahrt: Beim Vorspulen mit wenigen Bildern steht jedes Gespann vorn so wie bei langsamer Fahrt und nicht schräg in der Ausfahrt", () =>
        {
            foreach (var typ in new[] { Hand, Pferd, Gross })
                foreach (var schritt in new[] { 0.7f, 1.4f, 3f })
                {
                    var (a, fein, grob, d) = (new Marktanfahrt(Nord, Ecke, 0, typ), Wegbogen.Gespann(typ), Wegbogen.Gespann(typ), (float)Wegbogen.Gespann(typ).Deichsel);
                    var (von, bis) = (MarktparkTests.Lang(Ecke) - 40f, MarktparkTests.Lang(Ecke) - Marktparkplaetze.WartenVon(typ) - d);
                    foreach (var l in new[] { fein, grob }) a.Hinstellen(l, von);
                    for (var m = von; m < bis; m += 0.05f) Zu(fein, Math.Min(m + 0.05f, bis));
                    for (var m = von; m < bis; m += schritt)
                    {
                        Pruefe.Wahr(a.Ziehen(grob, m, Math.Min(m + schritt, bis), true) || bis - m < 0.3f, "in kleinen Schritten");
                        Zu(grob, Math.Min(m + schritt, bis));
                    }
                    var (x, y) = (Marktparkraum.Von(fein), Marktparkraum.Von(grob));
                    var weg = Math.Max(Math.Abs(x.VorneX - y.VorneX), Math.Abs(x.VorneZ - y.VorneZ));
                    Pruefe.Wahr(weg < 0.05 && Math.Abs(x.DeichselX - y.DeichselX) < 0.02 && Math.Abs(x.WagenX - y.WagenX) < 0.02, $"{typ}, {schritt} m je Bild: {weg:0.00} m daneben, Deichsel {x.DeichselX:0.00} statt {y.DeichselX:0.00}");
                    void Zu(Gespannlauf l, float m)
                    {
                        var (zug, kurs) = a.Zugpunkt(m, true, d);
                        var (kx, kz) = Karrenblende.KursAnDeichsel(kurs.X, kurs.Y, l);
                        l.Weiter(zug.X, zug.Y, kx, kz, Gespannlauf.Schnapp);
                    }
                }
        });
        yield return ("Marktschlange: Drei Große hintereinander fahren alle heim, auch wenn der Heimfahrende erst auf das Aufrücken warten muss", () =>
        {
            foreach (var weg in new[] { Ecke, Gerade })
            {
                var l = new Lauf(true, new Wagen("1", Gross, weg, 300, 340), new Wagen("2", Gross, weg, 302, 342), new Wagen("3", Gross, weg, 304, 344));
                l.Laden(280);
                l.Bis(900, 0.1);
                Pruefe.Wahr(l.Jetzt < 800 && l.Enger >= 0.15f && l.Sprung < 0.05, $"fertig {l.Jetzt:0}, Abstand {l.Enger:0.00} {l.Wo}, Sprung {l.Sprung:0.00} {l.SprungWo}");
            }
        });
        yield return ("Pferdekarren am Markt: Lässt der Spieler ihn stehen, bleibt er sichtbar, bis ein anderer durch will; der kommt dann auf seinen Platz", () =>
        {
            foreach (var weg in new[] { Ecke, Gerade })
            {
                Wagen pferd = new("1", Pferd, weg, 300, double.PositiveInfinity), hand = new("2", Hand, weg, 600), zweiter = new("3", Gross, weg, 610, double.PositiveInfinity);
                var l = new Lauf(true, pferd, hand, zweiter);
                l.Bis(500, 0.1);
                Pruefe.Wahr(pferd.Ort == Ort.Hin && pferd.Vor <= 2.6f, $"er steht noch da: {pferd.Ort} {pferd.Vor:0.0}");
                l.Bis(1000, 0.1);
                Pruefe.Wahr(hand.Ort == Ort.Fort && zweiter.Halt * MinutenJeSekunde >= 19, $"{pferd.Ort} {hand.Ort} {zweiter.Ort} {zweiter.Vor:0.0}");
                // Um die Ecke braucht der Große die ganze Straße und macht darum auch dem Ausparkenden Platz, danach kommt der Erste zurück; auf der geraden Straße bleibt der Große stehen.
                // Vorn ist nur Platz für einen, der andere wartet verborgen
                Pruefe.Gleich(weg == Ecke ? (Ort.Hin, Ort.Weg) : (Ort.Weg, Ort.Hin), (pferd.Ort, zweiter.Ort));
                Pruefe.Wahr(pferd.Verschwunden + zweiter.Verschwunden <= 2, "sie wechseln sich nicht dauernd ab");
                pferd.Ab = zweiter.Ab = 1000;
                l.Bis(1500, 0.1);
                Pruefe.Wahr(pferd.Ort == Ort.Fort && zweiter.Ort == Ort.Fort, $"beide daheim: {pferd.Ort} {zweiter.Ort}");
                Pruefe.Wahr(l.Enger >= 0.15f, $"Abstand {l.Enger:0.00} m: {l.Wo}");
            }
        });
    }
}
