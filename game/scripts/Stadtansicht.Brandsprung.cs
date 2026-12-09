using Godot;
using Reichsgilde.Core.Gefahren;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Das Übergreifen des Feuers aufs Nachbarhaus, angekündigt (Teil der <c>partial class Stadtansicht</c>; Nutzerwunsch 09.12.2026: „bevor ein
/// Nachbarhaus anfängt zu brennen, kommt so eine Flamme rüber von dem Haus, wo es brennt, die den dann ansteckt“). Der Kern würfelt den Sprung schon
/// beim Einschlag und hält ihn bereit (<see cref="Blitzwesen.Anstehend"/>, Zeitpunkt in Spielminuten); die Darstellung liest ihn nur und zeigt
/// <see cref="Flammenzunge.Vorlauf"/> Spielminuten vorher eine <see cref="Flammenzunge"/> vom brennenden Haus zur Traufe des Nachbarn, die dort klein
/// ansetzt und wächst. Zur Sprungminute fängt das Nachbarhaus im Kern Feuer (sein Gebäudebrand beginnt wie jeder andere), die Flamme an der Traufe
/// klingt danach in <see cref="Flammenzunge.Nachlauf"/> Minuten aus. Der Kern ändert sich nicht.
/// Die Orte stammen aus den Umrissen der Modelle (falls vorhanden), sonst aus dem Rahmen des Kerns (<see cref="Blitzziel"/>: Mitte, halbe Maße, Höhe).
/// </summary>
public partial class Stadtansicht
{
    private readonly Dictionary<Blitzeinschlag, Flammenzunge> _zungen = new(ReferenceEqualityComparer.Instance);

    /// <summary>Jedes Bild (aus <see cref="BlitzbrandAktualisieren"/>): Zungen für bevorstehende Sprünge anlegen, nachführen und entfernen.</summary>
    private void BrandspruengeAktualisieren(Stadtwirtschaft w, long jetzt, double bruchteil)
    {
        var minute = jetzt + (float)bruchteil;
        foreach (var j in w.Blitz.Anstehend)
        {
            if (_zungen.ContainsKey(j) || minute < j.Minute - Flammenzunge.Vorlauf) continue;
            if (ZungeBauen(j, w) is { } neu) _zungen[j] = neu;
        }
        if (_zungen.Count == 0) return;
        List<Blitzeinschlag>? weg = null;
        foreach (var (j, zunge) in _zungen)
        {
            var vorlauf = (minute - (j.Minute - Flammenzunge.Vorlauf)) / Flammenzunge.Vorlauf;
            var nachlauf = (minute - j.Minute) / Flammenzunge.Nachlauf;
            // Ist der Sprung im Kern nie geschehen (das Ziel brannte schon, wurde verkauft, abgerissen), verschwindet die Zunge, sobald seine Minute vorbei ist
            var zuendet = w.Blitz.Anstehend.Contains(j) || w.Blitz.Einschlaege.Contains(j);
            if (!IsInstanceValid(zunge) || nachlauf >= 1f || (minute >= j.Minute && !zuendet))
            {
                (weg ??= new()).Add(j);
                continue;
            }
            zunge.Setzen(vorlauf, nachlauf);
            if (OS.GetEnvironment("RG_ZUNGE") == "1" && Engine.GetProcessFrames() % 6 == 0)
                GD.Print($"[zunge] {j.Von} -> {j.Ziel.Name}: vorlauf {vorlauf:0.00}, nachlauf {nachlauf:0.00}, sichtbar {zunge.IsVisibleInTree()}, Lage {zunge.GlobalPosition}, Ebene {Feuer.Ebene}, Kamera {GetViewport().GetCamera3D()?.GlobalPosition}, Bild von {GetViewport().GetCamera3D()?.UnprojectPosition(zunge.Von)} nach {GetViewport().GetCamera3D()?.UnprojectPosition(zunge.Nach)} Bogen {GetViewport().GetCamera3D()?.UnprojectPosition(zunge.Bogenmitte)} Fenster {GetViewport().GetVisibleRect().Size}; {zunge.Zustand()}");
        }
        if (weg is null) return;
        foreach (var j in weg)
        {
            if (_zungen.Remove(j, out var z) && IsInstanceValid(z)) z.QueueFree();
        }
    }

    /// <summary>Baut die Zunge für einen bevorstehenden Sprung; null, wenn das brennende Haus (noch) nicht zu finden ist.</summary>
    private Flammenzunge? ZungeBauen(Blitzeinschlag sprung, Stadtwirtschaft w)
    {
        // Das brennende Haus: das jüngste Feuer mit diesem Namen, das nicht selbst übergesprungen ist (übergesprungene Feuer springen nicht weiter)
        var quelle = w.Blitz.Einschlaege.LastOrDefault(e => !e.IstUebersprung && e.Ziel.Name == sprung.Von && e.Minute <= sprung.Minute);
        if (quelle is null) return null;
        var (quellModell, zielModell) = (ModellBei((float)quelle.Ziel.X, (float)quelle.Ziel.Z), ModellBei((float)sprung.Ziel.X, (float)sprung.Ziel.Z));
        var (qMitte, qHalb, qBoden, qHoehe) = Rahmen(quelle.Ziel, quellModell);
        var (zMitte, zHalb, zBoden, zHoehe) = Rahmen(sprung.Ziel, zielModell);
        var richtung = new Vector3(zMitte.X - qMitte.X, 0f, zMitte.Z - qMitte.Z);
        if (richtung.LengthSquared() < 0.01f) return null;
        richtung = richtung.Normalized();
        // Ansatz: am Dach des brennenden Hauses, an der Seite zum Nachbarn (knapp innen, damit die Zunge aus dem Dach schlägt); Ziel: Traufe des Nachbarn, an der Seite zum Brandherd
        var von = KantePunkt(qMitte, qHalb, richtung, qBoden + qHoehe * 0.8f, 0.4f);
        var nach = KantePunkt(zMitte, zHalb, -richtung, zBoden + zHoehe * 0.62f, -0.15f);
        var saat = (sprung.Ziel.Kennung + sprung.Von).Aggregate(17, (h, c) => h * 31 + c);
        var zunge = Flammenzunge.Neu(ToGlobal(von), ToGlobal(nach), saat);
        AddChild(zunge);
        GD.Print($"[feuer] Funkenflug angekündigt: {sprung.Von} -> {sprung.Ziel.Name} um Spielminute {sprung.Minute} (Zunge {von:0.#} -> {nach:0.#})");
        return zunge;
    }

    /// <summary>Mitte (Stadtkoordinaten, XZ), halbe Maße, Boden und Höhe eines Ziels: aus dem Umriss des Modells, sonst aus dem Rahmen des Kerns.</summary>
    private (Vector3 Mitte, Vector2 Halb, float Boden, float Hoehe) Rahmen(Blitzziel ziel, ModellInstanz? modell)
    {
        if (modell is not null && IsInstanceValid(modell.Wurzel))
        {
            var (min, max) = WeltUmriss(modell.Wurzel);
            if (min.X <= max.X) return ((min + max) * 0.5f, new Vector2(max.X - min.X, max.Z - min.Z) * 0.5f, min.Y, Mathf.Max(max.Y - min.Y, 3f));
        }
        var (x, z) = ((float)ziel.X, (float)ziel.Z);
        return (new Vector3(x, 0f, z), new Vector2((float)Math.Max(ziel.HalbX, 1.5), (float)Math.Max(ziel.HalbZ, 1.5)), BodenHoehe(x, z), (float)Math.Max(ziel.Hoehe, 4));
    }

    /// <summary>Der Punkt, wo ein Strahl aus der Mitte in <paramref name="richtung"/> (XZ, Länge 1) den Rahmen verlässt, um <paramref name="einwaerts"/> Meter nach innen versetzt, auf Höhe <paramref name="y"/>.</summary>
    private static Vector3 KantePunkt(Vector3 mitte, Vector2 halb, Vector3 richtung, float y, float einwaerts)
    {
        var tx = Mathf.Abs(richtung.X) > 1e-4f ? halb.X / Mathf.Abs(richtung.X) : float.MaxValue;
        var tz = Mathf.Abs(richtung.Z) > 1e-4f ? halb.Y / Mathf.Abs(richtung.Z) : float.MaxValue;
        var t = Mathf.Max(Mathf.Min(tx, tz) - einwaerts, 0f);
        return new Vector3(mitte.X + richtung.X * t, y, mitte.Z + richtung.Z * t);
    }
}
