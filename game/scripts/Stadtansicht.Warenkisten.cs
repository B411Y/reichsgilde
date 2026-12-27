using Godot;

namespace Reichsgilde;

/// <summary>
/// Die Holzkisten und Eisenbündel der Warenstapel im Lager – ein Teil der <c>partial class Stadtansicht</c>. Welche Ware in welche Kiste gehört, sagt
/// <see cref="Warenbehaelter"/>; hier stehen Netze und Stoffe (<c>innen/reisekiste_*.glb</c>, <c>innen/nagelkiste_*.glb</c>,
/// <c>innen/eisenbuendel_*.glb</c>, gebaut von <c>tools/modelle/warenkisten/</c>).
///
/// <b>Brandzeichen:</b> Die Zeichenfelder sind je ein Stück der vier Seitenbretter mit eigener zweiter UV-Lage (überall sonst 0/0, dort ist das Bild durchsichtig). Das Bild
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

    /// <summary>Der Holzstoff mit dem Zeichen der Ware, je Kiste, Farbfassung und Ware einmal; ohne Zeichen (Eisenbündel) der Stoff des Modells selbst.</summary>
    private static BaseMaterial3D KistenStoff(Warenbehaelter behaelter, string ware, int fassung)
    {
        if (_kistenStoffe.TryGetValue((behaelter, fassung, ware), out var stoff)) return stoff;
        if (!behaelter.MitZeichen) return _kistenStoffe[(behaelter, fassung, ware)] = KistenTeileVon(behaelter).Holz[fassung];
        stoff = (BaseMaterial3D)KistenTeileVon(behaelter).Holz[fassung].Duplicate();
        stoff.DetailEnabled = true;
        stoff.DetailUVLayer = BaseMaterial3D.DetailUV.UV2;
        stoff.DetailBlendMode = BaseMaterial3D.BlendModeEnum.Mul;
        stoff.DetailAlbedo = Vorladen.Laden<Texture2D>(Warenbehaelter.Zeichen(ware));
        stoff.DetailNormal = Vorladen.Laden<Texture2D>(Warenbehaelter.ZeichenNormale(ware));
        return _kistenStoffe[(behaelter, fassung, ware)] = stoff;
    }

    /// <summary>Eine Lage: eine Kiste, oder zwei Bündel unter einem leeren Knoten (vorn und hinten, das hintere gewendet und in der anderen Farbfassung).</summary>
    private static MeshInstance3D WarenkisteBauen(Warenbehaelter behaelter, string ware, int fassung)
    {
        if (behaelter.Stueck == 1) return new() { Mesh = KistenTeileVon(behaelter).Netz, MaterialOverride = KistenStoff(behaelter, ware, fassung) };
        var lage = new MeshInstance3D();
        for (var i = 0; i < behaelter.Stueck; i++)
        {
            var (quer, drehung) = behaelter.StueckStellung(i);
            lage.AddChild(new MeshInstance3D
            {
                Mesh = KistenTeileVon(behaelter).Netz,
                MaterialOverride = KistenStoff(behaelter, ware, (fassung + i) % 2),
                Position = new Vector3(0, 0, quer),
                RotationDegrees = new Vector3(0, drehung, 0),
            });
        }
        return lage;
    }

    /// <summary>Stellt die Lagen eines Stapels: leicht versetzt und verdreht, oder gerade.</summary>
    private static void StapelStellen(MeshInstance3D[] lagen, Warenbehaelter behaelter, bool gerade)
    {
        for (var i = 0; i < lagen.Length; i++)
        {
            var (versatz, drehung) = behaelter.Stellung(i, gerade);
            lagen[i].Position = new Vector3(versatz, behaelter.Mitte(i), 0);
            lagen[i].RotationDegrees = new Vector3(0, drehung, 0);
        }
    }

    /// <summary>Steht ein neuer Stapel zu dicht an einem anderen und trägt einer davon Stangenbündel, stehen beide gerade (<see cref="Warenbehaelter.ZuEng"/>).</summary>
    private static void EngeStapelGerade(ModellRaumDaten md, LagerStapel neu)
    {
        foreach (var nachbar in md.Stapel.Where(s => s != neu))
        {
            var abstand = nachbar.Wurzel.Position - neu.Wurzel.Position;
            if (!Warenbehaelter.ZuEng(neu.Behaelter, nachbar.Behaelter, abstand.X, abstand.Z)) continue;
            StapelStellen(neu.Kisten, neu.Behaelter, gerade: true);
            StapelStellen(nachbar.Kisten, nachbar.Behaelter, gerade: true);
        }
    }
}
