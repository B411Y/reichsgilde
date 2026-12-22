using V = System.Numerics.Vector2;
using R = Reichsgilde.Marktflaeche.Rechteck;

namespace Reichsgilde;

/// <summary>Freiraum für das ganze Marktgespann. Alle Angaben in der X/Z-Ebene in Metern.</summary>
internal sealed class Karrenfreiraum
{
    /// <summary>
    /// Lage des Gespanns. <c>Winkel</c> = Deichsel, <c>Knick</c> = Kasten gegen Deichsel, <c>Blick</c> = gezeigter Pferdeblick gegen die Deichsel (höchstens 30 Grad).
    /// <c>Lauf</c> = die wahre Gangrichtung des Zugpunkts gegen die Deichsel (kann größer sein als der gezeigte Blick; null = gleich <c>Blick</c>).
    /// </summary>
    internal readonly record struct Pose(V Mitte, float Winkel, float Knick, float Blick = 0, float? Lauf = null)
    {
        public float Kurs => Winkel + (Lauf ?? Blick);
        public V Gang => Richtung(Kurs);
        public V Tier => Richtung(Winkel + Blick);
        public V Vor => new(MathF.Cos(Winkel), MathF.Sin(Winkel));
        public V Wagen => new(MathF.Cos(Winkel + Knick), MathF.Sin(Winkel + Knick));
    }

    private const float WagenGrenze = 0.69f;
    /// <summary>Luft (Meter) des Handkarrens zu Ständen und Häusern: die Markise eines Stands ragt etwa so weit über seinen Tisch.</summary>
    internal const float MarkisenLuft = 0.5f;
    /// <summary>Luft (Meter) des Pferdekarrens (Einspänner) zu Ständen (ganze Markisen-Hülle), Bänken und Brunnen: die hohe Markise wirkt in der Schrägsicht sonst wie berührt (KW-5). Der Drehschemel behält die gewöhnliche Luft (sonst blockieren sich seine Reihen).</summary>
    internal static float StandLuft = 0.4f;
    private readonly float _hinten, _vorn, _breite, _zugbreite, _radstand, _kopf;
    private Pose? _bild;
    internal Pose? Bild => _bild;
    internal float Laenge => _kopf + _radstand + _hinten;

    internal Karrenfreiraum(Gespannlauf lauf)
    {
        bool gross = lauf.Radstand > 0, hand = lauf.Deichsel < 3;
        _radstand = (float)lauf.Radstand;
        _deichsel = (float)lauf.Deichsel;
        _radius = (float)lauf.KleinsterBogen + (hand ? 2.1f : 0.55f);
        var radien = new List<float>();
        if (!hand)
        {
            // Die Räder rollen nur in Laufrichtung: Der Zugpunkt darf nur so eng wenden, dass die Deichsel höchstens phi
            // gegen die Gangrichtung steht (Halbmesser >= Deichsel / sin phi) und beim Drehschemel der Kasten höchstens 40 Grad
            // gegen die Deichsel (Halbmesser der Vorderachse >= Radstand / sin 40 Grad). Erst die weitesten Bögen versuchen, nur wenn
            // der Platz nicht reicht engere (die Fahrt hat dann mehr Querdrift), zuletzt der alte Halbmesser.
            float vorderachse = _radstand > 0 ? _radstand / MathF.Sin(WagenGrenze) : 0;
            foreach (float grad in new[] { 50f, 62f, 75f })
            {
                float r = Math.Max(_radius, Math.Max(_deichsel / MathF.Sin(grad * MathF.PI / 180), MathF.Sqrt(_deichsel * _deichsel + vorderachse * vorderachse)));
                if (radien.Count == 0 || radien[^1] - r > 0.15f) radien.Add(r);
            }
        }
        // Handkarren (KW-4): auch seine Achse rollt nur längs. Der Zieher geht einen Bogen knapp größer als die Deichsel um die Achse,
        // so dreht der Karren fast auf der Stelle um die Mitte seiner Achse; quer geschoben wird er nie.
        if (hand) radien.Add(Math.Max(_radius, (float)lauf.Deichsel * 1.03f));
        _radien = radien.ToArray();
        _radiusAlt = _radius;
        _radius = _radien.Length > 0 ? _radien[0] : _radiusAlt;
        // Offen (KW-6): Die Ladung3 des Großen Pferdekarrens reicht bis 1,69 m hinter die Hinterachse (karren_pferd_gross.glb), die Hülle nur bis 1,22 m
        // (Wimpel). Mit 1,69 m blockieren sich Dreierreihen beim Ausfahren aus dem Hof (Köln) bzw. stehen auf kurzen Hofwegen zu eng.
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

    }

    private static V Quer(V v) => new(-v.Y, v.X);
    private static readonly int[] Lenkungen = { 0, -1, 1 };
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
        t >= 1 ? b : new(V.Lerp(a.Mitte, b.Mitte, t), a.Winkel + Drehung(a.Winkel, b.Winkel) * t, a.Knick + (b.Knick - a.Knick) * t, a.Blick + (b.Blick - a.Blick) * t,
            a.Lauf is { } la && b.Lauf is { } lb ? la + (lb - la) * t : null);

    private readonly List<(float Meter, Pose Ort)> _hin = new(), _heimweg = new();
    private float _stand, _rueckstand, _ausfahrt;
    private float _rangieren = float.PositiveInfinity;
    private bool _zurueck, _kurz;
    /// <summary>Die geplante Bahn (Wegmeter, Lage) der Hin- bzw. Rückfahrt, für Messungen.</summary>
    internal IReadOnlyList<(float Meter, Pose Ort)> Bahn(bool hin) => hin ? _hin : _heimweg;
    /// <summary>Wie weit (Meter) der Wagen hinter dem Vordermann dessen nächsten Bahnabschnitt freihält (Heck und Deichsel schwenken in Kurven aus).</summary>
    internal static float Vorhalt = 4f;
    /// <summary>Mindestabstand (Meter) zum Vordermann in gleicher Richtung.</summary>
    internal static float Vorluft = 1.0f;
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
        if (!hin)
        {
            Meter = anteil * laenge;
            return anteil;
        }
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
    /// <summary>Für Messungen: gefahrener Weg der aktuellen Richtung und Länge der Hinfahrt.</summary>
    internal string Sperrgrund = "";
    internal (float Stand, float HinLaenge, bool Zurueck, float Heimlaenge) Fahrstand => (_stand, Ende, _zurueck, _heimweg[^1].Meter);

    private readonly float _deichsel;
    /// <summary>Länge der Deichsel (Achse bis Zugpunkt bzw. Standpunkt des Ziehers), für Messungen.</summary>
    internal float Deichsel => _deichsel;
    private float _radius;
    private readonly float[] _radien;
    private readonly float _radiusAlt;
    private bool _alt;
    // Reihenregeln wie früher (kurzer Vorhalt, wenig Luft): alte Fahrt und der kleine Handkarren, der in der Schleife nicht ausschwenkt
    private bool Eng => _alt || _deichsel < 3;
    private bool _notbehelf;
    /// <summary>Stufe der Radienleiter, mit der geplant wurde (0 = weiteste Bögen, keine Querdrift); Notbehelf = Hindernisse mussten übergangen werden.</summary>
    internal int Stufe { get; private set; }
    internal bool Notbehelf { get; private set; }
    /// <summary>Die Bahn ist mit rollenden Achsen gerechnet (Stufe 0 bis letzte weite Stufe), nicht mit der alten gleitenden Fahrt.</summary>
    internal bool Rollend => !_alt;
    /// <summary>Nur für Messungen: immer die alte Fahrt (Vorher-Bilder).</summary>
    internal static bool NurAlteFahrt;
    private bool _eng, _seitengasse, _weit;
    // Der Handkarren dreht am Halt auf der Stelle (AmPlatzWenden)
    private bool _dreht;
    private R[] _hintermann = [];
    private float _drehEnde = -1;
    private Pose _seitlichVorbei;
    private static V Richtung(float w) => new(MathF.Cos(w), MathF.Sin(w));
    private static float Kurs(V v) => MathF.Atan2(v.Y, v.X);
    internal V Zug(Pose p) => Achse(p) + p.Vor * _deichsel;
    private Pose Stellung(V zug, float kurs, float deichsel, float kasten)
    {
        float lauf = Drehung(deichsel, kurs);
        var p = new Pose(default, deichsel, Drehung(deichsel, kasten), Math.Clamp(lauf, -0.52f, 0.52f), lauf);
        return p with { Mitte = zug - p.Vor * _deichsel + MitteAbAchse(p) };
    }

    // Ein Kreisbogen der Zugpunktbahn. Auch beim Abbiegen läuft das Pferd tangential.
    // Anhänger wie in echt (Nutzer 21.12.2026, KW-1: „der Drehpunkt ist da, wo die Radachse ist“): Die Achse läuft nur in ihre eigene
    // Richtung. Sie wird zum neuen Zugpunkt hin nachgezogen (Schleppkurve), ihre Räder rutschen nie seitlich; beim Vierradwagen folgt die
    // Hinterachse ebenso der Vorderachse. Gezeigt wird der Pferdeblick höchstens 30 Grad gegen die Deichsel (die Bögen sind so weit,
    // dass der Zugpunkt höchstens PhiGrenze gegen die Deichsel läuft).
    private Pose Weiter(Pose p, float ds, float k)
    {
        if (_alt) return WeiterHand(p, ds, k); // alte Fahrt (nur noch Vorher-Messung): Deichsel mit festem Nachlauf
        int n = Math.Max(1, (int)MathF.Ceiling(ds / 0.06f));
        for (int i = 0; i < n; i++) p = Schleppen(p, ds / n, k);
        return p;
    }

    private Pose Schleppen(Pose p, float ds, float k)
    {
        float a = p.Kurs, b = a + ds * k;
        float sehne = k == 0 ? ds : 2 * MathF.Sin(ds * k / 2) / k;
        var zug = Zug(p) + Richtung((a + b) / 2) * sehne;
        var achse = Achse(p);
        var zuZug = zug - achse;
        float d = zuZug.LengthSquared() > 1e-8f ? Kurs(zuZug) : p.Winkel;
        float w = d;
        if (_radstand > 0)
        {
            var hinten = achse - p.Wagen * _radstand;
            var zuVorne = zug - Richtung(d) * _deichsel - hinten;
            w = zuVorne.LengthSquared() > 1e-8f ? Kurs(zuVorne) : p.Winkel + p.Knick;
            w = d + Math.Clamp(Drehung(d, w), -WagenGrenze, WagenGrenze);
        }
        return Stellung(zug, b, d, w);
    }

    // Handkarren: Deichsel und Kasten laufen mit festem Nachlauf nach.
    private Pose WeiterHand(Pose p, float ds, float k)
    {
        float a = p.Winkel + p.Blick, b = a + ds * k;
        float sehne = k == 0 ? ds : 2 * MathF.Sin(ds * k / 2) / k;
        var zug = Zug(p) + Richtung((a + b) / 2) * sehne;
        float nachlauf = _eng ? 2.45f : 3.2f;
        float d = p.Winkel + ds * (p.Blick + ds * k / 2) / (nachlauf + ds / 2);
        d = b + Math.Clamp(d - b, -0.52f, 0.52f);
        float w = _radstand == 0 ? d : p.Winkel + p.Knick +
            ds * ((d - p.Winkel) / 2 - p.Knick) / (_radstand + ds / 2);
        w = d + Math.Clamp(w - d, -0.69f, 0.69f);
        return Stellung(zug, b, d, w);
    }

    private bool Frei(Pose p, IReadOnlyList<R> feld)
    {
        var (w, z) = Umrisse(p);
        for (int j = 0; j < feld.Count; j++)
        {
            var r = feld[j];
            if (Math.Abs(p.Mitte.X - r.X) > r.HalbU + r.HalbV + 5.3f ||
                Math.Abs(p.Mitte.Y - r.Z) > r.HalbU + r.HalbV + 5.3f) continue;
            // Handkarren: Abstand auch zur Markise, die über den Tisch eines Stands ragt (KW-4: „nicht unter die Markise“). Stände (und Bänke,
            // Brunnen) sind die kleinen Rechtecke; an Häusern gilt die gewöhnliche Luft, sonst würden enge Gassen zu schmal.
            float luft = r.HalbU < 2.2f && r.HalbV < 2.2f ? (_deichsel < 3 ? MarkisenLuft : _radstand > 0 ? (_eng ? 0.09f : 0.12f) : StandLuft) : _eng ? 0.09f : 0.12f;
            if (Sperre.Aus(w, r, luft).Trifft(default) || Sperre.Aus(z, r, luft).Trifft(default)) return false;
        }
        // Der wartende Hintermann beim Drehen auf der Stelle (AmPlatzWenden): gewöhnliche Luft, keine Markise
        foreach (var r in _hintermann)
            if (Sperre.Aus(w, r, 0.15f).Trifft(default) || Sperre.Aus(z, r, 0.15f).Trifft(default)) return false;
        return true;
    }

    private readonly record struct Ziel(V Ort, float Winkel);
    private readonly record struct Bogen(float Weg, float Kruemmung);
    private readonly record struct Verbindung(Bogen Ein, Bogen Gerade, Bogen Aus)
    {
        public float Laenge => Ein.Weg + Gerade.Weg + Aus.Weg;
    }

    // Gemeinsame Tangente zweier Kreise (beide Seiten und beide Innen-/Außentangenten).
    private static float Umlauf(float winkel)
    {
        var w = MathF.IEEERemainder(winkel, MathF.Tau);
        return Math.Abs(w) < 0.00001f ? 0 : w < 0 ? w + MathF.Tau : w;
    }

    private static Verbindung Verbinden(Ziel von, Ziel bis, float r, int a, int b)
    {
        var delta = bis.Ort + Quer(Richtung(bis.Winkel)) * (b * r) -
                   (von.Ort + Quer(Richtung(von.Winkel)) * (a * r));
        float laenge = delta.Length(), quer = (b - a) * r;
        if (laenge < Math.Abs(quer) || laenge < 0.0001f) return new(new(float.PositiveInfinity, 0), default, default);
        float t = Kurs(delta) - MathF.Asin(quer / laenge);
        return new(new(r * Umlauf(a * (t - von.Winkel)), a / r),
                   new(MathF.Sqrt(Math.Max(0, laenge * laenge - quer * quer)), 0),
                   new(r * Umlauf(b * (bis.Winkel - t)), b / r));
    }

    // Handkarren (KW-5, Nutzer: „dreht genau um die Achsmitte“): Der Zieher geht um die stehende Achse herum, die Mitte der Achse bleibt
    // an Ort und Stelle; die Räder rollen dabei gegeneinander, keins rutscht. Der Blick des Ziehers dreht sich am Anfang in die Gangrichtung
    // (höchstens 30 Grad gegen die Deichsel) und am Ende zurück.
    private bool Drehen(List<Pose> pfad, float winkel, IReadOnlyList<R> feld)
    {
        var p0 = pfad[^1];
        var achse = Achse(p0);
        float sinn = MathF.Sign(winkel), betrag = MathF.Abs(winkel);
        int n = (int)MathF.Ceiling(betrag / 0.02f);
        for (int i = 1; i <= n; i++)
        {
            float t = betrag * i / n;
            float blick = sinn * 0.52f * Math.Min(1, Math.Min(t, betrag - t) / 0.4f);
            var q = new Pose(default, p0.Winkel + sinn * t, p0.Knick, blick, i == n ? null : sinn * MathF.PI / 2);
            q = q with { Mitte = achse + MitteAbAchse(q) };
            if (!Frei(q, feld)) return false;
            pfad.Add(q);
        }
        return true;
    }

    // Wende des Handkarrens am Halt: auf der Stelle drehen, dann zurück. Einzeln ganz herum und auf der Mitte zurück; in einer Reihe nur so weit,
    // dass der Zieher den wartenden Hintermann nicht streift, dann seitlich an der Reihe vorbei. Die Hintermänner fahren bis an dieselbe Stelle
    // vor und drehen dort ebenso (nacheinander, Fahren hält sie zurück, solange der Vordermann dreht).
    private bool AmPlatzWenden(List<Pose> pfad, int index, IReadOnlyList<R> feld, V v, Ziel aus, float reihe)
    {
        var hinter = feld;
        bool reihig = reihe > 0.2f;
        if (reihig)
        {
            // Alle wartenden Hintermänner, wie ihre Plätze unten in PlanenMit abgemessen werden
            var liste = new List<R>();
            int davor = index;
            for (float rest = reihe; rest > 0.2f; rest -= Laenge + 0.78f)
            {
                int s = Davor(pfad, davor, Math.Min(Laenge + 0.78f, rest) * 1.09f);
                while (s > 0 && Beruehrt(pfad[s], this, pfad[davor], 0.28f)) s--;
                var (w, z) = Umrisse(pfad[s]);
                liste.Add(w);
                liste.Add(z);
                davor = s;
            }
            _hintermann = liste.ToArray();
        }
        try
        {
        var zug = Zug(pfad[index]);
        foreach (float grad in reihig ? new[] { 180f, 165f, 150f, 135f, 120f, 105f, 90f } : new[] { 180f })
        foreach (int sinn in Drehsinn)
        {
            pfad.RemoveRange(index + 1, pfad.Count - index - 1);
            if (!Drehen(pfad, sinn * grad * MathF.PI / 180, hinter)) { Grund["drehen"] = Grund.GetValueOrDefault("drehen") + 1; continue; }
            // Gedreht wird links herum (sinn > 0) zur linken Seite der Ankunft: dort an der Reihe vorbei
            var ziel = reihig ? Gerade(zug - v * (reihe * 1.09f + 4 + _deichsel) + Quer(v) * (sinn * 2.4f), -v) : aus;
            int gedreht = pfad.Count - 1;
            if (!Fahrt(pfad, ziel, hinter, 3000)) { Grund["fahrt"] = Grund.GetValueOrDefault("fahrt") + 1; continue; }
            // Aus dem Stand glatt anfahren (Quintik der Achse), nicht gleich mit dem engsten Bogen
            float strecke = 0;
            for (int i = gedreht + 1; i < pfad.Count; i++) strecke += Weg(pfad[i - 1], pfad[i]);
            if (!Einlenken(pfad, pfad.Count - 1, Gerade(ziel), strecke - 0.005f, hinter, gedreht)) { Grund["einlenken"] = Grund.GetValueOrDefault("einlenken") + 1; continue; }
            _dreht = true;
            _seitlichVorbei = pfad[^1];
            AmPlatz[(int)grad] = AmPlatz.GetValueOrDefault((int)grad) + 1;
            return true;
        }
        pfad.RemoveRange(index + 1, pfad.Count - index - 1);
        Schleife++;
        return false;
        }
        finally { _hintermann = []; }
    }

    private bool Abfahren(List<Pose> pfad, Bogen b, IReadOnlyList<R> feld)
    {
        int n = (int)MathF.Ceiling(b.Weg / 0.23f);
        for (int i = 0; i < n; i++)
        {
            var p = Weiter(pfad[^1], b.Weg / n, b.Kruemmung);
            if (!Frei(p, feld)) return false;
            pfad.Add(p);
        }
        return true;
    }

    private sealed record Knoten(Pose Ort, Knoten? Vorher, Bogen Teil, float Kosten);

    // Wenn eine direkte Tangente gesperrt ist, nur mit fahrbaren kurzen Bögen
    // weitersuchen. Ein Zustand enthält auch die Ausrichtung des Anhängers.
    private bool Fahrt(List<Pose> pfad, Ziel ziel, IReadOnlyList<R> feld, int limit, float auslauf = 0, float mindestweg = 0)
    {
        var start = pfad[^1];
        _feld = feld;
        var offen = new PriorityQueue<Knoten, float>();
        var besucht = new HashSet<(int, int, int, int, int)>();
        var test = new List<Pose>();
        var rest = new List<Pose>();
        var zielVor = ziel with { Ort = ziel.Ort - Richtung(ziel.Winkel) * auslauf };
        offen.Enqueue(new(start, null, default, 0), 0);
        float schritt = _radius * MathF.PI / 10;
        Span<Verbindung> tangenten = stackalloc Verbindung[4];
        while (offen.TryDequeue(out var knoten, out _) && limit-- >= 0)
        {
            var p = knoten.Ort;
            var z = new Ziel(Zug(p), p.Kurs);
            int Raster(float x) => (int)MathF.Round(x / (schritt * 0.49f));
            var key = (Raster(z.Ort.X), Raster(z.Ort.Y), (int)MathF.Round(z.Winkel * 10 / MathF.PI) % 20, _alt ? (int)MathF.Round((p.Knick - p.Blick) * 2) : (int)MathF.Round(Drehung(p.Kurs, p.Winkel + p.Knick) * 2), 0);
            if (!besucht.Add(key)) continue;
            int n = 0;
            foreach (int a in Drehsinn)
            foreach (int b in Drehsinn)
                tangenten[n++] = Verbinden(z, zielVor, _radius, a, b);
            for (int j = 0; j < 4; j++)
            {
                for (int i = j + 1; i < 4; i++)
                    if (tangenten[i].Laenge < tangenten[j].Laenge)
                        (tangenten[i], tangenten[j]) = (tangenten[j], tangenten[i]);
                var v = tangenten[j];
                if (v.Laenge + knoten.Kosten < mindestweg || mindestweg > 0 && (v.Ein.Weg > _radius * 4.8f || v.Aus.Weg > _radius * 4.8f)) continue;
                if (!float.IsFinite(v.Laenge) || v.Laenge > V.Distance(z.Ort, zielVor.Ort) + _radius * (knoten.Vorher == null ? 8 : 2.5f)) break;
                rest.Clear();
                rest.Add(p);
                if (!Abfahren(rest, v.Ein, feld) || !Abfahren(rest, v.Gerade, feld) || !Abfahren(rest, v.Aus, feld) ||
                    !Abfahren(rest, new(auslauf, 0), feld)) continue;
                var teile = new Stack<Bogen>();
                for (var k = knoten; k.Vorher != null; k = k.Vorher) teile.Push(k.Teil);
                int vorher = pfad.Count;
                foreach (var t in teile) Abfahren(pfad, t, feld);
                for (int i = 1; i < rest.Count; i++) pfad.Add(rest[i]);
                if ((mindestweg > 0 && feld.Count > 15) && !ReiheFrei(pfad, vorher))
                {
                    pfad.RemoveRange(vorher, pfad.Count - vorher);
                    continue;
                }
                return true;
            }
            foreach (int lenken in Lenkungen)
            {
                var b = new Bogen(schritt, lenken / _radius);
                test.Clear();
                test.Add(p);
                if (!Abfahren(test, b, feld)) continue;
                var q = test[^1];
                var diff = zielVor.Ort - Zug(q);
                float kosten = knoten.Kosten + schritt * (lenken == 0 ? 1 : 1.06f);
                float schaetzung = diff.Length() + _radius * (Math.Abs(Drehung(q.Kurs, Kurs(diff))) +
                    Math.Abs(Drehung(Kurs(diff), ziel.Winkel))) * 0.65f;
                offen.Enqueue(new(q, knoten, b, kosten), kosten + 1.65f * schaetzung);
            }
        }
        return false;
    }
    /// <summary>Weg der Umfahrt (KW-6, aus <c>Karrennetz.Umfahrt</c>): Punkte vom Ende der Zufahrt bis zurück auf sie, dort deren Wegmeter vom Hof.</summary>
    internal sealed record Umweg(V[] Punkte, float Meter);
    private Umweg? _umweg;
    /// <summary>Rückweg (Meter vor dem Halt), ab dem die Umfahrt wieder auf die Zufahrt einbiegen darf, und größte Länge der Umfahrt.</summary>
    internal const float UmfahrtRueckweg = 20, UmfahrtHoechstens = 400; // KW-7: 20 statt 25 m, sonst fehlt in der Greybox die Einmündung 22,5 m vor dem Halt
    /// <summary>Die Umfahrt für diese Zufahrt aus dem Karrennetz des Kerns; null ohne Netz oder ohne Umfahrt.</summary>
    internal static Umweg? UmwegAus(Reichsgilde.Core.Bauen.Karrennetz? netz, IReadOnlyList<Reichsgilde.Core.Kartenwerkstatt.Kartenort> zufahrt)
    {
        if (netz?.Umfahrt(zufahrt, UmfahrtRueckweg, UmfahrtHoechstens) is not var (punkte, nummer)) return null;
        float meter = 0;
        for (int i = 1; i <= nummer; i++) meter += (float)zufahrt[i - 1].Abstand(zufahrt[i]);
        return new(punkte.Select(p => new V((float)p.X, (float)p.Z)).ToArray(), meter);
    }
    /// <summary>
    /// Wie oben, aber für einen gezeichneten Weg <paramref name="weg"/>, der vom Weg des Kerns <paramref name="zufahrt"/> abweicht (Spiel: bis zum Platzrand gekürzt,
    /// an Ecken ausgeholt). Die Umfahrt kommt aus dem Weg des Kerns; ihre Wegmeter gelten auf <paramref name="weg"/> am nächsten Punkt zur Einmündung.
    /// </summary>
    internal static Umweg? UmwegAus(Reichsgilde.Core.Bauen.Karrennetz? netz, IReadOnlyList<Reichsgilde.Core.Kartenwerkstatt.Kartenort> zufahrt, V[] weg)
    {
        if (weg.Length < 2 || netz?.Umfahrt(zufahrt, UmfahrtRueckweg, UmfahrtHoechstens) is not var (punkte, nummer)) return null;
        var ein = new V((float)zufahrt[nummer].X, (float)zufahrt[nummer].Z);
        float bester = float.MaxValue, meter = 0, bisher = 0;
        for (int i = 1; i < weg.Length; i++)
        {
            var (a, b) = (weg[i - 1], weg[i]);
            float l = V.Distance(a, b);
            float t = l < 1e-5f ? 0 : Math.Clamp(V.Dot(ein - a, b - a) / (l * l), 0, 1);
            float d = V.Distance(ein, a + (b - a) * t);
            if (d < bester) (bester, meter) = (d, bisher + t * l);
            bisher += l;
        }
        return bester > 3 ? null : new(punkte.Select(p => new V((float)p.X, (float)p.Z)).ToArray(), meter);
    }
    /// <summary>Für Messungen: woran die letzte Umfahrt scheiterte.</summary>
    internal string Umfahrtfehler = "";
    /// <summary>Für Messungen: so oft wurde eine Umfahrt geplant.</summary>
    internal static int Umfahrten;
    /// <summary>Gerade wie in der Umfahrt gefahren wird (für Messungen): die Bahn enthält eine Umfahrt.</summary>
    internal bool Umfaehrt { get; private set; }

    /// <summary>Drehschemelwagen in einer Reihe: ohne Umfahrt und ohne <c>reiheRollt</c> fahren sie die alte Fahrt (letzter Ausweg).</summary>
    internal bool Drehschemel => _radstand > 0;

    /// <summary>Für die Probefahrt: zurück in den Zustand vor der ersten Fahrt (die geplanten Bahnen bleiben).</summary>
    private void Zuruecksetzen()
    {
        _bild = null;
        _stand = 0;
        _zurueck = false;
        Meter = 0;
        Sperrgrund = "";
    }

    /// <summary>
    /// Probefahrt der ganzen Reihe (KW-6, Nutzer: „erst fertig bauen“): Hin zum Markt und zurück zum Hof genau wie im Spiel
    /// (Fahrstelle und Fahren, 10 cm je Schritt, wie <c>KarrenWendeTests.RundfahrtEcht</c>). Null, wenn alle Wagen ankommen; sonst der Grund:
    /// Berührung zweier Wagen, Blockade (ein Wagen erreicht Halt bzw. Hof nicht) oder Querdrift (2 cm je 5 cm Zugweg und mehr, die Grenze der Tests).
    /// Danach stehen die Wagen wieder wie vor der Fahrt.
    /// </summary>
    internal static string? Probefahrt(Karrenfreiraum[] reihe, IReadOnlyList<string> typen, float laenge, float wende)
    {
        int anzahl = reihe.Length;
        var nachbarn = reihe.Select(k => (IReadOnlyList<Karrenfreiraum>)reihe.Where(a => a != k).ToArray()).ToArray();
        var vorher = new List<(string, float)>();
        const float ds = 0.1f;
        int n = (int)MathF.Ceiling(laenge / ds);
        try
        {
            foreach (bool hin in new[] { true, false })
            {
                for (int j = 0; j <= n + 1300; j++)
                {
                    float anteil = Math.Min(1, j * ds / laenge);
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
                            if (hin ? a > i : a < i) vorher.Add((typen[a], reihe[a].Meter));
                        float ziel = k.Fahrstelle(anteil, soll, laenge, r, wende, hin, typen[i], vorher, ds, alt is null || amHof);
                        int v = hin ? i + 1 : i - 1;
                        var p = k.Fahren(amHof ? 0 : ziel, hin || amHof, ds * 2.5f, nachbarn[i], v >= 0 && v < anzahl ? reihe[v] : null);
                        if (alt is { } q && k.Querdrift(q, p) is var drift && drift > 0.02f)
                        {
                            Probebild = $"Querdrift Wagen {i} {(hin ? "hin" : "heim")} bei {k._stand:F1}/{(hin ? k._hin : k._heimweg)[^1].Meter:F1} m, Ort {k.Zug(p)}, {drift * 1000:F1} mm";
                            return "Querdrift";
                        }
                        for (int a = 0; a < i; a++)
                            if (k.Beruehrt(p, reihe[a], reihe[a].Bild!.Value, 0)) return "Berührung";
                    }
                }
                for (int i = 0; i < anzahl; i++)
                    if (reihe[i].Bild != (hin ? reihe[i].Halt : reihe[i].Hof))
                    {
                        Probebild = $"Wagen {i} {(hin ? "hin" : "heim")}: " + string.Join(" | ", reihe.Select((k, a) =>
                            $"{a} bei {k._stand:F1}/{(hin ? k._hin : k._heimweg)[^1].Meter:F1} m, Sperre {k.Sperrgrund}, Umfahrt {k.Umfaehrt}, Ort {k.Zug(k.Bild!.Value)}"));
                        return "Blockade";
                    }
            }
            return null;
        }
        finally
        {
            foreach (var k in reihe) k.Zuruecksetzen();
        }
    }

    /// <summary>Für Messungen: wo die letzte Probefahrt blockiert war.</summary>
    internal static string Probebild = "", ErstesProbebild = "";

    /// <summary>Querversatz (Meter je 5 cm Zugweg) der Achse(n) zwischen zwei Lagen, wie die Querdrift-Messung der Tests.</summary>
    internal float Querdrift(Pose a, Pose b)
    {
        var (va, vb) = (Achse(a), Achse(b));
        float norm = Math.Max(Math.Max(V.Distance(Zug(a), Zug(b)), V.Distance(va, vb)), 0.01f);
        float Quer(V d, V r) => Math.Abs(d.X * r.Y - d.Y * r.X) / Math.Max(r.Length(), 1e-6f);
        float q = Quer(vb - va, a.Vor + b.Vor);
        if (_radstand > 0) q = Math.Max(q, Quer(vb - b.Wagen * _radstand - (va - a.Wagen * _radstand), a.Wagen + b.Wagen));
        return q / norm * 0.05f;
    }

    /// <summary>
    /// Plant die ganze Reihe eines Betriebs auf einmal (KW-6) und prüft sie mit der <see cref="Probefahrt"/>: zuerst rollend mit Wende am Halt;
    /// besteht die Reihe die Probefahrt nicht, mit der Umfahrt um den Block; Drehschemel-Reihen zuletzt mit der alten Fahrt. Besteht keine,
    /// gilt die erste (bei Drehschemel-Reihen die alte Fahrt). <paramref name="planen"/>(Wagen, Nummer, Hofreihe, Stufe, Umweg, reiheRollt) plant einen Wagen.
    /// </summary>
    internal static Karrenfreiraum[] GruppePlanen(int anzahl, Func<int, Karrenfreiraum> neu, Action<Karrenfreiraum, int, List<R>, int, Umweg?, bool> planen,
        Umweg? umweg, IReadOnlyList<string> typen, float laenge, float wende)
    {
        Karrenfreiraum[] Plan(Umweg? u, bool rollt, bool einfahren = true)
        {
            var reihe = new Karrenfreiraum[anzahl];
            var park = new List<R>();
            int stufe = 0;
            // Alle Wagen einer Reihe fahren mit derselben Stufe der Bogenweite (wie bisher in Stadtansicht.Karren)
            for (int versuch = 0; versuch < 3; versuch++)
            {
                park.Clear();
                for (int i = 0; i < anzahl; i++)
                {
                    reihe[i] = neu(i);
                    reihe[i]._ohneEinfahren = !einfahren;
                    planen(reihe[i], i, park, stufe, u, rollt);
                    reihe[i].HofBelegen(park);
                }
                int hoechst = reihe.Max(r => r.Stufe);
                if (reihe.All(r => r.Stufe == hoechst)) break;
                stufe = hoechst;
            }
            return reihe;
        }
        LetzteUmfahrt = null;
        if (NurUmfahrt && umweg is not null)
        {
            var gezeigt = LetzteUmfahrt = Plan(umweg, true);
            if ((Pruefgrund = gezeigt.Any(k => k.Umfaehrt) ? Probefahrt(gezeigt, typen, laenge, wende) : "ungeplant") is null)
            {
                Pruefgrund = "Umfahrt (nur Aufnahme)";
                return gezeigt;
            }
            Pruefgrund = "nur Umfahrt: " + Pruefgrund + "; " + Probebild;
            return gezeigt;
        }
        var erste = LetzteErste = Plan(null, true);
        Probebild = "";
        if ((Pruefgrund = Probefahrt(erste, typen, laenge, wende)) is null) return erste;
        ErstesProbebild = Probebild;
        // KW-10: Scheitert die Reihe mit der rückwärts geplanten Hofeinfahrt (Einfahren), dieselbe Planung ohne sie (wie bis Teil 9)
        if (erste.Any(k => k._eingefahren))
        {
            var ohne = Plan(null, true, false);
            var ohneGrund = Probefahrt(ohne, typen, laenge, wende);
            if (ohneGrund is null) { Pruefgrund = "ohne Einfahrt nach " + Pruefgrund; return ohne; }
            erste = LetzteErste = ohne;
            Pruefgrund = ohneGrund;
        }
        if (umweg is not null)
        {
            var um = LetzteUmfahrt = Plan(umweg, true);
            var umGrund = um.Any(k => k.Umfaehrt) ? Probefahrt(um, typen, laenge, wende) : "ungeplant";
            if (umGrund is null) { Pruefgrund = "Umfahrt nach " + Pruefgrund; return um; }
            Pruefgrund += ", Umfahrt " + umGrund;
        }
        if (erste.Any(k => k.Drehschemel) && anzahl > 1)
        {
            Pruefgrund = "alte Fahrt nach " + Pruefgrund;
            return Plan(null, false);
        }
        return erste;
    }

    /// <summary>Nur für Aufnahmen (wie <see cref="NurAlteFahrt"/>): zuerst die Umfahrt versuchen, wenn sie die Probefahrt besteht.</summary>
    internal static bool NurUmfahrt;
    /// <summary>Für Messungen: die zuletzt mit Umfahrt geplante Reihe.</summary>
    internal static Karrenfreiraum[]? LetzteUmfahrt, LetzteErste;
    /// <summary>Für Messungen: Ergebnis der letzten Gruppenplanung (null = erste Planung bestanden).</summary>
    internal static string? Pruefgrund;

    // Die Umfahrt abfahren: Stützpunkte auf den geraden Stücken alle 12 m (wie die Straße der Zufahrt), jeweils rollend angeschlossen.
    /// <summary>
    /// Die Linie der Umfahrt mit Luft zu Brunnen, Kreuz, Bänken, Ständen und Häusern (KW-8): Das Karrennetz führt über die Platzmitte, dort steht der
    /// Brunnen. Ecken werden geschnitten (Sehne bis 8 m vor und hinter der Ecke), die Linie in 1-m-Schritten abgetastet und jeder Punkt ab
    /// <paramref name="ab"/> − 3 m so lange vom nächsten Hindernis weggeschoben, bis <see cref="UmfahrtLuft"/> frei ist (höchstens 10 m), dann geglättet.
    /// Anfang und Ende bleiben, wo sie sind.
    /// </summary>
    private V[] Ausweichlinie(V[] linie, float ab, IReadOnlyList<R> umfeld)
    {
        var eck = new List<V> { linie[0] };
        for (int i = 1; i + 1 < linie.Length; i++)
        {
            var (e, f) = (linie[i] - linie[i - 1], linie[i + 1] - linie[i]);
            float le = e.Length(), lf = f.Length();
            if (le < 1e-3f || lf < 1e-3f || V.Dot(e / le, f / lf) > 0.9f) { eck.Add(linie[i]); continue; }
            float schnitt = Math.Min(8, Math.Min(le, lf) * 0.45f);
            eck.Add(linie[i] - e / le * schnitt);
            eck.Add(linie[i] + f / lf * schnitt);
        }
        eck.Add(linie[^1]);
        var punkte = new List<V> { eck[0] };
        for (int i = 1; i < eck.Count; i++)
        {
            float l = V.Distance(eck[i - 1], eck[i]);
            int n = Math.Max(1, (int)MathF.Ceiling(l));
            for (int k = 1; k <= n; k++) punkte.Add(V.Lerp(eck[i - 1], eck[i], k / (float)n));
        }
        float luft = UmfahrtLuft(_breite);
        var meter = 0f;
        var nah = new R[punkte.Count][];
        var schieben = new bool[punkte.Count];
        for (int i = 0; i < punkte.Count; i++)
        {
            if (i > 0) meter += V.Distance(punkte[i - 1], punkte[i]);
            schieben[i] = i > 0 && i < punkte.Count - 1 && meter >= ab - 3;
            nah[i] = schieben[i] ? Nahe(umfeld, punkte[i], punkte[i], luft + 12) : [];
        }
        static float Frei(R[] feld, V p) => feld.Length == 0 ? float.MaxValue : feld.Min(r => r.Abstand(p.X, p.Y));
        void Wegschieben()
        {
            for (int i = 0; i < punkte.Count; i++)
            {
                if (!schieben[i]) continue;
                var p = punkte[i];
                var start = p;
                for (int k = 0; k < 40 && Frei(nah[i], p) < luft && V.Distance(p, start) < 10; k++)
                {
                    const float h = 0.2f;
                    var g = new V(Frei(nah[i], p + new V(h, 0)) - Frei(nah[i], p - new V(h, 0)), Frei(nah[i], p + new V(0, h)) - Frei(nah[i], p - new V(0, h)));
                    if (g.LengthSquared() < 1e-8f) g = Quer(punkte[i + 1] - punkte[i - 1]);
                    p += V.Normalize(g) * 0.25f;
                }
                punkte[i] = p;
            }
        }
        Wegschieben();
        for (int runde = 0; runde < 3; runde++)
        {
            var glatt = punkte.ToArray();
            for (int i = 0; i < punkte.Count; i++)
                if (schieben[i])
                {
                    var summe = V.Zero;
                    int zahl = 0;
                    for (int k = Math.Max(0, i - 3); k <= Math.Min(punkte.Count - 1, i + 3); k++) { summe += glatt[k]; zahl++; }
                    punkte[i] = summe / zahl;
                }
            Wegschieben();
        }
        return punkte.ToArray();
    }

    /// <summary>Für Messungen: die zuletzt gefahrene Linie einer Umfahrt (nach <see cref="Ausweichlinie"/>).</summary>
    internal static V[]? LetzteLinie;

    /// <summary>So viel Luft (Meter) hält die Linie der Umfahrt zu Hindernissen: halbe Wagenbreite und 1,5 m.</summary>
    internal static float UmfahrtLuft(float breite) => breite / 2 + 1.5f;

    private bool Umfahren(List<Pose> pfad, V[] linie, float ab, IReadOnlyList<R> umfeld)
    {
        linie = LetzteLinie = Ausweichlinie(linie, ab, umfeld);
        var meter = new float[linie.Length];
        for (int i = 1; i < linie.Length; i++) meter[i] = meter[i - 1] + V.Distance(linie[i - 1], linie[i]);
        V Ort(float d)
        {
            d = Math.Clamp(d, 0, meter[^1]);
            int i = Array.BinarySearch(meter, d);
            if (i < 0) i = ~i;
            i = Math.Clamp(i, 1, linie.Length - 1);
            return V.Lerp(linie[i - 1], linie[i], (d - meter[i - 1]) / Math.Max(0.00001f, meter[i] - meter[i - 1]));
        }
        // Ecken (KW-7): Kein Stützpunkt näher als einen Bogen samt Luft an einer Ecke, sonst passt der Bogen nicht hinein und die Fahrt
        // schlägt eine Schleife (vorher 4 m: in der Greybox an jeder Ecke eine Schleife, in der sich die Reihe selbst kreuzte)
        var ecken = new List<float>();
        for (int i = 1; i + 1 < linie.Length; i++)
        {
            var (e, f) = (linie[i] - linie[i - 1], linie[i + 1] - linie[i]);
            if (e.LengthSquared() > 1e-6f && f.LengthSquared() > 1e-6f && V.Dot(V.Normalize(e), V.Normalize(f)) < 0.94f) ecken.Add(meter[i]);
        }
        float eckluft = _radius + 3;
        int fehl = 0;
        for (float d = ab; d < meter[^1] - 6; d += 12)
        {
            if (ecken.FirstOrDefault(m => Math.Abs(m - d) < eckluft, -1) is var ecke and >= 0) { d = ecke + eckluft + 0.05f - 12; continue; } // hinter der Ecke weiter (+5 cm: die Rundung darf nicht wieder auf die Ecke fallen)
            var mitte = Gerade(Ort(d), V.Normalize(Ort(d + 3) - Ort(d - 3)));
            // Liegt der Stützpunkt in einem Hindernis (Stand, Brunnen auf der Linie über den Platz) oder ist er nicht erreichbar, auch etwas daneben versuchen (KW-7)
            bool frei = false, erreicht = false;
            foreach (float seit in new[] { 0f, 2.5f, -2.5f, 4.5f, -4.5f })
            {
                var z = mitte with { Ort = mitte.Ort + Quer(Richtung(mitte.Winkel)) * seit };
                if (!Frei(Gerade(z), Nahe(umfeld, z.Ort, z.Ort, 6))) continue;
                frei = true;
                if (erreicht = Fahrt(pfad, z, Nahe(umfeld, Zug(pfad[^1]), z.Ort, 10), 3000)) break;
            }
            if (!frei) { d -= 6; continue; } // ganz im Stand: 6 m weiter
            if (erreicht) { fehl = 0; continue; }
            if (++fehl < 3) { d -= 6; continue; } // nicht erreichbar: 6 m weiter vorn versuchen
            Umfahrtfehler = $"Stützpunkt bei {d:F0}/{meter[^1]:F0} m {mitte.Ort} nicht erreicht von {Zug(pfad[^1])}";
            return false;
        }
        Umfaehrt = true;
        return true;
    }

    // In einer engen Schleife darf der erste nicht schon vor dem dritten
    // kreuzen. Dessen geschätzte Position auf derselben Bahn mitprüfen.
    private float _reihe;
    private bool ReiheFrei(List<Pose> pfad, int ab)
    {
        float schritt = (Laenge + 0.78f) * 1.09f;
        for (float d = schritt * 2.12f; d <= _reihe * 1.18f; d += schritt)
        {
            int von = ab - 1;
            float weg = 0;
            while (von > 0 && weg < d) { weg += Weg(pfad[von], pfad[von - 1]); von--; }
            for (int j = ab; j < pfad.Count; j++)
            {
                weg += Weg(pfad[j], pfad[j-1]);
                while (weg > d + 0.1f && von < j) { weg -= Weg(pfad[von], pfad[von+1]); von++; }
                if (weg > d - 0.25f && Beruehrt(pfad[j],this,pfad[von],0.1f)) return false;
            }
        }
        return true;
    }

    private static Ziel Gerade(V ort, V v) => new(ort, Kurs(v));
    private Pose Gerade(Ziel z) => Stellung(z.Ort, z.Winkel, z.Winkel, z.Winkel);
    private float Weg(Pose p, Pose q) => V.Distance(Zug(p), Zug(q));
    private static R[] Nahe(IReadOnlyList<R> feld, V a, V b, float rand) =>
        feld.Where(r => Math.Abs(r.X - (a.X + b.X) / 2) < Math.Abs(a.X - b.X) / 2 + r.HalbU + r.HalbV + rand &&
                          Math.Abs(r.Z - (a.Y + b.Y) / 2) < Math.Abs(a.Y - b.Y) / 2 + r.HalbU + r.HalbV + rand).ToArray();

    private int Davor(List<Pose> pfad, int ab, float rest)
    {
        while (ab > 0 && rest > 0.001f)
        {
            rest -= Weg(pfad[ab], pfad[ab - 1]);
            ab--;
        }
        return ab;
    }

    // Die letzten Meter vor dem Ende gerade ausrichten, ohne die Räder rutschen zu lassen: Nur der kleine Rest zur Sollrichtung wird
    // gleichmäßig über die Strecke verteilt (die Fahrt davor läuft lang genug gerade, damit er klein ist).
    private void Ausrichten(List<Pose> pfad, int ende, float winkel, float laenge, Ziel? alt = null, int ab = 0)
    {
        if (_alt && alt is { } z)
        {
            // Alte Fahrt, wie bisher (Strecken): die Lage am Ende ist genau die Gerade.
            float rest1 = 0;
            for (int i = pfad.Count - 1; i > 0 && rest1 < 6; i--)
            {
                var p = pfad[i];
                float g = rest1 / 6;
                float kurs = p.Winkel + p.Blick;
                float d = kurs - g * p.Blick;
                pfad[i] = rest1 == 0 ? Gerade(z) : Stellung(Zug(p), kurs, d, d + g * p.Knick);
                rest1 += V.Distance(Zug(p), Zug(pfad[i - 1]));
            }
            return;
        }
        if (_alt)
        {
            // Alte Fahrt (letzte Stufe): Deichsel und Kasten gleiten über die Strecke in die Gerade, die Räder rutschen dabei.
            float rest0 = 0;
            for (int i = ende; i >= 0 && rest0 < laenge; i--)
            {
                var p = pfad[i];
                float g = Math.Clamp(rest0 / laenge, 0, 1);
                float d = p.Kurs - g * (p.Lauf ?? p.Blick);
                pfad[i] = Stellung(Zug(p), p.Kurs, d, d + g * p.Knick);
                if (i > 0) rest0 += V.Distance(Zug(p), Zug(pfad[i - 1]));
            }
            return;
        }
        var e = pfad[ende];
        // Rollend einlenken (KW-4): die Achse fährt eine glatte Bahn bis genau in die Endlage, die Räder rutschen nicht. Nur wenn das nicht frei geht, wie bisher drehen.
        // Endlage genau (Schleife zurück an den Anfang der Bahn), sonst die Gerade am erreichten Zugpunkt
        var endlage = alt is { } genau ? Gerade(genau) : Gerade(new Ziel(Zug(e), winkel));
        foreach (float faktor in new[] { 1f, 1.5f, 2f, 2.6f, 0.7f, 0.5f, 0.35f })
            foreach (float zusatz in new[] { 0f, 0.7f, 1.6f })
                if (Einlenken(pfad, ende, endlage, laenge * faktor + zusatz, _feld, ab)) return;
        // Am Halt muss die Lage nicht genau gerade sein: beim Drehschemel bleibt der Wagen bei größerem Rest so stehen, wie er gerollt ist (nichts rutscht)
        if (alt is null && ab != _andockAb && _radstand > 0 && Math.Max(Math.Abs(Drehung(e.Winkel, winkel)), Math.Abs(Drehung(e.Winkel + e.Knick, winkel))) > 0.02f) return;
        Gedreht++;
        float dd = Drehung(e.Winkel, winkel), dk = Drehung(e.Winkel + e.Knick, winkel);
        // Drehen am Platz schiebt die Räder quer: dann lieber die nächste Stufe der Bogenweite versuchen (Planen)
        if (Math.Max(Math.Abs(dd), Math.Abs(dk)) > 0.02f) _notbehelf = true;
        float rest = 0;
        for (int i = ende; i >= 0 && rest < laenge; i--)
        {
            var p = pfad[i];
            float w = 1 - Math.Clamp(rest / laenge, 0, 1);
            pfad[i] = Stellung(Zug(p), p.Kurs, p.Winkel + w * dd, p.Winkel + p.Knick + w * dk);
            if (i > 0) rest += V.Distance(Zug(p), Zug(pfad[i - 1]));
        }
    }

    // Hindernisse für Einlenken (das Feld der letzten Fahrt); leer = keine Prüfung.
    private IReadOnlyList<R> _feld = [];
    // Nur vor dem Hof weiter zurück einlenken; am Halt und in der Schleife verschöbe ein längeres Stück die Plätze der Reihe gegeneinander.
    private int _andockAb = -1;
    /// <summary>Nur für Messungen: wie oft rollend eingelenkt bzw. noch gedreht wurde.</summary>
    internal static int Eingelenkt, Gedreht;
    /// <summary>Nur für Messungen: Handkarren-Wenden auf der Stelle je Drehwinkel (Grad) und Wenden mit Schleife (kein Platz zum Drehen).</summary>
    internal static readonly SortedDictionary<int, int> AmPlatz = new();
    internal static int Schleife;
    /// <summary>Nur für Messungen: woran das Drehen auf der Stelle scheiterte (drehen, fahrt, einlenken), je Versuch.</summary>
    internal static readonly SortedDictionary<string, int> Grund = new();
    /// <summary>Nur für Messungen (KW-10): woran Einlenken scheiterte bzw. wie Andocken endete, je Versuch („hof …“ vor dem Hof, „weg …“ sonst).</summary>
    internal static readonly SortedDictionary<string, int> Einlenkgrund = new();
    private static void Zaehlen(string grund) => Einlenkgrund[grund] = Einlenkgrund.GetValueOrDefault(grund) + 1;
    // Leitpunkt der Kinematik: die Hinterachse (beim Drehschemel), sonst die einzige Achse. Fährt er eine glatte Bahn, folgen
    // Vorderachse, Deichsel und Zugpunkt daraus (flacher Ausgang des Anhängers): keine Achse rutscht seitlich.
    private V Leitpunkt(Pose p) => Achse(p) - p.Wagen * _radstand;

    /// <summary>
    /// Ersetzt die Bahn ab etwa <paramref name="laenge"/> Metern vor <paramref name="ende"/> bis <paramref name="ende"/> durch eine rollende Bahn, die genau in
    /// <paramref name="ziel"/> endet (Quintik des Leitpunkts: Lage, Richtung und Krümmung am Anfang wie bisher, am Ende gerade). Gibt false zurück
    /// (Bahn unverändert), wenn die Bahn nicht frei ist, das Pferd zu schnell drehen müsste oder der Kasten mehr als 40 Grad knickt.
    /// </summary>
    private bool Einlenken(List<Pose> pfad, int ende, Pose ziel, float laenge, IReadOnlyList<R> feld, int ab)
    {
        string ort = ab == _andockAb ? "hof " : "weg ";
        bool Nein(string grund) { Zaehlen(ort + grund); return false; }
        int anfang = Davor(pfad, ende, laenge);
        if (anfang >= ende || anfang < ab || NurAlteFahrt) return Nein("zu kurz");
        var a = pfad[anfang];
        var p0 = Leitpunkt(a);
        var p1 = Leitpunkt(ziel);
        float kurs0 = a.Winkel + a.Knick, kurs1 = ziel.Winkel + ziel.Knick;
        // Krümmung des Leitpunkts am Anfang: Einachser aus dem Lauf des Zugpunkts gegen die Deichsel, Drehschemel aus dem Knick
        float k0 = _radstand > 0 ? -MathF.Tan(a.Knick) / _radstand : MathF.Tan(Math.Clamp(a.Lauf ?? a.Blick, -1.3f, 1.3f)) / _deichsel;
        float sehne = V.Distance(p0, p1);
        if (sehne < 0.5f) return Nein("sehne");
        var t0 = Richtung(kurs0);
        var t1 = Richtung(kurs1);
        if (V.Dot(p1 - p0, t0) < 0.2f * sehne || V.Dot(p1 - p0, t1) < 0.2f * sehne) return Nein("richtung");
        // Quintische Hermite-Basis (Lage, erste und zweite Ableitung an beiden Enden), in doppelter Genauigkeit und um p0 verschoben:
        // die Richtungen kommen aus den Ableitungen, nicht aus Differenzen (sonst verstärkt die Deichsel das Rundungsrauschen).
        double qx = p1.X - p0.X, qz = p1.Y - p0.Y, s = sehne;
        double v0x = t0.X * s, v0z = t0.Y * s, v1x = t1.X * s, v1z = t1.Y * s;
        double a0x = -t0.Y * k0 * s * s, a0z = t0.X * k0 * s * s;
        (double X, double Z, double DX, double DZ, double AX, double AZ) Bahn(double u)
        {
            double u2 = u * u, u3 = u2 * u, u4 = u3 * u, u5 = u4 * u;
            double hv0 = u - 6 * u3 + 8 * u4 - 3 * u5, ha0 = 0.5 * u2 - 1.5 * u3 + 1.5 * u4 - 0.5 * u5, hp1 = 10 * u3 - 15 * u4 + 6 * u5, hv1 = -4 * u3 + 7 * u4 - 3 * u5;
            double dv0 = 1 - 18 * u2 + 32 * u3 - 15 * u4, da0 = u - 4.5 * u2 + 6 * u3 - 2.5 * u4, dp1 = 30 * u2 - 60 * u3 + 30 * u4, dv1 = -12 * u2 + 28 * u3 - 15 * u4;
            double av0 = -36 * u + 96 * u2 - 60 * u3, aa0 = 1 - 9 * u + 18 * u2 - 10 * u3, ap1 = 60 * u - 180 * u2 + 120 * u3, av1 = -24 * u + 84 * u2 - 60 * u3;
            return (v0x * hv0 + a0x * ha0 + qx * hp1 + v1x * hv1, v0z * hv0 + a0z * ha0 + qz * hp1 + v1z * hv1,
                    v0x * dv0 + a0x * da0 + qx * dp1 + v1x * dv1, v0z * dv0 + a0z * da0 + qz * dp1 + v1z * dv1,
                    v0x * av0 + a0x * aa0 + qx * ap1 + v1x * av1, v0z * av0 + a0z * aa0 + qz * ap1 + v1z * av1);
        }
        // Lage des Gespanns beim Bahnparameter u: Kasten, Vorderachse, Deichsel, Zugpunkt (Zugpunkt relativ zu p0)
        (double Kasten, double Deichsel, double ZX, double ZZ) Gespann(double u)
        {
            var b = Bahn(u);
            double v = Math.Sqrt(b.DX * b.DX + b.DZ * b.DZ);
            double kasten = Math.Atan2(b.DZ, b.DX), k = (b.DX * b.AZ - b.DZ * b.AX) / (v * v * v);
            double deichsel = kasten + Math.Atan(_radstand * k);
            double fx = b.X + Math.Cos(kasten) * _radstand, fz = b.Z + Math.Sin(kasten) * _radstand;
            return (kasten, deichsel, fx + Math.Cos(deichsel) * _deichsel, fz + Math.Sin(deichsel) * _deichsel);
        }
        int n = Math.Max(8, (int)MathF.Ceiling(sehne * 1.6f / 0.05f));
        var neu = new List<Pose>(n);
        var vorher = a;
        float Gang(double u, double h) { var (v, w) = (Gespann(u - h), Gespann(u + h)); return (float)Math.Atan2(w.ZZ - v.ZZ, w.ZX - v.ZX); }
        // Nur die Gangrichtung des Pferds (nicht die Lage des Wagens) auf den ersten und letzten 1,5 m an die Nachbarbahn angleichen
        float vorn0 = Drehung(Gang(0, 0.25 / n), a.Kurs), hinten1 = Drehung(Gang(1, 0.25 / n), ziel.Kurs);
        float gesamt = 0;
        { var z0 = Gespann(0); for (int i = 1; i <= n; i++) { var z1 = Gespann((double)i / n); gesamt += (float)Math.Sqrt((z1.ZX - z0.ZX) * (z1.ZX - z0.ZX) + (z1.ZZ - z0.ZZ) * (z1.ZZ - z0.ZZ)); z0 = z1; } }
        float gefahren = 0;
        for (int i = 1; i <= n; i++)
        {
            double u = (double)i / n, h = 0.25 / n;
            var g = Gespann(u);
            if (_radstand > 0 && Math.Abs(g.Deichsel - g.Kasten) > WagenGrenze) return Nein("knick");
            var zug = new V((float)(p0.X + g.ZX), (float)(p0.Y + g.ZZ));
            gefahren += V.Distance(zug, Zug(vorher));
            float kurs = Gang(u, h) + vorn0 * Math.Max(0, 1 - gefahren / 1.5f) + hinten1 * Math.Max(0, 1 - (gesamt - gefahren) / 1.5f);
            var p = i == n ? ziel : Stellung(zug, kurs, (float)g.Deichsel, (float)g.Kasten);
            // Das Pferd dreht sich höchstens um ein Drittel Bogenmaß je Meter (wie die Wendebahn): seinen Blick nachführen, solange er
            // höchstens 30 Grad gegen die Deichsel steht; es geht immer vorwärts.
            float weg = V.Distance(Zug(p), Zug(vorher)), erlaubt = weg * 0.97f / (_deichsel < 3 ? _deichsel * 0.95f : 3f);
            float tier = Kurs(vorher.Tier), soll = Kurs(p.Tier);
            if (Math.Abs(Drehung(tier, soll)) > erlaubt)
            {
                float blick = Drehung(p.Winkel, tier + Math.Clamp(Drehung(tier, soll), -erlaubt, erlaubt));
                if (i == n || Math.Abs(blick) > 0.52f) return Nein(i == n ? "drehrate ende" : "drehrate blick");
                p = p with { Blick = blick };
            }
            if (V.Dot(Zug(p) - Zug(vorher), (vorher.Tier + p.Tier) / 2) <= 0) return Nein("rueckwaerts");
            if (feld.Count > 0 && !Frei(p, feld)) return Nein(i == n ? "frei ende" : !Frei(pfad[Math.Min(ende, anfang + (int)Math.Round(u * (ende - anfang)))], feld) ? "frei alt auch" : u < 0.34 ? "frei anfang" : u < 0.67 ? "frei mitte" : "frei hinten");
            neu.Add(p);
            vorher = p;
        }
        // Die Reihe misst ihre Plätze auf der Bahn ab: außer vor dem Hof darf die Bahn nicht kürzer werden.
        float alt = 0, jetzt = 0;
        for (int i = anfang + 1; i <= ende; i++) alt += Weg(pfad[i - 1], pfad[i]);
        for (int i = 0; i < neu.Count; i++) jetzt += Weg(i == 0 ? a : neu[i - 1], neu[i]);
        if (ab != _andockAb && jetzt < alt - 0.05f) return Nein("kuerzer");
        Zaehlen(ort + "ok");
        pfad.RemoveRange(anfang + 1, ende - anfang);
        pfad.InsertRange(anfang + 1, neu);
        Eingelenkt++;
        return true;
    }

    // Am Ziel gerade ausrichten, dann die letzten Meter langsam zurücksetzen.
    private void Andocken(List<Pose> pfad, Pose park, IReadOnlyList<R> feld, R[] belegt)
    {
        int anfang0 = _andockAb = pfad.Count - 1;
        var ort = Zug(park);
        float rangieren = _deichsel > 3 ? 2.85f : 1.4f;
        var ziel = new Ziel(ort + park.Vor * rangieren, park.Winkel);
        var nah = Nahe(feld, Zug(pfad[^1]), ort, 14);
        string art = "auslauf 14";
        if (!(!_alt && (Fahrt(pfad, ziel, nah, 1600, 14) || (art = "auslauf 9") != null && Fahrt(pfad, ziel, nah, 1600, 9))) &&
            (art = "auslauf 4") != null && !Fahrt(pfad, ziel, nah, 1600, 4) && (art = "auslauf 1") != null && !Fahrt(pfad, ziel, nah, 3000, 1))
        {
            art = "belegt 9";
            if (!Fahrt(pfad, ziel, belegt, 2000, 9))
            {
                art = "seitlich";
                // Seitlich an den belegten Buchten vorbei und von hinten einfädeln.
                int vor = pfad.Count;
                foreach (float seite in new[] { -12f, 12f, -16f, 16f })
                {
                    pfad.RemoveRange(vor, pfad.Count - vor);
                    var a = Gerade(ort - park.Vor * 14 + Quer(park.Vor) * seite, -park.Vor);
                    if (Fahrt(pfad, a, belegt, 500) && Fahrt(pfad, ziel, belegt, 900, 24))
                    {
                        _weit = _notbehelf = true;
                        break;
                    }
                }
                if (V.DistanceSquared(Zug(pfad[^1]), ziel.Ort) > 0.01f)
                {
                    pfad.RemoveRange(vor, pfad.Count - vor);
                    _notbehelf = true;
                    art = "ohne feld";
                    Fahrt(pfad, ziel, [], 0, 9);
                }
            }
        }
        if (!_alt)
        {
            var e0 = pfad[^1];
            float rest = Math.Max(Math.Abs(Drehung(e0.Winkel, park.Winkel)), Math.Abs(Drehung(e0.Winkel + e0.Knick, park.Winkel))) * 180 / MathF.PI;
            Zaehlen($"andocken {art}, Rest {(rest < 2 ? "<2" : rest < 10 ? "2-10" : rest < 30 ? "10-30" : ">30")} Grad");
        }
        int gedreht0 = Gedreht;
        bool notbehelf0 = _notbehelf;
        Ausrichten(pfad, pfad.Count - 1, park.Winkel, 7, ab: anfang0);
        if (!_alt && !_ohneEinfahren && Gedreht > gedreht0)
        {
            // KW-10: Statt am Ende auf den Rädern zu drehen, die Einfahrt rückwärts aus der Endlage planen. Gelingt das nicht, bleibt die alte Bahn.
            var alt = pfad.GetRange(anfang0 + 1, pfad.Count - anfang0 - 1);
            bool notbehelf1 = _notbehelf;
            pfad.RemoveRange(anfang0 + 1, pfad.Count - anfang0 - 1);
            _notbehelf = notbehelf0;
            // Einachser: die Nachbarn im Hof (mit Polster) mit gewöhnlicher Luft wie den Hintermann prüfen, nicht mit der Luft der Marktstände
            // (ihre Rechtecke sind so klein wie Stände; mit der Standluft wäre schon die Endlage neben dem Nachbarn nicht frei). Der Drehschemel hat ohnehin gewöhnliche Luft.
            bool einachser = _radstand == 0;
            if (einachser) _hintermann = belegt;
            bool geplant;
            try { geplant = Einfahren(pfad, ziel, Nahe(einachser ? feld.Take(feld.Count - belegt.Length).ToArray() : feld, Zug(pfad[^1]), ort, 30), anfang0); }
            finally { _hintermann = []; }
            if (geplant) { Zaehlen("andocken rueckwaerts geplant"); _eingefahren = true; }
            else
            {
                pfad.RemoveRange(anfang0 + 1, pfad.Count - anfang0 - 1);
                pfad.AddRange(alt);
                _notbehelf = notbehelf1;
                Zaehlen("andocken gedreht");
            }
        }
        else if (!_alt) Zaehlen("andocken eingelenkt");
        int ende = pfad.Count - 1;
        pfad[ende] = park with { Mitte = park.Mitte + park.Vor * rangieren };
        for (int i = 1; i <= 30; i++) pfad.Add(Zwischen(pfad[ende], park, i / 30f));
    }

    /// <summary>
    /// Einfahrt in den Hof rückwärts aus der Endlage geplant (KW-10): Der Leitpunkt fährt vom Anschlusspunkt J auf der Gasse einen Bogen mit
    /// Klothoiden an beiden Enden und danach gerade in die Endlage <paramref name="ziel"/>; der Wagen folgt ihm rollend, Deichsel und Zugpunkt
    /// ergeben sich aus seiner Bahn. Bis J fährt das Gespann wie bisher (Fahrt mit Auslauf, dann gerade ausrichten auf der freien Gasse).
    /// </summary>
    private bool Einfahren(List<Pose> pfad, Ziel ziel, IReadOnlyList<R> feld, int ab)
    {
        var start = pfad[^1];
        var ende = Gerade(ziel);
        var lf = Leitpunkt(ende);
        float d = _deichsel;
        // Halbmesser des Leitpunkts zu den Bögen des Zugpunkts (Zugpunkt läuft im Abstand Radstand + Deichsel vor ihm)
        // (höchstens etwa 50 Grad Lauf des Zugpunkts gegen die Deichsel: Leitpunkt-Halbmesser mindestens 0,84 Deichseln)
        var radien = _radien.Select(rz => Math.Max(0.84f * d, MathF.Sqrt(Math.Max(rz * rz - _radstand * _radstand - d * d, rz * rz / 4)))).Distinct().ToList();
        radien.Add(radien.Max() * 1.5f);
        var kandidaten = new List<(float Kosten, List<(V P, float W, float K)> Bahn)>();
        foreach (float gerade in new[] { 1.5f, 4f, 8f })
        foreach (int grad in new[] { 0, 20, 40, 60, 80, 100, 120, 140, 160, 180 })
        foreach (int sinn in grad == 0 ? new[] { 1 } : Drehsinn)
        foreach (float r in grad == 0 ? new List<float> { radien[0] } : radien)
        foreach (float klothoide in grad == 0 ? new[] { 0f } : new[] { 0.8f, 1.6f })
        {
            var bahn = Leitbahn(lf, ziel.Winkel, gerade, sinn * grad * MathF.PI / 180, r, klothoide * r, grad == 0 ? 2 : 1);
            if (!LeitbahnFrei(bahn, feld)) continue;
            var j = bahn[0];
            var zj = Zug(GespannAus(j.P, j.W, 0, j.W));
            var diff = zj - Zug(start);
            float laenge = (bahn.Count - 1) * Leitschritt;
            kandidaten.Add((laenge + diff.Length() + _radius * (Math.Abs(Drehung(start.Kurs, Kurs(diff))) + Math.Abs(Drehung(Kurs(diff), j.W))) * 0.65f, bahn));
        }
        int versuche = 0;
        foreach (var (_, bahn) in kandidaten.OrderBy(k => k.Kosten))
        {
            if (versuche++ >= 6) break;
            var j = bahn[0];
            var zielJ = new Ziel(Zug(GespannAus(j.P, j.W, 0, j.W)), j.W);
            var stueck = Leitfahrt(bahn, ende);
            if (stueck is null) { Zaehlen("einfahren pferd"); continue; }
            bool da = V.DistanceSquared(Zug(start), zielJ.Ort) < 0.0001f && Math.Abs(Drehung(start.Winkel, zielJ.Winkel)) < 0.001f && Math.Abs(start.Knick) < 0.001f;
            foreach (float auslauf in da ? new[] { 0f } : new[] { 14f, 9f, 6f })
            {
                pfad.RemoveRange(ab + 1, pfad.Count - ab - 1);
                if (!da)
                {
                    if (!Fahrt(pfad, zielJ, feld, 1600, auslauf)) { Zaehlen("einfahren fahrt"); continue; }
                    // Bis J muss das Gespann rollend gerade werden (Einlenken); nur ein kleiner Rest (unter einem halben Grad) darf noch gedreht werden.
                    var e = pfad[^1];
                    float rest = Math.Max(Math.Abs(Drehung(e.Winkel, zielJ.Winkel)), Math.Abs(Drehung(e.Winkel + e.Knick, zielJ.Winkel)));
                    int gedreht = Gedreht;
                    Ausrichten(pfad, pfad.Count - 1, zielJ.Winkel, 7, zielJ, ab);
                    if (Gedreht > gedreht && rest > 0.009f) { Zaehlen("einfahren rest"); continue; }
                }
                pfad[^1] = Gerade(zielJ);
                pfad.AddRange(stueck);
                return true;
            }
        }
        Zaehlen(kandidaten.Count == 0 ? "einfahren kein freier bogen" : "einfahren erfolglos");
        return false;
    }

    private const float Leitschritt = 0.08f;
    // Einfahren abgeschaltet (zweiter Versuch der Reihe, GruppePlanen) bzw. in dieser Planung benutzt
    private bool _ohneEinfahren, _eingefahren;

    // Leitpunktbahn rückwärts aus der Endlage (Lage, Richtung): gerade, Klothoide, Bogen, Klothoide, gerade; Rückgabe in Fahrtrichtung (J zuerst).
    private static List<(V P, float W, float K)> Leitbahn(V ende, float winkel, float gerade, float drehung, float r, float klothoide, float vorlauf)
    {
        float kappa = drehung == 0 ? 0 : MathF.Sign(drehung) / r;
        float bogen = drehung == 0 ? 0 : Math.Abs(drehung) * r - klothoide;
        if (bogen < 0) { klothoide = Math.Abs(drehung) * r / 2; bogen = 0; }
        float gesamt = gerade + 2 * klothoide + bogen + vorlauf;
        float K(float s) => s < gerade ? 0 : s < gerade + klothoide ? kappa * (s - gerade) / klothoide :
            s < gerade + klothoide + bogen ? kappa : s < gerade + 2 * klothoide + bogen ? kappa * (gerade + 2 * klothoide + bogen - s) / klothoide : 0;
        int n = Math.Max(1, (int)MathF.Ceiling(gesamt / Leitschritt));
        float h = gesamt / n;
        double x = ende.X, y = ende.Y, w = winkel;
        var bahn = new List<(V, float, float)>(n + 1) { (ende, winkel, 0) };
        for (int i = 0; i < n; i++)
        {
            double km = K((i + 0.5f) * h), wm = w - km * h / 2;
            x -= Math.Cos(wm) * h;
            y -= Math.Sin(wm) * h;
            w -= km * h;
            bahn.Add((new V((float)x, (float)y), (float)w, K((i + 1) * h)));
        }
        bahn.Reverse();
        return bahn;
    }

    // Lage des Gespanns aus dem Leitpunkt (Lage, Kastenrichtung, Krümmung); kurs = Gangrichtung des Zugpunkts.
    private Pose GespannAus(V leit, float kasten, float k, float? kurs = null)
    {
        float deichsel = kasten + MathF.Atan(_radstand * k);
        var zug = leit + Richtung(kasten) * _radstand + Richtung(deichsel) * _deichsel;
        return Stellung(zug, kurs ?? deichsel, deichsel, kasten);
    }

    private bool LeitbahnFrei(List<(V P, float W, float K)> bahn, IReadOnlyList<R> feld)
    {
        // Von der Endlage her prüfen: im engen Hof scheitern die meisten Bahnen früh
        for (int i = bahn.Count - 1; i >= 0; i -= 2)
        {
            var b = bahn[i];
            if (_radstand > 0 && Math.Abs(MathF.Atan(_radstand * b.K)) > WagenGrenze - 0.05f) return false;
            if (!Frei(GespannAus(b.P, b.W, b.K), feld)) return false;
        }
        return Frei(GespannAus(bahn[0].P, bahn[0].W, 0), feld);
    }

    // Die Lagen längs der Leitpunktbahn, mit Pferdeblick wie in Einlenken (höchstens 30 Grad, Drehrate begrenzt); null, wenn das Pferd es nicht schafft.
    private List<Pose>? Leitfahrt(List<(V P, float W, float K)> bahn, Pose ende)
    {
        var zuege = bahn.Select(b => Zug(GespannAus(b.P, b.W, b.K))).ToArray();
        var neu = new List<Pose>(bahn.Count);
        var vorher = GespannAus(bahn[0].P, bahn[0].W, 0, bahn[0].W);
        for (int i = 1; i < bahn.Count; i++)
        {
            var b = bahn[i];
            var t = zuege[Math.Min(i + 1, zuege.Length - 1)] - zuege[i - 1];
            float kurs = i == bahn.Count - 1 ? ende.Kurs : Kurs(t);
            var p = i == bahn.Count - 1 ? ende : GespannAus(b.P, b.W, b.K, kurs);
            // etwas Rand zur Grenze der Wendebogen-Prüfung: zwischen zwei Lagen wird gerade (Sehne) gemessen
            float weg = V.Distance(Zug(p), Zug(vorher)), erlaubt = weg * 0.88f / (_deichsel < 3 ? _deichsel * 0.95f : 3f);
            float tier = Kurs(vorher.Tier), soll = Kurs(p.Tier);
            if (Math.Abs(Drehung(tier, soll)) > erlaubt)
            {
                float blick = Drehung(p.Winkel, tier + Math.Clamp(Drehung(tier, soll), -erlaubt, erlaubt));
                if (i == bahn.Count - 1 || Math.Abs(blick) > 0.52f) return null;
                p = p with { Blick = blick };
            }
            if (V.Dot(Zug(p) - Zug(vorher), (vorher.Tier + p.Tier) / 2) <= 0) return null;
            neu.Add(p);
            vorher = p;
        }
        return neu;
    }

    internal void Planen(V[] weg, float spur, V hofAchse, V hof, float wende, float rueckstand, float reihe,
        IReadOnlyList<R> umfeld, IReadOnlyList<R> hofreihe, V? nachbar = null, int mindestStufe = 0, Umweg? umfahrt = null, bool reiheRollt = false)
    {
        _umweg = umfahrt;
        // Pferdekarren (auch Drehschemel-Reihen) fahren immer mit rollenden Achsen: kein Rückfall auf die alte gleitende Fahrt.
        // Nur die Vorher-Messung (NurAlteFahrt) fährt die alte Art; der Handkarren rollt seit KW-4 ebenfalls.
        int letzte = _radien.Length == 0 ? 0 : _radien.Length - 1;
        // Offen (Umfahrt fehlt noch): Mehrere Drehschemelwagen hintereinander (8,5 m lang, Bögen ab 5,5 m) finden in der Rückfahrt der Wendeschleifen
        // keine gemeinsame rollende Bahn (Wagen blockieren sich gegenseitig, Köln Heumarkt <21,5|110>, Alter Markt, Greybox Marktplatz <-15,5|6>):
        // Nur sie fahren noch die alte Art.
        bool dreiGross = _radstand > 0 && reihe > 0.5f * (Laenge + 0.78f) && umfahrt is null && !reiheRollt;
        if (NurAlteFahrt || dreiGross) mindestStufe = letzte = _radien.Length;
        mindestStufe = Math.Min(mindestStufe, letzte);
        for (int stufe = mindestStufe; stufe <= letzte; stufe++)
        {
            _alt = _radien.Length == 0 || NurAlteFahrt || dreiGross;
            (_radius, Stufe, _notbehelf) = (_alt ? _radiusAlt : _radien[stufe], stufe, false);
            PlanenMit(weg, spur, hofAchse, hof, wende, rueckstand, reihe, umfeld, hofreihe, nachbar);
            if (!_notbehelf) break;
        }
        Notbehelf = _notbehelf;
    }

    // Punkt d Meter vom Weganfang (der Weg als Polylinie mit den aufsummierten Metern)
    private static V PunktAmWeg(V[] weg, float[] meter, float d)
    {
        int i = Array.BinarySearch(meter, d);
        if (i < 0) i = ~i;
        i = Math.Clamp(i, 1, weg.Length - 1);
        return V.Lerp(weg[i - 1], weg[i], (d - meter[i - 1]) / Math.Max(0.00001f, meter[i] - meter[i - 1]));
    }
    private static V HofRichtung(V hofAchse, V hof, V gasse) => V.Dot(hofAchse, gasse - hof) < -1 ? -hofAchse : hofAchse;
    private Pose HofLage(V hofAchse, V hof) => Gerade(Gerade(hof + hofAchse * _deichsel, hofAchse));
    private static float[] WegMeter(V[] weg)
    {
        var meter = new float[weg.Length];
        for (int i = 1; i < weg.Length; i++) meter[i] = meter[i - 1] + V.Distance(weg[i - 1], weg[i]);
        return meter;
    }

    /// <summary>
    /// KW-11: Die Lage, in der die Hinfahrt am Hof beginnt (<see cref="Hof"/> nach <see cref="Planen"/> mit denselben Angaben), ohne zu planen. Solange die Planung
    /// im Hintergrund rechnet, steht der Wagen genau dort; der Plan holt ihn dann ohne Sprung ab. Null auf kurzen Wegen: Dort beginnt die Fahrt auf der Gasse.
    /// </summary>
    internal Pose? Hofstellung(V[] weg, V hofAchse, V hof, float wende, float reihe)
    {
        var meter = WegMeter(weg);
        var laenge = meter[^1];
        if (laenge < Math.Max(48, reihe + wende + 27)) return null;
        float anfang = laenge - wende + _deichsel - 23;
        return HofLage(HofRichtung(hofAchse, hof, PunktAmWeg(weg, meter, laenge - anfang - wende + _deichsel)), hof);
    }

    /// <summary>
    /// KW-12: Das Umfeld für die Planung ohne die Sperrflächen, in denen ein Hofplatz der Reihe liegt. Das ist das eigene Gebäude des Betriebs (im Umland die
    /// Klickfläche des Modells, die den Hof einschließt; Köln, Bauernhof an der Mühle: Hof 6 cm innen). Einem Hindernis, in dem er steht, kann kein Wagen
    /// ausweichen: Die Planung griff deshalb zur weitesten Bogenstufe und dockte mit 2 bis 4 cm Querdrift je 5 cm Zugweg an. Ebenso die Sperrfläche, in
    /// der die Mitte des Betriebs liegt (<paramref name="mitte"/>; Köln, Grube am Silberberg: Hof 0,9 m davor, 3 bis 7 cm Querdrift). Die Fahrprobe der
    /// Tests lässt die Häuser am Hof aus demselben Grund weg (KarrenWendeTests.Haeuser).
    /// </summary>
    internal static List<R> OhneEigenenHof(IReadOnlyList<R> umfeld, IReadOnlyList<V> hoefe, V? mitte = null) =>
        umfeld.Where(r => !hoefe.Any(h => r.Abstand(h.X, h.Y) < 0) && !(mitte is { } m && r.Abstand(m.X, m.Y) < 0)).ToList();

    /// <summary>
    /// KW-12: Die Hofreihe eines Umlandbetriebs, von Wagen zu Wagen 4 m entlang der x-Achse des Modells (<paramref name="modellX"/>), vom Anker
    /// (<paramref name="ankerX"/>, lokal) zur Mitte des Modells hin. Spiel (Stadtansicht.Umland) und Fahrprobe der Tests rechnen sie hier.
    /// </summary>
    internal static V UmlandReihe(V modellX, float ankerX) => V.Normalize(modellX) * (ankerX <= 0 ? 4 : -4);

    /// <summary>KW-12: Der Hofplatz des Wagens <paramref name="nummer"/> von <paramref name="anzahl"/> in einer Hofreihe; die Mitte der Reihe steht am Hof.</summary>
    internal static V Reihenplatz(V hof, V reihe, int nummer, int anzahl) => hof + reihe * (nummer - (anzahl - 1) / 2f);

    /// <summary>
    /// KW-12: Verläuft das erste Wegstück fast entlang der Hofreihe (Greybox)? Dann fahren die Wagen rechtwinklig aus ihren Buchten
    /// (Stadtansicht.KarrenHofPlaetze), sonst stehen sie entlang der Reihe mit Blick den Weg hinab.
    /// </summary>
    internal static bool AusBuchten(V reihe, V achse) => Math.Abs(V.Dot(V.Normalize(new V(-reihe.Y, reihe.X)), achse)) * reihe.Length() < 3;

    private void PlanenMit(V[] weg, float spur, V hofAchse, V hof, float wende, float rueckstand, float reihe,
        IReadOnlyList<R> umfeld, IReadOnlyList<R> hofreihe, V? nachbar)
    {
        _rangieren = float.PositiveInfinity;
        _seitengasse = _weit = _dreht = _eingefahren = false;
        Umfaehrt = false;
        _rueckstand = rueckstand;
        _hin.Clear();
        _heimweg.Clear();
        var meter = WegMeter(weg);
        var laenge = meter[^1];
        var v = V.Normalize(weg[^1] - weg[^2]);
        var halt = weg[^1] + v * (_deichsel - wende);
        _reihe = reihe;
        var reihenachse = Quer(hofAchse);
        var kurz = _kurz = laenge < Math.Max(48, reihe + wende + 27);
        float distanz = Math.Max(reihe * 1.09f + 12, Math.Min(laenge - 3, 35));
        if (kurz && !Frei(Gerade(Gerade(halt - v * (distanz + 10), v)), umfeld))
            distanz = reihe * 1.09f + 6;
        if (kurz && _deichsel < 3 && umfeld.Count > 15) distanz = Math.Max(26, distanz);
        V Punkt(float d) => kurz ? halt - v * d : PunktAmWeg(weg, meter, laenge - d - wende + _deichsel);
        Ziel Spur(float d, bool hin)
        {
            var kurs = V.Normalize(Punkt(d - 3) - Punkt(d + 3));
            return Gerade(Punkt(d), hin ? kurs : -kurs);
        }

        // Stützpunkte auf geraden Straßenstücken. Die Verbindungen runden
        // auch rechtwinklige Einmündungen ab.
        var strasse = new List<float>();
        float anfang = kurz ? distanz : laenge - wende + _deichsel - 23;
        // Pferdekarren (KW-7): kein Stützpunkt näher als einen Bogen samt Luft an einer Ecke (vorher 4 m), sonst passt der Bogen nicht hinein und
        // die Fahrt schlägt an der Ecke eine Schleife (Greybox: Drehschemel-Reihen kreuzten darin den eigenen Hintermann)
        float eck = _deichsel < 3 ? 4 : Math.Max(4, _radius + 3);
        for (float d = anfang; d > 13; d -= 16)
        {
            if (V.Distance(Punkt(d + eck), Punkt(d - eck)) < eck * 1.95f) { d += 15; continue; }
            strasse.Add(d);
        }
        if (strasse.Count == 0) strasse.Add(anfang);
        var start = Spur(strasse[0], true);
        var pfad = new List<Pose>();
        if (kurz) pfad.Add(Gerade(start));
        else
        {
            hofAchse = HofRichtung(hofAchse, hof, Punkt(anfang));
            pfad.Add(HofLage(hofAchse, hof));
            var platz = Nahe(umfeld, hof, start.Ort, 10).Concat(hofreihe).ToArray();
            // Die Nachbarn im Hof sind mit Polster belegt (HofBelegen); reicht der Platz damit nicht, ohne das Polster versuchen (nur die Luft von Frei bleibt).
            var knapp = Nahe(umfeld, hof, start.Ort, 10).Concat(hofreihe.Select(r => r with { HalbU = r.HalbU - 0.3f, HalbV = r.HalbV - 0.3f })).ToArray();
            if (!Fahrt(pfad, start, platz, 1400) && !Fahrt(pfad, start, hofreihe, 800) && !Fahrt(pfad, start, knapp, 1400))
            {
                _notbehelf = true;
                Fahrt(pfad, start, [], 0);
            }
        }

        if (_alt) Ausrichten(pfad, pfad.Count - 1, start.Winkel, 6, start);
        int einfahrt = pfad.Count - 1;
        void Anschluss(Ziel z)
        {
            var feld = Nahe(umfeld, Zug(pfad[^1]), z.Ort, 10);
            if (Fahrt(pfad, z, feld, 1000)) return;
            _notbehelf = true;
            Fahrt(pfad, z, [], 0);
        }
        foreach (float d in strasse.Skip(1)) Anschluss(Spur(d, true));

        var markt = Nahe(umfeld, halt, halt, 28);
        int vor = pfad.Count;
        int stop = 0;
        var aus = Spur(10, false);
        // Umfahrt (KW-6): vorwärts über das Gassennetz um den Block bzw. Platz zurück auf die Zufahrt, statt am Halt zu wenden
        float wiederAuf = -1;
        if (_umweg is not null && kurz) Grund["umf-kurz"] = Grund.GetValueOrDefault("umf-kurz") + 1;
        if (_umweg is { } umweg && !kurz)
        {
            float d0 = laenge - umweg.Meter - wende + _deichsel; // Stelle der Zufahrt, an der die Umfahrt wieder einbiegt (wie Punkt(d))
            pfad.RemoveRange(vor, pfad.Count - vor);
            var z = Gerade(halt, v);
            Umfahrtfehler = "Halt nicht erreicht";
            if (Fahrt(pfad, z, markt, 600))
            {
                int index = pfad.Count - 1;
                if (!_alt) Ausrichten(pfad, index, z.Winkel, 18, ab: vor);
                index = pfad.Count - 1;
                bool um = Umfahren(pfad, umweg.Punkte, V.Distance(weg[^1], halt) + 6, umfeld);
                if (!um) Grund["umf-weg"] = Grund.GetValueOrDefault("umf-weg") + 1;
                // Mündet die Umfahrt erst kurz vor dem Hof (KW-7: die Umfahrt kommt dort vorbei), fährt der Wagen von ihrem Ende gleich in den Hof
                if (um && umweg.Meter < 20) { stop = index; wiederAuf = laenge; Umfahrten++; }
                else if (um && (Umfahrtfehler = "Einmündung nicht erreicht") is not null && Fahrt(pfad, Spur(d0 + 8, false), Nahe(umfeld, Zug(pfad[^1]), Punkt(d0 + 8), 10), 2000))
                {
                    stop = index;
                    wiederAuf = d0 + 8;
                    Umfahrten++;
                }
            }
        }
        foreach (float seit in stop > 0 ? [] : new[] { 0f, -1.2f, 1.2f, -0.5f, 0.5f })
        {
            pfad.RemoveRange(vor, pfad.Count - vor);
            var z = Gerade(halt + Quer(v) * seit, v);
            if (!Fahrt(pfad, z, markt, 600)) continue;
            int index = pfad.Count - 1;
            if (!_alt) Ausrichten(pfad, index, z.Winkel, 18, ab: vor);
                index = pfad.Count - 1; // Einlenken kann die Zahl der Lagen ändern
            // Handkarren: auf der Stelle um die Achse drehen statt einer Schleife (KW-5)
            if (_deichsel < 3 && !_alt && !(kurz && reihe > 0.2f) && AmPlatzWenden(pfad, index, markt, v, aus, reihe)) { stop = index; break; }
            if (!Fahrt(pfad, aus, markt, 8500, 0, reihe * 1.12f + 16)) continue;
            stop = index;
            break;
        }
        if (stop == 0 && markt.Length > 15)
        {
            foreach (float winkel in new[] { -0.25f, 0.25f, -0.45f, 0.45f, 0f })
            {
                pfad.RemoveRange(vor, pfad.Count - vor);
                var z = new Ziel(halt + Quer(v) * (winkel * 2.4f), Kurs(v) + winkel);
                if (!Fahrt(pfad, z, markt, 1000)) continue;
                int index = pfad.Count - 1;
                if (!_alt) Ausrichten(pfad, index, z.Winkel, 18, ab: vor);
                index = pfad.Count - 1; // Einlenken kann die Zahl der Lagen ändern
                if (!Fahrt(pfad, aus, markt, 12000, 0, reihe + 13)) continue;
                stop = index;
                break;
            }
        }
        // Enger Einlass zwischen zwei Häuserzeilen. Früher einschlagen und
        // bereits hinter der Hausecke wieder in die Ausfahrtsgasse einbiegen.
        if (stop == 0 && markt.Length > 15)
        {
            _notbehelf = true; // Sonderweg: nur wegen des engen Zugangs, mit weiten Bögen nicht ohne Weiteres fahrbar
            _eng = true;
            foreach (float seite in new[] { 1.5f, -1.5f, 0f, -0.75f, 0.75f })
            {
                pfad.RemoveRange(vor, pfad.Count - vor);
                if (!Fahrt(pfad, Gerade(halt + Quer(v) * seite, v), markt, 1500)) continue;
                int index = pfad.Count - 1;
                if (!_alt) Ausrichten(pfad, index, Kurs(v), 18, ab: vor);
                index = pfad.Count - 1; // Einlenken kann die Zahl der Lagen ändern
                if (!Fahrt(pfad, Gerade(halt - v * 4, -v), markt, 4500) || !ReiheFrei(pfad, index + 1)) continue;
                stop = index;
                break;
            }
            _eng = false;
        }
        // Bei Gegenverkehr im engen Zugang um die nächste Standreihe fahren.
        if (stop == 0 && markt.Length > 15)
        {
            _notbehelf = true; // Sonderweg: nur wegen des engen Zugangs, mit weiten Bögen nicht ohne Weiteres fahrbar
            _eng = true;
            foreach (float seite in new[] { 1.5f, -1.5f })
            {
                pfad.RemoveRange(vor, pfad.Count - vor);
                if (!Fahrt(pfad, Gerade(halt + Quer(v) * seite, v), markt, 1500)) continue;
                int index = pfad.Count - 1;
                if (!_alt) Ausrichten(pfad, index, Kurs(v), 18, ab: vor);
                index = pfad.Count - 1; // Einlenken kann die Zahl der Lagen ändern
                foreach (float tiefe in new[] { 21f, 25f, 28f, 31f })
                {
                    pfad.RemoveRange(index + 1, pfad.Count - index - 1);
                    var weiter = Gerade(halt + v * tiefe + Quer(v) * (seite * 9.5f), v);
                    if (!Fahrt(pfad, weiter, markt, 2300)) continue;
                    if (!Fahrt(pfad, Gerade(halt - v * 4, -v), markt, 8500)) continue;
                    stop = index;
                    break;
                }
                if (stop > 0) break;
            }
            _eng = false;
        }
        if (stop == 0)
        {
            pfad.RemoveRange(vor, pfad.Count - vor);
            Anschluss(Gerade(halt, v));
            stop = pfad.Count - 1;
            _notbehelf = true;
            Fahrt(pfad, aus, [], 2000, 0, reihe * 1.12f + 16);
        }
        // Alle fahren bis zum eigenen Haltepunkt auf derselben Bahn. Der
        // Rest bis zur Platzöffnung gehört für die Nachfolger zur Rückfahrt.
        int stelle = stop;
        float einheit = Laenge + 0.78f;
        int davor = stop;
        for (float rest = rueckstand; rest > 0.2f; rest -= einheit)
        {
            stelle = Davor(pfad, davor, Math.Min(einheit,rest) * 1.09f);
            // Luft wie beim Fahren hinter dem Vordermann (Vorluft); mit 0,9 m blieb der Hintermann auf einer gebogenen Einfahrt 20 cm vor dem Halt stehen (KW-7)
            while (stelle > 0 && Beruehrt(pfad[stelle], this, pfad[davor], Eng ? 0.28f : Vorluft + 0.02f)) stelle--;
            davor = stelle;
        }

        int ab = kurz ? Davor(pfad, stelle, distanz - reihe * 1.09f - 1) : 0;
        for (int j = ab; j <= stelle; j++)
        {
            Anhaengen(_hin, pfad[j]);
            if (j == einfahrt) _ausfahrt = Ende + Laenge + 2;
        }
        foreach (float d in strasse.AsEnumerable().Reverse().Where(x => x > 17 && (!kurz || x <= 24) && x > wiederAuf + 8)) Anschluss(Spur(d, false));
        if (kurz)
        {
            var z = new Ziel(Zug(pfad[0]), pfad[0].Winkel);
            var innen = Nahe(umfeld, Zug(pfad[^1]), z.Ort, 38);
            int vorher = pfad.Count;
            // Die hintere Schleife darf weder im Tor noch in einer Häuserzeile liegen.
            bool gefunden = false;
            foreach (float zusatz in new[] { innen.Length > 15 ? 28 : reihe / 2 + 5, 44, 49, 35, 0, 6, reihe / 2 + 5, 21 })
            {
                pfad.RemoveRange(vorher, pfad.Count - vorher);
                var ziel = z with { Ort = z.Ort - Richtung(z.Winkel) * zusatz };
                if (!Frei(Gerade(ziel), innen)) continue;
                if (!Fahrt(pfad, ziel, innen, 2000, 6, innen.Length > 15 ? reihe + 24 : 0) &&
                    !Fahrt(pfad, ziel, innen, 9000, 1, reihe + 28)) continue;
                if (_alt) Ausrichten(pfad, pfad.Count - 1, ziel.Winkel, 6, ziel);
                if (!Abfahren(pfad, new(zusatz, 0), innen)) continue;
                if (!_alt) Ausrichten(pfad, pfad.Count - 1, z.Winkel, 12, z, vorher);
                gefunden = true;
                break;
            }
            if (!gefunden)
            {
                _notbehelf = true;
                _eng = true;
                foreach (float seit in new[] { 10f, -10f })
                foreach (float tief in new[] { 40f, 36f, 40f + _deichsel - wende, 42f, 43f, 44f })
                {
                    if (gefunden) break;
                    pfad.RemoveRange(vorher, pfad.Count - vorher);
                    var ecke = Gerade(halt - v * tief + Quer(v) * seit, Quer(v) * Math.Sign(seit));
                    if (!Frei(Gerade(ecke), innen)) continue;
                    if (!Fahrt(pfad, ecke, innen, 3000)) continue;
                    if (!Fahrt(pfad, z, innen, 6000)) continue;
                    Ausrichten(pfad, pfad.Count - 1, z.Winkel, _alt ? 6 : 12, z, vorher);
                    _seitengasse = gefunden = true;
                }
                _eng = false;
            }
            if (!gefunden)
            {
                pfad.RemoveRange(vorher, pfad.Count - vorher);
                var ziel = z with { Ort = z.Ort - Richtung(z.Winkel) * (reihe / 2 + 5) };
                _notbehelf = true;
                Fahrt(pfad, ziel, [], 0, 6);
                if (_alt) Ausrichten(pfad, pfad.Count - 1, ziel.Winkel, 6, ziel);
                Abfahren(pfad, new(reihe / 2 + 5, 0), []);
                if (!_alt) Ausrichten(pfad, pfad.Count - 1, z.Winkel, 12, z, vorher);
            }
            pfad.AddRange(pfad.Take(ab+1).ToArray());
        }
        else
        {
            var warten = new List<R>(umfeld);
            if (rueckstand > 0)
            {
                var quer = reihenachse;
                float abstand = spur == 0 ? 4 : _breite + 0.5f;
                if (hofreihe.Count > 0)
                {
                    var r = hofreihe[^2];
                    if (V.Dot(new V(r.X,r.Z) - Hof.Mitte,quer) > 0) quer = -quer;
                }
                for (int j = 0; j < MathF.Round(rueckstand / (Laenge + 0.8f)); j++) {
                    var (w, z) = Umrisse(Hof with { Mitte = Hof.Mitte + (nachbar ?? quer * abstand) * (j+1) });
                    warten.Add(w with { HalbV = w.HalbV + 0.22f });
                    warten.Add(z with { HalbV = z.HalbV + 0.22f });
                }
            }
            Andocken(pfad, Hof, warten, warten.Skip(umfeld.Count).ToArray());
        }
        for (int j = stelle; j < pfad.Count; j++) Anhaengen(_heimweg, pfad[j]);
        // Bis hierher (Wegmeter der Rückfahrt) dreht der Handkarren auf der Stelle; so lange hält der Hintermann Abstand
        // und fährt danach seitlich an der Reihe vorbei: erst dann rückt der Hintermann in die Drehstelle nach
        _drehEnde = _dreht ? _heimweg.Where(e => Math.Abs(e.Ort.Lauf ?? 0) > 1.5f || e.Ort == _seitlichVorbei).Select(e => e.Meter).DefaultIfEmpty(-1).Max() : -1;
    }
    private void Anhaengen(List<(float Meter, Pose Ort)> liste, Pose p)
    {
        if (liste.Count == 0) liste.Add((0, p));
        else
        {
            var (d, alt) = liste[^1];
            float ds = Math.Max(Aufwand(alt, p), Weg(alt, p));
            if (V.Dot(Zug(p) - Zug(alt), alt.Gang) < -0.001f)
            {
                _rangieren = Math.Min(_rangieren, d);
                ds *= 3;
            }
            if (ds > 0.00001f && d + ds > d) liste.Add((d + ds, p));
        }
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

    /// <summary>
    /// Ein frisch geplanter Wagen, der bis eben die einfache Fahrt gezeigt hat (Planung im Hintergrund, KW-9), beginnt seinen Plan dort, wo er gerade zu sehen ist
    /// (KW-10): an der Lage der Bahn bis zur Stelle <paramref name="anteil"/>, deren Hinterachse und Kastenrichtung der gezeigten am nächsten kommen (höchstens 1,5 m
    /// samt Richtung bzw. <paramref name="grenze"/>, sonst false und nichts geändert). Danach holt
    /// <see cref="Fahren"/> im Trab (2,5-faches Tempo) auf. So springt und dreht der Wagen beim Umschalten nicht (vorher bis 5 m und 177 Grad am Halt).
    /// </summary>
    internal bool Anschliessen(V hinterachse, V kasten, float anteil, bool hin, float grenze = 1.5f, bool nurHalt = false)
    {
        var fahrt = hin ? _hin : _heimweg;
        float bis = fahrt[^1].Meter * Math.Clamp(hin ? anteil : 1 - anteil, 0, 1);
        int beste = 0;
        float wert = float.MaxValue;
        var liste = fahrt;
        void Suchen(List<(float Meter, Pose Ort)> bahn, float grenzeMeter)
        {
            for (int i = 0; i < bahn.Count && bahn[i].Meter <= grenzeMeter + 0.001f; i++)
            {
                var p = bahn[i].Ort;
                // je Bogenmaß Abweichung der Kastenrichtung wie 3 m Weg (die Wende am Halt steht fast am selben Ort, aber umgedreht)
                float w = V.Distance(Leitpunkt(p), hinterachse) + 3 * MathF.Acos(Math.Clamp(V.Dot(p.Wagen, kasten), -1, 1));
                if (w < wert) (wert, beste, liste) = (w, i, bahn);
            }
        }
        // KW-11: Hat der Wagen am Markt gewartet (nurHalt), beginnt er an seinem Halt (Ende der Hinfahrt) bzw. auf der Rückfahrt, nie mitten auf der Hinfahrt:
        // sonst führe er auf der Rückfahrt erst noch zum Halt, und die Reihe blockierte sich (Greybox)
        if (nurHalt)
        {
            Suchen(new List<(float Meter, Pose Ort)> { _hin[^1] }, float.MaxValue);
            (liste, beste) = (_hin, _hin.Count - 1);
        }
        if (!hin) Suchen(_heimweg, bis);
        else if (!nurHalt) Suchen(_hin, bis);
        // Auf der Rückfahrt kann der Wagen noch auf seiner Hinfahrt stehen (er fuhr den alten Plan noch zum Halt): dann dort weiter
        if (!hin && !nurHalt) Suchen(_hin, float.MaxValue);
        AnschlussAbstand = wert;
        // Nur wenn die gezeigte Lage wirklich auf der Bahn liegt (z. B. am Hof); sonst (etwa nach dem Laden, wenn die einfache Lage beliebig ist) wie bisher
        // gleich an die Stelle des Kerns, damit kein Wagen auf einer alten Bahn hinter den anderen hängen bleibt
        if (wert > grenze) return false;
        _zurueck = liste == _heimweg;
        _stand = liste[beste].Meter;
        _bild = liste[beste].Ort;
        // zwischen den Stützlagen der Bahn genauer: die gezeigte Lage liegt meist zwischen zwei (KW-11)
        float Guete(Pose p) => V.Distance(Leitpunkt(p), hinterachse) + 3 * MathF.Acos(Math.Clamp(V.Dot(p.Wagen, kasten), -1, 1));
        float feinst = wert;
        for (int j = Math.Max(0, beste - 1); !nurHalt && j < Math.Min(liste.Count - 1, beste + 1); j++)
            for (int t = 1; t < 20; t++)
            {
                var (von, p) = liste[j];
                var (bisM, q) = liste[j + 1];
                if (liste == fahrt && von + (bisM - von) * t / 20f > bis + 0.001f) break;
                var z = Zwischen(p, q, t / 20f);
                float g = Guete(z);
                if (g < feinst) (feinst, _stand, _bild) = (g, von + (bisM - von) * t / 20f, z);
            }
        AnschlussAbstand = feinst;
        return true;
    }
    /// <summary>Nur für Messungen: Güte des letzten Anschlusses (Meter Abstand plus 3 m je Bogenmaß).</summary>
    internal float AnschlussAbstand;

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
        Sperrgrund = "";
        if (_bild is null)
        {
            _zurueck = !hin;
            _stand = ziel;
            _bild = Ort(ziel);
        }
        if (_zurueck == hin)
        {
            if (_bild.Value == fahrt[0].Ort)
            {
                _zurueck = !hin;
                _stand = 0;
                _bild = fahrt[0].Ort;
            }
            else
            {
                fahrt = hin ? _heimweg : _hin;
                ziel = fahrt[^1].Meter;
            }
        }
        // Ein neuer Zeitabgleich darf die gefahrene Kurve nicht rückwärts abspulen.
        ziel = Math.Max(_stand, ziel);
        while (_stand != ziel && schritt > 0)
        {
            float ds = Math.Min(schritt, 0.1f);
            var d = Math.Abs(ziel - _stand) <= ds ? ziel : _stand + MathF.CopySign(ds, ziel - _stand);
            bool anhalten = _zurueck && _stand < _rangieren && d >= _rangieren;
            if (anhalten) d = _rangieren;
            var p = Ort(d);
            foreach (var k in andere)
            {
                if (k.Bild is not { } dort) continue;
                // Dreht der Vordermann am Halt auf der Stelle (Handkarren), rückt der Hintermann nicht in seinen Drehkreis, bis er fertig gedreht hat,
                // auch wenn der Vordermann seine Rückfahrt in diesem Bild noch nicht begonnen hat
                if (_zurueck && k._rueckstand < _rueckstand && k._drehEnde >= 0 && (!k._zurueck || k._stand < k._drehEnde))
                {
                    var dreh = k._heimweg;
                    for (int j = k._zurueck ? Index(dreh, k._stand) : 0; j < dreh.Count && dreh[j].Meter <= k._drehEnde; j += 2)
                        if (Beruehrt(p, k, dreh[j].Ort, 0.1f)) { Sperrgrund = "E@" + k._stand.ToString("F1"); return _bild.Value; }
                }
                if (k._rueckstand < _rueckstand && k._zurueck == _zurueck)
                {
                    // Beim Abbiegen schwenkt das Heck seitlich aus. Den nächsten
                    // Abschnitt des Vordermanns für ihn frei halten.
                    if (!Eng || _zurueck && (_seitengasse || andere.Count == 1 && !_kurz && d < 38))
                    {
                        var bahn = k._zurueck ? k._heimweg : k._hin;
                        for (int j = Index(bahn, k._stand) + 1; j < bahn.Count && bahn[j].Meter < k._stand + (Eng ? 2.5f : Vorhalt); j += 2)
                            if (Beruehrt(p, k, bahn[j].Ort, 0.1f)) { Sperrgrund = "A" + k.Stufe + "@" + k._stand.ToString("F1"); return _bild.Value; }
                    }
                    if (!_kurz && !_zurueck && d < 1 && k._stand < Math.Min(k.Ende, k._ausfahrt)) { Sperrgrund = "B@" + k._stand.ToString("F1"); return _bild.Value; }
                    if (!_kurz && _zurueck && V.Distance(p.Mitte, Hof.Mitte) < (k._weit && d > 45 ? 30 : 21) && k._stand < k._heimweg[^1].Meter && k._bild != k.Hof) { Sperrgrund = "C@" + k._stand.ToString("F1"); return _bild.Value; }
                }
                if (Beruehrt(p, k, dort, !Eng && k._rueckstand < _rueckstand && k._zurueck == _zurueck ? Vorluft : !_alt && k._rueckstand > _rueckstand ? 0.01f : 0.06f)) { Sperrgrund = "D@" + k._stand.ToString("F1") + (k._rueckstand < _rueckstand ? "v" : "h"); return _bild.Value; }
            }
            _bild = p;
            _stand = d;
            if (anhalten) break;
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
    /// <c>tools/modelle/karren.py</c>, Messung <c>karren_neu_pruefen.py</c>): Großer Pferdekarren 7,25 + 1,22 (hinten bis zum Wimpel; die Ladung3 reicht bis 1,69 m, KW-6 offen; Zugpunkt 6,47 m vor der Hinterachse, Kopf des Pferds 0,78 m vor dem Ring), Pferdekarren 4,75 + 1,75 (Zugpunkt 3,94 m), Handkarren 2,93 (mit Zieher) + 0,88.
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

// Die Markise eines Marktstands für die Karren (Stadtansicht und Fahrprobe ohne Godot).
internal static class Standmarkise
{
    /// <summary>Standform je Stellplatz (Anker_Stand1 = 0): meist Tisch mit Plane, dazwischen offener Bock und Handkarren.</summary>
    internal static readonly string[] Formen = { "Stand_Plane", "Stand_Bock", "Stand_Plane", "Stand_Karren", "Stand_Plane", "Stand_Plane", "Stand_Bock" };

    internal static string Form(int nummer) => Formen[nummer % Formen.Length];

    /// <summary>
    /// Die ganze Hülle des Stands mit Plane, im Grundriss (Modell <c>marktstaende.glb</c>, Knoten <c>Stand_Plane</c>: 3,3 m breit, hinten 1,0 m, vorn 0,7 m,
    /// 2,35 m hoch; zusammen mit dem Tisch samt angelehntem Mühlstein vorn bis 1,0 m). Die Markise ist höher als Kasten, Plane und Pferd: kein Karren fährt
    /// darunter (KW-5). <paramref name="su"/>, <paramref name="sv"/> = Maßstab der Standlage längs und quer; null für Stände ohne Plane.
    /// </summary>
    internal static R? Markise(string form, V mitte, V u, float su, float sv) =>
        form == "Stand_Plane" ? new R(mitte.X, mitte.Y, u.X, u.Y, 1.65f * su, 1.0f * sv) : null;
}

// Brunnen, Marktkreuz und Bänke eines Marktplatzes (KW-8): eine Quelle für Stadtansicht (Passanten und Karren) und die Fahrprobe ohne Godot.
internal static class Marktmoebel
{
    /// <summary>Halbmesser (Meter bei Maßstab 1) des Steinkranzes um den Brunnen in der Platzmitte.</summary>
    internal const float Brunnenradius = 1.0f;
    /// <summary>Marktkreuz: Lage im Platzmodell (<c>tools/modelle/markt.py</c>, ein Anker fehlt) und Halbmesser.</summary>
    internal static readonly V KreuzLokal = new(-10.4f, 10.4f);
    internal const float Kreuzradius = 1.0f;
    /// <summary>Bänke: je zwei Sitzanker (Anker_Sitz1/2, 3/4, …), drei Kreise längs der Bank.</summary>
    internal const float Bankradius = 0.6f;
    /// <summary>Bis zu dieser Entfernung (Meter) vom Halt zählen Häuser und Hindernisse zum Umfeld eines Marktes (Stadtansicht.MarktUmfeld).</summary>
    internal const float Reichweite = 64;

    /// <summary>
    /// Brunnen, Kreuz und Bänke in Metern der Stadt. <paramref name="welt"/> bildet einen Ort im Platzmodell (x, z) auf die Stadt ab,
    /// <paramref name="sitz"/>(n) ist der Anker <c>Anker_Sitz</c>n in der Stadt oder null.
    /// </summary>
    internal static IEnumerable<(V Mitte, float Radius)> Hindernisse(V mitte, float massstab, Func<V, V> welt, Func<int, V?> sitz)
    {
        yield return (mitte, Brunnenradius * massstab);
        yield return (welt(KreuzLokal), Kreuzradius);
        for (var n = 1; sitz(2 * n - 1) is { } a && sitz(2 * n) is { } b; n++)
        {
            var m = (a + b) / 2;
            var achse = V.Normalize(b - a);
            foreach (var d in new[] { -0.9f, 0f, 0.9f }) yield return (m + achse * d, Bankradius);
        }
    }

    /// <summary>Ein Hindernis als Sperrfläche der Karren: Quadrat um den Kreis.</summary>
    internal static R Sperre(V mitte, float radius) => new(mitte.X, mitte.Y, 1, 0, radius, radius);
}
