namespace Reichsgilde.Core.Tests;

static class BauHoeheTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Bauhöhe folgt Spielminuten, begrenzt vor Beginn und nach dem Einzug", () =>
        {
            Pruefe.Gleich(0f, BauHoehe.Anteil(2, 200, 100));
            Pruefe.Gleich(0.5f, BauHoehe.Anteil(150, 200, 100));
            Pruefe.Gleich(1f, BauHoehe.Anteil(202, 200, 0));
        });
        yield return ("Staub und Deck wandern vom Fundament bis zum Giebel", () =>
        {
            Pruefe.Gleich(0.3f, BauHoehe.Schnitt(-1, 10.3f));
            Pruefe.Gleich(5.3f, BauHoehe.Schnitt(0.43f, 10.3f));
            Pruefe.Gleich(10.3f, BauHoehe.Schnitt(0.86f, 10.3f));
            Pruefe.Gleich(10.3f, BauHoehe.Schnitt(1, 10.3f));
        });
        yield return ("Bürgerhaus trägt ab Fundament eine Gerüstlage, ab Obergeschoss zwei und am Dach drei", () =>
        {
            const float giebel = 9.1694355f;
            var lagen = BauHoehe.Geruestlagen("gebaeude/neubau/wohnhaus_mensch_s2_g1", giebel);
            float Stand(float p) => BauHoehe.GeruestHoehe(p, giebel, lagen);
            int FertigeLagen(float p) => lagen.Count(h => h <= Stand(p));
            Pruefe.Gleich(3, lagen.Length);
            Pruefe.Gleich(2.75f, Stand(0));
            Pruefe.Gleich(1, FertigeLagen(0.237f));
            Pruefe.Gleich(true, Stand(0.25f) > lagen[0] && Stand(0.25f) < lagen[1]);
            Pruefe.Gleich(5.35f, Stand(0.28f));
            Pruefe.Gleich(2, FertigeLagen(0.489f));
            Pruefe.Gleich(true, Stand(0.50f) > lagen[1] && Stand(0.50f) < lagen[2]);
            Pruefe.Gleich(3, FertigeLagen(0.53f));
            Pruefe.Gleich(3, FertigeLagen(0.90f));
            Pruefe.Gleich(1, FertigeLagen(0.95f));
            Pruefe.Gleich(0f, Stand(1));
            Pruefe.Gleich(1, FertigeLagen(0)); // Rücksprung wie beim Laden
        });
        yield return ("Gerüst folgt dem Hausmodell, ohne Geschosse gelten feste Lagen", () =>
        {
            Pruefe.Gleich(2.5f, BauHoehe.Geruestlagen("wohnhaus_halbling_s4_g1", 10)[0]);
            Pruefe.Gleich(3.15f, BauHoehe.Geruestlagen("wohnhaus_mensch_s4_g1", 10)[0]);
            Pruefe.Gleich(3.6f, BauHoehe.Geruestlagen("gebaeude/schmied", 10)[0]);
            var lagen = BauHoehe.Geruestlagen("halle", 12);
            Pruefe.Gleich(4, lagen.Length);
            Pruefe.Gleich(2.75f, BauHoehe.GeruestHoehe(0, 12, lagen));
            Pruefe.Gleich(5.50f, BauHoehe.GeruestHoehe(0.30f, 12, lagen));
            Pruefe.Gleich(8.25f, BauHoehe.GeruestHoehe(0.50f, 12, lagen));
            Pruefe.Gleich(1, BauHoehe.Geruestlagen("huette", 3).Length);
        });
        yield return ("Das vollständige Gerüst weicht vor dem Einzug von oben nach unten", () =>
        {
            Pruefe.Gleich(1f, BauHoehe.GeruestRest(0.85f));
            Pruefe.Gleich(1f, BauHoehe.GeruestRest(0.86f));
            Pruefe.Gleich(1f, BauHoehe.GeruestRest(0.90f));
            var vorher = 1f;
            for (int minute = 91; minute <= 100; minute++)
            {
                var anteil = BauHoehe.Anteil(minute, 100, 100);
                var rest = BauHoehe.GeruestRest(anteil);
                Pruefe.Gleich(true, rest < vorher && rest >= 0);
                Pruefe.Gleich(100 - minute, (int)MathF.Round(rest * 10));
                Pruefe.Gleich(10.3f, BauHoehe.Schnitt(anteil, 10.3f));
                vorher = rest;
            }
            Pruefe.Gleich(0f, BauHoehe.GeruestRest(1f));
            Pruefe.Gleich(0f, BauHoehe.GeruestRest(1.1f));
        });
        yield return ("S2-8: Der Neubau wächst bis zum fertigen Dach, danach und beim Umbau steht das ganze Haus", () =>
        {
            Pruefe.Gleich(true, BauHoehe.Waechst(true, 0));
            Pruefe.Gleich(true, BauHoehe.Waechst(true, 0.25f));
            Pruefe.Gleich(true, BauHoehe.Waechst(true, 0.859f));
            Pruefe.Gleich(false, BauHoehe.Waechst(true, BauHoehe.DachFertig));
            Pruefe.Gleich(false, BauHoehe.Waechst(true, 0.95f));
            Pruefe.Gleich(false, BauHoehe.Waechst(true, 1));
            // Umbau: steht bei DachFertig fest, auch ein Rücksprung macht ihn nicht zum Rohbau.
            Pruefe.Gleich(false, BauHoehe.Waechst(false, BauHoehe.DachFertig));
            Pruefe.Gleich(false, BauHoehe.Waechst(false, 0.1f));
            // Am fertigen Dach reicht der Schnitt bis zum First, beim Rückbau ebenso.
            foreach (float a in new[] { 0.86f, 0.9f, 0.95f, 1f })
                Pruefe.Gleich(10.3f, BauHoehe.Schnitt(a, 10.3f));
            // Der Schnitt steigt stetig, ohne Sprung über 4 Prozentpunkte pro Schritt.
            float vorher = BauHoehe.Schnitt(0, 10.3f);
            for (float a = 0.01f; a < 0.86f; a += 0.01f)
            {
                float jetzt = BauHoehe.Schnitt(a, 10.3f);
                Pruefe.Gleich(true, jetzt > vorher && jetzt - vorher < 0.2f);
                vorher = jetzt;
            }
        });
    }
}
