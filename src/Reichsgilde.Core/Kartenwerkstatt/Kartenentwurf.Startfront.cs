using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Partie;

namespace Reichsgilde.Core.Kartenwerkstatt;

// ═════════════════════════════════════════════════════════════════════════════
//  Die Startgebäude der Kapazitätsprüfung an den Straßenfronten (Kern-Patch zu den Häuserzeilen, 11.12.2026)
//
//  Seit dem 08.12.2026 beginnen die Häuser einer Partie an den Straßenfronten im Stadtinneren (Partie/Startortlos.cs). Die Kapazitätsprüfung
//  setzte ihre Startgebäude weiter auf das freie 2-m-Raster und konnte deshalb mehr Häuser zählen als die Partie (Greybox: 5 Startwerkstätten
//  auf dem Raster, 4 Häuser an den Fronten). Jetzt fragt sie hier nach der dichten Aufstellung des Startortloses: dieselbe Rechnung, dieselbe
//  Zahl wie Startortlos.Haeuser.
//
//  Die Rechnung ist teuer (Karte schreiben und lesen, Fronten, Stellen für Wohnhaus und Werkstatt; Köln, Release: in den ersten vier bis
//  sechs Läufen eines Prozesses 250–430 ms, danach – wenn die Laufzeit die Rechnung optimiert hat – 28–50 ms). Darum
//    • merkt der Entwurf das Ergebnis, bis sich etwas ändert, wovon die Fronten abhängen (Gebäude, Wege, Bauzonen, Lage-Gebiete, Mauern,
//      Startbelegung, Wirtschaftsdaten) – Boden, Gelände, Natur, Felsen und Wasser ändern sie nicht (die Fronten kennen keine Höhen),
//    • läuft sie in vier Häppchen (schreiben, lesen, Fronten, Stellen), damit die Kartenwerkstatt zwischen ihnen ein Bild zeichnen kann.
//
//  Ohne Wirtschaftsdaten, ohne Abschnitt „zeilen“, wenn der Kern die Karte nicht liest oder die Rechnung an einer Ausnahme scheitert, gibt es
//  kein Ergebnis (null): Dann setzt die Kapazitätsprüfung die Startgebäude wie bisher auf das Raster.
// ═════════════════════════════════════════════════════════════════════════════

public sealed partial class Kartenentwurf
{
    /// <summary>Das gemerkte Ergebnis (<see cref="Startfrontrechnung"/>); <c>Gerechnet</c> falsch: noch nicht oder nicht mehr gültig.</summary>
    private (bool Gerechnet, IReadOnlyList<Startflaechen>? Flaechen) _startfront;

    /// <summary>Ein angefangener Lauf der <see cref="StartfrontSchritte"/>.</summary>
    private IEnumerator<string>? _startfrontLauf;

    /// <summary>Wie oft die Startfronten wirklich gerechnet wurden (nicht aus dem Zwischenspeicher) – für Tests.</summary>
    internal int StartfrontLaeufe { get; private set; }

    /// <summary>
    /// Die Flächen der Startgebäude an den Straßenfronten: je Haus, das auf dieser Karte beginnen kann (höchstens
    /// <see cref="Partiebesetzung.HoechstensHoefe"/>), sein Wohnhaus und seine Werkstatt – die dichte Aufstellung des Startortloses
    /// (<see cref="Startortlos.DichteFlaechen"/>). Null, wenn nicht an Fronten begonnen wird (keine Daten, kein Abschnitt „zeilen“, kein Bauwesen)
    /// oder der Kern die Karte nicht liest. Aus dem Zwischenspeicher, bis sich ändert, wovon die Fronten abhängen (siehe Kopf).
    /// </summary>
    internal IReadOnlyList<Startflaechen>? Startfrontrechnung()
    {
        foreach (var _ in StartfrontSchritte()) { }
        return _startfront.Flaechen;
    }

    /// <summary>Rechnet die <see cref="Startfrontrechnung"/> in Häppchen (jedes Element ein Stück, sein Wert der Name des Teils); ist sie gemerkt, endet die Folge sofort.</summary>
    internal IEnumerable<string> StartfrontSchritte()
    {
        while (!_startfront.Gerechnet)
        {
            _startfrontLauf ??= StartfrontLauf().GetEnumerator();
            bool weiter;
            try
            {
                weiter = _startfrontLauf.MoveNext();
            }
            catch
            {
                _startfrontLauf = null; // nach einer Ausnahme ist der Lauf tot
                throw;
            }
            if (!weiter)
            {
                _startfrontLauf = null;
                yield break;
            }
            yield return _startfrontLauf.Current;
        }
    }

    private IEnumerable<string> StartfrontLauf()
    {
        const string teil = "Kapazität: Startorte an den Fronten";
        if (_wirtschaftsdaten is not { Zeilen: not null } daten)
        {
            _startfront = (true, null);
            yield break;
        }
        StartfrontLaeufe++;
        // Die Karte, wie der Kern sie liest – ohne die Höhen (die Fronten und das Bauwesen fragen sie nicht; das Schreiben der Höhen kostet in Köln 50 ms)
        // Jedes Stück fängt jede Ausnahme (wie Startnetz und Ladeprobe über Geschuetzt): Ein halb fertiger Entwurf darf die Kartenprüfung und die
        // Kartenwerkstatt nicht abbrechen. Dann gibt es kein Ergebnis (null), und die Startgebäude stehen wie bisher auf dem Raster.
        string? text = null;
        var ok = Versuch(() =>
        {
            var knoten = ZuJsonKnoten();
            knoten.Remove("hoehen");
            text = knoten.ToJsonString();
        });
        yield return teil;
        Stadtkarte? karte = null;
        ok = ok && Versuch(() => karte = Stadtkarte.AusJson(text!, Katalog));
        yield return teil;
        if (!ok || karte is null || !Startortlos.IstAktiv(karte, daten))
        {
            _startfront = (true, null); // der Kern liest die Karte nicht (Regelfehler; die Prüfung meldet das an anderer Stelle) oder baut hier nicht
            yield break;
        }
        // die Straßenfronten (in Köln knapp die Hälfte der Zeit) – einmal je Karte, das Los fragt sie gleich wieder
        if (!Versuch(() => _ = karte.Fronten))
        {
            _startfront = (true, null);
            yield break;
        }
        yield return teil;
        IReadOnlyList<Startflaechen>? flaechen = null;
        _startfront = (true, Versuch(() => flaechen = Startortlos.DichteFlaechen(karte, daten)) ? flaechen : null);
        yield return teil;
    }

    /// <summary>Führt ein Stück der Rechnung aus; falsch nach einer Ausnahme (gleich welcher Art).</summary>
    private static bool Versuch(Action tun)
    {
        try
        {
            tun();
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>Das gemerkte Ergebnis gilt nicht mehr (auch ein halber Lauf fängt neu an).</summary>
    private void StartfrontVerwerfen() => (_startfront, _startfrontLauf) = (default, null);
}
