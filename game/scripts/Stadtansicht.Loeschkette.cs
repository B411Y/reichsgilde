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
        public float Laenge, Los, Tempo, Hoehe, Traegermeter;
        public Vector3 Blick, Rueckstart, Annahme;
        public Transform3D FussLinks, FussRechts;
        public bool AmOrt, Fort;
        public Nebenrolle? Nebenrolle;
        public string? Gang;
        public Loeschablauf.Pose Pose;
        public readonly Eimerhaltung Eimer = new();
        public Handziel? Links, Rechts;
        public bool Greift;
        public int? Wirbel;
        public uint Neigung;
        public float Lauftempo;
        /// <summary>Gezeigter Versatz zum Abstandhalten (Kettenabstand.Folgen), bleibt von Bild zu Bild.</summary>
        public (float Dx, float Dz) Abstand;
        public bool Schritt => (Neigung & 8) != 0;
        public float Schwung => (Neigung % 19) / 18f;
        public float Stand, Aufmerksamkeit, Kopfwendung, Blickkontakt, Anbieten;
        public Basis? LetzterBlick;
        public Transform3D[]? Vorpose;
        public double Wechsel;
        public Kettenknie? Knie;
        public Kettenarm? ArmLinks, ArmRechts, Kurbelarm;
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
        public Helfer? Knecht;
        public MeshInstance3D? Haken;
        public Brunnenlage? Winde;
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
            Quelle = AufFuss(Stadtpunkt(plan.Quelle.Ort)),
            Brandkennung = e.Ziel.Betrieb?.Name ?? (e.Ziel.Bewohner is { } haus ? WohnhausKennung(haus) : "blitz:" + plan.BrandId),
            Eimer = new Eimergruppe(this, wurzel, a.Anzahl + 3 + a.Stellplaetze), Schwall = spritzer, Minute = jetzt, Phase = plan.Phase,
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
            var platz = Kettenplatz(k, i);
            var h = HelferEinsetzen(k, i, platz, frei);
            if (h is null) { LoeschketteEntfernen(k); return null; }
            k.Leute[i] = h;
            h.Blick = Flach(k.Haus - platz).Normalized();
        }
        for (int i = 0; a.Reihe > 1 && i < a.Fest; i++)
        {
            var h = k.Leute[i];
            var entlang = k.Leute[Math.Min(a.Schuetter, i + 1)].Platz - k.Leute[Math.Max(0, i - 1)].Platz;
            h.Blick = Flach(entlang).Cross(Vector3.Up).Normalized();
            h.Annahme = h.Platz;
            if (i == 0) continue;
            var geber = k.Leute[i - 1];
            var strecke = Flach(h.Platz - geber.Platz);
            var abstand = Mathf.Clamp((h.Hoehe + geber.Hoehe) * 0.46f, 0.80f, 1.04f);
            h.Annahme = AufFuss(Flach(geber.Platz) + strecke.LimitLength(abstand));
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
        if (k.Probe != null)
            for (int i = 1; i < a.Fest; i++)
                GD.Print($"[abholen] {i} Platz {k.Leute[i].Platz}, Griff {k.Leute[i].Annahme}, Weg {k.Leute[i].Platz.DistanceTo(k.Leute[i].Annahme):0.00} m");
        UmstehendeEinsetzen(k);
        BrunnenknechtEinsetzen(k);
        GD.Print($"[blitz] Kette {plan.BrandId}@{plan.Start} {plan.Phase}, {plan.Quelle.Art} {plan.Quelle.Kennung} {k.Quelle}, " +
            $"Kopf {k.Leute[0].Platz}, Schütter {stand}, {a.Fest} feste Helfer + {plan.Traeger} Leergutläufer, " +
            $"{k.Leute.Count(h => h.Passant != null)} Passanten, Nachschub alle {plan.LieferabstandSekunden:0.00} s");
        return k;
    }

    // Kurzer, freier Anschluss an eine Gasse. Keine neuen Netzknoten. Bei fehlendem
    // Zugang über den bereits geprüften Abschnitt der Kette anlaufen.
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
        var tempo = EilenTempo;
        var ziel = Flach(platz);
        var frist = (float)a.Aufbau - 0.6f;
        frist = Mathf.Max(0.1f, frist - (float)a.Vorlauf);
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
        // Aus einer gemeinsamen Tür in einem flachen Bogen auf den eigenen Platz
        // zulaufen. Nur über freie Teilstücke und innerhalb der Ankunftsfrist.
        if (pfad.Length == 2 && a.Plan.Hilfe != null && pfad[0].DistanceTo(ziel) > 3)
        {
            var quer = (ziel - pfad[0]).Normalized().Cross(Vector3.Up);
            var mitte = pfad[0].Lerp(ziel, 0.55f) + quer * ((i % 3 - 1) * 0.72f);
            if (i % 3 != 1 && StandFrei(mitte) && ZugangFrei(pfad[0], mitte) && ZugangFrei(mitte, ziel))
                pfad = [pfad[0], mitte, ziel];
        }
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
        // Mancher bricht verspätet auf. Auch der Nachzügler muss vor dem
        // ersten Griff bereits stehen. Seine Laufgeschwindigkeit bleibt gleich.
        if (i > 0 && i < a.Schuetter && tempo > 0)
        {
            var luft = (float)(a.Aufbau + a.Uebernahme(i, 0)) - los - laenge / tempo - 0.65f;
            var z = Streuung(i + 73, a.Plan.Start) % 100;
            los += Mathf.Clamp(luft, 0, 6) * (z < 38 ? 0.45f + z / 70f : 0);
        }
        return new Helfer
        {
            Knoten = knoten, Figur = figur, Platz = platz, Anmarsch = pfad, Passant = p,
            Laenge = laenge, Tempo = tempo, Hoehe = Mathf.Clamp(figur.Kniehoehe * 2.25f, 0.76f, 1.36f),
            Neigung = Streuung(i + 1, a.Plan.Start), Los = los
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
        var nachbar = i > 0 && i < a.Fest ? i - 1 : a.Schuetter;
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
        k.Winde = k.Knecht != null && k.Brunnen is { } b && IsInstanceValid(b)
            ? new Brunnenlage(GlobalTransform.AffineInverse() * b.GlobalTransform) : null;
        var abbau = k.Phase == Loeschphase.Abbau;
        for (int i = 0; i < k.Leute.Length; i++)
        {
            var h = k.Leute[i];
            if (h == k.Knecht) continue;
            if (h.Nebenrolle is { } rolle)
            {
                if (IsInstanceValid(h.Knoten) && !h.Knoten.IsQueuedForDeletion())
                {
                    NebenfigurStellen(k, h, rolle, t, dt);
                    // Läufer mit Schwall (Ort je Bild neu aus ihrer Bahn) weichen aus wie Gehende (Prüfung Runde 3: zwei liefen am Hausausgang deckungsgleich);
                    // Wache, Zeiger, Streife und Zuschauer sind Hindernis (ihr Ort wird nicht verschoben)
                    if (h.Knoten.Visible) { if (rolle.Schwall != null && !rolle.Wache && !rolle.Zeigt) _kettenGehend.Add((h, h.Knoten.Basis.Z)); else _kettenFest.Add(h); }
                }
                else h.Greift = false;
                continue;
            }
            if (!IsInstanceValid(h.Knoten) || h.Knoten.IsQueuedForDeletion())
            {
                // Ein weggezogener Einwohner lässt keine Lücke zwischen zwei Händen zurück.
                var ersatz = HelferEinsetzen(k, i, h.Platz, new());
                if (ersatz == null) continue;
                ersatz.Blick = h.Blick;
                ersatz.Annahme = h.Annahme;
                k.Leute[i] = h = ersatz;
            }
            h.Links = h.Rechts = null;
            h.Greift = false;
            h.Eimer.Erste = h.Eimer.Zweite = null;
            h.Eimer.Fest = 0;
            h.Pose = a.AmPlatz(i, t);
            h.AmOrt = true;
            var zeit = t + a.Aufbau - h.Los;
            h.Lauftempo = EilenTempo;
            h.Stand = h.Kopfwendung = h.Blickkontakt = h.Anbieten = 0;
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
                var pfad = zurQuelle ? k.Weg : h.Anmarsch;
                var laenge = zurQuelle ? k.Weglaenge : h.Laenge;
                var von = zurQuelle ? h.Traegermeter : h.Laenge;
                var meter = von - u * (float)a.Abbau * GehenTempo;
                var ort = Gassennetz.PunktAuf(pfad, meter / Mathf.Max(0.01f, laenge), laenge);
                var weiter = Gassennetz.PunktAuf(pfad, (meter - 0.3f) / Mathf.Max(0.01f, laenge), laenge);
                Stellen(h, ort, weiter - ort);
                h.AmOrt = false;
                h.Pose = default;
                _kettenGehend.Add((h, ort - weiter));
            }
            else if (!abbau && h.Laenge > 0 && zeit * h.Tempo < h.Laenge)
            {
                // Den letzten halben Schritt abbremsen. Die Fläche unter der
                // Geschwindigkeitskurve bleibt genau die Länge des Anmarschs.
                var dauer = h.Laenge / h.Tempo;
                var bremse = Mathf.Min(0.32f, dauer * 0.3f);
                var rest = Mathf.Min(dauer, dauer - (float)zeit);
                var spitze = h.Laenge / (dauer - bremse / 2);
                h.Lauftempo = spitze * Mathf.Min(1, rest / bremse);
                var u = rest < bremse ? 1 - rest * h.Lauftempo / (2 * h.Laenge) :
                    Mathf.Max(0, (float)zeit * spitze / h.Laenge);
                var ort = Gassennetz.PunktAuf(h.Anmarsch, u, h.Laenge);
                var weiter = Gassennetz.PunktAuf(h.Anmarsch, u + 0.3f / h.Laenge, h.Laenge);
                Stellen(h, ort, weiter - ort);
                h.AmOrt = false;
                h.Pose = default;
                _kettenGehend.Add((h, weiter - ort));
            }
            else if (i >= a.Fest) { TraegerStellen(k, i, h, t); _kettenGehend.Add((h, h.Knoten.Basis.Z)); } // Träger laufen hin und her: weichen aus wie Gehende
            else
            {
                Stellen(h, h.Platz, h.Blick);
                h.Stand = Mathf.SmoothStep(0, 0.25f, (float)zeit - h.Laenge / h.Tempo);
                _kettenFest.Add(h); // ihr Versatz läuft weich aus (KettenAbstandHalten), kein Sprung beim Ankommen
            }
        }
        KettenAbstandHalten((float)dt); // Anmarsch und Rückweg: nicht ineinander (Kettenabstand.cs)
        // Vom Haus her auswerten. Der Geber sieht die aktuelle Position des
        // nächsten Helfers, auch wenn dieser erst einen Schritt herankommt.
        for (int i = a.Schuetter; i >= 0; i--)
        {
            var h = k.Leute[i];
            if (h.AmOrt && IsInstanceValid(h.Knoten)) Kettenbewegung(k, h, i, t);
        }
        var wurf = EimerVorbereiten(k, t);
        if (k.Knecht is { } knecht) Kurbeln(k, knecht, t);
        var aktiv = false;
        var stadt = GlobalTransform.AffineInverse();
        foreach (var h in k.Leute)
        {
            if (!IsInstanceValid(h.Knoten) || !h.Knoten.Visible || !ImBild(h.Knoten.Position, 2)) continue;
            var f = h.Figur;
            var vat = k.Fern && _kamera.Size >= 100 && _probeVat && ProbeArtGebacken(f.ProbeArt);
            f.ProbeNah = !vat;
            if (f.Modell.Visible == vat) f.Modell.Visible = !vat;
            var halt = vat && h.AmOrt && h.Pose.Art is Reichen or Schuetten or Fuellen;
            var gang = halt ? "Tragen" : h.Gang ?? (h.Fort ? "Gehen" : !h.AmOrt && t + a.Aufbau <= h.Los ? "Stehen" :
                !h.AmOrt ? h.Pose.MitEimer ? "Tragen" : "Eilen" :
                h.Pose.Art is Hinweg or Rueckweg ? "Eilen" : "Stehen");
            var sk = vat ? null : f.Finger?.Skelett;
            if (sk != null && f.Bewegung != gang && h.LetzterBlick.HasValue)
            {
                h.Vorpose = new Transform3D[sk.GetBoneCount()];
                for (int j = 0; j < h.Vorpose.Length; j++) h.Vorpose[j] = sk.GetBonePose(j);
                h.Wechsel = t;
            }
            var takt = gang == "Eilen" ? h.Lauftempo / EilenTempo : 1;
            BewegungSetzen(f, gang, takt / f.Beinfaktor);
            if (f.Werkzeuge.TryGetValue("Last", out var last) && last.Visible) last.Visible = false;
            // In der VAT eine Haltepose aus dem gebackenen Tragegang ohne Kiste.
            // Die Drehung zum Griff folgt weiter der Übergabe, die Füße stehen.
            if (halt) f.Phase = f.Dauer * 0.25;
            FigurBewegen(f, halt ? 0 : dt);
            var gewicht = Mathf.Max(h.Links?.Gewicht ?? 0, h.Rechts?.Gewicht ?? 0);
            if (h.Nebenrolle == null && h.AmOrt && h.Pose.Art is not (Rueckweg or Hinweg) && (h.Rechts ?? h.Links) is { } ziel)
            {
                var richtung = Flach(ziel.Haltung.Griff - h.Knoten.Position);
                if (richtung.LengthSquared() > 0.0001f)
                {
                    // Die feste Reihe dreht sich bereits mit beiden Füßen.
                    if (h.Stand == 0 || a.Reihe == 1)
                        h.Knoten.Basis = h.Knoten.Basis.Slerp(Blickbasis(richtung),
                            gewicht * (halt || h.Stand == 0 ? 0.86f : 0.34f));
                }
            }
            if (h.Stand == 0 && h.Nebenrolle?.Schwall == null && h.LetzterBlick is { } alt)
                h.Knoten.Basis = alt.Slerp(h.Knoten.Basis, 1 - Mathf.Exp(-15 * (float)dt));
            h.LetzterBlick = h.Knoten.Basis.Orthonormalized(); // sonst sammeln sich Rundungsfehler, bis Slerp die Drehung ablehnt
            if (sk != null)
            {
                if (h.Nebenrolle is { Schwall: null } gaffer && gang == "Stehen")
                    Gaffen(h, sk, gaffer, (float)t);
                else if (h != k.Knecht && h.AmOrt && h.Pose.Art == Warten && gewicht < 1)
                    Wartehaltung(h, sk, (float)t, (1 - gewicht) * (1 - h.Aufmerksamkeit));
                // Während der Annahme die freien Unterarme vor dem Gürtel
                // halten. Der jeweilige Griff übernimmt danach stufenlos.
                if (k.Winde != null && h.AmOrt)
                {
                    if (h == k.Leute[0]) ArmeBereit(h, sk, 1);
                    // Schon vor der tiefen Beuge den Greifarm an der Schürze
                    // vorbeiführen. Am Bügel übernimmt die Griffpose vollständig.
                    else if (h.Rechts is { AmSockel: true } hand)
                        Kettengelenk(h, sk, "RightUpperArm", new Vector3(1, 0, 0.45f), -0.83f,
                            Mathf.SmoothStep(0, 0.28f, hand.Gewicht));
                    // Beim Loslassen in eine Haltung neben dem Rock überblenden.
                    // Bis zum Abtritt am Sockel bleiben die Hände frei vom Saum.
                    else if (h != k.Knecht && h.Nebenrolle == null && h.Stand > 0 &&
                        h.Pose.Art is AmWasser or Hinweg)
                        ArmeBereit(h, sk, h.Stand);
                }
                if (h.Stand > 0)
                {
                    h.Knie ??= new Kettenknie(sk);
                    h.Knie.StandMerken(h, stadt * sk.GlobalTransform);
                }
                if (h.Vorpose is { } altpose)
                {
                    var anteil = Mathf.SmoothStep(0, 0.22f, (float)(t - h.Wechsel));
                    if (anteil >= 1) h.Vorpose = null;
                    else for (int j = 0; j < altpose.Length; j++)
                        sk.SetBonePose(j, altpose[j].InterpolateWith(sk.GetBonePose(j), anteil));
                }
                if (f.Stoff is { NurKleid: false } && f.KiKlip == "Eilen")
                    (h.Knie ??= new Kettenknie(sk)).Laufsaum(stadt * sk.GlobalTransform, h.Knoten.Basis);
                if (h.Stand > 0)
                    h.Knie!.Stellen(h, stadt * sk.GlobalTransform, k.Probe);
            }
            h.Greift = sk != null && gewicht > 0;
            aktiv |= h.Greift;
        }
        var start = k.Griffzeiten != null ? Stopwatch.GetTimestamp() : 0;
        if (aktiv)
        {
            foreach (var h in k.Leute)
                if (h.Greift) Kettengriff(h, stadt, k.Probe);
            foreach (var h in k.Leute)
                if (h.Eimer.Erste != null) h.Eimer.Anpassen(k);
        }
        k.Griffzeiten?.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
        foreach (var h in k.Leute)
            if (h.Pose.MitEimer && IsInstanceValid(h.Knoten)) h.Eimer.Zeichnen(k);
        SchwallZeigen(k, t, wurf.Richtung, wurf.Heiss);
        foreach (var h in k.Leute)
            if (h.Nebenrolle is { Schwall: { } strahl } lauf)
                Einzelwurf(k, h, lauf, strahl, wurf.Heiss);
        k.Probe?.Melden(a.Plan.BrandId, t);
        k.Eimer.Ende();
    }

    // Die Füße setzen nacheinander auf. Zwischen zwei Schritten bleibt eine
    // Sohle am Boden. Alle Ziele folgen der Spielzeit, auch nach einem Zeitsprung.
    private void Kettenbewegung(Loeschkette k, Helfer h, int i, double t)
    {
        var a = k.Ablauf;
        if (a.Reihe == 1)
        {
            h.FussLinks = h.FussRechts = new(Blickbasis(h.Blick), h.Platz);
            return;
        }
        var nr = a.LetzterGriff(i, t);
        if (nr < 0 || t >= a.Uebernahme(i, nr) + a.Griffdauer(i, nr) + 0.8) nr++;
        var an = a.Uebernahme(i, nr);
        var dauer = a.Griffdauer(i, nr);
        var ab = an + dauer;
        var weg = h.Platz.DistanceTo(h.Annahme);
        var zeit = a.Abholen(i, nr, weg);
        var von = i == 0 ? k.Rand : k.Leute[i - 1].Platz;
        var zu = i == a.Schuetter ? k.Ziel : k.Leute[i + 1].Platz;
        float Winkel(Vector3 p) => h.Blick.SignedAngleTo(Flach(p - h.Platz).Normalized(), Vector3.Up);
        var holen = Winkel(von);
        var geben = Winkel(zu);
        var kopf = 0f;
        var seitenstand = 0f;
        var sucht = false;
        var warten = holen * (0.45f + 0.47f * h.Schwung);
        var leer = i == a.Schuetter && a.Plan.Traeger > 0;
        var aktiv = nr >= 0 && a.Schwall(nr) < a.Ende;
        var phase = 0f;
        int schritte = 2;
        float Anteil(double beginn, double ende) => Mathf.Clamp((float)((t - beginn) / (ende - beginn)), 0, 1);
        Vector3 start = h.Platz, ziel = h.Platz;
        float links = warten, rechts = warten;
        if (aktiv && t >= zeit.Los)
        {
            if (t <= zeit.Wenden)
            {
                phase = Anteil(zeit.Los, zeit.Dort);
                rechts = holen;
                ziel = h.Annahme;
                if (weg > 0.72f) schritte = 3;
            }
            else if (t <= ab)
            {
                var fuellen = i == 0;
                var werfen = i == a.Schuetter;
                start = h.Annahme;
                links = holen;
                rechts = geben;
                schritte = 3;
                if (werfen)
                    phase = Anteil(zeit.Wenden, an + 0.53 * dauer);
                else
                {
                    var nach = k.Leute[i + 1];
                    var u = Anteil(fuellen ? an + (k.Knecht == null ? 0.665 : 0.55) * dauer : zeit.Wenden, ab);
                    var bereit = nach.AmOrt && IsInstanceValid(nach.Knoten) && nach.Knoten.Visible;
                    // Zunächst mit dem Eimer aus der Annahme zurücktreten.
                    // Die Seitwärtsstellung kennt nur die Seite der Reihe.
                    var loesen = Mathf.SmoothStep(0, 0.43f, u);
                    var seite = Mathf.Sign(Mathf.AngleDifference(holen, geben));
                    seitenstand = holen + seite * 1.48f;
                    var ort = start.Lerp(h.Platz, 0.5f * loesen);
                    var bogen = seite * Mathf.Pi;
                    if (bereit)
                    {
                        var richtung = Flach(nach.Knoten.Position - ort);
                        var winkel = h.Blick.SignedAngleTo(richtung.Normalized(), Vector3.Up);
                        bogen = Mathf.AngleDifference(holen, winkel);
                        if (Mathf.Abs(bogen) > 2.85f && bogen * seite < 0) bogen += seite * Mathf.Tau;
                    }
                    var blick = Loeschablauf.Suchblick.Bei(u, bogen, Streuung(i + 53, a.Plan.Start + nr * 7919L));
                    var wenden = bereit ? (float)blick.Wende : 0;
                    schritte = 4;
                    phase = 0.5f * (loesen + wenden);
                    rechts = holen + Mathf.AngleDifference(holen, geben);
                    sucht = true;
                    kopf = holen + (float)blick.Blick;
                    h.Blickkontakt = bereit ? (float)blick.Kontakt : 0;
                    if (h.Blickkontakt > 0)
                    {
                        // Der Nehmer hebt den Blick vom Bügel zum Geber.
                        nach.Blickkontakt = h.Blickkontakt;
                        nach.Aufmerksamkeit = Mathf.Max(nach.Aufmerksamkeit, h.Blickkontakt);
                    }
                    h.Anbieten = Mathf.SmoothStep(0.06f, 0.96f, wenden);
                }
                if (leer && t > an + 0.73 * dauer)
                {
                    links = geben;
                    rechts = Winkel(k.Leute[a.Fest].Platz);
                    phase = Anteil(an + 0.73 * dauer, an + 0.94 * dauer);
                    schritte = 2;
                }
            }
            else
            {
                phase = Anteil(ab + 0.18, ab + 0.75);
                links = leer ? Winkel(k.Leute[a.Fest].Platz) : geben;
                schritte = 3;
            }
        }
        h.Aufmerksamkeit = aktiv ? Anteil(zeit.Los, zeit.Dort) * (1 - Anteil(ab + 0.15, ab + 0.75)) : 0;
        Transform3D Stand(float x)
        {
            var u = Mathf.SmoothStep(0, 1, x);
            var winkel = Mathf.LerpAngle(links, rechts, u);
            if (sucht)
                winkel = x <= 0.5f ? Mathf.Lerp(links, seitenstand, Mathf.SmoothStep(0, 0.5f, x)) :
                    Mathf.Lerp(seitenstand, rechts, Mathf.SmoothStep(0.5f, 1, x));
            return new(Blickbasis(h.Blick.Rotated(Vector3.Up, winkel)), start.Lerp(ziel, u));
        }
        var stand = Stand(phase);
        if (sucht)
        {
            var blickziel = h.Blick.Rotated(Vector3.Up, kopf);
            if (h.Blickkontakt > 0)
                blickziel = blickziel.Lerp(Flach(k.Leute[i + 1].Knoten.Position - stand.Origin).Normalized(), h.Blickkontakt);
            h.Kopfwendung = Mathf.Clamp(stand.Basis.Z.SignedAngleTo(blickziel, Vector3.Up), -1.65f, 1.65f);
        }
        Stellen(h, stand.Origin, stand.Basis.Z);
        h.FussLinks = Kettenschritt(Stand, phase, schritte, h.Schritt ? 1 : 0);
        h.FussRechts = Kettenschritt(Stand, phase, schritte, h.Schritt ? 0 : 1);
    }

    private static Transform3D Kettenschritt(Func<float, Transform3D> stand, float phase, int schritte, int seite)
    {
        var schritt = phase * schritte;
        var nr = 2 * Mathf.FloorToInt((schritt - seite) / 2) + seite;
        var alt = stand(nr <= 1 ? 0 : nr >= schritte ? 1 : (nr - 0.5f) / schritte);
        var neu = stand(nr < 0 ? 0 : nr + 2 >= schritte ? 1 : (nr + 1.5f) / schritte);
        var u = Mathf.Clamp(schritt - nr, 0, 1);
        var fuss = alt.InterpolateWith(neu, Mathf.SmoothStep(0, 1, u));
        fuss.Origin.Y += 0.085f * Mathf.Sin(Mathf.Pi * u);
        return fuss;
    }

    // Auf dem Standclip, in der Zeit der Kette. Die Streuung gehört nur
    // zur Ansicht. Bei nahendem Bügel übernimmt stufenlos das Handziel.
    private static void Wartehaltung(Helfer h, Skeleton3D sk, float t, float gewicht)
    {
        var phase = t * (0.90f + (h.Neigung % 17) * 0.015f) + (h.Neigung % 127) * 0.17f;
        void Drehen(string name, Vector3 achse, float winkel) => Kettengelenk(h, sk, name, achse, winkel, gewicht);
        switch (h.Neigung % 3)
        {
            case 0: // Unruhig vorwippen und die Arme anziehen.
                var puls = 0.5f + 0.5f * Mathf.Sin(phase * 7.5f);
                Drehen("Spine", Vector3.Right, 0.09f + puls * 0.10f);
                Drehen("RightLowerArm", Vector3.Right, -0.22f - puls * 0.24f);
                Drehen("LeftLowerArm", Vector3.Right, -0.35f + puls * 0.17f);
                break;
            case 1: // Nach rechts zum ankommenden Eimer blicken.
                var schauen = 0.52f + 0.45f * Mathf.Sin(phase * 2.6f);
                Drehen("Spine", Vector3.Up, -0.30f * schauen);
                Drehen("Head", Vector3.Up, -0.62f * schauen);
                Drehen("Head", Vector3.Right, 0.16f * schauen);
                break;
            default: // Gewicht auf die andere Seite, beide Hände bereit.
                Drehen("Spine", Vector3.Back, 0.12f * Mathf.Sin(phase * 2.1f));
                Drehen("LeftLowerArm", Vector3.Right, -0.95f);
                Drehen("RightLowerArm", Vector3.Right, -0.95f);
                break;
        }
    }

    private static void Kettengelenk(Helfer h, Skeleton3D sk, string name, Vector3 achse, float winkel, float gewicht)
    {
        var j = sk.FindBone(name);
        if (j < 0) return;
        // Die Achsen der Unterarme sind je Rig und Seite unterschiedlich.
        // Im Blickrahmen der Figur beugen beide Hände nach vorn.
        var eltern = (sk.GlobalBasis * sk.GetBoneGlobalPose(sk.GetBoneParent(j)).Basis).Orthonormalized();
        var lokal = eltern.Inverse() * (h.Knoten.GlobalBasis * achse).Normalized();
        sk.SetBonePoseRotation(j, (new Quaternion(lokal.Normalized(), winkel * gewicht) *
            sk.GetBonePoseRotation(j)).Normalized());
    }

    private static void ArmeBereit(Helfer h, Skeleton3D sk, float gewicht)
    {
        var beugen = Mathf.Lerp(-0.38f, -0.68f, h.Aufmerksamkeit);
        Kettengelenk(h, sk, "LeftUpperArm", Vector3.Back, 0.28f, gewicht);
        Kettengelenk(h, sk, "RightUpperArm", Vector3.Back, -0.28f, gewicht);
        Kettengelenk(h, sk, "LeftLowerArm", Vector3.Right, beugen, gewicht);
        Kettengelenk(h, sk, "RightLowerArm", Vector3.Right, beugen, gewicht);
    }

    /// <summary>Die Helfer, die in diesem Bild auf dem Anmarsch gehen (Ort schon gesetzt), mit ihrer Gehrichtung.</summary>
    private readonly List<(Helfer Helfer, Vector3 Richtung)> _kettenGehend = new();

    /// <summary>Helfer, die in diesem Bild an ihrem Platz stehen oder tragen: Hindernis für die Gehenden, werden selbst nicht verschoben.</summary>
    private readonly List<Helfer> _kettenFest = new();

    /// <summary>Gemerkte Ausweichseite je Helferpaar (Kettenabstand.Versatz), nach Figurennummer.</summary>
    private readonly Dictionary<(int, int), float> _kettenSeiten = new();

    /// <summary>
    /// Gehende Helfer rücken quer auseinander, wenn sie sich oder einem Stehenden zu nah kommen (<see cref="Kettenabstand"/>), weich über
    /// <see cref="Helfer.Abstand"/> (kein Sprung) und nie in ein Hindernis; danach sind die Listen leer.
    /// </summary>
    private void KettenAbstandHalten(float sekunden)
    {
        if (_kettenGehend.Count >= 1 && _kettenGehend.Count + _kettenFest.Count >= 2)
        {
            var lage = _kettenGehend.Select(g => (g.Helfer.Knoten.Position.X, g.Helfer.Knoten.Position.Z, g.Richtung.X, g.Richtung.Z, false, g.Helfer.Figur.Nummer))
                .Concat(_kettenFest.Select(h => (h.Knoten.Position.X, h.Knoten.Position.Z, 0f, 0f, true, h.Figur.Nummer))).ToList();
            var ziel = Kettenabstand.Versatz(lage, _kettenSeiten);
            for (var i = 0; i < _kettenGehend.Count; i++)
                Verschieben(_kettenGehend[i].Helfer, ziel[i], sekunden);
        }
        else foreach (var (h, _) in _kettenGehend) Verschieben(h, (0f, 0f), sekunden);
        foreach (var h in _kettenFest) if (h.Abstand != (0f, 0f)) Verschieben(h, (0f, 0f), sekunden); // am Platz angekommen: Versatz weich zurück
        _kettenGehend.Clear();
        _kettenFest.Clear();
    }

    /// <summary>
    /// Versatz weich zum Ziel (<see cref="Kettenabstand.Folgen"/>) und anwenden. Wäre die Stelle im Hindernis, wird der Versatz gekürzt (halb, viertel …), nicht
    /// ganz ausgesetzt – sonst zitterte der Helfer zwischen Versatz und keinem Versatz.
    /// </summary>
    private void Verschieben(Helfer h, (float Dx, float Dz) ziel, float sekunden)
    {
        h.Abstand = Kettenabstand.Folgen(h.Abstand, ziel, sekunden);
        if (h.Abstand == (0f, 0f)) return;
        var p = h.Knoten.Position;
        // Steht er schon im gesperrten Gelände (Ausgang aus dem Haus, Prüfung Runde 4), gilt der Versatz trotzdem – dort gibt es nichts zu schützen
        if (!StandFrei(p)) { h.Knoten.Position = AufFuss(new Vector3(p.X + h.Abstand.Dx, 0, p.Z + h.Abstand.Dz)); return; }
        for (var anteil = 1f; anteil > 0.1f; anteil *= 0.5f)
        {
            var neu = new Vector3(p.X + h.Abstand.Dx * anteil, 0, p.Z + h.Abstand.Dz * anteil);
            if (!StandFrei(neu)) continue;
            h.Knoten.Position = AufFuss(neu);
            if (anteil < 1f) h.Abstand = (h.Abstand.Dx * anteil, h.Abstand.Dz * anteil);
            return;
        }
        h.Abstand = Kettenabstand.Folgen(h.Abstand, (0f, 0f), sekunden);
    }

    private void Stellen(Helfer h, Vector3 ort, Vector3 blick)
    {
        h.Knoten.Position = AufFuss(Flach(ort));
        if (Flach(blick).LengthSquared() > 1e-6f) h.Knoten.Basis = Blickbasis(blick);
    }

    private void TraegerStellen(Loeschkette k, int i, Helfer h, double t)
    {
        var a = k.Ablauf;
        var nr = i - a.Fest;
        var u = (float)h.Pose.Anteil;
        var laenge = k.Weglaenge;
        if (laenge < 0.001f) { Stellen(h, h.Platz, h.Blick); return; }
        // Am Griff abbremsen. Erst nach dem gemeinsamen Halt vom Schütter lösen.
        var rand = Mathf.Min(0.25f, 0.32f / (float)a.Laufzeit);
        var weganteil = u < rand ? u * u / (2 * rand) :
            u > 1 - rand ? 1 - rand - (1 - u) * (1 - u) / (2 * rand) : u - rand / 2;
        weganteil /= 1 - rand;
        var s = h.Pose.Art switch { Rueckweg => 1 - weganteil, Hinweg => weganteil, AmWasser => 0, _ => 1 } * laenge;
        if (t < a.Abholzeit(nr))
        {
            var rest = 0f;
            for (int j = 0; j < nr; j++) rest += k.Weg[^(j + 1)].DistanceTo(k.Weg[^(j + 2)]);
            s -= rest * (1 - Mathf.SmoothStep(0, 1, (float)(t - a.StartTraeger(nr))));
        }
        h.Traegermeter = s;
        Vector3 Bei(float meter) => Gassennetz.PunktAuf(k.Weg, meter / laenge, laenge);
        var richtung = (Bei(s + 0.25f) - Bei(s - 0.25f)).Normalized();
        var ort = Bei(s);
        var spur = h.Pose.Art == Hinweg ? -1 : 1;
        var seite = new Vector3(richtung.Z, 0, -richtung.X);
        var neben = ort + seite * (spur * 0.24f * Mathf.Sin(Mathf.Pi * s / laenge));
        if (StandFrei(neben)) ort = neben;
        var blick = h.Pose.Art == AmWasser ? richtung : -richtung * spur;
        var zumSchuetter = Flach(k.Leute[a.Schuetter].Platz - ort).Normalized();
        if (h.Pose.Art == Warten) blick = zumSchuetter;
        if (h.Pose.Art == Rueckweg)
            blick = zumSchuetter.Lerp(blick, Mathf.SmoothStep(0.08f, 0.38f, u * (float)a.Laufzeit));
        // Zur Leerübergabe den letzten kleinen Schritt an den Schütter heran
        // machen und erst beim Abwenden wieder auf die Laufspur zurücktreten.
        var nahe = 1 - Mathf.SmoothStep(0, 0.42f, laenge - s);
        var schritt = Mathf.Clamp(Flach(k.Leute[a.Schuetter].Platz - ort).Length() - 0.76f, 0, 0.14f);
        var griffplatz = ort + zumSchuetter * (nahe * schritt);
        if (nahe > 0 && StandFrei(griffplatz)) ort = griffplatz;
        h.Gang = null;
        if (k.Winde is { } winde && h.Pose.Art is Rueckweg or AmWasser or Hinweg)
        {
            // Der letzte Schritt endet vor dem freien Bodenplatz. Beim
            // Aufrichten bleibt der Stand erhalten, erst dann zurück zur Spur.
            var j = a.LaeuferLieferung(nr, t);
            var bis = (float)(a.Rueckgabe(j) - t);
            var los = (float)a.Halt + bis;
            var rest = Mathf.Max(bis, -los);
            var schrittzeit = (float)Math.Min(1.75, a.Laufzeit * 0.8);
            var an = 1 - Mathf.SmoothStep(0, schrittzeit, rest);
            if (an > 0)
            {
                var platz = Bodenplatz(winde, a.Stellplatz(j));
                var vor = winde.Ablageblick.Z;
                var stand = platz - vor * Mathf.Clamp(h.Hoehe * 0.45f, 0.37f, 0.50f);
                // Erst außen an den stehenden Eimern vorbeilaufen, dann
                // einschwenken. Auf direktem Weg schneidet der Rock den
                // letzten Bügel, wenn der erste Platz der Reihe frei ist.
                var aussen = stand - vor * 0.24f;
                var bogen = 1 - Mathf.SmoothStep(0.52f * schrittzeit, schrittzeit, rest);
                ort += vor * (aussen - ort).Dot(vor) * bogen;
                ort = ort.Lerp(stand, an);
                var drehen = 1 - Mathf.SmoothStep(0, schrittzeit * 0.42f, rest);
                blick = Blickbasis(blick).Slerp(winde.Ablageblick, drehen).Z;
                if (rest < 0.40f)
                {
                    h.Gang = "Stehen";
                    h.Stand = 1 - Mathf.SmoothStep(0, 0.38f, rest);
                    h.FussLinks = h.FussRechts = new(winde.Ablageblick, AufFuss(Flach(stand)));
                }
            }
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
