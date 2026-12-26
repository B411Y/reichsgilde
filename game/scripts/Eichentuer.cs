namespace Reichsgilde;

/// <summary>
/// Die „Verstärkte Eichentür“ als gemeinsames Austauschteil aller zehn Gewerke (nur Darstellung, kennt Godot nicht – EichentuerTests.cs).
/// Eine Datei <see cref="Datei"/> mit vier Größen (Klein, Gross, Portal, Schmied), je eine Nah- und eine Fernfassung. Beim Aufbau eines Raums
/// (und beim Schmied auch in der Stadt) sucht <c>Stadtansicht.Eichentuer.cs</c> die Holztür und die Eisentür des Modells, wählt hier die Größe,
/// die Skalierung und die Blickrichtung und stellt das Teil an die Stelle der alten Tür. Der Kauf der Einrichtung „Eisentuer“ schaltet wie bisher
/// den Knoten <c>Einrichtung_Eisentuer</c>; das neue Teil hängt als Kind daran.
/// </summary>
public static class Eichentuer
{
    /// <summary>Die Datei unter <c>assets/modelle/</c> (Schlüssel für <c>Modell(...)</c>).</summary>
    public const string Datei = "gebaeude/neubau/bauteile/eichentuer";

    /// <summary>Die vier Größen der Datei; <see cref="Schmied"/> ist nur für das Türblatt im Türstock des Schmieds.</summary>
    public enum Groesse { Klein, Gross, Portal, Schmied }

    /// <summary>Tiefe aller Größen in m (unskaliert; die Tiefe wird nie skaliert, damit die Tür in die Wand passt).</summary>
    public const float Tiefe = 0.122f;

    /// <summary>Erlaubte Streckung je Achse: weniger oder mehr sähe man an den Bändern und Nagelreihen.</summary>
    public const float MinSkala = 0.94f, MaxSkala = 1.08f;

    /// <summary>Maße je Größe (Breite × Höhe in m, Hülle der Nahfassung; gemessen an <c>Klein_Nah</c> usw., geprüft in EichentuerTests).</summary>
    public static (float Breite, float Hoehe) Masse(Groesse g) => g switch
    {
        Groesse.Klein => (0.93f, 2.09f),
        Groesse.Gross => (1.13f, 2.32f),
        Groesse.Portal => (1.57f, 2.69f),
        _ => (0.973f, 2.15f),
    };

    /// <summary>Die Datei des beschlagenen Bogentors des Schmieds unter <c>assets/modelle/</c> (gleiche Textur wie <see cref="Datei"/>): Knoten <see cref="TorNah"/> und <see cref="TorFern"/>.</summary>
    public const string TorDatei = "gebaeude/neubau/bauteile/bogentor";

    /// <summary>Knotennamen des Tors in der Datei (Nahfassung etwa 920 Dreiecke, Fernfassung höchstens 150) und der Name der Knoten, die der Lader im Haus anlegt (<c>Bogentor</c>, <c>Bogentor_Fern</c>).</summary>
    public const string TorNah = "Tor_Nah", TorFern = "Tor_Fern", TorKnoten = "Bogentor";

    /// <summary>Breite und Höhe des Tors in m (Hülle von <c>Tor_Nah</c>, Ursprung unten in der Mitte; geprüft in EichentuerTests).</summary>
    public const float TorBreite = 2.22f, TorHoehe = 2.71f;

    /// <summary>Stoff einer Fläche des Haustor-Netzes <c>Haustuer</c> (Schmiede, alle drei Stufen), die zur Mauer gehört und stehen bleibt (Sandstein, Mörtel); alles andere (Torholz, Eiche, Eisen, Messing) ist das alte Torblatt.</summary>
    public static bool IstTorRahmen(string material) => material is "Schmied_Sand" or "Moertel";

    /// <summary>
    /// Streckung des Tors auf die Hülle des alten Torblatts (<paramref name="breite"/> × <paramref name="hoehe"/>); null, wenn sie außerhalb von
    /// <see cref="MinSkala"/> bis <see cref="MaxSkala"/> läge (dann bleibt das alte Tor stehen, das Tor passt nicht).
    /// </summary>
    public static (float Breite, float Hoehe)? TorSkala(float breite, float hoehe)
    {
        var (b, h) = (breite / TorBreite, hoehe / TorHoehe);
        return b < MinSkala || b > MaxSkala || h < MinSkala || h > MaxSkala ? null : (b, h);
    }

    /// <summary>Knotenname der Nahfassung in der Datei (<c>Klein_Nah</c>).</summary>
    public static string Nah(Groesse g) => g + "_Nah";

    /// <summary>Knotenname der Fernfassung in der Datei (<c>Klein_Fern</c>, höchstens 60 Dreiecke).</summary>
    public static string Fern(Groesse g) => g + "_Fern";

    /// <summary>Die Wahl für eine Tür: Größe und Streckung (Breite, Höhe; die Tiefe bleibt 1).</summary>
    public readonly record struct Wahl(Groesse Groesse, float SkalaBreite, float SkalaHoehe)
    {
        /// <summary>Die größere Abweichung von 1 (Maß für „wie stark verzerrt“).</summary>
        public float Abweichung => Math.Max(Math.Abs(SkalaBreite - 1f), Math.Abs(SkalaHoehe - 1f));
    }

    /// <summary>
    /// Welche Größe passt zur Hülle (<paramref name="breite"/> × <paramref name="hoehe"/>) der alten Tür? Die mit der kleinsten Abweichung, solange beide Achsen
    /// zwischen <see cref="MinSkala"/> und <see cref="MaxSkala"/> bleiben; sonst null. Im Türstock (<paramref name="zarge"/>, nur das Blatt des Schmieds) gilt allein
    /// <see cref="Groesse.Schmied"/>, sonst Klein, Gross und Portal.
    /// </summary>
    public static Wahl? Waehlen(float breite, float hoehe, bool zarge)
    {
        Wahl? beste = null;
        foreach (var g in zarge ? new[] { Groesse.Schmied } : new[] { Groesse.Klein, Groesse.Gross, Groesse.Portal })
        {
            var (b, h) = Masse(g);
            var wahl = new Wahl(g, breite / b, hoehe / h);
            if (wahl.SkalaBreite < MinSkala || wahl.SkalaBreite > MaxSkala || wahl.SkalaHoehe < MinSkala || wahl.SkalaHoehe > MaxSkala) continue;
            if (beste is null || wahl.Abweichung < beste.Value.Abweichung) beste = wahl;
        }
        return beste;
    }

    /// <summary>
    /// Muss die Tür um 180° gedreht werden? Die Schauseite (Bänder, Schloss, Ring) zeigt in der Datei nach +Z. Steht die Tür in der hinteren Wand
    /// (Mitte der Tür liegt bei kleinerem Z als die Mitte des Raums), liegt der Raum bei +Z und es bleibt bei 0°; in der vorderen Wand (größeres Z) dreht der Lader.
    /// </summary>
    public static bool Dreht(float tuerMitteZ, float raumMitteZ) => tuerMitteZ > raumMitteZ;

    /// <summary>Die Drehung um die Hochachse im Bogenmaß (0 oder π).</summary>
    public static float Drehung(float tuerMitteZ, float raumMitteZ) => Dreht(tuerMitteZ, raumMitteZ) ? MathF.PI : 0f;

    /// <summary>Material einer Fläche der Schmiede-Tür, die zum beweglichen Blatt gehört (Holzblatt und seine Bänder); die Zarge (Material „Schmied_Honig“) bleibt stehen.</summary>
    public static bool IstBlatt(string material) => material is "Schmied_Torholz" or "Eisen";

    /// <summary>
    /// Gehört eine Ecke des Sammelteils „Nahdetails“ zum alten Blatt des Schmieds (Fugen und Messingnägel)? Sie liegt dann im Rechteck des Blatts und höchstens
    /// 17 cm vor oder hinter seiner Mitte. Diese Flächen gehen mit der Holztür, sonst stecken sie nach dem Kauf in der neuen Tür.
    /// </summary>
    public static bool AmBlatt((float X, float Y, float Z) p, (float X, float Y, float Z) min, (float X, float Y, float Z) max) =>
        p.X >= min.X - 0.01f && p.X <= max.X + 0.01f && p.Y >= min.Y - 0.01f && p.Y <= max.Y + 0.01f && Math.Abs(p.Z - (min.Z + max.Z) / 2) <= 0.17f;

    /// <summary>
    /// Welche der beiden Türknoten (Holztür, Eisentür) stehen? Genau einer: vor dem Kauf die Holztür, nach dem Kauf die Eisentür. Hat das Modell keinen Knoten
    /// <c>Einrichtung_Eisentuer</c> (<paramref name="hatEisentuer"/> falsch), bleibt die Holztür stehen, damit keine Wand ohne Tür bleibt (Schmied Stufe 1 vor der Ergänzung).
    /// </summary>
    public static (bool Holztuer, bool Eisentuer) Sicht(bool gekauft, bool hatEisentuer) => gekauft && hatEisentuer ? (false, true) : (true, false);

    /// <summary>
    /// Ergänzt die Knotennamen eines Modells um den Knoten <c>Einrichtung_Eisentuer</c>, wenn nur die Holztür da ist (Schmied Stufe 1): Der Lader legt ihn aus der Zarge
    /// der Holztür an. Gibt zurück, ob ein neuer Knoten nötig ist.
    /// </summary>
    public static bool BrauchtEisentuerKnoten(IEnumerable<string> namen)
    {
        var liste = namen as ICollection<string> ?? namen.ToList();
        return liste.Contains("Holztuer") && !liste.Contains("Einrichtung_Eisentuer");
    }
}
