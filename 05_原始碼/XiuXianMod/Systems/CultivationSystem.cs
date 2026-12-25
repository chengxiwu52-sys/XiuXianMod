using System;
using System.Collections.Generic;
using System.Diagnostics;
using XiuXianMod.Core;
using XiuXianMod.Data;
using XiuXianMod.Items;

namespace XiuXianMod.Systems
{
    /// <summary>
    /// P1b 修煉核心（定稿 §5 P1b）：
    ///   - 驅動點：Harmony Postfix MapStats.updateWorldTime（暫停時原版不會呼叫）→ 以 world_time 換算遊戲日。
    ///   - 每日批次：掃描存活單位 → 有靈根者依「靈氣常數 × 靈根倍率 × 打坐效率 × 開發倍率」累積修為
    ///     → 達門檻呼叫 BreakthroughSystem 判定突破 → 整表只 Flush 一次（避免 P1a 每 actor 寫整表）。
    ///   - 打坐 AI（P1b 簡化）：!hasTask() && !isFighting() 視為打坐；忙碌倍率依設定（目前 1.0），
    ///     避免 AI 取樣剛好都撞到工作狀態而完全停滯；正式姿勢／入定特效留後續階段。
    ///   - 效能基線：Stopwatch 量每次 updateWorldTime postfix 的耗時，累加成「每遊戲日模組耗時」，記錄中位數；
    ///     每遊戲年結算印出實時秒數／遊戲年（1b-3）與每日耗時中位數（1b-4）。
    /// </summary>
    public static class CultivationSystem
    {
        private const int LargeTableFlushIntervalDays = 360;

        private static readonly Stopwatch _tickSw = new Stopwatch();
        private static readonly Random _alchemyRng = new Random();
        private static readonly List<double> _dailyMsSamples = new List<double>();
        private static readonly List<double> _yearRealSeconds = new List<double>();
        private static readonly List<double> _perfFrameMsSamples = new List<double>();
        private static readonly List<Actor> _rootActorBuffer = new List<Actor>();
        private static readonly List<CultivatorData> _rootDataBuffer = new List<CultivatorData>();
        private static readonly List<float> _rootSpeedBuffer = new List<float>();
        private static readonly Dictionary<long, int> _tileCrowd = new Dictionary<long, int>();

        private static bool _ready;
        private static string _observedUid = "";
        private static long _lastDayKey = -1;
        private static double _lastWorldTime = -1.0;
        private static int _lastYear = -1;
        private static double _yearActiveSeconds;
        private static double _dayAccumMs;
        private static int _processedDays;
        private static int _lastLogDay = -1;
        private static double _lastMedianMs = -1.0;
        private static double _perfWindowSeconds;
        private static int _perfWindowCount;
        private static bool _actorRefsResolved;

        public static double LastMedianDailyMs { get { return _lastMedianMs; } }
        /// <summary>僅 dev 測試用：同世界 A/B 效能時由 DevTestHarness 切換，停用模組邏輯但保留 frame time 取樣。</summary>
        public static bool DebugBypassModLogic = false;
        public static int PerfWindowCount { get { return _perfWindowCount; } }
        public static int ProcessedDays { get { return _processedDays; } }
        public static List<double> YearRealSeconds { get { return _yearRealSeconds; } }

        public static void Init()
        {
            DebugBypassModLogic = false;
            _ready = true;
            _observedUid = "";
            ResetWorldTracking();
            _dailyMsSamples.Clear();
            _yearRealSeconds.Clear();
            _perfFrameMsSamples.Clear();
            _perfWindowSeconds = 0.0;
            _perfWindowCount = 0;
            _processedDays = 0;
            _lastLogDay = -1;
            _lastMedianMs = -1.0;
            _actorRefsResolved = false;
            ModClass.LogInfo("[Cultivation] 修煉系統初始化完成（Qi=" + XiuXianConfig.QiDevValue +
                " 每年基礎修為=" + XiuXianConfig.CultivationPerYearAtQi50 +
                " 打坐倍率=" + XiuXianConfig.MeditationIdleMultiplier +
                " 忙碌倍率=" + XiuXianConfig.MeditationBusyMultiplier + "）");
        }

        /// <summary>世界清除／重新載入時呼叫：清掉同 uid 快取與跨世界效能樣本，避免沿用舊世界的時間基準。</summary>
        public static void OnWorldReset(string pReason)
        {
            bool hadState = !string.IsNullOrEmpty(_observedUid) || _lastDayKey >= 0 || _processedDays > 0;
            DebugBypassModLogic = false;
            _observedUid = "";
            ResetWorldTracking();
            _dailyMsSamples.Clear();
            _yearRealSeconds.Clear();
            _perfFrameMsSamples.Clear();
            _perfWindowSeconds = 0.0;
            _perfWindowCount = 0;
            _rootActorBuffer.Clear();
            _tileCrowd.Clear();
            _lastMedianMs = -1.0;
            _actorRefsResolved = false;
            if (hadState)
            {
                ModClass.LogInfo("[Cultivation] 世界重置（" + pReason + "）→ 已清除時間追蹤與效能樣本");
            }
        }

        private static void ResetWorldTracking()
        {
            _lastDayKey = -1;
            _lastWorldTime = -1.0;
            _lastYear = -1;
            _yearActiveSeconds = 0.0;
            _dayAccumMs = 0.0;
            _processedDays = 0;
            _lastLogDay = -1;
        }

        /// <summary>MapStats.updateWorldTime Postfix（暫停時原版不呼叫此方法）。</summary>
        public static void OnWorldTimeUpdated(MapStats pStats, float pElapsed)
        {
            if (!_ready)
            {
                return;
            }
            // 2-3 效能取樣：每個未暫停的模擬幀記錄 unscaledDeltaTime；每 300 秒輸出平均／p99。
            // 基準模式（perf_mode.txt=baseline）只做這件事，停用所有遊戲邏輯。
            SamplePerfFrame();
            if (XiuXianConfig.DevPerfBaselineMode || DebugBypassModLogic)
            {
                return;
            }
            _tickSw.Restart();
            try
            {
                MapBox world = MapBox.instance;
                if (world == null || world.map_stats == null || world.map_stats.custom_data == null)
                {
                    return;
                }
                if (!SideTableSystem.EnsureWorldAligned())
                {
                    return;
                }
                // P2：確保靈氣地圖已載入或生成（已初始化時只是欄位比對，成本極低）
                QiMapSystem.EnsureInitialized(world);
                string uid = SideTableSystem.WorldUidCached ?? "";
                double cur = world.getCurWorldTime();
                long dayKey = (long)Math.Floor(cur / XiuXianConfig.WorldTimePerDay);
                int year = (int)Math.Floor(cur / XiuXianConfig.WorldTimePerGameYear) + 1;

                bool worldSwitched = uid != _observedUid;
                bool timeWentBack = _lastDayKey >= 0 && (cur < _lastWorldTime - 0.05 || dayKey < _lastDayKey);
                if (_lastDayKey < 0 || worldSwitched || timeWentBack)
                {
                    _observedUid = uid;
                    _lastDayKey = dayKey;
                    _lastWorldTime = cur;
                    _lastYear = year;
                    _yearActiveSeconds = 0.0;
                    _dayAccumMs = 0.0;
                    _processedDays = 0;
                    _lastLogDay = -1;
                    RootLifecycleSystem.EnsureInitialized(world);
                    ModClass.LogInfo("[Cultivation] 開始追蹤世界時間：uid=" + uid + " world_time=" + cur.ToString("0.000") +
                        " 遊戲日key=" + dayKey + " 遊戲年=" + year +
                        "（1 遊戲日=" + XiuXianConfig.WorldTimePerDay.ToString("0.####") + " world_time）");
                    return;
                }

                // 只累加「模擬實際運行」的畫面時間（暫停時 updateWorldTime 不被呼叫，因此不會把暫停時間算進遊戲年秒數）
                double frameReal = UnityEngine.Time.unscaledDeltaTime;
                if (frameReal > 0.0 && frameReal < 1.0 && !double.IsNaN(frameReal) && !double.IsInfinity(frameReal))
                {
                    _yearActiveSeconds += frameReal;
                }

                if (dayKey == _lastDayKey)
                {
                    // 不可在這裡更新 _lastWorldTime：它代表「上一個已結算日的時間」，
                    // 跨日時才能用 (cur - _lastWorldTime) / dayLength 得到完整的 1 日（而不是最後一 tick 的零頭）。
                    return;
                }

                // 進入新的一天：先結算前一天的耗時樣本
                RecordDailySample(_dayAccumMs);
                _dayAccumMs = 0.0;

                double elapsedDays = (cur - _lastWorldTime) / XiuXianConfig.WorldTimePerDay;
                if (elapsedDays < 0.0001 || double.IsNaN(elapsedDays))
                {
                    elapsedDays = 1.0;
                }
                if (elapsedDays > XiuXianConfig.MaxCatchupGameDays)
                {
                    elapsedDays = XiuXianConfig.MaxCatchupGameDays;
                }

                _lastDayKey = dayKey;
                _lastWorldTime = cur;

                // 每遊戲年結算一次：實時秒數＋每日耗時中位數
                if (_lastYear != year)
                {
                    LogYearSummary(_lastYear, year);
                    _lastYear = year;
                    _yearActiveSeconds = 0.0;
                }

                ProcessCultivationDay(world, elapsedDays, dayKey, year);
            }
            catch (Exception e)
            {
                ModClass.LogError("[Cultivation] OnWorldTimeUpdated 例外：" + e);
            }
            finally
            {
                _tickSw.Stop();
                _dayAccumMs += _tickSw.Elapsed.TotalMilliseconds;
            }
        }

        private static long TileKey(WorldTile pTile)
        {
            return ((long)pTile.x << 32) | (uint)pTile.y;
        }

        /// <summary>即時統計目前存活且同格的有靈根修士人數（無單位或無資料時回 1）。</summary>
        public static int GetCrowdCount(WorldTile pTile)
        {
            if (pTile == null) return 1;
            MapBox world = MapBox.instance;
            var list = world != null && world.units != null ? world.units.units_only_alive : null;
            if (list != null)
            {
                int live = 0;
                for (int i = 0; i < list.Count; i++)
                {
                    Actor actor = list[i];
                    if (actor == null || actor.data == null || !actor.isAlive()) continue;
                    WorldTile tile = actor.current_tile;
                    if (tile == null || tile.x != pTile.x || tile.y != pTile.y) continue;
                    CultivatorData data = SideTableSystem.FindCached(actor.data.id);
                    if (data == null) continue;
                    RootDef root = RootTable.Get(data.rootId);
                    if (root == null || root.SpeedMultiplier <= 0f) continue;
                    live++;
                }
                return live > 0 ? live : 1;
            }
            int c;
            return _tileCrowd.TryGetValue(TileKey(pTile), out c) && c > 0 ? c : 1;
        }

        private static void ProcessCultivationDay(MapBox pWorld, double pElapsedDays, long pDayKey, int pYear)
        {
            RootLifecycleSystem.EnsureInitialized(pWorld);
            long perfT0 = Stopwatch.GetTimestamp();

            // P2：先更新本日 1/8 陸地靈氣（恢復／擴散／靈草），再讓修士依所在格靈氣修煉
            QiMapSystem.OnGameDay(pWorld, pElapsedDays, pYear);
            long perfTQi = Stopwatch.GetTimestamp();
            bool qiReady = QiMapSystem.Ready;

            int rootHolders = 0;
            int active = 0;
            int idleCount = 0;
            int succBefore = BreakthroughSystem.SuccessTotal;
            int failBefore = BreakthroughSystem.FailureTotal;
            int tribBefore = BreakthroughSystem.TribulationTotal;

            double basePerYear = XiuXianConfig.CultivationPerYearAtQi50;
            double devMult = FastForwardTool.Multiplier;

            var list = pWorld.units != null ? pWorld.units.units_only_alive : null;
            _rootActorBuffer.Clear();
            _rootDataBuffer.Clear();
            _rootSpeedBuffer.Clear();
            _tileCrowd.Clear();
            bool needIdleProbe = XiuXianConfig.MeditationIdleMultiplier != XiuXianConfig.MeditationBusyMultiplier;
            if (!_actorRefsResolved)
            {
                // 載入存檔／換世界後第一次：掃描存活清單，為既有側表補上 Actor 快取。
                if (list != null)
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        Actor actor = list[i];
                        if (actor == null || actor.data == null || !actor.isAlive())
                        {
                            continue;
                        }
                        CultivatorData data = SideTableSystem.FindCached(actor.data.id);
                        if (data == null)
                        {
                            continue;
                        }
                        data.actorRef = actor;
                        if (string.IsNullOrEmpty(data.rootId))
                        {
                            continue;
                        }
                        float speed = data.rootSpeedCache;
                        if (speed <= 0f)
                        {
                            RootDef rd = RootTable.Get(data.rootId);
                            if (rd != null)
                            {
                                speed = rd.SpeedMultiplier;
                                data.rootSpeedCache = speed;
                            }
                        }
                        if (speed <= 0f)
                        {
                            continue;
                        }
                        _rootActorBuffer.Add(actor);
                        _rootDataBuffer.Add(data);
                        _rootSpeedBuffer.Add(speed);
                        WorldTile tile = actor.current_tile;
                        if (tile != null)
                        {
                            long key = TileKey(tile);
                            int c;
                            _tileCrowd.TryGetValue(key, out c);
                            _tileCrowd[key] = c + 1;
                        }
                    }
                }
                if (list != null)
                {
                    _actorRefsResolved = true;
                }
            }
            else
            {
                // 穩態：只走側表（約 1500 筆）而不是全部存活單位（5000 筆）；
                // 新出生的修士建立側表時已寫入 actorRef，死亡由 Actor.die patch 即時移除。
                foreach (CultivatorData data in SideTableSystem.EntryValues)
                {
                    if (data == null || string.IsNullOrEmpty(data.rootId))
                    {
                        continue;
                    }
                    Actor actor = data.actorRef;
                    if (actor == null || actor.data == null || !actor.isAlive())
                    {
                        continue;
                    }
                    float speed = data.rootSpeedCache;
                    if (speed <= 0f)
                    {
                        continue;
                    }
                    _rootActorBuffer.Add(actor);
                    _rootDataBuffer.Add(data);
                    _rootSpeedBuffer.Add(speed);
                    WorldTile tile = actor.current_tile;
                    if (tile != null)
                    {
                        long key = TileKey(tile);
                        int c;
                        _tileCrowd.TryGetValue(key, out c);
                        _tileCrowd[key] = c + 1;
                    }
                }
            }
            rootHolders = _rootActorBuffer.Count;
            long perfTScan = Stopwatch.GetTimestamp();
            for (int i = 0; i < _rootActorBuffer.Count; i++)
            {
                Actor actor = _rootActorBuffer[i];
                if (actor == null || actor.data == null)
                {
                    continue;
                }
                CultivatorData data = _rootDataBuffer[i];
                float rootSpeed = _rootSpeedBuffer[i];
                if (data == null || rootSpeed <= 0f)
                {
                    continue;
                }

                double meditation;
                if (needIdleProbe)
                {
                    bool idle = false;
                    try { idle = !actor.hasTask() && !actor.isFighting(); } catch { idle = false; }
                    if (idle)
                    {
                        idleCount++;
                    }
                    meditation = idle ? XiuXianConfig.MeditationIdleMultiplier : XiuXianConfig.MeditationBusyMultiplier;
                }
                else
                {
                    // 2-3 效能：目前打坐／忙碌倍率同為 1.0，不必每日對 1500 名修士呼叫 hasTask()/isFighting()。
                    meditation = XiuXianConfig.MeditationIdleMultiplier;
                }
                if (meditation <= 0.0)
                {
                    continue;
                }

                // P2：靈氣改查所在格（含靈草永久加成與洞天福地打坐加成）；未初始化才退回常數 50。
                // 同格多名有靈根修士共享該格靈氣倍率（人越多每人分到越少），符合「潮汐關＝末法競爭」的設計。
                WorldTile tile = actor.current_tile;
                float effectiveQi = qiReady ? QiMapSystem.GetEffectiveQi(tile) : XiuXianConfig.QiDevValue;
                int crowd = 1;
                if (tile != null)
                {
                    int c;
                    if (_tileCrowd.TryGetValue(TileKey(tile), out c) && c > 1)
                    {
                        crowd = c;
                    }
                }
                double crowdShare = crowd > 1 ? 1.0 / crowd : 1.0;
                double qiScale = (effectiveQi / 50.0) * crowdShare;
                double blessedMult = (qiReady && QiMapSystem.IsBlessed(tile))
                    ? XiuXianConfig.QiBlessedMeditationMultiplier : 1.0;
                double gain = basePerYear * qiScale * rootSpeed * meditation * blessedMult * devMult *
                    (pElapsedDays / XiuXianConfig.DaysPerGameYear);
                // P3：走火入魔修煉速度減半（並推進走火入魔日結算）；儲物袋法器修煉 +25%
                if (data.qiDeviationDays > 0)
                {
                    gain *= XiuXianConfig.QiDeviationCultivationMultiplier;
                    TribulationSystem.OnQiDeviationDay(actor, data);
                }
                if (data.artifactMask != 0)
                {
                    gain *= ArtifactSystem.GetCultivationMultiplier(data);
                }
                // P4：宗門流派（魔宗修煉 +15%）與師徒（弟子修煉 +10%）
                double sectMult = SectSystem.GetCultivationMultiplier(actor, data);
                if (sectMult > 0.0 && sectMult != 1.0)
                {
                    gain *= sectMult;
                }
                if (gain > 0.0)
                {
                    SideTableSystem.AddCultivationDeferred(data, gain);
                    BreakthroughSystem.RecordExposure(actor, pElapsedDays);
                    active++;
                    // P3：簡化煉丹（靈草→丹藥）：靈草格周圍小機率自動煉出聚氣丹
                    AlchemySystem.TryDailyRefine(actor, data, tile, _alchemyRng.NextDouble());
                }
                if (data.artifactMask != 0)
                {
                    ArtifactSystem.OnGameDay(actor, data, pDayKey);
                }

                // P2：修煉按所在格有效靈氣比例扣除靈氣（開發倍率不放大消耗，避免 dev 模式把整張圖吸乾）
                if (qiReady && tile != null)
                {
                    double consume = XiuXianConfig.QiConsumptionPerDay * (effectiveQi / 50.0) *
                        rootSpeed * meditation * pElapsedDays;
                    if (consume > 0.0)
                    {
                        QiMapSystem.ConsumeAt(tile, (float)consume);
                    }
                }

                RealmDef realm = data.realmRef;
                if (realm == null)
                {
                    realm = RealmTable.Get(RealmTable.MortalIndex);
                }
                if (data.cultivation >= realm.RequiredCultivation)
                {
                    BreakthroughSystem.TryBreakthrough(actor, data, realm);
                }
            }

            long perfTLoop = Stopwatch.GetTimestamp();
            // P4：宗門月結算（預設每 30 遊戲日一次；含成立／文化特質／掌門接位／師徒／戰爭偵測）
            SectSystem.OnGameDay(pWorld, pDayKey, pYear);
            _processedDays += Math.Max(1, (int)Math.Round(pElapsedDays));

            // 2-3 效能：側表不必每個遊戲日整表 JSON 序列化；修為是 deferred 累積，
            // 小表（≤256）由事件即時 FlushAuto，週期寫回每 30 遊戲日；大表週期寫回每 360 遊戲日（與 QiMap 一致，一年一次）。
            // 2026-12-25 實測 5000 人（側表約 1550 筆）手動 JSON 整表序列化單次 5–8 ms、偶發 99 ms；
            // 30 日一次令 300 秒視窗平均 +37%、180 日一次仍令 p99 超標；改 360 日再減半 flush 尖峰。
            int flushIntervalDays = SideTableSystem.Count > 256 ? LargeTableFlushIntervalDays : 30;
            if (rootHolders > 0 && _processedDays % flushIntervalDays == 0)
            {
                SideTableSystem.Flush("periodic-" + flushIntervalDays + "d");
            }
            long perfTEnd = Stopwatch.GetTimestamp();

            int daySuccess = BreakthroughSystem.SuccessTotal - succBefore;
            int dayFailure = BreakthroughSystem.FailureTotal - failBefore;
            int dayTrib = BreakthroughSystem.TribulationTotal - tribBefore;
            bool firstDays = _processedDays <= 3;
            bool periodic = _processedDays % 30 == 0;
            bool dayChangedLog = _lastLogDay != (int)(pDayKey / 30);
            bool willLog = firstDays || periodic || dayChangedLog;
            if (!needIdleProbe && willLog)
            {
                // 僅在要輸出日誌時統計「打坐」數（每 4 位取樣換算），避免每日對 1500 名修士做原生查詢。
                int probed = 0;
                int idleProbe = 0;
                for (int i = 0; i < _rootActorBuffer.Count; i += 4)
                {
                    Actor probe = _rootActorBuffer[i];
                    if (probe == null || probe.data == null)
                    {
                        continue;
                    }
                    probed++;
                    try
                    {
                        if (!probe.hasTask() && !probe.isFighting())
                        {
                            idleProbe++;
                        }
                    }
                    catch { }
                }
                idleCount = probed > 0 ? (int)Math.Round(idleProbe * (double)_rootActorBuffer.Count / probed) : 0;
            }
            if (willLog)
            {
                _lastMedianMs = Median(_dailyMsSamples);
                _lastLogDay = (int)(pDayKey / 30);
                ModClass.LogInfo("[Cultivation] 遊戲年 " + pYear + " 日key=" + pDayKey +
                    "（補算 " + pElapsedDays.ToString("0.00") + " 日，倍率×" + devMult.ToString("0.#") + "）：" +
                    "存活=" + (list != null ? list.Count : -1) + " 有靈根=" + rootHolders +
                    " 打坐=" + idleCount + " 累積=" + active +
                    " 當日突破成功=" + daySuccess + " 失敗=" + dayFailure + " 渡劫=" + dayTrib +
                    "（累計成功=" + BreakthroughSystem.SuccessTotal + " 失敗=" + BreakthroughSystem.FailureTotal +
                    " 渡劫=" + BreakthroughSystem.TribulationTotal + "）" +
                    "｜側表：" + SideTableSystem.DebugSummary() +
                    "｜每日耗時中位數=" + (_lastMedianMs >= 0 ? _lastMedianMs.ToString("0.###") + "ms" : "（樣本累積中）") +
                    "｜分段ms[靈氣=" + ((perfTQi - perfT0) * 1000.0 / Stopwatch.Frequency).ToString("0.00") +
                    " 掃描=" + ((perfTScan - perfTQi) * 1000.0 / Stopwatch.Frequency).ToString("0.00") +
                    " 修煉=" + ((perfTLoop - perfTScan) * 1000.0 / Stopwatch.Frequency).ToString("0.00") +
                    " 寫回=" + ((perfTEnd - perfTLoop) * 1000.0 / Stopwatch.Frequency).ToString("0.00") + "]" +
                    "｜" + QiMapSystem.DebugSummary() +
                    "｜P3：" + TribulationSystem.DebugSummary() + "｜丹藥：" + AlchemySystem.DebugSummary() +
                    "｜" + ArtifactSystem.DebugSummary());
            }
        }

        private static void RecordDailySample(double pMs)
        {
            if (pMs < 0.0 || double.IsNaN(pMs) || double.IsInfinity(pMs))
            {
                return;
            }
            _dailyMsSamples.Add(pMs);
            if (_dailyMsSamples.Count > 360)
            {
                _dailyMsSamples.RemoveAt(0);
            }
            // 2-3 效能：原本每遊戲日複製＋排序 360 個樣本求中位數（約 0.5–1 ms），只需在輸出日誌／年結時算。
        }

        private static void LogYearSummary(int pEndedYear, int pNewYear)
        {
            double realSeconds = _yearActiveSeconds;
            if (realSeconds >= 0.0 && !double.IsNaN(realSeconds) && !double.IsInfinity(realSeconds))
            {
                _yearRealSeconds.Add(realSeconds);
            }
            double avg = 0.0;
            _lastMedianMs = Median(_dailyMsSamples);
            if (_dailyMsSamples.Count > 0)
            {
                double sum = 0.0;
                for (int i = 0; i < _dailyMsSamples.Count; i++)
                {
                    sum += _dailyMsSamples[i];
                }
                avg = sum / _dailyMsSamples.Count;
            }
            ModClass.LogInfo("[Cultivation] 遊戲年第 " + pEndedYear + " 年結束 → 第 " + pNewYear + " 年開始：" +
                "實時秒數/遊戲年=" + realSeconds.ToString("0.000") + "s" +
                "｜每日模組耗時中位數=" + (_lastMedianMs >= 0 ? _lastMedianMs.ToString("0.###") + "ms" : "（無樣本）") +
                " 平均=" + avg.ToString("0.###") + "ms 樣本數=" + _dailyMsSamples.Count +
                "｜累計遊戲日=" + _processedDays + " 突破成功合計=" + BreakthroughSystem.SuccessTotal +
                "｜" + BuildAliveRealmSummary() +
                "｜" + BreakthroughSystem.LocationDebugSummary() +
                "｜" + QiMapSystem.DebugSummary() +
                "｜P3：" + TribulationSystem.DebugSummary() +
                "｜丹藥：" + AlchemySystem.DebugSummary() +
                "｜" + ArtifactSystem.DebugSummary());
            ModClass.LogInfo("[Perf] 目前 300 秒視窗進度：已累積=" + _perfWindowSeconds.ToString("0.0") + "s 樣本=" + _perfFrameMsSamples.Count +
                "（未滿 " + XiuXianConfig.PerfWindowSeconds.ToString("0") + " 秒不輸出平均／p99）");
        }

        private static void SamplePerfFrame()
        {
            try
            {
                double dt = UnityEngine.Time.unscaledDeltaTime;
                if (dt <= 0.0 || dt >= 1.0 || double.IsNaN(dt) || double.IsInfinity(dt))
                {
                    return;
                }
                _perfFrameMsSamples.Add(dt * 1000.0);
                _perfWindowSeconds += dt;
                if (_perfWindowSeconds >= XiuXianConfig.PerfWindowSeconds)
                {
                    LogPerfWindow();
                }
            }
            catch
            {
                // 效能取樣不得影響遊戲
            }
        }

        private static void LogPerfWindow()
        {
            if (_perfFrameMsSamples.Count == 0)
            {
                _perfWindowSeconds = 0.0;
                return;
            }
            var copy = new List<double>(_perfFrameMsSamples);
            copy.Sort();
            double sum = 0.0;
            for (int i = 0; i < copy.Count; i++)
            {
                sum += copy[i];
            }
            double avg = sum / copy.Count;
            int idx = (int)Math.Ceiling(copy.Count * 0.99) - 1;
            if (idx < 0) idx = 0;
            if (idx >= copy.Count) idx = copy.Count - 1;
            double p99 = copy[idx];
            double windowSeconds = _perfWindowSeconds;
            _perfWindowCount++;
            ModClass.LogInfo("[Perf] " + XiuXianConfig.PerfWindowSeconds.ToString("0") + " 秒視窗 #" + _perfWindowCount +
                "：frame 平均=" + avg.ToString("0.###") + "ms p99=" + p99.ToString("0.###") + "ms 樣本=" + copy.Count +
                " 模式=" + (XiuXianConfig.DevPerfBaselineMode ? "基準（停用模組邏輯）" : (DebugBypassModLogic ? "同世界基準（本視窗停用模組邏輯）" : "正常")) +
                " 取樣秒數=" + windowSeconds.ToString("0.0") + "s");
            _perfFrameMsSamples.Clear();
            _perfWindowSeconds = 0.0;
        }

        private static string BuildAliveRealmSummary()
        {
            try
            {
                int[] counts = new int[RealmTable.All.Length];
                int cultivators = 0;
                // 2-3 效能：改走側表快取（約 1500 筆含 realmRef/actorRef），不再年結時重掃 5000 名存活單位＋字串查表。
                foreach (CultivatorData data in SideTableSystem.EntryValues)
                {
                    if (data == null || string.IsNullOrEmpty(data.rootId))
                    {
                        continue;
                    }
                    Actor actor = data.actorRef;
                    if (actor == null || actor.data == null || !actor.isAlive())
                    {
                        continue;
                    }
                    RealmDef realm = data.realmRef;
                    int ri = realm != null ? realm.Index : 0;
                    if (ri < 0) ri = 0;
                    if (ri >= counts.Length) ri = counts.Length - 1;
                    counts[ri]++;
                    if (ri >= 1) cultivators++;
                }
                string[] names = { "凡人", "練氣", "築基", "金丹", "元嬰", "化神", "煉虛", "合體", "大乘" };
                string[] parts = new string[counts.Length];
                for (int i = 0; i < counts.Length; i++)
                {
                    parts[i] = (i < names.Length ? names[i] : i.ToString()) + "=" + counts[i];
                }
                return "修士數=" + cultivators + " 境界[" + string.Join(" ", parts) + "]";
            }
            catch (Exception e)
            {
                return "修士數=（統計失敗：" + e.Message + "）";
            }
        }

        private static double Median(List<double> pSamples)
        {
            if (pSamples == null || pSamples.Count == 0)
            {
                return -1.0;
            }
            var copy = new List<double>(pSamples);
            copy.Sort();
            int mid = copy.Count / 2;
            if ((copy.Count & 1) == 1)
            {
                return copy[mid];
            }
            return (copy[mid - 1] + copy[mid]) * 0.5;
        }

        public static string DebugSummary()
        {
            return "ready=" + _ready + " uid=" + _observedUid + " 遊戲日=" + _processedDays +
                " 每日耗時中位數=" + (_lastMedianMs >= 0 ? _lastMedianMs.ToString("0.###") + "ms" : "n/a") +
                " 開發倍率×" + FastForwardTool.Multiplier.ToString("0.#") +
                "｜" + SideTableSystem.DebugSummary();
        }
    }
}