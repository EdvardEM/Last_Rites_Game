# Course Requirements -> Game Features

Source: course slide "Mini-Project — Examples of parts of the mini-project that you can utilize".
Not all mandatory. Target: cover most with features game needs anyway.

| # | Course item | Our feature | Status |
|---|---|---|---|
| 1 | Interactive camera (moved by input or attached to player) | Isometric camera follows player. Mouse wheel zoom. | Done (M1) |
| 2 | Character/objects moved directly by input | Reaper moves with WASD / left stick. | Done (M1) |
| 3 | Objects interacted with indirectly (collect, push, shoot...) | Collect XP gems by touch. Shoot enemies with projectiles. Knockback. [STRETCH] breakable candelabras/pews. | Done (M3) |
| 4 | Script-controlled objects (move, chase, change size/behaviour) | Imps chase. Bloaters swell + explode. Casters keep distance + shoot. Hellknights charge. Boss attack patterns. Spawner unlocks types over time. Homing Candle Wisps steer to nearest enemy. Censer Bomb arcs, lands, turns into damage cloud. | Started (M2: Imp chase, M4: homing + lob projectiles, M5: Bloater fuse/swell/explode + chain, Caster walk-in + telegraph + shoot, Archfiend boss attack state machine + timed spawns, Hellknight telegraph + charge + stomp, post-boss type unlock; elite director spawns scaled glowing elites on a timer, relic chest slot-machine reel) |
| 5 | Materials, directional/point/spot lights, GI / baked lights | Stone, metal, emissive stained-glass materials. Moonlight directional + window spots + candle points. Baked GI on static cathedral. | Started (M5: flickering point lights on fireballs + explosions, HDR additive materials + Bloom; look pass: normal-mapped stone floor material, cool key light, flat ambient) |
| 6 | Physics: rigidbodies, raycasts, forces, collisions | Mouse aim = camera ray onto floor plane. Projectiles = swept OverlapCapsule vs enemy triggers + wall raycast. Contact = OverlapSphere. Homing target search + Censer blast = OverlapSphere (M4). Explosions = OverlapSphere + AddExplosionForce (rigidbodies, M5). Caster line-of-sight raycast. | Started (M2-M3: aim ray, overlap queries, triggers) |
| 7 | NavMesh path finding | Enemies path around pillars + pews via NavMeshAgent. | Started (M2: Imps path around pillars; pews in M6) |
| 8 | Level via ProBuilder or Terrain Tools | Cathedral built in ProBuilder. | Planned |
| 9 | Animations, ragdolls, IK | Enemy walk/attack + player animations. Scythe swing. [STRETCH] ragdoll on enemy death. | Started (reaper player: Idle + Walk AnimationClips, Animator Controller with 1D blend tree on speed; scythe swing on an additive Animator layer) |
| 10 | Particle system / noise + randomness for procedural gen | Candle flames, dust in light beams, explosion + fireball VFX, hit + death VFX. Random spawn points + weapon offers + weighted rarity rolls (M4). Procedural crescent mesh for scythe slash. Trail renderer on Candle Wisps (M4). [STRETCH] random prop scatter. | Started (M3: procedural mesh, random spawns + offers; M5: explosion particle burst + light flash, fireball particles with procedurally generated flipbook texture + noise turbulence; look pass: tileable stone floor albedo + normal baked from periodic noise by an editor tool; procedural gothic pillar meshes with noise displacement; baked fog noise; blood droplet particles with gravity, plane collision and splat sub-emitter) |
| 11 | Shader changing look/shape, camera post shader, or instancing many objects | Shader Graph hit flash + death dissolve. Low-HP vignette (post). [STRETCH] GPU-instanced XP gems. | Started (look pass: camera post stack = ACES, red shadow grade, hue curves, vignette; custom HLSL `Survivors/VoidFog` shader = scrolling noise + soft depth fade; UI shader `Survivors/UI/BloodBar` = animated blood health bar; `Survivors/BloodSlash` = flowing blood scythe slash) |

Coverage goal: all 11 touched, items 1-8 + 10 solid, 9 + 11 at least basic.
