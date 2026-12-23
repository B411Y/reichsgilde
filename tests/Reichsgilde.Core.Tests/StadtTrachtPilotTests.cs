using System.Numerics;
using System.Text.Json;
using Reichsgilde;
using Reichsgilde.Core;

/// <summary>Stadttracht G-1, die Piloten e_m1 (Art 6) und h_w1 (Art 9) im Spiel.</summary>
static class StadtTrachtPilotTests
{
    private static byte[] Datei(params string[] teile)
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d is not null; d = d.Parent)
        {
            var datei = Path.Combine(d.FullName, "game", Path.Combine(teile));
            if (File.Exists(datei)) return File.ReadAllBytes(datei);
        }
        throw new FileNotFoundException(Path.Combine(teile));
    }

    private static Kleidmass Mass(string id) => Kleidmass.Lesen(System.Text.Encoding.UTF8.GetString(Datei("daten", $"kleidmass_{id}.json")).TrimStart('\uFEFF'));

    private static readonly string[] Varianten = ["cotte", "gugel", "rock", "bettler", "kutte", "haube", "gebende", "offen"];

    // Sitz der Frisur auf dem Stufe-20-Körper wie in Stadtansicht.HaarSitze.
    private static readonly KleiderHaarkapseln.Kopfsitz Mann = new(new(.001f, 1.664f, -.007f), 1.05f), Frau = new(new(0, 1.534f, -.047f), .971f),
        Elb = new(new(-.0012f, 1.822f, -.022f), 1.15f), Halblingin = new(new(-.0024f, .9012f, -.0193f), .899f);

    private static bool Erlaubt(int art, Kopfbedeckung kopf, string variante, string frisur, string? rolle = "Tagelöhner", bool schuerze = false, Last last = Last.Keine) =>
        FigurenBaukasten.StadtkoerperErlaubt(art, rolle, kopf, variante, frisur, schuerze, last);

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Stadttracht: jeder Körper bekommt seinen Satz, die Piloten eigene Haarkapseln", () =>
        {
            Pruefe.Gleich(new FigurenLod.Gewandsatz(false, 0), FigurenLod.Gewand(6)!);
            Pruefe.Gleich(new FigurenLod.Gewandsatz(true, 5), FigurenLod.Gewand(9)!);
            for (int art = 0; art < 10; art++) Pruefe.Gleich(art is 6 or 9, FigurenLod.EigeneHaarkapseln(art), $"Art {art}");
            Pruefe.Gleich("h_w1", Mass("h_w1").Kopfschnitt);
            Pruefe.Wahr(Mass("e_m1").Kopfschnitt is null, "der Elb hat noch keine Gugel");
        }),
        ("Stadttracht: Elb nur mit freiem Kopf und geprüfter Frisur", () =>
        {
            foreach (var variante in new[] { "cotte", "rock" })
            foreach (var rolle in new[] { null, "Tagelöhner", "Familie", "Gast" })
                Pruefe.Gleich(true, Erlaubt(6, Kopfbedeckung.Keine, variante, "em01", rolle), $"{rolle} {variante}");
            foreach (var frisur in new[] { "em03", "em07", "em09", "", "m01" })
                Pruefe.Gleich(false, Erlaubt(6, Kopfbedeckung.Keine, "cotte", frisur), frisur);
        }),
        ("Stadttracht: Haube der Halblingin nur mit Frisuren, die darunter verschwinden", () =>
        {
            for (int nr = 1; nr <= 10; nr++)
            {
                Pruefe.Gleich(nr is 2 or 5 or 7, Erlaubt(9, Kopfbedeckung.Haube, "haube", $"hw{nr:00}"), $"Haube hw{nr:00}");
                Pruefe.Gleich(true, Erlaubt(9, Kopfbedeckung.Keine, "haube", $"hw{nr:00}"), $"frei hw{nr:00}");
            }
        }),
        ("Stadttracht: unbekannte Kombination bleibt beim Arbeitsmodell", () =>
        {
            foreach (var kopf in Enum.GetValues<Kopfbedeckung>())
            foreach (var variante in Varianten)
            {
                Pruefe.Gleich(kopf == Kopfbedeckung.Keine && variante is "cotte" or "rock", Erlaubt(6, kopf, variante, "em01"), $"Elb {kopf} {variante}");
                Pruefe.Gleich(kopf is Kopfbedeckung.Keine or Kopfbedeckung.Haube && variante == "haube", Erlaubt(9, kopf, variante, "hw05"), $"Halblingin {kopf} {variante}");
            }
            foreach (var rolle in new[] { "Knecht", "Krämer", "Feldarbeiter", "Hirte", "Holzsammler", "Bote", "Witwer", "Bettler", "Mönch",
                         "Prediger", "Bürgersohn", "Oberhaupt", "Ratsherr", "Barde", "Torwächter", "Fuhrmann", "Arbeiter", "Neue Rolle" })
            {
                Pruefe.Gleich(false, Erlaubt(6, Kopfbedeckung.Keine, "cotte", "em01", rolle), rolle);
                Pruefe.Gleich(false, Erlaubt(9, Kopfbedeckung.Keine, "haube", "hw05", rolle), rolle);
            }
            Pruefe.Gleich(false, Erlaubt(6, Kopfbedeckung.Keine, "cotte", "em01", schuerze: true));
            Pruefe.Gleich(false, Erlaubt(9, Kopfbedeckung.Haube, "haube", "hw05", last: Last.Kiepe));
        }),
        ("Stadttracht: Menschen wie bisher, auch in Sonderrollen", () =>
        {
            Pruefe.Gleich(true, Erlaubt(0, Kopfbedeckung.Kapuze, "gugel", "", "Bote"));
            Pruefe.Gleich(true, Erlaubt(1, Kopfbedeckung.Haube, "haube", "f03", "Knecht"));
        }),
        ("Stadttracht: Stufenwechsel zeigt je Zustand genau eine Fassung", () =>
        {
            foreach (int art in new[] { 6, 9 })
            {
                bool fern = false;
                foreach (var (zoom, klip, soll) in new[] { (25, "Gehen", FigurenLod.Fassung.Nahkoerper), (50, "Gehen", FigurenLod.Fassung.Fernfassung),
                             (27, "Stehen", FigurenLod.Fassung.Fernfassung), (25, "Stehen", FigurenLod.Fassung.Nahkoerper),
                             (25, "Tragen", FigurenLod.Fassung.Arbeitsmodell), (50, "Hacken", FigurenLod.Fassung.Arbeitsmodell),
                             (50, "Reden", FigurenLod.Fassung.Fernfassung) })
                {
                    fern = FigurenLod.GewandFern(fern, zoom, 0);
                    var frei = FigurenLod.FreiePose(klip, false);
                    Pruefe.Gleich(soll, FigurenLod.Stadtfassung(frei, true, fern), $"Art {art}, Zoom {zoom}, {klip}");
                    Pruefe.Gleich(frei, FigurenLod.Stadtgewand(art, false, false, klip));
                }
            }
        }),
        ("Stadttracht: Nackenkarten von hw02, hw05 und hw07 liegen unter der Haube, von hw04 nicht", () =>
        {
            using var schnitt = JsonDocument.Parse(Datei("daten", "schnitt_h_w1.json"));
            var s = schnitt.RootElement;
            var punkte = s.GetProperty("Punkte").EnumerateArray()
                .Select(p => new Vector3(p[0].GetSingle(), p[1].GetSingle(), p[2].GetSingle()) / 1000).ToArray();
            // Haube und Saum ohne die hängenden Bänder.
            var dreiecke = s.GetProperty("Dreiecke").EnumerateArray().Take(s.GetProperty("Teile").GetProperty("Saum").GetInt32())
                .Select(d => (punkte[d[0].GetInt32()], punkte[d[1].GetInt32()], punkte[d[2].GetInt32()])).ToArray();
            var mitte = Halblingin.Ort + new Vector3(0, .036f, .01f) * Halblingin.Mass;
            var kapsel = new HaarKapsel(new(-.023f, -.034f, -.04f), new(.023f, -.034f, -.04f), .012f); // Leinenhaube

            int Draussen(string frisur)
            {
                var roh = HaarAnpassung.Entpacken(Datei("assets", "modelle", "figuren", "frisuren", "karten", frisur + ".karte.gz"));
                int draussen = 0;
                // Ab Nummer 56: Nackenkarten. Die Härchen an Stirn und Schläfe schauen gewollt hervor.
                foreach (var karte in HaarRuhe.Karten(roh, HaarRuhe.Schnitt.Haube, HaarRuhe.Stufe.Nah).Where(k => k.Nummer >= 56))
                {
                    var p = karte.Punkte.Select(q => kapsel.Aussen(q, .003f)).ToArray();
                    for (int j = 0; j + 3 < p.Length; j += 2)
                    foreach (var t in new[] { 0f, .25f, .5f, .75f, 1f })
                    foreach (var u in new[] { 0f, .5f, 1f })
                    {
                        var ort = Halblingin.Ort + Halblingin.Mass * Vector3.Lerp(Vector3.Lerp(p[j], p[j + 1], u), Vector3.Lerp(p[j + 2], p[j + 3], u), t);
                        var weg = ort - mitte;
                        if (!dreiecke.Any(d => Trifft(mitte, Vector3.Normalize(weg), d, weg.Length()))) draussen++;
                    }
                }
                return draussen;
            }

            foreach (var frisur in FigurenBaukasten.HalblinginFrisurenUnterHaube) Pruefe.Gleich(0, Draussen(frisur), frisur);
            Pruefe.Wahr(Draussen("hw04") > 100, "Gegenprobe: langes Haar kommt unter dem Saum hervor");
        }),
        ("Stadttracht: Haarkapseln folgen dem Kragen des Körpers", () =>
        {
            HaarKapsel[] kittel = [new(new(0, -.125f, -.012f), new(0, -.153f, -.017f), .054f)];
            var mensch = KleiderHaarkapseln.Uebertragen(kittel, Mass("m_m1"), Mann, Mass("m_m1"), Mann)[0];
            Pruefe.Wahr(Vector3.Distance(mensch.A, kittel[0].A) < 1e-5f && MathF.Abs(mensch.Radius - kittel[0].Radius) < 1e-5f, "Mensch bleibt gleich");
            foreach (var (vorbild, vorbildSitz, ziel, sitz) in new[] { ("m_m1", Mann, "e_m1", Elb), ("m_w1", Frau, "h_w1", Halblingin) })
            {
                var k = KleiderHaarkapseln.Uebertragen(kittel, Mass(vorbild), vorbildSitz, Mass(ziel), sitz)[0];
                var (von, vonTiefe) = KleiderHaarkapseln.Kragen(Mass(vorbild));
                var (nach, nachTiefe) = KleiderHaarkapseln.Kragen(Mass(ziel));
                var soll = (vorbildSitz.Ort + kittel[0].A * vorbildSitz.Mass - von) / vonTiefe;
                var ist = (sitz.Ort + k.A * sitz.Mass - nach) / nachTiefe;
                Pruefe.Wahr(Vector3.Distance(soll, ist) < 1e-4f, ziel + ": gleiche Lage zum Kragen");
                Pruefe.Wahr(MathF.Abs(k.Radius * sitz.Mass / nachTiefe - .054f * vorbildSitz.Mass / vonTiefe) < 1e-4f, ziel + ": Radius zum Kragen");
            }
        }),
    };

    // Strahl ab dem Ursprung gegen ein Dreieck, Treffer jenseits von mindestens.
    private static bool Trifft(Vector3 o, Vector3 r, (Vector3 A, Vector3 B, Vector3 C) d, float mindestens)
    {
        Vector3 e = d.B - d.A, f = d.C - d.A, p = Vector3.Cross(r, f);
        float det = Vector3.Dot(e, p);
        if (MathF.Abs(det) < 1e-12f) return false;
        var s = o - d.A;
        float u = Vector3.Dot(s, p) / det;
        var q = Vector3.Cross(s, e);
        float v = Vector3.Dot(r, q) / det;
        return u >= -1e-4f && v >= -1e-4f && u + v <= 1.0001f && Vector3.Dot(f, q) / det >= mindestens;
    }
}
