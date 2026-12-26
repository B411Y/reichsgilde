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
    /// mit der Wandschicht <c>brand_wand.gdshader</c> (Fahnen über den <paramref name="fenster"/>, Schleier) und der Rußschicht auf dem Dach; beide wachsen mit dem Brandgrad, den
    /// <see cref="BraendeAktualisieren"/> über den Träger findet. Die Hülle hängt am Träger und geht mit ihm. Ein Füllhaus (eigenes Modell) bekommt statt der Hülle die Schichten der Einzelhäuser; es wird zurückgegeben, damit der Schaden zum Jahreswechsel abgenommen werden kann.
    /// </summary>
    private ModellInstanz? ZeilenBrandschadenSetzen(ModellInstanz zeile, Blitzziel ziel, IReadOnlyList<FensterAnker> fenster)
    {
        const string merke = "rg_brandschaden";
        var wurzel = zeile.Wurzel;
        if (!IsInstanceValid(wurzel) || wurzel.HasMeta(merke)) return null;
        wurzel.SetMeta(merke, true);
        var brennt = _braende.Values.Any(b => IsInstanceValid(b.Wurzel) && b.Wurzel.GetParent() == wurzel);
        if (FuellmodellBei(ziel) is { } fuellModell)
        {
            // Ein Füllhaus ist ein eigenes Modell: Es bekommt die Schichten der Einzelhäuser (BrandschadenSetzen), und sein Brandgrad folgt dem Feuer am Träger
            BrandschadenSetzen(fuellModell, true);
            if (_brandgrade.TryGetValue(fuellModell.Wurzel.GetInstanceId(), out var fuellGrad))
            {
                _brandgrade[wurzel.GetInstanceId()] = fuellGrad;
                if (brennt) fuellGrad.Setzen(0f, 0f);
            }
            return fuellModell;
        }
        var grad = new Brandgrad(brennt ? 0f : 1f);
        _brandgrade[wurzel.GetInstanceId()] = grad;
        var wand = new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/shader/brand_wand.gdshader"), RenderPriority = 1 };
        wand.SetShaderParameter("oeffnungen", OeffnungenTextur(fenster, ziel.Kennung));
        wand.SetShaderParameter("oeffnungen_anzahl", fenster.Count);
        wand.SetShaderParameter("fahnen_laenge", WandFahnenLaenge);
        wand.SetShaderParameter("fahnen_wuchs", grad.HolzWert);
        grad.Holz.Add(g => wand.SetShaderParameter("fahnen_wuchs", g));
        var dach = RussSchichtHaus(false, grad);
        var hoehe = (float)Math.Max(ziel.Hoehe, 4);
        var n = 0;
        foreach (var (lage, halb, mass) in ZeilenKoerperFuer(ziel))
        {
            var huelle = new MeshInstance3D
            {
                Name = "Brandhuelle" + n++, Mesh = HuelleNetz(halb, mass ?? new ZeilenMass(hoehe * 0.62f, hoehe - 0.3f, 0.2f, true), wand, dach),
                Transform = lage, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            wurzel.AddChild(huelle);
        }
        return null;
    }

    /// <summary>Länge der Rußfahnen an Wänden, als Vielfaches der ursprünglichen (Nutzerwunsch 10.12.2026: kräftigere Verkohlung).</summary>
    private const float WandFahnenLaenge = 1.4f;

    /// <summary>
    /// Das Netz der Hülle im Raum des Körpers (x Breite, z Tiefe, y nach oben, Ursprung am Boden in der Mitte): Fläche 0 die Wände samt Giebeldreiecken (<paramref name="wand"/>),
    /// Fläche 1 die beiden Dachflächen (<paramref name="dach"/>). Der First läuft beim Giebelhaus in die Tiefe, beim Traufhaus entlang der Breite (<see cref="ZeilenMass.Giebel"/>).
    /// Die Wände stehen 5 cm, das Dach 12 cm vor dem Haus, damit sie nicht mit dem Netz streiten.
    /// </summary>
    private static ArrayMesh HuelleNetz(Vector2 halb, ZeilenMass mass, Material wand, Material dach)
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
            var (e, f, g, h) = (P(-breiteS - aus, z * (laengeR + aus), 0f), P(breiteS + aus, z * (laengeR + aus), 0f), P(breiteS + aus, z * (laengeR + aus), traufe), P(-breiteS - aus, z * (laengeR + aus), traufe));
            Dreieck(waende, e, f, g, rAchse * z);
            Dreieck(waende, e, g, h, rAchse * z);
            Dreieck(waende, h, g, P(0f, z * (laengeR + aus), first), rAchse * z);
        }
        // Dach: die Traufkante steht um den Überstand weiter außen und entsprechend tiefer (gleiche Neigung wie First und Wandkante)
        var neigung = (first - traufe) / Mathf.Max(breiteS, 0.5f);
        var (traufeAussen, tiefe) = (breiteS + mass.Ueberstand, traufe - mass.Ueberstand * neigung);
        var laengeD = laengeR + ueberFirst;
        foreach (var z in new[] { 1f, -1f })
        {
            var normale = (sAchse * z * neigung + Vector3.Up).Normalized();
            var versatz = normale * hebt;
            var (e0, e1, g1, g0) = (P(z * traufeAussen, -laengeD, tiefe) + versatz, P(z * traufeAussen, laengeD, tiefe) + versatz, P(0f, laengeD, first) + versatz, P(0f, -laengeD, first) + versatz);
            Dreieck(dachflaechen, e0, e1, g1, normale);
            Dreieck(dachflaechen, e0, g1, g0, normale);
        }
        var netz = new ArrayMesh();
        waende.Commit(netz);
        netz.SurfaceSetMaterial(0, wand);
        dachflaechen.Commit(netz);
        netz.SurfaceSetMaterial(1, dach);
        return netz;
    }
}
