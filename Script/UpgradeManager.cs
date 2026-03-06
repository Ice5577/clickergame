using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ─── Data container (กำหนดค่าใน Inspector) ──────────────────────────────────

[System.Serializable]
public class UpgradeData
{
    public string upgradeName;   // ชื่อ upgrade เช่น "Honey Bee"
    public string icon;          // symbol แสดงใน UI
    public double baseCost;      // ราคาเริ่มต้น
    public float  costMultiplier = 1.15f; // ราคาเพิ่มขึ้น x1.15 ต่อ level
    public double dpsPerLevel;   // seeds/sec ที่ได้ต่อ level
    public double clickBonus;    // click power ที่ได้ต่อ level
    public double unlockAt;      // totalSeeds ที่ต้องมีก่อนปลดล็อก
}

[System.Serializable]
public class UpgradeInstance
{
    public UpgradeData data;
    public int         level;

    /// <summary>ราคาซื้อ level ถัดไป</summary>
    public double CurrentCost =>
        System.Math.Floor(data.baseCost * System.Math.Pow(data.costMultiplier, level));

    /// <summary>ปลดล็อกแล้วหรือยัง</summary>
    public bool IsUnlocked(double totalSeeds) =>
        totalSeeds >= data.unlockAt || level > 0;
}

// ─── Manager ─────────────────────────────────────────────────────────────────

/// <summary>
/// UpgradeManager — จัดการรายการ upgrades ทั้งหมด
/// สร้าง UI card ให้แต่ละ upgrade และจัดการการซื้อ
/// </summary>
public class UpgradeManager : MonoBehaviour
{
    public static UpgradeManager Instance { get; private set; }

    [Header("Upgrade Definitions")]
    public List<UpgradeData> upgradeDefinitions; // กำหนดใน Inspector

    [Header("UI")]
    public Transform upgradeListParent; // parent object ใน ScrollView
    public GameObject upgradeCardPrefab; // prefab ของแต่ละ card

    [HideInInspector]
    public List<UpgradeInstance> upgrades = new();

    private List<UpgradeCardUI> cards = new();

    // ─── Unity lifecycle ──────────────────────────────────────────────────────

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        InitUpgrades();
        SpawnCards();
    }

    // ─── Setup ───────────────────────────────────────────────────────────────

    void InitUpgrades()
    {
        upgrades.Clear();
        foreach (var def in upgradeDefinitions)
            upgrades.Add(new UpgradeInstance { data = def, level = 0 });
    }

    void SpawnCards()
    {
        foreach (Transform child in upgradeListParent)
            Destroy(child.gameObject);

        cards.Clear();

        for (int i = 0; i < upgrades.Count; i++)
        {
            var go   = Instantiate(upgradeCardPrefab, upgradeListParent);
            var card = go.GetComponent<UpgradeCardUI>();
            int idx  = i; // capture for lambda

            card.Setup(upgrades[i]);
            card.buyButton.onClick.AddListener(() => TryBuy(idx));
            cards.Add(card);
        }
    }

    // ─── Buy logic ───────────────────────────────────────────────────────────

    /// <summary>พยายามซื้อ upgrade — return true ถ้าสำเร็จ</summary>
    public bool TryBuy(int index)
    {
        var upg = upgrades[index];

        if (!upg.IsUnlocked(GameManager.Instance.totalSeeds)) return false;
        if (!GameManager.Instance.SpendSeeds(upg.CurrentCost))   return false;

        upg.level++;
        GameManager.Instance.RecalculateStats();
        cards[index].Refresh(upg);

        // Toast notification
        UIManager.Instance?.ShowToast($"{upg.data.icon} {upg.data.upgradeName} lv {upg.level}");
        return true;
    }

    /// <summary>Refresh ทุก card (ปุ่ม active/disabled)</summary>
    public void RefreshButtons()
    {
        for (int i = 0; i < upgrades.Count; i++)
            cards[i].Refresh(upgrades[i]);
    }

    /// <summary>Reset ทุก upgrade กลับ level 0 (ใช้ตอน prestige)</summary>
    public void ResetAll()
    {
        foreach (var upg in upgrades) upg.level = 0;
        RefreshButtons();
    }
}

// ─── Card UI helper ───────────────────────────────────────────────────────────

/// <summary>ควบคุม UI ของ upgrade card แต่ละใบ</summary>
public class UpgradeCardUI : MonoBehaviour
{
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI levelText;
    public TextMeshProUGUI costText;
    public Button          buyButton;
    public GameObject      lockedOverlay; // แสดงเมื่อยังไม่ปลดล็อก

    public void Setup(UpgradeInstance upg)
    {
        nameText.text = $"{upg.data.icon}  {upg.data.upgradeName}";
        Refresh(upg);
    }

    public void Refresh(UpgradeInstance upg)
    {
        bool unlocked = upg.IsUnlocked(GameManager.Instance.totalSeeds);
        bool canAfford = GameManager.Instance.seeds >= upg.CurrentCost;

        levelText.text   = upg.level > 0 ? $"lv {upg.level}" : "";
        costText.text    = unlocked ? GameManager.FormatNumber(upg.CurrentCost) + " seeds" : $"unlocks at {GameManager.FormatNumber(upg.data.unlockAt)}";
        buyButton.interactable = unlocked && canAfford;
        if (lockedOverlay) lockedOverlay.SetActive(!unlocked);
    }
}
