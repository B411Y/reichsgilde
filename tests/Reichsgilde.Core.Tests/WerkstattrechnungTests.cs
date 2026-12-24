using System.Text.RegularExpressions;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

namespace Reichsgilde.Core.Tests;

public static class WerkstattrechnungTests
{
    static string Thema => File.ReadAllText(Path.Combine(
        Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(Datenpfad.Wirtschaft())))!, "game", "scenes", "fenster_thema.tres"));

    static int Mass(string thema, string name)
    {
        var treffer = Regex.Match(thema, $@"^{Regex.Escape(name)} = (\d+)", RegexOptions.Multiline);
        Pruefe.Wahr(treffer.Success, $"Maß {name} fehlt im Thema");
        return int.Parse(treffer.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>Bildgrößen in Einheiten der Oberfläche (Größe nach Fensterhöhe): 1920×1080 und 1280×800, je 100, 150 und 200 %.</summary>
    static readonly (string Name, float Breite, float Hoehe)[] Bilder =
    {
        ("1920×1080, 100 %", 1920, 1080), ("1920×1080, 150 %", 1280, 720), ("1920×1080, 200 %", 960, 540),
        ("1280×800, 100 %", 1600, 1000), ("1280×800, 150 %", 1066.7f, 666.7f), ("1280×800, 200 %", 800, 500),
    };

    /// <summary>Die Werkbänke wie im Fenster: Fenstergröße aus dem Thema, dann Raster und Maße.</summary>
    static IEnumerable<(string Fall, float Breite, float Hoehe, Werkstattrechnung.Bankmasse Masse, int Zutaten)> Faelle()
    {
        var thema = Thema;
        int T(string n) => Mass(thema, "TischFenster/constants/" + n);
        int W(string n) => Mass(thema, "Werkbank/constants/" + n);
        var rand = Mass(thema, "TischRahmen/constants/breite") + Mass(thema, "TischRahmen/constants/abstand");
        var leisten = Mass(Zunftlade, "LadeMasse/constants/kopf_hoehe") + Mass(Zunftlade, "LadeMasse/constants/leisten_hoehe");
        var kopfLade = Mass(Zunftlade, "LadeMasse/constants/kopf_hoehe");
        foreach (var bild in Bilder)
        {
            var f = Marktrechnung.Groesse(bild.Breite, bild.Hoehe, leisten, kopfLade, T("breite"), T("hoehe"), T("hoehe_min"), T("rand"), T("rand_eng"),
                T("eng_hoehe_unter"), T("eng_breite_unter"));
            var hoch = f.Hoehe >= W("eng_hoehe");
            var bereich = Werkstattrechnung.Bankbereich(f.Breite, f.Hoehe, rand, hoch ? T("kopf") : W("kopf_eng"), W(hoch ? "leiste" : "leiste_eng"), W("luecke"));
            foreach (var (waren, zutaten) in new[] { (3, 2), (5, 3), (7, 4) })
            {
                var (b, h) = Werkstattrechnung.Bankgroesse(bereich.Breite, bereich.Hoehe, waren, W("luecke"));
                h = MathF.Min(h, Werkstattrechnung.BankHoechstens);
                yield return ($"{bild.Name}, {waren} Waren: Bank {b}×{h}", b, h, Werkstattrechnung.Masse(b, h, zutaten), zutaten);
            }
        }
    }

    static string Zunftlade => File.ReadAllText(Path.Combine(
        Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(Datenpfad.Wirtschaft())))!, "game", "scenes", "zunftlade_thema.tres"));

    static void Ok(Befehlsergebnis e) => Pruefe.Wahr(e.Erfolg, e.Meldung);

    static (Simulation Sim, Stadtwirtschaft W, Konto K, Betrieb Haus) Giesserei()
    {
        var sim = new Simulation(Partieeinstellungen.Standard with
            {
                StartStatut = Fronstatut.FreieStadt, Siegbedingung = Siegbedingung.Endlos, KarrenSelbstFahren = true,
            },
            new Spielzeit(10 * 60 - Spielzeit.TagesbeginnMinute), Wirtschaftsdaten.AusJson(Datenpfad.OhneJahreszeiten()));
        var w = sim.Wirtschaft!;
        var k = w.KontoEroeffnen("Spieler", startvermoegen: 1_000_000);
        var haus = w.BetriebEroeffnen("Gießerei", Betriebsart.Giesserei, k, startkarren: "");
        return (sim, w, k, haus);
    }

    static Werkstattrechnung.Warenstand Stand(string ware, int arbeiter, string? fehlt = null, bool voll = false) => new(ware, arbeiter, fehlt, voll);

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Werkstattfenster: Raster für 3, 5 und 7 Waren", () =>
        {
            Pruefe.Gleich((3, 1), (Werkstattrechnung.Spalten(3), Werkstattrechnung.Reihen(3)));
            Pruefe.Gleich((3, 2), (Werkstattrechnung.Spalten(5), Werkstattrechnung.Reihen(5)));
            Pruefe.Gleich((4, 2), (Werkstattrechnung.Spalten(7), Werkstattrechnung.Reihen(7)));
        });

        yield return ("Werkstattfenster: Alles passt auf die Werkbank bei 100, 150 und 200 %, auch bei 1280×800, bis vier Arbeiter an einer Ware", () =>
        {
            foreach (var (fall, breite, hoehe, m, zutaten) in Faelle())
            {
                Pruefe.Wahr(Werkstattrechnung.Bedarf(m, zutaten) <= hoehe, $"{fall}: braucht {Werkstattrechnung.Bedarf(m, zutaten)} in der Höhe");
                for (var anzahl = 1; anzahl <= 4; anzahl++)
                {
                    var (gesicht, mitName) = Werkstattrechnung.Figuren(m, breite, anzahl);
                    var je = mitName ? Werkstattrechnung.BreiteMitName : gesicht + Werkstattrechnung.FigurRand;
                    var noetig = 2 * m.Rand + anzahl * je + (anzahl - 1) * Werkstattrechnung.FigurAbstand;
                    Pruefe.Wahr(noetig <= breite, $"{fall}: {anzahl} Arbeiter brauchen {noetig}");
                }
            }
        });

        yield return ("Werkstattfenster: Namen unter den Gesichtern, wo Platz ist, sonst nur Gesichter", () =>
        {
            var weit = Werkstattrechnung.Masse(290, 210, 3);
            Pruefe.Wahr(weit.Breit && Werkstattrechnung.Figuren(weit, 290, 2).MitName, "zwei mit Namen");
            Pruefe.Wahr(!Werkstattrechnung.Figuren(weit, 290, 4).MitName, "vier ohne Namen");
            var eng = Werkstattrechnung.Masse(174, 144, 4);
            Pruefe.Wahr(!eng.Breit && !eng.MitName && eng.Figur >= 26, $"eng: {eng}");
        });

        yield return ("Werkstattfenster: Lagerkacheln ohne eigene Waren, Sonstiges nach Namen und nur mit Bestand", () =>
        {
            var (zutaten, sonst) = Werkstattrechnung.Lagerkacheln(new[] { "Beschlag", "Dolch" },
                ware => ware == "Beschlag" ? new[] { "Eisen" } : new[] { "Eisen", "Beschlag" },
                new Dictionary<string, int> { ["Wein"] = 2, ["Holz"] = 1, ["Eisen"] = 3, ["Beschlag"] = 4, ["Salz"] = 0 });
            Pruefe.Gleich("Eisen", string.Join(",", zutaten));
            Pruefe.Gleich("Holz,Wein", string.Join(",", sonst));
        });

        yield return ("Werkstattfenster: Warnung – niemand da, dann Hauptware zuerst, volle vor fehlender Ware", () =>
        {
            var waren = new[] { Stand("Beschlag", 1, "Eisen"), Stand("Dolch", 2, "Silber", voll: true), Stand("Silberring", 0, "Eisen") };
            Pruefe.Gleich(Werkstattrechnung.Warnart.Niemand, Werkstattrechnung.Wichtigste(waren, 0, "Dolch", faehrtSelbst: true)!.Art);
            Pruefe.Gleich(new Werkstattrechnung.Warnung(Werkstattrechnung.Warnart.Voll, "Dolch"), Werkstattrechnung.Wichtigste(waren, 3, "Dolch", true)!);
            Pruefe.Gleich(new Werkstattrechnung.Warnung(Werkstattrechnung.Warnart.Fehlt, "Beschlag", "Eisen"), Werkstattrechnung.Wichtigste(waren, 3, "Beschlag", true)!);
        });

        yield return ("Werkstattfenster: Warnung mit Verwalter nie „Lager voll“, ohne Arbeiter nur volle Ware", () =>
        {
            var voll = new[] { Stand("Beschlag", 1, voll: true), Stand("Dolch", 0, "Eisen") };
            Pruefe.Wahr(Werkstattrechnung.Wichtigste(voll, 1, "Beschlag", faehrtSelbst: false) is null, "Verwalter holt volle Ware selbst");
            var ohneLeute = new[] { Stand("Beschlag", 1), Stand("Dolch", 0, voll: true) };
            Pruefe.Gleich(new Werkstattrechnung.Warnung(Werkstattrechnung.Warnart.Voll, "Dolch"), Werkstattrechnung.Wichtigste(ohneLeute, 1, "Beschlag", true)!);
            Pruefe.Wahr(Werkstattrechnung.Wichtigste(new[] { Stand("Dolch", 0, "Eisen") }, 1, "Dolch", true) is null, "niemand wartet darauf");
        });

        yield return ("Werkstattfenster: „Karren schicken“ nimmt den leeren Karren, sonst nennt es den Grund", () =>
        {
            var (sim, w, k, haus) = Giesserei();
            Pruefe.Wahr(Marktrechnung.FreierKarren(w, k, haus, out var grund) is null && grund.Contains("keinen Karren"), grund);
            Ok(w.Ausfuehren(k, new KarrenKaufen(haus.Name, "Handkarren")));
            Ok(w.Ausfuehren(k, new KarrenKaufen(haus.Name, "Handkarren")));
            haus.Einlagern("Eisen", 3);
            Ok(w.Ausfuehren(k, new KarrenBeladen(haus.Name, 0, new Dictionary<string, int> { ["Eisen"] = 3 })));
            Pruefe.Gleich(1, Marktrechnung.FreierKarren(w, k, haus, out grund)!.Value);
            Ok(w.Ausfuehren(k, new KarrenLosschicken(haus.Name, new[] { 0, 1 }, null))); // auch leer
            Pruefe.Wahr(Marktrechnung.FreierKarren(w, k, haus, out grund) is null, "beide unterwegs");
            while (haus.Karren.Any(x => x.Zustand != KarrenZustand.AmMarkt)) sim.Tick();
            Pruefe.Wahr(Marktrechnung.FreierKarren(w, k, haus, out grund) is null && grund == "Ein Karren steht schon am Markt.", grund);
        });
    }
}
