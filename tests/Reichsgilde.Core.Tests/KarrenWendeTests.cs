using System.Numerics;
using System.Text.Json;
using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;
using Rechteck = Reichsgilde.Marktflaeche.Rechteck;

static class KarrenWendeTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        foreach (var karte in new[] { "greybox", "koeln", "messstadt", "probestadt" })
            yield return ($"Karren wenden frei vor den Marktständen in {karte}", () => Pruefen(karte));
    }

    // Rückwärts vom Halt entlang der tatsächlichen Zufahrt. Bei negativem Abstand
    // läuft der Zugpunkt wie im Spiel gerade über das Ende hinaus.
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

    // Dieselben Standformen wie in MarktV3Aufbauen, mit den Ankern aus dem Platzmodell.
    static List<Rechteck> Staende(Kartengebaeude markt)
    {
        var ordner = Path.GetDirectoryName(Path.GetDirectoryName(Datenpfad.Wirtschaft()))!;
        var glb = File.ReadAllBytes(Path.Combine(ordner, "assets", "modelle", markt.Baustein!.Modell + ".glb"));
        using var json = JsonDocument.Parse(glb.AsMemory(20, BitConverter.ToInt32(glb, 12)));
        var (mitte, grad, _) = Karrenweg.Halt(markt);
        var dreh = Matrix3x2.CreateRotation((float)(-grad * Math.PI / 180));
        var m = (float)markt.Massstab;
        var liste = new List<Rechteck>();
        foreach (var k in json.RootElement.GetProperty("nodes").EnumerateArray())
        {
            var name = k.GetProperty("name").GetString()!;
            if (!name.StartsWith("Anker_Stand", StringComparison.Ordinal)) continue;
            var t = k.GetProperty("translation");
            var ort = new Vector2((float)mitte.X, (float)mitte.Z) + Vector2.Transform(new Vector2(t[0].GetSingle(), t[2].GetSingle()) * m, dreh);
            var winkel = k.TryGetProperty("rotation", out var q) ? -2 * MathF.Atan2(q[1].GetSingle(), q[3].GetSingle()) : 0;
            var u = Vector2.Transform(Vector2.UnitX, Matrix3x2.CreateRotation(winkel) * dreh);
            void Teil(Vector2 p, float a, float b) => liste.Add(new(p.X, p.Y, u.X, u.Y, a * m, b * m));
            if (name == "Anker_Stand4") { Teil(ort, 1.35f, 0.92f); Teil(ort - u * (1.83f * m), 0.55f, 0.55f); }
            else Teil(ort + new Vector2(-u.Y, u.X) * (0.1f * m), 1.45f, 0.9f);
        }
        Pruefe.Gleich(8, liste.Count, markt.Name);
        return liste;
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

    // Maße aus KarrenGespann, KarrenBreite und den Modellankern. Der Drehschemel folgt der Deichsel.
    static bool Trifft(string typ, IReadOnlyList<Kartenort> weg, float spur, float wende, List<Rechteck> staende, float reihe = 0)
    {
        var hand = typ == "Handkarren";
        var gross = typ == "Großer Pferdekarren";
        var lauf = hand ? new Gespannlauf(2.635, 0, 80, 1) : new Gespannlauf(gross ? 4.265 : 3.94, gross ? 2.2 : 0, 30, 3, 40);
        var laenge = (float)weg.Zip(weg.Skip(1), (a, b) => a.Abstand(b)).Sum();
        (Vector2 Ort, Vector2 Kurs) Ziel(float gefahren, int richtung)
        {
            var anteil = Gespannlauf.Halteanteil(1 - gefahren / laenge, laenge, reihe, wende);
            var d = (1 - anteil) * laenge - richtung * (float)lauf.Deichsel;
            var ort = Punkt(weg, d);
            var kurs = Vector2.Normalize(Punkt(weg, d - richtung * 0.02f * laenge) - ort);
            return (ort + new Vector2(-kurs.Y, kurs.X) * spur, kurs);
        }
        var (start, kurs) = Ziel(0, 1);
        lauf.Setzen(start.X, start.Y, kurs.X, kurs.Y);
        if (wende > 0) lauf.Marktwende(spur, gross ? 1.22 : 1.75);
        bool Kontakt(double x, double z, double dx, double dz, double hinten, double vorn, double breite)
        {
            var d = (vorn - hinten) / 2;
            var (qx, qz) = lauf.Wendeversatz();
            var r = new Rechteck((float)(x + qx + dx * d), (float)(z + qz + dz * d), (float)dx, (float)dz, (float)((vorn + hinten) / 2), (float)breite / 2);
            foreach (var stand in staende)
                if (Schneidet(r, stand)) return true;
            return false;
        }
        for (int i = 0; i <= 420; i++)
        {
            if (Kontakt(lauf.HintenX, lauf.HintenZ, lauf.WagenX, lauf.WagenZ, hand ? 0.88 : gross ? 1.22 : 1.75,
                    hand ? 0.88 : gross ? 2.9 : 1.75, hand ? 1.6 : gross ? 2.4 : 2.2) ||
                Kontakt(lauf.VorneX, lauf.VorneZ, lauf.DeichselX, lauf.DeichselZ, 0, lauf.Deichsel + (hand ? 0.3 : 0.81), hand ? 0.8 : gross ? 2.4 : 1.2))
                return true;
            var (ziel, zurueck) = Ziel(i * 0.02f, -1);
            lauf.Weiter(ziel.X, ziel.Y, zurueck.X, zurueck.Y, 0.05);
        }
        return false;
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
        var halte = karte.Marktplaetze.ToDictionary(m => m, _ => new Dictionary<(Vector2 Ort, Vector2 Kurs, float Spur), IReadOnlyList<Kartenort>>());
        void Erfassen(Kartengebaeude markt, IReadOnlyList<Kartenort> weg, float spur)
        {
            var ende = weg[^1];
            var davor = weg[^2];
            var delta = new Vector2((float)(ende.X - davor.X), (float)(ende.Z - davor.Z));
            if (delta.LengthSquared() < 1e-8f) return;
            halte[markt].TryAdd((new Vector2((float)ende.X, (float)ende.Z), Vector2.Normalize(delta), spur), weg);
        }
        foreach (var ort in w.Bauen.Bauorte(haus, new WerkstattBauen(Betriebsart.Giesserei, 0, 0, 0)).Cast<WerkstattBauen>())
            foreach (var f in w.FahrwegeAmBauort(ort)) Erfassen(f.Markt, f.Punkte, 0.9f);
        foreach (var l in w.FreieLiegenschaften.ToList()) w.BetriebEroeffnen(l.Name, l.Art, haus, "");
        foreach (var b in w.Betriebe)
            if (w.MarktplatzVon(b) is { } m && w.Karrenverlauf(b) is { Count: >= 2 } p) Erfassen(m, p, b.InDerStadt ? 0.9f : 0);
        foreach (var (markt, orte) in halte)
        {
            Pruefe.Wahr(orte.Count > 0, $"{kennung} {markt.Name} ohne Halte");
            var staende = Staende(markt);
            foreach (var typ in new[] { "Handkarren", "Pferdekarren", "Großer Pferdekarren" })
            {
                int alt = 0, neu = 0, hinten = 0;
                var wende = Gespannlauf.Wendeabstand(typ);
                var abstand = typ == "Handkarren" ? 4.61f : typ == "Pferdekarren" ? 7.3f : 9.27f;
                foreach (var (halt, weg) in orte)
                {
                    if (Trifft(typ, weg, halt.Spur, 0, staende)) alt++;
                    if (Trifft(typ, weg, halt.Spur, wende, staende)) neu++;
                    if (Trifft(typ, weg, halt.Spur, wende, staende, abstand)) hinten++;
                }
                Console.WriteLine($"WENDE {kennung} {markt.Name} {typ} {orte.Count} vorher {alt} nachher {neu} dahinter {hinten}");
                Pruefe.Gleich(0, neu + hinten, $"{kennung} {markt.Name} {typ}");
                if (typ != "Handkarren" && markt.Name is "Neumarkt" or "Marktplatz" && kennung is "greybox" or "koeln")
                    Pruefe.Wahr(alt > 0, "Die Gegenprobe muss den alten Fehler erkennen");
            }
        }
    }
}
