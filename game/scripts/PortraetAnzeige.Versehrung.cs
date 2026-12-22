using Godot;
using Reichsgilde.Core.Dynastie;

namespace Reichsgilde;

// ═════════════════════════════════════════════════════════════════════════════
//  Versehrungen im Porträt (VS-1, kleine Abnahme): Augenklappe und Verbandzeichen als eigene Ebene über dem gemalten Brustbild
//
//  Kolorierter Holzschnitt wie die übrige Oberfläche: schwarzer Umriss, kurze Schraffur im Schatten, Handfarbe leicht neben den Linien.
//  Die Klappe sitzt auf der Augenzone der Augenmaske (frontal: das linke Auge der Person liegt im Bild rechts). Der Beinverband liegt außerhalb
//  des Brustbilds und steht als kleines Wickelzeichen unten am Rand, auf der Seite des Beins im Bild. Gelesen wird beim Zeigen der Person.
//  Beim lebenden 3D-Kopf (KopfVorschau) sitzt die Klappe am Modell (KopfVorschau.Versehrung.cs), die Ebene zeigt dann nur das Wickelzeichen.
// ═════════════════════════════════════════════════════════════════════════════

public partial class PortraetAnzeige
{
    private Versehrungsebene? _versehrungsebene;

    /// <summary>Setzt die Versehrungsebene (leer: nichts zu sehen). Die Augenzonen kommen aus der Maske des gezeigten Bilds.</summary>
    private void VersehrungSetzen(Versehrungsanbau an)
    {
        if (an.IstLeer && _versehrungsebene is null) return;
        if (_versehrungsebene is null)
        {
            _versehrungsebene = new Versehrungsebene { MouseFilter = MouseFilterEnum.Ignore, Name = "Versehrung" };
            AddChild(_versehrungsebene);
            _versehrungsebene.SetAnchorsPreset(LayoutPreset.FullRect);
        }
        MoveChild(_versehrungsebene, -1);
        var zonen = Augenzonen(_material.GetShaderParameter("augenmaske").As<Texture2D>());
        // frontal: linkes Auge der Person = rechte Zone im Bild
        var zone = an.Klappe switch { Koerperseite.Links => zonen.rechts, Koerperseite.Rechts => zonen.links, _ => Vector4.Zero };
        _versehrungsebene.Setzen(an, _modell is null && _person.Visible ? zone : Vector4.Zero);
        _modell?.KlappeSetzen(an.Klappe); // lebender 3D-Kopf: Klappe am Modell (KopfVorschau.Versehrung.cs)
        TooltipText = TooltipText.Split('\n')[0] + (an.Verband is { } v ? $"\nBeinbruch {(v == Koerperseite.Links ? "links" : "rechts")}, verbunden" : "")
            + (an.Klappe is { } k ? $"\nAugenklappe {(k == Koerperseite.Links ? "links" : "rechts")}" : "");
    }

    private sealed partial class Versehrungsebene : Control
    {
        private static readonly Color Schwarz = new(0.08f, 0.07f, 0.06f);
        private static readonly Color Leder = new(0.30f, 0.19f, 0.11f);
        private static readonly Color Leinen = new(0.80f, 0.74f, 0.62f);
        private Versehrungsanbau _an = Versehrungsanbau.Keiner;
        private Vector4 _zone;

        public void Setzen(Versehrungsanbau an, Vector4 zone)
        {
            _an = an;
            _zone = zone;
            Visible = !an.IstLeer;
            QueueRedraw();
        }

        public override void _Draw()
        {
            var g = Size;
            var strich = Mathf.Max(1f, g.X / 110f);
            if (_an.Klappe is not null && _zone != Vector4.Zero) Klappe(g, strich);
            if (_an.Verband is { } bein) Wickelzeichen(g, strich, bein);
        }

        /// <summary>Ovale Lederklappe auf dem Auge, Riemen schräg über die Stirn und waagerecht zur Schläfe.</summary>
        private void Klappe(Vector2 g, float strich)
        {
            var mitte = new Vector2(_zone.X * g.X, _zone.Y * g.Y);
            // Augenbreite aus der vergrößerten Zone zurückrechnen (PortraetAnzeige.Augenzonen)
            var halb = Mathf.Max((_zone.Z - 0.014f) / 4.5f, 0.012f) * g.X;
            var rx = halb * 1.9f; var ry = halb * 1.45f;
            var aussen = mitte.X < g.X / 2 ? -1f : 1f; // Schläfenseite im Bild
            // Riemen: zur Schläfe und schräg über die Stirn zur anderen Seite
            Riemen(mitte + new Vector2(aussen * rx * 0.9f, -ry * 0.2f), mitte + new Vector2(aussen * rx * 2.6f, -ry * 0.55f), strich);
            Riemen(mitte + new Vector2(-aussen * rx * 0.8f, -ry * 0.55f), mitte + new Vector2(-aussen * rx * 3.6f, -ry * 2.7f), strich);
            var punkte = new Vector2[24];
            for (var i = 0; i < punkte.Length; i++)
            {
                var a = Mathf.Tau * i / punkte.Length;
                // leicht unregelmäßig wie geschnitten
                var r = 1f + 0.04f * Mathf.Sin(3 * a + 0.7f);
                punkte[i] = mitte + new Vector2(Mathf.Cos(a) * rx * r, Mathf.Sin(a) * ry * r);
            }
            var versatz = new Vector2(strich * 0.9f, strich * 0.6f); // Handfarbe neben der Linie
            var farbe = new Vector2[punkte.Length];
            for (var i = 0; i < punkte.Length; i++) farbe[i] = punkte[i] + versatz;
            DrawColoredPolygon(farbe, Leder);
            // Schraffur im Schatten (unten, zur Schläfe)
            for (var i = 0; i < 6; i++)
            {
                var t = (i + 0.5f) / 6f;
                var p = mitte + new Vector2(aussen * rx * (t * 1.3f - 0.4f), ry * (0.95f - t * 0.6f));
                DrawLine(p, p + new Vector2(aussen * rx * 0.28f, -ry * 0.32f), Schwarz, strich * 0.7f, true);
            }
            var rand = new Vector2[punkte.Length + 1];
            punkte.CopyTo(rand, 0);
            rand[^1] = punkte[0];
            DrawPolyline(rand, Schwarz, strich * 1.4f, true);
            // Naht als kurze Stiche innen am Rand
            for (var i = 0; i < punkte.Length; i += 2)
            {
                var p = mitte + (punkte[i] - mitte) * 0.8f;
                var q = mitte + (punkte[i + 1] - mitte) * 0.8f;
                DrawLine(p, p + (q - p) * 0.5f, Schwarz, strich * 0.6f, true);
            }
        }

        private void Riemen(Vector2 von, Vector2 bis, float strich)
        {
            var quer = (bis - von).Orthogonal().Normalized() * strich * 1.5f;
            DrawColoredPolygon(new[] { von + quer, bis + quer, bis - quer, von - quer }, Leder.Darkened(0.2f));
            DrawLine(von + quer, bis + quer, Schwarz, strich * 0.9f, true);
            DrawLine(von - quer, bis - quer, Schwarz, strich * 0.9f, true);
        }

        /// <summary>Kleines Wickelzeichen (gerolltes Leinen mit drei Windungen) unten am Rand, auf der Bildseite des Beins.</summary>
        private void Wickelzeichen(Vector2 g, float strich, Koerperseite bein)
        {
            var b = g.X * 0.16f; var h = b * 0.62f;
            var x = bein == Koerperseite.Links ? g.X - b - g.X * 0.05f : g.X * 0.05f; // linkes Bein im Bild rechts
            var o = new Vector2(x, g.Y - h - g.Y * 0.05f);
            var versatz = new Vector2(strich * 0.9f, strich * 0.6f);
            DrawRect(new Rect2(o + versatz, new Vector2(b, h)), Leinen);
            for (var i = 1; i <= 3; i++)
            {
                var t = i / 4f;
                DrawLine(o + new Vector2(b * (t - 0.12f), h), o + new Vector2(b * (t + 0.12f), 0), Schwarz, strich * 0.8f, true);
            }
            DrawRect(new Rect2(o, new Vector2(b, h)), Schwarz, false, strich * 1.2f, true);
        }
    }
}
