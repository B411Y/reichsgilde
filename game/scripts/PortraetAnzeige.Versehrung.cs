using Godot;
using Reichsgilde.Core.Dynastie;

namespace Reichsgilde;

// ═════════════════════════════════════════════════════════════════════════════
//  Versehrungen im Porträt (VS-1, kleine Abnahme): Augenklappe und Verbandzeichen als eigene Ebene über dem gemalten Brustbild
//
//  Kolorierter Holzschnitt wie die übrige Oberfläche: schwarzer Umriss, kurze Schraffur im Schatten, Handfarbe leicht neben den Linien.
//  Die Klappe sitzt auf dem Auge (das linke Auge der Person liegt im Bild rechts), ihr Riemen läuft über Schläfe und Stirn, bis Haar oder Hut ihn
//  verdeckt. Beides steht je Bild in daten/portraet_anker.json (tools/modelle/versehrung/portraet_anker.py aus Augen- und Haarmasken; bisher nur
//  Menschen, sonst Log). Sie atmet und nickt mit dem Gesicht. Der Beinverband liegt außerhalb des Brustbilds und steht als kleines verbundenes Bein unten
//  am Rand, auf der Seite des Beins im Bild. Gelesen wird beim Zeigen der Person.
//  Beim lebenden 3D-Kopf (KopfVorschau) sitzt die Klappe am Modell (KopfVorschau.Versehrung.cs), die Ebene zeigt dann nur das Wickelzeichen.
// ═════════════════════════════════════════════════════════════════════════════

public partial class PortraetAnzeige
{
    private Versehrungsebene? _versehrungsebene;
    private static Dictionary<string, float[]>? _portraetanker;
    private static readonly HashSet<string> OhneAnker = new(); // je Bild nur einmal melden

    /// <summary>Je gemaltem Bild („mensch/mann_0_alt_schlicht“): Augen im Bild links und rechts (x, y), dann Riemenlängen (Schläfe, Stirn) je Auge.</summary>
    private static Dictionary<string, float[]> Portraetanker => _portraetanker ??=
        System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, float[]>>(Godot.FileAccess.GetFileAsString("res://daten/portraet_anker.json")) ?? new();

    private Versehrungsanbau _versehrungStand = Versehrungsanbau.Keiner;
    private bool _versehrungAngewendet;
    private string _bildStamm = ""; // Pfad des gezeigten gemalten Bilds ohne Endung; leer beim Bild des Editors

    /// <summary>
    /// Merkt den letzten Stand und wendet ihn an, sobald das Porträt im Baum steht. Die Aufrufer rufen <c>Zeigen</c> oft vor <c>AddChild</c> auf; damals gibt es
    /// weder Grund und Person (entstehen in <c>_Ready</c>) noch den 3D-Kopf. Darum wendet <c>_Ready</c> und das Entstehen des 3D-Kopfs den Stand erneut an
    /// (<see cref="VersehrungAnwenden"/>), die Ebene liegt danach immer obenauf – unabhängig von der Reihenfolge der Aufrufe.
    /// </summary>
    private void VersehrungSetzen(Versehrungsanbau an)
    {
        if (an == _versehrungStand && _versehrungAngewendet) return; // die Lade und die Tafeln fragen jedes Bild: nichts neu setzen
        _versehrungStand = an;
        _versehrungAngewendet = false;
        TooltipText = TooltipText.Split('\n')[0] + (an.Verband is { } v ? $"\nBeinbruch {(v == Koerperseite.Links ? "links" : "rechts")}, verbunden" : "")
            + (an.Klappe is { } k ? $"\nAugenklappe {(k == Koerperseite.Links ? "links" : "rechts")}" : "");
        if (IsNodeReady()) VersehrungAnwenden();
    }

    /// <summary>Setzt die Versehrungsebene nach dem letzten Stand (leer: nichts zu sehen) und legt sie obenauf. Die Augenzonen kommen aus der Maske des gezeigten Bilds.</summary>
    private void VersehrungAnwenden()
    {
        var an = _versehrungStand;
        _versehrungAngewendet = true;
        if (an.IstLeer && _versehrungsebene is null) { _modell?.KlappeSetzen(null); return; }
        if (_versehrungsebene is null)
        {
            _versehrungsebene = new Versehrungsebene { MouseFilter = MouseFilterEnum.Ignore, Name = "Versehrung" };
            AddChild(_versehrungsebene);
            _versehrungsebene.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); // mit Offsets: nur die Anker zu setzen behielte die Größe null (Bildprüfung 22.12.2026)
        }
        MoveChild(_versehrungsebene, -1);
        // Nicht Texture.ResourcePath: Laden erzeugt Bilder ohne Mipmaps neu, dann ist der Pfad leer und die Klappe fände die Augen nicht (Bildprüfung 22.12.2026)
        var schluessel = _bildStamm.Split('/') is { Length: >= 2 } teile ? string.Join('/', teile[^2..]) : "";
        float[]? anker = null;
        if (an.Klappe is not null && _modell is null && _person.Visible && schluessel.Length > 0 && !Portraetanker.TryGetValue(schluessel, out anker) && OhneAnker.Add(schluessel))
            GD.Print($"[versehrung] Bild {schluessel} ohne Anker für die Augenklappe (nur Menschen eingepasst)");
        _versehrungsebene.Setzen(an, anker);
        _modell?.KlappeSetzen(an.Klappe); // lebender 3D-Kopf: Klappe am Modell (KopfVorschau.Versehrung.cs)
        if (Stadtansicht.VersehrungsProbe is not null && !an.IstLeer)
            GD.Print($"[versehrung] Porträt {(int)CustomMinimumSize.X}px in {GetParent()?.GetParent()?.Name}/{GetParent()?.Name}: Ebene Kind {_versehrungsebene.GetIndex() + 1} von {GetChildCount()} (obenauf: {(_versehrungsebene.GetIndex() == GetChildCount() - 1 ? "ja" : "NEIN")}), Größe {_versehrungsebene.Size}, 3D-Kopf {(_modell is null ? "nein" : "ja, Klappe " + (an.Klappe is null ? "-" : an.Klappe.ToString()))}, Klappe {an.Klappe?.ToString() ?? "-"} (Augen {(anker is null ? "unbekannt" : "gefunden")}, {schluessel}), Verband {an.Verband?.ToString() ?? "-"}");
    }

    private sealed partial class Versehrungsebene : Control
    {
        private static readonly Color Schwarz = new(0.08f, 0.07f, 0.06f);
        private static readonly Color Leder = new(0.30f, 0.19f, 0.11f);
        private static readonly Color Beinling = new(0.455f, 0.33f, 0.235f);
        private static readonly Color Leinen = new(0.80f, 0.74f, 0.62f);
        private Versehrungsanbau _an = Versehrungsanbau.Keiner;
        private float[]? _anker;
        private float _atmen = 1, _nicken;

        public void Setzen(Versehrungsanbau an, float[]? anker)
        {
            _an = an;
            _anker = anker;
            Visible = !an.IstLeer;
            QueueRedraw();
        }

        /// <summary>Dieselbe Bewegung wie im Personen-Shader: Atmen um unten mittig, Nicken nach unten.</summary>
        public void Mitgehen(float atmen, float nicken)
        {
            if (!Visible || _an.Klappe is null || _anker is null) return;
            (_atmen, _nicken) = (atmen, nicken);
            QueueRedraw();
        }

        public override void _Draw()
        {
            var g = Size;
            if (_an.Klappe is { } auge && _anker is { Length: 8 } z)
            {
                var unten = new Vector2(g.X / 2, g.Y);
                DrawSetTransform(unten - unten * _atmen + new Vector2(0, _nicken * g.Y), 0, Vector2.One * _atmen);
                // linkes Auge der Person = Bild rechts
                var rechts = auge == Koerperseite.Links;
                Klappe(g, new Vector2(z[rechts ? 2 : 0] * g.X, z[rechts ? 3 : 1] * g.Y), (z[2] - z[0]) * g.X, rechts ? 1 : -1, z[rechts ? 6 : 4], z[rechts ? 7 : 5]);
                DrawSetTransform(Vector2.Zero);
            }
            if (_an.Verband is { } bein) VerbundenesBein(g, Mathf.Max(1f, g.X / 110f), bein);
        }

        /// <summary>Riemenlinie vom Auge aus (wie portraet_anker.py): <paramref name="d"/> Augenabstand, <paramref name="aussen"/> Schläfenseite im Bild.</summary>
        private static Vector2 Kurve(int aussen, float d, bool stirn, float t) => stirn
            ? new Vector2(-aussen * d * (0.28f + 1.55f * t), -d * (0.10f + 1.02f * t - 0.10f * t * t))
            : new Vector2(aussen * d * (0.30f + 0.95f * t), -d * (0.06f + 0.20f * t + 0.12f * t * t));

        /// <summary>Ovale Lederklappe auf dem Auge mit Naht und Schraffur, dazu der Riemen zur Schläfe und schräg über die Stirn.</summary>
        private void Klappe(Vector2 g, Vector2 mitte, float d, int aussen, float schlaefe, float stirn)
        {
            var strich = Mathf.Max(Mathf.Max(1f, g.X / 110f), d / 26f);
            Riemen(mitte, aussen, d, false, schlaefe, strich);
            Riemen(mitte, aussen, d, true, stirn, strich);
            var (rx, ry) = (0.37f * d, 0.30f * d);
            var punkte = new Vector2[24];
            var farbe = new Vector2[24];
            for (var i = 0; i < punkte.Length; i++)
            {
                var a = Mathf.Tau * i / punkte.Length;
                var r = 1f + 0.03f * Mathf.Sin(3 * a + 0.7f); // leicht unregelmäßig wie geschnitten
                punkte[i] = mitte + new Vector2(Mathf.Cos(a) * rx * r, Mathf.Sin(a) * ry * r * (1 + 0.12f * Mathf.Sin(a)));
                farbe[i] = punkte[i] + new Vector2(strich * 0.7f, strich * 0.5f); // Handfarbe neben der Linie
            }
            DrawColoredPolygon(farbe, Leder);
            for (var i = 0; i < 7; i++) // Schraffur im Schatten (unten, zur Schläfe)
            {
                var t = (i + 0.5f) / 7f;
                var p = mitte + new Vector2(aussen * rx * (t * 1.25f - 0.42f), ry * (0.98f - t * 0.62f));
                DrawLine(p, p + new Vector2(aussen * rx * 0.26f, -ry * 0.30f), Schwarz, strich * 0.7f, true);
            }
            DrawPolyline(punkte.Append(punkte[0]).ToArray(), Schwarz, strich * 1.4f, true);
            for (var i = 0; i < punkte.Length; i += 2) // Naht als kurze Stiche innen am Rand
            {
                var p = mitte + (punkte[i] - mitte) * 0.8f;
                var q = mitte + (punkte[i + 1] - mitte) * 0.8f;
                DrawLine(p, p + (q - p) * 0.5f, Schwarz, strich * 0.6f, true);
            }
        }

        private void Riemen(Vector2 mitte, int aussen, float d, bool stirn, float ende, float strich)
        {
            const int n = 9;
            var oben = new Vector2[n];
            var unten = new Vector2[n];
            for (var i = 0; i < n; i++)
            {
                var t = Mathf.Max(ende, 0.05f) * i / (n - 1);
                var quer = (Kurve(aussen, d, stirn, t + 0.01f) - Kurve(aussen, d, stirn, t - 0.01f)).Orthogonal().Normalized() * strich * 1.6f;
                oben[i] = mitte + Kurve(aussen, d, stirn, t) + quer;
                unten[i] = mitte + Kurve(aussen, d, stirn, t) - quer;
            }
            var versatz = new Vector2(strich * 0.7f, strich * 0.5f);
            // Das Ende verschwindet unter Haar bzw. Hut: ausgefranst wie von Strähnen überdeckt, nicht gerade abgeschnitten
            var quer1 = (oben[^1] - unten[^1]) / 2;
            var laengs = (oben[^1] + unten[^1] - oben[^2] - unten[^2]).Normalized() * strich * 1.6f;
            var enden = new[] { (oben[^1] + unten[^1]) / 2 + quer1 * 0.35f - laengs * 1.1f, (oben[^1] + unten[^1]) / 2 - quer1 * 0.3f + laengs * 0.5f };
            DrawColoredPolygon(oben.Concat(enden).Concat(unten.Reverse()).Select(p => p + versatz).ToArray(), Leder.Darkened(0.2f));
            DrawPolyline(oben, Schwarz, strich * 0.9f, true);
            DrawPolyline(unten, Schwarz, strich * 0.9f, true);
        }

        /// <summary>Zeichen für den Beinverband: kleines verbundenes Bein, Fuß zur Bildmitte, unten auf der Bildseite des Beins.</summary>
        private void VerbundenesBein(Vector2 g, float strich, Koerperseite bein)
        {
            var links = bein == Koerperseite.Links; // linkes Bein im Bild rechts
            var h = g.X * 0.20f;
            var o = new Vector2(g.X * (links ? 0.92f : 0.08f), g.Y * 0.965f - h);
            Vector2 P(float x, float y) => o + new Vector2((links ? -x : x) * h, y * h);
            void Form((float X, float Y)[] f, Color farbe, float vx, float vy)
            {
                DrawColoredPolygon(f.Select(q => P(q.X + vx, q.Y + vy)).ToArray(), farbe); // Handfarbe leicht neben der Linie
                DrawPolyline(f.Append(f[0]).Select(q => P(q.X, q.Y)).ToArray(), Schwarz, strich * 1.2f, true);
            }
            Form(new[] { (-.17f, 0f), (.20f, 0f), (.21f, .25f), (.12f, .72f), (.30f, .84f), (.50f, .93f), (.50f, 1f), (-.13f, 1f), (-.13f, .86f), (-.09f, .72f), (-.20f, .28f) }, Beinling, .02f, .015f);
            Form(new[] { (-.21f, .10f), (.23f, .06f), (.24f, .28f), (.16f, .62f), (-.12f, .66f), (-.23f, .30f) }, Leinen, .015f, .01f);
            foreach (var (y, l, r) in new[] { (.17f, -.22f, .24f), (.31f, -.22f, .22f), (.45f, -.17f, .18f) }) // schräge Bahnen
                DrawLine(P(l, y + .07f), P(r, y - .04f), Schwarz, strich * 0.9f, true);
            foreach (var y in new[] { .30f, .38f, .52f }) // Schraffur im Schatten
                DrawLine(P(-.13f, y), P(-.04f, y - .025f), Schwarz, strich * 0.6f, true);
        }
    }
}
