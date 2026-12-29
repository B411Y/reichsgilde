using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

namespace Reichsgilde;

/// <summary>
/// Feuer in der Stadt (Phase 2 „Feuer und Flammen“, Teil der <c>partial class Stadtansicht</c>). Alle Flammen und aller Rauch sind <see cref="Feuer"/>-Knoten
/// in der einen Fassung, die der Nutzer gewählt hat (beim Gebäudebrand ab Mittel zusätzlich 3D-Volumen):
/// <list type="bullet">
/// <item><b>Kaminrauch</b>: Die Modelle haben (noch) keine Anker für Schornsteine; das Spiel findet sie selbst (<see cref="SchornsteineSuchen"/>: ein
/// gemauerter Schaft mit quadratischem Kopf auf dem Dach, über dem nichts liegt) – einmal je Modelldatei. Knoten „Anker_Schornstein…“ im Modell gehen vor. Wohnhäuser heizen und kochen
/// nach Tageszeit und Jahreszeit (<see cref="WohnhausHeizt"/>), Werkstätten rauchen, solange gearbeitet wird. Der Rauch blendet weich ein und aus.</item>
/// <item><b>Gebäudebrand</b>: Meldet der Kern ein Feuer – in einer Werkstatt steigen die Reparaturminuten (<see cref="Betrieb.SabotageMinuten"/>), am
/// Wohnhaus eines Spielhauses steht <see cref="Konto.WohnhausInstandBis"/> –, brennt das Gebäude sichtbar: große Flammen aus dem Dach (mit Licht),
/// Flammen aus Fenstern, eine dicke Rauchsäule; nach <see cref="BrennMinuten"/> schwelt es nur noch und raucht aus, nach <see cref="GlimmMinuten"/> ist es
/// vorbei. Das Dach bleibt bis zur Instandsetzung rußig. Alles nur Darstellung: Der Kern weiß nichts von Flammen.</item>
/// </list>
/// Die Nachtlichter (Fackeln, Laternen, Feuerkörbe) stehen in Stadtansicht.Nachtlichter.cs, Kerzen und Esse der Innenräume in Stadtansicht.Innenmodell.cs.
/// </summary>
public partial class Stadtansicht
{
    // ═════════════════════════════════════════════════════════════════════════
    //  Geometrie: zusammenhängende Teile einer Fläche
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Ein zusammenhängendes Stück einer Fläche (etwa eine Fensterscheibe, eine Kerzenflamme), im Raum des Modells.</summary>
    private sealed record Bauteil(Vector3 Min, Vector3 Max, Vector3 Normale, int Ecken)
    {
        public Vector3 Mitte => (Min + Max) * 0.5f;
        public Vector3 Groesse => Max - Min;
    }

    /// <summary>
    /// Zerlegt eine Fläche in zusammenhängende Teile: Ecken desselben Dreiecks und Ecken an derselben Stelle (auf den Millimeter) gehören zusammen
    /// (wie <c>FensterKennungen</c>). <paramref name="lage"/> bringt die Ecken in den gewünschten Raum.
    /// </summary>
    private static List<Bauteil> Bauteile(Mesh netz, int flaeche, Transform3D lage)
    {
        var felder = netz.SurfaceGetArrays(flaeche);
        var ecken = felder[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var normalen = felder[(int)Mesh.ArrayType.Normal].VariantType == Variant.Type.Nil ? null : felder[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var dreiecke = felder[(int)Mesh.ArrayType.Index].VariantType == Variant.Type.Nil ? Enumerable.Range(0, ecken.Length).ToArray() : felder[(int)Mesh.ArrayType.Index].AsInt32Array();
        var wurzel = Enumerable.Range(0, ecken.Length).ToArray();
        int Finden(int i)
        {
            while (wurzel[i] != i) i = wurzel[i] = wurzel[wurzel[i]];
            return i;
        }
        void Vereinen(int a, int b) => wurzel[Finden(a)] = Finden(b);
        for (var i = 0; i + 2 < dreiecke.Length; i += 3)
        {
            Vereinen(dreiecke[i], dreiecke[i + 1]);
            Vereinen(dreiecke[i], dreiecke[i + 2]);
        }
        var stellen = new Dictionary<(int, int, int), int>();
        for (var i = 0; i < ecken.Length; i++)
        {
            var stelle = ((int)Mathf.Round(ecken[i].X * 1000), (int)Mathf.Round(ecken[i].Y * 1000), (int)Mathf.Round(ecken[i].Z * 1000));
            if (stellen.TryGetValue(stelle, out var andere)) Vereinen(i, andere);
            else stellen[stelle] = i;
        }
        var teile = new Dictionary<int, (Vector3 Min, Vector3 Max, Vector3 Normale, int Ecken)>();
        for (var i = 0; i < ecken.Length; i++)
        {
            var p = lage * ecken[i];
            var n = normalen is null ? Vector3.Zero : lage.Basis * normalen[i];
            var w = Finden(i);
            teile[w] = teile.TryGetValue(w, out var t) ? (t.Min.Min(p), t.Max.Max(p), t.Normale + n, t.Ecken + 1) : (p, p, n, 1);
        }
        return teile.Values.Select(t => new Bauteil(t.Min, t.Max, t.Normale.LengthSquared() > 1e-8f ? t.Normale.Normalized() : Vector3.Zero, t.Ecken)).ToList();
    }

    /// <summary>Teile eines Modells, die nie zusammen mit den übrigen zu sehen sind oder nicht zum Haus gehören.</summary>
    private static bool Nebenteil(string name) => name is "Geruest" or "Leerstand" or "Fahne" or "Wappen";

    /// <summary>Schließen sich zwei Teile aus (verschiedene Stufen, verschiedene Varianten)? Dann verdeckt das eine das andere nie.</summary>
    private static bool Ausschliessend(string a, string b) =>
        a != b && ((a.StartsWith("Stufe") && b.StartsWith("Stufe")) || (a.StartsWith("Variante") && b.StartsWith("Variante")));

    // ═════════════════════════════════════════════════════════════════════════
    //  Schornsteine finden
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Gefundene Schornsteine je Modelldatei: Pfad des Teils (vom Modell aus) und die Mündung im Raum dieses Teils.</summary>
    private static readonly Dictionary<string, List<(string Teil, Vector3 Lage)>> _schornsteinListen = new();

    private sealed class Flaechenstueck
    {
        public Vector3 A, B, C;
        public float MinX, MaxX, MinZ, MaxZ;
        public int Teil;
        public string Stoff = "";
        public bool Steil;
        public Vector3 N;
        public float MinY, MaxY;
        /// <summary>Die höchste Ecke (für die Lage der Fläche am oberen Ende eines Schafts).</summary>
        public Vector3 Oben;
    }

    /// <summary>
    /// Sucht die Schornsteine eines Modells (einmal je Datei, das Ergebnis gilt für jede Kopie). Ein Schornstein ist ein gemauerter Schaft mit
    /// waagerechtem Kopf; alles muss zutreffen (Regen 4, nachdem eine Sandsteinkugel auf der Giebelspitze des Ratsherrenhauses rauchte):
    /// <list type="bullet">
    /// <item><b>Kopf</b>: zusammenhängende, nach oben zeigende Flächen gleicher Höhe (auch leicht gekippt), höher als 3 m, je Seite <see cref="KopfMin"/>–1,3 m und etwa
    /// quadratisch (höchstens 1,5 : 1). Kugeln, Knäufe und Zierspitzen sind kleiner, die Mauerkrone eines Treppengiebels ist länglich.</item>
    /// <item><b>Schaft</b>: unter dem Kopf reichen auf allen vier Seiten steile Flächen dicht unter seiner Kante (höchstens 15 cm dahinter) ohne Lücke
    /// mindestens <see cref="SchaftMin"/> hinab (ein Schornstein steht 0,6–1 m über dem First und steckt im Dach; Fensterbänke, Simse, Gesimse, die
    /// Stufen und die Krone eines Treppengiebels und der Pfahl unter einem Taubenschlag geben keinen solchen Schaft). Ein schiefer Schaft darf seitlich
    /// auswandern, gegenüberliegende Seiten müssen aber gleich laufen (kein Kegel, kein Fels).</item>
    /// <item><b>Frei</b>: Über der Mitte liegt nichts außer einer flachen Haube (bis <see cref="HaubeMax"/> darüber), und ringsum (0,6 m neben dem Rand, acht Richtungen) liegt in mindestens sechs Richtungen alles
    /// 0,3 m tiefer – ein höherer Dachteil oder Flügel daneben darf sein (der Küchenschornstein des Wirts steht neben dem Seitenflügel).</item>
    /// <item><b>Auf dem Dach</b>: In mindestens sechs der acht Richtungen liegt darunter Dach (nicht nichts). Am Giebelende, wo außen nichts mehr
    /// liegt, sitzt Zier, kein Schornstein. Ausnahme: ein freistehender gemauerter Schlot, dessen Schaft bis fast zum Boden reicht (Athanor des
    /// Alchimisten; nicht aus Holz, Schindeln oder Metall).</item>
    /// </list>
    /// Dicht beieinander liegende Funde (Rand und Glut einer Esse) gelten als einer – aber nur in Teilen, die zusammen zu sehen sind: Die Esse der Stufe 2
    /// und die der Stufe 3 an derselben Stelle bleiben beide, ebenso die Schornsteine der drei Varianten eines Einwohnerhauses (vorher behielt die
    /// Suche nur den höchsten, und Häuser einer anderen Stufe oder Variante rauchten nicht). Hat ein Modell Knoten „Anker_Schornstein…“, gelten nur sie.
    /// Mit der Umgebungsvariable <c>RG_SCHORNSTEINE=1</c> schreibt die Suche jeden Kandidaten mit Maßen und Urteil ins Protokoll.
    /// </summary>
    private static List<(string Teil, Vector3 Lage)> SchornsteineSuchen(Node3D modell)
    {
        var anker = modell.FindChildren("Anker_Schornstein*", nameof(Node3D), true, false).OfType<Node3D>().ToList();
        if (anker.Count > 0) return anker.Select(a => (modell.GetPathTo(a).ToString(), Vector3.Zero)).ToList();

        var teile = modell.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>()
                          .Where(t => t.Mesh is not null && !Nebenteil(t.Name.ToString())).ToList();
        var namen = teile.Select(t => t.Name.ToString()).ToArray();
        var alle = new List<Flaechenstueck>();
        var oben = new List<(Flaechenstueck D, float Flaeche)>();
        for (var ti = 0; ti < teile.Count; ti++)
        {
            var netz = teile[ti].Mesh!;
            var lage = LageUnter(modell, teile[ti]);
            for (var f = 0; f < netz.GetSurfaceCount(); f++)
            {
                if (netz is ArrayMesh am && am.SurfaceGetPrimitiveType(f) != Mesh.PrimitiveType.Triangles) continue;
                var felder = netz.SurfaceGetArrays(f);
                var ecken = felder[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                var normalen = felder[(int)Mesh.ArrayType.Normal].VariantType == Variant.Type.Nil ? null : felder[(int)Mesh.ArrayType.Normal].AsVector3Array();
                var index = felder[(int)Mesh.ArrayType.Index].VariantType == Variant.Type.Nil ? Enumerable.Range(0, ecken.Length).ToArray() : felder[(int)Mesh.ArrayType.Index].AsInt32Array();
                var stoffName = netz.SurfaceGetMaterial(f)?.ResourceName ?? "";
                for (var i = 0; i + 2 < index.Length; i += 3)
                {
                    var d = new Flaechenstueck { A = lage * ecken[index[i]], B = lage * ecken[index[i + 1]], C = lage * ecken[index[i + 2]], Teil = ti, Stoff = stoffName };
                    d.MinX = Mathf.Min(d.A.X, Mathf.Min(d.B.X, d.C.X));
                    d.MaxX = Mathf.Max(d.A.X, Mathf.Max(d.B.X, d.C.X));
                    d.MinZ = Mathf.Min(d.A.Z, Mathf.Min(d.B.Z, d.C.Z));
                    d.MaxZ = Mathf.Max(d.A.Z, Mathf.Max(d.B.Z, d.C.Z));
                    d.MinY = Mathf.Min(d.A.Y, Mathf.Min(d.B.Y, d.C.Y));
                    d.MaxY = Mathf.Max(d.A.Y, Mathf.Max(d.B.Y, d.C.Y));
                    d.Oben = d.A.Y >= d.B.Y && d.A.Y >= d.C.Y ? d.A : d.B.Y >= d.C.Y ? d.B : d.C;
                    alle.Add(d);
                    var kreuz = (d.B - d.A).Cross(d.C - d.A);
                    var laenge = kreuz.Length();
                    if (laenge < 1e-5f) continue;
                    var n = kreuz / laenge;
                    if (normalen is not null)
                    {
                        var ecke = lage.Basis * (normalen[index[i]] + normalen[index[i + 1]] + normalen[index[i + 2]]);
                        if (n.Dot(ecke) < 0) n = -n;
                    }
                    else n = n.Abs();
                    d.Steil = Mathf.Abs(n.Y) < 0.3f;
                    d.N = n;
                    if (n.Y > 0.95f && d.A.Y > 3f) oben.Add((d, laenge * 0.5f));
                }
            }
        }

        // Nach oben zeigende Flächen gleicher Höhe (die Höhenbereiche überlappen: auch eine leicht gekippte Abdeckung), die sich berühren, zu Gruppen zusammenfassen
        var gruppe = Enumerable.Range(0, oben.Count).ToArray();
        int Finden(int i)
        {
            while (gruppe[i] != i) i = gruppe[i] = gruppe[gruppe[i]];
            return i;
        }
        for (var i = 0; i < oben.Count; i++)
            for (var j = i + 1; j < oben.Count; j++)
            {
                var (a, b) = (oben[i].D, oben[j].D);
                if (a.MinY > b.MaxY + 0.02f || b.MinY > a.MaxY + 0.02f || a.Teil != b.Teil) continue;
                if (a.MaxX + 0.05f < b.MinX || b.MaxX + 0.05f < a.MinX || a.MaxZ + 0.05f < b.MinZ || b.MaxZ + 0.05f < a.MinZ) continue;
                gruppe[Finden(i)] = Finden(j);
            }

        // Höchster Punkt des Modells über (x, z), ohne die Teile, die sich mit dem Teil des Kandidaten ausschließen
        float Hoechster(float x, float z, int teil)
        {
            var hoch = float.NegativeInfinity;
            foreach (var d in alle)
            {
                if (x < d.MinX || x > d.MaxX || z < d.MinZ || z > d.MaxZ || Ausschliessend(namen[d.Teil], namen[teil])) continue;
                // Baryzentrisch in der Ebene x/z
                var v0 = new Vector2(d.B.X - d.A.X, d.B.Z - d.A.Z);
                var v1 = new Vector2(d.C.X - d.A.X, d.C.Z - d.A.Z);
                var v2 = new Vector2(x - d.A.X, z - d.A.Z);
                var nenner = v0.X * v1.Y - v1.X * v0.Y;
                if (Mathf.Abs(nenner) < 1e-8f) continue;
                var u = (v2.X * v1.Y - v1.X * v2.Y) / nenner;
                var v = (v0.X * v2.Y - v2.X * v0.Y) / nenner;
                if (u < -1e-4f || v < -1e-4f || u + v > 1.0001f) continue;
                hoch = Mathf.Max(hoch, d.A.Y + u * (d.B.Y - d.A.Y) + v * (d.C.Y - d.A.Y));
            }
            return hoch;
        }

        // Wie weit der Schaft unter einem Kopf (Grundriss min–max, oben y, Unterkante des Kopfs y0) hinabreicht: je Seite (±x, ±z) die steilen Flächen,
        // die nach dieser Seite schauen und deren oberes Ende höchstens 15 cm hinter der Kante des Kopfs liegt (12 cm davor), von oben nach unten ohne
        // Lücke (mehr als 5 cm) aneinandergereiht; es zählt die kürzeste Seite. Ein Schornstein ist auf allen vier Seiten gemauert; eine Stufe eines
        // Treppengiebels hat unter der Abdeckplatte nur die Stirn der Mauer, ein Taubenschlag auf einem Pfahl nur den dünnen Pfahl weit innen. Ein schiefer
        // Schornstein (Dieb, 7°) darf mit der Tiefe seitlich auswandern (15 cm je Meter); laufen aber zwei gegenüberliegende Seiten nach unten
        // auseinander (Kegel, Fels, Bruchwand), ist es kein Schaft. Gemauert: In seinem obersten Meter ist nichts aus Holz, Schindeln oder Metall.
        (float Laenge, bool Gemauert) Schaft(Vector2 min, Vector2 max, float y, float y0, int teil)
        {
            var kuerzeste = float.MaxValue;
            var gemauert = true;
            Span<float> neigung = stackalloc float[4];
            var seiten = new[] { Vector3.Right, Vector3.Left, Vector3.Back, Vector3.Forward };
            for (var si = 0; si < 4; si++)
            {
                var seite = seiten[si];
                var stuecke = new List<Flaechenstueck>();
                foreach (var d in alle)
                {
                    if (!d.Steil || d.N.Dot(seite) < 0.7f || d.MaxY > y + 0.05f || Ausschliessend(namen[d.Teil], namen[teil])) continue;
                    var tiefe = y - d.MinY;
                    var auswandern = 0.15f * (y - d.MaxY);
                    var quer = 0.12f + 0.15f * tiefe;
                    bool Kante(float wert, float kante, float richtung) =>
                        richtung > 0 ? wert >= kante - 0.15f - auswandern && wert <= kante + 0.12f + auswandern
                                     : wert <= kante + 0.15f + auswandern && wert >= kante - 0.12f - auswandern;
                    var passt = seite.X != 0
                        ? Kante(d.Oben.X, seite.X > 0 ? max.X : min.X, seite.X) && d.MinZ >= min.Y - quer && d.MaxZ <= max.Y + quer
                        : Kante(d.Oben.Z, seite.Z > 0 ? max.Y : min.Y, seite.Z) && d.MinX >= min.X - quer && d.MaxX <= max.X + quer;
                    if (passt) stuecke.Add(d);
                }
                stuecke.Sort((a, b) => b.MaxY.CompareTo(a.MaxY));
                var unten = y0;
                Flaechenstueck? laengste = null;
                foreach (var d in stuecke)
                {
                    if (d.MaxY < unten - 0.05f) break;
                    unten = Mathf.Min(unten, d.MinY);
                    if (d.MaxY >= y - 1f && HolzOderMetall(d.Stoff)) gemauert = false;
                    if (laengste is null || d.MaxY - d.MinY > laengste.MaxY - laengste.MinY) laengste = d;
                }
                // Neigung der Seite: waagerechter Versatz der längsten Fläche je Meter (oberste minus unterste Ecke, entlang der Achse der Seite)
                neigung[si] = 0f;
                if (laengste is not null && laengste.MaxY - laengste.MinY > 0.3f)
                {
                    var tiefst = laengste.A.Y <= laengste.B.Y && laengste.A.Y <= laengste.C.Y ? laengste.A : laengste.B.Y <= laengste.C.Y ? laengste.B : laengste.C;
                    var versatz = seite.X != 0 ? laengste.Oben.X - tiefst.X : laengste.Oben.Z - tiefst.Z;
                    neigung[si] = versatz / (laengste.Oben.Y - tiefst.Y);
                }
                kuerzeste = Mathf.Min(kuerzeste, y - unten);
            }
            if (Mathf.Max(Mathf.Abs(neigung[0] - neigung[1]), Mathf.Abs(neigung[2] - neigung[3])) > 0.08f) kuerzeste = 0f;
            return (kuerzeste, gemauert);
        }

        var protokoll = OS.GetEnvironment("RG_SCHORNSTEINE") != "";
        var funde = new List<(Vector3 Lage, int Teil)>();
        foreach (var g in Enumerable.Range(0, oben.Count).GroupBy(Finden))
        {
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            var flaeche = 0f;
            float y = float.MinValue, y0 = float.MaxValue;
            var teil = 0;
            foreach (var i in g)
            {
                var d = oben[i].D;
                min = new Vector2(Mathf.Min(min.X, d.MinX), Mathf.Min(min.Y, d.MinZ));
                max = new Vector2(Mathf.Max(max.X, d.MaxX), Mathf.Max(max.Y, d.MaxZ));
                flaeche += oben[i].Flaeche;
                y = Mathf.Max(y, d.MaxY);
                y0 = Mathf.Min(y0, d.MinY);
                teil = d.Teil;
            }
            var ausdehnung = max - min;
            if (ausdehnung.X > 1.3f || ausdehnung.Y > 1.3f || flaeche < 0.06f) continue;
            var mitte = (min + max) * 0.5f;
            string? grund = null;
            var schaft = 0f;
            var kopf = y;
            int tiefer = 0, dach = 0;
            if (Mathf.Min(ausdehnung.X, ausdehnung.Y) < KopfMin) grund = "Kopf zu klein (Kugel, Knauf, Zierspitze)";
            else if (Mathf.Max(ausdehnung.X, ausdehnung.Y) > 1.5f * Mathf.Min(ausdehnung.X, ausdehnung.Y)) grund = "Kopf länglich (Mauerkrone)";
            else if (Hoechster(mitte.X, mitte.Y, teil) is var darueber && darueber > y + HaubeMax) grund = "etwas liegt darüber";
            else
            {
                if (darueber > y + 0.05f) kopf = darueber; // Haube über dem Kopf (Laborschlot des Alchimisten): der Rauch quillt über ihr hervor
                (schaft, var gemauert) = Schaft(min, max, y, y0, teil);
                var r = Mathf.Max(ausdehnung.X, ausdehnung.Y) * 0.5f + 0.6f;
                for (var k = 0; k < 8; k++)
                {
                    var w = k * Mathf.Tau / 8;
                    var hoch = Hoechster(mitte.X + Mathf.Cos(w) * r, mitte.Y + Mathf.Sin(w) * r, teil);
                    if (hoch < y - 0.3f) tiefer++;
                    if (hoch > float.NegativeInfinity && hoch < y - 0.3f) dach++;
                }
                var freistehend = y - schaft < 1f && gemauert; // gemauerter Schaft bis fast zum Boden
                if (schaft < SchaftMin) grund = "kein Schaft";
                else if (tiefer < 6) grund = "ringsum nicht frei";
                else if (dach < 6 && !freistehend) grund = "nicht auf dem Dach (Giebelende)";
            }
            if (protokoll)
                GD.Print($"[schornstein] {modell.Name} {namen[teil]} bei ({mitte.X:0.00}, {y:0.00}, {mitte.Y:0.00}): Kopf {ausdehnung.X:0.00} × {ausdehnung.Y:0.00} m, "
                         + $"Schaft {schaft:0.00} m, frei {tiefer}/8, Dach {dach}/8 – {grund ?? "Schornstein"}");
            if (grund is null) funde.Add((new Vector3(mitte.X, kopf + 0.03f, mitte.Y), teil));
        }
        // Dicht beieinander (Rand einer Esse in vier Stücken, Glut darin): einer genügt, der höchste – nur unter Teilen, die zusammen zu sehen sind
        funde.Sort((a, b) => b.Lage.Y.CompareTo(a.Lage.Y));
        var ergebnis = new List<(string, Vector3)>();
        var genommen = new List<(Vector3 Lage, int Teil)>();
        foreach (var (lage, teil) in funde)
        {
            if (genommen.Any(g => !Ausschliessend(namen[g.Teil], namen[teil]) && new Vector2(g.Lage.X - lage.X, g.Lage.Z - lage.Z).Length() < 1.6f)) continue;
            genommen.Add((lage, teil));
            ergebnis.Add((modell.GetPathTo(teile[teil]).ToString(), LageUnter(modell, teile[teil]).AffineInverse() * lage));
        }
        return ergebnis;
    }

    /// <summary>Kleinste Seite (m) eines Schornsteinkopfs; die Sandsteinkugeln am Giebel sind 0,37 m breit, der kleinste Schlot (Gießerei) 0,5 m.</summary>
    private const float KopfMin = 0.45f;

    /// <summary>So hoch (m) über dem Kopf darf eine Haube liegen (Laborschlot des Alchimisten: Pfosten und Schieferhaube 0,7 m); höher ist es ein Turm oder Dach.</summary>
    private const float HaubeMax = 0.8f;

    /// <summary>
    /// So weit (m) muss der Schaft unter dem Kopf mindestens ohne Lücke hinabreichen. Der kürzeste echte Schaft aller Modelle ist 1,40 m (Holzschlag),
    /// die Krone des Treppengiebels am Stadtpalais hat 0,94 m, der Feuerkorb des Wachturms 1,02 m.
    /// </summary>
    private const float SchaftMin = 1.2f;

    /// <summary>Werkstoffe, aus denen kein freistehender Schlot ist (Taubenschlag, Laterne, Feuerkorb).</summary>
    private static bool HolzOderMetall(string stoff) =>
        stoff.Contains("Holz") || stoff.Contains("Brett") || stoff.Contains("Schindel") || stoff.Contains("Eisen") || stoff.Contains("Stroh")
        || stoff.Contains("Kupfer") || stoff.Contains("Gold") || stoff.Contains("Seil") || stoff.Contains("Fachwerk");

    // ═════════════════════════════════════════════════════════════════════════
    //  Wand neben einem Feuer (Rauch steigt an ihr hoch)
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Die Dreiecke eines Netzes (je drei Ecken, im Raum des Netzes), einmal je Netz gelesen.</summary>
    private static readonly Dictionary<Mesh, Vector3[]> _wandDreiecke = new();

    /// <summary>So weit (Meter, waagerecht) sucht <see cref="WandSuchen"/> nach einer Wand.</summary>
    private const float WandReichweite = 2.5f;

    /// <summary>
    /// Sucht die nächste Wand neben einem Feuer, nur beim Aufbau: Von <paramref name="ort"/> (Fuß der Flamme) gehen in vier Höhen bis
    /// <paramref name="hoehe"/> je 16 waagerechte Strahlen bis <see cref="WandReichweite"/>; getroffen werden nur steile Dreiecke (Wände, keine Böden,
    /// Dächer oder Simse) der <paramref name="netze"/> (Netz und seine Lage im selben Raum wie <paramref name="ort"/>). Ergebnis: das Mittel der
    /// waagerechten Normalen aller getroffenen Wände (zum Feuer hin, nähere stärker gewichtet); null, wenn keine nah genug ist. Es gibt in der Stadt keine Kollisionsformen,
    /// darum rechnet es mit den Dreiecken der Modelle selbst (wie <see cref="SchornsteineSuchen"/>).
    /// </summary>
    private static Vector3? WandSuchen(IEnumerable<(Mesh Netz, Transform3D Lage)> netze, Vector3 ort, float hoehe)
    {
        const int Richtungen = 16;
        const int Hoehen = 4;
        // je Strahl der nächste Treffer: Abstand und waagerechte Normale (zum Feuer hin)
        var abstand = new float[Richtungen * Hoehen];
        var normale = new Vector3[Richtungen * Hoehen];
        Array.Fill(abstand, WandReichweite);
        foreach (var (netz, lage) in netze)
        {
            if (!_wandDreiecke.TryGetValue(netz, out var ecken)) _wandDreiecke[netz] = ecken = netz.GetFaces();
            for (var i = 0; i + 2 < ecken.Length; i += 3)
            {
                var a = lage * ecken[i];
                var b = lage * ecken[i + 1];
                var c = lage * ecken[i + 2];
                // grob: nur Dreiecke im Kasten um die Säule
                if (Mathf.Max(a.X, Mathf.Max(b.X, c.X)) < ort.X - WandReichweite || Mathf.Min(a.X, Mathf.Min(b.X, c.X)) > ort.X + WandReichweite
                    || Mathf.Max(a.Z, Mathf.Max(b.Z, c.Z)) < ort.Z - WandReichweite || Mathf.Min(a.Z, Mathf.Min(b.Z, c.Z)) > ort.Z + WandReichweite
                    || Mathf.Max(a.Y, Mathf.Max(b.Y, c.Y)) < ort.Y || Mathf.Min(a.Y, Mathf.Min(b.Y, c.Y)) > ort.Y + hoehe) continue;
                var n = (b - a).Cross(c - a);
                if (n.LengthSquared() < 1e-10f) continue;
                n = n.Normalized();
                if (Mathf.Abs(n.Y) > 0.6f) continue;
                for (var h = 0; h < Hoehen; h++)
                {
                    var start = new Vector3(ort.X, ort.Y + hoehe * (0.1f + 0.85f * h / (Hoehen - 1)), ort.Z);
                    for (var k = 0; k < Richtungen; k++)
                    {
                        var winkel = k * Mathf.Tau / Richtungen;
                        var richtung = new Vector3(Mathf.Cos(winkel), 0f, Mathf.Sin(winkel));
                        var t = StrahlDreieck(start, richtung, a, b, c);
                        var s = h * Richtungen + k;
                        if (t <= 0f || t >= abstand[s]) continue;
                        abstand[s] = t;
                        var w = new Vector3(n.X, 0f, n.Z);
                        if (w.Dot(richtung) > 0f) w = -w; // zum Feuer hin
                        normale[s] = w.Normalized();
                    }
                }
            }
        }
        // Mittel der Treffer, die näheren stärker: In einer Ecke (Torbogen und Fassade) zeigt es schräg aus der Ecke heraus
        var summe = Vector3.Zero;
        for (var s = 0; s < abstand.Length; s++)
            if (abstand[s] < WandReichweite) summe += normale[s] * (1f - abstand[s] / WandReichweite);
        return summe.LengthSquared() > 1e-6f ? summe.Normalized() : null;
    }

    /// <summary>Abstand entlang des Strahls bis zum Dreieck (beidseitig, Möller-Trumbore); 0, wenn er es nicht trifft.</summary>
    private static float StrahlDreieck(Vector3 start, Vector3 richtung, Vector3 a, Vector3 b, Vector3 c)
    {
        var e1 = b - a;
        var e2 = c - a;
        var p = richtung.Cross(e2);
        var det = e1.Dot(p);
        if (Mathf.Abs(det) < 1e-8f) return 0f;
        var inv = 1f / det;
        var s = start - a;
        var u = s.Dot(p) * inv;
        if (u < 0f || u > 1f) return 0f;
        var q = s.Cross(e1);
        var v = richtung.Dot(q) * inv;
        if (v < 0f || u + v > 1f) return 0f;
        var t = e2.Dot(q) * inv;
        return t > 1e-4f ? t : 0f;
    }

    /// <summary>
    /// Die Netze eines Modells für <see cref="WandSuchen"/>, im Raum des Modells: nur sichtbare Teile (die gewählte Stufe und Variante), ohne
    /// Gerüst, Fahne und Wappen und ohne alles, was schon an einem Anker hängt (Lichter, Flammen).
    /// </summary>
    private static List<(Mesh Netz, Transform3D Lage)> WandNetze(Node3D modell)
    {
        var liste = new List<(Mesh, Transform3D)>();
        foreach (var teil in modell.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
        {
            if (teil.Mesh is null || Nebenteil(teil.Name.ToString())) continue;
            var zeigen = true;
            for (Node? n = teil; n is not null && n != modell && zeigen; n = n.GetParent())
                zeigen = (n is not Node3D k || k.Visible) && !n.Name.ToString().StartsWith("Anker_");
            if (zeigen) liste.Add((teil.Mesh, LageUnter(modell, teil)));
        }
        return liste;
    }

    /// <summary>
    /// Die Wand neben der Flamme eines Lichts, als Normale im Raum der Flamme (<see cref="Feuer.Wand"/>); <paramref name="lichtLage"/> ist die Lage des
    /// Lichtknotens im Raum der <paramref name="netze"/>. Nur für Lichter mit Rauch (Feuerkorb), sonst <see cref="Vector3.Zero"/>.
    /// </summary>
    private static Vector3 WandFuerLicht(Lichtart art, Transform3D lichtLage, IEnumerable<(Mesh Netz, Transform3D Lage)> netze)
    {
        if (FlammenFuss(art) is not { } f || FeuerArt.Neu(f.Vorgabe) is not { RauchMenge: > 0f } feuerart) return Vector3.Zero;
        var hoehe = feuerart.Hoehe * f.Groesse * 0.6f + feuerart.RauchHoehe;
        if (WandSuchen(netze, lichtLage * f.Fuss, hoehe) is not { } normale) return Vector3.Zero;
        var lokal = lichtLage.Basis.Inverse() * normale;
        lokal.Y = 0f;
        return lokal.LengthSquared() > 1e-8f ? lokal.Normalized() : Vector3.Zero;
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Kaminrauch
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Ein Schornstein mit seinem Rauch: wem er gehört (Kennung des Ankers: Betrieb, Wohnhaus, Einwohner, Kulisse) und wie stark er gerade raucht.</summary>
    private sealed class Kamin
    {
        public required Feuer Rauch { get; init; }
        public required string Kennung { get; set; }
        public required uint Saat { get; init; }
        public float Stand { get; set; }
        /// <summary>Höchste Stärke dieses Schlots (1 = wie ein Hausschornstein).</summary>
        public float Anteil { get; init; } = 1f;
        /// <summary>Feste Sorte statt der des Betriebs; null = nach dem Betrieb.</summary>
        public RauchSorte? Sorte { get; init; }
    }

    private readonly List<Kamin> _kamine = new();
    private static readonly bool _rauchImmer = OS.GetEnvironment("RG_RAUCHAN") != "";
    private readonly Dictionary<string, Betrieb> _betriebNachName = new();

    /// <summary>Setzt auf jeden Schornstein des Modells einen Kaminrauch (zunächst aus); <paramref name="kennung"/> sagt, wem das Haus gehört.
    /// <paramref name="anteil"/> und <paramref name="sorte"/> für einen kleinen Schlot (Ofen im Hof), sonst wie jeder Kamin des Betriebs.</summary>
    private void KamineAnbringen(Node3D modell, string datei, string kennung, float anteil = 1f, RauchSorte? sorte = null)
    {
        if (kennung == "Dom") return; // Fialen und Turmhelme sind keine Schornsteine, und eine Kirche heizt nicht
        if (OS.GetEnvironment("RG_OHNERAUCH") != "") return; // nur für Messungen: ohne Kaminrauch
        if (!_schornsteinListen.TryGetValue(datei, out var liste))
        {
            _schornsteinListen[datei] = liste = SchornsteineSuchen(modell);
            GD.Print($"[feuer] Schornsteine in {datei}: {liste.Count}");
        }
        // Der gemeinsame Rauch aller Schornsteine (ein Zeichenaufruf, Kaminrauch.cs); die Kamine melden sich beim Bau dort an
        // (RG_ALTERRAUCH nur für Vergleichsbilder: die alte Säule aus Flächen)
        if (OS.GetEnvironment("RG_ALTERRAUCH") == "" && (Kaminrauch.Aktuell is null || !IsInstanceValid(Kaminrauch.Aktuell))) AddChild(new Kaminrauch());
        foreach (var (pfad, lage) in liste)
        {
            if (modell.GetNodeOrNull<Node3D>(pfad) is not { } teil) continue;
            var saat = Streuung(kennung.Length * 131 + kennung.Sum(c => c), (int)(lage.X * 10 + lage.Z * 7));
            var rauch = Feuer.Neu(FeuerVorgabe.Kamin, false, (saat & 0xFFFF) / 65535f);
            rauch.Aussen = true;
            rauch.Name = "Kaminrauch";
            rauch.Position = lage;
            rauch.RauchStaerke = 0f;
            teil.AddChild(rauch);
            _kamine.Add(new Kamin { Rauch = rauch, Kennung = kennung, Saat = saat, Anteil = anteil, Sorte = sorte });
        }
    }

    /// <summary>
    /// Heizt und kocht ein Wohnhaus gerade? Im Winter brennt das Feuer den ganzen Tag, im Frühling und Herbst morgens (5–9 Uhr) und abends
    /// (16:30–22 Uhr), im Sommer nur zum Kochen (5:30–7:30 und 18–20 Uhr). Jedes Haus hat seinen eigenen Versatz (±36 min), und nicht jedes macht mit
    /// (Winter fast alle, Sommer gut die Hälfte) – so qualmen nie alle Schornsteine zugleich an und aus.
    /// </summary>
    private static bool WohnhausHeizt(uint saat, float uhrzeitMinuten, Jahreszeit jahreszeit)
    {
        var h = uhrzeitMinuten / 60f - ((saat & 0xFF) / 255f - 0.5f) * 1.2f;
        var dabei = ((saat >> 8) & 0xFF) / 255f;
        bool Zwischen(float von, float bis) => h >= von && h < bis;
        return jahreszeit switch
        {
            Jahreszeit.Winter => dabei < 0.95f && Zwischen(4.5f, 23f),
            Jahreszeit.Sommer => dabei < 0.6f && (Zwischen(5.5f, 7.5f) || Zwischen(18f, 20f)),
            _ => dabei < 0.85f && (Zwischen(5f, 9f) || Zwischen(16.5f, 22f)),
        };
    }

    /// <summary>Wie dick und dunkel der Rauch eines Betriebs ist: Feuer und Esse (Gießerei, Schmiede, Goldschmiede, Alchimist, Siederei) und Braukessel (Wirt) dick und dunkel, alles andere mittel.</summary>
    private static RauchSorte RauchSorteVon(Betriebsart art) => art switch
    {
        Betriebsart.Giesserei or Betriebsart.Schmiede or Betriebsart.Goldschmiede or Betriebsart.Tinkturei
            or Betriebsart.Alchimistenstube or Betriebsart.Siederei or Betriebsart.Schaenke or Betriebsart.Wirtshaus or Betriebsart.Gasthaus => RauchSorte.Schwer,
        _ => RauchSorte.Werkstatt,
    };

    /// <summary>Jedes Bild: Rauch nach Haus, Tageszeit und Arbeit weich ein- und ausblenden (etwa vier Sekunden). Ein brennendes Haus hat keinen Kaminrauch.</summary>
    private void KamineAktualisieren(Stadtwirtschaft w, Spielzeit zeit, float uhrzeit, double delta)
    {
        if (_kamine.Count == 0) return;
        if (_betriebNachName.Count != _betriebe.Count)
        {
            _betriebNachName.Clear();
            foreach (var b in _betriebe.Keys) _betriebNachName[b.Name] = b;
        }
        var jahreszeit = GezeigteJahreszeit(zeit.Jahreszeit);
        var schritt = (float)delta * 0.25f;
        var weg = false;
        foreach (var k in _kamine)
        {
            if (!IsInstanceValid(k.Rauch)) { weg = true; continue; }
            bool soll;
            // die Texte nur bauen, solange es irgendwo brennt (sonst je Bild und Schornstein ein neuer Text)
            if (_braende.Count > 0 && (_braende.ContainsKey(k.Kennung) || _braende.ContainsKey("blitz:" + k.Kennung.Replace("kulisse:", "")))) soll = false;
            else if (_betriebNachName.TryGetValue(k.Kennung, out var b))
            {
                soll = w.IstArbeitszeit(b, zeit) && b.Belegt > 0 && b.Stillstand is null && b.SabotageMinuten == 0;
                k.Rauch.Sorte = k.Sorte ?? RauchSorteVon(b.Art);
            }
            else
            {
                soll = WohnhausHeizt(k.Saat, uhrzeit, jahreszeit);
                k.Rauch.Sorte = RauchSorte.Wohnhaus;
            }
            if (_rauchImmer) soll = true;   // RG_RAUCHAN: nur für Bilder, alle Schornsteine rauchen immer
            var stand = Mathf.MoveToward(k.Stand, soll ? 1f : 0f, schritt);
            if (Mathf.IsEqualApprox(stand, k.Stand)) continue;
            k.Stand = stand;
            k.Rauch.RauchStaerke = stand * k.Anteil;
        }
        if (weg) _kamine.RemoveAll(k => !IsInstanceValid(k.Rauch));
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Gebäudebrand
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>So lange (Spielminuten) schlagen nach dem Ausbruch Flammen aus dem Haus; danach schwelt es nur noch und raucht aus.</summary>
    private const int BrennMinuten = 120;
    /// <summary>So lange (Spielminuten nach dem Ende der Flammen) steigt noch Rauch auf.</summary>
    private const int GlimmMinuten = 180;

    private sealed class Brand
    {
        public required Node3D Wurzel { get; init; }
        public required long Start { get; init; }
        /// <summary>Bis zu dieser Spielminute schlagen Flammen aus dem Haus (nach einem Anschlag <see cref="BrennMinuten"/>, nach einem Blitzschlag so lange, wie der Kern sagt; ein zweites Feuer im selben Füllhaus verlängert es, <see cref="FuellbrandTeilen"/>).</summary>
        public required long FlammenEnde { get; set; }
        /// <summary>Der Brand am Haus (Flammen aus Fenstern und Dach, Brandflecken); null nur in alten Aufrufen.</summary>
        public Gebaeudebrand? Haus { get; init; }
        public string Phase { get; set; } = "";
        public bool Flammen { get; set; } = true;
    }

    /// <summary>Brennende Gebäude nach Kennung (Betriebsname oder Wohnhaus-Kennung).</summary>
    private readonly Dictionary<string, Brand> _braende = new();
    /// <summary>Wie viele Reparaturminuten jede Werkstatt zuletzt hatte: steigen sie, hat es gebrannt (der Kern meldet keinen Zeitpunkt).</summary>
    private readonly Dictionary<Betrieb, int> _sabotageGesehen = new();
    private readonly HashSet<Betrieb> _russDach = new();
    /// <summary>Startoption <c>--brand=…</c> (mit Komma mehrere): Feuer nur in der Darstellung – die Werkstatt des Spielers (<c>werkstatt</c> oder <c>1</c>), sein Wohnhaus (<c>haus</c>) oder ein Betrieb mit Namen.</summary>
    private readonly HashSet<string> _brandVorgabe = (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--brand="))?["--brand=".Length..] ?? "")
        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet();

    /// <summary>Brennt oder schwelt es dort gerade (nach dem Ausbruch zur Spielminute <paramref name="start"/>)? Nach einem Blitzschlag brennt es so lange, wie der Kern sagt.</summary>
    private bool BrandLaeuft(string kennung, long start, long jetzt) => jetzt >= start && jetzt < FlammenEnde(kennung, start) + GlimmMinuten;

    /// <summary>Bis wann Flammen aus dem Haus schlagen, das zur Spielminute <paramref name="start"/> Feuer fing: nach einem Blitzschlag bis zum Ende im Kern, sonst <see cref="BrennMinuten"/>.</summary>
    private long FlammenEnde(string kennung, long start) => BlitzUm(kennung, start) is { } e ? e.BrandEnde : start + BrennMinuten;

    /// <summary>
    /// Zündet das Modell an (Auftrag „Feuer überall“): Flammen aus den Fenstern und aus dem Dach, Brandflecken und Glut auf dem Dach, Rauch, Funken und Licht;
    /// der Ablauf (Anfang, Vollbrand, Ausklingen, Glut) folgt den Minuten des Kerns (<see cref="BraendeAktualisieren"/>, <see cref="BrandVerlauf"/>). Die Stellen findet
    /// <c>Stadtansicht.Gebaeudebrand.cs</c> im Modell. Alles hängt an einem Knoten im Modell und geht mit ihm.
    /// </summary>
    private void BrandAnbringen(string kennung, ModellInstanz modell, long start, (List<FensterAnker> Fenster, List<DachAnker> Dach)? anker = null)
    {
        // Brennt dasselbe Modell schon, bleibt es dabei; ein neu gebautes Modell (Wohnhaus nach einer Änderung) bekommt das Feuer mit derselben Startzeit
        if (_braende.TryGetValue(kennung, out var alt) && IsInstanceValid(alt.Wurzel) && alt.Wurzel.GetParent() == modell.Wurzel) return;
        if (anker is null) // ein Haus der Zeilen hat kein eigenes Modell: Es bringt seine Anker mit (Stadtansicht.Blitzbrand.cs, ZeilenAnker)
        {
            var (min, max) = ModellUmriss(modell.Wurzel);
            if (min.X > max.X) return;
        }
        var blitz = BlitzUm(kennung, start) is not null; // Blitzschlag: mehr Fenster und Herde, größere Flammen
        var saat = kennung.Aggregate(17, (h, c) => h * 31 + c);
        var fenster = anker?.Fenster ?? FensterAnkerSuchen(modell, blitz ? 9 : 5, saat);
        var dach = anker?.Dach ?? DachAnkerSuchen(modell, blitz ? 10 : 7, saat, blitz ? 1.35f : 1f);
        var haus = Gebaeudebrand.Bauen(fenster, dach, saat);
        modell.Wurzel.AddChild(haus);
        var brand = new Brand { Wurzel = haus, Start = start, FlammenEnde = FlammenEnde(kennung, start), Haus = haus };
        _braende[kennung] = brand;
        GD.Print($"[feuer] Brand: {kennung} ab Spielminute {start} ({haus.Fenster} Fenster, {haus.Daecher} Dachstellen; Dach: {string.Join(", ", dach.Select(d => $"y {d.Punkt.Y:0.0} Neigung {Mathf.RadToDeg(Mathf.Acos(Mathf.Clamp(d.Normale.Normalized().Y, -1f, 1f))):0}°"))})");
    }
    /// <summary>Die Höhe der obersten Fläche des Modells (lokal) über der Stelle (x, z), gesucht in 2 m Umkreis; sonst <paramref name="sonst"/>.</summary>
    private static float DachHoeheBei(Node3D modell, float x, float z, float sonst)
    {
        var hoechste = float.MinValue;
        foreach (var teil in modell.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
        {
            if (Nebenteil(teil.Name.ToString()) || !teil.Visible || teil.Mesh is not { } netz) continue;
            var lage = LageUnter(modell, teil);
            for (var f = 0; f < netz.GetSurfaceCount(); f++)
                foreach (var ecke in netz.SurfaceGetArrays(f)[(int)Mesh.ArrayType.Vertex].AsVector3Array())
                {
                    var p = lage * ecke;
                    if ((p.X - x) * (p.X - x) + (p.Z - z) * (p.Z - z) < 4f && p.Y > hoechste) hoechste = p.Y;
                }
        }
        return hoechste > float.MinValue ? hoechste : sonst;
    }

    /// <summary>
    /// Der Umriss eines Modells (lokal), ohne Gerüst, Fahne, Wappen und unsichtbare Teile (andere Stufen). Mit <paramref name="abHoehe"/> nur der
    /// Teil darüber, aus den Ecken der Netze (so liegt die Mitte des Dachs über dem Haus, nicht über dem Hof).
    /// </summary>
    private static (Vector3 Min, Vector3 Max) ModellUmriss(Node3D modell, float? abHoehe = null)
    {
        var min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
        var max = -min;
        foreach (var teil in modell.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
        {
            if (Nebenteil(teil.Name.ToString()) || !teil.Visible || teil.Mesh is not { } netz) continue;
            var lage = LageUnter(modell, teil);
            if (abHoehe is not { } hoehe)
            {
                var aabb = lage * netz.GetAabb();
                min = min.Min(aabb.Position);
                max = max.Max(aabb.End);
                continue;
            }
            for (var f = 0; f < netz.GetSurfaceCount(); f++)
                foreach (var ecke in netz.SurfaceGetArrays(f)[(int)Mesh.ArrayType.Vertex].AsVector3Array())
                {
                    var p = lage * ecke;
                    if (p.Y < hoehe) continue;
                    min = min.Min(p);
                    max = max.Max(p);
                }
        }
        return (min, max);
    }

    /// <summary>
    /// Die Rußschicht eines Hauses: eine eigene Kopie der gemeinsamen Schicht (<see cref="RussSchicht"/>), deren Deckkraft der Brandgrad des Dachs
    /// (<see cref="BrandVerlauf.RussDach"/>) bestimmt – so wächst der Ruß mit dem Brand statt sofort voll da zu sein. Je Haus und Art (Stroh oder nicht) einmal.
    /// </summary>
    private StandardMaterial3D RussSchichtHaus(bool stroh, Brandgrad grad)
    {
        if (grad.Schichten.TryGetValue(stroh, out var fertig)) return fertig;
        var schicht = (StandardMaterial3D)RussSchicht(stroh).Duplicate();
        schicht.AlbedoColor = new Color(1f, 1f, 1f, grad.DachWert);
        grad.Dach.Add(g => schicht.AlbedoColor = new Color(1f, 1f, 1f, g));
        return grad.Schichten[stroh] = schicht;
    }

    /// <summary>
    /// Das rußige Dachmaterial: die Farbe dunkler, stumpf, und darüber eine zweite Schicht (<see cref="RussSchicht"/>; nicht auf Kanten und First, <see cref="Dachkante"/>): schwarzer Schleier mit großen
    /// weichen Rußwolken, Brandflecken und grauen Aschefeldern, ohne Vorzugsrichtung (Ascheschlieren 12.11.2026 entfernt, sie zeichneten senkrechte
    /// Streifen). Stroh (Wohnhäuser) wird kräftig geschwärzt: braunschwarze Grundfarbe, deckender Schleier, kaum Asche. Je Haus und Vorlage einmal; Farbe und Schicht
    /// wachsen mit dem Brandgrad des Hauses (<paramref name="grad"/>).
    /// </summary>
    private Material RussStoff(BaseMaterial3D stoff, Brandgrad grad)
    {
        if (grad.Kopien.TryGetValue((stoff.GetInstanceId(), 0), out var fertig)) return fertig;
        var stroh = Strohstoffe.Contains(stoff.ResourceName);
        var kante = Dachkante(stoff.ResourceName);
        var kopie = (BaseMaterial3D)stoff.Duplicate();
        var anteil = NeubauBrand.RussAnteil(kante, stroh);
        var rauheit = NeubauBrand.Rauheit(stoff.Roughness); // Ruß glänzt nicht
        void Farbe(float g)
        {
            kopie.AlbedoColor = stoff.AlbedoColor.Lerp(Russ, anteil * g);
            kopie.Roughness = Mathf.Lerp(stoff.Roughness, rauheit, g);
        }
        Farbe(grad.DachWert);
        grad.Dach.Add(Farbe);
        if (NeubauBrand.MitRussSchicht(kante))
        {
            var schicht = RussSchichtHaus(stroh, grad);
            kopie.NextPass = schicht;
            if (_oberflaeche?.Ableiten(kopie) is { } abgeleitet) abgeleitet.NextPass = schicht; // die Oberflächendetails zeichnen ihr abgeleitetes Material (Stadtansicht.Brandschaden.cs)
        }
        return grad.Kopien[(stoff.GetInstanceId(), 0)] = kopie;
    }

    /// <summary>
    /// Brandschaden am Dach eines Neubau-Hauses: eine Kopie seines Trim-Materials (<c>building_trim.gdshader</c> bzw. die Strohkante) mit
    /// <c>russ_tint</c> und der Rußschicht – dieselben Werte wie <see cref="RussStoff"/> (<see cref="NeubauBrand"/>), aber ohne ein Material,
    /// das die Trim-Sheets als einzelne Texturen lädt. Je Haus und Vorlage einmal (früher je Vorlage für alle Häuser; jetzt wächst der Ruß je Haus); die Kopie teilt die Texture-Arrays.
    /// </summary>
    private ShaderMaterial NeubauRussStoff(ShaderMaterial trim, string name, Brandgrad grad)
    {
        var stroh = Strohstoffe.Contains(name);
        var kante = Dachkante(name);
        var schluessel = (trim.GetInstanceId(), 1 + (stroh ? 2 : 0) + (kante ? 4 : 0));
        if (grad.Kopien.TryGetValue(schluessel, out var fertig)) return (ShaderMaterial)fertig;
        var kopie = (ShaderMaterial)trim.Duplicate();
        var anteil = NeubauBrand.RussAnteil(kante, stroh);
        void Farbe(float g) => kopie.SetShaderParameter("russ_tint", Colors.White.Lerp(Russ, anteil * g));
        Farbe(grad.DachWert);
        grad.Dach.Add(Farbe);
        // Rauheit: das Grundmaterial hatte 1 (NeubauBrand.Rauheit(1) = 1), die Rauheit des Blatts bleibt also wie sie ist
        if (NeubauBrand.MitRussSchicht(kante)) kopie.NextPass = RussSchichtHaus(stroh, grad);
        grad.Kopien[schluessel] = kopie;
        grad.Neubau.Add(kopie);
        _neubauKopien.Add(kopie);
        return kopie;
    }

    /// <summary>Mit <c>RG_DACHSTOFF=1</c>: schreibt je Dachfläche Name, Art, Shader, Override, Nächste Schicht und Werte ins Protokoll (Gegenprobe zu Dachstreifen).</summary>
    private static void DachStoffLogen(ModellInstanz modell, string wann)
    {
        foreach (var teil in modell.Wurzel.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
        {
            if (teil.Mesh is not { } netz) continue;
            for (var i = 0; i < netz.GetSurfaceCount(); i++)
            {
                if (netz.SurfaceGetMaterial(i) is not BaseMaterial3D stoff || !Dachstoffe.Contains(stoff.ResourceName)) continue;
                var over = teil.GetSurfaceOverrideMaterial(i);
                var aktiv = over ?? stoff;
                string Beschr(Material? m) => m switch
                {
                    null => "-",
                    ShaderMaterial sm => $"Shader {sm.Shader?.ResourceName ?? sm.Shader?.ResourcePath}",
                    BaseMaterial3D b => $"{b.GetType().Name} Albedo {b.AlbedoColor} rauh {b.Roughness:0.00} metall {b.Metallic:0.00} Textur {(b.AlbedoTexture is null ? "-" : "ja")} Nächste {Beschr(b.NextPass)}",
                    _ => m.GetType().Name,
                };
                GD.Print($"[dachstoff] {modell.Wurzel.Name}/{teil.Name} Fläche {i} '{stoff.ResourceName}' ({wann}): Vorlage {Beschr(stoff)}; Override {Beschr(over)}; Aktiv {Beschr(aktiv)}; Teil Override-Material {Beschr(teil.MaterialOverride)}");
            }
        }
    }

    /// <summary>
    /// Jedes Bild für jede Werkstatt: Steigen die Reparaturminuten (Kern: <see cref="Betrieb.SabotageMinuten"/>), ist gerade ein Feuer ausgebrochen;
    /// beim ersten Blick (nach dem Laden) gilt ein laufender Schaden als alter Brand (nur Ruß, keine Flammen). Mit <c>--brand</c> brennt die Werkstatt
    /// des Spielers (oder ein Betrieb mit Namen) gleich beim Start, nur in der Darstellung.
    /// </summary>
    private void WerkstattBrandPruefen(Betrieb b, BetriebsAnsicht a, long jetzt)
    {
        if (a.Modell is not { } modell) return;
        var minuten = b.SabotageMinuten;
        var neu = _sabotageGesehen.TryGetValue(b, out var vorher) && minuten > vorher;
        if (_brandVorgabe.Count > 0 && (_brandVorgabe.Remove(b.Name) || (a.Spieler && (_brandVorgabe.Remove("1") | _brandVorgabe.Remove("werkstatt")))))
            neu = true;
        _sabotageGesehen[b] = minuten;
        // Blitzschlag (Stadtansicht.Blitzbrand.cs): Der Kern kennt Beginn und Ende; nach dem Laden brennt ein laufendes Feuer weiter
        var blitz = BlitzBrandIn(b);
        if (blitz is not null && !BrandLaeuft(b.Name, blitz.Minute, jetzt)) blitz = null; // ein alter Blitz zählt nicht (ein Anschlag später im Jahr brennt mit eigener Dauer)
        if (blitz is not null && !_braende.ContainsKey(b.Name)) neu = true;
        if (neu) BrandAnbringen(b.Name, modell, blitz?.Minute ?? jetzt);
        var russ = minuten > 0 || _braende.ContainsKey(b.Name);
        if (russ != _russDach.Contains(b))
        {
            if (russ) _russDach.Add(b); else _russDach.Remove(b);
            BrandschadenSetzen(modell, russ);
        }
    }

    /// <summary>Wann das Wohnhaus eines Spielhauses zu brennen begann (Spielminute), wenn es noch instand gesetzt wird; sonst null.</summary>
    private static long? WohnhausBrandStart(Konto k, Stadtwirtschaft w, long jetzt)
    {
        if (k.WohnhausInstandBis is not { } bis || bis <= jetzt) return null;
        if (w.Blitz.WohnhausBrand(k) is { } blitz)
            return blitz.Minute; // Blitzschlag oder Übersprung (steht im Spielstand): instand gesetzt wird ab dem Ende des Feuers
        var dauer = w.Gauner.IstAktiv && w.Gauner.Daten.Wohnhaus is { } wh ? wh.Brand.InstandMinuten : Spielzeit.MinutenProTag;
        return bis - dauer;
    }

    /// <summary>
    /// Jedes Bild: Der Brand rückt in seiner Phase vor (<see cref="BrandVerlauf"/>: Anfang, Vollbrand, Ausklingen, Glut aus den Minuten des Kerns); ist alles
    /// vorbei (Brennzeit + Schwelzeit) oder das Modell neu gebaut, ist der Knoten weg.
    /// </summary>
    private void BraendeAktualisieren(long jetzt, double bruchteil)
    {
        if (_braende.Count == 0) return;
        List<string>? fertig = null;
        foreach (var (kennung, brand) in _braende)
        {
            var t = jetzt - brand.Start + (float)bruchteil;
            var brennMinuten = brand.FlammenEnde - brand.Start;
            if (!IsInstanceValid(brand.Wurzel) || t >= brennMinuten + GlimmMinuten)
            {
                (fertig ??= new()).Add(kennung);
                if (IsInstanceValid(brand.Wurzel) && brand.Wurzel.GetParent() is { } ende && _brandgrade.TryGetValue(ende.GetInstanceId(), out var endGrad))
                    endGrad.Setzen(1f, 1f); // der Schaden bleibt, auch wenn der Brandknoten verschwindet
                continue;
            }
            var stand = BrandVerlauf.Rechnen(t, brennMinuten, GlimmMinuten);
            if (stand.Phase != brand.Phase)
            {
                brand.Phase = stand.Phase;
                GD.Print($"[feuer] Brand {kennung}: {stand.Phase} (Spielminute {jetzt}, Flamme {stand.Flamme:0.00}, Glut {stand.Glut:0.00})");
            }
            brand.Flammen = stand.Flamme > 0.02f;
            brand.Haus?.Setzen(stand, _sonne.GlobalBasis.Z.Normalized());
            // Der Brandschaden (Stadtansicht.Brandschaden.cs) wächst mit dem Brand: erst Ruß aufs Dach, dann verkohlen Holz und Wände – voll am Ende des Vollbrands
            if (brand.Wurzel.GetParent() is { } modellKnoten && _brandgrade.TryGetValue(modellKnoten.GetInstanceId(), out var grad))
                grad.Setzen(BrandVerlauf.RussDach(t, brennMinuten), BrandVerlauf.Verkohlung(t, brennMinuten));
        }
        if (fertig is null) return;
        foreach (var kennung in fertig)
        {
            GD.Print($"[feuer] Brand vorbei: {kennung} ({(IsInstanceValid(_braende[kennung].Wurzel) ? "ausgebrannt" : "Modell neu gebaut")}, Spielminute {jetzt})");
            if (IsInstanceValid(_braende[kennung].Wurzel)) _braende[kennung].Wurzel.QueueFree();
            _braende.Remove(kennung);
        }
    }
    // ═════════════════════════════════════════════════════════════════════════
    //  Innenräume: Kerzen und Esse
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Das Feuer der Esse im Raum: die Flammen der Esse ohne eigenes Glutbett (das Modell hat seine Glut) und ohne Rauch (er stiege durch den Rauchfang).</summary>
    private static FeuerArt? _herdfeuer;
    private static FeuerArt Herdfeuer()
    {
        if (_herdfeuer is not null) return _herdfeuer;
        _herdfeuer = (FeuerArt)FeuerArt.Neu(FeuerVorgabe.Esse).Duplicate();
        _herdfeuer.Form = FeuerForm.Flamme;
        _herdfeuer.RauchMenge = 0f;
        _herdfeuer.Zungen = 4;
        _herdfeuer.Helligkeit = 1.1f; // im hellen Raum genügt weniger, sonst wird die Esse ein Fleck im Bloom
        return _herdfeuer;
    }

    /// <summary>
    /// Das Feuer im Kamin der Wohnstube: die Zungen bleiben über der Glut (<see cref="Kaminplan.Flammenstreuung"/>), die übrigen Herde und Essen streuen weiter.
    /// Ohne Funken im Sonderhaus (<see cref="Kaminplan.Sonderhaus"/>): sie stiegen als einzelne Flammenpunkte frei in die Luft.
    /// </summary>
    private static FeuerArt? _stubenfeuer, _stubenfeuerOhneFunken;
    private static FeuerArt Stubenfeuer(bool ohneFunken)
    {
        if (_stubenfeuer is null)
        {
            _stubenfeuer = (FeuerArt)Herdfeuer().Duplicate();
            _stubenfeuer.Zungen = Kaminplan.Flammenzungen;
            _stubenfeuer.Radius = Kaminplan.Flammenradius;
            _stubenfeuer.Hoehe = Kaminplan.Flammenhoehe;
            _stubenfeuerOhneFunken = (FeuerArt)_stubenfeuer.Duplicate();
            _stubenfeuerOhneFunken.Funken = 0;
        }
        return ohneFunken ? _stubenfeuerOhneFunken! : _stubenfeuer;
    }

    /// <summary>
    /// Die Esse der Schmiede (F5, Nutzer 09.12.2026): Sie glüht eher, als dass sie lodert – die niedrigen Flammen sind bis auf ein Flackern von 3 cm weg, es bleiben
    /// die Glut des Modells, viele Funken und das flackernde Licht (das Licht der Glut stellt der Raum).
    /// </summary>
    private static FeuerArt? _schmiedeEsse;
    private static FeuerArt SchmiedeEsse()
    {
        if (_schmiedeEsse is not null) return _schmiedeEsse;
        _schmiedeEsse = (FeuerArt)Herdfeuer().Duplicate();
        _schmiedeEsse.Bezeichnung = "Schmiedeesse";
        _schmiedeEsse.Hoehe = 0.03f;
        _schmiedeEsse.Zungen = 2;
        _schmiedeEsse.Helligkeit = 0.6f;
        _schmiedeEsse.Funken = 9;
        _schmiedeEsse.FunkenHoehe = 6f;
        _schmiedeEsse.LichtFlackern = 0.06f; // ruhiger als eine offene Flamme: Licht, Schatten und Glut des Raums folgen ihm (EssenlichtNachfuehren)
        return _schmiedeEsse;
    }

    /// <summary>Ist es der Innenraum der Schmiede (<c>schmied_innen</c>)? Nur dort gilt <see cref="SchmiedeEsse"/>.</summary>
    internal static bool IstSchmiedeRaum(string datei) => datei.Contains("schmied", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Das Feuer unter einem Kessel (Braukessel, Brennblase, Kessel des Alchimisten und des Parfumeurs): wie das Herdfeuer, aber höher und breiter, damit die Zungen
    /// den Boden des Kessels belecken und aus der normalen Spielkamera (Pixel-Look, Zoom 25 und 50) als Feuer zu erkennen sind (Nutzer 08.11.2026: vorher kaum zu sehen).
    /// </summary>
    private static FeuerArt? _kesselfeuer;
    private static FeuerArt Kesselfeuer()
    {
        if (_kesselfeuer is not null) return _kesselfeuer;
        _kesselfeuer = (FeuerArt)Herdfeuer().Duplicate();
        _kesselfeuer.Bezeichnung = "Kessel";
        _kesselfeuer.Hoehe = 0.58f;
        _kesselfeuer.Breite = 0.38f;
        _kesselfeuer.Zungen = 5;
        _kesselfeuer.Radius = 0.26f;
        _kesselfeuer.Flackern = 0.3f;
        _kesselfeuer.Helligkeit = 1.45f;
        _kesselfeuer.Toenung = new Color(1.0f, 0.9f, 0.8f);
        _kesselfeuer.Funken = 4;
        _kesselfeuer.FunkenHoehe = 3.2f;
        return _kesselfeuer;
    }

    /// <summary>Gehört das Teil zu einem Kessel, einer Brennblase oder einem Herd mit Kessel (sein Name oder der eines Elternknotens, etwa <c>Bedienung_Produktion_Kessel</c>, <c>Braukessel</c>, <c>Brennblase</c>, <c>Bedienung_Produktion_Herd</c>)?</summary>
    private static bool IstKesselTeil(Node3D wurzel, Node teil)
    {
        for (var k = teil; k is not null && k != wurzel; k = k.GetParent())
        {
            var name = k.Name.ToString();
            if (name.Contains("kessel", StringComparison.OrdinalIgnoreCase) || name.Contains("Brennblase", StringComparison.OrdinalIgnoreCase) || name.EndsWith("_Herd", StringComparison.Ordinal)) return true;
        }
        return false;
    }

    /// <summary>
    /// Der Kamin eines Wohnraums (<c>Feuer_Kamin_</c> der Bibliothek, Stufe 1 und 2): ohne Rauch. Die Vorgabe <see cref="FeuerVorgabe.Kamin"/> ist der Schornsteinrauch im Freien (Ballen des
    /// gemeinsamen <see cref="Kaminrauch"/>, Höhe und Breite der Art zählen dort nicht) und füllte den ganzen Raum der Bibliothek mit grauem Nebel (Klicktest 17.11.2026); die Glut zeichnet das
    /// Modell selbst, und der Rauch stiege durch den Rauchfang (wie bei der Esse, <see cref="Herdfeuer"/>). Die Bibliothek der Stufe 3 hat keinen Kamin und keinen Rauch.
    /// </summary>
    private static FeuerArt? _raumkamin;
    private static FeuerArt Raumkamin()
    {
        if (_raumkamin is not null) return _raumkamin;
        _raumkamin = (FeuerArt)FeuerArt.Neu(FeuerVorgabe.Kamin).Duplicate();
        _raumkamin.Bezeichnung = "Kamin im Wohnraum";
        _raumkamin.RauchMenge = 0f;
        return _raumkamin;
    }

    /// <summary>Das Feuer eines Kamins im Raum: mittelgroß, mit drei Zungen über dem Glutbett, ein paar Funken und nur einem Hauch Rauch (der Rauch steigt durch den Rauchfang).</summary>
    private static FeuerArt? _kaminfeuer;
    private static FeuerArt Kaminfeuer()
    {
        if (_kaminfeuer is not null) return _kaminfeuer;
        _kaminfeuer = (FeuerArt)FeuerArt.Neu(FeuerVorgabe.Feuerkorb).Duplicate();
        _kaminfeuer.Bezeichnung = "Kamin im Raum";
        _kaminfeuer.Hoehe = 0.62f;
        _kaminfeuer.Breite = 0.36f;
        _kaminfeuer.Zungen = 3;
        _kaminfeuer.Radius = 0.15f;
        _kaminfeuer.Helligkeit = 1.25f;
        _kaminfeuer.Funken = 3;
        _kaminfeuer.FunkenHoehe = 2.2f;
        _kaminfeuer.RauchMenge = 0.12f; // nur ein Hauch, die Luft im Raum soll klar bleiben
        _kaminfeuer.RauchHoehe = 1.3f;
        _kaminfeuer.RauchBreite = 0.4f;
        _kaminfeuer.RauchSchichten = 1;
        return _kaminfeuer;
    }

    /// <summary>
    /// Die Kegelflammen im Glutmaterial der Räume (die Kamine der Wachstube, der Schänke und der Geldleihe: fünf bis sechs Kegel von 0,13–0,15 m Breite und 0,3–0,47 m Höhe, und die Kerzenflammen) ersetzt das Spiel durch echtes
    /// Feuer: Sie werden aus dem Netz herausgenommen (ganze Netze nur unsichtbar), und aus jeder Gruppe wird die Mitte des Kamins gemerkt (Ort im Raum des Modells, Höhe des Glutbetts).
    /// Muss vor <see cref="InnenModellStoffe"/> laufen, weil ein neues Netz die Überschreibung der Materialien neu anfängt.
    /// </summary>
    private sealed record Altflammen(List<(Vector3 Ort, MeshInstance3D Teil)> Kamine, List<(Vector3 Ort, float Hoehe, MeshInstance3D Teil)> Kerzen, List<(Vector3 Ort, float Breite, MeshInstance3D Teil)> Loecher,
        List<(Vector3 Ort, MeshInstance3D Teil, Laternenstellung? Neu)> Laternen);

    private static Altflammen KegelflammenErsetzen(Node3D wurzel, string datei)
    {
        var alt = new Altflammen(new(), new(), new(), new());
        foreach (var teil in wurzel.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
        {
            if (teil.Mesh is not { } netz) continue;
            for (var i = 0; i < netz.GetSurfaceCount(); i++)
            {
                if (netz.SurfaceGetMaterial(i)?.ResourceName != "Glut") continue;
                var teile = Bauteile(netz, i, Transform3D.Identity);
                var kegel = teile.Where(IstKegelflamme).ToList();
                var kerzen = teile.Where(IstKerzenflamme).ToList();
                var loecher = teile.Where(IstFeuerloch).ToList();
                var scheiben = teile.Where(IstLaternenscheibe).ToList();
                if (kegel.Count + kerzen.Count + loecher.Count + scheiben.Count == 0) continue;
                if (kegel.Count > 0)
                {
                    var mitte = kegel.Aggregate(Vector3.Zero, (summe, k) => summe + k.Mitte) / kegel.Count;
                    alt.Kamine.Add((new Vector3(mitte.X, kegel.Min(k => k.Min.Y), mitte.Z), teil));
                }
                foreach (var k in kerzen) alt.Kerzen.Add((new Vector3(k.Mitte.X, k.Max.Y - Mathf.Min(k.Groesse.Y, 0.075f), k.Mitte.Z), k.Groesse.Y, teil)); // der Kegel steht auf dem Docht, die echte Flamme sitzt in seiner Spitze (höchstens 7,5 cm, die Stümpfe der Gildenhalle sind höher)
                foreach (var l in loecher)
                {
                    // die Flamme steht vor der Öffnung, auf ihrer Unterkante
                    var vorn = l.Groesse.X < l.Groesse.Z ? new Vector3(Mathf.Sign(l.Normale.X), 0, 0) : new Vector3(0, 0, Mathf.Sign(l.Normale.Z));
                    alt.Loecher.Add((new Vector3(l.Mitte.X, l.Min.Y + 0.02f, l.Mitte.Z) + vorn * 0.05f, Mathf.Max(l.Groesse.X, l.Groesse.Z), teil));
                }
                // Laternen: vier senkrechte Scheiben (0,16 × 0,23 m, ohne Deckel und Boden) um eine Mitte; an ihre Stelle kommt das Modell der Raumlaterne (Stadtansicht.Raumlaternen.cs).
                // Fehlt es, werden sie durchscheinendes Horn, die Flamme steht darin
                var laternen = LaternenGruppen(scheiben);
                var laternenScheiben = laternen.SelectMany(l => l.Scheiben).ToList();
                var neu = laternen.Count > 0 && Modell(Raumlaternen.Modell) is not null;
                var weg = kegel.Concat(kerzen).Concat(neu ? laternenScheiben : new()).ToList();
                var rest = NetzOhneBauteile(netz, i, weg, (loecher, Glutreste()), (neu ? new() : laternenScheiben, Laternenglas()));
                if (neu && rest is not null) rest = LaternenrahmenEntfernen(rest, laternen, teil, alt, datei[(datei.LastIndexOf('/') + 1)..]);
                else foreach (var l in laternen) alt.Laternen.Add((new Vector3(l.Mitte.X, l.MinY + 0.03f, l.Mitte.Z), teil, null));
                if (rest is null) teil.Visible = false; // das ganze Netz bestand aus Kegeln (Teil „Flammen“)
                else teil.Mesh = rest;
                break; // ein Glut-Material je Netz
            }
        }
        return alt;
    }

    /// <summary>Eine Scheibe einer Laterne im Raum (Maße in <see cref="Raumlaternen"/>).</summary>
    private static bool IstLaternenscheibe(Bauteil b) => Raumlaternen.IstScheibe(b.Groesse.X, b.Groesse.Y, b.Groesse.Z);

    /// <summary>Eine Laterne aus mindestens drei Scheiben gleicher Höhe, die um dieselbe Mitte stehen: ihre Mitte, Unterkante und die Scheiben.</summary>
    private sealed record RaumLaterne(Vector3 Mitte, float MinY, List<Bauteil> Scheiben);

    private static List<RaumLaterne> LaternenGruppen(List<Bauteil> scheiben)
    {
        var gruppen = new List<List<Bauteil>>();
        foreach (var b in scheiben)
        {
            var gruppe = gruppen.FirstOrDefault(g => Raumlaternen.Zusammen(g[0].Mitte.X - b.Mitte.X, g[0].Mitte.Y - b.Mitte.Y, g[0].Mitte.Z - b.Mitte.Z));
            if (gruppe is null) gruppen.Add(new List<Bauteil> { b });
            else gruppe.Add(b);
        }
        return gruppen.Where(g => g.Count >= 3).Select(g =>
        {
            var mitte = g.Aggregate(Vector3.Zero, (summe, b) => summe + b.Mitte) / g.Count;
            return new RaumLaterne(mitte, g.Min(b => b.Min.Y), g);
        }).ToList();
    }

    private static StandardMaterial3D? _laternenglas;

    /// <summary>
    /// Das Horn einer Raumlaterne: durchscheinend (die Flamme dahinter ist zu sehen), warm getönt; die Emission stellt der Raum mit der Arbeit
    /// (<see cref="ModellRaumDaten.Laternenglas"/>), bei der Arbeit ein sanfter Schein, sonst dunkles Horn.
    /// </summary>
    private static StandardMaterial3D Laternenglas() => _laternenglas ??= new StandardMaterial3D
    {
        ResourceName = "Laternenglas", AlbedoColor = new Color(0.55f, 0.38f, 0.18f, 0.42f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        Roughness = 0.5f, EmissionEnabled = true, Emission = new Color(1f, 0.62f, 0.25f), EmissionEnergyMultiplier = 0f,
    };

    /// <summary>Ein Kegel der alten Flammen: 0,10–0,20 m breit und tief, 0,25–0,60 m hoch, die Spitze nach oben.</summary>
    private static bool IstKegelflamme(Bauteil b)
    {
        var g = b.Groesse;
        return g.X is >= 0.1f and <= 0.2f && g.Z is >= 0.1f and <= 0.2f && g.Y is >= 0.25f and <= 0.6f && b.Normale.Y > 0.5f;
    }

    /// <summary>Die Flamme einer Kerze im Modell: ein Kegel von höchstens 0,1 m Breite und 0,03–0,22 m Höhe (die Stümpfe der Gildenhalle sind bis 0,2 m hoch).</summary>
    private static bool IstKerzenflamme(Bauteil b)
    {
        var g = b.Groesse;
        return g.X <= 0.1f && g.Z <= 0.1f && Mathf.Min(g.X, g.Z) > 0.01f && g.Y is >= 0.03f and <= 0.22f;
    }

    /// <summary>Eine senkrechte Glutfläche von 0,2–0,4 m: die Öffnung eines Ofens (Brauofen, Brennblase, Laborkessel, Athanor, Kerzenzieher, Leimtopf), hinter der jetzt eine Flamme brennt.</summary>
    private static bool IstFeuerloch(Bauteil b)
    {
        var g = b.Groesse;
        return Mathf.Min(g.X, g.Z) < 0.01f && Mathf.Max(g.X, g.Z) is >= 0.2f and <= 0.4f && g.Y is >= 0.18f and <= 0.4f;
    }

    private static StandardMaterial3D? _glutreste;

    /// <summary>Der Grund einer Ofenöffnung: dunkle Glut ohne Wechsel (die helle gelbe Fläche der Modelle übertönte die Flamme davor).</summary>
    private static StandardMaterial3D Glutreste() => _glutreste ??= new StandardMaterial3D
    {
        ResourceName = "Glutreste", AlbedoColor = new Color(0.10f, 0.04f, 0.02f), EmissionEnabled = true, Emission = new Color(1f, 0.28f, 0.05f), EmissionEnergyMultiplier = 0.45f,
    };

    /// <summary>
    /// Eine Kopie des Netzes ohne die Dreiecke dieser Teile in der Fläche <paramref name="flaeche"/>; die <paramref name="umlegen"/>-Teile kommen je Gruppe als eigene
    /// Fläche mit ihrem Stoff dazu (sie bleiben sichtbar, nur anders). Null, wenn nichts übrig bleibt.
    /// </summary>
    private static ArrayMesh? NetzOhneBauteile(Mesh netz, int flaeche, List<Bauteil> weg, params (List<Bauteil> Teile, Material Stoff)[] umlegen)
    {
        var umgelegt = new Godot.Collections.Array?[umlegen.Length];
        var kopie = new ArrayMesh();
        for (var i = 0; i < netz.GetSurfaceCount(); i++)
        {
            var felder = netz.SurfaceGetArrays(i);
            if (i == flaeche)
            {
                var ecken = felder[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                var alt = felder[(int)Mesh.ArrayType.Index].VariantType == Variant.Type.Nil ? Enumerable.Range(0, ecken.Length).ToArray() : felder[(int)Mesh.ArrayType.Index].AsInt32Array();
                var neu = new List<int>(alt.Length);
                var verschoben = umlegen.Select(_ => new List<int>()).ToArray();
                bool Drin(List<Bauteil> liste, Vector3 p) => liste.Any(b => p.X >= b.Min.X - 0.002f && p.X <= b.Max.X + 0.002f && p.Y >= b.Min.Y - 0.002f && p.Y <= b.Max.Y + 0.002f && p.Z >= b.Min.Z - 0.002f && p.Z <= b.Max.Z + 0.002f);
                for (var d = 0; d + 2 < alt.Length; d += 3)
                {
                    var p = ecken[alt[d]];
                    if (Drin(weg, p)) continue;
                    var gruppe = Array.FindIndex(umlegen, u => Drin(u.Teile, p));
                    var ziel = gruppe >= 0 ? verschoben[gruppe] : neu;
                    ziel.Add(alt[d]); ziel.Add(alt[d + 1]); ziel.Add(alt[d + 2]);
                }
                for (var g = 0; g < verschoben.Length; g++)
                {
                    if (verschoben[g].Count == 0) continue;
                    umgelegt[g] = (Godot.Collections.Array)felder.Duplicate();
                    umgelegt[g]![(int)Mesh.ArrayType.Index] = verschoben[g].ToArray();
                }
                if (neu.Count == 0) continue;
                felder[(int)Mesh.ArrayType.Index] = neu.ToArray();
            }
            kopie.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, felder);
            kopie.SurfaceSetMaterial(kopie.GetSurfaceCount() - 1, netz.SurfaceGetMaterial(i));
        }
        for (var g = 0; g < umgelegt.Length; g++)
        {
            if (umgelegt[g] is not { } felder) continue;
            kopie.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, felder);
            kopie.SurfaceSetMaterial(kopie.GetSurfaceCount() - 1, umlegen[g].Stoff);
        }
        return kopie.GetSurfaceCount() == 0 ? null : kopie;
    }

    /// <summary>
    /// Echte Flammen in einem Raummodell (<see cref="Feuer"/>, dieselben wie bei Fackeln und Feuerkörben), alle ohne eigenes Licht – die Räume haben ihre Glut-Lichter:
    /// <list type="bullet">
    /// <item>Kamine (<paramref name="kamine"/> aus <see cref="KegelflammenErsetzen"/>): ein mittleres Feuer auf dem Glutbett.</item>
    /// <item>Kerzen: Die Kerzen der Modelle haben eine kleine Flamme aus dem Material „Glut“ (ein Kegel von 3–13 cm auf dem Wachs, auch die Stümpfe der Gildenhalle); auf jeden setzt das Spiel
    /// eine Kerzenflamme (<see cref="FeuerVorgabe.Kerze"/>).</item>
    /// <item>Essen und Herde: Über einer flachen Glut (Esse der Schmiede und der zweiten Esse ab Stufe 2, Herd der Schänke, Feuerstelle unter dem Kessel) brennen niedrige Flammen mit Funken.</item>
    /// <item>Feuerlöcher: Die senkrechten Glutflächen von 0,2–0,4 m (Ofen unter Braukessel, Brennblase, Laborkessel, Athanor, Kerzenzieher, Leimtopf) bekommen eine kleine Flamme davor.</item>
    /// </list>
    /// Sie brennen, wenn die Glut glüht (<see cref="ModellRaumDaten.Glueht"/>); der Kamin eines immer brennenden Raums (<paramref name="dauerfeuer"/>, Geldleihe) immer.
    /// <paramref name="immer"/>: alles brennt ständig (der Ratssaal während der Sitzung).
    /// </summary>
    private void InnenFlammenAnlegen(ModellRaumDaten md, Node3D wurzel, string datei, bool dauerfeuer, Altflammen alt, bool immer = false)
    {
        int kerzen = 0, essen = 0, loecher = 0, laternen = 0;
        void Einhaengen(Feuer flamme, MeshInstance3D teil, Vector3 ort, bool ruhend)
        {
            // Im Raum blickt die Kamera nur leicht von oben: aufrecht stehende Flammen (nur um die Hochachse gedreht), sonst neigt sich die Fläche
            // nach vorn und legt sich vor eine Figur, die vor der Esse steht
            flamme.Ausrichtung = FeuerAusrichtung.Hochachse;
            flamme.Name = "Flamme";
            flamme.Visible = immer || ruhend || md.Glueht;
            if (teil.Name.ToString() == "Flammen")
            {
                // das Teil „Flammen“ bewegt die Animation des Raums: das Feuer hängt am Modell, nicht an ihm
                flamme.Position = LageImModell(wurzel, teil) * ort;
                wurzel.AddChild(flamme);
            }
            else
            {
                flamme.Position = ort;
                teil.AddChild(flamme);
            }
            if (!immer && !ruhend) md.Flammen.Add(flamme);
        }

        var kamine = alt.Kamine;
        // Kamine: ein mittleres Feuer an der Stelle der alten Kegel
        for (var k = 0; k < kamine.Count; k++)
        {
            var flamme = Feuer.Neu(FeuerVorgabe.Feuerkorb, false, (Streuung(k + 11, 5) & 0xFFFF) / 65535f);
            flamme.Art = Kaminfeuer();
            Einhaengen(flamme, kamine[k].Teil, kamine[k].Ort, dauerfeuer);
        }
        // Kerzen: eine Kerzenflamme auf jedem Docht
        foreach (var (kerzenOrt, kerzenHoehe, kerzenTeil) in alt.Kerzen)
        {
            var flamme = Feuer.Neu(FeuerVorgabe.Kerze, false, (Streuung(kerzen + 7, (int)(kerzenOrt.X * 1000)) & 0xFFFF) / 65535f, Mathf.Clamp(kerzenHoehe / 0.065f, 0.8f, 1.5f));
            Einhaengen(flamme, kerzenTeil, kerzenOrt, false);
            kerzen++;
        }

        // Feuerlöcher: eine Flamme in der Öffnung, so breit wie sie
        foreach (var (lochOrt, lochBreite, lochTeil) in alt.Loecher)
        {
            var kessel = IstKesselTeil(wurzel, lochTeil);
            var flamme = Feuer.Neu(FeuerVorgabe.Esse, false, (Streuung(loecher + 5, 33) & 0xFFFF) / 65535f, Mathf.Clamp(lochBreite / (kessel ? 0.26f : 0.22f), 0.7f, 1.5f));
            flamme.Art = kessel ? Kesselfeuer() : Herdfeuer();
            Einhaengen(flamme, lochTeil, lochOrt, false);
            loecher++;
        }

        // Laternen: das Modell der Raumlaterne mit einer Kerzenflamme; ohne Modell ein Flämmchen im Horn (wie die Handlaternen der Stadt). Beides brennt wie die Glut
        foreach (var (laternenOrt, laternenTeil, neu) in alt.Laternen)
        {
            if (neu is { } stellung && RaumlaterneBauen(stellung, md) is { } laterne)
            {
                laterne.Position = laternenOrt;
                laternenTeil.AddChild(laterne);
                var kerze = Feuer.Neu(FeuerVorgabe.Kerze, false, (Streuung(laternen + 13, (int)(laternenOrt.X * 1000)) & 0xFFFF) / 65535f, 0.85f);
                kerze.Ausrichtung = FeuerAusrichtung.Hochachse;
                kerze.Name = "Kerzenflamme";
                kerze.Visible = immer || md.Glueht;
                laterne.GetNode<Node3D>("Flamme").AddChild(kerze);
                if (!immer) md.Flammen.Add(kerze);
                laternen++;
                continue;
            }
            var flamme = Feuer.Neu(FeuerVorgabe.Laterne, false, (Streuung(laternen + 13, (int)(laternenOrt.X * 1000)) & 0xFFFF) / 65535f, 1.2f);
            Einhaengen(flamme, laternenTeil, laternenOrt, false);
            laternen++;
        }

        foreach (var teil in wurzel.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
        {
            if (teil.Mesh is not { } netz) continue;
            for (var i = 0; i < netz.GetSurfaceCount(); i++)
            {
                if (netz.SurfaceGetMaterial(i)?.ResourceName != "Glut") continue;
                foreach (var b in Bauteile(netz, i, Transform3D.Identity))
                {
                    var g = b.Groesse;
                    Feuer? flamme = null;
                    var ort = Vector3.Zero;
                    var flach = g.Y < 0.12f && Mathf.Min(g.X, g.Z) is >= 0.4f and <= 2f && Mathf.Max(g.X, g.Z) <= 2.2f && b.Normale.Y > 0.7f;
                    if (flach && !AmKamin(kamine, wurzel, teil, b))
                    {
                        // Glutbett einer Esse oder eines Herds: niedrige Flammen über der Mitte
                        var kessel = IstKesselTeil(wurzel, teil);
                        flamme = Feuer.Neu(FeuerVorgabe.Esse, false, (Streuung(essen + 3, 77) & 0xFFFF) / 65535f, Mathf.Clamp(Mathf.Min(g.X, g.Z) / 0.75f, 0.9f, kessel ? 1.35f : 1.25f));
                        flamme.Art = kessel ? Kesselfeuer() : IstSchmiedeRaum(datei) ? SchmiedeEsse() : Herdfeuer();
                        ort = new Vector3(b.Mitte.X, b.Max.Y + (kessel ? 0.07f : 0f), b.Mitte.Z); // unter dem Kessel liegt Holz auf der Glut: die Zungen beginnen darüber
                        essen++;
                    }
                    if (flamme is null) continue;
                    Einhaengen(flamme, teil, ort, false);
                }
            }
        }
        if (kamine.Count + kerzen + essen + loecher + laternen > 0) GD.Print($"[feuer] Raum {datei}: {kamine.Count} Kamine, {kerzen} Kerzen, {essen} Essen, {loecher} Feuerlöcher, {laternen} Laternen mit Flamme");
    }

    /// <summary>Liegt das flache Glutbett am Fuß eines Kamins (höchstens 0,8 m neben seiner Mitte)? Dann brennt dort das Kaminfeuer und keine Esse.</summary>
    private static bool AmKamin(List<(Vector3 Ort, MeshInstance3D Teil)> kamine, Node3D wurzel, MeshInstance3D teil, Bauteil b)
    {
        var ort = LageImModell(wurzel, teil) * b.Mitte;
        foreach (var (kaminOrt, kaminTeil) in kamine)
        {
            var k = LageImModell(wurzel, kaminTeil) * kaminOrt;
            if (new Vector2(ort.X - k.X, ort.Z - k.Z).Length() < 0.8f && Mathf.Abs(ort.Y - k.Y) < 0.8f) return true;
        }
        return false;
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Einstieg
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Jedes Bild aus <see cref="Aktualisieren"/>: Kaminrauch und brennende Häuser.</summary>
    private void FeuerAktualisieren(Stadtwirtschaft w, Spielzeit zeit, double bruchteil, double delta)
    {
        KamineAktualisieren(w, zeit, zeit.UhrzeitInMinuten + (float)bruchteil, delta);
        BraendeAktualisieren(zeit.VergangeneMinuten, bruchteil);
    }
}
