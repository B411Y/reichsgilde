using System.Numerics;
using System.Text.Json;

namespace Reichsgilde;

/// <summary>
/// Geprüfte Fingerhaltungen der Baukastenhand und die Reihenfolge, in der sie angefahren werden (game/daten/haende.json, geschrieben von
/// tools/modelle/haende/ausgeben.py). Kennt Godot nicht, darum prüfen HandhaltungTests genau diesen Code.
/// </summary>
/// <param name="Haltungen">Je Haltung 20 Drehungen (x, y, z, w), je Finger vier Knochen, Daumen zuerst, linke Hand.</param>
/// <param name="Zwischen">Haltungen, in die es hinein und heraus nur über eine Zwischenhaltung mit freiem Daumen geht.</param>
/// <param name="Ueber">Paare „A > B“, zwischen denen es nur über eine dritte Haltung geht, in beiden Richtungen.</param>
public sealed record Handhaltung(Dictionary<string, float[][]> Haltungen, Dictionary<string, string> Zwischen, Dictionary<string, string> Ueber)
{
    public static Handhaltung Lies(string json) => JsonSerializer.Deserialize<Handhaltung>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;

    /// <summary>
    /// Feste Regel für jede Fingerbewegung: welche Haltungen nacheinander anzufahren sind. Direkt von Ruhe in die Faust führe der Daumen durch
    /// den Zeigefinger. Alle Wege misst tools/modelle/haende/messen_wege.py.
    /// </summary>
    public string[] Weg(string von, string nach)
    {
        foreach (string h in new[] { von, nach })
            if (!Haltungen.ContainsKey(h)) throw new ArgumentException($"Handhaltung „{h}“ gibt es nicht in haende.json");
        if (von == nach) return [von];
        if ((Ueber.GetValueOrDefault($"{von} > {nach}") ?? Ueber.GetValueOrDefault($"{nach} > {von}")) is { } mitte)
            return [.. Weg(von, mitte), .. Weg(mitte, nach).Skip(1)];
        var weg = new List<string> { von };
        foreach (string? h in new[] { Zwischen.GetValueOrDefault(von), Zwischen.GetValueOrDefault(nach), nach })
            if (h is not null && h != weg[^1]) weg.Add(h);
        return [.. weg];
    }
}

/// <summary>Stand der Finger einer Figur. Eine neue Haltung ist nur über <see cref="Handhaltung.Weg"/> zu erreichen, auch mitten in einer Bewegung.</summary>
public sealed class Handfolge(Handhaltung daten)
{
    private string[] _weg = ["Ruhe"];
    private float _stelle;

    public string Ziel => _weg[^1];
    public bool Fertig => _stelle >= _weg.Length - 1;

    /// <summary>Neues Ziel. Mitten in einem Wegstück geht es erst zu dessen näherem Ende, von dort auf dem vorgeschriebenen Weg weiter.</summary>
    public void Nach(string haltung)
    {
        if (haltung == Ziel) return;
        int k = (int)_stelle;
        float s = _stelle - k;
        if (s == 0) (_weg, _stelle) = (daten.Weg(_weg[k], haltung), 0);
        else if (s < .5f) (_weg, _stelle) = ([_weg[k + 1], .. daten.Weg(_weg[k], haltung)], 1 - s);
        else (_weg, _stelle) = ([_weg[k], .. daten.Weg(_weg[k + 1], haltung)], s);
    }

    /// <summary>Um so viele Wegstücke weiter; 1 = von einer Haltung zur nächsten.</summary>
    public void Weiter(float stuecke) => _stelle = Math.Clamp(_stelle + stuecke, 0, _weg.Length - 1);

    /// <summary>Drehung je Fingerknochen gegen die Ruhelage, linke Hand; dazwischen auf dem kürzesten Weg überblendet.</summary>
    public Quaternion[] Drehungen()
    {
        int k = Math.Min((int)_stelle, Math.Max(_weg.Length - 2, 0));
        var (a, b) = (daten.Haltungen[_weg[k]], daten.Haltungen[_weg[Math.Min(k + 1, _weg.Length - 1)]]);
        return a.Select((q, i) => Quaternion.Normalize(Quaternion.Slerp(Als(q), Als(b[i]), _stelle - k))).ToArray();
    }

    private static Quaternion Als(float[] q) => Quaternion.Normalize(new Quaternion(q[0], q[1], q[2], q[3]));
}
