using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Der Talentbaum der Einrichtung (PR #224), gemeinsam für Betriebe (<see cref="EinrichtenAnzeige"/>) und das Wohnhaus (<see cref="WohnhausBaumAnzeige"/>):
/// drei Spalten × drei Reihen (Reihe = Gebäudestufe), je Stück ein Knopf mit Icon und Rahmen nach Zustand (gekauft grün, kaufbar golden,
/// gerade nicht möglich rotbraun, gesperrt grau), dazu Linien von der Voraussetzung zum Stück. Reihen über der Gebäudestufe liegen grau.
/// Ein Klick kauft (der Befehl geht über den Boten); der Hinweis mit Wirkung, Preis, Voraussetzung und Amortisation ist ein gewöhnlicher
/// Tooltip, also festheftbar und mit Lexikon-Verweisen.
///
/// Icons: <c>res://assets/oberflaeche/icons/einrichtung_&lt;kennung&gt;.png</c>, solange es die nicht gibt, ein ähnliches Waren-Icon (<see cref="Ersatz"/>)
/// oder allein der Name.
/// </summary>
public static partial class TalentbaumAnsicht
{
    /// <summary>Waren-Icons als Platzhalter, bis es eigene Einrichtungs-Icons gibt (Kennung → Datei ohne Endung in assets/oberflaeche/icons).</summary>
    private static readonly Dictionary<string, string> Ersatz = new()
    {
        ["Werkzeug1"] = "werkzeug", ["Werkzeug2"] = "werkzeug", ["Regale"] = "schrank", ["Ladentheke"] = "truhe", ["Lehrlingsstube"] = "schemel",
        ["Schuerzen"] = "lumpen", ["Handschuhe"] = "lumpen", ["Eisentuer"] = "beschlag", ["Riegel"] = "beschlag", ["Loeschfass"] = "holz",
        ["Hausapotheke"] = "heilsalbe", ["Vorratskammer"] = "roggen", ["Kueche"] = "kraeuter", ["Stube"] = "schemel", ["Bibliothek"] = "psalter",
        ["Hauswaechter"] = "armbrust", ["Hauswappen"] = "prunkschwert", ["Hunde"] = "armbrust", ["Kettenhemd"] = "silberkette",
    };

    /// <summary>
    /// Eigene Texte und Bilder für einen anderen Baum auf derselben Ansicht (Lebensweise, Charaktersystem Teil 3a): Zeile unter dem Namen (statt Preis in Gulden),
    /// Hinweistext und Bild je Stück. Ohne Angabe gilt der Einrichtungsbaum.
    /// </summary>
    public sealed record BaumTexte(Func<BaumStueck, string> Preis, Func<BaumStueck, string> Tipp, Func<BaumStueck, Texture2D?> Bild);

    /// <summary>Gemeinsamer Rahmen beider Einrichtungstafeln. Der Rollbereich begrenzt die natürliche Größe auf das Sichtfeld.</summary>
    public static (PanelContainer Tafel, VBoxContainer Inhalt) Fenster(string schluessel, string titel)
    {
        var tafel = new PanelContainer { Theme = FensterStil.Thema };
        var rand = new MarginContainer { ThemeTypeVariation = "TafelRand" };
        tafel.AddChild(rand);
        var inhalt = new VBoxContainer
        {
            ThemeTypeVariation = "TafelSeite",
            CustomMinimumSize = new Vector2(FensterStil.Mass("breite", "BaumRaster"), 0),
        };
        rand.AddChild(inhalt); // Schließen über das Kreuz im festen Fensterkopf oder Esc
        Rollbereich.Einhuellen(tafel);
        Fensterrahmen.Anmelden(tafel, schluessel, titel: titel);
        tafel.Hide();
        return (tafel, inhalt);
    }

    /// <summary>Ändert sich einer der sichtbaren Werte, werden auch die festgehefteten Hinweise aktualisiert.</summary>
    public static string Stand(Einrichtungsbaum baum, double kasse) =>
        $"{baum.Stufe}|{Zahlenformat.Ganz(kasse)}|" + string.Join(";", baum.Stuecke.Select(e =>
            $"{e.Kennung}:{e.Zustand}:{Zahlenformat.Ganz(e.Preis)}:{e.Verboten}:{Zahlenformat.Ganz(e.MehrgewinnJeJahr)}:{(e.Amortisationsjahre is { } j ? Zahlenformat.Kommazahl(j) : "")}"));

    public static void Einrichtung(VBoxContainer inhalt, Einrichtungsbaum baum, string name, double kasse, string waehrung,
        Func<int, string> reihenName, Action<BaumStueck> kauf)
    {
        FensterStil.Text(inhalt, $"{name} · {Zahlenformat.Ganz(kasse)} {waehrung} in der Kasse", "TafelName",
            FensterStil.Mass("breite", "BaumRaster"), zentriert: true);
        if (baum.Stuecke.Count == 0)
        {
            FensterStil.Text(inhalt, "Hier gibt es keine Einrichtung zu kaufen.", "TafelText", zentriert: true);
            return;
        }
        inhalt.AddChild(Bauen(baum, waehrung, reihenName, kauf));
        FensterStil.Text(inhalt, "Gold zum Kaufen anklicken · Grün vorhanden · Grau gesperrt · Rotbraun derzeit zu teuer oder im Umbau",
            "TafelText", FensterStil.Mass("breite", "BaumRaster"), zentriert: true);
    }

    /// <summary>Eine Zeile je Stufe, in einem Feld können mehrere Stücke nebeneinander liegen.</summary>
    public static Control Bauen(Einrichtungsbaum baum, string waehrung, Func<int, string> reihenName, Action<BaumStueck> klick, BaumTexte? texte = null)
    {
        var feld = new Linienfeld { Theme = FensterStil.Thema, ThemeTypeVariation = "BaumRaster", Columns = baum.Spalten.Count + 1 };
        feld.AddChild(new Control());
        foreach (var spalte in baum.Spalten)
            FensterStil.Text(feld, spalte, "BaumKopf", zentriert: true);

        for (var reihe = 1; reihe <= baum.Reihen; reihe++)
        {
            var frei = baum.Stufe >= reihe;
            var name = FensterStil.Text(feld, reihenName(reihe) + (frei ? "" : "\ngesperrt"), frei ? "BaumKopf" : "BaumGrau");
            name.VerticalAlignment = VerticalAlignment.Center;
            foreach (var spalte in baum.Spalten)
            {
                var zelle = new MarginContainer { ThemeTypeVariation = "BaumPolster", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                feld.Zelle(zelle, frei);
                var inhalt = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, ThemeTypeVariation = "TafelReiheEng" };
                zelle.AddChild(inhalt);
                foreach (var s in baum.Stuecke.Where(s => s.Spalte == spalte && s.Reihe == reihe))
                {
                    var knopf = Stueck(inhalt, baum, s, waehrung, klick, texte);
                    feld.Merken(s, knopf);
                }
            }
        }
        return feld;
    }

    private static Button Stueck(Container eltern, Einrichtungsbaum baum, BaumStueck s, string waehrung, Action<BaumStueck> klick, BaumTexte? texte)
    {
        // Knopf und Inhalt teilen sich dieselbe Fläche. Bild und Text reichen die Maus bis zum Knopf durch.
        var platz = new MarginContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        eltern.AddChild(platz);
        var kaufbar = s.Zustand == Baumzustand.Kaufbar;
        var knopf = new Button
        {
            ThemeTypeVariation = "Baum" + s.Zustand, Disabled = !kaufbar,
            MouseDefaultCursorShape = kaufbar ? Control.CursorShape.PointingHand : Control.CursorShape.Arrow,
            TooltipText = texte is not null ? texte.Tipp(s) : Tipp(baum, s, waehrung),
        };
        if (s.Zustand == Baumzustand.Gekauft) knopf.SetMeta(Mauszeiger.NurLesen, true); // abgeschaltet, aber nicht gesperrt: nur zum Lesen
        if (kaufbar) knopf.Pressed += () => klick(s);
        platz.AddChild(knopf);
        var rand = new MarginContainer { ThemeTypeVariation = "BaumPolster", MouseFilter = Control.MouseFilterEnum.Ignore };
        platz.AddChild(rand);
        var inhalt = new VBoxContainer { ThemeTypeVariation = "TafelDicht", MouseFilter = Control.MouseFilterEnum.Ignore };
        rand.AddChild(inhalt);
        var gesperrt = s.Zustand == Baumzustand.Gesperrt;
        var icon = texte is not null ? texte.Bild(s) : Icon(s.Kennung);
        if (icon is not null)
        {
            var bild = new TextureRect
            {
                Texture = icon, TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                CustomMinimumSize = Vector2.One * FensterStil.Mass("bild", "BaumRaster"),
                SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter, MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            if (gesperrt) bild.SelfModulate = FensterStil.Farbe("gedaempft", "BaumRaster");
            inhalt.AddChild(bild);
        }
        var breite = FensterStil.Mass("knoten", "BaumRaster");
        FensterStil.Text(inhalt, s.Name, gesperrt ? "BaumGrau" : "TafelText", breite, zentriert: true).MouseFilter = Control.MouseFilterEnum.Ignore;
        var preis = texte is not null ? texte.Preis(s) : s.Zustand == Baumzustand.Gekauft
            ? s.Vorhanden switch { "Hausapotheke" => "vorhanden", "Hauswaechter" => "angestellt", _ => "gekauft" }
            : s.Jaehrlich ? $"{Zahlenformat.Ganz(s.Preis)} im Jahr" : $"{Zahlenformat.Ganz(s.Preis)} {waehrung}";
        var typ = s.Zustand switch
        {
            Baumzustand.Gekauft => "TafelGut", Baumzustand.Kaufbar => "TafelAkzent",
            Baumzustand.NichtJetzt => "TafelWarnung", _ => "BaumGrau",
        };
        FensterStil.Text(inhalt, preis, typ, zentriert: true).MouseFilter = Control.MouseFilterEnum.Ignore;
        return knopf;
    }

    private static Texture2D? Icon(string kennung) =>
        WarenIcons.Icon("einrichtung_" + kennung) ?? (Ersatz.TryGetValue(kennung, out var ersatz) ? WarenIcons.Icon(ersatz) : null);

    /// <summary>Hinweistext eines Stücks: Wirkung, Preis, Voraussetzung, Amortisation, Sperrgrund.</summary>
    public static string Tipp(Einrichtungsbaum baum, BaumStueck s, string waehrung)
    {
        var zeilen = new List<string> { s.Name, s.Wirkung };
        if (s.Vorhanden == "Hausapotheke") zeilen.Add("Gehört zu jedem Wohnhaus.");
        else if (s.Jaehrlich) zeilen.Add($"Lohn von {Zahlenformat.Ganz(s.Preis)} {waehrung} im Jahr");
        else if (s.Zustand != Baumzustand.Gekauft) zeilen.Add($"Kostet {Zahlenformat.Ganz(s.Preis)} {waehrung}");
        zeilen.Add($"Ab Gebäudestufe {s.Reihe}");
        if (s.Voraussetzung is { } v) zeilen.Add("Benötigt " + (baum.Stuecke.FirstOrDefault(x => x.Kennung == v)?.Name ?? v));
        if (s.Amortisationsjahre is { } jahre && s.MehrgewinnJeJahr > 0)
            zeilen.Add($"Rechnet sich nach etwa {Zahlenformat.Kommazahl(jahre)} Jahren bei rund {Zahlenformat.Ganz(s.MehrgewinnJeJahr)} {waehrung} mehr im Jahr.");
        if (s.Vorhanden != "Hausapotheke")
            zeilen.Add(s.Zustand == Baumzustand.Gekauft ? (s.Jaehrlich ? "Schon angestellt." : "Schon gekauft.")
                : s.Verboten ?? (s.Jaehrlich ? "Ein Klick stellt ihn ein." : "Ein Klick kauft das Stück."));
        return string.Join("\n", zeilen);
    }

    /// <summary>Das Raster zeichnet hinter den Knöpfen. Neu zeichnen erst bei einer Änderung der Anordnung.</summary>
    private sealed partial class Linienfeld : GridContainer
    {
        private readonly Dictionary<string, (Button Knopf, Baumzustand Zustand)> _knoepfe = new();
        private readonly List<(string Von, Button Nach)> _linien = new();
        private readonly List<(Control Zelle, bool Frei)> _zellen = new();

        public void Zelle(Control zelle, bool frei)
        {
            AddChild(zelle);
            _zellen.Add((zelle, frei));
            zelle.ItemRectChanged += QueueRedraw;
        }

        public void Merken(BaumStueck s, Button knopf)
        {
            _knoepfe[s.Kennung] = (knopf, s.Zustand);
            if (s.Voraussetzung is { } vor) _linien.Add((vor, knopf));
            knopf.ItemRectChanged += QueueRedraw;
            // Die Gruppe kann sich innerhalb der Zelle verschieben, ohne die Knopfgröße zu ändern.
            knopf.GetParent<Control>().ItemRectChanged += QueueRedraw;
        }

        public override void _Draw()
        {
            foreach (var (zelle, frei) in _zellen)
                DrawStyleBox(GetThemeStylebox(frei ? "frei" : "gesperrt", "BaumRaster"), zelle.GetRect());

            var lokal = GetGlobalTransform().AffineInverse();
            foreach (var (von, nach) in _linien)
            {
                if (!_knoepfe.TryGetValue(von, out var a)) continue;
                var anfang = lokal * (a.Knopf.GetGlobalTransform() * new Vector2(a.Knopf.Size.X / 2, a.Knopf.Size.Y));
                var ende = lokal * (nach.GetGlobalTransform() * new Vector2(nach.Size.X / 2, 0));
                var mitte = (anfang.Y + ende.Y) / 2;
                var farbe = FensterStil.Farbe(a.Zustand == Baumzustand.Gekauft ? "erfuellt" : "offen", "BaumRaster");
                DrawPolyline(new[] { anfang, new Vector2(anfang.X, mitte), new Vector2(ende.X, mitte), ende },
                    farbe, FensterStil.Mass("strich", "BaumRaster"), true);
            }
        }
    }
}
