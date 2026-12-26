using Reichsgilde.Core.Glaube;

namespace Reichsgilde;

/// <summary>Nur Darstellung, ohne Godot: Welche Einrichtung zeigt der Dom bei diesem Stadtglauben?</summary>
internal static class Domeinrichtung
{
    /// <param name="aktiv">Läuft das Glaubensmodul? Ohne ist der Dom katholisch.</param>
    /// <param name="stadtglaube">null: Glaubensfreiheit (Simultankirche mit beiden christlichen Tischen).</param>
    public static (bool Katholisch, bool Evangelisch, bool Simultan, bool Ahtnisch) Zeigt(bool aktiv, Konfession? stadtglaube)
    {
        if (!aktiv) return (true, false, false, false);
        if (stadtglaube is null) return (true, true, true, false);
        return (stadtglaube == Konfession.Katholisch, stadtglaube == Konfession.Evangelisch, false,
            stadtglaube is Konfession.Altahtnisch or Konfession.Neuahtnisch);
    }
}
