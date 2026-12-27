namespace Reichsgilde;

/// <summary>
/// Was Esc zuerst schließt: das, was sichtbar oben liegt. Menüs, Hilfe und Lexikon liegen über allen Fenstern und Rückfragen
/// und haben keinen Fensterrahmen; erst danach sind die Rückfrage und die Fenster dran (<c>Fensterrahmen.ObersteSchliessen</c>).
/// Ohne Godot, damit prüfbar.
/// </summary>
public static class EscOrdnung
{
    public enum Ziel { Einstellungen, Spielmenue, Hilfe, Lexikon, Darunter }

    public static Ziel Oben(bool einstellungen, bool spielmenue, bool hilfe, bool lexikon) =>
        einstellungen ? Ziel.Einstellungen : spielmenue ? Ziel.Spielmenue : hilfe ? Ziel.Hilfe : lexikon ? Ziel.Lexikon : Ziel.Darunter;
}
