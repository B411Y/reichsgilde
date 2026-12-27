using System.Numerics;
using System.Text.Json;
using Reichsgilde;
using Reichsgilde.Core;

/// <summary>Stadttracht der Völker im Spiel: z_m1 (Art 4), z_w1 (Art 5), e_m1 (Art 6), e_w1 (Art 7), h_m1 (Art 8) und h_w1 (Art 9).</summary>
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
    private static readonly KleiderHaarkapseln.Kopfsitz Mann = new(new(.001f, 1.664f, -.007f), 1.05f), Frau = new(new(0, 1.5176f, -.047f), .971f),
        Zwerg = new(new(-.003f, 1.1693f, .0047f), 1.247f), Elb = new(new(-.0012f, 1.822f, -.022f), 1.15f),
        Halbling = new(new(-.0024f, .9674f, -.0018f), .968f), Zwergin = new(new(-.0027f, 1.1159f, -.0432f), 1.15f), Elbin = new(new(-.003f, 1.7262f, 0), 1.085f), Halblingin = new(new(-.0024f, .9012f, -.0193f), .899f);

    private static bool Erlaubt(int art, Kopfbedeckung kopf, string variante, string frisur, string? rolle = "Tagelöhner", bool schuerze = false, Last last = Last.Keine) =>
        FigurenBaukasten.StadtkoerperErlaubt(art, rolle, kopf, variante, frisur, schuerze, last);

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Stadttracht: jeder Körper bekommt seinen Satz, die Völker eigene Haarkapseln", () =>
        {
            foreach (int mann in new[] { 4, 6, 8 }) Pruefe.Gleich(new FigurenLod.Gewandsatz(false, 0), FigurenLod.Gewand(mann)!, $"Art {mann}");
            foreach (int frau in new[] { 5, 7, 9 }) Pruefe.Gleich(new FigurenLod.Gewandsatz(true, 5), FigurenLod.Gewand(frau)!, $"Art {frau}");
            for (int art = 0; art < 10; art++) Pruefe.Gleich(art >= 4, FigurenLod.EigeneHaarkapseln(art), $"Art {art}");
            Pruefe.Gleich("h_w1", Mass("h_w1").Kopfschnitt);
            foreach (string id in new[] { "z_m1", "z_w1", "e_m1", "e_w1", "h_m1" }) Pruefe.Wahr(Mass(id).Kopfschnitt is null, id + " hat noch keine Kopfbedeckung");
        }),
        ("Stadttracht: Zwerg und Halbling nur mit freiem Kopf und geprüfter Frisur", () =>
        {
            foreach (var (art, vorsilbe) in new[] { (4, "zm"), (8, "hm") })
            {
                foreach (var variante in new[] { "cotte", "rock" })
                foreach (var rolle in new[] { null, "Tagelöhner", "Familie", "Gast" })
                    Pruefe.Gleich(true, Erlaubt(art, Kopfbedeckung.Keine, variante, vorsilbe + "01", rolle), $"Art {art} {rolle} {variante}");
                // zm05 steckt 6 cm tief im Hemd, zm02 gibt es nicht.
                for (int nr = 1; nr <= 10; nr++)
                    Pruefe.Gleich(art == 8 || nr is not (2 or 5), Erlaubt(art, Kopfbedeckung.Keine, "cotte", $"{vorsilbe}{nr:00}"), $"{vorsilbe}{nr:00}");
                foreach (var fremd in new[] { "", "m01", "em01", art == 4 ? "hm01" : "zm01" })
                    Pruefe.Gleich(false, Erlaubt(art, Kopfbedeckung.Keine, "cotte", fremd), $"Art {art}: {fremd}");
            }
        }),
        ("Stadttracht: Zwergin nur mit freiem Kopf und einfacher Rolle", () =>
        {
            foreach (var kopf in Enum.GetValues<Kopfbedeckung>())
            foreach (var variante in new[] { "haube", "gebende", "bettler", "cotte" })
                Pruefe.Gleich(kopf == Kopfbedeckung.Keine && variante == "haube", Erlaubt(5, kopf, variante, "zw01"), $"Zwergin {kopf} {variante}");
            for (int nr = 1; nr <= 10; nr++) Pruefe.Gleich(true, Erlaubt(5, Kopfbedeckung.Keine, "haube", $"zw{nr:00}"), $"zw{nr:00}");
            foreach (var fremd in new[] { "", "w03", "hw02", "zm01" }) Pruefe.Gleich(false, Erlaubt(5, Kopfbedeckung.Keine, "haube", fremd), fremd);
            foreach (var rolle in new[] { "Bettler", "Magd", "Nonne" }) Pruefe.Gleich(false, Erlaubt(5, Kopfbedeckung.Keine, "haube", "zw01", rolle), rolle);
            Pruefe.Gleich(false, Erlaubt(5, Kopfbedeckung.Keine, "haube", "zw01", schuerze: true), "Schürze");
            Pruefe.Gleich(false, Erlaubt(5, Kopfbedeckung.Keine, "haube", "zw01", last: Last.Buendel), "Last");
        }),
        ("Stadttracht: Elbin nur mit freiem Kopf, einfacher Rolle und geprüfter Frisur", () =>
        {
            foreach (var kopf in Enum.GetValues<Kopfbedeckung>())
            foreach (var variante in new[] { "haube", "offen", "gebende", "bettler", "cotte" })
                Pruefe.Gleich(kopf == Kopfbedeckung.Keine && (variante is "haube" or "offen"), Erlaubt(7, kopf, variante, "ew03"), $"Elbin {kopf} {variante}");
            // ew01, ew02, ew06 und ew10 stecken 37 mm und tiefer im Hemd.
            for (int nr = 1; nr <= 10; nr++)
                Pruefe.Gleich(nr is not (1 or 2 or 6 or 10), Erlaubt(7, Kopfbedeckung.Keine, "offen", $"ew{nr:00}"), $"ew{nr:00}");
            foreach (var fremd in new[] { "", "w03", "hw02", "em01" }) Pruefe.Gleich(false, Erlaubt(7, Kopfbedeckung.Keine, "offen", fremd), fremd);
            foreach (var rolle in new[] { "Bettler", "Magd", "Nonne" }) Pruefe.Gleich(false, Erlaubt(7, Kopfbedeckung.Keine, "offen", "ew03", rolle), rolle);
            Pruefe.Gleich(false, Erlaubt(7, Kopfbedeckung.Keine, "offen", "ew03", schuerze: true), "Schürze");
            Pruefe.Gleich(false, Erlaubt(7, Kopfbedeckung.Keine, "offen", "ew03", last: Last.Buendel), "Last");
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
                foreach (var (art, frisur) in new[] { (4, "zm01"), (6, "em01"), (8, "hm01") })
                    Pruefe.Gleich(kopf == Kopfbedeckung.Keine && (variante is "cotte" or "rock"), Erlaubt(art, kopf, variante, frisur), $"Art {art} {kopf} {variante}");
                Pruefe.Gleich(kopf is Kopfbedeckung.Keine or Kopfbedeckung.Haube && variante == "haube", Erlaubt(9, kopf, variante, "hw05"), $"Halblingin {kopf} {variante}");
            }
            foreach (var rolle in new[] { "Knecht", "Krämer", "Feldarbeiter", "Hirte", "Holzsammler", "Bote", "Witwer", "Bettler", "Mönch",
                         "Prediger", "Bürgersohn", "Oberhaupt", "Ratsherr", "Barde", "Torwächter", "Fuhrmann", "Arbeiter", "Neue Rolle" })
            {
                foreach (var (art, frisur) in new[] { (4, "zm01"), (6, "em01"), (8, "hm01") })
                    Pruefe.Gleich(false, Erlaubt(art, Kopfbedeckung.Keine, "cotte", frisur, rolle), $"Art {art} {rolle}");
                Pruefe.Gleich(false, Erlaubt(9, Kopfbedeckung.Keine, "haube", "hw05", rolle), rolle);
            }
            foreach (var (art, frisur) in new[] { (4, "zm01"), (6, "em01"), (8, "hm01") })
            {
                Pruefe.Gleich(false, Erlaubt(art, Kopfbedeckung.Keine, "cotte", frisur, schuerze: true), $"Art {art} Schürze");
                Pruefe.Gleich(false, Erlaubt(art, Kopfbedeckung.Keine, "cotte", frisur, last: Last.Buendel), $"Art {art} Last");
            }
            Pruefe.Gleich(false, Erlaubt(9, Kopfbedeckung.Haube, "haube", "hw05", last: Last.Kiepe));
        }),
        ("Stadttracht: Menschen wie bisher, auch in Sonderrollen", () =>
        {
            Pruefe.Gleich(true, Erlaubt(0, Kopfbedeckung.Kapuze, "gugel", "", "Bote"));
            Pruefe.Gleich(true, Erlaubt(1, Kopfbedeckung.Haube, "haube", "f03", "Knecht"));
        }),
        ("Stadttracht: Stufenwechsel zeigt je Zustand genau eine Fassung", () =>
        {
            foreach (int art in new[] { 4, 5, 6, 7, 8, 9 })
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
            foreach (var (vorbild, vorbildSitz, ziel, sitz) in new[] { ("m_m1", Mann, "z_m1", Zwerg), ("m_m1", Mann, "e_m1", Elb), ("m_m1", Mann, "h_m1", Halbling), ("m_w1", Frau, "z_w1", Zwergin), ("m_w1", Frau, "e_w1", Elbin), ("m_w1", Frau, "h_w1", Halblingin) })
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
