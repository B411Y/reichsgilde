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
    private static readonly Dictionary<string, Dictionary<string, Mesh>> _eichentuerNetze = new();

    /// <summary>Das Haustor-Netz des Schmieds (<c>Haustuer</c>) getrennt in Mauer (bleibt) und altes Torblatt, dazu die Hülle des Blatts und die alten Flächennummern der Mauer, je Netz einmal gebildet.</summary>
    private static readonly Dictionary<Mesh, (ArrayMesh Mauer, ArrayMesh Blatt, Aabb Huelle, int[] MauerFlaechen)> _schmiedTore = new();

    /// <summary>Das Schmied-Türstock-Netz ohne Blatt (nur die Zarge) und die Hülle des Blatts, je Netz der Holztür einmal gebildet.</summary>
    private static readonly Dictionary<Mesh, (ArrayMesh Zarge, Aabb Blatt)> _schmiedZargen = new();

    /// <summary>Das Sammelteil „Nahdetails“ ohne die Kleinteile des alten Türblatts und diese Kleinteile für sich, je Netz einmal getrennt.</summary>
    private static readonly Dictionary<(Mesh, Aabb), (ArrayMesh Haus, ArrayMesh Blatt)> _schmiedBlattDetails = new();

    private Dictionary<string, Mesh>? EichentuerNetze(string datei = Eichentuer.Datei)
    {
        if (_eichentuerNetze.TryGetValue(datei, out var vorhanden)) return vorhanden;
        if (Modell(datei) is not { } szene) return null;
        var wurzel = szene.Instantiate<Node3D>();
        var netze = new Dictionary<string, Mesh>();
        foreach (var teil in wurzel.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
            if (teil.Mesh is { } netz) netze[teil.Name.ToString()] = netz;
        wurzel.Free();
        return _eichentuerNetze[datei] = netze;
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
            BlattDetailsAnhaengen(wurzel, holz!, schmied.Blatt, aussen, "Holztuer_Details");
            BogentorEinsetzen(wurzel, holz!, eisen, aussen);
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

    /// <summary>
    /// Fugen und Messingnägel des alten Blatts stecken beim Schmied im Sammelteil „Nahdetails“, das immer steht. Hier hängen sie an die Holztür um und
    /// verschwinden mit ihr, sobald die Eichentür gekauft ist. Die Flächen und ihre Reihenfolge bleiben, nur diese Dreiecke fehlen im Sammelteil.
    /// Dieselbe Trennung gilt für das große Tor (zweiter Aufruf mit der Hülle des Torblatts, auf dem schon verkleinerten Sammelteil); die Kleinteile hängen als Kind
    /// <paramref name="name"/> an <paramref name="eltern"/> (die Holztür).
    /// </summary>
    private void BlattDetailsAnhaengen(Node3D wurzel, Node3D eltern, Aabb blatt, bool aussen, string name)
    {
        if (wurzel.FindChild("Nahdetails", true, false) is not MeshInstance3D { Mesh: { } quelle } sammel) return;
        if (!_schmiedBlattDetails.TryGetValue((quelle, blatt), out var geteilt))
        {
            geteilt = (new ArrayMesh(), new ArrayMesh());
            var (min, max) = ((blatt.Position.X, blatt.Position.Y, blatt.Position.Z), (blatt.End.X, blatt.End.Y, blatt.End.Z));
            for (var i = 0; i < quelle.GetSurfaceCount(); i++)
            {
                var daten = quelle.SurfaceGetArrays(i);
                var punkte = daten[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                var ecken = daten[(int)Mesh.ArrayType.Index].AsInt32Array();
                var rest = new List<int>(ecken.Length);
                var tuer = new List<int>();
                bool Am(int ecke) => Eichentuer.AmBlatt((punkte[ecke].X, punkte[ecke].Y, punkte[ecke].Z), min, max);
                for (var e = 0; e + 2 < ecken.Length; e += 3)
                    (Am(ecken[e]) && Am(ecken[e + 1]) && Am(ecken[e + 2]) ? tuer : rest).AddRange(new[] { ecken[e], ecken[e + 1], ecken[e + 2] });
                foreach (var (netz, auswahl) in new[] { (geteilt.Haus, rest), (geteilt.Blatt, tuer) })
                {
                    if (auswahl.Count == 0) continue;
                    daten[(int)Mesh.ArrayType.Index] = auswahl.ToArray();
                    netz.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, daten);
                    netz.SurfaceSetMaterial(netz.GetSurfaceCount() - 1, quelle.SurfaceGetMaterial(i));
                }
            }
            _schmiedBlattDetails[(quelle, blatt)] = geteilt;
        }
        if (geteilt.Blatt.GetSurfaceCount() == 0 || geteilt.Haus.GetSurfaceCount() != quelle.GetSurfaceCount()) return;
        var stoffe = Enumerable.Range(0, quelle.GetSurfaceCount()).Select(i => sammel.GetSurfaceOverrideMaterial(i)).ToArray(); // der Netzwechsel leert sie
        sammel.Mesh = geteilt.Haus;
        for (var i = 0; i < stoffe.Length; i++) sammel.SetSurfaceOverrideMaterial(i, stoffe[i]);
        var details = new MeshInstance3D { Name = name, Mesh = geteilt.Blatt, Transform = eltern.Transform.AffineInverse() * sammel.Transform };
        eltern.AddChild(details);
        if (!aussen) return;
        details.Visible = _zeilenDachNah;
        _schmiedDetails.Add((details, true));
    }

    /// <summary>
    /// Das große Bogentor des Schmieds (Knoten <c>Haustuer</c> in der Straßenwand, alle drei Stufen) bekommt mit der Eichentür ebenfalls die beschlagene Fassung:
    /// Mauer und Bogen (Sandstein, Mörtel) bleiben stehen, das alte Torblatt (Torholz, Eiche, Eisen, Messing) samt seinen Nägeln aus dem Sammelteil hängt als
    /// Kind an die Holztür und geht mit ihr, das neue Tor (<see cref="Eichentuer.TorKnoten"/>, außen mit <c>_Fern</c>) hängt an die Eisentür und kommt mit ihr.
    /// Die Schauseite mit den Bändern zeigt nach +Z, zur Straße. Passt das Tor nicht (Streckung über den Grenzen) oder fehlt die Datei, bleibt alles wie es ist.
    /// </summary>
    private void BogentorEinsetzen(Node3D wurzel, MeshInstance3D holz, MeshInstance3D eisen, bool aussen)
    {
        if (wurzel.FindChild("Haustuer", true, false) is not MeshInstance3D { Mesh: { } quelle } haus) return;
        if (SchmiedTor(quelle) is not { } teile || Eichentuer.TorSkala(teile.Huelle.Size.X, teile.Huelle.Size.Y) is not { } skala) return;
        if (EichentuerNetze(Eichentuer.TorDatei) is not { } netze) return;

        var stoffe = teile.MauerFlaechen.Select(i => haus.GetSurfaceOverrideMaterial(i)).ToArray(); // der Netzwechsel leert sie (Sandstein-Stoff der Stadt)
        haus.Mesh = teile.Mauer;
        for (var i = 0; i < stoffe.Length; i++) haus.SetSurfaceOverrideMaterial(i, stoffe[i]);
        var blatt = new MeshInstance3D { Name = "Haustuer_Blatt", Mesh = teile.Blatt, Transform = holz.Transform.AffineInverse() * haus.Transform };
        holz.AddChild(blatt);
        BlattDetailsAnhaengen(wurzel, holz, teile.Huelle, aussen, "Haustuer_Details");

        var lage = haus.Transform * new Transform3D(Basis.FromScale(new Vector3(skala.Breite, skala.Hoehe, 1f)), new Vector3(teile.Huelle.GetCenter().X, teile.Huelle.Position.Y, teile.Huelle.GetCenter().Z));
        void Anbringen(string knoten, bool nah)
        {
            if (!netze.TryGetValue(knoten, out var netz)) return;
            var tor = new MeshInstance3D { Name = nah ? Eichentuer.TorKnoten : Eichentuer.TorKnoten + "_Fern", Mesh = netz, Transform = eisen.Transform.AffineInverse() * lage };
            eisen.AddChild(tor);
            if (!aussen) return;
            tor.Visible = nah == _zeilenDachNah;
            _schmiedDetails.Add((tor, nah));
        }
        Anbringen(Eichentuer.TorNah, true);
        if (aussen) Anbringen(Eichentuer.TorFern, false);
        if (_bogentorGemeldet.Add(aussen)) // einmal je Ansicht ins Log: Streckung, Mauerflächen, Flächen des alten Blatts, Nägel im Sammelteil
            GD.Print($"[bogentor] {(aussen ? "Stadt" : "Raum")}: Tor {Eichentuer.TorBreite} x {Eichentuer.TorHoehe} m auf Blatt {teile.Huelle.Size.X:0.00} x {teile.Huelle.Size.Y:0.00} m (Streckung {skala.Breite:0.000} x {skala.Hoehe:0.000}), "
                     + $"Mitte x {teile.Huelle.GetCenter().X:0.00}, Boden y {teile.Huelle.Position.Y:0.00}, z {teile.Huelle.GetCenter().Z:0.00}; Mauer {teile.Mauer.GetSurfaceCount()} Flächen bleiben, altes Blatt {teile.Blatt.GetSurfaceCount()} Flächen an der Holztür");
    }

    private static readonly HashSet<bool> _bogentorGemeldet = new();

    /// <summary>
    /// Das Haustor-Netz in Mauer (Sandstein, Mörtel) und altes Torblatt getrennt, dazu die Hülle des Blatts (aus dem Torholz) und die Nummern der Mauerflächen im alten
    /// Netz; null, wenn das Netz kein Torholz oder keine Mauer hat. Je Netz einmal gebildet und danach geteilt.
    /// </summary>
    private static (ArrayMesh Mauer, ArrayMesh Blatt, Aabb Huelle, int[] MauerFlaechen)? SchmiedTor(Mesh quelle)
    {
        if (_schmiedTore.TryGetValue(quelle, out var bekannt)) return bekannt;
        var (mauer, blatt) = (new ArrayMesh(), new ArrayMesh());
        var nummern = new List<int>();
        Aabb? huelle = null;
        for (var i = 0; i < quelle.GetSurfaceCount(); i++)
        {
            var stoff = quelle.SurfaceGetMaterial(i);
            var daten = quelle.SurfaceGetArrays(i);
            var ziel = Eichentuer.IstTorRahmen(stoff?.ResourceName ?? "") ? mauer : blatt;
            if (ziel == mauer) nummern.Add(i);
            ziel.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, daten);
            ziel.SurfaceSetMaterial(ziel.GetSurfaceCount() - 1, stoff);
            if (stoff?.ResourceName != "Schmied_Torholz") continue;
            var punkte = daten[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            if (punkte.Length == 0) continue;
            var kasten = new Aabb(punkte[0], Vector3.Zero);
            foreach (var p in punkte) kasten = kasten.Expand(p);
            huelle = huelle is { } h ? h.Merge(kasten) : kasten;
        }
        if (huelle is not { } box || mauer.GetSurfaceCount() == 0) return null;
        var ergebnis = (mauer, blatt, box, nummern.ToArray());
        _schmiedTore[quelle] = ergebnis;
        return ergebnis;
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
