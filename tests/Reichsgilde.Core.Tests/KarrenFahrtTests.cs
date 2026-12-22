using System.Numerics;
using System.Text.Json;
using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;
using Rechteck = Reichsgilde.Marktflaeche.Rechteck;

/// <summary>
/// Fahrprobe der Karren (KW-14, Nutzer 22.12.2026: „Wagen verschwinden, sobald sie am Gebäude sind“): Auf jedem Weg zu einem Marktplatz (alle Halte der
/// Karten greybox, koeln, messstadt, probestadt; Stadt mit Rechtsspur, Umland ohne) fahren 1 bis 3 Wagen jeder Art wie in <c>Stadtansicht.Karren.cs</c>
/// (<see cref="Karrenblende"/>, Folgeregel, Schleppkurve <see cref="Gespannlauf"/>) nur vorwärts hin bis zum Halt und zurück bis zum Hof, mit Aus- und Einblenden.
/// Geprüft wird, solange ein Wagen zu sehen ist: keine Querdrift der Achsen (je 5 cm Zugweg), keine Berührung mit Ständen samt Markise, Brunnen, Marktkreuz
/// und Bänken, keine zwei Wagen übereinander, endliche Lagen samt Begleitern (<see cref="KarrenEndlichTests"/>), das Zugtier höchstens 10 Grad neben dem Weg
/// (<see cref="Karrenblende.KursAnDeichsel"/>).
/// </summary>
static class KarrenFahrtTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        foreach (var karte in new[] { "greybox", "koeln", "messstadt", "probestadt" })
            yield return ($"Karren fahren vorwärts ohne Querdrift und frei vor den Marktständen bis zum Halt und zurück in {karte}", () => Pruefen(karte));
    }

    static Vector2 Punkt(IReadOnlyList<Kartenort> weg, float abstand)
    {
        for (int i = weg.Count - 1; i > 0; i--)
        {
            var a = new Vector2((float)weg[i].X, (float)weg[i].Z);
            var b = new Vector2((float)weg[i - 1].X, (float)weg[i - 1].Z);
            var l = Vector2.Distance(a, b);
            if (l > 0 && (abstand <= l || i == 1)) return Vector2.Lerp(a, b, abstand / l);
            abstand -= l;
        }
        throw new InvalidOperationException("Zufahrt ohne Länge");
    }

    // Die Anker des Platzmodells in Metern der Stadt (Ort, Drehung im Modell) und die Abbildung Modell -> Stadt.
    static (Dictionary<string, (Vector2 Ort, float Winkel)> Anker, Func<Vector2, Vector2> Welt, Matrix3x2 Dreh, float M, Vector2 Mitte) Platzanker(Kartengebaeude markt)
    {
        var ordner = Path.GetDirectoryName(Path.GetDirectoryName(Datenpfad.Wirtschaft()))!;
        var glb = File.ReadAllBytes(Path.Combine(ordner, "assets", "modelle", markt.Baustein!.Modell + ".glb"));
        using var json = JsonDocument.Parse(glb.AsMemory(20, BitConverter.ToInt32(glb, 12)));
        var (mitte3, grad, _) = Karrenweg.Halt(markt);
        var dreh = Matrix3x2.CreateRotation((float)(-grad * Math.PI / 180));
        var m = (float)markt.Massstab;
        var mitte = new Vector2((float)mitte3.X, (float)mitte3.Z);
        Vector2 Welt(Vector2 lokal) => mitte + Vector2.Transform(lokal * m, dreh);
        var anker = new Dictionary<string, (Vector2, float)>();
        foreach (var k in json.RootElement.GetProperty("nodes").EnumerateArray())
        {
            var name = k.GetProperty("name").GetString()!;
            if (!name.StartsWith("Anker_", StringComparison.Ordinal) || !k.TryGetProperty("translation", out var t)) continue;
            anker[name] = (Welt(new Vector2(t[0].GetSingle(), t[2].GetSingle())), k.TryGetProperty("rotation", out var q) ? -2 * MathF.Atan2(q[1].GetSingle(), q[3].GetSingle()) : 0);
        }
        return (anker, Welt, dreh, m, mitte);
    }

    // Brunnen, Marktkreuz und Bänke wie im Spiel (Marktmoebel, dieselbe Quelle wie Stadtansicht.MarktHindernisseSammeln).
    static List<Rechteck> Moebel(Kartengebaeude markt)
    {
        var (anker, welt, _, m, mitte) = Platzanker(markt);
        return Marktmoebel.Hindernisse(mitte, m, welt, n => anker.TryGetValue($"Anker_Sitz{n}", out var a) ? a.Ort : null)
            .Select(h => Marktmoebel.Sperre(h.Mitte, h.Radius)).ToList();
    }

    // Dieselben Standformen wie in MarktV3Aufbauen, mit den Ankern aus dem Platzmodell; dazu die ganze Hülle der Stände mit Plane (Markise).
    static (List<Rechteck> Staende, List<Rechteck> Markisen) Staende(Kartengebaeude markt)
    {
        var (anker, _, dreh, m, _) = Platzanker(markt);
        var liste = new List<Rechteck>();
        var markisen = new List<Rechteck>();
        foreach (var (name, (ort, winkel)) in anker) // in der Reihenfolge des Modells
        {
            if (!name.StartsWith("Anker_Stand", StringComparison.Ordinal)) continue;
            var u = Vector2.Transform(Vector2.UnitX, Matrix3x2.CreateRotation(winkel) * dreh);
            void Teil(Vector2 p, float a, float b) => liste.Add(new(p.X, p.Y, u.X, u.Y, a * m, b * m));
            if (name == "Anker_Stand4") { Teil(ort, 1.35f, 0.92f); Teil(ort - u * (1.83f * m), 0.55f, 0.55f); }
            else Teil(ort + new Vector2(-u.Y, u.X) * (0.1f * m), 1.45f, 0.9f);
            if (Standmarkise.Markise(Standmarkise.Form(int.Parse(name["Anker_Stand".Length..]) - 1), ort, u, m, m) is { } huelle) markisen.Add(huelle);
        }
        Pruefe.Gleich(8, liste.Count, markt.Name);
        Pruefe.Wahr(markisen.Count > 0, $"{markt.Name}: Stände mit Plane");
        return (liste, markisen);
    }

    // Trennachsen beider Rechtecke, auch wenn nur zwei Kanten einander schneiden.
    static bool Schneidet(Rechteck a, Rechteck b)
    {
        var c = Math.Abs(a.Ux * b.Ux + a.Uz * b.Uz);
        var s = Math.Abs(a.Ux * b.Uz - a.Uz * b.Ux);
        var x = b.X - a.X;
        var z = b.Z - a.Z;
        bool Ueberlappt(Rechteck p, Rechteck q) =>
            Math.Abs(x * p.Ux + z * p.Uz) <= p.HalbU + c * q.HalbU + s * q.HalbV &&
            Math.Abs(z * p.Ux - x * p.Uz) <= p.HalbV + s * q.HalbU + c * q.HalbV;
        return Ueberlappt(a, b) && Ueberlappt(b, a);
    }

    static Vector2[] Ecken(Rechteck r)
    {
        var u = new Vector2(r.Ux, r.Uz) * r.HalbU;
        var v = new Vector2(-r.Uz, r.Ux) * r.HalbV;
        var m = new Vector2(r.X, r.Z);
        return [m + u + v, m + u - v, m - u - v, m - u + v];
    }

    // Untere Schranke für Abstand: Mittelpunkte minus beide Umkreise.
    static float Mindestens(Rechteck a, Rechteck b) =>
        Vector2.Distance(new(a.X, a.Z), new(b.X, b.Z)) - MathF.Sqrt(a.HalbU * a.HalbU + a.HalbV * a.HalbV) - MathF.Sqrt(b.HalbU * b.HalbU + b.HalbV * b.HalbV);

    // Kleinster Abstand zweier Rechtecke im Grundriss (0 bei Berührung): bei getrennten konvexen Vielecken liegt er an einer Ecke des einen.
    static float Abstand(Rechteck a, Rechteck b)
    {
        if (Schneidet(a, b)) return 0;
        float best = float.MaxValue;
        foreach (var (p, q) in new[] { (Ecken(a), Ecken(b)), (Ecken(b), Ecken(a)) })
            foreach (var e in p)
                for (int i = 0; i < 4; i++)
                {
                    var (s, t) = (q[i], q[(i + 1) % 4]);
                    var d = t - s;
                    var f = Math.Clamp(Vector2.Dot(e - s, d) / d.LengthSquared(), 0, 1);
                    best = Math.Min(best, Vector2.Distance(e, s + d * f));
                }
        return best;
    }

    // Das Gespann wie im Spiel (Stadtansicht.KarrenErzeugen): Deichsel, Radstand, Knick; Tempo der Art (wirtschaft.json, Tempo 1).
    static Gespannlauf Lauf(string typ) => typ switch
    {
        "Handkarren" => new Gespannlauf(2.635, 0, 80, 1.0),
        "Großer Pferdekarren" => new Gespannlauf(4.265, 2.2, 30, 3.0, 40),
        _ => new Gespannlauf(3.94, 0, 30, 3.0, 40),
    };
    static float Tempo(string typ) => typ switch { "Handkarren" => 1.0f, "Großer Pferdekarren" => 1.3f, _ => 0.8f };

    // Kasten und Zug als Rechtecke (Maße aus KarrenGespann, KarrenBreite und den Modellankern, wie die frühere Fahrprobe)
    static (Rechteck Wagen, Rechteck Zug) Umrisse(Gespannlauf l, string typ)
    {
        bool hand = typ == "Handkarren", gross = typ == "Großer Pferdekarren";
        Rechteck R(double x, double z, double dx, double dz, double hinten, double vorn, double breite)
        {
            var d = (vorn - hinten) / 2;
            return new Rechteck((float)(x + dx * d), (float)(z + dz * d), (float)dx, (float)dz, (float)((vorn + hinten) / 2), (float)breite / 2);
        }
        return (R(l.HintenX, l.HintenZ, l.WagenX, l.WagenZ, hand ? 0.88 : gross ? 1.22 : 1.75, hand ? 0.88 : gross ? 2.9 : 1.75, hand ? 1.6 : gross ? 2.4 : 2.2),
            R(l.VorneX, l.VorneZ, l.DeichselX, l.DeichselZ, 0, l.Deichsel + (hand ? 0.3 : 0.81), hand ? 0.8 : gross ? 2.4 : 1.2));
    }

    /// <summary>Querdrift einer Achse (mm je 5 cm Zugweg), wie KarrenDriftTests.Strasse: Weg der Achse quer zur mittleren Laufrichtung.</summary>
    static double Mm(double ax, double az, double bx, double bz, double rx, double rz, double sx, double sz, double zug)
    {
        var (mx, mz) = (rx + sx, rz + sz);
        var l = Math.Sqrt(mx * mx + mz * mz);
        (mx, mz) = l < 1e-9 ? (rx, rz) : (mx / l, mz / l);
        var quer = Math.Abs((bx - ax) * mz - (bz - az) * mx);
        var norm = Math.Max(Math.Max(zug, Math.Sqrt((bx - ax) * (bx - ax) + (bz - az) * (bz - az))), 0.01);
        return quer / norm * 50;
    }

    sealed class Messung
    {
        public readonly KarrenDriftTests.Querdrift Drift = new();
        public float Markise = float.MaxValue, Moebel = float.MaxValue, Stand = float.MaxValue, Nachbar = float.MaxValue;
        public int Einblenden, Ausblenden, Fahrten, Verborgen, VerborgenLang, OhnePlatz;
        public string VerborgenWo = "", LangWo = "";
        public string TierWo = "";
        public double TierQuer; // größter Winkel (Grad) zwischen Weg und Blick des Tiers (KursAnDeichsel)
    }

    /// <summary>
    /// Hin- und Rückfahrt einer Reihe von <paramref name="anzahl"/> Wagen auf dem Weg <paramref name="punkte"/>, Bild für Bild (60 je Sekunde) mit denselben Regeln wie das Spiel.
    /// </summary>
    static void Fahrt(string ort, IReadOnlyList<Kartenort> punkte, float spur, string typ, int anzahl, List<Rechteck> staende, List<Rechteck> markisen, List<Rechteck> moebel, Messung mess)
    {
        // Enge Ecken wie im Spiel (Stadtansicht.KarrenWegAusholen) ausgeholt; die Fahrprobe kennt die Häuser nicht und nimmt jede Ecke als frei
        var weg = Wegbogen.Ausholen(punkte.Select(p => new Vector2((float)p.X, (float)p.Z)).ToArray(), 9f, (_, _) => true);
        var laenge = weg.Zip(weg.Skip(1), Vector2.Distance).Sum();
        var typen = Enumerable.Repeat(typ, anzahl).ToArray();
        var laeufe = typen.Select(Lauf).ToArray();
        var halte = Karrenblende.Halte(laenge, typen);
        var meter = new float[anzahl];
        var deck = new float[anzahl];
        const float dt = 1f / 60;
        var v = Tempo(typ);
        foreach (var hin in new[] { true, false })
        {
            var wunsch = hin ? 0f : laenge;
            if (!hin) for (int i = 0; i < anzahl; i++) meter[i] = halte[i];
            var gesehen = new bool[anzahl];
            var bereiche = Enumerable.Range(0, anzahl).Select(j => Karrenblende.Bereich(weg, laenge, typ, hin, halte[j], (float)laeufe[j].Deichsel)).ToArray();
            for (int bild = 0; bild < 200000; bild++)
            {
                wunsch = hin ? Math.Min(laenge, wunsch + v * dt) : Math.Max(0, wunsch - v * dt);
                for (int i = 0; i < anzahl; i++)
                {
                    var vorleute = new List<Karrenblende.Vordermann>();
                    var heimWartet = false;
                    for (int j = 0; j < anzahl; j++)
                    {
                        if (j == i || Karrenblende.Angekommen(typen[j], meter[j], halte[j], deck[j], hin) || !Karrenblende.Vorne(i, meter[i], j, meter[j], hin)) continue;
                        var lj = laeufe[j];
                        vorleute.Add(deck[j] > 0 && gesehen[j]
                            ? new(typen[j], meter[j], Karrenblende.Linie(typ, new((float)lj.HintenX, (float)lj.HintenZ), new((float)lj.WagenX, (float)lj.WagenZ),
                                new((float)lj.VorneX, (float)lj.VorneZ), new((float)lj.ZugX, (float)lj.ZugZ), new((float)lj.DeichselX, (float)lj.DeichselZ), (float)lj.Deichsel))
                            : new(typen[j], meter[j]));
                        if (!hin && deck[j] < 1f && Karrenblende.Blendet(deck[j], meter[j], bereiche[j])) heimWartet = true;
                    }
                    var stelle = Math.Clamp(Karrenblende.Folgen(weg, laenge, Math.Min(wunsch, halte[i]), hin, typ, (float)laeufe[i].Deichsel, spur, vorleute), 0f, hin ? laenge : halte[i]);
                    if (!hin && heimWartet && meter[i] >= halte[i] - 0.02f) stelle = halte[i];
                    var vorher = meter[i];
                    var bereich = bereiche[i];
                    meter[i] = deck[i] <= 0 ? Karrenblende.Verborgen(vorher, stelle, dt * Math.Max(v, 1), hin, bereich, false) : hin ? (stelle > vorher ? Math.Min(stelle, vorher + dt * Math.Max(v, 1)) : vorher) : (stelle < vorher ? Math.Max(stelle, vorher - dt * Math.Max(v, 1)) : vorher);
                    var soll = Karrenblende.Soll(meter[i], bereich);
                    var warVerborgen = deck[i] <= 0;
                    var vorherDeck = deck[i];
                    deck[i] = Karrenblende.Schritt(deck[i], soll, dt, false);
                    if (vorherDeck <= 0 && deck[i] > 0) mess.Einblenden++;
                    if (vorherDeck > 0 && deck[i] <= 0) mess.Ausblenden++;
                    if (deck[i] <= 0) continue;
                    var zeigen = Math.Clamp(meter[i], bereich.Von, Math.Max(bereich.Von, bereich.Bis));
                    var l = laeufe[i];
                    var (zug, kurs) = Karrenblende.Zugpunkt(weg, laenge, zeigen, hin, (float)l.Deichsel, spur);
                    var (vx, vz, hx, hz, dx, dz, wx, wz, zx, zz) = (l.VorneX, l.VorneZ, l.HintenX, l.HintenZ, l.DeichselX, l.DeichselZ, l.WagenX, l.WagenZ, l.ZugX, l.ZugZ);
                    if (warVerborgen || !gesehen[i]) { l.Setzen(zug.X, zug.Y, kurs.X, kurs.Y); gesehen[i] = true; }
                    else
                    {
                        var (kx, kz) = Karrenblende.KursAnDeichsel(kurs.X, kurs.Y, l);
                        var tierQuer = Math.Acos(Math.Clamp(kx * kurs.X + kz * kurs.Y, -1, 1)) * 180 / Math.PI;
                        if (tierQuer > mess.TierQuer) (mess.TierQuer, mess.TierWo) = (tierQuer, $"{ort} {typ} x{anzahl} Wagen {i} {(hin ? "hin" : "zurück")} bei {zeigen:F1}/{laenge:F1} m, Bereich {bereich.Von:F1}-{bereich.Bis:F1}");
                        l.Weiter(zug.X, zug.Y, kx, kz, dt * Math.Max(v, 1) * 2.5);
                        var z = Math.Sqrt((l.ZugX - zx) * (l.ZugX - zx) + (l.ZugZ - zz) * (l.ZugZ - zz));
                        if (z > 1e-6)
                        {
                            var wo = $"{ort} {typ} x{anzahl} Wagen {i} {(hin ? "hin" : "zurück")} bei {zeigen:F1}/{laenge:F1} m";
                            mess.Drift.Erfassen(Mm(vx, vz, l.VorneX, l.VorneZ, dx, dz, l.DeichselX, l.DeichselZ, z), wo);
                            if (l.Radstand > 0) mess.Drift.Erfassen(Mm(hx, hz, l.HintenX, l.HintenZ, wx, wz, l.WagenX, l.WagenZ, z), wo + " hinten");
                        }
                    }
                    var kursTier = typ == "Handkarren" ? new Vector2((float)l.KursX, (float)l.KursZ) : new Vector2((float)l.DeichselX, (float)l.DeichselZ);
                    KarrenEndlichTests.Pruefen(l, kursTier, dt, $"{ort} {typ} Wagen {i}");
                    var (wagen, zugR) = Umrisse(l, typ);
                    foreach (var (liste, art) in new[] { (staende, 0), (markisen, 1), (moebel, 2) })
                        foreach (var r in liste)
                        {
                            // weiter weg als der bisher kleinste Abstand (Umkreise): ändert weder Prüfung noch Messwert
                            var bisher = art == 0 ? mess.Stand : art == 1 ? mess.Markise : mess.Moebel;
                            if (Mindestens(r, wagen) > bisher && Mindestens(r, zugR) > bisher) continue;
                            var d = Math.Min(Abstand(r, wagen), Abstand(r, zugR));
                            Pruefe.Wahr(d > 0, $"Berührung mit {(art == 0 ? "Stand" : art == 1 ? "Markise" : "Brunnen, Kreuz oder Bank")}: {ort} {typ} x{anzahl} Wagen {i} {(hin ? "hin" : "zurück")} bei {zeigen:F1}/{laenge:F1} m");
                            if (art == 0) mess.Stand = Math.Min(mess.Stand, d);
                            else if (art == 1) mess.Markise = Math.Min(mess.Markise, d);
                            else mess.Moebel = Math.Min(mess.Moebel, d);
                        }
                    // keine zwei sichtbaren Wagen übereinander (auch nicht beim Ein- und Ausblenden)
                    for (int j = 0; j < i; j++)
                    {
                        if (deck[j] <= 0 || !gesehen[j]) continue;
                        var (w2, z2) = Umrisse(laeufe[j], typ);
                        var d = Math.Min(Math.Min(Abstand(wagen, w2), Abstand(wagen, z2)), Math.Min(Abstand(zugR, w2), Abstand(zugR, z2)));
                        mess.Nachbar = Math.Min(mess.Nachbar, d);
                        Pruefe.Wahr(d > 0, $"Wagen {i} und {j} übereinander: {ort} {typ} x{anzahl} {(hin ? "hin" : "zurück")} bei {meter[i]:F1}/{meter[j]:F1} m");
                    }
                }
                var fertig = (hin ? wunsch >= laenge : wunsch <= 0) && deck.All(d => d <= 0) &&
                             Enumerable.Range(0, anzahl).All(i => hin ? meter[i] >= halte[i] - 0.02f : meter[i] <= Karrenblende.HofHeim(typ) + 0.02f);
                if (fertig) break;
            }
            mess.Fahrten += anzahl;
            // Ohne Platz (die Reihe passt nicht auf den Weg, der Halt liegt kaum 2 m vor dem Hof) gibt es nichts zu zeigen; gezählt wird nur, was die Blende verbirgt
            for (int i = 0; i < anzahl; i++)
                if (!gesehen[i])
                {
                    if (halte[i] - (hin ? Karrenblende.HofHin(typ) : Karrenblende.HofHeim(typ)) < 2f) mess.OhnePlatz++;
                    else if (halte[i] - (hin ? Karrenblende.HofHin(typ) : Karrenblende.HofHeim(typ)) >= 10f) { mess.VerborgenLang++; mess.LangWo = $"{ort} {typ} x{anzahl} Wagen {i} {(hin ? "hin" : "zurück")}, Halt {halte[i]:F1}/{laenge:F1} m"; }
                    else { mess.Verborgen++; mess.VerborgenWo = $"{ort} {typ} x{anzahl} Wagen {i} {(hin ? "hin" : "zurück")}, Halt {halte[i]:F1}/{laenge:F1} m"; }
                }
            for (int i = 0; i < anzahl; i++)
                Pruefe.Wahr(hin ? meter[i] >= halte[i] - 0.02f : meter[i] <= Karrenblende.HofHeim(typ) + 0.02f, $"{ort} {typ} x{anzahl} Wagen {i} kommt {(hin ? "am Halt" : "am Hof")} nicht an: {meter[i]:F1}");
        }
    }

    static void Pruefen(string kennung)
    {
        var karte = Stadtkarte.AusDatei(Datenpfad.Karte(kennung));
        var (sim, _) = Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos },
            Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft()), new NeuePartie(Rivalen: 1), karte: karte);
        var w = sim.Wirtschaft!;
        var haus = w.KontoEroeffnen("Haus Probe", startvermoegen: 1000000);
        haus.Stand = 1;
        haus.WohnhausStufe = 1;
        haus.BerufLernen("Schmied");
        w.Wohnen.HauswertAktualisieren(haus);
        // Je Markt die verschiedenen Halte (Ende, Richtung, Spur) mit ihrem Weg; Wege an Bauorten und von allen Betrieben (Umland ohne Spur)
        var halte = karte.Marktplaetze.ToDictionary(m => m, _ => new Dictionary<(Vector2 Ort, Vector2 Kurs, float Spur), IReadOnlyList<Kartenort>>());
        void Erfassen(Kartengebaeude markt, IReadOnlyList<Kartenort> weg, float spur)
        {
            var (ende, davor) = (weg[^1], weg[^2]);
            var delta = new Vector2((float)(ende.X - davor.X), (float)(ende.Z - davor.Z));
            if (delta.LengthSquared() < 1e-8f) return;
            halte[markt].TryAdd((new Vector2((float)ende.X, (float)ende.Z), Vector2.Normalize(delta), spur), weg);
        }
        foreach (var ort in w.Bauen.Bauorte(haus, new WerkstattBauen(Betriebsart.Giesserei, 0, 0, 0)).Cast<WerkstattBauen>())
            foreach (var f in w.FahrwegeAmBauort(ort)) Erfassen(f.Markt, f.Punkte, 0.9f);
        foreach (var l in w.FreieLiegenschaften.ToList()) w.BetriebEroeffnen(l.Name, l.Art, haus, "");
        foreach (var b in w.Betriebe)
            if (w.MarktplatzVon(b) is { } m && w.Karrenverlauf(b) is { Count: >= 2 } p)
                Erfassen(m, p, b.InDerStadt ? 0.9f : 0);
        var fehler = new List<string>();
        foreach (var (markt, orte) in halte)
        {
            Pruefe.Wahr(orte.Count > 0, $"{kennung} {markt.Name} ohne Halte");
            var (staende, markisen) = Staende(markt);
            var moebel = Moebel(markt);
            foreach (var typ in new[] { "Handkarren", "Pferdekarren", "Großer Pferdekarren" })
            {
                var mess = new Messung();
                foreach (var ((halt, _, spur), weg) in orte)
                    foreach (var anzahl in new[] { 1, 2, 3 })
                        Fahrt($"{kennung} {markt.Name} {halt}", weg, spur, typ, anzahl, staende, markisen, moebel, mess);
                Console.WriteLine($"FAHRT {kennung} {markt.Name} {typ}: {orte.Count} Halte; Querdrift {mess.Drift}; kleinster Abstand Stand {mess.Stand:F2} m, Markise {mess.Markise:F2} m, " +
                                  $"Brunnen/Kreuz/Bänke {mess.Moebel:F2} m, zwischen Wagen {mess.Nachbar:F2} m; Tier bis {mess.TierQuer:F1} Grad neben dem Weg ({mess.TierWo}); eingeblendet {mess.Einblenden}, ausgeblendet {mess.Ausblenden}, ganz verborgen {mess.Verborgen} von {mess.Fahrten} Fahrten (Stück ab 10 m: {mess.VerborgenLang}) ({mess.VerborgenWo}), ohne Platz {mess.OhnePlatz}");
                if (!(mess.Drift.Groesste < 20 && mess.Drift.UeberZweiMm <= 0.02 * mess.Drift.Schritte + 1)) fehler.Add($"Querdrift {kennung} {markt.Name} {typ}: {mess.Drift}");
                // Das Tier blickt höchstens so weit neben den Weg, wie KursAnDeichsel es in engen Bögen zurückhält (kein Querlaufen im Bild)
                // Ganz verborgen bleibt eine Fahrt nur auf einem kurzen Stück (unter 10 m zwischen Hof und Halt) ohne gerades Stück am Hof
                if (mess.VerborgenLang > 0) fehler.Add($"Verborgene Fahrt auf einem Stück ab 10 m {kennung} {markt.Name} {typ}: {mess.VerborgenLang} ({mess.LangWo})");
                if (mess.TierQuer >= 10) fehler.Add($"Tier quer {kennung} {markt.Name} {typ}: {mess.TierQuer:F1} Grad ({mess.TierWo})");
                Pruefe.Gleich(mess.Einblenden, mess.Ausblenden, $"{kennung} {markt.Name} {typ}: jeder eingeblendete Wagen blendet wieder aus");
            }
        }
        Pruefe.Wahr(fehler.Count == 0, string.Join("; ", fehler));
    }
}
