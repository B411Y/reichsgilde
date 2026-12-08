extends SceneTree
# Shader ohne Fenster auf Fehler prüfen. Aufruf (Zeitlimit setzen, Skriptpfad absolut, Godot verlangt dort kein res://):
#   Godot_console.exe --headless --path game --script <absoluter Pfad>/tools/feuer/shader_pruefen.gd [-- <Teil des Namens>]
# Was geprüft wird: Der Dummy-Renderer von `--headless` parst einen Shader erst, wenn man nach seinen Uniforms fragt
# (`get_shader_uniform_list()`); load() allein parst NICHT (Befund des Prüfers 08.12.2026). Darum ruft das Skript sie für jeden
# .gdshader auf. Ein Fehler kommt als "SHADER ERROR" mit Zeile auf stderr, auch einer in einer eingebundenen .gdshaderinc
# (dann beim einbindenden Shader). .gdshaderinc werden nur geladen, nicht selbst geparst. Übersetzt für die Grafikkarte wird
# nichts: Treiberfehler zeigt erst das Fenster.
# Rückgabecode: GDScript kann stderr nicht lesen; der Code ist nur 1, wenn eine Datei nicht lädt. Fehlerzahl: in der
# Ausgabe nach "SHADER ERROR" suchen (z. B. Select-String -Pattern 'SHADER ERROR'), 0 Treffer = in Ordnung. Die Meldungen
# zu fehlenden C#-Autoloads ("Failed to instantiate an autoload") sind ohne gebautes Spiel normal.
# Unterordner (realistisches_wasser, vorrat/…) werden mitgenommen. Am Ende: "[shader] a .gdshader geparst, b .gdshaderinc geladen".
var _shader := 0
var _inc := 0
var _nicht := 0
var _teil := ""

func _init() -> void:
	var args := OS.get_cmdline_user_args()
	if args.size() > 0:
		_teil = args[0]
	_ordner("res://assets/shader")
	print("[shader] ", _shader, " .gdshader geparst, ", _inc, " .gdshaderinc geladen, ", _nicht, " nicht ladbar")
	quit(1 if _nicht > 0 else 0)

func _ordner(pfad: String) -> void:
	var d := DirAccess.open(pfad)
	if d == null:
		return
	for u in d.get_directories():
		_ordner(pfad + "/" + u)
	for f in d.get_files():
		var gds := f.ends_with(".gdshader")
		var inc := f.ends_with(".gdshaderinc")
		if not (gds or inc):
			continue
		if _teil != "" and not f.contains(_teil):
			continue
		var s = load(pfad + "/" + f)
		if s == null:
			_nicht += 1
			print("[shader] NICHT GELADEN: ", pfad, "/", f)
			continue
		if gds:
			s.get_shader_uniform_list() # erzwingt das Parsen im Dummy-Renderer
			_shader += 1
		else:
			_inc += 1
