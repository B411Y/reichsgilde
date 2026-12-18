using Godot;
using Hub = Reichsgilde.Loeschablauf.Brunnenhub;
using Reichsgilde.Core;
using Reichsgilde.Core.Gefahren;

namespace Reichsgilde;

public partial class Stadtansicht
{
    private bool StandFrei(Vector3 p) =>
        !(_begehbar?.Abstand(p.X, p.Z) < Begehbarkeit.Koerper ||
          PlatzBei(p)?.Flaeche?.Abstand(p.X, p.Z) < Begehbarkeit.Koerper ||
          _karte?.Gelaendeform.Wasser.IstWasser(p.X, p.Z) == true);

    private void WasserstelleFinden(Loeschkette k)
    {
        var weg = k.Ablauf.Plan.Weg;
        var land = weg.Count > 1 ? (Stadtpunkt(weg[1]) - Stadtpunkt(weg[0])).Normalized() : Vector3.Back;
        k.Rand = k.Quelle - land * 0.46f;
        if (k.Ablauf.Plan.Quelle.Art == Wasserquellenart.Ufer)
        {
            // Der Weg kann parallel zur Uferkante verlaufen. Den tatsächlichen
            // Wasserspiegel einmal um den trockenen Standpunkt herum suchen.
            if (_karte?.Gelaendeform.Wasser is { } wasser)
                for (int ring = 1; ring <= 10; ring++)
                    for (int i = 0; i < 24; i++)
                    {
                        var punkt = k.Quelle - land.Rotated(Vector3.Up, i * Mathf.Tau / 24) * (0.1f * ring);
                        if (wasser.Spiegel(punkt.X, punkt.Z) is not { } pegel) continue;
                        k.Rand = new Vector3(punkt.X, (float)pegel, punkt.Z);
                        return;
                    }
            return;
        }

        // Beide Brunnenarten teilen sich das Modell. Die Entnahme am gedrehten,
        // skalierten Modell ist eindeutig, auch wenn der Markt anders heißt.
        var abstand = 0.5f;
        foreach (var (teil, _) in _ziehbrunnen)
        {
            if (!IsInstanceValid(teil) || !teil.IsInsideTree() || teil.GetParent() is not Node3D wurzel ||
                wurzel.GetNodeOrNull<Node3D>("Wasser_Entnahme") is not { } entnahme ||
                wurzel.GetNodeOrNull<Node3D>("Wasser_Eimer") is not { } rand) continue;
            var d = Flach(ToLocal(entnahme.GlobalPosition) - k.Quelle).Length();
            if (d >= abstand) continue;
            k.Brunnen = teil;
            k.Rand = ToLocal(rand.GlobalPosition);
            abstand = d;
        }
    }

    // Bei geteilten Quellen ist immer nur ein Knecht zu sehen. Wer schon
    // den Henkel hält, hat Vorrang vor dem nächsten Hub und vor einer wartenden Reihe.
    private readonly Dictionary<MeshInstance3D, (Helfer Knecht, int Rang, Vector3 Mitte, Vector3 Rand, Vector3 Kurbel)> _bewegteBrunnen = new();

    private void BrunnenZurueckstellen()
    {
        foreach (var b in _bewegteBrunnen.Keys)
            if (IsInstanceValid(b))
            {
                b.SetInstanceShaderParameter("hub", Vector2.Zero);
                b.SetInstanceShaderParameter("kurbel", 0f);
            }
        _bewegteBrunnen.Clear();
    }

    private void BrunnenknechtEinsetzen(Loeschkette k)
    {
        if (k.Brunnen == null) return;
        var knoten = new Node3D { Name = "Brunnenknecht" };
        k.Wurzel.AddChild(knoten);
        var rezept = FigurenBaukasten.Statist("Haspel:" + k.Ablauf.Plan.Quelle.Kennung, Volk.Mensch, false, "Knecht");
        var figur = BaukastenProbeEinsetzen(knoten, rezept, innen: false);
        _probeErbgut.Remove((rezept.Volk, rezept.Nummer));
        if (figur == null) return;
        if (figur.Finger is { } finger) finger.AnKette = true;
        // Für die hohe Welle einen großen Knecht wählen. Seine linke
        // Schulter steht in der Kurbelebene, die Füße bleiben fest.
        figur.Modell.Scale = Vector3.One * (1.042f / ProbeArten[figur.ProbeArt].Huefte);
        k.Knecht = new Helfer
        {
            Knoten = knoten, Figur = figur, Platz = k.Quelle, Anmarsch = [],
            Hoehe = 1.08f, Gang = "Stehen", AmOrt = true, Stand = 1
        };
        k.Haken = Eimerhaken();
        k.Wurzel.AddChild(k.Haken);
        k.Leute = [.. k.Leute, k.Knecht];
    }

    private const float EinzelFuellen = 1.85f;

    private void Kurbeln(Loeschkette k, Helfer h, double t)
    {
        h.Greift = false;
        h.Eimer.Erste = h.Eimer.Zweite = null;
        h.Eimer.Fest = 0;
        h.Pose = default;
        k.Haken!.Visible = false;
        h.Links = h.Rechts = null;
        var a = k.Ablauf;
        if (k.Brunnen is not { } b || k.Winde is not { } winde || t >= a.Ende)
        {
            h.Knoten.Visible = false;
            return;
        }

        // Das nächste Schöpfen der Reihe oder eines einzelnen Läufers.
        // Die freie Zeit davor gehört dem Rückweg, dem Hub und dem Gang zum Rand.
        var dauer = 2 * a.Schritt;
        var nr = Math.Max(0, a.LetzterGriff(0, t));
        if (t >= a.Uebernahme(0, nr) + a.Wechselzeit) nr++;
        var start = a.Schwall(nr) < a.Ende ? a.Uebernahme(0, nr) : double.PositiveInfinity;
        var frei = nr > 0 ? a.Uebernahme(0, nr - 1) + a.Wechselzeit : -a.Aufbau;
        Helfer nehmer = k.Leute[0];
        foreach (var person in k.Leute)
        {
            if (person.Nebenrolle is not { Schwall: not null } r) continue;
            var j = Math.Max(0, Math.Floor((t - r.Start) / r.Periode));
            if (t >= r.Start + j * r.Periode + EinzelFuellen * Hub.WechselEnde) j++;
            var an = r.Start + j * r.Periode;
            if (j > 0) frei = Math.Max(frei, an - r.Periode + EinzelFuellen * Hub.WechselEnde);
            if (an >= start || an >= a.Ende) continue;
            (start, dauer, nehmer) = (an, EinzelFuellen, person);
        }
        var rueckweg = frei > -a.Aufbau;
        var luecke = start - frei;
        var gehen = Math.Clamp(luecke * (rueckweg ? 0.18 : 0.22), 0.01, 1.24);
        var drehen = Math.Min(Hub.Kurbelzeit, Math.Max(0.01, luecke - (rueckweg ? 2 : 1) * gehen));
        var aktiv = t >= start - drehen - gehen;
        var rang = t >= start ? 2 : aktiv ? 1 : 0;
        if (_bewegteBrunnen.TryGetValue(b, out var bisher))
        {
            if (rang <= bisher.Rang)
            {
                h.Knoten.Visible = false;
                return;
            }
            bisher.Knecht.Knoten.Visible = false;
        }
        var einzel = nehmer.Nebenrolle != null;
        var u = einzel ? (t - start) / dauer : a.Wechselphase(t - start);
        var hub = Hub.Bei(1 + (t - start + gehen) / drehen, rueckweg);
        b.SetInstanceShaderParameter("hub", new Vector2(hub.Hoehe, 1));
        b.SetInstanceShaderParameter("kurbel", hub.Winkel);
        var ort = winde.Ort;
        var achse = ort.Basis.X.Normalized();
        var rand = ort.Basis.Z.Normalized();
        var mitte = ort * new Vector3(1.075f, 1.682f, 0);
        var kurbel = mitte + achse * 0.29f - rand * 0.20f;
        h.Knoten.Visible = true;
        _bewegteBrunnen[b] = (h, rang, ort.Origin, rand, Flach(kurbel - ort.Origin).Normalized());

        // Vier gesetzte Schritte um den Pfosten. Auf dem Rückweg bleiben
        // dieselben Tritte erhalten. In der Pause bleibt die Hand am Knauf.
        var weg = Mathf.Clamp(1 + (float)((t - start) / gehen), 0, 1);
        if (rueckweg) weg = Mathf.Max(weg, 1 - Mathf.Clamp((float)((t - frei) / gehen), 0, 1));
        Transform3D Stand(float x)
        {
            var winkel = Mathf.Lerp(-0.1455f, 1.108f, x);
            var radius = Mathf.Lerp(1.38f, 1.07f, x * x);
            var punkt = ort.Origin + (achse * Mathf.Cos(winkel) + rand * Mathf.Sin(winkel)) * radius;
            var richtung = -achse.Rotated(Vector3.Up, -1.02f * Mathf.SmoothStep(0.28f, 1, x));
            return new(Blickbasis(richtung), AufFuss(Flach(punkt)));
        }
        // Vom Haken zur Bodenreihe und auf denselben Tritten zurück.
        // Der Knecht steht innen, die Läufer setzen von außen ab.
        var ablage = einzel ? ort * new Vector3(-0.33f, 1.347f, 0.66f) : Bodenplatz(k, winde, a.Stellplatz(nr));
        var nehmen = einzel ? 0 : Mathf.SmoothStep(0.57f, 0.65f, (float)u)
            - Mathf.SmoothStep(0.78f, 0.99f, (float)u);
        if (nehmen > 0)
        {
            var von = Stand(1);
            var vor = winde.Ablageblick.Z;
            var bis = new Transform3D(Blickbasis(-vor), AufFuss(Flach(ablage + vor * 0.48f)));
            Transform3D Schritt(float x) => von.InterpolateWith(bis, Mathf.SmoothStep(0, 1, x));
            h.Knoten.Transform = Schritt(nehmen);
            h.FussLinks = Kettenschritt(Schritt, nehmen, 3, 0);
            h.FussRechts = Kettenschritt(Schritt, nehmen, 3, 1);
        }
        else
        {
            h.Knoten.Transform = Stand(weg);
            h.FussLinks = Kettenschritt(Stand, weg, 4, 0);
            h.FussRechts = Kettenschritt(Stand, weg, 4, 1);
        }
        h.Aufmerksamkeit = Mathf.Lerp(0.5f + 0.45f * Mathf.Cos(hub.Winkel), 1, weg);
        var anKurbel = 1 - Mathf.SmoothStep(0, 0.21f, weg);
        if (anKurbel > 0)
        {
            h.Eimer.Griff = mitte + ort.Basis * new Vector3(0, -0.302f, 0.161f).Rotated(Vector3.Right, hub.Winkel);
            h.Eimer.Blick = winde.Buegel;
            h.Links = new(h.Eimer, Vector3.Zero, anKurbel, Kurbel: true);
        }
        var blick = winde.Buegel;
        var haken = ort * new Vector3(0, 1.306f + hub.Hoehe, 0.116f);
        k.Haken.Transform = new(ort.Basis.Orthonormalized(), haken);
        k.Haken.Visible = true;
        var vorrat = a.Vorrat(t);
        for (int i = 0; i < vorrat; i++)
        {
            var platz = a.BelegterPlatz(t, i);
            k.Eimer.Zeigen(Bodenplatz(k, winde, platz), winde.Ablageblick, 0, 0);
        }
        if (u < 0)
        {
            k.Eimer.Zeigen(haken, blick, 0, hub.Wasser);
            return;
        }

        // Der volle Eimer gehört ab dem ersten Griff zur selben Haltung
        // wie beim Weiterreichen. Beide Hände korrigieren nur eine Bügelmitte.
        var voll = nehmer.Eimer;
        var leer = h.Eimer;
        var angebot = winde.Angebot(einzel);
        if (u < 0.57)
        {
            voll.Griff = haken.Lerp(angebot, Hub.Ziehen(u)) + Vector3.Up * Hub.Anheben(u);
            voll.Blick = blick;
            voll.Fest = 1 - Hub.Ziehen(u);
            voll.Wasser = 1;
            voll.Kippen = 0;
            nehmer.Links = nehmer.Rechts = null;
            if (Hub.Annehmen(u) > 0) nehmer.Rechts = new(voll, blick.X * 0.07f, Hub.Annehmen(u));
            if (Hub.Halten(u) > 0) h.Rechts = new(voll, -blick.X * 0.07f, Hub.Halten(u), Brunnen: true);
        }

        leer.Wasser = leer.Kippen = 0;
        leer.Fest = 1 - Mathf.SmoothStep(0.68f, 0.78f, (float)u) + Mathf.SmoothStep(0.99f, 1.04f, (float)u);
        if (einzel)
        {
            leer.Blick = blick;
            leer.Griff = ablage.Lerp(haken, Hub.Einhaengen(u)) + Vector3.Up * Hub.Anheben(u);
        }
        else
        {
            // Erst senkrecht aus der Reihe heben. Beim Wenden bleibt der
            // Eimer vor dem Körper und erreicht den Kranz schon über Randhöhe.
            var heben = Mathf.SmoothStep((float)Hub.Nehmen, 0.79f, (float)u);
            var reichen = Mathf.SmoothStep(0.92f, 1.04f, (float)u);
            var tragen = h.Knoten.Position + h.Knoten.Basis.Z * 0.48f + Vector3.Up * 1.40f;
            leer.Griff = ablage.Lerp(tragen, heben).Lerp(haken, reichen) + Vector3.Up * Hub.Anheben(u);
            leer.Blick = blick.Slerp(winde.Ablageblick.Rotated(Vector3.Up, Mathf.Pi), nehmen);
        }
        if (einzel && u < 0.35)
        {
            var abstellen = Mathf.SmoothStep(0, 0.26f, (float)u);
            leer.Fest = abstellen;
            leer.Griff = Tragegriff(nehmer).Lerp(ablage, abstellen);
            leer.Blick = nehmer.Knoten.Basis.Slerp(blick, abstellen);
            nehmer.Links = new(leer, leer.Blick.X * 0.07f, 1 - Mathf.SmoothStep(0.26f, 0.35f, (float)u));
        }
        if (u >= 0.58 && Hub.Halten(u) > 0)
            h.Rechts = new(leer, -leer.Blick.X * 0.07f, Hub.Halten(u), Brunnen: einzel || u >= 0.79);
        if (einzel || t + 1e-8 >= a.Entnahme(nr))
            h.Pose = new(Loeschablauf.Arbeit.AmWasser, 0, nr);
    }

    private readonly record struct Brunnenlage(Transform3D Ort)
    {
        public Basis Buegel => Ort.Basis.Orthonormalized().Rotated(Vector3.Up, Mathf.Pi);
        public Vector3 Angebot(bool einzel) => Ort * new Vector3(einzel ? -0.22f : 0.10f, 1.405f, 0.86f);
        public Basis Ablageblick => Ort.Basis.Orthonormalized().Rotated(Vector3.Up, -Mathf.Pi / 2);
    }

    private Vector3 Bodenplatz(Loeschkette k, Brunnenlage winde, int platz)
    {
        var achsen = winde.Ort.Basis.Orthonormalized();
        var lokal = k.Ablauf.Plan.Traeger == 0
            ? new Vector3(0.46f + platz * 0.48f, 0, 1.64f)
            : new Vector3(1.70f, 0, 0.84f + platz * 0.48f);
        return AufFuss(Flach(winde.Ort.Origin + achsen * lokal)) + Vector3.Up * 0.43f;
    }

    private static Vector3 Schoepfen(Loeschkette k, float u, out float wasser)
    {
        float Abschnitt(float an, float aus) => Mathf.SmoothStep(an, aus, u);
        wasser = Abschnitt(0.34f, 0.59f);
        return k.Rand + Vector3.Up * (0.25f + 0.76f * (1 - Abschnitt(0.1f, 0.38f) + Abschnitt(0.45f, 0.8f)));
    }
}
