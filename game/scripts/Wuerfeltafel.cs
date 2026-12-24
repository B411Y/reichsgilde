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

/// <summary>Wie das Würfelfenster in ein Bild passt: Größe des Bretts, Liste daneben oder nicht.</summary>
public sealed record WuerfelFassung(int TischBreite, int TischHoehe, bool ListeDaneben);

/// <summary>Die Maße für <see cref="Wuerfeltafel.Fassung"/> (aus dem Thema, <c>WuerfelMasse</c>).</summary>
public sealed record WuerfelMasse(float TischBreite, float TischHoehe, float Rand, float RandEng, float EngUnterHoehe, float EngUnterBreite);

/// <summary>
/// Die Logik hinter der Anzeige des Würfelns um die Startplätze (<see cref="WuerfelAnzeige"/>) ohne Godot, damit sie getestet werden kann.
/// Sie liest nur die Abfragen der <see cref="Startreihenfolge"/> – und zeigt damit nie Würfe einer noch laufenden Runde.
/// </summary>
public static class Wuerfeltafel
{
    /// <summary>„Meier“, „Pasch“ oder die beiden Augen.</summary>
    public static string Benennung(Augen a) => a.IstMeier ? "Meier" : a.IstPasch ? "Pasch" : $"{a.Hoch} und {a.Tief}";

    /// <summary>Knappe Fassung (kleine Schrift, schmale Ränder) für ein kleines Bild?</summary>
    public static bool Eng(float bildBreite, float bildHoehe, WuerfelMasse m) => bildHoehe < m.EngUnterHoehe || bildBreite < m.EngUnterBreite;

    /// <summary>
    /// Die Fassung des Fensters für ein Bild in Einheiten der Oberfläche. Das Brett steht im Mittelpunkt: so groß wie möglich, im Seitenverhältnis des
    /// Themas. Reicht der Platz zwischen Zeitleiste und Lade (<paramref name="leisten"/>) nur für ein kleines Brett (unter drei Vierteln), legt sich
    /// das Fenster über beide. Die Liste steht rechts daneben, wenn das Brett dabei mindestens sieben Zehntel behält; sonst entfällt sie beim Werfen.
    /// </summary>
    /// <param name="seitlich">Was links und rechts vom Brett steht (Rahmen), am gebauten Fenster gemessen.</param>
    /// <param name="drumherum">Was über und unter dem Brett steht (Rahmen, Kopf, Zeile), am gebauten Fenster gemessen.</param>
    /// <param name="liste">Breite der gebauten Liste samt Abstand zum Brett; 0: keine Liste gefragt.</param>
    public static WuerfelFassung Fassung(float bildBreite, float bildHoehe, float leisten, float seitlich, float drumherum, float liste, WuerfelMasse m)
    {
        var hoehe = bildHoehe - leisten - drumherum;
        if (hoehe < 0.75f * m.TischHoehe) hoehe = bildHoehe - 2 * m.RandEng - drumherum; // über Zeitleiste und Lade
        var breite = bildBreite - 2 * (Eng(bildBreite, bildHoehe, m) ? m.RandEng : m.Rand) - seitlich;
        var daneben = liste > 0 && breite - liste >= 0.7f * m.TischBreite;
        if (daneben) breite -= liste;
        var k = Math.Max(0.1f, Math.Min(1f, Math.Min(hoehe / m.TischHoehe, breite / m.TischBreite)));
        return new WuerfelFassung((int)Math.Floor(m.TischBreite * k), (int)Math.Floor(m.TischHoehe * k), daneben);
    }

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
