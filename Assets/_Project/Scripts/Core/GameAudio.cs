using UnityEngine;

/// <summary>
/// Plays the game event sounds from <see cref="GameSounds"/> (2D, ignores time scale):
/// game over on player death, scythe slash on every slot-0 shot, chalice attack on every
/// Blood Chalice volley, boss slain on every Archfiend
/// kill, new wave on every wave start. Lives on the Player prefab; the spawner and boss director
/// are scene objects and are looked up once at start if not assigned.
/// </summary>
public class GameAudio : MonoBehaviour
{
    [SerializeField] private GameSounds sounds;
    [SerializeField] private PlayerHealth health;
    [SerializeField] private PlayerWeapons weapons;
    [Tooltip("Optional. Found in the scene at start when empty.")]
    [SerializeField] private EnemySpawner spawner;
    [Tooltip("Optional. Found in the scene at start when empty.")]
    [SerializeField] private BossDirector bossDirector;

    private AudioSource oneShots;   // game over, boss, wave
    private AudioSource slashSource; // own source: random pitch per slash
    private AudioSource weaponSource; // chalice attacks (own pitch)
    private bool subscribed;

    private void Awake()
    {
        oneShots = CreateSource("Sfx");
        slashSource = CreateSource("SlashSfx");
        weaponSource = CreateSource("WeaponSfx");
    }

    private AudioSource CreateSource(string sourceName)
    {
        var go = new GameObject(sourceName);
        go.transform.SetParent(transform, false);
        var source = go.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f; // 2D: the iso camera is far from the action
        source.ignoreListenerPause = true;
        return source;
    }

    private void Start()
    {
        if (spawner == null)
            spawner = FindAnyObjectByType<EnemySpawner>();
        if (bossDirector == null)
            bossDirector = FindAnyObjectByType<BossDirector>();
        Subscribe(true);
    }

    private void OnEnable()
    {
        // Start() does the first subscribe (scene lookups). Later re-enables subscribe here.
        if (oneShots != null && !subscribed && spawner != null)
            Subscribe(true);
    }

    private void OnDisable() => Subscribe(false);

    private void Subscribe(bool on)
    {
        if (on == subscribed)
            return;
        subscribed = on;
        if (on)
        {
            if (health != null) health.Died += OnDied;
            if (weapons != null) weapons.WeaponFired += OnWeaponFired;
            if (spawner != null) spawner.WaveStarted += OnWaveStarted;
            if (bossDirector != null) bossDirector.BossDefeated += OnBossDefeated;
        }
        else
        {
            if (health != null) health.Died -= OnDied;
            if (weapons != null) weapons.WeaponFired -= OnWeaponFired;
            if (spawner != null) spawner.WaveStarted -= OnWaveStarted;
            if (bossDirector != null) bossDirector.BossDefeated -= OnBossDefeated;
        }
    }

    private void OnDied() => Play(oneShots, sounds != null ? sounds.gameOver : default);

    private void OnWeaponFired(int slot, WeaponInstance weapon)
    {
        if (slot == 0)
        {
            if (sounds != null)
                Play(slashSource, sounds.scytheSlash);
        }
        else if (sounds != null && weapon != null && sounds.chaliceWeapon != null && weapon.Data == sounds.chaliceWeapon)
        {
            Play(weaponSource, sounds.chaliceAttack);
        }
    }

    private void OnBossDefeated(int appearance)
    {
        if (sounds != null)
            Play(oneShots, sounds.bossSlain);
    }

    private void OnWaveStarted(int wave)
    {
        if (sounds != null)
            Play(oneShots, sounds.newWave);
    }

    private static void Play(AudioSource source, GameSounds.Sound sound)
    {
        if (source == null || sound.clip == null)
            return;
        source.pitch = 1f + Random.Range(-sound.pitchSpread, sound.pitchSpread);
        source.PlayOneShot(sound.clip, sound.volume);
    }
}
