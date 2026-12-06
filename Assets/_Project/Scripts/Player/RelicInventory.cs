using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Relics held this run (no limit, but each relic once per run). Rolls the chest relic, applies passive effects:
/// Grimoire of Forbidden Knowledge counts kills after pickup and sets PlayerWeapons.DamageMultiplier;
/// Multicast Madness is applied per weapon by LevelUpController (player picks the weapon);
/// Unlimited Potential -> PlayerExperience.XpMultiplier, Enhanced Weaponry -> PlayerWeapons.ExtraProjectiles,
/// Boots of Swiftness -> PlayerMovement.SpeedMultiplier, Mark of the Abyss -> AbyssMark, Lucky Devil -> RarityLuck,
/// Vitality's Embrace -> PlayerHealth.RegenPerSecond, Gilded Fortune -> PlayerWallet.CoinMultiplier.
/// </summary>
public class RelicInventory : MonoBehaviour
{
    [SerializeField] private RelicSettings settings;
    [SerializeField] private PlayerWeapons weapons;
    [SerializeField] private EnemySpawner spawner;
    [SerializeField] private PlayerExperience experience;
    [SerializeField] private PlayerMovement movement;
    [FormerlySerializedAs("abyssEye")]
    [SerializeField] private AbyssMark abyssMark;
    [Tooltip("Optional: taken from the player (weapons) at start when empty.")]
    [SerializeField] private PlayerHealth health;
    [Tooltip("Optional: taken from the player (weapons) at start when empty.")]
    [SerializeField] private PlayerWallet wallet;

    private readonly List<RelicData> owned = new();
    private RelicData grimoire;
    private int grimoireKills;

    /// <summary>Relic added or a relic bonus changed (HUD refresh).</summary>
    public event System.Action Changed;

    public IReadOnlyList<RelicData> Owned => owned;
    public RelicSettings Settings => settings;
    /// <summary>Current Grimoire damage bonus (0.1 = +10%). 0 without the relic.</summary>
    public float GrimoireBonus { get; private set; }
    public int GrimoireKills => grimoireKills;
    /// <summary>Lucky Devil: extra weight on higher rarity tiers (UpgradeSettings.RollRarity).</summary>
    public float RarityLuck { get; private set; }

    private void Awake()
    {
        if (health == null && weapons != null)
            health = weapons.GetComponent<PlayerHealth>();
        if (wallet == null && weapons != null)
            wallet = weapons.GetComponent<PlayerWallet>();
    }

    private void OnEnable()
    {
        if (spawner != null)
            spawner.EnemyKilled += OnEnemyKilled;
    }

    private void OnDisable()
    {
        if (spawner != null)
            spawner.EnemyKilled -= OnEnemyKilled;
    }

    public bool Has(RelicData relic) => owned.Contains(relic);

    /// <summary>Can a chest land on this relic now? Never one already held (one of each per run).</summary>
    public bool CanOffer(RelicData relic)
    {
        if (relic == null || Has(relic))
            return false;
        if (relic.kind == RelicKind.MulticastMadness)
            return FirstWeaponWithoutMulticast() >= 0;
        return true;
    }

    /// <summary>Random offerable relic from the pool, or null (chest then gives a Legendary upgrade).</summary>
    public RelicData Roll()
    {
        if (settings == null || settings.relicPool == null)
            return null;
        int count = 0;
        foreach (RelicData r in settings.relicPool)
            if (CanOffer(r))
                count++;
        if (count == 0)
            return null;
        int pick = Random.Range(0, count);
        foreach (RelicData r in settings.relicPool)
            if (CanOffer(r) && pick-- == 0)
                return r;
        return null;
    }

    /// <summary>Add a relic. Multicast: the weapon choice is applied separately (PlayerWeapons.AddMulticast).</summary>
    public void Grant(RelicData relic)
    {
        if (relic == null)
            return;
        owned.Add(relic);
        switch (relic.kind)
        {
            case RelicKind.GrimoireOfForbiddenKnowledge when grimoire == null:
                grimoire = relic;
                grimoireKills = 0;
                UpdateGrimoire();
                break;
            case RelicKind.UnlimitedPotential:
                if (experience != null)
                    experience.XpMultiplier += relic.xpBonus;
                break;
            case RelicKind.EnhancedWeaponry:
                if (weapons != null)
                    weapons.ExtraProjectiles += relic.extraProjectiles;
                break;
            case RelicKind.BootsOfSwiftness:
                if (movement != null)
                    movement.SpeedMultiplier += relic.moveSpeedBonus;
                break;
            case RelicKind.MarkOfTheAbyss:
                if (abyssMark != null)
                    abyssMark.Activate(relic);
                break;
            case RelicKind.LuckyDevil:
                RarityLuck += relic.rarityLuck;
                break;
            case RelicKind.VitalitysEmbrace:
                if (health != null)
                    health.RegenPerSecond += relic.regenPerSecond;
                break;
            case RelicKind.GildedFortune:
                if (wallet != null)
                    wallet.CoinMultiplier += relic.goldBonus;
                break;
        }
        Changed?.Invoke();
    }

    /// <summary>Weapons that can take Multicast Madness (slot indices, no repeat on one weapon).</summary>
    public void MulticastCandidates(List<int> slots)
    {
        slots.Clear();
        if (weapons == null)
            return;
        for (int i = 0; i < weapons.Weapons.Count; i++)
            if (weapons.Weapons[i].Multicasts == 0)
                slots.Add(i);
    }

    private int FirstWeaponWithoutMulticast()
    {
        if (weapons == null)
            return -1;
        for (int i = 0; i < weapons.Weapons.Count; i++)
            if (weapons.Weapons[i].Multicasts == 0)
                return i;
        return -1;
    }

    private void OnEnemyKilled(Enemy enemy)
    {
        if (grimoire == null)
            return;
        grimoireKills++;
        if (grimoireKills % grimoire.killsPerStep == 0)
            UpdateGrimoire();
    }

    /// <summary>MCP test hook: count kills for the Grimoire without killing enemies.</summary>
    public void DebugAddKills(int kills)
    {
        if (grimoire == null)
            return;
        grimoireKills += Mathf.Max(0, kills);
        UpdateGrimoire();
    }

    private void UpdateGrimoire()
    {
        int steps = grimoireKills / Mathf.Max(1, grimoire.killsPerStep);
        float bonus = Mathf.Min(grimoire.maxDamageBonus, steps * grimoire.damagePerStep);
        if (Mathf.Approximately(bonus, GrimoireBonus) && grimoireKills > 0)
            return;
        GrimoireBonus = bonus;
        if (weapons != null)
            weapons.DamageMultiplier = 1f + bonus;
        Changed?.Invoke();
    }
}
