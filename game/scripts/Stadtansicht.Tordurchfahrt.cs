using Godot;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Wirtschaft;
using Vektor = System.Numerics.Vector2;

namespace Reichsgilde;

/// <summary>
/// Karren in den Stadttoren (Teil der <c>partial class Stadtansicht</c>): liest die freie Breite jeder Torburg aus ihrem Modell (<see cref="Torlaibung"/>) und gibt jedem Weg seine
/// <see cref="Torspur"/>; Gegenverkehr wartet vor dem Tor nach derselben Regel wie am Marktplatz (<see cref="Torvorfahrt{T}"/>). Gerechnet wird dort, ohne Godot und mit Tests.
/// </summary>
public partial class Stadtansicht
{
    private readonly List<Stadttor> _stadttore = new();
    private readonly Dictionary<Mesh, List<(float Von, float Bis, float Links, float Rechts)>> _torprofile = new();
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<Vector3[], Dictionary<float, Dictionary<string, Torspur>>> _torspuren = new();
    private readonly Torspur.Merker _torBoegen = new();
    private Torvorfahrt<Karren>? _torvorfahrtWert;
    private Torvorfahrt<Karren> _torvorfahrt => _torvorfahrtWert ??= new(typ => _wirtschaft?.Daten.Logistik.Karren.GetValueOrDefault(typ)?.MeterJeMinute is > 0 and var m ? m : 0.7);
    private (int Stand, List<Marktflaeche.Rechteck> Flaechen)? _torUmgebung;
    private Buchungstore? _buchungstore;

    /// <summary>Merkt eine Torburg für die Karren, mit ihrem Netz und ihren Feuerkörben.</summary>
    private void StadttorMerken(Torteil teil, Mauerlage lage)
    {
        if (!_torprofile.TryGetValue(teil.Netz, out var profil))
            _torprofile[teil.Netz] = profil = Torlaibung.Profil(Array.ConvertAll(teil.Netz.GetFaces(), e => new System.Numerics.Vector3(e.X, e.Y, e.Z)));
        if (Torlaibung.Tor(profil, teil.Feuer.Select(f => (f.Origin.X, f.Origin.Z)), new((float)lage.X, (float)lage.Z), new((float)lage.EntlangX, (float)lage.EntlangZ)) is { } tor) _stadttore.Add(tor);
    }

    /// <summary>Wie diese Karrenart auf diesem Weg durch die Stadttore fährt; null, solange die Stadt noch nicht steht.</summary>
    private Torspur? TorspurVon(Vector3[] weg, float laenge, string typ, float spur)
    {
        if (_stadttore.Count == 0 || _begehbar is null || weg.Length < 2) return null;
        var spuren = _torspuren.GetOrCreateValue(weg);
        return (spuren.TryGetValue(spur, out var arten) ? arten : spuren[spur] = Wegbogen.Zuletzt(TorspurSchritte(weg, laenge, spur)))[typ];
    }

    /// <summary>Dasselbe für die Straßenmitte einer gebuchten Fahrt (<see cref="Buchungstore"/>); beim Laden gleich, sonst nach und nach (<see cref="TorSchritt"/>), solange ist <c>Offen</c> wahr.</summary>
    private (Torspur? Spur, float Versatz, bool Offen) BuchungsTorspur(Vektor[] linie, string typ, float spur)
    {
        if (_stadttore.Count == 0 || _begehbar is null) return (null, 0f, false);
        _buchungstore ??= new(() => _stadttore, TorspurSchritte);
        return _buchungstore.Fuer(linie, typ, spur, WegeLaden);
    }

    private IEnumerable<Dictionary<string, Torspur>?> TorspurSchritte(Vector3[] weg, float laenge, float spur) => TorspurSchritte(KarrenWeg2D(weg), laenge, spur);

    private IEnumerable<Dictionary<string, Torspur>?> TorspurSchritte(Vektor[] weg, float laenge, float spur)
    {
        if (_torUmgebung is not { } u || u.Stand != _begehbarStand)
            _torUmgebung = u = (_begehbarStand, _begehbar!.SperrflaechenMitNamen().Where(k => !k.Name.StartsWith("Torseite ", StringComparison.Ordinal)
                    && _stadttore.Any(t => Math.Abs(t.Mitte.X - k.Flaeche.X) < TorUmkreis && Math.Abs(t.Mitte.Y - k.Flaeche.Z) < TorUmkreis))
                .Select(k => k.Name.StartsWith("betrieb:", StringComparison.Ordinal) ? k.Flaeche with { HalbU = k.Flaeche.HalbU - WerkstattRand, HalbV = k.Flaeche.HalbV - WerkstattRand } : k.Flaeche).ToList());
        return Torspur.FuerSchritte(weg, laenge, spur, _stadttore, u.Flaechen, _maerkte.ConvertAll(m => new Vektor(m.Mitte.X, m.Mitte.Z)), _torBoegen);
    }

    private (Vector3[] Weg, float Spur, IEnumerator<Dictionary<string, Torspur>?> Schritte)? _torArbeit;

    /// <summary>Rechnet die Torspuren eines fertigen Weges im Voraus (<see cref="KarrenwegeVorrechnen"/>): Beim ersten Fahren wäre es ein Ruck, bis rund 0,3 s.
    /// Sonderwege, die erst bei der Abfahrt zusammengesetzt werden, rechnet <see cref="TorspurVon"/> dort in einem Zug.</summary>
    private void TorspurVorrechnen(Vector3[] weg, float spur)
    {
        if (_stadttore.Count > 0 && _begehbar is not null && weg.Length >= 2) _torArbeit = (weg, spur, TorspurSchritte(weg, WegLaenge(weg), spur).GetEnumerator());
    }

    // Ein Schritt (Torspur.FuerSchritte), er kann länger dauern als WegMsJeBild; falsch, wenn keine Torspur in Arbeit ist. Danach die der gebuchten Fahrten
    private bool TorSchritt()
    {
        if (_torArbeit is not var (weg, spur, schritte)) return _buchungstore?.Schritt() == true;
        if (!schritte.MoveNext()) _torArbeit = null;
        else if (schritte.Current is { } fertig)
        {
            _torspuren.GetOrCreateValue(weg).TryAdd(spur, fertig); // fuhr inzwischen schon ein Wagen, bleibt dessen Spur
            _torArbeit = null;
        }
        return true;
    }

    /// <summary>So weit (Meter) um ein Tor zählt, was sonst im Weg steht: so weit reicht die Rechnung (<see cref="Torspur"/>) und etwas mehr.</summary>
    private const float TorUmkreis = 130f;

    /// <summary>Bis zu welcher Stelle (gefahrene Meter) darf dieser Wagen, ohne im Stadttor dem Gegenverkehr zu begegnen oder davor auf einen Wartenden aufzufahren? <c>float.MaxValue</c>: Kein Tor hält ihn auf.</summary>
    /// <param name="unbeobachtet">Keiner sieht hin: Er wird gleich bei <paramref name="wunsch"/> aufgestellt.</param>
    private float TorGrenze(Karren karren, Vector3[] weg, float laenge, float spur, bool hin, float gefahren, float wunsch, bool sichtbar, bool unbeobachtet, float sekunden) =>
        TorspurVon(weg, laenge, karren.Typ, spur) is { DurchTor: true } tor ? _torvorfahrt.Grenze(karren, tor, hin, gefahren, wunsch, sichtbar, unbeobachtet, sekunden) : float.MaxValue;
}
