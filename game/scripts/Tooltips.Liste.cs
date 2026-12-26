using Godot;

namespace Reichsgilde;

// Hinweise an den Einträgen aufgeklappter Auswahllisten (OptionButton, PopupMenu). Die Einträge sind keine Steuerelemente, darum steht ein
// unsichtbarer Stellvertreter in der Größe der Liste als Quelle: Verweilen, Aussehen und Schließen laufen wie bei jedem Tooltip. Er steht neben
// der Liste (die liegt über allen Ebenen), und er verschwindet mit ihr.
public partial class Tooltips
{
    private Control? _liste;
    private string _listenText = "";
    private int _listenFokus = -1, _listenEintrag = -1;
    private Vector2 _listenMaus;
    private bool _tastatur;
    private float? _listenY; // bei Tastaturwahl die Höhe des gewählten Eintrags statt der Maus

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
        return Bereinigt(liste, tipp);
    }

    private static string Bereinigt(PopupMenu liste, string tipp)
    {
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
        var eintrag = -1;
        foreach (var liste in Mauszeiger.Listen)
        {
            if (!IsInstanceValid(liste) || !liste.Visible) continue;
            var stelle = liste.IsEmbedded() ? maus : (Vector2)DisplayServer.MouseGetPosition();
            var drueber = new Rect2(liste.Position, liste.Size).HasPoint(stelle);
            var fokus = liste.GetFocusedItem();
            // Wandert die Wahl, ohne dass die Maus sich rührt, führen Tasten oder Controller; die nächste Mausbewegung nimmt es zurück
            if (stelle != _listenMaus) _tastatur = false;
            else if (fokus != _listenFokus && fokus >= 0) _tastatur = true;
            (_listenMaus, _listenFokus) = (stelle, fokus);
            var gewaehlt = fokus >= 0 && (_tastatur || !drueber);
            var hinweis = gewaehlt ? Bereinigt(liste, liste.GetItemTooltip(fokus)) : ListenHinweis(liste, stelle);
            if (hinweis == "" && !drueber) continue;
            (offen, text, eintrag) = (liste, hinweis, gewaehlt ? fokus : -1);
        }
        if (text != _listenText || eintrag != _listenEintrag) // anderer Eintrag oder Liste zu: der alte Hinweis geht sofort, der neue wartet wie sonst
        {
            (_listenText, _listenEintrag) = (text, eintrag);
            _listenY = offen is not null && eintrag >= 0 && text != "" ? EintragHoehe(offen, text) : null;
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

    /// <summary>
    /// Mitte des Eintrags mit diesem Hinweis (Hauptfenster-Koordinaten). Godot nennt die Lage eines Eintrags nicht; die Liste sagt aber zu jeder
    /// Höhe den Hinweistext, also wird sie einmal beim Wechsel abgetastet.
    /// </summary>
    private static float? EintragHoehe(PopupMenu liste, string tipp)
    {
        static Control? Suchen(Node knoten)
        {
            foreach (var kind in knoten.GetChildren(true))
                if (kind.GetClass() == "PopupMenuItems") return (Control)kind;
                else if (Suchen(kind) is { } tiefer) return tiefer;
            return null;
        }
        if (Suchen(liste) is not { } eintraege) return null;
        var lage = eintraege.GetGlobalPosition();
        float? von = null, bis = null;
        for (var y = 0f; y < liste.Size.Y; y += 3)
            if (eintraege.GetTooltip(new Vector2(liste.Size.X / 2f, y) - lage) == tipp) { von ??= y; bis = y; }
            else if (von is not null) break;
        return von is { } v && bis is { } b ? liste.Position.Y + (v + b) / 2 : null;
    }

    private Vector2 LageNebenListe(Vector2 anker, Vector2 groesse, Vector2 sichtbar, Rect2 liste, Rect2? zeiger)
    {
        var (x, y) = TooltipLage.NebenListe(_listenY ?? anker.Y, groesse.X, groesse.Y, sichtbar.X, sichtbar.Y,
            new Rechteck(liste.Position.X, liste.Position.Y, liste.Size.X, liste.Size.Y), zeiger is { } z ? anker.X + z.End.X : null);
        return new Vector2((float)x, (float)y);
    }
}
