using UnityEngine;

/// <summary>
/// SaveSystem — บันทึกและโหลด game state ผ่าน PlayerPrefs
/// (สำหรับโปรเจกต์ใหญ่ขึ้นควรใช้ JSON + File แทน)
/// </summary>
public static class SaveSystem
{
    // key constants — ป้องกัน typo
    private const string KEY_SEEDS          = "seeds";
    private const string KEY_TOTAL          = "totalSeeds";
    private const string KEY_CLICKS         = "totalClicks";
    private const string KEY_PRESTIGE_LVL   = "prestigeLevel";
    private const string KEY_PRESTIGE_BONUS = "prestigeBonus";
    private const string KEY_UPG_PREFIX     = "upg_"; // + index

    // ─── Save ─────────────────────────────────────────────────────────────────

    public static void Save()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;

        PlayerPrefs.SetString(KEY_SEEDS,          gm.seeds.ToString("R"));
        PlayerPrefs.SetString(KEY_TOTAL,          gm.totalSeeds.ToString("R"));
        PlayerPrefs.SetInt   (KEY_CLICKS,         gm.totalClicks);
        PlayerPrefs.SetInt   (KEY_PRESTIGE_LVL,   gm.prestigeLevel);
        PlayerPrefs.SetFloat (KEY_PRESTIGE_BONUS, (float)gm.prestigeBonus);

        // บันทึก upgrade levels
        var um = UpgradeManager.Instance;
        if (um != null)
            for (int i = 0; i < um.upgrades.Count; i++)
                PlayerPrefs.SetInt(KEY_UPG_PREFIX + i, um.upgrades[i].level);

        // บันทึก milestones
        var mm = MilestoneManager.Instance;
        if (mm != null)
            for (int i = 0; i < mm.milestones.Count; i++)
                PlayerPrefs.SetInt("mile_" + i, mm.milestones[i].completed ? 1 : 0);

        PlayerPrefs.Save();
        Debug.Log("[SaveSystem] Game saved.");
    }

    // ─── Load ─────────────────────────────────────────────────────────────────

    public static void Load()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;

        // ถ้าไม่มี save ข้ามไปเลย
        if (!PlayerPrefs.HasKey(KEY_SEEDS)) return;

        if (double.TryParse(PlayerPrefs.GetString(KEY_SEEDS, "0"), out double s))
            gm.seeds = s;

        if (double.TryParse(PlayerPrefs.GetString(KEY_TOTAL, "0"), out double t))
            gm.totalSeeds = t;

        gm.totalClicks    = PlayerPrefs.GetInt  (KEY_CLICKS,         0);
        gm.prestigeLevel  = PlayerPrefs.GetInt  (KEY_PRESTIGE_LVL,   0);
        gm.prestigeBonus  = PlayerPrefs.GetFloat(KEY_PRESTIGE_BONUS,  1f);

        // โหลด upgrade levels
        var um = UpgradeManager.Instance;
        if (um != null)
            for (int i = 0; i < um.upgrades.Count; i++)
                um.upgrades[i].level = PlayerPrefs.GetInt(KEY_UPG_PREFIX + i, 0);

        // โหลด milestones
        var mm = MilestoneManager.Instance;
        if (mm != null)
            for (int i = 0; i < mm.milestones.Count; i++)
                mm.milestones[i].completed = PlayerPrefs.GetInt("mile_" + i, 0) == 1;

        Debug.Log("[SaveSystem] Game loaded.");
    }

    // ─── Reset ───────────────────────────────────────────────────────────────

    public static void DeleteAll()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
        Debug.Log("[SaveSystem] Save deleted.");
    }
}
