using System;
using System.Collections.Generic;
using XiuXianMod.Content.StatusEffects;
using XiuXianMod.Content.Traits;
using XiuXianMod.Core;
using XiuXianMod.Data;

namespace XiuXianMod.Systems
{
    /// <summary>
    /// 突破判定（定稿 §3.3＋P3 天劫整合）：
    ///   - 凡人→練氣 80%、練氣→築基 60%、…、合體→大乘 8%（數值在 RealmTable）；丹藥加成 breakthroughBonus 加入本次成功率後消耗。
    ///   - 成功：升階、換境界 trait、改寫壽元、剩餘修為保留、寫世界年表；
    ///     目標為金丹／元嬰時先觸發天劫（TribulationSystem），存活才升階，失敗則重傷／跌回本階。
    ///   - 失敗：損失當前修為 20～40%（不降階、不倒退境界），小機率走火入魔。
    ///   - 大乘圓滿：掛「渡劫」status → 飛升劫（30%，只判一次）→ 存活則飛升，失敗重傷跌回大乘。
    /// 注意：本類別直接改資料，側表寫回由呼叫端（CultivationSystem 每日批次）統一 Flush。
    /// </summary>
    public static class BreakthroughSystem
    {
        private static readonly Random _rng = new Random();
        private static int _successTotal;
        private static int _failureTotal;
        private static int _tribulationTotal;
        private static int _failureLogs;
        private static int _veinSuccess;
        private static int _veinFailure;
        private static int _desertSuccess;
        private static int _desertFailure;
        private static int _otherSuccess;
        private static int _otherFailure;
        private static double _veinExposureDays;
        private static double _desertExposureDays;
        private static double _otherExposureDays;
        // 2-3 效能：區位分類只做統計，逐日對同一格重跑 IsDesertTile 的字串/getBiome 太貴；
        // 以格座標快取（世界重置時清空；靈脈灌注不影響 2-2 既有統計口徑）。
        private static readonly Dictionary<int, byte> _tileLocCache = new Dictionary<int, byte>();

        public static int SuccessTotal { get { return _successTotal; } }
        public static int FailureTotal { get { return _failureTotal; } }
        public static int TribulationTotal { get { return _tribulationTotal; } }

        public static void ResetCounters()
        {
            _successTotal = 0;
            _failureTotal = 0;
            _tribulationTotal = 0;
            _failureLogs = 0;
            _veinSuccess = 0;
            _veinFailure = 0;
            _desertSuccess = 0;
            _desertFailure = 0;
            _otherSuccess = 0;
            _otherFailure = 0;
            _veinExposureDays = 0.0;
            _desertExposureDays = 0.0;
            _otherExposureDays = 0.0;
            _tileLocCache.Clear();
        }

        public static void InvalidateLocationCache()
        {
            _tileLocCache.Clear();
        }

        /// <summary>2-2 驗收用：依突破者所在格分類（靈脈格或四鄰 1 格＝靈脈旁；沙漠地形；其他）。</summary>
        private static int ClassifyAttemptTile(Actor pActor)
        {
            try
            {
                WorldTile tile = pActor != null ? pActor.current_tile : null;
                if (tile == null) return 2;
                int key = (tile.y << 16) | (tile.x & 0xffff);
                byte cached;
                if (_tileLocCache.TryGetValue(key, out cached)) return cached;
                int loc = 2;
                if (QiMapSystem.IsVeinNear(tile)) loc = 0;
                else if (QiMapSystem.IsDesertTile(tile)) loc = 1;
                _tileLocCache[key] = (byte)loc;
                return loc;
            }
            catch { }
            return 2;
        }

        private static void RecordLocationAttempt(int pLocation, bool pSuccess)
        {
            if (pLocation == 0)
            {
                if (pSuccess) _veinSuccess++; else _veinFailure++;
            }
            else if (pLocation == 1)
            {
                if (pSuccess) _desertSuccess++; else _desertFailure++;
            }
            else
            {
                if (pSuccess) _otherSuccess++; else _otherFailure++;
            }
        }

        /// <summary>
        /// 2-2 驗收補助：每個有效修煉日累加該修士所在區位的「修士暴露日」。
        /// 每次嘗試的成功率是境界常數；靈脈旁的優勢是修煉速度快→單位時間嘗試次數多，
        /// 因此區位突破率以「成功次數／修士年（exposure）」呈現，才不會被固定的單次成功率掩蓋。
        /// </summary>
        public static void RecordExposure(Actor pActor, double pDays)
        {
            if (pDays <= 0.0) return;
            int loc = ClassifyAttemptTile(pActor);
            if (loc == 0) _veinExposureDays += pDays;
            else if (loc == 1) _desertExposureDays += pDays;
            else _otherExposureDays += pDays;
        }

        /// <summary>各區位突破成功／失敗（單次嘗試成功率）與換算成每修士年的突破成功速率。</summary>
        public static string LocationDebugSummary()
        {
            double veinRate = ExposureRate(_veinSuccess, _veinExposureDays);
            double desertRate = ExposureRate(_desertSuccess, _desertExposureDays);
            string ratio = desertRate > 0.0 ? (veinRate / desertRate).ToString("0.00") + "x" : "N/A";
            return "突破區位：靈脈旁=" + FormatRate(_veinSuccess, _veinFailure) +
                " 沙漠=" + FormatRate(_desertSuccess, _desertFailure) +
                " 其他=" + FormatRate(_otherSuccess, _otherFailure) +
                "｜突破速率：靈脈旁=" + veinRate.ToString("0.000") + "/修士年 沙漠=" + desertRate.ToString("0.000") +
                "/修士年 其他=" + ExposureRate(_otherSuccess, _otherExposureDays).ToString("0.000") +
                "/修士年（靈脈/沙漠=" + ratio + "）";
        }

        private static double ExposureRate(int pSuccess, double pExposureDays)
        {
            return pExposureDays > 0.0 ? pSuccess / (pExposureDays / 360.0) : 0.0;
        }

        private static string FormatRate(int pSuccess, int pFailure)
        {
            int total = pSuccess + pFailure;
            if (total <= 0) return "0/0";
            double rate = 100.0 * pSuccess / total;
            return pSuccess + "/" + total + "（" + rate.ToString("0.0") + "%）";
        }

        /// <summary>
        /// 嘗試為達門檻的修士突破（一次呼叫最多升一階）。回傳 true 表示有升階。
        /// </summary>
        public static bool TryBreakthrough(Actor pActor, CultivatorData pData, RealmDef pRealm)
        {
            if (pActor == null || pActor.data == null || pData == null || pRealm == null)
            {
                return false;
            }
            if (pData.cultivation < pRealm.RequiredCultivation)
            {
                return false;
            }
            if (pData.ascended)
            {
                pData.cultivation = pRealm.RequiredCultivation;
                return false;
            }

            // 大乘圓滿 → 渡劫 status（100% 自動）→ 飛升劫只判一次（30%）
            if (pRealm.Index >= RealmTable.MaxIndex)
            {
                pData.cultivation = pRealm.RequiredCultivation;
                bool already = false;
                try { already = pActor.hasStatus(Keys.StatusTribulation); } catch { }
                if (already)
                {
                    return false;
                }
                bool applied = StatusRegistry.ApplyTribulation(pActor);
                _tribulationTotal++;
                ModClass.LogInfo("[突破] actorId=" + pActor.data.id + " name=" + SafeName(pActor) +
                    " 大乘圓滿 → 渡劫 status 結果=" + applied + "，開始飛升劫判定（合計入渡劫 " + _tribulationTotal + " 次）");
                TribulationResult ascResult = TribulationSystem.TryTribulation(pActor, pData, RealmTable.MaxIndex, true, "飛升劫");
                if (ascResult == TribulationResult.Success)
                {
                    pData.ascended = true;
                    pData.guaranteedBreakthrough = false;
                    pData.cultivation = pRealm.RequiredCultivation;
                    ChronicleSystem.LogAscension(pActor);
                    ModClass.LogInfo("[飛升] 成功 actorId=" + pActor.data.id + " name=" + SafeName(pActor) +
                        " 渡過飛升劫（30%），白日飛升！");
                    return true;
                }
                ModClass.LogInfo("[飛升] 失敗 actorId=" + pActor.data.id + " name=" + SafeName(pActor) +
                    " 結果=" + ascResult + "，停留大乘（修為已扣減，需重新圓滿再渡劫）");
                return false;
            }

            double baseRate = pRealm.BreakthroughRate;
            // P5 平衡（B-55）：逐階倍率，低階收緊以在 100 年形成境界金字塔（見 XiuXianConfig 註解）。
            switch (pRealm.Index)
            {
                case 1: baseRate *= XiuXianConfig.BreakthroughScaleQiToFoundation; break;
                case 2: baseRate *= XiuXianConfig.BreakthroughScaleFoundationToGoldenCore; break;
                case 3: baseRate *= XiuXianConfig.BreakthroughScaleGoldenCoreToNascentSoul; break;
                case 4: baseRate *= XiuXianConfig.BreakthroughScaleNascentSoulToDeity; break;
            }
            if (baseRate <= 0.0)
            {
                return false;
            }
            float pillBonus = pData.breakthroughBonus;
            double rate = baseRate + pillBonus;
            if (rate > 0.99) rate = 0.99;
            // 丹藥加成只在本次突破判定生效（無論成敗都消耗）
            pData.breakthroughBonus = 0f;

            int attemptLocation = ClassifyAttemptTile(pActor);
            bool guaranteed = pData.guaranteedBreakthrough;
            if (guaranteed || _rng.NextDouble() <= rate)
            {
                double leftover = pData.cultivation - pRealm.RequiredCultivation;
                int nextIndex = pRealm.Index + 1;
                RealmDef next = RealmTable.Get(nextIndex);
                bool needsTribulation = nextIndex == 3 || nextIndex == 4;
                if (needsTribulation)
                {
                    TribulationResult trib = TribulationSystem.TryTribulation(pActor, pData, nextIndex, false, "突破");
                    if (trib != TribulationResult.Success)
                    {
                        ModClass.LogInfo("[突破] " + pRealm.Id + " → " + next.Id + " 獲准突破但天劫未過（" +
                            trib + "），停留 " + pRealm.Id + "（丹藥加成=" + (pillBonus * 100.0).ToString("0") + "%）");
                        return false;
                    }
                }
                bool traitOk = TraitRegistry.ApplyRealmAndLifespan(pActor, nextIndex);
                if (!traitOk)
                {
                    // trait 套用失敗：不推進側表，嘗試把原本的境界 trait 補回，下一次每日結算再試
                    TraitRegistry.ApplyRealm(pActor, pRealm.Index);
                    ModClass.LogWarning("[突破] 升階取消：境界 trait 套用失敗 actorId=" + pActor.data.id +
                        " name=" + SafeName(pActor) + " " + pRealm.Id + " → " + next.Id + "，側表維持原境界");
                    return false;
                }
                SideTableSystem.SetRealmAndCultivation(pData, nextIndex, leftover);
                if (guaranteed)
                {
                    pData.guaranteedBreakthrough = false;
                }
                _successTotal++;
                RecordLocationAttempt(attemptLocation, true);
                ModClass.LogInfo("[突破] 成功：actorId=" + pActor.data.id + " name=" + SafeName(pActor) +
                    " " + pRealm.Id + " → " + next.Id + "（機率=" + rate.ToString("0.##") +
                    (guaranteed ? "，仙緣必定成功（已消耗）" : "") +
                    (pillBonus > 0f ? "，其中丹藥+" + (pillBonus * 100.0).ToString("0") + "%" : "") +
                    "，剩餘修為=" + leftover.ToString("0.0") + "，壽元→" + next.Lifespan +
                    "，trait=" + traitOk + (needsTribulation ? "，已渡天劫" : "") +
                    "，累計成功=" + _successTotal + "）");
                if (needsTribulation)
                {
                    ChronicleSystem.LogTribulationSuccess(pActor, next);
                }
                else
                {
                    ChronicleSystem.LogBreakthrough(pActor, next);
                }
                return true;
            }

            double lossRate = XiuXianConfig.BreakthroughLossMin +
                (XiuXianConfig.BreakthroughLossMax - XiuXianConfig.BreakthroughLossMin) * _rng.NextDouble();
            double before = pData.cultivation;
            double loss = before * lossRate;
            SideTableSystem.AddCultivationDeferred(pData, -loss);
            _failureTotal++;
            _failureLogs++;
            RecordLocationAttempt(attemptLocation, false);
            bool deviation = false;
            double devChance = XiuXianConfig.BreakthroughQiDeviationChance + SectSystem.GetQiDeviationChanceBonus(pActor);
            if (devChance > 1.0) devChance = 1.0;
            if (_rng.NextDouble() < devChance)
            {
                TribulationSystem.ApplyQiDeviationNow(pActor, pData, "突破失敗");
                deviation = true;
            }
            if (_failureLogs <= 10 || (_failureLogs % 100) == 0)
            {
                ModClass.LogInfo("[突破] 失敗：actorId=" + pActor.data.id + " name=" + SafeName(pActor) +
                    " 停留 " + pRealm.Id + "，修為 " + before.ToString("0.0") + " → " + pData.cultivation.ToString("0.0") +
                    "（損失 " + (lossRate * 100.0).ToString("0.0") + "%）走火入魔=" + deviation +
                    " 累計失敗=" + _failureTotal);
            }
            return false;
        }

        private static string SafeName(Actor pActor)
        {
            try { return pActor.getName() ?? "?"; } catch { return "?"; }
        }
    }
}