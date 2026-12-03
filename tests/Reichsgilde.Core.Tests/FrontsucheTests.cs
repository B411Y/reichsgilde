using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Die schnelle Suche der Bauorte an den Fronten (03.12.2026): <see cref="Bauwesen.Platzsuche.WegBei"/> sortiert die Wege über die Rahmen ihrer
/// Teile aus. Die Antworten sind dieselben wie mit jedem Weg ganz gerechnet (<c>jederWeg</c>, nur hier).
/// </summary>
static class FrontsucheTests
{
    static readonly string[] Karten = { "koeln", "greybox", "probestadt", "messstadt" };

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Frontsuche: Weg an einem Punkt – auf allen vier Karten derselbe wie mit jedem Weg ganz gerechnet, auch genau am Wegrand", Wegpunkte),
        ("Frontsuche: Frontorte in allen vier Karten – jede Stelle gleich begründet und dieselbe Liste wie ohne Vorauswahl der Wege", Frontorte),
    };

    static void Wegpunkte()
    {
        foreach (var name in Karten)
        {
            var karte = Stadtkarte.AusDatei(Datenpfad.Karte(name));
            var (schnell, langsam) = (new Bauwesen.Platzsuche(karte), new Bauwesen.Platzsuche(karte, jederWeg: true));
            var (auf, daneben) = (0, 0);
            void Pruefen(double x, double z)
            {
                var soll = langsam.WegBei(x, z);
                Pruefe.Wahr(ReferenceEquals(soll, schnell.WegBei(x, z)), $"{name} ({x:R} | {z:R}): {soll?.Name ?? "kein Weg"}");
                if (soll is null) daneben++; else auf++;
            }
            foreach (var weg in karte.Wege)
            {
                var v = weg.Verlauf;
                var halb = weg.BreiteWirksam / 2;
                var schritt = Math.Max(1, v.Count / 12);
                for (var i = 0; i + 1 < v.Count; i += schritt)
                {
                    var (dx, dz) = (v[i + 1][0] - v[i][0], v[i + 1][1] - v[i][1]);
                    var l = Math.Sqrt(dx * dx + dz * dz);
                    if (l == 0) continue;
                    foreach (var s in new[] { -1, 1 })
                        foreach (var a in new[] { 0, halb - 1e-9, halb, halb + 1e-9, halb + 0.5, halb + 1.5 })
                            Pruefen((v[i][0] + v[i + 1][0]) / 2 - s * dz / l * a, (v[i][1] + v[i + 1][1]) / 2 + s * dx / l * a);
                }
                foreach (var ende in new[] { v[0], v[^1] }) { Pruefen(ende[0], ende[1]); Pruefen(ende[0] + halb, ende[1]); Pruefen(ende[0], ende[1] - halb); }
            }
            Pruefe.Wahr(auf > 50 && daneben > 20, $"{name}: {auf} Punkte auf Wegen, {daneben} daneben");
        }
    }

    static void Frontorte()
    {
        foreach (var name in Karten)
        {
            var sim = new Simulation(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos }, wirtschaftsdaten: Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft()));
            var w = sim.Wirtschaft!;
            w.KarteSetzen(Stadtkarte.AusDatei(Datenpfad.Karte(name)));
            var k = w.KontoEroeffnen("Haus Vergleich", startvermoegen: 200_000);
            k.Stand = 3;
            k.BerufLernen("Schmied");
            w.Wohnen.HauswertAktualisieren(k);
            var b = w.Bauen;
            var langsam = new Bauwesen.Platzsuche(w.Karte!, jederWeg: true);
            var (stellen, aufWeg) = (0, 0);
            void Vergleichen(BauBefehl vorlage)
            {
                var soll = new List<BauBefehl>();
                foreach (var (stelle, r) in b.Frontstellen(b.ZeilenFronten!, b.Mass(vorlage)!.Breite, vorlage).ToList())
                {
                    var o = vorlage with { Front = stelle, X = r.X, Z = r.Z, Drehung = r.Umschliessend().Drehung };
                    var grund = b.PlatzVerboten(o, langsam);
                    Pruefe.Gleich(grund, b.PlatzVerboten(o), $"{name} {stelle}");
                    stellen++;
                    if (grund?.StartsWith("Hier verläuft") == true) aufWeg++;
                    if (grund is null && b.BauVerboten(k, o) is null) soll.Add(o);
                }
                Pruefe.Gleich(string.Join("\n", soll), string.Join("\n", b.Frontorte(k, vorlage)), $"{name}: Frontorte");
                Pruefe.Wahr(soll.Count > 0, $"{name}: Bauorte für {vorlage}");
            }
            Vergleichen(new WohnhausBauen(0, 0, 0, 0));
            Vergleichen(new WerkstattBauen(Betriebsart.Giesserei, 0, 0, 0));
            // und mit einem Neubau in der Stadt
            Pruefe.Wahr(w.Ausfuehren(k, b.Frontorte(k, new WohnhausBauen(0, 0, 0, 0)).First()).Erfolg, $"{name}: gebaut");
            Vergleichen(new WerkstattBauen(Betriebsart.Giesserei, 0, 0, 0));
            Pruefe.Wahr(stellen > 100, $"{name}: {stellen} Stellen, {aufWeg} auf einem Weg");
        }
    }
}
