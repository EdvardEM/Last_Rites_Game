# Game Design Document (GDD)

Status: draft v0.1 — 2026-11-30

## 1. Pitch

3D isometric survivors-like. Lone reaper fights endless waves of horrors inside a gothic cathedral.
Kill, collect XP, level up, pick random weapons of different rarity. Survive as long as possible.
Run ends only on death. Score = time survived (+ kills).

Main inspiration: Vampire Survivors (genre). Tone/art: dark gothic, cathedral interior.

## 2. Design pillars

1. **Easy to read, hard to survive.** Simple controls, pressure grows forever.
2. **Every level-up = real choice.** Random weapon offers, rarity tiers, only 4 slots.
3. **Gothic mood.** Stone, candles, stained glass, moonlight, darkness at edges.
4. **Small scope, finished game.** One character, one map, few enemy types. Polish over size.

## 3. Camera  [DECIDED]

- 3D world, isometric top-down view.
- [DECIDED] Orthographic camera (classic iso look). Cinemachine. Pitch 50 deg, yaw 45 deg, follows player with damping.
  Perspective stays as F2 debug toggle.
- [DECIDED] Mouse wheel / d-pad zoom, ortho size 6-14, start 10 (one wheel tick out from 9, user 2026-12-05) (covers "interactive camera" requirement).
- Camera never rotates during play -> controls stay predictable.

## 4. Controls

- [DECIDED] Player moves in all directions on map (WASD / left stick).
- [PROPOSAL] Move is camera-relative (W = screen up), diagonals allowed, normalized speed.
- Input: Unity Input System. Asset already in project: `Assets/InputSystem_Actions.inputactions` (has `Move`).
- [DECIDED] Player aims with mouse. Weapons fire automatically. Player only aims, never presses fire.
- Move + aim independent (twin-stick feel). Character body turns to face cursor.
- [DECIDED] Aim indicator: faint transparent ring under player + arrow pointing at aim direction (`AimIndicator`).
- [DECIDED] (2026-12-05) The ring = the player's hurtbox: its rim follows the `PlayerContactSensor` radius (0.8 m).
  An enemy body that crosses the rim hurts the player. Rim drawn clearer than before.
- [PROPOSAL] Custom crosshair cursor. Gamepad: right stick aims.

## 5. Core loop

```
Move + dodge -> weapons fire -> enemies die -> drop XP -> collect XP
      ^                                                      |
      |                                                      v
 difficulty rises over time  <-  pick 1 of 3 offers  <-  level up
```

Loop ends on player death -> Game Over screen (time survived, kills, level) -> Restart.

## 6. Player

- [DECIDED] One playable character for now. Starts with unique weapon: **Scythe** (shoots projectiles). Scythe never replaced. See `Weapons.md`.
- [DECIDED] Takes damage on contact with enemy.
- [PROPOSAL] Stats: Max HP 100, Move speed 6 m/s (user-tuned, was 5), Pickup radius 2 m, Armor 0.
- [PROPOSAL] Contact damage uses short invulnerability window (i-frames ~0.5 s) + red flash. Stops instant death when swarmed.
- [PROPOSAL] Character theme: hooded reaper / grave-keeper. Name TBD.

## 7. XP + leveling

- [PROPOSAL] Enemies drop XP gems (soul shards). Player collects by touching (pickup radius pulls them in).
- [DECIDED 2026-12-02] XP gems look like **souls**: transparent blue ghost flames (glowing rim + core, wispy swaying
  tip), same size as the old shard. Shader `Survivors/SoulWisp`.
- [DECIDED 2026-12-01] Rare pickups, rolled per enemy death (`ScriptableObjects/Pickups/PickupSettings.asset`):
  - **Magnet** (decided 1%, user-tuned to 0.8%): pulls every XP gem and every heart on the map to the player.
  - **Heart** (decided 2%, user-tuned to 0.8%): heals 30 HP, capped at max. Cannot be picked up at full health
    (stays on the floor; magnet-pulled hearts stop mid-way once health is full).
  Built: `PickupDropper` (scene, pooled per kind, user-tuned to max 3 on floor) + `Pickup` (spin, bob, pulse, flies in from 2 m).
  - [DECIDED 2026-12-05] Magnets + hearts **despawn after 60 s** on the floor if not picked up
    (`magnetLifetime` / `heartLifetime` in PickupSettings, 0 = never). [PROPOSAL] blink the last 3 s
    (`despawnBlinkTime`); clock runs in game time and pauses while the pickup flies to the player. Chests stay.
- [PROPOSAL] XP needed per level: `xpToNext = 5 + 10 * (level - 1)` (tune later).
- On level up: game pauses, panel shows 3 random offers. Rules in `Weapons.md`.

## 7b. Relics  [DECIDED 2026-12-01]

- Passive items, no limit per run. Dropped by **elite enemies** in a relic chest (see `Enemies.md` 4.6).
- Chest pickup pauses the game and opens a hell slot machine (user 2026-12-06): click the machine to spin; relic
  icons (no text) rush right -> left, slow down, land between the centre fangs. Name + effect then show under the
  machine; click claims. Click during the spin skips. Landing glow = relic rarity colour.
- **One of each relic per run** [DECIDED]: a chest never lands on a relic you hold.
- **Multicast Madness** (Legendary): pick a weapon (cards), it casts its attack twice. Repeat cast = 50% damage.
- **Grimoire of Forbidden Knowledge** (Epic): +5% total weapon damage per 100 kills after pickup, max +25%.
- **Unlimited Potential** (Rare): +10% EXP. **Enhanced Weaponry** (Legendary): +1 projectile on every weapon.
- **Boots of Swiftness** (Rare): +25% move speed. **Lucky Devil** (Epic): higher rarity level-up cards more often.
  **Vitality's Embrace** (Rare): regenerates 0.5 HP per second. **Gilded Fortune** (Rare): +25% gold gain
  (user 2026-12-06).
- **Mark of the Abyss** (Epic) [DECIDED 2026-12-06]: every weapon hit has a **5% chance** to make the hit enemy
  explode with the **Brimstone Bloater blast** (same look + sound). Hurts enemies within 4 m, the hit one included
  (60% of its max HP, min 40; bosses + elites use the min). Blast damage never rolls another blast. (Was: every
  5 s the next kill explodes, eye above the player while charged.)
- No relic left to find: chest gives a Legendary upgrade pick instead. HUD lists held relics under the weapon slots.
- Data: `RelicData` assets + `RelicSettings` (pool, elites, reel) in `ScriptableObjects/Relics`.

## 7c. Artifacts  [DECIDED 2026-12-02]

- Player stat boosts from level-up. Every level-up shows a **4th card** (rightmost) with one artifact.
- Hold **max 4** different artifacts. Slot free -> card can be a new artifact or an upgrade of a held one.
  All 4 slots used -> only upgrades of held artifacts.
- First pick = level 1. Each artifact can be **upgraded 5 times** (max level 6 = +18%). Creation: 1 upgrade (max +2).
- **No rarity.** Flat value per level. Card + HUD use one artifact colour (`ArtifactSettings.cardColor`).
- Nothing left to offer (4 held, all max) -> a 4th weapon card instead: a level-up always shows 4 cards
  (user 2026-12-06).
- Artifacts, per level: **Ruin** +3% damage, **Knowledge** +3% EXP, **Expansion** +3% size, **Agility** +3% fire
  rate, **Vitality** +3% max HP (extra max HP also heals), **Creation** +1 projectile on every weapon, **Slaying** +3%
  damage vs bosses and elites, **Haste** +3% projectile flight speed, **Force** +10% knockback (user 2026-12-05,
  size [PROPOSAL]; only the Pentagram + Grimoire have knockback), **Eternity** +5% duration (user 2026-12-05, size [PROPOSAL]; offered new only while a held weapon
  has a duration, i.e. the Cursed Grimoire).
- Global bonuses stack with relics and weapon upgrades. They are applied at fire time and can go past upgrade caps.
- HUD: 4 artifact slots right under the 4 weapon slots (Megabonk-style 4 x 2 grid), same frame style as weapons.
  Label "Ruin  Lv 3", frame in artifact colour; max level = "Ruin  MAX", gold frame. Empty slot = "Empty".
  Relic list sits below both rows.
- Data: `ArtifactData` assets + `ArtifactSettings` (pool, max held, colour) in `ScriptableObjects/Artifacts`.

## 7d. Gold coins  [DECIDED 2026-12-04]

- Every kill drops coins on top of its XP: Imp 1, Bloater 2, Wax Abbess 2, Hellknight 5, Archfiend 300
  (`EnemyData.coinValue`).
- Coins: gold, shiny, dark shading, spin around themselves, XP-soul sized. Picked up like XP; magnet pulls them.
- HUD: pixel-art coin icon + count, right of the HP bar. Per run. [OPEN] what coins buy (shop, unlocks).

## 8. Game over + restart

- [DECIDED] Game runs until player dies. No win condition. No time limit.
- [PROPOSAL] Game Over panel: time survived, kills, level reached, weapons held. Buttons: Restart, Quit.
- [STRETCH] Local best time saved (PlayerPrefs).

## 9. Difficulty over time  [DECIDED]

- The longer player lives: enemies spawn more often + deal more damage.
- Endless ("infinite scalability"). Formulas + perf caps in `Spawning_Scaling.md`.
- Demon roster: 3 types + boss every 5 min (stronger each time) + Hellknight after first boss kill. See `Enemies.md`.
- Every boss kill: raise one held weapon's rarity one tier. All Legendary -> every weapon upgraded.

## 10. Art direction  [DECIDED: gothic cathedral]

- Setting: interior of large gothic cathedral. Nave, aisles, pillars, pews, altar, crypt grates.
- Palette: cold grey/blue stone, warm candle orange, deep red accents, coloured stained-glass light.
- Lighting: dim ambient, moonlight beams (directional/spot) through windows, candle point lights, baked GI for static stone.
- Readability: enemies + projectiles must pop vs dark floor -> rim light / emissive edges / outline shader.
- Player character [DECIDED 2026-12-02, replaces toon look]: low-poly reaper, Megabonk-like. Floats slightly, no
  legs (ragged robe hem). Black robe + crimson accents, gold buckle, black void face with glowing red eyes, tattered
  cape, glowing claw tips with pixel sparks. Holds the scythe with both hands, diagonal across the front, blade
  out to his right: scythe never hides the face. Toon version kept as backup (`Art/Characters/Reaper_ToonBackup`).
- Map [DECIDED 2026-12-02]: 147 x 147 m stone floor (6x the first 60 x 60 m area), walled on all 4 sides. Walls 13 m
  high: rose window per side, lancet pairs + oculi, 24 big pixel-art religious portraits (6 designs). Near walls
  (south, west) fade around the player. 31 gothic pillars as obstacles. Menu Tools/Survivors/Build Cathedral Walls.
- Level built with ProBuilder (course requirement). Pews + pillars = obstacles for NavMesh.
- Asset sources: ProBuilder blockout, free Asset Store packs, or Unity AI asset generation (package installed). Decide in M6.

## 11. UI (HUD)

- HP bar (near player or top-left), XP bar (top), timer (top center), kill count, level.
- [DECIDED 2026-12-03] Under the HP bar: 4 weapon slots + 4 artifact slots as framed 128 px grim pixel-art icons
  (rarity glow, "+2" / "Lv 3" badge). Level-up cards + relic chest show the item icon. Held relics = icon row
  (no text) at the bottom middle of the screen.
- [DECIDED 2026-12-04] Right of the HP bar: pixel-art coin icon + coins held.
- Level-up panel: 3 cards (name, icon, rarity colour, stats).
- Game Over panel.
- [DECIDED] (user 2026-12-05, user sketch) Pause menu on **Escape** (gamepad Start), Escape again = continue. Game
  freezes. Layout: run timer top centre; left = 4 weapon slots, 4 artifact slots, 4 x 3 relic grid; centre =
  Continue / Restart / Quit; right = per held weapon its icon + **total damage** + **average DPS**. No headings
  (user). [DECIDED] (user 2026-12-05, round 2) every item box the same size (weapons, artifacts, relics, table
  icons); health bar stays visible, dimmed by the veil; damage table spans from the top of Continue to the bottom of
  Quit; buttons + damage plates + table frame = grim cracked grey stone with skulls (pixel art in code).
  [DECIDED] (user 2026-12-05, round 3) relics: no boxes, just the icons on a slight dark disc (like the in-game relic
  row), icons a tiny bit smaller than the weapon / artifact boxes (96 / 104 px) and in their columns, same 4-column grid, no limit: the grid grows with the relics held (scales down to stay on screen).
  [DECIDED] (user 2026-12-05) Hover any weapon, artifact or relic in the menu = small tooltip: name, short line,
  what it does.
  [PROPOSAL] Rest of the gameplay HUD hidden while open, music muffled (same low-pass as level-up), stats shown as
  "4,321 dmg" / "38.2 DPS" (damage = HP actually removed, overkill not counted; DPS = damage / time since pickup,
  paused time not counted). Not openable during level-up, relic chest, boss reward or game over.

## 12. Audio  [STRETCH]

- Organ / choir ambience, bell toll on new wave, hit + pickup SFX.
