using System;
using NeoModLoader.General;
using NeoModLoader.General.UI.Tab;
using XiuXianMod.Core;
using XiuXianMod.Data;

namespace XiuXianMod.Content.Powers
{
    /// <summary>
    /// P0 驗收用的測試神力：
    ///   1. 註冊一個 GodPower（點選神力按鈕後，在世界任意位置點一下 → 觸發 click_action → 印 Player.log）
    ///   2. 建立「修仙」分頁（P1a 起與修仙相關的神力共用，見 PowerTab），把測試按鈕放進去
    /// 注意：必須「先註冊 GodPower，再建立對應按鈕」，順序反了按鈕會抓不到神力。
    /// </summary>
    public static class TestPower
    {
        /// <summary>分頁內按鈕分組 id（沿用 PowerTab.GroupTest）。</summary>
        public const string TabGroupId = PowerTab.GroupTest;
        private static bool _powerAdded;
        private static bool _registered;

        /// <summary>註冊測試神力與分頁按鈕；任何一步失敗都回傳 false（呼叫端據此決定要不要記「初始化完成」）。</summary>
        public static bool Register()
        {
            if (_registered)
            {
                return true;
            }

            // 1) 註冊 GodPower（必須在建立按鈕之前）
            //    用 _powerAdded 記住已加入：若下面的分頁／按鈕建立失敗而之後又呼叫 Register()，
            //    不會再 AssetManager.powers.add 一次同名 power。
            if (!_powerAdded)
            {
                GodPower power = new GodPower();
                power.id = Keys.PowerTest;
                power.name = Keys.PowerTest; // 本地化 key：xiuxian_test_power / xiuxian_test_power_description
                power.click_action = new PowerActionWithID(OnPowerClicked);
                AssetManager.powers.add(power);
                _powerAdded = true;
                ModClass.LogInfo("GodPower 已註冊：" + power.id);
            }

            // 2) 建立神力按鈕並放進分頁分組（分頁由 PowerTab 統一建立）
            PowerButton button = PowerTab.AddButton(PowerTab.GroupTest, Keys.PowerTest, XiuXianConfig.PowerTestIconPath);
            if (button == null)
            {
                return false;
            }

            _registered = true;
            return true;
        }

        /// <summary>玩家在世界格子上點擊時由遊戲呼叫（PowerActionWithID 簽章：bool (WorldTile, string)）。</summary>
        private static bool OnPowerClicked(WorldTile pTile, string pPowerID)
        {
            try
            {
                string where = pTile == null ? "（無格資料）" : "(" + pTile.x + "," + pTile.y + ")";
                ModClass.LogInfo(
                    "★ P0 測試神力已觸發！" + ModClass.TestMessage +
                    " 位置=" + where +
                    " 時間=" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                return true;
            }
            catch (Exception e)
            {
                ModClass.LogError("OnPowerClicked 例外：" + e);
                return false;
            }
        }
    }
}