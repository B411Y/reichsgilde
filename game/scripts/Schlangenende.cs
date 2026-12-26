using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;

namespace Reichsgilde;

/// <summary>
/// Schätzt beim Beenden, ob in Godots Schlange niedriger Dringlichkeit noch etwas wartet (Fenster.Beenden.cs). Godot verrät es nicht, darum belegt eine
/// Runde alle Plätze zugleich mit leeren Aufträgen (Markern): Jeder wartet, bis der letzte seinen Platz hat. Zwei schnelle Runden hintereinander gelten
/// als ruhig. Das ist kein Beweis: Aufträge, die im falschen Augenblick neue nachreichen, bleiben unbemerkt. Ohne Godot, damit ein Test es prüft.
/// </summary>
public sealed class Schlangenende
{
    /// <summary>So schnell (ms) müssen alle Marker einer Runde in den Arbeitsfäden angekommen sein, damit sie als ruhig zählt.</summary>
    public const long Ruhig = 250;

    /// <summary>So viele ruhige Runden hintereinander.</summary>
    public const int Runden = 2;

    /// <summary>Nach so vielen vollständigen Runden ist Schluss, auch wenn es nie ruhig wurde.</summary>
    public const int Hoechstens = 10;

    private readonly int _plaetze;
    private readonly Func<Action, long> _einreihen;
    private readonly Func<long, bool> _fertig;
    private readonly Action<long> _abholen;
    private readonly List<long> _offen = new(); // die einzige Stelle, an der die Kennungen stehen: jede wird genau einmal abgeholt
    private long _anfang, _angekommen; // Stopwatch: läuft gleichmäßig und gilt in allen Fäden
    private int _ruhig, _gelaufen;

    /// <param name="plaetze">Plätze für niedrige Dringlichkeit (<see cref="Plaetze"/>).</param>
    /// <param name="einreihen">Reiht einen Auftrag niedriger Dringlichkeit ein und nennt seine Kennung (negativ = nicht eingereiht).</param>
    /// <param name="fertig">Ist der Auftrag mit dieser Kennung fertig?</param>
    /// <param name="abholen">Gibt einen fertigen Auftrag frei.</param>
    public Schlangenende(int plaetze, Func<Action, long> einreihen, Func<long, bool> fertig, Action<long> abholen) =>
        (_plaetze, _einreihen, _fertig, _abholen) = (plaetze, einreihen, fertig, abholen);

    /// <summary>Wie Godot (<c>WorkerThreadPool::init</c>): Anteil der Arbeitsfäden, abgerundet, mindestens einer.</summary>
    public static int Plaetze(int faeden, float anteil) => Math.Max(1, Math.Min((int)(faeden * anteil), faeden - 1));

    /// <summary>Gesetzt, wenn sich ein Marker nicht einreihen ließ: Dann wird nicht weiter geprüft.</summary>
    public Exception? Fehler { get; private set; }

    private bool Schluss => Fehler is not null || _ruhig >= Runden || _gelaufen >= Hoechstens;

    /// <summary>Verlangt neue Runden; eine angefangene läuft weiter.</summary>
    public void VonVorn() => (_ruhig, _gelaufen) = (0, 0);

    /// <summary>Ein Schritt, ohne zu warten; wie oft gefragt wird, ist gleich. Wahr, sobald Schluss ist, nie solange noch ein Marker aussteht.</summary>
    public bool Pruefen()
    {
        if (_offen.Count == 0)
        {
            if (Schluss) return true;
            RundeAnfangen();
            return false;
        }
        if (!_offen.All(_fertig)) return false;
        while (_offen.Count > 0)
        {
            var kennung = _offen[^1];
            _offen.RemoveAt(_offen.Count - 1);
            _abholen(kennung);
        }
        _gelaufen++;
        _ruhig = Stopwatch.GetElapsedTime(_anfang, Volatile.Read(ref _angekommen)).TotalMilliseconds <= Ruhig ? _ruhig + 1 : 0;
        return Schluss;
    }

    private void RundeAnfangen()
    {
        var (da, alle) = (0, new ManualResetEventSlim());
        _anfang = Stopwatch.GetTimestamp();
        try
        {
            for (var i = 0; i < _plaetze; i++)
            {
                var kennung = _einreihen(() =>
                {
                    // Der letzte gibt alle frei, nie der Hauptfaden: Der darf inzwischen selbst auf einen Auftrag warten
                    if (Interlocked.Increment(ref da) < _plaetze) { alle.Wait(); return; }
                    Volatile.Write(ref _angekommen, Stopwatch.GetTimestamp());
                    alle.Set();
                });
                if (kennung < 0) throw new InvalidOperationException("Godot hat den Auftrag nicht angenommen");
                _offen.Add(kennung);
            }
        }
        catch (Exception fehler)
        {
            Fehler = fehler;
            alle.Set(); // die Runde wird nie voll: Die schon wartenden Marker laufen durch und werden noch abgeholt
        }
    }
}
