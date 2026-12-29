using System.Numerics;

namespace Reichsgilde;

/// <summary>
/// Ausholen an engen Straßenecken (Darstellung, 21.12.2026, Nutzer KW-2: „Das Pferd holt aus, wenn Platz ist“), nur Rechnung ohne Godot (<c>WegbogenTests</c>).
/// Ein Gespann mit rollenden Rädern (<see cref="Gespannlauf"/>) kann den Zugpunkt nur auf Bögen führen, deren Halbmesser mindestens
/// Deichsel / sin(<see cref="Gespannlauf.KnickMax"/>) ist (rund 8 m); in engeren Ecken wird der Knick begrenzt und die Achse rutscht seitlich (Querdrift).
/// <see cref="Ausholen"/> ersetzt so eine Ecke des Wegs durch einen Kreisbogen mit diesem Halbmesser, der die beiden geraden Wegstücke berührt,
/// wenn der Streifen entlang des neuen Bogens frei ist (Mauern, Tore, Häuser). Sonst bleibt der Weg, wie er ist.
/// </summary>
internal static class Wegbogen
{
    /// <summary>Kleinster Zugpunkthalbmesser ohne Querdrift (Meter), mit etwas Reserve.</summary>
    internal static float KleinsterHalbmesser(Gespannlauf g) =>
        (float)(g.Deichsel / Math.Sin(Math.Min(g.KnickMax, 60 * Math.PI / 180)) * 1.05);

    /// <summary>
    /// Ersetzt enge Ecken (örtlicher Halbmesser unter <paramref name="rmin"/>, Drehung mindestens 12 Grad, höchstens 150 Grad) durch Bögen mit <paramref name="rmin"/>.
    /// <paramref name="frei"/> fragt, ob der Streifen um einen Punkt (Zugpunkt des Wegs, Meter Halbbreite) frei ist; die Ecke bleibt, wenn der neue Bogen nirgends frei ist.
    /// </summary>
    internal static Vector2[] Ausholen(IReadOnlyList<Vector2> weg, float rmin, Func<Vector2, float, bool> frei) => Zuletzt(AusholenSchritte(weg, rmin, frei));

    /// <summary>Führt eine der Rechnungen in Schritten zu Ende: Sie gibt nach jedem kurzen Schritt null und zuletzt den Weg.</summary>
    internal static T Zuletzt<T>(IEnumerable<T?> schritte) where T : class => schritte.Last()!;

    /// <summary>Wie <see cref="Ausholen"/>, Ecke für Ecke.</summary>
    internal static IEnumerable<Vector2[]?> AusholenSchritte(IReadOnlyList<Vector2> weg, float rmin, Func<Vector2, float, bool> frei)
    {
        if (weg.Count < 3) { yield return weg.ToArray(); yield break; }
        const float Schritt = 0.5f;
        var p = Gleichmaessig(weg, Schritt);
        int n = p.Count;
        if (n < 12) { yield return weg.ToArray(); yield break; }
        // Kurs und Halbmesser je Probe (Fenster 2 m vor und zurück)
        var halb = (int)MathF.Round(2f / Schritt);
        var kruemm = new float[n];
        for (int i = halb; i < n - halb; i++)
        {
            var a = p[i] - p[i - halb];
            var b = p[i + halb] - p[i];
            float w = MathF.Abs(Winkel(a, b));
            kruemm[i] = w / (halb * Schritt); // Richtungsänderung zwischen zwei Sehnen im Abstand von halb * Schritt
        }
        var ergebnis = new List<Vector2>();
        int naechster = 0;
        Vorige? vorige = null;
        for (int i = halb; i < n - halb;)
        {
            if (kruemm[i] * rmin <= 1) { i++; continue; }
            yield return null;
            // Lauf enger Probestellen (kleine Lücken zusammenfassen)
            int a0 = i, b0 = i;
            for (int j = i; j < n - halb && j <= b0 + 4; j++)
                if (kruemm[j] * rmin > 1) b0 = j;
            i = b0 + 1;
            if (Finden(p, a0, b0, Schritt) is not { } ecke) continue;
            var ersatz = Ersetzen(p, [(ecke, a0, b0)], rmin, Schritt, frei);
            if (ersatz is null) continue;
            var (von, bis, bogen) = ersatz.Value;
            if (von < naechster)
            {
                // Zwei Ecken dicht hintereinander (die Bögen mit rmin passen nicht zwischen beide): beide zusammen mit dem größten Halbmesser ausholen,
                // der auf das gerade Stück dazwischen passt, statt die zweite Ecke scharf stehen zu lassen (dort schlüge der Knick an und die Achse rutschte quer).
                if (vorige is not { } v) continue;
                // Richtungen beider Ecken nur bis zur jeweils anderen gemessen: sonst läse das 6-m-Fenster die Nachbarecke mit (Zickzack bei Versatz)
                if (Finden(p, v.A0, v.B0, Schritt, nachMax: a0) is not { } e1 || Finden(p, a0, b0, Schritt, vorMin: v.B0) is not { } e2) continue;
                (v, ecke) = (v with { Ecke = e1 }, e2);
                var platz = Vector2.Distance(v.Ecke.Punkt, ecke.Punkt) * 0.98f;
                var r = MathF.Min(rmin, platz / (MathF.Tan(v.Ecke.Theta / 2) + MathF.Tan(ecke.Theta / 2)));
                if (r < 1f || Ersetzen(p, [(v.Ecke, v.A0, v.B0), (ecke, a0, b0)], r, Schritt, frei) is not { } doppelt || doppelt.Von < v.Naechster) continue;
                ergebnis.RemoveRange(v.Zaehler, ergebnis.Count - v.Zaehler);
                (von, bis, bogen) = doppelt;
                naechster = v.Naechster;
                vorige = null;
            }
            else vorige = new Vorige(ecke, a0, b0, ergebnis.Count, naechster);
            for (int k = naechster; k < von; k++) ergebnis.Add(p[k]);
            ergebnis.AddRange(bogen);
            naechster = bis;
        }
        if (naechster == 0) { yield return weg.ToArray(); yield break; }
        for (int k = naechster; k < n; k++) ergebnis.Add(p[k]);
        yield return ergebnis.ToArray();
    }

    /// <summary>Halbmesser (Meter), mit denen <see cref="Hofbogen"/> es der Reihe nach versucht: 9 m rollt jedes Gespann ohne Querdrift, enger nur, wenn sonst kein Platz ist.</summary>
    internal static readonly float[] HofHalbmesser = [9f, 8f, 7f, 6f, 5f];

    /// <summary>So weit vom Hof (Meter Weg) darf der Bogen auf die Straße treffen.</summary>
    const float HofWeit = 30f;

    /// <summary>
    /// Die Ecken gleich am Hof (KW-16c, Nutzer 22.12.2026: „die sollen bis zum Haus fahren und dort dann verschwinden“): Vom Hofanker führt der Weg des Kerns wenige Meter
    /// zur Mitte des Vorplatzes, dort im rechten Winkel zur Straße und wieder im rechten Winkel auf sie. Diese Ecken kann kein Gespann fahren, und für
    /// <see cref="Ausholen"/> ist das gerade Stück dazwischen zu kurz. Statt ihrer fährt der Wagen einen Kreisbogen, der die Straße berührt, und wo nötig ein gerades
    /// Stück bis genau auf den Anker (heim gelesen: er biegt schräg von der Straße vor das Haus). Gewählt wird der größte Halbmesser und darin der kürzeste Bogen, für den
    /// <paramref name="frei"/> den neuen Weg bejaht. Ohne scharfe Ecke am Hof oder ohne freien Bogen bleibt der Weg, wie er ist.
    /// </summary>
    internal static Vector2[] Hofbogen(Vector2[] weg, Func<Vector2[], bool> frei) => Zuletzt(HofbogenSchritte(weg, frei));

    /// <summary>Wie <see cref="Hofbogen"/>, eine Probe je Schritt: Wo kein Bogen passt, laufen alle durch (rund 170).</summary>
    internal static IEnumerable<Vector2[]?> HofbogenSchritte(Vector2[] weg, Func<Vector2[], bool> frei)
    {
        if (weg.Length < 3 || !ScharfAmHof(weg)) { yield return weg; yield break; }
        const float Schritt = 0.5f;
        var p = Gleichmaessig(weg, Schritt);
        var anker = p[0];
        foreach (var r in HofHalbmesser)
            for (var i = 2; i < p.Count - 4 && i * Schritt <= HofWeit; i++)
            {
                var (s, heim) = (p[i], p[i - 1] - p[i + 1]);
                if (heim.LengthSquared() < 1e-6f) continue;
                heim = Vector2.Normalize(heim);
                // Anker im Bild dessen, der auf der Straße heimfährt: voraus und zur Seite; der Kreis berührt die Straße in s
                var ab = anker - s;
                var voraus = Vector2.Dot(ab, heim);
                var quer = heim.X * ab.Y - heim.Y * ab.X;
                var seite = quer >= 0 ? 1f : -1f;
                quer = Math.Abs(quer);
                var d = MathF.Sqrt(voraus * voraus + (r - quer) * (r - quer));
                if (voraus <= 0 || d < r) continue; // so nah kommt er mit diesem Halbmesser nicht auf den Anker
                var winkel = MathF.Atan2(voraus, r - quer) - MathF.Acos(r / d);
                if (winkel is < 0 or > 1.9f) continue;
                var mitte = s + new Vector2(-heim.Y, heim.X) * (seite * r);
                var bogen = new List<Vector2>();
                var m = Math.Max(1, (int)MathF.Ceiling(r * winkel / Schritt));
                for (var k = 1; k <= m; k++)
                {
                    var w = seite * winkel * k / m;
                    var (c, sn) = (MathF.Cos(w), MathF.Sin(w));
                    var a = s - mitte;
                    bogen.Add(mitte + new Vector2(a.X * c - a.Y * sn, a.X * sn + a.Y * c));
                }
                if (Vector2.Distance(bogen[^1], anker) < 0.05f) bogen.RemoveAt(bogen.Count - 1);
                bogen.Add(anker);
                bogen.Reverse();
                bogen.AddRange(p.Skip(i));
                var neu = bogen.ToArray();
                if (!ScharfAmHof(neu) && !Verdeckt(weg, neu) && frei(neu)) { yield return neu; yield break; }
                yield return null;
            }
        yield return weg;
    }

    /// <summary>
    /// Ein Hof dicht hinter einem Stadttor (Neusser Straße, 24.12.2026): Am Anker stünde das halbe Gespann noch in der Durchfahrt, während es verschwindet oder erscheint.
    /// Dort endet und beginnt der Weg stattdessen auf der Straße am Haus entlang, so weit hinter dem Tor, dass die ganze Länge des größten Wagens davor steht
    /// (dazu <see cref="TorLuft"/> Meter: Beim Einblenden rollt er schon). Streift er auf der Rechtsspur eine Torseite oder das Haus, rückt der Weg
    /// ab der Stadtseite des Tors quer. Steht kein Wagen im Tor oder findet sich kein Platz, bleibt der Weg, wie er ist.
    /// Am Eigelsteintor ist für beide Richtungen zusammen kein ganz freier Weg (Tor 5 m breit, die Hausecke ragt davor): Dann gilt der, der am wenigsten
    /// streift (höchstens <see cref="Torstreifen"/> Meter).
    /// </summary>
    /// <remarks>Die Suche fährt bis zu 169 Querstufen zur Probe (rund 100 ms). <paramref name="merker"/> merkt je Hof und Richtung die gefundene und probiert sie zuerst.</remarks>
    /// <param name="weg">Der Weg mit Bögen, ab dem Hof.</param>
    /// <param name="vorher">Der Weg ohne Hofbogen; er führt am Haus vorbei auf der Straße und zuletzt im Haken zum Anker.</param>
    /// <param name="tore">Durchfahrten der Stadttore (<see cref="Durchfahrten"/>).</param>
    /// <param name="tiefe">Wie tief (Meter) ein Wagen auf so vielen Metern des Weges ab dem Hof in ein Hindernis ragt (<see cref="Hoftiefe"/>); ab der Grenze (dritter Wert) darf sie abbrechen.</param>
    internal static Vector2[] VorDemTor(Vector2[] weg, Vector2[] vorher, float spur, IReadOnlyList<Marktflaeche.Rechteck> tore, Func<Vector2[], float, float, float> tiefe, Tormerker? merker = null, bool ankunft = false) =>
        Zuletzt(VorDemTorSchritte(weg, vorher, spur, tore, tiefe, merker, ankunft));

    /// <summary>Wie <see cref="VorDemTor"/>, eine Lage je Schritt.</summary>
    internal static IEnumerable<Vector2[]?> VorDemTorSchritte(Vector2[] weg, Vector2[] vorher, float spur, IReadOnlyList<Marktflaeche.Rechteck> tore, Func<Vector2[], float, float, float> tiefe, Tormerker? merker = null, bool ankunft = false)
    {
        if (Torsuche.Fuer(weg, vorher, spur, tore, tiefe) is not { } suche) { yield return weg; yield break; }
        yield return null;
        if (merker?.Gemerkt(suche, ankunft) is { } bekannt) { yield return bekannt; yield break; }
        while (!suche.Weiter()) yield return null;
        merker?.Merken(suche, ankunft);
        yield return suche.Ergebnis;
    }

    /// <summary>
    /// Die Suche nach dem Weg vor dem Tor, Lage für Lage (<see cref="Weiter"/>), damit sie sich auf mehrere Bilder verteilen lässt. Zuerst kommt das kleinste Rücken; es gilt die erste
    /// freie Lage, sonst die, die am wenigsten streift.
    /// </summary>
    internal sealed class Torsuche
    {
        const float Schritt = 0.5f;
        readonly Vector2[] _weg;
        readonly List<Vector2> _p;
        readonly int _ab;
        readonly Vector2 _hinaus, _rechts;
        readonly float _spur;
        readonly IReadOnlyList<Marktflaeche.Rechteck> _tore;
        readonly Func<Vector2[], float, float, float> _tiefe;
        static readonly (int Tor, int Haus)[] Stufen = Enumerable.Range(-Querstufen, 2 * Querstufen + 1).SelectMany(a => Enumerable.Range(-Querstufen, 2 * Querstufen + 1).Select(b => (Tor: a, Haus: b)))
            .OrderBy(q => Math.Abs(q.Tor) + Math.Abs(q.Haus) + Math.Abs(q.Tor - q.Haus)).ToArray();
        int _stufe, _weiter;
        float _wenig = Torstreifen;

        /// <summary>Eine Lage: Querstufe am Tor und am Haus, so viele halbe Meter weiter hinaus, und wie tief der Wagen dort noch streift.</summary>
        internal readonly record struct Lage(int Tor, int Haus, int Weiter, float Tief);

        /// <summary>Die beste Lage bisher; null: Der Weg bleibt, wie er ist.</summary>
        internal Lage? Beste { get; private set; }

        /// <summary>Wo der Haken zum Hof in die Straße mündet, und die Richtung von dort zum Tor hinaus.</summary>
        internal (Vector2 Ort, Vector2 Hinaus) Muendung => (_p[_ab], _hinaus);

        /// <summary>Der Weg nach dem Stand der Suche.</summary>
        internal Vector2[] Ergebnis => Beste is { } b && Strasse(b, _p.Count) is var (neu, _, _) ? neu : _weg;

        Torsuche(Vector2[] weg, List<Vector2> p, int ab, float spur, IReadOnlyList<Marktflaeche.Rechteck> tore, Func<Vector2[], float, float, float> tiefe)
        {
            (_weg, _p, _ab, _spur, _tore, _tiefe) = (weg, p, ab, spur, tore, tiefe);
            _hinaus = Vector2.Normalize(p[ab] - p[ab + 4]);
            _rechts = new Vector2(-_hinaus.Y, _hinaus.X);
        }

        /// <summary>Null: Am Hof steht kein Wagen im Tor, oder der Weg mündet nicht in eine gerade Straße.</summary>
        internal static Torsuche? Fuer(Vector2[] weg, Vector2[] vorher, float spur, IReadOnlyList<Marktflaeche.Rechteck> tore, Func<Vector2[], float, float, float> tiefe)
        {
            if (tore.Count == 0 || weg.Length < 3 || vorher.Length < 4 || HofFrei(weg, spur, tore, 0f)) return null;
            // Wo der Haken zum Anker in die Straße mündet: ab hier 5 m weit geradeaus
            var p = Gleichmaessig(vorher, Schritt);
            var ab = 0;
            while (ab + 10 < p.Count && ab * Schritt < HofWeit && !Gerade(p, ab, 10)) ab++;
            return ab == 0 || ab + 10 >= p.Count || ab * Schritt >= HofWeit ? null : new(weg, p, ab, spur, tore, tiefe);
        }

        /// <summary>Prüft die nächste Lage; wahr, wenn die Suche fertig ist.</summary>
        internal bool Weiter()
        {
            if (_stufe >= Stufen.Length) return true;
            var (tor, haus) = Stufen[_stufe];
            if (Pruefen(new(tor, haus, _weiter, 0f), _wenig, out var ohneTor) is { } streift)
            {
                if (streift < _wenig || streift <= 0f) (Beste, _wenig) = (new(tor, haus, _weiter, streift), streift);
                if (streift <= 0f) _stufe = Stufen.Length;
                else (_stufe, _weiter) = (_stufe + 1, 0); // noch weiter hinaus wird es am Tor nicht freier
            }
            else if (ohneTor) (Beste, _stufe) = (null, Stufen.Length);
            else if (++_weiter * Schritt > HofWeit / 2) (_stufe, _weiter) = (_stufe + 1, 0);
            return _stufe >= Stufen.Length;
        }

        /// <summary>Wie tief (Meter) der Wagen in dieser Lage streift (ab <paramref name="grenze"/> ungenau); null, wenn er nicht mit Luft vor dem Tor steht.</summary>
        internal float? Pruefen(Lage lage, float grenze, out bool ohneTor)
        {
            ohneTor = false;
            // Die Probefahrt braucht nur den Anfang des Weges
            if (Strasse(lage, (int)((HofWeit * 2 + Dahinter) / Schritt)) is not var (neu, tor, drin)) { ohneTor = true; return null; }
            if (tor * Schritt < TorLuft || !HofFrei(neu[(int)(TorLuft / Schritt)..], _spur, _tore, 0f)) return null; // steht mit Luft vor dem Tor
            return _tiefe(neu, drin * Schritt + Abruecken, grenze);
        }

        internal void Uebernehmen(Lage lage) => Beste = lage;

        // Der Weg auf der Straße: am Ausgang des Tors (die Straße knickt dort, das Tor steht schräg zu ihr) und vor dem Haus quer gerückt
        (Vector2[] Weg, int Tor, int Drin)? Strasse(Lage lage, int laenge)
        {
            bool ImTor(Vector2 q) { foreach (var t in _tore) if (t.Abstand(q.X, q.Y) <= 0f) return true; return false; }
            var strasse = new Vector2[lage.Weiter + Math.Min(_p.Count - _ab, laenge)];
            for (var i = 0; i < lage.Weiter; i++) strasse[i] = _p[_ab] + _hinaus * ((lage.Weiter - i) * Schritt);
            for (var i = lage.Weiter; i < strasse.Length; i++) strasse[i] = _p[_ab + i - lage.Weiter];
            var tor = Array.FindIndex(strasse, ImTor);
            if (tor < 0) return null;
            var drin = Array.FindIndex(strasse, tor, q => !ImTor(q)); // die Stadtseite des Tors
            if (drin < 0) return null;
            for (var i = 0; i < drin; i++)
            {
                static float Weich(float t) => t <= 0 ? 0 : t >= 1 ? 1 : t * t * (3 - 2 * t);
                var quer = lage.Tor * Querschritt * Weich((float)(drin - i) / (drin - tor)) + (lage.Haus - lage.Tor) * Querschritt * Weich((tor - i) * Schritt / Abruecken);
                strasse[i] += _rechts * quer;
            }
            return (strasse, tor, drin);
        }
    }

    /// <summary>Die gefundenen Lagen vor den Stadttoren, je Hof und Richtung der Fahrt: Jede weitere Fahrt probiert sie zuerst, statt neu zu suchen.</summary>
    internal sealed class Tormerker
    {
        /// <summary>Um so viel (Meter) darf eine gemerkte Lage auf einem anderen Weg tiefer streifen.</summary>
        const float Spiel = 0.02f;
        readonly List<(Vector2 Ort, Vector2 Hinaus, bool Ankunft, Torsuche.Lage? Lage)> _bekannt = new();

        /// <summary>So viele volle Suchen gab es (für die Messung).</summary>
        internal int Suchen { get; private set; }

        /// <summary>Wo sich nichts fand, darf wieder gesucht werden: Die Stadt hat sich geändert, vielleicht steht dort jetzt nichts mehr im Weg.</summary>
        internal void LeereVergessen() => _bekannt.RemoveAll(b => b.Lage is null);

        /// <summary>Der Weg mit einer gemerkten Lage, wenn sie auch hier frei genug ist.</summary>
        internal Vector2[]? Gemerkt(Torsuche suche, bool ankunft)
        {
            var (ort, hinaus) = suche.Muendung;
            foreach (var b in _bekannt)
            {
                if (b.Ankunft != ankunft || Vector2.Distance(b.Ort, ort) > 1f || Vector2.Dot(b.Hinaus, hinaus) < 0.98f) continue;
                if (b.Lage is not { } lage) return suche.Ergebnis; // dort fand sich nichts: Der Weg bleibt
                if (suche.Pruefen(lage, lage.Tief + Spiel, out _) is not { } tief || tief >= lage.Tief + Spiel) continue;
                suche.Uebernehmen(lage);
                return suche.Ergebnis;
            }
            return null;
        }

        internal void Merken(Torsuche suche, bool ankunft)
        {
            Suchen++;
            _bekannt.Add((suche.Muendung.Ort, suche.Muendung.Hinaus, ankunft, suche.Beste));
        }
    }

    /// <summary>So viele Meter steht der Wagen vor einem Tor, ehe er ein- oder nachdem er ausblendet.</summary>
    internal const float TorLuft = 2f;

    /// <summary>So viele Meter Weg hinter der Prüfstrecke genügen der Probefahrt; der Rest des Weges ändert an ihr nichts.</summary>
    const float Dahinter = 30f;

    /// <summary>In welchen Schritten (Meter) der Weg am Tor und am Haus quer rückt, wie viele es je Seite höchstens sind, und auf so vielen Metern gleitet er vom Tor vor das Haus.</summary>
    const float Querschritt = 0.2f, Abruecken = 4f;
    const int Querstufen = 6;

    /// <summary>Mehr als so tief (Meter) darf der neue Weg am Tor nichts streifen; bisher waren es dort bis 0,54 m.</summary>
    const float Torstreifen = 0.5f;

    static bool Gerade(List<Vector2> p, int ab, int lang)
    {
        var r = p[ab + 1] - p[ab];
        for (var i = ab + 1; i < ab + lang; i++) if (MathF.Abs(Winkel(r, p[i + 1] - p[i])) > 0.17f) return false;
        return true;
    }

    /// <summary>Die Durchfahrten der Stadttore: die Fläche zwischen den beiden Torseiten gleichen Namens (<c>Begehbarkeit</c>).</summary>
    internal static List<Marktflaeche.Rechteck> Durchfahrten(IEnumerable<(string Name, Marktflaeche.Rechteck Flaeche)> umrisse)
    {
        var tore = new List<Marktflaeche.Rechteck>();
        foreach (var paar in umrisse.Where(k => k.Name.StartsWith("Torseite ", StringComparison.Ordinal)).GroupBy(k => k.Name))
        {
            var seiten = paar.Select(k => k.Flaeche).ToList();
            if (seiten.Count != 2) continue;
            var (a, b) = (seiten[0], seiten[1]);
            var halb = MathF.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z)) / 2;
            if (halb > a.HalbU) tore.Add(a with { X = (a.X + b.X) / 2, Z = (a.Z + b.Z) / 2, HalbU = halb }); // mit den Türmen, bis zu ihrer Mitte
        }
        return tore;
    }

    // Die ersten Meter eines Weges (bis zum nächsten Punkt), mit ihrer Länge
    static (Vector2[] Weg, float Laenge) Anfang(Vector2[] weg, float laenge, float bis)
    {
        if (laenge <= bis) return (weg, laenge);
        var (n, l) = (1, 0f);
        while (n < weg.Length && l < bis) { l += Vector2.Distance(weg[n - 1], weg[n]); n++; }
        return n == weg.Length ? (weg, laenge) : (weg[..n], l);
    }

    static float Laenge(Vector2[] weg)
    {
        var laenge = 0f;
        for (var i = 1; i < weg.Length; i++) laenge += Vector2.Distance(weg[i - 1], weg[i]);
        return laenge;
    }

    // Ein Hof dicht am Halt: Der kürzere neue Weg darf keiner Karrenart die ganze Fahrt nehmen, die der alte noch zeigt
    static bool Verdeckt(Vector2[] alt, Vector2[] neu)
    {
        var (a, n) = (Laenge(alt), Laenge(neu));
        foreach (var typ in Karrenblende.Typen)
            foreach (var hin in new[] { true, false })
            {
                var stueck = hin ? Karrenblende.HofHin(typ) : Karrenblende.HofHeim(typ);
                if (Karrenblende.Halt(typ, n) - stueck >= 2f) continue;
                var (von, bis) = Karrenblende.Bereich(alt, a, typ, hin, Karrenblende.Halt(typ, a), (float)Gespann(typ).Deichsel);
                if (bis - von >= 1.9f) return true;
            }
        return false;
    }

    /// <summary>Hat der Weg auf den ersten Metern eine Ecke, wegen der <see cref="Karrenblende.Bereich"/> irgendeine Karrenart nicht am Hof beginnen oder enden ließe?</summary>
    static bool ScharfAmHof(Vector2[] weg)
    {
        var laenge = Laenge(weg);
        foreach (var typ in Karrenblende.Typen)
            foreach (var hin in new[] { true, false })
            {
                var halt = Karrenblende.Halt(typ, laenge);
                var hof = hin ? Karrenblende.HofHin(typ) : Karrenblende.HofHeim(typ);
                if (halt - hof < 2f) continue; // zu kurz für eine Fahrt im Bild
                var (von, bis) = Karrenblende.Bereich(weg, laenge, typ, hin, halt, (float)Gespann(typ).Deichsel);
                if (bis <= von || von > hof + 0.01f) return true;
            }
        return false;
    }

    /// <summary>Das Gespann einer Karrenart mit den Maßen der Modelle (<c>karren.py</c>, wie <c>Stadtansicht.KarrenErzeugen</c>).</summary>
    internal static Gespannlauf Gespann(string typ) => typ switch
    {
        "Handkarren" => new Gespannlauf(2.635, 0, 80, 1.0),
        "Großer Pferdekarren" => new Gespannlauf(4.265, 2.2, 30, 3.0, 40),
        _ => new Gespannlauf(3.94, 0, 30, 3.0, 40),
    };

    /// <summary>
    /// Fahren alle Karrenarten auf den ersten Metern dieses Weges hin und heim, ohne eine Sperrfläche zu berühren? Gefahren wird mit der Schleppkurve
    /// (<see cref="Gespannlauf"/>) auf derselben Spur wie im Spiel, geprüft werden Kasten und Zug (<see cref="Umrisse"/>).
    /// </summary>
    internal static bool HofFrei(Vector2[] weg, float spur, IReadOnlyList<Marktflaeche.Rechteck> sperren, float weit = HofPruefung)
    {
        if (sperren.Count == 0) return true;
        var nah = new Umgebung(sperren);
        return Hoffahren(weg, spur, weit, u =>
        {
            foreach (var r in nah.Um(u)) if (Beruehrt(u, r)) return false;
            return true;
        });
    }

    /// <summary>
    /// Wie <see cref="HofFrei"/> für eine Ankunft bei einem anderen Betrieb: Der Weg wird nur zum Hof hin gefahren, und geprüft wird erst, wo er vom bisherigen
    /// (<paramref name="vorher"/>) abweicht. Davor fährt der Wagen wie bisher; dort zählte sonst ein Haus an der nächsten Straßenecke, das er nur streift, weil die Probefahrt
    /// gerade gestreckt an der Ecke beginnt.
    /// </summary>
    internal static bool AnkunftFrei(Vector2[] weg, Vector2[] vorher, float spur, IReadOnlyList<Marktflaeche.Rechteck> sperren)
    {
        var (ab, stelle) = (0f, 0f);
        for (var i = 0; i < weg.Length && stelle < HofWeit; i++)
        {
            if (i > 0) stelle += Vector2.Distance(weg[i - 1], weg[i]);
            var nah = float.MaxValue;
            for (var k = 1; k < vorher.Length; k++)
            {
                var d = vorher[k] - vorher[k - 1];
                var t = d.LengthSquared() < 1e-8f ? 0f : Math.Clamp(Vector2.Dot(weg[i] - vorher[k - 1], d) / d.LengthSquared(), 0f, 1f);
                nah = Math.Min(nah, Vector2.Distance(weg[i], vorher[k - 1] + d * t));
            }
            if (nah > 0.02f) ab = stelle;
        }
        var hier = new Umgebung(sperren);
        return Hoffahren(weg, spur, ab + HofPruefung, u =>
        {
            foreach (var r in hier.Um(u)) if (Beruehrt(u, r)) return false;
            return true;
        }, ab + 1f);
    }

    /// <summary>Wie tief (Meter) Kasten oder Zug irgendeiner Karrenart auf den ersten Metern des Weges in eine Sperrfläche ragen; mit <paramref name="ankunft"/> nur zum Hof hin gefahren.</summary>
    internal static float Hoftiefe(Vector2[] weg, float spur, IReadOnlyList<Marktflaeche.Rechteck> sperren, float weit, bool ankunft, float grenze = float.MaxValue)
    {
        var tief = 0f;
        var nah = new Umgebung(sperren);
        Hoffahren(weg, spur, weit, u =>
        {
            foreach (var r in nah.Um(u)) if (Beruehrt(u, r)) tief = Math.Max(tief, Tiefe(u, r));
            return tief < grenze; // schlechter als der beste bisher: Den Rest der Fahrt braucht niemand
        }, ankunft ? float.MaxValue : null);
        return tief;
    }

    /// <summary>
    /// Die Sperrflächen in der Nähe des Ortes, der gerade geprüft wird. In der Stadt sind es im Ganzen Tausende, und eine Probefahrt fragt alle 0,25 m: Neu gesucht wird erst,
    /// wenn sie <see cref="Weit"/> Meter weiter ist.
    /// </summary>
    internal sealed class Umgebung(IReadOnlyList<Marktflaeche.Rechteck> alle)
    {
        const float Weit = 8f;
        readonly List<Marktflaeche.Rechteck> _nah = new();
        float _x = float.NaN, _z, _halb;

        /// <summary>Alle, die so weit (Meter in x oder z) um den Ort reichen, und einige mehr.</summary>
        internal List<Marktflaeche.Rechteck> Um(float x, float z, float halb)
        {
            if (Math.Abs(x - _x) <= Weit && Math.Abs(z - _z) <= Weit && halb <= _halb) return _nah;
            (_x, _z, _halb) = (x, z, halb);
            _nah.Clear();
            for (var i = 0; i < alle.Count; i++)
            {
                var r = alle[i];
                var weit = r.HalbU + r.HalbV + halb + Weit + 0.01f;
                if (Math.Abs(r.X - x) <= weit && Math.Abs(r.Z - z) <= weit) _nah.Add(r);
            }
            return _nah;
        }

        internal List<Marktflaeche.Rechteck> Um(in Marktflaeche.Rechteck u) => Um(u.X, u.Z, Math.Max(5f, u.HalbU + u.HalbV));
    }

    // Um so viel müsste eines der beiden Rechtecke rücken, damit sie sich nicht mehr überdecken
    internal static float Tiefe(Marktflaeche.Rechteck a, Marktflaeche.Rechteck b)
    {
        var c = Math.Abs(a.Ux * b.Ux + a.Uz * b.Uz);
        var s = Math.Abs(a.Ux * b.Uz - a.Uz * b.Ux);
        float Entlang(Marktflaeche.Rechteck p, Marktflaeche.Rechteck q) => Math.Min(
            p.HalbU + c * q.HalbU + s * q.HalbV - Math.Abs((q.X - p.X) * p.Ux + (q.Z - p.Z) * p.Uz),
            p.HalbV + s * q.HalbU + c * q.HalbV - Math.Abs((q.Z - p.Z) * p.Ux - (q.X - p.X) * p.Uz));
        return Math.Max(0f, Math.Min(Entlang(a, b), Entlang(b, a)));
    }

    /// <summary>
    /// Kasten und Zug aller Karrenarten auf den ersten Metern des Weges, hin und heim, alle 0,25 m. Einmal gefahren, lassen sich damit beliebig viele
    /// Sperrflächen prüfen (<see cref="Streift"/>): Die Schleppkurve ist der teure Teil, nicht der Vergleich.
    /// </summary>
    internal static List<Marktflaeche.Rechteck> Hoffahrt(Vector2[] weg, float spur, float weit = HofPruefung)
    {
        var fahrt = new List<Marktflaeche.Rechteck>(2600);
        Hoffahren(weg, spur, weit, u => { fahrt.Add(u); return true; });
        return fahrt;
    }

    // Die Probefahrt selbst: gibt jeden Umriss weiter und bricht ab, sobald einer abgelehnt wird (dann falsch)
    private static bool Hoffahren(Vector2[] weg, float spur, float weit, Func<Marktflaeche.Rechteck, bool> umriss, float? ankunftAb = null)
    {
        var laenge = Laenge(weg);
        foreach (var typ in Karrenblende.Typen)
            foreach (var hin in new[] { true, false })
            {
                if (hin && ankunftAb is not null) continue;
                var lauf = Gespann(typ);
                var deichsel = (float)lauf.Deichsel;
                var halt = Karrenblende.Halt(typ, laenge);
                var (hof, bis) = Karrenblende.Bereich(weg, laenge, typ, hin, halt, deichsel); // nur, was zu sehen ist
                if (bis <= hof) continue;
                var ende = Math.Max(hof, Math.Min(halt, weit));
                var n = (int)MathF.Ceiling((ende - hof) / 0.25f);
                var (stueck, stueckLang) = Anfang(weg, laenge, ende + Dahinter); // jede Pose sucht ihren Ort auf dem Weg: nur auf dem Stück, das geprüft wird
                for (var k = 0; k <= n; k++)
                {
                    var meter = hin ? Math.Min(hof + k * 0.25f, ende) : Math.Max(ende - k * 0.25f, hof);
                    var (zug, kurs) = Karrenblende.Zugpunkt(stueck, stueckLang, meter, hin, deichsel, spur, ruhig: false);
                    if (k == 0) lauf.Setzen(zug.X, zug.Y, kurs.X, kurs.Y);
                    else
                    {
                        var (kx, kz) = Karrenblende.KursAnDeichsel(kurs.X, kurs.Y, lauf);
                        lauf.Weiter(zug.X, zug.Y, kx, kz, 1);
                    }
                    if (meter - deichsel > ankunftAb) continue; // noch auf dem bisherigen Weg
                    var (kasten, tiere) = Umrisse(lauf, typ);
                    if (!umriss(kasten) || !umriss(tiere)) return false;
                }
            }
        return true;
    }

    /// <summary>Berührt irgendein Umriss der <see cref="Hoffahrt"/> diese Sperrfläche?</summary>
    internal static bool Streift(List<Marktflaeche.Rechteck> fahrt, Marktflaeche.Rechteck r)
    {
        foreach (var u in fahrt) if (Beruehrt(u, r)) return true;
        return false;
    }

    private static bool Beruehrt(Marktflaeche.Rechteck u, Marktflaeche.Rechteck r)
    {
        var weit = r.HalbU + r.HalbV + u.HalbU + u.HalbV; // weiter auseinander können sich die Rechtecke nicht berühren
        return Math.Abs(r.X - u.X) <= weit && Math.Abs(r.Z - u.Z) <= weit && Schneidet(r, u);
    }

    /// <summary>
    /// Die Sperrflächen, die für den <see cref="Hofbogen"/> zählen: ohne die, die der Wagen auf dem bisherigen Weg schon streift (Traufen und Zäune enger Gassen),
    /// und ohne die, die weiter vom Hof liegen, als dort je gefahren wird.
    /// </summary>
    internal static List<Marktflaeche.Rechteck> HofSperren(Vector2[] vorher, float spur, IEnumerable<Marktflaeche.Rechteck> umrisse) => HofSperren(vorher, HofSperrenFahrt(vorher, spur), umrisse);

    /// <summary>Die Fahrt auf dem bisherigen Weg für <see cref="HofSperren(Vector2[], List{Marktflaeche.Rechteck}, IEnumerable{Marktflaeche.Rechteck})"/>; der neue Weg ist einige Meter kürzer.</summary>
    internal static List<Marktflaeche.Rechteck> HofSperrenFahrt(Vector2[] vorher, float spur) => Hoffahrt(vorher, spur, 2 * HofPruefung);

    /// <summary>Dasselbe mit der schon gefahrenen Fahrt.</summary>
    internal static List<Marktflaeche.Rechteck> HofSperren(Vector2[] vorher, List<Marktflaeche.Rechteck> fahrt, IEnumerable<Marktflaeche.Rechteck> umrisse)
    {
        const float Umkreis = HofPruefung + 12f; // Prüfstrecke, dazu Gespannlänge und Spur
        var hof = vorher[0];
        // Aufeinanderfolgende Umrisse liegen dicht beieinander: Erst der Rahmen um je 32, sonst fragte jede Sperrfläche alle zweitausend ab
        const int Paket = 32;
        var rahmen = new List<(float X0, float Z0, float X1, float Z1)>();
        for (var i = 0; i < fahrt.Count; i++)
        {
            var (u, w) = (fahrt[i], fahrt[i].HalbU + fahrt[i].HalbV);
            if (i % Paket == 0) rahmen.Add((u.X - w, u.Z - w, u.X + w, u.Z + w));
            else rahmen[^1] = (Math.Min(rahmen[^1].X0, u.X - w), Math.Min(rahmen[^1].Z0, u.Z - w), Math.Max(rahmen[^1].X1, u.X + w), Math.Max(rahmen[^1].Z1, u.Z + w));
        }
        bool Gestreift(Marktflaeche.Rechteck r)
        {
            var weit = r.HalbU + r.HalbV + 0.01f; // mit Luft für die Rundung
            for (var j = 0; j < rahmen.Count; j++)
            {
                var k = rahmen[j];
                if (r.X + weit < k.X0 || r.X - weit > k.X1 || r.Z + weit < k.Z0 || r.Z - weit > k.Z1) continue;
                for (var i = j * Paket; i < Math.Min(fahrt.Count, (j + 1) * Paket); i++) if (Beruehrt(fahrt[i], r)) return true;
            }
            return false;
        }
        return umrisse.Where(r => Math.Max(Math.Abs(r.X - hof.X), Math.Abs(r.Z - hof.Y)) <= Umkreis + r.HalbU + r.HalbV && !Gestreift(r)).ToList();
    }

    /// <summary>So weit vom Hof (Meter Weg) prüft <see cref="HofFrei"/>; dahinter gilt der Weg der Straße.</summary>
    internal const float HofPruefung = 24f;

    /// <summary>Kasten und Zug eines Gespanns als Rechtecke im Grundriss (Maße aus <see cref="Karrenabstand.KarrenGespann"/> und den Modellankern).</summary>
    internal static (Marktflaeche.Rechteck Wagen, Marktflaeche.Rechteck Zug) Umrisse(Gespannlauf l, string typ)
    {
        bool hand = typ == "Handkarren", gross = typ == "Großer Pferdekarren";
        static Marktflaeche.Rechteck R(double x, double z, double dx, double dz, double hinten, double vorn, double breite)
        {
            var d = (vorn - hinten) / 2;
            return new((float)(x + dx * d), (float)(z + dz * d), (float)dx, (float)dz, (float)((vorn + hinten) / 2), (float)breite / 2);
        }
        return (R(l.HintenX, l.HintenZ, l.WagenX, l.WagenZ, hand ? 0.88 : gross ? 1.22 : 1.75, hand ? 0.88 : gross ? 2.9 : 1.75, hand ? 1.6 : gross ? 2.4 : 2.2),
            R(l.VorneX, l.VorneZ, l.DeichselX, l.DeichselZ, 0, l.Deichsel + (hand ? 0.3 : 0.81), hand ? 0.8 : gross ? 2.4 : 1.2));
    }

    /// <summary>Überdecken sich zwei gedrehte Rechtecke? (Trennachsen, auch wenn nur zwei Kanten einander schneiden)</summary>
    internal static bool Schneidet(Marktflaeche.Rechteck a, Marktflaeche.Rechteck b)
    {
        var c = Math.Abs(a.Ux * b.Ux + a.Uz * b.Uz);
        var s = Math.Abs(a.Ux * b.Uz - a.Uz * b.Ux);
        var x = b.X - a.X;
        var z = b.Z - a.Z;
        bool Ueberlappt(Marktflaeche.Rechteck p, Marktflaeche.Rechteck q) =>
            Math.Abs(x * p.Ux + z * p.Uz) <= p.HalbU + c * q.HalbU + s * q.HalbV &&
            Math.Abs(z * p.Ux - x * p.Uz) <= p.HalbV + s * q.HalbU + c * q.HalbV;
        return Ueberlappt(a, b) && Ueberlappt(b, a);
    }

    // Eine ausgeholte Ecke: Ort, Richtung davor und danach, Drehung (Bogenmaß, ohne Vorzeichen)
    private readonly record struct Ecke(Vector2 Punkt, Vector2 Ta, Vector2 Tb, float Theta);

    // Die zuletzt ausgeholte Ecke, falls die nächste mit ihr zusammen ausgeholt werden muss: Lauf, Länge des Ergebnisses und erste freie Probe davor
    private readonly record struct Vorige(Ecke Ecke, int A0, int B0, int Zaehler, int Naechster);

    // Ecke eines engen Laufs p[a0..b0]: Schnittpunkt der Geraden davor und danach (je bis 6 m, höchstens bis vorMin bzw. nachMax); null bei zu kleiner
    // oder zu großer Drehung.
    private static Ecke? Finden(List<Vector2> p, int a0, int b0, float schritt, int vorMin = 0, int nachMax = int.MaxValue)
    {
        int vor = Math.Max(vorMin, a0 - (int)(6 / schritt)), nach = Math.Min(Math.Min(nachMax, p.Count - 1), b0 + (int)(6 / schritt));
        if (vor >= a0 || nach <= b0) return null;
        var ta = Vector2.Normalize(p[a0] - p[vor]);
        var tb = Vector2.Normalize(p[nach] - p[b0]);
        float theta = MathF.Abs(Winkel(ta, tb));
        if (theta < 12 * MathF.PI / 180 || theta > 150 * MathF.PI / 180) return null;
        float kreuz = ta.X * tb.Y - ta.Y * tb.X;
        if (MathF.Abs(kreuz) < 1e-4f) return null;
        var d = p[b0] - p[a0];
        float s = (d.X * tb.Y - d.Y * tb.X) / kreuz;
        return new Ecke(p[a0] + ta * s, ta, tb, theta);
    }

    // Enge Läufe (eine Ecke oder zwei dicht hintereinander) durch Gerade, Bogen (Halbmesser rmin), Gerade, ... ersetzen: Rückgabe (erste ersetzte Probe,
    // erste behaltene Probe nach dem Ersatz, Ersatz), oder null, wenn der Streifen entlang des neuen Wegs nicht frei ist.
    private static (int Von, int Bis, List<Vector2> Ersatz)? Ersetzen(List<Vector2> p, (Ecke E, int A0, int B0)[] ecken, float rmin, float schritt, Func<Vector2, float, bool> frei)
    {
        var ersatz = new List<Vector2>();
        int ersteWeg = 0, letzteWeg = 0;
        var weiter = Vector2.Zero;
        for (int e = 0; e < ecken.Length; e++)
        {
            var (ecke, a0, b0) = ecken[e];
            var (ta, tb, theta) = (ecke.Ta, ecke.Tb, ecke.Theta);
            float tang = rmin * MathF.Tan(theta / 2);
            var start = ecke.Punkt - ta * tang;
            var ende = ecke.Punkt + tb * tang;
            float links = Winkel(ta, tb) > 0 ? 1 : -1;
            var mitte = start + new Vector2(-ta.Y, ta.X) * (links * rmin);
            if (e == 0)
            {
                ersteWeg = a0;
                while (ersteWeg > 0 && Vector2.Dot(p[ersteWeg] - start, ta) > 0) ersteWeg--;
                Gerade(ersatz, p[ersteWeg], start, schritt);
            }
            else Gerade(ersatz, weiter, start, schritt);
            float winkelStart = MathF.Atan2(start.Y - mitte.Y, start.X - mitte.X);
            int m = Math.Max(2, (int)MathF.Ceiling(rmin * theta / schritt));
            for (int k = 1; k < m; k++)
            {
                float w = winkelStart + links * theta * k / m;
                ersatz.Add(mitte + new Vector2(MathF.Cos(w), MathF.Sin(w)) * rmin);
            }
            weiter = ende;
            if (e == ecken.Length - 1)
            {
                letzteWeg = b0;
                while (letzteWeg < p.Count - 1 && Vector2.Dot(p[letzteWeg] - ende, tb) < 0) letzteWeg++;
                Gerade(ersatz, ende, p[letzteWeg], schritt);
            }
        }
        // Der Streifen entlang des neuen Wegs muss frei sein (Wagen, Deichsel und das Ausschwenken nach innen)
        foreach (var q in ersatz)
            if (!frei(q, 2.6f)) return null;
        return (ersteWeg, letzteWeg + 1, ersatz);
    }

    private static void Gerade(List<Vector2> liste, Vector2 von, Vector2 nach, float schritt)
    {
        int m = Math.Max(1, (int)MathF.Ceiling(Vector2.Distance(von, nach) / schritt));
        for (int k = 0; k <= m; k++) liste.Add(Vector2.Lerp(von, nach, (float)k / m));
        liste.RemoveAt(liste.Count - 1);
    }

    private static float Winkel(Vector2 a, Vector2 b) => MathF.Atan2(a.X * b.Y - a.Y * b.X, Vector2.Dot(a, b));

    private static List<Vector2> Gleichmaessig(IReadOnlyList<Vector2> weg, float schritt)
    {
        var liste = new List<Vector2> { weg[0] };
        float rest = schritt;
        for (int i = 1; i < weg.Count; i++)
        {
            var (a, b) = (weg[i - 1], weg[i]);
            float laenge = Vector2.Distance(a, b);
            float pos = 0;
            while (laenge - pos >= rest)
            {
                pos += rest;
                liste.Add(Vector2.Lerp(a, b, pos / laenge));
                rest = schritt;
            }
            rest -= laenge - pos;
        }
        if (Vector2.Distance(liste[^1], weg[^1]) > 0.01f) liste.Add(weg[^1]);
        return liste;
    }
}
