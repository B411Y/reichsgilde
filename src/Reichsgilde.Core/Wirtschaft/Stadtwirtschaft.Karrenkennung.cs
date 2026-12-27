namespace Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Welcher Karren ist gemeint? Die Nummer im Betrieb verschiebt sich, wenn ein Karren verkauft wird, und der Name kann sich wiederholen. Darum hat jeder
/// Karren eine <see cref="Karren.Kennung"/>, die nie ein zweites Mal vergeben wird. Nennt ein Befehl sie, trifft er genau diesen Karren oder wird abgelehnt –
/// wichtig, wenn zwischen Klick und Ausführung Zeit vergeht (Mehrspieler).
/// </summary>
public sealed partial class Stadtwirtschaft
{
    /// <summary>Zuletzt vergebene Kennung (zählt nur hoch, auch wenn Karren verkauft werden).</summary>
    private int _letzteKarrenkennung;

    private int NeueKarrenkennung() => ++_letzteKarrenkennung;

    /// <summary>Nach dem Laden: weiterzählen; Karren aus Spielständen ohne Kennung bekommen eine, in der Reihenfolge der Betriebe.</summary>
    private void KarrenkennungenNachDemLaden(int letzte)
    {
        var karren = _betriebe.SelectMany(b => b.Karren).ToList();
        _letzteKarrenkennung = Math.Max(letzte, karren.Count == 0 ? 0 : karren.Max(k => k.Kennung));
        foreach (var k in karren.Where(k => k.Kennung == 0)) k.Kennung = NeueKarrenkennung();
    }

    /// <summary>
    /// Der Befehl mit den Nummern, die seine Karren jetzt haben – oder null und warum nicht: Einen der genannten Karren hat der Betrieb nicht mehr.
    /// Ohne Kennung bleibt der Befehl, wie er ist (die Nummer gilt).
    /// </summary>
    private static (BetriebsBefehl? Befehl, string Grund) MitKarrennummern(Betrieb betrieb, BetriebsBefehl befehl)
    {
        int Nummer(int kennung)
        {
            for (var i = 0; i < betrieb.Karren.Count; i++)
                if (betrieb.Karren[i].Kennung == kennung) return i;
            return -1;
        }

        var kennungen = befehl switch
        {
            KarrenLosschicken b => b.Kennungen,
            KarrenZurueck b => b.Kennungen,
            KarrenVerkaufen { Kennung: { } k } => new[] { k },
            KarrenBeladen { Kennung: { } k } => new[] { k },
            KarrenAbladen { Kennung: { } k } => new[] { k },
            KarrenHandeln { Kennung: { } k } => new[] { k },
            EskorteWaehlen { Kennung: { } k } => new[] { k },
            NachtfahrtErlauben { Kennung: { } k } => new[] { k },
            Handelsauftrag { Kennung: { } k } => new[] { k },
            HandelsauftragVerwerfen { Kennung: { } k } => new[] { k },
            _ => null,
        };
        if (kennungen is null) return (befehl, "");
        var nummern = kennungen.Select(Nummer).ToList();
        if (nummern.Contains(-1)) return (null, $"{(nummern.Count == 1 ? "Diesen Karren" : "Einen dieser Karren")} gibt es an {betrieb.Name} nicht mehr.");
        return (befehl switch
        {
            KarrenLosschicken b => b with { Karren = nummern },
            KarrenZurueck b => b with { Karren = nummern },
            KarrenVerkaufen b => b with { Karren = nummern[0] },
            KarrenBeladen b => b with { Karren = nummern[0] },
            KarrenAbladen b => b with { Karren = nummern[0] },
            KarrenHandeln b => b with { Karren = nummern[0] },
            EskorteWaehlen b => b with { Karren = nummern[0] },
            NachtfahrtErlauben b => b with { Karren = nummern[0] },
            Handelsauftrag b => b with { Karren = nummern[0] },
            HandelsauftragVerwerfen b => b with { Karren = nummern[0] },
            _ => befehl,
        }, "");
    }

    /// <summary>
    /// Der bestätigte Preis gilt: Warum dieser Handel dagegen verstößt – oder null. Geprüft, bevor etwas gebucht wird; ohne Angabe (null) gilt der Preis von jetzt.
    /// </summary>
    private string? PreisbedingungVerletzt(double erloes, double? mindestens, double kosten, double? hoechstens)
    {
        const double Rundung = 1e-6;
        var waehrung = Daten.Allgemein.Waehrung;
        if (mindestens is { } m && !double.IsFinite(m) || hoechstens is { } h && !double.IsFinite(h)) return "Der bestätigte Preis ist keine Zahl.";
        if (mindestens is { } min && erloes < min - Rundung)
            return $"Der Preis hat sich geändert: Der Verkauf bringt nur noch {Zahlenformat.Kommazahl(erloes)} statt {Zahlenformat.Kommazahl(min)} {waehrung}.";
        if (hoechstens is { } max && kosten > max + Rundung)
            return $"Der Preis hat sich geändert: Der Einkauf kostet jetzt {Zahlenformat.Kommazahl(kosten)} statt {Zahlenformat.Kommazahl(max)} {waehrung}.";
        return null;
    }

    /// <summary>
    /// Warum dieses Haus jetzt keinen Karren dieser Art für den Betrieb kaufen kann – oder null: Dann gelingt <see cref="KarrenKaufen"/>. Für die Oberfläche
    /// (Knopf und Hinweis); der Befehl prüft dasselbe. Nur die Höchstzahl: <see cref="KarrenKaufVerboten(Betrieb)"/>.
    /// </summary>
    public string? KarrenKaufVerboten(Konto konto, Betrieb betrieb, string typ)
    {
        if (Rat.LaufendeSitzung is not null) return RatssitzungLaeuft;
        if (konto.IstBankrott) return $"{konto.Inhaber} ist bankrott und kann nichts mehr unternehmen.";
        if (konto.IstErloschen) return $"Das Haus {konto.Inhaber} ist erloschen.";
        if (betrieb.Konto != konto || !_betriebe.Contains(betrieb)) return $"{betrieb.Name} gehört nicht {konto.Inhaber}.";
        var art = LogistikDaten.Karrenart(typ); // alte Kennung aus Protokoll, Warteschlange oder Startoption (Ochsenkarren → Pferdekarren, Kriegskarren → Großer Pferdekarren)
        if (!Daten.Logistik.Karren.TryGetValue(art, out var daten)) return $"Den Karrentyp „{typ}“ gibt es nicht.";
        if (KarrenKaufVerboten(betrieb) is { } grenze) return grenze;
        return konto.Vermoegen < daten.Preis
            ? $"Für einen {LogistikDaten.KarrenartAkkusativ(art)} fehlen {Zahlenformat.Ganz(Math.Ceiling(daten.Preis - konto.Vermoegen))} {Daten.Allgemein.Waehrung}."
            : null;
    }
}
