using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Die kleinen Fenster über dem Karrenfenster: Menge wählen (Rechtsklick), Rückfrage bei Kauf und Verkauf und die Meldung, warum etwas
/// abgebrochen wurde. Solange eines offen ist, prüft es jedes Bild gegen den jetzigen Stand.
/// </summary>
public partial class KarrenTischAnzeige
{
    private Rueckfragefenster _frage = null!;

    private bool FrageOffen => _gebaut && _frage.Offen;

    private void FrageBauen()
    {
        _frage = new Rueckfragefenster();
        _frage.Gemeldet += text => Gemeldet?.Invoke(text);
        AddChild(_frage);
    }

    private void FrageSchliessen()
    {
        if (_gebaut) _frage.Schliessen();
    }

    private void FragePruefen() => _frage.Pruefen();

    private void Abbruch(string grund) => Abbruch(Grund.Abgebrochen(grund));

    private void Abbruch(Grund grund)
    {
        if (!_gebaut) { Gemeldet?.Invoke("✗ " + string.Join(" ", grund.Zeilen)); return; }
        _frage.Abbruch(_simulation?.Wirtschaft, grund);
    }

    /// <summary>Wohin ein Rechtsklick auf diesen Platz führt: vom Lager und vom Markt auf den gewählten Karren, vom Karren ins Lager bzw. zum Verkauf.</summary>
    private Vorgang? Rechtsklickziel(Stadtwirtschaft w, Zug z) => z.Quelle switch
    {
        Quelle.Lager when _karren is not null => new Vorgang(Art.Laden, _karren, z.Ware, z.Lager, 0),
        Quelle.Markt when _karren is not null => new Vorgang(Art.Kaufen, _karren, z.Ware, null, 0),
        Quelle.Karren => new Vorgang(Art.Abladen, z.Karren!, z.Ware, z.Karren!.StandortVon(w), z.Karren!.Ladung.GetValueOrDefault(z.Ware)),
        Quelle.KarrenAmMarkt => new Vorgang(Art.Verkaufen, z.Karren!, z.Ware, null, z.Karren!.Ladung.GetValueOrDefault(z.Ware)),
        _ => null,
    };

    private void MengeFragen(Zug z)
    {
        if (_simulation?.Wirtschaft is not { } w || Rechtsklickziel(w, z) is not { } v) return;
        if (Pruefen(w, v, null, geld: false, out var hoechst) is { } grund) { Abbruch(grund); return; }
        var menge = hoechst;
        var (spalte, _) = _frage.Blatt(v.Art switch
        {
            Art.Laden => $"Wie viel {v.Ware} aufladen?", Art.Abladen => $"Wie viel {v.Ware} abladen?",
            Art.Kaufen => $"Wie viel {v.Ware} kaufen?", _ => $"Wie viel {v.Ware} verkaufen?",
        });
        var zeilen = Rueckfragefenster.Zeilen(spalte, v.Ware, w, v.Art == Art.Abladen ? $"Von {v.Karren.Name}" : v.Art == Art.Verkaufen ? $"Von {v.Karren.Name}" : $"Auf {v.Karren.Name}", "", "");

        var mengen = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        mengen.AddThemeConstantOverride("separation", KMass("luecke"));
        spalte.AddChild(mengen);
        mengen.AddChild(Schrift("Menge", "KarrenBlattFett"));
        var weniger = Tisch.NurTastenfokus(Tisch.QuadratKnopf("−", ""));
        mengen.AddChild(weniger);
        var feld = new LineEdit
        {
            ThemeTypeVariation = "TischMengeFeld", Text = menge.ToString(System.Globalization.CultureInfo.InvariantCulture), Alignment = HorizontalAlignment.Center,
            CustomMinimumSize = new Vector2(KMass("menge"), KMass("quadrat")), SelectAllOnFocus = true,
        };
        mengen.AddChild(feld);
        var mehr = Tisch.NurTastenfokus(Tisch.QuadratKnopf("+", ""));
        mengen.AddChild(mehr);
        var alles = Tisch.NurTastenfokus(Tisch.Knopf("alles"));
        mengen.AddChild(alles);

        var reihe = Rueckfragefenster.Knopfreihe(spalte);
        var los = Rueckfragefenster.Antwort(reihe, v.Art switch { Art.Laden => "Aufladen", Art.Abladen => "Abladen", Art.Kaufen => "Kaufen …", _ => "Verkaufen …" }, haupt: true, () => { });
        _frage.Fokus(Rueckfragefenster.Antwort(reihe, "Abbrechen", haupt: false, FrageSchliessen));

        // Eine Menge über dem Höchstwert (getippt, oder der Bestand ist inzwischen gesunken) bleibt stehen, rot, bis man neu wählt
        void Zeigen()
        {
            var gilt = menge >= 1 && menge <= hoechst;
            weniger.Disabled = menge <= 1;
            mehr.Disabled = menge >= hoechst;
            los.Disabled = !gilt;
            zeilen[1].Visible = gilt || v.Art is not (Art.Kaufen or Art.Verkaufen); // kein Preis zu einer Menge, die nicht geht
            zeilen[2].ThemeTypeVariation = gilt ? "KarrenBlattText" : "KarrenBlattWarnung";
            Setzen(zeilen[2], gilt ? $"Höchstens {Zahlenformat.Ganz(hoechst)}." : $"Geht nicht: nur 1 bis {Zahlenformat.Ganz(hoechst)}.");
        }
        void Setze(int n)
        {
            menge = Math.Clamp(n, 0, hoechst);
            feld.ReleaseFocus();
            feld.Text = menge.ToString(System.Globalization.CultureInfo.InvariantCulture);
            Zeigen();
        }
        weniger.Pressed += () => Setze(Math.Min(menge - 1, hoechst));
        mehr.Pressed += () => Setze(menge + 1);
        alles.Pressed += () => Setze(hoechst);
        feld.TextChanged += t => { menge = int.TryParse(t, out var n) ? n : 0; Zeigen(); };
        feld.TextSubmitted += _ => feld.ReleaseFocus();
        los.Pressed += () =>
        {
            if (_simulation?.Wirtschaft is not { } jetzt || menge <= 0 || menge > hoechst) return;
            FrageSchliessen();
            if (Pruefen(jetzt, v, menge, geld: true, out var n) is { } nein) Abbruch(nein);
            else Ausfuehren(v, n);
        };

        void Auffrischen()
        {
            if (_simulation?.Wirtschaft is not { } jetzt) return;
            if (Pruefen(jetzt, v, null, geld: false, out var neu) is { } nein) { Abbruch(nein); return; }
            hoechst = neu;
            var geld = jetzt.Daten.Allgemein.Waehrung;
            Setzen(zeilen[1], v.Art switch
            {
                Art.Laden => $"Im Lager: {Zahlenformat.Ganz(v.Lager!.ImLager(v.Ware))}",
                Art.Abladen => $"Im Lager ist Platz für {Zahlenformat.Ganz(v.Lager!.FreierLagerplatz(v.Ware))}." +
                    (v.Karren.OhneLagerplatz(v.Lager).TryGetValue(v.Ware, out var zuviel)
                        ? $"\nVon der Ladung passen {Zahlenformat.Ganz(zuviel)} {v.Ware} nicht ins Lager."
                        : ""),
                Art.Kaufen => $"Kostet {Zahlenformat.Kommazahl(jetzt.KarrenKaufpreis(v.Ware, Math.Clamp(menge, 0, hoechst)))} {geld}.",
                _ => $"Bringt {Zahlenformat.Kommazahl(jetzt.KarrenHandelBarerloes(v.Karren, v.Ware, Math.Clamp(menge, 0, hoechst)))} {geld} nach Steuer.",
            });
            Zeigen();
        }
        _frage.Auffrischen = Auffrischen;
        Auffrischen();
    }

    /// <summary>Kauf und Verkauf am Markt: die gemeinsame Rückfrage (<see cref="Rueckfragefenster.Handel"/>).</summary>
    private void Rueckfrage(Vorgang v, int menge)
    {
        if (_simulation is null || _spieler is null) return;
        _frage.Handel(_simulation, _spieler, v.Karren, v.Ware, v.Art == Art.Kaufen, menge, befehl => Befehlen(befehl));
    }
}
