using System;
using System.Collections.Generic;
using NeoModLoader.General;
using NeoModLoader.General.UI.Tab;
using XiuXianMod.Core;
using XiuXianMod.Data;

namespace XiuXianMod.Content.Powers
{
    /// <summary>
    /// 「修仙」分頁的唯一入口（P0 測試神力＋P1a 神力共用同一個分頁與版面）。
    /// 規則：必須「先註冊 GodPower，再呼叫 AddButton」；分頁第一次用到時才建立（失敗只記 log）。
    /// 分組只有一個 "cultivation"：P0 測試神力與 P1a 三顆神力都放同一組（4 顆自動排成 2×2）。
    /// 原本分 test / cultivation 兩組時，NML 只讓第二組（右下兩顆）能點、上面一排點不動；
    /// 同一組就沒有這個問題（P0 單一按鈕時也是同一組、可點）。
    /// </summary>
    public static class PowerTab
    {
        public const string GroupCultivation = "cultivation"; // 查看修士／賜予靈根／測試推進＋P0 測試神力
        public const string GroupTest = GroupCultivation;     // P0 測試神力沿用此常數，與 P1a 同組

        private static PowersTab _tab;

        /// <summary>取得（必要時建立）「修仙」分頁；失敗回 null。</summary>
        public static PowersTab EnsureTab()
        {
            if (_tab != null)
            {
                return _tab;
            }
            try
            {
                _tab = TabManager.CreateTab(
                    XiuXianConfig.TabId,
                    Keys.TabTitleXiuXian,
                    Keys.TabDescXiuXian,
                    ArtAssets.Get(XiuXianConfig.TabIconPath, XiuXianConfig.FallbackTabIconPath));
                if (_tab == null)
                {
                    ModClass.LogError("建立分頁失敗：TabManager.CreateTab 回傳 null（id=" + XiuXianConfig.TabId + "）");
                    return null;
                }
                // 注意：NML 的分頁版面只能設定一次（之後再 SetLayout 會報 "layout cannot be changed"），
                // 所以這裡一次把所有分組寫死；AddButton 只負責往既有分組加按鈕。
                _tab.SetLayout(new List<string> { GroupCultivation });
            }
            catch (Exception e)
            {
                ModClass.LogError("建立分頁例外：" + e);
                _tab = null;
            }
            return _tab;
        }

        /// <summary>建立神力按鈕並放進分組。神力本身必須先 AssetManager.powers.add 過。失敗回 null。</summary>
        public static PowerButton AddButton(string pGroupId, string pPowerId, string pIconPath)
        {
            PowersTab tab = EnsureTab();
            if (tab == null)
            {
                return null;
            }
            try
            {
                PowerButton button = PowerButtonCreator.CreateGodPowerButton(
                    pPowerId,
                    ArtAssets.Get(pIconPath, XiuXianConfig.FallbackPowerIconPath));
                if (button == null)
                {
                    ModClass.LogError("建立神力按鈕失敗：CreateGodPowerButton 回傳 null（powerId=" + pPowerId + "）");
                    return null;
                }
                tab.AddPowerButton(pGroupId, button);
                tab.UpdateLayout();
                ModClass.LogInfo("神力按鈕已加入分頁：" + XiuXianConfig.TabId + " / " + pGroupId + " / " + pPowerId);
                return button;
            }
            catch (Exception e)
            {
                ModClass.LogError("加入神力按鈕例外（powerId=" + pPowerId + "）：" + e);
                return null;
            }
        }
    }
}