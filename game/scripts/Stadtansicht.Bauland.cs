using Godot;
using Reichsgilde.Core.Bauen;

namespace Reichsgilde;

/// <summary>
/// Freies Bauland ist kein nackter Lehm (Wunsch des Nutzers 03.12.2026) – ein Teil der <c>partial class Stadtansicht</c>, nur Darstellung.
/// <list type="bullet">
/// <item><b>Gras</b>: Die Bauzonen in der Mauer (Kern, Mauerring) bekommen wie die Restflächen mit Rasen die Maske, in der der Stadtlehm weicht
/// (<see cref="BaulandStempeln"/>, einmal beim Laden vor dem Boden); darunter wächst der Grasteppich wie überall. Der Boden ändert sich nicht mehr, wenn gebaut wird:
/// Ein Haus verdeckt das Gras unter sich, daneben bleibt es als Hof stehen.</item>
/// <item><b>Gärten</b>: Auf einem Teil der Kästen der Bauzonen (<see cref="BaulandAnteil"/> von 100, fest aus Karte, Zone und Lage des Kastens gewürfelt) stehen die Teile des
/// Themas „garten“ aus <c>restflaechen.json</c> (Zaun, Kraut, Eimer, Blumen) mit Beeten im Boden – dieselbe Füllung wie bei den Restflächen
/// (<c>Stadtansicht.Restflaechen.cs</c>, <c>Stadtansicht.Fuellbacken.cs</c>), unter dem Namen „BL_&lt;Zone&gt;“.</item>
/// <item><b>Bauen und Abriss</b>: <see cref="BaulandNachfuehren"/> liest einmal je Sekunde die belegten Flächen (<see cref="GrasSperrflaechen"/>: Grundstücke, Häuser der Zeilen, Plätze);
/// ändern sie sich, prüft es nur die Kästen an den geänderten Flächen (<see cref="Baulandbelegung"/>), und <see cref="FuellZellenBilden"/> ersetzt nur die Zellen, deren Teile sich
/// dadurch ändern. Kästen unter oder dicht an einem Haus entfallen; nach einem Abriss kommen sie wieder. Die Bauregeln, Wege und die Wirtschaft sehen davon nichts.</item>
/// </list>
/// Aus mit <c>--bauland=0</c> (nur für Vergleiche).
/// </summary>
public partial class Stadtansicht
{
    /// <summary>Wie viele von 100 Kästen einer Bauzone einen Garten tragen (der Rest bleibt Wiese).</summary>
    private const int BaulandAnteil = 28;

    private static bool BaulandAus => Wasserarten.Startoption("bauland") is "0" or "aus" or "nein";

    /// <summary>
    /// Prüfhilfe <c>--baulandprobe=&lt;x&gt;,&lt;z&gt;,&lt;ein&gt;,&lt;aus&gt;</c> (nur für Bilder): von Sekunde <c>ein</c> bis <c>aus</c> nach Programmstart gilt ein Haus von 14 × 14 m um x, z als gebaut –
    /// zeigt, dass die Gärten weichen und nach dem Abriss zurückkommen, ohne einen Leerstand abreißen zu müssen (der entsteht in einer frischen Partie nicht). Der Kern merkt nichts davon.
    /// </summary>
    private static readonly string? BaulandProbeOption = Wasserarten.Startoption("baulandprobe");
    private readonly ulong _baulandStart = Time.GetTicksMsec();

    /// <summary>Die belegten Flächen für die Gärten: <see cref="GrasSperrflaechen"/> und, nur mit der Prüfhilfe und in ihrem Zeitfenster, das Probehaus.</summary>
    private List<Baulandbelegung.Flaeche> BaulandSperren(bool rohbauten = true)
    {
        var liste = GrasSperrflaechen(rohbauten);
        foreach (var p in _proben)
            liste.Add((new Vector2((float)p.Mitte.X, (float)p.Mitte.Z), 0f, new Vector2((float)p.Breite / 2, (float)p.Tiefe / 2)));
        if (BaulandProbeOption?.Split(',') is { Length: 4 } t
            && float.TryParse(t[0], System.Globalization.CultureInfo.InvariantCulture, out var x) && float.TryParse(t[1], System.Globalization.CultureInfo.InvariantCulture, out var z)
            && double.TryParse(t[2], System.Globalization.CultureInfo.InvariantCulture, out var ein) && double.TryParse(t[3], System.Globalization.CultureInfo.InvariantCulture, out var aus)
            && (Time.GetTicksMsec() - _baulandStart) / 1000.0 is var jetzt && jetzt >= ein && jetzt < aus)
            liste.Add((new Vector2(x, z), 0f, new Vector2(7, 7)));
        return liste.ConvertAll(f => new Baulandbelegung.Flaeche(f.Mitte.X, f.Mitte.Y, f.Drehung, f.Halb.X, f.Halb.Y));
    }

    /// <summary>Die belegten Flächen, nach denen die Füllung gerade steht, und ihre Kennzahl.</summary>
    private List<Baulandbelegung.Flaeche> _baulandBelegt = new();
    private long _baulandStand = long.MinValue;
    private double _baulandUhr;

    /// <summary>Die Bauzonen in der Mauer als Restflächen („BL_&lt;Zone&gt;“, Thema Garten); ohne Rezept oder bei <c>--bauland=0</c> keine.</summary>
    private static IEnumerable<Restflaeche> BaulandFlaechen(Stadtkarte karte)
    {
        if (BaulandAus) yield break;
        foreach (var z in karte.Bauzonen.Where(z => z.Art is Lage.Kern or Lage.Mauerring && z.Flaeche.Count >= 3))
            yield return new Restflaeche { Kennung = "BL_" + z.Kennung, Art = z.Art, Grund = Restflaeche.Klein, Flaeche = z.Flaeche, Thema = "garten" };
    }

    private static bool BaulandGewaehlt(Stadtkarte karte, string kennung, Fuellkasten kasten) =>
        Restflaechenfuellung.Wuerfel(karte.Kennung + "/" + kennung, kasten.I, kasten.J, 7) % 100 < BaulandAnteil;

    /// <summary>Die Gärten der Bauzonen für <see cref="_fuellFlaechen"/>: nur die gewürfelten Kästen.</summary>
    private void BaulandAusKarte(Stadtkarte karte, Fuellrezepte rezepte)
    {
        if (_entwurf is not null || !rezepte.Themen.TryGetValue("garten", out var formate)) return; // in der Kartenwerkstatt bleiben die Bauzonen farbig und leer
        foreach (var r in BaulandFlaechen(karte))
        {
            _fuellThemen![r.Kennung] = "garten";
            var kaesten = new List<(Fuellkasten, List<Fuellteil>)>();
            foreach (var kasten in Restflaechenfuellung.Zerlegen(Restflaechenfuellung.Felder(r)))
                if (BaulandGewaehlt(karte, r.Kennung, kasten))
                    kaesten.Add((kasten, formate.TryGetValue(kasten.Format, out var teile) ? KastenFuellen(teile, karte.Kennung, r.Kennung, kasten) : new List<Fuellteil>()));
            _fuellFlaechen[r.Kennung] = kaesten;
        }
    }

    /// <summary>Gras (Maske) und Beete der Bauzonen in den Boden stempeln; gibt die Zahl der Zonen mit Rasen zurück.</summary>
    private int BaulandStempeln(Stadtkarte karte, Fuellrezepte rezepte, Bodenraster boden)
    {
        if (RasenAus || rezepte.Rasen is not { } rasen) return 0;
        var (n, zeigen) = (0, rezepte.Themen.TryGetValue("garten", out var formate) && rasen.Beet is not null);
        foreach (var z in BaulandFlaechen(karte))
        {
            var ecken = (IReadOnlyList<(double X, double Z)>)z.Flaeche.Select(p => (p[0], p[1])).ToList();
            var saat = (int)Restflaechenfuellung.Wuerfel(karte.Kennung + "/" + z.Kennung, 5);
            if (ecken.Any(p => InDerStadt(new Vector3((float)p.X, 0, (float)p.Z))))
            {
                (_rasenMaske ??= new Bodenraster()).Stempeln(new[] { ecken }, rasen.Maske with { Saat = saat });
                _rasenInDerMauer++;
                n++;
            }
            if (!zeigen) continue;
            var beete = new List<IReadOnlyList<(double X, double Z)>>();
            foreach (var kasten in Restflaechenfuellung.Zerlegen(Restflaechenfuellung.Felder(z)))
            {
                if (!BaulandGewaehlt(karte, z.Kennung, kasten) || !formate!.TryGetValue(kasten.Format, out var anordnung)) continue;
                var (lage, _) = KastenLage(karte.Kennung, z.Kennung, kasten);
                foreach (var t in anordnung.Where(t => t.Art == "raster"))
                {
                    var (a, b, zug) = (t.FlaecheA, t.FlaecheB, (float)rasen.BeetZugabe);
                    beete.Add(new[] { (a.X - zug, a.Y - zug), (b.X + zug, a.Y - zug), (b.X + zug, b.Y + zug), (a.X - zug, b.Y + zug) }
                        .Select(p => { var w = lage * new Vector3(p.Item1, 0, p.Item2); return ((double)w.X, (double)w.Z); }).ToList());
                }
            }
            if (beete.Count > 0) boden.Stempeln(beete, rasen.Beet! with { Saat = saat + 1 });
        }
        return n;
    }

    /// <summary>Eine Kennzahl der belegten Flächen: ändert sie sich, wurde gebaut oder abgerissen.</summary>
    private static long BaulandKennzahl(List<Baulandbelegung.Flaeche> liste)
    {
        long h = liste.Count;
        foreach (var f in liste) h = unchecked(h * 31 + (long)Mathf.Round(f.X * 4) * 7 + (long)Mathf.Round(f.Z * 4) * 13 + (long)Mathf.Round(f.HalbX * 4) * 3 + (long)Mathf.Round(f.HalbZ * 4) + (long)Mathf.Round(f.Drehung * 100));
        return h;
    }

    /// <summary>Die belegten Flächen neu lesen (am Anfang von <see cref="FuellungAufbauen"/>).</summary>
    private void BaulandBelegtLesen()
    {
        _baulandBelegt = _fuellFlaechen.Keys.Any(k => k.StartsWith("BL_", StringComparison.Ordinal)) ? BaulandSperren() : new();
        _baulandStand = BaulandKennzahl(_baulandBelegt);
    }

    /// <summary>Die Gärten im nächsten Bild mit den Häusern abgleichen statt erst nach der laufenden Sekunde (deren Uhr steht, solange die Stadt beim Einzug ruht).</summary>
    private void GaertenGleichPruefen() => _baulandUhr = 1;

    /// <summary>
    /// Stehen die Gärten im Bild noch nicht so, wie es zu den Häusern passt: Der Abgleich steht aus (<see cref="GaertenGleichPruefen"/>), oder die Netze danach
    /// sind noch nicht gebacken (bis dahin zeigt die Stadt das alte Netz mit den Gärten unter den Häusern)?
    /// </summary>
    public bool GaertenOffen => _baulandUhr >= 1 || _fuellOffen;

    /// <summary>
    /// Einmal je Sekunde (aus <see cref="FuellungNachZoom"/>): Hat sich beim Bauen oder Abriss etwas geändert, die Kästen an den geänderten Flächen neu prüfen. Wechselt keiner
    /// (der Regelfall: neben dem Haus liegt kein Garten), bleibt die ganze Füllung stehen; sonst werden nur die Zellen ersetzt, deren Teile anders sind.
    /// </summary>
    private void BaulandNachfuehren(double delta)
    {
        HofTorNachSetzen(); // Tore gerade aufgestellter Höfe (Stadtansicht.Hoefe.cs)
        if ((_baulandUhr += delta) < 1) return;
        _baulandUhr = 0;
        HofToreNachfuehren(); // Tore in den Hofzäunen: nach Bau oder Abriss nebenan, auch auf Karten ohne Gärten (Stadtansicht.Hoefe.cs)
        if (_fuellKarte is null || !_fuellFlaechen.Keys.Any(k => k.StartsWith("BL_", StringComparison.Ordinal))) return;
        var jetzt = BaulandSperren();
        var stand = BaulandKennzahl(jetzt);
        if (stand == _baulandStand) return;
        if (_fuellFrei is null || _fuellWurzel is null || !IsInstanceValid(_fuellWurzel)) { FuellungAufbauen(_fuellKarte); return; }
        var geaendert = Baulandbelegung.Unterschied(_baulandBelegt, jetzt);
        var vorher = _baulandBelegt.Count;
        (_baulandBelegt, _baulandStand) = (jetzt, stand);
        var gewechselt = 0;
        foreach (var (kennung, kaesten) in _fuellFlaechen)
        {
            if (!kennung.StartsWith("BL_", StringComparison.Ordinal) || !_fuellLeer.TryGetValue(kennung, out var leer)) continue;
            for (var i = 0; i < kaesten.Count; i++)
            {
                if (!Baulandbelegung.Belegt(kaesten[i].Kasten, geaendert)) continue; // keine Änderung in der Nähe: es bleibt, wie es ist
                var neu = FuellKastenLeer(kennung, kaesten[i].Kasten);
                if (neu == leer[i]) continue;
                leer[i] = neu;
                gewechselt++;
            }
        }
        GD.Print($"[bauland] Belegung geändert ({vorher} auf {jetzt.Count} Flächen): {gewechselt} Gartenkästen gewechselt");
        if (gewechselt > 0) FuellZellenBilden();
    }
}
