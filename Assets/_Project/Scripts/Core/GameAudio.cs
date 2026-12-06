using UnityEngine;

/// <summary>
/// Plays the game event sounds from <see cref="GameSounds"/> (2D, ignores time scale):
/// game over on player death, hurt on every hit that lands on the player, scythe slash on every slot-0 shot, GameSounds.weaponSounds on every
/// volley of the listed weapons (Blood Chalice, Crossbow, Candle Wisps), boss slain + boss death on every
/// Archfiend kill, Archfiend scream on every Hellfire Nova, Archfiend stomp when his Ground Slam foot lands, Archfiend lava
/// when the slam lava erupts, magnet / heart pickup sounds, new wave on every wave start, Bloater explosion on every Bloater blast, XP pickup on every gem and coin (pitch rises during a quick streak,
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
    [Tooltip("Optional. Taken from the player when empty. Coin pickups play the XP pickup sound.")]
    [SerializeField] private PlayerWallet wallet;
    [Tooltip("Optional. Found in the scene at start when empty.")]
    [SerializeField] private EnemySpawner spawner;
    [Tooltip("Optional. Found in the scene at start when empty.")]
    [SerializeField] private BossDirector bossDirector;
    [Tooltip("Optional. Found in the scene at start when empty. Open = music low-passed.")]
    [SerializeField] private LevelUpController levelUp;
    [Tooltip("Optional. Found in the scene at start when empty. Reel tick + reveal sounds.")]
    [SerializeField] private RelicChestScreen relicScreen;
    [Tooltip("Optional. Found in the scene at start when empty. Magnet + heart pickup sounds.")]
    [SerializeField] private PickupDropper pickups;

    private AudioSource oneShots;   // game over, boss, wave
    private AudioSource slashSource; // own source: random pitch per slash
    private AudioSource hurtSource;  // own source: random pitch per hit
    private AudioSource screamSource; // own source: Archfiend nova scream, stopped when he dies
    private AudioSource stompSource;  // own source: Archfiend ground slam stomp (own pitch)
    private AudioSource lavaSource;   // own source: Archfiend slam lava eruption (own pitch)
    private AudioSource pickupSource; // own source: magnet + heart pickups (own pitch)
    private AudioSource relicSource;  // own source: reliquary reward when the relic reel lands
    private AudioSource[] weaponSources = new AudioSource[0]; // one per weaponSounds entry (own pitch)
    private float[] lastWeaponSound = new float[0];
    private bool subscribed;

    private const int XpVoices = 6;            // round-robin sources: no pitch bend on ringing gems
    private readonly AudioSource[] xpSources = new AudioSource[XpVoices];
    private int nextXpSource;
    private int xpStreak;
    private float lastXpPickup = -10f;
    private float lastXpSound = -10f;

    private const int BlastVoices = 4;         // round-robin: overlapping booms keep their own pitch
    private readonly AudioSource[] blastSources = new AudioSource[BlastVoices];
    private int nextBlastSource;
    private float lastBlastSound = -10f;

    private const int ChargeVoices = 3;        // one voice per charging Hellknight, stopped if it dies mid-charge
    private readonly AudioSource[] chargeSources = new AudioSource[ChargeVoices];
    private readonly HellknightEnemy[] chargeOwners = new HellknightEnemy[ChargeVoices];
    private int nextChargeSource;

    private const float OpenCutoff = 22000f; // Hz: filter fully open = no audible change
    private AudioSource musicSource;
    private AudioLowPassFilter musicLowPass;
    private float cutoff = OpenCutoff;

    private void Awake()
    {
        oneShots = CreateSource("Sfx");
        slashSource = CreateSource("SlashSfx");
        hurtSource = CreateSource("HurtSfx");
        screamSource = CreateSource("ScreamSfx");
        stompSource = CreateSource("StompSfx");
        lavaSource = CreateSource("LavaSfx");
        pickupSource = CreateSource("PickupSfx");
        relicSource = CreateSource("RelicRewardSfx");
        for (int i = 0; i < XpVoices; i++)
            xpSources[i] = CreateSource("XpSfx" + i);
        for (int i = 0; i < BlastVoices; i++)
            blastSources[i] = CreateSource("BlastSfx" + i);
        for (int i = 0; i < ChargeVoices; i++)
            chargeSources[i] = CreateSource("ChargeSfx" + i);
        if (experience == null)
            experience = GetComponentInParent<PlayerExperience>();
        if (wallet == null)
            wallet = GetComponentInParent<PlayerWallet>();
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
        if (relicScreen == null)
            relicScreen = FindAnyObjectByType<RelicChestScreen>(FindObjectsInactive.Include);
        if (pickups == null)
            pickups = FindAnyObjectByType<PickupDropper>();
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
        float target = (levelUp != null && levelUp.IsOpen) || PauseMenu.IsPaused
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
            if (health != null) { health.Died += OnDied; health.Damaged += OnDamaged; }
            if (weapons != null) { weapons.WeaponFired += OnWeaponFired; weapons.DamageTick += OnDamageTick; }
            if (experience != null) experience.XpCollected += OnXpCollected;
            if (wallet != null) wallet.CoinsChanged += OnCoinsChanged;
            if (spawner != null) spawner.WaveStarted += OnWaveStarted;
            if (bossDirector != null) bossDirector.BossDefeated += OnBossDefeated;
            if (relicScreen != null) { relicScreen.Ticked += OnRelicTick; relicScreen.Landed += OnRelicLanded; }
            if (pickups != null) pickups.Collected += OnPickupCollected;
            BloaterEnemy.Exploded += OnBloaterExploded;
            AbyssMark.Blasted += OnBloaterExploded; // Mark blast = Bloater blast, same sound
            HellknightEnemy.ChargeStarted += OnHellknightCharge;
            HellknightEnemy.ChargeCancelled += OnHellknightChargeCancelled;
            ArchfiendEnemy.ScreamStarted += OnArchfiendScream;
            ArchfiendEnemy.StompLanded += OnArchfiendStomp;
            ArchfiendEnemy.LavaErupted += OnArchfiendLava;
        }
        else
        {
            if (health != null) { health.Died -= OnDied; health.Damaged -= OnDamaged; }
            if (weapons != null) { weapons.WeaponFired -= OnWeaponFired; weapons.DamageTick -= OnDamageTick; }
            if (experience != null) experience.XpCollected -= OnXpCollected;
            if (wallet != null) wallet.CoinsChanged -= OnCoinsChanged;
            if (spawner != null) spawner.WaveStarted -= OnWaveStarted;
            if (bossDirector != null) bossDirector.BossDefeated -= OnBossDefeated;
            if (relicScreen != null) { relicScreen.Ticked -= OnRelicTick; relicScreen.Landed -= OnRelicLanded; }
            if (pickups != null) pickups.Collected -= OnPickupCollected;
            BloaterEnemy.Exploded -= OnBloaterExploded;
            AbyssMark.Blasted -= OnBloaterExploded;
            HellknightEnemy.ChargeStarted -= OnHellknightCharge;
            HellknightEnemy.ChargeCancelled -= OnHellknightChargeCancelled;
            ArchfiendEnemy.ScreamStarted -= OnArchfiendScream;
            ArchfiendEnemy.StompLanded -= OnArchfiendStomp;
            ArchfiendEnemy.LavaErupted -= OnArchfiendLava;
        }
    }

    private void OnDied() => Play(oneShots, sounds != null ? sounds.gameOver : default);

    private void OnDamaged(float amount)
    {
        if (sounds != null)
            Play(hurtSource, sounds.playerHurt);
    }

    private void OnWeaponFired(int slot, WeaponInstance weapon)
    {
        if (slot == 0)
        {
            if (sounds != null)
                Play(slashSource, sounds.scytheSlash);
        }
        else if (weapon != null)
        {
            PlayWeaponSound(weapon.Data, GameSounds.WeaponSoundTrigger.OnFire);
        }
    }

    private void OnDamageTick(WeaponData weapon, int enemiesHit) =>
        PlayWeaponSound(weapon, GameSounds.WeaponSoundTrigger.OnDamageTick);

    /// <summary>First weaponSounds entry for this weapon + trigger (rate-limited by its minInterval).</summary>
    private void PlayWeaponSound(WeaponData weapon, GameSounds.WeaponSoundTrigger trigger)
    {
        if (sounds == null || weapon == null)
            return;
        GameSounds.WeaponSound[] list = sounds.weaponSounds;
        for (int i = 0; i < list.Length; i++)
        {
            if (list[i].weapon != weapon || list[i].trigger != trigger)
                continue;
            EnsureWeaponSources(list.Length);
            float now = Time.unscaledTime;
            if (now - lastWeaponSound[i] < list[i].minInterval)
                return;
            lastWeaponSound[i] = now;
            Play(weaponSources[i], list[i].sound);
            return;
        }
    }

    private void OnXpCollected(int amount) => PlayPickupChime();

    /// <summary>Coins use the XP pickup sound (user 2026-12-06): same voices, streak + rate limit.</summary>
    private void OnCoinsChanged(int total, int added) => PlayPickupChime();

    private void PlayPickupChime()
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

    /// <summary>Grow the per-weapon sources when the list grows (allocates only then).</summary>
    private void EnsureWeaponSources(int count)
    {
        if (weaponSources.Length >= count)
            return;
        int old = weaponSources.Length;
        System.Array.Resize(ref weaponSources, count);
        System.Array.Resize(ref lastWeaponSound, count);
        for (int i = old; i < count; i++)
        {
            weaponSources[i] = CreateSource("WeaponSfx" + i);
            lastWeaponSound[i] = -10f;
        }
    }

    private void OnRelicTick()
    {
        if (sounds != null)
            Play(slashSource, sounds.relicTick); // scythe source: game is paused while the reel spins
    }

    private void OnRelicLanded(RelicData relic)
    {
        if (sounds != null)
        {
            Play(oneShots, sounds.relicReveal);
            Play(relicSource, sounds.relicReward);
        }
    }

    private void OnBossDefeated(int appearance)
    {
        if (screamSource.isPlaying)
            screamSource.Stop(); // the death cry takes over
        if (sounds != null)
        {
            Play(oneShots, sounds.bossSlain);
            Play(oneShots, sounds.bossDeath);
        }
    }

    /// <summary>Bloater blast: round-robin voices, rate-limited so a chain reaction is not one huge stack.</summary>
    private void OnBloaterExploded(Vector3 position)
    {
        if (sounds == null || sounds.bloaterExplosion.clip == null)
            return;
        float now = Time.unscaledTime;
        if (now - lastBlastSound < sounds.bloaterExplosionMinInterval)
            return;
        lastBlastSound = now;
        AudioSource source = blastSources[nextBlastSource];
        nextBlastSource = (nextBlastSource + 1) % BlastVoices;
        Play(source, sounds.bloaterExplosion);
    }

    /// <summary>Hellknight charge-up: a free voice (else the oldest), remembered so a death mid-charge can cut it.</summary>
    private void OnHellknightCharge(HellknightEnemy knight)
    {
        if (sounds == null || sounds.hellknightCharge.clip == null)
            return;
        int voice = -1;
        for (int i = 0; i < ChargeVoices; i++)
            if (!chargeSources[i].isPlaying)
            {
                voice = i;
                break;
            }
        if (voice < 0)
        {
            voice = nextChargeSource;
            nextChargeSource = (nextChargeSource + 1) % ChargeVoices;
        }
        AudioSource source = chargeSources[voice];
        source.clip = sounds.hellknightCharge.clip;
        source.volume = sounds.hellknightCharge.volume;
        source.pitch = 1f + Random.Range(-sounds.hellknightCharge.pitchSpread, sounds.hellknightCharge.pitchSpread);
        source.Play();
        // Skip the clip's quiet lead-in: the loud part belongs in the build-up, not the dash.
        source.time = Mathf.Clamp(sounds.hellknightChargeStartTime, 0f, Mathf.Max(0f, source.clip.length - 0.05f));
        chargeOwners[voice] = knight;
    }

    private void OnHellknightChargeCancelled(HellknightEnemy knight)
    {
        for (int i = 0; i < ChargeVoices; i++)
            if (chargeOwners[i] == knight)
            {
                chargeOwners[i] = null;
                if (chargeSources[i].isPlaying)
                    chargeSources[i].Stop();
            }
    }

    /// <summary>Archfiend nova scream: own source (restarts on a new scream, stopped by the death cry).</summary>
    private void OnArchfiendScream(ArchfiendEnemy boss)
    {
        if (sounds == null || sounds.archfiendScream.clip == null)
            return;
        screamSource.clip = sounds.archfiendScream.clip;
        screamSource.volume = sounds.archfiendScream.volume;
        screamSource.pitch = 1f + Random.Range(-sounds.archfiendScream.pitchSpread, sounds.archfiendScream.pitchSpread);
        screamSource.Play();
    }

    private void OnArchfiendStomp(ArchfiendEnemy boss)
    {
        if (sounds != null)
            Play(stompSource, sounds.archfiendStomp);
    }

    private void OnArchfiendLava(ArchfiendEnemy boss)
    {
        if (sounds != null)
            Play(lavaSource, sounds.archfiendLava);
    }

    private void OnPickupCollected(PickupKind kind)
    {
        if (sounds == null)
            return;
        if (kind == PickupKind.Magnet)
            Play(pickupSource, sounds.magnetPickup);
        else if (kind == PickupKind.Heart)
            Play(pickupSource, sounds.heartPickup);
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
