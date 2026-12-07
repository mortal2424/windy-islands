extends Node

signal available(url: String, version: String)
signal completed

const REPOSITORY := "mortal2424/windy-islands"
const VERSION_CODE := 10

var request := HTTPRequest.new()
var busy := false

func _ready() -> void:
	add_child(request)
	request.timeout = 8
	request.body_size_limit = 16384
	request.request_completed.connect(on_response)

func check() -> void:
	if busy:
		return
	busy = request.request("https://github.com/%s/releases/latest/download/latest.json" % REPOSITORY) == OK
	if not busy:
		completed.emit()

func on_response(result: int, response_code: int, _headers: PackedStringArray, body: PackedByteArray) -> void:
	busy = false
	if result == HTTPRequest.RESULT_SUCCESS and response_code == 200:
		var data: Variant = JSON.parse_string(body.get_string_from_utf8())
		if data is Dictionary:
			var code: Variant = data.get("version_code")
			var version: String = str(data.get("version", ""))
			var tag := "v" + version
			var safe_version := RegEx.new()
			safe_version.compile("^v[0-9]+\\.[0-9]+\\.[0-9]+$")
			if (code is int or code is float) and code > VERSION_CODE and safe_version.search(tag) != null:
				available.emit("https://github.com/%s/releases/download/%s/windy-islands.apk" % [REPOSITORY, tag], version)
	completed.emit()
