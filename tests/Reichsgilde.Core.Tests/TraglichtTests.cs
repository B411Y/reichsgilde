using Reichsgilde;

/// <summary>
/// Laterne in Stadtkleidung (27.12.2026): Sie hing am Skelett des Arbeitsmodells und verschwand mit ihm. Jetzt gibt es je Figur ein Licht, und
/// <see cref="Traglichtregel"/> sagt, an welcher Fassung es hängt.
/// </summary>
static class TraglichtTests
{
    private sealed class ProbeFigur { public bool TraegtFackel { get; set; } }
    private sealed record ProbeLicht(ProbeFigur Figur, bool Laterne);

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Traglicht: nur im Dunkeln, nur wer draußen zu sehen ist, und nie der Träger am Hafen", () =>
        {
            Pruefe.Wahr(Traglichtregel.Traegt(1f, true, 0), "nachts unterwegs");
            Pruefe.Wahr(!Traglichtregel.Traegt(0.05f, true, 0), "bei Tag");
            Pruefe.Wahr(!Traglichtregel.Traegt(1f, false, 0), "nicht zu sehen");
            Pruefe.Wahr(!Traglichtregel.Traegt(1f, true, Traglichtregel.Hafentraeger), "Träger am Hafen");
            Pruefe.Wahr(Traglichtregel.Traegt(1f, true, Traglichtregel.Vorarbeiter), "Vorarbeiter");
        }),
        ("Traglicht: zwei von drei tragen eine Laterne, der Vorarbeiter immer", () =>
        {
            Pruefe.Gleich(200, Enumerable.Range(0, 300).Count(i => Traglichtregel.Laterne(0, (uint)i)), "von 300");
            Pruefe.Wahr(Enumerable.Range(0, 3).All(i => Traglichtregel.Laterne(Traglichtregel.Vorarbeiter, (uint)i)), "Vorarbeiter");
        }),
        ("Traglicht: hängt immer an der Fassung, die zu sehen ist", () =>
        {
            Pruefe.Gleich(Laternenhand.Arbeitsmodell, Traglichtregel.Hand(true, false, false, false), "nah bei der Arbeit");
            Pruefe.Gleich(Laternenhand.ArbeitGebacken, Traglichtregel.Hand(false, false, false, false), "fern ohne Stadtkleidung");
            Pruefe.Gleich(Laternenhand.Stadtkoerper, Traglichtregel.Hand(true, true, true, true), "nah in Stadtkleidung");
            Pruefe.Gleich(Laternenhand.Fernfassung, Traglichtregel.Hand(true, true, false, true), "nah, aber noch oder wieder die gebackene Kleidung");
            Pruefe.Gleich(Laternenhand.Fernfassung, Traglichtregel.Hand(false, true, true, true), "gebackene Stufe: der Stadtkörper ist mit dem Modell aus");
            Pruefe.Gleich(Laternenhand.Arbeitsmodell, Traglichtregel.Hand(true, true, false, false), "Kleidung noch nicht fertig, nah");
            Pruefe.Gleich(Laternenhand.ArbeitGebacken, Traglichtregel.Hand(false, true, false, false), "Kleidung noch nicht fertig, fern");
            Pruefe.Gleich(Laternenhand.ArbeitGebacken, Traglichtregel.Hand(false, false, false, true), "fern wieder bei der Arbeit");
        }),
        ("Traglicht: Fehlt Hand oder Finger, hängt der Griff am Unterarm statt an Knochen -1", () =>
        {
            static (int, int, int) Griff(params string[] knochen) => Traglichtregel.Griffknochen(name => Array.IndexOf(knochen, name));
            Pruefe.Gleich((0, 1, 2), Griff("lowerarm_r", "hand_r", "middle_01_r"), "Stadtkörper");
            Pruefe.Gleich((0, -1, -1), Griff("lowerarm_r", "middle_01_r"), "ohne Hand");
            Pruefe.Gleich((0, -1, -1), Griff("lowerarm_r", "hand_r"), "ohne Finger");
            Pruefe.Gleich((1, -1, -1), Griff("hand_r", "Unterarm_R", "middle_01_r"), "altes Rig");
            Pruefe.Gleich((0, -1, -1), Griff("RightLowerArm"), "Passanten-Skelett");
            Pruefe.Gleich((-1, -1, -1), Griff(), "gar kein Arm");
        }),
        ("Traglicht: Fehlt am Stadtkörper die Hand, hängt das Licht im Handabstand und nicht am Ellbogen, nah wie fern (am Quelltext)", () =>
        {
            var nah = UmzugKameraTests.Methode(UmzugKameraTests.Skript("Stadtansicht.Nachtlichter.cs"), "private Transform3D TraglichtLage(");
            Pruefe.Wahr(nah.Contains("Handgriff.Jetzt(f.Koerper.Skelett, licht.HandAbstand)", StringComparison.Ordinal), "nah");
            Pruefe.Wahr(UmzugKameraTests.Skript("Stadtansicht.Einkleiden.cs").Contains("AssignedAnimation), HandAbstand(ProbeVolkVon(wahl.Art)), gang.Wert.Stand", StringComparison.Ordinal), "fern");
        }),
        ("Traglicht: Laterne und Fackel fehlen an keiner Fassung (am Quelltext)", () =>
        {
            var stellen = UmzugKameraTests.Methode(UmzugKameraTests.Skript("Stadtansicht.Nachtlichter.cs"), "private void TraglichterStellen(");
            Pruefe.Wahr(stellen.Contains("licht.Halter.Visible = true;", StringComparison.Ordinal) && !stellen.Contains("licht.Laterne", StringComparison.Ordinal), "wer ein Licht trägt, zeigt es immer");
            int aus = stellen.IndexOf("if (!licht.An) continue;", StringComparison.Ordinal), an = stellen.IndexOf("licht.Halter.Visible = true;", StringComparison.Ordinal);
            Pruefe.Wahr(aus >= 0 && aus < an, "ein ausgeschaltetes Licht wird nicht wieder gezeigt");
        }),
        ("Traglicht: In Stadtkleidung ist die Fackel in der Hand und geneigt, nah wie fern", () =>
        {
            foreach (var hand in Enum.GetValues<Laternenhand>())
            {
                Pruefe.Wahr(Traglichtregel.InDerHand(true, hand) && !Traglichtregel.InDerFaust(true, hand), $"Laterne, {hand}: hängt am Unterarm");
                Pruefe.Gleich(hand != Laternenhand.ArbeitGebacken, Traglichtregel.InDerHand(false, hand), $"Fackel in der Hand, {hand}");
                Pruefe.Gleich(hand is Laternenhand.Stadtkoerper or Laternenhand.Fernfassung, Traglichtregel.InDerFaust(false, hand), $"Fackel in der Faust, {hand}");
            }
        }),
        ("Traglicht: Wer mit brennender Fackel Vorarbeiter wird, senkt den Arm, auch wenn keine Laterne folgt", () =>
        {
            foreach (var (soll, baubar) in new[] { (true, true), (true, false), (false, true), (false, false) })
            {
                var figur = new ProbeFigur();
                var abgelegt = 0;
                ProbeLicht? Bild(ProbeLicht? licht, bool an, int hafen, bool geht) => Traglichtregel.Nachfuehren(licht, an, hafen, 0u, l => l.Laterne,
                    laterne => geht ? new ProbeLicht(figur, laterne) : null, (l, brennt) => l.Figur.TraegtFackel = brennt && !l.Laterne, _ => abgelegt++);

                var licht = Bild(null, true, 0, true);
                Pruefe.Wahr(licht is { Laterne: false } && figur.TraegtFackel, "erst trägt er seine Fackel hoch");
                licht = Bild(licht, soll, Traglichtregel.Vorarbeiter, baubar);
                Pruefe.Wahr(!figur.TraegtFackel, $"Arm unten (soll {soll}, Laterne baubar {baubar})");
                Pruefe.Gleich(1, abgelegt, "die Fackel ist abgelegt");
                Pruefe.Gleich(soll && baubar, licht is { Laterne: true }, "Laterne nur, wenn er eine tragen soll und kann");
                Bild(licht, false, 0, true);
                Pruefe.Gleich(1, abgelegt, "danach bleibt es dabei");
                Pruefe.Wahr(!figur.TraegtFackel, "Arm bleibt unten");
            }
            // Das Spiel geht denselben Weg, und nur dort wird geschaltet
            var spiel = UmzugKameraTests.Methode(UmzugKameraTests.Skript("Stadtansicht.Nachtlichter.cs"), "private void PassantLichtStellen(");
            Pruefe.Wahr(spiel.Contains("Traglichtregel.Nachfuehren(p.Licht,", StringComparison.Ordinal) && !spiel.Contains("TraglichtSchalten(", StringComparison.Ordinal), "über Traglichtregel.Nachfuehren");
        }),
        ("Traglicht: Ein Hinkender wechselt vom Skelett zur Fernfassung über zwei Bilder, die Laterne hängt in jedem an genau einer", () =>
        {
            // Bild 1: Sein Satz wird eben fertig, gezeichnet ist noch das Skelett. Bild 2: Das Modell ist aus, die Fernfassung steht.
            Pruefe.Gleich(Laternenhand.Arbeitsmodell, Traglichtregel.Hand(modell: true, stadtkleid: true, nah: false, fern: false), "Bild 1");
            Pruefe.Gleich(Laternenhand.Fernfassung, Traglichtregel.Hand(modell: false, stadtkleid: true, nah: false, fern: true), "Bild 2");
            // Dass Bild 1 so aussieht, liegt an der Reihenfolge: erst der Ausstieg, dann verschwindet das Arbeitsmodell
            var zeichnen = UmzugKameraTests.Methode(UmzugKameraTests.Skript("Stadtansicht.Passantenprobe.cs"), "private void ProbeVatEintragen(");
            var ausstieg = zeichnen.IndexOf("if (hinkte) return;", StringComparison.Ordinal);
            Pruefe.Wahr(ausstieg > 0 && ausstieg < zeichnen.IndexOf("leib.Arbeit.Visible = false;", StringComparison.Ordinal), "Ausstieg vor dem Wechsel");
        }),
        ("Traglicht: In der gebackenen Arbeitsfassung zeigen Figur und Laterne denselben Clip", () =>
        {
            string[] klips = ["Stehen", "Gehen", "Tragen"];
            int Zeile(int art, bool frei, int gang, string klip) => FigurenLod.GebackeneZeile(klips, art, frei, gang, klip);
            Pruefe.Gleich(1, Zeile(0, true, 2, "Gehen"), "Menschen gehen gemeinsam");
            for (var art = 2; art < 10; art++)
                Pruefe.Wahr(Zeile(art, true, 1, "Gehen") == 3 && Zeile(art, true, 2, "Gehen") == 4 && Zeile(art, true, 0, "Gehen") == 5, $"Art {art}: eigene Gangart");
            Pruefe.Gleich(1, Zeile(4, false, 2, "Gehen"), "mit Rückenlast der gemeinsame Gang");
            Pruefe.Gleich(2, Zeile(4, false, 2, "Tragen"), "tragen");
            Pruefe.Gleich(0, Zeile(4, false, 2, "Eilen"), "nicht gebacken: stehen");
            var probe = UmzugKameraTests.Skript("Stadtansicht.Passantenprobe.cs");
            Pruefe.Wahr(probe.Contains("\"Gang1/Schritt\", \"Gang2/Schritt\", \"Gang0/Schritt\"]", StringComparison.Ordinal), "Folge der Gangarten");
            Pruefe.Wahr(UmzugKameraTests.Methode(probe, "private void ProbeVatEintragen(").Contains("var klip = GebackeneZeile(f);", StringComparison.Ordinal), "Figur");
            Pruefe.Wahr(UmzugKameraTests.Methode(UmzugKameraTests.Skript("Stadtansicht.Nachtlichter.cs"), "private Transform3D TraglichtLage(").Contains("bahnen[GebackeneZeile(f)]", StringComparison.Ordinal), "Laterne");
        }),
        ("Traglicht: nie doppelt, je Figur ein Knoten und eine Lichtquelle, gestellt nach der Wahl der Fassung (am Quelltext)", () =>
        {
            var code = UmzugKameraTests.Skript("Stadtansicht.Nachtlichter.cs");
            var bauen = UmzugKameraTests.Methode(code, "private Traglicht? TraglichtBauen(");
            Pruefe.Gleich(2, bauen.Split("LichtKnoten(").Length, "ein Lichtknoten");
            Pruefe.Gleich(2, bauen.Split("_lichtquellen.Add(").Length, "eine Lichtquelle");
            Pruefe.Gleich(2, code.Split("wandert: true").Length, "sonst entsteht nirgends ein getragenes Licht");
            Pruefe.Wahr(UmzugKameraTests.Methode(code, "private void TraglichterStellen(").Contains("LaternenhandVon(f)", StringComparison.Ordinal), "die Regel wählt die Hand");
            var bild = UmzugKameraTests.Methode(UmzugKameraTests.Skript("Stadtansicht.cs"), "private void StrasseZeigen(");
            Pruefe.Wahr(bild.IndexOf("ProbeVatZeichnen();", StringComparison.Ordinal) is > 0 and var zeichnen
                        && bild.IndexOf("TraglichterStellen();", StringComparison.Ordinal) > zeichnen, "erst die Fassung, dann das Licht");
        }),
    };
}
