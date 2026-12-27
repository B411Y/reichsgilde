using Reichsgilde.Core.Kartenwerkstatt;

namespace Reichsgilde.Core.Bauen;

// Was jeder Anschluss eines Marktplatzes mit Ringfahrbahn enthalten muss, bevor aus ihm Bahnen gerechnet werden – und ob die Bahnen den Ring dort erreichen und
// verlassen, wo er gerade läuft. Bearbeitete Karten können beides verletzen; die Prüfung nennt dann den Anschluss.
public sealed partial class Marktring
{
    /// <summary>So genau müssen Einfahrt und Ausfahrt auf der Mitte der Ringfahrbahn liegen (Meter).</summary>
    private const double AufDemRing = 0.01;

    /// <summary>Fehlende oder zu kurze Angaben der Anschlüsse eines Platzes (leer: vollständig). Der Text nennt die Straße, die Nummer den Anschluss.</summary>
    internal static List<(int Anschluss, string Text)> Unvollstaendig(IReadOnlyList<Marktanschluss?> anschluesse)
    {
        var liste = new List<(int, string)>();
        for (var i = 0; i < anschluesse.Count; i++)
        {
            var a = anschluesse[i];
            var wer = a is { Weg.Length: > 0 } ? $"Anschluss „{a.Weg}“" : $"Anschluss {Zahlenformat.Ganz(i + 1)}";
            void Fehlt(string was) => liste.Add((i, $"{wer}: {was}"));
            if (a is null)
            {
                Fehlt("Er ist leer.");
                continue;
            }
            if (a.Seite is not ("nord" or "ost" or "sued" or "west")) Fehlt($"Die Seite „{a.Seite}“ gibt es nicht (nord, ost, sued, west).");
            if (!Zwei(a.Achse)) Fehlt("achse hat genau zwei Zahlen [hinein, hinaus].");
            if (!Zwei(a.Einfahrt)) Fehlt("einfahrt hat genau zwei Zahlen [x, z] ab der Marktmitte.");
            if (!Zwei(a.Ausfahrt)) Fehlt("ausfahrt hat genau zwei Zahlen [x, z] ab der Marktmitte.");
            foreach (var s in (a.Schwenk?.Hinein ?? new()).Concat(a.Schwenk?.Hinaus ?? new()))
                if (s is null || s.Ab is null && s.Fertig is null || !(s.Radius > 0)) Fehlt("Ein schwenk braucht ab oder fertig und einen radius größer als 0.");
            if (a.Freihalten is { } frei && !frei.All(Zwei)) Fehlt("freihalten: Jeder Punkt hat genau zwei Zahlen [x, z].");
            if (a.Stellplatz is not { } p) continue;
            if (!Zwei(p.Punkt)) Fehlt("stellplatz.punkt hat genau zwei Zahlen [x, z].");
            if (p.Bucht is { } bucht && !bucht.All(Zwei)) Fehlt("stellplatz.bucht: Jeder Punkt hat genau zwei Zahlen [x, z].");
            Bahn(p.Hinein, "stellplatz.hinein", ab: true, bis: false);
            Bahn(p.Hinaus, "stellplatz.hinaus", ab: false, bis: true);
            if (p.Einmuendung is { } e)
            {
                if (e.KanteX is null && e.KanteZ is null) Fehlt("stellplatz.einmuendung braucht kante_x oder kante_z.");
                if (e.PferdewagenFest is { } fest && !Zwei(fest)) Fehlt("stellplatz.einmuendung.pferdewagen_fest hat genau zwei Zahlen [hinein, hinaus].");
                Bahn(e.Hinein, "stellplatz.einmuendung.hinein", ab: true, bis: false);
                Bahn(e.Hinaus, "stellplatz.einmuendung.hinaus", ab: false, bis: false);
            }
            foreach (var h in p.Hoefe ?? new())
            {
                if (h is null || !Zwei(h.Hof))
                {
                    Fehlt("stellplatz.hoefe: hof hat genau zwei Zahlen [x, z].");
                    continue;
                }
                Bahn(h.Hinein, "stellplatz.hoefe.hinein", ab: true, bis: false);
                Bahn(h.Hinaus, "stellplatz.hoefe.hinaus", ab: false, bis: false);
            }

            void Bahn(Marktbahn? b, string name, bool ab, bool bis)
            {
                if (b is null)
                {
                    Fehlt($"{name} fehlt.");
                    return;
                }
                if (ab && !Zwei(b.Ab)) Fehlt($"{name}.ab hat genau zwei Zahlen [x, z].");
                if (bis && !Zwei(b.Bis)) Fehlt($"{name}.bis hat genau zwei Zahlen [x, z].");
                if (b.Stuecke is not { Count: > 0 } || b.Stuecke.Any(s => s is null || !(s.Laenge > 0))) Fehlt($"{name}.stuecke braucht mindestens ein Stück, jedes länger als 0 m.");
            }
        }
        return liste;
    }

    private static string Kommazahl(double x) => Kartenschreiber.Zahl(Math.Round(x, 2)).Replace('.', ',');

    private static bool Zwei(double[]? p) => p is { Length: 2 } && double.IsFinite(p[0]) && double.IsFinite(p[1]);

    /// <summary>Wo der Fehler eines Anschlusses in der Karte steht: an der Kante des Platzes zu seiner Seite hin, sonst in der Mitte.</summary>
    internal static Kartenort OrtDesAnschlusses(IReadOnlyList<Marktanschluss?> anschluesse, int nummer, Kartenort mitte, double drehung)
    {
        (double X, double Z) lokal = anschluesse[nummer]?.Seite switch
        {
            "nord" => (0, -RingLaengs),
            "sued" => (0, RingLaengs),
            "west" => (-RingQuer, 0),
            "ost" => (RingQuer, 0),
            _ => (0, 0),
        };
        var (s, c) = Viertel(drehung);
        return new Kartenort(mitte.X + lokal.X * c + lokal.Z * s, mitte.Z - lokal.X * s + lokal.Z * c);
    }

    private sealed partial class Seite
    {
        /// <summary>
        /// Liegen Einfahrt und Ausfahrt auf der Geraden des Rings, auf der die Wagen zu dieser Straße gehören? Außerhalb erreicht die Bahn sie nie (null: ja).
        /// Die Geraden enden, wo die Ringecken beginnen: <see cref="Kurve"/> vor der Außenkante.
        /// </summary>
        public string? Ringfehler()
        {
            // rechts herum: im Norden kommt er auf die östliche Gerade und verlässt die westliche, die anderen Seiten entsprechend gedreht
            var laengs = BlickHinein is 0 or 180;
            var (quer, halb) = laengs ? (RingQuer, RingLaengs - Kurve) : (RingLaengs, RingQuer - Kurve);
            var hinein = BlickHinein is 180 or 270 ? quer : -quer;
            foreach (var (name, p, soll) in new[] { ("einfahrt", _einfahrt, hinein), ("ausfahrt", _ausfahrt, -hinein) })
            {
                var (ab, entlang) = laengs ? (p.X, p.Z) : (p.Z, p.X);
                if (Math.Abs(ab - soll) > AufDemRing || Math.Abs(entlang) > halb + 1e-6)
                    return $"„{Daten.Weg}“: {name} liegt nicht auf der Geraden des Rings, die Wagen kommen dort nie vorbei: {Kommazahl(Math.Abs(soll))} m neben der Mitte des Platzes und höchstens {Kommazahl(halb)} m vor oder hinter ihr.";
            }
            return null;
        }
    }
}
