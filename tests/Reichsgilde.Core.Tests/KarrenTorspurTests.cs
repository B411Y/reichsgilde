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
static partial class KarrenTorspurTests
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
                    if (!s.DurchTor) { kehren.Add($"{t.Name} {w.Name}"); continue; }
                    laengstes = Math.Max(laengstes, s.Vorfahrt!.Plaetze(true).Max(p => p.Bis - p.Von));
                    foreach (var hin in new[] { true, false })
                    {
                        (Vector2, Vector2) Gewohnt(float m) => s.Gewohnt(m, hin);
                        (Vector2, Vector2) Tor(float m) => s.Zugpunkt(m, hin, Gewohnt);
                        var (vorher, jetzt) = (Fahren(t, w, typ, hin, Gewohnt), Fahren(t, w, typ, hin, Tor));
                        (alt, neu, grob) = (alt.Mit(vorher), neu.Mit(jetzt), grob.Mit(Fahren(t, w, typ, hin, Tor, 0.5f))); // 0,5 m je Bild: etwa Tempo 4 bei 15 Bildern
                        var wer = $"{t.Name} {typ} {w.Name} {(hin ? "hin" : "heim")} Spur {w.Spur}";
                        // Stetig: Der Zugpunkt springt nicht, und das Tier dreht nicht auf der Stelle
                        if (jetzt.Sprung > 0.12f) fehler.Add($"{wer}: Zugpunkt {jetzt.Sprung:0.000} m auf 0,05 m Fahrt");
                        if (jetzt.Dreh > 8f) fehler.Add($"{wer}: das Tier dreht {jetzt.Dreh:0.0} Grad auf 5 cm");
                        // Auf jedem Weg für sich: So fällt ein neuer Knick auch an einem Tor auf, an dem ein anderer Weg schon immer scharf abbog
                        if (jetzt.Quer > Math.Max(40f, vorher.Quer + 26f)) fehler.Add($"{wer}: Das Tier blickt {jetzt.Quer:0} Grad neben seine Bahn (vorher {vorher.Quer:0})");
                        if (jetzt.Drift > Math.Max(15f, vorher.Drift + 10f)) fehler.Add($"{wer}: Querdrift {jetzt.Drift:0.0} mm je 5 cm (vorher {vorher.Drift:0.0})");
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

    /// <summary>Ein Wagen am Tor: gefahren wird mit der Vorfahrt und der Schlange dort (<see cref="Torvorfahrt{T}"/>) und der Schleppkurve des Spiels, sonst folgt er keinem (wie auf der Hinfahrt zum Markt).</summary>
    sealed class Wagen(string name, string typ, Torspur spur, Torweg weg, bool hin, float vorDemTor)
    {
        public readonly string Typ = typ;
        public readonly Torspur Spur = spur;
        public readonly Torweg Weg = weg;
        public readonly bool Hin = hin;
        public Gespannlauf Lauf = Wegbogen.Gespann(typ);
        public readonly float Tor = hin ? weg.Bei : weg.Laenge - weg.Bei;
        public float Gefahren = Math.Max(0f, (hin ? weg.Bei : weg.Laenge - weg.Bei) - vorDemTor), Gewartet;
        public float Kern = Math.Max(0f, (hin ? weg.Bei : weg.Laenge - weg.Bei) - vorDemTor);
        /// <summary>Am Anfang seines Weges ist er noch verborgen, bis er losdarf.</summary>
        public bool Da = (hin ? weg.Bei : weg.Laenge - weg.Bei) > vorDemTor;
        public bool Steht, Gesehen = true;
        /// <summary>Ab dieser Sekunde (Spielzeit) ist er unterwegs.</summary>
        public float Start;
        public float Tempo = Reichsgilde.Core.Tests.Karrenspiel.Meterjesekunde(typ);
        float Meter(float g) => Hin ? g : Weg.Laenge - g;
        (Vector2, Vector2) Bahn(float m) => Spur.Zugpunkt(m, Hin, x => Spur.Gewohnt(x, Hin));
        public override string ToString() => $"{name} ({Typ}, {Weg.Name}, {(Hin ? "hin" : "heim")}, Spur {Weg.Spur}) {Gefahren - Tor:0.0} m am Tor{(Steht ? ", wartet" : "")}, versperrt {string.Join(", ", Spur.Vorfahrt!.Plaetze(Hin).Select(p => Hin ? $"{p.Von - Weg.Bei:0} bis {p.Bis - Weg.Bei:0}" : $"{Weg.Bei - p.Bis:0} bis {Weg.Bei - p.Von:0}"))}";
        public Vector2 Ort(float g) => Karrenblende.Verlaengert(Weg.Weg, Meter(g), Weg.Laenge);
        public (Rechteck Kasten, Rechteck Zug) Huelle => Marktparkraum.Huellen(Lauf, Typ);
        /// <summary>Auf der Torburg oder im Bogen davor und dahinter?</summary>
        public bool ImTor => Spur.Durchfahrten(Hin).Any(d => Math.Abs(Gefahren - d.Bei) < 20f);
        public void Fahren(float bis, bool setzen = false)
        {
            if (setzen || !Lauf.Bereit) { var (zug, kurs) = Bahn(Meter(bis)); Lauf.Setzen(zug.X, zug.Y, kurs.X, kurs.Y); }
            else Karrenblende.Ziehen(Lauf, Bahn, Meter(Gefahren), Meter(bis), Math.Max(0.1f, (bis - Gefahren) * 2.5f));
            Gefahren = bis;
        }
    }

    sealed record Begegnung(float Eng = 9f, string Wo = "", float Rollend = 9f, string RollendWo = "", bool Fertig = false, float Laengstes = 0f, float Stillstand = 0f, float Frontal = 9f, string FrontalWo = "");

    /// <summary>
    /// Kleinster Abstand zweier Wagen (negativ: so tief ineinander), wenn einer am Tor wartet oder beide im Tor sind; davon getrennt der Abstand zweier Rollender auf der Straße davor oder
    /// dahinter (dort gilt keine Regel). Mit <paramref name="sicht"/> sieht die Kamera nur so weit um das Tor: Außerhalb gilt der Kern, wie in <c>Stadtansicht.KarrenBewegen</c>.
    /// </summary>
    static Begegnung Begegnen(List<Wagen> wagen, float hinter, float dt, float tempo, bool regel = true, float sicht = float.MaxValue, float? laden = null, float dauer = 1200f)
    {
        var (vorfahrt, e, t) = (new Torvorfahrt<Wagen>(MeterJeMinute), new Begegnung(), 0f);
        var tor = wagen[0].Ort(wagen[0].Tor);
        bool AmZiel(Wagen w) => w.Gefahren >= Math.Min(w.Tor + hinter, w.Weg.Laenge - 2f);
        bool ImBild(Wagen w, float g) => Vector2.Distance(w.Ort(g), tor) < sicht;
        // Das Spiel wird geladen, wenn sie schon dicht beieinander am Tor sind
        if (laden is { } bei) for (var i = 0; i < wagen.Count; i++) wagen[i].Kern = wagen[i].Tor + bei - 3f * i;
        var (neu, still, stillstand) = (true, 0f, 0f);
        for (; t < dauer / tempo && wagen.Any(w => !AmZiel(w)); t += dt, neu = false)
        {
            vorfahrt.Beginnt();
            foreach (var w in wagen)
            {
                if (AmZiel(w) || t * tempo < w.Start) { w.Gesehen = false; continue; } // am Ziel, blendet aus; oder noch nicht losgefahren
                var schritt = w.Tempo * tempo * dt;
                if (!neu || laden is null) w.Kern += schritt;
                var setzen = neu && laden is not null || !ImBild(w, w.Gefahren) && !ImBild(w, w.Kern);
                var ziel = setzen ? w.Kern : w.Gefahren + schritt;
                var grenze = regel ? vorfahrt.Grenze(w, w.Spur, w.Hin, w.Gefahren, ziel, w.Da || setzen, setzen, dt) : float.MaxValue;
                ziel = setzen ? Math.Min(ziel, grenze) : Math.Max(w.Gefahren, Math.Min(ziel, grenze));
                w.Steht = ziel - w.Gefahren < schritt * 0.1f;
                if (w.Steht) w.Gewartet += dt * tempo;
                w.Da |= ziel > w.Gefahren;
                w.Fahren(ziel, setzen);
                w.Gesehen = w.Da && ImBild(w, w.Gefahren);
            }
            still = wagen.Any(w => !AmZiel(w) && !w.Steht || t * tempo < w.Start) ? 0f : still + dt; // warten alle aufeinander?
            stillstand = Math.Max(stillstand, still);
            for (var i = 0; i < wagen.Count; i++)
                for (var j = 0; j < i; j++)
                {
                    var (a, b) = (wagen[i], wagen[j]);
                    if (!a.Gesehen || !b.Gesehen || Math.Abs(a.Lauf.ZugX - b.Lauf.ZugX) + Math.Abs(a.Lauf.ZugZ - b.Lauf.ZugZ) > 32) continue;
                    var streng = a.Steht || b.Steht || a.ImTor && b.ImTor;
                    var (h, k) = (a.Huelle, b.Huelle);
                    var d = Torspur.Abstand(h, [k.Kasten, k.Zug], streng ? e.Eng : e.Rollend);
                    if (streng && d < e.Eng) e = e with { Eng = d, Wo = $"{a} und {b}, Sekunde {t * tempo:0}" };
                    if (a.Lauf.KursX * b.Lauf.KursX + a.Lauf.KursZ * b.Lauf.KursZ < -0.3 && Math.Max(Math.Abs(a.Gefahren - a.Tor), Math.Abs(b.Gefahren - b.Tor)) < 30f
                        && Torspur.Abstand(h, [k.Kasten, k.Zug], e.Frontal) is var frontal && frontal < e.Frontal)
                        e = e with { Frontal = frontal, FrontalWo = $"{a} und {b}, Sekunde {t * tempo:0}" };
                    if (!streng && d < e.Rollend) e = e with { Rollend = d, RollendWo = $"{a} und {b}, Sekunde {t * tempo:0}" };
                }
        }
        return e with { Fertig = wagen.All(AmZiel), Laengstes = wagen.Max(w => w.Gewartet), Stillstand = stillstand };
    }

    // So weit vor dem Tor beginnt auf dieser Fahrt das versperrte Stück; davor muss losfahren, wer zum Tor kommt
    static float Davor(Torspur spur, Torweg w, bool hin) => spur.Vorfahrt!.Plaetze(hin).Where(p => p.Von < w.Bei && p.Bis > w.Bei).Select(p => hin ? w.Bei - p.Von : p.Bis - w.Bei).DefaultIfEmpty(0f).Max();

    static List<Wagen> Aufstellen(Torweg w, Dictionary<string, Torspur> spuren, int[] hin, int[] heim, float weit = 80f, float dicht = 12f)
    {
        var liste = new List<Wagen>();
        foreach (var (arten, h) in new[] { (hin, true), (heim, false) })
        {
            var (bei, stelle) = (h ? w.Bei : w.Laenge - w.Bei, float.MaxValue);
            for (var i = 0; i < arten.Length; i++)
            {
                // Wo einer auch im Spiel stehen könnte; ist der Weg zu kurz, wartet er noch verborgen an dessen Anfang
                var spur = spuren[Karrenblende.Typen[arten[i]]];
                stelle = spur.Halt(h, bei, Math.Min(stelle - dicht, bei - Math.Max(weit, Davor(spur, w, h) + 15f)));
                liste.Add(new($"Wagen {i + 1}", spur.Typ, spur, w, h, bei - stelle));
            }
        }
        return liste;
    }

    // Alle Wege durch jedes Tor. Erst alle Spuren, dann die Fahrten: So kennt jeder Weg die anderen, wie im Spiel nach dem Laden
    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, List<(Torburg Tor, List<(Torweg Weg, Dictionary<string, Torspur> Spuren)> Wege)>> _torwege = new();
    static List<(Torburg Tor, List<(Torweg Weg, Dictionary<string, Torspur> Spuren)> Wege)> Torwege(string karte) => _torwege.GetOrAdd(karte, k =>
    {
        var merker = new Torspur.Merker();
        return Stadt(k).ConvertAll(x => (x.Tor, x.Wege.Select(w => (w, Spuren(k, w, merker))).Where(w => w.Item2["Handkarren"].DurchTor).ToList()));
    });

    // Je Tor der Weg mit dem meisten Platz davor und dahinter, einer in der Wegmitte und einer auf der rechten Spur
    static IEnumerable<(Torburg Tor, Torweg Weg, Dictionary<string, Torspur> Spuren)> Beispiele(string karte)
    {
        foreach (var (t, wege) in Torwege(karte))
            foreach (var spur in new[] { 0f, 0.9f })
                if (wege.Where(x => x.Weg.Spur == spur).OrderByDescending(x => Math.Min(120, Math.Min(x.Weg.Bei, x.Weg.Laenge - x.Weg.Bei))).Take(1).ToList() is [var w])
                    yield return (t, w.Weg, w.Spuren);
    }

    static void Gegenverkehr(string karte)
    {
        var fehler = new List<string>();
        foreach (var (t, w, spuren) in Beispiele(karte))
        {
            foreach (var (name, hin, heim) in new[]
            {
                ("zwei Große", new[] { 2 }, new[] { 2 }), ("Hand und Pferd", [0], [1]), ("Pferd und Großer", [1], [2]), ("Kolonnen", [1, 0, 2], [2, 0]),
            })
                foreach (var (dt, tempo) in new[] { (1 / 15f, 1f), (1 / 30f, 4f), (1 / 15f, 16f) })
                {
                    if (tempo != 4f && name is "Hand und Pferd" or "Pferd und Großer") continue;
                    var e = Begegnen(Aufstellen(w, spuren, hin, heim), 85, dt, tempo);
                    Console.WriteLine($"TORGEGENVERKEHR {karte} | {t.Name} | Spur {w.Spur} | {name} | Tempo {tempo} | Abstand {e.Eng:0.00} m | längstes Warten {e.Laengstes:0} s | versperrt {spuren["Handkarren"].Vorfahrt!.Plaetze(true).Max(p => p.Bis - p.Von):0} m | {e.Wo} | rollend {e.Rollend:0.00} {e.RollendWo}");
                    if (!e.Fertig) fehler.Add($"{t.Name} Spur {w.Spur} {name} Tempo {tempo}: nicht alle kommen durch");
                    if (e.Stillstand > 2f) fehler.Add($"{t.Name} Spur {w.Spur} {name} Tempo {tempo}: {e.Stillstand:0} s lang warten alle aufeinander");
                    if (e.Eng <= 0f) fehler.Add($"{t.Name} Spur {w.Spur} {name} Tempo {tempo}: {e.Eng:0.00} m, {e.Wo}");
                }
            var g = spuren["Großer Pferdekarren"];
            var ohne = Begegnen([new("A", g.Typ, g, w, true, 60), new("B", g.Typ, g, w, false, 60)], 85, 1 / 30f, 4f, regel: false); // gleich weit weg: Sie treffen sich im Tor
            Pruefe.Wahr(ohne.Eng < -1f, $"Gegenprobe {t.Name} Spur {w.Spur}: Ohne die Regel führen sie durcheinander ({ohne.Eng:0.00} m)");
        }
        Pruefe.Gleich("", string.Join("; ", fehler));
    }

    static void Verschiedene(string karte)
    {
        var fehler = new List<string>();
        var staedte = Torwege(karte).ConvertAll(x => (x.Tor, Wege: x.Wege.ConvertAll(w => (w.Weg, Spur: w.Spuren["Großer Pferdekarren"], w.Spuren))));
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        var linien = staedte.SelectMany(x => x.Wege).Count(w => w.Spur.Vorfahrt is not null);
        Console.WriteLine($"TORWARTELINIEN {karte}: {linien} Wege, zusammen {uhr.Elapsed.TotalMilliseconds:0} ms");
        var (paare, rollend, tief, wo, laengstes) = (0, 0, 0f, "", 0f);
        foreach (var (t, wege) in staedte)
        {
            var (eng, engWo) = (9f, "");
            for (var i = 0; i < wege.Count; i++)
                for (var j = 0; j <= i; j++)
                    foreach (var hin in new[] { true, false })
                    {
                        var (a, b) = (wege[i], wege[j]);
                        // b fährt in Gegenrichtung durch das Tor und wartet; a ist zuerst dort
                        bool Feld((Torweg Weg, Torspur Spur, Dictionary<string, Torspur>) x, bool h) => x.Spur.Durchfahrten(h).MinBy(d => Math.Abs(d.Bei - (h ? x.Weg.Bei : x.Weg.Laenge - x.Weg.Bei))).Feldwaerts;
                        var hinB = Feld(b, true) != Feld(a, hin);
                        // Zwei Große; bei jedem zweiten Paar dazu ein kürzerer, der wartet oder zuerst fährt: Er wartet woanders als ein Großer
                        foreach (var kurz in (i + j) % 2 == 0 ? new[] { -1, (i + 3 * j) / 2 % 4 } : [-1])
                        {
                            var (x, y) = (kurz >= 2 ? a.Spuren[Karrenblende.Typen[kurz - 2]] : a.Spur, kurz is 0 or 1 ? b.Spuren[Karrenblende.Typen[kurz]] : b.Spur);
                            var e = Begegnen([new("A", x.Typ, x, a.Weg, hin, Davor(x, a.Weg, hin) + 5f), new("B", y.Typ, y, b.Weg, hinB, Davor(y, b.Weg, hinB) + 25f)], 90, 1 / 15f, 6f);
                            paare++;
                            laengstes = Math.Max(laengstes, e.Laengstes);
                            if (e.Eng < eng) (eng, engWo) = (e.Eng, e.Wo);
                            if (e.Eng <= 0f) fehler.Add($"{t.Name} {e.Eng:0.00} m: {e.Wo}");
                            if (!e.Fertig) fehler.Add($"{t.Name}: {a.Weg.Name} und {b.Weg.Name} kommen nicht durch");
                            if (e.Rollend <= 0f) rollend++;
                            if (e.Rollend < tief) (tief, wo) = (e.Rollend, e.RollendWo);
                        }
                    }
            Console.WriteLine($"TORPAARE {karte} | {t.Name} | {wege.Count} Wege | versperrt {(wege.Count == 0 ? 0 : wege.Max(w => w.Spur.Vorfahrt!.Plaetze(true).Max(p => p.Bis - p.Von))):0} m | kleinster Abstand zu einem Wartenden oder im Tor {eng:0.00} m | {engWo}");
        }
        Console.WriteLine($"TORPAARE {karte}: {paare} Paare, {fehler.Count} Fehler, längstes Warten {laengstes:0} s; auf der Straße außerhalb berühren sich zwei Rollende in {rollend} Paaren (bis {-tief:0.00} m, {wo})");
        Pruefe.Wahr(fehler.Count == 0, $"{fehler.Count} von {paare}: {string.Join("; ", fehler.Take(6))}");
    }

    // Drei bis fünf Karren, bunt gemischt, fahren irgendwann innerhalb von 90 Sekunden los, auf wirklichen Betriebswegen durch dasselbe Tor: Keine zwei stoßen dort frontal zusammen, auch
    // wenn einer länger wartet als die Geduld reicht
    static void Zufall(string karte)
    {
        var tore = Torwege(karte).ConvertAll(t => (t.Tor, Wege: t.Wege.Where(w => w.Weg.Name is not ("Bauort" or "Straße")).ToList())).Where(t => t.Wege.Count > 0).ToList();
        var fehler = new List<string>();
        foreach (var (tempo, faelle) in new[] { (1f, 160), (4f, 110) }) // genug, dass ohne die Regel „fährt gleich“ jede Karte Zusammenstöße zeigt
        {
            var (zufall, eng, laengstes) = (new Random(11), 9f, 0f);
            for (var n = 0; n < faelle; n++)
            {
                var (t, wege) = tore[zufall.Next(tore.Count)];
                var wagen = new List<Wagen>();
                for (var i = 0; i < 3 + n % 3; i++)
                {
                    var (w, spuren) = wege[zufall.Next(wege.Count)];
                    var typ = Karrenblende.Typen[zufall.Next(3)];
                    wagen.Add(new($"Wagen {i + 1}", typ, spuren[typ], w, zufall.Next(2) == 0, 150f) { Da = false, Start = zufall.Next(90) });
                }
                var e = Begegnen(wagen, 90, 0.1f, tempo, dauer: 4000f);
                (eng, laengstes) = (Math.Min(eng, e.Frontal), Math.Max(laengstes, e.Laengstes));
                if (e.Frontal <= 0f) fehler.Add($"{t.Name} Tempo {tempo} Fall {n}: {e.Frontal:0.00} m, {e.FrontalWo}");
                if (!e.Fertig) fehler.Add($"{t.Name} Tempo {tempo} Fall {n}: nicht alle kommen durch");
            }
            Console.WriteLine($"TORZUFALL {karte} Tempo {tempo}: {faelle} Fälle, kleinster Abstand Entgegenkommender am Tor {eng:0.00} m, längstes Warten {laengstes:0} s, {fehler.Count} Fehler");
        }
        Pruefe.Wahr(fehler.Count == 0, $"{fehler.Count} Fälle: {string.Join("; ", fehler.Take(5))}");
    }

    static void Schlange(string karte)
    {
        var fehler = new List<string>();
        foreach (var (t, w, spuren) in Beispiele(karte))
            foreach (var arten in new[] { new[] { 0, 0, 0 }, [1, 2, 0], [2, 2, 2] })
            {
                // Drei Wagen kommen dicht nacheinander, einer entgegen
                var e = Begegnen(Aufstellen(w, spuren, arten, [2], 80, 10), 60, 1 / 30f, 4f);
                Console.WriteLine($"TORSCHLANGE {karte} | {t.Name} | Spur {w.Spur} | {string.Join("", arten)} | {e.Eng:0.00} m | {e.Laengstes:0} s | {e.Wo}");
                if (e.Eng <= 0f || !e.Fertig) fehler.Add($"{t.Name} Spur {w.Spur}: {e.Eng:0.00} m, alle durch {e.Fertig}, {e.Wo}");
            }
        Pruefe.Gleich("", string.Join("; ", fehler));
    }

    static void Kamera(string karte)
    {
        var fehler = new List<string>();
        foreach (var (t, w, spuren) in Beispiele(karte))
            foreach (var arten in new[] { new[] { 2 }, [0, 1] })
                foreach (var (sicht, laden) in new (float, float?)[] { (25f, null), (35f, null), (50f, null), (25f, -10f), (float.MaxValue, -30f), (float.MaxValue, 5f) })
                {
                    var e = Begegnen(Aufstellen(w, spuren, [2], arten), 85, 1 / 30f, 4f, sicht: sicht, laden: laden);
                    Console.WriteLine($"TORKAMERA {karte} | {t.Name} | Spur {w.Spur} | {string.Join("", arten)} | Sicht {(sicht > 1000 ? "alles" : $"{sicht:0} m")}{(laden is { } m ? $", geladen {m:0} m am Tor" : "")} | {e.Eng:0.00} m | {e.Laengstes:0} s | {e.Wo}");
                    if (e.Eng <= 0f || !e.Fertig) fehler.Add($"{t.Name} Spur {w.Spur}, Sicht {sicht:0} m, geladen {laden}: {e.Eng:0.00} m, alle durch {e.Fertig}, {e.Wo}");
                }
        Pruefe.Gleich("", string.Join("; ", fehler));
    }

    // Bis an die Stellplätze am Alten Markt: Auf den letzten 40 m (Torspur.Marktnah), wo die Schlange steht und Karren ein- und ausparken, fährt jeder Wagen genau so, als gäbe es das Tor nicht.
    // Das Eigelsteintor liegt nur 77 m vor dem Ende des Weges, sein Bogen reicht bis dicht davor
    static void Markt()
    {
        var (fehler, geprueft) = (new List<string>(), 0);
        var sperren = MarktparkTests.Sperren.Select(x => x.Item2).ToList();
        foreach (var (t, wege) in Torwege("koeln"))
            foreach (var (w, spuren) in wege)
            {
                if (Marktparkplaetze.Strasse(w.Weg) is not { } zufahrt) continue;
                foreach (var typ in Karrenblende.Typen)
                {
                    var (an, spur, deichsel) = (new Marktanfahrt(zufahrt, w.Weg, w.Spur, typ), spuren[typ], (float)Wegbogen.Gespann(typ).Deichsel);
                    var (vorn, heim) = (w.Laenge - Marktparkplaetze.WartenVon(typ, an.Ecke) - deichsel, w.Laenge - Marktparkplaetze.HeimVon(zufahrt, typ) + deichsel);
                    foreach (var hin in new[] { true, false })
                    {
                        geprueft++;
                        (Vector2 Zug, Vector2 Kurs) Ohne(float m) => an.Zugpunkt(m, hin, deichsel);
                        (Vector2 Zug, Vector2 Kurs) Mit(float m) => spur.Zugpunkt(m, hin, Ohne);
                        var wer = $"{t.Name} {w.Name} Spur {w.Spur} {typ} {(hin ? "hin" : "heim")}";
                        var (a, b) = (Wegbogen.Gespann(typ), Wegbogen.Gespann(typ));
                        var (engA, engB, neben, nebenBei, schlechter) = (5f, 5f, 0f, 0f, "");
                        for (var i = 0; i <= 900; i++)
                        {
                            var m = hin ? vorn - 90f + i * 0.1f : heim - i * 0.1f;
                            foreach (var (l, bahn) in new (Gespannlauf, Func<float, (Vector2 Zug, Vector2 Kurs)>)[] { (a, Ohne), (b, Mit) })
                                if (i == 0) { var (zug, kurs) = bahn(m); l.Setzen(zug.X, zug.Y, kurs.X, kurs.Y); }
                                else Karrenblende.Ziehen(l, bahn, hin ? m - 0.1f : m + 0.1f, m, 0.25f);
                            var vorEnde = w.Laenge - m - (hin ? deichsel : -deichsel);
                            if (Vector2.Distance(Ohne(m).Zug, Mit(m).Zug) is var d && vorEnde < Torspur.Marktnah && d > neben) (neben, nebenBei) = (d, vorEnde);
                            var (ohne, mit) = (Torspur.Abstand(Marktparkraum.Huellen(a, typ), sperren, 5f), Torspur.Abstand(Marktparkraum.Huellen(b, typ), sperren, 5f));
                            (engA, engB) = (Math.Min(engA, ohne), Math.Min(engB, mit));
                            if (mit < Math.Min(ohne, 0.1f) - 0.01f && schlechter == "") schlechter = $"{vorEnde:0} m vor dem Ende {mit:0.00} statt {ohne:0.00} m";
                        }
                        Console.WriteLine($"TORMARKT {wer}: Abstand zu festen Dingen ohne Tor {engA:0.00} m, mit {engB:0.00} m; neben der Bahn bis {neben:0.000} m");
                        if (schlechter != "" || engB < Math.Min(engA, 0.1f) - 0.01f) fehler.Add($"{wer}: {schlechter}, {engB:0.00} statt {engA:0.00} m");
                        if (neben > 0.001f) fehler.Add($"{wer}: {neben:0.00} m neben der Bahn am Markt, {nebenBei:0} m vor dem Ende");
                        // Die Übergabe an die Parkbahn: Einfahrt und Ausfahrt schließen so gut an wie ohne Tor
                        if (!Marktparkplaetze.HatPlatz(typ)) continue;
                        foreach (var platz in zufahrt.Plaetze)
                        {
                            var bahn = hin ? Marktparkplaetze.Einfahrt(zufahrt, platz) : Marktparkplaetze.Ausfahrt(zufahrt, platz);
                            var (x, z, _, _) = bahn.Bei(hin ? 0 : bahn.Laenge);
                            float Luecke((Vector2 Zug, Vector2 Kurs) p) => Vector2.Distance(p.Zug, new((float)x, (float)z));
                            var bei = hin ? vorn : w.Laenge - zufahrt.HeimVor + deichsel;
                            if (Luecke(Mit(bei)) > Luecke(Ohne(bei)) + 0.001f) fehler.Add($"{wer}: Stellplatz {platz.Name}, {Luecke(Mit(bei)):0.00} m Sprung (ohne Tor {Luecke(Ohne(bei)):0.00})");
                        }
                    }
                }
            }
        Pruefe.Wahr(geprueft >= 12, $"{geprueft} Fahrten zum Alten Markt durch ein Tor");
        Pruefe.Gleich("", string.Join("; ", fehler));
    }

    // Zwei Stunden Dauerverkehr am Eigelsteintor: Acht Karren aller Arten pendeln, viele fahren am selben Hof kurz vor dem Tor los. Jeder kommt dran, auch der Große
    static void Dauerverkehr()
    {
        var wege = Torwege("koeln").Single(t => t.Tor.Name == "Eigelsteintor").Wege.Where(w => w.Weg.Name == "Bauernhof an der Mühle").ToList();
        var vorfahrt = new Torvorfahrt<Wagen>(MeterJeMinute);
        Wagen Neu(int i, bool hin)
        {
            var ((w, spuren), typ) = (wege[i % wege.Count], Karrenblende.Typen[i % 3]);
            return new($"Wagen {i}", typ, spuren[typ], w, hin, 9999f) { Gefahren = Karrenblende.HofHin(typ), Da = false };
        }
        var wagen = Enumerable.Range(0, 8).Select(i => Neu(i, i % 2 == 0)).ToArray();
        var (fahrten, laengstes) = (new int[8], new float[8]);
        const float dt = 0.25f;
        for (var t = 0f; t < 7200f; t += dt)
        {
            vorfahrt.Beginnt();
            for (var i = 0; i < wagen.Length; i++)
            {
                var w = wagen[i];
                if (t < i * 20) continue;
                var (schritt, start) = (w.Tempo * dt, w.Gefahren);
                var ziel = Math.Max(start, Math.Min(start + schritt, vorfahrt.Grenze(w, w.Spur, w.Hin, start, start + schritt, w.Da, false, dt)));
                if (ziel - start < schritt * 0.1f) w.Gewartet += dt;
                else w.Da = true;
                laengstes[i] = Math.Max(laengstes[i], w.Gewartet);
                w.Gefahren = ziel;
                if (ziel < w.Weg.Laenge - Karrenblende.HofHeim(w.Typ)) continue;
                fahrten[i]++;
                wagen[i] = Neu(i, !w.Hin);
            }
        }
        Console.WriteLine($"TORDAUER Eigelsteintor: Fahrten {string.Join(", ", fahrten)}; längstes Warten {string.Join(", ", laengstes.Select(x => $"{x:0}"))} s");
        Pruefe.Wahr(fahrten.Min() >= 4 && fahrten.Max() <= fahrten.Min() * 2.5f, $"jeder kommt dran: {string.Join(", ", fahrten)}");
        Pruefe.Wahr(laengstes.Max() < 1000f, $"längstes Warten {laengstes.Max():0} s");
    }

    // Die schnelle Regel am Tor gegen die der Marktplätze, und die gemeinsame Straße gegen einfaches Nachmessen: überall dieselbe Antwort
    static void Regel(string karte)
    {
        var wege = Torwege(karte).SelectMany(t => t.Wege).ToList();
        var (anders, geprueft, versperrt, strassen) = (new List<string>(), 0, 0, 0);
        var teiler = Math.Max(1, wege.Count * wege.Count / 250); // die Regel der Marktplätze braucht je Paar einige Millisekunden
        for (var i = 0; i < wege.Count; i++)
            for (var j = 0; j < wege.Count; j++)
            {
                if ((i * 31 + j) % teiler != 0) continue;
                var (a, b) = (wege[i].Spuren["Handkarren"], wege[j].Spuren["Pferdekarren"]);
                foreach (var (hinA, hinB) in new[] { (true, true), (true, false), (false, true) })
                {
                    foreach (var p in a.Vorfahrt!.Plaetze(hinA))
                        foreach (var q in b.Vorfahrt!.Plaetze(hinB))
                        {
                            float Ein(Torweg w, (float Von, float Bis, bool Mitte) s, bool hin) => hin ? s.Von : w.Laenge - s.Bis;
                            var (alt, neu, erster, zweiter) = (new Platzvorfahrt<object>(), new Torregel<object>(MeterJeMinute), new object(), new object());
                            alt.Beginnt();
                            neu.Beginnt();
                            var (drin, davor) = (Ein(wege[i].Weg, p, hinA) + 1f, Ein(wege[j].Weg, q, hinB) - Karrenblende.HofHeim(b.Typ) - 1f);
                            alt.Grenze(erster, a.Vorfahrt, hinA, drin, drin, true, 0.1f);
                            neu.Grenze(erster, a, a.Vorfahrt, hinA, drin, drin, true, 0.1f);
                            var (x, y) = (alt.Grenze(zweiter, b.Vorfahrt, hinB, davor, davor + 0.1f, true, 0.1f), neu.Grenze(zweiter, b, b.Vorfahrt, hinB, davor, davor + 0.1f, true, 0.1f));
                            geprueft++;
                            if (x < float.MaxValue) versperrt++;
                            if (x != y) anders.Add($"{wege[i].Weg.Name} und {wege[j].Weg.Name} ({hinA}, {hinB}): {x} und {y}");
                        }
                    foreach (var p in a.Durchfahrten(hinA))
                        foreach (var q in b.Durchfahrten(hinB))
                        {
                            if (p.Tor != q.Tor || p.Feldwaerts != q.Feldwaerts) continue;
                            float Bis(float vor) { var m = 0f; while (m < 240f && Vector2.Distance(a.Ort(p.Bei + vor * m, hinA), b.Ort(q.Bei + vor * m, hinB)) < 2f) m += 1f; return m; }
                            strassen++;
                            if ((Bis(-1f), Bis(1f)) is var soll && a.Gemeinsam(hinA, p.Bei, b, hinB, q.Bei, 2f, 240f) is var ist && Math.Abs(soll.Item1 - ist.Davor) + Math.Abs(soll.Item2 - ist.Dahinter) > 0f)
                                anders.Add($"{wege[i].Weg.Name} und {wege[j].Weg.Name}: gemeinsam {ist} statt {soll}");
                        }
                }
            }
        // Und im Verkehr: dieselben Wagen, Bild für Bild, bei beiden Regeln
        var zufall = new Random(7);
        var (r1, r2) = (new Platzvorfahrt<object>(), new Torregel<object>(MeterJeMinute));
        var wagen = Enumerable.Range(0, 16).Select(i => { var (w, s) = wege[zufall.Next(wege.Count)]; return (Ich: new object(), Weg: w, Spur: s[Karrenblende.Typen[i % 3]], Ort: (float)zufall.NextDouble() * w.Laenge, Hin: i % 2 == 0); }).ToArray();
        for (var bild = 0; bild < 6000; bild++)
        {
            r1.Beginnt();
            r2.Beginnt();
            for (var i = 0; i < wagen.Length; i++)
            {
                var w = wagen[i];
                if ((bild / 50 + i) % 17 == 0) continue; // meldet sich eine Weile nicht (verborgen, geparkt)
                var (x, y) = (r1.Grenze(w.Ich, w.Spur.Vorfahrt!, w.Hin, w.Ort, w.Ort + 0.4f, w.Ort > 0f, 0.2f), r2.Grenze(w.Ich, w.Spur, w.Spur.Vorfahrt!, w.Hin, w.Ort, w.Ort + 0.4f, w.Ort > 0f, 0.2f));
                if (x != y && anders.Count < 10) anders.Add($"Bild {bild}, Wagen {i}: {x} und {y}");
                wagen[i].Ort = Math.Max(w.Ort, Math.Min(w.Ort + 0.4f, x));
                if (wagen[i].Ort > w.Weg.Laenge) (wagen[i].Ort, wagen[i].Hin) = (0f, !w.Hin);
            }
        }
        Console.WriteLine($"TORREGEL {karte}: {geprueft} Paare verglichen, {versperrt} im Weg, {strassen} gemeinsame Straßen, {anders.Count} anders");
        Pruefe.Wahr(versperrt > 0 && versperrt < geprueft, "Gegenprobe: beides kommt vor");
        Pruefe.Gleich("", string.Join("; ", anders.Take(6)));
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Torspur: Am Alten Markt fährt jeder Karren vor den Stellplätzen wie ohne Stadttor, ein und aus ohne Sprung und nicht näher an Häusern und Bauplätzen", Markt);
        yield return ("Torspur: Bei Dauerverkehr am Eigelsteintor kommt jeder Karren dran, auch der Große, der am Hof noch auf eine Lücke wartet", Dauerverkehr);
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
        foreach (var t in GebuchtAlle()) yield return t;
        foreach (var karte in Karten)
        {
            yield return ($"Torspur: In {karte} fährt jede Karrenart durch jedes Stadttor, ohne die Torburg zu berühren, in beiden Richtungen und ohne Sprung, Knick oder Drehen auf der Stelle", () => Durchfahren(karte));
            yield return ($"Torspur: In {karte} wartet Gegenverkehr vor dem Stadttor, bis es frei ist; keiner fährt durch einen anderen, alle kommen durch (Tempo 1, 4 und 16)", () => Gegenverkehr(karte));
            yield return ($"Torspur: In {karte} trifft keiner einen Wartenden, auch wenn beide auf verschiedenen Wegen kommen und vor dem Tor abbiegen", () => Verschiedene(karte));
            yield return ($"Torspur: In {karte} stehen Wagen verschiedener Häuser vor dem Stadttor hintereinander, auch auf der Hinfahrt zum Markt", () => Schlange(karte));
            yield return ($"Torspur: In {karte} begegnet sich auch dann keiner im Stadttor, wenn die Kamera nur das Tor sieht oder das Spiel gerade geladen ist", () => Kamera(karte));
            yield return ($"Torspur: In {karte} antwortet die schnelle Vorfahrt am Stadttor genau wie die der Marktplätze", () => Regel(karte));
            yield return ($"Torspur: In {karte} stoßen drei bis fünf Karren, die zufällig eintreffen, am Stadttor nie frontal zusammen, und alle kommen durch", () => Zufall(karte));
        }
    }

    static bool Durch(Vector2[] weg, Torburg t) => weg.Zip(weg.Skip(1)).Any(p => Strecke(t.Mitte, p.First, p.Second) < 1);

    static float Strecke(Vector2 p, Vector2 a, Vector2 b)
    {
        var d = b - a;
        return Vector2.Distance(p, a + d * (d.LengthSquared() < 1e-8f ? 0f : Math.Clamp(Vector2.Dot(p - a, d) / d.LengthSquared(), 0f, 1f)));
    }
}
