using Ziel = Reichsgilde.EscOrdnung.Ziel;

namespace Reichsgilde.Core.Tests;

/// <summary>Esc schließt genau eins, und zwar das oberste.</summary>
public static class EscOrdnungTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Esc: Einstellungen vor Spielmenü, Hilfe und Lexikon", () =>
            Pruefe.Gleich(Ziel.Einstellungen, EscOrdnung.Oben(true, true, true, true)));
        yield return ("Esc: Spielmenü vor Hilfe, Hilfe vor Lexikon", () =>
        {
            Pruefe.Gleich(Ziel.Spielmenue, EscOrdnung.Oben(false, true, true, true));
            Pruefe.Gleich(Ziel.Hilfe, EscOrdnung.Oben(false, false, true, true));
            Pruefe.Gleich(Ziel.Lexikon, EscOrdnung.Oben(false, false, false, true));
        });
        yield return ("Esc: ohne Menü sind Rückfrage und Fenster dran", () =>
            Pruefe.Gleich(Ziel.Darunter, EscOrdnung.Oben(false, false, false, false)));
    }
}
