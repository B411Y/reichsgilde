using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Reichsgilde.Core;
using Reichsgilde.Core.Gauner;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

// ═════════════════════════════════════════════════════════════════════════════
//  Tuermessung – Vorsorge der KI-Häuser gegen Diebe (Messung, kein Test; ki.tuervorsorge, Nutzer 25.12.2026)
//
//  Aufruf:  dotnet run -c Release --project tests/Reichsgilde.Core.Tests -- messen tuer [Jahre] [Startwerte] --datei=pfad.jsonl
//                [--ab=1] [--karten=greybox] [--staerken=Leicht,Normal,Schwer] [--rivalen=3,7] [--rollen=Schmied,…,Dieb fleißig|wechselnd]
//                [--ohne] [--chancen=0.1,0.3,0.7] [--ablagerwert=1000] [--streuung=0.3] [--parallel=4]
//
//  Je Karte, Stärke der KI-Gegner, Zahl der Rivalen, Rolle des Spielers und Startwert (n × 101) eine Partie. Der Spieler wird von der KI geführt,
//  hat genau einen Betrieb und kauft selbst keine Tür auf Vorrat (Messaufbau.BezugOhneTuervorsorge): Für ihn ändert sich nur, was die Rivalen tun.
//  Rollen: die zehn Berufe (ausgewogen geführt), „Dieb wagemutig“ (die KI bricht mit eigenen Leuten ein, höchstens zwei Taten im Jahr) und
//  „Dieb fleißig“ (ausgewogen geführt, dazu jede Nacht mit allen freien Aufträgen ein Einbruch in die lohnendsten Lager – so spielt ein Mensch).
//  --rollen=wechselnd: je Startwert zwei Berufe und einer der beiden Diebe, reihum. Partien mit demselben Startwert teilen Stadt und Gegner und sagen
//  zusammen kaum mehr als eine – viele Startwerte mit wenigen Rollen messen darum genauer als umgekehrt.
//  --ohne lässt den Abschnitt ki.tuervorsorge weg (rechnet wie der Kern davor); die übrigen Schalter ändern seine Werte.
//
//  Ausgabe: je Partie eine JSON-Zeile (Häuser mit Reinvermögen, Gewinn, Raub und Türen je Jahr, jeder Einbruch in ein Lager), dazu eine kurze Übersicht.
//  Ändert keinen Wert.
// ═════════════════════════════════════════════════════════════════════════════

static class Tuermessung
{
    const string Tuer = "Eisentuer", Wagemutig = "Dieb wagemutig", Fleissig = "Dieb fleißig";

    /// <summary>Zu dieser Minute des Tages (10 Uhr, vor der Politikstunde der KI) schickt der fleißige Dieb seine Leute aus.</summary>
    const int Diebesstunde = 10 * 60 - Spielzeit.TagesbeginnMinute;

    /// <summary>Unter diesem Erwartungswert (Gulden je Nacht) lohnt sich für den fleißigen Dieb kein Einbruch.</summary>
    const double LohntAb = 25;

    sealed record Lauf(string Rolle, Messaufbau Aufbau);

    /// <summary>Was die Messpartie nicht kennt: Einbrüche in Lager, Türen und Lagerwerte je Haus und Jahr.</summary>
    sealed class Zusatz
    {
        public bool Angemeldet;
        public readonly List<int[]> Einbrueche = new();
        /// <summary>Je Haus und Jahr: Betriebe mit Einrichtung, davon mit Tür, davon ohne Tür mit Lagerwert ab 1.000; Türen auf Vorrat gekauft.</summary>
        public readonly Dictionary<int, List<int[]>> Haus = new();
        public readonly Dictionary<int, int> Vorsorge = new();
    }

    public static int Erstellen(string[] args)
    {
        string? Schalter(string name) => args.FirstOrDefault(a => a.StartsWith($"--{name}="))?.Split('=', 2)[1];
        double? Zahl(string name) => Schalter(name) is { } s ? double.Parse(s, CultureInfo.InvariantCulture) : null;
        var worte = args.Where(a => !a.StartsWith("--")).ToList();
        var jahre = worte.Count > 0 ? int.Parse(worte[0]) : 20;
        var startwerte = worte.Count > 1 ? int.Parse(worte[1]) : 4;
        var ab = (int)(Zahl("ab") ?? 1);
        var karten = (Schalter("karten") ?? "greybox").Split(',');
        var staerken = (Schalter("staerken") ?? "Leicht,Normal,Schwer").Split(',').Select(Enum.Parse<KiStaerke>).ToList();
        var rivalen = (Schalter("rivalen") ?? "3,7").Split(',').Select(int.Parse).ToList();
        var parallel = (int)(Zahl("parallel") ?? 4);
        var ohne = args.Contains("--ohne");
        var chancen = Schalter("chancen")?.Split(',').Select(s => double.Parse(s, CultureInfo.InvariantCulture)).ToArray();
        var q = new Messquellen(anpassen: json => Anpassen(json, ohne, chancen, Zahl("ablagerwert"), Zahl("streuung")));
        var daten = Wirtschaftsdaten.AusJson(q.Wirtschaft);
        var berufe = daten.Berufe.Keys.ToList();
        var wechselnd = Schalter("rollen") == "wechselnd";
        var rollen = Schalter("rollen")?.Split(',').ToList() ?? berufe.Append(Wagemutig).Append(Fleissig).ToList();
        IEnumerable<string> Rollen(int s) => !wechselnd ? rollen
            : new[] { berufe[2 * s % berufe.Count], berufe[(2 * s + 1) % berufe.Count], s % 2 == 0 ? Wagemutig : Fleissig };

        var laeufe = new List<Lauf>();
        for (var s = ab; s < ab + startwerte; s++) // Startwert außen: Ein Abbruch lässt volle Sätze zurück
            foreach (var karte in karten)
                foreach (var staerke in staerken)
                    foreach (var n in rivalen)
                        foreach (var rolle in Rollen(s))
                            laeufe.Add(new Lauf(rolle, new Messaufbau(karte, s * 101, jahre, Beruf: rolle.StartsWith("Dieb") ? "Dieb" : rolle, Rivalen: n, KiStaerke: staerke,
                                BezugOhneTuervorsorge: true, BezugCharakter: rolle == Wagemutig ? KiCharakter.Wagemutig : KiCharakter.Ausgewogen)));
        var d = daten.Ki?.Tuervorsorge;
        Console.Error.WriteLine($"Türmessung: {laeufe.Count} Partien zu {jahre} Jahren, {parallel} parallel, Vorsorge " +
            (d is null ? "aus" : FormattableString.Invariant($"ab {d.AbLagerwert} ± {d.Streuung:P0}, Chance {d.ChanceLeicht}/{d.ChanceNormal}/{d.ChanceSchwer}")));
        var datei = Schalter("datei");
        using var aus = datei is null ? null : new StreamWriter(datei) { AutoFlush = true };
        var form = new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        var fertig = 0;
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        var zeilen = new ConcurrentBag<(Lauf Lauf, double Raub, double Rein)>();
        Parallel.ForEach(Partitioner.Create(laeufe, EnumerablePartitionerOptions.NoBuffering), new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, parallel) }, l =>
        {
            var z = new Zusatz();
            var p = Messpartie.Spielen(l.Aufbau, q, jeStunde: w => JeStunde(w, z, l), jahresende: (w, _) => Jahresende(w, z));
            var zeile = Zeile(l, p, z);
            zeilen.Add((l, z.Einbrueche.Where(e => e[2] > 0).Sum(e => (double)e[5]) / jahre / Math.Max(1, p.Ki.Count()), p.Ki.Average(h => h.Jahre[^1].Rein)));
            lock (zeilen)
            {
                aus?.WriteLine(zeile.ToJsonString(form));
                if (++fertig % 20 == 0 || fertig == laeufe.Count) Console.Error.WriteLine($"  {fertig}/{laeufe.Count} · {uhr.Elapsed.TotalMinutes:0.0} min");
            }
        });
        Console.WriteLine("Stärke · Rivalen · Partien · Einbruchsraub je Rivale und Jahr · Reinvermögen je Rivale am Ende");
        foreach (var g in zeilen.GroupBy(x => (x.Lauf.Aufbau.KiStaerke, x.Lauf.Aufbau.Rivalen)).OrderBy(g => g.Key))
            Console.WriteLine(FormattableString.Invariant($"{g.Key.KiStaerke} · {g.Key.Rivalen} · {g.Count()} · {g.Average(x => x.Raub):0.0} · {g.Average(x => x.Rein):0}"));
        return 0;
    }

    /// <summary>Die Wirtschaftsdaten ohne Abschnitt <c>ki.tuervorsorge</c> bzw. mit anderen Werten darin.</summary>
    static string Anpassen(string json, bool ohne, double[]? chancen, double? abLagerwert, double? streuung)
    {
        if (!ohne && chancen is null && abLagerwert is null && streuung is null) return json;
        var wurzel = JsonNode.Parse(json, documentOptions: new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true })!;
        var ki = wurzel["ki"]!.AsObject();
        if (ohne) { ki.Remove("tuervorsorge"); return wurzel.ToJsonString(); }
        var t = ki["tuervorsorge"]!.AsObject();
        if (chancen is { Length: 3 }) (t["chanceLeicht"], t["chanceNormal"], t["chanceSchwer"]) = (chancen[0], chancen[1], chancen[2]);
        if (abLagerwert is { } a) t["abLagerwert"] = a;
        if (streuung is { } s) t["streuung"] = s;
        return wurzel.ToJsonString();
    }

    static void JeStunde(Stadtwirtschaft w, Zusatz z, Lauf l)
    {
        if (!z.Angemeldet)
        {
            z.Angemeldet = true;
            w.Gauner.Vorfaelle.Neu += v =>
            {
                if (v.Art != Vorfallart.Einbruch || v.Ort != Vorfallort.Betrieb) return;
                var b = w.Betriebe.FirstOrDefault(x => x.Name == v.Betrieb);
                z.Einbrueche.Add(new[]
                {
                    v.Jahr - Spielzeit.StartJahr + 1, v.Taeterhaus is { } t ? Nummer(w, t) : -1, v.Opfer is { } o ? Nummer(w, o) : -1, v.IstBande ? 0 : 1,
                    v.Erfolg ? 1 : 0, (int)Math.Round(v.Wert), b?.HatEinrichtung(Tuer) == true ? 1 : 0, v.Waechter ? 1 : 0, v.Versuch ?? 0,
                });
            };
            w.Meldung += m =>
            {
                if (!m.Contains(": kauft Einrichtung für ") || !m.Contains(" – vorsorglich, ")) return;
                var haus = w.Konten.ToList().FindIndex(k => m.StartsWith(k.Inhaber + ": ", StringComparison.Ordinal));
                z.Vorsorge[haus] = z.Vorsorge.GetValueOrDefault(haus) + 1;
            };
        }
        if (l.Rolle == Fleissig && w.Uhr.MinuteImTag == Diebesstunde) EinbruecheBeauftragen(w, w.Konten[0]);
    }

    static int Nummer(Stadtwirtschaft w, Konto k)
    {
        for (var i = 0; i < w.Konten.Count; i++) if (w.Konten[i] == k) return i;
        return -1;
    }

    /// <summary>Der fleißige Dieb: alle freien Aufträge der Nacht gegen die Lager, die im Mittel am meisten bringen (Tür und Wächter rechnet er ein).</summary>
    static void EinbruecheBeauftragen(Stadtwirtschaft w, Konto dieb)
    {
        if (!dieb.IstAktiv || w.Diebe.Verboten(dieb, Diebesstueck.Einbruch) is not null) return;
        foreach (var b in w.Betriebe.Where(b => b.Konto != dieb && b.Konto.IstAktiv).Select(b => (Betrieb: b, Wert: w.Diebe.ErwarteterEinbruch(b, dieb)))
                     .Where(x => x.Wert >= LohntAb).OrderByDescending(x => x.Wert).ThenBy(x => x.Betrieb.Name, StringComparer.Ordinal).Select(x => x.Betrieb).ToList())
        {
            if (w.Diebe.Verboten(dieb, Diebesstueck.Einbruch) is not null) return; // alle Aufträge der Nacht vergeben
            if (!w.Ausfuehren(dieb, new Einbrechen(b.Konto.Inhaber, b.Name)).Erfolg) return; // keine Aktionspunkte mehr
        }
    }

    static void Jahresende(Stadtwirtschaft w, Zusatz z)
    {
        for (var i = 0; i < w.Konten.Count; i++)
        {
            var betriebe = w.Betriebe.Where(b => b.Konto == w.Konten[i] && w.Werkstaetten.KannEinrichtung(b)).ToList();
            if (!z.Haus.TryGetValue(i, out var liste)) z.Haus[i] = liste = new();
            liste.Add(new[]
            {
                betriebe.Count, betriebe.Count(b => b.HatEinrichtung(Tuer)),
                betriebe.Count(b => !b.HatEinrichtung(Tuer) && w.Gauner.MoeglicheBeute(b).Sum(x => x.Wert) >= 1000), z.Vorsorge.GetValueOrDefault(i),
            });
            z.Vorsorge.Remove(i);
        }
    }

    static JsonObject Zeile(Lauf l, Partieergebnis p, Zusatz z)
    {
        static JsonArray Zahlen(IEnumerable<double> werte) => new(werte.Select(x => (JsonNode)Math.Round(x)).ToArray());
        static JsonArray Reihen(IEnumerable<int[]> reihen) => new(reihen.Select(r => (JsonNode)new JsonArray(r.Select(x => (JsonNode)x).ToArray())).ToArray());
        return new JsonObject
        {
            ["karte"] = l.Aufbau.Karte, ["startwert"] = l.Aufbau.Startwert, ["staerke"] = l.Aufbau.KiStaerke.ToString(), ["rivalen"] = l.Aufbau.Rivalen, ["rolle"] = l.Rolle,
            ["haeuser"] = new JsonArray(p.Haeuser.Select((h, i) => (JsonNode)new JsonObject
            {
                ["beruf"] = h.Startberuf, ["start"] = Math.Round(h.StartBar), ["rein"] = Zahlen(h.Jahre.Select(j => j.Rein)), ["gewinn"] = Zahlen(h.Jahre.Select(j => j.Gewinn)),
                ["raub"] = Zahlen(h.Jahre.Select(j => j.Raub)), ["gaunerei"] = Zahlen(h.Jahre.Select(j => j.Gaunerei)), ["gericht"] = Zahlen(h.Jahre.Select(j => j.Gericht)),
                ["beute"] = h.IstSpieler ? Zahlen(h.Jahre.Select(j => j.Sonder.GetValueOrDefault("Beute"))) : null,
                ["buerger"] = h.BuergerReinJahr, ["bankrott"] = h.BankrottJahr, ["erloschen"] = h.ErloschenJahr, ["tueren"] = Reihen(z.Haus[i]),
            }).ToArray()),
            ["einbrueche"] = Reihen(z.Einbrueche),
            ["raubarten"] = new JsonObject(p.Raubarten.Select(x => new KeyValuePair<string, JsonNode?>(x.Key, Math.Round(x.Value)))),
            ["fehler"] = p.Fehler,
        };
    }
}
