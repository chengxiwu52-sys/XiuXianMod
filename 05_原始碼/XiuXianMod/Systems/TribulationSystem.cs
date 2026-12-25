using System;
using System.Collections.Generic;
using UnityEngine;
using XiuXianMod.Content.StatusEffects;
using XiuXianMod.Core;
using XiuXianMod.Data;

namespace XiuXianMod.Systems
{
    public enum TribulationResult
    {
        Success,
        FailureInjury,
        FailureDeath
    }

    /// <summary>
    /// P3 天劫（定稿 §3.3／§3.5／§3.7）：
    ///   - 三次天劫與生存率：結丹劫 70%（目標金丹）、元嬰劫 60%（目標元嬰）、飛升劫 30%（大乘圓滿→渡劫）。
    ///   - 借用原版閃電（MapBox.spawnLightningSmall），並加三道防誤傷防線：
    ///       1) 影響半徑固定 ≤ 3 格（只做雷擊視覺／清火還原，不擴大傷害圈）；
    ///       2) 傷害只結算目標（失敗時以目前生命 65–80% 重傷，保留存活；另 12% 機率身隕）；
    ///       3) 天劫前快照半徑內每格主/上層 tile 與非目標單位生命；雷擊後立刻滅火、還原植被與非目標生命。
    ///   - 失敗：重傷＋修為 -20–40%＋跌回本階（不降境界）＋小機率走火入魔；12% 機率身隕。
    ///   - 走火入魔：側表 qiDeviationDays > 0，修煉速度減半、每日 15% 機率攻擊附近同陣營。
    /// </summary>
    public static class TribulationSystem
    {
        private static readonly System.Random _rng = new System.Random();
        private static int _successTotal;
        private static int _failureInjuryTotal;
        private static int _failureDeathTotal;
        private static int _qiDeviationTotal;
        private static int _executions;
        private static int _logs;
        private static int _lastRadius;
        private static int _lastNonTargetDeaths;
        private static double _lastRestoreRatio = 1.0;
        private static double _minRestoreRatio = 1.0;
        private static long _vegetationRecordedTotal;
        private static long _vegetationRestoredTotal;
        private static int _sameFactionAttacks;
        private static int _qiDeviationLogs;
        private static int _cleanupFailures;

        /// <summary>僅供 DevTestHarness 控制 10 次天劫防誤傷測試覆蓋成功／失敗路徑：-1＝正常隨機，0＝強制失敗，1＝強制成功。</summary>
        public static int DebugOutcomeOverride = -1;

        public static int SuccessTotal { get { return _successTotal; } }
        public static int FailureInjuryTotal { get { return _failureInjuryTotal; } }
        public static int FailureDeathTotal { get { return _failureDeathTotal; } }
        public static int QiDeviationTotal { get { return _qiDeviationTotal; } }
        public static int Executions { get { return _executions; } }
        public static int LastRadius { get { return _lastRadius; } }
        public static int LastNonTargetDeaths { get { return _lastNonTargetDeaths; } }
        public static double LastRestoreRatio { get { return _lastRestoreRatio; } }
        public static double MinRestoreRatio { get { return _minRestoreRatio; } }

        public static void Init()
        {
            ResetCounters();
            ModClass.LogInfo("[天劫] TribulationSystem 初始化完成：生存率 結丹劫=" +
                (XiuXianConfig.TribulationSurvivalGoldenCore * 100.0).ToString("0") + "% 元嬰劫=" +
                (XiuXianConfig.TribulationSurvivalNascentSoul * 100.0).ToString("0") + "% 飛升劫=" +
                (XiuXianConfig.TribulationSurvivalAscension * 100.0).ToString("0") +
                "%｜半徑=" + XiuXianConfig.TribulationRadius + " 格｜失敗重傷=" +
                (XiuXianConfig.TribulationInjuryHealthMin * 100.0).ToString("0") + "–" +
                (XiuXianConfig.TribulationInjuryHealthMax * 100.0).ToString("0") + "%生命" +
                "｜身隕機率=" + (XiuXianConfig.TribulationDeathChance * 100.0).ToString("0") + "%" +
                "｜走火入魔=" + XiuXianConfig.QiDeviationDays + "日");
        }

        public static void ResetCounters()
        {
            _successTotal = 0;
            _failureInjuryTotal = 0;
            _failureDeathTotal = 0;
            _qiDeviationTotal = 0;
            _executions = 0;
            _logs = 0;
            _lastRadius = 0;
            _lastNonTargetDeaths = 0;
            _lastRestoreRatio = 1.0;
            _minRestoreRatio = 1.0;
            _vegetationRecordedTotal = 0;
            _vegetationRestoredTotal = 0;
            _sameFactionAttacks = 0;
            _qiDeviationLogs = 0;
            _cleanupFailures = 0;
            DebugOutcomeOverride = -1;
        }

        public static double SurvivalRateFor(int pTargetRealmIndex, bool pFlying)
        {
            if (pFlying) return XiuXianConfig.TribulationSurvivalAscension;
            if (pTargetRealmIndex == 3) return XiuXianConfig.TribulationSurvivalGoldenCore;
            if (pTargetRealmIndex == 4) return XiuXianConfig.TribulationSurvivalNascentSoul;
            return XiuXianConfig.TribulationSurvivalNascentSoul;
        }

        /// <summary>
        /// 結算一次天劫；成功時「不」升階（由呼叫端升階），失敗時直接套重傷／跌回本階／小機率走火入魔或身隕。
        /// </summary>
        public static TribulationResult TryTribulation(Actor pActor, CultivatorData pData, int pTargetRealmIndex,
            bool pFlying, string pSource)
        {
            if (pActor == null || pActor.data == null || pData == null || !pActor.isAlive())
            {
                return TribulationResult.FailureDeath;
            }
            double rate = SurvivalRateFor(pTargetRealmIndex, pFlying);
            double roll = _rng.NextDouble();
            bool success;
            bool overridden = false;
            if (DebugOutcomeOverride >= 0)
            {
                success = DebugOutcomeOverride == 1;
                overridden = true;
            }
            else
            {
                success = roll <= rate;
            }
            string tierName = pFlying ? "飛升劫" : (pTargetRealmIndex == 3 ? "結丹劫" : (pTargetRealmIndex == 4 ? "元嬰劫" : "天劫"));
            _executions++;

            // 1) 雷擊＋防誤傷前後快照
            LightningGuard guard = CaptureGuard(pActor);
            double restoreRatio = 1.0;
            int nonTargetDeaths = 0;
            int radius = 0;
            if (guard != null)
            {
                radius = guard.radius;
                SpawnLightning(pActor, guard);
                guard.Restore(pActor);
                restoreRatio = guard.RestoreRatio;
                nonTargetDeaths = guard.nonTargetDeaths;
                _lastRadius = radius;
                _lastNonTargetDeaths = nonTargetDeaths;
                _lastRestoreRatio = restoreRatio;
                if (restoreRatio < _minRestoreRatio) _minRestoreRatio = restoreRatio;
                _vegetationRecordedTotal += guard.vegetationTotal;
                _vegetationRestoredTotal += guard.vegetationRestored;
            }

            bool aliveAfterLightning = pActor.isAlive();
            RealmDef currentRealm = pData.realmRef ?? RealmTable.Get(RealmTable.MortalIndex);
            bool logThis = pSource == "test" || _logs < 80 || (_logs % 25) == 0;

            if (success && aliveAfterLightning)
            {
                _successTotal++;
                _logs++;
                if (logThis)
                {
                    ModClass.LogInfo("[天劫] " + tierName + " 成功 actorId=" + pActor.data.id + " name=" + SafeName(pActor) +
                        " 目標境界=" + (pFlying ? "飛升" : RealmTable.Get(pTargetRealmIndex).Id) +
                        " 生存率=" + (rate * 100.0).ToString("0") + "% 擲值=" + roll.ToString("0.000") +
                        (overridden ? "（測試覆蓋）" : "") +
                        " 半徑=" + radius + " 非目標死亡=" + nonTargetDeaths +
                        " 植被還原=" + (restoreRatio * 100.0).ToString("0.0") + "%（" +
                        (guard != null ? guard.vegetationRestored : 0) + "/" + (guard != null ? guard.vegetationTotal : 0) + "）" +
                        " 累計成功=" + _successTotal + " 失敗重傷=" + _failureInjuryTotal +
                        " 身隕=" + _failureDeathTotal + "｜" + DebugSummary());
                }
                return TribulationResult.Success;
            }

            if (!aliveAfterLightning)
            {
                // 理論上防誤傷已還原生命；若目標仍死於雷擊，直接記身隕避免後續操作。
                _failureDeathTotal++;
                _logs++;
                RealmDef deadRealm = pData.realmRef ?? RealmTable.Get(RealmTable.MortalIndex);
                ChronicleSystem.LogTribulationDeath(pActor, deadRealm);
                ModClass.LogWarning("[天劫] " + tierName + " 目標在雷擊中身隕（非預期）actorId=" + pActor.data.id +
                    " name=" + SafeName(pActor));
                return TribulationResult.FailureDeath;
            }

            // 2) 失敗：先判身隕（12%），再結算重傷＋損失修為＋小機率走火入魔
            if (_rng.NextDouble() < XiuXianConfig.TribulationDeathChance)
            {
                _failureDeathTotal++;
                _logs++;
                ChronicleSystem.LogTribulationDeath(pActor, currentRealm);
                TryDie(pActor);
                ModClass.LogInfo("[天劫] " + tierName + " 失敗身隕 actorId=" + pActor.data.id + " name=" + SafeName(pActor) +
                    " 當前境界=" + currentRealm.Id + " 生存率=" + (rate * 100.0).ToString("0") +
                    "% 擲值=" + roll.ToString("0.000") + (overridden ? "（測試覆蓋）" : "") +
                    " 半徑=" + radius + " 非目標死亡=" + nonTargetDeaths +
                    " 植被還原=" + (restoreRatio * 100.0).ToString("0.0") + "%" +
                    " 累計身隕=" + _failureDeathTotal + "｜" + DebugSummary());
                return TribulationResult.FailureDeath;
            }

            int hpBefore = pActor.getHealth();
            double dmgFrac = XiuXianConfig.TribulationInjuryHealthMin +
                (XiuXianConfig.TribulationInjuryHealthMax - XiuXianConfig.TribulationInjuryHealthMin) * _rng.NextDouble();
            int dmg = Math.Max(1, (int)Math.Ceiling(hpBefore * dmgFrac));
            if (dmg >= hpBefore) dmg = Math.Max(1, hpBefore - 1);
            pActor.changeHealth(-dmg);
            int hpAfter = pActor.getHealth();

            double lossFrac = XiuXianConfig.TribulationFailureLossMin +
                (XiuXianConfig.TribulationFailureLossMax - XiuXianConfig.TribulationFailureLossMin) * _rng.NextDouble();
            double cultBefore = pData.cultivation;
            double loss = cultBefore * lossFrac;
            SideTableSystem.AddCultivationDeferred(pData, -loss);
            _failureInjuryTotal++;
            _logs++;
            bool deviation = false;
            if (_rng.NextDouble() < XiuXianConfig.TribulationQiDeviationChance)
            {
                ApplyQiDeviationNow(pActor, pData, "天劫失敗");
                deviation = true;
            }
            if (logThis)
            {
                ModClass.LogInfo("[天劫] " + tierName + " 失敗重傷 actorId=" + pActor.data.id + " name=" + SafeName(pActor) +
                    " 停留本階=" + currentRealm.Id + " 生存率=" + (rate * 100.0).ToString("0") +
                    "% 擲值=" + roll.ToString("0.000") + (overridden ? "（測試覆蓋）" : "") +
                    " 半徑=" + radius + " 非目標死亡=" + nonTargetDeaths +
                    " 植被還原=" + (restoreRatio * 100.0).ToString("0.0") + "%" +
                    " 重傷HP " + hpBefore + "→" + hpAfter + "（-" + (dmgFrac * 100.0).ToString("0") + "%）" +
                    " 修為 " + cultBefore.ToString("0.0") + "→" + pData.cultivation.ToString("0.0") +
                    "（-" + (lossFrac * 100.0).ToString("0") + "%）走火入魔=" + deviation +
                    " 累計失敗重傷=" + _failureInjuryTotal + "｜" + DebugSummary());
            }
            ChronicleSystem.LogTribulationFailure(pActor, currentRealm);
            return TribulationResult.FailureInjury;
        }

        private static void TryDie(Actor pActor)
        {
            try
            {
                if (pActor != null && pActor.isAlive())
                {
                    pActor.die(true, AttackType.Other, true, false);
                }
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[天劫] 身隕呼叫 die 例外：" + e.Message);
            }
        }

        /// <summary>降下天劫神力：依目標當前境界自動選結丹／元嬰／飛升劫；成功時符合條件則直接升階或飛升。</summary>
        public static bool ForceTribulation(Actor pActor, string pSource)
        {
            try
            {
                if (pActor == null || pActor.data == null || !pActor.isAlive())
                {
                    ModClass.LogInfo("[降下天劫] 點擊目標不是存活角色");
                    return false;
                }
                if (!pActor.isSapient())
                {
                    ModClass.LogInfo("[降下天劫] 目標非智慧生物，拒絕 actorId=" + pActor.data.id + " name=" + SafeName(pActor));
                    return false;
                }
                CultivatorData data = SideTableSystem.GetOrCreate(pActor);
                if (data == null)
                {
                    ModClass.LogWarning("[降下天劫] 取不到側表資料 actorId=" + pActor.data.id);
                    return false;
                }
                if (data.ascended)
                {
                    ModClass.LogInfo("[降下天劫] actorId=" + pActor.data.id + " name=" + SafeName(pActor) + " 已飛升，不再降劫");
                    return false;
                }
                RealmDef current = data.realmRef ?? RealmTable.Get(RealmTable.MortalIndex);
                int idx = current.Index;
                bool flying = idx >= RealmTable.MaxIndex;
                if (!(idx == 2 || idx == 3 || idx == RealmTable.MaxIndex))
                {
                    ModClass.LogInfo("[降下天劫] 目標境界 " + current.Id + " 非結丹／元嬰／飛升節點，拒絕 actorId=" + pActor.data.id +
                        " name=" + SafeName(pActor));
                    return false;
                }
                int targetIndex = idx == 2 ? 3 : (idx == 3 ? 4 : RealmTable.MaxIndex);
                TribulationResult result = TryTribulation(pActor, data, targetIndex, flying, pSource);
                if (result == TribulationResult.Success)
                {
                    if (flying)
                    {
                        data.ascended = true;
                        data.cultivation = current.RequiredCultivation;
                        ChronicleSystem.LogAscension(pActor);
                        ModClass.LogInfo("[降下天劫] 飛升成功 actorId=" + pActor.data.id + " name=" + SafeName(pActor));
                    }
                    else if (idx == 2 || idx == 3)
                    {
                        RealmDef next = RealmTable.Get(targetIndex);
                        bool traitOk = Content.Traits.TraitRegistry.ApplyRealmAndLifespan(pActor, targetIndex);
                        if (traitOk)
                        {
                            SideTableSystem.SetRealmAndCultivation(data, targetIndex,
                                Math.Max(0.0, data.cultivation - current.RequiredCultivation));
                            ChronicleSystem.LogTribulationSuccess(pActor, next);
                            ModClass.LogInfo("[降下天劫] 強制降劫成功並升階 actorId=" + pActor.data.id +
                                " " + current.Id + " → " + next.Id);
                        }
                        else
                        {
                            Content.Traits.TraitRegistry.ApplyRealm(pActor, idx);
                            ModClass.LogWarning("[降下天劫] 雷劫成功但境界 trait 套用失敗，維持 " + current.Id);
                        }
                    }
                    else
                    {
                        ModClass.LogInfo("[降下天劫] 強制天劫成功（目標境界 " + current.Id + " 非結丹／元嬰／飛升節點，維持原境界）");
                    }
                }
                if (result != TribulationResult.FailureDeath)
                {
                    SideTableSystem.Flush("power-tribulation");
                }
                return result == TribulationResult.Success;
            }
            catch (Exception e)
            {
                ModClass.LogError("[降下天劫] ForceTribulation 例外：" + e);
                return false;
            }
        }

        public static void ApplyQiDeviationNow(Actor pActor, CultivatorData pData, string pSource)
        {
            if (pActor == null || pData == null)
            {
                return;
            }
            try
            {
                pData.qiDeviationDays = Math.Max(pData.qiDeviationDays, XiuXianConfig.QiDeviationDays);
                StatusRegistry.ApplyQiDeviation(pActor);
                _qiDeviationTotal++;
                RealmDef realm = pData.realmRef ?? RealmTable.Get(RealmTable.MortalIndex);
                ModClass.LogInfo("[走火入魔] 觸發 actorId=" + pActor.data.id + " name=" + SafeName(pActor) +
                    " 來源=" + pSource + " 持續=" + pData.qiDeviationDays + "日（修煉速度減半、可能攻擊同陣營）" +
                    " 累計=" + _qiDeviationTotal);
                ChronicleSystem.LogQiDeviation(pActor, realm);
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[走火入魔] ApplyQiDeviationNow 例外：" + e.Message);
            }
        }

        /// <summary>每日走火入魔結算：剩餘日數 -1；期間每日 15% 機率攻擊附近同陣營存活角色。</summary>
        public static void OnQiDeviationDay(Actor pActor, CultivatorData pData)
        {
            if (pActor == null || pActor.data == null || pData == null || pData.qiDeviationDays <= 0)
            {
                return;
            }
            try
            {
                if (!pActor.isAlive())
                {
                    return;
                }
                pData.qiDeviationDays--;
                if (pData.qiDeviationDays <= 0)
                {
                    ModClass.LogInfo("[走火入魔] 恢復 actorId=" + pActor.data.id + " name=" + SafeName(pActor) +
                        "（療程結束，修煉速度恢復）");
                    return;
                }
                if (_rng.NextDouble() >= XiuXianConfig.QiDeviationAttackChancePerDay)
                {
                    return;
                }
                TryAttackSameFaction(pActor);
            }
            catch (Exception e)
            {
                if (_qiDeviationLogs <= 5)
                {
                    _qiDeviationLogs++;
                    ModClass.LogWarning("[走火入魔] OnQiDeviationDay 例外：" + e.Message);
                }
            }
        }

        private static void TryAttackSameFaction(Actor pActor)
        {
            MapBox world = MapBox.instance;
            var list = world != null && world.units != null ? world.units.units_only_alive : null;
            if (list == null || pActor.current_tile == null)
            {
                return;
            }
            WorldTile tile = pActor.current_tile;
            int radius = XiuXianConfig.QiDeviationAttackRadius;
            int rangeSq = radius * radius;
            Actor chosen = null;
            int candidates = 0;
            for (int i = 0; i < list.Count; i++)
            {
                Actor other = list[i];
                if (other == null || other.data == null || !other.isAlive() || ReferenceEquals(other, pActor) || other.current_tile == null)
                {
                    continue;
                }
                bool same = false;
                try { same = pActor.isSameKingdom(other); } catch { same = false; }
                if (!same) continue;
                int dx = other.current_tile.x - tile.x;
                int dy = other.current_tile.y - tile.y;
                if (dx * dx + dy * dy > rangeSq) continue;
                candidates++;
                if (_rng.Next(candidates) == 0) chosen = other;
            }
            if (chosen == null)
            {
                return;
            }
            pActor.startFightingWith(chosen);
            _sameFactionAttacks++;
            if (_sameFactionAttacks <= 10)
            {
                ModClass.LogInfo("[走火入魔] 攻擊同陣營 attackerId=" + pActor.data.id + " name=" + SafeName(pActor) +
                    " → targetId=" + chosen.data.id + " name=" + SafeName(chosen) +
                    "（累計同門相殘=" + _sameFactionAttacks + "）");
            }
        }

        // ------------------------------------------------------------------
        // 雷擊與防誤傷快照
        // ------------------------------------------------------------------

        private static LightningGuard CaptureGuard(Actor pTarget)
        {
            try
            {
                MapBox world = MapBox.instance;
                if (pTarget == null || pTarget.current_tile == null || world == null || world.tiles_map == null)
                {
                    return null;
                }
                return new LightningGuard(pTarget, world);
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[天劫] CaptureGuard 例外：" + e.Message);
                return null;
            }
        }

        private static void SpawnLightning(Actor pTarget, LightningGuard pGuard)
        {
            try
            {
                if (pTarget != null && pTarget.current_tile != null)
                {
                    MapBox.spawnLightningSmall(pTarget.current_tile, 0.6f, null);
                }
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[天劫] spawnLightningSmall 例外：" + e.Message);
            }
        }

        private sealed class LightningGuard
        {
            public readonly int radius;
            public readonly int vegetationTotal;
            public int vegetationRestored;
            public int nonTargetDeaths;
            private readonly List<TileSnap> _tiles = new List<TileSnap>();
            private readonly List<UnitSnap> _others = new List<UnitSnap>();
            private readonly int _targetHealthBefore;

            public double RestoreRatio
            {
                get { return vegetationTotal > 0 ? Math.Min(1.0, vegetationRestored / (double)vegetationTotal) : 1.0; }
            }

            public LightningGuard(Actor pTarget, MapBox pWorld)
            {
                radius = XiuXianConfig.TribulationRadius;
                WorldTile center = pTarget.current_tile;
                int w = MapBox.width;
                int h = MapBox.height;
                int veg = 0;
                for (int dy = -radius; dy <= radius; dy++)
                {
                    for (int dx = -radius; dx <= radius; dx++)
                    {
                        int x = center.x + dx;
                        int y = center.y + dy;
                        if (x < 0 || y < 0 || x >= w || y >= h) continue;
                        WorldTile t = null;
                        try { t = pWorld.tiles_map[x, y]; } catch { t = null; }
                        if (t == null) continue;
                        var snap = new TileSnap { tile = t, main = t.main_type, top = t.top_type, health = t.health, burned = t.burned_stages };
                        _tiles.Add(snap);
                        if (snap.top != null && !string.IsNullOrEmpty(snap.top.id))
                        {
                            veg++;
                        }
                    }
                }
                vegetationTotal = veg;

                var list = pWorld.units != null ? pWorld.units.units_only_alive : null;
                if (list != null)
                {
                    int r2 = radius * radius;
                    for (int i = 0; i < list.Count; i++)
                    {
                        Actor a = list[i];
                        if (a == null || a.data == null || !a.isAlive() || ReferenceEquals(a, pTarget)) continue;
                        if (a.current_tile == null) continue;
                        int dx = a.current_tile.x - center.x;
                        int dy = a.current_tile.y - center.y;
                        if (dx * dx + dy * dy > r2) continue;
                        _others.Add(new UnitSnap { actor = a, health = a.getHealth() });
                    }
                }
                _targetHealthBefore = pTarget.getHealth();
            }

            public void Restore(Actor pTarget)
            {
                // 先滅火、去燃燒，再還原 tile；最後還原非目標與目標生命，確保傷害只結算目標。
                for (int i = 0; i < _tiles.Count; i++)
                {
                    TileSnap s = _tiles[i];
                    WorldTile t = s.tile;
                    if (t == null) continue;
                    try
                    {
                        if (t.isOnFire()) t.stopFire();
                        t.removeBurn();
                        if (!ReferenceEquals(t.main_type, s.main) && s.main != null)
                        {
                            t.setTileType(s.main, true);
                        }
                        if (!ReferenceEquals(t.top_type, s.top) && s.top != null)
                        {
                            t.setTopTileType(s.top, true);
                        }
                        t.health = s.health;
                        t.burned_stages = s.burned;
                        if (s.top != null && !string.IsNullOrEmpty(s.top.id))
                        {
                            if (ReferenceEquals(t.top_type, s.top) && !t.isOnFire())
                            {
                                vegetationRestored++;
                            }
                        }
                    }
                    catch (Exception e)
                    {
                        _cleanupFailures++;
                        if (_cleanupFailures <= 3)
                        {
                            ModClass.LogWarning("[天劫] 還原植被例外：tile=(" + s.tile.x + "," + s.tile.y + ") " + e.Message);
                        }
                    }
                }

                for (int i = 0; i < _others.Count; i++)
                {
                    UnitSnap u = _others[i];
                    Actor a = u.actor;
                    if (a == null) continue;
                    if (!a.isAlive())
                    {
                        nonTargetDeaths++;
                        continue;
                    }
                    try
                    {
                        int cur = a.getHealth();
                        if (cur < u.health)
                        {
                            a.changeHealth(u.health - cur);
                        }
                    }
                    catch { }
                }

                if (pTarget != null && pTarget.isAlive())
                {
                    try
                    {
                        int cur = pTarget.getHealth();
                        if (cur < _targetHealthBefore)
                        {
                            pTarget.changeHealth(_targetHealthBefore - cur);
                        }
                    }
                    catch { }
                }
            }

            private struct TileSnap
            {
                public WorldTile tile;
                public TileType main;
                public TopTileType top;
                public int health;
                public int burned;
            }

            private struct UnitSnap
            {
                public Actor actor;
                public int health;
            }
        }

        private static string SafeName(Actor pActor)
        {
            try { return pActor.getName() ?? "?"; } catch { return "?"; }
        }

        public static string DebugSummary()
        {
            double avgRestore = _vegetationRecordedTotal > 0
                ? (_vegetationRestoredTotal / (double)_vegetationRecordedTotal) * 100.0
                : 100.0;
            return "天劫執行=" + _executions + " 成功=" + _successTotal + " 失敗重傷=" + _failureInjuryTotal +
                " 身隕=" + _failureDeathTotal + " 走火入魔=" + _qiDeviationTotal +
                " 同門相殘=" + _sameFactionAttacks +
                "｜防誤傷：半徑=" + _lastRadius + " 非目標死亡=" + _lastNonTargetDeaths +
                " 上次植被還原=" + (_lastRestoreRatio * 100.0).ToString("0.0") + "% 最低=" +
                (_minRestoreRatio * 100.0).ToString("0.0") + "% 平均=" + avgRestore.ToString("0.0") + "%";
        }
    }
}