using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// GameManager — จัดการ state หลักของเกมทั้งหมด (seeds, clicks, combo, prestige)
/// เป็น Singleton เข้าถึงได้จากทุก script ผ่าน GameManager.Instance
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Core Stats")]
    public double seeds;          // seeds ที่มีอยู่ตอนนี้
    public double totalSeeds;     // seeds สะสมตลอดเกม
    public int    totalClicks;    // จำนวนครั้งที่คลิก
    public double seedsPerSecond; // passive income
    public double clickPower;     // power ต่อ 1 click
    public double multiplier = 1; // bonus multiplier จาก upgrades

    [Header("Prestige")]
    public int    prestigeLevel;  // จำนวนครั้งที่ prestige
    public double prestigeBonus = 1; // bonus คูณจาก prestige (1 + level * 0.5)

    [Header("Combo")]
    public float combo     = 1f;  // streak multiplier สูงสุด 10x
    public float comboTimer;      // นับถอยหลัง ถ้าหมดเวลา combo ลด

    [Header("UI References")]
    public TextMeshProUGUI seedCountText;
    public TextMeshProUGUI seedsPerSecText;
    public TextMeshProUGUI comboText;

    private const float COMBO_DURATION  = 3f;   // วินาทีที่ combo คงอยู่
    private const float COMBO_INCREMENT = 0.2f; // combo เพิ่มขึ้นต่อ click
    private const float COMBO_DECAY     = 0.3f; // combo ลดต่อวินาทีเมื่อหมดเวลา

    // ─── Unity lifecycle ────────────────────────────────────────────────────

    void Awake()
    {
        // Singleton pattern
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        SaveSystem.Load(); // โหลด save data ตอนเริ่มเกม
        RecalculateStats();
        UpdateUI();
    }

    void Update()
    {
        // Passive income — คิดตาม deltaTime
        double income = seedsPerSecond * multiplier * prestigeBonus * Time.deltaTime;
        AddSeeds(income);

        // Combo decay
        if (comboTimer > 0)
            comboTimer -= Time.deltaTime;
        else
            combo = Mathf.Max(1f, combo - COMBO_DECAY * Time.deltaTime);

        UpdateUI();
    }

    // ─── Core actions ────────────────────────────────────────────────────────

    /// <summary>เรียกเมื่อผู้เล่นคลิกดอกไม้</summary>
    public void OnFlowerClick()
    {
        bool isCrit = Random.value < (0.05f + combo * 0.01f);
        float critMult = isCrit ? 3f : 1f;

        double power = clickPower * multiplier * prestigeBonus * combo * critMult;
        AddSeeds(power);
        totalClicks++;

        // เพิ่ม combo
        combo      = Mathf.Min(combo + COMBO_INCREMENT, 10f);
        comboTimer = COMBO_DURATION;

        // แจ้ง UpgradeManager ให้ refresh ปุ่ม
        UpgradeManager.Instance?.RefreshButtons();

        // แจ้ง GrowthManager ตรวจ stage
        GrowthManager.Instance?.CheckStage();

        // เล่น sound + particle
        AudioManager.Instance?.PlayClick(isCrit);
        ParticleManager.Instance?.SpawnClickEffect(isCrit, power);
    }

    /// <summary>เพิ่ม seeds และ totalSeeds พร้อมกัน</summary>
    public void AddSeeds(double amount)
    {
        seeds      += amount;
        totalSeeds += amount;
    }

    /// <summary>ใช้ seeds (ซื้อ upgrade) — return false ถ้าไม่พอ</summary>
    public bool SpendSeeds(double cost)
    {
        if (seeds < cost) return false;
        seeds -= cost;
        return true;
    }

    /// <summary>คำนวณ seedsPerSecond และ clickPower จาก upgrades ทั้งหมด</summary>
    public void RecalculateStats()
    {
        seedsPerSecond = 0;
        clickPower     = 1;

        if (UpgradeManager.Instance == null) return;

        foreach (var upg in UpgradeManager.Instance.upgrades)
        {
            int lvl = upg.level;
            seedsPerSecond += upg.data.dpsPerLevel * lvl;
            clickPower     += upg.data.clickBonus  * lvl;
        }

        // bonus multiplier ทุก 10 upgrade levels รวม
        int totalLevels = 0;
        foreach (var upg in UpgradeManager.Instance.upgrades)
            totalLevels += upg.level;

        multiplier = 1.0 + Mathf.Floor(totalLevels / 10f) * 0.1f;
    }

    // ─── Prestige ────────────────────────────────────────────────────────────

    /// <summary>New Season — reset เกม แต่เพิ่ม prestige bonus</summary>
    public void Prestige()
    {
        prestigeLevel++;
        prestigeBonus = 1.0 + prestigeLevel * 0.5;

        seeds      = 0;
        totalSeeds = 0;
        totalClicks = 0;
        combo       = 1f;

        UpgradeManager.Instance?.ResetAll();
        GrowthManager.Instance?.ResetToStage(0);
        RecalculateStats();
        SaveSystem.Save();
    }

    // ─── UI ──────────────────────────────────────────────────────────────────

    void UpdateUI()
    {
        if (seedCountText)
            seedCountText.text = FormatNumber(seeds);

        if (seedsPerSecText)
            seedsPerSecText.text = FormatNumber(seedsPerSecond * multiplier * prestigeBonus) + "/s";

        if (comboText)
        {
            comboText.text    = combo > 1.6f ? $"· bloom ×{combo:F1}" : "";
            comboText.enabled = combo > 1.6f;
        }
    }

    // ─── Helpers ─────────────────────────────────────────────────────────────

    /// <summary>แปลงตัวเลขใหญ่ให้อ่านง่าย เช่น 1500 → "1.5K"</summary>
    public static string FormatNumber(double n)
    {
        if (n >= 1e12) return $"{n / 1e12:F2}T";
        if (n >= 1e9)  return $"{n / 1e9:F2}B";
        if (n >= 1e6)  return $"{n / 1e6:F2}M";
        if (n >= 1e3)  return $"{n / 1e3:F1}K";
        return $"{(long)n}";
    }
}
