using System;
using System.Collections.Generic;
using System.IO;
using NeoModLoader.General;
using UnityEngine;

namespace XiuXianMod.Core
{
    /// <summary>
    /// 美術資產統一入口（美術專項計劃書 v1.6 §4.1）。
    /// 取圖順序：① NML 由 GameResources/sprites.json 載入的自訂 Sprite（資源鍵＝相對 GameResources 路徑，不帶副檔名、不含 GameResources/ 前綴）
    ///          → ② 直接讀模組資料夾的 GameResources/&lt;key&gt;.png 建 Sprite（NML 沒載到時的檔案備援，只記一次警告）
    ///          → ③ 原版佔位圖示。
    /// 注意：SpriteTextureLoader.getSprite 找不到時會把 null 永久快取（同 key 同局不再重試），所以失敗後改走檔案備援，不再重問它。
    /// </summary>
    public static class ArtAssets
    {
        private static readonly Dictionary<string, Sprite> _fileSprites = new Dictionary<string, Sprite>();
        private static readonly HashSet<string> _warned = new HashSet<string>();
        public const string LogTag = "[美術]";

        /// <summary>
        /// 美術專項 M4／F2：自建 Canvas（ScreenSpaceOverlay、無 CanvasScaler）的 referencePixelsPerUnit 固定為 100。
        /// 9-slice Sprite 的邊框在 UI 中會以 referencePPU / (spritePPU × pixelsPerUnitMultiplier) 縮放，
        /// 因此 UI 貼圖的 PPU 與 Image.pixelsPerUnitMultiplier 要一併補償，讓 48px 邊框實測就是 48px。
        /// </summary>
        public const float UiReferencePixelsPerUnit = 100f;

        /// <summary>取得讓 9-slice 邊框 1:1 顯示的 pixelsPerUnitMultiplier（sprites.json PPU=100 時為 1；NML 若仍給 PPU=1 則自動補成 100）。</summary>
        public static float UiSliceMultiplier(Sprite pSprite)
        {
            if (pSprite == null || pSprite.pixelsPerUnit <= 0f)
            {
                return 1f;
            }
            return UiReferencePixelsPerUnit / pSprite.pixelsPerUnit;
        }

        /// <summary>取 Sprite：先試自訂圖，失敗改試原版佔位路徑；都失敗回 null。</summary>
        public static Sprite Get(string pKey, string pFallbackVanillaPath)
        {
            Sprite custom = TryCustom(pKey);
            if (custom != null)
            {
                return custom;
            }
            if (!string.IsNullOrEmpty(pFallbackVanillaPath))
            {
                try
                {
                    Sprite vanilla = SpriteTextureLoader.getSprite(pFallbackVanillaPath);
                    if (vanilla != null)
                    {
                        return vanilla;
                    }
                }
                catch (Exception e)
                {
                    WarnOnce("vanilla:" + pFallbackVanillaPath, pKey + " 原版備援取圖例外：" + e.Message);
                }
            }
            return null;
        }

        /// <summary>給 path_icon 字串欄位用：自訂圖真的載得到（NML 資源或檔案備援）才回資源鍵，否則回原版佔位路徑。</summary>
        public static string PathIcon(string pKey, string pFallback)
        {
            try
            {
                Sprite custom = TryCustom(pKey);
                if (custom != null)
                {
                    return pKey;
                }
            }
            catch (Exception e)
            {
                WarnOnce("pathicon:" + pKey, pKey + " 檢查自訂圖失敗：" + e.Message);
            }
            WarnOnce("pathicon-fallback:" + pKey, pKey + " 找不到自訂圖，沿用原版圖示：" + pFallback);
            return pFallback;
        }

        /// <summary>只試自訂圖（NML 資源 → 檔案備援）；拿不到回 null，不記 warning（供探針／自檢用）。</summary>
        public static Sprite TryCustom(string pKey)
        {
            if (string.IsNullOrEmpty(pKey))
            {
                return null;
            }
            try
            {
                Sprite nml = SpriteTextureLoader.getSprite(pKey);
                if (nml != null)
                {
                    return nml;
                }
            }
            catch (Exception e)
            {
                WarnOnce("nml:" + pKey, pKey + " NML getSprite 例外：" + e.Message);
            }

            Sprite fileSprite;
            if (_fileSprites.TryGetValue(pKey, out fileSprite))
            {
                return fileSprite;
            }
            fileSprite = LoadFromFile(pKey);
            _fileSprites[pKey] = fileSprite;
            if (fileSprite != null)
            {
                WarnOnce("file:" + pKey, pKey + " NML 未載入，已改走檔案備援（直接讀 GameResources/" + pKey + ".png）");
            }
            else
            {
                WarnOnce("missing:" + pKey, pKey + " 自訂圖不存在（NML 與檔案備援皆失敗）");
            }
            return fileSprite;
        }

        private static Sprite LoadFromFile(string pKey)
        {
            try
            {
                string path = FilePathFor(pKey);
                if (!File.Exists(path))
                {
                    return null;
                }
                byte[] bytes = File.ReadAllBytes(path);
                Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Point;
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.name = "xxm_tex_" + Path.GetFileNameWithoutExtension(pKey);
                if (!tex.LoadImage(bytes, false))
                {
                    return null;
                }
                tex.filterMode = FilterMode.Point;
                tex.wrapMode = TextureWrapMode.Clamp;
                Vector4 border = BorderForKey(pKey);
                Sprite s = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f),
                    PixelsPerUnitForKey(pKey), 0, SpriteMeshType.FullRect, border);
                s.name = "xxm_spr_" + Path.GetFileNameWithoutExtension(pKey);
                return s;
            }
            catch (Exception e)
            {
                WarnOnce("file-ex:" + pKey, pKey + " 檔案備援載入例外：" + e.Message);
                return null;
            }
        }

        private static string FilePathFor(string pKey)
        {
            string root = Path.GetDirectoryName(Application.dataPath);
            return Path.Combine(Path.Combine(Path.Combine(Path.Combine(root, "Mods"), XiuXianConfig.ModName), "GameResources"),
                pKey.Replace('/', Path.DirectorySeparatorChar) + ".png");
        }

        /// <summary>檔案備援建 Sprite 時的 pixelsPerUnit：面板 9-slice 三張用 100（與 sprites.json Specific 一致），圖示維持 1。</summary>
        private static float PixelsPerUnitForKey(string pKey)
        {
            switch (pKey)
            {
                case XiuXianConfig.PanelFrameKey:
                case XiuXianConfig.PanelHeaderKey:
                case XiuXianConfig.PanelDividerKey:
                    return UiReferencePixelsPerUnit;
                default:
                    return 1f;
            }
        }

        /// <summary>檔案備援建 9-slice Sprite 時的 border（與 sprites.json 的 Specific 一致）。</summary>
        private static Vector4 BorderForKey(string pKey)
        {
            switch (pKey)
            {
                case XiuXianConfig.PanelFrameKey: return new Vector4(48f, 48f, 48f, 48f);
                case XiuXianConfig.PanelHeaderKey: return new Vector4(40f, 16f, 40f, 16f);
                case XiuXianConfig.PanelDividerKey: return new Vector4(8f, 0f, 8f, 0f);
                default: return Vector4.zero;
            }
        }

        private static void WarnOnce(string pDedupeKey, string pMessage)
        {
            if (_warned.Contains(pDedupeKey))
            {
                return;
            }
            _warned.Add(pDedupeKey);
            ModClass.LogWarning(LogTag + " " + pMessage);
        }

        /// <summary>M0 自檢：逐個測試鍵回報 NML 資源／檔案備援命中情況（正式版可移除呼叫）。</summary>
        public static void LogM0SelfCheck()
        {
            string[] keys =
            {
                XiuXianConfig.TabIconPath,
                XiuXianConfig.PowerTestIconPath,
                XiuXianConfig.RootHeavenFireIconPath,
                XiuXianConfig.RealmQiIconPath,
                XiuXianConfig.StatusTribulationIconPath,
                XiuXianConfig.LogBreakthroughIconPath,
                XiuXianConfig.ArtifactFlyingSwordIconPath,
                XiuXianConfig.PanelFrameKey,
                XiuXianConfig.PanelHeaderKey,
                XiuXianConfig.PanelDividerKey,
            };
            for (int i = 0; i < keys.Length; i++)
            {
                string key = keys[i];
                Sprite s = null;
                string source = "失敗";
                try
                {
                    s = SpriteTextureLoader.getSprite(key);
                    if (s != null)
                    {
                        source = "NML";
                    }
                }
                catch (Exception e)
                {
                    WarnOnce("selfcheck-nml:" + key, key + " 自檢 NML 例外：" + e.Message);
                }
                if (s == null)
                {
                    s = _fileSprites.ContainsKey(key) ? _fileSprites[key] : null;
                    if (s != null)
                    {
                        source = "檔案備援";
                    }
                }
                ModClass.LogInfo(LogTag + " M0自檢 key=" + key + " 來源=" + source +
                    " 尺寸=" + (s != null ? s.rect.width + "x" + s.rect.height : "（無）") +
                    " border=" + (s != null ? s.border.ToString() : "（無）"));
            }
        }
    }
}