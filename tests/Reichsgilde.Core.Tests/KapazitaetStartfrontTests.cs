using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde.Core.Tests;

/// <summary>
/// Kern-Patch vom 11.12.2026 (Häuserzeilen, Offen-Punkt des Leveldesigns): Die Kapazitätsprüfung setzt die Startgebäude nicht mehr auf das freie
/// 2-m-Raster, sondern an die Straßenfronten – genau dort, wo das <see cref="Startortlos"/> der Partie sie dicht aufstellt. Sie zählt damit so
/// viele Häuser wie die Partie (Greybox 4 statt 5). Die Fronten sind teuer (Köln rund 250 ms), der Entwurf merkt sie sich
/// (<c>Kartenentwurf.Startfront.cs</c>).
/// </summary>
static class KapazitaetStartfrontTests
{
    static readonly Lazy<Gebaeudekatalog> Katalog = new(() => Gebaeudekatalog.AusDatei(Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, "katalog.json")));
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusJson(Datenpfad.OhneAktionspunkte()));

    static Kartenentwurf Oeffnen(string kennung)
    {
        var e = Kartenentwurf.AusJson(File.ReadAllText(Datenpfad.Karte(kennung)), Katalog.Value);
        e.Daten = Daten.Value;
        return e;
    }

    static Kartenort O(double x, double z) => new(x, z);

    /// <summary>Die zwei Berichtszeilen der Startgebäude.</summary>
    static string Startzeilen(Kapazitaet k) => string.Join("\n", k.Bericht.Where(z => z.Contains("am Start")));

    /// <summary>Liegt die Mitte des Feldes (i, j) im Rechteck?</summary>
    static bool Darin(Reichsgilde.Core.Bauen.Rechteck r, int i, int j, double raster)
    {
        var (cx, cz) = ((i + 0.5) * raster - r.Ax, (j + 0.5) * raster - r.Az);
        var (entlang, tief) = (cx * r.Rx + cz * r.Rz, cx * r.Tx + cz * r.Tz);
        return entlang >= -1e-9 && entlang <= r.Breite + 1e-9 && tief >= -1e-9 && tief <= r.Tiefe + 1e-9;
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Kapazität Startfronten: auf allen vier Karten so viele Starthäuser wie das Startortlos (Köln, Probestadt, Messstadt 8; Greybox 4 – auf dem Raster waren es 5 Werkstätten), jedes auf der Fläche der dichten Aufstellung", () =>
        {
            foreach (var (kennung, haeuser) in new[] { ("koeln", 8), ("probestadt", 8), ("messstadt", 8), ("greybox", 4) })
            {
                var e = Oeffnen(kennung);
                var karte = Stadtkarte.AusDatei(Datenpfad.Karte(kennung));
                Pruefe.Gleich(haeuser, Startortlos.Haeuser(karte, Daten.Value), kennung + ": Startortlos");
                var flaechen = Startortlos.DichteFlaechen(karte, Daten.Value);
                Pruefe.Gleich(haeuser, flaechen.Count, kennung + ": dichte Aufstellung");
                var k = Kapazitaetspruefung.Pruefen(e, Schwere.Hinweis);
                Pruefe.Gleich($"{kennung}\nPflicht Werkstatt am Start (Straßenfronten in Kern und Mauerring): {haeuser} von 8 passen\n" +
                              $"Pflicht Wohnhaus am Start (Straßenfronten in Kern und Mauerring): {haeuser} von 8 passen", kennung + "\n" + Startzeilen(k));
                // Befunde nur, wenn Häuser fehlen: je einer für Werkstatt und Wohnhaus, mit der Folge für die Partie
                var befunde = k.Befunde.Where(b => b.Text.Contains("am Start")).ToList();
                Pruefe.Gleich(haeuser == 8 ? 0 : 2, befunde.Count, kennung + ": Befunde");
                Pruefe.Wahr(befunde.All(b => b.Regel == "kapazitaet" && b.Schwere == Schwere.Hinweis && b.Text.Contains("weniger Häuser")), kennung);
                // Die ersten Plätze nach den festen sind die Startgebäude: erst die Werkstätten, dann die Wohnhäuser, in der Reihenfolge des Loses,
                // jedes genau auf den Zonenfeldern unter seiner Fläche (die Mitte des Feldes liegt im Rechteck)
                var start = k.Plaetze.Where(p => p.Art != "fest").Take(2 * haeuser).ToList();
                Pruefe.Gleich(string.Join(",", Enumerable.Repeat("Werkstatt", haeuser).Concat(Enumerable.Repeat("Wohnhaus", haeuser))), string.Join(",", start.Select(p => p.Art)), kennung);
                for (var n = 0; n < 2 * haeuser; n++)
                {
                    var r = n < haeuser ? flaechen[n].Werkstatt : flaechen[n - haeuser].Wohnhaus;
                    Pruefe.Wahr(start[n].Felder.Count > 0, $"{kennung}: Startgebäude {n} belegt Felder");
                    Pruefe.Wahr(start[n].Felder.All(f => Darin(r, f.I, f.J, k.Raster)), $"{kennung}: Startgebäude {n} liegt auf seiner Fläche");
                    // und im Stadtinneren
                    foreach (var (i, j) in start[n].Felder)
                    {
                        var mitte = O((i + 0.5) * k.Raster, (j + 0.5) * k.Raster);
                        var zone = e.Bauzonen.FirstOrDefault(z => Kartengeometrie.ImVieleck(mitte, z.Ecken));
                        Pruefe.Wahr(zone is { Art: Lage.Kern or Lage.Mauerring }, $"{kennung}: {start[n].Art} auf ({i}, {j}) liegt in {zone?.Art.ToString() ?? "keiner Zone"}");
                    }
                }
                // Kein Feld doppelt: Die Startgebäude überdecken sich nicht
                var alle = start.SelectMany(p => p.Felder).ToList();
                Pruefe.Gleich(alle.Count, alle.Distinct().Count(), kennung + ": kein Feld doppelt");
            }
        });

        yield return ("Kapazität Startfronten: ohne Wirtschaftsdaten und ohne Abschnitt „zeilen“ stehen die Startgebäude wie bisher auf dem Raster; Daten setzen rechnet neu", () =>
        {
            var e = Oeffnen("greybox");
            var mit = Kapazitaetspruefung.Pruefen(e, Schwere.Hinweis);
            Pruefe.Wahr(Startzeilen(mit).Contains("Werkstatt am Start (Straßenfronten in Kern und Mauerring): 4 von 8"), Startzeilen(mit));
            Pruefe.Gleich(1, e.StartfrontLaeufe);
            // ohne Abschnitt „zeilen“: das Raster (5 Startwerkstätten, 8 Wohnhäuser), die Fronten werden gar nicht erst gerechnet
            e.Daten = BauenTests.SpieldatenOhneZeilen.Value;
            Pruefe.Wahr(e.Startfrontrechnung() is null, "ohne Zeilen keine Startfronten");
            var ohneZeilen = e.Kapazitaetsrechnung(Schwere.Hinweis);
            Pruefe.Gleich("Pflicht Werkstatt am Start (Kern und Mauerring): 5 von 8 passen\nPflicht Wohnhaus am Start (Kern und Mauerring): 8 von 8 passen", Startzeilen(ohneZeilen));
            e.Daten = null;
            Pruefe.Gleich(Startzeilen(ohneZeilen), Startzeilen(e.Kapazitaetsrechnung(Schwere.Hinweis)));
            Pruefe.Gleich(1, e.StartfrontLaeufe);
            // Daten wieder da: wieder an den Fronten, neu gerechnet, dasselbe wie am Anfang
            e.Daten = Daten.Value;
            Pruefe.Gleich(string.Join("\n", mit.Bericht), string.Join("\n", e.Kapazitaetsrechnung(Schwere.Hinweis).Bericht));
            Pruefe.Gleich(2, e.StartfrontLaeufe);
        });

        yield return ("Kapazität Startfronten: der Entwurf merkt sie sich – Boden und Gelände rechnen nichts neu, ein Weg, eine Bauzone, ein Gebäude und eine Mauer schon; in Häppchen dasselbe wie in einem Zug", () =>
        {
            var e = Oeffnen("probestadt");
            var erste = e.Startfrontrechnung()!;
            Pruefe.Gleich(8, erste.Count);
            Pruefe.Gleich(1, e.StartfrontLaeufe);
            Pruefe.Wahr(ReferenceEquals(erste, e.Startfrontrechnung()), "gemerkt");
            Kapazitaetspruefung.Pruefen(e);
            Kapazitaetspruefung.Pruefen(e);
            Pruefe.Gleich(1, e.StartfrontLaeufe, "die Prüfung nimmt die gemerkten Fronten");
            e.BodenMalen(new Bodenpinsel(Bodentextur.Erde, Radius: 4, Kante: 0), new[] { O(200, 120) });
            e.GelaendePinseln(new Pinsel(Pinselart.Heben, Radius: 6, Staerke: 0.5), new[] { O(200, 120) });
            Pruefe.Wahr(ReferenceEquals(erste, e.Startfrontrechnung()), "Boden und Gelände ändern die Fronten nicht");
            Pruefe.Gleich(1, e.StartfrontLaeufe);
            // Ein Weg weit draußen: neu gerechnet, dieselben Flächen
            var weg = e.WegAnlegen(Wegklasse.Feldweg, new[] { O(240, 150), O(260, 150) }, glatt: false);
            var nachWeg = e.Startfrontrechnung()!;
            Pruefe.Gleich(2, e.StartfrontLaeufe, "ein Weg rechnet neu");
            Pruefe.Wahr(erste.SequenceEqual(nachWeg), "ein Weg weit draußen ändert die Flächen nicht");
            e.MauerUmbenennen(e.Mauern[0], "Alte Mauer");
            e.Startfrontrechnung();
            Pruefe.Gleich(3, e.StartfrontLaeufe, "eine Mauer rechnet neu");
            e.Verschieben(e.Gebaeude[0].Kennung, e.Gebaeude[0].X + 2, e.Gebaeude[0].Z);
            e.Startfrontrechnung();
            Pruefe.Gleich(4, e.StartfrontLaeufe, "ein Gebäude rechnet neu");
            // Ohne die Bauzonen im Stadtinneren beginnt kein Haus – und die Prüfung meldet es wie das Startortlos
            foreach (var z in e.Bauzonen.Where(z => z.Art is Lage.Kern or Lage.Mauerring).ToList()) e.FlaecheLoeschen(z);
            Pruefe.Gleich(0, e.Startfrontrechnung()!.Count, "ohne Zonen im Stadtinneren kein Startort");
            var k = Kapazitaetspruefung.Pruefen(e, Schwere.Hinweis);
            Pruefe.Wahr(Startzeilen(k).StartsWith("Pflicht Werkstatt am Start (Straßenfronten in Kern und Mauerring): 0 von 8 passen"), Startzeilen(k));
            // In Häppchen dasselbe wie in einem Zug (frischer Entwurf, die Fronten werden in den Häppchen der Kapazität mitgerechnet)
            var zug = Kapazitaetspruefung.Pruefen(Oeffnen("koeln"));
            var f = Oeffnen("koeln");
            var schritte = 0;
            foreach (var _ in f.KapazitaetSchritte(Schwere.Fehler)) schritte++;
            Pruefe.Wahr(schritte > 4, $"{schritte} Häppchen");
            Pruefe.Gleich(string.Join("\n", zug.Bericht), string.Join("\n", f.Kapazitaetsrechnung().Bericht));
            Pruefe.Gleich(1, f.StartfrontLaeufe);
        });
    }
}
