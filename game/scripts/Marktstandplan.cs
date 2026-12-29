using V = System.Numerics.Vector2;
using R = Reichsgilde.Marktflaeche.Rechteck;

namespace Reichsgilde;

/// <summary>
/// Der Lageplan der sechs Marktstände und zwei Verkaufswagen auf dem Platz mit Ringfahrbahn (Heumarkt), ohne Godot: Orte, Blickrichtung, Sperrflächen für
/// Leute und Karren, und welche Warenpunkte eines Standmodells zu welcher Ware gehören. Tabelle und Maße: <c>docs/architektur/modelle.md</c>, „Verkaufswagen für
/// Arzneien und Duftwaren“. Gebaut wird in <c>Stadtansicht.Marktstaende.cs</c>, geprüft in <c>MarktstandplanTests</c>.
/// </summary>
internal static class Marktstandplan
{
    /// <summary>
    /// Ein Stand: seine Auslage (<see cref="Stadtansicht"/>, eine je Handwerk), sein Modell unter <c>requisiten/marktstand/</c>, der Ort ab der Platzmitte (Meter) und
    /// der Winkel. Die rechte Seite des Stands zeigt nach (cos | sin), die Vorderseite nach (−sin | cos).
    /// </summary>
    internal sealed record Stand(string Auslage, string Modell, float X, float Z, float Grad, bool Wagen = false)
    {
        public V Rechts => new(MathF.Cos(Grad * MathF.PI / 180), MathF.Sin(Grad * MathF.PI / 180));
        public V Vorn => new(-Rechts.Y, Rechts.X);
        /// <summary>Ein Ort des Standmodells (x nach rechts, z nach vorn) auf dem Platz.</summary>
        public V Ort(float x, float z) => new V(X, Z) + Rechts * x + Vorn * z;
    }

    internal static readonly Stand[] Staende =
    {
        new("Eisen", "schmied", 3.26f, -5.59f, 113),
        new("Holz", "holz", 4.49f, 3.16f, 92),
        new("Stein", "stein", -0.72f, -9.75f, -17),
        new("Bier", "speis", -3.70f, 5.57f, -104),
        new("Kerzen", "kirche", 1.70f, 9.60f, -160),
        new("Rohstoffe", "rohstoff", -4.40f, -3.86f, -88),
        new("Tinktur", "arzneiwagen", -16.10f, -17.10f, -42, Wagen: true),
        new("Duft", "duftwagen", 16.10f, -17.10f, 42, Wagen: true),
    };

    /// <summary>Der kleine Handkarren samt Stangen, in Koordinaten seines Punkts <c>Lager_Karren</c>.</summary>
    private static (float X, float Z, float HalbU, float HalbV) Karren(float x, float z) => (x + 0.495f, z, 1.21f, 0.54f);

    /// <summary>
    /// Was am Stand den Weg versperrt (Mitte und halbe Maße im Standmodell): der Stand unter seinem Dach, der kleine Karren dahinter, dazu Kessel, Kiste und Leiter.
    /// Der Tritt der Kunden am Wagen fehlt, auf ihm stehen sie ja (<see cref="Kundentritt"/>).
    /// </summary>
    internal static (float X, float Z, float HalbU, float HalbV)[] Teile(Stand s) => s.Modell switch
    {
        "schmied" => new[] { (0f, 0f, 2.29f, 1.22f), Karren(-0.5f, -1.78f) },
        "holz" => new[] { (0f, 0f, 2.39f, 1.23f), Karren(0.6f, -1.78f) },
        "stein" => new[] { (0f, 0f, 1.89f, 1.23f), Karren(-0.46f, -1.78f) },
        "speis" => new[] { (0f, 0f, 2.39f, 1.15f), Karren(0.6f, -1.70f), (-4.03f, -0.39f, 0.45f, 0.42f) },
        "kirche" => new[] { (0f, 0f, 1.59f, 1.03f), Karren(-0.8f, -1.58f), (1.27f, -1.37f, 0.29f, 0.23f) },
        "rohstoff" => new[] { (0f, 0f, 2.59f, 1.23f), Karren(0.6f, -1.78f) },
        // Kasten mit Rädern und Dach, vorn der aufgeklappte Laden (bis 1,34 m), links die Leiter
        _ => new[] { (0f, 0f, 1.70f, 0.94f), (0f, 1.14f, 1.49f, 0.20f), (-1.88f, 0f, 0.18f, 0.28f) },
    };

    /// <summary>Der Tritt für kleine Kunden vor dem Wagen (Mitte und halbe Maße im Standmodell).</summary>
    internal static readonly (float X, float Z, float HalbU, float HalbV) Kundentritt = (0.90f, 1.53f, 0.46f, 0.21f);

    /// <summary>Dieselben Sperrflächen auf der Karte. <paramref name="lage"/> bildet einen Ort auf dem Platz (Meter ab der Mitte) auf die Stadt ab.</summary>
    internal static IEnumerable<R> Sperren(Stand s, Func<V, V> lage, bool mitTritt = false)
    {
        foreach (var (x, z, hu, hv) in s.Wagen && mitTritt ? Teile(s).Append(Kundentritt) : Teile(s))
        {
            var ort = lage(s.Ort(x, z));
            var u = V.Normalize(lage(s.Ort(x + 1, z)) - ort);
            yield return new(ort.X, ort.Y, u.X, u.Y, hu, hv);
        }
    }

    /// <summary>
    /// Zu welcher Ware des Markts ein Punkt <c>Ware_…</c> gehört und als wievielte er dazukommt. Beim Abverkauf verschwindet die höchste Nummer zuerst, das Dornbrett
    /// also erst nach den Kerzen darauf und die untere Lage der Lehrschriften nach der oberen. Null für einen unbekannten Punkt.
    /// </summary>
    internal static (string Ware, int Rang)? WareVon(string punkt)
    {
        var name = punkt.StartsWith("Ware_", StringComparison.Ordinal) ? punkt["Ware_".Length..] : punkt;
        var nummer = 0;
        var ende = name.LastIndexOf('_');
        if (ende > 0 && int.TryParse(name.AsSpan(ende + 1), out var n)) (nummer, name) = (n, name[..ende]);
        var (ware, ab) = name switch
        {
            "Hammer" => ("Werkzeug", 0),
            "Zange" => ("Werkzeug", 10),
            "Loeffelbohrer" => ("Werkzeug", 20),
            "Haken_Hammer" => ("Werkzeug", 30),
            "Haken_Zange" => ("Werkzeug", 31),
            "Haken_Loeffelbohrer" => ("Werkzeug", 34),
            "Dolchscheide" => ("Dolch", 0),
            "Silberringe" => ("Silberring", 0),
            "Haken_Armbrust" => ("Armbrust", 0),
            "Dornbrett" => ("Kerze", 0),
            "Kerze" => ("Kerze", 10),
            "Kerzenbuendel" => ("Kerze", 20),
            "Lehrschrift_Unten" => ("Lehrschrift", 0),
            "Lehrschrift" => ("Lehrschrift", 10),
            "Lappen" => ("Politur", 0),
            "Blume" => ("Blume der Zwietracht", 0),
            "Farbe_Bord" => ("Farbe", 20),
            "Kraeuterschnaps_Bord" => ("Kräuterschnaps", 20),
            "Theriak_Bord" => ("Theriak", 20),
            "Moschusduft_Bord" => ("Moschusduft", 20),
            "Kraeuter" => ("Kräuter", 0),
            "Kraeuterschnaps" => ("Kräuterschnaps", 0),
            "Kraeuterlikoer" => ("Kräuterlikör", 0),
            "Koernermahlzeit" => ("Körnermahlzeit", 0),
            "Duennbier" => ("Dünnbier", 0),
            "Schaedelbrand" => ("Schädelbrand", 0),
            "Granit" or "Bruchstein" or "Eisen" or "Holz" or "Silber" or "Gold" or "Stoff" or "Wachs" or "Lavendel" or "Jasmin" or
            "Beschlag" or "Dolch" or "Goldkette" or "Silberkette" or "Prunkschwert" or "Gehstock" or "Holzzapfen" or "Prunktruhe" or "Schemel" or
            "Schrank" or "Truhe" or "Grabstein" or "Schleifziegel" or "Steinfigur" or "Festbier" or "Starkbier" or "Weingeist" or
            "Hetzschrift" or "Papier" or "Psalter" or "Reliquiar" or "Stundenbuch" or "Gegengift" or "Heilsalbe" or "Rosenwasser" or "Theriak" or "Zinnober" or "Farbe" or
            "Fechterduft" or "Giftdolch" or "Heiligenduft" or "Politur" or "Moschusduft" or "Schattendolch" => (name, 0),
            _ => ("", 0),
        };
        return ware == "" ? null : (ware, ab + nummer);
    }

    /// <summary>Die Ware eines Behälters aus seinen Metadaten (<c>ware</c>, klein und umschrieben).</summary>
    internal static string? BehaelterWare(string? ware) => ware switch
    {
        "goldkette" => "Goldkette",
        "silberkette" => "Silberkette",
        "koernermahlzeit" => "Körnermahlzeit",
        "gerste" => "Gerste",
        "roggen" => "Roggen",
        _ => null,
    };

    /// <summary>So viele Stücke liegen aus: nie mehr, als in diesem Jahr auf den Markt kommt; schon ein angebrochenes Stück zählt.</summary>
    internal static int Stuecke(double angebot, int punkte) => angebot <= 0 ? 0 : (int)Math.Min(punkte, Math.Ceiling(angebot));

    /// <summary>Was ein Netz bei dieser Bildhöhe (Meter, senkrecht) zeigt.</summary>
    internal enum Stufe { Nah, Fern, Weg }

    /// <summary>
    /// Die Stufe eines Teils mit der Sichtweite <paramref name="sicht"/> (<c>sicht_m</c>; 0 = nie ausblenden). Die Stadtkamera steht immer gleich weit weg, darum zählt die Bildhöhe:
    /// nah bis zur halben Sichtweite, danach die Fernform, bis das Stück nur noch einen Bildpunkt groß ist.
    /// </summary>
    internal static Stufe StufeBei(float bildhoehe, float sicht) =>
        bildhoehe <= (sicht > 0 ? sicht * NahAnteil : GeruestNah) ? Stufe.Nah : sicht > 0 && bildhoehe > sicht * WegAnteil ? Stufe.Weg : Stufe.Fern;

    internal const float NahAnteil = 0.6f, WegAnteil = 2.6f, GeruestNah = 40f;
}
