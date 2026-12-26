using Reichsgilde;

/// <summary>Schlangenende.cs an einer nachgebauten Schlange: so viele Plätze wie bei Godot, der Reihe nach, echte Fäden.</summary>
static class SchlangenendeTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Schlangenende: leere Schlange, zwei Runden, alle Kennungen genau einmal abgeholt", () =>
        {
            var s = new Schlange(2);
            Leeren(new Schlangenende(2, s.Einreihen, s.Fertig, s.Abholen));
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
            Leeren(new Schlangenende(2, s.Einreihen, s.Fertig, s.Abholen));
            Gleich(fertig, 5);
        }),
        ("Schlangenende: abgebrochen und später fortgesetzt geht keine Kennung verloren", () =>
        {
            var s = new Schlange(3);
            var ende = new Schlangenende(3, s.Einreihen, s.Fertig, s.Abholen);
            ende.Pruefen(); // die erste Runde läuft, dann endet das Warten (Ausnahme, direktes Quit)
            ende.VonVorn();
            Leeren(ende);
            Gleich(s.Abgeholt, s.Eingereiht);
        }),
        ("Schlangenende: selten gefragt (2 Bilder je Sekunde) zählt eine schnelle Runde trotzdem als ruhig", () =>
        {
            var s = new Schlange(2);
            Leeren(new Schlangenende(2, s.Einreihen, s.Fertig, s.Abholen), abstand: 500);
            Gleich(s.Eingereiht, 4); // zwei Runden, keine verworfen
        }),
        ("Schlangenende: Wird es nie ruhig, ist nach der Höchstzahl Runden Schluss, und kein Marker steht mehr aus", () =>
        {
            var s = new Schlange(1);
            Leeren(new Schlangenende(1, tun => s.Einreihen(() => { Thread.Sleep((int)Schlangenende.Ruhig + 30); tun(); }), s.Fertig, s.Abholen));
            Gleich(s.Eingereiht, Schlangenende.Hoechstens);
            Gleich(s.Abgeholt, Schlangenende.Hoechstens);
        }),
        ("Schlangenende: Solange ein Marker aussteht, ist nie Schluss", () =>
        {
            var s = new Schlange(1);
            using var frei = new ManualResetEventSlim();
            s.Einreihen(frei.Wait);
            var ende = new Schlangenende(1, s.Einreihen, s.Fertig, s.Abholen);
            for (var i = 0; i < 100; i++) if (ende.Pruefen()) throw new Exception("zu früh");
            frei.Set();
            Leeren(ende);
        }),
        ("Schlangenende: Lässt sich ein Marker nicht einreihen, kommen die wartenden frei und werden abgeholt", () =>
        {
            foreach (var wirft in new[] { true, false })
            {
                var s = new Schlange(3);
                var n = 0;
                var ende = new Schlangenende(3, tun => ++n < 3 ? s.Einreihen(tun) : wirft ? throw new Exception("voll") : -1, s.Fertig, s.Abholen);
                Leeren(ende);
                if (ende.Fehler is null) throw new Exception("Fehler nicht gemeldet");
                Gleich(s.Abgeholt, 2);
                ende.VonVorn(); // die letzte Prüfung fängt dann keine neue Runde an
                Leeren(ende);
                Gleich(n, 3);
            }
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

    private static void Leeren(Schlangenende ende, int abstand = 2)
    {
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        while (!ende.Pruefen())
        {
            if (uhr.ElapsedMilliseconds > 20000) throw new Exception("Schlange wird nicht leer");
            Thread.Sleep(abstand);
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
