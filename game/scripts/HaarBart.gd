extends Node3D
## Bart-Baustein (Reichsgilde, Etappe H3 „Haar und Bärte ins Spiel“): EIN Baustein für alle Bärte eines Kopfes, aus der Charakter-Werkstatt
## (Bühne z_m1, Fassung 8) verdichtet. Aufgerufen wird er nur von der C#-Hülle `HaarBartKopf` (game/scripts/HaarBartKopf.cs).
##
## Dieser Knoten ist der KOPFHALTER: er steht im Kopfraum der Werkstatt (Meter, Ursprung = Ursprung des Kopf-Modells, Modell dort mit Maßstab 0,1),
## folgt dem Kopf und trägt Zöpfe, Gesichtsknochen und die Haar-Knoten (unter dem Sim-Halter, der dem Halter jedes Bild nachgeführt wird).
## Aus der Werkstatt NICHT übernommen: Schalter (K27/K29, Raster, Messung, Mimik-Tasten), fester 60-Hz-Takt über Engine.time_scale (würde das ganze
## Spiel verlangsamen; stattdessen die Zeitkorrektur je Bild), Bandfang, Mundmaske (nur bei offenem Mund), Naht-/Straehnenzopf, Menschenfigur.
## Die Haarfarbe ist ein Instanzparameter (`haarfarbe`, linear) je Knoten, nicht global.

const TEILE := ["haupt", "uebergang", "schnauzer", "wange", "kinn", "kotelette"]
const SHADER_STRAND := "res://assets/shader/haar_strand.gdshader"
const SHADER_DECAL := "res://assets/shader/haar_decal.gdshader"
const SHADER_ZOPF := "res://assets/shader/haar_zopf.gdshader"
const SHADER_MUND := "res://assets/shader/haar_mundraum.gdshader"
const HAARFARBE := "haarfarbe"

# Physik je Teil: [globale Formerhaltung, lokale Formerhaltung, vsp]
const P_ANPASS := {"haupt": [0.30, 0.55, 0.2], "uebergang": [0.30, 0.60, 0.25], "kotelette": [0.90, 0.90, 0.90], "kinn": [0.90, 0.90, 0.90], "wange": [0.90, 0.90, 0.90], "schnauzer": [0.95, 0.9, 0.9]}
const P_RANGE := {"haupt": 0.40, "uebergang": 0.45, "kotelette": 1.0, "kinn": 1.0, "wange": 1.0, "schnauzer": 1.0}
const P_SCHWER := {"haupt": 1.5, "uebergang": 1.3, "kotelette": 0.3, "kinn": 0.3, "wange": 0.3, "schnauzer": 0.1}
const P_DAEMPF := {"haupt": 0.25, "uebergang": 0.25, "kotelette": 0.3, "kinn": 0.3, "wange": 0.3, "schnauzer": 0.3}
const BART_KOLL_UEBERSPRINGEN := 3
const BART_LAENGEN_ITERATIONEN := 6
const BART_LOKAL_ITERATIONEN := 4
const ZK_KETTEN := ["links", "mitte", "rechts"]
const ZK_SCHWERKRAFT := 6.0
const ZOPF_VERSCHIEBUNG_ZWERG := {"links": Vector3(-0.07, -0.84, -0.69), "mitte": Vector3(0.52, -1.67, 1.18), "rechts": Vector3(1.21, -0.68, -1.29)}
const K_SCHWUNG := 3.0       # Zopfkette: Mitnahme der Kopfbeschleunigung
const K_FILTER := 0.08       # Zopfkette: Glättung der Beschleunigung
const K_ZETA := 0.28
const K_SPITZE_T := 0.85
const K_WURZEL_F := 1.5
const HAUT_ROT := Color(0.46, 0.10, 0.08)
const TAKT := 1.0 / 60.0

var _ordner := ""
var _daten := {}                 # Eintrag des Kopfes aus haar_baerte.json
var _rezept := {}                # Eintrag des Barts
var _physik := {}
var _cache := ""
var _sim_halter: Node3D
var _welt: Node3D                # Wurzel der Kollider (top_level, Welt)
var _gk: Skeleton3D
var _haare: Array = []           # TressFXHair-Knoten
var _haar_mats: Array = []
var _mats_korr: Array = []
var _decal_mat: ShaderMaterial
var _kopf_mi: MeshInstance3D
var _zopf_node: Node3D
var _skel: Skeleton3D
var _zk := {}
var _koll_hals: Node3D
var _koll_huelle: Node3D
var _farbe := Color(0.459, 0.240, 0.109)
# Zeilen in kopfdaten.bin (Werkstatt v8, FORMEN27, nullbasiert).
const IDLE_FORMEN := {
	"mouthSmileLeft": 0, "mouthSmileRight": 1, "cheekSquintLeft": 2, "cheekSquintRight": 3,
	"jawOpen": 4, "mouthFrownLeft": 7, "mouthFrownRight": 8, "mouthPressLeft": 9, "mouthPressRight": 10,
	"noseSneerLeft": 11, "noseSneerRight": 12, "mouthFunnel": 14,
	# Seitlicher Mundversatz liegt nur in den Gesichtsknochen vor.
	"mouthLeft": -1, "mouthRight": -1
}
var _form_index := {}
var _formwerte := {}
var _mund_seitlich := {}
var _knochen_delta := {}
var _mund_delta := {}
var _gewichte := PackedFloat32Array()
var _kinn := Vector3.ZERO
var _k27_rest := PackedFloat32Array()
var _k27_ring := PackedInt32Array()
var _k27_formtex: ImageTexture
var _k27_mu := Vector4(0.0, -0.028, 0.02, 0.005)
var _k27_mz := 0.105
var _bereit := false
var _editor_41d := false
var _letzt_us := 0
var _wurzel_hist := {}
var _acc_physik := 0.0

## Baut den Bart. `daten` = Eintrag des Kopfes in haar_baerte.json, `rezept` = Eintrag des Barts, `kopf_mi` = Haut-Netz (Decal als Zweitschicht).
## Gibt false zurück, wenn TressFX fehlt oder die Daten nicht ladbar sind (Bart bleibt dann weg, Meldung im Log).
func bauen(daten: Dictionary, rezept: Dictionary, datenstand: int, kopf_mi: MeshInstance3D, farbe: Color) -> bool:
	if not ClassDB.class_exists("TressFXHair"):
		push_warning("[haar] TressFX fehlt (game/addons/tressfx, tools/tressfx_holen.sh): kein Bart")
		return false
	_daten = daten
	_rezept = rezept
	_editor_41d = rezept.has("editor_lod") and get_viewport().has_meta("kopfeditor")
	_ordner = String(daten["ordner"])
	_kopf_mi = kopf_mi
	_farbe = farbe
	_cache = "user://haar_cache/%d/%s" % [datenstand, _ordner.trim_prefix("res://").replace("/", "_")]
	DirAccess.make_dir_recursive_absolute(_cache)
	_physik = _json(String(rezept.get("physik", "")), true)
	# Sim-Halter: Welt-Raum, folgt dem Kopfhalter jedes Bild
	_sim_halter = Node3D.new()
	_sim_halter.name = "SimHalter"
	_sim_halter.top_level = true
	add_child(_sim_halter)
	_sim_halter.global_transform = global_transform
	_welt = Node3D.new()
	_welt.name = "Kollider"
	_welt.top_level = true
	add_child(_welt)
	_gewichte.resize(16)
	if _kopf_mi != null:
		for form in IDLE_FORMEN:
			var idx := _kopf_mi.find_blend_shape_by_name(form)
			if idx >= 0:
				_form_index[form] = idx
	if not _daten.get("zwergin", false):
		_gk = _gesichtsknochen_bauen(_sim_halter)
	_kopfdaten_laden()
	_haut_laden()
	_decal_bauen()
	if _daten.get("zwergin", false):
		return _zwergin_bauen()
	var zahl := 0
	for teil in TEILE:
		var tfx := _entpacken(String(rezept["dateimuster"]).replace("{teil}", teil))
		if tfx == "":
			continue
		for ende in [".tfxbone", ".anker"]:
			_entpacken(String(rezept["dateimuster"]).replace("{teil}", teil).replace(".tfx", ende))
		_bart_bauen(teil, tfx)
		zahl += 1
	if zahl == 0:
		push_warning("[haar] keine Bartdateien in " + _ordner)
		return false
	_kollider_bauen()
	if bool(rezept.get("zopf", false)):
		_zoepfe_bauen()
	farbe_setzen(farbe)
	_bereit = true
	print("[haar] Bart gebaut: ", rezept.get("name", ""), " Teile=", zahl, " Zopfketten=", _zk.size(), " Skala=", global_transform.basis.get_scale())
	return true

# Die Zwerginnen haben einen gemeinsamen Hauptteil pro Form. Eine Zeile des
# Ankerbilds speichert Hautdreieck und baryzentrische Gewichte jeder Wurzel.
var _bart_formen := PackedInt32Array()
var _bart_gewichte := PackedFloat32Array()
var _kinnnetz := PackedFloat32Array()

func _zwergin_bauen() -> bool:
	if _kopf_mi == null or _k27_formtex == null:
		return false
	var teil := String(_rezept["dateimuster"]).replace("{teil}", "haupt")
	var tfx := _entpacken(teil)
	var ankerpfad := _entpacken(teil.replace(".tfx", ".anker"))
	if tfx == "" or ankerpfad == "" or _entpacken(teil.replace(".tfx", ".tfxbone")) == "":
		return false
	var roh := FileAccess.get_file_as_bytes(ankerpfad)
	var n := int(roh.size() / 32)
	if n == 0 or roh.size() != n * 32:
		return false
	var quelle := FileAccess.open(tfx, FileAccess.READ)
	if quelle == null or quelle.get_length() < 160 or n > 8192:
		return false
	quelle.seek(4)
	if quelle.get_32() != n or quelle.get_32() != 32:
		return false
	var anker := ImageTexture.create_from_image(Image.create_from_data(2, n, false, Image.FORMAT_RGBAF, roh))
	var kurz := String(_rezept["profil"]) == "zwergin_flaum"
	for form in _daten["formen"]:
		_bart_formen.append(_kopf_mi.find_blend_shape_by_name(String(form)))
	if _bart_formen.size() != 16:
		return false
	_bart_gewichte.resize(16)
	if not _band_bauen(String(_rezept["profil"]), tfx, anker, 0.00060 if kurz else 0.00067):
		return false
	if not _haare[0].call("KinnBinden", roh.to_float32_array(), _kinnnetz):
		return false
	_kinnnetz = PackedFloat32Array()
	_decal_mat.set_shader_parameter("staerke", 0.76 if kurz else 0.82)
	farbe_setzen(_farbe)
	set_physics_process(false)
	_bereit = true
	return true

func _bartformen_folgen() -> void:
	var neu := false
	for i in _bart_formen.size():
		var idx := _bart_formen[i]
		var wert := _kopf_mi.get_blend_shape_value(idx) if idx >= 0 else 0.0
		if _bart_gewichte[i] != wert:
			_bart_gewichte[i] = wert
			neu = true
	if neu:
		_haare[0].call("KinnSetzen", _bart_gewichte)

func _band_material_setzen(mat: ShaderMaterial) -> void:
	_haar_mats[0] = mat

func _band_bauen(form: String, tfx: String, anker: ImageTexture, radius: float) -> bool:
	var mat := ShaderMaterial.new()
	mat.shader = load("res://assets/shader/haar_band.gdshader")
	mat.set_shader_parameter("fiber_radius", radius)
	mat.set_shader_parameter("kinnanker", anker != null)
	if anker != null:
		mat.set_shader_parameter("anker", anker)
		mat.set_shader_parameter("formtex", _k27_formtex)
		mat.set_shader_parameter("formw", _bart_gewichte)
	_haar_mats.append(mat)
	var regler: Node = load("res://scripts/HaarBartPhysik.cs").new()
	add_child(regler)
	if not regler.call("Einrichten", _sim_halter, mat, form, tfx):
		return false
	_haare.append(regler)
	set_physics_process(false)
	return true

## Eigene Instanz für Kopfhaar. Der Bart behält sein Overlay und seine eigene Farbe.
var _skalp: Material
var _ansatz: ShaderMaterial

func frisur_bauen(ordner: String, cache: String, form: String, haut: Material, farbe: Color) -> bool:
	if not get_meta("ruheform", false) and not ClassDB.class_exists("TressFXHair"):
		return false
	_ordner = ordner
	_cache = cache
	var tfx := cache + "/" + form + ".tfx"
	var bindung := _entpacken(form + ".tfxbone")
	var ankerpfad := cache + "/" + form + ".anker"
	var decal := load(ordner + form + ".png") as Texture2D
	if tfx == "" or bindung == "" or ankerpfad == "" or decal == null:
		return false
	var d := FileAccess.open(ankerpfad, FileAccess.READ)
	if d == null or d.get_length() == 0 or d.get_length() % 32 != 0:
		return false
	var n := int(d.get_length() / 32)
	# HaarAnpassung hat die Wurzeln bereits in die TFX-Ruheform eingepasst.
	if n > 8192:
		return false
	_sim_halter = Node3D.new()
	_sim_halter.top_level = true
	add_child(_sim_halter)
	_sim_halter.global_transform = global_transform
	if not _band_bauen(form, tfx, null, 0.00094):
		return false
	set_process(false)
	set_physics_process(false)
	# Arbeitsfiguren tragen denselben Ansatz bereits auf dem Skalpnetz des Haarhalters.
	if haut == null:
		farbe_setzen(farbe)
		_bereit = true
		return true
	_skalp = haut
	_ansatz = ShaderMaterial.new()
	_ansatz.shader = load("res://assets/shader/haar_ansatz.gdshader")
	_ansatz.set_shader_parameter("ansatz", decal)
	_ansatz.next_pass = haut.next_pass
	haut.next_pass = _ansatz
	farbe_setzen(farbe)
	_bereit = true
	return true

func farbe_setzen(farbe: Color) -> void:
	_farbe = farbe
	# Ein Color kann als 3D-Materialparameter nochmals linearisiert werden. Der vec4 bekommt
	# die Zahlen direkt, auch beim Wechsel zwischen Material- und Instanzparameter.
	var rgb := farbe.srgb_to_linear()
	var lin := Vector4(rgb.r, rgb.g, rgb.b, rgb.a)
	if _ansatz != null:
		_ansatz.set_shader_parameter(HAARFARBE, lin)
	# TressFXHair ist ein Node3D, kein GeometryInstance3D: der Instanzparameter geht dort nicht. Darum hat jeder Bart ein eigenes Strähnen-Shader-Objekt,
	# in dem `haarfarbe` ein gewöhnlicher Parameter ist (siehe _strand_shader); die übrigen Netze (Haut-Decal, Zöpfe) nehmen den Instanzparameter.
	for m in _haar_mats:
		(m as ShaderMaterial).set_shader_parameter(HAARFARBE, lin)
	if _kopf_mi != null:
		_kopf_mi.set_instance_shader_parameter(HAARFARBE, lin)
	if _zopf_mat != null:
		_zopf_mat.set_shader_parameter(HAARFARBE, lin)
	if _zopf_node != null:
		for mi in _zopf_node.find_children("*", "MeshInstance3D", true, false):
			(mi as GeometryInstance3D).set_instance_shader_parameter(HAARFARBE, lin)

## Werte eines Haar-Materials per Name setzen (Abstimmung, `--haarwert`).
func wert_setzen(name: String, wert: float) -> void:
	for m in _haar_mats:
		(m as ShaderMaterial).set_shader_parameter(name, wert)
	if _zopf_mat != null and name.begins_with("zopf_"):
		_zopf_mat.set_shader_parameter(name.substr(5), wert)

func sichtbar_setzen(an: bool) -> void:
	visible = an
	if _decal_mat != null and _kopf_mi != null:
		_kopf_mi.material_overlay = _decal_mat if an else null

func haar_anzahl() -> int:
	return _haare.size()

func _exit_tree() -> void:
	if _skalp != null and _skalp.next_pass == _ansatz:
		_skalp.next_pass = _ansatz.next_pass
	if _kopf_mi != null and is_instance_valid(_kopf_mi):
		_kopf_mi.material_overlay = null
		_kopf_mi.set_instance_shader_parameter("hals_bart", false)

# ---------- Dateien ----------

func _json(rel: String, ordner_rel: bool) -> Dictionary:
	if rel == "":
		return {}
	var pfad := (_ordner + rel) if ordner_rel else rel
	if not FileAccess.file_exists(pfad):
		return {}
	var j: Variant = JSON.parse_string(FileAccess.get_file_as_string(pfad))
	return j if j is Dictionary else {}

## Entpackt <ordner>/<rel>.gz nach user://haar_cache/... und gibt den Pfad zurück ("" wenn es die Datei nicht gibt). Die Namen bleiben gleich,
## weil TressFX .tfxbone und .anker aus dem Namen der .tfx ableitet. Ein neuer Datenstand (haar_baerte.json) legt einen neuen Cache-Ordner an.
func _entpacken(rel: String) -> String:
	var quelle := _ordner + rel + ".gz"
	if not FileAccess.file_exists(quelle):
		return ""
	var ziel := _cache + "/" + rel
	if not FileAccess.file_exists(ziel):
		var roh := FileAccess.get_file_as_bytes(quelle).decompress_dynamic(-1, FileAccess.COMPRESSION_GZIP)
		var f := FileAccess.open(ziel, FileAccess.WRITE)
		if f == null or roh.is_empty():
			push_warning("[haar] kann nicht entpacken: " + quelle)
			return ""
		f.store_buffer(roh)
		f.close()
	return ziel

# ---------- Gesichtsknochen, Kopfdaten ----------

func _gesichtsknochen_bauen(eltern: Node3D) -> Skeleton3D:
	var daten := _json(String(_daten["knochen"]), true)
	if daten.is_empty():
		return null
	return _skelett_bauen(daten["knochen"], eltern)

func _skelett_bauen(knochen: Array, eltern: Node3D) -> Skeleton3D:
	var skel := Skeleton3D.new()
	skel.name = "Gesichtsknochen"
	eltern.add_child(skel)
	skel.add_bone("BK_Kopf")
	skel.set_bone_rest(0, Transform3D(Basis.IDENTITY, Vector3.ZERO))
	skel.set_bone_pose_position(0, Vector3.ZERO)
	for b in knochen:
		var idx := skel.get_bone_count()
		skel.add_bone(String(b["name"]))
		var a: Array = b["anker"]
		var anker := Vector3(a[0], a[1], a[2])
		skel.set_bone_rest(idx, Transform3D(Basis.IDENTITY, anker))
		skel.set_bone_pose_position(idx, anker)
		var delta := {}
		for form in _form_index:
			var d: Array = b["formen"].get(form, [])
			if d.size() == 3:
				delta[form] = Vector3(d[0], d[1], d[2])
				# Für Formen ohne Texturzeile das Lippenhindernis mit den Mundwinkeln verschieben.
				if IDLE_FORMEN[form] < 0 and b["name"] in ["BK_Mundwinkel_L", "BK_Mundwinkel_R"]:
					_mund_seitlich[form] = _mund_seitlich.get(form, Vector3.ZERO) + delta[form] * 0.5
		_knochen_delta[idx] = delta
	# ein winziges gebundenes Netz hält die Skelett-Aktualisierung des Addons am Laufen (Test 25 der Werkstatt)
	var mi := MeshInstance3D.new()
	var am := ArrayMesh.new()
	var arr := []
	arr.resize(Mesh.ARRAY_MAX)
	arr[Mesh.ARRAY_VERTEX] = PackedVector3Array([Vector3.ZERO, Vector3(0.001, 0, 0), Vector3(0, 0.001, 0)])
	arr[Mesh.ARRAY_BONES] = PackedInt32Array([0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0])
	arr[Mesh.ARRAY_WEIGHTS] = PackedFloat32Array([1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0])
	am.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arr)
	mi.mesh = am
	mi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	skel.add_child(mi)
	mi.skeleton = mi.get_path_to(skel)
	mi.skin = skel.create_skin_from_rest_transforms()
	return skel

# Die Werkstatt hat je nach Kopf eine andere Topologie und Formreihenfolge.
# Deshalb direkt die erste Hautoberfläche nehmen, genau wie das Kopf-Decal.
var _haut := PackedByteArray()
var _dreiecke := PackedInt32Array()
var _punkte := 0
var _hautformen := PackedStringArray()
var _hautwerte := PackedFloat32Array()

func _haut_laden() -> void:
	if _kopf_mi == null or _kopf_mi.mesh == null or _daten.get("zwergin", false):
		return
	var mesh := _kopf_mi.mesh as ArrayMesh
	if mesh == null or mesh.get_surface_count() == 0:
		return
	var netz := mesh.surface_get_arrays(0)
	var formen := mesh.surface_get_blend_shape_arrays(0)
	var ruhe: PackedVector3Array = netz[Mesh.ARRAY_VERTEX]
	_dreiecke = netz[Mesh.ARRAY_INDEX]
	_punkte = ruhe.size()
	_hautwerte.resize(16)
	# Modell -> Werkstatt (KopfraumFaktor). In NORMALIZED stehen absolute Ziele.
	var mass := Transform3D.IDENTITY.scaled(Vector3.ONE * 0.1)
	_haut = (mass * ruhe).to_byte_array()
	for form in _form_index:
		var idx: int = _form_index[form]
		if idx >= formen.size():
			continue
		var delta: PackedVector3Array = formen[idx][Mesh.ARRAY_VERTEX]
		if mesh.blend_shape_mode == Mesh.BLEND_SHAPE_MODE_NORMALIZED:
			for i in _punkte:
				delta[i] -= ruhe[i]
		_hautformen.append(form)
		_haut.append_array((mass * delta).to_byte_array())

	_lippen_laden()

# Die 24 offenen Kanten am Mund der v6-Köpfe. Innenflächen und UV-Nähte
# außerhalb der Mundregion spielen für den Lippenschutz keine Rolle.
var _lippenformen := PackedVector4Array()
var _lippen := PackedVector4Array()

func _lippen_laden() -> void:
	var haut := _haut.to_vector3_array()
	var rand := {}
	for i in range(0, _dreiecke.size(), 3):
		for j in 3:
			var a := _dreiecke[i + j]
			var b := _dreiecke[i + (j + 1) % 3]
			var kante := Vector2i(mini(a, b), maxi(a, b))
			if rand.has(kante):
				rand.erase(kante)
			else:
				rand[kante] = true
	var mund: Array[Vector2i] = []
	for kante in rand:
		var p: Vector3 = (haut[kante.x] + haut[kante.y]) * 0.5
		if absf(p.x) < 0.035 and p.y > -0.050 and p.y < -0.010 and p.z > 0.080:
			mund.append(kante)
	if mund.size() != 24:
		return # Andere Topologie: beim bewegten Mundhindernis bleiben.
	for i in _hautformen.size() + 1:
		for kante in mund:
			var a: Vector3 = haut[i * _punkte + kante.x]
			var b: Vector3 = haut[i * _punkte + kante.y]
			_lippenformen.append(Vector4(a.x, a.y, b.x, b.y))
	_lippen = _lippenformen.slice(0, 24)

func _lippen_folgen() -> void:
	for j in _lippen.size():
		var kante := _lippenformen[j]
		for i in _hautformen.size():
			if _hautwerte[i] != 0.0:
				kante += _lippenformen[24 * (1 + i) + j] * _hautwerte[i]
		_lippen[j] = kante

func _lippenschutz(mat: ShaderMaterial) -> void:
	if not _lippen.is_empty():
		mat.set_shader_parameter("lippen", _lippen)
		mat.set_shader_parameter("lippenrand", true)

func _wurzeln_setzen(tfx: String, mat: ShaderMaterial) -> void:
	if _haut.is_empty():
		return
	var bild: PackedFloat32Array = get_parent().call("BartWurzeln", FileAccess.get_file_as_bytes(tfx), _haut, _dreiecke, _punkte)
	if bild.is_empty():
		push_warning("[haar] Ungültige Hautbindung für " + tfx)
		return
	var breite := 1 + _hautformen.size()
	var n := int(bild.size() / (4 * breite))
	var img := Image.create_from_data(breite, n, false, Image.FORMAT_RGBAF, bild.to_byte_array())
	mat.set_shader_parameter("wurzelbild", ImageTexture.create_from_image(img))
	mat.set_shader_parameter("hautwerte", _hautwerte)
	mat.set_shader_parameter("wurzel_haut", 1.0)
	_lippenschutz(mat)

func _kopfdaten_laden() -> void:
	var pfad := _entpacken(String(_daten["kopfdaten"]))
	if pfad == "":
		return
	var d := FileAccess.open(pfad, FileAccess.READ)
	var nv := d.get_32()
	var nt := d.get_32()
	var ns := d.get_32()
	var nv0 := d.get_32()
	var nr := d.get_32()
	_k27_ring.clear()
	for i in nr:
		_k27_ring.append(d.get_32())
	_k27_rest = d.get_buffer(nv * 12).to_float32_array()
	d.get_buffer(nt * 12)
	var floats := PackedFloat32Array()
	floats.resize(nv * 4 * (ns + 1))
	for v in nv:
		floats[v * 4] = _k27_rest[v * 3]
		floats[v * 4 + 1] = _k27_rest[v * 3 + 1]
		floats[v * 4 + 2] = _k27_rest[v * 3 + 2]
	for s in ns:
		var arr := d.get_buffer(nv * 12).to_float32_array()
		if s in IDLE_FORMEN.values():
			var ring := PackedVector3Array()
			for v in _k27_ring:
				ring.append(Vector3(arr[v * 3], arr[v * 3 + 1], arr[v * 3 + 2]))
			_mund_delta[s] = ring
		for v in nv:
			var o: int = (nv * (s + 1) + v) * 4
			floats[o] = arr[v * 3]
			floats[o + 1] = arr[v * 3 + 1]
			floats[o + 2] = arr[v * 3 + 2]
	if _daten.get("zwergin", false):
		_kinnnetz = floats
	_k27_formtex = ImageTexture.create_from_image(Image.create_from_data(nv, ns + 1, false, Image.FORMAT_RGBAF, floats.to_byte_array()))
	_mund_nachfuehren()

# Dieselben Werte wie auf der Haut. Aus der Ruhelage berechnen, damit sich kein Versatz aufsummiert.
func _mimik_nachfuehren() -> void:
	var neu := false
	for form in _form_index:
		var w := _kopf_mi.get_blend_shape_value(_form_index[form])
		var slot: int = IDLE_FORMEN[form]
		if w != _formwerte.get(form, 0.0):
			_formwerte[form] = w
			if slot >= 0:
				_gewichte[slot] = w
			neu = true
	if not neu:
		return
	for idx in _knochen_delta:
		var d := Vector3.ZERO
		var formen: Dictionary = _knochen_delta[idx]
		for form in formen:
			d += (formen[form] as Vector3) * float(_formwerte.get(form, 0.0))
		_gk.set_bone_pose_position(idx, _gk.get_bone_rest(idx).origin + d)
		if _gk.get_bone_name(idx) == "BK_Kinn_M":
			_kinn = d
	_mund_nachfuehren()
	for i in _hautformen.size():
		_hautwerte[i] = _formwerte.get(_hautformen[i], 0.0)
	_lippen_folgen()
	for m in _haar_mats:
		_lippenschutz(m as ShaderMaterial)
		(m as ShaderMaterial).set_shader_parameter("hautwerte", _hautwerte)
		(m as ShaderMaterial).set_shader_parameter("formw", _gewichte)
		(m as ShaderMaterial).set_shader_parameter("mund", _k27_mu)
		(m as ShaderMaterial).set_shader_parameter("mund_z", _k27_mz)

# Hautanker und Lippenhindernis auf denselben verformten Mundring legen.
func _mund_nachfuehren() -> void:
	if _k27_ring.is_empty():
		return
	var klein := Vector3.INF
	var gross := -Vector3.INF
	var zs := 0.0
	for i in _k27_ring.size():
		var v := _k27_ring[i] * 3
		var p := Vector3(_k27_rest[v], _k27_rest[v + 1], _k27_rest[v + 2])
		for slot in _mund_delta:
			p += (_mund_delta[slot] as PackedVector3Array)[i] * _gewichte[slot]
		klein = klein.min(p)
		gross = gross.max(p)
		zs += p.z
	var versatz := Vector3.ZERO
	for form in _mund_seitlich:
		versatz += (_mund_seitlich[form] as Vector3) * float(_formwerte.get(form, 0.0))
	var mitte := (klein + gross) * 0.5 + versatz
	var radius := (gross - klein) * 0.5
	_k27_mu = Vector4(mitte.x, mitte.y, radius.x + 0.001, radius.y + 0.0005)
	_k27_mz = zs / float(_k27_ring.size()) - 0.002 + versatz.z

# ---------- Decal ----------

func _decal_bauen() -> void:
	if _kopf_mi == null:
		return
	_decal_mat = ShaderMaterial.new()
	_decal_mat.shader = load(SHADER_DECAL)
	_decal_mat.set_shader_parameter("bart", load(_ordner + String(_rezept["decal"])))
	_decal_mat.set_shader_parameter("lippenabstand", load(_ordner + String(_daten["lippenabstand"])))
	_decal_mat.set_shader_parameter("lip_sc", 1.0)
	_kopf_mi.material_overlay = _decal_mat
	_kopf_mi.set_instance_shader_parameter("hals_bart", true)

# ---------- Haar-Knoten ----------

var _strand_shader: Shader
var _zopf_mat: ShaderMaterial

## Strähnen-Shader dieses Barts: der Code von haar_strand.gdshader, nur mit `haarfarbe` als gewöhnlichem Parameter statt als Instanzparameter.
func _strand_shader_holen() -> Shader:
	if _strand_shader == null:
		var code: String = (load(SHADER_STRAND) as Shader).code
		code = code.replace("instance uniform vec4 haarfarbe", "uniform vec4 haarfarbe")
		_strand_shader = Shader.new()
		_strand_shader.code = code
	return _strand_shader

func _haar_material(teil: String) -> ShaderMaterial:
	var m := ShaderMaterial.new()
	m.shader = _strand_shader_holen()
	m.set_shader_parameter("formtex", _k27_formtex)
	m.set_shader_parameter("korrektur", 1.0)
	m.set_shader_parameter("formw", _gewichte)
	m.set_shader_parameter("anker", ImageTexture.create_from_image(Image.create(12, 1, false, Image.FORMAT_RGBAF)))
	m.set_shader_parameter("mund", _k27_mu)
	m.set_shader_parameter("mund_z", _k27_mz)
	m.set_shader_parameter("tip_percentage", 0.5)
	m.set_shader_parameter("fiber_radius", 0.0008 if teil != "schnauzer" else 0.001)
	m.set_shader_parameter("fiber_ratio", 0.4)
	m.set_shader_parameter("tip_fade", 0.3)
	if teil == "schnauzer":
		m.set_shader_parameter("fiber_radius", 0.0007)
		m.set_shader_parameter("fiber_ratio", 0.15)
		m.set_shader_parameter("tip_fade", 0.5)
	if teil == "kotelette" or teil == "kinn" or teil == "wange":
		m.set_shader_parameter("fiber_radius", 0.00045)
		m.set_shader_parameter("fiber_ratio", 0.12)
		m.set_shader_parameter("tip_fade", 0.55)
	m.set_shader_parameter("starr", 1.0 if teil == "schnauzer" else 0.0)
	m.set_shader_parameter("kand_n", 0)
	m.set_shader_parameter("k_diffuse", 0.30)
	m.set_shader_parameter("k_spec1", 0.01)
	m.set_shader_parameter("spec_exp1", 30.0)
	m.set_shader_parameter("k_spec2", 0.03)
	m.set_shader_parameter("spec_exp2", 12.0)
	m.set_shader_parameter("root_shadow", 0.4)
	m.set_shader_parameter("color_variation", 0.2)
	m.set_shader_parameter("wurzel_fade", 0.02)
	m.set_shader_parameter("mitnahme_voll", 0.4)
	m.set_shader_parameter("mitnahme_ende", 0.7)
	m.set_shader_parameter("wurzel_duenn", 0.6)
	var licht: Dictionary = _daten.get("material", {})      # Abstimmung auf das Licht der Szene (haar_baerte.json), z. B. k_diffuse im Editor
	for k in licht:
		m.set_shader_parameter(String(k), float(licht[k]))
	var dst: Dictionary = (_physik.get("darstellung", {}) as Dictionary).get(teil, {})
	for k in dst:
		m.set_shader_parameter(String(k), float(dst[k]))
	_haar_mats.append(m)
	return m

func _starr_regel(teil: String) -> Dictionary:
	var s: Variant = _physik.get("starr", null)
	if s is Dictionary and (s["teile"] as Array).has(teil):
		return s
	return {}

func _bart_bauen(teil: String, tfx: String) -> void:
	var h: Node3D = ClassDB.instantiate("TressFXHair")
	_sim_halter.add_child(h)
	h.set("import_scale", 1.0)
	var mat0 := _haar_material(teil)
	h.set_meta("teil", teil)
	h.set("material", mat0)
	if teil == "haupt":
		h.set("num_follow_hairs", 4)
		h.set("follow_radius", 0.0015)
		h.set("tip_separation", 0.3)
	elif teil == "kotelette" or teil == "kinn" or teil == "wange":
		h.set("num_follow_hairs", 3)
		h.set("follow_radius", 0.0015)
		h.set("tip_separation", 0.3)
	elif teil == "uebergang":
		h.set("num_follow_hairs", 4)
		h.set("follow_radius", 0.002)
		h.set("tip_separation", 0.2)
	else:
		h.set("num_follow_hairs", 2)
		h.set("follow_radius", 0.0012)
	var fo: Dictionary = (_physik.get("folge", {}) as Dictionary).get(teil, {})
	for fk in fo:
		if not String(fk).begins_with("_"):
			h.set(String(fk), fo[fk])
	var pa: Array = P_ANPASS[teil]
	var sr := _starr_regel(teil)
	var starr := not sr.is_empty()
	if starr:
		pa = [float(sr["global"]), float(sr["lokal"]), float(sr["vsp"])]
	h.set("global_stiffness", pa[0])
	h.set("global_range", float(sr["range"]) if starr else P_RANGE[teil])
	h.set("gravity", float(sr["schwerkraft"]) if starr else P_SCHWER[teil])
	h.set("damping", float(sr["daempfung"]) if starr else float(P_DAEMPF[teil]))
	h.set("local_stiffness", pa[1])
	h.set("vsp_coeff", pa[2])
	h.set("length_iterations", BART_LAENGEN_ITERATIONEN)
	h.set("local_iterations", BART_LOKAL_ITERATIONEN)
	h.set("fixed_timestep", true)        # fester 60-Hz-Takt im Addon (tools/tressfx/patches/fester_takt.patch): Werte sind die 60-Hz-Basiswerte, keine Zeitkorrektur nötig
	h.set("fixed_step_hz", 60.0)
	h.set("collision_skip_root_vertices", BART_KOLL_UEBERSPRINGEN if teil != "schnauzer" else 3)
	if _gk != null:
		h.set("hair_skeleton", _gk)
		h.set("tfxbone_path", tfx.replace(".tfx", ".tfxbone"))
	h.set("tfx_path", tfx)
	h.set_meta("mat", mat0)
	mat0.set_shader_parameter("folge_n", int(h.get("num_follow_hairs")) + 1)
	_wurzeln_setzen(tfx, mat0)
	if teil == "kotelette" or teil == "kinn" or teil == "wange":
		_anker_setzen(h, mat0)
	if _editor_41d:
		_vollbart_stufe(h, teil, mat0)
	_haare.append(h)

# Nur für die Vorschau des 41d. Ein Bit je globaler TressFX-Strähne.
# Die vier Teilnetze benutzen VERTEX_ID und lod_bucket als Adresse in der
# Positionstextur. Nur die Indexliste kürzen, niemals die Punkte umnummerieren.
func _vollbart_stufe(haar: Node3D, teil: String, mat: ShaderMaterial) -> void:
	var maske := Marshalls.base64_to_raw(String(_rezept["editor_lod"].get(teil, "")))
	var datei := FileAccess.open(String(haar.get("tfx_path")), FileAccess.READ)
	if datei == null or datei.get_length() < 160:
		return
	datei.seek(4)
	var leit := datei.get_32()
	var punkte := datei.get_32()
	var gruppe := int(haar.get("num_follow_hairs")) + 1
	var zahl := (leit - leit % 64 + 64) * gruppe
	if punkte != 16 or maske.size() * 8 != zahl:
		push_warning("[haar] 41d: unerwartete Daten für " + teil)
		return
	# Hauptteil, Übergang und Schnauzer haben keine Ankerdatei. Die
	# Mundkorrektur bleibt aktiv, die Suche im leeren Ankerbild entfällt.
	if teil in ["haupt", "uebergang", "schnauzer"]:
		mat.set_shader_parameter("kand_n", 0)
	var neu := {}
	for kind in haar.get_children(true):
		var mi := kind as MeshInstance3D
		if mi == null or mi.mesh == null or mi.mesh.get_surface_count() != 1:
			return
		var b := int(mi.get_instance_shader_parameter("lod_bucket"))
		var daten := mi.mesh.surface_get_arrays(0)
		var alt: PackedInt32Array = daten[Mesh.ARRAY_INDEX]
		var je := 6 * (punkte - 1)
		if b < 0 or b >= 4 or alt.size() * 4 != zahl * je:
			return
		var index := PackedInt32Array()
		for i in range(b, zahl, 4):
			if (maske[i >> 3] & (1 << (i & 7))) == 0:
				continue
			var ab := (i >> 2) * je
			index.append_array(alt.slice(ab, ab + je))
		if index.is_empty():
			return
		daten[Mesh.ARRAY_INDEX] = index
		var band := ArrayMesh.new()
		band.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, daten)
		neu[mi] = band
	if neu.size() == 4:
		for mi in neu:
			mi.mesh = neu[mi]

# Nach dem Ausschwingen bleibt die letzte Simulationstextur stehen.
# Zöpfe, Farbwechsel und Skinning laufen unabhängig weiter.
var _ruhe_41d := 0.0
var _pose_41d := Transform3D.IDENTITY
var _schlaeft_41d := false

func _vollbart_takt(dt: float) -> void:
	if _pose_41d != global_transform:
		_pose_41d = global_transform
		_ruhe_41d = 0.0
	else:
		_ruhe_41d += minf(dt, 4.0 * TAKT)
	var pause := _ruhe_41d >= 2.0
	if _schlaeft_41d == pause:
		return
	_schlaeft_41d = pause
	for haar in _haare:
		haar.set_process(not pause)
	for k in [_koll_hals, _koll_huelle]:
		if k != null:
			k.set_process(not pause)

func _anker_setzen(h: Node, m: ShaderMaterial) -> void:
	var pfad := String(h.get("tfx_path")).replace(".tfx", ".anker")
	if not FileAccess.file_exists(pfad):
		return
	var d := FileAccess.open(pfad, FileAccess.READ)
	var n := d.get_32()
	var vps := d.get_32()
	var roh := d.get_buffer(n * vps * 192)
	if _editor_41d and n > 0 and vps == 16 and roh.size() == n * vps * 192:
		# TressFX wiederholt die letzte Leitsträhne bis zur nächsten 64er-Grenze.
		# Einige ihrer Folgehaare bilden die Außenkante. Nur die zusätzlichen
		# Texturzeilen erhalten eine Kopie des zugehörigen letzten Hautankers.
		var letzte := roh.slice((n - 1) * vps * 192)
		var zusatz := 64 - (n % 64)
		for i in zusatz:
			roh.append_array(letzte)
		n += zusatz
	m.set_shader_parameter("anker", ImageTexture.create_from_image(Image.create_from_data(12 * vps, n, false, Image.FORMAT_RGBAF, roh)))
	m.set_shader_parameter("kand_n", 6)
	var teil := String(h.get_meta("teil", ""))
	m.set_shader_parameter("klar_min", 0.0010 if teil == "schnauzer" else 0.0006)
	m.set_shader_parameter("schnurr_hoch", 1.0 if teil in ["schnauzer", "kinn", "wange"] else 0.0)
	m.set_shader_parameter("korrektur", 1.0)

# ---------- Kollider ----------

func _kollider_bauen() -> void:
	if not ClassDB.class_exists("TressFXCollisionMesh"):
		return
	var kms: Array = []
	var cm := CapsuleMesh.new()
	cm.radius = 0.045
	cm.height = 0.26
	_koll_hals = ClassDB.instantiate("TressFXCollisionMesh")
	_koll_hals.set("mesh", cm)
	_koll_hals.set("push_limit", 0.25)
	_welt.add_child(_koll_hals)
	kms.append(_koll_hals)
	var huelle := _entpacken(String(_daten["huelle"]))
	if huelle != "" and _gk != null:
		_koll_huelle = ClassDB.instantiate("TressFXCollisionMesh")
		_koll_huelle.set("hair_skeleton", _gk)
		_koll_huelle.set("tfxmesh_path", huelle)
		_koll_huelle.set("num_cells_x", 96)
		_koll_huelle.set("push_limit", 0.25)
		_koll_huelle.set("collision_margin", 0.0)
		_welt.add_child(_koll_huelle)
		kms.append(_koll_huelle)
	for h in _haare:
		h.set("collision_meshes", kms)
	_hals_nachfuehren()

## Halskapsel: bleibt senkrecht unter dem Ursprung des Kopfhalters (Werkstatt: Welt-fest unter dem Kopf, der sich nur dreht und nickt).
func _hals_nachfuehren() -> void:
	if _koll_hals == null:
		return
	var s := global_transform.basis.get_scale().y
	_koll_hals.global_transform = Transform3D(Basis.IDENTITY, global_position + Vector3(0.0, -0.175, 0.005) * s)

func _kapsel() -> Array:
	var s := global_transform.basis.get_scale().y
	var o := global_position
	return [[o + Vector3(0.0, -0.045, 0.005) * s, o + Vector3(0.0, -0.305, 0.005) * s, 0.045 * s]]

# ---------- Zöpfe (Goldringe, Zopfkette) ----------

func _zoepfe_bauen() -> void:
	var pfad := _ordner + String(_daten.get("zopf_modell", ""))
	if not ResourceLoader.exists(pfad):
		push_warning("[haar] Zopfmodell fehlt: " + pfad)
		return
	var zopf := (load(pfad) as PackedScene).instantiate() as Node3D
	add_child(zopf)
	_zopf_node = zopf
	var sk := zopf.find_children("*", "Skeleton3D", true, false)
	if sk.size() > 0:
		_skel = sk[0] as Skeleton3D
		for n in ZOPF_VERSCHIEBUNG_ZWERG:
			var idx := _skel.find_bone("zopf_%s_01" % n)
			if idx < 0:
				continue
			var eltern := _skel.get_bone_parent(idx)
			var d: Vector3 = (ZOPF_VERSCHIEBUNG_ZWERG[n] as Vector3) / 1000.0
			var lokal := d
			if eltern >= 0:
				lokal = _skel.get_bone_global_rest(eltern).basis.inverse() * d
			_skel.set_bone_pose_position(idx, _skel.get_bone_rest(idx).origin + lokal)
	var zm: ShaderMaterial = null
	for mi in zopf.find_children("*", "MeshInstance3D", true, false):
		var m3 := mi as MeshInstance3D
		if m3 == null or m3.mesh == null:
			continue
		for s in m3.mesh.get_surface_count():
			var mat := m3.mesh.surface_get_material(s)
			if mat is StandardMaterial3D and String(mat.resource_name).find("Zopf") >= 0:
				if zm == null:
					var std := mat as StandardMaterial3D
					zm = ShaderMaterial.new()
					var zcode: String = (load(SHADER_ZOPF) as Shader).code
					zm.shader = Shader.new()
					zm.shader.code = zcode.replace("instance uniform vec4 haarfarbe", "uniform vec4 haarfarbe")
					_zopf_mat = zm
					var licht: Dictionary = _daten.get("material", {})
					for k in licht:
						zm.set_shader_parameter(String(k), float(licht[k]))
					zm.set_shader_parameter("haar_atlas", std.albedo_texture)
					zm.set_shader_parameter("schere", std.alpha_scissor_threshold)
					zm.set_shader_parameter("falten", 0.8)
				m3.set_surface_override_material(s, zm)
			elif mat is StandardMaterial3D:
				# Goldring: reines Metall spiegelt nur den dunklen Raum
				var gold := mat.duplicate() as StandardMaterial3D
				gold.metallic = 0.65
				gold.emission_enabled = true
				gold.emission = Color(0.55, 0.38, 0.12)
				gold.emission_energy_multiplier = 0.1
				m3.set_surface_override_material(s, gold)
	if _skel != null:
		_kette_aufbauen()

func _kette_aufbauen() -> void:
	_skel.modifier_callback_mode_process = Skeleton3D.MODIFIER_CALLBACK_MODE_PROCESS_PHYSICS
	var sk_h := global_transform.affine_inverse() * _skel.global_transform
	for n in ZK_KETTEN:
		var idx: Array[int] = []
		var rest_s: Array[Transform3D] = []
		for k in range(1, 7):
			var i := _skel.find_bone("zopf_%s_%02d" % [n, k])
			if i < 0:
				return
			idx.append(i)
			rest_s.append(_skel.get_bone_global_pose(i))
		var pts_s: Array[Vector3] = []
		for k in 6:
			pts_s.append(rest_s[k].origin)
		var achse6: Vector3 = (rest_s[5].basis * Vector3.UP).normalized()
		pts_s.append(rest_s[5].origin + achse6 * 0.03)
		var rest_h: Array[Vector3] = []
		var laengen: Array[float] = []
		for k in 7:
			rest_h.append(sk_h * pts_s[k])
		for k in 6:
			laengen.append(rest_h[k].distance_to(rest_h[k + 1]))
		var dir_s: Array[Vector3] = []
		for k in 6:
			dir_s.append((pts_s[k + 1] - pts_s[k]).normalized())
		var omega: Array[float] = []
		for k in 7:
			omega.append(TAU / K_SPITZE_T * (1.0 + K_WURZEL_F * (1.0 - float(k) / 6.0)))
		var p: Array[Vector3] = []
		var v: Array[Vector3] = []
		for k in 7:
			p.append(global_transform * rest_h[k])
			v.append(Vector3.ZERO)
		var elt := _skel.get_bone_parent(idx[0])
		_zk[n] = {"idx": idx, "rest_s": rest_s, "rest_h": rest_h, "len": laengen, "dir_s": dir_s, "omega": omega, "p": p, "v": v,
			"eltern_global": _skel.get_bone_global_pose(elt) if elt >= 0 else Transform3D.IDENTITY,
			"zeta": K_ZETA, "wurzel_hist": [p[0], p[0]], "a": Vector3.ZERO, "radius": 0.009 if n == "mitte" else 0.006}

func _kette_schritt() -> void:
	if _zk.is_empty():
		return
	var dt := 1.0 / 60.0
	var H := global_transform
	# Längen, Schwerkraft und Dicke gelten im Kopfmaß. Die Büste verkleinert den Kopf (0,9): Ohne den Maßstab wäre die Kette zu lang und knickte am mittleren Ring um 10 Grad.
	var s := H.basis.get_scale().y
	for n in _zk:
		var z: Dictionary = _zk[n]
		var p: Array = z["p"]
		var v: Array = z["v"]
		var rest_h: Array = z["rest_h"]
		var om: Array = z["omega"]
		var lang: Array = z["len"]
		var w0: Vector3 = H * ((rest_h[0] as Vector3) + _kinn)
		var hist: Array = z["wurzel_hist"]
		var a_roh: Vector3 = (w0 - 2.0 * (hist[0] as Vector3) + (hist[1] as Vector3)) / (dt * dt)
		z["wurzel_hist"] = [w0, hist[0]]
		z["a"] = (z["a"] as Vector3).lerp(a_roh, K_FILTER)
		var extra: Vector3 = -(K_SCHWUNG - 1.0) * (z["a"] as Vector3) + Vector3(0.0, -ZK_SCHWERKRAFT * s, 0.0)
		var alt: Array = p.duplicate()
		p[0] = w0
		v[0] = Vector3.ZERO
		var zeta: float = z["zeta"]
		for k in range(1, 7):
			var o: float = om[k]
			var ziel: Vector3 = H * ((rest_h[k] as Vector3) + _kinn + Vector3(0.0, ZK_SCHWERKRAFT / (o * o), 0.0))
			var acc: Vector3 = o * o * (ziel - (p[k] as Vector3)) + extra
			var vel: Vector3 = (v[k] as Vector3) + acc * dt
			vel *= exp(-2.0 * zeta * o * dt)
			v[k] = vel
			p[k] = (p[k] as Vector3) + vel * dt
		for durchgang in 3:
			for k in 6:
				var d: Vector3 = (p[k + 1] as Vector3) - (p[k] as Vector3)
				var l := d.length()
				if l > 1e-9:
					var korr := d * ((l - (lang[k] as float) * s) / l)
					if k == 0:
						p[k + 1] = (p[k + 1] as Vector3) - korr
					else:
						p[k] = (p[k] as Vector3) + korr * 0.5
						p[k + 1] = (p[k + 1] as Vector3) - korr * 0.5
			p[0] = w0
			_kette_kollision(z, p, s)
		for k in range(1, 7):
			v[k] = ((p[k] as Vector3) - (alt[k] as Vector3)) / dt
		_kette_knochen(z)

func _naechster_punkt(q: Vector3, a: Vector3, b: Vector3) -> Vector3:
	var ab := b - a
	var t := clampf((q - a).dot(ab) / maxf(ab.length_squared(), 1e-12), 0.0, 1.0)
	return a + ab * t

func _kette_kollision(z: Dictionary, p: Array, s: float) -> void:
	var r_zopf: float = (z["radius"] as float) * s
	for c in _kapsel():
		for k in range(1, 7):
			var q: Vector3 = p[k]
			var np := _naechster_punkt(q, c[0], c[1])
			var d := q - np
			var l := d.length()
			var grenze: float = (c[2] as float) + r_zopf
			if l < grenze:
				q = np + (d / maxf(l, 1e-9)) * grenze
			p[k] = q

func _kette_knochen(z: Dictionary) -> void:
	var inv_s := _skel.global_transform.affine_inverse()
	var p: Array = z["p"]
	var idx: Array = z["idx"]
	var rest_s: Array = z["rest_s"]
	var dir_s: Array = z["dir_s"]
	var eltern: Transform3D = z["eltern_global"]
	for k in 6:
		var ps: Vector3 = inv_s * (p[k] as Vector3)
		var pn: Vector3 = inv_s * (p[k + 1] as Vector3)
		var d := (pn - ps).normalized()
		var q := Quaternion(dir_s[k] as Vector3, d)
		var bas := Basis(q) * (rest_s[k] as Transform3D).basis
		var glob := Transform3D(bas, ps)
		var lokal := eltern.affine_inverse() * glob
		_skel.set_bone_pose_position(idx[k], lokal.origin)
		_skel.set_bone_pose_rotation(idx[k], lokal.basis.get_rotation_quaternion())
		eltern = glob

## Nur Prüfläufe: Abstand jedes Punkts der mittleren Kette zu seiner Ruhelage (mm, Kopfraum) und Neigung des Rings gegen den Zopf ringsum (Grad).
func zopf_messen() -> String:
	if not _zk.has("mitte"):
		return "keine Kette"
	var z: Dictionary = _zk["mitte"]
	var inv := global_transform.affine_inverse()
	var o: Array[Vector3] = []
	var text := ""
	for k in 7:
		o.append(inv * ((z["p"] as Array)[k] as Vector3))
		var d: Vector3 = (o[k] - ((z["rest_h"] as Array)[k] as Vector3) - _kinn) * 1000.0
		text += " (%.1f %.1f %.1f)" % [d.x, d.y, d.z]
	var ring: Vector3 = inv.basis * _skel.global_transform.basis * _skel.get_bone_global_pose((z["idx"] as Array)[3]).basis.y
	return "Ring %.1f Grad,%s" % [rad_to_deg(ring.angle_to(o[5] - o[2])), text]

func _zopf_wurzeln_nachfuehren() -> void:
	for n in _zk:
		var z: Dictionary = _zk[n]
		(z["p"] as Array)[0] = global_transform * (((z["rest_h"] as Array)[0] as Vector3) + _kinn)
		_kette_knochen(z)

# ---------- je Bild ----------

func _process(dt: float) -> void:
	if not _bereit:
		return
	if not _bart_formen.is_empty():
		_bartformen_folgen()
		return
	_mimik_nachfuehren()
	var jetzt := Time.get_ticks_usec()
	var echt := clampf(float(jetzt - _letzt_us) / 1.0e6, 0.0001, 0.25) if _letzt_us > 0 else 1.0 / 60.0
	_letzt_us = jetzt
	if _editor_41d:
		_vollbart_takt(dt)
	_hals_nachfuehren()
	# Takt mitzählen wie das Addon: nur in einem Takt-Bild rechnet die Simulation; der Sim-Halter tastet den Kopf nur dann ab, dazwischen schiebt der Shader
	# (kopf_delta) den Haaransatz mit dem Kopf mit. Sonst schwebt der Bart bei hoher Bildrate von der Haut weg.
	_acc_physik = minf(_acc_physik + echt, 0.25)
	if _acc_physik >= TAKT:
		_acc_physik -= TAKT
		_sim_halter.global_transform = global_transform
	var kw := global_transform
	var delta := kw * _sim_halter.global_transform.affine_inverse()
	var kw_p := Projection(kw)
	var kw_i := Projection(kw.affine_inverse())
	var hals: Variant = _kopf_mi.get_instance_shader_parameter("hals_rueck") if _kopf_mi != null else null
	for h in _haare:
		var m := (h as Node3D).get_meta("mat") as ShaderMaterial
		m.set_shader_parameter("hals_rueck", hals if hals is Vector4 else Vector4(0, 0, 0, 1))
		m.set_shader_parameter("kopf_delta", delta)
		m.set_shader_parameter("kopf_welt", kw_p)
		m.set_shader_parameter("kopf_welt_inv", kw_i)
	_zopf_wurzeln_nachfuehren()

func _physics_process(_dt: float) -> void:
	if _bereit:
		_kette_schritt()
