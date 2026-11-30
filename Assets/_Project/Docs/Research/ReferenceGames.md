# Reference Games + Research

Researched: 2026-11-30

## 1. Survivors-likes (gameplay refs)

| Game | View | Engine | Borrow |
|---|---|---|---|
| Vampire Survivors (poncle, 2022) | 2D top-down | — | Genre base: auto-attacks, XP gems, level-up choice cards, endless pressure, timer as score. |
| Halls of Torment (Chasing Carrots) | Isometric, pre-rendered retro art | — | Closest tone match: dark gothic, Diablo-like mood. Shows dark palette can still read clearly. |
| Death Must Die | Isometric | — | Dark fantasy afterlife setting. Fast pace. Rarity-tiered blessings/items -> model for our rarity offers. |
| Soulstone Survivors | 3D isometric | — | Proves 3D isometric horde + heavy VFX works. Study readability of projectiles vs crowd. |
| Deep Rock Galactic: Survivor | 3D top-down | Unity | Limited weapon slots + level-up cards with rarity colours. Same engine as us. |
| Megabonk (2025) | 3D | Unity (in Unity 2025 showcase) | 3D survivors-like hit. Shows genre works in full 3D in Unity. |
| Brotato | 2D top-down arena | — | Hard weapon slot limit forces build choices. Discrete wave rhythm. |

"—" = engine not verified in research. Do not cite.

## 2. Mood / art refs (not survivors-likes)

- Blasphemous — gothic religious imagery, penitent figures, cathedral spaces.
- Bloodborne — gothic cathedral architecture, moonlight, candles.
- Darkest Dungeon — gothic palette, high contrast, readable silhouettes in dark scenes.

Use for mood boards only. Make own designs. No copied names, characters or art.

## 3. Key takeaways for our design

1. **Readability first.** All refs keep enemies + projectiles readable in chaos. Our dark cathedral needs rim light / emissive projectiles / outline.
2. **Choice pressure from slot limit.** Brotato + DRG:S show slot cap makes each pick matter. Our 3-slot cap fits.
3. **Rarity = excitement.** Colour-coded rarity on level-up cards gives "loot" feel at zero extra content cost.
4. **Endless needs a ceiling.** Genre keeps CPU bounded: cap alive enemies, scale stats instead, recycle far enemies.
5. **Isometric 3D is proven** (Soulstone, Halls of Torment look, DRG:S top-down 3D).

## 4. Tech research notes

- Object pooling reduces create/destroy cost + GC stutter. Unity has built-in `UnityEngine.Pool.ObjectPool<T>`.
- Pathfinding cost (not pooling) is main limit with many NavMeshAgents. Fix: stagger `SetDestination` calls, re-path on timer, skip NavMesh for far enemies. No public benchmark found -> measure on own PC.
- One forum view: pooling adds complexity, profile first. Our case (hundreds of spawns/min) = pooling justified.

## 5. Sources

- [Unity — Games made with Unity: 2025 in review](https://unity.com/blog/games/games-made-with-unity-2025-releases)
- [Deep Rock Galactic: Survivor (wiki)](https://extension.wikiwand.com/en/Deep_Rock_Galactic:_Survivor)
- [Deep Rock Galactic: Survivor — Steam](https://store.steampowered.com/app/2321470/Deep_Rock_Galactic_Survivor/)
- [PC Gamer — Halls of Torment](https://www.pcgamer.com/games/action/halls-of-torment-feels-like-the-brilliant-lovechild-of-vampire-survivors-and-diablo-and-the-absolute-pinnacle-of-autobattlers)
- [Push Square — Halls of Torment review](https://www.pushsquare.com/reviews/ps5/halls-of-torment)
- [Halls of Torment — Steam](https://store.steampowered.com/app/2218750)
- [Death Must Die — IndieDB](https://www.indiedb.com/games/death-must-die)
- [Unity — Object pooling how-to](https://unity.com/how-to/use-object-pooling-boost-performance-c-scripts-unity)
- [Unity Learn — Object pooling tutorial](https://learn.unity.com/course/design-patterns/tutorial/use-object-pooling-to-boost-performance-of-c-scripts-in-unity)
- [Unity Discussions — Solution for large amounts of AI agents](https://discussions.unity.com/t/solution-for-large-amounts-of-ai-agents/895814)
- [Unity Discussions — NavMeshAgent popping with 100+ agents](https://discussions.unity.com/t/navmeshagent-popping-bug-with-more-than-100-agents/768275)
- [Unity Discussions — Object pooling and when to use it](https://discussions.unity.com/t/object-pooling-and-when-to-use-it/938963)
