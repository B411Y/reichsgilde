namespace Reichsgilde;

// ═════════════════════════════════════════════════════════════════════════════
//  Bildsicht (reine Rechnung ohne Godot – BildsichtTests übersetzt die Datei mit)
//
//  1. Liegt ein Punkt im Bild? Die Stadtfiguren (Stadtansicht.Figuren.cs, ImBild) werden nur gezeichnet bzw. bewegt, wenn sie im Sichtkasten der
//     Spielkamera liegen. Die freie Kamera (Prüfhilfe, --freiekamera=1) ist perspektivisch und blickt oft ganz anders als der Kasten der
//     nachgezogenen Spielkamera (der Blickpunkt steht bei flachem Blick 60 m voraus): Figuren dicht vor der freien Kamera lagen außerhalb des Kastens
//     und verschwanden, in der VAT-Stufe wie im Skelett. Darum zählt ein Punkt als im Bild, wenn er im Kasten der Spielkamera ODER im Sichtkegel der
//     freien Kamera liegt (nie weniger als vorher).
//  2. Ist eine Sichtlinie frei? Die Prüfhilfe sucht Plätze, an denen Beine und Füße in jeder Kameraansicht frei sind: Gebäude und Dächer,
//     Zäune, Pfosten, Bäume (ab 35 cm Höhe) dürfen weder auf der Linie noch seitlich daneben stehen.
// ═════════════════════════════════════════════════════════════════════════════

/// <summary>Eine Sichtebene wie Godots <c>Plane</c>: Abstand = n·p − d, außen positiv.</summary>
internal readonly record struct Sichtebene(float Nx, float Ny, float Nz, float D)
{
    internal float Abstand(float x, float y, float z) => Nx * x + Ny * y + Nz * z - D;
}

/// <summary>Ein Hindernis der Prüfhilfe: Kiste (Mitte, zwei Einheitsachsen, halbe Maße) oder Kreis, mit Höhenbereich in Weltmetern.</summary>
internal readonly record struct SichtHindernis(float Mx, float Mz, float Ax, float Az, float Bx, float Bz, float Hx, float Hz, float Unten, float Oben, bool Rund = false);

internal static class Bildsicht
{
    /// <summary>Liegt der Punkt in allen Ebenen (mit <paramref name="rand"/> Metern Zugabe)? Leere Liste: nein.</summary>
    internal static bool Innen(ReadOnlySpan<Sichtebene> ebenen, float x, float y, float z, float rand)
    {
        if (ebenen.Length == 0) return false;
        foreach (var e in ebenen)
            if (e.Abstand(x, y, z) > rand) return false;
        return true;
    }

    /// <summary>Im Bild, wenn im Kasten der Spielkamera oder (nur bei aktiver freier Kamera) im Kegel der freien Kamera.</summary>
    internal static bool ImBild(ReadOnlySpan<Sichtebene> spielkamera, ReadOnlySpan<Sichtebene> freieKamera, float x, float y, float z, float rand) =>
        Innen(spielkamera, x, y, z, rand) || Innen(freieKamera, x, y, z, rand);

    /// <summary>Stört ein Hindernis an diesem Punkt (x, y, z), wenn rundherum <paramref name="seitlich"/> Meter Platz bleiben sollen?</summary>
    internal static bool Stoert(in SichtHindernis h, float x, float y, float z, float seitlich)
    {
        if (h.Oben - h.Unten < 0.35f) return false; // Beete, Pfützen, Steinchen verdecken nichts
        if (y > h.Oben + 0.05f || y < h.Unten - 0.05f) return false;
        var (dx, dz) = (x - h.Mx, z - h.Mz);
        if (h.Rund) return MathF.Sqrt(dx * dx + dz * dz) <= h.Hx + seitlich;
        var (lx, lz) = (MathF.Abs(dx * h.Ax + dz * h.Az) - h.Hx, MathF.Abs(dx * h.Bx + dz * h.Bz) - h.Hz);
        return lx <= seitlich && lz <= seitlich;
    }

    /// <summary>
    /// Ist die gerade Sichtlinie von <paramref name="von"/> nach <paramref name="nach"/> frei? Geprüft wird alle 0,25 m; die ersten
    /// <paramref name="ohneAnfang"/> Meter zählen nicht (dort steht die Kamera selbst). Gibt das erste störende Hindernis (Nummer in der Liste) zurück, sonst −1.
    /// </summary>
    internal static int ErstesHindernis(ReadOnlySpan<SichtHindernis> hindernisse, (float X, float Y, float Z) von, (float X, float Y, float Z) nach, float seitlich, float ohneAnfang = 0f)
    {
        var (dx, dy, dz) = (nach.X - von.X, nach.Y - von.Y, nach.Z - von.Z);
        var laenge = MathF.Sqrt(dx * dx + dy * dy + dz * dz);
        var schritte = Math.Max(1, (int)MathF.Ceiling(laenge / 0.25f));
        for (var s = 0; s <= schritte; s++)
        {
            var t = (float)s / schritte;
            if (t * laenge < ohneAnfang) continue;
            var (x, y, z) = (von.X + dx * t, von.Y + dy * t, von.Z + dz * t);
            for (var i = 0; i < hindernisse.Length; i++)
                if (Stoert(hindernisse[i], x, y, z, seitlich)) return i;
        }
        return -1;
    }
}
