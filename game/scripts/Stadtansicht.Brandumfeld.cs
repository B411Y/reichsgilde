using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Gefahren;
using static Reichsgilde.Loeschablauf.Arbeit;

namespace Reichsgilde;

public partial class Stadtansicht
{
    // Zusatzfiguren stehen hinter den Plätzen und Leergutläufern im selben
    // Darstellungsfeld. Sie gehören weder zur Besetzung noch zur Lieferzählung.
    private sealed class Nebenrolle
    {
        public required Vector3[] Hin, Zurueck;
        public float HinwegMeter, RueckwegMeter, Tempo, Start, Periode, SeitWurf, Anlauf;
        public Wasserspritzer? Schwall;
        public Vector3 Ursprung, Ziel;
        public int Wurf = -1;
        public bool Zeigt, Wache;
        public float Eintreffen;
    }

    private Vector3 Kettenplatz(Loeschkette k, int i)
    {
        var a = k.Ablauf;
        var ort = Stadtpunkt(a.Platz(i));
        if (i == 0 || i >= a.Schuetter) return AufFuss(ort);
        var vor = Stadtpunkt(a.Platz(i - 1));
        var nach = Flach(k.Leute[i + 1].Platz);
        var entlang = (nach - vor).Normalized();
        var zufall = Streuung(i + 153, a.Plan.Start);
        // Unregelmäßig auf beiden Seiten der Wegmitte warten. Die
        // Läuferspuren bleiben frei, auch auf der Innenseite einer Kurve.
        var seite = i % 2 == 0 ? 1 : -1;
        var quer = seite * (0.25f + (zufall & 255) / 255f * 0.38f);
        var schritt = (((zufall >> 8) & 255) / 255f - 0.5f) * 0.68f;
        var versatz = entlang * schritt + entlang.Cross(Vector3.Up) * quer;
        foreach (var faktor in new[] { 1f, 0.68f, 0.35f })
        {
            var p = ort + versatz * faktor;
            bool Reichweite(Vector3 q) => p.DistanceTo(q) is >= 1.09f and <= 2.24f;
            if (Reichweite(vor) && Reichweite(nach) && p.DistanceTo(k.Weg[i]) >= 0.68f &&
                StandFrei(p) && ZugangFrei(ort, p) && ZugangFrei(vor, p) && ZugangFrei(p, nach))
                return AufFuss(p);
        }
        return AufFuss(ort);
    }

    // Gegenüber der Leergutspur freie Abschnitte suchen. Der Rückweg darf
    // schmaler werden. Wo nur ein Weg passt, läuft nur eine Person.
    private Vector3[]? Nebenweg(Loeschkette k, float breite)
    {
        var a = k.Ablauf;
        var weg = new Vector3[a.Fest];
        for (int i = 0; i < weg.Length; i++)
        {
            var p = Stadtpunkt(a.Platz(i));
            var entlang = Stadtpunkt(a.Platz(Math.Min(i + 1, a.Schuetter))) - Stadtpunkt(a.Platz(Math.Max(i - 1, 0)));
            var quer = entlang.Normalized().Cross(Vector3.Up);
            var abstand = i == 0 ? 0.82f : i == a.Schuetter ? 1.08f : breite;
            var q = p + quer * abstand;
            if (Flach(k.Leute[i].Platz - q).Length() < 0.60f || !StandFrei(q) || i > 0 && !ZugangFrei(weg[i - 1], q)) return null;
            weg[i] = q;
        }
        return weg;
    }

    private void UmstehendeEinsetzen(Loeschkette k)
    {
        var a = k.Ablauf;
        var leute = k.Leute.ToList();
        void Einsetzen(Nebenrolle r, bool frau)
        {
            int i = leute.Count;
            var knoten = new Node3D { Name = $"Umfeld_{i}" };
            k.Wurzel.AddChild(knoten);
            var rezept = FigurenBaukasten.Statist($"Umfeld:{a.Plan.BrandId}:{a.Plan.Start}:{i}", Volk.Mensch, frau, r.Wache ? "Torwächter" : "Gast");
            if (r.Wache) rezept = rezept with { Tracht = rezept.Tracht with { Last = Last.Keine } };
            var figur = BaukastenProbeEinsetzen(knoten, rezept, innen: false);
            _probeErbgut.Remove((rezept.Volk, rezept.Nummer));
            if (figur == null) return;
            if (figur.Finger is { } finger) finger.AnKette = true;
            leute.Add(new Helfer
            {
                Knoten = knoten, Figur = figur, Platz = AufFuss(r.Hin[0]), Anmarsch = r.Hin,
                Hoehe = Mathf.Clamp(figur.Kniehoehe * 2.25f, 0.76f, 1.36f),
                Neigung = Streuung(i, a.Plan.Start), Nebenrolle = r
            });
            if (k.Probe != null)
                GD.Print($"[umfeld] {knoten.Name} {(r.Schwall != null ? "Läufer" : "Wache")} {r.Hin[0]} bis {r.Hin[^1]}, Start {r.Start:0.00}, Takt {r.Periode:0.00}");
        }

        if (a.Fest >= 3 && a.Plan.Quelle.Art != Wasserquellenart.Ufer &&
            (Nebenweg(k, 1.32f) ?? Nebenweg(k, 1.12f)) is { } hin)
        {
            var rueck = Nebenweg(k, 1.98f) ?? Nebenweg(k, 1.78f) ?? hin;
            var meter = Gassennetz.Laenge(hin);
            var leer = Gassennetz.Laenge(rueck);
            var takt = (float)a.Plan.LieferabstandSekunden;
            // Zwischen zwei Entnahmen braucht der Knecht Zeit für den
            // Rückweg zur Kurbel, den nächsten Hub und den Weg zum Rand.
            var anzahl = Math.Clamp(Mathf.FloorToInt(takt / 11.6f) - 1, 0, hin != rueck && meter > 7 ? 2 : 1);
            for (int j = 0; j < anzahl; j++)
            {
                var z = Streuung(237 + j, a.Plan.Start);
                var tempo = 2.95f + z % 42 / 100f;
                // Zwischen zwei Hüben des Brunneneimers schöpfen. Bei langen
                // Wegen erst in einer späteren freien Lücke zurückkommen.
                var dauer = 4.5f + meter / tempo + leer / (tempo + 0.32f);
                var periode = Mathf.Ceil(dauer / takt) * takt;
                var start = -(float)a.Vorlauf + (j + 1) * takt / (anzahl + 1);
                var strahl = new Wasserspritzer { Name = $"Einzelwurf_{j}", Visible = false };
                k.Wurzel.AddChild(strahl);
                Einsetzen(new Nebenrolle { Hin = hin, Zurueck = rueck, HinwegMeter = meter, RueckwegMeter = leer,
                    Schwall = strahl, Start = start, Periode = periode, Tempo = tempo, Anlauf = j == 0 ? 0.64f : 1f }, j == 1);
            }
        }

        // Nur freie Passanten aus der Umgebung, keine weiteren Statisten
        // als Publikum. Die Torwache des Plans bleibt bei den Helfern.
        var frei = _passanten.Values.Where(p => !p.Eingezogen && !p.Traegt && !p.Gebeugt &&
            p.Figur is { Probe: true, Bewegung: "Gehen" or "Stehen" or "Eilen", ProbeBettler: false } &&
            p.Licht is not { An: true } && IsInstanceValid(p.Knoten) && p.Knoten.IsVisibleInTree() &&
            Flach(p.Knoten.Position - k.Haus).Length() <= 34 &&
            a.Plan.Hilfe?.Helfer.Any(h => h.Art == Helferart.Nachbar && h.Nummer == p.Nummer) != true &&
            a.Plan.Hilfe?.Wache?.Nummer != p.Nummer).OrderBy(p => p.Nummer).ToList();
        if (frei.Count >= 3 && a.Fest >= 2 && k.Phase != Loeschphase.Abbau)
            ZuschauerSammeln(k, leute, frei, Einsetzen);
        k.Leute = leute.ToArray();
    }

    private void ZuschauerSammeln(Loeschkette k, List<Helfer> leute, List<Passant> frei, Action<Nebenrolle, bool> einsetzen)
    {
        var a = k.Ablauf;
        var ende = Flach(k.Leute[a.Schuetter].Platz);
        bool Sicher(Vector3 p) => p.DistanceTo(k.Haus) >= 8 && p.DistanceTo(ende) >= 5 &&
            k.Leute.All(h => Flach(h.Platz - p).Length() >= 1.65f) && StandFrei(p);
        // Eine kurze Streife zwischen den beiden Gruppen. Alle Standorte,
        // der Schritt vor die Gruppe und der ganze Wachweg müssen frei sein.
        const float strecke = 3.36f, halbzeit = 5.6f;
        for (int i = a.Schuetter - 1; i >= Math.Max(0, a.Schuetter - 14); i--)
        {
            var mitte = Stadtpunkt(a.Platz(i));
            var vor = (Stadtpunkt(a.Platz(i + 1)) - mitte).Normalized();
            foreach (var seite in new[] { -1, 1 })
            {
                var quer = vor.Cross(Vector3.Up) * seite;
                var rechts = mitte + quer * 3.15f;
                var links = rechts - vor * strecke;
                if (!Sicher(rechts) || !Sicher(links) || !ZugangFrei(links, rechts)) continue;
                var gruppe = new List<(Passant Person, Vector3 Platz, Vector3 Ziel, int Seite, int Rang)>();
                for (int j = 0; j < 2; j++)
                {
                    var punkt = j == 0 ? rechts : links;
                    int vorher = gruppe.Count;
                    foreach (var (seit, tiefe) in new[] { (0f, 2.08f), (0.83f, 2.32f), (-0.75f, 2.69f), (0.32f, 3.14f) })
                    {
                        var platz = punkt + quer * tiefe + vor * seit;
                        var ziel = seit == 0 ? punkt + quer * 0.96f : platz;
                        if (!Sicher(platz) || !Sicher(ziel) || !ZugangFrei(platz, punkt)) continue;
                        var p = frei.Where(p => gruppe.All(g => g.Person != p))
                            .OrderBy(p => Flach(p.Knoten.Position).DistanceSquaredTo(platz))
                            .FirstOrDefault(p => Flach(p.Knoten.Position - platz).Length() <= 22 &&
                                ZugangFrei(Flach(p.Knoten.Position), platz));
                        if (p == null) continue;
                        gruppe.Add((p, platz, ziel, j, gruppe.Count - vorher));
                        if (gruppe.Count - vorher == 3) break;
                    }
                    if (gruppe.Count - vorher < 2) gruppe.RemoveRange(vorher, gruppe.Count - vorher);
                }
                if (gruppe.Count < 3 || gruppe.All(g => g.Ziel == g.Platz)) continue;
                var start = -(float)a.Aufbau + gruppe.Max(g => Flach(g.Person.Knoten.Position - g.Platz).Length()) / GehenTempo + 0.65f;
                einsetzen(new Nebenrolle { Wache = true, Hin = [links, rechts], Zurueck = [rechts, links],
                    Start = start, Periode = halbzeit * 2, Ziel = quer }, false);
                foreach (var (p, platz, ziel, seiteNr, rang) in gruppe)
                {
                    p.Eingezogen = true;
                    if (p.Figur?.Finger is { } finger) finger.AnKette = true;
                    var von = Flach(p.Knoten.Position);
                    var meter = von.DistanceTo(platz);
                    var r = new Nebenrolle { Hin = [platz, ziel], Zurueck = [platz, von],
                        HinwegMeter = meter, Eintreffen = -(float)a.Aufbau + meter / GehenTempo,
                        Start = start + seiteNr * halbzeit + rang * 1.27f, Periode = halbzeit * 2, Zeigt = rang == 1 };
                    leute.Add(new Helfer { Knoten = p.Knoten, Figur = p.Figur!, Passant = p, Platz = platz,
                        Anmarsch = [von, platz], Nebenrolle = r, Neigung = Streuung(p.Nummer, a.Plan.Start) });
                    if (k.Probe != null) GD.Print($"[umfeld] Gruppe {seiteNr + 1}, {platz} bis {ziel}, Abstand {ziel.DistanceTo(k.Haus):0.0} m");
                }
                return;
            }
        }
    }

    private void StreifeUndZuschauer(Loeschkette k, Helfer h, Nebenrolle r, float t)
    {
        var p = r.Hin[0];
        var weg = r.Hin[1] - p;
        var u = Mathf.PosMod(t - r.Start, r.Periode);
        if (r.Wache)
        {
            // Bis die Zuschauer eintreffen, an der ersten Station warten.
            if (t < r.Start)
            {
                Stellen(h, p, r.Ziel);
                return;
            }
            var zurueck = u >= r.Periode / 2;
            if (zurueck) u -= r.Periode / 2;
            var schritt = Mathf.Min(1, u * GehenTempo / weg.Length());
            var blick = schritt < 1 ? (zurueck ? -weg : weg) : r.Ziel;
            if (schritt < 1) h.Gang = "Gehen";
            Stellen(h, p + weg * (zurueck ? 1 - schritt : schritt), blick);
            return;
        }
        if (t < r.Eintreffen || t >= k.Ablauf.Ende)
        {
            var ab = t >= k.Ablauf.Ende;
            var rest = ab ? t - (float)k.Ablauf.Ende : r.Eintreffen - t;
            var anteil = Mathf.Clamp(rest * GehenTempo / Mathf.Max(0.01f, r.HinwegMeter), 0, 1);
            if (anteil < 1) h.Gang = "Gehen";
            Stellen(h, p.Lerp(r.Zurueck[1], anteil), (r.Zurueck[1] - p) * (ab ? 1 : -1));
            return;
        }
        // Der Neugierige geht auf die Absperrung zu. Die Wache ist nach
        // 2,4 Sekunden dort. Auf ihr Zeichen kehrt er zur Gruppe zurück.
        var schrittVor = t < r.Start ? 0 : Mathf.Clamp(u - 1.46f, 0, 1) - Mathf.Clamp(u - 3.55f, 0, 1);
        p += weg * schrittVor;
        var schauen = Flach(k.Haus - p).Normalized().Rotated(Vector3.Up, 0.21f * Mathf.Sin(u * 1.27f));
        if (!weg.IsZeroApprox() && schrittVor > 0)
        {
            if (schrittVor < 1) h.Gang = "Gehen";
            schauen = u < 3.55f ? weg : -weg;
        }
        Stellen(h, p, schauen);
    }

    private void NebenfigurStellen(Loeschkette k, Helfer h, Nebenrolle r, double t, double dt)
    {
        h.Links = h.Rechts = null;
        h.Eimer.Erste = h.Eimer.Zweite = null;
        h.Eimer.Fest = 0;
        h.Greift = false;
        h.Pose = default;
        h.Gang = "Stehen";
        h.AmOrt = true;
        h.Lauftempo = r.Tempo;
        var zeit = (float)(Math.Min(t, k.Ablauf.Ende) - r.Start);
        var nr = Mathf.FloorToInt(zeit / r.Periode);
        var u = zeit - nr * r.Periode;
        var p = r.Hin[0];
        if (r.Schwall == null)
        {
            StreifeUndZuschauer(k, h, r, (float)t);
            return;
        }

        const float fuellen = EinzelFuellen, werfen = 1.65f;
        var voll = r.HinwegMeter / r.Tempo;
        var leer = r.RueckwegMeter / (r.Tempo + 0.32f);
        var ausguss = fuellen + voll;
        var rueck = ausguss + werfen;
        r.SeitWurf = nr < 0 ? -1 : u - ausguss - werfen * 0.60f;
        if (nr < 0 || u >= rueck)
        {
            // Der erste Weg zum Brunnen beginnt auf derselben freien Spur.
            var anteil = nr < 0 ? Mathf.Clamp(-zeit / leer, 0, r.Anlauf) : 1 - Mathf.Clamp((u - rueck) / leer, 0, 1);
            // Bei langer Wartezeit den Brunnen für den anderen Läufer freihalten.
            if (nr >= 0 && r.Periode - rueck > leer + 2)
                anteil = Mathf.Max(anteil, Mathf.Min(1.45f / r.RueckwegMeter, (r.Periode - u) / leer));
            Laufen(r.Zurueck, r.RueckwegMeter, anteil, -1);
            if (nr < 0 && anteil >= r.Anlauf || nr >= 0 && u >= rueck + leer && r.Periode - u > 1.45f / (r.Tempo + 0.32f))
            {
                h.Gang = "Stehen";
                h.AmOrt = true;
            }
            h.Lauftempo += 0.32f;
            if (anteil == 0) Stellen(h, p, k.Rand - p);
            h.Pose = new(Rueckweg, 1 - anteil, 0);
        }
        else if (u < fuellen)
        {
            Stellen(h, p, k.Rand - p);
            h.Pose = new(Fuellen, u / fuellen, nr);
        }
        else if (u < ausguss)
        {
            Laufen(r.Hin, r.HinwegMeter, (u - fuellen) / voll, 1);
            h.Pose = new(Hinweg, (u - fuellen) / voll, nr);
        }
        else
        {
            Stellen(h, r.Hin[^1], k.Ziel - r.Hin[^1]);
            h.Pose = new(Schuetten, (u - ausguss) / werfen, nr);
        }
        if (t >= k.Ablauf.Ende) { h.Pose = default; h.Gang = "Stehen"; return; }
        // Beim Wenden folgt der Bügel dem Körper. Die gemeinsame Glättung
        // der Kette würde hier sonst nur die Figur nachziehen.
        if (h.LetzterBlick is { } alt)
            h.Knoten.Basis = alt.Slerp(h.Knoten.Basis, 1 - Mathf.Exp(-15 * (float)dt));
        h.LetzterBlick = h.Knoten.Basis.Orthonormalized(); // sonst sammeln sich Rundungsfehler, bis Slerp die Drehung ablehnt
        Einzelgriff(k, h);

        void Laufen(Vector3[] weg, float laenge, float anteil, int richtung)
        {
            Vector3 Bei(float x) => Gassennetz.PunktAuf(weg, Mathf.Clamp(x, 0, 1), laenge);
            var v = Bei(anteil + 0.25f / laenge) - Bei(anteil - 0.25f / laenge);
            Stellen(h, Bei(anteil), v * richtung);
            h.AmOrt = anteil is 0 or 1;
            if (!h.AmOrt) h.Gang = "Eilen";
        }
    }

    private void Einzelgriff(Loeschkette k, Helfer h)
    {
        var u = (float)h.Pose.Anteil;
        var e = h.Eimer;
        e.Blick = h.Knoten.Basis;
        e.Griff = Tragegriff(h);
        e.Kippen = 0;
        e.Wasser = h.Pose.Art == Hinweg ? 1 : 0;
        float S(float a, float b) => Mathf.SmoothStep(a, b, u);
        var stuetze = 0f;
        if (h.Pose.Art == Fuellen)
        {
            if (k.Winde is { } winde)
            {
                var nehmen = S(0.57f, 0.95f);
                e.Griff = winde.Angebot(true).Lerp(e.Griff, nehmen);
                e.Blick = winde.Buegel.Slerp(e.Blick, nehmen);
                e.Wasser = 1;
                h.Rechts = new(e, e.Blick.X * (0.07f - 0.14f * S(0.57f, 0.75f)));
                h.Links = new(e, e.Blick.X * 0.07f, S(0.75f, 0.90f));
                return;
            }
            var ziel = Schoepfen(k, u, out e.Wasser);
            e.Griff = e.Griff.Lerp(ziel, S(0, 0.31f) - S(0.74f, 1));
        }
        if (h.Pose.Art == Schuetten)
        {
            var vor = Flach(k.Ziel - h.Knoten.Position).Normalized();
            var hoch = h.Knoten.Position + vor * 0.46f + Vector3.Up * (h.Hoehe + 0.28f);
            stuetze = S(0.08f, 0.45f) - S(0.76f, 0.99f);
            e.Griff = e.Griff.Lerp(hoch, stuetze);
            e.Kippen = 1.94f * (S(0.51f, 0.69f) - S(0.76f, 0.97f));
            e.Wasser = 1 - S(0.60f, 0.72f);
        }
        var griff = e.Blick.X * 0.07f;
        var boden = -Vector3.Up * 0.15f - (e.Blick * new Basis(Vector3.Right, e.Kippen)).Y * 0.28f;
        h.Rechts = new(e, -griff);
        h.Links = new(e, griff.Lerp(boden, stuetze), 1, stuetze);
    }

    private void Einzelwurf(Loeschkette k, Helfer h, Nebenrolle r, Wasserspritzer strahl, bool heiss)
    {
        var seit = r.SeitWurf;
        var fliegt = heiss && seit is >= 0 and < 2 && k.LetzteZeit < k.Ablauf.Ende;
        strahl.Visible = fliegt && (!k.Fern || _kamera.Size < 100);
        if (!fliegt) return;
        var nr = Mathf.FloorToInt(((float)k.LetzteZeit - r.Start) / r.Periode);
        if (nr != r.Wurf)
        {
            r.Wurf = nr;
            r.Ursprung = h.Pose.Art == Schuetten && seit < 0.24f
                ? h.Eimer.Griff - Vector3.Up * 0.23f + h.Eimer.Blick.Z * 0.11f
                : AufFuss(r.Hin[^1]) + Vector3.Up * h.Hoehe + Flach(k.Ziel - r.Hin[^1]).Normalized() * 0.57f;
            r.Ziel = k.Ziel;
            strahl.Flugbahn(r.Ursprung, r.Ziel);
        }
        Wasserflug(k, strahl, r.Ursprung, r.Ziel, seit);
    }

    private static void Gaffen(Helfer h, Skeleton3D sk, Nebenrolle r, float t)
    {
        var u = Mathf.PosMod(t - r.Start, r.Periode);
        var heben = Mathf.SmoothStep(1.48f, 1.90f, u) - Mathf.SmoothStep(2.53f, 3.02f, u);
        void Drehen(string name, Vector3 achse, float winkel)
        {
            int j = sk.FindBone(name);
            if (j < 0) return;
            var eltern = (sk.GlobalBasis * sk.GetBoneGlobalPose(sk.GetBoneParent(j)).Basis).Orthonormalized();
            var lokal = eltern.Inverse() * (h.Knoten.GlobalBasis * achse).Normalized();
            sk.SetBonePoseRotation(j, (new Quaternion(lokal.Normalized(), winkel) * sk.GetBonePoseRotation(j)).Normalized());
        }
        if (r.Wache)
        {
            if (t < r.Start) return;
            u %= r.Periode / 2;
            var halt = Mathf.SmoothStep(2.42f, 2.85f, u) - Mathf.SmoothStep(4.21f, 4.84f, u);
            Drehen("RightUpperArm", Vector3.Right, -1.61f * halt);
            Drehen("RightLowerArm", Vector3.Right, -0.65f * halt);
            Drehen("LeftUpperArm", Vector3.Back, -1.18f * halt);
            Drehen("Head", Vector3.Up, 0.36f * Mathf.Sin(u * 3));
            return;
        }
        Drehen("Head", Vector3.Up, 0.48f * Mathf.Sin(u * 2.8f) * (1 - heben));
        Drehen("Head", Vector3.Right, -0.27f);
        if (r.Zeigt) Drehen("RightUpperArm", Vector3.Right, -1.72f * heben);
        else Drehen("LeftLowerArm", Vector3.Right, -1.13f * heben);
    }
}
