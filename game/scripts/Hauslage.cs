using System;
using System.Collections.Generic;
using System.Linq;
using Reichsgilde.Core.Bauen;
using KernRechteck = Reichsgilde.Core.Bauen.Rechteck;

namespace Reichsgilde;

/// <summary>
/// Lokale Abbildung vom Modell in den Platz, vor der Drehung der Straße. +Z zeigt zur Straße.
/// Die Spalten sind die Bilder von Modell-X und Modell-Z. Dieselbe Rechnung nutzen Stadtansicht und GLB-Prüfung.
/// </summary>
public readonly record struct Hauslage(double Xx, double Xz, double Zx, double Zz, double X, double Z)
{
    public (double X, double Z) Punkt(double x, double z) => (X + x * Xx + z * Zx, Z + x * Xz + z * Zz);

    // Gesamte Baugruppe einschließlich beider Dachstufen und der gespiegelten Seitenstücke zusammen einpassen.
    // v3i steht zusätzlich seitlich über. Die Maße sind auf volle Zentimeter nach außen gerundet.
    public static Hauslage Zeile(string satz, double breite)
    {
        var stroh = satz == "mensch_s1" && breite == 6;
        var rand = stroh ? 0.18 : 0;
        var vorn = stroh ? 1.45 : 0.74;
        var hinten = stroh ? 9.12 : 8.34;
        var sx = breite / (breite + 2 * rand);
        var sz = Zeilenplan.Tiefe / (hinten + vorn);
        return new(sx, 0, 0, sz, rand * sx, -vorn * sz);
    }

    /// <summary>Füllhaus ab Vorderkante links, inklusive Dach. Beim L bleiben beide Straßenfronten und der Hof erhalten.</summary>
    public static Hauslage Fuellhaus(Fuellhaeuser.Art art, double breite, double tiefe)
    {
        if (Fuellhaeuser.IstEckL(art.Modul))
        {
            var (links, rechts, vorn, hinten) = art.Stroh ? (0.46, 14.40, 0.51, 14.43) : (0.04, 14.0, 0.04, 14.0);
            var sx = breite / (links + rechts);
            var sz = tiefe / (vorn + hinten);
            return new(sx, 0, 0, sz, links * sx, -vorn * sz);
        }

        // LOD 0–2 belegen z = −8,4 … +0,4. Tuer_… → Anker_Tuer… bestimmt die Außenseite,
        // beim Mietshaus mit drei Türen nehmen wir die der breiten Fassade.
        const double dach = 8.8;
        // Bei einer seitlichen Tür wird die ursprüngliche Breite zur Tiefe. Kurze Häuser
        // bleiben vorn an der Straße und erhalten hinten einen Hof.
        var gedreht = Math.Min(tiefe, art.Breite);
        // Die Nachbarwand darf am selben Rand stehen. Ein Zentimeter je Seite hält auch
        // nach der Umrechnung in Godots float-Koordinaten die beiden Dachkanten getrennt.
        const double fuge = 0.01;
        breite -= 2 * fuge;
        var x = breite / art.Breite;
        var z = tiefe / dach;
        return art.Modul switch
        {
            "f_g8_ziegel" or "f_t8_ziegel" => new(-x, 0, 0, -z, fuge + breite, -8.4 * z),
            "f_g4_stroh" or "f_t6_stroh" or "f_t6_ziegel" or "f_t8_stroh" =>
                new(0, gedreht / art.Breite, -breite / dach, 0, fuge + 0.4 * breite / dach, -gedreht),
            _ => new(x, 0, 0, z, fuge, -0.4 * z),
        };
    }

    public static uint PlatzSaat(float x, float z)
    {
        unchecked
        {
            var h = (uint)(int)MathF.Round(x * 2) * 0x9E3779B1u ^ ((uint)(int)MathF.Round(z * 2) + 0x7F4A7C15u) * 0x85EBCA6Bu;
            h ^= h >> 15; h *= 0xC2B2AE35u; h ^= h >> 13;
            return h;
        }
    }

    // Zwei Vorplätze dürfen sich über einer schmalen Gasse überdecken. Jeweils die vordere
    // Hälfte des 2-m-Vorplatzes bleibt deshalb frei, auch für Gerüst und Leerstand.
    public static Hauslage Werkstatt(double breite, double tiefe) =>
        new((breite - 0.02) / 16, 0, 0, (tiefe - 1) / 14, 0, -0.5);

    /// <summary>Wohnhaus um die Platzmitte. Der Eingang zweier Grundformen liegt auf der linken Seite (−X).</summary>
    public static Hauslage Wohnhaus(string datei, double breite, double tiefe, double versatz)
    {
        if (datei.EndsWith("/wohnhaus_elb_s1_g3", StringComparison.Ordinal) ||
            datei.EndsWith("/wohnhaus_halbling_s1_g3", StringComparison.Ordinal))
            return new(0, -1, 1, 0, 0, versatz + 1.15);

        // Auch bei einer erzwungenen Fotostufe bleibt die Hülle auf dem vorhandenen Grundstück.
        var mass = NeubauFlaeche.Groesse(datei) ?? (8.08, 10.0);
        var rand = tiefe > 9 ? 1 : 0;
        var sz = Math.Min(1, (tiefe - rand) / mass.Tiefe);
        var hinten = (mass.Tiefe * sz - tiefe) / 2;
        return new(Math.Min(1, breite / mass.Breite), 0, 0, sz, 0, Math.Clamp(versatz, hinten, Math.Max(hinten, -hinten - rand)));
    }

    /// <summary>Freier Platz für eine zusätzliche Fotoreihe. Dieselben Sperren und dieselbe Suchfolge in Spiel und Test.</summary>
    public static (float X, float Z)? Probenort(Stadtkarte karte, Bauwesen b, (float X, float Z) wunsch,
        Kartenrechteck relativ, List<Kartenrechteck> proben)
    {
        var sperren = Sperren(karte, b, proben);
        var feld = karte.Kartengrenzen.Spielfeld;
        var wasser = karte.Gelaendeform.Wasser;
        bool Frei(Kartenrechteck a)
        {
            if (!feld.Enthaelt(a.X0, a.Z0) || !feld.Enthaelt(a.X1, a.Z1) || sperren.Any(s => s.Ueberdeckt(a))) return false;
            for (double x = a.X0; x <= a.X1; x += 4)
                for (double z = a.Z0; z <= a.Z1; z += 4)
                    if (wasser.IstWasser(x, z)) return false;
            return true;
        }
        for (int ring = 0; ring * 4 <= Math.Max(feld.Breite, feld.Tiefe); ring++)
            for (int i = -ring; i <= ring; i++)
                for (int j = -ring; j <= ring; j += Math.Abs(i) == ring ? 1 : 2 * ring)
                {
                    var ort = (X: wunsch.X + 4 * i, Z: wunsch.Z + 4 * j);
                    var a = new Kartenrechteck(ort.X + relativ.X0, ort.Z + relativ.Z0, ort.X + relativ.X1, ort.Z + relativ.Z1);
                    if (!Frei(a)) continue;
                    proben.Add(a);
                    return ort;
                }
        return null;
    }

    static List<Kartenrechteck> Sperren(Stadtkarte karte, Bauwesen b, List<Kartenrechteck> proben)
    {
        var sperren = new List<Kartenrechteck>(proben);
        void Hinzufuegen(KernRechteck r, double rand = 0)
        {
            var (x0, z0, x1, z1) = r.Rahmen();
            sperren.Add(new Kartenrechteck(x0, z0, x1, z1).Vergroessert(rand));
        }
        foreach (var g in karte.Gebaeude)
            if (g.Grundriss is { } r) Hinzufuegen(KernRechteck.Von(r), 6); // Umland einschließlich Hof und Zaun
        foreach (var g in b.Grundstuecke) Hinzufuegen(g.Front ?? KernRechteck.Von(g.Grundriss));
        foreach (var p in b.Zeilenplaetze) Hinzufuegen(p.Rechteck);
        foreach (var e in b.FuellhaeuserJetzt().Eckhaeuser) Hinzufuegen(e.Rechteck);
        return sperren;
    }

    /// <summary>Vier Probehäuser direkt an der nächstgelegenen freien geraden Straßenfront.
    /// Die freie Fläche schließt den Zugang bis zum Fahrbahnrand ein.</summary>
    public static KernRechteck? Probenfront(Stadtkarte karte, Bauwesen b, (float X, float Z) wunsch, List<Kartenrechteck> proben)
    {
        const double breite = 24, tiefe = Zeilenplan.Tiefe, abstand = 0.5;
        var sperren = Sperren(karte, b, proben);
        var feld = karte.Kartengrenzen.Spielfeld;
        var wasser = karte.Gelaendeform.Wasser;
        foreach (var rest in karte.RestflaechenOderLeer())
            foreach (var (i, j) in Restflaechenfuellung.Felder(rest))
                sperren.Add(new Kartenrechteck(i * 2, j * 2, i * 2 + 2, j * 2 + 2));
        var streifen = new List<KernRechteck>();
        void Belegt(IReadOnlyList<double[]> linie, double rand, bool geschlossen)
        {
            for (int i = 1; i < linie.Count + (geschlossen ? 1 : 0); i++)
            {
                var a = linie[i - 1];
                var c = linie[i % linie.Count];
                double x = c[0] - a[0], z = c[1] - a[1];
                var l = Math.Sqrt(x * x + z * z);
                if (l < 0.001) continue;
                x /= l;
                z /= l;
                streifen.Add(new(a[0] - (x + z) * rand, a[1] - (z - x) * rand, x, z, z, -x, l + 2 * rand, 2 * rand));
            }
        }
        foreach (var m in karte.Mauern) Belegt(m.Linie, 4, m.Geschlossen);
        foreach (var w in karte.Wege) Belegt(w.Verlauf, w.BreiteWirksam / 2, false);
        var best = double.PositiveInfinity;
        KernRechteck? platz = null;
        foreach (var w in karte.Wege.Where(w => Frontvorgaben.HatFront(w.Klasse)))
        {
            // Auch glatte Straßen sind möglich. Ihre kurzen Kurvensegmente zu einer
            // Sehne verbinden und den echten Rand über die ganze Reihe kontrollieren.
            var laenge = w.Laenge;
            for (double u = 0; u <= laenge - breite; u += 2)
            {
                var a = Wegbelag.Punkt(w.Verlauf, u);
                var c = Wegbelag.Punkt(w.Verlauf, u + breite);
                double x = c.X - a.X, z = c.Z - a.Z;
                var l = Math.Sqrt(x * x + z * z);
                if (l < breite - 0.1) continue;
                x /= l;
                z /= l;
                for (int seite = -1; seite <= 1; seite += 2)
                {
                    var v = (w.BreiteWirksam / 2 + abstand) * seite;
                    var s = (l - breite * seite) / 2;
                    var r = new KernRechteck(a.X + x * s + z * v, a.Z + z * s - x * v,
                        x * seite, z * seite, z * seite, -x * seite, breite, tiefe);
                    var d = (r.X - wunsch.X) * (r.X - wunsch.X) + (r.Z - wunsch.Z) * (r.Z - wunsch.Z);
                    if (d >= best) continue;
                    var (x0, z0, x1, z1) = r.Rahmen();
                    var rahmen = new Kartenrechteck(x0, z0, x1, z1).Vergroessert(abstand);
                    if (!feld.Enthaelt(rahmen.X0, rahmen.Z0) || !feld.Enthaelt(rahmen.X1, rahmen.Z1) ||
                        sperren.Any(h => h.Ueberdeckt(rahmen)) || streifen.Any(h => h.Ueberlappt(r))) continue;
                    if (r.Ecken().Any(e => wasser.IstWasser(e.X, e.Z)) || wasser.IstWasser(r.X, r.Z)) continue;
                    bool AmRand(int meter)
                    {
                        var punkt = r.Punkt(meter, 0);
                        var rand = Wegbelag.Projektion(w.Verlauf, punkt.X, punkt.Z).Abstand - w.BreiteWirksam / 2;
                        return rand is >= 0.1 and <= 0.9;
                    }
                    if (!Enumerable.Range(0, (int)breite + 1).All(AmRand)) continue;
                    best = d;
                    platz = r;
                }
            }
        }
        if (platz is { } p)
        {
            var (x0, z0, x1, z1) = p.Rahmen();
            proben.Add(new Kartenrechteck(x0, z0, x1, z1).Vergroessert(abstand));
        }
        return platz;
    }
}
