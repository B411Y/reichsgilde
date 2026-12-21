using Reichsgilde;

/// <summary>Das Transportmenü einer Umlandgrube schloss sich sofort (InnenTafel blendete alles außerhalb der Stadt aus, Befund W-3 Paket 6).</summary>
static class TafelRegelTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Tafeln: Karren-Tafeln bleiben auch für Umlandbetriebe offen, Innenraum-Tafeln nur in der Stadt; verkauft schließt jede", () =>
        {
            Pruefe.Wahr(TafelRegel.BleibtOffen(karrenTafel: true, inDerStadt: false, gibtEs: true), "Transport der Grube");
            Pruefe.Wahr(TafelRegel.BleibtOffen(karrenTafel: true, inDerStadt: true, gibtEs: true), "Transport der Werkstatt");
            Pruefe.Wahr(!TafelRegel.BleibtOffen(karrenTafel: false, inDerStadt: false, gibtEs: true), "Innenraum im Umland");
            Pruefe.Wahr(TafelRegel.BleibtOffen(karrenTafel: false, inDerStadt: true, gibtEs: true), "Innenraum in der Stadt");
            Pruefe.Wahr(!TafelRegel.BleibtOffen(karrenTafel: true, inDerStadt: false, gibtEs: false), "verkauft");
        });
    }
}
