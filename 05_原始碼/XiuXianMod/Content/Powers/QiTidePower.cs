using System;
using XiuXianMod.Core;
using XiuXianMod.Data;
using XiuXianMod.Systems;

namespace XiuXianMod.Content.Powers
{
    /// <summary>
    /// P2 靈氣潮汐世界法則開關（定稿 §3.2／§3.5：世界法則，不是神力干預）。
    /// 這裡只借用「修仙」分頁的按鈕當入口：點一下切換世界的靈氣潮汐（開＝可恢復＋擴散；關＝只耗不補、末法），
    /// 法則狀態存在 MapStats.custom_data（xxm_qi_tide），跟世界存檔走。
    /// </summary>
    public static class QiTidePower
    {
        private static bool _powerAdded;
        private static bool _registered;

        public static bool Register()
        {
            if (_registered)
            {
                return true;
            }
            try
            {
                if (!_powerAdded)
                {
                    GodPower power = new GodPower();
                    power.id = Keys.PowerQiTide;
                    power.name = Keys.PowerQiTide;
                    power.click_action = new PowerActionWithID(OnPowerClicked);
                    AssetManager.powers.add(power);
                    _powerAdded = true;
                    ModClass.LogInfo("GodPower 已註冊：" + power.id);
                }
                PowerButton button = PowerTab.AddButton(PowerTab.GroupCultivation, Keys.PowerQiTide, XiuXianConfig.PowerQiTideIconPath);
                if (button == null)
                {
                    return false;
                }
                _registered = true;
                return true;
            }
            catch (Exception e)
            {
                ModClass.LogError("[靈氣潮汐] Register 例外：" + e);
                return false;
            }
        }

        private static bool OnPowerClicked(WorldTile pTile, string pPowerID)
        {
            try
            {
                if (MapBox.instance != null)
                {
                    QiMapSystem.EnsureInitialized(MapBox.instance);
                }
                bool next = !QiMapSystem.QiTideEnabled;
                return QiMapSystem.SetQiTide(next, "world-law-button");
            }
            catch (Exception e)
            {
                ModClass.LogError("[靈氣潮汐] OnPowerClicked 例外：" + e);
                return false;
            }
        }
    }
}