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
    /// <summary>Nur Prüfläufe: Vollbart ohne Büschel, für den Kostenvergleich.</summary>
    internal static bool ProbeOhneBueschel;
    /// <summary>Im kleinen Fenster der Leiste genügt je Strähne die halbe Punktzahl (6 statt 12, kraus 9 statt 18); das spart gut die Hälfte der Dreiecke der Bartsträhnen.</summary>
    internal bool Kleinbild { get; init; }
    internal static bool ProbeVolleGlieder; // nur Prüfläufe
    private static readonly Vector4 ZopfTon = new(1, .86f, .72f, 1); // das Zopfnetz ist sonst heller und grauer als die Strähnen daneben (gemessen)
    private readonly List<MeshInstance3D> _ruheZoepfe = new();
    private readonly List<ShaderMaterial> _ruheMaterialien = new(); // je Teil eins
    private readonly List<(Node3D Teil, Vector3 Ort)> _ruheAmKinn = new(); // Kern, Leder, Ringe
    private BartMimik? _mimik;
    private MeshInstance3D? _mimikHaut;
    private int[] _mimikFormen = [];
    private float[] _mimikWerte = [];
    private byte[] _mimikBytes = [];
    private int _mimikHoehe;
    private double _mimikAnlegen;
    private ImageTexture? _mimikTextur;
    private static readonly Dictionary<string, BartMimik.Haut> MimikHaeute = new(StringComparer.Ordinal);
    private StandardMaterial3D? _ruheKern;
    internal bool Ruhebild => _ruheMaterialien.Count > 0 || _ruheKern != null;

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

    private static IEnumerable<(V[] Punkte, int Schritt, bool Zusatz)> Teile(string kopf, string id)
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
                yield return (xyz, schritt, false);
            }
            if (id == "kurzbart9") // schließt die Kieferkante hinter dem Hauptteil (tools/modelle/bart_kiefer.py)
                foreach (var (xyz, schritt) in Gepackt("kurzbart9_kiefer")) yield return (xyz, schritt, false);
        }
        else foreach (var (xyz, schritt) in Gepackt(id)) yield return (xyz, schritt, false);
        // Feines Haar an der Oberkante der Oberlippe (tools/modelle/bart_oberkante.py)
        if (Godot.FileAccess.FileExists(BasisPfad + $"baerte/vorschau/{id}_oberkante.gz"))
            foreach (var (xyz, schritt) in Gepackt(id + "_oberkante")) yield return (xyz, schritt, true);
    }

    private static IEnumerable<(V[] Punkte, int Schritt)> Gepackt(string id)
    {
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

    /// <summary>Jeder Bart braucht seine Hautschicht (Nutzer, 05.12.2026), auch in Ruheform; welche, steht in <see cref="BartHaut"/>.</summary>
    private void RuheHautMalen(MeshInstance3D? haut, string kopf, string id, Color farbe)
    {
        if (haut is null) return;
        if (BartHaut.Fuer(kopf, id) is not { } schicht) { Melden($"[haar] Bart „{id}“ ohne Hautschicht"); return; }
        var mal = new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/shader/haar_decal.gdshader") };
        mal.SetShaderParameter("bart", GD.Load<Texture2D>(BasisPfad + "baerte/" + schicht.Bild));
        mal.SetShaderParameter("lippenabstand", GD.Load<Texture2D>(BasisPfad + "baerte/" + schicht.Lippen));
        mal.SetShaderParameter("ausschnitt", new Vector4(schicht.Links, schicht.Oben, schicht.Rechts, schicht.Unten));
        mal.SetShaderParameter("staerke", schicht.Staerke);
        _ruheHaut = haut;
        haut.MaterialOverlay = mal;
        haut.SetInstanceShaderParameter("hals_bart", true);
        FarbeSetzen(farbe);
    }

    // Haut samt Formen kommt aus dem Netz, das auch gezeichnet wird; einmal je Kopfform ausgelesen.
    private static BartMimik.Haut? MimikHaut(string kopf, MeshInstance3D haut)
    {
        if (MimikHaeute.TryGetValue(kopf, out var fertig)) return fertig;
        if (haut.Mesh is not ArrayMesh netz || netz.GetBlendShapeCount() == 0) return null;
        static V Ort(Vector3 v) => new V(v.X, v.Y, v.Z) / KopfraumFaktor;
        using var a = netz.SurfaceGetArrays(0);
        var punkte = Array.ConvertAll(a[(int)Mesh.ArrayType.Vertex].AsVector3Array(), Ort);
        bool absolut = netz.BlendShapeMode == Mesh.BlendShapeMode.Normalized;
        var formen = netz.SurfaceGetBlendShapeArrays(0).Select((f, nr) =>
        {
            var weg = Array.ConvertAll(f[(int)Mesh.ArrayType.Vertex].AsVector3Array(), Ort);
            if (absolut) for (int i = 0; i < weg.Length; i++) weg[i] -= punkte[i];
            return (netz.GetBlendShapeName(nr).ToString(), weg);
        });
        return MimikHaeute[kopf] = new BartMimik.Haut(punkte, a[(int)Mesh.ArrayType.Index].AsInt32Array(), formen);
    }

    private void MimikAnlegen(string kopf, MeshInstance3D? haut, List<(V, V)> straehnen)
    {
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        if (haut is null || MimikHaut(kopf, haut) is not { } netz) { Melden($"[haar] Bart „{kopf}“ ohne Mimik"); return; }
        _mimik = new BartMimik(netz, straehnen);
        _mimikHaut = haut;
        _mimikFormen = _mimik.Formen.Select(f => haut.FindBlendShapeByName(f)).ToArray();
        _mimikWerte = new float[_mimikFormen.Length];
        _mimikHoehe = (_mimik.Wege.Length + 511) / 512;
        _mimikBytes = new byte[512 * _mimikHoehe * 16];
        _mimikTextur = ImageTexture.CreateFromImage(Image.CreateFromData(512, _mimikHoehe, false, Image.Format.Rgbaf, _mimikBytes));
        foreach (var m in _ruheMaterialien)
        {
            m.SetShaderParameter("mimik", _mimikTextur);
            if (m.GetShaderParameter("mimik_fest").AsBool()) m.SetShaderParameter("mimik_ab", _mimik.Kinnpaar);
        }
        MimikFolgen();
        _mimikAnlegen = uhr.Elapsed.TotalMilliseconds;
    }

    /// <summary>Zieht den Bart der Ruheform der Haut nach. Rechnet nur, wenn sich eine Form geändert hat.</summary>
    internal void MimikFolgen()
    {
        if (_mimik is null || _mimikHaut is null || !IsInstanceValid(_mimikHaut)) return;
        bool neu = false;
        for (int i = 0; i < _mimikFormen.Length; i++)
        {
            float w = _mimikFormen[i] < 0 ? 0 : _mimikHaut.GetBlendShapeValue(_mimikFormen[i]);
            neu |= w != _mimikWerte[i];
            _mimikWerte[i] = w;
        }
        if (!neu) return;
        _mimik.Rechnen(_mimikWerte);
        MemoryMarshal.AsBytes(_mimik.Wege.AsSpan()).CopyTo(_mimikBytes);
        using var bild = Image.CreateFromData(512, _mimikHoehe, false, Image.Format.Rgbaf, _mimikBytes);
        _mimikTextur!.Update(bild);
        var k = _mimik.Kinnweg;
        foreach (var (teil, ort) in _ruheAmKinn) teil.Position = ort + new Vector3(k.X, k.Y, k.Z);
    }

    /// <summary>Nur Prüfläufe: Kosten eines Bilds mit bewegter und mit stehender Mimik.</summary>
    internal string MimikMessen()
    {
        if (_mimik is null) return "keine Mimik";
        double Lauf(bool bewegt)
        {
            var uhr = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 200; i++)
            {
                if (bewegt) _mimikWerte[0] += 1;
                MimikFolgen();
            }
            return uhr.Elapsed.TotalMilliseconds / 200;
        }
        return $"{_mimik.Kinnpaar} Strähnen, {_mimik.Formen.Length} Formen, bewegt {Lauf(true):0.000} ms, still {Lauf(false):0.000} ms, Anlegen {_mimikAnlegen:0} ms";
    }

    private bool RuheBauen(string kopf, string id, Color farbe, MeshInstance3D? haut)
    {
        var halter = new Node3D { Name = "BartRuhe" };
        AddChild(halter);
        _baustein = halter;
        var quelle = BartHaut.Quelle(kopf, id);
        var von = Haut(quelle);
        var nach = kopf == quelle ? von : Haut(kopf);
        if (id is "bartzopf" or "gabelbart")
        {
            // Leder, Ringe und der Kern unter den Zopfsträhnen; die Strähnen selbst stehen in Teile().
            var zopf = GD.Load<PackedScene>(BasisPfad + $"baerte/vorschau/{id}_zopf.glb").Instantiate<Node3D>();
            var d = Versatz(new V(0, -.065f, .105f), von, nach);
            zopf.Position = new Vector3(d.X, d.Y, d.Z);
            halter.AddChild(zopf);
            _ruheAmKinn.Add((zopf, zopf.Position));
            _ruheKern = new StandardMaterial3D { Roughness = .95f, MetallicSpecular = 0 };
            foreach (var teil in zopf.FindChildren("kern*", "MeshInstance3D", true, false).OfType<MeshInstance3D>()) teil.MaterialOverride = _ruheKern;
            foreach (var (name, windungen) in new[] { ("leder*", 3f), ("endband*", 2f) })
            {
                var leder = new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/shader/haar_zopf_leder.gdshader") };
                leder.SetShaderParameter("windungen", windungen);
                foreach (var teil in zopf.FindChildren(name, "MeshInstance3D", true, false).OfType<MeshInstance3D>()) teil.MaterialOverride = leder;
            }
            // Ring wie in der Werkstatt: halb Metall und ein wenig selbst leuchtend, sonst spiegelt er nur den dunklen Raum
            var runen = GD.Load<Texture2D>(BasisPfad + "baerte/z_m1/zopf_mischform_ring_albedo.png");
            var gold = new StandardMaterial3D
            {
                AlbedoColor = new Color(1, .9f, .75f), AlbedoTexture = runen, Metallic = .65f, Roughness = .5f, Uv1Scale = new Vector3(2, .22f, 1), Uv1Offset = new Vector3(0, .14f, 0),
                EmissionEnabled = true, Emission = new Color(.55f, .38f, .12f), EmissionEnergyMultiplier = .1f, EmissionTexture = runen
            };
            foreach (var teil in zopf.FindChildren("ring*", "MeshInstance3D", true, false).OfType<MeshInstance3D>()) teil.MaterialOverride = gold;
        }
        var amKinn = Versatz(new V(0, -.065f, .105f), von, nach); // Zöpfe wandern als Ganzes mit Leder und Ringen
        var schattierer = GD.Load<Shader>("res://assets/shader/haar_band.gdshader");
        var straehnen = new List<(V, V)>();
        float unten = 0;
        int teilNr = 0;
        foreach (var (roh, schritt, zusatz) in Teile(kopf, id))
        {
            bool zopfteil = teilNr++ >= 6 && !zusatz && id is ("bartzopf" or "gabelbart"); // frei hängende Flechten
            var v = roh;
            if (BartDichte.Betrifft(id) && !zopfteil && !zusatz && teilNr != 7)
            {
                BartDichte.LippeFrei(v, schritt);
                v = BartDichte.Verdichten(v, schritt, 6);
                BartDichte.WangeAuslaufen(v, schritt);
            }
            bool kraus = id == "mensch_vollbart" && !ProbeOhneBueschel;
            if (kraus) BartDichte.Bueschel(v, schritt);
            int n = v.Length / schritt;
            var punkte = new P[n * 32];
            for (int i = 0; i < n; i++)
            {
                int start = i * schritt;
                var delta = zopfteil ? amKinn : Versatz(v[start], von, nach);
                for (int j = 0; j < 32; j++)
                {
                    float t = j * (schritt - 1) / 31f;
                    int a = Math.Min((int)t, schritt - 2);
                    var ort = V.Lerp(v[start + a], v[start + a + 1], t - a) + delta;
                    unten = Math.Min(unten, ort.Y);
                    punkte[32 * i + j] = new P(ort, 1);
                }
                static V Ort(P p) => new(p.X, p.Y, p.Z);
                if (!zopfteil) straehnen.Add((Ort(punkte[32 * i]), Ort(punkte[32 * i + 31])));
            }
            int glieder = kraus ? 18 : 12;
            if (Kleinbild && !ProbeVolleGlieder) glieder /= 2;
            var netz = HaarStreifen.Bauen(punkte, new HaarStreifen.Plan(1, glieder, 1), n, false);
            var stoff = new ShaderMaterial { Shader = schattierer };
            stoff.SetShaderParameter("fiber_radius", kraus ? .00125f : zusatz || id == "schnurrbart" ? .0005f : .00072f);
            if (zusatz || id == "schnurrbart") stoff.SetShaderParameter("einzelton", .32f);
            stoff.SetShaderParameter("bart", true);
            if (zopfteil) stoff.SetShaderParameter("mimik_fest", true);
            else stoff.SetShaderParameter("mimik_ab", straehnen.Count - n);
            if (BartDichte.Betrifft(id) && !zusatz && teilNr is (4 or 5 or 7)) stoff.SetShaderParameter("wange", true);
            _ruheMaterialien.Add(stoff);
            halter.AddChild(new MeshInstance3D { Mesh = HaarBartPhysik.Zeichnen(netz, new HaarLicht(punkte, [])), MaterialOverride = stoff });
        }
        if (id == "zwerg_vollbart_41d")
        {
            var zopf = GD.Load<PackedScene>(BasisPfad + "baerte/z_m1/zopf_mischform.glb").Instantiate<Node3D>();
            var d = Versatz(new V(0, -.065f, .105f), von, nach);
            zopf.Position += new Vector3(d.X, d.Y, d.Z);
            halter.AddChild(zopf);
            _ruheAmKinn.Add((zopf, zopf.Position));
            foreach (var teil in zopf.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
            for (int i = 0; i < teil.Mesh.GetSurfaceCount(); i++)
            {
                if (teil.Mesh.SurfaceGetMaterial(i) is not StandardMaterial3D alt) continue;
                if (!alt.ResourceName.Contains("Zopf"))
                {
                    var gold = (StandardMaterial3D)alt.Duplicate(); // reines Metall spiegelt nur den dunklen Raum
                    (gold.Metallic, gold.EmissionEnabled, gold.Emission, gold.EmissionEnergyMultiplier) = (.65f, true, new Color(.55f, .38f, .12f), .1f);
                    teil.SetSurfaceOverrideMaterial(i, gold);
                    continue;
                }
                var stoff = new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/shader/haar_zopf.gdshader") };
                stoff.SetShaderParameter("haar_atlas", alt.AlbedoTexture);
                stoff.SetShaderParameter("schere", alt.AlphaScissorThreshold);
                stoff.SetShaderParameter("k_diffuse", .74f);
                stoff.SetShaderParameter("falten", .8f);
                teil.SetSurfaceOverrideMaterial(i, stoff);
                _ruheZoepfe.Add(teil);
            }
            unten = -.237f;
        }
        MimikAnlegen(kopf, haut, straehnen);
        Unterkante = unten;
        Kennung = id;
        FarbeSetzen(farbe);
        return true;
    }
}
