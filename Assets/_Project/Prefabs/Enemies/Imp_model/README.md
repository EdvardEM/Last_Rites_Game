# Imp: integration notes

Low-poly imp creature, rigged and textured, for a game with a cathedral theme. Read this file before you import, animate or change the model.

## Contents

| File | Content |
|---|---|
| `imp.fbx` | Mesh, rig, both clips. Textures embedded. Forward -Z, up Y, scale applied, no leaf bones. |
| `imp.glb` | Same content as glTF 2.0 binary. Emission strength uses `KHR_materials_emissive_strength`. |
| `textures/imp_albedo.png` | 256 x 256 base color, sRGB. Paint, ambient occlusion and fur mottling are baked in. |
| `textures/imp_emission.png` | 256 x 256 emission color, sRGB. Black except eyes and horn rims. |
| `uv_layout.png` | UV wireframe, for a hand repaint of albedo texture. |
| `reference/imp_ref.webp` | Concept art. |
| `preview_tpose.png`, `preview_pose.png` | Renders from Blender: rest pose and reference pose. |

Pick one model file. Use `imp.fbx` for Unity or Unreal. Use `imp.glb` for Godot or a web engine.

## Model

- One skinned mesh `Imp_Mesh`, one material `Imp_Mat`, 3,022 triangles.
- Units are meters. Crown sits at about 1.25 m, horn tips at 1.51 m. Feet stand at height 0.
- In Blender, imp faces -Y with +Z up. Exporters convert to Y-up. Check facing direction after first import.
- Body is one closed surface. Eyes, teeth, horns, claws, fur tufts and ear rings are separate pieces inside same mesh.
- Fur cuffs at wrists and ankles are open strips with outward normals. Backface culling hides their inner side, which touches limb anyway.

## Material

- Base color: `imp_albedo.png`.
- Emission: `imp_emission.png`. Blender uses emission strength 3. Use bloom to make eyes and horn rims glow.
- Roughness 0.85, metallic 0. No normal map.
- Textures are small on purpose. Linear filter gives soft hand-painted look. Point filter gives pixel look.

## Rig

- Armature `Imp_Rig`, 48 bones. `Root` sits at origin, has no skin weights, and stays free for root motion. `Hips` is its child.
- Rest pose and bind pose are T-pose: arms straight out sideways with palms down, legs straight down, tail straight back. Spine and neck keep natural hunch of creature.
- Each vertex has 4 bone weights at most.

| Group | Bones |
|---|---|
| Spine | `Hips`, `Spine`, `Chest`, `Neck`, `Head`, `Jaw` |
| Arms, per side `.L` / `.R` | `Shoulder`, `UpperArm`, `LowerArm`, `Hand`, `Thumb_1`, `Thumb_2`, `Finger1_1`, `Finger1_2`, `Finger2_1`, `Finger2_2`, `Finger3_1`, `Finger3_2` |
| Legs, per side | `UpperLeg`, `LowerLeg`, `Foot`, `Toes` |
| Extras | `Tail1` to `Tail5`, `Ear_1.L`, `Ear_2.L`, `Ear_1.R`, `Ear_2.R` |

Bone axes in Blender:

- Local X is bend axis on every bone.
- Positive X swings limbs forward, leans spine and neck forward, opens jaw, curls fingers and lifts tail.
- On arms, negative Z lowers left arm. Positive Z lowers right arm.
- `Jaw` moves lower lip, lower teeth and tusks. Upper teeth, eyes and horns follow `Head`.

## Clips

| Clip | Length | Content |
|---|---|---|
| `Imp_ReferencePose` | 1 frame | Crouch from concept art: hands reach forward, one leg forward, tail in S-curve. |
| `Imp_Idle` | 61 frames at 30 fps | Crouch with breathing, head sway, tail wave, ear twitch, finger flex. Last frame equals first frame, so clip loops. |

Both clips keep `Root` still. Add locomotion clips yourself. FBX importers can show clip names with armature prefix, for example `Imp_Rig|Imp_Idle`.

## Engine checklists

Nobody tested these steps in an engine yet. Treat each step as a check, and fix import settings when a check fails.

Unity:

1. Import `imp.fbx`. Model tab: keep scale factor 1, because file is in meters.
2. Rig tab: choose Humanoid for clip retargeting, or Generic for own clips only.
3. With Humanoid, open Configure. Make sure each required bone maps to bone of same name. Tail, ears and jaw stay outside avatar mapping.
4. Animation tab: turn on Loop Time for `Imp_Idle`.
5. Material: put albedo into Base Map and emission map into Emission. Turn on Emission.

Godot 4:

1. Import `imp.glb`. AnimationPlayer gets both clips.
2. Set `Imp_Idle` loop mode to Linear.
3. Check emission strength on imported material. Raise emission energy if eyes look dull.

Unreal:

1. Import `imp.fbx` as Skeletal Mesh with animations.
2. Check that imp stands upright and at correct size. Fix rotation or scale in import options when it does not.
3. Assign emission map to Emissive Color through a multiply node for glow strength.

## Change requests

Python scripts in Blender build mesh, texture, rig and clips. Source is not in this package. For shape, color or rig changes, ask model owner for rebuild.
