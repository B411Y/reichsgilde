namespace Reichsgilde.Core.Mehrspieler;

/// <summary>
/// Einer oder mehrere Zuhörer des Kerns (Oberfläche, Darstellung, Ton) haben geworfen. Der Stand der Partie ist in Ordnung, sie kann weiterlaufen.
///
/// Der Kern ruft seine Ereignisse mitten im Rechnen auf – eine Meldung etwa, während ein Karren verkauft. Wirft dort ein Zuhörer, bräche die
/// Spielminute halb gerechnet ab, und das nächste Bild rechnete sie noch einmal: Dieser eine Rechner liefe von da an anders als die übrigen. Welche
/// Tafel gerade offen ist, ist aber auf jedem Rechner verschieden. Darum fängt der Kern den Fehler hier auf, rechnet zu Ende und gibt ihn
/// erst danach weiter, als <see cref="ZuhoererAusnahme"/> (<see cref="Simulation.Tick"/>, <see cref="Befehlsbote"/>) – verschluckt wird nichts. Was der
/// Kern selbst nach einem Ereignis tun muss, ruft er direkt auf: Ein Fehler darin ist ein Kernfehler und bricht wie jeder andere ab.
/// </summary>
public sealed class ZuhoererAusnahme : Exception
{
    internal ZuhoererAusnahme(IReadOnlyList<Exception> fehler)
        : base(fehler.Count == 1 ? fehler[0].Message : $"{fehler[0].Message} (und {fehler.Count - 1} weitere Fehler)", fehler[0]) => Fehler = fehler;

    /// <summary>Alle Fehler in der Reihenfolge, in der sie auftraten; der erste ist auch <see cref="Exception.InnerException"/>.</summary>
    public IReadOnlyList<Exception> Fehler { get; }
}

/// <summary>Die Ablage der aufgefangenen Fehler (eine je Partie), siehe <see cref="ZuhoererAusnahme"/>.</summary>
internal sealed class Zuhoererfehler
{
    private List<Exception> _fehler = new();

    /// <summary>Merkt sich den Fehler (hat ein Zuhörer selbst einen Befehl geschickt, dessen Zuhörer warfen: jeden davon einzeln).</summary>
    public void Merken(Exception fehler)
    {
        if (fehler is ZuhoererAusnahme mehrere) _fehler.AddRange(mehrere.Fehler);
        else _fehler.Add(fehler);
    }

    /// <summary>Wirft alles Gemerkte als eine <see cref="ZuhoererAusnahme"/> – danach ist nichts mehr gemerkt. Ohne Fehler geschieht nichts.</summary>
    public void Werfen()
    {
        if (_fehler.Count == 0) return;
        var fehler = _fehler;
        _fehler = new();
        throw new ZuhoererAusnahme(fehler);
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
