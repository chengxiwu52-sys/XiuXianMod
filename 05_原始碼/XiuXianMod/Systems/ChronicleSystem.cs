using System;
using System.Collections.Generic;
using NeoModLoader.General;
using UnityEngine;
using XiuXianMod.Core;
using XiuXianMod.Data;

namespace XiuXianMod.Systems
{
    /// <summary>
    /// 世界年表：突破境界（P1b）＋天劫成功／失敗重傷／失敗身隕／飛升／走火入魔（P3，定稿 §3.7）。
    /// 用 WorldLogAsset + WorldLogMessageExtensions.add；任何失敗只記 log，不影響遊戲流程。
    /// </summary>
    public static class ChronicleSystem
    {
        private static bool _registered;
        private static readonly Dictionary<string, WorldLogAsset> _assets = new Dictionary<string, WorldLogAsset>();
        private static int _emitted;
        private static int _failures;

        public static bool Registered
        {
            get { return _registered; }
        }

        public static int EmittedCount
        {
            get { return _emitted; }
        }

        public static bool Register()
        {
            if (_registered)
            {
                return true;
            }
            try
            {
                WorldLogLibrary lib = AssetManager.world_log_library;
                if (lib == null)
                {
                    ModClass.LogWarning("[Chronicle] world_log_library 尚未就緒，年表事件停用");
                    return false;
                }
                _assets.Clear();
                _assets[Keys.LogBreakthrough] = EnsureAsset(lib, Keys.LogBreakthrough,
                    new Color(0.86f, 0.72f, 0.35f, 1f));
                _assets[Keys.LogTribulationSuccess] = EnsureAsset(lib, Keys.LogTribulationSuccess,
                    new Color(0.95f, 0.82f, 0.30f, 1f));
                _assets[Keys.LogTribulationFailure] = EnsureAsset(lib, Keys.LogTribulationFailure,
                    new Color(0.85f, 0.35f, 0.25f, 1f));
                _assets[Keys.LogTribulationDeath] = EnsureAsset(lib, Keys.LogTribulationDeath,
                    new Color(0.55f, 0.15f, 0.15f, 1f));
                _assets[Keys.LogAscension] = EnsureAsset(lib, Keys.LogAscension,
                    new Color(0.55f, 0.85f, 1.0f, 1f));
                _assets[Keys.LogQiDeviation] = EnsureAsset(lib, Keys.LogQiDeviation,
                    new Color(0.65f, 0.25f, 0.75f, 1f));
                _assets[Keys.LogSectFounded] = EnsureAsset(lib, Keys.LogSectFounded,
                    new Color(0.95f, 0.80f, 0.40f, 1f));
                _assets[Keys.LogSectLeaderChange] = EnsureAsset(lib, Keys.LogSectLeaderChange,
                    new Color(0.90f, 0.72f, 0.35f, 1f));
                _assets[Keys.LogSectDecline] = EnsureAsset(lib, Keys.LogSectDecline,
                    new Color(0.65f, 0.45f, 0.30f, 1f));
                _assets[Keys.LogSectDestroyed] = EnsureAsset(lib, Keys.LogSectDestroyed,
                    new Color(0.55f, 0.20f, 0.20f, 1f));
                _assets[Keys.LogSectWar] = EnsureAsset(lib, Keys.LogSectWar,
                    new Color(0.85f, 0.30f, 0.25f, 1f));
                _assets[Keys.LogSectRevive] = EnsureAsset(lib, Keys.LogSectRevive,
                    new Color(0.55f, 0.82f, 0.60f, 1f));

                _registered = true;
                int count = 0;
                foreach (KeyValuePair<string, WorldLogAsset> kv in _assets)
                {
                    if (kv.Value != null) count++;
                }
                ModClass.LogInfo("[Chronicle] 年表事件註冊完成：共 " + count + " 個（突破＋天劫成功／失敗／身隕／飛升／走火入魔）");
                return true;
            }
            catch (Exception e)
            {
                ModClass.LogError("[Chronicle] Register 例外：" + e);
                return false;
            }
        }

        private static WorldLogAsset EnsureAsset(WorldLogLibrary pLib, string pKey, Color pColor)
        {
            if (pLib.has(pKey))
            {
                WorldLogAsset existing = pLib.get(pKey);
                if (existing != null)
                {
                    ModClass.LogInfo("[Chronicle] 年表事件已存在，沿用：" + pKey);
                    return existing;
                }
            }
            WorldLogAsset asset = new WorldLogAsset();
            asset.id = pKey;
            asset.locale_id = pKey;
            asset.group = Keys.TraitGroupId;
            asset.path_icon = XiuXianConfig.LogBreakthroughIconPath;
            asset.color = pColor;
            asset.random_ids = 0;
            asset.text_replacer = new WorldLogTextFormatter(ReplacePlaceholders);
            pLib.add(asset);
            ModClass.LogInfo("[Chronicle] 年表事件註冊：" + pKey + " icon=" + XiuXianConfig.LogBreakthroughIconPath);
            return asset;
        }

        /// <summary>把年表文字中的 $name$ / $realm$ 換成特殊欄位（special1＝角色名、special2＝境界名）。</summary>
        private static void ReplacePlaceholders(WorldLogMessage pMessage, ref string pText)
        {
            if (pMessage == null || string.IsNullOrEmpty(pText))
            {
                return;
            }
            try
            {
                string name = pMessage.special1 ?? "";
                string realm = pMessage.special2 ?? "";
                pText = pText.Replace("$name$", name).Replace("$realm$", realm);
            }
            catch { }
        }

        public static void LogBreakthrough(Actor pActor, RealmDef pNewRealm)
        {
            LogEvent(Keys.LogBreakthrough, pActor, pNewRealm);
        }

        public static void LogTribulationSuccess(Actor pActor, RealmDef pRealm)
        {
            LogEvent(Keys.LogTribulationSuccess, pActor, pRealm);
        }

        public static void LogTribulationFailure(Actor pActor, RealmDef pRealm)
        {
            LogEvent(Keys.LogTribulationFailure, pActor, pRealm);
        }

        public static void LogTribulationDeath(Actor pActor, RealmDef pRealm)
        {
            LogEvent(Keys.LogTribulationDeath, pActor, pRealm);
        }

        public static void LogAscension(Actor pActor)
        {
            LogEvent(Keys.LogAscension, pActor, null);
        }

        public static void LogQiDeviation(Actor pActor, RealmDef pRealm)
        {
            LogEvent(Keys.LogQiDeviation, pActor, pRealm);
        }

        // ---- P4 宗門年表事件：special1＝人名、special2＝王國名／對戰王國名 ----
        public static void LogSectFounded(Actor pLeader, string pKingdomName)
        {
            LogEventText(Keys.LogSectFounded, pLeader, pKingdomName);
        }

        public static void LogSectLeaderChange(Actor pNewLeader, string pKingdomName)
        {
            LogEventText(Keys.LogSectLeaderChange, pNewLeader, pKingdomName);
        }

        public static void LogSectDecline(string pKingdomName)
        {
            LogEventText(Keys.LogSectDecline, null, pKingdomName);
        }

        public static void LogSectDestroyed(string pKingdomName)
        {
            LogEventText(Keys.LogSectDestroyed, null, pKingdomName);
        }

        public static void LogSectWar(Actor pLeader, string pKingdomsText)
        {
            LogEventText(Keys.LogSectWar, pLeader, pKingdomsText);
        }

        public static void LogSectRevive(Actor pNewLeader, string pKingdomName)
        {
            LogEventText(Keys.LogSectRevive, pNewLeader, pKingdomName);
        }

        private static void LogEventText(string pKey, Actor pActor, string pSpecial2)
        {
            try
            {
                if (!_registered || string.IsNullOrEmpty(pKey))
                {
                    return;
                }
                WorldLogAsset asset;
                if (!_assets.TryGetValue(pKey, out asset) || asset == null)
                {
                    return;
                }
                string actorName = pActor == null ? "" : (pActor.getName() ?? "?");
                WorldLogMessage msg = new WorldLogMessage(asset, actorName, pSpecial2 ?? "", "");
                try
                {
                    msg.unit = pActor;
                    if (pActor != null && pActor.current_tile != null)
                    {
                        msg.location = new Vector2(pActor.current_tile.x, pActor.current_tile.y);
                    }
                }
                catch (Exception locEx)
                {
                    ModClass.LogWarning("[Chronicle] 設定宗門事件位置失敗：" + locEx.Message);
                }
                WorldLogMessageExtensions.add(msg);
                _emitted++;
            }
            catch (Exception e)
            {
                _failures++;
                if (_failures <= 5)
                {
                    ModClass.LogWarning("[Chronicle] 寫入宗門年表事件失敗（key=" + pKey + "，第 " + _failures + " 次）：" + e.Message);
                }
            }
        }

        private static void LogEvent(string pKey, Actor pActor, RealmDef pRealm)
        {
            try
            {
                if (!_registered || pActor == null)
                {
                    return;
                }
                WorldLogAsset asset;
                if (!_assets.TryGetValue(pKey, out asset) || asset == null)
                {
                    return;
                }
                string actorName = pActor.getName() ?? "?";
                string realmName;
                if (pRealm != null)
                {
                    realmName = LM.Get(pRealm.NameLocaleKey);
                    if (string.IsNullOrEmpty(realmName)) realmName = pRealm.Id;
                }
                else
                {
                    realmName = LM.Get(Keys.RealmImmortal);
                    if (string.IsNullOrEmpty(realmName)) realmName = Keys.RealmImmortal;
                }
                WorldLogMessage msg = new WorldLogMessage(asset, actorName, realmName, "");
                try
                {
                    msg.unit = pActor;
                    if (pActor.current_tile != null)
                    {
                        msg.location = new Vector2(pActor.current_tile.x, pActor.current_tile.y);
                    }
                }
                catch (Exception locEx)
                {
                    ModClass.LogWarning("[Chronicle] 設定事件位置／單位失敗：" + locEx.Message);
                }
                WorldLogMessageExtensions.add(msg);
                _emitted++;
            }
            catch (Exception e)
            {
                _failures++;
                if (_failures <= 5)
                {
                    ModClass.LogWarning("[Chronicle] 寫入年表事件失敗（key=" + pKey + "，第 " + _failures + " 次）：" + e.Message);
                }
            }
        }
    }
}