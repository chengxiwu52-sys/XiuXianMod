# P4 前置：API Spike 與門檻校準筆記

> 日期：2026-12-25
> 範圍：進入 P4「宗門」前的 go/no-go、WorldBox 0.51.2 API spike、100 年門檻校準
> 證據：封存日誌 `03_專案管理/實機日誌/2026-12-25_P4前置_APIspike_100年門檻校準_Player.log`（1,358,604 bytes，uid `75591212c4e54f94b4f1966f3c6e21ed`，0 mod 例外）
> 測試開關：`Mods/XiuXianMod/dev_test.txt` 加 `p4_spike=1`；同步後已從鏡像清除，不影響正式玩法

---

## 一、go/no-go 裁決（計劃書 §5／§6）

- 現行 P1b「打坐 AI」＝時間到自動累積＋閒置探針骨架（`MeditationIdleMultiplier == MeditationBusyMultiplier == 1.0`，無可見打坐姿勢與速度差）。
- 裁決：**依計劃書 §6 風險表的退化路徑「時間到自動累積＋神力加速」通過 go/no-go（有條件 GO）**；不降級 C 路線。
- 依據：P1b 驗收條款未要求打坐演出；P2／P3 已在此基礎驗收；P4 宗門依托王國／文化／側表／年表，不依賴打坐動作。代價是 P4 玩家仍看不到角色主動打坐，列後續打磨（BACKLOG），不擋 P4。

---

## 二、API Spike 結果（實機＋唯讀反射）

### 1. 自訂修仙文化特質：可行 ✅

- 型別：`CultureTrait` 繼承 `BaseTrait<CultureTrait>`；`AssetManager.culture_traits` 為 `BaseTraitLibrary<CultureTrait>`，有 `add`／`has`／`list`。
- 實作：`Core/P4Preflight.cs` 於 Mod 載入時 `new CultureTrait()`，動態填 `id="xxm_culture_spike"`、`has_locales=false`、`rarity=R0_Normal`、`spawn_random_trait_allowed=false`、`spawn_random_rate=0`、`needs_to_be_explored/show_in_meta_editor/show_for_unlockables_ui/can_be_in_book=false`、`can_be_given/can_be_removed=true`、`base_stats=new BaseStats()`；圖示與分組複製原版第一筆（`ui/Icons/culture_traits/culture_trait_youth_reverence`／`happiness`），`AssetManager.culture_traits.add(t)`。
- 實機 log：
  - `[P4Spike] 文化特質註冊：id=xxm_culture_spike 結果=True ... 原版文化特質數=79`（註冊後 library 計數 79）
  - `[P4Spike] 王國#1 ... 文化=1 ... 文化特質(前)=False addTrait=True hasTrait=True`
- 持久化：最新 autosave `AppData\LocalLow\mkarpenko\WorldBox\autosaves\1798184512\map.wbax` 以 UTF-8 位元組搜尋到 `xxm_culture_spike`（原生文化特質清單已序列化）。**尚待補驗**：實際重新載入該存檔後 `culture.hasTrait` 仍為真（本輪只驗到寫入 autosave 位元組）。
- 正式 P4 待辦：加三語 locale key（`has_locales=true`）、挑正式圖示、決定是否 `spawn_random_trait_allowed=false`。

### 2. 王國／文化／領袖：可行 ✅

- 實機 log（世界第 1 年）：
  - `[P4Spike] 世界資料：王國=1/1 文化=1 自訂文化特質已註冊=True 戰爭管理器數=0`
  - `[P4Spike] 王國#1 id=1 名稱=[Kingdom:1 "Suffitanod" Cities:1 Units:3 King:7] 城市=1 人口(getPopulationPeople)=3 領袖=Aleran(id=7) 文化=1 宣戰中=0 ...`
- 可用 API：`world.kingdoms.list`（`List<Kingdom>`）、`world.cultures.list`、`kingdom.king`（Actor，可為 null）、`kingdom.getCulture()`、`kingdom.countCities()`、`kingdom.getPopulationPeople()`、`kingdom.getUnits()`、`kingdom.getID()`、`kingdom.wild`、`kingdom.getWars(false)`。
- 世界生成注意：自動生成的新世界可能只有動物、無智慧生物（本機首次生成的 uid `985cbaae…` 就是 0 智慧人口）；spike 在 `p4_spike=1` 下補種 4 名 `human`（`MapBox.units.spawnNewUnit("human", tile, false, true, 0f, null, false, true)`）作為校準起點，之後世界自行建村立國（第 1 年王國=1）。正式 P4 不依賴此測試行為；P4 驗收世界需自行準備≥2 個王國或高人口世界。

### 3. 宣戰／戰爭：API 存在，實際戰爭事件待 P4 驗收取證 ⚠️

- 靜態：`Kingdom.getWars(Boolean)`、`isInWarWith(Kingdom)`、`isEnemy(Kingdom)`、`WorldManager.wars.list`、`War.main_attacker`／`main_defender`／`getWarSide` 存在；`world.wars.list` 可讀。
- 實機：`k.getWars(false)` 呼叫成功，第 1 年回傳 0 場（`宣戰中=0`，`戰爭管理器數=0`）；本輪 100 年只有 1 個王國，無從發生國際戰爭。P4 實作時需在 `參戰` 或年表事件中記錄真實 `War`，完成「≥1 次宗門間敵對事件」驗收。

### 4. 掌門獨立頭銜：**沒有原生 Actor 頭銜 API** ⚠️

- `Actor` 及組件內無 `title` 欄位／頭銜系統；只有 `is_profession_king`／`isKing`／`isCityLeader`；`Kingdom.king` 是原版國王。組件內所有 `title` 欄位皆為 UI／世界紀元等，不是角色頭銜。
- P4 方案：掌門＝側表 `sectTitle`（或宗門領袖 id）＋自建宗門面板與年表呈現；若要頭頂／名稱標示，需自建 UI 名稱後綴或另尋 hook（不依賴原版王位繼承）。原版 `Kingdom.king` 可作「王國領袖」參考，但宗門掌門以宗門內境界最高者計算（依計劃書 tie-break）。

### 5. 師徒：無原生 API ⚠️

- Actor 有 `hasBestFriend`／`setBestFriend`、`isRelatedTo`、`clan`、`kingdom`，無師徒 API。
- P4 方案：側表記 `masterActorId`／入宗先後；不強依賴原版關係欄位。

### 6. 宗門 UI 入口：自建 Canvas 面板（決策）✅

- 本模組 `CultivatorPanel` 自建 Canvas 已在 P1a／P3 實機反覆驗證中文顯示與點擊；`MapBox`／`Actor` 沒有可直接掛原版王國視窗分頁的已驗證 hook。
- P4 採自建 Canvas 宗門面板（顯示掌門、長老人數、弟子數、靈脈佔有、宗門戰績）；入口用既有「修仙」分頁神力按鈕或面板按鈕；不強行改原版王國 UI。本輪未做 UI 實機 spike（不需動原版王國 UI，按 P1a 已驗證的自建 Canvas 路線）。

---

## 三、100 年門檻校準

### 設定

- 世界：uid `75591212c4e54f94b4f1966f3c6e21ed`，256×256，`speed=x5`，`p4_spike=1`，`stop_year=100`。
- 起始：空白世界補種 4 名 `human`（生存並在年 1 建村立國）；100 年後 year=101 由 DevHarness 暫停。
- 統計口徑：每遊戲年掃 `world.units.units_only_alive`，只把 `a.kingdom != null && !a.kingdom.wild` 的單位計入王國人口與王國修士；境界來自側表 `realmRef`（練氣以上 Index≥1；金丹以上 Index≥3）。**每王國行才是校準口徑**；`總計` 行包含野生動物（本模組 RootLifecycle 會給部分野生單位靈根，非 P4 宗門人口），不作為門檻依據。

### 結果

| 指標 | 數值 |
|---|---|
| 王國數（年末） | 1（`Suffitanod`，id=1，文化=1；第 1 年 1 城 3 人；第 68 年起 2 城） |
| 首次達標（定稿門檻：人口≥50、練氣以上≥10、佔比≥12%） | **第 68 年**：pop=50、練氣以上=19、佔比 38.0%、金丹以上=2、掌門 Thulfarith(id=274) |
| 連續達標 | 第 68–101 年，共 34 個年快照（無中斷） |
| 首次「練氣以上 ≥ 10」 | 第 56 年 |
| 首次「人口 ≥ 50」 | 第 68 年（**同時也是定稿門檻首次達標的綁定條件**） |
| 第 101 年（100 年模擬終點） | pop=93、練氣以上=20（21.5%）、金丹以上=8、掌門 Dywin(id=449)、城市=2 |
| 全程最大 | pop=93、練氣以上=21、金丹以上=8、佔比=40.4% |
| pop≥50 的年份 | 34 年，練氣佔比 19.0–40.4% |
| 掌門（原版國王）序列 | Aleran(id=7) → Deodalulf(id=28) → Gulfisud(id=120) → Thulfarith(id=274) → 第 71 年快照為「無」→ Dywin(id=449)；共 5 次以上更替，1 個年快照無領袖 |
| 降門檻（50/6/8%）首次達標 | 同為第 68 年（因人口≥50 綁定；練氣數與佔比在該年早已滿足） |
| 效能／穩定 | 100 年 0 mod 例外；year 101 當日修煉耗時中位數 0.509 ms（僅參考） |

### 結論與建議

1. **維持定稿門檻 50／10／12%**：在此只有 4 名初始人類的低人口世界，第 68 年仍可首次達標並連續保持到第 101 年（終點 pop 93、練氣 20 人、金丹 8 人），P4 的「100 年出現 ≥ 1 宗門」可成立。
2. Config 降門檻 8%／6 人保留作 fallback；因人口 50 是綁定條件，只降佔比／人數不會讓門檻更早出現（除非未來另外調人口門檻，本輪不改計劃）。
3. **P4 驗收世界注意**：此自然低人口世界 100 年只有 1 個王國，無法同時驗「≥ 1 次宗門間敵對事件」；P4 的 100 年驗收需用 ≥ 2 個王國或較高人口（例如 2–3 個初始聚落／100+ 人）的世界；建議 P4 正式測試時用 dev harness 造兩個相距較遠的聚落各自立國，或加高人口世界。
4. 掌門 succession：原版 `king` 會自然更替（本輪看到 5 次以上）且更替中可能為 null；P4 掌門計算需容許 `king == null` 的資料年並在 1 年內產生新掌門或衰退。

---

## 四、本輪新增／修改的技術檔案

| 檔案 | 說明 |
|---|---|
| `Core/P4Preflight.cs` | P4 前置 spike：僅 `dev_test.txt` 有 `p4_spike=1` 時註冊 `xxm_culture_spike` 文化特質（純 dev，不影響正式玩法） |
| `Core/ModClass.cs` | `OnModLoad` 呼叫 `P4Preflight.Init()` |
| `Core/DevTestHarness.cs` | 新增 `p4_spike=1`：空白世界補種 4 名 human、王國／文化／領袖／戰爭／文化特質 API 一次 spike、每年 `[P4校準]` 王國門檻快照 |
| 原始碼檔數 | 40 → **41 檔**（新增 `Core/P4Preflight.cs`）；`dotnet build -c Release` 0 警告 0 錯誤；鏡像同步 41 檔，`dev_test.txt` 已清除 |

---

## 五、遺留（不阻擋 P4，列入 P4 首個實機窗口）

1. CultureTrait 重載實際驗證：載入 autosave 後 `culture.hasTrait("xxm_culture_spike")==True`（本輪只驗 autosave `map.wbax` 位元組含此 id）。
2. 真實戰爭事件：`getWars` 可呼叫但只看到 0 場；P4 需在 ≥2 王國世界取證宣戰／戰爭事件。
3. UI 宗門面板：採自建 Canvas 路線，本輪未實作實機畫面。
4. 正式文化特質 locale／圖示／分組：spike 用原版圖示＋`has_locales=false`，P4 正式版需補三語文案。