using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Reichsgilde;

/// <summary>
/// Die „Verstärkte Eichentür“ (<see cref="Eichentuer"/>) an der Stelle der alten Eisentür: Raum aller zehn Gewerke und Außenansicht des Schmieds –
/// Teil der <c>partial class Stadtansicht</c>. Netz und Stoffe der Datei werden einmal geladen und von allen Türen geteilt; je Tür entsteht nur ein
/// <see cref="MeshInstance3D"/> mit Lage, Drehung und Streckung.
/// </summary>
public partial class Stadtansicht
{
    /// <summary>Die Netze der Datei, je Knotenname (<c>Klein_Nah</c>), einmal aus der geladenen Szene gelesen.</summary>
    private static Dictionary<string, Mesh>? _eichentuerNetze;

    /// <summary>Das Schmied-Türstock-Netz ohne Blatt (nur die Zarge) und die Hülle des Blatts, je Netz der Holztür einmal gebildet.</summary>
    private static readonly Dictionary<Mesh, (ArrayMesh Zarge, Aabb Blatt)> _schmiedZargen = new();

    private Dictionary<string, Mesh>? EichentuerNetze()
    {
        if (_eichentuerNetze is { } vorhanden) return vorhanden;
        if (Modell(Eichentuer.Datei) is not { } szene) return null;
        var wurzel = szene.Instantiate<Node3D>();
        var netze = new Dictionary<string, Mesh>();
        foreach (var teil in wurzel.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
            if (teil.Mesh is { } netz) netze[teil.Name.ToString()] = netz;
        wurzel.Free();
        return _eichentuerNetze = netze;
    }

    /// <summary>
    /// Stellt die Eichentür in das Modell <paramref name="wurzel"/> (Raum oder Außenansicht): an den Knoten <c>Einrichtung_Eisentuer</c> (das alte Netz fällt weg),
    /// beim Schmied an das Türblatt in der Zarge (die Zarge bleibt stehen; Stufe 1 bekommt dafür den Knoten, den das Modell nicht hat). Ohne Tür im Modell,
    /// ohne passende Größe oder ohne Datei bleibt alles wie es ist. Mit <paramref name="aussen"/> hängt auch die Fernfassung dran (Schalter über <c>_schmiedDetails</c>).
    /// Muss vor dem Durchlauf über die Knoten des Modells laufen, damit der Knoten wie jede Einrichtung angelegt wird.
    /// </summary>
    private void EichentuerEinsetzen(Node3D wurzel, bool aussen)
    {
        var holz = wurzel.FindChild("Holztuer", true, false) as MeshInstance3D;
        var eisen = wurzel.FindChild("Einrichtung_Eisentuer", true, false) as MeshInstance3D;
        if (holz is null && eisen is null) return;
        if (EichentuerNetze() is not { } netze) return;

        // Schmied (Neubau): Die Holztür hat eine Zarge (Material „Schmied_Honig“) und ein Blatt; nur das Blatt wechselt.
        (ArrayMesh Zarge, Aabb Blatt)? stock = holz?.Mesh is { } holzNetz ? SchmiedZarge(holzNetz) : null;
        Aabb ziel;
        if (stock is { } s) ziel = s.Blatt;
        else if (eisen?.Mesh is null) return;
        else if (holz?.Mesh is not null) ziel = holz.GetAabb(); // die Holztür bedeckt die Öffnung samt Rand: das Maß der neuen Tür
        else { var k = eisen.GetAabb(); ziel = new Aabb(k.Position - new Vector3(0.015f, 0, 0), k.Size + new Vector3(0.03f, 0.02f, 0)); }
        if (Eichentuer.Waehlen(ziel.Size.X, ziel.Size.Y, stock is not null) is not { } wahl) return;

        var boden = stock is not null ? ziel.Position.Y : eisen!.GetAabb().Position.Y; // die Tür steht auf dem Boden der alten Tür
        if (stock is { } schmied)
        {
            if (eisen is null) // Stufe 1 hat keinen Knoten für die Eisentür: er entsteht neben der Holztür (unsichtbar bis zum Kauf)
            {
                eisen = new MeshInstance3D { Name = "Einrichtung_Eisentuer", Visible = false };
                holz!.GetParent().AddChild(eisen);
                holz.GetParent().MoveChild(eisen, holz.GetIndex() + 1);
            }
            eisen.Mesh = schmied.Zarge;
        }
        else eisen!.Mesh = null; // das alte Netz weicht; Knoten, Name, Klickfläche und Sichtbarkeit bleiben (das Maß ist oben gelesen)
        var raum = RaumVon(eisen);
        var raumMitte = raum is not null && LokalerUmriss(raum) is { } raumBox ? raumBox.GetCenter().Z : ziel.GetCenter().Z;
        var lage = new Vector3(ziel.GetCenter().X, boden, ziel.GetCenter().Z);
        var drehung = Eichentuer.Drehung(lage.Z, raumMitte);

        void Anbringen(string knoten, bool nah)
        {
            if (!netze.TryGetValue(knoten, out var netz)) return;
            var tuer = new MeshInstance3D
            {
                Name = nah ? "Eichentuer" : "Eichentuer_Fern",
                Mesh = netz,
                Position = lage,
                Rotation = new Vector3(0, drehung, 0),
                Scale = new Vector3(wahl.SkalaBreite, wahl.SkalaHoehe, 1f),
            };
            eisen.AddChild(tuer);
            if (!aussen) return;
            tuer.Visible = nah == _zeilenDachNah;
            _schmiedDetails.Add((tuer, nah));
        }
        Anbringen(Eichentuer.Nah(wahl.Groesse), true);
        if (aussen) Anbringen(Eichentuer.Fern(wahl.Groesse), false);
    }

    /// <summary>Der nächste Vorfahr mit dem Namen „Raum_…“ (der Raum, in dessen Wand die Tür steht).</summary>
    private static Node3D? RaumVon(Node knoten)
    {
        for (var k = knoten.GetParent(); k is not null; k = k.GetParent())
            if (k is Node3D n && k.Name.ToString().StartsWith("Raum_")) return n;
        return null;
    }

    /// <summary>
    /// Die Zarge einer Schmiede-Holztür (alle Flächen außer Blatt und Bändern) als eigenes Netz und die Hülle des Blatts; null, wenn das Netz kein Blatt hat
    /// (andere Gewerke). Je Netz einmal gebildet und danach geteilt.
    /// </summary>
    private static (ArrayMesh Zarge, Aabb Blatt)? SchmiedZarge(Mesh quelle)
    {
        if (_schmiedZargen.TryGetValue(quelle, out var bekannt)) return bekannt;
        var hatBlatt = false;
        for (var i = 0; i < quelle.GetSurfaceCount(); i++) hatBlatt |= quelle.SurfaceGetMaterial(i)?.ResourceName == "Schmied_Torholz";
        if (!hatBlatt) return null; // die Holztür der anderen Gewerke: ein Stück, kein Türstock
        var zarge = new ArrayMesh();
        Aabb? blatt = null;
        for (var i = 0; i < quelle.GetSurfaceCount(); i++)
        {
            var stoff = quelle.SurfaceGetMaterial(i);
            var name = stoff?.ResourceName ?? "";
            var daten = quelle.SurfaceGetArrays(i);
            if (!Eichentuer.IstBlatt(name))
            {
                zarge.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, daten);
                zarge.SurfaceSetMaterial(zarge.GetSurfaceCount() - 1, stoff);
                continue;
            }
            if (name != "Schmied_Torholz") continue; // die Bänder ragen nur in der Tiefe heraus; Breite und Höhe gibt das Holzblatt
            var punkte = daten[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            if (punkte.Length == 0) continue;
            var kasten = new Aabb(punkte[0], Vector3.Zero);
            foreach (var p in punkte) kasten = kasten.Expand(p);
            blatt = blatt is { } b ? b.Merge(kasten) : kasten;
        }
        if (blatt is not { } hulle) return null;
        var ergebnis = (zarge, hulle);
        _schmiedZargen[quelle] = ergebnis;
        return ergebnis;
    }
}
