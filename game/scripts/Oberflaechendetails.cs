using Godot;

namespace Reichsgilde;

/// <summary>
/// Die Oberflächendetails (immer an): Diese Klasse macht aus den Materialien des Spiels Materialien mit Oberflächenstruktur
/// (<c>oberflaeche.gdshader</c>: Mauerwerk, Ziegel, Stroh, Maserung, Laub, Boden …) und gibt dem Spiel seine Materialien zurück,
/// wenn die Stadtansicht den Baum verlässt. Verdrahtet wird sie von der Stadtansicht (<c>Stadtansicht.Oberflaechendetails.cs</c>): Dort
/// stehen die Knoten, die neu dazukommen.
///
/// <b>Das Spiel behält seine Materialien.</b> Die Modelle und die Grundkörper behalten ihre <see cref="StandardMaterial3D"/>
/// (das Spiel liest ihren Namen, färbt sie um und schaltet ihr Leuchten), und die Oberflächendetails legen sich beim
/// <see cref="RenderingServer"/> darüber: Je Fläche bekommt die Instanz dort ein Material mit Struktur
/// (<see cref="RenderingServer.InstanceSetSurfaceOverrideMaterial"/>, bei einem <see cref="GeometryInstance3D.MaterialOverride"/>
/// <see cref="RenderingServer.InstanceGeometrySetMaterialOverride"/>). Die Eigenschaften der Knoten ändern sich dabei nicht.
/// Zurückgeben heißt darum nur: den Wert der Knoten wieder an den RenderingServer geben.
///
/// <b>Je Ausgangsmaterial ein Material mit Struktur.</b> Was sich Knoten teilen, bleibt geteilt, die Zeichenaufrufe steigen nicht
/// (<see cref="Ableiten"/>). Färbt das Spiel ein Ausgangsmaterial um (Hausfarbe, Laub je Jahreszeit, Werkstück), zieht
/// <see cref="Abgleichen"/> die Farbe nach: reihum, ein kleines Stück je Bild.
///
/// <b>Material-Bibliothek</b> (Modell-Texturen): Materialien, deren Name in <c>materialbibliothek.json</c> steht (Bruchstein, Putz, Fachwerk,
/// Dachziegel …), bekommen statt der Struktur gebackene Texturen aus <c>assets/texturen/modelle/</c> – je nach Einstellung „Boden“
/// (<see cref="Stufe"/>): Niedrig die Struktur wie bisher, Mittel die Farbe der Bibliothek, Hoch dazu Normalen und Rauheit.
/// Modelle mit zusammengelegten Farben („Farben“) tragen die Schicht je Fläche im Netz (UV.y); darum bekommt jedes Material die Werte
/// aller Schichten.
///
/// <b>MultiMesh</b> (Natur, Mauer) kennt keine Überschreibung je Fläche: Dort kommt eine Kopie des Netzes mit den neuen
/// Materialien an die Stelle des Netzes (<see cref="Netz"/>), beim Zurückgeben wieder das Original.
/// </summary>
internal sealed class Oberflaechendetails
{
    private const string ShaderPfad = "res://assets/shader/oberflaeche.gdshader";
    private const string FigurShaderPfad = "res://assets/shader/figur.gdshader";
    private const string ArtenPfad = "res://daten/materialarten.json";
    private const string StrukturenPfad = "res://assets/texturen/strukturen.png";
    private const string BibliothekPfad = "res://daten/materialbibliothek.json";
    private const string BibFarbePfad = "res://assets/texturen/modelle/modelle_farbe_hoehe.webp";
    private const string BibNormalenPfad = "res://assets/texturen/modelle/modelle_normal_rauheit.webp";
    private const string RelFarbePfad = "res://assets/texturen/modelle/relief_farbe_hoehe.webp";
    private const string RelNormalenPfad = "res://assets/texturen/modelle/relief_normal_rauheit_ao.webp";
    private const string PixelPfad = "res://assets/texturen/modelle/pixel_farbe.webp";

    /// <summary>Diese Materialien leuchten oder spiegeln und behalten ihr Aussehen (Namen wie in <c>docs/bereiche/darstellung.md</c>).</summary>
    private static readonly HashSet<string> Behalten = new() { "Glut", "Fenster", "Glas", "Wasser" };

    /// <summary>Modelle mit zusammengelegten Farben tragen Farbe und Materialart je Fläche im Netz (Eckenfarbe, UV.y).</summary>
    private static readonly HashSet<string> JeFlaeche = new() { "Farben", "Figur" };

    private readonly Shader _shader = GD.Load<Shader>(ShaderPfad);
    private readonly TextureLayered _strukturen = GD.Load<TextureLayered>(StrukturenPfad);
    private readonly Dictionary<string, int> _artNamen = new();
    private readonly List<(string Teil, int Art)> _artTeile = new();
    private readonly int _artFigur;

    /// <summary>Eine Schicht der Material-Bibliothek: Nummer im Texture2DArray.</summary>
    private readonly record struct Schicht(int Nummer);
    private readonly Dictionary<string, Schicht> _bibliothek = new();
    private readonly TextureLayered? _bibFarbe, _bibNormalen;

    /// <summary>
    /// Relief-Texturen (CC0, <c>tools/oberflaeche/relief_texturen.py</c>, Block „relief“ in <c>materialbibliothek.json</c>): Farbe und Höhe, Normalen, Rauheit und
    /// Verdeckung echter Aufnahmen. Fehlen die Dateien oder der Block, bleibt alles wie bisher (die Felder unten bleiben leer, der Shader nimmt die alte Schicht).
    /// Je Schicht der Bibliothek: Nummer im Relief-Array plus 1 (0 = keine), Tiefe in Metern (Parallax) und Stärke der Normalen.
    /// </summary>
    private TextureLayered? _relFarbe, _relNormalen;
    private readonly int[] _relSchicht = new int[BibMax];
    private readonly float[] _relTiefe = new float[BibMax];
    private readonly float[] _relStaerke = new float[BibMax];
    private readonly float[] _relNass = Enumerable.Repeat(1f, BibMax).ToArray();   // Anteil der Nässe-Abdunkelung (1 = ganz)

    /// <summary>Schritte der Parallax-Okklusion der Relief-Texturen: 0 aus (Niedrig, Mittel), Hoch 4, Ultra 8.</summary>
    private int _parallax;

    /// <summary>
    /// Pixel-Fassung (<c>tools/oberflaeche/pixel_fassung.py</c>, Block „pixel“ in <c>materialbibliothek.json</c>): je Schicht der Bibliothek (gleiche Nummer) eine grobe, farbstufige
    /// Textur mit eingebackenen Schatten, nur für den Pixel-Look. Kachel in Metern je Schicht, 0 = keine Fassung. Fehlt die Datei, bleibt der Pixel-Look wie vorher.
    /// </summary>
    private TextureLayered? _pixFarbe;
    private readonly float[] _pixKacheln = new float[BibMax];

    /// <summary>Höchstens so viele Schichten kennt der Shader (<c>BIB_MAX</c> in <c>oberflaeche.gdshader</c>).</summary>
    private const int BibMax = 32;

    /// <summary>Werte aller Schichten für den Shader, je Schicht ein Eintrag: Kachel in Metern, mittlere Farbe (linear), Projektion
    /// (0 wand, 1 dach, 2 reihen: Spalten je Modellreihe versetzt – Ziegel, Schiefer, Schindeln) und Reihenhöhe (für Dächer ohne
    /// Modellreihen). Jedes Material bekommt alle: Modelle mit „Farben“ tragen die Schicht je Fläche im Netz.</summary>
    private readonly float[] _bibKacheln = new float[BibMax];
    private readonly Vector3[] _bibMittel = new Vector3[BibMax];
    private readonly int[] _bibProjektion = new int[BibMax];
    private readonly float[] _bibReihe = new float[BibMax];

    /// <summary>Stufe der Bibliothek (Einstellung „Boden“): 0 Niedrig (Struktur wie bisher), 1 Mittel (Farbe), 2 Hoch (Farbe, Normalen, Rauheit).</summary>
    private int _stufe = 2;

    /// <summary>Die Farben einer Figur (Gewand, Beinkleid, Haut, Haar, Kopfbedeckung): Wer gleich aussieht, teilt sich ein Material.</summary>
    private readonly record struct Tracht(Color Gewand, Color Beinkleid, Color Haut, Color Haar, Color Kopf, bool Bart = false);
    private readonly Dictionary<Tracht, ShaderMaterial> _trachten = new();

    /// <summary>Zu jedem Ausgangsmaterial sein Material mit Struktur; null = bleibt, wie es ist (leuchtet, ist durchsichtig, hat keine Struktur …).</summary>
    private readonly Dictionary<Material, ShaderMaterial?> _abgeleitet = new();

    /// <summary>Ausgangsmaterial und abgeleitetes Material mit der Farbe, die zuletzt übertragen wurde (<see cref="Abgleichen"/>).</summary>
    private readonly List<Spiegel> _spiegel = new();
    private int _naechster;

    /// <summary>Kopien der Netze für MultiMesh: Original → Kopie und Kopie → Original.</summary>
    private readonly Dictionary<Mesh, Mesh> _netze = new();
    private readonly Dictionary<Mesh, Mesh> _netzOriginale = new();

    private sealed class Spiegel
    {
        public required BaseMaterial3D Quelle { get; init; }
        public required ShaderMaterial Ziel { get; init; }
        public Color Zuletzt { get; set; }
    }

    public Oberflaechendetails()
    {
        if (Json.ParseString(Godot.FileAccess.GetFileAsString(ArtenPfad)).AsGodotDictionary() is { Count: > 0 } tabelle)
        {
            var arten = tabelle["arten"].AsGodotDictionary();
            foreach (var (name, art) in tabelle["namen"].AsGodotDictionary())
                _artNamen[name.AsString()] = arten[art.AsString()].AsInt32();
            foreach (var regel in tabelle["enthaelt"].AsGodotArray())
            {
                var paar = regel.AsGodotArray();
                _artTeile.Add((paar[0].AsString(), arten[paar[1].AsString()].AsInt32()));
            }
        }
        else GD.PushError($"Oberflächendetails: {ArtenPfad} fehlt oder ist leer.");
        _artFigur = ArtVon("Figur");
        if (ResourceLoader.Exists(BibFarbePfad) && ResourceLoader.Exists(BibNormalenPfad)
            && Json.ParseString(Godot.FileAccess.GetFileAsString(BibliothekPfad)).AsGodotDictionary() is { Count: > 0 } bib)
        {
            _bibFarbe = Vorladen.Laden<TextureLayered>(BibFarbePfad);
            _bibNormalen = Vorladen.Laden<TextureLayered>(BibNormalenPfad);
            var schichten = new Dictionary<string, Schicht>();
            var liste = bib["schichten"].AsGodotArray();
            if (liste.Count > BibMax) GD.PushError($"Material-Bibliothek: {liste.Count} Schichten, der Shader kennt höchstens {BibMax}.");
            for (var i = 0; i < liste.Count && i < BibMax; i++)
            {
                var d = liste[i].AsGodotDictionary();
                var m = d["mittel"].AsGodotArray();
                schichten[d["name"].AsString()] = new Schicht(i);
                _bibKacheln[i] = (float)d["kachel"].AsDouble();
                _bibMittel[i] = new Vector3((float)m[0].AsDouble(), (float)m[1].AsDouble(), (float)m[2].AsDouble());
                _bibProjektion[i] = d["projektion"].AsString() switch { "dach" => 1, "reihen" => 2, _ => 0 };
                _bibReihe[i] = d.TryGetValue("reihe", out var reihe) ? (float)reihe.AsDouble() : 0.4f;
            }
            ReliefLaden(bib, schichten, liste.Count);
            PixelLaden(bib);
            foreach (var (name, schicht) in bib["namen"].AsGodotDictionary())
                if (schichten.TryGetValue(schicht.AsString(), out var s)) _bibliothek[name.AsString()] = s;
                else GD.PushError($"Material-Bibliothek: Schicht „{schicht}“ für „{name}“ fehlt.");
        }
        else GD.PushError($"Material-Bibliothek: {BibliothekPfad} oder die Texturen fehlen.");
    }

    /// <summary>
    /// Die Relief-Schichten einlesen, wenn beide Dateien und der Block „relief“ da sind: Eine Schicht gleichen Namens ersetzt die bisherige (Kachel, mittlere Farbe,
    /// Projektion, Reihenhöhe stehen dann in den bib_-Feldern), eine Schicht mit „neu“ bekommt die nächste Nummer hinter den bisherigen (und kennt ihre Materialnamen
    /// aus „relief.namen“). Sonst bleibt alles beim Alten.
    /// </summary>
    private void ReliefLaden(Godot.Collections.Dictionary bib, Dictionary<string, Schicht> schichten, int bisherige)
    {
        if (!bib.TryGetValue("relief", out var rv) || rv.AsGodotDictionary() is not { Count: > 0 } rel) return;
        if (!ResourceLoader.Exists(RelFarbePfad) || !ResourceLoader.Exists(RelNormalenPfad))
        {
            GD.Print("Hinweis: Relief-Texturen fehlen, es gelten die bisherigen Texturen der Modelle");
            return;
        }
        var farbe = Vorladen.Laden<TextureLayered>(RelFarbePfad);
        var normalen = Vorladen.Laden<TextureLayered>(RelNormalenPfad);
        if (farbe is null || normalen is null) return;
        var naechste = bisherige;
        var liste = rel["schichten"].AsGodotArray();
        for (var k = 0; k < liste.Count; k++)
        {
            var d = liste[k].AsGodotDictionary();
            var name = d["name"].AsString();
            int b;
            if (schichten.TryGetValue(name, out var alt)) b = alt.Nummer;
            else if (d.TryGetValue("neu", out var neu) && neu.AsBool() && naechste < BibMax) schichten[name] = new Schicht(b = naechste++);
            else continue;
            var m = d["mittel"].AsGodotArray();
            _relSchicht[b] = k + 1;
            _relTiefe[b] = (float)d["tiefe"].AsDouble();
            _relStaerke[b] = (float)d["staerke"].AsDouble();
            if (d.TryGetValue("nass", out var nass)) _relNass[b] = (float)nass.AsDouble();
            _bibKacheln[b] = (float)d["kachel"].AsDouble();
            _bibMittel[b] = new Vector3((float)m[0].AsDouble(), (float)m[1].AsDouble(), (float)m[2].AsDouble());
            _bibProjektion[b] = d["projektion"].AsString() switch { "dach" => 1, "reihen" => 2, _ => 0 };
            _bibReihe[b] = d.TryGetValue("reihe", out var reihe) ? (float)reihe.AsDouble() : 0.4f;
        }
        if (rel.TryGetValue("namen", out var namen))
            foreach (var (name, schicht) in namen.AsGodotDictionary())
                if (schichten.TryGetValue(schicht.AsString(), out var s)) _bibliothek[name.AsString()] = s;
        _relFarbe = farbe;
        _relNormalen = normalen;
    }

    /// <summary>Die Pixel-Fassung einlesen, wenn die Datei und der Block „pixel“ da sind (sonst zeigt der Pixel-Look weiter die Relief-Farbe).</summary>
    private void PixelLaden(Godot.Collections.Dictionary bib)
    {
        if (!bib.TryGetValue("pixel", out var pv) || pv.AsGodotDictionary() is not { Count: > 0 } pixel || !ResourceLoader.Exists(PixelPfad)) return;
        var liste = pixel["schichten"].AsGodotArray();
        for (var i = 0; i < liste.Count && i < BibMax; i++)
            _pixKacheln[i] = (float)liste[i].AsGodotDictionary()["kachel"].AsDouble();
        _pixFarbe = Vorladen.Laden<TextureLayered>(PixelPfad);
    }

    private float _pixel;

    /// <summary>Pixel-Look: Jeder Stoff mit Pixel-Fassung zeigt sie (grob, farbstufig, Schatten eingebacken, ohne Normale und Parallax); die übrigen zeigen die Relief-Farbe ruhig.</summary>
    public bool Pixel
    {
        get => _pixel > 0.5f;
        set
        {
            var w = value ? 1f : 0f;
            if (_pixel == w) return;
            _pixel = w;
            foreach (var s in _spiegel) s.Ziel.SetShaderParameter("bib_pixel", w);
        }
    }

    /// <summary>Schritte der Parallax-Okklusion der Relief-Texturen (0 aus; aus der Voreinstellung: Hoch 4, Ultra 8).</summary>
    public int Parallax
    {
        get => _parallax;
        set
        {
            if (_parallax == value) return;
            _parallax = value;
            foreach (var s in _spiegel) s.Ziel.SetShaderParameter("bib_pom", value);
        }
    }

    /// <summary>Stufe der Bibliothek für alle Materialien (aus der Einstellung „Boden“: Niedrig 0, Mittel 1, Hoch 2).</summary>
    public int Stufe
    {
        get => _stufe;
        set
        {
            if (_stufe == value) return;
            _stufe = value;
            foreach (var s in _spiegel) s.Ziel.SetShaderParameter("bib_stufe", value);
        }
    }

    /// <summary>Die Materialart zu einem Materialnamen: erst der genaue Name, dann das erste passende Teilwort, sonst 0 (keine Struktur).</summary>
    private int ArtVon(string name)
    {
        if (_artNamen.TryGetValue(name, out var art)) return art;
        foreach (var (teil, teilArt) in _artTeile)
            if (name.Contains(teil)) return teilArt;
        return 0;
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Materialien
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Das Material mit Struktur zu einem Ausgangsmaterial – oder null, wenn es bleiben soll: Glut, Fenster, Glas und Wasser
    /// (Namen), alles Leuchtende, Durchsichtige und Unbeschattete (Auswahlring, Baumodus, Hilfslinien), Materialien mit Textur
    /// (außer an Gebäuden, <see cref="BildStoff"/>) und Materialien ohne Struktur (Art „keine“, etwa Putz, Eisen, Leder). Auch fremde Shader bleiben (Fahnen); das
    /// Figurenmaterial (<c>figur.gdshader</c>) hängt von der Figur ab und kommt aus <see cref="FigurStoff"/>.
    /// Je Ausgangsmaterial wird nur einmal abgeleitet.
    /// </summary>
    public ShaderMaterial? Ableiten(Material? quelle)
    {
        if (quelle is null) return null;
        if (_abgeleitet.TryGetValue(quelle, out var vorhanden)) return vorhanden;
        var ziel = Erzeugen(quelle);
        if (Wetterbild.Merken(quelle is BaseMaterial3D, ziel is not null, quelle is BaseMaterial3D { AlbedoTexture: not null }, quelle.HasMeta(Wetterbild.Merkmal)))
            _abgeleitet[quelle] = ziel;
        return ziel;
    }

    // Baustelle (S2-16): dieselbe Oberfläche mit dem Schnitt des Rohbaus. Eine Fassung des Shaders für alle, je Baustelle eine Kopie
    // des Materials, weil jede ihre eigene Bauhöhe hat.
    private Shader? _rohbauShader;
    private readonly Dictionary<Material, ShaderMaterial?> _rohbau = new();

    public ShaderMaterial? RohbauStoff(Material? quelle)
    {
        if (quelle is null) return null;
        _rohbauShader ??= new Shader { Code = "#define ROHBAU\n" + _shader.Code };
        if (!_rohbau.TryGetValue(quelle, out var vorlage)) _rohbau[quelle] = vorlage = Erzeugen(quelle, variante: _rohbauShader);
        return (ShaderMaterial?)vorlage?.Duplicate();
    }

    /// <summary>Kopien aus <see cref="RohbauStoff"/> nach einem Wechsel der Einstellungen nachziehen.</summary>
    public void Nachfuehren(ShaderMaterial kopie)
    {
        kopie.SetShaderParameter("bib_stufe", _stufe);
        kopie.SetShaderParameter("bib_pom", _parallax);
        kopie.SetShaderParameter("bib_pixel", _pixel);
    }

    // Nur die abgetrennten Steinflächen bekommen die Variante mit Höhenabfrage im Vertex-Shader.
    private ShaderMaterial? _innenstein;
    private byte[]? _plattenhoehen;

    // Einmalig nur die Bodenschicht des tatsächlich geladenen Texturarrays lesen.
    public (byte[] Alpha, Vector2I Mass, float Kachel, float Tiefe) Plattenhoehen(int boden)
    {
        var mass = new Vector2I(_relFarbe!.GetWidth(), _relFarbe.GetHeight());
        if (_plattenhoehen is null)
        {
            using var bild = _relFarbe.GetLayerData(_relSchicht[boden] - 1);
            // Der Dummy-Renderer im Headless-Test liefert keine Texturdaten.
            if (bild is null || bild.IsEmpty() || (bild.IsCompressed() && bild.Decompress() != Error.Ok))
                return (Array.Empty<byte>(), mass, _bibKacheln[boden], _relTiefe[boden]);
            bild.Convert(Image.Format.Rgba8);
            var rgba = bild.GetData();
            _plattenhoehen = new byte[mass.X * mass.Y];
            for (int i = 0; i < _plattenhoehen.Length; i++) _plattenhoehen[i] = rgba[4 * i + 3];
        }
        return (_plattenhoehen, mass, _bibKacheln[boden], _relTiefe[boden]);
    }

    public ShaderMaterial? InnensteinStoff(out int boden, out int wand)
    {
        boden = wand = -1;
        if (_relFarbe is null || !_bibliothek.TryGetValue("Haustein", out var platte)
            || !_bibliothek.TryGetValue("Bruchstein", out var mauer)
            || _relSchicht[platte.Nummer] == 0 || _relSchicht[mauer.Nummer] == 0) return null;
        boden = platte.Nummer;
        wand = mauer.Nummer;
        if (_innenstein is null)
        {
            _innenstein = Erzeugen(new StandardMaterial3D { ResourceName = "Farben", Roughness = 1f },
                variante: new Shader { Code = "#define INNENSTEIN\n" + _shader.Code });
            _innenstein?.SetShaderParameter("stein_abstand", new Vector2(Innenrelief.Nah, Innenrelief.Fern));
        }
        return _innenstein;
    }

    private Shader? _innenreliefShader;
    private readonly Dictionary<Reliefstoff, ShaderMaterial> _innenrelief = new();
    private readonly Reliefwerte _reliefwerte = new();

    /// <summary>
    /// Stoff für Wand und Boden der neuen Häuser im Raum (<see cref="Innenmauer"/>): die Relief-Schicht im Ton des Hauses, einer je Regel für alle Räume.
    /// Null, wenn die Schicht fehlt.
    /// </summary>
    public ShaderMaterial? InnenreliefStoff(Reliefstoff regel)
    {
        if (_innenrelief.TryGetValue(regel, out var ziel)) return ziel;
        string name = regel == Innenflaeche.Pflaster ? "Pflaster" : "Bruchstein"; // ein Materialname, der in der Bibliothek auf die Schicht zeigt
        if (_relFarbe is null || _relNormalen is null || !_bibliothek.TryGetValue(name, out var schicht) || _relSchicht[schicht.Nummer] == 0) return null;
        ziel = Neu("Innenrelief " + regel.Schicht, _innenreliefShader ??= new Shader { Code = "#define INNENRELIEF\n" + _shader.Code });
        ziel.SetShaderParameter("bib", schicht.Nummer);
        ziel.SetShaderParameter("rel_farbe", _relFarbe);
        ziel.SetShaderParameter("rel_nr", _relNormalen);
        ziel.SetShaderParameter("rel_schicht", _relSchicht);
        ziel.SetShaderParameter("rel_tiefe", _relTiefe);
        ziel.SetShaderParameter("innen_ton", new Vector3(regel.Ton.R, regel.Ton.G, regel.Ton.B));
        ziel.SetShaderParameter("innen_oben", regel.Oben);
        ziel.SetShaderParameter("innen_ao_oben", regel.AoOben);
        ziel.SetShaderParameter("innen_sehtiefe", regel.Sehtiefe);
        ziel.SetShaderParameter("innen_fuge", regel.Fuge);
        return _innenrelief[regel] = ziel;
    }

    /// <summary>Stellt den gemeinsamen Stoff auf die Stufe des gezeigten Raums ein. Jedes Bild zu rufen kostet nichts: Gesetzt wird nur, was sich ändert.</summary>
    public void InnenreliefStellen(Reliefstoff regel, Reliefstufe stufe, int parallax)
    {
        if (InnenreliefStoff(regel) is not { } stoff || !_reliefwerte.Neu(regel, stufe, parallax, out int schritte, out float normale)) return;
        stoff.SetShaderParameter("bib_pom", schritte);
        stoff.SetShaderParameter("innen_normale", normale);
    }

    private ShaderMaterial? Erzeugen(Material quelle, float pflanzenhoehe = 0f, Shader? variante = null)
    {
        if (quelle is not BaseMaterial3D stoff) return null; // auch das Figurenmaterial: das hängt von der Figur ab (FigurStoff)
        var name = stoff.ResourceName;
        if (Behalten.Contains(name) || stoff.Transparency != BaseMaterial3D.TransparencyEnum.Disabled
            || stoff.ShadingMode == BaseMaterial3D.ShadingModeEnum.Unshaded || stoff.EmissionEnabled)
            return null;
        if (stoff.AlbedoTexture is not null) return pflanzenhoehe == 0f && stoff.HasMeta(Wetterbild.Merkmal) ? BildStoff(stoff, variante is not null) : null;
        var jeFlaeche = JeFlaeche.Contains(name);
        var art = ArtVon(name);
        var inBibliothek = _bibliothek.TryGetValue(name, out var schicht);
        if (art == 0 && !jeFlaeche && !inBibliothek && pflanzenhoehe == 0f) return null; // ohne Struktur sähe das Material genauso aus wie vorher

        var ziel = Neu(name, variante);
        if (pflanzenhoehe > 0f) ziel.SetShaderParameter("pflanzenhoehe", pflanzenhoehe);
        ziel.SetShaderParameter("farbe", stoff.AlbedoColor);
        ziel.SetShaderParameter("eckenfarbe", jeFlaeche || stoff.VertexColorUseAsAlbedo);
        ziel.SetShaderParameter("art_aus_uv", jeFlaeche);
        ziel.SetShaderParameter("art", art);
        ziel.SetShaderParameter("zonen", name == "Figur");
        ziel.SetShaderParameter("rauheit", stoff.Roughness);
        ziel.SetShaderParameter("metall", stoff.Metallic);
        ziel.SetShaderParameter("glanz", stoff.MetallicSpecular);
        if (inBibliothek) ziel.SetShaderParameter("bib", schicht.Nummer);
        if ((inBibliothek || jeFlaeche) && _bibFarbe is not null)
        {
            // Alle Schichten: Modelle mit „Farben“ tragen die Schicht je Fläche im Netz (UV.y), das Material weiß sie vorher nicht
            ziel.SetShaderParameter("bib_kacheln", _bibKacheln);
            ziel.SetShaderParameter("bib_mittel", _bibMittel);
            ziel.SetShaderParameter("bib_projektion", _bibProjektion);
            ziel.SetShaderParameter("bib_reihe", _bibReihe);
            ziel.SetShaderParameter("bib_farbe", _bibFarbe);
            ziel.SetShaderParameter("bib_nr", _bibNormalen);
            if (_relFarbe is not null && _relNormalen is not null)
            {
                ziel.SetShaderParameter("rel_farbe", _relFarbe);
                ziel.SetShaderParameter("rel_nr", _relNormalen);
                ziel.SetShaderParameter("rel_schicht", _relSchicht);
                ziel.SetShaderParameter("rel_tiefe", _relTiefe);
                ziel.SetShaderParameter("rel_staerke", _relStaerke);
                ziel.SetShaderParameter("rel_nass", _relNass);
            }
        }
        if (_pixFarbe is not null && (inBibliothek || jeFlaeche))
        {
            ziel.SetShaderParameter("pix_farbe", _pixFarbe);
            ziel.SetShaderParameter("pix_kacheln", _pixKacheln);
            ziel.SetShaderParameter("pix_aktiv", 1f);
        }
        ziel.SetShaderParameter("bib_stufe", _stufe);
        ziel.SetShaderParameter("bib_pom", _parallax);
        ziel.SetShaderParameter("bib_pixel", _pixel);
        _spiegel.Add(new Spiegel { Quelle = stoff, Ziel = ziel, Zuletzt = stoff.AlbedoColor });
        return ziel;
    }

    private Shader? _bildShader, _bildRohbauShader;

    /// <summary>
    /// Stoff eines Gebäudes mit eigenem Bild (Kölner Dom, Schmieden; Regeln in <see cref="Wetterbild"/>): dieselben Bilder und Werte wie im Ausgangsmaterial,
    /// gezeichnet von der Fassung <c>EIGENES_BILD</c> des Shaders, die Schnee und Nässe kennt. Ohne Wetter sieht er aus wie vorher, darum auch kein Moos.
    /// <paramref name="rohbau"/>: dazu der Schnitt der Baustelle (<see cref="RohbauStoff"/>). Null mit Warnung, wenn der Stoff etwas nutzt, das die Fassung nicht kann.
    /// </summary>
    private ShaderMaterial? BildStoff(BaseMaterial3D stoff, bool rohbau)
    {
        var name = stoff.ResourceName;
        var hoehenkarte = stoff.HeightmapTexture is not null;
        if (!Wetterbild.Geeignet(true, false, stoff.CullMode == BaseMaterial3D.CullModeEnum.Disabled, hoehenkarte) || stoff.Uv1Scale != Vector3.One
            || stoff.Uv1Offset != Vector3.Zero || stoff.Uv1Triplanar || stoff.TextureFilter != BaseMaterial3D.TextureFilterEnum.LinearWithMipmaps)
        {
            if (!hoehenkarte) GD.PushWarning($"Wetterbild: „{name}“ bleibt ohne Schnee und Nässe (nicht doppelseitig, eigene UV-Lage oder anderer Filter).");
            return null;
        }
        var ziel = Neu(name, rohbau
            ? _bildRohbauShader ??= new Shader { Code = "#define ROHBAU\n#define EIGENES_BILD\n" + _shader.Code }
            : _bildShader ??= new Shader { Code = "#define EIGENES_BILD\n" + _shader.Code });
        ziel.SetShaderParameter("farbe", stoff.AlbedoColor);
        ziel.SetShaderParameter("eckenfarbe", stoff.VertexColorUseAsAlbedo);
        ziel.SetShaderParameter("ecken_linear", !stoff.VertexColorIsSrgb);
        ziel.SetShaderParameter("rauheit", stoff.Roughness);
        ziel.SetShaderParameter("metall", stoff.Metallic);
        ziel.SetShaderParameter("glanz", stoff.MetallicSpecular);
        ziel.SetShaderParameter("bild_farbe", stoff.AlbedoTexture!);
        if (stoff.RoughnessTexture is { } rau) ziel.SetShaderParameter("bild_rau", rau);
        if (stoff.MetallicTexture is { } metall) ziel.SetShaderParameter("bild_metall", metall);
        if (stoff.NormalEnabled && stoff.NormalTexture is { } normale)
        {
            ziel.SetShaderParameter("bild_normale", normale);
            ziel.SetShaderParameter("bild_normale_staerke", stoff.NormalScale);
        }
        if (stoff.AOEnabled && stoff.AOTexture is { } verdeckung)
        {
            ziel.SetShaderParameter("bild_ao", verdeckung);
            ziel.SetShaderParameter("bild_ao_uv2", stoff.AOOnUV2);
            ziel.SetShaderParameter("bild_ao_licht", stoff.AOLightAffect);
        }
        ziel.SetShaderParameter("s7_auftrag", new Vector2(0f, 0.62f)); // Schnee wie auf den übrigen Dächern, kein Moos
        if (Wetterbild.Schicht(name) is { } deckung && _bibliothek.TryGetValue(deckung, out var schicht))
        {
            ziel.SetShaderParameter("bib", schicht.Nummer);
            ziel.SetShaderParameter("bib_projektion", _bibProjektion);
            ziel.SetShaderParameter("bib_reihe", _bibReihe);
            ziel.SetShaderParameter("rel_schicht", _relSchicht);
            ziel.SetShaderParameter("rel_nass", _relNass);
        }
        ziel.SetShaderParameter("bib_stufe", _stufe);
        _spiegel.Add(new Spiegel { Quelle = stoff, Ziel = ziel, Zuletzt = stoff.AlbedoColor });
        return ziel;
    }

    /// <summary>
    /// Das Material einer Figur: Zone und Grundfarbe je Fläche stehen im Netz (UV.x, Eckenfarbe), die Farben von Gewand, Haut,
    /// Haar … stehen als Uniforms im Figurenmaterial der Tracht (<c>figur.gdshader</c>, eines je Tracht). Hier wird daraus je Tracht ein
    /// Material mit Oberflächendetails, ebenfalls mit gewöhnlichen Uniforms (keine Instanz-Uniforms: deren Puffer ist knapp).
    /// </summary>
    private ShaderMaterial FigurStoff(ShaderMaterial figurStoff)
    {
        Color Farbe(string name, Color vorgabe) => figurStoff.GetShaderParameter(name) is { VariantType: Variant.Type.Color } v ? v.AsColor() : vorgabe;
        var tracht = new Tracht(Farbe("gewand", new Color(0.5f, 0.4f, 0.3f)), Farbe("beinkleid", new Color(0.35f, 0.3f, 0.25f)),
                                Farbe("haut", new Color(0.85f, 0.66f, 0.52f)), Farbe("haar", new Color(0.3f, 0.2f, 0.12f)), Farbe("kopfbedeckung", new Color(0.6f, 0.5f, 0.3f)),
                                figurStoff.GetShaderParameter("bart").AsBool()); // Zone 6: Bart der Passanten mit Skelett
        if (_trachten.TryGetValue(tracht, out var vorhanden)) return vorhanden;
        var figur = Neu("Figur");
        figur.SetShaderParameter("eckenfarbe", true);
        figur.SetShaderParameter("art_aus_uv", true);
        figur.SetShaderParameter("art", _artFigur);
        figur.SetShaderParameter("zonen", true);
        figur.SetShaderParameter("gewand", tracht.Gewand);
        figur.SetShaderParameter("beinkleid", tracht.Beinkleid);
        figur.SetShaderParameter("haut", tracht.Haut);
        figur.SetShaderParameter("haar", tracht.Haar);
        figur.SetShaderParameter("kopfbedeckung", tracht.Kopf);
        figur.SetShaderParameter("bart", tracht.Bart);
        figur.SetShaderParameter("rauheit", 0.9f); // wie figur.gdshader
        return _trachten[tracht] = figur;
    }

    private ShaderMaterial Neu(string name, Shader? variante = null)
    {
        var material = new ShaderMaterial { Shader = variante ?? _shader, ResourceName = name };
        material.SetShaderParameter("strukturen", _strukturen);
        return material;
    }

    /// <summary>
    /// Zieht die Farbe der abgeleiteten Materialien nach, wenn das Spiel das Ausgangsmaterial umgefärbt hat (Hausfarbe, Laub, Werkstück).
    /// Reihum, etwa alle 10 Bilder ist jedes einmal dran: eine Abfrage je Material kostet wenig, alle zugleich wären zu viel.
    /// </summary>
    public void Abgleichen()
    {
        if (_spiegel.Count == 0) return;
        var anzahl = Math.Max(128, _spiegel.Count / 10 + 1);
        for (var i = 0; i < anzahl && i < _spiegel.Count; i++)
        {
            _naechster = (_naechster + 1) % _spiegel.Count;
            var s = _spiegel[_naechster];
            var farbe = s.Quelle.AlbedoColor;
            if (farbe == s.Zuletzt) continue;
            s.Zuletzt = farbe;
            s.Ziel.SetShaderParameter("farbe", farbe);
        }
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Knoten
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Gibt dem Knoten beim RenderingServer die Materialien mit Struktur. Maßgeblich ist, was das Spiel am Knoten eingestellt hat:
    /// ein <see cref="GeometryInstance3D.MaterialOverride"/> gilt für alle Flächen, sonst je Fläche die Überschreibung des Knotens
    /// oder das Material des Netzes. Wiederholbar: Nach einer Änderung am Knoten stellt ein neuer Aufruf alles wieder richtig.
    /// </summary>
    public void Umstellen(MeshInstance3D knoten, bool kantenVorhanden = false)
    {
        // Die Nahnetze wechseln mit dem Blick. Ihr fertiges Material liegt direkt auf
        // der Instanz, der Kantenspeicher darf diese kurzlebigen Netze nicht festhalten.
        if (_innenstein != null && knoten.MaterialOverride == _innenstein) return;
        if (!kantenVorhanden) KantenEinbauen(knoten);
        if (knoten.Mesh is not { } netz) return;
        var instanz = knoten.GetInstance();
        if (knoten.MaterialOverride is { } alles)
        {
            var ziel = alles is ShaderMaterial { Shader.ResourcePath: FigurShaderPfad } figur ? FigurStoff(figur) : Ableiten(alles) ?? alles;
            RenderingServer.InstanceGeometrySetMaterialOverride(instanz, ziel.GetRid());
            return;
        }
        RenderingServer.InstanceGeometrySetMaterialOverride(instanz, new Rid());
        for (var i = 0; i < netz.GetSurfaceCount(); i++)
        {
            var ueberschrieben = knoten.GetSurfaceOverrideMaterial(i);
            var ziel = Ableiten(ueberschrieben ?? netz.SurfaceGetMaterial(i)) ?? ueberschrieben;
            RenderingServer.InstanceSetSurfaceOverrideMaterial(instanz, i, ziel?.GetRid() ?? new Rid());
        }
    }

    /// <summary>
    /// Das Material, das <see cref="Umstellen"/> dem RenderingServer für Fläche <paramref name="flaeche"/> gibt (mit Struktur, sonst das des Knotens bzw. Netzes),
    /// und ob es als Überschreibung für alle Flächen gilt. Für das gerasterte Blenden der Karren (<see cref="Ditherblende"/>).
    /// </summary>
    public (Material? Stoff, bool Alles) Gezeigt(MeshInstance3D knoten, int flaeche)
    {
        if (knoten.MaterialOverride is { } alles)
            return (alles is ShaderMaterial { Shader.ResourcePath: FigurShaderPfad } figur ? FigurStoff(figur) : Ableiten(alles) ?? alles, true);
        var eigen = knoten.GetSurfaceOverrideMaterial(flaeche) ?? knoten.Mesh?.SurfaceGetMaterial(flaeche);
        return (Ableiten(eigen) ?? eigen, false);
    }

    private readonly Dictionary<Mesh, Mesh?> _kantenNetze = new();
    private readonly HashSet<Mesh> _kantenKopien = new();

    /// <summary>Anzahl der Netze mit Kantendaten und echter Kanten darin (für Meldungen und Tests).</summary>
    public int KantenNetzeAnzahl { get; private set; }
    public int KantenAnzahl { get; private set; }

    /// <summary>
    /// Tauscht das Netz eines unbewegten Knotens gegen eine Kopie mit Kantendaten (<see cref="OberflaechenKanten"/>), wenn ein Material der Bibliothek darauf liegt. Einmal je Netz
    /// berechnet; Knoten mit Haut oder Formen und alles ohne Bibliotheksstoff bleiben, wie sie sind (der Shader sieht dann Nullen und ändert nichts).
    /// </summary>
    /// <summary>Metaangabe eines Knotens, dessen Netz keine Kantendaten bekommt (große Netze, die nur fern zu sehen sind).</summary>
    public const string OhneKanten = "ohne_kanten";

    private void KantenEinbauen(MeshInstance3D knoten)
    {
        if (knoten.Mesh is not { } netz || knoten.Skin is not null || knoten.HasMeta(OhneKanten)) return;
        var mit = MitKanten(netz);
        if (mit != netz) knoten.Mesh = mit;
    }

    /// <summary>
    /// Rechnet die Kantendaten vieler Netze auf allen Kernen vor (hinter dem Ladebild kommen Dutzende in einem Bild). Gelesen und gebaut wird im
    /// Hauptfaden in der Reihenfolge der Knoten, gerechnet dieselbe Rechnung wie einzeln – das Ergebnis ist bitgleich.
    /// </summary>
    public void KantenVorrechnen(IEnumerable<MeshInstance3D> knoten)
    {
        if (_bibFarbe is null) return;
        var auftraege = new List<OberflaechenKanten.Auftrag>();
        var gesehen = new HashSet<Mesh>();
        foreach (var teil in knoten)
        {
            if (_innenstein != null && teil.MaterialOverride == _innenstein) continue;
            if (teil.Mesh is not { } netz || teil.Skin is not null || teil.HasMeta(OhneKanten)) continue;
            if (_kantenKopien.Contains(netz) || _kantenNetze.ContainsKey(netz) || !gesehen.Add(netz) || !HatBibliotheksstoff(netz)) continue;
            if (OberflaechenKanten.Lesen(netz) is { } auftrag) auftraege.Add(auftrag);
            else _kantenNetze[netz] = null;
        }
        if (auftraege.Count < 2) return; // eins allein rechnet MitKanten selbst
        System.Threading.Tasks.Parallel.ForEach(auftraege, OberflaechenKanten.Rechnen);
        foreach (var auftrag in auftraege)
        {
            var kopie = OberflaechenKanten.Bauen(auftrag, out var anzahl);
            if (kopie is not null) { _kantenKopien.Add(kopie); KantenNetzeAnzahl++; KantenAnzahl += anzahl; }
            _kantenNetze[auftrag.Original] = kopie;
        }
    }

    /// <summary>Das Netz mit Kantendaten, wenn ein Stoff der Bibliothek darauf liegt, sonst das Netz selbst.</summary>
    public Mesh MitKanten(Mesh netz)
    {
        if (_kantenKopien.Contains(netz)) return netz;
        if (!_kantenNetze.TryGetValue(netz, out var kopie))
        {
            kopie = null;
            if (_bibFarbe is not null && HatBibliotheksstoff(netz))
            {
                kopie = OberflaechenKanten.Berechnen(netz, out var anzahl);
                if (kopie is not null) { _kantenKopien.Add(kopie); KantenNetzeAnzahl++; KantenAnzahl += anzahl; }
            }
            _kantenNetze[netz] = kopie;
        }
        return kopie ?? netz;
    }

    /// <summary>Liegt auf mindestens einer Fläche ein Stoff der Bibliothek (mit Schicht je Fläche oder nach Namen), aber keine Figur und kein eigenes Bild?</summary>
    private bool HatBibliotheksstoff(Mesh netz)
    {
        for (var i = 0; i < netz.GetSurfaceCount(); i++)
            if (netz.SurfaceGetMaterial(i) is BaseMaterial3D { AlbedoTexture: null } m && Ableiten(m) is not null && m.ResourceName != "Figur"
                && (JeFlaeche.Contains(m.ResourceName) || _bibliothek.ContainsKey(m.ResourceName))) return true;
        return false;
    }

    /// <summary>Gibt dem RenderingServer wieder an, was das Spiel am Knoten eingestellt hat – so, als hätte es die Oberflächendetails nie gegeben.</summary>
    public static void Zuruecksetzen(MeshInstance3D knoten)
    {
        var instanz = knoten.GetInstance();
        RenderingServer.InstanceGeometrySetMaterialOverride(instanz, knoten.MaterialOverride?.GetRid() ?? new Rid());
        for (var i = 0; i < (knoten.Mesh?.GetSurfaceCount() ?? 0); i++)
            RenderingServer.InstanceSetSurfaceOverrideMaterial(instanz, i, knoten.GetSurfaceOverrideMaterial(i)?.GetRid() ?? new Rid());
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  MultiMesh
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Eigene Fassung je Netz, weil auch Hecken und Gebäude das Laubmaterial teilen.
    /// Jahreszeit und Bibliotheksstufe folgen wie bei allen anderen Oberflächen über den Spiegel.</summary>
    public void PflanzenNetzVormerken(Mesh original, Action<Mesh>? kit = null)
    {
        if (_netze.ContainsKey(original)) return;
        // Nur MultiMeshes erhalten die Kopie über Netz(). Das Backen von Restflächen braucht das Original.
        var kopie = (Mesh)original.Duplicate();
        if (kit is not null) kit(kopie); // Blattkarten mit Transparenz
        else
        {
            var hoehe = Mathf.Max(original.GetAabb().End.Y, 0.1f);
            for (var i = 0; i < original.GetSurfaceCount(); i++)
                if (original.SurfaceGetMaterial(i) is BaseMaterial3D quelle && Erzeugen(quelle, hoehe) is { } stoff)
                    kopie.SurfaceSetMaterial(i, stoff);
        }
        _netzOriginale[kopie] = original;
        _netze[original] = kopie;
    }

    /// <summary>
    /// Das Netz mit den Materialien mit Struktur: eine Kopie des Originals, einmal je Netz. Ein Netz, das schon eine Kopie ist, bleibt,
    /// wie es ist. Die Flächen ohne abgeleitetes Material (Glut, Glas, Art „keine“ …) behalten ihr Material.
    /// </summary>
    public Mesh Netz(Mesh original)
    {
        if (_netzOriginale.ContainsKey(original)) return original;
        if (_netze.TryGetValue(original, out var kopie)) return kopie;
        if (Enumerable.Range(0, original.GetSurfaceCount()).All(i => Ableiten(original.SurfaceGetMaterial(i)) is null))
            return _netze[original] = original; // nichts mit Struktur: keine Kopie nötig
        var neu = new ArrayMesh();
        for (var i = 0; i < original.GetSurfaceCount(); i++)
        {
            var daten = original.SurfaceGetArrays(i);
            neu.AddSurfaceFromArrays((original as ArrayMesh)?.SurfaceGetPrimitiveType(i) ?? Mesh.PrimitiveType.Triangles,
                daten, null, Dachreihen.Fernstufe(original, i, daten));
            var stoff = original.SurfaceGetMaterial(i);
            neu.SurfaceSetMaterial(i, Ableiten(stoff) ?? stoff);
        }
        _netze[original] = neu;
        _netzOriginale[neu] = original;
        return neu;
    }

    /// <summary>Stellt das Netz eines MultiMesh auf die Kopie mit Struktur um (auch nach einem Netzwechsel, etwa im Winter).</summary>
    public void Umstellen(MultiMeshInstance3D knoten)
    {
        if (knoten.Multimesh is { Mesh: { } netz } vielfach) vielfach.Mesh = Netz(netz);
    }

    /// <summary>Gibt einem MultiMesh sein Original-Netz zurück.</summary>
    public void Zuruecksetzen(MultiMeshInstance3D knoten)
    {
        if (knoten.Multimesh is { Mesh: { } netz } vielfach && _netzOriginale.TryGetValue(netz, out var original)) vielfach.Mesh = original;
    }
}
