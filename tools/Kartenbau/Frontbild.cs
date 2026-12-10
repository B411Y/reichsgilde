using System.Globalization;
using System.Text;
using Reichsgilde.Core;
using Reichsgilde.Core.Entwickler;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;

namespace Reichsgilde.Kartenbau;

// ═════════════════════════════════════════════════════════════════════════════
//  Frontbild (Häuserzeilen PR 4, 22.11.2026): Die Karten nennen keine Zeilen, der Kern rechnet sie aus Bauzonen, Wegen und Mauern
//  (Stadtkarte.Fronten). Das Werkzeug zeigt das Ergebnis: einen Bericht (Fronten je Lage und Art, Frontlänge, bebaut und frei) und eine
//  Vorschau mit den Parzellen (<kennung>-fronten.svg), damit man beim Kartenbau sieht, wo die Zeilen stehen werden.
// ═════════════════════════════════════════════════════════════════════════════

/// <summary>Bericht und Zeichnung der Straßenfronten einer Karte (nur Auskunft, nichts davon steht in der Kartendatei).</summary>
public static class Frontbild
{
    /// <summary>Die Fronten der Karte, wie der Kern sie rechnet (null, wenn er die Karte nicht liest).</summary>
    public static Stadtfronten? Rechnen(Kartenentwurf e)
    {
        try { return Stadtkarte.AusJson(e.ZuJson(), e.Katalog).Fronten; }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FormatException or System.Text.Json.JsonException) { return null; }
    }

    private static string Z(double x) => (Math.Round(x, 1) + 0.0).ToString("0.#", CultureInfo.InvariantCulture);

    /// <summary>Zeilen für den Bericht: Abschnitte, Parzellen und Frontlänge insgesamt und je Lage, bebaut und frei.</summary>
    public static IEnumerable<string> Bericht(Stadtfronten f)
    {
        var alle = f.Parzellen;
        var laenge = alle.Sum(p => p.Breite);
        var frei = alle.Where(p => p.StartFrei).Sum(p => p.Breite);
        yield return $"Fronten: {f.Abschnitte.Count} Abschnitte ({f.Abschnitte.Count(a => a.Zeile)} Zeilen, {f.Abschnitte.Count(a => !a.Zeile)} einzeln), " +
                     $"{alle.Count} Parzellen, Frontlänge {Z(laenge)} m, davon bebaut {alle.Count - alle.Count(p => p.StartFrei)} Parzellen / " +
                     $"{Z(laenge - frei)} m, frei {alle.Count(p => p.StartFrei)} Parzellen / {Z(frei)} m ({Z(f.AnteilFrei * 100)} % frei)";
        foreach (var g in alle.GroupBy(p => p.Lage).OrderBy(g => g.Key.ToString(), StringComparer.Ordinal))
        {
            var (l, fr) = (g.Sum(p => p.Breite), g.Where(p => p.StartFrei).Sum(p => p.Breite));
            yield return $"   Fronten {g.Key.ToString().ToLowerInvariant()}: {g.Count()} Parzellen, {Z(l)} m, frei {Z(fr)} m ({Z(l <= 0 ? 0 : fr / l * 100)} %)";
        }
    }

    /// <summary>Die Parzellen als SVG-Teil (in Metern der Karte): bebaut nach Stufe getönt, frei hell mit gestricheltem Rand, davor der Anfang jedes Abschnitts.</summary>
    public static void Zeichnen(Stadtfronten f, Action<string> zeile)
    {
        string Punkte(Parzelle p) => string.Join(" ", p.Ecken().Select(c => $"{c.X.ToString("0.##", CultureInfo.InvariantCulture)},{c.Z.ToString("0.##", CultureInfo.InvariantCulture)}"));
        foreach (var p in f.Parzellen)
        {
            if (p.StartFrei)
                zeile($"<polygon points=\"{Punkte(p)}\" fill=\"#FFFFFF\" fill-opacity=\"0.55\" stroke=\"#3F8F3F\" stroke-width=\"0.3\" stroke-dasharray=\"1 0.8\"/>");
            else
            {
                var farbe = p.Art == Parzellenart.Einzelhaus ? "#2E8B57" : p.Stufe switch { 3 => "#B03A2E", 2 => "#E08A3C", _ => "#E8C070" };
                zeile($"<polygon points=\"{Punkte(p)}\" fill=\"{farbe}\" fill-opacity=\"0.85\" stroke=\"#1F2326\" stroke-width=\"0.25\"/>");
            }
        }
    }

    /// <summary>Die Legende des Frontbildes (oben links, in Kartenmetern).</summary>
    public static void Legende(Stadtfronten f, double x0, double z0, Action<string> zeile)
    {
        var laenge = f.Parzellen.Sum(p => p.Breite);
        var zeilen = new[]
        {
            $"Straßenfronten (Kern): {f.Parzellen.Count} Parzellen, {Z(laenge)} m",
            $"bebaut {f.Bebaut}, frei {f.Parzellen.Count - f.Bebaut} ({Z(f.AnteilFrei * 100)} % der Frontlänge)",
            "rot Stufe 3, orange Stufe 2, gelb Stufe 1, grün einzeln, weiß = frei",
        };
        var o = new StringBuilder();
        for (var i = 0; i < zeilen.Length; i++)
            o.Append($"<text x=\"{(x0 + 6).ToString("0.##", CultureInfo.InvariantCulture)}\" y=\"{(z0 + 46 + i * 9).ToString("0.##", CultureInfo.InvariantCulture)}\" font-size=\"7\" fill=\"#1F2326\">{zeilen[i].Replace("&", "&amp;").Replace("<", "&lt;")}</text>");
        zeile(o.ToString());
    }
}

/// <summary>
/// Frontplätze für die Häuser am Start (Häuserzeilen PR 4): wie viele Häuser (Wohnhaus und Werkstatt) im Stadtinneren (Kern und Mauerring) an die
/// Fronten passen, ohne Abriss-Geld, ohne dass sich zwei Gebäude überdecken (Bauwesen.Frontorte, dieselbe Rechnung wie die KI). Nur Auskunft. Seit dem
/// 08.12.2026 lost auch der Kern (Startortlos) an den Fronten; er nimmt dabei auch Füllhaus-Parzellen, darum kann die Zahl der Startorte
/// („Startorte im Stadtinneren“) etwas höher liegen als diese.
/// </summary>
public static class Frontplaetze
{
    /// <summary>Die Zahl der Häuser (höchstens <see cref="Kapazitaetspruefung.Haeuser"/>) und die freien Frontstellen für Wohnhaus und Werkstatt; null, wenn die Karte keine Zeilen hat.</summary>
    public static (int Haeuser, int Wohnhaeuser, int Werkstaetten)? Rechnen(Kartenentwurf e)
    {
        if (e.Daten is not { Zeilen: not null } daten) return null;
        Stadtkarte karte;
        try { karte = Stadtkarte.AusJson(e.ZuJson(), e.Katalog); }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FormatException or System.Text.Json.JsonException) { return null; }
        var sim = new Simulation(Partieeinstellungen.Standard, null, daten);
        var w = sim.Wirtschaft;
        if (w is null) return null;
        w.KarteSetzen(karte);
        if (!w.Bauen.ZeilenAktiv) return null;
        var konto = w.KontoEroeffnen("Frontprobe", startvermoegen: 1e9);
        // Das Probekonto steht im höchsten Stand, damit jede Werkstatt gebaut werden darf (Entwicklerbefehl nur für diese Probe; keine Partie)
        sim.EntwicklerErlaubt = true;
        w.Ausfuehren(konto, new EntwicklerStand(daten.Staende.Count - 1));
        // Alle Werkstätten sind gleich groß (bauen.werkstatt): irgendeine Art, die das Probekonto bauen darf (ohne Stand, ohne Handwerk).
        var art = Enum.GetValues<Betriebsart>().FirstOrDefault(a => w.Bauen.BauherrVerboten(konto, new WerkstattBauen(a, 0, 0, 0)) is null);
        var fronten = karte.Fronten;
        IReadOnlyList<BauBefehl> Frei(BauBefehl vorlage) => w.Bauen.Frontorte(konto, vorlage)
            .Where(o => fronten.Finde(o.Front!.Parzelle) is { Lage: Lage.Kern or Lage.Mauerring }).ToList();
        var wohnhaeuser = Frei(new WohnhausBauen(0, 0, 0, 0)).ToList();
        var werkstaetten = Frei(new WerkstattBauen(art, 0, 0, 0)).ToList();
        var (nw, nk) = (wohnhaeuser.Count, werkstaetten.Count);
        var gesetzt = new List<Rechteck>();
        var haeuser = 0;
        BauBefehl? Nehmen(List<BauBefehl> topf)
        {
            foreach (var o in topf)
            {
                var r = w.Bauen.RechteckVon(o);
                if (gesetzt.Any(g => g.Ueberlappt(r))) continue;
                gesetzt.Add(r);
                return o;
            }
            return null;
        }
        while (haeuser < Kapazitaetspruefung.Haeuser && Nehmen(wohnhaeuser) is not null && Nehmen(werkstaetten) is not null) haeuser++;
        return (haeuser, nw, nk);
    }
}
