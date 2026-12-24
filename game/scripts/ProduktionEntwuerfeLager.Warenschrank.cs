using Godot;

namespace Reichsgilde;

/// <summary>
/// Entwurf G: der Warenschrank. Jede Ware und jede Zutat hat genau ein Fach, der Füllstand ist das Größte darin. Wählt man eine Ware (oder einen
/// Arbeiter), leuchten die Fächer ihrer Zutaten mit der Menge je Stück auf. Die Arbeiter hängen als Marken am Fach ihrer Ware.
/// </summary>
public partial class EntwurfWarenschrank : LagerEntwurf
{
    private const int Spalten = 7;

    protected override string Hilfetext => "Ein Fach je Ware und Zutat. Ware anklicken: ihre Zutaten leuchten. Arbeiter anklicken, dann das Fach.";

    protected override void KopfZusatz(HBoxContainer kopf) => KarrenImKopf(kopf);

    protected override void Zeichnen(Control f, float b, float h)
    {
        var waren = Waren;
        var roh = Rohstoffe;
        var sonst = Sonst;
        var gezeigt = Gezeigt;
        var rezept = Rezept(gezeigt);
        var oben = Eng ? 252f : 310f;
        var unten = h - oben - 20;
        Zeichenfeld(f, new Rect2(0, 0, b, h), c =>
        {
            Brett(c, new Rect2(Vector2.Zero, c.Size), new Color(0.75f, 0.62f, 0.5f), 3f);
            Brett(c, new Rect2(0, oben + 8, c.Size.X, 6), new Color(1.3f, 1.08f, 0.85f));
        });

        var breit = (b - 12) / Spalten;
        var x0 = 6 + (Spalten - waren.Count) * breit / 2;
        for (var i = 0; i < waren.Count; i++)
            Fach(f, waren[i], new Rect2(x0 + i * breit + 3, 6, breit - 6, oben), gezeigt, rezept.GetValueOrDefault(waren[i]));

        var unterFaecher = roh.Count + sonst.Count + 1;
        var ub = (b - 12) / Math.Max(Spalten, unterFaecher);
        var u0 = 6 + (Math.Max(Spalten, unterFaecher) - unterFaecher) * ub / 2;
        var y = oben + 16;
        var k = 0;
        foreach (var z in roh) Zutatenfach(f, z, new Rect2(u0 + k++ * ub + 3, y, ub - 6, unten), rezept.GetValueOrDefault(z), sonstig: false);
        foreach (var z in sonst) Zutatenfach(f, z, new Rect2(u0 + k++ * ub + 3, y, ub - 6, unten), 0, sonstig: true);
        Regalfach(f, new Rect2(u0 + k * ub + 3, y, ub - 6, unten));
    }

    private static void Nische(Control c, Color ton, Color? rand, float dicke = 3f)
    {
        var r = new Rect2(Vector2.Zero, c.Size);
        c.DrawRect(r, ton);
        Schraffur(c, new Rect2(0, 0, c.Size.X, 12), 6, 0.55f); // Schatten unter dem Sims
        c.DrawRect(r, Umriss, false, 3f);
        c.DrawLine(new Vector2(2, c.Size.Y - 2), new Vector2(c.Size.X - 2, c.Size.Y - 2), new Color(1, 0.86f, 0.62f, 0.3f), 3f);
        if (rand is { } farbe) c.DrawRect(r.Grow(-4), farbe, false, dicke);
    }

    /// <summary>Zehn Klötze als Füllstand: je einer für ein Zehntel Platz.</summary>
    private void Fuellstand(Control eltern, string ware, Rect2 r)
    {
        var anteil = Math.Min(1.0, (double)Menge(ware) / Math.Max(1, Grenze));
        var voll = Voll(ware);
        var gefuellt = Menge(ware) == 0 ? 0 : Math.Max(1, (int)Math.Round(anteil * 10));
        Zeichenfeld(eltern, r, c =>
        {
            var w = c.Size.X / 10;
            for (var i = 0; i < 10; i++)
            {
                var k = new Rect2(i * w + 1, 0, w - 2, c.Size.Y);
                c.DrawRect(k, i < gefuellt ? voll ? Rot : Messing : new Color(0, 0, 0, 0.45f));
                c.DrawRect(k, Umriss, false, 1.5f);
            }
        });
    }

    private void Fach(Control f, string ware, Rect2 r, string gezeigt, int braucht)
    {
        var voll = Voll(ware);
        var zielbar = Gewaehlt.Count > 0;
        var zelle = Zielfeld(f, ware, r, c => Nische(c, new Color(0.17f, 0.11f, 0.07f),
            voll ? Rot : ware == gezeigt ? Gold : braucht > 0 ? Messing : zielbar ? new Color(Gold, 0.5f) : null,
            ware == gezeigt || voll ? 3f : 2f));
        var w = r.Size.X;
        Hauptstern(zelle, ware, new Vector2(8, 10), 30);
        Gewinnschild(zelle, ware, new Rect2(40, 12, w - 48, 26));
        var lang = !Passt(ware, w - 12, Kleinste);
        var seite = (Eng ? 60 : 92) - (lang ? 16 : 0);
        var y = Eng ? 40f : 44f;
        Warenplatz(zelle, ware, new Vector2((w - seite) / 2, y), seite);
        if (braucht > 0) Marke(zelle, new Vector2(w / 2 - seite / 2, y + seite - 10), $"{Zahl(braucht)}×");
        y += seite + 2;
        var nameHoch = lang ? 42f : Eng ? 22f : 24f;
        Schild(zelle, ware, "TischDunkelText", new Rect2(6, y, w - 12, nameHoch), HorizontalAlignment.Center, lang ? Kleinste : 19, umbruch: lang);
        y += nameHoch;
        Schild(zelle, $"{Zahl(Menge(ware))}/{Zahl(Grenze)}", "TischDunkelName", new Rect2(6, y, w - 12, Eng ? 28 : 36), HorizontalAlignment.Center,
            Eng ? 22 : 30, voll ? HellRot : null);
        y += Eng ? 28 : 38;
        Fuellstand(zelle, ware, new Rect2(14, y, w - 28, Eng ? 8 : 12));
        y += Eng ? 12 : 18;
        if (voll)
        {
            Siegel(zelle, new Vector2(w / 2 - 44, y), 24);
            Schild(zelle, "Lager voll", "TischDunkelLageSchlecht", new Rect2(w / 2 - 16, y, 90, 24), groesse: 18);
        }
        else if (Steht(ware) && FehlendeZutat(ware) is { } fehlt)
        {
            Fehlzutat(zelle, fehlt, new Vector2(w / 2 - 36, y), 24);
            Schild(zelle, "steht", "TischDunkelLageSchlecht", new Rect2(w / 2 - 4, y, 60, 24), groesse: 18);
        }

        // Arbeiter als hängende Marken am unteren Rand
        var daran = Leute.Where(z => z.Ware == ware).OrderBy(z => z.Nummer).ToList();
        var kopf = (int)Math.Min(Eng ? 32 : 38, (w - 10) / Math.Max(3, daran.Count) - 7);
        var x = (w - daran.Count * (kopf + 7)) / 2 + 0.5f;
        var yk = r.Size.Y - kopf - 20;
        for (var i = 0; i < daran.Count; i++)
        {
            var px = x + i * (kopf + 7);
            Zeichenfeld(zelle, new Rect2(px, yk - 8, kopf + 6, kopf + 14), c =>
            {
                c.DrawLine(new Vector2(c.Size.X / 2, 0), new Vector2(c.Size.X / 2, 8), Umriss, 2f);
                c.DrawCircle(new Vector2(c.Size.X / 2, 2), 3, Messing, true, -1, true);
                Brett(c, new Rect2(0, 6, c.Size.X, c.Size.Y - 6), new Color(1.5f, 1.25f, 0.95f), 1.5f);
            });
            Arbeiterkopf(zelle, daran[i], new Vector2(px, yk), kopf);
        }
        // Stück in Arbeit unter den Marken
        if (daran.Count > 0) Stueckbalken(zelle, ware, new Rect2(x, r.Size.Y - 11, daran.Count * (kopf + 7) - 1, 6));
    }

    private void Zutatenfach(Control f, string z, Rect2 r, int braucht, bool sonstig)
    {
        var rot = !sonstig && (Gebraucht(z) || (Menge(z) == 0 && Knapp(z)));
        var zelle = Setzen(f, new Control { MouseFilter = MouseFilterEnum.Pass, TextureRepeat = TextureRepeatEnum.Enabled }, r);
        Zeichenfeld(zelle, new Rect2(Vector2.Zero, r.Size), c => Nische(c, new Color(0.22f, 0.15f, 0.09f), rot ? Rot : braucht > 0 ? Gold : null));
        var w = r.Size.X;
        var seite = Eng ? 58 : 70;
        Warenplatz(zelle, z, new Vector2((w - seite) / 2, 14), seite);
        var y = 16f + seite;
        Schild(zelle, $"{Zahl(Menge(z))}/{Zahl(Grenze)}", "TischDunkelText", new Rect2(6, y, w - 12, 30), HorizontalAlignment.Center, 24,
            rot ? HellRot : null);
        y += 32;
        Fuellstand(zelle, z, new Rect2(20, y, w - 40, 9));
        Schild(zelle, sonstig ? $"{z} (sonst)" : z, "TischDunkelLeise", new Rect2(6, r.Size.Y - 28, w - 12, 22), HorizontalAlignment.Center, 17);
        if (braucht > 0) Marke(zelle, new Vector2(w - 26, 22), $"{Zahl(braucht)}×");
        else if (!sonstig && Gewaehlt.Count > 0 && !rot) Zeichenfeld(zelle, new Rect2(Vector2.Zero, r.Size), c => c.DrawRect(new Rect2(Vector2.Zero, c.Size), new Color(0, 0, 0, 0.32f)));
    }

    private void Regalfach(Control f, Rect2 r)
    {
        Zeichenfeld(f, r, c =>
        {
            c.DrawRect(new Rect2(Vector2.Zero, c.Size), new Color(0.13f, 0.09f, 0.06f));
            // Zwei Bretter über Kreuz: hier fehlt noch ein Gestell
            foreach (var (von, bis) in new[] { (new Vector2(10, 14), c.Size - new Vector2(10, 92)), (new Vector2(c.Size.X - 10, 14), new Vector2(10, c.Size.Y - 92)) })
            {
                var quer = (bis - von).Normalized().Orthogonal() * 8;
                Vieleck(c, new[] { von + quer, bis + quer, bis - quer, von - quer }, new Color(1.15f, 0.95f, 0.75f));
                c.DrawCircle(von.Lerp(bis, 0.08f), 3, Umriss, true, -1, true);
                c.DrawCircle(von.Lerp(bis, 0.92f), 3, Umriss, true, -1, true);
            }
            c.DrawRect(new Rect2(Vector2.Zero, c.Size), Umriss, false, 3f);
        });
        Schild(f, "Regale", "TischDunkelText", new Rect2(r.Position.X + 4, r.End.Y - 82, r.Size.X - 8, 26), HorizontalAlignment.Center);
        Regale(f, new Rect2(r.Position.X + 6, r.End.Y - 52, r.Size.X - 12, 44), mitBild: false, kurz: true);
    }

    private void Marke(Control eltern, Vector2 mitte, string text)
    {
        Zeichenfeld(eltern, new Rect2(mitte - new Vector2(17, 13), new Vector2(34, 26)), c =>
        {
            Blatt(c, new Rect2(Vector2.Zero, c.Size), Colors.White, 1.5f);
            c.DrawRect(new Rect2(Vector2.Zero, c.Size).Grow(1.5f), Gold, false, 2f);
        });
        Schild(eltern, text, "TischZahl", new Rect2(mitte - new Vector2(17, 13), new Vector2(34, 26)), HorizontalAlignment.Center, 18);
    }
}
