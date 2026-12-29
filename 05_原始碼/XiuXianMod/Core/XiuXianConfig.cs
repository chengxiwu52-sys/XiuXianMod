using System.Collections.Generic;
using XiuXianMod.Data;

namespace XiuXianMod.Core
{
    /// <summary>
    /// 全模組共用的常數與設定入口（類別名刻意不叫 Config，避免與原版全域 Config 撞名）。
    /// 規則：數值、ID、路徑一律集中在這裡（或 Data/ 的對應表），不要散落在各 System；
    /// 本地化／存檔字串 key 一律放 XiuXianMod.Data.Keys。
    /// </summary>
    public static class XiuXianConfig
    {
        /// <summary>模組代號（與資料夾、組件同名；暫用 XiuXianMod）。</summary>
        public const string ModName = "XiuXianMod";

        // ------------------------------------------------------------------
        // P0：測試神力
        // ------------------------------------------------------------------

        /// <summary>自訂分頁 ID（NML 會自動在前面加 Tab_）。</summary>
        public const string TabId = "XiuXian";

        /// <summary>分頁圖示（美術專項 M2 定稿：自製 28×28 像素圖）。</summary>
        public const string TabIconPath = "Icons/xxm_tab_xiuxian";

        /// <summary>測試神力圖示（美術專項 M2 定稿：卷軸問號卷）。</summary>
        public const string PowerTestIconPath = "Icons/xxm_power_test";

        // 原版佔位圖示（只在自訂圖載入失敗時當備援；見 Core/ArtAssets.cs）。
        public const string FallbackTabIconPath = "ui/icons/iconSteam";
        public const string FallbackPowerIconPath = "ui/icons/iconAttack";
        public const string FallbackLogIconPath = "ui/Icons/actor_traits/iconImmortal";

        // 面板 9-slice 資源鍵（美術專項 M0；不帶 GameResources/ 或 .png）。
        public const string PanelFrameKey = "UI/xxm_panel_frame";
        public const string PanelHeaderKey = "UI/xxm_panel_header";
        public const string PanelDividerKey = "UI/xxm_panel_divider";

        // ------------------------------------------------------------------
        // 美術專項 M3：靈根 16 張＋境界 8 張 trait 圖示（全部自製 28×28 像素圖）
        // 圖示鍵＝Data/Keys 的 trait id（路徑固定 Icons/<traitId>），由下方 TraitIconPaths 集中對照。
        // ------------------------------------------------------------------

        /// <summary>天靈根 5 系。</summary>
        public const string RootHeavenMetalIconPath = "Icons/xxm_root_heaven_metal";
        public const string RootHeavenWoodIconPath = "Icons/xxm_root_heaven_wood";
        public const string RootHeavenWaterIconPath = "Icons/xxm_root_heaven_water";
        public const string RootHeavenFireIconPath = "Icons/xxm_root_heaven_fire";
        public const string RootHeavenEarthIconPath = "Icons/xxm_root_heaven_earth";

        /// <summary>真靈根 5 系。</summary>
        public const string RootTrueMetalIconPath = "Icons/xxm_root_true_metal";
        public const string RootTrueWoodIconPath = "Icons/xxm_root_true_wood";
        public const string RootTrueWaterIconPath = "Icons/xxm_root_true_water";
        public const string RootTrueFireIconPath = "Icons/xxm_root_true_fire";
        public const string RootTrueEarthIconPath = "Icons/xxm_root_true_earth";

        /// <summary>異靈根 5 系。</summary>
        public const string RootDualMetalIconPath = "Icons/xxm_root_dual_metal";
        public const string RootDualWoodIconPath = "Icons/xxm_root_dual_wood";
        public const string RootDualWaterIconPath = "Icons/xxm_root_dual_water";
        public const string RootDualFireIconPath = "Icons/xxm_root_dual_fire";
        public const string RootDualEarthIconPath = "Icons/xxm_root_dual_earth";

        /// <summary>雜靈根。</summary>
        public const string RootMixedIconPath = "Icons/xxm_root_mixed";

        /// <summary>境界 8 階（練氣～大乘）。</summary>
        public const string RealmQiIconPath = "Icons/xxm_realm_qi";
        public const string RealmFoundationIconPath = "Icons/xxm_realm_foundation";
        public const string RealmGoldenCoreIconPath = "Icons/xxm_realm_golden_core";
        public const string RealmNascentSoulIconPath = "Icons/xxm_realm_nascent_soul";
        public const string RealmSpiritIconPath = "Icons/xxm_realm_spirit";
        public const string RealmVoidIconPath = "Icons/xxm_realm_void";
        public const string RealmBodyIconPath = "Icons/xxm_realm_body";
        public const string RealmDachengIconPath = "Icons/xxm_realm_dacheng";

        /// <summary>trait id → 自訂圖示資源鍵（24 個靈根／境界 trait；TraitRegistry 只查這張表，不散寫字面量）。</summary>
        private static readonly Dictionary<string, string> TraitIconPaths = new Dictionary<string, string>
        {
            { Keys.RootHeavenMetal, RootHeavenMetalIconPath },
            { Keys.RootHeavenWood, RootHeavenWoodIconPath },
            { Keys.RootHeavenWater, RootHeavenWaterIconPath },
            { Keys.RootHeavenFire, RootHeavenFireIconPath },
            { Keys.RootHeavenEarth, RootHeavenEarthIconPath },
            { Keys.RootTrueMetal, RootTrueMetalIconPath },
            { Keys.RootTrueWood, RootTrueWoodIconPath },
            { Keys.RootTrueWater, RootTrueWaterIconPath },
            { Keys.RootTrueFire, RootTrueFireIconPath },
            { Keys.RootTrueEarth, RootTrueEarthIconPath },
            { Keys.RootDualMetal, RootDualMetalIconPath },
            { Keys.RootDualWood, RootDualWoodIconPath },
            { Keys.RootDualWater, RootDualWaterIconPath },
            { Keys.RootDualFire, RootDualFireIconPath },
            { Keys.RootDualEarth, RootDualEarthIconPath },
            { Keys.RootMixed, RootMixedIconPath },
            { Keys.RealmQi, RealmQiIconPath },
            { Keys.RealmFoundation, RealmFoundationIconPath },
            { Keys.RealmGoldenCore, RealmGoldenCoreIconPath },
            { Keys.RealmNascentSoul, RealmNascentSoulIconPath },
            { Keys.RealmSpirit, RealmSpiritIconPath },
            { Keys.RealmVoid, RealmVoidIconPath },
            { Keys.RealmBody, RealmBodyIconPath },
            { Keys.RealmDacheng, RealmDachengIconPath },
        };

        /// <summary>取 trait 對應的自訂圖示鍵；非靈根／境界 trait 回傳 null（由呼叫端用原版備援）。</summary>
        public static string TraitIconPathFor(string pTraitId)
        {
            string path;
            return !string.IsNullOrEmpty(pTraitId) && TraitIconPaths.TryGetValue(pTraitId, out path)
                ? path
                : null;
        }

        /// <summary>default_config.json 讀不到時使用的後備測試訊息（與 default_config.json 的預設值刻意不同，方便從 log 分辨是否讀到設定檔）。</summary>
        public const string FallbackTestMessage = "你好，修仙界！（P0 測試訊息・後備值）";

        // ------------------------------------------------------------------
        // P1a：神力圖示（美術專項 M2 定稿：自製 28×28 像素圖）
        // ------------------------------------------------------------------

        public const string PowerInspectIconPath = "Icons/xxm_power_inspect";
        public const string PowerGrantRootIconPath = "Icons/xxm_power_grant_root";
        public const string PowerDevAdvanceIconPath = "Icons/xxm_power_dev_advance";

        // ------------------------------------------------------------------
        // P1a：數值
        // ------------------------------------------------------------------

        /// <summary>渡劫 status 的預設持續秒數（P1a 先用 30 秒讓它在遊戲裡看得到；P3 天劫流程再改）。</summary>
        public const float StatusTribulationDuration = 30f;

        /// <summary>P1a 測試神力「推進修煉」每次加的修為（P1b 由 CultivationSystem 取代）。</summary>
        public const double DevAdvanceCultivationStep = 100.0;

        /// <summary>P1b：靈氣常數（打坐期間腳下靈氣暫用此值；靈氣圖層屬後續階段）。</summary>
        public const float QiDevValue = 50f;

        // ------------------------------------------------------------------
        // P1b：修為累積與突破（定稿 §3.3／§5）
        // ------------------------------------------------------------------

        /// <summary>Qi=50、一般靈根（×1.0）下，每個遊戲年的基礎修為（約 1.25 年進入練氣）。</summary>
        public const double CultivationPerYearAtQi50 = 80.0;

        /// <summary>一個遊戲年的 world_time 長度（由 Date IL 反推：year≈60、month=5、day=1/6）。</summary>
        public const double WorldTimePerGameYear = 60.0;

        /// <summary>一個遊戲年的日數（12 月 × 30 日）。</summary>
        public const double DaysPerGameYear = 360.0;

        /// <summary>遊戲世界時間中一天的長度（1/6 world_time）。</summary>
        public const double WorldTimePerDay = WorldTimePerGameYear / DaysPerGameYear;

        /// <summary>打坐（空閒且未戰鬥）時的修煉效率倍率。</summary>
        public const double MeditationIdleMultiplier = 1.0;

        /// <summary>P1b 簡化：忙碌（有任務／戰鬥）時仍以完整倍率吐納（避免 AI 取樣都撞到工作狀態；正式打坐姿勢留後續）。</summary>
        public const double MeditationBusyMultiplier = 1.0;

        /// <summary>初始人口若全員都沒抽到靈根，保證至少 1 名（小世界保底；避免新世界 1–2 年完全沒有修士可觀察）。</summary>
        public const bool EnsureAtLeastOneInitialRoot = true;

        /// <summary>P1b 開發快進工具啟用時的修煉倍率（可用神力切換）。</summary>
        public const double DevFastMultiplier = 10.0;

        /// <summary>測試用：開機即開啟開發快進（正式版本必須為 false；1b-2 已於 2026-12-24 ×10 實測通過，已改回 false）。</summary>
        public static bool DevFastForwardAutoStart = false;

        /// <summary>效能基準模式：Mods/XiuXianMod/perf_mode.txt 內容為 baseline 時，停用修煉／靈氣／靈根等遊戲邏輯，只保留 frame time 取樣（2-3 對照用）。</summary>
        public static bool DevPerfBaselineMode = false;

        /// <summary>frame time 統計視窗（秒，模擬未暫停的實際秒數）。</summary>
        public const double PerfWindowSeconds = 300.0;

        /// <summary>讀取本次啟動是否為效能基準模式（由 ModClass.OnModLoad 呼叫）。</summary>
        public static void RefreshDevModes()
        {
            DevPerfBaselineMode = false;
            try
            {
                string gameRoot = System.IO.Path.GetDirectoryName(UnityEngine.Application.dataPath);
                string flagPath = System.IO.Path.Combine(gameRoot, "Mods", "XiuXianMod", "perf_mode.txt");
                if (System.IO.File.Exists(flagPath))
                {
                    string text = (System.IO.File.ReadAllText(flagPath) ?? "").Trim().ToLowerInvariant();
                    DevPerfBaselineMode = text == "baseline";
                }
            }
            catch
            {
                DevPerfBaselineMode = false;
            }
        }

        /// <summary>突破失敗時損失修為的比例範圍（定稿 §3.3：20～40%）。</summary>
        public const double BreakthroughLossMin = 0.20;
        public const double BreakthroughLossMax = 0.40;

        /// <summary>
        /// P5 平衡（B-55／5-3）各階突破基礎成功率倍率（套在 RealmTable 成功率上，天劫仍另行判定）。
        /// 原表機率過高：100 年實測 50 年時 練氣 7 &lt; 築基 16／金丹 15，且壽元 120/250/600/1500 讓高階只進不出，
        /// 無法形成 練氣 &gt; 築基 &gt; 金丹 &gt; 元嬰 的金字塔。改為低階大幅收緊：
        ///   練氣→築基  0.60 × 0.025 = 1.5%（每次嘗試）
        ///   築基→金丹  0.40 × 0.06  = 2.4%，再過天劫 70%
        ///   金丹→元嬰  0.30 × 0.27  = 8.1%，再過天劫 60%
        ///   元嬰→化神  0.20 × 0.50  = 10%
        /// 100 年目標：練氣最多，其後遞減、元嬰少量、化神以上 ≤ 人口 0.1%。
        /// </summary>
        public const double BreakthroughScaleQiToFoundation = 0.025;
        public const double BreakthroughScaleFoundationToGoldenCore = 0.06;
        public const double BreakthroughScaleGoldenCoreToNascentSoul = 0.27;
        public const double BreakthroughScaleNascentSoulToDeity = 0.50;

        /// <summary>
        /// P5 平衡（§3.3 防線③／5-3）：有靈根人口軟上限（對全部存活智慧生物）。出生抽靈根前檢查，
        /// 達門檻後新生兒不再獲得隨機靈根，待存活人口稀釋後恢復；確保 500 年後 ≤40%。
        /// </summary>
        public const double RootSoftCapRatio = 0.40;

        /// <summary>
        /// P5 平衡（5-3）：天＋真靈根存活人口軟上限 1.5%。出生／初始抽到天或真靈根前檢查
        /// (現有+1)/存活智慧是否超標，超標則重抽為異／雜（保留有靈根）；避免小樣本早期波動讓
        /// 天＋真比例短時間高於 1.5%，確保 500 年模擬全程 ≤1.5% 且不單調上升。
        /// </summary>
        public const double HeavenTrueSoftCapRatio = 0.015;

        /// <summary>單次補算日夜的遊戲日上限，避免讀檔／時間跳躍一次灌入天文數字修為。</summary>
        public const double MaxCatchupGameDays = 30.0;

        /// <summary>突破等年表事件共用圖示（美術專項 M3 定稿：仙階＋破境金星；原版備援見 FallbackLogIconPath）。</summary>
        public const string LogBreakthroughIconPath = "Icons/xxm_log_breakthrough";

        /// <summary>P1b 開發快進神力圖示（美術專項 M2 定稿）。</summary>
        public const string PowerFastForwardIconPath = "Icons/xxm_power_fast_forward";

        // ------------------------------------------------------------------
        // P2：靈氣世界（定稿 §3.2／§5 P2；數值全部集中在這裡）
        // ------------------------------------------------------------------

        /// <summary>靈脈生成條數下限／上限（定稿 §3.2：3–6 條）。</summary>
        public const int QiVeinMin = 3;
        public const int QiVeinMax = 6;

        /// <summary>靈氣潮汐開啟時，每格每遊戲日往基底恢復的點數（每 8 日輪到一次，單次乘 8）。</summary>
        public const float QiRecoveryPerGameDay = 0.30f;

        /// <summary>每 8 日輪到該格時，向四鄰平均擴散的比例（0–1）。</summary>
        public const float QiDiffusionRatePerVisit = 0.05f;

        /// <summary>靈草：該格靈氣永久 +X（定稿 §3.2 定案）。只加在有效靈氣上，不被修煉消耗扣掉。</summary>
        public const float QiGrassBonus = 12f;

        /// <summary>靈草生長：該格（未加靈草前）靈氣 ≥ 此值才有機會生長。</summary>
        public const float QiGrassSpawnMin = 75f;

        /// <summary>每 8 日輪到該格時的靈草生長機率。</summary>
        public const float QiGrassSpawnChancePerVisit = 0.0015f;

        /// <summary>靈草格數上限（佔陸地比例）。</summary>
        public const float QiGrassMaxRatio = 0.05f;

        /// <summary>洞天福地：有效靈氣 ≥ 門檻，且四鄰連通區域 ≥ 最小格數才標記。</summary>
        public const float QiBlessedThreshold = 95f;
        public const int QiBlessedMinTiles = 10;
        public const int QiBlessedSiteMin = 3;
        public const int QiBlessedSiteMax = 5; // 開局生成數上限，也是年度重掃後全圖福地站點總數上限（擇優保留）
        public const int QiBlessedSiteRadius = 2; // 曼哈頓半徑 2 的菱形福地（13 格），cap 固定 100

        /// <summary>洞天福地的打坐速度加成（目前最高倍率）。</summary>
        public const double QiBlessedMeditationMultiplier = 1.5;

        /// <summary>每名有靈根者每遊戲日從所在格汲取的基礎靈氣（再乘所在格有效靈氣/50、靈根速度倍率與打坐倍率；開發倍率不放大汲取）。</summary>
        public const float QiConsumptionPerDay = 0.05f;

        /// <summary>修士死亡回歸所在格的靈氣上限（修為 × 10%，最多此值）。</summary>
        public const float QiDeathReturnMax = 30f;

        /// <summary>靈脈灌注神力：預設半徑與注入靈氣量（定稿 §3.5：在目標區塊注入靈氣）。</summary>
        public const int QiInfuseRadius = 3;
        public const float QiInfuseAmount = 30f;

        /// <summary>靈氣地圖寫回 MapStats.custom_data 的間隔（遊戲日）。2026-12-24 實測同步存檔約 20–30 ms；30 日在 ×5 下約每秒一次，300 秒 p99 風險高，改 180 日（×5 約每 6 秒一次）。</summary>
        public const int QiSaveIntervalGameDays = 180;

        /// <summary>P2 神力圖示（美術專項 M2 定稿）。</summary>
        public const string PowerQiInfuseIconPath = "Icons/xxm_power_qi_infuse";
        public const string PowerQiTideIconPath = "Icons/xxm_power_qi_tide";

        // ------------------------------------------------------------------
        // P3：天劫與丹藥（定稿 §3.3／§3.5／§3.6；數值集中於此）
        // ------------------------------------------------------------------

        /// <summary>結丹劫（築基→金丹突破成功後）生存率。</summary>
        public const double TribulationSurvivalGoldenCore = 0.70;
        /// <summary>元嬰劫（金丹→元嬰突破成功後）生存率。</summary>
        public const double TribulationSurvivalNascentSoul = 0.60;
        /// <summary>飛升劫（大乘圓滿→渡劫）生存率；只判一次。</summary>
        public const double TribulationSurvivalAscension = 0.30;

        /// <summary>天劫影響半徑（防誤傷第一道防線：≤ 3 格）。</summary>
        public const int TribulationRadius = 3;

        /// <summary>天劫失敗重傷：扣除目前生命值的比例範圍（保留存活，不一定死亡）。</summary>
        public const double TribulationInjuryHealthMin = 0.65;
        public const double TribulationInjuryHealthMax = 0.80;

        /// <summary>天劫失敗損失修為比例（跌回本階；不降境界）。</summary>
        public const double TribulationFailureLossMin = 0.20;
        public const double TribulationFailureLossMax = 0.40;

        /// <summary>天劫失敗身隕機率（重傷後小機率死亡，對應年表「失敗身隕」）。</summary>
        public const double TribulationDeathChance = 0.12;

        /// <summary>天劫失敗走火入魔機率。</summary>
        public const double TribulationQiDeviationChance = 0.15;

        /// <summary>普通突破失敗走火入魔機率（定稿：小機率）。</summary>
        public const double BreakthroughQiDeviationChance = 0.08;

        /// <summary>走火入魔持續遊戲日。</summary>
        public const int QiDeviationDays = 90;
        /// <summary>走火入魔期間修煉速度倍率（減半）。</summary>
        public const double QiDeviationCultivationMultiplier = 0.5;
        /// <summary>走火入魔期間每日嘗試攻擊同陣營的機率與搜尋半徑。</summary>
        public const double QiDeviationAttackChancePerDay = 0.15;
        public const int QiDeviationAttackRadius = 8;
        /// <summary>走火入魔 status 的顯示持續秒數（實際效果由側表 qiDeviationDays 控制）。</summary>
        public const float StatusQiDeviationDuration = 90f; // 與 QiDeviationDays 一致，避免狀態圖示提前消失

        /// <summary>賜丹：直接增加的修為、下次突破成功率加成與加成上限。</summary>
        public const double PillCultivationGain = 200.0;
        public const double PillBreakthroughBonus = 0.15;
        public const double PillBreakthroughBonusMax = 0.45;

        /// <summary>簡化丹藥（AlchemySystem）：修士所在格周圍 N 格的靈草格計數＝煉丹產能（不消耗植株）。</summary>
        public const int AlchemyGrassSearchRadius = 2;
        public const double AlchemyChancePerGrassPerDay = 0.001;
        public const double AlchemyCultivationGain = 25.0;
        public const double AlchemyBreakthroughBonus = 0.05;

        /// <summary>法器：儲物袋修煉加成、護身玉符每日回血比例、飛劍自動攻擊距離／傷害比例／間隔日。</summary>
        public const double ArtifactStorageBagCultivationMultiplier = 1.25;
        public const float ArtifactJadeCharmHealPercent = 0.02f;
        public const int ArtifactSwordAttackRange = 8;
        public const float ArtifactSwordDamagePercent = 0.10f;
        public const int ArtifactSwordIntervalDays = 2;

        /// <summary>P3 神力圖示（美術專項 M2 定稿）。</summary>
        public const string PowerTribulationIconPath = "Icons/xxm_power_tribulation";
        public const string PowerGrantPillIconPath = "Icons/xxm_power_grant_pill";
        public const string PowerGrantArtifactIconPath = "Icons/xxm_power_grant_artifact";

        // 美術專項 M3 定稿：渡劫／走火入魔狀態圖示（ArtAssets 找不到時退回原版燃燒圖示）。
        public const string StatusTribulationIconPath = "Icons/xxm_status_tribulation";
        public const string StatusQiDeviationIconPath = "Icons/xxm_status_qi_deviation";
        // 美術專項 M4 定稿：法器 3 件圖示（ArtAssets 找不到時退回各法器模板的原版圖示）。
        public const string ArtifactFlyingSwordIconPath = "Icons/xxm_artifact_flying_sword";
        public const string ArtifactJadeCharmIconPath = "Icons/xxm_artifact_jade_charm";
        public const string ArtifactStorageBagIconPath = "Icons/xxm_artifact_storage_bag";

        // ------------------------------------------------------------------
        // P4：宗門（定稿 §3.4／§3.5／§3.7；數值集中在這裡）
        // ------------------------------------------------------------------

        /// <summary>宗門成立條件①（定稿）：人口門檻、練氣以上人數、佔比。</summary>
        public const int SectMinPopulation = 50;
        public const int SectMinCultivators = 10;
        public const double SectMinCultivatorRatio = 0.12;

        /// <summary>Config 預留的降門檻 fallback（計劃書 §3.4；預設關閉，維持定稿門檻）。</summary>
        public const bool SectUseFallbackThreshold = false;
        public const int SectFallbackMinCultivators = 6;
        public const double SectFallbackMinCultivatorRatio = 0.08;

        /// <summary>宗門成立條件②（定稿）：王國內有 ≥1 名金丹以上修士（境界 Index≥3）。</summary>
        public const int SectGoldenCoreIndex = 3;
        public const bool SectGoldenCoreTriggerEnabled = true;

        /// <summary>宗門成立後，掌門懸缺達此遊戲日數仍未有人接任 → 標記宗門衰退（≤1 遊戲年 360 日）。</summary>
        public const int SectLeaderVacancyDeclineDays = 180;

        /// <summary>
        /// 宗門狀態更新間隔（遊戲日）。P5 效能：5000 人時每 30 日（x5 下約 1 秒）掃全體存活單位，
        /// 造成 p99 超標（+26～34%）；改 180 日（約 6 秒）仍可在掌門死亡後 180 日內偵測、
        /// 加計 180 日懸缺衰退共 ≤360 日（1 年內），符合 P4 驗收②。
        /// </summary>
        public const int SectUpdateIntervalDays = 180;

        /// <summary>宗門流派（依掌門主靈根）：劍宗／丹宗／陣宗／魔宗。</summary>
        public const double SectSwordDamageMultiplier = 1.25;          // 劍宗：飛劍攻擊 +25%
        public const double SectAlchemyChanceMultiplier = 1.5;         // 丹宗：靈草煉丹機率 +50%
        public const double SectAlchemyGainMultiplier = 1.25;          // 丹宗：煉丹修為 +25%
        public const double SectFormationDamageReduction = 0.15;       // 陣宗：所受傷害 -15%
        public const double SectDemonCultivationMultiplier = 1.15;     // 魔宗：修煉 +15%
        public const double SectDemonQiDeviationBonus = 0.10;          // 魔宗：突破失敗走火入魔機率 +10 個百分點

        /// <summary>師徒：弟子修煉加成；每位師傅最多收徒數。</summary>
        public const double MasterDiscipleCultivationBonus = 1.10;
        public const int SectMaxApprenticesPerMaster = 3;

        /// <summary>正式修仙文化特質圖示（美術專項 M3 定稿：山門＋太極雲紋；找不到時退回原版文化圖示）。</summary>
        public const string CultureCultivationIconPath = "Icons/xxm_culture_xiuxian";
        public const string FallbackCultureIconPath = "ui/Icons/culture_traits/culture_trait_youth_reverence";
        public const string CultureCultivationGroupId = "happiness";

        /// <summary>P4 神力圖示（美術專項 M2 定稿）。</summary>
        public const string PowerGrantDestinyIconPath = "Icons/xxm_power_grant_destiny";
        public const string PowerViewSectIconPath = "Icons/xxm_power_view_sect";
    }
}