using System.Numerics;
using System.Text.Json;
using Reichsgilde;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;
using Rechteck = Reichsgilde.Marktflaeche.Rechteck;

/// <summary>
/// Karren in den Stadttoren (<see cref="Torspur"/>, 28.12.2026): Auf der rechten Spur ragten die Wagen in jede Torburg. Gefahren wird auf allen Wegen, die auf den vier Karten durch ein Tor führen
/// (Bauorte, Betriebe zum Markt und zum Hafen, Betrieb zu Betrieb; durch ungenutzte Tore über das Straßennetz), gemessen gegen die Torburg aus dem Modell (<see cref="Torlaibung"/>).
/// </summary>
static class KarrenTorspurTests
{
    /// <summary>Eine Torburg der Karte: ihr Modell, was die Karren einengt, und wie das Spiel sie und die Mauer daneben für Wege sperrt.</summary>
    sealed record Torburg(string Karte, string Name, string Modell, Mauerlage Lage, List<(float Von, float Bis, float Links, float Rechts)> Profil, Stadttor Tor, List<(string, Rechteck)> Torseiten, List<Rechteck> Mauer)
    {
        public Vector2 Mitte => new((float)Lage.X, (float)Lage.Z);
        public Vector2 Entlang => new((float)Lage.EntlangX, (float)Lage.EntlangZ);
        public Vector2 Feld => new((float)Lage.FeldX, (float)Lage.FeldZ);
    }

    static readonly string[] Karten = ["greybox", "koeln", "messstadt", "probestadt"];

    // Die Dreiecke eines Knotens der glb-Datei
    static List<Vector3> Netz(JsonElement wurzel, byte[] glb, int daten, JsonElement knoten)
    {
        var ecken = new List<Vector3>();
        var ort = knoten.TryGetProperty("translation", out var t) ? new Vector3(t[0].GetSingle(), t[1].GetSingle(), t[2].GetSingle()) : Vector3.Zero;
        Pruefe.Wahr(!knoten.TryGetProperty("rotation", out _) && !knoten.TryGetProperty("scale", out _), "Tormodell ohne Drehung und Maßstab");
        (int Ab, int Anzahl, int Art, int Schritt) Feld(int nummer)
        {
            var a = wurzel.GetProperty("accessors")[nummer];
            var v = wurzel.GetProperty("bufferViews")[a.GetProperty("bufferView").GetInt32()];
            int Zahl(JsonElement e, string name) => e.TryGetProperty(name, out var z) ? z.GetInt32() : 0;
            return (daten + Zahl(a, "byteOffset") + Zahl(v, "byteOffset"), a.GetProperty("count").GetInt32(), a.GetProperty("componentType").GetInt32(), Zahl(v, "byteStride"));
        }
        foreach (var p in wurzel.GetProperty("meshes")[knoten.GetProperty("mesh").GetInt32()].GetProperty("primitives").EnumerateArray())
        {
            var (ab, _, art, schritt) = Feld(p.GetProperty("attributes").GetProperty("POSITION").GetInt32());
            Pruefe.Gleich(5126, art, "Punkte als Kommazahlen");
            var (index, anzahl, indexArt, _) = Feld(p.GetProperty("indices").GetInt32());
            for (var i = 0; i < anzahl; i++)
            {
                var n = indexArt switch { 5125 => (int)BitConverter.ToUInt32(glb, index + 4 * i), 5123 => BitConverter.ToUInt16(glb, index + 2 * i), _ => glb[index + i] };
                var o = ab + n * (schritt > 0 ? schritt : 12);
                ecken.Add(ort + new Vector3(BitConverter.ToSingle(glb, o), BitConverter.ToSingle(glb, o + 4), BitConverter.ToSingle(glb, o + 8)));
            }
        }
        return ecken;
    }

    // Die Tore eines Mauer-Baukastens mit ihren Feuerkörben, wie Stadtansicht.Mauer.cs sie liest
    static Dictionary<string, (List<Vector3> Ecken, List<(float X, float Z)> Feuer)> Tormodelle(string katalog)
    {
        var ordner = Path.GetDirectoryName(Path.GetDirectoryName(Datenpfad.Wirtschaft()))!;
        var glb = File.ReadAllBytes(Path.Combine(ordner, "assets", "modelle", "gebaeude", katalog + ".glb"));
        var lang = BitConverter.ToInt32(glb, 12);
        using var json = JsonDocument.Parse(glb.AsMemory(20, lang));
        var knoten = json.RootElement.GetProperty("nodes").EnumerateArray().ToList();
        var modelle = new Dictionary<string, (List<Vector3>, List<(float, float)>)>();
        foreach (var k in knoten)
        {
            var name = k.GetProperty("name").GetString()!;
            if (name != "Tor" && !name.StartsWith("Tor_", StringComparison.Ordinal)) continue;
            var anker = name == "Tor" ? "Anker_Feuer_" : $"Anker_Feuer_{name[4..]}_";
            var feuer = knoten.Where(f => f.GetProperty("name").GetString() is { } n && n.StartsWith(anker) && n[anker.Length..].All(char.IsAsciiDigit))
                .Select(f => f.GetProperty("translation")).Select(t => (t[0].GetSingle(), t[2].GetSingle())).ToList();
            modelle[name] = (Netz(json.RootElement, glb, 28 + lang, k), feuer);
        }
        return modelle;
    }

    static List<Torburg> Tore(string kennung)
    {
        var liste = new List<Torburg>();
        foreach (var m in Stadtkarte.AusDatei(Datenpfad.Karte(kennung)).Mauern)
        {
            var modelle = Tormodelle(m.Katalog);
            var plan = Mauerplan.Von(m);
            foreach (var tor in plan.Tore)
            {
                var modell = modelle.Keys.Where(k => k != "Tor" && tor.Name.StartsWith(k[4..], StringComparison.OrdinalIgnoreCase)).MaxBy(k => k.Length) ?? "Tor";
                var (ecken, feuer) = modelle[modell];
                var l = tor.Lage;
                Rechteck Flaeche(Mauerlage o, double entlang, double feld, double halbU, double halbV) => new((float)(o.X + entlang * o.EntlangX + feld * o.FeldX), (float)(o.Z + entlang * o.EntlangZ + feld * o.FeldZ),
                    (float)o.EntlangX, (float)o.EntlangZ, (float)halbU, (float)halbV);
                var profil = Torlaibung.Profil(ecken);
                var laibung = Torlaibung.Tor(profil, feuer, new((float)l.X, (float)l.Z), new((float)l.EntlangX, (float)l.EntlangZ))!;
                // Wie das Spiel es für Fußgänger und Wege sperrt (Stadtansicht.Ego.cs, EgoMauerMerken): 5 m Gasse
                var (x0, x1, z0, z1) = (ecken.Min(e => e.X), ecken.Max(e => e.X), ecken.Min(e => e.Z), ecken.Max(e => e.Z));
                var seite = (x1 - x0 - 5f) / 2;
                var seiten = new[] { -1f, 1f }.Select(v => ($"Torseite {tor.Name}", Flaeche(l, (x0 + x1) / 2 + v * (2.5f + seite / 2), (z0 + z1) / 2, seite / 2, (z1 - z0) / 2))).ToList();
                var mauer = plan.Stuecke.Where(s => Math.Abs(s.X - l.X) < 30 && Math.Abs(s.Z - l.Z) < 30).Select(s => Flaeche(s, 0, 0.08, s.Laenge / 2, 1.08)).ToList();
                liste.Add(new(kennung, tor.Name, modell, l, profil, laibung, seiten, mauer));
            }
        }
        return liste;
    }

    // Alle Wege des Kerns, die Karren auf dieser Karte fahren können, mit ihrer Spur
    static List<(string Name, float Spur, Vector2[] Weg)> Wege(string kennung)
    {
        var karte = Stadtkarte.AusDatei(Datenpfad.Karte(kennung));
        var (sim, _) = Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos }, Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft()), new NeuePartie(Rivalen: 1), karte: karte);
        var w = sim.Wirtschaft!;
        var haus = w.KontoEroeffnen("Haus Probe", startvermoegen: 1000000);
        (haus.Stand, haus.WohnhausStufe) = (1, 1);
        haus.BerufLernen("Schmied");
        w.Wohnen.HauswertAktualisieren(haus);
        var wege = new List<(string, float, Vector2[])>();
        void Dazu(string name, float spur, IReadOnlyList<Kartenort>? weg) { if (weg is { Count: >= 2 }) wege.Add((name, spur, weg.Select(o => new Vector2((float)o.X, (float)o.Z)).ToArray())); }
        foreach (var ort in w.Bauen.Bauorte(haus, new WerkstattBauen(Betriebsart.Giesserei, 0, 0, 0)).Cast<WerkstattBauen>())
            foreach (var f in w.FahrwegeAmBauort(ort)) Dazu("Bauort", 0.9f, f.Punkte);
        foreach (var l in w.FreieLiegenschaften.ToList()) w.BetriebEroeffnen(l.Name, l.Art, haus, "");
        foreach (var b in w.Betriebe)
        {
            // Auf dem gewohnten Weg fahren Umlandbetriebe in der Wegmitte, auf einer Sonderfahrt auf der rechten Spur
            foreach (var spur in b.InDerStadt ? new[] { 0.9f } : new[] { 0f, 0.9f })
            {
                Dazu(b.Name, spur, w.Karrenverlauf(b));
                Dazu(b.Name + " Hafen", spur, w.KarrenverlaufZumHafen(b));
            }
        }
        var b0 = w.Betriebe.ToList();
        foreach (var a in b0)
            foreach (var b in b0)
                if (string.CompareOrdinal(a.Name, b.Name) < 0 && (!a.InDerStadt || !b.InDerStadt)) Dazu($"{a.Name} -> {b.Name}", 0.9f, w.KarrenverlaufZwischen(a, b));
        // Tore, durch die niemand fährt: über das Straßennetz hinein und hinaus
        var netz = Karrennetz.Von(karte, alleWege: true);
        var gefahren = wege.ToList();
        foreach (var t in Tore(kennung).Where(t => !gefahren.Any(w => Durch(w.Item3, t))))
            foreach (var seite in new[] { -25f, 0f, 25f })
                if (t.Mitte + t.Feld * 35 is var a && t.Mitte - t.Feld * 25 + t.Entlang * seite is var i)
                    foreach (var spur in new[] { 0f, 0.9f }) Dazu("Straße", spur, netz.FahrtMitVerlauf(new(a.X, a.Y), new(i.X, i.Y)).Punkte is { Count: > 4 } p ? p.Skip(1).SkipLast(1).ToList() : null);
        return wege;
    }

    static readonly (float J, float E)[] Ein = [(5, 3), (5, 5), (8, 5), (3, 8), (8, 8), (14, 7), (3, 0), (6, 0)];
    static readonly Rechteck Werkstatt = new(-31.143f, -153.731f, -0.10996f, -0.99394f, 6f, 5f);

    /// <summary>Wie das Spiel den Weg des Kerns ausrundet.</summary>
    static Vector2[] Ausgeholt(Vector2[] roh, float spur, List<Torburg> tore)
    {
        var sperren = tore.SelectMany(t => t.Torseiten.Select(s => s.Item2).Concat(t.Mauer)).ToList();
        var vorher = Wegbogen.Ausholen(roh, 9f, (q, rad) => sperren.All(r => r.Abstand(q.X, q.Y) >= rad));
        var weg = Wegbogen.Hofbogen(vorher, _ => true);
        List<Rechteck> amTor = [Werkstatt, .. tore.SelectMany(t => t.Torseiten).Select(s => s.Item2)];
        return Wegbogen.VorDemTor(weg, vorher, spur, Wegbogen.Durchfahrten(tore.SelectMany(t => t.Torseiten)), (w, weit, grenze) => Wegbogen.Hoftiefe(w, spur, amTor, weit, false, grenze));
    }

    sealed record Torweg(string Name, float Spur, Vector2[] Weg, float Laenge, float Bei);

    /// <summary>Die Wege durch dieses Tor, von gleich verlaufenden nur einer.</summary>
    static List<Torweg> Wege(Torburg t, List<Torburg> tore, List<(string Name, float Spur, Vector2[] Weg)> alle)
    {
        var (liste, gesehen) = (new List<Torweg>(), new HashSet<string>());
        foreach (var (name, spur, roh) in alle)
        {
            if (!Durch(roh, t)) continue;
            var weg = Ausgeholt(roh, spur, tore);
            var laenge = MarktparkTests.Lang(weg);
            var bei = Enumerable.Range(0, (int)(laenge * 5)).Select(i => i * 0.2f).MinBy(m => Vector2.Distance(Karrenblende.Verlaengert(weg, m, laenge), t.Mitte));
            var form = $"{spur}";
            foreach (var d in new[] { -40, -30, -20, -12, -8, -4, 0, 4, 8, 12, 20, 30, 40 })
                if (Karrenblende.Verlaengert(weg, Math.Clamp(bei + d, 0, laenge), laenge) - t.Mitte is var p) form += $" {Vector2.Dot(p, t.Entlang):0}/{Vector2.Dot(p, t.Tor.Feld):0}";
            if (gesehen.Add(form)) liste.Add(new(name, spur, weg, laenge, bei));
        }
        return liste;
    }

    /// <summary>Kleinster Abstand zur Torburg (negativ: so tief ragt der Wagen hinein), größter Schritt des Zugpunkts, größte Drehung des Tiers je Schritt, sein Blick neben die Bahn, Querdrift.</summary>
    sealed record Messung(float Eng = 9f, string Wo = "", float Sprung = 0, float Dreh = 0, float Quer = 0, double Drift = 0)
    {
        public Messung Mit(Messung m) => new(Math.Min(Eng, m.Eng), m.Eng < Eng ? m.Wo : Wo, Math.Max(Sprung, m.Sprung), Math.Max(Dreh, m.Dreh), Math.Max(Quer, m.Quer), Math.Max(Drift, m.Drift));
        public override string ToString() => $"Schritt {Sprung:0.000} m, Drehung {Dreh:0.0}, Blick {Quer:0} Grad, Drift {Drift:0.0} mm";
    }

    /// <summary>Fährt 45 m vor bis 45 m hinter das Tor, soweit der Wagen dort zu sehen ist.</summary>
    static Messung Fahren(Torburg t, Torweg w, string typ, bool hin, Func<float, (Vector2 Zug, Vector2 Kurs)> bahn, float schritt = 0.05f)
    {
        var l = Wegbogen.Gespann(typ);
        var deichsel = (float)l.Deichsel;
        var (von, bis) = Karrenblende.Bereich(w.Weg, w.Laenge, typ, hin, Karrenblende.Halt(typ, w.Laenge), deichsel);
        (von, bis) = (Math.Max(von, w.Bei - 45), Math.Min(bis, w.Bei + 45));
        var (e, park, vorher, meter) = (new Messung(), new Parkmessung(), Vector2.Zero, 0f);
        for (var i = 0; i * schritt <= bis - von; i++)
        {
            var alt = meter;
            meter = hin ? von + i * schritt : bis - i * schritt;
            var (zug, kurs) = bahn(meter);
            if (i == 0) l.Setzen(zug.X, zug.Y, kurs.X, kurs.Y);
            else
            {
                var lage = Marktparkraum.Von(l);
                Karrenblende.Ziehen(l, bahn, alt, meter, schritt * 2.5);
                Marktparkraum.Messen(park, lage, l);
                e = e with { Sprung = Math.Max(e.Sprung, Vector2.Distance(zug, vorher)), Dreh = Math.Max(e.Dreh, Grad(lage.KursX * l.KursX + lage.KursZ * l.KursZ)), Quer = Math.Max(e.Quer, Grad(kurs.X * l.KursX + kurs.Y * l.KursZ)) };
            }
            vorher = zug;
            if (Torspur.Abstand(Marktparkraum.Huellen(l, typ), t.Tor.Laibung, e.Eng) is var d && d < e.Eng)
                e = e with { Eng = d, Wo = $"{w.Name} {(hin ? "hin" : "heim")} Spur {w.Spur}, Zugpunkt {Vector2.Dot(zug - t.Mitte, t.Entlang):0.0}/{Vector2.Dot(zug - t.Mitte, t.Tor.Feld):0.0} am Tor" };
        }
        return e with { Drift = park.QuerdriftMm };
    }

    static float Grad(double cos) => (float)(Math.Acos(Math.Clamp(cos, -1, 1)) * 180 / Math.PI);

    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, List<(Torburg Tor, List<Torweg> Wege)>> _staedte = new();
    static List<(Torburg Tor, List<Torweg> Wege)> Stadt(string karte) => _staedte.GetOrAdd(karte, k =>
    {
        var (tore, wege) = (Tore(k), Wege(k));
        return tore.Select(t => (t, Wege(t, tore, wege))).ToList();
    });

    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, List<Vector2>> _maerkte = new();
    static Dictionary<string, Torspur> Spuren(string karte, Torweg w, Torspur.Merker? merker = null) => Torspur.Fuer(w.Weg, w.Laenge, w.Spur, Stadt(karte).ConvertAll(t => t.Tor.Tor),
        [.. Stadt(karte).SelectMany(t => t.Tor.Mauer), .. karte == "koeln" ? new[] { Werkstatt with { HalbU = 5, HalbV = 4 } } : []],
        _maerkte.GetOrAdd(karte, k => Stadtkarte.AusDatei(Datenpfad.Karte(k)).Marktplaetze.Select(m => new Vector2((float)m.Punkt[0], (float)m.Punkt[1])).ToList()), merker);

    static void Durchfahren(string karte)
    {
        var (fehler, kehren, merker, proben, zeiten) = (new List<string>(), new List<string>(), new Torspur.Merker(), 0, new List<double>());
        foreach (var (t, wege) in Stadt(karte))
        {
            Pruefe.Wahr(wege.Count >= 2, $"{karte} {t.Name}: {wege.Count} Wege");
            var spuren = wege.ToDictionary(w => w, w =>
            {
                var uhr = System.Diagnostics.Stopwatch.StartNew();
                var s = Spuren(karte, w, merker);
                zeiten.Add(uhr.Elapsed.TotalMilliseconds);
                return s;
            });
            foreach (var typ in Karrenblende.Typen)
            {
                var (alt, neu, grob, laengstes) = (new Messung(), new Messung(), new Messung(), 0f);
                foreach (var w in wege)
                {
                    var s = spuren[w][typ];
                    proben += s.Proben;
                    if (s.Vorfahrt is null) { kehren.Add($"{t.Name} {w.Name}"); continue; }
                    laengstes = Math.Max(laengstes, s.Vorfahrt.Plaetze(true).Max(p => p.Bis - p.Von));
                    var deichsel = (float)Wegbogen.Gespann(typ).Deichsel;
                    foreach (var hin in new[] { true, false })
                    {
                        (Vector2, Vector2) Gewohnt(float m) => Karrenblende.Zugpunkt(w.Weg, w.Laenge, m, hin, deichsel, w.Spur);
                        (Vector2, Vector2) Tor(float m) => s.Zugpunkt(m, hin, Gewohnt);
                        var (vorher, jetzt) = (Fahren(t, w, typ, hin, Gewohnt), Fahren(t, w, typ, hin, Tor));
                        (alt, neu, grob) = (alt.Mit(vorher), neu.Mit(jetzt), grob.Mit(Fahren(t, w, typ, hin, Tor, 0.5f))); // 0,5 m je Bild: etwa Tempo 4 bei 15 Bildern
                        var wer = $"{t.Name} {typ} {w.Name} {(hin ? "hin" : "heim")} Spur {w.Spur}";
                        // Stetig: Der Zugpunkt springt nicht, und das Tier dreht nicht auf der Stelle
                        if (jetzt.Sprung > 0.12f) fehler.Add($"{wer}: Zugpunkt {jetzt.Sprung:0.000} m auf 0,05 m Fahrt");
                        if (jetzt.Dreh > 8f) fehler.Add($"{wer}: das Tier dreht {jetzt.Dreh:0.0} Grad auf 5 cm");
                    }
                }
                Console.WriteLine($"TORSPUR {karte} | {t.Name} | {typ} | vorher {alt.Eng:0.00} m | jetzt {neu.Eng:0.00} m | in halben Metern {grob.Eng:0.00} m | {wege.Count} Wege, versperrt bis {laengstes:0} m | {neu} (vorher {alt}) | eng: {neu.Wo}");
                if (Math.Min(neu.Eng, grob.Eng) <= 0f) fehler.Add($"{t.Name} {typ}: {neu.Eng:0.00} m ({neu.Wo}), in halben Metern {grob.Eng:0.00} m");
                if (neu.Quer > Math.Max(30f, alt.Quer + 25f)) fehler.Add($"{t.Name} {typ}: Das Tier blickt {neu.Quer:0} Grad neben seine Bahn (vorher {alt.Quer:0})");
                if (neu.Drift > Math.Max(15f, alt.Drift + 2f)) fehler.Add($"{t.Name} {typ}: Querdrift {neu.Drift:0.0} mm je 5 cm (vorher {alt.Drift:0.0})");
                Pruefe.Wahr(alt.Eng < 0f, $"Gegenprobe {t.Name} {typ}: Auf der gewohnten Spur streifte er ({alt.Eng:0.00} m)");
            }
        }
        Console.WriteLine($"TORSPUR {karte}: {proben} Probefahrten auf {zeiten.Count} Wegen, je Weg im Mittel {zeiten.Average():0} ms, höchstens {zeiten.Max():0} ms");
        Pruefe.Gleich("", string.Join("; ", fehler));
        // Wer von einem Hof im Feld zu einem anderen im Feld fährt, wendet auf dem Wegknoten im Tor; durch das Tor fährt er nicht
        Pruefe.Gleich(karte == "greybox" ? "Westtor Holzschlag im Eichenforst -> Steinbruch am Felsenhang" : "", string.Join("; ", kehren.Distinct()));
    }

    /// <summary>Ein Wagen im Gegenverkehr: gefahren wird mit der Vorfahrt am Tor, dem Abstand zum Vordermann und der Schleppkurve des Spiels.</summary>
    sealed class Wagen(string name, string typ, Torspur spur, Torweg weg, bool hin, float start)
    {
        public readonly string Name = $"{name} ({typ}, {(hin ? "hin" : "heim")})", Typ = typ;
        public readonly Torspur Spur = spur;
        public readonly Torweg Weg = weg;
        public readonly bool Hin = hin;
        public readonly Gespannlauf Lauf = Wegbogen.Gespann(typ);
        public float Gefahren = start, Gewartet;
        public float Tempo = Reichsgilde.Core.Tests.Karrenspiel.Meterjesekunde(typ);
        float Meter(float g) => Hin ? g : Weg.Laenge - g;
        (Vector2, Vector2) Bahn(float m) => Spur.Zugpunkt(m, Hin, x => Karrenblende.Zugpunkt(Weg.Weg, Weg.Laenge, x, Hin, (float)Lauf.Deichsel, Weg.Spur));
        public override string ToString() => $"{Name} {Meter(Gefahren) - Weg.Bei:0.0} m am Tor, versperrt {string.Join(", ", Spur.Vorfahrt!.Plaetze(Hin).Select(p => $"{p.Von - Weg.Bei:0} bis {p.Bis - Weg.Bei:0}"))}";
        public Mitfahrer Mit => new(Typ, Weg.Weg, Weg.Laenge, Hin, Meter(Gefahren), Name);
        public bool ImTor => Spur.Vorfahrt!.Plaetze(Hin).Any(p => Meter(Gefahren) > p.Von - 1f && Meter(Gefahren) < p.Bis + 1f);
        public void Fahren(float bis)
        {
            if (!Lauf.Bereit) { var (zug, kurs) = Bahn(Meter(Gefahren)); Lauf.Setzen(zug.X, zug.Y, kurs.X, kurs.Y); }
            Karrenblende.Ziehen(Lauf, Bahn, Meter(Gefahren), Meter(bis), Math.Max(0.1f, (bis - Gefahren) * 2.5f));
            Gefahren = bis;
        }
    }

    /// <summary>Kleinster Abstand zweier Entgegenkommender (negativ: so tief ineinander), solange einer von ihnen am Tor nicht ausweichen kann, und ob alle durchkamen.</summary>
    static (float Eng, string Wo, bool Fertig, float Laengstes) Begegnen(List<Wagen> wagen, float bis, float dt, float tempo, bool vorfahrt)
    {
        var (regel, kolonne, eng, wo, t) = (new Platzvorfahrt<Wagen>(), new Karrenkolonne(), 9f, "", 0f);
        foreach (var w in wagen) w.Fahren(w.Gefahren);
        for (; t < 900f / tempo && wagen.Any(w => w.Gefahren < bis); t += dt)
        {
            regel.Beginnt();
            foreach (var w in wagen)
            {
                if (w.Gefahren >= bis) continue; // am Ziel, blendet aus
                var schritt = w.Tempo * tempo * dt;
                var grenze = kolonne.Grenze(w.Mit, wagen.Where(a => a != w && a.Hin == w.Hin && a.Gefahren < bis).Select(a => a.Mit).ToList());
                if (vorfahrt) grenze = Math.Min(grenze, regel.Grenze(w, w.Spur.Vorfahrt!, w.Hin, w.Gefahren, w.Gefahren + schritt, true, dt));
                var ziel = Math.Max(w.Gefahren, Math.Min(w.Gefahren + schritt, grenze));
                if (ziel - w.Gefahren < schritt * 0.5f) w.Gewartet += dt * tempo;
                w.Fahren(ziel);
            }
            for (var i = 0; i < wagen.Count; i++)
                for (var j = 0; j < i; j++)
                {
                    var (a, b) = (wagen[i], wagen[j]);
                    if (a.Hin == b.Hin || a.Gefahren >= bis || b.Gefahren >= bis || !a.ImTor && !b.ImTor) continue;
                    var (h, k) = (Marktparkraum.Huellen(a.Lauf, a.Typ), Marktparkraum.Huellen(b.Lauf, b.Typ));
                    if (Torspur.Abstand(h, [k.Kasten, k.Zug], eng) is var d && d < eng) (eng, wo) = (d, $"{a} und {b}, Sekunde {t * tempo:0}");
                }
        }
        return (eng, wo, wagen.All(w => w.Gefahren >= bis), wagen.Max(w => w.Gewartet));
    }

    static void Gegenverkehr(string karte)
    {
        var fehler = new List<string>();
        var merker = new Torspur.Merker();
        foreach (var (t, wege) in Stadt(karte))
            foreach (var spur in new[] { 0f, 0.9f })
            {
                // Der Weg mit dem meisten Platz vor und hinter dem Tor
                var w = wege.Where(x => x.Spur == spur && Spuren(karte, x, merker)["Handkarren"].Vorfahrt is not null).MaxBy(x => Math.Min(60, Math.Min(x.Bei, x.Laenge - x.Bei)));
                if (w is null) continue;
                // Beide Enden gerade verlängert: Platz zum Warten
                Vector2[] lang = [w.Weg[0] + Vector2.Normalize(w.Weg[0] - w.Weg[1]) * 110, .. w.Weg, w.Weg[^1] + Vector2.Normalize(w.Weg[^1] - w.Weg[^2]) * 110];
                w = w with { Weg = lang, Laenge = MarktparkTests.Lang(lang), Bei = w.Bei + 110 };
                var (spuren, gegenprobe) = (Spuren(karte, w, merker), 9f);
                foreach (var (name, hin, heim) in new[]
                {
                    ("zwei Große", new[] { 2 }, new[] { 2 }), ("Hand und Pferd", [0], [1]), ("Pferd und Großer", [1], [2]), ("Kolonnen", [1, 0, 2], [2, 0]),
                })
                    foreach (var (dt, tempo) in new[] { (1 / 15f, 1f), (1 / 30f, 4f), (1 / 15f, 16f) })
                    {
                        if (tempo != 4f && name is "Hand und Pferd" or "Pferd und Großer") continue;
                        List<Wagen> Neu()
                        {
                            var liste = new List<Wagen>();
                            void Reihe(int[] arten, bool h) { for (var i = 0; i < arten.Length; i++) if (Karrenblende.Typen[arten[i]] is var typ) liste.Add(new($"Wagen {i + 1}", typ, spuren[typ], w, h, (h ? w.Bei : w.Laenge - w.Bei) - 70 - i * 12)); }
                            Reihe(hin, true);
                            Reihe(heim, false);
                            return liste;
                        }
                        var bis = Math.Max(w.Bei, w.Laenge - w.Bei) + 75;
                        var mit = Begegnen(Neu(), bis, dt, tempo, true);
                        var ohne = name == "zwei Große" && tempo == 16f ? Begegnen(Neu(), bis, dt, tempo, false).Eng : 9f;
                        Console.WriteLine($"TORGEGENVERKEHR {karte} | {t.Name} | Spur {spur} | {name} | Tempo {tempo} | Abstand {mit.Eng:0.00} m{(ohne < 9f ? $" (ohne Regel {ohne:0.00})" : "")} | längstes Warten {mit.Laengstes:0} s | {mit.Wo}");
                        if (!mit.Fertig) fehler.Add($"{t.Name} Spur {spur} {name} Tempo {tempo}: nicht alle kommen durch");
                        if (mit.Eng <= 0f) fehler.Add($"{t.Name} Spur {spur} {name} Tempo {tempo}: {mit.Eng:0.00} m, {mit.Wo}");
                        gegenprobe = Math.Min(gegenprobe, ohne);
                    }
                Pruefe.Wahr(gegenprobe < -1f, $"Gegenprobe {t.Name} Spur {spur}: Ohne die Regel führen sie durcheinander ({gegenprobe:0.00} m)");
            }
        Pruefe.Gleich("", string.Join("; ", fehler));
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Torspur: Die freie Breite jeder Torburg kommt aus ihrem Modell: 3,6 m am allgemeinen Tor, 3,4 m an den drei Kölner Torburgen, zwischen den Torflügeln knapp 2,9 und 2,7 m", () =>
        {
            foreach (var (katalog, erwartet) in new[] { ("stadtmauer", 1), ("stadtmauer_koeln", 4) })
            {
                var modelle = Tormodelle(katalog);
                Pruefe.Gleich(erwartet, modelle.Count, katalog);
                foreach (var (name, (ecken, feuer)) in modelle)
                {
                    var profil = Torlaibung.Profil(ecken);
                    var (bogen, fluegel) = (profil.Where(p => p.Von > -1.5f && p.Bis < 1.5f).Min(p => p.Links + p.Rechts), profil.Min(p => p.Links + p.Rechts));
                    Console.WriteLine($"TORBREITE {katalog} {name}: Bogen {bogen:0.00} m, zwischen den Torflügeln {fluegel:0.00} m, von {profil[0].Von:0.00} bis {profil[^1].Bis:0.00} m");
                    var koelner = name != "Tor";
                    Pruefe.Wahr(Math.Abs(bogen - (koelner ? 3.4f : 3.6f)) < 0.02f, $"{katalog} {name}: Bogen {bogen:0.00} m");
                    Pruefe.Wahr(Math.Abs(fluegel - (koelner ? 2.7f : 2.87f)) < 0.03f, $"{katalog} {name}: zwischen den Torflügeln {fluegel:0.00} m");
                    Pruefe.Wahr(profil.All(p => Math.Abs(p.Links - p.Rechts) < 0.02f), $"{katalog} {name}: links und rechts gleich");
                    Pruefe.Gleich(2, feuer.Count, $"{katalog} {name}: Feuerkörbe");
                }
            }
        });
        foreach (var karte in Karten)
        {
            yield return ($"Torspur: In {karte} fährt jede Karrenart durch jedes Stadttor, ohne die Torburg zu berühren, in beiden Richtungen und ohne Sprung, Knick oder Drehen auf der Stelle", () => Durchfahren(karte));
            yield return ($"Torspur: In {karte} wartet Gegenverkehr vor dem Stadttor, bis es frei ist; keiner fährt durch einen anderen, alle kommen durch (Tempo 1, 4 und 16)", () => Gegenverkehr(karte));
        }
    }

    static bool Durch(Vector2[] weg, Torburg t) => weg.Zip(weg.Skip(1)).Any(p => Strecke(t.Mitte, p.First, p.Second) < 1);

    static float Strecke(Vector2 p, Vector2 a, Vector2 b)
    {
        var d = b - a;
        return Vector2.Distance(p, a + d * (d.LengthSquared() < 1e-8f ? 0f : Math.Clamp(Vector2.Dot(p - a, d) / d.LengthSquared(), 0f, 1f)));
    }
}
