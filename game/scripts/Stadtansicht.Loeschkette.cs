using Godot;
using System.Diagnostics;
using Reichsgilde.Core;
using Reichsgilde.Core.Gefahren;
using Reichsgilde.Core.Kartenwerkstatt;
using static Reichsgilde.Loeschablauf.Arbeit;

namespace Reichsgilde;

public partial class Stadtansicht
{
    private sealed class Helfer
    {
        public required Node3D Knoten;
        public required Figur Figur;
        public Passant? Passant;
        public required Vector3 Platz;
        public required Vector3[] Anmarsch;
        public Vector3[]? Uferweg;
        public Vector3? Wasserrand;
        public float Uferlaenge;
        public float Laenge, Los, Tempo, Hoehe, Traegermeter;
        public Vector3 Blick, Rueckstart;
        public bool AmOrt, Fort;
        public Loeschablauf.Pose Pose;
        public readonly Eimerhaltung Eimer = new();
        public Handziel? Links, Rechts;
        public bool Greift;
        public int? Wirbel;
        public Kettenknie? Knie;
        public Kettenarm? ArmLinks, ArmRechts;
    }

    private sealed class Loeschkette
    {
        public required Loeschablauf Ablauf;
        public required Node3D Wurzel;
        public required Helfer[] Leute;
        public required Vector3[] Weg;
        public Vector3[]? Wachweg;
        public required Vector3 Haus;
        public required string Brandkennung;
        public required Eimergruppe Eimer;
        public required Wasserspritzer Schwall;
        public Griffprobe? Probe;
        public readonly List<double>? Griffzeiten = ProbeAktiv && Wasserarten.Startoption("messung") != null ? new() : null;
        public MeshInstance3D? Brunnen;
        public Vector3 Quelle, Rand, Ziel;
        public float Weglaenge;
        public double LetzteZeit = double.NaN;
        public Loeschphase Phase;
        public long Minute;
        public int ErsterSchwall;
        public int Abwurf = -1;
        public Vector3 Abwurfort, Aufschlag;
        public bool Fern;
        public int ZielFuerSchwall = -1;
    }

    private static Vector3 Stadtpunkt(Kartenort p) => new((float)p.X, 0, (float)p.Z);
    private static Vector3 Flach(Vector3 v) => new(v.X, 0, v.Z);
    private static Basis Blickbasis(Vector3 v) => new(Vector3.Up, Mathf.Atan2(v.X, v.Z));

    private Loeschkette? LoeschketteBeginnen(Blitzeinschlag e, Eimerkette plan, EimerketteDaten daten,
        bool frisch, long jetzt, double minute)
    {
        if (plan.Plaetze.Count == 0 || plan.Weg.Count == 0 || Wasserarten.Startoption("eimerkette") == "0") return null;
        var a = new Loeschablauf(plan, daten);
        var wurzel = new Node3D { Name = $"Loeschkette_{plan.Start}" };
        AddChild(wurzel);
        var spritzer = new Wasserspritzer { Name = "Schwall", Visible = false };
        wurzel.AddChild(spritzer);
        var weg = a.Laufweg.Select(Stadtpunkt).ToArray();
        var k = new Loeschkette
        {
            Ablauf = a, Wurzel = wurzel, Leute = new Helfer[a.Anzahl], Weg = weg, Weglaenge = Gassennetz.Laenge(weg),
            Haus = _karte?.GebaeudeMit(plan.BrandId)?.Gartenhuette is { } huette
                ? new((float)huette.X, 0, (float)huette.Z) : new((float)e.Ziel.X, 0, (float)e.Ziel.Z),
            Quelle = AufFuss(weg[0]),
            Brandkennung = e.Ziel.Betrieb?.Name ?? (e.Ziel.Bewohner is { } haus ? WohnhausKennung(haus) : "blitz:" + plan.BrandId),
            Eimer = new Eimergruppe(this, wurzel, a.Anzahl + a.Vorrat + 2), Schwall = spritzer, Minute = jetzt, Phase = plan.Phase,
            ErsterSchwall = frisch ? 0 : Math.Max(0, a.LetzterSchwall(a.Sekunden(minute)) + 1)
        };
        WasserstelleFinden(k);
        // Im laufenden Spiel nur geeignete Fußgänger aus der Nähe. Nach Laden niemanden
        // von der Straße an einen bereits besetzten Platz versetzen.
        var frei = plan.Hilfe == null && frisch ? _passanten.Values.Where(p => !p.Eingezogen && !p.Traegt && !p.Gebeugt &&
            p.Figur is { Probe: true, Bewegung: "Gehen" or "Stehen" or "Eilen", ProbeBettler: false } f &&
            p.Licht is not { An: true } && IsInstanceValid(p.Knoten) && p.Knoten.IsVisibleInTree() &&
            _probeTrachten.TryGetValue(f, out var tracht) && !tracht.Zubehoer.Contains("stab")).ToList() : new List<Passant>();

        foreach (var i in a.Besetzung())
        {
            var punkt = Stadtpunkt(a.Reihenpunkt(i));
            if (!StandFrei(punkt)) punkt = Stadtpunkt(a.Platz(i));
            var platz = AufFuss(punkt);
            var ufer = UferStellen(k, i, platz);
            if (ufer != null) platz = ufer.Stand;
            var h = HelferEinsetzen(k, i, platz, frei);
            if (h is null) { LoeschketteEntfernen(k); return null; }
            if (ufer != null)
            {
                h.Wasserrand = ufer.Rand;
                h.Uferweg = ufer.Weg;
                h.Uferlaenge = Gassennetz.Laenge(ufer.Weg);
            }
            k.Leute[i] = h;
            h.Blick = Flach(k.Haus - platz).Normalized();
        }
        for (int i = 0; a.Reihe > 1 && i < a.Fest; i++)
        {
            var h = k.Leute[i];
            h.Blick = Flach(k.Leute[a.Fest - 1 - i].Platz - h.Platz).Normalized();
        }
        var stand = k.Leute[a.Schuetter].Platz;
        var normal = Flach(k.Haus - stand).Normalized();
        k.Ziel = stand + normal * (float)daten.Schuettabstand + Vector3.Up * (k.Leute[a.Schuetter].Hoehe + 0.8f);
        var mitte = (k.Leute[0].Platz + stand) / 2;
        var probe = Wasserarten.Startoption("eimerkette");
        if (probe is "1" or "haus" or "wasser" || Wasserarten.Startoption("kettenblick") == "1")
        {
            k.Probe = new Griffprobe();
            var fokus = probe switch { "haus" => stand, "wasser" => k.Quelle, _ => mitte };
            KameraSetzen(fokus.X, fokus.Z, probe is "haus" or "wasser" ? 25 : Mathf.Clamp(stand.DistanceTo(mitte) * 2 + 12, 25, 50));
        }
        GD.Print($"[blitz] Kette {plan.BrandId}@{plan.Start} {plan.Phase}, {plan.Quelle.Art} {plan.Quelle.Kennung} {k.Quelle}, " +
            $"Kopf {k.Leute[0].Platz}, Schütter {stand}, {a.Fest} feste Helfer + {plan.Traeger} Träger, " +
            $"{k.Leute.Count(h => h.Passant != null)} Passanten, Nachschub alle {plan.LieferabstandSekunden:0.00} s");
        return k;
    }

    // Kurzer, freier Anschluss an eine Gasse. Keine neuen Netzknoten. Bei fehlendem
    // Zugang über den bereits geprüften Abschnitt der Doppelreihe anlaufen.
    private bool ZugangFrei(Vector3 von, Vector3 nach)
    {
        var n = Math.Max(1, (int)Math.Ceiling(Flach(nach - von).Length() / 0.3f));
        for (int i = 1; i < n; i++)
        {
            var p = von.Lerp(nach, i / (float)n);
            if (_begehbar?.Abstand(p.X, p.Z) < Begehbarkeit.Koerper ||
                PlatzBei(p)?.Flaeche?.Abstand(p.X, p.Z) < Begehbarkeit.Koerper ||
                _karte?.Gelaendeform.Wasser.IstWasser(p.X, p.Z) == true) return false;
        }
        return true;
    }

    private Helfer? HelferEinsetzen(Loeschkette k, int i, Vector3 platz, List<Passant> frei)
    {
        var a = k.Ablauf;
        var voll = a.AmPlatz(i, -a.Aufbau).MitEimer;
        var tempo = voll ? (float)a.Daten.TempoVoll : EilenTempo;
        var ziel = Flach(platz);
        var frist = (float)a.Aufbau - 0.6f;
        if (i >= a.Fest) frist += (float)Math.Min(0, a.StartTraeger(i - a.Fest));
        var budget = Math.Clamp(tempo * frist, 1, 90);
        // Ankunftszeit über freie Verbindung oder Gassen vergleichen. Begrenzte
        // Kandidatenzahl, kein Pfadbau im Bildertakt.
        Passant? p = null;
        Vector3[]? zugang = null;
        var beste = budget;
        foreach (var (person, abstand) in frei.Select(p => (P: p, D: Flach(p.Knoten.Position).DistanceTo(ziel)))
            .Where(x => x.D >= 12 && x.D <= budget).OrderBy(x => x.D).ThenBy(x => x.P.Nummer).Take(4))
        {
            if (abstand > beste) break;
            var von = Flach(person.Knoten.Position);
            if (ZugangFrei(von, ziel))
            {
                p = person;
                zugang = [von, ziel];
                break;
            }
            if (_netz.Knoten.Count == 0) continue;
            var start = NaechsterKnoten(von);
            var ende = NaechsterKnoten(ziel);
            if (start < 0 || ende < 0) continue;
            var gassen = _netz.Pfad(start, ende);
            if (gassen.Length == 0) continue;
            Vector3[] weg = [von, .. gassen, ziel];
            var umweg = Gassennetz.Laenge(weg);
            if (umweg >= beste || !ZugangFrei(von, gassen[0]) || !ZugangFrei(gassen[^1], ziel)) continue;
            (p, zugang, beste) = (person, weg, umweg);
        }
        Node3D knoten;
        Figur? figur;
        Vector3[] pfad;
        if (p != null)
        {
            frei.Remove(p);
            p.Eingezogen = true;
            knoten = p.Knoten;
            figur = p.Figur;
            pfad = zugang!;
        }
        else
        {
            knoten = new Node3D { Name = $"Helfer_{i}" };
            k.Wurzel.AddChild(knoten);
            var volk = (i % 9) switch { 2 => Volk.Zwerg, 4 => Volk.Elb, 6 => Volk.Halbling, _ => Volk.Mensch };
            var rezept = HelferRezept(a.Plan, i) ?? FigurenBaukasten.Statist($"Kette:{a.Plan.BrandId}:{a.Plan.Start}:{i}", volk, i % 3 == 1);
            figur = BaukastenProbeEinsetzen(knoten, rezept, innen: false);
            _probeErbgut.Remove((rezept.Volk, rezept.Nummer));
            pfad = a.Plan.Hilfe is { } hilfe ? ZugangZumPlatz(hilfe.Helfer[i], ziel) : Anmarsch(k, i, ziel, budget);
        }
        if (figur is null) return null;
        // Auch beim Zurückzoomen von 50 auf genau 25 den Fingergriff zeigen.
        if (figur.Finger is { } finger) finger.AnKette = true;
        var laenge = Gassennetz.Laenge(pfad);
        var ruf = a.Plan.Hilfe?.Helfer[i];
        float los;
        if (ruf != null)
        {
            los = (float)ruf.Abmarsch;
            if (laenge > 0 && ruf.Ankunft > ruf.Abmarsch)
                tempo = laenge / (float)(ruf.Ankunft - ruf.Abmarsch);
        }
        else
        {
            var spaetestens = Mathf.Max(0, frist - laenge / tempo);
            los = i <= a.Schuetter && a.Schuetter - i < 3 ? 0 : spaetestens * ((i * 13 + 5) % 29 / 29f);
        }
        return new Helfer
        {
            Knoten = knoten, Figur = figur, Platz = platz, Anmarsch = pfad, Passant = p,
            Laenge = laenge, Tempo = tempo, Hoehe = Mathf.Clamp(figur.Kniehoehe * 2.25f, 0.76f, 1.36f),
            Los = los
        };
    }

    private Vector3[] Anmarsch(Loeschkette k, int i, Vector3 ziel, float budget)
    {
        var a = k.Ablauf;
        var knoten = _netz.Knoten.Where(p => Flach(p - ziel).Length() is > 3 and < 90 && Flach(p - ziel).Length() <= budget)
            .OrderBy(p => Mathf.Abs(Flach(p - ziel).Length() - budget * 0.7f)).Take(12)
            .Where(p => ZugangFrei(p, ziel)).Take(4).ToArray();
        if (knoten.Length > 0) return [Flach(knoten[i % knoten.Length]), ziel];
        for (int j = 0; j < 20; j++)
        {
            var v = new Vector3(0, 0, budget * (0.85f - j * 0.04f)).Rotated(Vector3.Up, (i + j) * 2.4f);
            if (ZugangFrei(ziel + v, ziel)) return [ziel + v, ziel];
        }
        var nachbar = i < a.Fest && a.Reihe > 1 ? a.Fest - 1 - i : 0;
        return [Stadtpunkt(a.Platz(nachbar)), ziel];
    }

    private void LoeschketteAktualisieren(Loeschkette k, double minute)
    {
        var a = k.Ablauf;
        var t = a.Sekunden(minute);
        var dt = double.IsNaN(k.LetzteZeit) ? 0 : Math.Max(0, t - k.LetzteZeit);
        k.LetzteZeit = t;
        k.Fern = Loeschablauf.Fern(_kamera.Size, _ego != null);
        k.Eimer.Beginn(k.Fern);
        var abbau = k.Phase == Loeschphase.Abbau;
        for (int i = 0; i < k.Leute.Length; i++)
        {
            var h = k.Leute[i];
            if (!IsInstanceValid(h.Knoten) || h.Knoten.IsQueuedForDeletion())
            {
                // Ein weggezogener Einwohner lässt keine Lücke zwischen zwei Händen zurück.
                var ersatz = HelferEinsetzen(k, i, h.Platz, new());
                if (ersatz == null) continue;
                ersatz.Blick = h.Blick;
                (ersatz.Uferweg, ersatz.Uferlaenge, ersatz.Wasserrand) = (h.Uferweg, h.Uferlaenge, h.Wasserrand);
                k.Leute[i] = h = ersatz;
            }
            h.Links = h.Rechts = null;
            h.Greift = false;
            h.Eimer.Erste = h.Eimer.Zweite = null;
            h.Eimer.Lippe = null;
            h.Pose = a.AmPlatz(i, t);
            h.AmOrt = true;
            var zeit = t + a.Aufbau - h.Los;
            if (a.Plan.Hilfe != null)
            {
                h.Knoten.Visible = zeit >= 0;
                if (!h.Knoten.Visible)
                {
                    h.AmOrt = false;
                    h.Pose = default;
                    continue;
                }
            }
            var aufbruch = a.Ende + (i == a.Schuetter ? 0.8 * a.Schritt : 0.18 + i % 6 * 0.09);
            var fertig = abbau && t >= aufbruch;
            if (fertig)
            {
                if (!h.Fort)
                {
                    // Auch direkt nach Laden in der Glut vom letzten Arbeitsort losgehen.
                    if (i >= a.Fest) TraegerStellen(k, i, h, a.Ende);
                    else Stellen(h, h.Platz, h.Blick);
                    h.Rueckstart = h.Knoten.Position;
                    h.Fort = true;
                }
                var u = (float)Math.Clamp((t - aufbruch) / a.Abbau, 0, 1);
                var zurQuelle = i >= a.Fest && k.Weglaenge > 0.01f && Flach(h.Rueckstart - k.Quelle).Length() > 0.5f;
                var pfad = zurQuelle ? h.Uferweg ?? k.Weg : h.Anmarsch;
                var laenge = zurQuelle ? h.Uferweg != null ? h.Uferlaenge : k.Weglaenge : h.Laenge;
                var von = zurQuelle ? h.Traegermeter : h.Laenge;
                var meter = von - u * (float)a.Abbau * GehenTempo;
                var ort = Gassennetz.PunktAuf(pfad, meter / Mathf.Max(0.01f, laenge), laenge);
                var weiter = Gassennetz.PunktAuf(pfad, (meter - 0.3f) / Mathf.Max(0.01f, laenge), laenge);
                Stellen(h, ort, weiter - ort);
                h.AmOrt = false;
            }
            else if (!abbau && zeit * h.Tempo < h.Laenge)
            {
                var u = (float)Math.Max(0, zeit * h.Tempo / h.Laenge);
                var ort = Gassennetz.PunktAuf(h.Anmarsch, u, h.Laenge);
                var weiter = Gassennetz.PunktAuf(h.Anmarsch, u + 0.3f / h.Laenge, h.Laenge);
                Stellen(h, ort, weiter - ort);
                h.AmOrt = false;
            }
            else if (i >= a.Fest) TraegerStellen(k, i, h, t);
            else Stellen(h, h.Platz, h.Blick);
        }
        var wurf = EimerVorbereiten(k, t);
        var aktiv = false;
        foreach (var h in k.Leute)
        {
            if (!IsInstanceValid(h.Knoten) || !h.Knoten.Visible || !ImBild(h.Knoten.Position, 2)) continue;
            var f = h.Figur;
            var vat = k.Fern && _probeVat && ProbeArtGebacken(f.ProbeArt);
            f.ProbeNah = !vat;
            if (f.Modell.Visible == vat) f.Modell.Visible = !vat;
            var halt = k.Fern && h.AmOrt && h.Pose.Art is Reichen or Rueckgabe or Schuetten or Fuellen;
            var gang = halt ? "Tragen" : h.Fort ? "Gehen" : !h.AmOrt && t + a.Aufbau <= h.Los ? "Stehen" :
                !h.AmOrt ? h.Pose.MitEimer ? "Tragen" : "Eilen" :
                h.Pose.Art == Tragen ? "Tragen" : h.Pose.Art == Rueckweg ? "Eilen" : "Stehen";
            BewegungSetzen(f, gang, 1 / f.Beinfaktor);
            if (f.Werkzeuge.TryGetValue("Last", out var last) && last.Visible) last.Visible = false;
            // In der VAT eine Haltepose aus dem gebackenen Tragegang ohne Kiste.
            // Die Drehung zum Griff folgt weiter der Übergabe, die Füße stehen.
            if (halt) f.Phase = f.Dauer * 0.25;
            FigurBewegen(f, halt ? 0 : dt);
            h.Greift = !k.Fern && (h.Links.HasValue || h.Rechts.HasValue);
            aktiv |= h.Greift;
        }
        var start = k.Griffzeiten != null ? Stopwatch.GetTimestamp() : 0;
        if (aktiv)
        {
            var stadt = GlobalTransform.AffineInverse();
            foreach (var h in k.Leute)
                if (h.Greift) Kettengriff(h, stadt);
            foreach (var h in k.Leute)
                if (h.Eimer.Erste != null) h.Eimer.Anpassen(k);
        }
        k.Griffzeiten?.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
        foreach (var h in k.Leute)
            if (h.Pose.MitEimer && IsInstanceValid(h.Knoten)) h.Eimer.Zeichnen(k);
        SchwallZeigen(k, t, wurf.Richtung, wurf.Heiss);
        k.Probe?.Melden(a.Plan.BrandId, t);
        k.Eimer.Ende();
    }

    private void Stellen(Helfer h, Vector3 ort, Vector3 blick)
    {
        h.Knoten.Position = AufFuss(Flach(ort));
        if (Flach(blick).LengthSquared() > 1e-6f) h.Knoten.Basis = Blickbasis(blick);
    }

    private void TraegerStellen(Loeschkette k, int i, Helfer h, double t)
    {
        var u = (float)h.Pose.Anteil;
        var start = k.Ablauf.StartTraeger(i - k.Ablauf.Fest);
        var vor = h.Pose.Art switch { Tragen => u, Rueckweg => 1 - u, Warten when t >= start => 1, _ => 0 };
        var pfad = h.Uferweg ?? k.Weg;
        var laenge = h.Uferweg != null ? h.Uferlaenge : k.Weglaenge;
        var ende = Mathf.Max(0, laenge - (k.Ablauf.Reihe == 1 ? 0.83f : 0.44f));
        var s = h.Traegermeter = vor * ende;
        Vector3 Bei(float meter) => Gassennetz.PunktAuf(pfad, meter / Mathf.Max(0.001f, laenge), laenge);
        var richtung = (Bei(s + 0.2f) - Bei(s - 0.2f)).Normalized();
        var seite = new Vector3(richtung.Z, 0, -richtung.X);
        var ort = Bei(s);
        var spur = h.Pose.Art == Rueckweg ? -1 : 1;
        var versetzt = ort + seite * (spur * 0.25f * Mathf.Sin(vor * Mathf.Pi));
        if (_begehbar?.Zunah(versetzt.X, versetzt.Z) != true && _karte?.Gelaendeform.Wasser.IstWasser(versetzt.X, versetzt.Z) != true) ort = versetzt;
        if (h.Uferweg == null && h.Pose.Art == Warten && vor == 0 && i > k.Ablauf.Fest)
        {
            var noch = start - t;
            ort += richtung * Math.Min(1, (float)noch) * (0.65f * (i - k.Ablauf.Fest));
        }
        var blick = richtung * spur;
        if (s < 0.6f)
        {
            var quelle = Flach((h.Wasserrand ?? k.Rand) - h.Platz).Normalized();
            var wenden = Mathf.SmoothStep(0, Mathf.Clamp(ende, 0.001f, 0.6f), s);
            blick = quelle.Rotated(Vector3.Up, quelle.SignedAngleTo(blick, Vector3.Up) * wenden);
        }
        Stellen(h, ort, blick);
    }

    private void LoeschketteEntfernen(Loeschkette k)
    {
        foreach (var h in k.Leute)
        {
            if (h == null) continue;
            if (h.Figur.Finger is { } finger) finger.AnKette = false;
            if (h.Passant is { } p)
            {
                p.Eingezogen = false;
                h.Figur.ProbeNah = false;
                h.Figur.Neu = true;
                if (IsInstanceValid(h.Figur.Modell)) h.Figur.Modell.Visible = !(_probeVat && ProbeArtGebacken(h.Figur.ProbeArt));
            }
            else _probeTrachten.Remove(h.Figur);
        }
        if (k.Ablauf.Plan.Hilfe is { } hilfe)
            foreach (var h in hilfe.Helfer)
                if (h.Art == Helferart.Nachbar) _brandnachbarn.Remove(h.Nummer);
        if (IsInstanceValid(k.Wurzel)) k.Wurzel.QueueFree();
        GD.Print($"[blitz] Löschkette an {k.Ablauf.Plan.BrandId} aufgelöst");
    }
}
