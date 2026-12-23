using System.Runtime.ExceptionServices;

namespace Reichsgilde.Core.Mehrspieler;

/// <summary>
/// Hält Fehler der Zuhörer (Oberfläche, Darstellung, Ton) vom Kern fern.
///
/// Der Kern ruft seine Ereignisse mitten im Rechnen auf – eine Meldung etwa, während ein Karren verkauft. Wirft dort ein Zuhörer, bräche die
/// Spielminute halb gerechnet ab, und das nächste Bild rechnete sie noch einmal: Dieser eine Rechner liefe von da an anders als die übrigen. Welche
/// Tafel gerade offen ist, ist aber auf jedem Rechner verschieden. Darum fängt der Kern den Fehler hier auf, rechnet zu Ende und gibt den ersten
/// erst danach weiter (<see cref="Simulation.Tick"/>, <see cref="Befehlsbote"/>) – verschluckt wird nichts.
/// </summary>
internal sealed class Zuhoererfehler
{
    private ExceptionDispatchInfo? _erster;

    /// <summary>Merkt sich den Fehler, wenn es der erste ist.</summary>
    public void Merken(Exception fehler) => _erster ??= ExceptionDispatchInfo.Capture(fehler);

    /// <summary>Der erste gemerkte Fehler (oder null) – danach ist nichts mehr gemerkt.</summary>
    public ExceptionDispatchInfo? Nehmen()
    {
        var fehler = _erster;
        _erster = null;
        return fehler;
    }

    /// <summary>Ruft jeden Zuhörer des Ereignisses auf, auch wenn ein anderer wirft.</summary>
    public void Rufen(Action? ereignis)
    {
        if (ereignis is null) return;
        foreach (var zuhoerer in ereignis.GetInvocationList())
            try { ((Action)zuhoerer)(); }
            catch (Exception fehler) { Merken(fehler); }
    }

    /// <inheritdoc cref="Rufen(Action?)"/>
    public void Rufen<T>(Action<T>? ereignis, T wert)
    {
        if (ereignis is null) return;
        foreach (var zuhoerer in ereignis.GetInvocationList())
            try { ((Action<T>)zuhoerer)(wert); }
            catch (Exception fehler) { Merken(fehler); }
    }

    /// <inheritdoc cref="Rufen(Action?)"/>
    public void Rufen<T1, T2>(Action<T1, T2>? ereignis, T1 eins, T2 zwei)
    {
        if (ereignis is null) return;
        foreach (var zuhoerer in ereignis.GetInvocationList())
            try { ((Action<T1, T2>)zuhoerer)(eins, zwei); }
            catch (Exception fehler) { Merken(fehler); }
    }

    /// <inheritdoc cref="Rufen(Action?)"/>
    public void Rufen<T1, T2, T3>(Action<T1, T2, T3>? ereignis, T1 eins, T2 zwei, T3 drei)
    {
        if (ereignis is null) return;
        foreach (var zuhoerer in ereignis.GetInvocationList())
            try { ((Action<T1, T2, T3>)zuhoerer)(eins, zwei, drei); }
            catch (Exception fehler) { Merken(fehler); }
    }
}
