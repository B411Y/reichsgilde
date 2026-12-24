using System.Numerics;
using System.Runtime.CompilerServices;

namespace Reichsgilde;

/// <summary>
/// Merkt sich je Weg die letzten Meter vor den Stellplätzen (<see cref="Marktanfahrt"/>), auch nach Karrenart und Spur: Hand- und Pferdekarren eines Betriebs fahren denselben Weg,
/// aber auf verschiedenen Spuren. Ein Wagen auf der Bahn des anderen spränge beim Einparken zur Seite und drehte auf der Stelle.
/// </summary>
internal sealed class Anfahrtspeicher<TWeg>(Func<TWeg, Vector2[]> punkte) where TWeg : class
{
    private readonly ConditionalWeakTable<TWeg, Dictionary<(string Typ, float Spur, bool Fort), Marktanfahrt?>> _merker = new();

    /// <summary>Die Anfahrt am Ende dieses Weges; <paramref name="fort"/>: die Abfahrt an seinem Anfang, gerechnet mit dem umgedrehten Weg. null: Dort liegen keine Stellplätze.</summary>
    public Marktanfahrt? Von(TWeg weg, string typ, float spur, bool fort = false)
    {
        var arten = _merker.GetOrCreateValue(weg);
        if (arten.TryGetValue((typ, spur, fort), out var a)) return a;
        var linie = fort ? punkte(weg).Reverse().ToArray() : punkte(weg);
        return arten[(typ, spur, fort)] = Marktparkplaetze.Strasse(linie) is { } z ? new Marktanfahrt(z, linie, spur, typ) : null;
    }
}

/// <summary>Was sich ein Wagen in der Schlange vor den Stellplätzen merkt.</summary>
internal sealed class Schlangenstand
{
    /// <summary>Er blendet dort aus, wo er steht.</summary>
    public bool Kehrt { get; set; }
    /// <summary>Ein Pferdekarren (ohne Stellplatz): seit welcher Minute er vorn am Abzweig hält.</summary>
    public double? Seit { get; set; }
    /// <summary>Die Fahrt, bei der er dort für andere Platz gemacht hat; er wartet verborgen, bis die Straße frei ist.</summary>
    public int Geraeumt { get; set; } = -1;
    /// <summary>Seine Fahrt von einem anderen Betrieb endete in der Schlange (<see cref="Marktschlange.Sonder{T}"/>): Fährt er heim, erscheint er auf der Gegenspur erst, wenn dort Platz ist.</summary>
    public bool Aus { get; set; }
}

/// <summary>
/// Was ein Wagen tut, der vor den Stellplätzen am Marktrand steht und nicht (mehr) auf einen Platz kommt: ohne Godot, damit die Tests dieselben Entscheidungen prüfen wie das Spiel
/// (<c>Stadtansicht.Marktparken.cs</c>). Wer die Straße wann haben darf, sagt <see cref="Marktsteuerung{T}"/>.
/// </summary>
internal static class Marktschlange
{
    /// <summary>Was aus einer Fahrt wird, die von einem anderen Betrieb hierher führte.</summary>
    internal enum Sonderende
    {
        /// <summary>Er fährt oder wartet weiter.</summary>
        Weiter,
        /// <summary>Ein Pferdekarren ist angekommen: Ab jetzt gehört er wieder auf den gewohnten Weg seines Betriebs.</summary>
        Uebergeben,
        /// <summary>Er bekommt keinen Platz, und der Kern hat ihn schon weitergeschickt: Er blendet aus, die Fahrt ist zu Ende.</summary>
        Ausblenden,
    }

    /// <summary>
    /// Alle Plätze bleiben besetzt, und der Kern hat den Wartenden schon fortgeschickt (<see cref="Marktsteuerung{T}.KehrtUm"/>): Er blendet aus, wo er steht, gibt die Schlange frei und
    /// blendet daneben auf der Gegenspur ein; von dort fährt er heim. Muss er stattdessen auf eine Sonderfahrt, übernimmt die, sobald er verborgen ist. null: nichts zu tun.
    /// So fährt auch ein Pferdekarren heim, der vorn am Abzweig hielt (er hat keinen Stellplatz, <see cref="Marktsteuerung{T}.MachtFrei"/>). Soll er nach dem Kern noch am Markt bleiben,
    /// während ein anderer durch will, wartet er verborgen und blendet an derselben Stelle wieder ein, sobald keiner mehr durch will (<see cref="Marktsteuerung{T}.Zurueck"/>).
    /// </summary>
    /// <param name="kernHeim">Hat der Kern ihn schon heimgeschickt?</param>
    internal static Bildschrittergebnis? Umkehren<T>(Marktsteuerung<T> steuerung, T ich, Schlangenstand w, Bildfahrt fahrt, string typ, Marktanfahrt anfahrt, bool kernHeim, in Fahrbild bild,
        float deichsel, double jetzt, double verweilen) where T : class
    {
        var (ohnePlatz, laenge, warten) = (!Marktparkplaetze.HatPlatz(typ), bild.Laenge, Marktparkplaetze.WartenVon(typ, anfahrt.Ecke));
        if (fahrt.Phase == Karrenphase.Halt && (ohnePlatz || w.Aus))
        {
            (w.Kehrt, w.Seit) = (false, null);
            if (!kernHeim)
                return ohnePlatz && w.Geraeumt == fahrt.Fahrt && !bild.Pause && steuerung.Zurueck(ich, new(null, 0, true, warten, null, typ, anfahrt.Ganz(true, warten), anfahrt.Ecke))
                    ? new(new(Karrenphase.Hin, fahrt.Fahrt, laenge - warten - deichsel, 0.01f), bild.BereichHin, true, true) : null;
            var ort = steuerung.HeimPlatz(ich, typ, anfahrt.Ausholen);
            if (bild.Pause || !steuerung.KehreFrei(ich, ort, typ)) return new(fahrt, bild.BereichHin, false, true);
            w.Aus = false;
            return new(new(Karrenphase.Heim, fahrt.Fahrt, laenge - ort + deichsel, 0.01f), bild.BereichHeim, true, true);
        }
        w.Aus = false;
        if (fahrt.Phase != Karrenphase.Hin) { (w.Kehrt, w.Seit) = (false, null); return null; }
        var vorEnde = laenge - deichsel - fahrt.Meter;
        var steht = fahrt.Deckkraft >= 1f && bild.Schranke is { } s && fahrt.Meter >= s - 0.05f && vorEnde < Marktanfahrt.WechselAb;
        w.Seit = ohnePlatz && steht && vorEnde <= warten + 0.1f ? w.Seit ?? jetzt : null;
        if (w.Geraeumt == fahrt.Fahrt) verweilen = 0; // er hat seinen Halt schon gezeigt
        if (!w.Kehrt && !(steht && (w.Seit is { } seit ? steuerung.MachtFrei(ich, typ, seit, jetzt, verweilen) : steuerung.KehrtUm(ich)))) return null;
        w.Kehrt = true;
        if (fahrt.Deckkraft > 0f) return new(fahrt with { Deckkraft = Karrenblende.Schritt(fahrt.Deckkraft, false, bild.Sekunden, false) }, bild.BereichHin, false, false);
        if (ohnePlatz && !kernHeim)
        {
            w.Kehrt = false;
            w.Geraeumt = fahrt.Fahrt;
            return new(new(Karrenphase.Halt, fahrt.Fahrt, Karrenblende.Halt(typ, laenge), 0f), bild.BereichHin, false, true);
        }
        vorEnde = Math.Max(anfahrt.Zufahrt.HeimVor, vorEnde);
        if (ohnePlatz) vorEnde = steuerung.HeimPlatz(ich, typ, anfahrt.Ausholen, vorEnde);
        if (bild.Pause || !steuerung.KehreFrei(ich, vorEnde, typ)) return new(fahrt, bild.BereichHin, false, true);
        w.Kehrt = false;
        return new(new(Karrenphase.Heim, fahrt.Fahrt, laenge - vorEnde + deichsel, 0.01f), bild.BereichHeim, true, true);
    }

    /// <summary>
    /// Nach der Straße: Wer unbeobachtet ankommt, geladen wurde oder am Markt keinen freien Platz fand, steht in der Schlange vor dem Vorfeld, nie auf einem anderen. Unverändert, wenn er
    /// dort nicht hingehört.
    /// </summary>
    /// <param name="amMarkt">Hat der Kern ihn am Markt?</param>
    /// <param name="gesetzt">Keiner sieht hin (oder das Spiel ist gerade geladen).</param>
    internal static Bildfahrt Einreihen<T>(Marktsteuerung<T> steuerung, T ich, Schlangenstand w, Bildfahrt fahrt, string typ, Vector2[] weg, float von, float laenge, float deichsel, bool amMarkt,
        bool gesetzt) where T : class
    {
        var wartet = fahrt.Phase == Karrenphase.Halt && fahrt.Deckkraft <= 0f && amMarkt; // im Kern da, aber alle Plätze besetzt
        if (wartet && !gesetzt && w.Geraeumt == fahrt.Fahrt) return fahrt; // er hat vorn für andere Platz gemacht und kommt dorthin zurück (Umkehren)
        if (!wartet && !(gesetzt && fahrt.Phase == Karrenphase.Hin && fahrt.Deckkraft > 0f)) return fahrt;
        var vorher = wartet ? 0f : laenge - fahrt.Meter - deichsel;
        if (vorher > 100f) return fahrt;
        var vorEnde = steuerung.Einreihen(ich, vorher, weg, typ);
        return vorEnde <= vorher ? fahrt : new(Karrenphase.Hin, fahrt.Fahrt, Math.Max(von + 0.02f, laenge - vorEnde - deichsel), gesetzt ? 1f : 0.01f);
    }

    /// <summary>
    /// Ein Wagen kommt von einem anderen Betrieb und steht in der Schlange. Der Kern wartet nicht auf das Bild: Hat er ihn inzwischen weitergeschickt und gibt es hier keinen Platz für ihn
    /// (Pferdekarren nach ihrem Halt vorn; jeder, wenn auf allen Plätzen Dauerparker stehen), blendet er aus und gibt die Straße frei. Sonst hinge er dort für immer.
    /// </summary>
    /// <param name="vorEnde">Meter seines Zugpunkts vor dem Ende, <paramref name="grenze"/>: So weit darf er gerade.</param>
    /// <param name="ecke">Führt sein Weg kurz vor dem Markt um eine scharfe Ecke (<see cref="Marktanfahrt.Ecke"/>)?</param>
    /// <param name="faehrt">Ist der Kern noch auf dieser Fahrt?</param>
    /// <param name="fort">Hat der Kern ihn von hier schon zu einem anderen Ziel als seinem Betrieb geschickt?</param>
    internal static Sonderende Sonder<T>(Marktsteuerung<T> steuerung, T ich, Schlangenstand w, Bildfahrt fahrt, string typ, float vorEnde, float grenze, bool ecke, bool faehrt, bool fort, double jetzt,
        double verweilen) where T : class
    {
        if (w.Kehrt) return Sonderende.Ausblenden;
        var steht = fahrt.Phase == Karrenphase.Hin && fahrt.Deckkraft >= 1f && vorEnde <= grenze + 0.05f && vorEnde < Marktanfahrt.WechselAb;
        var vorn = steht && !Marktparkplaetze.HatPlatz(typ) && vorEnde <= Marktparkplaetze.WartenVon(typ, ecke) + 0.02f;
        w.Seit = vorn ? w.Seit ?? jetzt : null;
        if (!steht || faehrt) return Sonderende.Weiter;
        if (vorn && !fort) return Sonderende.Uebergeben;
        if (!(w.Seit is { } seit ? jetzt - seit >= verweilen : steuerung.KehrtUm(ich, fort))) return Sonderende.Weiter;
        w.Kehrt = true;
        return Sonderende.Ausblenden;
    }

    /// <summary>Ein Bild dieses Ausblendens; zuletzt steht der Wagen verborgen am Ziel, und die nächste Fahrt des Kerns kann beginnen.</summary>
    internal static Bildschrittergebnis SonderAusblenden(Schlangenstand w, Bildfahrt fahrt, string typ, in Fahrbild bild)
    {
        var deck = Karrenblende.Schritt(fahrt.Deckkraft, false, bild.Sekunden, false);
        if (deck > 0f) return new(fahrt with { Deckkraft = deck }, bild.BereichHin, false, false);
        (w.Kehrt, w.Seit, w.Aus) = (false, null, true);
        return new(new(Karrenphase.Halt, fahrt.Fahrt, Karrenblende.Halt(typ, bild.Laenge), 0f), bild.BereichHin, false, true);
    }
}
