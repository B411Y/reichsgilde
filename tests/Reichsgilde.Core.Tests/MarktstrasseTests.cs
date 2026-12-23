using System.Numerics;
using Reichsgilde;
using Flaeche = Reichsgilde.Marktflaeche.Rechteck;

/// <summary>
/// Karren verschiedener Häuser auf derselben Straße am Markt (Nutzer, 23.12.2026: „Am besten so, dass die Karren dann halt, wenn die sich wegbewegen müssen, nicht irgendwo
/// kollidieren müssen.“): Pferdekarren in der Schlange vor den Stellplätzen (<see cref="Marktsteuerung{T}"/>).
/// </summary>
static class MarktstrasseTests
{
    const string Hand = "Handkarren", Pferd = "Pferdekarren", Gross = "Großer Pferdekarren";
    const float Mindestabstand = 0.15f;
    static readonly Marktzufahrt Nord = Marktparkplaetze.AlterMarktNord;
    static readonly Vector2[] Gerade = [new(37, -260), new(37, -125.5f)];

    static List<(string, Flaeche)> Huellen(string name, Gespannlauf l, string typ)
    {
        var (kasten, zug) = Marktparkraum.Huellen(l, typ);
        return [(name, kasten), (name, zug)];
    }

    /// <summary>Fährt auf der Straße vom Zugpunkt <paramref name="von"/> bis <paramref name="bis"/> (Meter vor dem Ende) und misst den Abstand.</summary>
    static Parkmessung Strasse(Gespannlauf l, string typ, Vector2[] weg, bool hin, float von, float bis, IReadOnlyList<(string, Flaeche)> sperren)
    {
        var (anfahrt, laenge, m, deichsel) = (new Marktanfahrt(Nord, weg, 0, typ), MarktparkTests.Lang(weg), new Parkmessung(), (float)l.Deichsel);
        var n = (int)MathF.Ceiling(Math.Abs(von - bis) / 0.05f);
        for (var i = 0; i <= n; i++)
        {
            var vor = von + (bis - von) * i / n;
            var (zug, kurs) = anfahrt.Zugpunkt(laenge - vor + (hin ? -deichsel : deichsel), hin, deichsel);
            if (!l.Bereit) l.Setzen(zug.X, zug.Y, kurs.X, kurs.Y);
            var vorher = Marktparkraum.Von(l);
            var (kx, kz) = Karrenblende.KursAnDeichsel(kurs.X, kurs.Y, l);
            l.Weiter(zug.X, zug.Y, kx, kz, Gespannlauf.Schnapp);
            if (i > 0) Marktparkraum.Messen(m, vorher, l);
            var (abstand, wer) = Marktparkraum.Abstand(Marktparkraum.Huellen(l, typ), sperren, m.Abstand);
            if (abstand < m.Abstand) (m.Abstand, m.AbstandWo) = (abstand, $"{wer} bei {vor:0.0} m");
        }
        return m;
    }

    static Gespannlauf Steht(string typ, Vector2[] weg, float vor)
    {
        var l = Wegbogen.Gespann(typ);
        Strasse(l, typ, weg, true, 95, vor, []);
        return l;
    }

    static List<(string, Flaeche)> Parkende(Marktparkplatz? ohne = null) => Nord.Plaetze.Where(p => p != ohne).SelectMany(p =>
    {
        var l = Wegbogen.Gespann(Hand);
        Marktparkplaetze.Hinstellen(l, Nord, p);
        return Huellen("Wagen " + p.Name, l, Hand);
    }).ToList();

    public static IEnumerable<(string, Action)> Alle()
    {
        foreach (var typ in new[] { Hand, Pferd, Gross })
            foreach (var weg in new[] { MarktparkTests.Weg, Gerade })
                yield return ($"Marktstraße: {typ}, {(weg == Gerade ? "gerade" : "über die Ecke")}: Anfahrt, Halt am Spurrand und Heimweg sind frei, auch neben Wartenden und Ausfahrenden", () =>
                {
                    var name = $"{typ} {(weg == Gerade ? "gerade" : "Ecke")}";
                    var fest = MarktparkTests.Sperren.Concat(Parkende()).ToList();
                    var schlecht = new List<string>();
                    void Gut(Parkmessung m, string was)
                    {
                        Console.WriteLine($"MARKTSTRASSE {name} {was}: {m.Weg:0.0} m, Abstand {m.Abstand:0.00} m ({m.AbstandWo}), Querdrift {m.QuerdriftMm:0.000} mm, rückwärts {m.RueckwaertsMeter:0.000}");
                        if (m.Abstand < Mindestabstand || m.RueckwaertsMeter > 0.001) schlecht.Add($"{was}: {m.Abstand:0.00} m ({m.AbstandWo}), rückwärts {m.RueckwaertsMeter:0.000}");
                    }
                    Gut(Strasse(Wegbogen.Gespann(typ), typ, weg, true, 95, Marktparkplaetze.WartenVon(typ), fest), "Anfahrt");
                    Gut(Strasse(Wegbogen.Gespann(typ), typ, weg, false, Marktparkplaetze.HeimVon(Nord, typ), 65, fest), "Heimweg");
                    var vorn = Huellen("am Abzweig", Steht(typ, weg, Marktparkplaetze.WartenVon(typ)), typ);
                    var hinten = Huellen("vor der Ecke", Steht(typ, weg, Marktparkplaetze.VorfeldVon(typ)), typ);
                    // Über die Ecke steht der Große in der Wegmitte: Dort fährt keiner aus (Marktsteuerung). Der Pferdekarren kommt hinter der Ecke an den Spurrand
                    var ganz = new Marktanfahrt(Nord, weg, 0, typ).Ganz(true, Marktparkplaetze.WartenVon(typ));
                    Pruefe.Gleich(weg != Gerade && typ == Gross, ganz);
                    foreach (var platz in Nord.Plaetze)
                    {
                        var l = Wegbogen.Gespann(Hand);
                        Marktparkplaetze.Hinstellen(l, Nord, platz);
                        Gut(Marktparkraum.Fahren(l, Hand, Marktparkplaetze.Ausfahrt(Nord, platz), (ganz ? hinten : vorn.Concat(hinten)).ToList()), $"steht, während {platz.Name} ausfährt");
                        Gut(Strasse(l, Hand, weg, false, Nord.HeimVor, 65, (ganz ? hinten : vorn.Concat(hinten)).ToList()), $"steht, während {platz.Name} heimfährt");
                    }
                    foreach (var anderer in weg == Gerade ? new[] { Hand, Pferd, Gross } : [Hand])
                        Gut(Strasse(Wegbogen.Gespann(anderer), anderer, weg, false, Marktparkplaetze.HeimVon(Nord, anderer), 65, hinten), $"wartet vor der Ecke, während ein {anderer} heimfährt");
                    Pruefe.Wahr(schlecht.Count == 0, string.Join("; ", schlecht));
                });
    }
}
