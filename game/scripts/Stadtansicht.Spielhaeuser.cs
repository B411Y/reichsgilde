using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Die Wohnhäuser der Spielhäuser (Spieler und KI) – siebter Teil der <c>partial class Stadtansicht</c>.
///
/// Der Kern (<c>Wohnungswesen</c>) führt je Haus die Stufe (Fachwerkhaus, Bürgerhaus, Steinhaus, Stadtpalais, Hof),
/// einen laufenden Ausbau (<c>FertigAb</c>) und einen Brandschaden (<c>WohnhausInstandBis</c>). Die Darstellung liest das
/// jedes Bild, baut das Haus aber nur neu, wenn sich etwas davon ändert.
///
/// Jedes Spielhaus bekommt einen <b>Wohnhausplatz der Karte</b> (in der Greybox ein Doppelplatz am Ring, 17 m Front); welchen, legt der Kern
/// fest (Grundstücke, Stadtansicht.Bauen.cs). So passen auch Stadtpalais und Hof. Wohnhausplätze ohne Spielhaus nehmen Einwohnerhäuser auf
/// (Stadtansicht.Wohnviertel.cs).
/// </summary>
public partial class Stadtansicht
{
    /// <summary>So viele Spielhäuser zeigt das Hauptmenü zur Zierde.</summary>
    private const int MusterSpielhaeuser = 4;

    /// <summary>
    /// Im Hauptmenü: Spielhäuser in verschiedenen Stufen auf den ersten Wohnhausplätzen der Karte, in den Farben der Startbelegung (Spieler, dann die
    /// KI-Häuser), damit man sieht, was es gibt.
    /// </summary>
    private void SpielhaeuserMuster()
    {
        if (_karte is null) return;
        var start = _karte.Startbelegung;
        // jedes Haus in der Farbe seines Wappens (17.11.2026); der Spieler mit dem Vorgabe-Wappen des Menüs, ältere Karten mit ihrer festen Farbe
        var farben = start.Haeuser.Select(h => (string?)h.Hausfarbe).Prepend(start.Spieler.Farbe ?? Reichsgilde.Core.Dynastie.Wappen.Vorlagen[0].Hausfarbe()).ToList();
        var plaetze = _karte.Wohnhausplaetze.Take(MusterSpielhaeuser).ToList();
        for (var i = 0; i < plaetze.Count; i++)
        {
            var g = plaetze[i];
            var groesse = GroesseVon(g);
            var farbe = i < farben.Count && farben[i] is { } text && Color.HtmlIsValid(text) ? Color.FromHtml(text) : i == 0 ? Spieler : Rivale;
            SpielhausModell(Punkt3(g.Punkt), DrehungVon(g), groesse.X, groesse.Y, groesse.Y / 2, Math.Max(0, 4 - i), false, false, false, farbe, null, null);
        }
    }

    /// <summary>Der Rußstand der Spielhäuser mit Brandschaden (nach Kennung): Wird das Modell neu gebaut, etwa weil es wieder brennt, geht er auf das neue über.</summary>
    private readonly Dictionary<string, Brandgrad> _hausruss = new();

    public static string WohnhausKennung(Konto k) => "wohnhaus:" + k.Inhaber;

    // ═════════════════════════════════════════════════════════════════════════
    //  Modelle der Stufen
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Baut das Wohnhaus einer Stufe auf einer Fläche (Vorderseite lokal +Z, zur Gasse): die Plätze der Karte sind 17 × 8 m
    /// (Doppelplatz am Ring), Neubauten 8 × 10, 12 × 10 oder 16 × 14 m mit 2 m Vorplatz davor (<paramref name="vorne"/> ist die lokale
    /// z-Koordinate der Hausfront). Die Häuser kommen als Modelle aus Blender (0 Fachwerkhaus, 1 Bürgerhaus, 2 Steinhaus, 3 Stadtpalais,
    /// 4 Stadthof), eingesetzt über <see cref="ModellEinsetzen"/>; fehlt eine Datei, meldet das Spiel einen Fehler und das Haus fehlt.
    /// Bei laufendem Ausbau steht ein Gerüst davor, nach einem Brand ist das Dach rußig, im Leerstand sind Tür und Fenster vernagelt.
    /// <paramref name="ankerKennung"/> ist der Schlüssel für Tür- und Karrenanker (<see cref="TuerAnker"/>); ohne Angabe die <paramref name="kennung"/>.
    /// <paramref name="brennt"/>: Seit dieser Spielminute brennt das Haus (Flammen, dann Schwelen, Stadtansicht.Feuer.cs) – solange ohne Gerüst.
    /// <paramref name="volk"/>: das Volk des Besitzers, nur für den Stil des Neubau-Hauses (<see cref="NeubauModell"/>).
    /// </summary>
    private Node3D SpielhausModell(Vector3 mitte, float drehungY, float platzBreite, float platzTiefe, float vorne,
                                   int stufe, bool imBau, bool brand, bool leer, Color? farbe, string? kennung, string? name, string? zusatz = null,
                                   string? ankerKennung = null, long? brennt = null, Volk? volk = null)
    {
        var flaeche = new Vector2(platzBreite, platzTiefe);
        var g = new Node3D { Name = "Spielhaus", Position = AufFundament(mitte, drehungY, flaeche), Rotation = new Vector3(0, drehungY, 0) };
        AddChild(g);
        GruppenSockel(g, drehungY, flaeche); // auf einem Hang steht das Haus auf einem Bruchsteinsockel (Stadtansicht.Gelaende.cs)
        var klick = new Aabb(new Vector3(-Mathf.Min(16, platzBreite) / 2, 0, -platzTiefe / 2), new Vector3(Mathf.Min(16, platzBreite), 10, platzTiefe)); // Klickkörper: die Fläche, 10 m hoch, solange das Modell nicht bekannt ist
        if (Katalog?.Wohnhaus(stufe) is { Modell: { } datei } baustein)
        {
            datei = NeubauModell(datei, mitte, volk); // Probe --neubauprobe=1: neues Wohnhaus statt des Fachwerkhauses, Grundform fest aus dem Platz (Stadtansicht.Neubau.cs)
            // Ausbau, Sanierung und Instandsetzung nach dem Brand: mit S2 dasselbe Gerüst und derselbe Staub wie beim Neubau (Stadtansicht.S2.cs)
            var umbau = imBau || (brand && brennt is null);
            // Der Ruß kommt mit dem Modell, das Feuer erst danach (BrandAnbringen): Darum steht sein Anfang hier fest, sonst wäre ein brennendes Haus sofort schwarz
            var getragen = kennung is not null && _hausruss.TryGetValue(kennung, out var frueher) ? frueher : null;
            (float Dach, float Holz)? bisher = getragen is null ? null : (getragen.DachWert, getragen.HolzWert);
            (float Dach, float Holz)? russ = brand ? Russstand.Anfang(bisher, brennt is not null) : null;
            var instanz = ModellEinsetzen(datei, g, Vector3.Zero,
                new ModellZustand(Geruest: umbau && !S2Aktiv, Leerstand: leer, Brand: brand, Besitzer: farbe, Russ: russ), ankerKennung ?? kennung);
            if (kennung is not null)
            {
                if (brand && instanz is not null && _brandgrade.TryGetValue(instanz.Wurzel.GetInstanceId(), out var grad)) _hausruss[kennung] = grad;
                else _hausruss.Remove(kennung);
            }
            if (instanz is not null)
                instanz.Wurzel.Transform = ModellImPlatz(Hauslage.Wohnhaus(datei, platzBreite, platzTiefe, vorne - ModellFront(baustein)));
            if (instanz is not null && umbau)
                UmbauSetzen(instanz.Wurzel, datei, true, (int)(Hauslage.PlatzSaat(mitte.X, mitte.Z) & 0xffff));
            if (instanz is not null)
                foreach (var (teil, _) in instanz.Fenster)
                    teil.SetInstanceShaderParameter("s3_volk", Stubenwahl.Stil(NeubauVolkFest ?? volk));
            NeubauMerken(kennung, datei, instanz);
            // Ein Quader um das ganze Haus verdeckt, was hinter ihm liegt, an den Ecken über dem schrägen Dach (Köln: der Steg des Rheinkrans zeigte „Haus Overstolz“):
            // Der Klickkörper umschließt deshalb nur den Grundriss des Modells und drei Viertel seiner Höhe (Dachspitze und Fahnenmast sind trotzdem zu treffen: der Strahl läuft dahinter hindurch).
            if (instanz is not null && LokalerUmriss(instanz.Wurzel) is { } umriss)
            {
                var u = instanz.Wurzel.Transform * umriss;
                klick = new Aabb(new Vector3(u.Position.X, 0, u.Position.Z), new Vector3(u.Size.X, Mathf.Clamp(u.End.Y * 0.75f, 4f, 12f), u.Size.Z));
            }
            if (brennt is { } start && instanz is not null && kennung is not null) BrandAnbringen(kennung, instanz, start);
        }
        else
            GD.PushError($"Das Wohnhaus der Stufe {stufe} fehlt im Gebäudekatalog.");

        if (kennung is not null)
        {
            Klickflaeche(kennung, klick.GetCenter() with { Y = klick.Size.Y / 2 }, klick.Size, g);
            var text = name + (zusatz is not null ? $" ({zusatz})" : imBau ? " (Ausbau)" : brennt is not null ? " (brennt)" : brand ? " (nach Brand)" : leer ? " (Leerstand)" : "");
            Beschriftung(text, new Vector3(0, 16, 0), 44, g, kennung);
        }
        return g;
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Lage der Wohnhaus-Modelle (Einsetzen: Stadtansicht.Modelle.cs)
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Wo die Hausfront in den Modellen liegt: Der Ursprung ist die Mitte der belegten Fläche (Tiefe aus dem Gebäudekatalog, mit Vorplatz),
    /// davon 2 m Vorplatz – die Front liegt also bei z = Tiefe/2 − 2 (+3 bei 10 m, +5 beim Stadthof). Auf einem Neubau sitzt das Modell damit
    /// genau in der Mitte; auf den Wohnhausplätzen der Karte (8 m tief, Front an der Gasse) steht die Front an der Gasse und der Rest ragt nach hinten.
    /// </summary>
    private static float ModellFront(Reichsgilde.Core.Bauen.Baustein baustein) => (float)(baustein.Groesse?[1] ?? 10) / 2 - Vorplatz;

    // ═════════════════════════════════════════════════════════════════════════
    //  Auswahltafel
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Text für die Auswahltafel eines Spielhaus-Wohnhauses. Null, wenn die Kennung keines ist.</summary>
    public string? WohnhausText(string kennung)
    {
        if (!kennung.StartsWith("wohnhaus:") || _simulation?.Wirtschaft is not { } w) return null;
        var g = w.Bauen.Grundstuecke.FirstOrDefault(x => x.Art == Reichsgilde.Core.Bauen.Grundstuecksart.Wohnhaus && x.Arbeit is null
                                                         && x.Besitzer is { } b && WohnhausKennung(b) == kennung);
        if (g?.Besitzer is not { } k) return null;
        var minute = _simulation.Zeit.VergangeneMinuten;
        var zeilen = new List<string> { $"Wohnhaus – {k.Inhaber}", "" };
        if (!k.IstAktiv)
        {
            zeilen.Add($"Leerstand: {k.Inhaber} {AusDemSpielGrund(k)}. Das {w.Wohnen.Stufe(k)?.Name} steht leer.");
            return string.Join("\n", zeilen);
        }
        zeilen.Add($"{w.Wohnen.Stufe(k)?.Name}" + (w.Wohnen.Stufe(k) is { Ansehen: > 0 } s ? $" · +{s.Ansehen:0} Ansehen" : ""));
        if (k.WohnhausFertigAb is { } fertig && fertig > minute)
            zeilen.Add($"Ausbau zum {w.Wohnen.NaechsteStufe(k)?.Name} – fertig {FertigText(fertig)}");
        if (k.WohnhausInstandBis is { } instand && instand > minute)
            zeilen.Add($"Nach einem Brand wird es instand gesetzt (bis {new Reichsgilde.Core.Zeit.Spielzeit(instand).UhrzeitText} Uhr) – bis dahin fehlt sein Ansehen.");
        if (k.Hauswaechter) zeilen.Add("Ein Hauswächter bewacht es.");
        return string.Join("\n", zeilen);
    }

    /// <summary>Warum ein Haus nicht mehr mitspielt: „ist bankrott" oder „ist erloschen" (ohne Erben).</summary>
    private static string AusDemSpielGrund(Konto k) => k.IstBankrott ? "ist bankrott" : "ist erloschen";

    /// <summary>„gegen 14:30 Uhr" am selben Spieltag, sonst das Datum.</summary>
    private string FertigText(long minute)
    {
        var zeit = new Reichsgilde.Core.Zeit.Spielzeit(minute);
        return zeit.Jahr == _simulation!.Zeit.Jahr ? "gegen " + zeit.UhrzeitText + " Uhr" : zeit.DatumText;
    }
}
