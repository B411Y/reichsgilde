using Godot;

namespace Reichsgilde;

// Die ganze Figur unter dem Kopf (Nutzer 23.12.2026). Der Körper kommt aus Figurbueste, Kamera und Drehung bleiben hier.
// Ohne Körper für dieses Volk verhält sich die Vorschau wie bisher und zeigt nur den Kopf.
public partial class KopfVorschau
{
    private Figurbueste? _figur;
    private bool _stadtkleid = true, _angefragt, _ganzGewuenscht;

    /// <summary>Körper unter dem Kopf zeigen. Nur der Charaktereditor schaltet das ein, Porträts behalten vorerst die Kopfansicht.</summary>
    internal bool MitFigur { get; init; }

    /// <summary>Der Körper ist im Hintergrund fertig geladen. Der Editor lädt den gewählten Kopf dann noch einmal, jetzt mit Körper.</summary>
    internal event Action? FigurGeladen;
    /// <summary>Zoom oder Körper haben sich geändert.</summary>
    internal event Action? AnsichtGeaendert;

    /// <summary>Dieser Kopf hat einen Körper, auch wenn er gerade noch entsteht.</summary>
    internal bool HatFigur => _figur != null || _angefragt;

    /// <summary>0 = Kopf, 1 = ganze Figur.</summary>
    internal float Figuranteil => _figur is { } f ? _ausschnitt.AnteilFigur(_kamera.Size * 100f, _ueberstandCm, f.GrenzenCm) : 0;

    internal void KopfAnsicht() => ZoomSetzen(_ausschnitt.StartCm + _ueberstandCm + _zugabeCm);

    internal void FigurAnsicht()
    {
        if (_figur is { } f) ZoomSetzen(KopfAusschnitt.FigurhoeheCm(f.GrenzenCm));
        _ganzGewuenscht = _figur == null && _angefragt;
    }

    internal bool Stadtkleid
    {
        get => _stadtkleid;
        set { _stadtkleid = value; _figur?.KleidungSetzen(value); }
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
        var zeile = _platzhalter || _kopf == null || _kopfhaut == null || _hautNetz == null ? null : Figurbueste.Fuer(_kopfName);
        if (_figur != null && _figur.Daten != zeile)
        {
            _drehpunkt.RemoveChild(_figur);
            _figur.QueueFree();
            _figur = null;
        }
        if (zeile != null && _figur == null && _figurNeu?.Daten == zeile)
        {
            (_figur, _figurNeu) = (_figurNeu, null);
            _drehpunkt.AddChild(_figur);
            _figur.KleidungSetzen(_stadtkleid);
            _figur.WappenSetzen(_hauswappen);
        }
        _angefragt = zeile != null && _kopfName != _fehlt && _figur?.KopfBereit(_kopfName) != true;
        // Bis die Figur steht, bleibt das letzte Bild stehen. Beim ersten Mal bleibt es leer, statt einen losen Kopf zu zeigen.
        _fenster.RenderTargetUpdateMode = _angefragt && _gezeigt ? SubViewport.UpdateMode.Disabled : SubViewport.UpdateMode.WhenVisible;
        _drehpunkt.Visible = !_angefragt;
        if (_angefragt)
        {
            AnsichtGeaendert?.Invoke();
            FigurAnfragen(zeile!);
            return;
        }
        _gezeigt = true;
        if (_figur != null)
        {
            var alt = _hautNetz!;
            _figur.Aufstellen(new Transform3D(Basis.FromScale(_kopf!.Scale), _kopf.Position));
            _figur.KopfAufsetzen(_kopfName, alt, _kopfhaut!);
            var neu = _figur.Kopf;
            // Beide Netze haben dieselben Formen. Lidrand und Mundraum am alten müssen der Haut folgen.
            foreach (var (_, index, wert) in _mimik.Where(m => m.Netz == alt).ToList())
                _mimik.Add((neu, neu.FindBlendShapeByName(((ArrayMesh)alt.Mesh).GetBlendShapeName(index)), wert));
            _hautNetz = neu;
            neu.SetInstanceShaderParameter("hals_rueck", new Vector4(0, 0, 0, 1)); // hier biegen die Knochen den Hals
            if (IsInsideTree()) _haltung.Transform = _figur.Stellen(Vector3.Zero, 0, 0);
        }
        // Abstand nur für die Arme beim Drehen. Unter 1,6 m bleibt die nahe Haarstufe aktiv.
        _kamera.Position = _kamera.Position with { Z = _figur != null ? 1.4f : EditorStil.Mass("kamera_abstand") / 100f };
        if (_figur == null && _kamera.Size * 100f > _ausschnitt.FernCm) KopfAnsicht();
        else ZoomSetzen(_kamera.Size * 100f);
        if (_ganzGewuenscht) FigurAnsicht();
    }

    // Körper lesen, schneidern und Kopf anpassen dauert zusammen länger als ein Bild. Es läuft im Hintergrund, immer nur ein Auftrag.
    private Task<Figurbueste>? _auftrag;
    private Figurbueste? _figurNeu;
    private string _fehlt = "", _auftragKopf = "";
    private bool _gezeigt;

    private void FigurAnfragen(Figurbueste.Zeile zeile)
    {
        if (_auftrag != null) return; // FigurAbwarten fragt danach neu
        var (figur, kopf, netz, beginn) = (_figur, _kopfName, (ArrayMesh)_hautNetz!.Mesh, Time.GetTicksMsec());
        _auftragKopf = kopf;
        _auftrag = Task.Run(() =>
        {
            var neu = figur ?? new Figurbueste(zeile);
            neu.KopfRechnen(kopf, netz);
            GD.Print($"[editorfigur] {kopf} im Hintergrund fertig nach {Time.GetTicksMsec() - beginn} ms{(figur == null ? $", davon Körper und Kleidung {neu.Bauzeit:F0} ms" : "")}");
            return neu;
        });
    }

    private void FigurAbwarten()
    {
        if (_auftrag is not { IsCompleted: true } auftrag) return;
        _auftrag = null;
        if (auftrag.IsFaulted)
        {
            GD.PushWarning($"[editorfigur] {_auftragKopf} bleibt ohne Körper: {auftrag.Exception!.GetBaseException()}");
            _fehlt = _auftragKopf;
        }
        else if (auftrag.Result != _figur)
        {
            if (_figurNeu != null) _figurNeu.QueueFree();
            _figurNeu = auftrag.Result;
        }
        if (_angefragt) FigurGeladen?.Invoke();
    }

    public override void _Notification(int what)
    {
        if (what != NotificationPredelete) return;
        if (_figurNeu != null) _figurNeu.QueueFree();
        var figur = _figur;
        _auftrag?.ContinueWith(a => { if (a.IsCompletedSuccessfully && a.Result != figur) a.Result.CallDeferred(Node.MethodName.QueueFree); });
    }
}
