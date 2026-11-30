using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// On level-up: pause, show 3 cards, apply the pick, resume. Queues several level-ups in a row.
/// Free slot -> UpgradeSettings.newWeaponCards new-weapon cards (random weapon + rarity), rest =
/// upgrades for held weapons. Slots full -> upgrade cards only. Each card rolls its own rarity.
/// </summary>
public class LevelUpController : MonoBehaviour
{
    [System.Serializable]
    public struct Card
    {
        public Button button;
        public Text title;
        public Text description;
    }

    private enum OfferKind { Upgrade, NewWeapon }

    private struct Offer
    {
        public OfferKind kind;
        public Rarity rarity;
        public WeaponData newWeapon;   // NewWeapon
        public WeaponInstance weapon;  // Upgrade
        public WeaponStat stat;        // Upgrade
        public float amount;           // Upgrade
    }

    private const int CardCount = 3;

    [SerializeField] private PlayerExperience experience;
    [SerializeField] private PlayerWeapons weapons;
    [SerializeField] private UpgradeSettings upgradeSettings;
    [SerializeField] private GameObject panel;
    [SerializeField] private Text header;
    [SerializeField] private Card[] cards = new Card[CardCount];
    [Tooltip("How strongly the rarity colour tints the card background (0-1).")]
    [Range(0f, 1f)] [SerializeField] private float rarityTint = 0.45f;

    private readonly List<Offer> candidates = new();
    private readonly List<WeaponData> newWeaponPool = new();
    private readonly Offer[] shown = new Offer[CardCount];
    private Color[] cardBaseColors;
    private int shownCount;
    private int pendingLevelUps;

    public bool IsOpen => panel != null && panel.activeSelf;

    private void Awake()
    {
        cardBaseColors = new Color[cards.Length];
        for (int i = 0; i < cards.Length; i++)
        {
            int index = i;
            cards[i].button.onClick.AddListener(() => Pick(index));
            cardBaseColors[i] = cards[i].button.image != null ? cards[i].button.image.color : Color.white;
        }
        panel.SetActive(false);
    }

    private void OnEnable()
    {
        if (experience != null)
            experience.LeveledUp += OnLeveledUp;
    }

    private void OnDisable()
    {
        if (experience != null)
            experience.LeveledUp -= OnLeveledUp;
    }

    private void OnLeveledUp(int level)
    {
        pendingLevelUps++;
        if (!IsOpen)
            ShowNext();
    }

    private void ShowNext()
    {
        RollOffers();
        if (shownCount == 0)
        {
            // Nothing to offer: skip silently.
            pendingLevelUps = 0;
            return;
        }

        Time.timeScale = 0f;
        header.text = $"Level {experience.Level - pendingLevelUps + 1}. Pick one.";

        for (int i = 0; i < cards.Length; i++)
        {
            bool used = i < shownCount;
            cards[i].button.gameObject.SetActive(used);
            if (!used)
                continue;
            FillCard(i, shown[i]);
        }

        panel.SetActive(true);
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(cards[0].button.gameObject);
    }

    private void FillCard(int index, in Offer offer)
    {
        Color rarityColor = upgradeSettings.RarityColor(offer.rarity);
        string rarityTag = $"<color=#{ColorUtility.ToHtmlStringRGB(rarityColor)}><b>{RarityName(offer.rarity)}</b></color>";

        if (offer.kind == OfferKind.NewWeapon)
        {
            float mult = upgradeSettings.Tier(offer.rarity).weaponDamageMultiplier;
            string bonus = mult > 1.001f ? $"\nDamage x{mult:0.##}" : "";
            cards[index].title.text = offer.newWeapon.displayName;
            cards[index].description.text = $"NEW  ·  {rarityTag}\n{offer.newWeapon.description}{bonus}";
        }
        else
        {
            cards[index].title.text = offer.weapon.Data.displayName;
            cards[index].description.text = $"{rarityTag}\n{WeaponInstance.Describe(offer.stat, offer.amount)}";
        }

        if (cards[index].button.image != null)
            cards[index].button.image.color = Color.Lerp(cardBaseColors[index], rarityColor, rarityTint);
    }

    public static string RarityName(Rarity rarity) => rarity switch
    {
        Rarity.Common => "COMMON",
        Rarity.Rare => "RARE",
        Rarity.Epic => "EPIC",
        _ => "LEGENDARY",
    };

    private void RollOffers()
    {
        shownCount = 0;

        // New weapons: from the pool, not held yet. Only while a slot is free.
        newWeaponPool.Clear();
        if (weapons.HasFreeSlot)
        {
            foreach (WeaponData w in upgradeSettings.weaponPool)
                if (w != null && w.projectilePrefab != null && !weapons.HasWeapon(w) && !newWeaponPool.Contains(w))
                    newWeaponPool.Add(w);
            Shuffle(newWeaponPool);
        }

        int wantNew = Mathf.Min(upgradeSettings.newWeaponCards, newWeaponPool.Count, CardCount);
        int nextNew = 0;
        while (shownCount < wantNew)
            AddNewWeaponOffer(newWeaponPool[nextNew++]);

        // Rest: upgrades for held weapons.
        while (shownCount < CardCount && TryAddUpgradeOffer())
        {
        }

        // Upgrades ran out (everything capped): fill with more new weapons if any.
        while (shownCount < CardCount && nextNew < newWeaponPool.Count)
            AddNewWeaponOffer(newWeaponPool[nextNew++]);

        // Mix positions so new weapons are not always on the left.
        for (int i = shownCount - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (shown[i], shown[j]) = (shown[j], shown[i]);
        }
    }

    private void AddNewWeaponOffer(WeaponData data)
    {
        shown[shownCount++] = new Offer
        {
            kind = OfferKind.NewWeapon,
            rarity = upgradeSettings.RollRarity(),
            newWeapon = data,
        };
    }

    private bool TryAddUpgradeOffer()
    {
        Rarity rarity = upgradeSettings.RollRarity();
        CollectUpgrades(rarity);
        // Rolled rarity has nothing to give (e.g. Pierce/Count only exist at Rare+): fall back to Common.
        if (candidates.Count == 0 && rarity != Rarity.Common)
            CollectUpgrades(Rarity.Common);
        if (candidates.Count == 0)
            return false;

        shown[shownCount++] = candidates[Random.Range(0, candidates.Count)];
        return true;
    }

    private void CollectUpgrades(Rarity rarity)
    {
        candidates.Clear();
        foreach (WeaponInstance weapon in weapons.Weapons)
        {
            foreach (WeaponStat stat in weapon.Data.upgradableStats)
            {
                float amount = upgradeSettings.Amount(stat, rarity);
                if (amount <= 0f || !weapon.CanUpgrade(stat, upgradeSettings) || IsShown(weapon, stat))
                    continue;
                candidates.Add(new Offer { kind = OfferKind.Upgrade, rarity = rarity, weapon = weapon, stat = stat, amount = amount });
            }
        }
    }

    /// <summary>No duplicate (weapon, stat) card in one offer, even at different rarities.</summary>
    private bool IsShown(WeaponInstance weapon, WeaponStat stat)
    {
        for (int i = 0; i < shownCount; i++)
            if (shown[i].kind == OfferKind.Upgrade && shown[i].weapon == weapon && shown[i].stat == stat)
                return true;
        return false;
    }

    private static void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    private void Pick(int index)
    {
        if (index >= shownCount)
            return;

        Offer offer = shown[index];
        if (offer.kind == OfferKind.NewWeapon)
            weapons.AddWeapon(offer.newWeapon, offer.rarity, upgradeSettings.Tier(offer.rarity).weaponDamageMultiplier);
        else
            weapons.ApplyUpgrade(offer.weapon, offer.stat, offer.amount, upgradeSettings);

        pendingLevelUps = Mathf.Max(0, pendingLevelUps - 1);
        if (pendingLevelUps > 0)
        {
            ShowNext();
            return;
        }

        panel.SetActive(false);
        Time.timeScale = 1f;
    }
}
