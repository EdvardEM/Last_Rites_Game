# Weapons

Status: v0.2 — 2026-11-30 (M4 built)

## 1. Fixed rules  [DECIDED]

- All weapons ranged. Shoot projectiles. Damage + projectile speed vary per weapon.
- Player holds max **4 weapons** [DECIDED 2026-12-01, was 3].
- Player starts with **Scythe** (unique to starting character). Scythe sits in slot 1 and can **never be replaced**.
- New weapons offered at random on level-up, in different **rarity tiers**.
- **Player aims with mouse. Weapons fire automatically.** Player only aims, never presses fire.
- All 4 slots full -> level-up offers **only stat upgrades** for held weapons.
- **Unholy Pentagram** [DECIDED 2026-12-02]: aura sigil under the player (radius 2.4 m x size; user-tuned size 1.5), ticks 8 dmg on
  every enemy inside every 0.5 s (user-tuned, was 1 s). Fire-rate upgrades = faster ticks, size = bigger circle. Prefab `Pentagram` (`AuraProjectile`).
- **Cursed Grimoire** [DECIDED 2026-12-02]: 2 books orbit the player (3 m) for 5 s (user-tuned, was 3), then rest 3 s; speed 10 m/s (user-tuned). 12 dmg per touch,
  0.5 s re-hit per enemy. Fire-rate upgrades shorten the rest only. Prefab `CursedBook` (`OrbitProjectile`).
- Boss drop (every Archfiend kill) = raise one held weapon's rarity one tier (scythe too). All Legendary -> upgrade every weapon. No new weapons.

## 2. Weapon stats (data per weapon)

Store each weapon as ScriptableObject (`WeaponData`). Fields:

| Stat | Meaning |
|---|---|
| `damage` | Damage per hit. |
| `projectileSpeed` | m/s. |
| `cooldown` | Seconds between volleys. |
| `projectileCount` | Projectiles per volley. |
| `spreadAngle` | Degrees between projectiles in volley. |
| `pierce` | Enemies hit before projectile dies (0 = first hit). |
| `lifetime` / `range` | Seconds or metres before despawn. |
| `size` | Projectile scale (hitbox + visual). |
| `knockback` | Push on hit, m/s at the start of the push (2026-12-05). Enemy slides back along the NavMesh over 0.2 s, slowing to 0 (distance = knockback x 0.1 m), and stops walking meanwhile. x (1 - knockback resist). |
| `duration` | Seconds the attack stays out (Cursed Grimoire books). The weapon cooldown starts after it. |
| `targeting` | Set by projectile prefab component: `Projectile` = straight at aim, `LobProjectile` = arc onto cursor point, `HomingProjectile` = launch at aim then home. Radial not built (Bell cut). |

## 3. Rarity tiers  [DECIDED 2026-11-30]

Same weapon can roll at different rarity. Higher rarity = stat multiplier + colour.

| Tier | Colour | Base drop weight | Stat multiplier |
|---|---|---|---|
| Common | Grey | 60 | x1.00 |
| Rare | Blue | 28 | x1.25 |
| Epic | Purple | 10 | x1.50 |
| Legendary | Gold | 2 | x2.00 + bonus effect |

- [DECIDED] Multiplier hits new weapon's base `damage` only.
- [DECIDED 2026-12-01] Level-up cards roll Common / Rare / Epic / Legendary at 57 / 28 / 10 / 5 (Legendary = 5% per card). [DECIDED] No bonus effect: x2 damage only.
- Data: `UpgradeSettings.rarityTiers` (colour, weight, damage multiplier).
- [PROPOSAL] Rare+ weights rise slowly with player level -> late game feels stronger. Not built.

## 4. Level-up offers

- Show 3 cards. No duplicate card in same offer.
- [DECIDED] Slot 1 = Scythe, locked forever. So only slots 2 + 3 take new weapons.
- [DECIDED] Slots full (4/4) -> **only upgrade cards** for held weapons. No new weapons, no replacing.
- [DECIDED] Slots free -> 2 of 3 cards = new weapon (random weapon + random rarity), 1 = upgrade for held weapon.
  Lets scythe grow early too. Pool runs dry or upgrades capped -> other kind fills the gap. Card order shuffled.
- No duplicate weapon: held weapons never offered again.
- Each card rolls own rarity. Card colour = rarity colour.

### 4.1 Upgrade cards  [PROPOSAL]

Card = held weapon + one stat + rarity. Rarity sets boost size.

| Stat | Common | Rare | Epic | Legendary |
|---|---|---|---|---|
| Damage | +10% | +20% | +35% | +60% |
| Fire rate (cooldown down) | -5% | -10% | -15% | -25% |
| Projectile speed | +10% | +20% | +30% | +50% |
| Size | +10% | +15% | +25% | +40% |
| Pierce | — | +1 | +1 | +2 |
| Projectile count | — | — | +1 | +2 |
| Knockback (user 2026-12-05) | +15% | +25% | +40% | +60% |
| Duration (user 2026-12-05) | +10% | +15% | +25% | +40% |

- [DECIDED] (user 2026-12-05) Knockback is upgradable on Unholy Pentagram + Cursed Grimoire; Duration on Cursed
  Grimoire. Sizes per rarity = [PROPOSAL].

- Upgrades stack forever -> fits endless scaling.
- Caps so game stays playable: cooldown min 0.15 s, projectile count max 12. Damage uncapped.
- Boss drops (rarity +1 on a picked weapon; all Legendary = upgrade every weapon): full rules in `Enemies.md` 4.4.
- [STRETCH] Reroll button (1 per run).

## 5. Starting weapon — Scythe  [DECIDED: shoots projectiles, slot 1, never replaced]

[PROPOSAL] details:
- Name: "Reaper's Scythe" (TBD).
- Auto-fires crescent-shaped slash wave toward mouse cursor.
- Medium speed, medium damage, pierce 2, short range (~8 m).
- Visual: pale blue spectral crescent, trail renderer, slight fade.
- Upgrade path: more crescents (fan spread), wider arc, higher pierce.

## 6. Weapon pool  [DECIDED: 5 built in M4, Bell cut]

All original, gothic themed, all ranged:

| Weapon | Behaviour | Speed | Damage |
|---|---|---|---|
| Reliquary Crossbow | Single fast bolt toward cursor. | Very fast | Medium |
| Stained-Glass Shards | Shotgun spread of 5 shards toward cursor. REMOVED from the pool (user 2026-12-06, assets kept). | Fast | Low each |
| Censer Bomb | Lobbed arc onto cursor point, explodes in incense AoE cloud. REMOVED from the pool (user 2026-12-06, assets kept). | Slow | High (AoE) |
| Candle Wisps | Launch toward cursor, then home on nearest enemy. | Medium | Low |
| ~~Bell of Vespers~~ | Cut (user, M4). | — | — |
| Blood Chalice | Big slow orb toward cursor, pierces everything. | Very slow | Very high |

Built base stats (`ScriptableObjects/Weapons/*.asset`), **user-tuned 2026-12-01** (see DecisionLog):

| Weapon | Dmg | Speed | Cooldown | Count | Spread | Pierce | Range | Size | Knock | No upgrade |
|---|---|---|---|---|---|---|---|---|---|---|
| Scythe | 15 | 15 | 1.0 | 1 | 15 | 4 | 10 | 1.5 | 3 | — |
| Crossbow | 14 | 30 | 0.3 | 1 | 6 | 0 | 16 | 1 | 2 | — |
| Shards | 8 | 18 | 1.0 | 5 | 9 | 0 | 9 | 1 | 1 | — |
| Wisps | 10 | 14 | 1.5 | 4 | 30 | 0 | 14 | 1 | 0.5 | — |
| Censer | 20 burst + 25%/0.5 s cloud (1.5 s) | 10 | 2.4 | 1 | 20 | — | 9 | 1 (2 m blast) | 4 | Pierce |
| Chalice | 30 | 6 | 2.0 | 1 | 25 | 999 | 12 | 2 | 2 | Pierce |

Knock = m/s at push start: x 0.1 m pushed. [DECIDED] (user 2026-12-05) **Only Unholy Pentagram + Cursed Grimoire
have knockback** (3 each = 0.3 m: per tick / per book hit, pushed outward). All other weapons: knockback **0** and no
Knockback upgrade (Knock column above = old values, now 0).

Spread of speed/damage = clear trade-offs (fast + weak vs slow + strong).

Candle Wisps look (user 2026-12-03): fire shaped like ghost faces (particles, soul-sand inspired, own art), small
face flames shed behind, black aura trail. Tech: `CandleWispGenerator` (see CLAUDE.md Tech).
[DECIDED] (user 2026-12-06) Fire is **blue** (azure palette, was amber/red); everything else unchanged.
[DECIDED] (user 2026-12-06) Homing **locks on**: once an enemy is in seek range (9 m, after the 0.2 s straight
launch) the wisp targets it instantly and flies straight at it, no turn limit, no target switching until it dies
or is hit. Old 300 deg/s turn limit = 2.7 m turning circle at 14 m/s, so wisps circled close enemies.

Cursed Grimoire look (user 2026-12-03): detailed old, ruined, cracked evil book with an eye in the middle of the
cover; foggy black + purple orbit trail. Tech: `GrimoireModelGenerator` (see CLAUDE.md Tech).

Unholy Pentagram look (user 2026-12-03): sigil of purple transparent fog (evil, unholy, easy on the eyes, map stays
readable); each damage tick shoots fog from the centre to the rim. Tech: `PentagramFogGenerator` (see CLAUDE.md Tech).

Reliquary Crossbow look (user 2026-12-03): modelled blessed arrow (gold head + cross guard, ivory fletching) in a
soft golden holy aura, cross glint at the head, small golden trail. Tech: `HolyBoltGenerator` (see CLAUDE.md Tech).

Blood Chalice look (user 2026-12-03): ball of blood rolling on the floor, sloshing + spinning fluid, magic glow,
fading blood smear on the floor, splash at the end. Tech: `BloodOrbRoller` (see CLAUDE.md Tech).

## 7. Tech notes

- Projectiles from object pool (`UnityEngine.Pool.ObjectPool<T>`). Never Instantiate/Destroy per shot.
- Hit detection: trigger colliders + kinematic rigidbody on projectile, or `Physics.SphereCast` per frame for fast bolts (avoid tunnelling).
- Mouse aim: ray from camera through cursor (`Camera.ScreenPointToRay`) hits ground plane at player height (`Plane.Raycast`). Aim dir = hit point - player pos, flattened. Covers raycast requirement.
- Gamepad [PROPOSAL]: right stick sets aim direction.
- Homing (Candle Wisps): `Physics.OverlapSphereNonAlloc` on Enemy layer to find nearest target.
