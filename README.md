# 🕯️ Last Rites

*This game was made in Unity 6.6 (6000.6.11f1)*

This project is heavily inspired by the game Vampire survivors. The main objective of the game is to survive for as long as you can inside of a cathedral which is overrun by demons. Hordes of enemies chase you, multiply and grow stronger over time. You will encounter various types of enemies and attacks that you have to watch out for and dodge. As you slay more enemies, your character grows stronger and levels up, allowing the player to pick and upgrade weapons and other items that act as passive bonuses. This game features an orthographic camera view in a 3D environment.

<br>

<p align="center">
  <img src="https://github.com/user-attachments/assets/e650ccda-b245-4ee2-a13c-3e9a494f5cc1" width="100%" alt="Gameplay: fighting Archfiend II inside the cathedral">
</p>

<br>

## 🎬 Gameplay Video

<p align="center">
  <a href="https://www.youtube.com/watch?v=lt2qTPq_I-k">
    <img src="https://img.youtube.com/vi/lt2qTPq_I-k/maxresdefault.jpg" width="100%" alt="Watch the gameplay video on YouTube">
  </a>
</p>

<p align="center">
  <a href="https://www.youtube.com/watch?v=lt2qTPq_I-k">▶ Watch on YouTube</a>
</p>

---

## ⚔️ The main aspects of this game includes

- **The player:** A reaper that can move with W,A,S,D
- **Aiming:** The player aims their weapons with their mouse
- **Camera:** An orthographic camera that follows the player
- **Enemies:** Various enemy types that can attack you in different ways. The enemies will track and move towards the players location
- **The cathedral:** The map itself where the game takes place in
- **Weapons and upgrades:** The player picks between various weapons and artifacts, and has the ability to upgrade their stats
- **Health bar:** The player has a health value of 100. When it drops to zero the game ends

## ✨ Game features

- **Magnets:** The magnets will pull all of the experience points, coins and health orbs towards the player
- **Health orb:** Heals the player once they touch it
- **Elite class enemies:** They drop chests that give the player a random item
- **Game timer:** The game keeps track of how long the player has been alive for

## 🎮 Controls

| Key | Action |
| :---: | --- |
| `W` `A` `S` `D` | Move |
| Mouse | Aim |
| Mouse wheel | Zoom |
| `Esc` | Pause |

## 🧩 Most important scripts

| Script | What it does |
| --- | --- |
| `PlayerMovement` | Used for moving the reaper with W, A, S, D. Movement follows the camera, so W always goes up on the screen |
| `PlayerAim` | Used for aiming with the mouse. Turns the reaper to face the cursor and gives the aim direction to the weapons |
| `PlayerWeapons` | Handles the 4 weapon slots. Fires every held weapon automatically, adds new weapons and applies upgrades. The scythe is always in slot 1 |
| `Projectile` | Handles every player projectile. Moves it, checks for enemy hits and deals damage. Homing, orbiting and aura weapons build on it |
| `Enemy` | Base for all Enemies. Chases the player with a NavMeshAgent, deals contact damage, takes damage and knockback, and drops XP and coins on death |
| `EnemySpawner` | Spawns enemies in waves around the player. Spawns get faster and enemies get more HP the longer the run lasts |
| `LevelUpController` | Handles the level-up screen. Pauses the game and shows 4 cards with new weapons, upgrades and artifacts to pick from |

## ▶️ How to run

- Download Unity 6000.6.11f1 (Unity 6.6) using the Unity Hub
- Install [Git LFS](https://git-lfs.com) (the project stores its models, textures and sounds with it)
- Clone the project:
  `git clone https://github.com/EdvardEM/Last_Rites_Game.git`
- Open the project folder (`Last_Rites_Game`) from the Unity Hub
- Open the scene `Assets/_Project/Scenes/Cathedral.unity` and press Play
- The game requires a computer with a mouse and keyboard

## ⏳ Time Management

```mermaid
pie title Time spent (38 hours)
    "Setting up Unity + GitHub" : 1
    "Research + concept" : 3
    "Visual design" : 5
    "Implementation" : 8
    "Playtesting/Balancing" : 4
    "Soundtrack" : 3
    "Sound effects" : 4
    "Bugfixing" : 2
    "Weapon design" : 3
    "Animations" : 2
    "Poster" : 2
    "Post processing + lighting" : 1
```

## 📚 References

### Inspiration
- **Vampire Survivors** (poncle, 2022): the genre base. Auto-firing weapons, XP, level-up cards, endless waves
- **Megabonk** (2025): the low-poly floating look of the player character
- **Kill Knight**: the colour grading. Grey world with red accents
- **Diablo** (Blizzard): the level-up screen style and the Exocet font
- **Halls of Torment**, **Death Must Die**, **Soulstone Survivors**, **Deep Rock Galactic: Survivor**, **Brotato**: researched for weapon slots, rarity tiers and isometric 3D readability
- **Blasphemous**, **Bloodborne**, **Darkest Dungeon**: mood references for the gothic cathedral setting

### Audio
- [REAPER](https://www.reaper.fm/) (Cockos): DAW used to produce the sound effects and the soundtrack with various VST plugins

### Tools and packages
- [Unity 6.6](https://unity.com) (6000.6.11f1) with URP, Cinemachine, AI Navigation (NavMesh), ProBuilder and the Input System
- [Claude Code](https://claude.com/claude-code) (Anthropic): AI help with code and assets

### Learning resources
- [Unity: Object pooling how-to](https://unity.com/how-to/use-object-pooling-boost-performance-c-scripts-unity)
- [Unity Learn: Object pooling tutorial](https://learn.unity.com/course/design-patterns/tutorial/use-object-pooling-to-boost-performance-of-c-scripts-in-unity)
