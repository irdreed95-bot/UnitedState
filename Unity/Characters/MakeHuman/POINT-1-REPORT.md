# Phase 1 / Point 1 — Base body generation report

Status: **generated and structurally verified; visual sex-shape check passed**.

## Deliverables

- `Source/CSRP_BaseBody_Male.blend`
- `Source/CSRP_BaseBody_Female.blend`
- `Source/base-bodies-manifest.json`
- `Previews/CSRP_BaseBody_Male_preview.png`
- `Previews/CSRP_BaseBody_Female_preview.png`

The Blender source files and preview images are stored through Git LFS. The workflow also publishes a downloadable `CSRP-MakeHuman-Base-Bodies` artifact.

## Generation environment

- MakeHuman Community MPFB2 source: pinned to `v2.0.18`
- Blender: `4.2.23 LTS`
- MPFB2 is loaded only in the build-time Blender environment; its source code is not copied into the Unity runtime.
- The generated source masters are outside `Unity/Assets`; they are not yet Unity runtime assets.

## Structural results

| Measurement | Male | Female |
|---|---:|---:|
| Gender macro | 1.0 | 0.0 |
| Mesh vertices | 19,158 | 19,158 |
| Mesh polygons | 18,486 | 18,486 |
| Width (Blender units) | 1.129782 | 0.971170 |
| Depth (Blender units) | 0.476142 | 0.384066 |
| Height (Blender units) | 1.729108 | 1.591230 |

Both generated objects passed the mesh-presence and minimum-detail checks. The front-view renders were inspected manually. The male base has the flatter chest and broader upper-body silhouette; the female base has the female chest and narrower body proportions. An initial run revealed reversed gender macro values; those values were corrected and the final pair was regenerated and visually rechecked.

## CI evidence

- Successful generation run: https://github.com/irdreed95-bot/UnitedState/actions/runs/52843697751
- LFS persistence run: https://github.com/irdreed95-bot/UnitedState/actions/runs/52843941938
- Generated-source commit: `e005981a5631dce006ec69c8aa91b87d27950994`

The LFS upload log confirmed all four binary objects (two Blender files and two preview images), approximately 11 MB total, were uploaded.

## Explicit scope limits

This report closes **only Phase 1 / Point 1**. It does not claim that the later character system is complete.

Not included in these base-body files:
- final skin textures/material library and UV audit;
- face variants or editable facial Blend Shapes;
- hair, beard, eyebrows, or eye assets;
- clothing;
- game skeleton, Humanoid Avatar, or animation retargeting;
- Unity import or Android runtime validation.

Those are handled by the later roadmap points in their approved order. Do not move to Phase 1 / Point 2 until the user accepts this completed base-body milestone.
