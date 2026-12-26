namespace Reichsgilde;

/// <summary>
/// Läuft einen Baum in Häppchen ab, damit der Aufrufer die Arbeit über mehrere Bilder verteilen kann. Die Reihenfolge ist die eines vollständigen Durchlaufs
/// (erst der Knoten, dann seine Kinder von vorn nach hinten), wie bei <c>FindChildren</c>. Knoten mit vielen Kindern werden aufgeteilt, kleine Äste am Stück
/// geholt. Zwischen zwei Häppchen darf sich der Baum ändern: Was nicht mehr gilt, fällt heraus; was in einen schon gelesenen Ast kommt, fehlt bis zum nächsten Mal.
/// Ohne Godot, damit ein Test es prüfen kann (BaumgangTests.cs). Benutzt von Stadtansicht.Netzsuche.cs.
/// </summary>
public static class Baumgang
{
    /// <param name="wurzel">Der Anfang; er selbst kommt nicht vor.</param>
    /// <param name="gilt">Gibt es den Knoten noch, und soll sein Ast gelesen werden?</param>
    /// <param name="kinderzahl">Zahl der direkten Kinder.</param>
    /// <param name="kinder">Die direkten Kinder in ihrer Reihenfolge.</param>
    /// <param name="darunter">Alles unter einem Knoten in der Reihenfolge des vollständigen Durchlaufs (darf schon gefiltert sein).</param>
    /// <param name="astgroesse">Bis zu so vielen Kindern wird ein Ast am Stück geholt.</param>
    public static IEnumerable<List<T>> Haeppchen<T>(T wurzel, Func<T, bool> gilt, Func<T, int> kinderzahl, Func<T, IEnumerable<T>> kinder,
        Func<T, IEnumerable<T>> darunter, int astgroesse)
    {
        var stapel = new Stack<T>();
        Auflegen(wurzel);
        while (stapel.Count > 0)
        {
            var knoten = stapel.Pop();
            if (!gilt(knoten)) continue;
            var haeppchen = new List<T> { knoten };
            var zahl = kinderzahl(knoten);
            if (zahl > astgroesse) Auflegen(knoten);
            else if (zahl > 0) haeppchen.AddRange(darunter(knoten));
            yield return haeppchen;
        }

        void Auflegen(T knoten)
        {
            var liste = kinder(knoten).ToList();
            for (var i = liste.Count - 1; i >= 0; i--) stapel.Push(liste[i]);
        }
    }
}
