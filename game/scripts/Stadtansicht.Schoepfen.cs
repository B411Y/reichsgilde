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
        h.Links = null;
        var a = k.Ablauf;
        if (k.Brunnen is not { } b || !IsInstanceValid(b) || t >= a.Ende)
        {
            h.Knoten.Visible = false;
            return;
        }

        // Das nächste Schöpfen der Reihe oder eines einzelnen Läufers.
        // Der Hub darf bis zu 1,7 s vor dem Eintreffen des Löscheimers beginnen.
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
        var vor = Math.Clamp(start - frei, 0, 1.7);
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
        var hub = aktiv ? Loeschablauf.Brunnenhub.Bei((t - start) / dauer, vor / dauer) : default;
        b.SetInstanceShaderParameter("hub", new Vector4(hub.Hoehe, hub.Auszug, hub.Kippen, hub.Wasser));
        b.SetInstanceShaderParameter("kurbel", hub.Winkel);
        var ort = GlobalTransform.AffineInverse() * b.GlobalTransform;
        if (nehmer.Pose.Art == Loeschablauf.Arbeit.Fuellen && nehmer.Pose.Anteil is > 0.54 and < 0.70)
            nehmer.Eimer.Lippe = ort * (new Vector3(0, 1.13f + hub.Hoehe, 0.116f + hub.Auszug)
                + new Vector3(0, 0.024f, 0.16f).Rotated(Vector3.Right, hub.Kippen));

        var achse = ort.Basis.X.Normalized();
        var mitte = ort * new Vector3(1.075f, 1.682f, 0);
        h.Knoten.Visible = true;
        Stellen(h, mitte + achse * 0.29f - ort.Basis.Z.Normalized() * 0.20f, -achse);
        _bewegteBrunnen[b] = (h, rang, ort.Origin, ort.Basis.Z.Normalized(), Flach(h.Knoten.Position - ort.Origin).Normalized());
        h.FussLinks = h.FussRechts = h.Knoten.Transform;
        h.Aufmerksamkeit = 0.5f + 0.45f * Mathf.Cos(hub.Winkel);
        h.Eimer.Griff = mitte + ort.Basis * new Vector3(0, -0.302f, 0.161f).Rotated(Vector3.Right, hub.Winkel);
        h.Eimer.Blick = ort.Basis.Orthonormalized().Rotated(Vector3.Up, Mathf.Pi);
        h.Links = new(h.Eimer, Vector3.Zero, Kurbel: true);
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

        wasser = Abschnitt(0.54f, 0.70f);
        return k.Rand + Flach(k.Quelle - k.Rand).Normalized() * 0.35f + Vector3.Up * 0.12f;
    }
}
