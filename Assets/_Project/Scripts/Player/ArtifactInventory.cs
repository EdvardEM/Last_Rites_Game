using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Artifacts held this run (at most ArtifactSettings.maxHeld different ones), each with a level.
/// Rolls the artifact level-up card (a new artifact while a slot is free, or an upgrade of a held one
/// below its max level) and pushes the summed bonuses into the stat hooks:
/// Ruin -> PlayerWeapons.ArtifactDamageBonus, Knowledge -> PlayerExperience.XpMultiplier,
/// Expansion -> PlayerWeapons.SizeMultiplier, Agility -> PlayerWeapons.FireRateMultiplier,
/// Vitality -> PlayerHealth.MaxHealthMultiplier, Creation -> PlayerWeapons.ExtraProjectiles,
/// Slaying -> PlayerWeapons.EliteDamageMultiplier, Haste -> PlayerWeapons.ProjectileSpeedMultiplier,
/// Force -> PlayerWeapons.KnockbackMultiplier, Eternity -> PlayerWeapons.DurationMultiplier.
/// Shared hooks (XP, extra projectiles) are changed by delta so relic bonuses stay.
/// </summary>
public class ArtifactInventory : MonoBehaviour
{
    public struct Held
    {
        public ArtifactData data;
        public int level;
    }

    [SerializeField] private ArtifactSettings settings;
    [SerializeField] private PlayerWeapons weapons;
    [SerializeField] private PlayerExperience experience;
    [SerializeField] private PlayerHealth health;

    private readonly List<Held> held = new();
    private readonly List<ArtifactData> candidates = new();
    private float appliedXp;
    private int appliedProjectiles;

    /// <summary>Artifact added or levelled (HUD refresh).</summary>
    public event System.Action Changed;

    public IReadOnlyList<Held> Owned => held;
    public ArtifactSettings Settings => settings;
    public Color CardColor => settings != null ? settings.cardColor : new Color(0.2f, 0.75f, 0.7f);

    /// <summary>Current level of <paramref name="artifact"/>, 0 when not held.</summary>
    public int Level(ArtifactData artifact)
    {
        for (int i = 0; i < held.Count; i++)
            if (held[i].data == artifact)
                return held[i].level;
        return 0;
    }

    /// <summary>Can a card offer this artifact now (new with a free slot, or held below max level)?</summary>
    public bool CanOffer(ArtifactData artifact)
    {
        if (artifact == null)
            return false;
        int level = Level(artifact);
        if (level > 0)
            return level < artifact.MaxLevel;
        return settings != null && held.Count < settings.maxHeld && Useful(artifact);
    }

    /// <summary>Eternity only matters with a weapon that has a duration (Cursed Grimoire): no dead first pick.</summary>
    private bool Useful(ArtifactData artifact)
    {
        if (artifact.kind != ArtifactKind.Eternity)
            return true;
        if (weapons == null)
            return false;
        foreach (WeaponInstance w in weapons.Weapons)
            if (w.Stats.duration > 0f)
                return true;
        return false;
    }

    /// <summary>Random offerable artifact for the level-up card, or null (all slots full and maxed).</summary>
    public ArtifactData Roll()
    {
        candidates.Clear();
        if (settings == null || settings.artifactPool == null)
            return null;
        foreach (ArtifactData a in settings.artifactPool)
            if (CanOffer(a) && !candidates.Contains(a))
                candidates.Add(a);
        return candidates.Count > 0 ? candidates[Random.Range(0, candidates.Count)] : null;
    }

    /// <summary>Pick: new artifact at level 1, or one level up. False when it can not be offered.</summary>
    public bool Grant(ArtifactData artifact)
    {
        if (!CanOffer(artifact))
            return false;
        bool found = false;
        for (int i = 0; i < held.Count; i++)
        {
            if (held[i].data != artifact)
                continue;
            Held h = held[i];
            h.level++;
            held[i] = h;
            found = true;
            break;
        }
        if (!found)
            held.Add(new Held { data = artifact, level = 1 });
        Apply();
        Changed?.Invoke();
        return true;
    }

    private float Total(ArtifactKind kind)
    {
        float sum = 0f;
        foreach (Held h in held)
            if (h.data.kind == kind)
                sum += h.data.amountPerLevel * h.level;
        return sum;
    }

    private void Apply()
    {
        if (weapons != null)
        {
            weapons.ArtifactDamageBonus = Total(ArtifactKind.Ruin);
            weapons.SizeMultiplier = 1f + Total(ArtifactKind.Expansion);
            weapons.FireRateMultiplier = 1f + Total(ArtifactKind.Agility);
            weapons.EliteDamageMultiplier = 1f + Total(ArtifactKind.Slaying);
            weapons.ProjectileSpeedMultiplier = 1f + Total(ArtifactKind.Haste);
            weapons.KnockbackMultiplier = 1f + Total(ArtifactKind.Force);
            weapons.DurationMultiplier = 1f + Total(ArtifactKind.Eternity);
            int projectiles = Mathf.RoundToInt(Total(ArtifactKind.Creation));
            weapons.ExtraProjectiles += projectiles - appliedProjectiles;
            appliedProjectiles = projectiles;
        }
        if (experience != null)
        {
            float xp = Total(ArtifactKind.Knowledge);
            experience.XpMultiplier += xp - appliedXp;
            appliedXp = xp;
        }
        if (health != null)
            health.SetMaxHealthMultiplier(1f + Total(ArtifactKind.Vitality));
    }
}
