using Godot;
using Reichsgilde.Core.Gefahren;

namespace Reichsgilde;

/// <summary>
/// Dachkante und Hülle eines brennenden Hauses (Teil der <c>partial class Stadtansicht</c>; Nutzerwunsch 10.12.2026 „Flamme an der Traufe, Zeilenhäuser mit Brandschaden“):
/// <list type="bullet">
/// <item><b>Dachkante</b> (<see cref="DachkantePunkt"/>): Wo die <see cref="Flammenzunge"/> ansetzt und ankommt. Bei einem Modell aus seinen Ecken (die äußersten Ecken zur Gegenseite hin,
/// davon die höchsten: Traufe bzw. Mauerkrone, nicht die Spitze eines Turmdachs), bei einem Haus der Häuserzeilen aus seinem Körper (Rechteck und Traufhöhe, <see cref="ZeilenKoerperFuer"/>).</item>
/// <item><b>Rußhülle</b> (<see cref="ZeilenBrandschadenSetzen"/>): Ein Haus der Häuserzeilen ist Teil eines Abschnittsnetzes und kein eigenes Modell, die Materialschichten
/// der Einzelhäuser (<c>BrandschadenSetzen</c>) greifen dort nicht. Statt ihrer liegt über dem Haus eine dünne Hülle (Wände, Giebel, Dach aus seinen Maßen) mit denselben Schichten:
/// <c>brand_wand.gdshader</c> an den Wänden, die Rußschicht (<see cref="RussSchichtHaus"/>) am Dach; sie wachsen mit dem Brand (<see cref="Brandgrad"/>).</item>
/// </list>
/// </summary>
public partial class Stadtansicht
{
    /// <summary>
    /// Ein Punkt an der Dachkante des Hauses an der Seite <paramref name="richtung"/> (waagerecht, Länge 1, aus dem Haus hinaus; Stadtkoordinaten):
    /// <paramref name="einwaerts"/> Meter nach innen versetzt, <paramref name="ueber"/> Meter über die Traufe gehoben.
    /// </summary>
    private Vector3 DachkantePunkt(Blitzziel ziel, ModellInstanz? modell, Vector3 richtung, float einwaerts, float ueber)
    {
        Vector3 kante;
        if (modell is not null && IsInstanceValid(modell.Wurzel) && ModellKante(modell.Wurzel, richtung) is { } ecke) kante = ecke;
        else if (modell is null && FuellhausBei(ziel) is { } fuell && ModellKante(fuell.Stufe0, richtung) is { } fuellKante) kante = fuellKante; // Füllhaus: eigenes Modell in der Zeile
        else if (modell is null && ziel.Kennung.StartsWith("zeile:", StringComparison.Ordinal) && _zeilenKoerper.Count > 0)
        {
            var (lage, halb, mass) = ZeilenKoerperFuer(ziel)[0];
            var (u, v) = (lage.Basis.X.Normalized(), lage.Basis.Z.Normalized());
            var (du, dv) = (richtung.Dot(u), richtung.Dot(v));
            var t = Mathf.Min(Mathf.Abs(du) > 1e-4f ? halb.X / Mathf.Abs(du) : float.MaxValue, Mathf.Abs(dv) > 1e-4f ? halb.Y / Mathf.Abs(dv) : float.MaxValue);
            var traufe = mass?.Traufe ?? (float)Math.Max(ziel.Hoehe, 4) * 0.62f;
            kante = new Vector3(lage.Origin.X + richtung.X * t, lage.Origin.Y + traufe, lage.Origin.Z + richtung.Z * t);
        }
        else
        {
            var (mitte, halb, boden, hoehe) = Rahmen(ziel, modell);
            kante = KantePunkt(mitte, halb, richtung, boden + hoehe * 0.62f, 0f);
        }
        return kante - richtung * einwaerts + Vector3.Up * ueber;
    }

    /// <summary>
    /// Das Füllhaus (<see cref="Fuellhaus"/>, eigenes Modell im Abschnitt einer Zeile), das zur Mitte des Ziels gehört: dessen Umriss sie höchstens 1 m verfehlt; sonst null.
    /// Gemessen im gedrehten Raum des Modells: An einer schrägen Straße reichte der Kasten in Stadtrichtung bis über den Nachbarn.
    /// </summary>
    private Fuellhaus? FuellhausBei(Blitzziel ziel)
    {
        Fuellhaus? bestes = null;
        var beste = 1f;
        var stadt = GlobalTransform.AffineInverse();
        foreach (var f in _fuellhaeuser.Values.SelectMany(l => l))
        {
            if (!IsInstanceValid(f.Stufe0)) continue;
            var (min, max) = BlitzUmriss(f.Stufe0);
            if (min.X > max.X) continue;
            var lage = stadt * f.Stufe0.GlobalTransform; // Modell → Stadt
            var p = lage.AffineInverse() * new Vector3((float)ziel.X, lage.Origin.Y, (float)ziel.Z);
            var dx = Mathf.Max(Mathf.Max(min.X - p.X, p.X - max.X), 0f) * lage.Basis.X.Length();
            var dz = Mathf.Max(Mathf.Max(min.Z - p.Z, p.Z - max.Z), 0f) * lage.Basis.Z.Length();
            if (dx * dx + dz * dz <= beste) (bestes, beste) = (f, dx * dx + dz * dz);
        }
        return bestes;
    }

    /// <summary>Das Nahmodell des Füllhauses am Ziel (<see cref="FuellhausBei"/>), sonst null.</summary>
    private ModellInstanz? FuellmodellBei(Blitzziel ziel) =>
        FuellhausBei(ziel) is { } fuell ? _alleModelle.FirstOrDefault(m => m.Wurzel == fuell.Stufe0) : null;

    /// <summary>
    /// Die Dachkante eines Modells zur Seite <paramref name="richtung"/>: unter den Ecken der Netze (ohne Gerüst, Fahne, Wappen, unsichtbare Teile; nur die oberen 60 % der Höhe, nicht der Anleger am Boden) die äußersten in dieser Richtung
    /// (0,6 m Streifen), davon die höchsten (0,6 m unter dem höchsten): ihr Mittelpunkt, auf der Höhe der höchsten. Null, wenn das Modell keine Ecken hat.
    /// </summary>
    private Vector3? ModellKante(Node3D wurzel, Vector3 richtung)
    {
        var stadt = GlobalTransform.AffineInverse() * wurzel.GlobalTransform;
        var punkte = new List<Vector3>();
        foreach (var teil in wurzel.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
        {
            if (Nebenteil(teil.Name.ToString()) || !teil.Visible || teil.Mesh is not { } netz) continue;
            var lage = stadt * LageUnter(wurzel, teil);
            for (var f = 0; f < netz.GetSurfaceCount(); f++)
                foreach (var ecke in netz.SurfaceGetArrays(f)[(int)Mesh.ArrayType.Vertex].AsVector3Array())
                    punkte.Add(lage * ecke);
        }
        if (punkte.Count == 0) return null;
        // Nur der Baukörper zählt, nicht, was am Boden daneben liegt (Anleger, Sockel, Treppen): Ecken ab 40 % der Höhe des Modells
        var (unten, hoechste) = (punkte.Min(p => p.Y), punkte.Max(p => p.Y));
        punkte = punkte.Where(p => p.Y >= unten + 0.4f * (hoechste - unten)).ToList();
        float Weg(Vector3 p) => p.X * richtung.X + p.Z * richtung.Z;
        var aussen = punkte.Max(Weg);
        var streifen = punkte.Where(p => Weg(p) >= aussen - 0.6f).ToList();
        var oben = streifen.Max(p => p.Y);
        var spitzen = streifen.Where(p => p.Y >= oben - 0.6f).ToList();
        return new Vector3(spitzen.Average(p => p.X), oben, spitzen.Average(p => p.Z));
    }

    /// <summary>
    /// Der Brandschaden an einem Haus der Häuserzeilen (<paramref name="zeile"/> = der leere Träger des Feuers, <see cref="Blitzansicht.Zeile"/>): eine Hülle über den Körpern des Hauses
    /// mit der Wandschicht <c>brand_wand.gdshader</c> (Fahnen über den Fenstern, Schleier) und der Rußschicht auf dem Dach; beide wachsen mit dem Brandgrad, den
    /// <see cref="BraendeAktualisieren"/> über den Träger findet. Die Hülle hängt am Träger und geht mit ihm. Ein Füllhaus (eigenes Modell) bekommt statt der Hülle die Schichten
    /// der Einzelhäuser; <see cref="Blitzansicht.Fuell"/> merkt es sich, damit der Schaden zum Jahreswechsel abgenommen werden kann.
    /// Ein erneuter Aufruf (<paramref name="erneut"/>: Abschnitt neu gebaut, <see cref="ZeilenAbschnittWeg"/>) ersetzt den Ruß und behält seinen Stand; steht das Haus nicht mehr, fällt er weg.
    /// </summary>
    private void ZeilenBrandschadenSetzen(Blitzansicht a, ModellInstanz zeile, bool erneut)
    {
        var wurzel = zeile.Wurzel;
        if (!IsInstanceValid(wurzel)) return;
        var ziel = a.Einschlag.Ziel;
        var traeger = wurzel.GetInstanceId();
        _brandgrade.TryGetValue(traeger, out var vorher);
        foreach (var (teil, _) in _brandhuellen)
            if (IsInstanceValid(teil) && teil.GetParent() == wurzel) teil.QueueFree();
        (float Dach, float Holz)? bisher = vorher is null ? null : (vorher.DachWert, vorher.HolzWert);
        var (dachStand, holzStand) = Russstand.Anfang(bisher, _braende.ContainsKey("blitz:" + ziel.Kennung));
        (a.Fuell, a.Abschnitt) = (null, null);
        if (FuellhausBei(ziel) is { } haus && FuellmodellBei(ziel) is { } fuellModell)
        {
            // Ein Füllhaus ist ein eigenes Modell: Es bekommt die Schichten der Einzelhäuser (BrandschadenSetzen), und sein Brandgrad folgt dem Feuer am Träger.
            // Hat es durch ein anderes Ziel schon Ruß, bleibt dessen Stand, und beide Träger teilen ihn
            (a.Fuell, a.Abschnitt) = (fuellModell, haus.Wurzel.GetParent() as Node3D);
            BrandschadenSetzen(fuellModell, true, (dachStand, holzStand));
            if (_brandgrade.TryGetValue(fuellModell.Wurzel.GetInstanceId(), out var fuellGrad)) _brandgrade[traeger] = fuellGrad;
            return;
        }
        var koerper = ZeilenKoerperFuer(ziel);
        // Nach einem Neubau nur dasselbe Haus: keinen geschätzten Körper und nicht den Nachbarn
        var fuss = koerper[0].Lage.Origin;
        var soll = a.Mitte ?? new Vector3((float)ziel.X, fuss.Y, (float)ziel.Z); // stand hier vorher ein Füllhaus, zählt die Mitte des Ziels
        if (erneut && (koerper[0].Mass is null || fuss.DistanceTo(soll) > 1f))
        {
            _brandgrade.Remove(traeger); // das Haus ist weg, ein späterer Bau fängt sauber an
            return;
        }
        a.Mitte = fuss;
        a.Abschnitt = ZeilenAbschnittVon(koerper[0].Lage);
        IReadOnlyList<FensterAnker> fenster = a.Anker?.Fenster ?? new List<FensterAnker>();
        var grad = new Brandgrad(dachStand, holzStand);
        _brandgrade[traeger] = grad;
        var wand = new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/shader/brand_wand.gdshader"), RenderPriority = 1 };
        wand.SetShaderParameter("oeffnungen", OeffnungenTextur(fenster, ziel.Kennung));
        wand.SetShaderParameter("oeffnungen_anzahl", fenster.Count);
        wand.SetShaderParameter("fahnen_laenge", WandFahnenLaenge);
        wand.SetShaderParameter("fahnen_wuchs", grad.HolzWert);
        grad.Holz.Add(g => wand.SetShaderParameter("fahnen_wuchs", g));
        var hoehe = (float)Math.Max(ziel.Hoehe, 4);
        var n = 0;
        foreach (var (lage, halb, mass) in koerper)
        {
            var name = "Brandhuelle" + n++;
            var m = mass ?? new ZeilenMass(hoehe * 0.62f, hoehe - 0.3f, 0.2f, true);
            var abschnitt = ZeilenAbschnittVon(lage);
            void Teil(string zusatz, Mesh netz, Transform3D ort, Huellenstufe stufe)
            {
                var teil = new MeshInstance3D { Name = name + zusatz, Mesh = netz, Transform = ort, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
                // Godot misst die Sichtweite zur Mitte des Umrisses. Mit dem Umriss des Abschnittsnetzes, zu dem das Teil gehört, wechseln beide im selben Augenblick;
                // sortiert wird die durchsichtige Schicht weiter nach dem Haus (Ursprung des Teils)
                if (Zeilennetz(stufe) is { } vorbild && abschnitt?.GetNodeOrNull<MeshInstance3D>(vorbild) is { } netzteil)
                {
                    teil.CustomAabb = ort.AffineInverse() * (netzteil.Transform * netzteil.GetAabb());
                    teil.SortingUseAabbCenter = false;
                }
                wurzel.AddChild(teil);
                _brandhuellen.Add((teil, stufe));
            }
            if (m.Schnitt is not { } schnitt)
            {
                Teil("", HuelleNetz(halb, m, wand, RussSchichtHaus(false, grad)), lage, Huellenstufe.Immer);
                continue;
            }
            // Dickes Stroh steht über der gerechneten Dachebene: Dort trägt ein Ausschnitt des Strohnetzes den Ruß, je einer für die Nah- und die Fernfassung
            // Die Höhe bleibt die der Stadt: strohdach.gdshader rechnet mit ihr
            var unterHaus = new Vector3(lage.Origin.X, 0f, lage.Origin.Z);
            var nah = StrohRussNetz(abschnitt?.GetNodeOrNull<MeshInstance3D>("Dach"), schnitt.StrohNah, unterHaus, grad);
            var fern = StrohRussNetz(abschnitt?.GetNodeOrNull<MeshInstance3D>("DachFern"), schnitt.StrohFern, unterHaus, grad);
            var stroh = nah is not null && fern is not null;
            if (stroh)
            {
                Teil("_Stroh", nah!, new Transform3D(Basis.Identity, unterHaus), Huellenstufe.StrohNah);
                Teil("_StrohFern", fern!, new Transform3D(Basis.Identity, unterHaus), Huellenstufe.StrohFern);
            }
            Teil("", HuelleNetz(halb, m, wand, stroh ? null : RussSchichtHaus(false, grad)), lage, Huellenstufe.Haus);
            // Das Klotznetz (freie und Ego-Kamera aus der Ferne) hat eigene Maße und ein ebenes Dach
            Teil("_Klotz", HuelleNetz(schnitt.KlotzHalb, new ZeilenMass(m.Traufe, schnitt.KlotzFirst, 0f, true), wand, RussSchichtHaus(stroh, grad)), schnitt.Klotz, Huellenstufe.Klotz);
        }
        BrandhuellenStufeSetzen();
    }

    /// <summary>
    /// Traf dieses Jahr schon ein anderer Einschlag dasselbe Haus der Zeilen, übernimmt der neue dessen Träger samt Hülle und Rußstand (<see cref="Russstand.Anderer"/>):
    /// Eine zweite Hülle legte sauberes Stroh über das schwarze. Glimmt das alte Feuer nur noch, macht es dem neuen Platz. Wahr = übernommen.
    /// </summary>
    private bool ZeilenrussUebernehmen(Blitzansicht a)
    {
        var alter = Russstand.Anderer(_blitze.Values, a, x => ReferenceEquals(x, a) || x.Zeile is { } t && IsInstanceValid(t.Wurzel) ? x.Einschlag.Ziel.Kennung : null);
        if (alter?.Zeile is not { } zeile) return false;
        a.Zeile = zeile;
        // Ohne Stand (Haus inzwischen ersetzt) bringt der Einschlag seinen Ruß selbst an
        if (alter.Russ && _brandgrade.ContainsKey(zeile.Wurzel.GetInstanceId()))
            (a.Russ, a.Fuell, a.Abschnitt, a.Mitte) = (true, alter.Fuell, alter.Abschnitt, alter.Mitte);
        var kennung = "blitz:" + a.Einschlag.Ziel.Kennung;
        if (_braende.TryGetValue(kennung, out var brand) && Russstand.GemeinsamesEnde(brand.FlammenEnde, a.Einschlag.Minute, a.Einschlag.BrandEnde) is null)
        {
            if (IsInstanceValid(brand.Wurzel)) brand.Wurzel.QueueFree();
            _braende.Remove(kennung);
        }
        return true;
    }

    /// <summary>Wurde der Abschnitt, an dem der Ruß dieses Hauses hängt, inzwischen entfernt (Neubau in der Zeile)? Dann muss der Ruß erneut angebracht werden.</summary>
    private static bool ZeilenAbschnittWeg(Blitzansicht a) => a.Abschnitt is { } knoten && (!IsInstanceValid(knoten) || knoten.IsQueuedForDeletion());

    /// <summary>
    /// Brennt im selben Füllhaus schon ein anderes Ziel, bekommt dieses kein zweites Feuer über dieselben Fenster und Lichter: Beide Kennungen teilen das vorhandene,
    /// und es brennt, bis das letzte aus ist (<see cref="Russstand.GemeinsamesEnde"/>). Glimmt das andere nur noch, weicht es dem neuen Feuer. Wahr = geteilt.
    /// </summary>
    private bool FuellbrandTeilen(Blitzansicht a, string kennung)
    {
        if (a.Fuell is not { } fuell) return false;
        foreach (var andere in _blitze.Values)
        {
            if (ReferenceEquals(andere, a) || andere.Fuell?.Wurzel != fuell.Wurzel) continue;
            var ihre = "blitz:" + andere.Einschlag.Ziel.Kennung;
            if (!_braende.TryGetValue(ihre, out var brand) || !IsInstanceValid(brand.Wurzel) || brand.Wurzel.IsQueuedForDeletion()) continue;
            if (Russstand.GemeinsamesEnde(brand.FlammenEnde, a.Einschlag.Minute, a.Einschlag.BrandEnde) is { } ende)
            {
                brand.FlammenEnde = ende;
                _braende[kennung] = brand;
                GD.Print($"[feuer] Brand: {kennung} teilt das Feuer von {ihre} im selben Füllhaus, Flammen bis Spielminute {ende}");
                return true;
            }
            brand.Wurzel.QueueFree();
            _braende.Remove(ihre);
        }
        return false;
    }

    /// <summary>Ein Füllhaus wird mit seinem Abschnitt entfernt: gemerkte Stände und Originalstoffe seiner Netze vergessen. Den Rußstand kennt noch der Träger des Feuers.</summary>
    private void FuellbrandVergessen(Fuellhaus f)
    {
        if (!IsInstanceValid(f.Stufe0) || !_brandgrade.Remove(f.Stufe0.GetInstanceId())) return;
        foreach (var teil in f.Wurzel.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
            for (var i = 0; i < (teil.Mesh?.GetSurfaceCount() ?? 0); i++) _brandOriginale.Remove((teil.GetInstanceId(), i));
    }

    /// <summary>Welcher Fassung der Zeilen ein Teil der Rußhülle folgt (<see cref="BrandhuellenStufeSetzen"/>).</summary>
    private enum Huellenstufe { Immer, Haus, StrohNah, StrohFern, Klotz }

    /// <summary>Der Name des Abschnittsnetzes, über dem ein Teil der Hülle liegt (<see cref="ZeilenAbschnittBauen"/>).</summary>
    private static string? Zeilennetz(Huellenstufe stufe) => stufe switch
    {
        Huellenstufe.Haus => "Netz",
        Huellenstufe.StrohNah => "Dach",
        Huellenstufe.StrohFern => "DachFern",
        Huellenstufe.Klotz => "Klotz",
        _ => null,
    };

    private readonly List<(MeshInstance3D Teil, Huellenstufe Stufe)> _brandhuellen = new();

    /// <summary>
    /// Zeigt von jeder Rußhülle die Teile der Fassung, die gerade steht: mit denselben Regeln und Sichtweiten wie die Netze der Zeilen (<see cref="ZeilenFernstufePruefen"/>,
    /// <see cref="ZeilenDaecherAktualisieren"/>). Läuft nur beim Wechsel der Fassung und bei einer neuen Hülle, nicht jedes Bild.
    /// </summary>
    private void BrandhuellenStufeSetzen()
    {
        _brandhuellen.RemoveAll(h => !IsInstanceValid(h.Teil));
        foreach (var (teil, stufe) in _brandhuellen)
        {
            if (stufe == Huellenstufe.Immer) continue;
            var klotz = stufe == Huellenstufe.Klotz;
            teil.Visible = stufe switch
            {
                Huellenstufe.Klotz => _zeilenFernModus is 1 or 2,
                Huellenstufe.StrohNah => _zeilenFernModus != 1 && _zeilenDachNah,
                Huellenstufe.StrohFern => _zeilenFernModus != 1 && !_zeilenDachNah,
                _ => _zeilenFernModus != 1,
            };
            var (weit, spiel) = _zeilenFernModus == 2 ? (ZeilenFernAbstand, ZeilenFernSpiel) : (0f, 0f);
            if (klotz) (teil.VisibilityRangeBegin, teil.VisibilityRangeBeginMargin) = (weit, spiel);
            else (teil.VisibilityRangeEnd, teil.VisibilityRangeEndMargin) = (weit, spiel);
        }
    }

    /// <summary>
    /// Das Stroh eines Hauses aus dem Dachnetz seines Abschnitts, 1,5 cm angehoben, in zwei Flächen: 0 das Stroh mit der Rußfarbe (deckt das saubere darunter, Schnee und Nässe
    /// bleiben), 1 die Rußschicht (<see cref="RussSchicht"/>) ohne die Fransen am Saum, deren Lücken sie sonst als dunkle Streifen füllte. Null, wenn dort kein Stroh liegt.
    /// Die Ecken zählen ab <paramref name="ursprung"/> (Stadtkoordinaten, Höhe 0).
    /// </summary>
    private ArrayMesh? StrohRussNetz(MeshInstance3D? dach, Brandausschnitt.Band band, Vector3 ursprung, Brandgrad grad)
    {
        const float hebt = 0.015f;
        if (band.Zahl == 0 || dach?.Mesh is not ArrayMesh quellnetz || quellnetz.GetSurfaceCount() == 0) return null;
        var felder = quellnetz.SurfaceGetArrays(0);
        var ecken = felder[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var normalen = felder[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var tangenten = felder[(int)Mesh.ArrayType.Tangent].AsFloat32Array();
        var uv = felder[(int)Mesh.ArrayType.TexUV].AsVector2Array();
        var uv2 = felder[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
        var farben = felder[(int)Mesh.ArrayType.Color].AsColorArray();
        var index = felder[(int)Mesh.ArrayType.Index].AsInt32Array();
        var (halme, quelle) = Brandausschnitt.Dreiecke(index, band);
        if (halme.Length == 0) return null;

        Godot.Collections.Array Grund(int[] woher, int[] dreiecke)
        {
            var aus = new Godot.Collections.Array();
            aus.Resize((int)Mesh.ArrayType.Max);
            aus[(int)Mesh.ArrayType.Vertex] = Array.ConvertAll(woher, i => ecken[i] + normalen[i] * hebt - ursprung);
            aus[(int)Mesh.ArrayType.Normal] = Array.ConvertAll(woher, i => normalen[i]);
            aus[(int)Mesh.ArrayType.Index] = dreiecke;
            return aus;
        }

        var netz = new ArrayMesh();
        var stroh = Grund(quelle, halme);
        var neueTangenten = new float[quelle.Length * 4];
        for (var i = 0; i < quelle.Length; i++) Array.Copy(tangenten, quelle[i] * 4, neueTangenten, i * 4, 4);
        stroh[(int)Mesh.ArrayType.Tangent] = neueTangenten;
        stroh[(int)Mesh.ArrayType.TexUV] = Array.ConvertAll(quelle, i => uv[i]);
        stroh[(int)Mesh.ArrayType.TexUV2] = Array.ConvertAll(quelle, i => uv2[i]);
        stroh[(int)Mesh.ArrayType.Color] = Array.ConvertAll(quelle, i => farben[i]);
        netz.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, stroh);
        netz.SurfaceSetMaterial(0, FuellRussStoff(ZeilenStrohStoff(), "Stroh", grad, mitSchicht: false));

        // Die Fransen liegen im Maskenband der zweiten UV-Ebene (strohdach.gdshader: UV2.y > 0.5)
        var (haut, hautQuelle) = Brandausschnitt.Dreiecke(index, band, i => uv2[i].Y > 0.5f);
        if (haut.Length > 0)
        {
            netz.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, Grund(hautQuelle, haut));
            netz.SurfaceSetMaterial(1, RussSchichtHaus(true, grad));
        }
        return netz;
    }

    /// <summary>Länge der Rußfahnen an Wänden, als Vielfaches der ursprünglichen (Nutzerwunsch 10.12.2026: kräftigere Verkohlung).</summary>
    private const float WandFahnenLaenge = 1.4f;

    /// <summary>
    /// Das Netz der Hülle im Raum des Körpers (x Breite, z Tiefe, y nach oben, Ursprung am Boden in der Mitte): Fläche 0 die Wände samt Giebeldreiecken (<paramref name="wand"/>),
    /// Fläche 1 die beiden Dachflächen (<paramref name="dach"/>; null = ohne, dann trägt das Stroh den Ruß, <see cref="StrohRussNetz"/>). Der First läuft beim Giebelhaus in die Tiefe, beim Traufhaus entlang der Breite (<see cref="ZeilenMass.Giebel"/>).
    /// Kragt das Obergeschoss zur Straße (+Z) vor, folgt ihm die Wand (<see cref="ZeilenMass.Krag"/>).
    /// Die Wände stehen 5 cm, das Dach 12 cm vor dem Haus, damit sie nicht mit dem Netz streiten.
    /// </summary>
    private static ArrayMesh HuelleNetz(Vector2 halb, ZeilenMass mass, Material wand, Material? dach)
    {
        const float aus = 0.05f, hebt = 0.12f, ueberFirst = 0.2f;
        var giebel = mass.Giebel;
        var (breiteS, laengeR) = giebel ? (halb.X, halb.Y) : (halb.Y, halb.X); // Halbe Wandbreite quer zum First und halbe Länge entlang
        var (traufe, first) = (mass.Traufe, Mathf.Max(mass.First, mass.Traufe + 0.5f));
        Vector3 P(float s, float r, float y) => giebel ? new Vector3(s, y, r) : new Vector3(r, y, s);
        var (sAchse, rAchse) = giebel ? (Vector3.Right, Vector3.Back) : (Vector3.Back, Vector3.Right);

        var waende = new SurfaceTool();
        waende.Begin(Mesh.PrimitiveType.Triangles);
        var dachflaechen = new SurfaceTool();
        dachflaechen.Begin(Mesh.PrimitiveType.Triangles);
        static void Dreieck(SurfaceTool st, Vector3 a, Vector3 b, Vector3 c, Vector3 normale)
        {
            st.SetNormal(normale);
            // Godot zeichnet Dreiecke im Uhrzeigersinn (von außen gesehen) als Vorderseite: die Reihenfolge nach der Normalen richten
            var reihe = (b - a).Cross(c - a).Dot(normale) > 0 ? new[] { a, c, b } : new[] { a, b, c };
            foreach (var p in reihe) st.AddVertex(p);
        }
        foreach (var z in new[] { 1f, -1f })
        {
            // Langseite (unter der Traufe) und Stirnseite (Rechteck plus Giebeldreieck)
            var (a, b, c, d) = (P(z * (breiteS + aus), -laengeR - aus, 0f), P(z * (breiteS + aus), laengeR + aus, 0f), P(z * (breiteS + aus), laengeR + aus, traufe), P(z * (breiteS + aus), -laengeR - aus, traufe));
            Dreieck(waende, a, b, c, sAchse * z);
            Dreieck(waende, a, c, d, sAchse * z);
            // Zur Straße kragt das Obergeschoss vor: Dort knickt die Wand an der Unterkante der Balken nach außen, sonst läge ihr oberer Teil im Haus
            var krag = z > 0f ? mass.Krag : 0f;
            var knick = krag > 0f ? Mathf.Min(mass.KragAb, traufe) : 0f;
            var (unten, vorn) = (z * (laengeR + aus), z * (laengeR + krag + aus));
            if (krag > 0f)
            {
                var (i, j, k, l) = (P(-breiteS - aus, unten, 0f), P(breiteS + aus, unten, 0f), P(breiteS + aus, unten, knick), P(-breiteS - aus, unten, knick));
                Dreieck(waende, i, j, k, rAchse * z);
                Dreieck(waende, i, k, l, rAchse * z);
                var (untenLinks, untenRechts) = (P(-breiteS - aus, vorn, knick), P(breiteS + aus, vorn, knick));
                Dreieck(waende, l, k, untenRechts, Vector3.Down);
                Dreieck(waende, l, untenRechts, untenLinks, Vector3.Down);
                foreach (var seite in new[] { 1f, -1f }) // die beiden Wangen des Vorsprungs
                {
                    var (p0, p1, p2, p3) = (P(seite * (breiteS + aus), unten, knick), P(seite * (breiteS + aus), vorn, knick), P(seite * (breiteS + aus), vorn, traufe), P(seite * (breiteS + aus), unten, traufe));
                    Dreieck(waende, p0, p1, p2, sAchse * seite);
                    Dreieck(waende, p0, p2, p3, sAchse * seite);
                }
            }
            var (e, f, g, h) = (P(-breiteS - aus, vorn, knick), P(breiteS + aus, vorn, knick), P(breiteS + aus, vorn, traufe), P(-breiteS - aus, vorn, traufe));
            Dreieck(waende, e, f, g, rAchse * z);
            Dreieck(waende, e, g, h, rAchse * z);
            Dreieck(waende, h, g, P(0f, vorn, first), rAchse * z);
        }
        var netz = new ArrayMesh();
        waende.Commit(netz);
        netz.SurfaceSetMaterial(0, wand);
        if (dach is null) return netz;
        // Dach: die Traufkante steht um den Überstand weiter außen und entsprechend tiefer (gleiche Neigung wie First und Wandkante)
        var neigung = (first - traufe) / Mathf.Max(breiteS, 0.5f);
        var (traufeAussen, tiefe) = (breiteS + mass.Ueberstand, traufe - mass.Ueberstand * neigung);
        var (hinten, vorne) = (-laengeR - ueberFirst, laengeR + mass.Krag + ueberFirst); // vorn bis über den Vorsprung
        foreach (var z in new[] { 1f, -1f })
        {
            var normale = (sAchse * z * neigung + Vector3.Up).Normalized();
            var versatz = normale * hebt;
            var (e0, e1, g1, g0) = (P(z * traufeAussen, hinten, tiefe) + versatz, P(z * traufeAussen, vorne, tiefe) + versatz, P(0f, vorne, first) + versatz, P(0f, hinten, first) + versatz);
            Dreieck(dachflaechen, e0, e1, g1, normale);
            Dreieck(dachflaechen, e0, g1, g0, normale);
        }
        dachflaechen.Commit(netz);
        netz.SurfaceSetMaterial(1, dach);
        return netz;
    }
}
