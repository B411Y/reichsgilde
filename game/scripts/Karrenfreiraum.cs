using V = System.Numerics.Vector2;
using R = Reichsgilde.Marktflaeche.Rechteck;

namespace Reichsgilde;

/// <summary>Freiraum für das ganze Marktgespann. Alle Angaben in der X/Z-Ebene in Metern.</summary>
internal sealed class Karrenfreiraum
{
    internal readonly record struct Pose(V Mitte, float Winkel, float Knick)
    {
        public V Vor => new(MathF.Cos(Winkel), MathF.Sin(Winkel));
        public V Wagen => new(MathF.Cos(Winkel + Knick), MathF.Sin(Winkel + Knick));
    }

    private readonly float _hinten, _vorn, _breite, _zugbreite, _radstand, _kopf;
    private Pose? _bild;
    internal Pose? Bild => _bild;
    internal float Laenge => _kopf + _radstand + _hinten;

    internal Karrenfreiraum(Gespannlauf lauf)
    {
        bool gross = lauf.Radstand > 0, hand = lauf.Deichsel < 3;
        _radstand = (float)lauf.Radstand;
        _hinten = hand ? 0.88f : gross ? 1.22f : 1.75f;
        _vorn = hand ? 0.88f : gross ? 2.9f : 1.75f;
        _breite = hand ? 1.6f : gross ? 2.4f : 2.2f;
        _zugbreite = hand ? 0.8f : gross ? 2.4f : 1.2f;
        _kopf = (float)lauf.Deichsel + (hand ? 0.3f : 0.81f);
    }

    private V MitteAbAchse(Pose p) => (p.Vor * _kopf - p.Wagen * (_hinten + _radstand)) / 2;
    internal V Achse(Pose p) => p.Mitte - MitteAbAchse(p);
    internal Pose Soll(Gespannlauf lauf)
    {
        var (qx, qz) = lauf.Wendeversatz();
        var p = new Pose(default, (float)Math.Atan2(lauf.DeichselZ, lauf.DeichselX), (float)lauf.WagenKnick);
        return p with { Mitte = new V((float)(lauf.VorneX + qx), (float)(lauf.VorneZ + qz)) + MitteAbAchse(p) };
    }

    internal (R Wagen, R Zug) Umrisse(Pose p)
    {
        var achse = Achse(p);
        var w = achse + p.Wagen * ((_vorn - _hinten) / 2 - _radstand);
        var z = achse + p.Vor * (_kopf / 2);
        return (new(w.X, w.Y, p.Wagen.X, p.Wagen.Y, (_vorn + _hinten) / 2, _breite / 2),
                new(z.X, z.Y, p.Vor.X, p.Vor.Y, _kopf / 2, _zugbreite / 2));
    }

    // Auf jeder Trennachse ist die verbotene Verschiebung ein Intervall. Nur wo sich
    // alle vier Intervalle überdecken, stoßen die beiden gedrehten Rechtecke zusammen.
    private readonly record struct Sperre(V Mitte, V A, V B, float Au, float Av, float Bu, float Bv)
    {
        public static Sperre Aus(R a, R b, float luft = 0.14f)
        {
            var c = Math.Abs(a.Ux * b.Ux + a.Uz * b.Uz);
            var s = Math.Abs(a.Ux * b.Uz - a.Uz * b.Ux);

            return new(new(b.X - a.X, b.Z - a.Z), new(a.Ux, a.Uz), new(b.Ux, b.Uz),
                a.HalbU + c * b.HalbU + s * b.HalbV + luft, a.HalbV + s * b.HalbU + c * b.HalbV + luft,
                b.HalbU + c * a.HalbU + s * a.HalbV + luft, b.HalbV + s * a.HalbU + c * a.HalbV + luft);
        }

        public bool Trifft(V ort)
        {
            var d = Mitte - ort;
            return Math.Abs(V.Dot(d, A)) < Au && Math.Abs(V.Dot(d, Quer(A))) < Av &&
                   Math.Abs(V.Dot(d, B)) < Bu && Math.Abs(V.Dot(d, Quer(B))) < Bv;
        }

        public float Ende(V richtung)
        {
            float ende = float.PositiveInfinity;
            void Achse(V achse, float halb, V mitte)
            {
                var tempo = V.Dot(richtung, achse);
                if (Math.Abs(tempo) > 1e-6f)
                    ende = Math.Min(ende, (V.Dot(mitte, achse) + MathF.CopySign(halb, tempo)) / tempo);
            }
            Achse(A, Au, Mitte);
            Achse(Quer(A), Av, Mitte);
            Achse(B, Bu, Mitte);
            Achse(Quer(B), Bv, Mitte);
            return ende;
        }
    }

    private static V Quer(V v) => new(-v.Y, v.X);

    // Beide Teile immer zusammen verschieben. Auch die nächste Hauskante und die Stände
    // prüfen, bevor die kürzeste freie Verschiebung übernommen wird.
    private readonly List<Sperre> _sperren = new();
    private bool Frei(ref Pose pose, IReadOnlyList<R> umfeld, float grenze)
    {
        var (wagen, zug) = Umrisse(pose);
        _sperren.Clear();
        bool frei = true;
        for (int i = 0; i < umfeld.Count; i++)
        {
            var b = umfeld[i];
            if (Math.Abs(b.X - pose.Mitte.X) > b.HalbU + b.HalbV + 5.5f + grenze ||
                Math.Abs(b.Z - pose.Mitte.Y) > b.HalbU + b.HalbV + 5.5f + grenze) continue;
            if (b.Abstand(pose.Mitte.X, pose.Mitte.Y) > 5.5f + grenze) continue;
            var w = Sperre.Aus(wagen, b);
            var z = Sperre.Aus(zug, b);
            if (w.Trifft(default) || z.Trifft(default)) frei = false;
            _sperren.Add(w);
            _sperren.Add(z);
        }
        if (frei) return true;
        var best = grenze;
        var versatz = V.Zero;
        foreach (var richtung in Richtungen)
        {
            float d = 0;
            while (d < best)
            {
                var ort = richtung * d;
                float weiter = d;
                foreach (var s in _sperren)
                    if (s.Trifft(ort)) weiter = Math.Max(weiter, s.Ende(richtung) + 0.001f);
                if (weiter <= d) { best = d; versatz = ort; break; }
                d = weiter;
            }
        }
        pose = pose with { Mitte = pose.Mitte + versatz };
        return best < grenze;
    }

    private static readonly V[] Richtungen = Enumerable.Range(0, 32)
        .Select(i => new V(MathF.Cos(i * MathF.Tau / 32), MathF.Sin(i * MathF.Tau / 32))).ToArray();

    private static readonly float[] Lenkungen = { 0.68f, 0, -0.68f };
    private static readonly float[] Starr = { 0 };
    private static readonly int[] Drehsinn = { -1, 1 };


    private bool Beruehrt(Pose p, Karrenfreiraum k, Pose dort, float luft = 0.05f)
    {
        if (V.DistanceSquared(p.Mitte, dort.Mitte) > 121) return false;
        var (a, b) = Umrisse(p);
        var (c, d) = k.Umrisse(dort);
        return Sperre.Aus(a, c, luft).Trifft(default) || Sperre.Aus(a, d, luft).Trifft(default) ||
               Sperre.Aus(b, c, luft).Trifft(default) || Sperre.Aus(b, d, luft).Trifft(default);
    }

    private static float Drehung(float von, float nach) => MathF.IEEERemainder(nach - von, MathF.Tau);
    private static float Aufwand(Pose a, Pose b) =>
        Math.Max(V.Distance(a.Mitte, b.Mitte), Math.Max(Math.Abs(Drehung(a.Winkel, b.Winkel)) * 3, Math.Abs(a.Knick - b.Knick) * 3));
    private static Pose Zwischen(Pose a, Pose b, float t) =>
        t >= 1 ? b : new(V.Lerp(a.Mitte, b.Mitte, t), a.Winkel + Drehung(a.Winkel, b.Winkel) * t, a.Knick + (b.Knick - a.Knick) * t);

    private readonly List<(float Meter, Pose Ort)> _hin = new(), _heimweg = new();
    private float _stand;
    private bool _zurueck, _kurz;
    internal Pose Hof => _hin[0].Ort;
    internal Pose Halt => _hin[^1].Ort;
    internal void HofBelegen(List<R> park)
    {
        var (wagen, zug) = Umrisse(Hof);
        foreach (var b in new[] { wagen, zug })
            park.Add(b with { HalbU = b.HalbU + 0.35f, HalbV = b.HalbV + 0.35f });
    }

    // Die kurze Reihe reicht hinter den Weganfang. Für die Folgeregel ihre
    // ganze Länge mitzählen, auch wenn der letzte Wagen noch vor Meter null ist.
    internal float Fahrstelle(float anteil, float wunsch, float laenge, float rueckstand, float wende,
        bool hin, string typ, IEnumerable<(string Typ, float Meter)> voraus, float schritt, bool setzen)
    {
        var d = _kurz ? anteil * laenge - rueckstand : wunsch;
        float ziel = Karrenabstand.KarrenFolgen(d, hin, typ, voraus);
        var von = _kurz ? -rueckstand : 0;
        var bis = _kurz ? laenge - rueckstand : laenge - rueckstand - wende;
        ziel = Math.Clamp(ziel, von, bis);
        Meter = setzen || Math.Abs(ziel - Meter) <= schritt ? ziel : Meter + MathF.CopySign(schritt, ziel - Meter);
        if (Meter >= bis - 0.001f) return 1;
        return Math.Clamp((Meter - von) / (bis - von), 0, 1);
    }

    internal float Meter { get; private set; }

    private float Ende => _hin[^1].Meter;

    // Die ganze Zufahrt einschließlich der Kurven abtasten. Der Hofplatz und
    // der Markthalt sind für beide Fahrtrichtungen jeweils dieselbe Pose.
    internal void Planen(V[] weg, float spur, V hofAchse, V hof, float wende, float rueckstand, float reihe,
        IReadOnlyList<R> umfeld, IReadOnlyList<R> hofreihe)
    {
        _hin.Clear();
        _heimweg.Clear();
        var meter = new float[weg.Length];
        for (int j = 1; j < weg.Length; j++) meter[j] = meter[j - 1] + V.Distance(weg[j - 1], weg[j]);
        var laenge = meter[^1];
        var kurz = _kurz = laenge < Math.Max(40, reihe + wende + 12);
        var ab = 0;
        if (kurz)
        {
            // Der Zubringer biegt am Hof oft um 180° ab. Fehlt selbst für
            // die Reihe der Platz, auf der Zufahrtsgasse hintereinander halten.
            ab = weg.Length - 2;
            while (ab > 0 && V.DistanceSquared(weg[^1], weg[ab]) < 1e-8f) ab--;
            var richtung = V.Normalize(weg[^1] - weg[ab]);
            while (ab > 0 && V.Dot(richtung, V.Normalize(weg[ab] - weg[ab - 1])) > 0.96f) ab--;
        }
        V Punkt(float d)
        {
            int i = Array.BinarySearch(meter, d);
            if (i < 0) i = ~i;
            i = Math.Clamp(i, ab + 1, weg.Length - 1);
            return V.Lerp(weg[i - 1], weg[i], (d - meter[i - 1]) / Math.Max(0.00001f, meter[i] - meter[i - 1]));
        }
        var vorn = (_kopf - _radstand - _hinten) / 2;
        var bis = laenge - wende - rueckstand + vorn;
        if (!kurz && rueckstand > 0)
        {
            var davor = laenge - wende + vorn;
            float schritt = rueckstand / Math.Max(1, MathF.Round(rueckstand / (Laenge + 0.8f)));
            for (float rest = rueckstand; rest > 0.1f; rest -= schritt)
            {
                bis = davor - schritt;
                while (bis > 1 && V.Distance(Strasse(bis, spur).Mitte, Strasse(davor, spur).Mitte) < schritt - 0.05f) bis -= 0.2f;
                davor = bis;
            }
        }
        var start = kurz ? Math.Min(meter[ab] + vorn, laenge - wende + vorn - 3) - rueckstand : 0;
        var anlauf = Laenge + 2.5f;
        Pose Strasse(float d, float seite)
        {
            var a = Punkt(d - Laenge / 2);
            var b = Punkt(d + Laenge / 2);
            var v = V.DistanceSquared(b, a) > 1e-8f ? V.Normalize(b - a) : hofAchse;
            return new((a + b) / 2 + Quer(v) * seite, MathF.Atan2(v.Y, v.X), 0);
        }
        if (V.Dot(hofAchse, Punkt(18) - weg[0]) < -1) hofAchse = -hofAchse;
        var parken = new Pose(hof + hofAchse * vorn, MathF.Atan2(hofAchse.Y, hofAchse.X), 0);
        var ausfahrt = parken with { Mitte = parken.Mitte + hofAchse * anlauf };
        var einmuendung = anlauf + 6;
        while (einmuendung < bis - 1 && V.Distance(Punkt(einmuendung), weg[0]) < anlauf + 5) einmuendung += 1;
        var strasse = Strasse(einmuendung, spur);
        Pose Lage(float d)
        {
            if (kurz || d >= einmuendung) return Strasse(d, spur);
            if (d < anlauf) return Zwischen(parken, ausfahrt, d / anlauf);
            var t = (d - anlauf) / (einmuendung - anlauf);
            var p = Zwischen(ausfahrt, strasse, t);
            // Beim Queren der Hofreihe das Heck vor allen wartenden Zugtieren halten.
            float vor = V.Dot(p.Mitte - parken.Mitte, hofAchse);
            if (vor < anlauf && t < 0.9f)
                p = p with { Mitte = p.Mitte + hofAchse * (anlauf - vor) * Math.Min(1, (0.9f - t) * 4) };
            return p;
        }
        var strecke = new List<Pose>();
        var anzahl = Math.Max(1, (int)Math.Ceiling((bis - start) / (kurz ? 0.08f : 0.4f)));
        for (int j = 0; j <= anzahl; j++)
        {
            var d = start + (bis - start) * j / anzahl;
            var p = Lage(d);
            if (kurz || laenge - d < 36 && d > anlauf + 6) Frei(ref p, umfeld, 6);
            if (!kurz && d < einmuendung + 1) Frei(ref p, hofreihe, 10);
            strecke.Add(p);
            Anhaengen(_hin, p);
        }
        var gedreht = false;
        int umkehr = 0;
        int drehen = Math.Min(anzahl / 2, (int)((einmuendung + 2) / 0.4f));
        for (int j = anzahl; j >= 0; j--)
        {
            var p = strecke[j];
            if (gedreht)
            {
                float zurSeite = Math.Clamp(Math.Min(umkehr - j, j - drehen) / 18f, 0, 1);
                p = p with { Winkel = p.Winkel + MathF.PI, Mitte = p.Mitte - Quer(p.Vor) * (2 * spur * zurSeite) };
                if (kurz || j > anzahl - 100) Frei(ref p, umfeld, 6);
            }
            Anhaengen(_heimweg, p);
            if (!kurz && (!gedreht && j > anzahl / 2 || gedreht && j <= drehen) && Kreisen(p, j > anzahl - 100 ? umfeld : Array.Empty<R>()))
            {
                gedreht = !gedreht;
                umkehr = j;
            }
        }
        if (gedreht)
        {
            _heimweg.Clear();
            for (int j = anzahl; j >= 0; j--) Anhaengen(_heimweg, strecke[j]);
        }
        Anhaengen(_heimweg, Hof);
    }

    private static void Anhaengen(List<(float Meter, Pose Ort)> liste, Pose p)
    {
        if (liste.Count == 0) liste.Add((0, p));
        else
        {
            var (d, alt) = liste[^1];
            float ds = Aufwand(alt, p);
            if (ds > 0.00001f) liste.Add((d + ds, p));
        }
    }

    private bool Kreisen(Pose start, IReadOnlyList<R> umfeld)
    {
        var bogen = new List<Pose>();
        foreach (int seite in Drehsinn)
        foreach (float lenkung in _radstand > 0 ? Lenkungen : Starr)
        {
            bogen.Clear();
            for (int j = 1; j <= 108; j++)
            {
                float winkel = j * MathF.PI / 108;
                float knick = -seite * lenkung * MathF.Sin(winkel);
                var p = new Pose(start.Mitte, start.Winkel + seite * winkel - knick / 2, knick);
                if (!Frei(ref p, umfeld, 1.8f) || Aufwand(j == 1 ? start : bogen[^1], p) > 0.22f) break;
                bogen.Add(p);
            }
            if (bogen.Count != 108) continue;
            foreach (var p in bogen) Anhaengen(_heimweg, p);
            return true;
        }
        return false;
    }

    private static int Index(List<(float Meter, Pose Ort)> fahrt, float d)
    {
        int a = 0, b = fahrt.Count - 1;
        while (b > a + 1)
        {
            int m = (a + b) / 2;
            if (fahrt[m].Meter > d) b = m; else a = m;
        }
        return a;
    }

    internal Pose Fahren(float anteil, bool hin, float schritt, IReadOnlyList<Karrenfreiraum> andere, Karrenfreiraum? voraus)
    {
        var fahrt = hin ? _hin : _heimweg;
        var ende = fahrt[^1].Meter;
        var ziel = ende * Math.Clamp(hin ? anteil : 1 - anteil, 0, 1);
        Pose Ort(float d)
        {
            int a = Index(fahrt, d), b = Math.Min(a + 1, fahrt.Count - 1);
            if (d >= fahrt[^1].Meter) return fahrt[^1].Ort;
            var (von, p) = fahrt[a];
            var (bis, q) = fahrt[b];
            return bis == von ? p : Zwischen(p, q, (d - von) / (bis - von));
        }
        if (_bild is null)
        {
            _zurueck = !hin;
            _stand = ziel;
            _bild = Ort(ziel);
        }
        if (_zurueck == hin)
        {
            if (Aufwand(_bild.Value, fahrt[0].Ort) < 0.0001f)
            {
                _zurueck = !hin;
                _stand = 0;
            }
            else
            {
                fahrt = hin ? _heimweg : _hin;
                ziel = fahrt[^1].Meter;
            }
        }
        while (_stand != ziel && schritt > 0)
        {
            float ds = Math.Min(schritt, 0.1f);
            var d = Math.Abs(ziel - _stand) <= ds ? ziel : _stand + MathF.CopySign(ds, ziel - _stand);
            var p = Ort(d);
            // Die ganze bevorstehende Schwenkfläche des Vordermanns
            // freihalten. Dann beide Teile gegen alle aktuellen Nachbarn prüfen.
            if (!_kurz && voraus != null && voraus._zurueck == _zurueck)
            {
                var spur = _zurueck ? voraus._heimweg : voraus._hin;
                if (!_zurueck && d < 1 && voraus._stand < Math.Min(voraus.Ende, 2 * Laenge + 11)) return _bild.Value;
                if (_zurueck && d > ende - 2 * Laenge - 18 && voraus._stand < spur[^1].Meter) return _bild.Value;
                for (int i = Index(spur, voraus._stand - 0.4f); i < spur.Count; i++)
                {
                    var (meter, pose) = spur[i];
                    if (meter < voraus._stand - (voraus._stand == spur[^1].Meter ? 0 : 0.4f)) continue;
                    if (meter > voraus._stand + 35) break;
                    if (Beruehrt(p, voraus, pose, 0.28f)) return _bild.Value;
                }
            }
            foreach (var k in andere)
                if (k.Bild is { } dort && Beruehrt(p, k, dort)) return _bild.Value;
            _bild = p;
            _stand = d;
            schritt -= ds;
        }
        return _bild.Value;
    }
}

// Dieselben Wegmeter für die Stadtansicht und die Fahrprobe ohne Godot.
internal static class Karrenabstand
{
    private const float KarrenLuft = 0.8f;

    /// <summary>
    /// Länge des Gespanns vor und hinter dem Ursprung des Karrens (Meter, Fahrtrichtung vorn), gemessen aus den Modellen (Karren und Zugtier an den Ankern,
    /// <c>tools/modelle/karren.py</c>, Messung <c>karren_neu_pruefen.py</c>): Großer Pferdekarren 7,25 + 1,22 (Zugpunkt 6,47 m vor der Hinterachse, Kopf des Pferds 0,78 m vor dem Ring), Pferdekarren 4,75 + 1,75 (Zugpunkt 3,94 m), Handkarren 2,93 (mit Zieher) + 0,88.
    /// </summary>
    internal static (float Vorn, float Hinten) KarrenGespann(string typ) => typ switch
    {
        "Großer Pferdekarren" => (7.25f, 1.22f),
        "Pferdekarren" => (4.75f, 1.75f),
        _ => (2.93f, 0.88f),
    };

    /// <summary>Reihenabstand zweier Gespanne (Meter), gültig in beiden Fahrtrichtungen: max(vorn + hinten des anderen) + Luft.</summary>
    internal static float KarrenReihenabstand(string typA, string typB)
    {
        var (va, ha) = KarrenGespann(typA);
        var (vb, hb) = KarrenGespann(typB);
        return Math.Max(va + hb, vb + ha) + KarrenLuft;
    }

    /// <summary>
    /// Bis zu dieser Strecke (Meter vom Hof) bleibt der Karren auf seinem Platz neben den anderen: Beim Losfahren, bis sein Heck am Bug des längsten anderen Gespanns
    /// vorbei ist, beim Heimkommen (<paramref name="ankunft"/>), bis sein Bug an dessen Bug vorbei ist (Bug = Gespann vorn); ohne andere Karren 0.
    /// </summary>
    internal static float KarrenHofZone(IReadOnlyList<string> typen, int nummer, bool ankunft)
    {
        if (typen.Count < 2) return 0f;
        var laengster = 0f;
        for (var i = 0; i < typen.Count; i++) if (i != nummer) laengster = Math.Max(laengster, KarrenGespann(typen[i]).Vorn);
        var (vorn, hinten) = KarrenGespann(typen[nummer]);
        return laengster + (ankunft ? vorn : hinten) + 0.3f;
    }

    /// <summary>Wie weit (Meter) der Karren Nr. <paramref name="nummer"/> am Markt hinter dem ersten Halteplatz steht: die Summe der Reihenabstände bis zum letzten Karren des Betriebs.</summary>
    internal static float KarrenHaltRueckstand(IReadOnlyList<string> typen, int nummer)
    {
        var summe = 0f;
        for (var i = nummer; i < typen.Count - 1; i++) summe += KarrenReihenabstand(typen[i], typen[i + 1]);
        return summe;
    }

    /// <summary>
    /// Folgeregel unterwegs: Wohin darf der Karren (Karrenart <paramref name="typ"/>) höchstens fahren, ohne einem Karren desselben Betriebs
    /// in gleicher Richtung auf demselben Weg näher zu kommen als Gespannlänge vorn + hinten des Vordermanns + Luft? Gibt die Stelle (Meter) zurück, die er
    /// nicht überschreitet (Hinfahrt: nach oben, Rückfahrt: nach unten); <paramref name="ziel"/> bleibt unverändert, wenn keiner im Weg ist.
    /// Wartende am Hof (nicht auf dem Weg) zählen nicht, sie stehen nebeneinander.
    /// </summary>
    internal static float KarrenFolgen(float ziel, bool zumMarkt, string typ, IEnumerable<(string Typ, float Meter)> vorleute)
    {
        var (vorn, _) = KarrenGespann(typ);
        foreach (var (andereTyp, meter) in vorleute)
        {
            var luecke = vorn + KarrenGespann(andereTyp).Hinten + KarrenLuft;
            ziel = zumMarkt ? Math.Min(ziel, meter - luecke) : Math.Max(ziel, meter + luecke);
        }
        return ziel;
    }
}
