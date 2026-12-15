using Godot;
using Reichsgilde.Core.Gefahren;

namespace Reichsgilde;

public partial class Stadtansicht
{
    private bool StandFrei(Vector3 p) =>
        !(_begehbar?.Abstand(p.X, p.Z) < Begehbarkeit.Koerper ||
          PlatzBei(p)?.Flaeche?.Abstand(p.X, p.Z) < Begehbarkeit.Koerper ||
          _karte?.Gelaendeform.Wasser.IstWasser(p.X, p.Z) == true);

    private sealed record Uferzugang(Vector3 Stand, Vector3 Rand, Vector3[] Weg);

    // Einmal beim Aufbau. Am Fluss und See kann jeder Träger selbst schöpfen.
    // Die Fächerwege münden direkt wieder in den ersten freien Wegabschnitt.
    private Uferzugang? UferStellen(Loeschkette k, int i, Vector3 platz)
    {
        var a = k.Ablauf;
        var traeger = i >= a.Fest;
        if (a.Plan.Quelle.Art != Wasserquellenart.Ufer || _karte?.Gelaendeform.Wasser is not { } wasser ||
            !traeger && (i != 0 || a.Plan.Traeger > 0)) return null;
        var hinaus = Flach(k.Rand - k.Quelle).Normalized();
        var entlang = Vector3.Up.Cross(hinaus);
        for (int nr = 0; nr < (traeger ? 11 : 1); nr++)
        {
            var ansatz = platz + entlang * (0.95f * Loeschablauf.Uferplatz(nr));
            for (int j = -5; j <= 14; j++)
            {
                var punkt = ansatz + hinaus * (0.10f * j);
                if (wasser.An(punkt.X, punkt.Z) is not { } w) continue;
                if ((w.Name.Length > 0 ? w.Name : $"wasser:{w.Nummer}") != a.Plan.Quelle.Kennung) break;
                var rand = new Vector3(punkt.X, (float)w.Spiegel, punkt.Z);
                if (!traeger) return new(platz, rand, []);
                var stand = Flach(punkt - hinaus * 0.48f);
                if (!StandFrei(stand) || k.Leute.Any(h => h != null && Flach(stand - h.Platz).Length() < 0.77f)) break;
                var ort = AufFuss(stand);
                if (Mathf.Abs(ort.Y - rand.Y) > 1.2f) break;
                var anschluss = k.Weg[0].MoveToward(k.Weg[1], 3.2f);
                if (!ZugangFrei(stand, anschluss)) break;
                Vector3[] weg = anschluss == k.Weg[1] ? [stand, .. k.Weg[1..]] : [stand, anschluss, .. k.Weg[1..]];
                return new(ort, rand, weg);
            }
        }
        return null; // An einer Engstelle bleibt die Warteschlange auf dem Kernweg.
    }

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

    // Ein Brunnen hat auch bei mehreren Bränden nur einen Holzeimer. Pro Bild
    // zeichnet die erste gerade schöpfende Kette den Hub und den Wasserstrahl.
    private readonly HashSet<MeshInstance3D> _bewegteBrunnen = new();

    private void BrunnenZurueckstellen()
    {
        foreach (var b in _bewegteBrunnen)
            if (IsInstanceValid(b)) b.SetInstanceShaderParameter("hub", Vector3.Zero);
        _bewegteBrunnen.Clear();
    }

    private Vector3 Schoepfen(Loeschkette k, Helfer h, float u, out float wasser)
    {
        float Abschnitt(float an, float aus) => Mathf.SmoothStep(an, aus, u);
        wasser = Abschnitt(0.55f, 0.74f);
        if (k.Brunnen is not { } b || !IsInstanceValid(b))
        {
            // Am Ufer den Löscheimer selbst eintauchen.
            wasser = Abschnitt(0.34f, 0.59f);
            return (h.Wasserrand ?? k.Rand) + Vector3.Up * (0.25f + 0.76f * (1 - Abschnitt(0.1f, 0.38f) + Abschnitt(0.45f, 0.8f)));
        }

        // Unterkante des Holzeimers in Ruhe 85 cm, Schachtwasser 35 cm, Rand 92 cm.
        var senken = Abschnitt(0, 0.22f) - Abschnitt(0.24f, 0.46f);
        var heben = Abschnitt(0.32f, 0.46f) - Abschnitt(0.89f, 1);
        var ziehen = Abschnitt(0.44f, 0.57f) - Abschnitt(0.76f, 0.91f);
        var winkel = 1.5f * (Abschnitt(0.5f, 0.67f) - Abschnitt(0.71f, 0.82f));
        var hub = new Vector3(0.23f * heben - 0.74f * senken, 0.63f * ziehen, winkel);
        var ziel = k.Rand + Flach(k.Quelle - k.Rand).Normalized() * 0.29f;
        if (!_bewegteBrunnen.Add(b)) return ziel + Vector3.Up * 0.15f;
        b.SetInstanceShaderParameter("hub", hub);
        var ort = GlobalTransform.AffineInverse() * b.GlobalTransform;
        var lippe = ort * (new Vector3(0, 1.13f + hub.X, 0.116f + hub.Y)
            + new Vector3(0, 0.024f, 0.16f).Rotated(Vector3.Right, winkel));
        if (u > 0.55f && u < 0.74f) h.Eimer.Lippe = lippe;
        return ziel + Vector3.Up * 0.15f;
    }
}
