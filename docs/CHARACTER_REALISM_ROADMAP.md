# Character Realism Roadmap — CORRUPT STATE RP

Status: approved direction; implementation plan only until each gate is verified.
Target: Unity 6.0.63f1, Android, URP, mobile-first.
Reference: realistic character presentation and usability comparable in quality direction to One State RP. Do not copy proprietary models, textures, UI, animations, or other game assets.

## Scope and non-regression rules

- Character creation/customization is the first development priority.
- Continue in the existing Unity project and this branch: `feat/premium-player-auth-apk`.
- Preserve the existing authentication flow, server API contracts, player progression, Android build configuration, and current CI validation.
- Do not alter the Android Build step or weaken/delete tests to make a build pass.
- Do not add placeholder primitives as final character art.
- Do not claim visual quality, successful import, or APK readiness without Unity import/build evidence and an Android runtime check.
- Keep mobile performance in scope from the start; use licensed assets only.

## Current implementation confirmed in source

1. `PlayerController` loads one of eight selected avatar prefabs from `Resources/Generated3D` using `CSRP_SELECTED_CHARACTER`.
2. The eight expected variants are four male and four female Ara GLB character prefabs.
3. The player controller checks that the avatar has renderers and a valid height, fits it to the controller, applies saved appearance, and looks for an Animator. Missing Animator currently produces a warning rather than stopping avatar creation.
4. `CharacterAppearance` currently exposes five skin tones, five hair colors, and five eye colors. It applies color through `MaterialPropertyBlock` by matching material names containing `skin`, `hair`/ `eyebrow`, or `eyes`. It logs warnings if any material category is not found.
5. The editor pipeline imports the eight GLB characters, checks for skinned meshes and Idle/Walk/Run clips, creates Generic Animator controllers, and logs imported textures/materials. The actual in-game appearance and texture correctness still require visual verification.

## Delivery phases

### Phase 0 — Baseline and asset audit
- Record the current branch commit and CI state before edits.
- Inspect all eight GLB source files, import settings, texture assets, material names, shaders, UVs, mesh renderers, skeletons, and animation clips.
- Produce a per-avatar audit: mesh present, skinned mesh present, texture count, material count, base-color texture assigned, supported URP shader, valid rig, Idle/Walk/Run clips.
- Verify each prefab in a neutral lit preview and in the actual gameplay scene on Android.
- Do not mask missing textures with flat tint colors; fix the imported material/texture binding at source.

Acceptance gate: all eight avatars render with their intended textures and no white/untextured body parts; all required animation clips are usable.

### Phase 1 — Reliable avatar presentation
- Establish a consistent avatar scale, ground contact, forward direction, camera framing, and lighting for all variants.
- Confirm skin, hair, and eye material slots explicitly for each model. Replace fragile name-only assumptions with validated material-slot mappings where required.
- Apply appearance through per-renderer material property blocks without instantiating unnecessary materials.
- Persist selected avatar and appearance settings; verify values survive scene changes and app restarts.
- Add safe defaults and validation for missing/invalid customization data.

Acceptance gate: every avatar loads consistently, remains grounded, has correct materials, and restores its saved appearance after relaunch.

### Phase 2 — Character creation screen
- Build a dedicated character-creation flow before entering the gameplay lobby, while keeping authentication separate and unchanged.
- Provide gender/model selection, skin tone, hairstyle/color where supported by the supplied assets, eye color where supported, and outfit selection based on available licensed clothing assets.
- Show a live 3D preview with orbit/rotate controls, zoom, neutral studio lighting, and a clear reset/confirm flow.
- Use Arabic RTL labels with readable Arabic font rendering and landscape-safe responsive layout.
- Disable unsupported options rather than displaying controls that do nothing.

Acceptance gate: every visible control changes the preview, reset restores defaults, confirm saves the selection, and the chosen avatar appears in the lobby/gameplay.

### Phase 3 — Animation and polish
- Verify Idle/Walk/Run transitions and tune thresholds/blending to remove snapping and foot sliding.
- Add only animations supported by the selected rig and licensed assets; extend later with turn, stop, jump, sit, and interaction animations after the base controller is stable.
- Validate animation root motion policy against the existing CharacterController movement to avoid double movement.
- Add camera transitions and subtle preview presentation without reducing touch responsiveness.

Acceptance gate: smooth idle/walk/run behavior on all eight avatars, with no rig mismatch or controller conflicts.

### Phase 4 — Mobile optimization and regression
- Profile on representative Android hardware; measure frame time, memory, draw calls, texture memory, and load time.
- Use sensible texture compression/resolution, mesh LODs where justified, shared materials, and addressable/streamed assets only if the current packaging approach requires them.
- Test low/medium/high graphics presets and thermal/performance stability.
- Run existing Unity validation and Android build unchanged; verify APK artifact and install/run on a device.

Acceptance gate: no regressions in login/authentication, lobby, gameplay movement, save/load, or CI; avatar creation and preview remain responsive on target phones.

## First implementation batch

1. Add automated/editor validation that checks material texture assignment and shader compatibility for each of the eight imported avatars.
2. Fix the GLB import/material pipeline until the audit passes; do not proceed by hiding failures with arbitrary materials.
3. Add a preview-only avatar validation scene or editor utility so all eight avatars can be inspected under the same lighting and camera.
4. Add the character-creation screen and connect its confirmed selections to the existing `CSRP_SELECTED_CHARACTER` and `CharacterAppearance` persistence keys, extending the data model only where a real supported customization option exists.
5. Run Unity validation and Android build; report exact test/build results and any remaining device-only checks.

## Out of scope for this first character batch

- Replacing the authentication/backend system.
- Rebuilding the city, vehicles, economy, factions, or server architecture.
- Adding unsupported sliders for body proportions, facial morphs, or clothing parts that the current models do not expose.
- Copying One State RP or other commercial game assets.

## Completion report format

For each batch report: changed files, asset/model coverage (8/8), texture/material audit, animation audit, tests run and exact results, Android build result, device verification status, and known limitations.
