# P1b 行為層實作筆記

> 日期：2026-12-24｜WorldBox 0.51.2（Steam）／NML 1.2.1｜狀態：實作完成，實機驗收通過（1b-1～1b-4 ✅）
> 對應計劃書：`01_計劃書/修仙Mod計劃書_v1.0_定稿.md` §3.3（境界表／突破率）、§5 P1b、§6 驗收

## 1. 這階段加了什麼（30 檔）

新增 6 個檔案（P1a 24 檔 → P1b 30 檔）：

| 檔案 | 責任 |
|---|---|
| `Systems/CultivationSystem.cs` | 以 `world_time` 換算遊戲日，每日批次累積修為、呼叫突破、整表一天只 Flush 一次；Stopwatch 量每次 postfix 耗時並記錄每日中位數／每年實時秒數 |
| `Systems/BreakthroughSystem.cs` | 達門檻判定突破（成功升階／失敗扣 20–40%／大乘圓滿掛渡劫 status）；成功寫世界年表 |
| `Systems/RootLifecycleSystem.cs` | 初始人口靈根分配（一次性旗標 `xxm_root_initialized`、小世界至少保底 1 名）、新生兒 `makeBaby` Postfix 抽靈根、讀檔 trait→側表補救 |
| `Systems/ChronicleSystem.cs` | 註冊 `WorldLogAsset`（`xxm_log_breakthrough`），突破時 `WorldLogMessageExtensions.add` 寫年表 |
| `Systems/FastForwardTool.cs` | 開發倍率開關（×1 ↔ ×10，記憶體狀態不存檔） |
| `Content/Powers/FastForwardPower.cs` | 開發快進神力（切換倍率） |

既有檔案改動：

- `Patches/GamePatches.cs`：新增 3 個 Harmony Postfix（**總數 6**）：
  - `MapStats.updateWorldTime(float pElapsed)` → `CultivationSystem.OnWorldTimeUpdated`
  - `BabyMaker.makeBaby(...)` → `RootLifecycleSystem.OnBabyBorn`
  - `ActorManager.createNewUnit(...)` → `RootLifecycleSystem.OnUnitCreated`（自然生成／神力召喚的新單位抽靈根；實測動物增長走 `WorldBehaviourActions.updateUnitSpawn → spawnNewUnit → createNewUnit`）
  - （既有 `MapBox.startTheGame` 仍保留但實測不被呼叫；世界啟用改靠 `EnsureWorld()` 惰性對齊）
- `Systems/SideTableSystem.cs`：新增 `EnsureWorldAligned()`（模擬迴圈一天一次對齊世界）、`FindCached(id)`（不重複 EnsureWorld）、`GetOrCreateDeferred`／`SetRootDeferred`／`AddCultivationDeferred`（批次內不改整表 JSON，一天只 Flush 一次）。
- `Content/Traits/TraitRegistry.cs`：新增 `ApplyRealmAndLifespan`（換境界 trait＋改寫 `stats["lifespan"]`）。
- `Core/XiuXianConfig.cs`：P1b 常數（`CultivationPerYearAtQi50=80`、`WorldTimePerGameYear=60`、`DaysPerGameYear=360`、`WorldTimePerDay=1/6`、`MeditationIdleMultiplier=1`、`MeditationBusyMultiplier=1`、`DevFastMultiplier=10`、`DevFastForwardAutoStart=false`、`BreakthroughLossMin/Max=0.2/0.4`、`MaxCatchupGameDays=30`、`EnsureAtLeastOneInitialRoot=true`）。
- `Data/Keys.cs`：`PowerFastForward`、`SaveRootInitialized`、`LogBreakthrough`。
- `Core/ModClass.cs`：註冊年表、初始化修煉／靈根生命週期、註冊快進神力、開機 log 加 P1b 完成行。
- `Locales/{cz,ch,en}.json`：各 +2 個神力 key、+1 個年表 key（`xxm_log_breakthrough` 使用 `$name$`／`$realm$`）；修士面板靈氣文案改為 P1b 暫用常數。

## 2. 修煉公式（P1b）

- 驅動：`MapBox.updateSimulation` 非暫停時呼叫 `map_stats.updateWorldTime(delta)`；暫停（`Config.paused`、有 ScrollWindow 開啟、廣告）時不呼叫 → 我們的 Postfix 自然只在模擬時跑。
- 時間換算：`Date` IL 反推 year≈60 world_time、month=5、day=1/6（一年 360 日）；`CultivationSystem` 用 `floor(world_time / (1/6))` 當遊戲日 key，跨日時 `elapsedDays = (cur - 上一個已結算日時間) / (1/6)`，上限補算 30 日（避免讀檔跳時間暴衝）。**注意**：同日 tick 不可更新 `_lastWorldTime`，否則跨日只算到最後一 tick 的零頭（已修）。
- 每日增量：
  `basePerYear = 80 * (QiDevValue / 50)`（Qi 常數 50 → 80）
  `gain = basePerYear × 靈根倍率 × 打坐倍率 × 開發倍率 × (elapsedDays / 360)`
  靈根倍率：雜 0.8／異 1.4／真 2.0／天 3.0；開發倍率：`FastForwardTool` ×1 或 ×10。
- 打坐 AI（P1b 簡化）：每次跨日檢查 `!actor.hasTask() && !actor.isFighting()` 當「打坐」，寫進 log 的「打坐」計數；但實測動物幾乎一直有任務，若忙碌 ×0.25 會讓一般靈根 2 年內到不了練氣 → 已把忙碌倍率設 1.0（等於所有存活有靈根者每日全額吐納），正式打坐姿勢／入定特效留後續階段（BACKLOG）。
- 突破：每日結算後若 `cultivation >= realm.RequiredCultivation` 呼叫 `BreakthroughSystem.TryBreakthrough`（一天最多一階）：
  - 成功率用 `RealmTable.BreakthroughRate`（0.80/0.60/0.40/0.30/0.20/0.15/0.10/0.08）；成功保留溢出修为進入下一階並改寫壽元、trait、年表。
  - 失敗扣當前修为 20–40%（不降階）。
  - 大乘圓滿（200000）直接掛渡劫 status（30 秒，`hasStatus` 防重複）；飛升流程 P3。
- 寫回節流：每日掃描 `units_only_alive`、`FindCached` 查側表、全部累積用 deferred；每日最多一次 `Flush("daily")`。突破成功時 `SetRealmAndCultivation` 仍會立即 Flush（罕見事件，可接受；P2 可再合併）。

## 3. 靈根生命週期

- 初始人口：`RootLifecycleSystem.EnsureInitialized` 在世界第一次 `updateWorldTime`（或跨日重試）時掃描 `units_only_alive`，無側表者用 `RootTable.Roll` 抽 30% 靈根；完成後在 `MapStats.custom_data` 寫 `xxm_root_initialized="1"`。存活清單為 null／空／掃到 0 筆時不寫旗標，下一天重試。
- **保底**：若初始全員都沒抽到靈根，重抽到至少 1 名（條件分佈不變；小世界避免完全沒有修士可觀察）。
- 出生：`BabyMaker.makeBaby` Postfix 取 `Actor __result`；已有靈根 trait 或側表就跳過；抽中靈根才 `ApplyRoot`＋`GetOrCreateDeferred`＋`SetRootDeferred`（不立刻 Flush，靠每日批次；若存檔剛好落在 flush 前，讀檔 `ReconcileFromTraits` 會依 trait 補回側表）。
- 讀檔補救：旗標已為 `"1"` 時，掃存活單位，有靈根 trait 但側表缺資料 → 依 trait 重建（`NormalizeMask` 補合法 elementMask）。
- P1b 暫不限制種族（動物也可有靈根，方便現成單位驗收）；是否只限智慧生物列後續決策。

## 4. 世界年表（突破事件）

- `ChronicleSystem.Register()` 建 `WorldLogAsset`：`id=locale_id="xxm_log_breakthrough"`、`group=xxm_xiuxian`、`icon=ui/Icons/actor_traits/iconImmortal`、`color=(0.86,0.72,0.35,1)`、`text_replacer` 替換 `$name$`／`$realm$`。
- 實測 API 事實（Cecil）：
  - `WorldLogMessage(WorldLogAsset, string special1, string special2, string special3)` 建構子會設 `asset.id`、`special1..3`、`timestamp=MapBox.world.getCurWorldTime()`、`unit_id=-1`。
  - Publicized 組件把 `set_unit`／`set_location` 編譯成屬性存取器 → C# 要寫 `msg.unit = actor; msg.location = new Vector2(x,y);`（直接呼叫 `set_unit` 會 CS0571）。
  - `WorldLogMessageExtensions.add(msg)` 寫入 HistoryHud／DB；全部包 try/catch，失敗只記前 5 筆 warning。

## 5. 實機紀錄（第一次啟動，2026-12-24 10:45–10:57）

> 首次以 Steam 重啟後 10:42 開始載入、10:47:31 `Loading finished`（本機失焦／VM 下世界生成約 3 分鐘）。進入新世界後有 `欢迎回来` 面板；按底部「关闭」後面才開始跑模擬（`Config.paused`／ScrollWindow 會暫停模擬）。新世界初始 4 單位、智慧生物人口 0。

- **載入成功**（首跑當時 5 個補丁；後新增 `ActorManager.createNewUnit` 後為 6 個）：`[patch] ... 實際已補丁 5 個：MapBox.clearWorld、Actor.die、MapStats.updateWorldTime、BabyMaker.makeBaby、MapBox.startTheGame`；`[Chronicle] 突破年表事件註冊完成`；`P1b 行為層初始化完成`；無 mod 相關例外。
- **初始人口**：`[SideTable] 世界就緒（world-ref-changed）uid=0c9ed31c8c414a56b66f21c87831973a 還原=0 … 存活單位=4`；`[RootLifecycle] 初始人口靈根分配完成：掃描=4 已給靈根=0 … 旗標寫入=True`（首跑尚無保底；4 個 30% 全沒中）。
- **自發累積**：跨日 log `補算 0.96～1.08 日`（實測每日換算正確）；存活由 4 爬到 50，期間 `新生兒獲得靈根：actorId=36 name=Eeeeww rootId=xxm_root_dual_water tier=Dual mask=6`（出生 Postfix 有觸發）；但首跑只有 1/50 有靈根、且忙碌 ×0.25 讓其 120 日只到 ~9 修為 → **發現兩個問題並修正**：① 忙碌倍率 0.25 太低 → 改 1.0；② 小世界初始全無靈根 → 加初始保底 1 名。另加出生檢查數統計 log 以確認 makeBaby 觸發次數。
- **時間／效能基線（首跑 1×，本機 VM）**：遊戲年 1／2／3 實時秒數 = **84.531s／86.877s／83.581s**（≈84–87 秒/遊戲年；1 遊戲日≈0.23s）；每日模組耗時中位數由 0.306ms（13 單位）升到 0.55ms（50 單位）；平均 1.56ms（第 1 年含初始分配尖峰）→ 0.86ms／0.72ms。
- **側表寫回**：1 名有靈根者期間 `寫回次數` 約每日 +1（30 天 +30），符合「一天一次 Flush」；`筆數=1`。

> 第二次啟動（含保底／倍率修正）結果見下方「6. 修正後複驗」。

## 6. 修正後複驗與正式驗收（2026-12-24 12:20–13:15）

> 建置：`dotnet build -c Release` 0 警告 0 錯誤；`sync_to_game.ps1 -Build` 同步 30 檔；`DevFastForwardAutoStart=false`。兩次實機運行：① 開發倍率 ×10 長跑（12:20–12:40）；② 無開發倍率乾淨複驗（12:45–13:15，pid 41084）。

### ① 開發倍率 ×10 長跑（測 1b-2）

- 啟動 log：`[FastForward] 測試設定 DevFastForwardAutoStart=true：開機即以 ×10 運行`；6 個 Harmony 補丁（含 `ActorManager.createNewUnit`）。
- 遊戲 ×5 跑到第 40 年：初始 4 單位（uid=`4e7ed196e00a4dde9d6062213a1c55cf`）→ 存活 67、有靈根 22、側表 22、死亡清理 23；突破成功 143、失敗 172（扣 20–40% 正常）、0 mod 例外。
- 首名 `actorId=2 ABC`：第 1 年日 33 凡人→練氣（×10）；第 153 日練氣→築基（遠小於 5 分鐘）→ **1b-2 ✅**。
- 畫面頂部世界事件通知可見「Qzo Qzozes 突破至筑基，踏上仙途！」「Wasal 突破至金丹，踏上仙途！」。年結實時秒數第 3 年起 15.7–20.8s（遊戲 ×5，約 17.2s）；每日模組耗時中位數 0.42–0.51 ms。
- 測完已把 `DevFastForwardAutoStart` 改回 `false` 並重建同步。

### ② 無開發倍率乾淨複驗（測 1b-1／1b-3／1b-4）

- 載入 log：`Loading finished`、6 補丁、`[Chronicle] 突破年表事件註冊完成`、`P1b 行為層初始化完成`、無 `[FastForward] … 自動開啟`；世界 uid=`239c83361d86404cbb500feab0759d83`。
- 初始人口：`RootLifecycle` 分配 actorId=2（mixed mask=11）、actorId=4（mixed mask=15）靈根；後續 `makeBaby`／`createNewUnit` 抽靈根 log 正常。
- **1b-1 ✅**：第 2 年日 key=450 `actorId=11 Crocrbe` 凡人→練氣（絕對第 450 遊戲日＝1.25 遊戲年；首名）；日 key=540 `ABC`、`BCD`；日 key=570 `Woof` → 4 名在 1.58 年內自發練氣。一路跑到第 16 年：累計成功 25（凡人→練氣 15／練氣→築基 9／築基→金丹 1）、失敗 11、渡劫 0、死亡清理 5、存活 49、有靈根 14、側表 14、寫回 5490 次、0 mod 例外；左上世界事件通知可見「Woof 突破至练气，踏上仙途！」「Woof 突破至筑基，踏上仙途！」。
- **1b-3 ✅**（連續未暫停年份；暫停會把 wall time 計入年秒數，含暫停的年不採用）：
  - 1×：第 1–3 年 84.124／77.911／75.805 s → 約 76–84 s/遊戲年。
  - 4×：第 10–12 年 21.440／21.064／21.505 s → 約 21 s/遊戲年。
  - 5×：第 15 年 17.098 s → 約 17 s/遊戲年。
  - 原版 WorldBox 0.51 速度選單只有 ¼×、½×、1×、2×、3×、4×、5×，**沒有 8×**（已改列 BACKLOG B-31；原 1b-3 驗收改量 1×／4×／5× 並註明原因）。
- **1b-4 ✅**：第 1–16 年每日模組耗時中位數 0.477–0.624 ms（典型 ≈0.50 ms；第 16 年 0.493 ms），年均 0.65–1.37 ms（360 樣本滾動）；效能基線取 **0.50 ms**，後續階段上限 0.60 ms。
- 操作踩坑：WorldBox 速度面板要先點左下沙漏叫出倍率鈕，再點倍率文字鈕展開 ¼–5 選單；`x4` 在選單展開後點選，成功後左側顯示 `x4`，年秒數才會從 ~76s 降到 ~21s。

## 7. 後續／待驗

- **已完成**：1b-1 ✅、1b-2 ✅、1b-3 ✅（1×／4×／5×；8× 原版無此檔）、1b-4 ✅（基線 0.50 ms）；突破即時年表通知已在畫面可見。
- **仍未手動確認**：年表「歷史面板」內單獨翻查（只確認即時通知）；P1a 剩餘驗收（1a-1 存讀 3 次一致、1a-3 1,000 次死亡清理、1a-4 舊檔相容、查看修士／測試推進按鈕點擊、`MapBox.clearWorld` 觸發）。
- **未做／技術債**：境界被動（B-32 **已決延後不擋 P2**：P2 只做練氣吐納讀所在格靈氣，其餘移 P3/P4）；大乘圓滿渡劫 status 30 秒到期後每日會重掛一次（P3 天劫流程一併處理）；初始靈根不限種族（動物也可有靈根，待決定是否只限智慧生物）；懷孕路徑繞過 `makeBaby` 的生育限制（B-24，與 P1b 無關）。
- **已修（2026-12-24 複審）**：`SideTableSystem.OnWorldCleared`／`Reload` 會呼叫 `CultivationSystem.OnWorldReset`、`RootLifecycleSystem.OnWorldReset`、`BreakthroughSystem.ResetCounters`，同進程同 uid 讀檔也會重跑 `ReconcileFromTraits`；`CultivationSystem` 改用 `Time.unscaledDeltaTime` 累加遊戲年實時秒數（排除暫停），補算日數正確累加；B-33 的 trait 套用失敗改為取消升階＋回滾 trait（不再寫側表）。

## 8. 複審修正（2026-12-24 午後）

- 問題：`RootLifecycleSystem._initializedUid` 未重置，同進程讀回同 uid 存檔會跳過 `ReconcileFromTraits`；`CultivationSystem._observedUid`／`_lastDayKey` 殘留，同 uid 同日讀檔不重啟追蹤；年結秒數含暫停時間；`ApplyRealmAndLifespan` 失敗仍推進側表（B-33）。
- 修正：`SideTableSystem.OnWorldCleared` 與 `Reload` 統一呼叫三個系統的 reset；`CultivationSystem.OnWorldReset` 清時間追蹤與效能樣本；新增每 tick `Time.unscaledDeltaTime` 年計時、`_processedDays += Math.Max(1, Round(pElapsedDays))`；`BreakthroughSystem`／`DevAdvancePower` trait 失敗時取消升階並回滾 `ApplyRealm(old)`；CultivatorPanel 與 CultivationSystem 註解同步實作。
- 建置與同步：`dotnet build -c Release` 0 警告 0 錯誤；`sync_to_game.ps1 -Build` 同步 30 檔、鏡像一致。
- **2026-12-24 14:05–14:23 實機複驗（WorldBox 0.51.2，pid 21172，1×）**：
  - 新世界 uid=`3935615bcbc143f7aa6af200b13f19d9`：初始保底 `DAB` 靈根 `xxm_dual_earth mask=20`、新生 `Birvicma` 抽到 `xxm_mixed mask=29`，第 150 日存活 7／有靈根 2／側表 2，0 例外。
  - **同進程同 uid 讀檔 3 次通過**：遊戲內自動保存後，同進程連續載入同 uid 自動存檔 3 次（載入點 key153 年1、key158 年1、key477 年2）。每次 log 都見 `Cultivation 世界重置`／`RootLifecycle 世界重置`／`SideTable 世界清除` → `世界就緒（world-ref-changed）uid=同` → `RootLifecycle 讀檔補救=2/2/4` → `開始追蹤世界時間` 重置為存檔位置、累計成功歸零；首日結算有靈根數＝側表筆數（2/2/4）。第 3 次讀檔後跑到第 7 年 key=2367：138 筆每日 log 中 `有靈根` 與 `側表筆數` 0 筆不一致；存活 47、有靈根 14、側表 14、突破成功 12、失敗 6、死亡清理 2、寫回 3107、0 例外。
  - **新計時法通過**：第 3 次讀檔後 1× 完整年秒數：第 3 年 76.305s、第 4 年 **73.820s（中途至少暫停 23s，日 key 維持 1080）**、第 5 年 76.781s、第 6 年 76.378s；部分年（第 2 年 243 日）53.284s。第 4 年含暫停仍與未暫停年同級 → `unscaledDeltaTime` 正確排除暫停；新口徑 1× 完整年約 73–77s（舊 wall-clock 76–84s 含停頓）。
  - 效能觀察：第 3–7 年每日中位數 0.62–0.71 ms、年均 0.74–1.86 ms，比 0.50 ms 基線略高；本輪有截圖／log 讀取干擾，建議 P2 前另做乾淨對照。
  - 未覆蓋：B-33 失敗分支未做故障注入（僅靜態確認回滾程式）；4×／5× 新計時法未重測；1a-3／1a-4／四神力 UI／年表歷史面板仍待驗。
- 初始保底／忙碌倍率為 P1b 可玩性調整，之後若做真正打坐 AI 再重新平衡。

## 9. P2 前置確認（2026-12-24 15:00–15:02）

- **乾淨效能對照 ✅**：新啟動 WorldBox 0.51.2（pid 29808）、新世界 uid=`c78880a08f87420ebb0f9d944aafcc3b`，原版 1×、無截圖／無 GUI 操作（僅每 5 秒讀 log），連續跑完第 1–4 個完整遊戲年（每年 360 樣本）：每日模組耗時中位數 **0.466／0.567／0.555／0.580 ms**（全部 ≤0.60 上限）、年均 1.889／0.990／0.779／0.801 ms（第1年含 warm-up）；第5年初 存活40／有靈根12／側表12／成功13／失敗2／死亡清理3／0 mod 例外。判讀：先前 reload 世界 0.62–0.71 ms 為截圖／同進程量測干擾，**不是真回歸**。
- **B-31 已決**：原版最高 ×5；P2 2-3／P5 5-1 改「5000 人原版 ×5 300 秒」（平均 ≤+10%、p99 ≤+20%）；dev×10 僅長時間平衡／壓力測試，不作 frame time 驗收；計劃書 v1.0 原文凍結，TESTING 為現行口徑。
- **B-32 已決**：境界被動延後、不擋 P2；P2 只做練氣吐納（修士面板讀所在格靈氣），其餘移 P3 戰鬥／天劫與 P4 宗門。
- 詳細數據與驗收表見 `03_專案管理/TESTING.md`「P2 前置確認」。