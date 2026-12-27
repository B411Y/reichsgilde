using System.Numerics;
using Reichsgilde;
using Reichsgilde.Core.Wirtschaft;
using static MarktbuchungTests;

/// <summary>
/// Leute vor den gebuchten Wagen am Heumarkt (Prüfbefund vom 27.12.2026: An der Südwestecke liefen die Pferde des Großen Wagens durch eine Wartende). Der Wagen fährt seine echte
/// Buchungsfahrt und wartet auf niemanden; quer zu, schräg zu und mit seiner Bahn gehen Leute, je vier dicht zusammen, mit Bildraten bis herunter zu 10 je Sekunde.
/// </summary>
static class BuchungsleuteTests
{
    /// <summary>Ein gebuchter Wagen Bild für Bild nach der Uhr und was die Figuren von ihm sehen (Stadtansicht.WagenstreifenDazu und GebuchtVorausrechnen).</summary>
    sealed class Wagen(Buchungsfahrt fahrt, string typ, float ab, float bis, double meterJeMinute)
    {
        internal readonly Gespannlauf Lauf = Wegbogen.Gespann(typ);
        readonly Karrenvorlauf _vorlauf = new(typ);
        readonly Fahrkennung _kennung = new(fahrt, true, 0.9f);
        readonly double _los = fahrt.MinuteBei(ab);
        double _minuten;
        bool _begonnen;
        internal float Meter { get; private set; } = ab;
        internal float Tempo { get; private set; }
        internal bool AmZiel => Meter >= bis;

        internal void Weiter(float dt, float spiel)
        {
            _minuten += dt * spiel * 1140.0 / 900;
            var neu = fahrt.Gezeigt(_los + _minuten);
            (Tempo, Meter) = ((neu - Meter) / dt, neu);
            fahrt.Stellen(Lauf, Meter);
        }

        internal void Zeigen(Karrenausweichen.Streifen s, float dt, float spiel)
        {
            s.Leeren();
            if (!Lauf.Bereit) fahrt.Stellen(Lauf, Meter);
            var (kasten, zug) = Marktparkraum.Huellen(Lauf, typ);
            s.Teile.AddRange([kasten, zug]);
            s.Tempo = Tempo;
            const float stueck = Karrenausweichen.Stueck;
            for (var m = 0f; m < (Tempo < 0.05f ? 1f : 14f); m += stueck)
            {
                var (ort, kurs) = fahrt.Bahn(Meter + Karrenblende.Kopf(typ, (float)Lauf.Deichsel) + Tempo * dt + m + stueck / 2);
                s.Teile.Add(new(ort.X, ort.Y, kurs.X, kurs.Y, stueck / 2 + 0.1f, Karrenblende.Breite(typ) / 2));
            }
            s.Umfassen((float)Lauf.VorneX, (float)Lauf.VorneZ);
            if (!_begonnen) _vorlauf.Beginnen(new(_kennung, 0f, fahrt.Abschnitte[^1].Bis, fahrt.Bahn), null);
            _begonnen = true;
            _vorlauf.Nachfuehren(Lauf, Meter, Tempo, (float)(meterJeMinute * 1140 / 900) * spiel, spiel, dt, true);
            s.Vorlauf = _vorlauf;
        }
    }

    /// <summary>Kein Haus in der Nähe: Auf dem Platz ist ringsum Pflaster.</summary>
    static readonly Begehbarkeit Platz = new();

    /// <param name="versetzt">So viele Meter weiter auf der Bahn liegen alle Kreuzungen.</param>
    /// <param name="alteLage">Der Heumarkt, wo er bis zum 27.12.2026 lag (<see cref="Ringpruefkarte"/>), statt wie auf der Kölner Karte.</param>
    internal static (int Leute, int Tief, float Tiefste, string Wo) Durchgang(string typ, bool heim, float spiel, int bilder, bool vorschau, bool gruppe, float versetzt = 0f, bool alteLage = false)
    {
        var (sim, w, k) = alteLage ? Ringstadt(8) : Stadt(8);
        var mitte = alteLage ? new Vector2(39f, 103.5f) : new Vector2(16f, 97.5f);
        var karren = Haus(w, k, Westen, typ).Karren[0];
        var suche = w.Marktbuchungen.Suchen(karren, Fahrziel.Betrieb(karren.Heimat), Fahrziel.Markt(Heumarkt), sim.Zeit.VergangeneMinuten + 10, 20);
        w.Marktbuchungen.Eintragen(karren, suche.Buchung!);
        var f = new Buchungsfahrt(w.Karrenbahn(karren)!, typ, Wegbogen.Gespann(typ), 0.9f, Fahrtende.Hof, Fahrtende.Hof, null, null, alteLage ? null : BuchungsfahrtTests.Spur);
        var (von, bis) = f.Abschnitte[heim ? 1 : 0];
        var dt = 1f / bilder;
        var (alle, tief, tiefste, wo) = (0, 0, -99f, "");
        // Alle 12 m seiner Bahn auf dem Platz kreuzt ein Weg, unter vier Winkeln und in beide Richtungen
        for (var hier = von + 2f + versetzt; hier < bis - 2f; hier += 12f)
        {
            var (ort, kurs) = f.Bahn(hier);
            if (Math.Abs(ort.X - mitte.X) > 26 || Math.Abs(ort.Y - mitte.Y) > 27) continue;
            var ab = Math.Max(von + 0.5f, hier - 26f);
            var wagen = new Wagen(f, typ, ab, Math.Min(hier + 14f, bis - 1f), karren.Daten.MeterJeMinute);
            f.Stellen(wagen.Lauf, ab);
            var zug = f.Bahn(ab).Zug;
            var leute = new List<(Strassengaenger Figur, float[] Tief, int Gruppe, int Winkel)>();
            for (var winkel = 0; winkel < 8; winkel++)
            {
                var (c, s) = (MathF.Cos(winkel * MathF.PI / 4), MathF.Sin(winkel * MathF.PI / 4));
                var r = new Vector2(kurs.X * c - kurs.Y * s, kurs.X * s + kurs.Y * c);
                var weg = new Passantenspur.Polylinie(Enumerable.Range(0, 7).Select(i => ort + r * (i - 3) * 10).Select(p => (p.X, p.Y)).ToArray(), Enumerable.Repeat(2.5f, 6).ToArray());
                foreach (var geht in new[] { 0.71f, 1.3f })
                    for (var start = 2f; start < 30f; start += 5f)
                    {
                        if (weg.Bei(start) is var o && Vector2.Distance(new(o.X, o.Z), zug) < 9f + 4f * spiel) continue;
                        var nr = leute.Count == 0 ? 0 : leute[^1].Gruppe + 1;
                        // vier dicht zusammen: zwei nebeneinander, zwei dahinter
                        foreach (var (zurueck, neben) in gruppe ? new[] { (0f, -0.35f), (0f, 0.35f), (0.7f, -0.35f), (0.7f, 0.35f) } : [(0f, 0f)])
                            leute.Add((new(weg, Platz, 7 * (1 + leute.Count % 3), start - zurueck, geht, spiel, vorschau, neben: neben), [-99f], nr, winkel * 45));
                    }
            }
            var (streifen, zeit) = (new Karrenausweichen.Streifen(), 0f);
            while (!wagen.AmZiel)
            {
                wagen.Zeigen(streifen, dt, spiel);
                // Jede dritte Gruppe halten andere Leute eine Zeit lang auf
                zeit += dt * spiel;
                foreach (var (figur, _, nr, _) in leute)
                {
                    figur.Gehalten = nr % 3 == 0 && zeit is > 3f and < 9f;
                    if (!figur.AmEnde) figur.Weiter([streifen], dt);
                }
                wagen.Weiter(dt, spiel);
                foreach (var (figur, t, _, _) in leute) if (!figur.AmEnde && figur.Sichtbar) t[0] = Math.Max(t[0], figur.Tiefe(wagen.Lauf, typ));
            }
            alle += leute.Count;
            tief += leute.Count(l => l.Tief[0] > 0.1f);
            var schlimm = leute.MaxBy(l => l.Tief[0]);
            if (schlimm.Tief[0] > tiefste) (tiefste, wo) = (schlimm.Tief[0], $"{typ} {(heim ? "heim" : "hin")}, Tempo {spiel}, {bilder} Bilder, Kreuzung {ort.X:0.0}/{ort.Y:0.0} unter {schlimm.Winkel} Grad, {schlimm.Figur}");
        }
        return (alle, tief, tiefste, wo);
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Buchungsleute: Am Heumarkt fährt kein gebuchter Pferdewagen durch Leute, auch nicht durch vier dicht zusammen und bei 10 Bildern je Sekunde – Gegenprobe ohne Vorschau", () =>
        {
            var ohne = 0;
            foreach (var typ in new[] { "Großer Pferdekarren", "Pferdekarren" })
                foreach (var heim in new[] { false, true })
                {
                    foreach (var (spiel, bilder) in new[] { (1f, 10), (4f, 15) })
                    {
                        var d = Durchgang(typ, heim, spiel, bilder, true, true);
                        Console.WriteLine($"BUCHUNGSLEUTE {d.Tief} von {d.Leute} tiefer als 10 cm, tiefste {d.Tiefste * 100:0} cm: {d.Wo}");
                        Pruefe.Wahr(d.Tief == 0, $"{d.Wo}: {d.Tiefste * 100:0} cm im Wagen ({d.Tief} von {d.Leute})");
                    }
                    ohne += Durchgang(typ, heim, 1f, 10, false, true).Tief;
                }
            Pruefe.Wahr(ohne > 50, $"Gegenprobe: ohne Vorschau nur {ohne} im Wagen");
        }),

        // Ließ die Vorschau den Seitschritt des gezeigten Bildes aus, gerieten hier in der alten Lage drei Leute 11 cm tief in den Wagen
        ("Buchungsleute: Auch an verschobenen Kreuzungen gerät bei Tempo 4 niemand in einen gebuchten Pferdewagen, weder am Heumarkt noch in seiner alten Lage", () =>
        {
            foreach (var alteLage in new[] { true, false })
                foreach (var typ in new[] { "Großer Pferdekarren", "Pferdekarren" })
                    foreach (var heim in new[] { false, true })
                        foreach (var versetzt in new[] { 4f, 8f })
                        {
                            var d = Durchgang(typ, heim, 4f, 15, true, true, versetzt, alteLage);
                            Pruefe.Wahr(d.Leute > 500, $"nur {d.Leute} Leute geprüft");
                            Pruefe.Wahr(d.Tief == 0, $"{(alteLage ? "alte" : "neue")} Lage, {versetzt} m verschoben, {d.Wo}: {d.Tiefste * 100:0.0} cm im Wagen ({d.Tief} von {d.Leute})");
                        }
        }),
    };
}
