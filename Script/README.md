# Grove — Unity C# Scripts

Nature-themed clicker game. Plant a seed, watch it grow through 8 stages.

---

## File Structure

```
Assets/Scripts/
├── GameManager.cs      — core loop, seeds, combo, prestige
├── UpgradeManager.cs   — upgrade system + card UI
├── GrowthManager.cs    — 8 growth stages, scale animation
├── AudioManager.cs     — music + sfx
├── SaveSystem.cs       — PlayerPrefs save/load
└── UIManager.cs        — screens, toast, milestones, particles
```

---

## Script Overview

### GameManager.cs
Singleton ที่รัน game loop หลัก
- `OnFlowerClick()` — คำนวณ power, combo, crit แล้ว add seeds
- `RecalculateStats()` — รวม dps และ clickPower จากทุก upgrade
- `Prestige()` — reset เกม + เพิ่ม seasonal blessing ×(1 + level × 0.5)
- `FormatNumber()` — แปลง 1500 → "1.5K"

### UpgradeManager.cs
- `UpgradeData` — ScriptableObject-style data (baseCost, dps, unlock condition)
- `TryBuy(index)` — เช็ค seeds พอไหม แล้ว deduct + level up
- `RefreshButtons()` — อัปเดต interactable state ของทุกปุ่ม

### GrowthManager.cs
- 8 `GrowthStage` definitions ใส่ใน Inspector
- `CheckStage()` — เรียกทุก click, เปรียบเทียบ totalSeeds กับ threshold
- Smooth scale ผ่าน `Mathf.Lerp` ใน `Update()`
- `GrowthFlash()` coroutine — aura สีตาม stage ตอน level up

### AudioManager.cs
- `PlayMusic()` / `StopMusic()` / fade volume ขณะ pause
- `PlayClick(isCrit)` — เลือก clip ตาม crit หรือไม่
- `FadeVolume()` coroutine — smooth volume transition

### SaveSystem.cs (static)
- `Save()` — เขียนค่าลง `PlayerPrefs` ทุก 30 วินาที + manual save
- `Load()` — อ่านค่ากลับมาตอน `Start()`
- ใช้ `double.ToString("R")` เพื่อ precision ของตัวเลขใหญ่

### UIManager.cs
- Screen switching: Menu → Game → Settings → Pause
- `ShowToast(msg)` — fade in/out notification
- `Time.timeScale = 0` ขณะ pause เพื่อหยุด Update ทั้งเกม

### MilestoneManager.cs (ใน UIManager.cs)
- เช็ค condition ทุก frame ด้วย C# `switch expression`
- Unlock ครั้งเดียวแล้ว set `completed = true`

### ParticleManager.cs (ใน UIManager.cs)
- Spawn floating `+amount` text บน Canvas
- Spawn petal GameObjects รอบดอกไม้ตอนคลิก

---

## Setup

1. สร้าง GameObjects ใน scene ตามนี้
   - `GameManager` → attach `GameManager.cs`
   - `UpgradeManager` → attach `UpgradeManager.cs`, ลาก prefabs และ upgrade data ใส่
   - `GrowthManager` → attach `GrowthManager.cs`, ลาก flower Transform ใส่
   - `AudioManager` → attach `AudioManager.cs`, ลาก AudioClips ใส่
   - `UIManager` → attach `UIManager.cs`, ลาก screen GameObjects ใส่

2. ใส่ upgrade data ใน `UpgradeManager.upgradeDefinitions`:

| Name         | baseCost | costMult | dps | clickBonus | unlockAt |
|---|---|---|---|---|---|
| Honey Bee    | 15       | 1.15     | 0.1 | 0          | 0        |
| Rain         | 100      | 1.15     | 0.5 | 0          | 10       |
| Deep Roots   | 200      | 1.20     | 0   | 2          | 100      |
| Sunlight     | 500      | 1.15     | 2   | 0          | 500      |
| Seed Wind    | 2000     | 1.15     | 8   | 0          | 2000     |
| Mycelium     | 8000     | 1.15     | 25  | 0          | 8000     |
| Forest River | 30000    | 1.15     | 80  | 0          | 30000    |
| Ancient Tree | 200000   | 1.15     | 400 | 0          | 200000   |

3. ใส่ growth stage data ใน `GrowthManager.stages`:

| Stage         | seedsRequired | scale |
|---|---|---|
| Seedling      | 0             | 0.55  |
| Sprout        | 50            | 0.68  |
| Sapling       | 300           | 0.82  |
| Young Bloom   | 1500          | 0.95  |
| Flourishing   | 8000          | 1.10  |
| Thriving Grove| 50000         | 1.26  |
| Ancient Tree  | 500000        | 1.46  |
| Spirit Tree   | 5000000       | 1.72  |

---

## Dependencies
- Unity 2022.3 LTS+
- TextMeshPro (install via Package Manager)
