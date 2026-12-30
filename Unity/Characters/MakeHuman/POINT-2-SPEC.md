# Phase 1 / Point 2 — shared scale, origin, head socket and rig contract

This build creates standardized working copies; it does not overwrite the approved
Phase 1 / Point 1 source masters.

- Target height: 1.70 m for both bodies (uniform scale only).
- Floor: Blender Z=0.
- Character center: X=0, Y=0.
- Blender axes: up +Z, forward -Y.
- Unity conversion: (x,y,z) = (Blender X, Blender Z, -Blender Y).
- Shared rig preset: MPFB2 `mixamo_unity`.
- Head attachment: `CSRP_HeadSocket`, parented to `mixamorig:Neck`, placed at
  the neck-tail/head-head joint midpoint.
- Both skeletons must have identical bone names and parent hierarchy.
- Required humanoid bone names are checked during generation.

The Unity Humanoid Avatar itself is intentionally not configured here; that is
Phase 3. This point establishes the source skeleton and attachment contract only.

Run the **Standardize MakeHuman bodies and rig contract** workflow. A successful
run must produce two standardized Blender files and a JSON contract. It must
validate the target height, root/floor convention, head joint continuity,
skinning vertex groups, armature modifiers, required bones, and identical
skeleton topology across both bodies.
