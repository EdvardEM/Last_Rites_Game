# Enemies

Status: roster + names decided. Stats = proposal. More enemy talk planned with user. 2026-11-30

## 1. Fixed rules  [DECIDED]

- Theme: **demons**.
- **3 regular enemy types + 1 boss.** Plus a **4th type that spawns only after the first boss is killed** (stronger than the other 3).
- One regular type **shoots projectiles**.
- Roster uses **explosions** (user: "explosions are cool").
- Boss appears **every 5 minutes** (5:00, 10:00, 15:00, ...). **Stronger each time.**
- **Every boss kill**: pick one held weapon (scythe too) to raise **one rarity tier** (Common > Rare > Epic > Legendary; damage x1 / x1.25 / x1.5 / x2). All held weapons Legendary -> **every weapon gets a Legendary upgrade** instead. [DECIDED 2026-12-01, replaces Legendary weapon drop]
- Enemies spawn in waves, endless, chase player, deal contact damage.
- Enemy damage + spawn rate rise the longer player survives (see `Spawning_Scaling.md`).
- Names below: user approved.
- Visual style / model source: [OPEN] — user answers later.

## 2. Base behaviour  [PROPOSAL]

- Movement: NavMeshAgent chases player, paths around pillars + pews.
- Re-path on timer (0.2-0.5 s, staggered) not every frame -> perf.
- Separation: agent avoidance (low quality) or simple push-apart so crowds do not stack.
- Contact: trigger collider on enemy. Deals `contactDamage` to player (player i-frames limit hit rate).
- On hit: white flash (shader), small knockback.
- On death: dissolve shader or particles, drop XP gem, return to pool.
- All stats below = base values at minute 0. Runtime HP/damage = base x difficulty multipliers.

## 3. Roster overview

Names [DECIDED]. Numbers [PROPOSAL], tune in playtest.

| # | Name | Role | HP | Speed (m/s) | Contact dmg | XP | First appears |
|---|---|---|---|---|---|---|---|
| 1 | Imp | Swarmer (melee) | 20 [DECIDED: 2 scythe hits] | 4 [DECIDED] | 15 [DECIDED] | 1 | 0:00 |
| 2 | Brimstone Bloater | Exploder | 20 | 4.5 | — (explodes) | 2 | 1:00 (built) |
| 3 | Hexfire Caster | Ranged (shoots) | 15 | 3.0 | 4 | 2 | 2:00 (built) |
| B | The Archfiend | Boss | 1500 | 2.5 | 25 | 100 | 5:00, then every 5 min |
| 4 | Hellknight | Post-boss elite | 120 | 4.0 | 18 | 10 | After first boss dies |

## 4. Types in detail

### 4.1 Imp — swarmer
- Small fast-ish demon. Core of every wave. Comes in packs.
- Plain NavMesh chase. Contact damage only.
- Look [DECIDED 2026-12-02]: user's low-poly imp model, skinned + animated. **Crawls** on all fours (generated
  `Imp_Crawl` clip, trot gait), model's idle when standing still. Glowing eyes + horn rims.

### 4.2 Brimstone Bloater — exploder  [DECIDED: explosions]
- Swollen demon full of hellfire. Rushes player.
- Near player (< 2 m): fuse 0.8 s — swells, glows red, hiss SFX (telegraph so player can dodge).
- Then explodes: radius 3 m, 20 damage to player.
- Killed by player first: explodes instantly, damages enemies + knockback **and the player if in range** [DECIDED 2026-11-30]. Rewards killing it inside crowd, punishes killing it up close.
- Explosions chain-trigger nearby Bloaters.
- Built (M5): fused blast hurts player only (20 x run damage mult), no kill credit / XP.
  Killed-first or chained blast = player in range takes 20 x run damage mult (i-frames apply) +
  enemies take 12 x run HP mult [DECIDED: Imp needs **two blasts**], knockback 6, kill credit + XP.
  Every blast (fused or killed) sets off Bloaters in radius after 0.12 s.
  Fuse = stop, swell to 1.45x, pulsing red glow (property block only while fusing).
  [DECIDED] (user 2026-12-05) Fuse floor warning: red disc = exact blast radius (3 m; player hurt when the
  player's centre is inside at the blast), red fill grows from the centre and meets the border when the blast
  lands; border pulses faster near the end. Chain + kill blasts (no fuse) show no warning.
  Tuning on `BloaterEnemy` component of `Prefabs/Enemies/Bloater.prefab`.
- Blast look [DECIDED 2026-12-06]: real explosion, easy on the eyes (many at once): flash, billowing fireball,
  short upward fire jet, orange/red see-through pressure dome swelling out to the blast radius (user 2026-12-06), smoke,
  hot iron shards bouncing on the floor, sparks, scorch mark + embers on the floor
  for ~2.6 s. `BloaterExplosionGenerator` (menu Tools/Survivors/Build Bloater Explosion).
- Balance note: two-blast rule tested at 5:00 with 200 packed enemies (~30% Bloaters): 172 of 200 still died (dense packs take 2+ blasts each). Was 206 of 210 with one-blast rule. Blast to player = 35 dmg at 5:00.
- Look [DECIDED 2026-12-02]: **Hellfire Friar** — barrel-shaped demon monk, charred robe, three iron bands (rivets,
  spikes), ember tears + hot seams under the bands, small hood with ember eyes and a stitched-shut glowing mouth that
  leaks smoke, stubby horns, arms, hoof feet, small censer on a chain. Waddles; during the fuse leans back, trembles,
  throws arms up while cracks and mouth flare (emission x4). Model: `BloaterModelGenerator` (menu Tools/Survivors/Build
  Bloater), assets in `Art/Characters/Bloater`.
- Tech [DECIDED]: `Physics.OverlapSphere` + knockback through the NavMeshAgent (no `AddExplosionForce`: no physics step) + particle burst + short point-light flash.
  (2026-12-05: knockback = `agent.Move` push over 0.2 s + stagger, see `Weapons.md` 2; the old velocity add was steered away at once.)

### 4.3 Hexfire Caster — ranged  [DECIDED: one type shoots]
- Demon sorcerer. Walks in until 10 m from player, then holds. [DECIDED 2026-11-30] **Never backs off** (back-off removed by user).
- Line-of-sight raycast before firing (no shots through pillars).
- Telegraph 0.5 s (hands glow) -> fires slow fireball: 6 m/s, 8 damage, cooldown 3 s.
- Fireball dies on walls/pillars. Dodgeable by moving.
- [STRETCH] Player projectiles can destroy fireballs.
- Built (M5): walks in when > 10 m, holds when closer (no retreat), always faces player.
  Fires only with player <= 13 m and line of sight (Linecast on Environment). Fireball aims at player position at release.
  Fireball damage 8 x run damage mult, range 20 m. Tuning on `CasterEnemy` (prefab `Prefabs/Enemies/Caster.prefab`).
- Fireball visuals [DECIDED: particles, glow, animated particle]: `Prefabs/VFX/Fireball.prefab`.
  Core = particles with a procedural 4x4 fire flipbook (`VFX/Textures/T_FireFlipbook.png`, generated looping noise frames)
  playing per particle + spin + size pulse. Trail = world-space flame particles, noise turbulence, same flipbook.
  Glow = HDR additive materials + scene Bloom (threshold 1) + flickering point light. Core HDR (3, 1.4, 0.45), trail (1.8, 0.65, 0.18): halved after user found bloom too strong. Impact = small pooled explosion.
- Look [DECIDED 2026-12-02]: **Wax Abbess** — demonic nun of melted candle wax, black veil + scapular (chest to
  hem), iron crown of 5 candles + shoulder candles, melted face with ember eyes. Glides; during the
  telegraph raises her hands, leans back, grows a flame between the hands while all candles flare (emission x3).
  Fireball leaves from the hands. Model: `CasterModelGenerator` (menu Tools/Survivors/Build Caster), assets in
  `Art/Characters/Abbess`.
- Fireballs: `EnemyProjectile` pooled by scene `EnemyProjectilePool` (64, never grows; caster skips a shot when all busy).
  No collider, no layer: player hit = flat distance check, walls = raycast.

### 4.4 The Archfiend — boss  [DECIDED: every 5 min, stronger each time; kit + scaling approved 2026-11-30, built M5]

**Spawn**
- Every 5 min: 5:00, 10:00, 15:00, ...
- Warning 10 s before: screen banner "Archfiend comes!" (bell toll later, audio = [STRETCH]). Spawns at edge of spawn ring.
- Regular spawns drop to 50% while boss alive.
- [DECIDED] Boss still alive at next 5-min mark -> next boss waits, spawns 30 s after current one dies. Never two bosses at once.

**Base kit** [DECIDED]
- Big (prefab root x1.5 since 2026-12-05: ~7.5 m wings up), slow, tanky. Boss HP bar top of screen, name above it with appearance number ("Archfiend I", "Archfiend II", ...; user
  2026-12-06, first was "The Archfiend"). Bar stays visible in the pause menu, over the veil, under the menu timer.
- **Hellfire Nova** — ring of 12 fireballs outward, every 6 s.
- **Ground Slam** — red circle telegraph 1.2 s, then explosion radius 5 m.
- **Summon** — at 50% HP calls 6 Imps.
- Built numbers [PROPOSAL, tune]: HP 1500, speed 2.5, contact 25, XP 100, knockback resist 90%.
  Nova: 0.6 s wind-up (eyes glow), fireballs 6 m/s, 10 dmg, 22 m. Slam: chosen when player <= 8 m, cooldown 5 s,
  red disc on the player's spot fills over 1.2 s, 30 dmg in 5 m. One attack at a time; boss stops while attacking.
  Tuning on `ArchfiendEnemy` (`Prefabs/Enemies/Archfiend.prefab`), base stats in `ScriptableObjects/Enemies/Archfiend.asset`.
- Balance note: damage scaling stacks (run mult x 1.25^(n-1)). Archfiend II at 10:45 has contact damage 82 vs player HP 100.

**Look + animation** [DECIDED by user 2026-12-02, built; details = PROPOSAL]
- Red demon, ~4.2 m to the horn tips, hunched. Two big black horns. Shining red eyes, fire particles pour out of both.
  Bat wings. Buff arms, long black claws. Small red veins over the whole body pulse (heartbeat, rising up the body).
  Hole straight through the chest (burning rim, see-through). Long spaded tail. Menu Tools/Survivors/Build Archfiend.
- Walk: slow, heavy. Each foot lifts high and slams down; the boss lunges mid-step and nearly stops on the slam
  (speed x (1 - 0.8 cos), same 2.5 m/s average, user 2026-12-02). Every footfall: dust ring + small camera shake.
- Ground Slam [DECIDED order, user 2026-12-02]: raises the right leg (0.6 s, `stompWindup`), STOMPS (dust, big shake),
  `Boss_stomp.wav` plays as the foot lands (user 2026-12-03),
  the red circle appears on the player's spot and fills 1.2 s, then **lava erupts** in it (cracks, fire geysers,
  lava blobs, orange flash, shake) and deals the slam damage. Attack is 0.6 s longer than before; dodge window same.
- Hellfire Nova: arches his back, stares up at the sky, jaw wide, arms spread wide, jitters back and forth; eyes flare
  and burst fire; the ring fires at the peak, the scream pose holds ~0.6 s after. Scream sound = `Boss_death.wav`
  (`GameSounds.archfiendScream`, user 2026-12-03).

**Gets stronger each appearance** [DECIDED] (`n` = appearance number, 1, 2, 3, ...)
- HP: base x difficulty HP mult x `1.5^(n-1)`.
- Damage: base x difficulty dmg mult x `1.25^(n-1)`.
- Attack cooldowns: -10% per appearance (floor 50% of base).
- New tricks: n=2 summons Bloaters instead of Imps. n=3+ Nova fires 2 rings. n=4+ summons Hellknights (built: 3 Hellknights, `summonLate` on `ArchfiendEnemy`) [PROPOSAL: count 3].

**Drops**
- [DECIDED 2026-12-01] Every appearance: reward cards open on kill (pause). One card per held weapon below Legendary
  (scythe included), pick one: its rarity goes up one tier, damage rescaled to the new tier multiplier.
- [DECIDED] Every held weapon Legendary -> every weapon gets an upgrade. [PROPOSAL] one random Legendary stat upgrade per
  weapon, shown as cards, any click applies all. (Old rule, removed: first boss = Legendary weapon swap / decline.)

### 4.5 Hellknight — post-boss elite  [DECIDED: spawns after first boss kill, stronger]
- Armoured demon knight. Strongest regular type.
- Knockback resist 80%.
- Charge: player within 7 m -> stops 0.6 s (telegraph, red glow) -> dash 12 m/s for 1 s. Hit = 25 damage.
- [DECIDED] (user 2026-12-05) The dash is the Hellknight's only attack. No fire stomp / explosion at the end.
- Joins normal waves once first boss is dead. Share of spawns rises over time.
- First boss never killed -> Hellknights never spawn.
- Look [DECIDED 2026-12-02]: evil knight in full silver armour, closed beaked helm, one bright red glowing eye in the
  visor slit with a small rising spark trail, long pointed blood lance. Black horns + spikes, crimson cape. Charge-up:
  lance in both hands, hunches forward, eye flashes brighter for a split second (x5, 0.15 s) at the start. Model:
  `HellknightModelGenerator` (menu Tools/Survivors/Build Hellknight), assets in `Art/Characters/Hellknight`.
  [OPEN] old red body glow during the charge still on (see DecisionLog).
- Sound [DECIDED 2026-12-02]: `Hellknight_charge.wav` plays at every charge-up (telegraph start), cut if it dies mid-charge.
- Built (M5): `HellknightEnemy : Enemy`, prefab `Prefabs/Enemies/Hellknight.prefab` (model: see Look above),
  stats `ScriptableObjects/Enemies/Hellknight.asset` (HP 120, speed 4, contact 18, XP 10, knockback resist 0.8, prewarm 120).
  Charge: 1 s grace after spawn, then player <= 7 m and cooldown done -> stop + pulsing HDR red glow 0.6 s.
  Aim follows the player for the first 70% of the telegraph, then locks (dodge window).
  Dash 12 m/s via `agent.Move` (walls + pillars stop it -> dash ends at once). Dash hit = 25 x run damage mult, once per charge
  (`ContactDamage` returns dash damage while dashing, so contact sensor + i-frames never swallow it).
- [PROPOSAL, built] Dash length = distance to player's spot at aim lock + 1 m overshoot (max 12 m = 12 m/s x 1 s).
  (Was added so the old fire stomp landed on the player's spot; kept: the dash runs through where the player stood.)
  (2026-12-05: length is now really locked at aim lock, it was measured at dash start, ~0.18 s later; also cut where
  the NavMesh ends, like `agent.Move`.)
- [DECIDED] (user 2026-12-05) Charge floor warning = expanding red line: lane from the knight to the dash end, red
  fill runs along it over the 0.6 s wind-up and reaches the end as the dash starts. Lane half-width = where the dash
  hits the player's centre: max(`dashHitRadius` 1.1, player hurtbox 0.8 + knight body 0.5 x 1.15) = 1.375 m (elite scale
  widens it). During the dash the lane behind the knight clears. Lane follows the aim, freezes at aim lock.
  No end circle (user 2026-12-05).
- After the dash: 0.5 s recover (stands still), charge cooldown 3 s. Tuning on `HellknightEnemy` component of the prefab.
- Removed (user 2026-12-05): fire stomp (was [PROPOSAL]: 15 x run damage mult in 2 m + explosion VFX at the dash end).
- MCP-tested: 0 of 200 spawns before boss kill. After kill: 15.6% / 24.5% / 41.3% of spawns at +0 / +5 / +20 min.
  Standing player: telegraph 0.6 s, dash 12 m/s, hit 25, stops 1 m past player, then contact 18.
  (Stomp results from that test are void: stomp removed 2026-12-05.) Archfiend IV at 50% HP summons 3 Hellknights.
  Not tested: dash into pillar, 100 knights perf, hand-played feel.

### 4.6 Elites  [DECIDED 2026-12-01: elites drop relic chests; numbers = PROPOSAL]

- `EliteDirector` (scene) spawns one elite from 1:30, then every 75 s +- 15 s (max 3 alive). Type = Imp / Caster /
  Hellknight by current spawn weight (gating respected). Ignores the alive cap.
- HP x6 and contact damage x1.25 on top of run scaling, size x1.35, gold-tinted glowing materials (shared variants,
  SRP Batcher safe) + a warm point light that follows it.
- Death drops a relic chest (`PickupDropper.DropChest`). Normal XP drop too.

## 5. Open questions  [OPEN]

- Q7: visuals — primitives/low-poly, Asset Store, or AI-generated? User answers later, along with more enemy talk.

## 6. Data layout  [PROPOSAL]

- `EnemyData` ScriptableObject: `prefab`, `maxHP`, `moveSpeed`, `contactDamage`, `xpDrop`,
  `knockbackResist`, `firstAppearMinute`, `spawnWeight`, `requiresBossKill` (bool, Hellknight).
- `BossData`: spawn interval (300 s), per-appearance HP/damage growth, cooldown reduction + floor,
  attack unlocks by appearance, drop rule (rarity +1 on a picked weapon; all Legendary -> upgrade on every weapon).
- Enemy fireballs = own pool (`EnemyProjectile`), separate layer from player projectiles.
