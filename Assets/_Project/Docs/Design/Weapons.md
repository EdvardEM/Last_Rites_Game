# Weapons

Status: draft v0.1 — 2026-11-30

## 1. Fixed rules  [DECIDED]

- All weapons ranged. Shoot projectiles. Damage + projectile speed vary per weapon.
- Player holds max **3 weapons**.
- Player starts with **Scythe** (unique to starting character). Scythe sits in slot 1 and can **never be replaced**.
- New weapons offered at random on level-up, in different **rarity tiers**.
- **Player aims with mouse. Weapons fire automatically.** Player only aims, never presses fire.
- All 3 slots full -> level-up offers **only stat upgrades** for held weapons.
- **Exception — first boss drop:** Legendary weapon. Player may replace one held weapon with it (slot 2 or 3, never scythe).
- Later boss drops = big stat upgrades, no new weapons.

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
| `knockback` | Force applied to enemy rigidbody on hit. |
| `targeting` | Aim direction (default) / lob to cursor point / launch at aim then home / radial (ignores aim). |

## 3. Rarity tiers  [PROPOSAL]

Same weapon can roll at different rarity. Higher rarity = stat multiplier + colour.

| Tier | Colour | Base drop weight | Stat multiplier |
|---|---|---|---|
| Common | Grey | 60 | x1.00 |
| Rare | Blue | 28 | x1.25 |
| Epic | Purple | 10 | x1.50 |
| Legendary | Gold | 2 | x2.00 + bonus effect |

- Multiplier hits `damage` (and maybe `projectileCount` / `cooldown` at Epic+).
- [PROPOSAL] Rare+ weights rise slowly with player level -> late game feels stronger.

## 4. Level-up offers

- Show 3 cards. No duplicate card in same offer.
- [DECIDED] Slot 1 = Scythe, locked forever. So only slots 2 + 3 take new weapons.
- [DECIDED] Slots full (3/3) -> **only upgrade cards** for held weapons. No new weapons, no replacing.
- [PROPOSAL] Slots free -> mix: at least 2 of 3 cards = new weapon (random weapon + random rarity), rest = upgrade for held weapon.
  Lets scythe grow early too.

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

- Upgrades stack forever -> fits endless scaling.
- Caps so game stays playable: cooldown min 0.15 s, projectile count max 12. Damage uncapped.
- Boss drops (first = Legendary weapon w/ replace, later = big upgrades): full rules in `Enemies.md` 4.4.
- [STRETCH] Reroll button (1 per run).

## 5. Starting weapon — Scythe  [DECIDED: shoots projectiles, slot 1, never replaced]

[PROPOSAL] details:
- Name: "Reaper's Scythe" (TBD).
- Auto-fires crescent-shaped slash wave toward mouse cursor.
- Medium speed, medium damage, pierce 2, short range (~8 m).
- Visual: pale blue spectral crescent, trail renderer, slight fade.
- Upgrade path: more crescents (fan spread), wider arc, higher pierce.

## 6. Weapon pool ideas  [PROPOSAL — pick 4-6 for scope]

All original, gothic themed, all ranged:

| Weapon | Behaviour | Speed | Damage |
|---|---|---|---|
| Reliquary Crossbow | Single fast bolt toward cursor. | Very fast | Medium |
| Stained-Glass Shards | Shotgun spread of 5 shards toward cursor. | Fast | Low each |
| Censer Bomb | Lobbed arc onto cursor point, explodes in incense AoE cloud. | Slow | High (AoE) |
| Candle Wisps | Launch toward cursor, then home on nearest enemy. | Medium | Low |
| Bell of Vespers | Expanding shockwave ring around player. Ignores aim. Knockback. | Medium | Low |
| Blood Chalice | Big slow orb toward cursor, pierces everything. | Very slow | Very high |

Spread of speed/damage = clear trade-offs (fast + weak vs slow + strong).

## 7. Tech notes

- Projectiles from object pool (`UnityEngine.Pool.ObjectPool<T>`). Never Instantiate/Destroy per shot.
- Hit detection: trigger colliders + kinematic rigidbody on projectile, or `Physics.SphereCast` per frame for fast bolts (avoid tunnelling).
- Mouse aim: ray from camera through cursor (`Camera.ScreenPointToRay`) hits ground plane at player height (`Plane.Raycast`). Aim dir = hit point - player pos, flattened. Covers raycast requirement.
- Gamepad [PROPOSAL]: right stick sets aim direction.
- Homing (Candle Wisps): `Physics.OverlapSphereNonAlloc` on Enemy layer to find nearest target.
