using Reichsgilde;

/// <summary>Schlangenende.cs an einer nachgebauten Schlange: so viele Plätze wie bei Godot, der Reihe nach, echte Fäden.</summary>
static class SchlangenendeTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Schlangenende: leere Schlange, zwei Runden, alle Kennungen genau einmal abgeholt", () =>
        {
            var s = new Schlange(2);
            Leeren(s, new Schlangenende(2, s.Einreihen, s.Fertig, s.Abholen));
            Gleich(s.Eingereiht, 4);
            Gleich(s.Abgeholt, 4);
        }),
        ("Schlangenende: ein langer Auftrag reicht drei weitere nach, erst danach gilt die Schlange als leer", () =>
        {
            var s = new Schlange(2);
            var fertig = 0;
            void Kurz() { Thread.Sleep(120); Interlocked.Increment(ref fertig); }
            s.Einreihen(() => { Thread.Sleep(400); for (var i = 0; i < 3; i++) s.Einreihen(Kurz); Interlocked.Increment(ref fertig); });
            s.Einreihen(Kurz); // endet lange vor dem ersten: Ein einzelner leerer Auftrag wäre jetzt schon durch
            Leeren(s, new Schlangenende(2, s.Einreihen, s.Fertig, s.Abholen));
            Gleich(fertig, 5);
        }),
        ("Schlangenende: abgebrochen und später fortgesetzt geht keine Kennung verloren", () =>
        {
            var s = new Schlange(3);
            var ende = new Schlangenende(3, s.Einreihen, s.Fertig, s.Abholen);
            ende.Pruefen(0); // die erste Runde läuft, dann endet das Warten (Ausnahme, direktes Quit)
            ende.VonVorn();
            Leeren(s, ende);
            Gleich(s.Abgeholt, s.Eingereiht);
        }),
        ("Schlangenende: Plätze wie in Godot 4.7.2", () =>
        {
            Gleich(Schlangenende.Plaetze(8, 0.3f), 2); // NAS, im Spiel mit --verbose abgelesen
            Gleich(Schlangenende.Plaetze(16, 0.3f), 4);
            Gleich(Schlangenende.Plaetze(32, 0.3f), 9);
            Gleich(Schlangenende.Plaetze(2, 0.3f), 1);
            Gleich(Schlangenende.Plaetze(8, 1f), 7);
        }),
    };

    private static void Leeren(Schlange s, Schlangenende ende)
    {
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        while (!ende.Pruefen(uhr.ElapsedMilliseconds))
        {
            if (uhr.ElapsedMilliseconds > 20000) throw new Exception("Schlange wird nicht leer");
            Thread.Sleep(2);
        }
    }

    private static void Gleich(int ist, int soll) { if (ist != soll) throw new Exception($"erwartet {soll}, ist {ist}"); }

    private sealed class Schlange(int plaetze)
    {
        private readonly Queue<(long, Action)> _warten = new();
        private readonly HashSet<long> _fertig = new();
        private int _laufen;
        public int Eingereiht, Abgeholt;

        public long Einreihen(Action tun)
        {
            lock (_warten) { _warten.Enqueue((++Eingereiht, tun)); Starten(); return Eingereiht; }
        }

        private void Starten()
        {
            while (_laufen < plaetze && _warten.TryDequeue(out var a))
            {
                _laufen++;
                new Thread(() => { a.Item2(); lock (_warten) { _fertig.Add(a.Item1); _laufen--; Starten(); } }) { IsBackground = true }.Start();
            }
        }

        public bool Fertig(long kennung) { lock (_warten) return _fertig.Contains(kennung); }
        public void Abholen(long kennung) { lock (_warten) { if (!_fertig.Remove(kennung)) throw new Exception("doppelt abgeholt"); Abgeholt++; } }
    }
}
