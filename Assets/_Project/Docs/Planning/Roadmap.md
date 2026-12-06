# Roadmap

Build order. Each milestone = playable. Deadline: [OPEN] — ask user.
MVP = M0-M5. M6-M7 = make it pretty + course extras.

## Handoff — session close 2026-12-06 evening (START HERE)

Everything committed except `ProjectSettings/VersionControlSettings.asset` ([OPEN], Unity flips it to "Unity
Version Control", project is git only, do not commit) and `.mcp.json` (user's local MCP config, never commit).
`Poster/` (repo root, outside Assets) = 3 poster renders 3300 x 5100 (LFS), committed at close.
User's tuning committed at close (DecisionLog "Session close (evening)"). The Docs folder had been dragged into
`Audio/Docs` by accident: moved back (same GUIDs), paths in CLAUDE.md are right again.
Done since the 12-06 morning close (DecisionLog 2026-12-06, newest on top):
- Relic chest = hell slot machine (click the machine, icons rush right -> left, name + effect under it; magma,
  embers, glow; `RelicMachineBuilder` / `RelicMachineArtGenerator`, shaders `HellMachine/MagmaPool/HellAura/
  ReelWindow` + `HellLava.cginc`). Reward sound `Reliaquary_soundeffect.wav` on landing.
- Boss HP bar = magma crust outline + fluid magma fill (`BossBarBuilder`, `Survivors/UI/BossMagmaBar`); stays in
  place and dims in the pause menu (no longer moves over the veil). Wave banner moved to y -178 under it.
- HP bar skull with animated magma eyes; weapon / artifact slot frames re-baked in the bar's lit iron + brass style
  (`GothicUiGenerator`, Tools/Survivors/Bake Gothic UI; Bake Item Icons calls it for the slot frames).
- Sounds: magnet + heart pickup, Archfiend slam lava (`ArchfiendEnemy.LavaErupted`), Hellknight charge offset
  0.8 s into the clip so it fills the build-up.
- Relics: Vitality's Embrace (0.5 HP/s regen), Gilded Fortune (+25% gold). Mark of the Abyss text updated.
- Level-ups always show 4 cards. Censer Bomb + Stained-Glass Shards removed from the weapon pool (assets kept).
- Start menu built then scrapped (Reaper head icon kept). Poster renders in `Poster/`.
[OPEN] for the user: boss-slain + boss-death sounds are now empty in `GameSounds` (on purpose?); older items from the morning handoff below (maxPerKind, Exocet licence, blast rule, what coins buy...).
Not hand-played: slot machine lever pull / shake / motion trail at real frame rate (editor was throttled), magma
eyes + boss bar damage trail in a real fight, regen + gold relics over a full run, 4-card fallback paths beyond
"artifacts maxed + slots full".
MCP test tips (new): Unity in the background stalls play mode: `EditorApplication.isPaused = true;
EditorApplication.Step();` = one frame per command (several Steps in one command -> recursive PlayerLoop errors).
HUD renders: switch the HUD canvas to ScreenSpaceCamera with a temp camera, render the world with `Camera.main`
first, then the HUD with post off (overlay UI gets no grade). Never call UI `Show` methods in edit mode (they
instantiate pooled items into the scene). Edit-mode render tricks that toggle components must restore the exact
saved state (16 slot glow images got flipped once); check `git diff` of the scene before saving.

## Handoff — session close 2026-12-06 (morning)

Everything committed except `ProjectSettings/VersionControlSettings.asset` ([OPEN], Unity flips it to "Unity
Version Control", project is git only, do not commit) and `.mcp.json` (user's local MCP config, never commit).
User's PickupSettings Inspector tuning committed at close (chances 0.003 / 0.004, heal 35, maxPerKind 999999999).
Done this session (DecisionLog 2026-12-05 .. 12-06, newest on top there):
- Enemies as big as the player (prefab root scale: Bloater 1.3, Caster 1.2, Hellknight 1.15), Imp unchanged,
  Archfiend x1.5. Colliders + agents grow too; Archfiend slam marker + lava cancel the root scale in code.
- Camera starts one zoom tick further out (`IsoCameraRig.zoom` 10).
- Magnets + hearts despawn after 60 s (`PickupSettings.magnetLifetime` / `heartLifetime`, blink last 3 s).
- Fix: elites dropped no relic chests. `maxPerKind` 999999999 made the pickup pool alloc throw before the chest
  pool existed; pools now capped at 64, chest pool built first.
- Fix: HUD timer was invisible (50 px box, font needed 50.14 px, Truncate dropped the line). Now 64 px + Overflow.
- Candle Wisps: blue fire (azure palette), homing locks on (straight at the target, no turn limit).
- Boss bar: name "Archfiend I / II / III" above it; stays visible in the pause menu (drawn over the veil, moved
  under the menu timer).
- Brimstone Bloater: real explosion (`BloaterExplosionVfx`, Tools/Survivors/Build Bloater Explosion): flash,
  fire billows, upward jet, smoke, hot shards, sparks, scorch + embers, plus an orange/red see-through pressure
  dome (shader `Survivors/ShockDome`). Pool of 40, oldest restarts, max 4 lights. Other explosion users (Archfiend
  slam, fireball impacts) still use the old yellow shell.
- UI font = Exocet Heavy (user's files in `Assets/_Project/Font`). All screens checked; relic reel names fixed.
- Level-up header "Upgrade your arsenal"; weapon cards tagged "WEAPON · ..." (one-line best-fit tag).
- Mark of the Abyss: 5% per weapon hit (`PlayerWeapons.EnemyHit`), hit enemy explodes with the Bloater blast + sound,
  4 m AoE (60% of its max HP, min 40; bosses + elites use the min), no chains.
[OPEN] for the user: PickupSettings `maxPerKind` 999999999 (acts as 64 now; meant "no limit"?); Exocet licence
(files from wfonts.com, commercial Emigre font: fine for uni, check before shipping); Mark of the Abyss boss/elite
min-damage rule [PROPOSAL]; enemy size factors [PROPOSAL]; Candle Wisp icon still warm-coloured (offered blue,
no answer); Archfiend slam / fireball impacts could get the new explosion style (offered, no answer); older items
below (blast rule, what coins buy, Fire rate card meaning, Hellknight red glow, scythe one-shots Imp).
Not hand-played: Mark of the Abyss AoE on the enemies around the centre (code does it, only the centre kill was
checked), dome + explosion in a real long run, wisp lock-on feel, pickup despawn blink in a real run.
MCP test tips (new): when Unity is in the background, play mode stalls at frame 2. In play mode run one command
with `Application.runInBackground = true` and an `EditorApplication.update` callback that calls
`EditorApplication.QueuePlayerLoopUpdate()` (remove itself when `!isPlaying`): the game then runs at full speed.
Game view screenshots (`ScreenCapture`) need a frame after the call. Camera renders for VFX: temp camera
`CopyFrom(Camera.main)` + `UniversalAdditionalCameraData.renderPostProcessing = true` shows the real grade; edit-mode
`ParticleSystem.Simulate(t)` per system gives contact sheets. Writing a script mid-play makes Unity leave play mode
to recompile. Count events across commands with `SessionState` (each command compiles to a new assembly).

## Handoff — session close 2026-12-05

Everything committed except `ProjectSettings/VersionControlSettings.asset` (still [OPEN]: Unity flips it to "Unity
Version Control", project is git only, do not commit) and `.mcp.json` (user's local MCP config, never commit).
Done this session (DecisionLog 2026-12-04 .. 12-05, newest on top there):
- UI font: every uGUI Text = Exocet Heavy (user 2026-12-06, `Font/films.EXH_____.ttf`; was Metamorphous), editor builders use `GameFont.Load()`. Best-fit
  texts must use vertical overflow Truncate or they never shrink.
- Player hurtbox: the ground ring under the player = `PlayerContactSensor` radius (0.8 m).
- Enemy floor warnings: Bloater fuse = red circle at the exact blast radius, fill grows to the border
  (`BlastTelegraph`); Hellknight charge = red lane that fills forward (`LineTelegraph`). Hellknight fire stomp
  REMOVED (user): the dash is its only attack; dash length now locks with the aim.
- Knockback is real now (`Enemy` agent.Move push 0.2 s + stagger, distance = knockback x 0.1 m). Only Unholy
  Pentagram + Cursed Grimoire have weapon knockback (user); Bloater blast + Mark of the Abyss still push.
  New upgrade stats Knockback (Pentagram, Grimoire) + Duration (Grimoire); new artifacts Force (+10% knockback/lvl)
  and Eternity (+5% duration/lvl, offered only with a duration weapon) with icons. Sizes = [PROPOSAL].
- Pause menu (Escape / Start), laid out after the user's sketch; built by Tools/Survivors/Build Pause Menu
  (`PauseMenuBuilder`, art `PauseMenuArtGenerator`): timer, weapon / artifact boxes, unlimited relic grid (bare icons
  on a dark disc, 96 px, clones cells, shrinks to fit), grim cracked stone Continue / Restart / Quit with skulls,
  per-weapon total damage + average DPS table (stone frame) aligned with the buttons, hover tooltips for every item.
  Health bar stays visible (dimmed); rest of the HUD hidden while open. Damage stats: `Enemy.TakeDamage` returns HP
  removed -> `Projectile.Hit` -> `PlayerWeapons.ReportDamage` (new damage code must call `Hit`).
- Wave banner text: user's Inspector tweak (white, shadow 4 px) committed at close.
[OPEN] for the user: blast rule (player centre vs hurtbox ring touching the red circle, asked, not answered); what
coins buy; Fire rate card meaning; Hellknight red glow; scythe 20 one-shots Imp; VersionControlSettings.
Not hand-played: knockback feel, warning circles / lanes in real fights, pause menu with real Escape key + mouse
(tooltips raycast-checked via EventSystem, opened from code), Restart / Quit buttons in the pause menu, elite
Bloater swell (pre-existing bug: elite Bloater shrinks back to normal size when its fuse starts).
MCP test tips (new): Unity in the background often stops drawing frames: `ScreenCapture.CaptureScreenshot` then
`EditorApplication.isPaused = true; Step(); isPaused = false` in the same command writes the file. Enter play paused
(`isPaused = true` before `isPlaying = true`) and `EnemySpawner.StopSpawning()`, or the idle player dies within
seconds. UI raycasts right after `SetActive(true)` miss: test one frame later.
Scene commits: when the scene holds someone else's uncommitted edits, stage only yours object by object (split the
YAML on `--- !u!` blocks, take HEAD blocks for theirs, `git hash-object -w --path` + `git update-index --cacheinfo`,
then plain `git commit` after checking `git diff --cached --name-only`). Reverse-applying a text patch hit the wrong
object once (generic context lines), do not do that.

## Handoff — session close 2026-12-04

Everything committed except `ProjectSettings/VersionControlSettings.asset` (still [OPEN]: flips to "Unity Version
Control", project is git only) and `.mcp.json` (user's local MCP config, never commit).
Done this session (DecisionLog 2026-12-03 .. 12-04), each built by its own Tools/Survivors menu, generators rebuild in
place, materials made once:
- Weapon looks: Blood Chalice rolling blood ball + fading floor smear (Build Blood Orb), Reliquary Crossbow golden
  blessed arrow + short trail (Build Holy Bolt; post grade got a gold hue-vs-sat band 0.085-0.15, user OK), Unholy
  Pentagram purple fog sigil + fog burst per tick, no more tick flash (Build Pentagram Fog), Cursed Grimoire ruined
  evil book with a darting eye + foggy black/purple trail (Build Grimoire), Candle Wisps ghost-face fire particles +
  black aura (Build Candle Wisp; faces inspired by the soul sand block, own art).
- Gold coins: drop per kill on top of XP (Imp 1, Bloater 2, Abbess 2, Hellknight 5, Archfiend 300), appear straight
  on the floor (no fall, user), spin + bob, picked up like XP + by the magnet, counted per run in `PlayerWallet`, HUD
  icon + count right of the HP bar (Build Coins, Set Enemy Coin Values). Coin colours lean lemon on purpose: the grade
  turns true gold orange.
- Builds for the user's friend: `Builds/Friend/` + `Builds/Cathedral.zip` (gitignored). Rebuild with
  `BuildPipeline.BuildPlayer` to `Builds/Friend/Cathedral.exe`, zip without `*DontShip*` folders. Product name is
  still "My project" (window title).
- Report doc "How upgrade stat multipliers work" (claude.ai artifact) explains the stat math; a comment there asks
  whether Fire rate cards should mean true +X% attacks/s (today they cut cooldown by X%).
[OPEN] for the user: what coins buy (shop? carry over between runs? asked, not answered); Fire rate card meaning;
plus the older Hellknight red glow, scythe 20 one-shots Imp, VersionControlSettings.
Not hand-played (MCP / editor renders only): all five weapon looks, coin pickup feel, HUD counter at small screens.
Known gaps: no coin pickup sound; wisp / bolt world particles vanish at once when the projectile hits; Pentagram fog
burst may get cut short at very fast tick rates; Bloater / Abbess / Hellknight coin drops not seen in play (values
set in the assets).
Unused leftovers: `M_BloodOrb`, `M_CrossbowBolt`, `M_BookCover/Pages/Gem`.
MCP test tips (new): edit-mode renders beat play-mode stills for moving VFX (move the prefab step by step,
`TrailRenderer.AddPosition` + `ParticleSystem.Simulate(dt, false, false, false)`). In play mode a level-up, boss reward
or game over freezes time (timeScale 0): pick a card with `Button.onClick.Invoke()`, keep the player alive with
`SetMaxHealthMultiplier(1000)` + `Heal(1e7f)`. Never set `Time.timeScale` from a command that may run in edit mode
(it writes ProjectSettings/TimeManager). Colour checks: render with and without post side by side, the grade shifts
gold to orange and blue to violet. The MCP may leave play mode on its own between commands: check `isPlaying` first.

## Handoff — session close 2026-12-03

Everything committed except `ProjectSettings/VersionControlSettings.asset` (flips to "Unity Version Control";
CLAUDE.md says git only: still [OPEN], ask user) and `.mcp.json` (user's local MCP config, never commit). User audio
re-exports `Boss_slain.wav` + `Hellknight_charge.wav` (edited 12-02 22:43-45) committed at this close.
Done this session (DecisionLog 12-02 night .. 12-03): map 6x area + cathedral walls / windows / portraits + 18
pillars + NavMesh rebake; Archfiend model + heavy walk + stomp/lava + scream; boss scream (`Boss_death.wav`) + stomp
(`Boss_stomp.wav`) sounds; 23 code-drawn pixel-art item icons, framed HUD slots, icons on level-up cards + relic
chest; held relics = shadowed icon row at the bottom middle.
Not hand-played (all MCP-checked only): wall fade radius, big-map runs, Archfiend shake / step feel / lava read,
HUD icon readability, relic row shadows over the floor.
Known gaps: no text for Grimoire bonus % or which weapon Multicast is on (relic row is icons only); no lava sound;
HUD shows no weapon / artifact names (icons + badges only). Still [OPEN]: Hellknight red body glow, scythe 20 one-shots
Imp, VersionControlSettings. Next on the roadmap: debug keys -> MVP done.
MCP test tips: play-mode setup from an `EditorApplication.update` hook installed BEFORE entering play (the player can
die while you wait otherwise); UI screenshots = switch the HUD canvas to Screen Space Camera, `Camera.Render` to an RT,
switch back (and reset `worldCamera` / `planeDistance` 100 afterwards); log with a tag, wait with an until-grep on
Editor.log (use `grep -a`, the log has binary bytes). Unity AI asset generation fails with `NoSubscription`.

## Update 2026-12-03: item icons + slot frames

23 grim 128 px pixel-art icons (8 weapons, 7 relics, 8 artifacts) drawn in code (menu Tools/Survivors/Bake Item
Icons), HUD weapon + artifact rows as framed icon slots under the HP bar, icons on level-up cards and in the relic
chest (menu Tools/Survivors/Build Item Slot UI). MCP-checked in play mode. Not hand-played: readability at small
screen sizes, whether names are missed on the HUD.

## Update 2026-12-03: Archfiend model + boss animations

Archfiend = red horned winged demon with chest hole, pulsing veins, eye fire (menu Tools/Survivors/Build Archfiend,
DecisionLog "Archfiend model + boss animations"). Heavy lurching walk (dust + camera shake per step), Stomp clip +
lava eruption for Ground Slam (stomp first, then circle, then lava), Scream clip for the Nova. MCP-checked in play
mode (state order, timings, step speed swing, console clean). Not hand-played: shake strength, step feel, lava read.
Later: scream + stomp sounds added (user clips); still no lava sound.

## Update 2026-12-02 (night): bigger map + cathedral walls

Floor 147 x 147 m (6x area), walls on all 4 sides with lancet + rose windows and 24 pixel-art religious portraits,
18 extra pillars, NavMesh rebaked (DecisionLog "Bigger map + cathedral walls"). Menu Tools/Survivors/Build Cathedral
Walls (`CathedralWallGenerator`: wall + portrait meshes, glass atlas, scene objects, PlatformSides; materials made
once) and Tools/Survivors/Bake Portraits (`PixelPortraitGenerator`). Rebake NavMesh after a wall rebuild.
MCP-checked in play mode: near-wall fade hole, wave spawned near the west wall stays inside, wall collider blocks the
player, console clean. Not hand-played: fade radius feel (7 m, `CathedralWallFade.radius`), long runs on the big map,
build perf.

## Update 2026-12-02 (after late close): low-poly reaper

Player reaper restyled: low poly, floating, no legs, black + crimson (DecisionLog "Low-poly floating reaper").
Generator `ReaperModelGenerator` (menu Tools/Survivors/Build Reaper) rebuilds prefab, meshes, materials, clips in place.
Toon backup: `Art/Characters/Reaper_ToonBackup` + git tag `reaper-toon-backup`. Checked in play mode (bloom on eyes and
embers, hover bob, console clean). Not hand-played: walk glide feel, swing, hit flash on new parts.
Then: two-handed scythe grip, face kept clear (`ReaperOffHandGrip` IK on ReaperModel root). MCP-checked: idle grip
0 mm off the shaft, mid-swing ~7 cm. Not hand-played while moving.

Then: Imp uses the user's model (`Imp_model/imp.fbx`), skinned + Animator, generated crawl clip (two-bone IK trot)
blended with the model's idle (menu Tools/Survivors/Build Imp). MCP-checked: 243 imps crawling, animation ~0.5-0.9 ms
in editor, hit flash visible, console clean. Not hand-played; no build perf test yet.

Then: XP gems = transparent blue souls (`Survivors/SoulWisp` ghost-flame, menu Tools/Survivors/Build Soul Wisp). Post
profile hue-vs-sat got a blue..violet band (0.45-0.76) so blue survives the grade. MCP-checked in play mode.

Then: Bloater = "Hellfire Friar" model (menu Tools/Survivors/Build Bloater): iron-banded barrel monk, ember cracks,
stitched glowing mouth, waddle / fuse clips, fuse flares the emission. MCP-checked: renders, waddle + fuse poses, Fuse
state entered in play mode, elite variant, console clean. Not hand-played: fuse feel, blast timing vs. the new pose.

Then: Hellknight charge sound (`GameSounds.hellknightCharge`, cut on death mid-charge). MCP-checked.

Then: Caster = "Wax Abbess" model (menu Tools/Survivors/Build Caster): wax nun, candle crown, melted face, Cast clip
on the telegraph (hands rise, flame grows, candles flare). MCP-checked: renders, Cast state entered in play mode, flame
grows + flares, fireball from the hands, elite variant, console clean. Not hand-played: cast feel, read at game zoom.

Then: Hellknight = evil silver knight model (menu Tools/Survivors/Build Hellknight): beaked helm, one glowing eye
with rising spark trail, blood lance; IK-posed Charge clip (both hands on the lance, hunch) held through the dash, eye
flash at charge start. MCP-checked: renders, three charges in a row (Charge state, eye flash x5 then cleared, sparks),
elite variant charges, console clean. Not hand-played. [OPEN] keep / tone down / drop the old red body glow.

**START HERE (session close 2 2026-12-02):** everything committed except `ProjectSettings/VersionControlSettings.asset`
([OPEN], ask user) and `.mcp.json` (user's local MCP config, never commit). User tuning found at close is logged in
DecisionLog "Session close (2)" (scythe 20 now one-shots an Imp: [OPEN]). Open items: Hellknight red body glow [OPEN];
NavMesh rebake for the 6 user pillars; debug keys -> MVP done. Unused leftovers: old Caster eye/body/hand materials,
`M_Hellknight`, `M_ImpEyes`, `M_XpGem`.
Play-mode test tip (MCP): run setup from an `EditorApplication.update` hook on the first play frames, and call
`PlayerHealth.SetMaxHealthMultiplier(10000)` **plus** `Heal(1e7f)`. Without the heal, imps kill the player in ~8 s,
game over sets timeScale 0 and the test records nothing. Log with a tag, wait with an until-grep loop on Editor.log.

## Handoff — status 2026-12-02 (late session close)

**START HERE (late session close 2026-12-02):** everything committed except `ProjectSettings/VersionControlSettings.asset`
(mode "Unity Version Control", git-only per CLAUDE.md, still [OPEN], ask user) and `.mcp.json` (user's local MCP config).
User's Inspector tuning committed at close, logged in DecisionLog "Session close: user balance pass" (Mark of the Abyss 5 s,
Boots +10%, Lucky Devil 0.15, rarity weights 81/15/3/1, waves 15 every 60 s, Scythe 18, Crossbow 9 / 0.4 s, enemy XP up,
Archfiend HP 800, elites from 1:00 every 120 s x10 HP, player speed 5, Soundtrack2.flac as music). Docs + CLAUDE.md
"Locked decisions" still list the older numbers in places: assets win (never revert, memory "User Inspector tuning").

Built this session (all MCP-tested in play mode, details in DecisionLog):
- Relic rebalance: Multicast repeat 50% damage, Enhanced Weaponry +1, Eye of the Abyss -> **Mark of the Abyss** (charge
  timer, next kill explodes, eye above player while charged; `AbyssMark`).
- **Artifacts**: 8 stat artifacts on a 4th level-up card, max 4 held, 5 upgrades (Creation 1), no rarity
  (`ArtifactData`, `ArtifactSettings`, `ArtifactInventory`, GDD 7c).
- **Artifact HUD row** under the weapon slots, same frame style (`ArtifactSlotsHud`). Relic list moved down.

Open items, in order:
1. **NavMesh NOT rebaked for the 6 user pillars** (still).
2. Debug keys -> MVP done (hooks listed below).
3. Offered, not started: square icon slots with "LVL N" for weapons + artifacts (Megabonk look, user's screenshot).
4. Not hand-played: Mark of the Abyss blast in a real run, artifact card feel, Slaying vs elites / boss, Vitality heal.
5. The two "[PROPOSAL]" items in DecisionLog 2026-12-02 "Artifacts" (level 1 + 5 upgrades = level 6; Vitality heals
   the extra HP) are not confirmed by the user.

## Handoff — status 2026-12-02 (earlier session close)

**START HERE (session close 2026-12-02):** everything committed except `ProjectSettings/VersionControlSettings.asset`
(mode "Unity Version Control" vs git-only, still [OPEN], ask user) and `.mcp.json` (user's local MCP config, machine path,
not game content). User's Inspector tuning committed at close: Blood Chalice projectile speed 8, Unholy Pentagram tick 0.5 s
+ size 1.5, Cursed Grimoire speed 10 + books out 5 s; many `GameSounds` volumes (never revert, see memory "User Inspector tuning").

Built this session (2026-12-01 evening -> 12-02), all MCP-tested in play mode, details in DecisionLog:
- Level-up screen: Diablo stone frame + rarity fluid columns (`Survivors/UI/RarityFluid`, `LevelUpUiGenerator`).
- Audio: chalice / crossbow / candle wisps / grimoire spawn sounds (`GameSounds.weaponSounds`, trigger OnFire),
  pentagram tick + grimoire hit sound (trigger OnDamageTick), looping soundtrack with 500 Hz low-pass while a card / reel
  screen is open, synthesized XP pickup tink with rising streak pitch, relic reel tick + reveal (`Tools/Audio/*.py`).
- Pickups: hearts not pickable at full HP; magnet also pulls hearts.
- Elites (timed from 1:30, HP x6, glow) drop relic chests -> slot-machine reel (`RelicChestScreen`) -> relic.
  7 relics, one of each per run: Multicast Madness, Grimoire of Forbidden Knowledge, Unlimited Potential, Enhanced
  Weaponry, Boots of Swiftness, Mark of the Abyss, Lucky Devil. All relics held -> chest = Legendary upgrade pick.
- Archfiend drop reworked: pick a weapon, rarity +1 tier; all Legendary -> every weapon upgraded.
- New weapons: Unholy Pentagram (aura tick) + Cursed Grimoire (orbiting books), `WeaponData.firePattern`.

Open items, in order:
1. **NavMesh NOT rebaked for the 6 user pillars** (still): enemies walk through them. See CLAUDE.md "Pillars".
2. Debug keys (skip to 4:50, spawn boss / elite / chest) -> MVP done. Hooks exist (`DebugSetElapsed`, `BossDirector.DebugSpawnNow`,
   `EliteDirector.SpawnElite`, `LevelUpController.ShowRelicChest`).
3. [OPEN] Grimoire of Forbidden Knowledge counts kills after pickup (proposal) or from run start? Asked, no answer yet.
4. Not hand-played: elites at 1:30 in a real run, Caster / Hellknight elites, chest during boss reward, Boots feel (walk
   anim plays at the same rate -> slight foot slide), late-run feel of stacked pentagram / grimoire upgrades, sound mix.
5. Ideas offered, not started: gothic font for UI (Arial now), dash, knock enemies into the void (ragdoll), weapon
   evolutions, shrines, breakables (ProBuilder course item), gold + meta progression.

MCP test tips (this session): play mode only advances while Unity has focus or `Application.runInBackground = true`
(set it in play). A compile requested during play mode blocks MCP ("COMPILATION_IN_PROGRESS") until play stops: exit play
before editing scripts. Run timed checks as coroutines started on a scene object, results via `PlayerPrefs`. God mode =
coroutine that heals every frame. `ScreenCapture.CaptureScreenshot` captures the Game view incl. overlay UI.

## Earlier handoff — status 2026-12-01

**Relics + elites (2026-12-01, latest):** see DecisionLog "Relics + elite enemies + chest reel". MCP-tested: elite spawn
(Imp HP 120, x1.35, glow + light), kill -> chest drops -> pickup -> reel spins + lands, Grimoire +250 kills = x1.10, cap
x1.25, Multicast on Scythe = 8 casts in 4 s (cd 1 s) vs Crossbow 13 (cd 0.3), HUD list, level-up queued during reel.
Reel claim + weapon pick were done by hand in the Game view. Not tested: timed elite at 1:30 in a normal run, Caster /
Hellknight elites, empty-pool fallback, chest during boss reward, 4 weapons all multicast.

**Level-up screen restyle (2026-12-01, later):** Diablo stone frame + rarity fluid columns (see DecisionLog). MCP-tested:
level 2 offer shows Common = silver, Rare = blue, forced Epic = purple / Legendary = gold, fill-up + selected glow, pick closes
panel + timeScale 1. Not tested: 4-card boss swap layout look, gamepad navigation feel, hand-played.

**START HERE (session close 2026-12-01, evening):** everything committed except `ProjectSettings/VersionControlSettings.asset`
(switched to "Unity Version Control" mode, likely accidental, CLAUDE.md says git only: ask user) and `.mcp.json` (user's local
Blender MCP config, machine path; not game content). User's own editor work committed at close: 6 extra pillars in the scene
(`TestPillar_4 (1)..(6)`), `M_StonePillar` tuning, `PostVolume` tuning, `PlayerData` acceleration 500 / turnSpeed 5000.
Open items, in order:
1. **NavMesh NOT rebaked for the 6 new pillars**: enemies walk through them. Rebake (see CLAUDE.md "Pillars" for the MCP-safe way).
2. Debug keys (skip to 4:50, spawn boss N) -> MVP done. Hooks exist.
3. Nothing hand-played since M4: reaper walk with real input, swing feel, blood slash, HUD bar, sounds mix, boss fight.
4. Weapon slot HUD still the old flat boxes (clashes with the gothic HP frame). Offer a restyle.
5. Other weapons' projectiles are still the old look (only the scythe got the blood treatment).
MCP testing tips: player has no god mode (heal every frame from a probe MonoBehaviour), probes report through `PlayerPrefs`
(their Debug.Log does not reach the MCP console reader), `GameManager.Restart()` sometimes needs a second call, keyboard input
is dropped while Unity is unfocused (force Animator params instead), overlay UI capture = canvas to ScreenSpaceCamera + temp camera.

**Latest (2026-12-01, game sounds):** `GameAudio` on Player.prefab (2 child AudioSources, 2D) + `GameSounds` SO. Hooks: `PlayerHealth.Died`,
`PlayerWeapons.WeaponFired` slot 0, `BossDirector.BossDefeated`, `EnemySpawner.WaveStarted` (spawner + director found in the scene at Start).
Lives on the player prefab so the scene (user's uncommitted pillar edits) stays untouched. MCP-tested by output level (GetOutputData):
slash 0.18, wave 0.30, boss 0.32, game over 0.34 (plays while time scale is 0). Not tested: mix by ear.

**Scythe swing + blood slash (2026-12-01):** `PlayerWeapons.WeaponFired(slot, weapon)` event; slot 0 plays "Swing" on the
additive "Attack" layer of `Reaper.controller` (`PlayerModelAnimator`, `SwingSpeed` = max(1, 0.4 / cooldown)). Slash prefab `ScytheSlash`:
material `M_BloodSlash` (shader `Shaders/BloodSlash.shader`) + `BloodSlashTrail` (droplets per metre from random crescent points,
`CrescentMesh.SamplePoint`). Shared emitter `Prefabs/VFX/BloodTrail.prefab` (`BloodTrailEmitter`, spawned once at load by the projectile
pool prewarm): world-space droplets, gravity, Planes collision at y 0.02 -> splat sub-emitter. Menu Tools/Survivors/Build Blood FX.
`ReaperModelGenerator` now updates the prefab + controller in place (delete + recreate left a stale null controller override in Player.prefab).
MCP-tested: swing starts with the shot and returns to Empty, ~44 droplets in flight, splats on the floor. Not tested: swing at high fire
rate, perf with many upgraded slashes (projectile count up to 12), hand-played look.

**Reaper player (2026-12-01):** `Player.prefab` capsule + FacingMarker replaced by `Model` = nested `Art/Characters/Reaper/ReaperModel.prefab`
(menu Tools/Survivors/Build Reaper, `Scripts/Editor/ReaperModelGenerator.cs` + shared `LowPolyMesh.cs`). Rig: Hips, Hips/Head, Hips/ArmL, Hips/ArmR(/Scythe),
FootL, FootR, ~950 tris, 7 renderers (all in `PlayerHitFlash.renderers`). `Reaper.controller`: blend tree "Locomotion" on `Speed` (0 Idle 2 s, 1 Walk 0.5 s).
`PlayerModelAnimator` sets Speed = |velocity| / PlayerData.moveSpeed (damped 0.08 s), freezes on death. MCP-tested: idle plays, forced Speed 1 ->
0.5 s stride, hips bounce 0.55-0.62, roll +-6 deg, feet +-0.27 m with lift on the forward swing. Not tested: real keyboard walking
(input is dropped while Unity is unfocused), hit-flash look on the model, hand-played feel. Scythe projectile visuals unchanged.

**Blood health bar (2026-12-01):** Gothic HP bar (DecisionLog). `HealthBar` (root 512 x 96 top-left) -> children Blood
(Image + `M_UI_BloodBar`, shader `Shaders/UI_BloodBar.shader`), Frame (sprite `UI/Textures/T_UI_HealthFrame.png`, menu Tools/Survivors/Bake Gothic UI),
Label. Weapon slots moved to y -130. MCP-tested: 100 -> 63 (flash + trail, trail drains), 63 -> 22 (low pulse on), heal +30 -> 52 (trail snaps).
Scene wiring is uncommitted together with the user's 6 new pillars (needs NavMesh rebake). Overlay UI capture trick: canvas to ScreenSpaceCamera
with a temp camera into a transparent RT, composite on CPU. Weapon slots still the old flat style.

**Pillars + fog (2026-12-01):** Gothic compound piers replace the test cubes (meshes `Art/Meshes/GothicPillar_A..C`,
menu Tools/Survivors/Build Gothic Pillars, `M_StonePillar`). Colliders kept as boxes (1.6 x 6 x 1.6, centre y 3), NavMesh rebaked.
Void fog: 3 planes under the platform (y -0.5 / -1.8 / -3.4, `M_VoidFog_Top/Mid/Low`, shader `Shaders/VoidFog.shader`, noise from
Tools/Survivors/Bake Fog Noise). Shared noise in `Scripts/Editor/ProceduralNoise.cs`. Checked by edit-mode camera renders only.
User's own PostVolume tuning is uncommitted in the working tree (see DecisionLog).

**Look pass (2026-12-01):** Kill Knight inspired post stack + grey rugged stone platform (DecisionLog "Visual direction").
Post profile `VFX/PostVolume.asset`: Bloom (old), ACES tonemapping, Color Adjustments (exposure 0.35, contrast 28, filter slight warm),
Shadows/Midtones/Highlights (red shadows, end 0.15), Color Curves (hue-vs-sat keeps reds; orange -> red), Vignette 0.35 black, Film Grain Thin1 0.15.
Split Toning kept in profile but inactive. URP asset grading mode = HDR. Floor = `M_StoneFloor` (textures baked by menu
Tools/Survivors/Bake Stone Floor, `Scripts/Editor/StoneFloorGenerator.cs`), `PlatformSides` mesh into a black void. Flat ambient, cool key light.
Not eyeballed: in-game UI with the grade (uGUI overlay is not in captures), pillars still plain grey. Legendary 5% per level-up card + damagePerMinute 0 confirmed.

**Earlier (2026-12-01, Hellknight session):** M5 step 5 Hellknight done + MCP-tested (see `Enemies.md` 4.5).
`EnemyData.requiresBossKill`, `EnemySpawner.UnlockBossGatedTypes()` / `BossKillMinute`, `Enemy.ContactDamage` now virtual,
`ArchfiendEnemy.summonLate`. Dash length + stomp numbers = [PROPOSAL]. Next = debug keys -> MVP done.
MCP test tip: player has no god mode and dies while idle between commands. Call `EnemySpawner.StopSpawning()` right after
a restart, and run timed checks with a small probe MonoBehaviour that writes to `PlayerPrefs` (Debug.Log from it does not reach the MCP console reader).

**Read first (2026-12-01 close, partly outdated: see Latest above):**
- All work committed except `ProjectSettings/VersionControlSettings.asset` (switched to Unity VC mode, likely accidental; ask user).
- User's Inspector tuning committed (DecisionLog 2026-12-01). Two values conflict with decisions and are [OPEN]:
  Legendary weight 5 on level-up cards, and enemy `damagePerMinute` 0. Ask before "fixing" them.
- Open balance notes: Archfiend II contact damage (was 82 with damage scaling on; with damagePerMinute 0 it is 25 x 1.25),
  Bloater chains still clear most of a dense pack, heart wasted at full HP.
- Next: M5 step 5 Hellknight (gate = `BossDirector.FirstBossKilled`, spawn weights in Spawning_Scaling.md 6, charge + fire stomp in Enemies.md 4.5),
  then debug keys (skip to 4:50, spawn boss N; hooks exist) -> MVP done.
- Not hand-played yet: M4 cards/HUD look, all M5 enemies, boss fight, pickups. Only MCP-tested.

**Done:** M0-M4, M5 steps 1-4 (waves + scaling + run HUD, Brimstone Bloater, Hexfire Caster, The Archfiend + drops).
**Next:** debug keys (skip to 4:50, spawn boss N) -> MVP done. (Hellknight done.)

Extra (2026-12-01, user): magnet + heart pickups (`PickupDropper`, `Pickup`, `PickupSettings`, `XpGemDropper.AttractAll`, `PlayerHealth.Heal`) and 4 weapon slots (`PlayerWeapons.MaxSlots = 4`, 4th HUD slot, 4th card + centred card layout in `LevelUpController`). MCP-tested: 406 kills -> 4 magnets / 8 hearts, magnet pulled 200 gems (level 1 -> 10), heart +30 and cap at 100, 5th weapon refused, full slots -> upgrades only, boss swap shows 3 swaps + decline in 4 cards.

M5 step 4: `BossDirector` (schedule, warning, queue rule, `SpawnRateScale` 0.5, events, `DebugSpawnNow()`), `ArchfiendEnemy`, `EnemySpawner.SpawnSpecial` + `specialTypes`, `BossHealthBar`, `RunHud.ShowBanner`, boss rewards in `LevelUpController.ShowBossReward`. `EnemyData.knockbackResist`, `Enemy.MaxHealth`, `Enemy.TickFlash`. MCP-tested: warning banner, spawn at 5:00 with HP 3000, 50% spawns, bar + "Archfiend II", slam hit 52.5, Nova ring, summon 6 Imps, reward Take/Decline -> 3 Legendary upgrades, slots-full Swap (Crossbow -> Legendary Chalice x2), queue t+30, boss II HP 7090 + upgrade-only reward. Not tested: 2-ring Nova (n>=3), Bloater summon (n=2) in play, hand-played feel.

M5 step 3: `CasterEnemy` (uses new `Enemy.GetDestination()` hook), `EnemyProjectile` + scene `EnemyProjectilePool.Instance.Fire(...)` (reuse for boss Nova). Post-processing on + Bloom volume. MCP-tested: holds 9.5 m, (back-off later removed by user: holds at 4 m and keeps firing), fireball hit 11.6 (8 x 1.45), no shots with pillar in line, 47 casters / 43 fireballs = 4.3 ms avg / 6.4 ms worst. Not eyeballed: bloom in real game view (capture was LDR), hand glow.

M5 step 2: `BloaterEnemy : Enemy` (Enemy now has virtual Awake/Update/Die + OnSpawned). `ExplosionPool.Instance.Play(pos, r)` = pooled VFX (48, never grows; skips visual when all busy). `EnemyData.prewarmCount` (0 = full cap). MCP-tested: fuse hit 26 dmg + no XP, kill-first blast kills 4 Imps not player, 3-Bloater chain, 200-crowd chain worst frame 8.8 ms. Gotcha: MCP warp + overlap in one command reads stale physics (sync once per frame), split into two commands.

M5 step 1 hooks: `GameManager.DebugSetElapsed(s)`, `EnemySpawner.DebugStartWave()` (debug keys still to bind). Add a new enemy = `EnemyData` with `firstAppearMinute` + `spawnWeight` curve, add to `EnemySpawner.enemyTypes`. MCP-tested: wave 1 fires + banner fades, timer/kills update, x3 HP / x2.5 dmg at 10:00, recycle 36 m -> 20 m, 170 alive = 4.2 ms avg / 5.2 ms worst (editor).

M5 starting points (already in code, from M4):
- `PlayerWeapons.ReplaceWeapon(slot, data, rarity, damageMult)` refuses slot 0 (Scythe). Ready for first-boss Legendary drop; needs replace-slot UI.
- `UpgradeSettings.Tier(Rarity.Legendary)` = gold, x2 damage, weight 0 (never on level-up). Legendary "bonus effect" = [OPEN].
- `PlayerWeapons.WeaponsChanged` event -> HUD (`WeaponSlotsHud`) refresh.

M4 MCP-tested only (not hand-played): card mix + rarity split (200 rolls: 63/28/9 %, no Legendary, 0 new cards when full), each of 5 weapons kills with scythe at 0 damage, wisp homing U-turn, Censer cloud, HUD slots, Game Over weapon line. Not eyeballed: card / HUD / Game Over look (uGUI overlay not in `Camera.Render` captures), weapon balance.

Not hand-tested yet (older): gamepad aim, F1/F3 keys, hit flash/blink, Quit button, mouse clicks on level-up cards.

Testing via MCP (see CLAUDE.md "Editor gotchas"): set `Application.runInBackground = true` in play mode, otherwise time freezes while Unity is unfocused. Real keyboard/mouse input is ignored while unfocused; drive tests through code (`SpawnBurst`, `Button.onClick.Invoke()`, `gem.Attract`). Render screenshots with `Camera.Render()` into a RenderTexture (UI overlay not included). Put the exit (`isPlaying = false`) in its own command.

Git repo on `main` (see CLAUDE.md "GIT"). No remote.

## M0 — Setup ✅ (2026-11-30)
- [x] Install `com.unity.ai.navigation` 2.0.17, `com.unity.probuilder` 6.1.4, `com.unity.cinemachine` 6.6.0.
- [x] Folder layout under `Assets/_Project/` (Scripts, Prefabs, ScriptableObjects, Materials, Shaders, Scenes, Art, Audio, VFX, UI).
- [x] Main scene `Assets/_Project/Scenes/Cathedral.unity` (only scene in build). Layers: Player 8, Enemy 9, Projectile 10, Pickup 11, Environment 12.

## M1 — Move + camera ✅ (2026-11-30)
- [x] Player capsule (`Prefabs/Player/Player.prefab`), camera-relative WASD/stick movement (`PlayerMovement` + `PlayerData` SO).
- [x] Isometric Cinemachine follow camera + wheel / d-pad zoom (`IsoCameraRig`, new `Player/Zoom` action).
- [x] Perspective vs ortho tested. [DECIDED] Orthographic default. F2 swaps in play (debug).
- Test floor + 6 pillars in `Cathedral.unity` (M2 reuses them).

## M2 — Enemies chase + contact damage ✅ (2026-11-30)
- [x] Flat test floor with 6 pillars, baked NavMesh (`NavMeshSurface` on Environment, data in `Scenes/Cathedral/`).
- [x] Imp chases via NavMeshAgent (staggered re-path 0.25 s, low-quality avoidance). Pooled per type (`EnemySpawner`, `ObjectPool<Enemy>`). Trickle 0.5/s on 18-22 m ring, cap 250.
- [x] Player HP 100, contact damage (overlap sensor, enemy colliders = triggers), 0.5 s i-frames + red flash/blink, HP bar.
- [x] Death -> Game Over panel (time survived) -> Restart / Quit.
- [x] Perf: 250 Imps crowding a still player = ~3.3 ms frame, ~3.5 ms main-thread CPU (in editor). Worst spike 21 ms. Debug overlay F1, +50 Imps F3.
- [x] Perf pass (post-M3): moving-player crowd test done via MCP. GC stutter from IMGUI overlay fixed, kinematic RBs on Imp/XpGem, Enemy/Pickup layers off in collision matrix, 240 FPS cap. See DecisionLog.

## M3 — Scythe + XP + level up ✅ (2026-11-30)
- [x] Mouse aim (`PlayerAim`: camera ray -> ground plane). Player faces cursor. Gamepad right stick aims too.
- [x] Scythe projectile (pooled), auto-fires toward cursor. `WeaponData` SO + `WeaponInstance` runtime stats. Procedural crescent mesh. Swept-capsule hits, pierce, knockback, walls stop slashes.
- [x] Enemy HP, white hit flash, death, XP gem drop (`XpGemDropper`, pooled), magnet pickup (radius 2 m).
- [x] XP bar + level label, level up -> pause -> 3 cards (Common upgrades for held weapons, `UpgradeSettings` SO) -> resume. Multi-level-ups queue.
- [x] Game Over shows kills + level.

## M4 — Weapon pool + rarity + 3 slots ✅ (2026-11-30)
- [x] 5 extra `WeaponData` SOs + prefabs: Crossbow, Stained-Glass Shards, Censer Bomb (`LobProjectile`), Candle Wisps (`HomingProjectile`), Blood Chalice. Pool in `UpgradeSettings.weaponPool`.
- [x] Rarity roll (Common/Rare/Epic 60/28/10) + damage multiplier, rarity-tinted cards. Free slot = 2 new + 1 upgrade. Slots full -> upgrades only. No duplicates. Scythe slot locked (`ReplaceWeapon` refuses slot 0).
- [x] HUD weapon slots (`WeaponSlotsHud`, under HP bar, rarity frame, "+N" upgrades). Game Over lists held weapons.

## M5 — Waves, full demon roster, boss (MVP done)
- [x] Wave spawner, spawn ring, `DifficultySettings` SO. "Wave N" banner. (2026-11-30)
- [x] Damage/HP/spawn-rate scaling. Alive cap + far-enemy recycle. (2026-11-30)
- [x] HUD timer + kill count (`RunHud`). (2026-11-30)
- [x] Brimstone Bloater (fuse + explosion, chain reactions). (2026-11-30)
- [x] Hexfire Caster (keeps distance, fireballs, enemy projectile pool). (2026-11-30)
- [x] The Archfiend boss every 5 min: warning, HP bar, nova/slam/summon, per-appearance scaling, queue rule. (2026-11-30)
- [x] Boss drops: 1st = Legendary weapon + replace-slot UI (or decline -> Legendary upgrade). Later = pick 1 of 3 big upgrades. (2026-11-30)
- [x] Hellknight unlock after first boss kill (charge + fire stomp). Archfiend n>=4 summons Hellknights. (2026-12-01)
- Debug keys (incl. skip to 4:50, spawn boss N). Hooks exist, keys not bound.

## M6 — Cathedral + lighting
- [x] Look pass (2026-12-01): grey rugged stone platform (procedural baked textures), void edges, Kill Knight inspired post stack + vignette.
- [x] Gothic compound piers (procedural, 3 variants) + drifting void fog around the platform (custom shader). (2026-12-01)
- [x] Player reaper toon shading, Wuthering Waves inspired (`Survivors/ToonCharacter`, outline pass, smooth normals). (2026-12-02)
- ProBuilder cathedral: nave, aisles, pillars, pews, altar.
- Materials, moonlight + candles, baked GI, re-bake NavMesh.
- Particles: candle flames, dust motes.

## M7 — Polish + course extras
- Shader Graph hit flash + dissolve. Low-HP vignette.
- Animations (models). [STRETCH] ragdolls, boss, audio, best time, GPU-instanced gems.
