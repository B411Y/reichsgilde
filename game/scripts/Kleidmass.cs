using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace Reichsgilde;

/// <summary>
/// Zuschnitt der Stadtkleidung für einen Körper (game/daten/kleidmass_&lt;id&gt;.json, Meter im Binderaum). Alle Netze, der
/// Stoffshader und die Fernfassung lesen dieselben Zahlen. Kennt Godot nicht, damit die Tests sie prüfen können.
/// </summary>
public sealed record Kleidmass
{
    public required string Koerper { get; init; }
    /// <summary>Kennung des Kopfschnitts (schnitt_&lt;id&gt;.json). Ohne Angabe bleibt der Platz 4 leer.</summary>
    public string? Kopfschnitt { get; init; }

    // Rock: Bund über und vor dem Beckengelenk, Saumhöhe bei der Beckenhöhe der Ruhelage, vier Reihen von oben nach unten.
    public required float BundUeber { get; init; }
    public required float BundVor { get; init; }
    public required float SaumHoehe { get; init; }
    public required float SaumBecken { get; init; }
    public required float[] RockBreite { get; init; }
    public required float[] RockTiefe { get; init; }
    public required float[] RockVor { get; init; }
    /// <summary>Seitlicher Versatz je Reihe für Körper, die in der Bindepose nicht mittig stehen.</summary>
    public required float[] RockQuer { get; init; }
    public required float Schrittweite { get; init; }
    /// <summary>Je Saumring (19 Werte, oben nach unten) Weite quer und in der Tiefe sowie Versatz nach vorn für Bauch und Gesäß zwischen den vier Reihen.</summary>
    public required float[] RingBreite { get; init; }
    public required float[] RingTiefe { get; init; }
    public required float[] RingVor { get; init; }
    /// <summary>Anteil des Stoffnachlaufs und der Falten gegenüber den Menschen.</summary>
    public required float Schwung { get; init; }
    public required float Falten { get; init; }
    public required float Kniekeil { get; init; }
    public required float Hemdsaum { get; init; }
    public required float Hemdweite { get; init; }
    /// <summary>Länge der Rockbahn für Borten und Riemen im Shader, dazu Maßstab der Riemenbreite (1 = 29 mm).</summary>
    public required float Rocklaenge { get; init; }
    public required float Riemen { get; init; }

    // Oberteil aus dem Körpernetz.
    public required float RumpfAb { get; init; }
    public required float RumpfVerdeckt { get; init; }
    public required float BundAb { get; init; }
    public required float BundBis { get; init; }
    public required float Zugabe { get; init; }
    /// <summary>Halsabstand, ab dem der Stoff aufträgt. Liegt er hinter der Naht zum Kopfnetz, bleibt dort kein Spalt.</summary>
    public required float ZugabeAb { get; init; }
    /// <summary>Glättung der Achselfalte in Durchgängen, 0 lässt das Körpernetz unverändert. Umkreis um das Schultergelenk.</summary>
    public required int AchselGlatt { get; init; }
    public required float AchselUmkreis { get; init; }
    /// <summary>Die Achselglättung lässt den Kragen aus (nötig, wenn der Umkreis bis in die Borte reicht). Fehlt der Wert, bleibt die Kennung der fertigen Netze unverändert.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool AchselKragenFrei { get; init; }
    public required float HalsY { get; init; }
    /// <summary>Dicke des Kragens am Ausschnitt in Metern. Er reicht über die Halsnaht hinaus bis zur Innenlinie auf dem Kopfnetz.</summary>
    public required float KragenAnsatz { get; init; }
    /// <summary>Höhenanteil im Halsabstand. Größer heißt: der Ausschnitt reicht bei gleicher Breite weniger tief.</summary>
    public required float HalsForm { get; init; }
    /// <summary>Mitte und Anteil der Tiefe im Halsabstand. Anteil null: nur Breite und Höhe zählen. Steuert die Weite des Oberteils, der Kragen folgt der Linie.</summary>
    public required float HalsZ { get; init; }
    public required float HalsTiefe { get; init; }
    public required float HalsInnen { get; init; }
    /// <summary>Innenlinie des Kragens: 64 Punkte (x, y, z) rund um den Hals, vorn beginnend. Werkzeug: tools/modelle/g1_kragen.py.</summary>
    public required float[] KragenLinie { get; init; }
    public required float HalsWeit { get; init; }
    public required float KragenNaht { get; init; }
    public required float KragenLeinen { get; init; }
    public required float KragenBorte { get; init; }
    public required float SchlitzAb { get; init; }
    public required float MittelnahtAb { get; init; }
    public required float AermelAb { get; init; }
    public required float Buendchen { get; init; }
    public required float Manschette { get; init; }
    public required float AermelBorte { get; init; }
    public required float Armwinkel { get; init; }

    // Beinlinge oder Strümpfe aus dem Körpernetz.
    public required float BeinNetzAb { get; init; }
    public required float BeinNetzBis { get; init; }
    public required float BeinAb { get; init; }
    public required float BeinBis { get; init; }
    public required float Knie { get; init; }
    public required float Knieweite { get; init; }
    public required float BeinNahtUnten { get; init; }
    public required float BeinNahtOben { get; init; }
    public required float Strumpfband { get; init; }

    // Schuh: je Ring Höhe, halbe Breite, Ferse, Spitze, bei Bedarf Versatz nach außen. Neigung dreht ihn um den Knöchel in die Fußlage der Bindepose.
    public required float[][] Schuh { get; init; }
    public required float SchuhBallenAb { get; init; }
    public required float SchuhBallenBis { get; init; }
    public required float SchuhNeigung { get; init; }
    /// <summary>Wie weit der Strumpf unter dem geneigten Schaftrand endet. Null: waagerechter Schnitt bei <see cref="BeinAb"/>.</summary>
    public required float StrumpfTief { get; init; }
    public required float SchuhHub { get; init; }
    /// <summary>Maßstab der Riemen und Nähte (quer, Höhe, längs), 1 = Mensch.</summary>
    public required float[] SchuhMuster { get; init; }

    private static readonly JsonSerializerOptions Form = new() { ReadCommentHandling = JsonCommentHandling.Skip };

    /// <summary>Liest einen Maßsatz und lehnt unvollständige ab.</summary>
    public static Kleidmass Lesen(string json)
    {
        var m = JsonSerializer.Deserialize<Kleidmass>(json, Form) ?? throw new InvalidDataException("Kleidmaß ist leer");
        foreach (var (name, feld, anzahl) in new[] { ("RockBreite", m.RockBreite, 4), ("RockTiefe", m.RockTiefe, 4),
                     ("RockVor", m.RockVor, 4), ("RockQuer", m.RockQuer, 4), ("RingBreite", m.RingBreite, 19), ("RingTiefe", m.RingTiefe, 19), ("RingVor", m.RingVor, 19), ("SchuhMuster", m.SchuhMuster, 3), ("KragenLinie", m.KragenLinie, 192) })
            if (feld.Length != anzahl) throw new InvalidDataException($"Kleidmaß {m.Koerper}: {name} braucht {anzahl} Werte");
        if (m.Schuh.Length < 3 || System.Array.Exists(m.Schuh, r => r.Length is not (4 or 5)))
            throw new InvalidDataException($"Kleidmaß {m.Koerper}: Schuhringe brauchen vier oder fünf Werte");
        return m;
    }

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Kleidmass> Vorrat = new();

    /// <summary>Maßsatz eines Körpers, je Kennung einmal gelesen.</summary>
    public static Kleidmass Fuer(string koerper, System.Func<string, string> datei)
    {
        if (!Vorrat.TryGetValue(koerper, out var m))
            Vorrat[koerper] = m = Lesen(datei($"kleidmass_{koerper}.json"));
        return m;
    }
}
