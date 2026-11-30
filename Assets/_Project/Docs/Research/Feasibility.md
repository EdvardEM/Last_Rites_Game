# Feasibility

Assessed: 2026-11-30

## 1. Verdict

**Feasible** for uni mini-project, if scope stays small:
1 character, 1 cathedral map, 3-4 enemy types (+ optional boss), 4-6 weapons, simple UI.
Core loop is simple systems. Main risks = art time + crowd performance, not code complexity.

## 2. Feature difficulty

| Feature | Difficulty | Note |
|---|---|---|
| Isometric follow camera | Easy | Script or Cinemachine. |
| Player movement (camera-relative) | Easy | Input System `Move` action exists. |
| Contact damage + i-frames | Easy | Trigger collider + timer. |
| Enemy chase (NavMesh) | Easy-Medium | Needs AI Navigation package + baked NavMeshSurface. |
| Wave spawner + endless scaling | Medium | Formulas + ScriptableObject tuning. |
| Projectile weapons (data-driven) | Medium | ScriptableObjects + pooling. |
| Level-up offers + rarity + 3 slots | Medium | Weighted random + UI cards + pause. |
| XP gems + magnet pickup | Easy | Trigger + lerp to player. |
| HUD + menus | Easy-Medium | uGUI already installed. |
| Gothic cathedral level | Medium-Hard | Art time. ProBuilder blockout keeps it in scope. |
| Lighting (baked GI + candles) | Medium | Bake times + many point lights in URP. |
| Shaders (hit flash, dissolve) | Medium | Shader Graph in URP. |
| 250+ enemies at stable FPS | Medium-Hard | Pooling, staggered re-path, alive cap. |
| Animations / ragdolls | Medium-Hard | Depends on models. Ragdoll = stretch. |

## 3. Risks + mitigation

| Risk | Mitigation |
|---|---|
| Art eats all time | ProBuilder blockout first, swap art late. Lock gameplay before art. |
| Crowd perf drops | Pools, alive cap, stagger `SetDestination`, profile early (M2). |
| NavMesh crowd jams in narrow aisles | Wide aisles in level design, low-quality avoidance, test with 200 agents. |
| Dark scene unreadable | Emissive projectiles, rim/outline shader, keep floor mid-tone. |
| Balance never feels right | All numbers in ScriptableObjects. Debug keys: +XP, +1 min, spawn wave. |
| Isometric input feels skewed | Camera-relative movement from day 1. |
| Scope creep | Roadmap MVP = M0-M5. Everything else stretch. |

## 4. Project tech state (checked 2026-11-30)

- Unity **6000.6.11f1**, **URP** 17.6.0 (pipeline asset `PC_RPAsset`).
- Input System 1.20.1 + `Assets/InputSystem_Actions.inputactions`.
- uGUI 2.6.0. Unity AI Assistant package (asset generation) installed.
- Only scene: `Assets/Scenes/SampleScene.unity`.

### Packages missing (install in M0)

| Package | Why |
|---|---|
| `com.unity.ai.navigation` | NavMeshSurface baking + NavMesh requirement. |
| `com.unity.probuilder` | Cathedral level (ProBuilder requirement). |
| `com.unity.cinemachine` (optional) | Camera follow/damping. Plain script also fine. |
| Shader Graph | Ships with URP. Check available. |
