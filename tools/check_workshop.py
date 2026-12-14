"""Check a prepared Workshop directory against the beta build and its manual ZIP."""
import argparse
import json
from pathlib import Path
from zipfile import ZipFile

parser = argparse.ArgumentParser()
parser.add_argument("workshop", type=Path)
parser.add_argument("archive", type=Path)
args = parser.parse_args()
root = args.workshop
content = root / "content"

def require(condition, reason):
    if not condition:
        raise SystemExit(reason)

require((root / "mod_id.txt").read_text(encoding="utf-8-sig").strip() == "3781723792", "Wrong Workshop ID")
require((root / "image.png").read_bytes().startswith(b"\x89PNG\r\n\x1a\n"), "Invalid preview")
options = json.loads((root / "workshop.json").read_bytes())
require(options["minBranch"] == options["maxBranch"] == "public-beta", "Beta only")
require(options["dependencies"] == [3747602295], "Missing RitsuLib dependency")
expected = {"GuZhenRen." + suffix for suffix in ("dll", "json", "pck")}
require({f.name for f in content.iterdir()} == expected, "Unexpected files in content")
manifest = json.loads((content / "GuZhenRen.json").read_bytes())
require(manifest == json.loads((Path(__file__).resolve().parents[1] / "GuZhenRen.json").read_bytes()), "Stale manifest")
require(manifest["min_game_version"] == "0.115.0" and manifest["has_dll"] and manifest["has_pck"], "Wrong build")
require(not manifest.get("extra_dlls") and not manifest.get("extra_pcks"), "Unexpected extra payloads")
with ZipFile(args.archive) as z:
    require(sorted(z.namelist()) == sorted("GuZhenRen/" + f for f in expected), "Unexpected archive entries")
    for f in expected:
        require(z.read("GuZhenRen/" + f) == (content / f).read_bytes(), "Different build: " + f)
print("PASS", manifest["version"], "Workshop ID, branch, dependency, manifest and ZIP contents")
