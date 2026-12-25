namespace XiuXianMod.Data
{
    /// <summary>
    /// 本地化 key 與存檔 key 的集中地。
    /// 規則：字串 key 只寫在這裡，其他地方一律引用常數，不要在程式各處硬寫字串。
    /// 命名前綴：模組自訂資源一律用 xxm_（避免與停用中的 XIAN_TU 模組撞名，見 BACKLOG B-22）。
    /// </summary>
    public static class Keys
    {
        // ------------------------------------------------------------------
        // 分頁
        // ------------------------------------------------------------------
        public const string TabTitleXiuXian = "tab_xiuxian";
        public const string TabDescXiuXian = "hotkey_tip_tab_other"; // P0 先借原版 key

        // ------------------------------------------------------------------
        // 神力（GodPower.id 與名稱 key 共用；說明 key 為 <id>_description）
        // ------------------------------------------------------------------
        public const string PowerTest = "xiuxian_test_power";          // P0 測試神力
        public const string PowerInspect = "xxm_power_inspect";        // P1a 查看修士
        public const string PowerGrantRoot = "xxm_power_grant_root";   // P1a 賜予靈根
        public const string PowerDevAdvance = "xxm_power_dev_advance"; // P1a 測試用：推進修煉（B-28 待清理）
        public const string PowerFastForward = "xxm_power_fast_forward"; // P1b 開發快進：切換修煉倍率 ×10
        public const string PowerQiInfuse = "xxm_power_qi_infuse";     // P2 靈脈灌注（目標區塊注入靈氣）
        public const string PowerQiTide = "xxm_law_qi_tide";           // P2 靈氣潮汐世界法則開關（借按鈕入口，非法力干預）
        public const string PowerTribulation = "xxm_power_tribulation"; // P3 降下天劫
        public const string PowerGrantPill = "xxm_power_grant_pill"; // P3 賜丹
        public const string PowerGrantArtifact = "xxm_power_grant_artifact"; // P3 賜法器
        public const string PowerGrantDestiny = "xxm_power_grant_destiny"; // P4 仙緣（必定突破一次）
        public const string PowerViewSect = "xxm_power_view_sect";         // P4 宗門面板入口（UI 輔助按鈕）

        // ------------------------------------------------------------------
        // 設定檔 default_config.json 的節點路徑
        // ------------------------------------------------------------------
        public const string ConfigSectionDefault = "Default";
        public const string ConfigTestMessage = "TestMessage";

        // ------------------------------------------------------------------
        // 存檔 key（寫進 MapStats.custom_data 的 SaveCustomData 容器，跟著遊戲存檔走）
        // ------------------------------------------------------------------
        public const string SaveWorldUid = "xxm_world_uid";   // 存檔識別鍵（模組自寫 UUID）
        public const string SaveSideTable = "xxm_sidetable";  // 修士側表的 JSON（含版本號）
        public const string SaveRootInitialized = "xxm_root_initialized"; // P1b：初始人口靈根已分配旗標（"1"）
        public const string SaveQiMap = "xxm_qimap";          // P2：每格靈氣＋基底＋標記（GZip+Base64）
        public const string SaveQiTide = "xxm_qi_tide";       // P2：靈氣潮汐世界法則（"1" 開／"0" 關；缺省開）
        public const string SaveSects = "xxm_sects";          // P4：宗門記錄（王國 id／成立年／掌門／懸缺／流派／戰績）

        // ------------------------------------------------------------------
        // P1b：世界年表（突破事件）
        // ------------------------------------------------------------------
        public const string LogBreakthrough = "xxm_log_breakthrough"; // WorldLogAsset.id 也是 locale key
        public const string LogTribulationSuccess = "xxm_log_tribulation_success";
        public const string LogTribulationFailure = "xxm_log_tribulation_failure";
        public const string LogTribulationDeath = "xxm_log_tribulation_death";
        public const string LogAscension = "xxm_log_ascension";
        public const string LogQiDeviation = "xxm_log_qi_deviation";
        public const string LogSectFounded = "xxm_log_sect_founded";
        public const string LogSectLeaderChange = "xxm_log_sect_leader_change";
        public const string LogSectDecline = "xxm_log_sect_decline";
        public const string LogSectDestroyed = "xxm_log_sect_destroyed";
        public const string LogSectWar = "xxm_log_sect_war";
        public const string LogSectRevive = "xxm_log_sect_revive";

        // ------------------------------------------------------------------
        // P4：宗門（文化特質／頭銜／流派／面板）
        // ------------------------------------------------------------------
        public const string CultureCultivation = "xxm_culture_cultivation";
        public const string CultureCultivationLocale = "culture_trait_" + CultureCultivation;
        public const string CultureCultivationInfoLocale = "culture_trait_" + CultureCultivation + "_info";

        public const string WindowSect = "xxm_sect_window";
        public const string WindowSectTitle = "xxm_sect_window_title";

        public const string SectPanelKingdom = "xxm_sect_panel_kingdom";
        public const string SectPanelLeader = "xxm_sect_panel_leader";
        public const string SectPanelPath = "xxm_sect_panel_path";
        public const string SectPanelElders = "xxm_sect_panel_elders";
        public const string SectPanelInner = "xxm_sect_panel_inner";
        public const string SectPanelOuter = "xxm_sect_panel_outer";
        public const string SectPanelFounded = "xxm_sect_panel_founded";
        public const string SectPanelStatus = "xxm_sect_panel_status";
        public const string SectPanelActive = "xxm_sect_panel_active";
        public const string SectPanelDeclining = "xxm_sect_panel_declining";
        public const string SectPanelVeins = "xxm_sect_panel_veins";
        public const string SectPanelWars = "xxm_sect_panel_wars";
        public const string SectPanelNone = "xxm_sect_panel_none";
        public const string SectPanelNoSect = "xxm_sect_panel_no_sect";
        public const string SectPanelSummary = "xxm_sect_panel_summary";
        public const string SectPanelTooMany = "xxm_sect_panel_too_many";
        public const string SectPanelAboveQi = "xxm_sect_panel_above_qi";
        public const string SectPanelAboveJin = "xxm_sect_panel_above_jin";
        public const string SectPanelYearUnit = "xxm_sect_panel_year_unit";
        public const string SectPanelVacantPrefix = "xxm_sect_panel_vacant";
        public const string SectSummaryCulture = "xxm_sect_summary_culture";
        public const string SectSummaryRegistered = "xxm_sect_summary_registered";
        public const string SectSummaryUnregistered = "xxm_sect_summary_unregistered";
        public const string SectSummarySects = "xxm_sect_summary_sects";
        public const string SectSummaryFounded = "xxm_sect_summary_founded";
        public const string SectSummaryLeaderChanges = "xxm_sect_summary_leader_changes";
        public const string SectSummaryDeclined = "xxm_sect_summary_declined";
        public const string SectSummaryDestroyed = "xxm_sect_summary_destroyed";
        public const string SectSummaryHostility = "xxm_sect_summary_hostility";
        public const string SectSummaryMasterPairs = "xxm_sect_summary_master_pairs";

        public const string SectTitleLeader = "xxm_sect_title_leader";
        public const string SectTitleElder = "xxm_sect_title_elder";
        public const string SectTitleInner = "xxm_sect_title_inner";
        public const string SectTitleOuter = "xxm_sect_title_outer";
        public const string SectTitleNone = "xxm_sect_title_none";

        public const string SectPathSword = "xxm_sect_path_sword";
        public const string SectPathAlchemy = "xxm_sect_path_alchemy";
        public const string SectPathFormation = "xxm_sect_path_formation";
        public const string SectPathDemon = "xxm_sect_path_demon";
        public const string SectPathNone = "xxm_sect_path_none";

        public const string PanelSect = "xxm_panel_sect";
        public const string PanelSectPath = "xxm_panel_sect_path";
        public const string PanelSectMaster = "xxm_panel_sect_master";
        public const string PanelDestiny = "xxm_panel_destiny";
        public const string PanelDestinyReady = "xxm_panel_destiny_ready";
        public const string PanelDestinyNone = "xxm_panel_destiny_none";

        // ------------------------------------------------------------------
        // Trait 分組
        // ------------------------------------------------------------------
        public const string TraitGroupId = "xxm_xiuxian";
        public const string TraitGroupLocale = "trait_group_xxm_xiuxian";

        // ------------------------------------------------------------------
        // 靈根 trait id（5 系 × 品階；id 同時是 RootTable 的 key）
        // 天靈根 / 真靈根 / 異靈根 各 5 系（異靈根以主系命名，副系記在側表 elementMask），雜靈根 1 個
        // ------------------------------------------------------------------
        public const string RootHeavenMetal = "xxm_root_heaven_metal";
        public const string RootHeavenWood = "xxm_root_heaven_wood";
        public const string RootHeavenWater = "xxm_root_heaven_water";
        public const string RootHeavenFire = "xxm_root_heaven_fire";
        public const string RootHeavenEarth = "xxm_root_heaven_earth";

        public const string RootTrueMetal = "xxm_root_true_metal";
        public const string RootTrueWood = "xxm_root_true_wood";
        public const string RootTrueWater = "xxm_root_true_water";
        public const string RootTrueFire = "xxm_root_true_fire";
        public const string RootTrueEarth = "xxm_root_true_earth";

        public const string RootDualMetal = "xxm_root_dual_metal";
        public const string RootDualWood = "xxm_root_dual_wood";
        public const string RootDualWater = "xxm_root_dual_water";
        public const string RootDualFire = "xxm_root_dual_fire";
        public const string RootDualEarth = "xxm_root_dual_earth";

        public const string RootMixed = "xxm_root_mixed";

        // ------------------------------------------------------------------
        // 境界 trait id（凡人沒有 trait；練氣～大乘 8 個；渡劫用 status 表示）
        // ------------------------------------------------------------------
        public const string RealmMortal = "xxm_realm_mortal"; // 只作為側表 realmId 的預設值，不對應 trait
        public const string RealmImmortal = "xxm_realm_immortal"; // P3：飛升成功後的年表文案（仙界）
        public const string RealmQi = "xxm_realm_qi";
        public const string RealmFoundation = "xxm_realm_foundation";
        public const string RealmGoldenCore = "xxm_realm_golden_core";
        public const string RealmNascentSoul = "xxm_realm_nascent_soul";
        public const string RealmSpirit = "xxm_realm_spirit";
        public const string RealmVoid = "xxm_realm_void";
        public const string RealmBody = "xxm_realm_body";
        public const string RealmDacheng = "xxm_realm_dacheng";

        // ------------------------------------------------------------------
        // 渡劫 status effect（不另建 trait）
        // ------------------------------------------------------------------
        public const string StatusTribulation = "xxm_status_tribulation";
        public const string StatusTribulationLocale = "status_xxm_tribulation";
        public const string StatusTribulationDescLocale = "status_xxm_tribulation_desc";

        // P3：走火入魔 status effect
        public const string StatusQiDeviation = "xxm_status_qi_deviation";
        public const string StatusQiDeviationLocale = "status_xxm_qi_deviation";
        public const string StatusQiDeviationDescLocale = "status_xxm_qi_deviation_desc";

        // ------------------------------------------------------------------
        // P3：法器（原版 EquipmentAsset 路線；locale key 與 id 共用）
        // ------------------------------------------------------------------
        public const string ArtifactFlyingSword = "xxm_artifact_flying_sword";
        public const string ArtifactFlyingSwordDesc = "xxm_artifact_flying_sword_desc";
        public const string ArtifactJadeCharm = "xxm_artifact_jade_charm";
        public const string ArtifactJadeCharmDesc = "xxm_artifact_jade_charm_desc";
        public const string ArtifactStorageBag = "xxm_artifact_storage_bag";
        public const string ArtifactStorageBagDesc = "xxm_artifact_storage_bag_desc";

        // ------------------------------------------------------------------
        // 修士面板（ScrollWindow id 與標題 key）
        // ------------------------------------------------------------------
        public const string WindowCultivator = "xxm_cultivator_window";
        public const string WindowCultivatorTitle = "xxm_cultivator_window_title";

        // 修士面板文案 key
        public const string PanelName = "xxm_panel_name";
        public const string PanelRoot = "xxm_panel_root";
        public const string PanelRealm = "xxm_panel_realm";
        public const string PanelCultivation = "xxm_panel_cultivation";
        public const string PanelSpeed = "xxm_panel_speed";
        public const string PanelCrowd = "xxm_panel_crowd";
        public const string PanelQi = "xxm_panel_qi";
        public const string PanelLifespan = "xxm_panel_lifespan";
        public const string PanelWorld = "xxm_panel_world";
        public const string PanelSideTable = "xxm_panel_sidetable";
        public const string PanelRootNone = "xxm_panel_root_none";
        public const string PanelCultivationMax = "xxm_panel_cultivation_max";
        public const string PanelQiDevValue = "xxm_panel_qi_value";
        public const string PanelQiTide = "xxm_panel_qi_tide";
        public const string PanelQiTideOn = "xxm_panel_qi_tide_on";
        public const string PanelQiTideOff = "xxm_panel_qi_tide_off";
        public const string PanelQiVein = "xxm_panel_qi_vein";
        public const string PanelQiGrass = "xxm_panel_qi_grass";
        public const string PanelQiBlessed = "xxm_panel_qi_blessed";
        public const string PanelQiOre = "xxm_panel_qi_ore";
        public const string PanelQiNone = "xxm_panel_qi_none";
        public const string PanelNoData = "xxm_panel_no_data";
        public const string PanelCloseHint = "xxm_panel_close_hint";

        // P3 面板文案
        public const string PanelPills = "xxm_panel_pills";
        public const string PanelArtifacts = "xxm_panel_artifacts";
        public const string PanelQiDeviation = "xxm_panel_qi_deviation";
        public const string PanelAscended = "xxm_panel_ascended";
        public const string PanelNone = "xxm_panel_none";
        public const string PanelQiDeviationActive = "xxm_panel_qi_deviation_active";
        public const string PanelQiDeviationNone = "xxm_panel_qi_deviation_none";
        public const string PanelAscendedYes = "xxm_panel_ascended_yes";
        public const string PanelAscendedNo = "xxm_panel_ascended_no";
        public const string PanelDayUnit = "xxm_panel_day_unit";

        // 五行名稱（靈根、面板用）
        public const string ElementMetal = "xxm_element_metal";
        public const string ElementWood = "xxm_element_wood";
        public const string ElementWater = "xxm_element_water";
        public const string ElementFire = "xxm_element_fire";
        public const string ElementEarth = "xxm_element_earth";

        // ------------------------------------------------------------------
        // 本地化 key 組法（照原版 ActorTrait 規則：typed_id="trait"）
        // ------------------------------------------------------------------
        /// <summary>trait 名稱 key：trait_&lt;id&gt;</summary>
        public static string TraitLocale(string pTraitId)
        {
            return "trait_" + pTraitId;
        }

        /// <summary>trait 說明 key：trait_&lt;id&gt;_info</summary>
        public static string TraitInfoLocale(string pTraitId)
        {
            return "trait_" + pTraitId + "_info";
        }
    }
}