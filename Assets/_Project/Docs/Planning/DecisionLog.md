# Decision Log

Newest on top. Format: date — decision — source.

## 2026-12-06 — Wax Abbess: updated model (from user)

- [DECIDED] Simpler Wax Abbess body: plain habit, and the black scapular now runs from the chest (y 1.3) to the
  hem. Rebuilt via Tools/Survivors/Build Caster (body mesh in place).

## 2026-12-06 — Coin pickup sound (from user)

- [DECIDED] Coin pickup plays the XP pickup sound. `GameAudio` listens to `PlayerWallet.CoinsChanged` and uses the
  same path as XP gems (same 6 voices, shared pitch streak, shared `xpMinInterval` rate limit), so a kill that drops
  a soul + coins picked up together still gives one chime.

## 2026-12-06 — Session close (evening, from user)

- User: save all uncommitted progress. Committed the user's own tuning: waves harder (`waveSizeBase` 19,
  `waveIntervalStart` 30, `healthPerMinute` 0.7, `maxAliveEnemies` 2000), Archfiend 1800 HP / speed 3 / contact 35,
  Candle Wisps 3 projectiles, Shards damage 15 (weapon not obtainable anyway), soundtrack = `Soundtrack3.flac`,
  boss-slain + boss-death sounds cleared (clip none, volume 0: [OPEN] on purpose?), heart pickup volume 0.4, one
  weapon sound 0.1, re-exported `Hellknight_charge.wav` + `Reliaquary_soundeffect.wav`, editor define symbols.
  The Docs folder had been dragged into `Audio/Docs` by accident (pure move, same GUIDs): moved back.

## 2026-12-06 — Start menu: added, then scrapped (from user)

- A "Pick your character" start menu with a Reaper card was built, then the user scrapped it: [DECIDED] play mode
  starts the run straight away, no start menu. Kept: the Reaper head icon (`Art/UI/Icons/Characters/Icon_Reaper.png`,
  hooded head close-up, black void, thin burning red eye slits; `ItemIconGenerator.BakeCharacters`) for later use.

## 2026-12-06 — HP bar skull + matching slots, boss bar in pause (from user)

- [DECIDED] HP bar left end = a skull with red magma eyes (was a flower medallion with a gem). Weapon + artifact
  slots in the same style as the HP bar. Built: `GothicUiGenerator` (one lit SDF renderer for the bar + slot frames),
  `Survivors/UI/MagmaEyes` overlay (`HealthBar/SkullEyes`).
- [DECIDED] Pause menu: no extra boss bar. The gameplay boss bar stays in place, dimmed under the veil like the rest.

## 2026-12-06 — Weapons removed from the pool (from user)

- [DECIDED] Censer Bomb and Stained-Glass Shards can no longer be obtained (removed from `UpgradeSettings.weaponPool`).
  Assets, prefabs, icons + code stay in the project. Pool now: Crossbow, Candle Wisps, Blood Chalice, Unholy
  Pentagram, Cursed Grimoire (+ Scythe at start).

## 2026-12-06 — Level-up always 4 cards (from user)

- [DECIDED] Every level-up shows 4 cards, also when all artifacts are maxed. No artifact to offer -> a 4th weapon
  card; still short -> other artifacts, then an upgrade stat already on a card (last resort).

## 2026-12-06 — New relics: Vitality's Embrace + Gilded Fortune (from user)

- [DECIDED] Vitality's Embrace: regenerates 0.5 HP per second. Gilded Fortune: +25% gold gain. Both with icons.
- [PROPOSAL] Both Rare. Regen healed in 0.5 s ticks; gold uses a fractional carry (4 Imp coins -> 5). HUD relic row
  clones extra cells at load (9 relics, 8 scene cells).
- [DECIDED] Mark of the Abyss description: "5% chance for enemies to explode on hit".

## 2026-12-06 — Sounds: relic reward, Hellknight build-up (from user)

- [DECIDED] `Reliaquary_soundeffect.wav` plays when the relic reel lands (`GameSounds.relicReward`, with the reveal).
- [DECIDED] Hellknight charge sound must play during the build-up, not the dash: the clip starts
  `GameSounds.hellknightChargeStartTime` (0.8 s) in, skipping its quiet lead-in.

## 2026-12-06 — Pickup + boss lava sounds (from user)

- [DECIDED] User-made sounds: `Magnet_pickup.wav` plays when the player picks up a magnet, `Healing_sound.wav` when
  the player picks up a heart, `Boss_lava_explosioon.wav` the moment the Archfiend's Ground Slam lava starts to
  appear (the stomp keeps its own sound). Volumes in `GameSounds` (magnet 0.8, heart 0.8, lava 0.9).

## 2026-12-06 — Boss HP bar = magma (from user)

- [DECIDED] Boss bar looks cooler: **hellish magma outline**, the bar itself is **magma that looks like fluid**,
  **not too bright or intrusive**.
- [PROPOSAL] One procedural Image (`Survivors/UI/BossMagmaBar`, 2 px art pixels): outline = molten rock under
  drifting black crust plates, dark 1 px rims, small thorns, pointed ends, faint heat haze; fill = long magma
  currents sliding toward the front, lit top line, glowing wavy front, rising bubbles; damage trail = cooling crust
  that drains after 0.5 s; short brighten on hit. Dim lava ramp (deep reds, orange only on hot currents). Keeps
  flowing in the pause menu (unscaled time). Bar 780 x 68 px (visible box ~756 x 44), wave banner moved to y -178
  so the taller bar does not cover it. Builder: menu Tools/Survivors/Build Boss Bar.

## 2026-12-06 — Relic chest = hell slot machine (from user)

- [DECIDED] Relic chest screen is a gambling machine straight out of hell: red, bloody, glowy, spiky, bottom
  almost covered in magma, animated + emissive. Player **clicks the machine** to start the spin. Reel runs
  **right -> left**, fast, **icons only** (no relic text inside the machine). After landing, the relic's name +
  what it does show **outside** the machine (under it). Red glow reaches the screen bottom, not too bright (user).
- [PROPOSAL] Look: pixel-art demon-maw cabinet (3x scale): horned skull crest crying blood, glowing rune band +
  vein cracks, bone teeth round the reel window, two big centre fangs = the pointer, lever with a blood-orb knob
  (pulled on click), plinth sunk in procedural pixel lava with half-sunk skulls, magma pool, embers, heartbeat
  glow. Click during the spin skips; click after landing (machine or anywhere) claims. Landing = flash, shake,
  rarity-coloured glow, icon punch. Header "Reliquary opened!" hidden (clashed with the HUD timer).
- Tech: `RelicMachineArtGenerator` + `RelicMachineBuilder` (menu Tools/Survivors/Build Relic Machine), shaders
  `Survivors/UI/HellMachine`, `MagmaPool`, `HellAura`, `ReelWindow` (+ `HellLava.cginc`). Old fluid column gone.

## 2026-12-06 — Session close (from user)

- User: save all uncommitted progress. Committed the user's PickupSettings Inspector tuning (magnet 0.3%, heart
  0.4%, heal 35, maxPerKind 999999999 = [OPEN], acts as 64). `VersionControlSettings.asset` + `.mcp.json` left out
  (see Roadmap handoff). Handoff written: Roadmap "Handoff — session close 2026-12-06".

## 2026-12-06 — Mark of the Abyss: chance per hit (from user)

- [DECIDED] Mark of the Abyss is a chance, not a timer: **5% per weapon hit**, the hit enemy explodes with the
  **same explosion as the Brimstone Bloater** (look + sound). `RelicData.markChance` 0.05 replaces `markInterval`;
  description "5% per hit: foe explodes."; charge eye above the player removed.
- [PROPOSAL] Kept radius 4 m, 60% of the enemy's max HP (min 40) x global damage, knockback 6; the hit enemy is in
  the blast too. Bosses + elites use only the min 40 (60% of a boss would wipe everything). Every weapon hit rolls
  (`Projectile.Hit` -> `PlayerWeapons.EnemyHit`), pentagram ticks and books included; blast damage does not roll,
  so no chain reactions.
- Tested: 4 blasts in 84 hits (~5%), Bloater blast visual at the enemy, no errors.

## 2026-12-06 — Level-up cards say WEAPON (from user)

- [DECIDED] Weapon cards name their category like artifact cards do: "WEAPON · NEW · COMMON" (new weapon),
  "WEAPON · RARE" (stat upgrade), "WEAPON · COMMON → RARE" (boss rarity-up), "WEAPON · ALL · LEGENDARY"
  (boss upgrade), "WEAPON · MULTICAST" (Multicast relic pick; was the relic name). Separators single-spaced, artifact
  tags too ("ARTIFACT · NEW").
- Tag line is one line only: band 20 px (too short for two lines at 9 px), best fit 9-17, so long tags shrink
  (~10-12 px) instead of wrapping. Scene + `ItemSlotsUiBuilder`.

## 2026-12-06 — Level-up header text (from user)

- [DECIDED] Level-up screen header says "Upgrade your arsenal" (was "Level N. Pick one."). Boss reward and
  Multicast headers unchanged.

## 2026-12-06 — UI font: Exocet (from user)

- [DECIDED] Every text in the game uses Exocet, Diablo's font (replaces Metamorphous). User supplied the files in
  `Assets/_Project/Font` (Heavy + Light; Heavy used, as in Diablo's UI).
- [OPEN] Licence: Exocet is a commercial font (Jonathan Barnbrook / Emigre). The files came from wfonts.com, a free
  font site. Fine for a private uni build; check the licence before shipping or sharing a build publicly.
- Fit: Exocet is all caps and wider. Every screen checked in play (HUD, boss bar, level-up cards, relic reel +
  reveal, pause menu + tooltip + damage table, game over). Only the relic reel needed a fix: item names climbed
  under the icons, so the name box is now the strip under the icon (best fit 9-18, `ItemSlotsUiBuilder` too).

## 2026-12-06 — Bloater blast dome: orange/red (from user)

- [DECIDED] The pressure dome is orange/red instead of white. `M_BlastDome` tint (1, 0.5, 0.2); over its life
  pale orange -> orange -> blood red as it thins out. Shape, size and timing unchanged.

## 2026-12-06 — Bloater blast: pressure dome (from user)

- [DECIDED] Keep the explosion as is, add a white/grey wave from the force of the blast, a bit more intense.
- [DECIDED] It is a **dome**, not a ring along the floor: a dome-shaped pulse that expands outward as the Bloater
  explodes. (First try = two flat floor rings; user: scrap that.)
- [PROPOSAL] See-through half sphere (`BlastDome` mesh, shader `Survivors/ShockDome`): bright outline where the
  surface turns away from the camera, faint haze on the face, thin band at the floor, faint ripples. Swells from
  the Bloater to the blast radius (3 m) in 0.36 s, ease-out (most distance in the first third), white -> grey,
  fades out. Alpha blended, hidden by the floor + pillars. Dome edge = blast radius, so it also shows the hit area.

## 2026-12-06 — Brimstone Bloater: real explosion (from user)

- [DECIDED] Bloater blast is a real explosion instead of the yellow dome: smoke, fragments shooting out, a short
  burst of upward fire, a small burn mark left on the floor for a moment. Pretty, but easy on the eyes: many
  Bloaters can blow at once.
- [PROPOSAL] Look: soft flash (0.14 s), 7 billowing fire puffs (baked 4x4 flipbook: hot core -> orange -> dark
  red, breaks up), upward fire jet (~0.4 s), 8 dark smoke puffs rising (~1.5 s), 9 tumbling hot iron shards that
  cool and bounce on the floor, 10 sparks, scorch mark + glowing embers on the floor (~2.6 s). Point light capped
  at 4 at once over all blasts. Fire tint kept below white (bloom threshold is 0.3).
- Bloater only: Archfiend slam, fireball impacts and the Abyss Mark relic keep the old shell (same pool,
  `ExplosionPool.Play`). Bloater uses `ExplosionPool.PlayBloater`: 40 made at load, round-robin, so a mass
  chain reaction restarts the oldest blast instead of skipping the new one.
- Tested: real Bloater kill plays it on the floor; 30 at once read as separate fireballs (1340 particles).

## 2026-12-06 — Boss bar: name + stays in the pause menu (from user)

- [DECIDED] Boss health bar no longer vanishes in the pause menu.
- [DECIDED] Boss name above the bar with the appearance number: "Archfiend I", "Archfiend II", ... (first boss
  was "The Archfiend").
- [PROPOSAL] In pause the bar draws over the 90% veil (else it would be all but hidden) and slides 52 px down,
  between the menu timer and Continue. Name text 24 -> 30 px (box 40 px, overflow on, so it can never vanish like
  the HUD timer did); bar box 60 -> 68 px.

## 2026-12-06 — Candle Wisps: blue fire + lock-on homing (from user)

- [DECIDED] Wisp fire is blue instead of red; everything else of the look stays. Done as an azure palette in
  `CandleWispGenerator` (flipbook core icy white -> azure -> deep blue, navy hollows + outline, cool particle
  tints, dark-azure trail head on `M_WispTrail`). Azure because the grade's split toning turns pure blue violet.
- [DECIDED] Wisps lock onto an enemy as soon as one is in range and fly straight at it. Cause of the misses: turn
  limit 300 deg/s at 14 m/s = 2.7 m turning circle, plus re-picking the nearest target every 0.15 s, so a wisp
  circled close enemies until its 14 m range ran out. `HomingProjectile.lockOn` (default on): direction = straight
  at the target each frame, target kept until it dies or is hit, search every frame while none. 0.2 s straight
  launch (`homingDelay`) kept so volleys still fan out.

## 2026-12-05 — Fix: run timer missing from the HUD (from user)

- Cause: `HUD/RunHud/Timer` box was 50 px tall, Metamorphous at size 40 needs 50.14 px per line, vertical
  overflow Truncate drops a line that does not fit, so the text drew nothing (since the font switch, 12-04).
  Pause menu timer box is 100 px, so it still showed.
- Fix: box 64 px, vertical overflow Overflow. Scan of all scene texts: no other one clipped this way.

## 2026-12-05 — Fix: elites dropped no relic chests (from user)

- Cause: PickupSettings `maxPerKind` 999999999 (user Inspector value). `PickupDropper.Awake` built the magnet pool
  with that size first; the huge pool alloc threw, so the heart + chest pools were never built and
  `DropChest` silently did nothing (magnets + hearts were gone too).
- Fix: pool size capped at `PickupDropper.MaxPoolSize` 64 (warning in the console when capped), chest pool built
  first. User value kept. Tested in play: elite kill drops a chest, pickup opens the relic reel.
- [OPEN] still: is `maxPerKind` 999999999 meant as "no limit"? Now it acts as 64 per kind.

## 2026-12-05 — Magnets + hearts despawn (from user)

- [DECIDED] Magnets and hearts vanish after a minute if not picked up. Adjustable in PickupSettings:
  `magnetLifetime`, `heartLifetime` (s, default 60, 0 = never).
- [PROPOSAL] Pickup blinks for the last `despawnBlinkTime` (3 s) as a warning. Clock = game time (stops in
  pause / level-up), frozen while the pickup flies to the player (magnet pull, pickup radius). Hearts waiting at
  full health still count down. Relic chests never despawn.
- [OPEN] PickupSettings `maxPerKind` is 999999999 in the Inspector (user, unsaved until this change saved the
  asset). The pool prewarms that many per kind at load, so play mode would freeze. Ask user: meant "no limit"?

## 2026-12-05 — Start camera one zoom tick further out (from user)

- [DECIDED] Start view was a bit too near: game starts one wheel tick more zoomed out. `IsoCameraRig.zoom`
  9 -> 10 (visible half-height, m). Range 6-14 and step 1 unchanged.

## 2026-12-05 — Bigger enemies (from user)

- [DECIDED] Enemies were too small: every enemy as big as the player, except the Imp (stays). Archfiend x1.5 of
  its old size.
- [PROPOSAL] "As big" = same on-screen silhouette as the reaper (body, no scythe / lance / wings), judged in the
  iso camera: Bloater x1.3, Wax Abbess (Caster) x1.2, Hellknight x1.15. Old bind-pose sizes: Bloater 1.5 m tall
  and wide, Abbess 2.07 m but thin, Hellknight 2.1 m but thin, reaper 2.08 m and bulky.
- Done as prefab root scale, so colliders (hit + contact) and NavMeshAgent radius grow with the look. Model
  generators reset only `Model` scale, so the root scale survives a rebuild. Elite scale multiplies on top.
- Archfiend: Ground Slam marker + lava eruption keep their world size (= `slamRadius`); code cancels the root
  scale. Gameplay radii (blast, slam, nova) unchanged.

## 2026-12-05 — Pause menu, round 4: hover tooltips (from user)

- [DECIDED] Relic icons a tiny bit smaller than the boxes (96 px in 104 px cells).
- [DECIDED] Hovering a weapon, artifact or relic shows a small description of what it does.
- [PROPOSAL] Pause menu only (in play the mouse aims, so HUD hovers would fire all the time). Covers the weapon +
  artifact slots, relic icons and the damage-table weapon icons. Tooltip = dark card with a grey edge beside the box
  (right of it on the left side, left of it for the table): name in rarity colour (artifacts: artifact colour), a
  short grey line (weapon rarity / artifact "Lv 2 / 6" or "MAX"; none for relics), then the description
  (WeaponData / RelicData `description`; artifacts: "Knockback +20%" total bonus). Empty slots show nothing.
- Cursed Grimoire description "for 3 s" was stale (books stay 5 s, user-tuned, and Duration grows it): now
  "Two books circle you. Hit all they touch."

## 2026-12-05 — Pause menu, round 3: relic grid (from user)

- [DECIDED] Relics in the pause menu: no boxes, only the icons, each on a slight dark disc like the in-game relic
  row. Same 4-column grid. No limit on how many it shows: it grows with the relics held.
- [PROPOSAL] Cells exist only for owned relics (no empty slots). 12 cells are pre-made; more are cloned from the
  first when the menu opens (game frozen, so no hitch). When the rows would pass 40 px above the screen bottom the
  grid scales down to fit (30 relics = 8 rows at 0.49x, MCP-checked).
- [DECIDED] (user, follow-up) Relic icons as big as the weapon / artifact boxes (104 px, was 84) and in the same
  columns as those boxes. Shadow disc 1.2x the icon.

## 2026-12-05 — Pause menu, round 2 (from user)

- [DECIDED] Weapon and artifact boxes the same size: every item box in the menu is now 104 px (weapons, artifacts,
  relic grid, damage-table icons). Health bar no longer hidden: it stays, dimmed under the veil. Damage table aligned
  with the buttons (top of Continue to bottom of Quit).
- [DECIDED] Continue / Restart / Quit and the damage table look grim + cracked, grey, with skulls. Built as pixel
  art in code (`PauseMenuArtGenerator`, shown 2x, point filter): chipped grey stone slab with deep forked cracks and a
  carved groove, skull + crossed bones at both button ends (ember eyes); damage-row plate with a skull on the right;
  table = cracked stone frame with skulls in the corners and skull + bones at top / bottom centre.
  [PROPOSAL] Buttons tint grey 0.72 -> white on hover.

## 2026-12-05 — Pause menu (from user, sketch)

- [DECIDED] Escape opens a pause menu laid out per the user's sketch: timer top centre; weapons, artifacts, relics
  (left); Continue / Restart / Quit (centre); per weapon icon + total damage + average DPS (right). Sketch text was
  only a guide: no headings or placeholder labels.
- [PROPOSAL] Escape (or gamepad Start) toggles it; timeScale 0 while open; blocked during level-up / relic chest /
  boss reward / game over. Gameplay HUD (HP, coins, slot rows, relic row, XP bar, timer row, boss bar) hidden while
  open and restored as it was. Music low-pass like the level-up screen. Relic grid holds 12 (pool has 7).
- [PROPOSAL] Weapon stats: `Enemy.TakeDamage` returns the HP removed (overkill not counted); projectiles report it
  to `PlayerWeapons.ReportDamage` -> `WeaponInstance.TotalDamage`. Average DPS = total / (Time.time since pickup),
  so paused / reward-screen time does not count; at least 1 s.

## 2026-12-05 — Knockback only on Pentagram + Grimoire (from user)

- [DECIDED] Only the Unholy Pentagram and Cursed Grimoire start with knockback. Every other weapon: knockback 0 and no
  Knockback upgrade. Old values set to 0: Scythe 3, Crossbow 2, Shards 1, Wisps 0.5, Censer 4, Chalice 2.
  Artifact of Force multiplies knockback, so it only affects those two weapons. Non-weapon pushes stay (Bloater blast
  6, Mark of the Abyss 6).

## 2026-12-05 — Knockback + Duration: weapon stats and artifacts (from user)

- [DECIDED] Unholy Pentagram and Cursed Grimoire push enemies slightly back on hit. Knockback is an upgradable stat on
  both; Duration is an upgradable stat on the Cursed Grimoire. Both are also artifacts, each with its own icon.
- [PROPOSAL] Knockback now really moves enemies: the old code added the push to the NavMeshAgent velocity and the agent
  steered it away within a few frames (no visible push on any weapon). New: `Enemy` slides back with `agent.Move` over
  0.2 s, slowing to 0 (distance = knockback x 0.1 m), and stops walking for that time. Applies to every knockback
  source (all weapons, Bloater blast, Mark of the Abyss); values kept, e.g. scythe 3 = 0.3 m, Bloater blast 6 = 0.6 m.
  Pentagram knockback 0.5 -> 3 (0.3 m per tick), Grimoire stays 3 (0.3 m, outward).
- [PROPOSAL] Upgrade sizes: Knockback +15/25/40/60%, Duration +10/15/25/40% (Common..Legendary).
- [PROPOSAL] Artifact of Force: +10% knockback per level (stat "Knockback"). Artifact of Eternity: +5% duration per
  level (stat "Duration"), offered new only while a held weapon has a duration (else a dead pick). Both 5 upgrades.
  Larger than the +3% of the others because +3% knockback / duration is not noticeable.
- Icons: Force = spiked iron gauntlet fist with red shockwave arcs; Eternity = black ouroboros serpent (crimson
  belly, iron spikes, fangs) around an undying soul flame.

## 2026-12-05 — Hellknight: dash only, no fire stomp (from user)

- [DECIDED] The Hellknight's only attack is the charge dash shown by the expanding red line. The fire stomp at the
  end of the dash (explosion + 15 damage in 2 m, a Claude [PROPOSAL] from M5) is removed, and the stomp circle at the
  end of the warning line with it. After the dash it stands still 0.5 s, then chases again (cooldown 3 s).

## 2026-12-05 — Hellknight charge warning line (from user)

- [DECIDED] Same idea as the Bloater circle, but an expanding line: the Hellknight's charge shows a red line on the
  floor where the dash will hit.
- [PROPOSAL] Lane = capsule from the knight to the dash end, half-width 1.3 m (the dash hits within 1.1 m of the
  player's centre, but body contact during the dash also deals dash damage: hurtbox 0.8 + knight 0.5). Red fill runs
  along it over the wind-up. The 2 m stomp circle at the end has its own border, fills during the dash. Lane behind
  the dashing knight clears.
- [PROPOSAL] To keep the line honest the dash length now locks with the aim (as its tooltip already said) and is cut
  where the NavMesh ends. Shader `Survivors/LineTelegraph` (`M_LineTelegraph`), component `LineTelegraph`.

## 2026-12-05 — Bloater fuse warning circle (from user)

- [DECIDED] When a Bloater lights its fuse next to the player, a red circle on the floor shows where the blast hurts.
  It expands with time.
- [PROPOSAL] Built as: faint red disc + bright border at the exact `blastRadius` (3 m) from the first frame, plus a
  red fill that grows from the centre to the border over the fuse (0.8 s): the blast lands when they meet. Border
  pulses faster near the end. Damage rule unchanged: player hurt when the player's centre (not the hurtbox ring)
  is inside the circle. Only the fuse shows it; chain blasts (0.12 s) and kill blasts are instant, no warning.
- Shader `Survivors/BlastTelegraph` (`M_BlastTelegraph`), component `BlastTelegraph` (reusable for other enemy
  blasts), one per Bloater, made at load, kept out of the enemy's glow / hit-flash renderers.

## 2026-12-05 — Ground ring shows the hurtbox (from user)

- [DECIDED] The transparent ring under the player shows the player's real hurtbox, so the player can see when a hit
  lands. Rim radius = `PlayerContactSensor` radius (0.8 m; old ring was 1.1 m, 0.3 m too big).
- Why a circle is exact: the hurtbox is a sphere (r 0.8) at 1 m height, and every enemy capsule (Imp, Bloater,
  Abbess, Hellknight, Archfiend) reaches 1 m, so the sphere's widest slice decides contact. Contact = an enemy's
  collider edge crosses the rim (enemy collider radius: Imp / Abbess 0.35, Bloater / Hellknight 0.5, Archfiend 1).
- [PROPOSAL] Rim alpha 0.22 -> 0.4, disc 0.05 -> 0.07 so the edge reads in a crowd. Arrow unchanged.

## 2026-12-04 — Gothic UI font: Metamorphous (from user)

- [DECIDED] Every piece of UI text uses one gothic, evil font inspired by Diablo: **Metamorphous** (user pick from
  5 previewed OFL fonts). Level-up menu (weapon, upgrade, artifact cards) included.
- Diablo's own font (Exocet) is commercial, so a free SIL OFL font replaces it. Licence file ships next to the font.
- [PROPOSAL] Best-fit texts (card titles, descriptions, headers, relic screen) now truncate instead of overflow, so
  best-fit can shrink them: Metamorphous is taller than the old font and two-line titles ran into the description.
  Card titles use line spacing 0.85. Bold/italic styles stay (Unity fakes them: the font has one weight).

## 2026-12-04 — Coins appear on the floor (from user)

- [DECIDED] Coins spawn directly on the floor where the enemy died. No hop or fall from the body.

## 2026-12-04 — Gold coins (from user)

- [DECIDED] Every kill drops gold coins on top of the XP: Imp 1, Bloater 2, Wax Abbess (Caster) 2, Hellknight 5,
  Archfiend 300. Coins are gold, shiny with dark shading, spin around themselves, about the size of an XP soul.
- [DECIDED] HUD element right of the HP bar: pixel-art coin icon + the number of coins held.
- [PROPOSAL] Coins are picked up like XP (pickup radius, fly to the player) and the magnet pickup pulls them too.
  Count is per run (resets on restart; nothing spends coins yet). Big drops are split over at most 30 coin objects
  (boss 300 = 30 coins worth 10); past 150 coins on the floor new coins merge into one big coin. No pickup sound yet.
- Gold under the post grade: a true gold source colour renders orange-copper (hue shift + red split toning), so the
  coin's source colours lean lemon and land as gold on screen (side-by-side test of three palettes).

## 2026-12-03 — Candle Wisps look: ghost-face fire (from user)

- [DECIDED] Wisps look like fire shaped like ghost faces, made as particles, inspired by the soul sand block
  (Minecraft) — inspiration only, own pixel art. Black aura trail left behind.
- [PROPOSAL] Built as: 2x2 flipbook of 32 px ghost faces made of flame (scream, wail, angry grin, hollow stare;
  flame tongues on top, wavy ghost tail, dark soul-brown hollows + outline, banded amber core). One big face rides the
  wisp (local particles, faces cross-fade), small face flames shed behind and rise (world particles), black fog trail
  (FogTrail shader tuned dark brown -> black). The post grade pushes the orange toward red. Stats unchanged.

## 2026-12-03 — Cursed Grimoire look: ruined evil book with an eye (from user)

- [DECIDED] Books get a proper model: way more detailed + shaded, old, ruined, cracked, evil + menacing, an **eye in
  the middle** of the book. Orbit trail **black and purple, foggy**.
- [PROPOSAL] Built as: faceted book (warped bumpy leather covers with chipped corners, ragged page block, ridged
  round spine, spiked iron corner guards with rivets, iron clasp + spike, torn pages, fleshy eyelid mound), 64 px
  painted cover (tooled border, grime, veins + cracks spreading from the eye, cracks glow faint violet), eyeball shader
  (bloodshot yellow sclera, glowing red iris, slit pupil that dilates) that darts its gaze around. Trail = world-space
  fog shader, violet at the book, black behind, wisps; plus black-purple smoke puffs. Stats + hit radius unchanged.

## 2026-12-03 — Unholy Pentagram look: purple fog (from user)

- [DECIDED] Old crimson sigil was too much on the eyes and hid the map. Pentagram is now made of **purple
  transparent fog**, evil + unholy. **Every damage tick shoots fog from the centre out to the rim.**
- [PROPOSAL] Built as: `Survivors/Pentagram` rewritten (rings, rune marks, star = wispy violet fog strokes, faint
  dark shadow fog inside, premultiplied, low glow); tick no longer flashes (no shockwave, no light doubling), only a
  small swell; steady violet light 0.6. Spin now from the clock so the overlapping tick instances line up (the old
  per-instance spin jumped every tick). FogBurst particles: 22 puffs per tick, centre -> rim in ~0.5 s.
  Damage, radius, tick rate unchanged.

## 2026-12-03 — Reliquary Crossbow look: blessed golden arrow (from user)

- [DECIDED] Crossbow shoots a modelled arrow inside a golden holy aura that looks blessed. Golden, not too bright.
  Small trail behind the arrow.
- [DECIDED] Post grade gets a **gold band** in Color Curves hue-vs-sat (hues 0.085-0.15 kept at 0.46, falls back to
  0.12 by 0.2), like the XP soul band. Without it the grade drains yellow and the gold read salmon pink. User chose
  this knowing other amber / yellow things (flames, candles) gain a bit of colour too.
- [PROPOSAL] Built as: low-poly arrow (wood shaft, gold four-blade head, small gold cross guard, gold bands + nock,
  ivory fletching), soft additive aura shell with streaming shimmer + faint rays (brighter toward the head), cross
  glint at the head, 0.07 s golden trail, drifting gold motes. Hit radius + stats unchanged.

## 2026-12-03 — Blood Chalice look: rolling blood ball + floor trail (from user)

- [DECIDED] Blood Chalice orb = ball of blood rolling across the floor, fluid sloshing + spinning around it, looks
  magical, leaves a blood trail on the floor that fades. Replaces the red transparent ball (`M_BloodOrb`, now unused).
- [PROPOSAL] Built as: core shader `Survivors/BloodOrb` (rolls with distance, sloshing swirl, rune veins pulse, wet
  gloss), shell `Survivors/BloodOrbShell` (spinning blood sheets, glowing edges), glowing orbiting drops, droplets
  flung off (land as splats), floor smear stamps (wet red -> dark, fade after 3.5-5 s). Ball swells at launch,
  shrinks over the last 1.5 m, bursts into a splash at range end or wall. Hit radius + stats unchanged.

## 2026-12-03 — Session close

- User asked to save all uncommitted progress. Committed the user's re-exported `Boss_slain.wav` and
  `Hellknight_charge.wav` (edited outside the session, 12-02 22:43-45) as-is, plus relic-row layout anchors written by
  the HorizontalLayoutGroup. Left uncommitted: `ProjectSettings/VersionControlSettings.asset` ([OPEN]: flips to
  "Unity Version Control", project is git only) and `.mcp.json` (local MCP config). Handoff in Roadmap.

## 2026-12-03 — Relics as icons at the bottom middle (from user)

- [DECIDED] Held relics no longer listed as text under the slots. Instead: **icon art only, no text**, in a row at
  the **bottom middle of the screen**; each new relic joins the row (centred, pickup order).
- Built: `RelicsHud` = centred HorizontalLayoutGroup on `HUD/RelicList` (anchored bottom centre, 22 px up), 8
  pre-made 64 px icon images, enabled in `RelicInventory.Owned` order. Dropped with the text: Grimoire bonus "%" and
  the per-weapon Multicast lines. MCP-checked: 5 relics granted -> 5 icons centred at the bottom.
- [DECIDED] Soft dark **shadow** disc behind each relic icon (user 2026-12-03) so icons read on the floor
  (`T_IconShadow`, 83 px, flat core + soft edge; cell = Shadow + Icon).

## 2026-12-03 — Item icons + slot frames (from user)

- [DECIDED] **128 x 128 pixel art for every weapon, relic and artifact**, shaded **grim and dark**.
- [DECIDED] Made **in code** (user picked Unity AI first; it fails with `NoSubscription` on this account, so user
  chose code-drawn). `ItemIconGenerator` + `PixelIconCanvas` (lit shapes, dark palette ramps, 4x4 dither, drop
  shadows, 1 px outline). Menu Tools/Survivors/Bake Item Icons. `icon` sprite field on WeaponData / RelicData /
  ArtifactData.
- [DECIDED] Weapons + artifacts sit in **frames in the HUD under the health bar**: two rows of 4 square 96 px slots
  (weapons: blackened iron, crimson gem; artifacts: carved bone-stone, violet gem), icon 64 px, inner glow in the
  rarity colour (artifacts: artifact colour, gold when maxed), badge "+2" / "Lv 3" / "MAX". Names no longer on the
  HUD (icons only); the relic text list moved under the rows.
- [DECIDED] **Icon shown in the pick menus**: every level-up card (new weapon, upgrade, rarity-up, multicast,
  artifact) shows the item icon (128 px on a dark disc); the relic chest shows a big icon (dim while spinning,
  full on landing) and a small icon on every reel row.
- [PROPOSAL] Icon designs: Scythe (bloody hooked blade), Crossbow, Stained-Glass Shards (red/azure/violet),
  Censer Bomb (glowing pierced thurible), Candle Wisps (3 candles, soul flames), Blood Chalice (overflowing),
  Unholy Pentagram (glowing star on stone, black candles), Cursed Grimoire (chained book, eye). Relics: Multicast
  (violet orb + echo), Forbidden Grimoire (open book, rising eye sigil), Unlimited Potential (soul flask), Enhanced
  Weaponry (3 fanned blades), Boots (winged boot), Mark of the Abyss (eye in a void vortex), Lucky Devil (horned
  dice). Artifacts: Ruin (snapped sword), Knowledge (skull + soul flame), Expansion (core + rings), Agility
  (hourglass), Vitality (heart in thorns), Creation (cracking demon egg), Slaying (horned skull + dagger), Haste
  (winged arrow). Menu Tools/Survivors/Build Item Slot UI rebuilds the scene UI.
- MCP-checked in play mode: HUD rows with 4 weapons + 3 artifacts, level-up cards with icons, relic reel spin +
  landing. Not hand-played.

## 2026-12-03 — Archfiend stomp sound (from user)

- [DECIDED] User-made `Audio/Boss_stomp.wav` plays **the moment the boss's foot hits the floor** in the Ground Slam
  stomp. Built: static `ArchfiendEnemy.StompLanded` -> `GameAudio` -> `GameSounds.archfiendStomp` (volume 0.9,
  pitch +-3%) on its own `StompSfx` source.
- [PROPOSAL] The stomp impact (sound, dust, shake, circle) now fires when the Stomp clip reaches its impact frame
  (normalized time 0.55) instead of on a separate timer: the timer ran 1-2 frames ahead (foot still 7-31 cm up).
  Timer stays as a fallback (+0.25 s). MCP-checked: 3 stomps, clip time 0.55, foot planted, audio playing.

## 2026-12-03 — Archfiend scream sound (from user)

- [DECIDED] The boss-defeated sound plays **every time the Archfiend starts his fireball attack** (Hellfire Nova):
  it sounds like his scream. Clip = `Audio/Boss_death.wav` (the death cry; `Boss_slain.wav` is the stinger).
  Still also plays on boss kill.
- Built: static `ArchfiendEnemy.ScreamStarted` (nova start) -> `GameAudio` -> `GameSounds.archfiendScream` (volume
  0.8, pitch +-4%) on its own `ScreamSfx` source; stopped when the boss dies so the death cry does not double up.
  MCP-checked in play mode: audio starts with the scream, full clip plays. Not hand-listened.

## 2026-12-02 — Archfiend model + boss animations (from user)

- [DECIDED] Archfiend look: **red**, **two black horns**, **shining red eyes with particles coming out of both**, **big**,
  **two demon wings**, **buff arms**, **long black claws**, **small emissive red veins pulsing over the whole body**,
  **hole in the chest**, **long demon tail**. Very scary, evil, demonic.
- [DECIDED] Walk: slow, each step heavy, like stepping takes a lot of force. User picked: keep move speed 2.5 m/s,
  lurching steps (lunge mid-step, near stop on the slam; same average speed). Dust + small camera shake per footfall.
- [DECIDED] Ground Slam: raises one leg and powerfully stomps. User picked order: **stomp first, then the circle**
  appears on the player and fills (1.2 s), then **lava erupts** from the floor in it. Attack ~0.6 s longer.
- [DECIDED] Nova (fireball ring): arches back, stares up at the sky screaming, arms spread wide, jitters back and forth.
- [PROPOSAL] Procedural low-poly model (`ArchfiendModelGenerator`, menu Tools/Survivors/Build Archfiend), ~4.2 m with
  horns, hunched. Skin = new shader `Survivors/DemonSkin` (Lambert + vein mask in texture alpha, lub-dub heartbeat
  pulse travelling up the body, no per-object data). Chest hole = real tunnel through the torso, charred inside,
  burning rim. Wings half open at rest so they read from the iso camera. Mouth opens (Jaw) when roaring.
- [PROPOSAL] Camera shake = Cinemachine impulse (source on the boss, channel 1; listener added to `IsoCamera`):
  step 0.12, stomp 0.7, lava 0.45, fades over 45 m. Old eye glow (`_BaseColor` on sphere eyes) replaced by emission
  flare on the eye material. `novaHeight` 1.4 -> 2.2 (fireballs leave at chest height of the bigger model).
- No new sounds (no stomp / scream / lava clips yet). Old placeholder parts + `M_Archfiend`, `M_ArchfiendHorn` unused.
- MCP-checked in play mode: scream -> nova -> walk, stomp -> circle after 0.5 s -> lava after 1.2 s -> walk, agent
  speed swings 0.5..4.5 m/s while walking, console clean. Not hand-played: shake strength, step feel, lava readability.

## 2026-12-02 — Bigger map + cathedral walls (from user)

- [DECIDED] Map **6x the area**: floor 60 x 60 m -> **147 x 147 m** (each side x2.45). User picked area, not side.
- [DECIDED] **Walls on all 4 sides** with **lancet + rose windows** and **big portraits of religious pixel art**.
- [DECIDED] Near walls (south + west, between camera and player) stay full height and **fade**: a dithered
  see-through hole around the player (shader `Survivors/CathedralWall`, global `_SurvivorsWallFade` from
  `CathedralWallFade`, radius 7 m).
- [DECIDED] Portraits **drawn in code** (no AI generation): 6 paintings, 48 x 64 px, gilded pointed-arch altarpiece
  style: Madonna and Child, Archangel and Demon, Holy Rood, Saint with Candle, Lamb of God, Trumpet of Judgement.
- [DECIDED] **Scatter a few more pillars** over the new area (18 added, `Pillar_00..17`, 13 m spacing, none in the
  old 56 x 56 m centre). User pillars untouched.
- [PROPOSAL] Wall = 13 m high, 1.2 m thick, 15 bays of 9.8 m per side: rose window (7 m) in the middle bay, lancet
  pairs + small oculus, portrait bays (4.3 x 5.6 m painting + short lancet above). 6 portraits per wall, 24 total.
  Pilasters, plinth, string course, stepped cornice inside; buttresses outside. Stained glass = pixel-art atlas,
  HDR emission 1.6 (bloom).
- [PROPOSAL] Walls **cast no shadows**: sun sits south-east, so the south wall dropped a ~12 m dark band along the
  near edge, where the wall already hides floor. Toggle = Cast Shadows on the 4 wall renderers.
- Floor tiling kept at 8 m per stone tile (`M_StoneFloor` 7.5 -> 18.375). `PlatformSides` rebuilt at 76.5 m with a
  floor rim under the walls (NavMesh ignores it). NavMesh rebaked (also covers the 6 user pillar copies).
- Spawn ring / recycle distance unchanged (18-22 m / 30 m). MCP-checked: wave near the west wall, 0 enemies
  outside the walls, player blocked by the wall collider.

## 2026-12-02 — Session close (2): user tuning committed

User Inspector edits found uncommitted at close, committed as-is (never revert, memory "User Inspector tuning"):
- Scythe damage 18 -> **20**. Candle Wisps damage 10 -> **20**.
- [OPEN] Conflict: Imp `maxHealth` 20 + scythe 20 = Imp dies in **one** scythe hit at minute 0 (HP grows later).
  Locked decision says two hits. Ask user: keep one-hit, or raise Imp HP / lower scythe.
- `GameSounds` volumes: hellknightCharge 0.8 -> 1, relicReveal 0.15 -> 0.05, xpPickup 0.1 -> 0.06.
- `M_Reaper_Cloth`: shader + outline / highlight / shadow values changed by user (shader guid `fd76735a…`).
- Re-imported audio: `Bloater_explosion.wav`, `Hellknight_charge.wav`, `Taking_damage.wav`.
- `Cathedral.unity`: player particle size curve mode + tiny UI float.
- `Abbess_Walk.anim` + `Bloater_Walk.anim`: Unity re-save (21:14, right after the Abbess commit). MCP-checked: all
  bones still keyed, loop on, length 0.9 / 0.5. Not hand-played.

## 2026-12-02 — Hellknight model: evil silver knight (from user)

- [DECIDED] Knight in **full silver armour**, looks very evil. Closed knight helmet covers the face; a small gap
  (eye slit) shows **one bright red glowing eye** that leaves a small particle trail rising upward. Holds a **long,
  pointed blood lance**.
- [DECIDED] Charge-up animation: holds the lance in **both hands**, **hunches forward slightly**, then dashes. At the
  start of the charge-up the eye **flashes even brighter for a split second**.
- [PROPOSAL] Beaked great helm, black steel horns + crest blades, spiked pauldrons / collar / couters / knees, tattered
  crimson cape + tabard, inverted black spike on the chest. Lance: leather grip, black spiked vamplate, twisted fluted
  blood-red point with blood running down. Lance upright at rest, leaning out to his right (leaning it forward lined it
  up with the steep camera and it vanished).
- [PROPOSAL] Charge = wide stance, lance lowered at the player, left fist slides onto the shaft, torso hunched + turned;
  pose held through the dash, back to walking after the stomp. Eye flash x5 for 0.15 s + 8-spark burst.
- [PROPOSAL] Low poly, 16 px textures, Simple Lit (reaper style), hit flash 4. Two-segment arms + legs posed by
  two-bone IK in the generator (both fists stay on the lance, feet planted). Menu Tools/Survivors/Build Hellknight.
- [OPEN] Old telegraph red body glow (placeholder era) still runs and tints the whole knight red while charging,
  which hides the silver and competes with the eye flash. Keep, tone down, or drop? Asked user 2026-12-02.
- Old placeholder (capsule, sphere eyes, box pauldrons) removed; `M_Hellknight` now unused.

## 2026-12-02 — Caster model: Wax Abbess (from user: "go with the wax abbess")

- [DECIDED] Hexfire Caster look = **Wax Abbess**: demonic nun made of melted candle wax.
- [PROPOSAL] Ivory wax habit with drips + hem lumps, black veil + scapular, cord belt with iron clasp, iron crown of
  5 candles, 2 candles per shoulder. Melted face: hollow eye sockets (one sagging) with ember pupils, wax tears,
  drooping mouth. Bell sleeves, long wax fingers.
- [PROPOSAL] Animator: Idle, Walk (glide), Cast. Cast = bool "Cast" set by `CasterEnemy` for the 0.5 s telegraph
  (clip speed = clip length / telegraph time): hands rise to the chest, she leans back, a flame grows between the
  hands, all candle flames flare (emission x3 via property block, only while casting). Fireball leaves from the hands
  (`Muzzle` moved to the cast-pose flame).
- [PROPOSAL] Low poly, 16 px textures, Simple Lit (reaper style). Hit flash 4 (textured). Menu Tools/Survivors/Build
  Caster (`CasterModelGenerator`, shared helpers in `CharacterGenUtil`). Old capsule body, sphere eyes + hand spheres
  removed; their old materials now unused.

## 2026-12-02 — Hellknight charge sound (from user)

- [DECIDED] User clip `Audio/Hellknight_charge.wav` plays **whenever the Hellknight charges up its attack**
  (telegraph start: it stops, glows red, aims).
- [PROPOSAL] Clip (1.09 s) runs on past the 0.6 s telegraph into the dash; it is cut if the Hellknight dies while
  still charging. 3 voices (one per charging Hellknight), volume 0.8, pitch +-5%. `GameSounds.hellknightCharge`.

## 2026-12-02 — Bloater model: Hellfire Friar (from user: "implement your first concept")

- [DECIDED] Brimstone Bloater look = concept 1 **Hellfire Friar**: demon monk swollen like a barrel, charred robe,
  belly bound with **iron bands** like a giant censer, small hood, **stitched-shut glowing mouth** leaking smoke,
  stubby arms + feet, waddles. Same size as the old capsule (~1.1 m wide, ~1.55 m tall incl. horns).
- [PROPOSAL] Low poly, 16 px pixel textures, URP Simple Lit (same style as the reaper). Glow = one HDR emission
  material `M_Bloater_Ember` (tears in the robe, hot seam under the two upper bands, eyes, mouth, censer slits).
  Small censer on a chain swings from the middle band; spikes + rivets on the bands; two stubby horns through the hood.
- [PROPOSAL] Animator: Idle (breathing belly), Walk (waddle: barrel rocks onto the planted foot), Fuse (leans back,
  swells, trembles, arms thrown up). Fuse = bool "Fuse" set by `BloaterEnemy` (fuse + chain).
- [PROPOSAL] Fuse glow: emission flares to x4 (`emberBoost`) instead of only a flat tint; body tint toward
  `glowColor` halved (`fuseTint` 0.55) so the robe stays readable. Hit flash 4 (textured).
- [PROPOSAL] Elites keep their own glow: `EliteDirector.EliteMaterial` adds the elite glow to a material's existing
  emission instead of replacing it (imp eyes + Bloater cracks stay lit on elites).
- Menu Tools/Survivors/Build Bloater (`BloaterModelGenerator`). Old capsule + sphere eyes removed; `M_ImpEyes` and the
  old Bloater body material now unused.

## 2026-12-02 — Hurt + boss death sounds (from user)

- [DECIDED] User clip `Audio/Taking_damage.wav` plays **every time the player takes damage** (hits that land; i-frames
  already space them out). `Audio/Boss_death.wav` plays **every time the boss dies**.
- [PROPOSAL] Boss death plays together with the existing `Boss_slain` stinger (both on boss kill); clear
  `GameSounds.bossSlain` clip to keep only the new one. Hurt: volume 0.7, pitch +-6%, own source. Boss death: 0.8.
- User volume tweaks in `GameSounds` (scythe 0.2, Bloater 0.7, two weapon sounds) committed with it.

## 2026-12-02 — XP gems become souls (from user)

- [DECIDED] XP drops look **transparent and blue**, like the **souls slain enemies leave behind**. **Same size** as the
  old crystal shard (~0.34 x 0.38 m).
- [PROPOSAL] Ghost flame: teardrop mesh (round bulb, tapering curled tip), shader `Survivors/SoulWisp`: see-through
  body, bright fresnel rim, glowing core in the bulb, tip sways + breaks into rising wisps (object-space noise).
  Azure HDR (bloom). Spin + bob unchanged (`XpGem`). Menu Tools/Survivors/Build Soul Wisp.
- [PROPOSAL] Post grade change (user-tuned profile, additive only): hue-vs-sat had every non-red hue at 0.12 (blue
  rendered white-grey), and red split-toning pushes bright blue toward violet. Added 4 flat keys: band 0.45-0.76
  (blue..violet) at 0.6. User keys (0 / 0.05 / 0.12 / 0.88 / 0.95) unchanged. Only blue/violet objects affected (only
  the souls today). Revert = delete those 4 keys.

## 2026-12-02 — Imp crawls (from user: "Imp need animation ... Make imp crawl")

- [DECIDED] Imp is **animated through its bones** and **crawls** on all fours. Replaces the static baked pose +
  hop below (perf PROPOSAL dropped by user).
- [PROPOSAL] Crawl clip `Art/Characters/Imp/Imp_Crawl.anim` generated by `ImpModelGenerator`: diagonal trot
  (left hand with right foot), paws slide back on the floor then lift forward, two-bone IK on arms + legs, hips
  bob + roll, chest twist, steady head, jaw snaps, tail wave, ear flop. 0.4 s cycle at agent speed 4.
- [PROPOSAL] Animator `Imp.controller`: blend tree Idle (model's `Imp_Idle`) -> Crawl on `Speed`, cycle rate on `Rate`,
  both fed by `EnemyLocomotionAnimator` from agent speed; random start time per spawn.
- [PROPOSAL] Cost control: FBX Optimize Game Objects (no bone Transforms), Animator Cull Completely offscreen, GPU
  skinning. Editor measure, 243 imps: animation ~0.5-0.9 ms/frame, skinning ~0.1 ms.

## 2026-12-02 — Imp model (from user)

- [DECIDED] Imp uses the user's imported model `Prefabs/Enemies/Imp_model/imp.fbx` (low-poly rigged imp, dark fur,
  glowing eyes + horn rims). Replaces the capsule + sphere-eye placeholder.
- [PROPOSAL] No Animator: up to 250 imps alive, skinning + 48-bone Animators would cost too much frame time. The
  `Imp_ReferencePose` crouch is baked once into a static mesh (`Art/Characters/Imp/Imp_Baked.asset`, SRP Batcher
  friendly). `EnemyScurry` on the model child adds a cheap run hop + forward lean + sway from agent speed. The
  `Imp_Idle` clip stays unused (switch to Animator later if perf allows).
- [PROPOSAL] Material `M_Imp` (URP Simple Lit, albedo + emission x3 for bloom, point-filtered like the reaper).
  Hit flash = `_BaseColor` x4 (white tint does nothing on a textured model). Collider + agent unchanged.
- Rebuild: menu Tools/Survivors/Build Imp (`ImpModelGenerator`; mesh + prefab updated in place, material made once).

## 2026-12-02 — Bloater explosion sound (from user)

- [DECIDED] User-made clip `Audio/Bloater_explosion.wav` plays on **every Brimstone Bloater blast**: killed (by the
  player or a chain) or fuse ran out.
- [PROPOSAL] 4 round-robin voices, pitch +-8%, volume 0.8, at most one boom per 0.06 s (chain reactions do not stack
  into one huge blast). Tune in `GameSounds` (Enemies header).

## 2026-12-02 — Reaper holds scythe with both hands (from user)

- [DECIDED] Reaper holds the scythe with **both hands**. Scythe must **never hide his face**.
- [PROPOSAL] Shaft diagonal across the front: both fists at the belly, shaft leans up and out to his right, blade
  points out right and a bit back. Left hand kept on the shaft at runtime by `ReaperOffHandGrip` (one-bone aim IK,
  LateUpdate), so the grip holds through idle, glide and swing. Hand embers replaced by glowing claw tips + rune on
  the back of each hand. Swing amplitude reduced (two-handed).

## 2026-12-02 — Low-poly floating reaper (from user)

- [DECIDED] Player reaper restyled **low poly, Megabonk-like** (inspiration: user's low-poly red wizard image).
  **Floats** slightly, **no legs** (ragged robe hem hangs in the air). Replaces the toon look (2026-12-02 below).
- [DECIDED] Palette: **black robe, crimson accents** (belt, cuffs, hem lining, cape lining), gold buckle.
- [PROPOSAL] Black void face with glowing red eyes, tattered cape, dark clawed hands with glowing embers + pixel
  sparks, flat-ish 16 px point-filtered textures, URP Simple Lit. Idle hover bob, glide lean on walk.
- Backup of the toon reaper: folder `Art/Characters/Reaper_ToonBackup` (self-contained copy) + git tag
  `reaper-toon-backup`. Shader `Survivors/ToonCharacter` stays in project (backup uses it).

## 2026-12-02 — Session close: user balance pass (from user: "save any progress")

User Inspector tuning, kept as is (assets win over older numbers in docs):
- Relics: Mark of the Abyss interval 10 -> **5 s** (description "Every 5 s"); Boots of Swiftness +25% -> **+10%** move
  speed; Lucky Devil rarityLuck 0.35 -> **0.15**. RelicSettings: first elite 1.5 -> **1 min**, interval 75 -> **120 s**,
  elite HP x6 -> **x10**.
- UpgradeSettings: rarity weights 57/28/10/5 -> **81/15/3/1**. Pierce upgrade Rare/Epic/Legendary 1/1/2 -> **0/0/1**,
  Projectile count Epic/Legendary 1/2 -> **0/1** (both Legendary only now).
- Weapons: Scythe damage 15 -> **18**; Crossbow damage 14 -> **9**, cooldown 0.3 -> **0.4 s**.
- Difficulty: wave size base 5 -> **15**, first wave interval 20 -> **60 s**, HP per minute 0.2 -> **0.3**.
- Enemies: Imp XP 1 -> 2, Bloater XP 2 -> 4, Caster XP 2 -> 4 + contact 4 -> 10, Hellknight HP 120 -> 60 + contact
  18 -> 30 + XP 10 -> 12, Archfiend HP 1500 -> 800 + XP 100 -> 400.
- Player: move speed 6 -> **5**, invulnerability 0.5 -> **0.3 s**.
- Audio: music = `Soundtrack2.flac` (new, LFS), soundtrack volume 0.3 -> 0.15, one weapon sound 0.4 -> 0.6.
- Art: `M_Reaper_Cloth` / `M_Reaper_Trim` toon values, `Reaper_Walk.anim` edited.
- Not committed: `VersionControlSettings` (Unity Version Control mode, [OPEN]), `.mcp.json` (local config).

## 2026-12-02 — Artifact HUD slots (from user)

- [DECIDED] Artifacts get the same slot UI as weapons, in a row right under the weapon slots (Megabonk inspired).
- [PROPOSAL] Label "Ruin  Lv 3", artifact-colour frame; max level shows "MAX" with a gold frame. Text list of
  artifacts in the relic HUD removed (slots replace it). Relic list moved down below the artifact row.

## 2026-12-02 — Artifacts (from user)

- [DECIDED] New level-up reward: **artifacts**, player stat boosts. Max **4** held. Each artifact upgrades **5 times**
  max. Artifact of Creation upgrades once only (+1 -> +2 projectiles).
- [DECIDED] Artifacts: Ruin +3% damage, Knowledge +3% EXP, Expansion +3% size, Agility +3% fire rate, Vitality +3%
  health, Creation +1 projectile, Slaying +3% boss + elite damage, Haste +3% projectile flight speed (not fire rate).
- [DECIDED] Offered on a **4th level-up card** (the 3 weapon cards stay as they are). **No rarity**: flat 3% per level.
- [PROPOSAL] First pick = level 1, then 5 upgrades -> max level 6 (+18%). Matches "Creation upgrades once -> +2".
- [PROPOSAL] 4th card picks at random among offerable artifacts (new while a slot is free + held below max).
  Nothing offerable -> no 4th card. Card sits rightmost, teal artifact colour.
- [PROPOSAL] Vitality raises current HP by the same amount as max HP. Ruin also boosts the Mark of the Abyss blast.
  Slaying counts the Archfiend + elite enemies, weapon hits only.

## 2026-12-02 — Relic rebalance (from user)

- [DECIDED] **Multicast Madness**: repeat cast deals 50% damage (`RelicData.recastDamage` 0.5). First cast unchanged.
- [DECIDED] **Enhanced Weaponry**: +1 projectile on every weapon (was +2).
- [DECIDED] **Eye of the Abyss** renamed **Mark of the Abyss**. No more enemy marking. Once every 10 s, the next kill
  explodes (blast numbers unchanged: 60% of killed enemy max HP, min 40, radius 4).
- [PROPOSAL] Charged at pickup. Glowing eye floats above the player while charged (ready signal). Blast kills do not
  use the charge again (no chain). Component `AbyssEye` -> `AbyssMark`, asset `MarkOfTheAbyss.asset` (same GUID).

## 2026-12-02 — Toon shading on the player reaper (from user)

- [DECIDED] Player character gets a toon / vivid / stylized look, Wuthering Waves inspired. Shading only: model, rig,
  animations and the low-poly silhouette stay.
- Research (public sources thin: official UE interview blocked, Zhihu breakdown 403). Used traits shared by Kuro's
  WuWa and the Genshin / Star Rail family of anime renderers: one hard cel step (ramp) with a hue-shifted shadow colour
  per material instead of grey, a saturated line on the light/shadow edge, crisp rim light on the lit side, thin
  coloured outlines (darkened base hue, not pure black), stepped stylized speculars, emissive accents that bloom, and
  character lighting kept partly independent of the scene light (WuWa curves character brightness separately).
- [PROPOSAL] Shader `Survivors/ToonCharacter` (custom HLSL, URP Forward+): half-Lambert cel step x cast shadow
  (shadow faded near the terminator against self-shadow acne), shadow tint, terminator line, stepped Blinn-Phong
  highlight, stepped Fresnel rim (threshold 0.78 because the 50 deg iso camera sees vertical cloth at N.V <= 0.64),
  point lights stepped, no SSAO / GI. Outline = front-face hull pushed out 1.6 px (at 1080p) along a smoothed normal
  in UV3 and pushed 0.1 m back in depth (a back-face hull fails on the open robe / hood shells seen from above).
- [PROPOSAL] Palette fits the post grade (only reds keep saturation): dark slate robe, crimson-black shadows, red
  terminator lines, white light-side rim, vivid crimson cord, ivory bone with rosy shadows, eyes HDR ember red
  (2, 0.16, 0.06) so Bloom makes them glow. Pixel textures kept at 20-40 % detail (85 % on the blade).
- [PROPOSAL] Meshes: auto-smoothed shading normals (65 deg) instead of flat facets, so cel shadows curve.
  `ReaperModelGenerator.ShadingSmoothAngle = 0` brings the faceted look back.
- Toon values live on the materials (Inspector-tunable). Rebuilds keep them; menu Tools/Survivors/Reset Reaper Toon
  Materials puts the generator presets back.

## 2026-12-02 — Session close: user tuning committed (from user: "save any progress")

- User Inspector tuning, kept as is: Blood Chalice projectileSpeed 6 -> 8; Unholy Pentagram cooldown (tick) 1 -> 0.5 s,
  size 1 -> 1.5; Cursed Grimoire projectileSpeed 7 -> 10, duration (books out) 3 -> 5 s. Supersedes the numbers in
  "Unholy Pentagram + Cursed Grimoire weapons".
- [OPEN] `VersionControlSettings.asset` still in "Unity Version Control" mode, uncommitted. Keep git-only?
- [OPEN] Grimoire of Forbidden Knowledge: count kills after pickup (built) or from run start?

## 2026-12-02 — Pentagram + Grimoire sounds (from user)

- [DECIDED] `Audio/Unholy_Pentagram.wav` plays whenever a pentagram tick does damage (silent when the circle is empty).
- [DECIDED] `Audio/Cursed_Grimoire.wav` plays whenever the books spawn and start to orbit (once per volley, not per book).
- [PROPOSAL] `GameSounds.weaponSounds` entries get a trigger: OnFire (default) or OnDamageTick. Both start at volume 0.4.
- [DECIDED] Cursed Grimoire hits play the same sound as the pentagram tick (own OnDamageTick entry, same clip).
  [PROPOSAL] min interval 0.1 s so a crowd hit by both books plays one sound.

## 2026-12-02 — Unholy Pentagram + Cursed Grimoire weapons (from user)

- [DECIDED] **Unholy Pentagram** (Garlic-like): circle sigil under the player, follows them; enemies inside take tick
  damage every second. Upgrades can shorten the tick.
- [DECIDED] **Cursed Grimoire** (King Bible-like): two books orbit the player for 3 s, then 3 s cooldown. Upgrades can
  shorten the cooldown.
- [PROPOSAL] Pentagram: 8 dmg per tick, radius 2.4 m, upgrades Damage / Fire rate (= tick) / Size. Projectile count
  does nothing (one sigil). Grimoire: 12 dmg per hit, each enemy hit at most every 0.5 s per book, orbit 3 m (outside
  the sigil), 7 m/s, upgrades Damage / Fire rate (= rest only, orbit stays 3 s) / Speed / Size / Projectiles (books,
  spaced evenly). Enhanced Weaponry adds books, not sigils. Both added to the level-up weapon pool.

## 2026-12-02 — Five more relics (from user)

- [DECIDED] Added to the relic pool: **Unlimited Potential** (+10% EXP), **Enhanced Weaponry** (+2 projectiles for all
  weapons), **Boots of Swiftness** (+25% move speed), **Eye of the Abyss** (marks nearest enemy every 10 s, a marked
  enemy explodes on death and damages nearby enemies), **Lucky Devil** (slightly higher chance of higher rarity upgrades).
- [PROPOSAL] Numbers: EXP fractions carry over (1-XP gems still give +10%). Extra projectiles go past the upgrade cap
  and use each weapon's spread. Eye: marks within 18 m, retries every 0.5 s if nobody in range, marks stay until the
  enemy dies; blast 4 m, damage = 60% of the marked enemy's max HP (min 40) x global damage bonus, knockback 6, can
  chain through other marked enemies. Lucky Devil: tier weight x (1 + 0.35 x tier), 57/28/10/5 -> about 47/31/14/8
  (level-up cards only; boss + chest rarities unchanged). Reel colours: Potential + Boots Rare, Eye + Lucky Epic,
  Weaponry Legendary.

## 2026-12-01 — Archfiend drop = rarity upgrade (from user)

- [DECIDED] Every Archfiend kill: player picks one held weapon and raises its rarity one tier. Replaces the first-boss
  Legendary weapon (swap / decline) and the later-boss pick-1-of-3 Legendary upgrades.
- [DECIDED] All held weapons at max rarity (Legendary) -> every weapon gets an upgrade instead.
- [PROPOSAL] Scythe can be raised too (it still can never be replaced). Damage rescales old tier mult -> new tier mult,
  upgrades already taken stay. All-Legendary: one random Legendary stat upgrade per weapon, shown as cards, any click
  applies all. Empty relic chest keeps the pick-1-of-3 Legendary upgrades.

## 2026-12-01 — One of each relic per run (from user)

- [DECIDED] Each relic can be found only once per run (no second Multicast Madness). Replaces the earlier proposal
  "Multicast can be found again for another weapon". All relics held -> chest gives a Legendary upgrade pick.

## 2026-12-01 — Relics + elite enemies + chest reel (from user)

- [DECIDED] Relics = passive items picked up during a run. No limit on how many.
- [DECIDED] Elite enemies drop relics in a chest. Opening it runs a slot-machine reel that lands on one relic.
- [DECIDED] First relics: **Multicast Madness** (pick a weapon; it casts its attack twice) and **Grimoire of
  Forbidden Knowledge** (+5% total damage per 100 kills, max +25%).
- [PROPOSAL] Elites: first at 1:30, then every 75 s +- 15 s, max 3 alive. Picked from Imp / Caster / Hellknight by
  current spawn weight (Bloater left out: its fuse death gives no kill). HP x6, damage x1.25, size x1.35, gold glow +
  point light. All in `ScriptableObjects/Relics/RelicSettings.asset`.
- [PROPOSAL] Grimoire counts kills **after pickup** (grows during the run, no instant max). Unique (once per run).
- [PROPOSAL] Multicast can be found again for another weapon; one per weapon. Repeat cast 0.15 s later (always inside
  the cooldown). Stays with the slot if a boss drop replaces that weapon.
- [PROPOSAL] Chest with no relic left to give = pick 1 of 3 Legendary upgrades. Reel: 2.6 s, click skips, click claims.
  Rarity colour per relic: Multicast Legendary (gold), Grimoire Epic (purple).

## 2026-12-01 — Crossbow + Candle Wisps attack sounds (from user)

- [DECIDED] User's `Audio/Crossbow.wav` and `Audio/CandleWisps.wav` play on every volley of those weapons.
- [PROPOSAL] `GameSounds.weaponSounds` list (weapon + sound + optional min interval) replaces the single chalice
  entry; chalice moved in with the user's volume 0.2. New entries start at volume 0.4.

## 2026-12-01 — XP pickup sound (from user: inspired by Vampire Survivors + Megabonk)

- [DECIDED] Every XP gem pickup plays a sound.
- [PROPOSAL] Sound = synthesized crystal "tink" (`Audio/Xp_pickup.wav`, 0.26 s; A6 + fifth + glass partial + soft low
  pop), made by `Tools/Audio/synth_xp_pickup.py`. Pitch climbs 0.5 semitone per gem in a quick streak (max 1 octave),
  resets after 0.6 s without pickups. Gems < 35 ms apart (magnet floods) add no extra voice. All in `GameSounds`.

## 2026-12-01 — Soundtrack + reward-screen low-pass (from user)

- [DECIDED] `Audio/Soundtrack.flac` loops from game start (`GameSounds.soundtrack`).
- [DECIDED] While the level-up reward screen is open, the music gets a 500 Hz low-pass. Back to normal on resume.
- [PROPOSAL] Filter sweeps in / out over 0.15 s (not a hard cut). Music restarts from the top on run restart
  (scene reload). Clip imported as Vorbis, compressed in memory (gapless 32 s loop).

## 2026-12-01 — Chalice sound + heart / magnet rules (from user)

- [DECIDED] User's `Audio/Blood_chalice.wav` plays on every Blood Chalice attack. Lives in `GameSounds`
  (`chaliceAttack` + `chaliceWeapon`), like all other game sounds (user: put it in GameSounds).
- [DECIDED] Heart cannot be picked up at full health. It stays on the floor until the player is hurt.
- [DECIDED] Magnet also pulls every heart on the map (not only XP gems).
- [PROPOSAL] Hearts pulled by a magnet stop where they are once health hits full (no wasted hearts).

## 2026-12-01 — Level-up screen: Diablo stone frame + rarity fluid columns (from user)

- [DECIDED] Level-up card screen = grey, rugged, cracked stone frame (Diablo look), shaped like the user's
  reference (crest with header on top, recessed floor, corner bosses).
- [DECIDED] Each offer = own column inside the frame. Column fluid colour = rarity colour (grey / blue / purple /
  gold). Wet, shiny, glittery fluid, same family as the blood health bar.
- [PROPOSAL] Column = gothic lancet window (pointed arch, keystone). Fluid fills up when cards appear; selected
  card (mouse hover or keys) glows, rises, grows 4%. Rarity line above the title. Font still Arial.

## 2026-12-01 — Session close: user editor work committed (from user: "save any progress")

- Committed as the user's current state: 6 extra pillars `TestPillar_4 (1)..(6)` placed around the platform,
  `M_StonePillar` (metallic 0.7, smoothness 0.27, lighter tint), `PostVolume` (Split Toning on with red highlights,
  Bloom threshold 0.3 / intensity 2, vignette 0.26, film grain off), `PlayerData` acceleration 500, turnSpeed 5000.
- [OPEN] NavMesh not rebaked for the 6 new pillars.
- [OPEN] `VersionControlSettings.asset` "Unity Version Control" mode still uncommitted: keep git-only or not?

## 2026-12-01 — Game sounds (from user)

- User made 4 clips (`Assets/_Project/Audio`): **Game_over** on player death, **Scythe_slash** on every scythe attack,
  **Boss_slain** on every Archfiend kill, **New_wave** on every new wave.
- [PROPOSAL, built] Mix in `ScriptableObjects/Audio/GameSounds.asset`: volumes 1 / 0.6 / 1 / 0.9, slash pitch +-8%. 2D sounds.
  Clips set to preload (no hitch on first play).

## 2026-12-01 — Scythe swing + blood slash (from user)

- Reaper **swings the scythe** when it fires.
- Scythe slash: **more detailed**, look **like the health bar shader**, **crimson**, with **blood-like particles trailing** the slash.
- [PROPOSAL, built] Swing = additive Animator layer (plays on top of walk), 0.4 s, sped up when the cooldown is shorter.
  Slash = flowing blood crescent shader (swirl, tube shading, highlight streak, glowing cutting edge, torn trailing edge).
  Droplets fall with gravity and leave short-lived splats on the floor (~2 s).
- User Inspector tuning seen the same day (not committed by Claude): `PlayerData` acceleration 40 -> 500, turnSpeed 720 -> 5000.

## 2026-12-01 — Player model: the Reaper (from user)

- Player = **reaper**: long black robes, **scythe in hand**, **hood** with the face **very dark, in shadow** (mysterious).
- Art style **like Megabonk**: reviewers describe low-poly, sharp edges, pixel-inspired look, cartoonishly exaggerated characters.
- **Walk animation** required.
- [PROPOSAL, built] Chunky proportions (big drooping hood, short robe, oversized scythe), flat facets, 16 px point-filtered textures.
  Faint ember-red eyes in the black face, crimson cord belt (ties to the red palette). Idle + Walk clips, 1D blend on speed.
  Eyes can go: delete the Eyes submesh material slot or set `M_Reaper_Eyes` to black.

## 2026-12-01 — Gothic blood health bar (from user)

- Health bar: **gothic, rugged** frame, **Diablo-inspired**. Life = **animated crimson blood**, **shaded** like Diablo.
- Shape: user picked **bar in a gothic frame** (not a Diablo orb). Stays top-left, weapon slots below.
- [PROPOSAL, built] Frame = baked iron band (rust, brass rivets, finial spikes, spiked medallion with crimson gem, end boss).
  Blood = custom UI shader: swirling noise, sloshing front + meniscus glint, bubbles, glass-tube shading + highlight streak.
  Extras: dull damage trail that drains after 0.45 s, flash on hit, heartbeat pulse at <= 30% HP.
- User edits seen the same day (not committed by Claude): 6 extra pillars in the scene (`TestPillar_4 (1..6)`), `M_StonePillar` tuned
  (metallic 0.7, smoothness 0.27, lighter tint). NavMesh not rebaked for the new pillars yet.

## 2026-12-01 — Gothic pillars + void fog (from user)

- Pillars: **way more detailed**, fit the **cathedral** look, **rugged** like the floor.
- **Fog outside the platform**. The **platform itself stays clear**.
- [PROPOSAL, built] Pillars = procedural gothic compound piers (plinth, moulded base, octagonal core + 8 colonnettes,
  shaft ring, bell capital, abacus, snapped vaulting shaft + arch-rib stubs). 3 variants. Same stone textures as the floor.
- [PROPOSAL, built] Fog = 3 drifting layers below the platform top (custom shader `Survivors/VoidFog`). The opaque platform
  hides them, so no fog can reach the play area.
- User tuned `PostVolume` in the Inspector the same day: Split Toning back on (red highlights), Bloom threshold 0.3 / intensity 2,
  vignette 0.26, film grain off. Treat as the user's current grade (not committed by Claude, user's call).

## 2026-12-01 — Visual direction: Kill Knight inspired (from user)

- Look **inspired by KILL KNIGHT** (PlaySide, Unity URP): grey/black world, red as accent, heavy contrast. Inspiration only, no copied assets.
- **Grey rugged platform** floor. **Slight dark vignette**. **Red post-processing**.
- [PROPOSAL, built] How "red" is done: red goes into the darkest tones only (Shadows/Midtones/Highlights, shadows end 0.15),
  hue-vs-sat curve keeps reds saturated and greys out other hues, orange shifted toward blood red.
  A full red wash (split toning / strong filter) was tried and dropped: floor stopped reading grey.
- [PROPOSAL, built] Playfield = stone platform with sides dropping into a near-black void (camera solid colour). Cathedral (M6) still planned on top.
- [PROPOSAL, built] Light film grain (lo-fi). No dithering: Kill Knight devs found it noisy in 3D.

## 2026-12-01 — Legendary on level-up + damage scaling off (from user)

- **Legendary cards may roll on level-up: 5% chance per card.** Replaces "Legendary = boss drop only".
  Weights Common 60 -> **57**, Rare 28, Epic 10, Legendary 5 (sum 100, so Legendary = exactly 5%). Boss drops unchanged.
- **`damagePerMinute` 0 is intentional for now**: enemy damage does not grow with time. Spawn rate + HP still grow.
  Brief rule "longer survival -> more damage" paused, not dropped. Boss per-appearance x1.25 still applies.

## 2026-12-01 — User Inspector tuning (committed at session close, user: "save any progress")

User changed these SO values by hand in the editor. Committed as-is. Treat as the user's current tuning.
- Player `moveSpeed` 5 -> **6**. Imp speed **4**, contact **15** (logged earlier).
- Scythe: damage 10 -> **15**, speed 12 -> **15**, pierce 2 -> **4**, range 8 -> **10**, size 1 -> **1.5** (Imp HP 20 still = 2 hits).
- Crossbow cooldown 0.9 -> **0.3**. Shards damage 5 -> **8**, cooldown 1.3 -> **1.0**. Wisps damage 7 -> **10**, speed 9 -> **14**, count 2 -> **4**.
  Censer damage 16 -> **20**. Chalice speed 4 -> **6**, cooldown 3 -> **2**, size 1.6 -> **2**.
- Pickups: magnet 1% -> **0.8%**, heart 2% -> **0.8%**, max on floor per kind 12 -> **3**.
- `UpgradeSettings` Legendary weight 0 -> **5**. Resolved: keep, 5% per card (see entry above).
- `DifficultySettings.damagePerMinute` 0.15 -> **0**. Resolved: intentional for now (see entry above).
- Not committed: `ProjectSettings/VersionControlSettings.asset` changed to "Unity Version Control" mode (CLAUDE.md says git only). Likely accidental. Ask user before committing or reverting.

## 2026-12-01 — Pickups + 4 weapon slots (from user)

- **Magnet** pickup: 1% drop chance per enemy death. Picking it up pulls **all** XP gems on the map to the player.
- **Heart** pickup: heals **30** HP (capped at max). Drop: **2%** per enemy death (user picked from options).
- Player holds max **4 weapons** (was 3). Scythe still slot 1, never replaced. Slots full (4/4) -> upgrades only.
- [PROPOSAL, built] Pickups fly in from the normal pickup radius (2 m) like gems. Max 12 of each on the floor (extra drops skipped). A heart at full HP is still used up.

## 2026-11-30 — The Archfiend kit + drops (from user: "build boss" with proposals)

- Boss kit approved: Hellfire Nova (12-fireball ring, 6 s), Ground Slam (1.2 s red circle, 5 m), Summon 6 Imps at 50% HP.
- Scaling approved: HP x1.5, damage x1.25, cooldowns -10% (floor 50%) per appearance.
- Regular spawns at 50% while boss alive. Queue rule: next boss 30 s after current dies if mark passed.
- Decline Legendary weapon -> pick 1 of 3 Legendary upgrades.
- Built without a chest: reward cards open right on kill.

## 2026-11-30 — Caster tweaks (from user, after Caster report)

- Caster **never walks away** from the player. Back-off removed; it holds once within 10 m.
- Fireball bloom too strong: fireball HDR colours halved (Bloom volume unchanged).

## 2026-11-30 — Hexfire Caster + fireball look (from user)

- Caster built per Enemies.md 4.3.
- Fireballs: **particles, glowing, animated particle** (user). Built as procedural flipbook particles + HDR + Bloom + point light.
- Post-processing now ON for the main camera; scene `PostVolume` adds **Bloom only** (threshold 1, intensity 1.2). Only HDR colours (> 1) bloom.

## 2026-11-30 — Bloater balance (from user, after Bloater test report)

- Imp needs **two Bloater blasts** to die: enemy blast damage 12 x run HP mult (60% of Imp HP).
- Bloater killed by player (or chained) **also damages the player** in blast radius. User found fused blast too easy to avoid.

## 2026-11-30 — Legendary decline + Imp stats + Bloater (from user)

- First boss Legendary: player may **accept or decline**. What decline gives = still [PROPOSAL] (one Legendary upgrade).
- Imp stats follow editor: **speed 4, contact damage 15** (was 3.5 / 5). `Imp.asset` stays uncommitted per user.
- Bloater built with Enemies.md 4.2 rules. Fused blast = player only, no XP. Killed / chained blast = enemies only, XP.

## 2026-11-30 — M5 step 1: waves + scaling (from user)

- Waves + scaling built with Spawning_Scaling.md 3 numbers. Exception: trickle base **1/s** (not 0.5; editor had 3).
- Far-enemy recycle at 30 m: accepted.
- Legendary bonus effect: **none**, Legendary = x2 damage only.
- Bloater blast: `OverlapSphere` + agent-velocity knockback, **no** `AddExplosionForce` (no physics step).
- Enemy visuals for M5: primitive placeholders like Imp. Q7 (final art) stays open.
- Still open: decline-Legendary option (Enemies.md 4.4), docs vs editor Imp stats (editor: speed 4, contact 15).

## 2026-11-30 — M4 weapon pool + rarity (from user, M4 start)

- Weapon pool = 5: Reliquary Crossbow, Stained-Glass Shards, Censer Bomb, Candle Wisps, Blood Chalice. Bell of Vespers cut.
- Free slot -> level-up shows **2 new-weapon cards + 1 upgrade card**. Slots full -> upgrades only (unchanged).
- Level-up cards roll **Common / Rare / Epic** (weights 60 / 28 / 10). **Legendary = boss drop only** (weight 0 on level-up).
- New weapon rarity multiplies its base damage: x1 / x1.25 / x1.5 (Legendary x2, M5).
- [PROPOSAL, built] Each card rolls own rarity. Upgrade card at rarity with no amount for that stat (Pierce Common) -> other stat. No duplicate weapon held. Rare+ weights do not grow with level yet.

## 2026-11-30 — Physics step off + perf test harness (from user, after profiling)

- Physics Simulation Mode = **Script**, nothing calls `Physics.Simulate`. Game uses physics for queries only.
  `PhysicsQuerySync` (on GameManager) calls `Physics.SyncTransforms()` once per frame. Removes 1-6 ms physics spikes
  (crowded enemy trigger pairs). Sync costs ~0.1 ms/frame. Kills, contact damage, gem pickup verified.
- `PerfTestMode`: automated perf test (`Cathedral.exe -perftest`), per-frame engine marker breakdown in dev builds.
- Findings (RTX 4080 SUPER, 4K 240 Hz): build hitches 15-135 ms happen **even with the game idle** (no enemies, no
  shots), with any API (DX11/DX12), vsync, FPS cap (240/237/120), resolution. All time sits in present/swap-chain waits.
  -> Remaining hitches come from this PC's display/driver/OS pipeline, not game code. Editor adds more (GameView.Repaint).
- FPS cap 240 stays (no measurable difference vs 237 / 120).


- All pools prewarm at load (`PoolUtil.Prewarm`): enemies = 1.25 x alive cap / type count, 32 projectiles per weapon,
  all gems. Gameplay never calls Instantiate. New weapon (M4) builds its pool during the level-up pause.
- Hit flash sets a MaterialPropertyBlock only while flashing, then clears it. Kept blocks pushed every enemy out of SRP Batcher.
- **XP gem floor cap 200.** Past cap, new XP merges into one big gem (1.8x size). No XP lost. Resolves gem-merge [STRETCH].
- Test (editor): 150-enemy burst -> 0 new objects. 750 kills -> 201 gems, big gem holds 550 XP, pickup gives all of it.

## 2026-11-30 — Frame cap + perf fixes (from user, after frame-drop report)

- FPS cap **240** (`GameManager.targetFrameRate`, vSync off). Steady frames > uncapped 300+ fps with spikes.
- Perf fixes approved: GC-free debug overlay (uGUI, text 4x/s), kinematic Rigidbody on Imp + XpGem prefabs,
  Enemy + Pickup layers off in physics collision matrix (all hits use queries, which ignore the matrix).
- Result (editor, 250 Imps, moving player): game garbage 7.7 KB -> 0.4 KB per frame, GC pauses (up to 14 ms) gone,
  synced static colliders 285 -> 1. Remaining spikes = EditorLoop (editor itself) + rare render hitch.

## 2026-11-30 — Imp HP + aim indicator (from user, after M3 play-test)

- Imp must take **two scythe hits** to kill. Imp base HP 10 -> 20 (scythe base damage 10).
- Faint transparent circle under player with arrow pointing at cursor direction. Shows where shots go.

## 2026-11-30 — Camera projection (from user, after M1 play-test)

- Orthographic camera is the default. Resolves Q6.
- WASD movement + wheel zoom confirmed working by user.

## 2026-11-30 — Camera tooling (from user)

- Use Cinemachine for the camera. Installed `com.unity.cinemachine` 6.6.0 in M0.
- Ortho vs perspective still open (Q6).

## 2026-11-30 — Boss answers (from user)

- First boss drop (Legendary weapon) lets player replace one current weapon with it. Solves slots-full conflict.
- Boss appears every 5 minutes. Gets stronger each time.
- After first boss: boss drops big stat upgrades, not new weapons.
- Enemy names approved: Imp, Brimstone Bloater, Hexfire Caster, The Archfiend, Hellknight.
- More enemy talk later (incl. visuals).

## 2026-11-30 — Enemy + aim + slot answers (from user)

- Enemy theme: demons.
- 3 regular enemy types + 1 boss.
- One regular type shoots projectiles.
- Explosions wanted -> exploder type in roster.
- Boss spawns on timer at 5:00. Drops guaranteed weapon of highest tier (Legendary).
- 4th enemy type spawns only after boss is killed. Stronger than other types.
- Player aims with mouse. Weapons fire automatically. Player only aims.
- All 3 slots full -> level-up offers only stat upgrades for held weapons.
- Scythe can never be replaced.
- Enemy visuals / model source: user answers later.

## 2026-11-30 — Initial brief (from user)

- Genre: 3D survivors-like, inspired by Vampire Survivors.
- Camera: isometric top-down view, 3D world.
- Player moves in all directions on map.
- Enemies spawn in waves. Endless ("infinite scalability").
- Enemies follow player. Player takes damage on contact.
- Art: gothic. Setting: inside cathedral.
- Weapons: ranged, shoot projectiles, varying damage + speed.
- New weapons offered at random on level-up, in rarity tiers.
- Max 3 weapons held.
- One playable character for now. Starts with unique weapon: scythe that shoots projectiles.
- Game runs until player dies.
- Longer survival -> enemies deal more damage + spawn more often.
- Enemy types: not defined yet -> discuss with user.
- Docs live in `Assets/_Project/Docs/`. Summary in project root `CLAUDE.md`.

## Open questions

| # | Question | Default until answered |
|---|---|---|
| Q5 | Deadline + team size? | Unknown. |
| Q7 | Enemy visuals + art source: primitives, Asset Store, AI-generated? More enemy talk later. | ProBuilder blockout + primitives first. |

Resolved: Q1 enemy roster, Q2 aim (mouse aim + auto-fire), Q3 slots full (upgrades only), Q4 scythe (never replaced),
Q6 camera (orthographic), Q8 first boss drop (replace a held weapon), Q9 boss every 5 min + stronger, Q10 names approved.
