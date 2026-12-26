using System.Security.Cryptography;
using System.Text;
using Godot;

namespace Reichsgilde;

/// <summary>
/// Fertige Oberteile je Körper (<c>game/daten/oberteil_&lt;Körper&gt;.res</c>) und dazu das Kopfnetz mit angepasster Halsbindung
/// (<c>hals_&lt;Körper&gt;.res</c>). Sie sparen beim ersten Auftritt Glättung, Teilung, Bindung und die fünf Achselformen.
/// Körper mit Kleiderdatei haben keine, ihre Kleidung läge sonst doppelt im Spiel. Eine Kennung aus Körpernetz, Maßen und <see cref="KleiderKragenplan.Fassung"/> verwirft veraltete Dateien, dann baut KleiderNetz wie ohne Vorrat.
/// Neu schreiben: tools/modelle/g1_kragendatei.py.
/// </summary>
internal static class KleiderVorrat
{
    private static readonly HashSet<string> Gemeldet = [];

    private static string Pfad(string ordner, string art, string koerper) => $"{ordner}/{art}_{koerper}.res";

    private static string Kennung(ArrayMesh rumpf, ArrayMesh kopf, Kleidmass mass, Vector3[] ruhe)
    {
        // Die Bundellipse hängt am Skelett, auf 1/100 mm gerundet
        var bund = string.Join(' ', new[] { ruhe[0], ruhe[8], ruhe[16] }.SelectMany(p => new[] { p.X, p.Y, p.Z }).Select(x => Mathf.RoundToInt(x * 1e5f)));
        string text = KleiderKragenplan.Fassung + bund + KleiderKragen.Netzsumme(rumpf, kopf, mass).Summe + System.Text.Json.JsonSerializer.Serialize(mass);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    }

    internal static (ArrayMesh Oberteil, ArrayMesh Kopf)? Laden(ArrayMesh rumpf, ArrayMesh kopf, Kleidmass mass, Vector3[] ruhe)
    {
        string kennung = Kennung(rumpf, kopf, mass, ruhe);
        ArrayMesh? Lesen(string art)
        {
            string pfad = Pfad("res://daten", art, mass.Koerper);
            // Je Aufruf eine eigene Fassung, denn die Stoffe werden danach gesetzt
            var netz = ResourceLoader.Exists(pfad) ? ResourceLoader.Load<ArrayMesh>(pfad, cacheMode: ResourceLoader.CacheMode.Ignore) : null;
            return netz != null && netz.HasMeta("kennung") && netz.GetMeta("kennung").AsString() == kennung ? netz : null;
        }
        if (Lesen("oberteil") is { } oberteil && Lesen("hals") is { } hals) return (oberteil, hals);
        if (Gemeldet.Add(mass.Koerper))
            GD.PushWarning($"[Stadtgewand] Fertiges Oberteil für {mass.Koerper} fehlt oder passt nicht, es wird neu gebaut. Abhilfe: tools/modelle/g1_kragendatei.py");
        return null;
    }

    /// <summary>Speichert beide Netze ohne Stoffe. Nur für die Kleiderprobe.</summary>
    internal static void Schreiben(string ordner, ArrayMesh rumpf, ArrayMesh kopf, ArrayMesh oberteil, ArrayMesh hals, Kleidmass mass, Vector3[] ruhe)
    {
        string kennung = Kennung(rumpf, kopf, mass, ruhe);
        foreach (var (art, netz) in new[] { ("oberteil", oberteil), ("hals", hals) })
        {
            for (int i = 0; i < netz.GetSurfaceCount(); i++) netz.SurfaceSetMaterial(i, null);
            netz.SetMeta("kennung", kennung);
            if (ResourceSaver.Save(netz, Pfad(ordner, art, mass.Koerper), ResourceSaver.SaverFlags.Compress) is var fehler && fehler != Error.Ok)
                throw new System.IO.IOException($"{art} {mass.Koerper}: {fehler}");
        }
    }
}
