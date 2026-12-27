using Huelle = Reichsgilde.Marktflaeche.Rechteck;

namespace Reichsgilde;

/// <summary>
/// Eine Figur prüft ihre Entscheidung vor den Wagen (<see cref="Karrenausweichen"/>) an deren wirklicher Fahrt (Darstellung, 25.12.2026, ohne Godot, <c>KarrenvorschauTests</c>).
/// Entschieden wird nach einem geraden Streifen vor dem Wagen; sein Kasten schwenkt an Ecken und Einfahrten aber bis 1,8 m daneben und ist erst Sekunden später dort.
///
/// So geht es:
///   • Anhalten vor einem fahrenden Wagen nur, wenn Weitergehen ihn beinahe berührte; fährt ein langsamerer in ihre Richtung, geht sie lieber in seinem Tempo. Wer anhält, bleibt
///     eine Weile stehen, statt hin und her zu wechseln (<see cref="Halten"/>). Vor stehenden Wagen bleibt der Halt, wie er ist (<see cref="HaltVorStehenden"/>).
///   • Sie spielt ihre Entscheidung gegen die vorausgerechneten Lagen der Wagen durch (<see cref="Karrenvorlauf"/>), mit ihrem eigenen Schritt, ihrer Bremse und den Hauswänden.
///   • Berührt sie dabei keiner, bleibt es bei der Entscheidung: Das ist fast immer so.
///   • Sonst vergleicht sie sechs Pläne: rechts, links oder hier weitergehen, hier, rechts oder links stehen bleiben. Es gewinnt der mit den kleinsten Kosten.
///   • Den Plan behält sie, bis die gewöhnliche Entscheidung wieder mit <see cref="Frei"/> Luft vorbeiführt; einen anderen nimmt sie nur, wenn er deutlich besser ist.
/// </summary>
internal static class Karrenvorschau
{
    /// <summary>So weit (Meter Fahrt des Wagens) prüft sie ihre Entscheidung; hat sie einen Plan oder vergleicht sie welche, die ganze Vorausrechnung.</summary>
    const float Weit = 14f, Fern = Karrenvorlauf.Weite;

    /// <summary>Rechenschritt: so viele Meter weit kommt der Schnellste dabei höchstens; näher als <see cref="Fein"/> Meter am Wagen ein Drittel davon.</summary>
    const float Schritt = 0.5f, Fein = 1.2f;

    /// <summary>So viele Meter Weg hinter ihrer Stelle gilt noch der Raum wie im Bild (<see cref="Geher.LinksHier"/>).</summary>
    const float Nahe = 0.5f;

    /// <summary>Weniger Luft (Meter) zählt als Berührung, weniger als <see cref="LuftGut"/> kostet ein wenig; ihren Plan gibt sie erst ab <see cref="Frei"/> auf.</summary>
    const float Rand = 0.05f, LuftGut = 0.2f, Frei = 0.15f;

    /// <summary>Kosten: je Sekunde im Wagen, für einen anderen Plan als den gewählten; um so viel lieber bleibt sie stehen, als knapp auszuweichen.</summary>
    const float Dauer = 0.1f, Wechsel = 0.15f, Stehen = 0.3f;

    /// <summary>
    /// Ruhe beim Warten (Sekunden bei Spieltempo 1, Meter): So lange bleibt sie mindestens stehen oder geht weiter, bevor sie wieder wechselt; sie geht erst los, wenn mehr als
    /// <see cref="Los"/> frei sind, und hält vorher nur, wenn das Stehen frei ist oder um <see cref="Besser"/> besser.
    /// </summary>
    const float Ruhe = 2.5f, Los = 0.3f, Besser = 0.15f;

    /// <summary>Ein Plan, der in dieser Zeit zwischen Gehen und Stehen wechselt, kostet so viel mehr, und noch mehr, wenn auch er berührt (1,5 entspricht 15 cm Tiefe).</summary>
    const float Umschalten = 0.5f, UmschaltenHart = 1.5f;

    /// <summary>So viele Sekunden (bei Spieltempo 1) braucht, wer schon eine Sekunde von anderen aufgehalten wird, noch bis zum Anfahren.</summary>
    const float Aufhalten = 1f, Anfahrverzug = 2f;

    /// <summary>Ein Wagen fährt „in ihre Richtung“ ab diesem Kosinus, und so weit neben, hinter und vor ihr (Meter) zählt er beim Folgen.</summary>
    const float Gleich = 0.7f, Daneben = 3f, Zurueck = 4f, Voraus = 8f;

    /// <summary>
    /// Langsameren folgt sie nicht, weil das wie Stehen aussähe: unter so vielen Metern je Sekunde bei Spieltempo 1 oder so viel ihres Gehtempos (unter 0,2 zeigt die Figur „Stehen“).
    /// </summary>
    const float Folgbar = 0.3f, FolgbarAnteil = 0.25f;

    /// <summary>Kommt ein Wagen ihrem Weg nicht so nahe (Meter), wird nichts durchgespielt. So weit von der Mitte seines Kastens ist auch das Zugtier noch über 2 m weg.</summary>
    const float Reichweite = 3f, Weitab = 9f;

    /// <summary>
    /// Ein ganzer Meter ihres Weges: Ort, Richtung nach rechts, ihre Spur und die Ränder, bis zu denen sie kann (Wegrand, auf dem Markt die Stände), dazu dieselben, wo eine Hauswand davor steht.
    /// </summary>
    internal readonly record struct Wegmeter(float X, float Z, float Rx, float Rz, float Spur, float Links, float Rechts, float WandLinks, float WandRechts, bool Pflaster);

    /// <summary>
    /// Wie weit eine Figur hier nach links und rechts kann, ohne einen Marktstand zu streifen; null: kein Markt in der Nähe. Auf dem Pflaster (<c>Auf</c>) zählt nur das, davor auch die
    /// Breite ihres Weges.
    /// </summary>
    internal delegate (float Links, float Rechts, bool Auf)? Marktraum(float x, float z, float rx, float rz, float radius);

    /// <summary>Was sich eine Figur von Bild zu Bild merkt: ihren Plan (0 = keiner) und die nächsten Meter ihres Weges, jeder nur einmal gerechnet.</summary>
    internal sealed class Merkzettel
    {
        internal int Plan;
        internal readonly Wegmeter[] Linie = new Wegmeter[Karrenausweichen.Sicht + 3];
        internal int Ab, Zahl;
        internal object? Weg;
        /// <summary>Sie erscheint eben erst, und auch mit dem besten Plan berührte sie ein Wagen: Bis das vorbei ist, bleibt sie verborgen.</summary>
        internal bool Verborgen;

        /// <summary>Steht sie vor den Wagen, seit wann (Sekunden bei Spieltempo 1, wie <see cref="Karrenausweichen.Geduld"/>) und wie lange halten andere sie schon auf.</summary>
        internal bool Steht;
        /// <summary>Sie geht vor dem Wagen in ihrer Spur weiter, weil die reicht (<see cref="Weiter"/>).</summary>
        internal bool InSpur;
        internal float Seit = 99f, Gehemmt;

        internal void Vergessen() => (Plan, Zahl, Weg, Verborgen, Steht, Seit, Gehemmt, InSpur) = (0, 0, null, false, false, 99f, 0f, false);
    }

    /// <summary>
    /// Eine Figur auf ihrem Weg: Mittellinie und Länge, wie weit sie ist, ihre Nummer (für ihre Spur) und der Versatz am Anfang; dazu Körper, seitliche Lage, geplantes Gehtempo,
    /// Bremse und Ausweichdrehung. <paramref name="Ungesehen"/>: Sie ist noch nicht im Bild und steht darum gleich an ihrem Ziel, statt hinüberzugehen.
    /// <paramref name="Sekunden"/>: dieses Bild in Sekunden bei Spieltempo 1; <paramref name="Aufgehalten"/>: Andere (nicht die Wagen) halten sie auf;
    /// <paramref name="ZielDraussen"/>: Am Ende ihres Weges bleibt sie im Freien stehen, statt in einem Haus zu verschwinden; <paramref name="Spiel"/>: das Spieltempo;
    /// <paramref name="LinksHier"/> und <paramref name="RechtsHier"/>: wie weit sie an ihrer Stelle jetzt wirklich zur Seite kann (Meter rechts der Wegmitte, wie im Bild).
    /// </summary>
    internal readonly record struct Geher(Passantenspur.IMittellinie Weg, float Laenge, float Strecke, int Nummer, (float X, float Z) Start, float Radius, float Quer, float Tempo, float Bremse, float Winkel, bool Ungesehen,
        float Sekunden = 0f, bool Aufgehalten = false, bool ZielDraussen = false, float Spiel = 1f, float LinksHier = float.NegativeInfinity, float RechtsHier = float.PositiveInfinity);

    /// <summary>Die Entscheidung <paramref name="e"/> mit dem Halt nach der Ruhe-Regel, wenn dabei kein Wagen die Figur berührt, sonst der beste Plan.</summary>
    /// <param name="weg">Orte auf ihrem Weg wie für <see cref="Karrenausweichen.Rechnen"/>.</param>
    /// <param name="stadt">Die Hauswände.</param>
    /// <param name="markt">Der Raum auf Marktplätzen.</param>
    /// <param name="stehHalt">Der Halt vor den Wagen, die nicht fahren (<see cref="HaltVorStehenden"/>).</param>
    internal static Karrenausweichen.Ergebnis Pruefen(Merkzettel merk, in Geher g, in Karrenausweichen.Ergebnis e, IReadOnlyList<Karrenausweichen.Streifen> wagen,
        ReadOnlySpan<Karrenausweichen.Probe> weg, Begehbarkeit? stadt, Marktraum? markt = null, float stehHalt = float.PositiveInfinity)
    {
        merk.Gehemmt = g.Aufgehalten ? merk.Gehemmt + g.Sekunden : 0f;
        var ergebnis = Entscheiden(merk, g, e, wagen, weg, stadt, markt, stehHalt, out var folgt);
        var steht = !folgt && ergebnis.Halt < 0.5f; // unter einem halben Meter Halt steht sie so gut wie
        (merk.Steht, merk.Seit) = (steht, steht == merk.Steht ? merk.Seit + g.Sekunden : 0f);
        return ergebnis;
    }

    static Karrenausweichen.Ergebnis Entscheiden(Merkzettel merk, in Geher g, Karrenausweichen.Ergebnis e, IReadOnlyList<Karrenausweichen.Streifen> wagen,
        ReadOnlySpan<Karrenausweichen.Probe> weg, Begehbarkeit? stadt, Marktraum? markt, float stehHalt, out bool folgt)
    {
        folgt = false;
        var erscheint = merk.Zahl == 0 || merk.Verborgen;
        merk.Verborgen = false;
        var faehrt = false;
        for (var w = 0; w < wagen.Count; w++) faehrt |= Faehrt(wagen[w]);
        if (!faehrt) { (merk.Plan, merk.InSpur) = (0, false); return e; }
        if (merk.Plan == 0 && !merk.Steht && !merk.InSpur && float.IsInfinity(e.Halt) && !InReichweite(wagen, weg)) return e;
        LinieLaden(merk, g, stadt, markt);
        if (merk.Zahl < 2) { merk.Plan = 0; return e; }

        var gewohnt = g with { Ungesehen = g.Ungesehen && e.Aktiv };
        (e, var folgetempo) = Halten(merk, gewohnt, e, wagen, weg, stehHalt);
        folgt = folgetempo > 0f;
        // Folgt sie einem Wagen, geht sie mit dessen Tempo ohne Halt
        if (folgt) gewohnt = gewohnt with { Tempo = folgetempo };
        var (geht, halt) = folgt ? (true, float.PositiveInfinity) : (e.Halt >= 0.5f, e.Halt);
        var (kosten, trifft, luft, _) = Durchspielen(merk, gewohnt, wagen, e.Ziel, geht, e.Not, merk.Plan == 0 ? Weit : Fern, halt, 0f, e.Aktiv);
        if (!trifft && (merk.Plan == 0 || luft > Frei)) { merk.Plan = 0; return e; }

        var platz = Platz(merk, g, g.Strecke - merk.Ab);
        var (links, rechts, hier) = (platz.WandLinks, platz.WandRechts, platz.Quer(g.Quer - platz.Spur));
        // Der Preis ohne Berührung und bei genug Luft. Der billigste kommt zuerst dran: Geht er gut, kann keiner mehr besser sein
        Span<float> preis = stackalloc float[7];
        for (var i = 1; i <= 6; i++)
        {
            var (z, weiter) = Plan(i);
            preis[i] = (merk.Plan == i ? 0f : merk.Plan != 0 ? Wechsel : 0.01f) - Stehen + (Wechselt(weiter) ? Umschalten : 0f) + 0.002f * Math.Abs(Math.Clamp(z, links, rechts) - hier);
        }
        var bleiben = merk.Plan == 0 ? 0f : Wechsel;
        var (bester, gut, beruehrt) = (0, trifft ? float.MaxValue : kosten + bleiben, trifft);
        while (true)
        {
            var i = 1;
            for (var k = 2; k <= 6; k++) if (preis[k] < preis[i]) i = k;
            if (preis[i] >= gut) break;
            var (z, weiter) = Plan(i);
            var plan = Durchspielen(merk, g, wagen, z, weiter, true, Fern, float.PositiveInfinity, gut - preis[i]);
            // Ein Gehplan, der knapp vorbeiführt, verliert den Vorzug wieder; ein früher Wechsel in die Berührung kostet noch mehr
            var summe = plan.Kosten + preis[i] + (weiter && plan.Fahrend < LuftGut ? Stehen : 0f) + (plan.Trifft && Wechselt(weiter) ? UmschaltenHart - Umschalten : 0f);
            if (summe < gut) (bester, gut, beruehrt) = (i, summe, plan.Trifft);
            preis[i] = float.MaxValue;
        }
        // Bei der Entscheidung hat sie nach der ersten Berührung aufgehört; ganz gerechnet wird sie nur, wenn es darauf ankommt
        if (trifft && gut >= kosten + bleiben && gut >= Durchspielen(merk, gewohnt, wagen, e.Ziel, geht, e.Not, Fern, halt, float.MaxValue, e.Aktiv).Kosten + bleiben) (bester, beruehrt) = (0, true);
        (merk.Plan, merk.Verborgen) = (bester, erscheint && beruehrt);
        if (bester == 0) return e;
        folgt = false;
        (var ziel, geht) = Plan(bester);
        ziel = Math.Clamp(ziel, links, rechts);
        return new(ziel, Math.Sign(ziel - hier), true, true, ziel, ziel, geht ? float.PositiveInfinity : 0f);

        // Ginge dieser Plan, obwohl sie eben erst stehen geblieben ist, oder umgekehrt?
        bool Wechselt(bool weiter) => weiter == merk.Steht && merk.Seit < Ruhe;

        // Rechts und links heißt überall bis an den Rand, wo der auch liegt
        (float Ziel, bool Geht) Plan(int nummer) => nummer switch
        {
            1 => (float.PositiveInfinity, true), 2 => (float.NegativeInfinity, true), 3 => (hier, true),
            4 => (hier, false), 5 => (float.PositiveInfinity, false), _ => (float.NegativeInfinity, false),
        };
    }

    /// <summary>
    /// Der Halt nach der Ruhe-Regel, zuerst an der Frage „ginge Weitergehen?“: Geht sie, hält sie nur an, wenn sie den fahrenden Wagen sonst näher als <see cref="LuftGut"/> käme
    /// (in den ersten <see cref="Ruhe"/> Sekunden nach dem Losgehen erst bei einer Berührung), und geht lieber in seinem Tempo mit; steht sie, geht sie erst nach dieser Zeit
    /// wieder los, mit mehr als <see cref="Los"/> Luft. Zurück kommen die Entscheidung und beim Mitgehen das Tempo (sonst 0).
    /// </summary>
    static (Karrenausweichen.Ergebnis E, float Folgt) Halten(Merkzettel merk, in Geher g, in Karrenausweichen.Ergebnis e, IReadOnlyList<Karrenausweichen.Streifen> wagen,
        ReadOnlySpan<Karrenausweichen.Probe> weg, float stehHalt)
    {
        var verlangt = !float.IsInfinity(e.Halt);
        // Neu entschieden wird nur vor fahrenden Wagen: Vor stehenden bleibt der Halt, wie er ist (und zählt zur Geduld)
        // Geht sie schon in ihrer Spur vorbei, bleibt es dabei, auch wenn das Ausweichen in diesem Bild ohne Halt auskommt: Sonst schaltete ihr Ziel an der Kante Bild für Bild um
        if (!verlangt && !merk.Steht && merk.InSpur && Weiter(merk, g, wagen, weg, e, stehHalt) is var spur && merk.InSpur) return (spur, 0f);
        if (verlangt ? e.Steht : !merk.Steht) return (e, 0f);
        var luft = Luft(merk, g, wagen, e, true, float.PositiveInfinity);
        if (!merk.Steht)
        {
            if (luft >= (merk.Seit < Ruhe ? Rand : LuftGut)) return (Weiter(merk, g, wagen, weg, e, stehHalt), 0f);
            if (Folgetempo(merk, g, wagen, weg, e, LuftGut) is > 0f and var v) return (e with { Halt = Karrenausweichen.Bremszeit * v, Steht = false }, v);
            var stehen = Luft(merk, g, wagen, e, e.Halt >= 0.5f, e.Halt);
            return (stehen >= LuftGut || stehen > luft + Besser ? e : Weiter(merk, g, wagen, weg, e, stehHalt), 0f);
        }
        if (merk.Seit >= Ruhe)
        {
            if (luft > Los) return (Weiter(merk, g, wagen, weg, e, stehHalt), 0f);
            if (Folgetempo(merk, g, wagen, weg, e, Los) is > 0f and var v) return (e with { Halt = Karrenausweichen.Bremszeit * v, Steht = false }, v);
        }
        // Stehen bleiben: dort, wo sie ist, wenn der Wagen mit genug Luft vorbeifährt (der Rand der Sperre wandert mit ihm, ihm träte sie in kleinen Schritten nach), sonst am Rand
        var hier = e with { Halt = 0f, Ziel = g.Quer, Aktiv = true, Steht = false };
        return (!e.Aktiv || Luft(merk, g, wagen, hier, false, 0f) >= LuftGut ? hier : hier with { Ziel = e.Ziel }, 0f);
    }

    /// <summary>
    /// Der Halt vor dem fahrenden Wagen gilt nicht, sie geht weiter: in ihrer Spur, wenn die reicht. Das Ziel einer Haltenden ist zum Warten gedacht und liegt oft 2 m daneben, wo andere
    /// stehen. Hinüber in die Spur erst ab <see cref="Los"/>, darin bleibt sie ab <see cref="LuftGut"/>; Platz vor anderen hat sie dort nur vom Wagen weg. Hinter oder neben einem
    /// langsameren Wagen in ihrer Richtung gilt das nicht: Dem folgt sie.
    /// </summary>
    static Karrenausweichen.Ergebnis Weiter(Merkzettel merk, in Geher g, IReadOnlyList<Karrenausweichen.Streifen> wagen, ReadOnlySpan<Karrenausweichen.Probe> weg, in Karrenausweichen.Ergebnis e,
        float stehHalt)
    {
        var frei = e with { Halt = stehHalt, Steht = !float.IsInfinity(stehHalt) };
        var spur = Platz(merk, g, g.Strecke - merk.Ab).Spur;
        if (!e.Aktiv || Math.Abs(e.Ziel - spur) < 0.01f || Vordermann(g, wagen, weg, 0f) < g.Tempo) { merk.InSpur = false; return frei; }
        var inSpur = frei with { Ziel = spur, Not = false, Links = e.Ziel < spur ? float.MinValue : Math.Max(spur, g.Quer), Rechts = e.Ziel > spur ? float.MaxValue : Math.Min(spur, g.Quer) };
        merk.InSpur = Luft(merk, g, wagen, inSpur, true, float.PositiveInfinity) >= (!merk.InSpur ? Los : merk.Seit < Ruhe ? Rand : LuftGut);
        return merk.InSpur ? inSpur : frei;
    }

    // Die kleinste Luft zu den fahrenden Wagen (zu stehenden nur eine Berührung), wenn sie so geht: zum Ziel der Entscheidung, mit ihrem Halt
    static float Luft(Merkzettel merk, in Geher g, IReadOnlyList<Karrenausweichen.Streifen> wagen, in Karrenausweichen.Ergebnis e, bool geht, float halt) =>
        Durchspielen(merk, g, wagen, e.Ziel, geht, e.Not, Fern, halt, float.MaxValue, e.Aktiv).Fahrend;

    // Das Tempo des langsamsten Wagens, der neben oder vor ihr in ihre Richtung fährt, wenn sie mit ihm so viel Luft behält; sonst 0
    static float Folgetempo(Merkzettel merk, in Geher g, IReadOnlyList<Karrenausweichen.Streifen> wagen, ReadOnlySpan<Karrenausweichen.Probe> weg, in Karrenausweichen.Ergebnis e, float luft)
    {
        var tempo = Vordermann(g, wagen, weg, Math.Max(Folgbar * g.Spiel, FolgbarAnteil * g.Tempo));
        if (float.IsInfinity(tempo)) return 0f;
        tempo = Math.Min(tempo, g.Tempo); // nie schneller als sie geht
        return Luft(merk, g with { Tempo = tempo }, wagen, e, true, float.PositiveInfinity) >= luft ? tempo : 0f;
    }

    // Das Tempo des langsamsten Wagens (ab so viel), der neben oder vor ihr in ihre Richtung fährt; unendlich: keiner
    static float Vordermann(in Geher g, IReadOnlyList<Karrenausweichen.Streifen> wagen, ReadOnlySpan<Karrenausweichen.Probe> weg, float mindestens)
    {
        var hier = weg[Math.Min(1, weg.Length - 1)];
        var (x, z, vx, vz) = (hier.X + hier.Rx * g.Quer, hier.Z + hier.Rz * g.Quer, hier.Rz, -hier.Rx); // wo sie ist und wohin sie geht
        var tempo = float.PositiveInfinity;
        for (var w = 0; w < wagen.Count; w++)
        {
            if (wagen[w].Tempo < mindestens || !Faehrt(wagen[w])) continue;
            var k = wagen[w].Teile[0];
            var (dx, dz) = (k.X - x, k.Z - z);
            var (vor, quer) = (dx * vx + dz * vz, Math.Abs(dz * vx - dx * vz));
            if (k.Ux * vx + k.Uz * vz > Gleich && vor > -Zurueck && vor < Voraus && quer < Daneben) tempo = Math.Min(tempo, wagen[w].Tempo);
        }
        return tempo;
    }

    [ThreadStatic] static List<Karrenausweichen.Streifen>? _stehende;

    /// <summary>
    /// Der Halt vor den Wagen, die nicht fahren, wenn ein fahrender sie anhalten will: Lässt die Vorschau sie doch weitergehen, gilt er weiter (sonst liefe sie hinein, sobald
    /// der fahrende vorbei ist). Unendlich, wenn sie ohnehin nur vor stehenden hält oder gar nicht. Die übrigen Werte wie für <see cref="Karrenausweichen.Rechnen"/>.
    /// </summary>
    internal static float HaltVorStehenden(in Karrenausweichen.Ergebnis e, ReadOnlySpan<Karrenausweichen.Probe> weg, IReadOnlyList<Karrenausweichen.Streifen> wagen, float radius,
        float spur, float jetzt, float links, float rechts, int seite, ReadOnlySpan<(float Links, float Rechts)> raum)
    {
        if (float.IsInfinity(e.Halt) || e.Steht) return float.PositiveInfinity;
        var stehende = _stehende ??= new();
        stehende.Clear();
        for (var w = 0; w < wagen.Count; w++) if (!Faehrt(wagen[w])) stehende.Add(wagen[w]);
        return stehende.Count == 0 ? float.PositiveInfinity : Karrenausweichen.Rechnen(weg, stehende, radius, spur, jetzt, links, rechts, seite, raum).Halt;
    }

    /// <summary>
    /// Ihre Spur an einer Stelle und wie weit sie dort zur Seite kann: der Platz neben der Spur wie im Spiel (<see cref="Passantenspur.Platz"/>), dazu die Ränder mit den Hauswänden.
    /// </summary>
    readonly record struct Raum(float Spur, float Links, float Rechts, float WandLinks, float WandRechts)
    {
        /// <summary>Wo man sie sieht (Meter rechts der Wegmitte), wenn sie um <paramref name="aus"/> neben ihre Spur will.</summary>
        internal float Quer(float aus) => Math.Clamp(Spur + Math.Clamp(aus, Links, Rechts), WandLinks, WandRechts);
    }

    static Raum Platz(Merkzettel merk, in Geher g, float s)
    {
        var a = Anteil(merk, g, s);
        ref readonly var p = ref merk.Linie[(int)s];
        ref readonly var n = ref merk.Linie[(int)s + 1];
        var spur = Zwischen(p.Spur, n.Spur, a);
        var (links, rechts) = Passantenspur.Platz(merk.Ab + s, g.Laenge, spur, Zwischen(p.Links, n.Links, a), Zwischen(p.Rechts, n.Rechts, a), p.Pflaster, g.Start != (0f, 0f));
        return new(spur, links, rechts, Zwischen(p.WandLinks, n.WandLinks, a), Zwischen(p.WandRechts, n.WandRechts, a));
    }

    // Ein stehender Wagen (oder einer ohne Vorausrechnung) zählt mit seinem Umriss
    static bool Faehrt(Karrenausweichen.Streifen w) => w.Tempo >= Karrenausweichen.Steht && w.Vorlauf is { Zahl: > 1 };

    /// <summary>
    /// Was es kostet, wenn sie so geht oder steht, ob ein Wagen sie dabei berührt und wie knapp es wird: 10 je Meter Tiefe im Wagen, <see cref="Dauer"/> je Sekunde darin, ein wenig für
    /// fehlende Luft. Gerechnet wird mit denselben Schritten wie im Bild (<see cref="Karrenausweichen.Schritt"/>, Bremse, Anfahren), nur gröber. Kostet es bei einer Berührung schon
    /// <paramref name="hoechstens"/>, hört sie auf: Mehr muss niemand wissen. <c>Fahrend</c>: die kleinste Luft zu den fahrenden Wagen, zu stehenden zählt nur die Berührung.
    /// </summary>
    static (float Kosten, bool Trifft, float Luft, float Fahrend) Durchspielen(Merkzettel merk, in Geher g, IReadOnlyList<Karrenausweichen.Streifen> wagen, float ziel, bool geht, bool not, float weit,
        float halt, float hoechstens, bool aktiv = true)
    {
        var linie = merk.Linie;
        var takt = Math.Max(1f, g.Tempo / 1.3f);
        var schnellster = geht ? g.Tempo : 0f;
        // Wo jeder Wagen gerade ist und bis wohin er zählt; Vorbei: er ist vorbei oder am Ende seiner Vorausrechnung, Steht: Er zählt immer mit seinem Umriss
        const int vorbei = -1, steht = -2;
        Span<int> lage = stackalloc int[wagen.Count], letzte = stackalloc int[wagen.Count];
        for (var w = 0; w < lage.Length; w++)
        {
            var faehrt = Faehrt(wagen[w]);
            (lage[w], letzte[w]) = faehrt ? (0, Math.Min((int)(weit / Karrenvorlauf.Raster) + 1, wagen[w].Vorlauf!.Zahl - 1)) : (steht, 0);
            schnellster = Math.Max(schnellster, wagen[w].Tempo);
        }
        var grob = Schritt / Math.Max(schnellster, 0.3f);
        var anfang = g.Strecke - merk.Ab;
        var (s, bremse, winkel) = (anfang, g.Bremse, g.Winkel);
        var platz = Platz(merk, g, s);
        var aus = (g.Ungesehen ? Math.Clamp(ziel, platz.WandLinks, platz.WandRechts) : g.Quer) - platz.Spur;
        // Ohne gesperrte Lage kehrt sie wie im Bild gemächlich in ihre Spur zurück
        var e = new Karrenausweichen.Ergebnis(ziel, 0, aktiv, not, ziel, ziel, geht ? float.PositiveInfinity : 0f);
        // Den Seitschritt dieses Bildes hat sie schon getan, wenn man sie sieht; nach vorn geht sie erst bis zum nächsten Bild. Ohne ihn hinkte die Rechnung zur Seite ein Bild nach
        if (g.Sekunden > 0f && !g.Ungesehen)
        {
            var (bild, wirklich, vorher) = (g.Sekunden / g.Spiel, g.Tempo * g.Bremse, aus);
            aus = Karrenausweichen.Schritt(aus, Math.Clamp(ziel, platz.WandLinks, platz.WandRechts) - platz.Spur, e, Math.Max(wirklich, 0.4f * g.Tempo), winkel, bild);
            var rate = (aus - vorher) / bild;
            winkel = Passantenspur.Drehen(winkel, wirklich > 0.05f && Math.Abs(rate) > 0.01f ? Passantenspur.Ausweichwinkel(wirklich, rate) : 0f, bild * Math.Max(1f, wirklich / 1.3f));
        }
        var (t, kosten, tief, enge, fahrend, zuletzt) = (0f, 0f, 0f, 99f, 99f, 0f);
        var (aufgehalten, angekommen) = (merk.Gehemmt >= Aufhalten, false);
        while (true)
        {
            var dt = zuletzt < Fein ? grob / 3 : grob;
            t += dt;
            var einer = false;
            for (var w = 0; w < lage.Length; w++)
            {
                if (lage[w] < 0) continue;
                var (v, i, ende) = (wagen[w].Vorlauf!, lage[w], letzte[w]);
                while (i < ende && (v.Zeit(i) + v.Zeit(i + 1)) / 2 < t) i++;
                lage[w] = i < ende ? i : vorbei;
                einer |= i < ende;
            }
            if (!einer) break;

            // Sie geht weiter wie in den nächsten Bildern; wen andere aufhalten, der fährt erst nach ein paar Sekunden an
            var vorher = bremse;
            var laeuft = geht && !angekommen;
            if (laeuft)
            {
                var soll = aufgehalten && t * g.Spiel < Anfahrverzug ? 0f : float.IsInfinity(halt) ? 1f : (e with { Halt = Math.Max(halt - (s - anfang), 0f) }).Bremse(g.Tempo);
                bremse = soll <= bremse ? soll : Math.Min(soll, bremse + Passantenausweichen.Anfahren * dt);
            }
            else bremse = 0f;
            var tempo = laeuft ? g.Tempo * (vorher + bremse) / 2 : 0f;
            s += tempo * dt;
            if (merk.Ab + s >= g.Laenge)
            {
                // Am Ziel: Im Haus ist sie fort, im Freien bleibt sie dort stehen
                if (!g.ZielDraussen || merk.Ab + merk.Zahl - 1 < g.Laenge) break;
                (s, angekommen) = (Math.Max(0f, g.Laenge - merk.Ab - 0.001f), true);
            }
            var k = (int)s;
            if (k + 1 >= merk.Zahl) break; // so weit reicht es nicht
            var raum = Platz(merk, g, s);
            var neu = Karrenausweichen.Schritt(aus, Math.Clamp(ziel, raum.WandLinks, raum.WandRechts) - raum.Spur, e, Math.Max(tempo, 0.4f * g.Tempo), winkel, dt);
            var rate = (neu - aus) / dt;
            aus = neu;
            winkel = Passantenspur.Drehen(winkel, tempo > 0.05f && Math.Abs(rate) > 0.01f ? Passantenspur.Ausweichwinkel(tempo, rate) : 0f, dt * Math.Max(1f, tempo / 1.3f));
            var (a, quer) = (Anteil(merk, g, s), raum.Quer(aus));
            // An ihrer Stelle gilt der Raum wie im Bild: Die gemerkte Linie hat nur ganze Meter und rechnet am Rand des Marktpflasters mit Platz, den sie dort nicht hat
            if (s - anfang < Nahe) quer = MathF.Max(g.LinksHier, MathF.Min(quer, g.RechtsHier));
            ref readonly var p = ref linie[k];
            ref readonly var n = ref linie[k + 1];
            var (x, z) = (Zwischen(p.X, n.X, a) + Zwischen(p.Rx, n.Rx, a) * quer, Zwischen(p.Z, n.Z, a) + Zwischen(p.Rz, n.Rz, a) * quer);

            zuletzt = 99f;
            for (var w = 0; w < lage.Length; w++)
            {
                if (lage[w] == vorbei) continue;
                float ab;
                var parkt = lage[w] == steht;
                if (parkt) ab = Abstand(wagen[w].Teile[0], wagen[w].Teile[1], x, z);
                else
                {
                    var v = wagen[w].Vorlauf!;
                    ref readonly var kasten = ref v.Kasten(lage[w]);
                    var (dx, dz) = (x - kasten.X, z - kasten.Z);
                    ab = dx * dx + dz * dz > Weitab * Weitab ? 99f : Abstand(kasten, v.Zug(lage[w]), x, z);
                    if (ab - g.Radius > 2f && dx * kasten.Ux + dz * kasten.Uz < -kasten.HalbU - 2f) lage[w] = vorbei;
                }
                zuletzt = Math.Min(zuletzt, ab - g.Radius);
                if (!parkt || ab - g.Radius < Rand) fahrend = Math.Min(fahrend, ab - g.Radius);
            }
            enge = Math.Min(enge, zuletzt);
            if (zuletzt < Rand)
            {
                (tief, kosten) = (Math.Max(tief, Rand - zuletzt), kosten + Dauer * dt * takt);
                if (kosten + 10f * tief >= hoechstens) break;
            }
            else if (zuletzt < LuftGut) kosten += 0.02f * (LuftGut - zuletzt) / LuftGut * dt * takt;
        }
        return (kosten + 10f * tief, tief > 0, enge, fahrend);
    }

    // Abstand zum Umriss eines Wagens; innen die Tiefe mit Minus
    static float Abstand(in Huelle kasten, in Huelle zug, float x, float z) => Math.Min(kasten.Abstand(x, z), zug.Abstand(x, z));

    // Kommt ein fahrender Wagen auf den nächsten Metern überhaupt in die Nähe ihres Weges?
    static bool InReichweite(IReadOnlyList<Karrenausweichen.Streifen> wagen, ReadOnlySpan<Karrenausweichen.Probe> weg)
    {
        const int meter = (int)(1f / Karrenvorlauf.Raster);
        for (var w = 0; w < wagen.Count; w++)
        {
            if (!Faehrt(wagen[w])) continue;
            var v = wagen[w].Vorlauf!;
            for (var i = 0; i < Math.Min((int)Weit * meter + 1, v.Zahl); i += meter)
                if (Nah(v.Kasten(i), weg) || Nah(v.Zug(i), weg)) return true;
        }
        return false;

        static bool Nah(in Huelle h, ReadOnlySpan<Karrenausweichen.Probe> weg)
        {
            var weit = h.HalbU + Reichweite;
            for (var k = 1; k < weg.Length; k += 2)
            {
                var (dx, dz) = (weg[k].X - h.X, weg[k].Z - h.Z);
                if (dx * dx + dz * dz < weit * weit) return true;
            }
            return false;
        }
    }

    // Die nächsten Meter ihres Weges, von dem ganzen Meter an, in dem sie gerade ist
    static void LinieLaden(Merkzettel m, in Geher g, Begehbarkeit? stadt, Marktraum? markt)
    {
        var ab = (int)g.Strecke;
        var schon = ReferenceEquals(m.Weg, g.Weg) && ab >= m.Ab && ab < m.Ab + m.Zahl ? m.Ab + m.Zahl - ab : 0;
        if (schon > 0 && ab > m.Ab) Array.Copy(m.Linie, ab - m.Ab, m.Linie, 0, schon);
        for (var k = schon; k < m.Linie.Length && ab + k < g.Laenge + 1f; k++, schon++)
        {
            var o = Passantenspur.Gehen(g.Weg, g.Nummer, g.Laenge, Math.Min(ab + k, g.Laenge), g.Start, false); // der letzte liegt am Ende ihres Weges
            var (x, z, rx, rz) = (o.Ort.X - o.Versatz.X, o.Ort.Z - o.Versatz.Z, o.Rechts.X, o.Rechts.Z);
            var frei = Math.Max(o.Halb - Passantenspur.Wandabstand, 0f);
            var (links, rechts, auf) = (-frei, frei, false);
            // Vor den Ständen wie im Bild (Laufen): Auch was 1 und 2 m voraus näher kommt, zählt schon hier
            var stand = markt?.Invoke(x, z, rx, rz, g.Radius);
            for (var v = 1; markt is not null && v <= 2 && ab + k + v <= g.Laenge; v++)
            {
                var (vx, vz) = g.Weg.Bei(ab + k + v);
                if (markt(vx, vz, rx, rz, g.Radius) is { } s) stand = stand is { } h ? (Math.Max(h.Links, s.Links), Math.Min(h.Rechts, s.Rechts), h.Auf) : (s.Links, s.Rechts, false);
            }
            if (stand is { } f) (links, rechts, auf) = f.Auf ? f : (Math.Max(links, f.Links), Math.Min(rechts, f.Rechts), false);
            m.Linie[k] = new(x, z, rx, rz, o.Versatz.X * rx + o.Versatz.Z * rz, links, rechts, links * Wand(links), rechts * Wand(rechts), auf);

            float Wand(float seite) => stadt?.Anteil(x, z, x + rx * seite, z + rz * seite) ?? 1f;
        }
        (m.Ab, m.Zahl, m.Weg) = (ab, schon, g.Weg);
    }

    // Wie weit sie vom letzten Wegmeter zum nächsten ist (0 bis 1); das letzte Stück ihres Weges ist kürzer als ein Meter
    static float Anteil(Merkzettel m, in Geher g, float s) => (s - (int)s) / Math.Clamp(g.Laenge - m.Ab - (int)s, 0.01f, 1f);

    static float Zwischen(float a, float b, float anteil) => a + (b - a) * anteil;
}
