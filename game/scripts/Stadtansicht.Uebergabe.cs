using Godot;
using static Reichsgilde.Loeschablauf.Arbeit;

namespace Reichsgilde;

public partial class Stadtansicht
{
    // Beide Beteiligten benutzen auch beim Wechsel des Besitzers dieselbe
    // Griffmitte und Bügelachse. Der Eimer ruht kurz zwischen den Händen.
    private static Vector3 Wechselgriff(Helfer von, Helfer nach) =>
        (von.Platz + nach.Annahme) / 2
        + Vector3.Up * ((von.Hoehe + nach.Hoehe) / 2);

    private static Vector3 Leergriff(Loeschkette k)
    {
        var h = k.Leute[k.Ablauf.Schuetter];
        return (h.Platz + k.Leute[k.Ablauf.Fest].Platz) / 2 + Vector3.Up * h.Hoehe;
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
        var feuer = brand?.Haus is { } haus && IsInstanceValid(haus) && haus.Stand.Flamme > 0 ? haus : null;
        // Schon beim Ausholen zielen. Während des Flugs bleibt der Anker fest,
        // auch wenn an einem näheren Fenster gerade eine Flamme anspringt.
        var schwall = a.LetzterSchwall(t + 0.7 * a.Schritt);
        if (feuer != null && schwall >= k.ErsterSchwall && k.ZielFuerSchwall != schwall)
        {
            k.ZielFuerSchwall = schwall;
            var ort = GlobalTransform.AffineInverse() * feuer.GlobalTransform;
            if (feuer.Loeschziel(ort, schuetter.Platz) is { } ziel)
            {
                if (k.Probe != null && k.Ziel != ziel)
                    GD.Print($"[loeschziel] {a.Plan.BrandId} Schwall {schwall}, Feueranker {ziel}, Höhe über Stand {ziel.Y - schuetter.Platz.Y:0.00} m");
                k.Ziel = ziel;
            }
        }
        var vor = Flach(k.Ziel - schuetter.Platz).Normalized();
        for (int i = 0; i < a.Anzahl; i++)
        {
            var h = k.Leute[i];
            var pose = h.Pose;
            if (!h.AmOrt || !IsInstanceValid(h.Knoten)) continue;
            if (pose.Art == AmWasser && k.Winde is { } ablage)
            {
                // Ab dem Aufsetzen zeichnet die Bodenreihe den Eimer.
                // Beide Hände lösen sich noch am selben unbewegten Bügel.
                var los = (float)(pose.Anteil * a.Halt);
                var halten = 1 - Mathf.SmoothStep(0.06f, 0.44f, los);
                if (halten > 0)
                {
                    var j = a.LaeuferLieferung(i - a.Fest, t);
                    h.Eimer.Griff = Bodenplatz(k, ablage, a.Stellplatz(j));
                    h.Eimer.Blick = ablage.Ablageblick;
                    h.Eimer.Fest = 1;
                    h.Rechts = new(h.Eimer, -h.Eimer.Blick.X * 0.07f, halten);
                    h.Links = new(h.Eimer, h.Eimer.Blick.X * 0.07f, halten);
                }
            }
            if (!pose.MitEimer) continue;
            var u = (float)pose.Anteil;
            var eimer = h.Eimer;
            var hoch = h.Platz + Vector3.Up * h.Hoehe + h.Blick * 0.32f;
            var an = i > 0 && i < a.Fest ? Wechselgriff(k.Leute[i - 1], h) : hoch;
            var ab = i < a.Schuetter ? Wechselgriff(h, k.Leute[i + 1]) : a.Plan.Traeger > 0 ? Leergriff(k) : hoch;
            var griff = hoch;
            var blick = Blickbasis(h.Blick);
            var kippen = 0f;
            var wasser = 1f;
            var dauer = (float)(pose.Art == Rueckweg ? a.Laufzeit : a.Griffdauer(i, pose.Lieferung));
            var seit = u * dauer;
            var noch = dauer - seit;
            float S(float von, float bis) => Mathf.SmoothStep(von, bis, u);
            switch (pose.Art)
            {
                case Fuellen:
                    if (k.Winde is { } winde)
                    {
                        var abheben = S(0.57f, 0.79f);
                        var geben = a.Reihe == 1 ? S(0.78f, 0.98f) : h.Anbieten;
                        blick = winde.Buegel.Slerp(blick, abheben);
                        griff = winde.Angebot(false).Lerp(Tragegriff(h), abheben).Lerp(a.Reihe == 1 ? hoch : ab, geben);
                        break;
                    }
                    var ziel = Schoepfen(k, u, out wasser);
                    var quelle = Flach(k.Rand - h.Platz).Normalized();
                    var weiter = a.Reihe == 1 ? S(0.72f, 0.98f) : h.Anbieten;
                    var wenden = S(0, 0.28f) * (1 - weiter);
                    blick = blick.Slerp(Blickbasis(quelle), wenden);
                    griff = hoch.Lerp(ziel, S(0, 0.28f))
                        .Lerp(Tragegriff(h), S(0.70f, 0.86f)).Lerp(ab, weiter);
                    break;
                case Schuetten:
                    var schwung = S(0.19f, 0.56f) - S(0.74f, 0.97f);
                    blick = blick.Slerp(Blickbasis(vor), schwung);
                    griff = an.Lerp(hoch, S(0.05f, 0.3f))
                        .Lerp(Ausgussgriff(h, vor), schwung).Lerp(ab, S(0.75f, 0.97f));
                    kippen = 1.94f * (S(0.55f, 0.72f) - S(0.75f, 0.97f));
                    wasser = 1 - S(0.6f, 0.72f);
                    break;
                case Reichen:
                    // Den Schwung variieren, die gemeinsamen Haltezeiten beibehalten.
                    var pause = Mathf.Clamp((dauer / (float)a.Weitergabe - 1) * 0.36f, 0, 0.22f);
                    var v = S(0.12f + 0.06f * h.Schwung + pause, 0.86f);
                    var tragen = Tragegriff(h) + Vector3.Up * 0.045f;
                    griff = an.Lerp(tragen, S(0.12f, 0.38f)).Lerp(ab, h.Anbieten);
                    kippen = 0.035f * Mathf.Sin(Mathf.Tau * v);
                    break;
                case Rueckweg:
                    var nehmen = Mathf.SmoothStep(0, 0.25f, seit);
                    griff = ab.Lerp(Tragegriff(h), nehmen);
                    blick = Blickbasis(schuetter.Blick).Slerp(h.Knoten.Basis, nehmen);
                    if (k.Winde is { } rueckgabe)
                    {
                        var platz = Bodenplatz(k, rueckgabe, a.Stellplatz(pose.Lieferung));
                        var legen = 1 - Mathf.SmoothStep(0, 0.60f, noch);
                        griff = griff.Lerp(platz, legen);
                        blick = blick.Slerp(rueckgabe.Ablageblick, legen);
                        eimer.Fest = 1 - Mathf.SmoothStep(0, 0.18f, noch);
                    }
                    else
                    {
                        var unten = AufFuss(Flach(h.Knoten.Position)) + h.Knoten.Basis.Z * 0.30f + Vector3.Up * 0.43f;
                        griff = griff.Lerp(unten, 1 - Mathf.SmoothStep(0, 0.38f, noch));
                    }
                    wasser = 0;
                    break;
            }
            // Ohne Läufer legt der Schütter das Leergut selbst zurück.
            if (pose.Art == Schuetten && a.Plan.Traeger == 0 && k.Winde is { } allein)
            {
                var legen = S(0.76f, 1);
                griff = griff.Lerp(Bodenplatz(k, allein, 0), legen);
                blick = blick.Slerp(allein.Ablageblick, legen);
                eimer.Fest = S(0.90f, 1);
            }
            if (i < a.Fest)
            {
                if (i > 0) blick = Blickbasis(k.Leute[i - 1].Blick + h.Blick).Slerp(blick, S(0.10f, 0.42f));
                if (i < a.Schuetter) blick = blick.Slerp(Blickbasis(k.Leute[i + 1].Blick + h.Blick), h.Anbieten);
            }
            (eimer.Griff, eimer.Blick, eimer.Kippen, eimer.Wasser) = (griff, blick, kippen, wasser);
            var mass = blick.X * 0.07f;
            if (pose.Art == Rueckweg)
            {
                h.Rechts = new(eimer, mass * (1 - 2 * Mathf.SmoothStep(0.09f, 0.30f, seit)));
                var dazu = Mathf.SmoothStep(0.30f, 0.50f, seit);
                if (dazu > 0) h.Links = new(eimer, mass, dazu);
                if (seit < 0.27f) schuetter.Links = new(eimer, -mass, 1 - Mathf.SmoothStep(0.07f, 0.27f, seit));
                continue;
            }

            // Eine Hand bleibt stets fest. Erst die freie Hand schließen, dann
            // die andere öffnen. In der Mitte liegen beide am eigenen Bügel.
            var werfen = pose.Art == Schuetten;
            var rechts = 1 - (werfen ? S(0.74f, 0.87f) : S(0.54f, 0.71f));
            var links = werfen ? S(0.16f, 0.32f) : S(0.27f, 0.46f);
            var brunnen = pose.Art == Fuellen && k.Winde.HasValue;
            if (brunnen)
            {
                rechts = 1 - S(0.71f, 0.81f);
                links = S(0.58f, 0.70f);
                if (rechts > 0) h.Rechts = new(eimer, mass, rechts);
            }
            else if (rechts > 0) h.Rechts = new(eimer, mass * (1 - 2 * S(0.11f, 0.27f)), rechts);
            if (links > 0)
            {
                var boden = -Vector3.Up * 0.15f - (blick * new Basis(Vector3.Right, kippen)).Y * 0.28f;
                var stuetze = werfen ? S(0.16f, 0.32f) - S(0.74f, 0.89f) : 0;
                var versatz = brunnen ? -mass : mass * (1 - 2 * S(0.71f, 0.88f));
                h.Links = new(eimer, versatz.Lerp(boden, stuetze), links, stuetze);
            }
            var fenster = Mathf.Min(0.27f, dauer * 0.27f);
            float Anteil(float z) => 1 - Mathf.SmoothStep(fenster * 0.36f, fenster, z);
            if (seit < fenster && i > 0 && k.Leute[i - 1].AmOrt)
                k.Leute[i - 1].Links = new(eimer, -mass, Anteil(seit));
            // Die Rechte erst am angekommenen Bügel schließen. Bei der
            // Übernahme hält die Linke des Gebers ihn noch kurz fest.
            var kontakt = Mathf.Min(0.095f, dauer * (i == 0 ? 0.05f : 0.14f));
            if (noch < kontakt && i < a.Schuetter && k.Leute[i + 1].AmOrt)
                k.Leute[i + 1].Rechts = new(eimer, mass, 1 - Mathf.SmoothStep(0, kontakt, noch));
            if (noch < 0.26f && werfen && a.Plan.Traeger > 0)
                k.Leute[a.Fest + pose.Lieferung % a.Plan.Traeger].Rechts = new(eimer, mass, Anteil(noch));
        }
        return (vor, feuer != null);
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
            k.Aufschlag = k.Ziel;
            k.Schwall.Flugbahn(k.Abwurfort, k.Aufschlag);
        }
        Wasserflug(k, k.Schwall, k.Abwurfort, k.Aufschlag, seit);
    }

    private static void Wasserflug(Loeschkette k, Wasserspritzer strahl, Vector3 start, Vector3 ziel, float seit)
    {
        strahl.Impuls(seit);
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
