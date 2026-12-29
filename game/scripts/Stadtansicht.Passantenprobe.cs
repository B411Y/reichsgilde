using System.Diagnostics;
using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;

namespace Reichsgilde;

/// <summary>
/// Probe „Weg A“ (Teil der <c>partial class Stadtansicht</c>): Passanten mit echtem Skelett aus MakeHuman/MPFB und Bewegungen von Quaternius
/// (<c>figuren/probe/passant_probe.glb</c> für Männer, <c>passant_probe_frau.glb</c> für Frauen, gebaut von <c>tools/modelle/passanten_probe.py</c>).
/// Nur mit der Startoption <c>--passantenprobe</c>.
///
/// <para>Zwei Stufen: nah (Zoom 25) ein echtes <see cref="Skeleton3D"/> mit <see cref="AnimationPlayer"/> je Figur – dieselbe <see cref="Figur"/>-Hülle
/// wie die Figuren aus Blender, also auch dieselben Sparregeln (<see cref="FigurImBildBewegen"/>) und die Oberflächendetails (Stoffe „tuch“ und
/// „leder“ der Material-Bibliothek, Schicht je Fläche in UV.y). Ab Zoom 50 (<see cref="FigurenHalbeRateAb"/>) zeichnet das Spiel die Probefiguren als
/// gebackene Vertex-Animation (VAT) in einem <see cref="MultiMesh"/> je Netz: Die Lage jeder Ecke in jedem Bild der sieben Clips liegt in einer
/// Textur, der Shader <c>figur_vat.gdshader</c> liest sie; die Skelette stehen dann still und unsichtbar. Gebacken wird beim Start im Spiel selbst
/// (eigene Lösung, kein Plugin), aus genau den Netzen, Gewichten und Clips der .glb.</para>
///
/// <para>Startoptionen: <c>--passantenprobe=1</c> ersetzt alle Passanten durch die Probefigur; <c>--passantenprobe=&lt;n&gt;</c> (n &gt; 1) zusätzlich
/// n Messfiguren, die um den Blickpunkt der Kamera beim Start hin und her gehen (zum Messen, z. B. 400); <c>--probestufe=auto|skelett|vat|vatfern</c>
/// erzwingt eine Stufe (Standard auto: Skelett bei Zoom 25, VAT nah ab 50, VAT fern ab 100).</para>
/// </summary>
public partial class Stadtansicht
{
    /// <summary>
    /// Eine Probedatei: Varianten (Netze „Nah_&lt;variante&gt;“ und „Fern_&lt;variante&gt;“) und die Maße aus dem Bericht von passanten_probe.py:
    /// Hüfthöhe (Kopf des Oberschenkelknochens), Meter je Sekunde, die „Gehen“ und „Tragen“ bei Takt 1 schaffen (Standfuß: so rutschen die Füße
    /// nicht), Höhe des Gesäßes über den Sohlen beim Sitzen.
    ///
    /// Seit dem Karrenumbau (Teil d) stehen die vier Zugtiere (<c>tiere/tier_&lt;pferd&gt;_&lt;fell&gt;.glb</c>) hinter den Menschen in derselben Liste:
    /// gebacken, zwischengespeichert und gezeichnet wird mit derselben Pipeline; <paramref name="Klips"/> ist ihre eigene Clipliste (null: <see cref="ProbeKlips"/>),
    /// <c>GehTempo</c> das Tempo (m/s) ihres Clips „Gehen“ bei Takt 1 (Pferd 1,3).
    /// </summary>
    /// <param name="Hoehe">Höhe des Modells (Scheitel) in Metern; bei den Völkern ab Art 4 setzt das Spiel den Maßstab = Körpergröße ÷ Hoehe (0 = Menschenmaß, Maßstab aus <see cref="FigurMasse"/>).</param>
    /// <param name="Schritt">Zusatzfaktor auf Tempo und Takt (kleine Völker gehen kürzere, schnellere Schritte als ihre Beinlänge allein ergäbe).</param>
    private sealed record ProbeArtDaten(string Datei, string[] Varianten, float Huefte, float GehTempo, float TragTempo, float Sitzhoehe, float Hoehe = 0, float Schritt = 1, string[]? Klips = null);

    /// <summary>Die zwei gebackenen Clips der Zugtiere (Reihenfolge der Zeilen in der VAT-Textur): Stehen (2 Bilder/s) und Gehen (24 Bilder/s). Ziehen, Fressen, die Stehen-Varianten
    /// und Anfahren/Anhalten backt das Spiel nicht (ab Zoom 50 zeigt das Tier dafür Stehen bzw. Gehen): sonst läge der Tierspeicher bei rund 22 statt 12 MB und die
    /// Passanten über 100 MB; das Skelett (nah) kennt alle Clips.</summary>
    private static readonly string[] TierKlips = { "Stehen", "Gehen" };

    /// <summary>Pferd: dazu Gehen in der Linkskurve und in der Rechtskurve (Biegung der Wirbelsäule; gewählt nach dem Knickwinkel des Gespanns, <see cref="KarrenVatEintragen"/>).</summary>
    private static readonly string[] PferdKlips = { "Stehen", "Gehen", "Gehen_Links", "Gehen_Rechts" };

    private static readonly ProbeArtDaten[] ProbeArten =
    {
        new("figuren/probe/passant_probe", new[] { "cotte", "gugel", "rock", "bettler", "kutte" }, 0.933f, 1.287f, 0.898f, 0.446f),
        new("figuren/probe/passant_probe_frau", new[] { "haube", "gebende", "bettler" }, 0.822f, 1.118f, 0.786f, 0.389f),
        // Orks und Oger (Vollausbau Schritt 3, Nutzer und Vorlage 09.11.): nur Männer, barfuß; der Ork in geflicktem Lederwams und leicht gebeugt,
        // der Oger in Sackleinen (ocker)
        new("figuren/probe/passant_probe_ork", new[] { "wams" }, 0.920f, 1.213f, 0.854f, 0.439f),
        new("figuren/probe/passant_probe_oger", new[] { "sack" }, 0.952f, 1.258f, 0.886f, 0.449f),
        // Zwerge, Elben, Halblinge (Völker-Passanten): Maße aus dem Bericht von passanten_probe.py (hoehe_m, huefte_m, Tempo, Sitzhöhe)
        new("figuren/probe/passant_probe_zwerg", new[] { "cotte", "gugel", "rock", "bettler", "kutte" }, 0.841f, 0.922f, 0.634f, 0.371f, 1.573f),
        new("figuren/probe/passant_probe_zwergin", new[] { "haube", "gebende", "bettler" }, 0.756f, 0.804f, 0.556f, 0.307f, 1.479f),
        new("figuren/probe/passant_probe_elb", new[] { "cotte", "gugel", "rock", "bettler", "kutte" }, 0.977f, 1.462f, 1.028f, 0.496f, 1.826f, 1.1f),
        new("figuren/probe/passant_probe_elbin", new[] { "haube", "gebende", "bettler", "offen" }, 0.839f, 1.220f, 0.848f, 0.445f, 1.635f, 1.08f),
        new("figuren/probe/passant_probe_halbling", new[] { "cotte", "gugel", "rock", "bettler", "kutte" }, 0.881f, 1.009f, 0.697f, 0.373f, 1.675f),
        new("figuren/probe/passant_probe_halblingin", new[] { "haube", "gebende", "bettler" }, 0.781f, 0.850f, 0.601f, 0.313f, 1.532f),
        // Zugtiere (Karren-Umbau Teil d, Art 4 bis 7): zwei Felle je Tier; Netze „Nah_<tier>“ und „Fern_<tier>“, Tempo des Clips „Gehen“ in m/s
        new("tiere/tier_pferd_rotbraun", new[] { "pferd" }, 0f, 1.3f, 0f, 0f, Klips: PferdKlips),
        new("tiere/tier_pferd_schwarzbraun", new[] { "pferd" }, 0f, 1.3f, 0f, 0f, Klips: PferdKlips),
        // dritte Fellfarbe des Pferds (Fuchs; 23.11.2026): ans Ende gestellt, damit die Nummern der übrigen Tiere gleich bleiben (<see cref="ZugtierArt"/>)
        new("tiere/tier_pferd_fuchs", new[] { "pferd" }, 0f, 1.3f, 0f, 0f, Klips: PferdKlips),
    };

    /// <summary>Körpergröße in Metern (Mitte der Spanne, je Figur ±5 cm gestreut): Zwerg 1,30–1,40, Elb 1,80–1,90, Halbling 1,05–1,15; Frauen 5 % kleiner.</summary>
    private static float ProbeKoerpergroesse(Volk volk, bool frau, int nummer)
    {
        var mitte = volk switch { Volk.Zwerg => 1.35f, Volk.Elb => 1.85f, _ => 1.10f };
        var streu = ((Streuung(nummer, 307) & 0xFFFF) / 65535f - 0.5f) * 0.10f;
        return (mitte + streu) * (frau ? FrauenGroesse : 1f);
    }

    /// <summary>Ist die Probefigur ein Zwerg, Elb oder Halbling (Art 4 bis 9, eigene Proportionen und Größe)?</summary>
    private static bool ProbeKleinesVolk(int art) => art is >= 4 and < ProbeErsteTierart;

    /// <summary>
    /// Erbgut der Probefiguren, daraus Bartform und Bartwuchs: das Erbgut aus dem Rezept des Baukastens (<see cref="BaukastenProbeEinsetzen"/> trägt es ein,
    /// bei Familienpersonen ihr echtes), sonst fest aus Volk und Nummer (<see cref="FigurenBaukasten.ErbgutFuer"/>, nichts im Spielstand).
    /// </summary>
    private static readonly Dictionary<(Volk, int), Erbgut> _probeErbgut = new();
    private static Erbgut ProbeErbgut(Volk volk, int nummer)
    {
        if (!_probeErbgut.TryGetValue((volk, nummer), out var e))
            _probeErbgut[(volk, nummer)] = e = FigurenBaukasten.ErbgutFuer(volk, nummer);
        return e;
    }

    /// <summary>
    /// Bartnetz nach Erbgut (<c>SichtbarerWert("bartwuchs", Geschlecht)</c>, Form aus „bartform“) – nur Zwerge. Männer: Vollbart, geflochten mit einem Zopf
    /// oder zwei Zöpfen (je ein Drittel der Form). Zwerginnen: meist bartlos (Wert unter 120), ab 120 ein kurzer Bart, ab 180 (selten) geflochten
    /// – so die Vorgabe des Nutzers; das Spielbuch (erbgut.md) schreibt den Zwerginnen noch häufiger einen Bart zu.
    /// </summary>
    private static string? ProbeBartnetzFuer(FigurAussehen a, int nummer)
    {
        if (a.Volk != Volk.Zwerg) return null;
        var gene = ProbeErbgut(a.Volk, nummer);
        var wuchs = gene.SichtbarerWert("bartwuchs", a.Frau ? Geschlecht.Frau : Geschlecht.Mann);
        if (a.Frau) return wuchs >= 180 ? "bartzopf" : wuchs >= 120 ? "bartkurz" : null;
        return (gene.SichtbarerWert("bartform") * 3 / 256) switch { 0 => "bart", 1 => "bartzopf", _ => "bartgabel" };
    }

    /// <summary>
    /// Bartton nach Erbgut: etwas dunkler als das Kopfhaar, mit „haar_rot“ röter (Bärte sind oft rötlicher als das Haar); graues Haar bleibt grau,
    /// nur eine Spur dunkler. Zwerge tragen ihren Bart in diesem Ton, nicht in der Haarfarbe.
    /// </summary>
    private static Color ProbeBartton(Color haar, Volk volk, int nummer)
    {
        var rot = ProbeErbgut(volk, nummer).SichtbarerWert("haar_rot") / 255f;
        if (haar == GrauesHaar) return new Color(haar.R * 0.92f, haar.G * 0.92f, haar.B * 0.92f);
        return new Color(Math.Min(1f, haar.R * (0.88f + 0.30f * rot)), haar.G * (0.76f - 0.10f * rot), haar.B * (0.68f - 0.14f * rot));
    }

    /// <summary>
    /// Der Bart bekommt im Alpha seiner Eckenfarbe den Abstand von der Oberkante in Vierteln eines Meters (0 = Oberlippe, 1 = 25 cm tiefer): so kann
    /// der Shader den Übergang zur Haut, die Mundfuge zwischen Schnurrbart und Vollbart und die Strähnen ohne Blender zeichnen
    /// (<c>figur.gdshader</c>, <c>figur_vat.gdshader</c>).
    /// </summary>
    private static Color[] ProbeBartAbstand(Godot.Collections.Array arrays)
    {
        var ecken = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var farben = arrays[(int)Mesh.ArrayType.Color].AsColorArray();
        var oben = ecken.Max(e => e.Y);
        return farben.Select((c, i) => new Color(c.R, c.G, c.B, Math.Clamp((oben - ecken[i].Y) / 0.25f, 0f, 1f))).ToArray();
    }

    private static readonly Dictionary<Mesh, ArrayMesh> _probeKopfNetze = new();
    /// <summary>Eingepasster Hut oder Bart mit Abstand im Alpha, einmal je Netz der Datei.</summary>
    private static Mesh ProbeKopfNetz(Mesh netz, int art, string name)
    {
        if (_probeKopfNetze.TryGetValue(netz, out var fertig)) return fertig;
        var arrays = netz.SurfaceGetArrays(0);
        KopfteilEinpassen(arrays, art, name);
        if (name.StartsWith("Zub_bart")) arrays[(int)Mesh.ArrayType.Color] = ProbeBartAbstand(arrays);
        var neu = new ArrayMesh();
        neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return _probeKopfNetze[netz] = neu;
    }

    private static void KopfteilEinpassen(Godot.Collections.Array arrays, int art, string name)
    {
        if (art == 5 && name == "Zub_bartkurz") KinnbartEinpassen(arrays);
        if (name is not ("Zub_stroh" or "Zub_eisenhut" or "Zub_barett")) return;
        // Die eingebaute Haube und der Haaransatz reichten vorn durch die Hutkrone.
        // Der äußere Rand der Krempe bleibt an seinem Ort.
        var ecken = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        float mitte = (ecken.Min(p => p.Z) + ecken.Max(p => p.Z)) * .5f;
        bool frau = art is 1 or 5 or 7 or 9;
        float vorn = name == "Zub_stroh" ? (frau ? 1.19f : 1.39f)
            : name == "Zub_eisenhut" ? 1.35f : 1.24f;
        for (int i = 0; i < ecken.Length; i++)
        {
            var p = ecken[i];
            var r = new Vector2(p.X, p.Z - mitte);
            if (r.LengthSquared() > .145f * .145f) continue;
            ecken[i] = new Vector3(p.X * 1.07f, p.Y, mitte + r.Y * (r.Y < 0 ? 1.06f : vorn));
        }
        arrays[(int)Mesh.ArrayType.Vertex] = ecken;
    }

    // Der alte Kurzbart der Zwergin ragte 5 cm vor das Kinn und verdeckte die Lippen.
    // Im Ruheraum unter die Unterlippe setzen und zur Kinnspitze hin nach unten führen.
    private static void KinnbartEinpassen(Godot.Collections.Array arrays)
    {
        var ecken = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        for (int i = 0; i < ecken.Length; i++)
        {
            var p = ecken[i];
            ecken[i] = new Vector3(p.X * .64f, 1.305f + (p.Y - 1.345f) * .74f,
                .124f + (p.Z - .14f) * .33f);
        }
        arrays[(int)Mesh.ArrayType.Vertex] = ecken;
    }

    private readonly Dictionary<(ShaderMaterial, Color), ShaderMaterial> _probeBartTonStoffe = new();

    /// <summary>Erste Art der Zugtiere in <see cref="ProbeArten"/> (davor vier Menschen- und sechs Völkerarten).</summary>
    private const int ProbeErsteTierart = 10;

    /// <summary>Die Clips einer Art: die der Menschen oder die der Zugtiere.</summary>
    private static string[] ProbeKlipsVon(int art) => ProbeArten[art].Klips ?? (art switch
    {
        >= 2 and < ProbeErsteTierart => FreieGehklips,
        _ => ProbeKlips
    });

    /// <summary>Datei der Probe nach Volk und Geschlecht: Orks und Oger haben eigene Dateien (auch Frauen nehmen sie: es gibt nur Männer).</summary>
    /// <summary>Netze der Ork- und Oger-Dateien, die nie gezeigt werden (die Dateien enthalten alle Netze des gemeinsamen Bauskripts).</summary>
    private static readonly HashSet<string> ProbeUnfreiOhne = new(StringComparer.Ordinal) { "Fuss_halb", "Fuss_holz", "Zub_stroh", "Zub_eisenhut" };

    private static int ProbeArtVon(FigurAussehen a) => ProbeArtVon(a.Volk, a.Frau);

    private static int ProbeArtVon(Volk volk, bool frau) => volk switch
    {
        Volk.Ork => 2, Volk.Oger => 3,
        Volk.Zwerg => frau ? 5 : 4, Volk.Elb => frau ? 7 : 6, Volk.Halbling => frau ? 9 : 8,
        _ => frau ? 1 : 0,
    };

    private static Volk ProbeVolkVon(int art) => art switch
    {
        2 => Volk.Ork, 3 => Volk.Oger, 4 or 5 => Volk.Zwerg, 6 or 7 => Volk.Elb, 8 or 9 => Volk.Halbling, _ => Volk.Mensch,
    };

    /// <summary>Lederwams und Sackleinen der Orks und Oger (sRGB): Leder braun, Sackleinen ungefärbt.</summary>
    private static readonly Color[] ProbeLeder = { new(0.34f, 0.24f, 0.15f), new(0.28f, 0.20f, 0.13f), new(0.40f, 0.30f, 0.19f), new(0.22f, 0.17f, 0.12f) };
    private static readonly Color[] ProbeSackleinen = { new(0.62f, 0.50f, 0.30f), new(0.58f, 0.49f, 0.33f), new(0.66f, 0.55f, 0.36f) }; // hell bis ocker

    /// <summary>Die Clips der Probe in der Reihenfolge ihrer Zeilen in der VAT-Textur (wie BEWEGUNGEN im Blender-Skript).</summary>
    private static readonly string[] ProbeKlips = { "Stehen", "Gehen", "Tragen", "Reden", "Sitzen", "Hacken", "Buecken", "Kauern", "Betteln", "Ziehen", "Nebenhergehen", "SitzenBock" };

    // Platz 1 bleibt für den unveränderten Arbeitsclip mit Rückenlast frei.
    // Freies Gehen nutzt drei eigene Schleifen, auch für den fußfesten Bestand.
    private static readonly string[] FreieGehklips = [.. ProbeKlips, "Gang1/Schritt", "Gang2/Schritt", "Gang0/Schritt"];

    /// <summary>Die Zeile, die Figur und Laterne in der gebackenen Arbeitsfassung gemeinsam zeigen.</summary>
    private static int GebackeneZeile(Figur f) => FigurenLod.GebackeneZeile(ProbeKlips, f.ProbeArt, f.GehtFrei, f.Gang, f.KiKlip);

    /// <summary>Fußformen (eigene Netze „Fuss_&lt;form&gt;“, nah und fern dieselben): Halbschuh aus Leder, Holzschuh, barfuß (nur Bettler).</summary>
    private static readonly string[] ProbeFussformen = { "halb", "holz", "barfuss" };

    // „Gehen“ und „Tragen“ haben seit Runde 3 die Schrittweite für das Tempo der Passanten (im Blender-Skript verstärkt, SCHRITT): Takt nahe 1,
    // nicht gehetzt, und die Füße rutschen nicht (die Bremse ×0,7 aus Runde 2 ließ sie rutschen).

    /// <summary>Bilder je Sekunde der gebackenen Clips (wie in Blender).</summary>
    // 12 statt 24 (09.11.): halber Grafikspeicher; der Shader mischt zwischen zwei Bildern, die Abweichung zeigt --probepruefen=1
    private const int ProbeVatBilder = 12;

    /// <summary>Bilder je Sekunde eines Clips: „Hacken“ ist schnell (bei 12 Bildern/s lag die Axthand zwischen zwei Bildern bis 40 cm daneben)
    /// und bleibt bei 24 (kleine Völker 12). Langsame Clips (Sitzen, Kauern, Betteln, der Bock-Fahrer) brauchen nur 6: ihre Zeilen in der Textur halbieren sich bei
    /// höchstens 3,5 mm Abweichung (der Shader mischt zwischen zwei Bildern, Messwerte mit <c>--probepruefen=1</c>); so bleiben die Zieher-Clips
    /// unter 100 MB. Alle übrigen 12, bei Zwergen, Elben und Halblingen (Art 4 bis 9) nur 8: spart etwa ein Drittel der Texturen; die VAT zeigt sie erst ab Zoom 50.
    /// Der Ruhe-Clip „Stehen“ der Passanten (seit 14.11.2026 je Volk und Geschlecht eigen, 5 s statt 2,5 s, nur Atmen und Gewichtsverlagerung) hat die
    /// halbe Bildzahl seiner Art: so bleibt seine Zeilenzahl und der VAT-Speicher wie vorher.</summary>
    private static double ProbeVatBilderFuer(string klip, int art = 0) => klip switch
    {
        "Gehen" when art is 2 or 3 => 24,
        "Gang0/Schritt" or "Gang1/Schritt" or "Gang2/Schritt" => 24,
        "Hacken" => ProbeKleinesVolk(art) ? ProbeVatBilder : 24,
        "Sitzen" or "Kauern" or "Betteln" or "SitzenBock" => ProbeVatBilder / 2,
        "Stehen" when art >= ProbeErsteTierart => 1.0 / 3, // das Tier steht und atmet (6 s Schleife): 2 Bilder, der Shader mischt (Dreieckswelle)
        "Stehen" => (ProbeKleinesVolk(art) ? ProbeVatBilderKleineVoelker : ProbeVatBilder) / 2.0,
        "Gehen" or "Ziehen" or "Gehen_Links" or "Gehen_Rechts" when art >= ProbeErsteTierart => 24, // Zugtiere: 24 Bilder/s (bei 12 wich die Mitte zwischen zwei Bildern bis 9 cm ab, bei 24 rund 1 cm)
        _ => ProbeKleinesVolk(art) ? ProbeVatBilderKleineVoelker : ProbeVatBilder,
    };

    private const int ProbeVatBilderKleineVoelker = 8;

    private static readonly string? ProbeOption = Wasserarten.Startoption("passantenprobe");
    /// <summary>Sind die Passanten Figuren mit Skelett (Weg A)? Seit Schritt 5 des Vollausbaus der Normalfall; <c>--passantenprobe=0</c> holt die
    /// Figuren aus Blender zurück (zum Vergleichen).</summary>
    private static readonly bool ProbeAktiv = ProbeOption is null or not ("0" or "aus");
    private static readonly int ProbeMessfigurenZahl = int.TryParse(ProbeOption, out var n) && n > 1 ? n : 0;
    private static readonly Volk? ProbeVolkErzwingen = Enum.TryParse<Volk>(Wasserarten.Startoption("passantenvolk"), true, out var erzwungenesVolk) ? erzwungenesVolk : null;
    private static readonly string? ProbeVoelkerMischen = Wasserarten.Startoption("passantenvoelker");
    private static readonly bool ProbeFrauenErzwingen = Wasserarten.Startoption("passantenfrau") == "1";
    private static readonly string ProbeStufe = Wasserarten.Startoption("probestufe") ?? "auto";
    /// <summary><c>--probeklip=&lt;Clip&gt;</c>: alle Messfiguren mit diesem Clip (z. B. Buecken, Kauern, Betteln), zum Ansehen einzelner Bewegungen.</summary>
    private static readonly string? ProbeKlipOption = Wasserarten.Startoption("probeklip");

    /// <summary>Zeichnet die Probe gerade gebacken (VAT) statt mit Skelett? Gilt für alle Probefiguren zugleich.</summary>
    private static bool _probeVat;
    private bool _probeFern, _probeVatVersucht;

    /// <summary>Wie eine Probefigur in der VAT-Stufe aussieht (Datei, Netz-Variante, Palettenplätze der fünf Farben).</summary>
    private sealed record ProbeTracht(int Art, int Variante, int Gewand, int Beinkleid, int Haut, int Haar, int Kopf, int Fuss, string[] Zubehoer, bool Stadtbarett, bool Bart, int BartFarbe, string Frisur, Color HaarTon, HaarRuhe.Schnitt Schnitt);

    /// <summary>Figurstoffe mit Bart (Zone 6 in Haarfarbe), je Stoff ohne Bart einmal angelegt.</summary>
    private readonly Dictionary<ShaderMaterial, ShaderMaterial> _probeBartStoffe = new();
    private readonly Dictionary<Figur, ProbeTracht> _probeTrachten = new();
    /// <summary>Alle Farben der Probefiguren (linear) für den VAT-Shader; Platz in der Liste = Index im Shader.</summary>
    private readonly List<Color> _probePalette = new();

    // Gedeckte Farben um 1400 (Pflanzenfarben, sRGB): Krapp, Waid, Wau, Walnuss, Eichenrinde, ungefärbte Wolle und Leinen, Loden, Waid mit Wau (grün)
    private static readonly Color[] ProbeGewandfarben =
    {
        new(0.45f, 0.22f, 0.17f), new(0.24f, 0.30f, 0.40f), new(0.56f, 0.48f, 0.27f), new(0.33f, 0.24f, 0.16f), new(0.40f, 0.33f, 0.22f),
        new(0.62f, 0.57f, 0.47f), new(0.40f, 0.39f, 0.35f), new(0.30f, 0.36f, 0.24f), new(0.32f, 0.22f, 0.26f), new(0.52f, 0.38f, 0.22f),
    };
    // Beinlinge: meist graubeige Wolle (Vorlage 09.11.), einige dunkler oder gefärbt
    private static readonly Color[] ProbeBeinkleidfarben =
    {
        new(0.50f, 0.47f, 0.40f), new(0.44f, 0.41f, 0.35f), new(0.55f, 0.51f, 0.43f), new(0.40f, 0.38f, 0.33f), new(0.28f, 0.24f, 0.20f),
        new(0.25f, 0.27f, 0.32f), new(0.42f, 0.24f, 0.19f),
    };
    /// <summary>Hauben und Gebende: ungebleichtes Leinen und gefärbtes Tuch. Klicktest NAS 09.11.: das Beige (0,62/0,56/0,44) lag zu nah an der Haut,
    /// die Haube las sich als Glatze; darum dunkler und kühler, dazu mehr gefärbte (Ocker, Blassblau, Rötlich, Moosgrün, Dunkelbraun). Am Modell
    /// setzen sich Hauben zusätzlich mit Saum und Haaransatz ab (passanten_probe.py).</summary>
    /// <summary>Hauben der Frauen (Vorlage des Nutzers, NAS-Klicktest 09.11.: im Spiel grau, beige oder rosa statt ocker): eigene Auswahl aus Ocker
    /// und Abwandlungen – Ocker, Senf, dunkles Ocker, helles Ocker, Blassblau, Rostrot; meist Ocker. Der weiße Innenrand ist fest im Modell.</summary>
    private static readonly Color[] ProbeHauben =
    {
        new(0.72f, 0.50f, 0.18f), new(0.66f, 0.46f, 0.16f), new(0.70f, 0.56f, 0.16f), new(0.58f, 0.40f, 0.14f), new(0.78f, 0.58f, 0.24f),
        new(0.72f, 0.50f, 0.18f), new(0.42f, 0.52f, 0.66f), new(0.62f, 0.30f, 0.18f),
    };
    private static readonly Color[] ProbeLeinen =
    {
        new(0.50f, 0.47f, 0.38f), new(0.46f, 0.43f, 0.35f), new(0.55f, 0.52f, 0.43f),
        new(0.62f, 0.48f, 0.28f), new(0.40f, 0.50f, 0.60f), new(0.60f, 0.40f, 0.36f), new(0.38f, 0.46f, 0.32f), new(0.30f, 0.22f, 0.17f),
    };
    /// <summary>Hautfarben je Volk (sRGB), bei Menschen etwas gestreut; kräftiger als die Hautfarbe der Blender-Figuren, die im Spiel fast weiß wirkte.</summary>
    private static Color ProbeHaut(Volk volk, int nummer) => volk switch
    {
        Volk.Elb => new Color(0.80f, 0.66f, 0.56f),
        Volk.Zwerg => new Color(0.72f, 0.50f, 0.40f),
        Volk.Halbling => new Color(0.75f, 0.55f, 0.43f),
        Volk.Ork => new Color(0.38f, 0.46f, 0.28f),
        Volk.Oger => new Color(0.48f, 0.45f, 0.40f),
        _ => (Streuung(nummer, 233) % 4) switch
        {
            0 => new Color(0.76f, 0.57f, 0.45f), 1 => new Color(0.70f, 0.51f, 0.40f), 2 => new Color(0.66f, 0.47f, 0.36f), _ => new Color(0.79f, 0.60f, 0.48f),
        },
    };

    /// <summary>
    /// Setzt eine Probefigur als Kind von <paramref name="eltern"/> ein: das Netz „Nah_&lt;variante&gt;“ und die Kiste („Last“, nur beim Tragen),
    /// eingefärbt über das Material der Tracht (<see cref="FigurStoff"/>, dieselben fünf Zonen) in gedeckten Pflanzenfarben. Frauen bekommen die
    /// Frauen-Datei; Völker sind vorerst nur gleichmäßig skaliert.
    /// </summary>
    /// <param name="innen">Figur eines Innenraums (Baukasten): bleibt immer beim Skelett, kommt nicht in die gebackene Stufe (VAT) und backt nichts nach.</param>
    private Figur? ProbefigurEinsetzen(Node3D eltern, FigurAussehen aussehen, int nummer, string? rolle = null, bool innen = false, bool aussenFest = false, bool geleit = false)
    {
        // Zum Ansehen: --passantenvolk=<Zwerg|Elb|Halbling|Mensch|Ork|Oger> macht alle Passanten zu diesem Volk, --passantenfrau=1 alle zu Frauen
        if (!geleit && ProbeVolkErzwingen is { } erzwungen) aussehen = aussehen with { Volk = erzwungen };
        if (!geleit && ProbeFrauenErzwingen) aussehen = aussehen with { Frau = true };
        var art = ProbeArtVon(aussehen);
        var daten = ProbeArten[art];
        var unfrei = art is 2 or 3; // Orks und Oger
        if (Modell(daten.Datei) is not { } szene) return null;
        var bettler = rolle == "Bettler";
        var variante = Array.IndexOf(daten.Varianten, bettler ? "bettler"
            : !aussehen.Frau && rolle == "Mönch" ? "kutte" : !aussehen.Frau && rolle == "Ratsherr" ? "rock" : "");
        // Die Gewichte der Geleittrachten passen zum kurzen Männergewand.
        if (geleit) variante = Array.IndexOf(daten.Varianten, "cotte");
        if (variante < 0) variante = unfrei ? 0 : ProbeVarianteFuer(aussehen, nummer);
        // Elbinnen tragen das Haar oft offen (statt Haube), wenn nichts auf dem Kopf sitzt
        if (art == 7 && daten.Varianten[variante] == "haube" && aussehen.Kopf == Kopfbedeckung.Keine && Streuung(nummer, 311) % 2 == 0)
            variante = Array.IndexOf(daten.Varianten, "offen");
        var fuss = unfrei ? 2 : ProbeFussFuer(rolle, nummer); // Orks und Oger barfuß
        var zubehoer = ProbeZubehoerFuer(aussehen, daten.Varianten[variante]);
        var bartnetz = ProbeBartnetzFuer(aussehen, nummer);
        if (bartnetz != null) zubehoer = zubehoer.Append(bartnetz).ToArray();
        bool frei = FigurenBaukasten.KopfFrei(aussehen.Kopf, daten.Varianten[variante]);
        var schnitt = frei ? HaarRuhe.Schnitt.Frei :
            daten.Varianten[variante] is "gugel" or "kutte" ? HaarRuhe.Schnitt.Gugel : HaarRuhe.Schnitt.Haube;
        var frisur = schnitt == HaarRuhe.Schnitt.Gugel ? "" : KopfVorschau.FormFuer(HaarSitze[art].Gruppe, ProbeErbgut(aussehen.Volk, nummer).SichtbarerWert("frisur"));
        if (frei && innen && !aussenFest && !HaarBartKopf.TressfxDa) frisur = "";
        // Bart bzw. Stoppeln (Vorlage 09.11.): zwei von drei Männern, nicht bei Mönchen – Zone 6 der Gesichtshaut in Haarfarbe statt Haut
        var bart = art == 0 && daten.Varianten[variante] != "kutte" && Streuung(nummer, 251) % 3 != 0
            || art == 4 // Zwerge: immer Bartzone auf den Wangen (unter dem Bartnetz)
            || art == 8 && ProbeErbgut(aussehen.Volk, nummer).SichtbarerWert("bartwuchs", Geschlecht.Mann) >= 55; // Halblinge: nur mit kräftigem Wuchs Stoppeln
        // Woran man die Rolle erkennt, bleibt (Ratsherr rot, Mönch braun, Bote blau, Witwe schwarz, Bettler grau); sonst gedeckte Pflanzenfarben
        // Das Oberhaupt eines Hauses trägt die Farbe seines Hauses (Baukasten: in Kontor, Wohnstube und Ratssitzung dieselbe)
        var eigeneFarbe = geleit || rolle is "Ratsherr" or "Bürgersohn" or "Mönch" or "Witwer" or "Bote" or "Bettler" or "Oberhaupt";
        // Kopffarbe: Schwarz (Barett, Witwe) und Weiß (Nonne) bleiben; Hauben und Schürzen in Leinen, Gugeln der Männer in Gewandfarben
        var festeKopffarbe = geleit || aussehen.Kopffarbe == Schwarz || aussehen.Kopffarbe.R > 0.85f;
        aussehen = aussehen with
        {
            Gewand = unfrei ? (art == 2 ? ProbeLeder[Streuung(nummer, 211) % ProbeLeder.Length] : ProbeSackleinen[Streuung(nummer, 211) % ProbeSackleinen.Length])
                : eigeneFarbe ? aussehen.Gewand : ProbeGewandFuer(rolle, nummer),
            Beinkleid = ProbeBeinkleidfarben[Streuung(nummer, 223) % ProbeBeinkleidfarben.Length],
            Kopffarbe = festeKopffarbe ? aussehen.Kopffarbe
                : aussehen.Frau && daten.Varianten[variante] is "haube" or "bettler" ? ProbeHauben[Streuung(nummer, 227) % ProbeHauben.Length]
                : aussehen.Frau || aussehen.Schuerze ? ProbeLeinen[Streuung(nummer, 227) % ProbeLeinen.Length] : ProbeGewandfarben[Streuung(nummer, 229) % ProbeGewandfarben.Length],
            Haut = ProbeHaut(aussehen.Volk, nummer),
        };
        var (_, huefte, _, groesse) = FigurMasse(aussehen.Volk);
        // Der Frauenkörper ist schon kleiner gebaut: dieselben Völkerfaktoren, aber kein zweites Verkleinern
        var massstab = huefte / 0.92f * groesse.Y;
        // Zwerge, Elben, Halblinge: eigenes Modell mit eigenen Proportionen, der Maßstab bringt es auf die Körpergröße des Volks
        if (ProbeKleinesVolk(art)) massstab = ProbeKoerpergroesse(aussehen.Volk, aussehen.Frau, nummer) / daten.Hoehe;
        var modell = szene.Instantiate<Node3D>();
        modell.Scale = Vector3.One * massstab;
        eltern.AddChild(modell);
        var spieler = modell.FindChildren("*", nameof(AnimationPlayer), true, false).OfType<AnimationPlayer>().First();
        spieler.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
        if (_figurSchleifen.Add(daten.Datei))
            foreach (var name in spieler.GetAnimationList())
                spieler.GetAnimation(name).LoopMode = Animation.LoopModeEnum.Linear;
        var figur = new Figur
        {
            Modell = modell, Spieler = spieler, Nummer = nummer, Probe = true, ProbeArt = art, ProbeBettler = bettler, ProbeInnen = innen,
            ProbeRuecklast = zubehoer.Contains("kiepe") || zubehoer.Contains("buendel"),
            Beinfaktor = daten.Huefte / 0.92f * massstab * daten.Schritt, Kniehoehe = (daten.Sitzhoehe + 0.02f) * massstab,
        };
        var stoff = FigurStoff(aussehen);
        if (bart)
        {
            if (!_probeBartStoffe.TryGetValue(stoff, out var mitBart))
            {
                mitBart = (ShaderMaterial)stoff.Duplicate();
                mitBart.SetShaderParameter("bart", true);
                _probeBartStoffe[stoff] = mitBart;
            }
            stoff = mitBart;
        }
        var bartton = ProbeBartton(aussehen.Haar, aussehen.Volk, nummer);
        foreach (var teil in modell.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
        {
            var name = teil.Name.ToString();
            if (name != $"Nah_{daten.Varianten[variante]}" && name != $"Fuss_{ProbeFussformen[fuss]}" && name != "Last" && name != "Werkzeug"
                && !(name.StartsWith("Zub_") && zubehoer.Contains(name[4..])) && !(innen && (geleit ? name == "Hellebarde" && aussehen.Last == Last.Hellebarde : ProbeNurSkelett(name)))) { teil.QueueFree(); continue; }
            if (frei && frisur.Length > 0 && name.StartsWith("Nah_") && teil.Mesh is ArrayMesh kleid)
                teil.Mesh = FreierKopf(kleid);
            teil.MaterialOverride = stoff;
            if (name is "Zub_stroh" or "Zub_eisenhut" or "Zub_barett" || name.StartsWith("Zub_bart"))
                teil.Mesh = ProbeKopfNetz(teil.Mesh, art, name);
            if (name.StartsWith("Zub_bart"))
            {
                if (!_probeBartTonStoffe.TryGetValue((stoff, bartton), out var bartStoff))
                {
                    bartStoff = (ShaderMaterial)stoff.Duplicate();
                    bartStoff.SetShaderParameter("bartnetz", true);
                    bartStoff.SetShaderParameter("haar", bartton);
                    _probeBartTonStoffe[(stoff, bartton)] = bartStoff;
                }
                teil.MaterialOverride = bartStoff;
            }
            if (name is "Last" or "Werkzeug" || ProbeNurSkelett(name)) { teil.Visible = false; figur.Werkzeuge[name] = teil; }
            figur.Teile.Add(teil);
        }
        var sk = modell.FindChildren("*", nameof(Skeleton3D), true, false).OfType<Skeleton3D>().First();
        FrisurAnlegen(figur, sk, frisur, aussehen.Haar, innen && !aussenFest, nah: false, schnitt, haut: aussehen.Haut);
        if (art == 0 && daten.Varianten[variante] is "gugel" or "kutte")
            figur.Zipfel = new GugelKette(sk);
        FingerStufeAnlegen(figur, modell, innen);
        StoffAnlegen(figur, modell, innen); // Rock mit Kettenknochen: Federwahl (Stadtansicht.Stoff.cs)
        if (!innen)
        {
            bool stadtbarett = FigurenBaukasten.TraegtBarett(art, aussehen.Kopf, daten.Varianten[variante]);
            if (FigurenBaukasten.StadtkoerperErlaubt(art, rolle, aussehen.Kopf, daten.Varianten[variante], frisur, aussehen.Schuerze, aussehen.Last)
                && art < Koerperarten.Length && Koerperarten[art] is { } koerper && KoerperDa(koerper))
            {
                var kopfschnitt = stadtbarett ? HaarRuhe.Schnitt.Barett : schnitt;
                figur.KoerperBauen = () => KoerperAnlegen(figur, koerper, frisur, aussehen.Haar, bartnetz, bartton, kopfschnitt);
                figur.FernBauen = inSchritten => FernkoerperAnlegen(figur, koerper, frisur, kopfschnitt, bartnetz, bartton, inSchritten);
            }
            figur.GehenDauer = spieler.GetAnimation("Gehen").Length;
            if (art is 2 or 3 && !figur.ProbeRuecklast)
            {
                figur.Gehclip = _gangbau.Einrichten(sk, spieler, art, figur.Gang); // dasselbe Skelett wie oben
            }
            _probeTrachten[figur] = new ProbeTracht(art, variante, ProbeFarbe(aussehen.Gewand), ProbeFarbe(aussehen.Beinkleid), ProbeFarbe(aussehen.Haut),
                ProbeFarbe(aussehen.Haar), ProbeFarbe(aussehen.Kopffarbe), fuss, zubehoer,
                stadtbarett,
                bart, bart ? ProbeFarbe(bartton) : 0, frisur, aussehen.Haar, schnitt);
            ProbeArtAnfordern(art);
            if (_probeVat && ProbeArtGebacken(art)) modell.Visible = false;
        }
        BewegungSetzen(figur, "Stehen");
        return figur;
    }

    /// <summary>
    /// Fußform nach Rolle (Schritt 1 des Vollausbaus): barfuß nur der Bettler; Holzschuhe für Arme und Bauern (Tagelöhner, Knecht, Hirte,
    /// Feldarbeiter, Holzsammler); Halbschuhe aus Leder für Bürger, Krämer, Boten, Mönche, Ratsherren, Witwen und Torwächter. Ohne Rolle
    /// (Messfiguren) nach der Nummer Halb- oder Holzschuh.
    /// </summary>
    private static int ProbeFussFuer(string? rolle, int nummer) => rolle switch
    {
        "Bettler" => 2,
        "Tagelöhner" or "Knecht" or "Hirte" or "Feldarbeiter" or "Holzsammler" or "Fuhrmann" => 1,
        null => (int)(Streuung(nummer, 241) % 2),
        _ => 0,
    };

    /// <summary>Männer: Gugel bei Kapuze; mit Hut (Stroh, Barett, Eisen) Cotte oder langer Rock, sonst nach der Nummer Cotte, Gugel oder langer
    /// Rock. Frauen: Gebende bei Schleier, sonst Haubennetz (bei freiem Kopf ohne Haube). Bettler, Mönch und Ratsherr wählt die
    /// Rolle (<see cref="ProbefigurEinsetzen"/>).</summary>
    private static int ProbeVarianteFuer(FigurAussehen a, int nummer)
    {
        if (a.Frau) return a.Kopf == Kopfbedeckung.Schleier ? 1 : 0;
        if (a.Kopf == Kopfbedeckung.Kapuze) return 1;
        if (a.Kopf is Kopfbedeckung.Strohhut or Kopfbedeckung.Barett or Kopfbedeckung.Eisenhut) return Streuung(nummer, 977) % 4 == 0 ? 2 : 0;
        return (int)(Streuung(nummer, 977) % 3);
    }

    /// <summary>
    /// Berufszubehör (Schritt 4 des Vollausbaus, eigene Netze „Zub_&lt;name&gt;“) nach der Tracht der Rolle (<see cref="TrachtVon"/>): Strohhut
    /// (Hirte, Feldarbeiter), Eisenhut, Schürze (Knecht, Magd), Kiepe (Krämer), Reisigbündel (Holzsammler),
    /// Tasche (Bote), Stab (Hirte; auch für die Hellebarde, bis es sie gibt). Hüte nicht über Gugel und Gebende.
    /// </summary>
    private static string[] ProbeZubehoerFuer(FigurAussehen a, string variante)
    {
        var aus = new List<string>(3);
        if (variante is not ("gugel" or "gebende" or "kutte" or "wams" or "sack")) // Orks und Oger ohne Hut
        {
            if (a.Kopf == Kopfbedeckung.Strohhut) aus.Add("stroh");
            else if (a.Kopf == Kopfbedeckung.Eisenhut) aus.Add("eisenhut");
        }
        if (a.Schuerze) aus.Add("schuerze");
        var last = a.Last switch
        {
            Last.Kiepe => "kiepe", Last.Buendel => "buendel", Last.Tasche => "tasche", Last.Stab or Last.Hellebarde => "stab", _ => null,
        };
        if (last is not null) aus.Add(last);
        return aus.ToArray();
    }

    private int ProbeFarbe(Color srgb)
    {
        // Godot rechnet Farben in Uniform-Feldern beim Hochladen selbst von sRGB nach linear (Messung 08.11.: mit SrgbToLinear hier waren
        // Gewand und Haut doppelt abgedunkelt); darum die sRGB-Farbe unverändert ablegen.
        var linear = srgb;
        var i = _probePalette.IndexOf(linear);
        if (i >= 0) return i;
        if (_probePalette.Count >= 127) { _probePaletteVoll = true; return 0; } // die Palette im Shader hat 128 Plätze (64 liefen über, 09.11.)
        _probePalette.Add(linear);
        _probePaletteNeu = true;
        return _probePalette.Count - 1;
    }

    private bool _probePaletteNeu, _probePaletteVoll;

    /// <summary>Umkreis (Meter) um die Ego-Kamera, in dem Probefiguren auch in der VAT-Stufe mit Skelett gezeichnet werden (Nutzer 09.11.).</summary>
    private const float ProbeEgoNahRadius = 15f;

    /// <summary>
    /// In der Ego-Perspektive steht die Spielkamera auf Zoom 80, also in der VAT-Stufe; die Figuren nahe vor dem Auge zeigt das Spiel trotzdem mit
    /// Skelett (<see cref="Figur.ProbeNah"/>): Sie werden wieder sichtbar und bewegt, das MultiMesh lässt sie aus. Ohne Ego oder in der Skelettstufe
    /// ist niemand „nah“.
    /// </summary>
    private void ProbeEgoNahSetzen()
    {
        var auge = _ego is { } ego && _probeVat ? ego.GlobalPosition : (Vector3?)null;
        foreach (var p in _passanten.Values)
        {
            if (p.Eingezogen || p.Figur is not { Probe: true } f) continue;
            var nah = auge is { } a && p.Knoten.IsInsideTree() && (p.Knoten.GlobalPosition - a).LengthSquared() < ProbeEgoNahRadius * ProbeEgoNahRadius;
            if (nah == f.ProbeNah) continue;
            // Erst wechseln, wenn der Nahkörper steht. Bis dahin zeigt die Ego-Ansicht die gebackene Fassung.
            if (nah && EinkleidenSchlange && Stadtgewand(f) && f.Koerper is null) { f.Achsabstand = (p.Knoten.GlobalPosition - auge!.Value).Length(); NahkoerperWuenschen(f); continue; }
            f.ProbeNah = nah;
            f.Neu = true; // die Pose sofort setzen
        }
    }
    private Dictionary<Figur, double> _probeLetztePhase = new();

    /// <summary>Gewandfarben nach Stand statt aus allen zehn (Nutzer 09.11.: Standard); <c>--probefarben=0</c> schaltet ab.</summary>
    private static readonly bool ProbeFarbenNachRolle = Wasserarten.Startoption("probefarben") is not ("0" or "aus"); // Standard seit 09.11. (Nutzer)

    // Plätze in ProbeGewandfarben: 0 Krapp rot, 1 Waid blau, 2 Wau gelb, 3 Walnuss, 4 Eichenrinde, 5 ungefärbt, 6 graue Wolle, 7 Loden grün,
    // 8 Waid mit Krapp (violett), 9 Ocker. Arme und Bauern tragen ungefärbt, Braun, Grau, Grün und Ocker; Händler auch Rot, Blau und Violett.
    private static readonly int[] ProbeFarbenArme = { 3, 4, 5, 6, 7, 9, 2, 4, 6 };
    private static readonly int[] ProbeFarbenHandel = { 0, 1, 2, 3, 7, 8, 9 };

    /// <summary>Gewandfarbe nach der Nummer; mit <see cref="ProbeFarbenNachRolle"/> aus der Auswahl des Standes.</summary>
    private static Color ProbeGewandFuer(string? rolle, int nummer)
    {
        var auswahl = !ProbeFarbenNachRolle ? null : rolle switch
        {
            "Tagelöhner" or "Knecht" or "Hirte" or "Feldarbeiter" or "Holzsammler" or "Torwächter" or "Fuhrmann" => ProbeFarbenArme,
            "Krämer" => ProbeFarbenHandel,
            _ => null,
        };
        var zahl = Streuung(nummer, 211);
        return auswahl is null ? ProbeGewandfarben[zahl % ProbeGewandfarben.Length] : ProbeGewandfarben[auswahl[zahl % auswahl.Length]];
    }

    /// <summary>Unter diesem Takt (Anteil des Gehtempos) steht eine gehende Probefigur: Wer auf dem Weg wartet, bekäme sonst Takt 0 und
    /// bliebe mitten im Schritt stehen.</summary>
    private const float ProbeStehenUnterTakt = 0.08f;

    /// <summary>
    /// <see cref="BewegungSetzen"/> für die Probe: Gehen, Eilen (außer an der Kette) und Gebeugt nehmen „Gehen“, Tragen „Tragen“ (mit Kiste), Reden, Sitzen, Hacken und
    /// Buecken ihren Clip (Hacken mit Axt), alles andere „Stehen“. Der Takt gleicht das Tempo an, damit die Füße nicht rutschen.
    /// </summary>
    /// <summary>
    /// Teile der Passanten-Dateien, die nur Figuren mit Skelett in Innenräumen brauchen (tools/modelle/passanten_arbeit.py): die Werkzeuge der
    /// Arbeitsbewegungen (Namen wie im alten Rig, <see cref="WerkstattWerkzeug"/>), die Hellebarde und die Hocker „Tritt_&lt;Möbel&gt;“.
    /// Sie werden nicht in die VAT gebacken.
    /// </summary>
    private static bool ProbeNurSkelett(string name) => WerkzeugNamen.Contains(name) || name == "Hellebarde" || name.StartsWith("Tritt_");

    private static void ProbeBewegungSetzen(Figur f, string bewegung, float takt)
    {
        string klip;
        float probeTakt;
        var daten = ProbeArten[f.ProbeArt];
        if (bewegung is "Ziehen" && takt >= ProbeStehenUnterTakt)
        {
            // Zieher am Handkarren (Karren-Umbau Teil d): Clips aus „Gehen“, dieselbe Schrittweite
            klip = bewegung;
            probeTakt = takt * GehenTempo * f.Beinfaktor / (daten.GehTempo * f.Modell.Scale.Y);
        }
        else if (bewegung is "Ziehen") { klip = "Stehen"; probeTakt = 1; }
        else if (bewegung == "SitzenBock") { klip = bewegung; probeTakt = 1; } // der Kutscher auf dem Bock (auch beim Halt)
        else if (bewegung == "Eilen" && f.ProbeNah && f.Finger?.AnKette == true && f.Spieler.HasAnimation("Eilen"))
        {
            // Der Eilclip hat einen eigenen Laufschritt. Die ferne VAT kennt nur Gehen.
            klip = "Eilen";
            probeTakt = Mathf.Clamp(takt, 0.78f, 1.35f);
        }
        else if (bewegung is "Gehen" or "Eilen" or "Gebeugt" or "Tragen" && takt >= ProbeStehenUnterTakt)
        {
            var grund = bewegung switch { "Eilen" => EilenTempo, "Gebeugt" => GebeugtTempo, "Tragen" => TragenTempo, _ => GehenTempo };
            klip = bewegung == "Tragen" && !f.ProbeRuecklast ? "Tragen" : "Gehen"; // Kiepe und Bündel trägt man auf dem Rücken: die Arme gehen frei
            var modellTempo = (klip == "Tragen" ? daten.TragTempo : daten.GehTempo) * f.Modell.Scale.Y;
            probeTakt = takt * grund * f.Beinfaktor / modellTempo; // gewünschte Meter je Sekunde ÷ Meter je Schleife
        }
        else
        {
            // Arbeitsbewegungen (passanten_arbeit.py) haben ihren Clip unter dem Namen des alten Rigs
            klip = bewegung is "Reden" or "Sitzen" or "Hacken" or "Buecken" or "Kauern" or "Betteln" || f.Spieler.HasAnimation(bewegung) ? bewegung : "Stehen";
            if (f.ProbeBettler && f.Finger?.AnKette != true && klip is "Stehen" or "Reden" or "Sitzen") klip = "Betteln"; // Schritt 2: der Bettler kauert und streckt die Hand aus
            probeTakt = 1;
        }
        f.Takt = probeTakt;
        if (f.Bewegung == bewegung && klip == f.KiKlip) return;
        f.Bewegung = bewegung;
        if (f.Werkzeuge.TryGetValue("Last", out var last)) last.Visible = klip == "Tragen";
        if (f.Werkzeuge.TryGetValue("Werkzeug", out var axt)) axt.Visible = klip == "Hacken";
        var werkzeug = WerkstattWerkzeug.TryGetValue(klip, out var teile) ? teile : Array.Empty<string>();
        foreach (var (name, teil) in f.Werkzeuge)
            if (WerkzeugNamen.Contains(name)) teil.Visible = werkzeug.Contains(name);
        if (klip == f.KiKlip) return; // Gehen ↔ Eilen: die Schleife läuft in derselben Phase weiter
        f.KiKlip = klip;
        var animation = f.GehtFrei || klip == "Gehen" && f.Hinkt is not null ? f.Gehclip : klip; // Lahm auch im Raum (VS-1)
        f.Spieler.Play(animation);
        StoffClipwechsel(f);
        // Formschlüssel „Sitzen“ (Stoff unter den Oberschenkeln auf der Sitzfläche): nur im Clip „Sitzen“ 1, beim Verlassen zurück auf 0 –
        // (keine Spur in den Animationen: das Spiel entfernt die ungenutzten Kleidervarianten, Spuren auf sie gäben Warnungen)
        // Je Sitzhaltung eine eigene Zielform (Rock folgt dem Knie): die des Clips auf 1, alle übrigen auf 0
        var sitzForm = FigurenBaukasten.SitzForm(klip);
        foreach (var teil in f.Teile)
            foreach (var name in FigurenBaukasten.SitzFormen)
                if (teil.FindBlendShapeByName(name) is var form and >= 0)
                    teil.SetBlendShapeValue(form, name == sitzForm ? 1f : 0f);
        f.Anfang = 0;
        f.Dauer = Math.Max(0.1, f.Spieler.GetAnimation(animation).Length);
        f.Phase = (Streuung(f.Nummer, 131) & 0xFFFF) / 65536.0 * f.Dauer;
        f.Neu = true;
        f.Langsam = klip is "Stehen" or "Sitzen" or "Kauern" or "SitzenBock";
    }


    // ═════════════════════════════════════════════════════════════════════════
    //  Stufe wählen
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Einmal je Bild vor den Passanten: Skelett oder VAT (nah/fern) nach Zoom oder Startoption; beim Wechsel Skelette ein- oder ausblenden.</summary>
    private void ProbeStufeWaehlen()
    {
        if (!ProbeAktiv) return;
        ProbeEgoNahSetzen();
        ProbeNachbacken();
        // Gebacken wird hinter dem Ladebalken (Aufbauen); fehlt das (Tests, Werkzeuge), hier auf einmal
        if (_probeVatNetze is null && !_probeVatVersucht && ProbeStufe != "skelett") ProbeVatBacken();
        var vat = ProbeStufe switch
        {
            "skelett" => false,
            "vat" or "vatfern" => true,
            _ => Passantendeckel.Gebacken(_kamera.Size >= FigurenHalbeRateAb, _probeVat, _deckelImBild), // Skelett höchstens 60 im Bild, sonst alle gebacken (Passantendeckel)
        };
        _probeFern = ProbeStufe == "vatfern" || ProbeStufe == "auto" && _kamera.Size >= FigurenDrittelRateAb;
        if (vat && _probeVatNetze is null) vat = false; // Modell fehlt: beim Skelett bleiben
        if (vat == _probeVat) return;
        _probeVat = vat;
        // Figuren, die es nicht mehr gibt (Diebe, Wachen auf Streife, Verstorbene), blieben sonst bis zum Ende der Partie in der Liste
        foreach (var weg in _probeTrachten.Keys.Where(f => !IsInstanceValid(f.Modell)).ToList()) _probeTrachten.Remove(weg);
        foreach (var f in _probeTrachten.Keys)
        {
            f.Modell.Visible = !Passantendeckel.ZeichnetGebacken(vat, ProbeArtGebacken(f.ProbeArt));
            f.Neu = true; // beim Zurück zum Skelett gleich die richtige Pose
            f.NurStufe = true; // derselbe Ort: der Schritttakt misst weiter (Stadtansicht.Figuren.cs)
        }
        GD.Print($"[passantenprobe] Stufe {(vat ? "VAT" : "Skelett")} bei Zoom {_kamera.Size:0}");
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  VAT: backen
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Ein gebackenes Netz: Netz mit Eckennummer in UV2, Lage- und Normalentextur, das MultiMesh und sein Knoten.</summary>
    private sealed class ProbeVatNetz
    {
        public required string Name { get; init; }
        public required MultiMeshInstance3D Knoten { get; init; }
        public required ShaderMaterial? Stoff { get; init; }
        public float[] Puffer { get; set; } = Array.Empty<float>();
        public int Anzahl { get; set; }
        /// <summary>Ob der Knoten sichtbar ist. Das stellt nur <see cref="ProbeVatZeichnen"/>.</summary>
        public bool Gezeigt { get; set; } = true;
    }

    /// <summary>Gebackene Netze, Schlüssel „&lt;Art&gt;:&lt;Netzname&gt;“ (Art 0 Mann, 1 Frau).</summary>
    private Dictionary<string, ProbeVatNetz>? _probeVatNetze;
    /// <summary>Je Art: erste Zeile und Bildzahl je Clip (Reihenfolge <see cref="ProbeKlips"/>).</summary>
    private readonly (int Start, int Bilder)[][] _probeKlipZeilen = ProbeArten.Select(_ => new (int, int)[16]).ToArray();

    /// <summary>
    /// Backt alle Netze aller Probedateien auf einmal (Ersatz, falls der Ladebildschirm es nicht schon getan hat, z. B. in Tests); sonst läuft es in
    /// Schritten hinter dem Ladebalken (<see cref="ProbeVatBackenSchritte"/>). False, wenn kein Modell da ist.
    /// </summary>
    private bool ProbeVatBacken()
    {
        foreach (var _ in ProbeVatBackenSchritte()) { }
        return _probeVatNetze is { Count: > 0 };
    }

    /// <summary>
    /// Backt die Passanten hinter dem Ladebalken (<see cref="Aufbauen"/>): ein Schritt je Netz, der Wert ist der Fortschritt 0–1. Was schon im
    /// Zwischenspeicher auf der Platte liegt (<c>user://passanten_vat/</c>, Stadtansicht.Passantencache.cs), wird nur gelesen – beim zweiten Start
    /// fast ohne Rechnen.
    /// </summary>
    public IEnumerable<float> ProbeVatBackenSchritte()
    {
        if (Wasserarten.Startoption("probecachetest") is "1") { ProbeCacheSelbsttest(); KleiderablageSelbsttest(); }
        if (!ProbeAktiv || ProbeStufe == "skelett" || _probeVatVersucht) yield break;
        _probeVatVersucht = true;
        var uhr = Stopwatch.StartNew();
        _probeVatNetze = new();
        Array.Clear(_probeArtFertigStatisch);
        _probeVatAusSpeicher = 0;
        _probeVatBytes = 0;
        // Nur Mensch, Ork, Oger und die Zugtiere gleich; Zwerge, Elben und Halblinge (Art 4 bis 9) erst, wenn die Einwohner feststehen (KoerperAnfordern) oder die
        // erste Figur der Art erscheint (ProbeArtAnfordern)
        var sofort = Enumerable.Range(0, ProbeArten.Length).Where(ProbeSofort).ToArray();
        for (var i = 0; i < sofort.Length; i++)
        {
            var art = sofort[i];
            foreach (var anteil in ProbeVatBackenArt(art))
                yield return (i + anteil) / sofort.Length;
            _probeArtFertig[art] = true;
            if (Wasserarten.Startoption("probepruefen") is "1") GD.Print($"[passantenprobe] VAT-Speicher nach {ProbeArten[art].Datei}: {_probeVatBytes / 1048576.0:0.0} MB");
        }
        _probePaletteNeu = true;
        GD.Print($"[passantenprobe] VAT gebacken in {uhr.ElapsedMilliseconds} ms ({_probeVatNetze.Count} Netze, davon {_probeVatAusSpeicher} aus dem Zwischenspeicher, " +
                 $"Texturen {_probeVatBytes / 1048576.0:0.0} MB, {ProbeVatBilder} Bilder/s, Clips {string.Join(", ", ProbeKlips.Select((k, i) => $"{k} {_probeKlipZeilen[0][i].Bilder}"))} Bilder)");
    }

    /// <summary>Gebackene Zugtiernetze der ersten Datei einer Tierart, von der zweiten (anderes Fell) mitbenutzt: Schlüssel „&lt;Tier&gt;/&lt;Netz&gt;“.</summary>
    private readonly Dictionary<string, (Dictionary<(int, int, int, int, int, int), List<int>> Spalten, int Zeilen, ProbeVatDaten Daten, ImageTexture Lage, ImageTexture Richtung)> _tierVatGeteilt = new();

    /// <summary>
    /// Verschweißt die Ecken eines Tiernetzes, die sich nur in der UV unterscheiden: Lage, Normale, Farbe, Knochen und Gewichte gleich heißt dieselbe Spalte in der VAT-Textur.
    /// Der Importer von Godot trennt Ecken an jeder UV-Naht (Pferd Nah 16 381 statt 8 713, Fern 2 783 statt 1 360), der Shader <c>tier_vat.gdshader</c> liest aber nur Farbe und
    /// UV2. Die UV entfällt im Ergebnis, außer das Netz trägt eine Textur (Pferd, Atlas mit Mähne als Alpha-Maske): dann gehört sie zum Schlüssel und bleibt erhalten.
    /// Die Reihenfolge der ersten Vorkommen bleibt (bei zwei Fellen derselben Art gleich, <see cref="EckenZuordnen"/>).
    /// </summary>
    private static Godot.Collections.Array ProbeVerschweissen(Godot.Collections.Array arrays, bool mitUv = false)
    {
        var ecken = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var normalen = arrays[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var farben = arrays[(int)Mesh.ArrayType.Color].VariantType == Variant.Type.Nil ? null : arrays[(int)Mesh.ArrayType.Color].AsColorArray();
        var uvs = !mitUv || arrays[(int)Mesh.ArrayType.TexUV].VariantType == Variant.Type.Nil ? null : arrays[(int)Mesh.ArrayType.TexUV].AsVector2Array();
        var knochen = arrays[(int)Mesh.ArrayType.Bones].VariantType == Variant.Type.Nil ? null : arrays[(int)Mesh.ArrayType.Bones].AsInt32Array();
        var gewichte = arrays[(int)Mesh.ArrayType.Weights].VariantType == Variant.Type.Nil ? null : arrays[(int)Mesh.ArrayType.Weights].AsFloat32Array();
        var index = arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
        var je = knochen is null ? 0 : knochen.Length / ecken.Length; // 4 oder 8 Knochen je Ecke
        var bekannt = new Dictionary<string, int>();
        var neu = new List<int>(); // alte Eckennummer des ersten Vorkommens je neuer Ecke
        var zuNeu = new int[ecken.Length];
        for (var e = 0; e < ecken.Length; e++)
        {
            var sb = new System.Text.StringBuilder(96);
            void Zahl(float f) => sb.Append(BitConverter.SingleToInt32Bits(f)).Append(',');
            Zahl(ecken[e].X); Zahl(ecken[e].Y); Zahl(ecken[e].Z);
            Zahl(normalen[e].X); Zahl(normalen[e].Y); Zahl(normalen[e].Z);
            if (farben is not null) { Zahl(farben[e].R); Zahl(farben[e].G); Zahl(farben[e].B); Zahl(farben[e].A); }
            if (uvs is not null) { Zahl(uvs[e].X); Zahl(uvs[e].Y); }
            for (var k = 0; k < je; k++) sb.Append(knochen![e * je + k]).Append(',');
            for (var k = 0; k < je; k++) Zahl(gewichte![e * je + k]);
            var schluessel = sb.ToString();
            if (!bekannt.TryGetValue(schluessel, out var nr)) { bekannt[schluessel] = nr = neu.Count; neu.Add(e); }
            zuNeu[e] = nr;
        }
        var ergebnis = new Godot.Collections.Array();
        ergebnis.Resize((int)Mesh.ArrayType.Max);
        ergebnis[(int)Mesh.ArrayType.Vertex] = neu.Select(e => ecken[e]).ToArray();
        ergebnis[(int)Mesh.ArrayType.Normal] = neu.Select(e => normalen[e]).ToArray();
        if (farben is not null) ergebnis[(int)Mesh.ArrayType.Color] = neu.Select(e => farben[e]).ToArray();
        if (uvs is not null) ergebnis[(int)Mesh.ArrayType.TexUV] = neu.Select(e => uvs[e]).ToArray();
        if (knochen is not null)
        {
            ergebnis[(int)Mesh.ArrayType.Bones] = neu.SelectMany(e => Enumerable.Range(0, je).Select(k => knochen[e * je + k])).ToArray();
            ergebnis[(int)Mesh.ArrayType.Weights] = neu.SelectMany(e => Enumerable.Range(0, je).Select(k => gewichte![e * je + k])).ToArray();
        }
        ergebnis[(int)Mesh.ArrayType.Index] = index.Select(i => zuNeu[i]).ToArray();
        return ergebnis;
    }

    /// <summary>Schlüssel einer Ecke (Ort auf 0,1 mm, Normale auf 0,01): die Importe zweier Dateien gleichen Netzes ordnen die Ecken verschieden an.</summary>
    private static (int, int, int, int, int, int) EckenSchluessel(Vector3 ort, Vector3 normale) =>
        ((int)Math.Round(ort.X * 10000), (int)Math.Round(ort.Y * 10000), (int)Math.Round(ort.Z * 10000),
         (int)Math.Round(normale.X * 100), (int)Math.Round(normale.Y * 100), (int)Math.Round(normale.Z * 100));

    /// <summary>Ordnet jeder Ecke der zweiten Datei die Spalte derselben Ecke in den geteilten Texturen zu; null, wenn eine Ecke fehlt (kommt sie öfter vor als in der ersten Datei, etwa weil das andere Fell eine Farbnaht mehr hat, nimmt sie dieselbe Spalte noch einmal: gleicher Ort, gleiche Normale, gleiche Lage in jedem Bild).</summary>
    private static float[]? EckenZuordnen(Dictionary<(int, int, int, int, int, int), List<int>> spalten, Vector3[] ecken, Vector3[] normalen)
    {
        var aus = new float[ecken.Length];
        var genommen = new Dictionary<(int, int, int, int, int, int), int>();
        for (var i = 0; i < ecken.Length; i++)
        {
            var schluessel = EckenSchluessel(ecken[i], normalen[i]);
            if (!spalten.TryGetValue(schluessel, out var liste))
            {
                // Das Fernnetz (Decimate) setzt bei dem anderen Fell ab und zu eine Ecke um Millimeter anders: dann nimmt sie die Spalte der nächsten Ecke der ersten Datei (höchstens 2 cm entfernt)
                var beste = float.MaxValue;
                foreach (var (k, l) in spalten)
                {
                    var d = new Vector3(k.Item1 - schluessel.Item1, k.Item2 - schluessel.Item2, k.Item3 - schluessel.Item3).Length() / 10000f;
                    if (d < beste) (beste, liste) = (d, l);
                }
                if (beste > 0.02f || liste is null) return null;
                schluessel = spalten.Keys.First(k => ReferenceEquals(spalten[k], liste));
            }
            genommen.TryGetValue(schluessel, out var n);
            genommen[schluessel] = n + 1;
            aus[i] = liste[n % liste.Count] + 0.5f; // Ecken mit gleichem Ort und gleicher Normale (Haarkarten) sind austauschbar
        }
        return aus;
    }

    private int _probeVatAusSpeicher;
    private long _probeVatBytes;

    /// <summary>Die ersten Arten (Mensch, Ork, Oger) backt der Ladebalken; die kleinen Völker folgen nach Bedarf.</summary>
    private const int ProbeSofortArten = 4;
    /// <summary>Arten, die beim Laden gebacken werden: Mensch, Ork, Oger und alle Zugtiere (die kleinen Völker erst auf Anforderung).</summary>
    private static bool ProbeSofort(int art) => art < ProbeSofortArten || art >= ProbeErsteTierart;
    private static readonly bool[] _probeArtFertigStatisch = new bool[ProbeArten.Length]; // wie _probeVat statisch (FigurBewegen ist statisch)
    private bool[] _probeArtFertig => _probeArtFertigStatisch;
    private readonly Queue<int> _probeArtWarteschlange = new();
    private IEnumerator<float>? _probeArtLauf;
    /// <summary>Läuft gerade ein Nachbacken? (Fenster.Beenden wartet kurz darauf.)</summary>
    internal static bool Nachbackt { get; private set; }
    private int _probeArtLaeuft = -1;
    private Stopwatch? _probeArtUhr;
    /// <summary>Wie viele Millisekunden je Bild höchstens ins Nachbacken einer Art gehen (ein Netz je Schritt, beim Zwischenspeicher fast nichts).</summary>
    private const double ProbeNachbackenMs = 4.0;
    /// <summary>Dasselbe hinter dem Ladebildschirm: viel je Bild, aber der Balken bleibt lebendig.</summary>
    private const double ProbeNachbackenLadebildMs = 50.0;

    /// <summary>Ist die Art gebacken (das MultiMesh zeichnet sie)? Vorher bleibt das Skelett sichtbar.</summary>
    private bool ProbeArtGebacken(int art) => _probeVatNetze is not null && art >= 0 && art < _probeArtFertig.Length && _probeArtFertig[art];

    /// <summary>Merkt eine Art zum Backen vor, sobald die erste Figur von ihr erscheint (Zwerg, Elb, Halbling, je Mann und Frau).</summary>
    private void ProbeArtAnfordern(int art)
    {
        if (!ProbeAktiv || ProbeStufe == "skelett" || ProbeSofort(art) || _probeArtFertig[art] || _probeArtLaeuft == art || _probeArtWarteschlange.Contains(art)) return;
        _probeArtWarteschlange.Enqueue(art);
    }

    /// <summary>
    /// Merkt alle Arten vor, die unter den Einwohnern vorkommen (auch die, die gerade niemand sieht); hinter dem Ladebildschirm, sobald der Kern die
    /// Einwohner kennt (Hauptszene.Einzug.cs). Wer erst später in die Stadt kommt, wird wie bisher beim ersten Auftritt gebacken.
    /// </summary>
    public void KoerperAnfordern()
    {
        if (_probeVatNetze is null || _simulation?.Wirtschaft?.Einwohnerschaft is not { IstAktiv: true } ew) return;
        var arten = ew.Einwohner.Select(e => ProbeArtVon(ProbeVolkErzwingen ?? e.Volk, ProbeFrauenErzwingen || e.Geschlecht == Geschlecht.Frau)).Distinct().Order().ToList();
        foreach (var art in arten)
            ProbeArtAnfordern(art);
        if (!EinkleidenSchlange) return;
        KleiderdateienVormerken(arten); // die großen Dateien zuerst, im Spiel stockte jede einmal
        // Erst ein Gang für jeden Körper, dann die übrigen: Oberteil und Stoffe entstehen je Körper mit dem ersten Satz
        for (var gang = 0; gang < PassantenGang.Zahl; gang++)
            foreach (var art in arten)
                if (FigurenLod.Gewand(art) is not null && Koerperarten[art] is not null && !_kleider.ContainsKey(new Satzwahl(art, gang, null, false)))
                    _kleidungsreihe.Anfordern(new Satzwahl(art, gang, null, false), dringend: false);
    }

    /// <summary>Wartet noch eine Art oder eine Kleidung auf das Backen (oder wird sie gerade gebacken)?</summary>
    public bool KoerperOffen => _probeVatNetze is not null && !Fenster.WirdBeendet && (_probeArtLauf is not null || _probeArtWarteschlange.Count > 0 || KleidungOffen);

    /// <summary>Ein großes Stück weiterbacken (nur hinter dem Ladebildschirm), höchstens bis zur gemeinsamen Grenze.</summary>
    /// <param name="gewartet">Millisekunden, die in dieser Partie schon gewartet wurde.</param>
    public void KoerperBacken(ulong gewartet)
    {
        _ruht = true;
        try { ProbeNachbacken(Koerperwarteregel.Scheibe(ProbeNachbackenLadebildMs, gewartet)); }
        finally { _ruht = false; }
    }

    /// <summary>
    /// Jedes Bild: die wartende Art ein Stück weiterbacken, dann die Stadtkleidung, zuletzt fertige Kleidung auf die Platte schreiben. Alles zusammen
    /// höchstens <see cref="ProbeNachbackenMs"/>, ohne Ruckler (Reihenfolge: <see cref="Kleidungsregel.Naechste"/>).
    /// </summary>
    private void ProbeNachbacken(double hoechstensMs = ProbeNachbackenMs)
    {
        var uhr = Stopwatch.StartNew();
        while (uhr.Elapsed.TotalMilliseconds < hoechstensMs)
        {
            if (_kleiderdateien.Count > 0 && !Fenster.WirdBeendet) { SchrittAus(_kleiderdateien); continue; }
            if (_probeArtLauf is null)
            {
                if (Fenster.WirdBeendet) return;
                switch (Kleidungsregel.Naechste(_probeVatNetze is not null && _probeArtWarteschlange.Count > 0, KleidungOffen, _ablegen.Count, _ruht))
                {
                    case Nachbackarbeit.Nichts: return;
                    case Nachbackarbeit.Kleidung: KleidungSchritt(); continue;
                    case Nachbackarbeit.Ablegen: SchrittAus(_ablegen); continue;
                }
                var art = _probeArtWarteschlange.Dequeue();
                Nachbackt = true;
                _probeArtLaeuft = art;
                _probeArtLauf = ProbeVatBackenArt(art).GetEnumerator();
                _probeArtUhr = Stopwatch.StartNew();
                _probeVatAusSpeicher = 0;
            }
            if (_probeArtLauf.MoveNext()) continue;
            var fertig = _probeArtLaeuft;
            _probeArtLauf.Dispose();
            _probeArtLauf = null;
            Nachbackt = false;
            _probeArtLaeuft = -1;
            _probeArtFertig[fertig] = true;
            _probePaletteNeu = true;
            GD.Print($"[passantenprobe] Art {fertig} ({ProbeArten[fertig].Datei}) nachgebacken in {_probeArtUhr!.ElapsedMilliseconds} ms Gesamtzeit ({_probeVatAusSpeicher} Netze aus dem Zwischenspeicher), Texturen jetzt {_probeVatBytes / 1048576.0:0.0} MB");
            if (_probeVat)
                foreach (var f in _probeTrachten.Keys)
                    if (IsInstanceValid(f.Modell) && f.ProbeArt == fertig && !f.ProbeNah) f.Modell.Visible = false;
        }
    }

    private IEnumerable<float> ProbeVatBackenArt(int art)
    {
        if (Modell(ProbeArten[art].Datei) is not { } szene) yield break;
        var stoffe = ProbeStoffschichten();
        var bibFarbe = ResourceLoader.Exists("res://assets/texturen/modelle/modelle_farbe_hoehe.webp")
            ? Vorladen.Laden<TextureLayered>("res://assets/texturen/modelle/modelle_farbe_hoehe.webp") : null;
        var wurzel = szene.Instantiate<Node3D>();
        try
        {
            var skelett = wurzel.FindChildren("*", nameof(Skeleton3D), true, false).OfType<Skeleton3D>().First();
            var spieler = wurzel.FindChildren("*", nameof(AnimationPlayer), true, false).OfType<AnimationPlayer>().First();
            var zuWurzel = Transform3D.Identity; // Skelett → Modellwurzel
            for (Node? k = skelett; k is Node3D n && k != wurzel; k = k.GetParent()) zuWurzel = n.Transform * zuWurzel;

            // Zeilen je Clip (billig); die Knochenhaltungen je Bild erst, wenn ein Netz wirklich gerechnet werden muss
            var zeilen = 0;
            var klips = ProbeKlipsVon(art);
            if (art >= ProbeErsteTierart) Zugtierdaten.KlipsEinrichten(spieler, TierNameVon(art)); // Länge = Dauer der Datei (Godot nennt Schleifen um 1/24 s zu lang)
            if (art is >= 2 and < ProbeErsteTierart)
                for (int gang = 0; gang < 3; gang++)
                    _gangbau.Einrichten(skelett, spieler, art, gang, Koerperfaktor(art));
            foreach (var klip in klips) spieler.GetAnimation(klip).LoopMode = Animation.LoopModeEnum.Linear;
            for (var c = 0; c < klips.Length; c++)
            {
                var bilder = Math.Max(1, (int)Math.Round(spieler.GetAnimation(klips[c]).Length * ProbeVatBilderFuer(klips[c], art)));
                _probeKlipZeilen[art][c] = (zeilen, bilder);
                zeilen += bilder;
            }
            if (art < ProbeErsteTierart) // solange Skelett und Clips da sind: wo die Hand mit der Laterne ist
                _arbeitsbahnen[art] = klips.Select(k => new Handbahn(skelett, spieler.GetAnimation(k), HandAbstand(ProbeVolkVon(art)))).ToArray();
            List<Transform3D[]>? haltungen = null;
            List<Transform3D[]> Haltungen()
            {
                if (haltungen is not null) return haltungen;
                haltungen = new List<Transform3D[]>(zeilen);
                for (var c = 0; c < klips.Length; c++)
                {
                    var anim = spieler.GetAnimation(klips[c]);
                    int bilder = _probeKlipZeilen[art][c].Bilder;
                    double schritt = c >= ProbeKlips.Length ? anim.Length / bilder : 1 / ProbeVatBilderFuer(klips[c], art);
                    for (var b = 0; b < bilder; b++) haltungen.Add(ProbeHaltung(skelett, anim, b * schritt, zuWurzel));
                }
                return haltungen;
            }

            if (art < HaarSitze.Length) KartenVorbereiten(art, skelett, zuWurzel, Haltungen());
            var schluessel = ProbeCacheSchluessel(art, zeilen) + (art < HaarSitze.Length && art is not (2 or 3) ? "_kopfteil2" : "");
            var gelesen = ProbeCacheLesen(art, schluessel);
            var geschrieben = new List<ProbeVatDaten>();
            var gerechnet = false;
            var tier = art >= ProbeErsteTierart; // Zugtiere: Eckenfarben ohne Zonen und Stoffe (tier_vat.gdshader)
            var shader = GD.Load<Shader>(tier ? "res://assets/shader/tier_vat.gdshader" : "res://assets/shader/figur_vat.gdshader");
            _passantenEbene ??= NeueEbene();
            var teile = wurzel.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>()
                .Where(t => t.Mesh is ArrayMesh && t.Skin is not null && !(art is 2 or 3 && ProbeUnfreiOhne.Contains(t.Name.ToString()))
                            && !ProbeNurSkelett(t.Name.ToString())).ToList(); // Werkzeuge der Arbeitsbewegungen und Hocker: nur am Skelett (innen), nie in der VAT
            for (var i = 0; i < teile.Count; i++)
            {
                var teil = teile[i];
                var netz = (ArrayMesh)teil.Mesh;
                var skin = teil.Skin!;
                var arrays = netz.SurfaceGetArrays(0);
                KopfteilEinpassen(arrays, art, teil.Name.ToString());
                // Albedo-Textur des Tiers (Pferd: Atlas statt Eckenfarben): UV und Textur bleiben, sonst entfällt die UV
                var tierTextur = art >= ProbeErsteTierart && netz.SurfaceGetMaterial(0) is BaseMaterial3D tierStoff ? tierStoff.AlbedoTexture : null;
                // Pferd: Normal- und ORM-Karte aus dem GLB (glTF normalTexture, occlusion/metallicRoughness; Godot macht daraus ein ORM- oder Standard-Material)
                var tierBasis = tierTextur is not null ? netz.SurfaceGetMaterial(0) as BaseMaterial3D : null;
                var tierNormal = tierBasis is { NormalEnabled: true } ? tierBasis.NormalTexture : null;
                var tierOrm = tierBasis?.Get("orm_texture").As<Texture2D>() ?? tierBasis?.RoughnessTexture;
                if (art >= ProbeErsteTierart) arrays = ProbeVerschweissen(arrays, tierTextur is not null); // Zugtiere: Ecken, die sich nur in der UV unterscheiden, sind eine (spart rund die Hälfte der VAT-Spalten)
                var ecken = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                var normalen = arrays[(int)Mesh.ArrayType.Normal].AsVector3Array();
                var name = teil.Name.ToString();
                ProbeVatDaten daten;
                // Zwei Felle derselben Tierart haben dasselbe Netz und dasselbe Skelett (nur die Eckenfarben unterscheiden sich): Lage und Normale
                // der zweiten Datei sind die der ersten (Texturen geteilt, kein zweites Mal gerechnet und gezählt): spart die Hälfte des Tierspeichers
                var teilenSchluessel = art >= ProbeErsteTierart ? $"{TierNameVon(art)}/{name}" : null;
                ImageTexture? geteilteLage = null, geteilteRichtung = null;
                float[]? spaltenNummer = null; // Spalte jeder Ecke in den geteilten Texturen (null: die Ecken stehen in eigener Reihenfolge)
                if (teilenSchluessel is not null && _tierVatGeteilt.TryGetValue(teilenSchluessel, out var geteilt) && geteilt.Zeilen == zeilen && EckenZuordnen(geteilt.Spalten, ecken, normalen) is { } zuordnung)
                {
                    daten = geteilt.Daten;
                    geteilteLage = geteilt.Lage;
                    geteilteRichtung = geteilt.Richtung;
                    spaltenNummer = zuordnung;
                }
                else if (gelesen is not null && gelesen.TryGetValue(name, out var aus) && aus.Ecken == ecken.Length && aus.Zeilen == zeilen)
                {
                    daten = aus;
                    _probeVatAusSpeicher++;
                }
                else
                {
                    int saumAb = art is 5 or 7 or 9 && (name.StartsWith("Fern_") || name.StartsWith("Nah_"))
                        ? _probeKlipZeilen[art][ProbeKlips.Length].Start : zeilen;
                    daten = ProbeVatRechnen(name, arrays, skin, skelett, Haltungen(), zeilen, saumAb);
                    gerechnet = true;
                    if (Wasserarten.Startoption("probepruefen") is "1" && name is "Nah_cotte" or "Nah_wams" or "Nah_haube")
                        ProbeZwischenbildFehler(art, name, arrays, skin, skelett, spieler, zuWurzel);
                }
                geschrieben.Add(daten);
                if (geteilteLage is null) _probeVatBytes += daten.Lage.Length + daten.Richtung.Length;

                // Netz ohne Knochen, Eckennummer in UV2.x
                var neu = new Godot.Collections.Array();
                neu.Resize((int)Mesh.ArrayType.Max);
                neu[(int)Mesh.ArrayType.Vertex] = ecken;
                neu[(int)Mesh.ArrayType.Normal] = normalen;
                neu[(int)Mesh.ArrayType.Color] = name.StartsWith("Zub_bart") ? ProbeBartAbstand(arrays) : arrays[(int)Mesh.ArrayType.Color];
                if (arrays[(int)Mesh.ArrayType.TexUV].VariantType != Variant.Type.Nil) neu[(int)Mesh.ArrayType.TexUV] = arrays[(int)Mesh.ArrayType.TexUV];
                neu[(int)Mesh.ArrayType.TexUV2] = Enumerable.Range(0, ecken.Length).Select(e => new Vector2(spaltenNummer?[e] ?? e + 0.5f, 0)).ToArray();
                neu[(int)Mesh.ArrayType.Index] = arrays[(int)Mesh.ArrayType.Index];
                var vatNetz = new ArrayMesh();
                vatNetz.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, neu);
                vatNetz.CustomAabb = daten.Kasten.Grow(0.1f);

                var stoff = new ShaderMaterial { Shader = shader };
                var lageTextur = geteilteLage ?? ImageTexture.CreateFromImage(Image.CreateFromData(ecken.Length, zeilen, false, Image.Format.Rgbah, daten.Lage));
                var richtungTextur = geteilteRichtung ?? ImageTexture.CreateFromImage(Image.CreateFromData(ecken.Length, zeilen, false, Image.Format.Rgba8, daten.Richtung));
                if (teilenSchluessel is not null && geteilteLage is null) {
                    var spalten = new Dictionary<(int, int, int, int, int, int), List<int>>();
                    for (var e = 0; e < ecken.Length; e++)
                    {
                        var eckenKey = EckenSchluessel(ecken[e], normalen[e]);
                        if (!spalten.TryGetValue(eckenKey, out var liste)) spalten[eckenKey] = liste = new List<int>();
                        liste.Add(e);
                    }
                    _tierVatGeteilt[teilenSchluessel] = (spalten, zeilen, daten, lageTextur, richtungTextur);
                }
                stoff.SetShaderParameter("lage", lageTextur);
                stoff.SetShaderParameter("normale", richtungTextur);
                if (name.StartsWith("Zub_bart")) stoff.SetShaderParameter("bartnetz", true);
                if (tier && tierTextur is not null)
                {
                    stoff.SetShaderParameter("hat_textur", true);
                    stoff.SetShaderParameter("albedo_textur", tierTextur);
                    if (tierNormal is not null)
                    {
                        stoff.SetShaderParameter("hat_normal", true);
                        stoff.SetShaderParameter("normal_textur", tierNormal);
                    }
                    if (tierOrm is not null)
                    {
                        stoff.SetShaderParameter("hat_orm", true);
                        stoff.SetShaderParameter("orm_textur", tierOrm);
                    }
                    if (ProbeArten[art].Varianten[0] == "pferd" && AbzeichenMasken() is { } masken) // Code je Pferd in INSTANCE_CUSTOM.z (KarrenVatEintragen)
                    {
                        stoff.SetShaderParameter("hat_abzeichen", true);
                        stoff.SetShaderParameter("abzeichen_kopf", masken.Kopf);
                        stoff.SetShaderParameter("abzeichen_beine", masken.Beine);
                    }
                }
                stoff.SetShaderParameter("klips", _probeKlipZeilen[art].Select(k => new Vector2(k.Start, k.Bilder)).ToArray());
                if (!tier)
                {
                    if (bibFarbe is not null) stoff.SetShaderParameter("bib_farbe", bibFarbe);
                    stoff.SetShaderParameter("stoff_schicht", stoffe.Select(s => s.Schicht).ToArray());
                    stoff.SetShaderParameter("stoff_kachel", stoffe.Select(s => s.Kachel).ToArray());
                    stoff.SetShaderParameter("stoff_mittel", stoffe.Select(s => s.Mittel).ToArray());
                }
                var mm = new MultiMesh
                {
                    TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = vatNetz,
                    CustomAabb = new Aabb(new Vector3(-5000, -500, -5000), new Vector3(10000, 1000, 10000)), // alles im Bild (nur Sichtbare stehen drin)
                };
                var knotenMm = new MultiMeshInstance3D
                {
                    Name = $"ProbeVat_{art}_{name}", Multimesh = mm, MaterialOverride = stoff, TopLevel = true,
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                };
                AddChild(knotenMm);
                knotenMm.GlobalTransform = Transform3D.Identity;
                _probeVatNetze![$"{art}:{name}"] = new ProbeVatNetz { Name = name, Knoten = knotenMm, Stoff = stoff };
                if (!tier && (name.StartsWith("Nah_") || name.StartsWith("Fern_")))
                {
                    // Nur der Indexpuffer unterscheidet sich. Dieselben Animationstexturen bleiben gültig.
                    var offen = new MultiMeshInstance3D
                    {
                        Name = $"Frei_{art}_{name}", TopLevel = true, MaterialOverride = stoff,
                        Multimesh = new MultiMesh
                        {
                            TransformFormat = mm.TransformFormat, UseCustomData = true,
                            Mesh = FreierKopf(vatNetz), CustomAabb = mm.CustomAabb,
                        },
                    };
                    AddChild(offen);
                    offen.GlobalTransform = Transform3D.Identity;
                    _probeVatNetze[$"{art}:{name}_frei"] = new ProbeVatNetz { Name = name, Knoten = offen, Stoff = stoff };
                }
                if (Wasserarten.Startoption("probepruefen") is "1")
                    GD.Print($"[passantenprobe] VAT {ProbeArten[art].Datei} {name}: {ecken.Length} Ecken, {netz.SurfaceGetArrayIndexLen(0) / 3} Dreiecke, {zeilen} Bilder, Textur {ecken.Length}×{zeilen}");
                yield return (i + 1f) / teile.Count;
            }
            if (gerechnet) ProbeCacheSchreiben(art, schluessel, geschrieben);
            if (Wasserarten.Startoption("probepruefen") is "1" && art < ProbeErsteTierart) ProbeVatPruefen(wurzel, skelett, spieler, zuWurzel);
        }
        finally
        {
            wurzel.Free();
        }
    }

    /// <summary>Häutet ein Netz für alle Zeilen (Bilder aller Clips): Lage als Halbfloat (RGBAH), Normale als RGBA8, dazu der Umriss.</summary>
    private static ProbeVatDaten ProbeVatRechnen(string name, Godot.Collections.Array arrays, Skin skin, Skeleton3D skelett, List<Transform3D[]> haltungen, int zeilen, int saumAb)
    {
        var ecken = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var normalen = arrays[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var knochen = arrays[(int)Mesh.ArrayType.Bones].AsInt32Array();
        var gewichte = arrays[(int)Mesh.ArrayType.Weights].AsFloat32Array();
        var jeEcke = knochen.Length / ecken.Length;
        var bindKnochen = ProbeBindKnochen(skin, skelett);
        var lage = new byte[ecken.Length * zeilen * 8];   // RGBAH
        var richtung = new byte[ecken.Length * zeilen * 4]; // RGBA8
        var haut = new Transform3D[bindKnochen.Length];
        var kasten = new Aabb(ecken[0], Vector3.Zero);
        // Die langen Röcke der drei Arbeitsmodelle hängen fast nur am
        // Oberschenkel. Beim freien Gehen den Saum bis zum Knie weich an
        // beide Knöchel anpassen. Zone 2 (Beine) und die Schuhe bleiben fest.
        var saum = new (float Anteil, float Vorne)[saumAb < zeilen ? ecken.Length : 0];
        int links = -1, rechts = -1;
        if (saumAb < zeilen)
        {
            links = skelett.FindBone("LeftFoot");
            rechts = skelett.FindBone("RightFoot");
            var uv = arrays[(int)Mesh.ArrayType.TexUV].AsVector2Array();
            float rand = ecken.Where((_, i) => Mathf.RoundToInt(uv[i].X) == 1).Min(p => p.Y);
            for (int e = 0; e < ecken.Length; e++)
            {
                var v = ecken[e];
                if (Mathf.RoundToInt(uv[e].X) > 1 || v.Y > rand + .36f) continue;
                float anteil = Mathf.Clamp(1 - (v.Y - rand) / .36f, 0, 1);
                saum[e] = (anteil, Mathf.SmoothStep(-.06f, .115f, v.Z));
            }
        }
        for (var z = 0; z < zeilen; z++)
        {
            // Ferse und Rist unter dem Saum halten, Zehen bleiben sichtbar.
            float vorn = 0, hinten = 0;
            if (z >= saumAb)
            {
                var l = haltungen[z][links].Origin;
                var r = haltungen[z][rechts].Origin;
                // Beim Durchschwingen hebt der Rist die vordere Bahn an.
                // Auch zwischen den gebackenen Posen Platz für die Schuhkappe lassen.
                float hub = Mathf.SmoothStep(.09f, .18f, Math.Max(l.Y, r.Y));
                vorn = Math.Max(.19f, Math.Max(l.Z, r.Z) + .09f) + .032f * hub;
                hinten = Math.Min(-.14f, Math.Min(l.Z, r.Z) - .105f);
            }
            for (var b = 0; b < haut.Length; b++) haut[b] = haltungen[z][bindKnochen[b]] * skin.GetBindPose(b);
            for (var e = 0; e < ecken.Length; e++)
            {
                var p = Vector3.Zero;
                var nr = Vector3.Zero;
                for (var j = 0; j < jeEcke; j++)
                {
                    var w = gewichte[e * jeEcke + j];
                    if (w <= 0) continue;
                    var t = haut[knochen[e * jeEcke + j]];
                    p += w * (t * ecken[e]);
                    nr += w * (t.Basis * normalen[e]);
                }
                nr = nr.Normalized();
                if (z >= saumAb && saum[e].Anteil > 0)
                {
                    var (anteil, vorne) = saum[e];
                    var v = ecken[e];
                    float bahn = Mathf.Lerp(hinten, vorn, vorne) + .16f * (v.Z - .03f);
                    p.Z = Mathf.Lerp(p.Z, bahn, anteil);
                    p.X = Mathf.Lerp(p.X, v.X * 1.04f, anteil);
                    p.Y = Math.Max(p.Y, .123f);
                }
                kasten = kasten.Expand(p);
                var o = (z * ecken.Length + e) * 8;
                HalbSchreiben(lage, o, p.X); HalbSchreiben(lage, o + 2, p.Y); HalbSchreiben(lage, o + 4, p.Z); HalbSchreiben(lage, o + 6, 1f);
                var q = (z * ecken.Length + e) * 4;
                richtung[q] = (byte)Math.Clamp((int)Math.Round((nr.X * 0.5f + 0.5f) * 255), 0, 255);
                richtung[q + 1] = (byte)Math.Clamp((int)Math.Round((nr.Y * 0.5f + 0.5f) * 255), 0, 255);
                richtung[q + 2] = (byte)Math.Clamp((int)Math.Round((nr.Z * 0.5f + 0.5f) * 255), 0, 255);
                richtung[q + 3] = 255;
            }
        }
        return new ProbeVatDaten(name, ecken.Length, zeilen, kasten, lage, richtung);
    }

    private static int[] ProbeBindKnochen(Skin skin, Skeleton3D skelett)
    {
        var aus = new int[skin.GetBindCount()];
        for (var b = 0; b < aus.Length; b++) aus[b] = skin.GetBindBone(b) >= 0 ? skin.GetBindBone(b) : skelett.FindBone(skin.GetBindName(b));
        return aus;
    }

    /// <summary>Lagen aller Ecken eines Netzes in einer Haltung (Modellraum), für die Prüfung der Zwischenbilder.</summary>
    private static Vector3[] ProbeHaeuten(Godot.Collections.Array arrays, Skin skin, int[] bindKnochen, Transform3D[] haltung)
    {
        var ecken = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var knochen = arrays[(int)Mesh.ArrayType.Bones].AsInt32Array();
        var gewichte = arrays[(int)Mesh.ArrayType.Weights].AsFloat32Array();
        var jeEcke = knochen.Length / ecken.Length;
        var haut = new Transform3D[bindKnochen.Length];
        for (var b = 0; b < haut.Length; b++) haut[b] = haltung[bindKnochen[b]] * skin.GetBindPose(b);
        var aus = new Vector3[ecken.Length];
        for (var e = 0; e < ecken.Length; e++)
            for (var j = 0; j < jeEcke; j++)
            {
                var w = gewichte[e * jeEcke + j];
                if (w > 0) aus[e] += w * (haut[knochen[e * jeEcke + j]] * ecken[e]);
            }
        return aus;
    }

    /// <summary>
    /// <c>--probepruefen=1</c>: Wie weit liegt eine Ecke zwischen zwei gebackenen Bildern (der Shader mischt linear) von der echten Haltung
    /// weg? Je Clip größte und 95-%-Abweichung in Millimetern, bei <see cref="ProbeVatBilder"/> Bildern je Sekunde und zum Vergleich bei 24.
    /// </summary>
    private void ProbeZwischenbildFehler(int art, string name, Godot.Collections.Array arrays, Skin skin, Skeleton3D skelett, AnimationPlayer spieler, Transform3D zuWurzel)
    {
        var bind = ProbeBindKnochen(skin, skelett);
        var zeilen = new List<string>();
        foreach (var stufe in new[] { "gebacken", "24" })
        {
            var teile = new List<string>();
            foreach (var klip in ProbeKlipsVon(art))
            {
                var fps = stufe == "24" ? 24 : ProbeVatBilderFuer(klip, art);
                var anim = spieler.GetAnimation(klip);
                var bilder = Math.Max(1, (int)Math.Round(anim.Length * fps));
                if (klip.StartsWith("Gang", StringComparison.Ordinal)) fps = bilder / anim.Length;
                var fehler = new List<float>();
                for (var b = 0; b < bilder; b++)
                {
                    var p0 = ProbeHaeuten(arrays, skin, bind, ProbeHaltung(skelett, anim, b / (double)fps, zuWurzel));
                    var p1 = ProbeHaeuten(arrays, skin, bind, ProbeHaltung(skelett, anim, (b + 1) % bilder / (double)fps, zuWurzel));
                    var pm = ProbeHaeuten(arrays, skin, bind, ProbeHaltung(skelett, anim, (b + 0.5) / fps, zuWurzel));
                    var groesst = 0f;
                    for (var e = 0; e < pm.Length; e++) groesst = Math.Max(groesst, (pm[e] - (p0[e] + p1[e]) * 0.5f).Length());
                    fehler.Add(groesst * 1000f);
                }
                fehler.Sort();
                teile.Add($"{klip} {fehler[^1]:0.0}/{fehler[(int)(fehler.Count * 0.95)]:0.0}");
            }
            zeilen.Add($"{(stufe == "24" ? "alle 24 Bilder/s" : $"gebacken ({ProbeVatBilder}, Hacken 24 Bilder/s)")}: {string.Join(", ", teile)}");
        }
        GD.Print($"[passantenprobe] Zwischenbilder {ProbeArten[art].Datei} {name} (größte/95-%-Abweichung je Bildpaar in mm, Modell ohne Volksmaßstab): {string.Join(" | ", zeilen)}");
    }

    /// <summary>Werte der Material-Bibliothek für die Stoffe im VAT-Shader: Schicht, Kachel (Meter) und mittlere Farbe von „tuch“ und „leder“.</summary>
    private static (int Schicht, float Kachel, Vector3 Mittel)[] ProbeStoffschichten()
    {
        var aus = new (int, float, Vector3)[] { (-1, 1f, Vector3.One), (-1, 1f, Vector3.One) };
        if (Json.ParseString(Godot.FileAccess.GetFileAsString("res://daten/materialbibliothek.json")).AsGodotDictionary() is not { Count: > 0 } bib) return aus;
        var liste = bib["schichten"].AsGodotArray();
        for (var i = 0; i < liste.Count; i++)
        {
            var d = liste[i].AsGodotDictionary();
            var stelle = d["name"].AsString() switch { "tuch" => 0, "leder" => 1, _ => -1 };
            if (stelle < 0) continue;
            var m = d["mittel"].AsGodotArray();
            aus[stelle] = (i, (float)d["kachel"].AsDouble(), new Vector3((float)m[0].AsDouble(), (float)m[1].AsDouble(), (float)m[2].AsDouble()));
        }
        return aus;
    }


    /// <summary>Haltung aller Knochen (Modellraum) zur Zeit <paramref name="sekunden"/> eines Clips: Spuren aus der Animation, sonst die Ruhelage.</summary>
    private static Transform3D[] ProbeHaltung(Skeleton3D sk, Animation anim, double sekunden, Transform3D zuWurzel)
    {
        var anzahl = sk.GetBoneCount();
        var dreh = new Quaternion[anzahl];
        var ort = new Vector3[anzahl];
        var mass = new Vector3[anzahl];
        for (var i = 0; i < anzahl; i++)
        {
            var ruhe = sk.GetBoneRest(i);
            dreh[i] = ruhe.Basis.GetRotationQuaternion();
            ort[i] = ruhe.Origin;
            mass[i] = ruhe.Basis.Scale;
        }
        for (var t = 0; t < anim.GetTrackCount(); t++)
        {
            var i = sk.FindBone(anim.TrackGetPath(t).GetConcatenatedSubNames());
            if (i < 0) continue;
            switch (anim.TrackGetType(t))
            {
                case Animation.TrackType.Rotation3D: dreh[i] = anim.RotationTrackInterpolate(t, sekunden); break;
                case Animation.TrackType.Position3D: ort[i] = anim.PositionTrackInterpolate(t, sekunden); break;
                case Animation.TrackType.Scale3D: mass[i] = anim.ScaleTrackInterpolate(t, sekunden); break;
            }
        }
        var global = new Transform3D[anzahl];
        var fertig = new bool[anzahl];
        Transform3D Global(int i)
        {
            if (fertig[i]) return global[i];
            var lokal = new Transform3D(new Basis(dreh[i]).Scaled(mass[i]), ort[i]);
            var eltern = sk.GetBoneParent(i);
            global[i] = eltern >= 0 ? Global(eltern) * lokal : lokal;
            fertig[i] = true;
            return global[i];
        }
        var aus = new Transform3D[anzahl];
        for (var i = 0; i < anzahl; i++) aus[i] = zuWurzel * Global(i);
        return aus;
    }

    /// <summary>
    /// Startoption <c>--probepruefen=1</c> (geht ohne Bildschirm): vergleicht die selbst gerechneten Knochenhaltungen mit denen, die Godots
    /// <see cref="AnimationPlayer"/> nach <see cref="AnimationPlayer.Seek"/> am <see cref="Skeleton3D"/> setzt, und prüft, dass die Ruhelage mit den
    /// Bindungen der Haut genau das importierte Netz ergibt. Ergebnis als <c>[passantenprobe] Prüfung …</c> im Protokoll.
    /// </summary>
    private void ProbeVatPruefen(Node3D wurzel, Skeleton3D sk, AnimationPlayer spieler, Transform3D zuWurzel)
    {
        AddChild(wurzel);
        spieler.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
        var groesste = 0f;
        foreach (var klip in ProbeKlips)
        {
            var anim = spieler.GetAnimation(klip);
            spieler.Play(klip);
            foreach (var t in new[] { 0.0, anim.Length * 0.37, anim.Length * 0.81 })
            {
                spieler.Seek(t, true);
                var eigen = ProbeHaltung(sk, anim, t, zuWurzel);
                for (var i = 0; i < sk.GetBoneCount(); i++)
                    groesste = Math.Max(groesste, (eigen[i].Origin - zuWurzel * sk.GetBoneGlobalPose(i).Origin).Length());
            }
        }
        var ruheFehler = 0f;
        var ruhe = new Transform3D[sk.GetBoneCount()];
        for (var i = 0; i < ruhe.Length; i++) ruhe[i] = sk.GetBoneGlobalRest(i);
        foreach (var teil in wurzel.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
        {
            if (teil.Mesh is not ArrayMesh netz || teil.Skin is not { } skin) continue;
            // Das Backen nimmt an, dass jedes Netz direkt unter dem Skelett hängt, ohne eigene Verschiebung
            if (teil.GetParent() != sk || !teil.Transform.IsEqualApprox(Transform3D.Identity))
                GD.PushWarning($"[passantenprobe] Prüfung: {teil.Name} hängt nicht ohne Verschiebung unter dem Skelett ({teil.GetParent().Name}, {teil.Transform})");
            var arrays = netz.SurfaceGetArrays(0);
            var ecken = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var knochen = arrays[(int)Mesh.ArrayType.Bones].AsInt32Array();
            var gewichte = arrays[(int)Mesh.ArrayType.Weights].AsFloat32Array();
            var jeEcke = knochen.Length / ecken.Length;
            for (var e = 0; e < ecken.Length; e += 7)
            {
                var p = Vector3.Zero;
                for (var j = 0; j < jeEcke; j++)
                {
                    var b = knochen[e * jeEcke + j];
                    var bone = skin.GetBindBone(b) >= 0 ? skin.GetBindBone(b) : sk.FindBone(skin.GetBindName(b));
                    p += gewichte[e * jeEcke + j] * (ruhe[bone] * skin.GetBindPose(b) * ecken[e]);
                }
                ruheFehler = Math.Max(ruheFehler, (p - ecken[e]).Length());
            }
        }
        RemoveChild(wurzel);
        GD.Print($"[passantenprobe] Prüfung: Knochen eigene Rechnung gegen AnimationPlayer höchstens {groesste * 1000:0.000} mm, " +
                 $"Ruhelage mit Bindungen gegen Netz höchstens {ruheFehler * 1000:0.000} mm, Knochen {sk.GetBoneCount()}");
    }

    private static void HalbSchreiben(byte[] ziel, int stelle, float wert)
    {
        var bits = BitConverter.HalfToUInt16Bits((Half)wert);
        ziel[stelle] = (byte)(bits & 0xFF);
        ziel[stelle + 1] = (byte)(bits >> 8);
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  VAT: zeichnen
    // ═════════════════════════════════════════════════════════════════════════

    private int _probeGezeichnet, _probeSkelettSichtbar;

    // Pixel-Look: Die VAT-Netze liegen auf der gewöhnlichen Ebene 1 und erscheinen auch im zweiten Durchgang. Seit PR #385 zeichnet der
    // die Debug-Zeichnung „Unbeleuchtet“ (Eigenfarbe), und die behält das eigene Material samt Vertex-Shader (Godot-Quelltext,
    // render_forward_clustered.cpp: nur „Beleuchtung“, „Überzeichnung“ und „Schattenteilung“ tauschen das Material). Die Figuren stehen dort also in
    // ihrer Bewegung, ihre Eigenfarbe ist die richtige Grundlage für Stufenlicht und Glühen. Die Ausblendung aus Runde 3 (gegen die Ruhehaltung im
    // alten Beleuchtungsbild) ist darum zurückgenommen: Sie hätte jetzt die Eigenfarbe des Bodens unter die Figuren gelegt.

    /// <summary>Einmal je Bild nach den Passanten: alle sichtbaren Probefiguren im Bild in die MultiMeshes schreiben (Lage, Clip, Bild, Farben).</summary>
    private readonly List<MeshInstance3D> _kleiderImBild = new();
    private void ProbeVatZeichnen()
    {
        foreach (var alt in _kleiderImBild) if (IsInstanceValid(alt)) alt.Visible = false;
        _kleiderImBild.Clear();
        if (!ProbeAktiv || _probeVatNetze is null) return;
        foreach (var v in _probeVatNetze.Values) v.Anzahl = 0;
        _probeGezeichnet = 0;
        if (!_stadtVerdeckt)
        {
            foreach (var p in _passanten.Values)
                if (!p.Eingezogen && p.Figur is { Probe: true, ProbeNah: false } f && (_probeVat || f.GewandFern || f.NahWartet) && p.Knoten.Visible)
                    ProbeVatEintragen(f, p.Knoten.Position);
            if (_probeVat)
                foreach (var brand in _blitze.Values)
                    if (brand.Kette is { Fern: true } k)
                        foreach (var h in k.Leute)
                            if (!h.Figur.ProbeNah && IsInstanceValid(h.Knoten) && h.Knoten.Visible && ProbeArtGebacken(h.Figur.ProbeArt))
                                ProbeVatEintragen(h.Figur, h.Knoten.Position, kette: true);
            foreach (var m in _probeMessfiguren)
                if (_probeVat || m.Figur.GewandFern || m.Figur.NahWartet) ProbeVatEintragen(m.Figur, m.Knoten.Position);
            if (_probeVat) KarrenVatEintragen(); // Zieher und Zugtiere der Karren (Stadtansicht.Zugtiere.cs)
        }
        var schatten = _passantenSchatten ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off;
        foreach (var v in _probeVatNetze.Values)
        {
            var mm = v.Knoten.Multimesh;
            if (_probePaletteNeu) v.Stoff?.SetShaderParameter("farben", ProbePaletteFuerShader());
            if (v.Knoten.CastShadow != schatten) v.Knoten.CastShadow = schatten;
            mm.VisibleInstanceCount = Math.Min(v.Anzahl, mm.InstanceCount);
            if (v.Anzahl > 0) RenderingServer.MultimeshSetBuffer(mm.GetRid(), v.Puffer);
            // Erst nach dem Füllen einblenden: noch vor dem Zeichnen dieses Bildes, darum fehlt keine Figur ein Bild lang
            if (v.Gezeigt != Passantendeckel.KnotenZeigen(v.Anzahl)) v.Knoten.Visible = v.Gezeigt = !v.Gezeigt;
        }
        _probePaletteNeu = false;
    }

    private Color[] ProbePaletteFuerShader()
    {
        var aus = new Color[128];
        for (var i = 0; i < _probePalette.Count; i++) aus[i] = _probePalette[i];
        return aus;
    }

    private void ProbeVatEintragen(Figur f, Vector3 lage, bool kette = false)
    {
        if (!_probeTrachten.TryGetValue(f, out var tracht) || !ImBild(lage, 2f)) return;
        var artFertig = ProbeArtGebacken(f.ProbeArt);
        if (Stadtgewand(f) && artFertig && !EinkleidenFern && f.Koerper is null) NahkoerperBauen(f);
        // Solange die Kleidung noch entsteht, steht das gebackene Arbeitsmodell weiter unten (wie in KoerperStellen)
        bool hinkte = _probeVat && f.Modell.Visible && HinktAmSkelett(f);
        if (Stadtgewand(f) && artFertig && (f.Fernleib ??= f.FernBauen!(true)) is { } leib)
        {
            if (hinkte) return; // sein Satz ist eben fertig: dieses Bild noch am Skelett, ab dem nächsten wechseln Figur und Laterne zusammen
            var fern = leib.Fern;
            leib.Arbeit.Visible = false; // auch am Bildrand, wo KoerperStellen nicht mehr läuft: nie beide Fassungen
            if (_probeVat && f.Modell.Visible) f.Modell.Visible = false; // bis eben hinkte er noch am Skelett
            fern.GlobalTransform = f.Modell.GlobalTransform * new Transform3D(Basis.FromScale(Vector3.One * Koerperfaktor(f.ProbeArt)), Vector3.Zero);
            var kopf = leib.Vat.Zeigen(fern, leib.Phase / leib.Dauer, leib.Ganganteil < 0 ? (f.KiKlip == "Gehen" ? 1 : 0) : leib.Ganganteil);
            if (leib.Fackelarm != f.Fackelarm)
            {
                leib.Fackelarm = f.Fackelarm;
                fern.SetInstanceShaderParameter("fackel", Mathf.SmoothStep(0, 1, f.Fackelarm));
            }
            if (leib.Bart is { } bart) bart.Transform = kopf;
            if (tracht.Frisur.Length > 0)
            {
                var ton = tracht.HaarTon.SrgbToLinear();
                var lageKopf = fern.GlobalTransform * kopf;
                HaarMitAnsatzEintragen(tracht, lageKopf * HaarSitze[tracht.Art].Lage(true), lageKopf * AnsatzLage(tracht.Art), ton, StadtKarten(tracht.Art), tracht.Stadtbarett);
            }
            _kleiderImBild.Add(fern);
            _probeGezeichnet++;
            return;
        }
        if (!Passantendeckel.ZeichnetGebacken(_probeVat, artFertig)) return;
        if (HinktAmSkelett(f))
        {
            f.Modell.Visible = true;
            return;
        }
        var klip = GebackeneZeile(f);
        var netzName = $"{tracht.Art}:{(_probeFern ? "Fern" : "Nah")}_{ProbeArten[tracht.Art].Varianten[tracht.Variante]}";
        var (_, bilder) = _probeKlipZeilen[tracht.Art][klip];
        double phase = f.Phase / f.Dauer;
        var bild = (float)(phase * bilder); // Stand in der Schleife, in Bildern
        var farben = tracht.Gewand + 128f * tracht.Beinkleid + 16384f * tracht.Haut;
        var haar = tracht.Haar + (tracht.Bart ? 128f : 0f);
        var xf = f.Modell.GlobalTransform;
        if (tracht.Frisur.Length > 0)
        {
            if (tracht.Schnitt == HaarRuhe.Schnitt.Frei) netzName += "_frei";
            KartenEintragen(tracht, xf, klip, bild);
        }
        Eintragen(netzName, xf, bild, klip + 16f * tracht.Kopf, farben, haar); // y: Clip und Kopffarbe, z: Farben, w: Haar und Bart (figur_vat.gdshader)
        Eintragen($"{tracht.Art}:Fuss_{ProbeFussformen[tracht.Fuss]}", xf, bild, klip + 16f * tracht.Kopf, farben, haar); // Füße (nah und fern dieselben)
        if (!kette && klip == 2) Eintragen($"{tracht.Art}:Last", xf, bild, klip, farben); // die Kiste beim Tragen
        if (klip == 5) Eintragen($"{tracht.Art}:Werkzeug", xf, bild, klip, farben); // die Axt beim Hacken
        foreach (var z in tracht.Zubehoer) Eintragen($"{tracht.Art}:Zub_{z}", xf, bild, klip + 16f * tracht.Kopf, farben, z.StartsWith("bart") ? tracht.BartFarbe : haar); // Berufszubehör, Bärte im eigenen Ton
        _probeGezeichnet++;
    }

    private void Eintragen(string netzName, Transform3D xf, float bild, float klipUndKopf, float farben, float haar = 0f)
    {
        if (_probeVatNetze is null || !_probeVatNetze.TryGetValue(netzName, out var v)) return;
        // Karren in der Blende (KarrenVatEintragen): ins eigene MultiMesh mit Raster, die Stufe 1 … 15 steht in INSTANCE_CUSTOM.y (Ditherblende)
        var stufe = (int)MathF.Round((1f - _vatBlende) * 16f);
        if (stufe >= 16) return;
        if (stufe > 0)
        {
            if (VatBlendeNetz(netzName, v) is not { } blende) return;
            v = blende;
            klipUndKopf += stufe * Ditherblende.VatFaktor;
        }
        var mm = v.Knoten.Multimesh;
        if (v.Anzahl >= mm.InstanceCount)
        {
            mm.VisibleInstanceCount = 0;
            mm.InstanceCount = Math.Max(64, mm.InstanceCount * 2);
            var groesser = new float[mm.InstanceCount * 16];
            Array.Copy(v.Puffer, groesser, Math.Min(v.Puffer.Length, groesser.Length));
            v.Puffer = groesser;
        }
        var i = v.Anzahl++ * 16;
        var p = v.Puffer;
        var b = xf.Basis;
        p[i + 0] = b.X.X; p[i + 1] = b.Y.X; p[i + 2] = b.Z.X; p[i + 3] = xf.Origin.X;
        p[i + 4] = b.X.Y; p[i + 5] = b.Y.Y; p[i + 6] = b.Z.Y; p[i + 7] = xf.Origin.Y;
        p[i + 8] = b.X.Z; p[i + 9] = b.Y.Z; p[i + 10] = b.Z.Z; p[i + 11] = xf.Origin.Z;
        p[i + 12] = bild; p[i + 13] = klipUndKopf; p[i + 14] = farben; p[i + 15] = haar;
    }

    /// <summary>Deckkraft der Figuren, die gerade eingetragen werden: unter 1 nur für Zugtiere und Fuhrmann eines Karrens in der Blende (KarrenVatEintragen).</summary>
    private float _vatBlende = 1f;

    /// <summary>Gebackene Netze, deren Shader kein Raster bekommt (Ditherblende.VatStoff): Ihre Karren-Figuren fehlen während der Blende.</summary>
    private readonly HashSet<string> _vatOhneBlende = new();

    /// <summary>Je gebackenem Netz ein zweites MultiMesh mit Raster für Karren in der Blende, Schlüssel „&lt;Netz&gt;#blende“; null, wenn der Shader nicht passt.</summary>
    private ProbeVatNetz? VatBlendeNetz(string netzName, ProbeVatNetz v)
    {
        if (_probeVatNetze!.TryGetValue($"{netzName}#blende", out var vorhanden)) return vorhanden;
        if (_vatOhneBlende.Contains(netzName)) return null;
        _ditherblende ??= new Ditherblende();
        ProbeVatNetz? neu = null;
        if (v.Knoten.MaterialOverride is ShaderMaterial stoff && _ditherblende.VatStoff(stoff) is { } kopie)
        {
            var mm = v.Knoten.Multimesh;
            var knoten = new MultiMeshInstance3D
            {
                Name = $"{v.Knoten.Name}_Blende", TopLevel = true, MaterialOverride = kopie, CastShadow = v.Knoten.CastShadow,
                Multimesh = new MultiMesh { TransformFormat = mm.TransformFormat, UseCustomData = true, Mesh = mm.Mesh, CustomAabb = mm.CustomAabb },
            };
            AddChild(knoten);
            knoten.GlobalTransform = Transform3D.Identity;
            neu = new ProbeVatNetz { Name = v.Name, Knoten = knoten, Stoff = kopie };
            _probeVatNetze[$"{netzName}#blende"] = neu; // zeichnet mit den übrigen (ProbeVatZeichnen)
        }
        else
        {
            GD.PushWarning($"[blende] kein Raster für das gebackene Netz {netzName}");
            _vatOhneBlende.Add(netzName);
        }
        return neu;
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Messfiguren (--passantenprobe=<n>)
    // ═════════════════════════════════════════════════════════════════════════

    private sealed record ProbeMessfigur(Node3D Knoten, Figur Figur, Vector3 Anfang, Vector3 Richtung, float Strecke, float Tempo, string Art);
    private readonly List<ProbeMessfigur> _probeMessfiguren = new();
    private bool _probeMessfigurenGebaut, _probeMessSchatten = true;
    private double _probeMessZeit, _probeMeldeZeit;
    private readonly Stopwatch _probeUhr = new();
    private double _probeMs;
    private int _probeBilder;

    /// <summary>
    /// Legt einmal die Messfiguren an: ein Raster um den Punkt, auf den die Kamera beim Start blickt (1,6 m Abstand), sechs von zehn gehen auf einer
    /// 8-m-Strecke hin und her, eine steht, eine hackt, eine trägt, eine redet; Männer und Frauen gemischt. Sie sind keine Einwohner (kein Kern, keine Wege, kein Ausweichen) und
    /// stehen auch in Häusern; sie dienen nur der Messung der Zeichen- und Posenkosten.
    /// </summary>
    private void ProbeMessfigurenBauen()
    {
        _probeMessfigurenGebaut = true;
        var mitteBild = GetViewport().GetVisibleRect().Size / 2;
        var o = _kamera.ProjectRayOrigin(mitteBild);
        var r = _kamera.ProjectRayNormal(mitteBild);
        var hoehe = 0f;
        var welt = Mathf.Abs(r.Y) > 1e-4f ? o + r * ((hoehe - o.Y) / r.Y) : o;
        _passantenEbene ??= NeueEbene();
        var mitte = _passantenEbene.ToLocal(welt);
        // Mit --blick=x,z[,zoom] genau dort (die Kamera kann beim ersten Bild noch woanders stehen)
        if (Wasserarten.Startoption("blick")?.Split(',') is { Length: >= 2 } blick
            && float.TryParse(blick[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var bx)
            && float.TryParse(blick[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var bz))
            mitte = new Vector3(bx, 0, bz);
        var seite = ProbeVoelkerMischen == "reihe" ? 4 : (int)Math.Ceiling(Math.Sqrt(ProbeMessfigurenZahl)); // „reihe“: vier Spalten (Mensch, Zwerg, Elb, Halbling)
        for (var i = 0; i < ProbeMessfigurenZahl; i++)
        {
            var nummer = 900000 + i;
            var zeile = i / seite;
            var spalte = i % seite;
            var anfang = mitte + new Vector3((spalte - seite / 2f) * 1.6f, 0, (zeile - seite / 2f) * (ProbeVoelkerMischen == "reihe" ? 2.4f : 1.6f));
            var art = ProbeKlipOption ?? (i % 10) switch { 6 => "Stehen", 7 => "Hacken", 8 => "Tragen", 9 => "Reden", _ => "Gehen" };
            var richtung = zeile % 2 == 0 ? Vector3.Right : Vector3.Left;
            // nicht ins Wasser, nicht in Gebäude, Stände und den Brunnen (NAS 09.11.: Messfiguren im Brunnenbecken am Heumarkt)
            var strecke = art is "Gehen" or "Tragen" ? 8f : 0f;
            if (ProbeMessPlatz(anfang, richtung, strecke) is not { } platz) { _probeMessAusgelassen++; continue; }
            (anfang, strecke) = platz;
            var knoten = new Node3D { Name = $"Probefigur_{i}" };
            _passantenEbene.AddChild(knoten);
            var aussehen = AussehenAusNummer(i * 4 + (i % 7 == 0 ? 1 : 0)); // meist Menschen, Farben gestreut
            var volk = i % 9 == 4 ? Volk.Ork : i % 23 == 5 ? Volk.Oger : Volk.Mensch; // meist Menschen, einige Orks und Oger
            // --passantenvoelker=1: bunte Mischung mit Zwergen, Elben und Halblingen (je ein Viertel); =reihe: je Spalte ein Volk (Mensch, Zwerg, Elb, Halbling) zum Größenvergleich
            if (ProbeVoelkerMischen == "reihe") volk = (spalte % 4) switch { 1 => Volk.Zwerg, 2 => Volk.Elb, 3 => Volk.Halbling, _ => Volk.Mensch };
            if (ProbeVoelkerMischen == "reihe") aussehen = aussehen with { Frau = zeile % 2 == 1 }; // gerade Reihen Männer, ungerade Frauen
            else if (ProbeVoelkerMischen == "1") volk = (i % 8) switch { 0 or 1 => Volk.Zwerg, 2 or 3 => Volk.Elb, 4 or 5 => Volk.Halbling, _ => Volk.Mensch };
            aussehen = aussehen with { Volk = volk, Frau = (volk is Volk.Mensch or Volk.Zwerg or Volk.Elb or Volk.Halbling) && aussehen.Frau || ProbeVoelkerMischen == "reihe" && zeile % 2 == 1, Haut = HautVon(volk), Kopf = i % 3 == 0 && ProbeVoelkerMischen != "reihe" ? Kopfbedeckung.Kapuze : aussehen.Kopf };
            if (ProbefigurEinsetzen(knoten, aussehen, nummer, i % 13 == 0 && ProbeVoelkerMischen != "reihe" ? "Bettler" : null) is not { } figur) { knoten.QueueFree(); continue; }
            if (!_passantenSchatten) FigurSchatten(figur, false);
            figur.InVatListe = true;
            var tempo = art == "Tragen" ? 0.9f : art == "Gehen" && !figur.ProbeRuecklast
                ? PassantenGang.Profil(figur.ProbeArt, figur.Gang).Tempo * GangMass(figur) : 1.3f;
            _probeMessfiguren.Add(new ProbeMessfigur(knoten, figur, anfang, richtung, Math.Max(strecke, 0.01f), tempo, art));
        }
        GD.Print($"[passantenprobe] {_probeMessfiguren.Count} Messfiguren um ({mitte.X:0}, {mitte.Z:0}) gesetzt, {_probeMessAusgelassen} ohne freien Platz ausgelassen");
    }

    private int _probeMessAusgelassen;

    /// <summary>Ein Punkt ohne Wasser (außer Brücke), Gebäude und – auf dem Markt – Stände, Brunnen, Bänke, Kreuz (dieselbe Abfrage wie <see cref="ProbeMessPlatz"/>).</summary>
    private bool ProbeFrei(Vector3 p)
    {
        if (GewaesserForm is { IstLeer: false } wasser && wasser.IstWasser(p.X, p.Z) && DeckHoehe(p.X, p.Z) is null) return false;
        var platz = PlatzBei(p);
        if (platz?.Flaeche is { } f && f.Frei(p.X, p.Z) < 0.6f) return false;
        return PunktFrei(p, platz);
    }

    /// <summary>
    /// Sucht rechnerisch (Raster 1 m, nach Abstand vom Wunschpunkt <paramref name="wunsch"/> bis <paramref name="radius"/>) die Mitte eines Rechtecks
    /// (<paramref name="breite"/> in x, <paramref name="tiefe"/> in z, dazu 1 m Rand), in dem jeder Rasterpunkt frei ist; zusätzlich müssen die Sichtlinien
    /// <paramref name="sicht"/> (Vektoren von der Mitte weg, z. B. zu den Kamerastandorten) frei sein. Null, wenn nichts frei ist.
    /// </summary>
    private Vector3? ProbeFleckSuchen(Vector3 wunsch, float breite, float tiefe, float radius, params Vector3[] sicht) =>
        ProbeFleckSuchen(wunsch, breite, tiefe, radius, null, sicht);

    /// <summary>Wie oben, dazu muss <paramref name="zusatz"/> (z. B. freie Sicht in allen Kameraansichten) für die Mitte gelten; wird erst nach den billigen Prüfungen gefragt.</summary>
    private Vector3? ProbeFleckSuchen(Vector3 wunsch, float breite, float tiefe, float radius, Func<Vector3, bool>? zusatz, params Vector3[] sicht)
    {
        var cand = new List<(float D, int X, int Z)>();
        for (var dx = -(int)radius; dx <= (int)radius; dx++)
            for (var dz = -(int)radius; dz <= (int)radius; dz++) cand.Add((dx * dx + dz * dz, dx, dz));
        cand.Sort((a, b) => a.D != b.D ? a.D.CompareTo(b.D) : a.X != b.X ? a.X.CompareTo(b.X) : a.Z.CompareTo(b.Z)); // fester Wert, keine Zufallsfolge
        foreach (var (d, dx, dz) in cand)
        {
            if (d > radius * radius) break;
            var m = new Vector3(Mathf.Round(wunsch.X) + dx, 0, Mathf.Round(wunsch.Z) + dz);
            bool Ok(Vector3 q) => ProbeFrei(q);
            var gut = true;
            for (var x = -breite / 2 - 1; x <= breite / 2 + 1.01f && gut; x += 1f)
                for (var z = -tiefe / 2 - 1; z <= tiefe / 2 + 1.01f && gut; z += 1f)
                    gut = Ok(m + new Vector3(x, 0, z));
            foreach (var s in sicht)
                for (var t = 0f; t <= 1.001f && gut; t += 1f / Mathf.Max(1, (int)s.Length()))
                    gut = Ok(m + s * t);
            if (gut && (zusatz is null || zusatz(m))) return m;
        }
        return null;
    }

    /// <summary>
    /// Freier Platz für eine Messfigur: Anfang und (bei Gehenden) die ganze Strecke frei von Wasser ohne Brücke, Gebäuden und – auf dem Markt –
    /// Ständen, Brunnen, Bänken und Kreuz (dieselben Abfragen wie die Passanten: <see cref="PunktFrei"/>, <c>Marktflaeche.Frei</c>). Sonst ein
    /// Stück quer versetzt oder mit halber Strecke; null, wenn nichts frei ist.
    /// </summary>
    private (Vector3 Anfang, float Strecke)? ProbeMessPlatz(Vector3 anfang, Vector3 richtung, float strecke)
    {
        bool Frei(Vector3 p) => ProbeFrei(p);
        bool StreckeFrei(Vector3 a, float s)
        {
            for (var d = 0f; d <= s + 1e-3f; d += 1f) if (!Frei(a + richtung * d)) return false;
            return true;
        }
        var quer = new Vector3(-richtung.Z, 0, richtung.X);
        for (var k = 0; k < 9; k++)
        {
            var versatz = (k % 2 == 0 ? 1 : -1) * ((k + 1) / 2) * 0.8f;
            var a = anfang + quer * versatz;
            if (StreckeFrei(a, strecke)) return (a, strecke);
            if (strecke > 0 && StreckeFrei(a, strecke / 2)) return (a, strecke / 2);
        }
        return null;
    }

    /// <summary>Jedes Bild: Messfiguren bewegen (Lage auf der Strecke, Pose über die Sparregeln der Figuren) und alle 10 s eine Messzeile.</summary>
    private void ProbeMessfigurenAktualisieren(double sekunden, double delta)
    {
        if (!ProbeAktiv) return;
        _probeUhr.Restart();
        if (ProbeMessfigurenZahl > 0 && !_probeMessfigurenGebaut && _passantenEbene is not null) ProbeMessfigurenBauen();
        FigurProbeDraussenAktualisieren(delta); // Prüfhilfe --figurprobe ohne Innenraum (Stadtansicht.Pruefhilfe.cs)
        VersehrungReiheKamera(); // Prüfhilfe: Kameraablauf der Reihen (Versehrungen; Stadtansicht.Versehrung.cs)
        _probeMessZeit += sekunden;
        if (_probeMessSchatten != _passantenSchatten)
        {
            _probeMessSchatten = _passantenSchatten;
            foreach (var m in _probeMessfiguren) FigurSchatten(m.Figur, _passantenSchatten);
        }
        foreach (var m in _probeMessfiguren)
        {
            var bewegt = m.Art is "Gehen" or "Tragen";
            if (bewegt)
            {
                // hin und her: Dreieckskurve über die Strecke, an den Enden umdrehen
                var weg = (float)((_probeMessZeit * m.Tempo + m.Figur.Nummer * 0.7) % (2 * m.Strecke));
                var vor = weg < m.Strecke;
                var stelle = vor ? weg : 2 * m.Strecke - weg;
                var richtung = vor ? m.Richtung : -m.Richtung;
                var p = m.Anfang + m.Richtung * stelle;
                p.Y = FussHoehe(p.X, p.Z); // wie die Einwohner: Brücken tragen, in einer Furt waten die Figuren
                m.Knoten.Position = p;
                m.Knoten.Rotation = new Vector3(0, Mathf.Atan2(richtung.X, richtung.Z), 0);
                BewegungSetzen(m.Figur, m.Art, m.Tempo / ((m.Art == "Tragen" ? TragenTempo : GehenTempo) * m.Figur.Beinfaktor));
            }
            else
            {
                var p = m.Anfang;
                p.Y = FussHoehe(p.X, p.Z); // wie die Einwohner: Brücken tragen, in einer Furt waten die Figuren
                m.Knoten.Position = p;
                BewegungSetzen(m.Figur, m.Art);
            }
            if (!_probeVat) m.Figur.Modell.Visible = ImBild(m.Knoten.Position, 30f);
            FigurImBildBewegen(m.Figur, m.Knoten.Position, sekunden);
        }
        _probeMs += _probeUhr.Elapsed.TotalMilliseconds;
    }

    /// <summary>Nach dem Zeichnen: Zeit der Probe mitzählen und alle 10 s eine Zeile <c>[passantenprobe]</c> ins Protokoll.</summary>
    private void ProbeMelden(double delta)
    {
        if (!ProbeAktiv || ProbeOption is null && Wasserarten.Startoption("messung") is null) return; // Messzeilen nur zum Messen
        _probeBilder++;
        _probeMeldeZeit += delta;
        if (_probeMeldeZeit < 10) return;
        _probeSkelettSichtbar = _probeTrachten.Keys.Count(f => IsInstanceValid(f.Modell) && f.Modell.IsVisibleInTree());
        foreach (var brand in _blitze.Values)
        {
            if (brand.Kette is not { } k) continue;
            var nah = 0;
            var vat = 0;
            foreach (var h in k.Leute)
            {
                if (!IsInstanceValid(h.Knoten) || _stadtVerdeckt || !ImBild(h.Knoten.Position, 2)) continue;
                if (h.Figur.ProbeNah) nah++;
                else vat++;
            }
            GD.Print($"[kettenprobe] {k.Ablauf.Plan.BrandId}, {k.Phase}, im Bild {nah} Skelette und {vat} VAT von {k.Leute.Length} Helfern");
            if (k.Griffzeiten is { Count: > 0 } zeiten)
            {
                zeiten.Sort();
                GD.Print($"[kettenarm] {k.Ablauf.Plan.BrandId}, {zeiten.Count} Bilder, Arm-IK CPU in ms, " +
                    $"Median {zeiten[(zeiten.Count - 1) / 2]:0.000}, P95 {zeiten[(int)Math.Ceiling(0.95 * zeiten.Count) - 1]:0.000}, Maximum {zeiten[^1]:0.000}");
                zeiten.Clear();
            }
        }
        var gpu = RenderingServer.ViewportGetMeasuredRenderTimeGpu(GetViewport().GetViewportRid()) + (Fenster.PixelGpuZeit?.Invoke() ?? 0);
        GD.Print($"[passantenprobe] Stufe {(_probeVat ? (_probeFern ? "VAT fern" : "VAT nah") : "Skelett")}, Zoom {_kamera.Size:0}, Probefiguren {_probeTrachten.Count} " +
                 $"(Messfiguren {_probeMessfiguren.Count}, ausgelassen {_probeMessAusgelassen}), im Bild gezeichnet als VAT {_probeGezeichnet}, Skelette sichtbar {_probeSkelettSichtbar}, " +
                 $"Stadtgewänder sichtbar {_kleiderImBild.Count + _probeTrachten.Keys.Count(f => f.Koerper?.Kleid != null && IsInstanceValid(f.Modell) && f.Koerper.Modell.IsVisibleInTree())}, davon VAT {_kleiderImBild.Count}, " +
                 $"Messfiguren-Rechnung {_probeMs / _probeBilder:0.00} ms je Bild, {Engine.GetFramesPerSecond()} Bilder/s, GPU (letztes Bild, nur mit --messung) {gpu:0.00} ms, " +
                 $"{RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} Zeichenaufrufe; {FingerStufenZaehlen()}; {StoffZaehlen()}");
        // Stillstand (NAS 09.11.: eine nahe Figur blieb in der Gehpose stehen): im Bild, mit Gehclip, aber seit der letzten Zeile dieselbe Phase
        var still = 0;
        var gehend = 0;
        var jetzt = new Dictionary<Figur, double>();
        foreach (var p in _passanten.Values)
        {
            if (p.Eingezogen || p.Figur is not { Probe: true } f || !p.Knoten.Visible || !ImBild(p.Knoten.Position)) continue;
            if (f.KiKlip is not ("Gehen" or "Tragen")) continue;
            gehend++;
            if (_probeLetztePhase.TryGetValue(f, out var vorher) && vorher == f.Phase) still++;
            jetzt[f] = f.Phase;
        }
        _probeLetztePhase = jetzt;
        GD.Print($"[passantenprobe] Im Bild gehend {gehend}, davon seit 10 s ohne Fortschritt {still}; nah vor der Ego-Kamera mit Skelett {_passanten.Values.Count(p => p.Figur is { ProbeNah: true })}");
        var zubehoer = _probeTrachten.Values.SelectMany(z => z.Zubehoer).GroupBy(z => z).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => $"{g.Key} {g.Count()}");
        var varianten = _probeTrachten.Values.GroupBy(z => ProbeArten[z.Art].Varianten[z.Variante]).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => $"{g.Key} {g.Count()}");
        GD.Print($"[passantenprobe] Varianten: {string.Join(", ", varianten)}; Zubehör: {string.Join(", ", zubehoer)}; Farbpalette {_probePalette.Count} von 128{(_probePaletteVoll ? ", ÜBERGELAUFEN" : "")}");
        _probeMeldeZeit = 0;
        _probeMs = 0;
        _probeBilder = 0;
    }
}
