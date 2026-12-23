using System;
using System.Linq;
using Godot;

namespace Reichsgilde;

/// <summary>
/// Ein Zahlenfeld, das getippte Zahlen auch dann übernimmt, wenn man danach gleich einen Knopf klickt.
///
/// Warum? Godots SpinBox übernimmt den getippten Text erst bei Enter oder wenn das Feld den Fokus verliert.
/// Unsere Knöpfe nehmen aber absichtlich keinen Fokus (FocusMode None – sonst würde die Leertaste, unsere
/// Pausetaste, den zuletzt geklickten Knopf noch einmal drücken). Ein Klick auf „Partie beginnen" ließ das
/// Feld also im Fokus, und der Knopf las den alten Wert. Darum übernimmt das Feld die Eingabe selbst, sobald
/// irgendwo außerhalb geklickt wird. _Input läuft vor der Oberfläche – der Knopf sieht schon den neuen Wert.
/// </summary>
public partial class Zahlfeld : SpinBox
{
    /// <summary>
    /// Für Handelsfelder: <see cref="Geaendert"/> meldet die Zahl schon beim Tippen (Knopf-Sperren und Preise ziehen sofort nach),
    /// nur Ziffern werden angenommen, ein leeres Feld gilt als MinValue, und Enter oder Esc geben den Fokus ab.
    /// </summary>
    public bool Sofort { get; init; }

    /// <summary>Die Zahl, mit der gerechnet werden soll – beim Tippen (nur mit <see cref="Sofort"/>), bei den Pfeilen und beim Übernehmen.</summary>
    public event Action<int>? Geaendert;

    private string _text = "";
    private bool _leer;

    public override void _Ready()
    {
        ValueChanged += wert =>
        {
            _text = GetLineEdit().Text;
            _leer = false;
            Geaendert?.Invoke((int)wert);
        };
        if (!Sofort) return;
        // Nicht UpdateOnTextChanged: Die SpinBox schriebe beim Tippen den Text neu („1,5“ wurde „15“) und behielte nach dem Löschen die letzte Ziffer als Wert
        var eingabe = GetLineEdit();
        eingabe.FocusEntered += () => _text = eingabe.Text;
        eingabe.TextChanged += BeimTippen;
        eingabe.TextSubmitted += _ => eingabe.CallDeferred(Control.MethodName.ReleaseFocus); // erst übernimmt die SpinBox die Zahl
        eingabe.FocusExited += () => Callable.From(() => { if (IsInstanceValid(this) && _leer) Uebernehmen(); }).CallDeferred(); // nach der SpinBox, die sonst die alte Zahl zurückschreibt
    }

    private void BeimTippen(string text)
    {
        var eingabe = GetLineEdit();
        if (!text.All(char.IsAsciiDigit))
        {
            var stelle = Math.Max(0, eingabe.CaretColumn - (text.Length - _text.Length));
            eingabe.Text = _text;
            eingabe.CaretColumn = stelle;
            return;
        }
        _text = text;
        _leer = text.Length == 0;
        var zahl = _leer ? MinValue : long.TryParse(text, out var getippt) ? Math.Clamp(getippt, MinValue, MaxValue) : MaxValue;
        Geaendert?.Invoke((int)zahl);
    }

    // Ein leeres Feld liest die SpinBox nicht (sie behielte die alte Zahl): erst MinValue hineinschreiben, dann übernehmen
    private void Uebernehmen()
    {
        if (_leer)
        {
            _leer = false;
            GetLineEdit().Text = MinValue.ToString("0");
        }
        Apply();
    }

    public override void _Input(InputEvent ereignis)
    {
        var eingabe = GetLineEdit();
        if (Sofort && ereignis is InputEventKey { Pressed: true, Keycode: Key.Escape } && eingabe.HasFocus())
        {
            Uebernehmen(); // wie Enter; die Tafel dahinter bleibt offen
            eingabe.ReleaseFocus();
            GetViewport().SetInputAsHandled();
            return;
        }
        if (ereignis is not InputEventMouseButton { Pressed: true } || !eingabe.HasFocus()) return;
        var maus = GetGlobalMousePosition();
        if (GetGlobalRect().HasPoint(maus))
        {
            if (Sofort && !eingabe.GetGlobalRect().HasPoint(maus)) Uebernehmen(); // die Pfeile zählen von der getippten Zahl weiter
            return;
        }
        Uebernehmen();
        eingabe.ReleaseFocus();
    }
}
