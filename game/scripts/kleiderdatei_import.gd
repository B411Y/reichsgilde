@tool
extends EditorScenePostImport
## Importskript der Kleiderdateien (game/assets/modelle/figuren/kleidung/kleid_<Körper>.glb), in der .import-Datei unter import_script/path.
## Godot übernimmt die Angaben der Szene (scenes[0].extras) nicht von selbst. Hier kommen sie als Text an die Wurzel, KleiderDatei.cs liest sie.

func _post_import(szene: Node) -> Object:
	var datei := FileAccess.open(get_source_file(), FileAccess.READ)
	datei.seek(12)
	var laenge := datei.get_32()
	datei.get_32()
	var kopf = JSON.parse_string(datei.get_buffer(laenge).get_string_from_utf8())
	if kopf is Dictionary and kopf.has("scenes") and kopf["scenes"][0].has("extras"):
		szene.set_meta("kleiderdatei", JSON.stringify(kopf["scenes"][0]["extras"]))
	return szene
