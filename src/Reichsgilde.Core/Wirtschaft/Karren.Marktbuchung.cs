using Reichsgilde.Core.Zeit;

namespace Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Der Karren und seine Marktbuchung (nur Karten mit Ringfahrbahn, siehe <see cref="Wirtschaft.Marktbuchung"/>): Wer eine Buchung braucht, fragt an, wartet
/// auf seine Abfahrt, wo er steht, und fährt dann genau nach ihr.
/// </summary>
public sealed partial class Karren
{
    /// <summary>Feste Nummer des Karrens über alle Häuser (0: Karte ohne Ringfahrbahn). Namen wiederholen sich oder wechseln beim Ausbau.</summary>
    public int Karrennummer { get; internal set; }

    /// <summary>Kennung des Marktplatzes, zu dem er fährt oder an dem er steht, bis er wieder an einem Betrieb oder am Hafen ist (null sonst und auf Karten ohne Ringfahrbahn).</summary>
    public string? MarktKennung { get; private set; }

    /// <summary>Die laufende Buchung (<see cref="Stadtwirtschaft.BuchungVon"/>).</summary>
    internal Marktbuchung? Buchung { get; set; }

    /// <summary>Steht er an einem Handelsort: selbst gefahren (<see cref="KarrenZustand.AmMarkt"/>) oder nach dem Handel verweilend?</summary>
    internal bool StehtAmHandelsort => Zustand == KarrenZustand.AmMarkt || (Zustand == KarrenZustand.ZumMarkt && VerweiltBis is not null);

    /// <summary>
    /// Steht er mit gebuchter Abfahrt am Betrieb oder am Handelsort, hat die Fahrt also noch nicht begonnen? Dann nennt <see cref="ZustandText"/> die Abfahrt
    /// („wartet, fährt um 13:57 zum Markt“). Für die Karrenliste.
    /// </summary>
    public bool WartetAufAbfahrt => !Unterwegs && Buchung is { } b && (!b.Losgefahren || StehtAmHandelsort && b.HaltBis is not null);

    /// <summary>Selbst gefahren: Die neue Buchung gilt, er wartet auf seine Abfahrt.</summary>
    internal void AufAbfahrtWarten() => _wareWartetSeit = null;

    /// <summary>
    /// Ein stehender Karren mit Buchung (am Betrieb oder Handelsort). Wahr: Für diese Minute ist alles getan. Falsch: Es gilt keine Buchung (mehr), die ihm
    /// die nächste Fahrt vorgibt.
    /// </summary>
    private bool AufBuchungWarten(Spielzeit zeit, Stadtwirtschaft w)
    {
        if (Buchung is not { } b) return false;
        if (!b.Losgefahren)
        {
            var stand = StandortBetrieb;
            StandortPruefen(w);
            // Standort verloren oder Wechsel zwischen selbst und automatisch: Die Buchung fällt weg, es wird neu entschieden.
            if (stand != StandortBetrieb || b.Automatisch != w.FaehrtAutomatisch(this))
            {
                w.Marktbuchungen.Streichen(this);
                Auftrag = null;
                return false;
            }
            if (zeit.VergangeneMinuten >= b.Abfahrt) GebuchtAbfahren(zeit, w);
            return true;
        }
        if (b.HaltBis is not { } bis) return false; // Halt ohne Ende
        if (zeit.VergangeneMinuten >= bis) GebuchtAbfahren(zeit, w);
        return true;
    }

    /// <summary>Nach dem Verweilen am Handelsort: die gebuchte Heimfahrt antreten, sie anfragen oder (ohne Buchung) gleich fahren.</summary>
    private void NachDemVerweilen(Spielzeit zeit, Stadtwirtschaft w)
    {
        if (Buchung is { OhneEnde: false } b)
        {
            VerweiltBis = b.Losgefahren ? b.HaltBis : b.Abfahrt;
            if (zeit.VergangeneMinuten >= VerweiltBis) GebuchtAbfahren(zeit, w);
            return;
        }
        if (w.RueckfahrtBrauchtBuchung(this))
        {
            w.MarktAnfragen(this, rueckfahrt: true); // er bleibt stehen, bis die Heimfahrt gebucht ist (noch in dieser Minute)
            return;
        }
        VerweiltBis = null;
        Zurueckfahren(zeit, w);
    }

    /// <summary>Die Heimfahrt von dort buchen, wo er steht (<see cref="Stadtwirtschaft.MarktAnfragen"/>).</summary>
    internal void RueckfahrtBuchen(Spielzeit zeit, Stadtwirtschaft w)
    {
        var suche = w.Marktbuchungen.Suchen(this, w.StandortZiel(this), Fahrziel.Betrieb(Heimat), zeit.VergangeneMinuten);
        if (suche.Buchung is not { } b)
        {
            // Kein Weg, den man buchen könnte: wie überall mit der Zeit ohne Strecke
            w.Marktbuchungen.Streichen(this);
            VerweiltBis = null;
            Abfahren(KarrenZustand.ZumBetrieb, StandortVon(w), Heimat, zeit, w);
            return;
        }
        w.Marktbuchungen.Eintragen(this, b);
        var ab = b.Losgefahren ? b.HaltBis!.Value : b.Abfahrt;
        if (VerweiltBis is not null) VerweiltBis = ab;
        if (ab <= zeit.VergangeneMinuten) GebuchtAbfahren(zeit, w);
    }

    /// <summary>
    /// Die Fahrt zum Handeln buchen (<see cref="Stadtwirtschaft.MarktAnfragen"/>); ein vorgemerkter Auftrag geht vor. Ohne freien Halt und ohne anderen
    /// Handelsort fragt er in der nächsten Minute neu.
    /// </summary>
    internal void HinfahrtBuchen(Spielzeit zeit, Stadtwirtschaft w)
    {
        if (Vormerkung is { } v)
        {
            Vormerkung = null;
            if (w.VorgemerktenAuftragStarten(this, v) || !SollLosfahren(zeit, w.Daten.Logistik)) return;
        }
        if (w.HinfahrtSuchen(this, zeit.VergangeneMinuten) is not var (ziel, suche)) return;
        if (suche.Buchung is not { } b)
        {
            if (Auftrag is null) Beladen(w.Daten.Logistik);
            Fahren(KarrenZustand.ZumMarkt, Heimat, null, zeit, w, ziel.Art == Fahrzielart.Hafen, ziel.Art == Fahrzielart.Markt ? ziel.Name : null);
            return;
        }
        w.Marktbuchungen.Eintragen(this, b);
        if (b.Abfahrt <= zeit.VergangeneMinuten) GebuchtAbfahren(zeit, w);
    }

    /// <summary>Losfahren nach der Buchung: vom Start oder, wenn er schon am Halt steht, von dort zum nächsten Ziel.</summary>
    internal void GebuchtAbfahren(Spielzeit zeit, Stadtwirtschaft w)
    {
        var b = Buchung!;
        var vomHalt = b.Losgefahren;
        var von = vomHalt || StehtAmHandelsort ? null : StandortVon(w) ?? Heimat;
        VerweiltBis = null;
        var ziel = b.Ziel;
        // Ziel der ersten Fahrt einer Buchung mit Halt ist der neue Platz, auch wenn die Heimfahrt schon gebucht ist
        if (!vomHalt && b.Halt is not null) ziel = Fahrziel.Markt(w.Marktring!.Platz.Kennung);
        b.Losgefahren = true;
        if (ziel.Art == Fahrzielart.Betrieb)
        {
            Fahren(KarrenZustand.ZumBetrieb, von, w.BetriebMitName(ziel.Name) ?? Heimat, zeit, w, gebucht: b, vomHalt: vomHalt);
            return;
        }
        if (b.Automatisch && von is not null && Auftrag is null) Beladen(w.Daten.Logistik); // der Verwalter belädt erst bei der Abfahrt
        Fahren(KarrenZustand.ZumMarkt, von, null, zeit, w, ziel.Art == Fahrzielart.Hafen, ziel.Art == Fahrzielart.Markt ? ziel.Name : null, b, vomHalt);
    }

    /// <summary>
    /// Eine gebuchte Fahrt übernimmt Ankunft und Wartezeiten aus der Buchung. Zurück: die reine Fahrzeit (ohne Warten an Tor und Brücke).
    /// </summary>
    private int FahrtAusBuchung(Marktbuchung b, bool vomHalt, Spielzeit zeit, Stadtwirtschaft w, Betrieb? von, Betrieb? nach)
    {
        Ankunft = vomHalt ? b.Daheim!.Value : b.Ankunft;
        var ab = vomHalt ? b.HaltBis!.Value : b.Abfahrt;
        (BrueckeWartenAb, BrueckeWartenBis) = vomHalt ? (b.BrueckeVon, b.BrueckeBis) : (null, null);
        // Torgeld wie überall: aus der Stadt ins Umland bei geschlossenem Tor. Aufgehalten wird eine gebuchte Fahrt nicht.
        if (von?.Ort != Arbeitsort.Umland && nach?.Ort == Arbeitsort.Umland) TorgeldZahlen(zeit, w);
        var warten = vomHalt ? (b.BrueckeBis ?? 0) - (b.BrueckeVon ?? 0) : (b.TorBis ?? 0) - (b.TorVon ?? 0);
        return (int)(Ankunft - ab - warten);
    }

    private void TorgeldZahlen(Spielzeit zeit, Stadtwirtschaft w)
    {
        if (w.Daten.Logistik.Tore is { } tore && tore.IstZu(zeit)) Heimat.TransportBuchen(tore.Torgeld);
    }

    /// <summary>Unterwegs mit Buchung: vor dem geschlossenen Tor wartet er ab dem Punkt, an dem seine Bahn davorsteht, bis er weiter muss.</summary>
    private void AmTorWarten(Spielzeit zeit)
    {
        if (Buchung is not { TorVon: { } von, TorBis: { } bis }) return;
        var jetzt = zeit.VergangeneMinuten;
        TorWartenBis = jetzt >= von && jetzt < bis ? bis : null;
    }

    /// <summary>
    /// Text für einen Karren, der auf seine gebuchte Abfahrt wartet oder am neuen Platz steht (null: der gewöhnliche Text gilt).
    /// </summary>
    private string? BuchungsText(Spielzeit zeit)
    {
        if (Buchung is not { } b) return null;
        var jetzt = zeit.VergangeneMinuten;
        if (b.Losgefahren)
        {
            if (!StehtAmHandelsort || b.HaltBis is not { } bis) return null;
            if (Zustand == KarrenZustand.ZumMarkt && LaedtBis is { } laedt && jetzt < laedt) return $"lädt am {Handelsort} (noch {Zahlenformat.Ganz(laedt - jetzt)} Min.)";
            return $"steht am {Handelsort}, fährt {Stadtwirtschaft.UmText(bis, jetzt)} {Stadtwirtschaft.WohinText(b.Ziel, this)}";
        }
        var ziel = b.Halt is null ? b.Ziel : new Fahrziel(Fahrzielart.Markt, "");
        var wann = $"fährt {Stadtwirtschaft.UmText(b.Abfahrt, jetzt)} {Stadtwirtschaft.WohinText(ziel, this)}";
        return StehtAmHandelsort ? $"steht am {Handelsort}, {wann}" : $"wartet, {wann}";
    }

    /// <summary>Automatisch am neuen Platz: Bis zu dieser Minute lädt er ab und auf, danach wartet er nur noch auf seine Abfahrt.</summary>
    internal long? LaedtBis { get; private set; }

    private void BuchungSichern(Speichern.KarrenStand s)
    {
        if (Karrennummer == 0) return;
        (s.Karrennummer, s.MarktKennung, s.LaedtBis) = (Karrennummer, MarktKennung, LaedtBis);
    }

    private void BuchungWiederherstellen(Speichern.KarrenStand s) => (Karrennummer, MarktKennung, LaedtBis) = (s.Karrennummer ?? 0, s.MarktKennung, s.LaedtBis);
}
