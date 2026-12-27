using System.Reflection;
using System.Text.Json.Nodes;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Entwickler;
using Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Der Befehlswürfel des Dauertests: baut zu jeder Befehlsart einen zufälligen Befehl. Die Arten findet er selbst (jede nicht abstrakte Klasse,
/// die von <see cref="Befehl"/> erbt) – ein neuer Befehl ist also ohne weitere Arbeit dabei. Jedes Feld bekommt nach seinem Namen und Typ
/// entweder einen Wert, der gerade passen könnte (eigener Betrieb, Karrennummer, Kandidat, Stelle an der Front …), oder Unfug: falsche
/// Nummern, negative und riesige Mengen, NaN, leere und sehr lange Namen, Namen und Nummern, die es nicht mehr gibt.
/// Der Zufall kommt aus <see cref="Random"/> mit eigener Startzahl und hat mit der <see cref="Zufallsquelle"/> des Kerns nichts zu tun.
/// </summary>
sealed class Befehlswuerfel
{
    /// <summary>Alle Befehlsarten des Kerns in fester Reihenfolge.</summary>
    public static readonly IReadOnlyList<Type> Arten = typeof(Befehl).Assembly.GetTypes()
        .Where(t => !t.IsAbstract && typeof(Befehl).IsAssignableFrom(t)).OrderBy(t => t.Name, StringComparer.Ordinal).ToList();

    /// <summary>Wie oft eine Art gewürfelt wird (Standard 1): Karren, Schiffe und Kassen brauchen Folgen, Tod und Verkauf sollen die Partie nicht leeren.</summary>
    static double Gewicht(Type art) => art.Name switch
    {
        nameof(BetriebVerkaufen) or nameof(SchiffVerkaufen) or nameof(KarrenVerkaufen) => 0.4,
        nameof(EntwicklerTod) => 0.25, // auch damit große Häuser leer stehen
        nameof(EntwicklerDiebeshaus) => 0, // öffnet bewusst einen Betrieb ohne Platz auf der Karte; das Laden gibt ihm einen – geladen und ungeladen laufen auseinander (bekannt, nur für Entwickler)
        nameof(EntwicklerGulden) or nameof(EntwicklerAktionspunkte) => 2.5,
        nameof(EntwicklerStand) or nameof(EntwicklerWare) => 1.5,
        nameof(WerkstattBauen) or nameof(WohnhausBauen) or nameof(LiegenschaftErwerben) or nameof(SchiffKaufen) => 1.5,
        nameof(EntscheidungTreffen) or nameof(WahlStimme) or nameof(SchiffsauftragErteilen) or nameof(PersonalSetzen) => 2,
        _ when typeof(Startbefehl).IsAssignableFrom(art) => 0.3, // gelten nur vor dem ersten Tick (Anstehend), sonst nur die Ablehnung prüfen
        _ when typeof(KarrenFahrbefehl).IsAssignableFrom(art) => 3,
        _ => 1,
    };

    readonly Random _z;
    readonly List<(Type Art, double Bis)> _arten = new();
    readonly IReadOnlyDictionary<string, IReadOnlyList<string>> _namen;
    // Gedächtnis: was es einmal gab – daraus kommen die „Ziele, die es nicht mehr gibt“
    readonly List<string> _alteNamen = new();
    readonly HashSet<string> _bekannt = new(StringComparer.Ordinal);

    // Zusammenhang des Befehls, der gerade entsteht
    Stadtwirtschaft _w = null!;
    Konto _k = null!;
    Type _art = null!;
    Betrieb? _betrieb;
    Karren? _karren;
    string? _amt;
    FerneStadt? _stadt;
    double _unfug; // Wahrscheinlichkeit je Feld
    readonly List<string> _unfugFelder = new();

    public Befehlswuerfel(int startzahl, bool entwickler)
    {
        _z = new Random(startzahl);
        double summe = 0;
        foreach (var art in Arten)
        {
            var g = Gewicht(art);
            if (typeof(EntwicklerBefehl).IsAssignableFrom(art) && !entwickler) g = 0.05; // gesperrt: nur gelegentlich prüfen, dass die Sperre hält
            _arten.Add((art, summe += g));
        }
        _namen = DatenNamen.Value;
    }

    /// <summary>Kennungen aus wirtschaft.json, nach Feldname (die Datei ist der Bestand, aus dem auch die Oberfläche wählt).</summary>
    static readonly Lazy<IReadOnlyDictionary<string, IReadOnlyList<string>>> DatenNamen = new(() =>
    {
        var d = JsonNode.Parse(Testdaten.WirtschaftJson)!;
        IReadOnlyList<string> Schluessel(JsonNode? n) => n is JsonObject o ? o.Select(x => x.Key).ToList() : Array.Empty<string>();
        IReadOnlyList<string> Felder(JsonNode? n, params string[] felder)
        {
            var l = new List<string>();
            void Gehen(JsonNode? k)
            {
                if (k is JsonObject o)
                    foreach (var (name, wert) in o)
                        if (felder.Contains(name) && wert is JsonValue v && v.TryGetValue<string>(out var t)) l.Add(t);
                        else Gehen(wert);
                else if (k is JsonArray a)
                    foreach (var e in a) Gehen(e);
            }
            Gehen(n);
            return l.Distinct().ToList();
        }
        var namen = new Dictionary<string, IReadOnlyList<string>>
        {
            ["Ware"] = Schluessel(d["waren"]), ["Arbeitskraft"] = Schluessel(d["arbeitskraefte"]), ["Beruf"] = Schluessel(d["berufe"]),
            ["Karrentyp"] = Schluessel(d["logistik"]!["karren"]).Append("Ochsenkarren").Append("Kriegskarren").ToList(), // alte Kennungen gelten weiter
            ["Eskorte"] = Schluessel(d["logistik"]!["eskorten"]),
            ["Schiffstyp"] = Schluessel(d["schiffshandel"]!["schiffe"]).Append("").ToList(), ["Stadt"] = Felder(d["schiffshandel"]!["staedte"], "name").Concat(Schluessel(d["schiffshandel"]!["staedte"])).ToList(),
            ["Einrichtung"] = Felder(d["werkstatt"]!["einrichtung"], "kennung"),
            ["Wohneinrichtung"] = Felder(d["wohnen"]!["einrichtung"], "kennung"), ["Raum"] = Felder(d["wohnen"]!["raeume"], "kennung").Concat(new[] { "Hinterzimmer", "Hauskapelle" }).ToList(),
            ["Eigenschaft"] = Felder(d["werkstatt"]!["befoerderung"], "kennung").Concat(Felder(d["personal"], "kennung")).ToList(),
            ["Bauvorhaben"] = Felder(d["politik"]!["bauvorhaben"], "kennung"), ["Amt"] = Felder(d["politik"]!["aemter"], "name"),
            ["Aktivitaet"] = Schluessel(d["meinungen"]!["aktivitaeten"]).Concat(Felder(d["meinungen"]!["aktivitaeten"], "kennung", "art")).ToList(),
            ["Weg"] = Schluessel(d["dynastie"]!["talente"]!["ausbildungen"]).Concat(Felder(d["dynastie"]!["talente"], "name")).ToList(),
            ["Knoten"] = d["lebensweise"]!["pfade"]!.AsObject().SelectMany(p => Schluessel(p.Value!["knoten"])).ToList(), ["Zug"] = Schluessel(d["charakterzuege"]!["zuege"]),
            ["Krankheit"] = Schluessel(d["gesundheit"]!["krankheiten"]).Append("Pest").ToList(), ["Dolch"] = Schluessel(d["parfum"]!["gift"]!["dolche"]),
        };
        foreach (var beruf in Schluessel(d["werkstatt"]!["einrichtung"])) namen["Einrichtung " + beruf] = Felder(d["werkstatt"]!["einrichtung"]![beruf], "kennung");
        return namen;
    });

    /// <summary>Für den Test der Vorlage: Welche Bestände leer blieben (dann träfe ein Feld nie etwas Gültiges).</summary>
    public static IEnumerable<string> LeereBestaende => DatenNamen.Value.Where(x => x.Value.Count == 0).Select(x => x.Key);

    bool Chance(double p) => _z.NextDouble() < p;
    T Eins<T>(IReadOnlyList<T> l) => l[_z.Next(l.Count)];

    /// <summary>Ein Haus als Absender: meist der Mensch, sonst irgendeins (im Mehrspieler schickt jedes Haus Befehle) – meist eins, das noch im Spiel ist.</summary>
    public int Absender(Stadtwirtschaft w, int spieler)
    {
        // Das Allerseltenste kann meist nur ein einziges Haus: Dann ist es öfter dran
        if (Chance(0.1) && Enumerable.Range(0, w.Konten.Count).Where(i => Seltenste(w, w.Konten[i]).Count > 0).ToList() is { Count: > 0 } wer) return Eins(wer);
        if (w.Konten[spieler].IstAktiv && Chance(0.7)) return spieler;
        var aktiv = Enumerable.Range(0, w.Konten.Count).Where(i => w.Konten[i].IstAktiv).ToList();
        return aktiv.Count > 0 && Chance(0.95) ? Eins(aktiv) : _z.Next(w.Konten.Count);
    }

    /// <summary>Ein zufälliger Befehl; <paramref name="unfug"/> nennt die Felder, die absichtlich Unfug tragen.</summary>
    public Befehl Neu(Stadtwirtschaft w, Konto k, out IReadOnlyList<string> unfug)
    {
        (_w, _k, _betrieb, _karren) = (w, k, null, null);
        Merken();
        _unfugFelder.Clear();
        var wurf = _z.NextDouble() * _arten[^1].Bis;
        _art = _arten.First(a => wurf < a.Bis).Art;
        _art = Anstehend() ?? _art;
        if (Seltenste(w, k) is { Count: > 0 } einzig && Chance(0.3)) { unfug = Array.Empty<string>(); return Eins(einzig); }
        if (Chance(0.12) && Gelegenheiten() is { Count: > 0 } selten) { unfug = Array.Empty<string>(); return Eins(selten); }
        _unfug = _z.NextDouble() switch { < 0.62 => 0, < 0.9 => 0.3, _ => 1 };
        if (typeof(BauBefehl).IsAssignableFrom(_art) && _unfug == 0 && Bauort() is { } bau) { unfug = Array.Empty<string>(); return bau; }
        var ctor = _art.GetConstructors().OrderByDescending(c => c.GetParameters().Length).First();
        var befehl = (Befehl)ctor.Invoke(ctor.GetParameters().Select(Wert).ToArray());
        if (befehl is BauBefehl b && Chance(0.5)) befehl = b with { Front = new Frontstelle(Name("Parzelle", Parzellen()), Kommazahl("Von")) };
        unfug = _unfugFelder.Where(f => !UnfugErlaubt(befehl, f)).ToList();
        return befehl;
    }

    /// <summary>Felder, die der Kern absichtlich nicht liest oder begrenzt – dort ist angenommener Unfug kein Fund.</summary>
    static bool UnfugErlaubt(Befehl befehl, string feld) => (befehl, feld) switch
    {
        (EntwicklerBefehl, _) => true, // gehen an den Regeln vorbei
        (SchiffKaufen, _) => true, // "" = der erste Hafen bzw. Typ; etwas anderes lehnt KaufVerboten ab
        (Werben, "Betrag") => true, // zahlt höchstens, was im Jahr noch wirkt (kern.md, „Keine Zahl“, 22.12.2026)
        (WegAusbauen or WegPflasterBeantragen, "Von" or "Bis") => true, // auf die Länge des Wegs begrenzt (Wegebau); NaN lehnt er ab
        (Aktivitaet, "Betrag") => true, // zählt nur beim Geschenk, das ihn prüft
        (GeheimnisNutzen, "Betrag") => true, // zählt nur beim Erpressen um Gulden
        (Beauftragen { Art: not (Reichsgilde.Core.Gauner.Gaunerstueck.Diebstahl or Reichsgilde.Core.Gauner.Gaunerstueck.Sabotage) }, "Betrieb") => true, // gilt dem ganzen Haus
        (KarrenLosschicken { Kennungen: not null } or KarrenZurueck { Kennungen: not null }, "Karren") => true, // dann zählen nur die Kennungen
        (KarrenVerkaufen { Kennung: not null } or KarrenBeladen { Kennung: not null } or KarrenAbladen { Kennung: not null } or KarrenHandeln { Kennung: not null }, "Karren") => true,
        (EskorteWaehlen { Kennung: not null } or NachtfahrtErlauben { Kennung: not null } or Handelsauftrag { Kennung: not null } or HandelsauftragVerwerfen { Kennung: not null }, "Karren") => true,
        (BauBefehl { Front: not null }, "X" or "Z" or "Drehung") => true, // dann zählt nur die Front (BauBefehl.Front)
        _ => false,
    };

    void Merken()
    {
        void Neu(string n) { if (_bekannt.Add(n)) _alteNamen.Add(n); }
        foreach (var b in _w.Betriebe) Neu(b.Name);
        foreach (var s in _w.Schiffahrt.Schiffe) Neu(s.Name);
        foreach (var l in _w.FreieLiegenschaften) Neu(l.Name);
    }

    static readonly Type[] Stimmen = { typeof(WahlStimme), typeof(StatutStimme), typeof(StadtglaubeStimme), typeof(RatsantragStimme), typeof(PflasterStimme), typeof(DomStimme) };

    static readonly Type[] Ratsbefehle =
    {
        typeof(BauvorhabenBeantragen), typeof(SteuersatzBeantragen), typeof(FestBeantragen), typeof(StatutBeantragen), typeof(StadtglaubeBeantragen), typeof(WegPflasterBeantragen),
        typeof(StreifeVerlegen), typeof(StrafmassSetzen), typeof(GefangenenFreilassen), typeof(AmtBewerben),
    };
    static readonly Type[] Schiffsbefehle =
    {
        typeof(SchiffsauftragErteilen), typeof(SchiffsauftragErteilen), typeof(SchiffsauftragErteilen), typeof(SchiffsauftragBeenden), typeof(SchiffGeleitWaehlen), typeof(SchiffVerkaufen), typeof(SchiffKaufen),
    };

    /// <summary>Was gerade ansteht: In der Stimmrunde wird gestimmt, Briefe werden beantwortet, offene Startplätze gewählt – sonst null (irgendeine Art).</summary>
    /// <summary>Buße in einem fremden Verfahren setzen (nur der Stadtrichter) und ein leeres, größeres Haus kaufen – was davon dieses Haus gerade kann.</summary>
    static List<Befehl> Seltenste(Stadtwirtschaft w, Konto k)
    {
        var l = new List<Befehl>();
        if (!k.IstAktiv) return l;
        if (w.Justiz.IstAktiv && w.Befugnisse.IstAktiv)
            l.AddRange(w.Justiz.Verfahren.SelectMany(v => new[] { -5, 5 }.Where(p => w.Befugnisse.StrafmassVerboten(k, v.Anklaeger, v.Beklagter, p) is null)
                .Select(p => new StrafmassSetzen(v.Anklaeger.Inhaber, v.Beklagter.Inhaber, p))));
        if (w.Bauen.IstAktiv)
            l.AddRange(w.Wohnen.Leerstand.Where(x => w.Bauen.LeerstandKaufVerboten(k, x) is null).Select(x => new LeerstandKaufen(x.Inhaber)));
        return l;
    }

    /// <summary>
    /// Befehle, die nur in einer seltenen Lage gehen und sonst fast nie träfen (Ausbau, Entführung, Leerstand, Befugnisse der Ämter …): Ist die Lage gerade
    /// da, kommt aus jeder Gruppe ein passender. Gefragt werden dieselben Abfragen wie in der Oberfläche; der Kern prüft trotzdem noch einmal.
    /// </summary>
    List<Befehl> Gelegenheiten()
    {
        var l = new List<Befehl>();
        if (!_k.IstAktiv) return l;
        void Eine(IEnumerable<Befehl> moeglich) { if (moeglich.ToList() is { Count: > 0 } m) l.Add(Eins(m)); }
        double Summe() => Eins(new[] { 50.0, 250, 2_000 });
        var andere = _w.Konten.Where(k => k != _k && k.IstAktiv).ToList();
        var eigene = _w.Betriebe.Where(b => b.Konto == _k).ToList();
        var ausbau = eigene.Where(b => _w.AusbauVerboten(_k, b) is null).Select(b => (Befehl)new BetriebAusbauen(b.Name)).ToList();
        Eine(ausbau);
        Eine(ausbau); // doppelt so oft
        var pruefungen = _k.Berufe.OrderBy(x => x, StringComparer.Ordinal).Where(x => _w.MeisterpruefungVerboten(_k, x) is null).Select(x => (Befehl)new MeisterpruefungAblegen(x)).ToList();
        Eine(pruefungen); // der Weg zum Ausbau
        Eine(pruefungen);
        Eine(eigene.SelectMany(b => b.Arbeiter.SelectMany(a => (a.EigenschaftWahl ?? Array.Empty<string>()).Select(e => new EigenschaftWaehlen(b.Name, a.Nummer, e)))));
        Eine(eigene.SelectMany(b => b.Arbeiter.Where(a => _w.Personal.BefoerdernVerboten(b, a.Nummer) is null).Select(a => new ArbeiterBefoerdern(b.Name, a.Nummer))));
        if (_w.Bauen.IstAktiv)
        {
            Eine(_w.Wohnen.Leerstand.Where(x => _w.Bauen.LeerstandAbrissVerboten(_k, x) is null).Select(x => new LeerstandAbreissen(x.Inhaber)));
        }
        if (_w.Diebe.IstAktiv && _w.Diebe.Versteck(_k) is { } versteck)
        {
            if (_w.Diebe.Verboten(_k, Reichsgilde.Core.Gauner.Diebesstueck.Entfuehrung) is null)
                Eine(andere.SelectMany(z => _w.Diebe.Entfuehrbar(z).Select(p => new Entfuehren(z.Inhaber, p.Nummer, Summe()))));
            if (versteck.Stufe >= _w.Diebe.Daten.Schutzgeld.AbStufe) Eine(andere.Select(z => new SchutzgeldFordern(z.Inhaber, Summe())));
        }
        if (_w.Justiz.IstAktiv)
        {
            if (_w.Gauner.IstAktiv)
                Eine(andere.Where(z => _w.Justiz.Beweise(_k, z).Count() >= _w.Gauner.Daten.ErpressungMindestBeweise && _w.Gauner.ForderungAn(z, _k) is null
                    && _w.Justiz.VerfahrenGegen(_k, z) is null).Select(z => new Erpressen(z.Inhaber, Summe())));
            if (_w.Kirchenwesen.IstAktiv)
                Eine(andere.Where(z => _w.Kirchenwesen.Beichtwissen(_k, z).Any() || _w.Geheimnisse.IstAktiv && _w.Geheimnisse.Beichtwissen(_k, z).Any())
                    .Select(z => new BeichtgeheimnisBrechen(z.Inhaber)));
            Eine(andere.Where(z => _w.Justiz.Beweise(_k, z).Any() && _w.Justiz.VerfahrenGegen(_k, z) is null).Select(z => new Anklagen(z.Inhaber))); // auch damit der Stadtrichter etwas zu richten hat
            if (_w.Befugnisse.IstAktiv)
            {
                Eine(_w.Konten.Where(z => _w.Befugnisse.FreilassenVerboten(_k, z) is null).Select(z => new GefangenenFreilassen(z.Inhaber)));
            }
        }
        if (_w.Befugnisse.IstAktiv && _w.Befugnisse.StreifeVerboten(_k) is null)
            Eine(Enum.GetValues<Reichsgilde.Core.Politik.Stadtviertel>().Select(v => new StreifeVerlegen(v)));
        if (_w.Rat.IstAktiv && _w.Rat.StimmeVerboten(_k) is null) Eine(new[] { new StatutStimme(true), new StatutStimme(false), new StatutStimme(null) });
        Eine(Enum.GetValues<Reichsgilde.Core.Politik.Antragsart>().Where(a => _w.Ratsantraege.StimmeVerboten(_k, a) is null).Select(a => new RatsantragStimme(a, Chance(0.5))));
        if (_w.Wegebau.StimmeVerboten(_k) is null) Eine(new[] { new PflasterStimme(true), new PflasterStimme(false), new PflasterStimme(null) });
        if (_w.Familien.IstAktiv && _w.Familien.Von(_k) is { } f)
        {
            if (_w.Gesundheit.IstAktiv && _w.Gesundheit.Apotheke(_k) > 0)
                Eine(f.Lebende.Where(p => p.Krankheit is { } krank && (krank.IstPest ? !krank.Schnaps : krank.Schnapsheilbar)).Select(p => new SchnapsGeben(p.Nummer)));
            Eine(f.Lebende.SelectMany(p => _namen["Knoten"].Where(n => _w.Familien.KnotenVerboten(_k, p, n) is null).Select(n => new KnotenWaehlen(p.Nummer, n))));
        }
        return l;
    }

    Type? Anstehend()
    {
        if (_w.StartreihenfolgeOffen && Chance(0.7)) // würfeln und reihum setzen – vorher läuft keine Zeit
        {
            var s = _w.Startreihenfolge!;
            return Chance(0.05) ? typeof(StartplatzVerfallen) : s.WirdGesetzt ? typeof(RivalSetzen) : s.AmZug == _k ? _w.Bauen.StartwahlVon(_k)!.Vorlage.GetType() : typeof(StartWerfen);
        }
        if (_w.Bauen.StartwahlVon(_k) is { } wahl && Chance(0.3)) return wahl.Vorlage.GetType();
        if (_w.Rat.StimmrundeLaeuft && Chance(0.5)) return Eins(Stimmen);
        if (_w.Rat.IstAktiv && _k.IstAktiv)
        {
            if (_w.Rat.AmtVon(_k) is null) { if (_k.Stand > 1 && Chance(0.06)) return typeof(AmtBewerben); }
            else if (Chance(0.12)) return Eins(Ratsbefehle);
        }
        if (_w.Schiffahrt.IstAktiv && Chance(0.05)) return _w.Schiffahrt.SchiffeVon(_k).Any() ? Eins(Schiffsbefehle) : typeof(SchiffKaufen);
        if (Chance(0.04)) return Eins(new[] { typeof(MeisterpruefungAblegen), typeof(BetriebAusbauen), typeof(ArbeiterBefoerdern), typeof(EigenschaftWaehlen), typeof(SchutzgeldFordern), typeof(Entfuehren) });
        if (_w.Entscheidungen.OffenFuer(_k).Count > 0 && Chance(0.08)) return typeof(EntscheidungTreffen);
        if (_w.Diebe.IstAktiv && _w.Diebe.Briefe.Any(b => b.Opfer == _k) && Chance(0.05)) return typeof(DiebesforderungBeantworten);
        if (_w.Gauner.IstAktiv && _w.Gauner.Forderungen.Any(b => b.Opfer == _k) && Chance(0.05)) return typeof(ErpressungBeantworten);
        if (_w.Betriebe.Any(b => b.Konto == _k && b.Karren.Any(c => !_w.FaehrtAutomatisch(c) && !c.Unterwegs)) && Chance(0.12))
            return Eins(new[] { typeof(KarrenBeladen), typeof(KarrenLosschicken), typeof(KarrenHandeln), typeof(KarrenAbladen), typeof(KarrenZurueck) });
        return null;
    }

    /// <summary>Kommt dieser Betrieb für die Befehlsart gerade in Frage? (Nur ein Wink für den Würfel – geprüft wird im Kern.)</summary>
    bool Passt(Betrieb b)
    {
        if (_art == typeof(KarrenHandeln)) return b.Karren.Any(c => c.Zustand == KarrenZustand.AmMarkt);
        if (_art == typeof(KarrenBeladen)) return b.Karren.Any(c => !c.Unterwegs && c.StandortVon(_w)?.Lager.Count > 0);
        if (_art == typeof(KarrenAbladen)) return b.Karren.Any(c => !c.Unterwegs && c.Ladung.Count > 0);
        if (typeof(KarrenFahrbefehl).IsAssignableFrom(_art) || _art == typeof(KarrenVerkaufen)) return b.Karren.Any(c => !c.Unterwegs);
        if (_art == typeof(KasseEinlegen) || _art == typeof(KasseAbheben) || _art == typeof(ZinsSetzen)) return _w.Bank.IstAktiv && _w.Bank.IstBankbetrieb(b);
        if (_art == typeof(BardeEinladen) || _art == typeof(WuerfeltischAufstellen)) return b.IstSchaenke;
        if (_art == typeof(FoerderungAufteilen)) return b.Rohstoffe.Count > 1;
        if (_art == typeof(BetriebAusbauen)) return _w.AusbauVerboten(_k, b) is null;
        if (_art == typeof(ArbeiterEinstellen)) return b.Belegt < b.Plaetze;
        if (_art == typeof(EigenschaftWaehlen)) return b.Arbeiter.Any(a => a.EigenschaftWahl is not null);
        if (_art == typeof(ArbeiterBefoerdern)) return b.Arbeiter.Any(a => _w.Personal.BefoerdernVerboten(b, a.Nummer) is null);
        return true;
    }

    /// <summary>Ein Baubefehl an einer Stelle, die der Kern selbst vorschlägt – oder null (dann ein gewürfelter Ort).</summary>
    BauBefehl? Bauort()
    {
        BauBefehl vorlage = _w.Bauen.StartwahlVon(_k) is { } wahl && Chance(0.9) ? wahl.Vorlage
            : _art == typeof(WohnhausBauen) ? new WohnhausBauen(_k.WohnhausStufe + _z.Next(2), 0, 0, 0)
            : new WerkstattBauen(Eins(_w.Daten.Betriebsarten.Where(x => x.Value.Stufe == 1 && x.Value.InDerStadt && (_k.Beherrscht(x.Value.Beruf) || Chance(0.1)))
                .Select(x => x.Key).DefaultIfEmpty(Betriebsart.Giesserei).ToList()), 0, 0, 0);
        var orte = _w.Bauen.Bauorte(_k, vorlage);
        return orte.Count == 0 ? null : Eins(orte);
    }

    IReadOnlyList<string> Parzellen() => _w.Bauen.ZeilenFronten is { } f && f.Abschnitte.Count > 0
        ? Eins(f.Abschnitte).Parzellen.Select(p => p.Kennung).ToList() : Array.Empty<string>();

    object? Wert(ParameterInfo p)
    {
        var typ = Nullable.GetUnderlyingType(p.ParameterType) ?? p.ParameterType;
        var darfFehlen = typ != p.ParameterType || new NullabilityInfoContext().Create(p).WriteState == NullabilityState.Nullable;
        if (darfFehlen && Chance(0.3)) return null;
        var name = p.Name!;
        if (typ == typeof(bool)) return Chance(0.5);
        if (typ == typeof(string)) return Name(name, null);
        if (typ == typeof(int)) return Ganzzahl(name);
        if (typ == typeof(double)) return Kommazahl(name);
        if (typ.IsEnum)
        {
            if (Chance(_unfug * 0.6)) { _unfugFelder.Add(name); return Enum.ToObject(typ, Eins(new[] { -1, 99, int.MaxValue })); }
            return Enum.GetValues(typ).GetValue(_z.Next(Enum.GetValues(typ).Length));
        }
        if (typ == typeof(IReadOnlyList<int>)) return Enumerable.Range(0, Chance(_unfug * 0.3) ? _z.Next(4) : 1).Select(_ => Ganzzahl(name == "Kennungen" ? "Kennung" : "Karren")).ToList();
        if (typ == typeof(IReadOnlyDictionary<string, int>)) return Mengen(name);
        throw new NotSupportedException($"Der Dauertest kennt den Feldtyp {typ.Name} noch nicht ({_art.Name}.{name}) – in Befehlswuerfel.Wert ergänzen.");
    }

    // ── Texte ───────────────────────────────────────────────────────────────

    static readonly string Lang = string.Concat(Enumerable.Repeat("Überlänge ", 400));

    string Name(string feld, IReadOnlyList<string>? bestand)
    {
        if (Chance(_unfug))
        {
            var sorte = _z.Next(11);
            if (sorte == 10 && _alteNamen.Count > 0) return Alt(); // kein Unfug: Eine verkaufte Werkstatt lässt sich zurückkaufen
            _unfugFelder.Add(feld);
            return sorte switch
            {
                0 => "", 1 => " ", 2 => Lang, 3 => "Haus Gibtsnicht", 4 => "R:", 5 => "R:Niemand Unbekannt", 6 => "P-1", 7 => "P99999999999999",
                8 => "\"};{\\n\u0000\t", 9 => "名前 🐂", _ => "nie dagewesen",
            };
        }
        bestand ??= Bestand(feld);
        if (bestand.Count == 0) { _unfugFelder.Add(feld); return "nichts da"; }
        var wahl = Eins(bestand);
        if (feld == "Amt") _amt = wahl;
        if (feld == "Betrieb" && typeof(BetriebsBefehl).IsAssignableFrom(_art)) _betrieb = _w.Betriebe.FirstOrDefault(b => b.Name == wahl);
        return wahl;
    }

    /// <summary>Ein Name, den es einmal gab – bevorzugt einer, den es nicht mehr gibt.</summary>
    string Alt()
    {
        var weg = _alteNamen.Where(n => _w.Betriebe.All(b => b.Name != n) && _w.Schiffahrt.Schiff(n) is null).ToList();
        return Eins(weg.Count > 0 ? weg : _alteNamen);
    }

    IReadOnlyList<string> Haeuser() => _w.Konten.Where(k => k != _k || Chance(0.1)).Select(k => k.Inhaber).ToList();
    IReadOnlyList<string> Betriebe(bool eigene)
    {
        var alle = _w.Betriebe.Where(b => b.Konto == _k == eigene).ToList();
        var passend = eigene && typeof(BetriebsBefehl).IsAssignableFrom(_art) && Chance(0.85) ? alle.Where(Passt).ToList() : alle;
        return (passend.Count > 0 ? passend : alle).Select(b => b.Name).ToList();
    }
    IReadOnlyList<string> Ratsherren() => _w.Rat.Ratsherren.Select(r => r.Name).ToList();
    IReadOnlyList<string> Charaktere() => _w.Rat.Ratsherren.Select(r => r.Kennung).Concat(_w.Konten.Select(_w.Familien.Von).OfType<Familie>().SelectMany(f => f.Lebende)
        .Select(p => p.Kennung)).Concat(_w.Familien.Kandidaten.Select(k => k.Person.Kennung)).ToList();

    IReadOnlyList<string> Bestand(string feld)
    {
        switch (feld)
        {
            case "Betrieb" when _art == typeof(Einbrechen) || _art == typeof(Beauftragen): return Betriebe(eigene: false);
            case "Betrieb" when typeof(EntwicklerBefehl).IsAssignableFrom(_art): return _w.Betriebe.Select(b => b.Name).ToList();
            case "Betrieb": return Chance(0.95) ? Betriebe(eigene: true) : Betriebe(eigene: false);
            case "ZielBetrieb": return Betriebe(eigene: true);
            case "Ware" when _betrieb is { } b && Chance(0.8):
                return _art == typeof(WareZurueckhalten) ? b.Lager.Keys.DefaultIfEmpty(Eins(_namen["Ware"])).ToList() : b.Artdaten.Produkte.DefaultIfEmpty(Eins(_namen["Ware"])).ToList();
            case "Haus" when _art == typeof(LeerstandKaufen) || _art == typeof(LeerstandAbreissen):
                return _w.Wohnen.Leerstand.OrderBy(x => (_art == typeof(LeerstandKaufen) ? _w.Bauen.LeerstandKaufVerboten(_k, x) : _w.Bauen.LeerstandAbrissVerboten(_k, x)) is null ? 0 : 1)
                    .Take(Chance(0.8) ? 1 : 99).Select(k => k.Inhaber).DefaultIfEmpty(Eins(Haeuser())).ToList();
            case "Haus" when (_art == typeof(Anklagen) || _art == typeof(Erpressen)) && _w.Konten.Any(k => k != _k && _w.Justiz.Beweise(_k, k).Any()):
                return _w.Konten.Where(k => k != _k && _w.Justiz.Beweise(_k, k).Any()).Select(k => k.Inhaber).ToList();
            case "Haus" when (_art == typeof(SpitzelAnsetzen) || _art == typeof(BeichtgeheimnisBrechen)) && Chance(0.4): return _w.Rat.Ratsherren.Select(r => r.Kennung).ToList();
            case "Geldleiher" when _w.Bank.Geldleiher.Any(): return _w.Bank.Geldleiher.Select(k => k.Inhaber).ToList();
            case "Von" when _art == typeof(EntwicklerMeinung): return Charaktere();
            case "Beruf" when _art == typeof(MeisterpruefungAblegen) && _k.Berufe.Count > 0 && Chance(0.9): return _k.Berufe.OrderBy(x => x, StringComparer.Ordinal).ToList();
            case "Haus" when _art == typeof(GefangenenFreilassen) && _w.Justiz.IstAktiv && _w.Konten.Any(_w.Justiz.ImKerker): return _w.Konten.Where(_w.Justiz.ImKerker).Select(k => k.Inhaber).ToList();
            case "Anklaeger" when _w.Justiz.Verfahren.Count > 0: return _w.Justiz.Verfahren.Select(v => v.Anklaeger.Inhaber).ToList();
            case "Beklagter" when _w.Justiz.Verfahren.Count > 0: return _w.Justiz.Verfahren.Select(v => v.Beklagter.Inhaber).ToList();
            case "Kandidat" when _art == typeof(WahlStimme) && _w.Rat.Aemter.FirstOrDefault(a => a.Name == _amt) is { } amt: return _w.Rat.Kandidaten(amt).Select(k => k.Name).ToList();
            case "Haus" or "Geldleiher" or "Dieb" or "Erpresser" or "Beklagter" or "Von": return Haeuser();
            case "Anklaeger": return _w.Konten.Select(k => k.Inhaber).ToList();
            case "Inhaber": return Charaktere();
            case "Name": return _w.FreieLiegenschaften.Select(l => l.Name).ToList();
            case "Amt" when _art == typeof(AmtBewerben) && Chance(0.9): return _w.Rat.WaehlbareAemter(_k).Select(a => a.Name).DefaultIfEmpty(Eins(_namen["Amt"])).ToList();
            case "Amt": return _namen["Amt"];
            case "Ratsherr": return Ratsherren();
            case "Kandidat" when _art == typeof(DomStimme): return _w.Domamt.Kandidaten().Select(k => k.Name).ToList();
            case "Kandidat": return _w.Rat.Aemter.SelectMany(a => _w.Rat.Kandidaten(a)).Select(k => k.Name).ToList();
            case "Mit": return Charaktere();
            case "Art": return _namen["Aktivitaet"];
            case "Kirche": return _w.Kirchenwesen.IstAktiv ? _w.Kirchenwesen.Kirchen.Select(b => b.Name).ToList() : Array.Empty<string>();
            case "Typ": return _namen[_art == typeof(SchiffKaufen) ? "Schiffstyp" : "Karrentyp"];
            case "Eskorte" or "Geleit": return _namen["Eskorte"];
            case "Hafen": return _w.Schiffahrt.Haefen.Select(h => h.Kennung).Append("").ToList();
            case "Schiff": return _w.Schiffahrt.SchiffeVon(_k).Select(s => s.Name).DefaultIfEmpty("Kein Schiff").ToList();
            case "Ziel":
                _stadt = _w.Schiffahrt.Staedte.Count > 0 && Chance(0.9) ? Eins(_w.Schiffahrt.Staedte) : null;
                return _stadt is null ? _namen["Stadt"] : new[] { _stadt.Name };
            case "Kennung" when _art == typeof(EinrichtungKaufen):
                return _betrieb is { } e && Chance(0.8) && _namen.TryGetValue("Einrichtung " + e.Artdaten.Beruf, out var stuecke) ? stuecke : _namen["Einrichtung"];
            case "Kennung": return _namen[_art == typeof(BauvorhabenBeantragen) ? "Bauvorhaben" : "Wohneinrichtung"];
            case "Raum" when Chance(0.7): return _w.Wohnen.WaehlbareRaeume(_k).DefaultIfEmpty(Eins(_namen["Raum"])).ToList();
            case "Eigenschaft" when _betrieb is { } b && b.Arbeiter.SelectMany(a => a.EigenschaftWahl ?? Array.Empty<string>()).Any(): return b.Arbeiter.SelectMany(a => a.EigenschaftWahl ?? Array.Empty<string>()).ToList();
            case "Gebaeude": return _w.Konten.Select(k => k.Inhaber).Concat(_w.Betriebe.Select(b => b.Name)).ToList();
            default: return _namen.TryGetValue(feld, out var l) ? l : throw new NotSupportedException($"Der Dauertest kennt das Textfeld {_art.Name}.{feld} noch nicht – in Befehlswuerfel.Bestand ergänzen.");
        }
    }

    // ── Zahlen ──────────────────────────────────────────────────────────────

    static readonly int[] UnfugGanz = { -1, 0, int.MinValue, int.MaxValue, 999_999, -1000, 1_000_000_000 };
    static readonly double[] UnfugKomma = { double.NaN, double.PositiveInfinity, double.NegativeInfinity, -1, 0, -1e18, 1e18, double.MaxValue, 1e-300 };

    int Ganzzahl(string feld)
    {
        if (Chance(_unfug))
        {
            var n = Eins(UnfugGanz);
            if (n != 0 && !(n == -1 && feld is "Wahl" or "Prozent" or "Menge")) _unfugFelder.Add(feld); // 0 und −1 dürfen dort gelten (Karren 0, Voreinstellung, −1 %)
            return n;
        }
        var f = _w.Familien.Von(_k);
        IReadOnlyList<int> Personen(IEnumerable<Person>? l) => l?.Select(p => p.Nummer).DefaultIfEmpty(1).ToList() ?? new List<int> { 1 };
        switch (feld)
        {
            case "Karren":
                var anzahl = Math.Max(1, _betrieb?.Karren.Count ?? 1);
                var nr = _z.Next(anzahl);
                if (typeof(KarrenFahrbefehl).IsAssignableFrom(_art) && Chance(0.8)) // einer, der steht (am Markt zum Handeln)
                    for (var i = 0; i < anzahl && _betrieb is { } hb && hb.Karren.Count == anzahl && (hb.Karren[nr].Unterwegs || _art == typeof(KarrenHandeln) != (hb.Karren[nr].Zustand == KarrenZustand.AmMarkt)); i++) nr = (nr + 1) % anzahl;
                _karren = _betrieb is { } kb && nr < kb.Karren.Count ? kb.Karren[nr] : null;
                return nr;
            case "Kennung": // meist der Karren, dessen Nummer gewürfelt ist, manchmal einer, den es (hier) nicht gibt
                return Chance(0.9) && _karren is { } gemeint ? gemeint.Kennung : _z.Next(1, 40);
            case "Arbeiter":
                if (_betrieb is not { Belegt: > 0 } b) return 1;
                var reif = _art == typeof(EigenschaftWaehlen) ? b.Arbeiter.Where(a => a.EigenschaftWahl is not null).ToList()
                    : _art == typeof(ArbeiterBefoerdern) ? b.Arbeiter.Where(a => _w.Personal.BefoerdernVerboten(b, a.Nummer) is null).ToList() : new List<Arbeiter>();
                return Eins(reif.Count > 0 ? reif : b.Arbeiter).Nummer;
            case "Kandidat": return Personen(_w.Familien.Kandidaten.Select(k => k.Person))[_z.Next(Math.Max(1, _w.Familien.Kandidaten.Count))];
            case "Kind": return Eins(Personen(f?.Kinder));
            case "Person" when _art == typeof(Entfuehren): return Eins(Personen(_w.Konten.Where(k => k != _k).Select(_w.Familien.Von).OfType<Familie>().SelectMany(x => x.Lebende)));
            case "Person" when typeof(EntwicklerBefehl).IsAssignableFrom(_art):
                return Eins(Personen(_w.Konten.Select(_w.Familien.Von).OfType<Familie>().SelectMany(x => x.Lebende).Concat(_w.Familien.Kandidaten.Take(2).Select(k => k.Person))));
            case "Person": return Eins(Personen(Chance(0.9) ? f?.Lebende : f?.Ahnen));
            case "Geheimnis":
                var geheim = _w.Geheimnisse.NutzbarFuer(_k).ToList();
                return geheim.Count > 0 ? Eins(geheim).Nummer : _z.Next(1, 20);
            case "Nummer":
                var offen = _w.Entscheidungen.OffenFuer(_k);
                return offen.Count > 0 ? Eins(offen).Nummer : _z.Next(1, 20);
            case "Wahl": return _z.Next(-1, 4);
            case "Weg": return _z.Next(Math.Max(1, _w.Karte?.Wege.Count ?? 1));
            case "Stufe": return _z.Next(1, 5);
            case "Drehung": return _z.Next(4);
            case "Anzahl": return _z.Next(0, 7);
            case "Stueck": return _z.Next(1, 6);
            case "Jahre": return _z.Next(1, 6);
            case "Prozent": return _z.Next(-25, 26);
            case "Stand": return _z.Next(0, 7);
            case "Menge": return _z.Next(-20, 60);
            default: throw new NotSupportedException($"Der Dauertest kennt das Zahlenfeld {_art.Name}.{feld} noch nicht – in Befehlswuerfel.Ganzzahl ergänzen.");
        }
    }

    double Kommazahl(string feld)
    {
        if (Chance(_unfug))
        {
            var n = Eins(UnfugKomma);
            if (!double.IsFinite(n)) _unfugFelder.Add(feld); // endliche Zahlen dürfen gelten („Abheben“ nimmt bei einem großen Betrag alles)
            return n;
        }
        return feld switch
        {
            "Betrag" => Eins(new[] { 1.0, 25, 50, 100, 200, 250, 500, 999.5, 2_000, 10_000 }),
            "Mindesterloes" => _z.Next(0, 300), "Hoechstkosten" => _z.Next(0, 3_000),
            "Satz" => Math.Round(_z.NextDouble() * 0.5, 2), "Silberanteil" => Math.Round(_z.NextDouble(), 2),
            "Wert" => _z.Next(-100, 101),
            "X" or "Z" => _z.Next(-200, 201) * 0.5,
            "Von" or "Bis" => _z.Next(0, 400) * 0.25,
            _ => throw new NotSupportedException($"Der Dauertest kennt das Zahlenfeld {_art.Name}.{feld} noch nicht – in Befehlswuerfel.Kommazahl ergänzen."),
        };
    }

    IReadOnlyDictionary<string, int> Mengen(string feld)
    {
        var m = new SortedDictionary<string, int>(StringComparer.Ordinal);
        if (Chance(_unfug))
        {
            for (var i = _z.Next(4); i > 0; i--) m[Chance(0.5) ? Eins(_namen["Ware"]) : Chance(0.5) ? "" : "Luftschloss"] = Eins(UnfugGanz);
            if (m.Any(x => x.Value != 0)) _unfugFelder.Add(feld); // null Stück von etwas ist kein Auftrag
            return m;
        }
        if (_art == typeof(SchiffsauftragErteilen) && _stadt is { } stadt && Chance(0.85)) // was die ferne Stadt kauft bzw. verkauft
        {
            var waren = _namen["Ware"].Where(x => feld == "Hinfracht" ? stadt.Kauft(x) : stadt.Verkauft(x)).ToList();
            if (waren.Count > 0) m[Eins(waren)] = _z.Next(1, 31);
            return m;
        }
        // Verkauf, Hinfracht, Beladen aus dem Lager, Abladen und Handeln aus der Ladung, Kauf vom Markt
        var vorrat = feld switch
        {
            "Kauf" or "Rueckfracht" => null,
            "Hinfracht" => _w.Betriebe.Where(b => b.Konto == _k).SelectMany(b => b.Lager).ToList(),
            "Verkauf" when _art == typeof(KarrenHandeln) => _karren?.Ladung.ToList(),
            "Waren" when _art == typeof(KarrenAbladen) => _karren?.Ladung.ToList(),
            _ => (_karren?.StandortVon(_w) ?? _betrieb)?.Lager.ToList(),
        };
        for (var i = _z.Next(3); i > 0; i--)
            if (vorrat is { Count: > 0 }) { var (ware, stueck) = Eins(vorrat); m[ware] = 1 + _z.Next(Math.Min(stueck, 20)); }
            else m[Eins(_namen["Ware"])] = _z.Next(1, 16);
        return m;
    }
}
