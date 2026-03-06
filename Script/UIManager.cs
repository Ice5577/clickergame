using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ════════════════════════════════════════════════════════════════════════════
// UIManager — จัดการ screen switching, toast, pause overlay
// ════════════════════════════════════════════════════════════════════════════

/// <summary>
/// UIManager — เปิด/ปิด screens (Menu, Game, Settings, Pause)
/// และแสดง toast notification
/// </summary>
public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("Screens")]
    public GameObject screenMenu;
    public GameObject screenGame;
    public GameObject screenSettings;
    public GameObject screenPause;

    [Header("Toast")]
    public GameObject toastPrefab;   // prefab ที่มี TextMeshProUGUI
    public Transform  toastParent;   // Canvas panel สำหรับ toast
    private const float TOAST_DURATION = 2.4f;

    [Header("Top Bar")]
    public TextMeshProUGUI topSeedsPerSec;
    public TextMeshProUGUI topAllTime;
    public TextMeshProUGUI topBlessing;

    // ─── Unity lifecycle ──────────────────────────────────────────────────────

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Update()
    {
        // ESC key → pause/unpause
        if (Input.GetKeyDown(KeyCode.Escape) && screenGame.activeSelf)
            TogglePause();

        UpdateTopBar();
    }

    // ─── Screen navigation ────────────────────────────────────────────────────

    public void ShowMenu()
    {
        screenMenu.SetActive(true);
        screenGame.SetActive(false);
        screenSettings.SetActive(false);
        screenPause.SetActive(false);
    }

    public void ShowGame()
    {
        screenMenu.SetActive(false);
        screenGame.SetActive(true);
        screenSettings.SetActive(false);
        screenPause.SetActive(false);
        AudioManager.Instance?.PlayMusic();
    }

    public void ShowSettings()
    {
        screenSettings.SetActive(true);
    }

    public void HideSettings()
    {
        screenSettings.SetActive(false);
    }

    public void TogglePause()
    {
        bool isNowPaused = !screenPause.activeSelf;
        screenPause.SetActive(isNowPaused);
        Time.timeScale = isNowPaused ? 0f : 1f; // หยุด Update ทั้งเกมขณะ pause

        if (isNowPaused) AudioManager.Instance?.PauseMusic();
        else             AudioManager.Instance?.ResumeMusic();
    }

    public void QuitGame()
    {
        SaveSystem.Save();
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    // ─── Toast ───────────────────────────────────────────────────────────────

    /// <summary>แสดงข้อความสั้นๆ แบบ fade in/out</summary>
    public void ShowToast(string message)
    {
        if (toastPrefab == null || toastParent == null) return;
        StartCoroutine(ToastCoroutine(message));
    }

    IEnumerator ToastCoroutine(string msg)
    {
        var go   = Instantiate(toastPrefab, toastParent);
        var text = go.GetComponentInChildren<TextMeshProUGUI>();
        var cg   = go.GetComponent<CanvasGroup>() ?? go.AddComponent<CanvasGroup>();

        if (text) text.text = msg;

        // Fade in
        float t = 0;
        while (t < 0.2f) { t += Time.unscaledDeltaTime; cg.alpha = t / 0.2f; yield return null; }
        cg.alpha = 1f;

        yield return new WaitForSecondsRealtime(TOAST_DURATION - 0.5f);

        // Fade out
        t = 0;
        while (t < 0.3f) { t += Time.unscaledDeltaTime; cg.alpha = 1f - t / 0.3f; yield return null; }

        Destroy(go);
    }

    // ─── Top bar ─────────────────────────────────────────────────────────────

    void UpdateTopBar()
    {
        if (!screenGame.activeSelf) return;
        var gm = GameManager.Instance;
        if (gm == null) return;

        double eff = gm.seedsPerSecond * gm.multiplier * gm.prestigeBonus;
        if (topSeedsPerSec) topSeedsPerSec.text = GameManager.FormatNumber(eff) + "/s";
        if (topAllTime)     topAllTime.text     = GameManager.FormatNumber(gm.totalSeeds);
        if (topBlessing)    topBlessing.text    = $"×{gm.prestigeBonus:F1}";
    }
}

// ════════════════════════════════════════════════════════════════════════════
// MilestoneManager — ติดตาม achievements
// ════════════════════════════════════════════════════════════════════════════

[System.Serializable]
public class Milestone
{
    public string id;
    public string icon;
    public string milestoneName;
    public string description;
    public bool   completed;
}

/// <summary>
/// MilestoneManager — เช็ค condition ของแต่ละ milestone ทุก frame
/// และแสดง toast เมื่อ unlock ครั้งแรก
/// </summary>
public class MilestoneManager : MonoBehaviour
{
    public static MilestoneManager Instance { get; private set; }

    public List<Milestone> milestones = new()
    {
        new() { id="s1",   icon="·",  milestoneName="First Sprout",  description="Your very first seed"   },
        new() { id="s100", icon="◦",  milestoneName="Tiny Garden",   description="100 seeds"              },
        new() { id="s1k",  icon="‹›", milestoneName="The Harvest",   description="1,000 seeds"            },
        new() { id="c10",  icon="◇",  milestoneName="Gentle Touch",  description="10 touches"             },
        new() { id="c100", icon="◈",  milestoneName="Green Thumb",   description="100 touches"            },
        new() { id="b5",   icon="*",  milestoneName="Full Bloom",    description="×5 bloom streak"        },
        new() { id="g5",   icon="◉",  milestoneName="Thriving",      description="5 seeds/sec"            },
        new() { id="p1",   icon="◁",  milestoneName="New Season",    description="Complete first season"  },
        new() { id="s1m",  icon="▲",  milestoneName="Ancient Grove", description="One million seeds"      },
    };

    public Transform milestoneListParent;
    public GameObject milestoneRowPrefab;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start() => RefreshUI();

    void Update() => CheckAll();

    // ─── Check logic ──────────────────────────────────────────────────────────

    void CheckAll()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;

        foreach (var m in milestones)
        {
            if (m.completed) continue;
            if (ShouldUnlock(m.id, gm))
            {
                m.completed = true;
                UIManager.Instance?.ShowToast($"{m.icon} {m.milestoneName}");
                RefreshUI();
            }
        }
    }

    bool ShouldUnlock(string id, GameManager gm) => id switch
    {
        "s1"   => gm.totalSeeds  >= 1,
        "s100" => gm.totalSeeds  >= 100,
        "s1k"  => gm.totalSeeds  >= 1000,
        "c10"  => gm.totalClicks >= 10,
        "c100" => gm.totalClicks >= 100,
        "b5"   => gm.combo       >= 5f,
        "g5"   => gm.seedsPerSecond * gm.multiplier >= 5,
        "p1"   => gm.prestigeLevel >= 1,
        "s1m"  => gm.totalSeeds  >= 1_000_000,
        _      => false
    };

    // ─── UI ──────────────────────────────────────────────────────────────────

    void RefreshUI()
    {
        if (milestoneListParent == null || milestoneRowPrefab == null) return;

        foreach (Transform child in milestoneListParent) Destroy(child.gameObject);

        foreach (var m in milestones)
        {
            var go = Instantiate(milestoneRowPrefab, milestoneListParent);
            var texts = go.GetComponentsInChildren<TextMeshProUGUI>();
            if (texts.Length >= 2)
            {
                texts[0].text = $"{m.icon}  {m.milestoneName}";
                texts[1].text = m.description;
            }
            // หรี่แถวที่ยังไม่ unlock
            var cg = go.GetComponent<CanvasGroup>() ?? go.AddComponent<CanvasGroup>();
            cg.alpha = m.completed ? 1f : 0.25f;
        }
    }
}

// ════════════════════════════════════════════════════════════════════════════
// ParticleManager — spawn floating text และ petal particles
// ════════════════════════════════════════════════════════════════════════════

/// <summary>
/// ParticleManager — สร้าง floating text "+123" และ petal particles ตอนคลิก
/// </summary>
public class ParticleManager : MonoBehaviour
{
    public static ParticleManager Instance { get; private set; }

    public GameObject floatTextPrefab; // prefab ที่มี TextMeshProUGUI + animation
    public GameObject petalPrefab;     // petal particle prefab
    public Transform  effectParent;    // Canvas layer สำหรับ effects
    public Camera     mainCamera;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    /// <summary>เรียกตอนคลิก — spawn floating number และ petals</summary>
    public void SpawnClickEffect(bool isCrit, double amount)
    {
        if (!GameManager.Instance.seeds.Equals(GameManager.Instance.seeds)) return; // NaN guard

        // Floating text
        if (floatTextPrefab && effectParent)
        {
            Vector2 pos = GetFlowerScreenPos() + new Vector2(Random.Range(-30f, 30f), 0);
            var go   = Instantiate(floatTextPrefab, effectParent);
            var rect = go.GetComponent<RectTransform>();
            var text = go.GetComponentInChildren<TextMeshProUGUI>();

            rect.anchoredPosition = pos;
            text.text  = (isCrit ? "* " : "+") + GameManager.FormatNumber(amount);
            text.color = isCrit ? new Color(0.83f, 0.45f, 0.29f) : new Color(0.29f, 0.49f, 0.35f);
            text.fontSize = isCrit ? 22 : 18;

            Destroy(go, 0.9f);
        }

        // Petals
        if (petalPrefab && effectParent)
        {
            int count = isCrit ? 6 : 3;
            for (int i = 0; i < count; i++)
            {
                var go   = Instantiate(petalPrefab, effectParent);
                var rect = go.GetComponent<RectTransform>();
                rect.anchoredPosition = GetFlowerScreenPos()
                    + new Vector2(Random.Range(-40f, 40f), Random.Range(-40f, 40f));
                Destroy(go, 0.8f);
            }
        }
    }

    Vector2 GetFlowerScreenPos()
    {
        // หา screen position ของ flower object
        var flower = GrowthManager.Instance?.flowerTransform;
        if (flower == null || mainCamera == null) return Vector2.zero;
        return mainCamera.WorldToScreenPoint(flower.position);
    }
}
