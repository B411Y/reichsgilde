using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Partie;

namespace Reichsgilde;

/// <summary>Lokaler Entwurf für den Charaktereditor. Nur <see cref="NeuePartie"/> übergibt die Wahl an den Kern.</summary>
public sealed class EditorWahl
{
    private readonly IReadOnlyList<GenVorlage> _gene;

    public EditorWahl(Volk volk, Geschlecht geschlecht)
    {
        Kopf = Kopfkatalog.KoepfeFuer(volk, geschlecht).FirstOrDefault()?.Kennung ?? 0;
        Startbaerte = Bartkatalog.BaerteFuer(volk, geschlecht)
            .Where(b => b.Volk == volk && b.Geschlecht == geschlecht && (geschlecht != Geschlecht.Frau || b.NurZwergin)).ToList();
        if (Bartkatalog.DarfBart(volk, geschlecht))
        {
            var wuchs = Erbgutvorlage.Standard.Gen("bartwuchs")!;
            Bartwuchs = geschlecht == Geschlecht.Frau ? wuchs.BeiFrauen : wuchs.Kennung;
        }

        // Nur den sichtbaren Wuchs setzen. Das verdeckte Gen bleibt für die Vererbung gewürfelt.
        _gene = Kopfkatalog.Einstellbar(Erbgutvorlage.Standard)
            .Where(g => !Kopfkatalog.Haargene.Contains(g.Kennung) || g.Kennung is Bartkatalog.HaarHelligkeit or Bartkatalog.HaarRot || g.Kennung == Bartwuchs)
            .ToList();
        foreach (var gen in _gene) Werte[gen.Kennung] = gen.Grenzen(volk).Mittel;
    }

    public int Kopf { get; set; }
    public Dictionary<string, int> Werte { get; } = new(StringComparer.Ordinal);
    public Hautfarbe? FreieHaut { get; set; }
    public IReadOnlyList<Bartform> Startbaerte { get; }
    public string? Bartwuchs { get; }
    // Nur eine ausdrücklich gewählte Form ersetzt den gewürfelten Wert.
    public int? Frisur { get; set; }
    public string Bart { get; set; } = Bartkatalog.KeinBart;
    public Bartfarbe Haarfarbe => new(Werte[Bartkatalog.HaarHelligkeit], Werte[Bartkatalog.HaarRot]);
    public Bartfarbe? EigeneBartfarbe { get; set; }
    public Bartfarbe Bartton => EigeneBartfarbe ?? Haarfarbe;

    /// <summary>Der Bart folgt auch künftigen Änderungen der Haargene.</summary>
    public void BartWieHaar() => EigeneBartfarbe = null;

    /// <summary>Reihenfolge der Vorlage, unabhängig von der Reihenfolge der Eingaben.</summary>
    public IReadOnlyList<Genwert> Gene => _gene.Select(g => new Genwert(g.Kennung, Werte[g.Kennung]))
        .Concat(Frisur is int wert ? new[] { new Genwert("frisur", wert) } : Array.Empty<Genwert>()).ToList();

    public string? Fehler(Volk volk, Geschlecht geschlecht) =>
        Kopfkatalog.Verboten(Erbgutvorlage.Standard, volk, geschlecht, Kopf == 0 ? null : Kopf, Gene, FreieHaut)
        ?? Bartkatalog.Verboten(Erbgutvorlage.Standard, volk, geschlecht, Bart, EigeneBartfarbe);

    public NeuePartie Uebernehmen(NeuePartie partie) => partie with
    {
        Kopf = Kopf == 0 ? null : Kopf, Gene = Gene, Hautfarbe = FreieHaut,
        Bart = Bart, Bartfarbe = EigeneBartfarbe,
    };
}
