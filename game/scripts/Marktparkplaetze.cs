using System.Numerics;

namespace Reichsgilde;

/// <summary>Ein fester Stellplatz am Marktrand: Bahn des Zugpunkts von der Einfahrspur zum Platz (<paramref name="Hin"/>) und vom Platz zurück auf die Ausfahrspur (<paramref name="Heim"/>).</summary>
internal sealed record Marktparkplatz(int Nummer, string Name, Bahnstueck[] Hin, Bahnstueck[] Heim);

/// <summary>
/// Eine Zufahrt mit Stellplätzen. <paramref name="Ende"/>: Hier endet der Weg der Karren, <paramref name="Grad"/> ihr Kurs dort (90 = Süden). Die Bahnen beginnen
/// <paramref name="AbzweigVor"/> Meter vor dem Ende auf der rechten Spur und enden <paramref name="HeimVor"/> Meter davor auf der Gegenspur.
/// </summary>
internal sealed record Marktzufahrt(string Name, Vector2 Ende, double Grad, float AbzweigVor, float HeimVor, Marktparkplatz[] Plaetze);

/// <summary>
/// Die festen Stellplätze am Marktrand (Darstellung, ohne Godot). Pilot: Alter Markt in Köln, vier Handkarren hintereinander am Rheinufer, Zufahrt aus Norden.
/// Jeder Platz ist so gelegt, dass sein Wagen vorwärts ein- und ausfährt, auch wenn alle anderen Plätze besetzt sind und ein Wagen auf der Einfahrspur wartet
/// (<c>MarktparkTests</c>, kleinster Abstand 0,18 m). Leere Bauplätze gelten dabei als bebaut.
/// </summary>
internal static class Marktparkplaetze
{
    /// <summary>Seitlicher Abstand der beiden Spuren von der Wegmitte vor dem Markt (Meter), wie in der Stadt.</summary>
    internal const float Spur = 0.9f;

    /// <summary>Hier wartet, wer noch nicht einparken darf (Meter Zugpunkt vor dem Ende des Weges): am Abzweig.</summary>
    internal const float WartenVor = 2.5f;

    /// <summary>
    /// Hier, noch vor der Straßenecke, wartet, wer das Vorfeld nicht frei findet (<c>Stadtansicht.Marktparken.cs</c>): Im Vorfeld ist immer nur ein Ankommender, und nie zusammen mit
    /// einem Abfahrenden in der Ecke.
    /// </summary>
    internal const float VorfeldVor = 21f;

    static Bahnstueck G(double l) => new(l, 0);
    static Bahnstueck R(double l) => new(l, 3.55);
    static Bahnstueck L(double l) => new(l, -3.55);
    static Bahnstueck LW(double l) => new(l, -6.39);

    internal static readonly Marktzufahrt AlterMarktNord = new("Alter Markt Nord", new(37f, -125.5f), 90, 2.5f, 5.615f,
    [
        new(0, "H1", [LW(10.4), G(5.6), L(1.9699), G(1.2593), R(7.7477)], [R(9.6), LW(9.6), R(7.5832), G(2.8304), L(0.6972), G(1.5)]),
        new(1, "H2", [LW(8.8), R(0.0928), G(13.0876), R(4.7961), G(2.0)], [R(12.0), LW(13.6), R(7.5585), G(2.8297), L(0.8503), G(1.5)]),
        new(2, "H3", [G(0.8), LW(12.0), R(4.3592), G(12.9793), R(2.3075), G(1.0)], [R(11.2), G(8.8), LW(12.0), R(7.3056), G(3.4774), L(0.6863), G(1.5)]),
        new(3, "H4", [G(0.8), LW(12.0), R(5.1562), G(19.0294), R(1.5105), G(1.0)], [G(0.8), R(11.2), G(16.8), LW(12.0), R(7.2348), G(3.4035), L(0.6155), G(1.5)]),
    ]);

    internal static readonly Marktzufahrt[] Alle = [AlterMarktNord];

    /// <summary>Die Zufahrt mit Stellplätzen, an der dieser Weg endet, für diese Karrenart; null, wenn es dort (noch) keine gibt.</summary>
    internal static Marktzufahrt? Zufahrt(Vector2[] weg, string typ)
    {
        if (typ != "Handkarren" || weg.Length < 2) return null;
        var r = weg[^1] - weg[^2];
        if (r.LengthSquared() < 1e-6f) return null;
        r = Vector2.Normalize(r);
        foreach (var z in Alle)
        {
            var kurs = Kurs(z);
            if (Vector2.Distance(weg[^1], z.Ende) < 0.25f && Vector2.Dot(r, kurs) > 0.999f) return z;
        }
        return null;
    }

    /// <summary>
    /// So viele Meter vom Ende der Zufahrt bleibt eine Fahrt verborgen, die nicht über deren Straße führt, sondern quer über den Markt (zum Hafen, zu einem Betrieb auf der anderen Seite):
    /// Davor liegt der Raum, in dem andere ein- und ausparken und am Abzweig warten.
    /// </summary>
    internal const float QuerVor = 10f;

    /// <summary>Der Teil eines Weges (Meter der Achse), den eine Fahrt zeigen darf, die an einer Zufahrt beginnt oder endet, ohne deren Straße zu benutzen; sonst unverändert.</summary>
    internal static (float Von, float Bis) Quer(Vector2[] weg, string typ, float laenge, float deichsel, (float Von, float Bis) bereich)
    {
        if (typ != "Handkarren" || weg.Length < 2) return bereich;
        if (Zufahrt(weg, typ) is null && Array.Exists(Alle, z => Vector2.Distance(weg[^1], z.Ende) < 1f)) bereich.Bis = Math.Min(bereich.Bis, laenge - QuerVor - deichsel);
        if (Vector2.Distance(weg[0], weg[^1]) > 1f && Zufahrt(weg.Reverse().ToArray(), typ) is null && Array.Exists(Alle, z => Vector2.Distance(weg[0], z.Ende) < 1f)) bereich.Von = Math.Max(bereich.Von, QuerVor);
        return bereich;
    }

    /// <summary>Was ein Wagen gerade an einer Zufahrt mit Stellplätzen tut: nichts (er ist woanders), er steht auf einem Platz, parkt ein oder aus, ist auf der Straße davor.</summary>
    internal enum Marktlage { Fern, Steht, Rangiert, Strasse }

    /// <summary>
    /// Darf eine Sonderfahrt am Anfang ihres Weges erscheinen, obwohl dieser andere Wagen des Betriebs da ist? <paramref name="verborgen"/>: so viele Meter ihres Weges bleiben
    /// am Anfang verborgen; <paramref name="quer"/>: wegen <see cref="Quer"/>, dann zählt der Abstand von der Stelle, an der sie wirklich erscheint. Wer auf einem Stellplatz
    /// steht, sperrt nie, denn das kann beliebig lange dauern, und keine Bahn und keine Straße führt an ihn heran. Einer Querfahrt
    /// stehen auch die Schlange auf der Straße und Rangierende nicht im Weg: Sie erscheint erst hinter deren Raum (<see cref="Quer"/>).
    /// </summary>
    internal static bool SonderStartFrei(string typ, float tempo, Vector2[] weg, float laenge, float verborgen, bool quer, string andererTyp, float andererTempo, Vector2 ort, Marktlage lage)
    {
        if (lage == Marktlage.Steht || quer && lage is (Marktlage.Strasse or Marktlage.Rangiert)) return true;
        var platz = Karrenblende.HofHeim(typ) + Karrenblende.HofHeim(andererTyp) + Karrenabstand.KarrenLuft + (tempo + Math.Max(andererTempo, 1f)) * Karrenblende.Dauer;
        return quer ? Vector2.Distance(ort, Karrenblende.Verlaengert(weg, verborgen, laenge)) >= platz : Vector2.Distance(ort, weg[0]) - verborgen >= platz;
    }

    static Vector2 Kurs(Marktzufahrt z) => new((float)Math.Cos(z.Grad * Math.PI / 180), (float)Math.Sin(z.Grad * Math.PI / 180));

    /// <summary>Die Einfahrt in Weltkoordinaten: vom Wartepunkt gerade bis zum Abzweig, dann zum Platz.</summary>
    internal static Parkbahn Einfahrt(Marktzufahrt z, Marktparkplatz p)
    {
        var kurs = Kurs(z);
        var start = z.Ende - kurs * WartenVor + new Vector2(-kurs.Y, kurs.X) * Spur;
        return new(start.X, start.Y, z.Grad, p.Hin);
    }

    /// <summary>Die Ausfahrt: beginnt genau dort, wo die Einfahrt endet, und endet auf der Gegenspur.</summary>
    internal static Parkbahn Ausfahrt(Marktzufahrt z, Marktparkplatz p)
    {
        var ein = Einfahrt(z, p);
        var (x, y, kx, ky) = ein.Bei(ein.Laenge);
        return new(x, y, Math.Atan2(ky, kx) * 180 / Math.PI, p.Heim);
    }

    /// <summary>Stellt das Gespann so in den Platz, wie es nach der Einfahrt steht (Spiel geladen, keiner sah zu).</summary>
    internal static void Hinstellen(Gespannlauf l, Marktzufahrt z, Marktparkplatz p)
    {
        var bahn = Einfahrt(z, p);
        var (x, y, kx, ky) = bahn.Bei(0);
        l.Setzen(x, y, kx, ky);
        Marktparkraum.Ziehen(l, bahn, 0, bahn.Laenge);
    }
}

/// <summary>
/// Die letzten Meter der Straße vor den Stellplätzen: Karren aus dem Umland fahren sonst in der Wegmitte, hier wechseln sie auf die rechte Spur, damit Ankommende und Abfahrende
/// aneinander vorbeikommen. Eine scharfe Ecke in diesem Stück fahren sie im Bogen (<see cref="Halbmesser"/>), statt auf der Stelle zu drehen.
/// </summary>
internal sealed class Marktanfahrt
{
    /// <summary>Ab so vielen Metern vor dem Ende beginnt der Spurwechsel, ab so vielen ist er fertig (heim umgekehrt).</summary>
    internal const float WechselAb = 60f, WechselBis = 50f;
    /// <summary>Halbmesser (Meter) des Zugpunkts in der Ecke.</summary>
    internal const float Halbmesser = 4.5f;
    const float EckeAb = 25f * MathF.PI / 180;
    /// <summary>So viel weiter außen (Meter) liegen beide Spuren vor dem Vorfeld: An den leichten Knicken der Straße schneiden die Kästen innen, und dort steht die Schlange neben den Heimkehrern.</summary>
    const float Weiter = 0.05f;

    public Marktzufahrt Zufahrt { get; }
    private readonly Vector2[] _weg;
    private readonly float _laenge, _spur;
    /// <summary>Die scharfe Ecke: wo sie auf dem Weg liegt, von der Straße davor und von der danach aus gemessen (gleich, wenn der Weg sie nicht anschneidet), der Schnittpunkt beider Straßen und ihre Richtungen.</summary>
    private readonly (float Davor, float Danach, Vector2 Punkt, Vector2 Vorher, Vector2 Nachher)? _ecke;

    public Marktanfahrt(Marktzufahrt zufahrt, Vector2[] weg, float spur)
    {
        (Zufahrt, _weg, _spur) = (zufahrt, weg, spur);
        for (var i = 1; i < weg.Length; i++) _laenge += Vector2.Distance(weg[i - 1], weg[i]);
        var bis = _laenge;
        for (var i = weg.Length - 2; i > 0; i--)
        {
            bis -= Vector2.Distance(weg[i], weg[i + 1]);
            if (bis < _laenge - WechselBis + 6) break;
            var (a, b) = (Vector2.Normalize(weg[i] - weg[i - 1]), Vector2.Normalize(weg[i + 1] - weg[i]));
            if (MathF.Acos(Math.Clamp(Vector2.Dot(a, b), -1, 1)) < EckeAb) continue;
            // Richtung und Ecke aus den geraden Straßen davor und dahinter: Die Wegpunkte selbst schneiden die Ecke oft an (ein schräges Stück zwischen zwei Punkten im Abstand 0,5 m)
            var (vor0, vor1) = (Stelle(bis - 2.5f), Stelle(bis - 1.5f));
            var (nach0, nach1) = (Stelle(bis + 1.5f), Stelle(bis + 2.5f));
            (a, b) = (Vector2.Normalize(vor1 - vor0), Vector2.Normalize(nach1 - nach0));
            var kreuz = a.X * b.Y - a.Y * b.X;
            if (MathF.Abs(kreuz) < MathF.Sin(EckeAb)) continue;
            var q = nach0 - vor1;
            var bisEcke = (q.X * b.Y - q.Y * b.X) / kreuz;
            var punkt = vor1 + a * bisEcke;
            _ecke = (bis - 1.5f + bisEcke, bis + 1.5f - Vector2.Dot(nach0 - punkt, b), punkt, a, b);
            break;
        }
    }

    static Vector2 Rechts(Vector2 d) => new(-d.Y, d.X);

    Vector2 Stelle(float stelle) => Karrenblende.Verlaengert(_weg, stelle, _laenge);

    /// <summary>Abstand der Spur von der Wegmitte an dieser Stelle.</summary>
    float Seite(float stelle)
    {
        var t = Math.Clamp((stelle - (_laenge - WechselAb)) / (WechselAb - WechselBis), 0f, 1f);
        var aussen = Math.Clamp((_laenge - Marktparkplaetze.VorfeldVor - 2 - stelle) / 8f, 0f, 1f);
        return _spur + (Marktparkplaetze.Spur + Weiter * aussen * aussen * (3 - 2 * aussen) - _spur) * t * t * (3 - 2 * t);
    }

    Vector2 Ort(float stelle, bool hin)
    {
        var vor = hin ? 1f : -1f;
        if (_ecke is { } e)
        {
            var (d1, d2) = hin ? (e.Vorher, e.Nachher) : (-e.Nachher, -e.Vorher);
            var dreh = MathF.Atan2(d1.X * d2.Y - d1.Y * d2.X, Vector2.Dot(d1, d2)); // größer 0: rechtsherum
            var tan = MathF.Tan(Math.Abs(dreh) / 2);
            var mitte = (e.Davor + e.Danach) / 2;
            var seite = Seite(mitte);
            var halb = Halbmesser * tan + Math.Sign(dreh) * seite * tan; // so weit vor und hinter der Ecke (auf der Wegmitte gemessen) liegt der Bogen
            var strecke = halb + (e.Danach - e.Davor) / 2; // auf dem Weg: kürzer, wenn er die Ecke anschneidet
            var t = (stelle - mitte) * vor;
            if (Math.Abs(t) < strecke)
            {
                var anfang = e.Punkt - d1 * halb + Rechts(d1) * seite;
                var (x, z, _) = Parkbahn.Weiter(anfang.X, anfang.Y, Math.Atan2(d1.Y, d1.X), (t + strecke) / (2 * strecke) * Halbmesser * Math.Abs(dreh), Math.Sign(dreh) * Halbmesser);
                return new((float)x, (float)z);
            }
        }
        var richtung = Stelle(stelle + 0.3f) - Stelle(stelle - 0.3f);
        richtung = Vector2.Normalize(richtung) * vor;
        return Karrenblende.Verlaengert(_weg, stelle, _laenge) + Rechts(richtung) * Seite(stelle);
    }

    /// <summary>Zugpunkt und Kurs wie <see cref="Karrenblende.Zugpunkt"/>, auf den letzten Metern vor dem Markt auf der rechten Spur.</summary>
    public (Vector2 Zug, Vector2 Kurs) Zugpunkt(float meter, bool zumMarkt, float deichsel)
    {
        var vor = zumMarkt ? 1f : -1f;
        var stelle = meter + vor * deichsel;
        if (stelle < _laenge - WechselAb) return Karrenblende.Zugpunkt(_weg, _laenge, meter, zumMarkt, deichsel, _spur);
        return (Ort(stelle, zumMarkt), Vector2.Normalize(Ort(stelle + vor * 0.1f, zumMarkt) - Ort(stelle - vor * 0.1f, zumMarkt)));
    }
}
