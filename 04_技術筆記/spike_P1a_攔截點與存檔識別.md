# spike_P1a_攔截點與存檔識別

> 日期：2026-12-23　WorldBox 0.51.2（Steam）＋ NeoModLoader 1.2.1　狀態：**有效**（P1a spike 暫時碼，結論落地後 `Spikes/`、`Patches/SpikePatches.cs` 會移除）

這份筆記是 P1a 四項 spike 的實作與實測結果：**在哪個方法攔截、怎麼攔、實際 log 長什麼樣、結論是什麼**。
方法：Mono.Cecil 靜態讀 `worldbox_Data\StreamingAssets\mods\NML\Assembly-CSharp-Publicized.dll`（2564 個 type）＋ Harmony（NML 內附 `NML\Assemblies\0Harmony.dll`，AssemblyVersion 2.9.0.0）在遊戲內實測。

---

## 一、Harmony 套用方式（已實測）

- `XiuXianMod.csproj` 加 `<Reference Include="0Harmony">` → `HintPath = $(WorldBoxDir)\worldbox_Data\StreamingAssets\mods\NML\Assemblies\0Harmony.dll`、`<Private>false</Private>`。
- `Patches/SpikePatches.cs`：`new Harmony("cheng.xiuxianmod.spike").PatchAll(Assembly.GetExecutingAssembly())`，在 `ModClass.OnModLoad` 尾端呼叫 `SpikePatches.Apply()`（`_applied` 防重入）。
- log 證據（載入時）：`[spike] Harmony patches 已套用（makeBaby / canBreed / checkNaturalDeath），HarmonyId=cheng.xiuxianmod.spike`。
- NML 1.2.1 的 memload DLL 內含 `0Harmony`／`/Assemblies` 字串 → **NML 執行期編譯會自動帶這個參考**，不必自己複製 dll 到 `Mods\`。
- 複核（2026-12-24）：Cecil 掃 `NeoModLoader_memload.dll`（220 個 type）→ **沒有任何 `*Listener`／`*Handler`／`*Event` 類型**，`Listener` 字串只出現在 UnityEvent 的 `AddListener` 等 → 確認 NML 1.2.1 沒有 listener 註冊 API。

---

## 二、四個 spike 的攔截點與實測

### ① 出生事件 → 靈根（Postfix on `BabyMaker.makeBaby`）

- **方法**：`BabyMaker` 是**靜態類別**（無欄位、無 instance），唯一聲明：
  `static Actor makeBaby(Actor pParent1, Actor pParent2, ActorSex pForcedSexType, bool pCloneTraits, int pMutationRate, WorldTile pTile, bool pAddToFamily, bool pJoinFamily)`。
- **為何是共同出口**：IL 顯示 `new ActorData()` → `set_id(MapStats.getNextId("unit"))` → `set_asset_id(asset.id)`；callers 包含 `makeBabyFromPregnancy`、`makeBabyFromMiracle`、`makeBabyViaFission/Budding/Vegetative/Parthenogenesis`、`startSoulborneBirth`、`spawnBabyFromSpore`、`newImmediateBabySpawn`、`BabyHelper.debugTryToMakeUnit` → 自然生育、奇蹟、分裂、孢子…幾乎所有出生路徑都經過它。
- **Patch**：`[HarmonyPatch(typeof(BabyMaker), nameof(BabyMaker.makeBaby))]`，`static void Postfix(Actor __result, Actor pParent1, Actor pParent2)`。`__result` 即新生兒；`pParent1/pParent2` 取得雙親（無性路徑 `pParent2 = -1`）。新生兒 id 已配置好（`__result.data.id`）。
- **實測 log**（單次啟動 10 筆，`SpikeState.MaxLogs=10`）：
  `[spike①] makeBaby 完成：babyId=28 parent1=10 parent2=-1 traits=4 total=1` … `babyId=37 parent1=18 parent2=16 traits=3 total=7`、`babyId=40 parent1=13 parent2=12 traits=2 total=10`。
  有性（雙親都有 id）與無性（`parent2=-1`）路徑都捕到。
- **結論：✅ 能。** 靈根可在 Postfix 內依 `pParent1/pParent2` 的靈根（或無靈根）用 §3.3 遺傳規則抽定，再 `__result.addTrait(...)`／寫入側表。
- 注意：Prefix/Postfix 只會在「真的生出 Actor」時跑；流產/失敗不會。正式版要決定「無靈根父母」是否也抽（照定稿：有機會突變）。

### ② 阻止高境界生育（Prefix on `Actor.canBreed()`）

- **方法**：`Actor.canBreed()` public instance → bool。原版邏輯：`isAlive` → `isBreedingAge()` → `haveNutritionForNewBaby()` → 非 pregnant/afterglow → true。
- **Patch**：`[HarmonyPatch(typeof(Actor), nameof(Actor.canBreed))]`，`static bool Prefix(Actor __instance, ref bool __result)`：若 `SpikeState.IsMarked(__instance)` → `__result=false; return false;`（跳過原版）。未標記者 `return true` 不影響原版。
- **實測 log**：`[spike②] canBreed 對標記單位回 false：id=1 breedingAge=True blocks=1` … `blocks=10`（同一場內遊戲自己輪詢呼叫 + 我們直接呼叫）；並看到標記單位的 block 次數持續增加（`blocks=4,5,6…`）→ **遊戲確實會定期呼叫 canBreed，攔截生效**。
- **結論：✅ 能（軟性／硬性都可以）。** 金丹 ×0.3 可在 Prefix 內 `__result = 原版結果 && (rng.NextDouble() < 0.3)`（或 postfix 改 `__result`）；元嬰以上直接 `__result=false`。
- 注意：`canBreed` 只是「能不能開始」的判定；生育是否還有其他入口（例如懷孕判定、`makeBabyFromPregnancy` 直接繞過 canBreed）要在 P1a 實作時再確認：可再加一個 `makeBaby` Prefix 檢查父母境界，若違規直接 `return false` 不產生。→ 列 BACKLOG。

### ③ 延後死亡年齡／壽元（Prefix on `Actor.checkNaturalDeath()`）

- **方法**：`Actor.checkNaturalDeath()` public → bool。原版讀 `WorldLawLibrary.world_law_old_age.isEnabled()`、`hasTrait("immortal")`、`getAge()`(int)、`stats["lifespan"]`(float，`BaseStats` indexer getter/setter)。
- **Patch**：`[HarmonyPatch(typeof(Actor), nameof(Actor.checkNaturalDeath))]`，`static bool Prefix(Actor __instance, ref bool __result)`：標記單位 → `__result=false; return false;`。
- **實測 log**：`[spike③] checkNaturalDeath 對標記單位回 false：id=1 age=55 lifespan=1228 blocks=1` … `id=3 age=59 lifespan=1325 blocks=10`（blocks 持續增加 → 遊戲自然輪詢有走進來）。
- **結論：✅ 能。** 兩種正路：① Postfix 前把 `stats["lifespan"]` 改寫成境界壽元（600／1500／3000／6000／12000／25000），原版邏輯自然延後；② Prefix 直接回 false 並自行排程死亡。定稿 §3.3 壽元表可直接用修 `lifespan` 的做法，對原版最溫和。
- 注意：`checkNaturalDeath` 以外的死法（戰爭、瘟疫、天劫、溺水…）不受影響，也不會被我們攔（符合設計：修士只延壽，不是無敵）。

### ④ 存檔識別欄位（`MapStats.custom_data`）

- **Cecil 事實**：
  - `Actor.data` → `ActorData : BaseObjectData : BaseSystemData`；`BaseSystemData` 有 `long id`（`get_id()/set_id(long)`）、`double created_time`、public `custom_data_int/long/float/bool/string`（`CustomDataContainer<T>`，有 `get_Item/set_Item/TryGetValue/Remove`）與 `set/get/removeString/removeLong`。→ 每隻 Actor 也可掛自訂資料。
  - `MapBox.map_stats`（`MapStats`）有 `public SaveCustomData custom_data`（`SaveCustomData : BaseSystemData`，同一套自訂容器）。`MapStats` 在 `SavedMap.mapStats` 內。
  - `MapBox.current_world_seed_id` 是 **static**（用實例存取會 CS0176）；`SaveManager.currentSavePath`、`currentSlot`、`getMapCreationTime(path)` 也都 **static**。
  - `WorldTile._units`（`List<Actor>`）；`MapBox.instance.units`（`ActorManager`）有 public 欄位 `units_only_alive`（存活清單）、`units_only_civ`、`units_only_wild`…
- **做法**：在 `MapBox.instance.map_stats.custom_data` 讀寫字串 key `xxm_world_uid`（`Keys.MapCustomWorldUid`）：讀空 → `Guid.NewGuid().ToString("N")` 寫入；讀有 → 沿用。
- **實測 log**（同一場、連點多次）：
  - 第 1 次：`[spike④] (點擊) seed=1 slot=0 path= creationTime= worldTime=127.1 mapUid=58f94bd5fb04491d8bc42a13fe67199e (新產生並寫入)`
  - 之後 3 次：`mapUid=58f94bd5fb04491d8bc42a13fe67199e (讀到既有值)`
  - 另開新世界那次：`mapUid=08a12fc9a6774f36b23e444fdcb0ee3d (新產生並寫入)` → **新世界不會沿用舊 uid。**
- **「真的跟著存檔走」的直接證據**：遊戲每 5 分鐘自動存一次到 `%USERPROFILE%\AppData\LocalLow\mkarpenko\WorldBox\autosaves\<unix時間戳>\`（`map.meta` / `map.wbax` / `map_stats.s3db` / `preview*.png`）。自動存檔的 **`map.meta` 是 JSON**，內容直接看到：
  `"mapStats":{ … "custom_data":{"custom_data_string":{"xxm_world_uid":"58f94bd5fb04491d8bc42a13fe67199e"}}, … }`
  且 `map.wbax` 也含 `xxm_world_uid` 與該 uid（`map_stats.s3db` 是統計表，不含這欄）。→ `MapStats.custom_data` 會序列化進存檔。
- **結論：✅ 有現成可用的存檔識別欄位**：`MapStats.custom_data` 字串 key（模組自寫 UUID）。不一定要退回「種子＋建立時間」。
- 備註：`SaveManager.currentSavePath` 在新世界（未手動存檔）是空字串、`currentSlot = 0` → 不要把 slot 當唯一識別（每個槽都可能重複）。autosave 資料夾名稱也是時間戳、每次新目錄。`map.meta` 另有 `"modded":true,"modsActive":["NeoModLoader"]` 可當「有沒有模組痕跡」的輔助。
- 待補：手動存檔 → 重開遊戲 → 載入該存檔後 `[spike④]` 應印「讀到既有值」的 round-trip 實測（目前證據是 autosave 檔案內容 + 同場讀回），列入 P1a `SaveSystem` 實作時的 1a-1 驗收一起做。

---

## 三、暫時程式碼（P1a 清理清單）

| 檔案 | 內容 | 清理時機 |
|---|---|---|
| `Patches/SpikePatches.cs` | `SpikePatches.Apply()`＋`SpikeBirthPatch`／`SpikeBreedPatch`／`SpikeDeathPatch` | spike 結論落地後；正式版的攔截改放 `Patches/` 對應各系統 |
| `Spikes/SpikeState.cs` | 記憶體標記 `_marked`、`ProbeTile`、`LogSaveIdentity`、`MarkFromWorld`、`FindAliveById` | 同上（整個 `Spikes/` 刪掉） |
| `Content/Powers/TestPower.cs` | `OnPowerClicked` 尾端呼叫 `SpikeState.ProbeTile(pTile)`；`TabGroupId` 已改 public | 移除 SpikeState 呼叫；`TabGroupId` 可留 |
| `Data/Keys.cs` | `MapCustomWorldUid = "xxm_world_uid"` | 移到正式 `SaveSystem` 用的 key |
| `Core/ModClass.cs` | `OnModLoad` 呼叫 `SpikePatches.Apply()` | 換成正式系統初始化 |
| `XiuXianMod.csproj` | `0Harmony` 參考 | **保留**（正式版繼續用 Harmony） |

---

## 四、這次踩到的坑（操作面，寫給下次的自己）

1. **Spike 神力按鈕在遊戲中找不到可點位置**：另建的第二顆 GodPower 按鈕老是點不到（不管用哪個座標都只觸發 P0 按鈕）→ 最後**借 P0 測試神力按鈕的 `OnPowerClicked`** 當探針入口（程式已刪 `Spikes/SpikePower.cs`）。正式多神力按鈕若遇到同樣狀況，先確認 `PowersTabExtension.HasGroup(groupId)`／`AddPowerButton` 分組是否存在，別急著改座標亂試。
2. **PowerShell 直接 `Start-Process worldbox.exe` 的視窗 GCU 綁不到**；要 `gcu.getApp('steam://rungameid/1206560')`（常 DEADLINE_EXCEEDED 20s 但 Steam 真的會啟動，之後用 `Get-Process worldbox` 確認 pid）。視窗要等 `Player.log` 出現 `Loading finished` 再 `listWindows(pid)` → `getApp(app,{windowId})`，太早會 `Cannot capture observation window identity and geometry`。
3. **新世界初始是空的**：`ProbeTile` 點擊格 `_units` 常常是 0。改成：點擊格沒單位時，從 `MapBox.instance.units.units_only_alive` 取 3 隻標記。另加「直接呼叫 `actor.canBreed()`／`actor.checkNaturalDeath()`」驗證 Harmony Prefix（不必等遊戲自然輪詢）。
4. **Player.log 每次啟動會輪替**（舊的只留 `Player-prev.log`，更早的會被覆寫）→ 重要 log 證據要當下截錄到文件。
5. 視窗截圖的座標是 0–1000 正規化；本機 `worldbox.exe` 視窗下，實測可用座標：關 debug log 紅 X `[972,133]`、歡迎面板「关闭」`[584,812]`、底部分頁列 y≈`843`（實測：修仙分頁 x≈`601`、⋯分頁 x≈`575`、生物分頁 x≈`459`、第 2 個分頁 x≈`421`）、修仙分頁內第一顆按鈕 `[99,888]`、地圖中央約 `[480,500]`。座標若換機／換視窗大小要重新對。