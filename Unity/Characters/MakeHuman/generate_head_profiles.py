"""Generate fixed-scale, swappable MPFB2 face profiles for CSRP.

Each profile is stored as MPFB2 shape keys on the standardized skinned body.
The base head silhouette is kept within a strict per-axis tolerance.
"""
import bpy
import importlib
import json
import os
import sys
from mathutils import Vector

MPFB_SOURCE_DIR = os.environ.get("MPFB_SOURCE_DIR")
BASE_BLEND = os.environ.get("CSRP_BASE_BLEND")
BODY_LABEL = os.environ.get("CSRP_BODY_LABEL")
PROFILE_ID = os.environ.get("CSRP_PROFILE")
OUTPUT_DIR = os.environ.get("CSRP_OUTPUT_DIR", "/tmp/csrp-heads")
MAX_HEAD_AXIS_DELTA = 0.035
MIN_CHANGED_VERTICES = 8

if not MPFB_SOURCE_DIR or not os.path.isdir(MPFB_SOURCE_DIR):
    raise RuntimeError("MPFB_SOURCE_DIR is required")
if not BASE_BLEND or not os.path.isfile(BASE_BLEND):
    raise RuntimeError("CSRP_BASE_BLEND is required and must exist")
if BODY_LABEL not in ("Male", "Female"):
    raise RuntimeError("CSRP_BODY_LABEL must be Male or Female")
if not PROFILE_ID:
    raise RuntimeError("CSRP_PROFILE is required")

sys.path.insert(0, MPFB_SOURCE_DIR)
mpfb = importlib.import_module("bl_ext.user_default.mpfb")
if not getattr(mpfb, "MPFB_CONTEXTUAL_INFORMATION", None):
    mpfb.register()


def dynamic_import(suffix, symbol):
    for name in tuple(sys.modules):
        if name.endswith(suffix):
            module = importlib.import_module(name)
            if hasattr(module, symbol):
                return getattr(module, symbol)
    raise RuntimeError("MPFB API unavailable: %s.%s" % (suffix, symbol))


TargetService = dynamic_import("mpfb.services.targetservice", "TargetService")
LocationService = dynamic_import("mpfb.services.locationservice", "LocationService")

PROFILES = {
    "Classic": [
        ("nose/nose-greek-incr.target.gz", 0.22),
        ("chin/chin-prominent-incr.target.gz", 0.18),
        ("cheek/l-cheek-bones-incr.target.gz", 0.14),
        ("cheek/r-cheek-bones-incr.target.gz", 0.14),
    ],
    "SquareJaw": [
        ("chin/chin-width-incr.target.gz", 0.30),
        ("chin/chin-bones-incr.target.gz", 0.22),
        ("cheek/l-cheek-bones-incr.target.gz", 0.16),
        ("cheek/r-cheek-bones-incr.target.gz", 0.16),
    ],
    "SoftOval": [
        ("chin/chin-width-decr.target.gz", 0.22),
        ("cheek/l-cheek-volume-incr.target.gz", 0.14),
        ("cheek/r-cheek-volume-incr.target.gz", 0.14),
        ("nose/nose-point-width-decr.target.gz", 0.14),
    ],
    "Narrow": [
        ("nose/nose-width1-decr.target.gz", 0.18),
        ("nose/nose-width2-decr.target.gz", 0.18),
        ("chin/chin-width-decr.target.gz", 0.18),
        ("cheek/l-cheek-bones-decr.target.gz", 0.12),
        ("cheek/r-cheek-bones-decr.target.gz", 0.12),
    ],
    "Broad": [
        ("nose/nose-width1-incr.target.gz", 0.16),
        ("nose/nose-width2-incr.target.gz", 0.16),
        ("cheek/l-cheek-bones-incr.target.gz", 0.18),
        ("cheek/r-cheek-bones-incr.target.gz", 0.18),
    ],
    "Angular": [
        ("chin/chin-cleft-incr.target.gz", 0.20),
        ("chin/chin-prominent-incr.target.gz", 0.22),
        ("cheek/l-cheek-inner-incr.target.gz", 0.16),
        ("cheek/r-cheek-inner-incr.target.gz", 0.16),
    ],
}

if PROFILE_ID not in PROFILES:
    raise RuntimeError("Unknown profile: " + PROFILE_ID)

bpy.ops.wm.open_mainfile(filepath=BASE_BLEND)
body_name = "CSRP_BaseBody_" + BODY_LABEL
body = bpy.data.objects.get(body_name)
if body is None or body.type != "MESH":
    raise RuntimeError("Standardized body mesh not found: " + body_name)

armature_modifiers = [m for m in body.modifiers if m.type == "ARMATURE" and m.object]
if len(armature_modifiers) != 1:
    raise RuntimeError("Expected exactly one bound armature modifier")
armature = armature_modifiers[0].object
if armature.type != "ARMATURE":
    raise RuntimeError("Bound rig is not an armature")
if "mixamorig:Head" not in armature.data.bones or "mixamorig:Neck" not in armature.data.bones:
    raise RuntimeError("Shared rig is missing head or neck bone")
socket = bpy.data.objects.get("CSRP_HeadSocket")
if socket is None or socket.parent_bone != "mixamorig:Neck":
    raise RuntimeError("Head socket contract is missing or invalid")

head_group = body.vertex_groups.get("mixamorig:Head")
if head_group is None:
    raise RuntimeError("Head vertex group missing from skinned body")
head_group_index = head_group.index
head_vertex_indices = set()
for vertex in body.data.vertices:
    for assignment in vertex.groups:
        if assignment.group == head_group_index and assignment.weight >= 0.10:
            head_vertex_indices.add(vertex.index)
            break
if len(head_vertex_indices) < 100:
    raise RuntimeError("Insufficient weighted head vertices: %d" % len(head_vertex_indices))


def get_head_bounds(evaluated=False):
    # Read shape-key coordinates directly. The evaluated mesh may have a different
    # vertex count after MPFB rig modifiers, so indexing it with base-mesh groups
    # is unsafe and caused an out-of-range failure.
    blocks = body.data.shape_keys.key_blocks if body.data.shape_keys else []
    basis = blocks.get("Basis") if blocks else None
    coords = []
    for index in head_vertex_indices:
        co = body.data.vertices[index].co.copy()
        if evaluated and basis is not None:
            co = basis.data[index].co.copy()
            for key in blocks:
                if key == basis or abs(float(key.value)) < 1e-8:
                    continue
                relative = key.relative_key or basis
                co += (key.data[index].co - relative.data[index].co) * float(key.value)
        coords.append(body.matrix_world @ co)
    mins = [min(v[axis] for v in coords) for axis in range(3)]
    maxs = [max(v[axis] for v in coords) for axis in range(3)]
    return [maxs[i] - mins[i] for i in range(3)]


base_bounds = get_head_bounds(False)
target_root = LocationService.get_mpfb_data("targets")
loaded = []
changed = set()

for relative_path, weight in PROFILES[PROFILE_ID]:
    full_path = os.path.join(target_root, relative_path)
    if not os.path.isfile(full_path):
        raise FileNotFoundError("Required MPFB2 face target not found: " + full_path)
    key = TargetService.load_target(body, full_path, weight=weight)
    if key is None:
        raise RuntimeError("MPFB2 did not return a shape key for " + relative_path)
    key.value = weight
    loaded.append({"target": relative_path, "shape_key": key.name, "weight": weight})

bpy.context.view_layer.update()
evaluated_bounds = get_head_bounds(True)
axis_delta = [
    abs(evaluated_bounds[i] - base_bounds[i]) / max(base_bounds[i], 1e-6)
    for i in range(3)
]
if max(axis_delta) > MAX_HEAD_AXIS_DELTA:
    raise RuntimeError(
        "%s/%s head dimensions changed beyond %.1f%%: base=%s current=%s delta=%s"
        % (BODY_LABEL, PROFILE_ID, MAX_HEAD_AXIS_DELTA * 100,
           base_bounds, evaluated_bounds, axis_delta)
    )

blocks = body.data.shape_keys.key_blocks
basis = blocks.get("Basis")
for index in head_vertex_indices:
    co = basis.data[index].co.copy() if basis else body.data.vertices[index].co.copy()
    for key in blocks:
        if key == basis or abs(float(key.value)) < 1e-8:
            continue
        relative = key.relative_key or basis
        co += (key.data[index].co - relative.data[index].co) * float(key.value)
    if (co - body.data.vertices[index].co).length > 1e-5:
        changed.add(index)
if len(changed) < MIN_CHANGED_VERTICES:
    raise RuntimeError("Face profile produced too few changed head vertices: %d" % len(changed))

# Preserve identical skeleton and attachment metadata in every profile.
bone_names = sorted(b.name for b in armature.data.bones)
parent_map = {b.name: (b.parent.name if b.parent else None) for b in armature.data.bones}
socket_position = list(socket.matrix_world.translation)
if abs(float(body.dimensions.z) - 1.70) > 0.002:
    raise RuntimeError("Profile changed canonical body height")
if abs(float(socket.matrix_world.translation.z)) < 1e-6:
    raise RuntimeError("Head socket unexpectedly at world origin")

os.makedirs(OUTPUT_DIR, exist_ok=True)
output_name = "CSRP_Head_%s_%s.blend" % (BODY_LABEL, PROFILE_ID)
output_path = os.path.join(OUTPUT_DIR, output_name)
bpy.ops.wm.save_as_mainfile(filepath=output_path)

result = {
    "body": BODY_LABEL,
    "profile": PROFILE_ID,
    "blend_file": output_name,
    "height_m": round(float(body.dimensions.z), 6),
    "head_bounds_base_m": [round(float(v), 6) for v in base_bounds],
    "head_bounds_profile_m": [round(float(v), 6) for v in evaluated_bounds],
    "head_axis_relative_delta": [round(float(v), 6) for v in axis_delta],
    "head_weighted_vertex_count": len(head_vertex_indices),
    "changed_head_vertex_count": len(changed),
    "shape_keys": loaded,
    "bone_count": len(bone_names),
    "bone_names": bone_names,
    "parent_hierarchy": parent_map,
    "head_socket": {
        "name": socket.name,
        "parent_bone": socket.parent_bone,
        "position_blender_xyz": [round(float(v), 6) for v in socket_position],
    },
}
with open(os.path.join(OUTPUT_DIR, output_name.replace(".blend", ".json")), "w", encoding="utf-8") as f:
    json.dump(result, f, indent=2)
print("CSRP_HEAD_PROFILE_RESULT=" + json.dumps(result, sort_keys=True))
