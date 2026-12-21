using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Wirtschaft;
using Dienst = Reichsgilde.Begleitschutzbild.Dienst;

namespace Reichsgilde;

public partial class Stadtansicht
{
    private sealed record Begleiter(Node3D Halter, Figur Figur, string Name, Label3D Schild);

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
        var rezept = Begleitschutzbild.Rezept(karren.Heimat.Name, karren.Name, platz, volk, dienst);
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
        float tempo, double delta)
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
                beladen, Fenster.PassantenMenge, MusikModell.IstNacht(sim.Zeit.UhrzeitInMinuten), rollt || (faehrt && sim.Takt.IstPausiert));
        }
        if (anzahl == 0 || w is null)
        {
            foreach (var b in bild.Geleit)
                if (b.Halter.Visible) b.Halter.Visible = false;
            return;
        }

        var volk = Begleitschutzbild.Herkunft(w.Familien.Von(karren.Heimat.Konto)?.Oberhaupt.Volk);
        var schluessel = (dienst, volk, karren.Heimat.Name, karren.Name);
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

        // Der Kasten schwenkt in Kurven aus. Beide Plätze folgen wie der Zieher dem Zugpunkt.
        var lauf = bild.Lauf;
        // Dieselbe Bahn wie das Gespann in diesem Bild (KarrenGespannSetzen), auch auf der Wendebahn am Markt (Karrenfreiraum)
        var zug = bild.GespannZug ?? (lauf is null ? bild.Wurzel.Position : new Vector3((float)lauf.ZugX, 0, (float)lauf.ZugZ));
        var kurs = bild.GespannZug is not null ? bild.GespannRichtung : lauf is null ? bild.Wurzel.Basis.Z : GespannKurs(bild, lauf);
        var basis = new Basis(Vector3.Up, Mathf.Atan2(kurs.X, kurs.Z));
        var seitlich = bild.Tiere.Length > 1 ? 1.52f : 1.08f;
        var laengs = (bild.Tiere.Length == 0 ? 0f : bild.Tiere[0].ZugVersatz.Z) - 0.70f;
        for (var i = 0; i < bild.Geleit.Count; i++)
        {
            var b = bild.Geleit[i];
            if (i >= anzahl) { b.Halter.Visible = false; continue; }
            var ort = AufFuss(zug + basis * new Vector3(i == 0 ? seitlich : -seitlich, 0, laengs), waten: false);
            b.Halter.GlobalTransform = GlobalTransform * new Transform3D(basis, ort);
            if (!b.Halter.Visible) { b.Halter.Visible = true; b.Figur.Neu = true; }
            if (!sim.Takt.IstPausiert || b.Figur.Neu)
                BewegungSetzen(b.Figur, rollt ? "Gehen" : "Stehen", rollt ? tempo / (GehenTempo * b.Figur.Beinfaktor) : 1f);
            FigurImBildBewegen(b.Figur, ort, sim.Takt.IstPausiert ? 0 : delta);
            GeleitName(b, w, karren, dienst);
        }
    }
}
