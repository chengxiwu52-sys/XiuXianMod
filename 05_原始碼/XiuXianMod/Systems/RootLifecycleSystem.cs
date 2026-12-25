using System;
using XiuXianMod.Content.Traits;
using XiuXianMod.Core;
using XiuXianMod.Data;

namespace XiuXianMod.Systems
{
    /// <summary>
    /// P1b 靈根人口的來源（讓「自發進入練氣」不依賴神力）：
    ///   1) 世界第一次跑模擬時，為當前所有存活單位分配靈根（RootTable.Roll：30% 有靈根），並寫旗標避免重複。
    ///   2) BabyMaker.makeBaby Postfix：每個新生兒獨立抽靈根（30%），有靈根就掛 trait＋建側表。
    ///   3) 讀檔對齊時補救：若角色身上有靈根 trait、側表卻缺資料（例如存檔瞬間出生事件尚未每日 flush），
    ///      依 trait 重建側表（elementMask 依品階補合法值）。
    /// P5（B-47）：靈根只分配給智慧生物（isSapient），非智慧生物不抽靈根、不建立修士側表；
    /// 避免「有靈根人口比例」與境界金字塔分母被野生動物污染。
    /// </summary>
    public static class RootLifecycleSystem
    {
        private static readonly Random _rng = new Random();
        private static string _initializedUid = "";
        private static int _initialGranted;
        private static int _birthGranted;
        private static int _birthChecked;
        private static int _repaired;
        private static int _birthLogs;
        // P5 平衡（§3.3 防線③／B-55）：存活智慧與有靈根人口快取，供出生軟上限 40% 使用。
        private static int _aliveSapientCache;
        private static int _aliveRootCache;
        private static int _aliveHeavenTrueCache;
        private static double _ratioRefreshTime = -1000000.0;
        private static int _capBlocked;
        private static int _trueCapBlocked;

        public static int InitialGranted { get { return _initialGranted; } }
        public static int BirthGranted { get { return _birthGranted; } }
        public static int Repaired { get { return _repaired; } }

        public static void Init()
        {
            _initializedUid = "";
            _initialGranted = 0;
            _birthGranted = 0;
            _birthChecked = 0;
            _repaired = 0;
            _birthLogs = 0;
            _aliveSapientCache = 0;
            _aliveRootCache = 0;
            _aliveHeavenTrueCache = 0;
            _ratioRefreshTime = -1000000.0;
            _capBlocked = 0;
            _trueCapBlocked = 0;
            ModClass.LogInfo("[RootLifecycle] 初始化完成（初始人口＋出生靈根、讀檔補救）");
        }

        /// <summary>
        /// 世界清除／重新載入時呼叫（SideTableSystem.OnWorldCleared／Reload）：
        /// 清掉同進程殘留的初始化快取，讓同 uid 讀檔時仍會執行 ReconcileFromTraits 補救。
        /// </summary>
        public static void OnWorldReset(string pReason)
        {
            bool hadState = !string.IsNullOrEmpty(_initializedUid) || _birthChecked > 0 || _initialGranted > 0 || _repaired > 0;
            _initializedUid = "";
            _initialGranted = 0;
            _birthGranted = 0;
            _birthChecked = 0;
            _repaired = 0;
            _birthLogs = 0;
            _aliveSapientCache = 0;
            _aliveRootCache = 0;
            _aliveHeavenTrueCache = 0;
            _ratioRefreshTime = -1000000.0;
            _capBlocked = 0;
            _trueCapBlocked = 0;
            if (hadState)
            {
                ModClass.LogInfo("[RootLifecycle] 世界重置（" + pReason + "）→ 已清除初始化與出生快取");
            }
        }

        /// <summary>每天模擬開始前呼叫：確保當前世界的初始人口靈根與 trait／側表補救只做一次。</summary>
        public static void EnsureInitialized(MapBox pWorld)
        {
            try
            {
                if (pWorld == null || pWorld.map_stats == null || pWorld.map_stats.custom_data == null)
                {
                    return;
                }
                if (!SideTableSystem.EnsureWorldAligned())
                {
                    return;
                }
                string uid = SideTableSystem.WorldUidCached;
                if (string.IsNullOrEmpty(uid))
                {
                    uid = "no-uid";
                }
                if (_initializedUid == uid)
                {
                    RefreshRootRatio(pWorld);
                    return;
                }

                string flag = SaveSystem.ReadCustomString(pWorld, Keys.SaveRootInitialized);
                if (flag == "1")
                {
                    int repaired = ReconcileFromTraits(pWorld);
                    _initializedUid = uid;
                    if (repaired > 0)
                    {
                        SideTableSystem.Flush("root-reconcile");
                    }
                    ModClass.LogInfo("[RootLifecycle] 世界已初始化過靈根，讀檔補救=" + repaired + "（uid=" + uid + "）");
                    return;
                }

                int scanned = 0;
                int granted = 0;
                int alreadyRoot = 0;
                int initialHeavenTrue = 0;
                var list = pWorld.units != null ? pWorld.units.units_only_alive : null;
                if (list == null || list.Count == 0)
                {
                    ModClass.LogInfo("[RootLifecycle] 存活單位清單尚未就緒（空），暫不分配靈根、不寫旗標，下一天再試");
                    return;
                }
                for (int i = 0; i < list.Count; i++)
                    {
                        Actor actor = list[i];
                        if (actor == null || actor.data == null || !actor.isAlive() || !IsSapient(actor))
                        {
                            continue;
                        }
                        scanned++;
                        CultivatorData existing = SideTableSystem.FindCached(actor.data.id);
                        if (existing != null && !string.IsNullOrEmpty(existing.rootId))
                        {
                            alreadyRoot++;
                            if (existing.rootTier >= (int)RootTier.True) initialHeavenTrue++;
                            continue;
                        }
                        if (existing != null)
                        {
                            // 已經有側表紀錄（例如 P1a 面板查看過）但沒有靈根 → 不動，避免覆寫既有資料
                            continue;
                        }
                        RootRoll roll = TryRollFromExistingTrait(actor);
                        if (!roll.HasRoot)
                        {
                            roll = RootTable.Roll(_rng);
                        }
                        roll = CapHeavenTrueRatio(roll, list.Count, initialHeavenTrue + 1);
                        if (!roll.HasRoot)
                        {
                            continue;
                        }
                        if (!TraitRegistry.ApplyRoot(actor, roll))
                        {
                            continue;
                        }
                        CultivatorData data = SideTableSystem.GetOrCreateDeferred(actor);
                        if (data == null)
                        {
                            continue;
                        }
                        SideTableSystem.SetRootDeferred(data, roll);
                        granted++;
                        if ((int)roll.Tier >= (int)RootTier.True) initialHeavenTrue++;
                    }
                if (scanned == 0)
                {
                    ModClass.LogInfo("[RootLifecycle] 存活清單有 " + list.Count + " 筆但沒有可掃描單位，暫不寫旗標，下一天再試");
                    return;
                }
                // 小世界保底：全員都沒抽到靈根時，至少給 1 名存活單位一個靈根（重抽直到有靈根，維持條件分佈）
                bool guaranteed = false;
                if (XiuXianConfig.EnsureAtLeastOneInitialRoot && granted == 0 && alreadyRoot == 0)
                {
                    for (int i = 0; i < list.Count && !guaranteed; i++)
                    {
                        Actor actor = list[i];
                        if (actor == null || actor.data == null || !actor.isAlive() || !IsSapient(actor))
                        {
                            continue;
                        }
                        if (SideTableSystem.FindCached(actor.data.id) != null)
                        {
                            continue;
                        }
                        RootRoll guaranteedRoll = RootTable.Roll(_rng);
                        int tries = 0;
                        while (!guaranteedRoll.HasRoot && tries < 50)
                        {
                            tries++;
                            guaranteedRoll = RootTable.Roll(_rng);
                        }
                        if (!guaranteedRoll.HasRoot)
                        {
                            RootDef mixed = RootTable.Get(Keys.RootMixed);
                            if (mixed != null)
                            {
                                guaranteedRoll = new RootRoll
                                {
                                    RootId = mixed.Id,
                                    Tier = mixed.Tier,
                                    ElementMask = RootTable.NormalizeMask(mixed, 0),
                                    SpeedMultiplier = mixed.SpeedMultiplier
                                };
                            }
                        }
                        if (!guaranteedRoll.HasRoot)
                        {
                            continue;
                        }
                        guaranteedRoll = CapHeavenTrueRatio(guaranteedRoll, list.Count, initialHeavenTrue + 1);
                        if (!TraitRegistry.ApplyRoot(actor, guaranteedRoll))
                        {
                            continue;
                        }
                        CultivatorData guaranteedData = SideTableSystem.GetOrCreateDeferred(actor);
                        if (guaranteedData == null)
                        {
                            continue;
                        }
                        SideTableSystem.SetRootDeferred(guaranteedData, guaranteedRoll);
                        granted++;
                        guaranteed = true;
                        ModClass.LogInfo("[RootLifecycle] 初始人口全員無靈根 → 保底給予 actorId=" + actor.data.id +
                            " name=" + SafeName(actor) + " rootId=" + guaranteedRoll.RootId + " tier=" + guaranteedRoll.Tier +
                            " mask=" + guaranteedRoll.ElementMask);
                    }
                }
                bool flagOk = SaveSystem.WriteCustomString(pWorld, Keys.SaveRootInitialized, "1");
                if (granted > 0)
                {
                    SideTableSystem.Flush("root-init");
                }
                _initializedUid = uid;
                _initialGranted = granted;
                RefreshRootRatio(pWorld);
                ModClass.LogInfo("[RootLifecycle] 初始人口靈根分配完成：掃描=" + scanned + " 已給靈根=" + granted +
                    " 既有靈根=" + alreadyRoot + " 旗標寫入=" + flagOk + " 存活=" + (list != null ? list.Count : -1) +
                    "（uid=" + uid + "）");
            }
            catch (Exception e)
            {
                ModClass.LogError("[RootLifecycle] EnsureInitialized 例外：" + e);
            }
        }

        /// <summary>ActorManager.createNewUnit Postfix：自然生成／神力召喚的新單位抽靈根，規則同新生兒。</summary>
        public static void OnUnitSpawned(Actor pUnit)
        {
            OnBabyBorn(pUnit);
        }

        /// <summary>BabyMaker.makeBaby / ActorManager.createNewUnit Postfix：新單位抽靈根，有就掛 trait＋側表（寫回由每日批次統一 flush）。</summary>
        public static void OnBabyBorn(Actor pBaby)
        {
            try
            {
                if (pBaby == null || pBaby.data == null || !pBaby.isAlive())
                {
                    return;
                }
                if (!IsSapient(pBaby))
                {
                    return;
                }
                if (pBaby.asset != null && pBaby.asset.is_boat)
                {
                    return;
                }
                if (!SideTableSystem.EnsureWorldAligned())
                {
                    return;
                }
                _birthChecked++;
                _aliveSapientCache++;
                // 已經有靈根（例如其他模組／出生 trait）或已有側表資料 → 不重抽
                if (TryHasAnyRootTrait(pBaby) || SideTableSystem.FindCached(pBaby.data.id) != null)
                {
                    _aliveRootCache++;
                    return;
                }
                // P5 平衡（§3.3 防線③）：有靈根比例達軟上限 40% 時，新生兒不再抽隨機靈根。
                if (_aliveSapientCache > 0 && _aliveRootCache > 0 &&
                    (double)_aliveRootCache / _aliveSapientCache >= XiuXianConfig.RootSoftCapRatio)
                {
                    _capBlocked++;
                    if (_capBlocked <= 3 || (_capBlocked % 100) == 0)
                    {
                        ModClass.LogInfo("[RootLifecycle] 靈根軟上限 40% 生效：略過本次出生抽靈根（有靈根=" +
                            _aliveRootCache + " 存活智慧=" + _aliveSapientCache + " 累計攔截=" + _capBlocked + "）");
                    }
                    return;
                }
                RootRoll roll = RootTable.Roll(_rng);
                roll = CapHeavenTrueRatio(roll, _aliveSapientCache, _aliveHeavenTrueCache + 1);
                if (!roll.HasRoot)
                {
                    if (_birthChecked <= 3 || (_birthChecked % 50) == 0)
                    {
                        ModClass.LogInfo("[RootLifecycle] 新單位靈根統計：檢查=" + _birthChecked +
                            " 給予=" + _birthGranted + "（本次無靈根 actorId=" + pBaby.data.id + "）");
                    }
                    return;
                }
                if (!TraitRegistry.ApplyRoot(pBaby, roll))
                {
                    return;
                }
                CultivatorData data = SideTableSystem.GetOrCreateDeferred(pBaby);
                if (data == null)
                {
                    return;
                }
                SideTableSystem.SetRootDeferred(data, roll);
                _birthGranted++;
                _birthLogs++;
                _aliveRootCache++;
                if ((int)roll.Tier >= (int)RootTier.True) _aliveHeavenTrueCache++;
                if (_birthLogs <= 10 || (_birthLogs % 100) == 0)
                {
                    ModClass.LogInfo("[RootLifecycle] 新單位獲得靈根：actorId=" + pBaby.data.id + " name=" + SafeName(pBaby) +
                        " rootId=" + roll.RootId + " tier=" + roll.Tier + " mask=" + roll.ElementMask +
                        "（檢查=" + _birthChecked + " 累計出生靈根=" + _birthGranted + "）");
                }
                else if ((_birthChecked % 50) == 0)
                {
                    ModClass.LogInfo("[RootLifecycle] 新單位靈根統計：檢查=" + _birthChecked + " 給予=" + _birthGranted);
                }
            }
            catch (Exception e)
            {
                ModClass.LogError("[RootLifecycle] OnBabyBorn 例外：" + e);
            }
        }

        /// <summary>
        /// P5 平衡（5-3）：天＋真靈根存活比例軟上限 1.5%。若本次抽到天／真會讓
        /// (現有天+真+1)/存活智慧超過 1.5%，重抽為異／雜（保留「有靈根」但降階）。
        /// </summary>
        private static RootRoll CapHeavenTrueRatio(RootRoll pRoll, int pSapientCount, int pHeavenTrueAfter)
        {
            if (pRoll.Tier != RootTier.Heaven && pRoll.Tier != RootTier.True) return pRoll;
            if (pSapientCount <= 0) return pRoll;
            if ((double)pHeavenTrueAfter <= XiuXianConfig.HeavenTrueSoftCapRatio * pSapientCount) return pRoll;
            _trueCapBlocked++;
            if (_trueCapBlocked <= 3 || (_trueCapBlocked % 50) == 0)
            {
                ModClass.LogInfo("[RootLifecycle] 天+真軟上限 1.5% 生效：降階本次靈根（天+真=" +
                    pHeavenTrueAfter + " 存活智慧=" + pSapientCount + " 累計攔截=" + _trueCapBlocked + "）");
            }
            for (int i = 0; i < 40; i++)
            {
                RootRoll again = RootTable.Roll(_rng);
                if (again.HasRoot && again.Tier != RootTier.Heaven && again.Tier != RootTier.True) return again;
            }
            RootDef mixed = RootTable.Get(Keys.RootMixed);
            if (mixed != null)
            {
                return new RootRoll
                {
                    RootId = mixed.Id,
                    Tier = mixed.Tier,
                    ElementMask = RootTable.NormalizeMask(mixed, 0),
                    SpeedMultiplier = mixed.SpeedMultiplier
                };
            }
            return pRoll;
        }

        /// <summary>每 180 遊戲日重算一次存活智慧與有靈根人數（給出生軟上限 40% 使用）；其餘時間用增量快取。</summary>
        private static void RefreshRootRatio(MapBox pWorld)
        {
            try
            {
                if (pWorld == null || pWorld.map_stats == null) return;
                double cur = pWorld.getCurWorldTime();
                if (_initializedUid.Length > 0 && cur - _ratioRefreshTime < 30.0) return; // 30 world_time = 180 遊戲日
                var list = pWorld.units != null ? pWorld.units.units_only_alive : null;
                if (list == null) return;
                int sapient = 0;
                int roots = 0;
                int heavenTrue = 0;
                for (int i = 0; i < list.Count; i++)
                {
                    Actor actor = list[i];
                    if (actor == null || actor.data == null || !actor.isAlive() || !IsSapient(actor)) continue;
                    sapient++;
                    CultivatorData d = SideTableSystem.FindCached(actor.data.id);
                    if (d != null && !string.IsNullOrEmpty(d.rootId))
                    {
                        roots++;
                        if (d.rootTier >= (int)RootTier.True) heavenTrue++;
                    }
                }
                _aliveSapientCache = sapient;
                _aliveRootCache = roots;
                _aliveHeavenTrueCache = heavenTrue;
                _ratioRefreshTime = cur;
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[RootLifecycle] RefreshRootRatio 例外：" + e.Message);
            }
        }

        /// <summary>掃描存活單位，把「有靈根 trait 但側表缺資料」的角色補回側表。回傳補救筆數。</summary>
        private static int ReconcileFromTraits(MapBox pWorld)
        {
            int repaired = 0;
            try
            {
                var list = pWorld != null && pWorld.units != null ? pWorld.units.units_only_alive : null;
                if (list == null)
                {
                    return 0;
                }
                for (int i = 0; i < list.Count; i++)
                {
                    Actor actor = list[i];
                    if (actor == null || actor.data == null || !actor.isAlive() || !IsSapient(actor))
                    {
                        continue;
                    }
                    if (SideTableSystem.FindCached(actor.data.id) != null)
                    {
                        continue;
                    }
                    RootRoll roll = TryRollFromExistingTrait(actor);
                    if (!roll.HasRoot)
                    {
                        continue;
                    }
                    CultivatorData data = SideTableSystem.GetOrCreateDeferred(actor);
                    if (data == null)
                    {
                        continue;
                    }
                    SideTableSystem.SetRootDeferred(data, roll);
                    repaired++;
                }
                _repaired += repaired;
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[RootLifecycle] ReconcileFromTraits 例外：" + e.Message);
            }
            return repaired;
        }

        private static bool TryHasAnyRootTrait(Actor pActor)
        {
            for (int i = 0; i < RootTable.All.Length; i++)
            {
                if (pActor.hasTrait(RootTable.All[i].Id))
                {
                    return true;
                }
            }
            return false;
        }

        private static RootRoll TryRollFromExistingTrait(Actor pActor)
        {
            for (int i = 0; i < RootTable.All.Length; i++)
            {
                RootDef def = RootTable.All[i];
                if (!pActor.hasTrait(def.Id))
                {
                    continue;
                }
                return new RootRoll
                {
                    RootId = def.Id,
                    Tier = def.Tier,
                    ElementMask = RootTable.NormalizeMask(def, def.PrimaryMask),
                    SpeedMultiplier = def.SpeedMultiplier
                };
            }
            return new RootRoll { RootId = "", Tier = RootTier.None, ElementMask = 0, SpeedMultiplier = 0f };
        }

        private static bool IsSapient(Actor pActor)
        {
            try { return pActor != null && pActor.isSapient(); }
            catch { return false; }
        }

        private static string SafeName(Actor pActor)
        {
            try { return pActor.getName() ?? "?"; } catch { return "?"; }
        }
    }
}