using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using XiuXianMod.Core;
using XiuXianMod.Data;
using XiuXianMod.Items;

namespace XiuXianMod.Systems
{
    /// <summary>一位修士在側表裡的資料（也是存檔 JSON 的每一筆）。</summary>
    [Serializable]
    public class CultivatorData
    {
        public long actorId;
        /// <summary>靈根 trait id；空字串＝無靈根。</summary>
        public string rootId = "";
        /// <summary>RootTier 數值（冗餘欄位，方便面板顯示與後續邏輯）。</summary>
        public int rootTier;
        /// <summary>五行 bitmask（金 1、木 2、水 4、火 8、土 16）。</summary>
        public int elementMask;
        /// <summary>RealmTable 的 id（預設凡人）。</summary>
        public string realmId = Keys.RealmMortal;
        /// <summary>修為（P1a 只存放，P1b 起才累積）。</summary>
        public double cultivation;
        /// <summary>P3：下次突破成功率加成（丹藥，0–0.45；突破判定時消耗）。</summary>
        public float breakthroughBonus;
        /// <summary>P3：已服用丹藥顆數（簡化丹藥計數器，不佔物品欄）。</summary>
        public int pillsTaken;
        /// <summary>P3：走火入魔剩餘遊戲日（>0 時修煉速度減半、每日可能攻擊同陣營）。</summary>
        public int qiDeviationDays;
        /// <summary>P3：法器配備 bitmask（1 飛劍、2 護身玉符、4 儲物袋）。</summary>
        public int artifactMask;
        /// <summary>P3：是否已渡過飛升劫（飛升後不再重複判劫）。</summary>
        public bool ascended;
        /// <summary>P4：師傅 actorId（0＝無）；同宗門高境界者與有天賦未成年人配對。</summary>
        public long masterActorId;
        /// <summary>P4：入宗遊戲日（0＝未入宗；用於同境界 tie-break「入宗先後」與面板顯示）。</summary>
        public long sectJoinDay;
        /// <summary>P4 仙緣：下一次突破必定成功一次（大境界晉升成功後消耗；天劫失敗不消耗）。</summary>
        public bool guaranteedBreakthrough;
        /// <summary>2-3 效能：每日修煉不必重掃 5000 名存活單位，直接沿側表快取找 Actor（不序列化）。</summary>
        [NonSerialized] public Actor actorRef;
        /// <summary>2-3 效能：每日修煉免查 string→表，快取境界與靈根倍率（不序列化，載入時重建）。</summary>
        [NonSerialized] public RealmDef realmRef;
        [NonSerialized] public float rootSpeedCache;
    }

    /// <summary>
    /// 修仙側表（定稿 §2.4-1）：key＝（存檔識別鍵, actor id）。
    /// 目前只服務「當前世界」，所以記憶體中只用 actorId 當 key；世界識別鍵負責判斷世界是否換了。
    /// 生命週期（全部集中在這裏）：
    ///   - 開新世界／切換世界 → 清空（MapBox.clearWorld / 世界 uid 變動）
    ///   - 讀檔／新世界就緒 → 先清空記憶體，再從存檔的 custom_data 還原，並丟棄「已不在存活清單」的髒資料
    ///   - 角色死亡（Actor.die）→ 即時刪除該筆
    ///   - 任何異動 → 立刻整表寫回 MapStats.custom_data（write-through；P1a 先求正確，之後再談節流）
    /// </summary>
    public static class SideTableSystem
    {
        private static Dictionary<long, CultivatorData> _entries = new Dictionary<long, CultivatorData>();
        private static MapBox _worldRef;
        private static object _mapStatsRef;
        private static object _customDataRef;
        private static string _worldUid = "";
        private static int _deathRemovedTotal;
        private static int _deathLogs;
        private static int _flushCount;

        /// <summary>目前世界識別鍵（會先確保已對齊當前世界）。</summary>
        public static string WorldUid
        {
            get
            {
                EnsureWorld();
                return _worldUid;
            }
        }

        /// <summary>上一次對齊完成後的世界識別鍵（不觸發額外對齊；P1b 模擬迴圈用來偵測換世界）。</summary>
        public static string WorldUidCached
        {
            get { return _worldUid; }
        }

        /// <summary>P1b：供模擬迴圈每天／載入後呼叫一次，確認目前世界與存檔側表已對齊。</summary>
        public static bool EnsureWorldAligned()
        {
            return EnsureWorld();
        }

        /// <summary>2-3 效能：供每日修煉直接走訪側表（每筆含 actorRef 快取），避免重掃全部存活單位。</summary>
        public static Dictionary<long, CultivatorData>.ValueCollection EntryValues
        {
            get { return _entries.Values; }
        }

        /// <summary>側表筆數（會先確保已對齊當前世界）。</summary>
        public static int Count
        {
            get
            {
                EnsureWorld();
                return _entries.Count;
            }
        }

        /// <summary>模組載入時呼叫：只重置記憶體狀態，不碰遊戲資料。</summary>
        public static void Init()
        {
            _entries.Clear();
            _worldRef = null;
            _mapStatsRef = null;
            _customDataRef = null;
            _worldUid = "";
            ModClass.LogInfo("[SideTable] 初始化完成（等待世界就緒）");
        }

        // ------------------------------------------------------------------
        // 世界生命週期
        // ------------------------------------------------------------------

        /// <summary>MapBox.clearWorld 之後：世界被清掉，記憶體側表立刻清空。</summary>
        public static void OnWorldCleared(string pSource)
        {
            int old = _entries.Count;
            _entries.Clear();
            _worldRef = null;
            _mapStatsRef = null;
            _customDataRef = null;
            _worldUid = "";
            CultivationSystem.OnWorldReset(pSource);
            RootLifecycleSystem.OnWorldReset(pSource);
            QiMapSystem.OnWorldReset(pSource);
            BreakthroughSystem.ResetCounters();
            TribulationSystem.ResetCounters();
            AlchemySystem.ResetCounters();
            ArtifactSystem.ResetCounters();
            SectSystem.OnWorldReset(pSource);
            if (old > 0)
            {
                ModClass.LogInfo("[SideTable] 世界清除（" + pSource + "）→ 清空記憶體側表（原 " + old + " 筆）");
            }
        }

        /// <summary>MapBox.startTheGame 之後（讀檔完成／新世界產生完成）：重新對齊世界並還原側表。</summary>
        public static void OnWorldReady(string pSource)
        {
            try
            {
                MapBox world = MapBox.instance;
                if (world == null || world.map_stats == null || world.map_stats.custom_data == null)
                {
                    ModClass.LogWarning("[SideTable] 世界就緒回呼（" + pSource + "）但 MapBox/map_stats 尚未準備好，略過");
                    return;
                }
                Reload(world, pSource);
            }
            catch (Exception e)
            {
                ModClass.LogError("[SideTable] OnWorldReady 例外：" + e);
            }
        }

        /// <summary>對齊當前世界：MapBox 換了、或存檔識別鍵變了，就重新載入。</summary>
        private static bool EnsureWorld()
        {
            try
            {
                MapBox world = MapBox.instance;
                if (world == null || world.map_stats == null || world.map_stats.custom_data == null)
                {
                    return false;
                }
                // 除了 MapBox 換人，也檢查 map_stats / custom_data 物件是否被換掉：
                // 讀檔可能沿用同一個 MapBox.instance，但把 map_stats 或 custom_data 換成存檔還原的新物件。
                // 若只比 MapBox 參照和 uid，「存檔後再讀回同一存檔」會因 uid 相同而不 Reload，記憶體殘留舊狀態。
                if (!ReferenceEquals(world, _worldRef) ||
                    !ReferenceEquals(world.map_stats, _mapStatsRef) ||
                    !ReferenceEquals(world.map_stats.custom_data, _customDataRef))
                {
                    Reload(world, "world-ref-changed");
                    return true;
                }
                string uid = SaveSystem.ReadWorldUid(world) ?? "";
                if (uid != _worldUid)
                {
                    Reload(world, "uid-changed");
                }
                return true;
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[SideTable] EnsureWorld 例外：" + e.Message);
                return false;
            }
        }

        private static void Reload(MapBox pWorld, string pSource)
        {
            // 同進程讀檔／換世界時，MapBox.clearWorld 不一定有被呼叫；這裡統一清掉依賴 uid 的追蹤快取，
            // 否則同 uid 讀回同一存檔時 RootLifecycle 會跳過 trait→側表補救、Cultivation 會沿用舊時間基準。
            CultivationSystem.OnWorldReset(pSource);
            RootLifecycleSystem.OnWorldReset(pSource);
            QiMapSystem.OnWorldReset(pSource);
            BreakthroughSystem.ResetCounters();
            TribulationSystem.ResetCounters();
            AlchemySystem.ResetCounters();
            ArtifactSystem.ResetCounters();
            SectSystem.OnWorldReset(pSource);
            _worldRef = pWorld;
            _mapStatsRef = pWorld.map_stats;
            _customDataRef = pWorld.map_stats.custom_data;
            string ensuredUid = SaveSystem.EnsureWorldUid(pWorld);
            // 以「寫入後讀回」的值為準：若寫入失敗（讀回空字串），仍記空字串，
            // 避免每次 EnsureWorld 都因 uid 不一致而無限 Reload。
            string persistedUid = SaveSystem.ReadWorldUid(pWorld) ?? "";
            if (string.IsNullOrEmpty(persistedUid))
            {
                ModClass.LogWarning("[SideTable] 世界識別鍵寫入後讀回為空（本次 uid=" + ensuredUid + "），本次以空識別鍵對齊");
                _worldUid = "";
            }
            else
            {
                _worldUid = persistedUid;
            }

            // 讀檔 → 先清空記憶體側表，再依存檔資料還原
            _entries.Clear();
            SideTableSaveData data = SaveSystem.LoadTable(pWorld);
            if (data != null && data.entries != null)
            {
                for (int i = 0; i < data.entries.Count; i++)
                {
                    CultivatorData e = data.entries[i];
                    if (e != null && e.actorId > 0)
                    {
                        e.actorRef = null;
                        e.realmRef = RealmTable.GetById(e.realmId) ?? RealmTable.Get(RealmTable.MortalIndex);
                        e.rootSpeedCache = 0f;
                        if (!string.IsNullOrEmpty(e.rootId))
                        {
                            RootDef rd = RootTable.Get(e.rootId);
                            if (rd != null)
                            {
                                e.rootSpeedCache = rd.SpeedMultiplier;
                                e.rootTier = (int)rd.Tier;
                            }
                        }
                        _entries[e.actorId] = e;
                    }
                }
            }
            int loaded = _entries.Count;
            int nonMortal = 0;
            double totalCult = 0.0;
            var sample = new StringBuilder();
            foreach (KeyValuePair<long, CultivatorData> kv in _entries)
            {
                CultivatorData e = kv.Value;
                if (e == null)
                {
                    continue;
                }
                if (!string.IsNullOrEmpty(e.realmId) && e.realmId != Keys.RealmMortal)
                {
                    nonMortal++;
                }
                totalCult += e.cultivation;
                if (sample.Length < 220)
                {
                    if (sample.Length > 0)
                    {
                        sample.Append("；");
                    }
                    sample.Append('#').Append(e.actorId).Append(':').Append(e.realmId)
                        .Append("/修").Append(e.cultivation.ToString("0.##", CultureInfo.InvariantCulture))
                        .Append("/根").Append(string.IsNullOrEmpty(e.rootId) ? "無" : e.rootId);
                }
            }
            int pruned = PruneDeadActors(pWorld);
            if (pruned > 0)
            {
                Flush("load-prune");
            }
            // P4：側表還原後，宗門記錄讀回（掌門 id／成立年／流派／戰績）；實際更新在首次遊戲日或開面板時做。
            SectSystem.OnWorldReady(pWorld, pSource);

            ModClass.LogInfo("[SideTable] 世界就緒（" + pSource + "）uid=" + _worldUid +
                " 還原=" + loaded + " 清髒資料=" + pruned + " 目前筆數=" + _entries.Count +
                " 存活單位=" + CountAlive(pWorld) +
                " 非凡人=" + nonMortal + " 總修為=" + totalCult.ToString("0.##", CultureInfo.InvariantCulture) +
                (sample.Length > 0 ? " 樣本=[" + sample + "]" : ""));
        }

        /// <summary>丟棄「側表有、存活清單沒有」的髒資料（死亡未清理到、或舊存檔對不上）。</summary>
        private static int PruneDeadActors(MapBox pWorld)
        {
            if (_entries.Count == 0)
            {
                return 0;
            }
            HashSet<long> alive = CollectAliveIds(pWorld);
            if (alive == null || alive.Count == 0)
            {
                // 取不到存活清單、或清單還是空的（世界尚未載完）→ 不可拿它當「全部死亡」，
                // 否則會把存檔還原的側表整批剃光並寫回覆蓋存檔。
                ModClass.LogWarning("[SideTable] 存活清單不可用或為空，跳過本次髒資料清理（保留側表 " + _entries.Count + " 筆）");
                return 0;
            }
            var deadIds = new List<long>();
            foreach (KeyValuePair<long, CultivatorData> kv in _entries)
            {
                if (!alive.Contains(kv.Key))
                {
                    deadIds.Add(kv.Key);
                }
            }
            for (int i = 0; i < deadIds.Count; i++)
            {
                _entries.Remove(deadIds[i]);
            }
            return deadIds.Count;
        }

        private static int CountAlive(MapBox pWorld)
        {
            try
            {
                if (pWorld != null && pWorld.units != null && pWorld.units.units_only_alive != null)
                {
                    return pWorld.units.units_only_alive.Count;
                }
            }
            catch { }
            return -1;
        }

        /// <summary>收集存活 actorId；清單不存在或讀取失敗時回 null（呼叫端據此跳過清理，不可視為全部死亡）。</summary>
        private static HashSet<long> CollectAliveIds(MapBox pWorld)
        {
            try
            {
                if (pWorld == null || pWorld.units == null || pWorld.units.units_only_alive == null)
                {
                    return null;
                }
                var alive = new HashSet<long>();
                var list = pWorld.units.units_only_alive;
                for (int i = 0; i < list.Count; i++)
                {
                    Actor a = list[i];
                    if (a != null && a.data != null)
                    {
                        alive.Add(a.data.id);
                    }
                }
                return alive;
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[SideTable] CollectAliveIds 例外：" + e.Message);
                return null;
            }
        }

        // ------------------------------------------------------------------
        // 查詢 / 新增 / 修改
        // ------------------------------------------------------------------

        public static CultivatorData Find(Actor pActor)
        {
            if (pActor == null || pActor.data == null)
            {
                return null;
            }
            if (!EnsureWorld())
            {
                return null;
            }
            CultivatorData data;
            _entries.TryGetValue(pActor.data.id, out data);
            return data;
        }

        public static CultivatorData FindById(long pActorId)
        {
            if (pActorId <= 0 || !EnsureWorld())
            {
                return null;
            }
            CultivatorData data;
            _entries.TryGetValue(pActorId, out data);
            return data;
        }

        /// <summary>
        /// P1b：不觸發 EnsureWorld 的快速查詢（呼叫端已確保世界對齊，例如每日批次迴圈）。
        /// </summary>
        public static CultivatorData FindCached(long pActorId)
        {
            if (pActorId <= 0)
            {
                return null;
            }
            CultivatorData data;
            _entries.TryGetValue(pActorId, out data);
            return data;
        }

        /// <summary>取得（沒有就建立一筆預設：凡人、無靈根、修為 0）並存檔。</summary>
        public static CultivatorData GetOrCreate(Actor pActor)
        {
            return GetOrCreateInternal(pActor, true);
        }

        /// <summary>取得／建立側表資料但不立刻整表寫回（P1b 每日批次用；由呼叫端統一 Flush）。</summary>
        public static CultivatorData GetOrCreateDeferred(Actor pActor)
        {
            return GetOrCreateInternal(pActor, false);
        }

        private static CultivatorData GetOrCreateInternal(Actor pActor, bool pFlush)
        {
            if (pActor == null || pActor.data == null || pActor.data.id <= 0)
            {
                return null;
            }
            if (!EnsureWorld())
            {
                return null;
            }
            long id = pActor.data.id;
            CultivatorData data;
            if (_entries.TryGetValue(id, out data))
            {
                data.actorRef = pActor;
                return data;
            }
            data = new CultivatorData();
            data.actorId = id;
            data.actorRef = pActor;
            data.rootId = "";
            data.rootTier = (int)RootTier.None;
            data.elementMask = 0;
            data.realmId = Keys.RealmMortal;
            data.realmRef = RealmTable.Get(RealmTable.MortalIndex);
            data.rootSpeedCache = 0f;
            data.cultivation = 0.0;
            data.breakthroughBonus = 0f;
            data.pillsTaken = 0;
            data.qiDeviationDays = 0;
            data.artifactMask = 0;
            data.ascended = false;
            data.masterActorId = 0;
            data.sectJoinDay = 0;
            data.guaranteedBreakthrough = false;
            _entries[id] = data;
            if (pFlush)
            {
                FlushAuto("create");
            }
            return data;
        }

        /// <summary>寫入靈根欄位並存檔。</summary>
        public static void SetRoot(CultivatorData pData, RootRoll pRoll)
        {
            SetRootDeferred(pData, pRoll);
            FlushAuto("set-root");
        }

        /// <summary>寫入靈根欄位但不立刻寫回（批次由呼叫端 Flush）。</summary>
        public static void SetRootDeferred(CultivatorData pData, RootRoll pRoll)
        {
            if (pData == null)
            {
                return;
            }
            pData.rootId = pRoll.HasRoot ? pRoll.RootId : "";
            pData.rootTier = (int)pRoll.Tier;
            pData.elementMask = pRoll.HasRoot ? pRoll.ElementMask : 0;
            pData.rootSpeedCache = pRoll.HasRoot ? pRoll.SpeedMultiplier : 0f;
        }

        /// <summary>加減修為（不會低於 0）並存檔。</summary>
        public static void AddCultivation(CultivatorData pData, double pDelta)
        {
            if (AddCultivationDeferred(pData, pDelta))
            {
                FlushAuto("add-cultivation");
            }
        }

        /// <summary>加減修為但不立刻寫回；回傳是否有變動。</summary>
        public static bool AddCultivationDeferred(CultivatorData pData, double pDelta)
        {
            if (pData == null)
            {
                return false;
            }
            double prev = pData.cultivation;
            double next = prev + pDelta;
            if (double.IsNaN(next) || double.IsInfinity(next) || next < 0.0)
            {
                next = 0.0;
            }
            else if (next > 1e15)
            {
                next = 1e15;
            }
            pData.cultivation = next;
            return Math.Abs(next - prev) > 1e-9;
        }

        /// <summary>設定境界與修為並存檔（P1a 測試推進用；P1b 的突破系統會走同一條路）。</summary>
        public static void SetRealmAndCultivation(CultivatorData pData, int pRealmIndex, double pCultivation)
        {
            if (pData == null)
            {
                return;
            }
            pData.realmId = RealmTable.Get(pRealmIndex).Id;
            pData.realmRef = RealmTable.Get(pRealmIndex);
            double cult = pCultivation;
            if (double.IsNaN(cult) || double.IsInfinity(cult) || cult < 0.0)
            {
                cult = 0.0;
            }
            else if (cult > 1e15)
            {
                cult = 1e15;
            }
            pData.cultivation = cult;
            FlushAuto("set-realm");
        }

        // ------------------------------------------------------------------
        // 死亡清理
        // ------------------------------------------------------------------

        /// <summary>Actor.die Postfix：修士死亡即時刪除側表該筆（非修士不影響）。</summary>
        public static void OnActorDied(Actor pActor)
        {
            if (pActor == null || pActor.data == null)
            {
                return;
            }
            long id = pActor.data.id;
            if (id <= 0)
            {
                return;
            }
            if (!EnsureWorld())
            {
                return;
            }
            CultivatorData dying = null;
            if (!_entries.TryGetValue(id, out dying))
            {
                return;
            }
            // P2：修士死亡 → 一部分修為化為靈氣回歸所在格（靈氣循環）
            QiMapSystem.OnCultivatorDied(pActor, dying);
            _entries.Remove(id);
            _deathRemovedTotal++;
            _deathLogs++;
            Flush("death");
            if (_deathLogs <= 10 || (_deathLogs % 100) == 0)
            {
                ModClass.LogInfo("[SideTable] 死亡清理 actorId=" + id + " 累計清理=" + _deathRemovedTotal +
                    " 剩餘筆數=" + _entries.Count);
            }
        }

        // ------------------------------------------------------------------
        // 寫回存檔
        // ------------------------------------------------------------------

        /// <summary>整表寫回 MapStats.custom_data（write-through）。</summary>
        public static void Flush(string pReason)
        {
            try
            {
                MapBox world = MapBox.instance;
                if (world == null || world.map_stats == null || world.map_stats.custom_data == null)
                {
                    return;
                }
                if (SaveSystem.SaveTable(world, _entries.Values))
                {
                    _flushCount++;
                }
                else
                {
                    ModClass.LogWarning("[SideTable] 寫回存檔失敗（reason=" + pReason + "，筆數=" + _entries.Count + "）");
                }
            }
            catch (Exception e)
            {
                ModClass.LogError("[SideTable] Flush 例外（reason=" + pReason + "）：" + e);
            }
        }

        /// <summary>2-3 效能：小表（正常遊玩 ≤256 名修士）逐事件即時寫回；大表改用每日批次結束的 30 日週期寫回，
        /// 突破／建檔不再逐筆整表 JSON 序列化。死亡仍立即 Flush 以免殘留。</summary>
        private static void FlushAuto(string pReason)
        {
            if (_entries.Count <= 256)
            {
                Flush(pReason);
            }
        }

        /// <summary>除錯用摘要（不觸發世界對齊以外的副作用）。</summary>
        public static string DebugSummary()
        {
            return "uid=" + _worldUid + " 筆數=" + _entries.Count + " 死亡清理累計=" + _deathRemovedTotal + " 寫回次數=" + _flushCount;
        }
    }
}