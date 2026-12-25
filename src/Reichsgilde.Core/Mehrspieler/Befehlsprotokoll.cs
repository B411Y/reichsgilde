using System.Text.Json;
using Reichsgilde.Core.Speichern;

namespace Reichsgilde.Core.Mehrspieler;

/// <summary>
/// Ein Befehlsprotokoll (Mehrspieler M2): Anfangszustand plus alle Befehle mit ihrem Ziel-Tick. Weil die Simulation bei gleichem Zustand und
/// gleichen Befehlen genau gleich weiterläuft, genügt das, um eine Partie bis <see cref="Endtick"/> nachzurechnen – später die Wiederholung,
/// wenn zwei Rechner im Mehrspieler auseinanderlaufen (Desync), und heute ein Prüfstein für den Gleichschritt.
///
/// Aufgezeichnet wird mit <see cref="Befehlsbote.AufzeichnungBeginnen"/> und <see cref="Befehlsbote.AufzeichnungBeenden"/>.
/// </summary>
/// <param name="Anfangszustand">Der Spielstand beim Beginn der Aufzeichnung (JSON aus <see cref="Speicherung.Speichern"/>).</param>
/// <param name="Befehle">Alle eingereihten oder empfangenen Befehle in der Reihenfolge, in der sie dazukamen – auch die sofort ausgeführten
/// (<see cref="EingereihterBefehl.Sofort"/>), die beim Abspielen in ihrem Tick vor den wartenden kommen.</param>
/// <param name="Endtick">Bis zu diesem Tick (<see cref="Zeit.Spielzeit.VergangeneMinuten"/>) lief die Partie.</param>
/// <param name="Luecke">null, wenn das Protokoll vollständig ist – sonst, was außer Befehlen den Zustand geändert hat (z. B.
/// <see cref="Simulation.Beenden"/> von außen). Ein unvollständiges Protokoll lässt sich nicht abspielen.</param>
public sealed record Befehlsprotokoll(string Anfangszustand, IReadOnlyList<EingereihterBefehl> Befehle, long Endtick, string? Luecke = null)
{
    public bool IstVollstaendig => Luecke is null;

    /// <summary>
    /// Rechnet die Partie nach: Anfangszustand laden, alle Befehle mit ihrem Ziel-Tick einreihen, Ticks bis zum <see cref="Endtick"/>, zuletzt
    /// die Befehle, die danach noch sofort wirkten. Ergebnis: dieselbe Partie wie am Ende der Aufzeichnung – Zeichen für Zeichen derselbe Spielstand.
    /// Würfeln und setzen die Häuser noch um ihre Startplätze, wirken die sofortigen Befehle gleich beim Einreihen: Ohne sie verginge nie Zeit.
    /// </summary>
    /// <param name="karte">Wie bei <see cref="Speicherung.Laden"/> (nur für Spielstände ohne mitgespeicherte Karte).</param>
    /// <exception cref="InvalidOperationException">Wenn das Protokoll unvollständig ist oder nach seinen Befehlen nicht alle Startplätze vergeben sind.</exception>
    public Simulation Abspielen(Bauen.Stadtkarte? karte = null)
    {
        if (Luecke is not null) throw new InvalidOperationException("Das Protokoll ist unvollständig: " + Luecke);
        var (simulation, _) = Speicherung.Laden(Anfangszustand, karte);
        foreach (var eintrag in Befehle)
        {
            simulation.Bote.Empfangen(eintrag);
            // In der Reihenfolge der Aufzeichnung: Beim Setzen zählt, wer dran ist – die Schlange ordnete die Befehle einer Minute nach dem Haus
            if (simulation.Wirtschaft is { StartreihenfolgeOffen: true })
                simulation.Bote.FaelligeAusfuehren(simulation.Zeit.VergangeneMinuten, nurSofortige: true);
        }
        if (simulation.Wirtschaft is { StartreihenfolgeOffen: true } && simulation.Zeit.VergangeneMinuten < Endtick)
            throw new InvalidOperationException("Das Protokoll lässt sich nicht abspielen: Nach seinen Befehlen sind nicht alle Startplätze vergeben, die Zeit beginnt nie.");
        while (simulation.Zeit.VergangeneMinuten < Endtick && !simulation.IstBeendet)
            simulation.Tick();
        // Was nach dem letzten Tick sofort wirkte (z. B. in der Pause oder nach dem Spielende), steht noch mit seinem Ziel-Tick in der Schlange;
        // wartende Befehle dieses Ticks warten auch hier weiter
        simulation.Bote.FaelligeAusfuehren(simulation.Zeit.VergangeneMinuten, nurSofortige: true);
        return simulation;
    }

    /// <summary>Das Protokoll als JSON-Text (Befehle wie im Spielstand, <see cref="BefehlKonverter"/>).</summary>
    public string AlsJson() => JsonSerializer.Serialize(this, Speicherung.Optionen);

    /// <summary>Liest ein Protokoll aus <see cref="AlsJson"/>.</summary>
    /// <exception cref="SpielstandFehler">Wenn der Text kein Protokoll ist.</exception>
    public static Befehlsprotokoll AusJson(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<Befehlsprotokoll>(json, Speicherung.Optionen) ?? throw new SpielstandFehler("Das Protokoll ist leer.");
        }
        catch (JsonException ex)
        {
            throw new SpielstandFehler($"Die Datei ist kein gültiges Befehlsprotokoll: {ex.Message}", ex);
        }
    }
}
