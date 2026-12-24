using System.Numerics;

namespace Reichsgilde.Core.Tests;

// Das Baugerüst mit zwei Pfostenreihen, geplant aus den echten Hausmodellen (BauGeruestPlan). Gelesen wird wie im Spiel (Stadtansicht.S2.cs).
static class BauGeruestPlanTests
{
    const float Minute = 1f / 1140; // ein Bild je Spielminute bei einem Jahr Bauzeit
    const string Kleinstes = "gebaeude/neubau/wohnhaus_halbling_s1_g1";

    // Alle Hausmodelle, die im Spiel als Neubau oder Umbau ein Gerüst bekommen können: jedes Modell im Ordner, außer den Sonderbauten.
    // Ein neues Haus ist damit von selbst dabei.
    static readonly string[] Sonderbauten =
    {
        // Dome, Kölner Kirchen und Rathäuser stehen von Anfang an fertig da (Stadtansicht.Sonderbauten.cs), sie werden weder gebaut noch ausgebaut.
        "dom", "dom_evangelisch", "dom_katholisch", "koelner_dom", "koeln_*", "koelner_rathaus", "rathaus", "stapelhaus",
        // Häuser der übrigen Bürger: Sie stehen von Anfang an; drei Varianten liegen in einem Modell übereinander (Stadtansicht.Wohnviertel.cs).
        "einwohner_*",
        // Keine Häuser: Mauern, Brunnen, Markt und Lichter.
        "stadtmauer", "stadtmauer_koeln", "ziehbrunnen", "ziehbrunnen_fern", "marktplatz", "marktstaende", "lichter",
        "*_innen" // Räume
    };
    static string[] Modelle => new[] { "gebaeude", "gebaeude/neubau" }.SelectMany(ordner => Directory.GetFiles(Path.Combine(Directory.GetParent(Datenpfad.Wirtschaft())!.Parent!.FullName, "assets", "modelle", ordner), "*.glb")
        .Select(d => Path.GetFileNameWithoutExtension(d)).Where(n => !Sonderbauten.Any(b => System.IO.Enumeration.FileSystemName.MatchesSimpleExpression(b, n)))
        .OrderBy(n => n, StringComparer.Ordinal).Select(n => ordner + "/" + n)).ToArray();

    // Umbau: 0 beim Neubau, sonst die Ausbaustufe, die während des Umbaus zu sehen ist.
    internal sealed record Bau(string Datei, int Umbau, BauGeruestPlan Plan, List<BauRohbau.Dreieck> Wand, List<Hausoeffnung> Oeffnungen, float Breite, float Tiefe, float Hoehe);

    static readonly Lazy<Bau[]> Alles = new(() => Modelle.Select(m => Lesen(m))
        .Concat(Modelle.Where(m => !m.Contains("wohnhaus_")).SelectMany(m => Stufen(m).Select(stufe => Lesen(m, stufe)))).ToArray());

    // Welche Ausbaustufen ein Modell zeigt: Gießerei und Schmiede je eine, die alten Wohnhäuser haben keine.
    static int[] Stufen(string datei) => datei switch
    {
        Schmiedmodell.Zwei => new[] { 2 },
        Schmiedmodell.Eins or "gebaeude/fachwerkhaus" or "gebaeude/buergerhaus" or "gebaeude/steinhaus" => new[] { 1 },
        _ => new[] { 1, 2, 3 }
    };
    // Vor diesen Häusern ist innerhalb des Umrisses kein Platz für ein Gerüst (docs/bereiche/darstellung.md). Kommt eines dazu oder fällt eines weg, soll es auffallen.
    static readonly string[] OhneGeruest =
    {
        "gebaeude/buergerhaus",
        "gebaeude/neubau/wohnhaus_elb_s1_g1", "gebaeude/neubau/wohnhaus_elb_s1_g2", "gebaeude/neubau/wohnhaus_elb_s1_g3", "gebaeude/neubau/wohnhaus_elb_s1_g4",
        "gebaeude/neubau/wohnhaus_elb_s5_g1",
        "gebaeude/neubau/wohnhaus_halbling_s1_g1", "gebaeude/neubau/wohnhaus_halbling_s1_g2", "gebaeude/neubau/wohnhaus_halbling_s1_g3", "gebaeude/neubau/wohnhaus_halbling_s1_g4",
        "gebaeude/neubau/wohnhaus_mensch_s1_g2", "gebaeude/neubau/wohnhaus_mensch_s1_g4",
        "gebaeude/neubau/wohnhaus_zwerg_s1_g4", "gebaeude/neubau/wohnhaus_zwerg_s4_g1", "gebaeude/buergerhaus im Umbau auf Stufe 1"
    };
    static IEnumerable<Bau> Bauten => Alles.Value.Where(b => b.Plan.Felder.Count > 0);

    // Prüft jedes Haus mit Gerüst und nennt am Ende alle, die durchfallen, nicht nur das erste.
    static void Je(Action<Bau> pruefung)
    {
        var fehler = new List<string>();
        foreach (var b in Bauten)
            try { pruefung(b); }
            catch (Exception e) { fehler.Add(e.Message); }
        Pruefe.Wahr(fehler.Count == 0, $"{fehler.Count} Häuser: " + string.Join(" | ", fehler));
    }

    // Was beim Umbau zählt: alles Sichtbare der gezeigten Stufe, im Sommer (Stadtansicht.S2.cs, UmbauSetzen). Wohnhäuser zeigen dabei dieselben Netze wie im Rohbau.
    static bool ImUmbau(string datei, string name, int stufe) =>
        name is not ("Geruest" or "Leerstand" or "Fahne" or "Wappen" or "Arbeit") && !name.StartsWith("Winteraeste") && !name.StartsWith("Verdraenger")
        && !new[] { 1, 2, 3 }.Any(s => s != stufe && name.EndsWith("Stufe" + s))
        && (!Schmiedmodell.IstNeubau(datei) || Schmiedmodell.Sicht(name) is Schmiedmodell.Stadtsicht.NachZustand or Schmiedmodell.Stadtsicht.NurNah);

    internal static Bau Lesen(string datei, int umbau = 0)
    {
        var modell = new Hausmodell(datei, mitNetz: true);
        var namen = modell.Netz.Keys.Where(n => umbau > 0 ? ImUmbau(datei, n, umbau) : BauRohbau.StehtIn(datei, n) && !BauRohbau.Gewaechs(n)).ToList();
        Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
        static (Vector3, Vector3) Kasten(IEnumerable<(Vector3 A, Vector3 B, Vector3 C)> netz)
        {
            Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
            foreach (var (a, b, c) in netz) (min, max) = (Vector3.Min(min, Vector3.Min(a, Vector3.Min(b, c))), Vector3.Max(max, Vector3.Max(a, Vector3.Max(b, c))));
            return (min, max);
        }
        (min, max) = Kasten(namen.SelectMany(n => modell.Netz[n]).Select(t => (t.A, t.B, t.C)));
        var mitte = new Vector3((min.X + max.X) / 2, 0, (min.Z + max.Z) / 2);
        float x = max.X - min.X + 0.45f, z = max.Z - min.Z + 0.45f;
        List<BauRohbau.Dreieck> Dreiecke(IEnumerable<string> teile) =>
            teile.SelectMany(n => modell.Netz[n]).Select(t => new BauRohbau.Dreieck(t.A - mitte, t.B - mitte, t.C - mitte)).ToList();
        var wand = Dreiecke(namen.Where(n => !BauGeruestPlan.IstSchild(n)));
        var oeffnungen = new List<Hausoeffnung>();
        foreach (var n in namen)
            for (int i = 0; i < modell.Netz[n].Count; i++)
                if (BauGeruestPlan.IstFenster(modell.Stoffe[n][i]))
                {
                    var (a, b) = Kasten(new[] { (modell.Netz[n][i].A, modell.Netz[n][i].B, modell.Netz[n][i].C) });
                    oeffnungen.Add(new(a - mitte, b - mitte, false));
                }
        foreach (var n in modell.Netz.Keys.Where(BauGeruestPlan.IstTuer))
        {
            var (a, b) = Kasten(modell.Netz[n].Select(t => (t.A, t.B, t.C)));
            oeffnungen.Add(new(a - mitte, b - mitte, true));
        }
        foreach (var k in new[] { "Anker_Tuer", "Tuer_" + datei.Split('/')[^1] })
            if (modell.HatAnker(k)) oeffnungen.Add(new(modell.Anker(k) - mitte, modell.Anker(k) - mitte + Vector3.UnitY * 2, true));
        var plan = BauGeruestPlan.Planen(wand, Dreiecke(modell.Netz.Keys.Where(BauGeruestPlan.IstSchild)), oeffnungen, x, z, BauHoehe.Geruestlagen(datei, max.Y));
        return new(datei, umbau, plan, wand, oeffnungen, x, z, max.Y);
    }

    static float[] Bild(Bau b, float anteil)
    {
        float hoehe = BauHoehe.GeruestHoehe(anteil, b.Hoehe, b.Plan.Lagen), schnitt = BauHoehe.Schnitt(anteil, b.Hoehe);
        return b.Plan.Teile.Select(t => b.Plan.Laenge(t, hoehe, schnitt)).ToArray();
    }

    static Vector3 Ende(in Geruestteil t) => t.Art == Geruestart.Pfosten ? t.Ort with { Y = Math.Max(t.Oben, t.Oben2) } : t.Ort + t.X;
    static string Name(Bau b) => b.Datei + (b.Umbau > 0 ? $" im Umbau auf Stufe {b.Umbau}" : "");
    static string Wer(Bau b, int i) => $"{Name(b)}: {b.Plan.Teile[i].Art} {i}, Feld {b.Plan.Teile[i].Feld}, Lage {b.Plan.Teile[i].Stock}";

    // Abstand zweier Achsen (Strecken) in der Mitte ihrer größten Nähe.
    static float Achsabstand(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        Vector3 u = b - a, v = d - c, w = a - c;
        float uu = u.LengthSquared(), uv = Vector3.Dot(u, v), vv = v.LengthSquared(), uw = Vector3.Dot(u, w), vw = Vector3.Dot(v, w), nenner = uu * vv - uv * uv;
        float s = nenner < 1e-6f ? 0.5f : Math.Clamp((uv * vw - vv * uw) / nenner, 0, 1), t = Math.Clamp((uv * s + vw) / vv, 0, 1);
        s = Math.Clamp((uv * t - uw) / uu, 0, 1);
        return Vector3.Distance(a + u * s, c + v * t);
    }

    // Welche Hölzer ein Teil tragen: Pfosten die Längsstangen und Streben, Längsstangen die Querhölzer und Rückbindungen, Querhölzer die Bohlen, eine Leiter hängt am Querholz.
    static int[][] Traeger(Bau b)
    {
        var teile = b.Plan.Teile;
        IEnumerable<int> Von(Geruestart art, Geruestform form) => Enumerable.Range(0, teile.Count).Where(i => teile[i].Art == art && teile[i].Form == form);
        var pfosten = Von(Geruestart.Pfosten, Geruestform.Baum).ToArray();
        var stangen = Von(Geruestart.Laengsstange, Geruestform.Laengs).ToArray();
        var quer = Von(Geruestart.Querholz, Geruestform.Quer).ToArray();
        return teile.Select(t => t switch
        {
            { Form: Geruestform.Laengs } => pfosten.Where(p => Achsabstand(t.Ort, Ende(t), teile[p].Ort, Ende(teile[p])) is > 0.10f and < 0.11f).ToArray(),
            { Form: Geruestform.Stab, Art: Geruestart.Strebe } => pfosten.Where(p => Achsabstand(t.Ort, Ende(t), teile[p].Ort, Ende(teile[p])) is > 0.07f and < 0.11f).ToArray(),
            { Form: Geruestform.Quer } => stangen.Where(p => MathF.Abs(t.Ort.Y - teile[p].Ort.Y - BauGeruestPlan.Stange) < 0.005f
                && Achsabstand(t.Ort, Ende(t), teile[p].Ort, Ende(teile[p])) < BauGeruestPlan.Stange + 0.005f).ToArray(),
            { Form: Geruestform.Stab, Art: Geruestart.Rueckbindung } => stangen.Where(p =>
                MathF.Abs(Achsabstand(t.Ort, Ende(t), teile[p].Ort, Ende(teile[p])) - BauGeruestPlan.Stange - BauGeruestPlan.Stab) < 0.005f).ToArray(),
            { Form: Geruestform.Bohle, Art: Geruestart.Bohle } => quer.Where(p => MathF.Abs(t.Ort.Y - teile[p].Ort.Y - 0.09f) < 0.005f
                && Achsabstand(t.Ort with { Y = 0 }, Ende(t) with { Y = 0 }, teile[p].Ort with { Y = 0 }, Ende(teile[p]) with { Y = 0 }) < 0.01f).ToArray(),
            { Art: Geruestart.Leiter } => quer.Where(p => teile[p].Feld == t.Feld && teile[p].Stock == t.Stock).ToArray(),
            _ => Array.Empty<int>()
        }).ToArray();
    }

    static int Mindestens(Geruestteil t) => t.Art is Geruestart.Pfosten or Geruestart.Schwelle || t.Form >= Geruestform.BundKreuz ? 0 : t.Art == Geruestart.Leiter ? 1 : 2;

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Baugerüst aus Hausmaßen: jedes Holz liegt an zwei tragenden Hölzern an, höchstens 5 mm daneben", () =>
        {
            Je(b =>
            {
                var traeger = Traeger(b);
                for (int i = 0; i < traeger.Length; i++)
                    Pruefe.Wahr(traeger[i].Length >= Mindestens(b.Plan.Teile[i]), $"{Wer(b, i)} hat {traeger[i].Length} Träger");
            });
        });
        yield return ("Baugerüst aus Hausmaßen: in keiner der 1140 Spielminuten schwebt etwas, vorwärts wie rückwärts", () =>
        {
            Je(b =>
            {
                var teile = b.Plan.Teile;
                var traeger = Traeger(b);
                var darunter = teile.Select((t, i) => t.Art == Geruestart.Pfosten && t.Stock > 0
                    ? teile.FindIndex(p => p.Art == Geruestart.Pfosten && Vector3.Distance(p.Ort with { Y = Math.Max(p.Oben, p.Oben2) }, t.Ort) < 0.001f) : -1).ToArray();
                for (int m = 0; m <= 1140; m++)
                {
                    var bild = Bild(b, m * Minute);
                    for (int i = 0; i < bild.Length; i++)
                    {
                        if (bild[i] <= 0) continue;
                        var t = teile[i];
                        if (darunter[i] >= 0) Pruefe.Wahr(MathF.Abs(teile[darunter[i]].Ort.Y + bild[darunter[i]] - t.Ort.Y) < 0.002f, $"{Wer(b, i)} steht bei {m} auf keinem Stamm");
                        int halt = traeger[i].Count(p => bild[p] > 0 && (teile[p].Art != Geruestart.Pfosten
                            || teile[p].Ort.Y + bild[p] >= Naechste(t, teile[p]) - 0.002f));
                        Pruefe.Wahr(halt >= Math.Min(2, Mindestens(t)), $"{Wer(b, i)} schwebt bei {m}: {halt} Träger");
                        // Eine obere Leiter steht auf den Bohlen der Lage darunter.
                        if (t.Art == Geruestart.Leiter && t.Stock > 0)
                            Pruefe.Wahr(Enumerable.Range(0, bild.Length).Any(p => bild[p] > 0 && teile[p].Art == Geruestart.Bohle && teile[p].Feld == t.Feld && teile[p].Stock == t.Stock - 1), Wer(b, i));
                        // Eine Rückbindung greift nur in eine Mauer, die schon steht.
                        if (t.Art == Geruestart.Rueckbindung) Pruefe.Wahr(BauHoehe.Schnitt(m * Minute, b.Hoehe) > t.Ort.Y, Wer(b, i));
                    }
                }
            });
        });
        yield return ("Baugerüst aus Hausmaßen: Feld für Feld, höchstens vier Zeitfelder je Art und Lage in einer Minute, Pfosten stetig", () =>
        {
            Je(b =>
            {
                var vorher = Bild(b, 0);
                // Was über dem Boden zu sehen ist: Ein eingegrabener Stamm beginnt 15 cm darunter.
                float Kopf(int i, float[] bild) => bild[i] > 0 ? b.Plan.Teile[i].Ort.Y + bild[i] : Math.Max(0, b.Plan.Teile[i].Ort.Y);
                var wechsel = new int[b.Plan.Teile.Count];
                for (int m = 1; m <= 1140; m++)
                {
                    var bild = Bild(b, m * Minute);
                    var neu = Enumerable.Range(0, bild.Length).Where(i => bild[i] > 0 != vorher[i] > 0 && b.Plan.Teile[i].Art != Geruestart.Pfosten).ToArray();
                    foreach (int i in neu) wechsel[i]++;
                    foreach (var g in neu.GroupBy(i => (b.Plan.Teile[i].Art, b.Plan.Teile[i].Stock)))
                        Pruefe.Wahr(g.Select(i => b.Plan.Teile[i].Feld).Distinct().Count() <= 4, $"{Name(b)}: {g.Key} bei {m}");
                    for (int i = 0; i < bild.Length; i++)
                        if (b.Plan.Teile[i].Art == Geruestart.Pfosten) Pruefe.Wahr(MathF.Abs(Kopf(i, bild) - Kopf(i, vorher)) < 0.5f, $"{Wer(b, i)} springt bei {m} von {Kopf(i, vorher):0.00} auf {Kopf(i, bild):0.00} m");
                    vorher = bild;
                }
                // Jedes Holz geht wieder ab; alles über der ersten Lage kommt vorher auch einmal dazu.
                for (int i = 0; i < wechsel.Length; i++)
                    if (b.Plan.Teile[i].Art != Geruestart.Pfosten) Pruefe.Wahr(wechsel[i] >= (b.Plan.Teile[i].Stock > 0 ? 2 : 1), $"{Wer(b, i)}: {wechsel[i]} Wechsel");
                Pruefe.Gleich(true, Bild(b, 1).All(l => l == 0));
            });
        });
        yield return ("Baugerüst aus Hausmaßen: am fertigen Dach ändert sich kein Holz, dort steht alles", () =>
        {
            Je(b =>
            {
                var fertig = Bild(b, 0.86f);
                Pruefe.Wahr(fertig.All(l => l > 0), Name(b));
                Pruefe.Gleich(true, fertig.SequenceEqual(Bild(b, 0.8599f)));
                Pruefe.Gleich(true, fertig.SequenceEqual(Bild(b, 0.90f)));
            });
        });
        yield return ("Baugerüst aus Hausmaßen: nur vorn und links, innerhalb des Umrisses, kein Holz im Haus und keines vor einer Tür", () =>
        {
            Je(b =>
            {
                var plan = b.Plan;
                Pruefe.Wahr(plan.Felder.Count > 0 && plan.Felder.All(f => f.Seite is 0 or 3), Name(b));
                // Die Schwellen der beiden Seiten kommen sich an der Ecke nicht ins Gehege (Bretter von 18 cm Breite).
                var bretter = plan.Teile.Where(t => t.Art == Geruestart.Schwelle).Select(t =>
                {
                    Vector3 e = t.Ort + t.X, halb = Vector3.Abs(Vector3.Normalize(t.Z)) * 0.09f;
                    return (Min: Vector3.Min(t.Ort, e) - halb, Max: Vector3.Max(t.Ort, e) + halb);
                }).ToArray();
                for (int i = 0; i < bretter.Length; i++)
                    for (int k = 0; k < i; k++)
                        Pruefe.Wahr(bretter[i].Max.X <= bretter[k].Min.X || bretter[k].Max.X <= bretter[i].Min.X || bretter[i].Max.Z <= bretter[k].Min.Z
                            || bretter[k].Max.Z <= bretter[i].Min.Z, $"{Name(b)}: Schwellen {k} und {i} liegen übereinander");
                var nah = b.Wand.Where(d => new[] { d.A, d.B, d.C }.Any(p => p.Z > b.Tiefe / 2 - 2 || p.X < -b.Breite / 2 + 2)).ToList();
                for (int i = 0; i < plan.Teile.Count; i++)
                {
                    var t = plan.Teile[i];
                    if (t.Form >= Geruestform.BundKreuz) continue;
                    Vector3 von = t.Ort, bis = Ende(t);
                    foreach (var p in new[] { von, bis })
                        Pruefe.Wahr(MathF.Abs(p.X) < b.Breite / 2 && MathF.Abs(p.Z) < b.Tiefe / 2, $"{Wer(b, i)} steht über den Umriss");
                    var tuer = b.Oeffnungen.FirstOrDefault(o => o.Tuer && t.Art != Geruestart.Schwelle && ImTuerweg(b, o, von, bis));
                    Pruefe.Wahr(tuer == default, $"{Wer(b, i)} vor einer Tür");
                    if (t.Art is Geruestart.Rueckbindung or Geruestart.Schwelle) continue;
                    // Achse des Holzes durch keine Fläche des Hauses.
                    Pruefe.Wahr(!nah.Any(d => Schneidet(von, bis, d)), $"{Wer(b, i)} steckt im Haus");
                }
            });
        });
        yield return ("Baugerüst aus Hausmaßen: höchstens 32.000 Dreiecke nah und 10.000 fern, zehn und zwei Netzgruppen; Lagen 2,3 bis 3,6 m, zur Kirche der Turm", () =>
        {
            Je(b =>
            {
                Pruefe.Wahr(b.Plan.Dreieckszahl <= BauGeruestPlan.Hoechstens, $"{Name(b)}: {b.Plan.Dreieckszahl}");
                Pruefe.Wahr(b.Plan.Teile.Count(t => t.Form < Geruestform.BundKreuz) * 12 <= 10000, Name(b));
                Pruefe.Wahr(b.Plan.Teile.Select(t => t.Form).Distinct().Count() <= 10, Name(b));
                for (int i = 1; i < b.Plan.Lagen.Length; i++) Pruefe.Wahr(b.Plan.Lagen[i] - b.Plan.Lagen[i - 1] is >= 2.3f and <= 3.6f, Name(b));
                Pruefe.Wahr(b.Plan.Belaege.Any(q => q.Stock == 0 && q.Erreichbar), Name(b));
            });
            Pruefe.Wahr(Alles.Value.Single(b => b.Datei == "gebaeude/prediger" && b.Umbau == 0).Plan.Belaege.Max(q => q.Oben) > 10, "Kirchturm");
        });
        yield return ("Baugerüst aus Hausmaßen: gleiche Maße, gleicher Plan; vor 14 Häusern ist kein Platz, dort steht keines", () =>
        {
            var b = Lesen("gebaeude/schmied");
            Pruefe.Gleich(true, b.Plan.Teile.SequenceEqual(Alles.Value.Single(q => q.Datei == b.Datei && q.Umbau == 0).Plan.Teile));
            var klein = Alles.Value.Single(q => q.Datei == Kleinstes);
            Pruefe.Gleich(0, klein.Plan.Teile.Count);
            for (float a = 0; a <= 1; a += 0.1f) Pruefe.Gleich(0, Bild(klein, a).Length);
            Pruefe.Gleich(string.Join(", ", OhneGeruest), string.Join(", ", Alles.Value.Where(q => q.Plan.Felder.Count == 0).Select(Name)));
        });
        yield return ("Baugerüst: Arbeitslagen lassen zu enge Lagen aus, teilen sehr hohe gleichmäßig und bleiben unter 3,6 m", () =>
        {
            Pruefe.Gleich(true, BauGeruestPlan.Arbeitslagen(new[] { 3.6f, 6f, 10.06f }).Select(l => MathF.Round(l, 2)).SequenceEqual(new[] { 3.6f, 6f, 9.3f }));
            Pruefe.Gleich(true, BauGeruestPlan.Arbeitslagen(new[] { 3f, 4.5f, 6f }).SequenceEqual(new[] { 3f, 6f }));
            Pruefe.Gleich(true, BauGeruestPlan.Arbeitslagen(new[] { 2.5f, 4.7f, 6.7f }).Select(l => MathF.Round(l, 2)).SequenceEqual(new[] { 2.5f, 5.8f }));
            Pruefe.Gleich(true, BauGeruestPlan.Arbeitslagen(new[] { 3f, 12f }).Select(l => MathF.Round(l, 2)).SequenceEqual(new[] { 3f, 6f, 9f, 12f }));
        });
    }

    // Höhe, auf der ein Holz am Pfosten liegt.
    static float Naechste(Geruestteil t, Geruestteil pfosten)
    {
        var e = Ende(t);
        if (MathF.Abs(e.Y - t.Ort.Y) < 0.01f) return t.Ort.Y;
        Vector3 a = t.Ort with { Y = 0 }, b = e with { Y = 0 }, p = pfosten.Ort with { Y = 0 };
        float u = Math.Clamp(Vector3.Dot(p - a, b - a) / Math.Max((b - a).LengthSquared(), 1e-6f), 0, 1);
        return t.Ort.Y + (e.Y - t.Ort.Y) * u;
    }

    // Eine Tür führt nach der Seite hinaus, der sie am nächsten liegt. Ihr Weg: 1,1 m breit, von der Tür bis über das Gerüst hinaus. Dort steht kein Holz, gleich welcher Seite.
    static bool ImTuerweg(Bau b, Hausoeffnung o, Vector3 von, Vector3 bis)
    {
        var mitte = (o.Min + o.Max) / 2;
        var nach = BauStellen.Nach.MinBy(r => (r.X != 0 ? b.Breite : b.Tiefe) / 2 - Vector3.Dot(mitte, r));
        var laengs = Vector3.Cross(Vector3.UnitY, nach);
        float s0 = Vector3.Dot(von - mitte, laengs), s1 = Vector3.Dot(bis - mitte, laengs), o0 = Vector3.Dot(von - mitte, nach), o1 = Vector3.Dot(bis - mitte, nach);
        return Math.Max(s0, s1) > -0.55f && Math.Min(s0, s1) < 0.55f && Math.Max(o0, o1) > 0;
    }

    static bool Schneidet(Vector3 von, Vector3 bis, BauRohbau.Dreieck d)
    {
        Vector3 r = bis - von, ab = d.B - d.A, ac = d.C - d.A, h = Vector3.Cross(r, ac);
        float a = Vector3.Dot(ab, h);
        if (MathF.Abs(a) < 1e-8f) return false;
        Vector3 s = von - d.A, q = Vector3.Cross(s, ab);
        float u = Vector3.Dot(s, h) / a, v = Vector3.Dot(r, q) / a, t = Vector3.Dot(ac, q) / a;
        return u >= 0 && v >= 0 && u + v <= 1 && t is >= 0 and <= 1;
    }
}
