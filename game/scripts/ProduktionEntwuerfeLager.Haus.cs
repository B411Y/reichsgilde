using Godot;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Entwurf D: das eigene Haus im Schnitt. Oben unterm Dach der Speicher mit den Zutaten, in der Mitte die Werkbänke mit den Arbeitern,
/// unten das Gewölbe mit den fertigen Waren, draußen der Hof mit dem Karren. Platz je Ware und Mangel sieht man an Stapeln und Nischen.
/// </summary>
public partial class EntwurfHausschnitt : LagerEntwurf
{
    private const float HofBreite = 196;

    protected override string Hilfetext => "Euer Haus im Schnitt: oben der Speicher, in der Mitte die Werkbänke, unten das Gewölbe. Arbeiter anklicken, dann die Ware im Gewölbe.";

    protected override void Zeichnen(Control f, float b, float h)
    {
        var haus = b - HofBreite - 10;
        var traufe = Eng ? 30f : 44f;
        var speicher = Eng ? 110f : 140f;
        var werkstatt = Eng ? 268f : 322f;
        Zeichenfeld(f, new Rect2(0, 0, b, h), c => Gebaeude(c, haus, h, traufe, speicher, werkstatt));
        Speicher(f, haus, speicher);
        Werkstatt(f, haus, speicher + 10, werkstatt);
        Gewoelbe(f, haus, werkstatt + 10, h);
        Hof(f, haus + 14, b - haus - 14, h);
    }

    // ── Bau ─────────────────────────────────────────────────────────────────

    private static void Gebaeude(Control c, float haus, float h, float traufe, float speicher, float werkstatt)
    {
        var first = new Vector2(haus / 2, 10);
        // Dachboden: dunkles Holz
        Vieleck(c, new[] { new Vector2(0, traufe), first, new Vector2(haus, traufe), new Vector2(haus, speicher), new Vector2(0, speicher) },
            new Color(0.55f, 0.47f, 0.4f));
        // Dachziegel über den Sparren und die Sparren selbst
        foreach (var (von, bis) in new[] { (new Vector2(0, traufe), first), (first, new Vector2(haus, traufe)) })
        {
            var richtung = (bis - von).Normalized();
            var hoch = new Vector2(richtung.Y, -richtung.X);
            if (hoch.Y > 0) hoch = -hoch;
            for (var i = 0; von.DistanceTo(bis) > i * 22f; i++)
            {
                var p = von + richtung * (i * 22f + 11);
                var ziegel = new[] { p - richtung * 11, p + richtung * 11, p + richtung * 9 + hoch * 9, p - richtung * 9 + hoch * 9 };
                if (ziegel.All(e => e.Y > -2)) c.DrawColoredPolygon(ziegel, new Color(0.45f, 0.17f, 0.11f));
                if (ziegel.All(e => e.Y > -2)) c.DrawPolyline(ziegel.Append(ziegel[0]).ToArray(), Umriss, 1.6f, true);
            }
            var balken = new[] { von, bis, bis - hoch * 11, von - hoch * 11 };
            Vieleck(c, balken, new Color(1.25f, 1.05f, 0.85f));
        }
        // Balkendecke
        Brett(c, new Rect2(0, speicher, haus, 10), new Color(1.25f, 1.05f, 0.85f));
        // Werkstatt: Putz mit Fachwerk
        var wand = new Rect2(0, speicher + 10, haus, werkstatt - speicher - 10);
        Blatt(c, wand, new Color(0.86f, 0.76f, 0.6f));
        foreach (var x in new[] { 0f, haus - 12 }) Brett(c, new Rect2(x, wand.Position.Y, 12, wand.Size.Y), new Color(1f, 0.85f, 0.7f));
        c.DrawLine(new Vector2(12, wand.Position.Y), new Vector2(70, wand.End.Y), new Color(0.25f, 0.15f, 0.08f, 0.55f), 7f, true);
        c.DrawLine(new Vector2(haus - 12, wand.Position.Y), new Vector2(haus - 70, wand.End.Y), new Color(0.25f, 0.15f, 0.08f, 0.55f), 7f, true);
        Brett(c, new Rect2(0, werkstatt, haus, 10), new Color(1.25f, 1.05f, 0.85f));
        // Gewölbe: dunkler Stein, Boden
        var keller = new Rect2(0, werkstatt + 10, haus, h - werkstatt - 10);
        c.DrawRect(keller, new Color(0.11f, 0.085f, 0.065f));
        Schraffur(c, keller, 9, 0.5f);
        c.DrawRect(new Rect2(0, h - 6, haus, 6), new Color(0.28f, 0.24f, 0.2f));
        // Hauswand aus Stein zum Hof
        for (var y = traufe; y < h; y += 26)
            c.DrawTextureRectRegion(Steine, new Rect2(haus, y, 12, Math.Min(26, h - y)), new Rect2(210 + (int)y % 3 * 190, 4, 60, 48));
        c.DrawRect(new Rect2(haus, traufe, 12, h - traufe), Umriss, false, 2f);
        // Hofpflaster: unregelmäßige Steine in zwei Reihen
        for (var zeile = 0; zeile < 2; zeile++)
        {
            var x = haus + 16 + zeile * 9;
            for (var i = 0; x < c.Size.X - 24; i++)
            {
                var breit = 18 + (i * 7 + zeile * 5) % 13;
                var oben = h - 11 - zeile * 10 - i % 3;
                var stein = new[] { new Vector2(x + 2, oben), new Vector2(x + breit - 4, oben - 1), new Vector2(x + breit - 1, oben + 4), new Vector2(x + breit - 5, oben + 9), new Vector2(x + 3, oben + 8), new Vector2(x, oben + 4) };
                c.DrawColoredPolygon(stein, i % 2 == 0 ? new Color(0.33f, 0.28f, 0.23f) : new Color(0.27f, 0.23f, 0.19f));
                c.DrawPolyline(stein.Append(stein[0]).ToArray(), Umriss, 1.3f, true);
                x += breit + 2;
            }
        }
    }

    // ── Speicher ────────────────────────────────────────────────────────────

    private static bool IstSack(string ware) => ware is "Gerste" or "Roggen" or "Kräuter" or "Lavendel" or "Jasmin" or "Stoff" or "Wachs" or "Kröte";

    private void Speicher(Control f, float haus, float boden)
    {
        var roh = Rohstoffe;
        if (roh.Count == 0) return;
        var rezept = Rezept(Gezeigt);
        var hoch = Eng ? 76f : 94f;
        var breit = Math.Min(152f, (haus - 24) / roh.Count);
        var x0 = (haus - roh.Count * breit) / 2;
        for (var i = 0; i < roh.Count; i++)
        {
            var z = roh[i];
            var r = new Rect2(x0 + i * breit + 2, boden - hoch - 2, breit - 4, hoch);
            var menge = Menge(z);
            var braucht = rezept.GetValueOrDefault(z);
            var rot = Gebraucht(z) || (menge == 0 && Knapp(z));
            Zeichenfeld(f, r, c =>
            {
                Stapel(c, new Rect2(3, 4, 56, hoch - 26), z, menge);
                if (rot) Rahmenlinie(c, new Rect2(Vector2.Zero, c.Size), Rot, 3f);
                else if (braucht > 0) Rahmenlinie(c, new Rect2(Vector2.Zero, c.Size), Gold, 2.5f);
            });
            var seite = Eng ? 34 : 40;
            Warenplatz(f, z, r.Position + new Vector2(62, 2), seite);
            Schild(f, $"{Zahl(menge)}/{Zahl(Grenze)}", "TischDunkelText", new Rect2(r.Position + new Vector2(60, seite + (Eng ? 0 : 4)), new Vector2(breit - 66, Eng ? 20 : 22)),
                groesse: Eng ? 17 : 19, farbe: rot ? HellRot : null);
            Schild(f, z, "TischDunkelLeise", new Rect2(r.Position.X + 4, r.End.Y - 21, breit - 12, 19), HorizontalAlignment.Center);
            if (braucht > 0) Marke(f, r.Position + new Vector2(14, 12), $"{Zahl(braucht)}×");
        }
    }

    private void Stapel(Control c, Rect2 r, string ware, int menge)
    {
        var voll = menge <= 0 ? 0 : Math.Clamp((int)Math.Ceiling(6.0 * menge / Math.Max(1, Grenze)), 1, 6);
        var kw = r.Size.X / 3;
        var kh = r.Size.Y / 3.2f;
        var plaetze = new[] { (0f, 0f), (1f, 0f), (2f, 0f), (0.5f, 1f), (1.5f, 1f), (1f, 2f) };
        for (var i = 0; i < plaetze.Length; i++)
        {
            var (px, py) = plaetze[i];
            var k = new Rect2(r.Position.X + px * kw + 1, r.End.Y - (py + 1) * kh + 1, kw - 2, kh - 2);
            if (i >= voll) c.DrawRect(k, new Color(1, 0.9f, 0.7f, 0.16f), false, 1.5f);
            else if (IstSack(ware)) Sack(c, k);
            else Kiste(c, k);
        }
    }

    private static void Kiste(CanvasItem c, Rect2 k)
    {
        Brett(c, k, new Color(1.7f, 1.35f, 0.95f), 1.5f);
        c.DrawLine(k.Position + new Vector2(2, 2), k.End - new Vector2(2, 2), new Color(Umriss, 0.6f), 1.5f, true);
    }

    private static void Sack(CanvasItem c, Rect2 k)
    {
        Vector2 P(float x, float y) => k.Position + new Vector2(x * k.Size.X, y * k.Size.Y);
        var form = new[] { P(0.3f, 0), P(0.7f, 0), P(0.62f, 0.2f), P(0.95f, 0.55f), P(0.92f, 1), P(0.08f, 1), P(0.05f, 0.55f), P(0.38f, 0.2f) };
        c.DrawColoredPolygon(form, new Color(0.66f, 0.55f, 0.38f));
        c.DrawPolyline(form.Append(form[0]).ToArray(), Umriss, 1.5f, true);
        c.DrawLine(P(0.36f, 0.22f), P(0.64f, 0.22f), Umriss, 2f);
        for (var i = 0; i < 3; i++) c.DrawLine(P(0.66f + i * 0.08f, 0.55f), P(0.56f + i * 0.08f, 0.9f), new Color(Umriss, 0.45f), 1f, true);
    }

    /// <summary>Kleines Pergamentschild mit „2×“: so viel braucht die gezeigte Ware je Stück.</summary>
    private void Marke(Control f, Vector2 mitte, string text)
    {
        Zeichenfeld(f, new Rect2(mitte - new Vector2(15, 12), new Vector2(30, 24)), c =>
        {
            Blatt(c, new Rect2(Vector2.Zero, c.Size), Colors.White, 1.5f);
            c.DrawRect(new Rect2(Vector2.Zero, c.Size).Grow(1.5f), Gold, false, 2f);
        });
        Schild(f, text, "TischZahl", new Rect2(mitte - new Vector2(15, 12), new Vector2(30, 24)), HorizontalAlignment.Center, 16);
    }

    // ── Werkstatt ───────────────────────────────────────────────────────────

    private void Werkstatt(Control f, float haus, float oben, float boden)
    {
        var leute = Leute.OrderBy(z => z.Nummer).ToList();
        var n = Math.Max(Haus.Plaetze, leute.Count);
        if (n == 0) return;
        var breit = Math.Min(236f, (haus - 60) / n);
        var x0 = (haus - n * breit) / 2;
        var platte = oben + (Eng ? 82 : 102);
        var seite = Eng ? 66 : 82;
        for (var i = 0; i < n; i++)
        {
            var x = x0 + i * breit;
            var z = i < leute.Count ? leute[i] : null;
            var gewaehlt = z is not null && Gewaehlt.Contains(z.Nummer);
            var mitte = x + breit / 2;
            Zeichenfeld(f, new Rect2(x, oben, breit, boden - oben), c =>
            {
                var py = platte - oben;
                Brett(c, new Rect2(22, py + 20, 12, c.Size.Y - py - 20), new Color(0.95f, 0.8f, 0.65f));
                Brett(c, new Rect2(breit - 34, py + 20, 12, c.Size.Y - py - 20), new Color(0.95f, 0.8f, 0.65f));
                Brett(c, new Rect2(10, py, breit - 20, 24), new Color(1.3f, 1.08f, 0.85f));
                if (gewaehlt) Rahmenlinie(c, new Rect2(5, 3, breit - 10, c.Size.Y - 6), Gold, 3f);
            });
            if (z is null)
            {
                Schild(f, "freier Platz", "TischSpalte", new Rect2(x + 10, platte - 34, breit - 20, 24), HorizontalAlignment.Center);
                continue;
            }
            Arbeiterkopf(f, z, new Vector2(x + 18, platte - seite - 6), seite);
            var gross = Eng ? 46 : 58;
            var radius = gross * 0.74f;
            var rad = new Vector2(x + breit - 22 - radius, platte - radius - 4);
            var steht = Hindernis(z.Ware) is not null;
            var anteil = (float)Fortschritt(z.Ware);
            Zeichenfeld(f, new Rect2(rad - new Vector2(radius + 6, radius + 6), new Vector2(radius + 6, radius + 6) * 2), c =>
            {
                var m = c.Size / 2;
                c.DrawCircle(m, radius + 2, new Color(0.14f, 0.09f, 0.055f), true, -1, true);
                c.DrawArc(m, radius, 0, Mathf.Tau, 64, Umriss, 8f, true);
                c.DrawArc(m, radius, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * (steht ? 1 : anteil), 64, steht ? Rot : Gold, 5f, true);
            });
            Warenplatz(f, z.Ware, rad - new Vector2(gross, gross) / 2, gross);
            Schild(f, Rufname(z), "TischDunkelText", new Rect2(x + 16, platte + 1, breit * 0.42f, 22), groesse: 18);
            if (Passt(z.Ware, breit * 0.55f - 16, Kleinste)) // sonst reicht das Bild darüber, gekürzt stünde dort Unsinn
                Schild(f, z.Ware, "TischDunkelLeise", new Rect2(x + breit * 0.45f, platte + 1, breit * 0.55f - 16, 22), HorizontalAlignment.Right);
            var unten = platte + 28;
            if (steht && FehlendeZutat(z.Ware) is { } fehlt)
            {
                Fehlzutat(f, fehlt, new Vector2(mitte - 46, unten), 26);
                Schild(f, "steht", "TischLageSchlecht", new Rect2(mitte - 4, unten, 70, 26), groesse: 18);
            }
            else Schild(f, steht ? "Lager voll" : $"{Zahl(anteil * 100)} %", steht ? "TischLageSchlecht" : "TischZahl",
                new Rect2(x + 34, unten, breit - 68, 24), HorizontalAlignment.Center, 18);
        }
    }

    // ── Gewölbe ─────────────────────────────────────────────────────────────

    private void Gewoelbe(Control f, float haus, float oben, float h)
    {
        var waren = Waren;
        var gezeigt = Gezeigt;
        var rezept = Rezept(gezeigt);
        var breit = Math.Min(150f, (haus - 8) / waren.Count);
        var x0 = (haus - waren.Count * breit) / 2;
        var hoch = h - oben - 6;
        for (var i = 0; i < waren.Count; i++)
        {
            var ware = waren[i];
            var zielbar = Gewaehlt.Count > 0;
            var voll = Voll(ware);
            var zelle = Zielfeld(f, ware, new Rect2(x0 + i * breit, oben + 2, breit, hoch),
                c => Nische(c, voll ? Rot : ware == gezeigt ? Gold : zielbar ? new Color(Gold, 0.55f) : null));
            var lang = !Passt(ware, breit - 20, Kleinste);
            var seite = (Eng ? 50 : 60) - (lang ? 16 : 0);
            var y = Eng ? 18f : 26f;
            Warenplatz(zelle, ware, new Vector2((breit - seite) / 2, y), seite);
            y += seite + 2;
            var nameHoch = lang ? 42f : 22f;
            Schild(zelle, ware, "TischDunkelText", new Rect2(10, y, breit - 20, nameHoch), HorizontalAlignment.Center, lang ? Kleinste : 18, umbruch: lang);
            y += nameHoch;
            Vorratsbalken(zelle, ware, new Rect2(16, y + 3, breit - 32, 10));
            Schild(zelle, $"{Zahl(Menge(ware))}/{Zahl(Grenze)}", "TischDunkelText", new Rect2(12, y + 16, breit * 0.40f - 10, 24),
                groesse: 17, farbe: voll ? HellRot : null);
            Gewinnschild(zelle, ware, new Rect2(breit * 0.38f, y + 16, breit * 0.62f - 9, 24), groesse: 17);
            Hauptstern(zelle, ware, new Vector2(10, 10), 30);
            if (voll) Siegel(zelle, new Vector2(breit - 42, 8), 32);
            else if (Steht(ware) && FehlendeZutat(ware) is { } fehlt)
            {
                Fehlzutat(zelle, fehlt, new Vector2(breit - 42, 12), 30);
            }
            if (rezept.TryGetValue(ware, out var n)) Marke(zelle, new Vector2(breit / 2 - seite / 2 - 2, (Eng ? 18 : 26) + seite - 6), $"{Zahl(n)}×");
        }
    }

    /// <summary>Eine Nische mit Steinbogen; <paramref name="rand"/>: Farbe des Auswahlrands (null: keiner).</summary>
    private static void Nische(Control c, Color? rand)
    {
        float b = c.Size.X, h = c.Size.Y;
        const float Kaempfer = 34f;
        var mitte = new Vector2(b / 2, Kaempfer);
        Vector2 Bogen(float rx, float ry, float a) => mitte + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
        var innen = new List<Vector2> { new(8, h) };
        for (var i = 0; i <= 16; i++) innen.Add(Bogen(b / 2 - 8, Kaempfer - 8, Mathf.Pi + Mathf.Pi * i / 16));
        innen.Add(new Vector2(b - 8, h));
        c.DrawColoredPolygon(innen.ToArray(), new Color(0.2f, 0.13f, 0.08f));
        // Bogensteine
        const int Steinzahl = 7;
        for (var i = 0; i < Steinzahl; i++)
        {
            float a0 = Mathf.Pi + Mathf.Pi * i / Steinzahl, a1 = Mathf.Pi + Mathf.Pi * (i + 1) / Steinzahl;
            var stein = new[] { Bogen(b / 2 - 1, Kaempfer - 1, a0), Bogen(b / 2 - 1, Kaempfer - 1, a1), Bogen(b / 2 - 9, Kaempfer - 9, a1), Bogen(b / 2 - 9, Kaempfer - 9, a0) };
            var u = 0.02f + i % 5 * 0.14f;
            c.DrawPolygon(stein, Enumerable.Repeat(Colors.White, 4).ToArray(), new[] { new Vector2(u, 0.1f), new Vector2(u + 0.09f, 0.1f), new Vector2(u + 0.09f, 0.9f), new Vector2(u, 0.9f) }, Steine);
            c.DrawPolyline(stein.Append(stein[0]).ToArray(), Umriss, 1.6f, true);
        }
        // Pfosten
        foreach (var x in new[] { 1f, b - 9 })
            for (var y = Kaempfer; y < h; y += 24)
            {
                var r = new Rect2(x, y, 8, Math.Min(24, h - y));
                c.DrawTextureRectRegion(Steine, r, new Rect2(30 + (int)y % 4 * 180, 6, 44, 44));
                c.DrawRect(r, Umriss, false, 1.5f);
            }
        if (rand is { } farbe) c.DrawPolyline(innen.ToArray(), farbe, 3f, true);
    }

    // ── Hof ─────────────────────────────────────────────────────────────────

    private void Hof(Control f, float x, float breit, float h)
    {
        var y = 6f;
        Platzschild(f, new Vector2(x + 34, y));
        y += 50;
        var karren = Haus.Karren;
        var bild = FensterStil.Thema.GetIcon(karren.Count > 0 && karren[0].Daten.Sorten > 1 ? "pferdekarren" : "handkarren", "TischBild");
        var hoch = Eng ? 110f : 150f;
        Setzen(f, new TextureRect
        {
            Texture = bild, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = TextureFilterEnum.LinearWithMipmaps, MouseFilter = MouseFilterEnum.Ignore,
        }, new Rect2(x + 10, y, breit - 20, hoch));
        y += hoch;
        var frei = karren.Count(k => k.Zustand == KarrenZustand.AmBetrieb);
        Schild(f, karren.Count == 0 ? "Kein Karren" : $"Karren am Haus: {frei}/{karren.Count}", "TischDunkelLeise", new Rect2(x, y, breit, 22), HorizontalAlignment.Center);
        y += 26;
        KarrenKnopf(f, new Rect2(x + 6, y, breit - 12, 42));
        y += Eng ? 54 : 62;
        Regale(f, new Rect2(x + 6, y, breit - 12, 42), mitBild: false);
        y += 52;
        var sonst = Sonst;
        if (sonst.Count == 0 || y > h - 80) return;
        Schild(f, "Sonst im Lager", "TischDunkelLeise", new Rect2(x, y, breit, 20), HorizontalAlignment.Center);
        for (var i = 0; i < Math.Min(sonst.Count, 4); i++)
        {
            var px = x + 8 + i * 46;
            Warenplatz(f, sonst[i], new Vector2(px, y + 22), 34);
            Schild(f, Zahl(Menge(sonst[i])), "TischDunkelText", new Rect2(px - 4, y + 56, 42, 20), HorizontalAlignment.Center, 16);
        }
    }
}
