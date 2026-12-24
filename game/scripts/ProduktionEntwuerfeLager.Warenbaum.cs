using Godot;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Entwurf E: der Warenbaum. Links jede Zutat mit ihrem Vorrat, rechts jede Ware; Seile zeigen, was in was steckt. Fehlt etwas, ist das Seil rot,
/// so sieht man, wo es klemmt. Die Arbeiter hängen rechts an der Ware, die sie machen.
/// </summary>
public partial class EntwurfWarenbaum : LagerEntwurf
{
    private const float LinksBreit = 250, WareX = 596, WareBreit = 364, LeuteX = 970;

    protected override string Hilfetext => "Links die Zutaten, rechts die Waren; die Seile zeigen, was in was steckt. Arbeiter anklicken, dann die Ware.";

    protected override void KopfZusatz(HBoxContainer kopf) => KarrenImKopf(kopf);

    protected override void Zeichnen(Control f, float b, float h)
    {
        var waren = Waren;
        var zutaten = Zutaten;
        var sonst = Sonst;
        var gezeigt = Gezeigt;
        const float Fuss = 50;
        var zeilenZ = zutaten.Count + sonst.Count;
        var hz = Math.Min(Eng ? 58f : 66f, (h - Fuss - 4) / Math.Max(1, zeilenZ));
        var hw = Math.Min(Eng ? 63f : 72f, h / waren.Count);
        var wareOben = Math.Max(0, (h - hw * waren.Count) / 2);
        float ZutatY(int i) => 2 + i * hz + hz / 2;
        float WareY(int j) => wareOben + j * hw + hw / 2;

        // Seile hinter den Feldern
        var seile = new List<(Vector2 Von, Vector2 Nach, int Menge, bool Fehlt, bool Hell)>();
        for (var j = 0; j < waren.Count; j++)
        {
            var zu = Rezept(waren[j]).Keys.OrderBy(z => zutaten.IndexOf(z)).ToList();
            var abstand = zu.Count > 1 ? Math.Min(18f, (hw - 14) / (zu.Count - 1)) : 0;
            for (var k = 0; k < zu.Count; k++)
            {
                var n = Rezept(waren[j])[zu[k]];
                var ziel = new Vector2(WareX, WareY(j) + (k - (zu.Count - 1) / 2f) * abstand);
                seile.Add((new Vector2(LinksBreit, ZutatY(zutaten.IndexOf(zu[k]))), ziel, n, Menge(zu[k]) < n, waren[j] == gezeigt));
            }
        }
        Zeichenfeld(f, new Rect2(0, 0, b, h), c =>
        {
            foreach (var s in seile.OrderBy(s => s.Hell ? 2 : s.Fehlt ? 1 : 0))
            {
                var p = Kurve(s.Von, s.Nach);
                var farbe = s.Hell ? s.Fehlt ? HellRot : Gold : s.Fehlt ? new Color(Rot, 0.9f) : new Color(0.8f, 0.64f, 0.4f, 0.78f);
                var dick = s.Hell ? 4.5f : s.Fehlt ? 3f : 2.5f;
                c.DrawPolyline(p, new Color(Umriss, s.Hell || s.Fehlt ? 0.9f : 0.6f), dick + 3f, true);
                c.DrawPolyline(p, farbe, dick, true);
            }
        });
        // Mengen an den Seilenden, abwechselnd versetzt, damit sie sich nie decken
        var nummer = 0;
        foreach (var s in seile)
        {
            var mitte = new Vector2(s.Nach.X - (nummer++ % 2 == 0 ? 20 : 40), 0);
            mitte.Y = PunktBeiX(Kurve(s.Von, s.Nach), mitte.X);
            Zeichenfeld(f, new Rect2(mitte - new Vector2(10, 10), new Vector2(20, 20)), c =>
            {
                c.DrawCircle(c.Size / 2, 10, Umriss, true, -1, true);
                c.DrawCircle(c.Size / 2, 8.5f, s.Fehlt ? Rot : s.Hell ? Messing : new Color(0.55f, 0.41f, 0.22f), true, -1, true);
            });
            Schild(f, Zahl(s.Menge), "TischDunkelText", new Rect2(mitte - new Vector2(10, 11), new Vector2(20, 21)), HorizontalAlignment.Center, 15);
        }

        ZutatenLinks(f, zutaten, hz, gezeigt);
        SonstLinks(f, sonst, zutaten.Count, hz);
        for (var j = 0; j < waren.Count; j++)
            WareRechts(f, waren[j], new Rect2(WareX, wareOben + j * hw + 2, WareBreit, hw - 4), waren[j] == gezeigt);
        LeuteRechts(f, waren, wareOben, hw);

        Platzschild(f, new Vector2(4, h - 40));
        Regale(f, new Rect2(150, h - 44, 190, 42), mitBild: false);
    }

    private static Vector2[] Kurve(Vector2 von, Vector2 nach)
    {
        var p = new Vector2[41];
        Vector2 b = von + new Vector2(150, 0), c = nach - new Vector2(170, 0);
        for (var i = 0; i <= 40; i++)
        {
            var t = i / 40f;
            var u = 1 - t;
            p[i] = von * (u * u * u) + b * (3 * u * u * t) + c * (3 * u * t * t) + nach * (t * t * t);
        }
        return p;
    }

    private static float PunktBeiX(Vector2[] kurve, float x)
    {
        for (var i = 1; i < kurve.Length; i++)
            if (kurve[i].X >= x) return Mathf.Lerp(kurve[i - 1].Y, kurve[i].Y, (x - kurve[i - 1].X) / Math.Max(0.001f, kurve[i].X - kurve[i - 1].X));
        return kurve[^1].Y;
    }

    private void ZutatenLinks(Control f, List<string> zutaten, float hz, string gezeigt)
    {
        var rezept = Rezept(gezeigt);
        for (var i = 0; i < zutaten.Count; i++)
        {
            var z = zutaten[i];
            var eigene = Haus.Artdaten.Produkte.Contains(z);
            var menge = Menge(z);
            var braucht = rezept.ContainsKey(z);
            var rot = Gebraucht(z) || (menge == 0 && Knapp(z));
            var r = new Rect2(0, 2 + i * hz + 1, LinksBreit - 6, hz - 2);
            Zeichenfeld(f, r, c =>
            {
                Brett(c, new Rect2(Vector2.Zero, c.Size), eigene ? new Color(1.05f, 0.95f, 0.85f) : new Color(1.25f, 1.08f, 0.9f));
                if (rot) Rahmenlinie(c, new Rect2(Vector2.Zero, c.Size).Grow(-1.5f), Rot, 3f);
                else if (braucht) Rahmenlinie(c, new Rect2(Vector2.Zero, c.Size).Grow(-1.5f), Gold, 2.5f);
            });
            Zeichenfeld(f, new Rect2(LinksBreit - 8, r.GetCenter().Y - 7, 14, 14), c =>
            {
                c.DrawCircle(c.Size / 2, 6.5f, Umriss, true, -1, true);
                c.DrawCircle(c.Size / 2, 4f, Messing, true, -1, true);
            });
            var seite = (int)Math.Min(46, r.Size.Y - 8);
            Warenplatz(f, z, new Vector2(6, r.GetCenter().Y - seite / 2f), seite);
            var x = 6 + seite + 8;
            Schild(f, z, "TischDunkelText", new Rect2(x, r.Position.Y + 1, eigene ? 122 : LinksBreit - x - 16, r.Size.Y / 2), groesse: 18);
            if (eigene) Schild(f, "eigen", "TischDunkelLeise", new Rect2(LinksBreit - 62, r.Position.Y + 1, 48, r.Size.Y / 2), HorizontalAlignment.Right, 15);
            Vorratsbalken(f, z, new Rect2(x, r.Position.Y + r.Size.Y / 2 + 6, 90, 9));
            Schild(f, $"{Zahl(menge)}/{Zahl(Grenze)}", "TischDunkelText", new Rect2(x + 98, r.Position.Y + r.Size.Y / 2 - 2, LinksBreit - x - 112, r.Size.Y / 2 + 2),
                groesse: 17, farbe: rot || Voll(z) ? HellRot : null);
        }
    }

    private void SonstLinks(Control f, List<string> sonst, int ab, float hz)
    {
        for (var i = 0; i < sonst.Count; i++)
        {
            var y = 2 + (ab + i) * hz + 1;
            var seite = (int)Math.Min(40, hz - 10);
            Warenplatz(f, sonst[i], new Vector2(8, y + (hz - 2 - seite) / 2), seite);
            Schild(f, $"{sonst[i]}: {Zahl(Menge(sonst[i]))} (sonst)", "TischDunkelLeise", new Rect2(14 + seite, y, LinksBreit - 20 - seite, hz - 2));
        }
    }

    private void WareRechts(Control f, string ware, Rect2 r, bool gezeigt)
    {
        var voll = Voll(ware);
        var zielbar = Gewaehlt.Count > 0;
        var zelle = Zielfeld(f, ware, r, c =>
        {
            Brett(c, new Rect2(Vector2.Zero, c.Size), gezeigt ? new Color(1.6f, 1.35f, 1.05f) : new Color(1.2f, 1.02f, 0.85f));
            if (voll) Rahmenlinie(c, new Rect2(Vector2.Zero, c.Size).Grow(-1.5f), Rot, 3f);
            else if (gezeigt) Rahmenlinie(c, new Rect2(Vector2.Zero, c.Size).Grow(-1.5f), Gold, 3f);
            else if (zielbar) c.DrawRect(new Rect2(Vector2.Zero, c.Size).Grow(-2), new Color(Gold, 0.55f), false, 2f);
        });
        var hoch = r.Size.Y;
        Hauptstern(zelle, ware, new Vector2(8, (hoch - 30) / 2), 30);
        var seite = (int)Math.Min(54, hoch - 8);
        Warenplatz(zelle, ware, new Vector2(44, (hoch - seite) / 2f), seite);
        var x = 44 + seite + 10;
        Schild(zelle, ware, "TischDunkelText", new Rect2(x, 2, 160, hoch / 2 - 2), groesse: 19);
        Vorratsbalken(zelle, ware, new Rect2(x, hoch / 2 + 6, 80, 9));
        Schild(zelle, $"{Zahl(Menge(ware))}/{Zahl(Grenze)}", "TischDunkelText", new Rect2(x + 86, hoch / 2 - 2, 66, 24), groesse: 17,
            farbe: voll ? HellRot : null);
        Gewinnschild(zelle, ware, new Rect2(WareBreit - 108, 3, 100, hoch / 2 - 2));
        if (voll) Siegel(zelle, new Vector2(WareBreit - 40, hoch / 2 - 1), (int)Math.Min(30, hoch / 2 - 2));
    }

    private void LeuteRechts(Control f, List<string> waren, float oben, float hw)
    {
        var seite = (int)Math.Min(40, hw - 12);
        for (var j = 0; j < waren.Count; j++)
        {
            var daran = Leute.Where(z => z.Ware == waren[j]).OrderBy(z => z.Nummer).ToList();
            var y = oben + j * hw + (hw - seite - 6) / 2 - 3;
            for (var k = 0; k < daran.Count; k++)
                Arbeiterkopf(f, daran[k], new Vector2(LeuteX + k * (seite + 9), y), seite);
            // Stück in Arbeit unter denen, die daran sitzen
            if (daran.Count > 0) Stueckbalken(f, waren[j], new Rect2(LeuteX, y + seite + 8, daran.Count * (seite + 9) - 3, 6));
        }
    }
}
