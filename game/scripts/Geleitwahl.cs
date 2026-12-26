using Godot;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>Dieselbe Auswahlliste im Betrieb und beim Losschicken. Die Beschriftung
/// ändert sich nur bei neuem Lesestand, die Auswahl weiterhin nur durch den Spieler.</summary>
internal sealed class Geleitwahl
{
    private readonly OptionButton _liste;
    private readonly Label _hinweis;
    private readonly List<string> _namen;
    private Geleitvorschau? _stand;
    private int _index = -1;
    private bool _fahrt;

    /// <summary>Die Auswahlliste selbst (das Karrenfenster begrenzt ihre Breite).</summary>
    public OptionButton Liste => _liste;

    /// <summary>Die angezeigte Stufe.</summary>
    public string Gewaehlt => _namen[Math.Max(0, _index)];

    public Geleitwahl(Container zeile, Container spalte, Stadtwirtschaft w, Action<string> waehlen)
    {
        // Nach Schutz geordnet (Keine, Normal, Stadtwache, Schwer), bei Gleichstand nach Preis und Name.
        _namen = w.Daten.Logistik.Eskorten.OrderBy(e => e.Value.Schutz).ThenBy(e => e.Value.KostenJeFahrt)
            .ThenBy(e => e.Key, StringComparer.Ordinal).Select(e => e.Key).ToList();
        _liste = new OptionButton { FocusMode = Control.FocusModeEnum.None, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        zeile.AddChild(_liste);
        foreach (var name in _namen) _liste.AddItem(Geleitvorschau.Anzeigename(name));
        _liste.ItemSelected += i => waehlen(_namen[(int)i]);
        _hinweis = FensterStil.Text(spalte, "", "TafelLeise");
    }

    public void Anzeigen(Stadtwirtschaft w, Geleitvorschau stand, string? gewaehlt, bool fahrt = true)
    {
        var index = Math.Max(0, _namen.IndexOf(gewaehlt ?? ""));
        if (_stand == stand && _index == index && _liste.Selected == index && _fahrt == fahrt) return;
        _fahrt = fahrt;
        _index = index;
        _stand = stand;
        for (var i = 0; i < _namen.Count; i++)
        {
            var name = _namen[i];
            var (text, tipp) = stand.Zeile(w.Daten.Logistik, name, w.Daten.Allgemein.Waehrung);
            _liste.SetItemDisabled(i, !w.Wache.EskorteVerfuegbar(name));
            _liste.SetItemText(i, fahrt ? text : Geleitvorschau.Anzeigename(name));
            _liste.SetItemTooltip(i, tipp);
        }
        _liste.Select(index);
        _hinweis.Text = fahrt ? stand.Hinweis() : "Erst einen Karren wählen." + (stand.Stadtwache ? "" : " " + Geleitvorschau.OhneWache);
        _hinweis.TooltipText = _liste.TooltipText = _liste.GetItemTooltip(index);
    }
}
