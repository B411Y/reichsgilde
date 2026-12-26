using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Worin eine Ware im Lager eines Raummodells liegt: Reisekiste oder Nagelkiste mit eingebranntem Zeichen, Eisen als Stangenbündel, sonst der farbige Quader wie
/// bisher. Die Kiste folgt der <see cref="Warenwertigkeit.Stufe"/>. Eine Kiste bekommt nur, wessen Zeichenbild (<c>brand_&lt;ware&gt;.png</c>) vorhanden ist;
/// eine Warenliste gibt es nicht. Ohne Godot, damit die Tests sie nutzen (WarenbehaelterTests.cs). Die Netze stellt <c>Stadtansicht.Warenkisten.cs</c> auf.
/// </summary>
/// <param name="Name">Anfang der Modelldateien unter <c>assets/modelle/innen/</c>, leer beim Quader.</param>
/// <param name="Lage">Höhe einer Lage im Stapel (Meter).</param>
/// <param name="Sockel">Höhe des Modellursprungs der untersten Lage über dem Boden (Meter): bei Kiste und Quader die Mitte, beim Stangenbündel die Unterkante.</param>
public sealed record Warenbehaelter(string Name, float Lage, float Sockel)
{
    /// <summary>Wie viele Stücke eine Lage bilden: zwei Stangenbündel liegen nebeneinander, das hintere gewendet.</summary>
    public int Stueck { get; init; } = 1;

    /// <summary>Trägt der Behälter das eingebrannte Zeichen der Ware?</summary>
    public bool MitZeichen { get; init; } = true;

    /// <summary>Drehung (Grad) der geraden und der ungeraden Lagen.</summary>
    public (float Gerade, float Ungerade) Drehung { get; init; } = (2f, -3f);

    /// <summary>Seitlicher Versatz der Lagen, abwechselnd nach rechts und links (Meter).</summary>
    public float Versatz { get; init; } = 0.02f;

    /// <summary>Der farbige Quader: 42 cm hoch, mit 4 cm Luft je Lage.</summary>
    public static readonly Warenbehaelter Quader = new("", 0.46f, 0.23f);

    /// <summary>Die verschnürte Kiste der schlichten Waren (Stufe 0); die Kisten stehen ohne Luft aufeinander.</summary>
    public static readonly Warenbehaelter Reisekiste = new("reisekiste", 0.42f, 0.21f);

    /// <summary>Die Nagelkiste der guten Waren (Stufe 1).</summary>
    public static readonly Warenbehaelter Nagelkiste = new("nagelkiste", 0.42f, 0.21f);

    /// <summary>
    /// Das Eisen: Stangenbündel mit Kupferstreifen und Schnur, zwei je Lage. Die Lagen sind weniger verdreht als die Kisten, damit die Unterleghölzer neben der
    /// Bindung aufliegen und nicht hineindrücken.
    /// </summary>
    public static readonly Warenbehaelter Eisenbuendel = new("eisenbuendel", 0.17f, 0f) { Stueck = 2, MitZeichen = false, Drehung = (1.5f, -1.5f), Versatz = 0.008f };

    /// <summary>Abstand der beiden Bündel einer Lage von der Mitte des Stapels (Meter).</summary>
    public const float BuendelAbstand = 0.151f;

    private const string Ordner = "res://assets/modelle/innen/";

    /// <summary>Behälter einer Ware; <paramref name="vorhanden"/> sagt, ob es eine Datei (<c>res://…</c>) gibt. Fehlt eine, bleibt es beim Quader.</summary>
    public static Warenbehaelter Fuer(Wirtschaftsdaten daten, string ware, Func<string, bool> vorhanden)
    {
        if (ware == "Eisen") return Eisenbuendel.Dateien(ware).All(vorhanden) ? Eisenbuendel : Quader; // Stangenbündel, nicht in Kisten (Nutzer 26.12.2026)
        var kiste = Warenwertigkeit.Stufe(daten, ware) switch
        {
            0 => Reisekiste,
            1 => Nagelkiste,
            _ => Quader, // Eichenkiste (2) und Truhe (3) sind noch nicht eingebaut
        };
        return kiste.HatModell && kiste.Dateien(ware).All(vorhanden) ? kiste : Quader;
    }

    public bool HatModell => Name != "";

    /// <summary>Modell für <c>Stadtansicht.Modell</c> (ohne Ordner und Endung): <paramref name="teil"/> <c>a</c> oder <c>b</c> ist die Farbfassung.</summary>
    public string Modell(string teil) => $"innen/{Name}_{teil}";

    /// <summary>Das Brandzeichen einer Ware (Farbe und Deckung).</summary>
    public static string Zeichen(string ware) => $"{Ordner}brand_{Warenwertigkeit.Schluessel(ware)}.png";

    /// <summary>Die Normalkarte dazu: der Brand liegt vertieft im Holz.</summary>
    public static string ZeichenNormale(string ware) => $"{Ordner}brand_{Warenwertigkeit.Schluessel(ware)}_normal.png";

    /// <summary>Alles, was es für diesen Behälter mit dieser Ware geben muss.</summary>
    public IEnumerable<string> Dateien(string ware) =>
        (MitZeichen ? new[] { Zeichen(ware), ZeichenNormale(ware) } : Array.Empty<string>()).Concat(new[] { "a", "b" }.Select(teil => $"res://assets/modelle/{Modell(teil)}.glb"));

    /// <summary>Höhe des Modellursprungs der Lage <paramref name="lage"/> (0 = unterste) über dem Boden, siehe <c>Sockel</c>.</summary>
    public float Mitte(int lage) => Sockel + lage * Lage;

    /// <summary>Seitlicher Versatz (Meter) und Drehung (Grad) einer Lage; <paramref name="gerade"/>: genau ausgerichtet, siehe <see cref="ZuEng"/>.</summary>
    public (float Versatz, float Drehung) Stellung(int lage, bool gerade) =>
        gerade ? (0, 0) : lage % 2 == 0 ? (Versatz, Drehung.Gerade) : (-Versatz, Drehung.Ungerade);

    /// <summary>Wo ein Stück in seiner Lage liegt: quer zur Mitte (Meter) und Drehung (Grad). Von zwei Bündeln liegt das erste vorn, das zweite gewendet dahinter.</summary>
    public (float Quer, float Drehung) StueckStellung(int stueck) => Stueck == 1 ? (0, 0) : stueck == 0 ? (BuendelAbstand, 0) : (-BuendelAbstand, 180);

    /// <summary>
    /// Müssen zwei Stapel in diesem Abstand ihrer Plätze (Meter, entlang und quer) beide gerade stehen? Nur, wenn einer davon Stangenbündel trägt: Deren Lagen
    /// sind flacher als die der Kisten, darum liegen verschieden gedrehte Lagen auf gleicher Höhe und stießen bei 80 cm Abstand (Keller des Predigers) aneinander.
    /// </summary>
    public static bool ZuEng(Warenbehaelter a, Warenbehaelter b, float laengs, float quer) =>
        (a == Eisenbuendel || b == Eisenbuendel) && Math.Abs(laengs) < 0.84f && Math.Abs(quer) < 0.66f;

    /// <summary>Höhe des Schilds über einem Stapel aus so vielen Kisten.</summary>
    public float Schild(int kisten) => 0.55f + kisten * Lage;

    /// <summary>
    /// Die Waren, deren Stapel zu prüfen sind, jede einmal: erst Zutaten, dann das Produkt, dann was sonst im Lager liegt, zuletzt die schon stehenden Stapel.
    /// Eine ganz entnommene Ware fehlt im Lager des Betriebs; ohne die stehenden Stapel bliebe ihrer sichtbar und anklickbar.
    /// </summary>
    public static List<string> Stapelwaren(IEnumerable<string> zutaten, string produkt, IEnumerable<string> lager, IEnumerable<string> stehend) =>
        zutaten.Append(produkt).Concat(lager).Concat(stehend).Where(x => !string.IsNullOrEmpty(x)).Distinct().ToList();

    /// <summary>Farbfassung (0 oder 1) fest nach Lagerplatz und Lage: Übereinander und nebeneinander wechselt sie, ohne Zufall.</summary>
    public static int Fassung(int platz, int lage) => (platz + lage) % 2;
}
