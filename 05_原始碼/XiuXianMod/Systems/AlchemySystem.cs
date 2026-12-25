using System;
using XiuXianMod.Core;
using XiuXianMod.Data;

namespace XiuXianMod.Systems
{
    /// <summary>
    /// P3 簡化丹藥（定稿 §3.2／§3.3／§3.5）：
    ///   - 原版沒有消耗品背包，丹藥不做成物品；用側表計數 pillsTaken ＋ buff breakthroughBonus 表示。
    ///   - 賜丹神力：直接提升修為並增加下次突破成功率（消耗型 buff，突破判定時歸零）。
    ///   - AlchemySystem（靈草→丹藥簡化）：修士所在格周圍 N 格靈草格計數＝煉丹產能（不消耗植株），
    ///     每日小機率自動煉出一顆聚氣丹（+少量修為與突破加成），讓丹藥成為可持續玩法。
    /// </summary>
    public static class AlchemySystem
    {
        private static readonly Random _rng = new Random();
        private static int _pillsGranted;
        private static int _autoRefined;
        private static int _autoLogs;

        public static int PillsGranted { get { return _pillsGranted; } }
        public static int AutoRefined { get { return _autoRefined; } }

        public static void Init()
        {
            ResetCounters();
            ModClass.LogInfo("[丹藥] AlchemySystem 初始化完成（賜丹 +" + XiuXianConfig.PillCultivationGain.ToString("0") +
                " 修為、突破率 +" + (XiuXianConfig.PillBreakthroughBonus * 100.0).ToString("0") +
                "%（上限 +" + (XiuXianConfig.PillBreakthroughBonusMax * 100.0).ToString("0") +
                "%）；靈草煉丹半徑=" + XiuXianConfig.AlchemyGrassSearchRadius + "）");
        }

        public static void ResetCounters()
        {
            _pillsGranted = 0;
            _autoRefined = 0;
            _autoLogs = 0;
        }

        /// <summary>賜丹神力：直接提升修為＋增加下次突破成功率（不建立物品）。</summary>
        public static bool GrantPill(Actor pActor, CultivatorData pData)
        {
            if (pActor == null || pActor.data == null || pData == null)
            {
                return false;
            }
            double before = pData.cultivation;
            SideTableSystem.AddCultivationDeferred(pData, XiuXianConfig.PillCultivationGain);
            float maxBonus = (float)XiuXianConfig.PillBreakthroughBonusMax;
            float oldBonus = pData.breakthroughBonus;
            float nextBonus = oldBonus + (float)XiuXianConfig.PillBreakthroughBonus;
            if (nextBonus > maxBonus) nextBonus = maxBonus;
            if (nextBonus < 0f) nextBonus = 0f;
            pData.breakthroughBonus = nextBonus;
            pData.pillsTaken++;
            _pillsGranted++;
            ModClass.LogInfo("[丹藥] 賜丹 actorId=" + pActor.data.id + " name=" + SafeName(pActor) +
                " 修為 " + before.ToString("0.0") + " → " + pData.cultivation.ToString("0.0") +
                "、突破加成 +" + (oldBonus * 100.0).ToString("0") + "% → +" + (nextBonus * 100.0).ToString("0") +
                "%（第 " + pData.pillsTaken + " 顆，累計賜丹=" + _pillsGranted + "）");
            return true;
        }

        /// <summary>
        /// 每日簡化煉丹：只對「所在格半徑 N 格有靈草」的修士生效；先用 rng 粗篩（rng &gt; 上限直接跳過）避免每日全圖掃格。
        /// 回傳 true 表示本日煉出一顆丹（已直接計入側表）。
        /// </summary>
        public static bool TryDailyRefine(Actor pActor, CultivatorData pData, WorldTile pTile, double pRng)
        {
            if (pActor == null || pData == null || pTile == null || pData.ascended)
            {
                return false;
            }
            int radius = XiuXianConfig.AlchemyGrassSearchRadius;
            int maxCells = (radius * 2 + 1) * (radius * 2 + 1);
            double alchChanceMult = SectSystem.GetAlchemyChanceMultiplier(pActor);
            double maxChance = maxCells * XiuXianConfig.AlchemyChancePerGrassPerDay * alchChanceMult;
            if (pRng >= maxChance)
            {
                return false;
            }
            int grass = CountGrassAround(pTile, radius);
            if (grass <= 0)
            {
                return false;
            }
            double chance = grass * XiuXianConfig.AlchemyChancePerGrassPerDay * alchChanceMult;
            if (pRng >= chance)
            {
                return false;
            }
            double before = pData.cultivation;
            SideTableSystem.AddCultivationDeferred(pData, XiuXianConfig.AlchemyCultivationGain * SectSystem.GetAlchemyGainMultiplier(pActor));
            float maxBonus = (float)XiuXianConfig.PillBreakthroughBonusMax;
            float oldBonus = pData.breakthroughBonus;
            float nextBonus = oldBonus + (float)XiuXianConfig.AlchemyBreakthroughBonus;
            if (nextBonus > maxBonus) nextBonus = maxBonus;
            if (nextBonus < 0f) nextBonus = 0f;
            pData.breakthroughBonus = nextBonus;
            pData.pillsTaken++;
            _autoRefined++;
            _autoLogs++;
            if (_autoLogs <= 10 || (_autoLogs % 100) == 0)
            {
                ModClass.LogInfo("[丹藥] 靈草煉丹 actorId=" + pActor.data.id + " name=" + SafeName(pActor) +
                    " 周圍靈草=" + grass + " 修為 " + before.ToString("0.0") + " → " + pData.cultivation.ToString("0.0") +
                    "、突破加成 +" + (nextBonus * 100.0).ToString("0") + "%（累計自動煉丹=" + _autoRefined + "）");
            }
            return true;
        }

        private static int CountGrassAround(WorldTile pCenter, int pRadius)
        {
            int count = 0;
            try
            {
                MapBox world = MapBox.instance;
                if (world == null || world.tiles_map == null)
                {
                    return 0;
                }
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
                        if (t != null && QiMapSystem.HasGrass(t))
                        {
                            count++;
                        }
                    }
                }
            }
            catch
            {
                return count;
            }
            return count;
        }

        private static string SafeName(Actor pActor)
        {
            try { return pActor.getName() ?? "?"; } catch { return "?"; }
        }

        public static string DebugSummary()
        {
            return "賜丹=" + _pillsGranted + " 靈草煉丹=" + _autoRefined;
        }
    }
}