using Reichsgilde.Core;
using Reichsgilde.Core.Ordnung;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>Nur das Bild am Karren. Weder Personal noch Zufall der Partie werden verändert.</summary>
public static class Begleitschutzbild
{
    public enum Dienst { Keiner, Knecht, Wachmann, Soeldner }

    public static Dienst Art(string eskorte, bool wache) => wache ? Dienst.Wachmann : eskorte switch
    {
        "Normal" => Dienst.Knecht,
        "Schwer" => Dienst.Soeldner,
        _ => Dienst.Keiner,
    };

    public static int Anzahl(string eskorte, bool wache, bool verfuegbar, bool ladung,
        int passanten = 100, bool nacht = false, bool faehrt = true, bool fern = false)
    {
        if (!ladung || !verfuegbar || fern || (nacht && !faehrt) || passanten <= 0) return 0;
        return Art(eskorte, wache) switch
        {
            Dienst.Keiner => 0,
            Dienst.Soeldner when passanten > 50 => 2,
            _ => 1,
        };
    }

    public static Volk Herkunft(Volk? haus) => haus is Volk.Zwerg or Volk.Elb or Volk.Halbling ? haus.Value : Volk.Mensch;

    public static FigurRezept Rezept(string betrieb, string karren, int platz, Volk? haus, Dienst dienst)
    {
        // Eigener FNV-Schlüssel über Statist/Figurnummer. Die Länge trennt auch Namen mit „#“ eindeutig.
        var schluessel = $"Geleit#{betrieb.Length}:{betrieb}#{karren}#{platz}";
        var rolle = dienst switch
        {
            Dienst.Knecht => "Knecht",
            Dienst.Wachmann => "Torwächter",
            Dienst.Soeldner => "Söldner",
            _ => throw new ArgumentOutOfRangeException(nameof(dienst)),
        };
        var bild = FigurenBaukasten.Statist(schluessel, Herkunft(haus), false, rolle);
        return dienst switch
        {
            Dienst.Knecht => bild with { Tracht = bild.Tracht with { Schuerze = false } },
            Dienst.Soeldner => bild with { Tracht = new Trachtteile(new Farbwert(0.27f, 0.30f, 0.33f),
                Kopfbedeckung.Eisenhut, Last.Keine, Kopffarbe: new Farbwert(0.45f, 0.45f, 0.48f)) },
            _ => bild,
        };
    }

    public static string Name(int nummer, IReadOnlyList<string> vornamen, IReadOnlyList<string> familiennamen) =>
        vornamen.Count == 0 || familiennamen.Count == 0 ? "" :
        $"{vornamen[nummer % vornamen.Count]} {familiennamen[nummer / vornamen.Count % familiennamen.Count]}";

    public static string Wachname(Karren karren, IEnumerable<Wachstand> plan) =>
        plan.FirstOrDefault(e => e.Ort == Wachort.Geleit && ReferenceEquals(e.Karren, karren))?.Arbeiter.Name ?? "";
}
