using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Entwickler;
using Reichsgilde.Core.Mehrspieler;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

// ════════════════════════════════════════════════════════════════════════════
//  Dauertest mit Zufall (Fuzzing) für den Kern
//
//  Aufruf:  dotnet run -c Release --project tests/Reichsgilde.Core.Tests -- messen dauertest [Startzahlen] [Jahre]
//                [--ab=1] [--parallel=n] [--minuten=30] [--befehle=250] [--karten=greybox,koeln] [--menschen=2] [--ohne-kuerzen]
//
//  Aus jeder Startzahl entsteht eine Partie mit gewürfelten Startoptionen und eine Folge gewürfelter Befehle (gültige und Unfug,
//  Befehlswuerfel). Geprüft wird nach jedem Schritt:
//    • Nichts stürzt ab (Befehl, Tick, Speichern, Laden).
//    • Ein abgelehnter Befehl nennt einen Grund und ändert nichts am Spielstand.
//    • Die Regeln aus Dauertestregeln gelten.
//    • Eine zweite Partie führt dieselben Befehle über den Befehlsboten aus, wird in zufälligen Abständen gespeichert und geladen und muss
//      bitgleich mit der ersten bleiben.
//    • Dieselbe Befehlsfolge noch einmal ergibt dieselbe Prüfsumme.
//  Ein Fund nennt Startzahl, Minute und die Befehlsfolge, automatisch gekürzt auf das, was für den Fehler nötig ist.
//  Kurze feste Auswahl im normalen Testlauf: DauertestTests.cs.
// ════════════════════════════════════════════════════════════════════════════

/// <summary>Ein Schritt der Folge: zu dieser Minute (vor dem Tick) ein Befehl dieses Hauses – oder Speichern und Laden (<paramref name="Befehl"/> null).</summary>
/// <param name="Verzoegerung">0: wirkt sofort; sonst reiht der Bote ihn so viele Ticks später ein (Warteschlange, Mehrspieler).</param>
sealed record Schritt(long Minute, int Haus, Befehl? Befehl, int Verzoegerung = 0, IReadOnlyList<string>? Unfug = null)
{
    static readonly JsonSerializerOptions Kompakt = new(Speicherung.Optionen) { WriteIndented = false };

    public override string ToString() => Befehl is null ? $"{Uhr()} speichern und laden"
        : $"{Uhr()} Haus {Haus}{(Verzoegerung > 0 ? $" (+{Verzoegerung} Ticks)" : "")}: {(JsonSerializer.Serialize(Befehl, Kompakt) is { Length: > 400 } lang ? lang[..400] + "…" : JsonSerializer.Serialize(Befehl, Kompakt))}";

    string Uhr() => new Spielzeit(Minute) is var z ? $"Minute {Minute} ({z.Jahr}, {z.UhrzeitText})" : "";
}

/// <summary>Ein Fund: <paramref name="Schluessel"/> fasst gleiche Ursachen zusammen, die Folge steht im Lauf.</summary>
sealed record Fund(string Schluessel, string Text, int Startzahl, long Minute, int Schritt);

/// <summary>Was ein Lauf ergab.</summary>
/// <param name="Gewirkt">Die Stellen der Schritte, die ausgeführt (nicht abgelehnt) wurden – die übrigen fallen beim Kürzen zuerst weg.</param>
sealed record Dauerlauf(IReadOnlyList<Fund> Funde, IReadOnlyList<Schritt> Schritte, string Pruefsumme, long Minuten, int Laden, string Aufstellung,
    IReadOnlyDictionary<string, (int Ok, int Abgelehnt)> Befehle, IReadOnlySet<int> Gewirkt);

static class Dauertest
{
    static readonly string[] Karten = { "greybox", "greybox", "greybox", "probestadt", "probestadt", "messstadt", "koeln", "" };

    /// <summary>
    /// Die Karten je Faden einmal lesen: An der Vorlage hängen die gemerkten Stellen des Startortloses, der Partieaufbau spielt auf einer Kopie
    /// (wie <see cref="Testdaten.Startkarte"/>) – das spart dem Kürzen je Versuch das meiste.
    /// </summary>
    [ThreadStatic] static Dictionary<string, Stadtkarte>? _karten;

    static Stadtkarte Kartenvorlage(string name)
    {
        _karten ??= new Dictionary<string, Stadtkarte>();
        return _karten.TryGetValue(name, out var k) ? k : _karten[name] = Stadtkarte.AusDatei(Datenpfad.Karte(name));
    }

    /// <summary>Startoptionen aus der Startzahl: Karte, Beruf, Volk, Glaube, KI-Häuser, Schwierigkeit, Winter, Statut, AP, Selbstfahren, Startwahl oder Würfeln um die Startplätze, Entwicklerhilfe.</summary>
    static (Simulation Sim, int Spieler, bool Entwickler, string Text) Aufstellen(int startzahl, IReadOnlyList<string>? karten, int menschen = 1)
    {
        var z = new Random(startzahl);
        T Eins<T>(IReadOnlyList<T> l) => l[z.Next(l.Count)];
        var schnell = z.Next(3) == 0;
        var daten = Wirtschaftsdaten.AusJson(schnell ? SchnelleWelt.Value : Testdaten.WirtschaftJson);
        var name = Eins(karten ?? Karten);
        var karte = name == "" ? null : Kartenvorlage(name);
        var beruf = Eins(daten.Berufe.Keys.OrderBy(x => x, StringComparer.Ordinal).ToList());
        var volk = Eins(new[] { Volk.Mensch, Volk.Zwerg, Volk.Elb, Volk.Halbling });
        var rivalen = Math.Min(z.Next(1, 6), Partiebesetzung.HoechstensKi(karte, Aufstellungsart.Gelost, daten));
        var entwickler = schnell || z.Next(2) == 0;
        var einstellungen = Partieeinstellungen.Standard with
        {
            Zufallsstartwert = startzahl, Schwierigkeit = Eins(Enum.GetValues<Schwierigkeit>()), HaerteDerZeit = Eins(Enum.GetValues<HaerteDerZeit>()),
            StartStatut = Eins(Enum.GetValues<Fronstatut>()), AktionspunkteProRunde = Eins(new[] { 1, 4, 12, 12 }), KarrenSelbstFahren = z.Next(2) == 0,
            Siegbedingung = z.Next(10) == 0 ? Siegbedingung.Endjahr : Siegbedingung.Endlos, Endjahr = 1402,
        };
        var neu = new NeuePartie(Startvermoegen: Eins(new double?[] { null, 3_000, 20_000, 200_000 }), Rivale: Eins(Enum.GetValues<KiCharakter>()), Volk: volk,
            Geschlecht: Eins(Enum.GetValues<Geschlecht>()), Beruf: beruf, Rivalen: rivalen, KiStaerke: Eins(Enum.GetValues<KiStaerke>()), Startwahl: z.Next(4) == 0, ZugWurf: z.Next(5),
            Wuerfeln: startzahl % 5 == 0); // ohne eigenen Wurf: Die übrigen Startzahlen stellen dieselbe Partie auf wie vor dem Würfeln
        var (sim, spieler) = Partieaufbau.Erstellen(einstellungen, daten, neu, karte: karte);
        sim.EntwicklerErlaubt = entwickler;
        ZuMenschen(sim, menschen - 1);
        return (sim, sim.Wirtschaft!.Konten.ToList().IndexOf(spieler), entwickler,
            $"Karte {(name == "" ? "keine" : name)}, {beruf}, {volk}, {rivalen} KI-Häuser, {einstellungen.Schwierigkeit}, {einstellungen.StartStatut}, {einstellungen.AktionspunkteProRunde} AP" +
            $"{(einstellungen.KarrenSelbstFahren ? ", selbst fahren" : "")}{(neu.Wuerfeln ? ", Würfeln" : neu.Startwahl ? ", Startwahl" : "")}{(entwickler ? ", Entwicklerhilfe" : "")}{(schnell ? ", schnelle Welt" : "")}");
    }

    /// <summary>
    /// Macht aus den ersten <paramref name="anzahl"/> KI-Häusern Häuser von Menschen (älter als <see cref="NeuePartie.Menschen"/>; so bleiben die Partien der Startzahlen dieselben): Ohne
    /// Rivale entscheidet niemand mehr für sie, sie bekommen Fragen und stimmen selbst. So liegt es auch im Spielstand.
    /// </summary>
    internal static void ZuMenschen(Simulation sim, int anzahl)
    {
        if (anzahl <= 0) return;
        if (sim.Wirtschaft!.Startreihenfolge is { } reihe) { reihe.ZuMenschen(anzahl); return; } // die KI ist noch nicht angemeldet
        var rivalen = (List<Reichsgilde.Core.Ki.KiRivale>)typeof(Stadtwirtschaft).GetField("_rivalen", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(sim.Wirtschaft)!;
        rivalen.RemoveRange(0, Math.Min(anzahl, rivalen.Count));
    }

    /// <summary>Erlaubt die Partie zu dieser Startzahl die Entwicklerhilfe? (für den Test des Kürzens)</summary>
    public static bool MitEntwicklerhilfe(int startzahl, IReadOnlyList<string> karten) => Aufstellen(startzahl, karten).Entwickler;

    /// <summary>
    /// Die echten Daten, in denen selten Erreichbares schneller kommt: Schiffshandel an (er ruht in den Daten, die Befehle gibt es), volle
    /// Stadtkasse (Bauvorhaben, Fest), Meistergrade, Gesellenbriefe und Lebensweise mit wenig Erfahrung (Ausbau, Vorarbeiter, Diebesgilde, Knoten).
    /// </summary>
    static readonly Lazy<string> SchnelleWelt = new(() =>
    {
        var d = System.Text.Json.Nodes.JsonNode.Parse(Testdaten.WirtschaftJson)!;
        d["schiffshandel"]!["aktiv"] = true;
        d["politik"]!["kasse"]!["startbestand"] = 60_000;
        d["politik"]!["kasse"]!["startJeKarte"]!["koeln"] = 60_000;
        foreach (var (p, i) in d["meistergrade"]!["pruefungen"]!.AsArray().Select((p, i) => (p!, i))) (p["erfahrung"], p["gebuehr"]) = (2 + 2 * i, 50);
        d["meistergrade"]!["stufeAbGrad"] = new System.Text.Json.Nodes.JsonArray(1, 2, 3);
        d["personal"]!["erfahrung"] = new System.Text.Json.Nodes.JsonArray(1, 3);
        // Gauner und Gericht: Diebe fordern und entführen ab Stufe 1, jede Tat hat Zeugen, ein Beweis genügt, und fast alles führt in den Kerker
        d["dieb"]!["schutzgeld"]!["abStufe"] = 1;
        d["dieb"]!["entfuehrung"]!["abStufe"] = 1;
        d["gauner"]!["zeugenChance"] = 0.9;
        d["gauner"]!["erpressungMindestBeweise"] = 1;
        d["justiz"]!["spitzelChance"] = 1;
        d["justiz"]!["schuldSchwelle"] = 1;
        foreach (var tat in new[] { "Diebstahl", "Sabotage", "Taschendiebstahl", "Bestechung" }) d["justiz"]!["kerkerFuer"]!.AsArray().Add(tat);
        d["kirche"]!["beichte"]!["chance"] = 1;
        // Der Stadtrichter ist sonst erst nach drei Amtszeiten zu erreichen: hier gleich für jeden Bürger wählbar
        foreach (var amt in d["politik"]!["aemter"]!.AsArray().Where(a => (string)a!["name"]! == "Stadtrichter")) (amt!["stufe"], amt["mindestStand"]) = (1, "Bürger");
        // Lebensweise: Punkte nach wenigen Taten
        var kosten = d["lebensweise"]!["kosten"]!.AsArray();
        for (var i = 0; i < kosten.Count; i++) kosten[i] = 10;
        return d.ToJsonString();
    });

    /// <summary>Wo im Kern eine Ausnahme entstand – die obersten Zeilen aus Reichsgilde.Core.</summary>
    static string Wo(Exception ex) => string.Join(" < ", (ex.StackTrace ?? "").Split('\n').Where(l => l.Contains("Reichsgilde.Core"))
        .Select(l => Regex.Replace(l.Trim(), @"^at |Reichsgilde\.Core\.| in .*/", m => m.Value.StartsWith(" in") ? " @" : "")).Take(4));

    static string OhneZahlen(string t) => Regex.Replace(Regex.Replace(t, @"\[\d+\]|\d+([.,]\d+)?", "#"), "„[^“]*“", "„…“");

    /// <summary>
    /// Spielt eine Partie. <paramref name="folge"/> null: Befehle würfeln; sonst genau diese Schritte (Wiederholen, Kürzen).
    /// Funde halten den Lauf nicht an (nach einem Auseinanderlaufen beginnt die geladene Partie neu aus der ungeladenen) – nur ein Absturz im Tick.
    /// </summary>
    /// <param name="mitLaden">Die zweite Partie mitrechnen (Speichern und Laden, Befehlsbote)?</param>
    /// <param name="bis">Der Schlüssel, bei dem der Lauf sofort endet (Kürzen).</param>
    /// <param name="nurSpielen">Nur ausführen, nichts prüfen (für den Vergleich der Prüfsumme).</param>
    /// <param name="menschen">So viele Häuser von Menschen (höchstens alle).</param>
    public static Dauerlauf Spielen(int startzahl, int jahre, int befehleImJahr, IReadOnlyList<Schritt>? folge = null, bool mitLaden = true, string? bis = null,
        IReadOnlyList<string>? karten = null, long? minuten = null, bool nurSpielen = false, int menschen = 1)
    {
        var funde = new List<Fund>();
        var schritte = new List<Schritt>();
        var zaehler = new SortedDictionary<string, (int Ok, int Abgelehnt)>(StringComparer.Ordinal);
        var gewirkt = new HashSet<int>();
        var laden = 0;
        var fertig = false;
        long t = 0;
        void Melden(string schluessel, string text)
        {
            if (!funde!.Any(f => f.Schluessel == schluessel)) funde!.Add(new Fund(schluessel, text, startzahl, t, schritte!.Count));
            if (schluessel == bis) fertig = true;
        }

        var (partie, spieler, entwickler, aufstellung) = Aufstellen(startzahl, karten, menschen);
        var sim = partie;
        var zufall = new Random(unchecked(startzahl * 7919 + 1)); // Ablauf; die Befehle haben ihren eigenen
        var wuerfel = folge is null ? new Befehlswuerfel(unchecked(startzahl * 104729 + 7), entwickler) : null;
        Simulation? zweite = null;
        // Zeitpunkte der Befehle: in Bündeln (wie ein Spieler, der eine Tafel öffnet), das meiste tagsüber
        long naechstes = 0, naechstesLaden = zufall.Next(100, 1200);
        var stelle = 0;
        var nachspiel = 100;

        Simulation Neuladen(Simulation s, bool zaehlen = true)
        {
            var json = Speicherung.Speichern(s, s.Wirtschaft!.Konten[spieler], DateTime.UnixEpoch);
            var (neu, haus) = Speicherung.Laden(json);
            neu.Takt.IstPausiert = false; // nach dem Laden steht die Zeit – der Tester drückt sofort auf Weiter
            if (haus is null || neu.Wirtschaft!.Konten.ToList().IndexOf(haus) != spieler) Melden("Laden: Spieler nicht wiedergefunden", $"Haus {spieler}");
            if (zaehlen) laden++;
            return neu;
        }

        void Gleich(string wann, bool ganz = false)
        {
            if (zweite is null) return;
            var (a, b) = (Dauertestregeln.Bytes(Dauertestregeln.Stand(sim!, ganz)), Dauertestregeln.Bytes(Dauertestregeln.Stand(zweite, ganz)));
            if (a.AsSpan().SequenceEqual(b)) return;
            var wo = Dauertestregeln.Unterschied(a, b);
            Melden("Laden: " + OhneZahlen(wo.Split(": ")[0]), $"{wann}: {wo} (ungeladen → geladen)");
            zweite = Neuladen(sim!, false); // von hier an wieder gleich
        }

        byte[]? zustand = null; // der Zustand nach dem letzten Schritt (null: unbekannt) – spart nach jedem Befehl einmal Schreiben

        void Regeln(string nach)
        {
            if (nurSpielen) return;
            var stand = Dauertestregeln.Stand(sim, false);
            zustand = Dauertestregeln.Bytes(stand);
            foreach (var (regel, text) in Dauertestregeln.Pruefen(sim, stand, zustand)) Melden("Regel: " + regel, $"{nach}: {text}");
        }

        void Ausfuehren(Schritt s)
        {
            if (s.Befehl is null)
            {
                if (zweite is null) return;
                Gleich("vor dem Speichern", ganz: true);
                try { zweite = Neuladen(zweite); }
                catch (Exception ex) { Melden("Laden stürzt ab: " + OhneZahlen(ex.Message), $"{ex.GetType().Name}: {ex.Message} – {Wo(ex.InnerException ?? ex)}"); return; }
                Gleich("gleich nach dem Laden", ganz: true);
                return;
            }
            var w = sim.Wirtschaft!;
            var art = s.Befehl.GetType().Name;
            if (s.Haus >= w.Konten.Count) return;
            if (s.Verzoegerung > 0) // über die Warteschlange, in beiden Partien
            {
                zustand = null; // ist die Partie zu Ende, wirkt er sofort
                gewirkt.Add(schritte.Count - 1);
                foreach (var x in zweite is null ? new[] { sim } : new[] { sim, zweite })
                {
                    x.Bote.Verzoegerung = s.Verzoegerung;
                    x.Bote.Einreihen(x.Wirtschaft!.Konten[s.Haus], s.Befehl, e => { if (e.Meldung.StartsWith("Fehler im Kern", StringComparison.Ordinal)) Melden("Absturz im Befehl (Bote): " + OhneZahlen(e.Meldung), e.Meldung); });
                    x.Bote.Verzoegerung = 0;
                }
                return;
            }
            if (nurSpielen && zweite is null) { try { w.Ausfuehren(w.Konten[s.Haus], s.Befehl); } catch (Exception) { /* im ersten Lauf gemeldet */ } return; }
            var vorher = zustand ??= Dauertestregeln.Bytes(Dauertestregeln.Stand(sim, false));
            Befehlsergebnis? ergebnis = null;
            try { ergebnis = w.Ausfuehren(w.Konten[s.Haus], s.Befehl); }
            catch (Exception ex) { zustand = null; Melden($"Absturz im Befehl: {art} {ex.GetType().Name} {Wo(ex).Split(" < ")[0]}", $"{art}: {ex.GetType().Name}: {ex.Message} – {Wo(ex)}"); }
            if (ergebnis is not null)
            {
                var (ok, ab) = zaehler.GetValueOrDefault(art);
                zaehler[art] = ergebnis.Erfolg ? (ok + 1, ab) : (ok, ab + 1);
                if (ergebnis.Erfolg) gewirkt.Add(schritte.Count - 1);
                if (string.IsNullOrWhiteSpace(ergebnis.Meldung)) Melden($"Ohne Grund: {art}", $"{art} {(ergebnis.Erfolg ? "ausgeführt" : "abgelehnt")} ohne Meldung");
                if (!ergebnis.Erfolg)
                {
                    var nachher = zustand = Dauertestregeln.Bytes(Dauertestregeln.Stand(sim, false));
                    if (!vorher.AsSpan().SequenceEqual(nachher))
                        Melden($"Abgelehnt, aber geändert: {art}", $"{art} „{ergebnis.Meldung}“ ändert {Dauertestregeln.Unterschied(vorher, nachher)}");
                }
                else
                {
                    Regeln($"nach {art}");
                    if (s.Unfug is { Count: > 0 } unfug)
                        foreach (var feld in unfug.Distinct())
                            Melden($"Angenommen: {art}.{feld}", $"{s} → {ergebnis.Meldung}");
                }
            }
            if (zweite is null) return;
            Befehlsergebnis? zweites = null;
            zweite.Bote.Einreihen(zweite.Wirtschaft!.Konten[s.Haus], s.Befehl, e => zweites = e);
            if (ergebnis is not null && zweites != ergebnis) { Melden($"Laden: anderes Ergebnis {art}", $"„{ergebnis.Meldung}“ → „{zweites?.Meldung}“"); Gleich($"nach {art}"); }
        }

        void Laufen()
        {
            if (mitLaden) zweite = Neuladen(sim, false);
            var ende = minuten ?? jahre * (long)Spielzeit.MinutenProTag;
            for (; t < ende && !fertig; t++)
            {
                if (folge is not null)
                    while (stelle < folge.Count && folge[stelle].Minute <= t && !fertig) { schritte.Add(folge[stelle]); Ausfuehren(folge[stelle++]); }
                else
                {
                    if (t == 0 && entwickler && zufall.Next(3) > 0) // eine reife Lage: Stand, Geld und Ansehen für Ämter, Schiffe und große Häuser
                        foreach (var befehl in new Befehl[] { new EntwicklerStand(5), new EntwicklerGulden(150_000), new EntwicklerAnsehen(120), new EntwicklerAktionspunkte(12) })
                        {
                            schritte.Add(new Schritt(t, spieler, befehl));
                            Ausfuehren(schritte[^1]);
                        }
                    if (t >= naechstesLaden)
                    {
                        naechstesLaden = t + zufall.Next(60, 1400);
                        schritte.Add(new Schritt(t, 0, null));
                        Ausfuehren(schritte[^1]);
                    }
                    if (t >= naechstes)
                    {
                        var buendel = zufall.Next(1, 9);
                        naechstes = t + 1 + zufall.Next(0, Math.Max(1, 2 * 4 * Spielzeit.MinutenProTag / befehleImJahr)) / (sim.Wirtschaft!.Rat.StimmrundeLaeuft ? 3 : 1);
                        for (var i = 0; i < buendel; i++)
                        {
                            var haus = wuerfel!.Absender(sim.Wirtschaft!, spieler);
                            Befehl befehl;
                            IReadOnlyList<string> unfug;
                            try { befehl = wuerfel.Neu(sim.Wirtschaft!, sim.Wirtschaft!.Konten[haus], out unfug); }
                            catch (Exception ex) when (ex is not NotSupportedException) { Melden("Absturz in einer Abfrage: " + Wo(ex).Split(" < ")[0], $"{ex.GetType().Name}: {ex.Message} – {Wo(ex)}"); continue; }
                            schritte.Add(new Schritt(t, haus, befehl, zufall.Next(12) == 0 ? zufall.Next(1, 4) : 0, unfug));
                            Ausfuehren(schritte[^1]);
                            if (gewirkt.Contains(schritte.Count - 1) && zufall.Next(40) == 0) // mitten in der Minute, wie in der Pause: Befehl, speichern, laden, weiter
                            {
                                schritte.Add(new Schritt(t, 0, null));
                                Ausfuehren(schritte[^1]);
                            }
                        }
                    }
                }
                if (fertig) break;
                zustand = null;
                try { sim.Tick(); }
                catch (Exception ex)
                {
                    Melden($"Absturz im Tick: {ex.GetType().Name} {Wo(ex).Split(" < ")[0]}", $"{ex.GetType().Name}: {ex.Message} – {Wo(ex)}");
                    break; // halb gerechnete Minute: ab hier ist nichts mehr zu prüfen
                }
                try { zweite?.Tick(); }
                catch (Exception ex) { Melden($"Absturz im Tick (geladen): {ex.GetType().Name} {Wo(ex).Split(" < ")[0]}", $"{ex.GetType().Name}: {ex.Message} – {Wo(ex)}"); zweite = Neuladen(sim, false); }
                if (sim.IstBeendet && --nachspiel < 0) { t++; break; } // nach dem Ende nur noch kurz: Befehle ohne Zeit
                if ((t + 1) % 60 == 0) { Regeln("im Lauf der Zeit"); Gleich("im Lauf der Zeit"); }
            }
            if (!fertig && funde.All(f => !f.Schluessel.StartsWith("Absturz im Tick", StringComparison.Ordinal))) { Regeln("am Ende"); Gleich("am Ende", ganz: true); }
        }

        try { Laufen(); }
        catch (Exception ex) when (ex is not NotSupportedException) // Speichern oder Laden selbst (Befehle und Ticks sind innen abgefangen)
        {
            Melden($"Speichern/Laden stürzt ab: {ex.GetType().Name} {OhneZahlen(ex.Message)} {Wo(ex.InnerException ?? ex).Split(" < ")[0]}", $"{ex.Message} – {Wo(ex.InnerException ?? ex)}");
            return new Dauerlauf(funde, schritte, "", t, laden, aufstellung, zaehler, gewirkt);
        }
        return new Dauerlauf(funde, schritte, Zustandspruefsumme.Berechnen(sim) ?? "", t, laden, aufstellung, zaehler, gewirkt);
    }

    /// <summary>
    /// Kürzt die Folge eines Funds: erst alles nach dem Fund weg, dann immer kleinere Stücke, solange derselbe Fund bleibt („Delta-Debugging“).
    /// </summary>
    /// <param name="hoechstens">Nach so vielen Versuchen ist Schluss – nicht nach der Uhr, damit eine belastete Maschine dieselbe Folge meldet.</param>
    public static (IReadOnlyList<Schritt> Folge, Fund Fund, int Versuche) Kuerzen(Dauerlauf lauf, Fund fund, int befehleImJahr, IReadOnlyList<string>? karten, int hoechstens, int menschen = 1)
    {
        var folge = lauf.Schritte.Take(fund.Schritt).ToList();
        var mitLaden = fund.Schluessel.Contains("aden", StringComparison.Ordinal); // „Laden: …“, „(geladen)“, „Speichern/Laden …“ – die übrigen brauchen die zweite Partie nicht
        var imTick = fund.Schluessel.StartsWith("Absturz im Tick:", StringComparison.Ordinal); // dafür genügt das bloße Spielen
        var versuche = 0;
        Fund? Probe(IReadOnlyList<Schritt> f)
        {
            versuche++;
            try { return Spielen(fund.Startzahl, 0, befehleImJahr, f, mitLaden, fund.Schluessel, karten, fund.Minute + 61, nurSpielen: imTick, menschen: menschen).Funde.FirstOrDefault(x => x.Schluessel == fund.Schluessel); }
            catch (Exception) { return null; }
        }
        if (Probe(folge) is not { } erster) return (folge, fund, versuche); // nicht wiederholbar – die volle Folge melden
        fund = erster;
        // Abgelehnte Befehle ändern nichts – sie dürfen meist alle auf einmal fehlen (der letzte Schritt ist oft der Auslöser)
        var ohneAbgelehnte = folge.Where((s, i) => s.Befehl is null || lauf.Gewirkt.Contains(i) || i == folge.Count - 1).ToList();
        if (ohneAbgelehnte.Count < folge.Count && Probe(ohneAbgelehnte) is { } ohne) (folge, fund) = (ohneAbgelehnte, ohne);
        for (var stueck = Math.Max(1, folge.Count / 2); ; stueck = Math.Max(1, stueck / 2))
        {
            var weniger = false;
            for (var i = Math.Max(0, folge.Count - stueck); ; i = Math.Max(0, i - stueck))
            {
                if (versuche >= hoechstens) return (folge, fund, versuche);
                var kurz = folge.Where((_, n) => n < i || n >= i + stueck).ToList();
                if (kurz.Count < folge.Count && Probe(kurz) is { } f) { folge = kurz; fund = f; weniger = true; }
                if (i == 0) break;
            }
            if (stueck == 1 && !weniger) return (folge, fund, versuche);
        }
    }

    public static string Bericht(Fund f, string aufstellung, IReadOnlyList<Schritt> folge, int versuche) =>
        $"{f.Schluessel}\n    {f.Text}\n    Startzahl {f.Startzahl}, {f.Minute} Minuten ({aufstellung})\n    Folge ({folge.Count} Schritte nach {versuche} Läufen zum Kürzen):\n" +
        string.Join("\n", (folge.Count > 40 ? folge.TakeLast(40) : folge).Select(s => "      " + s));

    /// <summary>Der lange Lauf (<c>messen dauertest</c>). Rückgabe 1, wenn es Funde gab.</summary>
    public static int Erstellen(string[] args)
    {
        string? Schalter(string name) => args.FirstOrDefault(a => a.StartsWith($"--{name}=", StringComparison.Ordinal))?.Split('=', 2)[1];
        var worte = args.Where(a => !a.StartsWith("--", StringComparison.Ordinal)).ToList();
        var anzahl = worte.Count > 0 ? int.Parse(worte[0]) : 100;
        var jahre = worte.Count > 1 ? int.Parse(worte[1]) : 4;
        var ab = int.Parse(Schalter("ab") ?? "1");
        var befehle = int.Parse(Schalter("befehle") ?? "250");
        var parallel = int.Parse(Schalter("parallel") ?? Environment.ProcessorCount.ToString());
        var schluss = TimeSpan.FromMinutes(double.Parse(Schalter("minuten") ?? "30", System.Globalization.CultureInfo.InvariantCulture));
        var karten = Schalter("karten")?.Split(',');
        var menschen = int.Parse(Schalter("menschen") ?? "1");
        var kuerzen = !args.Contains("--ohne-kuerzen");

        var uhr = Stopwatch.StartNew();
        var laeufe = new ConcurrentBag<(int Startzahl, Dauerlauf Lauf)>();
        var gefunden = new ConcurrentDictionary<string, (Dauerlauf Lauf, Fund Fund)>();
        var haeufig = new ConcurrentDictionary<string, int>();
        var naechste = ab - 1;
        Task.WaitAll(Enumerable.Range(0, parallel).Select(_ => Task.Factory.StartNew(() =>
        {
            while (uhr.Elapsed < schluss && Interlocked.Increment(ref naechste) is var n && n < ab + anzahl)
            {
                Dauerlauf lauf;
                try
                {
                    lauf = Spielen(n, jahre, befehle, karten: karten, menschen: menschen);
                    // dieselbe Folge noch einmal, ohne die zweite Partie: dieselbe Prüfsumme
                    var noch = Spielen(n, jahre, befehle, lauf.Schritte, mitLaden: false, karten: karten, nurSpielen: true, menschen: menschen);
                    if (lauf.Pruefsumme != "" && noch.Pruefsumme != lauf.Pruefsumme) lauf = lauf with { Funde = lauf.Funde.Append(new Fund("Nicht wiederholbar", $"{lauf.Pruefsumme[..12]} → {noch.Pruefsumme[..12]}", n, lauf.Minuten, lauf.Schritte.Count)).ToList() };
                }
                catch (Exception ex) { lauf = new Dauerlauf(new[] { new Fund($"Außerhalb der Schritte: {ex.GetType().Name} {OhneZahlen(ex.Message)}", ex.ToString(), n, 0, 0) }, Array.Empty<Schritt>(), "", 0, 0, "", new Dictionary<string, (int, int)>(), new HashSet<int>()); }
                laeufe.Add((n, lauf));
                foreach (var f in lauf.Funde)
                {
                    haeufig.AddOrUpdate(f.Schluessel, 1, (_, x) => x + 1);
                    if (gefunden.TryAdd(f.Schluessel, (lauf, f))) Console.WriteLine($"[{uhr.Elapsed:hh\\:mm\\:ss}] Startzahl {n}: {f.Schluessel} – {(f.Text.Length > 300 ? f.Text[..300] : f.Text)}");
                }
            }
        }, TaskCreationOptions.LongRunning)).ToArray());

        Console.WriteLine();
        Parallel.ForEach(gefunden.OrderBy(x => x.Key, StringComparer.Ordinal), new ParallelOptions { MaxDegreeOfParallelism = parallel }, x =>
        {
            var (folge, fund, versuche) = kuerzen && x.Value.Fund.Schritt > 0 ? Kuerzen(x.Value.Lauf, x.Value.Fund, befehle, karten, hoechstens: 400, menschen: menschen) : (x.Value.Lauf.Schritte.Take(x.Value.Fund.Schritt).ToList(), x.Value.Fund, 0);
            var text = $"FUND in {haeufig[x.Key]} Partien: {Bericht(fund, x.Value.Lauf.Aufstellung, folge, versuche)}\n";
            lock (haeufig) Console.WriteLine(text);
        });

        var alle = laeufe.Select(l => l.Lauf).ToList();
        Console.WriteLine($"Dauertest: {alle.Count} Startzahlen ab {ab}, {alle.Sum(l => l.Minuten) / (double)Spielzeit.MinutenProTag:0} Spieljahre, {alle.Sum(l => l.Schritte.Count(s => s.Befehl is not null))} Befehle, " +
                          $"{alle.Sum(l => l.Laden)} × gespeichert und geladen, {gefunden.Count} verschiedene Funde, {uhr.Elapsed:hh\\:mm\\:ss}.");
        var summe = Befehlswuerfel.Arten.Select(a => (a.Name, Ok: alle.Sum(l => l.Befehle.GetValueOrDefault(a.Name).Ok), Ab: alle.Sum(l => l.Befehle.GetValueOrDefault(a.Name).Abgelehnt))).ToList();
        Console.WriteLine("Je Befehlsart ausgeführt/abgelehnt: " + string.Join(", ", summe.Select(s => $"{s.Name} {s.Ok}/{s.Ab}")));
        Console.WriteLine("Nie ausgeführt: " + string.Join(", ", summe.Where(s => s.Ok == 0).Select(s => s.Name)));
        return gefunden.IsEmpty ? 0 : 1;
    }
}
