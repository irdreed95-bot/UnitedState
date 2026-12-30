"""Build the two canonical MakeHuman/MPFB2 base bodies for CORRUPT STATE RP.

This batch intentionally creates only the male and female base meshes.
It does not add clothes, hair, facial variants, or a game rig; those belong
to later approved roadmap points.
"""
import bpy
import importlib
import json
import os
import sys


# Load the pinned official MPFB2 source tree as a build-time Blender extension.
# MPFB is not copied into the Unity runtime or shipped with the game.
mpfb_source = os.environ.get("MPFB_SOURCE_DIR")
if not mpfb_source or not os.path.isdir(mpfb_source):
    raise RuntimeError("MPFB_SOURCE_DIR must point to the checked-out MPFB2 src folder")
sys.path.insert(0, mpfb_source)
mpfb = importlib.import_module("bl_ext.user_default.mpfb")
if not getattr(mpfb, "MPFB_CONTEXTUAL_INFORMATION", None):
    mpfb.register()


def dynamic_import(module_suffix, symbol):
    for module_name in tuple(sys.modules):
        if module_name.endswith(module_suffix):
            module = importlib.import_module(module_name)
            if hasattr(module, symbol):
                return getattr(module, symbol)
    raise RuntimeError(
        "MPFB API symbol not loaded: %s.%s" % (module_suffix, symbol)
    )


def clean_scene():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    for datablocks in (bpy.data.meshes, bpy.data.curves, bpy.data.armatures):
        for block in list(datablocks):
            if block.users == 0:
                datablocks.remove(block)


def build_body(label, gender_value, output_dir):
    HumanService = dynamic_import("mpfb.services.humanservice", "HumanService")
    TargetService = dynamic_import("mpfb.services.targetservice", "TargetService")
    HumanObjectProperties = dynamic_import(
        "mpfb.entities.objectproperties", "HumanObjectProperties"
    )

    clean_scene()
    human = HumanService.create_human()
    if human is None or human.type != "MESH":
        raise RuntimeError("%s: MPFB did not return a mesh object" % label)

    human.name = "CSRP_BaseBody_" + label
    HumanObjectProperties.set_value(
        "gender", float(gender_value), entity_reference=human
    )
    TargetService.reapply_macro_details(human)
    bpy.context.view_layer.update()

    mesh = human.data
    if len(mesh.vertices) < 5000:
        raise RuntimeError(
            "%s: base mesh has only %d vertices; refusing a low-detail asset"
            % (label, len(mesh.vertices))
        )

    # Normalize object origin without changing body proportions or geometry.
    bpy.context.view_layer.objects.active = human
    human.select_set(True)

    os.makedirs(output_dir, exist_ok=True)
    blend_path = os.path.join(output_dir, "CSRP_BaseBody_%s.blend" % label)
    bpy.ops.wm.save_as_mainfile(filepath=blend_path)

    dimensions = [round(float(v), 6) for v in human.dimensions]
    return {
        "asset": "CSRP_BaseBody_" + label,
        "gender_macro": float(gender_value),
        "mesh_vertices": len(mesh.vertices),
        "mesh_polygons": len(mesh.polygons),
        "dimensions_blender_units": dimensions,
        "blend_file": os.path.basename(blend_path),
        "status": "generated",
    }


def main():
    output_dir = os.environ.get("CSRP_OUTPUT_DIR", "/tmp/csrp-base-bodies")
    results = [
        build_body("Male", 0.0, output_dir),
        build_body("Female", 1.0, output_dir),
    ]
    manifest = {
        "generator": "MakeHuman Community MPFB2",
        "blender_version": bpy.app.version_string,
        "scope": "Phase 1 / Point 1 — male and female base bodies only",
        "not_included": [
            "facial variants",
            "hair and facial hair",
            "clothing",
            "game skeleton and retargeting",
        ],
        "assets": results,
    }
    manifest_path = os.path.join(output_dir, "base-bodies-manifest.json")
    with open(manifest_path, "w", encoding="utf-8") as handle:
        json.dump(manifest, handle, indent=2)
    print("CSRP_BASE_BODY_MANIFEST=" + json.dumps(manifest, sort_keys=True))


if __name__ == "__main__":
    main()
