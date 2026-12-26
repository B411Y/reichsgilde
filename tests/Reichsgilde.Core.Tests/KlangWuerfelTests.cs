using Reichsgilde;

/// <summary>Die Klänge am Würfeltisch (<c>game/scripts/KlangWuerfelModell.cs</c>): Aufnahmen lassen sich austauschen, ohne Code zu ändern; stärkere Stöße sind lauter.</summary>
static class KlangWuerfelTests
{
    private static readonly Tischklang[] Stellen = Enum.GetValues<Tischklang>();

    private static void AufnahmenWerdenAmNamenGefunden()
    {
        const string o = KlangWuerfelModell.Ordner;
        var da = new HashSet<string> { o + "aufschlag_leder_1.ogg", o + "aufschlag_leder_3.wav", o + "aufschlag_leder_12.ogg", o + "aufschlag_holz_2.ogg", o + "aufschlag_leder.ogg", o + "schuetteln_1.mp3" };
        Pruefe.Gleich($"{o}aufschlag_leder_1.ogg, {o}aufschlag_leder_3.wav, {o}aufschlag_leder_12.ogg", string.Join(", ", KlangWuerfelModell.Dateien(Tischklang.AufschlagLeder, da.Contains)));
        Pruefe.Gleich(o + "aufschlag_holz_2.ogg", KlangWuerfelModell.Dateien(Tischklang.AufschlagHolz, da.Contains).Single());
        Pruefe.Gleich(0, KlangWuerfelModell.Dateien(Tischklang.Schuetteln, da.Contains).Count()); // andere Endung, fehlende Nummer: bleibt stumm
        Pruefe.Gleich(Stellen.Length, Stellen.Select(KlangWuerfelModell.Name).Distinct().Count());
    }

    private static void StaerkeMachtLauterUndHeller()
    {
        foreach (var klang in Stellen)
        {
            var (leise, tief) = KlangWuerfelModell.Pegel(klang, 0.1f);
            var (halb, _) = KlangWuerfelModell.Pegel(klang, 0.5f);
            var (voll, hoch) = KlangWuerfelModell.Pegel(klang, 1);
            Pruefe.Wahr(leise < halb && halb < voll && voll <= 0, $"{klang}: {leise}, {halb}, {voll} dB");
            Pruefe.Wahr(Math.Abs(voll - halb - 6) < 0.1, $"{klang}: halbe Wucht ist 6 dB leiser");
            Pruefe.Wahr(tief < hoch && tief > 0.9f && hoch < 1.1f, $"{klang}: Tonhöhe {tief} bis {hoch}");
            Pruefe.Wahr(float.IsFinite(KlangWuerfelModell.Pegel(klang, 0).Db), $"{klang}: auch ohne Wucht eine Zahl");
        }
        Pruefe.Wahr(KlangWuerfelModell.Pegel(Tischklang.Knistern, 1).Db < Stellen.Where(k => k != Tischklang.Knistern).Min(k => KlangWuerfelModell.Pegel(k, 1).Db) - 5, "das Knistern bleibt leise");
    }

    private static void ZweiWuerfelSindZuHoerenDasKlappernKnattertNicht()
    {
        Pruefe.Wahr(KlangWuerfelModell.Sperre(Tischklang.AufschlagLeder) < 1 / 60.0, "zwei Würfel, die fast zugleich aufschlagen, sind beide zu hören");
        Pruefe.Wahr(KlangWuerfelModell.Sperre(Tischklang.Schuetteln) > 1 / 30.0, "das Klappern meldet sich in jedem Bild, gespielt wird seltener");
        foreach (var z in new[] { 0.0, 0.3, 0.7, 1.0 }) Pruefe.Wahr(KlangWuerfelModell.Knisterpause(z) is >= 1.5 and <= 7.5, "das Knistern kommt ab und zu");
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Würfelklang: Aufnahmen werden am Namen gefunden, Lücken und fehlende schaden nicht", AufnahmenWerdenAmNamenGefunden);
        yield return ("Würfelklang: Stärkere Stöße sind lauter und etwas heller", StaerkeMachtLauterUndHeller);
        yield return ("Würfelklang: Jeder Würfel ist zu hören, das Klappern knattert nicht", ZweiWuerfelSindZuHoerenDasKlappernKnattertNicht);
    }
}
