using Godot;

namespace Reichsgilde;

/// <summary>
/// Alle sichtbaren Netze der Stadt einsammeln, verteilt über mehrere Bilder – ein Teil der <c>partial class Stadtansicht</c>. Gebraucht von der Dachsuche der
/// Vögel (Stadtansicht.Voegel.cs) und den Wandplätzen der Katzen (Stadtansicht.Tiere.cs), die vorher in einem Bild durch den ganzen Baum gingen.
/// <list type="bullet">
/// <item><b>Pause</b>: Beide Aufrufer arbeiten nur, wenn das Spiel läuft; danach geht es an derselben Stelle weiter.</item>
/// <item><b>Bau und Abriss währenddessen</b>: Lage und Hülle werden beim Lesen gemerkt, freigegebene Knoten vor jedem Zugriff aussortiert. Was zu spät kommt, findet der nächste Durchlauf.</item>
/// <item><b>Laden und Szenenwechsel</b>: Die Arbeit gehört der Stadtansicht und endet mit ihr; es gibt keinen Nebenfaden.</item>
/// </list>
/// </summary>
public partial class Stadtansicht
{
    /// <summary>Ein sichtbares Netz mit Lage und Hülle in der Welt, wie sie beim Lesen waren.</summary>
    private readonly record struct Stadtnetz(Mesh Netz, Transform3D Lage, Aabb Huelle);

    /// <summary>So lange (Millisekunden) arbeitet eine verteilte Suche je Bild (mindestens ein Schritt).</summary>
    private const double NetzsucheZeit = 1.0;

    /// <summary>
    /// Die sichtbaren Netze in der Reihenfolge von <c>FindChildren</c>, ohne die Äste <paramref name="ohne"/> (direkte Kinder der Stadtansicht).
    /// <c>null</c> heißt nur: ein Schritt ist getan, hier darf das Bild enden.
    /// </summary>
    private IEnumerable<Stadtnetz?> StadtnetzeSammeln(params Node?[] ohne)
    {
        var gang = Baumgang.Haeppchen<Node>(this, k => IsInstanceValid(k) && Array.IndexOf(ohne, k) < 0, k => k.GetChildCount(true), k => k.GetChildren(true),
            k => k.FindChildren("*", nameof(MeshInstance3D), true, false), 8);
        foreach (var haeppchen in gang)
        {
            yield return null;
            foreach (var knoten in haeppchen)
            {
                if (!IsInstanceValid(knoten) || knoten is not MeshInstance3D teil) continue;
                if (teil.Mesh is not { } netz || !teil.IsVisibleInTree()) { yield return null; continue; }
                var lage = teil.GlobalTransform;
                yield return new Stadtnetz(netz, lage, lage * netz.GetAabb());
            }
        }
    }

    /// <summary>Führt eine Arbeit in Schritten höchstens <paramref name="ms"/> Millisekunden weiter (mindestens einen Schritt); <c>true</c>, wenn sie fertig ist.</summary>
    private static bool SchritteTun(IEnumerator<int> arbeit, double ms)
    {
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        do
            if (!arbeit.MoveNext()) return true;
        while (uhr.Elapsed.TotalMilliseconds < ms);
        return false;
    }
}
