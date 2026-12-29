using System;
using XiuXianMod.Core;
using XiuXianMod.Data;

namespace XiuXianMod.Content.StatusEffects
{
    /// <summary>
    /// 狀態效果註冊：渡劫（P1a）＋走火入魔（P3）。
    /// 定稿 §3.3：渡劫是大乘圓滿→飛升之間的短暫狀態，用 status effect 表示，不另建 trait；
    /// 走火入魔亦以 status 標記（實際修煉減半／攻擊同陣營由側表 qiDeviationDays 控制）。
    /// </summary>
    public static class StatusRegistry
    {
        private static bool _registered;
        private static StatusAsset _tribulation;
        private static StatusAsset _qiDeviation;

        public static StatusAsset TribulationAsset
        {
            get { return _tribulation; }
        }

        public static StatusAsset QiDeviationAsset
        {
            get { return _qiDeviation; }
        }

        public static bool RegisterAll()
        {
            if (_registered)
            {
                return true;
            }
            try
            {
                _tribulation = EnsureStatus(Keys.StatusTribulation, Keys.StatusTribulationLocale,
                    Keys.StatusTribulationDescLocale, XiuXianConfig.StatusTribulationDuration);
                _qiDeviation = EnsureStatus(Keys.StatusQiDeviation, Keys.StatusQiDeviationLocale,
                    Keys.StatusQiDeviationDescLocale, XiuXianConfig.StatusQiDeviationDuration);
                _registered = _tribulation != null && _qiDeviation != null;
                ModClass.LogInfo("[Status] 狀態註冊完成：渡劫=" + (_tribulation != null) +
                    "、走火入魔=" + (_qiDeviation != null));
                return _registered;
            }
            catch (Exception e)
            {
                ModClass.LogError("[Status] RegisterAll 例外：" + e);
                return false;
            }
        }

        private static StatusAsset EnsureStatus(string pId, string pLocale, string pDescLocale, float pDuration)
        {
            if (AssetManager.status.has(pId))
            {
                StatusAsset existing = AssetManager.status.get(pId);
                ModClass.LogInfo("[Status] status 已存在，沿用：" + pId);
                return existing;
            }

            StatusAsset s = new StatusAsset();
            s.id = pId;
            s.locale_id = pLocale;
            s.locale_description = pDescLocale;
            // 美術專項 M3：渡劫／走火入魔都用自訂圖示；ArtAssets 找不到時退回原版狀態圖示。
            string fallbackIcon = FindVanillaStatusIcon();
            string customIconPath = null;
            if (pId == Keys.StatusTribulation)
            {
                customIconPath = XiuXianConfig.StatusTribulationIconPath;
            }
            else if (pId == Keys.StatusQiDeviation)
            {
                customIconPath = XiuXianConfig.StatusQiDeviationIconPath;
            }
            s.path_icon = !string.IsNullOrEmpty(customIconPath)
                ? ArtAssets.PathIcon(customIconPath, fallbackIcon)
                : fallbackIcon;
            s.duration = pDuration;
            s.tier = StatusTier.Advanced;
            s.can_be_cured = false;
            s.allow_timer_reset = true;
            s.need_visual_render = false;
            s.opposite_traits = new string[0];
            s.opposite_status = new string[0];
            s.remove_status = new string[0];
            s.base_stats = new BaseStats();

            AssetManager.status.add(s);
            ModClass.LogInfo("[Status] status 註冊完成：id=" + s.id + " duration=" + s.duration +
                " icon=" + (string.IsNullOrEmpty(s.path_icon) ? "（無）" : s.path_icon));
            return s;
        }

        private static string FindVanillaStatusIcon()
        {
            try
            {
                var list = AssetManager.status.list;
                if (list != null)
                {
                    // 優先借「燃燒」這類明顯的狀態圖示；沒有就取第一個有圖的
                    StatusAsset preferred = AssetManager.status.get("burning");
                    if (preferred != null && !string.IsNullOrEmpty(preferred.path_icon))
                    {
                        return preferred.path_icon;
                    }
                    for (int i = 0; i < list.Count; i++)
                    {
                        StatusAsset st = list[i];
                        if (st != null && !string.IsNullOrEmpty(st.path_icon))
                        {
                            return st.path_icon;
                        }
                    }
                }
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[Status] 找原版 status 圖示失敗：" + e.Message);
            }
            return "";
        }

        /// <summary>對角色掛上渡劫狀態（用來模擬大乘圓滿／P1a 測試）。</summary>
        public static bool ApplyTribulation(Actor pActor, float pDuration = -1f)
        {
            try
            {
                if (pActor == null || pActor.data == null)
                {
                    return false;
                }
                if (!_registered || _tribulation == null)
                {
                    ModClass.LogWarning("[Status] ApplyTribulation：渡劫 status 尚未註冊");
                    return false;
                }
                float duration = pDuration > 0f ? pDuration : _tribulation.duration;
                bool ok = pActor.addStatusEffect(_tribulation, duration, false);
                ModClass.LogInfo("[Status] 掛渡劫狀態：actorId=" + pActor.data.id + " duration=" + duration + " 結果=" + ok);
                return ok;
            }
            catch (Exception e)
            {
                ModClass.LogError("[Status] ApplyTribulation 例外：" + e);
                return false;
            }
        }

        /// <summary>對角色掛上走火入魔狀態（顯示用；實際效果由側表 qiDeviationDays 控制）。</summary>
        public static bool ApplyQiDeviation(Actor pActor, float pDuration = -1f)
        {
            try
            {
                if (pActor == null || pActor.data == null)
                {
                    return false;
                }
                if (_qiDeviation == null)
                {
                    _qiDeviation = EnsureStatus(Keys.StatusQiDeviation, Keys.StatusQiDeviationLocale,
                        Keys.StatusQiDeviationDescLocale, XiuXianConfig.StatusQiDeviationDuration);
                }
                if (_qiDeviation == null)
                {
                    ModClass.LogWarning("[Status] ApplyQiDeviation：走火入魔 status 尚未註冊");
                    return false;
                }
                float duration = pDuration > 0f ? pDuration : _qiDeviation.duration;
                bool ok = pActor.addStatusEffect(_qiDeviation, duration, false);
                ModClass.LogInfo("[Status] 掛走火入魔狀態：actorId=" + pActor.data.id + " duration=" + duration + " 結果=" + ok);
                return ok;
            }
            catch (Exception e)
            {
                ModClass.LogError("[Status] ApplyQiDeviation 例外：" + e);
                return false;
            }
        }
    }
}