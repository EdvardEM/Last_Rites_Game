using System;
using UnityEngine;

/// <summary>
/// Clips + mix for game event sounds (played by GameAudio). Tune volumes and pitch spread here.
/// </summary>
[CreateAssetMenu(fileName = "GameSounds", menuName = "Survivors/Game Sounds")]
public class GameSounds : ScriptableObject
{
    [Serializable]
    public struct Sound
    {
        public AudioClip clip;
        [Range(0f, 1f)] public float volume;
        [Tooltip("Random pitch +- this much per play (0 = always the same).")]
        [Range(0f, 0.5f)] public float pitchSpread;
    }

    [Tooltip("Player dies.")]
    public Sound gameOver = new() { volume = 1f };
    [Tooltip("Every scythe attack (slot 0 fires).")]
    public Sound scytheSlash = new() { volume = 0.6f, pitchSpread = 0.08f };
    [Tooltip("Every Archfiend kill (stinger).")]
    public Sound bossSlain = new() { volume = 1f };
    [Tooltip("Every Archfiend kill, played together with bossSlain (empty clip = off).")]
    public Sound bossDeath = new() { volume = 0.8f };
    [Tooltip("Every new wave.")]
    public Sound newWave = new() { volume = 0.9f };

    [Header("Player")]
    [Tooltip("Every hit that lands on the player (i-frames already space them out).")]
    public Sound playerHurt = new() { volume = 0.7f, pitchSpread = 0.06f };

    [Header("Pickups")]
    [Tooltip("Player picks up a magnet (all XP, coins and hearts fly in).")]
    public Sound magnetPickup = new() { volume = 0.8f };
    [Tooltip("Player picks up a heart (heals).")]
    public Sound heartPickup = new() { volume = 0.8f, pitchSpread = 0.03f };

    [Header("Enemies")]
    [Tooltip("Every Brimstone Bloater blast: killed, chained, or its fuse ran out.")]
    public Sound bloaterExplosion = new() { volume = 0.8f, pitchSpread = 0.08f };
    [Tooltip("Blasts closer together than this (s) play no extra sound (chain reactions).")]
    public float bloaterExplosionMinInterval = 0.06f;
    [Tooltip("Hellknight charges up its dash (telegraph start). Cut short if it dies while charging.")]
    public Sound hellknightCharge = new() { volume = 0.8f, pitchSpread = 0.05f };
    [Tooltip("Start the charge clip this many seconds in (skips its quiet lead-in), so the loud part lands in the "
             + "Hellknight's build-up (telegraphTime 0.6 s) instead of in the dash. 0 = from the start.")]
    [Min(0f)] public float hellknightChargeStartTime = 0.8f;
    [Tooltip("Archfiend screams as he starts the Hellfire Nova (fireball ring). Cut short if he dies mid-scream.")]
    public Sound archfiendScream = new() { volume = 0.8f, pitchSpread = 0.04f };
    [Tooltip("Archfiend's Ground Slam foot hits the floor (the moment the circle appears).")]
    public Sound archfiendStomp = new() { volume = 0.9f, pitchSpread = 0.03f };
    [Tooltip("Archfiend's Ground Slam lava erupts in the circle (after the stomp).")]
    public Sound archfiendLava = new() { volume = 0.9f, pitchSpread = 0.03f };
    public enum WeaponSoundTrigger
    {
        /// <summary>Every volley (books spawning, a shot fired).</summary>
        OnFire,
        /// <summary>Every pentagram tick / grimoire book touch that hurts at least one enemy.</summary>
        OnDamageTick,
    }

    [Serializable]
    public struct WeaponSound
    {
        public WeaponData weapon;
        public Sound sound;
        [Tooltip("OnFire = every volley. OnDamageTick = only when a pentagram tick or grimoire book hurts an enemy.")]
        public WeaponSoundTrigger trigger;
        [Tooltip("Volleys closer together than this (s) play no extra sound (0 = every volley).")]
        public float minInterval;
    }

    [Header("Weapon attacks")]
    [Tooltip("Played on every volley of the matching weapon (scythe uses scytheSlash).")]
    public WeaponSound[] weaponSounds = Array.Empty<WeaponSound>();

    [Header("Relic chest")]
    [Tooltip("Each name passing the centre of the relic reel.")]
    public Sound relicTick = new() { volume = 0.35f, pitchSpread = 0.04f };
    [Tooltip("Reel lands on the relic.")]
    public Sound relicReveal = new() { volume = 0.6f };
    [Tooltip("Reliquary reward: the reel lands and the player gets the relic (plays with the reveal).")]
    public Sound relicReward = new() { volume = 0.7f };

    [Header("XP pickup")]
    [Tooltip("Every XP gem picked up.")]
    public Sound xpPickup = new() { volume = 0.35f, pitchSpread = 0.02f };
    [Tooltip("Semitones the pitch rises per gem in a quick streak.")]
    public float xpStreakStep = 0.5f;
    [Tooltip("Highest streak rise in semitones (12 = one octave).")]
    public float xpStreakMaxSemitones = 12f;
    [Tooltip("Seconds without a pickup before the streak pitch drops back.")]
    public float xpStreakResetTime = 0.6f;
    [Tooltip("Gems closer together than this (s) count for the streak but play no extra sound (magnet floods).")]
    public float xpMinInterval = 0.035f;

    [Header("Music")]
    [Tooltip("Loops from game start (pitch spread unused).")]
    public Sound soundtrack = new() { volume = 0.5f };
    [Tooltip("Low-pass cutoff (Hz) on the music while the level-up reward screen is open.")]
    public float rewardLowPassCutoff = 500f;
    [Tooltip("Seconds the filter takes to sweep in / out (0 = instant).")]
    public float lowPassSweepTime = 0.15f;
}
