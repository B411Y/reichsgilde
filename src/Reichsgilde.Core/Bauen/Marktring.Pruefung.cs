using Reichsgilde.Core.Kartenwerkstatt;

namespace Reichsgilde.Core.Bauen;

/// <summary>
/// Die Kartenregeln des Marktplatzes mit Ringfahrbahn (Kartenwerkstatt und Kartenskript). Jeder Verstoß ist ein Befund mit Ort; ohne Verstoß ist die Liste leer.
/// Hauswände sind die festen Gebäude der Karte und die Parzellen der Straßenfronten. Ihr Vorplatz liegt davor, ihn dürfen Karren überfahren (wie überall).
/// </summary>
public sealed partial class Marktring
{
    /// <summary>Abstände einer Bahn zur nächsten Hauswand: überall, an Höfen und Seitenstraßen zu fremden Häusern und dort zum eigenen (Meter).</summary>
    public const double WandAbstand = 0.50, WandAbstandHof = 0.30, WandAbstandEigen = 0.10;

    /// <summary>Abstand eines stehenden Handkarrens am eigenen Stellplatz zu allen Fahrwegen der Pferdewagen (Meter).</summary>
    public const double StellplatzAbstand = 0.48;

    /// <summary>Kleinster Radius der Straßenmitte in der engen Straße (Meter).</summary>
    public const double StrassenRadius = 10.55;

    /// <summary>Vom Knick der Straße bis zur Platzkante mindestens: bei 45° und bei einer Straße längs des Platzes, mit eigenem Stellplatz weniger (Meter).</summary>
    public const double Knick45 = 20.1, KnickQuer = 26.2, Knick45Eigen = 11.38, KnickQuerEigen = 17.55;

    /// <summary>Der Trichter der Vorlage vor dem Platz: Länge, Breite außen und an der Kante (Meter).</summary>
    public const double TrichterLaenge = 7, TrichterAussen = 5.60, TrichterInnen = 13;

    /// <summary>Fläche einer Werkstatt (Breite an der Straße, Tiefe mit Vorplatz), ihr Vorplatz vor der Zeile und der Rand der Zeile, der noch nicht in der Bauzone liegen muss.</summary>
    private const double WerkstattBreite = 16, WerkstattTiefe = 14, Vorplatz = 2;

    /// <summary>Prüft einen Marktplatz mit Ringfahrbahn (leer: gültig, oder der Platz hat keine).</summary>
    public static IReadOnlyList<Befund> Pruefen(Stadtkarte karte, Kartengebaeude platz) => new Pruefung(karte, platz).Laufen();

    private sealed class Pruefung
    {
        private readonly Stadtkarte _karte;
        private readonly Kartengebaeude _platz;
        private readonly List<Befund> _befunde = new();
        private readonly List<IReadOnlyList<Kartenort>> _haeuser = new();
        private readonly List<(Frontabschnitt Abschnitt, Parzelle Parzelle)> _parzellen = new();

        public Pruefung(Stadtkarte karte, Kartengebaeude platz) => (_karte, _platz) = (karte, platz);

        private void Rot(string text, Kartenort ort) => _befunde.Add(new Befund(Schwere.Fehler, "marktring", $"{_platz.Name ?? _platz.Kennung}: {text}", new[] { _platz.Kennung }, ort));

        public IReadOnlyList<Befund> Laufen()
        {
            if (_platz.Katalog != Stadtkarte.MarktringKatalog) return _befunde;
            var mitte = new Kartenort(_platz.Punkt[0], _platz.Punkt[1]);
            if (_karte.Gebaeude.FirstOrDefault(g => g.Katalog == Stadtkarte.MarktringKatalog) is { } erster && erster.Kennung != _platz.Kennung)
                Rot("Auf der Karte steht schon ein Marktplatz mit Ringfahrbahn, erlaubt ist einer.", mitte);
            if (_platz.Anschluesse is not { Count: > 0 })
            {
                Rot("Keine Straße ist angeschlossen.", mitte);
                return _befunde;
            }
            Marktring ring;
            try
            {
                ring = new Marktring(_karte, _platz);
            }
            catch (KartenFehler e)
            {
                Rot(e.Message, mitte);
                return _befunde;
            }
            WaendeSammeln();
            for (var a = 0; a < ring.Anschluesse.Count; a++)
            {
                if (!Strasse(ring, a)) continue;
                Pferdewagen(ring, a);
                Handkarren(ring, a);
                HoefeUndSeitenstrassen(ring, a);
            }
            NurUeberDenPlatz(ring);
            return _befunde;
        }

        // ── Hauswände ───────────────────────────────────────────────────────

        private void WaendeSammeln()
        {
            foreach (var g in _karte.Gebaeude)
                if (!Stadtkarte.IstMarkt(g.Katalog) && g.Grundriss is { } r && g.Baustein?.Art is not (Bausteinart.Werkstattplatz or Bausteinart.Wohnhausplatz))
                    _haeuser.Add(Rechteck(new Kartenort(r.X, r.Z), r.Breite / 2, r.Tiefe / 2, g.IstRechtwinklig ? 0 : g.Drehung));
            foreach (var f in _karte.Fronten.Abschnitte)
                foreach (var p in f.Parzellen)
                    _parzellen.Add((f, p));
        }

        private static IReadOnlyList<Kartenort> Rechteck(Kartenort mitte, double halbQuer, double halbLaengs, double drehung)
        {
            Kartenort Ecke(double x, double z)
            {
                var d = Kartengeometrie.Dreh(x, z, drehung);
                return new Kartenort(mitte.X + d.X, mitte.Z + d.Z);
            }
            return new[] { Ecke(-halbQuer, -halbLaengs), Ecke(halbQuer, -halbLaengs), Ecke(halbQuer, halbLaengs), Ecke(-halbQuer, halbLaengs) };
        }

        /// <summary>Der Teil einer Parzelle von <paramref name="von"/> bis <paramref name="bis"/> Meter entlang der Front.</summary>
        private static IReadOnlyList<Kartenort> Haus(Parzelle p, double von, double bis)
        {
            Kartenort Bei(double r, double t) => new(p.Ax + p.Rx * r + p.Tx * t, p.Az + p.Rz * r + p.Tz * t);
            return new[] { Bei(von, 0), Bei(bis, 0), Bei(bis, p.Tiefe), Bei(von, p.Tiefe) };
        }

        /// <summary>Kleinster Abstand der Flächen zu Hauswänden: fremde und (bei einem Hof) die der eigenen Werkstatt.</summary>
        private (double Fremd, double Eigen) Abstand(IReadOnlyList<IReadOnlyList<Kartenort>> flaechen, Kartenort? hof)
        {
            var (fremd, eigen) = (double.MaxValue, double.MaxValue);
            double Kleinster(IReadOnlyList<Kartenort> haus)
            {
                var best = double.MaxValue;
                foreach (var f in flaechen)
                    if (f[0].Abstand(haus[0]) < 60)
                        best = Math.Min(best, Kartengeometrie.Ueberlappen(f, haus, 1e-6) ? 0 : Kartengeometrie.AbstandVielecke(f, haus));
                return best;
            }
            foreach (var h in _haeuser) fremd = Math.Min(fremd, Kleinster(h));
            foreach (var (_, p) in _parzellen)
            {
                var (von, bis) = (0.0, p.Breite);
                if (hof is { } o)
                {
                    // die eigene Werkstatt steht mit ihrer Mitte am Hof
                    var (dx, dz) = (o.X - p.Ax, o.Z - p.Az);
                    var (laengs, tief) = (dx * p.Rx + dz * p.Rz, dx * p.Tx + dz * p.Tz);
                    if (Math.Abs(tief - Karrenweg.HofVorKante + Vorplatz) < 0.1)
                    {
                        var (a, b) = (Math.Max(0, laengs - WerkstattBreite / 2), Math.Min(p.Breite, laengs + WerkstattBreite / 2));
                        if (b > a + 1e-6)
                        {
                            eigen = Math.Min(eigen, Kleinster(Haus(p, a, b)));
                            if (a > 1e-6) fremd = Math.Min(fremd, Kleinster(Haus(p, 0, a)));
                            if (b < p.Breite - 1e-6) fremd = Math.Min(fremd, Kleinster(Haus(p, b, p.Breite)));
                            continue;
                        }
                    }
                }
                fremd = Math.Min(fremd, Kleinster(Haus(p, von, bis)));
            }
            return (fremd, eigen);
        }

        // ── Straße und Trichter ─────────────────────────────────────────────

        private bool Strasse(Marktring ring, int a)
        {
            var d = ring.Anschluesse[a];
            var kante = ring.Kantenpunkt(a);
            var weg = _karte.Wege.Where(w => w.Name == d.Weg && w.Linie.Count >= 2)
                .OrderBy(w => Kartengeometrie.AbstandLinie(kante, w.Linie.Select(Kartenort.Aus).ToList())).FirstOrDefault();
            if (weg is null || Kartengeometrie.AbstandLinie(kante, weg.Linie.Select(Kartenort.Aus).ToList()) > 0.5)
            {
                Rot($"„{d.Weg}“ führt nicht zu ihrem Anschluss am Rand des Platzes.", kante);
                return false;
            }
            // Ecken der Straße bis zum äußeren Ende der engen Straße
            var eigen = d.Stellplatz is not null;
            var linie = weg.Linie.Select(Kartenort.Aus).ToList();
            var achse = ring.Strassenachse(a);
            for (var i = 1; i + 1 < linie.Count; i++)
            {
                var (tiefe, rechts) = ring.InStrasse(a, linie[i].X, linie[i].Z);
                if (tiefe <= 0.01 || tiefe >= KnickQuer || Math.Abs(rechts - achse) > 1) continue;
                var (la, lb) = (linie[i - 1].Abstand(linie[i]), linie[i].Abstand(linie[i + 1]));
                if (la < 1e-6 || lb < 1e-6) continue;
                var kreuz = (linie[i].X - linie[i - 1].X) * (linie[i + 1].Z - linie[i].Z) - (linie[i].Z - linie[i - 1].Z) * (linie[i + 1].X - linie[i].X);
                var innen = (linie[i].X - linie[i - 1].X) * (linie[i + 1].X - linie[i].X) + (linie[i].Z - linie[i - 1].Z) * (linie[i + 1].Z - linie[i].Z);
                var knick = Math.Abs(DetMathe.Atan2(kreuz, innen));
                if (knick < 1 * Math.PI / 180) continue;
                if (knick < 20 * Math.PI / 180)
                {
                    // eine Biegung aus vielen kleinen Ecken: der Kreis, der beide Nachbarstücke in ihrer Mitte berührt
                    var radius = Math.Min(la, lb) / 2 * DetMathe.Cos(knick / 2) / DetMathe.Sin(knick / 2);
                    if (radius < StrassenRadius) Rot($"„{d.Weg}“ biegt vor dem Platz zu eng ab: Radius {M(radius)} statt mindestens {M(StrassenRadius)} m.", linie[i]);
                    continue;
                }
                var noetig = knick <= 45.5 * Math.PI / 180 ? eigen ? Knick45Eigen : Knick45 : eigen ? KnickQuerEigen : KnickQuer;
                if (tiefe < noetig) Rot($"„{d.Weg}“ knickt {M(tiefe)} m vor dem Platz ab, nötig sind {M(noetig)} m.", linie[i]);
            }
            if (!eigen) Trichter(ring, a);
            return true;
        }

        /// <summary>Der Stellplatz der Vorlage braucht den vollen Trichter vor dem Platz.</summary>
        private void Trichter(Marktring ring, int a)
        {
            var s = ring._seiten[a];
            var achse = s.Grundachse;
            var trichter = new[]
            {
                s.Welt(0, achse - TrichterInnen / 2), s.Welt(0, achse + TrichterInnen / 2), s.Welt(TrichterLaenge, achse + TrichterAussen / 2), s.Welt(TrichterLaenge, achse - TrichterAussen / 2),
            };
            if (_haeuser.Concat(_parzellen.Select(p => Haus(p.Parzelle, 0, p.Parzelle.Breite))).Any(h => Kartengeometrie.Ueberlappen(trichter, h)))
                Rot($"Der Trichter vor „{ring.Anschluesse[a].Weg}“ ist verbaut ({M(TrichterLaenge)} m lang, von {M(TrichterAussen)} auf {M(TrichterInnen)} m breit). Häuser zurücksetzen oder einen eigenen Stellplatz eintragen.",
                    s.Welt(TrichterLaenge / 2, achse));
        }

        // ── Bahnen ──────────────────────────────────────────────────────────

        /// <summary>Streifen einer Bahn von Meter bis Meter (ein Vieleck je halben Meter).</summary>
        private static List<IReadOnlyList<Kartenort>> Streifen(Ringbahn bahn, double von, double bis, double breite)
        {
            var liste = new List<IReadOnlyList<Kartenort>>();
            for (var s = Math.Max(0, von); s < bis - 1e-6; s += 0.5)
            {
                var (p, q) = (bahn.Bei(s), bahn.Bei(Math.Min(bis, s + 0.5)));
                var (dx, dz) = (q.X - p.X, q.Z - p.Z);
                var l = Math.Sqrt(dx * dx + dz * dz);
                if (l < 1e-6) continue;
                var (nx, nz) = (-dz / l * breite / 2, dx / l * breite / 2);
                liste.Add(new[] { new Kartenort(p.X + nx, p.Z + nz), new Kartenort(q.X + nx, q.Z + nz), new Kartenort(q.X - nx, q.Z - nz), new Kartenort(p.X - nx, p.Z - nz) });
            }
            return liste;
        }

        /// <summary>Umrisse des Handkarrens auf seiner Bahn, je halben Meter einer (vom Mann an der Deichsel bis zum Heck).</summary>
        private static List<IReadOnlyList<Kartenort>> Umrisse(Ringbahn bahn)
        {
            var liste = new List<IReadOnlyList<Kartenort>>();
            for (var s = 0.0; s < bahn.Laenge + 0.5; s += 0.5) liste.Add(Umriss(bahn.Bei(Math.Min(s, bahn.Laenge))));
            return liste;
        }

        private static IReadOnlyList<Kartenort> Umriss(Ringpunkt p)
        {
            var m = Karrenmasse.Von(Karrenklasse.Handkarren);
            var (rx, rz) = SinCos(p.Blick);
            rz = -rz;
            Kartenort Ecke(double vor, double quer) => new(p.X + rx * vor - rz * quer, p.Z + rz * vor + rx * quer);
            return new[] { Ecke(m.Vorn, -m.Breite / 2), Ecke(m.Vorn, m.Breite / 2), Ecke(m.Vorn - m.Laenge, m.Breite / 2), Ecke(m.Vorn - m.Laenge, -m.Breite / 2) };
        }

        private void Wand(IReadOnlyList<IReadOnlyList<Kartenort>> flaechen, Kartenort? hof, double mindestens, string wer, Kartenort ort)
        {
            var (fremd, eigen) = Abstand(flaechen, hof);
            if (fremd < mindestens - 0.005) Rot($"{wer}: nur {M(fremd)} m bis zur nächsten Hauswand, nötig sind {M(mindestens)} m.", ort);
            if (eigen < WandAbstandEigen - 0.005) Rot($"{wer}: nur {M(eigen)} m bis zur eigenen Hauswand, nötig sind {M(WandAbstandEigen)} m.", ort);
        }

        private void Pferdewagen(Marktring ring, int a)
        {
            var tiefe = ring.Tiefe(a);
            foreach (var art in new[] { Karrenklasse.Pferdekarren, Karrenklasse.GrosserWagen })
            {
                var breite = Karrenmasse.Von(art).Breite;
                var name = art == Karrenklasse.Pferdekarren ? "Pferdekarren" : "großer Wagen";
                for (var h = 0; h < LangeHalte; h++)
                {
                    var (hin, heim) = (ring.Bewegung(art, a, h, -1), ring.Bewegung(art, -1, h, a));
                    if (hin.Laenge <= 0 || heim.Laenge <= 0) Rot($"„{ring.Anschluesse[a].Weg}“: Ein {name} kommt nicht zum Halt {h + 1} und zurück.", ring.Kantenpunkt(a));
                }
                var (ein, aus) = (ring.Bewegung(art, a, 0, -1), ring.Bewegung(art, -1, 0, a));
                Wand(Streifen(ein.Ganz, ring.MeterInTiefe(ein.Ganz, a, tiefe, true), ein.KanteHinein, breite), null, WandAbstand, $"„{ring.Anschluesse[a].Weg}“, {name} hinein", ring.Strassenpunkt(a, tiefe / 2));
                Wand(Streifen(aus.Ganz, aus.KanteHinaus, ring.MeterInTiefe(aus.Ganz, a, tiefe, false), breite), null, WandAbstand, $"„{ring.Anschluesse[a].Weg}“, {name} hinaus", ring.Strassenpunkt(a, tiefe / 2));
            }
        }

        private void Handkarren(Marktring ring, int a)
        {
            var platz = ring.Stellplatz(a);
            var weg = ring.Anschluesse[a].Weg;
            if (ring.Anschluesse[a].Stellplatz is not null)
            {
                var steht = Umriss(platz.Hinein.Bahn.Bei(platz.Hinein.Laenge));
                var nah = double.MaxValue;
                foreach (var art in new[] { Karrenklasse.Pferdekarren, Karrenklasse.GrosserWagen })
                    for (var h = 0; h < LangeHalte; h++)
                    {
                        var (ein, aus) = (ring.Bewegung(art, a, h, -1), ring.Bewegung(art, -1, h, a));
                        var breite = Karrenmasse.Von(art).Breite;
                        foreach (var s in Streifen(ein.Ganz, ring.MeterInTiefe(ein.Ganz, a, 15, true), ein.Ganz.Laenge, breite).Concat(Streifen(aus.Ganz, 0, ring.MeterInTiefe(aus.Ganz, a, 15, false), breite)))
                            if (s[0].Abstand(platz.Punkt) < 12) nah = Math.Min(nah, Kartengeometrie.Ueberlappen(steht, s, 1e-6) ? 0 : Kartengeometrie.AbstandVielecke(steht, s));
                    }
                if (nah < StellplatzAbstand - 0.005) Rot($"„{weg}“: Der Stellplatz liegt {M(nah)} m neben dem Weg der Pferdewagen, nötig sind {M(StellplatzAbstand)} m.", platz.Punkt);
                Wand(new[] { steht }, null, WandAbstand, $"„{weg}“, Stellplatz", platz.Punkt);
            }
            foreach (var b in new[] { platz.Hinein, platz.Hinaus }) Wand(Umrisse(b.Bahn), null, WandAbstand, $"„{weg}“, Handkarren von außen", platz.Punkt);
            if (platz.Seitenstrasse is { } s0)
                foreach (var b in new[] { s0.Hinein, s0.Hinaus }) Wand(Umrisse(b.Bahn), null, WandAbstandHof, $"„{s0.Weg}“, Handkarren aus der Seitenstraße", s0.Achse);
            foreach (var h in platz.Hoefe)
                foreach (var b in new[] { h.Hinein, h.Hinaus }) Wand(Umrisse(b.Bahn), h.Hof, WandAbstandHof, $"Hof {M(h.Hof.X)}/{M(h.Hof.Z)}, Handkarren", h.Hof);
        }

        // ── Höfe und Seitenstraßen ──────────────────────────────────────────

        private void HoefeUndSeitenstrassen(Marktring ring, int a)
        {
            var platz = ring.Stellplatz(a);
            var (tiefe, achse) = (ring.Tiefe(a), ring.Strassenachse(a));
            // alle Werkstattplätze an den Fronten dieser Straße im Raster der Zeile: Der Hof liegt vor ihrer Mitte
            var gesehen = new HashSet<(long, long)>();
            var raster = _karte.Raster > 0 ? _karte.Raster : 2;
            foreach (var f in _karte.Fronten.Abschnitte)
            {
                if (f.Weg != ring.Anschluesse[a].Weg) continue;
                foreach (var p in f.Parzellen)
                    for (var von = 0.0; von < p.Breite - 1e-6; von += raster)
                    {
                        if (f.Parzellen.Where(q => q.Index >= p.Index).Sum(q => q.Breite) - von < WerkstattBreite - 1e-6 || !p.Karrenstrasse) continue;
                        Kartenort Bei(double u, double t) => new(p.Ax + p.Rx * (von + u) + p.Tx * (t - Vorplatz), p.Az + p.Rz * (von + u) + p.Tz * (t - Vorplatz));
                        var hof = Bei(WerkstattBreite / 2, Karrenweg.HofVorKante);
                        var (t, rechts) = ring.InStrasse(a, hof.X, hof.Z);
                        if (t <= 0.01 || t >= tiefe - 0.01 || Math.Abs(rechts - achse) > Kapazitaetspruefung.Strassennah) continue;
                        if (platz.Hoefe.Any(h => h.Hof.Abstand(hof) <= Hofspielraum) || gesehen.Contains(((long)Math.Round(hof.X * 100), (long)Math.Round(hof.Z * 100)))) continue;
                        if (!WerkstattPasst(Bei)) continue;
                        gesehen.Add(((long)Math.Round(hof.X * 100), (long)Math.Round(hof.Z * 100)));
                        Rot($"Ein Betrieb kann seinen Hof bei {M(hof.X)}/{M(hof.Z)} an der engen Straße „{f.Weg}“ bekommen, dafür fehlt die Bahn. Bauzone kürzen oder Bahn eintragen.", hof);
                    }
            }
            foreach (var w in _karte.Wege)
            {
                if (w.Name == ring.Anschluesse[a].Weg || !w.IstKarrenstrasse || w.Linie.Count < 2 || w.Name == platz.Seitenstrasse?.Weg) continue;
                foreach (var ende in new[] { Kartenort.Aus(w.Linie[0]), Kartenort.Aus(w.Linie[^1]) })
                {
                    var (t, rechts) = ring.InStrasse(a, ende.X, ende.Z);
                    if (t > 0.5 && t < tiefe - 0.5 && Math.Abs(rechts - achse) <= Karrennetz.Fang)
                        Rot($"„{w.Name}“ mündet in die enge Straße „{ring.Anschluesse[a].Weg}“, dafür fehlt die Bahn der Handkarren.", ende);
                }
            }
        }

        /// <summary>
        /// Liegt eine Werkstatt hier in einer passenden Bauzone und auf keinem festen Bau? Wie das Bauwesen an der Front: der Vorplatz und der Rand der Zeile
        /// (<see cref="Frontvorgaben.ZonenVorlauf"/>) müssen nicht in der Zone liegen.
        /// </summary>
        private bool WerkstattPasst(Func<double, double, Kartenort> bei)
        {
            for (var u = 1.0; u < WerkstattBreite; u += 2)
                for (var t = 1.0; t < WerkstattTiefe; t += 2)
                {
                    var o = bei(u, t);
                    if (t > Vorplatz + Frontvorgaben.Standard.ZonenVorlauf && _karte.Bauzonen.FirstOrDefault(z => z.Enthaelt(o.X, o.Z)) is not { Art: Lage.Kern or Lage.Mauerring or Lage.Vorstadt }) return false;
                    if (_haeuser.Any(h => Kartengeometrie.ImVieleck(o, h))) return false;
                }
            return true;
        }

        /// <summary>Hinweis: zwei Straßen, die nur über den Platz verbunden sind.</summary>
        private void NurUeberDenPlatz(Marktring ring)
        {
            if (ring.Anschluesse.Count < 2) return;
            var netz = Karrennetz.Von(_karte, marktlinien: true, alleWege: true);
            for (var j = 1; j < ring.Anschluesse.Count; j++)
                if (netz.FahrtMitVerlauf(ring.Strassenpunkt(0, ring.Tiefe(0)), ring.Strassenpunkt(j, ring.Tiefe(j))).Stuecke.Count == 0)
                    _befunde.Add(new Befund(Schwere.Hinweis, "marktring",
                        $"{_platz.Name ?? _platz.Kennung}: „{ring.Anschluesse[0].Weg}“ und „{ring.Anschluesse[j].Weg}“ sind nur über den Platz verbunden, Handkarren kommen dort nicht durch.",
                        new[] { _platz.Kennung }, ring.Kantenpunkt(j)));
        }

        private static string M(double x) => Kartenschreiber.Zahl(Math.Round(x, 2)).Replace('.', ',');
    }
}
