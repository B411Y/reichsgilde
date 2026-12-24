using Godot;

namespace Reichsgilde;

/// <summary>
/// Entwurf H: die Zustandstafel. Drei Aushänge „Steht“, „Läuft“, „Ruht“ (niemand daran); jede Ware hängt dort, wo sie gerade ist, mit Bestand,
/// Gewinn und Arbeitern. Darunter das Vorratsbrett mit den Zutaten. Was Aufmerksamkeit braucht, steht ganz links.
/// </summary>
public partial class EntwurfZustandstafel : LagerEntwurf
{
    protected override string Hilfetext => "Links steht, was stockt, in der Mitte, was läuft, rechts, woran niemand arbeitet. Arbeiter anklicken, dann eine Karte.";

    protected override void Zeichnen(Control f, float b, float h)
    {
        var waren = Waren.OrderByDescending(x => x == Haus.Produkt).ToList();
        var fuss = Eng ? 100f : 112f;
        var hoch = h - fuss - 8;
        var breit = (b - 20) / 3;
        var spalten = new (string Titel, Color Band, List<string> Liste)[]
        {
            ("Steht", new Color(0.6f, 0.13f, 0.09f), waren.Where(Steht).ToList()),
            ("Läuft", new Color(0.27f, 0.42f, 0.16f), waren.Where(x => Daran(x) > 0 && !Steht(x)).ToList()),
            ("Ruht", new Color(0.36f, 0.31f, 0.26f), waren.Where(x => Daran(x) == 0).ToList()),
        };
        for (var i = 0; i < spalten.Length; i++) Aushang(f, new Rect2(i * (breit + 10), 0, breit, hoch), spalten[i].Titel, spalten[i].Band, spalten[i].Liste);
        Vorratsbrett(f, new Rect2(0, hoch + 8, b, fuss));
    }

    private void Aushang(Control f, Rect2 r, string titel, Color band, List<string> liste)
    {
        Zeichenfeld(f, r, c =>
        {
            Brett(c, new Rect2(Vector2.Zero, c.Size), new Color(0.82f, 0.68f, 0.55f), 3f);
            var fahne = new[] { new Vector2(10, 6), new Vector2(c.Size.X - 10, 6), new Vector2(c.Size.X - 22, 21), new Vector2(c.Size.X - 10, 36), new Vector2(10, 36), new Vector2(22, 21) };
            c.DrawColoredPolygon(fahne, band);
            c.DrawPolyline(fahne.Append(fahne[0]).ToArray(), Umriss, 2f, true);
        });
        Schild(f, $"{titel}  {Zahl(liste.Count)}", "TischDunkelText", new Rect2(r.Position.X + 24, r.Position.Y + 7, r.Size.X - 48, 28), HorizontalAlignment.Center, 22);
        if (liste.Count == 0)
            Schild(f, titel == "Steht" ? "nichts stockt" : titel == "Läuft" ? "nichts läuft" : "alle Waren besetzt", "TischDunkelLeise",
                new Rect2(r.Position.X + 8, r.Position.Y + 60, r.Size.X - 16, 24), HorizontalAlignment.Center, 18);
        var platz = r.Size.Y - 48;
        var karte = liste.Count == 0 ? 0 : Math.Min(Eng ? 80f : 92f, (platz - 4 * liste.Count) / liste.Count);
        for (var i = 0; i < liste.Count; i++)
            Karte(f, liste[i], new Rect2(r.Position.X + 8, r.Position.Y + 44 + i * (karte + 4), r.Size.X - 16, karte), titel == "Steht");
    }

    private void Karte(Control f, string ware, Rect2 r, bool stockt)
    {
        var zielbar = Gewaehlt.Count > 0;
        var zelle = Zielfeld(f, ware, r, c =>
        {
            Blatt(c, new Rect2(Vector2.Zero, c.Size), new Color(0.97f, 0.93f, 0.84f), 2f);
            if (stockt) c.DrawRect(new Rect2(0, 0, 6, c.Size.Y), Rot);
            if (ware == Gezeigt) Rahmenlinie(c, new Rect2(Vector2.Zero, c.Size).Grow(-2), Gold, 3f);
            else if (zielbar) c.DrawRect(new Rect2(Vector2.Zero, c.Size).Grow(-2), new Color(0.6f, 0.42f, 0.14f, 0.55f), false, 2f);
        });
        float w = r.Size.X, hoch = r.Size.Y;
        if (hoch < 42 && Daran(ware) == 0)
        {
            // Sehr viele Karten (niemand arbeitet, sieben Waren): eine Zeile, Bild, Name, Bestand, Gewinn, Stern
            Warenplatz(zelle, ware, new Vector2(10, 2), (int)hoch - 4);
            Schild(zelle, ware, "TischName", new Rect2(hoch + 14, 0, 140, hoch), groesse: 18);
            Schild(zelle, $"{Zahl(Menge(ware))}/{Zahl(Grenze)}", "TischZahl", new Rect2(w - 176, 0, 56, hoch), HorizontalAlignment.Right,
                farbe: Voll(ware) ? new Color(0.55f, 0.07f, 0.04f) : null);
            Gewinnschild(zelle, ware, new Rect2(w - 116, 2, 82, hoch - 4), hell: true);
            Hauptstern(zelle, ware, new Vector2(w - 30, (hoch - 24) / 2), 24);
            return;
        }
        var klein = hoch < 62;
        var seite = (int)Math.Min(58, hoch - 10);
        Warenplatz(zelle, ware, new Vector2(12, (hoch - seite) / 2), seite);
        var x = 12 + seite + 10f;
        var yName = klein ? 0f : 4f;
        Hauptstern(zelle, ware, new Vector2(w - (klein ? 26 : 32), 3), klein ? 22 : 28);
        Schild(zelle, ware, "TischName", new Rect2(x, yName, w - x - (klein ? 100 : 116), 24), groesse: klein ? 18 : 20);
        Gewinnschild(zelle, ware, new Rect2(w - (klein ? 100 : 116), yName, klein ? 72 : 80, 24), hell: true);
        var yBestand = klein ? hoch - 22 : 32f;
        Vorratsbalken(zelle, ware, new Rect2(x, yBestand + 7, 66, 10));
        Schild(zelle, $"{Zahl(Menge(ware))}/{Zahl(Grenze)}", "TischZahl", new Rect2(x + 72, yBestand, 64, 22),
            farbe: Voll(ware) ? new Color(0.55f, 0.07f, 0.04f) : null);
        if (!klein)
        {
            var yUnten = hoch - 26;
            if (stockt)
            {
                if (FehlendeZutat(ware) is { } fehlt && !Voll(ware))
                {
                    Warenplatz(zelle, fehlt, new Vector2(x, yUnten - 2), 24);
                    Zeichenfeld(zelle, new Rect2(x, yUnten - 2, 24, 24), c => Kreuz(c, c.Size / 2, 7));
                    Schild(zelle, $"{fehlt} fehlt", "TischLageSchlecht", new Rect2(x + 30, yUnten - 2, 110, 24), groesse: 17);
                }
                else
                {
                    Siegel(zelle, new Vector2(x, yUnten - 2), 24);
                    Schild(zelle, "Lager voll", "TischLageSchlecht", new Rect2(x + 30, yUnten - 2, 110, 24), groesse: 17);
                }
            }
            else if (Daran(ware) > 0) Stueckbalken(zelle, ware, new Rect2(x, yUnten + 6, 136, 8));
        }
        var daran = Leute.Where(z => z.Ware == ware).OrderBy(z => z.Nummer).ToList();
        var kopf = klein ? (int)Math.Min(24, hoch - 26) : 30;
        for (var k = 0; k < daran.Count; k++)
        {
            var px = w - (daran.Count - k) * (kopf + 8) - 2;
            Arbeiterkopf(zelle, daran[k], new Vector2(px, hoch - kopf - (klein ? 8 : 10)), kopf);
        }
    }

    private void Vorratsbrett(Control f, Rect2 r)
    {
        var zutaten = Rohstoffe;
        var gezeigt = Rezept(Gezeigt);
        var seite = Eng ? 38 : 46;
        var yBild = r.Position.Y + 8;
        var brett = 8 + seite + 24f; // unter den Zahlen, über den Namen
        Zeichenfeld(f, r, c =>
        {
            Brett(c, new Rect2(0, 0, c.Size.X, c.Size.Y), new Color(0.7f, 0.58f, 0.46f), 3f);
            Brett(c, new Rect2(8, brett, c.Size.X - 16, 8), new Color(1.4f, 1.15f, 0.9f));
        });
        var sonst = Sonst.Take(2).ToList();
        var breit = Math.Min(106f, (660f - sonst.Count * 92) / Math.Max(1, zutaten.Count));
        for (var i = 0; i < zutaten.Count; i++)
        {
            var z = zutaten[i];
            var x = r.Position.X + 14 + i * breit;
            var rot = Gebraucht(z) || (Menge(z) == 0 && Knapp(z));
            var ort = new Vector2(x + (breit - seite) / 2, yBild);
            Warenplatz(f, z, ort, seite);
            if (gezeigt.ContainsKey(z)) Zeichenfeld(f, new Rect2(ort, new Vector2(seite, seite)), c => c.DrawRect(new Rect2(Vector2.Zero, c.Size).Grow(3), Gold, false, 3f));
            Schild(f, $"{Zahl(Menge(z))}/{Zahl(Grenze)}", "TischDunkelText", new Rect2(x, yBild + seite + 1, breit - 4, 22), HorizontalAlignment.Center, 18,
                rot ? HellRot : null);
            Schild(f, z, "TischDunkelLeise", new Rect2(x, r.End.Y - 22, breit - 2, 20), HorizontalAlignment.Center);
        }
        var rechts = r.Position.X + 14 + Math.Max(zutaten.Count, 1) * breit + 8;
        foreach (var z in sonst)
        {
            Warenplatz(f, z, new Vector2(rechts + 22, yBild), seite);
            Schild(f, Zahl(Menge(z)), "TischDunkelText", new Rect2(rechts, yBild + seite + 1, 90, 22), HorizontalAlignment.Center, 18);
            Schild(f, $"{z} (sonst)", "TischDunkelLeise", new Rect2(rechts, r.End.Y - 22, 90, 20), HorizontalAlignment.Center);
            rechts += 92;
        }
        Platzschild(f, new Vector2(r.End.X - 436, r.Position.Y + 8));
        Regale(f, new Rect2(r.End.X - 300, r.Position.Y + 6, 290, 40));
        var karren = Haus.Karren;
        Schild(f, karren.Count == 0 ? "Kein Karren" : $"Karren am Haus: {karren.Count(k => k.Zustand == Core.Wirtschaft.KarrenZustand.AmBetrieb)}/{karren.Count}",
            "TischDunkelLeise", new Rect2(r.End.X - 436, r.Position.Y + 48, 196, 20), groesse: 17);
        if (Warnung()?.Knopf != "Karren schicken") KarrenKnopf(f, new Rect2(r.End.X - 190, r.Position.Y + 50, 180, 34));
    }
}
