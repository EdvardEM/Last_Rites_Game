# Spawning + Endless Scaling

Status: v0.2 — 2026-11-30 (waves + scaling built, M5 step 1)

## 1. Goals  [DECIDED]

- Waves of enemies. Endless.
- Longer survival -> faster spawns + more enemy damage.
- "Infinite scalability" = difficulty never stops growing.

## 2. Wave model  [DECIDED 2026-11-30, built]

- Wave every `waveInterval` seconds (start 20 s). "Wave N" banner fades out (HUD). Bell toll SFX later (audio = [STRETCH]).
- Wave enemies spawn over several frames (`waveSpawnsPerFrame` 8) -> no one-frame spike.
- Each wave = burst of `waveSize` enemies + steady trickle between waves.
- Spawn point: random point on ring around player, radius just outside camera view (~18-22 m).
- Snap point to floor with `NavMesh.SamplePosition`. Reject points inside walls / too close to player.
- [STRETCH] Special waves: "encircle" (full ring), "rush" (all Runners), boss wave.

## 3. Difficulty formulas  [DECIDED 2026-11-30, built — tune in playtest]

`t` = minutes survived.

| Value | Formula | Example t=0 / 5 / 10 / 20 |
|---|---|---|
| Enemy damage mult | `1 + 0.15 * t` ([OPEN] asset set to 0 by user 2026-12-01: no damage growth) | 1.0 / 1.75 / 2.5 / 4.0 |
| Enemy HP mult | `1 + 0.20 * t` | 1.0 / 2.0 / 3.0 / 5.0 |
| Wave size | `5 + 2 * t` | 5 / 15 / 25 / 45 |
| Trickle spawns per sec | `1 * 1.12^t` [DECIDED: base 1/s] | 1.0 / 1.76 / 3.1 / 9.6 |
| Wave interval (s) | `max(8, 20 - 0.6 * t)` | 20 / 17 / 14 / 8 |

- Linear growth for damage/HP = readable. Exponential trickle = late-game pressure.
- Built as formula parameters in `DifficultySettings` SO (no AnimationCurve) -> tune in Inspector, no code change, infinite by design.
- Run clock = `GameManager.ElapsedTime`. Scaled HP / damage set at spawn (enemy keeps them).
- Type mix: `EnemyData.firstAppearMinute` + `spawnWeight` curve (x = minutes). Weighted pick each spawn.

## 4. Performance ceiling  [PROPOSAL]

Endless spawn rate vs fixed hardware. Rules:

- `maxAliveEnemies` cap (start 250, measure, adjust). M2 measure: 250 Imps ~3.5 ms main-thread CPU in editor -> room to raise later.
- At cap: stop adding count, keep scaling HP + damage instead. Difficulty still infinite, CPU load bounded.
- [DECIDED, built] Far enemies (> 30 m, `recycleDistance`) jump back to spawn ring near player, keep HP. Check rides on staggered re-path timer.
- Object pools for enemies, projectiles, XP gems, VFX. [DECIDED] All pools prewarm at load (no Instantiate mid-play).
- [DECIDED] No physics step (Simulation Mode = Script). Physics = queries only, transforms synced once per frame.
- [DECIDED] XP gem floor cap 200. Past cap, new XP merges into one big gem (no XP lost).
- Profile with Unity Profiler at 5, 10, 20 min marks.

## 5. Run timeline + unlocks

Enemy details in `Enemies.md`. Times: boss + post-boss rule [DECIDED], rest [PROPOSAL].

| Time | Event |
|---|---|
| 0:00 | Imps only. |
| 1:00 | Brimstone Bloaters join. |
| 2:00 | Hexfire Casters join. |
| 4:50 | Boss warning: bell toll + banner. |
| 5:00 | **The Archfiend** (1st) spawns. Regular spawns drop to 50%. |
| 1st boss dies | Legendary weapon drop (may replace held weapon). Regular spawns back to 100%. **Hellknights** join waves. |
| 10:00, 15:00, ... | Archfiend returns, stronger each time. Drops big stat upgrades. |

Boss scaling + queue rule (never two bosses at once): `Enemies.md` 4.4.

## 6. Spawn weights  [PROPOSAL]

Built as `EnemyData.spawnWeight` curves **relative to Imp = 1** (Imp asset untouched). Bloater: 0.15 at 1:00, 0.31 at 2:00, 0.45 at 5:00 (= 20/65, 25/55 shares). Caster: 0.23 at 2:00, 0.36 at 5:00 (= 15/65, 20/55).

Share of each spawn (wave + trickle). Linear blend between columns.

| Type | 0:00 | 2:00 | 5:00 | After boss (+0 min) | After boss (+5 min) |
|---|---|---|---|---|---|
| Imp | 100% | 65% | 55% | 45% | 35% |
| Bloater | 0% | 20% | 25% | 20% | 20% |
| Caster | 0% | 15% | 20% | 20% | 20% |
| Hellknight | 0% | 0% | 0% | 15% | 25% |

- Hellknight weight keeps rising slowly after that, max 40%.
- First boss never killed -> Hellknight weight stays 0.
- Built: `EnemyData.requiresBossKill`. `BossDirector` calls `EnemySpawner.UnlockBossGatedTypes()` on the first kill and
  stores `BossKillMinute`. Gated curve x = minutes since that kill. Hellknight curve (0, 0.32) (5, 0.60) (15, 1.21), linear, clamped
  (vs Imp 1 + Bloater 0.45 + Caster 0.36 = 1.81 -> 15% / 25% / 40%). Other curves untouched, so post-boss Imp/Bloater/Caster
  shares come out 47/21/17% at +0 instead of 45/20/20% [PROPOSAL: close enough].
- While any boss alive: all regular spawns at 50%.
