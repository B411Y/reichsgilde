namespace Reichsgilde;

/// <summary>
/// Wann ein festgehefteter Tooltip von selbst schließt. Ohne Godot, damit die Tests sie nutzen (TooltipSchliessRegelTests.cs); Fenster und Menüs
/// sind hier nur ihre Kennungen. „Damals“ ist der Stand beim Festheften.
/// </summary>
public static class TooltipSchliessRegel
{
    /// <param name="bewusst">Mit T, mittlerer Maustaste oder Klick festgeheftet (nicht durch Verweilen).</param>
    /// <param name="eigenes">Fenster oder Menü, aus dem der Tooltip stammt; null für Anzeigen außerhalb jedes Fensters.</param>
    /// <param name="eigenesSichtbar">Ist es noch offen? (ohne eigenes Fenster immer wahr)</param>
    /// <param name="darueber">Fenster, die das eigene jetzt teilweise verdecken.</param>
    public static bool Schliessen(bool bewusst, ulong? eigenes, bool eigenesSichtbar,
        IReadOnlyCollection<ulong> menuesDamals, IEnumerable<ulong> menuesJetzt,
        IReadOnlyCollection<ulong> fensterDamals, IEnumerable<ulong> fensterJetzt,
        IReadOnlyCollection<ulong> darueberDamals, IEnumerable<ulong> darueber)
    {
        if (!eigenesSichtbar) return true;
        bool Neu(IEnumerable<ulong> jetzt, IReadOnlyCollection<ulong> damals) => jetzt.Any(x => x != eigenes && !damals.Contains(x));
        // Ein neues Menü liegt immer darüber; ein neues Fenster nimmt den durch Verweilen gehefteten mit, den bewussten nur, wenn es seins verdeckt
        return Neu(menuesJetzt, menuesDamals) || Neu(darueber, darueberDamals) || !bewusst && Neu(fensterJetzt, fensterDamals);
    }
}
