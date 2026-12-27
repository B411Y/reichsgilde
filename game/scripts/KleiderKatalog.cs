using Godot;

namespace Reichsgilde;

// Feste Platzfolge. Alle Farbsätze teilen die Haut, die Webmuster und die VAT.
internal static class KleiderKatalog
{
    private sealed record Schnitt(string Name, params string[] Toene)
    {
        // Bis zu drei zusätzliche Kragen- oder Schulterkapseln im lokalen Kopfraum.
        internal HaarKapsel[] Kapseln { get; init; } = [];
    }

    // Oberer Rücken des Elben im Arbeitsrock, im Kopfraum der gebackenen Animation.
    internal static readonly HaarKapsel Elbenrock = new(new(-.09f,-.19f,-.025f), new(.09f,-.19f,-.025f), .12f);

    /// <param name="hals">Kürzung des Halses am Stadtkörper, null am Arbeitsmodell und bei unverändertem Hals.</param>
    internal static HaarKapsel[] Kollision(string name, Halskuerzung? hals = null)
    {
        var kapseln = Teile.FirstOrDefault(t => t.Name == name)?.Kapseln ?? [];
        return hals is { } h ? h.KragenAnheben(name, kapseln) : kapseln;
    }

    private static readonly Schnitt[] Teile =
    [
        new("wendeschuh", "503C30", "624738", "795741", "453933", "705342"),
        new("beinlinge", "605B50", "515E66", "645047", "5D614B", "49474A"),
        new("leinenhemd", "C3B79E", "B9AD96", "C9BFA9", "ABA28F", "BBA787"),
        new("wollkittel", "874F42", "495E6B", "666B4D", "927345", "675044")
        {
            Kapseln = [new(new(0,-.125f,-.012f),new(0,-.153f,-.017f),.054f)]
        },
        new("gugel", "594A3B", "4E5959", "71483E", "696548", "49434A")
        {
            Kapseln = [new(new(0,-.074f,-.004f),new(0,-.13f,-.018f),.055f),
                new(new(-.105f,-.172f,-.034f),new(.105f,-.172f,-.034f),.056f)]
        },
        new("riemenschuh", "664739", "805B42", "513D33", "72503D", "443936"),
        new("wollstrumpf", "93866F", "746B5E", "676D67", "786359", "57585A"),
        new("langhemd", "C8B99E", "B4A88F", "C2B49A", "BFB59F", "AE9C80"),
        new("arbeitskleid", "804C42", "455E6B", "636B50", "866341", "65515B")
        {
            Kapseln = [new(new(0,-.125f,-.006f),new(0,-.155f,-.009f),.048f)]
        },
        new("leinenhaube", "C2B292", "B4A588", "BBAE98", "AA9C82", "BCA581")
        {
            Kapseln = [new(new(-.023f,-.034f,-.04f),new(.023f,-.034f,-.04f),.012f)]
        },
    ];

    internal static Vector4 Wahl(int nummer, Func<int,long,uint> streuung)
    {
        int Ton(int salz) => (int)(streuung(nummer,salz)%5);
        return new Vector4(Ton(401),Ton(409),Ton(419),Ton(421)+5*Ton(431));
    }

    internal static string Name(FigurenLod.Gewandsatz satz, int platz) => Teile[satz.ErsterSchnitt+platz].Name;
    private static Vector4 Linear(string ton)
    {
        var c=new Color(ton).SrgbToLinear();
        return new Vector4(c.R,c.G,c.B,1);
    }

    internal static IEnumerable<string> Belegen(ShaderMaterial mat, FigurenLod.Gewandsatz satz)
    {
        for (int i=0;i<5;i++)
        {
            var teil=Teile[satz.ErsterSchnitt+i];
            mat.SetShaderParameter($"muster{i}",GD.Load<Texture2D>($"res://assets/texturen/kleidung/{teil.Name}.png"));
            mat.SetShaderParameter($"palette{i}",teil.Toene.Select(s=>Linear(s)).ToArray());
            yield return "Stoffmuster";
        }
    }
}
