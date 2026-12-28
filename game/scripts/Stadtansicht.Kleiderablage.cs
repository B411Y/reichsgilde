using System.Diagnostics;
using System.IO;
using System.Text.Json;
using Godot;
using Reichsgilde.Core.Dynastie;

namespace Reichsgilde;

/// <summary>
/// Die fertige Stadtkleidung auf der Platte (Teil der <c>partial class Stadtansicht</c>): <c>user://kleider_vat/</c>, je Körper, Gang, Hinkseite und
/// Barett eine Datei (Form: KleiderAblage.cs). Gelesen und geschrieben wird auf dem Hauptfaden in Stücken, geschrieben erst im laufenden Spiel.
/// <c>--probecache=0</c> schaltet auch sie ab, <c>--probecachetest=1</c> prüft sie.
/// </summary>
public partial class Stadtansicht
{
    private static string KleiderOrdner => ProjectSettings.GlobalizePath("user://kleider_vat");
    private static string KleiderPfad(Satzwahl w) => System.IO.Path.Combine(KleiderOrdner, KleiderAblage.Dateiname(w.Koerper.Datei, w.Nummer, w.Barett));

    /// <summary>Prüfsummen der Quelldateien, einmal je Datei und Programmlauf. Null: vorhanden, aber nicht lesbar.</summary>
    private static readonly Dictionary<string, string?> _dateisummen = new();

    private readonly Queue<Kleiderauftrag> _ablegen = new(), _kleiderdateien = new();

    /// <summary>
    /// Der Schlüssel aus dem Inhalt aller Dateien, aus denen der Satz entsteht. Größe und Datum genügen nicht: Im exportierten Spiel liegen sie im PCK ohne
    /// eigenes Datum, und die <c>.import</c>-Datei bleibt gleich, wenn sich nur das Modell ändert. Darum zählt die importierte Szene selbst. Null, wenn das
    /// Körpermodell fehlt oder eine vorhandene Quelle sich nicht ganz lesen lässt; dann entsteht der Satz ohne Ablage.
    /// </summary>
    private static IEnumerable<string> KleidungSchluessel(Satzwahl w, Ergebnis<string?> aus)
    {
        var (koerper, mass, gang) = (w.Koerper.Datei, KleidmassFuer(w.Koerper.Datei), PassantenGang.Profil(w.Art, w.Gang));
        var modell = Importiert($"res://assets/modelle/figuren/koerper/{koerper}.glb");
        var kleid = Importiert(KleiderDatei.Pfad(koerper));
        var schnitt = mass.Kopfschnitt is { } kopf ? w.Barett && !FigurenLod.Gewand(w.Art)!.Lang ? kopf + "_barett" : kopf : null;
        var dateien = new List<string>
        {
            modell, kleid, $"res://daten/kleidmass_{koerper}.json", $"res://daten/kragen_{koerper}.json",
            Importiert(Handansatz.Netzdatei), Handansatz.Werte, // die Hand gehört zu jedem Körper
            $"res://daten/oberteil_{koerper}.res", $"res://daten/hals_{koerper}.res",
        };
        if (schnitt is not null) dateien.AddRange([$"res://daten/schnitt_{schnitt}.json", "res://daten/" + KleiderKopfbindung.Datei(schnitt)]);
        foreach (var datei in dateien.Where(d => !_dateisummen.ContainsKey(d)))
        {
            using var quelle = Godot.FileAccess.Open(datei, Godot.FileAccess.ModeFlags.Read);
            var summe = new Ergebnis<string?>();
            if (quelle is not null)
                foreach (var schritt in KleiderAblage.Quellsumme((long)quelle.GetLength(), n => quelle.GetBuffer(n), summe)) yield return schritt;
            else if (datei != modell && !Godot.FileAccess.FileExists(datei) && !ResourceLoader.Exists(datei == kleid ? KleiderDatei.Pfad(koerper) : datei)) summe.Wert = "fehlt";
            if (summe.Wert is null) GD.Print($"[einkleiden] {datei} ist nicht lesbar, {koerper} wird nicht abgelegt");
            _dateisummen[datei] = summe.Wert;
        }
        aus.Wert = dateien.Any(d => _dateisummen[d] is null) ? null : KleiderAblage.Schluessel(dateien.Select(d => _dateisummen[d]!).Append(
            JsonSerializer.Serialize(new { w.Art, w.Gang, Hinkt = w.Nummer / 3, w.Barett, Clip = w.Koerper.Gang, Gewand = FigurenLod.Gewand(w.Art), Profil = gang, Hinken = Hinkgang.Aus(gang) })));

        static string Importiert(string glb)
        {
            using var import = new ConfigFile();
            return import.Load(glb + ".import") == Error.Ok ? import.GetValue("remap", "path", glb).AsString() : glb;
        }
    }

    /// <summary>Die Blöcke eines abgelegten Satzes, oder null. Ohne Datei fällt auch der Schlüssel weg, der erste Start lädt dadurch nicht länger.</summary>
    private static IEnumerable<string> KleidungLesen(Satzwahl w, Ergebnis<byte[][]?> aus)
    {
        var pfad = KleiderPfad(w);
        if (!ProbeCacheAn || !File.Exists(pfad)) yield break;
        var schluessel = new Ergebnis<string?>();
        foreach (var schritt in KleidungSchluessel(w, schluessel)) yield return schritt;
        if (schluessel.Wert is null) yield break;
        using var leser = new KleiderAblageLeser(pfad, schluessel.Wert);
        while (leser.Schritt()) yield return "Lesen";
        aus.Wert = leser.Bloecke;
        if (leser.Grund is { } grund) GD.Print($"[einkleiden] {w}: Ablage gilt nicht ({grund}), wird neu gerechnet");
    }

    private void KleidungVormerken(Satzwahl w, byte[][] bloecke)
    {
        var auftrag = new Kleiderauftrag { Name = w.ToString(), Herkunft = "abgelegt" };
        auftrag.Lauf = KleidungAblegen(w, bloecke, auftrag).GetEnumerator();
        _ablegen.Enqueue(auftrag);
    }

    private void Vormerken(string name, string herkunft, IEnumerable<string> schritte) =>
        _ablegen.Enqueue(new Kleiderauftrag { Name = name, Herkunft = herkunft, Lauf = schritte.GetEnumerator() });

    private static IEnumerable<string> KleidungAblegen(Satzwahl w, byte[][] bloecke, Kleiderauftrag auftrag)
    {
        // Eine Zeile je Satz: Die Schlusszeile des Auftrags sagt selbst, ob und warum nichts auf der Platte liegt
        void Nicht(string grund) => (auftrag.Herkunft, auftrag.Name) = ("nicht abgelegt", $"{w} ({grund})");
        var schluessel = new Ergebnis<string?>();
        foreach (var schritt in KleidungSchluessel(w, schluessel)) yield return schritt;
        if (schluessel.Wert is null)
        {
            Nicht("eine Quelldatei ist nicht lesbar");
            yield break;
        }
        using var schreiber = new KleiderAblageSchreiber(KleiderPfad(w), schluessel.Wert, bloecke);
        while (schreiber.Schritt()) yield return "Schreiben";
        if (schreiber.Fehler is { } fehler) Nicht(fehler);
    }

    /// <summary>Ein Schritt am vordersten Auftrag (Kleiderdatei laden, ablegen, aufräumen). Ein Fehler kostet nur diesen Auftrag.</summary>
    private void SchrittAus(Queue<Kleiderauftrag> reihe)
    {
        try { if (!AuftragSchritt(reihe.Peek())) reihe.Dequeue(); }
        catch (Exception fehler) { GD.PushError($"[einkleiden] {reihe.Dequeue().Name}: {fehler}"); }
    }

    /// <summary>Die Kleiderdateien der Arten in der Stadt, hinter dem Ladebild vor allem anderen. Wer schon angezogen wurde, braucht seine nicht mehr.</summary>
    private void KleiderdateienVormerken(IEnumerable<int> arten)
    {
        foreach (var art in arten)
            if (FigurenLod.Gewand(art) is not null && Koerperarten[art] is { } koerper && !_angezogen.Contains((art, false)) && _kleiderdateien.All(a => a.Name != koerper.Datei))
                _kleiderdateien.Enqueue(new Kleiderauftrag { Name = koerper.Datei, Herkunft = "Kleiderdatei geladen", Lauf = Laden(koerper.Datei).GetEnumerator() });

        static IEnumerable<string> Laden(string koerper)
        {
            KleiderDatei.Vorladen(koerper);
            yield return "Kleiderdatei laden";
        }
    }

    private void AblageAufraeumenVormerken()
    {
        if (ProbeCacheAn) Vormerken("Ablage", "aufgeräumt", Raeumen());

        static IEnumerable<string> Raeumen()
        {
            if (!Directory.Exists(KleiderOrdner)) yield break;
            var koerper = Koerperarten.OfType<Koerperdaten>().Select(k => k.Datei).ToHashSet();
            foreach (var datei in Directory.GetFiles(KleiderOrdner).Where(d => KleiderAblage.Veraltet(System.IO.Path.GetFileName(d), koerper, DateTime.UtcNow - File.GetLastWriteTimeUtc(d))))
            {
                try { File.Delete(datei); }
                catch (Exception fehler) when (fehler is IOException or UnauthorizedAccessException) { GD.Print($"[einkleiden] {datei} bleibt liegen ({fehler.Message})"); }
                yield return "Aufräumen";
            }
        }
    }

    /// <summary>Beim Abbau der Stadt: Angefangenes verwerfen. Die verborgene Figur und eine halbe Nebendatei verschwinden, in den Speicher kam noch nichts.</summary>
    private void KleidungAufgeben()
    {
        _kleidungLaeuft?.Lauf.Dispose();
        _kleidungLaeuft = null;
        while (_ablegen.TryDequeue(out var auftrag)) auftrag.Lauf.Dispose();
        _kleiderdateien.Clear();
        _nahWuensche.RemoveWhere(f => _probeTrachten.ContainsKey(f) || !IsInstanceValid(f.Modell)); // die Liste ist statisch und hielte sonst diese Stadt fest
    }

    /// <summary>Eigene Prüfdatei je Aufruf, damit kein Rest und kein zweites Spiel das Ergebnis verfälscht.</summary>
    private static string Pruefpfad() => System.IO.Path.Combine(Directory.CreateDirectory(KleiderOrdner).FullName, $"pruefung_{KleiderAblage.Eigenname()}.bin");

    private static void KleiderablageSelbsttest()
    {
        var fehler = KleiderAblage.Selbsttest(Pruefpfad());
        GD.Print($"[einkleiden] Selbsttest der Ablage {(fehler.Count == 0 ? "bestanden" : "FEHLER: " + string.Join("; ", fehler))}");
    }

    private static bool BloeckeGleich(byte[][] a, byte[][]? b) => b is not null && a.Length == b.Length && a.Zip(b).All(p => p.First.AsSpan().SequenceEqual(p.Second));

    /// <summary>
    /// Prüflauf <c>--einkleiden=pruefen-alle</c>, hinter dem Ladebild: jeder Körper, Gang, jede Hinkseite und das Barett, je Satz dreimal. In einem Zug, in
    /// Schritten über mehrere Bilder (dabei zieht sich eine zweite Figur desselben Körpers in einem Zug an) und einmal über die Platte. Alles muss Byte für Byte gleich sein.
    /// </summary>
    private IEnumerable<float> KleidungAllesPruefen()
    {
        if (EinkleidenOption?.Contains("pruefen-alle") != true) yield break;
        var saetze = (from art in Enumerable.Range(0, Koerperarten.Length)
                      where Koerperarten[art] is { } koerper && FigurenLod.Gewand(art) is not null && KoerperDa(koerper)
                      from barett in art == 0 ? new[] { false, true } : [false]
                      from hinkt in new Koerperseite?[] { null, Koerperseite.Links, Koerperseite.Rechts }
                      from gang in Enumerable.Range(0, PassantenGang.Zahl)
                      select new Satzwahl(art, gang, hinkt, barett)).ToList();
        int gleich = 0;
        var dauern = new List<(double Ms, string Schritt, string Wo)>();
        for (int i = 0; i < saetze.Count; i++)
        {
            var wahl = saetze[i];
            var (zug, stueck, platte) = (new Ergebnis<(byte[][]? Bloecke, string Summen)>(), new Ergebnis<(byte[][]? Bloecke, string Summen)>(), new Ergebnis<(byte[][]? Bloecke, string Summen)>());
            KleiderNetz.OberteileVergessen();
            Gemessen(Rechnen(wahl, false, zug), wahl).Durchlaufen();
            yield return (float)i / saetze.Count;
            KleiderNetz.OberteileVergessen();
            int schritte = 0;
            foreach (var _ in Rechnen(wahl, true, stueck))
                if (++schritte % 25 == 0) yield return (float)i / saetze.Count;
            string grund = "";
            if (zug.Wert.Bloecke is { } bloecke)
            {
                var pfad = Pruefpfad();
                using (var schreiber = new KleiderAblageSchreiber(pfad, KleiderAblage.Schluessel([wahl.ToString()]), bloecke))
                {
                    while (schreiber.Schritt()) { }
                    if (schreiber.Fehler is { } fehler) grund += $" Schreiben ({fehler});";
                }
                using var leser = new KleiderAblageLeser(pfad, KleiderAblage.Schluessel([wahl.ToString()]));
                while (leser.Schritt()) { }
                File.Delete(pfad);
                if (leser.Bloecke is { } b && KleiderAblage.MasseLesen(b) is { } masse) Uebernehmen(wahl, b, masse.Bilder, masse.Dauer, platte);
                if (!BloeckeGleich(bloecke, stueck.Wert.Bloecke)) grund += " in Schritten;";
                if (!BloeckeGleich(bloecke, platte.Wert.Bloecke) || platte.Wert.Summen != zug.Wert.Summen) grund += " über die Platte;";
            }
            else grund = " kein Abzug;";
            if (grund.Length == 0) gleich++;
            GD.Print($"[einkleiden] Prüfung {wahl}: {(grund.Length == 0 ? "gleich" : "UNGLEICH" + grund)}, {schritte} Schritte, {zug.Wert.Bloecke?.Sum(b => (long)b.Length) ?? 0} Bytes auf der Platte, {zug.Wert.Summen}");
            yield return (i + 1f) / saetze.Count;
        }
        KleiderNetz.OberteileVergessen();
        GD.Print($"[einkleiden] Prüfung aller Sätze: {gleich} von {saetze.Count} gleich{(gleich == saetze.Count ? ", bestanden" : ", NICHT BESTANDEN")}");

        GD.Print($"[einkleiden] Längste Schritte: {string.Join(", ", dauern.OrderByDescending(d => d.Ms).Take(5).Select(d => $"{d.Ms:F1} ms {d.Schritt} ({d.Wo})"))}");

        IEnumerable<string> Gemessen(IEnumerable<string> schritte, Satzwahl wahl)
        {
            using var lauf = schritte.GetEnumerator();
            while (true)
            {
                var uhr = Stopwatch.GetTimestamp();
                int geraeumt = GC.CollectionCount(2);
                if (!lauf.MoveNext()) yield break; // der letzte Schritt zieht nur die Prüfsummen
                dauern.Add((Stopwatch.GetElapsedTime(uhr).TotalMilliseconds, lauf.Current, wahl + (GC.CollectionCount(2) > geraeumt ? ", mit Speicherbereinigung" : "")));
                yield return lauf.Current;
            }
        }

        // Jeder Durchgang mit eigenem Gangbau und leerem Vorrat, sonst teilten sich die Fassungen Clip und Oberteil
        IEnumerable<string> Rechnen(Satzwahl wahl, bool stoeren, Ergebnis<(byte[][]?, string)> aus)
        {
            var (art, mass, gewand) = (wahl.Koerper, KleidmassFuer(wahl.Koerper.Datei), FigurenLod.Gewand(wahl.Art)!);
            var figur = Backfigur(art);
            try
            {
                var gang = new Ergebnis<(double Dauer, Transform3D[] Stand)>();
                foreach (var schritt in GangSchritte(figur.Skelett, figur.Spieler, art, wahl.Art, wahl.Gang, wahl.Hinkt, new PassantenGangBau(), gang)) yield return schritt;
                var traeger = new KleiderTraeger(figur.Modell, figur.Skelett, gewand, mass, default);
                int stelle = 0;
                foreach (var schritt in traeger.Anziehen(figur.Rumpf, gewand, wahl.Barett, false))
                {
                    if (stoeren && schritt == "Oberteil" && stelle++ == 0) Sofort(art, gewand, mass);
                    yield return schritt;
                }
                foreach (var schritt in traeger.Backen(figur.Spieler, gang.Wert.Dauer, gang.Wert.Stand, gewand)) yield return schritt;
                aus.Wert = (traeger.Vat.Abzug(figur.Hautbilder, gang.Wert.Dauer), traeger.Vat.Summen());
                if (!stoeren) GD.Print($"[einkleiden] Zusatz {wahl}: {traeger.Vat.Zusatz(gang.Wert.Dauer)}");
            }
            finally { if (IsInstanceValid(figur.Modell)) figur.Modell.QueueFree(); }
        }

        void Sofort(Koerperdaten art, FigurenLod.Gewandsatz gewand, Kleidmass mass)
        {
            var figur = Backfigur(art);
            _ = new KleiderTraeger(figur.Modell, figur.Skelett, figur.Rumpf, figur.Spieler, 1, [], gewand, null, mass, nurNah: true);
            figur.Modell.QueueFree();
        }

        void Uebernehmen(Satzwahl wahl, byte[][] b, int bilder, double dauer, Ergebnis<(byte[][]?, string)> aus)
        {
            var figur = Backfigur(wahl.Koerper);
            var vat = new KleiderVat(new Vector3[bilder][]);
            if (KleiderVat.SchichtenPassen(b, figur.Hautbilder.Length))
            {
                vat.Uebernehmen(b, figur.Hautbilder, FigurenLod.Gewand(wahl.Art)!, KleidmassFuer(wahl.Koerper.Datei)).Durchlaufen();
                aus.Wert = (vat.Abzug(figur.Hautbilder, dauer), vat.Summen());
            }
            figur.Modell.QueueFree();
        }
    }
}
