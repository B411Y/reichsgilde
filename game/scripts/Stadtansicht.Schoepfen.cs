using Godot;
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
    // gießt, hat Vorrang vor dem nächsten Hub und vor einer wartenden Reihe.
    private readonly Dictionary<MeshInstance3D, (Helfer Knecht, int Rang, Vector3 Mitte, Vector3 Rand, Vector3 Kurbel)> _bewegteBrunnen = new();

    private void BrunnenZurueckstellen()
    {
        foreach (var b in _bewegteBrunnen.Keys)
            if (IsInstanceValid(b))
            {
                b.SetInstanceShaderParameter("hub", Vector4.Zero);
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
        k.Leute = [.. k.Leute, k.Knecht];
    }

    private const float EinzelFuellen = 1.85f;

    private void Kurbeln(Loeschkette k, Helfer h, double t)
    {
        h.Greift = false;
        h.Eimer.Erste = null;
        h.Links = h.Rechts = null;
        var a = k.Ablauf;
        if (k.Brunnen is not { } b || !IsInstanceValid(b) || t >= a.Ende)
        {
            h.Knoten.Visible = false;
            return;
        }

        // Das nächste Schöpfen der Reihe oder eines einzelnen Läufers.
        // Die freie Zeit davor gehört dem Rückweg, dem Hub und dem Gang zum Rand.
        var dauer = 2 * a.Schritt;
        var nr = Math.Max(0, a.LetzterGriff(0, t));
        if (t >= a.Uebernahme(0, nr) + dauer) nr++;
        var start = a.Schwall(nr) < a.Ende ? a.Uebernahme(0, nr) : double.PositiveInfinity;
        var frei = nr > 0 ? a.Uebernahme(0, nr - 1) + dauer : -a.Aufbau;
        Helfer nehmer = k.Leute[0];
        foreach (var person in k.Leute)
        {
            if (person.Nebenrolle is not { Schwall: not null } r) continue;
            var j = Math.Max(0, Math.Floor((t - r.Start) / r.Periode));
            if (t >= r.Start + j * r.Periode + EinzelFuellen) j++;
            var an = r.Start + j * r.Periode;
            if (j > 0) frei = Math.Max(frei, an - r.Periode + EinzelFuellen);
            if (an >= start || an >= a.Ende) continue;
            (start, dauer, nehmer) = (an, EinzelFuellen, person);
        }
        var rueckweg = frei > -a.Aufbau;
        var luecke = start - frei;
        var gehen = Math.Clamp(luecke * 0.28, 0.01, 1.24);
        var vor = Math.Min(4.95, luecke - (rueckweg ? gehen : 0));
        var aktiv = t >= start - vor;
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
        // Seil erst aufwickeln, dann den Griff loslassen. Bis die rechte
        // Hand geschlossen ist, bleibt der volle Eimer unter der Welle.
        var u = (float)((t - start) / dauer);
        double hubzeit = 0;
        if (aktiv)
        {
            if (u < 0 && vor > gehen)
                hubzeit = 0.40 * Math.Clamp((t - start + vor) / (vor - gehen), 0, 1);
            else if (u < 0.49f)
                hubzeit = 0.40 + 0.14 * Math.Clamp((u - 0.24) / 0.25, 0, 1);
            else if (u < 0.70f)
                hubzeit = 0.54 + 0.16 * (u - 0.49) / 0.21;
            else hubzeit = u;
        }
        var hub = Loeschablauf.Brunnenhub.Bei(hubzeit, 0);
        b.SetInstanceShaderParameter("hub", new Vector4(hub.Hoehe, hub.Auszug, hub.Kippen, hub.Wasser));
        // Beim Ausgießen ist der Henkel ausgehakt. Der Knoten hängt
        // lotrecht unter der Welle, die Kurbel steht solange still.
        var seil = hub with { Auszug = 0 };
        b.SetInstanceShaderParameter("kurbel", seil.Winkel);
        var ort = GlobalTransform.AffineInverse() * b.GlobalTransform;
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
            var blick = -achse.Rotated(Vector3.Up, -1.02f * Mathf.SmoothStep(0.28f, 1, x));
            return new(Blickbasis(blick), AufFuss(Flach(punkt)));
        }
        var stand = Stand(weg);
        h.Knoten.Transform = stand;
        h.FussLinks = Kettenschritt(Stand, weg, 4, 0);
        h.FussRechts = Kettenschritt(Stand, weg, 4, 1);
        h.Aufmerksamkeit = Mathf.Lerp(0.5f + 0.45f * Mathf.Cos(seil.Winkel), 1, weg);
        var anKurbel = 1 - Mathf.SmoothStep(0, 0.21f, weg);
        if (anKurbel > 0)
        {
            h.Eimer.Griff = mitte + ort.Basis * new Vector3(0, -0.302f, 0.161f).Rotated(Vector3.Right, seil.Winkel);
            h.Eimer.Blick = ort.Basis.Orthonormalized().Rotated(Vector3.Up, Mathf.Pi);
            h.Links = new(h.Eimer, Vector3.Zero, anKurbel, Kurbel: true);
        }
        if (u is < 0 or >= 1) return;

        var drehpunkt = new Vector3(0, 1.13f + hub.Hoehe, 0.116f + hub.Auszug);
        Vector3 AmKuebel(Vector3 p) => ort * (drehpunkt + p.Rotated(Vector3.Right, hub.Kippen));
        if (nehmer.Pose.Art == Loeschablauf.Arbeit.Fuellen && hubzeit > 0.54)
        {
            // Der Löscheimer bekommt genau das Wasser, das der Holzeimer verliert.
            nehmer.Eimer.Wasser = 1 - hub.Wasser;
            if (hub.Wasser > 0) nehmer.Eimer.Lippe = AmKuebel(new(0, 0.024f, 0.16f));
        }

        // Am Bogen neben dem Seilknoten greifen. Die Linke kommt unter
        // den Boden und hebt ihn bis zum Guss. Erst am Seil wieder lösen.
        var greifen = Mathf.SmoothStep(0, 0.235f, u) - Mathf.SmoothStep(0.935f, 1, u);
        if (greifen <= 0) return;
        h.Eimer.Griff = ort * (drehpunkt + new Vector3(0.070f, 0.158f, 0));
        h.Eimer.Blick = ort.Basis.Orthonormalized().Rotated(Vector3.Up, Mathf.Pi);
        h.Rechts = new(h.Eimer, Vector3.Zero, greifen, Brunnen: true);
        var stuetzen = Mathf.SmoothStep(0.30f, 0.435f, u) - Mathf.SmoothStep(0.79f, 0.90f, u);
        if (stuetzen > 0)
            h.Links = new(h.Eimer, AmKuebel(new(0.157f, -0.267f, 0.018f)) - h.Eimer.Griff,
                stuetzen, 1, Brunnen: true);
    }

    private Vector3 Schoepfen(Loeschkette k, float u, out float wasser)
    {
        float Abschnitt(float an, float aus) => Mathf.SmoothStep(an, aus, u);
        if (k.Brunnen is not { } b || !IsInstanceValid(b))
        {
            // Am Ufer den Löscheimer selbst eintauchen.
            wasser = Abschnitt(0.34f, 0.59f);
            return k.Rand + Vector3.Up * (0.25f + 0.76f * (1 - Abschnitt(0.1f, 0.38f) + Abschnitt(0.45f, 0.8f)));
        }

        wasser = 0; // Erst der Guss des Knechts füllt diesen Eimer.
        return k.Rand + Flach(k.Quelle - k.Rand).Normalized() * 0.39f - Vector3.Up * 0.025f;
    }
}
