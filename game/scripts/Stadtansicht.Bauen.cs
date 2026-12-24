using Godot;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Bauwesen in der Stadt – neunter Teil der <c>partial class Stadtansicht</c>.
///
/// Der Kern (<c>w.Bauen</c>) kennt Grundstücke: die Wohnhäuser der Häuser, neue Werkstätten und Bauplätze nach einem Abriss.
/// Die Darstellung liest sie jedes Bild und baut je Grundstück ein Modell – aber nur, wenn sich sein Stand ändert:
///   • <b>Wohnhaus</b> (bewohnt oder Leerstand, vernagelt): <see cref="SpielhausModell"/> auf der Fläche des Grundstücks.
///   • <b>Baustelle</b> (Neubau, Sanierung, Abriss): Fundament, wachsende Mauern, Gerüst und Holzstapel; vier Baustufen bis „fertig".
///   • <b>Bauplatz</b>: Wiese mit Pflöcken und Schnur.
///   • Eine fertige neue <b>Werkstatt</b> zeichnet <see cref="BetriebHinzufuegen"/> wie jede andere (das Modell nach Beruf).
/// Die Ereignisse des Kerns (BauBegonnen, BauFertig, Abgerissen, BauplatzBebaut) müssen dafür nicht einzeln abonniert werden:
/// Der Stand der Grundstücke ist die Quelle – das gilt auch nach dem Laden eines Spielstands.
///
/// Dazu der <b>Baumodus</b>: Die Bauzonen der Karte erscheinen als farbige Flächen mit 2-m-Raster (Farbe je Lage), und ein
/// Umriss folgt der Maus, grün oder rot nach <c>BauVerboten</c> (Bauherr: Stand, Handwerk, Geld; dann der Platz), mit dem Grund als Text. R dreht, Klick setzt.
/// Die Oberfläche (<c>BauAnzeige</c>) wählt das Gebäude und fragt vor dem Bauen nach; hier wird nur gezeigt und die Eingabe gelesen.
/// </summary>
public partial class Stadtansicht
{
    /// <summary>Der Vorplatz vor jedem neuen Gebäude (Meter) – die Hausfront liegt so weit hinter der Vorderkante der Fläche.</summary>
    private const float Vorplatz = 2f;

    private sealed class Grundstuecksbild
    {
        public Node3D? Modell { get; set; }
        /// <summary>Die Baustelle, die gerade unsichtbar entsteht (<see cref="BauArbeit"/>), und der Stand, für den sie gilt.</summary>
        public Node3D? Neu { get; set; }
        public string NeuStand { get; set; } = "";
        public Rohbau? Bau { get; set; }
        /// <summary>Für diesen Neubau fehlt das Modell: Statt des Rohbaus stehen die vier alten Baustufen, sie wachsen über <see cref="Stand"/> mit.</summary>
        public bool Ersatz { get; set; }
        /// <summary>Was zuletzt gebaut wurde – nur bei Änderung neu bauen.</summary>
        public string Stand { get; set; } = "";
        /// <summary>Wo es steht – ist das Grundstück weg, wird nur dort das Gras neu gerechnet.</summary>
        public Grundriss? Grundriss { get; set; }
    }

    private readonly Dictionary<int, Grundstuecksbild> _grundstuecksbilder = new();

    private static Vector3 Mitte3(Grundriss g) => new((float)g.X, 0, (float)g.Z);
    private static float DrehungY(Grundriss g) => g.Drehung * Mathf.Pi / 2;
    private static Vector3 Mitte3(Hausflaeche f) => new((float)f.X, 0, (float)f.Z);

    /// <summary>Drehung eines Hauses in Godot (ein Wohnhausplatz der Karte darf schräg stehen, <c>Bauwesen.Flaeche</c>).</summary>
    private static float DrehungY(Hausflaeche f) => Mathf.DegToRad((float)f.DrehungGrad);

    // ═════════════════════════════════════════════════════════════════════════
    //  Grundstücke
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Jedes Bild: Modelle der Grundstücke anlegen, bei Änderungen neu bauen, verschwundene entfernen.</summary>
    // Der Spieler bleibt drinnen: derselbe Raum im neu gebauten Haus (gibt es ihn dort nicht, die Wohnstube). Ohne Innenraum im Haus der alte Raum unter der Stadt.
    private void InnenNachNeubau()
    {
        if (_innen is not { } hier || _raum is not { } raum) return;
        var bleibt = Zugaengliche(hier).Any(r => r.Kennung == raum.Kennung);
        RaumZeigen(bleibt ? raum : hier.Raeume[0], melden: !bleibt);
        if (bleibt) InnenRaeumeGeaendert?.Invoke(); // das neue Haus kann mehr Räume haben: Raumleiste neu
    }

    private void GrundstueckeAktualisieren()
    {
        if (_simulation?.Wirtschaft is not { } w || !w.Bauen.IstAktiv) return;
        _staubZeit = BauStaub.Uhr(_staubZeit, GetProcessDeltaTime(), _simulation.Takt.IstPausiert); // Stadtansicht.S2.cs
        var schicht = Bauschicht(w);
        S2ProbeSetzen();
        UmbautenAktualisieren();
        BauauftraegeWeiter(); // Baustellen entstehen über mehrere Bilder (Stadtansicht.Bauauftrag.cs)
        var minute = _simulation.Zeit.VergangeneMinuten;
        var vorhanden = new HashSet<int>();
        var drinnen = false; // stand der Spieler in einem Innenraum, dessen Haus jetzt neu gebaut wird?
        foreach (var g in w.Bauen.Grundstuecke)
        {
            // Eine fertige neue Werkstatt zeichnet der Betrieb selbst (BetriebHinzufuegen); steht sie leer, das leere Haus.
            if (g.Art == Grundstuecksart.Werkstatt && g.Arbeit is null) continue;
            vorhanden.Add(g.Nummer);
            var stand = StandVon(g, w, minute);
            if (!_grundstuecksbilder.TryGetValue(g.Nummer, out var bild))
            {
                _grundstuecksbilder[g.Nummer] = bild = new Grundstuecksbild();
                // Die Plätze der Karte hängen die Haustür ans Gassennetz (wie die alten Spielhäuser); Neubauten bleiben außen vor.
                if (g.Kennung is not null && g.Art == Grundstuecksart.Wohnhaus)
                {
                    var eingang = w.Bauen.Flaeche(g).Eingang;
                    AnWegAnschliessen(new Vector3((float)eingang.X, 0, (float)eingang.Z));
                }
            }
            if (bild.Stand == stand)
            {
                if (bild.Neu is { } ueberholt) { if (IsInstanceValid(ueberholt)) KnotenEntfernen(ueberholt); bild.Neu = null; } // der alte Stand gilt wieder
                if (bild.Bau is { } bau && g.FertigAb is { } ende)
                    BaustelleSetzen(bau, BauHoehe.Anteil(minute, ende, BauDauer(g, w)), schicht);
                continue;
            }
            if (bild.Neu is { } wartet)
            {
                if (bild.NeuStand == stand && IsInstanceValid(wartet)) continue; // entsteht schon
                KnotenEntfernen(wartet); // überholt: der angefangene Aufbau verfällt
                bild.Neu = null;
            }
            var uhr = Ladezeit.Uhr();
            var (dieses, neuerStand, grundriss) = (bild, stand, g.Grundriss);
            GrundstueckModell(g, w, minute, BauVerteilt, (modell, bau, ersatz) =>
            {
                if (dieses.Bau is { } alt) RohbauFreigeben(alt);
                var drinnenDort = dieses.Modell is not null && HausInnenAustragen(dieses.Modell);
                if (dieses.Modell is not null) KnotenEntfernen(dieses.Modell);
                (dieses.Modell, dieses.Bau, dieses.Ersatz, dieses.Stand, dieses.Grundriss, dieses.Neu) = (modell, bau, ersatz, neuerStand, grundriss, null);
                if (modell is not null) modell.Visible = true;
                GrasGrundstueck(grundriss); // der Grasteppich weicht dem Haus (Stadtansicht.Gras.cs)
                if (drinnenDort) InnenNachNeubau();
            }, wurzel => (dieses.Neu, dieses.NeuStand) = (wurzel, neuerStand));
            Ladezeit.Dazu("Neubau: Grundstück neu (GrundstueckModell)", uhr);
        }
        foreach (var nummer in _grundstuecksbilder.Keys.Where(n => !vorhanden.Contains(n)).ToList())
        {
            if (_grundstuecksbilder[nummer].Neu is { } wartet && IsInstanceValid(wartet)) KnotenEntfernen(wartet);
            if (_grundstuecksbilder[nummer].Bau is { } alt) RohbauFreigeben(alt);
            if (_grundstuecksbilder[nummer].Modell is { } modell)
            {
                drinnen |= HausInnenAustragen(modell);
                KnotenEntfernen(modell);
            }
            // ein Grundstück ist weg (bebauter Bauplatz, Umzug): nur die Kacheln um seine Fläche neu, nicht der ganze Teppich in einem Bild
            if (_grundstuecksbilder[nummer].Grundriss is { } flaeche) GrasGrundstueck(flaeche);
            _grundstuecksbilder.Remove(nummer);
        }
        // Zieht der Spieler um, steht seine Wohnstube im neuen Haus: Die Kamera fährt dorthin, wenn er es betritt.
        if (_wohnhausAnsicht is not null && _spielerKonto is { } spieler && w.Bauen.Wohnhaus(spieler) is { } haus)
            _wohnhausAnsicht.Mitte = Mitte3(haus.Grundriss);
        if (drinnen) InnenNachNeubau();
    }

    /// <summary>
    /// Bevor ein Haus neu gebaut oder entfernt wird: Der Innenraum des eigenen Wohnhauses hängt am Haus (Stadtansicht.Neubau.cs, Stadtansicht.Wohnraeume.cs)
    /// und geht mit ihm. Seine Klickflächen, Flammen, Figuren, Raumzustände und das Schwarze Buch stehen aber in den Listen der Innenansicht, die jeden Umbau überdauert –
    /// blieben sie dort, griffe das nächste Betreten oder Verlassen auf gelöschte Knoten zu und bräche mit fester Kamera ab.
    /// Gibt true zurück, wenn der Spieler gerade in diesem Innenraum steht.
    /// </summary>
    private bool HausInnenAustragen(Node3D haus)
    {
        if (_wohnhausAnsicht is not { } a) return false;
        bool Weg(Node3D? knoten) => knoten is null || !IsInstanceValid(knoten) || knoten == haus || haus.IsAncestorOf(knoten);
        var drinnen = _innen == a && _raum is not null && _neubauInnen is { } wurzel && IsInstanceValid(wurzel) && haus.IsAncestorOf(wurzel);
        if (drinnen) // offenes Buch oder offener Gegenstand: schließen, solange die Knoten noch da sind
        {
            BuchSchauAbbrechen();
            GegenstandSchauAbbrechen();
        }
        a.Raumklicks.RemoveAll(k => Weg(k));
        a.Flammen.RemoveAll(f => Weg(f.Flamme));
        a.Besucher.RemoveAll(f => Weg(f.Koerper));
        // Raumzustände sind nur Funktionen ohne Knoten: Hinter denen der festen Räume stehen allein die dieses Hauses (nur im eigenen Haus gibt es „InteriorRoot…“)
        if (a.Raumzustaende.Count > _wohnhausFesteZustaende && haus.FindChild("InteriorRoot*", true, false) is not null)
            a.Raumzustaende.RemoveRange(_wohnhausFesteZustaende, a.Raumzustaende.Count - _wohnhausFesteZustaende);
        if (_buchStaende.TryGetValue((a, BuchArt.Schwarz), out var buch) && Weg(buch.Buch)) _buchStaende.Remove((a, BuchArt.Schwarz));
        if (_neubauHaeuser.TryGetValue(a.Kennung, out var gemerkt) && Weg(gemerkt)) _neubauHaeuser.Remove(a.Kennung); // das neue Haus trägt sich selbst ein (NeubauMerken)
        return drinnen;
    }

    /// <summary>Alles, woran sich das Bild eines Grundstücks ändert, als Text – gleicher Text, gleiches Bild.</summary>
    private string StandVon(Grundstueck g, Stadtwirtschaft w, long minute)
    {
        var k = g.Besitzer;
        var bau = g.Arbeit is null && k is { } b && b.WohnhausFertigAb is { } f && f > minute;
        // Brand: erst brennt es (Flammen, dann Schwelen; Stadtansicht.Feuer.cs), danach steht bis zur Instandsetzung das Gerüst
        var brand = g.Arbeit is null && k is { } b2 && WohnhausBrandStart(b2, w, minute) is { } start ? (BrandLaeuft(WohnhausKennung(b2), start, minute) ? "brennt" : "instand") : "-";
        var ersatz = _grundstuecksbilder.TryGetValue(g.Nummer, out var bild) && bild.Ersatz;
        var stufe = g.Arbeit == Bauarbeit.Neubau && S2Aktiv && !ersatz ? -1 : g.Arbeit is not null ? BaustufeVon(g, w, minute) : -1;
        return $"{g.Art}|{g.Zustand}|{g.Arbeit}|{g.Stufe}|{k?.Inhaber}|{k?.IstBankrott}|{k?.IstErloschen}|{bau}|{brand}|{stufe}|{g.Betriebsart}";
    }

    /// <summary>
    /// Das Bild eines Grundstücks. <paramref name="fertig"/> bekommt es (mit Rohbau und „ohne Rohbaumodell“), sofort oder bei einem verteilten Neubau
    /// später; dann meldet <paramref name="begonnen"/> vorher den noch unsichtbaren Knoten.
    /// </summary>
    private void GrundstueckModell(Grundstueck g, Stadtwirtschaft w, long minute, bool verteilt, Action<Node3D?, Rohbau?, bool> fertig, Action<Node3D> begonnen)
    {
        if (g.Zustand == Bauzustand.Baustelle) { BaustellenModell(g, w, minute, verteilt, fertig, begonnen); return; }
        var ersatz = _grundstuecksbilder[g.Nummer].Ersatz;
        fertig(StehendesModell(g, w, minute), null, ersatz);
    }

    private Node3D? StehendesModell(Grundstueck g, Stadtwirtschaft w, long minute)
    {
        var gr = w.Bauen.Flaeche(g);
        switch (g.Zustand)
        {
            case Bauzustand.Bewohnt or Bauzustand.Leerstand when g.Art == Grundstuecksart.Wohnhaus && g.Besitzer is { } k:
            {
                var leer = !k.IstAktiv;
                var bau = k.WohnhausFertigAb is { } f && f > minute;
                var brandStart = WohnhausBrandStart(k, w, minute);
                long? brennt = brandStart is { } start && BrandLaeuft(WohnhausKennung(k), start, minute) ? start : null;
                if (k == _spielerKonto && !leer && _brandVorgabe.Remove("haus")) // --brand=haus: das eigene Wohnhaus brennt, nur in der Darstellung
                    brennt = minute;
                return SpielhausModell(Mitte3(gr), DrehungY(gr), (float)gr.Breite, (float)gr.Tiefe, HausFront(gr), g.Stufe, bau, brandStart is not null || brennt is not null, leer,
                    leer ? null : Besitzerfarbe(k), WohnhausKennung(k), k.Inhaber, leer ? $"Leerstand, {(k.IstBankrott ? "bankrott" : "erloschen")}" : null, brennt: brennt, volk: NeubauVolk(w, k));
            }
            case Bauzustand.Bauplatz:
                return BauplatzModell(g, w);
            default:
                return null;
        }
    }

    /// <summary>
    /// Wie viel Vorplatz die Fläche vor der Hausfront enthält: Neubauten nach den Normmaßen (10 oder 14 m tief) haben 2 m davor;
    /// die Wohnhausplätze der Karte (8 m tief, auch als Bauplatz und beim Neubau „eingepasst“) reichen mit der Hausfront bis an die Gasse.
    /// </summary>
    private static float VorplatzVon(Hausflaeche g) => g.Tiefe > 9 ? Vorplatz : 0;

    /// <summary>Lokale z-Koordinate der Hausfront (die Mitte der Fläche ist 0, vorne ist +z).</summary>
    private static float HausFront(Hausflaeche g) => (float)g.Tiefe / 2 - VorplatzVon(g);

    public static string BaustellenKennung(Grundstueck g) => "baustelle:" + g.Nummer;
    public static string BauplatzKennung(Grundstueck g) => "bauplatz:" + g.Nummer;

    private MeshInstance3D Platte(Node3D eltern, Vector3 mitte, Vector2 groesse, Color farbe)
    {
        var platte = new MeshInstance3D { Mesh = new PlaneMesh { Size = groesse }, MaterialOverride = Stoff(farbe), Position = mitte };
        eltern.AddChild(platte);
        return platte;
    }

    // ── Bauplatz ────────────────────────────────────────────────────────────

    /// <summary>Ein freier Bauplatz: helle Wiese, vier Pflöcke mit roten Spitzen und eine Schnur ringsum.</summary>
    private Node3D BauplatzModell(Grundstueck g, Stadtwirtschaft w)
    {
        var gr = w.Bauen.Flaeche(g);
        var (breite, tiefe) = ((float)gr.Breite, (float)gr.Tiefe);
        var wurzel = new Node3D { Name = $"Bauplatz_{g.Nummer}", Position = AufFundament(Mitte3(gr), DrehungY(gr), new Vector2(breite, tiefe)), Rotation = new Vector3(0, DrehungY(gr), 0) };
        AddChild(wurzel);
        GruppenSockel(wurzel, DrehungY(gr), new Vector2(breite, tiefe));
        Platte(wurzel, new Vector3(0, 0.03f, 0), new Vector2(breite - 0.3f, tiefe - 0.3f), new Color(0.56f, 0.68f, 0.32f));
        Platte(wurzel, new Vector3(-breite * 0.15f, 0.04f, tiefe * 0.1f), new Vector2(breite * 0.3f, tiefe * 0.25f), new Color(0.42f, 0.34f, 0.22f)); // aufgewühlte Erde
        var holz = Stoff(Holz);
        var rot = Stoff(new Color(0.78f, 0.18f, 0.14f));
        var schnur = Stoff(new Color(0.88f, 0.84f, 0.70f));
        var (hx, hz) = (breite / 2 - 0.3f, tiefe / 2 - 0.3f);
        foreach (var (x, z) in new[] { (-hx, -hz), (hx, -hz), (hx, hz), (-hx, hz) })
        {
            Quader(new Vector3(x, 0.7f, z), new Vector3(0.2f, 1.4f, 0.2f), holz, wurzel);
            Quader(new Vector3(x, 1.5f, z), new Vector3(0.24f, 0.26f, 0.24f), rot, wurzel);
        }
        Quader(new Vector3(0, 1.1f, -hz), new Vector3(2 * hx, 0.07f, 0.07f), schnur, wurzel);
        Quader(new Vector3(0, 1.1f, hz), new Vector3(2 * hx, 0.07f, 0.07f), schnur, wurzel);
        Quader(new Vector3(-hx, 1.1f, 0), new Vector3(0.07f, 0.07f, 2 * hz), schnur, wurzel);
        Quader(new Vector3(hx, 1.1f, 0), new Vector3(0.07f, 0.07f, 2 * hz), schnur, wurzel);
        var kennung = BauplatzKennung(g);
        Klickflaeche(kennung, new Vector3(0, 1, 0), new Vector3(breite, 2, tiefe), wurzel);
        Beschriftung("Bauplatz", new Vector3(0, 4, 0), 40, wurzel, kennung);
        return wurzel;
    }

    // ── Baustelle ───────────────────────────────────────────────────────────

    /// <summary>Die Bauzeit der Baustelle in Spielminuten.</summary>
    private static double BauDauer(Grundstueck g, Stadtwirtschaft w) => g.Arbeit switch
    {
        Bauarbeit.Sanierung => w.Wohnen.Daten?.BauzeitMinuten ?? 240,
        Bauarbeit.Abriss => w.Bauen.Daten?.Leerstand.AbrissMinuten ?? 240,
        _ when g.Art == Grundstuecksart.Werkstatt => (w.Bauen.Daten?.Werkstatt.BauzeitJahre ?? 1) * Reichsgilde.Core.Zeit.Spielzeit.MinutenProTag,
        _ => (w.Bauen.Daten?.Wohnhaus is { } l && g.Stufe < l.Count ? l[g.Stufe].BauzeitJahre : 1) * Reichsgilde.Core.Zeit.Spielzeit.MinutenProTag,
    };

    /// <summary>Wie weit die Baustelle ist, in vier Stufen (0 bis 3) – die Mauern wachsen mit.</summary>
    private static int BaustufeVon(Grundstueck g, Stadtwirtschaft w, long minute)
    {
        if (g.FertigAb is not { } fertig) return 0;
        var dauer = Math.Max(1, BauDauer(g, w));
        var anteil = 1 - (fertig - minute) / dauer;
        return Math.Clamp((int)(anteil * 4), 0, 3);
    }

    /// <summary>
    /// Die Baustelle eines Neubaus, einer Sanierung oder eines Abrisses. Neubau: Fundament, Mauern, die mit der Bauzeit hochwachsen,
    /// zuletzt der Dachstuhl, dazu Gerüst und Holzstapel. Sanierung: das Haus selbst mit Gerüst. Abriss: niedrige Mauerreste, Schutt, Gerüst.
    /// </summary>
    private void BaustellenModell(Grundstueck g, Stadtwirtschaft w, long minute, bool verteilt, Action<Node3D?, Rohbau?, bool> fertig, Action<Node3D> begonnen)
    {
        var gr = w.Bauen.Flaeche(g);
        var (breite, tiefe) = ((float)gr.Breite, (float)gr.Tiefe);
        var front = HausFront(gr);
        var stufe = BaustufeVon(g, w, minute);
        var kennung = BaustellenKennung(g);
        var besitzer = g.Besitzer?.Inhaber ?? "";
        var titel = g.Arbeit switch { Bauarbeit.Sanierung => "Sanierung", Bauarbeit.Abriss => "Abriss", _ => "Neubau" };

        Node3D wurzel;
        if (g.Arbeit == Bauarbeit.Sanierung)
        {
            // Das Haus steht schon: neu verputzt und mit Gerüst
            wurzel = SpielhausModell(Mitte3(gr), DrehungY(gr), breite, tiefe, front, g.Stufe, true, false, false, null, kennung, besitzer, titel,
                ankerKennung: g.Besitzer is { } bk ? WohnhausKennung(bk) : null, volk: NeubauVolk(w, g.Besitzer)); // dieselben Anker wie das bewohnte Haus
            Holzstapel(wurzel, new Vector3(-(Mathf.Min(breite, 10) / 2 - 1.4f), 0, front + 1.0f));
            fertig(wurzel, null, false);
            return;
        }

        wurzel = new Node3D { Name = $"Baustelle_{g.Nummer}", Position = AufFundament(Mitte3(gr), DrehungY(gr), new Vector2(breite, tiefe)), Rotation = new Vector3(0, DrehungY(gr), 0) };
        AddChild(wurzel);
        GruppenSockel(wurzel, DrehungY(gr), new Vector2(breite, tiefe));
        // Maße des Gebäudes, das hier entsteht (bzw. des Rests, der abgerissen wird)
        var (hb, ht, hh, wand) = g.Art == Grundstuecksart.Werkstatt ? (10f, 8f, 6f, Fachwerk) : g.Stufe switch
        {
            0 => (6f, 6f, 5f, Fachwerk),
            1 => (7f, 7f, 7f, Putz),
            2 => (8f, 8f, 9f, Mauerstein),
            3 => (Mathf.Min(15, breite - 1), 8f, 10f, new Color(0.72f, 0.68f, 0.60f)),
            _ => (Mathf.Min(16, breite), 8.4f, 10f, new Color(0.72f, 0.68f, 0.60f)),
        };
        hb = Mathf.Min(hb, breite - 0.4f);
        ht = Mathf.Min(ht, tiefe - VorplatzVon(gr) - 0.2f);
        var mitteZ = front - ht / 2;
        var abriss = g.Arbeit == Bauarbeit.Abriss;
        if (!abriss && S2Aktiv && g.FertigAb is { } ende)
        {
            // Der Neubau wächst mit dem Modell, das am Ende dasteht (Gießerei: Schmiedmodell.cs); eine neue Werkstatt beginnt immer mit Stufe 1.
            var datei = g.Betriebsart is { } art ? Schmiedmodell.Aussen(WerkstattModellDatei(w.Daten.Art(art).Beruf), 1, _schmiedAlt)
                : NeubauModell(Katalog!.Wohnhaus(g.Stufe)!.Modell!, Mitte3(gr), NeubauVolk(w, g.Besitzer));
            var lage = g.Art == Grundstuecksart.Werkstatt ? Hauslage.Werkstatt(breite, tiefe)
                : Hauslage.Wohnhaus(datei, breite, tiefe, front - ModellFront(Katalog!.Wohnhaus(g.Stufe)!));
            var nummer = g.Nummer;
            var (schicht, anteil) = (Bauschicht(w), BauHoehe.Anteil(minute, ende, BauDauer(g, w)));
            if (verteilt) { wurzel.Visible = false; begonnen(wurzel); }
            BauArbeit(wurzel, RohbauSchritte(wurzel, datei, ModellImPlatz(lage), nummer, verteilt, bau =>
            {
                if (bau is null) AlterRohbau(wurzel, breite, tiefe, hb, ht, hh, wand, mitteZ, front, abriss, stufe); // Modell fehlt: die vier alten Baustufen
                else bau.Setzen(anteil, StaubDaemmerung, schicht.Arbeit, schicht.Stauben, _staubZeit, StaubWind, _kamera.Size);
                Klickflaeche(kennung, new Vector3(0, 3, 0), new Vector3(breite, 6, tiefe), wurzel);
                Beschriftung($"{besitzer} ({titel})", new Vector3(0, 11, 0), 40, wurzel, kennung);
                fertig(wurzel, bau, bau is null);
            }), verteilt);
            return;
        }
        AlterRohbau(wurzel, breite, tiefe, hb, ht, hh, wand, mitteZ, front, abriss, stufe);
        Klickflaeche(kennung, new Vector3(0, 3, 0), new Vector3(breite, 6, tiefe), wurzel);
        Beschriftung($"{besitzer} ({titel})", new Vector3(0, 11, 0), 40, wurzel, kennung);
        fertig(wurzel, null, _grundstuecksbilder[g.Nummer].Ersatz);
    }

    private void AlterRohbau(Node3D wurzel, float breite, float tiefe, float hb, float ht, float hh,
        Color wand, float mitteZ, float front, bool abriss, int stufe)
    {
        var anteil = abriss ? 0.75f - 0.2f * stufe : 0.2f + 0.25f * stufe; // Abriss: Mauern sinken; Neubau: sie wachsen
        var hoehe = Mathf.Max(0.5f, hh * anteil);
        var dicke = 0.5f;

        Platte(wurzel, new Vector3(0, 0.03f, 0), new Vector2(breite - 0.3f, tiefe - 0.3f), new Color(0.44f, 0.38f, 0.28f)); // Baugrund
        Quader(new Vector3(0, 0.15f, mitteZ), new Vector3(hb + 0.4f, 0.3f, ht + 0.4f), Stoff(Bruchstein), wurzel);          // Fundament
        var mauer = Stoff(wand);
        // vier Mauern; beim Abriss sind sie unterschiedlich weit abgetragen
        var faktoren = abriss ? new[] { 1f, 0.7f, 0.5f, 0.85f } : new[] { 1f, 1f, 1f, 1f };
        Quader(new Vector3(0, hoehe * faktoren[0] / 2, mitteZ - ht / 2 + dicke / 2), new Vector3(hb, hoehe * faktoren[0], dicke), mauer, wurzel);
        Quader(new Vector3(0, hoehe * faktoren[1] / 2, mitteZ + ht / 2 - dicke / 2), new Vector3(hb, hoehe * faktoren[1], dicke), mauer, wurzel);
        Quader(new Vector3(-hb / 2 + dicke / 2, hoehe * faktoren[2] / 2, mitteZ), new Vector3(dicke, hoehe * faktoren[2], ht - 2 * dicke), mauer, wurzel);
        Quader(new Vector3(hb / 2 - dicke / 2, hoehe * faktoren[3] / 2, mitteZ), new Vector3(dicke, hoehe * faktoren[3], ht - 2 * dicke), mauer, wurzel);
        if (!abriss && stufe >= 3) // zuletzt der Dachstuhl: Sparren aus rohem Holz
            Dach(new Vector3(0, hoehe, mitteZ), new Vector3(hb + 0.4f, Mathf.Min(hb, ht) * 0.5f, ht + 0.4f), Stoff(new Color(0.62f, 0.48f, 0.30f)), quer: true, eltern: wurzel);
        if (abriss)
            Schutt(wurzel, new Vector3(0, 0, mitteZ), hb, ht, stufe);

        // Gerüst vor der Front
        var holz = Stoff(Holz);
        var gh = hoehe + 1.6f;
        foreach (var x in new[] { -hb / 2, -hb / 6, hb / 6, hb / 2 })
            Quader(new Vector3(x, gh / 2, front + 0.6f), new Vector3(0.14f, gh, 0.14f), holz, wurzel);
        for (var y = 1.4f; y < gh; y += 1.5f)
            Quader(new Vector3(0, y, front + 0.6f), new Vector3(hb + 0.4f, 0.1f, 0.8f), holz, wurzel);
        Holzstapel(wurzel, new Vector3(hb / 2 - 1.6f, 0, front + 1.3f));
        Quader(new Vector3(-hb / 2 + 0.9f, 0.4f, front + 1.2f), new Vector3(1.4f, 0.8f, 1.0f), Stoff(Bruchstein), wurzel); // Steinhaufen
    }

    /// <summary>Ein Stapel Bauholz: drei Lagen Stämme.</summary>
    private void Holzstapel(Node3D eltern, Vector3 fuss)
    {
        var holz = Stoff(Holz);
        for (var lage = 0; lage < 3; lage++)
            Quader(fuss + new Vector3(0, 0.25f + lage * 0.45f, 0), new Vector3(2.2f - lage * 0.3f, 0.4f, 1.0f), holz, eltern);
    }

    /// <summary>Schutt: ein paar Haufen Steine und Balken, mit dem Fortschritt des Abrisses mehr.</summary>
    private void Schutt(Node3D eltern, Vector3 mitte, float breite, float tiefe, int stufe)
    {
        var stein = Stoff(Bruchstein);
        var balken = Stoff(Holz);
        var stellen = new (float X, float Z, float B, float H)[]
        {
            (-0.25f, -0.2f, 2.2f, 0.7f), (0.3f, 0.25f, 1.8f, 0.5f), (-0.1f, 0.3f, 1.4f, 0.4f), (0.2f, -0.3f, 1.6f, 0.9f),
        };
        for (var i = 0; i <= Math.Min(stufe + 1, 3); i++)
        {
            var (x, z, b, h) = stellen[i];
            Quader(mitte + new Vector3(x * breite * 0.6f, h / 2 + 0.3f, z * tiefe * 0.6f), new Vector3(b, h, b * 0.8f), stein, eltern);
        }
        Quader(mitte + new Vector3(0.5f, 1.0f, 0), new Vector3(0.2f, 0.2f, 3.0f), balken, eltern).RotationDegrees = new Vector3(0, 20, 12);
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Auswahltafel für Baustelle und Bauplatz
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Text für die Auswahltafel einer Baustelle oder eines Bauplatzes. Null, wenn die Kennung keine ist.</summary>
    public string? GrundstueckText(string kennung)
    {
        if (_simulation?.Wirtschaft is not { } w) return null;
        if (!kennung.StartsWith("baustelle:") && !kennung.StartsWith("bauplatz:")) return null;
        if (!int.TryParse(kennung[(kennung.IndexOf(':') + 1)..], out var nummer)) return null;
        var g = w.Bauen.Grundstuecke.FirstOrDefault(x => x.Nummer == nummer);
        if (g is null) return null;
        var gr = g.Grundriss;
        var flaeche = $"{Reichsgilde.Core.Zahlenformat.Ganz(gr.Breite)} × {Reichsgilde.Core.Zahlenformat.Ganz(gr.Tiefe)} m";

        if (g.Arbeit is not { } arbeit) return null; // freie Bauplätze gibt es nicht mehr (nur noch Bauzonen, 16.11.2026)

        var stufenname = w.Wohnen.Daten is { } wd ? wd.Stufen[Math.Clamp(g.Stufe, 0, wd.Stufen.Count - 1)].Name : "Wohnhaus";
        var bauherr = g.Besitzer?.Inhaber ?? "?";
        var fertig = g.FertigAb is { } f ? FertigText(f) : "bald";
        var zeilen = new List<string>();
        switch (arbeit)
        {
            case Bauarbeit.Neubau when g.Art == Grundstuecksart.Werkstatt:
                var art = g.Betriebsart is { } a ? w.Daten.Art(a).Name : "Werkstatt";
                zeilen.Add($"Baustelle – Neubau: {art}");
                zeilen.Add("");
                zeilen.Add($"„{g.Betrieb}“ für {bauherr}, {flaeche}.");
                zeilen.Add($"Fertig {fertig}. Dann öffnet die Werkstatt.");
                break;
            case Bauarbeit.Neubau:
                zeilen.Add($"Baustelle – Neubau: {stufenname}");
                zeilen.Add("");
                zeilen.Add($"Für {bauherr}, {flaeche}.");
                zeilen.Add($"Fertig {fertig}. Bis dahin wohnt {bauherr} im alten Haus; danach wird es abgerissen und zum Bauplatz.");
                break;
            case Bauarbeit.Sanierung:
                zeilen.Add($"Baustelle – Sanierung: {stufenname}");
                zeilen.Add("");
                zeilen.Add($"Das leere Haus wird für {bauherr} hergerichtet.");
                zeilen.Add($"Fertig {fertig}. Dann zieht {bauherr} ein; das alte Haus wird abgerissen und zum Bauplatz.");
                break;
            default:
                zeilen.Add($"Baustelle – Abriss: {stufenname}");
                zeilen.Add("");
                zeilen.Add($"Das leere Haus wird auf Rechnung von {bauherr} abgerissen.");
                zeilen.Add($"Fertig {fertig}. Dann ist hier ein freier Bauplatz.");
                break;
        }
        return string.Join("\n", zeilen);
    }

    /// <summary>
    /// Was ist aus einer ausgewählten Baustelle (oder einem Bauplatz) geworden? Solange sie besteht, die gleiche Kennung; ist der Bau fertig,
    /// die Kennung des neuen Hauses bzw. der neuen Werkstatt (oder des Bauplatzes nach einem Abriss); gibt es das Grundstück nicht mehr: null.
    /// </summary>
    public string? KennungNachBau(string kennung)
    {
        if (_simulation?.Wirtschaft is not { } w || !int.TryParse(kennung[(kennung.IndexOf(':') + 1)..], out var nummer)) return kennung;
        if (w.Bauen.Grundstuecke.FirstOrDefault(x => x.Nummer == nummer) is not { } g) return null;
        return g.Zustand switch
        {
            Bauzustand.Baustelle => BaustellenKennung(g),
            Bauzustand.Bauplatz => BauplatzKennung(g),
            Bauzustand.Werkstatt when g.Betrieb is { } name && w.Betriebe.FirstOrDefault(b => b.Name == name) is { } betrieb => BetriebsKennung(betrieb),
            Bauzustand.Bewohnt or Bauzustand.Leerstand when g.Besitzer is { } k => WohnhausKennung(k),
            _ => null,
        };
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Neue Werkstätten: Platz und Drehung
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Dreht ein fertig gebautes Gebäude um <paramref name="mitte"/> (die Bausteine hängen mit festen Weltkoordinaten an der Gruppe):
    /// Sie wandern in einen gedrehten Knoten unter der Gruppe. <paramref name="drehung"/> ist der Winkel um die Hochachse im Bogenmaß
    /// (wie <c>Rotation.Y</c>, beliebig). Gibt die Drehung als Basis zurück, damit die Außenrichtungen der Wände folgen können. Die Räume im
    /// Innern (<paramref name="ausser"/>) liegen 200 m unter der Stadt und werden nicht mitgedreht: Die Raumkamera blickt fest nach Norden.
    /// </summary>
    private static Basis UmMitteDrehen(Node3D gruppe, Vector3 mitte, float drehung, Node? ausser = null)
    {
        var basis = new Basis(Vector3.Up, drehung);
        if (drehung == 0) return basis;
        var huelle = new Node3D { Name = "Gedreht" };
        foreach (var kind in gruppe.GetChildren())
        {
            if (kind == ausser) continue;
            gruppe.RemoveChild(kind);
            huelle.AddChild(kind);
        }
        huelle.Transform = new Transform3D(basis, mitte - basis * mitte);
        gruppe.AddChild(huelle);
        return basis;
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Baumodus: Bauzonen
    // ═════════════════════════════════════════════════════════════════════════

    private Node3D? _bauzonen;
    private bool _baumodus;

    /// <summary>Farbe einer Bauzone je Lage – auch die Legende der Oberfläche nimmt sie.</summary>
    public static Color LageFarbe(Lage lage) => lage switch
    {
        Lage.Kern => new Color(1.0f, 0.62f, 0.15f),
        Lage.Mauerring => new Color(0.38f, 0.55f, 1.0f),
        Lage.Vorstadt => new Color(0.30f, 0.90f, 0.78f),
        _ => new Color(0.8f, 0.8f, 0.8f),
    };

    public static string LageName(Lage lage) => lage switch
    {
        Lage.Kern => "Kern", Lage.Mauerring => "Mauerring", Lage.Vorstadt => "Vorstadt", _ => "Umland",
    };

    /// <summary>Baumodus: Die Bauzonen der Karte werden als farbige Flächen mit Raster gezeigt.</summary>
    public bool Baumodus
    {
        get => _baumodus;
        set
        {
            _baumodus = value;
            if (value && _bauzonen is null) BauzonenBauen();
            if (_bauzonen is not null) _bauzonen.Visible = value || _bauzonenHilfe;
            if (!value) BauPlatzieren(null);
        }
    }

    private void BauzonenBauen()
    {
        _bauzonen = new Node3D { Name = "Bauzonen", Visible = false };
        AddChild(_bauzonen);
        if (_karte is not { } karte) return;
        foreach (var zone in karte.Bauzonen) BauzoneZeichnen(zone, (float)karte.Raster, _bauzonen);
    }

    /// <summary>Das Vorgerechnete einer Bauzone (Fläche auf dem Gelände und Rasterlinien), in Häppchen gerechnet: <see cref="BauzoneVorrechnen"/>.</summary>
    private sealed class BauzoneVor
    {
        public string Kennung = "";
        public Vector3[]? Flaeche;
        public List<Vector3>? Linien;
    }

    /// <summary>Was <see cref="BauzoneZeichnen"/> als Nächstes statt zu rechnen nimmt (nur für die Bauzone dieser Kennung, einmal).</summary>
    private BauzoneVor? _bauzoneVor;

    /// <summary>
    /// Rechnet die beiden teuren Teile einer Bauzone (die Dreiecke auf dem Boden, die Rasterlinien) in Häppchen vor – ein Schritt je Zeile bzw. Spalte von
    /// Zellen –, damit <see cref="BauzoneZeichnen"/> nur noch die Knoten baut. Köln: eine große Zone bis 80 ms an einem Stück.
    /// </summary>
    private IEnumerable<int> BauzoneVorrechnen(Bauzone zone, float raster, BauzoneVor vor)
    {
        vor.Kennung = zone.Kennung;
        var punkte = zone.Flaeche.Select(p => new Vector2((float)p[0], (float)p[1])).ToArray();
        if (BodenBewegt)
        {
            var ecken = new List<Vector3>();
            foreach (var schritt in RasterDreieckeSchritte(punkte, ZoneAmHang, null, ecken)) yield return schritt;
            vor.Flaeche = ecken.ToArray();
        }
        var linien = new List<Vector3>();
        foreach (var schritt in BauzoneRasterlinien(zone, raster, punkte, linien)) yield return schritt;
        vor.Linien = linien;
    }

    /// <summary>Die Kanten aller Rasterfelder, deren Mitte in der Zone liegt (jede Kante nur einmal) als Linienpaare in <paramref name="linien"/>; ein Schritt je Spalte.</summary>
    private IEnumerable<int> BauzoneRasterlinien(Bauzone zone, float raster, Vector2[] punkte, List<Vector3> linien)
    {
        var (minX, maxX) = (punkte.Min(p => p.X), punkte.Max(p => p.X));
        var (minZ, maxZ) = (punkte.Min(p => p.Y), punkte.Max(p => p.Y));
        var kanten = new HashSet<(int, int, int, int)>();
        void Kante(int ax, int az, int bx, int bz)
        {
            if (!kanten.Add((ax, az, bx, bz))) return;
            linien.Add(new Vector3(ax * raster, BodenHoehe(ax * raster, az * raster), az * raster));
            linien.Add(new Vector3(bx * raster, BodenHoehe(bx * raster, bz * raster), bz * raster));
        }
        for (var x = Mathf.Floor(minX / raster) * raster; x < maxX; x += raster)
        {
            for (var z = Mathf.Floor(minZ / raster) * raster; z < maxZ; z += raster)
            {
                if (!zone.Enthaelt(x + raster / 2, z + raster / 2)) continue;
                var (ix, iz) = ((int)Mathf.Round(x / raster), (int)Mathf.Round(z / raster));
                Kante(ix, iz, ix + 1, iz);
                Kante(ix, iz + 1, ix + 1, iz + 1);
                Kante(ix, iz, ix, iz + 1);
                Kante(ix + 1, iz, ix + 1, iz + 1);
            }
            yield return 0;
        }
    }

    /// <summary>Eine Bauzone als farbige Fläche (Farbe der Lage) mit ihrem Raster und der Beschriftung „Kennung · Lage“ – auch für die Kartenwerkstatt.</summary>
    private void BauzoneZeichnen(Bauzone zone, float raster, Node3D eltern)
    {
        var vor = _bauzoneVor is { } v && v.Kennung == zone.Kennung ? v : null; // in Häppchen vorgerechnet (BauzoneVorrechnen)?
        _bauzoneVor = null;
        var farbe = LageFarbe(zone.Art);
        var punkte = zone.Flaeche.Select(p => new Vector2((float)p[0], (float)p[1])).ToArray();
        var dreiecke = Geometry2D.TriangulatePolygon(punkte);
        if (dreiecke.Length == 0) return;

        // Fläche
        var flaeche = new ArrayMesh();
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        if (BodenBewegt)
        {
            // auf Gelände genau auf den Dreiecken des Bodens (Stadtansicht.Gelaende.cs); die Fläche selbst liegt noch 8 cm höher (Position)
            arrays[(int)Mesh.ArrayType.Vertex] = vor?.Flaeche ?? RasterDreiecke(punkte, ZoneAmHang).ToArray();
        }
        else
        {
            arrays[(int)Mesh.ArrayType.Vertex] = punkte.Select(p => new Vector3(p.X, 0, p.Y)).ToArray();
            arrays[(int)Mesh.ArrayType.Index] = dreiecke;
        }
        flaeche.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        eltern.AddChild(new MeshInstance3D
        {
            Mesh = flaeche,
            Position = new Vector3(0, 0.08f, 0),
            MaterialOverride = Transparent(farbe, 0.34f),
        });

        // Raster: die Kanten aller Rasterfelder, deren Mitte in der Zone liegt (jede Kante nur einmal)
        var (minX, maxX) = (punkte.Min(p => p.X), punkte.Max(p => p.X));
        var (minZ, maxZ) = (punkte.Min(p => p.Y), punkte.Max(p => p.Y));
        var linien = vor?.Linien;
        if (linien is null)
        {
            linien = new List<Vector3>();
            foreach (var _ in BauzoneRasterlinien(zone, raster, punkte, linien)) { }
        }
        if (linien.Count > 0)
        {
            var gitter = new ArrayMesh();
            var la = new Godot.Collections.Array();
            la.Resize((int)Mesh.ArrayType.Max);
            la[(int)Mesh.ArrayType.Vertex] = linien.ToArray();
            gitter.AddSurfaceFromArrays(Mesh.PrimitiveType.Lines, la);
            eltern.AddChild(new MeshInstance3D
            {
                Mesh = gitter,
                Position = new Vector3(0, 0.1f, 0),
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoColor = new Color(farbe.Lightened(0.35f), 0.8f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                },
            });
        }

        // Beschriftung in der Mitte der Zone
        var mitte = new Vector3((minX + maxX) / 2, BodenHoehe((minX + maxX) / 2, (minZ + maxZ) / 2), (minZ + maxZ) / 2);
        var label = Beschriftung($"{zone.Kennung} · {LageName(zone.Art)}{(zone.NurWerkstaetten ? "\nnur Werkstätten" : "")}", mitte + new Vector3(0, 5, 0), 36, eltern);
        label.Modulate = farbe.Lightened(0.5f);
        if (zone.NurWerkstaetten) WerkstattplatzMarkieren(punkte, new Vector2(mitte.X, mitte.Z), Mathf.Min(maxX - minX, maxZ - minZ), eltern);
    }

    /// <summary>Farben der Markierung eines Werkstatt-Bauplatzes: Eisen (Amboss, Strich) und helle Lücke dazwischen.</summary>
    public static readonly Color WerkstattplatzEisen = new(0.16f, 0.15f, 0.17f), WerkstattplatzHell = new(0.93f, 0.90f, 0.82f);

    /// <summary>
    /// Ein Werkstatt-Bauplatz (<see cref="Bauzone.NurWerkstaetten"/>) bekommt im Baumodus und in der Kartenwerkstatt einen gestrichelten Rand
    /// (Eisen und hell im Wechsel, 2 m je Strich) und in der Mitte einen flachen Amboss auf dem Boden – so sieht man ihn auch ohne Beschriftung.
    /// </summary>
    private void WerkstattplatzMarkieren(Vector2[] punkte, Vector2 mitte, float kleinsteSeite, Node3D eltern)
    {
        // Rand: ein 0,7 m breites Band, je 2 m abwechselnd dunkel und hell, auf dem Boden
        const float Band = 0.7f, Strich = 2f;
        var dunkel = new List<Vector3>();
        var hell = new List<Vector3>();
        var n = 0;
        for (var i = 0; i < punkte.Length; i++)
        {
            var (a, b) = (punkte[i], punkte[(i + 1) % punkte.Length]);
            var laenge = a.DistanceTo(b);
            if (laenge < 0.01f) continue;
            var quer = (b - a).Normalized().Orthogonal() * (Band / 2);
            for (var t = 0f; t < laenge; t += Strich, n++)
            {
                var (p, q) = (a.Lerp(b, t / laenge), a.Lerp(b, Mathf.Min(1, (t + Strich) / laenge)));
                Vector3 Ecke(Vector2 v) => new(v.X, BodenHoehe(v.X, v.Y) + 0.16f, v.Y);
                var ziel = n % 2 == 0 ? dunkel : hell;
                ziel.AddRange(new[] { Ecke(p - quer), Ecke(q - quer), Ecke(q + quer), Ecke(p - quer), Ecke(q + quer), Ecke(p + quer) });
            }
        }
        foreach (var (ecken, farbe) in new[] { (dunkel, WerkstattplatzEisen), (hell, WerkstattplatzHell) })
            if (ecken.Count > 0) eltern.AddChild(new MeshInstance3D { Mesh = Dreiecksnetz(ecken), MaterialOverride = UeberDerZone(farbe, 0.9f) });

        // Amboss in der Mitte (Seitenansicht, flach auf dem Boden: Horn links, Bahn oben, Fuß unten); Größe nach der Zone, höchstens 7 m breit
        var mass = Mathf.Clamp(kleinsteSeite / 8, 0.8f, 1.25f);
        var umriss = new Vector2[]
        {
            new(-3.0f, 1.3f), new(-1.4f, 1.8f), new(2.6f, 1.8f), new(2.6f, 1.0f), new(1.0f, 0.8f), new(0.7f, 0.2f), new(1.6f, -0.6f),
            new(1.6f, -1.0f), new(-1.4f, -1.0f), new(-1.4f, -0.6f), new(-0.5f, 0.2f), new(-0.7f, 0.8f), new(-1.4f, 0.9f),
        };
        var ort = umriss.Select(v => mitte + new Vector2(v.X, -v.Y - 2.5f) * mass).ToArray(); // etwas unter der Beschriftung
        var ambossMitte = mitte + new Vector2(0, -2.5f) * mass;
        if (!Geometry2D.IsPointInPolygon(ambossMitte, punkte)) return; // kleine oder verwinkelte Zone: lieber ohne Amboss als daneben
        var dreiecke = Geometry2D.TriangulatePolygon(ort);
        if (dreiecke.Length == 0) return;
        var amboss = dreiecke.Select(i => new Vector3(ort[i].X, BodenHoehe(ort[i].X, ort[i].Y) + 0.2f, ort[i].Y)).ToList();
        eltern.AddChild(new MeshInstance3D { Mesh = Dreiecksnetz(amboss), MaterialOverride = UeberDerZone(WerkstattplatzEisen, 0.92f) });
    }

    /// <summary>
    /// Durchsichtig wie die Zone, aber immer nach ihr gezeichnet: Godot sortiert Durchsichtiges nach dem Abstand der Mitte, die große Zonenfläche lag
    /// sonst oft über Rand und Amboss, und das Eisen verschwamm mit dem Teal der Zone (Klicktest Köln, Nacht).
    /// </summary>
    private static StandardMaterial3D UeberDerZone(Color farbe, float alpha)
    {
        var stoff = Transparent(farbe, alpha);
        stoff.RenderPriority = 2;
        return stoff;
    }

    /// <summary>Ein einfaches Netz aus Dreiecken (je drei Ecken hintereinander).</summary>
    private static ArrayMesh Dreiecksnetz(List<Vector3> ecken)
    {
        var netz = new ArrayMesh();
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = ecken.ToArray();
        netz.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return netz;
    }

    /// <summary>Hat die Karte Werkstatt-Bauplätze (<see cref="Bauzone.NurWerkstaetten"/>)?</summary>
    public bool HatWerkstattplaetze => _karte?.Bauzonen.Any(z => z.NurWerkstaetten) == true;

    /// <summary>
    /// Im Baumodus: die Bauzone unter der Maus (null: keine, die Maus über einer Tafel oder kein Baumodus) – für den Tooltip
    /// „nur Werkstätten“ der Oberfläche (<c>BauAnzeige</c>). Steht ein Umriss, zählt seine Mitte.
    /// </summary>
    public Bauzone? BauzoneUnterMaus
    {
        get
        {
            if (!_baumodus || !HatWerkstattplaetze || _karte is not { } karte) return null; // nur für Werkstatt-Bauplätze gebraucht: sonst kein Strahl
            Vector2? ort = BauAuftrag is { } b ? new Vector2((float)b.X, (float)b.Z) : null;
            if (ort is null && GetViewport().GuiGetHoveredControl() is null) ort = BodenpunktBei(GetViewport().GetMousePosition());
            return ort is { } o ? karte.Bauzonen.FirstOrDefault(z => z.Enthaelt(o.X, o.Y)) : null;
        }
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Baumodus: Umriss an der Maus
    // ═════════════════════════════════════════════════════════════════════════

    private Func<double, double, int, BauBefehl>? _bauErzeuger;
    private Node3D? _bauUmriss;
    private MeshInstance3D? _bauFlaeche, _bauVorplatz, _bauKoerper, _bauPfeil;
    private StandardMaterial3D? _bauFarbe, _bauVorplatzFarbe, _bauKoerperFarbe, _bauPfeilFarbe;
    private Label3D? _bauText;
    private Vector2? _bauOrt;
    private float _rechtsGezogen;
    private Node3D? _bauWeichen; // Häuserzeilen: Marken auf den Kulissen und Einwohnerhäusern, die dem Neubau weichen
    private StandardMaterial3D? _bauWeichenFarbe;
    private static readonly IReadOnlyList<Zeilenplatz> KeinePlaetze = Array.Empty<Zeilenplatz>();

    /// <summary>Der Auftrag, der gerade platziert wird – mit eingerasteter Position (null: kein Umriss).</summary>
    public BauBefehl? BauAuftrag { get; private set; }

    /// <summary>Warum der Umriss rot ist (null: grün, hier kann gebaut werden). Nur gültig mit <see cref="BauAuftrag"/>.</summary>
    public string? BauGrund { get; private set; }

    /// <summary>
    /// Häuserzeilen: Was der Neubau an <see cref="BauAuftrag"/> abreißen würde – das Abriss-Geld und die Plätze, deren Kulisse oder Einwohnerhaus
    /// weicht (am Start kostet es nichts; ohne Zeilen leer). Dieselbe Rechnung wie <see cref="Bauwesen.Vorschau"/>.
    /// </summary>
    public (double Geld, IReadOnlyList<Zeilenplatz> Weichen) BauAbriss { get; private set; } = (0, KeinePlaetze);

    /// <summary>Die Drehung des Umrisses in Vierteln (R dreht; an einer Front bestimmt die Straße die Drehung).</summary>
    public int BauDrehung { get; set; }

    /// <summary>Ist der Umriss festgelegt (Rückfrage offen)? Dann folgt er der Maus nicht mehr.</summary>
    public bool BauFest { get; set; }

    /// <summary>Wird gerade platziert?</summary>
    public bool BauPlatziertGerade => _bauErzeuger is not null;

    /// <summary>Der Spieler hat auf eine erlaubte (grüne) Stelle geklickt. Der Auftrag ist schon eingerastet.</summary>
    public event Action<BauBefehl>? BauPlatzGewaehlt;

    /// <summary>Rechtsklick: Der Spieler will das Platzieren abbrechen (Esc meldet die Hauptszene selbst).</summary>
    public event Action? BauAbgebrochen;

    /// <summary>Klick auf einen Platz, der nicht geht (der Grund steht in der Bautafel); der Mauszeiger wackelt dazu.</summary>
    public event Action? BauPasstNicht;

    /// <summary>
    /// Beginnt das Platzieren: Der Umriss des Gebäudes folgt der Maus. <paramref name="erzeuger"/> macht aus Mitte und Drehung den
    /// Auftrag; null beendet das Platzieren.
    /// </summary>
    public void BauPlatzieren(Func<double, double, int, BauBefehl>? erzeuger, int drehung = 0)
    {
        _bauErzeuger = erzeuger;
        BauDrehung = drehung;
        BauFest = false;
        BauAuftrag = null;
        BauGrund = null;
        BauAbriss = (0, KeinePlaetze);
        if (_bauUmriss is not null) _bauUmriss.Visible = false;
        if (_bauWeichen is not null) _bauWeichen.Visible = false;
    }

    /// <summary>Nur für den Klicktest (--bauort): Der Umriss sitzt an dieser Weltstelle, bis die Maus bewegt wird.</summary>
    public void BauOrtSetzen(double x, double z) => _bauOrt = new Vector2((float)x, (float)z);

    /// <summary>Nur für Messungen (<c>--bauwandern=&lt;Sekunden je Runde&gt;</c>): Der Umriss wandert wie eine bewegte Maus im Kreis über den Bildausschnitt.</summary>
    private static readonly double BauWandernRunde = double.TryParse(Wasserarten.Startoption("bauwandern"), System.Globalization.NumberStyles.Float,
        System.Globalization.CultureInfo.InvariantCulture, out var runde) && runde > 0 ? runde : 0;
    private double _bauWandernZeit;

    /// <summary>Jedes Bild vor dem Umriss: mit <c>--bauwandern</c> den Ort der „Maus“ weiterschieben (wie eine Mausbewegung, auch auf einem unsichtbaren Desktop).</summary>
    private void BauWandern(double delta)
    {
        if (BauWandernRunde <= 0 || _bauErzeuger is null || BauFest) return;
        _bauWandernZeit += delta;
        var flaeche = GetViewport().GetVisibleRect().Size;
        var winkel = (float)(_bauWandernZeit / BauWandernRunde * Math.Tau);
        var punkt = flaeche / 2 + new Vector2(Mathf.Cos(winkel), Mathf.Sin(winkel)) * flaeche.Y * 0.35f;
        _bauOrt = BodenpunktBei(punkt);
    }

    /// <summary>Der Punkt auf dem Boden unter einer Bildschirmstelle (x, z) – auf hügeligem Boden dort, wo der Strahl das Gelände trifft (Stadtansicht.Gelaende.cs).</summary>
    private Vector2? BodenpunktBei(Vector2 bildschirm) => BodenTrefferBei(bildschirm) is { } p ? new Vector2(p.X, p.Z) : null;

    /// <summary>Lesen der Eingabe beim Platzieren: R dreht, Klick setzt, Rechtsklick (ohne Ziehen) bricht ab. Gibt true zurück, wenn verbraucht.</summary>
    private bool BauEingabe(InputEvent eingabe)
    {
        if (_bauErzeuger is null) return false;
        switch (eingabe)
        {
            case InputEventKey { Pressed: true, Echo: false, Keycode: Key.R } when !BauFest:
                BauDrehung = (BauDrehung + 1) % 4;
                return true;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } when !BauFest:
                if (BauAuftrag is { } befehl && BauGrund is null) BauPlatzGewaehlt?.Invoke(befehl);
                else if (BauGrund is not null) BauPasstNicht?.Invoke();
                return true;
            case InputEventMouseButton { ButtonIndex: MouseButton.Right } rechts:
                if (rechts.Pressed) _rechtsGezogen = 0;
                else if (_rechtsGezogen < 6 && !BauFest) BauAbgebrochen?.Invoke();
                return false; // das Ziehen der Kamera läuft weiter
            case InputEventMouseMotion bewegung:
                _bauOrt = null;
                if (Input.IsMouseButtonPressed(MouseButton.Right)) _rechtsGezogen += bewegung.Relative.Length();
                return false;
        }
        return false;
    }

    /// <summary>Jedes Bild: Der Umriss folgt der Maus, rastet ein und wird grün oder rot.</summary>
    private void BauUmrissAktualisieren()
    {
        if (_bauErzeuger is null || _simulation?.Wirtschaft is not { } w || !w.Bauen.IstAktiv) return;
        if (!BauFest)
        {
            var ort = _bauOrt;
            if (ort is null && GetViewport().GuiGetHoveredControl() is null)
                ort = BodenpunktBei(GetViewport().GetMousePosition());
            if (ort is null)
            {
                if (_bauUmriss is not null) _bauUmriss.Visible = false;
                if (_bauWeichen is not null) _bauWeichen.Visible = false;
                BauAuftrag = null;
                BauGrund = null;
                BauAbriss = (0, KeinePlaetze);
                return;
            }
            // Häuserzeilen: Das Gebäude rastet an der nächsten Straßenfront ein (bündig in der Zeile, auch schräg, Drehung von der Straße);
            // ohne Front in 16 m Nähe liegt der Umriss rot auf dem Raster: „Hier ist keine Häuserzeile.“ (H12, 09.12.2026). Nur Städte ohne
            // Zeilen bauen in der freien Form auf dem 2-m-Raster.
            var roh = _bauErzeuger(ort.Value.X, ort.Value.Y, BauDrehung);
            var befehl = w.Bauen.MausBefehl(roh);
            BauAuftrag = befehl;
            var keineZeile = w.Bauen.KeineZeile(befehl);
            BauAbriss = keineZeile is not null || (_spielerKonto is { } konto && w.Bauen.StartwahlVon(konto) is not null) ? (0, KeinePlaetze) : w.Bauen.Abriss(befehl);
            // Erst der Bauherr (Stand, Handwerk, Geld – gilt überall), dann der Platz (ohne Front: „Hier ist keine Häuserzeile.“ aus PlatzVerboten):
            // dieselbe Prüfung und Reihenfolge wie beim Klick (Bauwesen.BauVerboten)
            BauGrund = _spielerKonto is { } bauherr ? w.Bauen.BauVerboten(bauherr, befehl) : w.Bauen.PlatzVerboten(befehl);
        }
        if (BauAuftrag is { } b) { UmrissZeigen(w, b); WeichendeZeigen(w); }
    }

    /// <summary>Häuserzeilen: Auf jedem Platz, der dem Neubau weicht, liegt eine orange Marke (Kulisse oder Einwohnerhaus).</summary>
    private void WeichendeZeigen(Stadtwirtschaft w)
    {
        if (_bauWeichen is null)
        {
            _bauWeichen = new Node3D { Name = "Bauweichen" };
            AddChild(_bauWeichen);
            _bauWeichenFarbe = Transparent(new Color(1.0f, 0.6f, 0.2f), 0.45f);
        }
        var plaetze = BauAbriss.Weichen;
        _bauWeichen.Visible = plaetze.Count > 0;
        for (var i = 0; i < plaetze.Count; i++)
        {
            if (i >= _bauWeichen.GetChildCount()) _bauWeichen.AddChild(new MeshInstance3D { Mesh = new BoxMesh(), MaterialOverride = _bauWeichenFarbe });
            var marke = (MeshInstance3D)_bauWeichen.GetChild(i);
            var f = plaetze[i].Flaeche;
            var groesse = new Vector2((float)f.Breite, (float)f.Tiefe);
            marke.Visible = true;
            marke.Position = AufFundament(Mitte3(f), DrehungY(f), groesse) + new Vector3(0, 0.2f, 0);
            marke.Rotation = new Vector3(0, DrehungY(f), 0);
            ((BoxMesh)marke.Mesh).Size = new Vector3(groesse.X, 0.12f, groesse.Y);
        }
        for (var i = plaetze.Count; i < _bauWeichen.GetChildCount(); i++) ((Node3D)_bauWeichen.GetChild(i)).Visible = false;
    }

    private void UmrissZeigen(Stadtwirtschaft w, BauBefehl befehl)
    {
        var gr = w.Bauen.Flaeche(befehl);
        var (breite, tiefe) = ((float)gr.Breite, (float)gr.Tiefe);
        var hoehe = befehl is WohnhausBauen h ? h.Stufe switch { 0 => 5f, 1 => 7f, 2 => 9f, _ => 10f } : 6f;
        if (_bauUmriss is null)
        {
            _bauUmriss = new Node3D { Name = "Bauumriss" };
            AddChild(_bauUmriss);
            _bauFarbe = Transparent(Colors.White, 0.45f);
            _bauVorplatzFarbe = Transparent(Colors.White, 0.3f);
            _bauKoerperFarbe = Transparent(Colors.White, 0.16f);
            _bauPfeilFarbe = Transparent(Colors.White, 0.85f);
            _bauFlaeche = new MeshInstance3D { Mesh = new BoxMesh(), MaterialOverride = _bauFarbe };
            _bauVorplatz = new MeshInstance3D { Mesh = new BoxMesh(), MaterialOverride = _bauVorplatzFarbe };
            _bauKoerper = new MeshInstance3D { Mesh = new BoxMesh(), MaterialOverride = _bauKoerperFarbe };
            _bauPfeil = new MeshInstance3D { Mesh = new PrismMesh { Size = new Vector3(2.4f, 1.2f, 0.3f) }, MaterialOverride = _bauPfeilFarbe, RotationDegrees = new Vector3(90, 0, 0) };
            foreach (var teil in new[] { _bauFlaeche, _bauVorplatz, _bauKoerper, _bauPfeil }) _bauUmriss.AddChild(teil);
            _bauText = Beschriftung("", Vector3.Zero, 40, _bauUmriss);
            _bauText.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            _bauText.Width = 520;
        }
        _bauUmriss.Visible = true;
        _bauUmriss.Position = AufFundament(Mitte3(gr), DrehungY(gr), new Vector2(breite, tiefe)); // auf Gelände auf der Höhe, auf der das Haus stünde
        _bauUmriss.Rotation = new Vector3(0, DrehungY(gr), 0);
        var farbe = BauGrund is null ? new Color(0.35f, 0.9f, 0.35f) : new Color(0.95f, 0.28f, 0.25f);
        _bauFarbe!.AlbedoColor = new Color(farbe, 0.45f);
        _bauVorplatzFarbe!.AlbedoColor = new Color(farbe.Lightened(0.35f), 0.3f);
        _bauKoerperFarbe!.AlbedoColor = new Color(farbe, 0.16f);
        _bauPfeilFarbe!.AlbedoColor = new Color(farbe.Lightened(0.5f), 0.85f);
        ((BoxMesh)_bauFlaeche!.Mesh).Size = new Vector3(breite, 0.12f, tiefe);
        _bauFlaeche.Position = new Vector3(0, 0.12f, 0);
        var vorplatz = VorplatzVon(gr);
        _bauVorplatz!.Visible = vorplatz > 0; // ein Wohnhausplatz der Karte reicht bis an die Gasse
        ((BoxMesh)_bauVorplatz.Mesh).Size = new Vector3(breite, 0.16f, Mathf.Max(vorplatz, 0.1f));
        _bauVorplatz.Position = new Vector3(0, 0.14f, tiefe / 2 - vorplatz / 2);
        ((BoxMesh)_bauKoerper!.Mesh).Size = new Vector3(breite - 0.4f, hoehe, tiefe - vorplatz - 0.4f);
        _bauKoerper.Position = new Vector3(0, hoehe / 2, -vorplatz / 2);
        _bauPfeil!.Position = new Vector3(0, 0.3f, tiefe / 2 - Mathf.Max(vorplatz, 1) / 2); // Spitze zeigt zur Straße (+z)
        _bauText!.Position = new Vector3(0, hoehe + 4, 0);
        _bauText.Text = BauGrund ?? (BauAbriss.Weichen.Count > 0
            ? $"Hier kann gebaut werden – Abriss: {AbrissText(BauAbriss.Weichen)}, {Reichsgilde.Core.Zahlenformat.Ganz(BauAbriss.Geld)} {w.Daten.Allgemein.Waehrung}"
            : "Hier kann gebaut werden");
        _bauText.Modulate = farbe.Lightened(0.35f);
    }

    /// <summary>„2 Kulissen, 1 Einwohnerhaus“ – was an der Stelle weicht (für den Umriss und die Platzwahl-Tafel).</summary>
    public static string AbrissText(IReadOnlyList<Zeilenplatz> weichen)
    {
        var kulissen = weichen.Count(p => p.Zustand == Zeilenzustand.Kulisse);
        var haeuser = weichen.Count(p => p.Zustand == Zeilenzustand.Einwohnerhaus);
        var teile = new List<string>();
        if (kulissen > 0) teile.Add(kulissen == 1 ? "1 Kulisse" : $"{kulissen} Kulissen");
        if (haeuser > 0) teile.Add(haeuser == 1 ? "1 Einwohnerhaus" : $"{haeuser} Einwohnerhäuser");
        return string.Join(", ", teile);
    }

    private static StandardMaterial3D Transparent(Color farbe, float alpha) => new()
    {
        AlbedoColor = new Color(farbe, alpha), Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
    };
}
