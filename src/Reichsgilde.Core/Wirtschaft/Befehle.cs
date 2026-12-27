namespace Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Ein Befehl ist der Wunsch eines Spielers (oder einer KI), etwas an seinen Betrieben zu ändern.
///
/// Warum Befehle statt direkter Methodenaufrufe?
///   • Eine Stelle prüft alles: Gehört der Betrieb dem Absender? Reicht das Geld? Erlaubt es das Statut?
///   • Befehle enthalten nur Namen und Zahlen – keine Objekte. Im Multiplayer schickt der Client
///     genau diese kleinen Datensätze an den Server, der sie prüft und ausführt.
///   • KI-Rivalen benutzen denselben Weg. Damit ist „die KI schummelt nicht" technisch gesichert.
///
/// Ein „record" ist in C# eine Klasse, die nur Daten trägt: Zwei Befehle mit gleichen Werten sind gleich.
/// </summary>
public abstract record Befehl;

/// <summary>Ein Befehl an einen bestimmten Betrieb – der Absender muss ihn besitzen.</summary>
public abstract record BetriebsBefehl(string Betrieb) : Befehl;

/// <summary>
/// Im Rathaus den Aufstieg in den nächsthöheren Stand beantragen.
/// Voraussetzung: Vermögen mindestens die Schwelle des neuen Standes; die Gebühr wird sofort fällig.
/// </summary>
public sealed record StandErwerben : Befehl;

/// <summary>Das eigene Wohnhaus um eine Stufe ausbauen (z. B. Fachwerkhaus → Bürgerhaus). Kostet Gulden und Bauzeit.</summary>
public sealed record WohnhausAusbauen : Befehl;

/// <summary>
/// Das leerstehende Wohnhaus eines bankrotten oder erloschenen Hauses kaufen und sanieren lassen (nur ein größeres als das eigene).
/// Kauf 50 % + Sanierung 20 % des Hauswerts − Hauswert des eigenen Hauses; nach der Sanierung zieht das Haus um, das alte wird abgerissen.
/// Vorab: <see cref="Bauen.Bauwesen.LeerstandVorschau"/>.
/// </summary>
public sealed record LeerstandKaufen(string Haus) : Befehl;

/// <summary>Das leerstehende Wohnhaus eines bankrotten oder erloschenen Hauses kaufen und abreißen lassen (50 % + 10 %) – danach ist dort ein Bauplatz.</summary>
public sealed record LeerstandAbreissen(string Haus) : Befehl;

/// <summary>
/// Ein Gebäude neu bauen: Mitte der Fläche (<paramref name="X"/>, <paramref name="Z"/> in Metern, inkl. Vorplatz) und
/// <paramref name="Drehung"/> in Vierteln (0 = Eingang nach Süden, 1 = Osten, 2 = Norden, 3 = Westen).
/// Vorab: <see cref="Bauen.Bauwesen.Einrasten"/> und <see cref="Bauen.Bauwesen.Vorschau"/>.
/// </summary>
public abstract record BauBefehl(double X, double Z, int Drehung) : Befehl
{
    /// <summary>
    /// Häuserzeilen (PR 2): An der Straßenfront eingerastet – das Gebäude beginnt in dieser Parzelle und steht in ihrer Richtung (auch schräg),
    /// die Fassade bündig mit der Zeile. Dann zählen <see cref="X"/>, <see cref="Z"/> und <see cref="Drehung"/> nicht (sie sind nur die Mitte
    /// und das nächste Viertel zur Auskunft). Null: freie Form auf dem Raster. Vorab: <see cref="Bauen.Bauwesen.AnDieFront"/>.
    /// </summary>
    public Frontstelle? Front { get; init; }
}

/// <summary>
/// Wo ein Gebäude an der Straßenfront beginnt: in der Parzelle <paramref name="Parzelle"/> (Kennung aus <see cref="Bauen.Stadtfronten"/>),
/// <paramref name="Von"/> Meter nach ihrer vorderen linken Ecke entlang der Straße. Es reicht so weit, wie es breit ist, über die folgenden
/// Parzellen desselben Abschnitts.
/// </summary>
public sealed record Frontstelle(string Parzelle, double Von);

/// <summary>
/// Ein neues Wohnhaus dieser Stufe bauen (mindestens die eigene Stufe, höchstens eine über dem Stand). Kosten: Hauswert der Stufe − Hauswert
/// des alten Hauses; Bauzeit 1 Spieljahr (Fachwerk-, Bürgerhaus) bzw. 2 (ab Steinhaus). Danach Umzug, das alte Haus wird abgerissen.
/// </summary>
public sealed record WohnhausBauen(int Stufe, double X, double Z, int Drehung) : BauBefehl(X, Z, Drehung);

/// <summary>
/// Eine neue Werkstatt (Stufe 1) bauen – zum Preis und mit den Voraussetzungen einer freien Werkstatt. Bauzeit 1 Spieljahr ohne Löhne
/// und Unterhalt, danach läuft sie wie eine gekaufte.
/// </summary>
public sealed record WerkstattBauen(Betriebsart Art, double X, double Z, int Drehung) : BauBefehl(X, Z, Drehung);

/// <summary>Ein Befehl aus dem Würfeln um die Startplätze (<see cref="Partie.Startreihenfolge"/>) – nur vor dem ersten Tick, kostenlos.</summary>
public abstract record Startbefehl : Befehl;

/// <summary>Die Würfel dieses Hauses fallen (einmal je Runde, in der es dran ist). Die Augen stehen durch den Startwert der Partie fest.</summary>
public sealed record StartWerfen : Startbefehl;

/// <summary>Das Haus am Zug setzt sein nächstes Startgebäude von selbst: ein Rivale oder ein Haus, dessen Platz gelost wird. Je Befehl ein Gebäude.</summary>
public sealed record RivalSetzen : Startbefehl;

/// <summary>
/// Das Haus eines Spielers, auf das alle warten, kommt ans Ende der Reihenfolge, und sein Platz wird gelost. Wann es so weit ist (Uhrzeit),
/// entscheidet nicht der Kern, sondern wer den Befehl schickt.
/// </summary>
public sealed record StartplatzVerfallen(string Haus) : Startbefehl;

/// <summary>
/// Einen Abschnitt eines Weges (Nummer in der Karte, <paramref name="Von"/> bis <paramref name="Bis"/> Meter entlang des Verlaufs, auf ganze
/// Stücke erweitert) mit Kies oder Pflaster ausbauen lassen – Preis je Meter, Bauzeit; gleiche Stufe bessert aus. Karren fahren danach
/// schneller. Vorab: <see cref="Bauen.Wegebau.Vorschau"/>.
/// </summary>
public sealed record WegAusbauen(int Weg, double Von, double Bis, Bauen.Belagstufe Stufe) : Befehl;

/// <summary>
/// Antrag im Rat, einen Abschnitt eines Weges aus der Wegekasse pflastern zu lassen (nur Ratsmitglieder, ein Antrag je Jahr; abgestimmt
/// wird am Jahresende). Angenommen bringt er dem Antragsteller Ansehen. Vorab: <see cref="Bauen.Wegebau.AntragPrognose"/>.
/// </summary>
public sealed record WegPflasterBeantragen(int Weg, double Von, double Bis) : Befehl;

/// <summary>Einen Hauswächter fürs Wohnhaus einstellen oder entlassen (kostet wie ein Betriebswächter).</summary>
public sealed record HauswaechterSetzen(bool Angestellt) : Befehl;

/// <summary>
/// Eine freie Werkstatt kaufen oder eine Grube pachten (Name aus "liegenschaften").
/// Voraussetzungen: Mindeststand erreicht, Kaufpreis und die Kosten des ersten Jahres bezahlbar.
/// </summary>
public sealed record LiegenschaftErwerben(string Name) : Befehl;

/// <summary>Bewerbung um ein Amt im Stadtrat (eine pro Jahr, gewählt wird am Jahresende).</summary>
public sealed record AmtBewerben(string Amt) : Befehl;

/// <summary>
/// Die eigene Bewerbung um ein Amt zurückziehen (bis zur Ratssitzung). Die AP der Bewerbung werden nicht erstattet;
/// eine neue Bewerbung kostet wieder. Prüfung der Bewerbung vorab: <see cref="Politik.Stadtrat.BewerbungPruefen"/>.
/// </summary>
public sealed record BewerbungZurueckziehen(string Amt) : Befehl;

/// <summary>Ein Geschenk an einen Ratsherrn – kostet Gulden, hebt seine Meinung über das Oberhaupt (Grund „Geschenke“). Bestechung.</summary>
public sealed record Schenken(string Ratsherr, double Betrag) : Befehl;

/// <summary>Antrag im Rat, das Fron- und Sklavenstatut zu ändern (nur für Ratsmitglieder, einer pro Jahr).</summary>
public sealed record StatutBeantragen(Fronstatut Statut) : Befehl;

/// <summary>
/// Stimme bei der Wahl zu einem Amt festlegen (frei, bis zur Ratssitzung änderbar). <paramref name="Kandidat"/> ist der Name eines Kandidaten
/// aus <see cref="Politik.Stadtrat.Kandidaten"/>: der Hausname eines Bewerbers bzw. des bisherigen Inhabers oder der Name des Ratsherrn im Amt.
/// null nimmt die Stimme zurück – dann gilt die Vorgabe (der bisherige Inhaber).
/// </summary>
public sealed record WahlStimme(string Amt, string? Kandidat) : Befehl;

/// <summary>Stimme zum vorliegenden Antrag auf ein Statut festlegen: true dafür, false dagegen, null Enthaltung (frei, bis zur Ratssitzung änderbar).</summary>
public sealed record StatutStimme(bool? Ja) : Befehl;

/// <summary>
/// Eine Aktivität des Oberhaupts mit einer wichtigen Person (PR #231): <paramref name="Art"/> aus <c>meinungen.aktivitaeten</c> („Gastmahl“),
/// <paramref name="Mit"/> = <see cref="Dynastie.ICharakter.Kennung"/> („P12“, „R:Ulrich Wendelstein“), <paramref name="Betrag"/> nur beim Geschenk.
/// Kostet die AP der Aktivität.
/// </summary>
public sealed record Aktivitaet(string Art, string Mit, double Betrag = 0) : Befehl;

/// <summary>Ein Geschenk an einen Heiratskandidaten (Nummer der Person) – bringt Zuneigung, höchstens bis zur Jahresgrenze.</summary>
public sealed record Werben(int Kandidat, double Betrag) : Befehl;

/// <summary>Heiraten: Zuneigung und Ansehen müssen reichen, die Hochzeit wird sofort bezahlt.</summary>
public sealed record Heiraten(int Kandidat) : Befehl;

/// <summary>Testament: Dieses Kind (Nummer der Person) soll das Haus erben.</summary>
public sealed record ErbenBestimmen(int Person) : Befehl;

/// <summary>
/// Einen Spitzel auf ein anderes Haus ansetzen (bis Jahresende; Bericht am Gerichtstag). Mit Geheimnissen (Teil 3c) auch auf einen Ratsherrn:
/// <paramref name="Haus"/> ist dann seine Kennung („R:Ulrich Wendelstein“) – der Spitzel findet nur Geheimnisse.
/// </summary>
public sealed record SpitzelAnsetzen(string Haus) : Befehl;

/// <summary>Anklage gegen ein Haus erheben – mit allen Beweisen, die man gegen es hat. Verhandelt wird am Jahresende.</summary>
public sealed record Anklagen(string Haus) : Befehl;

/// <summary>Hinterzimmer: eine Bande anheuern. Betrieb nur bei Diebstahl und Sabotage (ein Überfall gilt dem ganzen Haus).</summary>
public sealed record Beauftragen(string Haus, Gauner.Gaunerstueck Art, string? Betrieb = null) : Befehl;

/// <summary>Schweigegeld verlangen – nur mit genug Beweisen gegen das Haus.</summary>
public sealed record Erpressen(string Haus, double Betrag) : Befehl;

/// <summary>Auf einen Erpresserbrief antworten: zahlen (die Beweise verbrennen bzw. der Erpresser vergisst das Geheimnis) oder nicht.</summary>
public sealed record ErpressungBeantworten(string Erpresser, bool Zahlen) : Befehl;

/// <summary>
/// Ein bekanntes Geheimnis nutzen (Charaktersystem Teil 3c): erpressen um Gulden (<paramref name="Betrag"/>) oder die Ratsstimme, vor Gericht
/// anzeigen oder bloßstellen. <paramref name="Geheimnis"/> ist die Nummer (<see cref="Geheimnisse.Geheimnis.Nummer"/>). Aktionspunkte je Nutzung
/// aus "geheimnisse.ap". Schweigen braucht keinen Befehl.
/// </summary>
public sealed record GeheimnisNutzen(int Geheimnis, Geheimnisse.Geheimnisnutzung Nutzung, double Betrag = 0) : Befehl;

/// <summary>Einen Wächter für den Betrieb anstellen oder entlassen (Lohn am Jahresende).</summary>
public sealed record WaechterSetzen(string Betrieb, bool Angestellt) : BetriebsBefehl(Betrieb);

/// <summary>Ausbildung für ein Kind des Hauses wählen (Name aus "ausbildungen"); null bricht sie ab.</summary>
public sealed record AusbildungWaehlen(int Kind, string? Weg) : Befehl;

/// <summary>Das Oberhaupt übt ein Talent: +½ Stern, höchstens einmal je Talent und Jahr (kostet Aktionspunkte).</summary>
public sealed record TalentTrainieren(Dynastie.Talent Talent) : Befehl;

/// <summary>Lebensweise: Ab jetzt sammelt diese Person (Oberhaupt, Erbe oder Ehepartner) Erfahrung in diesem Pfad. 0 AP; Gesammeltes und Knoten bleiben.</summary>
public sealed record LebenswegWaehlen(int Person, Dynastie.Talent Pfad) : Befehl;

/// <summary>Lebensweise: Diese Person nimmt einen Knoten (Kennung) mit einem freien Punkt seines Pfads. 0 AP, für immer.</summary>
public sealed record KnotenWaehlen(int Person, string Knoten) : Befehl;

/// <summary>Die Werkstatt stellt ab sofort diese Ware her: Sie wird die Ware des Betriebs, und alle Arbeiter arbeiten an ihr.</summary>
public sealed record ProduktWaehlen(string Betrieb, string Ware) : BetriebsBefehl(Betrieb);

/// <summary>
/// Einen Arbeiter (Nummer aus <see cref="Wirtschaft.Arbeiter.Nummer"/>) an diese Ware setzen. null: wieder an die Ware des Betriebs.
/// Vorab: <see cref="Werkstattwesen.ZuteilenVerboten"/>.
/// </summary>
public sealed record ArbeiterZuteilen(string Betrieb, int Arbeiter, string? Ware) : BetriebsBefehl(Betrieb);

/// <summary>Einen Arbeiter dieser Art einstellen und gleich einer Ware zuteilen (null: die Ware des Betriebs). Statut und Plätze wie bei <see cref="PersonalSetzen"/>.</summary>
public sealed record ArbeiterEinstellen(string Betrieb, string Arbeitskraft, string? Ware = null) : BetriebsBefehl(Betrieb);

/// <summary>Genau diesen Arbeiter entlassen.</summary>
public sealed record ArbeiterEntlassen(string Betrieb, int Arbeiter) : BetriebsBefehl(Betrieb);

/// <summary>
/// Einen Arbeiter eine Stufe höher befördern: Lehrling → Geselle → Vorarbeiter (Umland Knecht → Altknecht → Großknecht, Diebe Taschendieb →
/// Dieb → Meisterdieb, Wache Rekrut → Gefreiter → Feldwebel) – mit genug Erfahrung, gegen den Brief (Gulden) und Aktionspunkte; ab dann gilt
/// der neue Lohn. Zum Vorarbeiter höchstens einer je Betrieb; danach stehen drei Eigenschaften zur Wahl (<see cref="EigenschaftWaehlen"/>).
/// Vorab: <see cref="Personalwesen.BefoerdernVerboten"/>. Ohne Abschnitt „personal“ die alte Beförderung nach Dienstzeit.
/// </summary>
public sealed record ArbeiterBefoerdern(string Betrieb, int Arbeiter) : BetriebsBefehl(Betrieb);

/// <summary>
/// Der frisch beförderte Vorarbeiter bekommt eine der drei gezogenen Eigenschaften (Kennung aus <see cref="Wirtschaft.Arbeiter.EigenschaftWahl"/>).
/// Einmalig, ohne Kosten; die Eigenschaft gehört der Person. Vorab: <see cref="Personalwesen.EigenschaftWaehlenVerboten"/>.
/// </summary>
public sealed record EigenschaftWaehlen(string Betrieb, int Arbeiter, string Eigenschaft) : BetriebsBefehl(Betrieb);

/// <summary>Ein Stück Einrichtung fürs eigene Wohnhaus kaufen (Kennung aus „wohnen.einrichtung“, PR #224). Vorab: <see cref="Wohnen.Wohnungswesen.EinrichtungVerboten"/>.</summary>
public sealed record WohnhausEinrichtungKaufen(string Kennung) : Befehl;

/// <summary>
/// Einen freien Platz im eigenen Wohnhaus mit einem Raum zur Wahl belegen (Kennung aus „wohnen.raeume.waehlbar“), für immer.
/// Vorab: <see cref="Wohnen.Wohnungswesen.RaumAnbauenVerboten"/> und <see cref="Wohnen.Wohnungswesen.WaehlbareRaeume"/>.
/// </summary>
public sealed record RaumAnbauen(string Raum) : Befehl;

/// <summary>Wie gut die Werkstatt zahlt: Faktor auf den Lohn, Ziel für die Laune.</summary>
public sealed record LohnstufeSetzen(string Betrieb, Lohnstufe Stufe) : BetriebsBefehl(Betrieb);

/// <summary>Eine einmalige Prämie zahlen – an einen Arbeiter (Nummer) oder an alle (null). Hebt die Laune eine Weile. Vorab: <see cref="Werkstattwesen.PraemieVerboten"/>.</summary>
public sealed record PraemieZahlen(string Betrieb, int? Arbeiter = null) : BetriebsBefehl(Betrieb);

/// <summary>Ein Stück Einrichtung kaufen (Kennung aus „werkstatt.einrichtung"). Vorab: <see cref="Werkstattwesen.EinrichtungVerboten"/>.</summary>
public sealed record EinrichtungKaufen(string Betrieb, string Kennung) : BetriebsBefehl(Betrieb);

/// <summary>Die Mine teilt ihre Arbeitszeit so auf (0 = nur Eisen, 1 = nur Silber).</summary>
public sealed record FoerderungAufteilen(string Betrieb, double Silberanteil) : BetriebsBefehl(Betrieb);

/// <summary>Setzt die Zahl einer Arbeitskraft-Art auf <paramref name="Anzahl"/> (0 = alle entlassen).</summary>
public sealed record PersonalSetzen(string Betrieb, string Arbeitskraft, int Anzahl) : BetriebsBefehl(Betrieb);

/// <summary>Kauft einen Karren dieses Typs für den Betrieb.</summary>
public sealed record KarrenKaufen(string Betrieb, string Typ) : BetriebsBefehl(Betrieb);

/// <summary>
/// Den Karren mit dieser Nummer (ab 0) verkaufen (PR #205): nur am Betrieb, nicht unterwegs; Erlös = Kaufpreis × <c>logistik.karrenVerkaufAnteil</c>.
/// Eine Ladung geht vorher ins Lager (passt sie nicht hinein, wird nicht verkauft), ein vorgemerkter Handelsauftrag verfällt. Vorab:
/// <see cref="Stadtwirtschaft.KarrenVerkaufVerboten"/>.
/// <paramref name="Kennung"/>: genau dieser Karren (<see cref="Wirtschaft.Karren.Kennung"/>) oder Ablehnung; die Nummer zählt dann nicht. Null: die Nummer gilt.
/// <paramref name="Mindesterloes"/>: der angezeigte Erlös (<see cref="Stadtwirtschaft.KarrenErloes(Karren)"/>); bringt der Karren weniger, wird nicht verkauft.
/// </summary>
public sealed record KarrenVerkaufen(string Betrieb, int Karren, int? Kennung = null, double? Mindesterloes = null) : BetriebsBefehl(Betrieb);

/// <summary>Der Karren mit dieser Nummer (ab 0) fährt künftig mit dieser Eskorte.</summary>
public sealed record EskorteWaehlen(string Betrieb, int Karren, string Eskorte, int? Kennung = null) : BetriebsBefehl(Betrieb);

/// <summary>Darf der Karren mit dieser Nummer nachts ins Umland fahren?</summary>
public sealed record NachtfahrtErlauben(string Betrieb, int Karren, bool Erlaubt, int? Kennung = null) : BetriebsBefehl(Betrieb);

/// <summary>Antwort auf einen Befehl: ausgeführt oder abgelehnt – immer mit einem Satz für den Spieler.</summary>
public sealed record Befehlsergebnis(bool Erfolg, string Meldung)
{
    public static Befehlsergebnis Ok(string meldung) => new(true, meldung);
    public static Befehlsergebnis Abgelehnt(string grund) => new(false, grund);
}

/// <summary>Einen Medicus rufen (kostet Gulden): heilt eine gewöhnliche Krankheit sofort, senkt bei der Pest das Sterberisiko.</summary>
public sealed record MedicusRufen(int Person) : Befehl;

/// <summary>Kräuterschnaps vom Markt in die Hausapotheke kaufen.</summary>
public sealed record SchnapsKaufen(int Stueck) : Befehl;

/// <summary>Einem Familienmitglied Kräuterschnaps aus der Hausapotheke geben: heilt leichte Krankheiten, lindert die Pest.</summary>
public sealed record SchnapsGeben(int Person) : Befehl;

/// <summary>Ein weiteres Handwerk erlernen (Lehrgeld und Aktionspunkte) – erst dann darf man dessen Werkstätten erwerben.</summary>
public sealed record BerufErlernen(string Beruf) : Befehl;

/// <summary>Die Meisterprüfung für den nächsten Grad in diesem Beruf ablegen (genug Erfahrung, Gebühr und Aktionspunkte).</summary>
public sealed record MeisterpruefungAblegen(string Beruf) : Befehl;

/// <summary>In einer fremden Kirche Ablass kaufen: Eine eigene Tat verfällt sofort, mit allen Beweisen dafür.</summary>
public sealed record AblassKaufen(string Kirche) : Befehl;

/// <summary>
/// Der Prediger verrät, was er in der Beichte über dieses Haus gehört hat: Beweise und Geheimnisse (Teil 3c) – aber selbst ein Vergehen.
/// Gegen einen Ratsherrn ist <paramref name="Haus"/> seine Kennung („R:Ulrich Wendelstein“, nur Geheimnisse).
/// </summary>
public sealed record BeichtgeheimnisBrechen(string Haus) : Befehl;

/// <summary>Das Oberhaupt liest eine Lehrschrift (aus dem Lager oder vom Markt): +½ Stern bis 3 Sterne, einmal je Jahr, 1 AP.</summary>
public sealed record LehrschriftLesen(Dynastie.Talent Talent) : Befehl;

/// <summary>Eine Hetzschrift gegen ein Haus verbreiten: dessen Ansehen sinkt bis Ende nächsten Jahres – Vergehen Verleumdung.</summary>
public sealed record HetzschriftVerbreiten(string Haus) : Befehl;

/// <summary>Die eigenen Diebe steigen heute Nacht in diesen Betrieb ein (Beute ins eigene Lager).</summary>
public sealed record Einbrechen(string Haus, string Betrieb) : Befehl;

/// <summary>Die eigenen Diebe spähen heute Nacht dieses Haus aus: Beweise für seine Taten.</summary>
public sealed record Auskundschaften(string Haus) : Befehl;

/// <summary>Schutzgeld von einem Haus verlangen (ab Unterschlupf) – wer nicht zahlt, dem brennt ein Betrieb.</summary>
public sealed record SchutzgeldFordern(string Haus, double Betrag) : Befehl;

/// <summary>Heute Nacht einen Angehörigen (Nummer der Person) verschleppen und Lösegeld fordern (ab Diebesgilde).</summary>
public sealed record Entfuehren(string Haus, int Person, double Betrag) : Befehl;

/// <summary>Auf eine Forderung von Dieben antworten: Schutzgeld oder Lösegeld zahlen – oder nicht.</summary>
public sealed record DiebesforderungBeantworten(string Dieb, Gauner.Diebesbriefart Art, bool Zahlen) : Befehl;

/// <summary>
/// Eine offene Entscheidung beantworten (Benachrichtigungen Stufe 3, 0 AP): <paramref name="Nummer"/> aus
/// <see cref="Entscheidungen.Entscheidungswesen.Offen"/>, <paramref name="Wahl"/> = Index in <see cref="Entscheidungen.Entscheidungswesen.Wahlen"/>
/// (Erpresserbrief, Schutzgeld, Lösegeld: 0 Zahlen, 1 Ablehnen) oder <see cref="Entscheidungen.Entscheidungswesen.Voreinstellungswahl"/> (−1) für die
/// Voreinstellung, wie sie beim Ausführen gilt. Wirkt über den bestehenden Befehl mit dessen Prüfungen; schlägt er fehl, bleibt die Frage offen.
/// </summary>
public sealed record EntscheidungTreffen(int Nummer, int Wahl) : Befehl;

/// <summary>Die eigene Wache durchsucht dieses Haus: Beweise für seine Taten, Diebesgut wird beschlagnahmt.</summary>
public sealed record Razzia(string Haus) : Befehl;

/// <summary>Für heute Abend einen Barden in die Schänke holen (Gulden, keine AP): mehr Gäste, höhere Zeche, doppelte Stammtisch-Gunst.</summary>
public sealed record BardeEinladen(string Betrieb) : BetriebsBefehl(Betrieb);

/// <summary>Einen Würfeltisch im Wirtshaus aufstellen oder abbauen (ab Stufe 2): Geld je Gast, aber weniger Ansehen.</summary>
public sealed record WuerfeltischAufstellen(string Betrieb, bool Aufstellen) : BetriebsBefehl(Betrieb);

/// <summary>Die Werkstatt am Platz zur nächsten Stufe ausbauen (Gulden, Meistergrad; ein halber Tag Umbau).</summary>
public sealed record BetriebAusbauen(string Betrieb) : BetriebsBefehl(Betrieb);

/// <summary>
/// Den Betrieb verkaufen – eine Werkstatt bringt 75 % ihres Werts, eine Umlandpacht wird gekündigt.
/// Personal, Wächter und Karren gehen mit, die Lagerware wird zum Marktpreis −20 % mitverkauft.
/// Danach ist der Betrieb wieder eine freie Liegenschaft (mit seiner Stufe). Vorab: <see cref="Stadtwirtschaft.VerkaufVorschau"/>.
/// </summary>
public sealed record BetriebVerkaufen(string Betrieb) : BetriebsBefehl(Betrieb);

/// <summary>Geldleiher: Bargeld in die Kasse legen – die Schreiber verleihen es an Stadtkunden.</summary>
public sealed record KasseEinlegen(string Betrieb, double Betrag) : BetriebsBefehl(Betrieb);

/// <summary>Geldleiher: Geld aus der Kasse zurück ins Bargeld nehmen.</summary>
public sealed record KasseAbheben(string Betrieb, double Betrag) : BetriebsBefehl(Betrieb);

/// <summary>Geldleiher: Zins je Jahr für Kredite an Häuser (gilt für neue Kredite).</summary>
public sealed record ZinsSetzen(string Betrieb, double Satz) : BetriebsBefehl(Betrieb);

/// <summary>Bei einem Geldleiher Geld leihen.</summary>
public sealed record KreditAufnehmen(string Geldleiher, double Betrag, int Jahre) : Befehl;

/// <summary>Den eigenen Kredit ganz zurückzahlen (Rest und aufgelaufene Zinsen).</summary>
public sealed record KreditTilgen : Befehl;

/// <summary>Einem Heiratskandidaten Moschusduft schenken: Zuneigung über das Jahreslimit hinaus (einmal im Jahr je Kandidat).</summary>
public sealed record MoschusSchenken(int Kandidat) : Befehl;

/// <summary>Einem Ratsherrn Moschusduft schenken: Gunst ohne Bestechungsspur (einmal im Jahr je Ratsherr).</summary>
public sealed record MoschusRatsherr(string Ratsherr) : Befehl;

/// <summary>Die Blume der Zwietracht: Ein Ratsherr verliert Gunst für ein anderes Haus – eine Intrige.</summary>
public sealed record ZwietrachtSaeen(string Ratsherr, string Haus) : Befehl;

/// <summary>Heiligenduft in der Kirche stiften: mehr Ansehen bis Ende des nächsten Jahres.</summary>
public sealed record HeiligenduftStiften : Befehl;

/// <summary>Heute Nacht das Oberhaupt eines anderen Hauses mit einem Giftdolch oder Schattendolch vergiften (nicht mit dem Dolch des Schmieds).</summary>
public sealed record Giftanschlag(string Haus, string Dolch) : Befehl;

/// <summary>Einer vergifteten Person Gegengift geben (aus dem eigenen Lager oder vom Markt).</summary>
public sealed record GegengiftGeben(int Person) : Befehl;

/// <summary>Das ganze Haus wechselt die Konfession (für Heiden: die Taufe). Kostet eine Gebühr und für eine Weile Ansehen.</summary>
public sealed record Konvertieren(Glaube.Konfession Ziel) : Befehl;

/// <summary>Prediger: eine Bekehrungspredigt in der eigenen Kirche – mehr Gläubige der eigenen Konfession, Gunst bei Glaubensbrüdern im Rat.</summary>
public sealed record Bekehrungspredigt : Befehl;

/// <summary>Im Rat einen Stadtglauben beantragen (null = Glaubensfreiheit).</summary>
public sealed record StadtglaubeBeantragen(Reichsgilde.Core.Glaube.Konfession? Glaube) : Befehl;

/// <summary>Stimme zum vorliegenden Antrag auf einen Stadtglauben festlegen: true dafür, false dagegen, null Enthaltung (frei, bis zur Ratssitzung änderbar).</summary>
public sealed record StadtglaubeStimme(bool? Ja) : Befehl;

/// <summary>
/// Bewerbung um das Amt des Dompredigers (nur mit eigener Kirche und dem Stadtglauben; wenn das Amt frei ist oder im letzten Amtsjahr).
/// Der Rat wählt am Jahresende. Prüfung vorab: <see cref="Kirche.Domamt.BewerbenVerboten"/>.
/// </summary>
public sealed record DomBewerben : Befehl;

/// <summary>
/// Stimme bei der Wahl des Dompredigers festlegen (frei, bis zur Ratssitzung änderbar): der Hausname eines Kandidaten aus
/// <see cref="Kirche.Domamt.Kandidaten"/>; null nimmt die Stimme zurück – dann gilt die Vorgabe (der bisherige Inhaber).
/// </summary>
public sealed record DomStimme(string? Kandidat) : Befehl;

/// <summary>
/// Handel von Hand: Der Karren Nr. <paramref name="Karren"/> (0 = erster) lädt die Verkaufsware aus dem Lager, fährt zum Markt,
/// verkauft sie und kauft die Einkäufe (Marktpreis + Händlerspanne, jedes Stück hebt den Preis). Nur wenn er am Betrieb
/// wartet und der Markt bei seiner Ankunft offen hat.
/// </summary>
public sealed record Handelsauftrag(string Betrieb, int Karren, IReadOnlyDictionary<string, int> Verkauf, IReadOnlyDictionary<string, int> Kauf, int? Kennung = null)
    : BetriebsBefehl(Betrieb);

/// <summary>Den vorgemerkten Handelsauftrag eines Karrens verwerfen (frei).</summary>
public sealed record HandelsauftragVerwerfen(string Betrieb, int Karren, int? Kennung = null) : BetriebsBefehl(Betrieb);

/// <summary>Eine Ware im Lager zurückhalten: Der Karren verkauft sie nicht von selbst (frei).</summary>
public sealed record WareZurueckhalten(string Betrieb, string Ware, bool Zurueckhalten) : BetriebsBefehl(Betrieb);

// ── Karren selbst fahren (Nutzer 23.11.2026, wie in der „Gilde 1“) ─────────

/// <summary>
/// Ein Befehl an Karren, die der Spieler selbst fährt (<see cref="Stadtwirtschaft.FaehrtAutomatisch"/> ist für sie falsch). Kostet keine
/// Aktionspunkte, geht aber nicht aus dem Kerker. <paramref name="Betrieb"/> ist der Heimatbetrieb der Karren, die Nummern zählen ab 0.
/// Nennt ein Befehl die Kennung (bzw. Kennungen, <see cref="Karren.Kennung"/>), meint er genau diese Karren, oder er wird abgelehnt; die Nummern zählen dann nicht.
/// </summary>
public abstract record KarrenFahrbefehl(string Betrieb) : BetriebsBefehl(Betrieb);

/// <summary>
/// Einen oder mehrere stehende Karren eines Betriebs losschicken: zum Markt (<paramref name="ZielBetrieb"/> null) oder zu einem eigenen Betrieb
/// derselben Stadt (sein Name; der Heimatbetrieb ist „zurück“). Jede Fahrt einzeln; gehandelt und abgeladen wird erst am Ziel, auf Befehl.
/// <paramref name="Eskorte"/>: wenn gesetzt, die Eskortenstufe ab dieser Fahrt (wie <see cref="EskorteWaehlen"/>).
/// </summary>
/// <paramref name="Hafen"/>: Ziel ist der Hafen statt des Marktplatzes (K4; nur mit <paramref name="ZielBetrieb"/> null; fehlt in älteren Protokollen: false).
public sealed record KarrenLosschicken(string Betrieb, IReadOnlyList<int> Karren, string? ZielBetrieb, string? Eskorte = null, bool Hafen = false,
    IReadOnlyList<int>? Kennungen = null) : KarrenFahrbefehl(Betrieb);

/// <summary>Stehende Karren zurück zu ihrem Heimatbetrieb schicken (wie <see cref="KarrenLosschicken"/> mit dem Heimatbetrieb als Ziel).</summary>
public sealed record KarrenZurueck(string Betrieb, IReadOnlyList<int> Karren, string? Eskorte = null, IReadOnlyList<int>? Kennungen = null) : KarrenFahrbefehl(Betrieb);

/// <summary>Waren aus dem Lager des Betriebs, an dem der Karren steht (ein eigener), auf den Karren laden – so viel, wie seine Ladeflächen fassen.</summary>
public sealed record KarrenBeladen(string Betrieb, int Karren, IReadOnlyDictionary<string, int> Waren, int? Kennung = null) : KarrenFahrbefehl(Betrieb);

/// <summary>
/// Ladung ins Lager des Betriebs abladen, an dem der Karren steht (ein eigener): <paramref name="Waren"/> null = alles abladen. Je Ware nur so viel, wie ins
/// Lager passt; der Rest bleibt auf dem Karren (KF-10, Nutzer 26.12.2026).
/// </summary>
public sealed record KarrenAbladen(string Betrieb, int Karren, IReadOnlyDictionary<string, int>? Waren = null, int? Kennung = null) : KarrenFahrbefehl(Betrieb);

/// <summary>
/// Am Markt handeln: Ladung verkaufen (<paramref name="Verkauf"/>, wie der Verwalter zum Marktpreis mit Verhandeln und Steuer) und Waren für die
/// Ladung kaufen (<paramref name="Kauf"/>, zum reinen Marktpreis wie der Verwalter, ohne Händlerspanne (Nutzer 24.11.2026)). Nur wenn der Karren am Markt steht und der Markt offen hat.
/// <paramref name="Mindesterloes"/> und <paramref name="Hoechstkosten"/>: die bestätigten Beträge für den ganzen Verkauf (<see cref="Stadtwirtschaft.KarrenHandelBarerloes"/>)
/// bzw. Einkauf (<see cref="Stadtwirtschaft.KarrenKaufpreis"/>); ist der Preis inzwischen schlechter, geschieht nichts. Null: Es gilt der Preis von jetzt.
/// </summary>
public sealed record KarrenHandeln(string Betrieb, int Karren, IReadOnlyDictionary<string, int> Verkauf, IReadOnlyDictionary<string, int> Kauf,
    int? Kennung = null, double? Mindesterloes = null, double? Hoechstkosten = null)
    : KarrenFahrbefehl(Betrieb);

// ── Schiffshandel (PR #199) ─────────────────────────────────────────────────

/// <summary>Ein Befehl des Schiffshandels (Schiffe gehören dem Haus, nicht einem Betrieb) – siehe <see cref="Schiffahrt"/>.</summary>
public abstract record SchiffahrtBefehl : Befehl;

/// <summary>
/// Am Hafen ein Schiff kaufen (Investition; Unterhalt zum Jahresende). <paramref name="Hafen"/>: Kennung des Hafens der Karte, "" = der erste;
/// <paramref name="Typ"/>: Schiffstyp, "" = der erste. Vorab: <see cref="Schiffahrt.KaufVerboten"/>.
/// </summary>
public sealed record SchiffKaufen(string Hafen = "", string Typ = "") : SchiffahrtBefehl;

/// <summary>Ein eigenes Schiff am Kai verkaufen (<c>schiffshandel.verkaufAnteil</c> des Kaufpreises).</summary>
public sealed record SchiffVerkaufen(string Schiff) : SchiffahrtBefehl;

/// <summary>
/// Einem Schiff am Kai einen Auftrag geben: ferne Stadt <paramref name="Ziel"/>, Hinfracht (dort verkaufen) und Rückfracht (dort kaufen).
/// Mit <paramref name="Betrieb"/> kommt die Hinfracht aus dessen Lager und die Rückfracht geht hinein; ohne wird am Markt gekauft und verkauft.
/// <paramref name="Wiederholen"/>: nach der Rückkehr mit demselben Auftrag wieder losfahren. Vorab: <see cref="Schiffahrt.AuftragVerboten"/>,
/// Gewinn: <see cref="Kalkulation.Schiffsfahrt"/>.
/// </summary>
public sealed record SchiffsauftragErteilen(
    string Schiff, string Ziel, IReadOnlyDictionary<string, int> Hinfracht, IReadOnlyDictionary<string, int> Rueckfracht,
    string? Betrieb = null, bool Wiederholen = false) : SchiffahrtBefehl;

/// <summary>Einen wiederkehrenden Auftrag beenden: Das Schiff bleibt nach der laufenden Fahrt am Kai.</summary>
public sealed record SchiffsauftragBeenden(string Schiff) : SchiffahrtBefehl;

/// <summary>Das Geleit eines Schiffs wählen (Stufen wie bei den Karren, <c>logistik.eskorten</c>; Kosten × <c>schiffshandel.geleitFaktor</c>).</summary>
public sealed record SchiffGeleitWaehlen(string Schiff, string Geleit) : SchiffahrtBefehl;

// ── Stadtkasse, Anträge und Ämter (PR #200) ─────────────────────────────────

/// <summary>
/// Im Rat einen neuen Steuersatz beantragen (ganze Prozent, <c>politik.kasse.steuerMin</c> bis <c>steuerMax</c>). Der Kämmerer zahlt dafür
/// keine Aktionspunkte. Vorab: <see cref="Politik.Ratsantraege.BeantragenVerboten"/> und <see cref="Politik.Ratsantraege.Prognose"/>.
/// </summary>
public sealed record SteuersatzBeantragen(int Prozent) : Befehl;

/// <summary>Im Rat ein Bauvorhaben der Stadt beantragen (Kennung aus <c>politik.bauvorhaben</c>) – nur, wenn die Stadtkasse es deckt.</summary>
public sealed record BauvorhabenBeantragen(string Kennung) : Befehl;

/// <summary>Im Rat ein Fest für das nächste Jahr beantragen – nur, wenn die Stadtkasse es deckt.</summary>
public sealed record FestBeantragen : Befehl;

/// <summary>Stimme zum vorliegenden Antrag zu Steuer, Bau oder Fest festlegen: true dafür, false dagegen, null Enthaltung (bis zur Sitzung änderbar).</summary>
public sealed record RatsantragStimme(Politik.Antragsart Art, bool? Ja) : Befehl;

/// <summary>
/// Stimme zum vorliegenden Antrag „Weg pflastern“: true dafür, false dagegen, null Enthaltung. Nur in der laufenden Ratssitzung
/// (<see cref="Politik.Ratssitzung"/>) – vorher enthält sich das Haus.
/// </summary>
public sealed record PflasterStimme(bool? Ja) : Befehl;

/// <summary>Stadtrichter im Vorsitz: Die Buße dieses Verfahrens fällt um <paramref name="Prozent"/> höher (+) oder niedriger (−) aus (±25 %, 0 = gewöhnlich).</summary>
public sealed record StrafmassSetzen(string Anklaeger, string Beklagter, int Prozent) : Befehl;

/// <summary>Stadthauptmann: Die Streife geht vor allem in diesem Viertel (doppelter Schutz) – null: gleichmäßig über die Stadt.</summary>
public sealed record StreifeVerlegen(Politik.Stadtviertel? Viertel) : Befehl;

/// <summary>Gefängniswärter: Das Oberhaupt dieses Hauses kommt gegen Kaution vorzeitig aus dem Kerker (das Geld bekommt der Wärter).</summary>
public sealed record GefangenenFreilassen(string Haus) : Befehl;
