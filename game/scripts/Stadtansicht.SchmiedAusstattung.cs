using Godot;

namespace Reichsgilde;

/// <summary>
/// Die feine Einrichtung der Schmiede (Stufe 2) – ein Teil der <c>partial class Stadtansicht</c>. Nur im Raum: Aus
/// <c>innen/schmied_s2_ausstattung.glb</c> (gebaut von <c>tools/modelle/schmied_s2_ausstattung/</c>) kommen die neuen Netze und zwei Laternen;
/// Blasebalg und Schürzen ersetzen die alten Netze in ihren Knoten (Kauf, Klickfläche und Sichtbarkeit bleiben). Dazu Asche und Ruß als weiche
/// Decals. Das Hausmodell bleibt unverändert; fehlt die Datei, sieht der Raum aus wie ohne sie.
/// </summary>
public partial class Stadtansicht
{
    /// <summary>Höhe des Bodens im Raum der Stufe 2.</summary>
    private const float SchmiedBoden = 0.314f;

    private static ImageTexture? _russBoden, _russHaube;

    /// <summary>
    /// Vor Flammen und Stoffen: Die neuen Netze bekommen die Stoffe des Raums (gleicher Name, so werden die Laternenscheiben zu Horn mit Flamme);
    /// was dazukommt, hängt unter dem Werkraum. Gibt den Rest (die Ersatznetze) zurück, null ohne die Datei.
    /// </summary>
    private Node3D? SchmiedAusstattungEinhaengen(Node3D wurzel, string datei)
    {
        if (datei != Schmiedmodell.Zwei || wurzel.FindChild("Raum_Werk", true, false) is not Node3D werk
            || !ResourceLoader.Exists($"res://assets/modelle/{Schmiedmodell.Ausstattung}.glb") || Modell(Schmiedmodell.Ausstattung) is not { } szene) return null;
        var raumStoffe = new Dictionary<string, Material>();
        foreach (var teil in wurzel.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
            if (teil.Mesh is { } netz)
                for (var i = 0; i < netz.GetSurfaceCount(); i++)
                    if (netz.SurfaceGetMaterial(i) is { } stoff) raumStoffe.TryAdd(stoff.ResourceName, stoff);
        var neu = szene.Instantiate<Node3D>();
        foreach (var kind in neu.GetChildren().OfType<Node3D>().ToList())
        {
            if (kind is MeshInstance3D { Mesh: { } netz })
                for (var i = 0; i < netz.GetSurfaceCount(); i++) // das Netz wird nur hier gebraucht, darum direkt am Netz
                    if (netz.SurfaceGetMaterial(i) is { } stoff && raumStoffe.TryGetValue(stoff.ResourceName, out var raumStoff)) netz.SurfaceSetMaterial(i, raumStoff);
            var name = kind.Name.ToString();
            if (!name.StartsWith("Ausstattung_") && !name.StartsWith("Licht_")) continue;
            neu.RemoveChild(kind);
            kind.Owner = null; // gehörte zur Szene der Datei
            werk.AddChild(kind);
        }
        return neu;
    }

    /// <summary>
    /// Nach Durchlauf und Ebenen: Blasebalg und Schürzen bekommen die neuen Netze (die Klickflächen stehen schon), die Laterne im Flügel leuchtet
    /// auch dessen Wände an (sie liegen nicht auf der Ebene des Werkraums), dazu der Ruß.
    /// </summary>
    private void SchmiedAusstattungFertig(Node3D wurzel, Node3D neu)
    {
        foreach (var (raum, ersatz) in Schmiedmodell.AusstattungsTausch)
            if (wurzel.FindChild(raum, true, false) is MeshInstance3D alt && neu.GetNodeOrNull<MeshInstance3D>(ersatz) is { } netz) alt.Mesh = netz.Mesh;
        neu.Free();
        if (wurzel.FindChild("Licht_10", true, false)?.GetChildren().OfType<Light3D>().FirstOrDefault(l => !l.HasMeta(NurGiMeta)) is { } licht) licht.LightCullMask |= 1u;
        SchmiedRussAnlegen(wurzel);
    }

    /// <summary>
    /// Stellt Griff und Riemen am Blasebalg: ohne <paramref name="hand"/> senkrecht wie gebaut, sonst als ein gerader Zug vom Hebel zur Hand
    /// (<see cref="Schmiedmodell.BalgZug"/>). Der Riemen dreht um seinen Aufhängepunkt am Hebel (Ursprung seines Knotens), das Netz des Griffs
    /// steht im Maß des Raums. Ohne die beiden Knoten passiert nichts.
    /// </summary>
    private static void SchmiedBalgGriffStellen(Node3D wurzel, System.Numerics.Vector3? hand)
    {
        if (wurzel.FindChild("Ausstattung_Griff", true, false) is not MeshInstance3D { Mesh: { } holz } griff
            || wurzel.FindChild("Ausstattung_Riemen", true, false) is not MeshInstance3D { Mesh: { } leder } riemen) return;
        var kasten = holz.GetAabb();
        var laenge = -leder.GetAabb().Position.Y; // das Netz des Riemens hängt vom Ursprung nach unten
        var (oben, ort) = (new Vector3(kasten.GetCenter().X, kasten.End.Y, kasten.GetCenter().Z), riemen.Position);
        var zug = Schmiedmodell.BalgZug(new(ort.X, ort.Y, ort.Z), hand, oben.Y, kasten.Size.Y / 2, laenge);
        var drehung = new Basis(new Quaternion(zug.Drehung.X, zug.Drehung.Y, zug.Drehung.Z, zug.Drehung.W));
        riemen.Basis = drehung * Basis.FromScale(new Vector3(1, zug.Riemen / laenge, 1));
        griff.Transform = new Transform3D(drehung, new Vector3(zug.GriffOben.X, zug.GriffOben.Y, zug.GriffOben.Z) - drehung * oben);
    }

    /// <summary>Asche und Ruß: weiche Decals vor Esse, Amboss und Kohlenkiste und am Rauchfang. Am Boden nur 6 cm hoch, damit nichts auf die Figuren fällt.</summary>
    private void SchmiedRussAnlegen(Node3D wurzel)
    {
        if (_russBoden is null)
        {
            var bild = Russmaske();
            _russHaube = MitMipmaps(bild.GetRegion(new Rect2I(0, 5, 256, 123))); // die obere Hälfte: am Rauchfang läuft der Ruß nur nach oben aus
            _russBoden = MitMipmaps(bild);
        }
        // Mitte x und z, Breite, Tiefe, Drehung in Grad, Deckung: vor der Esse, am Amboss, an der Kohle, am Schleifstein, am Blasebalg
        foreach (var (x, z, breit, tief, grad, deckung) in new[]
                 {
                     (-2.95f, 0.25f, 4.0f, 2.0f, 0f, 0.85f), (-2.75f, 1.00f, 2.3f, 1.9f, 25f, 0.60f), (-5.70f, 1.25f, 1.7f, 1.9f, 10f, 0.75f),
                     (5.25f, 2.35f, 1.8f, 1.6f, 15f, 0.60f), (-0.35f, -0.50f, 1.4f, 1.2f, -20f, 0.75f),
                 })
            wurzel.AddChild(new Decal
            {
                Position = new Vector3(x, SchmiedBoden, z), RotationDegrees = new Vector3(0, -grad, 0), Size = new Vector3(breit, 0.06f, tief),
                TextureAlbedo = _russBoden, AlbedoMix = deckung, NormalFade = 0.6f,
            });
        var schraege = new Vector3(0, 0.4804f, 0.877f); // Vorderseite des Rauchfangs (von y 2,48 | z -0,20 nach y 3,63 | z -0,83)
        wurzel.AddChild(new Decal
        {
            Transform = new Transform3D(new Basis(Vector3.Right, schraege, Vector3.Right.Cross(schraege)), new Vector3(-2.95f, 2.9725f, -0.4698f)),
            Size = new Vector3(2.9f, 0.1f, 1.09f), TextureAlbedo = _russHaube, AlbedoMix = 0.95f, NormalFade = 0.6f,
        });
    }

    private static ImageTexture MitMipmaps(Image bild)
    {
        bild.GenerateMipmaps();
        return ImageTexture.CreateFromImage(bild);
    }

    /// <summary>Farbe aus dem Bodenfleck der Schmiede, Deckung aus weichem, unregelmäßigem Rand mal Rauschen in drei Körnungen (256 × 256).</summary>
    private static Image Russmaske()
    {
        const int n = 256;
        var bild = BodenfleckTextur(Bodenfleckart.Schmiede, true).GetImage();
        bild.Convert(Image.Format.Rgba8);
        bild.Resize(n, n, Image.Interpolation.Lanczos);
        var zufall = new Random(4);
        var koerner = new[] { (Zellen: 8, Anteil: 0.5f), (Zellen: 16, Anteil: 0.3f), (Zellen: 48, Anteil: 0.2f) }.Select(k =>
        {
            var werte = new byte[k.Zellen * k.Zellen];
            zufall.NextBytes(werte);
            var korn = Image.CreateFromData(k.Zellen, k.Zellen, false, Image.Format.L8, werte);
            korn.Resize(n, n, Image.Interpolation.Cubic);
            return (Bild: korn, k.Anteil);
        }).ToArray();
        for (var y = 0; y < n; y++)
            for (var x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n * 2 - 1, v = (y + 0.5f) / n * 2 - 1, r = Mathf.Sqrt(u * u + v * v), w = Mathf.Atan2(v, u);
                var rand = 1 + 0.13f * Mathf.Sin(3 * w + 0.7f) + 0.08f * Mathf.Sin(5 * w + 2.1f) + 0.05f * Mathf.Sin(9 * w + 4);
                var t = Mathf.SmoothStep(0, 1, (1 - r * 1.28f / rand) / 0.85f);
                var rauschen = koerner.Sum(k => k.Bild.GetPixel(x, y).R * k.Anteil);
                var farbe = bild.GetPixel(x, y);
                farbe.A = r > 0.98f ? 0 : Mathf.Clamp(t * (0.55f + 0.75f * rauschen), 0, 1);
                bild.SetPixel(x, y, farbe);
            }
        return bild;
    }
}
