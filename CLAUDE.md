# CLAUDE.md — Project memory

Uni mini-project. Small 3D survivors-like in Unity. Gothic cathedral setting. Isometric camera.
Working title: TBD. Solo/team size + deadline: TBD.

## Status (2026-11-30)

M0-M3 done. Next = M4. Read "Handoff" at top of `Planning/Roadmap.md` first: what exists, what is untested, how to test via MCP.
Git repo: branch `main`, Git LFS for binaries (`.gitattributes`), no remote. Unity Version Control disconnected; git only.

## Full docs

All design docs live in `Assets/_Project/Docs/`. Start at `Assets/_Project/Docs/README.md`.
- Design: `Design/GDD.md`, `Design/Weapons.md`, `Design/Enemies.md`, `Design/Spawning_Scaling.md`
- Research: `Research/ReferenceGames.md`, `Research/Feasibility.md`
- Planning: `Planning/RequirementsMapping.md`, `Planning/Roadmap.md`, `Planning/DecisionLog.md`

Tags in docs: [DECIDED] user confirmed, [PROPOSAL] Claude idea, [OPEN] needs answer, [STRETCH] if time.

## Locked decisions (user, 2026-11-30)

- 3D world, isometric top-down camera, **orthographic**. Vampire Survivors-inspired.
- One playable character. Moves in all directions.
- **Player aims with mouse. Weapons fire automatically.** Player only aims. Faint ground ring + arrow under player shows aim direction.
- Imp dies in **two scythe hits** (Imp HP 20, scythe damage 10).
- Starts with unique weapon: **scythe that shoots projectiles**. Scythe can **never be replaced** (slot 1).
- All weapons ranged, projectiles with varying damage + speed.
- New weapons offered at random on level-up, in **rarity tiers**. Max **3 weapons** held.
- All 3 slots full -> level-up offers **only stat upgrades** for held weapons.
- Enemies spawn in **waves**, endless. Enemies **chase** player. **Contact damage** to player.
- Longer survival -> enemies spawn more often + deal more damage.
- Enemies: **demons**. **3 regular types** (one shoots projectiles, explosions in roster) + **1 boss**.
- Boss spawns **every 5 minutes** (5:00, 10:00, ...), **stronger each time**.
- **First boss** drops guaranteed **Legendary** weapon. Player may **replace one held weapon** with it (never scythe).
- **Later bosses** drop **big stat upgrades**, no new weapons.
- **4th enemy type spawns only after first boss is killed.** Stronger than the other types.
- Game ends only on player death.
- Art: gothic, inside a cathedral.

Roster (names approved, stats = proposal): Imp (swarmer), Brimstone Bloater (exploder),
Hexfire Caster (ranged), The Archfiend (boss), Hellknight (post-boss). Details: `Design/Enemies.md`.

## Open questions (see `Planning/DecisionLog.md`)

Deadline + team size, enemy visuals/art source.
User wants more enemy talk later — expect roster changes.
Do not treat defaults as decisions. Ask when a task depends on one.

## Course requirements

Slide lists 11 optional features (camera, direct control, indirect interaction, scripted AI,
materials/lights/GI, physics, NavMesh, ProBuilder/Terrain, animation/ragdoll/IK, particles/procedural, shaders).
Mapping to game features: `Planning/RequirementsMapping.md`. Keep coverage when changing design.

## Tech

- Unity 6000.6.11f1, URP 17.6.0, Input System 1.20.1 (`Assets/InputSystem_Actions.inputactions`), uGUI.
- Unity AI Assistant package installed. Unity MCP connected: use `Unity_RunCommand` for editor actions.
- Installed (M0): `com.unity.ai.navigation` 2.0.17 (NavMesh), `com.unity.probuilder` 6.1.4, `com.unity.cinemachine` 6.6.0 (camera = Cinemachine, [DECIDED]).
- Input: read project-wide actions via `InputSystem.actions.FindAction("Player/Move")`. Added `Player/Zoom` (wheel, d-pad y).
- Camera: `IsoCameraRig` on Cinemachine camera (pitch 50, yaw 45, zoom = visible half-height). Orthographic default; F2 swaps to perspective in play (debug).
- Enemies: `Enemy` (pooled, NavMeshAgent, staggered re-path) spawned by `EnemySpawner` (one `ObjectPool` per `EnemyData`). Enemy colliders = triggers; player `PlayerContactSensor` overlap applies contact damage.
- Weapons: `PlayerWeapons` (max 3, slot 0 = Scythe) fires `WeaponInstance`s (runtime copy of `WeaponData.baseStats` + upgrades). `Projectile` = pooled, no Rigidbody, swept OverlapCapsule. Aim = `PlayerAim.AimDirection`.
- XP: `EnemySpawner.EnemyKilled` event -> `XpGemDropper` (pooled gems) -> `PlayerPickupMagnet` -> `PlayerExperience` -> `LevelUpController` (pauses, 3 cards, `UpgradeSettings` SO).
- Editor gotchas: Enter Play Mode Options = domain reload OFF (statics survive play sessions; reset them). MCP `Unity_RunCommand` exits play mode BEFORE running any command containing `isPlaying = false` -> never mix state reads + exit in one command.
- UI: legacy uGUI `Text` (no TMP yet). `GameManager` owns run timer + game over (timeScale 0) + restart.
- Debug keys: F1 stats overlay, F2 camera projection, F3 +50 enemies.
- Pools: prewarm at load via `PoolUtil.Prewarm` (never Instantiate mid-play). XP gem cap 200 (`XpGemDropper.maxGems`), overflow XP merges into one big gem.
- Physics: Simulation Mode = Script, no `Physics.Simulate` anywhere. Physics = queries only. `PhysicsQuerySync` (GameManager object) syncs transforms once per frame. Never add dynamic Rigidbodies / OnTrigger / OnCollision without revisiting this.
- Perf test: `Builds/PerfTest*/Cathedral.exe -perftest [-perfseconds N] [-perfout file] [-perfidle] [-perfvsync N] [-perffps N]`. Dev builds also log per-marker spike breakdown. In editor: add `PerfTestMode` in play mode. `-screen-width/-height` args persist in the registry.
- Property blocks: set only while an effect runs, then `SetPropertyBlock(null)`. A kept block breaks SRP Batcher.
- Perf (2026-11-30): FPS cap 240 [DECIDED] in `GameManager`. Imp + XpGem prefabs have kinematic Rigidbody (moving colliders need one). Enemy + Pickup layers collide with nothing in the matrix: find them via Overlap queries only, no OnTrigger. Keep per-frame code GC-free (no OnGUI, no per-frame string building).
- Main scene: `Assets/_Project/Scenes/Cathedral.unity` (only build scene). Layers: Player 8, Enemy 9, Projectile 10, Pickup 11, Environment 12.

## Conventions

- All project content under `Assets/_Project/` (Docs, Scripts, Prefabs, ScriptableObjects, Materials, Shaders, Scenes, Art, Audio, VFX, UI).
- Tuning numbers in ScriptableObjects (`WeaponData`, `EnemyData`, `DifficultySettings`), not hard-coded.
- Pool enemies, projectiles, XP gems, VFX (`UnityEngine.Pool.ObjectPool<T>`).
- Create folders/assets through Unity (MCP or editor) so `.meta` files exist. After writing files from outside, run `AssetDatabase.Refresh()`.

## Keep docs in sync

- New decision -> add to `Planning/DecisionLog.md` first, then update matching design doc, then this file's "Locked decisions".
- Milestone done -> tick it in `Planning/Roadmap.md`.
