/// <summary>Textvergleiche von JSON mit systemabhängigen Umbrüchen. Byteprüfungen und Prüfsummen bleiben separat.</summary>
static class TestJson
{
    // Nur echte CR/LF vereinheitlichen. Escape-Folgen und Unicode-Zeichen in JSON-Werten sind Nutzdaten.
    public static string MitLf(string text) => text.Replace("\r\n", "\n").Replace('\r', '\n');

    public static void Gleich(string erwartet, string erhalten)
    {
        if (erwartet == erhalten) return;
        var a = MitLf(erwartet);
        var b = MitLf(erhalten);
        if (a == b) return;

        var links = a.Split('\n');
        var rechts = b.Split('\n');
        var i = 0;
        while (i < links.Length && i < rechts.Length && links[i] == rechts[i]) i++;
        throw new Exception($"JSON weicht in Zeile {i + 1} ab:\n  {links.ElementAtOrDefault(i) ?? "(Ende)"}\n  {rechts.ElementAtOrDefault(i) ?? "(Ende)"}");
    }
}
