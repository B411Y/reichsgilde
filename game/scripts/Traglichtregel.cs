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

    /// <param name="modell">Das Modell der Figur ist eingeschaltet; aus ist es nur, solange die gebackene Stufe sie zeichnet.</param>
    /// <param name="stadtkleid">Sie trägt gerade Stadtkleidung, arbeitet also nicht.</param>
    /// <param name="nah">Ihr Stadtkörper ist eingeschaltet.</param>
    /// <param name="fern">Sie hat eine gebackene Fassung in Stadtkleidung, und das Arbeitsmodell ist dafür ausgeblendet.</param>
    public static Laternenhand Hand(bool modell, bool stadtkleid, bool nah, bool fern) =>
        modell && nah ? Laternenhand.Stadtkoerper
        : stadtkleid && fern ? Laternenhand.Fernfassung
        : modell ? Laternenhand.Arbeitsmodell : Laternenhand.ArbeitGebacken;

    /// <summary>
    /// Ob das Licht an dieser Fassung zu sehen ist. Die Laterne immer. Die Fackel fehlt in Stadtkleidung noch, solange die Figur nicht in der
    /// gebackenen Stufe (<paramref name="gebackeneStufe"/>) gezeichnet wird.
    /// </summary>
    public static bool Zeigt(bool laterne, Laternenhand hand, bool gebackeneStufe) =>
        laterne || hand is Laternenhand.Arbeitsmodell or Laternenhand.ArbeitGebacken || hand == Laternenhand.Fernfassung && gebackeneStufe;
}
