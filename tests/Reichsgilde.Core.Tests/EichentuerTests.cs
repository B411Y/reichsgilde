using System.Text.Json;
using Reichsgilde;

/// <summary>
/// Die Verstärkte Eichentür (game/scripts/Eichentuer.cs): Größenwahl, Streckung, Blickrichtung und genau eine Tür beim Schmied.
/// Die Maße liest der Test aus den echten .glb-Dateien (Knoten haben dort keine eigene Lage, die Hülle steht in den Akzessoren).
/// </summary>
static class EichentuerTests
{
    static string Modelle() => Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(Datenpfad.Wirtschaft()))!, "assets", "modelle");

    sealed class Glb
    {
        public JsonElement Wurzel;
        readonly byte[] _daten;
        public Glb(string pfad)
        {
            _daten = File.ReadAllBytes(pfad);
            Wurzel = JsonDocument.Parse(new ReadOnlyMemory<byte>(_daten, 20, BitConverter.ToInt32(_daten, 12))).RootElement;
        }
        public JsonElement Knoten => Wurzel.GetProperty("nodes");
        public int Index(string name) { var i = 0; foreach (var n in Knoten.EnumerateArray()) { if (n.TryGetProperty("name", out var s) && s.GetString() == name) return i; i++; } return -1; }
        public IEnumerable<string> Namen => Knoten.EnumerateArray().Where(n => n.TryGetProperty("name", out _)).Select(n => n.GetProperty("name").GetString()!);

        /// <summary>Alle Dreiecke eines Knotens (je drei Ecken), dazu der Name des Stoffs; das BIN-Stück beginnt nach dem JSON-Stück.</summary>
        public IEnumerable<(string Stoff, (float X, float Y, float Z)[] Ecken)> Dreiecke(string name)
        {
            var bin = 28 + BitConverter.ToInt32(_daten, 12);
            (int Ab, int Schritt, int Anzahl, int Art) Feld(int nummer, int breite)
            {
                var a = Wurzel.GetProperty("accessors")[nummer];
                var v = Wurzel.GetProperty("bufferViews")[a.GetProperty("bufferView").GetInt32()];
                int Zahl(JsonElement e, string n, int sonst) => e.TryGetProperty(n, out var w) ? w.GetInt32() : sonst;
                var art = a.GetProperty("componentType").GetInt32();
                return (bin + Zahl(v, "byteOffset", 0) + Zahl(a, "byteOffset", 0), Zahl(v, "byteStride", breite * (art == 5123 ? 2 : 4)), a.GetProperty("count").GetInt32(), art);
            }
            foreach (var prim in Wurzel.GetProperty("meshes")[Knoten[Index(name)].GetProperty("mesh").GetInt32()].GetProperty("primitives").EnumerateArray())
            {
                var p = Feld(prim.GetProperty("attributes").GetProperty("POSITION").GetInt32(), 3);
                var i = Feld(prim.GetProperty("indices").GetInt32(), 1);
                var stoff = Wurzel.GetProperty("materials")[prim.GetProperty("material").GetInt32()].GetProperty("name").GetString()!;
                int Ecke(int n) => i.Art == 5123 ? BitConverter.ToUInt16(_daten, i.Ab + n * i.Schritt) : BitConverter.ToInt32(_daten, i.Ab + n * i.Schritt);
                (float, float, float) Punkt(int n) { var o = p.Ab + Ecke(n) * p.Schritt; return (BitConverter.ToSingle(_daten, o), BitConverter.ToSingle(_daten, o + 4), BitConverter.ToSingle(_daten, o + 8)); }
                for (var n = 0; n + 2 < i.Anzahl; n += 3) yield return (stoff, new[] { Punkt(n), Punkt(n + 1), Punkt(n + 2) });
            }
        }

        /// <summary>Kleinstes und größtes U je Stoff eines Knotens (Textur: Eiche links von 0,5, Eisen rechts davon).</summary>
        public IEnumerable<(string Stoff, float Min, float Max)> U(string name)
        {
            var bin = 28 + BitConverter.ToInt32(_daten, 12);
            int Zahl(JsonElement e, string n, int sonst) => e.TryGetProperty(n, out var w) ? w.GetInt32() : sonst;
            foreach (var prim in Wurzel.GetProperty("meshes")[Knoten[Index(name)].GetProperty("mesh").GetInt32()].GetProperty("primitives").EnumerateArray())
            {
                var a = Wurzel.GetProperty("accessors")[prim.GetProperty("attributes").GetProperty("TEXCOORD_0").GetInt32()];
                Pruefe.Gleich(5126, a.GetProperty("componentType").GetInt32(), $"{name}: UV als Kommazahl");
                var v = Wurzel.GetProperty("bufferViews")[a.GetProperty("bufferView").GetInt32()];
                var (ab, schritt) = (bin + Zahl(v, "byteOffset", 0) + Zahl(a, "byteOffset", 0), Zahl(v, "byteStride", 8));
                var u = Enumerable.Range(0, a.GetProperty("count").GetInt32()).Select(n => BitConverter.ToSingle(_daten, ab + n * schritt)).ToList();
                yield return (Wurzel.GetProperty("materials")[prim.GetProperty("material").GetInt32()].GetProperty("name").GetString()!, u.Min(), u.Max());
            }
        }

        /// <summary>Hülle (min, max) aller Netze im Teilbaum; Y ist oben, Knoten ohne Lage (sonst schlägt der Test an).</summary>
        public (float[] Min, float[] Max) Huelle(string name, string? nurMaterial = null, bool nurSelbst = false)
        {
            var wurzelIndex = Index(name);
            Pruefe.Wahr(wurzelIndex >= 0, $"Knoten {name} fehlt");
            var min = new[] { float.MaxValue, float.MaxValue, float.MaxValue };
            var max = new[] { float.MinValue, float.MinValue, float.MinValue };
            var stapel = new Stack<int>(); stapel.Push(wurzelIndex);
            while (stapel.Count > 0)
            {
                var knoten = Knoten[stapel.Pop()];
                foreach (var lage in new[] { "translation", "rotation", "scale", "matrix" })
                    Pruefe.Wahr(!knoten.TryGetProperty(lage, out _), $"{name}: Knoten mit eigener Lage ({lage}) – die Messung rechnet ohne");
                if (!nurSelbst && knoten.TryGetProperty("children", out var kinder)) foreach (var k in kinder.EnumerateArray()) stapel.Push(k.GetInt32());
                if (!knoten.TryGetProperty("mesh", out var netz)) continue;
                foreach (var prim in Wurzel.GetProperty("meshes")[netz.GetInt32()].GetProperty("primitives").EnumerateArray())
                {
                    if (nurMaterial is not null && Wurzel.GetProperty("materials")[prim.GetProperty("material").GetInt32()].GetProperty("name").GetString() != nurMaterial) continue;
                    var a = Wurzel.GetProperty("accessors")[prim.GetProperty("attributes").GetProperty("POSITION").GetInt32()];
                    for (var r = 0; r < 3; r++)
                    {
                        min[r] = Math.Min(min[r], a.GetProperty("min")[r].GetSingle());
                        max[r] = Math.Max(max[r], a.GetProperty("max")[r].GetSingle());
                    }
                }
            }
            return (min, max);
        }
    }

    /// <summary>Die Gewerke mit ihrem Innenraum-Modell, der erwarteten Größe und ob die Tür in der vorderen Wand steht (Drehung 180°).</summary>
    static readonly (string Beruf, string Datei, Eichentuer.Groesse Groesse, bool Vorn)[] Gewerke =
    {
        ("Alchimist", "innen/alchimist_innen", Eichentuer.Groesse.Klein, true),
        ("Parfümeur", "innen/parfumeur_innen", Eichentuer.Groesse.Klein, true),
        ("Steinmetz", "innen/steinmetz_innen", Eichentuer.Groesse.Klein, true),
        ("Tischler", "innen/tischler_innen", Eichentuer.Groesse.Klein, true),
        ("Schmied (alter Raum)", "innen/schmied_innen", Eichentuer.Groesse.Klein, false),
        ("Dieb", "innen/dieb_innen", Eichentuer.Groesse.Klein, true),
        ("Wirt", "innen/wirt_innen", Eichentuer.Groesse.Klein, true),
        ("Gardist", "innen/gardist_innen", Eichentuer.Groesse.Gross, true),
        ("Geldleiher", "innen/geldleiher_innen", Eichentuer.Groesse.Gross, true),
        ("Prediger", "innen/prediger_innen", Eichentuer.Groesse.Portal, true),
    };

    static readonly string[] SchmiedNeubauten = { "gebaeude/neubau/schmied_s1_flach", "gebaeude/neubau/schmied_s2", "gebaeude/neubau/schmied_s3" };

    /// <summary>Der Raum, in dessen Wand die Tür steht: der Elternknoten „Raum_…“ (Mitte aus seiner Hülle).</summary>
    static string RaumDerTuer(Glb g, string tuer)
    {
        var i = g.Index(tuer);
        for (var k = 0; k < g.Knoten.GetArrayLength(); k++)
            if (g.Knoten[k].TryGetProperty("children", out var kinder) && kinder.EnumerateArray().Any(c => c.GetInt32() == i)) return g.Knoten[k].GetProperty("name").GetString()!;
        throw new InvalidOperationException(tuer + " ohne Elternknoten");
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Eichentür: die Maße der Größen stimmen mit den Knoten der Datei", () =>
        {
            var g = new Glb(Path.Combine(Modelle(), Eichentuer.Datei + ".glb"));
            foreach (var gr in Enum.GetValues<Eichentuer.Groesse>())
            {
                var (mn, mx) = g.Huelle(Eichentuer.Nah(gr));
                var (b, h) = Eichentuer.Masse(gr);
                Pruefe.Wahr(Math.Abs(mx[0] - mn[0] - b) < 0.006f, $"{gr}: Breite {mx[0] - mn[0]:0.000} statt {b}");
                Pruefe.Wahr(Math.Abs(mx[1] - mn[1] - h) < 0.006f, $"{gr}: Höhe {mx[1] - mn[1]:0.000} statt {h}");
                Pruefe.Wahr(Math.Abs(mx[2] - mn[2] - Eichentuer.Tiefe) < 0.006f, $"{gr}: Tiefe {mx[2] - mn[2]:0.000}");
                Pruefe.Wahr(Math.Abs(mn[1]) < 0.002f && Math.Abs((mn[0] + mx[0]) / 2) < 0.002f, $"{gr}: Ursprung unten in der Mitte");
                Pruefe.Wahr(g.Index(Eichentuer.Fern(gr)) >= 0, $"{gr}: Fernfassung fehlt");
            }
        }),
        ("Eichentür: alle zehn Gewerke bekommen eine Größe, die Streckung bleibt in den Grenzen", () =>
        {
            foreach (var (beruf, datei, erwartet, _) in Gewerke)
            {
                var g = new Glb(Path.Combine(Modelle(), datei + ".glb"));
                var (mn, mx) = g.Huelle("Holztuer");
                var wahl = Eichentuer.Waehlen(mx[0] - mn[0], mx[1] - mn[1], zarge: false);
                Pruefe.Wahr(wahl is not null, $"{beruf}: keine Größe für {mx[0] - mn[0]:0.00} × {mx[1] - mn[1]:0.00}");
                Pruefe.Gleich(erwartet, wahl!.Value.Groesse, $"{beruf}: Größe");
                foreach (var s in new[] { wahl.Value.SkalaBreite, wahl.Value.SkalaHoehe })
                    Pruefe.Wahr(s >= Eichentuer.MinSkala && s <= Eichentuer.MaxSkala, $"{beruf}: Streckung {s:0.000} außerhalb {Eichentuer.MinSkala}–{Eichentuer.MaxSkala}");
                Pruefe.Wahr(g.Index("Einrichtung_Eisentuer") >= 0, $"{beruf}: Knoten Einrichtung_Eisentuer fehlt");
            }
        }),
        ("Eichentür: die Streckung ist bei jedem Gewerk höchstens 8 %", () =>
        {
            foreach (var (beruf, datei, _, _) in Gewerke)
            {
                var (mn, mx) = new Glb(Path.Combine(Modelle(), datei + ".glb")).Huelle("Holztuer");
                var wahl = Eichentuer.Waehlen(mx[0] - mn[0], mx[1] - mn[1], zarge: false)!.Value;
                Pruefe.Wahr(wahl.Abweichung <= 0.08f, $"{beruf}: Abweichung {wahl.Abweichung:0.000}");
            }
        }),
        ("Eichentür: Größe Schmied nur im Türstock, Klein bis Portal nie dort", () =>
        {
            Pruefe.Wahr(Eichentuer.Waehlen(0.966f, 2.15f, zarge: true)?.Groesse == Eichentuer.Groesse.Schmied, "Blatt des Schmieds");
            Pruefe.Wahr(Eichentuer.Waehlen(0.966f, 2.15f, zarge: false)?.Groesse == Eichentuer.Groesse.Klein, "ohne Zarge passt Klein");
            Pruefe.Wahr(Eichentuer.Waehlen(0.5f, 2.0f, zarge: false) is null, "zu schmal: keine Wahl statt starker Verzerrung");
            Pruefe.Wahr(Eichentuer.Waehlen(2.4f, 3.0f, zarge: false) is null, "zu groß: keine Wahl");
            Pruefe.Wahr(Eichentuer.Waehlen(1.5f, 2.0f, zarge: true) is null, "Blatt zu breit für Größe Schmied");
        }),
        ("Eichentür: Schmied Stufe 1 bis 3 – das Blatt in der Zarge passt zur Größe Schmied", () =>
        {
            foreach (var datei in SchmiedNeubauten)
            {
                var g = new Glb(Path.Combine(Modelle(), datei + ".glb"));
                var (mn, mx) = g.Huelle("Holztuer", "Schmied_Torholz");
                var (zmn, zmx) = g.Huelle("Holztuer", "Schmied_Honig");
                Pruefe.Wahr(zmx[0] - zmn[0] > mx[0] - mn[0] + 0.1f && zmx[2] - zmn[2] > 0.25f, $"{datei}: Zarge ist breiter als das Blatt und tief");
                var wahl = Eichentuer.Waehlen(mx[0] - mn[0], mx[1] - mn[1], zarge: true);
                Pruefe.Wahr(wahl is not null, $"{datei}: keine Größe fürs Blatt {mx[0] - mn[0]:0.000} × {mx[1] - mn[1]:0.000}");
                Pruefe.Gleich(Eichentuer.Groesse.Schmied, wahl!.Value.Groesse, datei);
                Pruefe.Wahr(wahl.Value.Abweichung < 0.02f, $"{datei}: Abweichung {wahl.Value.Abweichung:0.000}");
                Pruefe.Wahr(Eichentuer.IstBlatt("Schmied_Torholz") && Eichentuer.IstBlatt("Eisen") && !Eichentuer.IstBlatt("Schmied_Honig"), "Blatt und Zarge getrennt");
            }
        }),
        ("Eichentür: Schmied – Fugen und Nägel des alten Blatts gehen mit der Holztür, sonst bleibt nichts in der Öffnung", () =>
        {
            foreach (var datei in SchmiedNeubauten)
            {
                var g = new Glb(Path.Combine(Modelle(), datei + ".glb"));
                var (mn, mx) = g.Huelle("Holztuer", "Schmied_Torholz");
                bool Am((float, float, float) p) => Eichentuer.AmBlatt(p, (mn[0], mn[1], mn[2]), (mx[0], mx[1], mx[2]));
                var alle = g.Dreiecke("Nahdetails").ToList();
                var weg = alle.Where(d => d.Ecken.All(Am)).ToList();
                Pruefe.Gleich(144, weg.Count(d => d.Stoff == "Eisen"), $"{datei}: zehn Fugen und zwei Schlossplatten");
                Pruefe.Gleich(216, weg.Count(d => d.Stoff == "Messing"), $"{datei}: Nägel");
                Pruefe.Gleich(weg.Count, alle.Count(d => d.Ecken.Any(Am)), $"{datei}: keine Fläche nur zum Teil am Blatt");
                foreach (var stoff in weg.Select(d => d.Stoff).Distinct())
                    Pruefe.Wahr(alle.Count(d => d.Stoff == stoff) > weg.Count(d => d.Stoff == stoff), $"{datei}: das Sammelteil behält {stoff}");
            }
        }),
        ("Eichentür: die Schauseite zeigt in den Raum (Drehung 180° nur bei Türen in der vorderen Wand)", () =>
        {
            foreach (var (beruf, datei, _, vorn) in Gewerke.Select(x => (x.Beruf, x.Datei, x.Groesse, x.Vorn)).Concat(SchmiedNeubauten.Select(d => (d, d, Eichentuer.Groesse.Schmied, false))))
            {
                var g = new Glb(Path.Combine(Modelle(), datei + ".glb"));
                var (tmn, tmx) = g.Huelle("Holztuer");
                var (rmn, rmx) = g.Huelle(RaumDerTuer(g, "Holztuer"), nurSelbst: true);
                var drehung = Eichentuer.Drehung((tmn[2] + tmx[2]) / 2, (rmn[2] + rmx[2]) / 2);
                Pruefe.Gleich(vorn, Eichentuer.Dreht((tmn[2] + tmx[2]) / 2, (rmn[2] + rmx[2]) / 2), $"{beruf}: Wand");
                Pruefe.Wahr(Math.Abs(drehung - (vorn ? MathF.PI : 0f)) < 1e-5f, $"{beruf}: Drehung {drehung}");
            }
            Pruefe.Wahr(!Eichentuer.Dreht(-1.95f, 1.45f) && Eichentuer.Dreht(3.5f, 0f), "Regel");
        }),
        ("Eichentür: Schmied – in jeder Stufe vor und nach dem Kauf steht genau eine Tür", () =>
        {
            // Stufe 1: nur die Holztür im Modell, der Lader legt den Knoten Einrichtung_Eisentuer an; Stufe 2, Stufe 3 und der alte Raum: beide Knoten
            var stufen = new[] { ("Stufe 1", "gebaeude/neubau/schmied_s1_flach", true), ("Stufe 2", "gebaeude/neubau/schmied_s2", false), ("Stufe 3", "gebaeude/neubau/schmied_s3", false), ("alter Raum", "innen/schmied_innen", false) };
            foreach (var (name, datei, ergaenzen) in stufen)
            {
                var namen = new Glb(Path.Combine(Modelle(), datei + ".glb")).Namen.ToList();
                Pruefe.Gleich(ergaenzen, Eichentuer.BrauchtEisentuerKnoten(namen), $"{name}: Knoten ergänzen");
                var hatEisentuer = namen.Contains("Einrichtung_Eisentuer") || Eichentuer.BrauchtEisentuerKnoten(namen); // nach dem Anlegen im Lader
                foreach (var gekauft in new[] { false, true })
                {
                    var (holz, eisen) = Eichentuer.Sicht(gekauft, hatEisentuer);
                    Pruefe.Gleich(1, (holz ? 1 : 0) + (eisen ? 1 : 0), $"{name} {(gekauft ? "nach" : "vor")} dem Kauf: Türen");
                    Pruefe.Gleich(gekauft, eisen, $"{name}: Eisentür steht genau nach dem Kauf");
                }
            }
            // Ohne Ersatzknoten (Fehlerfall von früher) bleibt die Holztür stehen: nie eine Wand ohne Tür
            Pruefe.Wahr(Eichentuer.Sicht(true, false) == (true, false), "ohne Eisentür-Knoten bleibt die Holztür");
            Pruefe.Wahr(Schmiedmodell.ErsetztDurch("Holztuer") == "Eisentuer", "Kennung der Einrichtung bleibt Eisentuer");
        }),
        ("Bogentor: Datei mit Nah- und Fernfassung, Maße, Ursprung unten in der Mitte, Fernfassung klein", () =>
        {
            var g = new Glb(Path.Combine(Modelle(), Eichentuer.TorDatei + ".glb"));
            var (mn, mx) = g.Huelle(Eichentuer.TorNah);
            Pruefe.Wahr(Math.Abs(mx[0] - mn[0] - Eichentuer.TorBreite) < 0.006f, $"Breite {mx[0] - mn[0]:0.000}");
            Pruefe.Wahr(Math.Abs(mx[1] - mn[1] - Eichentuer.TorHoehe) < 0.006f, $"Höhe {mx[1] - mn[1]:0.000}");
            Pruefe.Wahr(Math.Abs(mn[1]) < 0.002f && Math.Abs((mn[0] + mx[0]) / 2) < 0.002f, "Ursprung unten in der Mitte");
            Pruefe.Wahr(mx[2] - mn[2] < 0.25f, $"Tiefe {mx[2] - mn[2]:0.000}");
            var meshes = g.Wurzel.GetProperty("meshes");
            int Dreiecke(string n) => meshes[g.Knoten[g.Index(n)].GetProperty("mesh").GetInt32()].GetProperty("primitives").EnumerateArray().Sum(p => g.Wurzel.GetProperty("accessors")[p.GetProperty("indices").GetInt32()].GetProperty("count").GetInt32() / 3);
            Pruefe.Wahr(Dreiecke(Eichentuer.TorFern) <= 150, $"Fern {Dreiecke(Eichentuer.TorFern)} Dreiecke");
            Pruefe.Wahr(Dreiecke(Eichentuer.TorNah) > Dreiecke(Eichentuer.TorFern) * 5, $"Nah {Dreiecke(Eichentuer.TorNah)} gegen Fern {Dreiecke(Eichentuer.TorFern)}");
            var (fmn, fmx) = g.Huelle(Eichentuer.TorFern);
            Pruefe.Wahr(Math.Abs((fmx[0] - fmn[0]) - (mx[0] - mn[0])) < 0.006f && Math.Abs(fmx[1] - fmn[1] - (mx[1] - mn[1])) < 0.006f, "Fern hat dieselbe Hülle wie Nah");
        }),
        ("Eichentür und Bogentor: Eiche liegt in jeder Fassung auf dem Holz der Textur, Eisen auf dem Eisen", () =>
        {
            foreach (var datei in new[] { Eichentuer.Datei, Eichentuer.TorDatei })
            {
                var g = new Glb(Path.Combine(Modelle(), datei + ".glb"));
                var gezaehlt = 0;
                foreach (var knoten in g.Knoten.EnumerateArray().Where(k => k.TryGetProperty("mesh", out _)).Select(k => k.GetProperty("name").GetString()!))
                    foreach (var (stoff, min, max) in g.U(knoten))
                    {
                        Pruefe.Wahr(stoff == "Eiche" ? min >= 0f && max < 0.5f : stoff == "Eisen" && min > 0.5f && max <= 1f, $"{knoten}, {stoff}: U {min:0.000} bis {max:0.000}");
                        gezaehlt++;
                    }
                Pruefe.Wahr(gezaehlt >= 4, $"{datei}: {gezaehlt} Flächengruppen geprüft");
            }
        }),
        ("Bogentor: das Tor passt in die Öffnung des Schmieds (alle drei Stufen), die Mauer bleibt stehen", () =>
        {
            var tor = new Glb(Path.Combine(Modelle(), Eichentuer.TorDatei + ".glb"));
            var (tmn, tmx) = tor.Huelle(Eichentuer.TorNah);
            foreach (var datei in SchmiedNeubauten)
            {
                var g = new Glb(Path.Combine(Modelle(), datei + ".glb"));
                var (mn, mx) = g.Huelle("Haustuer", "Schmied_Torholz");
                var skala = Eichentuer.TorSkala(mx[0] - mn[0], mx[1] - mn[1]);
                Pruefe.Wahr(skala is not null, $"{datei}: Blatt {mx[0] - mn[0]:0.000} × {mx[1] - mn[1]:0.000} passt nicht zum Tor");
                Pruefe.Wahr(Math.Max(Math.Abs(skala!.Value.Breite - 1), Math.Abs(skala.Value.Hoehe - 1)) < 0.02f, $"{datei}: Streckung {skala.Value.Breite:0.000} × {skala.Value.Hoehe:0.000}");
                // die Tiefe des Tors (nie gestreckt) liegt in der Tiefe der Mauer, mit Luft nach beiden Seiten
                var (wmn, wmx) = g.Huelle("Haustuer", "Schmied_Sand");
                var mitte = (mn[2] + mx[2]) / 2;
                Pruefe.Wahr(mitte - tmx[2] > wmn[2] + 0.02f && mitte + tmx[2] < wmx[2] - 0.02f, $"{datei}: Tor ({mitte + tmn[2]:0.00} bis {mitte + tmx[2]:0.00}) in der Mauer ({wmn[2]:0.00} bis {wmx[2]:0.00})");
                Pruefe.Wahr(Eichentuer.IstTorRahmen("Schmied_Sand") && Eichentuer.IstTorRahmen("Moertel"), "Mauer bleibt");
                foreach (var stoff in new[] { "Schmied_Torholz", "Schmied_Eiche", "Eisen", "Messing" })
                    Pruefe.Wahr(!Eichentuer.IstTorRahmen(stoff), $"{stoff} gehört zum alten Torblatt");
                // das Blatt liegt im Mauerloch, und die Mauer hat im Blattraum nichts (kein Rest zwischen den Torflügeln)
                var innen = g.Dreiecke("Haustuer").Where(d => Eichentuer.IstTorRahmen(d.Stoff) && d.Ecken.All(p => p.X > mn[0] + 0.02f && p.X < mx[0] - 0.02f && p.Y > mn[1] + 0.02f && p.Y < mx[1] - 0.20f && Math.Abs(p.Z - mitte) < 0.04f)).ToList();
                Pruefe.Gleich(0, innen.Count, $"{datei}: Mauerflächen in der Öffnung");
            }
        }),
        ("Bogentor: Nägel des alten Tors gehen mit ihm, genau ein Tor vor und nach dem Kauf, nichts bleibt in der Öffnung", () =>
        {
            foreach (var datei in SchmiedNeubauten)
            {
                var g = new Glb(Path.Combine(Modelle(), datei + ".glb"));
                var (mn, mx) = g.Huelle("Haustuer", "Schmied_Torholz");
                bool Am((float, float, float) p) => Eichentuer.AmBlatt(p, (mn[0], mn[1], mn[2]), (mx[0], mx[1], mx[2]));
                var alle = g.Dreiecke("Nahdetails").ToList();
                var weg = alle.Where(d => d.Ecken.All(Am)).ToList();
                Pruefe.Gleich(1120, weg.Count(d => d.Stoff == "Messing"), $"{datei}: Nägel des Tors");
                Pruefe.Gleich(weg.Count(d => d.Stoff == "Messing"), weg.Count, $"{datei}: nur Nägel, sonst nichts am Tor");
                Pruefe.Gleich(weg.Count, alle.Count(d => d.Ecken.Any(Am)), $"{datei}: keine Fläche nur zum Teil am Tor");
                Pruefe.Wahr(alle.Count(d => d.Stoff == "Messing") > weg.Count, $"{datei}: das Sammelteil behält die Nägel der Fassade");
                // Sicht: vor dem Kauf nur das alte Blatt (Kind der Holztür), nach dem Kauf nur das neue Tor (Kind der Eisentür): dieselbe Schalterregel wie bei der kleinen Tür
                foreach (var gekauft in new[] { false, true })
                {
                    var (holz, eisen) = Eichentuer.Sicht(gekauft, hatEisentuer: true);
                    Pruefe.Gleich(1, (holz ? 1 : 0) + (eisen ? 1 : 0), $"{datei} {(gekauft ? "nach" : "vor")} dem Kauf: Tore");
                }
            }
        }),
        ("Eichentür: die Datei hat Nah- und Fernfassung zu jeder Größe, die Fernfassung ist klein", () =>
        {
            var g = new Glb(Path.Combine(Modelle(), Eichentuer.Datei + ".glb"));
            var meshes = g.Wurzel.GetProperty("meshes");
            foreach (var gr in Enum.GetValues<Eichentuer.Groesse>())
            {
                var nah = g.Knoten[g.Index(Eichentuer.Nah(gr))]; var fern = g.Knoten[g.Index(Eichentuer.Fern(gr))];
                int Dreiecke(JsonElement k) => meshes[k.GetProperty("mesh").GetInt32()].GetProperty("primitives").EnumerateArray().Sum(p => g.Wurzel.GetProperty("accessors")[p.GetProperty("indices").GetInt32()].GetProperty("count").GetInt32() / 3);
                Pruefe.Wahr(Dreiecke(fern) <= 60, $"{gr}: Fern {Dreiecke(fern)} Dreiecke");
                Pruefe.Wahr(Dreiecke(nah) > Dreiecke(fern) * 5, $"{gr}: Nah {Dreiecke(nah)} gegen Fern {Dreiecke(fern)}");
            }
        }),
    };
}
