using System.Numerics;
using Reichsgilde;

/// <summary>
/// Pferdekarren in der Schlange vor den Stellplätzen (<see cref="Marktsteuerung{T}"/>), gemischt mit Handkarren und über mehrere Häuser. Sie haben keinen Stellplatz: Sie halten sichtbar am
/// Abzweig, blenden dort aus und auf der Gegenspur wieder ein. Der Ablauf ist derselbe wie in <c>Stadtansicht.KarrenUmkehren</c>.
/// </summary>
static class PferdekarrenMarktTests
{
    const string Hand = "Handkarren", Pferd = "Pferdekarren", Gross = "Großer Pferdekarren";
    const double MinutenJeSekunde = 1140.0 / 900;
    static readonly Marktzufahrt Nord = Marktparkplaetze.AlterMarktNord;
    static readonly Vector2[] Ecke = [new(-46, -175), .. MarktparkTests.Weg], Gerade = [new(37, -270), new(37, -125.5f)];

    enum Ort { Fern, Hin, Parken, Weg, Heim, Fort }

    sealed class Wagen(string name, string typ, Vector2[] weg, double an, double? ab = null)
    {
        public readonly string Name = name, Typ = typ;
        public readonly Vector2[] Weg = weg;
        public readonly double An = an;
        /// <summary>Wann der Kern ihn heimschickt; unendlich: Der Spieler lässt ihn am Markt stehen.</summary>
        public double Ab = ab ?? an + 20;
        public readonly float Lang = MarktparkTests.Lang(weg);
        public readonly Marktanfahrt Anfahrt = new(Nord, weg, weg == Gerade ? 0.9f : 0f, typ);
        public readonly Gespannlauf Lauf = Wegbogen.Gespann(typ);
        public Ort Ort;
        public float Vor = 100;
        public Parkfahrt? Fahrt;
        public double? Seit;
        public double Blende, Halt;
        public bool Kehrt;
        public bool Sichtbar => Ort is Ort.Hin or Ort.Parken or Ort.Heim;
        public Marktkern Kern(double t) => t < An ? Marktkern.Kommt : t < Ab ? Marktkern.Steht : Marktkern.Heim;
    }

    sealed class Lauf(bool eigeneMasse, params Wagen[] wagen)
    {
        readonly Marktsteuerung<Wagen> _s = new(Nord);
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
            _s.KernBeginnt();
            for (var i = 0; i < wagen.Length; i++) _s.KernMelden(wagen[i], wagen[i].Kern(Jetzt), (long)wagen[i].An, "Haus", wagen[i].Name, i, Jetzt, Marktparkplaetze.HatPlatz(wagen[i].Typ));
            _s.KernFertig(Jetzt, 20);
        }

        void Melden(Wagen w) => _s.Bild(w, w.Ort switch
        {
            Ort.Parken => new(w.Fahrt!.Phase, w.Fahrt.Platz.Nummer, false, 0, null),
            Ort.Hin or Ort.Heim => new(null, 0, w.Ort == Ort.Hin, w.Vor, w.Weg, Mass(w), w.Anfahrt.Ausholen),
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

        void Heim(Wagen w, float mindestens)
        {
            var ort = _s.HeimPlatz(w, Mass(w), w.Anfahrt.Ausholen, mindestens);
            if (!_s.KehreFrei(w, ort, Mass(w))) return;
            (w.Ort, w.Vor, w.Kehrt) = (Ort.Heim, ort, false);
            Stellen(w, true);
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
                    case Ort.Hin when w.Kehrt:
                        w.Blende -= sekunden;
                        if (w.Blende <= 0) w.Ort = Ort.Weg;
                        break;
                    case Ort.Weg:
                        if (w.Kern(Jetzt) == Marktkern.Heim) Heim(w, w.Vor);
                        break;
                    case Ort.Hin:
                        var grenze = _s.Grenze(w, w.Vor, w.Weg, Mass(w));
                        for (var rest = (float)sekunden; rest > 0; rest -= 0.05f)
                        {
                            w.Vor = Math.Min(w.Vor, Math.Max(grenze, w.Vor - Math.Min(rest, 0.05f)));
                            Stellen(w, false);
                        }
                        Melden(w);
                        w.Seit = !Marktparkplaetze.HatPlatz(w.Typ) && w.Vor <= Marktparkplaetze.WartenVon(Mass(w)) + 0.1f ? w.Seit ?? Jetzt : null;
                        if (w.Seit is not null) w.Halt += sekunden;
                        if (w.Vor <= grenze + 0.05f && _s.KehrtUm(w) || w.Seit is { } seit && _s.MachtFrei(w, Mass(w), seit, Jetzt, 20)) (w.Kehrt, w.Blende) = (true, 1);
                        break;
                    case Ort.Parken:
                        if (w.Fahrt!.Weiter(w.Lauf, sekunden, Jetzt, w.Kern(Jetzt) == Marktkern.Heim, w.Fahrt.Phase != Parkphase.Stand || _s.DarfAusfahren(w), 20))
                            (w.Ort, w.Vor, w.Fahrt) = (Ort.Heim, Nord.HeimVor, null);
                        break;
                    case Ort.Heim:
                        for (var rest = (float)sekunden; rest > 0; rest -= 0.05f)
                        {
                            w.Vor += Math.Min(rest, 0.05f);
                            Stellen(w, false);
                        }
                        if (w.Vor > 110) w.Ort = Ort.Fort;
                        break;
                }
                Melden(w);
                if (w.Ort == Ort.Hin && !w.Kehrt && Marktparkplaetze.HatPlatz(w.Typ) && w.Vor <= Marktparkplaetze.WartenVor + 0.02f && _s.Einfahren(w, w.Kern(Jetzt) == Marktkern.Heim) is { } platz)
                    (w.Ort, w.Fahrt) = (Ort.Parken, Parkfahrt.Einfahren(Nord, Nord.Plaetze[platz]));
            }
            Messen();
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

        yield return ("Pferdekarren am Markt: Lässt der Spieler ihn stehen, bleibt er sichtbar, bis ein anderer durch will; der kommt dann auf seinen Platz", () =>
        {
            foreach (var weg in new[] { Ecke, Gerade })
            {
                Wagen pferd = new("1", Pferd, weg, 300, double.PositiveInfinity), hand = new("2", Hand, weg, 600), zweiter = new("3", Gross, weg, 610, double.PositiveInfinity);
                var l = new Lauf(true, pferd, hand, zweiter);
                l.Bis(500, 0.1);
                Pruefe.Wahr(pferd.Ort == Ort.Hin && pferd.Vor <= 2.6f, $"er steht noch da: {pferd.Ort} {pferd.Vor:0.0}");
                l.Bis(1000, 0.1);
                Pruefe.Wahr(pferd.Ort == Ort.Weg && hand.Ort == Ort.Fort && zweiter.Halt * MinutenJeSekunde >= 19 && zweiter.Vor <= 5.1f, $"{pferd.Ort} {hand.Ort} {zweiter.Ort} {zweiter.Vor:0.0}");
                // Um die Ecke braucht der Große die ganze Straße und macht darum auch dem Ausparkenden Platz; auf der geraden Straße kommt der an ihm vorbei
                Pruefe.Gleich(weg == Ecke ? Ort.Weg : Ort.Hin, zweiter.Ort);
                pferd.Ab = zweiter.Ab = 1000;
                l.Bis(1500, 0.1);
                Pruefe.Wahr(pferd.Ort == Ort.Fort && zweiter.Ort == Ort.Fort, $"beide daheim: {pferd.Ort} {zweiter.Ort}");
                Pruefe.Wahr(l.Enger >= 0.15f, $"Abstand {l.Enger:0.00} m: {l.Wo}");
            }
        });
    }
}
