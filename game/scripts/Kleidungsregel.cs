using System.Collections.Generic;

namespace Reichsgilde;

/// <summary>Was in der Zeit fürs Nachbacken als Nächstes drankommt.</summary>
public enum Nachbackarbeit { Nichts, Koerper, Kleidung, Ablegen }

/// <summary>Regeln für die Stadtkleidung in kleinen Schritten (Stadtansicht.Einkleiden.cs). Ohne Godot, damit ein Test sie prüft (KleiderAblageTests.cs).</summary>
public static class Kleidungsregel
{
    /// <summary>So viele fertige Sätze dürfen im Spiel höchstens auf die Platte warten (je bis 4,5 MB), dann geht das Schreiben dem Rechnen vor.</summary>
    public const int WartendHoechstens = 4;

    /// <summary>Alle Arbeiten teilen sich eine Zeit je Bild: erst Körper, dann Kleidung, zuletzt die Platte. Hinter dem Ladebild wird nichts abgelegt, das Laden dauert sonst länger.</summary>
    public static Nachbackarbeit Naechste(bool koerper, bool kleidung, int wartend, bool ladebild) =>
        !ladebild && wartend >= WartendHoechstens ? Nachbackarbeit.Ablegen
        : koerper ? Nachbackarbeit.Koerper : kleidung ? Nachbackarbeit.Kleidung : wartend > 0 && !ladebild ? Nachbackarbeit.Ablegen : Nachbackarbeit.Nichts;

    /// <summary>
    /// Darf jetzt ein Nahkörper entstehen? Eine Art mit Stadtkleidung bekommt ihn nur in einer Haltung, in der sie sie trägt, und erst mit fertigem Satz.
    /// Sonst stünde er in Wäsche da, spätestens bei der nächsten freien Bewegung.
    /// </summary>
    public static bool DarfNah(bool artHatKleid, bool traegtJetzt, bool satzDa) => !artHatKleid || traegtJetzt && satzDa;
}

/// <summary>Gescheiterte Sätze: ein zweiter Versuch, danach ist Schluss, und die Figuren bleiben am Arbeitsmodell.</summary>
public sealed class Fehlversuche<T> where T : notnull
{
    private const int Hoechstens = 2;
    private readonly Dictionary<T, int> _zahl = new();

    /// <summary>Merkt einen Fehlschlag; true, wenn es noch einen Versuch gibt.</summary>
    public bool Nochmal(T satz) => (_zahl[satz] = _zahl.GetValueOrDefault(satz) + 1) < Hoechstens;
    public bool Schon(T satz) => _zahl.ContainsKey(satz);
    public bool Aufgegeben(T satz) => _zahl.GetValueOrDefault(satz) >= Hoechstens;
    public void Aufgeben(T satz) => _zahl[satz] = Hoechstens;
}

/// <summary>Warteschlange der Kleidersätze: Worauf eine Figur schon wartet, geht vor; sonst in der Reihenfolge der Anforderung. Jeder Satz steht höchstens einmal darin.</summary>
public sealed class Kleidungsreihe<T> where T : notnull
{
    private readonly LinkedList<T> _dringend = new(), _vorrat = new();

    public int Anzahl => _dringend.Count + _vorrat.Count;

    public void Anfordern(T satz, bool dringend)
    {
        if (_dringend.Contains(satz) || !dringend && _vorrat.Contains(satz)) return;
        if (dringend) _vorrat.Remove(satz);
        (dringend ? _dringend : _vorrat).AddLast(satz);
    }

    /// <summary>Nach ganz vorn, für die Figur, die am nächsten steht. Was nicht (mehr) ansteht, bleibt draußen.</summary>
    public void Vorziehen(T satz)
    {
        if (Entfernen(satz)) _dringend.AddFirst(satz);
    }

    public bool Entfernen(T satz) => _dringend.Remove(satz) || _vorrat.Remove(satz);

    public bool Naechster(out T satz)
    {
        var reihe = _dringend.Count > 0 ? _dringend : _vorrat;
        satz = reihe.First is { } erster ? erster.Value : default!;
        if (reihe.Count == 0) return false;
        reihe.RemoveFirst();
        return true;
    }
}
