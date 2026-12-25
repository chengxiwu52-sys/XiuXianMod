using System;
using XiuXianMod.Core;

namespace XiuXianMod.Content.Powers
{
    /// <summary>神力共用的點擊目標解析：從被點的那一格找存活單位。</summary>
    internal static class PowerHelpers
    {
        /// <summary>
        /// 找 pTile 上的存活單位：優先智慧生物、其次任一存活單位；都沒有回 null。
        /// </summary>
        public static Actor FindActorOnTile(WorldTile pTile)
        {
            try
            {
                if (pTile == null)
                {
                    return null;
                }
                // 1) 先看該格自己的單位清單
                Actor onTile = FindInTileList(pTile);
                if (onTile != null)
                {
                    return onTile;
                }
                // 2) 後備：掃存活清單，挑 current_tile 落在點擊格附近（半徑 8 格）的單位。
                //    遊戲把單位移出格子時 _units 有時還沒同步（實測都拿到 0），只查 _units 會常常找不到；
                //    地圖縮到最小時 1 格只有約 2 像素，點選單位也不該要求像素級精準，所以給 8 格緩衝。
                MapBox world = MapBox.instance;
                if (world == null || world.units == null || world.units.units_only_alive == null)
                {
                    return null;
                }
                var aliveList = world.units.units_only_alive;
                Actor bestSapient = null;
                Actor bestOther = null;
                int bestSapientDist = int.MaxValue;
                int bestOtherDist = int.MaxValue;
                for (int i = 0; i < aliveList.Count; i++)
                {
                    Actor a = aliveList[i];
                    if (a == null || a.data == null || !a.isAlive() || a.current_tile == null)
                    {
                        continue;
                    }
                    int dx = a.current_tile.x - pTile.x;
                    int dy = a.current_tile.y - pTile.y;
                    int distSq = dx * dx + dy * dy;
                    if (distSq > SearchRadiusSq)
                    {
                        continue;
                    }
                    if (a.isSapient())
                    {
                        if (distSq < bestSapientDist)
                        {
                            bestSapientDist = distSq;
                            bestSapient = a;
                        }
                    }
                    else if (distSq < bestOtherDist)
                    {
                        bestOtherDist = distSq;
                        bestOther = a;
                    }
                }
                if (bestSapient != null)
                {
                    return bestSapient;
                }
                if (bestOther != null)
                {
                    return bestOther;
                }
                LogNoUnitDiagnostic(pTile, aliveList.Count);
                return null;
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[Power] FindActorOnTile 例外：" + e.Message);
                return null;
            }
        }

        private static int _diagLogs;

        /// <summary>找不到單位時的除錯輸出（最多前 8 次）：看存活清單的座標分佈，方便對座標。</summary>
        private static void LogNoUnitDiagnostic(WorldTile pTile, int pAliveCount)
        {
            try
            {
                if (_diagLogs >= 20)
                {
                    return;
                }
                _diagLogs++;
                MapBox world = MapBox.instance;
                if (world == null || world.units == null || world.units.units_only_alive == null)
                {
                    return;
                }
                var list = world.units.units_only_alive;
                Actor nearest = null;
                int nearestDistSq = int.MaxValue;
                for (int i = 0; i < list.Count; i++)
                {
                    Actor a = list[i];
                    if (a == null || a.data == null || !a.isAlive() || a.current_tile == null)
                    {
                        continue;
                    }
                    int ddx = a.current_tile.x - pTile.x;
                    int ddy = a.current_tile.y - pTile.y;
                    int d2 = ddx * ddx + ddy * ddy;
                    if (d2 < nearestDistSq)
                    {
                        nearestDistSq = d2;
                        nearest = a;
                    }
                }
                string nearestTxt = nearest == null ? "無" : nearest.getName() + " id=" + nearest.data.id +
                    " tile=(" + nearest.current_tile.x + "," + nearest.current_tile.y + ") 距離平方=" + nearestDistSq;
                ModClass.LogInfo("[Power] 找不到單位 diag：tile=(" + pTile.x + "," + pTile.y + ") tile._units=" +
                    (pTile._units == null ? "null" : pTile._units.Count.ToString()) + " alive=" + list.Count + " 最近存活=" + nearestTxt);
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[Power] LogNoUnitDiagnostic 例外：" + e.Message);
            }
        }

        /// <summary>附近搜尋的半徑平方（8 格）。</summary>
        private const int SearchRadiusSq = 64;

        /// <summary>從 WorldTile._units 找存活單位：優先智慧生物、其次任一存活單位。</summary>
        private static Actor FindInTileList(WorldTile pTile)
        {
            try
            {
                if (pTile._units == null || pTile._units.Count == 0)
                {
                    return null;
                }
                Actor fallback = null;
                var units = pTile._units;
                for (int i = units.Count - 1; i >= 0; i--)
                {
                    Actor a = units[i];
                    if (a == null || a.data == null || !a.isAlive())
                    {
                        continue;
                    }
                    if (a.isSapient())
                    {
                        return a;
                    }
                    if (fallback == null)
                    {
                        fallback = a;
                    }
                }
                return fallback;
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[Power] FindInTileList 例外：" + e.Message);
                return null;
            }
        }
    }
}