using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Die sechs Marktstände und zwei Verkaufswagen auf dem Platz mit Ringfahrbahn (Heumarkt) – ein Teil der <c>partial class Stadtansicht</c>. Orte und Sperrflächen stehen in
/// <see cref="Marktstandplan"/>, Modelle und Punkte in <c>requisiten/marktstand/*.glb</c> (<c>docs/architektur/modelle.md</c>). Die übrigen Marktplätze behalten die
/// Stände aus <c>marktstaende.glb</c> (Stadtansicht.Markt.cs).
///
/// Zeichnen: Gestell, Tisch und Tritt eines Stands sind ein Netz. Alles andere hängt an Punkten; gleiche Stücke des ganzen Platzes zeichnet je ein MultiMesh
/// (<see cref="Standbuendel"/>), nah das volle Netz, fern seine einfache Form, ganz fern nichts. Den Schatten wirft immer die einfache Form, und nur von großen Stücken.
/// </summary>
public partial class Stadtansicht
{
    private const string StandOrdner = "requisiten/marktstand/";

    /// <summary>Alle gleichen Stücke des Platzes: ein Netz nah, eins fern, dazu, an welchen Ständen sie gerade liegen.</summary>
    private sealed class Standbuendel
    {
        public required MultiMeshInstance3D Nah { get; init; }
        public required MultiMeshInstance3D Fern { get; init; }
        /// <summary>Sichtweite aus den Metadaten; 0 = nie ausblenden.</summary>
        public required float Sicht { get; init; }
        public required bool Schatten { get; init; }
        public Transform3D NetzNah { get; init; }
        public Transform3D NetzFern { get; init; }
        public int Hoechstens { get; set; }
        public HashSet<Neustand> Staende { get; } = new();
        public Marktstandplan.Stufe? Stufe { get; set; }
        public int Anzahl { get; set; }
    }

    /// <summary>Ein Stück an einem Punkt des Stands: was es offen und was es geschlossen (nachts, ausverkauft) zeigt.</summary>
    private sealed record Standstueck(Transform3D Lage, Standbuendel[] Offen, Standbuendel[] Leer, string? Ware, int Rang, bool IstWare, float Hebung);

    /// <summary>Was die Ansicht von einem neuen Stand zusätzlich braucht (<see cref="StandAnsicht.Neu"/>).</summary>
    private sealed class Neustand
    {
        public required Marktstandplan.Stand Plan { get; init; }
        public required Vector3 Mitte { get; init; }
        public List<Standstueck> Stuecke { get; } = new();
        /// <summary>Die Punkte je Ware in der Reihenfolge, in der sie sich füllen.</summary>
        public Dictionary<string, List<int>> Punkte { get; } = new();
        public MeshInstance3D? Gestell { get; set; }
        public MeshInstance3D? GestellFern { get; set; }
        public MeshInstance3D? Plane { get; set; }
        public Feuer? Kochfeuer { get; set; }
        public bool Offen { get; set; }
        /// <summary>Verkäufer am Wagen: Stand der Folge an der Leiter (<see cref="Wagengang"/>), die Stelle vor der Leiter und sein Platz im Wagen.</summary>
        public float Gang { get; set; } = -1;
        public Vector3 VorLeiter { get; set; }
        /// <summary>Nur die Leiter: zu sehen, solange der Verkäufer bei geschlossenen Klappen hinein- oder herausgeht.</summary>
        public MeshInstance3D? Leiter { get; set; }
        public Vector3 Wegrichtung { get; set; }
        public Vector3 Innen { get; set; }
        public float BlickInnen { get; set; }
        public float BlickLeiter { get; set; }
        public float Gesetzt { get; set; } = 1;
        public HashSet<Node> MitRaster { get; } = new();
    }

    private readonly Dictionary<(string Modell, string Knoten), Standbuendel> _standbuendel = new();
    private Node3D? _standware;
    private float _standBildhoehe = -1;
    /// <summary>Was in diesem Jahr je Ware auf den Markt kommt; null, solange keine Partie läuft (dann liegt alles aus).</summary>
    private Dictionary<string, double>? _marktangebot;
    /// <summary>Die Sperrflächen der neuen Stände für Leute (<c>Leute</c>) und Karren.</summary>
    private readonly List<(MarktplatzAnsicht Platz, Marktflaeche.Rechteck Flaeche, bool Leute)> _standSperren = new();

    // ═════════════════════════════════════════════════════════════════════════
    //  Aufbau
    // ═════════════════════════════════════════════════════════════════════════

    private void NeueStaendeAufbauen(MarktplatzAnsicht platz)
    {
        _standware = new Node3D { Name = "Standware", Position = platz.Mitte + new Vector3(0, platz.Hoehe, 0) };
        AddChild(_standware);
        for (var i = 0; i < Marktstandplan.Staende.Length; i++) NeuerStand(Marktstandplan.Staende[i], i, platz);
        foreach (var b in _standbuendel.Values)
            foreach (var m in new[] { b.Nah, b.Fern })
            {
                m.Multimesh.InstanceCount = b.Hoechstens;
                m.Multimesh.VisibleInstanceCount = 0;
            }
        foreach (var stand in _marktstaende)
        {
            stand.Gezeigt = stand.Neu is null ? stand.Gezeigt : "";
            StandZeigen(stand, true);
        }
        GD.Print($"Markt {platz.Name}: {Marktstandplan.Staende.Length} Stände, {_standbuendel.Count} verschiedene Stücke an {_marktstaende.Sum(s => s.Neu?.Stuecke.Count ?? 0)} Punkten");
    }

    private void NeuerStand(Marktstandplan.Stand plan, int nummer, MarktplatzAnsicht platz)
    {
        if (Modell(StandOrdner + plan.Modell) is not { } szene) return;
        var vorlage = szene.Instantiate<Node3D>();
        var punkte = vorlage.GetChildren().OfType<Node3D>().Where(k => k is not MeshInstance3D).ToDictionary(k => k.Name.ToString(), k => (Lage: k.Transform, Daten: Standdaten(k)));
        var drehung = platz.Lage.Basis.Orthonormalized();
        var lage = new Transform3D(drehung * new Basis(Vector3.Up, -Mathf.DegToRad(plan.Grad)), platz.Mitte + drehung * new Vector3(plan.X, 0, plan.Z));
        System.Numerics.Vector2 InStadt(System.Numerics.Vector2 p) { var w = platz.Mitte + drehung * new Vector3(p.X, 0, p.Y); return new(w.X, w.Z); }
        foreach (var r in Marktstandplan.Sperren(plan, InStadt)) _standSperren.Add((platz, r, true));
        if (plan.Wagen) _standSperren.Add((platz, Marktstandplan.Sperren(plan, InStadt, mitTritt: true).Last(), false));
        foreach (var r in Marktstandplan.Sperren(plan, InStadt)) // Kreise für die Suche freier Punkte (FreierPunktAufDemMarkt)
        {
            var n = Mathf.Max(1, Mathf.CeilToInt(r.HalbU / r.HalbV));
            for (var i = 0; i < n; i++)
            {
                var u = r.HalbU * ((2 * i + 1f) / n - 1);
                _marktHindernisse.Add((new Vector3(r.X + r.Ux * u, 0, r.Z + r.Uz * u), new Vector2(r.HalbU / n, r.HalbV).Length()));
            }
        }
        // Höhe: der Tischstand auf dem höchsten Boden unter seinem Gestell, der Wagen auf dem höchsten Boden unter seinen vier Rädern
        lage.Origin = lage.Origin with { Y = Standhoehe(plan, lage, punkte, platz) };

        var wurzel = new Node3D { Name = "Stand_" + plan.Modell, Transform = lage };
        AddChild(wurzel);
        var neu = new Neustand { Plan = plan, Mitte = lage.Origin };
        var stand = new StandAnsicht { Wurzel = wurzel, Platz = platz, Neu = neu };
        var aussehen = AussehenAusNummer((nummer + 7 * platz.Nummer) * 5 + 2, schuerze: true);
        var klein = aussehen.Volk is Volk.Zwerg or Volk.Halbling;

        // Gestell, Tisch und Tritt: ein Netz je Stand, die Füße am Hang verlängert
        MeshInstance3D? Teil(string name, params string[] knoten)
        {
            var netze = knoten.Select(k => vorlage.GetNodeOrNull<MeshInstance3D>(k)).Where(k => k?.Mesh is ArrayMesh).Select(k => (Netz: (ArrayMesh)k!.Mesh, k.Transform)).ToList();
            if (netze.Count == 0) return null;
            var netz = Verschmolzen(netze);
            if (platz.Boden is { } boden && HangNetz(netz, lage, boden, ganz: false) is { } gestreckt) netz = gestreckt;
            var teil = new MeshInstance3D { Name = name, Mesh = netz };
            wurzel.AddChild(teil);
            return teil;
        }
        if (!plan.Wagen)
        {
            neu.Gestell = Teil("Gestell", klein ? new[] { "Gestell", "Tisch", "Tritt" } : new[] { "Gestell", "Tisch" });
            neu.GestellFern = Teil("Stand_Fern", klein ? new[] { "Stand_Fern", "Tritt_Fern" } : new[] { "Stand_Fern" });
            neu.Plane = Teil("Plane", "Plane");
            if (neu.Gestell is { } g) g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        }

        // Behälter am Boden zuerst: Was darauf oder darin liegt, folgt ihnen am Hang
        var traeger = new List<(Transform3D ImStand, Aabb Mass, Transform3D Lage)>();
        foreach (var (name, (imStand, daten)) in punkte.OrderBy(p => p.Key.StartsWith("Lager_") && p.Value.Lage.Origin.Y < 0.05f ? 0 : 1).ThenBy(p => p.Key, StringComparer.Ordinal))
        {
            if (Text(daten, "modell") is not { } modell || Ja(daten, "nur_hang") && platz.Boden is null || Ja(daten, "nur_tritt") && !klein) continue;
            var sicht = Ja(daten, "immer_zeigen") ? 0 : Zahl(daten, "sicht_m");
            var schatten = sicht is 0 or >= 45;
            Standbuendel[] Buendel(string? knoten) => (knoten ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(k => BuendelFuer(modell, k, Text(daten, "modell_fern") ?? modell, Text(daten, "knoten_fern") ?? k + "_Fern", sicht, schatten)).OfType<Standbuendel>().ToArray();
            var istWare = name.StartsWith("Ware_");
            var offen = Buendel(Text(daten, "knoten"));
            var leer = istWare ? System.Array.Empty<Standbuendel>() : Buendel(Text(daten, "knoten_leer"));
            if (offen.Length == 0) continue;
            var mass = offen[0].NetzNah * offen[0].Nah.Multimesh.Mesh.GetAabb();
            var ort = PunktLage(imStand, mass, lage, platz, Ja(daten, "am_boden"), plan.Wagen, traeger, eben: Text(daten, "knoten") == "Kundentritt");
            if (!plan.Wagen && imStand.Origin.Y < 0.05f && Text(daten, "knoten") is "Karren" or "Fass_Offen" or "Korb" or "Kessel") traeger.Add((imStand, mass, ort));
            var ware = istWare ? Marktstandplan.WareVon(name) : null;
            if (istWare && ware is null) GD.PushError($"Marktstand {plan.Modell}: zu {name} gehört keine Ware (Marktstandplan.WareVon)");
            foreach (var b in offen.Concat(leer).Distinct())
            {
                b.Hoechstens++;
                b.Staende.Add(neu);
            }
            neu.Stuecke.Add(new Standstueck(ort, offen, leer, ware?.Ware ?? Marktstandplan.BehaelterWare(Text(daten, "ware")), ware?.Rang ?? 0, istWare, Zahl(daten, "hebung_plane_m")));
        }
        foreach (var gruppe in neu.Stuecke.Select((s, i) => (s, i)).Where(x => x.s is { IstWare: true, Ware: not null }).GroupBy(x => x.s.Ware!))
            neu.Punkte[gruppe.Key] = gruppe.OrderBy(x => x.s.Rang).Select(x => x.i).ToList();

        // Das Feuer unter dem Kessel, mit Rauch; es brennt nur, solange gekocht wird
        if (punkte.TryGetValue("Platz_Feuer", out var feuer))
        {
            var flamme = Feuer.Neu(FeuerVorgabe.Esse, false, 0.37f);
            flamme.Art = Kesselfeuer();
            flamme.Aussen = true;
            flamme.Sorte = RauchSorte.Wohnhaus;
            flamme.Position = PunktLage(feuer.Lage, new Aabb(), lage, platz, false, false, traeger).Origin;
            AddChild(flamme);
            neu.Kochfeuer = flamme;
        }

        // Kunden: am Wagen stehen Zwerge und Halblinge auf dem Tritt, alle anderen auf dem Pflaster
        var tritt = TrittHoehe(lage, platz);
        foreach (var (name, (imStand, _)) in punkte.Where(p => p.Key.StartsWith("Platz_Kunde")).OrderBy(p => p.Key, StringComparer.Ordinal))
        {
            var kunde = lage * imStand;
            var stufe = imStand.Origin.Y;
            var ort = kunde.Origin with { Y = stufe > 0 ? tritt + stufe : platz.HoeheBei(kunde.Origin.X, kunde.Origin.Z) };
            stand.Kunden.Add(_marktstellen.Count);
            _marktstellen.Add(new Marktstelle(ort, StandBlick(kunde), "Stehen", Stand: _marktstaende.Count)
            {
                Platz = platz, Art = Marktbummel.Art.Stand, Stufe = stufe,
                Fuer = !plan.Wagen ? null : name switch { "Platz_Kunde_Zwerg" => v => v == Volk.Zwerg, "Platz_Kunde_Halbling" => v => v == Volk.Halbling, _ => v => v is not (Volk.Zwerg or Volk.Halbling) },
            });
        }

        // Der Verkäufer aus dem Baukasten; Zwerg und Halbling stehen auf dem Tritt
        if (punkte.TryGetValue(klein ? "Platz_Verkaeufer_Tritt" : "Platz_Verkaeufer", out var v))
        {
            var hinten = lage * v.Lage;
            if (!plan.Wagen && v.Lage.Origin.Y < 0.05f) hinten.Origin = hinten.Origin with { Y = platz.HoeheBei(hinten.Origin.X, hinten.Origin.Z) };
            var knoten = new Node3D { Name = $"Verkaeufer_{platz.Nummer + 1}_{nummer + 1}", Position = hinten.Origin, Rotation = new Vector3(0, StandBlick(hinten), 0) };
            stand.VerkaeuferKnoten = knoten;
            AddChild(knoten);
            stand.Verkaeufer = FigurEinsetzen(knoten, aussehen, 1000 + nummer + 100 * platz.Nummer, aussen: true);
            if (punkte.TryGetValue("Platz_Eingang_Aussen", out var leiter))
            {
                var unten = lage * leiter.Lage;
                (neu.Innen, neu.BlickInnen) = (hinten.Origin, StandBlick(hinten));
                (neu.VorLeiter, neu.BlickLeiter, neu.Wegrichtung) = (unten.Origin, StandBlick(unten), lage.Basis.Z);
                if (_standbuendel.GetValueOrDefault(("requisiten/verkaufswagen/wagen", "Offen")) is { } klappen && neu.Stuecke.FirstOrDefault(s => s.Offen.Contains(klappen)) is { } stueck)
                {
                    neu.Leiter = new MeshInstance3D { Name = $"Leiter_{plan.Modell}", Mesh = _wagenleiter ??= Leiternetz(klappen.Nah.Multimesh.Mesh), Transform = stueck.Lage * klappen.NetzNah, Visible = false };
                    AddChild(neu.Leiter);
                }
            }
        }
        vorlage.QueueFree();
        _marktstaende.Add(stand);
        stand.Auslage = plan.Auslage;
    }

    /// <summary>Blickrichtung an einem Punkt der neuen Stände: Figuren schauen ohne Drehung nach +Z.</summary>
    private static float StandBlick(Transform3D lage) => Mathf.Atan2(lage.Basis.Z.X, lage.Basis.Z.Z);

    private static Godot.Collections.Dictionary? Standdaten(Node knoten) => knoten.HasMeta("extras") ? knoten.GetMeta("extras").AsGodotDictionary() : null;
    private static string? Text(Godot.Collections.Dictionary? d, string name) => d is not null && d.TryGetValue(name, out var w) ? w.AsString() : null;
    private static float Zahl(Godot.Collections.Dictionary? d, string name) => d is not null && d.TryGetValue(name, out var w) ? w.AsSingle() : 0;
    private static bool Ja(Godot.Collections.Dictionary? d, string name) => d is not null && d.TryGetValue(name, out var w) && w.AsBool();

    private static float Standhoehe(Marktstandplan.Stand plan, Transform3D lage, Dictionary<string, (Transform3D Lage, Godot.Collections.Dictionary? Daten)> punkte, MarktplatzAnsicht platz)
    {
        if (platz.Boden is not { } boden) return platz.Hoehe;
        if (plan.Wagen)
            return punkte.Where(p => p.Key.StartsWith("Teil_Unterlage_")).Max(p => { var o = lage * p.Value.Lage.Origin; return boden(o.X, o.Z); });
        var (_, _, hu, hv) = Marktstandplan.Teile(plan)[0];
        return Standboden.Hoehe(lage.Origin.X, lage.Origin.Z, lage.Basis.X.X, lage.Basis.X.Z, hu, hv, boden);
    }

    /// <summary>Höhe des waagerechten Kundentritts am Wagen: der höchste Boden unter seiner Fläche.</summary>
    private static float TrittHoehe(Transform3D lage, MarktplatzAnsicht platz)
    {
        if (platz.Boden is not { } boden) return platz.Hoehe;
        var (x, z, hu, hv) = Marktstandplan.Kundentritt;
        var o = lage * new Vector3(x, 0, z);
        return Standboden.Hoehe(o.X, o.Z, lage.Basis.X.X, lage.Basis.X.Z, hu, hv, boden);
    }

    /// <summary>
    /// Wo ein Stück in der Stadt liegt: auf Tisch, Stange und im Wagen waagerecht auf Standhöhe; auf Karren, in Fass, Korb und Kessel mit diesen; am Boden neigt es sich als Ganzes mit dem
    /// Hang. Hohe Stücke am Boden (Schrank, Grabstein) stehen senkrecht auf dem tiefsten Boden unter sich.
    /// </summary>
    private static Transform3D PunktLage(Transform3D imStand, Aabb mass, Transform3D stand, MarktplatzAnsicht platz, bool amBoden, bool wagen,
        List<(Transform3D ImStand, Aabb Mass, Transform3D Lage)> traeger, bool eben = false)
    {
        var frei = stand * imStand;
        if (platz.Boden is not { } boden) return frei;
        if (eben) return new Transform3D(frei.Basis, frei.Origin with { Y = TrittHoehe(stand, platz) });
        if (imStand.Origin.Y >= 0.05f)
        {
            foreach (var t in traeger)
            {
                var drin = t.ImStand.AffineInverse() * imStand;
                var (a, e) = (t.Mass.Position, t.Mass.End);
                if (drin.Origin.X > a.X && drin.Origin.X < e.X && drin.Origin.Z > a.Z && drin.Origin.Z < e.Z && drin.Origin.Y < e.Y + 0.3f) return t.Lage * drin;
            }
            return frei;
        }
        if (wagen && !amBoden) return frei;
        var flaeche = new Transform3D(imStand.Basis, Vector3.Zero) * mass;
        var (hu, hv) = (Mathf.Max(0.05f, flaeche.Size.X / 2), Mathf.Max(0.05f, flaeche.Size.Z / 2));
        var mitte = imStand.Origin + flaeche.GetCenter();
        var ort = stand * mitte;
        if (flaeche.Size.Y > 0.8f && !amBoden)
            return new Transform3D(frei.Basis, frei.Origin with { Y = -Standboden.Hoehe(ort.X, ort.Z, stand.Basis.X.X, stand.Basis.X.Z, hu, hv, (x, z) => -boden(x, z)) + imStand.Origin.Y });
        var ebene = Standboden.Ebene(ort.X, ort.Z, stand.Basis.X.X, stand.Basis.X.Z, hu, hv, boden);
        var y = ebene.Mitte + ebene.Laengs * (imStand.Origin.X - mitte.X) + ebene.Quer * (imStand.Origin.Z - mitte.Z) + imStand.Origin.Y;
        return new Transform3D(stand.Basis * Hangbasis(ebene.Laengs, ebene.Quer) * imStand.Basis, frei.Origin with { Y = y });
    }

    /// <summary>Mehrere Netze mit demselben Stoff als eins (ein Zeichenaufruf).</summary>
    private static ArrayMesh Verschmolzen(List<(ArrayMesh Netz, Transform3D Lage)> netze)
    {
        var bau = new SurfaceTool();
        foreach (var (netz, lage) in netze)
            for (var i = 0; i < netz.GetSurfaceCount(); i++) bau.AppendFrom(netz, i, lage);
        var fertig = bau.Commit();
        fertig.SurfaceSetMaterial(0, Standstoff(netze[0].Netz));
        return fertig;
    }

    /// <summary>Der Stoff eines Standteils; seine Verschattung und die Streifen der Tücher stehen in der Eckfarbe.</summary>
    private static Material? Standstoff(Mesh netz)
    {
        var stoff = netz.SurfaceGetMaterial(0);
        if (stoff is BaseMaterial3D b) b.VertexColorUseAsAlbedo = true;
        return stoff;
    }

    private Mesh? _wagenleiter;

    /// <summary>Die Leiter allein: Im Modell gehört sie zum Netz der offenen Klappen, steht aber als einziges Teil mehr als 1,5 m links der Wagenmitte.</summary>
    private static Mesh Leiternetz(Mesh klappen)
    {
        var netz = new ArrayMesh();
        for (var f = 0; f < klappen.GetSurfaceCount(); f++)
        {
            var felder = klappen.SurfaceGetArrays(f);
            var ecken = felder[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var dreiecke = felder[(int)Mesh.ArrayType.Index].AsInt32Array().Chunk(3).Where(d => d.All(e => ecken[e].X < -1.5f)).SelectMany(d => d).ToArray();
            if (dreiecke.Length == 0) continue;
            felder[(int)Mesh.ArrayType.Index] = dreiecke;
            netz.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, felder);
            netz.SurfaceSetMaterial(netz.GetSurfaceCount() - 1, klappen.SurfaceGetMaterial(f));
        }
        return netz;
    }

    /// <summary>Das Laub auf dem Knauf des Prunkschwerts bekommt aus der Nähe Tiefe (<c>knaufrelief.gdshader</c>); das ferne Netz behält seinen Stoff.</summary>
    private static void Knaufrelief(Mesh netz)
    {
        if (netz.SurfaceGetMaterial(0) is not BaseMaterial3D alt) return;
        var neu = new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/shader/knaufrelief.gdshader") };
        neu.SetShaderParameter("farbe", alt.AlbedoTexture);
        neu.SetShaderParameter("orm", alt.RoughnessTexture);
        neu.SetShaderParameter("normale", alt.NormalTexture);
        neu.SetShaderParameter("hoehe", GD.Load<Texture2D>("res://assets/modelle/requisiten/schmiedewaren/prunkschwert_hoehe.png"));
        netz.SurfaceSetMaterial(0, neu);
    }

    private Standbuendel? BuendelFuer(string modell, string knoten, string modellFern, string knotenFern, float sicht, bool schatten)
    {
        if (_standbuendel.TryGetValue((modell, knoten), out var da)) return da;
        (Mesh Netz, Transform3D Lage)? Netz(string datei, string name)
        {
            if (Modell(datei) is not { } szene) return null;
            var baum = szene.Instantiate<Node3D>();
            var teil = baum.FindChild(name, true, false) as MeshInstance3D;
            (Mesh, Transform3D)? gefunden = teil?.Mesh is { } netz ? (netz, teil.Transform) : null;
            baum.QueueFree();
            if (gefunden is null) GD.PushError($"Marktstand: {datei} hat keinen Knoten {name}");
            return gefunden;
        }
        if (Netz(modell, knoten) is not { } nah || Netz(modellFern, knotenFern) is not { } fern) return null;
        MultiMeshInstance3D Knoten(string name, Mesh netz)
        {
            Standstoff(netz);
            var neu = new MultiMeshInstance3D
            {
                Name = name, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = netz },
            };
            _standware!.AddChild(neu);
            return neu;
        }
        if (knoten == "Prunkschwert") Knaufrelief(nah.Netz);
        return _standbuendel[(modell, knoten)] = new Standbuendel
        {
            Nah = Knoten(knoten, nah.Netz), Fern = Knoten(knoten + "_Fern", fern.Netz), NetzNah = nah.Lage, NetzFern = fern.Lage, Sicht = sicht, Schatten = schatten,
        };
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Zeigen
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Öffnet oder schließt einen neuen Stand: Ware, Behälter, Plane, Klappen und Kochfeuer.</summary>
    private void NeuenStandZeigen(Neustand neu, bool offen)
    {
        neu.Offen = offen;
        if (neu.Plane is { } plane) plane.Visible = !offen;
        BuendelFuellen(neu.Stuecke.SelectMany(s => s.Offen.Concat(s.Leer)).ToHashSet());
        if (neu.Kochfeuer is not { } feuer) return;
        var kocht = offen && WareDa("Körnermahlzeit");
        feuer.FlammeAn = kocht;
        feuer.RauchStaerke = kocht ? 1 : 0;
    }

    private bool WareDa(string ware) => _marktangebot is null || _marktangebot.GetValueOrDefault(ware) > 0;

    /// <summary>Schreibt neu, wo die Stücke dieser Bündel gerade liegen.</summary>
    private void BuendelFuellen(HashSet<Standbuendel> welche)
    {
        var orte = welche.ToDictionary(b => b, _ => new List<Transform3D>());
        foreach (var neu in _marktstaende.Select(s => s.Neu).OfType<Neustand>())
        {
            var gezeigt = new HashSet<int>();
            if (neu.Offen)
                foreach (var (ware, punkte) in neu.Punkte)
                    gezeigt.UnionWith(punkte.Take(_marktangebot is { } a ? Marktstandplan.Stuecke(a.GetValueOrDefault(ware), punkte.Count) : punkte.Count));
            for (var i = 0; i < neu.Stuecke.Count; i++)
            {
                var s = neu.Stuecke[i];
                var da = s.IstWare ? gezeigt.Contains(i) : neu.Offen && (s.Ware is null || WareDa(s.Ware));
                foreach (var b in da ? s.Offen : s.Leer)
                    if (orte.TryGetValue(b, out var liste)) liste.Add(neu.Offen || s.Hebung == 0 ? s.Lage : s.Lage.Translated(new Vector3(0, s.Hebung, 0)));
            }
        }
        var zurueck = _standware!.Transform.AffineInverse();
        foreach (var (b, liste) in orte)
        {
            for (var i = 0; i < liste.Count; i++)
            {
                b.Nah.Multimesh.SetInstanceTransform(i, zurueck * liste[i] * b.NetzNah);
                b.Fern.Multimesh.SetInstanceTransform(i, zurueck * liste[i] * b.NetzFern);
            }
            b.Nah.Multimesh.VisibleInstanceCount = b.Fern.Multimesh.VisibleInstanceCount = b.Anzahl = liste.Count;
            b.Stufe = null; // im nächsten Bild neu einstellen
        }
        _standBildhoehe = -1;
    }

    /// <summary>Was in diesem Jahr je Ware auf den Markt kommt. Ändert sich etwas, werden die Stände neu belegt (alle zehn Spielminuten, <see cref="AuslagenVerteilen"/>).</summary>
    private void MarktangebotLesen(Stadtwirtschaft w)
    {
        if (_standbuendel.Count == 0) return;
        var neu = w.Markt.Staende.ToDictionary(s => s.Ware, s => Math.Min(20, Math.Ceiling(Math.Max(0, s.Gesamtangebot)))); // mehr Stücke hat kein Stand
        if (_marktangebot is { } alt && alt.Count == neu.Count && neu.All(x => alt.TryGetValue(x.Key, out var a) && a == x.Value)) return;
        _marktangebot = neu;
        foreach (var stand in _marktstaende)
            if (stand.Neu is { } n) NeuenStandZeigen(n, n.Offen);
    }

    /// <summary>Jedes Bild: Nah- oder Fernform nach der Bildhöhe (Stadtkamera) oder dem Abstand (freie Kamera).</summary>
    private void StandstufenStellen()
    {
        if (_standbuendel.Count == 0) return;
        var frei = _freieKamera is { Current: true } k ? k : null;
        if (frei is null && Mathf.IsEqualApprox(_kamera.Size, _standBildhoehe)) return;
        _standBildhoehe = frei is null ? _kamera.Size : -1;
        // Perspektivisch entspricht der Abstand mal 2·tan(30°) der Bildhöhe
        float Bildhoehe(Vector3 ort) => frei is null ? _kamera.Size : frei.GlobalPosition.DistanceTo(ort) * 1.155f;
        foreach (var b in _standbuendel.Values)
        {
            var stufe = b.Anzahl == 0 ? Marktstandplan.Stufe.Weg : Marktstandplan.StufeBei(b.Staende.Min(s => Bildhoehe(s.Mitte)), b.Sicht);
            if (b.Stufe == stufe) continue;
            b.Stufe = stufe;
            var nah = stufe == Marktstandplan.Stufe.Nah;
            b.Nah.Visible = nah;
            b.Fern.Visible = stufe == Marktstandplan.Stufe.Fern || nah && b.Schatten;
            b.Fern.CastShadow = !b.Schatten ? GeometryInstance3D.ShadowCastingSetting.Off
                : nah ? GeometryInstance3D.ShadowCastingSetting.ShadowsOnly : GeometryInstance3D.ShadowCastingSetting.On;
        }
        foreach (var neu in _marktstaende.Select(s => s.Neu).OfType<Neustand>())
        {
            if (neu.Gestell is not { } g || neu.GestellFern is not { } f) continue;
            var nah = Marktstandplan.StufeBei(Bildhoehe(neu.Mitte), 0) == Marktstandplan.Stufe.Nah;
            if (g.Visible == nah && f.CastShadow == (nah ? GeometryInstance3D.ShadowCastingSetting.ShadowsOnly : GeometryInstance3D.ShadowCastingSetting.On)) continue;
            g.Visible = nah;
            f.CastShadow = nah ? GeometryInstance3D.ShadowCastingSetting.ShadowsOnly : GeometryInstance3D.ShadowCastingSetting.On;
        }
    }

    /// <summary>
    /// Der Verkäufer am Wagen (MK-16 A): Morgens geht er an die Leiter, blendet dort aus und im Wagen ein, dann öffnen sich die Klappen; abends umgekehrt (<see cref="Wagengang"/>).
    /// Gibt zurück, ob die Klappen offen sein dürfen.
    /// </summary>
    private bool WagenverkaeuferStellen(StandAnsicht stand, Neustand neu, bool hinein, double sekunden)
    {
        if (stand.VerkaeuferKnoten is not { } knoten || stand.Verkaeufer is not { } figur) return hinein;
        // Beim Laden steht er gleich da, wo er um diese Zeit hingehört
        neu.Gang = neu.Gang < 0 ? hinein ? Wagengang.Dauer : 0 : Wagengang.Weiter(neu.Gang, hinein, sekunden * (_simulation?.Takt.Tempo ?? 1));
        var (deckkraft, innen, vorLeiter, geht, offen) = Wagengang.Bei(neu.Gang);
        var ort = innen ? neu.Innen : AufFuss(neu.VorLeiter + neu.Wegrichtung * vorLeiter);
        if (neu.Leiter is { } leiter) leiter.Visible = neu.Gang > 0 && !offen;
        var gang = hinein ? -neu.Wegrichtung : neu.Wegrichtung;
        var blick = innen ? neu.BlickInnen : vorLeiter <= 0 ? neu.BlickLeiter : Mathf.Atan2(gang.X, gang.Z);
        if (knoten.Position != ort) knoten.Position = ort;
        if (knoten.Rotation.Y != blick) knoten.Rotation = new Vector3(0, blick, 0);
        if (Math.Abs(deckkraft - neu.Gesetzt) > 0.001f)
        {
            if (neu.Gesetzt is <= 0 or >= 1) neu.MitRaster.Clear();
            neu.Gesetzt = deckkraft;
            knoten.Visible = deckkraft > 0;
            if (deckkraft >= 1) KarrenRasterZurueck(knoten);
            else if (deckkraft > 0)
            {
                _ditherblende ??= new Ditherblende();
                KarrenRastern(knoten, deckkraft, neu.MitRaster);
            }
        }
        if (offen || deckkraft <= 0) return offen;
        BewegungSetzen(figur, geht ? "Gehen" : "Stehen", geht ? Gehtempo.Gehen * (float)(_simulation?.Takt.Tempo ?? 1) / (GehenTempo * figur.Beinfaktor) : 1);
        FigurImBildBewegen(figur, ort, sekunden);
        return false;
    }

    /// <summary>Wer vor den Stufen eines Verkaufswagens ankommt oder geht, steigt auf dem letzten Stück hinauf oder herab.</summary>
    private Vector3 AufTritt(Passant p, Vector3 ort)
    {
        const float anstieg = 0.45f;
        foreach (var k in new[] { p.Marktstelle, p.AlteMarktstelle })
        {
            if (k < 0 || k >= _marktstellen.Count || _marktstellen[k] is not { Stufe: > 0 } s) continue;
            var weit = new Vector2(ort.X - s.Ort.X, ort.Z - s.Ort.Z).Length();
            if (weit < anstieg) return ort with { Y = Mathf.Lerp(s.Ort.Y, ort.Y, weit / anstieg) };
        }
        return ort;
    }
}
