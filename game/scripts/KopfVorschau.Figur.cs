using Godot;

namespace Reichsgilde;

// Die ganze Figur unter dem Kopf (Nutzer 23.12.2026). Der Körper kommt aus Figurbueste, Kamera und Drehung bleiben hier.
// Ohne Körper für dieses Volk verhält sich die Vorschau wie bisher und zeigt nur den Kopf.
public partial class KopfVorschau
{
    private Figurbueste? _figur;
    private bool _stadtkleid = true, _angefragt, _verdeckt, _portraetmodus;
    // Bildhöhe, zu der die Ansicht zurückkehrt, sobald die Figur steht und der Reiter „Porträt“ zu ist. Ein Klick auf „Kopf“ oder das Mausrad löscht sie.
    private float? _wunschCm;

    /// <summary>Körper unter dem Kopf zeigen. Nur der Charaktereditor schaltet das ein, Porträts behalten vorerst die Kopfansicht.</summary>
    internal bool MitFigur { get; init; }

    /// <summary>Die Figur steht unter dem gewählten Kopf, Haar und Bart sitzen wieder.</summary>
    internal event Action? FigurGeladen;
    /// <summary>Zoom, Körper oder Ladezustand haben sich geändert.</summary>
    internal event Action? AnsichtGeaendert;

    /// <summary>Die Figur zu diesem Kopf entsteht noch.</summary>
    internal bool FigurLaedt => _angefragt;

    /// <summary>Warum es unter diesem Kopf keine Figur gibt, leer mit Figur oder während sie entsteht.</summary>
    internal string FigurFehlt => _figur != null || _angefragt ? "" :
        Figurbueste.Fuer(_kopfName) == null ? "Dieses Volk zeigt vorerst nur den Kopf." : "Die Figur ließ sich nicht laden. Ihr seht nur den Kopf.";

    /// <summary>0 = Kopf, 1 = ganze Figur.</summary>
    internal float Figuranteil => _figur is { } f ? _ausschnitt.AnteilFigur(_kamera.Size * 100f, _ueberstandCm + _zugabeCm, f.GrenzenCm) : 0;

    /// <summary>Die ganze Figur ist gewählt, auch wenn sie noch nicht zu sehen ist. Der Reiter „Porträt“ und ein Volk ohne Körper zeigen den Kopf, gemerkt bleibt die Wahl trotzdem.</summary>
    internal bool GanzGewaehlt => !_portraetmodus && FigurFehlt.Length == 0 && (_wunschCm != null || Figuranteil > .98f);

    private float KopfhoeheCm => _ausschnitt.StartCm + _ueberstandCm + _zugabeCm;

    internal void KopfAnsicht()
    {
        _wunschCm = null;
        ZoomSetzen(KopfhoeheCm);
    }

    internal void FigurAnsicht()
    {
        _wunschCm = 1000; // ZoomSetzen begrenzt auf die ganze Figur
        WunschErfuellen();
        AnsichtGeaendert?.Invoke();
    }

    /// <summary>Kopf, Porträt (Ausschnitt C) oder ganze Figur. Ohne Körper bleibt es beim Kopf.</summary>
    internal void AusschnittSetzen(Bildausschnitt ausschnitt)
    {
        if (ausschnitt == Bildausschnitt.Figur) FigurAnsicht();
        else KopfAnsicht();
        if (ausschnitt == Bildausschnitt.Portraet) _figur?.AusschnittSetzen(_kamera, ausschnitt);
    }

    /// <summary>Clips für die Figur, siehe <see cref="Figurbueste.BewegungenSetzen"/>. Gibt zurück, ob schon eine Figur da ist.</summary>
    internal bool BewegungenSetzen(AnimationLibrary? clips, params string[] namen)
    {
        _figur?.BewegungenSetzen(clips, namen);
        return _figur != null;
    }

    private void WunschErfuellen()
    {
        if (_wunschCm is not { } cm || _figur == null || _angefragt || _portraetmodus) return;
        _wunschCm = null;
        ZoomSetzen(cm);
    }

    internal bool Stadtkleid
    {
        get => _stadtkleid;
        set { _stadtkleid = value; _figur?.KleidungSetzen(value || _portraetmodus); }
    }

    /// <summary>Solange der Reiter „Porträt“ offen ist: immer der Kopf in Stadtkleidung. Danach kommt die vorige Ansicht zurück.</summary>
    internal bool Portraetmodus
    {
        get => _portraetmodus;
        set
        {
            if (_portraetmodus == value) return;
            if (value && Figuranteil > .05f) _wunschCm = _kamera.Size * 100f;
            _portraetmodus = value;
            _figur?.KleidungSetzen(_stadtkleid || value);
            if (value) ZoomSetzen(KopfhoeheCm);
            WunschErfuellen();
            AnsichtGeaendert?.Invoke();
        }
    }

    private Reichsgilde.Core.Dynastie.Wappen _hauswappen = Reichsgilde.Core.Dynastie.Wappen.Vorlagen[0];

    /// <summary>Das Wappen des Hauses. Seine zwei Farben trägt die Stadtkleidung.</summary>
    internal Reichsgilde.Core.Dynastie.Wappen Hauswappen
    {
        get => _hauswappen;
        set { _hauswappen = value; _figur?.WappenSetzen(value); }
    }

    private IEnumerable<MeshInstance3D> Kopfnetze() => _figur == null ? Netze(_kopf) : Netze(_kopf).Append(_figur.Kopf);

    private void FigurAnlegen()
    {
        if (!MitFigur) return;
        var zeile = _platzhalter || _kopf == null || _kopfhaut == null || _editorhaut == null ? null : Figurbueste.Fuer(_kopfName);
        if (_figur != null && _figur.Daten != zeile)
        {
            // Das alte Volk oder Geschlecht verschwindet sofort. Bis der neue Körper steht, zeigt das Bild den neuen Kopf allein.
            if (Figuranteil > .05f) _wunschCm ??= _kamera.Size * 100f;
            _drehpunkt.RemoveChild(_figur);
            _figur.QueueFree();
            _figur = null;
        }
        if (zeile != null && _figur == null && _figurNeu?.Daten == zeile)
        {
            (_figur, _figurNeu) = (_figurNeu, null);
            _drehpunkt.AddChild(_figur);
            _figur.KleidungSetzen(_stadtkleid || _portraetmodus);
            _figur.WappenSetzen(_hauswappen);
            _figur.HautSetzen(_haut);
        }
        _angefragt = zeile != null && !_gescheitert.Contains(_kopfName) && _figur?.KopfBereit(_kopfName) != true;
        // Nur beim Kopfwechsel auf demselben Körper bleibt das letzte Bild stehen, sonst schwebte der neue Kopf kurz über dem alten Hals.
        _verdeckt = _angefragt && _figur != null;
        _fenster.RenderTargetUpdateMode = _verdeckt ? SubViewport.UpdateMode.Disabled : SubViewport.UpdateMode.WhenVisible;
        // Abstand nur für die Arme beim Drehen. Unter 1,6 m bleibt die nahe Haarstufe aktiv.
        _kamera.Position = _kamera.Position with { Z = _figur != null ? 1.4f : EditorStil.Mass("kamera_abstand") / 100f };
        if (_angefragt) FigurAnfragen(zeile!);
        else if (_figur != null) FigurVerbinden(_figur);
        if (_figur == null && _kamera.Size * 100f > _ausschnitt.FernCm) ZoomSetzen(KopfhoeheCm);
        else ZoomSetzen(_kamera.Size * 100f);
        WunschErfuellen();
        AnsichtGeaendert?.Invoke();
    }

    private void FigurVerbinden(Figurbueste figur)
    {
        var alt = _editorhaut!;
        figur.Aufstellen(new Transform3D(Basis.FromScale(_kopf!.Scale), _kopf.Position));
        figur.KopfAufsetzen(_kopfName, alt, _kopfhaut!);
        var neu = figur.Kopf;
        // Beide Netze haben dieselben Formen. Lidrand und Mundraum am alten müssen der Haut folgen.
        _mimik.RemoveAll(m => m.Netz == neu);
        foreach (var (_, index, wert) in _mimik.Where(m => m.Netz == alt).ToList())
            _mimik.Add((neu, neu.FindBlendShapeByName(((ArrayMesh)alt.Mesh).GetBlendShapeName(index)), wert));
        _hautNetz = neu;
        neu.SetInstanceShaderParameter("hals_rueck", new Vector4(0, 0, 0, 1)); // hier biegen die Knochen den Hals
        if (IsInsideTree()) _haltung.Transform = figur.Stellen(Vector3.Zero, 0, 0);
    }

    // Körper lesen, schneidern und Kopf anpassen dauert zusammen länger als ein Bild. Es läuft im Hintergrund, immer nur ein Auftrag.
    // Das Ergebnis ist eine neue Figur oder null, wenn nur ein Kopf für den stehenden Körper gerechnet wurde. Der Auftrag kennt die stehende
    // Figur nicht, sie kann inzwischen einem anderen Volk gewichen sein.
    private Task<Figurbueste?>? _auftrag;
    private Figurbueste? _figurNeu; // fertig, aber noch nicht im Baum
    private readonly HashSet<string> _gescheitert = new(StringComparer.Ordinal);
    private string _auftragKopf = "";
    private MeshInstance3D? _editorhaut;

    private void FigurAnfragen(Figurbueste.Zeile zeile)
    {
        if (_auftrag != null) return; // FigurAbwarten fragt danach neu
        var (hals, kopf, netz, beginn) = (_figur?.Hals, _kopfName, (ArrayMesh)_editorhaut!.Mesh, Time.GetTicksMsec());
        _auftragKopf = kopf;
        _auftrag = Task.Run(async () =>
        {
            Figurbueste? neu = null;
            if (hals == null) neu = await Figurbueste.Laden(zeile, kopf, netz);
            else hals.Rechnen(kopf, netz);
            GD.Print($"[editorfigur] {kopf} im Hintergrund fertig nach {Time.GetTicksMsec() - beginn} ms{(neu != null ? $", davon Körper und Kleidung {neu.Bauzeit:F0} ms" : "")}");
            return neu;
        });
    }

    private void FigurAbwarten()
    {
        if (_auftrag is { IsCompleted: true } auftrag)
        {
            _auftrag = null;
            if (auftrag.IsFaulted)
            {
                GD.PushWarning($"[editorfigur] {_auftragKopf} bleibt ohne Körper: {auftrag.Exception!.GetBaseException()}");
                _gescheitert.Add(_auftragKopf);
            }
            else if (auftrag.Result is { } neu)
            {
                _figurNeu?.QueueFree();
                _figurNeu = neu;
            }
        }
        // Steht die Figur, kann noch eine neue Tönung verlangen, dass ihr Kopf neu gerechnet wird.
        else if (_auftrag != null || _angefragt || _figur == null || _figur.KopfBereit(_kopfName) || _gescheitert.Contains(_kopfName)) return;
        if (!_angefragt && _figur?.KopfBereit(_kopfName) != false) return;
        FigurAnlegen();
        if (_angefragt) return;
        // Haar und Bart neu: Sie hängen am Hautnetz und halten jetzt Abstand vom Kragen.
        var (form, bart) = (_form, _bartKennung);
        FrisurAbnehmen();
        FrisurSetzen(form, _haarton);
        _bart?.Entfernen();
        BartSetzen(bart, _bartton);
        WunschErfuellen();
        FigurGeladen?.Invoke();
    }

    /// <summary>Prüflauf: leer, wenn das Bild zum gewählten Kopf passt, sonst der Mangel.</summary>
    internal string ProbeStand(bool mitKoerper)
    {
        if (_angefragt || _auftrag != null) return "lädt noch";
        if (_fenster.RenderTargetUpdateMode != SubViewport.UpdateMode.WhenVisible) return "Bild steht still";
        if (!mitKoerper) return _figur == null ? "" : "Körper am falschen Volk";
        if (_figur == null || !IsInstanceValid(_figur) || !_figur.IsInsideTree()) return "kein Körper";
        if (_figur.Daten != Figurbueste.Fuer(_kopfName)) return "falscher Körper";
        return _drehpunkt.GetChildren().OfType<Figurbueste>().Count() == 1 ? "" : "mehrere Körper";
    }

    internal string ClipProbe() => _figur?.ClipProbe() ?? "FEHLER keine Figur";

    public override void _Notification(int what)
    {
        if (what != NotificationPredelete) return;
        _figurNeu?.QueueFree();
        _auftrag?.ContinueWith(a => { if (a.IsCompletedSuccessfully) a.Result?.CallDeferred(Node.MethodName.QueueFree); });
    }
}
