using Godot;

namespace Reichsgilde;

/// <summary>
/// Die Klänge am Würfeltisch (Nutzer, WU-26): hört auf die Ereignisse der <see cref="WuerfelBuehne"/> und spielt zu jeder Stelle eine ihrer Aufnahmen über den
/// <see cref="KlangDienst"/> (Bus „Effekte“). Noch liegen keine Aufnahmen da, alles bleibt stumm; wie sie heißen müssen, steht in <see cref="KlangWuerfelModell"/>.
/// Ungleich laute Aufnahmen gleicht <c>daten/klang_lautheit.json</c> an, wie bei der Oberfläche.
///   • Schütteln: jedes Klappern der Würfel im Becher, so stark, wie die Hand ihn bewegt,
///   • Aufschlag auf Leder oder Holz: jeder Stoß jedes Würfels aus der aufgezeichneten Bahn, Stärke aus der Physik,
///   • Becher absetzen, Kerze anzünden, und solange sie brennt, ab und zu ein leises Knistern.
/// Startoption <c>--klangspur=1</c>: schreibt jede Stelle mit Zeit, Stärke und Pegel ins Protokoll, auch ohne Aufnahme.
/// </summary>
public sealed partial class KlangWuerfel : Node
{
    private static readonly bool Spur = OS.GetCmdlineUserArgs().Contains("--klangspur=1");

    private readonly WuerfelBuehne _buehne;
    private readonly Dictionary<Tischklang, (AudioStream Ton, float Db)[]> _aufnahmen = new();
    private readonly Dictionary<Tischklang, double> _zuletzt = new();
    private readonly Dictionary<Tischklang, int> _nummer = new();
    private readonly Random _zufall = new(); // nur Darstellung
    private double _zeit, _knistern = KlangWuerfelModell.Knisterpause(0.5);

    public KlangWuerfel(WuerfelBuehne buehne)
    {
        _buehne = buehne;
        buehne.Klappern += staerke => Spielen(Tischklang.Schuetteln, staerke);
        buehne.Aufschlag += (staerke, holz) => Spielen(holz ? Tischklang.AufschlagHolz : Tischklang.AufschlagLeder, staerke);
        buehne.Abgesetzt += () => Spielen(Tischklang.BecherAbsetzen, 1);
        buehne.Angezuendet += () => Spielen(Tischklang.KerzeAnzuenden, 1);
    }

    public override void _Process(double delta)
    {
        _zeit += delta;
        if (_buehne.Kerzenhelle < 0.99f || (_knistern -= delta) > 0) return;
        _knistern = KlangWuerfelModell.Knisterpause(_zufall.NextDouble());
        Spielen(Tischklang.Knistern, 0.5f + 0.5f * _zufall.NextSingle());
    }

    private void Spielen(Tischklang klang, float staerke)
    {
        if (_zuletzt.TryGetValue(klang, out var davor) && _zeit - davor < KlangWuerfelModell.Sperre(klang)) return;
        _zuletzt[klang] = _zeit;
        if (!_aufnahmen.TryGetValue(klang, out var liste))
            _aufnahmen[klang] = liste = KlangWuerfelModell.Dateien(klang, pfad => ResourceLoader.Exists(pfad)).Select(pfad => (GD.Load<AudioStream>(pfad), KlangOberflaeche.Angleichung(pfad.GetFile().GetBaseName()))).ToArray();
        var (db, hoehe) = KlangWuerfelModell.Pegel(klang, staerke);
        if (Spur) GD.Print(FormattableString.Invariant($"[wuerfelklang] {_zeit:0.000} s {KlangWuerfelModell.Name(klang)}: Stärke {staerke:0.00}, {db:0.0} dB, {liste.Length} Aufnahmen"));
        if (liste.Length == 0) return;
        // Reihum mit Zufall, nie zweimal dieselbe hintereinander; dazu eine Spur Streuung, damit sich nichts abnutzt
        var nummer = _nummer[klang] = (_nummer.GetValueOrDefault(klang) + _zufall.Next(1, Math.Max(2, liste.Length))) % liste.Length;
        KlangDienst.OberflaecheSpielen(liste[nummer].Ton, db + liste[nummer].Db + 2 * _zufall.NextSingle() - 1, hoehe * (0.97f + 0.06f * _zufall.NextSingle()), KlangOberflaeche.HoechstDb, KlangDienst.BusEffekte);
    }
}
