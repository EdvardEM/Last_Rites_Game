using UnityEngine;

/// <summary>
/// Plays the game event sounds from <see cref="GameSounds"/> (2D, ignores time scale):
/// game over on player death, scythe slash on every slot-0 shot, chalice attack on every
/// Blood Chalice volley, boss slain on every Archfiend
/// kill, new wave on every wave start, XP pickup on every gem (pitch rises during a quick streak,
/// like Vampire Survivors; rate-limited for magnet floods). Also loops the soundtrack from game start and sweeps a
/// low-pass filter onto it while the level-up reward screen is open (unscaled time: that screen
/// pauses the game). Lives on the Player prefab; the spawner and boss director
/// are scene objects and are looked up once at start if not assigned.
/// </summary>
public class GameAudio : MonoBehaviour
{
    [SerializeField] private GameSounds sounds;
    [SerializeField] private PlayerHealth health;
    [SerializeField] private PlayerWeapons weapons;
    [Tooltip("Optional. Taken from the player when empty.")]
    [SerializeField] private PlayerExperience experience;
    [Tooltip("Optional. Found in the scene at start when empty.")]
    [SerializeField] private EnemySpawner spawner;
    [Tooltip("Optional. Found in the scene at start when empty.")]
    [SerializeField] private BossDirector bossDirector;
    [Tooltip("Optional. Found in the scene at start when empty. Open = music low-passed.")]
    [SerializeField] private LevelUpController levelUp;

    private AudioSource oneShots;   // game over, boss, wave
    private AudioSource slashSource; // own source: random pitch per slash
    private AudioSource weaponSource; // chalice attacks (own pitch)
    private bool subscribed;

    private const int XpVoices = 6;            // round-robin sources: no pitch bend on ringing gems
    private readonly AudioSource[] xpSources = new AudioSource[XpVoices];
    private int nextXpSource;
    private int xpStreak;
    private float lastXpPickup = -10f;
    private float lastXpSound = -10f;

    private const float OpenCutoff = 22000f; // Hz: filter fully open = no audible change
    private AudioSource musicSource;
    private AudioLowPassFilter musicLowPass;
    private float cutoff = OpenCutoff;

    private void Awake()
    {
        oneShots = CreateSource("Sfx");
        slashSource = CreateSource("SlashSfx");
        weaponSource = CreateSource("WeaponSfx");
        for (int i = 0; i < XpVoices; i++)
            xpSources[i] = CreateSource("XpSfx" + i);
        if (experience == null)
            experience = GetComponentInParent<PlayerExperience>();
        musicSource = CreateSource("Music");
        musicSource.loop = true;
        musicSource.priority = 0; // never culled by many SFX
        musicLowPass = musicSource.gameObject.AddComponent<AudioLowPassFilter>();
        musicLowPass.cutoffFrequency = OpenCutoff;
        musicLowPass.enabled = false;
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
        if (levelUp == null)
            levelUp = FindAnyObjectByType<LevelUpController>(FindObjectsInactive.Include);
        Subscribe(true);
        StartMusic();
    }

    private void StartMusic()
    {
        if (sounds == null || sounds.soundtrack.clip == null || musicSource.isPlaying)
            return;
        musicSource.clip = sounds.soundtrack.clip;
        musicSource.volume = sounds.soundtrack.volume;
        musicSource.pitch = 1f;
        musicSource.Play();
    }

    private void Update()
    {
        if (sounds == null || musicLowPass == null)
            return;
        float target = levelUp != null && levelUp.IsOpen
            ? Mathf.Clamp(sounds.rewardLowPassCutoff, 10f, OpenCutoff)
            : OpenCutoff;
        if (cutoff == target)
            return;
        if (sounds.lowPassSweepTime <= 0f)
        {
            cutoff = target;
        }
        else
        {
            // Sweep in log space (octaves) so the change sounds even. Unscaled: reward screen pauses time.
            float from = Mathf.Log(cutoff, 2f), to = Mathf.Log(target, 2f);
            float reward = Mathf.Clamp(sounds.rewardLowPassCutoff, 10f, OpenCutoff);
            float span = Mathf.Max(1f, Mathf.Log(OpenCutoff, 2f) - Mathf.Log(reward, 2f)); // octaves
            float octavesPerSecond = span / sounds.lowPassSweepTime;
            cutoff = Mathf.Pow(2f, Mathf.MoveTowards(from, to, octavesPerSecond * Time.unscaledDeltaTime));
            if (Mathf.Abs(cutoff - target) < 1f)
                cutoff = target;
        }
        musicLowPass.cutoffFrequency = cutoff;
        musicLowPass.enabled = cutoff < OpenCutoff; // bypass when open: music sounds untouched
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
            if (experience != null) experience.XpCollected += OnXpCollected;
            if (spawner != null) spawner.WaveStarted += OnWaveStarted;
            if (bossDirector != null) bossDirector.BossDefeated += OnBossDefeated;
        }
        else
        {
            if (health != null) health.Died -= OnDied;
            if (weapons != null) weapons.WeaponFired -= OnWeaponFired;
            if (experience != null) experience.XpCollected -= OnXpCollected;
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

    private void OnXpCollected(int amount)
    {
        if (sounds == null || sounds.xpPickup.clip == null)
            return;
        float now = Time.unscaledTime;
        if (now - lastXpPickup > sounds.xpStreakResetTime)
            xpStreak = 0;
        lastXpPickup = now;
        int step = xpStreak++;
        if (now - lastXpSound < sounds.xpMinInterval)
            return; // magnet flood: streak still climbs, no extra voice
        lastXpSound = now;

        float semis = Mathf.Min(step * sounds.xpStreakStep, sounds.xpStreakMaxSemitones);
        AudioSource source = xpSources[nextXpSource];
        nextXpSource = (nextXpSource + 1) % XpVoices;
        source.clip = sounds.xpPickup.clip;
        source.volume = sounds.xpPickup.volume;
        source.pitch = Mathf.Pow(2f, semis / 12f) * (1f + Random.Range(-sounds.xpPickup.pitchSpread, sounds.xpPickup.pitchSpread));
        source.Play();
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
