using Godot;

namespace Reichsgilde;

// Hinweise an den Einträgen aufgeklappter Auswahllisten (OptionButton, PopupMenu). Die Einträge sind keine Steuerelemente, darum steht ein
// unsichtbarer Stellvertreter in der Größe der Liste als Quelle: Verweilen, Aussehen und Schließen laufen wie bei jedem Tooltip. Er steht neben
// der Liste (die liegt über allen Ebenen), und er verschwindet mit ihr.
public partial class Tooltips
{
    private Control? _liste;
    private string _listenText = "";

    /// <summary>
    /// Der Hinweis des Eintrags, der in <paramref name="liste"/> gemeint ist: unter der Maus (auch gesperrte), sonst der mit Tastatur oder Controller
    /// gewählte. Leer ohne Text und wenn er nur den Eintrag wiederholt.
    /// </summary>
    public static string ListenHinweis(PopupMenu liste, Vector2 maus)
    {
        var tipp = "";
        if (new Rect2(liste.Position, liste.Size).HasPoint(maus))
        {
            if (liste.GuiGetHoveredControl() is { } eintraege) tipp = eintraege.GetTooltip(maus - liste.Position - eintraege.GetGlobalPosition());
        }
        else if (liste.GetFocusedItem() is >= 0 and var gewaehlt) tipp = liste.GetItemTooltip(gewaehlt);
        if (tipp == "") return "";
        for (var i = 0; i < liste.ItemCount; i++)
            if (liste.GetItemTooltip(i) == tipp && ZeigerRegel.Wiederholt(tipp, liste.GetItemText(i))) return "";
        return tipp;
    }

    /// <summary>Jedes Bild: der Stellvertreter, wenn eine Liste gemeint ist, sonst null (dann zählt das Steuerelement unter der Maus).</summary>
    private Control? ListeUnterMaus(Vector2 maus)
    {
        PopupMenu? offen = null;
        var text = "";
        foreach (var liste in Mauszeiger.Listen)
        {
            if (!IsInstanceValid(liste) || !liste.Visible) continue;
            var stelle = liste.IsEmbedded() ? maus : (Vector2)DisplayServer.MouseGetPosition();
            var hinweis = ListenHinweis(liste, stelle);
            if (hinweis == "" && !new Rect2(liste.Position, liste.Size).HasPoint(stelle)) continue;
            (offen, text) = (liste, hinweis);
        }
        if (text != _listenText) // anderer Eintrag oder Liste zu: der alte Hinweis geht sofort, der neue wartet wie sonst
        {
            _listenText = text;
            foreach (var t in _tipps.Where(x => _liste is not null && x.Quelle == _liste && x.Eltern is null).ToArray()) Entfernen(t, auchFeste: true);
            if (_quelle == _liste) _quelle = null;
        }
        if (offen is null) return null;
        if (_liste is null)
        {
            _liste = new Control { Name = "ListenHinweis", MouseFilter = Control.MouseFilterEnum.Ignore };
            _liste.SetMeta(NichtFesthalten, true); // er schließt mit der Liste
            AddChild(_liste);
        }
        _liste.Position = offen.Position;
        _liste.Size = offen.Size;
        _liste.TooltipText = text;
        return _liste;
    }

    private static Vector2 LageNebenListe(Vector2 anker, Vector2 groesse, Vector2 sichtbar, Rect2 liste, Rect2? zeiger)
    {
        var (x, y) = TooltipLage.NebenListe(anker.Y, groesse.X, groesse.Y, sichtbar.X, sichtbar.Y,
            new Rechteck(liste.Position.X, liste.Position.Y, liste.Size.X, liste.Size.Y), zeiger is { } z ? anker.X + z.End.X : null);
        return new Vector2((float)x, (float)y);
    }
}
