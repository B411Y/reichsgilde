using Godot;

namespace Reichsgilde;

/// <summary>
/// Die Oberflächendetails (immer an, seit 25.10.2026 keine Grafikoption mehr) – ein Teil der <c>partial class Stadtansicht</c>.
///
/// Die Arbeit mit den Materialien steht in <see cref="Oberflaechendetails"/>; hier ist die Verdrahtung:
/// <list type="bullet">
/// <item>Beim Start wird alles umgestellt, was schon da ist, und <see cref="SceneTree.NodeAdded"/> meldet alles, was danach
/// dazukommt (Neubau, Ausbau, Karrenkauf, Passanten, Innenräume): am Ende des Bildes, wenn das Spiel das Material des neuen Knotens
/// gesetzt hat, bekommt er sein Material mit Struktur.</item>
/// <item>Verlässt die Stadtansicht den Baum, gehen die Materialien zurück an die Knoten: kein Rest.</item>
/// <item>Je Bild: das Nachziehen umgefärbter Materialien.</item>
/// <item>Die Stufe der Material-Bibliothek folgt der Einstellung „Boden“ (<see cref="OberflaecheStufeNachfuehren"/>).</item>
/// </list>
/// </summary>
public partial class Stadtansicht
{
    /// <summary>Die Materialien, die die Oberflächendetails ersetzt haben; null vor <c>_Ready</c> und nach <c>_ExitTree</c>.</summary>
    private Oberflaechendetails? _oberflaeche;

    private readonly List<Node> _oberflaecheNeu = new();
    private bool _oberflaechePlanung;

    /// <summary>Einmal in <c>_Ready</c>, vor dem Aufbau: Was schon da ist, bekommt seine Details, und alles Neue danach auch.</summary>
    private void OberflaecheEinrichten()
    {
        _oberflaeche = new Oberflaechendetails();
        OberflaecheStufeNachfuehren();
        GetTree().NodeAdded += OberflaecheKnotenNeu;
        foreach (var teil in FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>()) _oberflaeche.Umstellen(teil);
        foreach (var teil in FindChildren("*", nameof(MultiMeshInstance3D), true, false).OfType<MultiMeshInstance3D>()) _oberflaeche.Umstellen(teil);
    }

    /// <summary>
    /// In <c>_ExitTree</c>: dem RenderingServer sein altes Bild zurückgeben. Die abgeleiteten Materialien gehen danach an den
    /// Müllsammler, die Knoten stehen aber noch bis zum Ende des Baums: Keiner soll dann noch auf ein freigegebenes Material zeigen.
    /// </summary>
    private void OberflaecheAufgeben()
    {
        if (_oberflaeche is null) return;
        GetTree().NodeAdded -= OberflaecheKnotenNeu;
        _innenstein?.Zuruecksetzen(_oberflaeche);
        _innenstein = null;
        _steinraum = null;
        _innenmauer?.Zuruecksetzen(_oberflaeche);
        _innenmauer = null;
        _mauerraum = null;
        foreach (var teil in FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>()) Oberflaechendetails.Zuruecksetzen(teil);
        foreach (var teil in FindChildren("*", nameof(MultiMeshInstance3D), true, false).OfType<MultiMeshInstance3D>()) _oberflaeche.Zuruecksetzen(teil);
        _oberflaeche = null;
        _oberflaecheNeu.Clear();
    }

    /// <summary>Ein Knoten kam in den Baum: Netze und MultiMesh der Stadt merken und am Ende des Bildes umstellen (dann hat das Spiel sein Material gesetzt).</summary>
    private void OberflaecheKnotenNeu(Node knoten)
    {
        if (knoten is not (MeshInstance3D or MultiMeshInstance3D) || !IsAncestorOf(knoten)) return;
        _oberflaecheNeu.Add(knoten);
        if (_oberflaechePlanung) return;
        _oberflaechePlanung = true;
        Callable.From(OberflaecheNeueUmstellen).CallDeferred();
    }

    private void OberflaecheNeueUmstellen()
    {
        _oberflaechePlanung = false;
        var neu = _oberflaecheNeu.ToList();
        _oberflaecheNeu.Clear();
        if (_oberflaeche is null) return;
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        var (netze, kanten) = (_oberflaeche.KantenNetzeAnzahl, _oberflaeche.KantenAnzahl);
        _oberflaeche.KantenVorrechnen(neu.Where(IsInstanceValid).OfType<MeshInstance3D>());
        foreach (var knoten in neu)
        {
            if (!IsInstanceValid(knoten)) continue;
            if (knoten is MeshInstance3D teil) _oberflaeche.Umstellen(teil);
            else if (knoten is MultiMeshInstance3D vielfach) _oberflaeche.Umstellen(vielfach);
        }
        // Meldet ein langes Stück, damit ein Hänger durch Kantendaten (OberflaechenKanten) nicht wieder unbemerkt bleibt
        if (uhr.ElapsedMilliseconds > 50)
            GD.Print($"[kanten] {uhr.ElapsedMilliseconds} ms in einem Bild: {neu.Count} Knoten, {_oberflaeche.KantenNetzeAnzahl - netze} Netze neu, {_oberflaeche.KantenAnzahl - kanten} Kanten");
    }

    /// <summary>Das Netz, das ein MultiMesh jetzt zeigen soll: mit Struktur (Jahreszeitwechsel der Natur).</summary>
    private Mesh OberflaecheNetz(Mesh netz) => _oberflaeche?.Netz(netz) ?? netz;

    /// <summary>Stufe der Material-Bibliothek nach der Einstellung „Boden“: Niedrig die Struktur wie bisher, Mittel Farbe, Hoch dazu Normalen und Rauheit; mit Relief-Texturen schon ab Mittel Normalen, Rauheit und AO, ab Hoch Parallax.</summary>
    private void OberflaecheStufeNachfuehren()
    {
        if (_oberflaeche is null) return;
        _oberflaeche.Stufe = (int)Fenster.AktuelleBodenqualitaet;
        _oberflaeche.Pixel = Fenster.PixelLookAn;   // Pixel-Look: Relief nur als ruhige Farbe
        NeubauPixelSetzen(Fenster.PixelLookAn);     // Neubau-Häuser: gröbere Mip-Stufe des Trim-Sheets (Stadtansicht.Neubau.cs)
        // Parallax der Relief-Texturen nur in Boden Hoch (Voreinstellungen Hoch und Ultra): 4 Schritte, in Ultra 8
        _oberflaeche.Parallax = Fenster.AktuelleBodenqualitaet == Bodenqualitaet.Hoch ? (Fenster.AktuelleVoreinstellung == Voreinstellung.Ultra ? 8 : 4) : 0;
        foreach (var bau in _rohbauFlaechen)
            foreach (var stoff in bau.Stoffe) _oberflaeche.Nachfuehren(stoff); // Rohbauten der Werkstätten (Stadtansicht.S2.cs)
        SchmiedReliefNachfuehren();
        DomKoelnReliefNachfuehren(); // Reliefs der Kölner Halle: Parallax nur in Hoch und Ultra (Stadtansicht.Domkoeln.cs)
    }

    private MeshInstance3D? _steinraum;
    private Innenstein? _innenstein;
    private readonly bool _nurInnenPom = OS.GetCmdlineUserArgs().Contains("--innenrelief=pom");
    private readonly bool _innenAlt = OS.GetCmdlineUserArgs().Contains("--innenrelief=alt");
    private ModellRaumDaten? _mauerraum;
    private Reliefstufe _mauerstufe;
    private int _mauerschritte;
    private Innenmauer? _innenmauer;

    private void OberflaecheBild()
    {
        if (_oberflaeche is null) return;
        _oberflaeche.Abgleichen();
        // Acht POM-Schritte gibt es ausschließlich bei Ultra. Raumhuelle ist nur im aktiven Modellraum gesetzt.
        var relief = new Innenrelief(_oberflaeche.Parallax, _oberflaeche.Pixel, _nurInnenPom);
        var raum = relief.Stein ? _raum?.Raumhuelle : null;
        if (raum != _steinraum)
        {
            _innenstein?.Zuruecksetzen(_oberflaeche);
            _steinraum = raum;
            _innenstein = raum is null ? null : Innenstein.Anlegen(raum, _oberflaeche, relief);
        }
        _innenstein?.Aktualisieren(_raumKamera);
        InnenmauerBild(_oberflaeche);
    }

    /// <summary>Wand und Boden der Schmiede Stufe 1 (<see cref="Innenmauer"/>): einmal je Betreten angelegt, bei einem Wechsel der Grafik neu.</summary>
    private void InnenmauerBild(Oberflaechendetails details)
    {
        var stufe = Innenflaeche.Stufe(details.Stufe, details.Parallax, details.Pixel, _nurInnenPom, _innenAlt);
        var md = stufe != Reliefstufe.Aus && _innen is BetriebsAnsicht { Modellraum: { Reliefflaechen.Count: > 0 } raum } ? raum : null;
        if (md != _mauerraum || stufe != _mauerstufe || details.Parallax != _mauerschritte)
        {
            _innenmauer?.Zuruecksetzen(details);
            _innenmauer = null;
            (_mauerraum, _mauerstufe, _mauerschritte) = (md, stufe, details.Parallax);
            if (md?.Reliefflaechen.Find(f => f.Teil.Name.ToString().StartsWith("Raum_")).Teil is { } huelle)
                _innenmauer = Innenmauer.Anlegen(huelle, md.Reliefflaechen,
                    md.Blicke.GetValueOrDefault(huelle.Name.ToString()[5..])?.Select(b => b.Anker.GlobalPosition).ToList() ?? new(), details, stufe);
        }
        if (_raum is { Kennung: RaumWerk }) _innenmauer?.Aktualisieren(_raumKamera);
    }
}
