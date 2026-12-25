using System;
using XiuXianMod.Core;
using XiuXianMod.Data;
using XiuXianMod.Systems;

namespace XiuXianMod.Content.Powers
{
    /// <summary>
    /// P1b 開發快進神力：點一下切換修煉倍率 ×1 ↔ ×10（FastForwardTool）。
    /// 給驗收「倍率 ×10 時 5 分鐘內出現練氣→築基」使用；不消耗、不改角色資料，狀態記在記憶體。
    /// </summary>
    public static class FastForwardPower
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
                    power.id = Keys.PowerFastForward;
                    power.name = Keys.PowerFastForward;
                    power.click_action = new PowerActionWithID(OnPowerClicked);
                    AssetManager.powers.add(power);
                    _powerAdded = true;
                    ModClass.LogInfo("GodPower 已註冊：" + power.id);
                }
                PowerButton button = PowerTab.AddButton(PowerTab.GroupCultivation, Keys.PowerFastForward, XiuXianConfig.PowerFastForwardIconPath);
                if (button == null)
                {
                    return false;
                }
                _registered = true;
                return true;
            }
            catch (Exception e)
            {
                ModClass.LogError("[開發快進] Register 例外：" + e);
                return false;
            }
        }

        private static bool OnPowerClicked(WorldTile pTile, string pPowerID)
        {
            try
            {
                bool fast = FastForwardTool.Toggle();
                ModClass.LogInfo("[開發快進] 神力點擊：修煉倍率 ×" + FastForwardTool.Multiplier.ToString("0.#") +
                    "（fast=" + fast + "）｜" + CultivationSystem.DebugSummary());
                return true;
            }
            catch (Exception e)
            {
                ModClass.LogError("[開發快進] OnPowerClicked 例外：" + e);
                return false;
            }
        }
    }
}