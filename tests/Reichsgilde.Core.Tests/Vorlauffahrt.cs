using System.Numerics;
using Reichsgilde;

/// <summary>
/// Ein Karren fährt Bild für Bild wie im Spiel (Stadtansicht.Karren.cs, Stadtansicht.Marktparken.cs): über den Kunibertswall zum Alten Markt und auf einen Stellplatz oder von dort heim.
/// Dazu sein Streifen und seine Vorausrechnung wie in Stadtansicht.Karrenausweichen.cs. Hilfsklasse für KarrenvorlaufTests, KarrenvorschauTests und KarrenausweichenTests.
/// </summary>
sealed class Vorlauffahrt
{
    internal static readonly Marktzufahrt Nord = Marktparkplaetze.AlterMarktNord;

    /// <summary>Der Weg des Betriebs am Kunibertswall in Köln: den Wall entlang, um die Ecke in die Rheingasse, zum Alten Markt.</summary>
    internal static readonly Vector2[] Weg =
        [new(-57.1f, -111.65f), new(-45, -119.5f), new(-34, -125.1f), new(-32.15f, -126.05f), new(-18.65f, -131.25f), new(-4.7f, -135), new(9.6f, -137.25f), new(24, -138), new(37, -138), new(37, -125.5f)];

    const float Spur = 0.9f;
    readonly float _laenge, _deichsel, _bis, _schnell, _spiel;
    readonly Func<float, (Vector2 Zug, Vector2 Kurs)> _bahn;
    readonly Vector2[] _weg;
    readonly Marktparkplatz? _platz;
    readonly bool _bekannt;

    internal string Typ { get; }
    internal bool Hin { get; }
    internal Gespannlauf Lauf { get; }
    internal Karrenvorlauf Vorlauf { get; }
    internal Parkfahrt? Parken { get; private set; }
    /// <summary>Stelle auf dem Weg, Meter je echter Sekunde im letzten Bild, gefahrene Meter.</summary>
    internal float Meter { get; private set; }
    internal float Tempo { get; private set; }
    internal float Gefahren { get; private set; }
    /// <summary>Er steht auf seinem Platz bzw. am Halt oder ist weit genug fort.</summary>
    internal bool AmZiel { get; private set; }
    internal string Name => $"{Typ} {(Hin ? "zum Markt" : "heim")}{(_platz is { } p ? " " + p.Name : "")}, Tempo {_spiel}";

    /// <param name="platz">Nummer des Stellplatzes; −1: Er hält auf der Straße bzw. fährt von dort los.</param>
    /// <param name="bekannt">Ist ihm der Platz schon auf der Straße zugeteilt? Sonst zählt bis zum Abzweig der hinterste.</param>
    internal Vorlauffahrt(string typ, bool hin, int platz, float spiel, bool bekannt = true)
        : this(typ, hin, Weg, typ switch { "Handkarren" => 0.83f, "Großer Pferdekarren" => 1.083f, _ => 0.667f }, spiel)
    {
        var anfahrt = new Marktanfahrt(Nord, Weg, Spur, typ);
        _bahn = m => anfahrt.Zugpunkt(m, Hin, _deichsel);
        (_bekannt, _platz) = (bekannt, platz < 0 ? null : Nord.Plaetze[platz]);
        _bis = hin ? _laenge - _deichsel - Marktparkplaetze.WartenVon(typ, anfahrt.Ecke) : _laenge - 95f;
        if (!hin && _platz is not null) Parken = Parkfahrt.Stehend(Nord, _platz, Lauf, 0);
        else Hinstellen(hin ? _laenge - _deichsel - 70f : _laenge + _deichsel - Marktparkplaetze.HeimVon(Nord, typ));
    }

    /// <summary>Er fährt auf der Mitte einer eigenen Straße, sein vorderer Drehpunkt ab <paramref name="meter"/>, mit <paramref name="faehrt"/> Metern je Sekunde bis an ihr Ende.</summary>
    internal Vorlauffahrt(string typ, Vector2[] weg, float meter, float faehrt, float spiel) : this(typ, true, weg, faehrt, spiel)
    {
        _bahn = m => Karrenblende.Zugpunkt(weg, _laenge, m, true, _deichsel, 0f);
        _bis = _laenge - _deichsel;
        Hinstellen(meter);
    }

    Vorlauffahrt(string typ, bool hin, Vector2[] weg, float faehrt, float spiel)
    {
        (Typ, Hin, _weg, _spiel, Lauf, Vorlauf, _bahn) = (typ, hin, weg, spiel, Wegbogen.Gespann(typ), new(typ), null!);
        (_deichsel, _schnell) = ((float)Lauf.Deichsel, faehrt * spiel);
        for (var i = 1; i < weg.Length; i++) _laenge += Vector2.Distance(weg[i - 1], weg[i]);
    }

    void Hinstellen(float meter)
    {
        Meter = meter;
        var (zug, kurs) = _bahn(meter);
        Lauf.Setzen(zug.X, zug.Y, kurs.X, kurs.Y);
    }

    /// <summary>Ein Bild weiter.</summary>
    internal void Weiter(float dt)
    {
        if (AmZiel) { Tempo = 0f; return; }
        if (Parken is { } p)
        {
            var fertig = p.Weiter(Lauf, dt * _spiel, 1, !Hin, true, 0);
            Tempo = (float)p.Tempo * _spiel;
            if (fertig) (Parken, Meter) = (null, _laenge - Nord.HeimVor + _deichsel);
            AmZiel = p.Phase == Parkphase.Stand;
        }
        else
        {
            var neu = Hin ? Math.Min(Meter + _schnell * dt, _bis) : Math.Max(Meter - _schnell * dt, _bis);
            Karrenblende.Ziehen(Lauf, _bahn, Meter, neu, dt * Math.Max(_schnell, 1f) * 2.5);
            (Tempo, Meter) = (Math.Abs(neu - Meter) / dt, neu);
            if (neu == _bis) { if (Hin && _platz is { } platz) Parken = Parkfahrt.Einfahren(Nord, platz); else AmZiel = true; }
        }
        Gefahren += Tempo * dt;
    }

    /// <summary>Was die Figuren von ihm sehen: sein Streifen (Stadtansicht.WagenstreifenDazu) und die Vorausrechnung.</summary>
    internal void Zeigen(Karrenausweichen.Streifen s, float dt)
    {
        s.Leeren();
        var (kasten, zug) = Marktparkraum.Huellen(Lauf, Typ);
        s.Teile.AddRange([kasten, zug]);
        s.Tempo = Tempo;
        var (kopf, halb) = (Karrenblende.Kopf(Typ, _deichsel), Karrenblende.Breite(Typ) / 2);
        const float stueck = Karrenausweichen.Stueck;
        if (Parken is null)
        {
            var hinterster = Marktparkplaetze.Einfahrt(Nord, Nord.Plaetze[^1]);
            for (var m = 0f; m < (Tempo < 0.05f ? 1f : 14f); m += stueck)
            {
                var weiter = Tempo * dt + m + stueck / 2;
                if (Hin && _platz is not null && kopf - _deichsel + weiter - (_bis - Meter) is var dahinter && dahinter > 0) Dazu(hinterster.Bei(dahinter), 0f);
                else
                {
                    var (ort, kurs) = _bahn(Meter + (Hin ? 1f : -1f) * (kopf + weiter));
                    Dazu((ort.X, ort.Y, kurs.X, kurs.Y), 0f);
                }
            }
        }
        else if (Parken.Rangiert)
            for (var m = 0f; m < 14f; m += stueck)
            {
                var weiter = Tempo * dt + m + stueck / 2;
                Dazu(Parken.Voraus(weiter), kopf - _deichsel);
                if (Parken.Voraus(weiter + 0.01) == Parken.Voraus(weiter)) break;
            }
        s.Umfassen((float)Lauf.VorneX, (float)Lauf.VorneZ);
        s.Vorlauf = Vorausrechnen(dt) ? Vorlauf : null;

        void Dazu((double X, double Z, double KursX, double KursZ) o, float voraus) =>
            s.Teile.Add(new((float)(o.X + o.KursX * voraus), (float)(o.Z + o.KursZ * voraus), (float)o.KursX, (float)o.KursZ, stueck / 2 + 0.1f, halb));
    }

    /// <summary>
    /// Führt die Vorausrechnung nach wie Stadtansicht.WagenVorausrechnen. Falsch: Er steht auf seinem Platz. Außerhalb des Bildes steht er auf der Straße gestreckt hinter dem Zugpunkt.
    /// </summary>
    internal bool Vorausrechnen(float dt, bool imBild = true)
    {
        if (Parken is { Rangiert: false }) return false;
        var strasse = new Fahrkennung(_weg, Hin, Spur);
        var (jetzt, danach) = Parken is { } p
            ? (Fahrstueck.Parken(p.Phase, p.Platz), p.Phase == Parkphase.Ausfahrt ? strasse : (Fahrkennung?)null)
            : (strasse, Hin && _platz is not null ? Fahrstueck.Parken(Parkphase.Einfahrt, _bekannt ? _platz : Nord.Plaetze[^1]) : null);
        if (!Vorlauf.Gilt(jetzt, danach)) Vorlauf.Beginnen(Stueck(jetzt), danach is { } d ? Stueck(d) : null);
        else if (Tempo < Karrenausweichen.Steht && Vorlauf.Zahl == Karrenvorlauf.Lagen) return true;
        var lauf = Lauf;
        if (!imBild) (lauf = Wegbogen.Gespann(Typ)).Setzen(Lauf.ZugX, Lauf.ZugZ, Lauf.KursX, Lauf.KursZ);
        Vorlauf.Nachfuehren(lauf, Parken is { } q ? (float)q.Meter : Meter, Tempo, _schnell, _spiel, dt, imBild);
        return true;

        Fahrstueck Stueck(in Fahrkennung k) => k.Phase is { } phase ? Fahrstueck.Parken(Nord, phase, k.Platz!) : new(k, Hin ? 0f : _laenge + _deichsel - Nord.HeimVor, _bis, _bahn);
    }
}
