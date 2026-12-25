using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace XiuXianMod.Core
{
    /// <summary>
    /// P4 前置 spike（僅 dev_test.txt 含 p4_spike=1 時啟用，正式版不建立 dev_test.txt 即不啟用）：
    /// 驗證自訂修仙文化特質能否動態註冊到 AssetManager.culture_traits，供 P4 文化特質路線評估。
    /// 不新增玩法邏輯、不改任何公式。
    /// </summary>
    public static class P4Preflight
    {
        public const string CultureTraitId = "xxm_culture_spike";

        private static bool _checked;
        private static bool _registered;

        public static bool Registered { get { return _registered; } }

        /// <summary>讀取 Mods/XiuXianMod/dev_test.txt 是否含非 0 的 p4_spike=。</summary>
        public static bool IsDevRequested()
        {
            try
            {
                string root = Path.GetDirectoryName(Application.dataPath);
                string path = Path.Combine(Path.Combine(Path.Combine(root, "Mods"), "XiuXianMod"), "dev_test.txt");
                if (!File.Exists(path))
                {
                    return false;
                }
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = (lines[i] ?? "").Trim();
                    if (line.Length == 0 || line.StartsWith("#")) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq).Trim().ToLowerInvariant();
                    string v = line.Substring(eq + 1).Trim().ToLowerInvariant();
                    if (k == "p4_spike")
                    {
                        int n;
                        return int.TryParse(v, out n) ? n != 0 : (v != "" && v != "0" && v != "false");
                    }
                }
            }
            catch (Exception e)
            {
                ModClass.LogWarning("[P4Spike] 讀取 dev_test.txt 失敗：" + e.Message);
            }
            return false;
        }

        public static void Init()
        {
            if (!IsDevRequested())
            {
                return;
            }
            EnsureCultureTrait();
        }

        /// <summary>註冊自訂修仙文化特質（id=xxm_culture_spike）；已存在則沿用。</summary>
        public static bool EnsureCultureTrait()
        {
            if (_checked)
            {
                return _registered;
            }
            _checked = true;
            try
            {
                if (AssetManager.culture_traits.has(CultureTraitId))
                {
                    _registered = true;
                    ModClass.LogInfo("[P4Spike] 文化特質已存在，沿用：" + CultureTraitId);
                    return true;
                }

                CultureTrait t = new CultureTrait();
                t.id = CultureTraitId;
                t.has_locales = false;
                t.has_localized_id = false;
                t.has_description_1 = false;
                t.has_description_2 = false;
                t.rarity = Rarity.R0_Normal;
                t.spawn_random_trait_allowed = false;
                t.spawn_random_rate = 0;
                t.needs_to_be_explored = false;
                t.show_in_meta_editor = false;
                t.show_for_unlockables_ui = false;
                t.can_be_in_book = false;
                t.can_be_given = true;
                t.can_be_removed = true;
                t.base_stats = new BaseStats();

                string icon = "";
                string group = "";
                try
                {
                    var list = AssetManager.culture_traits.list;
                    if (list != null)
                    {
                        for (int i = 0; i < list.Count; i++)
                        {
                            CultureTrait src = list[i];
                            if (src == null) continue;
                            if (string.IsNullOrEmpty(icon) && !string.IsNullOrEmpty(src.path_icon)) icon = src.path_icon;
                            if (string.IsNullOrEmpty(group) && !string.IsNullOrEmpty(src.group_id)) group = src.group_id;
                            if (!string.IsNullOrEmpty(icon) && !string.IsNullOrEmpty(group)) break;
                        }
                    }
                }
                catch (Exception e)
                {
                    ModClass.LogWarning("[P4Spike] 取原版文化特質模板欄位失敗：" + e.Message);
                }
                t.path_icon = icon;
                t.group_id = group;

                CultureTrait added = AssetManager.culture_traits.add(t);
                _registered = added != null && AssetManager.culture_traits.has(CultureTraitId);
                ModClass.LogInfo("[P4Spike] 文化特質註冊：id=" + CultureTraitId + " 結果=" + _registered +
                    " 原版圖示=" + (string.IsNullOrEmpty(icon) ? "（無）" : icon) + " 分組=" + (string.IsNullOrEmpty(group) ? "（無）" : group) +
                    " 原版文化特質數=" + (AssetManager.culture_traits.list != null ? AssetManager.culture_traits.list.Count : -1));
                return _registered;
            }
            catch (Exception e)
            {
                _registered = false;
                ModClass.LogError("[P4Spike] 文化特質註冊例外：" + e);
                return false;
            }
        }
    }
}