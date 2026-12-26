using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;
using System.Runtime.InteropServices;
using V = System.Numerics.Vector3;
using P = System.Numerics.Vector4;

namespace Reichsgilde;

// Die Werkstatt hat nicht für jede Kombination eine native Simulation.
// Dafür zeigen Editor und Einzelkopf dieselben gebundenen Leitsträhnen in Ruhe.
public sealed partial class HaarBartKopf
{
    private const string BasisPfad = "res://assets/modelle/figuren/";
    private readonly List<MeshInstance3D> _ruheZoepfe = new();
    private ShaderMaterial? _ruheMaterial;
    private StandardMaterial3D? _ruheKern;
    internal bool Ruhebild => _ruheMaterial != null || _ruheKern != null;

    private static bool BartErlaubt(string kopf, string id)
    {
        if (kopf.Length < 4 || !Enum.TryParse<Volk>(kopf[..^3], true, out var volk)) return false;
        var art = kopf[^2] == 'm' ? Geschlecht.Mann : Geschlecht.Frau;
        return Bartkatalog.BaerteFuer(volk, art).Any(b => b.Kennung == id);
    }

    private static byte[] Roh(string pfad) => HaarAnpassung.Entpacken(Godot.FileAccess.GetFileAsBytes(BasisPfad + pfad + ".gz"));

    private static V[] Haut(string kopf)
    {
        var gruppe = kopf.StartsWith("mensch_") ? "m" : kopf[..^1];
        var b = Roh($"frisuren/{gruppe}/{kopf[0]}_{kopf[^2..]}.bin");
        return MemoryMarshal.Cast<byte, V>(b.AsSpan(20, BitConverter.ToInt32(b) * 12)).ToArray();
    }

    // Die 1479 Hautpunkte haben bei den erlaubten Bartköpfen dieselbe Reihenfolge.
    // Lokale Verschiebung der drei nächsten Hautpunkte auf die ganze Strähne anwenden.
    private static V Versatz(V p, V[] von, V[] nach)
    {
        if (ReferenceEquals(von, nach)) return V.Zero;
        Span<float> d = stackalloc float[3] { float.MaxValue, float.MaxValue, float.MaxValue };
        Span<int> index = stackalloc int[3];
        for (int i = 0; i < von.Length; i++)
        {
            float q = V.DistanceSquared(von[i], p);
            if (q >= d[2]) continue;
            int j = 2;
            while (j > 0 && q < d[j - 1]) { d[j] = d[j - 1]; index[j] = index[j - 1]; j--; }
            d[j] = q;
            index[j] = i;
        }
        V summe = V.Zero;
        float gewicht = 0;
        for (int i = 0; i < 3; i++)
        {
            float w = 1 / (d[i] + .000001f);
            summe += (nach[index[i]] - von[index[i]]) * w;
            gewicht += w;
        }
        return summe / gewicht;
    }

    private static IEnumerable<(V[] Punkte, int Schritt)> Teile(string kopf, string id)
    {
        if (id is "zwerg_vollbart_41d" or "kurzbart9" or "zwergin_lang" or "zwergin_paar" or "zwergin_flaum")
        {
            string quelle = id.StartsWith("zwergin_") ? kopf : "zwerg_m1";
            string muster = Eintrag(quelle, id)!.Value.GetProperty("dateimuster").GetString()!;
            foreach (var teil in new[] { "haupt", "kinn", "schnauzer", "wange", "kotelette", "uebergang" })
            {
                string pfad = $"baerte/z_{quelle[^2..]}/" + muster.Replace("{teil}", teil);
                if (!Godot.FileAccess.FileExists(BasisPfad + pfad + ".gz")) continue;
                var b = Roh(pfad);
                int n = BitConverter.ToInt32(b, 4), schritt = BitConverter.ToInt32(b, 8);
                var xyz = new V[n * schritt];
                for (int i = 0; i < xyz.Length; i++)
                    xyz[i] = MemoryMarshal.Read<V>(b.AsSpan(160 + i * 16));
                yield return (xyz, schritt);
            }
            yield break;
        }
        // Verlustfrei gepackte Werkstattteile: Anzahl, Punkte je Strähne, XYZ in Metern.
        using var r = new BinaryReader(new MemoryStream(Roh($"baerte/vorschau/{id}")));
        while (r.BaseStream.Position < r.BaseStream.Length)
        {
            int n = r.ReadInt32(), schritt = r.ReadInt32();
            if (n is < 1 or > 8192 || schritt is not (16 or 32)) throw new InvalidDataException(id);
            var xyz = new V[n * schritt];
            r.BaseStream.ReadExactly(MemoryMarshal.AsBytes(xyz.AsSpan()));
            yield return (xyz, schritt);
        }
    }

    private MeshInstance3D? _ruheHaut; // Haut mit dem gemalten Bart der Ruheform

    /// <summary>
    /// Jeder Bart braucht seine Hautschicht (Nutzer, 05.12.2026), auch ein Menschenbart in Ruheform. Dafür dienen die gemalten Ansätze des
    /// Zwergenkopfs <c>z_m1</c>: Menschen- und Zwergenkopf teilen sich die Hautkoordinaten. Schnurr- und Kinnbart zeigen nur ihren Teil davon.
    /// </summary>
    private void RuheHautMalen(MeshInstance3D? haut, string id, Color farbe)
    {
        (string Bild, Vector4 Ausschnitt)? wahl = id switch
        {
            "mensch_vollbart" => ("decal_textur.png", new Vector4(0, 0, 1, 1)),
            "mensch_kurzbart" => ("decal_textur_kurz9.png", new Vector4(0, 0, 1, 1)),
            "schnurrbart" => ("decal_textur_kurz9.png", new Vector4(.43f, .46f, .57f, .548f)),
            "kinnbart" => ("decal_textur_kurz9.png", new Vector4(.45f, .55f, .55f, .70f)),
            _ => null
        };
        if (haut is null || wahl is not var (bild, ausschnitt)) return;
        var mal = new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/shader/haar_decal.gdshader") };
        mal.SetShaderParameter("bart", GD.Load<Texture2D>(BasisPfad + "baerte/z_m1/" + bild));
        mal.SetShaderParameter("lippenabstand", GD.Load<Texture2D>(BasisPfad + "baerte/z_m1/lippenabstand.png"));
        mal.SetShaderParameter("ausschnitt", ausschnitt);
        _ruheHaut = haut;
        haut.MaterialOverlay = mal;
        haut.SetInstanceShaderParameter("hals_bart", true);
        FarbeSetzen(farbe);
    }

    private bool RuheBauen(string kopf, string id, Color farbe)
    {
        var halter = new Node3D { Name = "BartRuhe" };
        AddChild(halter);
        _baustein = halter;
        var quelle = id switch
        {
            "zwergin_kurz" => "zwerg_w1",
            "zwergin_flaum" or "zwergin_lang" or "zwergin_paar" => kopf,
            "halbling_kurzbart" or "halbling_koteletten" => "halbling_m1",
            "kurzbart9" or "zwerg_vollbart_41d" or "bartzopf" or "gabelbart" => "zwerg_m1",
            _ => "mensch_m1"
        };
        var von = Haut(quelle);
        var nach = kopf == quelle ? von : Haut(kopf);
        if (id is "bartzopf" or "gabelbart")
        {
            var modell = GD.Load<PackedScene>(BasisPfad + "probe/passant_probe_zwerg.glb").Instantiate();
            string name = id == "bartzopf" ? "bartzopf" : "bartgabel";
            var teil = modell.FindChild("Zub_" + name, true, false) as MeshInstance3D;
            if (teil == null) { modell.Free(); Entfernen(); return false; }
            var netz = Stadtansicht.BartRuheNetz(teil.Mesh, name);
            modell.Free();
            _ruheKern = new StandardMaterial3D { Roughness = .92f, MetallicSpecular = .1f };
            var delta = Versatz(new V(0, -.065f, .105f), von, nach);
            var lage = new Transform3D(Basis.FromScale(Vector3.One * 1.23f), new Vector3(0, 1.433f, .033f));
            halter.AddChild(new MeshInstance3D { Mesh = netz, MaterialOverride = _ruheKern,
                Transform = lage.AffineInverse().Translated(new Vector3(delta.X, delta.Y - .036f, delta.Z + .002f)) });
            Unterkante = -.23f;
        }
        else
        {
            _ruheMaterial = new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/shader/haar_band.gdshader") };
            _ruheMaterial.SetShaderParameter("fiber_radius", .00072f);
            float unten = 0;
            foreach (var (v, schritt) in Teile(kopf, id))
            {
                int n = v.Length / schritt;
                var punkte = new P[n * 32];
                for (int i = 0; i < n; i++)
                {
                    int start = i * schritt;
                    var delta = Versatz(v[start], von, nach);
                    for (int j = 0; j < 32; j++)
                    {
                        float t = j * (schritt - 1) / 31f;
                        int a = Math.Min((int)t, schritt - 2);
                        var ort = V.Lerp(v[start + a], v[start + a + 1], t - a) + delta;
                        unten = Math.Min(unten, ort.Y);
                        punkte[32 * i + j] = new P(ort, 1);
                    }
                }
                var netz = HaarStreifen.Bauen(punkte, new HaarStreifen.Plan(1, 12, 1), n, false);
                halter.AddChild(new MeshInstance3D { Mesh = HaarBartPhysik.Zeichnen(netz, new HaarLicht(punkte, [])), MaterialOverride = _ruheMaterial });
            }
            if (id == "zwerg_vollbart_41d")
            {
                var zopf = GD.Load<PackedScene>(BasisPfad + "baerte/z_m1/zopf_mischform.glb").Instantiate<Node3D>();
                var d = Versatz(new V(0, -.065f, .105f), von, nach);
                zopf.Position += new Vector3(d.X, d.Y, d.Z);
                halter.AddChild(zopf);
                foreach (var teil in zopf.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
                for (int i = 0; i < teil.Mesh.GetSurfaceCount(); i++)
                {
                    if (teil.Mesh.SurfaceGetMaterial(i) is not StandardMaterial3D alt || !alt.ResourceName.Contains("Zopf")) continue;
                    var stoff = new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/shader/haar_zopf.gdshader") };
                    stoff.SetShaderParameter("haar_atlas", alt.AlbedoTexture);
                    stoff.SetShaderParameter("schere", alt.AlphaScissorThreshold);
                    stoff.SetShaderParameter("k_diffuse", .74f);
                    teil.SetSurfaceOverrideMaterial(i, stoff);
                    _ruheZoepfe.Add(teil);
                }
                unten = -.237f;
            }
            Unterkante = unten;
        }
        Kennung = id;
        FarbeSetzen(farbe);
        return true;
    }
}
