using Godot;

namespace Reichsgilde;

/// <summary>
/// Entwurf F: der Rechentisch. Ein Rechentuch mit einer Zeile je Ware und einer Spalte je Zutat; die Rechenpfennige zeigen, wie viel je Stück
/// nötig ist (rot: reicht nicht), darüber der Vorrat. Alles steht gleichzeitig da, auch bei sieben Waren und vier Arbeitern.
/// </summary>
public partial class EntwurfRechentisch : LagerEntwurf
{
    private const float XStern = 30, XWare = 66, XZutat = 290, XLager = 772, XGewinn = 928, XWer = 1006, ZutatPlatz = 470;

    protected override string Hilfetext => "Zeile: Ware. Spalte: Zutat, oben der Vorrat, in den Feldern die Menge je Stück. Arbeiter anklicken, dann die Zeile.";

    protected override void Zeichnen(Control f, float b, float h)
    {
        var waren = Waren;
        var zutaten = Zutaten;
        var gezeigt = Gezeigt;
        var rezeptGezeigt = Rezept(gezeigt);
        var tuch = h - 54;
        Setzen(f, new PergamentBlatt { MouseFilter = MouseFilterEnum.Ignore }, new Rect2(0, 0, b, tuch));
        var zb = Math.Min(76f, ZutatPlatz / Math.Max(1, zutaten.Count));
        var kopfHoch = Eng ? 100f : 110f;
        var rh = Math.Min(62f, (tuch - kopfHoch - 16) / waren.Count);

        // Kopf: Zutaten mit Vorrat
        for (var i = 0; i < zutaten.Count; i++)
        {
            var z = zutaten[i];
            var x = XZutat + i * zb;
            if (rezeptGezeigt.ContainsKey(z))
                Zeichenfeld(f, new Rect2(x + 3, 10, zb - 6, kopfHoch - 10), c =>
                {
                    c.DrawRect(new Rect2(Vector2.Zero, c.Size), new Color(Messing, 0.3f));
                    c.DrawRect(new Rect2(Vector2.Zero, c.Size), Gold, false, 2f);
                });
            var seite = Eng ? 30 : 36;
            Warenplatz(f, z, new Vector2(x + (zb - seite) / 2, 14), seite);
            var rot = Gebraucht(z) || (Menge(z) == 0 && Knapp(z));
            Schild(f, Zahl(Menge(z)), "TischName", new Rect2(x, 15 + seite, zb, 24), HorizontalAlignment.Center, 21,
                rot ? new Color(0.55f, 0.07f, 0.04f) : null);
            // Namen abwechselnd in zwei Höhen: So hat jeder zwei Spalten Breite („Schleifziegel“ bleibt ganz)
            var breit = Math.Min(2 * zb - 6, 140);
            Schild(f, z, "TischSpalte", new Rect2(x + (zb - breit) / 2, 38 + seite + i % 2 * 16, breit, 20), HorizontalAlignment.Center, Kleinste);
        }
        var yTitel = kopfHoch - 26; // Spaltentitel über der Linie, „Vorrat“ neben den Vorratszahlen
        Schild(f, "Ware", "TischSpalte", new Rect2(XWare, yTitel, 120, 26));
        Schild(f, "Vorrat", "TischSpalte", new Rect2(XZutat - 92, 15f + (Eng ? 30 : 36), 82, 26), HorizontalAlignment.Right);
        Schild(f, "Lager", "TischSpalte", new Rect2(XLager, yTitel, 120, 26), HorizontalAlignment.Center);
        Schild(f, "Gewinn", "TischSpalte", new Rect2(XGewinn - 10, yTitel, 80, 26), HorizontalAlignment.Right);
        Schild(f, "Wer", "TischSpalte", new Rect2(XWer, yTitel, 130, 26), HorizontalAlignment.Center);
        Zeichenfeld(f, new Rect2(24, kopfHoch + 2, b - 48, 3), c => c.DrawLine(Vector2.Zero, new Vector2(c.Size.X, 0), Linien, 2.5f));

        for (var j = 0; j < waren.Count; j++)
        {
            var ware = waren[j];
            var y = kopfHoch + 6 + j * rh;
            var zielbar = Gewaehlt.Count > 0;
            var zeile = Zielfeld(f, ware, new Rect2(22, y, b - 44, rh), c =>
            {
                if (ware == gezeigt)
                {
                    c.DrawRect(new Rect2(Vector2.Zero, c.Size).Grow(-1), new Color(Messing, 0.3f));
                    c.DrawRect(new Rect2(Vector2.Zero, c.Size).Grow(-2), Gold, false, 2.5f);
                }
                else if (zielbar) c.DrawRect(new Rect2(Vector2.Zero, c.Size).Grow(-2), new Color(0.6f, 0.42f, 0.14f, 0.45f), false, 1.5f);
                c.DrawLine(new Vector2(4, c.Size.Y - 0.5f), new Vector2(c.Size.X - 4, c.Size.Y - 0.5f), new Color(Linien, 0.35f), 1.2f);
            });
            var st = (int)Math.Min(30, rh - 8);
            Hauptstern(zeile, ware, new Vector2(XStern - 22, (rh - st) / 2), st);
            var seite = (int)Math.Min(44, rh - 6);
            Warenplatz(zeile, ware, new Vector2(XWare - 22, (rh - seite) / 2), seite);
            var nx = XWare - 22 + seite + 10;
            var arbeitet = Daran(ware) > 0;
            Schild(zeile, ware, "TischName", new Rect2(nx, arbeitet ? 0 : 2, XZutat - 22 - nx - 8, arbeitet ? rh - 12 : rh - 4), groesse: 20);
            if (arbeitet) Stueckbalken(zeile, ware, new Rect2(nx, rh - 13, 130, 7));

            var rezept = Rezept(ware);
            for (var i = 0; i < zutaten.Count; i++)
            {
                var x = XZutat - 22 + i * zb;
                if (rezept.TryGetValue(zutaten[i], out var n)) Pfennige(zeile, new Vector2(x + zb / 2, rh / 2), n, Menge(zutaten[i]) < n);
                else Zeichenfeld(zeile, new Rect2(x + zb / 2 - 3, rh / 2 - 3, 6, 6), c => c.DrawCircle(c.Size / 2, 2.2f, new Color(Linien, 0.35f), true, -1, true));
            }
            var voll = Voll(ware);
            Vorratsbalken(zeile, ware, new Rect2(XLager - 22 + 4, rh / 2 - 6, 64, 12));
            Schild(zeile, $"{Zahl(Menge(ware))}/{Zahl(Grenze)}", "TischZahl", new Rect2(XLager - 22 + 74, 2, 66, rh - 4),
                farbe: voll ? new Color(0.55f, 0.07f, 0.04f) : null);
            if (voll) Siegel(zeile, new Vector2(XLager - 22 - 20, (rh - 26) / 2), 26);
            Gewinnschild(zeile, ware, new Rect2(XGewinn - 22 - 14, 2, 80, rh - 4), hell: true);
            var daran = Leute.Where(z => z.Ware == ware).OrderBy(z => z.Nummer).ToList();
            var kopfSeite = (int)Math.Min(28, rh - 10);
            for (var k = 0; k < daran.Count; k++)
                Arbeiterkopf(zeile, daran[k], new Vector2(XWer - 22 + k * (kopfSeite + 6), (rh - kopfSeite - 6) / 2), kopfSeite);
        }

        // Fuß auf Holz: Platz, Regale, Karren
        var unten = tuch + 8;
        Platzschild(f, new Vector2(4, unten + 2));
        Regale(f, new Rect2(132, unten, 250, 42));
        var sonst = Sonst;
        if (sonst.Count > 0)
        {
            Schild(f, "Sonst im Lager:", "TischDunkelLeise", new Rect2(404, unten, 116, 42), HorizontalAlignment.Right);
            for (var i = 0; i < Math.Min(sonst.Count, 4); i++)
            {
                Warenplatz(f, sonst[i], new Vector2(530 + i * 80, unten + 4), 34);
                Schild(f, Zahl(Menge(sonst[i])), "TischDunkelText", new Rect2(568 + i * 80, unten, 40, 42), groesse: 18);
            }
        }
        var karren = Haus.Karren;
        Schild(f, karren.Count == 0 ? "Kein Karren" : $"Karren am Haus: {karren.Count(k => k.Zustand == Core.Wirtschaft.KarrenZustand.AmBetrieb)}/{karren.Count}",
            "TischDunkelText", new Rect2(b - 420, unten, 220, 42), HorizontalAlignment.Right);
        if (Warnung()?.Knopf != "Karren schicken") KarrenKnopf(f, new Rect2(b - 190, unten, 186, 42));
    }

    /// <summary>Rechenpfennige: ein kleiner Stapel mit der Zahl; rot, wenn der Vorrat nicht reicht.</summary>
    private void Pfennige(Control eltern, Vector2 mitte, int zahl, bool fehlt)
    {
        var r = Eng ? 12f : 14f;
        Zeichenfeld(eltern, new Rect2(mitte - new Vector2(r + 6, r + 6), new Vector2(r + 6, r + 6) * 2), c =>
        {
            var m = c.Size / 2;
            for (var i = Math.Min(zahl, 4) - 1; i >= 0; i--)
            {
                var p = m + new Vector2(i * 1.5f, i * 2.5f) - new Vector2(0.75f, 1.5f) * (Math.Min(zahl, 4) - 1);
                c.DrawCircle(p, r + 1.5f, Umriss, true, -1, true);
                c.DrawCircle(p, r, fehlt ? Rot : new Color(0.93f, 0.74f, 0.36f), true, -1, true);
                c.DrawArc(p, r - 3.5f, 0, Mathf.Tau, 24, fehlt ? new Color(0.45f, 0.08f, 0.05f) : new Color(0.62f, 0.44f, 0.16f), 1.2f, true);
            }
        });
        var oben = mitte - new Vector2(0.75f, 1.5f) * (Math.Min(zahl, 4) - 1);
        Schild(eltern, Zahl(zahl), "TischName", new Rect2(oben - new Vector2(r, r), new Vector2(r, r) * 2), HorizontalAlignment.Center, 18,
            fehlt ? new Color(1f, 0.93f, 0.85f) : null);
    }
}
