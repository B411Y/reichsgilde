using System.Numerics;
using Huelle = Reichsgilde.Marktflaeche.Rechteck; // „Rechteck“ ist im Spielprojekt schon vergeben (TooltipLage.cs)

namespace Reichsgilde;

/// <summary>Ein Stück einer <see cref="Parkbahn"/>: Länge (Meter) und Halbmesser (Meter; 0 = gerade, größer 0 = Rechtsbogen, kleiner 0 = Linksbogen).</summary>
internal readonly record struct Bahnstueck(double Laenge, double Halbmesser);

/// <summary>
/// Der Weg des Zugpunkts (Pferd bzw. Zieher) beim Ein- und Ausparken am Markt: Geraden und Kreisbögen ohne Knick, vom Verlassen der Spur bis zum Platz bzw. zurück.
/// Gerechnet, nicht abgetastet: Ort und Kurs an jeder Stelle sind genau, die Achsen rollen ohne Querdrift.
/// </summary>
internal sealed class Parkbahn
{
    public Vector2 Start { get; }
    /// <summary>Kurs am Anfang in Grad: 0 = Osten (+x), 90 = Süden (+z), 180 = Westen, 270 = Norden.</summary>
    public double StartGrad { get; }
    public IReadOnlyList<Bahnstueck> Stuecke { get; }
    public double Laenge { get; }
    private readonly (double X, double Z, double Winkel, double Ab)[] _anfang;

    public Parkbahn(double x, double z, double grad, params Bahnstueck[] stuecke)
    {
        (Start, StartGrad, Stuecke) = (new((float)x, (float)z), grad, stuecke);
        _anfang = new (double, double, double, double)[stuecke.Length + 1];
        var lage = (X: x, Z: z, Winkel: grad * Math.PI / 180, Ab: 0.0);
        for (var i = 0; i < stuecke.Length; i++)
        {
            _anfang[i] = lage;
            var (px, pz, w) = Weiter(lage.X, lage.Z, lage.Winkel, stuecke[i].Laenge, stuecke[i].Halbmesser);
            lage = (px, pz, w, lage.Ab + stuecke[i].Laenge);
        }
        _anfang[^1] = lage;
        Laenge = lage.Ab;
    }

    /// <summary>Ort und Kurs nach <paramref name="s"/> Metern auf einer Geraden (Halbmesser 0) oder einem Bogen (größer 0: rechtsherum).</summary>
    internal static (double X, double Z, double Winkel) Weiter(double x, double z, double winkel, double s, double halbmesser)
    {
        if (halbmesser == 0) return (x + s * Math.Cos(winkel), z + s * Math.Sin(winkel), winkel);
        var neu = winkel + s / halbmesser;
        return (x + halbmesser * (Math.Sin(neu) - Math.Sin(winkel)), z - halbmesser * (Math.Cos(neu) - Math.Cos(winkel)), neu);
    }

    /// <summary>Ort (x, z) und Kurs (Einheitsvektor) an der Stelle <paramref name="meter"/>; vor dem Anfang und hinter dem Ende gerade weiter.</summary>
    public (double X, double Z, double KursX, double KursZ) Bei(double meter)
    {
        var i = 0;
        if (meter >= Laenge) i = Stuecke.Count;
        else while (i + 1 < _anfang.Length && _anfang[i + 1].Ab <= meter) i++;
        var a = _anfang[i];
        var (x, z, w) = Weiter(a.X, a.Z, a.Winkel, meter - a.Ab, meter < 0 || i >= Stuecke.Count ? 0 : Stuecke[i].Halbmesser);
        return (x, z, Math.Cos(w), Math.Sin(w));
    }

    /// <summary>Kleinster Halbmesser der Bögen; unendlich ohne Bogen.</summary>
    public double EngsterBogen => Stuecke.Where(s => s.Halbmesser != 0).Select(s => Math.Abs(s.Halbmesser)).DefaultIfEmpty(double.PositiveInfinity).Min();

    /// <summary>Diese Bahn und danach <paramref name="weiter"/> (die Ansätze müssen passen).</summary>
    public Parkbahn Mit(IEnumerable<Bahnstueck> weiter) => new(_anfang[0].X, _anfang[0].Z, StartGrad, Stuecke.Concat(weiter).ToArray());
}

/// <summary>
/// Ein Schritt eines Gespanns auf seiner Bahn und was die Abnahme daran misst (Plan Parken, Abschnitt 6): größte Querdrift der Achsen (Millimeter je 5 cm Zugweg),
/// Meter rückwärts, Drehung im Stand (Grad), größter Schritt eines Punktes des Gespanns je Meter Zugweg (Sprung) und kleinster Abstand zu Hindernissen.
/// </summary>
internal sealed class Parkmessung
{
    public double QuerdriftMm, RueckwaertsMeter, DrehungImStandGrad, GroessterSchrittMeter;
    public float Abstand = float.MaxValue;
    public string AbstandWo = "";
    public int Ueberschneidungen;
    public string UeberschneidungWo = "";
    public double Weg;

    public void Dazu(Parkmessung m)
    {
        QuerdriftMm = Math.Max(QuerdriftMm, m.QuerdriftMm);
        RueckwaertsMeter += m.RueckwaertsMeter;
        DrehungImStandGrad = Math.Max(DrehungImStandGrad, m.DrehungImStandGrad);
        GroessterSchrittMeter = Math.Max(GroessterSchrittMeter, m.GroessterSchrittMeter);
        if (m.Abstand < Abstand) (Abstand, AbstandWo) = (m.Abstand, m.AbstandWo);
        if (Ueberschneidungen == 0) UeberschneidungWo = m.UeberschneidungWo;
        Ueberschneidungen += m.Ueberschneidungen;
        Weg += m.Weg;
    }
}

/// <summary>
/// Raumprüfung für das Parken am Markt, ohne Godot (<c>MarktparkTests</c>): fährt ein Gespann mit derselben Schleppkurve wie im Spiel (<see cref="Gespannlauf"/>)
/// in Schritten von höchstens 2 cm über eine <see cref="Parkbahn"/> und misst Hüllen, Querdrift und Rückwärtsweg.
/// </summary>
internal static class Marktparkraum
{
    /// <summary>Länge eines Prüfschritts (Meter Zugweg).</summary>
    internal const double Schritt = 0.02;

    /// <summary>
    /// Zwischen zwei Prüfschritten bewegt sich kein Punkt einer Hülle weiter als so viel (Meter; Zugweg mal größte Hebelwirkung am ausschwenkenden Ende). Ist der Abstand an
    /// beiden Enden größer, berührt die Hülle auch dazwischen nichts. Kleinere Abstände gelten als Überschneidung.
    /// </summary>
    internal const float Zwischenraum = 0.08f;

    /// <summary>Die Hüllen eines Gespanns: Kasten samt Ladung (Großer Pferdekarren mit Ladung3 hinten 1,69 m) und Zug.</summary>
    internal static (Huelle Kasten, Huelle Zug) Huellen(Gespannlauf l, string typ)
    {
        var (kasten, zug) = Wegbogen.Umrisse(l, typ);
        if (typ == "Großer Pferdekarren")
        {
            const float mehr = (1.69f - 1.22f) / 2;
            kasten = kasten with { X = kasten.X - kasten.Ux * mehr, Z = kasten.Z - kasten.Uz * mehr, HalbU = kasten.HalbU + mehr };
        }
        return (kasten, zug);
    }

    static float Mindestens(in Huelle a, in Huelle b) => Vector2.Distance(new(a.X, a.Z), new(b.X, b.Z)) - Umkreis(a) - Umkreis(b);
    static float Umkreis(in Huelle a) => MathF.Sqrt(a.HalbU * a.HalbU + a.HalbV * a.HalbV);

    /// <summary>Kleinster Abstand zweier gedrehter Rechtecke im Grundriss; 0, wenn sie sich berühren.</summary>
    internal static float Abstand(in Huelle a, in Huelle b)
    {
        if (Wegbogen.Schneidet(a, b)) return 0;
        return Math.Min(EckenAbstand(a, b), EckenAbstand(b, a)); // getrennte konvexe Vielecke: der kleinste Abstand liegt an einer Ecke des einen
        static float EckenAbstand(in Huelle a, in Huelle b)
        {
            var best = float.MaxValue;
            for (var i = 0; i < 4; i++)
            {
                var (u, v) = (i < 2 ? a.HalbU : -a.HalbU, i % 2 == 0 ? a.HalbV : -a.HalbV);
                best = Math.Min(best, b.Abstand(a.X + a.Ux * u - a.Uz * v, a.Z + a.Uz * u + a.Ux * v));
            }
            return best;
        }
    }

    /// <summary>Kleinster Abstand eines Gespanns zu benannten Sperrflächen; weiter als <paramref name="hoechstens"/> wird nicht gesucht.</summary>
    internal static (float Abstand, string Name) Abstand((Huelle Kasten, Huelle Zug) g, IEnumerable<(string Name, Huelle Flaeche)> sperren, float hoechstens = float.MaxValue)
    {
        var (best, wer) = (hoechstens, "");
        foreach (var (name, r) in sperren)
        {
            if (Mindestens(r, g.Kasten) < best && Abstand(r, g.Kasten) is var k && k < best) (best, wer) = (k, name + " / Kasten");
            if (Mindestens(r, g.Zug) < best && Abstand(r, g.Zug) is var z && z < best) (best, wer) = (z, name + " / Zug");
        }
        return (best, wer);
    }

    /// <summary>Kleinster Abstand zweier Gespanne.</summary>
    internal static float Abstand((Huelle Kasten, Huelle Zug) a, (Huelle Kasten, Huelle Zug) b) =>
        Math.Min(Math.Min(Abstand(a.Kasten, b.Kasten), Abstand(a.Kasten, b.Zug)), Math.Min(Abstand(a.Zug, b.Kasten), Abstand(a.Zug, b.Zug)));

    /// <summary>Ein Gespann, das gestreckt in seinem Platz steht: Zugpunkt und Kurs (Grad, wie <see cref="Parkbahn.StartGrad"/>).</summary>
    internal static Gespannlauf Stehend(string typ, double zugX, double zugZ, double grad)
    {
        var l = Wegbogen.Gespann(typ);
        l.Setzen(zugX, zugZ, Math.Cos(grad * Math.PI / 180), Math.Sin(grad * Math.PI / 180));
        return l;
    }

    /// <summary>Lage eines Gespanns vor einem Schritt, für <see cref="Messen"/>.</summary>
    internal readonly record struct Lage(double ZugX, double ZugZ, double VorneX, double VorneZ, double HintenX, double HintenZ, double DeichselX, double DeichselZ, double WagenX, double WagenZ, double KursX, double KursZ);

    internal static Lage Von(Gespannlauf l) => new(l.ZugX, l.ZugZ, l.VorneX, l.VorneZ, l.HintenX, l.HintenZ, l.DeichselX, l.DeichselZ, l.WagenX, l.WagenZ, l.KursX, l.KursZ);

    /// <summary>Misst einen Schritt von <paramref name="v"/> zur jetzigen Lage: Querdrift beider Achsen gegen ihre Rollrichtung, Rückwärtsweg, Drehung ohne Weg, größte Bewegung.</summary>
    internal static void Messen(Parkmessung m, in Lage v, Gespannlauf l)
    {
        var zug = Strecke(v.ZugX, v.ZugZ, l.ZugX, l.ZugZ);
        m.Weg += zug;
        m.GroessterSchrittMeter = Math.Max(m.GroessterSchrittMeter, Math.Max(zug, Math.Max(Strecke(v.VorneX, v.VorneZ, l.VorneX, l.VorneZ), Strecke(v.HintenX, v.HintenZ, l.HintenX, l.HintenZ))));
        var dreh = Math.Max(Grad(v.DeichselX, v.DeichselZ, l.DeichselX, l.DeichselZ), Math.Max(Grad(v.WagenX, v.WagenZ, l.WagenX, l.WagenZ), Grad(v.KursX, v.KursZ, l.KursX, l.KursZ)));
        if (zug < 1e-9) { m.DrehungImStandGrad = Math.Max(m.DrehungImStandGrad, dreh); return; }
        Achse(v.VorneX, v.VorneZ, l.VorneX, l.VorneZ, v.DeichselX + l.DeichselX, v.DeichselZ + l.DeichselZ);
        if (l.Radstand > 0) Achse(v.HintenX, v.HintenZ, l.HintenX, l.HintenZ, v.WagenX + l.WagenX, v.WagenZ + l.WagenZ);

        void Achse(double ax, double az, double bx, double bz, double rx, double rz)
        {
            var n = Math.Sqrt(rx * rx + rz * rz);
            (rx, rz) = (rx / n, rz / n);
            var (dx, dz) = (bx - ax, bz - az);
            m.QuerdriftMm = Math.Max(m.QuerdriftMm, Math.Abs(dx * rz - dz * rx) / Math.Max(zug, 0.01) * 50);
            var laengs = dx * rx + dz * rz;
            if (laengs < -1e-9) m.RueckwaertsMeter -= laengs;
        }
    }

    static double Strecke(double ax, double az, double bx, double bz) => Math.Sqrt((bx - ax) * (bx - ax) + (bz - az) * (bz - az));
    static double Grad(double ax, double az, double bx, double bz) => Math.Abs(Math.Atan2(ax * bz - az * bx, ax * bx + az * bz)) * 180 / Math.PI;

    /// <summary>
    /// Fährt <paramref name="l"/> (schon gesetzt) die ganze Bahn in Schritten von 2 cm und misst dabei Hüllen und Achsen. <paramref name="spur"/> bekommt jede Lage der Hüllen.
    /// </summary>
    internal static Parkmessung Fahren(Gespannlauf l, string typ, Parkbahn bahn, IReadOnlyList<(string Name, Huelle Flaeche)> sperren, Action<double, (Huelle Kasten, Huelle Zug)>? spur = null)
    {
        var m = new Parkmessung();
        var n = Math.Max(1, (int)Math.Ceiling(bahn.Laenge / Schritt));
        for (var i = 0; i <= n; i++)
        {
            var meter = bahn.Laenge * i / n;
            if (i > 0)
            {
                var vorher = Von(l);
                Ziehen(l, bahn, meter);
                Messen(m, vorher, l);
            }
            var h = Huellen(l, typ);
            var (abstand, wer) = Abstand(h, sperren, m.Abstand);
            if (abstand < m.Abstand) (m.Abstand, m.AbstandWo) = (abstand, $"{wer} nach {meter:F1} m");
            if (abstand < Zwischenraum)
            {
                if (m.Ueberschneidungen++ == 0) m.UeberschneidungWo = $"{wer} nach {meter:F1} m";
            }
            spur?.Invoke(meter, h);
        }
        return m;
    }

    /// <summary>Zieht das Gespann von <paramref name="von"/> bis <paramref name="bis"/> über die Bahn, in Schritten von <see cref="Schritt"/>.</summary>
    internal static void Ziehen(Gespannlauf l, Parkbahn bahn, double von, double bis)
    {
        var n = Math.Max(1, (int)Math.Ceiling((bis - von) / Schritt));
        for (var i = 1; i <= n; i++) Ziehen(l, bahn, von + (bis - von) * i / n);
    }

    /// <summary>Zieht das Gespann zur Stelle <paramref name="meter"/> der Bahn (höchstens <see cref="Gespannlauf.Schnapp"/> weiter als zuletzt).</summary>
    internal static void Ziehen(Gespannlauf l, Parkbahn bahn, double meter)
    {
        var (x, z, kx, kz) = bahn.Bei(meter);
        var (sx, sz) = Karrenblende.KursAnDeichsel(kx, kz, l);
        l.Weiter(x, z, sx, sz, Gespannlauf.Schnapp);
    }
}
