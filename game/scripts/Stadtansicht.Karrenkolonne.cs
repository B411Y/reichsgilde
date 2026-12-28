using Godot;
using Reichsgilde.Core.Wirtschaft;
using Vektor = System.Numerics.Vector2;

namespace Reichsgilde;

/// <summary>
/// Karren verschiedener Betriebe auf derselben Straße und auf den Marktplätzen (Teil der <c>partial class Stadtansicht</c>): sammelt für <see cref="Karrenkolonne"/>, wer im Bild ist, und
/// für <see cref="Platzspur"/>, was auf den Plätzen steht. Gerechnet wird dort, ohne Godot und mit Tests.
/// </summary>
public partial class Stadtansicht
{
    private readonly Karrenkolonne _kolonne = new();
    private readonly Platzvorfahrt<Karren> _platzvorfahrt = new();
    private readonly List<Mitfahrer> _mitfahrer = new();
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<Vector3[], Dictionary<string, Platzspur>> _platzspuren = new();
    private (int Staende, List<(Vektor Mitte, IReadOnlyList<Marktflaeche.Rechteck> Sperren)> Maerkte)? _platzsperren;

    private static string KarrenRang(Karren karren, KarrenAnsicht a) => a.Rang ??= $"{karren.Heimat.Name}|{karren.Name}|{karren.Heimat.Karren.ToList().IndexOf(karren):000}";

    /// <summary>Alle sichtbaren Wagen auf der Straße außer diesem; Wagen desselben Hauses auf demselben gewohnten Weg fehlen, die ordnet schon <see cref="Karrenblende.Fahren"/>.</summary>
    private List<Mitfahrer> MitfahrerVon(Karren ich, Vector3[] weg, bool sonder)
    {
        _mitfahrer.Clear();
        foreach (var (k, a) in _karren) Dazu(k, a);
        foreach (var (k, a) in _karrenAbschied) Dazu(k, a);
        return _mitfahrer;
        void Dazu(Karren k, KarrenAnsicht a)
        {
            if (k == ich || a.Deckkraft <= 0f || a.Parken is not null || a.Fahrt.Phase is not (Karrenphase.Hin or Karrenphase.Heim)) return;
            if ((a.Sonder ? a.SonderWeg : a.WegRef) is not { Length: >= 2 } seiner || !sonder && !a.Sonder && k.Heimat == ich.Heimat && ReferenceEquals(seiner, weg)) return;
            _mitfahrer.Add(new(k.Typ, KarrenWeg2D(seiner), WegLaenge(seiner), a.Sonder || a.Fahrt.Phase == Karrenphase.Hin, a.Meter, KarrenRang(k, a)));
        }
    }

    /// <summary>
    /// Bis zu welcher Stelle (Meter des Weges) darf dieser Wagen, ohne in einen Wagen eines anderen Betriebs oder in den Gegenverkehr auf einem Marktplatz oder in einem Stadttor zu fahren? null: überallhin.
    /// </summary>
    /// <param name="wunsch">Wohin er will, wenn ihm keiner zusieht oder er noch verborgen ist.</param>
    /// <param name="setzen">Keiner sieht hin oder er ist neu: Er wird gleich dort aufgestellt, wo Platz ist.</param>
    /// <param name="folgen">Hält er hinter Wagen anderer Betriebe Abstand?</param>
    private float? KolonnenGrenze(Karren karren, KarrenAnsicht k, Vector3[] weg, float laenge, float spur, bool hin, float meter, float wunsch, (float Von, float Bis) bereich, float schritt,
        bool sonder, bool setzen, bool folgen, float sekunden)
    {
        if (weg.Length < 2) return null;
        var start = hin ? bereich.Von : laenge - bereich.Bis;
        var gefahren = hin ? meter : laenge - meter;
        // Wohin er in diesem Bild will: unterwegs ein Stück weiter; noch verborgen an den Anfang seines Stücks oder dorthin, wo der Kern ihn hat
        var naechste = k.Deckkraft > 0f ? gefahren + schritt : gefahren <= start + 0.1f ? start + schritt : hin ? wunsch : laenge - wunsch;
        var stellen = setzen || k.Deckkraft <= 0f;
        var ich = new Mitfahrer(karren.Typ, KarrenWeg2D(weg), laenge, hin, setzen ? wunsch : !stellen ? meter : hin ? naechste : laenge - naechste, KarrenRang(karren, k));
        var grenze = float.MaxValue;
        if (folgen && MitfahrerVon(karren, weg, sonder) is { Count: > 0 } andere)
            if (!stellen) grenze = _kolonne.Grenze(ich, andere);
            else if (_kolonne.Aufstellen(ich, andere) is var platz && platz < ich.Gefahren) grenze = platz;
        if (!setzen && PlatzspurVon(weg, laenge, karren.Typ, spur) is { } s && s.Plaetze(hin).Count > 0)
            grenze = Math.Min(grenze, _platzvorfahrt.Grenze(karren, s, hin, gefahren, naechste, k.Deckkraft > 0f, sekunden));
        // Gegenverkehr und Schlange am Stadttor, auch für den, den keiner sieht: Sonst käme er mitten im Tor ins Bild
        if (!setzen || ich.Gefahren > start) // wer noch am Anfang seiner Fahrt steht, versperrt nichts
            grenze = Math.Min(grenze, TorGrenze(karren, weg, laenge, spur, hin, gefahren, setzen ? ich.Gefahren : naechste, setzen || k.Deckkraft > 0f, setzen, sekunden));
        return grenze == float.MaxValue ? null : hin ? grenze : laenge - grenze;
    }

    /// <summary>Die Spur dieser Karrenart auf den Marktplätzen dieses Weges; null, solange es keine Plätze gibt.</summary>
    private Platzspur? PlatzspurVon(Vector3[] weg, float laenge, string typ, float spur)
    {
        if (_maerkte.Count == 0 || weg.Length < 2) return null;
        if (_platzsperren is not { } p || p.Staende != _standUmrisse.Count)
        {
            _platzsperren = p = (_standUmrisse.Count, _maerkte.Select(m => (new Vektor(m.Mitte.X, m.Mitte.Z), (IReadOnlyList<Marktflaeche.Rechteck>)PlatzsperrenVon(m))).ToList());
            _platzspuren.Clear();
        }
        var arten = _platzspuren.GetOrCreateValue(weg);
        if (arten.TryGetValue(typ, out var s)) return s;
        // Vor den Stellplätzen am Marktrand gilt deren Spur (Marktanfahrt)
        var ab = MarktabfahrtVon(weg, typ) is null ? 0f : Marktanfahrt.WechselAb + 20f;
        var bis = MarktanfahrtVon(weg, typ, spur) is null ? laenge : laenge - Marktanfahrt.WechselAb - 20f;
        return arten[typ] = new(typ, KarrenWeg2D(weg), laenge, spur, p.Maerkte, ab, bis);
    }

    /// <summary>Was auf diesem Platz einem Karren im Weg steht: Stände mit ihren Planen, Brunnen, Kreuz und Bänke.</summary>
    private List<Marktflaeche.Rechteck> PlatzsperrenVon(MarktplatzAnsicht platz)
    {
        var liste = platz.Moebel.Select(h => Marktmoebel.Sperre(h.Ort, h.Radius)).ToList();
        foreach (var (standPlatz, lage, form) in _standUmrisse)
        {
            if (standPlatz != platz) continue;
            var ux = lage.Basis.X;
            var (su, sv) = (ux.Length(), lage.Basis.Z.Length());
            ux /= su;
            void Umriss(float x, float z, float hu, float hv)
            {
                var c = lage * new Vector3(x, 0, z);
                liste.Add(new(c.X, c.Z, ux.X, ux.Z, hu * su, hv * sv));
            }
            if (form == "Stand_Karren") { Umriss(0, 0, 1.35f, 0.92f); Umriss(-1.83f, 0, 0.55f, 0.55f); }
            else Umriss(0, 0.1f, 1.45f, 0.9f);
            if (Standmarkise.Markise(form, new(lage.Origin.X, lage.Origin.Z), new(ux.X, ux.Z), su, sv) is { } plane) liste.Add(plane);
        }
        return liste;
    }
}
