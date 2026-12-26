using Godot;

namespace Reichsgilde;

/// <summary>
/// Die Holzkisten der Warenstapel im Lager – ein Teil der <c>partial class Stadtansicht</c>. Welche Ware in welche Kiste gehört, sagt
/// <see cref="Warenbehaelter"/>; hier stehen Netze und Stoffe (<c>innen/reisekiste_*.glb</c>, <c>innen/nagelkiste_*.glb</c>, gebaut von
/// <c>tools/modelle/warenkisten/</c>).
///
/// <b>Brandzeichen:</b> Das Zeichenfeld ist ein Stück des Vorderbretts mit eigener zweiter UV-Lage (überall sonst 0/0, dort ist das Bild durchsichtig). Das Bild
/// der Ware wird als Detail des Holzstoffs daraufgerechnet: keine aufgelegte Fläche, die flimmern könnte, und ein Stoff je Kiste.
/// </summary>
public partial class Stadtansicht
{
    /// <summary>Netz einer Kiste und der Holzstoff ihrer beiden Farbfassungen.</summary>
    private sealed record KistenTeile(Mesh Netz, BaseMaterial3D[] Holz);

    private static readonly Dictionary<Warenbehaelter, KistenTeile> _kistenTeile = new();
    private static readonly Dictionary<(Warenbehaelter, int Fassung, string Ware), BaseMaterial3D> _kistenStoffe = new();

    private Warenbehaelter BehaelterVon(string ware) =>
        _wirtschaft is { } w ? Warenbehaelter.Fuer(w.Daten, ware, pfad => ResourceLoader.Exists(pfad)) : Warenbehaelter.Quader;

    /// <summary>
    /// Lädt beim Aufbau eines Raums mit Lager die Kisten und Zeichen aller Waren, die es gibt (auf dem Hauptfaden, siehe <see cref="Vorladeregel"/>): Kommt später
    /// eine Ware dazu, stockt nichts. Nur beim ersten Raum ist etwas zu tun.
    /// </summary>
    private void WarenkistenVorbereiten()
    {
        foreach (var ware in _wirtschaft?.Daten.Waren.Keys.ToList() ?? new List<string>())
            if (BehaelterVon(ware) is { HatModell: true } behaelter)
                for (var fassung = 0; fassung < 2; fassung++) KistenStoff(behaelter, ware, fassung);
    }

    private static KistenTeile KistenTeileVon(Warenbehaelter behaelter)
    {
        if (_kistenTeile.TryGetValue(behaelter, out var teile)) return teile;
        static Mesh Netz(string datei)
        {
            var modell = Modell(datei)!.Instantiate<Node3D>();
            var netz = modell.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>().First().Mesh;
            modell.Free();
            return netz;
        }
        var (a, b) = (Netz(behaelter.Modell("a")), Netz(behaelter.Modell("b")));
        // Beide Farbfassungen haben dasselbe Netz, von b zählt nur der Stoff
        return _kistenTeile[behaelter] = new KistenTeile(a, new[] { (BaseMaterial3D)a.SurfaceGetMaterial(0), (BaseMaterial3D)b.SurfaceGetMaterial(0) });
    }

    /// <summary>Der Holzstoff mit dem Zeichen der Ware, je Kiste, Farbfassung und Ware einmal.</summary>
    private static BaseMaterial3D KistenStoff(Warenbehaelter behaelter, string ware, int fassung)
    {
        if (_kistenStoffe.TryGetValue((behaelter, fassung, ware), out var stoff)) return stoff;
        stoff = (BaseMaterial3D)KistenTeileVon(behaelter).Holz[fassung].Duplicate();
        stoff.DetailEnabled = true;
        stoff.DetailUVLayer = BaseMaterial3D.DetailUV.UV2;
        stoff.DetailBlendMode = BaseMaterial3D.BlendModeEnum.Mul;
        stoff.DetailAlbedo = Vorladen.Laden<Texture2D>(Warenbehaelter.Zeichen(ware));
        stoff.DetailNormal = Vorladen.Laden<Texture2D>(Warenbehaelter.ZeichenNormale(ware));
        return _kistenStoffe[(behaelter, fassung, ware)] = stoff;
    }

    private static MeshInstance3D WarenkisteBauen(Warenbehaelter behaelter, string ware, int fassung) =>
        new() { Mesh = KistenTeileVon(behaelter).Netz, MaterialOverride = KistenStoff(behaelter, ware, fassung) };
}
