using System.Diagnostics;
using Godot;

namespace Reichsgilde;

internal sealed partial class Figurbueste
{
    /// <summary>
    /// Baut eine Figur oder nur einen neuen Kopf für die stehende Figur, in Schritten auf dem Hauptfaden. Im Hintergrund darf das nicht laufen: Ein Modell
    /// bringt Stoffe und Shader mit, und wer sie neben dem Zeichnen lädt, kann das Spiel beim ersten Start für immer anhalten (Vorladeregel).
    /// </summary>
    internal sealed class Aufbau : IDisposable
    {
        private readonly IEnumerator<int> _schritte;
        private readonly List<Resource> _dateien = []; // festgehalten, bis die Figur steht: So liest der Bau sie kein zweites Mal
        private readonly List<double> _zeiten = [];
        private Stopwatch? _uhr; // läuft ab dem ersten Schritt, vorher wartet der Aufbau vielleicht minutenlang hinter einer anderen Seite
        private Figurbueste? _figur;

        /// <param name="stehend">Hals der stehenden Figur, wenn nur der Kopf wechselt. Null baut eine neue Figur.</param>
        internal Aufbau(Zeile daten, string kopf, ArrayMesh editorkopf, Halsnetze? stehend)
        {
            (Daten, Kopf) = (daten, kopf);
            _schritte = Ablauf(editorkopf, stehend).GetEnumerator();
        }

        internal Zeile Daten { get; }
        internal string Kopf { get; }

        /// <summary>Macht den nächsten Schritt, gedacht für einen je Bild. Wahr, sobald alles fertig ist. Fehler gehen an den Aufrufer.</summary>
        internal bool Schritt()
        {
            _uhr ??= Stopwatch.StartNew();
            if (_uhr.ElapsedMilliseconds < ProbePause) return false;
            var uhr = Stopwatch.StartNew();
            bool weiter = _schritte.MoveNext();
            _zeiten.Add(uhr.Elapsed.TotalMilliseconds);
            if (!weiter) GD.Print($"[editorfigur] {Kopf} fertig nach {_uhr.ElapsedMilliseconds} ms, Schritte {string.Join(", ", _zeiten.Select(z => $"{z:F0}"))} ms");
            return !weiter;
        }

        /// <summary>Die neue Figur, noch nicht im Baum. Sie gehört ab jetzt dem Aufrufer. Null, wenn nur ein Kopf gerechnet wurde.</summary>
        internal Figurbueste? Abholen()
        {
            var neu = _figur;
            _figur = null;
            return neu;
        }

        private IEnumerable<int> Ablauf(ArrayMesh editorkopf, Halsnetze? hals)
        {
            yield return 0; // erst ein Bild mit „Figur wird geladen …“
            if (hals == null)
            {
                foreach (string datei in new[] { Daten.Pfad, KleiderDatei.Pfad(Daten.Datei), EditorKoepfe.Zeile(Daten.Vorlage)!.Modell })
                {
                    if (!ResourceLoader.Exists(datei)) continue;
                    _dateien.Add(GD.Load(datei));
                    yield return 0;
                }
                _figur = new Figurbueste(Daten);
                _dateien.Clear();
                hals = _figur.Hals;
                yield return 0;
            }
            foreach (int schritt in hals.Rechnen(Kopf, editorkopf)) yield return schritt;
        }

        /// <summary>Bricht einen unfertigen Aufbau ab.</summary>
        public void Dispose()
        {
            _dateien.Clear();
            Abholen()?.QueueFree();
        }
    }
}
