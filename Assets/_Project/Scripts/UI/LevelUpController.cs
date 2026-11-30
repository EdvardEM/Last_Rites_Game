using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// On level-up: pause, show 3 upgrade cards, apply the pick, resume.
/// Queues several level-ups in a row. M3 = Common upgrades for held weapons only;
/// M4 adds new-weapon cards and rarity rolls.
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

    private struct Offer
    {
        public WeaponInstance weapon;
        public WeaponStat stat;
        public float amount;
    }

    private const int CardCount = 3;

    [SerializeField] private PlayerExperience experience;
    [SerializeField] private PlayerWeapons weapons;
    [SerializeField] private UpgradeSettings upgradeSettings;
    [SerializeField] private GameObject panel;
    [SerializeField] private Text header;
    [SerializeField] private Card[] cards = new Card[CardCount];

    private readonly List<Offer> candidates = new();
    private readonly Offer[] shown = new Offer[CardCount];
    private int shownCount;
    private int pendingLevelUps;

    public bool IsOpen => panel != null && panel.activeSelf;

    private void Awake()
    {
        for (int i = 0; i < cards.Length; i++)
        {
            int index = i;
            cards[i].button.onClick.AddListener(() => Pick(index));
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
            cards[i].title.text = shown[i].weapon.Data.displayName;
            cards[i].description.text = WeaponInstance.Describe(shown[i].stat, shown[i].amount);
        }

        panel.SetActive(true);
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(cards[0].button.gameObject);
    }

    private void RollOffers()
    {
        candidates.Clear();
        foreach (WeaponInstance weapon in weapons.Weapons)
        {
            foreach (WeaponStat stat in weapon.Data.upgradableStats)
            {
                float amount = upgradeSettings.Amount(stat, Rarity.Common);
                if (amount <= 0f)
                    continue;
                if (stat == WeaponStat.FireRate && weapon.Stats.cooldown <= upgradeSettings.minCooldown)
                    continue;
                candidates.Add(new Offer { weapon = weapon, stat = stat, amount = amount });
            }
        }

        shownCount = Mathf.Min(CardCount, candidates.Count);
        for (int i = 0; i < shownCount; i++)
        {
            int pick = Random.Range(i, candidates.Count);
            (candidates[i], candidates[pick]) = (candidates[pick], candidates[i]);
            shown[i] = candidates[i];
        }
    }

    private void Pick(int index)
    {
        if (index >= shownCount)
            return;

        Offer offer = shown[index];
        offer.weapon.ApplyUpgrade(offer.stat, offer.amount, upgradeSettings);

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
