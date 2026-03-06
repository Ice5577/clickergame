using UnityEngine;

/// <summary>
/// AudioManager — จัดการเสียงทั้งหมดในเกม
/// ใช้ AudioSource components แยกสำหรับ music และ sfx
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Audio Sources")]
    public AudioSource musicSource; // สำหรับ background music (loop)
    public AudioSource sfxSource;   // สำหรับ click sounds

    [Header("Clips")]
    public AudioClip backgroundMusic; // เพลง ambient
    public AudioClip clickSound;      // เสียงคลิกปกติ
    public AudioClip critClickSound;  // เสียงคลิก critical
    public AudioClip stageUpSound;    // เสียงขึ้น stage ใหม่
    public AudioClip buySound;        // เสียงซื้อ upgrade

    [Header("Settings")]
    [Range(0f, 1f)] public float musicVolume = 0.4f;
    [Range(0f, 1f)] public float sfxVolume   = 0.7f;
    public bool musicEnabled = true;

    // ─── Unity lifecycle ──────────────────────────────────────────────────────

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        ApplySettings();
        if (musicEnabled) PlayMusic();
    }

    // ─── Music ───────────────────────────────────────────────────────────────

    public void PlayMusic()
    {
        if (backgroundMusic == null || musicSource == null) return;
        musicSource.clip   = backgroundMusic;
        musicSource.loop   = true;
        musicSource.volume = musicVolume;
        musicSource.Play();
    }

    public void StopMusic() => musicSource?.Stop();

    public void PauseMusic()
    {
        if (musicSource == null) return;
        // ลดเสียงขณะ pause แทนหยุดทันที
        StartCoroutine(FadeVolume(musicSource, musicSource.volume, musicVolume * 0.2f, 0.4f));
    }

    public void ResumeMusic()
    {
        if (musicSource == null) return;
        StartCoroutine(FadeVolume(musicSource, musicSource.volume, musicVolume, 0.4f));
    }

    public void ToggleMusic(bool on)
    {
        musicEnabled = on;
        if (on) PlayMusic(); else StopMusic();
    }

    public void SetMusicVolume(float v)
    {
        musicVolume = v;
        if (musicSource) musicSource.volume = v;
    }

    // ─── SFX ─────────────────────────────────────────────────────────────────

    /// <summary>เล่นเสียงคลิก — ถ้า crit ใช้ clip พิเศษ</summary>
    public void PlayClick(bool isCrit)
    {
        if (sfxSource == null) return;
        var clip = isCrit && critClickSound ? critClickSound : clickSound;
        sfxSource.PlayOneShot(clip, sfxVolume);
    }

    public void PlayStageUp() => sfxSource?.PlayOneShot(stageUpSound, sfxVolume);
    public void PlayBuy()     => sfxSource?.PlayOneShot(buySound,     sfxVolume);

    // ─── Helpers ─────────────────────────────────────────────────────────────

    void ApplySettings()
    {
        if (musicSource) musicSource.volume = musicVolume;
        if (sfxSource)   sfxSource.volume   = sfxVolume;
    }

    /// <summary>ค่อยๆ เปลี่ยน volume ของ AudioSource</summary>
    System.Collections.IEnumerator FadeVolume(AudioSource src, float from, float to, float duration)
    {
        float t = 0;
        while (t < duration)
        {
            t += Time.deltaTime;
            if (src) src.volume = Mathf.Lerp(from, to, t / duration);
            yield return null;
        }
        if (src) src.volume = to;
    }
}
