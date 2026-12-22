using Godot;

namespace Reichsgilde;

public partial class Stadtansicht
{
    private static readonly string? S2Option = Wasserarten.Startoption("s2");
    // S2-13 (Nutzer 22.12.2026): Gerüst mit Staub auf jeder Grafikstufe; --s2=aus bleibt der Rückfall.
    private static bool S2Aktiv => S2Option != "aus";

    // Stufe für die Wolkenzahl (BauStaub.Plaetze): 0 Niedrig, 1 Mittel, 2 Hoch (auch Eigene), 3 Ultra.
    private static int S2Stufe => Fenster.AktuelleVoreinstellung switch
    {
        Voreinstellung.Niedrig => 0, Voreinstellung.Mittel => 1, Voreinstellung.Ultra => 3, _ => 2
    };

    private sealed record GeruestHolz(MeshInstance3D Teil, float Oberkante, Vector3 Mass, bool Pfosten);

    // Eine Lage aus dem Sculta-Seitenteil wiederholen. Die fünf durchgehenden
    // Pfosten bleiben je Seite einmal erhalten. Das Geländer endet am Geschoss.
    private List<GeruestHolz> GeruestBauen(Node3D geruest, float x, float z, float[] lagen)
    {
        var hoelzer = new List<GeruestHolz>();
        var vorlage = Modell("requisiten/s2_geruest")!.Instantiate<Node3D>();
        var holz = Stoff(new Color(0.46f, 0.30f, 0.16f));
        var teile = vorlage.GetChildren().OfType<MeshInstance3D>().ToDictionary(t => t.Name.ToString());
        float Oberkante(MeshInstance3D teil) => (teil.Transform * teil.GetAabb()).End.Y;
        var handlauf = Oberkante(teile["b8"]);
        for (int i = 0; i < 4; i++)
        {
            var seite = new Node3D();
            geruest.AddChild(seite);
            seite.Rotation = new Vector3(0, i * Mathf.Pi / 2, 0);
            seite.Position = seite.Basis.Z * (i % 2 == 0 ? z : x) * 0.5f;
            seite.Scale = new Vector3((i % 2 == 0 ? x : z) / 8, 1, 1);

            void Einsetzen(string name, float unten, float faktor, bool pfosten = false)
            {
                var quelle = teile[name];
                var lage = new Transform3D(Basis.FromScale(new Vector3(1, faktor, 1)), Vector3.Up * unten);
                var balken = new MeshInstance3D
                {
                    Mesh = quelle.Mesh, Transform = lage * quelle.Transform, MaterialOverride = holz
                };
                seite.AddChild(balken);
                hoelzer.Add(new(balken, Oberkante(balken), balken.Scale, pfosten));
            }

            for (int p = 0; p < 5; p++)
                Einsetzen($"b{p}", 0, lagen[^1] / Oberkante(teile[$"b{p}"]), true);
            float unten = 0;
            foreach (float oben in lagen)
            {
                // Querbalken, Bohlenpaar, Handlauf und beide Schrägstreben der ersten Lage.
                foreach (var name in new[] { "b5", "b6", "b7", "b8", "b21", "b25" })
                    Einsetzen(name, unten, (oben - unten) / handlauf);
                unten = oben;
            }
        }
        vorlage.Free();
        return hoelzer;
    }

    // Schon vor dem ersten Fensterlicht wird das unbeleuchtete Material bei tiefem Sonnenstand dunkler.
    private float StaubDaemmerung => Mathf.Max(_daemmerung,
        0.55f * (1 - Mathf.SmoothStep(5f, 7.5f, _bezugStunde) * (1 - Mathf.SmoothStep(18f, 20.5f, _bezugStunde))));

    private readonly HashSet<Rohbau> _rohbauFlaechen = new();

    private void RohbauFreigeben(Rohbau bau)
    {
        _rohbauFlaechen.Remove(bau);
        BueschelBereich(bau.Umfeld);
    }

    // Nur für Aufnahmen: Zeitraffer des Staubs, wenn der Bau im Film in Sekunden statt Tagen wächst.
    private static float _staubZeit = 1;
    public void S2Zeitraffer(float faktor) => _staubZeit = Math.Max(faktor, 0.1f);

    // Nur für Aufnahmen und Messungen (S2-8), keine Spieleroption: alter Stand mit Deck bzw. flachgepresstem Dach,
    // Staub aus, feste Staubuhr und eine Prüffläche (0 aus, 1 weiß, 2 schwarz) im früheren Deckumriss.
    private static bool _s2PruefDeck, _s2PruefAbflachen, _s2StaubAus;
    private static double? _s2StaubUhr;
    private static int _s2Pruefflaeche;

    private sealed class Staubstoss(Node3D knoten, MeshInstance3D netz)
    {
        private int _runde = int.MinValue;
        private float _start, _puff = -1, _hell = float.NaN;
        public void NeuBeginnen() => _runde = int.MinValue;
        // senken: 0 bis 1 ab etwa 45 % Baufortschritt. Dann liegen die Wolken um die Schnittkante im offenen Rohbau
        // statt als Deckel darüber (alles 0,4 m tiefer, die Kuppen flacher).
        public void Setzen(BauStaub.Flug flug, float hoehe, float staerke, float senken)
        {
            // Die Wolke löst sich vom Gerüst und sinkt beim Abbau nicht wieder mit.
            if (_runde != flug.Runde)
            {
                _runde = flug.Runde;
                _start = hoehe;
            }
            // Wächst der Bau schneller, als neue Wolken entstehen (Sprung, Zeitraffer), bleiben alte höchstens 1 m
            // unter der Schnittkante zurück: Der aufsteigende Staub nimmt sie mit, unten bleibt kein Ring und oben keine Lücke.
            // Bei normalem Baufortschritt steigt der Schnitt in einer Wolkenlebenszeit (24 s) weit weniger, dort wirkt das nicht.
            _start = Math.Max(_start, hoehe - 1.0f);
            float deckung = flug.Deckung * staerke;
            // Leere Wolken nicht zeichnen.
            knoten.Visible = deckung > 0.002f;
            if (!knoten.Visible) return;
            float y = _start + (flug.Y > 0 ? flug.Y * (1 - 0.2f * senken) - 0.4f * senken : flug.Y);
            // Füllwolken (unter dem Schnitt) bleiben über dem Boden; früh liegen sie dicht an der Vorderkante unter dem Laufsteg.
            y = Math.Max(y, 0.25f + 0.4f * flug.Radius);
            knoten.Position = new Vector3(flug.X, y, flug.Z);
            knoten.Scale = new Vector3(1.36f, 0.98f, 1.18f) * flug.Radius;
            // Runde 10: Instanzparameter nur bei spürbarer Änderung setzen (je Aufruf teuer, bis 1 ms je großem Bau).
            if (Math.Abs(deckung - _puff) > 0.01f || (deckung < 0.02f) != (_puff < 0.02f))
            {
                _puff = deckung;
                netz.SetInstanceShaderParameter("puff", deckung);
            }
            if (_hell != flug.Hell)
            {
                _hell = flug.Hell;
                netz.SetInstanceShaderParameter("hell", flug.Hell);
            }
        }
    }

    // Fundament und Geschossbalken des wachsenden Neubaus: Sie stehen fest, nichts wandert mit dem Schnitt.
    private sealed record Rohbauteile(Node3D Wurzel, (Node3D Balken, float Hoehe)[] Balken);

    private sealed class Rohbau(Node3D haus, Node3D geruest, Node3D? deck, Node3D staub,
        float hoehe, float[] lagen, List<ShaderMaterial> stoffe, List<GeruestHolz> hoelzer, ShaderMaterial wolke,
        int nummer, Vector2 mass, Vector3 mitteLokal, Node3D arbeit, Staubstoss[] stoesse, int grundPlaetze, Rohbauteile? teile, int stufe)
    {
        // Mittelpunkt aus Bauort und lokalem Boxzentrum (nicht mehr aus dem Deck).
        public Vector2 Mitte { get; } = new(haus.ToGlobal(mitteLokal).X, haus.ToGlobal(mitteLokal).Z);
        public float Drehung { get; } = haus.GlobalRotation.Y;
        public Vector2 Halb { get; } = mass / 2;
        public Rect2 Umfeld => new Rect2(Mitte, Vector2.Zero).Grow(Halb.Length() + 3);
        // Ein wachsender Neubau hat Schnitt und Rohbauteile; ein Umbau steht ganz.
        private bool Neubau => teile != null;

        private float _zuletzt = -1;
        private float _letzteDaemmerung = -1;
        public void Setzen(float anteil, float daemmerung, bool arbeitszeit)
        {
            // Springt der Fortschritt (Aufnahme, Laden), starten die Wolken neu auf der neuen Höhe.
            if (anteil < _zuletzt || Math.Abs(anteil - _zuletzt) > 0.04f || (arbeitszeit && !arbeit.Visible))
                foreach (var stoss in stoesse) stoss.NeuBeginnen();
            BauSetzen(anteil, daemmerung);
            PruefflaecheSetzen(anteil);
            arbeit.Visible = arbeitszeit && anteil < 1 && !_s2StaubAus;
            if (!arbeit.Visible) return;
            double sekunden = _s2StaubUhr ?? Time.GetTicksMsec() / 1000.0 * _staubZeit;
            // Die Grundplätze behalten ihre Phasen; der Zuschlag der Frühphase hat eigene.
            float zuschlag = BauStaub.ZuschlagStaerke(anteil);
            int extra = stoesse.Length - grundPlaetze;
            float senken = Mathf.SmoothStep(0.40f, 0.58f, anteil);
            for (int i = 0; i < stoesse.Length; i++)
                stoesse[i].Setzen(i < grundPlaetze
                    ? BauStaub.Bahn(nummer, i, grundPlaetze, sekunden, mass.X, mass.Y, stufe)
                    : BauStaub.Bahn(nummer + 7919, i - grundPlaetze, extra, sekunden, mass.X, mass.Y, stufe),
                    staub.Position.Y, i < grundPlaetze ? 1 : zuschlag, senken);
        }

        // Prüfgeometrie: der frühere Deckumriss als ungeleuchtete Fläche, nur für die Messung der Durchsicht.
        private MeshInstance3D? _pruef;
        private int _pruefFarbe = -1;
        private void PruefflaecheSetzen(float anteil)
        {
            if (_s2Pruefflaeche == 0 && _pruef == null) return;
            if (_pruef == null)
            {
                _pruef = new MeshInstance3D
                {
                    Mesh = new PlaneMesh { Size = new Vector2(mass.X - 0.5f, mass.Y - 0.5f) },
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                    Name = "S2Pruefflaeche"
                };
                haus.AddChild(_pruef);
            }
            _pruef.Visible = _s2Pruefflaeche != 0 && Neubau && anteil < BauHoehe.DachFertig;
            if (_pruefFarbe != _s2Pruefflaeche)
            {
                _pruefFarbe = _s2Pruefflaeche;
                _pruef.MaterialOverride = new StandardMaterial3D
                {
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                    AlbedoColor = _s2Pruefflaeche == 1 ? Colors.White : Colors.Black,
                    DisableFog = true
                };
            }
            // Runde 10: auf dem tatsächlichen Schnitt (der Plan verlangt ab 56 % Modellhöhe den wirklichen Schnitt).
            _pruef.Position = mitteLokal with { Y = BauHoehe.Schnitt(anteil, hoehe) + 0.015f };
        }

        private void BauSetzen(float anteil, float daemmerung)
        {
            if (_letzteDaemmerung != daemmerung)
            {
                wolke.SetShaderParameter("nacht", daemmerung);
                _letzteDaemmerung = daemmerung;
                // Nachts sind Innenseiten und Zwischendecken des Rohbaus dunkler (keine flächige helle Decke).
                foreach (var stoff in stoffe)
                    stoff.SetShaderParameter("innen", BauHoehe.Waechst(Neubau, _zuletzt) ? 0.55f + 0.35f * daemmerung : 0f);
            }
            if (_zuletzt == anteil) return;
            _zuletzt = anteil;
            var h = BauHoehe.Schnitt(anteil, hoehe);
            var rest = BauHoehe.GeruestRest(anteil);
            var geruestHoehe = BauHoehe.GeruestHoehe(anteil, hoehe, lagen);
            geruest.Visible = geruestHoehe > 0;
            if (geruest.Visible)
            {
                // Die Sculta-Pfosten stehen auf y=0. Bretter und Streben als Ganzes abnehmen.
                foreach (var holz in hoelzer)
                {
                    if (holz.Pfosten)
                        holz.Teil.Scale = holz.Mass with { Y = holz.Mass.Y * geruestHoehe / lagen[^1] };
                    else
                        holz.Teil.Visible = holz.Oberkante <= geruestHoehe + 0.001f;
                }
            }
            // S2-8: Der Zustand hängt am Baufortschritt, nicht an einer sichtbaren Platte.
            bool waechst = BauHoehe.Waechst(Neubau, anteil);
            if (deck != null)
            {
                // Nur Ursachenaufnahme: das alte Deck.
                deck.Visible = waechst;
                deck.Position = deck.Position with { Y = Math.Min(h, hoehe * 0.56f) + 0.015f };
            }
            if (teile != null)
            {
                teile.Wurzel.Visible = waechst;
                // Ein Geschossbalken erscheint erst, wenn die Wände über seinen Fußboden gewachsen sind.
                foreach (var (balken, lage) in teile.Balken)
                    balken.Visible = h > lage + 0.3f;
            }
            staub.Visible = anteil < 1;
            // Die Wolken blenden am Gelände und innen knapp unter der Schnittkante weich aus.
            wolke.SetShaderParameter("grund", haus.GlobalPosition.Y);
            // Schnittkante (beim Umbau die Dachkante): Wolken darunter sind dunkler, Kuppen darüber heller.
            wolke.SetShaderParameter("schnitt", haus.GlobalPosition.Y + (waechst ? h : Math.Min(h, hoehe * 0.8f)));
            wolke.SetShaderParameter("flaeche", new Vector4(Mitte.X, Mitte.Y, Halb.X, Halb.Y));
            wolke.SetShaderParameter("drehung", Drehung);
            // Am fertigen Dach verzieht sich der Staub. Neue Wolken entstehen an der Schnitthöhe.
            float frei = Mathf.SmoothStep(BauHoehe.DachFertig, 0.90f, anteil);
            wolke.SetShaderParameter("dichte", new Vector2(1 - frei, (1 - 0.35f * frei) * Mathf.SmoothStep(0, 0.25f, 1 - frei + rest)));
            staub.Position = staub.Position with { Y = Mathf.Lerp(h, geruestHoehe, frei) };
            foreach (var stoff in stoffe)
            {
                stoff.SetShaderParameter("bauhoehe", haus.GlobalPosition.Y + (waechst ? h : hoehe + 1));
                stoff.SetShaderParameter("innen", waechst ? 0.55f + 0.35f * daemmerung : 0f);
            }
        }
    }

    private Rohbau? RohbauErstellen(Node3D ort, string datei, Transform3D lage, int nummer)
    {
        if (Modell(datei) is not { } szene) return null;
        var haus = szene.Instantiate<Node3D>();
        ort.AddChild(haus);
        haus.Transform = lage;
        var shader = GD.Load<Shader>("res://assets/shader/fremd/bau.gdshader");
        var ebenen = Steinebenen.AusDatei(datei);
        var stoffe = new List<ShaderMaterial>();
        var haupt = new ShaderMaterial { Shader = shader };
        stoffe.Add(haupt);
        if (ebenen is { } e)
        {
            var trim = NeubauStoff(datei);
            foreach (var name in new[] { "albedo_tex", "normal_tex", "orm_tex", "ao_uv2_tex" })
                haupt.SetShaderParameter(name, trim.GetShaderParameter(name));
            haupt.SetShaderParameter("blatt", e.Ebene);
            haupt.SetShaderParameter("verdeckung", e.AoEbene);
        }
        haupt.SetShaderParameter("abflachen", _s2PruefAbflachen);
        var glas = (ShaderMaterial)haupt.Duplicate();
        glas.SetShaderParameter("glas", true);
        stoffe.Add(glas);
        Aabb? rahmen = null;
        foreach (var teil in haus.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
        {
            var name = teil.Name.ToString();
            teil.Visible = ebenen != null ? name is "Haus" or "Dach" or "Scheiben" :
                name is not ("Geruest" or "Leerstand" or "Stufe2" or "Stufe3" or "Variante2" or "Variante3" or "Fahne" or "Wappen" or "Arbeit");
            if (!teil.Visible) continue;
            var mass = (ort.GlobalTransform.AffineInverse() * teil.GlobalTransform) * teil.GetAabb();
            rahmen = rahmen?.Merge(mass) ?? mass;
            if (ebenen != null) teil.MaterialOverride = name == "Scheiben" ? glas : haupt;
            else
                for (int i = 0; i < teil.Mesh.GetSurfaceCount(); i++)
                {
                    var m = new ShaderMaterial { Shader = shader };
                    var quelle = teil.Mesh.SurfaceGetMaterial(i) as BaseMaterial3D;
                    m.SetShaderParameter("einfach", true);
                    m.SetShaderParameter("abflachen", _s2PruefAbflachen);
                    m.SetShaderParameter("grund", quelle?.AlbedoColor ?? new Color(0.61f, 0.45f, 0.31f));
                    if (quelle?.AlbedoTexture != null) m.SetShaderParameter("wand", quelle.AlbedoTexture);
                    teil.SetSurfaceOverrideMaterial(i, m);
                    stoffe.Add(m);
                }
        }
        if (rahmen is not { } box) { KnotenEntfernen(haus); return null; }
        var bau = RohbauAufstellen(ort, datei, box, nummer, stoffe, neubau: true);
        _rohbauFlaechen.Add(bau);
        BueschelBereich(bau.Umfeld);
        return bau;
    }

    // Gerüst und Staub um ein Maß (im Raum von ort): für jeden Bau gleich, ob der Neubau wächst oder ein stehendes Haus umgebaut wird.
    // Der Neubau bekommt dazu Fundament und Geschossbalken; die frühere Arbeitsplatte (Deck) gibt es nur noch für die Ursachenaufnahme.
    private Rohbau RohbauAufstellen(Node3D ort, string datei, Aabb box, int nummer, List<ShaderMaterial> stoffe, bool neubau)
    {
        var mitte = box.GetCenter() with { Y = 0 };
        var h = box.End.Y;
        var x = box.Size.X + 0.45f;
        var z = box.Size.Z + 0.45f;
        var geruest = new Node3D { Position = mitte };
        ort.AddChild(geruest);
        var lagen = BauHoehe.Geruestlagen(datei, h);
        var hoelzer = GeruestBauen(geruest, x, z, lagen);
        Node3D? deck = null;
        if (neubau && _s2PruefDeck)
        {
            deck = Modell("requisiten/s2_deck")!.Instantiate<Node3D>();
            ort.AddChild(deck);
            deck.Position = mitte;
            deck.Scale = new Vector3(x - 0.5f, 1, z - 0.5f);
            foreach (var boden in deck.GetChildren().OfType<MeshInstance3D>())
                boden.MaterialOverride = Stoff(new Color(0.56f, 0.4f, 0.24f));
        }
        var teile = neubau ? RohbauteileBauen(ort, mitte, box.Size, lagen) : null;
        var staub = new Node3D { Position = mitte };
        ort.AddChild(staub);
        // Runde 10: nach Gras und anderem Durchsichtigen zeichnen. Sonst malt das Gras (durchsichtig, nach dem Staub sortiert)
        // seine Halme über den Staub, und nur wo ein Gerüstbalken davorsteht, bleibt der Staub: die hellen „Geisterlinien“.
        var wolke = new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/shader/baustaub.gdshader"), RenderPriority = 20 };
        int stufe = S2Stufe;
        var arbeit = new Node3D { Name = "Arbeitsstaub", Position = mitte };
        ort.AddChild(arbeit);
        // Viele kleine Wolken entstehen laufend oben an der Bauhöhe und bleiben dort (BauStaub.Bahn).
        // Die Zahl wächst mit der Fläche (BauStaub.Plaetze); der Neubau hat in der Frühphase 20 % mehr.
        int grundPlaetze = BauStaub.Plaetze(stufe, x, z);
        var stoesse = new Staubstoss[grundPlaetze + (neubau ? BauStaub.Zuschlag(grundPlaetze) : 0)];
        for (int i = 0; i < stoesse.Length; i++)
        {
            var knaeuel = Modell("requisiten/s2_staub")!.Instantiate<Node3D>();
            var teil = knaeuel.GetChildren().OfType<MeshInstance3D>().Single();
            teil.MaterialOverride = wolke;
            teil.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            teil.ExtraCullMargin = 1.0f;
            arbeit.AddChild(knaeuel);
            stoesse[i] = new Staubstoss(knaeuel, teil);
        }
        return new Rohbau(ort, geruest, deck, staub, h, lagen, stoffe, hoelzer, wolke, nummer, new Vector2(x, z), mitte, arbeit, stoesse,
            grundPlaetze, teile, stufe);
    }

    // Bodenfestes dunkles Fundament und einzelne, von den Wänden zurückgesetzte Balken auf den Geschosshöhen.
    // So ist der offene Rohbau (vor allem nachts ohne Staub) kein leerer Kasten und keine wandernde Platte.
    private Rohbauteile RohbauteileBauen(Node3D ort, Vector3 mitte, Vector3 groesse, float[] lagen)
    {
        var wurzel = new Node3D { Name = "Rohbauteile", Position = mitte };
        ort.AddChild(wurzel);
        float bx = Math.Max(groesse.X - 0.7f, 0.5f), bz = Math.Max(groesse.Z - 0.7f, 0.5f);
        wurzel.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(bx, 0.14f, bz) },
            Position = Vector3.Up * 0.07f,
            MaterialOverride = Stoff(new Color(0.19f, 0.16f, 0.13f))
        });
        var holz = Stoff(new Color(0.40f, 0.27f, 0.15f));
        var balken = new List<(Node3D, float)>();
        int anzahl = Math.Max(2, (int)MathF.Round(bz / 2.2f));
        // Die oberste Lage ist die Arbeitslage unter dem First, kein Geschoss.
        foreach (float lage in lagen[..^1])
            for (int i = 0; i < anzahl; i++)
            {
                var teil = new MeshInstance3D
                {
                    Mesh = new BoxMesh { Size = new Vector3(bx - 0.3f, 0.2f, 0.16f) },
                    Position = new Vector3(0, lage - 0.12f, -bz / 2 + bz * (i + 0.5f) / anzahl),
                    MaterialOverride = holz
                };
                wurzel.AddChild(teil);
                balken.Add((teil, lage));
            }
        return new Rohbauteile(wurzel, balken.ToArray());
    }

    // ── Umbau eines stehenden Hauses ───────────────────────────────────────
    // Ausbau zur nächsten Stufe, Sanierung, Instandsetzung nach einem Brand und der Umbau einer Werkstatt: Das Haus bleibt ganz,
    // darum steht dasselbe Gerüst bis zum Dach und derselbe Staub oben an der Dachkante (Rohbau bei Anteil DachFertig).
    private readonly Dictionary<Node3D, (Node3D Ort, Rohbau Bau)> _umbauten = new();
    private static readonly string[] KeinUmbauMass = { "Geruest", "Leerstand", "Fahne", "Wappen", "Arbeit" };

    private void UmbauSetzen(Node3D modell, string datei, bool an, int nummer)
    {
        if (!S2Aktiv) return;
        if (_umbauten.TryGetValue(modell, out var vorhanden))
        {
            if (an && IsInstanceValid(vorhanden.Ort)) return;
            if (IsInstanceValid(vorhanden.Ort)) vorhanden.Ort.QueueFree();
            _umbauten.Remove(modell);
        }
        if (!an || modell.GetParent() is not Node3D eltern) return;
        var ort = new Node3D { Name = "Umbau", Transform = modell.Transform };
        eltern.AddChild(ort);
        Aabb? rahmen = null;
        foreach (var teil in modell.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
        {
            if (!teil.IsVisibleInTree() || KeinUmbauMass.Contains(teil.Name.ToString()) || teil.Name.ToString().StartsWith("Verdraenger")) continue;
            var mass = (ort.GlobalTransform.AffineInverse() * teil.GlobalTransform) * teil.GetAabb();
            rahmen = rahmen?.Merge(mass) ?? mass;
        }
        if (rahmen is not { } box) { ort.QueueFree(); return; }
        _umbauten[modell] = (ort, RohbauAufstellen(ort, datei, box, nummer, new List<ShaderMaterial>(), neubau: false));
    }

    // Jedes Bild: Staub und Arbeitszeit der Umbauten (die Gerüste selbst stehen fest).
    private void UmbautenAktualisieren()
    {
        if (_umbauten.Count == 0 || _simulation?.Wirtschaft is not { } w) return;
        var arbeitszeit = w.IstArbeitszeit(_simulation.Zeit);
        foreach (var modell in _umbauten.Keys.ToList())
        {
            var (ort, bau) = _umbauten[modell];
            if (!IsInstanceValid(modell) || !IsInstanceValid(ort)) { _umbauten.Remove(modell); continue; }
            if (modell == _s2UmbauModell) continue; // die Aufnahme setzt ihn selbst (S2ProbeBild)
            if (ort.IsVisibleInTree()) bau.Setzen(BauHoehe.DachFertig, StaubDaemmerung, arbeitszeit);
        }
    }

    // Vergleich am Blickpunkt ohne Eingriff in die Simulation.
    private Node3D? _s2Alt, _s2Neu;
    private Rohbau? _s2Probe;
    public void S2Blick(float x, float z, float zoom, float stunde)
    {
        KameraSetzen(x, z, zoom);
        LichtUhrVorgeben(stunde);
    }

    public void S2Vergleich(bool an, float anteil)
    {
        if (_s2Alt == null)
        {
            var ort = AufFundament(_kameraDrehung.Position with { Y = 0 }, 0, new Vector2(8, 10));
            _s2Alt = new Node3D { Position = ort };
            _s2Neu = new Node3D { Position = ort };
            AddChild(_s2Alt);
            AddChild(_s2Neu);
            AlterRohbau(_s2Alt, 8, 10, 7, 7, 7, Putz, -0.5f, 3, false, 2);
            S2ProbeAufbauen();
        }
        _s2Alt.Visible = !(an && S2Aktiv);
        _s2Neu!.Visible = !_s2Alt.Visible;
        _s2Anteil = anteil;
        S2ProbeBild();
    }

    // Nur für Aufnahmen: ein anderes Gebäude als das Wohnhaus der Stufe 2 auf der Probefläche. umbau: das Haus steht ganz und wird umgebaut.
    private string _s2Datei = "";
    private bool _s2Umbau;
    private Node3D? _s2UmbauModell;
    // nummer: Baustellennummer (Saat des Staubs), für Messreihen mit mehreren Saaten.
    private int _s2Nummer = 1;
    public void S2Modell(string datei, bool umbau = false, int nummer = 1)
    {
        _s2Datei = datei;
        _s2Umbau = umbau;
        _s2Nummer = nummer;
        if (_s2Neu != null) S2ProbeAufbauen();
    }

    private void S2ProbeAufbauen()
    {
        if (_s2UmbauModell != null && _umbauten.TryGetValue(_s2UmbauModell, out var alt) && IsInstanceValid(alt.Ort)) alt.Ort.QueueFree();
        if (_s2UmbauModell != null) _umbauten.Remove(_s2UmbauModell);
        // Die alte Neubauprobe freigeben, sonst sperren ihre Maße weiter Gras und Büschel.
        if (_s2Probe != null && _s2UmbauModell == null) RohbauFreigeben(_s2Probe);
        _s2UmbauModell = null;
        _s2Probe = null;
        foreach (var bau in _s2Zusatz) RohbauFreigeben(bau);
        _s2Zusatz.Clear();
        foreach (var kind in _s2Neu!.GetChildren()) kind.QueueFree();
        var datei = _s2Datei == "" ? NeubauWohnhausForm(1, 2) : _s2Datei;
        if (!_s2Umbau)
        {
            _s2Probe = RohbauErstellen(_s2Neu, datei, Transform3D.Identity, _s2Nummer);
            return;
        }
        if (ModellEinsetzen(datei, _s2Neu, Vector3.Zero, new ModellZustand(Stufe: 1, Besitzer: new Color(0.2f, 0.35f, 0.6f))) is not { } instanz) return;
        _s2UmbauModell = instanz.Wurzel;
        UmbauSetzen(instanz.Wurzel, datei, true, _s2Nummer);
        _s2Probe = _umbauten.TryGetValue(instanz.Wurzel, out var neu) ? neu.Bau : null;
    }

    // Nur für die Ursachenaufnahme S2-8: altes Deck und flachgepresstes Dach einzeln zuschalten (baut die Probe neu).
    public void S2Ursache(bool deck, bool abflachen)
    {
        _s2PruefDeck = deck;
        _s2PruefAbflachen = abflachen;
        if (_s2Neu != null) S2ProbeAufbauen();
    }

    // Nur für Messungen S2-8: Staub aus, feste Staubuhr in Sekunden (negativ: laufende Uhr), Prüffläche 0 aus, 1 weiß, 2 schwarz.
    public void S2Messhilfe(bool staubAus, double staubUhr, int pruefflaeche)
    {
        _s2StaubAus = staubAus;
        _s2StaubUhr = staubUhr >= 0 ? staubUhr : null;
        _s2Pruefflaeche = pruefflaeche;
        S2ProbeBild();
    }

    // Nur für die GPU-Messung S2-8: weitere gleich große Neubauten neben der Probe (drei große Bauten gleichzeitig).
    private readonly List<Rohbau> _s2Zusatz = new();
    public void S2Zusatz(int anzahl)
    {
        foreach (var bau in _s2Zusatz) RohbauFreigeben(bau);
        _s2Zusatz.Clear();
        if (_s2Neu == null) return;
        foreach (var kind in _s2Neu.GetChildren().OfType<Node3D>().Where(k => k.Name.ToString().StartsWith("S2Zusatz")))
            kind.QueueFree();
        var datei = _s2Datei == "" ? NeubauWohnhausForm(1, 2) : _s2Datei;
        for (int i = 0; i < anzahl; i++)
        {
            var ort = new Node3D { Name = $"S2Zusatz{i}" };
            _s2Neu.AddChild(ort);
            if (RohbauErstellen(ort, datei, new Transform3D(Basis.Identity, new Vector3(i % 2 == 0 ? -18 : 18, 0, 0)), _s2Nummer + 1 + i) is { } bau)
                _s2Zusatz.Add(bau);
        }
        S2ProbeBild();
    }

    private float _s2Anteil;
    private void S2ProbeBild()
    {
        // Nur die Aufnahme folgt der vorgegebenen Bildstunde.
        if (_s2Probe is null || !_s2Neu!.Visible) return;
        float anteil = _s2Umbau ? BauHoehe.DachFertig : _s2Anteil;
        _s2Probe.Setzen(anteil, StaubDaemmerung, LichtUhrErzwungen is >= 8 and < 20);
        foreach (var bau in _s2Zusatz) bau.Setzen(anteil, StaubDaemmerung, LichtUhrErzwungen is >= 8 and < 20);
    }
}
