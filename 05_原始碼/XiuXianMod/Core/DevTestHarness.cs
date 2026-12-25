using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using XiuXianMod.Content.Traits;
using XiuXianMod.Content.UI;
using XiuXianMod.Data;
using XiuXianMod.Items;
using XiuXianMod.Systems;

namespace XiuXianMod.Core
{
    /// <summary>
    /// 僅供實機驗收用：讀取 Mods/XiuXianMod/dev_test.txt（不存在＝完全不啟用）。
    /// 只做「等同 UI 操作」的測試設定（世界速度、潮汐世界法則、人口壓力、死亡測試、面板探針），
    /// 不改任何玩法公式；正式版本不會建立此檔。
    /// 支援 key=value（每行一項）：
    ///   speed=x5
    ///   tide=off|on
    ///   stop_year=200
    ///   panel=all  panel_year=12
    ///   stress_pop=5000
    ///   death_test=1000
    /// </summary>
    public static class DevTestHarness
    {
        private static bool _loaded;
        private static bool _enabled;
        private static string _speed = "";
        private static string _tide = "";
        private static int _stopYear;
        private static string _panel = "";
        private static int _panelYear = 12;
        private static bool _panelMove;
        private static int _stressPop;
        private static int _perfWindows;
        private static int _perfToggleWindow;
        private static bool _perfBypassApplied;
        private static int _deathTest;
        private static int _tribTest;
        private static int _p3Probe;
        private static int _p4Spike;
        private static int _p4Test;
        private static int _p4WarYear;
        private static bool _p4TestSeeded;
        private static bool _p4TestReady;
        private static int _p4TestLastYear = -1;
        private static int _p4TestWaitFrames;
        private static bool _p4WarTriggered;
        private static bool _p4DeathTestStarted;
        private static bool _p4DeathTestDone;
        private static string _p4DeathTestResult = "";
        private static long _p4DeathTestKingdomId;
        private static long _p4DeathTestLeaderId;
        private static long _p4DeathTestStartDay;
        private static int _p4DeathTestStartYear;
        private static bool _p4DestinyTestStarted;
        private static long _p4DestinyActorId;
        private static bool _p4SummaryLogged;
        private static bool _p4PanelShown;
        private static int _p4TestExceptionCount;
        private static int _p4Phase;
        private static int _p4LastYear = -1;
        private static int _p4WaitFrames;
        private static bool _p4Seeded;
        private static int _tribPhase;
        private static int _tribMaxRadius;
        private static int _tribTotalNonTargetDeaths;
        private static double _tribMinRestore = 1.0;
        private static int _tribSuccess;
        private static int _tribInjury;
        private static int _tribDeath;
        private static int _p3Phase;

        private static bool _worldStarted;
        private static bool _speedApplied;
        private static bool _tideApplied;
        private static bool _stopped;
        private static int _frame;
        private static int _deathPhase;
        private static int _deathWait;
        private static int _initialSideCount;
        private static int _afterSpawnSideCount;
        private static int _deathSpawned;
        private static int _deathKilled;
        private static List<Actor> _deathActors;
        private static bool _panelSeedLogged;
        private static bool _panelDoneLogged;
        private static int _panelCooldown;
        private static readonly HashSet<string> _panelShown = new HashSet<string>();
        private static bool _stressReached;
        private static int _stressSpawned;
        private static int _stressLastLogFrame;

        public static void OnWorldTick()
        {
            try
            {
                if (!_loaded)
                {
                    _loaded = true;
                    LoadConfig();
                }
                if (!_enabled)
                {
                    return;
                }
                MapBox world = MapBox.instance;
                if (world == null || world.map_stats == null)
                {
                    return;
                }
                _frame++;
                if (!_worldStarted)
                {
                    _worldStarted = true;
                    ModClass.LogInfo("[DevHarness] 啟用：" + BuildSummary() + "（僅測試設定，不改玩法公式）");
                }
                if (!_speedApplied && !string.IsNullOrEmpty(_speed))
                {
                    _speedApplied = true;
                    try
                    {
                        global::Config.setWorldSpeed(_speed, false);
                        ModClass.LogInfo("[DevHarness] 已設定世界速度 speed=" + _speed + "（等同 UI 速度選項）");
                    }
                    catch (Exception e)
                    {
                        ModClass.LogWarning("[DevHarness] 設定世界速度失敗：" + e.Message);
                    }
                }
                if (!XiuXianConfig.DevPerfBaselineMode && !_tideApplied && !string.IsNullOrEmpty(_tide))
                {
                    if (QiMapSystem.Ready)
                    {
                        _tideApplied = true;
                        bool want = _tide == "on";
                        if (QiMapSystem.QiTideEnabled != want)
                        {
                            bool ok = QiMapSystem.SetQiTide(want, "dev-harness");
                            ModClass.LogInfo("[DevHarness] 已設定潮汐=" + (_tide) + " 結果=" + ok);
                        }
                        else
                        {
                            ModClass.LogInfo("[DevHarness] 潮汐已是 " + _tide);
                        }
                    }
                }
                // 同世界 A/B 基準視窗：停用所有測試動作（壓力生成／死亡／面板），避免在基準視窗引入額外 mod 成本。
                bool perfBypassActive = _perfBypassApplied && CultivationSystem.DebugBypassModLogic;
                if (!perfBypassActive && _deathTest > 0)
                {
                    TickDeathTest(world);
                }
                if (!perfBypassActive && _tribTest > 0)
                {
                    TickTribTest(world);
                }
                if (!perfBypassActive && _p3Probe > 0)
                {
                    TickP3Probe(world);
                }
                if (!perfBypassActive && _p4Spike > 0)
                {
                    TickP4Spike(world);
                }
                if (!perfBypassActive && _p4Test > 0)
                {
                    TickP4Test(world);
                }
                if (!perfBypassActive && _stressPop > 0)
                {
                    TickStress(world);
                }
                if (!perfBypassActive && !string.IsNullOrEmpty(_panel))
                {
                    TickPanelProbe(world);
                }
                if (_perfToggleWindow > 0 && !_perfBypassApplied && CultivationSystem.PerfWindowCount >= _perfToggleWindow)
                {
                    _perfBypassApplied = true;
                    CultivationSystem.DebugBypassModLogic = true;
                    ModClass.LogInfo("[DevHarness] 已收滿 " + _perfToggleWindow + " 個模組啟用視窗，切換為同世界基準（停用模組邏輯）供 A/B 比較");
                }
                if (_perfWindows > 0 && !_stopped && CultivationSystem.PerfWindowCount >= _perfWindows)
                {
                    _stopped = true;
                    try { global::Config.paused = true; }
                    catch (Exception e) { ModClass.LogWarning("[DevHarness] 效能視窗暫停失敗：" + e.Message); }
                    ModClass.LogInfo("[DevHarness] 已收滿 " + _perfWindows + " 個 300 秒效能視窗，已暫停遊戲；存活=" +
                        (world.units != null && world.units.units_only_alive != null ? world.units.units_only_alive.Count : -1) +
                        " world_time=" + world.getCurWorldTime().ToString("0.0"));
                }
                if (_stopYear > 0 && !_stopped && world.map_stats.year > _stopYear)
                {
                    _stopped = true;
                    try
                    {
                        global::Config.paused = true;
                    }
                    catch (Exception e)
                    {
                        ModClass.LogWarning("[DevHarness] 暫停失敗：" + e.Message);
                    }
                    ModClass.LogInfo("[DevHarness] 已到第 " + _stopYear + " 年（目前 year=" + world.map_stats.year +
                        "），已暫停遊戲以便截證；world_time=" + world.getCurWorldTime().ToString("0.0") +
                        "｜" + QiMapSystem.DebugSummary());
                    if (_p4Test > 0 && !_p4SummaryLogged)
                    {
                        _p4SummaryLogged = true;
                        LogP4TestSummary(world, world.map_stats.year);
                    }
                }
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[DevHarness] 例外：" + e);
                _enabled = false;
            }
        }

        private static void LoadConfig()
        {
            try
            {
                string root = Path.GetDirectoryName(Application.dataPath);
                string path = Path.Combine(Path.Combine(Path.Combine(root, "Mods"), "XiuXianMod"), "dev_test.txt");
                if (!File.Exists(path)) return;
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = (lines[i] ?? "").Trim();
                    if (line.Length == 0 || line.StartsWith("#")) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq).Trim().ToLowerInvariant();
                    string v = line.Substring(eq + 1).Trim().ToLowerInvariant();
                    if (k == "speed") _speed = v;
                    else if (k == "tide") _tide = v;
                    else if (k == "stop_year") int.TryParse(v, out _stopYear);
                    else if (k == "panel") _panel = v;
                    else if (k == "panel_year") int.TryParse(v, out _panelYear);
                    else if (k == "panel_move") { int pm; if (int.TryParse(v, out pm)) _panelMove = pm != 0; }
                    else if (k == "stress_pop") int.TryParse(v, out _stressPop);
                    else if (k == "perf_windows") int.TryParse(v, out _perfWindows);
                    else if (k == "perf_toggle_window") int.TryParse(v, out _perfToggleWindow);
                    else if (k == "death_test") int.TryParse(v, out _deathTest);
                    else if (k == "trib_test") int.TryParse(v, out _tribTest);
                    else if (k == "p3_probe") int.TryParse(v, out _p3Probe);
                    else if (k == "p4_spike") int.TryParse(v, out _p4Spike);
                    else if (k == "p4_test") int.TryParse(v, out _p4Test);
                    else if (k == "p4_war_year") int.TryParse(v, out _p4WarYear);
                }
                _enabled = !string.IsNullOrEmpty(_speed) || !string.IsNullOrEmpty(_tide) || _stopYear > 0 ||
                    !string.IsNullOrEmpty(_panel) || _stressPop > 0 || _deathTest > 0 || _perfWindows > 0 ||
                    _tribTest > 0 || _p3Probe > 0 || _p4Spike > 0 || _p4Test > 0;
                if (_enabled)
                {
                    _deathActors = new List<Actor>();
                    ModClass.LogInfo("[DevHarness] 讀到 dev_test.txt：speed=" + _speed + " tide=" + _tide +
                        " stop_year=" + _stopYear + " panel=" + _panel + " panel_year=" + _panelYear +
                        " panel_move=" + _panelMove + " stress_pop=" + _stressPop + " perf_windows=" + _perfWindows +
                        " death_test=" + _deathTest + " trib_test=" + _tribTest + " p3_probe=" + _p3Probe +
                    " p4_spike=" + _p4Spike + " p4_test=" + _p4Test + " p4_war_year=" + _p4WarYear);
                }
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[DevHarness] 讀取 dev_test.txt 失敗（停用）" + e.Message);
                _enabled = false;
            }
        }

        private static string BuildSummary()
        {
            return "speed=" + _speed + " tide=" + _tide + " stop_year=" + _stopYear +
                " panel=" + _panel + "@" + _panelYear + " stress_pop=" + _stressPop + " perf_windows=" + _perfWindows +
                " death_test=" + _deathTest + " trib_test=" + _tribTest + " p3_probe=" + _p3Probe +
                " p4_spike=" + _p4Spike + " p4_test=" + _p4Test + " p4_war_year=" + _p4WarYear;
        }

        private static List<WorldTile> GetLandTiles(MapBox pWorld)
        {
            var lands = new List<WorldTile>();
            var tiles = pWorld.tiles_list;
            if (tiles == null) return lands;
            for (int i = 0; i < tiles.Length; i++)
            {
                WorldTile t = tiles[i];
                if (t == null || t.main_type == null) continue;
                if (t.main_type.ocean || t.main_type.lava) continue;
                lands.Add(t);
            }
            return lands;
        }

        private static string GetUnitId(MapBox pWorld)
        {
            var list = pWorld.units != null ? pWorld.units.units_only_alive : null;
            if (list != null)
            {
                for (int i = 0; i < list.Count && i < 8; i++)
                {
                    Actor a = list[i];
                    if (a != null && a.asset != null && !string.IsNullOrEmpty(a.asset.id) &&
                        a.asset.id != "water" && a.asset.id != "fish")
                    {
                        return a.asset.id;
                    }
                }
            }
            return "human";
        }

        private static int SpawnMany(MapBox pWorld, int pCount, List<Actor> pStore, bool pLog = true)
        {
            var lands = GetLandTiles(pWorld);
            if (lands.Count == 0) return 0;
            string unitId = GetUnitId(pWorld);
            int ok = 0;
            for (int i = 0; i < pCount; i++)
            {
                WorldTile tile = lands[(int)(((long)i * 7919L + _frame * 131L) % lands.Count)];
                try
                {
                    Actor actor = pWorld.units.spawnNewUnit(unitId, tile, false, true, 0f, null, false, true);
                    if (actor != null)
                    {
                        ok++;
                        if (pStore != null) pStore.Add(actor);
                    }
                }
                catch (Exception e)
                {
                    if (ok == 0) ModClass.LogWarning("[DevHarness] spawnNewUnit 失敗：" + e.Message);
                    break;
                }
            }
            if (pLog)
            {
                ModClass.LogInfo("[DevHarness] 生成單位 unitId=" + unitId + " 嘗試=" + pCount + " 成功=" + ok +
                    " 目前存活=" + (pWorld.units != null && pWorld.units.units_only_alive != null ? pWorld.units.units_only_alive.Count : -1));
            }
            return ok;
        }

        private static int CountVegetationAround(WorldTile pCenter, int pRadius)
        {
            int count = 0;
            try
            {
                MapBox world = MapBox.instance;
                if (pCenter == null || world == null || world.tiles_map == null) return 0;
                int w = MapBox.width;
                int h = MapBox.height;
                for (int dy = -pRadius; dy <= pRadius; dy++)
                {
                    for (int dx = -pRadius; dx <= pRadius; dx++)
                    {
                        int x = pCenter.x + dx;
                        int y = pCenter.y + dy;
                        if (x < 0 || y < 0 || x >= w || y >= h) continue;
                        WorldTile t = null;
                        try { t = world.tiles_map[x, y]; } catch { t = null; }
                        if (t != null && t.top_type != null && !string.IsNullOrEmpty(t.top_type.id)) count++;
                    }
                }
            }
            catch { }
            return count;
        }

        private static WorldTile FindVegetationLandTile(MapBox pWorld)
        {
            var lands = GetLandTiles(pWorld);
            WorldTile best = null;
            int bestVeg = -1;
            int radius = XiuXianConfig.TribulationRadius;
            for (int i = 0; i < lands.Count; i++)
            {
                int veg = CountVegetationAround(lands[i], radius);
                if (veg > bestVeg)
                {
                    bestVeg = veg;
                    best = lands[i];
                }
            }
            if (best != null)
            {
                ModClass.LogInfo("[DevHarness] 天劫測試選點：tile=(" + best.x + "," + best.y + ") 半徑" + radius +
                    " 植被格=" + Math.Max(0, bestVeg));
            }
            return best;
        }

        private static void TickTribTest(MapBox pWorld)
        {
            if (_tribPhase != 0) return;
            _tribPhase = 1;
            try
            {
                WorldTile tile = FindVegetationLandTile(pWorld);
                if (tile == null)
                {
                    ModClass.LogWarning("[天劫測試] 找不到可用陸地格，略過");
                    _tribPhase = 2;
                    return;
                }
                string unitId = GetUnitId(pWorld);
                ModClass.LogInfo("[天劫測試] 開始 " + _tribTest + " 次天劫測試（交替覆蓋成功／失敗路徑）：unitId=" +
                    unitId + " tile=(" + tile.x + "," + tile.y + ") 植被格=" + CountVegetationAround(tile, XiuXianConfig.TribulationRadius));
                _tribMaxRadius = 0;
                _tribTotalNonTargetDeaths = 0;
                _tribMinRestore = 1.0;
                _tribSuccess = 0;
                _tribInjury = 0;
                _tribDeath = 0;
                for (int i = 0; i < _tribTest; i++)
                {
                    Actor actor = pWorld.units.spawnNewUnit(unitId, tile, false, true, 0f, null, false, true);
                    if (actor == null || actor.data == null)
                    {
                        ModClass.LogWarning("[天劫測試] #" + (i + 1) + " 生成測試角色失敗，略過");
                        continue;
                    }
                    CultivatorData data = SideTableSystem.GetOrCreate(actor);
                    if (data == null)
                    {
                        ModClass.LogWarning("[天劫測試] #" + (i + 1) + " 取不到側表資料，略過");
                        continue;
                    }
                    TraitRegistry.ApplyRealmAndLifespan(actor, 2);
                    SideTableSystem.SetRealmAndCultivation(data, 2, RealmTable.Get(2).RequiredCultivation);
                    TribulationSystem.DebugOutcomeOverride = (i % 2 == 0) ? 1 : 0;
                    TribulationResult result = TribulationSystem.TryTribulation(actor, data, 3, false, "test");
                    int radius = TribulationSystem.LastRadius;
                    int nonTargetDeaths = TribulationSystem.LastNonTargetDeaths;
                    double restore = TribulationSystem.LastRestoreRatio;
                    if (radius > _tribMaxRadius) _tribMaxRadius = radius;
                    _tribTotalNonTargetDeaths += nonTargetDeaths;
                    if (restore < _tribMinRestore) _tribMinRestore = restore;
                    if (result == TribulationResult.Success) _tribSuccess++;
                    else if (result == TribulationResult.FailureInjury) _tribInjury++;
                    else _tribDeath++;
                    ModClass.LogInfo("[天劫測試] #" + (i + 1) + "/" + _tribTest + " 結果=" + result +
                        " actorId=" + actor.data.id + " 半徑=" + radius + " 非目標死亡=" + nonTargetDeaths +
                        " 植被還原=" + (restore * 100.0).ToString("0.0") + "%");
                }
                TribulationSystem.DebugOutcomeOverride = -1;
                bool pass = _tribMaxRadius <= XiuXianConfig.TribulationRadius && _tribTotalNonTargetDeaths == 0 &&
                    _tribMinRestore >= 0.90;
                ModClass.LogInfo("[天劫測試] 10 次完成：成功=" + _tribSuccess + " 失敗重傷=" + _tribInjury +
                    " 失敗身隕=" + _tribDeath + " 最大半徑=" + _tribMaxRadius + " 非目標死亡合計=" +
                    _tribTotalNonTargetDeaths + " 最低植被還原=" + (_tribMinRestore * 100.0).ToString("0.0") +
                    "% 判定=" + (pass ? "PASS" : "CHECK"));
            }
            catch (Exception e)
            {
                TribulationSystem.DebugOutcomeOverride = -1;
                ModClass.LogWarning("[天劫測試] 例外：" + e);
            }
            _tribPhase = 2;
        }

        private static void TickP3Probe(MapBox pWorld)
        {
            if (_p3Phase != 0) return;
            _p3Phase = 1;
            try
            {
                var lands = GetLandTiles(pWorld);
                if (lands.Count == 0)
                {
                    ModClass.LogWarning("[P3測試] 找不到陸地格");
                    return;
                }
                WorldTile tile = lands[0];
                string unitId = GetUnitId(pWorld);
                Actor actor = pWorld.units.spawnNewUnit(unitId, tile, false, true, 0f, null, false, true);
                if (actor == null || actor.data == null)
                {
                    ModClass.LogWarning("[P3測試] 生成測試角色失敗");
                    return;
                }
                CultivatorData data = SideTableSystem.GetOrCreate(actor);
                if (data == null)
                {
                    ModClass.LogWarning("[P3測試] 取不到側表資料");
                    return;
                }
                double c0 = data.cultivation;
                bool p1 = AlchemySystem.GrantPill(actor, data);
                bool p2 = AlchemySystem.GrantPill(actor, data);
                ModClass.LogInfo("[P3測試] 賜丹×2 結果=" + p1 + "/" + p2 + " 修為 " + c0.ToString("0.0") + "→" +
                    data.cultivation.ToString("0.0") + " 突破加成=" + (data.breakthroughBonus * 100.0).ToString("0") +
                    "% 丹藥計數=" + data.pillsTaken);

                string id1, id2, id3, id4, reason;
                bool a1 = ArtifactSystem.GrantNextArtifact(actor, data, out id1, out reason);
                bool a2 = ArtifactSystem.GrantNextArtifact(actor, data, out id2, out reason);
                bool a3 = ArtifactSystem.GrantNextArtifact(actor, data, out id3, out reason);
                bool a4 = ArtifactSystem.GrantNextArtifact(actor, data, out id4, out reason);
                ModClass.LogInfo("[P3測試] 賜法器×4 結果=" + a1 + "/" + a2 + "/" + a3 + "/" + a4 +
                    " 發放=" + id1 + "," + id2 + "," + id3 + " 第四次拒絕=" + (!a4) +
                    " mask=" + data.artifactMask + "｜" + ArtifactSystem.DebugSummary());

                TribulationSystem.ApplyQiDeviationNow(actor, data, "P3探針");
                int d0 = data.qiDeviationDays;
                for (int i = 0; i < 5; i++)
                {
                    TribulationSystem.OnQiDeviationDay(actor, data);
                }
                ModClass.LogInfo("[P3測試] 走火入魔 初始剩餘=" + d0 + " 模擬5日後剩餘=" + data.qiDeviationDays +
                    " 狀態ok=" + actor.hasStatus(Keys.StatusQiDeviation));
                SideTableSystem.Flush("p3-probe");
                CultivatorPanel.Show(actor);
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[P3測試] 例外：" + e);
            }
            _p3Phase = 2;
        }

        private static void TickP4Spike(MapBox pWorld)
        {
            try
            {
                // 若新生成世界只有動物、沒有智慧生物，依 P3 百年模擬的初始條件（4 名凡人）補種 4 個人類作為校準起點（僅測試設定）。
                if (!_p4Seeded)
                {
                    var aliveNow = pWorld.units != null ? pWorld.units.units_only_alive : null;
                    int sapient = 0;
                    if (aliveNow != null)
                    {
                        for (int i = 0; i < aliveNow.Count; i++)
                        {
                            Actor a = aliveNow[i];
                            if (a != null && a.isAlive() && a.isSapient()) sapient++;
                        }
                    }
                    if (sapient == 0)
                    {
                        _p4Seeded = true;
                        SeedP4Humans(pWorld);
                    }
                    else
                    {
                        _p4Seeded = true;
                    }
                }

                // 第一階段：等世界出現第一個文明王國後，做一次 P4 API spike（王國／文化／領袖／戰爭／自訂文化特質）。
                if (_p4Phase == 0)
                {
                    var klist = pWorld.kingdoms != null ? pWorld.kingdoms.list : null;
                    int realCount = 0;
                    if (klist != null)
                    {
                        for (int i = 0; i < klist.Count; i++)
                        {
                            Kingdom k0 = klist[i];
                            if (k0 != null && !k0.wild) realCount++;
                        }
                    }
                    _p4WaitFrames++;
                    if (realCount == 0)
                    {
                        if (_p4WaitFrames == 1 || _p4WaitFrames % 600 == 0)
                        {
                            ModClass.LogInfo("[P4Spike] 等待文明王國出現… frame=" + _frame + " 王國清單=" +
                                (klist != null ? klist.Count : -1));
                        }
                        return;
                    }
                    _p4Phase = 1;
                    bool traitRegistered = P4Preflight.EnsureCultureTrait();
                    var clist = pWorld.cultures != null ? pWorld.cultures.list : null;
                    int warsTotal = (pWorld.wars != null && pWorld.wars.list != null) ? pWorld.wars.list.Count : -1;
                    ModClass.LogInfo("[P4Spike] 世界資料：王國=" + realCount + "/" + (klist != null ? klist.Count : -1) +
                        " 文化=" + (clist != null ? clist.Count : -1) + " 自訂文化特質已註冊=" + traitRegistered +
                        " 戰爭管理器數=" + warsTotal + "｜API：Culture.addTrait/hasTrait、Kingdom.king/culture/getUnits/countCities/getWars、War.main_attacker/main_defender");
                    int logged = 0;
                    for (int i = 0; i < klist.Count && logged < 8; i++)
                    {
                        Kingdom k = klist[i];
                        if (k == null || k.wild) continue;
                        logged++;
                        Culture c = null;
                        try { c = k.getCulture(); } catch (Exception e) { ModClass.LogWarning("[P4Spike] getCulture 例外：" + e.Message); }
                        Actor king = null;
                        try { king = k.king; } catch (Exception e) { ModClass.LogWarning("[P4Spike] king 例外：" + e.Message); }
                        int cities = -1;
                        try { cities = k.countCities(); } catch { }
                        int popPeople = -1;
                        try { popPeople = k.getPopulationPeople(); } catch { }
                        int wars = -1;
                        try
                        {
                            wars = 0;
                            var ws = k.getWars(false);
                            if (ws != null)
                            {
                                foreach (War w in ws)
                                {
                                    if (w != null) wars++;
                                }
                            }
                        }
                        catch (Exception e) { ModClass.LogWarning("[P4Spike] getWars 例外：" + e.Message); }
                        bool traitBefore = false;
                        bool traitAdd = false;
                        bool traitHas = false;
                        if (c != null)
                        {
                            try
                            {
                                traitBefore = c.hasTrait(P4Preflight.CultureTraitId);
                                traitAdd = traitBefore || c.addTrait(P4Preflight.CultureTraitId, false);
                                traitHas = c.hasTrait(P4Preflight.CultureTraitId);
                            }
                            catch (Exception e) { ModClass.LogWarning("[P4Spike] 文化特質套用例外：" + e.Message); }
                        }
                        string kingTxt = (king != null && king.data != null)
                            ? (king.getName() + "(id=" + king.data.id + ")") : "無";
                        ModClass.LogInfo("[P4Spike] 王國#" + logged + " id=" + k.getID() + " 名稱=" + k.ToString() +
                            " 城市=" + cities + " 人口(getPopulationPeople)=" + popPeople + " 領袖=" + kingTxt +
                            " 文化=" + (c != null ? c.getID().ToString() : "無") + " 宣戰中=" + wars +
                            " 文化特質(前)=" + traitBefore + " addTrait=" + traitAdd + " hasTrait=" + traitHas);
                    }
                }

                // 第二階段：每年一份 P4 門檻校準快照（王國人口／練氣以上／佔比／金丹以上）。
                int year = 0;
                try { year = pWorld.map_stats.year; } catch { }
                if (year <= 0 || year == _p4LastYear)
                {
                    return;
                }
                _p4LastYear = year;
                LogP4Census(pWorld, year);
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[P4Spike] 例外：" + e);
            }
        }

        private static void SeedP4Humans(MapBox pWorld)
        {
            try
            {
                var lands = GetLandTiles(pWorld);
                WorldTile center = null;
                for (int i = 0; i < lands.Count; i++)
                {
                    WorldTile t = lands[i];
                    if (t != null && t.top_type != null && !string.IsNullOrEmpty(t.top_type.id) &&
                        (t.top_type.id.IndexOf("grass", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         t.top_type.id.IndexOf("soil", StringComparison.OrdinalIgnoreCase) >= 0))
                    {
                        center = t;
                        break;
                    }
                }
                if (center == null && lands.Count > 0) center = lands[lands.Count / 2];
                if (center == null) { ModClass.LogWarning("[P4校準] 找不到可補種人類的陸地"); return; }
                int w = MapBox.width;
                int h = MapBox.height;
                int[] dxs = new int[] { 0, 1, -1, 0, 1, -1, 1, -1 };
                int[] dys = new int[] { 0, 0, 0, 1, 1, 1, -1, -1 };
                int ok = 0;
                for (int i = 0; i < 4; i++)
                {
                    WorldTile tile = center;
                    int nx = center.x + dxs[i];
                    int ny = center.y + dys[i];
                    if (nx >= 0 && ny >= 0 && nx < w && ny < h && pWorld.tiles_map != null)
                    {
                        WorldTile t2 = pWorld.tiles_map[nx, ny];
                        if (t2 != null && t2.main_type != null && !t2.main_type.ocean && !t2.main_type.lava) tile = t2;
                    }
                    try
                    {
                        Actor a = pWorld.units.spawnNewUnit("human", tile, false, true, 0f, null, false, true);
                        if (a != null) ok++;
                    }
                    catch (Exception e)
                    {
                        ModClass.LogWarning("[P4校準] 補種人類失敗：" + e.Message);
                        break;
                    }
                }
                ModClass.LogInfo("[P4校準] 空白世界補種人類：unitId=human 成功=" + ok + " 中心格=(" + center.x + "," + center.y + ") 表面=" +
                    (center.top_type != null ? center.top_type.id : "?") + "（僅校準起點，不改玩法公式）");
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[P4校準] SeedP4Humans 例外：" + e);
            }
        }

        private static void LogP4Census(MapBox pWorld, int pYear)
        {
            try
            {
                var list = pWorld.units != null ? pWorld.units.units_only_alive : null;
                var popByKingdom = new Dictionary<long, int>();
                var cultByKingdom = new Dictionary<long, int>();
                var jinByKingdom = new Dictionary<long, int>();
                int totalCult = 0;
                int totalJin = 0;
                int totalRoot = 0;
                int totalAlive = list != null ? list.Count : -1;
                if (list != null)
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        Actor a = list[i];
                        if (a == null || a.data == null || !a.isAlive()) continue;
                        CultivatorData d = SideTableSystem.FindCached(a.data.id);
                        RealmDef realm = (d != null && d.realmRef != null) ? d.realmRef : RealmTable.Get(RealmTable.MortalIndex);
                        bool isCult = realm.Index >= 1;
                        bool isJin = realm.Index >= 3;
                        if (!string.IsNullOrEmpty(d != null ? d.rootId : null)) totalRoot++;
                        if (isCult) totalCult++;
                        if (isJin) totalJin++;
                        Kingdom k = null;
                        try { k = a.kingdom; } catch { k = null; }
                        if (k == null || k.wild) continue;
                        long kid = k.getID();
                        int n;
                        popByKingdom.TryGetValue(kid, out n); popByKingdom[kid] = n + 1;
                        if (isCult) { cultByKingdom.TryGetValue(kid, out n); cultByKingdom[kid] = n + 1; }
                        if (isJin) { jinByKingdom.TryGetValue(kid, out n); jinByKingdom[kid] = n + 1; }
                    }
                }
                var klist = pWorld.kingdoms != null ? pWorld.kingdoms.list : null;
                int realKingdoms = 0;
                if (klist != null)
                {
                    for (int i = 0; i < klist.Count; i++)
                    {
                        Kingdom k = klist[i];
                        if (k == null || k.wild) continue;
                        realKingdoms++;
                        long kid = k.getID();
                        int pop, cult, jin;
                        popByKingdom.TryGetValue(kid, out pop);
                        cultByKingdom.TryGetValue(kid, out cult);
                        jinByKingdom.TryGetValue(kid, out jin);
                        double ratio = pop > 0 ? cult * 100.0 / pop : 0.0;
                        bool stdOk = pop >= 50 && cult >= 10 && ratio >= 12.0;
                        bool relaxedOk = pop >= 50 && cult >= 6 && ratio >= 8.0;
                        Actor king = null;
                        try { king = k.king; } catch { }
                        ModClass.LogInfo("[P4校準] year=" + pYear + " 王國#" + realKingdoms + " id=" + kid +
                            " 名稱=" + k.ToString() + " pop=" + pop + " 練氣以上=" + cult +
                            " 佔比=" + ratio.ToString("0.0") + "% 金丹以上=" + jin +
                            " 掌門(領袖)=" + (king != null && king.data != null ? king.getName() + "(id=" + king.data.id + ")" : "無") +
                            " 達標(定稿50/10/12%)=" + (stdOk ? "是" : "否") + " 達標(降門檻50/6/8%)=" + (relaxedOk ? "是" : "否"));
                    }
                }
                ModClass.LogInfo("[P4校準] year=" + pYear + " 總計：存活=" + totalAlive + " 王國=" + realKingdoms +
                    " 有靈根=" + totalRoot + " 練氣以上=" + totalCult + " 金丹以上=" + totalJin);
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[P4校準] 例外：" + e);
            }
        }

        private static void TickP4Test(MapBox pWorld)
        {
            try
            {
                if (!_p4TestSeeded)
                {
                    var aliveNow = pWorld.units != null ? pWorld.units.units_only_alive : null;
                    int sapient = 0;
                    if (aliveNow != null)
                    {
                        for (int i = 0; i < aliveNow.Count; i++)
                        {
                            Actor a = aliveNow[i];
                            if (a != null && a.isAlive() && a.isSapient()) sapient++;
                        }
                    }
                    _p4TestSeeded = true;
                    if (sapient == 0)
                    {
                        SeedP4TestSettlements(pWorld);
                    }
                    else
                    {
                        ModClass.LogInfo("[P4測試] 世界已有智慧生物 " + sapient + " 名，沿用現有世界（不補種）");
                    }
                }
                if (!_p4TestReady)
                {
                    int realCount = 0;
                    var klist = pWorld.kingdoms != null ? pWorld.kingdoms.list : null;
                    if (klist != null)
                    {
                        for (int i = 0; i < klist.Count; i++)
                        {
                            if (klist[i] != null && !klist[i].wild) realCount++;
                        }
                    }
                    _p4TestWaitFrames++;
                    if (realCount < 2)
                    {
                        if (_p4TestWaitFrames == 1 || _p4TestWaitFrames % 600 == 0)
                        {
                            ModClass.LogInfo("[P4測試] 等待 2 個文明王國形成… frame=" + _frame + " 目前王國=" + realCount +
                                " 年=" + (pWorld.map_stats != null ? pWorld.map_stats.year : 0));
                        }
                        return;
                    }
                    _p4TestReady = true;
                    ModClass.LogInfo("[P4測試] 已就緒：文明王國=" + realCount + " 年=" + pWorld.map_stats.year);
                }

                int year = pWorld.map_stats != null ? pWorld.map_stats.year : 0;
                if (year <= 0 || year == _p4TestLastYear)
                {
                    return;
                }
                _p4TestLastYear = year;
                SectSystem.ForceUpdateForTest();

                // 1) 年度快照
                LogP4TestSnapshot(pWorld, year);
                if (year <= 3 || year % 25 == 0)
                {
                    LogP5Stats(pWorld, year);
                }

                // 1b) 宗門面板實機取證：首個宗門成立後自動彈出一次（等同點擊「查看宗門」；dev 測試專用）
                if (!_p4PanelShown)
                {
                    List<Kingdom> panelKingdoms = SectSystem.GetSectKingdoms(pWorld);
                    if (panelKingdoms.Count > 0)
                    {
                        _p4PanelShown = true;
                        ModClass.LogInfo("[P4測試] 自動開啟宗門面板（首個宗門）年=" + year);
                        SectPanel.Show(panelKingdoms[0]);
                    }
                }

                // 2) 掌門死亡測試結果判定
                if (_p4DeathTestStarted && !_p4DeathTestDone)
                {
                    Kingdom k = FindKingdomById(pWorld, _p4DeathTestKingdomId);
                    long nowDay = (long)Math.Floor(pWorld.getCurWorldTime() / XiuXianConfig.WorldTimePerDay);
                    if (k == null)
                    {
                        _p4DeathTestDone = true;
                        _p4DeathTestResult = "FAIL（王國已消失，無法判定接位或衰退）";
                        ModClass.LogInfo("[P4測試] 掌門死亡測試：" + _p4DeathTestResult);
                    }
                    else
                    {
                        long newLeader = SectSystem.GetLeaderActorId(k);
                        bool declining = SectSystem.IsDeclining(k);
                        if ((newLeader > 0 && newLeader != _p4DeathTestLeaderId) || declining)
                        {
                            _p4DeathTestDone = true;
                            long sinceDay = SectSystem.GetLeaderSinceDay(k);
                            long elapsed = (newLeader > 0 && sinceDay >= _p4DeathTestStartDay)
                                ? (sinceDay - _p4DeathTestStartDay) : Math.Max(0, nowDay - _p4DeathTestStartDay);
                            _p4DeathTestResult = "PASS（死亡年=" + _p4DeathTestStartYear + " 新掌門id=" + newLeader +
                                " 是否衰退=" + declining + " 歷時=" + elapsed + "日）";
                            ModClass.LogInfo("[P4測試] 掌門死亡測試：" + _p4DeathTestResult);
                        }
                        else if (nowDay - _p4DeathTestStartDay > 360)
                        {
                            _p4DeathTestDone = true;
                            _p4DeathTestResult = "FAIL（超過360日仍無新掌門且未衰退）";
                            ModClass.LogInfo("[P4測試] 掌門死亡測試：" + _p4DeathTestResult);
                        }
                    }
                }

                // 3) 觸發掌門死亡測試（首個有掌門的宗門）
                if (!_p4DeathTestStarted)
                {
                    List<Kingdom> sectKingdoms = SectSystem.GetSectKingdoms(pWorld);
                    for (int i = 0; i < sectKingdoms.Count; i++)
                    {
                        Kingdom k = sectKingdoms[i];
                        long leaderId = SectSystem.GetLeaderActorId(k);
                        Actor leader = FindActorById(pWorld, leaderId);
                        if (leader == null) continue;
                        _p4DeathTestStarted = true;
                        _p4DeathTestKingdomId = k.getID();
                        _p4DeathTestLeaderId = leaderId;
                        _p4DeathTestStartYear = year;
                        _p4DeathTestStartDay = (long)Math.Floor(pWorld.getCurWorldTime() / XiuXianConfig.WorldTimePerDay);
                        string lname = leader.getName();
                        ModClass.LogInfo("[P4測試] 觸發掌門死亡測試：年=" + year + " 王國=" + SectSystem.GetKingdomName(k) +
                            " 掌門=" + lname + "(id=" + leaderId + ") 流派=" + SectSystem.PathName(SectSystem.GetPath(k)));
                        try { leader.die(true, AttackType.Other, true, false); } catch (Exception e) { ModClass.LogWarning("[P4測試] 掌門 die 例外：" + e.Message); }
                        break;
                    }
                }

                // 4) 仙緣測試（掌門死亡測試完成後，對接任掌門或首位有靈根修士賜予仙緣）
                if (_p4DeathTestStarted && _p4DeathTestDone && !_p4DestinyTestStarted)
                {
                    Kingdom k = FindKingdomById(pWorld, _p4DeathTestKingdomId);
                    Actor target = null;
                    if (k != null)
                    {
                        long nl = SectSystem.GetLeaderActorId(k);
                        target = FindActorById(pWorld, nl);
                    }
                    if (target == null && k != null)
                    {
                        var members = k.getUnits();
                        if (members != null)
                        {
                            foreach (Actor a in members)
                            {
                                if (a == null || a.data == null || !a.isAlive()) continue;
                                CultivatorData d0 = SideTableSystem.FindCached(a.data.id);
                                if (d0 != null && d0.realmRef != null && d0.realmRef.Index >= 1) { target = a; break; }
                            }
                        }
                    }
                    if (target != null && target.data != null)
                    {
                        CultivatorData d = SideTableSystem.GetOrCreate(target);
                        if (d != null && !d.ascended)
                        {
                            RealmDef realm = d.realmRef ?? RealmTable.Get(RealmTable.MortalIndex);
                            d.guaranteedBreakthrough = true;
                            if (realm != null && d.cultivation < realm.RequiredCultivation)
                            {
                                SideTableSystem.AddCultivationDeferred(d, realm.RequiredCultivation - d.cultivation + 1.0);
                            }
                            try { SideTableSystem.Flush("p4test-destiny"); } catch { }
                            _p4DestinyTestStarted = true;
                            _p4DestinyActorId = target.data.id;
                            ModClass.LogInfo("[P4測試] 仙緣測試：年=" + year + " actor=" + target.getName() + "(id=" + target.data.id +
                                ") 境界=" + (realm != null ? realm.Id : "?") + " 已標記必定突破並補足修為");
                        }
                    }
                }

                // 5) 宗門間敵對事件：≥2 宗門且尚無敵對事件 → 觸發真實原版宣戰
                if (!_p4WarTriggered && SectSystem.HostilityTotal == 0 && (_p4WarYear <= 0 || year >= _p4WarYear))
                {
                    List<Kingdom> sectKingdoms = SectSystem.GetSectKingdoms(pWorld);
                    if (sectKingdoms.Count >= 2)
                    {
                        Kingdom k1 = sectKingdoms[0];
                        Kingdom k2 = sectKingdoms[1];
                        _p4WarTriggered = true;
                        try
                        {
                            WarTypeAsset wt = null;
                            try { wt = WarTypeLibrary.normal; } catch { wt = null; }
                            ModClass.LogInfo("[P4測試] 觸發宗門宣戰：年=" + year + " " + SectSystem.GetKingdomName(k1) +
                                "(id=" + k1.getID() + ") → " + SectSystem.GetKingdomName(k2) + "(id=" + k2.getID() +
                                ") WarType=" + (wt != null ? wt.id : "null"));
                            War w = pWorld.wars.newWar(k1, k2, wt);
                            ModClass.LogInfo("[P4測試] newWar 結果=" + (w != null ? "已建立 War" : "null") +
                                " 起始年=" + (w != null ? w.getYearStarted() : -1));
                        }
                        catch (Exception e)
                        {
                            _p4TestExceptionCount++;
                            ModClass.LogWarning("[P4測試] 觸發宣戰例外：" + e.Message);
                        }
                        SectSystem.ForceUpdateForTest();
                        ModClass.LogInfo("[P4測試] 宣戰後敵對事件累計=" + SectSystem.HostilityTotal + "｜" + SectSystem.DebugSummary());
                    }
                }
            }
            catch (Exception e)
            {
                _p4TestExceptionCount++;
                ModClass.LogWarning("[P4測試] TickP4Test 例外：" + e + "（累計例外=" + _p4TestExceptionCount + "）");
            }
        }

        private static void SeedP4TestSettlements(MapBox pWorld)
        {
            try
            {
                var lands = GetLandTiles(pWorld);
                // P5：不再只限 grass/soil（某些世界只集中在南端小塊，會讓兩聚落只隔 12 格甚至 3 格而無法各自立國）；
                // 全部可用陸地都可補種（SpawnSettlementAt 本身已避開 ocean/lava）。
                var candidates = lands;
                if (candidates.Count < 2)
                {
                    ModClass.LogWarning("[P4測試] 找不到足夠陸地補種兩個聚落");
                    return;
                }
                // P5：原本取 candidates[0] 可能是離島尖端，導致兩聚落只隔 3.6 格而無法各自立國；
                // 改取最接近可用陸地幾何中心的一格作第一聚落，再找 45–85 格外第二點。
                double sumX = 0.0, sumY = 0.0;
                for (int i = 0; i < candidates.Count; i++)
                {
                    sumX += candidates[i].x;
                    sumY += candidates[i].y;
                }
                double avgX = sumX / candidates.Count;
                double avgY = sumY / candidates.Count;
                WorldTile c1 = candidates[0];
                double centerBest = double.MaxValue;
                for (int i = 0; i < candidates.Count; i++)
                {
                    WorldTile t = candidates[i];
                    double cdx = t.x - avgX;
                    double cdy = t.y - avgY;
                    double cd = cdx * cdx + cdy * cdy;
                    if (cd < centerBest) { centerBest = cd; c1 = t; }
                }
                WorldTile c2 = null;
                double bestScore = double.MaxValue;
                for (int pass = 0; pass < 2 && c2 == null; pass++)
                {
                    for (int i = 0; i < candidates.Count; i++)
                    {
                        WorldTile t = candidates[i];
                        if (t == null || (t.x == c1.x && t.y == c1.y)) continue;
                        double dx = t.x - c1.x;
                        double dy = t.y - c1.y;
                        double dist = Math.Sqrt(dx * dx + dy * dy);
                        if (pass == 0 && (dist < 45.0 || dist > 85.0)) continue;
                        double score = Math.Abs(dist - 57.5);
                        if (score < bestScore)
                        {
                            bestScore = score;
                            c2 = t;
                        }
                    }
                }
                if (c2 == null)
                {
                    // 地圖較小時退而求其次：挑離 c1 最遠的候選格
                    double far = -1.0;
                    for (int i = 0; i < candidates.Count; i++)
                    {
                        WorldTile t = candidates[i];
                        if (t == null) continue;
                        double dx = t.x - c1.x;
                        double dy = t.y - c1.y;
                        double dist = Math.Sqrt(dx * dx + dy * dy);
                        if (dist > far) { far = dist; c2 = t; }
                    }
                }
                if (c2 == null)
                {
                    ModClass.LogWarning("[P4測試] 找不到第二聚落中心");
                    return;
                }
                int n1 = SpawnSettlementAt(pWorld, c1, 4);
                int n2 = SpawnSettlementAt(pWorld, c2, 4);
                double ddx = c1.x - c2.x;
                double ddy = c1.y - c2.y;
                ModClass.LogInfo("[P4測試] 已補種兩個聚落：中心1=(" + c1.x + "," + c1.y + ") 成功=" + n1 +
                    "；中心2=(" + c2.x + "," + c2.y + ") 成功=" + n2 +
                    "；直線距離=" + Math.Sqrt(ddx * ddx + ddy * ddy).ToString("0.0") + " 格（目標 45–70）");
            }
            catch (Exception e)
            {
                _p4TestExceptionCount++;
                ModClass.LogWarning("[P4測試] SeedP4TestSettlements 例外：" + e);
            }
        }

        private static int SpawnSettlementAt(MapBox pWorld, WorldTile pCenter, int pCount)
        {
            int ok = 0;
            int w = MapBox.width;
            int h = MapBox.height;
            int[] dxs = new int[] { 0, 1, -1, 0, 1, -1, 1, -1 };
            int[] dys = new int[] { 0, 0, 0, 1, 1, 1, -1, -1 };
            for (int i = 0; i < pCount; i++)
            {
                WorldTile tile = pCenter;
                int nx = pCenter.x + dxs[i % dxs.Length];
                int ny = pCenter.y + dys[i % dys.Length];
                if (nx >= 0 && ny >= 0 && nx < w && ny < h && pWorld.tiles_map != null)
                {
                    WorldTile t2 = pWorld.tiles_map[nx, ny];
                    if (t2 != null && t2.main_type != null && !t2.main_type.ocean && !t2.main_type.lava) tile = t2;
                }
                try
                {
                    Actor a = pWorld.units.spawnNewUnit("human", tile, false, true, 0f, null, false, true);
                    if (a != null) ok++;
                }
                catch (Exception e)
                {
                    _p4TestExceptionCount++;
                    ModClass.LogWarning("[P4測試] 補種人類失敗：" + e.Message);
                    break;
                }
            }
            return ok;
        }

        private static void LogP4TestSnapshot(MapBox pWorld, int pYear)
        {
            try
            {
                var klist = pWorld.kingdoms != null ? pWorld.kingdoms.list : null;
                var popBy = new Dictionary<long, int>();
                var cultBy = new Dictionary<long, int>();
                var jinBy = new Dictionary<long, int>();
                var alive = pWorld.units != null ? pWorld.units.units_only_alive : null;
                int aliveSapient = 0;
                if (alive != null)
                {
                    for (int i = 0; i < alive.Count; i++)
                    {
                        Actor a = alive[i];
                        if (a == null || a.data == null || !a.isAlive()) continue;
                        try { if (!a.isSapient()) continue; } catch { continue; }
                        aliveSapient++;
                        Kingdom k = null;
                        try { k = a.kingdom; } catch { k = null; }
                        if (k == null || k.wild) continue;
                        long kid = k.getID();
                        int n;
                        popBy.TryGetValue(kid, out n); popBy[kid] = n + 1;
                        CultivatorData d = SideTableSystem.FindCached(a.data.id);
                        int ri = (d != null && d.realmRef != null) ? d.realmRef.Index : 0;
                        if (ri >= 1) { cultBy.TryGetValue(kid, out n); cultBy[kid] = n + 1; }
                        if (ri >= 3) { jinBy.TryGetValue(kid, out n); jinBy[kid] = n + 1; }
                    }
                }
                int realKingdoms = 0;
                int sectKingdoms = 0;
                int warsNow = 0;
                if (klist != null)
                {
                    for (int i = 0; i < klist.Count; i++)
                    {
                        Kingdom k = klist[i];
                        if (k == null || k.wild) continue;
                        realKingdoms++;
                        long kid = k.getID();
                        int pop, cult, jin;
                        popBy.TryGetValue(kid, out pop);
                        cultBy.TryGetValue(kid, out cult);
                        jinBy.TryGetValue(kid, out jin);
                        int nativePop = -1;
                        try { nativePop = k.getPopulationPeople(); } catch { }
                        if (pop <= 0 && nativePop > 0) pop = nativePop;
                        bool hasSect = SectSystem.HasSect(k);
                        if (!hasSect)
                        {
                            ModClass.LogInfo("[P4測試] year=" + pYear + " 王國#" + realKingdoms + " id=" + kid +
                                " 名稱=" + SectSystem.GetKingdomName(k) + " pop=" + pop + " 練氣=" + cult + " 金丹=" + jin +
                                " 宗門=否");
                            continue;
                        }
                        sectKingdoms++;
                        Culture c = null;
                        try { c = k.getCulture(); } catch { c = null; }
                        bool traitHas = false;
                        if (c != null) { try { traitHas = c.hasTrait(Keys.CultureCultivation); } catch { traitHas = false; } }
                        long leaderId = SectSystem.GetLeaderActorId(k);
                        Actor leader = FindActorById(pWorld, leaderId);
                        string leaderTxt = leader != null ? leader.getName() + "(id=" + leaderId + ")" : ("無/懸缺(id=" + leaderId + ")");
                        int path = SectSystem.GetPath(k);
                        ModClass.LogInfo("[P4測試] year=" + pYear + " 王國#" + realKingdoms + " id=" + kid +
                            " 名稱=" + SectSystem.GetKingdomName(k) + " pop=" + pop + " 練氣=" + cult + " 金丹=" + jin +
                            " 宗門=是 文化特質=" + traitHas + " 成立年=" + SectSystem.GetFoundedYear(k) +
                            " 掌門=" + leaderTxt + " 流派=" + SectSystem.PathName(path) +
                            " 長老=" + SectSystem.GetLastElders(k) + " 內門=" + SectSystem.GetLastInner(k) +
                            " 外門=" + SectSystem.GetLastOuter(k) +
                            " 狀態=" + (SectSystem.IsDeclining(k) ? "衰退中" : "興盛") +
                            " 懸缺日=" + SectSystem.GetVacantDays(k) + " 更替次數=" + SectSystem.GetLeaderChangeCount(k) +
                            " 戰績=" + SectSystem.GetWarsFought(k) + " 進行中戰爭=" + SectSystem.GetActiveWars(k));
                    }
                }
                warsNow = pWorld.wars != null && pWorld.wars.list != null ? pWorld.wars.list.Count : 0;
                ModClass.LogInfo("[P4測試] year=" + pYear + " 總計：存活智慧=" + aliveSapient + " 王國=" + realKingdoms +
                    " 宗門=" + sectKingdoms + " 戰爭數=" + warsNow + " 掌門更替=" + SectSystem.LeaderChangeTotal +
                    " 衰退=" + SectSystem.DeclineTotal + " 滅門=" + SectSystem.DestroyedTotal +
                    " 敵對事件=" + SectSystem.HostilityTotal + " 師徒=" + SectSystem.MasterPairsTotal +
                    " 文化特質已註冊=" + SectSystem.CultureRegistered + "｜" + SectSystem.DebugSummary());
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[P4測試] 快照例外：" + e.Message);
            }
        }

        private static void LogP4TestSummary(MapBox pWorld, int pYear)
        {
            try
            {
                List<Kingdom> sects = SectSystem.GetSectKingdoms(pWorld);
                int sectCount = sects.Count;
                string leaderRes = _p4DeathTestStarted ? (_p4DeathTestDone ? _p4DeathTestResult : "進行中（尚未判定）") : "未執行（無宗門可測）";
                bool warOk = SectSystem.HostilityTotal >= 1;
                ModClass.LogInfo("[P4測試] 總結 year=" + pYear + "：宗門數=" + sectCount +
                    " 成立累計=" + SectSystem.FoundedTotal + " 掌門更替=" + SectSystem.LeaderChangeTotal +
                    " 衰退=" + SectSystem.DeclineTotal + " 滅門=" + SectSystem.DestroyedTotal +
                    " 敵對事件=" + SectSystem.HostilityTotal + " 師徒=" + SectSystem.MasterPairsTotal +
                    " 文化特質已註冊=" + SectSystem.CultureRegistered +
                    "｜驗收①宗門成立=" + (sectCount >= 1 || SectSystem.FoundedTotal >= 1 ? "PASS" : "FAIL") +
                    "｜驗收②掌門死亡1年內接位或衰退=" + leaderRes +
                    "｜驗收③宗門間敵對事件≥1=" + (warOk ? "PASS" : "FAIL") +
                    "｜仙緣測試已執行=" + _p4DestinyTestStarted +
                    "｜dev 例外=" + _p4TestExceptionCount);
                LogP5Stats(pWorld, pYear);
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[P4測試] 總結例外：" + e.Message);
            }
        }

        /// <summary>P5 平衡統計（B-47 修正後只計智慧生物）：靈根品階分佈＋境界分佈＋有靈根比例。</summary>
        private static void LogP5Stats(MapBox pWorld, int pYear)
        {
            try
            {
                var alive = pWorld != null && pWorld.units != null ? pWorld.units.units_only_alive : null;
                int sapient = 0;
                int rootHolders = 0;
                int[] tiers = new int[5];
                int[] realms = new int[RealmTable.All.Length];
                if (alive != null)
                {
                    for (int i = 0; i < alive.Count; i++)
                    {
                        Actor a = alive[i];
                        if (a == null || a.data == null || !a.isAlive()) continue;
                        bool sap = false;
                        try { sap = a.isSapient(); } catch { sap = false; }
                        if (!sap) continue;
                        sapient++;
                        CultivatorData d = SideTableSystem.FindCached(a.data.id);
                        if (d == null || string.IsNullOrEmpty(d.rootId))
                        {
                            // 無靈根者不會進側表，仍屬凡人；計入境界[凡人] 才是全人口分佈。
                            realms[0]++;
                            continue;
                        }
                        rootHolders++;
                        int t = d.rootTier;
                        if (t < 0 || t >= tiers.Length) t = 0;
                        tiers[t]++;
                        int ri = d.realmRef != null ? d.realmRef.Index : 0;
                        if (ri < 0) ri = 0;
                        if (ri >= realms.Length) ri = realms.Length - 1;
                        realms[ri]++;
                    }
                }
                int cultivators = 0;
                int high = 0;
                for (int i = 1; i < realms.Length; i++) cultivators += realms[i];
                for (int i = 5; i < realms.Length; i++) high += realms[i];
                double ratio = sapient > 0 ? (rootHolders * 100.0 / sapient) : 0.0;
                int heavenTrue = tiers[3] + tiers[4];
                double htRatio = sapient > 0 ? (heavenTrue * 100.0 / sapient) : 0.0;
                string[] rnames = { "凡人", "練氣", "築基", "金丹", "元嬰", "化神", "煉虛", "合體", "大乘" };
                var rb = new StringBuilder();
                for (int i = 0; i < realms.Length; i++)
                {
                    if (i > 0) rb.Append(' ');
                    rb.Append(i < rnames.Length ? rnames[i] : i.ToString()).Append('=').Append(realms[i]);
                }
                ModClass.LogInfo("[P5統計] year=" + pYear + " 存活智慧=" + sapient + " 有靈根=" + rootHolders +
                    " 有靈根比例=" + ratio.ToString("0.0") + "% 天+真=" + heavenTrue + "(" + htRatio.ToString("0.00") + "%)" +
                    " 品階[雜=" + tiers[1] + " 異=" + tiers[2] + " 真=" + tiers[3] + " 天=" + tiers[4] + "]" +
                    " 練氣以上=" + cultivators + " 化神以上=" + high + "(" +
                    (sapient > 0 ? (high * 100.0 / sapient).ToString("0.00") : "0.00") + "%)" +
                    " 境界[" + rb + "]");
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[P5統計] 例外：" + e.Message);
            }
        }

        private static Kingdom FindKingdomById(MapBox pWorld, long pId)
        {
            try
            {
                var klist = pWorld != null && pWorld.kingdoms != null ? pWorld.kingdoms.list : null;
                if (klist == null) return null;
                for (int i = 0; i < klist.Count; i++)
                {
                    Kingdom k = klist[i];
                    if (k != null && !k.wild && k.getID() == pId) return k;
                }
            }
            catch { }
            return null;
        }

        private static Actor FindActorById(MapBox pWorld, long pId)
        {
            if (pId <= 0) return null;
            try
            {
                var list = pWorld != null && pWorld.units != null ? pWorld.units.units_only_alive : null;
                if (list == null) return null;
                for (int i = 0; i < list.Count; i++)
                {
                    Actor a = list[i];
                    if (a != null && a.data != null && a.data.id == pId && a.isAlive()) return a;
                }
            }
            catch { }
            return null;
        }

        private static void TickStress(MapBox pWorld)
        {
            if (_frame % 15 != 1) return;
            var list = pWorld.units != null ? pWorld.units.units_only_alive : null;
            int alive = list != null ? list.Count : 0;
            if (alive < _stressPop)
            {
                int need = Math.Min(_stressPop - alive, 100);
                _stressSpawned += SpawnMany(pWorld, need, null, false);
            }
            else if (!_stressReached)
            {
                _stressReached = true;
                ModClass.LogInfo("[DevHarness] 壓力人口已達標：" + alive + "/" + _stressPop +
                    "（累計生成=" + _stressSpawned + "，之後會自動補足死亡缺口）");
                _stressLastLogFrame = _frame;
            }
            if (_frame - _stressLastLogFrame >= 600)
            {
                _stressLastLogFrame = _frame;
                ModClass.LogInfo("[DevHarness] 壓力人口 alive=" + alive + "/" + _stressPop +
                    " 累計生成=" + _stressSpawned + " frame=" + _frame);
            }
        }

        private static void TickDeathTest(MapBox pWorld)
        {
            if (_deathPhase == 0)
            {
                _initialSideCount = SideTableSystem.Count;
                ModClass.LogInfo("[DevHarness] 1a-3 死亡測試開始：初始側表=" + _initialSideCount + " 目標死亡=" + _deathTest);
                _deathActors.Clear();
                _deathSpawned = SpawnMany(pWorld, _deathTest, _deathActors);
                _afterSpawnSideCount = SideTableSystem.Count;
                _deathPhase = 1;
                _deathWait = 3;
                return;
            }
            if (_deathPhase == 1)
            {
                if (_deathWait-- > 0) return;
                _deathKilled = 0;
                for (int i = 0; i < _deathActors.Count; i++)
                {
                    Actor a = _deathActors[i];
                    if (a == null || !a.isAlive()) continue;
                    try
                    {
                        a.die(true, AttackType.Other, true, false);
                        _deathKilled++;
                    }
                    catch (Exception e)
                    {
                        ModClass.LogWarning("[DevHarness] die 例外：" + e.Message);
                        break;
                    }
                }
                _deathPhase = 2;
                _deathWait = 2;
                return;
            }
            if (_deathPhase == 2 && _deathWait-- <= 0)
            {
                _deathPhase = 3;
                var list = pWorld.units != null ? pWorld.units.units_only_alive : null;
                int alive = list != null ? list.Count : -1;
                int sideAfter = SideTableSystem.Count;
                int removed = _afterSpawnSideCount - sideAfter;
                ModClass.LogInfo("[DevHarness] 1a-3 死亡測試結束：生成=" + _deathSpawned + " 呼叫die=" + _deathKilled +
                    " 存活剩餘=" + alive + " 初始側表=" + _initialSideCount + " 生成後側表=" + _afterSpawnSideCount +
                    " 死亡後側表=" + sideAfter + " 清理筆數=" + removed +
                    " 判定=" + (_deathKilled >= _deathTest && sideAfter <= _initialSideCount ? "PASS" : "CHECK") +
                    "｜" + SideTableSystem.DebugSummary());
            }
        }

        private static void TickPanelProbe(MapBox pWorld)
        {
            if (_panelCooldown-- > 0) return;
            if (pWorld.getCurWorldTime() < _panelYear * XiuXianConfig.WorldTimePerGameYear) return;
            _panelCooldown = 60;
            var list = pWorld.units != null ? pWorld.units.units_only_alive : null;
            if (list == null) return;
            bool wantAll = _panel == "all";
            if (wantAll && _panelDoneLogged) return;
            if (!_panelShown.Contains("vein") && (wantAll || _panel == "vein"))
            {
                Actor a = FindTagged(list, "vein", null);
                if (a == null && _panelMove) a = MoveRootActorToFlagged(pWorld, list, "vein");
                ShowOnce("vein", a);
            }
            if (!_panelShown.Contains("grass") && (wantAll || _panel == "grass"))
            {
                Actor a = FindTagged(list, "grass", null);
                if (a == null && _panelMove) a = MoveRootActorToFlagged(pWorld, list, "grass");
                ShowOnce("grass", a);
            }
            if (!_panelShown.Contains("blessed") && (wantAll || _panel == "blessed"))
            {
                Actor a = FindTagged(list, "blessed", null);
                if (a == null && _panelMove) a = MoveRootActorToFlagged(pWorld, list, "blessed");
                ShowOnce("blessed", a);
            }
            if (!_panelShown.Contains("ore") && (wantAll || _panel == "ore"))
            {
                Actor a = FindTagged(list, "ore", null);
                if (a == null && _panelMove) a = MoveRootActorToFlagged(pWorld, list, "ore");
                ShowOnce("ore", a);
            }
            if (!_panelShown.Contains("crowd") && (wantAll || _panel == "crowd"))
            {
                Actor a = FindTagged(list, "crowd", null);
                ShowOnce("crowd", a);
            }
            if (wantAll && !_panelDoneLogged)
            {
                bool complete = _panelShown.Contains("vein") && _panelShown.Contains("grass") &&
                    _panelShown.Contains("blessed") && _panelShown.Contains("ore") && _panelShown.Contains("crowd");
                if (!_panelSeedLogged)
                {
                    _panelSeedLogged = true;
                    ModClass.LogWarning("[DevHarness] 面板探針已找齊：" + complete + " 已顯示=" + string.Join(",", _panelShown) +
                        "（若尚缺，會每年繼續掃描）");
                }
                if (complete)
                {
                    _panelDoneLogged = true;
                    ModClass.LogInfo("[DevHarness] 面板探針全部完成：" + string.Join(",", _panelShown));
                }
            }
        }

        private static void ShowOnce(string pTag, Actor pActor)
        {
            if (pActor == null || _panelShown.Contains(pTag)) return;
            try
            {
                _panelShown.Add(pTag);
                ModClass.LogInfo("[DevHarness] 面板探針 tag=" + pTag + " actorId=" + (pActor.data != null ? pActor.data.id : -1));
                CultivatorPanel.Show(pActor);
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[DevHarness] 面板探針例外：" + e.Message);
            }
        }

        private static Actor FindRootActor(List<Actor> pList)
        {
            for (int i = 0; i < pList.Count; i++)
            {
                Actor a = pList[i];
                if (a == null || a.data == null || !a.isAlive() || a.current_tile == null) continue;
                CultivatorData data = SideTableSystem.FindCached(a.data.id);
                if (data == null) continue;
                var root = Data.RootTable.Get(data.rootId);
                if (root != null && root.SpeedMultiplier > 0f) return a;
            }
            return null;
        }

        private static WorldTile FindFlaggedTile(MapBox pWorld, string pTag)
        {
            var tiles = pWorld.tiles_list;
            if (tiles == null) return null;
            for (int i = 0; i < tiles.Length; i++)
            {
                WorldTile t = tiles[i];
                if (t == null) continue;
                if (pTag == "vein" && QiMapSystem.IsVeinTile(t)) return t;
                if (pTag == "grass" && QiMapSystem.HasGrass(t)) return t;
                if (pTag == "blessed" && QiMapSystem.IsBlessed(t)) return t;
                if (pTag == "ore" && QiMapSystem.HasOre(t)) return t;
            }
            return null;
        }

        private static Actor MoveRootActorToFlagged(MapBox pWorld, List<Actor> pList, string pTag)
        {
            WorldTile tile = FindFlaggedTile(pWorld, pTag);
            if (tile == null) return null;
            Actor actor = FindRootActor(pList);
            if (actor == null) return null;
            actor.current_tile = tile;
            ModClass.LogWarning("[DevHarness] 面板探針無自然 actor 位於 " + pTag + " 格，已把 root actorId=" +
                actor.data.id + " 移到 (" + tile.x + "," + tile.y + ") 作顯示驗證（僅 UI 標記測試）");
            return actor;
        }

        private static Actor FindTagged(List<Actor> pList, string pTag, HashSet<long> pUsed)
        {
            Actor fallback = null;
            for (int i = 0; i < pList.Count; i++)
            {
                Actor a = pList[i];
                if (a == null || a.data == null || !a.isAlive() || a.current_tile == null) continue;
                CultivatorData data = SideTableSystem.FindCached(a.data.id);
                if (data == null) continue;
                var root = Data.RootTable.Get(data.rootId);
                if (root == null || root.SpeedMultiplier <= 0f) continue;
                WorldTile t = a.current_tile;
                if (pTag == "vein")
                {
                    if (QiMapSystem.IsVeinTile(t)) return a;
                }
                else if (pTag == "grass")
                {
                    if (QiMapSystem.HasGrass(t))
                    {
                        if (!QiMapSystem.IsVeinTile(t)) return a;
                        if (fallback == null) fallback = a;
                    }
                }
                else if (pTag == "blessed")
                {
                    if (QiMapSystem.IsBlessed(t)) return a;
                }
                else if (pTag == "ore")
                {
                    if (QiMapSystem.HasOre(t)) return a;
                }
                else if (pTag == "crowd")
                {
                    if (CultivationSystem.GetCrowdCount(t) > 1) return a;
                }
            }
            return fallback;
        }
    }
}