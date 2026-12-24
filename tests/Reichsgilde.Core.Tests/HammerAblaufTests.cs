using Reichsgilde;

/// <summary>Die Folge des Bauhammers am Mauszeiger (<c>game/scripts/HammerAblauf.cs</c>), ohne Godot.</summary>
static class HammerAblaufTests
{
    static readonly Dictionary<string, double> Datei = new()
    {
        ["Hammer_nehmen"] = 0.533, ["Hammer_Ruhe"] = 2.0, ["Hammer_wiegen"] = 1.2, ["Hammer_drehen"] = 1.6, ["Hammer_lufttippen"] = 1.2,
        ["Hammer_schlag"] = 0.367, ["Hammer_wackeln"] = 0.867, ["Hammer_wegstecken"] = 0.533,
    };

    static HammerAblauf Neu(params string[] ohne) => new(n => ohne.Contains(n) ? 0 : Datei.GetValueOrDefault(n), () => 0.0);

    /// <summary>Läuft <paramref name="sekunden"/> lang und liefert die gestarteten Clips.</summary>
    static string Lauf(HammerAblauf h, double sekunden, bool offen, bool eingabe = true, double bild = 1.0 / 60)
    {
        var clips = new List<string>();
        for (var t = 0.0; t < sekunden; t += bild)
            if (h.Schritt(bild, offen, eingabe) is { } s) clips.Add(s.Clip["Hammer_".Length..]);
        return string.Join(",", clips);
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Bauhammer: Baumenü auf = nehmen und halten; zu (auch mit Esc oder durch ein anderes Fenster) = wegstecken, Hand leer", () =>
        {
            var h = Neu();
            Pruefe.Gleich("", Lauf(h, 1, false));
            Pruefe.Gleich("nehmen,Ruhe", Lauf(h, 3, true));
            Pruefe.Gleich("wegstecken", Lauf(h, 1, false));
            Pruefe.Wahr(!h.Aktiv, "Hand leer");
        }),

        ("Bauhammer: zu während des Nehmens und wieder auf während des Wegsteckens kehrt an derselben Stelle um", () =>
        {
            var h = Neu();
            h.Schritt(0, true, true);
            h.Schritt(0.2, true, true);
            var zurueck = h.Schritt(0, false, true)!.Value;
            Pruefe.Gleich("Hammer_wegstecken", zurueck.Clip);
            Pruefe.Wahr(Math.Abs(zurueck.Ab - 0.333) < 1e-9 && zurueck.Blende == 0, "rückwärts ab 0,533 - t");
            h.Schritt(0.1, false, true);
            var wieder = h.Schritt(0, true, true)!.Value;
            Pruefe.Gleich("Hammer_nehmen", wieder.Clip);
            Pruefe.Wahr(Math.Abs(wieder.Ab - 0.1) < 1e-9, $"ab 0,1 s, war {wieder.Ab}");
        }),

        ("Bauhammer: bestellt geht das Menü im selben Bild zu, der Schlag läuft trotzdem, dann wird weggesteckt", () =>
        {
            var h = Neu();
            Lauf(h, 1, true);
            h.Schlagen();
            Pruefe.Gleich("schlag,wegstecken", Lauf(h, 2, false));
            Pruefe.Wahr(!h.Aktiv, "Hand leer");
            // bleibt das Menü offen (Ausbau), bleibt auch der Hammer
            Lauf(h, 1, true);
            h.Schlagen();
            Pruefe.Gleich("schlag,Ruhe", Lauf(h, 1, true));
            // gleich nach dem Öffnen bestellt: nehmen zu Ende, dann schlagen
            var k = Neu();
            k.Schritt(0, true, true);
            k.Schlagen();
            Pruefe.Gleich("schlag,wegstecken", Lauf(k, 2, false));
        }),

        ("Bauhammer: unpassender Platz wackelt und bleibt in der Hand; ohne Hammer passiert nichts", () =>
        {
            var h = Neu();
            h.Ablehnen();
            h.Schlagen();
            Pruefe.Gleich("", Lauf(h, 1, false));
            Lauf(h, 1, true);
            h.Ablehnen();
            Pruefe.Gleich("wackeln,Ruhe", Lauf(h, 1, true));
        }),

        ("Bauhammer: Laden nimmt ihn sofort weg", () =>
        {
            var h = Neu();
            Lauf(h, 1, true);
            h.Schlagen();
            h.Abbrechen();
            Pruefe.Wahr(!h.Aktiv, "Hand leer");
            Pruefe.Gleich("nehmen,Ruhe", Lauf(h, 1, true));
        }),

        ("Bauhammer: die Folge ist bei jedem Bildtakt (Tempo des Rechners) dieselbe", () =>
        {
            foreach (var bild in new[] { 1.0 / 30, 1.0 / 144, 0.25 })
            {
                var h = Neu();
                Pruefe.Gleich("nehmen,Ruhe", Lauf(h, 2, true, bild: bild));
                h.Schlagen();
                Pruefe.Gleich("schlag,wegstecken", Lauf(h, 3, false, bild: bild));
            }
        }),

        ("Bauhammer: Ruhebewegungen nur ohne Eingabe und nur, was die Datei hat; fehlt alles, bleibt die Ruhe", () =>
        {
            var h = Neu();
            Lauf(h, 1, true);
            Pruefe.Gleich("", Lauf(h, 20, true));
            Pruefe.Gleich("wiegen,Ruhe", Lauf(h, 10, true, eingabe: false));
            var o = Neu("Hammer_wiegen", "Hammer_drehen");
            Lauf(o, 1, true);
            Pruefe.Gleich("lufttippen,Ruhe", Lauf(o, 10, true, eingabe: false));
            var leer = Neu(HammerAblauf.Ruhebewegungen);
            Lauf(leer, 1, true);
            Pruefe.Gleich("", Lauf(leer, 40, true, eingabe: false));
            Pruefe.Gleich("", Lauf(Neu("Hammer_nehmen"), 1, true));
        }),

        ("Bauhammer: bei offenem Baumenü (auch Reiter Wege) in der Hand, in einem Raum weg", () =>
        {
            Pruefe.Wahr(HammerAblauf.InDerHand(true, false), "Menü offen: Hammer, gleich auf welchem Reiter");
            Pruefe.Wahr(!HammerAblauf.InDerHand(true, true), "drinnen: weg");
            Pruefe.Wahr(!HammerAblauf.InDerHand(false, false), "Menü zu: weg");
            var h = Neu();
            Lauf(h, 1, HammerAblauf.InDerHand(true, false));
            Pruefe.Gleich("wegstecken", Lauf(h, 1, HammerAblauf.InDerHand(true, true)));
        }),

        ("Bauhammer: der Bauton wartet auf den Aufschlag, auch wenn das Menü zugeht oder die Hand noch nimmt", () =>
        {
            const double aufschlag = 0.1;
            var mal = 0;
            var h = Neu();
            Lauf(h, 1, true);
            h.Schlagen(() => mal++);
            h.Aufschlag(0.2, aufschlag);
            Pruefe.Gleich(0, mal); // der Schlag-Clip hat noch nicht begonnen
            Pruefe.Gleich("Hammer_schlag", h.Schritt(0.016, false, true)!.Value.Clip);
            h.Aufschlag(0.05, aufschlag);
            Pruefe.Gleich(0, mal); // er holt noch aus
            h.Aufschlag(aufschlag, aufschlag);
            h.Aufschlag(0.3, aufschlag);
            Pruefe.Gleich(1, mal);
            // gleich nach dem Öffnen beauftragt: erst zu Ende nehmen, dann schlagen und klingen
            var k = Neu();
            k.Schritt(0, true, true);
            k.Schlagen(() => mal++);
            k.Aufschlag(0.3, aufschlag);
            Pruefe.Gleich(1, mal);
            Lauf(k, 0.6, true);
            k.Aufschlag(aufschlag, aufschlag);
            Pruefe.Gleich(2, mal);
        }),

        ("Bauhammer: ohne Schlag klingt es sofort; ein abgebrochener Schlag klingt nicht nach", () =>
        {
            var mal = 0;
            Neu().Schlagen(() => mal++); // leere Hand
            Pruefe.Gleich(1, mal);
            var weg = Neu();
            Lauf(weg, 1, true);
            weg.Schritt(0.016, false, true); // wird weggesteckt
            weg.Schlagen(() => mal++);
            Pruefe.Gleich(2, mal);
            var ohne = Neu("Hammer_schlag");
            Lauf(ohne, 1, true);
            ohne.Schlagen(() => mal++);
            Pruefe.Gleich(3, mal);
            foreach (var abbruch in new Action<HammerAblauf>[] { x => x.Abbrechen(), x => x.TonVerwerfen() })
            {
                var h = Neu();
                Lauf(h, 1, true);
                h.Schlagen(() => mal++);
                abbruch(h);
                Lauf(h, 1, true);
                h.Schlagen();
                Lauf(h, 0.05, true);
                h.Aufschlag(0.3, 0.1);
                Pruefe.Gleich(3, mal);
            }
        }),

        ("Bauhammer: nur Hammer-Clips zeigen ihn – nach jedem Abbruch in eine alte Haltung bleibt nichts stehen", () =>
        {
            foreach (var clip in Datei.Keys) Pruefe.Wahr(HammerAblauf.ZeigtHammer(clip), clip);
            foreach (var clip in new[] { "", "Ruhe", "Zeigen", "Greifen", "Tippen", "Klinke_bereit", "Uebergang_Ruhe_Zeigen" })
                Pruefe.Wahr(!HammerAblauf.ZeigtHammer(clip), clip);
        }),

        ("Bauhammer: während des langen Wackelns warten Schlag, Schließen und der nächste Klick nicht", () =>
        {
            HammerAblauf Wackelnd()
            {
                var h = Neu();
                Lauf(h, 1, true);
                h.Ablehnen();
                h.Schritt(0.1, true, true);
                return h;
            }
            var a = Wackelnd();
            a.Schlagen();
            Pruefe.Gleich("Hammer_schlag", a.Schritt(0.016, true, true)!.Value.Clip);
            Pruefe.Gleich("Hammer_wegstecken", Wackelnd().Schritt(0.016, false, true)!.Value.Clip);
            var c = Wackelnd();
            c.Ablehnen();
            var neu = c.Schritt(0.016, true, true)!.Value;
            Pruefe.Wahr(neu.Clip == "Hammer_wackeln" && neu.Ab == 0, "neuer Klick: von vorn");
        }),

        ("Bauhammer: nach dem Schlag bleibt er bei offenem Menü, weggesteckt wird nur, wenn es zugeht", () =>
        {
            var h = Neu();
            Lauf(h, 1, true);
            h.Schlagen();
            Pruefe.Gleich("schlag,Ruhe", Lauf(h, 5, true));
            Pruefe.Gleich("wegstecken", Lauf(h, 1, false));
        }),
    };
}
