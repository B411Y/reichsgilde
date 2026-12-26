using Godot;

namespace Reichsgilde;

/// <summary>
/// Der gemeinsame Rahmen der neuen Fenster („Verkaufstisch“): Steinrand um Eiche, Ziehen, Mitte und Esc (<see cref="Fensterrahmen"/> mit eigenem
/// Aussehen), die Größe nach Platz, die Knöpfe Nadel, „?“ und „×“ und die Leertaste als Pause. Markt und Lager erben davon.
/// </summary>
public abstract partial class TischFenster : PanelContainer
{
    protected SteinRahmen Rahmen = null!;
    protected Fensterrahmen Fenster = null!;
    private Button? _nadel;

    protected static int Mass(string name) => FensterStil.Mass(name, "TischFenster");

    /// <summary>Der Schlüssel des Fensters für den <see cref="Fensterrahmen"/>.</summary>
    protected abstract string Schluessel { get; }

    /// <summary>Ist der Inhalt gebaut? Erst dann wird die Fassung gesetzt.</summary>
    protected abstract bool Gebaut { get; }

    /// <summary>Weite oder enge Fassung nach dem Platz; <paramref name="schmal"/>: auch in der Breite wenig Platz.</summary>
    protected abstract void FassungSetzen(bool eng, bool schmal, float hoehe);

    public override void _Ready()
    {
        Theme = FensterStil.Thema;
        ThemeTypeVariation = "TischTafel";
        Rahmen = new SteinRahmen();
        AddChild(Rahmen);
        Rollbereich.Einhuellen(this);
        Fenster = Fensterrahmen.Anmelden(this, Schluessel, festhaltbar: true, eigenesKleid: true);
        Fenster.GriffOben = Mass("kopf") + Mass("rand");
        Hide();
    }

    /// <summary>
    /// Die Größe: fest, damit nichts springt (<see cref="Marktrechnung.Groesse"/>). Bei großer Oberfläche legt sich das Fenster über die
    /// Zeitleiste und die untere Leiste, bekommt kleine Bilder und rollt zuletzt innen.
    /// </summary>
    protected void Anpassen()
    {
        var bild = GetViewportRect().Size;
        var leisten = Rollbereich.KopfHoehe + Rollbereich.LeistenHoehe + Rollbereich.EckeHoehe;
        var f = Marktrechnung.Groesse(bild.X, bild.Y, leisten, Rollbereich.KopfHoehe, Mass("breite"), Mass("hoehe"), Mass("hoehe_min"), Mass("rand"), Mass("rand_eng"),
            Mass("eng_hoehe_unter"), Mass("eng_breite_unter"));
        var rolle = GetNode<Rollbereich>("Rollbereich");
        rolle.Abstand = f.UeberLeisten ? Mass("rand_eng") / 2f : Mass("rand") / 2f;
        rolle.ObenFrei = f.UeberKopf ? 0 : Rollbereich.KopfHoehe - rolle.Abstand;
        rolle.UntenFrei = f.UeberLeisten ? 0 : Rollbereich.LeistenHoehe - rolle.Abstand;
        var groesse = new Vector2(f.Breite, f.Hoehe);
        if (Rahmen.CustomMinimumSize != groesse) Rahmen.CustomMinimumSize = groesse;
        if (Gebaut) FassungSetzen(f.Eng, bild.X < Mass("eng_breite_unter"), f.Hoehe);
    }

    protected static Control Luecke(string mass) => new() { CustomMinimumSize = new Vector2(Mass(mass), 0), MouseFilter = MouseFilterEnum.Ignore };

    /// <summary>
    /// Platz für die Meldung eines abgelehnten Befehls im Fenster (wie im Marktfenster): Die Meldungsecke liegt sonst hinter dem Fenster. Leer
    /// nimmt er keinen Platz.
    /// </summary>
    protected static Label Meldungsfeld() => new()
    {
        ThemeTypeVariation = "TischBetrag", AutowrapMode = TextServer.AutowrapMode.WordSmart, ClipText = true, MaxLinesVisible = 2,
        TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, VerticalAlignment = VerticalAlignment.Center,
        // Ein Label ist sonst nur so hoch wie sein Mindestmaß – mit ClipText wäre das 1: Eine Zeile mindestens, sonst die Höhe der Leiste
        CustomMinimumSize = new Vector2(180, 24), SizeFlagsVertical = SizeFlags.Fill, Visible = false, MouseFilter = MouseFilterEnum.Pass,
    };

    protected static void MeldungSetzen(Label? feld, string text)
    {
        if (feld is null || !IsInstanceValid(feld)) return;
        feld.Visible = text.Length > 0;
        if (feld.Text != text) feld.Text = feld.TooltipText = text;
    }

    /// <summary>Nadel, Hilfe und Schließen am rechten Ende der Kopfzeile.</summary>
    protected void KopfKnoepfe(HBoxContainer kopf, string hilfeText, string lexikon)
    {
        _nadel = Tisch.NurTastenfokus(Tisch.NadelKnopf("Festhalten: Das Fenster bleibt offen, wenn eine andere Tafel geöffnet wird."));
        _nadel.Toggled += Fenster.Festhalten;
        kopf.AddChild(_nadel);
        var hilfe = Tisch.NurTastenfokus(Tisch.QuadratKnopf("?", hilfeText + "\nKlick: Lexikon"));
        hilfe.Pressed += () => Lexikon.Oeffnen(lexikon);
        kopf.AddChild(hilfe);
        var zu = Tisch.NurTastenfokus(Tisch.QuadratKnopf("×", ""));
        zu.Pressed += Hide;
        kopf.AddChild(zu);
        foreach (var knopf in new Control[] { _nadel, hilfe }) Tooltips.Unter(knopf, kopf); // der Hinweis verdeckt die Nachbarn nicht
    }

    protected void NadelNachziehen() => _nadel?.SetPressedNoSignal(Fenster.Festgehalten);

    /// <summary>Die Leertaste bleibt die Pause, auch wenn der Fokus auf einem Knopf des Fensters liegt.</summary>
    public override void _Input(InputEvent eingabe)
    {
        if (Visible && eingabe is InputEventKey { Pressed: true, Keycode: Key.Space } && GetViewport().GuiGetFocusOwner() is BaseButton knopf && IsAncestorOf(knopf))
            knopf.ReleaseFocus();
    }
}
