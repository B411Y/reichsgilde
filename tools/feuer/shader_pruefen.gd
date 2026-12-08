extends SceneTree
# Shader ohne Fenster auf Übersetzungsfehler prüfen: Der Dummy-Renderer von `--headless` parst jeden Shader beim Laden
# (Syntax, Typen, Uniforms; "SHADER ERROR" im Log), er übersetzt ihn aber nicht für die Grafikkarte (Treiberfehler
# sieht nur das Fenster). Aufruf (aus dem Ordner des Repos, Zeitlimit setzen):
#   Godot_console.exe --headless --path game --script <absoluter Pfad>/tools/feuer/shader_pruefen.gd [-- <Teil des Namens>]
# (der Pfad zum Skript muss absolut sein; Godot verlangt dort kein res://)
# Ohne Namensteil werden alle Shader unter res://assets/shader geladen. Am Ende steht "[shader] n geladen, m ohne Ergebnis";
# Fehlermeldungen kommen als "SHADER ERROR" auf stderr. Die Meldungen zu fehlenden C#-Autoloads sind ohne gebautes Spiel normal.
func _init() -> void:
	var teil := ""
	var args := OS.get_cmdline_user_args()
	if args.size() > 0:
		teil = args[0]
	var d := DirAccess.open("res://assets/shader")
	var n := 0
	var leer := 0
	for f in d.get_files():
		if not (f.ends_with(".gdshader") or f.ends_with(".gdshaderinc")):
			continue
		if teil != "" and not f.contains(teil):
			continue
		var s = load("res://assets/shader/" + f)
		n += 1
		if s == null:
			leer += 1
			print("[shader] NICHT GELADEN: ", f)
	print("[shader] ", n, " geladen, ", leer, " ohne Ergebnis")
	quit()
