using Reichsgilde.Core.Kartenwerkstatt;

namespace Reichsgilde.Core.Bauen;

// ═════════════════════════════════════════════════════════════════════════════
//  Das Gelände, wie man es sieht: Höhenraster mit eingeebneten Wegen und Mauern, Fundamente, Hangneigung (Kartenwerkstatt, Schritt 5b)
//
//  Das Höhenraster (Hoehenraster) ist das, was die Karte speichert und die Pinsel ändern. Wege und Mauern liegen auf dem Gelände, sollen
//  aber nicht schief hängen: Unter jeder Linie wird das Gelände quer eingeebnet – das „Bett“. Dazu bekommt die Linie ein Längsprofil (die
//  Höhe des Rasters unter der Mittellinie, über ±4 m gemittelt, damit der Weg nicht jede Delle mitnimmt); jeder Rasterpunkt im Bett
//  (halbe Breite) bekommt die Höhe des Profils an der nächsten Stelle der Linie, im Bankett daneben (2 m) geht er weich ins Gelände über.
//  Das gespeicherte Raster bleibt dabei unverändert: Der Unterschied liegt in einer eigenen Schicht und wird neu gerechnet, wenn sich Raster,
//  Wege oder Mauern ändern – nach einem Pinselstrich nur um den Strich herum.
//
//  Daraus fragt die Darstellung: die Höhe des Bodens (Hoehe, Ausschnitt für die Geländekacheln), das Profil eines Weges oder einer Mauer
//  (Profil – das Wegband liegt darauf; im Bett hat der Boden genau diese Höhe) und das Fundament eines Gebäudes (Fundament: es steht auf
//  dem höchsten Punkt seines Umrisses, darunter ein Sockel bis zum tiefsten). Die Prüfung fragt die Hangneigung eines Umrisses (Hang).
//
//  Seit Schritt 5c gräbt auch das Wasser sein Bett in dieselbe Schicht (Wasserform: Flussbett, See, weiches Ufer, Hafenbecken). Es kommt nach dem Bett
//  der Wege: Im Fluss und im See gewinnt das Wasser, am Ufer der Kern eines Weges oder einer Mauer. Auch eine Karte ohne Höhen ist mit
//  Wasser nicht mehr flach (IstFlach).
//
//  Einebnung der Bauplätze (24.11.2026): Unter einem Gebäude, dessen Boden um höchstens EinebnenBis (0,5 m) schwankt, wird das Gelände auf eine
//  Zielhöhe gesetzt – die Mitte zwischen höchstem und tiefstem Punkt (bergseitig abgegraben, talseitig aufgeschüttet, je höchstens 25 cm). Eben ist
//  die Grundfläche mit einem Rand von Hofrand (2 m, eine Rasterzelle – so ist auch das Netz der Kacheln an den Kanten eben), danach läuft eine
//  Böschung über Boeschung (4 m) weich ins Gelände aus. Darüber bleibt alles wie bisher: Das Haus steht auf dem höchsten Punkt, darunter ein Sockel.
//  Die Einebnung liegt in derselben Schicht wie das Bett: Ein Weg (sein Kern) gewinnt vor dem Bauplatz, der Bauplatz (Grundfläche und Rand) vor dem
//  Bankett eines Weges und vor der Böschung eines Nachbarn; Böschungen untereinander und mit dem Bankett mischen sich weich (Gewicht w/(1 − w), so geht
//  jede ohne Sprung in ihren ebenen Kern über). Das Längsprofil der Wege und Weghoehe (Fahrzeiten der Karren) lesen das Gelände ohne Einebnung – die
//  Wirtschaft bleibt dieselbe. Welche Flächen eingeebnet werden, fragt die Form bei jedem Neurechnen (FlaechenVeraltet: Bauen, Abriss, Werkstatt).
// ═════════════════════════════════════════════════════════════════════════════

/// <summary>Eine Linie, unter der das Gelände quer eingeebnet wird: Mittellinie, Breite des Betts (Meter), Ring oder offen.</summary>
public readonly record struct Bettlinie(IReadOnlyList<Kartenort> Linie, double Breite, bool Geschlossen = false);

/// <summary>Das Fundament eines Gebäudes: Höhe des Bodens im Haus (höchster Punkt unter dem Umriss) und Tiefe des Sockels bis zum tiefsten.</summary>
public readonly record struct Fundament(double Hoehe, double Tiefe);

/// <summary>Die Hangneigung unter einem Umriss: die steilste Stelle (Anteil, 0,15 = 15 %) und wo sie liegt.</summary>
public readonly record struct Hanglage(double Gefaelle, Kartenort Ort);

/// <summary>Höhenraster mit dem Bett der Wege und Mauern (siehe Kopf der Datei).</summary>
public sealed class Gelaendeform
{
    /// <summary>So breit (Meter) geht das Bett neben der halben Breite weich ins Gelände über.</summary>
    public const double Bankett = 2;

    /// <summary>Über so viele Meter vor und hinter einer Stelle wird das Längsprofil gemittelt (Dreiecksgewicht).</summary>
    public const double Glaettung = 4;

    /// <summary>Abstand der Profilpunkte entlang einer Linie (Meter, höchstens).</summary>
    public const double Profilschritt = 1;

    /// <summary>Breite des Betts unter einer Mauer (Meter).</summary>
    public const double Mauerbett = 4;

    /// <summary>Seitenlänge der Fenster, in denen die Hangneigung gemessen wird (Meter; 4 × 4 Rasterzellen).</summary>
    public const double Hangfenster = 8;

    /// <summary>
    /// Bis zu diesem Unterschied (Meter) zwischen höchstem und tiefstem Punkt des gespeicherten Rasters unter einer Grundfläche wird das Gelände dort
    /// eingeebnet; darüber steht das Haus wie bisher auf einem Sockel (Nutzer, 24.11.2026).
    /// </summary>
    public const double EinebnenBis = 0.5;

    /// <summary>So breit (Meter) ist der ebene Rand um eine eingeebnete Grundfläche – eine Rasterzelle, damit das Netz bis an die Kanten eben ist.</summary>
    public const double Hofrand = 2;

    /// <summary>Über so viele Meter läuft die Böschung nach dem ebenen Rand weich ins Gelände aus.</summary>
    public const double Boeschung = 4;

    private readonly Func<IReadOnlyList<Bettlinie>> _linien;

    /// <summary>Die Gewässer mit Spiegel und Bett (Schritt 5c).</summary>
    public Wasserform Wasser { get; }

    /// <summary>Boden minus Raster in cm – unter Wegen, Mauern, Gewässern und eingeebneten Bauplätzen ungleich 0.</summary>
    private readonly Hoehenraster _bett = new();

    /// <summary>Dasselbe ohne die Einebnung der Bauplätze (nur Wege, Mauern, Gewässer) – für <see cref="Weghoehe"/>.</summary>
    private readonly Hoehenraster _wegbett = new();

    private readonly Func<IReadOnlyList<IReadOnlyList<Kartenort>>> _flaechen;

    /// <summary>Die eingeebneten Bauplätze, wie das letzte Neurechnen sie fand.</summary>
    private List<Einebnung> _einebnungen = new();

    /// <summary>Die Flächen oder das Raster haben sich geändert: die Einebnungen beim nächsten Lesen neu bestimmen.</summary>
    private bool _flaechenNeu = true;

    /// <summary>Wurden die Einebnungen schon einmal bestimmt? Erst danach zählt eine Änderung für <see cref="EinebnungAbholen"/>.</summary>
    private bool _einebnungGerechnet;

    /// <summary>Wo sich eine Einebnung geändert hat, seit die Darstellung zuletzt abholte.</summary>
    private readonly List<Kartenrechteck> _einebnungGeaendert = new();

    private bool _allesNeu = true;

    /// <summary>
    /// Nur an einer <see cref="Stadtkarte"/> (<see cref="Kartenformen"/>): das Bett der Wege, wie es eine andere Karte mit derselben Geometrie schon
    /// gerechnet hat (null: noch keins), und wohin das eigene nach dem ersten vollen Durchgang geht. Damit braucht <see cref="Weghoehe"/> das Bett nicht
    /// für jede Partie auf derselben Karte neu; es hängt nicht an den Bauplätzen und ist Punkt für Punkt dasselbe.
    /// </summary>
    internal Func<Hoehenraster?>? WegbettHolen { private get; init; }
    internal Action<Hoehenraster>? WegbettAblegen { private get; init; }
    private Hoehenraster? _wegbettVorlage;

    /// <summary>Hat sich an Raster, Linien oder Wasser etwas geändert? Dann zählt nur noch das eigene Bett.</summary>
    private bool _eigen;
    private readonly List<Kartenrechteck> _veraltet = new();

    /// <param name="roh">Das gespeicherte Raster (die Form ändert es nie).</param>
    /// <param name="linien">Wege und Mauern – wird bei jedem Neurechnen gefragt.</param>
    /// <param name="gewaesser">Flüsse und Seen (Schritt 5c) – wird nach <see cref="WasserVeraltet"/> neu gefragt; null: kein Wasser.</param>
    /// <param name="kaie">Die Kaimauern der Häfen (vor ihnen ein Hafenbecken, <see cref="Wasserform"/>) – ebenso; null: keine.</param>
    /// <param name="flaechen">Die Grundflächen (Ecken), unter denen das Gelände eingeebnet wird, wenn es flach genug ist – wird nach
    /// <see cref="FlaechenVeraltet"/> und jeder Änderung des Rasters neu gefragt; null: keine.</param>
    public Gelaendeform(Hoehenraster roh, Func<IReadOnlyList<Bettlinie>> linien, Func<IReadOnlyList<Gewaesser>>? gewaesser = null,
        Func<IReadOnlyList<Kaimauer>>? kaie = null, Func<IReadOnlyList<IReadOnlyList<Kartenort>>>? flaechen = null)
    {
        (Roh, _linien) = (roh, linien);
        _flaechen = flaechen ?? (() => Array.Empty<IReadOnlyList<Kartenort>>());
        Wasser = new Wasserform(roh, gewaesser ?? (() => Array.Empty<Gewaesser>()), kaie);
    }

    /// <summary>Das gespeicherte Höhenraster, wie die Pinsel es ändern.</summary>
    public Hoehenraster Roh { get; }

    /// <summary>Ist das Gelände ganz flach (kein Höhenpunkt ungleich 0, kein Wasser)? Dann ist auch das Bett überall 0.</summary>
    public bool IstFlach => Roh.IstLeer && Wasser.IstLeer;

    /// <summary>Hat das gespeicherte Raster Höhen (ohne das Bett von Wegen und Wasser)? Nur dann gibt es Steigung und Hang.</summary>
    public bool HatHoehen => !Roh.IstLeer;

    // ── Neu rechnen ──────────────────────────────────────────────────────────

    /// <summary>Wege oder Mauern haben sich geändert: das ganze Bett beim nächsten Lesen neu.</summary>
    public void AllesVeraltet()
    {
        (_allesNeu, _flaechenNeu, _eigen) = (true, true, true);
        _durchgang++;
    }

    /// <summary>
    /// Ein Gebäude kam dazu, fiel weg oder wurde verschoben (Bauen, Abriss, Kartenwerkstatt): die eingeebneten Flächen beim nächsten Lesen neu bestimmen.
    /// Neu gerechnet wird nur, wo sich eine Einebnung wirklich geändert hat (Grundfläche mit Rand und Böschung).
    /// </summary>
    public void FlaechenVeraltet()
    {
        _flaechenNeu = true;
        _durchgang++;
    }

    /// <summary>Hat sich eine Einebnung geändert, seit die Darstellung zuletzt <see cref="EinebnungAbholen"/> rief (oder steht eine Prüfung aus)?</summary>
    public bool EinebnungOffen => _flaechenNeu || _einebnungGeaendert.Count > 0;

    /// <summary>
    /// Die Rechtecke, in denen sich der Boden durch eine Einebnung geändert hat, seit dem letzten Abholen (Bauen und Abriss im Spiel, Gebäude in der
    /// Werkstatt) – die Darstellung baut dort die Kacheln neu. Das erste Bestimmen zählt nicht (da baut sie ohnehin alles).
    /// </summary>
    public IReadOnlyList<Kartenrechteck> EinebnungAbholen()
    {
        if (!IstFlach) Aktualisieren();
        else if (_flaechenNeu) EinebnungenNachfuehren();
        var aus = _einebnungGeaendert.ToList();
        _einebnungGeaendert.Clear();
        return aus;
    }

    /// <summary>
    /// Das Raster hat sich in diesem Rechteck geändert: das Bett dort (mit Reichweite der Profile) beim nächsten Lesen neu. Berührt es ein
    /// Gewässer, ändert sich dessen Spiegel womöglich auf ganzer Länge – dann das ganze Gewässer mit Ufer.
    /// </summary>
    public void Veraltet(Kartenrechteck bereich)
    {
        _veraltet.Add(bereich);
        _eigen = true;
        _flaechenNeu = true; // die Zielhöhe eines Bauplatzes im Rechteck ändert sich mit
        _durchgang++;
        var nass = Wasser.Bereiche.Where(b => b.Ueberdeckt(bereich.Vergroessert(Wasserform.Glaettung))).ToList();
        if (nass.Count == 0) return;
        // Wasserverbund: Ein See am Lauf nimmt dessen Spiegel an, und ob beide eine Fläche bilden, hängt am Spiegel – ändert sich der Lauf, auch See
        // und Lücke neu (geometrisch, unabhängig davon, ob der Verbund vorher bestand)
        foreach (var l in Wasser.Laeufe.Where(l => nass.Contains(l.Bereich)).ToList())
            foreach (var s in Wasser.Seen)
                if (l.Bereich.Vergroessert(Wasserform.VerbundReichweite).Ueberdeckt(s.Bereich))
                    nass.AddRange(new[] { s.Bereich.Vergroessert(Wasserform.VerbundReichweite), l.Bereich.Vergroessert(Wasserform.VerbundReichweite) });
        Wasser.AllesVeraltet();
        _veraltet.AddRange(nass);
    }

    /// <summary>
    /// Ein Weg oder eine Mauer hat sich geändert (kam dazu, fiel weg): das Bett in diesem Rechteck beim nächsten Lesen neu – es muss alles
    /// enthalten, was die Linie vorher und nachher einebnete (ihren Rahmen samt halber Breite und <see cref="Bankett"/>). Das Bett eines Punkts hängt nur
    /// an den Linien, deren Bett ihn erreicht, an ihrem Profil (nur aus dem Raster) und am Wasser; außerhalb bleibt es also gleich, innen rechnet es
    /// wie <see cref="Veraltet"/> mit allen Linien neu – dasselbe Bett wie ganz neu gerechnet (Test <c>PruefungInkrementellTests</c>), aber in Köln nur
    /// ein paar tausend Punkte statt des ganzen Rasters. Anders als <see cref="Veraltet"/> bleibt der Spiegel der Gewässer (er hängt nicht an Wegen).
    /// </summary>
    public void LinienVeraltet(Kartenrechteck bereich)
    {
        _eigen = true;
        _veraltet.Add(bereich);
        _durchgang++;
    }

    /// <summary>Ein Gewässer oder ein Hafen hat sich geändert (oder kam dazu, fiel weg): Spiegel, Becken und das ganze Bett beim nächsten Lesen neu.</summary>
    public void WasserVeraltet()
    {
        Wasser.AllesVeraltet();
        (_allesNeu, _eigen) = (true, true);
        _durchgang++;
    }

    /// <summary>Zählt jede Änderung und jeden Durchgang des Neurechnens: Ein Durchgang in Häppchen bricht ab, sobald ein anderer dazwischenkam.</summary>
    private int _durchgang;

    /// <summary>Rasterbereiche, die ein Durchgang schon geleert, aber nicht fertig gerechnet hat (er brach ab): Der nächste Durchgang rechnet sie mit.</summary>
    private readonly List<(int I0, int J0, int I1, int J1)> _geleert = new();

    /// <summary>Rechnet das Bett neu, wo es veraltet ist.</summary>
    private void Aktualisieren()
    {
        foreach (var _ in AktualisierenSchritte()) { }
    }

    /// <summary>
    /// Dasselbe wie das Neurechnen beim nächsten Lesen, aber in Häppchen (je etwa <see cref="PunkteJeSchritt"/> Rasterpunkte; die Kartenprüfung: ihre
    /// Regel „Wasser“ und die Startwege, die ihr Netz auf einer eigenen Stadtkarte bauen). Die Werte sind dieselben. Zwischen zwei Häppchen ist das Bett
    /// halb gerechnet, die Markierungen (was veraltet ist) stehen aber noch: Wer jetzt liest, rechnet in einem Zug selbst fertig. Kommt so ein Durchgang
    /// oder eine Änderung dazwischen, bricht dieser Lauf beim nächsten Häppchen ohne weitere Schreibzugriffe ab; die Markierungen löscht nur ein
    /// Durchgang, der fertig wird. Was ein abgebrochener Durchgang schon geleert hat, merkt sich <see cref="_geleert"/>: Der nächste rechnet es mit
    /// (Befund der Prüfung: sonst blieb nach einem schmaleren breitesten Weg ein Ring ohne Bett, weil die Reichweite aus den Linien von jetzt kommt).
    /// </summary>
    internal IEnumerable<int> AktualisierenSchritte()
    {
        if (!_allesNeu && !_flaechenNeu && _veraltet.Count == 0 && _geleert.Count == 0) yield break;
        var mein = ++_durchgang;
        // die Einebnungen zuerst: Wo sich eine geändert hat, rechnet dieser Durchgang das Bett mit neu
        if (_flaechenNeu) EinebnungenNachfuehren();
        if (IstFlach)
        {
            // flach: das Profil ist überall 0, das Bett auch
            if (!_bett.IstLeer) _bett.BereichLeeren(int.MinValue / 2, int.MinValue / 2, int.MaxValue / 2, int.MaxValue / 2);
            if (!_wegbett.IstLeer) _wegbett.BereichLeeren(int.MinValue / 2, int.MinValue / 2, int.MaxValue / 2, int.MaxValue / 2);
            _allesNeu = false;
            _veraltet.Clear();
            _geleert.Clear();
            yield break;
        }
        var linien = _linien().Where(l => l.Linie.Count >= 2 && l.Breite > 0).ToList();
        if (_allesNeu)
        {
            _bett.BereichLeeren(int.MinValue / 2, int.MinValue / 2, int.MaxValue / 2, int.MaxValue / 2);
            _wegbett.BereichLeeren(int.MinValue / 2, int.MinValue / 2, int.MaxValue / 2, int.MaxValue / 2);
            foreach (var _ in BettRechnen(linien, null))
            {
                yield return 0;
                if (mein != _durchgang) yield break;
            }
        }
        else
        {
            var reichweite = Glaettung + Profilschritt + Hoehenraster.Abstand + (linien.Count == 0 ? 0 : linien.Max(l => l.Breite / 2)) + Bankett;
            // die veralteten Rechtecke mit Reichweite und, was abgebrochene Durchgänge geleert haben, genau so (jeder Bereich rechnet seine Punkte mit
            // allen Linien neu – die Reihenfolge der Bereiche ändert nichts)
            var bereiche = _veraltet.Select(r => Hoehenraster.Punkte(r.Vergroessert(reichweite))).Concat(_geleert).ToList();
            foreach (var (i0, j0, i1, j1) in bereiche)
            {
                if (!_geleert.Contains((i0, j0, i1, j1))) _geleert.Add((i0, j0, i1, j1));
                _bett.BereichLeeren(i0, j0, i1, j1);
                _wegbett.BereichLeeren(i0, j0, i1, j1);
                foreach (var _ in BettRechnen(linien, (i0, j0, i1, j1)))
                {
                    yield return 0;
                    if (mein != _durchgang) yield break;
                }
            }
        }
        _geleert.Clear();
        if (_allesNeu && !_eigen) WegbettAblegen?.Invoke(_wegbett);
        _allesNeu = false;
        _veraltet.Clear();
    }

    /// <summary>
    /// So viele Rasterpunkte rechnet ein Häppchen von <see cref="AktualisierenSchritte"/> ungefähr (Köln: rund eine Millisekunde) – im Bett der Gewässer
    /// weniger, dort kostet ein Punkt mehr (<see cref="Wasserform.Boden"/>).
    /// </summary>
    private const int PunkteJeSchritt = 20_000, WasserpunkteJeSchritt = 2_000;

    /// <summary>
    /// Rechnet das Bett aller Linien, nur für die Rasterpunkte in <paramref name="nur"/> (null: überall) – in Häppchen (ein Element nach je etwa
    /// <see cref="PunkteJeSchritt"/> Rasterpunkten; <see cref="Aktualisieren"/> läuft sie in einem Zug durch).
    /// </summary>
    private IEnumerable<int> BettRechnen(IReadOnlyList<Bettlinie> linien, (int I0, int J0, int I1, int J1)? nur)
    {
        // je Rasterpunkt der beste Kandidat: höheres Gewicht gewinnt, bei gleichem der kleinere Abstand
        var beste = new Dictionary<(int, int), (double Gewicht, double Abstand, double Ziel)>();
        var gezaehlt = 0;
        foreach (var l in linien)
        {
            if (gezaehlt >= PunkteJeSchritt)
            {
                gezaehlt = 0;
                yield return 0;
            }
            var halb = l.Breite / 2;
            var weite = halb + Bankett;
            if (nur is { } bereich)
            {
                // eine Linie, deren Bett den Bereich nicht trifft, braucht kein Profil
                var (li0, lj0, li1, lj1) = Hoehenraster.Punkte(Kartenrechteck.Um(l.Linie)!.Value.Vergroessert(weite));
                if (li0 > bereich.I1 || li1 < bereich.I0 || lj0 > bereich.J1 || lj1 < bereich.J0) continue;
            }
            var punkte = l.Geschlossen && l.Linie[0] != l.Linie[^1] ? l.Linie.Append(l.Linie[0]).ToList() : l.Linie.ToList();
            var profil = Laengsprofil(punkte, l.Geschlossen);
            for (var s = 0; s + 1 < punkte.Count; s++)
            {
                var (a, b) = (punkte[s], punkte[s + 1]);
                var (dx, dz) = (b.X - a.X, b.Z - a.Z);
                var l2 = dx * dx + dz * dz;
                var laenge = Math.Sqrt(l2);
                var r = new Kartenrechteck(Math.Min(a.X, b.X), Math.Min(a.Z, b.Z), Math.Max(a.X, b.X), Math.Max(a.Z, b.Z)).Vergroessert(weite);
                var (i0, j0, i1, j1) = Hoehenraster.Punkte(r);
                if (nur is { } n) (i0, j0, i1, j1) = (Math.Max(i0, n.I0), Math.Max(j0, n.J0), Math.Min(i1, n.I1), Math.Min(j1, n.J1));
                if (i1 >= i0 && j1 >= j0) gezaehlt += (i1 - i0 + 1) * (j1 - j0 + 1);
                for (var j = j0; j <= j1; j++)
                    for (var i = i0; i <= i1; i++)
                    {
                        var (px, pz) = (i * Hoehenraster.Abstand, j * Hoehenraster.Abstand);
                        var t = l2 == 0 ? 0 : Math.Clamp(((px - a.X) * dx + (pz - a.Z) * dz) / l2, 0, 1);
                        var (qx, qz) = (a.X + t * dx - px, a.Z + t * dz - pz);
                        var d = Math.Sqrt(qx * qx + qz * qz);
                        if (d >= weite) continue;
                        var w = d <= halb ? 1 : Weich((weite - d) / Bankett);
                        if (beste.TryGetValue((i, j), out var alt) && (alt.Gewicht > w || (alt.Gewicht == w && alt.Abstand <= d))) continue;
                        beste[(i, j)] = (w, d, profil.Hoehe(s, t * laenge));
                    }
            }
        }
        yield return 0;
        var eben = _einebnungen.Count == 0 ? null : EbenRechnen(nur);
        // jeden Punkt einmal schreiben (die Reihenfolge der Punkte ändert nichts: jeder hat seinen eigenen Wert)
        foreach (var ((i, j), (w, _, ziel)) in beste)
        {
            if (++gezaehlt >= PunkteJeSchritt)
            {
                gezaehlt = 0;
                yield return 0;
            }
            int roh = Roh.Wert(i, j);
            var boden = roh + (ziel * 100 - roh) * w;
            var unterschied = (int)Math.Round(boden - roh, MidpointRounding.AwayFromZero);
            if (unterschied != 0) _wegbett.WertSetzen(i, j, unterschied);
            if (eben is not null && eben.TryGetValue((i, j), out var e))
                unterschied = (int)Math.Round(BodenCm(roh, (w, ziel), e) - roh, MidpointRounding.AwayFromZero);
            if (unterschied != 0) _bett.WertSetzen(i, j, unterschied);
        }
        // die eingeebneten Punkte ohne Weg
        if (eben is not null)
            foreach (var ((i, j), e) in eben)
            {
                if (beste.ContainsKey((i, j))) continue;
                if (++gezaehlt >= PunkteJeSchritt)
                {
                    gezaehlt = 0;
                    yield return 0;
                }
                int roh = Roh.Wert(i, j);
                var unterschied = (int)Math.Round(BodenCm(roh, null, e) - roh, MidpointRounding.AwayFromZero);
                if (unterschied != 0) _bett.WertSetzen(i, j, unterschied);
            }
        foreach (var _ in WasserbettRechnen(beste, nur)) yield return 0;
    }

    /// <summary>
    /// Gräbt das Bett der Gewässer in die Schicht (nach den Wegen): je Rasterpunkt im Bereich eines Gewässers der Boden mit Fluss, See und Ufer
    /// (<see cref="Wasserform.Boden"/>); im Kern eines Weges oder einer Mauer (Gewicht 1 in <paramref name="wege"/>) bleibt das Ufer stehen. In Häppchen
    /// wie <see cref="BettRechnen"/>.
    /// </summary>
    private IEnumerable<int> WasserbettRechnen(Dictionary<(int, int), (double Gewicht, double Abstand, double Ziel)> wege, (int I0, int J0, int I1, int J1)? nur)
    {
        if (Wasser.IstLeer) yield break;
        var erledigt = new HashSet<(int, int)>();
        var gezaehlt = 0;
        foreach (var bereich in Wasser.Bereiche)
        {
            var (i0, j0, i1, j1) = Hoehenraster.Punkte(bereich);
            if (nur is { } n) (i0, j0, i1, j1) = (Math.Max(i0, n.I0), Math.Max(j0, n.J0), Math.Min(i1, n.I1), Math.Min(j1, n.J1));
            for (var j = j0; j <= j1; j++)
                for (var i = i0; i <= i1; i++)
                {
                    if (++gezaehlt >= WasserpunkteJeSchritt)
                    {
                        gezaehlt = 0;
                        yield return 0;
                    }
                    if (!erledigt.Add((i, j))) continue;
                    int roh = Roh.Wert(i, j);
                    var boden = (roh + _wegbett.Wert(i, j)) / 100.0;
                    var kern = wege.TryGetValue((i, j), out var weg) && weg.Gewicht >= 1;
                    var ziel = Wasser.Boden(i * Hoehenraster.Abstand, j * Hoehenraster.Abstand, boden, kern);
                    if (ziel >= boden - 0.005) continue;
                    // im Wasser gewinnt das Bett des Gewässers (auch vor einer Einebnung)
                    var unterschied = (int)Math.Round(ziel * 100 - roh, MidpointRounding.AwayFromZero);
                    _wegbett.WertSetzen(i, j, unterschied);
                    _bett.WertSetzen(i, j, unterschied);
                }
        }
    }

    /// <summary>Weicher Übergang 0 … 1 (Smoothstep: flach am Anfang und am Ende).</summary>
    internal static double Weich(double t)
    {
        t = Math.Clamp(t, 0, 1);
        return t * t * (3 - 2 * t);
    }

    // ── Einebnung der Bauplätze ──────────────────────────────────────────────

    /// <summary>
    /// Wird unter einem Gebäude aus diesem Baustein eingeebnet? Häuser, Plätze, Sonderbauten und Betriebe vor der Stadt – nicht Felder, Weiden und
    /// Wald (Umlandstelle), Berge, Natur, Mauern und nichts am Ufer (dort gräbt der Hafen sein Becken).
    /// </summary>
    public static bool WirdEingeebnet(Baustein? b) =>
        b is { AmUfer: false, Groesse.Length: 2 } && b.Art is Bausteinart.Werkstattplatz or Bausteinart.Wohnhausplatz or Bausteinart.Einwohnerplatz
            or Bausteinart.Kulisse or Bausteinart.Sonderbau or Bausteinart.Umlandbetrieb;

    /// <summary>Ein eingeebneter Bauplatz: Umriss, Zielhöhe (Meter) und das Rechteck, das Rand und Böschung erreichen.</summary>
    private sealed record Einebnung(Kartenort[] Umriss, double Ziel, Kartenrechteck Bereich)
    {
        public bool GleichWie(Einebnung o) => Ziel == o.Ziel && Umriss.SequenceEqual(o.Umriss);
    }

    /// <summary>
    /// Was die Einebnungen an einem Rasterpunkt wollen: im ebenen Kern (Grundfläche mit <see cref="Hofrand"/>) der nächste Bauplatz – bei genau
    /// gleichem Abstand das Mittel –, sonst die Böschungen mit ihrem Gewicht.
    /// </summary>
    private struct Ebenpunkt
    {
        public int KernAnzahl;
        public double KernAbstand, KernSumme;
        /// <summary>Böschungen: Summe der Gewichte w/(1 − w), Summe Gewicht · Zielhöhe, größtes w.</summary>
        public double Chancen, ChancenZiel, Gewicht;
    }

    /// <summary>Bestimmt die Einebnungen neu und merkt, wo sich eine geändert hat (dort rechnet das Bett neu, die Darstellung baut die Kacheln neu).</summary>
    private void EinebnungenNachfuehren()
    {
        var neu = EinebnungenRechnen();
        var geaendert = neu.Where(e => !_einebnungen.Any(a => a.GleichWie(e)))
            .Concat(_einebnungen.Where(a => !neu.Any(e => e.GleichWie(a)))).Select(e => e.Bereich).ToList();
        var erstes = !_einebnungGerechnet;
        (_einebnungen, _flaechenNeu, _einebnungGerechnet) = (neu, false, true);
        if (!_allesNeu) _veraltet.AddRange(geaendert);
        if (!erstes) _einebnungGeaendert.AddRange(geaendert);
    }

    /// <summary>
    /// Die Bauplätze, unter denen das gespeicherte Raster um höchstens <see cref="EinebnenBis"/> schwankt (Ecken und Rasterpunkte darin), mit
    /// der Mitte zwischen höchstem und tiefstem Punkt als Zielhöhe. In der Reihenfolge der Flächen (fest: Karte, dann Grundstücke nach Nummer).
    /// </summary>
    private List<Einebnung> EinebnungenRechnen()
    {
        var aus = new List<Einebnung>();
        if (Roh.IstLeer) return aus;
        foreach (var umriss in _flaechen())
        {
            if (umriss.Count < 3) continue;
            double hoch = double.MinValue, tief = double.MaxValue;
            foreach (var h in Proben(umriss, boden: false))
                (hoch, tief) = (Math.Max(hoch, h), Math.Min(tief, h));
            if (hoch - tief > EinebnenBis + 1e-9) continue;
            aus.Add(new Einebnung(umriss.ToArray(), (hoch + tief) / 2, Kartenrechteck.Um(umriss)!.Value.Vergroessert(Hofrand + Boeschung)));
        }
        return aus;
    }

    /// <summary>Die Wünsche der Einebnungen an jedem Rasterpunkt, den sie erreichen (nur in <paramref name="nur"/>; null: überall).</summary>
    private Dictionary<(int, int), Ebenpunkt> EbenRechnen((int I0, int J0, int I1, int J1)? nur)
    {
        var aus = new Dictionary<(int, int), Ebenpunkt>();
        const double weite = Hofrand + Boeschung;
        foreach (var e in _einebnungen)
        {
            var (i0, j0, i1, j1) = Hoehenraster.Punkte(e.Bereich);
            if (nur is { } n) (i0, j0, i1, j1) = (Math.Max(i0, n.I0), Math.Max(j0, n.J0), Math.Min(i1, n.I1), Math.Min(j1, n.J1));
            for (var j = j0; j <= j1; j++)
                for (var i = i0; i <= i1; i++)
                {
                    var p = new Kartenort(i * Hoehenraster.Abstand, j * Hoehenraster.Abstand);
                    var d = 0.0;
                    if (!Kartengeometrie.ImVieleck(p, e.Umriss))
                    {
                        d = double.MaxValue;
                        for (var k = 0; k < e.Umriss.Length; k++)
                            d = Math.Min(d, Kartengeometrie.AbstandStrecke(p, e.Umriss[k], e.Umriss[(k + 1) % e.Umriss.Length]));
                    }
                    if (d >= weite) continue;
                    aus.TryGetValue((i, j), out var ep);
                    var w = d <= Hofrand ? 1 : Weich((weite - d) / Boeschung); // knapp hinter dem Rand rundet Weich schon auf 1: dann wie im Rand
                    if (w >= 1)
                    {
                        if (ep.KernAnzahl == 0 || d < ep.KernAbstand) (ep.KernAnzahl, ep.KernAbstand, ep.KernSumme) = (1, d, e.Ziel);
                        else if (d == ep.KernAbstand) (ep.KernAnzahl, ep.KernSumme) = (ep.KernAnzahl + 1, ep.KernSumme + e.Ziel);
                    }
                    else
                    {
                        var chance = w / (1 - w);
                        (ep.Chancen, ep.ChancenZiel, ep.Gewicht) = (ep.Chancen + chance, ep.ChancenZiel + chance * e.Ziel, Math.Max(ep.Gewicht, w));
                    }
                    aus[(i, j)] = ep;
                }
        }
        return aus;
    }

    /// <summary>
    /// Der Boden eines Rasterpunkts in cm aus Raster, Weg (Gewicht und Profilhöhe in Metern, null: keiner) und Einebnung: Der Kern eines Weges
    /// gewinnt, dann der ebene Kern eines Bauplatzes; sonst mischen sich Bankett und Böschungen (Gewicht w/(1 − w)) und gehen mit dem größten w ins Raster über.
    /// </summary>
    private static double BodenCm(int roh, (double Gewicht, double Ziel)? weg, Ebenpunkt eben)
    {
        if (weg is { Gewicht: >= 1 } kern) return kern.Ziel * 100;
        if (eben.KernAnzahl > 0) return eben.KernSumme / eben.KernAnzahl * 100;
        var (chancen, summe, gewicht) = (eben.Chancen, eben.ChancenZiel, eben.Gewicht);
        if (weg is { } w)
        {
            var chance = w.Gewicht / (1 - w.Gewicht);
            (chancen, summe, gewicht) = (chancen + chance, summe + chance * w.Ziel, Math.Max(gewicht, w.Gewicht));
        }
        if (chancen <= 0) return roh;
        return roh + (summe / chancen * 100 - roh) * gewicht;
    }

    // ── Längsprofil ──────────────────────────────────────────────────────────

    /// <summary>Das gemittelte Längsprofil einer Linie: Profilpunkte je Strecke, Höhe an jeder Stelle linear dazwischen.</summary>
    private sealed class Profilkette
    {
        /// <summary>Je Strecke der Linie: die Abstände der Profilpunkte vom Streckenanfang und ihre gemittelten Höhen.</summary>
        public readonly List<(double[] Stellen, double[] Hoehen)> Strecken = new();

        /// <summary>Je Strecke die Orte ihrer Profilpunkte (der erste und der letzte sind die Punkte der Linie).</summary>
        public readonly List<Kartenort[]> Orte = new();

        /// <summary>Die Höhe auf Strecke <paramref name="s"/>, <paramref name="weg"/> Meter nach ihrem Anfang.</summary>
        public double Hoehe(int s, double weg)
        {
            var (stellen, hoehen) = Strecken[s];
            if (weg <= stellen[0]) return hoehen[0];
            for (var k = 1; k < stellen.Length; k++)
                if (weg <= stellen[k])
                {
                    var t = (weg - stellen[k - 1]) / (stellen[k] - stellen[k - 1]);
                    return hoehen[k - 1] + (hoehen[k] - hoehen[k - 1]) * t;
                }
            return hoehen[^1];
        }
    }

    /// <summary>
    /// Tastet die Linie alle (höchstens) 1 m ab, liest das Raster und mittelt über ±4 m (Dreiecksgewicht). Ein Ring (<paramref name="ring"/>, erster =
    /// letzter Punkt) mittelt über seine Naht hinweg: Anfang und Ende sind derselbe Ort und haben dieselbe Höhe.
    /// </summary>
    private Profilkette Laengsprofil(IReadOnlyList<Kartenort> punkte, bool ring)
    {
        // alle Profilpunkte der Linie: Ort entlang der ganzen Linie und Rohhöhe
        var orte = new List<double>();
        var punkteAlle = new List<Kartenort>();
        var roh = new List<double>();
        var jeStrecke = new List<(int Erster, int Anzahl, double Anfang)>();
        var entlang = 0.0;
        for (var s = 0; s + 1 < punkte.Count; s++)
        {
            var (a, b) = (punkte[s], punkte[s + 1]);
            var laenge = a.Abstand(b);
            var teile = Math.Max(1, (int)Math.Ceiling(laenge / Profilschritt - 1e-9));
            jeStrecke.Add((orte.Count, teile + 1, entlang));
            for (var k = 0; k <= teile; k++)
            {
                var t = (double)k / teile;
                var p = k == teile ? b : new Kartenort(a.X + (b.X - a.X) * t, a.Z + (b.Z - a.Z) * t);
                orte.Add(entlang + laenge * t);
                punkteAlle.Add(p);
                roh.Add(Roh.Hoehe(p.X, p.Z));
            }
            entlang += laenge;
        }
        // mitteln (die Punkte an den Streckengrenzen stehen doppelt – das stört das Mittel nicht, beide haben dieselbe Höhe)
        var glatt = new double[orte.Count];
        var unten = 0;
        for (var k = 0; k < orte.Count; k++)
        {
            while (orte[unten] < orte[k] - Glaettung) unten++;
            double summe = 0, gewichte = 0;
            for (var m = unten; m < orte.Count && orte[m] <= orte[k] + Glaettung; m++)
            {
                var g = 1 - Math.Abs(orte[m] - orte[k]) / Glaettung;
                if (g <= 0) continue;
                summe += g * roh[m];
                gewichte += g;
            }
            if (ring && entlang > 2 * Glaettung)
            {
                // jenseits der Naht: am Anfang die letzten Punkte des Rings, am Ende die ersten
                for (var m = orte.Count - 1; m >= 0 && orte[m] - entlang > orte[k] - Glaettung; m--) Dazu(orte[m] - entlang, roh[m]);
                for (var m = 0; m < orte.Count && orte[m] + entlang < orte[k] + Glaettung; m++) Dazu(orte[m] + entlang, roh[m]);
            }
            glatt[k] = gewichte > 0 ? summe / gewichte : roh[k];

            void Dazu(double ort, double hoehe)
            {
                var g = 1 - Math.Abs(ort - orte[k]) / Glaettung;
                if (g <= 0) return;
                summe += g * hoehe;
                gewichte += g;
            }
        }
        if (ring && glatt.Length > 0) glatt[^1] = glatt[0]; // auch in der letzten Stelle gleich
        var kette = new Profilkette();
        foreach (var (erster, anzahl, anfang) in jeStrecke)
        {
            kette.Strecken.Add((orte.Skip(erster).Take(anzahl).Select(o => o - anfang).ToArray(), glatt.Skip(erster).Take(anzahl).ToArray()));
            kette.Orte.Add(punkteAlle.Skip(erster).Take(anzahl).ToArray());
        }
        return kette;
    }

    /// <summary>
    /// Das Höhenprofil einer Linie (Weg oder Mauer) an ihren Punkten, in Metern: die Höhe, auf der das Wegband liegt – im Bett hat der Boden
    /// genau diese Höhe. <paramref name="geschlossen"/>: Ring (die letzte Strecke führt zum ersten Punkt zurück, der nicht doppelt kommt).
    /// </summary>
    public double[] Profil(IReadOnlyList<Kartenort> linie, bool geschlossen = false)
    {
        if (linie.Count == 0) return Array.Empty<double>();
        if (Roh.IstLeer || linie.Count == 1) return linie.Select(p => Roh.Hoehe(p.X, p.Z)).ToArray();
        var punkte = geschlossen && linie[0] != linie[^1] ? linie.Append(linie[0]).ToList() : linie.ToList();
        var kette = Laengsprofil(punkte, geschlossen);
        var aus = new double[linie.Count];
        for (var k = 0; k < linie.Count; k++)
            aus[k] = k < kette.Strecken.Count ? kette.Hoehe(k, 0) : kette.Hoehe(kette.Strecken.Count - 1, double.MaxValue);
        return aus;
    }

    /// <summary>
    /// Das Längsprofil einer Linie als Punktfolge: höchstens alle 1 m ein Punkt (die Punkte der Linie sind dabei, keiner doppelt) mit der
    /// Höhe, auf der das Wegband bzw. die Mauer liegt. Darüber legt die Darstellung das Band – auch eine gerade Straße mit nur zwei Punkten
    /// folgt so dem Gelände. Ein Ring (<paramref name="geschlossen"/>) endet wieder an seinem ersten Punkt. Flach: alle Höhen 0.
    /// </summary>
    public IReadOnlyList<(Kartenort Ort, double Hoehe)> Profillinie(IReadOnlyList<Kartenort> linie, bool geschlossen = false)
    {
        if (linie.Count < 2) return linie.Select(p => (p, Roh.Hoehe(p.X, p.Z))).ToList();
        var punkte = geschlossen && linie[0] != linie[^1] ? linie.Append(linie[0]).ToList() : linie.ToList();
        var kette = Laengsprofil(punkte, geschlossen);
        var aus = new List<(Kartenort, double)>();
        for (var s = 0; s < kette.Strecken.Count; s++)
            for (var k = s == 0 ? 0 : 1; k < kette.Orte[s].Length; k++)
                aus.Add((kette.Orte[s][k], kette.Strecken[s].Hoehen[k]));
        return aus;
    }

    // ── Boden lesen ──────────────────────────────────────────────────────────

    /// <summary>Die Höhe des Bodens in Metern (Raster mit Bett der Wege, Mauern und Gewässer und den eingeebneten Bauplätzen), bilinear.</summary>
    public double Hoehe(double x, double z)
    {
        if (IstFlach) return 0;
        Aktualisieren();
        return Roh.Hoehe(x, z) + _bett.Hoehe(x, z);
    }

    /// <summary>
    /// Die Höhe des Bodens in Metern ohne die Einebnung der Bauplätze (Raster mit Bett der Wege, Mauern und Gewässer), bilinear – für die
    /// Fahrzeiten der Karren (Zubringer) und die Brückenpfeiler: Die Wirtschaft hängt nicht an der Einebnung.
    /// </summary>
    public double Weghoehe(double x, double z)
    {
        if (IstFlach) return 0;
        if (_allesNeu && !_eigen && (_wegbettVorlage ??= WegbettHolen?.Invoke()) is { } vorlage) return Roh.Hoehe(x, z) + vorlage.Hoehe(x, z);
        Aktualisieren();
        return Roh.Hoehe(x, z) + _wegbett.Hoehe(x, z);
    }

    /// <summary>Die Höhe eines Rasterpunkts des Bodens in Metern.</summary>
    public double Punkthoehe(int i, int j)
    {
        if (IstFlach) return 0;
        Aktualisieren();
        return (Roh.Wert(i, j) + _bett.Wert(i, j)) / 100.0;
    }

    /// <summary>Die Steigung des Bodens: Höhenänderung je Meter nach Osten (x) und Süden (z).</summary>
    public (double X, double Z) Steigung(double x, double z)
    {
        if (IstFlach) return (0, 0);
        Aktualisieren();
        var (a, b) = (Roh.Steigung(x, z), _bett.Steigung(x, z));
        return (a.X + b.X, a.Z + b.Z);
    }

    /// <summary>Die Wassertiefe am Ort (Spiegel minus Boden, Meter) – 0 an Land.</summary>
    public double Wassertiefe(double x, double z) => Wasser.An(x, z) is { } w ? Math.Max(0, w.Spiegel - Hoehe(x, z)) : 0;

    /// <summary>Die Normale des Bodens (Einheitsvektor, Y nach oben).</summary>
    public (double X, double Y, double Z) Normale(double x, double z)
    {
        var (sx, sz) = Steigung(x, z);
        var l = Math.Sqrt(sx * sx + 1 + sz * sz);
        return (-sx / l, 1 / l, -sz / l);
    }

    /// <summary>
    /// Ein Ausschnitt der Rasterpunkte des Bodens in Metern: <paramref name="breite"/> × <paramref name="tiefe"/> Punkte ab (i0, j0), Zeile
    /// für Zeile (j) – für die Geländekacheln der Darstellung (Punkt (i, j) liegt bei x = 2·i, z = 2·j).
    /// </summary>
    public float[] Ausschnitt(int i0, int j0, int breite, int tiefe)
    {
        var aus = Roh.Ausschnitt(i0, j0, breite, tiefe);
        if (IstFlach) return aus;
        Aktualisieren();
        var bett = _bett.Ausschnitt(i0, j0, breite, tiefe);
        for (var k = 0; k < aus.Length; k++) aus[k] += bett[k];
        return aus;
    }

    // ── Gebäude ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Das Fundament eines Gebäudes mit diesem Umriss (Ecken der Grundfläche): Der Boden im Haus liegt auf dem höchsten Punkt des Bodens
    /// darunter (Ecken und Rasterpunkte darin), der Sockel reicht bis zum tiefsten. Ist der Bauplatz eingeebnet (<see cref="EinebnenBis"/>), ist der
    /// Boden dort eben: Höhe = Zielhöhe, Tiefe 0 – es braucht keinen Sockel. Flach: (0, 0).
    /// </summary>
    public Fundament Fundament(IReadOnlyList<Kartenort> umriss)
    {
        if (IstFlach || umriss.Count == 0) return default;
        // ein eingeebneter Bauplatz: der Fußboden auf der Zielhöhe, ohne Sockel – auch wo das 2-m-Raster an der Wand zum Nachbarn (Reihenhaus) oder am
        // Weg schon dessen Höhe mischt (dieselbe Fläche: jede Ecke höchstens 0,25 m von einer Ecke der Einebnung; die Darstellung rechnet die Ecken selbst)
        Aktualisieren();
        foreach (var e in _einebnungen)
            if (e.Umriss.Length == umriss.Count && umriss.All(p => e.Umriss.Any(q => p.Abstand(q) <= 0.25)))
                return new Fundament(Math.Round(e.Ziel, 2, MidpointRounding.AwayFromZero), 0);
        double hoch = double.MinValue, tief = double.MaxValue;
        foreach (var h in Proben(umriss, boden: true))
            (hoch, tief) = (Math.Max(hoch, h), Math.Min(tief, h));
        return new Fundament(hoch, hoch - tief);
    }

    /// <summary>
    /// Der Boden unter einem Marktplatz: Ein Platz ist kein Haus, er bekommt nie einen Sockel. Ist er eingeebnet, wie <see cref="Fundament"/>, sonst folgt
    /// er dem Gelände (Tiefe 0, Höhe in seiner Mitte) – das Pflaster ist auf den Boden gemalt und schließt so an jeden Zugang bündig an.
    /// </summary>
    public Fundament Platzboden(IReadOnlyList<Kartenort> umriss) =>
        Fundament(umriss) is { Tiefe: > 0 } ? new Fundament(Hoehe(umriss.Average(p => p.X), umriss.Average(p => p.Z)), 0) : Fundament(umriss);

    /// <summary>Um so viel (Meter) schwankt der Boden unter einem Umriss: höchster minus tiefster Punkt nach dem Einebnen (Ecken und Rasterpunkte darin).</summary>
    public double Unebenheit(IReadOnlyList<Kartenort> umriss)
    {
        if (IstFlach || umriss.Count == 0) return 0;
        double hoch = double.MinValue, tief = double.MaxValue;
        foreach (var h in Proben(umriss, boden: true))
            (hoch, tief) = (Math.Max(hoch, h), Math.Min(tief, h));
        return hoch - tief;
    }

    /// <summary>Die Höhen unter einem Umriss: die Ecken, dazu jeder Rasterpunkt darin (vom Boden oder vom gespeicherten Raster).</summary>
    private IEnumerable<double> Proben(IReadOnlyList<Kartenort> umriss, bool boden)
    {
        foreach (var e in umriss) yield return boden ? Hoehe(e.X, e.Z) : Roh.Hoehe(e.X, e.Z);
        if (umriss.Count < 3) yield break;
        var (i0, j0, i1, j1) = Hoehenraster.Punkte(Kartenrechteck.Um(umriss)!.Value);
        for (var j = j0; j <= j1; j++)
            for (var i = i0; i <= i1; i++)
                if (Kartengeometrie.ImVieleck(new Kartenort(i * Hoehenraster.Abstand, j * Hoehenraster.Abstand), umriss))
                    yield return boden ? Punkthoehe(i, j) : Roh.Wert(i, j) / 100.0;
    }

    /// <summary>
    /// Die Hangneigung unter einem Umriss (Gebäude oder Bauzone), gemessen am gespeicherten Raster (die Einebnung der Wege zählt nicht): Der
    /// Boden ist in Fenster zu 8 × 8 m geteilt (am Boden verankert); in jedem Fenster, das den Umriss trifft, wird eine Ebene durch seine
    /// 5 × 5 Rasterpunkte gelegt (kleinste Quadrate) – deren Neigung ist das Gefälle dort, kleine Buckel heben sich auf. Ergebnis: das
    /// steilste Fenster. Flach: 0 an der Mitte des Umrisses.
    /// </summary>
    public Hanglage Hang(IReadOnlyList<Kartenort> umriss)
    {
        if (umriss.Count == 0) return default;
        var mitte = Kartengeometrie.Mitte(umriss);
        if (Roh.IstLeer) return new Hanglage(0, mitte);
        var n = (int)(Hangfenster / Hoehenraster.Abstand); // Rasterzellen je Fenster (4)
        var r = Kartenrechteck.Um(umriss)!.Value;
        var (fi0, fj0) = ((int)Math.Floor(r.X0 / Hangfenster), (int)Math.Floor(r.Z0 / Hangfenster));
        var (fi1, fj1) = ((int)Math.Floor(r.X1 / Hangfenster), (int)Math.Floor(r.Z1 / Hangfenster));
        var best = new Hanglage(-1, mitte);
        for (var fj = fj0; fj <= fj1; fj++)
            for (var fi = fi0; fi <= fi1; fi++)
            {
                var fenster = new Kartenrechteck(fi * Hangfenster, fj * Hangfenster, (fi + 1) * Hangfenster, (fj + 1) * Hangfenster);
                if (!Trifft(fenster, umriss)) continue;
                // Ebene durch die 5 × 5 Punkte: Neigung je Achse = Σ(Abstand von der Mitte · Höhe) / Σ Abstand²
                double sx = 0, sz = 0, q = 0;
                for (var b = 0; b <= n; b++)
                    for (var a = 0; a <= n; a++)
                    {
                        var h = Roh.Wert(fi * n + a, fj * n + b) / 100.0;
                        var (dx, dz) = ((a - n / 2.0) * Hoehenraster.Abstand, (b - n / 2.0) * Hoehenraster.Abstand);
                        (sx, sz, q) = (sx + dx * h, sz + dz * h, q + dx * dx);
                    }
                var gefaelle = Math.Sqrt(sx * sx + sz * sz) / q;
                if (gefaelle > best.Gefaelle) best = new Hanglage(gefaelle, fenster.Mitte);
            }
        return best.Gefaelle < 0 ? new Hanglage(0, mitte) : best;
    }

    /// <summary>Trifft das Fenster den Umriss? (Eine Ecke des einen liegt im anderen, oder Kanten schneiden sich.)</summary>
    private static bool Trifft(Kartenrechteck f, IReadOnlyList<Kartenort> umriss)
    {
        var ecken = new[] { new Kartenort(f.X0, f.Z0), new Kartenort(f.X1, f.Z0), new Kartenort(f.X1, f.Z1), new Kartenort(f.X0, f.Z1) };
        if (umriss.Any(p => f.Enthaelt(p)) || (umriss.Count >= 3 && (Kartengeometrie.ImVieleck(f.Mitte, umriss) || ecken.Any(e => Kartengeometrie.ImVieleck(e, umriss)))))
            return true;
        foreach (var (a, b) in Kartengeometrie.Strecken(umriss, umriss.Count >= 3))
            foreach (var (c, d) in Kartengeometrie.Strecken(ecken))
                if (Kartengeometrie.Schnitt(a, b, c, d) is not null) return true;
        return false;
    }
}
