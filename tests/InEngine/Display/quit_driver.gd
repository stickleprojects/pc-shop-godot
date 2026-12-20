extends SceneTree
# Run by QuitProcessTest in its own headless Godot process on the game's project, never by a suite. It plays the main scene as a
# player would: Esc opens the menu, then the Quit button is pressed. It never quits by itself: if the process ends, the game's own
# default Quit action did it.

const MAIN_SCENE := "res://scenes/main.tscn"
const FRAMES_BEFORE_ESC := 10
const FRAMES_BEFORE_QUIT := 10
# The exit code when the menu did not open, so the test can tell that failure from a clean quit (0).
const MENU_NOT_OPEN_EXIT_CODE := 2

var _main: Node
var _frames := 0


func _initialize() -> void:
	_main = (load(MAIN_SCENE) as PackedScene).instantiate()
	root.add_child(_main)


func _process(_delta: float) -> bool:
	_frames += 1
	if _frames == FRAMES_BEFORE_ESC:
		var esc := InputEventKey.new()
		esc.keycode = KEY_ESCAPE
		esc.pressed = true
		Input.parse_input_event(esc)
	elif _frames == FRAMES_BEFORE_ESC + FRAMES_BEFORE_QUIT:
		var button := _main.find_child("Quit", true, false) as Button
		# The button must be showing: the menu really opened on Esc.
		if button == null or not button.is_visible_in_tree():
			printerr("quit_driver: the Quit button is not visible, so Esc did not open the menu")
			quit(MENU_NOT_OPEN_EXIT_CODE)
		else:
			button.pressed.emit()
	return false
