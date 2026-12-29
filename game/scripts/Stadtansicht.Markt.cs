using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Der Marktplatz (Teil der <c>partial class Stadtansicht</c>): das Modell des Bausteins „markt“ (<c>marktplatz.glb</c>) mit Pflaster, Brunnen,
/// Marktkreuz und Bänken an seiner Lage in der Karte (auch gedreht), auf jedem „Anker_Stand&lt;n&gt;“ ein Stand aus <c>marktstaende.glb</c> (PR #143).
/// Wo das Pflaster liegt, rechnet die Ansicht in Koordinaten des Platzes (<see cref="MarktplatzAnsicht.Lokal"/>).
///
/// Mehrere Marktplätze (31.10.2026, Köln: Heumarkt, Alter Markt, Neumarkt): Jeder Platz der Karte (<see cref="Stadtkarte.Marktplaetze"/>) bekommt
/// seine <see cref="MarktplatzAnsicht"/> mit Stellen, Ständen, Rundgang, Hindernissen und Klickfläche. Es ist ein Markt der Stadt: dieselben Preise, dieselbe
/// Preistafel, dieselbe Warenverteilung auf jedem Platz. Wer zum Markt geht, geht zum nächsten Platz seines Hauses (<see cref="MarktFuer"/>).
///
/// Auslagen: Ein Stand zeigt die Waren eines Handwerks. Zuerst bekommen die einen Stand, die im letzten Spieljahr (19 Spielstunden) etwas auf den
/// Markt gebracht haben (<see cref="Marktstand.SpielerAngebotImJahr"/> – Verkäufe der Spieler und KI-Häuser), die übrigen Stände füllt die
/// Grundversorgung der Stadt (PR #148). Ein Stand behält seine Ware, solange sie da ist. Hinter jedem belegten Stand steht
/// ein Verkäufer, zur Arbeitszeit.
///
/// Stellen: Einwohner auf dem Markt stehen an den Kundenplätzen der belegten Stände, plaudern in kleinen Runden, holen Wasser am Brunnen,
/// sitzen auf den Bänken oder schlendern den Rundgang entlang (Anker des Modells). Jede Stelle hat höchstens einen Einwohner.
/// </summary>
public partial class Stadtansicht
{
    /// <summary>
    /// Ein Platz auf dem Markt: Ort, Blickrichtung (Drehung um die Hochachse, vorne +Z) und Bewegung. <paramref name="Stand"/> ist der Stand
    /// eines Kundenplatzes, <paramref name="Gruppe"/> die Plauderrunde, <paramref name="Rundgang"/> der Wegpunkt, an dem ein Schlendernder beginnt.
    /// </summary>
    private sealed record Marktstelle(Vector3 Ort, float Blick, string Bewegung, int Stand = -1, int Gruppe = -1, int Rundgang = -1)
    {
        /// <summary>Auf welchem Marktplatz die Stelle liegt.</summary>
        public MarktplatzAnsicht? Platz { get; init; }
        /// <summary>Was man dort tut (Markt v3, Stadtansicht.Marktbummel.cs): Stand, Gespräch, Brunnen, Brunnenrand, Bank, Schauen.</summary>
        public Marktbummel.Art Art { get; init; } = Marktbummel.Art.Schauen;
        /// <summary>Höhe der Stufe am Verkaufswagen, auf der man dort steht (Meter; 0 = auf dem Pflaster).</summary>
        public float Stufe { get; init; }
        /// <summary>Für welche Völker die Stelle ist (null = für alle).</summary>
        public Func<Volk, bool>? Fuer { get; init; }
    }

    /// <summary>
    /// Ein Marktplatz der Stadt in der Ansicht: Mitte (auf y = 0, das Gassennetz rechnet in der Ebene), Höhe und Lage des Pflasters, halbe Seitenlänge und
    /// der Rundgang der Schlendernden. Die Stellen, Stände und Hindernisse aller Plätze liegen in gemeinsamen Listen und verweisen auf ihren Platz.
    /// </summary>
    private sealed class MarktplatzAnsicht
    {
        public required int Nummer { get; init; }
        public required Kartengebaeude Gebaeude { get; init; }
        public required Transform3D Lage { get; init; }
        public required Vector3 Mitte { get; init; }
        public required float Hoehe { get; init; }
        /// <summary>Am Hang folgt der Platz dem Gelände: die Höhe des Bodens an einem Ort. Null auf einem ebenen Platz, dann gilt überall <see cref="Hoehe"/>.</summary>
        public Func<float, float, float>? Boden { get; init; }
        /// <summary>Die Höhe des Pflasters an diesem Ort.</summary>
        public float HoeheBei(float x, float z) => Boden?.Invoke(x, z) ?? Hoehe;
        /// <summary>Eine Lage auf dem Platz, auf das Pflaster an ihrem Ort gehoben oder gesenkt.</summary>
        public Transform3D AufPflaster(Transform3D lage) => Boden is null ? lage : new(lage.Basis, lage.Origin + new Vector3(0, Boden(lage.Origin.X, lage.Origin.Z) - Hoehe, 0));
        public required float Halb { get; init; }
        /// <summary>Halbe Breite und halbe Tiefe des Pflasters: beim Platz mit Ringfahrbahn verschieden, sonst beide <see cref="Halb"/>.</summary>
        public required Vector2 Halbmass { get; init; }
        /// <summary>Fahren um die Mitte Wagen auf einer Ringfahrbahn? Dann stehen Leute nur auf der Insel zwischen den langen Halten (x ±<see cref="InselX"/>, z ±<see cref="InselZ"/> ab der Mitte).</summary>
        public bool HatRing => Gebaeude.Katalog == Stadtkarte.MarktringKatalog;
        public const float InselX = 5.5f, InselZ = 7.9f;
        public string Name => Gebaeude.Name;

        /// <summary>Kennung der Klickfläche: „Marktplatz“ beim ersten Platz (wie immer), bei weiteren „Marktplatz:&lt;Name&gt;“ – jede öffnet dieselbe Preistafel.</summary>
        public string Kennung => Nummer == 0 ? "Marktplatz" : "Marktplatz:" + Name;

        /// <summary>Die freie Fläche des Pflasters ohne Stände, Brunnen, Bänke und Kreuz (Markt v3: Wege und Ausweichen, Stadtansicht.Marktbummel.cs).</summary>
        public Marktflaeche? Flaeche { get; set; }
        /// <summary>Mitte (x, z) und Halbmesser des Brunnenbeckens (Meter).</summary>
        public Vector3 Brunnen { get; set; }
        public float BrunnenRadius { get; set; } = BrunnenStandradius;
        /// <summary>Brunnen, Marktkreuz und Bänke als Kreise (für die Fahrt der Karren über den Platz, Stadtansicht.Karrenkolonne.cs).</summary>
        public List<(System.Numerics.Vector2 Ort, float Radius)> Moebel { get; } = new();

        /// <summary>Wegpunkte des Rundgangs und ihr Abstand vom ersten (Meter, entlang des Weges).</summary>
        public Vector3[] Rundgang { get; set; } = Array.Empty<Vector3>();
        public float[] RundgangBis { get; set; } = Array.Empty<float>();
        public float RundgangLaenge { get; set; }

        /// <summary>Ein Punkt in Koordinaten des Platzes (Mitte im Ursprung, Kanten parallel zu den Achsen, in Metern der Stadt).</summary>
        public Vector3 Lokal(Vector3 p) => Lage.AffineInverse() * p * Lage.Basis.Scale.X;

        /// <summary>Abstand eines Punktes zum Pflaster (0 auf dem Pflaster).</summary>
        public float Abstand(Vector3 p)
        {
            var lokal = Lokal(p);
            return new Vector2(Mathf.Max(0, Mathf.Abs(lokal.X) - Halbmass.X), Mathf.Max(0, Mathf.Abs(lokal.Z) - Halbmass.Y)).Length();
        }

        /// <summary>Liegt der Punkt auf dem Pflaster?</summary>
        public bool Auf(Vector3 p)
        {
            if (Halb <= 0) return false;
            var lokal = Lokal(p);
            return Mathf.Abs(lokal.X) <= Halbmass.X && Mathf.Abs(lokal.Z) <= Halbmass.Y;
        }
    }

    /// <summary>Ist das die Kennung eines Marktplatzes („Marktplatz“ oder „Marktplatz:&lt;Name&gt;“ bei weiteren Plätzen einer Stadt)?</summary>
    public static bool IstMarktplatz(string? kennung) => kennung == "Marktplatz" || kennung?.StartsWith("Marktplatz:", StringComparison.Ordinal) == true;

    /// <summary>
    /// Der Name zu einer Marktplatz-Kennung: bei weiteren Plätzen der Name aus der Kennung, beim ersten (Kennung „Marktplatz“) sein Name aus der Karte
    /// (Köln: Heumarkt; Greybox: Marktplatz) – vorher stand dort immer „Marktplatz“ (Befund der Prüfung vom 1.11.2026).
    /// </summary>
    public string MarktplatzName(string kennung) => kennung.StartsWith("Marktplatz:", StringComparison.Ordinal) ? kennung["Marktplatz:".Length..]
        : _maerkte.Count > 0 && _maerkte[0].Name is { Length: > 0 } name ? name : "Marktplatz";

    /// <summary>Alle Marktplätze der Karte in der Reihenfolge der Datei (leer ohne Marktplatz).</summary>
    private readonly List<MarktplatzAnsicht> _maerkte = new();
    /// <summary>Ein Stand auf dem Platz: das Modell, seine Auslagen und der Verkäufer.</summary>
    private sealed class StandAnsicht
    {
        public required Node3D Wurzel { get; init; }
        public Dictionary<string, MeshInstance3D> Auslagen { get; } = new();
        /// <summary>Welche Auslage der Stand hat (null = leerer Stand) und welche gerade zu sehen ist (nachts keine).</summary>
        public string? Auslage { get; set; }
        public string? Gezeigt { get; set; } = "";
        public Node3D? VerkaeuferKnoten { get; set; }
        public Figur? Verkaeufer { get; set; }
        /// <summary>Auf welchem Marktplatz der Stand steht.</summary>
        public MarktplatzAnsicht? Platz { get; init; }
        /// <summary>Die Stellen der Kunden vor dem Stand (Indizes in <see cref="_marktstellen"/>).</summary>
        public List<int> Kunden { get; } = new();
        /// <summary>Einer der neuen Stände oder Verkaufswagen am Heumarkt (Stadtansicht.Marktstaende.cs); sonst null.</summary>
        public Neustand? Neu { get; init; }
    }

    /// <summary>Die acht Auslagen des Baukastens, je ein Handwerk (die Rohstoffe aus dem Umland zusammen).</summary>
    private static readonly string[] AuslagenNamen = { "Eisen", "Holz", "Stein", "Tinktur", "Bier", "Kerzen", "Duft", "Rohstoffe" };

    private static readonly Color[] Planenfarben =
    {
        new(0.72f, 0.62f, 0.38f), new(0.55f, 0.20f, 0.18f), new(0.25f, 0.38f, 0.30f), new(0.62f, 0.55f, 0.44f), new(0.30f, 0.34f, 0.52f),
    };

    /// <summary>So schnell schlendern die Leute den Rundgang entlang (Meter je echter Sekunde bei Tempo 1).</summary>
    private const float SchlenderTempo = Gehtempo.Schlendern;

    private readonly List<StandAnsicht> _marktstaende = new();
    private readonly List<Marktstelle> _marktstellen = new();
    /// <summary>Wer an welcher Stelle steht oder dorthin unterwegs ist (Einwohnernummer, −1 = frei).</summary>
    private int[] _marktBelegt = Array.Empty<int>();
    private long _auslagenGeprueft = -1;
    private bool _marktOffen = true;
    private Dictionary<string, string>? _berufJeWare;
    /// <summary>Was auf dem Pflaster im Weg steht (Brunnen, Marktkreuz, Bänke, Stände): Mitte und Radius in Metern, ohne Abstand für die Figur.</summary>
    private readonly List<(Vector3 Mitte, float Radius)> _marktHindernisse = new();

    private void Marktstaende(MarktplatzAnsicht ansicht)
    {
        var markt = ansicht.Gebaeude;
        if (markt.Baustein?.Modell is { } datei && ModellEinsetzen(datei, this, Vector3.Zero, new ModellZustand()) is { } platz)
        {
            platz.Wurzel.Transform = ansicht.Lage;
            var anker = platz.Wurzel.GetChildren().OfType<Node3D>().Where(k => k.Name.ToString().StartsWith("Anker_"))
                             .ToDictionary(k => k.Name.ToString(), k => ansicht.AufPflaster(platz.Wurzel.Transform * k.Transform));
            BrunnenAmHang(platz.Wurzel, ansicht);
            if (ansicht.HatRing) NeueStaendeAufbauen(ansicht); // sechs Stände und zwei Verkaufswagen (Stadtansicht.Marktstaende.cs)
            else
                for (var n = 1; anker.TryGetValue($"Anker_Stand{n}", out var lage); n++)
                    StandAufbauen(lage, n - 1, ansicht);
            // Nur ein Entnahmeplatz an der Front statt der vier alten Beckenanker.
            if (platz.Wurzel.FindChild("Wasser_Entnahme", true, false) is Node3D entnahme)
            {
                var ort = platz.Wurzel.Transform * platz.Wurzel.ToLocal(entnahme.GlobalPosition);
                var zum = ansicht.Lage.Origin - ort;
                _marktstellen.Add(new Marktstelle(ort, Mathf.Atan2(zum.X, zum.Z), "Stehen") { Platz = ansicht, Art = Marktbummel.Art.Brunnen });
            }
            var gruppen = new List<(int Gruppe, Vector3 Ort)>();
            foreach (var (name, lage) in anker.OrderBy(x => x.Key, StringComparer.Ordinal))
            {
                var blick = Blickwinkel(lage);
                if (name.StartsWith("Anker_Sitz")) _marktstellen.Add(new Marktstelle(lage.Origin, blick, "Sitzen") { Platz = ansicht, Art = Marktbummel.Art.Bank });
                else if (name.StartsWith("Anker_Plausch") && int.TryParse(name["Anker_Plausch".Length..].Split('_')[0], out var gruppe))
                {
                    if (MarktV2) _marktstellen.Add(new Marktstelle(lage.Origin, blick, "Reden", Gruppe: ansicht.Nummer * 100 + gruppe) { Platz = ansicht, Art = Marktbummel.Art.Gruppe }); // die Runden verschiedener Plätze nie verwechseln
                    else gruppen.Add((gruppe, lage.Origin));
                }
            }
            MarktHindernisseSammeln(anker, ansicht);
            if (!MarktV2) MarktV3Aufbauen(ansicht, anker, gruppen); // Gesprächsgruppen zu viert, Brunnenrand, Schaustellen, freie Fläche (Stadtansicht.Marktbummel.cs)
            // Rundgang: Anker_Weg1 … Anker_Weg12 in Laufrichtung; an jedem Wegpunkt beginnt ein Schlendernder
            var rundgang = Enumerable.Range(1, 99).Select(n => anker.TryGetValue($"Anker_Weg{n}", out var w) ? (Vector3?)w.Origin : null)
                                     .TakeWhile(w => w is not null).Select(w => w!.Value).ToArray();
            var bis = new float[rundgang.Length];
            for (var i = 1; i < rundgang.Length; i++) bis[i] = bis[i - 1] + rundgang[i - 1].DistanceTo(rundgang[i]);
            (ansicht.Rundgang, ansicht.RundgangBis) = (rundgang, bis);
            ansicht.RundgangLaenge = rundgang.Length > 1 ? bis[^1] + rundgang[^1].DistanceTo(rundgang[0]) : 0;
            for (var i = 0; i < rundgang.Length && ansicht.RundgangLaenge > 0 && MarktV2; i++) // Markt v3: kein Rundgang im Gleichschritt mehr
                _marktstellen.Add(new Marktstelle(rundgang[i], 0, "Gehen", Rundgang: i) { Platz = ansicht });
        }
        _marktBelegt = Enumerable.Repeat(-1, _marktstellen.Count).ToArray();
        // Klickfläche (das Pflaster ohne Rand) und Name: Die Kennung „Marktplatz“ (bei weiteren Plätzen „Marktplatz:<Name>“) öffnet die Preistafel (Hauptszene)
        var mitte = new Node3D { Name = "Markt_" + markt.Kennung, Transform = new Transform3D(ansicht.Lage.Basis.Orthonormalized(), ansicht.Mitte + new Vector3(0, ansicht.Hoehe, 0)) };
        AddChild(mitte);
        var (flaeche, dick) = (mitte, 2f);
        if (ansicht.Boden is { } boden)
        {
            // am Hang liegt sie schräg auf dem Boden, gleich wie steil er ist
            var quer = ansicht.Lage.Basis.Orthonormalized().X;
            var ebene = Standboden.Ebene(ansicht.Mitte.X, ansicht.Mitte.Z, quer.X, quer.Z, ansicht.Halbmass.X, ansicht.Halbmass.Y, boden);
            flaeche = new Node3D { Name = "Hang", Transform = new Transform3D(Hangbasis(ebene.Laengs, ebene.Quer), new Vector3(0, ebene.Mitte - ansicht.Hoehe, 0)) };
            mitte.AddChild(flaeche);
            dick += 2 * ebene.Abweichung;
        }
        Klickflaeche(ansicht.Kennung, new Vector3(0, 1, 0), new Vector3(2 * ansicht.Halbmass.X - 2, dick, 2 * ansicht.Halbmass.Y - 2), flaeche).GetParent().SetMeta("ego_frei", true); // der Platz ist begehbar (Ego-Perspektive)
        Beschriftung(markt.Name, new Vector3(0, 6, 0), 56, mitte, ansicht.Kennung);
    }

    /// <summary>Die Lage einer Fläche, die am Hang schräg liegt: Steigung je Meter in x und z (<see cref="Standboden.Ebene"/>).</summary>
    private static Basis Hangbasis(float steigungX, float steigungZ)
    {
        var x = new Vector3(1, steigungX, 0).Normalized();
        var oben = new Vector3(-steigungX, 1, -steigungZ).Normalized();
        return new Basis(x, oben, x.Cross(oben));
    }

    /// <summary>Legt das Stroh unter einem Stand schräg auf den Hang; gerade reichte es am Talrand nicht bis zum Boden.</summary>
    private static void StrohAufHang(Node3D stand, Func<float, float, float> boden)
    {
        foreach (var fleck in stand.GetChildren().OfType<Decal>().Where(f => f.Name.ToString().StartsWith("Bodenfleck")))
        {
            var ort = stand.Transform * fleck.Position;
            var achse = stand.Basis.Orthonormalized().X;
            var ebene = Standboden.Ebene(ort.X, ort.Z, achse.X, achse.Z, fleck.Size.X / 2, fleck.Size.Z / 2, boden);
            fleck.Transform = new Transform3D(Hangbasis(ebene.Laengs, ebene.Quer), fleck.Position with { Y = ebene.Mitte - stand.Position.Y + 0.02f });
            fleck.Size = fleck.Size with { Y = fleck.Size.Y + 2 * ebene.Abweichung };
        }
    }

    /// <summary>Blickrichtung eines Ankers als Drehung einer Figur: Anker blicken nach −Z, Figuren nach +Z.</summary>
    private static float Blickwinkel(Transform3D lage)
    {
        var blick = -lage.Basis.Z;
        return Mathf.Atan2(blick.X, blick.Z);
    }

    /// <summary>
    /// Am Hang stehen Stände und Brunnen senkrecht auf dem höchsten Boden unter sich; die Füße reichen talseitig weiter hinunter, lose Ware am Boden
    /// (<paramref name="ganz"/>) rutscht als Ganzes tiefer (<see cref="Standboden"/>). Auf einem ebenen Platz ändert sich nichts.
    /// </summary>
    private void FuesseAufBoden(MeshInstance3D teil, Transform3D lage, MarktplatzAnsicht platz, bool ganz)
    {
        if (platz.Boden is null || teil.Mesh is not ArrayMesh alt || HangNetz(alt, lage, platz.Boden, ganz) is not { } neu) return;
        teil.Mesh = neu;
        if (teil.GetNodeOrNull("Schattenproxy") is not { } werfer) return;
        teil.RemoveChild(werfer); // der Schatten der verlängerten Füße: neu aus dem neuen Netz
        werfer.Free();
        teil.CastShadow = GeometryInstance3D.ShadowCastingSetting.On;
        SchattenProxysAnlegen(teil.GetParent<Node3D>());
    }

    /// <summary>Der Marktbrunnen in der Mitte: auf dem höchsten Boden unter seinem Mauerkranz, der talseitig bis in den Boden reicht.</summary>
    private void BrunnenAmHang(Node3D wurzel, MarktplatzAnsicht platz)
    {
        if (platz.Boden is null) return;
        var (x, z) = (wurzel.Position.X, wurzel.Position.Z);
        wurzel.Position = new Vector3(x, Standboden.Hoehe(x, z, 1, 0, BrunnenStandradius, BrunnenStandradius, platz.Boden), z);
        for (var i = 0; i < _ziehbrunnen.Count; i++)
        {
            var (teil, nah) = _ziehbrunnen[i];
            if (!wurzel.IsAncestorOf(teil) || nah is not ArrayMesh alt) continue;
            var lage = teil.Transform;
            for (var k = teil.GetParent(); k is Node3D raum; k = raum == wurzel ? null : raum.GetParent()) lage = raum.Transform * lage;
            if (HangNetz(alt, lage, platz.Boden, ganz: false) is not { } neu) continue;
            if (teil.Mesh == nah) teil.Mesh = neu; // sonst zeigt er gerade das Fernnetz
            var eintrag = (teil, (Mesh)neu);
            _ziehbrunnen[i] = eintrag;
            teil.TreeExiting += () => _ziehbrunnen.Remove(eintrag);
        }
    }

    /// <summary>Das Netz mit Füßen bis in den Boden, eine eigene Kopie; null, wenn nichts davon am Boden steht. <paramref name="lage"/>: vom Netz in die Stadt.</summary>
    private static ArrayMesh? HangNetz(ArrayMesh alt, Transform3D lage, Func<float, float, float> boden, bool ganz)
    {
        var (neu, geaendert) = (new ArrayMesh(), false);
        for (var i = 0; i < alt.GetSurfaceCount(); i++)
        {
            var felder = alt.SurfaceGetArrays(i);
            var ecken = felder[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var orte = ecken.Select(e => { var w = lage * e; return (w.X, w.Y - lage.Origin.Y, w.Z); }).ToArray();
            if (orte.Any(o => o.Item2 <= Standboden.Fussrand))
            {
                var hoehen = ganz ? Standboden.Abgesenkt(orte, felder[(int)Mesh.ArrayType.Index].AsInt32Array(), lage.Origin.Y, boden)
                                  : Standboden.Verlaengert(orte, lage.Origin.Y, boden);
                var massstab = lage.Basis.Y.Length();
                for (var k = 0; k < ecken.Length; k++) ecken[k].Y += (hoehen[k] - orte[k].Item2) / massstab;
                felder[(int)Mesh.ArrayType.Vertex] = ecken;
                geaendert = true;
            }
            neu.AddSurfaceFromArrays(alt.SurfaceGetPrimitiveType(i), felder);
            neu.SurfaceSetMaterial(i, alt.SurfaceGetMaterial(i));
        }
        return geaendert ? neu : null;
    }

    /// <summary>Ein Stand: Standform und Planenfarbe nach dem Stellplatz, Kundenplätze, Verkäufer. Bis die Simulation läuft
    /// (Hauptmenü), liegt auf jedem Stand eine andere Auslage.</summary>
    private void StandAufbauen(Transform3D lage, int nummer, MarktplatzAnsicht platz)
    {
        var form = Standmarkise.Form(nummer); // Standform je Stellplatz (Karrenabstand.cs, auch für die Markisen der Karren)
        if (ModellEinsetzen("gebaeude/marktstaende", this, lage.Origin, new ModellZustand()) is not { } modell) return;
        if (platz.Boden is { } boden && modell.Wurzel.GetNodeOrNull<MeshInstance3D>(form)?.GetAabb() is { } mass)
        {
            // am Hang: auf dem höchsten Boden unter seiner Grundfläche, gleich wie breit das Modell ist
            var (halbU, halbV) = (Mathf.Max(-mass.Position.X, mass.End.X), Mathf.Max(-mass.Position.Z, mass.End.Z));
            lage.Origin = lage.Origin with { Y = Standboden.Hoehe(lage.Origin.X, lage.Origin.Z, lage.Basis.X.X, lage.Basis.X.Z, halbU, halbV, boden) };
            modell.Wurzel.Position = lage.Origin;
        }
        modell.Wurzel.Basis = lage.Basis;
        if (platz.Boden is { } hang) StrohAufHang(modell.Wurzel, hang);
        var stand = new StandAnsicht { Wurzel = modell.Wurzel, Platz = platz };
        // Hindernis: Tisch 2,8 × 1,4 m samt Pfosten und Plane als drei Kreise längs des Tisches; der Handkarren hat hinten eine Deichsel
        foreach (var dx in new[] { -1f, 0f, 1f })
            _marktHindernisse.Add((lage * new Vector3(dx, 0, 0), 0.95f));
        if (form == "Stand_Karren") _marktHindernisse.Add((lage * new Vector3(-1.9f, 0, 0), 0.5f));
        _standUmrisse.Add((platz, lage, form)); // genauer Umriss für die freie Fläche (Stadtansicht.Marktbummel.cs)
        foreach (var teil in modell.Wurzel.GetChildren().OfType<MeshInstance3D>().ToList())
        {
            var name = teil.Name.ToString();
            if (name == form || name.StartsWith("Auslage_")) FuesseAufBoden(teil, modell.Wurzel.Transform * teil.Transform, platz, ganz: name != form);
            if (name.StartsWith("Auslage_"))
            {
                stand.Auslagen[name["Auslage_".Length..]] = teil;
                teil.Visible = false;
                continue;
            }
            teil.Visible = name == form;
            if (name != form) continue;
            for (var i = 0; i < teil.Mesh.GetSurfaceCount(); i++)
                if (teil.Mesh.SurfaceGetMaterial(i) is BaseMaterial3D { ResourceName: "Plane" } plane)
                    teil.SetSurfaceOverrideMaterial(i, Umgefaerbt(plane, Planenfarben[nummer % Planenfarben.Length]));
        }
        foreach (var k in modell.Wurzel.GetChildren().OfType<Node3D>().Where(k => k.Name.ToString().StartsWith("Anker_Kunde")))
        {
            var kunde = lage * k.Transform;
            stand.Kunden.Add(_marktstellen.Count);
            _marktstellen.Add(new Marktstelle(kunde.Origin, Blickwinkel(kunde), "Stehen", Stand: _marktstaende.Count) { Platz = platz, Art = Marktbummel.Art.Stand });
        }
        if (modell.Wurzel.GetNodeOrNull<Node3D>("Anker_Verkaeufer") is { } v)
        {
            var hinten = lage * v.Transform;
            if (platz.Boden is not null) hinten.Origin = hinten.Origin with { Y = platz.HoeheBei(hinten.Origin.X, hinten.Origin.Z) };
            stand.VerkaeuferKnoten = new Node3D { Name = $"Verkaeufer_{platz.Nummer + 1}_{nummer + 1}", Position = hinten.Origin, Rotation = new Vector3(0, Blickwinkel(hinten), 0) };
            AddChild(stand.VerkaeuferKnoten);
            stand.Verkaeufer = FigurEinsetzen(stand.VerkaeuferKnoten, AussehenAusNummer((nummer + 7 * platz.Nummer) * 5 + 2, schuerze: true), 1000 + nummer + 100 * platz.Nummer, aussen: true);
        }
        _marktstaende.Add(stand);
        stand.Auslage = AuslagenNamen[nummer % AuslagenNamen.Length];
        StandZeigen(stand, true);
    }

    /// <summary>Legt die Auslage des Stands auf und stellt den Verkäufer dahinter – oder räumt beides weg. Nur bei einer Änderung.</summary>
    private void StandZeigen(StandAnsicht stand, bool offen)
    {
        var auslage = offen ? stand.Auslage : null;
        if (stand.Gezeigt == auslage) return;
        stand.Gezeigt = auslage;
        if (stand.Neu is { } neu)
        {
            NeuenStandZeigen(neu, auslage is not null);
            if (neu.Plan.Wagen) return; // seinen Verkäufer stellt WagenverkaeuferStellen
        }
        foreach (var (name, teil) in stand.Auslagen) teil.Visible = name == auslage;
        if (stand.VerkaeuferKnoten is { } knoten) knoten.Visible = auslage is not null;
    }

    /// <summary>Jedes Bild: alle zehn Spielminuten die Auslagen prüfen; Auslagen und Verkäufer nur zur Arbeitszeit.</summary>
    private void MarktAktualisieren(double minuteGenau, double sekunden)
    {
        if (_simulation?.Wirtschaft is not { } w) return;
        var zehntel = (long)Math.Floor(minuteGenau) / 10;
        if (zehntel != _auslagenGeprueft)
        {
            // Beim ersten Mal die Platzhalter des Hauptmenüs wegräumen: Die Stände werden nach Wert belegt, nicht nach Nummer
            if (_auslagenGeprueft < 0) foreach (var stand in _marktstaende) stand.Auslage = null;
            _auslagenGeprueft = zehntel;
            AuslagenVerteilen(w);
            MarktangebotLesen(w);
        }
        _marktOffen = w.IstArbeitszeit(_simulation.Zeit);
        foreach (var stand in _marktstaende)
        {
            var offen = _marktOffen;
            if (stand.Neu is { Plan.Wagen: true } wagen) offen = WagenverkaeuferStellen(stand, wagen, _marktOffen && stand.Auslage is not null, sekunden);
            StandZeigen(stand, offen);
            if (stand.Gezeigt is null || stand.VerkaeuferKnoten is not { } knoten || stand.Verkaeufer is not { } verkaeufer) continue;
            // Steht ein Kunde da, redet der Verkäufer mit ihm.
            BewegungSetzen(verkaeufer, stand.Kunden.Any(k => MarktV2 ? _marktBelegt[k] >= 0 : StelleBesetzt(k)) ? "Reden" : "Stehen"); // v3: erst, wenn der Kunde da ist
            FigurImBildBewegen(verkaeufer, knoten.Position, sekunden);
        }
        StandstufenStellen(); // erst jetzt: Was eben auf- oder zuging, soll schon in diesem Bild zu sehen sein
    }

    /// <summary>
    /// Welche Waren auf den Ständen liegen. Zuerst bekommen Handwerke einen Stand, die im letzten Spieljahr (19 Spielstunden) etwas auf den Markt gebracht
    /// haben (Verkäufe der Häuser, nach Wert); dann füllt die Grundversorgung der Stadt (Gesamtangebot ohne die Verkäufe der Häuser, nach Wert)
    /// die übrigen Stände. Ein Stand behält seine Auslage, solange sie da ist; eine verkaufte Ware verdrängt bei Bedarf die kleinste
    /// Grundversorgung. Bei sieben Ständen und acht Warengruppen fehlt am ersten Tag meist die kleinste. Am Heumarkt hat jedes Handwerk seinen
    /// festen Stand (<see cref="Marktstandplan"/>); er ist leer, wenn von seinen Waren nichts auf den Markt kommt.
    /// </summary>
    private void AuslagenVerteilen(Stadtwirtschaft w)
    {
        _berufJeWare ??= w.Daten.Betriebsarten.Values.OrderBy(a => a.Beruf, StringComparer.Ordinal)
                          .SelectMany(a => a.Produkte.Select(ware => (ware, a.Beruf)))
                          .GroupBy(x => x.ware).ToDictionary(g => g.Key, g => g.First().Beruf);
        var verkauft = new Dictionary<string, double>();   // Verkäufe der Häuser
        var versorgung = new Dictionary<string, double>(); // Grundversorgung der Stadt
        foreach (var s in w.Markt.Staende)
        {
            if (AuslageVon(s) is not { } auslage) continue;
            if (s.SpielerAngebotImJahr >= 1) verkauft[auslage] = verkauft.GetValueOrDefault(auslage) + s.SpielerAngebotImJahr * s.Grundpreis;
            var grund = s.Gesamtangebot - s.SpielerAngebotImJahr;
            if (grund > 0) versorgung[auslage] = versorgung.GetValueOrDefault(auslage) + grund * s.Grundpreis;
        }
        var vorher = string.Join(", ", _marktstaende.Select(s => s.Auslage ?? "–"));
        // Ein Markt der Stadt: Jeder Platz verteilt dieselben Waren auf seine eigenen Stände (gleiche Reihenfolge, also auf jedem Platz dasselbe Angebot)
        foreach (var staende in _marktstaende.GroupBy(s => s.Platz?.Nummer ?? 0).Select(g => g.ToList()))
        {
            if (staende[0].Neu is not null)
            {
                foreach (var s in staende) s.Auslage = verkauft.ContainsKey(s.Neu!.Plan.Auslage) || versorgung.ContainsKey(s.Neu.Plan.Auslage) ? s.Neu.Plan.Auslage : null;
                continue;
            }
            var auslagen = Marktauslage.Verteilen(staende.Select(s => s.Auslage).ToList(), verkauft, versorgung, zweitstaende: false);
            for (var i = 0; i < staende.Count; i++) staende[i].Auslage = auslagen[i];
        }
        var nachher = string.Join(", ", _marktstaende.Select(s => s.Auslage ?? "–"));
        if (nachher != vorher)
            GD.Print($"Markt: Stände {nachher} (verkauft: {string.Join(", ", verkauft.Select(x => $"{x.Key} {x.Value:0}"))}; Grundversorgung: {string.Join(", ", versorgung.Select(x => $"{x.Key} {x.Value:0}"))} Gulden)");
    }

    /// <summary>Welche Auslage zu einer Ware gehört: Rohstoffe zusammen, sonst nach dem Handwerk, das sie herstellt.</summary>
    private string? AuslageVon(Marktstand s) => s.Typ == "Rohstoff" ? "Rohstoffe" : _berufJeWare!.GetValueOrDefault(s.Ware) switch
    {
        "Schmied" => "Eisen",
        "Tischler" => "Holz",
        "Steinmetz" => "Stein",
        "Alchimist" => "Tinktur",
        "Wirt" => "Bier",
        "Prediger" => "Kerzen",
        "Parfumeur" => "Duft",
        _ => null,
    };

    /// <summary>
    /// Die Teile eines Weges außerhalb des Marktplatzes (Liang-Barsky-Schnitt mit dem Rechteck), damit kein Weg über das Pflaster gezogen
    /// wird. Ein Wegstück ragt um ein Viertel seiner Breite über seine Enden hinaus, darum ist das Rechteck entsprechend größer.
    /// Null, wenn der Weg den Platz nicht berührt.
    /// </summary>
    private List<(Vector3 Von, Vector3 Bis)>? OhneMarktplatz(Vector3 von, Vector3 bis, float breite)
    {
        List<(Vector3 Von, Vector3 Bis)>? stuecke = null;
        foreach (var platz in _maerkte) // bei mehreren Plätzen nacheinander: was von einem Weg übrig bleibt, wird am nächsten Platz weiter gekürzt
        {
            var neu = new List<(Vector3 Von, Vector3 Bis)>();
            var geschnitten = false;
            foreach (var (a, b) in stuecke ?? new List<(Vector3 Von, Vector3 Bis)> { (von, bis) })
            {
                if (platz.Halb <= 0 || PlatzSchnitt(platz.Lokal(a), platz.Lokal(b), platz.Halbmass + Vector2.One * (breite * 0.25f)) is not { } schnitt) { neu.Add((a, b)); continue; }
                geschnitten = true;
                var (t0, t1) = schnitt;
                var d = b - a;
                if (t0 * d.Length() > 0.01f) neu.Add((a, a + d * t0));
                if ((1 - t1) * d.Length() > 0.01f) neu.Add((a + d * t1, b));
            }
            if (geschnitten || stuecke is not null) stuecke = neu;
        }
        return stuecke;
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Wege über das Pflaster
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>So viel Abstand (Meter) halten Figuren zu Brunnen, Kreuz, Bänken und Ständen.</summary>
    private const float Wegrand = 0.3f;

    /// <summary>
    /// Sammelt, was auf dem Pflaster im Weg steht, aus dem Modell: den festen Steinkranz,
    /// die Bänke (je zwei Sitzanker; drei Kreise längs der Bank) und das Marktkreuz (Lage aus <c>tools/modelle/markt.py</c>, ein Anker fehlt).
    /// Die Stände kommen in <see cref="StandAufbauen"/> dazu.
    /// </summary>
    private void MarktHindernisseSammeln(Dictionary<string, Transform3D> anker, MarktplatzAnsicht platz)
    {
        platz.Brunnen = platz.Mitte;
        platz.BrunnenRadius = BrunnenStandradius * platz.Lage.Basis.X.Length();
        // Brunnen, Marktkreuz und Bänke aus derselben Quelle wie die Fahrprobe der Karren (Marktmoebel in Karrenabstand.cs, KW-8)
        foreach (var (ort, radius) in Marktmoebel.Hindernisse(new(platz.Mitte.X, platz.Mitte.Z), platz.Lage.Basis.X.Length(),
                     p => { var w = platz.Lage * new Vector3(p.X, 0, p.Y); return new(w.X, w.Z); },
                     n => anker.TryGetValue($"Anker_Sitz{n}", out var a) ? new System.Numerics.Vector2(a.Origin.X, a.Origin.Z) : null, kreuz: !platz.HatRing))
        {
            _marktHindernisse.Add((new Vector3(ort.X, 0, ort.Y), radius));
            platz.Moebel.Add((ort, radius));
        }
    }

    /// <summary>Liegt der Punkt auf dem Pflaster eines Marktplatzes?</summary>
    private bool AufDemPflaster(Vector3 p) => _maerkte.Any(m => m.Auf(p));

    /// <summary>Der Teil der Strecke von <paramref name="a"/> nach <paramref name="b"/> (Anteile 0 bis 1), der auf dem Pflaster dieses Platzes liegt. Null, wenn keiner.</summary>
    private static (float Von, float Bis)? ImPflaster(MarktplatzAnsicht platz, Vector3 a, Vector3 b) =>
        platz.Halb > 0 ? PlatzSchnitt(platz.Lokal(a), platz.Lokal(b), platz.Halbmass) : null;

    /// <summary>
    /// Wo die Strecke a–b (Koordinaten des Platzes) das Rechteck mit den halben Seiten <paramref name="halb"/> um den Ursprung betritt und verlässt
    /// (Anteile 0 bis 1, Liang-Barsky). Null, wenn sie es nicht berührt. Die Anteile gelten auch für dieselbe Strecke in Koordinaten der Stadt.
    /// </summary>
    private static (float Von, float Bis)? PlatzSchnitt(Vector3 a, Vector3 b, Vector2 halb)
    {
        var d = b - a;
        float t0 = 0, t1 = 1;
        foreach (var (p, q) in new[] { (-d.X, a.X + halb.X), (d.X, halb.X - a.X), (-d.Z, a.Z + halb.Y), (d.Z, halb.Y - a.Z) })
        {
            if (Mathf.IsZeroApprox(p)) { if (q < 0) return null; continue; }
            var t = q / p;
            if (p < 0) t0 = Mathf.Max(t0, t);
            else t1 = Mathf.Min(t1, t);
        }
        return t0 < t1 ? (t0, t1) : null;
    }

    /// <summary>
    /// Führt einen Weg über das Pflaster des Marktplatzes so, wie man wirklich geht: Wer hineingeht, betritt den Platz dort, wo der Weg das Pflaster
    /// trifft, und geht von da direkt zu seinem Ziel; wer hinausgeht, geht direkt zum Rand; von Stelle zu Stelle direkt. Brunnen, Kreuz, Bänke und
    /// Stände umgeht er (<see cref="PlatzZwischenpunkte"/>). Wege, die nur durchs Netz über die Mitte führen (Knoten am Brunnen), laufen so um den Brunnen
    /// herum. Der erste und letzte Punkt des Weges bleiben, wie sie sind.
    /// </summary>
    private List<Vector3> UeberDenPlatz(IReadOnlyList<Vector3> pfad, int nummer = 0)
    {
        var aus = pfad.ToList();
        foreach (var platz in _maerkte) // ein Weg kann mehrere Plätze berühren: nacheinander jeden Platz
            if (platz.Halb > 0) aus = UeberDenPlatz(aus, platz, nummer);
        return aus;
    }

    /// <summary>
    /// Die Punkte zwischen zwei Punkten auf dem Pflaster: Markt v3 über die freie Fläche, je Person gefächert (Stadtansicht.Marktbummel.cs); vorher um die
    /// Kreise der Hindernisse herum (<see cref="PlatzZwischenpunkte"/>).
    /// </summary>
    private List<Vector3> ZwischenpunkteAufDemPlatz(MarktplatzAnsicht platz, Vector3 von, Vector3 bis, int nummer) =>
        platz.Flaeche is not null ? FlaechenZwischenpunkte(platz, von, bis, nummer, Wegschluessel(von, bis)) : PlatzZwischenpunkte(von, bis);

    private List<Vector3> UeberDenPlatz(IReadOnlyList<Vector3> pfad, MarktplatzAnsicht platz, int nummer)
    {
        var aus = new List<Vector3>();
        if (pfad.Count == 0) return aus;
        var drin = platz.Auf(pfad[0]);
        var eintritt = pfad[0]; // wo der Weg das Pflaster betritt (oder dort beginnt)
        aus.Add(pfad[0]);
        for (var i = 0; i + 1 < pfad.Count; i++)
        {
            var a = pfad[i];
            var b = pfad[i + 1];
            var abschnitt = ImPflaster(platz, a, b);
            var aDrin = platz.Auf(a);
            var bDrin = platz.Auf(b);
            if (!aDrin && !bDrin)
            {
                // streift nur eine Ecke des Platzes
                if (abschnitt is { } stueck && (stueck.Bis - stueck.Von) * a.DistanceTo(b) > 0.05f)
                {
                    var x1 = a.Lerp(b, stueck.Von);
                    var x2 = a.Lerp(b, stueck.Bis);
                    aus.Add(x1);
                    aus.AddRange(ZwischenpunkteAufDemPlatz(platz, x1, x2, nummer));
                    aus.Add(x2);
                }
                aus.Add(b);
            }
            else if (!aDrin)
            {
                eintritt = a.Lerp(b, abschnitt?.Von ?? 1);
                aus.Add(eintritt);
                drin = true;
            }
            else if (!bDrin)
            {
                var austritt = a.Lerp(b, abschnitt?.Bis ?? 0);
                aus.AddRange(ZwischenpunkteAufDemPlatz(platz, eintritt, austritt, nummer));
                aus.Add(austritt);
                aus.Add(b);
                drin = false;
            }
        }
        if (drin)
        {
            aus.AddRange(ZwischenpunkteAufDemPlatz(platz, eintritt, pfad[^1], nummer));
            if (aus.Count == 0 || aus[^1] != pfad[^1]) aus.Add(pfad[^1]);
        }
        return aus;
    }

    /// <summary>
    /// Die Punkte zwischen <paramref name="von"/> und <paramref name="bis"/> (ohne diese beiden), mit denen man Brunnen, Kreuz, Bänke und Stände
    /// umgeht: Die Gerade, wenn nichts im Weg steht, sonst am ersten Hindernis um den Kreis herum (Tangente, ein Stück Kreisbogen, Tangente) auf der kürzeren Seite.
    /// Steht ein Ende dicht am Hindernis (Brunnenplatz, Kundenplatz), schrumpft der Kreis bis dorthin.
    /// </summary>
    private List<Vector3> PlatzZwischenpunkte(Vector3 von, Vector3 bis, int tiefe = 0)
    {
        var punkte = new List<Vector3>();
        if (tiefe > 4) return punkte;
        var d = new Vector3(bis.X - von.X, 0, bis.Z - von.Z);
        var laenge2 = d.LengthSquared();
        if (laenge2 < 1e-4f) return punkte;
        (Vector3 Mitte, float Radius)? erstes = null;
        var ersteT = float.MaxValue;
        foreach (var (mitte, radius) in _marktHindernisse)
        {
            var m = new Vector3(mitte.X, 0, mitte.Z);
            var abVon = new Vector3(von.X, 0, von.Z).DistanceTo(m);
            var abBis = new Vector3(bis.X, 0, bis.Z).DistanceTo(m);
            var r = Mathf.Min(radius + Wegrand, Mathf.Min(abVon, abBis) - 0.05f);
            if (r < 0.3f) continue;
            var t = Mathf.Clamp((m - new Vector3(von.X, 0, von.Z)).Dot(d) / laenge2, 0, 1);
            var q = new Vector3(von.X, 0, von.Z) + d * t;
            if (q.DistanceTo(m) >= r - 0.01f || t >= ersteT) continue;
            ersteT = t;
            erstes = (m, r);
        }
        if (erstes is not { } h) return punkte;

        // Um den Kreis herum: Tangentenpunkte von beiden Seiten, die kürzere Richtung nehmen
        Vector2 Auf(Vector3 v) => new(v.X - h.Mitte.X, v.Z - h.Mitte.Z);
        var wVon = Auf(von);
        var wBis = Auf(bis);
        var winkelVon = Mathf.Atan2(wVon.Y, wVon.X);
        var winkelBis = Mathf.Atan2(wBis.Y, wBis.X);
        var abwVon = Mathf.Acos(Mathf.Clamp(h.Radius / wVon.Length(), -1, 1));
        var abwBis = Mathf.Acos(Mathf.Clamp(h.Radius / wBis.Length(), -1, 1));
        var beste = (Laenge: float.MaxValue, Seite: 1, TVon: 0f, TBis: 0f, Spanne: 0f);
        foreach (var seite in new[] { 1, -1 })
        {
            var tVon = winkelVon + seite * abwVon;
            var tBis = winkelBis - seite * abwBis;
            var spanne = Mathf.PosMod(seite * (tBis - tVon), Mathf.Tau);
            var gesamt = Mathf.Sqrt(Mathf.Max(wVon.LengthSquared() - h.Radius * h.Radius, 0)) + h.Radius * spanne
                       + Mathf.Sqrt(Mathf.Max(wBis.LengthSquared() - h.Radius * h.Radius, 0));
            if (gesamt < beste.Laenge) beste = (gesamt, seite, tVon, tBis, spanne);
        }
        Vector3 PunktAmKreis(float winkel, float radius) => new(h.Mitte.X + Mathf.Cos(winkel) * radius, 0, h.Mitte.Z + Mathf.Sin(winkel) * radius);
        var ersterPunkt = PunktAmKreis(beste.TVon, h.Radius);
        var letzterPunkt = PunktAmKreis(beste.TBis, h.Radius);
        punkte.AddRange(PlatzZwischenpunkte(von, ersterPunkt, tiefe + 1));
        punkte.Add(ersterPunkt);
        var schritte = Mathf.CeilToInt(beste.Spanne / 0.6f);
        for (var k = 1; k < schritte; k++) // Sehnen des Kreisbogens berühren den Kreis nur, wenn die Zwischenpunkte weiter außen liegen
            punkte.Add(PunktAmKreis(beste.TVon + beste.Seite * beste.Spanne * k / schritte, h.Radius / Mathf.Cos(beste.Spanne / schritte / 2)));
        punkte.Add(letzterPunkt);
        punkte.AddRange(PlatzZwischenpunkte(letzterPunkt, bis, tiefe + 1));
        if (tiefe > 0) return punkte;
        // Punkte dicht hintereinander (von Kreisen, die sich überlappen) ergäben nur ein Zittern: zusammenfassen
        var glatt = new List<Vector3>();
        var davor = von;
        foreach (var punkt in punkte)
        {
            if (punkt.DistanceTo(davor) < 0.5f || punkt.DistanceTo(bis) < 0.5f) continue;
            glatt.Add(punkt);
            davor = punkt;
        }
        return glatt;
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Stellen für die Einwohner
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Sucht eine freie Stelle für einen Einwohner, fest aus Nummer und Zeitpunkt (kein Würfel), und belegt sie. Meist gesellt er sich
    /// zu einer Plauderrunde, in der schon jemand steht – allein redet keiner gern. Kundenplätze gibt es nur an belegten Ständen.
    /// −1, wenn der Markt voll ist (dann steht er irgendwo zwischen den Ständen).
    /// </summary>
    private int MarktstelleBelegen(int nummer, long zeitpunkt, MarktplatzAnsicht? platz, Volk volk)
    {
        if (!MarktV2) return BummelBelegen(nummer, zeitpunkt, 0, platz, volk); // Markt v3: erstes Ziel wie jedes weitere (Stadtansicht.Marktbummel.cs)
        // Nur die Stellen des Platzes, zu dem der Einwohner geht (ohne Angabe alle)
        var stellen = Enumerable.Range(0, _marktstellen.Count).Where(k => (platz is null || _marktstellen[k].Platz == platz) && _marktstellen[k].Fuer?.Invoke(volk) != false).ToArray();
        var anzahl = stellen.Length;
        if (anzahl == 0) return -1;
        var zahl = Streuung(nummer, zeitpunkt);
        var gewaehlt = -1;
        if ((zahl & 3) != 0)
            foreach (var k in stellen)
                if (gewaehlt < 0 && _marktstellen[k].Gruppe is var g and >= 0 && MarktstelleFrei(k)
                    && stellen.Any(x => _marktstellen[x].Gruppe == g && _marktBelegt[x] >= 0))
                    gewaehlt = k;
        for (var i = 0; i < anzahl && gewaehlt < 0; i++)
        {
            var k = stellen[(int)((zahl >> 8) % (uint)anzahl + i) % anzahl];
            if (MarktstelleFrei(k)) gewaehlt = k;
        }
        if (gewaehlt >= 0) _marktBelegt[gewaehlt] = nummer;
        return gewaehlt;
    }

    private bool MarktstelleFrei(int k) =>
        _marktBelegt[k] < 0 && (_marktstellen[k].Stand < 0 || _marktOffen && _marktstaende[_marktstellen[k].Stand].Auslage is not null);

    /// <summary>Gibt die Stelle wieder frei (nur, wenn dieser Einwohner sie hat).</summary>
    private void MarktstelleRaeumen(int k, int nummer)
    {
        if (k >= 0 && k < _marktBelegt.Length && _marktBelegt[k] == nummer) _marktBelegt[k] = -1;
    }

    private bool AufDemRundgang(int k) => k >= 0 && _marktstellen[k].Rundgang >= 0;

    /// <summary>
    /// Wo eine Stelle zur Spielminute <paramref name="minute"/> liegt und wohin man dort blickt. Wer schlendert, geht den Rundgang entlang:
    /// alle im Gleichschritt, jeder von seinem Wegpunkt aus versetzt – so holt keiner den anderen ein.
    /// </summary>
    private (Vector3 Ort, float Blick) MarktstelleLage(int k, double minute)
    {
        var s = _marktstellen[k];
        if (s.Rundgang < 0) return (s.Ort, s.Blick);
        var platz = s.Platz!;
        var sekundenJeMinute = _simulation is null ? 1 : _simulation.Takt.RundenDauerSekunden / Reichsgilde.Core.Zeit.Spielzeit.MinutenProTag;
        var weit = (float)((platz.RundgangBis[s.Rundgang] + SchlenderTempo * sekundenJeMinute * minute) % platz.RundgangLaenge);
        var i = Array.FindLastIndex(platz.RundgangBis, b => b <= weit);
        var von = platz.Rundgang[i];
        var bis = platz.Rundgang[(i + 1) % platz.Rundgang.Length];
        var stueck = (i + 1 < platz.RundgangBis.Length ? platz.RundgangBis[i + 1] : platz.RundgangLaenge) - platz.RundgangBis[i];
        var richtung = bis - von;
        return (von.Lerp(bis, stueck > 0 ? (weit - platz.RundgangBis[i]) / stueck : 0), Mathf.Atan2(richtung.X, richtung.Z));
    }
}
