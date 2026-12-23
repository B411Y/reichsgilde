using Godot;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Karren parken sichtbar am Marktrand (Teil der <c>partial class Stadtansicht</c>; Nutzer, 23.12.2026). Pilot: Handkarren am Alten Markt, Zufahrt aus Norden.
/// Bis zum Wartepunkt vor dem Markt fährt <see cref="Karrenblende.Fahren"/> wie immer; dort übernimmt <see cref="Parkfahrt"/>: vorwärts in den Platz, sichtbar stehen,
/// vorwärts zurück auf die Straße. Es rangiert immer nur einer, die anderen warten sichtbar. Welcher Platz, sagt <see cref="Marktvergabe{T}"/> allein nach dem Kern.
/// </summary>
public partial class Stadtansicht
{
    private readonly Dictionary<Marktzufahrt, Marktvergabe<Karren>> _marktvergabe = new();
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<Vector3[], Anfahrtmerker> _marktanfahrten = new();
    private sealed record Anfahrtmerker(Marktanfahrt? Anfahrt);

    /// <summary>Die letzten Meter dieses Weges vor den Stellplätzen; null, wenn es an seinem Ende für diese Karrenart keine gibt.</summary>
    private Marktanfahrt? MarktanfahrtVon(Vector3[] weg, string typ, float spur)
    {
        if (typ != "Handkarren") return null; // Pilot
        if (!_marktanfahrten.TryGetValue(weg, out var m))
        {
            var punkte = KarrenWeg2D(weg);
            _marktanfahrten.Add(weg, m = new(Marktparkplaetze.Zufahrt(punkte, typ) is { } z ? new Marktanfahrt(z, punkte, spur) : null));
        }
        return m.Anfahrt;
    }

    /// <summary>Einmal je Bild vor den Karren: meldet alle, die der Kern zum Markt geschickt hat (auch die außerhalb des Bildes), und vergibt die Plätze.</summary>
    private void MarktplaetzeVergeben(Stadtwirtschaft w, double jetzt)
    {
        if (_begehbar is null) return;
        foreach (var (betrieb, ansicht) in _betriebe)
            for (var i = 0; i < betrieb.Karren.Count; i++)
            {
                var k = betrieb.Karren[i];
                if (k.Typ != "Handkarren" || k.Zustand is not (KarrenZustand.ZumMarkt or KarrenZustand.AmMarkt or KarrenZustand.ZumBetrieb) || k.ZielHafen) continue;
                if (KarrenIstSonder(k, w) || MarktanfahrtVon(KarrenWeg(ansicht), k.Typ, KarrenSpurVon(ansicht))?.Zufahrt is not { } zufahrt) continue;
                if (!_marktvergabe.TryGetValue(zufahrt, out var vergabe)) _marktvergabe[zufahrt] = vergabe = new(zufahrt.Plaetze.Length);
                if (k.Zustand == KarrenZustand.ZumMarkt) vergabe.Anmelden(k, k.Ankunft, $"{betrieb.Name}|{k.Name}|{i:000}");
                vergabe.Halten(k, k.Zustand == KarrenZustand.AmMarkt, jetzt);
            }
        foreach (var vergabe in _marktvergabe.Values)
        {
            vergabe.Aufraeumen(k => k.Heimat.Karren.Contains(k), jetzt);
            vergabe.Vergeben(jetzt, w.Daten.Logistik.VerweilenMinuten);
        }
    }

    private IEnumerable<KarrenAnsicht> GezeigteKarren() => _karren.Values.Concat(_karrenAbschied.Select(a => a.Bild));

    /// <summary>Wo der Zugpunkt eines sichtbaren Wagens auf dieser Zufahrt gerade ist: Meter vor dem Ende des Weges; null, wenn er nicht dort fährt oder schon parkt.</summary>
    private float? MarktVorEnde(Marktzufahrt z, KarrenAnsicht a, Karrenphase phase)
    {
        if (a.Parken is not null || a.Sonder || a.Deckkraft <= 0f || a.Fahrt.Phase != phase || a.WegRef is not { } weg || MarktanfahrtVon(weg, a.Typ, a.Spur)?.Zufahrt != z) return null;
        var deichsel = (float)(a.Lauf?.Deichsel ?? 0);
        return WegLaenge(weg) - (a.Meter + (phase == Karrenphase.Hin ? deichsel : -deichsel));
    }

    /// <summary>Rangiert an dieser Zufahrt gerade ein anderer? Beim Einfahren zählt auch, wer eben erst auf die Straße zurückgekehrt ist und den Abzweig noch versperrt,
    /// beim Ausfahren, wer gerade durch die Ecke auf den Abzweig zufährt.</summary>
    private bool MarktRangiert(Marktzufahrt z, KarrenAnsicht ich, bool einfahren) => GezeigteKarren().Any(a => a != ich && (a.Parken is { } p
        ? p.Zufahrt == z && p.Rangiert
        : einfahren ? MarktVorEnde(z, a, Karrenphase.Heim) < z.HeimVor + ParkNachlauf
        : MarktVorEnde(z, a, Karrenphase.Hin) is { } vor && vor < Marktparkplaetze.VorfeldVor - 0.1f && vor > Marktparkplaetze.WartenVor + 0.1f));

    /// <summary>Darf ein Ankommender ins Vorfeld (durch die Ecke bis zum Abzweig)? Nur, wenn dort kein anderer Ankommender ist und keiner herausfährt.</summary>
    private bool MarktVorfeldFrei(Marktzufahrt z, KarrenAnsicht ich) => !GezeigteKarren().Any(a => a != ich && (a.Parken is { } p
        ? p.Zufahrt == z && p.Phase == Parkphase.Ausfahrt
        : MarktVorEnde(z, a, Karrenphase.Hin) < Marktparkplaetze.VorfeldVor - 0.1f || MarktVorEnde(z, a, Karrenphase.Heim) < Marktparkplaetze.VorfeldVor + 6f));

    /// <summary>So viele Meter fährt ein Heimkehrer, bevor der Nächste einbiegen darf.</summary>
    private const float ParkNachlauf = 5f;

    private bool MarktplatzBelegt(Marktzufahrt z, Marktparkplatz p, KarrenAnsicht ich) => GezeigteKarren().Any(a => a != ich && a.Parken is { } q && q.Zufahrt == z && q.Platz == p);

    /// <summary>Der Platz, den die Vergabe diesem Wagen gibt, wenn dort im Bild keiner mehr steht.</summary>
    private Marktparkplatz? FreierPlatz(Marktzufahrt z, Karren karren, KarrenAnsicht k) =>
        _marktvergabe.TryGetValue(z, out var v) && v.Platz(karren) is { } nummer && z.Plaetze[nummer] is var platz && !MarktplatzBelegt(z, platz, k) ? platz : null;

    /// <summary>Bis zu dieser Stelle (Meter) darf ein Ankommender jetzt fahren: bis vor die Ecke, wenn das Vorfeld nicht frei ist, sonst bis zum Abzweig.</summary>
    private float ParkGrenze(Marktzufahrt z, KarrenAnsicht k, float laenge, float deichsel)
    {
        var ecke = ParkEckeMeter(laenge, deichsel);
        return k.Meter <= ecke + 0.02f && !MarktVorfeldFrei(z, k) ? ecke : ParkWarteMeter(laenge, deichsel);
    }

    /// <summary>Wartepunkt vor der Ecke als Stelle (Meter) auf dem Weg.</summary>
    private static float ParkEckeMeter(float laenge, float deichsel) => laenge - Marktparkplaetze.VorfeldVor - deichsel;

    /// <summary>Wartepunkt am Abzweig als Stelle (Meter) auf dem Weg.</summary>
    private static float ParkWarteMeter(float laenge, float deichsel) => laenge - Marktparkplaetze.WartenVor - deichsel;

    /// <summary>
    /// Ein Bild eines Wagens, der parkt oder dem Kern nach am Markt steht. Wahr: Er ist gesetzt, die Straße ist nicht dran. Falsch: Er fährt (wieder) auf der Straße.
    /// </summary>
    private bool KarrenParken(Karren karren, KarrenAnsicht k, Karrenzug zug, Marktzufahrt z, Gespannlauf lauf, float laenge, float haltM, bool gesetzt, double jetzt, double delta)
    {
        var sim = _simulation!;
        var amMarkt = zug.Etappe == Etappe.Markt;
        if (gesetzt) // keiner sieht hin: Es gilt der Kern
        {
            if (!amMarkt || FreierPlatz(z, karren, k) is not { } platz) { k.Parken = null; return false; }
            if (k.Parken is not { Phase: Parkphase.Stand } steht || steht.Platz != platz) k.Parken = Parkfahrt.Stehend(z, platz, lauf, Math.Min(jetzt, karren.Ankunft));
            k.Fahrt = new(Karrenphase.Halt, zug.Fahrt, haltM, 1f);
            k.Geschwindigkeit = 0f;
            KarrenLaufZeigen(k, lauf);
            return true;
        }
        if (k.Parken is not { } p) return false;
        var sekunden = sim.Takt.IstPausiert ? 0 : delta * sim.Takt.Tempo;
        var heim = zug.Fahrt > k.Fahrt.Fahrt || zug.Etappe is Etappe.Zurueck or Etappe.Hof;
        var verweilen = _wirtschaft?.Daten.Logistik.VerweilenMinuten ?? 0;
        var fertig = p.Weiter(lauf, sekunden, jetzt, heim, p.Phase != Parkphase.Stand || !MarktRangiert(z, k, false), verweilen);
        k.Geschwindigkeit = sekunden > 0 ? (float)Math.Min(p.Tempo * sim.Takt.Tempo, KarrenMaxTempo) : 0f;
        k.Fahrt = p.Phase switch
        {
            Parkphase.Einfahrt => new(Karrenphase.Hin, k.Fahrt.Fahrt, haltM, 1f), // für die Folgeregel und die Ladung ist er noch auf der Hinfahrt
            Parkphase.Stand => new(Karrenphase.Halt, k.Fahrt.Fahrt, haltM, 1f),
            // Beim Ausfahren zählt er für die Folgeregel am Halt, also hinter allen, die schon auf der Straße sind; erst auf der Straße hat er seine Stelle
            _ => new(Karrenphase.Heim, k.Fahrt.Fahrt, fertig ? Math.Min(haltM, laenge - z.HeimVor + (float)lauf.Deichsel) : haltM, 1f),
        };
        if (fertig) k.Parken = null; // ab dem nächsten Bild fährt er auf der Straße weiter, an derselben Stelle
        KarrenLaufZeigen(k, lauf);
        return true;
    }

    /// <summary>Nach der Straße: Steht der Wagen am Wartepunkt, hat er einen Platz und rangiert keiner, beginnt die Einfahrt.</summary>
    private void KarrenEinparken(Karren karren, KarrenAnsicht k, Marktzufahrt z, float warteM, float eckeM, bool gesetzt)
    {
        if (k.Fahrt.Phase != Karrenphase.Hin || k.Deckkraft <= 0f) return;
        if (gesetzt && k.Meter > eckeM) k.Fahrt = k.Fahrt with { Meter = eckeM }; // keiner sieht hin und der Kern ist schon weiter: Ins Vorfeld fahren sie auch dann einzeln
        if (k.Deckkraft < 1f || k.Meter < warteM - 0.02f || gesetzt) return;
        if (FreierPlatz(z, karren, k) is { } platz && !MarktRangiert(z, k, true)) k.Parken = Parkfahrt.Einfahren(z, platz);
    }

    // ── Messung für den Film (--parkmessung=1) ──
    private static readonly bool ParkMessung = OS.GetCmdlineUserArgs().Contains("--parkmessung=1");
    private readonly Dictionary<KarrenAnsicht, string> _parkGemeldet = new();

    private void KarrenParkMelden(KarrenAnsicht k, double jetzt)
    {
        var stand = k.Parken is { } p ? $"{p.Phase} {p.Platz.Name}" : $"{k.Fahrt.Phase}";
        if (_parkGemeldet.GetValueOrDefault(k) == stand) return;
        _parkGemeldet[k] = stand;
        GD.Print(FormattableString.Invariant($"[parken] {k.KlangName}: {stand}, Minute {jetzt:0.0}, Zugpunkt {k.Lauf?.ZugX:0.00}/{k.Lauf?.ZugZ:0.00}, Deckkraft {k.Deckkraft:0.00}"));
    }
}
