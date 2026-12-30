using System.Text.Json.Nodes;

/// <summary>
/// Felder, die neuere Kerne in jeden Spielstand schreiben, auch wenn sie nichts ändern – für die Sollwerttests, die den Spielstand mit einem
/// älteren Kern vergleichen (SHA-256). Sie werden nur entfernt, solange sie den Wert „nichts“ tragen (false, 0, leer oder null); trägt eins
/// einen anderen Wert, bleibt es stehen, und der Vergleich schlägt zu Recht fehl.
/// </summary>
static class Spielstandfelder
{
    /// <summary>
    /// Datenversion 73 (Karren zum Hafen, Handgeld): Karren.ZielHafen, Handgeld in Jahres- und Betriebsrechnung, Fahrten zum Hafen im Wegebau.
    /// </summary>
    public static readonly string[] Hafenziel = { "ZielHafen", "Handgeld", "FahrtenHafen", "FahrtenHafenVorjahr" };

    /// <summary>
    /// Datenversion 75: Felder, die nur das Laden braucht – eine durchgehende Partie rechnet mit und ohne sie gleich (das Übliche der Einkäufe,
    /// mit dem der Faktor am Markt bis zur nächsten vollen Stunde nach dem Jahresende noch gerechnet ist).
    /// </summary>
    public static readonly string[] NurLaden = { "EinkaufErwartetImMarkt" };

    /// <summary>
    /// Das Erbgut der Personen (Allele für den 3D-Kopf): Die Simulation liest es nie, es hat eigene Würfel je Person (kein Wurf der gemeinsamen
    /// Zufallsquelle). Ändert sich die Gen-Vorlage (Bart der Zwerginnen, 11.11.2026), ändern sich nur diese Texte – die Partie rechnet gleich.
    /// </summary>
    public static readonly string[] Erbgut = { "Erbgut" };

    /// <summary>
    /// Die Gen-Vorlage im Spielstand wie vor den sechs Gesichtsgenen (03.12.2026): Nummer 1 und die Genliste ohne sie. Die Liste beschreibt nur
    /// die Texte aus <see cref="Erbgut"/>, die Simulation liest sie nie; alle anderen Gene bleiben im Vergleich.
    /// </summary>
    public static void MitAlterGenvorlage(JsonNode n)
    {
        var familien = n["Wirtschaft"]!["Familien"]!;
        Pruefe.Gleich(2, (int)familien["ErbgutVersion"]!, "Gen-Vorlage");
        familien["ErbgutVersion"] = 1;
        var gene = familien["ErbgutGene"]!.AsArray();
        foreach (var gen in gene.Where(g => GesichtsgeneTests.Neue.ContainsKey((string)g!)).ToList()) gene.Remove(gen);
    }

    /// <summary>
    /// Kopfform, freie Hautfarbe, Bart und Bartfarbe aus dem Charaktereditor (02.12.2026, H2 12.12.2026): nur für den 3D-Kopf, die Simulation liest sie nie. Entfernt sie nur
    /// an Personen (Objekte mit Vorname und Geburtsjahr) – ein gleichnamiges Feld anderswo bleibt im Vergleich.
    /// </summary>
    public static void OhneEditorkopf(JsonNode? knoten)
    {
        switch (knoten)
        {
            case JsonObject o:
                if (o.ContainsKey("Vorname") && o.ContainsKey("Geburtsjahr"))
                {
                    o.Remove("Kopf");
                    o.Remove("Hautfarbe");
                    o.Remove("Bart");
                    o.Remove("Bartfarbe");
                }
                foreach (var (_, wert) in o) OhneEditorkopf(wert);
                break;
            case JsonArray a:
                foreach (var e in a) OhneEditorkopf(e);
                break;
        }
    }

    /// <summary>
    /// Die dauerhafte Hauschronik (Datenversion 83): Die Simulation liest sie nie, sie hält nur fest, was geschah – „Hauschronik“ (Format) und
    /// „Chronik“ (Einträge je Familie) fallen wie der Verlauf der Meldungen aus dem Vergleich.
    /// </summary>
    public static readonly string[] Hauschronik = { "Hauschronik", "Chronik" };

    /// <summary>
    /// Die Eröffnungsjahre der Bankbetriebe für die Kundschaft (Datenversion 101): Ein alter Spielstand lädt sie als „voll vertraut“, und mit
    /// seinen eigenen Daten (ohne Abschnitt „kundschaft“) ist jede Wechselstube ohnehin voll vertraut – das Feld ändert dort nichts.
    /// </summary>
    public static readonly string[] Kundschaft = { "KundschaftSeit" };

    /// <summary>Das Merkmal des geschenkten Karrens (22.12.2026): nur das neue Feld; was es bewirkt (kein Erlös beim Verkauf), bleibt im Vergleich sichtbar.</summary>
    public static readonly string[] Startkarren = { "Startkarren" };

    /// <summary>
    /// Für wen die Zeilen des letzten Gerichtstags bestimmt sind (29.12.2026): nur das neue Feld. Es entscheidet, wer eine Zeile liest, die Simulation
    /// rechnet nicht damit. Speichern und Laden des Feldes prüft <see cref="BerichtGeheimnisTests"/>.
    /// </summary>
    public static readonly string[] Gerichtsempfaenger = { "GerichtstagEmpfaenger" };

    /// <summary>Feste Karrenkennung (26.12.2026): nur die Kennung an den Karren und der Zähler dazu – „Kennung“ heißt auch anderes.</summary>
    public static void OhneKarrenkennung(JsonNode? knoten)
    {
        if (knoten is JsonArray liste)
            foreach (var e in liste) OhneKarrenkennung(e);
        if (knoten is not JsonObject o) return;
        o.Remove("LetzteKarrenkennung");
        if (o.ContainsKey("Ladung") && o.ContainsKey("Typ") && o.ContainsKey("Ankunft")) o.Remove("Kennung");
        foreach (var (_, wert) in o.ToList()) OhneKarrenkennung(wert);
    }

    /// <summary>Entfernt diese Felder überall im Spielstand, auch wenn sie etwas tragen (für Felder aus <see cref="NurLaden"/>).</summary>
    public static void Ohne(JsonNode? knoten, IReadOnlyCollection<string> felder)
    {
        switch (knoten)
        {
            case JsonObject o:
                foreach (var (name, wert) in o.ToList())
                {
                    if (felder.Contains(name)) o.Remove(name);
                    else Ohne(wert, felder);
                }
                break;
            case JsonArray a:
                foreach (var e in a) Ohne(e, felder);
                break;
        }
    }

    /// <summary>Entfernt diese Felder überall im Spielstand, wo sie „nichts“ tragen.</summary>
    public static void OhneLeere(JsonNode? knoten, IReadOnlyCollection<string> felder)
    {
        switch (knoten)
        {
            case JsonObject o:
                foreach (var (name, wert) in o.ToList())
                {
                    if (felder.Contains(name) && IstLeer(wert)) o.Remove(name);
                    else OhneLeere(wert, felder);
                }
                break;
            case JsonArray a:
                foreach (var e in a) OhneLeere(e, felder);
                break;
        }
    }

    static bool IstLeer(JsonNode? wert) => wert switch
    {
        null => true,
        JsonObject o => o.Count == 0,
        JsonArray a => a.Count == 0,
        JsonValue v when v.TryGetValue<bool>(out var b) => !b,
        JsonValue v when v.TryGetValue<double>(out var d) => d == 0,
        _ => false,
    };

    /// <summary>
    /// Der Betriebsname wächst beim Ausbau mit (23.12.2026): Nur die Namen ändern sich, die Partie rechnet gleich. Für den Vergleich mit Sollwerten eines
    /// älteren Kerns: das Feld <c>FruehereNamen</c> weg und überall (Schlüssel, Werte, Texte) wieder der erste Name. Nach Namen geordnete Verzeichnisse
    /// ordnen sich dabei neu.
    /// </summary>
    public static JsonObject MitAltenBetriebsnamen(JsonObject stand)
    {
        if (stand["Wirtschaft"] is not JsonObject w || w["FruehereNamen"] is not JsonArray liste) return stand;
        w.Remove("FruehereNamen");
        var erster = new Dictionary<string, string>(StringComparer.Ordinal); // jeder spätere Name → der erste
        foreach (var f in liste)
        {
            var (alt, neu) = ((string)f!["Alt"]!, (string)f["Neu"]!);
            if (!erster.TryAdd(neu, alt)) erster[alt] = erster[neu]; // die Liste nennt den ältesten Namen zuerst
        }
        var muster = string.Join("|", erster.Keys.OrderByDescending(n => n.Length).ThenBy(n => n, StringComparer.Ordinal).Select(System.Text.RegularExpressions.Regex.Escape));
        string Alt(string text) => System.Text.RegularExpressions.Regex.Replace(text, muster, m => erster[m.Value]);
        return Umbenannt(stand, Alt);
    }

    /// <summary>
    /// Die Lumpen heißen „Stoff“ (Datenversion 111, 23.12.2026): nur der Name. Für den Vergleich mit Sollwerten eines älteren Kerns überall wieder der alte.
    /// </summary>
    public static JsonObject MitLumpen(JsonObject stand) =>
        Umbenannt(stand, text => System.Text.RegularExpressions.Regex.Replace(text, @"\bStoff\b", "Lumpen"));

    /// <summary>Der Stand mit anderen Namen in Schlüsseln, Werten und Texten; Verzeichnisse, die nach Namen geordnet waren, ordnen sich neu.</summary>
    static JsonObject Umbenannt(JsonObject stand, Func<string, string> Alt)
    {
        JsonNode? Kopie(JsonNode? knoten)
        {
            switch (knoten)
            {
                case JsonObject o:
                    var alle = o.Select(e => (Key: Alt(e.Key), e.Value)).ToList();
                    var geordnet = o.Select(e => e.Key).SequenceEqual(o.Select(e => e.Key).Order(StringComparer.Ordinal));
                    if (geordnet && o.Any(e => Alt(e.Key) != e.Key)) alle = alle.OrderBy(e => e.Key, StringComparer.Ordinal).ToList();
                    return new JsonObject(alle.Select(e => KeyValuePair.Create(e.Key, Kopie(e.Value))));
                case JsonArray a:
                    return new JsonArray(a.Select(Kopie).ToArray());
                case JsonValue v when v.TryGetValue<string>(out var t):
                    return JsonValue.Create(Alt(t));
                default:
                    return knoten?.DeepClone();
            }
        }
        return (JsonObject)Kopie(stand)!;
    }

    /// <summary>
    /// Karrenarten ohne Ochsen (Datenversion 99, Spielstand-Format 4): Nur die Namen ändern sich (Pferdekarren war der Ochsenkarren, Großer
    /// Pferdekarren der Pferdekarren), die Partie rechnet gleich. Für den Vergleich mit Sollwerten eines älteren Kerns: Format 4 oder 5 → 3 und die alten
    /// Namen zurück, in einem Durchgang (Schlüssel, Werte, Texte).
    /// </summary>
    public static void MitAltenKarrennamen(JsonObject stand)
    {
        if ((int?)stand["Format"] >= 4) stand["Format"] = 3;
        AlteNamen(stand);
    }

    static string AlterName(string text) =>
        System.Text.RegularExpressions.Regex.Replace(text, "Großer Pferdekarren|Pferdekarren", m => m.Value == "Pferdekarren" ? "Ochsenkarren" : "Pferdekarren");

    static void AlteNamen(JsonNode? knoten)
    {
        switch (knoten)
        {
            case JsonObject o:
                var eintraege = o.ToList();
                if (eintraege.Any(e => AlterName(e.Key) != e.Key))
                {
                    o.Clear();
                    foreach (var (name, wert) in eintraege) o[AlterName(name)] = wert;
                }
                foreach (var (name, wert) in o.ToList())
                    if (wert is JsonValue v && v.TryGetValue<string>(out var t)) { if (AlterName(t) != t) o[name] = AlterName(t); }
                    else AlteNamen(wert);
                break;
            case JsonArray a:
                for (var i = 0; i < a.Count; i++)
                    if (a[i] is JsonValue v && v.TryGetValue<string>(out var t)) { if (AlterName(t) != t) a[i] = AlterName(t); }
                    else AlteNamen(a[i]);
                break;
        }
    }
}
