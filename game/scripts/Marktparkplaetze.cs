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

    /// <summary>Gibt es für diese Karrenart Stellplätze? Pilot: nur für Handkarren; Pferdekarren halten auf der Straße am Spurrand (<see cref="SpurVon"/>).</summary>
    internal static bool HatPlatz(string typ) => typ == "Handkarren";

    /// <summary>Die Zufahrt mit Stellplätzen, an der dieser Weg endet, für diese Karrenart; null, wenn es dort (noch) keine gibt.</summary>
    internal static Marktzufahrt? Zufahrt(Vector2[] weg, string typ) => HatPlatz(typ) ? Strasse(weg) : null;

    /// <summary>Seitlicher Abstand der Spur von der Wegmitte vor dem Markt für diese Karrenart: Breite Wagen fahren weiter rechts, am Spurrand, damit der Gegenverkehr vorbeikommt.</summary>
    internal static float SpurVon(string typ) => typ == "Handkarren" ? Spur : Karrenblende.Breite(typ) / 2 + 0.1f;

    /// <summary>
    /// Hier wartet diese Karrenart, bis das Vorfeld frei ist (Meter Zugpunkt vor dem Ende). Der Handkarren kurz vor der Ecke (<see cref="VorfeldVor"/>). Pferdekarren
    /// fahren die Ecke aus der Wegmitte an und haben das Stück dorthin für sich; der Große wartet noch vor den engen Häusern am Kunibertswall.
    /// </summary>
    internal static float VorfeldVon(string typ) => typ switch { "Handkarren" => VorfeldVor, "Großer Pferdekarren" => 38f, _ => 33f };

    /// <summary>
    /// Hier hält diese Karrenart vorn (Meter Zugpunkt vor dem Ende): am Abzweig; die beiden Pferde des Großen bleiben etwas weiter zurück, damit Ausfahrende vorbeikommen. Führt sein Weg
    /// kurz vor dem Markt um eine scharfe Ecke, hält er schon davor am Spurrand (<see cref="GrossVorEcke"/>).
    /// </summary>
    internal static float WartenVon(string typ, bool ecke = false) => typ == "Großer Pferdekarren" ? ecke ? GrossVorEcke : 5f : WartenVor;

    /// <summary>
    /// Halt des Großen am Kunibertswall (Meter Zugpunkt vor dem Ende). Zwischen Ecke und Abzweig kommt sein Gespann nicht mehr an den Rand; näher an der Ecke streift es am Spurrand das
    /// Haus an ihrer Innenseite (unter 32 m 0,00 bis 0,04 m). Hier bleiben ihm 0,18 m, Handkarren auf der Gegenspur kommen mit 0,16 m vorbei (<c>MarktstrasseTests</c>).
    /// </summary>
    const float GrossVorEcke = 32f;

    /// <summary>So viele Meter vor dem Ende liegt der Zugpunkt, wenn dieser Wagen auf der Straße heimfährt, ohne geparkt zu haben: Das Heck steht nicht über das Ende hinaus.</summary>
    internal static float HeimVon(Marktzufahrt z, string typ) => Math.Max(z.HeimVor, Karrenblende.HofHeim(typ) + (float)Wegbogen.Gespann(typ).Deichsel);

    /// <summary>Die Zufahrt mit Stellplätzen, an deren Straße dieser Weg endet, gleich für welche Karrenart (alle stehen in derselben Schlange); sonst null.</summary>
    internal static Marktzufahrt? Strasse(Vector2[] weg)
    {
        if (weg.Length < 2) return null;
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
        if (weg.Length < 2) return bereich;
        // Größere Gespanne ragen vor dem Zugpunkt und hinter dem Drehpunkt weiter hinaus als ein Handkarren, für den QuerVor gilt
        var (kopf, heck) = (Karrenblende.Kopf(typ, deichsel) - Karrenblende.Kopf("Handkarren", (float)Wegbogen.Gespann("Handkarren").Deichsel), Karrenblende.HofHin(typ) - Karrenblende.HofHin("Handkarren"));
        if (typ == "Handkarren") (kopf, heck) = (0f, 0f);
        if (Strasse(weg) is null && Array.Exists(Alle, z => Vector2.Distance(weg[^1], z.Ende) < 1f)) bereich.Bis = Math.Min(bereich.Bis, laenge - QuerVor - deichsel - kopf);
        if (Vector2.Distance(weg[0], weg[^1]) > 1f && Strasse(weg.Reverse().ToArray()) is null && Array.Exists(Alle, z => Vector2.Distance(weg[0], z.Ende) < 1f)) bereich.Von = Math.Max(bereich.Von, QuerVor + heck);
        // Ein kurzer Weg kann dabei ganz verschwinden: dann ein leeres Stück (die Fahrt bleibt verborgen), nie Von hinter Bis
        if (bereich.Von > bereich.Bis) bereich.Von = bereich.Bis = Math.Clamp(bereich.Bis, 0f, laenge);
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
    /// <summary>So viel früher (Meter) wechseln Pferdekarren auf ihre Spur: Dann stehen auch ihre langen Gespanne in der Schlange ganz neben den Heimkehrern.</summary>
    const float Frueher = 18f;
    private readonly float _frueher, _weiter;

    public Marktzufahrt Zufahrt { get; }
    private readonly Vector2[] _weg;
    private readonly float _laenge, _spur, _markt;
    /// <summary>
    /// Pferdekarren passen in der scharfen Ecke nur aus der Wegmitte herum: Sie wechseln davor in die Mitte und haben die Straße bis zum Markt für sich (<see cref="Marktbild.Ganz"/>).
    /// Auf einer geraden Straße fahren und halten sie am Spurrand.
    /// </summary>
    public bool Ausholen { get; }
    /// <summary>Um die Ecke bis an den Spurrand kommt nur der Pferdekarren; das Gespann des Großen ist zu lang: Er hält davor (<see cref="Marktparkplaetze.WartenVon"/>), nur heim fährt er herum.</summary>
    private readonly bool _vornGanz;
    /// <summary>Braucht dieser Wagen die Straße zum Markt für sich, wenn sein Zugpunkt so weit vor dem Ende ist? Heim und auf der Fahrt um die Ecke; der Große, der schon davor hält, nur heim.</summary>
    public bool Ganz(bool hin, float vorEnde) => Ausholen && (!hin || !_vornGanz && vorEnde > Marktparkplaetze.WartenVor + 0.02f);
    /// <summary>Führt der Weg kurz vor dem Markt um eine scharfe Ecke?</summary>
    public bool Ecke => _ecke is not null;
    /// <summary>So viele Meter hinter der Ecke wechselt der Pferdekarren an den Spurrand, und auf so vielen.</summary>
    const float RandAb = 1f, RandLang = 6f;
    /// <summary>Halbmesser des Zugpunkts beim Ausholen, wie weit er hinter der Ecke außen fährt und auf wie vielen Metern er davor in die Mitte wechselt.</summary>
    const float AusholBogen = 1f, AusholWeite = 0.5f, AusholWechsel = 12f, AusholHeim = 3f;
    private readonly float _mitteAb;
    /// <summary>Die scharfe Ecke: wo sie auf dem Weg liegt, von der Straße davor und von der danach aus gemessen (gleich, wenn der Weg sie nicht anschneidet), der Schnittpunkt beider Straßen und ihre Richtungen.</summary>
    private readonly (float Davor, float Danach, Vector2 Punkt, Vector2 Vorher, Vector2 Nachher)? _ecke;

    public Marktanfahrt(Marktzufahrt zufahrt, Vector2[] weg, float spur, string typ = "Handkarren")
    {
        (Zufahrt, _weg, _spur, _markt) = (zufahrt, weg, spur, Marktparkplaetze.SpurVon(typ));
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
        Ausholen = _ecke is not null && typ != "Handkarren";
        _vornGanz = Ausholen && typ == "Großer Pferdekarren";
        (_frueher, _weiter) = typ == "Handkarren" ? (0f, Weiter) : (Frueher, 0f);
        // Am Kunibertswall ist es für den Großen eng (Bauplatz M11): Er wechselt später auf seine Spur und fährt 4 cm weiter innen
        if (Ausholen && typ == "Großer Pferdekarren") (_frueher, _markt) = (2f, _markt - 0.04f);
        _mitteAb = Marktparkplaetze.VorfeldVon(typ);
    }

    static Vector2 Rechts(Vector2 d) => new(-d.Y, d.X);

    Vector2 Stelle(float stelle) => Karrenblende.Verlaengert(_weg, stelle, _laenge);

    /// <summary>Abstand der Spur von der Wegmitte an dieser Stelle.</summary>
    float Seite(float stelle, bool hin)
    {
        if (Ausholen && !(hin && _vornGanz))
        {
            var z = Math.Clamp((_laenge - stelle - (_mitteAb + (hin ? 0f : AusholHeim) - AusholWechsel)) / AusholWechsel, 0f, 1f);
            return Rechtsspur(stelle) * z * z * (3 - 2 * z);
        }
        return Rechtsspur(stelle);
    }

    float Rechtsspur(float stelle)
    {
        var t = Math.Clamp((stelle - (_laenge - WechselAb - _frueher)) / (WechselAb - WechselBis), 0f, 1f);
        var aussen = Math.Clamp((_laenge - Marktparkplaetze.VorfeldVor - 2 - stelle) / 8f, 0f, 1f);
        return _spur + (_markt + _weiter * aussen * aussen * (3 - 2 * aussen) - _spur) * t * t * (3 - 2 * t);
    }

    /// <summary>Wie weit der Wechsel auf die Spur vor dem Markt hier ist: 0 noch auf der gewohnten Spur, 1 fertig. Bis dorthin fährt der Wagen vom Stadttor her auf seine Spur zurück (<see cref="Torspur"/>).</summary>
    internal float Gewechselt(float stelle)
    {
        var t = Math.Clamp((stelle - (_laenge - WechselAb - _frueher)) / (WechselAb - WechselBis), 0f, 1f);
        return t * t * (3 - 2 * t);
    }

    Vector2 Ort(float stelle, bool hin)
    {
        var vor = hin ? 1f : -1f;
        if (_ecke is { } e)
        {
            var (d1, d2) = hin ? (e.Vorher, e.Nachher) : (-e.Nachher, -e.Vorher);
            var dreh = MathF.Atan2(d1.X * d2.Y - d1.Y * d2.X, Vector2.Dot(d1, d2)); // größer 0: rechtsherum
            var tan = MathF.Tan(Math.Abs(dreh) / 2);
            if (Ausholen)
            {
                // Vor der Ecke in der Wegmitte, dahinter außen (heim dieselbe Bahn zurück): Schnittpunkt der beiden Geraden, darin der Bogen
                var (s1, s2) = hin ? (0f, -AusholWeite) : (AusholWeite, 0f);
                var (q1, q2) = (e.Punkt + Rechts(d1) * s1, e.Punkt + Rechts(d2) * s2);
                var t1 = ((q2 - q1).X * d2.Y - (q2 - q1).Y * d2.X) / (d1.X * d2.Y - d1.Y * d2.X);
                var schnitt = q1 + d1 * t1;
                var (ab, bis) = (t1 - AusholBogen * tan, Vector2.Dot(schnitt - q2, d2) + AusholBogen * tan); // Meter vor bzw. nach der Ecke, entlang der Straßen
                var (von, zu) = hin ? (e.Davor + ab, e.Danach + bis) : (e.Danach - ab, e.Davor - bis);
                var anteil = (stelle - von) / (zu - von);
                if (anteil is > 0 and < 1)
                {
                    var a0 = schnitt - d1 * (AusholBogen * tan);
                    var (x, z, _) = Parkbahn.Weiter(a0.X, a0.Y, Math.Atan2(d1.Y, d1.X), anteil * AusholBogen * Math.Abs(dreh), Math.Sign(dreh) * AusholBogen);
                    return new((float)x, (float)z);
                }
                if (hin ? anteil >= 1 : anteil <= 0) return hin ? q2 + d2 * (stelle - e.Danach) + Rechts(d2) * Rand(stelle - zu) : q1 + d1 * (e.Danach - stelle); // zwischen Ecke und Markt gerade weiter außen
                if (Math.Abs(stelle - (e.Davor + e.Danach) / 2) < 3) return hin ? q1 + d1 * (stelle - e.Davor) : q2 + d2 * (e.Davor - stelle); // auch wenn der Weg die Ecke anschneidet
                return Mitte();
            }
            var mitte = (e.Davor + e.Danach) / 2;
            var seite = Seite(mitte, hin);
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
        return Mitte();

        // Hinter der Ecke hinüber an den Spurrand: Dort hält der Pferdekarren, und Ausfahrende kommen vorbei
        float Rand(float seit)
        {
            if (_vornGanz) return 0f;
            var r = Math.Clamp((seit - RandAb) / RandLang, 0f, 1f);
            return (AusholWeite + _markt) * r * r * (3 - 2 * r);
        }

        Vector2 Mitte()
        {
            var richtung = Stelle(stelle + 0.3f) - Stelle(stelle - 0.3f);
            richtung = Ruhig(stelle, hin, richtung) ?? Vector2.Normalize(richtung) * vor;
            return Karrenblende.Verlaengert(_weg, stelle, _laenge) + Rechts(richtung) * Seite(stelle, hin);
        }
    }

    /// <summary>
    /// Der Kurs an einer scharfen Ecke weiter draußen in der Stadt, vor dem geraden Stück zum Markt, wie auf dem übrigen Weg (<see cref="Wegknicke"/>); sonst nichts. Ohne ihn spränge der
    /// Zugpunkt dort zur Seite, und das Pferd liefe ihm im Kreis hinterher (Gießerei an der Neusser Straße, Ecke am Eigelstein).
    /// </summary>
    Vector2? Ruhig(float stelle, bool hin, Vector2 gewohnt) =>
        stelle < _laenge - WechselBis && Wegknicke.Fuer(_weg).Kurs(stelle, (hin ? 1f : -1f) * Seite(stelle, hin), gewohnt) is { } kurs ? Vector2.Normalize(kurs) * (hin ? 1f : -1f) : null;

    /// <summary>
    /// Stellt ein langes Gespann, das hier ohne Anfahrt erscheint (Spiel geladen, Kamera zurück), so auf die Straße zum Markt, als wäre es hergefahren: Gestreckt aufgestellt stünde
    /// das Heck beim Spurwechsel und hinter der Ecke im Weg. Falsch: Er ist noch weit draußen, dort stimmt gestreckt.
    /// </summary>
    public bool Hinstellen(Gespannlauf l, float meter)
    {
        const float weit = 18f, schritt = 0.1f;
        var deichsel = (float)l.Deichsel;
        if (meter + deichsel < _laenge - WechselAb - _frueher) return false;
        for (var i = (int)(weit / schritt); i >= 0; i--)
        {
            var (zug, kurs) = Zugpunkt(meter - i * schritt, true, deichsel);
            if (i == (int)(weit / schritt)) { l.Setzen(zug.X, zug.Y, kurs.X, kurs.Y); continue; }
            var (kx, kz) = Karrenblende.KursAnDeichsel(kurs.X, kurs.Y, l);
            l.Weiter(zug.X, zug.Y, kx, kz, Gespannlauf.Schnapp);
        }
        return true;
    }

    /// <summary>Zugpunkt und Kurs wie <see cref="Karrenblende.Zugpunkt"/>, auf den letzten Metern vor dem Markt auf der rechten Spur.</summary>
    public (Vector2 Zug, Vector2 Kurs) Zugpunkt(float meter, bool zumMarkt, float deichsel)
    {
        var vor = zumMarkt ? 1f : -1f;
        var stelle = meter + vor * deichsel;
        if (stelle < _laenge - WechselAb - _frueher) return Karrenblende.Zugpunkt(_weg, _laenge, meter, zumMarkt, deichsel, _spur);
        return (Ort(stelle, zumMarkt), Ruhig(stelle, zumMarkt, Stelle(stelle + 0.3f) - Stelle(stelle - 0.3f)) ?? Vector2.Normalize(Ort(stelle + vor * 0.1f, zumMarkt) - Ort(stelle - vor * 0.1f, zumMarkt)));
    }
}
