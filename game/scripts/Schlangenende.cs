using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace Reichsgilde;

/// <summary>
/// Stellt beim Beenden fest, ob in Godots Schlange niedriger Dringlichkeit noch etwas wartet oder läuft (Fenster.Beenden.cs). Godot verrät es nicht, darum
/// belegt eine Runde alle Plätze zugleich mit leeren Aufträgen: Jeder wartet, bis der letzte seinen Platz hat. Treffen sich alle, sind die älteren
/// Aufträge fertig, auch lang laufende. Was diese noch nachgereicht haben, steht dahinter und bremst die nächste Runde; fertig ist erst, wer zwei schnelle
/// Runden hintereinander schafft. Ohne Godot, damit ein Test es prüft.
/// </summary>
public sealed class Schlangenende
{
    /// <summary>So schnell (ms) muss eine Runde sein, damit sie als ruhig zählt.</summary>
    public const long Ruhig = 250;

    /// <summary>So viele ruhige Runden hintereinander.</summary>
    public const int Runden = 2;

    private readonly int _plaetze;
    private readonly Func<Action, long> _einreihen;
    private readonly Func<long, bool> _fertig;
    private readonly Action<long> _abholen;
    private readonly List<long> _offen = new(); // die einzige Stelle, an der die Kennungen stehen: jede wird genau einmal abgeholt
    private long _anfang;
    private int _ruhig;

    /// <param name="plaetze">Plätze für niedrige Dringlichkeit (<see cref="Plaetze"/>).</param>
    /// <param name="einreihen">Reiht einen Auftrag niedriger Dringlichkeit ein und nennt seine Kennung.</param>
    /// <param name="fertig">Ist der Auftrag mit dieser Kennung fertig?</param>
    /// <param name="abholen">Gibt einen fertigen Auftrag frei.</param>
    public Schlangenende(int plaetze, Func<Action, long> einreihen, Func<long, bool> fertig, Action<long> abholen) =>
        (_plaetze, _einreihen, _fertig, _abholen) = (plaetze, einreihen, fertig, abholen);

    /// <summary>Wie Godot (<c>WorkerThreadPool::init</c>): Anteil der Arbeitsfäden, abgerundet, mindestens einer.</summary>
    public static int Plaetze(int faeden, float anteil) => Math.Max(1, Math.Min((int)(faeden * anteil), faeden - 1));

    /// <summary>Verlangt neue ruhige Runden; eine angefangene läuft weiter.</summary>
    public void VonVorn() => _ruhig = 0;

    /// <summary>Ein Schritt, ohne zu warten. Wahr, sobald die Schlange leer ist.</summary>
    public bool Pruefen(long jetzt)
    {
        if (_ruhig >= Runden) return true;
        if (_offen.Count == 0)
        {
            _anfang = jetzt;
            var (da, alle) = (0, new ManualResetEventSlim());
            for (var i = 0; i < _plaetze; i++)
                _offen.Add(_einreihen(() =>
                {
                    // Der letzte gibt alle frei, nie der Hauptfaden: Der darf inzwischen selbst auf einen Auftrag warten
                    if (Interlocked.Increment(ref da) == _plaetze) alle.Set();
                    else alle.Wait();
                }));
            return false;
        }
        if (!_offen.All(_fertig)) return false;
        while (_offen.Count > 0)
        {
            var kennung = _offen[^1];
            _offen.RemoveAt(_offen.Count - 1);
            _abholen(kennung);
        }
        _ruhig = jetzt - _anfang <= Ruhig ? _ruhig + 1 : 0;
        return _ruhig >= Runden;
    }
}
