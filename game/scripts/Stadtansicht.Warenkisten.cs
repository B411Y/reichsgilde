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
    /// <summary>Ab diesem Abstand zur Kamera (Meter) steht die erste bzw. zweite Fernstufe. Die Blickpunkte der Lager liegen 0,6 bis 6,8 m vor den Kisten.</summary>
    private const float KisteFern1Ab = 5f, KisteFern2Ab = 9f;

    /// <summary>Netze einer Kiste (nah, fern 1, fern 2) und der Holzstoff ihrer beiden Farbfassungen.</summary>
    private sealed record KistenTeile(Mesh[] Netze, BaseMaterial3D[] Holz);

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
        static List<Mesh> Netze(string datei)
        {
            var modell = Modell(datei)!.Instantiate<Node3D>();
            var netze = modell.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>().OrderBy(x => x.Name.ToString(), StringComparer.Ordinal).Select(x => x.Mesh).ToList();
            modell.Free();
            return netze;
        }
        var (a, b, fern) = (Netze(behaelter.Modell("a"))[0], Netze(behaelter.Modell("b"))[0], Netze(behaelter.Modell("fern")));
        // Beide Farbfassungen haben dasselbe Netz, die Fernstufen tragen keine Bilder und bekommen den Stoff der Nahfassung
        return _kistenTeile[behaelter] = new KistenTeile(new[] { a, fern[0], fern[1] }, new[] { (BaseMaterial3D)a.SurfaceGetMaterial(0), (BaseMaterial3D)b.SurfaceGetMaterial(0) });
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

    /// <summary>
    /// Eine Kiste: das Nahnetz, darunter als Kinder die Fernstufen. Alle drei tragen denselben Umriss, damit sie bei genau demselben Abstand wechseln. Ohne Spielraum
    /// (Margin): Die Raumkamera steht fest, und eine Kiste, die innerhalb des Spielraums erstmals erscheint, zeigte Godot in keiner Stufe.
    /// </summary>
    private static MeshInstance3D WarenkisteBauen(Warenbehaelter behaelter, string ware, int fassung)
    {
        var netze = KistenTeileVon(behaelter).Netze;
        var stoff = KistenStoff(behaelter, ware, fassung);
        var umriss = netze[0].GetAabb();
        MeshInstance3D Stufe(int nr, float von, float bis) =>
            new() { Mesh = netze[nr], MaterialOverride = stoff, CustomAabb = umriss, VisibilityRangeBegin = von, VisibilityRangeEnd = bis };
        var kiste = Stufe(0, 0, KisteFern1Ab);
        kiste.AddChild(Stufe(1, KisteFern1Ab, KisteFern2Ab));
        kiste.AddChild(Stufe(2, KisteFern2Ab, 0));
        return kiste;
    }
}
