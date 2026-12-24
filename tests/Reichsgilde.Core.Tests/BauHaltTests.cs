using System.Numerics;

namespace Reichsgilde.Core.Tests;

// S2-16: Auf der Baustelle schwebt nichts. Der Test kennt die Regel des Spiels (BauRohbau.Haengendes) nicht, er baut jedes baubare Modell
// selbst in 10-cm-Würfeln von unten nach oben auf: Was entsteht, ohne über andere Würfel mit dem Boden verbunden zu sein, darf höchstens
// einen halben Meter weit wachsen, bis es Halt findet. Ausgenommen ist nur das Strohdach des alten Fachwerkhauses, das wie eine Haube über die
// Mauern reicht.
static class BauHaltTests
{
    const float Wuerfel = 0.1f, Erlaubt = 0.5f;

    static readonly string[] Alt =
    {
        "alchimist", "buergerhaus", "dieb", "fachwerkhaus", "gardist", "geldleiher", "parfumeur", "prediger", "schmied", "steinhaus", "steinmetz", "tischler", "wirt",
    };

    // Baubare Modelle: Werkstätten und Kirche, alte Wohnhäuser, die Gießerei und alle Wohnhäuser der Völker (ohne Räume).
    static List<string> Modelle()
    {
        var ordner = Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, "..", "assets", "modelle", "gebaeude", "neubau");
        return Alt.Select(n => "gebaeude/" + n).Append(Schmiedmodell.Eins)
            .Concat(Directory.GetFiles(ordner, "wohnhaus_*.glb").Select(Path.GetFileNameWithoutExtension)
                .Where(n => !n!.EndsWith("_innen") && !n.Contains("_bibliothek") && !n.Contains("_hinterzimmer")).Order(StringComparer.Ordinal).Select(n => "gebaeude/neubau/" + n)).ToList();
    }

    // Freie Teile: Unterkante, Höhe des Halts und Ort, sofern sie mehr als das Erlaubte dazwischen haben. Ohne Halt: Höhe des ganzen Teils.
    internal static List<(float Unten, float Halt, Vector3 Ort)> Schwebendes(IEnumerable<BauRohbau.Dreieck> dreiecke, IEnumerable<BauRohbau.Holz> quader, bool haube = false)
    {
        var zellen = new HashSet<(int Y, int X, int Z)>();
        void Setzen(Vector3 p) => zellen.Add(((int)MathF.Floor(p.Y / Wuerfel), (int)MathF.Floor(p.X / Wuerfel), (int)MathF.Floor(p.Z / Wuerfel)));
        foreach (var d in dreiecke)
        {
            // Halbieren an der längsten Seite, bis jedes Stück in einen Würfel passt.
            var stapel = new Stack<BauRohbau.Dreieck>();
            stapel.Push(d);
            while (stapel.TryPop(out var t))
            {
                float ab = Vector3.DistanceSquared(t.A, t.B), bc = Vector3.DistanceSquared(t.B, t.C), ca = Vector3.DistanceSquared(t.C, t.A);
                float lang = Math.Max(ab, Math.Max(bc, ca));
                if (lang <= Wuerfel * Wuerfel) { Setzen(t.A); Setzen(t.B); Setzen(t.C); continue; }
                var (a, b, c) = lang == ab ? (t.A, t.B, t.C) : lang == bc ? (t.B, t.C, t.A) : (t.C, t.A, t.B);
                var m = (a + b) / 2;
                stapel.Push(new(a, m, c));
                stapel.Push(new(m, b, c));
            }
        }
        foreach (var q in quader)
            for (float y = -q.Mass.Y / 2; y <= q.Mass.Y / 2; y += Wuerfel / 2)
                for (float x = -q.Mass.X / 2; x <= q.Mass.X / 2; x += Wuerfel)
                    for (float z = -q.Mass.Z / 2; z <= q.Mass.Z / 2; z += Wuerfel) Setzen(q.Mitte + new Vector3(x, y, z));

        var folge = zellen.ToArray();
        Array.Sort(folge);
        var nummer = new Dictionary<(int, int, int), int>(folge.Length);
        var eltern = new int[folge.Length];
        var unten = new int[folge.Length]; // Unterkante des Teils; am Boden sehr klein
        var rand = new (int X0, int X1, int Z0, int Z1)[folge.Length];
        int Wurzel(int i)
        {
            while (eltern[i] != i) i = eltern[i] = eltern[eltern[i]];
            return i;
        }
        const int Boden = -1000;
        var frei = new List<(float, float, Vector3)>();
        void Melden(int wurzel, int hoehe)
        {
            if (unten[wurzel] == Boden || (hoehe - unten[wurzel]) * Wuerfel <= Erlaubt) return;
            var r = rand[wurzel];
            if (haube && Math.Min(r.X1 - r.X0, r.Z1 - r.Z0) * Wuerfel > 4) return;
            var (y, x, z) = folge[wurzel];
            frei.Add((unten[wurzel] * Wuerfel, hoehe * Wuerfel, new Vector3(x, y, z) * Wuerfel));
        }
        for (int i = 0; i < folge.Length; i++)
        {
            var (y, x, z) = folge[i];
            eltern[i] = i;
            unten[i] = y * Wuerfel < 0.35f ? Boden : y;
            nummer[folge[i]] = i;
            rand[i] = (x, x, z, z);
            for (int a = -1; a <= 1; a++)
                for (int b = -1; b <= 1; b++)
                    for (int c = -1; c <= 1; c++)
                    {
                        if (!nummer.TryGetValue((y + a, x + b, z + c), out int j)) continue;
                        int v = Wurzel(i), w = Wurzel(j);
                        if (v == w) continue;
                        // Zwei Teile wachsen zusammen. Steht eines am Boden, hat das andere jetzt Halt.
                        if (unten[v] == Boden) Melden(w, y);
                        else if (unten[w] == Boden) Melden(v, y);
                        eltern[w] = v;
                        unten[v] = Math.Min(unten[v], unten[w]);
                        rand[v] = (Math.Min(rand[v].X0, rand[w].X0), Math.Max(rand[v].X1, rand[w].X1), Math.Min(rand[v].Z0, rand[w].Z0), Math.Max(rand[v].Z1, rand[w].Z1));
                    }
        }
        for (int i = 0; i < folge.Length; i++)
            if (Wurzel(i) == i) Melden(i, folge[^1].Y);
        return frei;
    }

    static string Text(string datei, IEnumerable<(float Unten, float Halt, Vector3 Ort)> frei) =>
        datei + ": " + string.Join("; ", frei.Take(5).Select(f => $"frei von {f.Unten:0.0} bis {f.Halt:0.0} m bei {f.Ort.X:0.0} | {f.Ort.Z:0.0}"));

    // Was im offenen Rohbau zu sehen ist: das Modell ohne die später ergänzten Teile und ohne Blattkarten, dazu der Schornsteinschacht.
    static (List<BauRohbau.Dreieck> Sichtbar, List<BauRohbau.Holz> Schaechte) Offen(BauRohbauTests.Bau b)
    {
        var schaechte = BauRohbau.Schaechte(b.Dreiecke, b.Feld, BauRohbau.Bodenhoehe(b.Dreiecke, b.Feld, b.Lagen[0]));
        var spaeter = BauRohbau.Spaeter(b.Dreiecke, b.Feld, schaechte);
        return (b.Dreiecke.Where((_, i) => !spaeter[i] && !b.Blatt[i]).ToList(), schaechte);
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        const int Gruppen = 8;
        for (int g = 0; g < Gruppen; g++)
        {
            int gruppe = g;
            yield return ($"Baustelle S2-16: in keinem Baufortschritt schwebt ein Teil (Modelle {g + 1} von {Gruppen})", () =>
            {
                var alle = Modelle();
                Pruefe.Gleich(70, alle.Count);
                var fehler = new List<string>();
                for (int i = gruppe; i < alle.Count; i += Gruppen)
                {
                    var (sichtbar, schaechte) = Offen(BauRohbauTests.Lesen(alle[i]));
                    var frei = Schwebendes(sichtbar, schaechte, haube: alle[i] == "gebaeude/fachwerkhaus");
                    if (frei.Count > 0) fehler.Add(Text(alle[i], frei));
                }
                Pruefe.Wahr(fehler.Count == 0, string.Join("\n", fehler));
            });
        }
        yield return ("Baustelle S2-16: Gegenprobe – ohne die Regel fallen Rauchfang, Lastenaufzug und Laterne auf", () =>
        {
            foreach (var (datei, von, bis) in new[] { ("gebaeude/schmied", 1.5f, 1.8f), (Schmiedmodell.Eins, 2.8f, 3.4f), ("gebaeude/gardist", 0.9f, 1.1f) })
            {
                var frei = Schwebendes(BauRohbauTests.Lesen(datei).Dreiecke, Array.Empty<BauRohbau.Holz>());
                Pruefe.Wahr(frei.Any(f => f.Unten >= von && f.Unten <= bis), Text(datei, frei));
            }
        });
        yield return ("Baustelle S2-16: Blattkarten – nur die Linde im Stadthof der Elben ist eine Baumkrone (ganz und über dem Stamm), alles andere Efeu", () =>
        {
            int mitBlatt = 0;
            foreach (var datei in Modelle().Where(m => m.Contains("wohnhaus_elb_")))
            {
                var b = BauRohbauTests.Lesen(datei);
                if (!b.Blatt.Any(x => x)) continue;
                mitBlatt++;
                var spaeter = BauRohbau.Spaeter(b.Dreiecke, b.Feld, BauRohbau.Schaechte(b.Dreiecke, b.Feld, BauRohbau.Bodenhoehe(b.Dreiecke, b.Feld, b.Lagen[0])));
                var krone = b.Dreiecke.Where((_, i) => b.Blatt[i] && spaeter[i]).SelectMany(d => new[] { d.A, d.B, d.C }).ToList();
                Pruefe.Gleich(datei.EndsWith("elb_s5_g1"), BauRohbau.IstKrone(krone.Count / 3), $"{datei}: {krone.Count / 3} lose Dreiecke");
                if (!BauRohbau.IstKrone(krone.Count / 3)) continue;
                Pruefe.Gleich(84 * 4, krone.Count / 3, datei); // 84 Karten mit zwei Seiten (baum_linde)
                float unten = krone.Min(p => p.Y), oben = krone.Max(p => p.Y);
                Pruefe.Wahr(unten > 1.5f && oben - unten is > 1.5f and < 4 && krone.Max(p => p.X) - krone.Min(p => p.X) < 5, $"{datei}: Krone von {unten:0.0} bis {oben:0.0} m");
            }
            Pruefe.Gleich(14, mitBlatt);
        });
        yield return ("Baustelle S2-16: weggelassen wird nur wenig – Mauern, Dach und Fenster hängen nie", () =>
        {
            foreach (var b in Modelle().Select(BauRohbauTests.Lesen))
            {
                var haengt = BauRohbau.Haengendes(b.Dreiecke, BauRohbau.Schaechte(b.Dreiecke, b.Feld, BauRohbau.Bodenhoehe(b.Dreiecke, b.Feld, b.Lagen[0])));
                float weg = 0, ganz = 0;
                for (int i = 0; i < haengt.Length; i++)
                {
                    if (b.Blatt[i]) continue;
                    float f = Vector3.Cross(b.Dreiecke[i].B - b.Dreiecke[i].A, b.Dreiecke[i].C - b.Dreiecke[i].A).Length() / 2;
                    ganz += f;
                    if (haengt[i]) weg += f;
                }
                Pruefe.Wahr(weg < 0.02f * ganz, $"{b.Datei}: {weg:0.0} von {ganz:0} m²");
            }
        });
    }
}
