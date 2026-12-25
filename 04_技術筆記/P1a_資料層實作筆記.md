# P1a 資料層實作筆記（2026-12-24）

> 對應程式：`05_原始碼/XiuXianMod`（24 檔同步到 `Mods/XiuXianMod`），全部 `dotnet build -c Release` 0 警告 0 錯誤。
> 實機驗證狀態見 `03_專案管理/TESTING.md`「P1a 實作中實機驗證紀錄」。

## 1. 模組載入流程（`Core/ModClass.cs` OnModLoad）

1. `TraitRegistry.RegisterAll()`：註冊 trait 分組 `xxm_xiuxian`、16 個靈根 trait、8 個境界 trait（共 24 個）。
2. `StatusRegistry.RegisterAll()`：註冊渡劫 status `xxm_status_tribulation`（借 `burning` 圖示 `ui/Icons/iconFire`，duration 30s）。
3. `SideTableSystem.Init()`：只清記憶體、設待命，等世界就緒才讀檔。
4. `GamePatches.Apply()`：HarmonyId `cheng.xiuxianmod`，PatchAll 後 log 實際補丁到的 3 個方法（`Actor.die`、`MapBox.clearWorld`、`MapBox.startTheGame`）。
5. 依序註冊 `TestPower`、`InspectCultivatorPower`、`GrantRootPower`、`DevAdvancePower`；`PowerTab.EnsureTab()` 首次建立分頁並 `SetLayout(new List<string>{ "cultivation" })`（單一分組）。

## 2. 內容（Trait／Status）

- 靈根 trait id：`xxm_root_heaven_{element}`、`xxm_root_true_{element}`、`xxm_root_dual_{element}`（5 系）、`xxm_root_mixed`；五行 bit：金 1、木 2、水 4、火 8、土 16。
- 境界 trait id：`xxm_realm_qi`／`foundation`／`golden_core`／`nascent_soul`／`spirit`／`void`／`body`／`dacheng`；凡人 `xxm_realm_mortal` 只用 locale、無 trait。
- `ActorTrait.get_typed_id()` IL 回 `"trait"` → locale key `trait_<id>`／`trait_<id>_info`，trait 需 `has_locales = has_localized_id = has_description_1 = true`。
- 圖示暫借：靈根／境界 trait 用 `immortal` 的 `ui/Icons/actor_traits/iconImmortal`；渡劫 status 用 `burning` 的 `ui/Icons/iconFire`。
- `ApplyRoot(actor, roll)`：先移除所有靈根 trait 再加新的；`ApplyRealm(actor, realm)`：移除其他境界 trait 再加目標 trait、同步 `actor.stats["lifespan"]`。

## 3. 側表與存檔（`Systems/SaveSystem.cs`、`Systems/SideTableSystem.cs`）

- 存檔識別：`MapStats.custom_data` key `xxm_world_uid`（Guid N）；側表 JSON 存 key `xxm_sidetable`。
- 側表欄位：`CultivatorData { actorId, rootId, rootTier, elementMask, realmId, cultivation }`，記憶體 `Dictionary<long, CultivatorData>`。
- `LoadTable` 防禦：無資料 → 空表；JSON 壞 → warning＋空表；缺欄位 → 預設；未知 rootId → 無靈根；未知 realmId → 凡人；NaN／負數 → 0；重複／非法 actorId 丟棄；版本比模組新只警告、盡力讀。
- `Reload`：EnsureWorldUid → LoadTable → `PruneDeadActors`（用 `world.units.units_only_alive` 對照，砍不在存活清單的髒資料）。
- `OnActorDied`：移除該筆＋Flush；`Flush` 每次整表 JsonUtility 寫回 `custom_data`（write-through）。
- 觸發點：`Actor.die` Postfix → 死亡清理；`MapBox.clearWorld` Postfix → 清空記憶體；`MapBox.startTheGame` Postfix → 世界就緒重讀；另有 `EnsureWorld()` 惰性檢查（MapBox 參照或 uid 變動就 Reload）作為保險。

### 實測到的攔截點坑

- `MapBox.startTheGame` 已被 Harmony 補丁（log 顯示 3 個方法都補上），但實際啟動世界時 Prefix／Postfix 都沒被呼叫：推測遊戲的 SmoothLoader 在模組載入前就用委派快取了这个方法。→ **不能只靠 startTheGame 鉤子**；`EnsureWorld()` 的惰性檢查是必要的，實測第一次點神力時 log 出現「世界就緒（world-ref-changed）uid=… 還原=0 清髒資料=0 目前筆數=0 存活單位=4」，功能正常。
- `MapBox.clearWorld` 是否真的被呼叫到尚未實測（新開世界時因 uid 改變，惰性檢查照樣會 Reload）。

## 4. 神力與 UI（`Content/Powers/*`、`Content/UI/CultivatorPanel.cs`）

- 神力 id：`xxm_power_inspect`（查看修士）、`xxm_power_grant_root`（賜予靈根：洗髓重抽）、`xxm_power_dev_advance`（測試推進：每次 +100 修為，依境界表直接升階、更新境界 trait 與壽元、大乘圓滿掛渡劫 status；P1b 由正式修煉／快進工具取代）。
- **找單位**（`PowerHelpers.FindActorOnTile`）：`WorldTile._units` 實測點擊格子都是 0（單位不在格內清單），所以改掃 `MapBox.instance.units.units_only_alive`，按 `current_tile` 找半徑 8 格內最近單位（智慧生物優先），找不到記前 20 次 diag log（最近存活座標）。
- **NML 分頁**：`PowersTabExtension.SetLayout` 只能呼叫一次（之後再呼叫會 log「layout cannot be changed」）；必須在 `EnsureTab()` 一次寫好所有分組。實測兩個分組 `test`／`cultivation` 時，上面一排按鈕點不動、只有下面一排可點；已改成單一分組 `cultivation` 讓 4 顆按鈕（測試神力、查看修士、賜予靈根、測試推進）同組 2×2。**此單分組改動已編譯同步，但尚未重新啟動遊戲實測點擊。**
- **修士面板**：原用 NML `WindowCreator.CreateEmptyWindow`（`Resources.Load<ScrollWindow>("windows/empty")`）:
  1. 它加的 `WindowAsset` 沒有 `get_hovering_icons` 委派 → 原版 `HoveringBgIconManager.animate` 在 `GetInvocationList()` 拋 NullReferenceException；
  2. 這個 prefab 是帶「未找到／WORLD BOX 开发中」佔位圖的模板，自訂文字被蓋住看不到。
  → 改為自建 ScreenSpaceOverlay Canvas（sortingOrder 9000）＋Image 背景＋Button（點面板任意處關閉）＋Text；字型用 `Resources.FindObjectsOfTypeAll<Text>()` 借場景中所有 Text 的字型（實測拿到 `NotoSansCJKsc-Bold`，簡繁中文正常）。面板內容同時印到 Player.log `[修士面板]`。

## 5. 實機驗證摘要（2026-12-24 凌晨）

- 新世界（讀初始世界）：`[SideTable] 世界就緒（world-ref-changed）… 還原=0 清髒資料=0 目前筆數=0 存活單位=4` → **1a-2 新世界側表為空 ✅**。
- 賜予靈根神力：對編號 #2 動物 ABC 使用 → `[賜予靈根] actorId=2 name=ABC → xxm_root_dual_fire tier=Dual mask=9 ×1.4`（異靈根・火，金火）、面板顯示「杂灵根（金木火）」等多次重抽、側表筆數=1、寫回次數遞增。
- 修士面板：截圖確認米黃字＋深棕底面板顯示齊全（姓名／靈根／境界／凡人 0.0/100／倍率／靈氣 50／壽元 1000／世界識別 8 碼／側表筆數 1／點一下面板關閉），點面板即關閉（log `[修士面板] 已關閉`）。
- P0 測試神力在新分頁仍可觸發（log `★ P0 測試神力已觸發！… 位置=(244,243)`）。
- **未完成**：查看修士／測試推進兩顆按鈕的實際點擊、單一分組版面重測、存讀 3 次一致（1a-1）、1,000 次死亡清理（1a-3）、舊檔相容（1a-4）。詳細列在 TESTING.md。

## 6. 審查後修正（2026-12-24）

- `SideTableSystem.PruneDeadActors`：存活清單 null 或空（世界還沒載完）時不再視為全死，跳過清理，避免把還原的側表剃光並寫回覆蓋存檔。
- `SideTableSystem.EnsureWorld`：多比 `map_stats`／`custom_data` 參照，讀檔若換掉這兩個物件（即使 uid 相同）也會 Reload；`Reload` 以寫入後讀回的 uid 為準，避免寫入失敗時無限 Reload。
- `AddCultivation`／`SetRealmAndCultivation`：補 Infinity 與 1e15 上限防守，和 `SaveSystem` 一致。
- `RootTable.NormalizeMask`：Dual 一律正規化為主系＋恰好一副系；`GetSingle` 補索引範圍檢查。
- `GrantRootPower`：`ApplyRoot` 失敗時把側表同步為無靈根，不讓側表宣稱角色身上不存在的靈根。
- 移除 `MapBox.startTheGame` 診斷 Prefix；`MapBox.clearWorld` Postfix 加 `CultivatorPanel.Hide`；`PowerTab` 縮排整理。以上皆只過編譯／同步，尚未進遊戲重測。