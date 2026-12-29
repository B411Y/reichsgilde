using System.Numerics;
using Reichsgilde;
using Flaeche = Reichsgilde.Marktflaeche.Rechteck;

/// <summary>
/// Karren parken am Marktrand (Nutzer, 23.12.2026: „wenn sie am Marktplatz stehen, können die an der Seite fahren und dort parken, damit der Weg frei ist“). Pilot: Alter Markt,
/// Handkarren, Zufahrt aus Norden. Geprüft wird mit derselben Schleppkurve und denselben Bahnen wie im Spiel (<see cref="Marktparkplaetze"/>, <see cref="Parkfahrt"/>).
/// </summary>
static class MarktparkTests
{
    const string Hand = "Handkarren";
    const float Halt = 20;

    /// <summary>Kleinster erlaubter Abstand (Meter). Zwischen zwei Prüfschritten (2 cm) bewegt sich nichts weiter als <see cref="Marktparkraum.Zwischenraum"/>.</summary>
    const float Mindestabstand = 0.15f;

    /// <summary>
    /// Was am Alten Markt im Weg steht: Häuser, Zäune, Bänke, Stände und Markisen aus dem Spiel (<c>--parksperren=…</c>, 22.12.2026), dazu alle Bauplätze (leere gelten als
    /// bebaut), der Brunnenplatz in der Mitte und die Uferböschung ab x = 58.
    /// </summary>
    internal static readonly (string Name, Flaeche Flaeche)[] Sperren = new (string N, float X, float Z, float Ux, float Uz, float U, float V)[]
    {
        ("Rathaus", 30f, -86.51f, -0f, -1f, 2.1f, 2.1f),
        ("Zeile Rheingasse|L|0 Haus 0", 44.13f, -143f, 0f, 1f, 2.59f, 3.03f),
        ("Zeile Rheingasse|L|0 Haus 1", 44.18f, -136f, 0f, 1f, 3.75f, 3.52f),
        ("Zeile Rheingasse|L|0 Haus 2", 44f, -130f, 0f, 1f, 2f, 4f),
        ("Zeile Rheingasse|L|0 Haus 3", 44.18f, -126f, 0f, 1f, 1.75f, 3.52f),
        ("Zeile Rheingasse|R|0 Haus 0", 30f, -144f, 0f, -1f, 2f, 4f),
        ("Zeile Rheingasse|R|1 Haus 0", 29.82f, -130f, 0f, -1f, 3.75f, 3.52f),
        ("Zeile Unter Fettenhennen|L|0 Haus 0", 15.62f, -87.87f, -1f, 0.0025f, 1.75f, 3.52f),
        ("Zeile Unter Fettenhennen|L|0 Haus 1", 9.62f, -87.86f, -1f, 0.0025f, 3.75f, 3.52f),
        ("Zeile Unter Fettenhennen|L|0 Haus 2", 2.62f, -87.89f, -1f, 0.0025f, 2.59f, 3.03f),
        ("Zeile Unter Fettenhennen|R|0 Haus 0", -0.96f, -102.17f, 1f, 0.0027f, 1.75f, 3.52f),
        ("Zeile Engelspforte|L|0 Haus 0", -7f, -119.12f, 1f, 0.0002f, 2.59f, 3.03f),
        ("Zeile Engelspforte|L|0 Haus 1", 0f, -119f, 1f, 0.0002f, 4f, 4f),
        ("Zeile Engelspforte|L|0 Haus 2", 8f, -119.17f, 1f, 0.0002f, 3.75f, 3.52f),
        ("Zeile Engelspforte|L|0 Haus 3", 16f, -119.17f, 1f, 0.0002f, 3.75f, 3.52f),
        ("Zeile Kunibertswall|L|0 Haus 0", 22.18f, -131.37f, -0.999f, 0.0438f, 3f, 4f),
        ("Zeile Kunibertswall|L|1 Haus 0", 14.23f, -130.81f, -0.9987f, 0.0518f, 2.75f, 3.52f),
        ("Zeile Kunibertswall|L|3 Haus 0", -6.6f, -127.58f, -0.9657f, 0.2596f, 2.75f, 3.52f),
        ("klein", -4.05f, -91f, 0f, 1f, 1.03f, 0.06f),
        ("klein", -5f, -91.95f, -1f, 0f, 1.02f, 0.06f),
        ("klein", -4.05f, -89f, 0f, 1f, 1.02f, 0.06f),
        ("klein", -4.5f, -88.8f, -1f, 0f, 0.35f, 0.35f),
        ("klein", -7f, -89f, -1f, 0f, 0.4f, 0.29f),
        ("klein", 3f, -91.95f, -1f, 0f, 1.03f, 0.06f),
        ("klein", 5f, -91.95f, -1f, 0f, 1.03f, 0.06f),
        ("klein", 7f, -91.95f, -1f, 0f, 1.03f, 0.06f),
        ("klein", 7.95f, -91f, -0f, -1f, 1.02f, 0.06f),
        ("klein", 2.05f, -91f, -0f, -1f, 1.02f, 0.06f),
        ("klein", 2.05f, -89f, -0f, -1f, 1.02f, 0.06f),
        ("klein", 5f, -89f, -0f, -1f, 0.4f, 0.29f),
        ("klein", 5f, -86.05f, -1f, 0f, 1.03f, 0.06f),
        ("klein", 7.95f, -87f, -0f, -1f, 1.03f, 0.06f),
        ("klein", 2.05f, -87f, -0f, -1f, 1.02f, 0.06f),
        ("klein", 7f, -86.05f, -1f, 0f, 1.02f, 0.06f),
        ("klein", 3f, -86.05f, -1f, 0f, 1.02f, 0.06f),
        ("klein", 4.8f, -86.5f, -0f, -1f, 0.35f, 0.35f),
        ("klein", -7f, -86.05f, -1f, 0f, 1.02f, 0.06f),
        ("klein", -5f, -86.05f, -1f, 0f, 1.02f, 0.06f),
        ("klein", -4.05f, -87f, 0f, 1f, 1.02f, 0.06f),
        ("klein", 29f, -128.05f, 1f, 0f, 1.03f, 0.06f),
        ("klein", 27f, -133.95f, 1f, 0f, 1.03f, 0.06f),
        ("klein", 31f, -128.05f, 1f, -0f, 1.03f, 0.06f),
        ("klein", 25f, -133.95f, 1f, 0f, 1.03f, 0.06f),
        ("klein", 31f, -133.95f, 1f, -0f, 1.03f, 0.06f),
        ("klein", 29.95f, -129f, -0f, -1f, 1.03f, 0.06f),
        ("klein", 24.05f, -131f, -0f, -1f, 1.03f, 0.06f),
        ("klein", 24.05f, -129f, -0f, -1f, 1.03f, 0.06f),
        ("klein", 29f, -133.95f, 1f, 0f, 1.03f, 0.06f),
        ("klein", 29.95f, -133f, -0f, -1f, 1.02f, 0.06f),
        ("klein", 25f, -128.05f, 1f, 0f, 1.02f, 0.06f),
        ("klein", 24.05f, -133f, -0f, -1f, 1.02f, 0.06f),
        ("klein", 29.95f, -131f, -0f, -1f, 1.02f, 0.06f),
        ("klein", 24.5f, -131.2f, 1f, 0f, 0.35f, 0.35f),
        ("klein", 27f, -131f, 1f, 0f, 0.4f, 0.29f),
        ("klein", 30.6f, -128.7f, 0.342f, 0.9397f, 0.4f, 0.29f),
        ("klein", 23.95f, -133f, 0f, 1f, 1.03f, 0.06f),
        ("klein", 21f, -128.05f, -1f, 0f, 1.03f, 0.06f),
        ("klein", 23.95f, -131f, 0f, 1f, 1.03f, 0.06f),
        ("klein", 19f, -128.05f, -1f, 0f, 1.03f, 0.06f),
        ("klein", 23f, -133.95f, -1f, 0f, 1.03f, 0.06f),
        ("klein", 18.05f, -133f, 0f, 1f, 1.02f, 0.06f),
        ("klein", 19f, -133.95f, -1f, 0f, 1.02f, 0.06f),
        ("klein", 23f, -128.05f, -1f, 0f, 1.02f, 0.06f),
        ("klein", 18.05f, -129f, 0f, 1f, 1.02f, 0.06f),
        ("klein", 23.95f, -129f, 0f, 1f, 1.02f, 0.06f),
        ("klein", 18.05f, -131f, 0f, 1f, 1.02f, 0.06f),
        ("klein", 23.5f, -130.8f, -1f, 0f, 0.35f, 0.35f),
        ("klein", 21f, -131f, -1f, 0f, 0.4f, 0.29f),
        ("klein", 12.05f, -117f, -0f, -1f, 1.03f, 0.06f),
        ("klein", 12.05f, -119f, -0f, -1f, 1.02f, 0.06f),
        ("klein", 13f, -116.05f, 1f, 0f, 1.02f, 0.06f),
        ("klein", 12.5f, -119.2f, 1f, 0f, 0.35f, 0.35f),
        ("klein", 15f, -119f, 1f, 0f, 0.4f, 0.29f),
        ("klein", 2.05f, -141f, -0f, -1f, 1.03f, 0.06f),
        ("klein", 5f, -143.95f, 1f, 0f, 1.03f, 0.06f),
        ("klein", 7f, -143.95f, 1f, 0f, 1.03f, 0.06f),
        ("klein", 7.95f, -141f, -0f, -1f, 1.02f, 0.06f),
        ("klein", 7.95f, -143f, -0f, -1f, 1.02f, 0.06f),
        ("klein", 3f, -143.95f, 1f, 0f, 1.02f, 0.06f),
        ("klein", 2.05f, -143f, -0f, -1f, 1.02f, 0.06f),
        ("klein", 6.4f, -142f, 1f, 0f, 0.26f, 0.22f),
        ("klein", 7.3f, -140.6f, 0.9397f, -0.342f, 0.4f, 0.29f),
        ("klein", 19f, -117.95f, 1f, 0f, 1.03f, 0.06f),
        ("klein", 17.95f, -119f, -0f, -1f, 1.03f, 0.06f),
        ("klein", 17.95f, -117f, -0f, -1f, 1.03f, 0.06f),
        ("klein", 21f, -117.95f, 1f, 0f, 1.03f, 0.06f),
        ("klein", 17f, -116.05f, 1f, 0f, 1.03f, 0.06f),
        ("klein", -6.05f, -123f, 0f, 1f, 1.03f, 0.06f),
        ("klein", -7f, -123.95f, 1f, -0f, 1.02f, 0.06f),
        ("klein", -6.05f, -121f, 0f, 1f, 1.02f, 0.06f),
        ("klein", 15f, -121.95f, 1f, 0f, 1.03f, 0.06f),
        ("klein", 12.05f, -121f, -0f, -1f, 1.03f, 0.06f),
        ("klein", 13f, -121.95f, 1f, 0f, 1.02f, 0.06f),
        ("klein", 33f, -128.05f, 1f, -0f, 1.03f, 0.06f),
        ("klein", 33f, -133.95f, 1f, -0f, 1.02f, 0.06f),
        ("klein", 33.95f, -133f, 0f, 1f, 1.02f, 0.06f),
        ("klein", 33.95f, -129f, 0f, 1f, 1.02f, 0.06f),
        ("klein", 33.95f, -131f, 0f, 1f, 1.02f, 0.06f),
        ("klein", 32f, -129.6f, 0f, 1f, 0.26f, 0.22f),
        ("klein", 17f, -121.95f, 1f, 0f, 1.03f, 0.06f),
        ("klein", 17.95f, -121f, -0f, -1f, 1.02f, 0.06f),
        ("klein", -7f, -118.05f, 1f, -0f, 1.02f, 0.06f),
        ("klein", -6.05f, -119f, 0f, 1f, 1.02f, 0.06f),
        ("klein", 43f, -128.05f, -1f, 0f, 1.03f, 0.06f),
        ("klein", 45.95f, -129f, 0f, 1f, 1.03f, 0.06f),
        ("klein", 41f, -133.95f, -1f, 0f, 1.03f, 0.06f),
        ("klein", 40.05f, -131f, 0f, 1f, 1.03f, 0.06f),
        ("klein", 40.05f, -129f, 0f, 1f, 1.03f, 0.06f),
        ("klein", 45f, -128.05f, -1f, 0f, 1.03f, 0.06f),
        ("klein", 45f, -133.95f, -1f, 0f, 1.02f, 0.06f),
        ("klein", 41f, -128.05f, -1f, 0f, 1.02f, 0.06f),
        ("klein", 45.95f, -131f, 0f, 1f, 1.02f, 0.06f),
        ("klein", 40.05f, -133f, 0f, 1f, 1.02f, 0.06f),
        ("klein", 45.95f, -133f, 0f, 1f, 1.02f, 0.06f),
        ("klein", 45.5f, -130.8f, -1f, 0f, 0.35f, 0.35f),
        ("klein", 43f, -131f, -1f, 0f, 0.4f, 0.29f),
        ("klein", 45.95f, -127f, -0f, -1f, 1.03f, 0.06f),
        ("klein", 45.95f, -125f, -0f, -1f, 1.03f, 0.06f),
        ("klein", 41f, -127.95f, 1f, 0f, 1.03f, 0.06f),
        ("klein", 45f, -127.95f, 1f, 0f, 1.03f, 0.06f),
        ("klein", 40.05f, -125f, -0f, -1f, 1.02f, 0.06f),
        ("klein", 43f, -127.95f, 1f, 0f, 1.02f, 0.06f),
        ("klein", 40.05f, -127f, -0f, -1f, 1.02f, 0.06f),
        ("klein", 44.4f, -126f, 1f, 0f, 0.26f, 0.22f),
        ("klein", 45.3f, -124.6f, 0.9397f, -0.342f, 0.4f, 0.29f),
        ("klein", 45.95f, -89f, -0f, -1f, 1.03f, 0.06f),
        ("klein", 47f, -89.95f, 1f, -0f, 1.03f, 0.06f),
        ("klein", 43f, -89.95f, 1f, 0f, 1.03f, 0.06f),
        ("klein", 40.05f, -89f, -0f, -1f, 1.02f, 0.06f),
        ("klein", 45f, -89.95f, 1f, 0f, 1.02f, 0.06f),
        ("klein", 41f, -89.95f, 1f, 0f, 1.02f, 0.06f),
        ("klein", 49f, -84.05f, 1f, -0f, 1.03f, 0.06f),
        ("klein", 49.95f, -87f, 0f, 1f, 1.03f, 0.06f),
        ("klein", 49.95f, -85f, 0f, 1f, 1.02f, 0.06f),
        ("klein", 48f, -85.6f, 0f, 1f, 0.26f, 0.22f),
        ("klein", 40.05f, -85f, -0f, -1f, 1.03f, 0.06f),
        ("klein", 45.95f, -85f, -0f, -1f, 1.03f, 0.06f),
        ("klein", 40.05f, -87f, -0f, -1f, 1.03f, 0.06f),
        ("klein", 41f, -84.05f, 1f, 0f, 1.03f, 0.06f),
        ("klein", 45.95f, -87f, -0f, -1f, 1.02f, 0.06f),
        ("klein", 47f, -84.05f, 1f, -0f, 1.02f, 0.06f),
        ("klein", 45f, -84.05f, 1f, 0f, 1.02f, 0.06f),
        ("klein", 40.5f, -87.2f, 1f, 0f, 0.35f, 0.35f),
        ("klein", 46.6f, -84.7f, 0.342f, 0.9397f, 0.4f, 0.29f),
        ("klein", 43f, -87f, 1f, 0f, 0.4f, 0.29f),
        ("klein", 49f, -89.95f, 1f, -0f, 1.03f, 0.06f),
        ("klein", 49.95f, -89f, 0f, 1f, 1.02f, 0.06f),
        ("Bank, Brunnen oder Kreuz", 37f, -110f, 1f, 0f, 1f, 1f),
        ("Bank, Brunnen oder Kreuz", 26.6f, -99.6f, 1f, 0f, 1f, 1f),
        ("Bank, Brunnen oder Kreuz", 46.7f, -100f, 1f, 0f, 0.6f, 0.6f),
        ("Bank, Brunnen oder Kreuz", 47.6f, -100f, 1f, 0f, 0.6f, 0.6f),
        ("Bank, Brunnen oder Kreuz", 48.5f, -100f, 1f, 0f, 0.6f, 0.6f),
        ("Bank, Brunnen oder Kreuz", 26.4f, -112.5f, 1f, 0f, 0.6f, 0.6f),
        ("Bank, Brunnen oder Kreuz", 26.4f, -113.4f, 1f, 0f, 0.6f, 0.6f),
        ("Bank, Brunnen oder Kreuz", 26.4f, -114.3f, 1f, 0f, 0.6f, 0.6f),
        ("Bank, Brunnen oder Kreuz", 47.6f, -114.3f, 1f, 0f, 0.6f, 0.6f),
        ("Bank, Brunnen oder Kreuz", 47.6f, -113.4f, 1f, 0f, 0.6f, 0.6f),
        ("Bank, Brunnen oder Kreuz", 47.6f, -112.5f, 1f, 0f, 0.6f, 0.6f),
        ("Stand", 29.07f, -117.93f, 0.7071f, -0.7071f, 1.45f, 0.9f),
        ("Markise", 29f, -118f, 0.7071f, -0.7071f, 1.65f, 1f),
        ("Stand", 37f, -118.9f, 1f, 0f, 1.45f, 0.9f),
        ("Stand", 44.93f, -117.93f, 0.7071f, 0.7071f, 1.45f, 0.9f),
        ("Markise", 45f, -118f, 0.7071f, 0.7071f, 1.65f, 1f),
        ("Stand", 28f, -108f, -0.2169f, -0.9762f, 1.35f, 0.92f),
        ("Stand", 28.4f, -106.21f, -0.2169f, -0.9762f, 0.55f, 0.55f),
        ("Stand", 45.9f, -108.02f, -0.2169f, 0.9762f, 1.45f, 0.9f),
        ("Markise", 46f, -108f, -0.2169f, 0.9762f, 1.65f, 1f),
        ("Stand", 33.04f, -102.09f, -0.8944f, -0.4472f, 1.45f, 0.9f),
        ("Markise", 33f, -102f, -0.8944f, -0.4472f, 1.65f, 1f),
        ("Stand", 40.96f, -102.09f, -0.8944f, 0.4472f, 1.45f, 0.9f),
        ("Marktmitte", 37f, -110f, 1f, 0f, 8.2f, 8.2f),
        ("Bauzone K4", -3f, -91f, 1f, 0f, 21f, 1f),
        ("Bauzone K4", -3f, -89f, 1f, 0f, 21f, 1f),
        ("Bauzone K4", -3f, -87f, 1f, 0f, 21f, 1f),
        ("Bauzone K4", -3f, -85f, 1f, 0f, 21f, 1f),
        ("Bauzone K4", -3f, -83f, 1f, 0f, 21f, 1f),
        ("Bauzone M9", -1f, -107f, 1f, 0f, 23f, 1f),
        ("Bauzone M9", -1f, -105f, 1f, 0f, 23f, 1f),
        ("Bauzone M9", -1f, -103f, 1f, 0f, 23f, 1f),
        ("Bauzone M9", -1f, -101f, 1f, 0f, 23f, 1f),
        ("Bauzone M9", -1f, -99f, 1f, 0f, 23f, 1f),
        ("Bauzone M11", 20f, -133f, 1f, 0f, 14f, 1f),
        ("Bauzone M11", 14f, -131f, 1f, 0f, 20f, 1f),
        ("Bauzone M11", 11f, -129f, 1f, 0f, 23f, 1f),
        ("Bauzone M11", 9f, -127f, 1f, 0f, 25f, 1f),
        ("Bauzone M11", 8f, -125f, 1f, 0f, 26f, 1f),
        ("Bauzone M11", 2f, -123f, 1f, 0f, 20f, 1f),
        ("Bauzone M11", 1f, -121f, 1f, 0f, 21f, 1f),
        ("Bauzone M11", 0f, -119f, 1f, 0f, 22f, 1f),
        ("Bauzone M11", 0f, -117f, 1f, 0f, 22f, 1f),
        ("Bauzone M12", 21f, -145f, 1f, 0f, 13f, 1f),
        ("Bauzone M12", 15f, -143f, 1f, 0f, 19f, 1f),
        ("Bauzone M12", 1f, -141f, 1f, 0f, 13f, 1f),
        // M18 und M19 hießen bis 27.12.2026 M16 und M17; sie reichen jetzt bis x = 56, weil die Mauer erst bei x = 57 endet (HM-11)
        ("Bauzone M18", 48f, -145f, 1f, 0f, 8f, 1f),
        ("Bauzone M18", 48f, -143f, 1f, 0f, 8f, 1f),
        ("Bauzone M18", 48f, -141f, 1f, 0f, 8f, 1f),
        ("Bauzone M18", 48f, -139f, 1f, 0f, 8f, 1f),
        ("Bauzone M18", 48f, -137f, 1f, 0f, 8f, 1f),
        ("Bauzone M18", 48f, -135f, 1f, 0f, 8f, 1f),
        ("Bauzone M18", 48f, -133f, 1f, 0f, 8f, 1f),
        ("Bauzone M18", 48f, -131f, 1f, 0f, 8f, 1f),
        ("Bauzone M18", 48f, -129f, 1f, 0f, 8f, 1f),
        ("Bauzone M18", 48f, -127f, 1f, 0f, 8f, 1f),
        ("Bauzone M18", 45f, -125f, 1f, 0f, 5f, 1f),
        ("Bauzone M19", 45f, -95f, 1f, 0f, 5f, 1f),
        ("Bauzone M19", 48f, -93f, 1f, 0f, 8f, 1f),
        ("Bauzone M19", 48f, -91f, 1f, 0f, 8f, 1f),
        ("Bauzone M19", 48f, -89f, 1f, 0f, 8f, 1f),
        ("Bauzone M19", 48f, -87f, 1f, 0f, 8f, 1f),
        ("Bauzone M19", 48f, -85f, 1f, 0f, 8f, 1f),
        ("Bauzone M19", 48f, -83f, 1f, 0f, 8f, 1f),
        ("Ufer", 68f, -110f, 1f, 0f, 10f, 40f),
    }.Select(s => (s.N, new Flaeche(s.X, s.Z, s.Ux, s.Uz, s.U, s.V))).ToArray();

    static readonly Marktzufahrt Nord = Marktparkplaetze.AlterMarktNord;
    const float Deichsel = 2.635f;

    /// <summary>Der Weg des Bauernhofs an der Mühle: am Kunibertswall entlang und an der Ecke rechts in die Rheingasse; dazu der gerade Weg von Norden.</summary>
    internal static readonly Vector2[] Weg = [new(-18.65f, -131.25f), new(-4.7f, -135), new(9.6f, -137.25f), new(24, -138), new(37, -138), new(37, -125.5f)];
    static readonly Vector2[] Gerade = [new(37, -200), new(37, -150), new(37, -125.5f)];

    internal static float Lang(Vector2[] w) { var l = 0f; for (var i = 1; i < w.Length; i++) l += Vector2.Distance(w[i - 1], w[i]); return l; }

    /// <summary>Fährt auf der Straße vom Zugpunkt <paramref name="von"/> bis <paramref name="bis"/> (Meter vor dem Ende des Weges) in Schritten von 2 cm und misst wie auf den Bahnen.</summary>
    static Parkmessung Strasse(Gespannlauf l, Vector2[] weg, bool hin, float von, float bis, IReadOnlyList<(string, Flaeche)> sperren)
    {
        var (anfahrt, laenge, m) = (new Marktanfahrt(Nord, weg, 0), Lang(weg), new Parkmessung());
        var n = (int)MathF.Ceiling(Math.Abs(von - bis) / 0.02f);
        for (var i = 0; i <= n; i++)
        {
            var (zug, kurs) = anfahrt.Zugpunkt(laenge - (von + (bis - von) * i / n) + (hin ? -Deichsel : Deichsel), hin, Deichsel);
            if (!l.Bereit) l.Setzen(zug.X, zug.Y, kurs.X, kurs.Y);
            var vorher = Marktparkraum.Von(l);
            Pruefe.Wahr(Vector2.Distance(zug, new((float)l.ZugX, (float)l.ZugZ)) < 0.06f, $"Sprung {Vector2.Distance(zug, new((float)l.ZugX, (float)l.ZugZ)):0.00} m bei {von + (bis - von) * i / n:0.0} m vor dem Ende");
            var (kx, kz) = Karrenblende.KursAnDeichsel(kurs.X, kurs.Y, l);
            l.Weiter(zug.X, zug.Y, kx, kz, Gespannlauf.Schnapp);
            if (i > 0) Marktparkraum.Messen(m, vorher, l);
            var (abstand, wer) = Marktparkraum.Abstand(Marktparkraum.Huellen(l, Hand), sperren, m.Abstand);
            if (abstand < m.Abstand) (m.Abstand, m.AbstandWo) = (abstand, $"{wer} bei {von + (bis - von) * i / n:0.0} m");
        }
        return m;
    }

    static List<(string, Flaeche)> Wartend(Vector2[] weg, float vor)
    {
        var l = Wegbogen.Gespann(Hand);
        Strasse(l, weg, true, 65, vor, []);
        return Huellen($"Wartender {vor:0.0} m vor dem Ende", l);
    }

    static List<(string, Flaeche)> Huellen(string name, Gespannlauf l)
    {
        var (kasten, zug) = Marktparkraum.Huellen(l, Hand);
        return [(name, kasten), (name, zug)];
    }

    static Gespannlauf ImPlatz(Marktparkplatz p)
    {
        var l = Wegbogen.Gespann(Hand);
        Marktparkplaetze.Hinstellen(l, Nord, p);
        return l;
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        foreach (var platz in Nord.Plaetze)
            foreach (var weg in new[] { Weg, Gerade })
                yield return ($"Marktparken: Platz {platz.Name} am Alten Markt, Straße {(weg == Weg ? "über die Ecke" : "gerade")}: vorwärts hinein und hinaus bei besetzten Nachbarn und Wartenden", () =>
                {
                    var andere = Sperren.Concat(Nord.Plaetze.Where(p => p != platz).SelectMany(p => Huellen("Wagen " + p.Name, ImPlatz(p)))).ToList();
                    var l = Wegbogen.Gespann(Hand);
                    Gut(Strasse(l, weg, true, 65, Marktparkplaetze.WartenVor, andere), "Anfahrt");
                    var ein = Marktparkplaetze.Einfahrt(Nord, platz);
                    Pruefe.Wahr(Math.Abs(ein.Start.X - l.ZugX) + Math.Abs(ein.Start.Y - l.ZugZ) < 0.01 && l.KursZ > 0.9999, $"Einfahrt ab {ein.Start}, Straße {l.ZugX:0.000}/{l.ZugZ:0.000}");
                    // Hinten wartet schon der Nächste vor der Ecke
                    Gut(Marktparkraum.Fahren(l, Hand, ein, andere.Concat(Wartend(weg, Marktparkplaetze.VorfeldVor)).ToList()), "Einfahrt");
                    var steht = ImPlatz(platz);
                    Pruefe.Wahr(Math.Abs(steht.VorneX - l.VorneX) + Math.Abs(steht.VorneZ - l.VorneZ) < 0.05, "nach dem Laden steht er wie nach der Einfahrt");
                    // Hinaus: Am Abzweig wartet einer, vor der Ecke noch einer
                    var mitWartenden = andere.Concat(Wartend(weg, Marktparkplaetze.WartenVor)).Concat(Wartend(weg, Marktparkplaetze.VorfeldVor)).ToList();
                    var aus = Marktparkplaetze.Ausfahrt(Nord, platz);
                    Gut(Marktparkraum.Fahren(l, Hand, aus, mitWartenden), "Ausfahrt");
                    Gut(Strasse(l, weg, false, Nord.HeimVor, 65, mitWartenden), "Heimweg");
                    foreach (var bahn in new[] { ein, aus })
                        Pruefe.Wahr(bahn.EngsterBogen >= Wegbogen.KleinsterHalbmesser(Wegbogen.Gespann(Hand)), $"Bogen {bahn.EngsterBogen:0.00} m");

                    void Gut(Parkmessung m, string was)
                    {
                        Console.WriteLine($"MARKTPARKEN {platz.Name} {(weg == Weg ? "Ecke" : "gerade")} {was}: {m.Weg:0.0} m, Abstand {m.Abstand:0.00} m ({m.AbstandWo}), Querdrift {m.QuerdriftMm:0.000} mm");
                        Pruefe.Wahr(m.Abstand >= Mindestabstand && m.Ueberschneidungen == 0, $"{was}: Abstand {m.Abstand:0.00} m ({m.AbstandWo})");
                        Pruefe.Wahr(m.RueckwaertsMeter == 0, $"{was}: {m.RueckwaertsMeter:0.000} m rückwärts");
                        Pruefe.Wahr(m.DrehungImStandGrad < 0.01, $"{was}: dreht im Stand um {m.DrehungImStandGrad:0.00} Grad");
                        Pruefe.Wahr(m.QuerdriftMm <= 0.1, $"{was}: Querdrift {m.QuerdriftMm:0.000} mm je 5 cm");
                    }
                });

        yield return ("Marktparken: Weiter draußen fahren die Karren wie bisher in der Wegmitte", () =>
        {
            foreach (var weg in new[] { Weg, Gerade })
                foreach (var hin in new[] { true, false })
                {
                    var meter = Lang(weg) - Marktanfahrt.WechselAb - 3;
                    var (a, _) = new Marktanfahrt(Nord, weg, 0).Zugpunkt(meter, hin, Deichsel);
                    Pruefe.Wahr(Vector2.Distance(a, Karrenblende.Zugpunkt(weg, Lang(weg), meter, hin, Deichsel, 0).Zug) < 0.001f, "Wegmitte");
                }
        });

        yield return ("Marktparken: Nur Handkarren auf der Nordzufahrt des Alten Markts bekommen einen Platz (Pilot)", () =>
        {
            Pruefe.Wahr(Marktparkplaetze.Zufahrt(Weg, Hand) == Nord, "Nordzufahrt");
            Pruefe.Wahr(Marktparkplaetze.Zufahrt(Weg, "Pferdekarren") is null, "Pferdekarren");
            Pruefe.Wahr(Marktparkplaetze.Zufahrt([new(37, -78), new(37, -94.5f)], Hand) is null, "Südzufahrt");
            Pruefe.Wahr(Marktparkplaetze.Zufahrt([new(20, -125.5f), new(37, -125.5f)], Hand) is null, "gleiches Ende, anderer Kurs");
        });

        yield return ("Marktparken: Einparken, Halt und Ausparken dauern bei jeder Bildrate und jedem Tempo gleich lang und enden an derselben Stelle", () =>
        {
            const double minutenJeSekunde = 1140.0 / 900;
            foreach (var platz in Nord.Plaetze)
            {
                (double Dauer, double X, double Z)? soll = null;
                foreach (var (bilder, tempo) in new[] { (144, 1), (60, 1), (30, 1), (15, 1), (60, 4), (60, 16), (60, 32), (30, 32) })
                {
                    var l = Wegbogen.Gespann(Hand);
                    var ein = Marktparkplaetze.Einfahrt(Nord, platz);
                    l.Setzen(ein.Start.X, ein.Start.Y, 0, 1);
                    var p = Parkfahrt.Einfahren(Nord, platz);
                    var dt = (double)tempo / bilder;
                    var (t, stand, fertig) = (0.0, 0.0, false);
                    for (var i = 0; i < 200000 && !fertig; i++)
                    {
                        t += dt;
                        fertig = p.Weiter(l, dt, t * minutenJeSekunde, true, true, Halt);
                        if (p.Phase == Parkphase.Stand) stand += dt;
                        Pruefe.Wahr(p.Tempo <= Parkfahrt.Rangiertempo + 0.001 && Parkfahrt.Rangiertempo <= 4, $"Tempo {p.Tempo:0.00} m/s");
                    }
                    Pruefe.Wahr(fertig, "kommt wieder heraus");
                    soll ??= (t, l.VorneX, l.VorneZ);
                    Pruefe.Wahr(Math.Abs(stand - Halt / minutenJeSekunde) < 2.1 * dt + 0.01, $"{platz.Name} steht {stand:0.0} s bei {bilder} Bildern, Tempo {tempo}");
                    Pruefe.Wahr(Math.Abs(t - soll.Value.Dauer) < 4 * dt + 0.05, $"{platz.Name}: {t:0.00} statt {soll.Value.Dauer:0.00} s bei {bilder} Bildern, Tempo {tempo}");
                    Pruefe.Wahr(Math.Abs(l.VorneX - soll.Value.X) + Math.Abs(l.VorneZ - soll.Value.Z) < 0.02, $"{platz.Name}: endet anders bei {bilder} Bildern, Tempo {tempo}");
                }
            }
        });

        yield return ("Marktparken: In der Pause, vor der Heimfahrt im Kern und solange ein anderer rangiert, bleibt der Wagen stehen", () =>
        {
            var l = Wegbogen.Gespann(Hand);
            var p = Parkfahrt.Stehend(Nord, Nord.Plaetze[0], l, 100);
            var (x, z) = (l.ZugX, l.ZugZ);
            Pruefe.Wahr(!p.Weiter(l, 0, 500, true, true, Halt) && p.Phase == Parkphase.Stand, "Pause");
            Pruefe.Wahr(!p.Weiter(l, 0.1, 500, false, true, Halt) && p.Phase == Parkphase.Stand, "der Kern schickt ihn noch nicht");
            Pruefe.Wahr(!p.Weiter(l, 0.1, 500, true, false, Halt) && p.Phase == Parkphase.Stand, "ein anderer rangiert");
            Pruefe.Wahr(!p.Weiter(l, 0.1, 119, true, true, Halt) && p.Phase == Parkphase.Stand, "noch keine 20 Spielminuten");
            Pruefe.Wahr(l.ZugX == x && l.ZugZ == z, "bewegt sich nicht");
            p.Weiter(l, 0.1, 120, true, true, Halt);
            Pruefe.Wahr(p.Phase == Parkphase.Ausfahrt && p.Meter > 0, "dann fährt er");
        });

        yield return ("Marktparken: Die Vergabe hängt nur an der Ankunft im Kern, nicht an Bildrate, Tempo oder Reihenfolge der Häuser", () =>
        {
            // 40 Wagen mit krummen Ankünften, auch gleichzeitigen; jeder fährt zweimal
            var wagen = Enumerable.Range(0, 40).Select(i => new Karrenname($"Haus {i % 7}|Karren {i:00}", 100 + i * 37 % 211 * 5)).ToArray();
            string Lauf(double schritt, bool rueckwaerts)
            {
                var v = new Marktvergabe<Karrenname>(4);
                var plan = new SortedDictionary<string, string>(StringComparer.Ordinal);
                for (var jetzt = 0.0; jetzt < 3000; jetzt += schritt)
                {
                    foreach (var w in rueckwaerts ? wagen.Reverse() : wagen)
                        foreach (var an in new[] { w.Ankunft, w.Ankunft + 1300 })
                            if (jetzt >= an - 200 && jetzt < an + 20) v.Anmelden(w, an, w.Name);
                    v.Vergeben(jetzt, 20);
                    foreach (var w in wagen) if (v.Platz(w) is { } p) plan[$"{w.Name} {(jetzt >= w.Ankunft + 1300 ? 2 : 1)}"] = p.ToString();
                }
                return string.Join(";", plan.Select(e => e.Key + "=" + e.Value));
            }
            var soll = Lauf(1.2667 / 60, false);
            foreach (var (bilder, tempo) in new[] { (30, 1), (60, 16), (30, 16), (60, 32), (10, 8) })
                Pruefe.Gleich(soll, Lauf(1.2667 * tempo / bilder, tempo == 16), $"{bilder} Bilder je Sekunde, Tempo {tempo}");
            Pruefe.Gleich(4, soll.Split(';').Select(e => e[(e.IndexOf('=') + 1)..]).Distinct().Count(), "alle vier Plätze kommen vor");
        });

        yield return ("Marktparken: Zwei Wagen, die zugleich ankommen, bekommen verschiedene Plätze; wen der Spieler stehen lässt, dessen Platz bleibt seiner", () =>
        {
            var v = new Marktvergabe<Karrenname>(2);
            Karrenname a = new("A", 10), b = new("B", 10), c = new("C", 400), d = new("D", 900);
            v.Anmelden(b, 10, "B");
            v.Anmelden(a, 10, "A");
            v.Vergeben(9.9, 20);
            Pruefe.Wahr(v.Platz(a) is null, "noch nicht da");
            v.Vergeben(12, 20);
            Pruefe.Gleich(0, v.Platz(a), "A zuerst");
            Pruefe.Gleich(1, v.Platz(b), "B daneben");
            v.Halten(a, true, 12);
            v.Anmelden(c, 400, "C");
            v.Vergeben(401, 20);
            Pruefe.Gleich(1, v.Platz(c), "Platz 0 hält der Spieler");
            v.Halten(a, false, 410);
            v.Anmelden(d, 900, "D");
            v.Vergeben(901, 20);
            Pruefe.Gleich(0, v.Platz(d), "danach ist er wieder frei");
            v.Aufraeumen(w => w != d, 902);
            Pruefe.Wahr(v.Platz(d) is null, "verkauft");
        });
    }

    sealed record Karrenname(string Name, long Ankunft);
}
