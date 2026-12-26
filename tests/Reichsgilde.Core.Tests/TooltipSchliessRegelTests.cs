namespace Reichsgilde.Core.Tests;

public static class TooltipSchliessRegelTests
{
    const ulong Markt = 1, Lager = 2, Spielmenue = 9;
    static readonly ulong[] Nichts = Array.Empty<ulong>();

    static bool Zu(bool bewusst, ulong? eigenes = Markt, bool sichtbar = true, ulong[]? menues = null, ulong[]? fenster = null, ulong[]? darueber = null) =>
        TooltipSchliessRegel.Schliessen(bewusst, eigenes, sichtbar, Nichts, menues ?? Nichts, new[] { Markt }, fenster ?? new[] { Markt }, Nichts, darueber ?? Nichts);

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Tooltip-Schließregel: ohne Änderung bleibt er", () => Pruefe.Wahr(!Zu(false) && !Zu(true) && !Zu(false, eigenes: null), "bleibt"));
        yield return ("Tooltip-Schließregel: eigenes Fenster zu – beide schließen", () => Pruefe.Wahr(Zu(false, sichtbar: false) && Zu(true, sichtbar: false), "zu"));
        yield return ("Tooltip-Schließregel: ein Menü schließt beide, außer dem eigenen Menü", () =>
        {
            Pruefe.Wahr(Zu(false, menues: new[] { Spielmenue }) && Zu(true, menues: new[] { Spielmenue }) && Zu(true, eigenes: null, menues: new[] { Spielmenue }), "Menü darüber");
            Pruefe.Wahr(!Zu(false, eigenes: Spielmenue, menues: new[] { Spielmenue }), "Tooltip aus dem Menü selbst");
        });
        yield return ("Tooltip-Schließregel: neues Fenster daneben – nur der durch Verweilen geheftete schließt", () =>
        {
            Pruefe.Wahr(Zu(false, fenster: new[] { Markt, Lager }), "Verweilen");
            Pruefe.Wahr(!Zu(true, fenster: new[] { Markt, Lager }), "bewusst bleibt");
            Pruefe.Wahr(Zu(false, eigenes: null, fenster: new[] { Markt, Lager }) && !Zu(true, eigenes: null, fenster: new[] { Markt, Lager }), "außerhalb");
        });
        yield return ("Tooltip-Schließregel: verdeckt ein Fenster das eigene, schließt auch der bewusste", () =>
            Pruefe.Wahr(Zu(true, fenster: new[] { Markt, Lager }, darueber: new[] { Lager }), "verdeckt"));
    }
}
