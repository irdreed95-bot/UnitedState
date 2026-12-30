# Phase 1 / Point 3 — Head and facial-feature variants

## Scope
Generate six independent face profiles for each canonical body (Male and Female):
- Classic
- SquareJaw
- SoftOval
- Narrow
- Broad
- Angular

Each profile is stored as MPFB2 shape keys on a copy of the standardized, skinned body. No head-scale, head-translation, or overall-body proportion targets are used.

## Compatibility contract
- MPFB2 Community v2.0.18 targets only.
- Same 64-bone Mixamo Unity skeleton and parent hierarchy as Point 2.
- Same CSRP_HeadSocket parented to mixamorig:Neck.
- Body height remains 1.700m ± 0.002m.
- Weighted head-region X/Y/Z bounds may vary by no more than 3.5% from the base head.
- At least 8 weighted head vertices must be affected by each profile.
- All targets must resolve from the pinned MPFB2 data directory.
- Shape keys remain non-destructive for later Unity blend-shape import.

## Output
Twelve .blend profile files (six per body), twelve JSON validation reports, and a combined manifest. Each profile file retains the skinned body and rig so that the next pipeline stage can export and validate it.

## Out of scope
Hair, beard, eyebrows as separate assets, eye materials, clothes, Unity FBX import, Humanoid Avatar configuration, and character-creator UI integration.
