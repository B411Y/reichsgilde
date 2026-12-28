using Reichsgilde;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Wirtschaft;

/// <summary>Marktplätze am Hang: kein Sockel, keine Stufe an den Zugängen; Stände und Brunnen stehen senkrecht, nichts versinkt oder schwebt.</summary>
static class StandbodenTests
{
    static readonly Lazy<Gebaeudekatalog> Katalog = new(() => Gebaeudekatalog.AusDatei(Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, "katalog.json")));
    static Stadtkarte Karte(string name) => Stadtkarte.AusJson(File.ReadAllText(Datenpfad.Karte(name)), Katalog.Value);

    /// <summary>Die Höhe, auf der man an einem Ort steht: wie im Bild (Fundament des Platzes auf seiner Fläche, sonst das Gelände).</summary>
    static double Tritt(Stadtkarte k, Kartengebaeude platz, double x, double z)
    {
        var (halbX, halbZ) = (platz.Baustein!.Groesse![0] / 2, platz.Baustein.Groesse[1] / 2);
        var drauf = Math.Abs(x - platz.Punkt[0]) <= halbX && Math.Abs(z - platz.Punkt[1]) <= halbZ;
        return drauf && !k.FolgtDemBoden(platz) ? k.Fundament(platz).Hoehe : k.Gelaendeform.Hoehe(x, z);
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Marktplatz am Boden: kein Platz einer Karte steht auf einem Sockel, und an seinem ganzen Rand (alle Zugänge) gibt es keine Stufe", () =>
        {
            foreach (var name in new[] { "koeln", "greybox", "probestadt", "messstadt" })
            {
                var k = Karte(name);
                foreach (var platz in k.Marktplaetze)
                {
                    Pruefe.Wahr(platz.IstRechtwinklig && Math.Abs(platz.Drehung % 180) < 1e-6, $"{name}, {platz.Name}: der Test rechnet ohne Drehung");
                    Pruefe.Gleich(0.0, k.Fundament(platz).Tiefe, $"{name}, {platz.Name}: Sockel");
                    var (halbX, halbZ) = (platz.Baustein!.Groesse![0] / 2, platz.Baustein.Groesse[1] / 2);
                    var (hoechste, wo) = (0.0, "");
                    void Stufe(double x, double z, double ax, double az)
                    {
                        // 5 cm vor und hinter der Kante
                        var d = Math.Abs(Tritt(k, platz, x + ax * 0.05, z + az * 0.05) - Tritt(k, platz, x - ax * 0.05, z - az * 0.05));
                        if (d > hoechste) (hoechste, wo) = (d, $"{x:0.0}/{z:0.0}");
                    }
                    for (var t = -1.0; t <= 1.0001; t += 0.01)
                        foreach (var s in new[] { -1, 1 })
                        {
                            Stufe(platz.Punkt[0] + s * halbX, platz.Punkt[1] + t * halbZ, s, 0);
                            Stufe(platz.Punkt[0] + t * halbX, platz.Punkt[1] + s * halbZ, 0, s);
                        }
                    Pruefe.Wahr(hoechste <= 0.05, $"{name}, {platz.Name}: Stufe {hoechste:0.00} m bei {wo}");
                }
            }
        }),

        ("Marktplatz am Boden: Heumarkt und Alter Markt folgen dem Gelände, der Neumarkt ist eben; ohne die Regel stünde der Heumarkt 1,47 m über dem Boden", () =>
        {
            var k = Karte("koeln");
            var heumarkt = k.Marktplaetze.Single(m => m.Katalog == Stadtkarte.MarktringKatalog);
            Pruefe.Wahr(k.FolgtDemBoden(heumarkt), "Heumarkt folgt dem Boden");
            Pruefe.Wahr(k.FolgtDemBoden(k.Marktplaetze.Single(m => m.Name == "Alter Markt")), "Alter Markt: am Rand bis 13 cm");
            Pruefe.Wahr(!k.FolgtDemBoden(k.Marktplaetze.Single(m => m.Name == "Neumarkt")), "der Neumarkt ist eben");
            var ecken = Kartengrenzen.GebaeudeEcken(heumarkt.Baustein, heumarkt.Punkt[0], heumarkt.Punkt[1], heumarkt.Drehung, heumarkt.Massstab);
            Pruefe.Ungefaehr(1.47, k.Gelaendeform.Fundament(ecken).Tiefe, 0.02);
            Pruefe.Ungefaehr(k.Gelaendeform.Hoehe(heumarkt.Punkt[0], heumarkt.Punkt[1]), k.Fundament(heumarkt).Hoehe, 1e-9);
            var e = Kartenentwurf.AusJson(File.ReadAllText(Datenpfad.Karte("koeln")), Katalog.Value);
            Pruefe.Gleich(k.Fundament(heumarkt), e.Fundament(e.Gebaeude.Single(g => g.Kennung == heumarkt.Kennung)), "Kartenwerkstatt: dasselbe");
        }),

        ("Marktplatz am Boden: Karren auf ihren Bahnen und Leute auf den Straßen kommen über alle vier Zugänge des Heumarkts ohne Sprung in der Höhe", () =>
        {
            var k = Karte("koeln");
            var platz = k.Marktplaetze.Single(m => m.Katalog == Stadtkarte.MarktringKatalog);
            // je 5 cm Weg die größte Änderung der Höhe
            double Groesste(IReadOnlyList<Kartenort> linie)
            {
                var (max, vorher) = (0.0, double.NaN);
                for (var i = 0; i + 1 < linie.Count; i++)
                {
                    var n = Math.Max(1, (int)Math.Ceiling(linie[i].Abstand(linie[i + 1]) / 0.05));
                    for (var j = 0; j <= n; j++)
                    {
                        var h = Tritt(k, platz, linie[i].X + (linie[i + 1].X - linie[i].X) * j / n, linie[i].Z + (linie[i + 1].Z - linie[i].Z) * j / n);
                        if (!double.IsNaN(vorher)) max = Math.Max(max, Math.Abs(h - vorher));
                        vorher = h;
                    }
                }
                return max;
            }
            var (halbX, halbZ) = (platz.Baustein!.Groesse![0] / 2, platz.Baustein.Groesse[1] / 2);
            foreach (var name in new[] { "Salzgasse", "Filzengraben", "Malzbüchel", "Malzbüchel Ost" })
            {
                // die Straße bis zur Kante, dann weiter bis zur Mitte des Platzes
                var weg = k.Wege.Single(w => w.Name == name).Verlauf.Select(Kartenort.Aus).ToList();
                double Weit(Kartenort p) => Math.Max(Math.Abs(p.X - platz.Punkt[0]) - halbX, Math.Abs(p.Z - platz.Punkt[1]) - halbZ);
                if (Weit(weg[0]) < Weit(weg[^1])) weg.Reverse();
                Pruefe.Wahr(Weit(weg[^1]) < 1.5, $"{name} endet am Platz ({Weit(weg[^1]):0.0} m)");
                weg.Add(new Kartenort(platz.Punkt[0], platz.Punkt[1]));
                var d = Groesste(weg);
                Console.WriteLine($"          {name}: höchstens {d * 100:0.0} cm je 5 cm Weg");
                Pruefe.Wahr(d <= 0.01, $"{name}: {d:0.000} m auf 5 cm");
            }
            var (_, w, konto) = MarktbuchungTests.Stadt(8);
            foreach (var (hof, ort) in BuchungsfahrtTests.Hoefe)
                foreach (var typ in BuchungsfahrtTests.Arten)
                {
                    var haus = MarktbuchungTests.Haus(w, konto, ort, typ);
                    foreach (var h in w.HalteFuer(haus.Karren[0], Fahrziel.Betrieb(haus)))
                        foreach (var (punkte, art) in new[] { (h.Hin.Punkte, "hin"), (h.Heim.Punkte, "heim") })
                        {
                            var d = Groesste(punkte);
                            Pruefe.Wahr(d <= 0.01, $"{typ}, {hof}, Halt {h.Halt}, {art}: {d:0.000} m auf 5 cm");
                        }
                }
        }),

        ("Standboden: Stände bis 5 m Breite am Hang, in jeder Richtung – kein Fuß schwebt, keiner steckt mehr als 2 cm im Boden, das Oberteil bleibt waagerecht", () =>
        {
            float Boden(float x, float z) => 0.9f - 0.045f * x + 0.01f * z;
            foreach (var breite in new[] { 2.9f, 5f })
                for (var grad = 0; grad < 360; grad += 45)
                {
                    var (ux, uz) = (MathF.Cos(grad * MathF.PI / 180), MathF.Sin(grad * MathF.PI / 180));
                    var hoehe = Standboden.Hoehe(3, 4, ux, uz, breite / 2, 0.8f, Boden);
                    var ecken = new List<(float X, float Y, float Z)>();
                    foreach (var u in new[] { -breite / 2, breite / 2 })
                        foreach (var v in new[] { -0.8f, 0.8f })
                            foreach (var y in new[] { 0f, 2.3f }) ecken.Add((3 + ux * u - uz * v, y, 4 + uz * u + ux * v));
                    var neu = Standboden.Verlaengert(ecken, hoehe, Boden);
                    for (var i = 0; i < ecken.Count; i++)
                        if (ecken[i].Y > 1) Pruefe.Gleich(ecken[i].Y, neu[i], "oben unverändert");
                        else Pruefe.Wahr(Math.Abs(Boden(ecken[i].X, ecken[i].Z) - Standboden.Einstecken - hoehe - neu[i]) < 1e-4, $"Fuß bei {breite} m, {grad} Grad");
                    Pruefe.Wahr(ecken.All(e => Boden(e.X, e.Z) <= hoehe + 1e-4f), "bergseitig versinkt nichts");
                }
        }),

        ("Standboden: lose Ware am Boden rutscht als Ganzes hinunter, Ware auf dem Tisch bleibt", () =>
        {
            float Boden(float x, float z) => -0.05f * x;
            // eine Kiste am Boden bei x 2 bis 3 und ein Krug auf dem Tisch darüber, je ein Dreieck; die dritte Ecke der Kiste liegt im Netz doppelt
            var ecken = new[] { (2f, 0f, 0f), (3f, 0f, 0f), (3f, 0.4f, 0f), (3f, 0.4f, 0f), (2f, 0.4f, 0f), (2f, 0f, 0f), (2f, 0.9f, 0f), (3f, 0.9f, 0f), (3f, 1.1f, 0f) };
            var neu = Standboden.Abgesenkt(ecken, Enumerable.Range(0, 9).ToList(), 0f, Boden);
            for (var i = 0; i < 6; i++) Pruefe.Wahr(Math.Abs(ecken[i].Item2 - 0.17 - neu[i]) < 1e-5, $"Kiste, Ecke {i}: {neu[i]}");
            for (var i = 6; i < 9; i++) Pruefe.Gleich(ecken[i].Item2, neu[i], $"Krug, Ecke {i}");
        }),

        ("Marktplatz am Boden: Leute und Karren stehen nach der Regel des Spiels (FussHoehe) auf jedem Platz am Boden, nie auf einer Platte", () =>
        {
            foreach (var name in new[] { "koeln", "greybox", "probestadt", "messstadt" })
            {
                var k = Karte(name);
                foreach (var platz in k.Marktplaetze)
                {
                    var (halbX, halbZ) = (platz.Baustein!.Groesse![0] / 2, platz.Baustein.Groesse[1] / 2);
                    var f = k.Fundament(platz);
                    Gelaendebild.Fundament? Platte(bool folgt) => Gelaendebild.Platte(folgt, (float)platz.Punkt[0], (float)platz.Punkt[1],
                        (float)halbX, (float)halbZ, (float)(platz.Drehung * Math.PI / 180), (float)f.Hoehe, (float)f.Tiefe);
                    double Groesste(Gelaendebild.Fundament? platte)
                    {
                        var platten = platte is { } p ? new List<Gelaendebild.Fundament> { p } : null;
                        var groesste = 0.0;
                        for (var x = -halbX - 1; x <= halbX + 1; x += 0.5)
                            for (var z = -halbZ - 1; z <= halbZ + 1; z += 0.5)
                            {
                                var (wx, wz) = (platz.Punkt[0] + x, platz.Punkt[1] + z);
                                var boden = (float)k.Gelaendeform.Hoehe(wx, wz);
                                groesste = Math.Max(groesste, Math.Abs(Gelaendebild.FussHoehe((float)wx, (float)wz, boden, platten) - boden));
                            }
                        return groesste;
                    }
                    var d = Groesste(Platte(k.FolgtDemBoden(platz)));
                    Pruefe.Wahr(d <= 0.05, $"{name}, {platz.Name}: {d:0.000} m über dem Boden");
                    if (platz.Name == "Heumarkt") Pruefe.Wahr(Groesste(Platte(false)) > 0.5, "Gegenprobe: mit der alten Platte schwebten sie");
                }
            }
        }),

        ("Standboden: Die schräge Ebene trifft den Boden bis zur erlaubten Steigung von 15 %, in jeder Richtung und auch auf einer Kuppe", () =>
        {
            for (var grad = 0; grad < 360; grad += 30)
            {
                var (ux, uz) = (MathF.Cos(grad * MathF.PI / 180), MathF.Sin(grad * MathF.PI / 180));
                float Hang(float x, float z) => 0.9f - 0.15f * x + 0.02f * z;
                var e = Standboden.Ebene(3, 4, ux, uz, 18, 19, Hang);
                foreach (var u in new[] { -18f, 0f, 18f })
                    foreach (var v in new[] { -19f, 0f, 19f })
                        Pruefe.Wahr(Math.Abs(e.Mitte + e.Laengs * u + e.Quer * v - Hang(3 + ux * u - uz * v, 4 + uz * u + ux * v)) < 1e-3, $"Ecke {u}/{v} bei {grad} Grad");
                Pruefe.Wahr(e.Abweichung < 1e-3, "ein ebener Hang hat keinen Rest");
            }
            float Kuppe(float x, float z) => 0.05f * x - 0.002f * z * z;
            var k = Standboden.Ebene(0, 0, 1, 0, 5, 5, Kuppe);
            for (var x = -5; x <= 5; x++)
                for (var z = -5; z <= 5; z++)
                    Pruefe.Wahr(Math.Abs(k.Mitte + k.Laengs * x + k.Quer * z - Kuppe(x, z)) <= k.Abweichung + 1e-4f, $"{x}/{z} liegt im Rest");
        }),
    };
}
