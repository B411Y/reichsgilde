using System.Text.Json;
using System.Text.Json.Nodes;
using Reichsgilde.Core;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Regeln, die in jeder Partie zu jeder Zeit gelten – geprüft am Spielstand (<see cref="Speicherstand"/>), denn dort steht der ganze Zustand mit
/// Nummern und Namen statt Objekten. Jede Regel nennt die Stelle im Kern, die sie verspricht; geraten ist keine.
/// </summary>
static class Dauertestregeln
{
    static readonly JsonSerializerOptions Kompakt = new(Speicherung.Optionen) { WriteIndented = false };

    /// <summary>Der Zustand ohne das, was auch die Prüfsumme des Kerns weglässt (<see cref="Reichsgilde.Core.Mehrspieler.Zustandspruefsumme"/>).</summary>
    public static Speicherstand Stand(Simulation sim, bool ganz) => Speicherung.Erstellen(sim, null, DateTime.UnixEpoch) with
    {
        Titel = "", Tempo = 1, Spielerkonto = null, Warteschlange = null, EndetOhneMenschen = false,
        // Daten und Karte ändern sich in der Partie nicht (Bauwesen: „Die Karte wird einmal gesetzt und in der Partie nicht verändert“) – für den
        // Vergleich nach jedem Befehl wären sie nur Ballast; beim Laden und am Ende zählen sie mit.
        Daten = ganz ? sim.Wirtschaft!.Daten : null, Karte = ganz ? sim.Wirtschaft!.Karte : null,
    };

    public static byte[] Bytes(Speicherstand s) => JsonSerializer.SerializeToUtf8Bytes(s, Kompakt);

    /// <summary>Die erste Stelle, an der sich zwei Zustände unterscheiden („Wirtschaft.Betriebe[2].Lager.Eisen: 3 → 4“).</summary>
    public static string Unterschied(byte[] a, byte[] b) => Unterschied(JsonNode.Parse(a), JsonNode.Parse(b), "") ?? "nur in der Schreibweise";

    static string? Unterschied(JsonNode? a, JsonNode? b, string pfad)
    {
        string Kurz(JsonNode? n) => n is null ? "nichts" : n.ToJsonString() is { Length: > 90 } t ? t[..90] + "…" : n.ToJsonString();
        switch (a, b)
        {
            case (JsonObject x, JsonObject y):
                foreach (var (name, wert) in x)
                {
                    if (!y.ContainsKey(name)) return $"{pfad}.{name}: {Kurz(wert)} → fehlt";
                    if (Unterschied(wert, y[name], $"{pfad}.{name}") is { } u) return u;
                }
                foreach (var (name, wert) in y)
                    if (!x.ContainsKey(name)) return $"{pfad}.{name}: fehlt → {Kurz(wert)}";
                return x.Select(e => e.Key).SequenceEqual(y.Select(e => e.Key)) ? null : $"{pfad}: andere Reihenfolge ({string.Join(",", x.Select(e => e.Key).Take(8))} → {string.Join(",", y.Select(e => e.Key).Take(8))})";
            case (JsonArray x, JsonArray y):
                for (var i = 0; i < Math.Min(x.Count, y.Count); i++)
                    if (Unterschied(x[i], y[i], $"{pfad}[{i}]") is { } u) return u;
                return x.Count == y.Count ? null : $"{pfad}: {x.Count} → {y.Count} Einträge (zuletzt {Kurz(x.Count > y.Count ? x[^1] : y[^1])})";
            default:
                return Kurz(a) == Kurz(b) && a?.ToJsonString() == b?.ToJsonString() ? null : $"{pfad}: {Kurz(a)} → {Kurz(b)}";
        }
    }

    /// <summary>Prüft alle Regeln; je Verstoß ein Schlüssel (für das Zusammenfassen) und ein Satz.</summary>
    public static List<(string Regel, string Text)> Pruefen(Simulation sim, Speicherstand stand, byte[] bytes)
    {
        var f = new List<(string, string)>();
        void Falsch(string regel, string text) => f.Add((regel, text));
        var w = sim.Wirtschaft!;
        var d = w.Daten;
        var s = stand.Wirtschaft!;

        // Stadtwirtschaft.EinwohnerZaehlen: Zwischen zwei Minuten stehen die Marktfaktoren immer so, wie das Laden sie setzt – auch nach einem Befehl
        double[] Marktfaktoren() => w.Markt.Staende.SelectMany(x => new[] { x.Angebotsfaktor, x.NachfrageFaktor, x.Jahreszeitfaktor, x.Lagefaktor, x.LandhandelAngebot, x.LandhandelNachfrage })
            .Append(w.Markt.Einwohnerfaktor).Append(w.Markt.Ratsfaktor).ToArray();
        var faktoren = Marktfaktoren();
        w.EinwohnerZaehlen(); // ändert nur, wenn die Regel verletzt ist
        if (!faktoren.SequenceEqual(Marktfaktoren())) Falsch("Marktfaktoren veraltet", "Einwohner, Rat, Jahreszeit, Lagen oder Landhandel anders als nach dem Laden");

        // 1. Nur echte Zahlen (NaN und Unendlich schreibt der Spielstand als Text, Speicherung.Optionen: AllowNamedFloatingPointLiterals)
        if (bytes.AsSpan().IndexOf("\"NaN\""u8) >= 0 || bytes.AsSpan().IndexOf("Infinity\""u8) >= 0)
            Falsch("keine Zahl", KeineZahl(JsonNode.Parse(bytes), "") ?? "NaN oder Unendlich im Spielstand");

        var konten = s.Konten.Count;
        bool Konto(int i) => i >= 0 && i < konten;
        void Haus(int i, string wo) { if (!Konto(i)) Falsch("Haus gibt es nicht", $"{wo}: Haus Nr. {i} von {konten}"); }

        // 2. Häuser: Name eindeutig (Befehle nennen Häuser beim Namen, Stadtwirtschaft.Bearbeiten); AP nie negativ (Aktionspunkte.Ausgeben);
        //    Stand aus der Liste (Stadtwirtschaft.StandVon); Meistergrade ab 1 (Konto.Meistergrad); Erfahrung wächst nur
        foreach (var name in s.Konten.GroupBy(k => k.Inhaber).Where(g => g.Count() > 1)) Falsch("Hausname doppelt", name.Key);
        foreach (var k in s.Konten)
        {
            if (k.Aktionspunkte < 0) Falsch("AP negativ", $"{k.Inhaber}: {k.Aktionspunkte}");
            if (k.Stand < 0 || k.Stand >= d.Staende.Count) Falsch("Stand gibt es nicht", $"{k.Inhaber}: {k.Stand}");
            if (k.WohnhausStufe is { } ws && (ws < 0 || d.Wohnen is { } wo && ws >= wo.Stufen.Count)) Falsch("Wohnhausstufe gibt es nicht", $"{k.Inhaber}: {ws}");
            if (k.WohnhausRaeume is { } r && r.Distinct().Count() != r.Count) Falsch("Raum doppelt", $"{k.Inhaber}: {string.Join(",", r)}");
            foreach (var (beruf, grad) in k.Meistergrade ?? new())
                if (grad < 1 || d.Meistergrade is { } m && m.PruefungFuer(grad + 1) is null && m.PruefungFuer(grad) is null && grad > 1) Falsch("Meistergrad gibt es nicht", $"{k.Inhaber}: {beruf} {grad}");
        }

        // 3. Betriebe: Name eindeutig (BetriebEroeffnen wirft sonst); Lager nie negativ (Betrieb.Auslagern); höchstens so viele Arbeiter wie Plätze
        //    (Betrieb.Einstellen); Belegung = Arbeiter; Arbeiternummern eindeutig; Laune 0–100 (Werkstattwesen.ZielLaune)
        var betriebe = new Dictionary<string, BetriebStand>(StringComparer.Ordinal);
        foreach (var b in s.Betriebe)
        {
            if (!betriebe.TryAdd(b.Name, b)) Falsch("Betrieb doppelt", b.Name);
            Haus(b.Konto, $"Betrieb {b.Name}");
            foreach (var (ware, stueck) in b.Lager)
            {
                if (stueck < 0) Falsch("Lager negativ", $"{b.Name}: {stueck} {ware}");
                if (!d.Waren.ContainsKey(ware)) Falsch("Ware gibt es nicht", $"{b.Name}: Lager {ware}");
            }
            foreach (var ware in b.Zurueckgehalten ?? new())
                if (!d.Waren.ContainsKey(ware)) Falsch("Ware gibt es nicht", $"{b.Name}: zurückgehalten „{(ware.Length > 40 ? ware[..40] + "…" : ware)}“");
            var arbeiter = b.Arbeiter ?? new();
            if (d.KenntArt(b.Art) && arbeiter.Count > d.Art(b.Art).Plaetze) Falsch("mehr Arbeiter als Plätze", $"{b.Name}: {arbeiter.Count} von {d.Art(b.Art).Plaetze}");
            if (b.Belegung.Values.Sum() != arbeiter.Count || b.Belegung.Values.Any(n => n < 0)) Falsch("Belegung passt nicht", $"{b.Name}: {b.Belegung.Values.Sum()} zu {arbeiter.Count}");
            if (arbeiter.Select(a => a.Nummer).Distinct().Count() != arbeiter.Count) Falsch("Arbeiter doppelt", b.Name);
            foreach (var a in arbeiter)
                if (!(a.Laune is >= 0 and <= 100)) Falsch("Laune außerhalb 0–100", $"{b.Name}: {a.Laune}");
            if (d.Logistik.HoechstKarren(d.Art(b.Art).InDerStadt ? Arbeitsort.Werkstatt : Arbeitsort.Umland) is { } hoechst && b.Karren.Count > hoechst) Falsch("zu viele Karren", $"{b.Name}: {b.Karren.Count} von {hoechst}");

            // 4. Karren: Ladung über 0 und höchstens die Ladeflächen (Karren.Laden/KarrenBeladenVerboten); Orte sind eigene Betriebe
            //    (KarrenLosschickenVerboten), und VerkaufVerboten hält sie fest, solange ein Karren dort steht oder hinfährt
            foreach (var (c, i) in b.Karren.Select((c, i) => (c, i)))
            {
                var wer = $"{b.Name}, Karren {i} ({c.Typ}, {c.Zustand})";
                if (!d.Logistik.Karren.TryGetValue(c.Typ, out var art)) { Falsch("Karrentyp gibt es nicht", wer); continue; }
                if (c.Ladung.Values.Any(n => n <= 0)) Falsch("Ladung nicht über 0", wer);
                var flaechen = c.Ladung.Values.Where(n => n > 0).Sum(n => (n - 1L) / art.KapazitaetJeSorte + 1);
                if (flaechen > art.Sorten) Falsch("Karren überladen", $"{wer}: {string.Join(", ", c.Ladung.Select(x => $"{x.Value} {x.Key}"))} auf {art.Sorten} × {art.KapazitaetJeSorte}");
                foreach (var (feld, ort) in new[] { ("StandortBetrieb", c.StandortBetrieb), ("ZielBetrieb", c.ZielBetrieb), ("VonBetrieb", c.VonBetrieb) })
                    if (ort is not null && s.Betriebe.FirstOrDefault(x => x.Name == ort) is var o && (o is null || o.Konto != b.Konto))
                        Falsch("Karren an fremdem oder gelöschtem Betrieb", $"{wer}: {feld} {ort}");
            }
        }
        foreach (var frei in s.Abgegeben ?? new())
            if (betriebe.ContainsKey(frei.Name)) Falsch("Betrieb frei und vergeben", frei.Name); // LiegenschaftErwerbenAusfuehren nimmt ihn aus der Liste

        // 5. Schiffe: Name eindeutig (Schiffahrt.Taufen); Laderäume (AuftragVerboten); Ladung nie negativ. Der Betrieb eines Auftrags darf verkauft sein
        //    (Schiffahrt: dann geht die Fracht an den Markt), er ist darum keine Regel.
        if (s.Schiffahrt is { } fahrt)
            foreach (var schiff in fahrt.Schiffe)
            {
                Haus(schiff.Konto, $"Schiff {schiff.Name}");
                if (fahrt.Schiffe.Count(x => x.Name == schiff.Name) > 1) Falsch("Schiff doppelt", schiff.Name);
                if (schiff.Ladung.Values.Any(n => n < 0)) Falsch("Ladung nicht über 0", $"Schiff {schiff.Name}");
                if (d.Schiffshandel!.Schiffe.TryGetValue(schiff.Typ, out var art) && schiff.Ladung.Values.Where(n => n > 0).Sum(n => (n - 1L) / art.KapazitaetJeSorte + 1) > art.Sorten)
                    Falsch("Schiff überladen", $"{schiff.Name}: {string.Join(", ", schiff.Ladung.Select(x => $"{x.Value} {x.Key}"))}");
            }

        // 6. Personen: Nummern eindeutig; jede gehört zu höchstens einem Haus; Oberhaupt und Ehepartner leben und gehören dazu (Familienbuch: Tod des
        //    Oberhaupts → Erbfall); Kandidaten leben und gehören zu keinem Haus; Talente 0…höchstens (Familienbuch.Runden); Stress 0…höchstens
        if (s.Familien is { } fam)
        {
            var personen = new Dictionary<int, PersonStand>();
            foreach (var p in fam.Personen)
            {
                if (!personen.TryAdd(p.Nummer, p)) Falsch("Person doppelt", $"P{p.Nummer}");
                if (p.Nummer >= fam.NaechsteNummer) Falsch("Personennummer noch nicht vergeben", $"P{p.Nummer} ab {fam.NaechsteNummer}");
                if (p.Talente is { } t && t.Any(x => !(x >= 0 && x <= d.Dynastie.Talente.Hoechstwert))) Falsch("Talent außerhalb", $"P{p.Nummer}: {string.Join(",", t)}");
                if (p.Stress is { } st && !(st.Wert >= 0 && st.Wert <= (d.Stress?.Hoechstwert ?? 100))) Falsch("Stress außerhalb", $"P{p.Nummer}: {st.Wert}");
            }
            bool Lebt(int n) => personen.TryGetValue(n, out var p) && p.Todesjahr is null;
            foreach (var n in fam.Familien.SelectMany(x => x.Mitglieder).GroupBy(x => x).Where(g => g.Count() > 1)) Falsch("Person in zwei Häusern", $"P{n.Key}");
            foreach (var x in fam.Familien)
            {
                Haus(x.Konto, $"Familie {x.Nachname}");
                foreach (var n in x.Mitglieder.Concat(x.Ahnen).Where(n => !personen.ContainsKey(n))) Falsch("Person gibt es nicht", $"Familie {x.Nachname}: P{n}");
                if (Konto(x.Konto) && !s.Konten[x.Konto].IstErloschen && (!Lebt(x.Oberhaupt) || !x.Mitglieder.Contains(x.Oberhaupt))) Falsch("Oberhaupt tot oder fremd", $"Familie {x.Nachname}: P{x.Oberhaupt}");
                if (x.Ehepartner is { } e && (!Lebt(e) || !x.Mitglieder.Contains(e) || e == x.Oberhaupt)) Falsch("Ehepartner tot oder fremd", $"Familie {x.Nachname}: P{e}");
                if (x.Testament is { } q && !Lebt(q)) Falsch("Testament für Tote", $"Familie {x.Nachname}: P{q}");
            }
            foreach (var k in fam.Kandidaten)
            {
                if (!Lebt(k.Person)) Falsch("Kandidat tot", $"P{k.Person}");
                if (fam.Familien.Any(x => x.Mitglieder.Contains(k.Person))) Falsch("Kandidat gehört schon zu einem Haus", $"P{k.Person}");
            }
            foreach (var z in fam.Zuneigung) { Haus(z.Konto, "Zuneigung"); if (fam.Kandidaten.All(k => k.Person != z.Kandidat)) Falsch("Zuneigung zu jemandem, der weg ist", $"P{z.Kandidat}"); }
        }

        // 7. Rat: jedes Amt höchstens einmal je Haus und Ratsherr – ein Haus hält ein Amt (Stadtrat); Bewerbung um ein Amt, das es gibt
        if (s.Rat is { } rat)
        {
            foreach (var g in rat.Aemter.Values.Where(a => a.Konto is not null).GroupBy(a => a.Konto).Where(g => g.Count() > 1)) Falsch("Haus mit zwei Ämtern", s.Konten[g.Key!.Value].Inhaber);
            foreach (var g in rat.Aemter.Values.Where(a => a.Ratsherr is not null).GroupBy(a => a.Ratsherr).Where(g => g.Count() > 1)) Falsch("Ratsherr mit zwei Ämtern", g.Key!);
            foreach (var (haus, amt) in rat.Bewerbungen) if (!rat.Aemter.ContainsKey(amt)) Falsch("Amt gibt es nicht", $"Bewerbung {haus}: {amt}");
        }

        // 8. Grundstücke: Nummern eindeutig; jedes Gebäude an höchstens einem Ort (ein Haus wohnt an einer Stelle, ein Betrieb steht an einer)
        if (s.Bauen is { } bauen)
        {
            foreach (var g in bauen.Grundstuecke.GroupBy(x => x.Nummer).Where(g => g.Count() > 1)) Falsch("Grundstück doppelt", $"Nr. {g.Key}");
            foreach (var g in bauen.Grundstuecke.Where(x => x.Betrieb is not null).GroupBy(x => x.Betrieb).Where(g => g.Count() > 1)) Falsch("Betrieb an zwei Orten", g.Key!);
            foreach (var g in bauen.Grundstuecke.Where(x => x is { Art: Reichsgilde.Core.Bauen.Grundstuecksart.Wohnhaus, Besitzer: not null, Arbeit: null }).GroupBy(x => x.Besitzer).Where(g => g.Count() > 1))
                Falsch("Haus wohnt an zwei Orten", s.Konten[g.Key!.Value].Inhaber);
        }

        // 9. Geldleihe: Kassen nie negativ und nur für Betriebe, die es gibt (Bankwesen.KasseAbheben, KasseAufloesen); ein Kredit je Haus, nie bei sich
        //    selbst (KreditVerboten), Rest nie negativ (Zahlen: höchstens der Rest)
        if (s.Bank is { } bank)
        {
            foreach (var (name, kasse) in bank.Kassen)
            {
                if (kasse < 0) Falsch("Kasse negativ", $"{name}: {kasse}");
                if (!betriebe.ContainsKey(name)) Falsch("Kasse ohne Betrieb", name);
            }
            foreach (var k in bank.Kredite)
            {
                Haus(k.Geber, "Kredit"); Haus(k.Nehmer, "Kredit");
                if (k.Rest < -1e-6 || k.Aufgelaufen < -1e-6) Falsch("Kredit negativ", $"Nr. {k.Nummer}: {k.Rest}");
                if (k.Geber == k.Nehmer) Falsch("Kredit bei sich selbst", $"Nr. {k.Nummer}");
            }
            foreach (var g in bank.Kredite.GroupBy(k => k.Nehmer).Where(g => g.Count() > 1)) Falsch("zwei Kredite", s.Konten[g.Key].Inhaber);
        }

        // 10. Barde und Würfeltisch nur für Betriebe, die es gibt (Gastwirtschaft.BetriebAufgegeben). Nächtliche Aufträge dürfen dagegen einem verkauften
        //     Betrieb gelten: Unterwelt.Nacht und Diebeswesen.Einbruch prüfen das in der Nacht („Inzwischen verkauft“).
        foreach (var name in s.Gastwirtschaft is { } gast ? gast.Barde.Concat(gast.Wuerfeltisch) : Enumerable.Empty<string>())
            if (!betriebe.ContainsKey(name)) Falsch("Gastwirtschaft ohne Betrieb", name);

        // 11. Meinungen höchstens ±Höchstwert (Meinungswesen.TatEintragen); der Entwicklergrund gleicht die Summe aus und darf darüber liegen
        if (s.Meinungen is { } mein && d.Meinungen is { } md)
            foreach (var g in mein.Gruende.Where(g => !(Math.Abs(g.Wert) <= md.Hoechstwert + 1e-9) && g.Art != "entwickler")) Falsch("Meinung außerhalb", $"{g.Von} über {g.Ueber}: {g.Art} {g.Wert}");

        // 12. Geheimnisse: Wissen nur über Geheimnisse, die es gibt; Entscheidungen: Nummern eindeutig
        if (s.Geheimnisse is { } geheim)
            foreach (var x in geheim.Wissen.Where(x => geheim.Geheimnisse.All(g => g.Nummer != x.Geheimnis))) Falsch("Wissen über nichts", $"Nr. {x.Geheimnis}");
        if (s.Entscheidungen is { } ent && ent.Offen.Select(e => e.Nummer).Distinct().Count() != ent.Offen.Count) Falsch("Entscheidung doppelt", "");
        return f;
    }

    static string? KeineZahl(JsonNode? n, string pfad) => n switch
    {
        JsonObject o => o.Select(x => KeineZahl(x.Value, $"{pfad}.{x.Key}")).FirstOrDefault(x => x is not null),
        JsonArray a => a.Select((x, i) => KeineZahl(x, $"{pfad}[{i}]")).FirstOrDefault(x => x is not null),
        JsonValue v when v.TryGetValue<string>(out var t) && t is "NaN" or "Infinity" or "-Infinity" => $"{pfad} = {n}",
        _ => null,
    };
}
