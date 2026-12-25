namespace XiuXianMod.Systems
{
    /// <summary>
    /// P1b 開發快進工具：提供一個可切換的修煉倍率（×1 ↔ ×10），只影響 CultivationSystem 的每日累積。
    /// 由神力按鈕「開發快進」切換；P1b 驗收「倍率 ×10 時 5 分鐘內出現練氣→築基」使用。
    /// 不寫進存檔（重開遊戲回到 ×1），避免忘記關掉影響正式數值。
    /// </summary>
    public static class FastForwardTool
    {
        private static bool _fast;

        public static bool IsFast
        {
            get { return _fast; }
        }

        public static double Multiplier
        {
            get { return _fast ? Core.XiuXianConfig.DevFastMultiplier : 1.0; }
        }

        /// <summary>切換倍率，回傳切換後是否為快進（true＝×10）。</summary>
        public static bool Toggle()
        {
            _fast = !_fast;
            Core.ModClass.LogInfo("[FastForward] 開發修煉倍率切換為 ×" + Multiplier.ToString("0.#"));
            return _fast;
        }

        public static void Reset()
        {
            _fast = Core.XiuXianConfig.DevFastForwardAutoStart;
            if (_fast)
            {
                Core.ModClass.LogInfo("[FastForward] 測試設定 DevFastForwardAutoStart=true：開機即以 ×" + Multiplier.ToString("0.#") + " 運行");
            }
        }
    }
}