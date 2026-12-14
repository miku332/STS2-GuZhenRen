extends SceneTree

func _initialize() -> void:
    var args := OS.get_cmdline_user_args()
    if args.size() != 1 or not ProjectSettings.load_resource_pack(args[0]):
        push_error("Usage: --script tools/check_pack.gd -- <mod.pck>")
        quit(1)
        return

    var manifest = JSON.parse_string(FileAccess.get_file_as_string("res://GuZhenRen.json"))
    if manifest == null or manifest.get("version") != "0.8.3-beta.1" or manifest.get("min_game_version") != "0.115.0":
        push_error("The packed manifest does not target 0.115.0.")
        quit(1)
        return

    for language in ["zhs", "eng"]:
        var path := "res://GuZhenRen/localization/%s/rest_site_ui.json" % language
        var data = JSON.parse_string(FileAccess.get_file_as_string(path))
        if data == null or not data.has("GU_ZHEN_REN_CUN_GUANG_YIN_SMITH.description"):
            push_error("Missing smith localization: " + path)
            quit(1)
            return

    for path in [
        "res://GuZhenRen/images/relics/CunGuangYin.png",
        "res://GuZhenRen/images/powers/QiHuPower.png",
        "res://GuZhenRen/images/map/long_gong_boss.png"
    ]:
        var texture = load(path)
        if not texture is Texture2D or texture.get_width() <= 0:
            push_error("Missing or invalid packed texture: " + path)
            quit(1)
            return

    if FileAccess.file_exists("res://tools/ApiCompatibilityCheck/Program.cs"):
        push_error("Verification source leaked into the release pack.")
        quit(1)
        return

    print("PASS: packed manifest, localizations, imported textures, and verification-tool exclusion.")
    quit(0)
