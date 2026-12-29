using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;

namespace Reichsgilde.Core.Wirtschaft;

/// <summary>Die Bahn einer gebuchten Fahrt für die Darstellung: wo der Karren zu welcher Minute ist.</summary>
public sealed partial class Stadtwirtschaft
{
    /// <summary>
    /// Die ganze gebuchte Fahrt dieses Karrens von der Abfahrt bis zur Heimkehr, die Standzeit als zwei Punkte am selben Ort, ebenso das Warten vor dem
    /// Stadttor und an der Klappbrücke. Bei einem Halt ohne Ende hört sie am Halt auf; die Ausfahrt kommt dazu, sobald sie gebucht ist, die Punkte davor bleiben
    /// gleich. Null ohne Buchung. Sie folgt ganz aus der Buchung (<see cref="Marktbuchung.MinutenHin"/>): vor und nach dem Laden dieselbe, auch wenn sich
    /// Belag oder Jahreszeit inzwischen geändert haben.
    /// </summary>
    public IReadOnlyList<Bahnpunkt>? Karrenbahn(Karren karren)
    {
        if (karren.Buchung is not { } b) return null;
        if (b.Bahn is { } fertig) return fertig;
        b.BahnHin ??= WegDerBuchung(b, vomHalt: false) is { } hin ? BahnRechnen(b, hin, vomHalt: false) : Array.Empty<Bahnpunkt>();
        if (b.OhneEnde || b.Halt is null) return b.Bahn = b.BahnHin;
        return b.Bahn = WegDerBuchung(b, vomHalt: true) is { } heim ? b.BahnHin.Concat(BahnRechnen(b, heim, vomHalt: true)).ToList() : b.BahnHin;
    }

    /// <summary>Ersatz ohne die Minuten der Buchung (ihr Weg hat sich geändert): wie heute gerechnet.</summary>
    private double[] MinutenHeute(Marktbuchung b, Platzfahrt f)
    {
        var tempo = Math.Max(b.Karren!.Daten.MeterJeMinute, 1e-9);
        var bis = new double[f.Punkte.Count];
        for (var i = 0; i < f.Stuecke.Count; i++) bis[i + 1] = bis[i] + Fahrminuten(new[] { f.Stuecke[i] }, tempo);
        return bis;
    }

    /// <summary>Eine feste Zeit auf der Fahrt: bei so vielen gerechneten Minuten ist er zur Minute <paramref name="An"/> dort und fährt zur Minute <paramref name="Weiter"/> weiter.</summary>
    private readonly record struct Bahnzeit(double Bei, double An, double Weiter);

    /// <summary>
    /// Die Zeiten einer Hälfte der Buchung (zum Halt bzw. Ziel oder vom Halt weg) für den Abstand zu anderen Wagen desselben Hofs. Von Hof zu Hof sind es zwei: einmal
    /// vom Starthof aus, einmal auf den Zielhof zu. Jedes Mal neu gerechnet, damit nach dem Laden dasselbe herauskommt.
    /// </summary>
    internal IEnumerable<Hofabstand.Hoffahrt> Hofzeiten(Marktbuchung b, bool vomHalt)
    {
        var hinaus = !vomHalt && b.Start.Art == Fahrzielart.Betrieb;
        var hinein = (vomHalt || b.Halt is null) && b.Ziel.Art == Fahrzielart.Betrieb;
        if (!hinaus && !hinein || WegDerBuchung(b, vomHalt) is not { } f) yield break;
        var (bis, minute) = Zeitplan(b, f, vomHalt);
        if (hinaus) yield return new Hofabstand.Hoffahrt(f, true, bis, minute, b.Klasse);
        if (hinein) yield return new Hofabstand.Hoffahrt(f, false, bis, minute, b.Klasse);
    }

    /// <summary>Die gerechneten Minuten an jedem Punkt und dazu die Spielminute (kommt an oder fährt weiter).</summary>
    private (double[] Bis, Func<double, bool, double> Minute) Zeitplan(Marktbuchung b, Platzfahrt f, bool vomHalt)
    {
        var (stuecke, punkte) = (f.Stuecke, f.Punkte);
        // die Minuten vom Buchen, nicht die von heute: Belag und Jahreszeit können sich geändert haben
        var bis = (vomHalt ? b.MinutenHeim : b.MinutenHin) is { } gebucht && gebucht.Length == punkte.Count ? gebucht : MinutenHeute(b, f);
        double ab = vomHalt ? b.HaltBis!.Value : b.Abfahrt, an = vomHalt ? b.Daheim!.Value : b.Ankunft;

        // In der engen Straße und im Ring gelten die Minuten der Fenster: rückwärts von der Ankunft, vorwärts von der Abfahrt. Davor und danach so gestreckt,
        // dass Abfahrt und Ankunft stimmen.
        var vorwaerts = vomHalt || b.AbAbfahrt;
        var null_ = vorwaerts ? ab : an - bis[^1];
        var (von, letzter) = (int.MaxValue, -1);
        foreach (var (v, z) in f.Teile.Select(t => (t.VonStueck, t.BisStueck)).Concat(f.Bahnen.Select(t => (t.VonStueck, t.BisStueck))))
            (von, letzter) = (Math.Min(von, v), Math.Max(letzter, z));
        var zeiten = new List<Bahnzeit> { new(0, ab, ab) };
        var tor = b.TorVon is not null && !vomHalt ? Torpunkt(f) : ((int Stueck, double Anteil)?)null;
        if (tor is var (ts, ta)) zeiten.Add(new Bahnzeit(bis[ts] + (bis[ts + 1] - bis[ts]) * ta, b.TorVon!.Value, b.TorBis!.Value));
        if (letzter >= 0)
        {
            if (bis[von] > zeiten[^1].Bei) zeiten.Add(new Bahnzeit(bis[von], null_ + bis[von], null_ + bis[von]));
            if (bis[letzter] > zeiten[^1].Bei) zeiten.Add(new Bahnzeit(bis[letzter], null_ + bis[letzter], null_ + bis[letzter]));
        }
        if (vomHalt && b.BrueckeVon is { } bv && Klappbruecke.ErstesStueck(stuecke) is { } br && bis[br] > zeiten[^1].Bei) zeiten.Add(new Bahnzeit(bis[br], bv, b.BrueckeBis!.Value));
        if (bis[^1] > zeiten[^1].Bei) zeiten.Add(new Bahnzeit(bis[^1], an, an));

        double Minute(double bei, bool weiter)
        {
            for (var i = 0; i < zeiten.Count; i++)
            {
                if (Math.Abs(bei - zeiten[i].Bei) < 1e-9) return weiter ? zeiten[i].Weiter : zeiten[i].An;
                if (bei < zeiten[i].Bei) return zeiten[i - 1].Weiter + (zeiten[i].An - zeiten[i - 1].Weiter) * (bei - zeiten[i - 1].Bei) / (zeiten[i].Bei - zeiten[i - 1].Bei);
            }
            return zeiten[^1].Weiter;
        }
        return (bis, Minute);
    }

    private List<Bahnpunkt> BahnRechnen(Marktbuchung b, Platzfahrt f, bool vomHalt)
    {
        var punkte = f.Punkte;
        var (bis, Minute) = Zeitplan(b, f, vomHalt);
        var tor = b.TorVon is not null && !vomHalt ? Torpunkt(f) : ((int Stueck, double Anteil)?)null;
        var liste = new List<Bahnpunkt>();
        double Blick(int i)
        {
            for (var k = i; k + 1 < punkte.Count; k++) if (punkte[k].Abstand(punkte[k + 1]) > 1e-6) return BlickVon(punkte[k], punkte[k + 1]);
            for (var k = Math.Min(i, punkte.Count - 1); k > 0; k--) if (punkte[k - 1].Abstand(punkte[k]) > 1e-6) return BlickVon(punkte[k - 1], punkte[k]);
            return 0;
        }
        void Ecke(Kartenort p, double blick, double bei)
        {
            var (kommt, geht) = (Minute(bei, false), Minute(bei, true));
            liste.Add(new Bahnpunkt(p.X, p.Z, blick, kommt, false, false));
            if (geht > kommt) liste.Add(new Bahnpunkt(p.X, p.Z, blick, geht, false, false));
        }
        void Fest(Ringpunkt p, double bei)
        {
            var minute = Minute(bei, false);
            if (liste.Count > 0 && liste[^1] is { Fest: true } l && Math.Abs(l.X - p.X) + Math.Abs(l.Z - p.Z) < 1e-6 && Math.Abs(l.Minute - minute) < 1e-6) liste.RemoveAt(liste.Count - 1);
            liste.Add(new Bahnpunkt(p.X, p.Z, p.Blick, minute, p.Rueckwaerts, true));
        }

        for (var i = 0; i < punkte.Count; i++)
        {
            if (f.Bahnen.FirstOrDefault(t => t.VonStueck == i) is { } t)
            {
                var (von0, bis0) = (t.VonMeter, t.BisMeter);
                // Pferdewagen aus und in Seitenstraßen biegen eckig ab: fest erst ein Stück weiter, davor der Eckpunkt auf der Straßenmitte
                var seite = f.Teile.FirstOrDefault(s => s.AmRing && !s.VonAussen && !s.AmHof && s.VonStueck == t.VonStueck && s.BisStueck == t.BisStueck);
                if (seite is not null)
                {
                    var tiefe = Math.Min(seite.StelleAussen, Marktring!.FestAusSeitenstrasse(seite.Anschluss, seite.Hinein) ?? seite.StelleAussen);
                    var meter = Marktring.MeterInTiefe(t.Bahn, seite.Anschluss, tiefe, seite.Hinein);
                    if (seite.Hinein) von0 = Math.Clamp(meter, von0, bis0);
                    else bis0 = Math.Clamp(meter, von0, bis0);
                }
                double Bei(double meter) => bis[t.VonStueck] + (bis[t.BisStueck] - bis[t.VonStueck]) * (meter - t.VonMeter) / Math.Max(t.BisMeter - t.VonMeter, 1e-9);
                if (seite is { Hinein: true }) Ecke(punkte[i], Blick(i), bis[i]);
                Fest(t.Bahn.Bei(von0), Bei(von0));
                foreach (var p in t.Bahn.Punkte)
                    if (p.Meter > von0 + 1e-6 && p.Meter < bis0 - 1e-6) Fest(p, Bei(p.Meter));
                Fest(t.Bahn.Bei(bis0), Bei(bis0));
                if (seite is { Hinein: false }) Ecke(punkte[t.BisStueck], Blick(t.BisStueck), bis[t.BisStueck]);
                i = f.Bahnen.Any(n => n.VonStueck == t.BisStueck) ? t.BisStueck - 1 : t.BisStueck;
            }
            else Ecke(punkte[i], Blick(i), bis[i]);
            if (tor is var (s0, a0) && s0 == i && a0 > 0 && i + 1 < punkte.Count)
                Ecke(new Kartenort(punkte[i].X + (punkte[i + 1].X - punkte[i].X) * a0, punkte[i].Z + (punkte[i + 1].Z - punkte[i].Z) * a0), Blick(i), bis[i] + (bis[i + 1] - bis[i]) * a0);
        }
        return liste;
    }

    /// <summary>Blickrichtung von einem Punkt zum anderen (0 Norden, 90 Osten).</summary>
    private static double BlickVon(Kartenort a, Kartenort b)
    {
        var grad = DetMathe.Atan2(b.X - a.X, -(b.Z - a.Z)) * 180 / Math.PI;
        return grad < 0 ? grad + 360 : grad;
    }
}
