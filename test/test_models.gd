extends GdUnitTestSuite

## The models exported from assets/models/models.blend import into Godot with their named points.

const CASE_PATH := "res://assets/models/case_at_desktop.glb"


func _names(scene: Node) -> PackedStringArray:
	var names := PackedStringArray()
	for node in scene.find_children("*", "", true, false):
		names.append(String(node.name))
	return names


func test_case_has_five_screw_points() -> void:
	var case_scene := (load(CASE_PATH) as PackedScene).instantiate()
	var screws := 0
	for name in _names(case_scene):
		if name.begins_with("screw"):
			screws += 1
	case_scene.free()
	assert_int(screws).is_equal(5)


func test_every_model_imports() -> void:
	for path in [
		CASE_PATH,
		"res://assets/models/cover.glb",
		"res://assets/models/screw_m3.glb",
		"res://assets/models/bench.glb",
	]:
		var scene := load(path) as PackedScene
		assert_object(scene).is_not_null()
		var node := scene.instantiate()
		assert_object(node).is_not_null()
		node.free()


func test_screw_points_read_with_underscores() -> void:
	# Godot allows no dots in node names: Blender's screw.M3.01 imports as screw_M3_01
	var case_scene := (load(CASE_PATH) as PackedScene).instantiate()
	var names := _names(case_scene)
	case_scene.free()
	for n in range(1, 6):
		assert_bool(names.has("screw_M3_0%d" % n)).is_true()
