using System;
using NeoModLoader.api;
using XiuXianMod.Content.Powers;
using XiuXianMod.Content.StatusEffects;
using XiuXianMod.Content.Traits;
using XiuXianMod.Data;
using XiuXianMod.Items;
using XiuXianMod.Patches;
using XiuXianMod.Systems;

namespace XiuXianMod.Core
{
    /// <summary>
    /// 模組入口類別。
    /// NML 會掃描 Mods/XiuXianMod/mod.json，執行期編譯此資料夾內所有 .cs，接著呼叫 OnModLoad()。
    /// 呼叫順序：OnModLoad -> Awake -> OnEnable -> Start -> Update ...
    /// 注意：v1.0 不支援熱重載，改完程式碼請重啟遊戲。
    /// </summary>
    public class ModClass : BasicMod<ModClass>
    {
        /// <summary>模組啟動時解析出的測試訊息（優先 default_config.json，讀不到才用後備值）。</summary>
        public static string TestMessage { get; private set; } = XiuXianConfig.FallbackTestMessage;

        protected override void OnModLoad()
        {
            try
            {
                LogInfo("== " + XiuXianConfig.ModName + " 載入開始 ==");
                LogInfo("宣告資訊：name=" + GetDeclaration().Name + " version=" + GetDeclaration().Version + " uid=" + GetDeclaration().UID);
                XiuXianConfig.RefreshDevModes();
                LogInfo("[Perf] 模式=" + (XiuXianConfig.DevPerfBaselineMode ? "基準（僅 frame time 取樣）" : "正常"));

                TestMessage = ResolveTestMessage();
                LogInfo("測試訊息（解析結果）：" + TestMessage);

                // ---- P1a 資料層 ----
                // 1) 內容：靈根／境界 trait、渡劫 status（先註冊，神力與之後的系統才抓得到）
                bool traitsOk = TraitRegistry.RegisterAll();
                bool statusOk = StatusRegistry.RegisterAll();

                // 2) 側表＋存檔系統（記憶體狀態，等世界就緒由 Harmony 回呼載入）
                SideTableSystem.Init();
                BreakthroughSystem.ResetCounters();
                FastForwardTool.Reset();
                QiMapSystem.Init();
                TribulationSystem.Init();
                AlchemySystem.Init();
                ArtifactSystem.Init();
                SectSystem.Init();
                P4Preflight.Init();

                // 3) Harmony 補丁（死亡清理、世界清空、世界就緒、時間推進、出生靈根）
                bool patchesOk = GamePatches.Apply();

                // 4) P1b：世界年表事件、修煉核心、靈根生命週期
                bool chronicleOk = ChronicleSystem.Register();
                CultivationSystem.Init();
                RootLifecycleSystem.Init();

                // ---- 神力與分頁（先註冊 GodPower，再建立按鈕；分頁由 PowerTab 統一建立）----
                bool testOk = TestPower.Register();
                bool inspectOk = InspectCultivatorPower.Register();
                bool grantOk = GrantRootPower.Register();
                bool devOk = DevAdvancePower.Register();
                bool fastForwardOk = FastForwardPower.Register();
                bool qiInfuseOk = QiInfusePower.Register();
                bool qiTideOk = QiTidePower.Register();
                bool tribulationOk = TribulationPower.Register();
                bool pillOk = GrantPillPower.Register();
                bool artifactOk = GrantArtifactPower.Register();
                bool artifactAssetsOk = ArtifactSystem.EnsureAssets();
                bool viewSectOk = ViewSectPower.Register();
                bool destinyOk = GrantDestinyPower.Register();
                bool cultureTraitOk = SectSystem.EnsureCultureTrait();

                if (testOk)
                {
                    LogInfo("P0 初始化完成：測試神力按鈕已註冊（id=" + Keys.PowerTest + "）");
                }
                else
                {
                    LogError("P0 初始化失敗：測試神力按鈕未註冊，請看上方錯誤訊息");
                }

                if (traitsOk && statusOk && inspectOk && grantOk && devOk)
                {
                    LogInfo("P1a 資料層初始化完成：traits=" + TraitRegistry.RegisteredCount +
                        "、渡劫 status=" + (StatusRegistry.TribulationAsset != null) +
                        "、神力（查看修士／賜予靈根／測試推進）已註冊");
                }
                else
                {
                    LogError("P1a 初始化有部分失敗：traits=" + traitsOk + " status=" + statusOk +
                        " inspect=" + inspectOk + " grantRoot=" + grantOk + " devAdvance=" + devOk + " patches=" + patchesOk);
                }

                if (patchesOk && chronicleOk && fastForwardOk)
                {
                    LogInfo("P1b 行為層初始化完成：時間推進＋出生靈根 patch、CultivationSystem、BreakthroughSystem、" +
                        "突破年表事件、開發快進神力（×" + XiuXianConfig.DevFastMultiplier.ToString("0.#") + "）已就緒");
                }
                else
                {
                    LogError("P1b 初始化有部分失敗：patches=" + patchesOk + " chronicle=" + chronicleOk +
                        " fastForward=" + fastForwardOk);
                }

                if (qiInfuseOk && qiTideOk)
                {
                    LogInfo("P2 靈氣世界初始化完成：靈氣地圖（每格靈氣／靈脈生成／恢復與消耗／靈草／洞天福地／潮汐法則）、" +
                        "靈脈灌注／靈氣潮汐按鈕已就緒（靈脈 " + XiuXianConfig.QiVeinMin + "–" + XiuXianConfig.QiVeinMax + " 條）");
                }
                else
                {
                    LogError("P2 初始化有部分失敗：qiInfuse=" + qiInfuseOk + " qiTide=" + qiTideOk);
                }

                if (tribulationOk && pillOk && artifactOk && artifactAssetsOk)
                {
                    LogInfo("P3 天劫與丹藥初始化完成：三次天劫（生存率 70%／60%／30%）、防誤傷半徑 " +
                        XiuXianConfig.TribulationRadius + " 格、走火入魔、" +
                        "簡化丹藥（賜丹＋靈草煉丹）、法器試點 3 件（飛劍／護身玉符／儲物袋）、" +
                        "天劫年表事件、降下天劫／賜丹／賜法器神力已就緒");
                }
                else
                {
                    LogError("P3 初始化有部分失敗：tribulation=" + tribulationOk + " pill=" + pillOk +
                        " artifact=" + artifactOk + " artifactAssets=" + artifactAssetsOk);
                }

                if (viewSectOk && destinyOk && cultureTraitOk)
                {
                    LogInfo("P4 宗門初始化完成：修仙文化特質=" + Keys.CultureCultivation + "（註冊=" + cultureTraitOk +
                        "）、王國＝宗門門檻 " + XiuXianConfig.SectMinPopulation + " 人／練氣以上 " +
                        XiuXianConfig.SectMinCultivators + " 人／佔比 " +
                        (XiuXianConfig.SectMinCultivatorRatio * 100.0).ToString("0") + "% 或金丹以上≥1、" +
                        "獨立掌門頭銜＋掌門接位／衰退判定、師徒、流派（劍／丹／陣／魔）、宗門面板與年表、" +
                        "查看宗門／仙緣神力已就緒");
                }
                else
                {
                    LogError("P4 初始化有部分失敗：viewSect=" + viewSectOk + " destiny=" + destinyOk +
                        " cultureTrait=" + cultureTraitOk);
                }

                // 美術專項 M5：啟動時自檢全部 44 圖示＋3 面板貼圖（NML 資源／檔案備援命中一次並快取，見美術專項實作筆記）。
                ArtAssets.LogAssetSelfCheck();
            }
            catch (Exception e)
            {
                // 所有模組初始化都包 try/catch，任何例外都要在 Player.log 留下完整堆疊。
                LogError("OnModLoad 發生例外：" + e);
            }
        }

        /// <summary>讀取 default_config.json 的 TestMessage；任何失敗都退回後備字串，不讓模組載入失敗。</summary>
        private string ResolveTestMessage()
        {
            try
            {
                var cfg = GetConfig();
                if (cfg == null)
                {
                    return XiuXianConfig.FallbackTestMessage;
                }

                string value = cfg[Keys.ConfigSectionDefault][Keys.ConfigTestMessage].GetValue() as string;
                return string.IsNullOrEmpty(value) ? XiuXianConfig.FallbackTestMessage : value;
            }
            catch (Exception e)
            {
                LogWarning("讀取 default_config.json 失敗，改用後備測試訊息：" + e.Message);
                return XiuXianConfig.FallbackTestMessage;
            }
        }
    }
}