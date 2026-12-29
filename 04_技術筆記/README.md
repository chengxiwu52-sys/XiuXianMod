# 技術筆記

> 這裡放「查得到的東西」：NML / Harmony 的 API 怎麼用、反射查到什麼遊戲類別與方法、程式片段、踩坑與解法。寫給三個月後的自己看。

## 建議用法

- 一個主題一個檔，命名 `主題.md`，例如：
  - `NML_建立trait.md`
  - `NML_建立神力按鈕.md`
  - `spike_出生事件.md`（配 `TESTING.md` P1a spike ①）
  - `存檔讀寫.md`
- 每個檔開頭寫：**日期／WorldBox 版本（0.51.x）／狀態（有效／已失效）**——遊戲更新後失效的筆記要標出來。

## 常駐連結

| 用途 | 連結 |
|---|---|
| 官方模組教學（目錄／原版代碼文檔） | https://worldboxopenmods.gitbook.io/mod-tutorial-zh |
| 創建裝備（`ItemAsset`、`ItemAssetCreator`、`action_special_effect`） | https://worldboxopenmods.gitbook.io/mod-tutorial-zh/you-xi-nei-rong-tian-jia/itemcreator |
| ModTemplate | https://github.com/WorldBoxOpenMods/ModTemplate |
| Harmony 文件 | https://harmony.pardeike.net/articles/intro.html |
| DevBridge + wb-shell（REPL／熱重載／除錯浮層） | https://gamebanana.com/tools/24422 |

## 已確認的事實（有來源的）

| 事實 | 來源 | 日期 |
|---|---|---|
| 原版裝備系統為 `ItemAsset`（武器/防具/飾品/材質/詞條七類） | NML 教學「創建裝備」 | 2026-12-22 |
| NML 首次安裝需遊戲開 Experimental Mode | NML 工作坊頁 | 2026-12-22 |
| 工作坊有假冒 NML 上傳 → 只從官方來源下載 | NML 工作坊頁警告 | 2026-12-22 |
| 適用版本 0.51.2／Unity 2022.3.60f1（Mono） | 社群相容性表 | 2026-12-22 |
| 本機 NML 為 1.2.1（`Company=WorldBoxOpenMods`、`Product=NeoModLoader`），裝在 `worldbox_Data\StreamingAssets\mods\`；Experimental Mode 已開 | 本機 DLL 版本資訊／`Player.log` | 2026-12-23 |
| NML 在執行期編譯 `Mods\<模組>\` 內所有 `.cs`（不載入預編譯 dll）；改碼需重啟；`bin/obj` 不可進 `Mods\` | P0 實測＋官方 ModTemplate | 2026-12-23 |
| NML 本地化檔名：`cz.json` 簡中、`ch.json` 繁中、`en.json` 英文（本機語言簡中 → 讀 `cz.json`） | 官方 ModDeclaration 教學＋P0 實測 | 2026-12-23 |
| 原版有全域 `Config` 類別 → 模組自訂 Config 改名 `XiuXianConfig` 避免撞名 | P0 編譯錯誤 | 2026-12-23 |
| 自訂分頁 `TabManager.CreateTab` ＋ `PowerButtonCreator.CreateGodPowerButton` 可用；先註冊 `AssetManager.powers.add(power)` 再建按鈕 | P0 實測（見筆記） | 2026-12-23 |
| NML 自己的事件監聽掃描在 0.51.2 **初測時出現** 3 筆 `Failed to construct listener instance of ...Listener+<>c`（ActorTryToAttack／PlotStart／WarStart）；修正後複驗那次**未出現**（原因未明）；**NML 1.2.1 沒有可用的 Listener 註冊 API → 本專案一律走 Harmony** | `Player.log` 435–437 行（初測）＋P1a spike ① | 2026-12-23 |
| Harmony 可用：NML 內附 `NML\Assemblies\0Harmony.dll`（2.9.0.0）；csproj 加 `<Reference Include="0Harmony">`、`<Private>false</Private>`，NML 執行期編譯會自動帶 | `Player.log` `Harmony patches 已套用` | 2026-12-23 |
| 出生共同出口：`BabyMaker.makeBaby`（靜態）→ Harmony Postfix 取 `__result`／`pParent1`／`pParent2`（無性 `-1`） | spike ① 實測 | 2026-12-23 |
| 生育：`Actor.canBreed()` public bool → Prefix 可回 false；自然死亡：`Actor.checkNaturalDeath()` public bool → Prefix 可回 false；壽元讀寫 `stats["lifespan"]`(float) | spike ②③ 實測 | 2026-12-23 |
| 存檔識別：`MapBox.instance.map_stats.custom_data.set/get(string)` 會序列化進 `map.meta`（JSON 的 `custom_data.custom_data_string`）與 `map.wbax`；`MapBox.current_world_seed_id`、`SaveManager.currentSavePath/currentSlot/getMapCreationTime` 都是 **static** | spike ④ 實測（autosave 檔案） | 2026-12-23 |
| 單位清單：`MapBox.instance.units`（`ActorManager`）有 public `units_only_alive` 等 List；`WorldTile._units` 在 0.51.2 實測點擊格多為 0（單位不靠它同步）→ 找單位要掃 `units_only_alive` 比對 `Actor.current_tile` | Cecil＋P1a 實測 | 2026-12-24 |
| NML 分頁：`SetLayout` 只能設一次；`WindowCreator.CreateEmptyWindow` 的 `WindowAsset.get_hovering_icons` 為 null（原版 `HoveringBgIconManager.animate` 會 NRE），且 `windows/empty` prefab 是「未找到」佔位模板 → 自訂面板改用自建 Canvas | P1a 實測 | 2026-12-24 |
| Harmony：`harmony.GetPatchedMethods()` 可列出實際補丁方法；`MapBox.startTheGame` 清單有它但啟動世界時 Prefix／Postfix 未觸發（推測 SmoothLoader 委派早於模組載入快取），改成 `EnsureWorld()` 惰性 Reload | P1a 實測 | 2026-12-24 |
| 世界時間：`MapBox.getCurWorldTime()` → `MapStats.world_time`（double）；`MapStats.updateWorldTime(float pElapsed)` 只在 `MapBox.updateSimulation` 非暫停（`!isPaused()`，`_is_paused = Config.paused \| ScrollWindow.isWindowActive() \| RewardedAds.isShowing()`）時呼叫 → 是穩定的模擬驅動點；`Date` 換算 year≈60 world_time、day=1/6（360 日/年） | Cecil IL＋P1b 實測 | 2026-12-24 |
| Harmony `MapStats.updateWorldTime` Postfix 實測有效：新世界進入後 log 依世界時間每日輸出 `[Cultivation] … 補算 0.96～1.08 日`；暫停（有歡迎視窗）時不會觸發 | P1b 實測 | 2026-12-24 |
| 世界年表：`WorldLogAsset`（id/locale_id/group/path_icon/color/text_replacer）加入 `AssetManager.world_log_library.add`；`WorldLogMessage(asset, special1, special2, special3)` 會自動設 timestamp；`WorldLogMessageExtensions.add(msg)` 寫入；Publicized 組件要用屬性 `msg.unit=`／`msg.location=`（不能呼叫 `set_unit` 會 CS0571） | Cecil IL＋建置 | 2026-12-24 |
| 出生 Hook 可用：`BabyMaker.makeBaby` Postfix 在正式 P1b 收到新生兒（首跑世界中 `actorId=36 Eeeeww` 抽到 `xxm_root_dual_water`）；但不同動物路徑可能不走 makeBaby，已加出生檢查計數 log 待複驗 | P1b 實測 | 2026-12-24 |
| 雷擊 API：`MapBox.spawnLightningSmall(WorldTile, float, Actor)` 為 **static**；地格可用 `top_type`／`main_type`／`health`／`burned_stages`／`stopFire()`／`removeBurn()`／`setType` 快照還原 | Cecil 反射＋P3 實機 | 2026-12-25 |
| 法器裝備：`EquipmentAsset` 不是 ScriptableObject，可 `new EquipmentAsset()`＋反射複製原版同型模板欄位後 `AssetManager.items.add`；`MapBox.instance.items.newItem(asset)` → `actor.equipment.setItem(item, actor)` | P3 實機（3 件發放成功） | 2026-12-25 |
| 100 年自然模擬 43 次天劫、非目標死亡 0、植被還原 100%；`xxm_sidetable` Schema v2 存檔實查含 5 新欄位 | P3 封存日誌 | 2026-12-25 |
| P4 文化特質可動態註冊：`new CultureTrait()` 填欄位後 `AssetManager.culture_traits.add` 成功；`culture.addTrait("xxm_culture_cultivation", false)` 回 true、`hasTrait` true；autosave `map.wbax` 位元組含特質 id，遊戲選單重載後第 103 年快照 `文化特質=True` | P4 前置 spike＋P4 100 年重載驗收 | 2026-12-25 |
| P4 王國／文化／戰爭：`world.kingdoms.list`、`world.cultures.list`、`kingdom.king/getCulture/countCities/getPopulationPeople/getUnits/getWars(false)` 可用；Actor **無原生頭銜 API**；師徒無原生 API；UI 走自建 Canvas | Cecil 反射＋P4 實機 spike | 2026-12-25 |
| P4 門檻校準（4 名初始人類 100 年）：1 王國，第 68 年首次達 50/10/12%（pop=50、練氣 19、38.0%、金丹 2），第 68–101 年連續達標；終點 pop=93、練氣 20（21.5%）、金丹 8 | P4 封存日誌 `2026-12-25_P4前置_APIspike_100年門檻校準_Player.log` | 2026-12-25 |
| P4 實作：`Actor.getHit(Single pDamage, …, AttackType pAttackType, BaseSimObject pAttacker, …)` 回傳 **void**、第一參數可作 Harmony Prefix ref 參數改寫（陣宗減傷 15%）；`world.wars.newWar(Kingdom, Kingdom, WarTypeLibrary.normal)` 可建立原版戰爭；`kingdom.getUnits()` 回 `IEnumerable<Actor>`；`kingdom.getWars(false)` 戰爭結束用 `hasEnded()` 判定 | Cecil＋P4 100 年實機 | 2026-12-25 |
| P4 持久化：`MapStats.custom_data["xxm_sects"]` 扁平純數字格式可跨存讀還原（重載後 `宗門記錄=1`、掌門 Bevalo(id=208)／成立年 22／文化特質=True）；`CultivatorData.guaranteedBreakthrough` 已入側表 | P4 100 年重載日誌 | 2026-12-25 |
| P4 100 年 ×5 驗收：宗門成立 2／第 16 年殺掌門 300 日接位／第 23 年原版 War 敵對 1、第 24 年滅門 1；`leaderSinceDay` 量接位日、現任掌門境界不降即留任避免 tie-break 每月互換 | P4 封存日誌 `2026-12-25_P4_100年驗收與重載_Player.log` | 2026-12-25 |
| P5 平衡：逐階突破倍率後 100 年達標（練氣 48＞築基 31＞金丹 14＞元嬰 1、化神以上 0、有靈根 30.7%）；同世界人工存檔槽 #3 三輪存→讀 還原=筆數、宗門 v2 全域累計跨重載一致 | P5 封存日誌 2026-12-25_P5_100年_平衡後_達標_Player.log、2026-12-25_P5_三輪存讀_達標_Player.log | 2026-12-25 |
| P5 500 年（x20）達標：存活 635、有靈根 179（28.2%）、天+真 6（0.94%，抽樣全程 0.19–1.46%）、品階 雜151＞異22＞真6＞天0、境界 88/58/23/4/2、P4 回歸全 PASS、0 例外；5000 人 ×5 同世界 A/B 最終輪 avg −22.1%／p99 −0.6% PASS（修 SectSystem 容器重用＋更新間隔 30→180 日；基準受負載影響如實記錄） | 2026-12-25_P5_500年_達標_Player.log、2026-12-25_P5_5000人x5_同世界AB_達標_Player.log；zip 348,927 bytes SHA256 0cc5d7a1… | 2026-12-26 |
| P5 上架：GitHub Release v1.0.0 已發佈（asset 348,927 bytes，下載 SHA256 與 SHA256SUMS 一致）；Steam 工作坊 item `3863144532` 由 NML 遊戲內上傳，預設隱藏→Steam 內建瀏覽器改公開；Steam API `result=1`、`visibility=0`、`file_size=949354`；匿名 HTTP 200 | https://github.com/chengxiwu52-sys/XiuXianMod/releases/tag/v1.0.0 、https://steamcommunity.com/sharedfiles/filedetails/?id=3863144532 | 2026-12-26 |

| 美術 v1.1.0：44 張自製 28×28 圖示＋3 張 9-slice UI（PPU=100）由 `ArtAssets`／NML 載入，缺檔退回原版圖示；啟動自檢 47/47，A5 抽圖演練僅 1 筆提示並退回 `ui/icons/iconSteam`，模組例外 0 | `06_發佈/美術素材/自檢報告_M5.txt`、`04_技術筆記/美術專項實作筆記.md`、M5 實機日誌 | 2026-12-29 |

## 待驗證清單（對應 P1a 之後）

- [x] ~~出生事件能不能決定新生兒靈根~~ → ✅ 能：Postfix `BabyMaker.makeBaby`（NML 1.2.1 無 listener API → 直接走 Harmony）
- [x] ~~能不能阻止高境界生育~~ → ✅ 能：Prefix `Actor.canBreed()`（待確認：懷孕路徑是否繞過 canBreed → 在 `makeBaby` Prefix 再檢查）
- [x] ~~能不能延後死亡年齡（壽元）~~ → ✅ 能：Prefix `Actor.checkNaturalDeath()` 或改寫 `stats["lifespan"]`
- [x] ~~存檔有沒有可用的識別欄位~~ → ✅ 有：`MapStats.custom_data` 字串（`xxm_world_uid`），autosave `map.meta` 確認有序列化
- [x] ~~「每遊戲日模組耗時」怎麼量最穩（Stopwatch 基準）~~ → ✅ `CultivationSystem` 用 Stopwatch 包住每次 `MapStats.updateWorldTime` Postfix，跨日結算成每日耗時樣本，滾動 360 筆取中位數；每年 log 一次並可查 `CultivationSystem.DebugSummary`（1× 實測 0.3–0.55 ms／日，13～50 單位）
- [x] ~~世界年表事件怎麼寫入~~ → ✅ `WorldLogAsset` + `WorldLogMessage(_asset, special1, special2, "")` + `WorldLogMessageExtensions.add(msg)`；`text_replacer` 替換 `$name$`／`$realm$`；`ChronicleSystem.Register` 開機註冊成功（實際突破事件待驗）
- [ ] 切換遊戲語言到繁中／英文，確認 `Locales/ch.json`、`en.json` 的 tooltip 正常顯示（P0 只驗了簡中 `cz.json`）
- [ ] 手動存檔 → 重開 → 載入該存檔後 `xxm_world_uid` 讀回同值（round-trip；併 1a-1 一起驗）
- [ ] 出生 Postfix 實際涵蓋比例（不同動物繁殖是否都走 `BabyMaker.makeBaby`；P1b 第二次啟動加了「出生檢查數」統計 log）

## 筆記列表

- `NML_骨架與神力按鈕.md` — P0 實測：NML 載入流程、mod.json／Locales、GodPower＋自訂分頁按鈕程式片段、踩坑、建置／同步指令（2026-12-23）
- `spike_P1a_攔截點與存檔識別.md` — P1a 四項 spike：Harmony 套用、`makeBaby`／`canBreed`／`checkNaturalDeath` 攔截點、`MapStats.custom_data` 存檔識別、暫時程式碼清理清單、操作面踩坑（2026-12-23）
- `P1a_資料層實作筆記.md` — P1a 正式碼：Trait／Status 註冊、側表與 SaveSystem 防禦、4 顆神力與找單位半徑、自建 Canvas 修士面板、NML 分頁單一分組、`startTheGame` 鉤子未觸發等實測坑（2026-12-24）
- `P1b_行為層實作筆記.md` — P1b 行為層：每日修煉公式與時間換算、突破判定、靈根生命週期（初始／出生／讀檔補救）、世界年表 API、Stopwatch 效能基線與實機量測（2026-12-24）
- `P2_靈氣世界實作筆記.md` — P2 靈氣世界：每格靈氣、靈脈／福地／靈草／靈石礦、潮汐、快取與存檔格式（2026-12-24～25）
- `P3_天劫與丹藥實作筆記.md` — P3 天劫與丹藥：三次天劫與防誤傷快照還原、走火入魔、簡化丹藥、法器試點 3 件、SaveSchema v2、驗收數據與踩坑（2026-12-25）
- `P4_API_spike.md` — P4 前置：go/no-go 裁決、CultureTrait 動態註冊與王國／領袖／戰爭／頭銜 API spike、100 年 50/10/12% 門檻校準（2026-12-25）
- `P4_宗門實作筆記.md` — P4 宗門：SectSystem／SectPanel／神力／四流派／師徒／年表、100 年 ×5 驗收數據（4-1～4-3 PASS）、重載補驗與踩坑（2026-12-25）
- `P5_打磨發佈實作筆記.md` — P5 打磨發佈：P4 遺留修復（B-43/45/47/51/52/53/54/55）、逐階突破倍率與靈根軟上限、100 年／500 年平衡、三輪存讀、5000 人 A/B、發佈素材、GitHub Release 與 Steam 工作坊上架驗證（2026-12-26）
- `美術專項實作筆記.md` — 美術專項 M0–M5：NML sprite 鍵與 sprites.json、樣張、M2 分頁／神力 13 張、M3 靈根／境界／狀態／文化／年表 28 張、M4 法器 3 張＋面板 9-slice 3 張、M5 全量自檢／fallback／發佈（2026-12-26～29）
