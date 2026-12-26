using System.Numerics;
using Reichsgilde;
using B = Reichsgilde.Karrenbeiseite;
using Huelle = Reichsgilde.Marktflaeche.Rechteck;

/// <summary>
/// Stehende treten vor Karren beiseite (<see cref="Karrenbeiseite"/>, 25.12.2026): Wagen fahren Bild für Bild mit den echten Gespannen und ihrer Vorausrechnung an den Leuten vorbei,
/// auf den aufgezeichneten Fahrten über den Alten Markt und um die Ecke bei 37/−138. Fester Durchgang ohne Zufall mit Ständen, Bänken, Brunnen und Häusern.
/// </summary>
static class KarrenbeiseiteTests
{
    const float Radius = 0.22f, Bild = 1f / 30f;

    // Die aufgezeichneten Fahrten über den Alten Markt (Zugpunkt), vorn und hinten verlängert
    static readonly (string Typ, float Faehrt, Vector2[] Weg)[] Wagen =
    [
        ("Handkarren", 0.83f, [new(31.8f, -150), new(31.8f, -115.5f), new(31.5f, -113.2f), new(31.4f, -110.5f), new(32, -107.9f), new(33.4f, -105.7f), new(35.2f, -104.4f), new(36, -102.8f),
            new(36.4f, -101), new(36.4f, -98.6f), new(36.2f, -96.3f), new(36.1f, -93.8f), new(36, -65)]),
        ("Pferdekarren", 0.667f, [new(31.4f, -150), new(31.4f, -112.2f), new(31.4f, -109.7f), new(32.5f, -107.4f), new(34.3f, -105.6f), new(36.6f, -104.3f), new(37.6f, -101.8f),
            new(37.6f, -99.2f), new(37.3f, -96.7f), new(37, -94.2f), new(36.6f, -91.7f), new(36.1f, -89.2f), new(36.1f, -60)]),
        ("Großer Pferdekarren", 1.083f, [new(37.9f, -55), new(37.9f, -85.7f), new(37.1f, -92.9f), new(37.8f, -100.1f), new(37.2f, -103.7f), new(34.3f, -105.9f), new(32.6f, -108.8f),
            new(32.5f, -112.3f), new(32.8f, -115.9f), new(33.1f, -119.5f), new(34.8f, -122.5f), new(36.7f, -125.6f), new(37.2f, -129.2f), new(37.6f, -160)]),
    ];

    // Beide Gesprächsgruppen und sieben Plätze, die auf den Fahrlinien liegen (aufgezeichnet)
    static readonly Vector2[][] Markt = [
        [new(32.95f, -113.37f), new(31.85f, -113.83f), new(32.63f, -114.15f)], [new(37.55f, -99.35f), new(36.75f, -99.05f), new(37.25f, -100.15f)],
        [new(34.9f, -105.21f)], [new(36.5f, -104.5f)], [new(31.6f, -111.64f)], [new(32.11f, -118.09f)], [new(33.13f, -108.33f)], [new(32.82f, -111.96f)], [new(32f, -119.5f)],
    ];

    // Stände, Bänke, Brunnen und Kreuz am Alten Markt (MarktparkTests.Sperren)
    static readonly Marktflaeche Platz = Flaeche();

    static Marktflaeche Flaeche()
    {
        var f = new Marktflaeche(37f, -110f, 1f, 0f, 12f);
        foreach (var (name, flaeche) in MarktparkTests.Sperren)
            if (name is "Stand" or "Bank, Brunnen oder Kreuz") f.Rechteckig(flaeche);
        return f;
    }

    // Die Häuser an der Ecke 37/−138 (wie KarrenvorschauTests) und die 108 Stellen auf der Wegmitte
    static readonly Huelle[] Haeuser =
    [
        new(44.13f, -143f, 0f, 1f, 2.59f, 3.03f), new(44.18f, -136f, 0f, 1f, 3.75f, 3.52f), new(44f, -130f, 0f, 1f, 2f, 4f), new(44.18f, -126f, 0f, 1f, 1.75f, 3.52f),
        new(30f, -144f, 0f, -1f, 2f, 4f), new(29.82f, -130f, 0f, -1f, 3.75f, 3.52f), new(22.18f, -131.37f, -0.999f, 0.0438f, 3f, 4f), new(14.23f, -130.81f, -0.9987f, 0.0518f, 2.75f, 3.52f),
    ];

    static float Wand(Vector2 o) => Haeuser.Min(h => h.Abstand(o.X, o.Y));

    static bool HausFrei(Vector2 a, Vector2 b, float radius)
    {
        var mindestens = Math.Min(Begehbarkeit.Luft, Wand(a)) - 0.001f;
        for (var i = 1; i <= 20; i++)
            if (Wand(Vector2.Lerp(a, b, i / 20f)) < mindestens) return false;
        return true;
    }

    // Die Fahrt um die Ecke: 28 m vor der ersten Stelle los, weit genug hinter der letzten zu Ende (heim in umgekehrter Richtung)
    static readonly Vector2[] Ecke = [new(-18, -131.4f), new(-4.7f, -135), new(9.6f, -137.25f), new(24, -138), new(37, -138), new(37, -125.5f), new(37, -105)];

    static IEnumerable<Vector2> Stellen()
    {
        var ecke = Ecke[2..6];
        for (var i = 1; i < ecke.Length; i++)
            for (var k = 0; k < 36; k++)
                yield return Vector2.Lerp(ecke[i - 1], ecke[i], 0.15f + 0.02f * k);
    }

    sealed class Mensch(Vector2 platz)
    {
        internal readonly B.Steher Wer = new();
        internal readonly Vector2 Platz = platz;
        internal float Blick;
        internal bool OhneRegelGetroffen, OhnePlatz;
        internal int Ziele; // wie oft sie ein neues Ziel neben ihrem Platz bekam
        internal float Frueh; // so viele Sekunden früher als nötig ging sie höchstens los
        internal float Naechste = float.MaxValue; // kleinste Luft, die der Wagen an ihrem Platz ließ
        internal Vector2 Ort => Platz + Wer.Versatz;
    }

    /// <summary>Wie viele Bilder einer Fahrt irgendeine Stehende tiefer als 10 cm im Wagen stand, die kleinste Luft, das schnellste Bild (Meter je Sekunde) und wie weit am Ende jemand noch weg ist.</summary>
    static (int Tief, float Luft, float Schnellste, float Fern, float Hindernis) Fahren(Vorlauffahrt f, float spiel, Mensch[][] gruppen, Func<Vector2, Vector2, float, bool> frei,
        Func<Vector2, float>? hindernis, bool jede = true)
    {
        var alle = gruppen.SelectMany(g => g).ToArray();
        var wagen = new List<B.Stueck>();
        var (tief, luft, schnellste, naechstes, danach) = (0, float.MaxValue, 0f, float.MaxValue, 0f);
        for (var bild = 0; bild < 12000 && danach < 3f; bild++)
        {
            f.Weiter(Bild);
            var vorlauf = f.Vorausrechnen(Bild) ? f.Vorlauf : null;
            if (f.AmZiel) danach += Bild;
            var (kasten, zug) = Marktparkraum.Huellen(f.Lauf, f.Typ);
            wagen.Clear();
            B.Sammeln(wagen, kasten, zug, vorlauf);
            var voll = vorlauf is null || vorlauf.Zahl == Karrenvorlauf.Lagen || f.AmZiel;
            foreach (var g in gruppen)
            {
                var gruppe = g.Select(m => (m.Wer, m.Platz, Radius)).ToArray();
                for (var i = 0; i < g.Length; i++)
                {
                    var m = g[i];
                    // Wie im Spiel: Wen kein Wagen erreicht und wer auf seinem Platz steht, wird nicht gerechnet
                    if (!m.Wer.Verschoben && vorlauf?.Reicht(m.Platz.X, m.Platz.Y, Radius + B.Luft) != true && Math.Min(kasten.Abstand(m.Platz.X, m.Platz.Y), zug.Abstand(m.Platz.X, m.Platz.Y)) > Radius + B.Luft) continue;
                    var vorher = m.Wer.Ziel;
                    B.Entscheiden(gruppe, i, wagen, () => jede ? Andere(alle, g) : [], frei, spiel, false, voll);
                    if (m.Wer.Ziel == vorher || m.Wer.Ziel == default) continue;
                    m.Ziele++;
                    var kommt = B.Kommt(wagen, m.Platz, Radius);
                    if (!float.IsPositiveInfinity(kommt)) m.Frueh = Math.Max(m.Frueh, kommt - B.Drehen - (m.Wer.Ziel.Length() / B.Gehtempo + B.Reserve) / spiel);
                }
            }
            var diesesBild = false;
            foreach (var m in alle)
            {
                var alt = m.Ort;
                m.Blick = B.Gehen(m.Wer, m.Blick, Bild, spiel, false);
                schnellste = Math.Max(schnellste, Vector2.Distance(alt, m.Ort) / Bild);
                m.OhnePlatz |= m.Wer.OhnePlatz;
                var a = Math.Min(kasten.Abstand(m.Ort.X, m.Ort.Y), zug.Abstand(m.Ort.X, m.Ort.Y)) - Radius;
                luft = Math.Min(luft, a);
                diesesBild |= a < -0.1f;
                var zuhause = Math.Min(kasten.Abstand(m.Platz.X, m.Platz.Y), zug.Abstand(m.Platz.X, m.Platz.Y)) - Radius;
                (m.Naechste, m.OhneRegelGetroffen) = (Math.Min(m.Naechste, zuhause), m.OhneRegelGetroffen || zuhause < -0.1f);
                if (hindernis is not null && m.Wer.Versatz != default) naechstes = Math.Min(naechstes, hindernis(m.Ort) - Math.Min(Radius, hindernis(m.Platz)));
            }
            if (diesesBild) tief++;
        }
        return (tief, luft, schnellste, alle.Max(m => m.Wer.Versatz.Length()), naechstes);
    }

    static List<(Vector2 Ort, float Radius)> Andere(Mensch[] alle, Mensch[] gruppe)
    {
        var aus = new List<(Vector2, float)>();
        foreach (var m in alle)
        {
            if (gruppe.Contains(m)) continue;
            aus.Add((m.Platz, Radius));
            if (m.Wer.Ziel != default) aus.Add((m.Platz + m.Wer.Ziel, Radius));
        }
        return aus;
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Karrenbeiseite: Vor jedem Karren treten am Alten Markt beide Gruppen und sieben Stehende mit Schritten beiseite und danach an ihren Platz zurück", () =>
        {
            foreach (var spiel in new[] { 1f, 4f })
                foreach (var (typ, faehrt, weg) in Wagen)
                {
                    var f = new Vorlauffahrt(typ, weg, 4f, faehrt, spiel);
                    var gruppen = Markt.Select(g => g.Select(p => new Mensch(p)).ToArray()).ToArray();
                    var (tief, luft, schnellste, fern, hindernis) = Fahren(f, spiel, gruppen, (a, b, r) => Platz.Sichtlinie((a.X, a.Y), (b.X, b.Y), r), o => Platz.Abstand(o.X, o.Y));
                    var leute = gruppen.SelectMany(g => g).ToArray();
                    var was = $"{typ}, Tempo {spiel}";
                    Ist(leute.Count(m => m.OhneRegelGetroffen) >= 4, $"{was}: ohne die Regel trifft er {leute.Count(m => m.OhneRegelGetroffen)} Stehende");
                    Ist(tief == 0 && leute.All(m => !m.OhnePlatz), $"{was}: {tief} Bilder tiefer als 10 cm (Luft {luft:0.00}), ohne Platz {string.Join(", ", leute.Where(m => m.OhnePlatz).Select(m => m.Platz))}");
                    Ist(schnellste <= B.Gehtempo * spiel + 0.001f, $"{was}: sie geht {schnellste:0.00} m/s");
                    Ist(fern <= 0.02f, $"{was}: am Ende noch {fern:0.00} m neben ihrem Platz");
                    Ist(hindernis >= -0.06f, $"{was}: {hindernis:0.00} m in einen Stand, eine Bank oder den Brunnen");
                    Ist(leute.All(m => m.Ziele <= 2), $"{was}: Ziele je Stehende {string.Join(" ", leute.Select(m => m.Ziele))}");
                    Ist(leute.All(m => m.Frueh <= 0.05f), $"{was}: zu früh los, {leute.Max(m => m.Frueh):0.0} s");
                    Ist(leute.All(m => m.Naechste <= 0.2f || m.Ziele == 0), $"{was}: wem der Wagen nie näher als 20 cm kommt, der bleibt stehen");
                }
        }),

        ("Karrenbeiseite: An der Ecke bei 37/−138 findet jede der 108 Stellen neben dem Karren Platz, hin und heim", () =>
        {
            foreach (var spiel in new[] { 1f, 4f })
                foreach (var (typ, faehrt, _) in Wagen)
                    foreach (var (weg, richtung) in new[] { (Ecke, "hin"), (Ecke.Reverse().ToArray(), "heim") })
                    {
                        var f = new Vorlauffahrt(typ, weg, 4f, faehrt, spiel);
                        var gruppen = Stellen().Select(p => new[] { new Mensch(p) }).ToArray();
                        var (tief, luft, schnellste, fern, hindernis) = Fahren(f, spiel, gruppen, HausFrei, Wand, jede: false);
                        var leute = gruppen.SelectMany(g => g).ToArray();
                        var was = $"{typ} {richtung}, Tempo {spiel}";
                        Ist(leute.Count(m => m.OhneRegelGetroffen) >= 60, $"{was}: ohne die Regel trifft er {leute.Count(m => m.OhneRegelGetroffen)} der Stellen");
                        Ist(tief == 0 && leute.All(m => !m.OhnePlatz), $"{was}: {tief} Bilder tiefer als 10 cm (Luft {luft:0.00}), ohne Platz {string.Join(", ", leute.Where(m => m.OhnePlatz).Take(4).Select(m => m.Platz))}");
                        Ist(schnellste <= B.Gehtempo * spiel + 0.001f && fern <= 0.02f && hindernis >= -0.01f, $"{was}: {schnellste:0.00} m/s, am Ende {fern:0.00} m weg, {hindernis:0.00} m in eine Wand");
                    }
        }),

        ("Karrenbeiseite: Sie tritt quer zur näheren Seite, schräg oder längs nur bei 30 cm Ersparnis, nie in einen Stand, höchstens 3 m und mit Abstand zu anderen", () =>
        {
            var wagen = Wagenstueck(2f, 0.6f, 5f);
            Vector2? Aus(Vector2 ort, Func<Vector2, Vector2, float, bool>? frei = null, Vector2? anderer = null) =>
                B.Ausweg([(ort, Radius)], wagen, anderer is { } a ? [(a, Radius)] : [], frei ?? ((_, _, _) => true));

            Ist(Nah(Aus(new(0, 0.2f)), new(0, 0.77f)), $"quer zur näheren Seite, bis 15 cm frei sind: {Aus(new(0, 0.2f))}");
            Ist(Nah(Aus(new(0, 0.2f), (_, b, _) => b.Y < 0.5f), new(0, -1.17f)), "ist dort ein Stand, zur anderen Seite");
            Ist(Aus(new(0, 0.2f), (a, b, _) => Math.Abs(b.X - a.X) > 0.05f) is { } schraeg && Math.Abs(schraeg.X) > 0.3f && schraeg.Length() < 1.2f, "geht quer nichts, dann schräg");
            Ist(Aus(new(1.9f, 0)) is { } am && am.X > 0.3f && am.Length() < 0.68f, $"am Ende des Wagens schräg, weil es 30 cm spart: {Aus(new(1.9f, 0))}");
            Ist(Aus(new(1.6f, 0)) is { } nicht && Math.Abs(nicht.X) < 0.01f && Math.Abs(nicht.Length() - 0.97f) < 0.01f, $"spart es nur 20 cm, bleibt es quer: {Aus(new(1.6f, 0))}");
            Ist(B.Ausweg([(default, Radius)], Wagenstueck(5f, 3.5f, 5f), [], (_, _, _) => true) is null, "weiter als 3 m geht sie nicht");
            Ist(Nah(Aus(new(0, 0.2f), null, new(0, 1f)), new(0, -1.17f)), "steht dort jemand, hält sie 2 cm Abstand zu ihm");
        }),

        ("Karrenbeiseite: Eine Gesprächsgruppe macht denselben Schritt bis 1,5 m, sonst geht jede zur näheren Seite", () =>
        {
            // Allein ginge die eine nach der einen, die andere nach der anderen Seite (0,77 und 0,87 m)
            var zusammen = B.Gruppe([(new(-0.5f, 0.2f), Radius), (new(0.5f, -0.1f), Radius)], Wagenstueck(2f, 0.6f, 5f), [], (_, _, _) => true);
            Ist(Nah(zusammen[0], new(0, 1.07f)) && Nah(zusammen[1], new(0, 1.07f)), $"derselbe Schritt: {zusammen[0]} {zusammen[1]}");
            var getrennt = B.Gruppe([(new(0, 0.5f), Radius), (new(0, -0.5f), Radius)], Wagenstueck(2f, 1f, 5f), [], (_, _, _) => true);
            Ist(Nah(getrennt[0], new(0, 0.87f)) && Nah(getrennt[1], new(0, -0.87f)), $"sonst teilt sie sich: {getrennt[0]} {getrennt[1]}");
        }),

        ("Karrenbeiseite: So spät wie möglich los, erst drehen dann gehen, und zurück erst, wenn Platz und Weg frei sind", () =>
        {
            var platz = new Vector2(0, 0.2f);
            B.Steher Los(float zeit, float spiel)
            {
                var s = new B.Steher();
                B.Entscheiden([(s, platz, Radius)], 0, Wagenstueck(2f, 0.6f, zeit), () => [], (_, _, _) => true, spiel, false, true);
                return s;
            }
            // 0,77 m: 0,3 s drehen, 0,85 s gehen, 1,5 s Reserve; bei Tempo 4 ein Viertel von Weg und Reserve
            Ist(Los(2.7f, 1f).Ziel == default && Nah(Los(2.6f, 1f).Ziel, new(0, 0.77f)), "bei Tempo 1 ab 2,6 s vorher");
            Ist(Los(1f, 4f).Ziel == default && Los(0.85f, 4f).Ziel != default, "bei Tempo 4 ab 0,9 s vorher");
            var neben = new B.Steher();
            B.Entscheiden([(neben, new(0, 0.92f), Radius)], 0, Wagenstueck(2f, 0.6f, 0f), () => [], (_, _, _) => true, 1f, false, true);
            Ist(neben.Ziel == default, "bleiben 10 cm Luft, geht sie nicht");

            // Erst drehen: Schaut sie weg, rührt sie sich im ersten Bild nicht, und nie schneller als 0,91 m/s
            var geht = new B.Steher { Ziel = new(0, 1f) };
            var blick = B.Gehen(geht, MathF.PI, Bild, 1f, false);
            Ist(geht.Versatz == default && geht.Tritt && blick != MathF.PI, "erst drehen");
            for (var i = 0; i < 90; i++)
            {
                var vorher = geht.Versatz;
                blick = B.Gehen(geht, blick, Bild, 1f, false);
                Ist(Vector2.Distance(vorher, geht.Versatz) <= B.Gehtempo * Bild + 1e-5f, "nie schneller als 0,91 m/s");
            }
            Ist(Nah(geht.Versatz, new(0, 1f)) && !geht.Tritt && MathF.Abs(blick) < 0.01f, $"angekommen und in Gehrichtung: {geht.Versatz}, {blick}");

            // Zurück erst, wenn ihr Platz in der ganzen Vorausrechnung 15 cm Luft hat und kein Wagen auf dem Weg dorthin ist
            var zurueck = new B.Steher { Versatz = new(0, 1.2f), Ziel = new(0, 1.2f) };
            void Denken(List<B.Stueck> w, bool vollstaendig) => B.Entscheiden([(zurueck, default, Radius)], 0, w, () => [], (_, _, _) => true, 1f, false, vollstaendig);
            Denken([new(new(0f, -0.92f, 1f, 0f, 2f, 0.6f), 30f)], true);
            Ist(zurueck.Ziel != default, "ein Wagen kommt noch auf 10 cm an ihren Platz");
            Denken([new(new(0f, 0.6f, 1f, 0f, 0.1f, 0.05f), 0f)], true);
            Ist(zurueck.Ziel != default, "der Kasten ist noch zwischen ihr und ihrem Platz");
            Denken([], false);
            Ist(zurueck.Ziel != default, "die Vorausrechnung ist noch nicht fertig");
            Denken([new(new(0f, -1f, 1f, 0f, 2f, 0.6f), 30f)], true);
            Ist(zurueck.Ziel == default, "jetzt zurück");
        }),
        ("Karrenbeiseite: Ein Wagen, der noch verborgen am Start wartet, zählt erst ab seinem Erscheinen", () =>
        {
            var form = new Huelle(0f, 0f, 1f, 0f, 2f, 0.6f);
            var (bald, spaeter) = (new List<B.Stueck>(), new List<B.Stueck>());
            B.Sammeln(bald, form, form, null, 0.5f);
            B.Sammeln(spaeter, form, form, null, 10f);
            var steht = new B.Steher();
            void Denken(List<B.Stueck> w) => B.Entscheiden([(steht, new(0f, 0.2f), Radius)], 0, w, () => [], (_, _, _) => true, 1f, false, true);
            Denken(spaeter);
            Ist(steht.Ziel == default && B.Kommt(spaeter, new(0f, 0.2f), Radius) == 10f, "erscheint er erst in 10 s, bleibt sie noch stehen");
            Denken(bald);
            Ist(steht.Ziel != default, "erscheint er gleich, tritt sie beiseite");
        }),
    };

    // Ein Wagenstück um (0, 0), längs zur x-Achse, das in so vielen Sekunden dort ist
    static List<B.Stueck> Wagenstueck(float halbLang, float halbBreit, float zeit) => [new(new(0f, 0f, 1f, 0f, halbLang, halbBreit), zeit)];

    static bool Nah(Vector2? v, Vector2 soll) => v is { } x && Vector2.Distance(x, soll) < 0.01f;

    static void Ist(bool ok, string was)
    {
        if (!ok) throw new Exception(was);
    }
}
