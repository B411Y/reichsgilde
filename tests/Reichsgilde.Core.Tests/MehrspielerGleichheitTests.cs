using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Mehrspieler;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Politik;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

/// <summary>
/// Wodurch zwei Rechner im Gleichschritt auseinanderlaufen könnten (Prüfung vom 23.12.2026, docs/entwuerfe/mehrspieler-gleichheit-2312.md):
/// was auf jedem Rechner anders ist – offene Tafeln, Ländereinstellung, Zeitpunkt des Speicherns –, darf den Zustand nicht ändern.
/// </summary>
static class MehrspielerGleichheitTests
{
    static (Simulation Sim, Konto Spieler) Neu(int startwert, Siegbedingung sieg = Siegbedingung.Endlos) => Partieaufbau.Erstellen(
        Partieeinstellungen.Standard with { Zufallsstartwert = startwert, Siegbedingung = sieg, Endjahr = 1401 },
        Wirtschaftsdaten.AusJson(Testdaten.WirtschaftJson), new NeuePartie(Rivalen: 3), karte: Stadtkarte.AusDatei(Datenpfad.Karte("greybox")));

    static void Gleich(Simulation a, Simulation b, string wann)
    {
        var (x, y) = (Dauertestregeln.Bytes(Dauertestregeln.Stand(a, false)), Dauertestregeln.Bytes(Dauertestregeln.Stand(b, false)));
        if (!x.AsSpan().SequenceEqual(y)) throw new Exception($"{wann} ({a.Zeit.Jahr}, {a.Zeit.UhrzeitText}): {Dauertestregeln.Unterschied(x, y)}");
    }

    static T MitKultur<T>(string kultur, Func<T> lauf)
    {
        var (vorher, vorherUi) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(kultur);
            return lauf();
        }
        finally { (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (vorher, vorherUi); }
    }

    static readonly Regex Kulturvergleich = new(@"\.(StartsWith|EndsWith)(\((?!')|\s*[,)])|\.To(Upper|Lower)\(|\bstring\.Compare\(", RegexOptions.CultureInvariant);

    static bool HaengtAnKultur(string zeile) =>
        Kulturvergleich.IsMatch(zeile.Split("//")[0]) && !zeile.Contains("StringComparison.Ordinal", StringComparison.Ordinal);

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Mehrspieler: Wirft ein Zuhörer der Oberfläche mitten in der Minute, rechnet der Kern sie zu Ende – und der Fehler kommt danach", () =>
        {
            var (a, _) = Neu(5);
            var (b, _) = Neu(5);
            var gemeldet = 0;
            b.Wirtschaft!.Gemeldet += _ => { if (++gemeldet % 3 == 0) throw new InvalidOperationException("Tafel kaputt"); };
            b.JahrBeendet += _ => throw new InvalidOperationException("Bericht kaputt");
            var fehler = 0;
            for (var i = 0; i < 1300; i++)
            {
                a.Tick();
                try { b.Tick(); }
                catch (ZuhoererAusnahme ex) when (ex.Fehler.All(e => e.Message is "Tafel kaputt" or "Bericht kaputt")) { fehler++; }
                Pruefe.Gleich(a.Zeit.VergangeneMinuten, b.Zeit.VergangeneMinuten, "Uhr");
                if (i % 60 == 0 || i is >= 1138 and < 1142) Gleich(a, b, "mit und ohne Fehler der Oberfläche");
            }
            Pruefe.Wahr(fehler > 3, $"nur {fehler} Fehler kamen an – sonst prüft der Test nichts");
            Gleich(a, b, "am Ende");
        }),

        ("Mehrspieler: Fehler der Zuhörer kommen als eigener Typ, alle und mit dem Original; mehrere Minuten in einem Bild laufen trotzdem zu Ende", () =>
        {
            var (sim, _) = Neu(5);
            var erste = new InvalidOperationException("Leiste kaputt");
            sim.PhaseBegonnen += _ => throw erste;
            sim.PhaseBegonnen += _ => throw new FormatException("Klang kaputt");
            ZuhoererAusnahme? kam = null;
            for (var i = 0; i < Spielzeit.MinutenProTag && kam is null; i++)
                try { sim.Tick(); } catch (ZuhoererAusnahme ex) { kam = ex; }
            Pruefe.Wahr(kam is not null && ReferenceEquals(erste, kam.InnerException), "das Original steckt darin");
            Pruefe.Gleich("Leiste kaputt|Klang kaputt", string.Join("|", kam!.Fehler.Select(f => f.Message)));
            // ein Bild mit mehreren Minuten: Die Uhr läuft wie ohne Fehler, die Fehler kommen danach zusammen
            var (ohne, _) = Neu(5);
            var (mit, _) = Neu(5);
            mit.PhaseBegonnen += _ => throw erste;
            mit.Wirtschaft!.Gemeldet += _ => throw erste;
            ohne.Takt.RundenDauerSekunden = mit.Takt.RundenDauerSekunden = 60;
            var (bilder, meisteMinuten) = (0, 0L);
            for (var bild = 0; bild < 200; bild++)
            {
                var vorher = mit.Zeit.VergangeneMinuten;
                ohne.Aktualisieren(0.25);
                try { mit.Aktualisieren(0.25); } catch (ZuhoererAusnahme) { bilder++; }
                Pruefe.Gleich(ohne.Zeit.VergangeneMinuten, mit.Zeit.VergangeneMinuten, $"Uhr nach Bild {bild + 1}");
                meisteMinuten = Math.Max(meisteMinuten, mit.Zeit.VergangeneMinuten - vorher);
            }
            Pruefe.Wahr(bilder > 3 && meisteMinuten > 1, $"{bilder} Bilder mit Fehlern, höchstens {meisteMinuten} Minuten je Bild – sonst prüft der Test nichts");
        }),

        ("Mehrspieler: Ein Fehler im Kern selbst gilt nicht als Fehler der Oberfläche", () =>
        {
            // Der Kern hört seinen eigenen Ereignissen nicht zu: Was nach einem Ereignis geschehen muss, ruft er direkt auf, sonst verschwände
            // ein Kernfehler darin als Fehler der Oberfläche.
            var ordner = Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, "..", "..", "src", "Reichsgilde.Core");
            var texte = Directory.GetFiles(ordner, "*.cs", SearchOption.AllDirectories)
                .Where(d => !d.Split(Path.DirectorySeparatorChar).Any(t => t is "obj" or "bin")).ToDictionary(d => d, File.ReadAllText);
            var gerufen = texte.Values.SelectMany(t => Regex.Matches(t, @"Zuhoerer\.Rufen\((\w+)").Select(m => m.Groups[1].Value)).Distinct().Where(n => n != "rueckruf").ToList();
            Pruefe.Wahr(gerufen.Count > 15, $"nur {gerufen.Count} Ereignisse gefunden");
            foreach (var (datei, text) in texte)
                foreach (Match m in Regex.Matches(text, $@"(?<=\.|^\s*)({string.Join("|", gerufen)}) \+= [A-Za-z_(]", RegexOptions.Multiline))
                    if (!Regex.IsMatch(m.Value, @"Brandschaden")) Pruefe.Wahr(false, $"{Path.GetFileName(datei)}: Der Kern hört selbst auf {m.Value}…");
        }),

        ("Mehrspieler: Zum Jahreswechsel gespeichert (Ereignis JahrBeendet), endet die geladene Partie wie das Original – auch am Endjahr", () =>
        {
            foreach (var sieg in new[] { Siegbedingung.Endlos, Siegbedingung.Endjahr })
            {
                var (a, spieler) = Neu(7, sieg);
                string? json = null;
                a.JahrBeendet += _ => json ??= Speicherung.Speichern(a, spieler, DateTime.UnixEpoch);
                while (json is null) a.Tick();
                var (b, _) = Speicherung.Laden(json);
                Pruefe.Gleich(sieg == Siegbedingung.Endjahr, a.IstBeendet, "Original beendet");
                Gleich(a, b, $"{sieg}: gleich nach dem Laden");
                for (var i = 0; i < 120; i++) { a.Tick(); b.Tick(); }
                Gleich(a, b, $"{sieg}: zwei Stunden später");
            }
        }),

        ("Mehrspieler: Der Name einer neuen Werkstatt hängt nicht an der Ländereinstellung (tschechisch ist „ch“ ein Buchstabe)", () =>
        {
            var strassen = new[] { "Am Bischof", "Erzbischof", "Ostgasse", "Weg zur Mühle", "Ringgasse", "Dorfbach" };
            string Namen() => string.Join(", ", strassen.Select(Bauwesen.Lagebezeichnung));
            var deutsch = MitKultur("de-DE", Namen);
            foreach (var kultur in new[] { "", "cs-CZ", "tr-TR", "hu-HU", "da-DK", "sv-SE", "fa-IR" })
                Pruefe.Gleich(deutsch, MitKultur(kultur, Namen), kultur);
        }),

        ("Mehrspieler: Der Kern vergleicht Texte nur nach Zeichenwerten – kein StartsWith, EndsWith, ToUpper, ToLower oder Compare nach der Ländereinstellung", () =>
        {
            var ordner = Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, "..", "..", "src", "Reichsgilde.Core");
            var dateien = Directory.GetFiles(ordner, "*.cs", SearchOption.AllDirectories)
                .Where(d => !d.Split(Path.DirectorySeparatorChar).Any(t => t is "obj" or "bin")).ToList();
            Pruefe.Wahr(dateien.Count > 100, "Quelltext des Kerns nicht gefunden");
            var funde = new List<string>();
            foreach (var datei in dateien)
                foreach (var (zeile, nr) in File.ReadAllLines(datei).Select((z, i) => (z, i + 1)))
                    if (HaengtAnKultur(zeile)) funde.Add($"{Path.GetFileName(datei)}:{nr} {zeile.Trim()}");
            Pruefe.Gleich("", string.Join("\n", funde), "Vergleich ohne StringComparison.Ordinal");
            // Gegenprobe: Das Muster erkennt die Fälle, auch als Methodengruppe, und lässt die erlaubten durch
            foreach (var schlecht in new[] { "if (x.StartsWith(\"weg \"))", "liste.Any(klein.EndsWith)", "a.ToUpper()", "string.Compare(a, b)" }) Pruefe.Wahr(HaengtAnKultur(schlecht), schlecht);
            foreach (var gut in new[] { "x.StartsWith(\"weg \", StringComparison.Ordinal)", "x.EndsWith('a')", "x.ToUpperInvariant()", "// x.ToUpper() im Kommentar" }) Pruefe.Wahr(!HaengtAnKultur(gut), gut);
        }),

        ("Mehrspieler: Ein wartender Befehl ändert sich nicht mehr, wenn die Tafel ihre Mengenliste weiter benutzt", () =>
        {
            var (hier, spieler) = Neu(5);
            var (dort, _) = Neu(5);
            for (var i = 0; i < 300; i++) { hier.Tick(); dort.Tick(); } // 9 Uhr: der Markt ist offen
            hier.Bote.Verzoegerung = 2;
            var werkstatt = hier.Wirtschaft!.Betriebe.First(b => b.Konto == spieler);
            var kauf = new Dictionary<string, int> { [werkstatt.Zutaten.Keys.First()] = 2 };
            Befehlsergebnis? ergebnis = null;
            hier.Bote.Einreihen(spieler, new Handelsauftrag(werkstatt.Name, 0, new Dictionary<string, int>(), kauf), e => ergebnis = e);
            dort.Bote.Empfangen(JsonSerializer.Deserialize<EingereihterBefehl>(JsonSerializer.Serialize(hier.Bote.Warteschlange[0], Speicherung.Optionen), Speicherung.Optionen)!); // der andere Rechner
            kauf[kauf.Keys.First()] = 5; // der Spieler klickt weiter
            for (var i = 0; i < 200; i++) { hier.Tick(); dort.Tick(); }
            Pruefe.Wahr(ergebnis is { Erfolg: true }, ergebnis?.Meldung ?? "nie ausgeführt");
            Gleich(hier, dort, "beide Rechner");
        }),

        ("Mehrspieler: Abfragen ändern nichts – mit tausend Fragen der Oberfläche dazwischen läuft die Partie gleich weiter", () =>
        {
            var (ohne, _) = Neu(2);
            var (mit, _) = Neu(2);
            var abfrager = new Abfrager(mit.Wirtschaft!, 2);
            for (var i = 0; i < 1200; i++)
            {
                if (i % 190 == 0) // auch vor der ersten Minute: Zwischenspeicher, die eine Abfrage zuerst füllt
                {
                    abfrager.AllesFragen();
                    Gleich(ohne, mit, $"gleich nach den Abfragen ({abfrager.Gefragt.Count} verschiedene)");
                }
                ohne.Tick();
                mit.Tick();
            }
            Gleich(ohne, mit, "am Ende");
            Pruefe.Wahr(abfrager.Gefragt.Count > 800, $"nur {abfrager.Gefragt.Count} verschiedene Abfragen");
        }),

        ("Mehrspieler: Zufällige Befehle ergeben unter jeder Ländereinstellung dieselbe Partie, auch gespeichert und geladen", () =>
        {
            var karten = new[] { "greybox" };
            var lauf = Dauertest.Spielen(7, 1, 250, mitLaden: false, karten: karten, menschen: 2);
            foreach (var kultur in new[] { "de-DE", "tr-TR", "sv-SE", "fa-IR" }) // i ohne Punkt, anderes Minuszeichen
            {
                var andere = MitKultur(kultur, () => Dauertest.Spielen(7, 1, 250, lauf.Schritte, mitLaden: kultur == "tr-TR", karten: karten, nurSpielen: kultur != "tr-TR", menschen: 2));
                Pruefe.Gleich(lauf.Pruefsumme, andere.Pruefsumme, kultur);
                Pruefe.Gleich("", string.Join("; ", andere.Funde.Select(f => f.Text)), kultur);
            }
        }),

        ("Mehrspieler: Das Kassenbuch der Stadt hat nach dem Laden bitgenau dieselben Summen, egal in welcher Reihenfolge gebucht wurde", () =>
        {
            var z = new Random(3); // nur für die Beträge des Tests
            for (var fall = 0; fall < 100; fall++)
            {
                var buch = new Kassenbuch(1400, 5);
                foreach (var p in Enum.GetValues<Kassenposten>().OrderBy(_ => z.Next())) buch.Buchen(p, z.NextDouble() * 900);
                var geladen = Kassenbuch.Laden(buch.Sichern(5), 5);
                Pruefe.Gleich(buch.Einnahmen, geladen.Einnahmen, $"Einnahmen (Fall {fall})");
                Pruefe.Gleich(buch.Ausgaben, geladen.Ausgaben, $"Ausgaben (Fall {fall})");
            }
        }),
    };
}

/// <summary>
/// Stellt der Wirtschaft (und ihren Teilen, einigen Häusern, Betrieben, Karren und einem KI-Haus) per Reflexion alle öffentlichen Fragen, deren
/// Angaben sich füllen lassen – wie eine Oberfläche, die alle Tafeln offen hat. Eine neue Abfrage ist von selbst dabei.
/// </summary>
sealed class Abfrager
{
    /// <summary>Öffentlich, aber keine Abfragen: Sie bauen eine Partie auf oder handeln (die Oberfläche ruft sie nicht).</summary>
    static readonly HashSet<string> KeineAbfrage = new(StringComparer.Ordinal) { "Ausfuehren", "KontoEroeffnen", "BetriebEroeffnen", "KiAnmelden", "KarrenKaufen", "Gruenden" };

    readonly Stadtwirtschaft _w;
    readonly Random _z;

    /// <summary>„Klasse.Methode“ jeder Abfrage, die gestellt wurde.</summary>
    public HashSet<string> Gefragt { get; } = new(StringComparer.Ordinal);

    public Abfrager(Stadtwirtschaft w, int startwert) => (_w, _z) = (w, new Random(startwert));

    T Eins<T>(IReadOnlyList<T> liste) => liste[_z.Next(liste.Count)];

    public void AllesFragen()
    {
        var ziele = new List<object> { _w };
        ziele.AddRange(typeof(Stadtwirtschaft).GetProperties()
            .Where(p => p.GetIndexParameters().Length == 0 && p.PropertyType.IsClass && p.PropertyType.Assembly == typeof(Stadtwirtschaft).Assembly && p.PropertyType != typeof(Wirtschaftsdaten))
            .Select(p => p.GetValue(_w)).OfType<object>().Where(o => o != _w));
        ziele.AddRange(_w.Konten.Take(2));
        ziele.Add(Eins(_w.Betriebe));
        ziele.AddRange(_w.Betriebe.Where(b => b.Karren.Count > 0).Take(2).Select(b => b.Karren[0]));
        ziele.AddRange(_w.Rivalen.Take(1));
        foreach (var ziel in ziele)
            foreach (var m in ziel.GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                if (m.ReturnType == typeof(void) || m.IsGenericMethod || KeineAbfrage.Contains(m.Name)) continue; // ohne Ergebnis: setzt etwas (set_, add_ …)
                for (var i = 0; i < (m.GetParameters().Length == 0 ? 1 : 3) && Angaben(m) is { } angaben; i++)
                    try
                    {
                        Gefragt.Add($"{ziel.GetType().Name}.{m.Name}");
                        if (m.Invoke(ziel, angaben) is System.Collections.IEnumerable liste and not string)
                            foreach (var _ in liste) { } // verzögerte Listen wirklich rechnen
                    }
                    catch (TargetInvocationException) { /* unpassende Angaben (ein Beruf als Ware) – hier zählt nur, dass sich nichts ändert */ }
            }
    }

    object?[]? Angaben(MethodInfo m)
    {
        var parameter = m.GetParameters();
        var werte = new object?[parameter.Length];
        for (var i = 0; i < parameter.Length; i++)
        {
            if (parameter[i].IsOut) continue;
            werte[i] = Wert(Nullable.GetUnderlyingType(parameter[i].ParameterType) ?? parameter[i].ParameterType, parameter[i].Name!);
            if (werte[i] is not null) continue;
            if (!parameter[i].HasDefaultValue) return null;
            werte[i] = parameter[i].DefaultValue;
        }
        return werte;
    }

    object? Wert(Type t, string name)
    {
        if (t == typeof(Konto)) return Eins(_w.Konten);
        if (t == typeof(Betrieb)) return Eins(_w.Betriebe);
        if (t == typeof(Karren)) return Eins(_w.Betriebe.SelectMany(b => b.Karren).ToList());
        if (t == typeof(Reichsgilde.Core.Zeit.Spielzeit)) return _w.Uhr;
        if (t == typeof(int)) return name.Contains("jahr", StringComparison.OrdinalIgnoreCase) ? _w.Uhr.Jahr + _z.Next(3) : _z.Next(5);
        if (t == typeof(long)) return _w.Uhr.VergangeneMinuten + _z.Next(200);
        if (t == typeof(double)) return _z.NextDouble() * 60;
        if (t == typeof(bool)) return _z.Next(2) == 0;
        if (t.IsEnum) return Enum.GetValues(t).GetValue(_z.Next(Enum.GetValues(t).Length));
        if (t == typeof(string))
            return Eins(new[] { Eins(_w.Daten.Waren.Keys.ToList()), Eins(_w.Daten.Berufe.Keys.ToList()), Eins(_w.Betriebe).Name, Eins(_w.Konten).Inhaber,
                Eins(_w.Daten.Logistik.Karren.Keys.ToList()), Eins(_w.Daten.Arbeitskraefte.Keys.ToList()) });
        if (t == typeof(Reichsgilde.Core.Dynastie.Familie)) return _w.Familien.Von(Eins(_w.Konten));
        if (t == typeof(Reichsgilde.Core.Dynastie.Person)) return _w.Familien.Von(Eins(_w.Konten))?.Oberhaupt;
        if (t == typeof(Amt)) return Eins(_w.Rat.Aemter);
        if (t == typeof(Ratsherr)) return Eins(_w.Rat.Ratsherren);
        return t == typeof(Befehl) ? new StandErwerben() : null;
    }
}
