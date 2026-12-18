using Godot;
using Reichsgilde.Core.Zeit;

namespace Reichsgilde;

/// <summary>Nur für lokale Projekte. Keine Vorladung, Klassenregistrierung oder Szenenabhängigkeit vom Add-on.</summary>
internal sealed record FernbaumImposter(Mesh Netz, Material Stoff)
{
    private const string Zusatz = "res://addons/ultimate_imposters/";
    private const string Vorlage = Zusatz + "runtime/impostor_instance_3d.gd";
    private const string Daten = "res://assets/privat/fernbaeume/";
    private static readonly string[] Arten = { "Fichte1", "Fichte2", "Fichte3", "Fichte4" };
    public static string Hinweis { get; private set; } = Pruefen();
    public static bool Verfuegbar => Hinweis.Length == 0;

    private static string Pruefen()
    {
        if (!Godot.FileAccess.FileExists(Zusatz + "plugin.cfg") || !Godot.FileAccess.FileExists(Vorlage)
            || !Godot.FileAccess.FileExists(Zusatz + "runtime/impostor_data.gd"))
            return "Das lokale Add-on fehlt. Die üblichen Fernmodelle bleiben aktiv.";

        foreach (var zeit in new[] { Jahreszeit.Fruehling, Jahreszeit.Sommer, Jahreszeit.Winter })
            foreach (var art in Arten)
                if (!Godot.FileAccess.FileExists(Datei(zeit, art)))
                    return "Die lokalen Fichtenbilder fehlen. Die üblichen Fernmodelle bleiben aktiv.";
        return "";
    }

    // Sommer und Herbst haben in Baumjahr dieselben Fichtenfarben.
    private static string Datei(Jahreszeit zeit, string art) =>
        $"{Daten}{(zeit == Jahreszeit.Herbst ? Jahreszeit.Sommer : zeit)}/{art}.res";

    public void Anwenden(MultiMeshInstance3D fern)
    {
        fern.Multimesh.Mesh = Netz;
        fern.MaterialOverride = Stoff;
    }

    public static void Laden(Jahreszeit zeit, Dictionary<string, FernbaumImposter> karten)
    {
        var skript = GD.Load<GDScript>(Vorlage);
        foreach (var art in Arten)
        {
            if (skript is not null && Karte(skript, Datei(zeit, art)) is { } karte)
                karten[art] = karte;
            else
            {
                // Keine Mischung aus gültigen und unvollständigen Varianten.
                karten.Clear();
                Hinweis = "Die lokalen Fichtenbilder sind nicht nutzbar. Die üblichen Fernmodelle bleiben aktiv.";
                return;
            }
        }
    }

    private static FernbaumImposter? Karte(GDScript skript, string pfad)
    {
        var daten = GD.Load<Resource>(pfad);
        if (daten is null || daten.Get("albedo").AsGodotObject() is not Texture2D
            || daten.Get("normal_depth").AsGodotObject() is not Texture2D || daten.Get("orm").AsGodotObject() is not Texture2D)
            return null;

        var vorlage = skript.New().AsGodotObject() as Node;
        try
        {
            if (vorlage is not MeshInstance3D bild || !bild.HasMethod("flush")) return null;
            bild.Set("shape", 4); // Automatische Form in Version 1.5.2, Qualität bleibt auf Hoch.
            bild.Set("data", daten);
            bild.Call("flush");
            return bild.Mesh is { } netz && bild.MaterialOverride is { } stoff ? new(netz, stoff) : null;
        }
        finally
        {
            vorlage?.Free();
        }
    }
}

public partial class Stadtansicht
{
    private readonly Dictionary<string, FernbaumImposter> _fernbaumKarten = new();
    private Jahreszeit? _fernbaumZeit;

    private void FernbaumKartenNachfuehren()
    {
        // Erst beim ersten Fernblick laden. Ein Zoomwechsel allein erfordert kein erneutes Laden.
        Jahreszeit? zeit = Fenster.FernbaumImposterAn && FernbaumImposter.Verfuegbar ? _jahreszeit : null;
        if (zeit == _fernbaumZeit || (_baumNah && _fernbaumZeit is null)) return;
        _fernbaumZeit = zeit;
        _fernbaumKarten.Clear();
        if (zeit.HasValue) FernbaumImposter.Laden(zeit.Value, _fernbaumKarten);

        foreach (var (_, fern, art, netz) in _baumStufen)
        {
            if (fern is null || !IsInstanceValid(fern) || netz is null || Baumjahr.Art(art) != "Fichte") continue;
            if (_fernbaumKarten.TryGetValue(art, out var karte)) karte.Anwenden(fern);
            else
            {
                fern.MaterialOverride = null;
                fern.Multimesh.Mesh = OberflaecheNetz(netz);
            }
        }
    }
}