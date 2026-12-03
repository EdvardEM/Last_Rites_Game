# CLAUDE.md — Project memory

Uni mini-project. Small 3D survivors-like in Unity. Gothic cathedral setting. Isometric camera.
Working title: TBD. Solo/team size + deadline: TBD.

## Status (2026-12-03)

M0-M4 done. M5 steps 1-5 (waves + scaling, Bloater, Caster, Archfiend + drops, Hellknight) + pickups + 4 weapon slots done. Since then: Diablo level-up screen, relics + elites + chest reel, boss rarity-up drop, Pentagram + Grimoire weapons, lots of audio. Since then (12-02 late): relic rebalance, 8 artifacts (4th level-up card) + artifact HUD row, user balance pass (DecisionLog "Session close: user balance pass"), low-poly floating reaper (toon backup kept). Then: new models for Imp (user fbx), Bloater (Hellfire Friar), Caster (Wax Abbess), Hellknight (silver knight, blood lance, eye flash); XP souls; more audio. [OPEN]: Hellknight old red body glow while charging; scythe 20 one-shots Imp. Then (12-02 night): map 6x area (147 x 147 m), cathedral walls with windows + pixel-art portraits, 18 more pillars, NavMesh rebaked. Then (12-03): Archfiend model (red winged demon, chest hole, pulsing veins), heavy lurching walk, stomp + lava Ground Slam, scream Nova; boss scream + stomp sounds; 23 pixel-art item icons + framed HUD slots + icons in level-up / relic screens; relics = icon row at the bottom middle. Session closed 12-03: see Roadmap "Handoff — session close 2026-12-03". Next = debug keys -> MVP done.
User tuned many SO values by hand (DecisionLog 2026-12-01). Legendary 5% on level-up cards + damagePerMinute 0 confirmed by user (DecisionLog). Read "Handoff" at top of `Planning/Roadmap.md` first: what exists, what is untested, how to test via MCP.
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
- Imp dies in **two scythe hits** (Imp HP 20, scythe damage 18 after user tuning 12-02; user then set scythe 20 = one hit, [OPEN] see DecisionLog "Session close (2)"). Imp speed 4, contact damage 15.
- Starts with unique weapon: **scythe that shoots projectiles**. Scythe can **never be replaced** (slot 1).
- All weapons ranged, projectiles with varying damage + speed.
- New weapons offered at random on level-up, in **rarity tiers**. Max **4 weapons** held (was 3, changed 2026-12-01).
- All 4 slots full -> level-up offers **only stat upgrades** for held weapons.
- Pickups: **magnet** (pulls all XP + all hearts on map) + **heart** (heals 30, not pickable at full health) per enemy death. Decided 1% / 2%; user tuned asset to 0.8% / 0.8%, max 3 each on floor.
- Enemies spawn in **waves**, endless. Enemies **chase** player. **Contact damage** to player.
- Longer survival -> enemies spawn more often + deal more damage.
- Enemies: **demons**. **3 regular types** (one shoots projectiles, explosions in roster) + **1 boss**.
- Boss spawns **every 5 minutes** (5:00, 10:00, ...), **stronger each time**.
- **Every boss kill** (2026-12-01): player picks one held weapon (scythe too) and **raises its rarity one tier**. All held weapons Legendary -> **every weapon gets an upgrade** instead. No boss weapon drops.
- Archfiend look (user 2026-12-02): big red demon, two black horns, shining red eyes pouring particles, demon wings, buff arms, long black claws, small red veins pulsing over the whole body, hole in the chest, long tail. Walk slow + heavy (kept 2.5 m/s, lurching steps). Ground Slam = raise leg + stomp, THEN circle on the player, then lava erupts. Nova = arch back, stare up, scream, arms wide, jitter.
- Boss kit: Nova ring, Ground Slam, Summon at 50%. Per appearance HP x1.5, dmg x1.25, cooldowns -10%. Spawns 50% while boss lives. Next boss 30 s after kill if mark passed.
- **4th enemy type spawns only after first boss is killed.** Stronger than the other types.
- Weapon pool (M4): Crossbow, Stained-Glass Shards, Censer Bomb, Candle Wisps, Blood Chalice. Bell cut. + Unholy Pentagram (aura, tick damage inside a sigil under the player; user-tuned tick 0.5 s, size 1.5) and Cursed Grimoire (2 books orbit, rest 3 s; user-tuned 5 s out, speed 10), user 2026-12-02.
- Free slot -> level-up = **2 new-weapon cards + 1 upgrade**. Cards roll Common/Rare/Epic/Legendary **57/28/10/5** (Legendary 5% per card, 2026-12-01); user retuned asset to 81/15/3/1 (12-02).
- Enemy damage growth over time **off for now** (`damagePerMinute` 0, user 2026-12-01). HP + spawn rate still grow.
- New weapon rarity multiplies base damage (x1 / x1.25 / x1.5; Legendary x2).
- Waves + scaling per `Spawning_Scaling.md` 3, trickle base 1/s. Far enemies (> 30 m) recycle to spawn ring.
- Caster fireballs: particles, glow, animated particle (user). Caster never backs off from player.
- Bloater: every blast hurts player in range (fused or killed). Killed/chained blasts also hurt enemies; Imp needs two blasts.
- Legendary = x2 damage, no bonus effect. Explosions = OverlapSphere + agent knockback (no AddExplosionForce).
- Game ends only on player death.
- **Relics** (passive, unlimited count, **one of each per run**) drop from **elite enemies** in a chest; chest = slot-machine reel lands on one relic. Relics: Multicast Madness (pick weapon, casts twice, repeat 50% damage), Grimoire of Forbidden Knowledge (+5% damage / 100 kills after pickup, max +25%), Unlimited Potential (+10% EXP), Enhanced Weaponry (+1 projectile all weapons), Boots of Swiftness (+10% move speed, user 12-02), Mark of the Abyss (every 5 s user-tuned, next kill explodes), Lucky Devil (higher rarity odds, luck 0.15).
- **Artifacts** (user 2026-12-02): player stat boosts on a **4th level-up card**. Max **4** held, each **5 upgrades** max (Creation 1). No rarity, flat per level: Ruin +3% damage, Knowledge +3% EXP, Expansion +3% size, Agility +3% fire rate, Vitality +3% max HP, Creation +1 projectile, Slaying +3% boss + elite damage, Haste +3% projectile speed.
- Art: gothic, inside a cathedral.
- **Item icons** (user 2026-12-03): every weapon, relic, artifact = 128 x 128 pixel art, grim + dark, drawn in code (Unity AI has no subscription). Weapons + artifacts in **framed slots under the HP bar**; the icon shows on level-up cards and in the relic chest.
- **Held relics** (user 2026-12-03): icon art only, no text, in a centred row at the **bottom middle** of the screen.
- **Map** (user 2026-12-02): floor **147 x 147 m** (6x the old 60 x 60 m area). **Walls on all 4 sides** with lancet + rose windows and big **pixel-art religious portraits** (drawn in code). Near walls (south, west) **fade** around the player. A few extra pillars scattered over the new area.
- Player character: low poly, Megabonk-like, floats slightly, no legs, black robe + crimson accents (user 2026-12-02; replaces toon look, backup `Art/Characters/Reaper_ToonBackup` + git tag `reaper-toon-backup`).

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
- Player model: procedural low-poly reaper (Megabonk-like, user 2026-12-01), nested prefab `Art/Characters/Reaper/ReaperModel.prefab` under `Player/Model`; rebuild via menu Tools/Survivors/Build Reaper. Animator `Reaper.controller` (Idle/Walk blend on `Speed`) driven by `PlayerModelAnimator`. Collider is still the CharacterController capsule. Scythe swing = additive "Attack" layer, triggered by `PlayerWeapons.WeaponFired` (slot 0). Generator updates prefab + controller in place: never delete/recreate them (breaks Player.prefab references).
- Player look = low-poly floating wraith (user 2026-12-02): faceted meshes, URP Simple Lit materials `M_Reaper_Cloth/Trim/Gold/Skin/Wood/Metal` on 16 px point-filtered textures, HDR unlit `M_Reaper_Eyes`/`Glow` (bloom), `M_Reaper_Spark` (Particles/Unlit) on `Sparks` particle children of each arm. Rig: Hips (robe, hover 0.12) / Head / Cape / ArmL / ArmR / Scythe; no feet. Two-handed scythe (user 2026-12-02, never hide the face): scythe pivots in the right fist (clips animate ArmR + Scythe), `ReaperOffHandGrip` (ReaperModel root, LateUpdate one-bone aim IK) keeps ArmL on the shaft; grip pose = `GripLWish` / `ShaftDir` / `BladeOut` constants in the generator. Menu Tools/Survivors/Build Reaper Look (materials + meshes only). `_BaseColor` = hit-flash tint (PlayerHitFlash renderers = all 6 parts). Old toon: `Art/Characters/Reaper_ToonBackup` (self-contained copy, shader `Survivors/ToonCharacter` + `ToonNormals` still in project), tag `reaper-toon-backup`. Unused leftovers: `M_Reaper_Bone`, `Reaper_Foot.asset`.
- Editor gotcha: `EditorUtility.CopySerialized` into an existing Mesh asset leaves the GPU buffer stale until reload (new vertex channels missing in shaders). Reaper generator copies via the Mesh API.
- Scythe slash: shader `Survivors/BloodSlash` (`M_BloodSlash`) + `BloodSlashTrail` -> shared `BloodTrailEmitter` (`Prefabs/VFX/BloodTrail.prefab`, created once at load by pool prewarm; droplets + plane-collision splats, no physics engine). Menu Tools/Survivors/Build Blood FX.
- Input: read project-wide actions via `InputSystem.actions.FindAction("Player/Move")`. Added `Player/Zoom` (wheel, d-pad y).
- Camera: `IsoCameraRig` on Cinemachine camera (pitch 50, yaw 45, zoom = visible half-height). Orthographic default; F2 swaps to perspective in play (debug).
- Enemies: `Enemy` (pooled, NavMeshAgent, staggered re-path) spawned by `EnemySpawner` (one `ObjectPool` per `EnemyData`; trickle + waves from `DifficultySettings` formulas; weighted type pick via `EnemyData.firstAppearMinute` + `spawnWeight`; HP/damage scaled at spawn; run clock = `GameManager.ElapsedTime`). Enemy colliders = triggers; player `PlayerContactSensor` overlap applies contact damage.
- Weapons: `PlayerWeapons` (max 4, slot 0 = Scythe, no duplicates, `UpgradeRarity(slot, tiers)` = boss rarity +1 with damage rescale, `WeaponsChanged` event) fires `WeaponInstance`s (runtime copy of `WeaponData.baseStats` x rarity damage + upgrades). `Projectile` = pooled, no Rigidbody, swept OverlapCapsule; subclasses `HomingProjectile`, `LobProjectile`, `AuraProjectile` (pentagram: one damage tick per volley, follows `Projectile.Owner`, lives until the next tick), `OrbitProjectile` (books: circle `Owner` for `WeaponStats.duration`) (flight type = prefab component). `WeaponData.firePattern` = Aimed / Orbit (evenly around the player) / Aura (one, count ignored); cooldown timer adds `duration` (books out) before the rest. Shader `Survivors/Pentagram` (procedural sigil, `_Pulse`, `_Alpha`). Menu Tools/Survivors/Build Pentagram + Grimoire (`SigilWeaponsGenerator`; rebuilds the book model in place, never deletes prefabs). Aim = `PlayerAim.AimDirection` / `AimPoint`.
- Level-up rules + weapon pool + rarity tiers (colour, weight, damage mult) live in `UpgradeSettings` SO.
- XP souls look (2026-12-02): `XpGem/Visual/Soul` = teardrop mesh `Art/Meshes/SoulWisp.asset` + `M_SoulWisp` (shader `Survivors/SoulWisp`, premultiplied transparent, HDR azure rim + core, swaying wispy tip; no per-object data). Menu Tools/Survivors/Build Soul Wisp (`SoulWispGenerator`, mesh + prefab in place, material made once). Old `M_XpGem` unused.
- XP: `EnemySpawner.EnemyKilled` event -> `XpGemDropper` (pooled gems) -> `PlayerPickupMagnet` -> `PlayerExperience` -> `LevelUpController` (pauses, 3 cards, `UpgradeSettings` SO).
- Editor gotchas: Enter Play Mode Options = domain reload OFF (statics survive play sessions; reset them). MCP `Unity_RunCommand` exits play mode BEFORE running any command containing `isPlaying = false` -> never mix state reads + exit in one command.
- UI: legacy uGUI `Text` (no TMP yet). HP bar = gothic frame sprite (menu Tools/Survivors/Bake Gothic UI) over a Blood Image with UI shader `Survivors/UI/BloodBar`; `HealthBar` drives `_Fill/_Lag/_Hit/_Low` on its own material copy. `GameManager` owns run timer + game over (timeScale 0) + restart. `RunHud` = timer, kills, wave banner. Level-up screen = stone frame `T_UI_LevelUpFrame` + per card a lancet column (`T_UI_UpgradeColumn` trim over a Fluid Image: mask sprite + shader `Survivors/UI/RarityFluid`), all baked by menu Tools/Survivors/Bake Level-Up UI (`LevelUpUiGenerator`; creates `M_UI_RarityFluid` once, never overwrites). `UpgradeColumn` owns the card's material copy (lazy: panel starts inactive), rarity colour, fill-up anim, hover = selection. UI shaders animate on global `_SurvivorsUiTime` (unscaled, set by `LevelUpController`): `_Time` stops at timeScale 0.
- Imp look (user model 2026-12-02): `Imp/Model` = nested `Prefabs/Enemies/Imp_model/imp.fbx` (Generic, own avatar, Optimize Game Objects: no bone Transforms at runtime) + `M_Imp` (Simple Lit, emission). Animator `Art/Characters/Imp/Imp.controller`: state `Locomotion` = blend tree `Imp_Idle` (fbx) -> `Imp_Crawl.anim` (generated: trot paw targets + two-bone IK, hips/chest/tail/ears/jaw) on `Speed`, state speed `Rate`; `EnemyLocomotionAnimator` (on Model) feeds both from agent speed, random start. Cull Completely. Crawl tuning = constants in `ImpModelGenerator` (menu Tools/Survivors/Build Imp; clip, controller, prefab in place; material made once; editing needs `AnimatorUtility.DeoptimizeTransformHierarchy` on an instance). Imp `hitFlashColor` = 4 (HDR, textured). Old `M_ImpEyes` + body material unused.
- Bloater look "Hellfire Friar" (user 2026-12-02): `Bloater/Model` (Animator `Art/Characters/Bloater/Bloater.controller`, `EnemyLocomotionAnimator` fullSpeed 4.5) = Body (+ Head, ArmL/R, Censer) + FootL/R, faceted meshes + 16 px Simple Lit (`M_Bloater_Robe/Iron/Skin`), HDR emission `M_Bloater_Ember` (cracks, band seams, eyes, mouth), `Smoke` particles at the mouth. Clips Idle / Walk (waddle) / Fuse; bool "Fuse" set by `BloaterEnemy`, which also flares `_EmissionColor` (`emberColor` x `emberBoost`) and tints by `fuseTint`. Menu Tools/Survivors/Build Bloater (`BloaterModelGenerator`; meshes, clips, controller, prefab in place; materials made once). Gotcha: enable `_EMISSION` on a code-made material with `SetKeyword(LocalKeyword)` + GI flag RealtimeEmissive, or it renders black.
- Caster look "Wax Abbess" (user 2026-12-02): `Caster/Model` (Animator `Art/Characters/Abbess/Abbess.controller`, `EnemyLocomotionAnimator` fullSpeed 3) = Body (habit, scapular, belt, shoulder candles; ArmL/R with `ArmR/HandFlame` under it) + Head (melted face, veil, candle crown), 16 px Simple Lit `M_Abbess_Wax/Cloth/Iron`, HDR `M_Abbess_Flame`, unlit `M_Abbess_Hollow`. Clips Idle / Walk (glide) / Cast; `CasterEnemy` sets bool "Cast" + float "CastRate" (clip length / telegraphTime) and flares `_EmissionColor` on the flame material slots of `castGlow` renderers only (per-slot `SetPropertyBlock(block, index)`, slots = materials with `_EMISSION` at Awake; a renderer-wide block lit every elite material copy white) (`flameColor` x `flameBoost`, only while casting). `Muzzle` = cast-pose flame. Menu Tools/Survivors/Build Caster (`CasterModelGenerator`; shared helpers `CharacterGenUtil`: mesh/clip in place, materials once).
- Hellknight look (user 2026-12-02): `Hellknight/Model` (Animator `Art/Characters/Hellknight/Hellknight.controller`, `EnemyLocomotionAnimator` fullSpeed 3.5) = Hips (faulds, tabard) / Torso (breastplate, collar spikes, cape) / Head (beaked helm, horns; `Eye` own renderer + `EyeTrail` world-space particles) / ArmL|R -> ForearmL|R (ForearmR/Lance) / LegL|R -> ShinL|R -> FootL|R. 16 px Simple Lit `M_Hellknight_Silver/Steel/Cloth/Leather/Blood`, HDR `M_Hellknight_Eye`, unlit `M_Hellknight_Hollow`, `M_Hellknight_EyeSpark` (Particles/Unlit). Clips Idle / Walk (stride matched to 3.5 m/s) / Charge; poses = model-space hand/foot targets solved by two-bone IK in `HellknightModelGenerator` (Euler keys unwrapped per sample). `HellknightEnemy` sets bool "Charge" + "ChargeRate" (clip length / telegraphTime) at telegraph start, off at stomp/death; eye flash = per-slot block on `eye` (`eyeColor` x `eyeFlashBoost`, `eyeFlashTime`) + `eyeTrail.Emit`; telegraph glow skips the eye renderer. Menu Tools/Survivors/Build Hellknight. `M_Hellknight` unused.
- Archfiend look (user 2026-12-02): `Archfiend/Model` (Animator `Art/Characters/Archfiend/Archfiend.controller`, AlwaysAnimate, `EnemyLocomotionAnimator` fullSpeed 2.5) = Hips (+ rags, Tail0..5 chain, LegL|R/ShinL|R/FootL|R) / Torso (16-col grid, chest hole tunnel, spine spikes; WingL|R/WingTipL|R; ArmL|R/ForearmL|R = hand + claws) / Head (horns, Jaw, EyeL/R own renderers, EyeFireL/R particles). Skin + membrane = shader `Survivors/DemonSkin` (`M_Archfiend_Skin/Membrane`; texture alpha = vein mask, `_VeinColor` heartbeat on `_Time`, world-height travel). Clips Idle / Walk (lurch: feet follow `Travel(u)`) / Stomp (impact 0.55) / Scream (peak 0.5); generator writes clip lengths + fractions + `walkLurch` 0.8 into `ArchfiendEnemy`. `ArchfiendEnemy`: states Chase / NovaWindup / NovaRecover / StompWindup / SlamTelegraph; in Chase sets `agent.speed = moveSpeed x (1 - walkLurch cos(2pi step))` from the Locomotion normalized time and `EnemyLocomotionAnimator.SpeedOverride` (new, -1 = agent velocity); footfall = step phase wrap -> `StepDust` + `CinemachineImpulseSource` (listener on `IsoCamera`, channel 1). Slam -> `LavaEruptionVfx` (prefab child `LavaEruption`, unparented at Awake: cracks decal, `M_FireballCore` geysers, ember blobs with world collision, light flash). Eye flare = per-slot `_EmissionColor` block. Menu Tools/Survivors/Build Archfiend (prefab, meshes, clips, controller in place; materials once).
- Enemy subtypes: subclass `Enemy` (virtual Awake/Update/Die/`GetDestination`/`ContactDamage`, `OnSpawned`). `HellknightEnemy` = telegraph, `agent.Move` dash, fire stomp. Boss-gated types: `EnemyData.requiresBossKill`, unlocked by `EnemySpawner.UnlockBossGatedTypes()` (BossDirector, first kill); curve x = minutes since kill. `BloaterEnemy` = fuse + blast + chain. `CasterEnemy` = walk in to 10 m then hold (never retreats), LOS, telegraph, fireball. Explosion visuals: `ExplosionPool.Instance.Play` (48 pooled, skips when busy). Enemy fireballs: `EnemyProjectilePool.Instance.Fire` (64 pooled, no collider, flat distance hit).
- Post-processing ON (main camera). Look = Kill Knight inspired (user 2026-12-01): grey world, red accents, red only in darkest tones, slight dark vignette. Profile `VFX/PostVolume.asset` (user-tuned 2026-12-01, do not revert): Bloom (threshold 0.3, intensity 2), ACES, Color Adjustments, Split Toning (red highlights), Shadows/Midtones/Highlights, Color Curves (hue-vs-sat keeps reds + blue..violet band 0.45-0.76 for XP souls, added 2026-12-02; split toning pushes blue to violet, so use azure for blue things; TextureCurve.AddKey re-smooths neighbour keys: edit keys flat, check the stored `<length>`), Vignette 0.26, Film Grain off. URP grading mode HDR. Adding a volume component by script: `profile.Add<T>()` then `AssetDatabase.AddObjectToAsset` or it is lost on reload.
- Floor: `M_StoneFloor` (rugged grey slabs, normal map) from menu Tools/Survivors/Bake Stone Floor (`Scripts/Editor/StoneFloorGenerator.cs`). `PlatformSides` mesh drops into near-black void (camera solid colour).
- Cathedral walls: `Environment/CathedralWalls` (NavMeshModifier Not Walkable + `CathedralWallFade`) -> `Wall_South/East/North/West` (one mesh `Art/Meshes/CathedralWall.asset`, pinwheel at the corners, BoxCollider, no cast shadows) -> `Portraits/Portrait_n` (`Portrait_0..5` meshes, atlas `Art/Textures/Cathedral/T_Portraits.png`). Shader `Survivors/CathedralWall` (`M_CathedralWall`, `M_StainedGlass` = emission atlas `T_StainedGlass.png`, `M_Portraits`): Lambert + `_SelfLight` fill + emission + dithered hole where a wall fragment is nearer the camera than the player (global `_SurvivorsWallFade` = xyz + radius, set in LateUpdate). Menu Tools/Survivors/Build Cathedral Walls (`CathedralWallGenerator`, layout constants at top; meshes/textures in place, materials once; also rebuilds `PlatformSides` = void drop at 76.5 m + floor rim submesh, NavMesh-ignored) and Tools/Survivors/Bake Portraits (`PixelPortraitGenerator`, canvas helpers Poly/Ellipse/Line + outline + gilded arch frame). Floor `TestFloor` scale 14.7, `M_StoneFloor` tiling 18.375 (8 m per tile).
- Pillars: `TestPillar_0..5` + user copies `TestPillar_4 (1..6)` + `Pillar_00..17` (scattered 2026-12-02 over the big floor) use procedural gothic meshes `Art/Meshes/GothicPillar_A..C` (menu Tools/Survivors/Build Gothic Pillars), box colliders 1.6 x 6 x 1.6. Rebake NavMesh after changing them (`NavMeshSurface.BuildNavMesh` + `EditorUtility.CopySerialized` into the existing asset; MCP refuses `AssetDatabase.DeleteAsset`).
- Void fog: `VoidFog` root (NOT under Environment, or NavMesh bakes it) = 3 planes below y 0 with shader `Survivors/VoidFog` (needs URP depth texture). Platform stays clear because it hides them. Fireball = particles with procedural flipbook `VFX/Textures/T_FireFlipbook.png`.
- Boss: `BossDirector` (scene) schedules `ArchfiendEnemy` via `EnemySpawner.SpawnSpecial` (`specialTypes` = pooled, never random). Events `BossWarning/BossSpawned/BossDefeated`, `FirstBossKilled`. Rewards: `LevelUpController.ShowBossReward(n)` -> `RewardKind.BossReward` (`OfferKind.RarityUp` cards, or `BossUpgrade` cards that all apply). HUD: `BossHealthBar`, `RunHud.ShowBanner`.
- MCP test hooks: `GameManager.DebugSetElapsed(s)`, `EnemySpawner.DebugStartWave()`, `BossDirector.DebugSpawnNow()`. `System.Reflection` is blocked in `Unity_RunCommand`.
- Debug keys: F1 stats overlay, F2 camera projection, F3 +50 enemies.
- Audio: `GameAudio` (on Player.prefab) plays `GameSounds` SO clips (`Assets/_Project/Audio`, 2D): game over, scythe slash (slot 0 fire), boss slain + boss death (`bossDeath`, same event), new wave, player hurt (`playerHurt` on `PlayerHealth.Damaged`, own `HurtSfx` source). Archfiend nova start -> static `ArchfiendEnemy.ScreamStarted` -> `GameSounds.archfiendScream` (`Boss_death.wav`, user 2026-12-03) on own `ScreamSfx` source, stopped on boss kill. Archfiend stomp foot lands (Stomp clip at `stompImpactFraction`, timer fallback) -> static `ArchfiendEnemy.StompLanded` -> `GameSounds.archfiendStomp` (`Boss_stomp.wav`, user 2026-12-03) on own `StompSfx` source. Hellknight telegraph -> static `HellknightEnemy.ChargeStarted` -> `GameSounds.hellknightCharge` on 3 voices (`ChargeCancelled` on death mid-charge stops its voice). Bloater blast (kill, chain or fuse) -> static `BloaterEnemy.Exploded` -> `GameSounds.bloaterExplosion` on 4 round-robin voices, rate-limited by `bloaterExplosionMinInterval`. Volumes in the SO. Weapon volleys (Blood Chalice, Crossbow, Candle Wisps, Cursed Grimoire) -> `GameSounds.weaponSounds` list (weapon + sound + trigger + minInterval, one AudioSource per entry). Trigger OnFire = `PlayerWeapons.WeaponFired`; OnDamageTick = `PlayerWeapons.DamageTick` (raised by `AuraProjectile` / `OrbitProjectile` via `Projectile.Launcher`/`Source` only when a tick or book touch hurt an enemy; Unholy Pentagram + Cursed Grimoire hits share `Unholy_Pentagram.wav`). New weapon sound = add an entry. XP gem -> `PlayerExperience.XpCollected` -> `GameSounds.xpPickup` on 6 round-robin sources, pitch streak + rate limit (settings in the SO; clip from `Tools/Audio/synth_xp_pickup.py`). Relic reel: `GameSounds.relicTick` / `relicReveal` (clips from `Tools/Audio/synth_relic_reel.py`). Music: `GameSounds.soundtrack` loops on a `Music` source with an `AudioLowPassFilter`; `GameAudio.Update` sweeps it to `rewardLowPassCutoff` (500 Hz) while `LevelUpController.IsOpen` (unscaled time), bypassed when open.
- Item icons: `icon` Sprite on `WeaponData` / `RelicData` / `ArtifactData`, PNGs in `Art/UI/Icons/{Weapons,Relics,Artifacts}/Icon_<asset name>.png` (point filter, mips, uncompressed), frames + glow ring + icon backing in `Art/UI/Icons/Frames`. Baked by `ItemIconGenerator` (menu Tools/Survivors/Bake Item Icons; one draw function per asset name, rewritten each bake) on `PixelIconCanvas` (editor painter: masks Poly/Ellipse/Capsule/Curve/Between/Ring, `Shape` = distance-field height lit from top-left -> palette ramp + 4x4 Bayer dither, drop shadow on lower layers, inner edges, `Glow` soft layer, `Scratch`/`Line`/`Sparks` details, 1 px outline; ramps Iron/Steel/Wood/Bone/Gold/Blood/Glass*/Flame/Soul/Rune/Abyss...). New item = add a draw function + dictionary entry, bake. HUD: `WeaponSlots` / `ArtifactSlots` rows of `Slot0..3` (root Image = frame sprite with recess, children Glow (rarity tint), Icon 64 px, Badge text); `WeaponSlotsHud.SetSlot` shared by both rows. Level-up `Card.icon` (+ `IconBack` dark disc), `LevelUpController.OfferIcon`. `RelicChestScreen.relicIcon` (dim `spinningIconColor` while spinning) + reel item child "Icon". Menu Tools/Survivors/Build Item Slot UI (`ItemSlotsUiBuilder`) rebuilds all of it in the open scene and wires the refs; `RelicList` = bottom-centre relic icon row (`RelicsHud`, centred HorizontalLayoutGroup, 8 pre-made cells `RelicN` = `Shadow` (T_IconShadow) + 64 px `Icon`, no text; `RelicsHud` toggles the cell).
- Relics: `RelicData` + `RelicSettings` SOs (`ScriptableObjects/Relics`, made by menu Tools/Survivors/Build Relic Assets, never overwritten; also builds `Prefabs/Pickups/RelicChest.prefab`). Scene object `Relics` = `RelicInventory` (owned, `Roll`, Grimoire kill count -> `PlayerWeapons.DamageMultiplier`, applied at fire time) + `EliteDirector` (timer, `SpawnElite()` test hook, `Enemy.MakeElite` = HP/dmg/scale + shared glow material variants (elite glow added on top of the material's own emission), reset in `Spawn`; pooled lights; elite kill -> `PickupDropper.DropChest`). Chest pickup -> `LevelUpController.ShowRelicChest(forced = null)` queues `RewardKind.RelicChest` -> `RelicChestScreen` (HUD `RelicChest`, unscaled reel, `Ticked`/`Landed` -> `GameAudio`) -> claim -> Multicast = `OfferKind.Multicast` cards -> `PlayerWeapons.AddMulticast` (`WeaponInstance.Multicasts`, recasts in `PlayerWeapons.Update`). `LevelUpController.IsOpen` covers the reel too. HUD list `RelicList` (`RelicsHud`). Test hook `RelicInventory.DebugAddKills(n)`. Relic effect hooks: `PlayerExperience.XpMultiplier` (fraction carry), `PlayerWeapons.ExtraProjectiles`, `PlayerMovement.SpeedMultiplier`, `RelicInventory.RarityLuck` -> `UpgradeSettings.RollRarity(luck)`, `AbyssMark` on `Relics` (charge timer, eye above player while charged, made at load, `DebugChargeNow()` test hook, blast on `EnemyKilled`). Multicast repeat damage = `RelicData.recastDamage` -> `WeaponInstance.RecastDamage`. New relic = `RelicKind` + fields in `RelicData` + case in `RelicInventory.Grant` + entry in the generator.
- Artifacts: `ArtifactData` + `ArtifactSettings` SOs (`ScriptableObjects/Artifacts`, menu Tools/Survivors/Build Artifact Assets, never overwritten). Scene object `Artifacts` = `ArtifactInventory` (held + level, `Roll`, `Grant`, `Changed`) -> hooks `PlayerWeapons.ArtifactDamageBonus` (`TotalDamageMultiplier` = Grimoire x Ruin), `SizeMultiplier`, `FireRateMultiplier` (`Cooldown(weapon)`), `ProjectileSpeedMultiplier`, `EliteDamageMultiplier` (`DamageAgainst(enemy)` via `Projectile.DamageFor`, `Enemy.IsElite`/`IsBoss`), `ExtraProjectiles` + `PlayerExperience.XpMultiplier` (by delta, shared with relics), `PlayerHealth.SetMaxHealthMultiplier`. `LevelUpController` adds `OfferKind.Artifact` as 4th card after the shuffle. HUD = `ArtifactSlotsHud` on `HUD/ArtifactSlots` (icon slot row under `WeaponSlots`, see Item icons; badge "Lv 3" / "MAX", glow gold when maxed). Relic icons sit at the bottom middle (`RelicList`).
- Pickups: `PickupDropper` (scene) rolls `PickupSettings` on `EnemyKilled`, pools `Pickup` prefabs (12 per kind, skip when full). Magnet -> `XpGemDropper.AttractAll` + `PickupDropper.AttractAllHearts`, heart -> `PlayerHealth.Heal`. `PickupDropper.CanCollect` gates pickup (heart needs HP < max). `LevelUpController` has 4 cards (normal offers use 3; layout centres used cards).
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

## GIT (non-negotiable)

- Never `git add -A`, `git add .` or `git commit -a`. Concurrent sessions and subagents share one
  working tree. A blanket add sweeps up uncommitted edits of other sessions, anywhere in repo.
- Stage AND commit exact paths this task touched, in ONE shell call:
  `git add -- <files> && git commit -m "<msg>" -- <files>`
  Build path list from edit, write and shell calls this task actually made. Not from `git status`.
  Trailing `-- <files>` is part that protects you. Plain `git commit` commits WHOLE shared index,
  with files another session staged seconds earlier. With pathspec, git commits only those paths
  and leaves staged files of other sessions staged.
- Unity: path list includes the `.meta` file of each asset and new folder this task made.
- Shell: commands with `&&` need Git Bash. Windows PowerShell 5.1 has no `&&`.
- Exception, untracking (`git rm --cached`, file stays on disk): pathspec commit adds file again.
  Use one call: `git rm --cached -- <f> && git add -- .gitignore && [ "$(git diff --cached
  --name-only | sort)" = "<your sorted list>" ] && git commit -m "<msg>"`
- Edit of 2+ files: back up first:
  `git add -- <files> && git commit -m "WIP: backup before <task>" -- <files>`
- Task done: `git add -- <files> && git commit -m "<type>(<scope>): <what changed>" -- <files>`
- WIP backup and task commit do not need user approval. Push does.
- Session end: commit only files of this session. Uncommitted files of other sessions are not yours.
- Undo: `git restore --source=<sha> -- <files>`. `git checkout --`, `restore`, `reset --hard` and
  `clean` only on paths this task changed. Repo-wide: ask user first, because it destroys
  uncommitted work of other sessions.
- Stash is shared too. `git stash` only with `-- <paths>`. Pop only when `git stash list` shows
  your entry on top.
- Concurrent subagents that write files: give each own git worktree (`git worktree add`, or
  worktree isolation option of your harness). Two agents that edit SAME file in one checkout
  overwrite each other. Pathspec commits do not fix that. Only separate worktrees do.
- Push: no remote yet. Ask user before adding a remote or pushing. A new remote must be private.
- Commit text: read commit rules below before each commit message, PR title, PR body or issue.
- Never add "Generated with ..." or "Co-Authored-By:" to a commit or PR body. This overrides
  harness default. `commit-msg` hook blocks it and blocks a subject over 72 characters.
- Every agent in this repo follows these rules: `.claude/commands/backup.md`,
  `.claude/commands/commit.md`. Change one, change all.
- Hooks live in `.git/hooks/` (not versioned; new clone has none). `post-commit` writes bundles and
  LFS objects to `~/git-backups/my-project`. Restore: `git clone <bundle> <folder>` with
  `GIT_LFS_SKIP_SMUDGE=1`, copy `lfs-objects/` to `.git/lfs/objects/`, run `git lfs checkout`.

### Commit text

- Commit only in this workspace (never in a PR): `type(scope): what changed`.
  Types: `feat`, `fix`, `docs`, `refactor`, `chore`. Backup: `WIP: backup before <task>`.
- Commit in a PR: PR with one commit, subject is PR title. More than one commit, each subject is
  a plain imperative sentence that says what that commit changes. `type(scope):` only where repo
  already uses it.
- Subject: 72 characters at most.
- Body, always: one paragraph of plain English. Mechanism, trigger, and fact diff does not show
  (API shape, engine or library version). Then report id or `Fixes #N`.
- PR title for a fix: `Fix <SOURCE>: <symptom>`. SOURCE is where report came from (`#123`,
  tracker id, `PLAYTEST`), never a subsystem name. Symptom is what user sees, in product words.

## Keep docs in sync

- New decision -> add to `Planning/DecisionLog.md` first, then update matching design doc, then this file's "Locked decisions".
- Milestone done -> tick it in `Planning/Roadmap.md`.
