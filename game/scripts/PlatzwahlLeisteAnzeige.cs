using Godot;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Die Leiste oben während des Setzens reihum: wer dran ist, wer schon steht und wer noch kommt, darunter eine kurze Zeile zum Geschehen.
/// Aussehen: ein Holzschild der Zunftlade (<c>zunftlade_thema.tres</c>). Sie fängt keine Klicks ab.
/// </summary>
public partial class PlatzwahlLeisteAnzeige : Control
{
    private LadeFlaeche _schild = null!;
    private HFlowContainer _reihe = null!;
    private Label _zeile = null!;
    private string _plan = "";

    public override void _Ready()
    {
        LadeStil.Anwenden(this);
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _schild = LadeStil.Flaeche(this, "LadeSchild");
        _schild.MouseFilter = MouseFilterEnum.Ignore;
        var spalte = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        _schild.AddChild(spalte);
        _reihe = new HFlowContainer { Alignment = FlowContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore };
        _reihe.AddThemeConstantOverride("h_separation", FensterStil.Mass("spalten_abstand", "WuerfelMasse"));
        spalte.AddChild(_reihe);
        _zeile = LadeStil.Text(spalte, "");
        _zeile.HorizontalAlignment = HorizontalAlignment.Center;
        _zeile.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        Hide();
    }

    public void Zuruecksetzen()
    {
        _plan = "";
        Hide();
    }

    public void Aktualisieren(Startreihenfolge s, Konto spieler, string meldung, float rechtsFrei)
    {
        // Breite und Lage folgen dem Fenster (schmale Fenster, Oberfläche 150 und 200 %)
        // Mittig; steht rechts die Bautafel (ab <rechtsFrei>), rückt die Leiste nach links und bricht um
        var rand = FensterStil.Mass("leiste_rand", "WuerfelMasse");
        var grenze = Math.Min(Size.X, rechtsFrei);
        var breite = Math.Min(FensterStil.Mass("leiste_breite", "WuerfelMasse"), grenze - 2 * rand);
        _schild.CustomMinimumSize = new Vector2(breite, 0);
        _schild.Size = new Vector2(breite, _schild.GetCombinedMinimumSize().Y);
        _schild.Position = new Vector2(Math.Min((Size.X - breite) / 2, grenze - rand - breite), FensterStil.Mass("leiste_oben", "WuerfelMasse"));

        var eintraege = Wuerfeltafel.Leiste(s);
        var plan = meldung + "|" + string.Join(";", eintraege.Select(e => $"{e.Haus.Inhaber}{e.Steht}{e.Dran}"));
        if (plan == _plan) return;
        _plan = plan;
        UiHilfe.KinderEntfernen(_reihe);
        for (var i = 0; i < eintraege.Count; i++)
        {
            var e = eintraege[i];
            var paar = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            var wappen = WappenBild.Neu(e.Haus.Wappen, FensterStil.Mass("wappen", "WuerfelMasse"));
            wappen.MouseFilter = MouseFilterEnum.Ignore;
            paar.AddChild(wappen);
            var name = e.Haus == spieler ? "Ihr" : e.Haus.Inhaber;
            LadeStil.Text(paar, $"{i + 1}. {name}{(e.Dran ? " – jetzt" : e.Steht ? " – steht" : "")}",
                e.Dran ? "LadeTextGut" : e.Steht ? "LadeTextLeise" : "LadeText");
            _reihe.AddChild(paar);
        }
        _zeile.Text = meldung;
        _zeile.Visible = meldung.Length > 0;
    }
}
