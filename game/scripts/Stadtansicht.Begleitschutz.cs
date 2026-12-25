using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Wirtschaft;
using Dienst = Reichsgilde.Begleitschutzbild.Dienst;

namespace Reichsgilde;

public partial class Stadtansicht
{
    private sealed record Begleiter(Node3D Halter, Figur Figur, string Name, Label3D Schild)
    {
        /// <summary>Wo er gerade geht (Geleitfolge.cs); null = beim nächsten Bild gleich auf seinen Platz.</summary>
        public Geleitfolge.Stand? Lage { get; set; }
    }

    // Nur die Netze aus der Lieferung lesen. Die Haut und die Knochen gehören der vorhandenen Passantenfigur.
    private readonly Dictionary<Volk, Dictionary<string, Mesh>> _geleitNetze = new();

    private void GeleitAnlegen(Figur figur, Volk volk, Dienst dienst)
    {
        if (dienst == Dienst.Wachmann)
        {
            if (figur.Werkzeuge.TryGetValue("Hellebarde", out var waffe)) waffe.Visible = true;
            foreach (var teil in figur.Teile)
                if (teil.Name == "Zub_stab") teil.Visible = false;
            return;
        }
        if (!_geleitNetze.TryGetValue(volk, out var netze))
        {
            var datei = "figuren/geleit/" + volk.ToString().ToLowerInvariant();
            if (Modell(datei) is not { } szene) return;
            var zustand = szene.GetState();
            netze = new();
            for (var i = 0; i < zustand.GetNodeCount(); i++)
                for (var j = 0; j < zustand.GetNodePropertyCount(i); j++)
                    if (zustand.GetNodePropertyName(i, j) == "mesh")
                        netze[zustand.GetNodeName(i).ToString()] = zustand.GetNodePropertyValue(i, j).As<Mesh>();
            // glTF liefert lineare Eckenfarben für den Schaft und die Säume. Der Import lässt sie teils aus.
            foreach (var netz in netze.Values)
                if (netz.SurfaceGetMaterial(0) is BaseMaterial3D stoff)
                {
                    stoff.VertexColorUseAsAlbedo = true;
                    stoff.VertexColorIsSrgb = false;
                }
            _geleitNetze.Add(volk, netze);
        }
        var cotte = figur.Teile.First(t => t.Name == "Nah_cotte");
        void Anlegen(string name)
        {
            var teil = new MeshInstance3D { Name = name, Mesh = netze[name], Skin = cotte.Skin, Skeleton = cotte.Skeleton };
            cotte.GetParent().AddChild(teil);
            figur.Teile.Add(teil);
        }
        if (dienst == Dienst.Knecht) { Anlegen("Gambeson"); Anlegen("Spiess"); }
        else Anlegen("Kettenhemd");
    }

    private Begleiter? BegleiterBauen(Stadtwirtschaft w, Karren karren, KarrenAnsicht bild, Dienst dienst, int platz, Volk volk)
    {
        var rezept = Begleitschutzbild.Rezept(w.UrsprungsName(karren.Heimat.Name), karren.Name, platz, volk, dienst);
        var halter = new Node3D { Name = $"Geleit_{platz}" };
        bild.Wurzel.AddChild(halter);
        // Wie die Torwache immer am Skelett (die VAT hat keine Waffen). Nur das Haar des Passantenmodells.
        var figur = BaukastenProbeEinsetzen(halter, rezept, innen: true, geleit: true);
        if (figur is null) { halter.QueueFree(); return null; }
        GeleitAnlegen(figur, volk, dienst);
        var name = dienst != Dienst.Wachmann && w.Daten.Dynastie.Voelker.TryGetValue(volk, out var v)
            ? Begleitschutzbild.Name(rezept.Nummer, v.VornamenMann, v.Familiennamen) : "";
        var schild = new Label3D
        {
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Position = Vector3.Up * 2.15f,
            FontSize = 32, PixelSize = 0.012f, OutlineSize = 9, Visible = false,
        };
        halter.AddChild(schild);
        return new Begleiter(halter, figur, name, schild);
    }

    // Namen nur beim Überfahren mit der Maus. Die Zuordnung kann sich während der Fahrt ändern.
    private void GeleitName(Begleiter b, Stadtwirtschaft w, Karren karren, Dienst dienst)
    {
        var kamera = StadtKamera;
        var mitte = b.Halter.GlobalPosition + Vector3.Up * 0.9f;
        var fenster = GetViewport();
        if (kamera.IsPositionBehind(mitte) || fenster.GuiGetHoveredControl() is not null ||
            kamera.UnprojectPosition(mitte).DistanceSquaredTo(fenster.GetMousePosition()) > 14 * 14)
        {
            b.Schild.Visible = false;
            return;
        }
        var name = b.Name;
        if (dienst == Dienst.Wachmann && w.Wache.Geleitstube is { } stube)
            name = Begleitschutzbild.Wachname(karren, w.Wache.AnwesenheitJetzt(stube));
        b.Schild.Visible = name.Length != 0;
        if (b.Schild.Text != name) b.Schild.Text = name;
    }

    private void GeleitBewegen(Karren karren, KarrenAnsicht bild, bool imBild, bool beladen, bool faehrt, bool rollt,
        double delta)
    {
        var w = _wirtschaft;
        var sim = _simulation!;
        var nah = _ego is { } auge
            ? auge.GlobalPosition.DistanceSquaredTo(bild.Wurzel.GlobalPosition) <= ProbeEgoNahRadius * ProbeEgoNahRadius
            : KameraZoom <= 75f;
        var anzahl = 0;
        var dienst = Dienst.Keiner;
        if (imBild && nah && beladen && _innen is null && ProbeAktiv && w is not null &&
            w.Daten.Logistik.Eskorten.TryGetValue(karren.Eskorte, out var daten))
        {
            dienst = Begleitschutzbild.Art(karren.Eskorte, daten.Wache);
            anzahl = Begleitschutzbild.Anzahl(karren.Eskorte, daten.Wache, w.Wache.EskorteVerfuegbar(karren.Eskorte),
                beladen, Fenster.PassantenMenge, MusikModell.IstNacht(sim.Zeit.UhrzeitInMinuten), rollt || (faehrt && sim.Takt.IstPausiert)
                || bild.Deckkraft > 0f); // sie gehen erst mit dem Wagen aus dem Bild (Blende), auch nachts
        }
        if (anzahl == 0 || w is null)
        {
            foreach (var b in bild.Geleit)
                if (b.Halter.Visible) b.Halter.Visible = false;
            (bild.GeleitZugVorher, bild.GeleitHalten) = (null, 0);
            return;
        }

        var volk = Begleitschutzbild.Herkunft(w.Familien.Von(karren.Heimat.Konto)?.Oberhaupt.Volk);
        var schluessel = (dienst, volk, w.UrsprungsName(karren.Heimat.Name), karren.Name); // dieselben Leute, auch wenn der Betrieb nach dem Ausbau anders heißt
        if (bild.GeleitSchluessel != schluessel)
        {
            foreach (var b in bild.Geleit) { b.Halter.Visible = false; b.Halter.QueueFree(); }
            bild.Geleit.Clear();
            bild.GeleitSchluessel = schluessel;
        }
        while (bild.Geleit.Count < anzahl)
        {
            var neu = BegleiterBauen(w, karren, bild, dienst, bild.Geleit.Count, volk);
            if (neu is null) break;
            bild.Geleit.Add(neu);
        }

        // Die Plätze liegen neben der Deichsel, weiter außen, je mehr das Zugtier einschlägt; neben den Holmen halten die Begleiter immer den Seitenabstand.
        // Jeder Begleiter geht selbst dorthin: Anfahren und Bremsen, Blick und Gangtakt nach seinem eigenen Weg, um Marktstände herum (Geleitfolge.cs).
        var lauf = bild.Lauf;
        // Dieselbe Bahn wie das Gespann in diesem Bild (KarrenGespannSetzen); mit dem Wagen blenden auch die Begleiter aus und ein (sie hängen an seiner Wurzel)
        var zug = bild.GespannZug ?? (lauf is null ? bild.Wurzel.Position : new Vector3((float)lauf.ZugX, 0, (float)lauf.ZugZ));
        var kurs = bild.GespannZug is not null ? bild.GespannRichtung : lauf is null ? bild.Wurzel.Basis.Z : GespannKurs(bild, lauf);
        var deichsel = bild.GespannZug is not null ? bild.GespannDeichsel : kurs;
        var seitlich = bild.Tiere.Length > 1 ? 1.52f : 1.08f;
        var laengs = (bild.Tiere.Length == 0 ? 0f : bild.Tiere[0].ZugVersatz.Z) - 0.70f;
        var holm = lauf is null ? 2.5f : (float)lauf.Deichsel + 0.6f; // Holme vom Zugpunkt bis zum Wagenkasten, etwas Luft
        var sekunden = sim.Takt.IstPausiert ? 0f : (float)delta;
        var raffer = Math.Max(1f, (float)sim.Takt.Tempo); // im Zeitraffer gehen sie in derselben gerafften Zeit wie der Karren
        // Setzt der Karren zurück (Zugpunkt bewegt sich gegen die Deichsel), bleiben die Begleiter stehen und schauen nach vorn – noch 0,8 s nach dem letzten Rückwärtsstück.
        var gefahren = 0f; // Meter des Zugpunkts in diesem Bild
        if (bild.GeleitZugVorher is { } vorher && sekunden > 0)
        {
            gefahren = new Vector2(zug.X - vorher.X, zug.Z - vorher.Z).Length();
            var bewegt = (zug - vorher).Dot(deichsel.Normalized());
            bild.GeleitHalten = bewegt < -0.002f ? 0.8f : Math.Max(0f, bild.GeleitHalten - sekunden * raffer);
        }
        bild.GeleitZugVorher = zug;
        var halten = bild.GeleitHalten > 0;
        var ruheBlick = Mathf.Atan2(deichsel.X, deichsel.Z);
        var hoechst = Geleitfolge.Hoechst(gefahren, sekunden, raffer);
        for (var i = 0; i < bild.Geleit.Count; i++)
        {
            var b = bild.Geleit[i];
            if (i >= anzahl) { b.Halter.Visible = false; b.Lage = null; continue; }
            var seite = i == 0 ? 1 : -1;
            var (px, pz) = Geleitfolge.Platz(zug.X, zug.Z, deichsel.X, deichsel.Z, kurs.X, kurs.Z, seite, seitlich, laengs);
            (px, pz) = GeleitFrei(px, pz);
            var lage = b.Lage is { } l && b.Halter.Visible
                ? Geleitfolge.Schritt(l, px, pz, ruheBlick, hoechst, sekunden, halten, raffer)
                : new Geleitfolge.Stand(px, pz, ruheBlick, false, 0);
            // auch der wirkliche Weg (nicht nur der Platz) bleibt aus den Ständen – er kürzt sonst Ecken ab (Prüfung Runde 3) –, danach der Holmabstand
            var (sx, sz) = GeleitFrei(lage.X, lage.Z);
            var (fx, fz) = Geleitfolge.Freihalten(sx, sz, zug.X, zug.Z, deichsel.X, deichsel.Z, seite, seitlich - 0.08f, -holm, 0.6f);
            if (b.Lage is { } vor && b.Halter.Visible && sekunden > 0)
            {
                // Blick und Gangtakt nach dem wirklich gegangenen Weg, auch wenn Stand oder Holm ihn seitlich verschoben haben (sonst gleitet der Fuß)
                var (wx, wz) = (fx - vor.X, fz - vor.Z);
                var weg = MathF.Sqrt(wx * wx + wz * wz);
                if (lage.Geht && weg > 0.002f)
                    lage = lage with { Blick = Geleitfolge.Drehen(vor.Blick, MathF.Atan2(wx, wz), sekunden * raffer), Tempo = weg / sekunden };
            }
            lage = lage with { X = fx, Z = fz };
            b.Lage = lage;
            var ort = AufFuss(new Vector3(lage.X, 0, lage.Z), waten: false);
            b.Halter.GlobalTransform = GlobalTransform * new Transform3D(new Basis(Vector3.Up, lage.Blick), ort);
            if (!b.Halter.Visible) { b.Halter.Visible = true; b.Figur.Neu = true; }
            if (!sim.Takt.IstPausiert || b.Figur.Neu)
                BewegungSetzen(b.Figur, lage.Geht && lage.Tempo > 0.05f ? "Gehen" : "Stehen",
                    lage.Geht && lage.Tempo > 0.05f ? lage.Tempo / (GehenTempo * b.Figur.Beinfaktor) : 1f);
            FigurImBildBewegen(b.Figur, ort, sim.Takt.IstPausiert ? 0 : delta);
            GeleitName(b, w, karren, dienst);
        }
    }

    /// <summary>Der Karren wird neu aufgestellt (Start am Hof oder am Halt, anderer Weg): Die Begleiter stehen gleich auf ihren neuen Plätzen, statt vom alten Ort herüberzulaufen.</summary>
    private static void GeleitNeuAufstellen(KarrenAnsicht bild)
    {
        foreach (var b in bild.Geleit) b.Lage = null;
        (bild.GeleitZugVorher, bild.GeleitHalten) = (null, 0);
    }

    /// <summary>Schiebt einen Begleiterplatz aus Marktständen, Bänken, Brunnen und Kreuz (genaue Umrisse des Platzes, Marktflaeche.cs) heraus.</summary>
    private (float X, float Z) GeleitFrei(float x, float z)
    {
        foreach (var platz in _maerkte)
            if (platz.Flaeche is { } f && f.Auf(x, z, 2f)) return f.HerausSchieben(x, z, Geleitfolge.Koerper);
        return (x, z);
    }
}
