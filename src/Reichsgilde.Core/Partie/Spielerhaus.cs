using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Glaube;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde.Core.Partie;

/// <summary>
/// Das Haus eines Menschen in einer neuen Partie mit mehreren (Mehrspieler, <see cref="NeuePartie.Menschen"/>): alles, was jeder für sich wählt.
/// Was für alle gilt (Rivalen, Startgeld, Karte, Startwert …), steht in <see cref="NeuePartie"/> und <see cref="Partieeinstellungen"/>. Die Felder
/// bedeuten dasselbe wie dort; Name, Wappen und Beruf gibt es je Partie nur einmal.
/// </summary>
/// <param name="Wappen">Null = die erste Vorlage, die noch niemand führt.</param>
/// <param name="ZugWurf">Wie <see cref="NeuePartie.ZugWurf"/>, aber jeder Platz hat eigene Würfe (<see cref="Partiebesetzung.SpielerZuege"/>).</param>
/// <param name="Spielername">Wie der Mensch heißt, der das Haus führt (nicht das Haus) – nur zur Anzeige.</param>
/// <param name="Kennung">Woran sein Rechner ihn wiedererkennt (<see cref="Mitspieler.Kennung"/>); je Partie nur einmal.</param>
public sealed record Spielerhaus(
    string Familienname = "Hammerschmid",
    Volk Volk = Volk.Mensch,
    Geschlecht Geschlecht = Geschlecht.Mann,
    string? Vorname = null,
    string Beruf = "Schmied",
    Konfession? Glaube = null,
    Wappen? Wappen = null,
    Aussehen? Aussehen = null,
    int? ZugWurf = null,
    int? Kopf = null,
    IReadOnlyList<Genwert>? Gene = null,
    Hautfarbe? Hautfarbe = null,
    string? Bart = null,
    Bartfarbe? Bartfarbe = null,
    string? Spielername = null,
    string? Kennung = null);

/// <summary>
/// Ein Mensch in einer laufenden Partie (<see cref="Simulation.Menschen"/>). Rechnet nichts: Ob ein Haus von der KI geführt wird, sagt allein
/// <see cref="Stadtwirtschaft.IstKiHaus"/>.
/// </summary>
/// <param name="Konto">Sein Haus.</param>
/// <param name="Spielername">Wie er heißt (null im Einzelspiel).</param>
/// <param name="Kennung">Woran sein Rechner ihn wiedererkennt, wenn der Spielstand eines anderen geladen wird (null im Einzelspiel).</param>
public sealed record Mitspieler(Konto Konto, string? Spielername = null, string? Kennung = null);
