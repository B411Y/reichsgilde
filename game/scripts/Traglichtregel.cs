using System;

namespace Reichsgilde;

/// <summary>Welche Fassung einer Figur gerade zu sehen ist und damit ihre Laterne hält. Immer genau eine.</summary>
public enum Laternenhand { Arbeitsmodell, ArbeitGebacken, Stadtkoerper, Fernfassung }

/// <summary>
/// Wer im Dunkeln ein Licht trägt und an welchem Körper es hängt (Stadtansicht.Nachtlichter.cs). Ohne Godot, damit ein Test es prüft
/// (TraglichtTests.cs). Getragen wird immer rechts.
/// </summary>
public static class Traglichtregel
{
    /// <summary>Ab diesem Anteil der brennenden Lichter wird getragen.</summary>
    public const float TragenAb = 0.05f;

    /// <summary>Rollen am Hafen: Der Träger hat die Hände voll, der Vorarbeiter trägt immer eine Laterne.</summary>
    public const int Hafentraeger = 1, Vorarbeiter = 2;

    public static bool Traegt(float lampenAn, bool sichtbar, int hafen) => lampenAn > TragenAb && sichtbar && hafen != Hafentraeger;

    /// <summary>Zwei von drei tragen eine Laterne, jeder dritte eine Fackel, fest je Einwohner.</summary>
    public static bool Laterne(int hafen, uint streuung) => hafen == Vorarbeiter || streuung % 3 != 0;

    /// <summary>
    /// Führt das Licht eines Passanten in einem Bild nach und gibt zurück, was er danach hat. Wer Vorarbeiter wird, legt seine Fackel ab und bekommt
    /// eine Laterne, die er behält. Jede Fackel wird vor dem Ablegen gelöscht: Nur so geht der Arm wieder herunter, auch wenn keine Laterne folgt.
    /// </summary>
    /// <param name="bauen">Neues Licht, true für eine Laterne; null, wenn die Figur keines tragen kann.</param>
    public static T? Nachfuehren<T>(T? licht, bool soll, int hafen, uint streuung, Func<T, bool> istLaterne, Func<bool, T?> bauen, Action<T, bool> schalten, Action<T> ablegen) where T : class
    {
        if (hafen == Vorarbeiter && licht is not null && !istLaterne(licht))
        {
            schalten(licht, false);
            ablegen(licht);
            licht = null;
        }
        if (soll) licht ??= bauen(Laterne(hafen, streuung));
        if (licht is not null) schalten(licht, soll);
        return licht;
    }

    /// <param name="modell">Das Modell der Figur ist eingeschaltet; aus ist es nur, solange die gebackene Stufe sie zeichnet.</param>
    /// <param name="stadtkleid">Sie trägt gerade Stadtkleidung, arbeitet also nicht.</param>
    /// <param name="nah">Ihr Stadtkörper ist eingeschaltet.</param>
    /// <param name="fern">Sie hat eine gebackene Fassung in Stadtkleidung, und das Arbeitsmodell ist dafür ausgeblendet.</param>
    public static Laternenhand Hand(bool modell, bool stadtkleid, bool nah, bool fern) =>
        modell && nah ? Laternenhand.Stadtkoerper
        : stadtkleid && fern ? Laternenhand.Fernfassung
        : modell ? Laternenhand.Arbeitsmodell : Laternenhand.ArbeitGebacken;

    /// <summary>
    /// Ob das Licht seinen Griff an der rechten Hand dieser Fassung hat. Nur die Fackel in der gebackenen Arbeitsstufe steht noch an einer festen
    /// Stelle neben der Figur.
    /// </summary>
    public static bool InDerHand(bool laterne, Laternenhand hand) => laterne || hand != Laternenhand.ArbeitGebacken;

    /// <summary>
    /// Die Knochen, an denen der Griff hängt; <paramref name="finde"/> gibt −1, wo einer fehlt. Altes Rig und Passanten-Skelett greifen am Unterarm,
    /// ebenso ein Stadtkörper, dem Hand oder Finger fehlt: Dann sind beide −1.
    /// </summary>
    public static (int Arm, int Hand, int Finger) Griffknochen(Func<string, int> finde)
    {
        foreach (var name in new[] { "Unterarm_R", "RightLowerArm" })
            if (finde(name) is >= 0 and var arm) return (arm, -1, -1);
        var (hand, finger) = (finde("hand_r"), finde("middle_01_r"));
        return hand < 0 || finger < 0 ? (finde("lowerarm_r"), -1, -1) : (finde("lowerarm_r"), hand, finger);
    }

    /// <summary>
    /// In Stadtkleidung ist der Arm mit der Fackel angewinkelt und die Faust umschließt den Stiel, nah und fern gleich (Fackelhaltung.cs). Das
    /// Arbeitsmodell hat keine Finger, dort steht sie in der Linie des Unterarms.
    /// </summary>
    public static bool InDerFaust(bool laterne, Laternenhand hand) => !laterne && hand is (Laternenhand.Stadtkoerper or Laternenhand.Fernfassung);
}
