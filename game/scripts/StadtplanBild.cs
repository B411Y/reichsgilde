using Godot;
using Reichsgilde.Core.Bauen;

namespace Reichsgilde;

/// <summary>
/// Der gezeichnete Stadtplan als Textur für den Würfeltisch. Die Karte wird gleich gelesen (sie gehört der laufenden Partie), gezeichnet wird in einem eigenen Faden
/// (<see cref="Stadtplanzeichnung"/>, ein bis drei Sekunden), während hinter dem Ladebildschirm ohnehin gewartet wird. Der Name der Stadt kommt als Umriss aus der
/// Überschriftenschrift dazu.
/// </summary>
public sealed class StadtplanBild
{
    /// <summary>Bildpunkte des Blattes, im Seitenverhältnis des Plans (<see cref="WuerfelModell.PlanBreite"/>, <see cref="WuerfelModell.PlanTiefe"/>); rund 580 je Bühneneinheit.</summary>
    private const int Breite = 3072, Hoehe = 2088;

    private const int Schriftgroesse = 96;

    private readonly Stadtplanzeichnung _zeichnung;
    private readonly System.Threading.Tasks.Task<byte[]> _arbeit;
    private readonly System.Diagnostics.Stopwatch _uhr = System.Diagnostics.Stopwatch.StartNew();
    private Texture2D? _textur;
    private bool _gescheitert;

    public StadtplanBild(Stadtkarte karte)
    {
        _zeichnung = new Stadtplanzeichnung(karte, Breite, Hoehe);
        var name = Umrisse(karte.Stadt);
        var gelesen = _uhr.ElapsedMilliseconds;
        _arbeit = System.Threading.Tasks.Task.Run(() =>
        {
            var bild = _zeichnung.Zeichnen(name);
            GD.Print($"[stadtplan] {karte.Kennung}: gelesen in {gelesen} ms, gezeichnet in {_uhr.ElapsedMilliseconds - gelesen} ms (im Hintergrund)");
            return bild;
        });
    }

    /// <summary>Ist die Zeichnung fertig (oder nicht gelungen: Dann bleibt das Blatt leer)?</summary>
    public bool Fertig => _arbeit.IsCompleted;

    /// <summary>Wo ein Ort der Karte auf dem Blatt liegt, 0 bis 1.</summary>
    public Vector2 Stelle(double x, double z)
    {
        var s = _zeichnung.Stelle(x, z);
        return new Vector2(s.X, s.Y);
    }

    /// <summary>Die Zeichnung zum Malnehmen; null, solange sie nicht fertig ist. Nur im Hauptfaden.</summary>
    public Texture2D? Textur()
    {
        if (_textur is not null || _gescheitert || !_arbeit.IsCompleted) return _textur;
        if (_arbeit.Exception is { } fehler)
        {
            _gescheitert = true;
            GD.PushWarning($"Stadtplan: {fehler.InnerException?.Message ?? fehler.Message}");
            return null;
        }
        using var bild = Image.CreateFromData(Breite, Hoehe, false, Image.Format.Rgb8, _arbeit.Result);
        bild.GenerateMipmaps();
        return _textur = ImageTexture.CreateFromImage(bild);
    }

    /// <summary>Die Umrisse der Buchstaben in Bildpunkten, der erste beginnt links auf der Grundlinie.</summary>
    private static List<IReadOnlyList<System.Numerics.Vector2>> Umrisse(string text)
    {
        var aus = new List<IReadOnlyList<System.Numerics.Vector2>>();
        var schrift = TextServerManager.GetPrimaryInterface();
        var zeile = schrift.CreateShapedText();
        schrift.ShapedTextAddString(zeile, text, Schriften.Ueberschrift.GetRids(), Schriftgroesse);
        schrift.ShapedTextShape(zeile);
        var x = 0f;
        foreach (var zeichen in schrift.ShapedTextGetGlyphs(zeile))
        {
            var umriss = schrift.FontGetGlyphContours(zeichen["font_rid"].AsRid(), zeichen["font_size"].AsInt64(), zeichen["index"].AsInt64());
            var versatz = zeichen["offset"].AsVector2();
            if (umriss.TryGetValue("points", out var p) && umriss.TryGetValue("contours", out var c))
            {
                var (punkte, von) = (p.AsVector3Array(), 0);
                foreach (var bis in c.AsInt32Array())
                {
                    aus.Add(Planblatt.Buchstabe(punkte[von..(bis + 1)].Select(q => new System.Numerics.Vector3(q.X + x + versatz.X, q.Y + versatz.Y, q.Z)).ToList()));
                    von = bis + 1;
                }
            }
            x += zeichen["advance"].AsSingle();
        }
        schrift.FreeRid(zeile);
        return aus;
    }
}
