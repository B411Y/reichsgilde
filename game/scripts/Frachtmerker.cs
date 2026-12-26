namespace Reichsgilde;

/// <summary>
/// Die Ladung, die „Karren schicken“ für die Karrenfahrt vorschlägt (geladen wird erst beim Losschicken). Sie gilt bis zum nächsten Öffnen der
/// Tafel ohne Vorbereitung. Beim „Ziel im Bild wählen“ geht die Tafel zu und drinnen wieder auf – dabei muss sie bleiben, sonst fuhr der Karren
/// leer. Ohne Godot, damit die Tests sie prüfen (<c>KarrenFahrtAnzeige</c>).
/// </summary>
public sealed class Frachtmerker
{
    private bool _behalten;

    public (string Schluessel, string? Ware, int Menge)? Fracht { get; set; }

    /// <summary>„Karren schicken“: diese Ladung vorschlagen (ohne <paramref name="ware"/>: der Karren fährt, wie er ist).</summary>
    public void Vorbereiten(string schluessel, string? ware, int menge)
    {
        Fracht = ware is null ? null : (schluessel, ware, menge);
        _behalten = true;
    }

    /// <summary>Die Tafel geht nach der Wahl im Bild gleich wieder auf: die Ladung bleibt.</summary>
    public void Behalten() => _behalten = true;

    /// <summary>Die Tafel öffnet: Ohne Vorbereitung gilt keine alte Ladung.</summary>
    public void Oeffnen()
    {
        if (!_behalten) Fracht = null;
        _behalten = false;
    }
}
