using Reichsgilde;

/// <summary>Die Regel des Mauszeigers (<c>game/scripts/ZeigerRegel.cs</c>), ohne Godot: wann der Finger, wann das „?“, das Wackeln „Nein“ und die gerechneten Bewegungen.</summary>
static class ZeigerRegelTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Zeigerregel: klickbar geht vor Tooltip, gesperrt vor klickbar, sonst nur lesen oder nichts", () =>
        {
            Pruefe.Gleich(ZeigerZiel.Klickbar, ZeigerRegel.Ziel(true, false, true));
            Pruefe.Gleich(ZeigerZiel.Gesperrt, ZeigerRegel.Ziel(false, true, true));
            Pruefe.Gleich(ZeigerZiel.Gesperrt, ZeigerRegel.Ziel(true, true, false));
            Pruefe.Gleich(ZeigerZiel.NurLesen, ZeigerRegel.Ziel(false, false, true));
            Pruefe.Gleich(ZeigerZiel.Nichts, ZeigerRegel.Ziel(false, false, false));
        }),

        ("Zeigerregel: das Fragezeichen hängt allein am Tooltip, ob anklickbar oder nicht", () =>
        {
            Pruefe.Wahr(ZeigerRegel.Fragezeichen(ZeigerZiel.Klickbar, true), "Knopf mit Tooltip: ?");
            Pruefe.Wahr(!ZeigerRegel.Fragezeichen(ZeigerZiel.Klickbar, false), "Knopf ohne Tooltip: kein ?");
            Pruefe.Wahr(ZeigerRegel.Fragezeichen(ZeigerZiel.NurLesen, true), "Anzeige: ?");
            Pruefe.Wahr(ZeigerRegel.Fragezeichen(ZeigerZiel.Gesperrt, true), "gesperrter Knopf: ?");
            Pruefe.Wahr(!ZeigerRegel.Fragezeichen(ZeigerZiel.Gesperrt, false), "ohne Tooltip kein ?");
            Pruefe.Wahr(!ZeigerRegel.Fragezeichen(ZeigerZiel.NurLesen, false), "nach dem Klick auf Bedienbares kein ?");
        }),

        ("Zeigerregel: abgeschaltete Knöpfe nur zum Lesen (gekauftes Talent, Auskunftszeile) sind weder bedienbar noch gesperrt", () =>
        {
            Pruefe.Gleich((true, false), ZeigerRegel.Knopf(false, false));
            Pruefe.Gleich((false, true), ZeigerRegel.Knopf(true, false));
            var (klickbar, gesperrt) = ZeigerRegel.Knopf(true, true);
            Pruefe.Gleich(ZeigerZiel.NurLesen, ZeigerRegel.Ziel(klickbar, gesperrt, true));
        }),

        ("Zeigerregel: ein Klick auf Gesperrtes oder nur Nachlesbares lässt Tooltip und ? stehen, sonst nimmt er sie weg", () =>
        {
            Pruefe.Wahr(!ZeigerRegel.KlickNimmtTooltip(ZeigerZiel.Gesperrt), "gesperrt: Grund bleibt lesbar");
            Pruefe.Wahr(ZeigerRegel.KlickNimmtTooltip(ZeigerZiel.Klickbar), "bedienbar: weg");
            Pruefe.Wahr(!ZeigerRegel.KlickNimmtTooltip(ZeigerZiel.NurLesen), "nur lesen: bleibt");
            Pruefe.Wahr(ZeigerRegel.KlickNimmtTooltip(ZeigerZiel.Nichts), "ins Leere: weg");
        }),

        ("Zeigerregel: Zeigefinger auf Klickbarem und auf allem mit Tooltip, lose Hand nur, wo es nichts zu klicken und zu lesen gibt", () =>
        {
            Pruefe.Wahr(ZeigerRegel.Finger(ZeigerZiel.Klickbar, false), "Knopf ohne Tooltip");
            Pruefe.Wahr(ZeigerRegel.Finger(ZeigerZiel.NurLesen, true), "Anzeige wie Gulden");
            Pruefe.Wahr(ZeigerRegel.Finger(ZeigerZiel.Gesperrt, true), "gesperrter Knopf mit Grund");
            Pruefe.Wahr(!ZeigerRegel.Finger(ZeigerZiel.Gesperrt, false), "gesperrt ohne Tooltip: nichts zu lesen");
            Pruefe.Wahr(!ZeigerRegel.Finger(ZeigerZiel.Nichts, false), "leere Fläche");
        }),

        ("Zeigerregel: Listeneintrag mit Tooltip bekommt Finger mit ?, auch gesperrt; ohne Tooltip nur den Finger", () =>
        {
            var gesperrtMitTipp = ZeigerRegel.Ziel(false, false, true);
            Pruefe.Wahr(ZeigerRegel.Finger(gesperrtMitTipp, true) && ZeigerRegel.Fragezeichen(gesperrtMitTipp, true), "Finger und ?");
            var waehlbar = ZeigerRegel.Ziel(true, false, false);
            Pruefe.Wahr(ZeigerRegel.Finger(waehlbar, false) && !ZeigerRegel.Fragezeichen(waehlbar, false), "nur Finger");
        }),

        ("Listenhinweis: wiederholt er nur den Eintrag, entfällt er", () =>
        {
            Pruefe.Wahr(ZeigerRegel.Wiederholt("Stadtwache.", " stadtwache"), "gleich");
            Pruefe.Wahr(!ZeigerRegel.Wiederholt("Preis des Geleits 40", "Stadtwache"), "sagt mehr");
        }),

        ("Listenhinweis: steht neben der Liste, hinter der Hand, am Rand links davon", () =>
        {
            var liste = new Rechteck(100, 100, 200, 120);
            var (x, _) = TooltipLage.NebenListe(130, 250, 60, 1600, 900, liste, 340);
            Pruefe.Wahr(x >= 340, "rechts, hinter der Hand");
            var rand = new Rechteck(1380, 100, 200, 120);
            var (lx, _) = TooltipLage.NebenListe(130, 250, 60, 1600, 900, rand, null);
            Pruefe.Wahr(lx + 250 <= rand.X, "kein Platz rechts: links neben der Liste");
        }),

        ("Zeigerregel: ein Knopf ohne Tooltip bekommt kein ?, auch gesperrt und direkt nach einem Element mit Tooltip", () =>
        {
            foreach (var ziel in new[] { ZeigerZiel.Klickbar, ZeigerZiel.Gesperrt })
            {
                var n = new FragezeichenNachlauf();
                n.Schritt(0.016, true, false);
                Pruefe.Wahr(!ZeigerRegel.Fragezeichen(ziel, false) && !n.Schritt(0.016, false, ZeigerRegel.FrageSofortAus(ziel, false)), ziel.ToString());
            }
        }),

        ("Zeigerregel: das ? bleibt, wenn der Hinweis festgeheftet ist, mit und ohne Hammer; geschlossen oder weggeklickt geht es", () =>
        {
            // Festheften setzt „unterdrückt“, der Hinweis bleibt offen
            Pruefe.Wahr(ZeigerRegel.HinweisDa(true, true), "festgeheftet: Hinweis da");
            Pruefe.Wahr(!ZeigerRegel.HinweisDa(true, false), "geschlossen oder weggeklickt: keiner kommt");
            Pruefe.Wahr(ZeigerRegel.HinweisDa(false, false), "noch in der Verweilzeit: kommt");
            foreach (var ziel in new[] { ZeigerZiel.NurLesen, ZeigerZiel.Gesperrt, ZeigerZiel.Klickbar })
                Pruefe.Wahr(ZeigerRegel.Fragezeichen(ziel, ZeigerRegel.HinweisDa(true, true)), ziel.ToString());
            // Mit dem Bauhammer gilt dieselbe Regel: er ist weder Ziehen noch Tür noch Textfeld, und gewinkt wird mit ihm nicht
            var hammer = new HammerAblauf(_ => 0.5, () => 0.0);
            for (var i = 0; i < 300; i++) hammer.Schritt(0.016, true, false);
            Pruefe.Wahr(hammer.Aktiv && ZeigerRegel.FrageErlaubt(false, false, false, false), "Hammer in der Hand: ? erlaubt");
        }),

        ("Zeigerregel: beim Ziehen, Winken, an der Tür und im Textfeld nie ein Fragezeichen", () =>
        {
            Pruefe.Wahr(ZeigerRegel.FrageErlaubt(false, false, false, false), "in Ruhe erlaubt");
            Pruefe.Wahr(!ZeigerRegel.FrageErlaubt(true, false, false, false), "Ziehen");
            Pruefe.Wahr(!ZeigerRegel.FrageErlaubt(false, true, false, false), "Winken");
            Pruefe.Wahr(!ZeigerRegel.FrageErlaubt(false, false, true, false), "Tür");
            Pruefe.Wahr(!ZeigerRegel.FrageErlaubt(false, false, false, true), "Textfeld");
        }),

        ("Zeigerregel: das Fragezeichen erscheint sofort, überbrückt ein leeres Bild und geht auf Klickbarem sofort aus", () =>
        {
            var n = new FragezeichenNachlauf();
            Pruefe.Wahr(n.Schritt(0.016, true, false), "sofort an");
            Pruefe.Wahr(n.Schritt(0.016, false, false), "ein Bild ohne Tooltip: bleibt");
            for (var i = 0; i < 8; i++) n.Schritt(0.016, false, false);
            Pruefe.Wahr(!n.Schritt(0.016, false, false), "nach 0,1 s aus");
            n.Schritt(0.016, true, false);
            Pruefe.Wahr(!n.Schritt(0.016, false, true), "auf Klickbarem sofort aus");
        }),

        ("Zeigerregel: „Nein“ wackelt in 0,3 s zweimal hin und her und endet gerade", () =>
        {
            var n = new NeinWackeln();
            Pruefe.Wahr(!n.Laeuft && n.Winkel == 0, "ruht am Anfang");
            n.Start();
            var wechsel = 0;
            double vorher = 0, groesste = 0;
            while (n.Laeuft)
            {
                n.Schritt(1.0 / 240);
                if (n.Winkel * vorher < 0) wechsel++;
                if (n.Winkel != 0) vorher = n.Winkel;
                groesste = Math.Max(groesste, Math.Abs(n.Winkel));
            }
            Pruefe.Wahr(wechsel == 3, $"zwei volle Schwünge = 3 Richtungswechsel, waren {wechsel}");
            Pruefe.Wahr(groesste > 0.9 * NeinWackeln.AusschlagGrad, "voller Ausschlag");
            Pruefe.Wahr(n.Winkel == 0, "endet gerade");
        }),

        ("Zeigerregel: der Tipp-Stoß beginnt und endet in voller Größe; die Faust ist in 0,12 s am Mauspunkt", () =>
        {
            Pruefe.Wahr(Math.Abs(ZeigerBewegung.TippGroesse(0) - 1) < 1e-9 && Math.Abs(ZeigerBewegung.TippGroesse(1) - 1) < 1e-9, "Anfang und Ende");
            Pruefe.Wahr(ZeigerBewegung.TippGroesse(0.5) < 0.9, "in der Mitte deutlich eingedrückt");
            var g = 0.0;
            for (var i = 0; i < 8; i++) g = ZeigerBewegung.Gewicht(g, true, HandschuhModell.FaustUebergangSekunden / 8, HandschuhModell.FaustUebergangSekunden);
            Pruefe.Wahr(Math.Abs(g - 1) < 1e-9, "angekommen");
            Pruefe.Wahr(ZeigerBewegung.Gewicht(g, false, 1, HandschuhModell.FaustUebergangSekunden) == 0, "und zurück");
        }),
    };
}
