extends GdUnitTestSuite

## The retro look: the game draws at 640x480 and scales up by whole multiples, crisp.


func test_internal_resolution_is_640x480() -> void:
	assert_int(ProjectSettings.get_setting("display/window/size/viewport_width")).is_equal(640)
	assert_int(ProjectSettings.get_setting("display/window/size/viewport_height")).is_equal(480)


func test_scales_up_crisp_by_whole_multiples() -> void:
	assert_str(ProjectSettings.get_setting("display/window/stretch/mode")).is_equal("viewport")
	assert_str(ProjectSettings.get_setting("display/window/stretch/scale_mode")).is_equal("integer")
	# 0 is nearest-neighbour filtering: no blur when scaled up
	(
		assert_int(
			ProjectSettings.get_setting("rendering/textures/canvas_textures/default_texture_filter")
		)
		. is_equal(0)
	)


func test_main_scene_loads() -> void:
	var scene := load(ProjectSettings.get_setting("application/run/main_scene")) as PackedScene
	assert_object(scene).is_not_null()
	var main := scene.instantiate()
	assert_object(main).is_not_null()
	main.free()
