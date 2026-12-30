"""Normalize canonical male/female MPFB2 bodies and establish a shared rig contract.

Phase 1 / Point 2:
- same world-space height and floor/root convention;
- centered character origin;
- same MPFB2 Unity Mixamo skeleton and bone hierarchy;
- named head attachment socket derived from the neck/head joint;
- no face variants, hair, clothes, or Unity Avatar setup in this step.
"""
import bpy
from mathutils import Vector
import importlib
import json
import math
import os
import sys

TARGET_HEIGHT_M = 1.70
SOURCE_DIR = os.environ.get("CSRP_SOURCE_DIR", "Unity/Characters/MakeHuman/Source")
OUTPUT_DIR = os.environ.get("CSRP_OUTPUT_DIR", "/tmp/csrp-standardized-bodies")
MPFB_SOURCE_DIR = os.environ.get("MPFB_SOURCE_DIR")

if not MPFB_SOURCE_DIR or not os.path.isdir(MPFB_SOURCE_DIR):
    raise RuntimeError("MPFB_SOURCE_DIR is required")
sys.path.insert(0, MPFB_SOURCE_DIR)
mpfb = importlib.import_module("bl_ext.user_default.mpfb")
if not getattr(mpfb, "MPFB_CONTEXTUAL_INFORMATION", None):
    mpfb.register()


def dynamic_import(suffix, symbol):
    for name in tuple(sys.modules):
        if name.endswith(suffix):
            mod = importlib.import_module(name)
            if hasattr(mod, symbol):
                return getattr(mod, symbol)
    raise RuntimeError("MPFB API not found: %s.%s" % (suffix, symbol))


HumanService = dynamic_import("mpfb.services.humanservice", "HumanService")


def clear_scene():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)


def apply_standard_transform(body):
    bpy.context.view_layer.update()
    original_height = float(body.dimensions.z)
    if original_height <= 0.1:
        raise RuntimeError("%s has invalid height %.6f" % (body.name, original_height))

    factor = TARGET_HEIGHT_M / original_height
    body.scale = (factor, factor, factor)
    bpy.context.view_layer.objects.active = body
    body.select_set(True)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    bpy.context.view_layer.update()

    # Place the floor at Z=0 and center the character around the world Y axis.
    corners = [Vector(corner) for corner in body.bound_box]
    min_x = min(v.x for v in corners)
    max_x = max(v.x for v in corners)
    min_y = min(v.y for v in corners)
    max_y = max(v.y for v in corners)
    min_z = min(v.z for v in corners)
    offset = Vector(((min_x + max_x) * 0.5, (min_y + max_y) * 0.5, min_z))
    # Bake the common floor/center origin into mesh coordinates before fitting the rig.
    for vertex in body.data.vertices:
        vertex.co -= offset
    body.location = (0.0, 0.0, 0.0)
    bpy.context.view_layer.update()
    return original_height, factor


def add_head_socket(armature, body, label):
    neck_name = "mixamorig:Neck"
    head_name = "mixamorig:Head"
    if neck_name not in armature.data.bones or head_name not in armature.data.bones:
        raise RuntimeError("%s rig missing neck/head bones" % label)

    neck = armature.data.bones[neck_name]
    head = armature.data.bones[head_name]
    # MPFB Mixamo rig stores the neck-to-head transition in the neck tail/head head.
    neck_tail = armature.matrix_world @ neck.tail_local
    head_head = armature.matrix_world @ head.head_local
    gap = (neck_tail - head_head).length
    if gap > 0.025:
        raise RuntimeError("%s neck/head joint gap %.5fm exceeds tolerance" % (label, gap))

    socket_pos = (neck_tail + head_head) * 0.5
    socket = bpy.data.objects.new("CSRP_HeadSocket", None)
    bpy.context.scene.collection.objects.link(socket)
    socket.empty_display_type = "SPHERE"
    socket.empty_display_size = 0.025
    socket.parent = armature
    socket.parent_type = "BONE"
    socket.parent_bone = neck_name
    socket.matrix_world.translation = socket_pos
    socket["socket_role"] = "Replaceable head attachment origin"
    socket["contract_version"] = 1
    return {
        "name": socket.name,
        "parent_bone": neck_name,
        "position_blender_xyz": [round(float(v), 6) for v in socket_pos],
        "neck_head_joint_gap_m": round(float(gap), 6),
    }


def generate(label):
    clear_scene()
    source_path = os.path.join(SOURCE_DIR, "CSRP_BaseBody_%s.blend" % label)
    if not os.path.isfile(source_path):
        raise FileNotFoundError(source_path)
    with bpy.data.libraries.load(source_path, link=False) as (src, dst):
        dst.objects = [name for name in src.objects]
    for obj in dst.objects:
        if obj is not None:
            bpy.context.scene.collection.objects.link(obj)

    bodies = [o for o in bpy.context.scene.objects if o.type == "MESH" and o.name.startswith("CSRP_BaseBody_")]
    if len(bodies) != 1:
        raise RuntimeError("%s expected one base mesh, found %d" % (label, len(bodies)))
    body = bodies[0]
    body.name = "CSRP_BaseBody_" + label
    original_height, scale_factor = apply_standard_transform(body)

    armature = HumanService.add_builtin_rig(body, "mixamo_unity", import_weights=True)
    if armature is None or armature.type != "ARMATURE":
        raise RuntimeError("%s failed to create MPFB2 mixamo_unity rig" % label)
    armature.name = "CSRP_Rig_" + label
    bpy.context.view_layer.update()

    if not any(m.type == "ARMATURE" and m.object == armature for m in body.modifiers):
        raise RuntimeError("%s body has no armature modifier" % label)
    if not body.vertex_groups:
        raise RuntimeError("%s body has no skinning vertex groups" % label)

    socket_info = add_head_socket(armature, body, label)
    bone_names = sorted(b.name for b in armature.data.bones)
    parent_map = {
        b.name: (b.parent.name if b.parent else None)
        for b in armature.data.bones
    }
    required = [
        "mixamorig:Hips", "mixamorig:Spine", "mixamorig:Spine1",
        "mixamorig:Spine2", "mixamorig:Neck", "mixamorig:Head",
        "mixamorig:LeftShoulder", "mixamorig:RightShoulder",
        "mixamorig:LeftArm", "mixamorig:RightArm",
        "mixamorig:LeftForeArm", "mixamorig:RightForeArm",
        "mixamorig:LeftHand", "mixamorig:RightHand",
        "mixamorig:LeftUpLeg", "mixamorig:RightUpLeg",
        "mixamorig:LeftLeg", "mixamorig:RightLeg",
        "mixamorig:LeftFoot", "mixamorig:RightFoot",
    ]
    missing = [name for name in required if name not in bone_names]
    if missing:
        raise RuntimeError("%s missing required humanoid bones: %s" % (label, missing))

    bpy.context.view_layer.update()
    height = float(body.dimensions.z)
    if abs(height - TARGET_HEIGHT_M) > 0.002:
        raise RuntimeError("%s normalized height %.6f differs from target" % (label, height))
    if abs(float(body.location.z)) > 0.002:
        raise RuntimeError("%s root/floor origin is not at Z=0" % label)

    os.makedirs(OUTPUT_DIR, exist_ok=True)
    out_path = os.path.join(OUTPUT_DIR, "CSRP_Standardized_%s.blend" % label)
    bpy.ops.wm.save_as_mainfile(filepath=out_path)
    return {
        "body": label,
        "source_height_m": round(original_height, 6),
        "uniform_scale_factor": round(scale_factor, 8),
        "normalized_dimensions_m": [round(float(v), 6) for v in body.dimensions],
        "root_origin_blender_xyz": [round(float(v), 6) for v in armature.location],
        "bone_count": len(bone_names),
        "bone_names": bone_names,
        "parent_hierarchy": parent_map,
        "required_humanoid_bones": required,
        "head_socket": socket_info,
        "blend_file": os.path.basename(out_path),
        "vertex_group_count": len(body.vertex_groups),
        "armature_modifier": True,
    }


def main():
    results = [generate("Male"), generate("Female")]
    male, female = results
    if male["bone_names"] != female["bone_names"]:
        raise RuntimeError("Male and female skeleton bone lists differ")
    if male["parent_hierarchy"] != female["parent_hierarchy"]:
        raise RuntimeError("Male and female skeleton hierarchies differ")

    manifest = {
        "contract": "CORRUPT_STATE_RP_CHARACTER_RIG_V1",
        "generator": "MakeHuman Community MPFB2 v2.0.18",
        "rig_preset": "mixamo_unity",
        "target_height_m": TARGET_HEIGHT_M,
        "coordinate_system": {
            "blender_up": "+Z",
            "blender_forward": "-Y",
            "unity_up": "+Y",
            "unity_forward": "+Z",
            "conversion": "Unity(x,y,z) = Blender(x,z,-y)",
            "unit": "1 Blender unit = 1 meter",
            "floor_plane": "Z=0 in Blender",
            "character_center": "X=0, Y=0",
        },
        "head_attachment_contract": {
            "socket_name": "CSRP_HeadSocket",
            "parent_bone": "mixamorig:Neck",
            "joint": "midpoint of neck tail and head head",
            "max_joint_gap_m": 0.025,
        },
        "shared_skeleton": {
            "bone_count": male["bone_count"],
            "bone_names": male["bone_names"],
            "parent_hierarchy": male["parent_hierarchy"],
        },
        "assets": results,
    }
    os.makedirs(OUTPUT_DIR, exist_ok=True)
    with open(os.path.join(OUTPUT_DIR, "standardized-rig-contract.json"), "w", encoding="utf-8") as f:
        json.dump(manifest, f, indent=2)
    print("CSRP_STANDARDIZED_RIG_CONTRACT=" + json.dumps(manifest, sort_keys=True))


if __name__ == "__main__":
    main()
