using Huelle = Reichsgilde.Marktflaeche.Rechteck;

namespace Reichsgilde;

/// <summary>
/// Eine Figur prüft ihre Entscheidung vor den Wagen (<see cref="Karrenausweichen"/>) an deren wirklicher Fahrt (Darstellung, 25.12.2026, ohne Godot, <c>KarrenvorschauTests</c>).
/// Entschieden wird nach einem geraden Streifen vor dem Wagen; sein Kasten schwenkt an Ecken und Einfahrten aber bis 1,8 m daneben und ist erst Sekunden später dort.
///
/// So geht es:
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

    /// <summary>Weniger Luft (Meter) zählt als Berührung, weniger als <see cref="LuftGut"/> kostet ein wenig; ihren Plan gibt sie erst ab <see cref="Frei"/> auf.</summary>
    const float Rand = 0.05f, LuftGut = 0.2f, Frei = 0.15f;

    /// <summary>Kosten: je Sekunde im Wagen, für einen anderen Plan als den gewählten; um so viel lieber bleibt sie stehen, als knapp auszuweichen.</summary>
    const float Dauer = 0.1f, Wechsel = 0.15f, Stehen = 0.3f;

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

        internal void Vergessen() => (Plan, Zahl, Weg, Verborgen) = (0, 0, null, false);
    }

    /// <summary>
    /// Eine Figur auf ihrem Weg: Mittellinie und Länge, wie weit sie ist, ihre Nummer (für ihre Spur) und der Versatz am Anfang; dazu Körper, seitliche Lage, geplantes Gehtempo,
    /// Bremse und Ausweichdrehung. <paramref name="Ungesehen"/>: Sie ist noch nicht im Bild und steht darum gleich an ihrem Ziel, statt hinüberzugehen.
    /// </summary>
    internal readonly record struct Geher(Passantenspur.IMittellinie Weg, float Laenge, float Strecke, int Nummer, (float X, float Z) Start, float Radius, float Quer, float Tempo, float Bremse, float Winkel, bool Ungesehen);

    /// <summary>Die Entscheidung <paramref name="e"/>, wenn dabei kein Wagen die Figur berührt, sonst der beste Plan.</summary>
    /// <param name="weg">Orte auf ihrem Weg wie für <see cref="Karrenausweichen.Rechnen"/>.</param>
    /// <param name="stadt">Die Hauswände.</param>
    /// <param name="markt">Der Raum auf Marktplätzen.</param>
    internal static Karrenausweichen.Ergebnis Pruefen(Merkzettel merk, in Geher g, in Karrenausweichen.Ergebnis e, IReadOnlyList<Karrenausweichen.Streifen> wagen,
        ReadOnlySpan<Karrenausweichen.Probe> weg, Begehbarkeit? stadt, Marktraum? markt = null)
    {
        var erscheint = merk.Zahl == 0 || merk.Verborgen;
        merk.Verborgen = false;
        var faehrt = false;
        for (var w = 0; w < wagen.Count; w++) faehrt |= Faehrt(wagen[w]);
        if (!faehrt) { merk.Plan = 0; return e; }
        if (merk.Plan == 0 && !InReichweite(wagen, weg)) return e;
        LinieLaden(merk, g, stadt, markt);
        if (merk.Zahl < 2) { merk.Plan = 0; return e; }

        var (geht, gewohnt) = (e.Halt >= 0.5f, g with { Ungesehen = g.Ungesehen && e.Aktiv });
        var (kosten, trifft, luft) = Durchspielen(merk, gewohnt, wagen, e.Ziel, geht, e.Not, merk.Plan == 0 ? Weit : Fern, e.Halt, 0f);
        if (!trifft && (merk.Plan == 0 || luft > Frei)) { merk.Plan = 0; return e; }

        var platz = Platz(merk, g, g.Strecke - merk.Ab);
        var (links, rechts, hier) = (platz.WandLinks, platz.WandRechts, platz.Quer(g.Quer - platz.Spur));
        // Der Preis ohne Berührung und bei genug Luft. Der billigste kommt zuerst dran: Geht er gut, kann keiner mehr besser sein
        Span<float> preis = stackalloc float[7];
        for (var i = 1; i <= 6; i++)
        {
            var (z, bleibtImGang) = Plan(i);
            preis[i] = (merk.Plan == i ? 0f : merk.Plan != 0 ? Wechsel : 0.01f) - (bleibtImGang ? 0f : Stehen) + 0.002f * Math.Abs(Math.Clamp(z, links, rechts) - hier);
        }
        var bleiben = merk.Plan == 0 ? 0f : Wechsel;
        var (bester, gut, beruehrt) = (0, trifft ? float.MaxValue : kosten + bleiben, trifft);
        while (true)
        {
            var i = 1;
            for (var k = 2; k <= 6; k++) if (preis[k] < preis[i]) i = k;
            if (preis[i] >= gut) break;
            var (z, bleibtImGang) = Plan(i);
            var plan = Durchspielen(merk, g, wagen, z, bleibtImGang, true, Fern, float.PositiveInfinity, gut - preis[i]);
            if (plan.Kosten + preis[i] < gut) (bester, gut, beruehrt) = (i, plan.Kosten + preis[i], plan.Trifft);
            preis[i] = float.MaxValue;
        }
        // Bei der Entscheidung hat sie nach der ersten Berührung aufgehört; ganz gerechnet wird sie nur, wenn es darauf ankommt
        if (trifft && gut >= kosten + bleiben && gut >= Durchspielen(merk, gewohnt, wagen, e.Ziel, geht, e.Not, Fern, e.Halt, float.MaxValue).Kosten + bleiben) (bester, beruehrt) = (0, true);
        (merk.Plan, merk.Verborgen) = (bester, erscheint && beruehrt);
        if (bester == 0) return e;
        (var ziel, geht) = Plan(bester);
        ziel = Math.Clamp(ziel, links, rechts);
        return new(ziel, Math.Sign(ziel - hier), true, true, ziel, ziel, geht ? float.PositiveInfinity : 0f);

        // Rechts und links heißt überall bis an den Rand, wo der auch liegt
        (float Ziel, bool Geht) Plan(int nummer) => nummer switch
        {
            1 => (float.PositiveInfinity, true), 2 => (float.NegativeInfinity, true), 3 => (hier, true),
            4 => (hier, false), 5 => (float.PositiveInfinity, false), _ => (float.NegativeInfinity, false),
        };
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
        var (links, rechts) = Passantenspur.Platz(merk.Ab + s, g.Laenge, spur, Zwischen(p.Links, n.Links, a), Zwischen(p.Rechts, n.Rechts, a), p.Pflaster);
        return new(spur, links, rechts, Zwischen(p.WandLinks, n.WandLinks, a), Zwischen(p.WandRechts, n.WandRechts, a));
    }

    // Ein stehender Wagen (oder einer ohne Vorausrechnung) zählt mit seinem Umriss
    static bool Faehrt(Karrenausweichen.Streifen w) => w.Tempo >= Karrenausweichen.Steht && w.Vorlauf is { Zahl: > 1 };

    /// <summary>
    /// Was es kostet, wenn sie so geht oder steht, ob ein Wagen sie dabei berührt und wie knapp es wird: 10 je Meter Tiefe im Wagen, <see cref="Dauer"/> je Sekunde darin, ein wenig für
    /// fehlende Luft. Gerechnet wird mit denselben Schritten wie im Bild (<see cref="Karrenausweichen.Schritt"/>, Bremse, Anfahren), nur gröber. Kostet es bei einer Berührung schon
    /// <paramref name="hoechstens"/>, hört sie auf: Mehr muss niemand wissen.
    /// </summary>
    static (float Kosten, bool Trifft, float Luft) Durchspielen(Merkzettel merk, in Geher g, IReadOnlyList<Karrenausweichen.Streifen> wagen, float ziel, bool geht, bool not, float weit,
        float halt, float hoechstens)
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
        var e = new Karrenausweichen.Ergebnis(ziel, 0, true, not, ziel, ziel, geht ? float.PositiveInfinity : 0f);
        var (t, kosten, tief, enge, zuletzt) = (0f, 0f, 0f, 99f, 0f);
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

            // Sie geht weiter wie in den nächsten Bildern
            var vorher = bremse;
            if (geht)
            {
                var soll = float.IsInfinity(halt) ? 1f : (e with { Halt = Math.Max(halt - (s - anfang), 0f) }).Bremse(g.Tempo);
                bremse = soll <= bremse ? soll : Math.Min(soll, bremse + Passantenausweichen.Anfahren * dt);
            }
            else bremse = 0f;
            var tempo = geht ? g.Tempo * (vorher + bremse) / 2 : 0f;
            s += tempo * dt;
            var k = (int)s;
            if (k + 1 >= merk.Zahl || merk.Ab + s >= g.Laenge) break; // so weit reicht es nicht, oder sie ist am Ziel
            var raum = Platz(merk, g, s);
            var neu = Karrenausweichen.Schritt(aus, Math.Clamp(ziel, raum.WandLinks, raum.WandRechts) - raum.Spur, e, Math.Max(tempo, 0.4f * g.Tempo), winkel, dt);
            var rate = (neu - aus) / dt;
            aus = neu;
            winkel = Passantenspur.Drehen(winkel, tempo > 0.05f && Math.Abs(rate) > 0.01f ? Passantenspur.Ausweichwinkel(tempo, rate) : 0f, dt * Math.Max(1f, tempo / 1.3f));
            var (a, quer) = (Anteil(merk, g, s), raum.Quer(aus));
            ref readonly var p = ref linie[k];
            ref readonly var n = ref linie[k + 1];
            var (x, z) = (Zwischen(p.X, n.X, a) + Zwischen(p.Rx, n.Rx, a) * quer, Zwischen(p.Z, n.Z, a) + Zwischen(p.Rz, n.Rz, a) * quer);

            zuletzt = 99f;
            for (var w = 0; w < lage.Length; w++)
            {
                if (lage[w] == vorbei) continue;
                float ab;
                if (lage[w] == steht) ab = Abstand(wagen[w].Teile[0], wagen[w].Teile[1], x, z);
                else
                {
                    var v = wagen[w].Vorlauf!;
                    ref readonly var kasten = ref v.Kasten(lage[w]);
                    var (dx, dz) = (x - kasten.X, z - kasten.Z);
                    ab = dx * dx + dz * dz > Weitab * Weitab ? 99f : Abstand(kasten, v.Zug(lage[w]), x, z);
                    if (ab - g.Radius > 2f && dx * kasten.Ux + dz * kasten.Uz < -kasten.HalbU - 2f) lage[w] = vorbei;
                }
                zuletzt = Math.Min(zuletzt, ab - g.Radius);
            }
            enge = Math.Min(enge, zuletzt);
            if (zuletzt < Rand)
            {
                (tief, kosten) = (Math.Max(tief, Rand - zuletzt), kosten + Dauer * dt * takt);
                if (kosten + 10f * tief >= hoechstens) break;
            }
            else if (zuletzt < LuftGut) kosten += 0.02f * (LuftGut - zuletzt) / LuftGut * dt * takt;
        }
        return (kosten + 10f * tief, tief > 0, enge);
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
            if (markt?.Invoke(x, z, rx, rz, g.Radius) is { } f) (links, rechts, auf) = f.Auf ? f : (Math.Max(links, f.Links), Math.Min(rechts, f.Rechts), false);
            m.Linie[k] = new(x, z, rx, rz, o.Versatz.X * rx + o.Versatz.Z * rz, links, rechts, links * Wand(links), rechts * Wand(rechts), auf);

            float Wand(float seite) => stadt?.Anteil(x, z, x + rx * seite, z + rz * seite) ?? 1f;
        }
        (m.Ab, m.Zahl, m.Weg) = (ab, schon, g.Weg);
    }

    // Wie weit sie vom letzten Wegmeter zum nächsten ist (0 bis 1); das letzte Stück ihres Weges ist kürzer als ein Meter
    static float Anteil(Merkzettel m, in Geher g, float s) => (s - (int)s) / Math.Clamp(g.Laenge - m.Ab - (int)s, 0.01f, 1f);

    static float Zwischen(float a, float b, float anteil) => a + (b - a) * anteil;
}
