"""Run from the repository root after fetching game-* tags."""
import json
from pathlib import Path
from subprocess import check_output

def git(*args):
    return check_output(["git", *args])

def inventory(rev):
    files = git("ls-tree", "-r", "-z", rev, "--", "src", "GuZhenRen")
    result = {}
    for item in files.split(b"\0"):
        if item:
            info, path = item.split(b"\t", 1)
            result[path.decode()] = info.split()[-1]
    return result

current = inventory("HEAD")
errors = []
for tag in ("game-0.107.1", "game-0.111.0", "game-0.113.0", "game-0.114.0", "v0.8.3-beta.1"):
    baseline = inventory(tag)
    for path, blob in baseline.items():
        if path.endswith((".import", ".uid")):
            continue
        if path not in current:
            errors.append((tag, "missing", path))
        elif path.startswith("GuZhenRen/images/") and current[path] != blob:
            errors.append((tag, "changed artwork, review", path))
        elif current[path] != blob and path.startswith("GuZhenRen/localization/") and path.endswith(".json"):
            old = json.loads(git("show", tag + ":" + path))
            new = json.loads(git("show", "HEAD:" + path))
            for key in old.keys() - new.keys():
                errors.append((tag, path, key))
    print(tag, "checked", len(baseline), "paths including metadata")
manifest = json.loads(Path("GuZhenRen.json").read_bytes())
version = manifest["version"]
target = manifest["min_game_version"]
if f'Version = "{version}"' not in Path("src/Entry.cs").read_text(encoding="utf-8"):
    errors.append("Entry version mismatch")
if json.loads(Path(f"updates/{target}.json").read_bytes())["latest_version"] != version:
    errors.append("Update version mismatch")
for error in errors:
    print(error)
print(sum(p.endswith(".cs") for p in current), "C# files,", len(errors), "issues")
raise SystemExit(bool(errors))
