using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;

namespace Reichsgilde;

/// <summary>
/// Figuren aus Blender (Teil der <c>partial class Stadtansicht</c>): je Volk ein Modell <c>figur_&lt;volk&gt;.glb</c> mit Skelett,
/// Grundkörpern („Koerper_Mann“, „Koerper_Frau“), Trachtteilen und zehn Bewegungen als Schleife am Ort (PR #141).
/// Passanten, Marktverkäufer und die Betenden im Dom setzen ihre Figuren hierüber ein.
///
/// Abspielen: Jede Figur hat einen eigenen <see cref="AnimationPlayer"/>, der nicht selbst läuft (Modus „Manual“). Das Spiel
/// zählt die Phase je Figur selbst weiter und setzt die Pose mit <see cref="AnimationPlayer.Seek"/> – so kann es Figuren
/// außerhalb des Bildes auslassen und sehr kleine (ganz herausgezoomt) seltener bewegen.
/// </summary>
public partial class Stadtansicht
{
    /// <summary>Eine eingesetzte Figur und was zum Bewegen nötig ist.</summary>
    private sealed class Figur
    {
        /// <summary>Das Modell (Wurzel der .glb); seine Eltern setzen Lage und Blickrichtung (vorne ist +Z).</summary>
        public required Node3D Modell { get; init; }
        /// <summary>Trägt sie eine brennende Fackel, und wie weit ist der Arm dafür gehoben (0 bis 1)? Gilt nah und fern, darum steht es hier.</summary>
        public bool TraegtFackel { get; set; }
        public float Fackelarm { get; set; }
        public required AnimationPlayer Spieler { get; init; }
        /// <summary>Beinlänge im Verhältnis zum Menschen (Hüfthöhe ÷ 0,92 m): So viel weiter kommt die Figur mit einem Schritt.</summary>
        public required float Beinfaktor { get; init; }
        /// <summary>Kniehöhe in Metern (mit Größe): Beim Sitzen ruht die Hüfte knapp darunter.</summary>
        public required float Kniehoehe { get; init; }
        /// <summary>Feste Nummer (Einwohner oder Platz): Startphase und Verteilung auf die Bilder.</summary>
        public required int Nummer { get; init; }
        public int Gang => PassantenGang.Wahl(Nummer);
        public bool GehtFrei => Probe && !ProbeInnen && !ProbeRuecklast && KiKlip == "Gehen";
        /// <summary>Lahm auf diesem Bein (VS-1): geht den Hinkclip (<see cref="Hinkgang"/>), sonst null. Stehen und Sitzen bleiben unverändert.</summary>
        public Reichsgilde.Core.Dynastie.Koerperseite? Hinkt { get; set; }
        public Vector3? LetzterSchritt { get; set; }
        public string Gehclip { get; set; } = "Gehen";
        /// <summary>Dauer des Clips „Gehen“ am Arbeitsmodell. Ihn zeigen dort alle ohne eigenen Gehclip, gleich welche Gangart sie haben.</summary>
        public double GehenDauer { get; set; } = 1;
        /// <summary>Alle Teile, die gezeigt werden können – zum Hervorheben bekommen sie eine helle Schicht.</summary>
        public List<MeshInstance3D> Teile { get; } = new();
        public MeshInstance3D? Hacke { get; set; }
        /// <summary>Werkzeuge der Werkstatt, die nur bei ihrer Bewegung zu sehen sind (Name des Teils → Teil, siehe <see cref="WerkstattWerkzeug"/>); nur die, die das Figurenmodell hat.</summary>
        public Dictionary<string, MeshInstance3D> Werkzeuge { get; } = new();
        public MeshInstance3D? Stab { get; set; }
        /// <summary>Trägt die Figur den Stab immer (Hirte) oder nur beim Hüten?</summary>
        public bool StabImmer { get; init; }
        public string Bewegung { get; set; } = "";
        /// <summary>Länge einer Schleife (Sekunden), Stand in der Schleife und Abspieltempo (1 = wie in Blender).</summary>
        public double Dauer { get; set; } = 1;
        public double Phase { get; set; }
        public float Takt { get; set; } = 1;
        /// <summary>Zeit, die seit der letzten gesetzten Pose vergangen ist (Figuren außerhalb des Bildes oder in einem ausgelassenen Bild).</summary>
        public double Aufgespart { get; set; }
        /// <summary>Neue Bewegung: Die Pose muss im nächsten Bild gesetzt werden, auch wenn die Figur sonst ausgelassen würde.</summary>
        public bool Neu { get; set; } = true;

        /// <summary>
        /// Nur die Darstellungsstufe hat gewechselt (Skelett ↔ gebacken, Stadtansicht.Passantenprobe.cs): Die Pose wird neu gesetzt wie bei <see cref="Neu"/>,
        /// der Ort aber ist derselbe – die Wegmessung für den Schritttakt läuft weiter (sonst fehlte beim Wechsel um Zoom 43 ein Stück Schritt, G-4 20.12.2026).
        /// </summary>
        public bool NurStufe { get; set; }
        /// <summary>Langsame Schleife (Stehen, Sitzen, Hüten: drei bis vier Sekunden, kaum Ausschlag) – sie braucht nicht jedes Bild eine neue Pose.</summary>
        public bool Langsam { get; set; }
        public bool Hervorgehoben { get; set; }
        /// <summary>Probefigur „Weg A“ (Stadtansicht.Passantenprobe.cs): MPFB-Körper mit Spielskelett, Clips nach Namen, ab Zoom 50 gebacken (VAT).</summary>
        public bool Probe { get; init; }
        /// <summary>Welche Probedatei (0 Mann, 1 Frau, <c>ProbeArten</c>).</summary>
        public int ProbeArt { get; init; }
        /// <summary>Probefigur als Bettler: kauert und bettelt statt zu stehen (Vollausbau Schritt 2).</summary>
        public bool ProbeBettler { get; init; }
        /// <summary>Probefigur mit Kiepe oder Reisigbündel auf dem Rücken: trägt ohne die Arme vorn (Vollausbau Schritt 4).</summary>
        public bool ProbeRuecklast { get; init; }
        /// <summary>Probefigur nah vor der Ego-Kamera: auch in der VAT-Stufe mit Skelett gezeichnet (Stadtansicht.Passantenprobe.cs).</summary>
        public bool ProbeNah { get; set; }
        public bool GewandFern { get; set; }
        /// <summary>Probefigur im Innenraum (Baukasten, <c>innen: true</c>): nie gebacken, das Skelett wird immer gestellt – auch wenn draußen die VAT
        /// für ihre Art läuft (sonst stand sie in der Ruhelage der Datei mit 42° abgespreizten Armen, NAS-Klicktest 2).</summary>
        public bool ProbeInnen { get; init; }
        public Func<Nahkoerper>? KoerperBauen { get; set; }
        /// <summary>Legt den Fernkörper an. Der Wert sagt, ob höchstens ein Kleidersatz je Bild backen darf (dann kann null herauskommen).</summary>
        public Func<bool, Fernkoerper?>? FernBauen { get; set; }
        public Fernkoerper? Fernleib { get; set; }
        /// <summary>Der Nahkörper steht noch in der Schlange, bis dahin ist die gebackene Fassung zu sehen (Stadtansicht.Einkleiden.cs).</summary>
        public bool NahWartet { get; set; }
        /// <summary>Die gebackene Fassung darf auch nah einspringen: nur Figuren, die <see cref="ProbeVatZeichnen"/> kennt.</summary>
        public bool FernErlaubt { get; set; }
        public bool InVatListe { get; set; }
        /// <summary>Nähert sich der Grenze, ab der sie einen Nahkörper braucht.</summary>
        public bool NahBald { get; set; }
        /// <summary>Abstand zur Blickachse in Metern, für die Reihenfolge der Schlange.</summary>
        public float Achsabstand { get; set; }
        public Nahkoerper? Koerper { get; set; }
        /// <summary>Stufe-20-Körper ohne Arbeitsmodell in einem Raum (Stadtansicht.Raumfiguren.cs), sonst null.</summary>
        public Raumkoerper? Raum { get; init; }
        /// <summary>Fingerknochen und ihre Stufe (Stadtansicht.FigurenLod.cs); null bei Figuren ohne Finger.</summary>
        public FingerStufe? Finger { get; set; }
        /// <summary>Federketten von Rock, Kleid und Schürze (Stadtansicht.Stoff.cs); null bei Figuren ohne Kettenknochen.</summary>
        public StoffFederung? Stoff { get; set; }
        public GugelKette? Zipfel { get; set; }
        /// <summary>Welche Animation der Probefigur gerade läuft (mehrere Bewegungen teilen sich einen Clip, etwa Gehen und Eilen).</summary>
        public string KiKlip { get; set; } = "";
        /// <summary>Zeit in der Animation, ab der die Schleife läuft (die Figuren aus Blender: <see cref="SchleifenAnfang"/>).</summary>
        public double Anfang { get; set; } = SchleifenAnfang;
    }

    /// <summary>Wie eine Figur aussieht: Volk, Geschlecht, Farben und Tracht.</summary>
    private sealed record FigurAussehen(Volk Volk, bool Frau, Color Gewand, Color Beinkleid, Color Haut, Color Haar, Color Kopffarbe,
        Kopfbedeckung Kopf = Kopfbedeckung.Keine, Last Last = Last.Keine, bool Schuerze = false, bool Waffenrock = false);

    /// <summary>Datei, Hüft- und Kniehöhe (Meter) und Größe je Volk – Hüfte und Knie wie in <c>tools/modelle/figuren.py</c>.
    /// Orks und Oger haben noch kein eigenes Modell: vorerst ein größerer Mensch.</summary>
    private static (string Datei, float Huefte, float Knie, Vector3 Groesse) FigurMasse(Volk volk) => volk switch
    {
        Volk.Zwerg => ("figuren/figur_zwerg", 0.58f, 0.31f, Vector3.One),
        Volk.Elb => ("figuren/figur_elb", 1.04f, 0.57f, Vector3.One),
        Volk.Halbling => ("figuren/figur_halbling", 0.53f, 0.29f, Vector3.One),
        Volk.Ork => ("figuren/figur_mensch", 0.92f, 0.50f, new Vector3(1.18f, 1.1f, 1.18f)),
        Volk.Oger => ("figuren/figur_mensch", 0.92f, 0.50f, new Vector3(1.45f, 1.35f, 1.45f)),
        _ => ("figuren/figur_mensch", 0.92f, 0.50f, Vector3.One),
    };

    /// <summary>
    /// Welche Teile der Figur zu welcher Bewegung der Werkstatt gehören (eines oder mehrere): Hammer beim Hämmern, Hobel beim Hobeln, Säge beim Sägen,
    /// Drechseleisen beim Drechseln, Schlägel und Meißel beim Behauen und Bildhauen, Stößel beim Mörsern, Kelle beim Rühren, Flakon beim Mischen, Krug beim Zapfen und Trinken, Laute beim Spielen, Dochtstab beim Kerzenziehen, Sieb beim Schöpfen, Feder beim Schreiben, Dietrich beim Knacken, Münzbeutel beim Zählen, Lappen beim Putzen, Übungsschwert beim Fechten, Rechenpfennig beim Rechnen, Münze beim Wiegen (Destillieren, Pressen und der Blasebalg brauchen keins). Ein Arbeitsplatz im Innenraum kann sie mit seinen extras „requisit“ ersetzen.
    /// </summary>
    private static readonly Dictionary<string, string[]> WerkstattWerkzeug = new()
    {
        ["Haemmern"] = new[] { "Hammer" }, ["Hobeln"] = new[] { "Hobel" }, ["Saegen"] = new[] { "Saege" }, ["Drechseln"] = new[] { "Drechseleisen" },
        ["Behauen"] = new[] { "Schlaegel", "Meissel" }, ["Bildhauen"] = new[] { "Schlaegel", "Meissel" },
        ["Moersern"] = new[] { "Stoessel" }, ["Ruehren"] = new[] { "Kelle" }, ["Mischen"] = new[] { "Flakon" },
        ["Zapfen"] = new[] { "Krug" }, ["Trinken"] = new[] { "Krug" }, ["Laute"] = new[] { "Laute" },
        ["Kerzenziehen"] = new[] { "Dochtstab" }, ["Schoepfen"] = new[] { "Sieb" }, ["Schreiben"] = new[] { "Feder" },
        ["Knacken"] = new[] { "Dietrich" }, ["Zaehlen"] = new[] { "Muenzbeutel" }, ["Putzen"] = new[] { "Lappen" }, ["Fechten"] = new[] { "Uebungsschwert" },
        ["Rechnen"] = new[] { "Rechenpfennig" }, ["Wiegen"] = new[] { "Muenze" },
    };

    /// <summary>Namen aller Werkzeugteile der Figuren (die übrigen Teile, die kein Kleid und keine Last sind, werden gelöscht).</summary>
    private static readonly HashSet<string> WerkzeugNamen = WerkstattWerkzeug.Values.SelectMany(x => x).ToHashSet();

    /// <summary>Frauen sind 5 % kleiner als Männer desselben Volks (Wunsch des Nutzers).</summary>
    private const float FrauenGroesse = 0.95f;

    /// <summary>Der Export aus Blender hält die erste Pose ein Bild lang (Blender beginnt bei Bild 1): Die Schleife läuft erst ab hier.</summary>
    private const double SchleifenAnfang = 1.0 / 24;

    private const string FigurShaderPfad = "res://assets/shader/figur.gdshader";

    /// <summary>
    /// Die Materialien der Figuren (PR #149: Zone in UV.x, feste Farbe in COLOR), eines je Tracht – die fünf Farben sind gewöhnliche Uniforms,
    /// keine Instanz-Uniforms (deren Puffer läuft im Compatibility-Renderer schon bei wenigen Figuren über, <c>figur.gdshader</c>).
    /// Die Farben kommen aus festen Paletten, es bleiben wenige Dutzend Materialien.
    /// </summary>
    private readonly Dictionary<(Color, Color, Color, Color, Color), ShaderMaterial> _figurStoffe = new();
    private static Shader? _figurShader;

    /// <summary>Das Material für eine Tracht (gemeinsam für alle Figuren mit denselben fünf Farben).</summary>
    private ShaderMaterial FigurStoff(FigurAussehen aussehen)
    {
        var schluessel = (aussehen.Gewand, aussehen.Beinkleid, aussehen.Haut, aussehen.Haar, aussehen.Kopffarbe);
        if (_figurStoffe.TryGetValue(schluessel, out var vorhanden)) return vorhanden;
        var stoff = new ShaderMaterial { Shader = _figurShader ??= GD.Load<Shader>(FigurShaderPfad) };
        stoff.SetShaderParameter("gewand", aussehen.Gewand);
        stoff.SetShaderParameter("beinkleid", aussehen.Beinkleid);
        stoff.SetShaderParameter("haut", aussehen.Haut);
        stoff.SetShaderParameter("haar", aussehen.Haar);
        stoff.SetShaderParameter("kopfbedeckung", aussehen.Kopffarbe);
        return _figurStoffe[schluessel] = stoff;
    }

    /// <summary>Dateien, deren Bewegungen schon auf Schleife gestellt sind (die Animationen teilen sich alle Figuren einer Datei).</summary>
    private readonly HashSet<string> _figurSchleifen = new();

    /// <summary>
    /// Setzt eine Figur als Kind von <paramref name="eltern"/> ein (Lage und Drehung bestimmt der Elternknoten): Grundkörper nach
    /// Geschlecht, Trachtteile nach <paramref name="aussehen"/>, Farben für Gewand, Beinkleid, Haut, Haar und Kopfbedeckung über
    /// das Material <c>figur.gdshader</c> der Tracht (Zonen im Modell, Farben als Uniforms, <see cref="FigurStoff"/>). Hacke und Stab bleiben versteckt da, bis eine
    /// Bewegung sie braucht; alle übrigen Teile werden gelöscht. Null, wenn das Modell fehlt.
    /// </summary>
    private Figur? FigurEinsetzen(Node3D eltern, FigurAussehen aussehen, int nummer, bool aussen = false)
    {
        // Ein Baukasten für alle Figuren (Nutzer 15.11.2026): Mit den Probefiguren (Standard) baut jede Stelle, die bisher das alte Rig lud
        // (Wechselstube, Wachstube, Diebesversteck, Werkräume, Ratssitzung, Barde, Prediger, Markt, Wachen, Diebe, Schiffer …), die Figur mit
        // Passanten-Skelett – immer gestellt, mit Werkzeugen, Arbeitsclips, Hockern und den Zielformen des Rocks. Nur mit --passantenprobe=0 das alte Rig.
        if (ProbeAktiv && ProbefigurEinsetzen(eltern, aussehen, nummer, null, innen: true, aussenFest: aussen) is { } baukasten)
        {
            if (aussehen.Last == Last.Hellebarde && baukasten.Werkzeuge.TryGetValue("Hellebarde", out var hellebarde))
            {
                hellebarde.Visible = true; // statt des Stabs (die Probe legt für die Hellebarde den Stab an)
                foreach (var teil in baukasten.Teile.Where(t => t.Name.ToString().StartsWith("Zub_stab"))) teil.Visible = false;
            }
            return baukasten;
        }
        var (datei, huefte, knie, groesse) = FigurMasse(aussehen.Volk);
        if (Modell(datei) is not { } szene) return null;
        var modell = szene.Instantiate<Node3D>();
        modell.Scale = groesse * (aussehen.Frau ? FrauenGroesse : 1f);
        eltern.AddChild(modell);
        var spieler = modell.GetNode<AnimationPlayer>("AnimationPlayer");
        spieler.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual; // das Spiel setzt die Pose selbst (FigurBewegen)
        if (_figurSchleifen.Add(datei))
            foreach (var name in spieler.GetAnimationList())
                spieler.GetAnimation(name).LoopMode = Animation.LoopModeEnum.Linear;

        var figur = new Figur
        {
            Modell = modell, Spieler = spieler, Nummer = nummer, StabImmer = aussehen.Last == Last.Stab,
            Beinfaktor = huefte / 0.92f * modell.Scale.Y, Kniehoehe = knie * modell.Scale.Y,
        };
        var stoff = FigurStoff(aussehen);
        var kopf = aussehen.Kopf switch
        {
            Kopfbedeckung.Strohhut => "Strohhut", Kopfbedeckung.Kapuze => "Kapuze",
            Kopfbedeckung.Haube => "Haube", Kopfbedeckung.Schleier => "Schleier", Kopfbedeckung.Eisenhut => "Eisenhut", _ => "",
        };
        var last = aussehen.Last switch { Last.Kiepe => "Kiepe", Last.Buendel => "Buendel", Last.Tasche => "Tasche", Last.Hellebarde => "Hellebarde", _ => "" };
        foreach (var teil in modell.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
        {
            var name = teil.Name.ToString();
            var behalten = name switch
            {
                "Koerper_Mann" => !aussehen.Frau,
                "Koerper_Frau" => aussehen.Frau,
                "Schuerze" => aussehen.Schuerze,
                "Waffenrock" => aussehen.Waffenrock, // Torwache (Stadtansicht.Torwache.cs); fehlt das Teil im Modell, bleibt es einfach weg
                "Hacke" or "Stab" => true,
                _ => WerkzeugNamen.Contains(name) || name == kopf || name == last,
            };
            if (!behalten)
            {
                teil.QueueFree();
                continue;
            }
            if (name == "Hacke") { figur.Hacke = teil; teil.Visible = false; }
            if (WerkzeugNamen.Contains(name)) { figur.Werkzeuge[name] = teil; teil.Visible = false; }
            if (name == "Stab") { figur.Stab = teil; teil.Visible = figur.StabImmer; }
            figur.Teile.Add(teil);
            // Ein Material für alle Teile (figur.gdshader, je Tracht): ein Zeichenaufruf je Teil.
            teil.MaterialOverride = stoff;
        }
        BewegungSetzen(figur, "Stehen");
        return figur;
    }

    /// <summary>
    /// Wechselt die Bewegung (eine der zehn Schleifen). Die Startphase kommt aus der Nummer, damit nicht alle im Gleichschritt gehen.
    /// Die Hacke erscheint nur beim Hacken, der Stab beim Hüten (der Hirte trägt ihn immer), Hammer, Hobel, Säge, Drechseleisen, Schlägel und Meißel
    /// bei ihrer Werkstattbewegung. <paramref name="werkzeug"/> ersetzt deren Teile (leer: keines, z. B. an der Steinsäge der Steinmetzei); null: die der Bewegung.
    /// </summary>
    private static void BewegungSetzen(Figur f, string bewegung, float takt = 1, string[]? werkzeug = null)
    {
        f.Takt = takt;
        if (f.Raum is not null) { RaumBewegungSetzen(f, bewegung); return; }
        if (f.Probe) { ProbeBewegungSetzen(f, bewegung, takt); return; }
        if (f.Bewegung == bewegung) return;
        f.Bewegung = bewegung;
        f.Spieler.Play(bewegung);
        f.Dauer = Math.Max(0.1, f.Spieler.GetAnimation(bewegung).Length - SchleifenAnfang);
        f.Phase = (Streuung(f.Nummer, 131) & 0xFFFF) / 65536.0 * f.Dauer;
        f.Neu = true;
        f.Langsam = bewegung is "Stehen" or "Sitzen" or "Hueten" or "Beten" or "Knien";
        if (f.Hacke is not null) f.Hacke.Visible = bewegung == "Hacken";
        var sichtbar = werkzeug ?? (WerkstattWerkzeug.TryGetValue(bewegung, out var teile) ? teile : Array.Empty<string>());
        foreach (var (name, teil) in f.Werkzeuge) teil.Visible = sichtbar.Contains(name);
        if (f.Stab is not null) f.Stab.Visible = f.StabImmer || bewegung == "Hueten";
    }

    /// <summary>Zählt die Phase um <paramref name="sekunden"/> (echte Zeit, mal Abspieltempo) weiter und setzt die Pose.</summary>
    private static void FigurBewegen(Figur f, double sekunden, float? weg = null)
    {
        if (f.Raum is { } raum)
        {
            f.Phase = (f.Phase + sekunden * f.Takt) % f.Dauer;
            RaumPoseStellen(f, raum);
            f.Neu = false;
            return;
        }
        bool vat = f.Probe && !f.ProbeInnen && _probeVat && !f.ProbeNah && _probeArtFertigStatisch[f.ProbeArt];
        // In der gebackenen Stufe fordert ProbeVatEintragen seinen Satz an, hier läuft bis dahin nur das Skelett
        bool hinktAmSkelett = vat && HinktAmSkelett(f);
        if (hinktAmSkelett) vat = false;
        if (f.GehtFrei)
        {
            // Tatsächlicher Weg nach Ausweichen und Bremsen. Bei Erstkontakt
            // und Ortswechsel aus dem Takt der Bewegungsplanung fortsetzen.
            double meter = weg ?? sekunden * f.Takt * ProbeArten[f.ProbeArt].GehTempo * f.Modell.Scale.Y;
            var profil = PassantenGang.Profil(f.ProbeArt, f.Gang);
            // Der Takt gehört zum gezeigten Clip: Am Arbeitsmodell ist das „Gehen“, solange die Figur keinen eigenen Gehclip hat (gebacken: GebackeneZeile).
            bool stadtkoerper = Stadtgewand(f) && (f.Koerper is not null || f.Fernleib is not null);
            // Hinkend sind Schrittpaar und Dauer kürzer; die gebackenen Arbeitsfiguren kennen nur den gesunden Gang.
            double umlauf = !stadtkoerper && (vat ? f.ProbeArt < 2 : f.Gehclip == "Gehen") ? meter / (ProbeArten[f.ProbeArt].GehTempo * f.GehenDauer * f.Modell.Scale.Y)
                : f.Hinkt is not null ? Hinkgang.Aus(profil).Fortschritt(meter, GangMass(f)) : profil.Fortschritt(meter, GangMass(f));
            f.Phase = (f.Phase + f.Dauer * umlauf) % f.Dauer;
        }
        else f.Phase = Mathf.PosMod(f.Phase + sekunden * f.Takt, f.Dauer); // rückwärts (Takt negativ), wenn der Handkarren zurücksetzt
        if (vat)
        {
            f.Zipfel?.Reset();
            if (Stadtgewand(f)) KoerperStellen(f, sekunden, true);
            f.Neu = false;
            return;
        }
        if (!hinktAmSkelett && KoerperStellen(f, sekunden, false)) { f.Neu = false; return; }
        f.Spieler.Seek(f.Anfang + f.Phase, true);
        f.Zipfel?.Stellen((float)sekunden, f.Neu);
        StoffNachPose(f); // nach einem Clipwechsel beginnt die Stofffeder aus der gebackenen Haltung (Stadtansicht.Stoff.cs)
        FingerMischen(f); // Überblendung Griff ↔ Ruhehand (Stadtansicht.FigurenLod.cs)
        f.Neu = false;
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Rechenzeit: nur Figuren im Bild, ganz herausgezoomt seltener
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Ab dieser sichtbaren Höhe (Meter) bewegen sich die Figuren nur jedes zweite Bild (mittlere Zoomstufe 50 m) …</summary>
    private const float FigurenHalbeRateAb = 43f;
    /// <summary>… und ab dieser nur jedes dritte (weite Stufe 100 m; der gewohnte Zoom 95 ohne Pixel-Look bleibt bei jedem zweiten); die nahe Stufe 25 bewegt jedes Bild. Die Figuren sind nach ihrer Nummer gestaffelt, nie alle im selben Bild.</summary>
    private const float FigurenDrittelRateAb = 98f;

    /// <summary>Langsame Schleifen bekommen nur jedes dritte Bild eine neue Pose (bei 60 Bildern je Sekunde noch 20 – das Atmen sieht gleich aus).</summary>
    private const int LangsamTeiler = 3;

    /// <summary>Bis zu dieser sichtbaren Höhe (Meter, nahe Zoomstufe 25 m) werfen Passanten Schatten; bei 50 und 100 m wirft <see cref="PassantenFleckenAktualisieren"/> stattdessen den Schatten über einfache Stellvertreter (echte Schatten aller Teile wären dort teuer im Schattendurchgang).</summary>
    private const float PassantenSchattenBisZoom = 37f;

    private readonly Sichtebene[] _bildEbenen = new Sichtebene[6];

    /// <summary>Sichtkegel der freien Kamera (nur Prüfhilfe, nicht Ego); <see cref="_bildEbenenFreiAnzahl"/> 0 = keine (siehe Bildsicht.cs).</summary>
    private readonly Sichtebene[] _bildEbenenFrei = new Sichtebene[6];
    private int _bildEbenenFreiAnzahl;
    private Transform3D _stadtLage = Transform3D.Identity;
    private bool _stadtVerdeckt;
    private int _figurenBild, _figurenTeiler = 1;
    private bool _passantenSchatten = true;
    private double _figurenZeit;
    private int _figurenBewegt;

    /// <summary>Einmal je Bild: Sichtfeld der Kamera und wie oft sich die Figuren bewegen.</summary>
    private void FigurenBildVorbereiten()
    {
        var ebenen = _kamera.GetFrustum();
        for (var i = 0; i < _bildEbenen.Length && i < ebenen.Count; i++) _bildEbenen[i] = new Sichtebene(ebenen[i].Normal.X, ebenen[i].Normal.Y, ebenen[i].Normal.Z, ebenen[i].D);
        // Die freie Kamera (perspektivisch) sieht oft etwas anderes als der Kasten der nachgezogenen Spielkamera; was sie sieht, gilt auch als im Bild.
        // Ego bleibt wie bisher (die Spielkamera zentriert dort auf die Figur).
        _bildEbenenFreiAnzahl = 0;
        if (_freieKamera is { Current: true } frei && frei is not EgoKamera)
        {
            var kegel = frei.GetFrustum();
            for (var i = 0; i < _bildEbenenFrei.Length && i < kegel.Count; i++, _bildEbenenFreiAnzahl++)
                _bildEbenenFrei[i] = new Sichtebene(kegel[i].Normal.X, kegel[i].Normal.Y, kegel[i].Normal.Z, kegel[i].D);
        }
        _figurenTeiler = _kamera.Size >= FigurenDrittelRateAb ? 3 : _kamera.Size >= FigurenHalbeRateAb ? 2 : 1;
        var schatten = _kamera.Size <= PassantenSchattenBisZoom || PassantenSchattenArt == FigurSchattenArt.Echt;
        if (schatten != _passantenSchatten) { _passantenSchatten = schatten; foreach (var p in _passanten.Values) if (p.Figur is { } f) FigurSchatten(f, schatten); }
        _stadtLage = GlobalTransform;
        _stadtVerdeckt = _raum is not null && !NeubauInnenAktiv; // in der Raumansicht sieht man die Stadt nicht
        _figurenBild++;
        NahkoerperZuteilen(); // höchstens ein neuer Nahkörper je Bild (Stadtansicht.Einkleiden.cs)
    }

    /// <summary>Schaltet den Schattenwurf aller Teile einer Figur (nur Passanten, je nach Zoomstufe, <see cref="PassantenSchattenBisZoom"/>).</summary>
    private static void FigurSchatten(Figur f, bool an)
    {
        var einstellung = an ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off;
        foreach (var teil in f.Teile)
            if (IsInstanceValid(teil)) teil.CastShadow = einstellung;
    }

    /// <summary>Liegt der Punkt (in Koordinaten der Stadt) im Bild – mit 1,5 m Rand, damit auch Kopf und Füße am Rand mitzählen?</summary>
    private bool ImBild(Vector3 punkt) => ImBild(punkt, 1.5f);

    /// <summary>Wie <see cref="ImBild(Vector3)"/>, mit einem Rand von <paramref name="rand"/> Metern um das Bild.</summary>
    private bool ImBild(Vector3 punkt, float rand)
    {
        if (_stadtVerdeckt) return false;
        punkt = _stadtLage * punkt;
        return Bildsicht.ImBild(_bildEbenen, _bildEbenenFrei.AsSpan(0, _bildEbenenFreiAnzahl), punkt.X, punkt.Y, punkt.Z, rand); // Die Ebenen zeigen nach außen
    }

    /// <summary>
    /// Bewegt eine sichtbare Figur um <paramref name="sekunden"/> weiter, aber nur, wenn sie im Bild ist, und ganz herausgezoomt nur jedes
    /// zweite oder dritte Bild (über die Nummer verteilt), langsame Schleifen noch dreimal seltener (Raumfiguren rund 60-mal je Sekunde, <see cref="FigurenLod.HaltungJetzt"/>). Die ausgelassene Zeit wird nachgeholt,
    /// damit das Tempo stimmt.
    /// </summary>
    private void FigurImBildBewegen(Figur f, Vector3? lage, double sekunden) // lage in Koordinaten der Stadt; null = ohne Prüfung (Innenraum)
    {
        f.Aufgespart += sekunden;
        if (lage is { } l && !ImBild(l)) { f.LetzterSchritt = null; return; }
        var gewand = Stadtgewand(f);
        if (gewand && !_probeVat && ProbeStufe == "auto" && _ego is null && ProbeArtGebacken(f.ProbeArt))
        {
            // Orthogonale Kamera: Abstand zur Blickachse wie bei der Stofffeder.
            var v = f.Modell.GlobalPosition - _kamera.GlobalPosition;
            var achse = _kamera.GlobalBasis.Z;
            f.Achsabstand = (v - achse * v.Dot(achse)).Length();
            f.GewandFern = FigurenLod.GewandFern(f.GewandFern, _kamera.Size, f.Achsabstand);
            f.NahBald = f.GewandFern && FigurenLod.NahBald(_kamera.Size, f.Achsabstand);
            f.FernErlaubt = f.InVatListe;
        }
        else f.GewandFern = f.NahBald = f.FernErlaubt = false;
        float? weg = null;
        if (f.GehtFrei && lage is { } ort)
        {
            if (sekunden <= 0) weg = 0;
            else if ((!f.Neu || f.NurStufe) && f.LetzterSchritt is { } alt && ort.DistanceSquaredTo(alt) < 1f)
                weg = new Vector2(ort.X - alt.X, ort.Z - alt.Z).Length();
            f.LetzterSchritt = ort;
        }
        else f.LetzterSchritt = null;
        f.NurStufe = false;
        if (!FigurenLod.HaltungJetzt(f.Neu || f.GehtFrei || gewand, f.Raum is not null, sekunden, _figurenBild, f.Raum?.Reihe ?? f.Nummer, _figurenTeiler * (f.Langsam ? LangsamTeiler : 1), _raumTeiler, f.Aufgespart)) return;
        FigurBewegen(f, f.Aufgespart, weg);
        f.Aufgespart = 0;
        _figurenBewegt++;
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Hervorheben
    // ═════════════════════════════════════════════════════════════════════════

    private static StandardMaterial3D? _hervorhebung;

    /// <summary>Hebt eine Figur hell hervor (Maus darüber, ausgewählt): eine warme Schicht über allen Teilen, für alle Figuren dieselbe.</summary>
    private static void FigurHervorheben(Figur f, bool an)
    {
        if (f.Hervorgehoben == an) return;
        f.Hervorgehoben = an;
        _hervorhebung ??= new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            BlendMode = BaseMaterial3D.BlendModeEnum.Add,
            AlbedoColor = new Color(1f, 0.85f, 0.45f, 0.35f),
        };
        foreach (var teil in f.Teile)
        {
            if (!IsInstanceValid(teil)) continue;
            teil.MaterialOverlay = an ? _hervorhebung : null;
        }
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Farben
    // ═════════════════════════════════════════════════════════════════════════

    private static readonly Color[] Beinkleidfarben =
    {
        new(0.30f, 0.26f, 0.22f), new(0.24f, 0.24f, 0.26f), new(0.36f, 0.30f, 0.20f), new(0.20f, 0.22f, 0.28f), new(0.40f, 0.36f, 0.30f),
    };

    /// <summary>Haarfarben je Volk: Elben hell oder silbern, Zwerge oft rot, Halblinge braun.</summary>
    private static Color[] Haarfarben(Volk volk) => volk switch
    {
        Volk.Elb => new[] { new Color(0.85f, 0.78f, 0.55f), new Color(0.80f, 0.80f, 0.78f), new Color(0.70f, 0.60f, 0.38f), new Color(0.22f, 0.16f, 0.12f) },
        Volk.Zwerg => new[] { new Color(0.55f, 0.25f, 0.12f), new Color(0.38f, 0.25f, 0.14f), new Color(0.12f, 0.10f, 0.09f), new Color(0.62f, 0.38f, 0.18f) },
        Volk.Halbling => new[] { new Color(0.45f, 0.24f, 0.12f), new Color(0.38f, 0.25f, 0.14f), new Color(0.72f, 0.58f, 0.32f) },
        _ => new[] { new Color(0.25f, 0.17f, 0.10f), new Color(0.38f, 0.25f, 0.14f), new Color(0.72f, 0.58f, 0.32f), new Color(0.12f, 0.10f, 0.09f), new Color(0.55f, 0.25f, 0.12f) },
    };

    private static readonly Color GrauesHaar = new(0.62f, 0.60f, 0.58f);

    /// <summary>Ob die Figur eine Frau ist: das Geschlecht des Arbeiters im Kern; bei Ersatzfiguren (ohne Arbeiter) wie bisher jede <paramref name="jede"/>-te Figur unter Menschen.</summary>
    private static bool FrauVon(Arbeiterbild bild, int nummer, uint jede) => bild.Frau ?? (bild.Volk == Volk.Mensch && Streuung(nummer, 53) % jede == 0);

    /// <summary>Haarfarbe der Figur: die des Arbeiters im Kern (wie im Porträt); ohne (Ersatzfiguren, Orks, Oger) aus der Palette des Volks nach der Nummer.</summary>
    private static Color HaarVon(Arbeiterbild bild, int nummer)
    {
        if (bild.Haar is { } h && h != Haarfarbe.Kahl) return PortraetAnzeige.Farbe(h);
        var haare = Haarfarben(bild.Volk);
        return haare[nummer * 5 % haare.Length];
    }

    /// <summary>Hautfarbe: Elben etwas heller, Zwerge etwas rötlicher, Orks grün, Oger grau.</summary>
    private static Color HautVon(Volk volk) => volk switch
    {
        Volk.Elb => new Color(0.92f, 0.80f, 0.70f),
        Volk.Zwerg => new Color(0.82f, 0.60f, 0.48f),
        Volk.Ork => new Color(0.42f, 0.52f, 0.30f),
        Volk.Oger => new Color(0.55f, 0.52f, 0.46f),
        _ => Hautfarbe,
    };

    private static readonly Color Hautfarbe = new(0.85f, 0.68f, 0.55f);

    /// <summary>Aussehen einer Figur ohne Einwohner (Gläubige der Messe, Marktverkäufer): Volk, Geschlecht und Farben aus der Nummer.</summary>
    private static FigurAussehen AussehenAusNummer(int nummer, Color? gewand = null, bool schuerze = false)
    {
        var volk = (nummer % 4) switch { 1 => Volk.Zwerg, 2 => Volk.Elb, 3 => Volk.Halbling, _ => Volk.Mensch };
        var frau = Streuung(nummer, 53) % 2 == 0;
        var haare = Haarfarben(volk);
        return new FigurAussehen(volk, frau, gewand ?? Gewandfarben[nummer * 3 % Gewandfarben.Length], Beinkleidfarben[nummer % Beinkleidfarben.Length],
            HautVon(volk), haare[nummer * 5 % haare.Length], Leinenfarbe, frau ? Kopfbedeckung.Haube : Kopfbedeckung.Keine, Last.Keine, schuerze);
    }
}
