using System;
using System.Linq;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Glaube;

namespace Reichsgilde;

/// <summary>
/// Wer im ahtnischen Dom am Altar steht. Reine Rechnung ohne Godot und ohne Kernzufall: das Oberhaupt des Hauses mit dem Amt des Dompredigers,
/// wenn es ins Gewand passt, sonst eine feste Person aus dem Startwert der Partie (er steht im Spielstand, darum nach dem Laden dieselbe).
/// Gewand und Hände sind auf einen Mannskörper der Elben geschnitten; Menschen haben dieselben Verhältnisse und werden im Ganzen kleiner.
/// </summary>
/// <param name="Kopf">Name der Kopfform („elb_m3“), Zeile in <c>editor_koepfe.json</c>.</param>
/// <param name="Editorfrisur">Ob das Frisurgen aus dem Charaktereditor stammt (dann sind auch Schnitte anderer Gruppen möglich).</param>
/// <param name="Haar">Haarfarbe aus der Palette (null: <paramref name="Haarton"/> gilt).</param>
/// <param name="Bart">Kennung aus <see cref="Bartkatalog"/>, null ohne Bart.</param>
public sealed record Domgeistlicher(Volk Volk, Geschlecht Geschlecht, string Kopf, Erbgut Erbgut, bool Editorfrisur, bool Grau,
    Haarfarbe? Haar, Bartfarbe Haarton, string? Bart, Bartfarbe? Bartton, Hautfarbe? Haut)
{
    /// <summary>Ob Gewand und Hände dieser Figur passen: Elben und Menschen. Zwerge und Halblinge sind anders gebaut, Orks und Oger haben das Amt nie.</summary>
    public static bool PasstInsGewand(Volk volk, Geschlecht geschlecht) => volk is Volk.Elb or Volk.Mensch;

    /// <summary>Größe der ganzen Figur gegen den Elben, auf den das Gewand geschnitten ist (Körperhöhen 1,98, 1,88, 1,80 und 1,66 m).</summary>
    public float Mass => (Volk, Geschlecht) switch
    {
        (Volk.Elb, Geschlecht.Mann) => 1f,
        (Volk.Elb, _) => 0.95f,
        (_, Geschlecht.Mann) => 0.911f,
        _ => 0.839f,
    };

    /// <param name="amtsinhaber">Oberhaupt des Hauses mit dem Amt, null wenn es frei ist.</param>
    /// <param name="menschenjahre">Sein Alter in Menschenjahren.</param>
    public static Domgeistlicher Waehlen(Person? amtsinhaber, double menschenjahre, Konfession? glaube, int startwert) =>
        amtsinhaber is { } p && PasstInsGewand(p.Volk, p.Geschlecht) ? AusPerson(p, menschenjahre) : Fest(startwert, glaube);

    /// <summary>Eine Person des Kerns, Aussehen wie im Porträt.</summary>
    private static Domgeistlicher AusPerson(Person p, double menschenjahre)
    {
        var editor = p.Kopf is not null;
        return new(p.Volk, p.Geschlecht, editor ? Kopfkatalog.KopfformVon(p).Name : Kopfname(p.Volk, p.Geschlecht, p.Aussehen.Gesicht), p.Erbgut,
            editor, menschenjahre >= FigurenBaukasten.GrauAb, editor ? null : p.Aussehen.Haar == Haarfarbe.Kahl ? Haarfarbe.Schwarz : p.Aussehen.Haar,
            Haartonwerte(p.Erbgut), p.Bart is { } b && Bartkatalog.BaerteFuer(p.Volk, p.Geschlecht).Any(x => x.Kennung == b) ? b : null, p.Bartfarbe, p.Hautfarbe);
    }

    /// <summary>
    /// Die feste Person einer Partie. Menschen nimmt der altahtnische Glaube nicht auf, dort steht immer jemand aus dem Volk der Elben.
    /// </summary>
    public static Domgeistlicher Fest(int startwert, Konfession? glaube)
    {
        var volk = Wurf(startwert, 1, 2) == 0 && glaube != Konfession.Altahtnisch ? Volk.Mensch : Volk.Elb;
        var geschlecht = Wurf(startwert, 2, 2) == 0 && PasstInsGewand(volk, Geschlecht.Frau) ? Geschlecht.Frau : Geschlecht.Mann;
        var erbgut = Erbgut.Wuerfeln(Erbgutvorlage.Standard, Mischen(startwert, 3), volk);
        // Die Hälfte der Männer mit Bart, wo ihr Volk ihn trägt; nur Formen des eigenen Volkes.
        var baerte = Bartkatalog.BaerteFuer(volk, geschlecht).Where(b => b.Volk == volk && b.Geschlecht == geschlecht).ToArray();
        var bart = baerte.Length > 0 && Wurf(startwert, 4, 2) == 0 ? baerte[Wurf(startwert, 5, baerte.Length)].Kennung : null;
        return new(volk, geschlecht, Kopfname(volk, geschlecht, Wurf(startwert, 6, Kopfkatalog.KoepfeJeGeschlecht)), erbgut, false,
            Wurf(startwert, 7, 3) == 0, null, Haartonwerte(erbgut), bart, null, null);
    }

    private static string Kopfname(Volk volk, Geschlecht geschlecht, int gesicht) =>
        $"{volk.ToString().ToLowerInvariant()}_{(geschlecht == Geschlecht.Frau ? "w" : "m")}{1 + gesicht % Kopfkatalog.KoepfeJeGeschlecht}";

    private static Bartfarbe Haartonwerte(Erbgut e) => new(e.SichtbarerWert(Bartkatalog.HaarHelligkeit), e.SichtbarerWert(Bartkatalog.HaarRot));

    private static int Wurf(int startwert, int merkmal, int seiten) => Mischen(startwert, merkmal) % seiten;

    /// <summary>Eigene Streuung aus Startwert und Merkmal, gut durchmischt; berührt keine Zufallsquelle des Kerns.</summary>
    private static int Mischen(int startwert, int merkmal)
    {
        unchecked
        {
            var h = (uint)startwert * 0x9E3779B1u ^ (uint)merkmal * 0x85EBCA77u ^ 0x5A17D0A1u;
            h ^= h >> 16; h *= 0x7FEB352Du; h ^= h >> 15; h *= 0x846CA68Bu; h ^= h >> 16;
            return (int)(h & 0x7FFFFFFF);
        }
    }
}
