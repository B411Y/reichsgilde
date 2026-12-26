using Godot;

namespace Reichsgilde;

/// <summary>
/// Der Knopfkasten der neuen Fenster als Theme-StyleBox (fenster_thema.tres): gebläutes Eisen mit gehämmerter Kante, gemalt von
/// <see cref="Schmiedekante"/> in der Größe und Schärfe, in der er auf dem Bildschirm steht. Jeder Knopf bekommt eine von mehreren Varianten.
/// </summary>
[GlobalClass]
public partial class SchmiedeKasten : StyleBox
{
    private const string FlaechenPfad = "res://assets/oberflaeche/zunftlade/tisch/blaueisen.webp";
    private const int Varianten = 5;

    /// <summary>0 normal, 1 darüber, 2 gedrückt, 3 gesperrt.</summary>
    [Export] public int Zustand { get; set; }

    /// <summary>Der wichtigste Knopf: Rand aus Messing.</summary>
    [Export] public bool Haupt { get; set; }

    // Je Steuerelement und Zustand ein Bild; es wird erst ersetzt, wenn dasselbe Steuerelement in anderer Größe neu zeichnet
    private static readonly Dictionary<(ulong, int, bool), (Vector3I Mass, ImageTexture Bild)> Gemalt = new();
    private static byte[]? _flaeche;
    private static int _seite;

    public override void _Draw(Rid toCanvasItem, Rect2 rect)
    {
        var massstab = Engine.GetMainLoop() is SceneTree baum ? Mathf.Max(1f, baum.Root.GetFinalTransform().Scale.X) : 1f;
        int b = Mathf.RoundToInt(rect.Size.X * massstab), h = Mathf.RoundToInt(rect.Size.Y * massstab);
        if (b <= 0 || h <= 0) return;
        // Die Kennung des Steuerelements bleibt über alle Zustände gleich: Der Knopf behält seine Hammerschläge
        var variante = (int)(toCanvasItem.Id % Varianten);
        var schluessel = (toCanvasItem.Id, Zustand, Haupt);
        var mass = new Vector3I(b, h, Mathf.RoundToInt(massstab * 100));
        if (!Gemalt.TryGetValue(schluessel, out var gemalt) || gemalt.Mass != mass)
        {
            Flaeche();
            var daten = Schmiedekante.Malen(b, h, massstab, (Schmiedekante.Zustand)Zustand, Haupt, variante + 1, _flaeche!, _seite);
            Gemalt[schluessel] = gemalt = (mass, ImageTexture.CreateFromImage(Image.CreateFromData(b, h, false, Image.Format.Rgba8, daten)));
        }
        RenderingServer.CanvasItemAddTextureRect(toCanvasItem, rect, gemalt.Bild.GetRid());
    }

    private static void Flaeche()
    {
        if (_flaeche is not null) return;
        var bild = GD.Load<Texture2D>(FlaechenPfad).GetImage();
        if (bild.IsCompressed()) bild.Decompress();
        bild.Convert(Image.Format.Rgb8);
        _seite = bild.GetWidth();
        _flaeche = bild.GetData();
    }
}
