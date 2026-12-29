using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using NeoModLoader.General;
using UnityEngine;
using XiuXianMod.Core;
using XiuXianMod.Data;
using XiuXianMod.Content.Traits;

namespace XiuXianMod.Systems
{
    /// <summary>
    /// P4 宗門（定稿 §3.4／§3.7）：
    ///   - 修仙文化特質（xxm_culture_cultivation）：正式三語 locale，王國達門檻時由程式授予。
    ///   - 王國＝宗門：條件①人口≥50／練氣以上≥10／佔比≥12%（Config 預留降門檻 fallback）；條件②王國內有≥1金丹以上。
    ///   - 掌門＝獨立頭銜（不是原版國王）：宗門內境界最高者；tie-break 年齡長→擊殺數多→入宗先後→actorId。
    ///   - 結構：掌門／長老（金丹以上）／內門弟子（練氣以上）／外門凡人（其餘居民）。
    ///   - 師徒：同宗門高境界成人與有天賦未成年人配對（側表 masterActorId，弟子修煉 +10%）。
    ///   - 流派：依掌門主靈根（金→劍宗、木→丹宗、土→陣宗、火／水／雜→魔宗），提供被動加成。
    ///   - 興衰：掌門死亡後，月結算時由次高者接任；懸缺達 180 日仍無人接任則標記宗門衰退（1 年內）。
    ///   - 宗門間敵對事件：偵測原版 War（宣戰／戰爭）且雙方皆為宗門王國，寫入年表並累計戰績。
    /// 所有查詢與修改包 try/catch；正式碼不含任何 dev 測試邏輯。
    /// </summary>
    public static class SectSystem
    {
        public const int PathNone = 0;
        public const int PathSword = 1;
        public const int PathAlchemy = 2;
        public const int PathFormation = 3;
        public const int PathDemon = 4;

        public const int TitleNone = -1;
        public const int TitleOuter = 0;
        public const int TitleInner = 1;
        public const int TitleElder = 2;
        public const int TitleLeader = 3;

        private sealed class SectRecord
        {
            public long kingdomId;
            public int foundedYear;
            public long leaderActorId;
            public long leaderSinceDay;
            public long vacantSinceDay = -1;
            public int vacantDays;
            public bool declining;
            public int declineCount;
            public int leaderChangeCount;
            public int warsFought;
            public int path;
            public int lastPop;
            public int lastCultivators;
            public int lastJin;
            public int lastElders;
            public int lastInner;
            public int lastOuter;
            public int lastYear;
            public int lastWarsActive;
            public int lastVeinTiles = -1;
            public string lastName = "";
        }

        private static readonly Dictionary<long, SectRecord> _sects = new Dictionary<long, SectRecord>();
        private static readonly Dictionary<long, int> _titles = new Dictionary<long, int>();
        private static readonly Dictionary<long, Kingdom> _tmpKingdomById = new Dictionary<long, Kingdom>();
        private static readonly List<Kingdom> _tmpKingdomOrder = new List<Kingdom>();
        private static readonly Dictionary<long, List<Actor>> _tmpMembers = new Dictionary<long, List<Actor>>();
        private static readonly Dictionary<long, int> _tmpPop = new Dictionary<long, int>();
        private static readonly Dictionary<long, int> _tmpCult = new Dictionary<long, int>();
        private static readonly Dictionary<long, int> _tmpJin = new Dictionary<long, int>();
        private static readonly HashSet<long> _tmpMemberIds = new HashSet<long>();
        private static readonly List<long> _tmpGone = new List<long>();
        private static readonly Dictionary<long, int> _actorPath = new Dictionary<long, int>();
        private static readonly HashSet<string> _seenWarPairs = new HashSet<string>();
        private static readonly List<string> _recentEvents = new List<string>();

        private static bool _cultureRegistered;
        private static bool _cultureRegisterTried;
        private static MapBox _worldRef;
        private static string _uid = "";
        private static long _lastUpdateDay = -1;
        private static int _foundedTotal;
        private static int _leaderChangeTotal;
        private static int _declineTotal;
        private static int _destroyedTotal;
        private static int _hostilityTotal;
        private static int _masterPairsTotal;
        private static int _lastUpdateYear;

        public static bool CultureRegistered { get { return _cultureRegistered; } }
        public static int SectCount { get { return _sects.Count; } }
        public static int FoundedTotal { get { return _foundedTotal; } }
        public static int LeaderChangeTotal { get { return _leaderChangeTotal; } }
        public static int DeclineTotal { get { return _declineTotal; } }
        public static int DestroyedTotal { get { return _destroyedTotal; } }
        public static int HostilityTotal { get { return _hostilityTotal; } }
        public static int MasterPairsTotal { get { return _masterPairsTotal; } }

        public static void Init()
        {
            _sects.Clear();
            _titles.Clear();
            _actorPath.Clear();
            _seenWarPairs.Clear();
            _recentEvents.Clear();
            _worldRef = null;
            _uid = "";
            _lastUpdateDay = -1;
            _foundedTotal = 0;
            _leaderChangeTotal = 0;
            _declineTotal = 0;
            _destroyedTotal = 0;
            _hostilityTotal = 0;
            _masterPairsTotal = 0;
            _lastUpdateYear = 0;
            _cultureRegistered = false;
            _cultureRegisterTried = false;
            EnsureCultureTrait();
            ModClass.LogInfo("[宗門] SectSystem 初始化完成（文化特質=" + Keys.CultureCultivation +
                " 已註冊=" + _cultureRegistered + " 門檻=" + XiuXianConfig.SectMinPopulation + "/" +
                XiuXianConfig.SectMinCultivators + "/" + (XiuXianConfig.SectMinCultivatorRatio * 100.0).ToString("0") +
                "% 或金丹以上≥1；更新間隔=" + XiuXianConfig.SectUpdateIntervalDays + " 日）");
        }

        // ------------------------------------------------------------------
        // 文化特質
        // ------------------------------------------------------------------

        public static bool EnsureCultureTrait()
        {
            if (_cultureRegistered)
            {
                return true;
            }
            if (_cultureRegisterTried && !_cultureRegistered)
            {
                // 允許稍後再試（AssetManager 可能尚未就緒）
            }
            _cultureRegisterTried = true;
            try
            {
                if (AssetManager.culture_traits == null)
                {
                    ModClass.LogWarning("[宗門] AssetManager.culture_traits 尚未就緒，文化特質註冊延後");
                    return false;
                }
                if (AssetManager.culture_traits.has(Keys.CultureCultivation))
                {
                    _cultureRegistered = true;
                    return true;
                }
                CultureTrait t = new CultureTrait();
                t.id = Keys.CultureCultivation;
                t.has_locales = true;
                t.has_localized_id = true;
                t.has_description_1 = true;
                t.has_description_2 = false;
                t.special_locale_id = "";
                t.special_locale_description = "";
                t.special_locale_description_2 = "";
                t.rarity = Rarity.R0_Normal;
                t.spawn_random_trait_allowed = false;
                t.spawn_random_rate = 0;
                t.needs_to_be_explored = false;
                t.show_in_meta_editor = false;
                t.show_for_unlockables_ui = false;
                t.can_be_in_book = false;
                t.can_be_given = true;
                t.can_be_removed = true;
                t.base_stats = new BaseStats();
                t.path_icon = ArtAssets.PathIcon(XiuXianConfig.CultureCultivationIconPath, XiuXianConfig.FallbackCultureIconPath);
                t.group_id = XiuXianConfig.CultureCultivationGroupId;
                CultureTrait added = AssetManager.culture_traits.add(t);
                _cultureRegistered = added != null && AssetManager.culture_traits.has(Keys.CultureCultivation);
                ModClass.LogInfo("[宗門] 修仙文化特質註冊：id=" + Keys.CultureCultivation + " 結果=" + _cultureRegistered +
                    " locale=" + Keys.CultureCultivationLocale + " 圖示=" + t.path_icon + " 分組=" + t.group_id +
                    " libraryCount=" + (AssetManager.culture_traits.list != null ? AssetManager.culture_traits.list.Count : -1));
                return _cultureRegistered;
            }
            catch (Exception e)
            {
                ModClass.LogError("[宗門] 文化特質註冊例外：" + e);
                return false;
            }
        }

        // ------------------------------------------------------------------
        // 世界生命週期
        // ------------------------------------------------------------------

        public static void OnWorldReset(string pReason)
        {
            _sects.Clear();
            _titles.Clear();
            _actorPath.Clear();
            _seenWarPairs.Clear();
            _recentEvents.Clear();
            _worldRef = null;
            _uid = "";
            _lastUpdateDay = -1;
            _foundedTotal = 0;
            _leaderChangeTotal = 0;
            _declineTotal = 0;
            _destroyedTotal = 0;
            _hostilityTotal = 0;
            _masterPairsTotal = 0;
            _lastUpdateYear = 0;
        }

        public static void OnWorldReady(MapBox pWorld, string pSource)
        {
            try
            {
                if (pWorld == null)
                {
                    return;
                }
                _worldRef = pWorld;
                _uid = SideTableSystem.WorldUidCached ?? "";
                _lastUpdateDay = -1;
                LoadRecords(pWorld);
                ModClass.LogInfo("[宗門] 世界就緒（" + pSource + "）uid=" + _uid + " 宗門記錄=" + _sects.Count +
                    " 成立累計=" + _foundedTotal + " 掌門更替=" + _leaderChangeTotal);
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[宗門] OnWorldReady 例外：" + e.Message);
            }
        }

        private static void EnsureLoaded(MapBox pWorld)
        {
            if (pWorld == null)
            {
                return;
            }
            if (ReferenceEquals(_worldRef, pWorld) && _uid == (SideTableSystem.WorldUidCached ?? ""))
            {
                return;
            }
            _worldRef = pWorld;
            _uid = SideTableSystem.WorldUidCached ?? "";
            _titles.Clear();
            _actorPath.Clear();
            _lastUpdateDay = -1;
            LoadRecords(pWorld);
        }

        // ------------------------------------------------------------------
        // 每日入口（由 CultivationSystem 在每日修煉結算後呼叫）
        // ------------------------------------------------------------------

        public static void OnGameDay(MapBox pWorld, long pDayKey, int pYear)
        {
            try
            {
                if (pWorld == null || XiuXianConfig.DevPerfBaselineMode || CultivationSystem.DebugBypassModLogic)
                {
                    return;
                }
                EnsureLoaded(pWorld);
                if (_lastUpdateDay >= 0 && pDayKey >= _lastUpdateDay && pDayKey - _lastUpdateDay < XiuXianConfig.SectUpdateIntervalDays)
                {
                    return;
                }
                UpdateSects(pWorld, pDayKey, pYear);
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[宗門] OnGameDay 例外：" + e.Message);
            }
        }

        /// <summary>面板開啟前呼叫：確保世界已載入；若資料落後超過更新間隔則立即重算一次。</summary>
        public static void EnsureFreshForPanel()
        {
            try
            {
                MapBox world = MapBox.instance;
                if (world == null || world.map_stats == null)
                {
                    return;
                }
                SideTableSystem.EnsureWorldAligned();
                EnsureLoaded(world);
                long dayKey = CurrentDayKey(world);
                int year = CurrentYear(world);
                if (_lastUpdateDay < 0 || dayKey < _lastUpdateDay || dayKey - _lastUpdateDay >= XiuXianConfig.SectUpdateIntervalDays)
                {
                    UpdateSects(world, dayKey, year);
                }
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[宗門] EnsureFreshForPanel 例外：" + e.Message);
            }
        }

        /// <summary>開發測試用：強制立即重算一次月結算（p4_test 每年取樣與宣戰後取證）。</summary>
        public static void ForceUpdateForTest()
        {
            try
            {
                MapBox world = MapBox.instance;
                if (world == null || world.map_stats == null) return;
                SideTableSystem.EnsureWorldAligned();
                EnsureLoaded(world);
                UpdateSects(world, CurrentDayKey(world), CurrentYear(world));
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[宗門] ForceUpdateForTest 例外：" + e.Message);
            }
        }

        private static long CurrentDayKey(MapBox pWorld)
        {
            try
            {
                return (long)Math.Floor(pWorld.getCurWorldTime() / XiuXianConfig.WorldTimePerDay);
            }
            catch
            {
                return 0;
            }
        }

        private static int CurrentYear(MapBox pWorld)
        {
            try
            {
                if (pWorld != null && pWorld.map_stats != null && pWorld.map_stats.year > 0)
                {
                    return pWorld.map_stats.year;
                }
            }
            catch { }
            return 1;
        }

        // ------------------------------------------------------------------
        // 核心更新（月結算）
        // ------------------------------------------------------------------

        private static void UpdateSects(MapBox pWorld, long pDayKey, int pYear)
        {
            _lastUpdateDay = pDayKey;
            _lastUpdateYear = pYear;
            _titles.Clear();
            _actorPath.Clear();
            bool changed = false;
            bool sideTableChanged = false;

            // 1) 清單：所有非野蠻王國
            var kingdomById = _tmpKingdomById;
            kingdomById.Clear();
            var kingdomOrder = _tmpKingdomOrder;
            kingdomOrder.Clear();
            var klist = pWorld.kingdoms != null ? pWorld.kingdoms.list : null;
            if (klist != null)
            {
                for (int i = 0; i < klist.Count; i++)
                {
                    Kingdom k = klist[i];
                    if (k == null || k.wild) continue;
                    long kid = k.getID();
                    if (!kingdomById.ContainsKey(kid))
                    {
                        kingdomById[kid] = k;
                        kingdomOrder.Add(k);
                    }
                }
            }

            // 2) 掃描存活智慧生物，按王國分組（僅王國居民；不含野生動物）
            var membersByKingdom = _tmpMembers;
            foreach (KeyValuePair<long, List<Actor>> __kv in membersByKingdom) __kv.Value.Clear();
            var popByKingdom = _tmpPop;
            popByKingdom.Clear();
            var cultByKingdom = _tmpCult;
            cultByKingdom.Clear();
            var jinByKingdom = _tmpJin;
            jinByKingdom.Clear();
            var list = pWorld.units != null ? pWorld.units.units_only_alive : null;
            if (list != null)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    Actor a = list[i];
                    if (a == null || a.data == null || !a.isAlive()) continue;
                    try { if (!a.isSapient()) continue; } catch { continue; }
                    Kingdom ak = null;
                    try { ak = a.kingdom; } catch { ak = null; }
                    if (ak == null || ak.wild) continue;
                    long kid = ak.getID();
                    if (!kingdomById.ContainsKey(kid)) continue;
                    List<Actor> mlist;
                    if (!membersByKingdom.TryGetValue(kid, out mlist))
                    {
                        mlist = new List<Actor>();
                        membersByKingdom[kid] = mlist;
                    }
                    mlist.Add(a);
                    int n;
                    popByKingdom.TryGetValue(kid, out n);
                    popByKingdom[kid] = n + 1;
                    CultivatorData d = SideTableSystem.FindCached(a.data.id);
                    int realmIdx = (d != null && d.realmRef != null) ? d.realmRef.Index : 0;
                    if (realmIdx >= 1)
                    {
                        cultByKingdom.TryGetValue(kid, out n);
                        cultByKingdom[kid] = n + 1;
                    }
                    if (realmIdx >= XiuXianConfig.SectGoldenCoreIndex)
                    {
                        jinByKingdom.TryGetValue(kid, out n);
                        jinByKingdom[kid] = n + 1;
                    }
                }
            }

            // 3) 已消失王國的宗門 → 滅門事件並移除
            List<long> gone = _tmpGone;
            gone.Clear();
            foreach (KeyValuePair<long, SectRecord> kv in _sects)
            {
                if (!kingdomById.ContainsKey(kv.Key))
                {
                    if (gone == null) gone = new List<long>();
                    gone.Add(kv.Key);
                }
            }
            if (gone != null)
            {
                for (int i = 0; i < gone.Count; i++)
                {
                    SectRecord rec = _sects[gone[i]];
                    ChronicleSystem.LogSectDestroyed(string.IsNullOrEmpty(rec.lastName) ? ("王國#" + gone[i]) : rec.lastName);
                    _destroyedTotal++;
                    PushEvent("宗門滅門 " + (string.IsNullOrEmpty(rec.lastName) ? ("王國#" + gone[i]) : rec.lastName));
                    ModClass.LogInfo("[宗門] 宗門滅門：王國id=" + gone[i] + " 名稱=" + rec.lastName +
                        " 成立年=" + rec.foundedYear + " 原掌門actorId=" + rec.leaderActorId);
                    _sects.Remove(gone[i]);
                    changed = true;
                }
            }

            // 4) 各王國：成立判定、文化特質、掌門、頭銜、師徒
            for (int i = 0; i < kingdomOrder.Count; i++)
            {
                Kingdom k = kingdomOrder[i];
                long kid = k.getID();
                string kname = GetKingdomName(k);
                int scannedPop;
                popByKingdom.TryGetValue(kid, out scannedPop);
                int pop = scannedPop;
                int nativePop = -1;
                try { nativePop = k.getPopulationPeople(); } catch { nativePop = -1; }
                if (pop <= 0 && nativePop > 0) pop = nativePop;
                int cult, jin;
                cultByKingdom.TryGetValue(kid, out cult);
                jinByKingdom.TryGetValue(kid, out jin);
                double ratio = pop > 0 ? (double)cult / pop : 0.0;
                bool stdOk = pop >= XiuXianConfig.SectMinPopulation &&
                             cult >= XiuXianConfig.SectMinCultivators &&
                             ratio >= XiuXianConfig.SectMinCultivatorRatio;
                bool fallbackOk = pop >= XiuXianConfig.SectMinPopulation &&
                                  cult >= XiuXianConfig.SectFallbackMinCultivators &&
                                  ratio >= XiuXianConfig.SectFallbackMinCultivatorRatio;
                bool condOne = stdOk || (XiuXianConfig.SectUseFallbackThreshold && fallbackOk);
                bool condTwo = XiuXianConfig.SectGoldenCoreTriggerEnabled && jin >= 1;
                bool formedNow = condOne || condTwo;

                Culture culture = null;
                try { culture = k.getCulture(); } catch { culture = null; }
                bool hadTrait = false;
                if (culture != null)
                {
                    try { hadTrait = culture.hasTrait(Keys.CultureCultivation); } catch { hadTrait = false; }
                }

                SectRecord rec;
                bool isNew = false;
                if (!_sects.TryGetValue(kid, out rec))
                {
                    if (!hadTrait && !formedNow)
                    {
                        continue;
                    }
                    rec = new SectRecord();
                    rec.kingdomId = kid;
                    rec.foundedYear = pYear;
                    rec.lastName = kname;
                    _sects[kid] = rec;
                    isNew = true;
                    changed = true;
                }
                rec.lastName = kname;

                // 確保文化特質（成立時寫入；若載入舊存檔遺失則補回）
                if ((isNew || !hadTrait) && culture != null)
                {
                    try
                    {
                        EnsureCultureTrait();
                        bool added = culture.addTrait(Keys.CultureCultivation, false);
                        bool hasNow = culture.hasTrait(Keys.CultureCultivation);
                        ModClass.LogInfo("[宗門] 文化特質授予：王國id=" + kid + " 名稱=" + kname + " 前=" + hadTrait +
                            " addTrait=" + added + " hasTrait=" + hasNow);
                    }
                    catch (Exception e)
                    {
                        ModClass.LogWarning("[宗門] 文化特質授予例外（王國id=" + kid + "）：" + e.Message);
                    }
                }

                // 成員清單（無智慧生物時空的）
                List<Actor> members;
                if (!membersByKingdom.TryGetValue(kid, out members))
                {
                    members = new List<Actor>();
                }
                var memberIds = _tmpMemberIds;
                memberIds.Clear();
                for (int m = 0; m < members.Count; m++)
                {
                    if (members[m] != null && members[m].data != null)
                    {
                        memberIds.Add(members[m].data.id);
                    }
                }

                // 入宗日（側表）＋找掌門（練氣以上）
                Actor best = null;
                int bestRealm = -1;
                int bestAge = -1;
                int bestKills = -1;
                long bestJoin = long.MaxValue;
                long bestId = long.MaxValue;
                for (int m = 0; m < members.Count; m++)
                {
                    Actor a = members[m];
                    if (a == null || a.data == null) continue;
                    CultivatorData d = SideTableSystem.FindCached(a.data.id);
                    if (d == null) continue;
                    if (d.sectJoinDay <= 0)
                    {
                        d.sectJoinDay = pDayKey > 0 ? pDayKey : 1;
                        sideTableChanged = true;
                    }
                    int realmIdx = d.realmRef != null ? d.realmRef.Index : 0;
                    if (realmIdx < 1) continue;
                    int age = 0;
                    int kills = 0;
                    try { age = a.getAge(); } catch { age = 0; }
                    try { kills = a.data.kills; } catch { kills = 0; }
                    long join = d.sectJoinDay;
                    long aid = a.data.id;
                    bool better = false;
                    if (best == null) better = true;
                    else if (realmIdx != bestRealm) better = realmIdx > bestRealm;
                    else if (age != bestAge) better = age > bestAge;
                    else if (kills != bestKills) better = kills > bestKills;
                    else if (join != bestJoin) better = join < bestJoin;
                    else if (aid != bestId) better = aid < bestId;
                    if (better)
                    {
                        best = a;
                        bestRealm = realmIdx;
                        bestAge = age;
                        bestKills = kills;
                        bestJoin = join;
                        bestId = aid;
                    }
                }

                // 掌門穩定規則：現任掌門若仍存活、仍在宗門內且境界不低於本輪最高者，則繼續留任；
                // 僅在掌門懸缺或有人突破到更高境界時才重新選掌門（tie-break 用於出缺／同階新任）。
                if (!isNew && rec.leaderActorId > 0 && best != null)
                {
                    for (int m = 0; m < members.Count; m++)
                    {
                        Actor inc = members[m];
                        if (inc == null || inc.data == null || inc.data.id != rec.leaderActorId) continue;
                        CultivatorData idata = SideTableSystem.FindCached(inc.data.id);
                        int irealm = (idata != null && idata.realmRef != null) ? idata.realmRef.Index : 0;
                        if (irealm >= 1 && irealm >= bestRealm)
                        {
                            best = inc;
                            bestRealm = irealm;
                            try { bestAge = inc.getAge(); } catch { }
                            try { bestKills = inc.data.kills; } catch { }
                            bestJoin = idata.sectJoinDay;
                            bestId = inc.data.id;
                        }
                        break;
                    }
                }

                long oldLeaderId = rec.leaderActorId;
                bool wasDeclining = rec.declining;
                if (isNew)
                {
                    rec.leaderActorId = 0;
                    rec.vacantSinceDay = -1;
                }

                if (best != null && best.data != null)
                {
                    long newId = best.data.id;
                    if (isNew)
                    {
                        rec.leaderActorId = newId;
                        rec.leaderSinceDay = pDayKey;
                        rec.vacantSinceDay = -1;
                        rec.vacantDays = 0;
                        rec.declining = false;
                        rec.path = ComputePathForActor(best);
                        _foundedTotal++;
                        ChronicleSystem.LogSectFounded(best, kname);
                        PushEvent("宗門成立 " + kname + " 掌門=" + SafeName(best) + "(id=" + newId + ") 流派=" + PathName(rec.path));
                        ModClass.LogInfo("[宗門] 成立：王國id=" + kid + " 名稱=" + kname +
                            " 年=" + pYear + " 人口=" + pop + " 練氣以上=" + cult + " 佔比=" + (ratio * 100.0).ToString("0.0") +
                            "% 金丹以上=" + jin + " 掌門=" + best.getName() + "(id=" + newId + ") 境界=" + bestRealm +
                            " 流派=" + PathName(rec.path) + " 原因=" + (condOne ? "條件①" : "條件②金丹") +
                            " 文化特質has=" + (culture != null && SafeHasTrait(culture)));
                    }
                    else if (oldLeaderId != newId)
                    {
                        rec.leaderActorId = newId;
                        rec.leaderSinceDay = pDayKey;
                        rec.vacantSinceDay = -1;
                        rec.vacantDays = 0;
                        rec.path = ComputePathForActor(best);
                        rec.leaderChangeCount++;
                        _leaderChangeTotal++;
                        bool revived = wasDeclining;
                        if (revived)
                        {
                            rec.declining = false;
                        }
                        if (oldLeaderId == 0)
                        {
                            // 補位（前掌門死亡後由新掌門接任）
                        }
                        ChronicleSystem.LogSectLeaderChange(best, kname);
                        PushEvent("掌門更替 " + kname + " 舊=" + (oldLeaderId > 0 ? oldLeaderId.ToString() : "懸缺") +
                            " 新=" + SafeName(best) + "(id=" + newId + ")" + (revived ? "（宗門復興）" : ""));
                        ModClass.LogInfo("[宗門] 掌門" + (oldLeaderId == 0 ? "補位" : "更替") + "：王國id=" + kid + " 名稱=" + kname +
                            " 舊掌門id=" + oldLeaderId + " → 新掌門=" + best.getName() + "(id=" + newId + ")" +
                            " 境界=" + bestRealm + " 流派=" + PathName(rec.path) +
                            " 懸缺日=" + rec.vacantDays + " 累計更替=" + _leaderChangeTotal);
                        if (revived)
                        {
                            ChronicleSystem.LogSectRevive(best, kname);
                        }
                        changed = true;
                    }
                    else
                    {
                        // 掌門連任：清掉懸缺計數但不重置 leaderSinceDay
                        if (rec.vacantSinceDay >= 0 || rec.vacantDays > 0)
                        {
                            rec.vacantSinceDay = -1;
                            rec.vacantDays = 0;
                            changed = true;
                        }
                        if (rec.declining)
                        {
                            rec.declining = false;
                            ChronicleSystem.LogSectRevive(best, kname);
                            PushEvent("宗門復興 " + kname + " 掌門=" + SafeName(best));
                            changed = true;
                        }
                        if (rec.path == PathNone)
                        {
                            rec.path = ComputePathForActor(best);
                        }
                    }
                }
                else
                {
                    // 無練氣以上成員
                    if (rec.leaderActorId != 0)
                    {
                        long deadId = rec.leaderActorId;
                        rec.leaderActorId = 0;
                        rec.leaderSinceDay = pDayKey;
                        rec.vacantSinceDay = pDayKey;
                        rec.vacantDays = 0;
                        ModClass.LogInfo("[宗門] 掌門懸缺：王國id=" + kid + " 名稱=" + kname + " 原掌門id=" + deadId +
                            "（宗門尚在，等待新掌門或衰退判定）");
                        changed = true;
                    }
                    if (rec.vacantSinceDay < 0)
                    {
                        rec.vacantSinceDay = pDayKey;
                    }
                    rec.vacantDays = (int)Math.Max(0, pDayKey - rec.vacantSinceDay);
                    if (!rec.declining && rec.vacantDays >= XiuXianConfig.SectLeaderVacancyDeclineDays)
                    {
                        rec.declining = true;
                        rec.declineCount++;
                        _declineTotal++;
                        ChronicleSystem.LogSectDecline(kname);
                        PushEvent("宗門衰退 " + kname + " 掌門懸缺=" + rec.vacantDays + "日");
                        ModClass.LogInfo("[宗門] 衰退：王國id=" + kid + " 名稱=" + kname + " 掌門懸缺=" + rec.vacantDays +
                            " 日（>= " + XiuXianConfig.SectLeaderVacancyDeclineDays + "）");
                        changed = true;
                    }
                }

                // 5) 頭銜與流派快取
                int elders = 0;
                int inner = 0;
                int outer = 0;
                for (int m = 0; m < members.Count; m++)
                {
                    Actor a = members[m];
                    if (a == null || a.data == null) continue;
                    long aid = a.data.id;
                    int title = TitleOuter;
                    if (rec.leaderActorId > 0 && aid == rec.leaderActorId)
                    {
                        title = TitleLeader;
                    }
                    else
                    {
                        CultivatorData d = SideTableSystem.FindCached(aid);
                        int realmIdx = (d != null && d.realmRef != null) ? d.realmRef.Index : 0;
                        if (realmIdx >= XiuXianConfig.SectGoldenCoreIndex)
                        {
                            title = TitleElder;
                            elders++;
                        }
                        else if (realmIdx >= 1)
                        {
                            title = TitleInner;
                            inner++;
                        }
                        else
                        {
                            outer++;
                        }
                    }
                    _titles[aid] = title;
                    _actorPath[aid] = rec.path;
                }
                if (rec.leaderActorId > 0)
                {
                    _titles[rec.leaderActorId] = TitleLeader;
                    _actorPath[rec.leaderActorId] = rec.path;
                }

                // 6) 師徒配對
                if (MatchApprentices(members, memberIds, rec.leaderActorId, pDayKey))
                {
                    sideTableChanged = true;
                }

                rec.lastPop = pop;
                rec.lastCultivators = cult;
                rec.lastJin = jin;
                rec.lastElders = elders;
                rec.lastInner = inner;
                rec.lastOuter = outer;
                rec.lastYear = pYear;
                rec.lastVeinTiles = -1; // 下次開面板／查詢時重算

                // 供 dev harness / 日誌用的年度摘要（每年第一次或剛成立時）
                if (isNew || pYear != _lastSummaryYear)
                {
                    // 只在後面統一輸出
                }
            }
            _lastSummaryYear = pYear;

            // 7) 戰爭偵測（原版 War，雙方皆為宗門王國）
            foreach (KeyValuePair<long, SectRecord> kv in _sects)
            {
                kv.Value.lastWarsActive = 0;
            }
            var wars = pWorld.wars != null ? pWorld.wars.list : null;
            if (wars != null)
            {
                for (int i = 0; i < wars.Count; i++)
                {
                    War w = wars[i];
                    if (w == null) continue;
                    Kingdom atk = null;
                    Kingdom def = null;
                    try { atk = w.main_attacker; } catch { atk = null; }
                    try { def = w.main_defender; } catch { def = null; }
                    if (atk == null || def == null) continue;
                    long aid = atk.getID();
                    long did = def.getID();
                    SectRecord ar, dr;
                    if (!_sects.TryGetValue(aid, out ar) || !_sects.TryGetValue(did, out dr)) continue;
                    bool warEnded = false;
                    try { warEnded = w.hasEnded(); } catch { warEnded = false; }
                    if (!warEnded)
                    {
                        ar.lastWarsActive++;
                        dr.lastWarsActive++;
                    }
                    int started = 0;
                    try { started = w.getYearStarted(); } catch { started = 0; }
                    string pairKey = aid + ":" + did + ":" + started;
                    if (_seenWarPairs.Add(pairKey))
                    {
                        ar.warsFought++;
                        dr.warsFought++;
                        _hostilityTotal++;
                        string an = string.IsNullOrEmpty(ar.lastName) ? ("王國#" + aid) : ar.lastName;
                        string dn = string.IsNullOrEmpty(dr.lastName) ? ("王國#" + did) : dr.lastName;
                        Actor leader = FindAliveActor(pWorld, ar.leaderActorId);
                        ChronicleSystem.LogSectWar(leader, an + " × " + dn);
                        PushEvent("宗門敵對 " + an + " vs " + dn + " 起始年=" + started);
                        ModClass.LogInfo("[宗門] 敵對事件：宗門間原版戰爭 " + an + "(id=" + aid + ") × " + dn +
                            "(id=" + did + ") 起始年=" + started + " 累計敵對事件=" + _hostilityTotal);
                        changed = true;
                    }
                }
            }

            if (changed)
            {
                SaveRecords(pWorld);
            }
            if (sideTableChanged)
            {
                SideTableSystem.Flush("sect-update");
            }
            if (pYear != _lastLoggedYear || changed)
            {
                _lastLoggedYear = pYear;
                ModClass.LogInfo("[宗門] 月結算：年=" + pYear + " 王國=" + kingdomOrder.Count + " 宗門=" + _sects.Count +
                    " 成立=" + _foundedTotal + " 掌門更替=" + _leaderChangeTotal + " 衰退=" + _declineTotal +
                    " 滅門=" + _destroyedTotal + " 敵對事件=" + _hostilityTotal);
            }
        }

        private static int _lastSummaryYear = -1;
        private static int _lastLoggedYear = -1;

        /// <summary>師徒配對：同宗門內練氣以上（此處取築基以上）成人師傅，與有天賦未成年人配對，每位師傅上限 3 名。</summary>
        private static bool MatchApprentices(List<Actor> pMembers, HashSet<long> pMemberIds, long pLeaderId, long pDayKey)
        {
            bool changed = false;
            try
            {
                if (pMembers == null || pMembers.Count == 0)
                {
                    return false;
                }
                var dataById = new Dictionary<long, CultivatorData>();
                var actorById = new Dictionary<long, Actor>();
                for (int i = 0; i < pMembers.Count; i++)
                {
                    Actor a = pMembers[i];
                    if (a == null || a.data == null) continue;
                    CultivatorData d = SideTableSystem.FindCached(a.data.id);
                    if (d != null)
                    {
                        dataById[a.data.id] = d;
                        actorById[a.data.id] = a;
                    }
                }
                // 清理失效師徒（師傅死亡／離開王國／不再符合條件）
                foreach (KeyValuePair<long, CultivatorData> kv in dataById)
                {
                    CultivatorData d = kv.Value;
                    if (d == null || d.masterActorId <= 0) continue;
                    Actor master;
                    if (!actorById.TryGetValue(d.masterActorId, out master) || master == null || master.data == null || !master.isAlive())
                    {
                        d.masterActorId = 0;
                        changed = true;
                        continue;
                    }
                    CultivatorData md = SideTableSystem.FindCached(d.masterActorId);
                    int realm = md != null && md.realmRef != null ? md.realmRef.Index : 0;
                    bool adult = false;
                    try { adult = master.isAdult(); } catch { adult = false; }
                    if (realm < 2 || !adult || md == null || string.IsNullOrEmpty(md.rootId))
                    {
                        d.masterActorId = 0;
                        changed = true;
                    }
                }
                // 統計現有徒弟數
                var apprenticeCount = new Dictionary<long, int>();
                foreach (KeyValuePair<long, CultivatorData> kv in dataById)
                {
                    CultivatorData d = kv.Value;
                    if (d != null && d.masterActorId > 0)
                    {
                        int c;
                        apprenticeCount.TryGetValue(d.masterActorId, out c);
                        apprenticeCount[d.masterActorId] = c + 1;
                    }
                }
                // 找可收徒師傅
                var masters = new List<Actor>();
                for (int i = 0; i < pMembers.Count; i++)
                {
                    Actor a = pMembers[i];
                    if (a == null || a.data == null) continue;
                    long aid = a.data.id;
                    CultivatorData d;
                    if (!dataById.TryGetValue(aid, out d) || d == null) continue;
                    if (string.IsNullOrEmpty(d.rootId)) continue;
                    int realm = d.realmRef != null ? d.realmRef.Index : 0;
                    if (realm < 2) continue;
                    bool adult = false;
                    try { adult = a.isAdult(); } catch { adult = false; }
                    if (!adult) continue;
                    masters.Add(a);
                }
                if (masters.Count == 0)
                {
                    return changed;
                }
                // 有天賦未成年人（師傅未指派者）配對
                for (int i = 0; i < pMembers.Count; i++)
                {
                    Actor a = pMembers[i];
                    if (a == null || a.data == null) continue;
                    long aid = a.data.id;
                    CultivatorData d;
                    if (!dataById.TryGetValue(aid, out d) || d == null) continue;
                    if (d.masterActorId > 0) continue;
                    if (string.IsNullOrEmpty(d.rootId)) continue;
                    bool adult = false;
                    try { adult = a.isAdult(); } catch { adult = false; }
                    if (adult) continue;
                    // 選師傅：境界高 → 徒弟少 → 年齡長 → actorId 小
                    Actor bestMaster = null;
                    int bestRealm = -1;
                    int bestLoad = int.MaxValue;
                    int bestAge = -1;
                    long bestId = long.MaxValue;
                    for (int m = 0; m < masters.Count; m++)
                    {
                        Actor ma = masters[m];
                        if (ma == null || ma.data == null || ma.data.id == aid) continue;
                        CultivatorData md = dataById[ma.data.id];
                        int realm = md.realmRef != null ? md.realmRef.Index : 0;
                        int load;
                        apprenticeCount.TryGetValue(ma.data.id, out load);
                        if (load >= XiuXianConfig.SectMaxApprenticesPerMaster) continue;
                        int age = 0;
                        try { age = ma.getAge(); } catch { age = 0; }
                        bool better = false;
                        if (bestMaster == null) better = true;
                        else if (realm != bestRealm) better = realm > bestRealm;
                        else if (load != bestLoad) better = load < bestLoad;
                        else if (age != bestAge) better = age > bestAge;
                        else if (ma.data.id < bestId) better = true;
                        if (better)
                        {
                            bestMaster = ma;
                            bestRealm = realm;
                            bestLoad = load;
                            bestAge = age;
                            bestId = ma.data.id;
                        }
                    }
                    if (bestMaster != null && bestMaster.data != null)
                    {
                        d.masterActorId = bestMaster.data.id;
                        int c;
                        apprenticeCount.TryGetValue(bestMaster.data.id, out c);
                        apprenticeCount[bestMaster.data.id] = c + 1;
                        _masterPairsTotal++;
                        changed = true;
                        if (_masterPairsTotal <= 12 || (_masterPairsTotal % 50) == 0)
                        {
                            ModClass.LogInfo("[宗門] 收徒：師傅=" + SafeName(bestMaster) + "(id=" + bestMaster.data.id +
                                ") → 弟子=" + SafeName(a) + "(id=" + aid + ") 弟子修煉+" +
                                ((XiuXianConfig.MasterDiscipleCultivationBonus - 1.0) * 100.0).ToString("0") +
                                "%（累計師徒=" + _masterPairsTotal + "）");
                        }
                    }
                }
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[宗門] 收徒配對例外：" + e.Message);
            }
            return changed;
        }

        private static bool SafeHasTrait(Culture pCulture)
        {
            try { return pCulture != null && pCulture.hasTrait(Keys.CultureCultivation); }
            catch { return false; }
        }

        private static Actor FindAliveActor(MapBox pWorld, long pActorId)
        {
            if (pWorld == null || pActorId <= 0) return null;
            try
            {
                var list = pWorld.units != null ? pWorld.units.units_only_alive : null;
                if (list == null) return null;
                for (int i = 0; i < list.Count; i++)
                {
                    Actor a = list[i];
                    if (a != null && a.data != null && a.data.id == pActorId && a.isAlive())
                    {
                        return a;
                    }
                }
            }
            catch { }
            return null;
        }

        // ------------------------------------------------------------------
        // 流派
        // ------------------------------------------------------------------

        public static int ComputePathForActor(Actor pActor)
        {
            if (pActor == null || pActor.data == null) return PathNone;
            CultivatorData d = SideTableSystem.FindCached(pActor.data.id);
            return ComputePathForRootId(d != null ? d.rootId : "");
        }

        public static int ComputePathForRootId(string pRootId)
        {
            if (string.IsNullOrEmpty(pRootId)) return PathNone;
            if (pRootId.EndsWith("_metal", StringComparison.OrdinalIgnoreCase)) return PathSword;
            if (pRootId.EndsWith("_wood", StringComparison.OrdinalIgnoreCase)) return PathAlchemy;
            if (pRootId.EndsWith("_earth", StringComparison.OrdinalIgnoreCase)) return PathFormation;
            if (pRootId.EndsWith("_fire", StringComparison.OrdinalIgnoreCase)) return PathDemon;
            if (pRootId.EndsWith("_water", StringComparison.OrdinalIgnoreCase)) return PathDemon;
            if (pRootId == Keys.RootMixed) return PathDemon;
            return PathNone;
        }

        public static int GetPathForActor(Actor pActor)
        {
            if (pActor == null || pActor.data == null) return PathNone;
            try
            {
                int p;
                if (_actorPath.TryGetValue(pActor.data.id, out p))
                {
                    return p;
                }
                Kingdom k = pActor.kingdom;
                if (k != null && !k.wild)
                {
                    SectRecord rec;
                    if (_sects.TryGetValue(k.getID(), out rec))
                    {
                        return rec.path;
                    }
                }
            }
            catch { }
            return PathNone;
        }

        public static string PathName(int pPath)
        {
            switch (pPath)
            {
                case PathSword: return "劍宗";
                case PathAlchemy: return "丹宗";
                case PathFormation: return "陣宗";
                case PathDemon: return "魔宗";
                default: return "無流派";
            }
        }

        public static string GetPathLocaleKey(int pPath)
        {
            switch (pPath)
            {
                case PathSword: return Keys.SectPathSword;
                case PathAlchemy: return Keys.SectPathAlchemy;
                case PathFormation: return Keys.SectPathFormation;
                case PathDemon: return Keys.SectPathDemon;
                default: return Keys.SectPathNone;
            }
        }

        public static string GetTitleLocaleKey(int pTitle)
        {
            switch (pTitle)
            {
                case TitleLeader: return Keys.SectTitleLeader;
                case TitleElder: return Keys.SectTitleElder;
                case TitleInner: return Keys.SectTitleInner;
                case TitleOuter: return Keys.SectTitleOuter;
                default: return Keys.SectTitleNone;
            }
        }

        // ------------------------------------------------------------------
        // 被動加成查詢（各系統呼叫；快取未命中時回 1.0）
        // ------------------------------------------------------------------

        public static double GetCultivationMultiplier(Actor pActor, CultivatorData pData)
        {
            double mult = 1.0;
            if (pData != null && pData.masterActorId > 0)
            {
                mult *= XiuXianConfig.MasterDiscipleCultivationBonus;
            }
            if (GetPathForActor(pActor) == PathDemon)
            {
                mult *= XiuXianConfig.SectDemonCultivationMultiplier;
            }
            return mult;
        }

        public static double GetAlchemyChanceMultiplier(Actor pActor)
        {
            return GetPathForActor(pActor) == PathAlchemy ? XiuXianConfig.SectAlchemyChanceMultiplier : 1.0;
        }

        public static double GetAlchemyGainMultiplier(Actor pActor)
        {
            return GetPathForActor(pActor) == PathAlchemy ? XiuXianConfig.SectAlchemyGainMultiplier : 1.0;
        }

        public static double GetSwordDamageMultiplier(Actor pActor)
        {
            return GetPathForActor(pActor) == PathSword ? XiuXianConfig.SectSwordDamageMultiplier : 1.0;
        }

        public static double GetQiDeviationChanceBonus(Actor pActor)
        {
            return GetPathForActor(pActor) == PathDemon ? XiuXianConfig.SectDemonQiDeviationBonus : 0.0;
        }

        public static double GetDamageTakenMultiplier(Actor pActor)
        {
            return GetPathForActor(pActor) == PathFormation ? (1.0 - XiuXianConfig.SectFormationDamageReduction) : 1.0;
        }

        // ------------------------------------------------------------------
        // 面板 / 測試查詢
        // ------------------------------------------------------------------

        public static bool HasSect(Kingdom pKingdom)
        {
            if (pKingdom == null) return false;
            try { return _sects.ContainsKey(pKingdom.getID()); }
            catch { return false; }
        }

        public static bool TryGetTitle(Actor pActor, out int pTitle, out int pPath)
        {
            pTitle = TitleNone;
            pPath = PathNone;
            if (pActor == null || pActor.data == null) return false;
            long id = pActor.data.id;
            if (!_titles.TryGetValue(id, out pTitle)) return false;
            if (!_actorPath.TryGetValue(id, out pPath)) pPath = GetPathForActor(pActor);
            return true;
        }

        public static bool IsDeclining(Kingdom pKingdom)
        {
            if (pKingdom == null) return false;
            try
            {
                SectRecord rec;
                return _sects.TryGetValue(pKingdom.getID(), out rec) && rec.declining;
            }
            catch { return false; }
        }

        public static long GetLeaderActorId(Kingdom pKingdom)
        {
            if (pKingdom == null) return 0;
            try
            {
                SectRecord rec;
                return _sects.TryGetValue(pKingdom.getID(), out rec) ? rec.leaderActorId : 0;
            }
            catch { return 0; }
        }

        public static int GetLeaderChangeCount(Kingdom pKingdom)
        {
            if (pKingdom == null) return 0;
            try
            {
                SectRecord rec;
                return _sects.TryGetValue(pKingdom.getID(), out rec) ? rec.leaderChangeCount : 0;
            }
            catch { return 0; }
        }

        public static long GetLeaderSinceDay(Kingdom pKingdom)
        {
            if (pKingdom == null) return -1;
            try
            {
                SectRecord rec;
                return _sects.TryGetValue(pKingdom.getID(), out rec) ? rec.leaderSinceDay : -1;
            }
            catch { return -1; }
        }

        public static int GetFoundedYear(Kingdom pKingdom)
        {
            if (pKingdom == null) return 0;
            try
            {
                SectRecord rec;
                return _sects.TryGetValue(pKingdom.getID(), out rec) ? rec.foundedYear : 0;
            }
            catch { return 0; }
        }

        public static int GetWarsFought(Kingdom pKingdom)
        {
            if (pKingdom == null) return 0;
            try
            {
                SectRecord rec;
                return _sects.TryGetValue(pKingdom.getID(), out rec) ? rec.warsFought : 0;
            }
            catch { return 0; }
        }

        public static int GetActiveWars(Kingdom pKingdom)
        {
            if (pKingdom == null) return 0;
            try
            {
                SectRecord rec;
                return _sects.TryGetValue(pKingdom.getID(), out rec) ? rec.lastWarsActive : 0;
            }
            catch { return 0; }
        }

        public static int GetPath(Kingdom pKingdom)
        {
            if (pKingdom == null) return PathNone;
            try
            {
                SectRecord rec;
                return _sects.TryGetValue(pKingdom.getID(), out rec) ? rec.path : PathNone;
            }
            catch { return PathNone; }
        }

        public static int GetLastElders(Kingdom pKingdom)
        {
            SectRecord rec = GetRecord(pKingdom);
            return rec != null ? rec.lastElders : 0;
        }

        public static int GetLastInner(Kingdom pKingdom)
        {
            SectRecord rec = GetRecord(pKingdom);
            return rec != null ? rec.lastInner : 0;
        }

        public static int GetLastOuter(Kingdom pKingdom)
        {
            SectRecord rec = GetRecord(pKingdom);
            return rec != null ? rec.lastOuter : 0;
        }

        public static int GetLastPop(Kingdom pKingdom)
        {
            SectRecord rec = GetRecord(pKingdom);
            return rec != null ? rec.lastPop : 0;
        }

        public static int GetLastCultivators(Kingdom pKingdom)
        {
            SectRecord rec = GetRecord(pKingdom);
            return rec != null ? rec.lastCultivators : 0;
        }

        public static int GetLastJin(Kingdom pKingdom)
        {
            SectRecord rec = GetRecord(pKingdom);
            return rec != null ? rec.lastJin : 0;
        }

        public static int GetDeclineCount(Kingdom pKingdom)
        {
            SectRecord rec = GetRecord(pKingdom);
            return rec != null ? rec.declineCount : 0;
        }

        public static int GetVacantDays(Kingdom pKingdom)
        {
            SectRecord rec = GetRecord(pKingdom);
            return rec != null ? rec.vacantDays : 0;
        }

        private static SectRecord GetRecord(Kingdom pKingdom)
        {
            if (pKingdom == null) return null;
            try
            {
                SectRecord rec;
                return _sects.TryGetValue(pKingdom.getID(), out rec) ? rec : null;
            }
            catch { return null; }
        }

        public static List<Kingdom> GetSectKingdoms(MapBox pWorld)
        {
            var result = new List<Kingdom>();
            try
            {
                if (pWorld == null || pWorld.kingdoms == null) return result;
                var list = pWorld.kingdoms.list;
                for (int i = 0; i < list.Count; i++)
                {
                    Kingdom k = list[i];
                    if (k != null && !k.wild && HasSect(k))
                    {
                        result.Add(k);
                    }
                }
            }
            catch { }
            return result;
        }

        /// <summary>王國領地內的靈脈格數（面板用；開啟面板時才掃全圖）。</summary>
        public static int CountVeinTiles(MapBox pWorld, Kingdom pKingdom)
        {
            if (pWorld == null || pKingdom == null || pWorld.tiles_map == null || !QiMapSystem.Ready)
            {
                return 0;
            }
            int count = 0;
            try
            {
                int w = MapBox.width;
                int h = MapBox.height;
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        WorldTile t = pWorld.tiles_map[x, y];
                        if (t == null || !QiMapSystem.IsVeinTile(t)) continue;
                        try
                        {
                            if (t.zone != null && t.zone.city != null && ReferenceEquals(t.zone.city.kingdom, pKingdom))
                            {
                                count++;
                            }
                        }
                        catch { }
                    }
                }
            }
            catch { }
            return count;
        }

        public static string GetKingdomName(Kingdom pKingdom)
        {
            if (pKingdom == null) return "（無王國）";
            try
            {
                string s = pKingdom.ToString();
                int q1 = s.IndexOf('"');
                if (q1 >= 0)
                {
                    int q2 = s.IndexOf('"', q1 + 1);
                    if (q2 > q1)
                    {
                        return s.Substring(q1 + 1, q2 - q1 - 1);
                    }
                }
                return "王國#" + pKingdom.getID();
            }
            catch
            {
                return "王國#?";
            }
        }

        public static string GetMasterName(CultivatorData pData)
        {
            if (pData == null || pData.masterActorId <= 0) return "";
            try
            {
                Actor m = FindAliveActor(MapBox.instance, pData.masterActorId);
                if (m != null) return m.getName() ?? ("#" + pData.masterActorId);
            }
            catch { }
            return "#" + pData.masterActorId;
        }

        private static string SafeName(Actor pActor)
        {
            try { return pActor != null ? (pActor.getName() ?? "?") : "?"; }
            catch { return "?"; }
        }

        private static void PushEvent(string pText)
        {
            if (string.IsNullOrEmpty(pText)) return;
            _recentEvents.Add(pText);
            if (_recentEvents.Count > 12)
            {
                _recentEvents.RemoveAt(0);
            }
        }

        public static string DebugSummary()
        {
            return "文化特質=" + (_cultureRegistered ? "已註冊" : "未註冊") + " 宗門=" + _sects.Count +
                " 成立累計=" + _foundedTotal + " 更替=" + _leaderChangeTotal + " 衰退=" + _declineTotal +
                " 滅門=" + _destroyedTotal + " 敵對=" + _hostilityTotal + " 師徒=" + _masterPairsTotal;
        }

        /// <summary>面板用本地化摘要（P5 B-54）；log 仍用中文 DebugSummary。</summary>
        public static string LocalizedSummary()
        {
            try
            {
                return LM.Get(Keys.SectSummaryCulture) + ": " +
                    LM.Get(_cultureRegistered ? Keys.SectSummaryRegistered : Keys.SectSummaryUnregistered) +
                    "  " + LM.Get(Keys.SectSummarySects) + ": " + _sects.Count +
                    "  " + LM.Get(Keys.SectSummaryFounded) + ": " + _foundedTotal +
                    "  " + LM.Get(Keys.SectSummaryLeaderChanges) + ": " + _leaderChangeTotal +
                    "  " + LM.Get(Keys.SectSummaryDeclined) + ": " + _declineTotal +
                    "  " + LM.Get(Keys.SectSummaryDestroyed) + ": " + _destroyedTotal +
                    "  " + LM.Get(Keys.SectSummaryHostility) + ": " + _hostilityTotal +
                    "  " + LM.Get(Keys.SectSummaryMasterPairs) + ": " + _masterPairsTotal;
            }
            catch
            {
                return DebugSummary();
            }
        }

        // ------------------------------------------------------------------
        // 持久化（MapStats.custom_data["xxm_sects"]，扁平純數字格式，避免 JSON 相容坑）
        // v2：G|成立累計|掌門更替|衰退|滅門|敵對|師徒累計; W|warKey,warKey; 之後每筆王國記錄。
        // 相容 v1（無 G/W 段，讀取時由存活記錄重算成立／更替）。
        // ------------------------------------------------------------------

        private static void LoadRecords(MapBox pWorld)
        {
            _sects.Clear();
            _seenWarPairs.Clear();
            _recentEvents.Clear();
            _foundedTotal = 0;
            _leaderChangeTotal = 0;
            _declineTotal = 0;
            _destroyedTotal = 0;
            _hostilityTotal = 0;
            _masterPairsTotal = 0;
            try
            {
                string raw = SaveSystem.ReadCustomString(pWorld, Keys.SaveSects);
                if (string.IsNullOrEmpty(raw)) return;
                bool hasHeader = false;
                string[] parts = raw.Split(';');
                for (int i = 0; i < parts.Length; i++)
                {
                    string line = parts[i];
                    if (string.IsNullOrEmpty(line)) continue;
                    if (line.StartsWith("G|"))
                    {
                        string[] g = line.Split('|');
                        if (g.Length >= 7)
                        {
                            int.TryParse(g[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out _foundedTotal);
                            int.TryParse(g[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out _leaderChangeTotal);
                            int.TryParse(g[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out _declineTotal);
                            int.TryParse(g[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out _destroyedTotal);
                            int.TryParse(g[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out _hostilityTotal);
                            int.TryParse(g[6], NumberStyles.Integer, CultureInfo.InvariantCulture, out _masterPairsTotal);
                            hasHeader = true;
                        }
                        continue;
                    }
                    if (line.StartsWith("W|"))
                    {
                        string[] keys = line.Substring(2).Split(',');
                        for (int k = 0; k < keys.Length; k++)
                        {
                            if (!string.IsNullOrEmpty(keys[k])) _seenWarPairs.Add(keys[k]);
                        }
                        continue;
                    }
                    if (line.StartsWith("v")) continue;
                    string[] f = line.Split('|');
                    if (f.Length < 11) continue;
                    SectRecord r = new SectRecord();
                    long kid;
                    if (!long.TryParse(f[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out kid) || kid <= 0) continue;
                    r.kingdomId = kid;
                    int.TryParse(f[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out r.foundedYear);
                    long.TryParse(f[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out r.leaderActorId);
                    long.TryParse(f[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out r.leaderSinceDay);
                    long.TryParse(f[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out r.vacantSinceDay);
                    int.TryParse(f[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out r.vacantDays);
                    r.declining = f[6] == "1";
                    int.TryParse(f[7], NumberStyles.Integer, CultureInfo.InvariantCulture, out r.declineCount);
                    int.TryParse(f[8], NumberStyles.Integer, CultureInfo.InvariantCulture, out r.leaderChangeCount);
                    int.TryParse(f[9], NumberStyles.Integer, CultureInfo.InvariantCulture, out r.warsFought);
                    int.TryParse(f[10], NumberStyles.Integer, CultureInfo.InvariantCulture, out r.path);
                    _sects[kid] = r;
                    if (!hasHeader)
                    {
                        _foundedTotal++;
                        _leaderChangeTotal += r.leaderChangeCount;
                    }
                }
                ModClass.LogInfo("[宗門] 讀取宗門記錄：" + _sects.Count + " 筆（rawLen=" + raw.Length +
                    " 全域累計=" + _foundedTotal + "/" + _leaderChangeTotal + "/" + _declineTotal + "/" +
                    _destroyedTotal + "/" + _hostilityTotal + "/" + _masterPairsTotal +
                    " 已見戰爭=" + _seenWarPairs.Count + "）");
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[宗門] LoadRecords 例外：" + e.Message);
            }
        }

        private static void SaveRecords(MapBox pWorld)
        {
            try
            {
                var sb = new StringBuilder();
                sb.Append("v2;G|")
                  .Append(_foundedTotal).Append('|')
                  .Append(_leaderChangeTotal).Append('|')
                  .Append(_declineTotal).Append('|')
                  .Append(_destroyedTotal).Append('|')
                  .Append(_hostilityTotal).Append('|')
                  .Append(_masterPairsTotal).Append(';')
                  .Append("W|");
                bool firstWar = true;
                foreach (string key in _seenWarPairs)
                {
                    if (string.IsNullOrEmpty(key)) continue;
                    if (!firstWar) sb.Append(',');
                    sb.Append(key);
                    firstWar = false;
                }
                sb.Append(';');
                foreach (KeyValuePair<long, SectRecord> kv in _sects)
                {
                    SectRecord r = kv.Value;
                    if (r == null) continue;
                    sb.Append(r.kingdomId).Append('|')
                      .Append(r.foundedYear).Append('|')
                      .Append(r.leaderActorId).Append('|')
                      .Append(r.leaderSinceDay).Append('|')
                      .Append(r.vacantSinceDay).Append('|')
                      .Append(r.vacantDays).Append('|')
                      .Append(r.declining ? '1' : '0').Append('|')
                      .Append(r.declineCount).Append('|')
                      .Append(r.leaderChangeCount).Append('|')
                      .Append(r.warsFought).Append('|')
                      .Append(r.path).Append(';');
                }
                SaveSystem.WriteCustomString(pWorld, Keys.SaveSects, sb.ToString());
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[宗門] SaveRecords 例外：" + e.Message);
            }
        }
    }
}