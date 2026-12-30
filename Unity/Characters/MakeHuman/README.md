# MakeHuman base body generation

This folder owns the reproducible source-generation step for the first approved
character milestone: one male and one female MakeHuman Community base body.

## Scope boundary

This generator deliberately does **not** create facial variants, hair, facial
hair, clothing, or a game skeleton. Those are later roadmap points and must not
be mixed into this milestone.

## Build

Run the GitHub Actions workflow **Generate MakeHuman base bodies** manually on
`feat/premium-player-auth-apk`. It installs Blender 4.2+ and MPFB2 from the
official Blender Extensions repository, then generates two native Blender
source files and a machine-readable manifest.

The output is uploaded as the `CSRP-MakeHuman-Base-Bodies` artifact. Source
`.blend` files remain generation masters; they are not yet Unity runtime
assets.

## Acceptance checks for this point

- Both source files exist and are non-empty.
- Both generated objects are MPFB mesh objects with at least 5,000 vertices.
- The manifest records the gender macro, vertex/polygon counts, and dimensions.
- Both assets are inspected for silhouette and proportion before this point is
  declared complete.

A successful CI job proves automated generation and structural checks only.
It does not, by itself, prove visual quality or final Android suitability.
