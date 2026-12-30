using System.Diagnostics;
using Godot;
using Reichsgilde.Core.Buerger;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;

namespace Reichsgilde;

/// <summary>
/// Passanten (sechster Teil der <c>partial class Stadtansicht</c>): die Einwohner der Bürger-KI, sichtbar in Stadt und Umland.
///
/// Die Darstellung rechnet nichts selbst aus, sie liest nur:
///   • <see cref="Einwohner.Wo"/> – wo jemand gerade ist (null = unterwegs),
///   • <see cref="Einwohner.Weg"/> – von wo nach wo, mit Abmarsch und Ankunft.
/// Daraus folgt in jedem Bild:
///   • unterwegs → die Figur läuft im <see cref="Gassennetz"/> vom alten zum neuen Ort; wie weit, sagt der Anteil der
///     Wegzeit (Minute + angebrochener Bruchteil, also flüssig). Lange Wege werden schneller gegangen, kurze langsamer.
///   • am Ort → sichtbar nur auf Markt, Gasse, am Tor und im Umland. Wer zu Hause, in Schänke, Kirche oder Rathaus ist,
///     ist drinnen und nicht zu sehen. So passt das Bild immer zur Zählung des Kerns.
/// Jede Figur ist ein Modell mit Skelett (Stadtansicht.Figuren.cs); die Bewegung folgt dem Zustand: unterwegs Gehen, Eilen,
/// Gebeugt oder Tragen im Takt des Gehtempos, auf dem Markt nach der Stelle (Stadtansicht.Markt.cs), im Umland Hacken, Bücken, Hüten.
/// </summary>
public partial class Stadtansicht
{
    /// <summary>Eine Figur auf der Straße und was sie sich gemerkt hat, damit nicht jedes Bild neu gerechnet wird.</summary>
    private sealed class Passant
    {
        /// <summary>Lage und Blickrichtung der Figur (vorne ist +Z); das Modell hängt darunter.</summary>
        public required Node3D Knoten { get; init; }
        public required Figur? Figur { get; init; }
        /// <summary>Die Löschkette (Stadtansicht.Loeschkette.cs) hat diese Figur eingezogen: Sie bewegt sich nur dort, die Planung der Passanten lässt sie in Ruhe, bis sie wieder frei ist.</summary>
        public bool Eingezogen { get; set; }
        /// <summary>Geht gebeugt (Bettler, Alte) oder trägt eine Last auf dem Rücken (Kiepe, Bündel).</summary>
        public bool Gebeugt { get; init; }
        public bool Traegt { get; init; }
        /// <summary>Der Weg, für den <see cref="Pfad"/> berechnet wurde (Vergleich über die Referenz: neuer Weg = neue Strecke).</summary>
        public Weg? FuerWeg { get; set; }
        public Vector3[] Pfad { get; set; } = Array.Empty<Vector3>();
        public float Laenge { get; set; }
        /// <summary>Nummer des Einwohners (für die Spur, <see cref="Passantenspur"/>).</summary>
        public int Nummer { get; init; }
        /// <summary>Alter Versatz (Meter, nur für <c>--passantenspur=alt</c> zum Vergleichen).</summary>
        public float Versatz { get; init; }
        /// <summary>Wie weit (Vektor in Metern) die Figur zuletzt neben der Mittellinie des Weges stand (null, wenn sie nicht lief; mit dem Ausweichen vor Karren), und von wo der laufende Weg ihren Versatz beginnt (null = losgegangen an einem Ort).</summary>
        public Vector3 VersatzJetzt { get; set; }
        /// <summary>Die Mittellinie des Pfades für <see cref="Passantenspur.Gehen"/> (neu gebaut, sobald der Pfad wechselt).</summary>
        public PfadMitte? Mitte { get; set; }
        public Vector3 VersatzStart { get; set; }

        /// <summary>Wie weit (Meter) die Figur gerade zusätzlich an den Rand ausweicht, weil ein Karren naht (Schritt 5d).</summary>
        public float Ausweichen { get; set; }
        /// <summary>
        /// Schicht 4 (Stadtansicht.Passantenausweichen.cs): seitlicher Versatz durch Ausweichen vor anderen Figuren (Meter, rechts positiv), die zuletzt
        /// gewählte Seite, der Tempoanteil (1 = frei) und wie viele Meter sie dadurch hinter ihrem Plan ist (holt sie danach auf).
        /// </summary>
        public float Seitlich { get; set; }
        public int Seite { get; set; }
        public float Bremse { get; set; } = 1;

        /// <summary>Klappbrücke (Stadtansicht.Klappbruecke.cs): auf welcher Seite der Schranken die Figur zuletzt draußen war (−1, 1; 0 unbekannt) und ob sie gerade vor der zu Schranke steht (nur Anzeige).</summary>
        public int KlappbrueckeSeite { get; set; }

        public bool KlappbrueckeHalt { get; set; }
        public float Rueckstand { get; set; }
        public float Haltezeit { get; set; }
        /// <summary>Wie viele Meter (Mittellinie) sie noch vom nächsten Ende ihres Weges ist (Anfang oder Ziel) – für die Messung.</summary>
        public float AmRand { get; set; }
        /// <summary>Wie viele Meter (Mittellinie) ihres Weges sie schon gegangen ist (für den Start eines Sonderwagens, <see cref="LeuteImUmriss"/>).</summary>
        public float Wegstelle { get; set; }
        /// <summary>Sie geht gleich aus der Tür, wartet aber noch drinnen, bis die Tür frei ist (unsichtbar, rechnet beim Ausweichen weiter mit).</summary>
        public bool WartetDrinnen { get; set; }
        /// <summary>Wie schnell sich <see cref="Seitlich"/> zuletzt änderte (Meter je echter Sekunde): Die Figur dreht sich ein wenig in diese Richtung.</summary>
        public float SeitRate { get; set; }
        /// <summary>Seite, auf der sie einem Wagen ausweicht (−1 links, 1 rechts, 0 keine), und ob gerade einer etwas auf ihrem Weg sperrt (<see cref="Karrenausweichen"/>).</summary>
        public int KarrenSeite { get; set; }
        public bool KarrenAktiv { get; set; }
        /// <summary>Vor einem Wagen: Anteil ihres Tempos (1 = frei), wie lange sie schon wartet, und ob sie danach durchgeht.</summary>
        public float KarrenBremse { get; set; } = 1f;
        public float KarrenWarten { get; set; }
        public bool KarrenDurch { get; set; }
        /// <summary>Ihr Plan, wenn sie sonst ein Wagen berührte (<see cref="Karrenvorschau"/>); erst angelegt, wenn ihr einer nahe kommt.</summary>
        public Karrenvorschau.Merkzettel? KarrenPlan { get; set; }
        /// <summary>Stehend am Markt oder in der Gasse: ihr Platz, wie weit sie vor einem Wagen daneben steht (<see cref="Karrenbeiseite"/>) und ob sie verborgen ist, weil sie
        /// erst neben ihm erschien.</summary>
        public Vector3 StandOrt { get; set; }
        public Karrenbeiseite.Steher Beiseite { get; } = new();
        public bool VorWagenVerborgen { get; set; }
        /// <summary>Unterwegs angehalten: wie schnell sie gerade zur Seite tritt (Meter je Sekunde, rechts positiv), ihre seitliche Lage im vorigen Bild, wie weit sie sich dafür gedreht hat und ob sie Schritte macht.</summary>
        public float TrittRate { get; set; }
        public float QuerZuletzt { get; set; }
        public float TrittWinkel { get; set; }
        public bool Tritt { get; set; }
        public bool TrittNoch { get; set; }
        /// <summary>Wartend vor einem Wagen: Sie tritt gerade zur Seite (<see cref="Karrenausweichen.TrittWeiter"/>).</summary>
        public bool TrittLaeuft { get; set; }
        /// <summary>Wartend vor einem Wagen: Andere schieben sie, und sie macht dabei Schritte; ihre seitliche Lage beim letzten Stehen (<see cref="Karrenausweichen.SchubSchritte"/>).</summary>
        public bool Schub { get; set; }
        public float SchubVon;
        /// <summary>Die gezeigte Ausweichdrehung (Bogenmaß), geglättet mit <see cref="Passantenspur.DrehRate"/>.</summary>
        public float Ausweichwinkel { get; set; }
        /// <summary>Für das Ausweichen, gesetzt in <see cref="Laufen"/>: Rechtsrichtung, Geschwindigkeit (Meter je echter Sekunde) und wie weit der Versatz
        /// nach links und rechts gehen darf, ohne der Wand zu nahe zu kommen.</summary>
        public Vector3 RechtsJetzt { get; set; }
        public Vector3 Geschwindigkeit { get; set; }
        public float RaumLinks { get; set; }
        public float RaumRechts { get; set; }
        /// <summary>Halbe Körperbreite (Meter, nach Volk): Darunter überschneiden sich zwei Figuren.</summary>
        public float Radius { get; init; } = 0.22f;
        /// <summary>Um wie viele Spielminuten sie bei diesem Weg später losgeht als der Kern (<see cref="Passantenspur.Losgehversatz"/>).</summary>
        public double Verzoegerung { get; set; }
        /// <summary>Wann sie an dem Ort angekommen ist, an dem der laufende Weg beginnt (für den Platz in der Gasse, an dem sie stand), und für welchen Weg das gilt.</summary>
        public long? VonZeit { get; set; }
        public Weg? VonZeitFuer { get; set; }
        /// <summary>Eigenes Gehtempo in Metern je echter Sekunde bei Tempo 1 (<see cref="Reichsgilde.Gehtempo"/>).</summary>
        public float Gehtempo { get; init; }
        public Hangweg? Hang;
        public float Gehstrecke => Hang?.Dauer ?? Laenge;
        public float Hangtempo { get; set; } = 1;

        public float Weganteil(double minute)
        {
            float zeit = (float)Math.Clamp((minute - LaufStart) / Math.Max(LaufEnde - LaufStart, 1e-9), 0, 1);
            var (anteil, tempo) = Hang?.Bei(zeit) ?? (zeit, 1f);
            Hangtempo = tempo;
            return anteil;
        }
        /// <summary>Bild, für das <see cref="NaheWert"/> und <see cref="VorWert"/> (nah am Bild: 40 m, Vorlauf: 90 m) gerechnet sind.</summary>
        public int NaheStempo { get; set; } = -1;
        public Vector3[]? NaheFuer { get; set; }
        public bool NaheWert { get; set; }
        public bool VorWert { get; set; }
        /// <summary>Wann die Figur für den aktuellen Weg losgeht und ankommt (Spielminuten, mit Bruchteil).</summary>
        public double LaufStart { get; set; }
        public double LaufEnde { get; set; }
        /// <summary>Wo die Figur zuletzt stand (null = sie lief). Steht sie noch dort, wird nichts neu gesetzt.</summary>
        public (Aufenthalt Ort, Weg? Weg)? Stand { get; set; }
        /// <summary>Die Stelle auf dem Markt, zu der sie geht oder an der sie steht, und die, die sie gerade verlässt (−1 = keine).
        /// Die alte wird frei, sobald die Figur losgeht.</summary>
        public int Marktstelle { get; set; } = -1;
        public int AlteMarktstelle { get; set; } = -1;
        /// <summary>Laterne oder Fackel in der Hand, solange es dunkel ist (Stadtansicht.Nachtlichter.cs); null, bis die Figur das erste Mal im Dunkeln draußen ist.</summary>
        public Traglicht? Licht { get; set; }

        // Markt v3 (Stadtansicht.Marktbummel.cs): von Ziel zu Ziel über den Platz
        /// <summary>Geht sie gerade auf dem Markt von einer Stelle zur nächsten (ein Weg der Darstellung, nicht des Kerns)?</summary>
        public bool ImBummel { get; set; }
        /// <summary>Hafenarbeit (Stadtansicht.Hafenarbeit.cs): der Weg über das Gassennetz zum Ziel von <see cref="HinGehen"/> (Wegpunkte), das Ziel, für das er gilt, und der nächste Punkt.</summary>
        public List<Vector3>? HafenRoute { get; set; }
        public Vector3 HafenRouteZiel { get; set; }
        public int HafenRouteNaechster { get; set; }
        /// <summary>Wann (Spielminute) sie am Markt angekommen ist (−1 = noch nicht), das wievielte Ziel sie hat, bis wann die Pause dauert, seit wann sie an der Stelle steht und seit wann allein in der Gruppe (−1 = nicht allein).</summary>
        public long BummelAnkunft { get; set; } = -1;
        public int BummelZaehler { get; set; }
        public double BummelBis { get; set; }
        public double AnStelleSeit { get; set; }
        public double AlleinSeit { get; set; } = -1;
        /// <summary>Auf welchem Platz sie gerade um den Brunnen geht (−1 = nicht).</summary>
        public int KreistAuf { get; set; } = -1;
        /// <summary>Dreht sich nach der Ankunft noch weich zur Blickrichtung ihrer Stelle.</summary>
        public bool Drehen { get; set; }
        /// <summary>Wie weit die Figur auf dem Markt seitlich der Mittellinie stehen darf (v3, links ≤ 0, rechts ≥ 0; ±3 = keine Grenze), nur begrenzt geändert.</summary>
        public float GrenzeLinks { get; set; } = -3;
        public float GrenzeRechts { get; set; } = 3;
        /// <summary>Markt v3: Der Teil des Weges auf einem Platz ist noch nicht über die freie Fläche gesucht (geschieht kurz vor dem Losgehen).</summary>
        public bool PlatzOffen { get; set; }
        /// <summary>Beginnt der laufende Weg auf dem Pflaster eines Platzes (dann geht sie erst los, wenn der Weg über die Fläche gesucht ist)?</summary>
        public bool PfadBeginntAufPlatz { get; set; }
        /// <summary>Lage im letzten Bild (nur für die Messung).</summary>
        public Vector3? Messlage { get; set; }
        /// <summary>Wurde die Figur im letzten Bild gezeigt und lag im Bild? Zählt für den Deckel und die Skelettgrenze (<see cref="Passantendeckel"/>).</summary>
        public bool ImBildMerk { get; set; }
    }

    /// <summary>
    /// Der Pfad einer Figur als Mittellinie für die Spur (auf dem Boden, mit der Breite jedes Stücks aus der Karte: <see cref="PfadBreiten"/>), dazu ihre
    /// <see cref="Boden"/>meter (<see cref="Passantenspur.Bodenmeter"/>): Die Figur geht nach dem Weg, den sie auf ihrer Spur wirklich zurücklegt.
    /// </summary>
    private sealed class PfadMitte : Passantenspur.Polylinie
    {
        public PfadMitte(Vector3[] pfad, float[] halbe) : base(pfad.Select(v => (v.X, v.Z)).ToArray(), halbe) => Pfad = pfad;
        public Vector3[] Pfad { get; }
        /// <summary>Ohne gerundete Mittellinie (<c>--passantenspur=v1</c>: wie bis Schicht 3).</summary>
        public bool OhneRundung { get; init; }
        public override (float X, float Z)? Gerundet(float strecke, float fenster) => OhneRundung ? null : base.Gerundet(strecke, fenster);
        public float[] Boden { get; set; } = Array.Empty<float>();
        /// <summary>Abstand der Stützpunkte von <see cref="Boden"/> (lange Wege gröber, <see cref="Passantenspur.BodenschrittLang"/>).</summary>
        public float BodenSchritt { get; set; } = Passantenspur.Bodenschritt;
        public float Bodenlaenge => Boden.Length > 0 && Fertig ? Boden[^1] : Laenge;
        /// <summary>Bis zu welchem Eintrag <see cref="Boden"/> schon gerechnet ist (lange Tabellen werden über mehrere Bilder gefüllt), und ob sie fertig ist.</summary>
        public int BodenBis { get; set; }
        public bool Fertig => BodenBis >= Boden.Length - 1;
        /// <summary>Der Versatz am Anfang, mit dem die Tabelle gerechnet wird.</summary>
        public (float X, float Z) Start { get; set; }
        public int Nummer { get; set; }
    }

    private readonly Dictionary<int, Passant> _passanten = new();

    /// <summary>Nummern der Einwohner, die gerade im Dom angekommen sind – dort sitzen sie auf den Bänken (Stadtansicht.Sonderbauten.cs).</summary>
    private readonly HashSet<int> _imDom = new();
    private readonly Dictionary<Aufenthalt, Vector3> _verweilpunkte = new();
    private Node3D? _passantenEbene;

    // Messung der Rechenzeit (nur Protokoll, alle 10 Sekunden)
    private readonly Stopwatch _passantenUhr = new(), _messUhr = Stopwatch.StartNew();
    private double _passantenZeit, _passantenSeitMessung;
    private int _passantenBilder;

    /// <summary>Ab diesem Alter haben Einwohner graues Haar und gehen gebeugt.</summary>
    private const int GrauAb = 55, GebeugtAb = 65;

    /// <summary>Jedes Bild: alle Einwohner an ihren Platz stellen und die Figuren im Bild bewegen.</summary>
    /// <summary>Wie viele Figuren der Einwohner höchstens in einem Bild neu gebaut werden (der Rest folgt in den nächsten Bildern).</summary>
    private const int PassantenNeuJeBild = 24;

    /// <summary>Zeigt das Modell oder überlässt die Figur dem MultiMesh, und schaltet danach ihr Licht: beides im selben Bild, sonst fehlte die Laterne kurz.</summary>
    private void ModellUndLichtZeigen(Passant p, Einwohner e, bool viele)
    {
        // In großen Städten ist das Modell weit außerhalb des Bildes ausgeblendet (kein Schatten, kein Zeichnen); die Figur selbst läuft weiter
        if (p.Figur is { } modell && (!viele || p.Knoten.Visible))
        {
            var zeigen = (!viele || ImBild(p.Knoten.Position, 30f)) && !(modell.Probe && _probeVat && !modell.ProbeNah && ProbeArtGebacken(modell.ProbeArt) && !HinktAmSkelett(modell)); // gebackene Probe: das MultiMesh zeichnet sie (außer nah vor der Ego-Kamera)
            if (modell.Modell.Visible != zeigen) modell.Modell.Visible = zeigen;
        }
        PassantLichtStellen(p, e); // Laterne oder Fackel im Dunkeln (Stadtansicht.Nachtlichter.cs)
    }

    private void PassantenAktualisieren(double minuteGenau, double delta)
    {
        _passantenUhr.Restart();
        _profilUhr.Restart(); // die Zeit zwischen den Bildern zählt nicht als „Rest“
        var tv = Ladezeit.Uhr();
        FigurenBildVorbereiten(); // Sichtfeld und Bildrate der Figuren (Stadtansicht.Figuren.cs)
        ProbeStufeWaehlen();      // nur mit --passantenprobe: Skelett oder gebacken (Stadtansicht.Passantenprobe.cs)
        FingerStufenWaehlen(delta); // Fingerknochen nah/mittel (Stadtansicht.FigurenLod.cs)
        Ladezeit.Dazu("Passanten: Bild vorbereiten, Stufen", tv);
        _figurenBewegt = 0;
        var sekunden = _simulation is { Takt.IstPausiert: false } ? delta : 0; // in der Pause stehen auch die Bewegungen still
        _bildSekunden = sekunden;
        WagenstreifenRechnen((float)sekunden); // was die Wagen gerade belegen (Stadtansicht.Karrenausweichen.cs)
        _marktUhr += sekunden;
        var t0 = Ladezeit.Uhr();
        MarktAktualisieren(minuteGenau, sekunden); // Auslagen und Verkäufer (Stadtansicht.Markt.cs)
        Ladezeit.Dazu("Passanten: Markt (Auslagen, Verkäufer)", t0);
        if (_simulation?.Wirtschaft?.Einwohnerschaft is not { IstAktiv: true } einwohnerschaft || !_wohnhaeuserGebaut) return;
        _passantenEbene ??= NeueEbene();
        ProbeMessfigurenAktualisieren(sekunden, delta); // nur mit --passantenprobe=<n> (Stadtansicht.Passantenprobe.cs)
        var ticksJeSekunde = _simulation.Takt.TicksProSekunde;

        t0 = Ladezeit.Uhr();
        MarktflaechenPflegen(sekunden); // Markt v3: Belegung der Wege, Stehende (Stadtansicht.Marktbummel.cs)
        Ladezeit.Dazu("Passanten: Marktflächen pflegen", t0);
        Profil(0);
        BodenmeterFuellen();            // angefangene Tabellen der Bodenmeter weiterrechnen, solange Zeit ist
        Profil(1);
        var einwohner = einwohnerschaft.Einwohner;
        // In großen Städten (Bürgerdichte, Köln über 400 Einwohner) laufen Figuren außerhalb des Bildes nur jedes sechste Bild weiter
        var viele = einwohner.Count > VieleFiguren;
        var ausserhalbJedes = viele ? 2 * AusserhalbJedes : AusserhalbJedes;
        var neuGebaut = 0;
        DeckelVorbereiten(); // Schwelle aus Zoom, Regler und Deckel (Passantendeckel); zählt auch die Figuren im Bild
        foreach (var e in einwohner)
        {
            var darf = Passantendeckel.Gezeigt(e.Nummer, _deckelSchwelle) && !_brandnachbarn.Contains(e.Nummer); // stabile Teilmenge über die Nummer (Zoom, Regler „Menge der Passanten“, Deckel)
            if (!_passanten.TryGetValue(e.Nummer, out var p))
            {
                // Nur Sichtbare werden gebaut: wer nicht zur Teilmenge gehört oder weit außerhalb von Bild und Rand ist, bekommt noch keine Figur
                if (!darf || !UngebautNahBild(e)) continue;
                // Eine Figur baut sich in ein paar Millisekunden; alle 430 auf einmal waren das erste Bild nach dem Laden von Köln mit 1,3 bis 3 s Stillstand.
                // Darum nur so viele je Bild – wer noch fehlt, kommt im nächsten (die Figuren sind beim Start meist zu Hause).
                if (neuGebaut >= PassantenNeuJeBild) continue;
                neuGebaut++;
                _passanten[e.Nummer] = p = Ladezeit.Zaehlen("Passant bauen", () => PassantBauen(e));
            }
            if (p.Eingezogen) continue; // Helfer der Löschkette: Lage, Gang und Pose bestimmt sie (Stadtansicht.Loeschkette.cs)
            if (!darf)
            {
                p.ImBildMerk = false;
                PassantVerbergen(p, e.Nummer);
                continue;
            }
            // Weit außerhalb von Bild und Rand (Passantendeckel.Rand) wird nur jedes achte Bild gerechnet (Plan, Weg, Lage); die Lage folgt dem Plan, nichts geht verloren
            if (!ImBild(p.Knoten.Position, Passantendeckel.Rand) && (p.Nummer + _figurenBild) % Passantendeckel.FernJedes != 0)
            {
                p.ImBildMerk = false;
                continue;
            }

            // Wo die Figur ist, sagt ihr eigener Laufplan (siehe LaufPlanen): vor dem Losgehen am alten Ort,
            // nach der Ankunft am neuen, dazwischen unterwegs.
            var weg = e.Weg;
            Profil(0);
            // Ein neuer Weg des Kerns wird nur geplant, solange in diesem Bild noch Zeit für Wegsuchen ist – zur vollen Stunde bekommen in Köln über hundert
            // zugleich einen Weg, das verteilt sich so auf einige Bilder. Bis dahin bleibt alles, wie es war (wer geht, geht seinen alten Weg weiter, wer steht,
            // steht noch ein, zwei Bilder länger)
            if (weg is not null && !ReferenceEquals(p.FuerWeg, weg) && !MarktV2 && !WegsucheFrei())
            {
                if (p.Stand is null && p.Knoten.Visible && p.Pfad.Length > 0) Laufen(p, e.Nummer, minuteGenau, ticksJeSekunde);
                else if (p.Stand is not null && p.Figur is { Bewegung: "Reden" } redend && !NochGespraech(p)) BewegungSetzen(redend, "Stehen"); // der Partner ist gegangen
                if (p.Stand is { Item1.Ort: Stadtort.Gasse or Stadtort.Markt } && !SpurAlt) StehenGemessen(p, (float)sekunden);
                ModellUndLichtZeigen(p, e, viele); // auch jetzt kann er vom Skelett zur gebackenen Fassung wechseln
                if (p.Knoten.Visible && p.Figur is { } wartend) FigurImBildBewegen(wartend, p.Knoten.Position, sekunden);
                continue;
            }
            var planUhr = weg is not null && !ReferenceEquals(p.FuerWeg, weg) ? Stopwatch.StartNew() : null;
            var netzMs = 0.0;
            if (weg is not null && !ReferenceEquals(p.FuerWeg, weg))
            {
                // Geht die Figur gerade im Bild und ist mit ihrem alten Weg noch nicht fertig (sie geht langsamer, als der Kern rechnet), reißt
                // sie nicht ab: Sie geht von der Stelle, an der sie ist, über die Gassen zum Anfang des neuen Weges (siehe Weitergehen).
                var weiter = MitteDesWegesWennImBild(p, minuteGenau);
                var figurImBild = weiter is not null && ImBild(p.Knoten.Position);
                p.VersatzStart = weiter is not null ? p.VersatzJetzt : Vector3.Zero; // Anschluss an den laufenden Weg: der Versatz (samt Ausweichen und Richtung) geht weich in den neuen über (wer beiseite steht, nimmt das in Laufen mit)
                (p.Ausweichen, p.Seitlich, p.Seite, p.Rueckstand, p.SeitRate, p.Haltezeit, p.Bremse) = (0, 0, 0, 0, 0, 0, 1);
                (p.KarrenSeite, p.KarrenBremse, p.KarrenWarten, p.KarrenDurch) = (0, 1f, 0f, false); // kehrt sie neben einem Wagen um, liegt ihre freie Seite auf der anderen Hand: nach ihrer Lage neu wählen
                p.KarrenPlan?.Vergessen();
                (p.ImBummel, p.BummelAnkunft, p.KreistAuf) = (false, -1, -1);
                if (weiter is null) (p.GrenzeLinks, p.GrenzeRechts) = (-3f, 3f); // neu von einem Ort aus: keine alte Grenze // ein Weg des Kerns beendet das Bummeln (ein Gang über den Platz geht weiter, siehe Weitergehen)
                // Wo sie steht, wenn der Weg dort beginnt, wo der alte endete: der Platz ihrer Ankunft (nicht ein neuer aus der Abmarschzeit)
                (p.VonZeit, p.VonZeitFuer) = p.FuerWeg is { } vorher && vorher.Nach == weg.Von ? ((long?)vorher.Ankunft, weg) : ((long?)null, (Weg?)null);
                var altPfad = p.Pfad;
                p.FuerWeg = weg;
                var netzUhr = ProfilMessen ? Stopwatch.StartNew() : null;
                p.Pfad = Strecke(weg, e, p);
                if (netzUhr is not null) { netzMs = netzUhr.Elapsed.TotalMilliseconds; _netzMax = Math.Max(_netzMax, netzMs); }
                p.Laenge = Gassennetz.Laenge(p.Pfad);
                LaufPlanen(p, weg);
                // Wer schlendert, ist beim Losgehen und Ankommen schon ein Stück weiter auf dem Rundgang: den Weg mit diesen Zeiten neu legen
                if (p.Pfad.Length > 0 && (AufDemRundgang(p.AlteMarktstelle) || AufDemRundgang(p.Marktstelle)))
                {
                    p.Pfad = PfadBauen(weg, e, p, AufDemRundgang(p.AlteMarktstelle) ? p.LaufStart : weg.Abmarsch, AufDemRundgang(p.Marktstelle) ? p.LaufEnde : weg.Ankunft);
                    p.Laenge = Gassennetz.Laenge(p.Pfad);
                    LaufPlanen(p, weg);
                }
                if (weiter is { } strecke && p.Pfad.Length > 0 && (figurImBild || NeuerWegImBild(p, minuteGenau))) Weitergehen(p, weg, altPfad, strecke, minuteGenau);
                // Sichtbar dastehend ohne Anschluss (alter Weg schon zu Ende) und spät geplant: jetzt losgehen statt die verstrichene Zeit nachzuholen
                if (weiter is null && p.Pfad.Length > 0)
                    (p.LaufStart, p.LaufEnde) = Gehtempo.AbmarschAbJetzt(p.LaufStart, p.LaufEnde, minuteGenau, p.Knoten.Visible && ImBild(p.Knoten.Position));
                var bodenUhr = ProfilMessen ? Stopwatch.StartNew() : null;
                if (!SpurAlt && p.Pfad.Length > 0 && (!viele || VorBild(p))) MitteAnlegen(p); // Mittellinie gleich hier, Bodenmeter über die nächsten Bilder verteilt (BodenmeterFuellen); in großen Städten erst, wenn die Figur dem Bild nahe kommt (Vorlauf, siehe unten)
                if (bodenUhr is not null) _bodenMax = Math.Max(_bodenMax, bodenUhr.Elapsed.TotalMilliseconds);
                if (planUhr is not null) WegsucheZaehlen(planUhr.Elapsed.TotalMilliseconds);
            }
            // Wer dem Bild näher kommt (90 m Rand), bekommt jetzt Mittellinie und verteilte Bodenmeter – bis sie 40 m vom Bild ist, ist die Tabelle fertig
            if (viele && p.Stand is null && p.Pfad.Length > 0 && !(p.Mitte is { } vorhanden && ReferenceEquals(vorhanden.Pfad, p.Pfad)) && !SpurAlt && VorBild(p)) MitteAnlegen(p);
            Profil(1); // neue Wege planen
            // Ist der Kern längst fertig und sieht keiner hin (weder die Figur noch ihr Ziel), kommt sie unbemerkt an: nie sichtbar springen
            if (weg is not null && p.Stand is null && p.Knoten.Visible && p.Pfad.Length > 0 && minuteGenau >= weg.Ankunft + p.Verzoegerung && minuteGenau < p.LaufEnde
                && !ImBild(p.Knoten.Position) && !ImBild(AufFuss(p.Pfad[^1])))
                p.LaufEnde = minuteGenau;
            // Markt v3: Weg über den Platz kurz vor dem Losgehen suchen, höchstens so viele je Bild, wie die Zeit erlaubt (Stadtansicht.Marktbummel.cs)
            Profil(0);
            if (p.PlatzOffen && weg is not null && minuteGenau >= p.LaufStart - PlatzVorlauf && !PlatzNachplanen(p, minuteGenau)
                && p.PfadBeginntAufPlatz && minuteGenau >= p.LaufStart && minuteGenau < p.LaufEnde)
            {
                // keine Zeit mehr in diesem Bild und der Weg beginnt auf dem Platz: noch ein Bild stehen bleiben (sonst ginge sie die rohe Linie durch den Brunnen)
                var schieben = minuteGenau - p.LaufStart + 1e-3;
                (p.LaufStart, p.LaufEnde) = (p.LaufStart + schieben, p.LaufEnde + schieben);
            }
            // Bodenmeter: Wer jetzt losginge, deren Tabelle aber noch nicht fertig ist, rechnet ein Stück weiter (wenn Zeit ist) und wartet sonst ein Bild
            if (weg is not null && p.Stand is not null && p.Mitte is { Fertig: false } offen && ReferenceEquals(offen.Pfad, p.Pfad)
                && minuteGenau >= p.LaufStart && minuteGenau < p.LaufEnde)
            {
                if (WegsucheFrei())
                {
                    var uhr = Stopwatch.StartNew();
                    BodenFuellen(offen, 2 * BodenStueck);
                    WegsucheZaehlen(uhr.Elapsed.TotalMilliseconds);
                }
                if (!offen.Fertig)
                {
                    var schieben = minuteGenau - p.LaufStart + 1e-3;
                    (p.LaufStart, p.LaufEnde) = (p.LaufStart + schieben, p.LaufEnde + schieben);
                }
            }
            Profil(1); // Wege planen (auch über die Fläche)
            var losgegangen = weg is null || minuteGenau >= p.LaufStart;
            if (losgegangen && p.AlteMarktstelle >= 0)
            {
                MarktstelleRaeumen(p.AlteMarktstelle, e.Nummer);
                p.AlteMarktstelle = -1;
            }
            // angekommen erst, wenn auch der Rückstand vom Ausweichen aufgeholt ist
            Aufenthalt? wo = weg is null || minuteGenau >= p.LaufEnde && p.Rueckstand <= 0.01f ? e.Aufenthalt
                           : !losgegangen ? weg.Von
                           : null;
            // Markt v3: Wer auf dem Markt von Stelle zu Stelle geht, läuft, bis er dort ist (Stadtansicht.Marktbummel.cs)
            if (p.ImBummel && wo is { Ort: Stadtort.Markt })
            {
                if (minuteGenau < p.LaufEnde || p.Rueckstand > 0.01f) wo = null;
                else p.ImBummel = false;
            }
            Profil(0);
            if (wo is { } ort)
            {
                // Am Hafen übernimmt die Hafenarbeit: tragen, warten, beaufsichtigen (Stadtansicht.Hafenarbeit.cs)
                if (ort.Ort != Stadtort.Hafen || !HafenarbeitStellen(p, e, ort, minuteGenau, sekunden, ticksJeSekunde))
                    AmOrtStellen(p, e, ort, weg, minuteGenau, losgegangen);
                if (ort.Ort is Stadtort.Gasse or Stadtort.Markt && !SpurAlt && p.Figur is not null) StehenGemessen(p, (float)sekunden); // vor Wagen zur Seite treten (Stadtansicht.Karrenausweichen.cs)
                Profil(2); // am Ort stellen (auch Bummeln)
            }
            else if (p.Stand is null && p.Knoten.Visible && !p.WartetDrinnen && (p.Nummer + _figurenBild) % ausserhalbJedes != 0 && !ImBild(p.Knoten.Position))
            {
                // Außerhalb des Bildes (mit 1,5 m Rand) läuft sie nur jedes dritte Bild weiter – ihre Lage folgt dem Plan, nichts geht verloren, und ehe sie
                // ins Bild kommt, ist sie wieder jedes Bild dran (1.11.2026: Laufen war in Köln der größte Posten)
            }
            else if (_figurenTeiler > 1 && !p.KarrenAktiv && p.Stand is null && p.Knoten.Visible && !p.WartetDrinnen && p.Pfad.Length > 0 && (p.Nummer + _figurenBild) % (_figurenTeiler + 1) != 0
                     && ImBild(p.Knoten.Position))
            {
                // Weit herausgezoomt (Zoomstufe 50 und 100): Die volle Rechnung (Spur, Ecken, Platz) nur jedes dritte oder vierte Bild, gestaffelt nach der Nummer;
                // dazwischen schiebt die Figur sich mit ihrer letzten Geschwindigkeit weiter (Höhe und Blick bleiben) – im nächsten vollen Bild gilt wieder der Plan, es driftet nichts
                // Vor Wänden, Ecken und am Wegende sofort die volle Schrittprüfung: Die Schätzung lief dort sonst in Hausflächen oder über das Ziel hinaus (W-2, 19.12.2026)
                var schaetzung = p.Knoten.Position + p.Geschwindigkeit * (float)sekunden;
                if (p.Geschwindigkeit != Vector3.Zero && SchaetzungUnsicher(p, schaetzung)) Laufen(p, e.Nummer, minuteGenau, ticksJeSekunde);
                else if (p.Geschwindigkeit != Vector3.Zero) p.Knoten.Position = MarktAbstandHalten(p, schaetzung);
                Profil(3);
            }
            else
            {
                Laufen(p, e.Nummer, minuteGenau, ticksJeSekunde);
                Profil(3); // laufen
            }
            ModellUndLichtZeigen(p, e, viele);
            Profil(4); // Licht
            if (p.Knoten.Visible && p.Figur is { } figur)
                FigurImBildBewegen(figur, p.Knoten.Position, sekunden);
            p.ImBildMerk = p.Knoten.Visible && ImBild(p.Knoten.Position);
            Profil(5); // Figur bewegen (Pose)
        }

        // Verstorbene und Weggezogene verschwinden. Verglichen werden die Nummern, nicht die Anzahl: Zieht im selben Takt jemand weg und jemand zu,
        // bliebe die Zahl gleich. Die Einwohner ändern sich nur mit einem Takt des Kerns: einmal je Spielminute reicht. Menge und Liste werden
        // wiederverwendet, die Prüfung legt nichts neu an
        if ((long)minuteGenau != _verstorbeneGeprueft)
        {
            _verstorbeneGeprueft = (long)minuteGenau;
            _einwohnerNummern.Clear();
            foreach (var e in einwohner) _einwohnerNummern.Add(e.Nummer);
            _verschwunden.Clear();
            foreach (var nummer in _passanten.Keys)
                if (!_einwohnerNummern.Contains(nummer)) _verschwunden.Add(nummer);
            foreach (var nummer in _verschwunden)
            {
                MarktstelleRaeumen(_passanten[nummer].Marktstelle, nummer);
                MarktstelleRaeumen(_passanten[nummer].AlteMarktstelle, nummer);
                if (_passanten[nummer].Figur is { } weg) _probeTrachten.Remove(weg); // sonst hielte die Liste sie bis zum nächsten Stufenwechsel fest
                var entfernt = _passanten[nummer];
                _bodenOffen.RemoveAll(q => q == entfernt); // sonst liest BodenmeterFuellen den freigegebenen Knoten
                entfernt.Knoten.QueueFree();
                _passanten.Remove(nummer);
                _imDom.Remove(nummer);
            }
        }

        Profil(0);
        AusweichenRechnen((float)sekunden, minuteGenau); // Schicht 4 für das nächste Bild (Stadtansicht.Passantenausweichen.cs)
        Profil(6); // Ausweichen
        if (NaeheMessen) { NaeheZaehlen(sekunden); MarktMessen(sekunden); }
        Profil(7); // Messung (nur mit --passantennaehe)
        PassantenHervorheben();
        Profil(8); // Hervorheben
        PassantNahFolgen(delta); // nur mit --passantnah (Stadtansicht.Passantnah.cs)
        KarrenKurveFolgen(delta); // nur mit --karrenkurve (Stadtansicht.Karrenkurve.cs)
        _passantenZeit += _passantenUhr.Elapsed.TotalMilliseconds;
        _passantenSchlimmstes = Math.Max(_passantenSchlimmstes, _passantenUhr.Elapsed.TotalMilliseconds);
        BegehbarkeitPflegen(delta);
        KarrenwegeVorrechnen(); // Stadtansicht.Karren.cs
        ParkSperrenSchreiben(); // nur mit --parksperren (Stadtansicht.Parkprobe.cs)
        KollisionsprobeTakt(delta);
        _passantenBilder++;
        _profilBilder++;
        if (ProfilMessen)
        {
            for (var i = 0; i < _profilBild.Length; i++) _profilMax[i] = Math.Max(_profilMax[i], _profilBild[i]);
            Array.Clear(_profilBild);
            _flaecheBildMax = Math.Max(_flaecheBildMax, _flaechenZeit - _flaecheBildVorher);
            _flaecheBildVorher = _flaechenZeit;
        }
        _passantenBewegtSumme += _figurenBewegt;
        _passantenSeitMessung += delta;
        if (_passantenSeitMessung >= 10)
        {
            // Wie schnell die Laufenden gerade gehen (Meter je echter Sekunde bei Tempo 1) – zum Prüfen der Gehtempi
            var sekundenJeMinute = _simulation.Takt.RundenDauerSekunden / Reichsgilde.Core.Zeit.Spielzeit.MinutenProTag;
            var laufend = _passanten.Values.Where(p => p.Stand is null && p.Knoten.Visible && p.LaufEnde > p.LaufStart)
                                           .Select(p => p.Laenge / ((p.LaufEnde - p.LaufStart) * sekundenJeMinute)).ToList();
            var tempi = laufend.Count == 0 ? "" : $"Gehtempo Ø {laufend.Average():0.0} m/s, höchstens {laufend.Max():0.0} m/s, ";
            if (NaeheMessen) { NaeheMelden(); MarktMelden(); } // Stadtansicht.Passantenausweichen.cs, Stadtansicht.Marktbummel.cs
            if (ProfilMessen) ProfilMelden();
            GD.Print($"Passanten: {_passanten.Count} Figuren, {_passanten.Values.Count(p => p.Knoten.Visible)} sichtbar, " +
                     $"{_passantenBewegtSumme / (double)_passantenBilder:0} bewegt je Bild, {tempi}" +
                     $"{_passantenZeit / _passantenBilder:0.00} ms je Bild (schlimmstes {_passantenSchlimmstes:0.0} ms), {Engine.GetFramesPerSecond()} Bilder/s " +
                     $"({_messUhr.Elapsed.TotalMilliseconds / _passantenBilder:0} ms Bildzeit), " +
                     $"{RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} Zeichenaufrufe" +
                     (MarktV2 ? "" : $", Wege über die Marktfläche {_flaechenWege} in {_flaechenZeit:0.0} ms, Bummelgänge {_bummelGaenge} von {_bummelVersuche}, " +
                                     $"am Markt stehend {_passanten.Values.Count(q => q.Stand is { Ort.Ort: Stadtort.Markt } && q.Knoten.Visible)}, bummelnd {_passanten.Values.Count(q => q.ImBummel)}"));
            (_flaechenWege, _flaechenZeit, _bummelGaenge, _bummelVersuche, _flaecheBildVorher) = (0, 0, 0, 0, 0);
            _passantenZeit = 0;
            _passantenSchlimmstes = 0;
            _passantenBilder = 0;
            _passantenBewegtSumme = 0;
            _passantenSeitMessung = 0;
            _messUhr.Restart();
        }
    }

    private long _verstorbeneGeprueft = -1;
    private readonly HashSet<int> _einwohnerNummern = new();
    private readonly List<int> _verschwunden = new();
    private long _passantenBewegtSumme;
    private double _passantenSchlimmstes;

    // ── Passantendeckel (Nutzer 22.11.2026): nur Sichtbare, höchstens 400 zugleich, Dichte nach Zoom; Rechnung in Passantendeckel.cs ──
    private int _deckelSchwelle = 1000;   // Promille der Figuren (nach Rang), die jetzt gezeigt werden dürfen
    private int _deckelImBild;            // wie viele Figuren im letzten Bild gezeigt waren und im Bild lagen
    private readonly int[] _deckelRang = new int[1000];

    /// <summary>Einmal je Bild vor der Schleife: zählt die Figuren im Bild je Rang und setzt die Schwelle neu (Zoom, Regler, Deckel).</summary>
    private void DeckelVorbereiten()
    {
        Array.Clear(_deckelRang);
        var zahl = 0;
        foreach (var q in _passanten.Values)
            if (q.ImBildMerk) { _deckelRang[Passantendeckel.Rang(q.Nummer)]++; zahl++; }
        _deckelImBild = zahl;
        _deckelSchwelle = Passantendeckel.Schwelle(_deckelSchwelle, Passantendeckel.Promille(_kamera.Size, Fenster.PassantenMenge), _deckelRang);
    }

    /// <summary>
    /// Liegt eine noch nicht gebaute Figur (Heimat, Ziel oder Mitte ihres Weges) im Bild mit Rand? Nur sie wird gebaut. Teuer ist das Nachsehen nur
    /// wenig, aber nicht umsonst: es geschieht nur in jedem achten Bild je Figur.
    /// </summary>
    private bool UngebautNahBild(Einwohner e)
    {
        if ((e.Nummer + _figurenBild) % Passantendeckel.FernJedes != 0) return false;
        Vector3? Punkt(Aufenthalt a) => a.Ort == Stadtort.Markt ? MarktFuer(e)?.Mitte : TuerVon(a) ?? (Draussen(a) ? Verweilpunkt(a, e) : null);
        bool Nah(Vector3? p) => p is { } q && ImBild(q, Passantendeckel.Rand);
        if (e.Weg is { } weg)
        {
            var von = Punkt(weg.Von);
            var nach = Punkt(weg.Nach);
            return Nah(von) || Nah(nach) || von is { } v && nach is { } n && Nah((v + n) * 0.5f);
        }
        return Nah(Punkt(e.Aufenthalt));
    }

    /// <summary>Laufende außerhalb des Bildes werden nur jedes so vielte Bild weitergestellt (über die Nummer verteilt).</summary>
    private const int AusserhalbJedes = 3;

    /// <summary>Ab so vielen Einwohnern rechnet die Darstellung sparsamer: außerhalb des Bildes seltener laufen, kein Ausweichen, kein Bummeln.</summary>
    private const int VieleFiguren = 300;

    // ── Profil der Rechenzeit (Startoption --passantenprofil=1, nur Protokoll) ──
    private static readonly bool ProfilMessen = Wasserarten.Startoption("passantenprofil") is "1" or "an" or "ja";
    private static readonly string[] ProfilNamen = { "Rest", "Wege planen", "am Ort", "Laufen", "Licht", "Pose", "Ausweichen", "Messung", "Hervorheben" };
    private readonly double[] _profilMs = new double[9], _profilBild = new double[9], _profilMax = new double[9];
    private double _flaecheBildMax, _flaecheBildVorher, _netzMax, _bodenMax;
    private readonly Stopwatch _profilUhr = new();
    private int _profilBilder;

    /// <summary>Rechnet die Zeit seit dem letzten Aufruf dem Abschnitt <paramref name="abschnitt"/> zu (0 = Rest, nicht gezählt); ohne Option nichts.</summary>
    private void Profil(int abschnitt)
    {
        if (!ProfilMessen && !Ladezeit.An) return;
        if (Ladezeit.An && _profilUhr.IsRunning) Ladezeit.Summe("Passanten: " + ProfilNamen[abschnitt], _profilUhr.Elapsed.Ticks / 10); // --ladezeit=dauer: Abschnitte je langem Bild
        if (abschnitt > 0) { _profilMs[abschnitt] += _profilUhr.Elapsed.TotalMilliseconds; _profilBild[abschnitt] += _profilUhr.Elapsed.TotalMilliseconds; }
        _profilUhr.Restart();
    }

    private void ProfilMelden()
    {
        var bilder = Math.Max(_profilBilder, 1);
        GD.Print("[passantenprofil] ms je Bild: " + string.Join(", ", Enumerable.Range(1, 8).Select(i => $"{ProfilNamen[i]} {_profilMs[i] / bilder:0.00} (höchstens {_profilMax[i]:0.0})")) +
                 $", Wagen: Streifen {_streifenTicks * 1000.0 / Stopwatch.Frequency / bilder:0.000}, Ausweichen {_ausweichTicks * 1000.0 / Stopwatch.Frequency / bilder:0.000}" +
                 $", Wege über die Fläche höchstens {_flaecheBildMax:0.0} ms in einem Bild (einzeln {_flaecheEinzelMax:0.0}), ein Weg im Gassennetz höchstens {_netzMax:0.0} ms, eine Mittellinie mit Bodenmetern höchstens {_bodenMax:0.0} ms" +
                 $", Marktflächen-Rechnung ms (Netz gesamt {_maerkte.Sum(m => m.Flaeche?.NetzMs ?? 0):0}, Sicht {_maerkte.Sum(m => m.Flaeche?.SichtMs ?? 0):0}, Sperren {_maerkte.Sum(m => m.Flaeche?.SperrMs ?? 0):0}, Raster {_maerkte.Sum(m => m.Flaeche?.RasterMs ?? 0):0}), Marktwege über das Netz {_maerkte.Sum(m => m.Flaeche?.Netzwege ?? 0)}, Rückfall aufs Raster {_maerkte.Sum(m => m.Flaeche?.NetzRueckfaelle ?? 0)} ({string.Join(", ", _maerkte.Where(m => m.Flaeche is not null).SelectMany(m => m.Flaeche!.NetzGruende).GroupBy(g => g.Key).Select(g => $"{g.Key} {g.Sum(x => x.Value)}"))})" +
                 $", Deckel: im Bild gezeigt {_deckelImBild} (Deckel {Passantendeckel.Deckel}, Skelett höchstens {Passantendeckel.SkelettMax}), Schwelle {_deckelSchwelle} von 1000, Zoomanteil {Passantendeckel.ZoomProzent(_kamera.Size)} %, Regler {Fenster.PassantenMenge} %" +
                 $", Figuren {_passanten.Count}, laufend {_passanten.Values.Count(q => q.Stand is null && q.Knoten.Visible)}, sichtbar {_passanten.Values.Count(q => q.Knoten.Visible)}");
        Array.Clear(_profilMs);
        Array.Clear(_profilMax);
        (_streifenTicks, _ausweichTicks) = (0, 0);
        (_flaecheBildMax, _netzMax, _bodenMax, _flaecheEinzelMax) = (0, 0, 0, 0);
        _profilBilder = 0;
    }

    /// <summary>
    /// Startoption <c>--passantenspur=alt</c>: die frühere Linie in fünf Spuren statt der Spuren aus <see cref="Passantenspur"/>; <c>=v1</c>: die Spuren
    /// wie vor Schicht 4 (feste 2-m-Gasse, kein Ausweichen, alle gehen pünktlich los, Anschluss über den nächsten Knoten) – beides zum Vergleichen.
    /// </summary>
    private static readonly bool SpurAlt = Wasserarten.Startoption("passantenspur") is "alt";
    private static readonly bool SpurV1 = SpurAlt || Wasserarten.Startoption("passantenspur") is "v1";

    /// <summary>
    /// Die Figur steht an ihrem Ort: nur draußen sichtbar. Steht sie schon da, bleibt alles, wie es ist – jede gesetzte Position
    /// kostet Godot Arbeit, auch wenn sie sich nicht ändert. Ausnahme: Wer auf dem Markt schlendert, geht jedes Bild ein Stück weiter.
    /// </summary>
    private void AmOrtStellen(Passant p, Einwohner e, Aufenthalt ort, Weg? weg, double minuteGenau, bool losgegangen)
    {
        var stand = (ort, weg);
        if (ort.Ort == Stadtort.Markt)
        {
            // vor dem Losgehen an der alten Stelle, sonst an der eigenen (nach dem Laden ohne Weg erst jetzt belegt)
            var stelle = losgegangen ? p.Marktstelle : p.AlteMarktstelle;
            var warSichtbar = p.Knoten.Visible;
            // Markt v3: eine Stelle nur belegen, wer noch nicht zu sehen war (nach dem Laden); wer schon am Platz steht (Markt war voll), geht nach seiner
            // Pause zu einer frei gewordenen Stelle hin, statt dorthin zu springen
            if (stelle < 0 && losgegangen && (MarktV2 || !warSichtbar)) stelle = p.Marktstelle = MarktstelleBelegen(e.Nummer, weg?.Ankunft ?? 0, MarktFuer(e), e.Volk);
            var angekommen = p.Stand != stand;
            // Markt v3: nach der Pause zum nächsten Ziel (vor dem Losgehen des Kerns nicht – dann steht sie, bis sie den Markt verlässt)
            if (!MarktV2 && losgegangen && Bummeln(p, e, stelle, angekommen, minuteGenau)) return;
            // Jedes Bild nur, wer schlendert (v2), sich noch zu seiner Stelle dreht oder (v3, im Bild) redet, sich umschaut oder schöpft
            if (!angekommen && !AufDemRundgang(stelle) && !p.Drehen
                && (MarktV2 || stelle < 0 || _marktstellen[stelle].Art is not (Marktbummel.Art.Gruppe or Marktbummel.Art.Schauen or Marktbummel.Art.Brunnen or Marktbummel.Art.Rand) || !ImBild(p.Knoten.Position))) return;
            if (p.Stand is null) p.Beiseite.Zuruecksetzen();
            p.Stand = stand;
            _imDom.Remove(e.Nummer);
            p.Knoten.Visible = true;
            // v3: Wer im Bild ankommt, dreht sich weich zu seiner Stelle (nur wer vorher nicht zu sehen war, steht gleich richtig)
            if (angekommen) p.Drehen = !MarktV2 && warSichtbar;
            AmMarktStellen(p, e, ort, stelle, minuteGenau, angekommen);
            return;
        }
        if (p.Stand == stand) return;
        if (p.Stand is null) p.Beiseite.Zuruecksetzen(); // ein neuer Weg meldet Stehende erneut: Wer beiseite steht, bleibt dort
        p.Stand = stand;
        if (ort.Ort == Stadtort.Kirche && ort.Betrieb is null) _imDom.Add(e.Nummer);
        else _imDom.Remove(e.Nummer);
        var punkt = Draussen(ort) ? Verweilpunkt(ort, e) : (Vector3?)null;
        p.Knoten.Visible = punkt is not null;
        if (punkt is not { } q || p.Figur is not { } figur) return;
        p.Knoten.Position = q;
        p.StandOrt = q;
        // Im Umland bei der Arbeit: auf dem Feld hacken, im Wald Holz aufheben, auf der Weide hüten – in irgendeine Richtung (nur an einer Stelle,
        // die die Karte hat: Eine Karte ohne Weide oder Feld, etwa eine neue aus der Kartenwerkstatt, schickt die Leute trotzdem dorthin)
        var arbeit = ort.Ort == Stadtort.Umland && ort.Stelle is { } s && _umlandstellen.ContainsKey(s)
            ? StellenArt(s) switch { "Feld" => "Hacken", "Wald" => "Buecken", "Weide" => "Hueten", _ => null } : null;
        if (arbeit is not null)
            p.Knoten.Rotation = new Vector3(0, UmlandPlatz(ort.Stelle!, Streuung(e.Nummer, Verweilzeit(ort, e))).Blick, 0);
        BewegungSetzen(figur, arbeit ?? "Stehen");
    }

    /// <summary>An die Stelle auf dem Markt (oder, wenn der Markt voll ist, irgendwo zwischen die Stände) – mit Blick und Bewegung der Stelle.</summary>
    private void AmMarktStellen(Passant p, Einwohner e, Aufenthalt markt, int stelle, double minuteGenau, bool angekommen = true) // angekommen: erstes Bild an der Stelle
    {
        if (p.Figur is not { } figur) return;
        if (stelle < 0)
        {
            StandStellen(p, MarktAbstandHalten(p, Verweilpunkt(markt, e)));
            if (p.Beiseite.Versatz == p.Beiseite.Ziel) BewegungSetzen(figur, "Stehen");
            return;
        }
        var s = _marktstellen[stelle];
        var (ort, blick) = MarktstelleLage(stelle, minuteGenau);
        // Auf der Bank: die Hüfte auf Sitzhöhe – kleine Völker sitzen höher und lassen die Beine baumeln
        if (s.Bewegung == "Sitzen") ort.Y = Mathf.Max(s.Platz?.HoeheBei(ort.X, ort.Z) ?? _marktY, s.Ort.Y - (figur.Kniehoehe - 0.02f));
        else if (!MarktV2 && s.Stufe <= 0) ort = AufFuss(ort); // v3: stehend auf dem Boden wie beim Gehen (kein Höhensprung bei Ankunft und Abgang)
        StandStellen(p, s.Bewegung == "Sitzen" || s.Stufe > 0 ? ort : MarktAbstandHalten(p, ort, stelle));
        if (p.Beiseite.Versatz != p.Beiseite.Ziel) return; // sie tritt gerade beiseite oder zurück: Blick und Bewegung gehören dem Schritt
        if (!MarktV2 && s.Art is Marktbummel.Art.Gruppe or Marktbummel.Art.Schauen or Marktbummel.Art.Brunnen or Marktbummel.Art.Rand)
        {
            MarktStehen(p, figur, s, blick, minuteGenau); // reden nur zu zweit, sonst umschauen; am Brunnen schöpfen (Stadtansicht.Marktbummel.cs)
            return;
        }
        p.Knoten.Rotation = new Vector3(0, p.Drehen ? WeichDrehen(p, blick) : blick, 0);
        var takt = s.Rundgang >= 0 ? SchlenderTempo * (float)_simulation!.Takt.Tempo / (GehenTempo * figur.Beinfaktor) : 1;
        BewegungSetzen(figur, s.Bewegung, takt);
    }

    /// <summary>Am Platz stehen, oder so weit daneben, wie sie gerade vor einem Wagen steht (<see cref="StehenVorWagen"/>).</summary>
    private void StandStellen(Passant p, Vector3 platz)
    {
        p.StandOrt = platz;
        var v = p.Beiseite.Versatz;
        p.Knoten.Position = v == default ? platz : AufFuss(platz + new Vector3(v.X, 0, v.Y));
    }

    /// <summary>
    /// So viele Meter schafft ein Mensch mit einer Schleife je Sekunde (Blender-Tempo): Gehen 1,4, Eilen 2,6, gebeugt 0,65, mit Last 0,95.
    /// Kleinere Völker nach Beinlänge weniger (<see cref="Figur.Beinfaktor"/>).
    /// </summary>
    private const float GehenTempo = 1.4f, EilenTempo = 2.6f, GebeugtTempo = 0.65f, TragenTempo = 0.95f;

    /// <summary>Ab so viel Meter je Sekunde (mal Beinfaktor) eilt eine Figur statt zu gehen.</summary>
    private const float EilenAb = 2.0f;

    /// <summary>Kommt ein Karren näher als so viel Meter, weicht eine Figur an den Rand aus.</summary>
    private const float PassantenAusweichAbstand = 4.5f;

    /// <summary>
    /// Unterwegs: die Figur läuft im Gassennetz. Die Bewegung folgt dem Tempo, und ihr Takt passt dazu, damit die Füße nicht rutschen:
    /// Bettler und Alte gebeugt, wer schnell ist, eilt, wer eine Kiepe oder ein Bündel trägt, geht mit Last, die übrigen gehen.
    /// Wo sie auf dem Weg ist, sagt der Plan (<see cref="LaufPlanen"/>) minus dem Rückstand vom Ausweichen (Schicht 4).
    /// </summary>
    private void Laufen(Passant p, int nummer, double minuteGenau, double ticksJeSekunde)
    {
        // Steht sie noch beiseite, geht sie von dort los statt zu springen (ein Bummel beginnt schon dort)
        if (p.Stand is not null && p.Beiseite.Verschoben)
        {
            if (!p.ImBummel) p.VersatzStart = new Vector3(p.Beiseite.Versatz.X, 0, p.Beiseite.Versatz.Y);
            p.Beiseite.Zuruecksetzen();
        }
        p.VorWagenVerborgen = false; // sonst zählte sie im nächsten Haus noch als Stehende
        p.Stand = null;
        _imDom.Remove(nummer);
        if (p.Pfad.Length == 0) { p.Knoten.Visible = false; return; }
        // Große Stadt, weit vom Bild: nur ein Punkt entlang der groben Linie – keine Mittellinie, keine Spur, keine genaue Wegfindung (Schritt 1 der Passantenoptimierung)
        if (!SpurAlt && !SpurV1 && _passanten.Count > VieleFiguren && !NaheBild(p)) { LaufenGrob(p, minuteGenau); return; }
        var mitte = SpurAlt ? null : MitteVon(p);
        var strecke = StreckeJetzt(p, minuteGenau); // Meter Mittellinie
        var laenge = mitte?.Laenge ?? p.Laenge;
        p.Wegstelle = strecke;
        p.AmRand = Mathf.Min(strecke, laenge - strecke);
        var anteil = laenge > 0 ? strecke / laenge : 1;
        var hier = Gassennetz.PunktAuf(p.Pfad, anteil, p.Laenge);
        var fenster = 0.5f / Mathf.Max(laenge, 1); // ein halber Meter vor und zurück: Ecken werden über etwa einen Meter gerundet
        var weiter = Gassennetz.PunktAuf(p.Pfad, Mathf.Min(1, anteil + fenster), p.Laenge);
        var richtung = weiter - hier;
        // Meter je echter Sekunde (mit Spieltempo) auf dem Boden, wie geplant, und wirklich (gebremst)
        var tempo = (float)((SpurV1 ? laenge : mitte!.Bodenlaenge) * p.Hangtempo * ticksJeSekunde / Math.Max(p.LaufEnde - p.LaufStart, 1e-6));
        var wirklich = tempo * p.Bremse;
        var bodenfaktor = 1f; // Weg auf dem Boden je Meter Mittellinie: seitlich versetzt geht die Figur etwas weiter, ihre Schritte laufen entsprechend schneller
        if (richtung.LengthSquared() > 1e-6f)
        {
            richtung = richtung.Normalized();
            var drehung = Mathf.Atan2(richtung.X, richtung.Z);
            // Rechtsverkehr: auf der rechten Gassenhälfte gehen, auf der eigenen Spur der Person mit sanftem Schwanken, am Anfang und Ende weich
            // (Passantenspur.cs); vor einem Wagen weichen sie zur freien Seite aus (Karrenausweichen.cs, unten)
            var karrenVorher = p.Ausweichen;
            if (SpurAlt)
            {
                var naht = false;
                foreach (var karrenAnsicht in _karren.Values)
                {
                    if (!karrenAnsicht.Wurzel.Visible) continue; // ausgeblendet am Hof oder Halt
                    var d = karrenAnsicht.Wurzel.Position - hier;
                    if (d.X * d.X + d.Z * d.Z < PassantenAusweichAbstand * PassantenAusweichAbstand) { naht = true; break; }
                }
                p.Ausweichen = Mathf.Lerp(p.Ausweichen, naht ? 1.0f : 0f, naht ? 0.12f : 0.04f);
            }
            Vector3 rechts, versatz;
            var vorwaerts = richtung;
            if (SpurAlt) // zum Vergleichen: die frühere gerade Linie in fünf Spuren
            {
                rechts = new Vector3(-richtung.Z, 0, richtung.X);
                versatz = rechts * (0.55f + Mathf.Abs(p.Versatz) * 0.5f) + rechts * p.Ausweichen;
            }
            else
            {
                // Wohin die Figur wirklich geht (auch an Ecken und im Übergang), brauchen nur die, die man sieht
                var gang = Passantenspur.Gehen(mitte!, p.Nummer, laenge, strecke, (p.VersatzStart.X, p.VersatzStart.Z), ImBild(hier));
                hier = new Vector3(gang.Ort.X - gang.Versatz.X, hier.Y, gang.Ort.Z - gang.Versatz.Z); // die gerundete Mittellinie
                (rechts, versatz) = (new Vector3(gang.Rechts.X, 0, gang.Rechts.Z), new Vector3(gang.Versatz.X, 0, gang.Versatz.Z));
                var (fx, fz) = gang.Bewegung;
                var laengeBewegung = Mathf.Sqrt(fx * fx + fz * fz);
                // Die Richtung, in die sie auf dem Boden geht; ihr Tempo ist schon das auf dem Boden (Bodenmeter), der Takt braucht keinen Ausgleich.
                // Fast keine Bewegung auf diesem Stück Mittellinie (innen an einer Ecke): dann gilt die Richtung des Weges
                if (laengeBewegung >= (SpurV1 ? 0.3f : 0.02f)) vorwaerts = new Vector3(fx, 0, fz) / laengeBewegung;
                if (SpurV1 && laengeBewegung >= 0.3f) bodenfaktor = Mathf.Min(laengeBewegung, 2f); // bis Schicht 3: Tempo nach der Mittellinie, der Takt glich aus
                // Der Raum für Karrenausweichen und Schicht 4: die Mitte der Figur bleibt mindestens den Wandabstand vom Rand des Weges (Breite aus der
                // Karte); an Anfang und Ende des Weges (Tür, Platz) schrumpft er auf null, dort geht sie genau auf ihren Punkt
                var spurQuer = versatz.Dot(rechts);
                var spielraum = Mathf.Max(gang.Halb - Passantenspur.Wandabstand, 0);
                var (links, rechtsRaum) = Passantenspur.Platz(strecke, laenge, spurQuer, -spielraum, spielraum, unterwegs: p.VersatzStart != Vector3.Zero);
                // Auf dem Pflaster eines Marktplatzes (v3, Stadtansicht.Marktbummel.cs): Die ganze seitliche Lage – Spur, Schwanken, Ausweichen – bleibt so weit von
                // Ständen, Brunnen, Bänken und Kreuz, dass der Körper frei ist (die Grenzen gemessen von der Mittellinie aus, sie ändern sich höchstens 1,5 m je
                // Sekunde, damit niemand seitlich springt). Die Enden schrumpfen dort nur auf den letzten 0,6 m (um die Stelle herum ist Raum).
                if (!MarktV2)
                {
                    // auch 1 und 2 m voraus (auf der Mittellinie): Rückt ein Stand näher, rückt sie rechtzeitig ein, ohne zu springen
                    var flaeche = FlaechenRaum(p.Radius, hier, rechts);
                    foreach (var voraus in new[] { 1f, 2f })
                    {
                        if (strecke + voraus > laenge) break;
                        var (vx, vz) = mitte!.Bei(strecke + voraus);
                        if (FlaechenRaum(p.Radius, new Vector3(vx, hier.Y, vz), rechts) is not { } spaeter) continue;
                        flaeche = flaeche is { } jetzt ? (Mathf.Max(jetzt.Links, spaeter.Links), Mathf.Min(jetzt.Rechts, spaeter.Rechts), jetzt.Auf) : (spaeter.Links, spaeter.Rechts, false);
                    }
                    var (erlaubtL, erlaubtR) = flaeche is { } fl ? (fl.Links, fl.Rechts) : (-3f, 3f);
                    // gerade an einem Ort losgegangen (Spur noch null): gleich die wahre Grenze, sonst höchstens 1,5 m je Sekunde
                    var schritt = p.GrenzeLinks <= -3f && p.GrenzeRechts >= 3f && strecke < 0.5f ? 10f : 1.5f * (float)_bildSekunden;
                    (p.GrenzeLinks, p.GrenzeRechts) = (Mathf.Clamp(erlaubtL, p.GrenzeLinks - schritt, p.GrenzeLinks + schritt), Mathf.Clamp(erlaubtR, p.GrenzeRechts - schritt, p.GrenzeRechts + schritt));
                    if (p.GrenzeLinks < -2.9f && p.GrenzeRechts > 2.9f) { } // nicht auf dem Platz: die Wegbreite gilt
                    else
                    {
                        var begrenzt = Mathf.Clamp(spurQuer, Mathf.Min(p.GrenzeLinks, 0), Mathf.Max(p.GrenzeRechts, 0));
                        versatz += rechts * (begrenzt - spurQuer);
                        spurQuer = begrenzt;
                        if (flaeche is { Auf: true }) (links, rechtsRaum) = Passantenspur.Platz(strecke, laenge, spurQuer, p.GrenzeLinks, p.GrenzeRechts, pflaster: true, unterwegs: p.VersatzStart != Vector3.Zero);
                        else (links, rechtsRaum) = (Mathf.Max(links, Mathf.Min(0, p.GrenzeLinks - spurQuer)), Mathf.Min(rechtsRaum, Mathf.Max(0, p.GrenzeRechts - spurQuer)));
                    }
                }
                // Wagen: früh zur freien Seite, dort bleiben, bis er vorbei ist (Karrenausweichen.cs)
                var uhr = ProfilMessen ? Stopwatch.GetTimestamp() : 0;
                var wagen = WagenAusweichen(p, mitte!, strecke, laenge, hier, rechts, spurQuer, spurQuer + links, spurQuer + rechtsRaum, tempo); // ihr geplantes Tempo: Wer wartet, sähe sonst weiter voraus als beim Anfahren und ruckte
                if (ProfilMessen) _ausweichTicks += Stopwatch.GetTimestamp() - uhr;
                // Wer wartet, tritt erst ab 10 cm Restweg zur Seite, dann in einem Zug bis zum Ziel (Karrenausweichen.TrittRest)
                var wartet = p.Bremse < 0.2f && wagen.Aktiv;
                var rest = Karrenausweichen.TrittRest(wagen.Ziel - spurQuer, p.Ausweichen, p.Seitlich, links, rechtsRaum);
                p.TrittLaeuft = wartet && Karrenausweichen.TrittWeiter(p.TrittLaeuft, rest);
                // Wer eben erst erscheint (Weg fertig gesucht, Kamerasprung, Rand des Bildes), steht gleich auf der freien Seite
                p.Ausweichen = wagen.Aktiv && !p.ImBildMerk ? wagen.Ziel - spurQuer - p.Seitlich
                    : wartet && !p.TrittLaeuft ? p.Ausweichen
                    : Karrenausweichen.Schritt(p.Ausweichen, wagen.Ziel - spurQuer, wagen, Karrenausweichen.Seittempo(wagen, wirklich, tempo), p.Ausweichwinkel, (float)_bildSekunden);
                (p.KarrenSeite, p.KarrenAktiv) = (wagen.Seite, wagen.Aktiv || !float.IsInfinity(wagen.Halt));
                p.KarrenBremse = KarrenBremsen(p, wagen, tempo, hier);
                var karren = Mathf.Clamp(p.Ausweichen, links, rechtsRaum);
                // Vor anderen Figuren weicht sie nur in der Lücke aus, die der Wagen lässt (Schicht 4)
                (p.RaumLinks, p.RaumRechts) = (links - karren, rechtsRaum - karren);
                if (wagen.Aktiv) (p.RaumLinks, p.RaumRechts) = (Mathf.Max(p.RaumLinks, wagen.Links - spurQuer - karren), Mathf.Min(p.RaumRechts, wagen.Rechts - spurQuer - karren));
                var querJetzt = Mathf.Clamp(karren + p.Seitlich, links, rechtsRaum);
                // An Anfang und Ende des Weges gilt der Raum genau, sonst rückt sie höchstens so schnell zur Seite, auch wenn er am Rand des Marktpflasters umschaltet
                if (p.ImBildMerk && p.Knoten.Visible && strecke > 1.6f && laenge - strecke > 1.6f) querJetzt = Passantenspur.Gleiten(querJetzt, p.QuerZuletzt, tempo, (float)_bildSekunden);
                p.TrittRate = _bildSekunden > 0 && p.Knoten.Visible ? (querJetzt - p.QuerZuletzt) / (float)_bildSekunden : 0f;
                p.QuerZuletzt = querJetzt;
                versatz += rechts * querJetzt;
                // beim Ausweichen dreht sie sich ein wenig zur Seite, wohin sie tritt; der Weg am Boden zählt ganz (Takt der Schritte),
                // die Drehung aber nur bis Passantenspur.AusweichwinkelMax – sonst gleitet der Standfuß beim Drehen (G-4, 20.12.2026)
                var ausweichwinkel = 0f;
                var seitRate = p.SeitRate + (_bildSekunden > 0 ? (p.Ausweichen - karrenVorher) / (float)_bildSekunden : 0f); // Schicht 4 und Karren
                if (wirklich > 0.05f && Mathf.Abs(seitRate) > 0.01f)
                {
                    var schraeg = vorwaerts * wirklich + rechts * seitRate;
                    bodenfaktor *= schraeg.Length() / wirklich;
                    ausweichwinkel = Passantenspur.Ausweichwinkel(wirklich, seitRate);
                }
                // sichtbar: der Ausweichwinkel ändert sich höchstens mit Passantenspur.DrehRate (der Fuß bleibt stehen); Wegkurven bleiben wie sie sind
                p.Ausweichwinkel = p.Knoten.Visible && p.Figur is { } fg && (!fg.Neu || fg.NurStufe) ? // nur Stufenwechsel: weiter geglättet (sonst Drehsprung, Prüfung 21.12.2026)
                    Passantenspur.Drehen(p.Ausweichwinkel, ausweichwinkel, (float)_bildSekunden * (p.KarrenAktiv ? Mathf.Max(1f, wirklich / 1.3f) : 1f)) : // vor einem Wagen dreht sie mit dem Spieltempo schneller
                    ausweichwinkel;
                // Wer steht und zur Seite tritt, dreht sich dorthin und geht (unten), statt zu gleiten; danach dreht sie sich zurück. Schieben andere sie weit genug, ebenso
                var rueckt = Mathf.Min(Mathf.Abs(p.SeitRate), Mathf.Abs(p.TrittRate)) > 0.2f * Karrenausweichen.Seittempo(wagen, wirklich, tempo);
                p.Schub = Karrenausweichen.SchubSchritte(p.Schub, ref p.SchubVon, querJetzt, rueckt, !wartet || p.TrittLaeuft);
                var tritt = p.TrittLaeuft && Mathf.Abs(p.TrittRate) > 0.05f || p.Schub; // heben sich ihr Schritt und der Schub anderer auf, steht sie
                p.TrittWinkel = Mathf.Lerp(p.TrittWinkel, tritt ? Mathf.Sign(p.TrittLaeuft ? rest : p.TrittRate) * Mathf.Pi / 2 : 0f, Mathf.Min(1f, 8f * (float)_bildSekunden));
                (p.Tritt, p.TrittNoch) = (tritt || p.TrittNoch, tritt); // ein Bild Nachlauf, damit sie nicht zwischen Stehen und Gehen flackert
                if (vorwaerts.LengthSquared() > 1e-6f) drehung = Mathf.Atan2(vorwaerts.X, vorwaerts.Z) - p.Ausweichwinkel - p.TrittWinkel;
            }
            // v3: beim Losgehen von einer Stelle auf dem Markt dreht sie sich in die Gehrichtung, statt herumzuspringen
            if (p.ImBummel && strecke < 1.2f && p.Knoten.Visible) drehung = Mathf.LerpAngle(p.Knoten.Rotation.Y, drehung, (float)Math.Min(1, _bildSekunden * 6));
            p.Knoten.Rotation = new Vector3(0, drehung, 0);
            // Wandabstand (14.11.2026): die seitliche Lage rückt zur Mittellinie zusammen, wenn der Körper sonst näher als 0,1 m an eine Wand käme
            if (KollisionsFix && _begehbar is { } begehbar && versatz.LengthSquared() > 1e-6f)
            {
                var t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                var wandAnteil = begehbar.Anteil(hier.X, hier.Z, hier.X + versatz.X, hier.Z + versatz.Z);
                if (wandAnteil < 1) { versatz *= wandAnteil; _begehbarGekuerzt++; }
                _begehbarTicks += System.Diagnostics.Stopwatch.GetTimestamp() - t0; _begehbarAufrufe++;
            }
            p.VersatzJetzt = versatz;
            p.RechtsJetzt = rechts;
            p.Geschwindigkeit = vorwaerts * wirklich;
            hier += p.VersatzJetzt;
        }
        else (p.VersatzJetzt, p.Geschwindigkeit) = (Vector3.Zero, Vector3.Zero);
        hier = MarktAbstandHalten(p, hier); // nie in Stände, Bänke, Brunnen (Stadtansicht.Marktabstand.cs)
        p.KlappbrueckeHalt = KlappbrueckePassantHalt(p, ref hier);   // Schranke zu: Figur wartet nur zum Anschauen (Stadtansicht.Klappbruecke.cs)
        p.Knoten.Position = AufTritt(p, AufFuss(hier)); // auf Gelände auf dem Boden (Stadtansicht.Gelaende.cs)
        var war = p.Knoten.Visible;
        p.Knoten.Visible = true;
        // An der Tür (Schicht 4): Wer drinnen losgeht und dort warten muss, weil gerade jemand aus derselben Tür tritt, bleibt so lange drinnen; wer an
        // der eigenen Tür ankommt und dort aufgehalten wird, ist schon drin – so drängt sich niemand im Türrahmen
        p.WartetDrinnen = false;
        if (!SpurV1 && !p.ImBummel && p.FuerWeg is { } weg && p.Bremse < 0.3f)
        {
            if (strecke < 0.3f && p.VersatzStart == Vector3.Zero && !Draussen(weg.Von)) (p.Knoten.Visible, p.WartetDrinnen) = (false, true);
            else if (strecke > laenge - 0.5f && !Draussen(weg.Nach)) (p.Rueckstand, p.LaufEnde) = (0, Math.Min(p.LaufEnde, minuteGenau));
        }
        // Passt auch dort keine freie Seite, erscheint sie erst, wenn der Wagen vorbei ist; auch nicht dicht vor ihm und nicht, wo er gleich hinschwenkt
        if (!p.ImBildMerk && p.Knoten.Visible && (p.KarrenPlan is { Verborgen: true } || Karrenausweichen.ImWagen(_wagenNah, hier.X, hier.Z, p.Radius, war ? 0 : 5))) p.Knoten.Visible = false;
        if (p.Figur is not { } figur) return;
        var bein = figur.Beinfaktor;
        var (bewegung, grund) = p.Gebeugt ? ("Gebeugt", GebeugtTempo)
                              : tempo > EilenAb * bein ? ("Eilen", EilenTempo)
                              : p.Traegt ? ("Tragen", TragenTempo)
                              : ("Gehen", GehenTempo);
        // Fast angehalten (hinter jemandem, der nicht Platz macht): stehen statt auf der Stelle zu treten
        if ((p.Bremse < 0.2f && !SpurV1) || p.KlappbrueckeHalt)
        {
            // vor einem Wagen zur Seite: mit Schritten
            if (p.Tritt && !p.KlappbrueckeHalt)
            {
                var (gang, takt) = p.Gebeugt ? ("Gebeugt", GebeugtTempo) : p.Traegt ? ("Tragen", TragenTempo) : ("Gehen", GehenTempo);
                BewegungSetzen(figur, gang, Mathf.Max(Mathf.Abs(p.TrittRate), 0.3f) / (takt * bein));
            }
            else BewegungSetzen(figur, "Stehen");
        }
        else BewegungSetzen(figur, bewegung, wirklich * bodenfaktor / (grund * bein));
    }

    /// <summary>
    /// Wie weit (Meter Mittellinie) die Figur auf ihrem Weg ist: nach dem Plan auf dem Boden (gleichmäßig, auch um Ecken), weniger dem Rückstand vom
    /// Ausweichen, umgerechnet über ihre Bodenmeter (<see cref="Passantenspur.StreckeZuBoden"/>). Mit <c>--passantenspur=alt</c> die Meter des Pfades.
    /// </summary>
    private float StreckeJetzt(Passant p, double minuteGenau)
    {
        var anteil = p.Weganteil(minuteGenau);
        if (SpurAlt) return Mathf.Clamp(anteil * p.Laenge - p.Rueckstand, 0, p.Laenge);
        // In großen Städten (Bürgerdichte) geht, wer weit außerhalb des Bildes ist und noch keine fertige Tabelle hat, nach den Metern des Pfades
        if (_passanten.Count > VieleFiguren && p.Mitte is not { Fertig: true } && !NaheBild(p)) return Mathf.Clamp(anteil * p.Laenge - p.Rueckstand, 0, p.Laenge);
        var mitte = MitteVon(p);
        if (SpurV1) return Mathf.Clamp(anteil * mitte.Laenge, 0, mitte.Laenge);
        var boden = Mathf.Clamp(anteil * mitte.Bodenlaenge - p.Rueckstand, 0, mitte.Bodenlaenge);
        return Passantenspur.StreckeZuBoden(mitte.Boden, mitte.Laenge, boden, mitte.BodenSchritt);
    }

    /// <summary>Die Mittellinie des Pfades samt Bodenmetern, fertig gerechnet (neu, sobald der Pfad wechselt; eine angefangene Tabelle wird hier zu Ende gerechnet).</summary>
    private PfadMitte MitteVon(Passant p)
    {
        var mitte = MitteAnlegen(p);
        BodenFuellen(mitte, int.MaxValue);
        return mitte;
    }

    /// <summary>
    /// Die Mittellinie anlegen, die Tabelle der Bodenmeter aber noch nicht füllen (das geschieht über die Bilder verteilt, <see cref="BodenmeterFuellen"/>,
    /// oder spätestens beim ersten Schritt): Eine Tabelle für einen Weg von 400 m kostete sonst zur vollen Stunde ein ganzes Bild.
    /// </summary>
    private PfadMitte MitteAnlegen(Passant p)
    {
        if (p.Mitte is { } mitte && ReferenceEquals(mitte.Pfad, p.Pfad)) return mitte;
        mitte = PfadMitteBauen(p.Pfad);
        if (!SpurV1)
        {
            mitte.BodenSchritt = Passantenspur.BodenschrittFuer(mitte.Laenge); // lange Wege gröber
            mitte.Boden = new float[Passantenspur.BodenmeterAnzahl(mitte.Laenge, mitte.BodenSchritt) + 1];
            (mitte.Start, mitte.Nummer, mitte.BodenBis) = ((p.VersatzStart.X, p.VersatzStart.Z), p.Nummer, 0);
            _bodenOffen.Add(p);
        }
        return p.Mitte = mitte;
    }

    /// <summary>Ist die Figur, ihr Start oder ihr Ziel nahe am Bild (40 m Rand)? Sonst darf sie in großen Städten vereinfacht laufen. Einmal je Bild und Figur gerechnet.</summary>
    private bool NaheBild(Passant p)
    {
        if (p.NaheStempo != _figurenBild || !ReferenceEquals(p.NaheFuer, p.Pfad)) NaheRechnen(p);
        return p.NaheWert;
    }

    /// <summary>Wie <see cref="NaheBild"/> mit 90 m Rand: Vorlauf, in dem die Mittellinie und die Bodenmeter fertig werden, ehe die Figur nah ist.</summary>
    private bool VorBild(Passant p)
    {
        if (p.NaheStempo != _figurenBild || !ReferenceEquals(p.NaheFuer, p.Pfad)) NaheRechnen(p);
        return p.VorWert;
    }

    private void NaheRechnen(Passant p)
    {
        (p.NaheStempo, p.NaheFuer) = (_figurenBild, p.Pfad);
        var lage = p.Knoten.Position;
        // erst der billige Fall: im Bild mit 90 m Rand? sonst weder nah noch Vorlauf (Start und Ziel müssen dann auch außerhalb sein)
        var vor = ImBild(lage, 90f) || p.Pfad.Length > 0 && (ImBild(p.Pfad[0], 90f) || ImBild(p.Pfad[^1], 90f));
        p.VorWert = vor;
        p.NaheWert = vor && (ImBild(lage, 40f) || p.Pfad.Length > 0 && (ImBild(p.Pfad[0], 40f) || ImBild(p.Pfad[^1], 40f)));
    }

    /// <summary>
    /// Weit vom Bild (große Stadt): Die Figur steht auf der Linie des Pfades, wo ihr Plan sie hat (Meter des Pfades, nicht des Bodens), ohne Spur, Ausweichen und
    /// Pose. Kommt sie dem Bild näher, übernimmt <see cref="Laufen"/> (die Mittellinie ist dann im Vorlauf angelegt); das geschieht 40 m vor dem Bildrand, wo
    /// niemand den Unterschied von ein paar Dezimetern sieht.
    /// </summary>
    private void LaufenGrob(Passant p, double minuteGenau)
    {
        var anteilZeit = p.Weganteil(minuteGenau);
        var strecke = Mathf.Clamp(anteilZeit * p.Laenge - p.Rueckstand, 0, p.Laenge);
        p.AmRand = Mathf.Min(strecke, p.Laenge - strecke);
        var anteil = p.Laenge > 0 ? strecke / p.Laenge : 1;
        var hier = Gassennetz.PunktAuf(p.Pfad, anteil, p.Laenge);
        var weiter = Gassennetz.PunktAuf(p.Pfad, Mathf.Min(1, anteil + 2f / Mathf.Max(p.Laenge, 1)), p.Laenge);
        var richtung = weiter - hier;
        if (richtung.X * richtung.X + richtung.Z * richtung.Z > 1e-6f) p.Knoten.Rotation = new Vector3(0, Mathf.Atan2(richtung.X, richtung.Z), 0);
        (p.VersatzJetzt, p.Geschwindigkeit, p.WartetDrinnen) = (Vector3.Zero, Vector3.Zero, false);
        p.Knoten.Position = AufTritt(p, AufFuss(hier));
        p.Knoten.Visible = true;
        if (p.Figur is { } figur) BewegungSetzen(figur, p.Gebeugt ? "Gebeugt" : p.Traegt ? "Tragen" : "Gehen");
    }

    /// <summary>Rechnet höchstens <paramref name="schritte"/> weitere Einträge der Tabelle; true, wenn sie danach fertig ist.</summary>
    private static bool BodenFuellen(PfadMitte mitte, int schritte)
    {
        if (mitte.Fertig) return true;
        var bis = (int)Math.Min((long)mitte.BodenBis + schritte, mitte.Boden.Length - 1);
        Passantenspur.BodenmeterFuellen(mitte.Boden, mitte.BodenBis + 1, bis, mitte, mitte.Nummer, mitte.Laenge, mitte.Start, mitte.BodenSchritt);
        mitte.BodenBis = bis;
        return mitte.Fertig;
    }

    /// <summary>Figuren, deren Tabelle der Bodenmeter noch nicht fertig ist.</summary>
    private readonly List<Passant> _bodenOffen = new();

    /// <summary>So viele Einträge (ein Aufruf von Gehen je Eintrag) rechnet ein Stück der verteilten Tabelle.</summary>
    private const int BodenStueck = 150;

    /// <summary>
    /// Jedes Bild: Tabellen der Bodenmeter stückweise weiterrechnen, solange in diesem Bild Zeit für Wegsuchen ist (<see cref="WegsucheFrei"/>), wer zuerst
    /// losgeht, zuerst.
    /// </summary>
    private void BodenmeterFuellen()
    {
        if (_bodenOffen.Count == 0) return;
        _bodenOffen.RemoveAll(q => q.Mitte is not { } m || m.Fertig || !ReferenceEquals(m.Pfad, q.Pfad));
        if (_bodenOffen.Count > 1) _bodenOffen.Sort((a, b) => a.LaufStart.CompareTo(b.LaufStart));
        var viele = _passanten.Count > VieleFiguren;
        foreach (var q in _bodenOffen)
        {
            if (!WegsucheFrei()) break;
            if (viele && !VorBild(q)) continue; // weit außerhalb des Bildes erst, wenn man hinsieht (Bürgerdichte)
            var uhr = Stopwatch.StartNew();
            BodenFuellen(q.Mitte!, BodenStueck);
            WegsucheZaehlen(uhr.Elapsed.TotalMilliseconds);
        }
    }

    /// <summary>Nur beim Planen, in einem Durchgang über die Pfadstücke. Auch lange Geraden über einen Hügel abtasten.
    /// Die Höhen folgen der Gehfläche einschließlich Brücken. Keine zusätzliche Geländesuche je Bild.</summary>
    private void HangLesen(Passant p)
    {
        p.Hang = null;
        p.Hangtempo = 1;
        if (!BodenBewegt || p.Laenge <= 0 || p.Pfad.Length < 2) return;
        var h = FussHoehe(p.Pfad[0]);
        float von = 0;
        for (int i = 1; i < p.Pfad.Length; i++)
        {
            var a = p.Pfad[i - 1];
            var b = p.Pfad[i];
            var laenge = a.DistanceTo(b);
            int teile = Mathf.CeilToInt(laenge / (float)Hoehenraster.Abstand);
            float start = von;
            for (int k = 1; k <= teile; k++)
            {
                float t = (float)k / teile;
                float bis = start + laenge * t;
                float neu = FussHoehe(a.Lerp(b, t));
                Hangweg.Anfuegen(ref p.Hang, von, bis, neu - h);
                (von, h) = (bis, neu);
            }
        }
    }

    /// <summary>
    /// Plant den Gang einer Figur mit ihrem eigenen, festen Tempo (<see cref="Gehtempo.Planen"/>): pünktlich, wenn die Zeit reicht, sonst früher
    /// los und höchstens 1,3-mal so schnell, und wenn auch das nicht reicht, kommt sie später an, als der Kern sie zählt.
    /// Die Geschwindigkeit gilt in echten Sekunden bei Tempo 1; bei höherem Spieltempo laufen alle entsprechend schneller.
    /// Losgehen gestreut (Nutzer, 1.11.2026): Jede Person geht um ihren festen Versatz (0 bis 45 Spielminuten, <see cref="Passantenspur.Losgehversatz"/>)
    /// später los als der Kern, damit nicht alle zur vollen Stunde zugleich auf die Gasse kommen – auch zur Messe (sonst drängten sich alle um 7 Uhr
    /// an der Domtür).
    /// </summary>
    private void LaufPlanen(Passant p, Weg weg)
    {
        HangLesen(p);
        p.Verzoegerung = SpurV1 ? 0 : Passantenspur.Losgehversatz(p.Nummer);
        (p.LaufStart, p.LaufEnde) = Gehtempo.Planen(p.Gehstrecke, Gehtempo.MeterJeSpielminute(p.Gehtempo, _simulation!.Takt.RundenDauerSekunden), weg.Abmarsch + p.Verzoegerung, weg.Ankunft + p.Verzoegerung);
    }

    /// <summary>
    /// Wie weit (Meter) die Figur auf ihrem alten Weg ist, wenn sie gerade im Bild unterwegs ist und noch nicht ankommt – sonst null. Nur dann muss ein
    /// neuer Weg an sie anschließen (<see cref="Weitergehen"/>).
    /// </summary>
    private float? MitteDesWegesWennImBild(Passant p, double minuteGenau)
    {
        if (p.Stand is not null || !p.Knoten.Visible || p.Pfad.Length == 0 || minuteGenau < p.LaufStart) return null;
        if (minuteGenau >= p.LaufEnde && p.Rueckstand <= 0.01f) return null;
        return StreckeJetzt(p, minuteGenau);
    }

    /// <summary>
    /// Läge die Figur mit dem eben geplanten neuen Weg sichtbar im Bild – an seinem Anfang (dort wartet sie bis zum Losgehen) oder an der Stelle, an
    /// der sie jetzt auf ihm wäre (ist der Abmarsch schon vorbei)? Dann darf der Weg nicht hart beginnen, sie tauchte dort auf.
    /// </summary>
    private bool NeuerWegImBild(Passant p, double minuteGenau)
    {
        if (p.Pfad.Length == 0) return false;
        // auf dem Gelände, wo die Figur gezeichnet würde (die Punkte des Pfads liegen auf Höhe 0 – am Hochufer sonst am Bildrand falsch)
        if (ImBild(AufFuss(p.Pfad[0]))) return true;
        var anteil = p.Weganteil(minuteGenau);
        return ImBild(AufFuss(Gassennetz.PunktAuf(p.Pfad, anteil)));
    }

    private Node3D NeueEbene()
    {
        var ebene = new Node3D { Name = "Passanten" };
        AddChild(ebene);
        return ebene;
    }

    /// <summary>Wo ein Einwohner draußen zu sehen ist. Drinnen (Heim, Schänke, Kirche, Rathaus) nicht.</summary>
    private static bool Draussen(Aufenthalt a) => a.Ort is Stadtort.Markt or Stadtort.Gasse or Stadtort.Tor or Stadtort.Umland or Stadtort.Hafen;

    // ═════════════════════════════════════════════════════════════════════════
    //  Orte und Strecken
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Auf welchen Marktplatz der Einwohner geht: bei mehreren Plätzen (Köln) auf den, der der Tür seines Hauses am nächsten liegt; ohne Haustür
    /// fest nach der Nummer. Null ohne Marktplatz.
    /// </summary>
    private MarktplatzAnsicht? MarktFuer(Einwohner e)
    {
        if (_maerkte.Count <= 1) return _maerkte.FirstOrDefault();
        if (!_haustueren.TryGetValue(e.Haus, out var tuer)) return _maerkte[(int)(Streuung(e.Nummer, 7) % (uint)_maerkte.Count)];
        var heim = _netz.Knoten[tuer];
        return _maerkte.OrderBy(m => m.Mitte.DistanceTo(heim)).First();
    }

    /// <summary>Der Knoten im Gassennetz, an dem ein Aufenthalt beginnt oder endet (Haustür, Hof der Schänke, Domtür …).</summary>
    private int Anlaufknoten(Aufenthalt a, Einwohner e)
    {
        Vector3 punkt = a.Ort switch
        {
            Stadtort.Heim when _haustueren.TryGetValue(a.Haus, out var tuer) => _netz.Knoten[tuer],
            Stadtort.Schaenke or Stadtort.Kirche when a.Betrieb is { } b && HofVon(b) is { } hof => hof,
            Stadtort.Kirche => _domTuer ?? _markt,
            Stadtort.Rathaus => _rathausTuer ?? _markt,
            Stadtort.Tor when _tore.Count > 0 => _tore[0].Ort,
            Stadtort.Umland when a.Stelle is { } s && _umlandstellen.TryGetValue(s, out var u) => Punkt3(u.Punkt),
            Stadtort.Markt => MarktFuer(e)?.Mitte ?? _markt,
            Stadtort.Hafen when HafenLandpunkt() is { } kai => HafenAnschliessen(kai), // Hafenarbeit (Stadtansicht.Hafenarbeit.cs)
            _ => _markt,
        };
        return _netz.KnotenBei(punkt);
    }

    /// <summary>
    /// Ein Weg im Gassennetz von Anlaufknoten zu Anlaufknoten. Ist ein Ende ein Gassen-Aufenthalt, steht die Figur dort mitten auf einem Wegstück
    /// (<see cref="GassenLage"/>): Dann kommen die beiden Enden des Stücks in Frage, und es gilt die Kombination mit dem kürzesten Gesamtweg
    /// (Netzweg plus Reststück entlang der Gasse). So läuft der ganze Weg auf Gassen, und die letzten Meter gehen nur an der Gasse entlang.
    /// Beide Enden auf demselben Stück: gerade am Stück entlang. Wird nur beim Planen gebaut; die Netzwege sind gemerkt.
    /// </summary>
    private List<Vector3> GassenPfad(Weg weg, Einwohner e, Vector3? vonEnde = null, Vector3? nachEnde = null)
    {
        var abmarsch = AbmarschZeit(weg, e);
        if (weg.Von.Ort == Stadtort.Gasse && weg.Nach.Ort == Stadtort.Gasse
            && GassenLage(e, abmarsch) is { } a && GassenLage(e, weg.Ankunft) is { } b
            && (a.Von.IsEqualApprox(b.Von) && a.Bis.IsEqualApprox(b.Bis) || !SpurV1 && _netz.KanteBei(a.Punkt) is { } ka && ka == _netz.KanteBei(b.Punkt)))
            return new List<Vector3> { a.Punkt, b.Punkt }; // dasselbe Stück: das Netz wird nicht gebraucht

        var anfaenge = Anlaeufe(weg.Von, e, abmarsch, vonEnde);
        var enden = Anlaeufe(weg.Nach, e, weg.Ankunft, nachEnde);
        if (!SpurV1) return _netz.PfadZwischen(anfaenge, enden)?.Pfad.ToList() ?? new List<Vector3>(); // alle Kombinationen in einem Durchgang
        List<Vector3>? beste = null;
        var bestes = float.MaxValue;
        foreach (var (von, vorlauf) in anfaenge)
            foreach (var (nach, nachlauf) in enden)
            {
                var weg2 = _netz.Pfad(von, nach);
                if (weg2.Length == 0) continue;
                var gesamt = Gassennetz.Laenge(weg2) + vorlauf + nachlauf;
                if (gesamt >= bestes) continue;
                bestes = gesamt;
                beste = weg2.ToList();
            }
        return beste ?? new List<Vector3>();
    }

    /// <summary>
    /// Die Knoten, über die man einen Aufenthalt erreicht, mit dem Rest bis zum Standpunkt in Metern: sonst einer (Reststück 0), bei einem
    /// Platz in der Gasse die beiden Enden des Wegstücks, auf dem man steht – des Stücks, wie das Netz jetzt ist (<see cref="Gassennetz.KanteBei"/>):
    /// Die gemerkten Gassen sind oft später an einer Einmündung geteilt worden, und über ihr fernes Ende ginge die Figur am Ziel erst vorbei und dann zurück.
    /// </summary>
    private List<(int Knoten, float Reststueck)> Anlaeufe(Aufenthalt a, Einwohner e, long zeitpunkt, Vector3? ende = null)
    {
        // Steht die Figur auf einem anderen Platz als dem ihres Hauses (alte Stelle, Rundgang), beginnt der Netzweg an dem Platz, auf dem sie wirklich steht –
        // sonst entstünde eine Gerade quer durch die Stadt (Kollisionsprobe, 14.11.2026)
        if (KollisionsFix && a.Ort == Stadtort.Markt && ende is { } punkt && NaechsterMarkt(punkt) is { } platz && platz != MarktFuer(e))
            return new() { (_netz.KnotenBei(platz.Mitte), 0f) };
        // Eine Umland-Stelle, die die Karte nicht hat (kein Feld, kein Wald), endet irgendwo auf einer Gasse (Verweilpunkt): Der Netzweg führt dorthin und nicht
        // bis zur Marktmitte mit einer Geraden von dort (Kollisionsprobe 14.11.2026)
        if (KollisionsFix && a.Ort == Stadtort.Umland && ende is { } umland && !(a.Stelle is { } stelle && _umlandstellen.ContainsKey(stelle)))
        {
            if (_netz.KanteBei(umland) is { } ku)
                return new() { (ku.A, umland.DistanceTo(_netz.Knoten[ku.A])), (ku.B, umland.DistanceTo(_netz.Knoten[ku.B])) };
            var nah = NaechsterNetzknoten(umland);
            return new() { (nah, umland.DistanceTo(_netz.Knoten[nah])) };
        }
        if (a.Ort != Stadtort.Gasse || GassenLage(e, zeitpunkt) is not { } lage) return new() { (Anlaufknoten(a, e), 0f) };
        if (!SpurV1 && _netz.KanteBei(lage.Punkt) is { } kante)
            return new() { (kante.A, lage.Punkt.DistanceTo(_netz.Knoten[kante.A])), (kante.B, lage.Punkt.DistanceTo(_netz.Knoten[kante.B])) };
        return new()
        {
            (_netz.KnotenBei(lage.Von), lage.Punkt.DistanceTo(lage.Von)),
            (_netz.KnotenBei(lage.Bis), lage.Punkt.DistanceTo(lage.Bis)),
        };
    }

    /// <summary>
    /// Die Strecke eines Weges: vom Platz, an dem er stand (Verweilpunkt, Marktstelle oder Tür), über das Gassennetz zum neuen Platz.
    /// Auf dem Markt belegt sie dabei die neue Stelle; die alte behält sie, bis sie losgeht.
    /// </summary>
    private Vector3[] Strecke(Weg weg, Einwohner e, Passant p)
    {
        MarktstelleRaeumen(p.AlteMarktstelle, e.Nummer);
        p.AlteMarktstelle = -1;
        if (weg.Von.Ort == Stadtort.Markt) p.AlteMarktstelle = p.Marktstelle >= 0 ? p.Marktstelle : MarktstelleBelegen(e.Nummer, weg.Abmarsch, MarktFuer(e), e.Volk);
        else MarktstelleRaeumen(p.Marktstelle, e.Nummer);
        p.Marktstelle = weg.Nach.Ort == Stadtort.Markt ? MarktstelleBelegen(e.Nummer, weg.Ankunft, MarktFuer(e), e.Volk) : -1;

        return PfadBauen(weg, e, p, weg.Abmarsch, weg.Ankunft);
    }

    /// <summary>
    /// Der Weg Punkt für Punkt: Anfang, Gassennetz, Ende. Auf dem Markt betritt und verlässt man den Platz am Rand und geht dort direkt zur Stelle
    /// (<see cref="UeberDenPlatz"/>), statt erst zur Mitte zu laufen. <paramref name="abmarsch"/> und <paramref name="ankunft"/> sind die Spielminuten
    /// (mit Bruchteil), zu denen die alte und die neue Stelle gelten – wichtig für den Rundgang, der sich bewegt.
    /// </summary>
    private Vector3[] PfadBauen(Weg weg, Einwohner e, Passant p, double abmarsch, double ankunft)
    {
        Vector3? vonEnde = Draussen(weg.Von) ? StreckenEnde(weg.Von, e, p.AlteMarktstelle, AbmarschZeit(weg, e), abmarsch) : null;
        Vector3? nachEnde = Draussen(weg.Nach) ? StreckenEnde(weg.Nach, e, p.Marktstelle, weg.Ankunft, ankunft) : null;
        var pfad = GassenPfad(weg, e, vonEnde, nachEnde);
        if (Wasserarten.Startoption("kollisionsprobe") is "1" && pfad.Count <= 2 && vonEnde is { } v0 && nachEnde is { } n0 && v0.DistanceTo(n0) > 25f)
            GD.Print($"[kp] KURZ Netzpfad {pfad.Count} Punkte ({string.Join(" ", pfad.Select(q => $"{q.X:0},{q.Z:0}"))}) von {v0.X:0},{v0.Z:0} nach {n0.X:0},{n0.Z:0}, {weg.Von.Ort}>{weg.Nach.Ort} {weg.Nach.Stelle}; Anlauf Nach {string.Join(" ", Anlaeufe(weg.Nach, e, weg.Ankunft, nachEnde).Select(a => $"{_netz.Knoten[a.Knoten].X:0},{_netz.Knoten[a.Knoten].Z:0}"))}");
        if (pfad.Count == 0) return Array.Empty<Vector3>();
        // Am Tor erst gerade durch den Bogen bis vor die Torburg, dann seitlich zum Platz – sonst schnitt die Gerade vom Tor zum Platz den Turm (W-2, 19.12.2026)
        if (_tore.Count > 0 && weg.Von.Ort == Stadtort.Tor && vonEnde is not null) pfad.Insert(0, TorVorplatz(_tore[0]));
        if (_tore.Count > 0 && weg.Nach.Ort == Stadtort.Tor && nachEnde is not null) pfad.Add(TorVorplatz(_tore[0]));
        if (vonEnde is { } vorn) pfad.Insert(0, vorn);
        else if (TuerVon(weg.Von) is { } ausgang) pfad.Insert(0, ausgang); // kommt aus der Tür des Modells (mit der Höhe der Stufen)
        if (nachEnde is { } hinten) pfad.Add(hinten);
        else if (TuerVon(weg.Nach) is { } eingang) pfad.Add(eingang);      // verschwindet erst an der Tür
        if (!SpurV1) pfad = OhneUmkehr(pfad); // nirgends bis zu einem Knoten und auf derselben Linie zurück (Stadtansicht.Passantenwege.cs)
        // Markt v3: Der Weg über den Platz wird erst kurz vor dem Losgehen gesucht (PlatzNachplanen) – zur vollen Stunde bekommen sonst alle zugleich einen Weg
        p.PlatzOffen = !MarktV2 && BeruehrtPlatz(pfad);
        p.PfadBeginntAufPlatz = p.PlatzOffen && AufDemPflaster(pfad[0]);
        var ergebnis = p.PlatzOffen ? pfad.ToArray() : UeberDenPlatz(pfad, p.Nummer).ToArray();
        PfadPruefen(ergebnis, p.Nummer);
        return ergebnis;
    }

    /// <summary>
    /// Die Tür des Hauses, in dem ein Aufenthalt stattfindet (Anker des Modells, Stadtansicht.Modelle.cs): Einwohnerhaus beim Heim, Werkstatt
    /// bei Schänke und Kirche eines Hauses, dazu Dom (Stufen vor dem Portal) und Rathaus (Markthalle). Null ohne Modell (Kulisse): Dann endet der Weg
    /// wie bisher an der Haustür im Gassennetz. Wird nur beim Planen eines Weges gefragt, nicht jedes Bild.
    /// </summary>
    private Vector3? TuerVon(Aufenthalt a) => a.Ort switch
    {
        Stadtort.Heim when EinwohnerKennung(a.Haus) is { } kennung => TuerAnker(kennung),
        Stadtort.Schaenke or Stadtort.Kirche when a.Betrieb is { } betrieb => TuerAnker(betrieb),
        Stadtort.Kirche => TuerAnker("Dom"),
        Stadtort.Rathaus => TuerAnker("Rathaus"),
        _ => null,
    };

    /// <summary>Näher als so viele Meter an einem Knick oder am Ende des Pfades schätzt die Figur bei Zoom 50 nicht, sondern läuft voll.</summary>
    private const float SchaetzAbstandKnick = 2.5f;

    /// <summary>
    /// Ob die geschätzte Lage zwischen zwei vollen Bildern (Zoomstufe 50 und 100) zu nah an einer Sperrfläche oder an einem Knick bzw. dem Ende des Pfades
    /// liegt – dort rechnet die Figur das Bild voll (Spur, Ecken, Wände).
    /// </summary>
    private bool SchaetzungUnsicher(Passant p, Vector3 schaetzung)
    {
        if (KollisionsFix && _begehbar is { } b && b.Zunah(schaetzung.X, schaetzung.Z)) return true;
        var pfad = p.Pfad;
        for (var i = 1; i < pfad.Length; i++)
            if (new Vector2(pfad[i].X - schaetzung.X, pfad[i].Z - schaetzung.Z).Length() < SchaetzAbstandKnick) return true;
        return false;
    }

    /// <summary>So weit (Meter) vor der Mauerlinie endet die Torburg samt Körperradius: Der Torbogen ist 9 m lang (Stadtansicht.Begehbarkeit.cs).</summary>
    internal const float TorVorAussen = 5.5f;

    /// <summary>Der Punkt gerade vor dem Torbogen draußen, von dem aus man seitlich zum Platz am Tor geht.</summary>
    private static Vector3 TorVorplatz((string Name, Vector3 Ort, Vector3 Aussen) tor) => tor.Ort + tor.Aussen.Normalized() * TorVorAussen;

    /// <summary>Anfang oder Ende einer Strecke draußen: auf dem Markt die Stelle (am Boden, auch bei einer Bank), sonst der Verweilpunkt.</summary>
    private Vector3 StreckenEnde(Aufenthalt a, Einwohner e, int marktstelle, long zeitpunkt, double minute)
    {
        if (a.Ort != Stadtort.Markt || marktstelle < 0) return Verweilpunkt(a, e, zeitpunkt);
        var ort = MarktstelleLage(marktstelle, minute).Ort;
        return new Vector3(ort.X, Mathf.Min(ort.Y, 0.04f), ort.Z);
    }

    private Vector3 Verweilpunkt(Aufenthalt a, Einwohner e) => Verweilpunkt(a, e, Verweilzeit(a, e));

    /// <summary>
    /// Beim Ziel gilt die Ankunftszeit des letzten Weges, sonst (vor dem Abmarsch) die Ankunft des Weges davor, wenn die Darstellung sie kennt
    /// (<see cref="AbmarschZeit"/>: so steht sie bis zum Losgehen dort, wo sie angekommen ist), sonst dessen Abmarsch.
    /// </summary>
    private long Verweilzeit(Aufenthalt a, Einwohner e) => e.Weg is { } w ? (a == w.Nach ? w.Ankunft : AbmarschZeit(w, e)) : 0;

    /// <summary>
    /// Der Zeitpunkt, nach dem der Platz am Anfang eines Weges gewählt wird (Gasse, Umland): die Ankunft des Weges davor, wenn die Figur dort angekommen
    /// war – sonst stünde sie bis zum Losgehen plötzlich an einem anderen Platz –, ohne sie (nach dem Laden, <c>--passantenspur=v1</c>) der Abmarsch.
    /// </summary>
    private long AbmarschZeit(Weg weg, Einwohner e) =>
        !SpurV1 && _passanten.TryGetValue(e.Nummer, out var p) && ReferenceEquals(p.VonZeitFuer, weg) && p.VonZeit is { } zeit ? zeit : weg.Abmarsch;

    /// <summary>
    /// Wo genau jemand am Markt, in der Gasse, am Tor oder im Umland steht – fest aus Nummer und Zeitpunkt
    /// (kein Würfel, also bei jedem Bild und jedem Laden gleich).
    /// </summary>
    private Vector3 Verweilpunkt(Aufenthalt a, Einwohner e, long zeitpunkt)
    {
        var zahl = Streuung(e.Nummer, zeitpunkt);
        float Teil(int verschiebung) => ((zahl >> verschiebung) & 0xFFFF) / 65535f; // 0 … 1
        return AufFuss(a.Ort switch
        {
            // Markt (nur, wenn alle Stellen besetzt sind): zwischen den Ständen (Marktplatz 24 × 24 m), nicht in Brunnen, Kreuz, Bank oder Stand
            Stadtort.Markt => FreierPunktAufDemMarkt(zahl, MarktFuer(e)),
            // Tor: vor dem ersten Tor der Karte (Greybox: Osttor) neben der Straße – ganz vor der Torburg, nicht in ihren Türmen (W-2, 19.12.2026)
            Stadtort.Tor when _tore.Count > 0 => TorVorplatz(_tore[0]) + _tore[0].Aussen.Normalized() * (Teil(0) * 4)
                                                 + _tore[0].Aussen.Normalized().Cross(Vector3.Up) * ((Teil(16) < 0.5f ? -1 : 1) * (3 + Teil(8) * 2)),
            // Umland: auf der Weide, zwischen den Furchen, bei Reisig und Stümpfen im Wald (UmlandPlatz)
            Stadtort.Umland when a.Stelle is { } s && _umlandstellen.ContainsKey(s) => UmlandPlatz(s, zahl).Ort,
            // Hafen: auf dem Kai hinter dem Steg, von dort trägt er (Stadtansicht.Hafenarbeit.cs)
            Stadtort.Hafen when HafenLandpunkt() is { } kai => kai + new Vector3(Teil(0) - 0.5f, 0, Teil(16) - 0.5f) * 1.6f,
            // Gasse: irgendwo auf einer Gasse in der Stadt
            _ => GassenLage(e, zeitpunkt)?.Punkt ?? _markt,
        });
    }

    /// <summary>Arbeitsplätze im Wald (Koordinaten im Modell, vorne +Z): bei den Stümpfen, am Reisig und am Holzstapel, mindestens 2 m von jeder Tanne.</summary>
    private static readonly Vector2[] WaldPlaetze =
    {
        new(-2.4f, -1.2f), new(2.2f, -3.0f), new(-3.2f, 6.0f), new(5.0f, 2.2f), new(2.3f, 2.2f), new(-1.6f, 2.4f), new(0.0f, -1.5f), new(-3.6f, -2.0f),
    };

    /// <summary>Was auf der Weide im Weg steht (Koordinaten im Modell): Tränke, zwei Büsche, Weidestein – mit Radius.</summary>
    private static readonly (Vector2 Mitte, float Radius)[] WeideHindernisse =
    {
        (new(4.6f, -2.6f), 1.6f), (new(-5.2f, -3.4f), 1.4f), (new(5.6f, 3.4f), 1.2f), (new(-2.0f, -1.4f), 1.0f),
    };

    /// <summary>
    /// Wo jemand an einer Arbeitsstelle im Umland steht und wohin er blickt – passend zu <c>umland_stellen.glb</c> (<c>tools/modelle/umland_stellen.py</c>):
    /// Feld zwischen zwei Furchen, längs der Reihe; Wald an einem Stumpf oder beim Reisig; Weide irgendwo in der Koppel, nicht in Tränke, Busch oder Stein.
    /// Fest aus der Zahl (Nummer und Zeitpunkt). Die Lage im Modell wird mit der Drehung der Stelle in die Stadt gedreht.
    /// </summary>
    private (Vector3 Ort, float Blick) UmlandPlatz(string stelle, uint zahl)
    {
        float Teil(int verschiebung) => ((zahl >> verschiebung) & 0xFF) / 255f; // 0 … 1
        Vector2 lokal;
        float blick;
        switch (StellenArt(stelle))
        {
            case "Feld":
                // Gassen zwischen den sechs Furchen (Furchen bei x = −6 + 2,4 · i, längs z), die Vogelscheuche steht bei (5,6 | −1)
                lokal = new Vector2(-4.8f + 2.4f * (int)(Teil(0) * 4.99f), -3.5f + 7f * Teil(8));
                if (lokal.X > 4 && Mathf.Abs(lokal.Y + 1) < 1.2f) lokal.Y += 2.4f;
                blick = Teil(16) < 0.5f ? 0 : Mathf.Pi;
                break;
            case "Wald":
                var platz = WaldPlaetze[(int)(Teil(0) * (WaldPlaetze.Length - 0.01f))];
                lokal = platz + new Vector2(Teil(8) - 0.5f, Teil(16) - 0.5f) * 0.6f;
                blick = Teil(24) * Mathf.Tau;
                break;
            default:
                // Weide: Koppel 14 × 10 m mit Zaun; bis zu vier Versuche, bis nichts im Weg steht
                lokal = Vector2.Zero;
                for (var versuch = 0; versuch < 4; versuch++)
                {
                    var z = Streuung((int)zahl, versuch);
                    lokal = new Vector2(((z & 0xFFFF) / 65535f - 0.5f) * 11.5f, (((z >> 16) & 0xFFFF) / 65535f - 0.5f) * 7.5f);
                    if (!WeideHindernisse.Any(h => h.Mitte.DistanceTo(lokal) < h.Radius)) break;
                }
                blick = Teil(24) * Mathf.Tau;
                break;
        }
        var g = _umlandstellen[stelle];
        return (ModellLage(g) * new Vector3(lokal.X, 0, lokal.Y), DrehungVon(g) + blick);
    }

    /// <summary>Welcher Teil von <c>umland_stellen.glb</c> eine Stelle ist („Weide“, „Feld“, „Wald“ – der Knoten ihres Bausteins): Danach richten sich Plätze und Bewegung.</summary>
    private string StellenArt(string stelle) => _umlandstellen.TryGetValue(stelle, out var g) ? g.Baustein?.Knoten ?? stelle : stelle;

    /// <summary>Ein Punkt zwischen den Ständen, an dem nichts steht: bis zu acht feste Versuche aus der Zahl, sonst der erste.</summary>
    private Vector3 FreierPunktAufDemMarkt(uint zahl, MarktplatzAnsicht? platz)
    {
        var (mitte, halb) = platz is null ? (_markt, _marktHalb) : (platz.Mitte, platz.Halb);
        Vector3 erster = default;
        for (var versuch = 0; versuch < 8; versuch++)
        {
            var z = versuch == 0 ? zahl : Streuung((int)zahl, 900 + versuch);
            var (eins, zwei) = ((z & 0xFFFF) / 65535f, ((z >> 16) & 0xFFFF) / 65535f);
            var punkt = platz is { HatRing: true } ? mitte + platz.Lage.Basis.Orthonormalized() * new Vector3((eins * 2 - 1) * MarktplatzAnsicht.InselX, 0, (zwei * 2 - 1) * MarktplatzAnsicht.InselZ)
                : RingUmMitte(mitte, 3f, halb - 1.5f, eins, zwei);
            if (versuch == 0) erster = punkt;
            if (platz?.Flaeche is { } f ? f.Abstand(punkt.X, punkt.Z) >= 0.6f // Markt v3: genaue Umrisse der Stände
                : !_marktHindernisse.Any(h => new Vector2(punkt.X - h.Mitte.X, punkt.Z - h.Mitte.Z).Length() < h.Radius + Wegrand)) return punkt;
        }
        return erster;
    }

    private static Vector3 RingUmMitte(Vector3 mitte, float innen, float aussen, float a, float b)
    {
        var winkel = a * Mathf.Tau;
        var radius = innen + b * (aussen - innen);
        return mitte + new Vector3(Mathf.Cos(winkel) * radius, 0, Mathf.Sin(winkel) * radius);
    }

    private List<(Vector3 Von, Vector3 Bis)>? _gassenInDerStadt;

    /// <summary>
    /// Wo jemand in der Gasse steht: ein Punkt auf einem Wegstück der Stadt (nicht auf dem Markt), fest aus Nummer und Zeitpunkt,
    /// dazu die Enden dieses Stücks. Null, wenn es keine Gasse gibt.
    /// </summary>
    private (Vector3 Punkt, Vector3 Von, Vector3 Bis)? GassenLage(Einwohner e, long zeitpunkt)
    {
        var zahl = Streuung(e.Nummer, zeitpunkt);
        var wahl = (zahl & 0xFFFF) / 65535f;
        var stelle = ((zahl >> 16) & 0xFFFF) / 65535f;
        _gassenInDerStadt ??= _netz.Kanten.Where(k => InDerStadt(k.Von) && InDerStadt(k.Bis) && k.Von.DistanceTo(k.Bis) > 3
                                                 && AbstandZumPflaster(k.Von) > 1 && AbstandZumPflaster(k.Bis) > 1) // nicht auf dem Markt
                                     // nach Lage geordnet: Die Kanten liegen in einem HashSet, gleiche Nummer soll nach dem Laden gleiche Gasse sein
                                     .OrderBy(k => k.Von.X).ThenBy(k => k.Von.Z).ThenBy(k => k.Bis.X).ThenBy(k => k.Bis.Z).ToList();
        if (_gassenInDerStadt.Count == 0) return null;
        var (von, bis) = _gassenInDerStadt[(int)(wahl * (_gassenInDerStadt.Count - 1))];
        return (von.Lerp(bis, 0.15f + stelle * 0.7f), von, bis);
    }

    /// <summary>Feste „Zufallszahl“ aus Nummer und Zeitpunkt (Hash-Mischung, in .NET bei jedem Start gleich).</summary>
    private static uint Streuung(int nummer, long zeitpunkt)
    {
        var x = (uint)nummer * 2654435761u ^ (uint)zeitpunkt * 40503u;
        x ^= x >> 15;
        x *= 2246822519u;
        x ^= x >> 13;
        return x;
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Figur
    // ═════════════════════════════════════════════════════════════════════════

    // ── Tracht ──────────────────────────────────────────────────────────────
    // Tracht und Aussehen kommen aus dem Figuren-Baukasten (FigurenBaukasten.cs, Godot-Seite Stadtansicht.Baukasten.cs): ein Katalog für alle Figuren.

    private static readonly Color Leinenfarbe = new(0.78f, 0.74f, 0.64f);
    private static readonly Color Schwarz = new(0.12f, 0.11f, 0.12f);

    /// <summary>Das Rezept eines Einwohners aus dem Baukasten (Volk, Geschlecht, Alter, Erbgut, Rolle): draußen und drinnen dasselbe.</summary>
    private FigurRezept RezeptVon(Einwohner e) => FigurenBaukasten.Von(e, _simulation?.Zeit.Jahr ?? 0);

    /// <summary>
    /// Ein Einwohner sitzt drinnen (Dom): dasselbe Rezept wie draußen (Baukasten), damit man ihn wiedererkennt.
    /// Den Strohhut nimmt man in der Kirche ab; Kiepe, Bündel und Stab bleiben draußen.
    /// </summary>
    private Arbeiterfigur SitzendeFigur(InnenAnsicht a, Einwohner e, Arbeitsplatz platz)
    {
        var rezept = RezeptVon(e);
        rezept = rezept with { Tracht = rezept.Tracht with { Last = Last.Keine, Kopf = rezept.Tracht.Kopf == Kopfbedeckung.Strohhut ? Kopfbedeckung.Keine : rezept.Tracht.Kopf } };
        var figur = InnenFigurBauen(a, platz, rezept, "Sitzen", "Sitzen", DomSitzhoehe, vorderkante: DomSitzkante);
        a.Besucher.Add(figur);
        return figur;
    }

    /// <summary>Gläubiger zur Messe im Dom (kein Einwohner): ein Statist des Baukastens, fest je Platz, zunächst versteckt.</summary>
    private Arbeiterfigur GlaeubigerBauen(InnenAnsicht a, Arbeitsplatz platz, int nummer)
    {
        var volk = (nummer % 4) switch { 1 => Volk.Zwerg, 2 => Volk.Elb, 3 => Volk.Halbling, _ => Volk.Mensch };
        var figur = InnenFigurBauen(a, platz, FigurenBaukasten.Statist($"Dom:{nummer}", volk, Streuung(nummer, 53) % 2 == 0), "Sitzen", "Sitzen", DomSitzhoehe, vorderkante: DomSitzkante);
        figur.Koerper.Visible = false;
        a.Besucher.Add(figur);
        return figur;
    }

    /// <summary>Oberkante der Dombänke (Stadtansicht.Sonderbauten.cs): Darauf ruht die Hüfte der Sitzenden.</summary>
    private const float DomSitzhoehe = FigurenBaukasten.Sitzflaeche;

    /// <summary>Vorderkante der Dombänke vor der Sitzmitte (Bank 0,45 m tief): für das Vorrücken kleiner Völker.</summary>
    private const float DomSitzkante = 0.225f;

    /// <summary>Die Figuren des Baukastens in den Räumen aus Grundkörpern und ihr Körperknoten – bewegt werden sie nur, solange man hineinsieht (<see cref="SitzendeBewegen"/>).</summary>
    private readonly Dictionary<Node3D, Figur> _sitzende = new();

    /// <summary>Bewegt die sichtbaren Figuren der Grundkörper-Räume, solange man hineinsieht (in der Pause nicht; „Sitzen“ ist langsam und wird gestaffelt, Raumfiguren mit Stufe-20-Körper bewegen sich rund 60-mal je Sekunde, <see cref="FigurenLod.RaumTeiler"/>).</summary>
    private void SitzendeBewegen()
    {
        var bildzeit = GetProcessDeltaTime();
        _raumBildzeit = FigurenLod.BildzeitMittel(_raumBildzeit, bildzeit);
        _raumTeiler = FigurenLod.RaumTeiler(_raumTeiler, _raumBildzeit);
        var sekunden = _simulation?.Takt.IstPausiert == true ? 0 : bildzeit;
        List<Node3D>? weg = null;
        foreach (var (koerper, figur) in _sitzende)
            if (!IsInstanceValid(koerper)) (weg ??= new()).Add(koerper); // mit dem Raum abgebaut (Kapseln und Innenfiguren aus dem Baukasten)
            else if (koerper.IsVisibleInTree()) FigurImBildBewegen(figur, null, sekunden);
        if (weg is not null) foreach (var k in weg) _sitzende.Remove(k);
    }

    /// <summary>Eine Figur steht auf: aus dem Dom entfernen.</summary>
    private void SitzendeEntfernen(Arbeiterfigur figur)
    {
        _sitzende.Remove(figur.Koerper);
        KnotenEntfernen(figur.Koerper);
    }

    private Passant PassantBauen(Einwohner e)
    {
        var knoten = new Node3D { Name = $"Einwohner_{e.Nummer}", Visible = false };
        _passantenEbene!.AddChild(knoten);
        var rezept = RezeptVon(e);
        var tracht = rezept.Tracht;
        var alt = _simulation is { } sim && e.Alter(sim.Zeit.Jahr) >= GebeugtAb;
        var gebeugt = tracht.Gebeugt || alt;
        // Figur mit Skelett, Weg A (Stadtansicht.Baukasten.cs); der KI-Schmied unter den Passanten ist seit 14.11.2026 entfernt (Nutzer)
        var figur = ProbeAktiv ? BaukastenProbeEinsetzen(knoten, rezept, innen: false) : FigurEinsetzen(knoten, AussehenAusRezept(rezept), rezept.Nummer);
        if (figur is not null && !_passantenSchatten) FigurSchatten(figur, false);
        if (figur is not null) figur.InVatListe = true;
        return new Passant
        {
            Knoten = knoten, Figur = figur,
            Gebeugt = gebeugt, Traegt = tracht.Last is Last.Kiepe or Last.Buendel,
            Nummer = e.Nummer, Versatz = ((e.Nummer * 37 % 9) - 4) * 0.22f, Gehtempo = GehtempoVon(e, gebeugt, tracht.Last is Last.Kiepe or Last.Buendel, figur),
            Radius = KoerperRadius(e.Volk),
        };
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Anklicken und Hervorheben
    // ═════════════════════════════════════════════════════════════════════════

    public static string EinwohnerKennung(Einwohner e) => "einwohner:" + e.Nummer;

    /// <summary>
    /// Welche sichtbare Figur ist an dieser Bildschirmstelle? Figuren haben keine Klickfläche (die müsste jedes Bild
    /// mitwandern); stattdessen wird jede sichtbare Figur auf den Bildschirm projiziert und die nächste genommen,
    /// wenn sie nah genug am Mauszeiger ist. Das kostet bei 225 Figuren nur einen Klick lang Rechenzeit.
    /// </summary>
    private string? PassantBei(Vector2 bildschirm)
    {
        if (_raum is not null || _innen is not null || _passanten.Count == 0 && _torposten.Count == 0) return null;
        // Wie viele Pixel ist eine Figur hoch? Die Kamerahöhe in Metern ist _kamera.Size.
        var pixelJeMeter = GetViewport().GetVisibleRect().Size.Y / _kamera.Size;
        var fang = Mathf.Max(8, 1.1f * pixelJeMeter);
        string? beste = null;
        var besterAbstand = fang;
        foreach (var (nummer, p) in _passanten)
        {
            if (!p.Knoten.Visible) continue;
            var mitte = p.Knoten.GlobalPosition + new Vector3(0, 0.9f, 0);
            if (StadtKamera.IsPositionBehind(mitte)) continue;
            var abstand = StadtKamera.UnprojectPosition(mitte).DistanceTo(bildschirm);
            if (abstand < besterAbstand) { besterAbstand = abstand; beste = "einwohner:" + nummer; }
        }
        return TorwaechterBei(bildschirm, ref besterAbstand) ?? beste; // die Torwächter (Stadtansicht.Torwache.cs)
    }

    /// <summary>Hebt die Figur unter der Maus und die ausgewählte hell hervor (nur bei Änderung).</summary>
    private void PassantenHervorheben()
    {
        // Nummern einmal herauslesen statt je Figur einen Text zu bauen (das wären jedes Bild hunderte neue Texte)
        var maus = EinwohnerNummer(_unterDerMaus);
        var gewaehlt = EinwohnerNummer(Auswahl);
        foreach (var (nummer, p) in _passanten)
            if (p.Figur is { } figur) FigurHervorheben(figur, nummer == maus || nummer == gewaehlt);
        foreach (var (nummer, wache) in _torposten)
            if (wache.Figur is { } figur) FigurHervorheben(figur, nummer == maus || nummer == gewaehlt);
    }

    private static int? EinwohnerNummer(string? kennung) =>
        kennung is not null && kennung.StartsWith("einwohner:") && int.TryParse(kennung.AsSpan("einwohner:".Length), out var n) ? n : null;

    /// <summary>Text für die Auswahltafel: wer, was, wo, wie gestimmt. Null, wenn die Kennung kein Einwohner ist.</summary>
    public string? EinwohnerText(string kennung)
    {
        if (!kennung.StartsWith("einwohner:") || !int.TryParse(kennung["einwohner:".Length..], out var nummer)) return null;
        if (_simulation?.Wirtschaft?.Einwohnerschaft is not { IstAktiv: true } ew) return null;
        if (ew.Nummer(nummer) is not { } e) return "Dieser Einwohner lebt nicht mehr in der Stadt.";
        var zeit = _simulation.Zeit;
        var volk = e.Volk switch { Volk.Zwerg => "Zwerg", Volk.Elb => "Elb", Volk.Halbling => "Halbling", Volk.Ork => "Ork", Volk.Oger => "Oger", _ => "Mensch" };
        if (e.Geschlecht == Geschlecht.Frau) volk = e.Volk switch { Volk.Zwerg => "Zwergin", Volk.Elb => "Elbin", Volk.Halbling => "Halbling", _ => "Mensch" };
        if (e.Herkunft == Herkunft.Torwache && ew.Torwache.Nummer(nummer) is { } torwache) return TorwaechterText(ew, torwache, volk, zeit.Jahr);
        var herkunft = e.Herkunft switch
        {
            Herkunft.Ratsherr => " · im Stadtrat",
            Herkunft.Kandidat => " · in der Brautschau",
            _ => "",
        };
        var minute = zeit.VergangeneMinuten + _simulation.Takt.AngebrocheneMinute;
        var tun = e.Ort == Stadtort.Hafen ? HafenTun(e) : e.Handlung switch // Hafenarbeit: tragen oder beaufsichtigen (Stadtansicht.Hafenarbeit.cs)
        {
            Handlung.Ruhen when e.Ort == Stadtort.Markt => "hält ein Schwätzchen", // Tagesplan der Bürger-KI: Rast am Markt
            Handlung.Ruhen => "ruht sich aus",
            Handlung.Arbeiten when e.Ort == Stadtort.Markt && ew.Daten.Rollen.TryGetValue(e.Rolle, out var rolle) && rolle.Dienst => "macht Besorgungen",
            Handlung.Arbeiten => "arbeitet",
            Handlung.Einkaufen => "kauft ein",
            Handlung.Einkehren => "kehrt ein",
            Handlung.Beten => "betet",
            Handlung.Flanieren => "geht spazieren",
            _ => e.Handlung.ToString(),
        };
        string wo;
        if (_passanten.TryGetValue(e.Nummer, out var p) && p.Stand is null && e.Weg is { } weg && minute < p.LaufEnde)
            wo = $"unterwegs {OrtText(weg.Nach, mitZu: true)} (an etwa {new Reichsgilde.Core.Zeit.Spielzeit((long)Math.Ceiling(p.LaufEnde)).UhrzeitText} Uhr)";
        else
            wo = OrtText(e.Aufenthalt, mitZu: false);
        var haus = ew.Wohnhaeuser.FirstOrDefault(h => h.Nummer == e.Wohnhaus) is { } stadthaus
            ? $"Wohnt in einem {(stadthaus.Art switch { Hausart.Ratsherrenhaus => "Ratsherrenhaus", Hausart.Buergerhaus => "Bürgerhaus", _ => "einfachen Haus" })}"
              + (_hausplaetze.TryGetValue(stadthaus.Nummer, out var platz) && !InDerStadt(platz.Mitte) ? " in der Vorstadt" : " in der Stadt")
            : null;
        var stimmung = e.Stimmung switch { >= 75 => "zufrieden", >= 55 => "gut gelaunt", >= 35 => "mürrisch", _ => "unzufrieden" };
        return string.Join("\n", new string?[]
        {
            e.Name,
            "",
            $"{ew.RollenName(e)} · {volk}, {e.Alter(zeit.Jahr)} Jahre{herkunft}",
            $"{char.ToUpper(tun[0])}{tun[1..]} – {wo}.",
            haus,
            $"Stimmung: {stimmung} ({e.Stimmung:0} von 100)",
        }.OfType<string>()); // ohne Haus fällt die Zeile weg
    }

    private string OrtText(Aufenthalt a, bool mitZu) => a.Ort switch
    {
        Stadtort.Heim => mitZu ? "nach Hause" : "zu Hause",
        Stadtort.Markt => mitZu ? "zum Markt" : "am Markt",
        Stadtort.Gasse => mitZu ? "in die Gassen" : "in den Gassen",
        Stadtort.Schaenke => (mitZu ? "zur " : "in der ") + (a.Betrieb ?? "Schänke"),
        Stadtort.Kirche => a.Betrieb is { } k ? (mitZu ? "zur " : "in der ") + k : (mitZu ? "zum Dom" : "im Dom"),
        Stadtort.Rathaus => mitZu ? "zum Rathaus" : "im Rathaus",
        Stadtort.Tor => (mitZu ? "zum " : "am ") + (_tore.Count > 0 ? _tore[0].Name : "Tor"),
        Stadtort.Hafen => mitZu ? "zum Hafen" : a.Stelle == Hafenarbeit.StelleVorarbeiter ? "am Stegkopf" : "zwischen Steg und Lagerhaus",
        Stadtort.Umland => (mitZu ? "hinaus " : "draußen ") + (a.Stelle switch { "Weide" => mitZu ? "auf die Weide" : "auf der Weide", "Feld" => mitZu ? "aufs Feld" : "auf dem Feld", "Wald" => mitZu ? "in den Wald" : "im Wald", _ => "im Umland" }),
        _ => a.Ort.ToString(),
    };

    /// <summary>
    /// Gehtempo in Metern je echter Sekunde (bei Tempo 1), fest nach der Nummer (<see cref="Gehtempo"/>). Bezogen auf 1,3 m/s, ±10 % je Person. Alte (gebeugt),
    /// Bettler und Witwer 1,0, Boten 1,8. Ohne Last skaliert das Tempo mit dem Gang und der Körpergröße.
    /// </summary>
    private static float GehtempoVon(Einwohner e, bool gebeugt, bool traegt, Figur? figur)
    {
        var zahl = Streuung(e.Nummer, 977);
        var feinheit = ((zahl >> 16) & 0xFFFF) / 65535f;
        var grund = Gehtempo.Grund(e.Rolle, gebeugt, traegt);
        // Nur den Laufplan der Darstellung anpassen. Bei Zeitdruck zählt
        // weiterhin der tatsächlich zurückgelegte Weg für den Schritttakt.
        if (figur is { Probe: true, ProbeRuecklast: false } && !traegt)
            grund *= PassantenGang.Profil(figur.ProbeArt, figur.Gang).Tempo * GangMass(figur) / Gehtempo.Gehen;
        return Gehtempo.Mit(grund, feinheit);
    }
}
