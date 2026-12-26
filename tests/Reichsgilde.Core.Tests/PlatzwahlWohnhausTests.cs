/// <summary>
/// Das eigene Wohnhaus betreten, auch nach der Platzwahl am Start: Die Stadt wird aufgebaut, bevor der Spieler seinen Platz gewählt hat, und findet dabei noch kein
/// Wohnhaus (der Kern: <see cref="StartortlosTests"/>). Wohnstube und Kontor müssen darum entstehen, sobald das Haus in der Stadt steht
/// (<c>Stadtansicht.WohnhausRaeumeAnlegen</c>). Godot läuft in den Tests nicht, gelesen wird der Quelltext.
/// </summary>
static class PlatzwahlWohnhausTests
{
    static string Methode(string datei, string kopf) => UmzugKameraTests.Methode(UmzugKameraTests.Skript(datei), kopf);

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Platzwahl: Steht das gewählte Wohnhaus, legt die Stadt seine Räume an – beim Aufbau der Stadt gab es das Haus noch nicht", () =>
        {
            Pruefe.Wahr(Methode("Stadtansicht.cs", "private void BauenZeigen(double delta)").Contains("GrundstueckeAktualisieren();"), "jedes Bild: neue Häuser zeigen");
            var zeigen = Methode("Stadtansicht.Bauen.cs", "private void GrundstueckeAktualisieren()");
            var fertig = zeigen.IndexOf("(dieses.Modell, dieses.Bau,", StringComparison.Ordinal); // ab hier steht das Haus
            Pruefe.Wahr(fertig >= 0, "das neue Haus wird eingetragen");
            var danach = zeigen[fertig..zeigen.IndexOf("}, wurzel =>", fertig, StringComparison.Ordinal)];
            Pruefe.Wahr(danach.Contains(" WohnhausRaeumeAnlegen();"), "mit dem Haus fehlen Wohnstube und Kontor:\n" + danach);
        }),

        ("Platzwahl: Spielstände und Partien ohne Wahl bekommen die Räume weiter beim Aufbau der Stadt, und nie doppelt", () =>
        {
            Pruefe.Wahr(Methode("Stadtansicht.cs", "public IEnumerable<Ladeschritt> Aufbauen()").Contains(" WohnhausRaeumeAnlegen();"), "beim Aufbau");
            Pruefe.Wahr(Methode("Stadtansicht.Wohnhaus.cs", "private void WohnhausRaeumeAnlegen()").Split('\n')[2].Contains("if (_wohnhausAnsicht is not null ||"), "nur einmal");
        }),

        ("Doppelklick aufs Haus: Er gilt auch, wenn die Tafel des ersten Klicks schon unter der Maus liegt (eigenes Wohnhaus in der Bildmitte)", () =>
        {
            Pruefe.Wahr(Methode("Stadtansicht.cs", "private void Auswaehlen(").Contains("_ersterKlick = kennung;"), "der erste Klick merkt sich das Haus");
            Pruefe.Wahr(Methode("Stadtansicht.Innenkamera.cs", "public override void _Input(InputEvent eingabe)").Contains("DoppelklickUnterTafel(eingabe);"), "der zweite kommt an, bevor die Tafel ihn bekommt");
            var zweiter = Methode("Stadtansicht.cs", "private void DoppelklickUnterTafel(InputEvent eingabe)");
            Pruefe.Wahr(zweiter.Contains("!klick.DoubleClick") && zweiter.Contains("KlickRegel.Entscheide(true, HatInnenansicht(kennung)"), "nur ein Doppelklick auf ein betretbares Haus");
            var (hinein, verbraucht) = (zweiter.IndexOf("DoppelklickAufs(kennung);"), zweiter.IndexOf("SetInputAsHandled();"));
            Pruefe.Wahr(hinein >= 0 && verbraucht > hinein, "hinein, und kein Knopf der Tafel bekommt den Klick");
            var imRaum = zweiter.IndexOf("if (_raum is not null) return;");
            Pruefe.Wahr(imRaum >= 0 && imRaum < hinein, "nicht mehr, wenn dazwischen die Ratssitzung begonnen hat");
        }),
    };
}
