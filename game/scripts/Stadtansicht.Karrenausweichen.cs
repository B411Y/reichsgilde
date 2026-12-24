using Godot;

namespace Reichsgilde;

/// <summary>
/// Figuren weichen Wagen aus (Teil der <c>partial class Stadtansicht</c>, Rechnung in Karrenausweichen.cs): einmal je Bild die Streifen aller sichtbaren Wagen, je laufender Figur die
/// Wagen in der Nähe und ihr Weg voraus. Liest nur; geändert wird allein der seitliche Versatz im Bild.
/// </summary>
public partial class Stadtansicht
{
    private readonly List<Karrenausweichen.Streifen> _wagenstreifen = new(), _wagenNah = new();
    private int _wagenstreifenAnzahl;

    /// <summary>So weit (Meter) neben dem Bild weichen Figuren schon aus; weiter draußen sieht es niemand.</summary>
    private const float WagenRand = 40f;

    /// <summary>Was jeder sichtbare Wagen belegt: Umrisse und Bahn voraus. Die Figuren laufen vor den Wagen, darum gilt die Lage des vorigen Bildes und die Bahn einen Bildschritt weiter.</summary>
    private void WagenstreifenRechnen(float sekunden)
    {
        _wagenstreifenAnzahl = 0;
        foreach (var (karren, a) in _karren) WagenstreifenDazu(karren.Typ, a, sekunden);
        foreach (var (verkauft, a) in _karrenAbschied) WagenstreifenDazu(verkauft.Typ, a, sekunden);
    }

    private void WagenstreifenDazu(string typ, KarrenAnsicht a, float sekunden)
    {
        if (a.Deckkraft <= 0f || a.Lauf is not { Bereit: true } lauf || !a.Wurzel.Visible) return;
        if (_wagenstreifenAnzahl == _wagenstreifen.Count) _wagenstreifen.Add(new());
        var s = _wagenstreifen[_wagenstreifenAnzahl++];
        s.Leeren();
        // Außerhalb des Bildes (mit Rand) weicht niemand aus: kein Aufwand für die Bahn
        if (!ImBild(new Vector3((float)lauf.VorneX, 0, (float)lauf.VorneZ), WagenRand + 15f)) { _wagenstreifenAnzahl--; return; }
        var (kasten, zug) = Marktparkraum.Huellen(lauf, typ);
        s.Teile.Add(kasten);
        s.Teile.Add(zug);
        s.Tempo = a.Geschwindigkeit;
        if (a.Parken is null && a.Bahn is { } bahn)
        {
            var kopf = Karrenblende.Kopf(typ, (float)lauf.Deichsel);
            var (hier, kurs) = bahn(a.BahnMeter);
            // Die Bahn zählt je nach Fahrt vom oder zum Hof aufwärts oder abwärts
            var vor = System.Numerics.Vector2.Dot(bahn(a.BahnMeter + 0.2f).Zug - hier, kurs) >= 0 ? 1f : -1f;
            var halb = Karrenblende.Breite(typ) / 2;
            var ende = s.Tempo < 0.05f ? 1f : 14f;
            for (var m = 0f; m < ende; m += Karrenausweichen.Stueck)
            {
                var (ort, richtung) = bahn(a.BahnMeter + vor * (kopf + s.Tempo * sekunden + m + Karrenausweichen.Stueck / 2));
                s.Teile.Add(new(ort.X, ort.Y, richtung.X, richtung.Y, Karrenausweichen.Stueck / 2 + 0.1f, halb));
            }
        }
        s.Umfassen((float)lauf.VorneX, (float)lauf.VorneZ);
    }

    private readonly (float X, float Z)[] _wegorte = new (float, float)[Karrenausweichen.Sicht + 3];

    // Kommt ein Stück des Streifens in die Reichweite der Figur?
    private static bool StreifenNah(Karrenausweichen.Streifen s, Vector3 hier)
    {
        foreach (var r in s.Teile)
        {
            var (dx, dz) = (r.X - hier.X, r.Z - hier.Z);
            var weit = r.HalbU + r.HalbV + Karrenausweichen.Sicht + 1f;
            if (dx * dx + dz * dz < weit * weit) return true;
        }
        return false;
    }

    private readonly Karrenausweichen.Probe[] _wegproben = new Karrenausweichen.Probe[Karrenausweichen.Sicht + 2];

    /// <summary>Wohin die Figur vor den Wagen in der Nähe geht (seitliche Lage rechts der Wegmitte). <paramref name="links"/> und <paramref name="rechts"/>: Grenzen der seitlichen Lage hier.</summary>
    private Karrenausweichen.Ergebnis WagenAusweichen(Passant p, Passantenspur.IMittellinie mitte, float strecke, float laenge, Vector3 hier, Vector3 quer, float spur, float links, float rechts, float tempo)
    {
        _wagenNah.Clear();
        for (var i = 0; i < _wagenstreifenAnzahl; i++)
        {
            var s = _wagenstreifen[i];
            var (dx, dz) = (s.X - hier.X, s.Z - hier.Z);
            var weit = s.Umkreis + Karrenausweichen.Sicht;
            if (dx * dx + dz * dz < weit * weit && StreifenNah(s, hier)) _wagenNah.Add(s);
        }
        if (_wagenNah.Count == 0 || !ImBild(hier, WagenRand)) return new(spur, 0, false, false, float.MinValue, float.MaxValue);
        // Die Orte einmal holen, die Richtung nach rechts aus den Nachbarn
        var orte = _wegorte;
        var bis = 0;
        for (var k = 0; k <= Karrenausweichen.Sicht + 2 && strecke + k - 1 <= laenge; k++, bis++) orte[k] = mitte.Bei(Math.Max(0f, strecke + k - 1));
        var anzahl = 0;
        for (var k = -1; k <= Karrenausweichen.Sicht; k++)
        {
            var m = strecke + k;
            if (m > laenge) break;
            var (rx, rz) = (quer.X, quer.Z);
            var (x, z) = (hier.X + rz * k, hier.Z - rx * k); // vor dem Anfang gerade zurück
            if (k != 0 && m >= 0f)
            {
                (x, z) = orte[k + 1];
                var (vor, nach) = (orte[Math.Max(k, 0)], orte[Math.Min(k + 2, bis - 1)]);
                var (fx, fz) = (nach.X - vor.X, nach.Z - vor.Z);
                var l = MathF.Sqrt(fx * fx + fz * fz);
                if (l > 0.01f) (rx, rz) = (-fz / l, fx / l);
                var halb = Math.Max(mitte.Halbbreite(m) - Passantenspur.Wandabstand, 0f); // wird es voraus enger, zählt das schon hier
                if (k > 0) (links, rechts) = (Math.Max(links, -halb), Math.Min(rechts, halb));
            }
            _wegproben[anzahl++] = new(x, z, rx, rz);
        }
        var jetzt = spur + p.Ausweichen + p.Seitlich;
        var e = Karrenausweichen.Rechnen(_wegproben.AsSpan(0, anzahl), _wagenNah, p.Radius, spur, jetzt, links, rechts, p.KarrenSeite, tempo);
        // Eine Wand auf der gewählten Seite: Dorthin schöbe der Wandabstand sie zurück in den Wagen, also gilt der Rand vor der Wand
        if (e.Aktiv && KollisionsFix && _begehbar is { } begehbar && Mathf.Abs(e.Ziel) > 0.01f)
        {
            var anteil = begehbar.Anteil(hier.X, hier.Z, hier.X + quer.X * e.Ziel, hier.Z + quer.Z * e.Ziel);
            if (anteil < 1f)
            {
                if (e.Ziel < 0) links = Math.Max(links, e.Ziel * anteil); else rechts = Math.Min(rechts, e.Ziel * anteil);
                e = Karrenausweichen.Rechnen(_wegproben.AsSpan(0, anzahl), _wagenNah, p.Radius, spur, jetzt, links, rechts, p.KarrenSeite, tempo);
            }
        }
        return e;
    }
}
