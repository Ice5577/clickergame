using UnityEngine;
using TMPro;
using UnityEngine.UI;

// ─── Stage definition ─────────────────────────────────────────────────────────

[System.Serializable]
public class GrowthStage
{
    public string stageName;     // "seedling", "sprout", ...
    public double seedsRequired; // totalSeeds ที่ต้องมีเพื่อขึ้น stage นี้
    public float  displayScale;  // ขนาดดอกไม้ที่โตขึ้น
    public Color  petalColor;    // สีกลีบดอก
    public int    petalCount;    // จำนวนกลีบ (ใช้ถ้า render procedural)
    public Sprite flowerSprite;  // sprite ของ stage นี้ (ถ้าใช้ 2D sprite แทน procedural)
}

// ─── Manager ─────────────────────────────────────────────────────────────────

/// <summary>
/// GrowthManager — ติดตาม stage ปัจจุบัน, ปรับขนาด/สีดอกไม้,
/// แสดง progress bar ไปยัง stage ถัดไป
/// </summary>
public class GrowthManager : MonoBehaviour
{
    public static GrowthManager Instance { get; private set; }

    [Header("Stage Definitions")]
    public GrowthStage[] stages; // กำหนดใน Inspector ทั้ง 8 stages

    [Header("Flower Object")]
    public Transform flowerTransform;  // object ดอกไม้ใน scene
    public Image     flowerImage;      // Image component (ถ้าใช้ sprite)
    public float     scaleSmoothing = 3f; // ความเร็วของ smooth scale

    [Header("UI")]
    public TextMeshProUGUI stageNameText;
    public Slider          progressBar;
    public Image           progressFill; // เปลี่ยนสีตาม stage

    private int   currentStageIndex = 0;
    private float targetScale       = 1f;

    // ─── Unity lifecycle ──────────────────────────────────────────────────────

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Update()
    {
        // Smooth scale — ค่อยๆ โตขึ้นตาม targetScale
        if (flowerTransform)
        {
            float current = flowerTransform.localScale.x;
            float next    = Mathf.Lerp(current, targetScale, Time.deltaTime * scaleSmoothing);
            flowerTransform.localScale = Vector3.one * next;
        }
    }

    // ─── Stage logic ──────────────────────────────────────────────────────────

    /// <summary>เรียกทุกครั้งที่ click หรือได้ seeds เพื่อเช็คว่าควรขึ้น stage ไหม</summary>
    public void CheckStage()
    {
        double total = GameManager.Instance.totalSeeds;
        int newIdx   = currentStageIndex;

        // หา stage ที่เหมาะสมที่สุด
        for (int i = stages.Length - 1; i >= 0; i--)
        {
            if (total >= stages[i].seedsRequired)
            {
                newIdx = i;
                break;
            }
        }

        if (newIdx != currentStageIndex)
            AdvanceToStage(newIdx);

        UpdateProgressBar();
    }

    void AdvanceToStage(int idx)
    {
        currentStageIndex = idx;
        var stage = stages[idx];

        // ปรับ target scale (smooth ใน Update)
        targetScale = stage.displayScale;

        // เปลี่ยน sprite ถ้าใช้ 2D sprite
        if (flowerImage && stage.flowerSprite)
            flowerImage.sprite = stage.flowerSprite;

        // อัปเดต UI
        if (stageNameText)
            stageNameText.text = $"{stage.stageName}  ·  lv {idx + 1}";

        // เปลี่ยนสี progress bar ตาม stage
        if (progressFill)
            progressFill.color = stage.petalColor;

        // Flash effect
        StartCoroutine(GrowthFlash(stage.petalColor));

        // Toast
        UIManager.Instance?.ShowToast($"· {stage.stageName}!");
    }

    void UpdateProgressBar()
    {
        if (progressBar == null || currentStageIndex >= stages.Length - 1) return;

        double current  = GameManager.Instance.totalSeeds;
        double stageMin = stages[currentStageIndex].seedsRequired;
        double stageMax = stages[currentStageIndex + 1].seedsRequired;
        float  pct      = (float)((current - stageMin) / (stageMax - stageMin));

        progressBar.value = Mathf.Clamp01(pct);
    }

    /// <summary>Reset กลับ stage 0 ตอน prestige</summary>
    public void ResetToStage(int idx)
    {
        currentStageIndex = idx;
        targetScale       = stages[idx].displayScale;

        if (flowerTransform)
            flowerTransform.localScale = Vector3.one * targetScale;

        if (stageNameText)
            stageNameText.text = stages[idx].stageName + " · lv 1";

        if (progressBar) progressBar.value = 0;
    }

    // ─── Coroutine ───────────────────────────────────────────────────────────

    /// <summary>Flash สว่างสั้นๆ ตอนขึ้น stage ใหม่</summary>
    System.Collections.IEnumerator GrowthFlash(Color color)
    {
        // ต้องมี SpriteRenderer หรือ Image ที่ชื่อ FlowerGlow ใน scene
        var glow = GameObject.Find("FlowerGlow")?.GetComponent<Image>();
        if (glow == null) yield break;

        glow.color   = new Color(color.r, color.g, color.b, 0.5f);
        glow.enabled = true;

        float t = 0;
        while (t < 1f)
        {
            t += Time.deltaTime * 1.5f;
            glow.color = new Color(color.r, color.g, color.b, Mathf.Lerp(0.5f, 0f, t));
            yield return null;
        }

        glow.enabled = false;
    }
}
