"""Verify the shared scene data without an installed Unity editor."""
import json
import math
import struct
import sys
from pathlib import Path

base = Path(sys.argv[1]) if len(sys.argv) == 2 else Path(__file__).resolve().parents[1] / "Assets/PreviewData"
scene = json.loads((base / "scene.json").read_text())
blob = (base / "scene-meshes.bytes").read_bytes()
groups = set()
next_offset = 0
assert scene["format"] in (1, 2) and (base / "Textures" / scene["sky"]).is_file()
for mesh in scene["meshes"]:
    for surface in mesh["surfaces"]:
        offset, vertices, indices = (surface[key] for key in ("offset", "vertices", "indices"))
        assert offset == next_offset and vertices > 0 and indices > 0 and indices % 3 == 0
        end = offset + vertices * 48
        next_offset = end + indices * 4
        assert next_offset <= len(blob)
        assert all(math.isfinite(row[0]) for row in struct.iter_unpack("<f", blob[offset:end]))
        assert all(index[0] < vertices for index in struct.iter_unpack("<I", blob[end:next_offset]))
assert next_offset == len(blob)
for renderer in scene["objects"]:
    groups.add(renderer["group"])
    assert 0 <= renderer["mesh"] < len(scene["meshes"])
    assert len(renderer["materials"]) == len(scene["meshes"][renderer["mesh"]]["surfaces"])
    assert all(0 <= material < len(scene["materials"]) for material in renderer["materials"])
    assert all(math.isfinite(value) for field in ("position", "rotation", "scale") for value in renderer[field])
if scene["format"] == 1:
    assert groups == {0, 1, 2}
else:
    assert groups == {0, *range(3, 3 + len(scene["targets"]))}, "Unity adventure must not import Godot heroes"
if scene["format"] == 2:
    targets = {target["label"] for target in scene["targets"]}
    assert {"Compass", "Windmill", "Glider"} <= targets
    assert sum(label.startswith("Feather ") for label in targets) == 11
    assert sum(label.startswith("Bell ") for label in targets) == 6
    assert sum(label.startswith("Outfit ") for label in targets) == 6
    assert sum(collider["kind"] == 3 for collider in scene["colliders"]) >= 5
    for label in ("TreeCanopies", "MeadowGrass"):
        vegetation = [item for item in scene["objects"] if item["label"] == label]
        assert len({tuple(item["position"]) for item in vegetation}) > 100, label
        assert all(any(scene["materials"][index]["tint"][:3]) for item in vegetation
                   for index in item["materials"]), label
    assert all(0 <= collider["mesh"] < len(scene["meshes"]) for collider in scene["colliders"] if collider["kind"] == 3)
for material in scene["materials"]:
    for field in ("main", "detail"):
        name = material.get(field)
        if name:
            assert (base / "Textures" / name).is_file()
print(f"OK: {len(scene['objects'])} renderers, {len(scene['meshes'])} meshes, {len(scene['materials'])} materials")
