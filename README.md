# 修仙 Mod 專案文檔（WorldBox）

> 專案：WorldBox 修仙模組（代號 **XiuXianMod**）
> 目前狀態：**主線 P0–P5 ✅（v1.0.0 已發佈）・美術專項 M0–M5 ✅（v1.1.0 美術專項完成：44 張自繪圖示＋3 張 9-slice 面板、A1–A9 驗收完成）**
> 文件更新：2026-12-29

---

## 發佈連結（v1.1.0 現行／v1.0.0 歷史）

- **GitHub Releases（現行 v1.1.0）**：https://github.com/chengxiwu52-sys/XiuXianMod/releases/tag/v1.1.0 （`XiuXianMod_v1.1.0.zip`，388,946 bytes，SHA256 `8dd758edb427af768b4670a3bce8d11dcfa25654d57cb21ddf2d67e2f9fab66a`）
- **GitHub Releases（歷史 v1.0.0）**：https://github.com/chengxiwu52-sys/XiuXianMod/releases/tag/v1.0.0 （`XiuXianMod_v1.0.0.zip`，348,927 bytes，SHA256 `0cc5d7a123ccad7bb57a1491455c527fdad622d7ec63e2982b29c2f83d775e7a`）
- **Steam 工作坊**：https://steamcommunity.com/sharedfiles/filedetails/?id=3863144532 （item `3863144532`，已公開；v1.1.0 更新同一 item）
- **原始碼倉庫**：https://github.com/chengxiwu52-sys/XiuXianMod （public，main／tags `v1.0.0`、`v1.1.0`）

---

## 這個資料夾是什麼

修仙 Mod 的**單一入口**：計劃書、歷次審閱紀錄、專案管理文件（測試、待辦、進度、變更）、技術筆記、原始碼全部集中在這裡。要改計劃看 `變更記錄.md` 的規則；新想法寫進 `BACKLOG.md`；不要把東西散落在各處。

---

## 目錄結構

```
修仙Mod項目/
├── README.md                        ← 你在這裡（導覽）
├── 01_計劃書/
│   ├── 修仙Mod計劃書_v1.0_定稿.md     ← 主線計劃（已凍結）
│   └── 修仙Mod_美術專項計劃書_v1.6_定稿.md ← 美術專項（v1.1.0，已定稿）
├── 02_審閱紀錄/
│   ├── 01_初審意見.md                 (v0.1 審閱 → 修成 v0.2)
│   ├── 02_二審意見.md                 (v0.2 審閱 → 修成 v0.3)
│   ├── 03_三審意見.md                 (v0.3 審閱 → 修成 v1.0)
│   ├── 04_四審意見.md                 (v1.0 審閱 → 3 處小修)
│   ├── 05_五審結案意見.md             (結案、凍結)
│   ├── 06_P3交付審查與P4開工評估.md     (P3 交付複核＋P4 go/no-go 建議；2026-12-25)
│   ├── 07_P4前置複審與開工評估.md       (P4 前置複核：go/no-go、API spike、門檻校準；2026-12-25)
│   └── 08_P4交付審查與P5開工評估.md     (P4 交付複核＋P5 開工評估；2026-12-25)
├── 03_專案管理/
│   ├── 里程碑追蹤.md                  ← 每個階段的狀態與日期（每週更新）
│   ├── TESTING.md                     ← 驗收清單、spike 結論、實機驗證與審查紀錄
│   ├── BACKLOG.md                     ← 非主線想法都放這裡
│   └── 變更記錄.md                    ← 文件／計劃的每一次修改紀錄
├── 04_技術筆記/
│   ├── README.md                      ← NML API 筆記、已確認事實、待驗證清單
│   ├── NML_骨架與神力按鈕.md           ← P0 實測：載入流程、範例程式、踩坑
│   ├── spike_P1a_攔截點與存檔識別.md   ← P1a spike ①②③④：Harmony 攔截點、存檔識別
│   ├── P1a_資料層實作筆記.md           ← P1a 正式實作：模組結構、踩坑、實機驗證、審查修正
│   ├── P1b_行為層實作筆記.md           ← P1b 行為層：修煉公式／每日批次／突破／靈根生命週期／年表／實機量測
│   ├── P2_靈氣世界實作筆記.md          ← P2 靈氣世界：每格靈氣／靈脈／潮汐／快取／存檔
│   ├── P3_天劫與丹藥實作筆記.md        ← P3：三劫／防誤傷快照還原／走火入魔／丹藥／法器／Save v2
│   ├── P4_API_spike.md                ← P4 前置：go/no-go、CultureTrait／王國／戰爭 spike、100 年門檻校準
│   ├── P4_宗門實作筆記.md              ← P4：宗門／掌門／長老內外門／師徒／四流派／宗門面板／仙緣／100 年驗收
│   ├── P5_打磨發佈實作筆記.md            ← P5：殘留修復／平衡調參／100 年＋500 年／三輪存讀／5000 人 A/B／發佈素材
│   └── 美術專項實作筆記.md              ← 美術專項 M0–M5：spike、樣張、44 圖示、9-slice、素材自檢、fallback 演練
└── 05_原始碼/
    ├── sync_to_game.ps1               ← 編譯檢查＋同步原始碼到 <WorldBox>\Mods\XiuXianMod
    └── XiuXianMod/                    ← 模組原始碼正本（可被 NML 執行期編譯）
        ├── mod.json / default_config.json / XiuXianMod.csproj
        ├── Core/  ModClass.cs、XiuXianConfig.cs、DevTestHarness.cs、P4Preflight.cs
        ├── Data/  Keys.cs、RootTable.cs、RealmTable.cs
        ├── Systems/  SaveSystem.cs、SideTableSystem.cs、CultivationSystem.cs、BreakthroughSystem.cs、RootLifecycleSystem.cs、ChronicleSystem.cs、FastForwardTool.cs、QiMapSystem.cs、TribulationSystem.cs、AlchemySystem.cs、SectSystem.cs
        ├── Items/  ArtifactSystem.cs
        ├── Patches/  GamePatches.cs
        ├── Content/Traits/TraitRegistry.cs
        ├── Content/StatusEffects/StatusRegistry.cs
        ├── Content/Powers/  PowerTab、PowerHelpers、TestPower、InspectCultivatorPower、GrantRootPower、DevAdvancePower、FastForwardPower、QiInfusePower、QiTidePower、TribulationPower、GrantPillPower、GrantArtifactPower、ViewSectPower、GrantDestinyPower
        ├── Content/UI/  CultivatorPanel.cs、SectPanel.cs
        ├── GameResources/  Icons/ 44 PNG、UI/ 3 PNG、sprites.json
        ├── Core/ArtAssets.cs 自訂素材載入與 fallback
        └── Locales/  cz.json(簡中)、ch.json(繁中)、en.json
├── 06_發佈/
│   ├── 工作坊說明_中文.md、Workshop_Description_EN.md、發佈檢查清單.md
│   ├── XiuXianMod_v1.1.0.zip、XiuXianMod_v1.0.0.zip、SHA256SUMS.txt
│   ├── 美術素材/  美術素材總覽_v1.1.png、素材清單.md、自檢報告_M5.txt
│   └── 實機截圖/  v1.1_01～06（1920×1038）、01～03（v1.0.0）
```

---

## 你現在該先讀什麼

| 你想…… | 打開 |
|---|---|
| 弄懂整個模組要做成什麼樣 | `01_計劃書/修仙Mod計劃書_v1.0_定稿.md` 的 §1（定位、預期體驗、非目標、成功定義） |
| 知道為什麼設計變成現在這樣 | 同文件 §0 修訂摘要；細節看 `02_審閱紀錄/` |
| 知道下一步做什麼 | 同文件 §5（里程碑）、§10（下一步）；進度看 `03_專案管理/里程碑追蹤.md` |
| 看現在做到哪、還缺什麼驗收 | `03_專案管理/TESTING.md`（P1a 表＋實機驗證＋獨立審查紀錄） |
| 想加一個新想法 | `03_專案管理/BACKLOG.md`（不是改定稿） |
| 查 NML／WorldBox API 怎麼寫 | `04_技術筆記/`；官方教學：https://worldboxopenmods.gitbook.io/mod-tutorial-zh |
| 改程式碼／編譯／同步到遊戲 | `05_原始碼/`（先看下方「開發者快速上手」） |

---

## 目前進度（2026-12-25）

- 計劃書完成四輪修訂＋一輪結案，**v1.0 定稿**已凍結。
- **P0 環境打通 ✅ 完成（2026-12-23）**：NML 1.2.1、Experimental Mode、`XiuXianMod` 骨架、`sync_to_game.ps1` 鏡像同步、遊戲內「修仙」分頁＋測試神力（0-1／0-2／0-3 複驗通過）。
- **P1a 資料層 ✅ 完成（2026-12-23～25）**：
  - **已實作**：24 個 trait（16 靈根＋8 境界）、渡劫 status、`SideTableSystem`（記憶體側表＋write-through）、`SaveSystem`（`xxm_world_uid`／`xxm_sidetable` JSON、版本與髒資料清理）、修士面板（自建 Canvas）、四顆神力；Harmony 補丁：`Actor.die`、`MapBox.clearWorld` 等（`startTheGame` 未被呼叫，靠 `EnsureWorld()` 惰性對齊）。
  - **已完成驗收**：1a-2 新世界側表為空 ✅；1a-3 死亡 1,000 次清理 PASS（生成後 281 → 死亡後 2）✅；1a-4 舊世界 `Coffee and Magic` 可載入（新 uid、側表 0、靈氣地圖新生成、初始 32 人給 5 個靈根、0 例外）✅；1a-1 手動存檔 #3 三輪存讀＋跨重啟讀檔全部 `還原=筆數`、`讀檔補救=0`、非凡人／總修為逐輪一致 ✅。
  - **2026-12-25 關鍵修正**：手動存檔測試發現 `SaveSystem.SaveTable` 的 `JsonUtility.ToJson(SideTableSaveData)` 只輸出 `{"version":1}`、entries 全失（舊 `save2` 也一樣），讀檔只靠 RootLifecycle 重建靈根、境界／修為遺失；已改手動 JSON 序列化與解析（fallback JsonUtility），並在 `SideTable` 世界就緒 log 加非凡人／總修為／樣本供稽核。詳見 `TESTING.md`「P2 收尾與驗收實機紀錄（2026-12-25 上午）」。
- **P1b 行為層 ✅ 實作完成、實機驗收通過（2026-12-24）**：
  - **已實作（30 檔）**：`CultivationSystem`（每日批次修煉＋Stopwatch 每日耗時中位數＋每年實時秒數）、`BreakthroughSystem`（成功升階／失敗扣 20–40%／大乘圓滿渡劫 status）、`RootLifecycleSystem`（初始人口靈根＋保底 1 名、`BabyMaker.makeBaby` 出生抽靈根、`ActorManager.createNewUnit` 新單位抽靈根、讀檔 trait→側表補救）、`ChronicleSystem`（突破世界年表事件）、`FastForwardTool`＋`FastForwardPower`（開發倍率 ×1↔×10）；Harmony 補丁增至 **6 個**（新增 `MapStats.updateWorldTime`、`BabyMaker.makeBaby`、`ActorManager.createNewUnit`）；側表新增 deferred 方法，每日只整表 Flush 一次。
  - **已實機驗收（1b-1～1b-4 全部 ✅）**：
    - 1b-1：無開發倍率乾淨運行，首名 `Crocrbe` 在第 450 遊戲日（**1.25 遊戲年**）自發凡人→練氣，1.58 年內 4 名；跑到第 16 年累計成功 25（凡人→練氣 15、練氣→築基 9、築基→金丹 1）、失敗 11、死亡清理 5、0 mod 例外。
    - 1b-2：開發倍率 ×10 長跑（遊戲年 1–40）首名練氣→築基在第 153 日（≪5 分鐘）；40 年合計成功 143、失敗 172、死亡清理 23、0 例外；突破年表通知可見。
    - 1b-3：舊計時法 1 遊戲年 ≈ 1× **76–84 s**、4× **21 s**、5× **17 s**；複審後新計時法（排除暫停）1× 完整年 **≈67–77 s**（乾淨新世界 66.897–72.212 s）；原版速度選單最高 ×5、無 ×8（B-31 已決：驗收改原版 ×5）。
    - 1b-4：每日模組耗時中位數 0.48–0.62 ms（典型 ≈0.50 ms），基線記 **0.50 ms**、後續上限 0.60 ms；複審後乾淨新世界第 1–4 年 **0.466／0.567／0.555／0.580 ms**（全部 ≤0.60），先前 0.62–0.71 ms 判定為截圖干擾，無真回歸。
  - **2026-12-24 14:05–14:23 複審修正實機複驗通過**：同進程同 uid 自動存檔連續載入 3 次，`clearWorld` 重置三系統、`RootLifecycle 讀檔補救=2/2/4`、追蹤 key 重置，之後跑到第 7 年 138 筆日誌「有靈根＝側表筆數」0 不一致、突破成功 12／失敗 6／死亡清理 2／0 mod 例外；新 `unscaledDeltaTime` 年計時排除暫停。B-33 正常路徑已實機確認、trait 失敗分支僅靜態確認未故障注入；4×／5× 未重測。
  - **P2 前置已完成（2026-12-24）**：乾淨效能對照通過；**B-31 已決**（P2 2-3／P5 5-1 改「5000 人原版 ×5 300 秒」，dev×10 僅壓力測試）**B-32 已決**（境界被動延後不擋 P2：P2 只做練氣吐納讀所在格靈氣，其餘移 P3/P4）。
  - **尚未補驗**：年表「歷史面板」單獨翻查（只確認即時通知）；1a-3／1a-4、四顆神力 UI、完整 1a-1 手動存讀數值比對。
- **P2 靈氣世界 ✅ 完成（2026-12-24 實作、2026-12-25 驗收通過，已達 P3 可開工標準）**：
  - **已實作（最終 34 檔）**：`QiMapSystem`（每格靈氣、地形基底、3–6 條靈脈、每日 1/8 陸地恢復＋5% 擴散、靈草 +12、洞天福地最多 5 處站點、靈石礦標記、靈氣潮汐、GZip+Base64 存 `xxm_qimap`）、`QiInfusePower`（靈脈灌注）、`QiTidePower`（潮汐法則按鈕）、修士面板讀所在格靈氣與靈脈／靈草／福地／靈石礦標記及同格共享 ÷N、三語各 **99 keys**＋P2 文案；`CultivationSystem` 同格共享、每日穩態走側表約 1500 筆＋Actor／境界／靈根倍率快取、中等表即時 flush、大表（>256 筆）360 遊戲日 flush、三平行 buffer、今日 `PerfWindow` 分段耗時；`BreakthroughSystem` 區位暴露統計＋tile 分類快取；`SideTableSystem.FlushAuto`；`DevTestHarness`（`dev_test.txt` 才啟用，支援速度／潮汐／停年／面板探針／壓力人口／效能視窗／死亡測試）。
  - **P2 收尾驗收（2026-12-25，全部通過）**：
    - 2-1：潮汐關 Run A 第 200 年修士 **18** < 潮汐開 Run B **39**（A：凡人2／練氣4／築基6／金丹5／元嬰3；B：凡人3／練氣6／築基17／金丹9／元嬰6／化神1）；限制為兩局地圖不同（已記錄）。
    - 2-2：**正式口徑＝突破成功數／修士暴露年（throughput）**（B-40 已決關閉）。靈脈旁 0.105 vs 沙漠 0.045＝**2.33×**（Run B）；5000 人世界 0.142 vs 0.029＝**4.97×**；最終驗收世界年結突破速率靈脈旁/沙漠 **4.67–4.72×**。W5 括號的「單次嘗試成功率」只受境界常數影響（靈脈旁 55.6% vs 沙漠 71.2%），僅列參考、不改玩法公式。
    - 2-3：手工 JSON 修正後最終 build（Actor／境界／靈根倍率快取、每日改走側表、跳過每日 idle 探針、延後中位數、年結走側表、Root/Realm O(1) 索引、大表 360 日 flush）同世界 A/B 5000 人 ×5 300 秒×3：**模組 23.885 ms／p99 40.677 ms** vs **同世界基準 24.050 ms／p99 42.779 ms**＝平均 **−0.69%**、p99 **−4.91%**，雙項達標（封存日誌 `2026-12-25_1304_2-3最終build_同世界AB_5000人x5_達標_Player.log`）。此前六輪迭代（1116→1304）平均 +37.3%→+23.1%→+14.2%→+24.8%→+7.7%→−0.69%，p99 +43.8%→+48.1%→+26.3%→+21.8%→+26.8%→−4.91%；早期優化（30 日側表寫回、`FlushAuto`、buffer、tile 快取、移除每日 log 熱點、探針搜尋快取、同世界 A/B 開關）仍保留。
    - W2 1× 基線：第 2–5 年每日模組耗時中位數 **0.763–0.884 ms**（平均 0.92–1.11 ms）；W6 面板五標記（靈脈／靈草／福地／靈石礦／同格共享）已實機取證；1a-3 死亡 1000 清理 PASS；1a-4 舊世界 `Coffee and Magic` PASS。
  - **2026-12-25 存檔修正**：手動存檔暴露 `xxm_sidetable` 只寫 `{"version":1}`、entries 全失（P1a 起潛伏）→ `SaveSystem` 改手動 JSON 序列化／解析；修正後手動存檔 #3 三輪存讀＋跨重啟讀檔全部 `還原=筆數`、`讀檔補救=0`、非凡人／總修為逐輪吻合。`save2` 舊壞格式無法追回境界／修為；`save1` 已於載入後被遊戲回寫帶新 uid。詳見 `03_專案管理/TESTING.md`「P2 收尾與驗收實機紀錄（2026-12-25 上午）」。
  - **已實機補驗（12-25 凌晨）**：靈脈灌注跨年不回落、潮汐開→關／關→開 `custom_data` 更新與 autosave 落盤持久化、讀檔 `來源=存檔讀取`、舊世界讀後中心仍 100.0、新世界跑到第 10 年 0 例外、面板顯示 `86.4/100（灵脉）` 與普通地格、修正面板速度未乘同格共享。
- **P3 天劫與丹藥 ✅ 完成（2026-12-25 實作＋驗收通過）**：
  - **已實作（最終 40 檔）**：`TribulationSystem`（結丹劫 70%／元嬰劫 60%／飛升劫 30%；原版 `MapBox.spawnLightningSmall` 視覺＋半徑 3 快照還原防誤傷；失敗重傷 65–80%／修為 −20–40%／12% 身隕／15% 走火）、`AlchemySystem`（簡化丹藥不做物品：側表 `pillsTaken`／`breakthroughBonus`；賜丹 +200 修為／突破率 +15% 上限 +45%；靈草半徑 2 自動煉丹）、`ArtifactSystem`（3 件法器試點：飛劍／護身玉符／儲物袋，動態 `EquipmentAsset`＋`actor.equipment.setItem`）、3 顆神力（降下天劫／賜丹／賜法器）、走火入魔（90 日修煉 ×0.5、每日 15% 找同王國目標）、多事件天劫年表、`SaveSystem` Schema v2 新增 5 欄位；面板顯示丹藥／法器／走火／飛升；三語各 **129 keys**。
  - **P3 驗收（3-1～3-4 全 ✅）**：
    - 3-1 100 年自然模擬（×5，uid `08827ab1…`，年末人口 89）：天劫 **43**（成功 **35**、失敗重傷 **8**、身隕 0；結丹成功 32／重傷 7、元嬰成功 3／重傷 1）、走火入魔 11（天劫失敗 1／突破失敗 10）、同門相殘 99；金丹 4／元嬰 1／化神以上 0；非目標死亡 0、植被還原 100%；每日中位數第 2–100 年 **0.223–0.719 ms**（年均 0.330）；autosave `xxm_sidetable` version 2 欄位齊全；0 mod 例外。封存日誌 `2026-12-25_P3_100年自然模擬_天劫成功35失敗重傷8_達標_Player.log`。
    - 3-2～3-4 10 次天劫測試（`trib_test=10`）：交替覆蓋成功 5／失敗重傷 5，**半徑全 3（最大 3）、非目標死亡合計 0、植被還原 10/10 = 100.0%**，判定 **PASS**。
    - P3 探針（`p3_probe=1`）：賜丹×2（修為 0→400、突破加成 30%）；賜法器×3＋第 4 次拒絕（mask 7、資產 3／發放 3）；走火入魔 90 日（5 日後剩 85，status duration 對齊 90）；修士面板實際顯示正常。封存日誌 `2026-12-25_P3_最終build_天劫10次PASS_P3探針_Player.log`。
  - **P3 未決／後續**：三顆神力按鈕點擊流程列 B-41（底層系統已實測）；飛升劫失敗重渡口徑列 B-42 待 P5；法袍與材料煉器留 B-06／B-07／B-10。
- **P4 宗門 ✅ 完成（2026-12-25 實作＋100 年實機驗收通過，4-1～4-3 全 PASS）**：
  - **已實作（45 檔）**：`SectSystem`（文化特質 `xxm_culture_cultivation` 動態註冊；王國＝宗門門檻 50 人／練氣 10 人／12% 或金丹≥1；月度結算；掌門境界最高＋現任留任穩定化、`leaderSinceDay`、懸缺 180 日衰退；掌門／長老／內門／外門頭銜快取；師徒每師最多 3 徒、弟子修煉 +10%；四流派：劍宗飛劍 ×1.25、丹宗煉丹機率 ×1.5／修為 ×1.25、陣宗 `Actor.getHit` Prefix 減傷 15%、魔宗修煉 ×1.15／走火 +0.10；原版 War 敵對事件去重與戰績；`MapStats.custom_data["xxm_sects"]` 持久化）、`SectPanel` 自建 Canvas 面板、新神力「查看宗門」與「仙緣」（`guaranteedBreakthrough` 必定突破一次）、`BreakthroughSystem`／`AlchemySystem`／`ArtifactSystem`／`CultivationSystem`／`GamePatches` 接線、修士面板新增宗門欄位、三語各 **175 keys**。
  - **4-1～4-3 驗收（100 年 ×5，uid `9c431382…`，2 王國起點）**：① 宗門出現：The Acocag 第 15 年成立（人口 20／練氣 4／金丹 1，條件②）、Grime 第 22 年成立（人口 50／練氣 12／24.0%，條件①）；第 101 年 Grime 存活：人口 315、練氣 100、金丹 55、掌門 Bevalo(id=208)、劍宗、長老 54／內門 45／外門 215、成立年 22、戰績 1。② 掌門更替：第 16 年殺掌門 Polfund(id=42) → 新掌門 Blondette(id=97) 300 日接位（≤365 日、未衰退），PASS；100 年更替 4、衰退 0、滅門 1。③ 敵對事件：第 23 年 dev harness 以原版 `world.wars.newWar` 觸發 The Acocag→Grime，`[宗門] 敵對事件…累計敵對事件=1`；第 24 年 The Acocag 滅門、戰爭結束後進行中歸 0。合計成立累計 2、敵對 1、師徒 193、文化特質已註冊=True、0 mod 例外。
  - **其他取證**：宗門面板第 19 年實機截圖正常渲染（掌門／流派／長老／內外門／成立年／狀態／敵對／靈脈／師徒）並點擊關閉；仙緣突破 log「必定成功（已消耗）」；autosave `map.wbax` 含 `xxm_culture_cultivation`／`xxm_sidetable`，遊戲內重載後 `宗門記錄=1`、第 103 年 `文化特質=True`（B-46 完成）；100 年每日中位數 0.259–0.925 ms、年均 0.382 ms。
  - **證據／收尾**：封存日誌 `2026-12-25_P4_100年驗收與重載_Player.log`（1,573,921 bytes）、`2026-12-25_P4_30年短試_Player.log`；`dotnet build` 0 警告 0 錯誤、同步 45 檔、`dev_test.txt` 已清、WorldBox 已關閉；技術筆記 `04_技術筆記/P4_宗門實作筆記.md`。
  - **未決／後續（2026-12-25 P4 交付審查更新，見 `02_審閱紀錄/08_P4交付審查與P5開工評估.md`）**：stretch 內鬥／分裂未做（B-05）；B-48 已釐清（師徒 `masterActorId` 已持久化、重載不會整體重配；累計計數歸零併入 B-52）；新增 B-52（宗門累計統計／war 去重未持久化，重載後 2→1、滅門／敵對歸零）、B-53（仙緣未擋非智慧生物）、B-54（`SectPanel` 硬編碼中文字串與中文摘要）、B-55（P4 100 年金丹以上佔修士 55%，P5 平衡先核對金字塔）；四流派逐一數值取證（B-49）、宗門 UI 入口差異（B-50）、懸缺衰退路徑 dev 補驗（B-51）；B-41／B-42～B-45／B-47 不變。P4 交付成立，P5 有條件 GO。
- **美術專項 v1.1.0 ✅ 完成（2026-12-29）**：
  - **範圍**：44 張自製 28×28 圖示（分頁、12 神力、16 靈根、8 境界、2 狀態、宗門文化、年表、3 法器）＋3 張自製 9-slice 面板貼圖（深棕木框＋金銅鉚釘＋暗羊皮紙底）；修士面板與宗門面板換框，法器接自訂裝備圖示與手持貼圖。
  - **驗收 A1–A9**：A1 導出與量化自檢（44 圖示全 28×28 RGBA、α 0/255、色數 6–12、留白 3–5px；UI border 正確；對比 11.62:1／9.47:1）；A2 佔位字面量清零；A3 實機截圖 6 張（v1.1_01～06）；A4 舊存檔 `Territories of Clouds` 載入兩次無模組例外；A5 fallback 演練（抽掉分頁圖示 → 單筆提示並退回原版 iconSteam）；A6 總覽拼圖；A8 素材清單；F5 啟動自檢 `共=47（NML=47、檔案備援=0、失敗=0）`。
  - **發佈**：CHANGELOG `[1.1.0]`、mod.json 1.1.0、README／LICENSE／工作坊說明同步；`XiuXianMod_v1.1.0.zip`（388,946 bytes、96 檔、SHA256 `8dd758ed…f9fab66a`）；commit `9bb9285`、tag `v1.1.0` 推送；GitHub Release v1.1.0（下載 SHA 一致）；Steam 工作坊 item `3863144532` 更新（file_size 1005291、visibility=0、AI-Made）。
  - 遺留：B-59（宗門面板 ≥3 宗門溢出，非阻擋）。
- **P5 打磨發佈 ✅ 全部完成（2026-12-26）**：
  - 5-1 效能：5000 人 ×5 同世界 A/B 最終輪平均 −22.1%／p99 −0.6% PASS（基準視窗受負載影響如實記錄；前三輪 p99 未過已修 SectSystem 配置與更新間隔）。
  - 5-2 存讀：三輪存讀 PASS；5-3 平衡：100 年 PASS（306 人、有靈根 30.7%、天+真 0.33%）；500 年 x20 PASS（635 人、有靈根 28.2%、天+真 0.94%／全程 0.19–1.46%、品階 雜151＞異22＞真6＞天0、0 例外）。
  - 5-4 上架：GitHub Release `v1.0.0` 已發佈（https://github.com/chengxiwu52-sys/XiuXianMod/releases/tag/v1.0.0 ，zip 下載 SHA256 與 `SHA256SUMS.txt` 一致）；Steam 工作坊 item `3863144532` 已上傳並公開（https://steamcommunity.com/sharedfiles/filedetails/?id=3863144532 ，Steam API `result=1`、`visibility=0`，匿名頁面 200）。可選後續：工作坊頁補 3 張截圖／完整雙語文案、退訂重訂回歸、500 年化神以上 2 人（0.31%）平衡校準、效能 p99 在乾淨負載下複測。
- **P4 前置紀錄（2026-12-25，已完成併入上方 P4）**：
  - **go/no-go**：P1b 打坐 AI 現況＝時間到自動累積＋閒置探針骨架（倍率皆 1.0，無可見打坐／速度差）；依計劃書 §6 風險表退化路徑「時間到自動累積＋神力加速」通過 go/no-go＝**有條件 GO**，不降 C 路線；不阻擋 P4，列後續打磨。
  - **API spike（實機 uid `75591212…`）**：自訂文化特質 `xxm_culture_spike` 動態註冊成功（`AssetManager.culture_traits.add`，library 計數 79）、`culture.addTrait(id,false)`／`hasTrait` 回 True；autosave `map.wbax` 位元組含特質 id（重載實測列 P4 首窗）。王國／文化／領袖 API 可用（年 1：王國=1／文化=1／領袖 `Aleran(id=7)`）；`kingdom.getWars(false)` 可呼叫但 0 場（真實宣戰事件待 ≥2 王國世界取證）。**Actor 無原生頭銜 API、無師徒 API** → 頭銜與師徒走側表＋自建 Canvas 面板。
  - **100 年門檻校準**：世界補種 4 名 human（原自動生成世界無智慧生物）作為校準起點；1 王國，第 68 年首次達定稿 50/10/12%（pop 50、練氣 19、38.0%、金丹 2），第 68–101 年連續達標 34 年；終點 pop 93、練氣 20（21.5%）、金丹 8；掌門更替 5 次以上（第 71 年快照無領袖）。**維持定稿門檻**，Config 8%／6 保留 fallback；P4 敵對事件驗收需 ≥2 王國或高人口世界。0 mod 例外。
  - **程式／證據**：新增 dev-only `Core/P4Preflight.cs`＋DevTestHarness `p4_spike=1`（原始碼 40→**41 檔**）；`sync_to_game.ps1 -Build` 0 警告 0 錯誤、鏡像 41 檔、`dev_test.txt` 已清、WorldBox 已關閉；封存日誌 `2026-12-25_P4前置_APIspike_100年門檻校準_Player.log`；詳見 `04_技術筆記/P4_API_spike.md`、`TESTING.md` 第六節；遺留列 B-46／B-47。
- **P3 最終收尾狀態（12-25）**：`sync_to_game.ps1 -Build` 0 警告 0 錯誤、同步鏡像 **40 檔**（P3 結案當時）、`dev_test.txt`／`perf_mode.txt` 已清除、WorldBox 已關閉、兩份 P3 日誌已封存。
- ⚠️ **環境注意**：`Mods` 內另有修仙大修「太上仙天录 1.0(灵界篇)」（`XIAN_TU`，目前 NML 停用中）。v1.0 明確不與修仙大修並用 → **請保持停用**（BACKLOG B-22）。
- 舊工作坊模組「一米_中文名」是 Steam 工作坊訂閱（不在 `Mods`），仍會被 NML 嘗試編譯並失敗（log 噪音，與本模組無關；BACKLOG B-21）。

### 開發者快速上手

- 編譯檢查：`dotnet build 05_原始碼\XiuXianMod\XiuXianMod.csproj -c Release`
- 同步到遊戲（並先編譯）：`pwsh -File 05_原始碼\sync_to_game.ps1 -Build` → 複製到 `C:\Program Files (x86)\Steam\steamapps\common\WorldBox\Mods\XiuXianMod\`
- 改完程式碼要**重啟遊戲**（NML 1.x 不熱重載）；同步腳本會排除 `bin/obj`，並鏡像清理目的地多餘舊檔。
- 測試訊息來源：`default_config.json` 的 `[Default][TestMessage]`；讀不到才用 `Core/XiuXianConfig.cs` 的後備值。
- 遊戲日誌：`%USERPROFILE%\AppData\LocalLow\mkarpenko\WorldBox\Player.log`（搜 `[XiuXianMod]`）。
- 技術細節／API 片段／踩坑 → `04_技術筆記/`。

---

## 文件維護規則

1. **定稿凍結**：`01_計劃書` 的 v1.0 主計劃與美術專項 v1.6 不再改。任何新想法 → `BACKLOG.md`。
2. 真的必須改計劃（例如 spike 結論推翻某個假設）→ 在 `03_專案管理/變更記錄.md` 加一行，並在定稿對應章節用「【變更 YYYY-MM-DD】」標註；重大變更才升版本號（v1.1）。
3. 每次做完一個測試／跑到一個數據 → 當天寫進 `TESTING.md`，不要靠記憶。
4. 每週挑一小時更新 `里程碑追蹤.md`（實際 vs 估時）。
5. 檔案命名：`NN_名稱.md`（中文、數字前綴），版本號只出現在計劃書檔名。