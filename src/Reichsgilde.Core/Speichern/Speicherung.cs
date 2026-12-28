using System.Text.Json;
using System.Text.Json.Serialization;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

namespace Reichsgilde.Core.Speichern;

/// <summary>Die Speicherdatei ist beschädigt, zu neu oder passt nicht zu den Daten.</summary>
public sealed class SpielstandFehler : Exception
{
    public SpielstandFehler(string meldung, Exception? ursache = null) : base(meldung, ursache) { }
}

/// <summary>
/// Speichert eine laufende Partie als JSON-Text und lädt sie wieder.
///
/// Der Grundsatz: Nach dem Laden läuft die Partie EXAKT so weiter, als wäre nie gespeichert worden –
/// gleiche Preise, gleiche Überfälle, gleiche Entscheidungen der KI. Ein Test prüft das, indem er
/// eine Partie speichert, lädt und Original und Kopie Jahre weiterlaufen lässt.
///
/// Wo die Datei liegt, entscheidet die Oberfläche (in Godot: user://spielstaende/).
/// </summary>
public static class Speicherung
{
    /// <summary>Die Einstellungen des Spielstands – auch für das Befehlsprotokoll.</summary>
    internal static readonly JsonSerializerOptions Optionen = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping, // Umlaute lesbar statt \u00FC
        Converters = { new JsonStringEnumConverter(), new BefehlKonverter() }, // Befehle als Art + Werte (Warteschlange, Protokoll)
        // Kommazahlen exakt speichern – sonst liefe die geladene Partie minimal anders weiter.
        NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
    };

    /// <summary>
    /// Darf die Partie jetzt gespeichert werden? (null = ja, sonst der Grund) Nicht während einer laufenden Ratssitzung (nur während der Jahresabrechnung, etwa in einer Meldung) – die halbe
    /// Jahresabrechnung steht in keinem Spielstand. Die Oberfläche prüft das, bevor sie eine Datei öffnet.
    /// </summary>
    public static string? SpeichernVerboten(Simulation simulation) =>
        simulation.Ratssitzung is not null ? "Während der Ratssitzung kann nicht gespeichert werden – danach wieder." : null;

    /// <summary>Erstellt den Spielstand als JSON-Text.</summary>
    /// <param name="spieler">Das Konto des Menschen an diesem Rechner (damit die Oberfläche es nach dem Laden wiederfindet); alle Menschen der Partie
    /// stehen ohnehin im Spielstand (<see cref="Simulation.Menschen"/>).</param>
    /// <exception cref="InvalidOperationException">Während einer laufenden Ratssitzung (<see cref="SpeichernVerboten"/>).</exception>
    /// <exception cref="ArgumentException">Wenn <paramref name="spieler"/> kein Mensch dieser Partie führt: Der Spielstand ließe sich nicht mehr laden.</exception>
    public static string Speichern(Simulation simulation, Konto? spieler = null, DateTime? zeitpunkt = null) =>
        JsonSerializer.Serialize(Erstellen(simulation, spieler, zeitpunkt), Optionen);

    /// <summary>Der Spielstand als Daten (für <see cref="Speichern"/> und die Prüfsumme des Zustands).</summary>
    internal static Speicherstand Erstellen(Simulation simulation, Konto? spieler, DateTime? zeitpunkt)
    {
        if (SpeichernVerboten(simulation) is { } grund) throw new InvalidOperationException(grund);
        var w = simulation.Wirtschaft;
        // im Einzelspiel genügt das Spielerkonto
        var liste = w is null || simulation.Menschen.Count <= 1 && simulation.Menschen.All(m => m is { Spielername: null, Kennung: null }) ? null : simulation.Menschen;
        if (w is not null && spieler is not null && SpielerkontoFehler(w, spieler, liste) is { } fehler) throw new ArgumentException(fehler, nameof(spieler));
        return new Speicherstand
        {
            Gespeichert = zeitpunkt ?? DateTime.Now,
            Titel = $"{spieler?.Inhaber ?? "Partie"} · {simulation.Zeit.DatumText} · {simulation.Zeit.UhrzeitText}",
            Einstellungen = simulation.Einstellungen,
            VergangeneMinuten = simulation.Zeit.VergangeneMinuten,
            Tempo = simulation.Takt.Tempo,
            IstBeendet = simulation.IstBeendet || simulation.EndeSteht is not null,
            Endgrund = simulation.Endgrund ?? simulation.EndeSteht,
            Spielerkonto = spieler is null || w is null ? null : IndexOder(w.Konten, spieler),
            Menschen = liste?.Select(m => new MitspielerStand { Konto = IndexOder(w!.Konten, m.Konto) ?? -1, Spielername = m.Spielername, Kennung = m.Kennung }).ToList(),
            Daten = w?.Daten,
            Karte = w?.Karte,
            Wirtschaft = w?.Sichern(),
            Warteschlange = simulation.Bote.Warteschlange.Count > 0 && simulation.EndeSteht is null ? simulation.Bote.Warteschlange.ToList() : null,
            MitEntwicklerhilfe = w?.Entwicklerhilfe.Benutzt ?? false,
            EntwicklerErlaubt = w?.Entwicklerhilfe.Erlaubt ?? false,
            EndetOhneMenschen = simulation.EndetOhneMenschen,
            Meldungen = w?.MeldungenSichern(),
        };
    }

    /// <summary>Liest nur die Kopfdaten (Titel, Zeitpunkt) – für die Liste im Ladedialog.</summary>
    public static Speicherstand Kopf(string json) => Lesen(json) with { Wirtschaft = null, Daten = null, Karte = null, Warteschlange = null, Meldungen = null };

    /// <summary>Stellt eine Partie aus einem Spielstand wieder her.</summary>
    /// <param name="karte">Die Karte der Stadt für Spielstände, die noch keine mitgespeichert haben oder eine in Format 1 (dann muss die
    /// Kennung passen); sonst gilt die gespeicherte. Werkstätten, für die die Karte keinen Platz hat, bekommen beim Laden einen.</param>
    /// <param name="kennung">Mehrspieler: die Kennung des Menschen an diesem Rechner (<see cref="Partie.Mitspieler.Kennung"/>). Nennt der Spielstand
    /// Kennungen, gilt nur sie – ohne passenden Eintrag kommt kein Konto zurück statt eines fremden.</param>
    /// <returns>Die Simulation und das Konto des Menschen an diesem Rechner: nach der <paramref name="kennung"/>, sonst das beim Speichern genannte. Null,
    /// wenn das nicht feststeht: keine passende Kennung, oder mehrere Menschen und keiner mit Kennung (sonst bekäme jeder Rechner das Haus dessen, der
    /// gespeichert hat). Dann wählt der Aufrufer aus <see cref="Simulation.Menschen"/>. Mit <paramref name="kennung"/> zählt dafür jedes Haus ohne KI, auch
    /// wenn die Liste fehlt; das Einzelspiel hat immer genau eines.</returns>
    /// <exception cref="SpielstandFehler">Wenn die Datei nicht passt – mit verständlicher Begründung.</exception>
    public static (Simulation Simulation, Konto? Spieler) Laden(string json, Bauen.Stadtkarte? karte = null, string? kennung = null)
    {
        var stand = Lesen(json);
        stand.Daten?.Wohnen?.Raeume?.AltenFestsaalUmstellen(); // Datenversion 87: Festsaal nicht mehr im Wohnhaus (erst mit der Stadtvilla)

        if (stand.Daten is { } daten && daten.Pruefen() is { Count: > 0 } fehler)
            throw new SpielstandFehler("Die Wirtschaftsdaten im Spielstand sind fehlerhaft:\n  • " + string.Join("\n  • ", fehler));
        var gespeichert = stand.Karte;
        if (gespeichert is { Format: < Bauen.Stadtkarte.BekanntesFormat })
        {
            // Karte in Format 1 (bis 21.10.2026): Sie kommt neu aus der Kartendatei derselben Stadt. Die Grundstücke stehen im Spielstand.
            if (karte is not null && karte.Kennung != gespeichert.Kennung)
                throw new SpielstandFehler($"Der Spielstand gehört zur Karte „{gespeichert.Kennung}“, geladen werden sollte „{karte.Kennung}“.");
            gespeichert = null;
        }
        if (gespeichert is not null && gespeichert.Pruefen() is { Count: > 0 } kartenfehler)
            throw new SpielstandFehler("Die Karte im Spielstand ist fehlerhaft:\n  • " + string.Join("\n  • ", kartenfehler));

        try
        {
            var simulation = new Simulation(stand.Einstellungen, new Spielzeit(stand.VergangeneMinuten), stand.Daten);
            simulation.Takt.Tempo = stand.Tempo > 0 ? stand.Tempo : 1;
            simulation.Takt.IstPausiert = true; // nach dem Laden erst einmal anhalten – der Spieler soll sich orientieren
            simulation.EndeWiederherstellen(stand.IstBeendet, stand.Endgrund);
            simulation.EndetOhneMenschen = stand.EndetOhneMenschen;

            Konto? spieler = null;
            if (simulation.Wirtschaft is { } w && stand.Wirtschaft is { } ws)
            {
                if ((gespeichert ?? karte) is { } k) w.KarteSetzen(k);
                w.Wiederherstellen(ws);
                w.PlaetzeNachDemLaden();
                simulation.Bote.Wiederherstellen(stand.Warteschlange); // noch nicht ausgeführte Befehle (Mehrspieler M2)
                w.Entwicklerhilfe.Benutzt = stand.MitEntwicklerhilfe;
                w.Entwicklerhilfe.Erlaubt = stand.EntwicklerErlaubt;
                w.MeldungenWiederherstellen(stand.Meldungen); // Verlauf der Meldungen (fehlt in alten Spielständen: leer)
                w.ChronikNachDemLaden(); // Spielstände von vor der Hauschronik: aus dem Verlauf ergänzen
                w.Wohnen.RaeumeNachDemLaden(w.Konten); // nach den Meldungen: Festsaal im Wohnhaus zurückbauen und erstatten (Datenversion 87)
                simulation.Menschen = MenschenLesen(stand.Menschen, w);
                var gespeichertVon = SpielerkontoLesen(stand.Spielerkonto, w, stand.Menschen is null ? null : simulation.Menschen);
                var mitKennung = simulation.Menschen.Any(m => m.Kennung is not null);
                if (kennung is not null && mitKennung)
                    spieler = simulation.Menschen.FirstOrDefault(m => m.Kennung == kennung)?.Konto;
                else if (mitKennung || simulation.Menschen.Count <= 1 && (kennung is null || w.Konten.Count(k => !FuehrtKi(w, k)) <= 1))
                    spieler = gespeichertVon; // sonst: mehrere Menschen (auch wenn die Liste fehlt oder nicht alle nennt), keiner mit Kennung – nicht raten
                if (stand.Menschen is null && spieler is not null) simulation.Menschen = new[] { new Partie.Mitspieler(spieler) };
            }
            if (simulation.Wirtschaft is null && stand.Warteschlange is { Count: > 0 })
                throw new InvalidDataException("Der Spielstand hat eingereihte Befehle, aber keine Wirtschaft.");
            return (simulation, spieler);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or InvalidDataException or KeyNotFoundException)
        {
            throw new SpielstandFehler($"Der Spielstand passt nicht zu dieser Programmversion: {ex.Message}", ex);
        }
    }

    /// <summary>Die Liste der Menschen (fehlt sie: leer). Jeder Eintrag nennt ein eigenes Konto, das nicht die KI führt, und, wenn überhaupt, eine eigene Kennung – sonst wird der Spielstand abgelehnt.</summary>
    private static IReadOnlyList<Partie.Mitspieler> MenschenLesen(List<MitspielerStand>? menschen, Stadtwirtschaft w)
    {
        var konten = w.Konten;
        var liste = new List<Partie.Mitspieler>();
        foreach (var m in menschen ?? new List<MitspielerStand>())
        {
            if (m is null || m.Konto < 0 || m.Konto >= konten.Count) throw Fehlerhaft("Ein Spieler im Spielstand hat kein Haus.");
            if (liste.Any(x => x.Konto == konten[m.Konto])) throw Fehlerhaft($"{konten[m.Konto].Inhaber} gehört im Spielstand zwei Spielern.");
            if (FuehrtKi(w, konten[m.Konto])) throw Fehlerhaft($"{konten[m.Konto].Inhaber} steht in der Liste der Spieler, wird aber von der KI geführt.");
            if (m.Kennung is not null && liste.Any(x => x.Kennung == m.Kennung)) throw Fehlerhaft("Zwei Spieler im Spielstand haben dieselbe Kennung.");
            liste.Add(new Partie.Mitspieler(konten[m.Konto], m.Spielername, m.Kennung));
        }
        return liste;
    }

    /// <summary>Das Haus dessen, der gespeichert hat (null: keines genannt) – geprüft wie die Liste der Menschen.</summary>
    /// <param name="menschen">Die Menschen aus dem Spielstand; null: Er hat keine Liste (Einzelspiel).</param>
    private static Konto? SpielerkontoLesen(int? nummer, Stadtwirtschaft w, IReadOnlyList<Partie.Mitspieler>? menschen)
    {
        if (nummer is not int n) return null;
        if (n < 0 || n >= w.Konten.Count) throw Fehlerhaft($"Das Haus des Spielers (Nr. {n}) gibt es im Spielstand nicht.");
        return SpielerkontoFehler(w, w.Konten[n], menschen) is { } fehler ? throw Fehlerhaft(fehler) : w.Konten[n];
    }

    /// <summary>Warum dieses Haus nicht das des Spielers sein kann (null: es kann) – beim Speichern und beim Laden dieselbe Regel.</summary>
    private static string? SpielerkontoFehler(Stadtwirtschaft w, Konto konto, IReadOnlyList<Partie.Mitspieler>? menschen) =>
        FuehrtKi(w, konto) ? $"{konto.Inhaber} soll das Haus des Spielers sein, wird aber von der KI geführt."
        : menschen is not null && menschen.All(m => m.Konto != konto) ? $"{konto.Inhaber} soll das Haus des Spielers sein, fehlt aber in der Liste der Spieler."
        : null;

    /// <summary>
    /// Führt die KI dieses Haus? Beides zählt: Beim Würfeln und Setzen der Startplätze fragt <see cref="Stadtwirtschaft.IstMenschenhaus"/> nur die Startreihenfolge,
    /// denn angemeldet ist dann noch keine KI. Ein Spielstand, der trotzdem eine nennt, widerspricht sich.
    /// </summary>
    private static bool FuehrtKi(Stadtwirtschaft w, Konto konto) => w.IstKiHaus(konto) || !w.IstMenschenhaus(konto);

    private static SpielstandFehler Fehlerhaft(string grund) => new($"Der Spielstand ist fehlerhaft: {grund}");

    private static Speicherstand Lesen(string json)
    {
        Speicherstand? stand;
        try
        {
            // Format 2 (Spieltag 05–22 Uhr): erst die Uhr und alle Zeitpunkte auf den Spieltag 04–23 Uhr umrechnen
            var knoten = System.Text.Json.Nodes.JsonNode.Parse(json);
            // Erst das Format prüfen: Ein zu alter Spielstand passt nicht mehr zu den Klassen und soll nicht beim Umwandeln abstürzen.
            if (knoten is System.Text.Json.Nodes.JsonObject kopf && kopf["Format"] is System.Text.Json.Nodes.JsonValue fw && fw.TryGetValue<int>(out var format))
                FormatPruefen(format);
            if (knoten is System.Text.Json.Nodes.JsonObject o) Uhrumstellung.Umrechnen(o);
            // Umbenannte Karren (Format bis 3, Datenversion 99): Ochsenkarren → Pferdekarren, Pferdekarren/Kriegskarren → Großer Pferdekarren
            if (knoten is System.Text.Json.Nodes.JsonObject k) Karrenumbenennung.Umrechnen(k);
            // Umbenannte Waren (Rapier → Dolch, PR #232; Lumpen → Stoff, 23.12.2026): überall im Spielstand, auch in den mitgespeicherten Daten
            if (Warenumbenennung.Namen.Keys.Any(alt => json.Contains(alt, StringComparison.Ordinal))) Warenumbenennung.Umbenennen(knoten);
            stand = knoten.Deserialize<Speicherstand>(Optionen);
        }
        catch (JsonException ex)
        {
            throw new SpielstandFehler($"Die Datei ist kein gültiger Spielstand (Zeile {ex.LineNumber + 1}).", ex);
        }
        if (stand is null)
            throw new SpielstandFehler("Die Datei ist leer.");
        FormatPruefen(stand.Format);
        return stand;
    }

    /// <summary>
    /// Nur für Tests: hebt einen Spielstand älteren Formats auf <see cref="Speicherstand.AktuellesFormat"/> (Format 2 vorher auf den Spieltag
    /// 04–23 Uhr umgerechnet, bis Format 3 mit den neuen Karrennamen), damit die Prüfungen der Umwandlungen alter Felder weiterlaufen.
    /// Das Spiel lädt solche Stände nicht mehr (<see cref="ZuAlt"/>); fehlt die Belegung der Häuserzeilen, entsteht sie beim Laden aus Karte und Grundstücken.
    /// </summary>
    internal static string AltesFormatHeben(string json)
    {
        if (System.Text.Json.Nodes.JsonNode.Parse(json) is not System.Text.Json.Nodes.JsonObject o) return json;
        Uhrumstellung.Umrechnen(o);
        Karrenumbenennung.Umrechnen(o); // bis Format 3: Ochsenkarren → Pferdekarren, Pferdekarren → Großer Pferdekarren
        if ((int?)o["Format"] is int f && f >= Speicherstand.AktuellesFormat) return json;
        o["Format"] = Speicherstand.AktuellesFormat;
        return o.ToJsonString(Optionen);
    }

    /// <summary>Meldung für einen Spielstand vor Format 5 (Häuserzeilen) – sie beginnt immer mit „Spielstand zu alt“.</summary>
    public const string ZuAlt = "Spielstand zu alt";

    /// <summary>
    /// Zu neue und zu alte Formate abweisen: Seit den Häuserzeilen (Format 5, Datenversion 102) lassen sich ältere Spielstände nicht mehr laden
    /// (Nutzer 21.11.2026) – statt eines Absturzes kommt die Meldung <see cref="ZuAlt"/>.
    /// </summary>
    private static void FormatPruefen(int format)
    {
        if (format > Speicherstand.AktuellesFormat)
            throw new SpielstandFehler($"Der Spielstand stammt aus einer neueren Version (Format {format}, dieses Programm kennt bis {Speicherstand.AktuellesFormat}).");
        if (format < Speicherstand.AeltestesFormat)
            throw new SpielstandFehler($"{ZuAlt}: Er stammt aus einer älteren Version (Format {format}). Seit den Häuserzeilen an den Straßenfronten " +
                                       "lassen sich ältere Spielstände nicht mehr laden – bitte eine neue Partie beginnen.");
    }

    private static int? IndexOder(IReadOnlyList<Konto> konten, Konto konto)
    {
        for (var i = 0; i < konten.Count; i++)
            if (konten[i] == konto) return i;
        return null;
    }
}
