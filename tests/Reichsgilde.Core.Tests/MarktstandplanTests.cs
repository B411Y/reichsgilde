using System.Numerics;
using System.Text.Json;
using Reichsgilde.Core.Bauen;

namespace Reichsgilde.Core.Tests;

using Rechteck = Reichsgilde.Marktflaeche.Rechteck;

/// <summary>
/// Die sechs Stände und zwei Verkaufswagen am Heumarkt (<c>game/scripts/Marktstandplan.cs</c>, <c>Wagengang.cs</c>, hier mitübersetzt): Orte, freie Bahn für Karren und Leute,
/// die Warenpunkte der Modelle und der Weg des Verkäufers an die Leiter.
/// </summary>
static class MarktstandplanTests
{
    static readonly Lazy<Marktring> Ring = new(() => Marktring.Fuer(Stadtkarte.AusDatei(Datenpfad.Karte("koeln")))!);
    static Vector2 Lokal(Vector2 p) => p;
    static string Modelle => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Datenpfad.Karte("koeln"))!, "..", "assets", "modelle"));

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Marktstandplan: sechs Stände und zwei Wagen, jedes Handwerk einmal, alles auf dem Pflaster", () =>
        {
            Pruefe.Gleich(8, Marktstandplan.Staende.Length);
            Pruefe.Gleich(2, Marktstandplan.Staende.Count(s => s.Wagen));
            Pruefe.Gleich("Bier Duft Eisen Holz Kerzen Rohstoffe Stein Tinktur", string.Join(" ", Marktstandplan.Staende.Select(s => s.Auslage).Order(StringComparer.Ordinal)));
            foreach (var s in Marktstandplan.Staende)
                foreach (var e in Marktstandplan.Sperren(s, Lokal, mitTritt: true).SelectMany(Ecken))
                    Pruefe.Wahr(MathF.Abs(e.X) <= 18 && MathF.Abs(e.Y) <= 19, $"{s.Modell}: Ecke {e} liegt neben dem Pflaster");
        });
        yield return ("Marktstandplan: alle Stände und Wagen stehen in der Platzmitte, keiner in einer Ecke", () =>
        {
            var karte = Stadtkarte.AusDatei(Datenpfad.Karte("koeln"));
            var mitte = Marktmitte.Fuer(karte)!;
            var platz = Ring.Value.Platz.Punkt;
            foreach (var s in Marktstandplan.Staende)
                foreach (var e in Marktstandplan.Sperren(s, Lokal, mitTritt: true).SelectMany(Ecken))
                    Pruefe.Wahr(mitte.AbstandBei(platz[0] + e.X, platz[1] + e.Y) >= 0, $"{s.Modell}: Ecke {e} ragt aus der Platzmitte");
        });
        yield return ("Marktstandplan: kein Stand steckt im anderen, im Brunnen oder vor dessen Kunden", () =>
        {
            for (var i = 0; i < Marktstandplan.Staende.Length; i++)
            {
                var a = Marktstandplan.Staende[i];
                foreach (var r in Marktstandplan.Sperren(a, Lokal, true)) Pruefe.Wahr(r.Abstand(0, 0) > Marktmoebel.Brunnenradius + 0.6f, $"{a.Modell}: {r.Abstand(0, 0):0.00} m bis zur Brunnenmitte");
                for (var j = 0; j < Marktstandplan.Staende.Length; j++)
                {
                    if (i == j) continue;
                    var b = Marktstandplan.Staende[j];
                    if (i < j)
                        foreach (var r in Marktstandplan.Sperren(a, Lokal, true))
                            foreach (var q in Marktstandplan.Sperren(b, Lokal, true)) Pruefe.Wahr(!Wegbogen.Schneidet(r, q), $"{a.Modell} und {b.Modell} überschneiden sich");
                    foreach (var (name, ort, _) in Punkte(b).Where(p => p.Name.StartsWith("Platz_Kunde")))
                    {
                        var p = b.Ort(ort.X, ort.Z);
                        var frei = Marktstandplan.Sperren(a, Lokal, true).Min(r => r.Abstand(p.X, p.Y));
                        Pruefe.Wahr(frei > 0.5f, $"{b.Modell} {name}: nur {frei:0.00} m bis {a.Modell}");
                    }
                }
            }
        });
        yield return ("Marktstandplan: kein Wagen auf dem Ring streift einen Stand", () =>
        {
            var karte = Stadtkarte.AusDatei(Datenpfad.Karte("koeln"));
            var mitte = karte.Marktplaetze.First(m => m.Katalog == Stadtkarte.MarktringKatalog).Punkt;
            var staende = Marktstandplan.Staende.SelectMany(s => Marktstandplan.Sperren(s, p => p + new Vector2((float)mitte[0], (float)mitte[1]), true).Select(r => (s.Modell, r))).ToList();
            // auch der Weg des Verkäufers zur Leiter, eine Körperbreite breit
            foreach (var s in Marktstandplan.Staende.Where(s => s.Wagen))
            {
                var m = s.Ort(-2.18f, Wagengang.Laenge / 2) + new Vector2((float)mitte[0], (float)mitte[1]);
                staende.Add((s.Modell + ", Weg zur Leiter", new(m.X, m.Y, s.Rechts.X, s.Rechts.Y, 0.3f, Wagengang.Laenge / 2 + 0.3f)));
            }
            var kleinster = (Weit: float.MaxValue, Modell: "");
            foreach (var umriss in Ring.Value.Befahren())
            {
                var wagen = AusEcken(umriss.Select(k => new Vector2((float)k.X, (float)k.Z)).ToArray());
                foreach (var (modell, r) in staende)
                {
                    if (Vector2.Distance(new(r.X, r.Z), new(wagen.X, wagen.Z)) > 9) continue;
                    var weit = Wegbogen.Schneidet(r, wagen) ? 0 : KarrenFahrtTests.Abstand(r, wagen);
                    if (weit < kleinster.Weit) kleinster = (weit, modell);
                }
            }
            Pruefe.Wahr(kleinster.Weit >= 0.25f, $"{kleinster.Modell}: nur {kleinster.Weit:0.00} m bis zu einem Wagen");
        });
        yield return ("Marktstandplan: Leute kommen von jeder Seite zu jedem Kunden, Brunnen und Verkaufswagen", () =>
        {
            var f = new Marktflaeche(0, 0, 1, 0, 18, halbV: 19);
            f.Kreis(0, 0, Marktmoebel.Brunnenradius);
            foreach (var r in Marktstandplan.Staende.SelectMany(s => Marktstandplan.Sperren(s, Lokal))) f.Stand(r);
            var ziele = Marktstandplan.Staende.SelectMany(s => Punkte(s).Where(p => p.Name.StartsWith("Platz_Kunde") || p.Name == "Platz_Eingang_Aussen")
                .Select(p => (Name: $"{s.Modell} {p.Name}", Ort: s.Ort(p.Ort.X, p.Ort.Z)))).Append(("Brunnen", new Vector2(0, 1.7f))).ToList();
            Pruefe.Gleich(6 * 3 + 2 * 5 + 1, ziele.Count);
            foreach (var (x, z) in new[] { (0f, -18.5f), (0f, 18.5f), (17.5f, 0f), (-17.5f, 0f) })
                foreach (var (name, ort) in ziele)
                {
                    var weg = f.PfadEinfach((x, z), (ort.X, ort.Y), 0.45f);
                    Pruefe.Wahr(weg is { Count: >= 2 }, $"von {x}|{z} kein Weg zu {name}");
                    // unterwegs nie in einem Stand; am Ziel steht man dicht vor dem Tisch
                    for (var i = 1; i < weg!.Count; i++)
                        for (var t = 0f; t <= 1; t += 0.05f)
                        {
                            var q = Vector2.Lerp(new(weg[i - 1].X, weg[i - 1].Z), new(weg[i].X, weg[i].Z), t);
                            Pruefe.Wahr(f.Abstand(q.X, q.Y) >= 0.12f, $"Weg zu {name}: {f.Abstand(q.X, q.Y):0.00} m Luft bei {q}");
                        }
                }
        });
        yield return ("Marktstandplan: die Gesprächsrunden der Platzmitte stehen frei zwischen den Ständen", () =>
        {
            using var glb = Glb(Path.Combine(Modelle, "gebaeude", "markt_ring.glb"));
            var runden = glb.RootElement.GetProperty("nodes").EnumerateArray().Where(n => n.GetProperty("name").GetString()!.StartsWith("Anker_Plausch")).ToList();
            Pruefe.Gleich(6, runden.Count);
            foreach (var gruppe in runden.GroupBy(n => n.GetProperty("name").GetString()!["Anker_Plausch".Length..].Split('_')[0]))
            {
                var orte = gruppe.Select(n => n.GetProperty("translation")).Select(t => new Vector2(t[0].GetSingle(), t[2].GetSingle())).ToList();
                var mitte = orte.Aggregate(Vector2.Zero, (a, o) => a + o) / orte.Count;
                var frei = Marktstandplan.Staende.SelectMany(s => Marktstandplan.Sperren(s, Lokal, true)).Min(r => r.Abstand(mitte.X, mitte.Y));
                Pruefe.Wahr(frei >= Marktbummel.GruppeRadius + 0.5f, $"Runde {gruppe.Key}: {frei:0.00} m bis zum nächsten Stand");
            }
        });
        yield return ("Marktstandplan: jeder Warenpunkt gehört zu einer Ware des Spiels und jedes Netz ist da, nah und fern", () =>
        {
            using var daten = JsonDocument.Parse(File.ReadAllText(Datenpfad.Wirtschaft()));
            var waren = daten.RootElement.GetProperty("waren");
            var netze = new Dictionary<string, HashSet<string>>();
            foreach (var s in Marktstandplan.Staende)
                foreach (var (name, _, extras) in Punkte(s))
                {
                    if (extras is not { } e) continue;
                    if (name.StartsWith("Ware_"))
                    {
                        var ware = Marktstandplan.WareVon(name)?.Ware;
                        Pruefe.Wahr(ware is not null && waren.TryGetProperty(ware, out _), $"{s.Modell} {name}: Ware „{ware}“");
                    }
                    if (e.TryGetProperty("ware", out var w)) Pruefe.Wahr(Marktstandplan.BehaelterWare(w.GetString()) is { } b && waren.TryGetProperty(b, out _), $"{s.Modell} {name}: {w}");
                    foreach (var feld in new[] { "knoten", "knoten_leer" })
                        foreach (var k in (e.TryGetProperty(feld, out var t) ? t.GetString()! : "").Split(',', StringSplitOptions.RemoveEmptyEntries))
                        {
                            Pruefe.Wahr(Netze(e.GetProperty("modell").GetString()!).Contains(k), $"{s.Modell} {name}: {k}");
                            var fern = e.TryGetProperty("modell_fern", out var mf) ? mf.GetString()! : e.GetProperty("modell").GetString()!;
                            var knotenFern = e.TryGetProperty("knoten_fern", out var kf) ? kf.GetString()! : k + "_Fern";
                            Pruefe.Wahr(Netze(fern).Contains(knotenFern), $"{s.Modell} {name}: {knotenFern}");
                        }
                }

            HashSet<string> Netze(string modell)
            {
                if (netze.TryGetValue(modell, out var da)) return da;
                using var glb = Glb(Path.Combine(Modelle, modell + ".glb"));
                return netze[modell] = glb.RootElement.GetProperty("nodes").EnumerateArray().Where(n => n.TryGetProperty("mesh", out _)).Select(n => n.GetProperty("name").GetString()!).ToHashSet();
            }
        });
        yield return ("Marktstandplan: beim Abverkauf verschwindet die höchste Nummer zuerst, das Dornbrett nach den Kerzen", () =>
        {
            string Rang(params string[] namen) => string.Join(" ", namen.OrderBy(n => Marktstandplan.WareVon("Ware_" + n)!.Value.Rang));
            Pruefe.Gleich("Dornbrett_1 Kerze_1 Kerze_4 Kerzenbuendel_1", Rang("Kerzenbuendel_1", "Kerze_4", "Kerze_1", "Dornbrett_1"));
            Pruefe.Gleich("Lehrschrift_Unten_1 Lehrschrift_Unten_3 Lehrschrift_1", Rang("Lehrschrift_1", "Lehrschrift_Unten_3", "Lehrschrift_Unten_1"));
            Pruefe.Gleich("Holz_2 Holz_10", Rang("Holz_10", "Holz_2"));
            Pruefe.Gleich(null, Marktstandplan.WareVon("Ware_Unbekannt_1"));
            Pruefe.Gleich("0 0 1 2 5", string.Join(" ", new[] { -1, 0, 0.2, 1.5, 90 }.Select(a => Marktstandplan.Stuecke(a, 5))));
        });
        yield return ("Marktstandplan: nah das volle Netz, fern die einfache Form, der Wagen verschwindet nie", () =>
        {
            Pruefe.Gleich("Nah Fern Weg", string.Join(" ", new[] { 10f, 30f, 90f }.Select(h => Marktstandplan.StufeBei(h, 26))));
            Pruefe.Gleich("Nah Fern Fern", string.Join(" ", new[] { 25f, 60f, 400f }.Select(h => Marktstandplan.StufeBei(h, 0))));
        });
        yield return ("Wagengang: an die Leiter, dort ausblenden, im Wagen einblenden, erst dann öffnen die Klappen; abends rückwärts", () =>
        {
            foreach (var hinein in new[] { true, false })
            {
                var stand = hinein ? 0f : Wagengang.Dauer;
                var folge = new List<string>();
                var vorher = Wagengang.Bei(stand);
                for (var i = 0; i < 2000; i++)
                {
                    stand = Wagengang.Weiter(stand, hinein, 1 / 60.0);
                    var b = Wagengang.Bei(stand);
                    var name = b.Offen ? "offen" : b.Innen ? "innen" : b.Geht ? "geht" : b.VorLeiter > 0 ? "draussen" : "Leiter";
                    if (folge.Count == 0 || folge[^1] != name) folge.Add(name);
                    if (b.Innen != vorher.Innen) Pruefe.Wahr(b.Deckkraft < 0.05f && vorher.Deckkraft < 0.05f, $"beim Wechsel noch zu {b.Deckkraft:0.00} zu sehen");
                    Pruefe.Wahr(MathF.Abs(b.VorLeiter - vorher.VorLeiter) < 0.05f, "kein Sprung auf dem Weg zur Leiter");
                    if (b.Offen) Pruefe.Gleich(1f, b.Deckkraft);
                    vorher = b;
                }
                Pruefe.Gleich(hinein ? "draussen geht Leiter innen offen" : "innen Leiter geht draussen", string.Join(" ", folge));
            }
        });
    }

    static IEnumerable<Vector2> Ecken(Rechteck r)
    {
        var u = new Vector2(r.Ux, r.Uz);
        var v = new Vector2(-u.Y, u.X);
        foreach (var (a, b) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) }) yield return new Vector2(r.X, r.Z) + u * (a * r.HalbU) + v * (b * r.HalbV);
    }

    static Rechteck AusEcken(Vector2[] e)
    {
        var m = (e[0] + e[1] + e[2] + e[3]) / 4;
        var u = (e[1] - e[0]).Length() > 0 ? Vector2.Normalize(e[1] - e[0]) : Vector2.UnitX;
        return new(m.X, m.Y, u.X, u.Y, (e[1] - e[0]).Length() / 2, (e[2] - e[1]).Length() / 2);
    }

    static JsonDocument Glb(string datei)
    {
        var glb = File.ReadAllBytes(datei);
        return JsonDocument.Parse(glb.AsMemory(20, BitConverter.ToInt32(glb, 12)));
    }

    static List<(string Name, Vector3 Ort, JsonElement? Extras)> Punkte(Marktstandplan.Stand s)
    {
        using var glb = Glb(Path.Combine(Modelle, "requisiten", "marktstand", s.Modell + ".glb"));
        return glb.RootElement.GetProperty("nodes").EnumerateArray().Where(n => !n.TryGetProperty("mesh", out _)).Select(n =>
        {
            var ort = n.TryGetProperty("translation", out var t) ? new Vector3(t[0].GetSingle(), t[1].GetSingle(), t[2].GetSingle()) : Vector3.Zero;
            return (n.GetProperty("name").GetString()!, ort, n.TryGetProperty("extras", out var e) ? e.Clone() : (JsonElement?)null);
        }).ToList();
    }
}
