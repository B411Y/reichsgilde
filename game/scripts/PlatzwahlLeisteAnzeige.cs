using Godot;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Die Leiste oben während des Setzens reihum: wer dran ist, wer schon steht und wer noch kommt, darunter eine kurze Zeile zum Geschehen.
/// Aussehen: schmaler Steinrahmen um dunkles Holz wie das Marktfenster (<c>TischRahmenSchmal</c>). Sie fängt keine Klicks ab. Bei knappem Bild (große Oberfläche) nennt sie
/// nur das Haus am Zug beim Namen, die anderen mit Wappen und Nummer, und liegt oben auf der Zeitleiste (die Zeit steht ohnehin) – sonst verdeckte sie
/// die Bautafel.
/// </summary>
public partial class PlatzwahlLeisteAnzeige : Control
{
    private SteinRahmen _schild = null!;
    private HFlowContainer _reihe = null!;
    private Label _zeile = null!;
    private string _plan = "";

    public override void _Ready()
    {
        Theme = FensterStil.Thema;
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _schild = new SteinRahmen("TischRahmenSchmal") { MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_schild);
        var spalte = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        _schild.AddChild(spalte);
        _reihe = new HFlowContainer { Alignment = FlowContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore };
        _reihe.AddThemeConstantOverride("h_separation", FensterStil.Mass("spalten_abstand", "WuerfelMasse"));
        spalte.AddChild(_reihe);
        _zeile = new Label { ThemeTypeVariation = "TischDunkelWort", HorizontalAlignment = HorizontalAlignment.Center };
        spalte.AddChild(_zeile);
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
        var eng = Size.Y < FensterStil.Mass("eng_hoehe", "WuerfelMasse");
        // Mittig; steht rechts die Bautafel (ab <rechtsFrei>), rückt die Leiste nach links und bricht um. Knapp: oben über die ganze Breite
        var rand = FensterStil.Mass(eng ? "rand_eng" : "leiste_rand", "WuerfelMasse");
        var grenze = eng ? Size.X : Math.Min(Size.X, rechtsFrei);
        var breite = Math.Max(Math.Min(FensterStil.Mass("leiste_breite", "WuerfelMasse"), grenze - 2 * rand),
            Math.Min(FensterStil.Mass("leiste_min", "WuerfelMasse"), Size.X - 2 * rand));
        _schild.CustomMinimumSize = new Vector2(breite, 0);
        _schild.Size = new Vector2(breite, _schild.GetCombinedMinimumSize().Y);
        _schild.Position = new Vector2(Math.Max(rand, Math.Min((Size.X - breite) / 2, grenze - rand - breite)), eng ? 0 : FensterStil.Mass("leiste_oben", "WuerfelMasse"));

        var eintraege = Wuerfeltafel.Leiste(s);
        var plan = $"{eng}|{meldung}|" + string.Join(";", eintraege.Select(e => $"{e.Haus.Inhaber}{e.Steht}{e.Dran}"));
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
            var name = eng && !e.Dran ? "" : e.Haus == spieler ? "Ihr" : e.Haus.Inhaber;
            paar.AddChild(new Label // wer dran ist, leuchtet; wer steht, tritt zurück
            {
                Text = name.Length == 0 ? $"{i + 1}." : $"{i + 1}. {name}", ThemeTypeVariation = e.Dran ? "TischDunkelLageGut" : e.Steht ? "TischDunkelLeise" : "TischDunkelWort",
                MouseFilter = MouseFilterEnum.Ignore,
            });
            _reihe.AddChild(paar);
        }
        _zeile.Text = meldung;
        _zeile.Visible = meldung.Length > 0;
    }
}
