using Godot;
using static Reichsgilde.Loeschablauf.Arbeit;

namespace Reichsgilde;

public partial class Stadtansicht
{
    // Pro Grenzpunkt nur ein Weltziel. Der Griff geht bei u=1 in u=0 des
    // Nachbarn über, auch wenn zwischen zwei Bildern mehrere Wechsel liegen.
    private static Vector3 Wechselgriff(Loeschkette k, int grenze)
    {
        var a = k.Ablauf;
        if (a.Plan.Traeger > 0 && (grenze == 0 || grenze == a.Fest))
        {
            var h = k.Leute[grenze == 0 ? 0 : a.Fest - 1];
            var richtung = (k.Weg[^2] - k.Weg[^1]).Normalized();
            return h.Platz + Flach(k.Weg[^1] - h.Platz) * 0.53f + richtung * (a.Reihe == 1 ? 0.42f : 0.24f)
                + Vector3.Up * h.Hoehe;
        }
        var links = k.Leute[(grenze + a.Fest - 1) % a.Fest];
        var rechts = k.Leute[grenze % a.Fest];
        var innen = (links.Blick + rechts.Blick) * 0.15f;
        return (links.Platz + rechts.Platz) / 2 + innen + Vector3.Up * ((links.Hoehe + rechts.Hoehe) / 2);
    }

    private static Vector3 Ablage(Loeschkette k, int nummer)
    {
        var a = k.Ablauf;
        var ende = k.Leute[a.Fest - 1];
        var weg = a.Reihe > 1 ? ende.Platz - k.Leute[a.Fest - 2].Platz : k.Quelle - ende.Platz;
        var hinten = Flach(weg).Normalized();
        var innen = a.Reihe > 1 ? ende.Blick : hinten.Cross(Vector3.Up);
        if (a.Plan.Traeger == 0 && a.Reihe > 1)
            return (ende.Platz + k.Leute[0].Platz) / 2 + hinten * 0.12f + Vector3.Up * (0.43f + nummer * 0.105f);
        return ende.Platz + hinten * (0.44f + 0.39f * (nummer % 2)) +
            innen * 0.25f + Vector3.Up * (0.43f + 0.105f * (nummer / 2));
    }

    private static Vector3 Ausgussgriff(Helfer h, Vector3 vor) =>
        h.Platz + vor * 0.46f + Vector3.Up * (h.Hoehe + 0.28f);

    private static Vector3 Tragegriff(Helfer h) =>
        h.Knoten.Position + Vector3.Up * (h.Hoehe - 0.09f) + h.Knoten.Basis.Z * 0.36f;

    private (Vector3 Richtung, bool Heiss) EimerVorbereiten(Loeschkette k, double t)
    {
        var a = k.Ablauf;
        var schuetter = k.Leute[a.Schuetter];
        _braende.TryGetValue(k.Brandkennung, out var brand);
        if (!k.ZielGeprueft && brand != null && IsInstanceValid(brand.Wurzel))
        {
            k.ZielGeprueft = true;
            // Die Anker sind im Modellraum, auch bei gedrehten Häusern und Hauszeilen.
            // Bei einem unerreichbaren Fenster bleibt das Wandstück unter dem Brand.
            var ort = GlobalTransform.AffineInverse() * brand.Wurzel.GlobalTransform;
            var bester = 3.2f;
            foreach (var anker in brand.Oeffnungen)
            {
                var punkt = ort * anker.Mitte;
                var abstand = Flach(schuetter.Platz - punkt);
                var meter = abstand.Length();
                if (meter < 0.9f || meter >= bester || punkt.Y - schuetter.Platz.Y is < 1.1f or > 3.1f) continue;
                if ((ort.Basis * anker.Normale).Normalized().Dot(abstand.Normalized()) < 0.5f) continue;
                bester = meter;
                k.Ziel = punkt;
            }
        }
        var vor = Flach(k.Ziel - schuetter.Platz).Normalized();
        var abbau = k.Phase == Reichsgilde.Core.Gefahren.Loeschphase.Abbau;
        var abgestellt = a.Leergut(Math.Min(t, a.Ende));
        for (int j = 0; j < abgestellt; j++)
            k.Eimer.Zeigen(Ablage(k, j), Basis.Identity, 0, 0);
        for (int i = 0; i < k.Leute.Length; i++)
        {
            var h = k.Leute[i];
            var pose = h.Pose;
            if (!pose.MitEimer || !IsInstanceValid(h.Knoten)) continue;
            var u = (float)pose.Anteil;
            var griff = Tragegriff(h);
            var blick = h.Knoten.Basis;
            var kippen = 0f;
            var wasser = pose.Art is Rueckgabe or Rueckweg || abbau && pose.Art == Fuellen ? 0f : 1f;
            var bleibt = h.AmOrt && i < a.Fest;
            var an = bleibt ? Wechselgriff(k, i) : griff;
            var ab = bleibt ? Wechselgriff(k, i + 1) : griff;
            var hoch = h.Platz + Vector3.Up * h.Hoehe + h.Blick * 0.32f;
            if (h.AmOrt)
            {
                if (i == a.Fest - 1 && pose.Art is Rueckgabe or Schuetten &&
                    a.Abholzeit(pose.Lieferung) > t + (1 - pose.Anteil) * a.Schritt * (a.Reihe == 1 ? 2 : 1) + 1e-6)
                    ab = Ablage(k, abgestellt);
                if (i == 0 && pose.Art == Fuellen && pose.Lieferung < a.Vorrat + a.Reihe + 1)
                    an = Ablage(k, abgestellt);
                switch (pose.Art)
                {
                    case Fuellen when !abbau:
                        var ziel = Schoepfen(k, h, u, out wasser);
                        var quelle = Flach((h.Wasserrand ?? k.Rand) - h.Knoten.Position).Normalized();
                        var wenden = Mathf.SmoothStep(0, 0.28f, u) - Mathf.SmoothStep(0.73f, 1, u);
                        blick = Blickbasis(h.Blick.Lerp(quelle, wenden));
                        griff = an.Lerp(ziel, Mathf.SmoothStep(0, 0.28f, u)).Lerp(ab, Mathf.SmoothStep(0.73f, 1, u));
                        break;
                    case Schuetten:
                        var schwung = Mathf.SmoothStep(0.19f, 0.56f, u) - Mathf.SmoothStep(0.74f, 1, u);
                        blick = Blickbasis(h.Blick.Lerp(vor, schwung));
                        griff = an.Lerp(hoch, Mathf.SmoothStep(0, 0.3f, u))
                            .Lerp(Ausgussgriff(h, vor), schwung).Lerp(ab, Mathf.SmoothStep(0.75f, 1, u));
                        kippen = 1.94f * (Mathf.SmoothStep(0.55f, 0.72f, u) - Mathf.SmoothStep(0.75f, 0.97f, u));
                        wasser = 1 - Mathf.SmoothStep(0.6f, 0.72f, u);
                        break;
                    case Reichen:
                    case Rueckgabe:
                        griff = u < 0.5f ? an.Lerp(hoch, Mathf.SmoothStep(0, 0.5f, u)) :
                            hoch.Lerp(ab, Mathf.SmoothStep(0.5f, 1, u));
                        griff.Y -= 0.055f * Mathf.Sin(Mathf.Pi * u);
                        kippen = (pose.Art == Rueckgabe ? 0.14f : 0.04f) * Mathf.Sin(Mathf.Tau * u);
                        break;
                    case Tragen:
                        griff = griff.Lerp(Wechselgriff(k, 0), Mathf.SmoothStep(0.82f, 1, u));
                        break;
                    case Rueckweg:
                        var rueckgabe = a.Schwall(pose.Lieferung) + (a.Reihe == 1 ? 0.8 : a.Reihe + 0.8) * a.Schritt;
                        var nehmen = a.Abholzeit(pose.Lieferung) > rueckgabe + 1e-6 ? Ablage(k, abgestellt) : Wechselgriff(k, a.Fest);
                        griff = nehmen.Lerp(griff, Mathf.SmoothStep(0, 0.17f, u));
                        break;
                }
                if (bleibt)
                {
                    var zumGriff = Flach(griff - h.Platz).Normalized();
                    var anteil = pose.Art is Schuetten or Fuellen ? 0.92f : k.Fern ? 0.86f : 0.38f;
                    h.Knoten.Basis = Blickbasis(h.Blick.Lerp(zumGriff, anteil));
                }
            }
            // Während des Aufbaus beim Aufstellen weich aus der Tragehaltung in den ersten Griff.
            if (t < 0 && bleibt)
            {
                var seit = (float)(t + a.Aufbau - h.Los) - h.Laenge / h.Tempo;
                griff = Tragegriff(h).Lerp(griff, Mathf.SmoothStep(0, 0.45f, seit));
            }
            if (abbau && i != a.Schuetter)
                griff = griff.Lerp(Tragegriff(h), Mathf.SmoothStep(0, 0.22f, (float)(t - a.Ende)));
            var eimer = h.Eimer;
            (eimer.Griff, eimer.Blick, eimer.Kippen, eimer.Wasser) = (griff, blick, kippen, wasser);
            var mass = blick.X * 0.07f;
            // Bei der Übergabe liegt die eigene Hand auf der näheren Hälfte.
            // Nur im Alleingriff gleitet sie zur anderen Marke. Zwei Hände
            // desselben Helfers lassen die zweite Marke rechtzeitig frei.
            var rechts = bleibt ? 1 - 2 * Mathf.SmoothStep(0.10f, 0.35f, u) : -1;
            var links = bleibt ? 1 - 2 * Mathf.SmoothStep(0.68f, 0.90f, u) : 1;
            if (!bleibt || u <= 0.61f || pose.Art == Schuetten && u < 0.83f)
                h.Rechts = new(eimer, mass * rechts);
            if (!bleibt || u >= 0.39f || pose.Art == Fuellen && u >= 0.36f)
                h.Links = new(eimer, mass * links);
            if (pose.Art == Schuetten && u is > 0.28f and < 0.83f && h.AmOrt)
                h.Links = new(eimer, -Vector3.Up * 0.15f - (blick * new Basis(Vector3.Right, kippen)).Y * 0.28f, true);
            if (!bleibt) continue;
            // Die zweite Hand liegt vor und nach dem Wechsel kurz mit am Henkel.
            if (u < 0.09f && i > 0 && k.Leute[i - 1].AmOrt && !k.Leute[i - 1].Pose.MitEimer)
                k.Leute[i - 1].Links = new(eimer, -mass);
            if (u > 0.91f && i + 1 < a.Fest && k.Leute[i + 1].AmOrt && !k.Leute[i + 1].Pose.MitEimer)
                k.Leute[i + 1].Rechts = new(eimer, mass);
        }
        return (vor, brand?.Haus is { Stand.Flamme: > 0 } feuer && IsInstanceValid(feuer));
    }

    private void SchwallZeigen(Loeschkette k, double t, Vector3 vor, bool heiss)
    {
        var a = k.Ablauf;
        var j = a.LetzterSchwall(t);
        var seit = (float)(t - a.Schwall(j));
        var fliegt = j >= k.ErsterSchwall && t < a.Ende && seit < 2;
        k.Schwall.Visible = fliegt && heiss && (!k.Fern || _kamera.Size < 100);
        if (!fliegt) return;
        var h = k.Leute[a.Schuetter];
        if (k.Abwurf != j)
        {
            k.Abwurf = j;
            // Den Ursprung einmal an der korrigierten Lippe abnehmen. Der
            // fliegende Schwall folgt dem zurückschwingenden Eimer nicht.
            if (h.Pose.Lieferung == j && h.Pose.MitEimer && seit < 0.24f)
            {
                var neigung = h.Eimer.Blick * new Basis(Vector3.Right, h.Eimer.Kippen);
                k.Abwurfort = h.Eimer.Griff - Vector3.Up * 0.15f + neigung.Z * (k.Fern ? 0.225f : 0.15f);
            }
            else k.Abwurfort = Ausgussgriff(h, vor) + vor * 0.11f - Vector3.Up * 0.26f;
        }
        var start = k.Abwurfort;
        var hoehe = k.Ziel.Y - h.Platz.Y < 1 ? start.Y + 0.8f : k.Ziel.Y;
        var ziel = new Vector3(k.Ziel.X, hoehe, k.Ziel.Z);
        var blick = Blickbasis(vor);
        // Das Spritzernetz erreicht z=1 bei y=0,8. Die Scherung passt die
        // Zielhöhe an und lässt die vertikale Beschleunigung unverändert.
        blick.Z = Flach(ziel - start) + Vector3.Up * (hoehe - start.Y - 0.8f);
        k.Schwall.Transform = new(blick, start);
        k.Schwall.Impuls(seit);
        // Das ausgetretene Wasser behält seine Flugbahn, auch wenn die Hände zurückschwingen.
        const float flug = 0.49f;
        Vector3 Bogen(float alter)
        {
            var u = Mathf.Clamp(alter / flug, 0, 1);
            return start.Lerp(ziel, u) + Vector3.Up * (4.905f * flug * flug * u * (1 - u));
        }
        for (int i = 0; i < 10; i++)
            k.Eimer.Band(Bogen(seit - 0.024f * i), Bogen(seit - 0.024f * (i + 1)));
    }
}
