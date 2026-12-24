# Warenbilder für das neue Marktfenster

Bildbeschreibungen für jede handelbare Ware aus `game/daten/wirtschaft.json` (Abschnitt `waren`). Die Bilder malt eine Bild-KI des Teams; diese Datei enthält nur die Aufträge, noch keine Bilder. Dieselben Daten zum Einlesen: `warenbilder.csv` (Kopfzeile `kennung,name,wertigkeit,datei,motiv`). Kennung ist der Schlüssel der Ware in `wirtschaft.json` und hier gleich dem Namen.

Die Bilder sind quadratisch, gemalt und plastisch, sitzen später in einem viereckigen Stahlrahmen und müssen bei 48 Pixeln Kantenlänge erkennbar sein. Der Rahmen gehört nicht ins Bild.

## Aufbau eines Auftrags

Vollständiger Text je Ware: **Anfang + Motiv + Schluss** (das Motiv steht in der Tabelle unten und endet mit einem Punkt).

Anfang (mit Leerzeichen am Ende):

```
Create one square 1024x1024 image: a hand-painted icon of 
```

Schluss (mit Leerzeichen am Anfang):

```
 Painterly realism with visible soft brush strokes, sculptural and three-dimensional, warm muted colors, soft painted-in light from the upper left, deeper shadows in the hollows, brighter edges, no hard specular highlights. Late medieval central Europe around 1480. The object is centered and fills about 80 percent of the image. Background: plain very dark warm umber brown with a soft vignette, nothing else. No text, no letters, no frame, no border, no watermark. Generate only the image. Do not run shell commands and do not read or write any files.
```

## Ablauf und Protokoll

Zieldatei je Ware: `ware_<kennung in Kleinschrift, Umlaute umschrieben, Leerzeichen als _>.webp`. Wo die Dateien abgelegt werden, legt der Einbau fest. Sobald Bilder unter `game/assets/` liegen, bekommen sie im selben PR ihre Zeile in `docs/assets/protokoll.csv` (Werkzeug, Modellversion, diese Datei als Prompt, Nachbearbeitung, „Alle Rechte vorbehalten“) und die Steam-Liste wird neu geschrieben.

Prüfung jedes Bildes: auf 48 x 48 verkleinern und neben die übrigen der gleichen Verwechslungsgruppe legen. Keine Schrift, keine Zeichen, keine Wappen, keine Menschen, kein Rahmen.

## Wertigkeit

Niedrigste Werkstattstufe, die die Ware herstellt: Stufe 1 gut, Stufe 2 edel, Stufe 3 kostbar; Rohstoff ohne Stufe schlicht. Zusammen 63 Waren: schlicht 14, gut 21, edel 14, kostbar 14. Die Wertigkeit steht nicht im Motiv (sie gehört zum Rahmen bzw. zur Darstellung im Fenster).

## Alle Waren

### Herkunft in der Spielwelt

| Kennung | Beruf | Werkstatt | ab Stufe | Art in den Daten |
|---|---|---|---|---|
| Eisen | Schmied | Grube (Umland) | ohne | Rohstoff |
| Silber | Schmied | Grube (Umland) | ohne | Rohstoff |
| Beschlag | Schmied | Gießerei | 1 | Zwischenprodukt |
| Dolch | Schmied | Gießerei | 1 | Fertigprodukt |
| Silberring | Schmied | Gießerei | 1 | Fertigprodukt |
| Holz | Tischler | Holzschlag (Umland) | ohne | Rohstoff |
| Holzzapfen | Tischler | Tischlerei | 1 | Zwischenprodukt |
| Schemel | Tischler | Tischlerei | 1 | Fertigprodukt |
| Truhe | Tischler | Tischlerei | 1 | Fertigprodukt |
| Gold | Schmied (Verbraucher) | keine, Kauf am Markt | ohne | Rohstoff |
| Werkzeug | Schmied | Schmiede | 2 | Fertigprodukt |
| Silberkette | Schmied | Schmiede | 2 | Fertigprodukt |
| Goldkette | Schmied | Goldschmiede | 3 | Fertigprodukt |
| Prunkschwert | Schmied | Goldschmiede | 3 | Fertigprodukt |
| Gehstock | Tischler | Drechslerei | 2 | Fertigprodukt |
| Armbrust | Tischler | Drechslerei | 2 | Fertigprodukt |
| Schrank | Tischler | Sägewerk | 3 | Fertigprodukt |
| Prunktruhe | Tischler | Sägewerk | 3 | Fertigprodukt |
| Bruchstein | Steinmetz | Steinbruch (Umland) | ohne | Rohstoff |
| Granit | Steinmetz | Steinbruch (Umland) | ohne | Rohstoff |
| Schleifziegel | Steinmetz | Maurerei | 1 | Zwischenprodukt |
| Grabstein | Steinmetz | Maurerei | 1 | Fertigprodukt |
| Mühlstein | Steinmetz | Maurerei | 1 | Fertigprodukt |
| Säule | Steinmetz | Steinschneiderei | 2 | Fertigprodukt |
| Taufbecken | Steinmetz | Steinschneiderei | 2 | Fertigprodukt |
| Steinfigur | Steinmetz | Steinmetzhütte | 3 | Fertigprodukt |
| Grabmal | Steinmetz | Steinmetzhütte | 3 | Fertigprodukt |
| Kräuter | Alchimist | Kräutergarten (Umland) | ohne | Rohstoff |
| Kröte | Alchimist | Kräutergarten (Umland) | ohne | Rohstoff |
| Farbe | Alchimist | Tinkturei | 1 | Zwischenprodukt |
| Heilsalbe | Alchimist | Tinkturei | 1 | Fertigprodukt |
| Rosenwasser | Alchimist | Kräuterladen | 2 | Fertigprodukt |
| Gegengift | Alchimist | Kräuterladen | 2 | Fertigprodukt |
| Theriak | Alchimist | Alchimistenstube | 3 | Fertigprodukt |
| Zinnober | Alchimist | Alchimistenstube | 3 | Fertigprodukt |
| Gerste | Wirt | Bauernhof (Umland) | ohne | Rohstoff |
| Roggen | Wirt | Bauernhof (Umland) | ohne | Rohstoff |
| Weingeist | Wirt | Schänke | 1 | Zwischenprodukt |
| Körnermahlzeit | Wirt | Schänke | 1 | Fertigprodukt |
| Dünnbier | Wirt | Schänke | 1 | Fertigprodukt |
| Starkbier | Wirt | Wirtshaus | 2 | Fertigprodukt |
| Kräuterlikör | Wirt | Wirtshaus | 2 | Fertigprodukt |
| Festbier | Wirt | Gasthaus | 3 | Fertigprodukt |
| Schädelbrand | Wirt | Gasthaus | 3 | Fertigprodukt |
| Stoff | Prediger | Klosterhof (Umland) | ohne | Rohstoff |
| Wachs | Prediger | Klosterhof (Umland) | ohne | Rohstoff |
| Papier | Prediger | Kapelle | 1 | Zwischenprodukt |
| Kerze | Prediger | Kapelle | 1 | Fertigprodukt |
| Lehrschrift | Prediger | Kapelle | 1 | Fertigprodukt |
| Hetzschrift | Prediger | Kirche | 2 | Fertigprodukt |
| Psalter | Prediger | Kirche | 2 | Fertigprodukt |
| Stundenbuch | Prediger | Stadtkirche | 3 | Fertigprodukt |
| Reliquiar | Prediger | Stadtkirche | 3 | Fertigprodukt |
| Kräuterschnaps | Alchimist | Tinkturei | 1 | Heilmittel |
| Lavendel | Parfumeur | Duftgarten (Umland) | ohne | Rohstoff |
| Jasmin | Parfumeur | Duftgarten (Umland) | ohne | Rohstoff |
| Politur | Parfumeur | Siederei | 1 | Zwischenprodukt |
| Blume der Zwietracht | Parfumeur | Siederei | 1 | Fertigprodukt |
| Giftdolch | Parfumeur | Siederei | 1 | Fertigprodukt |
| Moschusduft | Parfumeur | Duftwerkstatt | 2 | Fertigprodukt |
| Fechterduft | Parfumeur | Duftwerkstatt | 2 | Fertigprodukt |
| Heiligenduft | Parfumeur | Parfumerie | 3 | Fertigprodukt |
| Schattendolch | Parfumeur | Parfumerie | 3 | Fertigprodukt |

### Motive

| Kennung | Name | Wertigkeit | Motiv | Dateiname | Prüfhinweis |
|---|---|---|---|---|---|
| Eisen | Eisen | schlicht | three rough wrought iron bars stacked crosswise. | `ware_eisen.webp` | Abgenommenes Motiv. Drei Stäbe, dunkel und matt; helle Kanten, damit sie sich vom Grund lösen. |
| Silber | Silber | schlicht | two rough cast silver ingots, one lying across the other. | `ware_silber.webp` | Abgenommenes Motiv. Zwei gegossene Barren, hell, keine Stempel. |
| Beschlag | Beschlag | gut | a wrought iron strap hinge fitting for a chest, with three hand-forged nails beside it. | `ware_beschlag.webp` | Abgenommenes Motiv. |
| Dolch | Dolch | gut | a simple late medieval dagger with plain iron crossguard, leather-wrapped grip and small round pommel, lying diagonally. | `ware_dolch.webp` | Abgenommenes Motiv. Schlicht, silbrig-grau. |
| Silberring | Silberring | gut | a plain silver finger ring with a small engraved band, standing slightly tilted. | `ware_silberring.webp` | Abgenommenes Motiv. Ring groß, dickes Band; Gravur nur Ornament, keine Zeichen. |
| Holz | Holz | schlicht | three split oak firewood logs with rough bark, stacked. | `ware_holz.webp` | Abgenommenes Motiv. Drei Scheite, Spaltflächen hell. |
| Holzzapfen | Holzzapfen | gut | a bundle of six thick round oak pegs with pointed tips, held together by a hemp cord, lying diagonally. | `ware_holzzapfen.webp` | Kein Hammer im Bild; Zapfen dick. |
| Schemel | Schemel | gut | a sturdy three-legged oak stool with a thick round seat. | `ware_schemel.webp` | Drei Beine, keine Lehne. |
| Truhe | Truhe | gut | a plain oak chest with a flat lid, two dark iron bands and an iron lock plate, seen in three-quarter view. | `ware_truhe.webp` | Flacher Deckel, kein Gold. |
| Gold | Gold | schlicht | a small heap of five chunky raw gold nuggets in warm deep yellow, with rounded knobbly shapes and one larger nugget on top. | `ware_gold.webp` | Klumpen, keine Barren und keine Münzen. |
| Werkzeug | Werkzeug | edel | a blacksmith's hammer and a pair of long iron tongs crossed in an X shape, with worn wooden hammer handle and dark iron. | `ware_werkzeug.webp` | X-Form; zwei Teile, nicht mehr. |
| Silberkette | Silberkette | edel | six thick hand-forged silver links in a hanging loop. | `ware_silberkette.webp` | Abgenommenes Motiv. Kein Anhänger. |
| Goldkette | Goldkette | kostbar | a heavy gold chain of office with broad hand-forged links and one small round pendant. | `ware_goldkette.webp` | Abgenommenes Motiv. Anhänger glatt, ohne Wappen. |
| Prunkschwert | Prunkschwert | kostbar | an ornate ceremonial longsword standing diagonally, with a broad bright blade, gilded curved crossguard, crimson velvet grip and a large gilded pommel set with a red stone. | `ware_prunkschwert.webp` | Deutlich länger und breiter als der Dolch, viel Gold. |
| Gehstock | Gehstock | edel | a thick gnarled walking stick of dark polished wood with a large round knob handle and an iron ferrule, lying diagonally. | `ware_gehstock.webp` | Stab kräftig, Knauf groß. |
| Armbrust | Armbrust | edel | a late medieval crossbow seen from above at a slight diagonal, with a wide curved bow, a taut thick string, a wooden tiller and an iron stirrup at the front. | `ware_armbrust.webp` | Sehne kräftig gemalt, T-Form sofort lesbar. |
| Schrank | Schrank | kostbar | a tall two-door late Gothic cupboard of wood painted deep green with red trim, with iron strap hinges and a carved cornice. | `ware_schrank.webp` | Hochformat, farbig bemalt (Rezept enthält Farbe). |
| Prunktruhe | Prunktruhe | kostbar | a richly made chest of polished dark walnut with a high domed lid, broad gilded iron bands and a large gilded lock, seen in three-quarter view. | `ware_prunktruhe.webp` | Gewölbter Deckel und Gold. |
| Bruchstein | Bruchstein | schlicht | a loose pile of several small angular broken limestone rocks in pale grey-beige, with sharp fractured faces. | `ware_bruchstein.webp` | Viele kleine Brocken, nicht ein großer. |
| Granit | Granit | schlicht | one single massive rough boulder of speckled pinkish-grey granite with coarse dark and light grains. | `ware_granit.webp` | Ein Block, sichtbar gesprenkelt. |
| Schleifziegel | Schleifziegel | gut | a single brick-shaped whetting block of warm ochre sandstone lying diagonally, with a smooth worn hollow in its top face and a little grey slurry. | `ware_schleifziegel.webp` | Die Schleifmulde muss erkennbar sein. |
| Grabstein | Grabstein | gut | an upright weathered grey gravestone slab with a rounded stepped top and a blank face, set in a small mound of earth with a sprig of ivy. | `ware_grabstein.webp` | Keine Inschrift, kein Kreuz (siehe unklare Fälle). |
| Mühlstein | Mühlstein | gut | a thick round millstone of coarse buff sandstone standing on its edge, with a large square centre hole and deep radial grooves cut into its face. | `ware_muehlstein.webp` | Loch und Rillen kräftig. |
| Säule | Säule | edel | a single short stone column of pale limestone with a round base, a smooth thick shaft and a carved leaf capital. | `ware_saeule.webp` | Hochformat, eine Säule. |
| Taufbecken | Taufbecken | edel | an octagonal stone baptismal font on a thick pedestal, a wide bowl of grey stone with simple Gothic arches and a little water visible inside. | `ware_taufbecken.webp` | Kelchform mit Wasser. |
| Steinfigur | Steinfigur | kostbar | a carved seated stone lion of pale grey sandstone with a curly mane, on a low square plinth. | `ware_steinfigur.webp` | Löwe statt Heiligenfigur, weil keine Menschen (siehe unklare Fälle). |
| Grabmal | Grabmal | kostbar | a large stone tomb chest with a heavy moulded lid, blind Gothic arches carved along the side and a thin gilded edge, seen in three-quarter view. | `ware_grabmal.webp` | Ohne liegende Figur; lang und niedrig, Stein mit wenig Gold. |
| Kräuter | Kräuter | schlicht | a short thick bunch of mixed fresh green herbs, broad sage leaves and feathery sprigs, tied with a twine and lying diagonally. | `ware_kraeuter.webp` | Nur Grün, keine Blüten in Lila oder Weiß. |
| Kröte | Kröte | schlicht | one plump warty common toad in olive brown, sitting in three-quarter view with amber eyes and sturdy legs. | `ware_kroete.webp` | Lebendes Tier, freundlich genug, keine Krone. |
| Farbe | Farbe | gut | a squat earthenware pot brimming with bright ultramarine blue paint, one thick bristle brush standing in it and a blue drip down the side. | `ware_farbe.webp` | Blau, damit kein Verwechseln mit Zinnober. |
| Heilsalbe | Heilsalbe | gut | a low wide wooden salve jar filled with pale creamy green ointment, a small wooden spatula stuck in it and a rolled linen bandage beside it. | `ware_heilsalbe.webp` | Verbandrolle als zweite Form. |
| Rosenwasser | Rosenwasser | edel | a slender long-necked glass bottle of pale pink rose water with a cork, and one large open pink rose lying at its foot. | `ware_rosenwasser.webp` | Rose groß. |
| Gegengift | Gegengift | edel | a small flat round-shouldered green glass phial with a wax-sealed cork, with a thick brown adder coiled around it. | `ware_gegengift.webp` | Schlange dick und deutlich. |
| Theriak | Theriak | kostbar | a tall waisted white maiolica apothecary jar with broad blue ornamental bands, closed with parchment tied by a red cord. | `ware_theriak.webp` | Ornament ohne Schrift und ohne Siegelzeichen. |
| Zinnober | Zinnober | kostbar | a chunk of raw crimson-red cinnabar crystal beside a small heap of vivid vermilion pigment powder. | `ware_zinnober.webp` | Fest und Pulver, kein Gefäß. |
| Gerste | Gerste | schlicht | three large ripe barley ears in pale gold, fanned out diagonally, drooping, with very long thick bristling awns. | `ware_gerste.webp` | Lange Grannen, fächerförmig, kein gebundenes Bündel. |
| Roggen | Roggen | schlicht | a compact upright sheaf of rye with slender greyish-tan ears without long bristles, tied tightly in the middle with a straw band. | `ware_roggen.webp` | Gebundene, aufrechte Garbe. |
| Weingeist | Weingeist | gut | a round clear glass distilling flask (retort) with a long bent spout, half filled with colourless liquid, resting on a small iron ring. | `ware_weingeist.webp` | Gebogener Hals ist die Erkennungsform. |
| Körnermahlzeit | Körnermahlzeit | gut | a turned wooden bowl heaped with thick golden-brown grain porridge, with a wooden spoon standing in it. | `ware_koernermahlzeit.webp` | Gefäß: Holzschale mit Löffel. |
| Dünnbier | Dünnbier | gut | a small plain stave-built wooden drinking mug with two hoops, filled with pale straw-coloured beer with almost no foam. | `ware_duennbier.webp` | Schlicht, hell, ohne Schaumkrone. |
| Starkbier | Starkbier | edel | a broad salt-glazed stoneware tankard with a thick handle, overflowing with a dense tan foam head and dark brown beer running down one side. | `ware_starkbier.webp` | Breiter Krug mit viel Schaum, dunkel. |
| Kräuterlikör | Kräuterlikör | edel | a tall round-bellied dark green glass bottle with a cork, next to a small stemmed glass cup filled with green liquor. | `ware_kraeuterlikoer.webp` | Flasche plus Becher. |
| Festbier | Festbier | kostbar | a small oak beer barrel lying on a wooden cradle with a brass tap, decorated with a garland of green hop vines. | `ware_festbier.webp` | Fass, nicht Krug. |
| Schädelbrand | Schädelbrand | kostbar | a squat black earthenware jug with a short neck, stoppered with a carved bone-white skull-shaped plug, with a few drops of amber spirit beside it. | `ware_schaedelbrand.webp` | Der Totenkopf ist ein Stopfen, kein aufgemaltes Zeichen. |
| Stoff | Stoff | schlicht | a crumpled heap of torn linen rags in off-white, faded blue and dull red, with large frayed edges and one knot. | `ware_stoff.webp` | Große Stofflappen, nicht zu kleinteilig. |
| Wachs | Wachs | schlicht | one thick round cake of golden-yellow beeswax with a broken-off wedge leaning against it, and a small piece of honeycomb on top. | `ware_wachs.webp` | Runder Kuchen, keine Kerzenform. |
| Papier | Papier | gut | a thick neat stack of blank cream-coloured handmade paper sheets with soft ragged deckle edges, the top sheet curling at one corner. | `ware_papier.webp` | Unbeschrieben, keine Linien. |
| Kerze | Kerze | gut | one thick tall beeswax candle burning with a large warm flame, set in a simple iron holder with a drip pan. | `ware_kerze.webp` | Flamme groß. |
| Lehrschrift | Lehrschrift | gut | a thick rolled parchment scroll tied with a brown leather cord, with a white goose quill lying across it. | `ware_lehrschrift.webp` | Keine sichtbare Schrift; Feder groß. |
| Hetzschrift | Hetzschrift | edel | a torn coarse paper sheet pinned to a weathered wooden plank by one large iron nail, its lower corner flapping, with a splash of red paint across it. | `ware_hetzschrift.webp` | Blatt leer, Farbklecks keine Figur. |
| Psalter | Psalter | edel | a large closed book standing upright, bound in brown leather over wooden boards, with big brass corner bosses and two clasps. | `ware_psalter.webp` | Ohne Kreuz auf dem Deckel. |
| Stundenbuch | Stundenbuch | kostbar | a small precious closed book lying flat, bound in deep blue velvet with gilded filigree clasps and corners and a red silk bookmark hanging out. | `ware_stundenbuch.webp` | Klein, blau, Gold, liegend. |
| Reliquiar | Reliquiar | kostbar | a gilded reliquary shrine shaped like a small house with a steep roof, silver arches along the sides and large red and blue gemstones. | `ware_reliquiar.webp` | Keine Figuren, kein Kreuz auf dem First. |
| Kräuterschnaps | Kräuterschnaps | gut | a squat square brown stoneware bottle with a cork, with a sprig of green herbs tied around its neck. | `ware_kraeuterschnaps.webp` | Eckige Tonflasche mit Kräuterzweig. |
| Lavendel | Lavendel | schlicht | a bunch of lavender with tall chunky violet-purple flower spikes and grey-green stems, tied with twine and standing upright. | `ware_lavendel.webp` | Violette Ähren, deutlich aufrecht. |
| Jasmin | Jasmin | schlicht | a single jasmine sprig with four large white star-shaped blossoms with yellow centres and dark green glossy leaves. | `ware_jasmin.webp` | Wenige große weiße Blüten. |
| Politur | Politur | gut | a shallow open round wooden box of amber-gold waxy polishing paste with a crumpled soft chamois leather cloth lying over its edge. | `ware_politur.webp` | Flache Dose und Ledertuch. |
| Blume der Zwietracht | Blume der Zwietracht | gut | one large sinister flower with jagged dark crimson and black-violet petals on a thick thorny curling stem. | `ware_blume_der_zwietracht.webp` | Dunkel: helle Kanten an den Blättern prüfen. |
| Giftdolch | Giftdolch | gut | a dagger lying diagonally with a wavy blade smeared sickly bright green, with two thick green drops falling from the tip, and a dark leather grip. | `ware_giftdolch.webp` | Grün und Wellenklinge. |
| Moschusduft | Moschusduft | edel | a round openwork silver pomander split into segments, hanging from a short thick ring, with a warm brown glow of musk inside. | `ware_moschusduft.webp` | Kugel, keine Flasche. |
| Fechterduft | Fechterduft | edel | a faceted ruby-red glass flacon with a silver stopper, leaning against a folded brown leather fencing glove. | `ware_fechterduft.webp` | Handschuh leer, keine Hand. |
| Heiligenduft | Heiligenduft | kostbar | a white alabaster flacon with a tall gilded stopper, with one large white lily blossom beside it and a soft golden light around it. | `ware_heiligenduft.webp` | Lilie als Blüte, kein Heiligenschein als Zeichen. |
| Schattendolch | Schattendolch | kostbar | a sleek black-bladed dagger pointing down, with a thin violet glint along the edges, curved dark crossguard and a wisp of dark smoke around the blade. | `ware_schattendolch.webp` | Sehr dunkel: violette Kanten hell genug, sonst verschwindet er. |

## Verwechslungsgruppen

Form zuerst, dann Farbe.

### Klingen

| Ware | Trennung bei 48 Pixeln |
|---|---|
| Dolch | kurz, schlicht, graue gerade Klinge, liegt schräg |
| Giftdolch | gewellte Klinge, giftgrün mit Tropfen |
| Schattendolch | schwarze Klinge, Spitze nach unten, violetter Rand und Rauch |
| Prunkschwert | viel länger und breiter, Gold und roter Stein |

### Schmuck

| Ware | Trennung bei 48 Pixeln |
|---|---|
| Silberring | ein einzelner Ring |
| Silberkette | Schlaufe aus sechs dicken Gliedern, ohne Anhänger, silbern |
| Goldkette | breite Glieder, runder Anhänger, gelb |

### Metalle

| Ware | Trennung bei 48 Pixeln |
|---|---|
| Eisen | drei dunkle Stäbe, gekreuzt gestapelt |
| Silber | zwei helle Barren |
| Gold | runde Klumpen in Gelb |
| Beschlag | flaches Band mit Scharnier und drei Nägeln |
| Werkzeug | X aus Hammer und Zange |

### Stein roh und Zuschnitt

| Ware | Trennung bei 48 Pixeln |
|---|---|
| Bruchstein | viele kleine kantige Brocken, hellbeige |
| Granit | ein großer gesprenkelter Block, rosagrau |
| Schleifziegel | regelmäßiger ockerfarbener Quader mit Schleifmulde |

### Steinmetzarbeiten

| Ware | Trennung bei 48 Pixeln |
|---|---|
| Grabstein | aufrechte Platte mit Rundkopf im Erdhügel |
| Grabmal | liegender langer Kasten mit Bögen und Goldkante |
| Säule | schmal, hoch, Blattkapitell |
| Taufbecken | breite Schale auf Fuß, mit Wasser |
| Steinfigur | sitzender Löwe |
| Mühlstein | Scheibe mit Loch |

### Kästen und Möbel

| Ware | Trennung bei 48 Pixeln |
|---|---|
| Truhe | breit, flacher Deckel, Eiche mit schwarzem Eisen |
| Prunktruhe | gewölbter Deckel, dunkles Holz mit Gold |
| Schrank | hoch, zwei Türen, grün und rot |
| Reliquiar | Hausform mit Steildach, ganz golden |
| Grabmal | grauer Stein, langgestreckt |
| Schemel | drei Beine, runder Sitz |

### Holzwaren

| Ware | Trennung bei 48 Pixeln |
|---|---|
| Holz | drei Scheite mit Rinde |
| Holzzapfen | Bündel runder Stifte mit Schnur |
| Gehstock | ein Stab mit Knauf |
| Armbrust | T-Form mit Bogen und Sehne |

### Pflanzen und Ähren

| Ware | Trennung bei 48 Pixeln |
|---|---|
| Kräuter | grünes Blätterbündel, liegend |
| Lavendel | aufrechte violette Ähren |
| Jasmin | ein Zweig mit großen weißen Sternblüten |
| Gerste | Fächer mit sehr langen Grannen, golden |
| Roggen | gebundene aufrechte Garbe, graubraun |
| Blume der Zwietracht | eine große dunkelrote Zackenblüte mit Dornen |

### Töpfe, Schalen und Pulver

| Ware | Trennung bei 48 Pixeln |
|---|---|
| Farbe | Tontopf mit blauer Farbe und Pinsel |
| Heilsalbe | niedriger Holztiegel, blassgrün, Spatel und Verband |
| Politur | flache Dose, bernsteinfarben, Ledertuch |
| Theriak | hohes weiß-blaues Apothekergefäß |
| Zinnober | kein Gefäß: roter Kristall und Pulver |
| Körnermahlzeit | Holzschale mit Brei und Löffel |

### Flaschen

| Ware | Trennung bei 48 Pixeln |
|---|---|
| Weingeist | Kugelkolben mit langem gebogenem Hals, farblos |
| Kräuterschnaps | eckige braune Tonflasche mit Kräuterzweig |
| Kräuterlikör | hohe grüne Glasflasche mit kleinem Kelch |
| Schädelbrand | gedrungener schwarzer Krug mit Schädelstopfen |
| Gegengift | flache grüne Phiole mit Schlange |
| Rosenwasser | schlanker rosa Flakon mit großer Rose |

### Düfte

| Ware | Trennung bei 48 Pixeln |
|---|---|
| Rosenwasser | Rose, rosa, hoch und schlank |
| Moschusduft | durchbrochene Silberkugel |
| Fechterduft | roter Facettenflakon mit Lederhandschuh |
| Heiligenduft | weißer Alabaster mit Lilie, goldenes Licht |

### Bier

| Ware | Trennung bei 48 Pixeln |
|---|---|
| Dünnbier | kleiner Holzbecher, hell, ohne Schaum |
| Starkbier | breiter Steinzeugkrug, dunkel, viel Schaum |
| Festbier | liegendes Fass mit Hopfenkranz |

### Geschriebenes

| Ware | Trennung bei 48 Pixeln |
|---|---|
| Papier | Stapel loser heller Blätter |
| Lehrschrift | Rolle mit Federkiel |
| Hetzschrift | angenageltes zerrissenes Blatt mit rotem Fleck |
| Psalter | großes braunes Buch, stehend, Messingbuckel |
| Stundenbuch | kleines blaues Buch, liegend, Gold und Band |

### Wachs und Gelbes

| Ware | Trennung bei 48 Pixeln |
|---|---|
| Wachs | runder Wachskuchen mit Wabenstück |
| Kerze | hohe Kerze mit Flamme im Halter |
| Gold | Metallklumpen |
| Stoff | bunter Stoffhaufen (Gegenstück bei den Rohstoffen) |

## Unklare Fälle

| Fall | Befund | Hier gewählt (Empfehlung) |
|---|---|---|
| Gold | Rohstoff ohne eigenen Umlandbetrieb: die Grube fördert nur Eisen und Silber, Gold kommt vom Markt. Das Lexikon nennt für Gold „Rahmenstufe 3“, `tools/icons/knoepfe_bauen.gd` behandelt Waren ohne Betrieb als Rohstoff mit Holzrahmen. | schlicht, nach der Regel „Rohstoff ohne Stufe“; soll Gold im neuen Fenster kostbar aussehen, ist es eine Ausnahme. |
| Kräuterschnaps | Art `Heilmittel`, weder Rohstoff noch Zwischen- oder Fertigprodukt; wird ab Stufe 1 (Tinkturei) hergestellt. | gut |
| Stufe 1 bei teuren Waren | Giftdolch (Grundpreis 305) entsteht schon in der Siederei (Stufe 1) und wäre damit „gut“, obwohl er teurer ist als viele „edle“ Waren. | Regel nach Stufe beibehalten |
| Steinfigur | Das bisherige Symbol zeigt eine Heiligenfigur; Vorgabe ist „keine Menschen“. | sitzender Steinlöwe; Alternative wäre eine Heiligenfigur als ausdrückliche Ausnahme |
| Grabstein, Psalter, Reliquiar | Die bisherigen Symbole bzw. die Zeit legen ein Kreuz nahe; Vorgabe ist „keine Zeichen“. | ohne Kreuz |
| Schädelbrand | Das bisherige Symbol hat einen aufgemalten Totenkopf (ein Zeichen). | Stopfen in Schädelform als Gegenstand |
| Krötenschleim | Wird im Hinterzimmer gemischt, ist aber keine Ware in `wirtschaft.json`. | kein Warenbild |

## Neu gemalte Bilder (23.12.2026)

Werkzeug Codex CLI, Skill `$imagegen`; Version des Bildmodells unbekannt. Diese Aufträge ersetzen für die genannten Waren das Motiv oben (Skripte `neu2.py`, `runde2.py`, `runde3.py`; wo mehrere eine Ware nennen, gilt das spätere). Jeder Auftrag ist `$imagegen ` + Anfang + Motiv + Schluss.

Holz, Beschlag, Silberring und Dolch (wieder die erste Fassung) stammen aus dem ersten Entwurf; deren Aufträge stehen in `marktfenster_texturen.md`. Alle übrigen Waren wurden mit dem Motiv der Tabelle oben gemalt.

Abweichender Schluss für Bilder mit Etikett oder Zeichen:

```
 Painterly realism with visible soft brush strokes, sculptural and three-dimensional, warm muted colors, soft painted-in light from the upper left, deeper shadows in the hollows, brighter edges, no hard specular highlights. Late medieval central Europe around 1480. The object is centered and fills about 80 percent of the image. Background: plain very dark warm umber brown with a soft vignette, nothing else. Apart from the described label or marks: no readable text, no frame, no border, no watermark. Generate only the image. Do not run shell commands and do not read or write any files.
```

| Datei | Schluss | Motiv |
|---|---|---|
| `ware_gehstock.webp` | Standard | `the upper half of one sturdy late medieval walking stick in close-up, lying diagonally, the lower end running out of the picture: a natural round knob handle of polished walnut burl, a narrow brass collar below it, a thick slightly crooked shaft with small knots, clearly visible wood grain and growth rings, deep carved grooves and strong modelling of light and shadow so that it looks round and solid, warm reddish brown wood clearly lighter than the background.` |
| `ware_schattendolch.webp` | Standard | `a broad dagger with a dark blued steel blade and black leather grip, large, lying diagonally, with bright cold light along the edges, surrounded by several flowing veils of smoke: two bright white veils and others glowing violet and purple that blend into each other, all clearly brighter than the background so that the dagger outline reads at once.` |
| `ware_eisen.webp` | Standard | `real iron ingots stacked crosswise, three bars, each a proper cast ingot with a flat top, sloping sides and clean trapezoid ends, seen from a three-quarter view, dark grey iron with a faint bluish sheen and a little rust at the edges.` |
| `ware_silber.webp` | Standard | `real silver ingots stacked crosswise, three bars, each a proper cast ingot with a flat top, sloping sides and clean trapezoid ends, seen from a three-quarter view, pale polished silver, slightly tarnished in the hollows.` |
| `ware_gold.webp` | Standard | `real gold ingots stacked crosswise, three bars, each a proper cast ingot with a flat top, sloping sides and clean trapezoid ends, seen from a three-quarter view, warm rich old gold.` |
| `ware_granit.webp` | Standard | `a heap of roughly broken granite blocks with sharp edges, clearly granite: coarse speckled grain of pink, grey and black crystals with tiny glinting mica, piled like quarry stones.` |
| `ware_gerste.webp` | Standard | `one upright sheaf of ripe barley tied around the middle with a straw band, golden pale stalks, ears with very long fine awns fanning out at the top.` |
| `ware_stoff.webp` | Standard | `a neat stack of folded woven linen and wool cloths in natural cream, madder red and woad blue, one cloth draped loosely over the front showing the weave and soft folds.` |
| `ware_weingeist.webp` | Etikett | `a stout glass bottle of clear spirit with a cork stopper sealed with wax, like a potion, with one aged paper label showing a small friendly ghost drawn as a simple black late medieval woodcut print, no letters.` |
| `ware_duennbier.webp` | Standard | `a wooden stave tankard with iron hoops and a handle, filled with pale thin beer and topped with a clear white crown of foam rising over the rim, one drop running down.` |
| `ware_blume_der_zwietracht.webp` | Standard | `one single sinister flower with large bright crimson and magenta petals with glowing pale edges and a yellow-green heart, thorny light green curling stem, painted clearly much brighter than the background so that its outline reads at once.` |
| `ware_silberkette.webp` | Standard | `an elegant silver necklace made by a jeweller, laid in a graceful open loop, delicate but clearly readable decorated links and small silver ornaments, one drop-shaped silver pendant with fine filigree in the centre, polished bright silver.` |
| `ware_saeule.webp` | Standard | `one tall slender stone column seen from slightly below, its moulded square base and round foot large and clear at the bottom, the smooth straight shaft with natural proportions rising up and running out of the top of the picture, pale limestone.` |
| `ware_gegengift.webp` | Etikett | `a green glass medicine bottle with a cork stopper sealed with red wax, with one aged paper label showing a coiled snake drawn as a simple black woodcut print and struck through by one bold red diagonal cross, no letters.` |
| `ware_hetzschrift.webp` | Etikett | `a torn broadsheet of rough paper nailed to a wooden board with one iron nail, covered with dense rows of small illegible scribbled handwriting in black ink and one larger illegible headline line, a few angry underlines and one red ink smear at the edge, the writing is only suggested and cannot be read.` |
| `ware_moschusduft.webp` | Standard | `a small precious perfume bottle of dark amber glass in a silver mount with a silver stopper, late medieval, warm brown fragrant liquid inside, a small dark fragrant musk pod on a scrap of fur beside it.` |
| `ware_goldkette.webp` | Standard | `a precious gold necklace made by a goldsmith, laid in a graceful open loop, broad ornate gold links set with small sapphires, and one large oval ruby in a gold setting hanging as pendant in the centre with a pearl drop below, warm old gold.` |
| `ware_steinfigur.webp` | Standard | `a carved stone statue of a sitting lion on a small stone plinth, late medieval cathedral sculpture, pale sandstone with chisel marks, stylised curly mane, three-quarter view.` |

Die Ware hieß bis Datenversion 110 „Lumpen“; die Bildvorlage liegt außerhalb des Repositorys noch unter dem alten Namen (`ware_lumpen.png`).
