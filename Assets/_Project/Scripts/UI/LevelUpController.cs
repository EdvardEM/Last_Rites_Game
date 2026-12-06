using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// On level-up: pause, show 3 cards, apply the pick, resume. Queues several level-ups in a row.
/// Free slot -> UpgradeSettings.newWeaponCards new-weapon cards (random weapon + rarity), rest =
/// upgrades for held weapons. Slots full -> upgrade cards only. Each card rolls its own rarity.
/// A 4th card (rightmost) offers an artifact: new while an artifact slot is free, else an upgrade of a
/// held one below max level (ArtifactInventory.Roll). No rarity, artifact colour. None left = a 4th weapon card
/// instead: a level-up always shows 4 cards (user 2026-12-06, see RollOffers).
/// Boss rewards use the same cards and go before queued level-ups: every Archfiend kill = pick a held
/// weapon (scythe too) to raise one rarity tier; once every held weapon is Legendary, every weapon
/// gets a Legendary upgrade instead (cards list them, any click applies all).
/// Relic chests (elite drops) queue with the boss rewards: RelicChestScreen spins a reel onto a relic;
/// Multicast Madness then shows one card per weapon without multicast. No relic left = Legendary upgrades.
/// </summary>
public class LevelUpController : MonoBehaviour
{
    [System.Serializable]
    public struct Card
    {
        public Button button;
        public Text title;
        public Text description;
        [Tooltip("Small rarity line above the title (optional: else the rarity goes into the description).")]
        public Text rarity;
        [Tooltip("Fluid column visuals (optional: else the button image is tinted).")]
        public UpgradeColumn column;
        [Tooltip("Item pixel-art icon (weapon / artifact on the card). Optional.")]
        public Image icon;
    }

    /// <summary>RarityUp = boss pick (slot + next rarity). BossUpgrade = one of the "all weapons" boss upgrades.</summary>
    private enum OfferKind { Upgrade, NewWeapon, Multicast, RarityUp, BossUpgrade, Artifact }

    /// <summary>Queued reward: Archfiend drop, Legendary upgrade cards (empty chest), or a relic chest.</summary>
    private enum RewardKind { BossReward, LegendaryUpgrades, RelicChest }

    private struct Offer
    {
        public OfferKind kind;
        public Rarity rarity;
        public WeaponData newWeapon;   // NewWeapon
        public int slot;               // Multicast, RarityUp
        public WeaponInstance weapon;  // Upgrade, BossUpgrade
        public WeaponStat stat;        // Upgrade, BossUpgrade
        public float amount;           // Upgrade, BossUpgrade
        public ArtifactData artifact;  // Artifact
    }

    /// <summary>Card objects in the panel: one per weapon slot for boss + multicast picks.</summary>
    private const int CardCount = 4;
    /// <summary>Cards in a normal level-up / upgrade offer.</summary>
    private const int OfferCards = 3;

    [SerializeField] private PlayerExperience experience;
    [SerializeField] private PlayerWeapons weapons;
    [SerializeField] private UpgradeSettings upgradeSettings;
    [Tooltip("Keeps time stopped if the run ended while a card panel was open.")]
    [SerializeField] private GameManager game;
    [SerializeField] private GameObject panel;
    [SerializeField] private Text header;
    [SerializeField] private Card[] cards = new Card[CardCount];
    [Tooltip("How strongly the rarity colour tints the card background (0-1).")]
    [Range(0f, 1f)] [SerializeField] private float rarityTint = 0.45f;
    [Header("Card layout (centred row)")]
    [SerializeField] private float cardWidthFor3 = 380f;
    [SerializeField] private float cardWidthFor4 = 340f;
    [SerializeField] private float cardGap = 50f;
    [Header("Relics")]
    [SerializeField] private RelicInventory relics;
    [SerializeField] private RelicChestScreen relicScreen;
    [Header("Artifacts")]
    [SerializeField] private ArtifactInventory artifacts;

    private readonly List<Offer> candidates = new();
    private readonly List<RewardKind> pendingRewards = new();
    private bool showingReward;
    private readonly List<WeaponData> newWeaponPool = new();
    private readonly Offer[] shown = new Offer[CardCount];
    private Color[] cardBaseColors;
    private int shownCount;
    private int pendingLevelUps;
    private readonly List<RelicData> pendingChestRelics = new(); // one per queued chest (null = roll)
    private readonly List<int> multicastSlots = new();
    private RelicData multicastRelic;

    /// <summary>Card panel or relic reel open (game paused, music low-passed).</summary>
    public bool IsOpen => (panel != null && panel.activeSelf) || (relicScreen != null && relicScreen.IsOpen);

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

    private bool RunOver => game != null && game.IsGameOver;

    private static readonly int UiTimeId = Shader.PropertyToID("_SurvivorsUiTime");
    [Tooltip("Seconds between columns filling up when the cards appear.")]
    [SerializeField] private float fillStagger = 0.08f;

    private void Update()
    {
        // UI shaders animate on unscaled time: the card screen runs at timeScale 0.
        if (IsOpen)
            Shader.SetGlobalFloat(UiTimeId, Time.unscaledTime);
    }

    private void OnLeveledUp(int level)
    {
        if (RunOver)
            return;
        pendingLevelUps++;
        if (!IsOpen)
            ShowNext();
    }

    /// <summary>Boss killed (any appearance): queue the rarity-up pick (or all-weapon upgrades).</summary>
    public void ShowBossReward(int appearance)
    {
        if (RunOver)
            return;
        pendingRewards.Add(RewardKind.BossReward);
        if (!IsOpen)
            ShowNext();
    }

    /// <summary>
    /// Relic chest picked up: queue the reel. <paramref name="forced"/> = land on this relic (tests);
    /// null = random offerable relic.
    /// </summary>
    public void ShowRelicChest(RelicData forced = null)
    {
        if (RunOver)
            return;
        pendingRewards.Add(RewardKind.RelicChest);
        pendingChestRelics.Add(forced);
        if (!IsOpen)
            ShowNext();
    }

    private void ShowNext()
    {
        showingReward = false;
        while (pendingRewards.Count > 0 && !showingReward)
        {
            RewardKind reward = pendingRewards[0];
            pendingRewards.RemoveAt(0);
            if (reward == RewardKind.RelicChest)
            {
                RelicData forced = pendingChestRelics.Count > 0 ? pendingChestRelics[0] : null;
                if (pendingChestRelics.Count > 0)
                    pendingChestRelics.RemoveAt(0);
                // Rolled when the reel starts (after earlier chests granted theirs): never a relic already held.
                RelicData relic = relics == null ? null
                    : forced != null && relics.CanOffer(forced) ? forced : relics.Roll();
                if (relic != null && relicScreen != null)
                {
                    BeginRelicReel(relic);
                    return;
                }
                RollLegendaryUpgrades(); // no relic left to find
                showingReward = shownCount > 0;
                if (showingReward)
                    header.text = "Reliquary empty! Pick Legendary upgrade.";
                continue;
            }
            if (reward == RewardKind.BossReward)
            {
                bool allLegendary = RollBossReward();
                showingReward = shownCount > 0;
                if (showingReward)
                    header.text = allLegendary
                        ? "Archfiend dead! All upgraded."
                        : "Archfiend dead! Raise rarity.";
                continue;
            }
            RollLegendaryUpgrades();
            showingReward = shownCount > 0;
            if (showingReward)
                header.text = "Pick Legendary upgrade.";
        }

        if (!showingReward)
        {
            if (pendingLevelUps <= 0)
            {
                Close();
                return;
            }
            RollOffers();
            if (shownCount == 0)
            {
                // Nothing to offer: skip silently.
                pendingLevelUps = 0;
                Close();
                return;
            }
            header.text = "Upgrade your arsenal"; // user 2026-12-06 (was "Level N. Pick one.")
        }

        DisplayCards();
    }

    private void BeginRelicReel(RelicData relic)
    {
        Time.timeScale = 0f;
        panel.SetActive(false);
        Shader.SetGlobalFloat(UiTimeId, Time.unscaledTime);
        RelicSettings rs = relics != null ? relics.Settings : null;
        relicScreen.Show(relic, rs != null ? rs.relicPool : null,
                         rs != null ? rs.spinTime : 2.6f, rs != null ? rs.reelLength : 30, OnRelicClaimed);
    }

    private void OnRelicClaimed(RelicData relic)
    {
        if (relics != null)
            relics.Grant(relic);
        if (relic.kind == RelicKind.MulticastMadness && relics != null)
        {
            relics.MulticastCandidates(multicastSlots);
            shownCount = 0;
            multicastRelic = relic;
            for (int i = 0; i < multicastSlots.Count && shownCount < CardCount; i++)
                shown[shownCount++] = new Offer { kind = OfferKind.Multicast, rarity = relic.rarity, slot = multicastSlots[i] };
            if (shownCount > 0)
            {
                showingReward = true;
                header.text = $"{relic.displayName}! Pick weapon.";
                DisplayCards();
                return;
            }
        }
        ShowNext();
    }

    private void DisplayCards()
    {
        Time.timeScale = 0f;

        LayoutCards();
        for (int i = 0; i < cards.Length; i++)
        {
            bool used = i < shownCount;
            cards[i].button.gameObject.SetActive(used);
            if (!used)
                continue;
            FillCard(i, shown[i]);
            if (cards[i].column != null)
                cards[i].column.PlayFill(i * fillStagger);
        }

        Shader.SetGlobalFloat(UiTimeId, Time.unscaledTime);
        panel.SetActive(true);
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(cards[0].button.gameObject);
    }

    /// <summary>The item the card is about: new weapon, upgraded / multicast / rarity-up weapon, or artifact.</summary>
    private Sprite OfferIcon(in Offer offer)
    {
        switch (offer.kind)
        {
            case OfferKind.Artifact:
                return offer.artifact != null ? offer.artifact.icon : null;
            case OfferKind.NewWeapon:
                return offer.newWeapon != null ? offer.newWeapon.icon : null;
            case OfferKind.RarityUp:
            case OfferKind.Multicast:
                return offer.slot >= 0 && offer.slot < weapons.Weapons.Count ? weapons.Weapons[offer.slot].Data.icon : null;
            default:
                return offer.weapon != null ? offer.weapon.Data.icon : null;
        }
    }

    private void FillCard(int index, in Offer offer)
    {
        Card card = cards[index];
        bool isArtifact = offer.kind == OfferKind.Artifact;
        Color rarityColor = isArtifact && artifacts != null ? artifacts.CardColor : upgradeSettings.RarityColor(offer.rarity);
        string rarityName = RarityName(offer.rarity);
        // With a rarity label the description stays plain; without one the tag goes into the text.
        string tag = card.rarity != null
            ? ""
            : $"<color=#{ColorUtility.ToHtmlStringRGB(rarityColor)}><b>{rarityName}</b></color>\n";
        float mult = upgradeSettings.Tier(offer.rarity).weaponDamageMultiplier;
        string label;

        if (isArtifact)
        {
            ArtifactData a = offer.artifact;
            int level = artifacts != null ? artifacts.Level(a) : 0;
            label = level == 0 ? "ARTIFACT · NEW" : $"ARTIFACT · LV {level} → {level + 1}";
            card.title.text = a.displayName;
            string bonus = level == 0
                ? $"{a.statLabel} {a.BonusText(1)}"
                : $"{a.statLabel} {a.BonusText(level)} → {a.BonusText(level + 1)}";
            string cap = level + 1 >= a.MaxLevel ? "\nMax level." : "";
            card.description.text = $"{bonus}{cap}";
        }
        else if (offer.kind == OfferKind.NewWeapon)
        {
            string bonus = mult > 1.001f ? $"\nDamage x{mult:0.##}" : "";
            label = $"{WeaponTag}NEW · {rarityName}";
            card.title.text = offer.newWeapon.displayName;
            card.description.text = $"{tag}{offer.newWeapon.description}{bonus}";
        }
        else if (offer.kind == OfferKind.RarityUp)
        {
            WeaponInstance w = weapons.Weapons[offer.slot];
            float oldMult = upgradeSettings.Tier(w.Rarity).weaponDamageMultiplier;
            label = $"{WeaponTag}{RarityName(w.Rarity)} → {rarityName}";
            card.title.text = WeaponSlotsHud.Describe(w);
            card.description.text = $"{tag}Rarity up.\nDamage x{oldMult:0.##} → x{mult:0.##}";
        }
        else if (offer.kind == OfferKind.Multicast)
        {
            int extra = multicastRelic != null ? multicastRelic.extraCasts : 1;
            float recastDamage = multicastRelic != null ? multicastRelic.recastDamage : 1f;
            label = $"{WeaponTag}MULTICAST";
            card.title.text = WeaponSlotsHud.Describe(weapons.Weapons[offer.slot]);
            string casts = extra == 1 ? "Casts its attack twice." : $"Casts its attack {extra + 1} times.";
            string weaker = recastDamage < 0.999f ? $"\nRepeat: {recastDamage * 100f:0}% damage." : "";
            card.description.text = $"{tag}{casts}{weaker}";
        }
        else if (offer.kind == OfferKind.BossUpgrade)
        {
            label = $"{WeaponTag}ALL · {rarityName}";
            card.title.text = offer.weapon.Data.displayName;
            card.description.text = $"{tag}{WeaponInstance.Describe(offer.stat, offer.amount)}";
        }
        else
        {
            label = $"{WeaponTag}{rarityName}";
            card.title.text = offer.weapon.Data.displayName;
            card.description.text = $"{tag}{WeaponInstance.Describe(offer.stat, offer.amount)}";
        }

        if (card.icon != null)
        {
            Sprite icon = OfferIcon(offer);
            card.icon.sprite = icon;
            card.icon.enabled = icon != null;
        }

        if (card.rarity != null)
        {
            card.rarity.text = label;
            card.rarity.color = Color.Lerp(rarityColor, Color.white, 0.35f);
        }

        if (card.column != null)
            card.column.SetRarityColor(rarityColor);
        else if (card.button.image != null)
            card.button.image.color = Color.Lerp(cardBaseColors[index], rarityColor, rarityTint);
    }

    /// <summary>Centre the used cards in one row; narrower cards when 4 are shown.</summary>
    private void LayoutCards()
    {
        int n = Mathf.Min(shownCount, cards.Length);
        if (n <= 0)
            return;
        float width = n >= 4 ? cardWidthFor4 : cardWidthFor3;
        float step = width + cardGap;
        for (int i = 0; i < n; i++)
        {
            var rt = (RectTransform)cards[i].button.transform;
            Vector2 size = rt.sizeDelta;
            size.x = width;
            rt.sizeDelta = size;
            Vector2 pos = rt.anchoredPosition;
            pos.x = (i - (n - 1) * 0.5f) * step;
            rt.anchoredPosition = pos;
        }
    }

    private float RarityLuck => relics != null ? relics.RarityLuck : 0f;

    /// <summary>Category at the start of every weapon card's tag line, like "ARTIFACT · NEW" (user 2026-12-06).</summary>
    private const string WeaponTag = "WEAPON · ";

    public static string RarityName(Rarity rarity) => rarity switch
    {
        Rarity.Common => "COMMON",
        Rarity.Rare => "RARE",
        Rarity.Epic => "EPIC",
        _ => "LEGENDARY",
    };

    /// <summary>
    /// Normal level-up: always 4 cards when anything can be offered (user 2026-12-06). 3 weapon cards (new weapons +
    /// upgrades) + the artifact card on the right; no artifact left to offer (all maxed / none fit) = a 4th weapon card.
    /// Still short: more new weapons, then extra artifacts, then an upgrade stat already on a card (another rarity).
    /// </summary>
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

        ArtifactData artifact = artifacts != null ? artifacts.Roll() : null;
        int weaponCards = artifact != null ? OfferCards : CardCount;

        int wantNew = Mathf.Min(upgradeSettings.newWeaponCards, newWeaponPool.Count, weaponCards);
        int nextNew = 0;
        while (shownCount < wantNew)
            AddNewWeaponOffer(newWeaponPool[nextNew++]);

        // Rest: upgrades for held weapons.
        while (shownCount < weaponCards && TryAddUpgradeOffer(false))
        {
        }

        // Upgrades ran out (everything capped): fill with more new weapons if any.
        while (shownCount < weaponCards && nextNew < newWeaponPool.Count)
            AddNewWeaponOffer(newWeaponPool[nextNew++]);

        // Mix positions so new weapons are not always on the left.
        for (int i = shownCount - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (shown[i], shown[j]) = (shown[j], shown[i]);
        }

        // Artifact card (always rightmost).
        if (artifact != null && shownCount < CardCount)
            shown[shownCount++] = new Offer { kind = OfferKind.Artifact, artifact = artifact };

        // Still short of 4: other artifacts, then repeat an upgrade stat (last resort, rare: few upgradable stats).
        while (shownCount < CardCount && TryAddExtraArtifact())
        {
        }
        while (shownCount < CardCount && TryAddUpgradeOffer(true))
        {
        }
    }

    /// <summary>One more artifact card that is not on the table yet (random tries, Roll picks among offerable ones).</summary>
    private bool TryAddExtraArtifact()
    {
        if (artifacts == null)
            return false;
        for (int attempt = 0; attempt < 12; attempt++)
        {
            ArtifactData a = artifacts.Roll();
            if (a == null)
                return false;
            bool onTable = false;
            for (int i = 0; i < shownCount; i++)
                if (shown[i].kind == OfferKind.Artifact && shown[i].artifact == a)
                    onTable = true;
            if (onTable)
                continue;
            shown[shownCount++] = new Offer { kind = OfferKind.Artifact, artifact = a };
            return true;
        }
        return false;
    }

    /// <summary>
    /// Archfiend drop. One RarityUp card per held weapon below Legendary. All Legendary: one random
    /// Legendary upgrade per weapon (BossUpgrade, all applied on pick). Returns true for the latter.
    /// </summary>
    private bool RollBossReward()
    {
        shownCount = 0;
        for (int slot = 0; slot < weapons.Weapons.Count && shownCount < CardCount; slot++)
        {
            Rarity r = weapons.Weapons[slot].Rarity;
            if (r < Rarity.Legendary)
                shown[shownCount++] = new Offer { kind = OfferKind.RarityUp, rarity = r + 1, slot = slot };
        }
        if (shownCount > 0)
            return false;

        foreach (WeaponInstance weapon in weapons.Weapons)
        {
            if (shownCount >= CardCount)
                break;
            CollectUpgrades(Rarity.Legendary, weapon);
            if (candidates.Count == 0)
                continue; // every stat capped on this weapon
            Offer pick = candidates[Random.Range(0, candidates.Count)];
            pick.kind = OfferKind.BossUpgrade;
            shown[shownCount++] = pick;
        }
        return true;
    }

    private void RollLegendaryUpgrades()
    {
        shownCount = 0;
        while (shownCount < OfferCards)
        {
            CollectUpgrades(Rarity.Legendary);
            if (candidates.Count == 0)
                break;
            shown[shownCount++] = candidates[Random.Range(0, candidates.Count)];
        }
    }

    private void AddNewWeaponOffer(WeaponData data)
    {
        shown[shownCount++] = new Offer
        {
            kind = OfferKind.NewWeapon,
            rarity = upgradeSettings.RollRarity(RarityLuck),
            newWeapon = data,
        };
    }

    /// <param name="allowRepeat">Also offer a (weapon, stat) already on a card (filler when nothing else is left).</param>
    private bool TryAddUpgradeOffer(bool allowRepeat)
    {
        Rarity rarity = upgradeSettings.RollRarity(RarityLuck);
        CollectUpgrades(rarity, null, allowRepeat);
        // Rolled rarity has nothing to give (e.g. Pierce/Count only exist at Rare+): fall back to Common.
        if (candidates.Count == 0 && rarity != Rarity.Common)
            CollectUpgrades(Rarity.Common, null, allowRepeat);
        if (candidates.Count == 0)
            return false;

        shown[shownCount++] = candidates[Random.Range(0, candidates.Count)];
        return true;
    }

    /// <param name="only">Just this weapon (boss all-weapon upgrades); null = every held weapon.</param>
    private void CollectUpgrades(Rarity rarity, WeaponInstance only = null, bool allowRepeat = false)
    {
        candidates.Clear();
        foreach (WeaponInstance weapon in weapons.Weapons)
        {
            if (only != null && weapon != only)
                continue;
            foreach (WeaponStat stat in weapon.Data.upgradableStats)
            {
                float amount = upgradeSettings.Amount(stat, rarity);
                if (amount <= 0f || !weapon.CanUpgrade(stat, upgradeSettings) || (!allowRepeat && IsShown(weapon, stat)))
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
        float mult = upgradeSettings.Tier(offer.rarity).weaponDamageMultiplier;
        switch (offer.kind)
        {
            case OfferKind.NewWeapon:
                weapons.AddWeapon(offer.newWeapon, offer.rarity, mult);
                break;
            case OfferKind.RarityUp:
                weapons.UpgradeRarity(offer.slot, upgradeSettings);
                break;
            case OfferKind.BossUpgrade:
                // Every weapon gets its card's upgrade, whichever card was clicked.
                for (int i = 0; i < shownCount; i++)
                    if (shown[i].kind == OfferKind.BossUpgrade)
                        weapons.ApplyUpgrade(shown[i].weapon, shown[i].stat, shown[i].amount, upgradeSettings);
                break;
            case OfferKind.Artifact:
                if (artifacts != null)
                    artifacts.Grant(offer.artifact);
                break;
            case OfferKind.Multicast:
                if (multicastRelic != null)
                    weapons.AddMulticast(offer.slot, multicastRelic.extraCasts, multicastRelic.recastDelay,
                                        multicastRelic.recastDamage);
                multicastRelic = null;
                break;
            default:
                weapons.ApplyUpgrade(offer.weapon, offer.stat, offer.amount, upgradeSettings);
                break;
        }

        // A boss reward pick does not use up a level-up.
        if (!showingReward)
            pendingLevelUps = Mathf.Max(0, pendingLevelUps - 1);

        if (pendingRewards.Count > 0 || pendingLevelUps > 0)
        {
            ShowNext();
            return;
        }
        Close();
    }

    private void Close()
    {
        showingReward = false;
        panel.SetActive(false);
        if (relicScreen != null)
            relicScreen.Hide();
        if (game == null || !game.IsGameOver)
            Time.timeScale = 1f;
    }
}
