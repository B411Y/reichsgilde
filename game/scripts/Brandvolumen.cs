using Godot;
using Datei = Godot.FileAccess;

namespace Reichsgilde;

/// <summary>Eine gepackte Folge für alle 3D-Stufen und Häuser. Nur die beiden Zeitbilder binden.</summary>
internal sealed class Brandvolumen
{
    private sealed record Daten(Brandfolge Kopf, ImageTexture3D[] Bilder, Shader Shader, int Schritte, int Licht);
    private static WeakReference<Daten>? _geteilt;
    private static Voreinstellung _geladen;
    private static readonly HashSet<Voreinstellung> Fehlend = new();

    // Wie beim Wetter bleiben eigene Grafikeinstellungen wirksam, auch wenn nur ein Regler abweicht.
    internal static Voreinstellung Stufe => Fenster.AktuelleWettereffekte switch
    {
        Wettereffekte.Niedrig => Voreinstellung.Niedrig,
        Wettereffekte.Mittel => Voreinstellung.Mittel,
        _ when Fenster.AktuelleVoreinstellung == Voreinstellung.Ultra => Voreinstellung.Ultra,
        _ => Voreinstellung.Hoch
    };

    private const string Pfad = "res://assets/texturen/feuer/" + Brandfolge.Datei;
    private static string Cache => ProjectSettings.GlobalizePath($"user://feuer_cache/{Brandfolge.Pruefsumme}.f3d");
    private static Task<WeakReference<byte[]>>? _vorlauf;

    /// <summary>Entpackt der Vorlauf noch? (Fenster.Beenden wartet darauf.)</summary>
    internal static bool Laeuft => _vorlauf is { IsCompleted: false };

    private static byte[] Paket()
    {
        using var datei = Datei.Open(Pfad, Datei.ModeFlags.Read);
        if (datei is null) throw new IOException(Datei.GetOpenError().ToString());
        var laenge = datei.GetLength();
        if (laenge is 0 or > 30_000_000) throw new InvalidDataException("Ungültige Paketgröße.");
        return datei.GetBuffer((long)laenge);
    }

    // Nach den Grafikoptionen nur die kalte Folge vorziehen. Godot-Zugriffe und Texturaufbau
    // bleiben auf dem Hauptfaden. Ohne Brand darf der Speicher sofort wieder frei werden.
    internal static void Vorladen()
    {
        if (_vorlauf != null || Stufe == Voreinstellung.Niedrig || OS.GetCmdlineUserArgs().Contains("--vorladen=0")) return;
        var cache = Cache;
        if (File.Exists(cache) || !Datei.FileExists(Pfad)) return;
        try
        {
            var paket = Paket();
            _vorlauf = Task.Run(() => new WeakReference<byte[]>(Entpacken(paket, cache)));
        }
        catch (Exception e) when (e is IOException or InvalidDataException)
        {
            GD.PushWarning($"[feuer] Vorladen fehlgeschlagen: {e.Message}");
        }
    }

    private static byte[] Entpacken(byte[] paket, string cache)
    {
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        var roh = Brandfolge.Entpacken(paket);
        var entpackt = uhr.ElapsedMilliseconds;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(cache)!);
            using var ziel = new FileStream(cache, FileMode.CreateNew, System.IO.FileAccess.Write, FileShare.None);
            ziel.Write(roh);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Schreibgeschützt, belegt oder Cache beschädigt: geprüfte Daten aus dem Speicher nutzen.
        }
        // erstes Laden (kein Cache): Dauer des Entpackens, Größe und Prüfsumme (SHA-256 wurde in Brandfolge.Entpacken geprüft)
        GD.Print($"[feuer] F5 entpackt: {entpackt} ms, geschrieben nach {cache} in {uhr.ElapsedMilliseconds - entpackt} ms, {roh.Length} Byte, SHA-256 {Brandfolge.Pruefsumme} (geprüft)");
        return roh;
    }

    private static byte[] Rohdaten(out string quelle)
    {
        if (_vorlauf is { } auftrag)
        {
            _vorlauf = null;
            quelle = "vorgeladen";
            if (auftrag.GetAwaiter().GetResult().TryGetTarget(out var daten)) return daten;
        }
        var cache = Cache;
        if (File.Exists(cache))
        {
            try
            {
                using var datei = File.OpenRead(cache);
                if (datei.Length == Brandfolge.Bytes)
                {
                    var roh = new byte[Brandfolge.Bytes];
                    datei.ReadExactly(roh);
                    quelle = "Cache";
                    if (Brandfolge.Passt(roh)) return roh;
                }
                GD.PushWarning("[feuer] Cache ungültig, lese das Paket.");
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                GD.PushWarning($"[feuer] Cache nicht lesbar: {e.Message}");
            }
        }
        quelle = "gzip";
        return Entpacken(Paket(), cache);
    }

    private static Daten? Laden(Voreinstellung stufe)
    {
        if (stufe == Voreinstellung.Niedrig || Fehlend.Contains(stufe)) return null;
        if (_geladen == stufe && _geteilt != null && _geteilt.TryGetTarget(out var daten)) return daten;
        var (schritte, licht) = stufe switch
        {
            Voreinstellung.Mittel => (48, 3),
            Voreinstellung.Ultra => (192, 8),
            _ => (96, 5)
        };
        try
        {
            var uhr = System.Diagnostics.Stopwatch.StartNew();
            var roh = Rohdaten(out var quelle);
            var kopf = Brandfolge.Lesen(roh[..Brandfolge.Kopf], (ulong)roh.Length);
            var ladezeit = uhr.ElapsedMilliseconds;
            var shader = GD.Load<Shader>("res://assets/shader/feuer_volumen.gdshader");
            if (shader is null) throw new InvalidDataException("Shader fehlt.");
            bool halb = stufe == Voreinstellung.Mittel;
            int faktor = halb ? 2 : 1;
            int breite = kopf.Breite / faktor, hoehe = kopf.Hoehe / faktor, tiefe = kopf.Tiefe / faktor;
            var bytes = new byte[breite * hoehe * 2];
            var bilder = new ImageTexture3D[kopf.Bilder];
            for (int i = 0; i < bilder.Length; i++)
            {
                var schichten = new Godot.Collections.Array<Image>();
                for (int z = 0; z < tiefe; z++)
                {
                    kopf.SchichtLesen(roh, i, z, halb, bytes);
                    using var bild = Image.CreateFromData(breite, hoehe, false, Image.Format.Rg8, bytes);
                    schichten.Add(bild);
                }
                var textur = new ImageTexture3D();
                var fehler = textur.Create(Image.Format.Rg8, breite, hoehe, tiefe, false, schichten);
                if (fehler != Error.Ok) throw new InvalidDataException(fehler.ToString());
                schichten.Clear();
                bilder[i] = textur;
            }
            GD.Print($"[feuer] 3D {stufe}: {breite}x{hoehe}x{tiefe}, {bilder.Length} Bilder, {schritte}/{licht} Schritte, {quelle} {ladezeit} ms, gesamt {uhr.ElapsedMilliseconds} ms");
            _geladen = stufe;
            daten = new Daten(kopf, bilder, shader, schritte, licht);
            _geteilt = new(daten);
            return daten;
        }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            Fehlend.Add(stufe);
            GD.PushWarning($"[feuer] {Pfad}: {e.Message} – Bildfolge als Ersatz.");
            return null;
        }
    }

    private readonly MeshInstance3D _kasten;
    private readonly ShaderMaterial _stoff;
    private readonly Daten _daten;
    private readonly float _phase, _mass;
    private int _bild = -1;

    internal static Brandvolumen? Bauen(Node3D haus, Vector3 fuss, float mass, float phase, bool fenster) =>
        Laden(Stufe) is { } daten ? new(haus, daten, fuss, mass, phase, fenster) : null;

    private Brandvolumen(Node3D haus, Daten daten, Vector3 fuss, float mass, float phase, bool fenster)
    {
        (_daten, _phase, _mass) = (daten, phase, mass);
        var k = daten.Kopf;
        var groesse = new Vector3(k.X, k.Y, k.Z);
        _stoff = new ShaderMaterial { Shader = daten.Shader, RenderPriority = 3 };
        _stoff.SetShaderParameter("groesse", groesse);
        _stoff.SetShaderParameter("dichte_max", k.Dichte);
        _stoff.SetShaderParameter("flamme_max", k.Flamme);
        _stoff.SetShaderParameter("schritte", fenster ? daten.Schritte / 2 : daten.Schritte);
        _stoff.SetShaderParameter("licht_schritte", fenster ? 1 : daten.Licht);
        _kasten = new MeshInstance3D
        {
            Name = fenster ? "Fenstervolumen" : "Dachvolumen",
            Mesh = new BoxMesh { Size = groesse }, MaterialOverride = _stoff,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false,
            Rotation = Vector3.Up * (phase * Mathf.Tau)
        };
        _fuss = fuss;
        haus.AddChild(_kasten);
    }

    private readonly Vector3 _fuss;
    internal void Abbauen() => _kasten.QueueFree();

    internal void Setzen(float flamme, float rauch, float wachstum, Vector3 sonne)
    {
        _kasten.Visible = flamme > 0.01f || rauch > 0.01f;
        if (!_kasten.Visible) return;
        _kasten.Layers = Feuer.Ebene;
        var mass = _mass * Mathf.Clamp(wachstum, 0.55f, 1.15f);
        _kasten.Scale = Vector3.One * mass;
        // Emitter beginnt 0,8 m über dem Boden des Bakes. Leicht ins Dach bzw. in die Öffnung versenken.
        _kasten.Position = _fuss + Vector3.Up * ((_daten.Kopf.Y * 0.5f - 0.9f) * mass);
        var (a, b, t) = _daten.Kopf.Bildpaar(Feuer.Zeit, _phase);
        if (a != _bild)
        {
            _stoff.SetShaderParameter("bild_a", _daten.Bilder[a]);
            _stoff.SetShaderParameter("bild_b", _daten.Bilder[b]);
            _bild = a;
        }
        _stoff.SetShaderParameter("mischung", t);
        _stoff.SetShaderParameter("tag", Feuer.Umgebung);
        _stoff.SetShaderParameter("sonne_richtung", sonne);
        _stoff.SetShaderParameter("sonne_farbe", Vector3.One * Feuer.Umgebung);
        _stoff.SetShaderParameter("umgebung_farbe", Vector3.One * (0.35f * Feuer.Umgebung));
        _stoff.SetShaderParameter("deckung", 1.3f * rauch);
        _stoff.SetShaderParameter("glut_flacker", flamme);

    }
}