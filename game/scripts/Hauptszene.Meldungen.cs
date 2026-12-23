using System.Linq;
using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

namespace Reichsgilde;

/// <summary>
/// <b>Meldungen</b> (Benachrichtigungen, Stufe 1) und die <b>Hilfe</b> (PR #197) – ein Teil der <c>partial class Hauptszene</c>.
///
/// Der Kern meldet jede Meldung mit Art, Haus, Person und Ort (<see cref="Meldung"/>, <c>Stadtwirtschaft.Gemeldet</c>, Stufe 2). <see cref="Protokollieren"/> ordnet
/// sie ein (<see cref="Meldungsordnung"/>, Zuordnung in <c>game/daten/meldungen.json</c>: die Art des Kerns, sonst wie in Stufe 1 der Text) und verteilt sie nach
/// <see cref="Meldestufe"/>: <b>Verlauf</b> (Briefablage im Kontorbuch, über alle Jahre der Sitzung),
/// <b>Siegel</b> (Ecke unten rechts, <see cref="Siegelecke"/>, ein Siegel je Thema mit Zähler) oder <b>Brief</b> (kommt ebenfalls als Faltbrief in die Ecke; der große Brief <see cref="BriefAnzeige"/> öffnet nur per Klick, hält nie die Zeit an).
/// Die Wahl je Art steht in den Einstellungen (<see cref="Meldungseinstellungen"/>). Alle Meldungen kommen nach rechts unten, auch abgelehnte Befehle („✗“);
/// jedes neue Siegel und jeder Brief liegt als geschlossener Faltbrief in der Ecke und öffnet sich erst per Klick (keine Einblendung, Nutzer 21.11.2026).
/// Siegel und Brief zeigen das Porträt des Betroffenen (<see cref="PortraetFuer"/>), bei einer Meldung über ein Geheimnis dazu das Siegel seiner Art
/// (<see cref="Meldung.GeheimnisArt"/>, <see cref="CharakterAnzeige.GeheimnisSiegelBild"/>); „Hinsehen“ fährt zu Betrieb, Wohnhaus oder Ort und öffnet die Auswahl bzw.
/// das Charakterfenster (<see cref="MeldungAnsteuern"/>). Nach dem Laden kommt der Verlauf aus dem Spielstand (<see cref="VerlaufAusSpielstand"/>).
///
/// Damit nichts überflutet:
///   • <b>Jahreswechsel</b>: Gericht, Rat, Steuer, Stand, Personal, Bank und Spitzel der Jahresabrechnung werden zu <i>einem</i> Brief „Jahresbericht“; einzeln bleiben
///     nur ein Todesfall und eine Anklage gegen das eigene Haus.
///   • <b>Stillstand</b> („Es fehlt …“, „Lager voll“): ein Siegel je Betrieb, erst nach etwa einer Spielstunde Dauer, es aktualisiert sich und geht mit dem Stillstand.
///   • <b>Nacht</b>: Einbrüche und Überfälle zwischen 20 und 23 Uhr und das Nachtgeschehen der Jahresabrechnung kommen am Morgen als ein Brief „Die Nacht“.
///   • <b>Rivalen</b> (Züge der KI-Häuser) nur im Verlauf; <b>fremde Unterwelt und fremde Spitzel</b> (der Kern meldet sie an alle) werden verworfen.
/// Nichts davon pausiert (Mehrspieler).
///
/// Hilfe: die Steuerung (früher im Kasten oben links) in einem Fenster in der Bildmitte – F1, Eintrag im Spielmenü, beim allerersten Spiel einmal von selbst.
/// </summary>
public partial class Hauptszene
{
    /// <summary>Zeit in Spielminuten, die ein Stillstand anhalten muss, bevor ein Siegel erscheint.</summary>
    private const int StillstandMinuten = 60;
    private const int VerlaufHoechstens = 3000;
    private const double FehlerSekunden = 25;

    private Siegelecke _ecke = null!;
    private BriefAnzeige _brief = null!;
    /// <summary>Neue Siegel und Briefe erscheinen erst groß mittig unten und wandern dann in die Ecke.</summary>
    /// <summary>Alle Meldungen der Sitzung, die neueste zuerst (Briefablage im Kontorbuch).</summary>
    private readonly List<Meldungsposten> _verlauf = new();
    private readonly List<Meldungsposten> _jahresSammler = new(), _nachtSammler = new();
    private long _nachtTag;
    /// <summary>Betriebe mit Mangel: seit wann (Spielminute), letzter Grund, Anzahl der Meldungen; <c>Probe</c> = Vorführung (kein Abgleich mit dem Betrieb).</summary>
    private readonly Dictionary<string, (long Seit, string Grund, int Zahl, bool Probe)> _stillstaende = new();
    private double _meldungsUhr;

    private PanelContainer _hilfe = null!;
    private Label _hilfeKopf = null!;

    private void MeldungenBauen()
    {
        _ecke = new Siegelecke();
        GetNode<CanvasLayer>("Oberflaeche").AddChild(_ecke);
        _ecke.Angeklickt += SiegelGelesen;
        _brief = new BriefAnzeige();
        GetNode<CanvasLayer>("Oberflaeche").AddChild(_brief);
        _brief.ZielGewaehlt += BriefZiel;
        _brief.Hinsehen += MeldungAnsteuern;
        _brief.HinsehenZiel = HinsehenZiel;
        _brief.GeheimnisTipp = GeheimnisTipp;
        EntscheidungsbriefBauen();
    }

    private Meldungsordnung Ordnung => Meldungseinstellungen.Ordnung;

    /// <summary>Ist es eine Warnung? Abgelehnte Befehle („✗“) und Gefahren („⚠“).</summary>
    private static bool IstWarnung(string meldung) => meldung.StartsWith('✗') || meldung.StartsWith('⚠');

    /// <summary>Eine Meldung des Kerns (<c>Stadtwirtschaft.Gemeldet</c>). Gelungene Brände und Überfälle gegen das eigene Haus bekommen das Warnzeichen „⚠ “.</summary>
    private void Protokollieren(Meldung m)
    {
        var warnen = m.Art is Meldungsart.Feuer or Meldungsart.Ueberfall && m.Wichtigkeit >= Meldungswichtigkeit.Hoch
                     && _spieler is not null && _simulation?.Wirtschaft?.HausVon(m) == _spieler;
        Protokollieren(warnen ? "⚠ " + m.Text : m.Text, m);
    }

    /// <summary>Eine Meldung der Oberfläche selbst (abgelehnter Befehl „✗ …“, Betreten eines Gebäudes …) – ohne Art des Kerns.</summary>
    private void Protokollieren(string meldung) => Protokollieren(meldung, null);

    private void Protokollieren(string meldung, Meldung? kern)
    {
        // Ein Befehl meldet sein Ergebnis, die Stadt dieselbe Nachricht für alle – nur einmal zeigen.
        if (_verlauf.Count > 0 && _verlauf[0].Original == meldung) return;
        var w = _simulation?.Wirtschaft;
        Einstufung e;
        if (w is not null && _spieler is not null) e = Ordnung.Einstufen(w, _spieler, meldung, kern);
        else e = new Einstufung(Ordnung.Einordnen(meldung), Betroffenheit.Stadt, Meldungsordnung.Ohne(meldung), IstWarnung(meldung), false, false);
        if (e.Verwerfen) return; // Geheimnisse anderer Häuser: der Kern meldet sie an alle, der Spieler soll sie nicht lesen
        var stufe = Meldungsordnung.Stufe(e.Art, e.Bezug, e.Text, Meldungseinstellungen.Wahl(e.Art.Id));
        if (stufe == Meldestufe.Aus) return;
        if (w is not null) KlangOberflaeche.Meldung(meldung, w.Daten.Allgemein.Waehrung, glocke: false); // Fehlerton („✗“) oder Münzen; Siegel und Briefe haben eigene Töne

        var posten = new Meldungsposten
        {
            Zeit = _simulation?.Zeit.UhrzeitText ?? "", Jahr = _simulation?.Zeit.Jahr ?? 0, Text = e.Text, Original = meldung, Art = e.Art, Bezug = e.Bezug, Stufe = stufe,
            Warnung = e.Warnung, RivalenZug = e.RivalenZug, Kern = kern,
            Betrieb = EigenerBetrieb(w, kern, e.Text),
        };
        _verlauf.Insert(0, posten);
        if (_verlauf.Count > VerlaufHoechstens) _verlauf.RemoveAt(_verlauf.Count - 1);
        if (stufe >= Meldestufe.Siegel) Verteilen(posten, stufe);
    }

    /// <summary>Ein Betrieb heißt seit dem Ausbau anders: Sein offener Stillstand und dessen Siegel ziehen mit (sonst stünde er bald doppelt da).</summary>
    private void StillstandUmbenennen(string alt, string neu)
    {
        if (_stillstaende.Remove(alt, out var stand)) _stillstaende[neu] = stand;
        if (_ecke.Finden("still:" + alt) is { } siegel) siegel.Schluessel = "still:" + neu;
    }

    /// <summary>Der eigene Betrieb einer Meldung: der Ort des Kerns, sonst der längste eigene Betriebsname im Text.</summary>
    private string? EigenerBetrieb(Stadtwirtschaft? w, Meldung? kern, string text)
    {
        if (w is null || _spieler is null) return null;
        if (kern is { Ort: Meldungsort.Betrieb, Ortsname: { } name } && w.BetriebMitName(name) is { } ort && ort.Konto == _spieler) return ort.Name;
        // Alte Meldungen nennen den Betrieb beim Namen vor dem Ausbau
        return w.Betriebe.Where(b => b.Konto == _spieler).SelectMany(b => w.NamenVon(b).Select(n => (Text: n, b.Name)))
            .Where(x => text.Contains(x.Text, StringComparison.Ordinal)).OrderByDescending(x => x.Text.Length).Select(x => x.Name).FirstOrDefault();
    }

    /// <summary>
    /// Nach dem Laden (und zum Spielbeginn): der Verlauf aus dem Spielstand des Kerns (<c>Stadtwirtschaft.Meldungsverlauf</c>, die letzten Meldungen aller Häuser),
    /// eingeordnet wie im Spiel, aber ohne Siegel und Briefe. Züge der KI erkennt der Text in den Entscheidungen der Rivalen. Ein alter Spielstand hat keinen Verlauf –
    /// dann wie früher nur die letzten Züge der KI.
    /// </summary>
    private void VerlaufAusSpielstand(Stadtwirtschaft w, Konto spieler)
    {
        _verlauf.Clear();
        if (w.Meldungsverlauf.Count == 0)
        {
            foreach (var rivale in w.Rivalen)
                foreach (var zug in rivale.Entscheidungen.Reverse())
                    Protokollieren(zug);
            return;
        }
        var kiZug = Ordnung.Art("KI-Zug");
        foreach (var m in w.Meldungsverlauf)
        {
            var zeit = new Spielzeit(m.Minute);
            var e = w.Rivalen.Any(r => r.Entscheidungen.Contains(m.Text))
                ? new Einstufung(kiZug, Betroffenheit.Fremd, m.Text, false, false, true)
                : Ordnung.Einstufen(w, spieler, m.Text, m);
            if (e.Verwerfen) continue;
            var stufe = Meldungsordnung.Stufe(e.Art, e.Bezug, e.Text, Meldungseinstellungen.Wahl(e.Art.Id));
            if (stufe == Meldestufe.Aus) continue;
            _verlauf.Insert(0, new Meldungsposten
            {
                Zeit = zeit.UhrzeitText, Jahr = zeit.Jahr, Text = e.Text, Original = m.Text, Art = e.Art, Bezug = e.Bezug, Stufe = stufe, Warnung = e.Warnung,
                RivalenZug = e.RivalenZug, Kern = m, Betrieb = EigenerBetrieb(w, m, e.Text),
            });
        }
        if (_verlauf.Count > VerlaufHoechstens) _verlauf.RemoveRange(VerlaufHoechstens, _verlauf.Count - VerlaufHoechstens);
    }

    private bool IstJahreswechsel => _simulation?.Zeit is { } z && z.VergangeneMinuten > 0 && (z.MinuteImTag == 0 || z.MinuteImTag >= Spielzeit.MinutenProTag - 2);
    /// <summary>Zwischen 20 und 23 Uhr und in der Jahresabrechnung (dort läuft das „Nachtgeschehen“ der Unterwelt) ist Nacht.</summary>
    private bool IstNacht => _simulation?.Zeit is { } z && (z.UhrzeitInMinuten >= 20 * 60 || IstJahreswechsel);
    private long Tag => _simulation is null ? 0 : _simulation.Zeit.VergangeneMinuten / Spielzeit.MinutenProTag;

    /// <summary>Stillstände, Nacht und Jahreswechsel werden gesammelt; alles andere wird gleich ein Siegel oder ein Brief.</summary>
    private void Verteilen(Meldungsposten posten, Meldestufe stufe)
    {
        var art = posten.Art;
        if (art.Sammeln == "stillstand" && posten.Bezug == Betroffenheit.Eigen && Meldungsordnung.Stillstandsbetrieb(posten.Text) is { } name)
        {
            var grund = posten.Text[(name.Length + 1)..].Trim();
            if (!Meldungsordnung.IstMangel(grund)) return; // Umbau: gewollt, kein Siegel
            var seit = _simulation.Zeit.VergangeneMinuten;
            _stillstaende[name] = _stillstaende.TryGetValue(name, out var alt) ? (alt.Seit, grund, alt.Zahl + 1, alt.Probe) : (seit, grund, 1, false);
            return;
        }
        if (art.Sammeln == "nacht" && stufe == Meldestufe.Brief && IstNacht)
        {
            _nachtSammler.Add(posten);
            _nachtTag = IstJahreswechsel ? Tag - 1 : Tag; // der Brief kommt am Morgen, also mit dem nächsten Tag (beim Jahreswechsel gleich)
            return;
        }
        if (art.Sammeln == "jahresbericht" && IstJahreswechsel && !art.Einzeln.Any(t => posten.Text.Contains(t, StringComparison.Ordinal) && posten.Bezug == Betroffenheit.Eigen))
        {
            _jahresSammler.Add(posten);
            return;
        }
        SiegelAnlegen(posten); // Siegel und Brief kommen gleich an: als Faltbrief in der Ecke, geöffnet erst per Klick (Nutzer 21.11.2026)
        if (stufe == Meldestufe.Brief && art.Thema == "gefahr") KlangOberflaeche.Spielen(KlangOberflaeche.Ereignis.Meldung); // leise Glocke bei Gefahr
    }

    // ── Siegel ───────────────────────────────────────────────────────────────

    private void SiegelAnlegen(Meldungsposten posten)
    {
        var thema = Ordnung.Thema(posten.Art.Thema);
        var fehler = posten.Art.Id == "Fehler";
        var neu = _ecke.Hinzufuegen("thema:" + thema.Id, thema, posten, SiegelBrief, fehler ? FehlerSekunden : 0);
        _ecke.Finden("thema:" + thema.Id)?.BildSetzen(SiegelBild(posten)); // das Porträt des Neuesten (oder keins)
        if (neu || !fehler) KlangOberflaeche.Spielen(KlangOberflaeche.Ereignis.MeldungSiegel);
        _ecke.TippsAuffrischen();
        if (neu) _ecke.Finden("thema:" + thema.Id)?.Erscheinen(); // der kleine Faltbrief erscheint mit einem Sprung
    }

    /// <summary>Der Brief zu einem Siegel: bei einem Stapel alle Meldungen (neueste oben), bei einem Stillstand der Stand von jetzt.</summary>
    private Brief SiegelBrief(Siegel s)
    {
        var thema = Ordnung.Thema(s.ThemaId);
        if (s.Schluessel.StartsWith("still:", StringComparison.Ordinal))
        {
            var name = s.Schluessel[6..];
            var b = _simulation.Wirtschaft?.BetriebMitName(name);
            var grund = b?.Stillstand ?? (_stillstaende.TryGetValue(name, out var st) ? st.Grund : "");
            var seit = _stillstaende.TryGetValue(name, out var m) ? (int)((_simulation.Zeit.VergangeneMinuten - m.Seit) / 60) : 0;
            return new Brief
            {
                Schluessel = s.Schluessel, Titel = "Die Arbeit ruht", Absender = "Euer Vorarbeiter", Farbe = Color.FromHtml(thema.Farbe), Thema = thema.Id, Ziel = "betrieb", Betrieb = name,
                Zeilen = { (name, grund != "" ? $"{grund}" : "Die Arbeit läuft wieder.", true) },
                Fuss = seit >= 1 ? $"Seit etwa {seit} Spielstunden." : "Seit gut einer Spielstunde.",
            };
        }
        var art = s.Posten[0].Art;
        var einzeln = s.Posten.Count == 1 || s.Posten.All(p => p.Art == art);
        var brief = new Brief
        {
            Schluessel = s.Schluessel, Titel = einzeln ? art.Titel : thema.Name, Absender = einzeln ? art.Absender : "Euer Haushofmeister", Farbe = Color.FromHtml(thema.Farbe), Thema = thema.Id,
            Ziel = einzeln ? art.Ziel : "", Betrieb = einzeln ? s.Posten[0].Betrieb : null,
        };
        foreach (var p in s.Posten.Take(60))
            brief.Zeilen.Add(new Briefzeile($"{p.Jahr} · {p.Zeit}" + (einzeln ? "" : " · " + p.Art.Name), p.Art.Id == "Fehler" ? p.Text.TrimStart('✗', ' ') : p.Text, p.Warnung, p.Kern));
        if (s.Posten.Count == 1) PortraetUndZiel(brief, s.Posten[0].Kern);
        return brief;
    }

    private void SiegelGelesen(Siegel s)
    {
        if (s.Schluessel == "entscheidung") // das Feder-Siegel holt die beiseitegelegten Fragen zurück
        {
            KlangOberflaeche.Spielen(KlangOberflaeche.Ereignis.MeldungBrief);
            _entscheidungSpaeter.Clear();
            EntscheidungenAbgleichen();
            return;
        }
        KlangOberflaeche.Spielen(KlangOberflaeche.Ereignis.MeldungBrief);
        _brief.Zeigen(s.BriefBauer?.Invoke(s) ?? new Brief { Titel = "Nachricht" });
        if (s.Schluessel.StartsWith("still:", StringComparison.Ordinal)) { s.Gelesen = true; s.QueueRedraw(); } // bleibt, bis der Betrieb wieder läuft
        else _ecke.Entfernen(s);
    }

    // ── Briefe ───────────────────────────────────────────────────────────────

    // ── Porträt und Hinsehen (Stufe 2) ───────────────────────────────────────

    /// <summary>
    /// Wen eine Meldung zeigt: die Person, die der Kern nennt; bei Anklage, Schulden, Meisterprüfung und Aufstieg das Oberhaupt des Hauses; sonst niemanden
    /// (ein Stillstand oder Einbruch hat kein Gesicht).
    /// </summary>
    private Person? PortraetFuer(Meldung? m)
    {
        if (m is null || _simulation?.Wirtschaft is not { } w || !w.Familien.IstAktiv) return null;
        if (w.PersonVon(m) is { } p) return p;
        return m.Art is Meldungsart.Anklage or Meldungsart.Schulden or Meldungsart.Meisterpruefung or Meldungsart.StandAufstieg && w.HausVon(m) is { } haus
            ? w.Familien.Von(haus)?.Oberhaupt : null;
    }

    private void PortraetUndZiel(Brief brief, Meldung? m)
    {
        brief.Kern = m;
        if (PortraetFuer(m) is { } p && _simulation.Wirtschaft is { } w)
        {
            brief.Person = p;
            brief.Buch = w.Familien;
        }
    }

    /// <summary>
    /// Das kleine Bild am Siegel: das Porträt des Betroffenen (gerahmt) und, wenn die Meldung von einem Geheimnis handelt, rechts daneben das Siegel
    /// seiner Art (<see cref="Meldung.GeheimnisArt"/>) – oder null.
    /// </summary>
    private Control? SiegelBild(Meldungsposten posten)
    {
        var portraet = PortraetRahmen(posten.Kern);
        if (CharakterAnzeige.GeheimnisSiegelBild(posten.Kern?.GeheimnisArt, 30) is not { } geheim) return portraet;
        var reihe = new HBoxContainer();
        reihe.AddThemeConstantOverride("separation", 2);
        if (portraet is not null) reihe.AddChild(portraet);
        reihe.AddChild(geheim);
        return reihe;
    }

    /// <summary>Wie der Brief das Siegel einer Geheimnisart erklärt (Tooltip): Name und Beschreibung aus den Daten.</summary>
    private string GeheimnisTipp(Reichsgilde.Core.Geheimnisse.Geheimnisart art) =>
        _simulation?.Wirtschaft?.Geheimnisse is { IstAktiv: true } g ? $"Ein Geheimnis – {g.Daten.Art(art).Name}: {g.Daten.Art(art).Beschreibung}" : "Ein Geheimnis";

    /// <summary>Das kleine Porträt am Siegel (gerahmt) – oder null.</summary>
    private Control? PortraetRahmen(Meldung? kern)
    {
        if (PortraetFuer(kern) is not { } p || _simulation.Wirtschaft is not { } w) return null;
        var rahmen = new PanelContainer();
        rahmen.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.09f, 0.07f, 0.05f), BorderColor = new Color(0.09f, 0.07f, 0.05f),
            BorderWidthLeft = 2, BorderWidthTop = 2, BorderWidthRight = 2, BorderWidthBottom = 2,
        });
        var bild = PortraetAnzeige.Neu(28);
        bild.Zeigen(w.Familien, p);
        rahmen.AddChild(bild);
        return rahmen;
    }

    /// <summary>Wohin „Hinsehen“ zu einer Meldung führt (Tooltip) – null, wenn sie keinen Ort, kein Haus und keine Person nennt.</summary>
    private string? HinsehenZiel(Meldung m)
    {
        if (_simulation?.Wirtschaft is not { } w) return null;
        var haus = w.HausVon(m);
        return m.Ort switch
        {
            Meldungsort.Betrieb when w.BetriebMitName(m.Ortsname) is { } b => $"Zu {b.Name} fahren",
            Meldungsort.Gebaeude when m.X is not null || m.Ortsname is not null => "Zum Ort fahren",
            Meldungsort.Wohnhaus when haus is not null => haus == _spieler ? "Zum eigenen Wohnhaus" : $"Zum Wohnhaus von {haus.Inhaber}",
            _ => w.PersonVon(m) is { } p ? $"{p.Name}: Charakterfenster"
                : haus is not null && haus.IstAktiv ? (haus == _spieler ? "Zum eigenen Wohnhaus" : $"Zum Wohnhaus von {haus.Inhaber}") : null,
        };
    }

    /// <summary>
    /// „Hinsehen“: fährt die Kamera zum Ort der Meldung und öffnet, was dazugehört – den eigenen Betrieb (Kurzübersicht), die Auswahl eines fremden Gebäudes,
    /// die Tafel des eigenen Wohnhauses. Ohne Ort: das Charakterfenster der Person, sonst das Wohnhaus des Hauses. Drinnen geht es erst hinaus.
    /// </summary>
    private void MeldungAnsteuern(Meldung m)
    {
        if (_simulation?.Wirtschaft is not { } w) return;
        var haus = w.HausVon(m);
        if (m.Ort is Meldungsort.Keiner && w.PersonVon(m) is { } person)
        {
            _charakter.Oeffnen(person);
            return;
        }
        if (_stadt.InnenKennung is not null) _stadt.InnenansichtVerlassen();
        switch (m.Ort)
        {
            case Meldungsort.Betrieb when w.BetriebMitName(m.Ortsname) is { } betrieb:
                if (betrieb.Konto == _spieler) BetriebAuswaehlen(betrieb, hinfahren: true);
                else GebaeudeZeigen(Stadtansicht.BetriebsKennung(betrieb));
                return;
            case Meldungsort.Gebaeude:
                if (m.Ortsname is { } kennung && _stadt.Hinfahren(kennung)) return;
                if (m.X is { } x && m.Z is { } z) _stadt.HinfahrenZu(x, z);
                return;
        }
        if (haus is null) return;
        if (haus == _spieler)
        {
            WohnhausOeffnen(WohnhausAnzeige.Reiter.Haus);
            _stadt.Hinfahren(Stadtansicht.WohnhausKennung(haus));
        }
        else GebaeudeZeigen(Stadtansicht.WohnhausKennung(haus));
    }

    /// <summary>Ein Klick in der Briefablage: der Brief zur Meldung, wie er damals kam (Absender, Betreff, Text, Porträt, Knopf zum Ziel).</summary>
    private void AblageBriefOeffnen(Meldungsposten p)
    {
        var thema = Ordnung.Thema(p.Art.Thema);
        var brief = new Brief
        {
            Schluessel = "ablage", Titel = p.Art.Titel != "" ? p.Art.Titel : p.Art.Name, Absender = p.Art.Absender != "" ? p.Art.Absender : p.Art.Name,
            Farbe = Color.FromHtml(thema.Farbe), Thema = thema.Id, Ziel = p.Art.Ziel, Betrieb = p.Betrieb,
        };
        brief.Zeilen.Add(new Briefzeile($"{p.Jahr} · {p.Zeit}", p.Art.Id == "Fehler" ? p.Text.TrimStart('✗', ' ') : p.Text, p.Warnung, p.Kern));
        PortraetUndZiel(brief, p.Kern);
        KlangOberflaeche.Spielen(KlangOberflaeche.Ereignis.MeldungBrief);
        _brief.Zeigen(brief);
    }

    /// <summary>Wie ein Klick auf das Gebäude: Auswahl rechts, die Kamera fährt hin.</summary>
    private void GebaeudeZeigen(string kennung)
    {
        RechtsSchliessen();
        _auswahlKennung = kennung;
        AuswahlAnzeigen();
        _stadt.Hinfahren(kennung);
    }

    /// <summary>
    /// Ein fertiger Brief (Jahresbericht, Die Nacht) kommt wie jede Meldung als geschlossener Faltbrief in die Ecke; geöffnet wird er erst per Klick.
    /// <paramref name="vorlage"/> gibt die Art für Tipp und Verlauf, der Schlüssel hält ihn von den Themen-Stapeln getrennt.
    /// </summary>
    private void BriefAlsSiegel(Brief brief, string schluessel, Meldungsposten vorlage, bool gefahr = false) => BriefAlsSiegel(brief, schluessel, vorlage.Art, gefahr);

    private int _briefZaehler;

    /// <summary>Ein fertiger Brief ohne Meldungsposten (Starthinweis, Fristbrief): Schlüssel eindeutig, Art nach Wahl.</summary>
    private void BriefEinreihen(Brief brief, string artId = "Entscheidung") =>
        BriefAlsSiegel(brief, "brief:" + (brief.Schluessel != "" ? brief.Schluessel : "nr" + _briefZaehler++), Ordnung.Art(artId), false);

    private void BriefAlsSiegel(Brief brief, string schluessel, Meldeart art, bool gefahr)
    {
        var thema = Ordnung.Thema(brief.Thema);
        brief.Schluessel = schluessel;
        var posten = new Meldungsposten
        {
            Zeit = _simulation.Zeit.UhrzeitText, Jahr = _simulation.Zeit.Jahr, Text = brief.Titel, Original = brief.Titel, Art = art,
            Bezug = Betroffenheit.Eigen, Stufe = Meldestufe.Brief, Warnung = gefahr,
        };
        if (gefahr) KlangOberflaeche.Spielen(KlangOberflaeche.Ereignis.Meldung); // leise Glocke bei Gefahr
        KlangOberflaeche.Spielen(KlangOberflaeche.Ereignis.MeldungSiegel);
        var neu = _ecke.Hinzufuegen(schluessel, thema, posten, _ => brief, 0, stapeln: false);
        _ecke.TippsAuffrischen();
        if (neu) _ecke.Finden(schluessel)?.Erscheinen();
    }

    /// <summary>Die Jahresabrechnung ist durch: Was sich dabei angesammelt hat, kommt als ein Brief „Jahresbericht“.</summary>
    private void JahresberichtAusgeben(int jahr)
    {
        if (_jahresSammler.Count == 0) return;
        var thema = Ordnung.Thema("rat");
        var brief = new Brief { Titel = $"Jahresbericht {jahr}", Absender = "Der Ratsschreiber", Farbe = Color.FromHtml(thema.Farbe), Thema = thema.Id, Ziel = "bericht" };
        if (_spieler?.Vorjahr is { } v && _simulation.Wirtschaft is { } w)
            brief.Zeilen.Add(("Jahresabrechnung", $"Gewinn {Zahlenformat.MitVorzeichen(v.Gewinn)} {w.Daten.Allgemein.Waehrung}, Umsatz {Zahlenformat.Ganz(v.Umsatz)}.", v.Gewinn < 0));
        foreach (var gruppe in _jahresSammler.GroupBy(p => p.Art).OrderBy(g => Ordnung.Arten.ToList().IndexOf(g.Key)))
            foreach (var p in gruppe)
                brief.Zeilen.Add(new Briefzeile(gruppe.Key.Name, p.Text, p.Warnung, p.Kern)); // mit Kern: Geheimnis-Siegel vor der Zeile
        var vorlage = _jahresSammler[0];
        _jahresSammler.Clear();
        BriefAlsSiegel(brief, "brief:jahresbericht:" + jahr, vorlage);
    }

    private void NachtBriefAusgeben()
    {
        var thema = Ordnung.Thema("gefahr");
        var brief = new Brief { Titel = "Die Nacht", Absender = "Der Büttel", Farbe = Color.FromHtml(thema.Farbe), Thema = thema.Id };
        foreach (var p in _nachtSammler) brief.Zeilen.Add(new Briefzeile($"{p.Zeit}", p.Text, p.Warnung, p.Kern));
        brief.Fuss = _nachtSammler.Count == 1 ? "Das war alles in dieser Nacht." : $"{_nachtSammler.Count} Vorfälle in dieser Nacht.";
        var vorlage = _nachtSammler[0];
        _nachtSammler.Clear();
        BriefAlsSiegel(brief, "brief:nacht:" + _simulation.Zeit.Jahr + ":" + _nachtTag, vorlage, gefahr: true);
    }

    /// <summary>Der Knopf unten im Brief: soweit der Text das Ziel hergibt.</summary>
    private void BriefZiel(Brief b)
    {
        switch (b.Ziel)
        {
            case "betrieb":
                if (_simulation.Wirtschaft?.BetriebMitName(b.Betrieb) is { } betrieb && betrieb.Konto == _spieler)
                {
                    if (_stadt.InnenKennung is not null) _stadt.InnenansichtVerlassen(); // wie bei MeldungAnsteuern
                    BetriebAuswaehlen(betrieb, hinfahren: true);
                }
                break;
            case "familie": FamilieOeffnen(); break;
            case "rat": RatOeffnen(); break;
            case "personal":
                if (_simulation.Wirtschaft?.BetriebMitName(b.Betrieb) is { } werkstatt && werkstatt.Konto == _spieler && _stadt.InnenansichtBetreten(werkstatt))
                    InnenTafelOeffnen("personal");
                break;
            case "bericht": BerichtOeffnen(BerichtAnzeige.Reiter.Jahresrechnung); break;
        }
    }

    // ── Takt ─────────────────────────────────────────────────────────────────

    /// <summary>Jedes Bild: zweimal je Sekunde die Stillstände abgleichen und den Nacht-Brief am Morgen ausgeben.</summary>
    private void MeldungenAltern(double delta)
    {
        _meldungsUhr += delta;
        if (_meldungsUhr < 0.5 || _simulation?.Wirtschaft is not { } w || _spieler is null) return;
        _meldungsUhr = 0;
        if (_nachtSammler.Count > 0 && Tag > _nachtTag) NachtBriefAusgeben();
        var jetzt = _simulation.Zeit.VergangeneMinuten;
        foreach (var (name, (seit, grund, zahl, probe)) in _stillstaende.ToList())
        {
            var betrieb = w.BetriebMitName(name) is { } bn && bn.Konto == _spieler ? bn : null;
            var mangel = probe || Meldungsordnung.IstMangel(betrieb?.Stillstand);
            var schluessel = "still:" + name;
            var siegel = _ecke.Finden(schluessel);
            if (!mangel)
            {
                _stillstaende.Remove(name);
                if (siegel is not null)
                {
                    _ecke.Entfernen(siegel);
                    _verlauf.Insert(0, new Meldungsposten
                    {
                        Zeit = _simulation.Zeit.UhrzeitText, Jahr = _simulation.Zeit.Jahr, Text = $"{name}: Die Arbeit läuft wieder.", Original = "", Art = Ordnung.Art("Stillstand"),
                        Bezug = Betroffenheit.Eigen, Stufe = Meldestufe.Verlauf,
                    });
                }
                continue;
            }
            var aktuell = probe ? grund : betrieb!.Stillstand!;
            if (jetzt - seit < StillstandMinuten) continue;
            var posten = new Meldungsposten
            {
                Zeit = _simulation.Zeit.UhrzeitText, Jahr = _simulation.Zeit.Jahr, Text = $"{name}: {aktuell}", Original = "", Art = Ordnung.Art("Stillstand"),
                Bezug = Betroffenheit.Eigen, Stufe = Meldestufe.Siegel, Betrieb = name, Warnung = true,
            };
            if (siegel is null)
            {
                _ecke.Hinzufuegen(schluessel, Ordnung.Thema("handel"), posten, SiegelBrief);
                KlangOberflaeche.Spielen(KlangOberflaeche.Ereignis.MeldungSiegel);
                siegel = _ecke.Finden(schluessel)!;
                siegel.Erscheinen();
            }
            siegel.Posten[0] = posten;
            siegel.Anzahl = zahl;
        }
        _ecke.TippsAuffrischen();
    }

    /// <summary>
    /// Startoption <c>--meldungen=demo|brief|jahr|lang</c>: legt Siegel (und mit <c>brief</c> Briefe, mit <c>jahr</c> einen Jahresbericht, mit <c>lang</c>
    /// einen langen Jahresbericht, der das Blatt des großen Briefs streckt) mit echten Wortlauten für Klicktests an.
    /// </summary>
    private void MeldungenVorfuehren(string wahl)
    {
        if (_simulation.Wirtschaft is not { } w || _spieler is null) return;
        var haus = w.Familien.Von(_spieler);
        var name = haus?.Nachname ?? "Brendel";
        var betrieb = w.Betriebe.FirstOrDefault(b => b.Konto == _spieler)?.Name ?? "Werkstatt";
        var jahr = _simulation.Zeit.Jahr;
        var nr = w.Konten.ToList().IndexOf(_spieler);
        var minute = _simulation.Zeit.VergangeneMinuten;
        // Mit Art, Haus und Person wie aus dem Kern (Stufe 2): Siegel mit Porträt, Brief mit „Hinsehen“
        if (haus is not null)
            Protokollieren(new Meldung(Meldungsart.Krankheit, $"{haus.Oberhaupt.Vorname} {name} ist krank: Fieber – bis zum Jahresende.")
                { Haus = nr, Person = haus.Oberhaupt.Nummer, Wichtigkeit = Meldungswichtigkeit.Normal, Minute = minute });
        foreach (var text in new[]
        {
            $"Karren von {betrieb} (Holz) am Markt: Handelsauftrag erledigt.",
            $"Ratssitzung {jahr}: Antrag von {_spieler.Inhaber} – Steuer auf 12 % – ANGENOMMEN (3 dafür, 1 dagegen).",
            $"Einbruchsversuch in {betrieb} – die Diebe wurden verscheucht (der Wächter war wachsam).",
            $"Frühling {jahr}: die Erdwege sind aufgeweicht, Karren fahren dort langsamer.",
            "✗ Dafür fehlen noch 200 Gulden.",
        })
            Protokollieren(text);
        _stillstaende[betrieb] = (_simulation.Zeit.VergangeneMinuten - 3 * 60, "Es fehlt Holz – die Arbeit ruht.", 2, true);
        _meldungsUhr = 1;
        MeldungenAltern(0);
        if (wahl is "jahr" or "lang") // Jahresbericht vorführen: Posten wie am Jahreswechsel (Gericht, Rat, Steuer, Stand) sammeln und ausgeben
        {
            var posten = new List<(string Art, string Text)>
            {
                ("Rat", $"Wahl {jahr} – Marktmeister: {_spieler.Inhaber} löst Bertram Kesselflick ab (5 Stimmen gegen 3)."),
                ("Steuer", $"Ratssitzung {jahr}: Antrag von {_spieler.Inhaber} – Steuer auf 12 % – ANGENOMMEN (5 dafür, 2 dagegen)."),
                ("Gericht", $"Gerichtstag {jahr}: {_spieler.Inhaber} wird freigesprochen (Anklage: Haus Lyskirchen; 4 von 5 Richtern: unschuldig)."),
                ("Stand", $"Anna {name} legt die Meisterprüfung ab und ist nun Meisterin (Gebühr 120 Gulden)."),
            };
            if (wahl == "lang") // ein langer Brief: das Blatt streckt sich in der Höhe (Streckregel des Modells)
                posten.AddRange(new[]
                {
                    ("Rat", $"Wahl {jahr} – Stadtrichter: Haus Lyskirchen behält das Amt (6 Stimmen gegen 2)."),
                    ("Steuer", $"Jahressteuer {jahr}: Haus {name} zahlt 96 Gulden an die Stadtkasse."),
                    ("Stand", $"Haus {name} steigt zum Bürger auf (Bürgerrecht der Stadt, Gebühr 300 Gulden)."),
                });
            foreach (var (art, text) in posten)
                _jahresSammler.Add(new Meldungsposten { Zeit = _simulation.Zeit.UhrzeitText, Jahr = jahr, Text = text, Original = text, Art = Ordnung.Art(art), Bezug = Betroffenheit.Eigen, Stufe = Meldestufe.Brief });
            JahresberichtAusgeben(jahr);
        }
        if (wahl == "brief")
        {
            var kind = haus?.Mitglieder.LastOrDefault(p => p != haus.Oberhaupt) ?? haus?.Oberhaupt;
            Protokollieren(new Meldung(Meldungsart.TodFamilie, $"Trauer im Haus {name}: Großvater {name} ist mit 71 Jahren gestorben.")
                { Haus = nr, Wichtigkeit = Meldungswichtigkeit.Hoch, Minute = minute });
            Protokollieren(new Meldung(Meldungsart.Geburt, $"Freude im Haus {name}: ein gesundes Kind, {kind?.Vorname ?? "ein Sohn"}.")
                { Haus = nr, Person = kind?.Nummer, Wichtigkeit = Meldungswichtigkeit.Hoch, Minute = minute });
            if (w.Betriebe.FirstOrDefault(b => b.Konto == _spieler) is { } eigen)
                Protokollieren(new Meldung(Meldungsart.Diebstahl, $"Einbruch in {eigen.Name}: 4 Eisen gestohlen.")
                    { Haus = nr, Ort = Meldungsort.Betrieb, Ortsname = eigen.Name, Wichtigkeit = Meldungswichtigkeit.Hoch, Minute = minute });
        }
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Hilfe
    // ═════════════════════════════════════════════════════════════════════════

    private void HilfeBauen()
    {
        var (tafel, spalte) = Hauptmenue.Tafel(620);
        _hilfe = tafel;
        FensterStil.Bekleiden(tafel);
        var mitte = UeberLade.Neu(); // über der Lade wie die Fenster, nicht mehr in der Bildmitte
        GetNode<CanvasLayer>("Oberflaeche").AddChild(mitte);
        mitte.AddChild(tafel);
        Hauptmenue.Text(spalte, "Hilfe · Steuerung", 24, new Color(0.95f, 0.82f, 0.45f), zentriert: true);
        _hilfeKopf = Hauptmenue.Text(spalte, "", 13, new Color(0.75f, 0.75f, 0.75f), zentriert: true, umbruchBreite: 560);
        var raster = new GridContainer { Columns = 2 };
        raster.AddThemeConstantOverride("h_separation", 18);
        raster.AddThemeConstantOverride("v_separation", 4);
        spalte.AddChild(raster);
        foreach (var (taste, was) in new[]
        {
            ("Leertaste", "Pause / weiter"),
            ("1 – 4", "Tempo (5 – 6: Testtempo, orange)"),
            ("Mausrad", "Zoom"),
            ("Rechte Maustaste, W A S D", "Karte verschieben"),
            ("Q / E", "drehen (drinnen: Raum wechseln)"),
            ("Alt (halten)", "alle Namen zeigen"),
            ("Klick", "Gebäude auswählen – rechts erscheint seine Tafel"),
            ("Doppelklick", "hineingehen (Werkstatt, Wohnhaus, Rathaus, Dom)"),
            ("Esc", "einen Schritt zurück, zuletzt das Spielmenü"),
            ("F", "Familienbuch"),
            ("H", "Hinterzimmer"),
            ("R", "Ratskammer (im Baumodus: Umriss drehen)"),
            ("M", "Marktplatz"),
            ("B", "Bauen"),
            ("L", "Lexikon"),
            ("X", "alle Fenster schließen (Esc: das oberste)"),
            ("Titelrand ziehen", "Fenster verschieben; die Lage wird gemerkt"),
            ("Verweilen, T oder mittlere Maustaste", "Tooltip festheften; Verweise im Text öffnen weitere"),
            ("F1", "diese Hilfe"),
            ("F11", "Vollbild"),
        })
        {
            Hauptmenue.Text(raster, taste, 14, new Color(0.95f, 0.82f, 0.45f));
            Hauptmenue.Text(raster, was, 14);
        }
        Hauptmenue.Text(spalte,
            "Oben in der Mitte steht die Zeit, unten die Lade: oben die Werte eures Hauses, in der Mitte euer Porträt (ein Klick öffnet die Familie), links und rechts die Fächer. Das Fach „Betriebe“ zeigt eure Betriebe: ein Klick fährt hin und " +
            "zeigt seine Kurzübersicht, ein Doppelklick geht hinein – drinnen stellt ihr Produktion, Personal, Lager, Karren und Einrichtung ein. " +
            "Ein Klick auf das Rathaus zeigt Rat, Ämter, Statut und Gericht, ein Klick auf den Markt die Preise. Meldungen kommen als Faltbrief rechts über der Lade (ein Klick liest den Brief) " +
            "oder als Brief; alles steht in der Briefablage im Kontorbuch (Bericht). Was gemeldet wird, stellt ihr in den Einstellungen unter „Meldungen“ ein.", 13, new Color(0.85f, 0.85f, 0.85f), umbruchBreite: 560);
        var zu = Hauptmenue.Knopf(spalte, "Schließen", HilfeSchliessen);
        zu.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        tafel.Hide();
    }

    private void HilfeOeffnen()
    {
        _hilfeKopf.Text = $"1 Spieljahr = {_simulation.Takt.RundenDauerSekunden / 60:0} Min. · {_simulation.Einstellungen.SiegbedingungText} · Schwierigkeit {_simulation.Einstellungen.Schwierigkeit}";
        if (_einstellungen.Tafel.Visible) EinstellungenSchliessen();
        if (_spielmenue.Visible) SpielmenueSchliessen(); // die Pause wie vor dem Menü
        _hilfe.Show();
    }

    private void HilfeSchliessen()
    {
        _hilfe.Hide();
        Fenster.HilfeGesehen = true;
    }
}
