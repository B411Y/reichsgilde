using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>Eine Zeile der Ergebnistafel.</summary>
/// <param name="Platz">Platz in der Reihenfolge ab 1; 0, solange noch gewürfelt wird.</param>
/// <param name="Wuerfe">Je abgeschlossener Runde die Augen (null: in dieser Runde nicht dabei).</param>
/// <param name="Gleichstand">Je abgeschlossener Runde: Musste das Haus danach noch einmal würfeln?</param>
public sealed record WuerfelZeile(Konto Haus, int Platz, IReadOnlyList<Augen?> Wuerfe, IReadOnlyList<bool> Gleichstand);

/// <summary>Ein Eintrag der Leiste „wer ist dran“.</summary>
public sealed record LeistenEintrag(Konto Haus, bool Steht, bool Dran);

/// <summary>
/// Die Logik hinter der Anzeige des Würfelns um die Startplätze (<see cref="WuerfelAnzeige"/>) ohne Godot, damit sie getestet werden kann.
/// Sie liest nur die Abfragen der <see cref="Startreihenfolge"/> – und zeigt damit nie Würfe einer noch laufenden Runde.
/// </summary>
public static class Wuerfeltafel
{
    /// <summary>„Meier“, „Pasch“ oder die beiden Augen.</summary>
    public static string Benennung(Augen a) => a.IstMeier ? "Meier" : a.IstPasch ? "Pasch" : $"{a.Hoch} und {a.Tief}";

    /// <summary>Alle Häuser, das vorderste zuerst (während des Würfelns nach dem Stand der abgeschlossenen Runden).</summary>
    public static IReadOnlyList<WuerfelZeile> Zeilen(Startreihenfolge s)
    {
        var runden = s.FertigeRunden;
        var jeRunde = Enumerable.Range(1, runden).Select(s.Wuerfe).ToList();
        var haeuser = s.Haeuser;
        var zeilen = haeuser.Select(haus =>
        {
            var wuerfe = jeRunde.Select(r => r.FirstOrDefault(x => x.Haus == haus) is { } w ? w.Augen : (Augen?)null).ToList();
            // Gleichstand: Das Haus hat in der nächsten Runde noch einmal gewürfelt (oder muss es in der laufenden)
            var gleich = Enumerable.Range(1, runden).Select(r => r < runden ? wuerfe[r] is not null
                : s.Phase == Startphase.Wuerfeln && (s.MussWerfen(haus) || s.EigenerWurf(haus, s.Runde) is not null)).ToList();
            return new WuerfelZeile(haus, 0, wuerfe, gleich);
        }).ToList();

        var reihe = s.Reihenfolge;
        if (reihe.Count > 0)
            return reihe.Select((haus, i) => zeilen.First(z => z.Haus == haus) with { Platz = i + 1 }).ToList();
        // Noch offen: nach den Rängen der fertigen Runden (stabil, bei Gleichstand in Kontoreihenfolge)
        IOrderedEnumerable<WuerfelZeile> sortiert = zeilen.OrderBy(_ => 0);
        for (var r = 0; r < runden; r++)
        {
            var runde = r;
            sortiert = sortiert.ThenBy(z => z.Wuerfe[runde] is { } a ? Startwertung.Rang(a) : 0);
        }
        return sortiert.ToList();
    }

    /// <summary>Die Reihenfolge des Setzens; leer, solange gewürfelt wird. „Steht“: Wohnhaus und Betrieb sind gesetzt.</summary>
    public static IReadOnlyList<LeistenEintrag> Leiste(Startreihenfolge s)
    {
        var amZug = s.AmZug;
        var reihe = s.Reihenfolge;
        return reihe.Select(haus => new LeistenEintrag(haus, s.Setzungen.Count(x => x.Haus == haus) >= 2, haus == amZug)).ToList();
    }
}

/// <summary>
/// Das Tempo der Rivalen beim Setzen: nach dem letzten Ereignis eine kurze Pause, dann genau ein <see cref="RivalSetzen"/>. Zwei Gebäude je
/// Rivale ergeben mit der Vorgabe rund 2 Sekunden.
/// </summary>
public sealed class Setztakt
{
    private double _gewartet;

    public Setztakt(double pauseSekunden) => Pause = pauseSekunden;

    public double Pause { get; }

    /// <summary>Jedes Bild. True genau dann, wenn jetzt gesetzt werden soll; die Uhr beginnt dann von vorn.</summary>
    public bool Faellig(double delta, bool darf)
    {
        if (!darf)
        {
            _gewartet = 0;
            return false;
        }
        _gewartet += delta;
        if (_gewartet < Pause) return false;
        _gewartet = 0;
        return true;
    }
}
